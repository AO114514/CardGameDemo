using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using static ReverseCards.Core.Tests.RuleTestFixture;

namespace ReverseCards.Core.Tests
{
    public sealed class TurnAndVictoryTests
    {
        /// <summary>验证三人局仅允许连续两次跳过，第三人必须选择其他合法行动。</summary>
        [Test]
        public void ThreePlayersCannotSkipThirdConsecutiveTurn()
        {
            GameState state = CreateState(CreatePlayer(PlayerId.Human, new[] { CreateCard(Suit.Hearts, Rank.Two) }),
                CreatePlayer(PlayerId.Left, new[] { CreateCard(Suit.Clubs, Rank.Three) }),
                CreatePlayer(PlayerId.Right, new[] { CreateCard(Suit.Diamonds, Rank.Four) }));
            GameState afterFirst = GameRules.ApplyAction(state, new SkipAction(PlayerId.Human)).State;
            Assert.That(afterFirst.ConsecutiveSkips, Is.EqualTo(1));
            GameState leftTurn = GameRules.BeginTurn(afterFirst).State;
            GameState afterSecond = GameRules.ApplyAction(leftTurn, new SkipAction(PlayerId.Left)).State;
            Assert.That(afterSecond.ConsecutiveSkips, Is.EqualTo(2));
            GameState rightTurn = GameRules.BeginTurn(afterSecond).State;
            Assert.That(rightTurn.Phase, Is.EqualTo(GamePhase.AwaitingAction));
            Assert.That(GameRules.GetLegalActions(rightTurn).Any(a => a is SkipAction), Is.False);
            ActionResult rejected = GameRules.ApplyAction(rightTurn, new SkipAction(PlayerId.Right));
            Assert.That(rejected.Error, Is.EqualTo(ActionError.SkipNotAllowed));
            Assert.That(rejected.State, Is.SameAs(rightTurn));
            Assert.That(rejected.Events, Is.Empty);
            Assert.That(rightTurn.ConsecutiveSkips, Is.EqualTo(2));
            GameAction deploy = GameRules.GetLegalActions(rightTurn).OfType<DeployAction>().First();
            Assert.That(GameRules.ApplyAction(rightTurn, deploy).State.ConsecutiveSkips, Is.Zero);
        }

        /// <summary>验证判负前完成摸牌、移出原有全部牌及重置连续跳过；两人局只允许一次跳过。</summary>
        [Test]
        public void EliminationResetsSkipAndTwoPlayerLimitIsDynamic()
        {
            Card drawn = CreateCard(Suit.Hearts, Rank.Ace);
            Card originalHand = CreateCard(Suit.Hearts, Rank.King);
            var human = CreatePlayer(PlayerId.Human, new[] { originalHand }, new[] {
                CreateCard(Suit.Hearts, Rank.Two), CreateCard(Suit.Hearts, Rank.Three), CreateCard(Suit.Hearts, Rank.Four) });
            var left = CreatePlayer(PlayerId.Left, new[] { CreateCard(Suit.Diamonds, Rank.King) }, new[] {
                CreateCard(Suit.Diamonds, Rank.Two), CreateCard(Suit.Diamonds, Rank.Three), CreateCard(Suit.Diamonds, Rank.Four) });
            var right = CreatePlayer(PlayerId.Right, new[] { CreateCard(Suit.Diamonds, Rank.Ace) }, new[] {
                CreateCard(Suit.Hearts, Rank.Five), CreateCard(Suit.Hearts, Rank.Six), CreateCard(Suit.Hearts, Rank.Seven) });
            GameState state = CreateState(human, left, right, phase: GamePhase.AwaitingTurnStart, skips: 2, drawPile: new[] { drawn });
            ActionResult result = GameRules.BeginTurn(state);
            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.Events.Select(e => e.GetType()), Is.EqualTo(new[] { typeof(TurnStarted), typeof(CardDrawn), typeof(PlayerEliminated), typeof(TurnAdvanced) }));
            GameState twoPlayers = result.State;
            Assert.That(twoPlayers.GetPlayer(PlayerId.Human).Status, Is.EqualTo(PlayerStatus.Eliminated));
            Assert.That(twoPlayers.GetPlayer(PlayerId.Human).TotalCardCount, Is.Zero);
            Assert.That(twoPlayers.RemovedCards.Select(c => c.Id), Is.EquivalentTo(human.Hand.Concat(human.Field).Append(drawn).Select(c => c.Id)));
            Assert.That(((PlayerEliminated)result.Events[2]).RemovedCards.Count, Is.EqualTo(5));
            Assert.That(twoPlayers.DiscardPile.Count, Is.EqualTo(state.DiscardPile.Count));
            Assert.That(twoPlayers.Order, Is.EqualTo(OrderDirection.Ascending));
            Assert.That(twoPlayers.ConsecutiveSkips, Is.Zero);
            Assert.That(twoPlayers.ActivePlayerCount, Is.EqualTo(2));
            Assert.That(twoPlayers.CurrentPlayerId, Is.EqualTo(PlayerId.Left));
            Assert.That(twoPlayers.DrawPileCount, Is.Zero);

