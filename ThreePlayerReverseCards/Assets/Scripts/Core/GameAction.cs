namespace ReverseCards.Core
{
    public abstract class GameAction
    {
        public PlayerId ActorId { get; }

        /// <summary>绑定行动所属的玩家。</summary>
        /// <param name="actorId">发起行动的座位编号。</param>
        internal GameAction(PlayerId actorId) => ActorId = actorId;
    }

    public sealed class DeployAction : GameAction
    {
        public CardId CardId { get; }
        public int FieldSlot { get; }

        /// <summary>创建将指定手牌放入指定场位的行动。</summary>
        /// <param name="actorId">上阵玩家。</param>
        /// <param name="cardId">待上阵的实体牌编号。</param>
        /// <param name="fieldSlot">目标场位索引，从 0 开始。</param>
        public DeployAction(PlayerId actorId, CardId cardId, int fieldSlot) : base(actorId)
        {
            CardId = cardId;
            FieldSlot = fieldSlot;
        }
    }

    public sealed class AttackAction : GameAction
    {
        public CardId AttackerCardId { get; }
        public PlayerId TargetPlayerId { get; }
        public CardId TargetCardId { get; }

        /// <summary>创建针对其他玩家指定场牌的攻击行动。</summary>
        /// <param name="actorId">攻击玩家。</param>
        /// <param name="attackerCardId">己方攻击场牌编号。</param>
        /// <param name="targetPlayerId">目标玩家。</param>
        /// <param name="targetCardId">目标场牌编号。</param>
        public AttackAction(PlayerId actorId, CardId attackerCardId, PlayerId targetPlayerId, CardId targetCardId) : base(actorId)
        {
            AttackerCardId = attackerCardId;
            TargetPlayerId = targetPlayerId;
            TargetCardId = targetCardId;
        }
    }

    public sealed class SkipAction : GameAction
    {
        /// <summary>创建本回合的跳过行动。</summary>
        /// <param name="actorId">准备跳过的玩家。</param>
        public SkipAction(PlayerId actorId) : base(actorId) { }
    }

    public enum ActionError
    {
        None,
        GameEnded,
        WrongPhase,
        InvalidAction,
        NotCurrentPlayer,
        InvalidFieldSlot,
        FieldSlotOccupied,
        CardNotInHand,
        WouldCreateDeadlock,
        InvalidAttackTarget,
        AttackerNotInField,
        TargetNotInField,
        AttackNotAllowed,
        SkipNotAllowed
    }
}
