using System;
using System.Linq;
using ReverseCards.Core;

namespace ReverseCards.AI
{
    public sealed class HeuristicAiPolicy : IAiPolicy
    {
        private readonly Random random;
        public AiDifficulty Difficulty { get; }

        /// <summary>创建具有指定难度和可复现随机种子的启发式策略。</summary>
        /// <param name="difficulty">简单或普通难度。</param>
        /// <param name="seed">评分扰动的随机种子。</param>
        public HeuristicAiPolicy(AiDifficulty difficulty, int seed) : this(difficulty, new Random(seed)) { }

        /// <summary>创建使用外部随机数生成器的启发式策略。</summary>
        /// <param name="difficulty">评分扰动的难度档位。</param>
        /// <param name="random">可注入的随机数生成器。</param>
        public HeuristicAiPolicy(AiDifficulty difficulty, Random random)
        {
            if (difficulty != AiDifficulty.Easy && difficulty != AiDifficulty.Normal)
                throw new ArgumentOutOfRangeException(nameof(difficulty));
            Difficulty = difficulty;
            this.random = random ?? throw new ArgumentNullException(nameof(random));
        }

        /// <summary>对合法行动进行单步评分，并按难度加入随机扰动后选择最高分行动。</summary>
        /// <param name="observation">当前玩家可见的牌桌快照。</param>
        /// <returns>最高分的合法行动，无合法行动时返回 null。</returns>
        public GameAction ChooseAction(PlayerObservation observation)
        {
            if (observation == null) throw new ArgumentNullException(nameof(observation));
            if (observation.LegalActions.Count == 0) return null;

            double noise = Difficulty == AiDifficulty.Easy ? 9.0 : 1.0;
            GameAction bestAction = null;
            double bestScore = double.NegativeInfinity;
            foreach (GameAction action in observation.LegalActions)
            {
                double score = ScoreAction(observation, action) + random.NextDouble() * noise;
                if (score <= bestScore) continue;
                bestScore = score;
                bestAction = action;
            }
            return bestAction;
        }

        /// <summary>依据公开局面评价一次合法行动的收益与风险。</summary>
        /// <param name="observation">当前玩家的受限观察快照。</param>
        /// <param name="action">由规则核心生成的候选行动。</param>
        /// <returns>分值越高表示当前行动越有利。</returns>
        private static double ScoreAction(PlayerObservation observation, GameAction action)
        {
            PublicPlayerState own = observation.Players.First(player => player.Id == observation.ViewerId);
            PublicPlayerState[] opponents = observation.Players.Where(player =>
                player.Id != own.Id && player.Status == PlayerStatus.Active).ToArray();
            Card[] ownField = own.Field.Where(card => card != null).ToArray();

            switch (action)
            {
                case AttackAction attack:
                    return ScoreAttack(observation, own, opponents, ownField, attack);
                case DeployAction deploy:
                    return ScoreDeploy(observation, opponents, ownField, deploy);
                default:
                    // 连续跳过越接近上限，越倾向于主动改变局面。
                    return -2.0 - 2.0 * observation.ConsecutiveSkips;
            }
        }

        /// <summary>评估弃置己方牌、释放场位、对手清空风险及反转后的攻击机会。</summary>
        /// <param name="observation">当前可见信息。</param>
        /// <param name="own">己方公开状态。</param>
        /// <param name="opponents">仍活跃的对手。</param>
        /// <param name="ownField">己方非空场牌集合。</param>
        /// <param name="action">待评分的合法攻击行动。</param>
        /// <returns>该攻击的启发式分值。</returns>
        private static double ScoreAttack(PlayerObservation observation, PublicPlayerState own,
            PublicPlayerState[] opponents, Card[] ownField, AttackAction action)
        {
            PublicPlayerState targetPlayer = opponents.First(player => player.Id == action.TargetPlayerId);
            Card attacker = ownField.First(card => card.Id.Equals(action.AttackerCardId));
            Card target = targetPlayer.Field.First(card => card != null && card.Id.Equals(action.TargetCardId));
            int ownTotal = own.HandCount + ownField.Length;
            int targetTotal = targetPlayer.HandCount + targetPlayer.Field.Count(card => card != null);

            // 自己清空即可获胜；若仅对手清空，攻击会立即输掉本局。
            if (ownTotal == 1) return targetTotal == 1 ? 1000 : 1100;
            if (targetTotal == 1) return -1000;

            Card[] remainingOwn = ownField.Where(card => !card.Id.Equals(attacker.Id)).ToArray();
            OrderDirection order = CardRules.TriggersReversal(attacker, target)
                ? (observation.Order == OrderDirection.Ascending ? OrderDirection.Descending : OrderDirection.Ascending)
                : observation.Order;
            // 先兑现己方减牌，再评价反转和双方弃牌后的实际场面，而非只奖励主动攻击能力。
            double before = ScoreBoard(ownTotal, ownField, opponents, observation.Order, null);
            double after = ScoreBoard(ownTotal - 1, remainingOwn, opponents, order, target);
            return 19 + ownField.Length * 2 - 12.0 / targetTotal + 0.65 * (after - before);
        }

