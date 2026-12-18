using System;
using System.Collections.Generic;

namespace ReverseCards.Core
{
    public enum Suit
    {
        Spades,
        Clubs,
        Hearts,
        Diamonds,
        None
    }

    public enum Rank
    {
        Two = 2, Three, Four, Five, Six, Seven, Eight, Nine, Ten,
        Jack, Queen, King, Ace, Joker
    }

    public enum CardColor { None, Black, Red }
    public enum OrderDirection { Ascending, Descending }

    public readonly struct CardId : IEquatable<CardId>
    {
        public int Value { get; }

        /// <summary>创建标准牌组中的实体牌编号。</summary>
        /// <param name="value">从 0 到 53 的唯一编号。</param>
        public CardId(int value)
        {
            if (value < 0 || value >= CardDeck.CardCount)
                throw new ArgumentOutOfRangeException(nameof(value));
            Value = value;
        }

        /// <summary>判断两个编号是否标识同一张实体牌。</summary>
        /// <param name="other">待比较的编号。</param>
        /// <returns>编号相同时返回 true。</returns>
        public bool Equals(CardId other) => Value == other.Value;

        /// <summary>判断对象是否为相同的实体牌编号。</summary>
        /// <param name="obj">待比较的对象。</param>
        /// <returns>编号相同时返回 true。</returns>
        public override bool Equals(object obj) => obj is CardId other && Equals(other);

        /// <summary>获取用于集合查找的编号哈希值。</summary>
        /// <returns>实体牌编号的哈希值。</returns>
        public override int GetHashCode() => Value;

        /// <summary>获取实体牌编号的日志文本。</summary>
        /// <returns>编号的字符串形式。</returns>
        public override string ToString() => Value.ToString();
    }

    public sealed class Card
    {
        public CardId Id { get; }
        public Suit Suit { get; }
        public Rank Rank { get; }
        public CardColor Color { get; }
        public bool IsJoker => Rank == Rank.Joker;

        /// <summary>根据实体编号推导固定的牌面属性，避免编号与牌面不一致。</summary>
        /// <param name="id">实体牌唯一编号。</param>
        internal Card(CardId id)
        {
            Id = id;
            if (id.Value >= 52)
            {
                Suit = Suit.None;
                Rank = Rank.Joker;
                Color = CardColor.None;
                return;
            }

            Suit = (Suit)(id.Value / 13);
            Rank = (Rank)(id.Value % 13 + (int)Rank.Two);
            Color = Suit == Suit.Hearts || Suit == Suit.Diamonds ? CardColor.Red : CardColor.Black;
        }
    }

    public static class CardDeck
    {
        public const int CardCount = 54;

        /// <summary>生成包含四种花色及两张独立 Joker 的标准牌组。</summary>
        /// <returns>按实体编号排列的 54 张牌。</returns>
        public static IReadOnlyList<Card> CreateStandardDeck()
        {
            var cards = new Card[CardCount];
            for (int i = 0; i < cards.Length; i++)
                cards[i] = new Card(new CardId(i));
            return Array.AsReadOnly(cards);
        }

        /// <summary>使用指定随机数生成器执行无偏的 Fisher-Yates 洗牌。</summary>
        /// <param name="random">本局使用的随机数生成器。</param>
        /// <returns>洗牌后的实体牌列表，列表末尾为牌堆顶。</returns>
        internal static List<Card> Shuffle(Random random)
        {
            var cards = new List<Card>(CreateStandardDeck());
            for (int i = cards.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                Card temporary = cards[i];
                cards[i] = cards[j];
                cards[j] = temporary;
            }
            return cards;
        }
    }

    public static class CardRules
    {
        /// <summary>判断两张场牌的牌面属性是否允许攻击。</summary>
        /// <param name="attacker">攻击牌。</param>
        /// <param name="target">目标牌。</param>
        /// <param name="order">当前全局牌序。</param>
        /// <returns>满足颜色、大小或 Joker 专用规则时返回 true。</returns>
        public static bool CanAttack(Card attacker, Card target, OrderDirection order)
        {
            if (attacker == null || target == null || attacker.Id.Equals(target.Id)) return false;
            if (attacker.IsJoker) return true;
            if (target.IsJoker || attacker.Color == target.Color) return false;

            return order == OrderDirection.Ascending
                ? attacker.Rank >= target.Rank
                : attacker.Rank <= target.Rank;
        }

        /// <summary>判断合法攻击是否需要触发一次全局反转。</summary>
        /// <param name="attacker">攻击牌。</param>
        /// <param name="target">目标牌。</param>
        /// <returns>两张不同 Joker 或等值异色普通牌时返回 true。</returns>
        public static bool TriggersReversal(Card attacker, Card target)
        {
            if (attacker == null || target == null || attacker.Id.Equals(target.Id)) return false;
            return (attacker.IsJoker && target.IsJoker) ||
                (!attacker.IsJoker && !target.IsJoker && attacker.Color != target.Color && attacker.Rank == target.Rank);
        }
    }
}
