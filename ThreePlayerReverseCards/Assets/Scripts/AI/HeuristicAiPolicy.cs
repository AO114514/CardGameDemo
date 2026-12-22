using System;
using System.Collections.Generic;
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
            if (ownTotal == 1) return targetTotal == 1 ? 90 : 100;
            if (targetTotal == 1) return -100;

            double score = 12 + ownField.Length * 2 - 8.0 / targetTotal;
            if (CardRules.TriggersReversal(attacker, target))
            {
                Card[] remainingOwn = ownField.Where(card => !card.Id.Equals(attacker.Id)).ToArray();
                Card[] remainingOpponents = opponents.SelectMany(player => player.Field)
                    .Where(card => card != null && !card.Id.Equals(target.Id)).ToArray();
                OrderDirection reversed = observation.Order == OrderDirection.Ascending
                    ? OrderDirection.Descending : OrderDirection.Ascending;
                // 比较同一攻击结算后场面在两种牌序中的主动攻击机会，避免把弃牌本身重复计分。
                score += 2 * (CountAttackPairs(remainingOwn, remainingOpponents, reversed) -
                    CountAttackPairs(remainingOwn, remainingOpponents, observation.Order));
            }
            return score;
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
            double score = 5 - ownField.Length;
            foreach (PublicPlayerState opponent in opponents)
            {
                int opponentTotal = opponent.HandCount + opponent.Field.Count(card => card != null);
                foreach (Card target in opponent.Field)
                {
                    if (target == null) continue;
                    // 可主动消除己方卡牌有收益，但不制造让即将清空的对手直接获胜的目标。
                    if (CardRules.CanAttack(candidate, target, observation.Order) && opponentTotal > 1) score += 1.5;
                    if (CardRules.CanAttack(target, candidate, observation.Order))
                        score += opponentTotal == 1 ? -35 : 0.5;
                }
            }
            if (candidate.IsJoker) score += 1.5;
            if (observation.DrawPileCount == 0) score += 1;
            return score;
        }

        /// <summary>统计指定牌序下己方场牌对公开敌方场牌的合法攻击组合数量。</summary>
        /// <param name="attackers">己方剩余场牌。</param>
        /// <param name="targets">对手剩余公开场牌。</param>
        /// <param name="order">待评价的全局牌序。</param>
        /// <returns>合法攻击组合数量。</returns>
        private static int CountAttackPairs(IEnumerable<Card> attackers, IEnumerable<Card> targets, OrderDirection order)
        {
            return attackers.Sum(attacker => targets.Count(target => CardRules.CanAttack(attacker, target, order)));
        }
    }
}
