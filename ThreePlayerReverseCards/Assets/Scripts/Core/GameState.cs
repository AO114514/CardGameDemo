using System;
using System.Collections.Generic;
using System.Linq;

namespace ReverseCards.Core
{
    public enum PlayerId { Human, Left, Right }
    public enum PlayerType { Human, AI }
    public enum PlayerStatus { Active, Eliminated, Winner }
    public enum GamePhase { AwaitingTurnStart, AwaitingAction, Ended }

    public sealed class PlayerState
    {
        public const int FieldCapacity = 3;
        public PlayerId Id { get; }
        public PlayerType Type { get; }
        public PlayerStatus Status { get; internal set; }
        public IReadOnlyList<Card> Hand { get; }
        public IReadOnlyList<Card> Field { get; }
        public int FieldCount => Field.Count(card => card != null);
        public int TotalCardCount => Hand.Count + FieldCount;
        public bool IsFullFormation => Status == PlayerStatus.Active && (Hand.Count == 0 || FieldCount == FieldCapacity);

        internal List<Card> MutableHand { get; }
        internal Card[] MutableField { get; }

        /// <summary>创建玩家状态并复制其牌区，空场位使用 null 表示。</summary>
        /// <param name="id">固定座位编号。</param>
        /// <param name="type">真人或 AI 玩家类型。</param>
        /// <param name="status">当前玩家状态。</param>
        /// <param name="hand">玩家手牌。</param>
        /// <param name="field">三个场牌位置。</param>
        internal PlayerState(PlayerId id, PlayerType type, PlayerStatus status, IEnumerable<Card> hand, IEnumerable<Card> field)
        {
            Id = id;
            Type = type;
            Status = status;
            MutableHand = new List<Card>(hand);
            MutableField = field.ToArray();
            if (MutableField.Length != FieldCapacity) throw new ArgumentException("场牌区必须恰有三个位置。", nameof(field));
            Hand = MutableHand.AsReadOnly();
            Field = Array.AsReadOnly(MutableField);
        }

        /// <summary>复制玩家状态，供下一次结算独立修改。</summary>
        /// <returns>牌区独立的玩家状态副本。</returns>
        internal PlayerState Copy() => new PlayerState(Id, Type, Status, Hand, Field);
    }

    public sealed class GameState
    {
        public const int PlayerCount = 3;
        public const int InitialHandCount = 5;
        public int Seed { get; }
        public int TurnNumber { get; internal set; }
        public PlayerId? CurrentPlayerId { get; internal set; }
        public OrderDirection Order { get; internal set; }
        public int ConsecutiveSkips { get; internal set; }
        public GamePhase Phase { get; internal set; }
        public bool IsEnded => Phase == GamePhase.Ended;
        public int DrawPileCount => MutableDrawPile.Count;
        public IReadOnlyList<Card> DiscardPile { get; }
        public IReadOnlyList<Card> RemovedCards { get; }
        public IReadOnlyList<PlayerState> Players { get; }
        public int ActivePlayerCount => Players.Count(player => player.Status == PlayerStatus.Active);
        public IReadOnlyList<PlayerId> Winners => Array.AsReadOnly(Players.Where(p => p.Status == PlayerStatus.Winner).Select(p => p.Id).ToArray());

        internal List<Card> MutableDrawPile { get; }
        internal List<Card> MutableDiscardPile { get; }
        internal List<Card> MutableRemovedCards { get; }

