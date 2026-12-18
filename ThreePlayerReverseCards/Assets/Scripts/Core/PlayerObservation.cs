using System;
using System.Collections.Generic;
using System.Linq;

namespace ReverseCards.Core
{
    public sealed class PublicPlayerState
    {
        public PlayerId Id { get; }
        public PlayerType Type { get; }
        public PlayerStatus Status { get; }
        public int HandCount { get; }
        public IReadOnlyList<Card> Field { get; }

        /// <summary>提取允许其他玩家查看的座位、状态、手牌数量和场牌。</summary>
        /// <param name="player">可信核心中的完整玩家状态。</param>
        internal PublicPlayerState(PlayerState player)
        {
            Id = player.Id;
            Type = player.Type;
            Status = player.Status;
            HandCount = player.Hand.Count;
            Field = Array.AsReadOnly(player.Field.ToArray());
        }
    }

    public sealed class PlayerObservation
    {
        public PlayerId ViewerId { get; }
        public PlayerId? CurrentPlayerId { get; }
        public GamePhase Phase { get; }
        public OrderDirection Order { get; }
        public int TurnNumber { get; }
        public int DrawPileCount { get; }
        public int DiscardCount { get; }
        public int RemovedCount { get; }
        public int ConsecutiveSkips { get; }
        public IReadOnlyList<Card> OwnHand { get; }
        public IReadOnlyList<PublicPlayerState> Players { get; }
        public IReadOnlyList<GameAction> LegalActions { get; }

        /// <summary>构造可提供给指定玩家或 AI 的受限快照，不持有完整对局或对手手牌引用。</summary>
        /// <param name="state">可信核心中的完整对局快照。</param>
        /// <param name="viewerId">观察者座位编号。</param>
        /// <param name="legalActions">属于观察者当前回合的合法行动。</param>
        internal PlayerObservation(GameState state, PlayerId viewerId, IReadOnlyList<GameAction> legalActions)
        {
            ViewerId = viewerId;
            CurrentPlayerId = state.CurrentPlayerId;
            Phase = state.Phase;
            Order = state.Order;
            TurnNumber = state.TurnNumber;
            DrawPileCount = state.DrawPileCount;
            DiscardCount = state.DiscardPile.Count;
            RemovedCount = state.RemovedCards.Count;
            ConsecutiveSkips = state.ConsecutiveSkips;
            OwnHand = Array.AsReadOnly(state.GetPlayer(viewerId).Hand.ToArray());
            Players = Array.AsReadOnly(state.Players.Select(p => new PublicPlayerState(p)).ToArray());
            LegalActions = Array.AsReadOnly(legalActions.ToArray());
        }
    }
}
