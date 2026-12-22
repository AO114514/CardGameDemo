using System;
using ReverseCards.Core;

namespace ReverseCards.AI
{
    public enum AiDifficulty { Easy, Normal }

    public interface IAiPolicy
    {
        /// <summary>从当前观察者的合法行动中选择一次行动。</summary>
        /// <param name="observation">仅包含本人手牌与公开局面的快照。</param>
        /// <returns>选中的合法行动，无法行动时返回 null。</returns>
        GameAction ChooseAction(PlayerObservation observation);
    }

    public sealed class RandomAiPolicy : IAiPolicy
    {
        private readonly Random random;

        /// <summary>创建使用固定随机种子的随机合法策略。</summary>
        /// <param name="seed">决策随机种子。</param>
        public RandomAiPolicy(int seed) : this(new Random(seed)) { }

        /// <summary>创建可注入随机数生成器的随机合法策略。</summary>
        /// <param name="random">用于等概率抽取合法行动的生成器。</param>
        public RandomAiPolicy(Random random)
        {
            this.random = random ?? throw new ArgumentNullException(nameof(random));
        }

        /// <summary>等概率选择规则核心已经确认的合法行动。</summary>
        /// <param name="observation">当前玩家的受限观察快照。</param>
        /// <returns>合法行动列表中的原始对象，无合法行动时返回 null。</returns>
        public GameAction ChooseAction(PlayerObservation observation)
        {
            if (observation == null) throw new ArgumentNullException(nameof(observation));
            if (observation.LegalActions.Count == 0) return null;
            return observation.LegalActions[random.Next(observation.LegalActions.Count)];
        }
    }
}