        /// <summary>评价候选手牌上阵后产生的攻防机会及场位成本。</summary>
        /// <param name="observation">当前可见信息。</param>
        /// <param name="opponents">仍活跃的对手。</param>
        /// <param name="ownField">己方非空场牌集合。</param>
        /// <param name="action">待评分的合法上阵行动。</param>
        /// <returns>该上阵的启发式分值。</returns>
        private static double ScoreDeploy(PlayerObservation observation, PublicPlayerState[] opponents,
            Card[] ownField, DeployAction action)
        {
            Card candidate = observation.OwnHand.First(card => card.Id.Equals(action.CardId));
            int ownTotal = observation.OwnHand.Count + ownField.Length;
            double before = ScoreBoard(ownTotal, ownField, opponents, observation.Order, null);
            Card[] deployed = ownField.Concat(new[] { candidate }).ToArray();
            double after = ScoreBoard(ownTotal, deployed, opponents, observation.Order, null);
            double score = 5 - ownField.Length + after - before;
            // 尚无异色对手场牌时，弱牌也更易接住后续上阵的攻击牌；Joker则适合保留主动出路。
            int strength = observation.Order == OrderDirection.Ascending ? (int)candidate.Rank - 2 : 14 - (int)candidate.Rank;
            score += candidate.IsJoker ? 0.8 : (12 - strength) * 0.16;
            if (observation.DrawPileCount == 0) score += 1;
            return score;
        }

        /// <summary>按公开场牌评价可主动离场的牌，以及能吸引对手主动攻击的安全目标。</summary>
        /// <param name="ownTotal">结算后己方总牌数。</param>
        /// <param name="ownField">结算后己方非空场牌。</param>
        /// <param name="opponents">活跃对手的公开状态。</param>
        /// <param name="order">结算后的牌序。</param>
        /// <param name="discarded">本次被攻击并离场的对手牌，上阵时为空。</param>
        /// <returns>考虑减牌机会、竞争目标及胜负风险的局面分值。</returns>
        private static double ScoreBoard(int ownTotal, Card[] ownField,
            PublicPlayerState[] opponents, OrderDirection order, Card discarded)
        {
            double score = 0;
            foreach (PublicPlayerState opponent in opponents)
            {
                Card[] field = opponent.Field.Where(card => card != null && (discarded == null || !card.Id.Equals(discarded.Id))).ToArray();
                int total = opponent.HandCount + field.Length;
                if (total == 0) continue;

                if (total > 1)
                    score += 1.25 * ownField.Count(card => field.Any(target => CardRules.CanAttack(card, target, order)));

                int incoming = field.Count(card => ownField.Any(target => CardRules.CanAttack(card, target, order)));
                if (incoming == 0) continue;
                if (total == 1)
                {
                    // 最后一张牌的对手必然愿意攻击；只有己方也能清空时才有共同获胜的收益。
                    score += ownTotal == 1 ? 35 : -65;
                    continue;
                }
                if (ownTotal == 1) continue; // 对手通常不会主动让己方单独获胜。

                // 对手每回合只能攻击一次；可攻击的其他玩家越多，自己越难成为首选目标。
                bool alternative = opponents.Where(other => other.Id != opponent.Id).Any(other =>
                    other.HandCount + other.Field.Count(card => card != null && (discarded == null || !card.Id.Equals(discarded.Id))) > 1 &&
                    field.Any(card => other.Field.Any(target => target != null && (discarded == null || !target.Id.Equals(discarded.Id)) &&
                        CardRules.CanAttack(card, target, order))));
                double attraction = alternative ? 4.0 : 7.0;
                score += attraction + Math.Min(incoming - 1, 2) * 1.1;
                // 对手越接近清空，互相减牌对己方相对排名越不利。
                score -= 6.0 / total;
            }
            return score;
        }
    }
}
