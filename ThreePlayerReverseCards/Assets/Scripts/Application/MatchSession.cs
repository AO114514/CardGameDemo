using System;
using System.Linq;
using ReverseCards.AI;
using ReverseCards.Core;

namespace ReverseCards.Application
{
    public sealed class MatchSession
    {
        private readonly IAiPolicy left;
        private readonly IAiPolicy right;

        public GameState State { get; private set; }
        public PlayerObservation HumanObservation => GameRules.GetObservation(State, PlayerId.Human);

        /// <summary>建立新的三人对局，并分别绑定两个 AI 的决策策略。</summary>
        /// <param name="seed">洗牌和首位玩家的随机种子。</param>
        /// <param name="left">左侧 AI 的策略。</param>
        /// <param name="right">右侧 AI 的策略。</param>
        public MatchSession(int seed, IAiPolicy left, IAiPolicy right)
        {
            this.left = left ?? throw new ArgumentNullException(nameof(left));
            this.right = right ?? throw new ArgumentNullException(nameof(right));
            State = GameFactory.CreateGame(seed);
        }

        /// <summary>启动尚未开始的当前回合，包含摸牌和无合法行动时的判负处理。</summary>
        /// <returns>本次规则结算及事件；当前阶段不允许时为空。</returns>
        public ActionResult BeginTurn()
        {
            if (State.Phase != GamePhase.AwaitingTurnStart) return null;
            return Commit(GameRules.BeginTurn(State));
        }

        /// <summary>接收真人本回合选择的行动，拒绝其他阶段及座位的输入。</summary>
        /// <param name="action">真人提交的候选行动。</param>
        /// <returns>规则校验结果；不属于真人行动阶段时为空。</returns>
        public ActionResult SubmitHumanAction(GameAction action)
        {
            if (State.Phase != GamePhase.AwaitingAction || State.CurrentPlayerId != PlayerId.Human ||
                action == null || action.ActorId != PlayerId.Human) return null;
            return Commit(GameRules.ApplyAction(State, action));
        }

        /// <summary>让当前 AI 根据自己的受限观察选择并结算一次合法行动。</summary>
        /// <returns>规则结算及事件；当前不是 AI 行动阶段时为空。</returns>
        public ActionResult SubmitAiAction()
        {
            if (State.Phase != GamePhase.AwaitingAction || !State.CurrentPlayerId.HasValue ||
                State.CurrentPlayerId == PlayerId.Human) return null;
            PlayerId actor = State.CurrentPlayerId.Value;
            PlayerObservation observation = GameRules.GetObservation(State, actor);
            GameAction choice = (actor == PlayerId.Left ? left : right).ChooseAction(observation);
            // 策略只能提交本次受限观察中的行动，不能绕过统一的规则入口。
            if (!observation.LegalActions.Any(action => ReferenceEquals(action, choice)))
                throw new InvalidOperationException("AI 未返回本回合的合法行动。");
            return Commit(GameRules.ApplyAction(State, choice));
        }

        /// <summary>仅在规则成功结算时推进会话状态。</summary>
        /// <param name="result">规则核心的结算结果。</param>
        /// <returns>原结算结果，供表现层消费领域事件。</returns>
        private ActionResult Commit(ActionResult result)
        {
            if (result.Succeeded) State = result.State;
            return result;
        }
    }
}
