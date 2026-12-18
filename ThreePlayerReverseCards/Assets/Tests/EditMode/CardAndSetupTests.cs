using System;
using System.Linq;
using NUnit.Framework;
using static ReverseCards.Core.Tests.RuleTestFixture;

namespace ReverseCards.Core.Tests
{
    public sealed class CardAndSetupTests
    {
        /// <summary>验证标准牌组、花色点数映射及两张 Joker 的实体唯一性。</summary>
        [Test]
        public void DeckContainsEveryPhysicalCard()
        {
            var deck = CardDeck.CreateStandardDeck();
            Assert.That(deck.Count, Is.EqualTo(54));
            Assert.That(deck.Select(c => c.Id).Distinct().Count(), Is.EqualTo(54));
            Assert.That(deck.Count(c => c.IsJoker), Is.EqualTo(2));
            Assert.That(deck.Count(c => c.Color == CardColor.Red), Is.EqualTo(26));
            Assert.That(deck.Count(c => c.Color == CardColor.Black), Is.EqualTo(26));
            foreach (Suit suit in new[] { Suit.Spades, Suit.Clubs, Suit.Hearts, Suit.Diamonds })
            {
                Card[] cards = deck.Where(c => c.Suit == suit).ToArray();
                Assert.That(cards.Length, Is.EqualTo(13));
                Assert.That(cards.Select(c => (int)c.Rank), Is.EqualTo(Enumerable.Range(2, 13)));
                CardColor expected = suit == Suit.Hearts || suit == Suit.Diamonds ? CardColor.Red : CardColor.Black;
                Assert.That(cards.All(c => c.Color == expected), Is.True);
            }
            Card[] jokers = deck.Where(c => c.IsJoker).ToArray();
            Assert.That(jokers[0].Id, Is.Not.EqualTo(jokers[1].Id));
            Assert.That(jokers.All(c => c.Color == CardColor.None && c.Suit == Suit.None), Is.True);
            Assert.Throws<ArgumentOutOfRangeException>(() => new CardId(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CardId(54));
        }

        /// <summary>验证同一种子可重复发牌和首位玩家，且初始状态满足规则。</summary>
        [Test]
        public void InitialGameIsDeterministicAndComplete()
        {
            GameState first = GameFactory.CreateGame(99);
            GameState same = GameFactory.CreateGame(99);
            Assert.That(first.Seed, Is.EqualTo(99));
            Assert.That(first.DrawPileCount, Is.EqualTo(39));
            Assert.That(first.CurrentPlayerId, Is.EqualTo(same.CurrentPlayerId));
            Assert.That(first.Order, Is.EqualTo(OrderDirection.Ascending));
            Assert.That(first.Phase, Is.EqualTo(GamePhase.AwaitingTurnStart));
            Assert.That(first.ConsecutiveSkips, Is.Zero);
            Assert.That(first.TurnNumber, Is.Zero);
            Assert.That(first.DiscardPile, Is.Empty);
            Assert.That(first.RemovedCards, Is.Empty);
            Assert.That(first.ActivePlayerCount, Is.EqualTo(3));
            Assert.That(first.Players.Count(p => p.Type == PlayerType.Human), Is.EqualTo(1));
            Assert.That(first.Players.Count(p => p.Type == PlayerType.AI), Is.EqualTo(2));
            Assert.That(first.MutableDrawPile.Select(c => c.Id), Is.EqualTo(same.MutableDrawPile.Select(c => c.Id)));
            foreach (PlayerState p in first.Players)
            {
                Assert.That(p.Hand.Count, Is.EqualTo(5));
                Assert.That(p.FieldCount, Is.Zero);
                Assert.That(p.Field.Count, Is.EqualTo(3));
                Assert.That(p.Hand.Select(c => c.Id), Is.EqualTo(same.GetPlayer(p.Id).Hand.Select(c => c.Id)));
            }
            first.AssertCardConservation();
        }

        /// <summary>验证洗牌和首位玩家可以使用注入的随机数工厂。</summary>
        [Test]
        public void RandomFactoryReceivesSeed()
        {
            int received = 0;
            GameState s = GameFactory.CreateGame(732, seed => { received = seed; return new Random(seed); });
            Assert.That(received, Is.EqualTo(732));
            Assert.That(s.Seed, Is.EqualTo(732));
            Assert.Throws<ArgumentException>(() => GameFactory.CreateGame(10, _ => null));
        }

        /// <summary>遍历所有牌面组合与正反序，验证普通牌和 Joker 的攻击关系。</summary>
        /// <param name="order">待测试的全局牌序。</param>
        [TestCase(OrderDirection.Ascending)]
        [TestCase(OrderDirection.Descending)]
        public void EveryAttackPairMatchesRulebook(OrderDirection order)
        {
            var deck = CardDeck.CreateStandardDeck();
            foreach (Card a in deck)
            foreach (Card b in deck)
            {
                bool distinct = !a.Id.Equals(b.Id);
                bool ordinaryAllowed = !a.IsJoker && !b.IsJoker && a.Color != b.Color &&
                    (order == OrderDirection.Ascending ? (int)a.Rank >= (int)b.Rank : (int)a.Rank <= (int)b.Rank);
                bool expected = distinct && (a.IsJoker || ordinaryAllowed);
                bool reverses = expected && ((a.IsJoker && b.IsJoker) || (!a.IsJoker && !b.IsJoker && a.Rank == b.Rank));
                Assert.That(CardRules.CanAttack(a, b, order), Is.EqualTo(expected), $"{a.Id} -> {b.Id}, {order}");
                Assert.That(CardRules.TriggersReversal(a, b), Is.EqualTo(reverses));
            }
            Assert.That(CardRules.CanAttack(null, CreateJoker(), order), Is.False);
        }

        /// <summary>验证开始回合只摸一张顶牌且不可重复开始。</summary>
        [Test]
        public void BeginTurnDrawsExactlyOneBeforeActions()
        {
            GameState state = GameFactory.CreateGame(123);
            PlayerId actor = state.CurrentPlayerId.Value;
            Card expected = state.MutableDrawPile.Last();
            Assert.That(GameRules.GetLegalActions(state), Is.Empty);
            Assert.That(GameRules.ApplyAction(state, new SkipAction(actor)).Error, Is.EqualTo(ActionError.WrongPhase));
            ActionResult result = GameRules.BeginTurn(state);
            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.Events.Select(e => e.GetType()), Is.EqualTo(new[] { typeof(TurnStarted), typeof(CardDrawn) }));
            Assert.That(((CardDrawn)result.Events[1]).Card.Id, Is.EqualTo(expected.Id));
            Assert.That(result.State.GetPlayer(actor).Hand.Count, Is.EqualTo(6));
            Assert.That(result.State.DrawPileCount, Is.EqualTo(38));
            Assert.That(result.State.TurnNumber, Is.EqualTo(1));
            Assert.That(result.State.Phase, Is.EqualTo(GamePhase.AwaitingAction));
            Assert.That(GameRules.BeginTurn(result.State).Error, Is.EqualTo(ActionError.WrongPhase));
            Assert.That(state.DrawPileCount, Is.EqualTo(39));
            Assert.That(state.GetPlayer(actor).Hand.Count, Is.EqualTo(5));
        }

