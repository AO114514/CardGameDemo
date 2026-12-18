using System;
using System.Collections.Generic;
using System.Linq;

namespace ReverseCards.Core
{
    public static class GameRules
    {
        /// <summary>根据观察者身份生成只含本人手牌和公开牌桌信息的受限快照。</summary>
        /// <param name="state">可信核心中的完整对局状态。</param>
        /// <param name="viewerId">需要获得可见信息的玩家。</param>
        /// <returns>可安全传入该玩家的 AI 决策层的只读快照。</returns>
        public static PlayerObservation GetObservation(GameState state, PlayerId viewerId)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if ((int)viewerId < 0 || (int)viewerId >= GameState.PlayerCount) throw new ArgumentOutOfRangeException(nameof(viewerId));
            IReadOnlyList<GameAction> legal = state.CurrentPlayerId == viewerId
                ? GetLegalActions(state) : Array.Empty<GameAction>();
            return new PlayerObservation(state, viewerId, legal);
        }

        /// <summary>开始当前回合、完成必需摸牌，并在无合法行动时立即判负。</summary>
        /// <param name="state">等待回合开始的对局快照。</param>
        /// <returns>新状态及回合开始、摸牌、判负或轮转等有序事件。</returns>
        public static ActionResult BeginTurn(GameState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (state.IsEnded) return Reject(state, ActionError.GameEnded);
            if (state.Phase != GamePhase.AwaitingTurnStart) return Reject(state, ActionError.WrongPhase);

            GameState next = state.Copy();
            PlayerId actorId = next.CurrentPlayerId.Value;
            PlayerState actor = next.GetPlayer(actorId);
            next.TurnNumber++;
            var events = new List<GameEvent> { new TurnStarted(actorId, next.TurnNumber) };

            // 摸牌之后才能判断是否存在合法行动，包括牌堆刚耗尽的情况。
            if (next.DrawPileCount > 0)
            {
                int top = next.DrawPileCount - 1;
                Card card = next.MutableDrawPile[top];
                next.MutableDrawPile.RemoveAt(top);
                actor.MutableHand.Add(card);
                events.Add(new CardDrawn(actorId, card));
            }

            next.Phase = GamePhase.AwaitingAction;
            if (GetLegalActions(next).Count == 0) Eliminate(next, actor, events);
            return Complete(next, events);
        }

        /// <summary>枚举当前行动玩家在本局面能够提交的全部合法行动。</summary>
        /// <param name="state">已经完成摸牌的对局快照。</param>
        /// <returns>无副作用的只读行动列表，非行动阶段返回空列表。</returns>
        public static IReadOnlyList<GameAction> GetLegalActions(GameState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            var actions = new List<GameAction>();
            if (state.Phase != GamePhase.AwaitingAction || !state.CurrentPlayerId.HasValue) return actions.AsReadOnly();

            PlayerState actor = state.GetPlayer(state.CurrentPlayerId.Value);
            if (actor.Status != PlayerStatus.Active) return actions.AsReadOnly();

            // 上阵和攻击候选共用提交时的校验逻辑，避免界面与结算规则不一致。
            foreach (Card card in actor.Hand)
            {
                for (int slot = 0; slot < PlayerState.FieldCapacity; slot++)
                {
                    if (actor.Field[slot] != null) continue;
                    var deploy = new DeployAction(actor.Id, card.Id, slot);
                    if (ValidateAction(state, deploy) == ActionError.None) actions.Add(deploy);
                }
            }

            foreach (Card attacker in actor.Field)
            {
                if (attacker == null) continue;
                foreach (PlayerState opponent in state.Players)
                {
                    if (opponent.Id == actor.Id || opponent.Status != PlayerStatus.Active) continue;
                    foreach (Card target in opponent.Field)
                    {
                        if (target == null) continue;
                        var attack = new AttackAction(actor.Id, attacker.Id, opponent.Id, target.Id);
                        if (ValidateAction(state, attack) == ActionError.None) actions.Add(attack);
                    }
                }
            }

            var skip = new SkipAction(actor.Id);
            if (ValidateAction(state, skip) == ActionError.None) actions.Add(skip);
            return actions.AsReadOnly();
        }