        /// <summary>创建完整对局快照，复制所有可变牌区以隔离外部引用。</summary>
        /// <param name="seed">本局随机种子。</param>
        /// <param name="players">按固定座位排列的三名玩家。</param>
        /// <param name="drawPile">初始摸牌堆，末尾为牌堆顶。</param>
        /// <param name="discardPile">弃牌堆。</param>
        /// <param name="removedCards">判负后移出游戏的牌。</param>
        /// <param name="currentPlayerId">当前座位，结束后为空。</param>
        /// <param name="order">全局牌序。</param>
        /// <param name="consecutiveSkips">连续跳过次数。</param>
        /// <param name="phase">当前回合阶段。</param>
        /// <param name="turnNumber">已经开始的回合数。</param>
        internal GameState(int seed, IEnumerable<PlayerState> players, IEnumerable<Card> drawPile,
            IEnumerable<Card> discardPile, IEnumerable<Card> removedCards, PlayerId? currentPlayerId,
            OrderDirection order, int consecutiveSkips, GamePhase phase, int turnNumber)
        {
            Seed = seed;
            Players = Array.AsReadOnly(players.Select(player => player.Copy()).ToArray());
            MutableDrawPile = new List<Card>(drawPile);
            MutableDiscardPile = new List<Card>(discardPile);
            MutableRemovedCards = new List<Card>(removedCards);
            DiscardPile = MutableDiscardPile.AsReadOnly();
            RemovedCards = MutableRemovedCards.AsReadOnly();
            CurrentPlayerId = currentPlayerId;
            Order = order;
            ConsecutiveSkips = consecutiveSkips;
            Phase = phase;
            TurnNumber = turnNumber;
        }

        /// <summary>按照稳定座位编号查找玩家状态。</summary>
        /// <param name="id">目标座位编号。</param>
        /// <returns>指定玩家的只读状态。</returns>
        public PlayerState GetPlayer(PlayerId id) => Players[(int)id];

        /// <summary>构造独立的结算副本，保证提交行动前的快照保持不变。</summary>
        /// <returns>独立的可结算状态副本。</returns>
        internal GameState Copy() => new GameState(Seed, Players, MutableDrawPile, DiscardPile,
            RemovedCards, CurrentPlayerId, Order, ConsecutiveSkips, Phase, TurnNumber);

        /// <summary>检查每张实体牌是否恰好位于一个游戏区域。</summary>
        internal void AssertCardConservation()
        {
            IEnumerable<Card> allCards = MutableDrawPile.Concat(DiscardPile).Concat(RemovedCards)
                .Concat(Players.SelectMany(player => player.Hand.Concat(player.Field.Where(card => card != null))));
            var ids = new HashSet<CardId>();
            foreach (Card card in allCards)
            {
                if (card == null || !ids.Add(card.Id)) throw new InvalidOperationException("检测到空牌或重复实体牌。");
            }
            if (ids.Count != CardDeck.CardCount) throw new InvalidOperationException("对局中的实体牌数量必须为 54。");
        }
    }

    public static class GameFactory
    {
        /// <summary>创建已洗牌、发牌并随机决定首位玩家的新对局。</summary>
        /// <param name="seed">用于重复对局的随机种子。</param>
        /// <param name="randomFactory">可选的随机数生成器工厂，必须使用传入种子初始化。</param>
        /// <returns>等待首个回合开始的完整状态。</returns>
        public static GameState CreateGame(int seed, Func<int, Random> randomFactory = null)
        {
            Random random = randomFactory == null ? new Random(seed) : randomFactory(seed);
            if (random == null) throw new ArgumentException("随机数工厂不得返回 null。", nameof(randomFactory));
            List<Card> deck = CardDeck.Shuffle(random);
            var players = new PlayerState[GameState.PlayerCount];
            for (int seat = 0; seat < players.Length; seat++)
            {
                var hand = new List<Card>();
                for (int i = 0; i < GameState.InitialHandCount; i++)
                {
                    hand.Add(deck[deck.Count - 1]);
                    deck.RemoveAt(deck.Count - 1);
                }
                PlayerType type = seat == 0 ? PlayerType.Human : PlayerType.AI;
                players[seat] = new PlayerState((PlayerId)seat, type, PlayerStatus.Active, hand, new Card[PlayerState.FieldCapacity]);
            }

            var state = new GameState(seed, players, deck, Array.Empty<Card>(), Array.Empty<Card>(),
                (PlayerId)random.Next(players.Length), OrderDirection.Ascending, 0, GamePhase.AwaitingTurnStart, 0);
            state.AssertCardConservation();
            return state;
        }
    }
}