        /// <summary>验证玩家观察接口只返回自己的手牌及公开信息，非当前玩家无法获得他人合法行动。</summary>
        [Test]
        public void ObservationDoesNotExposeOpponentsHiddenCards()
        {
            GameState state = GameRules.BeginTurn(GameFactory.CreateGame(42)).State;
            foreach (PlayerState player in state.Players)
            {
                PlayerObservation view = GameRules.GetObservation(state, player.Id);
                Assert.That(view.OwnHand.Select(c => c.Id), Is.EqualTo(player.Hand.Select(c => c.Id)));
                Assert.That(view.DrawPileCount, Is.EqualTo(state.DrawPileCount));
                foreach (PublicPlayerState publicPlayer in view.Players)
                {
                    PlayerState actual = state.GetPlayer(publicPlayer.Id);
                    Assert.That(publicPlayer.HandCount, Is.EqualTo(actual.Hand.Count));
                    Assert.That(publicPlayer.Field, Is.EqualTo(actual.Field));
                }
                if (state.CurrentPlayerId == player.Id)
                {
                    Assert.That(view.LegalActions.Count, Is.EqualTo(GameRules.GetLegalActions(state).Count));
                    Assert.That(view.LegalActions.All(action => action.ActorId == player.Id), Is.True);
                }
                else Assert.That(view.LegalActions, Is.Empty);

                Assert.Throws<NotSupportedException>(() => ((System.Collections.Generic.IList<Card>)view.OwnHand).Clear());
            }
        }
    }
}