        /// <summary>在不修改对局快照的前提下校验指定行动。</summary>
        /// <param name="state">当前对局快照。</param>
        /// <param name="action">需要校验的行动。</param>
        /// <returns>合法时为 None，否则为具体拒绝原因。</returns>
        public static ActionError ValidateAction(GameState state, GameAction action)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (state.IsEnded) return ActionError.GameEnded;
            if (state.Phase != GamePhase.AwaitingAction) return ActionError.WrongPhase;
            if (action == null) return ActionError.InvalidAction;
            if (state.CurrentPlayerId != action.ActorId) return ActionError.NotCurrentPlayer;

            PlayerState actor = state.GetPlayer(action.ActorId);
            if (actor.Status != PlayerStatus.Active) return ActionError.NotCurrentPlayer;
            switch (action)
            {
                case DeployAction deploy: return ValidateDeploy(state, actor, deploy);
                case AttackAction attack: return ValidateAttack(state, actor, attack);
                case SkipAction _: return state.ConsecutiveSkips < state.ActivePlayerCount - 1
                    ? ActionError.None : ActionError.SkipNotAllowed;
                default: return ActionError.InvalidAction;
            }
        }

        /// <summary>校验并完整结算一次行动，统一检查胜利后才推进回合。</summary>
        /// <param name="state">已经完成摸牌的对局快照。</param>
        /// <param name="action">当前玩家提交的行动。</param>
        /// <returns>成功时含新状态和有序事件，失败时返回原状态且无事件。</returns>
        public static ActionResult ApplyAction(GameState state, GameAction action)
        {
            ActionError error = ValidateAction(state, action);
            if (error != ActionError.None) return Reject(state, error);

            GameState next = state.Copy();
            PlayerState actor = next.GetPlayer(action.ActorId);
            var events = new List<GameEvent>();
            switch (action)
            {
                case DeployAction deploy:
                    SettleDeploy(next, actor, deploy, events);
                    break;
                case AttackAction attack:
                    SettleAttack(next, actor, attack, events);
                    break;
                case SkipAction _:
                    next.ConsecutiveSkips++;
                    events.Add(new PlayerSkipped(actor.Id, next.ConsecutiveSkips));
                    break;
            }

            // 攻击双方同时离场后统一检查，确保共同胜利不会被轮转抢先结束。
            PlayerId[] winners = next.Players.Where(p => p.Status == PlayerStatus.Active && p.TotalCardCount == 0)
                .Select(p => p.Id).ToArray();
            if (winners.Length > 0) Finish(next, winners, events);
            else Advance(next, actor.Id, events);
            return Complete(next, events);
        }

        /// <summary>确认手牌归属、目标场位及预演死局条件。</summary>
        /// <param name="state">当前对局快照。</param>
        /// <param name="actor">准备上阵的玩家。</param>
        /// <param name="action">上阵行动。</param>
        /// <returns>合法性校验结果。</returns>
        private static ActionError ValidateDeploy(GameState state, PlayerState actor, DeployAction action)
        {
            if (action.FieldSlot < 0 || action.FieldSlot >= PlayerState.FieldCapacity) return ActionError.InvalidFieldSlot;
            if (actor.Field[action.FieldSlot] != null) return ActionError.FieldSlotOccupied;
            Card card = actor.Hand.FirstOrDefault(c => c.Id.Equals(action.CardId));
            if (card == null) return ActionError.CardNotInHand;
            return WouldCreateDeadlock(state, actor, card) ? ActionError.WouldCreateDeadlock : ActionError.None;
        }

        /// <summary>预演上阵后是否同时满足正式死局的全部条件。</summary>
        /// <param name="state">保持不变的当前对局快照。</param>
        /// <param name="actor">执行合法性预演的玩家。</param>
        /// <param name="card">已确认属于该玩家手牌的候选牌。</param>
        /// <returns>上阵后的活跃玩家全满阵且场牌非空、无 Joker、同色时返回 true。</returns>
        private static bool WouldCreateDeadlock(GameState state, PlayerState actor, Card card)
        {
            if (card.IsJoker) return false;

            // 候选牌已占用一个空场位，只调整预演计数，无须修改或回滚原牌区。
            foreach (PlayerState player in state.Players)
            {
                if (player.Status != PlayerStatus.Active) continue;
                int handCount = player.Hand.Count - (player.Id == actor.Id ? 1 : 0);
                int fieldCount = player.FieldCount + (player.Id == actor.Id ? 1 : 0);
                if (handCount != 0 && fieldCount < PlayerState.FieldCapacity) return false;
                foreach (Card placed in player.Field)
                {
                    if (placed != null && (placed.IsJoker || placed.Color != card.Color)) return false;
                }
            }

            // 候选普通牌本身已保证预演后至少存在一张普通场牌。
            return true;
        }

        /// <summary>校验攻击双方归属、活跃状态和当前牌序下的牌面规则。</summary>
        /// <param name="state">当前对局快照。</param>
        /// <param name="actor">攻击玩家。</param>
        /// <param name="action">攻击行动。</param>
        /// <returns>合法性校验结果。</returns>
        private static ActionError ValidateAttack(GameState state, PlayerState actor, AttackAction action)
        {
            if (action.TargetPlayerId == actor.Id || (int)action.TargetPlayerId < 0 || (int)action.TargetPlayerId >= GameState.PlayerCount)
                return ActionError.InvalidAttackTarget;
            PlayerState target = state.GetPlayer(action.TargetPlayerId);
            if (target.Status != PlayerStatus.Active) return ActionError.InvalidAttackTarget;

            int attackerSlot = FindFieldSlot(actor, action.AttackerCardId);
            if (attackerSlot < 0) return ActionError.AttackerNotInField;
            int targetSlot = FindFieldSlot(target, action.TargetCardId);
            if (targetSlot < 0) return ActionError.TargetNotInField;
            return CardRules.CanAttack(actor.Field[attackerSlot], target.Field[targetSlot], state.Order)
                ? ActionError.None : ActionError.AttackNotAllowed;
        }

        /// <summary>查找指定实体牌所在的玩家场位。</summary>
        /// <param name="player">需要查询的玩家。</param>
        /// <param name="id">实体牌编号。</param>
        /// <returns>场位索引，未找到时返回 -1。</returns>
        private static int FindFieldSlot(PlayerState player, CardId id)
        {
            for (int slot = 0; slot < player.Field.Count; slot++)
                if (player.Field[slot] != null && player.Field[slot].Id.Equals(id)) return slot;
            return -1;
        }

        /// <summary>将已经校验的候选手牌移动至目标场位并重置跳过计数。</summary>
        /// <param name="state">本次结算的独立状态副本。</param>
        /// <param name="actor">上阵玩家。</param>
        /// <param name="action">已合法的上阵行动。</param>
        /// <param name="events">本次结算的有序事件列表。</param>
        private static void SettleDeploy(GameState state, PlayerState actor, DeployAction action, List<GameEvent> events)
        {
            int index = actor.MutableHand.FindIndex(card => card.Id.Equals(action.CardId));
            Card deployed = actor.Hand[index];
            actor.MutableHand.RemoveAt(index);
            actor.MutableField[action.FieldSlot] = deployed;
            state.ConsecutiveSkips = 0;
            events.Add(new CardDeployed(actor.Id, deployed, action.FieldSlot));
        }

        /// <summary>同时弃置攻击双方，按触发条件反转牌序并重置跳过计数。</summary>
        /// <param name="state">本次结算的独立状态副本。</param>
        /// <param name="actor">攻击玩家。</param>
        /// <param name="action">已合法的攻击行动。</param>
        /// <param name="events">本次结算的有序事件列表。</param>
        private static void SettleAttack(GameState state, PlayerState actor, AttackAction action, List<GameEvent> events)
        {
            PlayerState target = state.GetPlayer(action.TargetPlayerId);
            int attackerSlot = FindFieldSlot(actor, action.AttackerCardId);
            int targetSlot = FindFieldSlot(target, action.TargetCardId);
            Card attacker = actor.Field[attackerSlot];
            Card defender = target.Field[targetSlot];

            // 两张牌作为同一结算整体离场，中间不执行胜利检查。
            actor.MutableField[attackerSlot] = null;
            target.MutableField[targetSlot] = null;
            state.MutableDiscardPile.Add(attacker);
            state.MutableDiscardPile.Add(defender);
            events.Add(new AttackResolved(actor.Id, target.Id, attacker, defender, attackerSlot, targetSlot));
            events.Add(new CardsDiscarded(attacker, defender));

            if (CardRules.TriggersReversal(attacker, defender))
            {
                OrderDirection previous = state.Order;
                state.Order = previous == OrderDirection.Ascending ? OrderDirection.Descending : OrderDirection.Ascending;
                events.Add(new OrderReversed(previous, state.Order));
            }
            state.ConsecutiveSkips = 0;
        }

        /// <summary>处理无合法行动的玩家判负并判断是否只剩最后一名活跃玩家。</summary>
        /// <param name="state">本次结算的独立状态副本。</param>
        /// <param name="player">无合法行动的玩家。</param>
        /// <param name="events">本次结算的有序事件列表。</param>
        private static void Eliminate(GameState state, PlayerState player, List<GameEvent> events)
        {
            Card[] removed = player.Hand.Concat(player.Field.Where(card => card != null)).ToArray();
            state.MutableRemovedCards.AddRange(removed);
            player.MutableHand.Clear();
            Array.Clear(player.MutableField, 0, player.MutableField.Length);
            player.Status = PlayerStatus.Eliminated;
            state.ConsecutiveSkips = 0;
            events.Add(new PlayerEliminated(player.Id, removed));

            PlayerId[] remaining = state.Players.Where(p => p.Status == PlayerStatus.Active).Select(p => p.Id).ToArray();
            if (remaining.Length == 1) Finish(state, remaining, events);
            else Advance(state, player.Id, events);
        }

        /// <summary>结束对局，原子地标记全部胜者并停止后续回合。</summary>
        /// <param name="state">本次结算的独立状态副本。</param>
        /// <param name="winners">同一次结算得出的胜者。</param>
        /// <param name="events">本次结算的有序事件列表。</param>
        private static void Finish(GameState state, IReadOnlyList<PlayerId> winners, List<GameEvent> events)
        {
            foreach (PlayerId winner in winners) state.GetPlayer(winner).Status = PlayerStatus.Winner;
            state.Phase = GamePhase.Ended;
            state.CurrentPlayerId = null;
            events.Add(new PlayersWon(winners));
        }

        /// <summary>按照固定座位顺序跳过判负玩家，并等待下一回合开始。</summary>
        /// <param name="state">本次结算的独立状态副本。</param>
        /// <param name="actorId">刚完成回合或判负的玩家。</param>
        /// <param name="events">本次结算的有序事件列表。</param>
        private static void Advance(GameState state, PlayerId actorId, List<GameEvent> events)
        {
            int seat = (int)actorId;
            do { seat = (seat + 1) % GameState.PlayerCount; }
            while (state.GetPlayer((PlayerId)seat).Status != PlayerStatus.Active);
            state.CurrentPlayerId = (PlayerId)seat;
            state.Phase = GamePhase.AwaitingTurnStart;
            events.Add(new TurnAdvanced(actorId, (PlayerId)seat));
        }

        /// <summary>返回未发生状态转换的拒绝结果。</summary>
        /// <param name="state">未修改的原始状态。</param>
        /// <param name="error">拒绝原因。</param>
        /// <returns>无领域事件的失败结果。</returns>
        private static ActionResult Reject(GameState state, ActionError error) => new ActionResult(state, error, Array.Empty<GameEvent>());

        /// <summary>验证牌的全局守恒后返回成功结算结果。</summary>
        /// <param name="state">完成本次结算的新状态。</param>
        /// <param name="events">本次结算产生的事件。</param>
        /// <returns>经过守恒检查的成功结果。</returns>
        private static ActionResult Complete(GameState state, List<GameEvent> events)
        {
            state.AssertCardConservation();
            return new ActionResult(state, ActionError.None, events);
        }
    }
}
