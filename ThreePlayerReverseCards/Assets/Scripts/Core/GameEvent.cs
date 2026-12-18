using System;
using System.Collections.Generic;
using System.Linq;

namespace ReverseCards.Core
{
    public abstract class GameEvent { }

    public sealed class TurnStarted : GameEvent
    {
        public PlayerId PlayerId { get; }
        public int TurnNumber { get; }

        /// <summary>记录回合开始时的座位及回合数。</summary>
        /// <param name="playerId">本回合行动玩家。</param>
        /// <param name="turnNumber">开始后的回合序号。</param>
        internal TurnStarted(PlayerId playerId, int turnNumber) { PlayerId = playerId; TurnNumber = turnNumber; }
    }

    public sealed class CardDrawn : GameEvent
    {
        public PlayerId PlayerId { get; }
        public Card Card { get; }

        /// <summary>记录一次从摸牌堆进入手牌的移动。</summary>
        /// <param name="playerId">摸牌玩家。</param>
        /// <param name="card">实际摸到的牌，仅供可信结算层使用。</param>
        internal CardDrawn(PlayerId playerId, Card card) { PlayerId = playerId; Card = card; }
    }

    public sealed class CardDeployed : GameEvent
    {
        public PlayerId PlayerId { get; }
        public Card Card { get; }
        public int FieldSlot { get; }

        /// <summary>记录手牌上阵后的场位。</summary>
        /// <param name="playerId">上阵玩家。</param>
        /// <param name="card">实际移动的牌。</param>
        /// <param name="fieldSlot">目标场位索引。</param>
        internal CardDeployed(PlayerId playerId, Card card, int fieldSlot)
        { PlayerId = playerId; Card = card; FieldSlot = fieldSlot; }
    }

    public sealed class AttackResolved : GameEvent
    {
        public PlayerId AttackerId { get; }
        public PlayerId TargetId { get; }
        public Card AttackerCard { get; }
        public Card TargetCard { get; }
        public int AttackerSlot { get; }
        public int TargetSlot { get; }

        /// <summary>记录合法攻击的双方和攻击前的场位，以便重现碰撞过程。</summary>
        /// <param name="attackerId">攻击玩家。</param>
        /// <param name="targetId">目标玩家。</param>
        /// <param name="attackerCard">攻击场牌。</param>
        /// <param name="targetCard">目标场牌。</param>
        /// <param name="attackerSlot">攻击牌原场位索引。</param>
        /// <param name="targetSlot">目标牌原场位索引。</param>
        internal AttackResolved(PlayerId attackerId, PlayerId targetId, Card attackerCard, Card targetCard,
            int attackerSlot, int targetSlot)
        {
            AttackerId = attackerId; TargetId = targetId;
            AttackerCard = attackerCard; TargetCard = targetCard;
            AttackerSlot = attackerSlot; TargetSlot = targetSlot;
        }
    }

    public sealed class CardsDiscarded : GameEvent
    {
        public IReadOnlyList<Card> Cards { get; }

        /// <summary>记录一次攻击中同时进入弃牌堆的两张实体牌。</summary>
        /// <param name="attacker">攻击牌。</param>
        /// <param name="target">目标牌。</param>
        internal CardsDiscarded(Card attacker, Card target) => Cards = Array.AsReadOnly(new[] { attacker, target });
    }

    public sealed class OrderReversed : GameEvent
    {
        public OrderDirection PreviousOrder { get; }
        public OrderDirection NewOrder { get; }

        /// <summary>记录全局牌序切换前后的状态。</summary>
        /// <param name="previousOrder">反转前牌序。</param>
        /// <param name="newOrder">反转后牌序。</param>
        internal OrderReversed(OrderDirection previousOrder, OrderDirection newOrder)
        { PreviousOrder = previousOrder; NewOrder = newOrder; }
    }

    public sealed class PlayerSkipped : GameEvent
    {
        public PlayerId PlayerId { get; }
        public int ConsecutiveSkips { get; }

        /// <summary>记录合法跳过及更新后的连续计数。</summary>
        /// <param name="playerId">跳过玩家。</param>
        /// <param name="consecutiveSkips">结算后的连续跳过次数。</param>
        internal PlayerSkipped(PlayerId playerId, int consecutiveSkips)
        { PlayerId = playerId; ConsecutiveSkips = consecutiveSkips; }
    }

    public sealed class PlayerEliminated : GameEvent
    {
        public PlayerId PlayerId { get; }
        public IReadOnlyList<Card> RemovedCards { get; }

        /// <summary>记录判负玩家及其被移出游戏的全部牌。</summary>
        /// <param name="playerId">判负玩家。</param>
        /// <param name="removedCards">本次判负移出的实体牌。</param>
        internal PlayerEliminated(PlayerId playerId, IEnumerable<Card> removedCards)
        { PlayerId = playerId; RemovedCards = Array.AsReadOnly(removedCards.ToArray()); }
    }

    public sealed class PlayersWon : GameEvent
    {
        public IReadOnlyList<PlayerId> WinnerIds { get; }

        /// <summary>一次性记录同一结算产生的全部胜者。</summary>
        /// <param name="winnerIds">单独或共同胜利的玩家编号。</param>
        internal PlayersWon(IEnumerable<PlayerId> winnerIds) => WinnerIds = Array.AsReadOnly(winnerIds.ToArray());
    }

    public sealed class TurnAdvanced : GameEvent
    {
        public PlayerId PreviousPlayerId { get; }
        public PlayerId NextPlayerId { get; }

        /// <summary>记录按固定方向轮转后的下一名活跃玩家。</summary>
        /// <param name="previousPlayerId">刚完成回合或判负的玩家。</param>
        /// <param name="nextPlayerId">下一名活跃玩家。</param>
        internal TurnAdvanced(PlayerId previousPlayerId, PlayerId nextPlayerId)
        { PreviousPlayerId = previousPlayerId; NextPlayerId = nextPlayerId; }
    }

    public sealed class ActionResult
    {
        public bool Succeeded => Error == ActionError.None;
        public ActionError Error { get; }
        public GameState State { get; }
        public IReadOnlyList<GameEvent> Events { get; }

        /// <summary>保存状态转换结果及按结算顺序排列的事件。</summary>
        /// <param name="state">成功时的新快照，失败时的原快照。</param>
        /// <param name="error">失败原因，成功时为 None。</param>
        /// <param name="events">本次结算产生的领域事件。</param>
        internal ActionResult(GameState state, ActionError error, IEnumerable<GameEvent> events)
        { State = state; Error = error; Events = Array.AsReadOnly(events.ToArray()); }
    }
}
