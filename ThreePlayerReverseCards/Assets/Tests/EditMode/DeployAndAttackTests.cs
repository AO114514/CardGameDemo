using System;
using System.Linq;
using NUnit.Framework;
using static ReverseCards.Core.Tests.RuleTestFixture;

namespace ReverseCards.Core.Tests
{
    public sealed class DeployAndAttackTests
    {
        /// <summary>验证上阵移动实体牌、保留空场位、重置计数和推进回合。</summary>
        [Test]
        public void DeployMovesCardToExactSlotWithoutChangingInput()
        {
            Card hand = CreateCard(Suit.Hearts, Rank.Eight);
            GameState state = CreateState(CreatePlayer(PlayerId.Human, new[] { hand }),
                CreatePlayer(PlayerId.Left, new[] { CreateCard(Suit.Spades, Rank.Two) }),
                CreatePlayer(PlayerId.Right, new[] { CreateCard(Suit.Clubs, Rank.Two) }), skips: 2);
            var legal = GameRules.GetLegalActions(state);
            Assert.That(legal.OfType<DeployAction>().Select(a => a.FieldSlot), Is.EqualTo(new[] { 0, 1, 2 }));
            Assert.That(legal.OfType<SkipAction>(), Is.Empty);
            ActionResult result = GameRules.ApplyAction(state, new DeployAction(PlayerId.Human, hand.Id, 2));
            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.State.GetPlayer(PlayerId.Human).Field[2], Is.SameAs(hand));
            Assert.That(result.State.GetPlayer(PlayerId.Human).Hand, Is.Empty);
            Assert.That(result.State.GetPlayer(PlayerId.Human).Field[0], Is.Null);
            Assert.That(result.State.ConsecutiveSkips, Is.Zero);
            Assert.That(result.State.CurrentPlayerId, Is.EqualTo(PlayerId.Left));
            Assert.That(result.State.Phase, Is.EqualTo(GamePhase.AwaitingTurnStart));
            Assert.That(result.Events.Select(e => e.GetType()), Is.EqualTo(new[] { typeof(CardDeployed), typeof(TurnAdvanced) }));
            Assert.That(((CardDeployed)result.Events[0]).FieldSlot, Is.EqualTo(2));
            Assert.That(state.GetPlayer(PlayerId.Human).Hand.Single(), Is.SameAs(hand));
            Assert.That(state.GetPlayer(PlayerId.Human).FieldCount, Is.Zero);
            Assert.That(state.ConsecutiveSkips, Is.EqualTo(2));
            Assert.That(GameRules.ApplyAction(result.State, new DeployAction(PlayerId.Human, hand.Id, 1)).Error, Is.EqualTo(ActionError.WrongPhase));
        }

        /// <summary>验证场位已满、错误玩家、错误牌及越界场位均无法上阵。</summary>
        [Test]
        public void InvalidDeployDoesNotConsumeAction()
        {
            Card hand = CreateCard(Suit.Hearts, Rank.Eight);
            Card opponentHand = CreateCard(Suit.Spades, Rank.Two);
            GameState state = CreateState(CreatePlayer(PlayerId.Human, new[] { hand }, new[] { CreateCard(Suit.Clubs, Rank.Three) }),
                CreatePlayer(PlayerId.Left, new[] { opponentHand }), CreatePlayer(PlayerId.Right, new[] { CreateJoker() }));
            AssertRejected(state, new DeployAction(PlayerId.Human, hand.Id, 0), ActionError.FieldSlotOccupied);
            AssertRejected(state, new DeployAction(PlayerId.Human, hand.Id, -1), ActionError.InvalidFieldSlot);
            AssertRejected(state, new DeployAction(PlayerId.Human, hand.Id, 3), ActionError.InvalidFieldSlot);
            AssertRejected(state, new DeployAction(PlayerId.Left, opponentHand.Id, 1), ActionError.NotCurrentPlayer);
            AssertRejected(state, new DeployAction(PlayerId.Human, opponentHand.Id, 1), ActionError.CardNotInHand);
            AssertRejected(state, null, ActionError.InvalidAction);

            GameState full = CreateState(CreatePlayer(PlayerId.Human, new[] { hand }, new[] {
                CreateCard(Suit.Clubs, Rank.Three), CreateCard(Suit.Clubs, Rank.Four), CreateCard(Suit.Clubs, Rank.Five) }),
                CreatePlayer(PlayerId.Left, new[] { opponentHand }), CreatePlayer(PlayerId.Right, new[] { CreateJoker() }));
            Assert.That(GameRules.GetLegalActions(full).OfType<DeployAction>(), Is.Empty);
        }