            ActionResult leftTurn = GameRules.BeginTurn(twoPlayers);
            Assert.That(leftTurn.Events.OfType<CardDrawn>(), Is.Empty);
            GameState next = GameRules.ApplyAction(leftTurn.State, new SkipAction(PlayerId.Left)).State;
            Assert.That(next.ConsecutiveSkips, Is.EqualTo(1));
            Assert.That(next.CurrentPlayerId, Is.EqualTo(PlayerId.Right));
            ActionResult final = GameRules.BeginTurn(next);
            Assert.That(final.State.IsEnded, Is.True);
            Assert.That(final.State.Winners, Is.EqualTo(new[] { PlayerId.Left }));
            Assert.That(final.State.GetPlayer(PlayerId.Right).Status, Is.EqualTo(PlayerStatus.Eliminated));
            Assert.That(final.State.GetPlayer(PlayerId.Left).TotalCardCount, Is.GreaterThan(0));
            Assert.That(final.Events.Select(e => e.GetType()), Is.EqualTo(new[] { typeof(TurnStarted), typeof(PlayerEliminated), typeof(PlayersWon) }));
            Assert.That(final.State.CurrentPlayerId, Is.Null);
            Assert.That(final.State.ConsecutiveSkips, Is.Zero);
            Assert.That(state.GetPlayer(PlayerId.Human).Status, Is.EqualTo(PlayerStatus.Active));
        }

        /// <summary>验证两人残局的跳过禁令以及固定轮转会跳过已判负座位。</summary>
        [Test]
        public void TwoPlayerGameSkipsEliminatedSeatAndDisallowsSecondSkip()
        {
            GameState state = CreateState(CreatePlayer(PlayerId.Human, new[] { CreateCard(Suit.Hearts, Rank.Two), CreateCard(Suit.Hearts, Rank.Three) }),
                CreatePlayer(PlayerId.Left, status: PlayerStatus.Eliminated),
                CreatePlayer(PlayerId.Right, new[] { CreateCard(Suit.Spades, Rank.Two) }));
            GameState skipped = GameRules.ApplyAction(state, new SkipAction(PlayerId.Human)).State;
            Assert.That(skipped.CurrentPlayerId, Is.EqualTo(PlayerId.Right));
            GameState rightTurn = GameRules.BeginTurn(skipped).State;
            Assert.That(GameRules.GetLegalActions(rightTurn).OfType<SkipAction>(), Is.Empty);
            Assert.That(GameRules.GetLegalActions(rightTurn).OfType<DeployAction>(), Is.Not.Empty);
            Assert.That(GameRules.ApplyAction(rightTurn, new SkipAction(PlayerId.Right)).Error, Is.EqualTo(ActionError.SkipNotAllowed));
            Assert.That(GameRules.ApplyAction(rightTurn, new SkipAction(PlayerId.Left)).Error, Is.EqualTo(ActionError.NotCurrentPlayer));
            GameState next = GameRules.ApplyAction(rightTurn, GameRules.GetLegalActions(rightTurn).OfType<DeployAction>().First()).State;
            Assert.That(next.CurrentPlayerId, Is.EqualTo(PlayerId.Human));
            Assert.That(next.ConsecutiveSkips, Is.Zero);
        }

