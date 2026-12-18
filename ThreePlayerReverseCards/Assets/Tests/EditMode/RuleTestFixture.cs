using System;
using System.Collections.Generic;
using System.Linq;

namespace ReverseCards.Core.Tests
{
    internal static class RuleTestFixture
    {
        /// <summary>根据花色和点数取得测试用实体牌。</summary>
        /// <param name="suit">普通牌花色。</param>
        /// <param name="rank">普通牌点数。</param>
        /// <returns>对应的实体牌。</returns>
        internal static Card CreateCard(Suit suit, Rank rank) => new Card(new CardId((int)suit * 13 + (int)rank - (int)Rank.Two));

        /// <summary>依据唯一编号选择一张 Joker。</summary>
        /// <param name="second">是否选择第二张 Joker。</param>
        /// <returns>选定的 Joker 实体牌。</returns>
        internal static Card CreateJoker(bool second = false) => new Card(new CardId(second ? 53 : 52));

        /// <summary>建立指定手牌和场牌的测试玩家。</summary>
        /// <param name="id">固定座位编号。</param>
        /// <param name="hand">初始手牌，为空时使用空列表。</param>
        /// <param name="field">场牌按位置排列，不足三个位置时保留空位。</param>
        /// <param name="status">测试中的玩家状态。</param>
        /// <returns>测试用玩家状态。</returns>
        internal static PlayerState CreatePlayer(PlayerId id, Card[] hand = null, Card[] field = null, PlayerStatus status = PlayerStatus.Active)
        {
            var slots = new Card[PlayerState.FieldCapacity];
            if (field != null) Array.Copy(field, slots, field.Length);
            return new PlayerState(id, id == PlayerId.Human ? PlayerType.Human : PlayerType.AI,
                status, hand ?? Array.Empty<Card>(), slots);
        }

        /// <summary>创建保留全部 54 张实体牌的边界测试快照，将未指定的牌放入弃牌堆。</summary>
        /// <param name="human">真人座位状态。</param>
        /// <param name="left">左侧座位状态。</param>
        /// <param name="right">右侧座位状态。</param>
        /// <param name="current">当前行动玩家。</param>
        /// <param name="phase">回合阶段。</param>
        /// <param name="order">当前牌序。</param>
        /// <param name="skips">连续跳过次数。</param>
        /// <param name="drawPile">测试所需的摸牌堆，末尾为顶牌。</param>
        /// <param name="removedCards">已经移出游戏的实体牌。</param>
        /// <returns>用于独立验证单条规则的状态快照。</returns>
        internal static GameState CreateState(PlayerState human, PlayerState left, PlayerState right,
            PlayerId current = PlayerId.Human, GamePhase phase = GamePhase.AwaitingAction,
            OrderDirection order = OrderDirection.Ascending, int skips = 0,
            Card[] drawPile = null, Card[] removedCards = null)
        {
            Card[] draw = drawPile ?? Array.Empty<Card>();
            Card[] removed = removedCards ?? Array.Empty<Card>();
            var players = new[] { human, left, right };
            var used = new HashSet<CardId>(players.SelectMany(p => p.Hand.Concat(p.Field.Where(c => c != null)))
                .Concat(draw).Concat(removed).Select(c => c.Id));
            Card[] discard = CardDeck.CreateStandardDeck().Where(card => !used.Contains(card.Id)).ToArray();
            var state = new GameState(0, players, draw, discard, removed, current, order, skips, phase, 7);
            state.AssertCardConservation();
            return state;
        }
    }
}