        /// <summary>验证死局必须同时满足全员满阵、无 Joker、场牌同色的约束。</summary>
        [Test]
        public void DeadlockPreviewRequiresAllConditions()
        {
            Card red = CreateCard(Suit.Hearts, Rank.Eight);
            Card black = CreateCard(Suit.Spades, Rank.Eight);
            Card joker = CreateJoker();
            var human = CreatePlayer(PlayerId.Human, new[] { red, black, joker }, new[] { CreateCard(Suit.Hearts, Rank.Two), CreateCard(Suit.Hearts, Rank.Three) });
            var left = CreatePlayer(PlayerId.Left, new[] { CreateCard(Suit.Spades, Rank.Ace) }, new[] { CreateCard(Suit.Diamonds, Rank.Two), CreateCard(Suit.Diamonds, Rank.Three), CreateCard(Suit.Diamonds, Rank.Four) });
            var right = CreatePlayer(PlayerId.Right, new[] { CreateCard(Suit.Clubs, Rank.Ace) }, new[] { CreateCard(Suit.Hearts, Rank.Four), CreateCard(Suit.Hearts, Rank.Five), CreateCard(Suit.Hearts, Rank.Six) });
            GameState blocked = CreateState(human, left, right, skips: 2);
            var redDeploy = new DeployAction(PlayerId.Human, red.Id, 2);
            AssertRejected(blocked, redDeploy, ActionError.WouldCreateDeadlock);
            Assert.That(GameRules.GetLegalActions(blocked).OfType<DeployAction>().Select(a => a.CardId), Is.EquivalentTo(new[] { black.Id, joker.Id }));
            Assert.That(blocked.GetPlayer(PlayerId.Human).FieldCount, Is.EqualTo(2));
            Assert.That(blocked.GetPlayer(PlayerId.Human).Hand.Count, Is.EqualTo(3));
            Assert.That(blocked.ConsecutiveSkips, Is.EqualTo(2));

            var notFull = CreatePlayer(PlayerId.Right, right.Hand.ToArray(), right.Field.Take(2).ToArray());
            Assert.That(GameRules.ValidateAction(CreateState(human, left, notFull), redDeploy), Is.EqualTo(ActionError.None));
            var jokerField = CreatePlayer(PlayerId.Right, right.Hand.ToArray(), new[] { right.Field[0], right.Field[1], CreateJoker(true) });
            Assert.That(GameRules.ValidateAction(CreateState(human, left, jokerField), redDeploy), Is.EqualTo(ActionError.None));
            var mixedField = CreatePlayer(PlayerId.Right, right.Hand.ToArray(), new[] { right.Field[0], right.Field[1], CreateCard(Suit.Clubs, Rank.King) });
            Assert.That(GameRules.ValidateAction(CreateState(human, left, mixedField), redDeploy), Is.EqualTo(ActionError.None));
        }