        /// <summary>验证行动阶段开始时，摸到的牌可能解除原本无合法行动的局面。</summary>
        [Test]
        public void DrawingBeforeLegalCheckCanPreventElimination()
        {
            Card drawn = CreateJoker();
            GameState state = CreateState(CreatePlayer(PlayerId.Human, field: new[] { CreateCard(Suit.Hearts, Rank.Two) }),
                CreatePlayer(PlayerId.Left, field: new[] { CreateCard(Suit.Hearts, Rank.Three) }),
                CreatePlayer(PlayerId.Right, field: new[] { CreateCard(Suit.Hearts, Rank.Four) }),
                phase: GamePhase.AwaitingTurnStart, skips: 2, drawPile: new[] { drawn });
            ActionResult result = GameRules.BeginTurn(state);
            Assert.That(result.State.Phase, Is.EqualTo(GamePhase.AwaitingAction));
            Assert.That(result.Events.OfType<PlayerEliminated>(), Is.Empty);
            Assert.That(GameRules.GetLegalActions(result.State).OfType<DeployAction>().Select(a => a.CardId), Is.All.EqualTo(drawn.Id));
        }

        /// <summary>验证攻击可能使任意一方单独获胜，或使攻击双方共同获胜。</summary>
        /// <param name="attackerClears">攻击玩家是否会清空。</param>
        /// <param name="targetClears">目标玩家是否会清空。</param>
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void VictoryIsCheckedForAllPlayersAfterReversal(bool attackerClears, bool targetClears)
        {
            Card attacker = CreateCard(Suit.Hearts, Rank.Eight), target = CreateCard(Suit.Spades, Rank.Eight);
            Card[] humanHand = attackerClears ? Array.Empty<Card>() : new[] { CreateCard(Suit.Hearts, Rank.Two) };
            Card[] leftHand = targetClears ? Array.Empty<Card>() : new[] { CreateCard(Suit.Spades, Rank.Two) };
            GameState state = CreateState(CreatePlayer(PlayerId.Human, humanHand, new[] { attacker }),
                CreatePlayer(PlayerId.Left, leftHand, new[] { target }), CreatePlayer(PlayerId.Right, new[] { CreateJoker() }));
            ActionResult result = GameRules.ApplyAction(state, new AttackAction(PlayerId.Human, attacker.Id, PlayerId.Left, target.Id));
            var expected = new List<PlayerId>();
            if (attackerClears) expected.Add(PlayerId.Human);
            if (targetClears) expected.Add(PlayerId.Left);
            Assert.That(result.State.IsEnded, Is.True);
            Assert.That(result.State.CurrentPlayerId, Is.Null);
            Assert.That(result.State.Winners, Is.EqualTo(expected));
            Assert.That(result.State.Order, Is.EqualTo(OrderDirection.Descending));
            Assert.That(result.Events.Select(e => e.GetType()), Is.EqualTo(new[] { typeof(AttackResolved), typeof(CardsDiscarded), typeof(OrderReversed), typeof(PlayersWon) }));
            Assert.That(((PlayersWon)result.Events.Last()).WinnerIds, Is.EqualTo(expected));
            Assert.That(GameRules.GetLegalActions(result.State), Is.Empty);
            Assert.That(GameRules.BeginTurn(result.State).Error, Is.EqualTo(ActionError.GameEnded));
            Assert.That(GameRules.ApplyAction(result.State, new SkipAction(PlayerId.Right)).Error, Is.EqualTo(ActionError.GameEnded));
        }

        /// <summary>验证牌堆尚未耗尽时若其他玩家均判负，最后存活玩家仍立即获胜。</summary>
        [Test]
        public void LastSurvivorCanWinBeforeDrawPileExhaustion()
        {
            GameState state = CreateState(CreatePlayer(PlayerId.Human, new[] { CreateCard(Suit.Hearts, Rank.King) }, new[] {
                    CreateCard(Suit.Hearts, Rank.Two), CreateCard(Suit.Hearts, Rank.Three), CreateCard(Suit.Hearts, Rank.Four) }),
                CreatePlayer(PlayerId.Left, new[] { CreateCard(Suit.Diamonds, Rank.King) }, new[] {
                    CreateCard(Suit.Diamonds, Rank.Two), CreateCard(Suit.Diamonds, Rank.Three), CreateCard(Suit.Diamonds, Rank.Four) }),
                CreatePlayer(PlayerId.Right, status: PlayerStatus.Eliminated), phase: GamePhase.AwaitingTurnStart, skips: 1,
                drawPile: new[] { CreateCard(Suit.Clubs, Rank.Ace), CreateCard(Suit.Hearts, Rank.Ace) });
            ActionResult result = GameRules.BeginTurn(state);
            Assert.That(result.State.DrawPileCount, Is.EqualTo(1));
            Assert.That(result.State.Winners, Is.EqualTo(new[] { PlayerId.Left }));
            Assert.That(result.State.IsEnded, Is.True);
            Assert.That(result.Events.Select(e => e.GetType()), Is.EqualTo(new[] { typeof(TurnStarted), typeof(CardDrawn), typeof(PlayerEliminated), typeof(PlayersWon) }));
        }