        /// <summary>验证手牌耗尽也属于满阵，且淘汰玩家和移出区的牌不影响死局判定。</summary>
        [Test]
        public void FullFormationIncludesEmptyHandAndExcludesEliminatedPlayers()
        {
            Card candidate = CreateCard(Suit.Hearts, Rank.Eight);
            var human = CreatePlayer(PlayerId.Human, new[] { candidate });
            var left = CreatePlayer(PlayerId.Left, field: new[] { CreateCard(Suit.Diamonds, Rank.Two) });
            var right = CreatePlayer(PlayerId.Right, status: PlayerStatus.Eliminated);
            GameState state = CreateState(human, left, right, removedCards: new[] { CreateJoker(), CreateCard(Suit.Spades, Rank.Three) });
            Assert.That(state.GetPlayer(PlayerId.Left).IsFullFormation, Is.True);
            Assert.That(state.GetPlayer(PlayerId.Right).IsFullFormation, Is.False);
            AssertRejected(state, new DeployAction(PlayerId.Human, candidate.Id, 0), ActionError.WouldCreateDeadlock);
        }

        /// <summary>验证攻击双方同时弃牌、等值反转和事件顺序。</summary>
        /// <param name="initialOrder">攻击前的牌序。</param>
        /// <param name="expectedOrder">攻击结算后的牌序。</param>
        [TestCase(OrderDirection.Ascending, OrderDirection.Descending)]
        [TestCase(OrderDirection.Descending, OrderDirection.Ascending)]
        public void EqualAttackReversesOnceAndDiscardsTogether(OrderDirection initialOrder, OrderDirection expectedOrder)
        {
            Card attacker = CreateCard(Suit.Hearts, Rank.Eight), target = CreateCard(Suit.Spades, Rank.Eight);
            GameState state = CreateState(CreatePlayer(PlayerId.Human, new[] { CreateCard(Suit.Hearts, Rank.Two) }, new[] { null, attacker }),
                CreatePlayer(PlayerId.Left, new[] { CreateCard(Suit.Clubs, Rank.Three) }, new[] { null, null, target }),
                CreatePlayer(PlayerId.Right, new[] { CreateJoker() }), order: initialOrder, skips: 2);
            ActionResult result = GameRules.ApplyAction(state, new AttackAction(PlayerId.Human, attacker.Id, PlayerId.Left, target.Id));
            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.State.Order, Is.EqualTo(expectedOrder));
            Assert.That(result.State.ConsecutiveSkips, Is.Zero);
            Assert.That(result.State.DiscardPile.Skip(state.DiscardPile.Count).Select(c => c.Id), Is.EqualTo(new[] { attacker.Id, target.Id }));
            Assert.That(result.State.GetPlayer(PlayerId.Human).Field[1], Is.Null);
            Assert.That(result.State.GetPlayer(PlayerId.Left).Field[2], Is.Null);
            Assert.That(result.Events.Select(e => e.GetType()), Is.EqualTo(new[] { typeof(AttackResolved), typeof(CardsDiscarded), typeof(OrderReversed), typeof(TurnAdvanced) }));
            var attack = (AttackResolved)result.Events[0];
            Assert.That(attack.AttackerSlot, Is.EqualTo(1));
            Assert.That(attack.TargetSlot, Is.EqualTo(2));
            Assert.That(((CardsDiscarded)result.Events[1]).Cards.Count, Is.EqualTo(2));
            Assert.That(((OrderReversed)result.Events[2]).PreviousOrder, Is.EqualTo(initialOrder));
            Assert.That(((OrderReversed)result.Events[2]).NewOrder, Is.EqualTo(expectedOrder));
            Assert.That(state.GetPlayer(PlayerId.Human).Field[1], Is.SameAs(attacker));
            Assert.That(state.GetPlayer(PlayerId.Left).Field[2], Is.SameAs(target));
        }

        /// <summary>验证不同点数攻击与 Joker 攻击普通牌不会反转，Joker 互攻会反转。</summary>
        /// <param name="jokerAttacker">攻击方是否为 Joker。</param>
        /// <param name="jokerTarget">目标方是否为 Joker。</param>
        /// <param name="reverses">是否应触发反转。</param>
        [TestCase(false, false, false)]
        [TestCase(true, false, false)]
        [TestCase(true, true, true)]
        public void AttackReversalDependsOnCardPair(bool jokerAttacker, bool jokerTarget, bool reverses)
        {
            Card attacker = jokerAttacker ? CreateJoker() : CreateCard(Suit.Hearts, Rank.King);
            Card defender = jokerTarget ? CreateJoker(true) : CreateCard(Suit.Spades, Rank.Three);
            GameState state = CreateState(CreatePlayer(PlayerId.Human, new[] { CreateCard(Suit.Hearts, Rank.Two) }, new[] { attacker }),
                CreatePlayer(PlayerId.Left, new[] { CreateCard(Suit.Clubs, Rank.Four) }, new[] { defender }),
                CreatePlayer(PlayerId.Right, new[] { CreateCard(Suit.Diamonds, Rank.Ace) }));
            ActionResult result = GameRules.ApplyAction(state, new AttackAction(PlayerId.Human, attacker.Id, PlayerId.Left, defender.Id));
            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.Events.OfType<OrderReversed>().Count(), Is.EqualTo(reverses ? 1 : 0));
            Assert.That(result.State.Order, Is.EqualTo(reverses ? OrderDirection.Descending : OrderDirection.Ascending));
        }

        /// <summary>验证攻击限制及合法行动列表不会包含无效目标。</summary>
        [Test]
        public void AttackRequiresOwnedFieldAndActiveOpponent()
        {
            Card attacker = CreateCard(Suit.Spades, Rank.King), hand = CreateCard(Suit.Hearts, Rank.Two);
            Card sameColor = CreateCard(Suit.Clubs, Rank.Three), valid = CreateCard(Suit.Diamonds, Rank.Three), joker = CreateJoker();
            Card hidden = CreateCard(Suit.Diamonds, Rank.Two);
            GameState state = CreateState(CreatePlayer(PlayerId.Human, new[] { hand }, new[] { attacker }),
                CreatePlayer(PlayerId.Left, new[] { hidden }, new[] { sameColor, valid, joker }),
                CreatePlayer(PlayerId.Right, status: PlayerStatus.Eliminated), removedCards: new[] { CreateJoker(true) });
            AssertRejected(state, new AttackAction(PlayerId.Human, attacker.Id, PlayerId.Human, attacker.Id), ActionError.InvalidAttackTarget);
            AssertRejected(state, new AttackAction(PlayerId.Human, attacker.Id, PlayerId.Right, CreateJoker(true).Id), ActionError.InvalidAttackTarget);
            AssertRejected(state, new AttackAction(PlayerId.Human, hand.Id, PlayerId.Left, valid.Id), ActionError.AttackerNotInField);
            AssertRejected(state, new AttackAction(PlayerId.Human, attacker.Id, PlayerId.Left, hidden.Id), ActionError.TargetNotInField);
            AssertRejected(state, new AttackAction(PlayerId.Human, attacker.Id, PlayerId.Left, sameColor.Id), ActionError.AttackNotAllowed);
            AssertRejected(state, new AttackAction(PlayerId.Human, attacker.Id, PlayerId.Left, joker.Id), ActionError.AttackNotAllowed);
            Assert.That(GameRules.GetLegalActions(state).OfType<AttackAction>().Single().TargetCardId, Is.EqualTo(valid.Id));
        }

        /// <summary>断言非法行动保留原状态及事件集合为空。</summary>
        /// <param name="state">原始状态快照。</param>
        /// <param name="action">待验证的非法行动。</param>
        /// <param name="error">预期拒绝原因。</param>
        private static void AssertRejected(GameState state, GameAction action, ActionError error)
        {
            ActionResult result = GameRules.ApplyAction(state, action);
            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Error, Is.EqualTo(error));
            Assert.That(result.State, Is.SameAs(state));
            Assert.That(result.Events, Is.Empty);
        }
    }
}