        /// <summary>使用随机合法行动模拟三千场完整对局，并记录失败种子及行动历史。</summary>
        [Test]
        public void ThreeThousandSeededGamesTerminateAndConserveCards()
        {
            const int gameCount = 3000;
            const int maxTurns = 500;
            int longest = 0;
            int earlyLastSurvivorWins = 0;
            for (int seed = 0; seed < gameCount; seed++)
            {
                var history = new StringBuilder();
                var random = new Random(seed ^ 0x35A19);
                GameState state = GameFactory.CreateGame(seed);
                try
                {
                    while (!state.IsEnded && state.TurnNumber < maxTurns)
                    {
                        ActionResult turn = GameRules.BeginTurn(state);
                        Assert.That(turn.Succeeded, Is.True);
                        state = turn.State;
                        history.AppendLine($"回合 {state.TurnNumber}：{string.Join(",", turn.Events.Select(e => e.GetType().Name))}");
                        AssertInvariants(state);
                        if (state.Phase != GamePhase.AwaitingAction) continue;

                        // 随机决策只接收当前玩家的可见信息和合法行动，不读取其他玩家的手牌。
                        IReadOnlyList<GameAction> legal = GameRules.GetObservation(state, state.CurrentPlayerId.Value).LegalActions;
                        Assert.That(legal.Count, Is.GreaterThan(0));
                        GameAction action = legal[random.Next(legal.Count)];
                        history.AppendLine(DescribeAction(action));
                        ActionResult result = GameRules.ApplyAction(state, action);
                        Assert.That(result.Succeeded, Is.True);
                        state = result.State;
                        history.AppendLine(string.Join(",", result.Events.Select(e => e.GetType().Name)));
                        AssertInvariants(state);
                    }
                    Assert.That(state.IsEnded, Is.True, "超过诊断回合上限。");
                    Assert.That(state.Winners, Is.Not.Empty);
                    if (state.DrawPileCount > 0) earlyLastSurvivorWins++;
                    longest = Math.Max(longest, state.TurnNumber);
                }
                catch (Exception exception)
                {
                    Assert.Fail($"种子 {seed}，回合 {state.TurnNumber}：{exception}\n{history}");
                }
            }
            TestContext.WriteLine($"{gameCount} 局全部结束，最长 {longest} 回合，牌堆未空的最后存活胜利 {earlyLastSurvivorWins} 局。");
        }

        /// <summary>在每次状态转换后检查牌区守恒、玩家轮转和牌堆未空时的手牌下界。</summary>
        /// <param name="state">需要校验的状态快照。</param>
        private static void AssertInvariants(GameState state)
        {
            state.AssertCardConservation();
            Assert.That(state.Players.All(p => p.Field.Count == 3 && p.FieldCount <= 3), Is.True);
            Assert.That(state.Players.Where(p => p.Status == PlayerStatus.Eliminated).All(p => p.TotalCardCount == 0), Is.True);
            if (state.DrawPileCount > 0)
            {
                Assert.That(state.Players.Where(p => p.Status != PlayerStatus.Eliminated).All(p => p.Hand.Count >= 5), Is.True);
            }
            if (state.IsEnded) Assert.That(state.CurrentPlayerId, Is.Null);
            else
            {
                Assert.That(state.ActivePlayerCount, Is.GreaterThanOrEqualTo(2));
                Assert.That(state.GetPlayer(state.CurrentPlayerId.Value).Status, Is.EqualTo(PlayerStatus.Active));
                Assert.That(state.ConsecutiveSkips, Is.LessThan(state.ActivePlayerCount));
            }
        }

        /// <summary>生成包含实体牌编号的行动记录，便于用相同种子复现失败。</summary>
        /// <param name="action">本次随机选中的合法行动。</param>
        /// <returns>具有玩家、动作及相关卡牌编号的日志文本。</returns>
        private static string DescribeAction(GameAction action)
        {
            switch (action)
            {
                case DeployAction d: return $"{d.ActorId} 上阵 {d.CardId} -> {d.FieldSlot}";
                case AttackAction a: return $"{a.ActorId} {a.AttackerCardId} 攻击 {a.TargetPlayerId} {a.TargetCardId}";
                default: return $"{action.ActorId} 跳过";
            }
        }
    }
}
