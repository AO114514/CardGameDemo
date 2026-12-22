using System;
using System.Linq;
using System.Text;
using NUnit.Framework;
using ReverseCards.AI;
using static ReverseCards.Core.Tests.RuleTestFixture;

namespace ReverseCards.Core.Tests
{
    public sealed class AiPolicyTests
    {
        /// <summary>验证非当前座位没有合法行动时，两类策略均不提交行动。</summary>
        [Test]
        public void PoliciesReturnNullWhenNoActionIsAvailable()
        {
            GameState state = GameRules.BeginTurn(GameFactory.CreateGame(13)).State;
            PlayerId other = state.Players.First(p => p.Id != state.CurrentPlayerId).Id;
            PlayerObservation view = GameRules.GetObservation(state, other);
            Assert.That(new RandomAiPolicy(1).ChooseAction(view), Is.Null);
            Assert.That(new HeuristicAiPolicy(AiDifficulty.Normal, 1).ChooseAction(view), Is.Null);
        }

        /// <summary>验证两类策略只能从原始行动列表取值，并可通过固定种子复现。</summary>
        [Test]
        public void PoliciesChooseOriginalLegalActionsDeterministically()
        {
            GameState state = GameRules.BeginTurn(GameFactory.CreateGame(63)).State;
            PlayerObservation view = GameRules.GetObservation(state, state.CurrentPlayerId.Value);
            IAiPolicy[] first = { new RandomAiPolicy(7), new HeuristicAiPolicy(AiDifficulty.Easy, 7), new HeuristicAiPolicy(AiDifficulty.Normal, 7) };
            IAiPolicy[] second = { new RandomAiPolicy(7), new HeuristicAiPolicy(AiDifficulty.Easy, 7), new HeuristicAiPolicy(AiDifficulty.Normal, 7) };
            for (int policy = 0; policy < first.Length; policy++)
            for (int draw = 0; draw < 20; draw++)
            {
                GameAction chosen = first[policy].ChooseAction(view);
                Assert.That(view.LegalActions.Any(action => ReferenceEquals(action, chosen)), Is.True);
                Assert.That(second[policy].ChooseAction(view), Is.SameAs(chosen));
            }
        }

        /// <summary>验证启发式策略优先清空己方牌，即使攻击会带来共同胜利。</summary>
        /// <param name="difficulty">待验证的难度。</param>
        [TestCase(AiDifficulty.Easy)]
        [TestCase(AiDifficulty.Normal)]
        public void HeuristicChoosesImmediateVictory(AiDifficulty difficulty)
        {
            Card attacker = CreateCard(Suit.Hearts, Rank.King);
            Card target = CreateCard(Suit.Spades, Rank.Two);
            GameState state = CreateState(CreatePlayer(PlayerId.Human, field: new[] { target }),
                CreatePlayer(PlayerId.Left, field: new[] { attacker }),
                CreatePlayer(PlayerId.Right, new[] { CreateJoker() }), current: PlayerId.Left);
            PlayerObservation view = GameRules.GetObservation(state, PlayerId.Left);
            var action = new HeuristicAiPolicy(difficulty, 14).ChooseAction(view);
            Assert.That(action, Is.TypeOf<AttackAction>());
            Assert.That(GameRules.ApplyAction(state, action).State.Winners, Is.EquivalentTo(new[] { PlayerId.Human, PlayerId.Left }));
        }

        /// <summary>验证存在安全行动时不主动帮助对手单独获胜。</summary>
        /// <param name="difficulty">待验证的难度。</param>
        [TestCase(AiDifficulty.Easy)]
        [TestCase(AiDifficulty.Normal)]
        public void HeuristicAvoidsGivingOpponentImmediateVictory(AiDifficulty difficulty)
        {
            Card attacker = CreateCard(Suit.Hearts, Rank.King);
            Card dangerous = CreateCard(Suit.Spades, Rank.Two);
            Card safe = CreateCard(Suit.Clubs, Rank.Three);
            GameState state = CreateState(CreatePlayer(PlayerId.Human, field: new[] { dangerous }),
                CreatePlayer(PlayerId.Left, new[] { CreateCard(Suit.Hearts, Rank.Ace) }, new[] { attacker }),
                CreatePlayer(PlayerId.Right, new[] { CreateJoker() }, new[] { safe }), current: PlayerId.Left);
            var action = new HeuristicAiPolicy(difficulty, 35).ChooseAction(GameRules.GetObservation(state, PlayerId.Left));
            Assert.That(action is AttackAction attack && attack.TargetPlayerId == PlayerId.Human, Is.False);
            Assert.That(GameRules.ApplyAction(state, action).State.IsEnded, Is.False);
        }

        /// <summary>验证反转后原先难以被攻击的己方场牌成为安全目标时，反转更受青睐。</summary>
        [Test]
        public void NormalPolicyValuesUsefulReversal()
        {
            Card attacker = CreateCard(Suit.Hearts, Rank.Eight);
            Card equal = CreateCard(Suit.Spades, Rank.Eight);
            GameState state = CreateState(CreatePlayer(PlayerId.Human, new[] { CreateJoker() },
                    new[] { equal, CreateCard(Suit.Clubs, Rank.Three), CreateCard(Suit.Spades, Rank.Four) }),
                CreatePlayer(PlayerId.Left, new[] { CreateCard(Suit.Clubs, Rank.Ace) }, new[] { attacker, CreateCard(Suit.Hearts, Rank.Queen) }),
                CreatePlayer(PlayerId.Right, new[] { CreateJoker(true) }, new[] { CreateCard(Suit.Spades, Rank.Five) }), current: PlayerId.Left);
            var selected = new HeuristicAiPolicy(AiDifficulty.Normal, 5).ChooseAction(GameRules.GetObservation(state, PlayerId.Left));
            Assert.That(selected, Is.TypeOf<AttackAction>());
            Assert.That(((AttackAction)selected).TargetCardId, Is.EqualTo(equal.Id));
        }

        /// <summary>验证普通难度优先部署能引诱多张对手场牌主动攻击的安全目标。</summary>
        [Test]
        public void NormalPolicyOffersAnAttractiveTarget()
        {
            Card strong = CreateCard(Suit.Hearts, Rank.King);
            Card weak = CreateCard(Suit.Hearts, Rank.Two);
            GameState state = CreateState(CreatePlayer(PlayerId.Human, new[] { CreateJoker() },
                    new[] { CreateCard(Suit.Spades, Rank.Seven), CreateCard(Suit.Clubs, Rank.Eight) }),
                CreatePlayer(PlayerId.Left, new[] { strong, weak }),
                CreatePlayer(PlayerId.Right, new[] { CreateJoker(true) }), current: PlayerId.Left);
            var chosen = new HeuristicAiPolicy(AiDifficulty.Normal, 23).ChooseAction(GameRules.GetObservation(state, PlayerId.Left));
            Assert.That(chosen, Is.TypeOf<DeployAction>());
            Assert.That(((DeployAction)chosen).CardId, Is.EqualTo(weak.Id));
        }

        /// <summary>验证反序时弱牌的变化同步改变可吸引攻击的上阵选择。</summary>
        [Test]
        public void NormalPolicyOffersWeakCardInReversedOrder()
        {
            Card high = CreateCard(Suit.Hearts, Rank.King);
            Card low = CreateCard(Suit.Hearts, Rank.Two);
            GameState state = CreateState(CreatePlayer(PlayerId.Human, new[] { CreateJoker() },
                    new[] { CreateCard(Suit.Spades, Rank.Seven), CreateCard(Suit.Clubs, Rank.Eight) }),
                CreatePlayer(PlayerId.Left, new[] { high, low }),
                CreatePlayer(PlayerId.Right, new[] { CreateJoker(true) }), current: PlayerId.Left, order: OrderDirection.Descending);
            var chosen = new HeuristicAiPolicy(AiDifficulty.Normal, 23).ChooseAction(GameRules.GetObservation(state, PlayerId.Left));
            Assert.That(chosen, Is.TypeOf<DeployAction>());
            Assert.That(((DeployAction)chosen).CardId, Is.EqualTo(high.Id));
        }

        /// <summary>验证对手没有其他安全攻击目标时，其主动攻击己方的机会得到更高评价。</summary>
        [Test]
        public void NormalPolicyPrefersBaitWithoutCompetingTarget()
        {
            Card red = CreateCard(Suit.Hearts, Rank.Two);
            Card black = CreateCard(Suit.Clubs, Rank.Two);
            GameState state = CreateState(CreatePlayer(PlayerId.Human, new[] { CreateJoker() },
                    new[] { CreateCard(Suit.Spades, Rank.Six) }),
                CreatePlayer(PlayerId.Left, new[] { red, black }),
                CreatePlayer(PlayerId.Right, new[] { CreateJoker(true) }, new[] { CreateCard(Suit.Hearts, Rank.Ten) }),
                current: PlayerId.Left);
            var chosen = new HeuristicAiPolicy(AiDifficulty.Normal, 23).ChooseAction(GameRules.GetObservation(state, PlayerId.Left));
            Assert.That(chosen, Is.TypeOf<DeployAction>());
            Assert.That(((DeployAction)chosen).CardId, Is.EqualTo(red.Id));
        }

        /// <summary>验证不会把弱牌上阵给只剩一张牌的对手直接清空，存在安全上阵时选择后者。</summary>
        [Test]
        public void NormalPolicyDoesNotOfferOpponentSoloVictory()
        {
            Card bait = CreateCard(Suit.Hearts, Rank.Two);
            Card safe = CreateCard(Suit.Clubs, Rank.Two);
            GameState state = CreateState(CreatePlayer(PlayerId.Human, field: new[] { CreateCard(Suit.Spades, Rank.King) }),
                CreatePlayer(PlayerId.Left, new[] { bait, safe }),
                CreatePlayer(PlayerId.Right, new[] { CreateJoker() }), current: PlayerId.Left);
            var chosen = new HeuristicAiPolicy(AiDifficulty.Normal, 23).ChooseAction(GameRules.GetObservation(state, PlayerId.Left));
            Assert.That(chosen, Is.TypeOf<DeployAction>());
            Assert.That(((DeployAction)chosen).CardId, Is.EqualTo(safe.Id));
        }

        /// <summary>验证己方只剩一张手牌时，可以向只剩一张场牌的对手提供共同胜利机会。</summary>
        [Test]
        public void NormalPolicyOffersSharedVictory()
        {
            Card bait = CreateCard(Suit.Hearts, Rank.Two);
            GameState state = CreateState(CreatePlayer(PlayerId.Human, field: new[] { CreateCard(Suit.Spades, Rank.King) }),
                CreatePlayer(PlayerId.Left, new[] { bait }), CreatePlayer(PlayerId.Right, new[] { CreateJoker() }), current: PlayerId.Left);
            var chosen = new HeuristicAiPolicy(AiDifficulty.Normal, 23).ChooseAction(GameRules.GetObservation(state, PlayerId.Left));
            Assert.That(chosen, Is.TypeOf<DeployAction>());
            GameState next = GameRules.ApplyAction(state, chosen).State;
            Assert.That(next.GetPlayer(PlayerId.Left).TotalCardCount, Is.EqualTo(1));
            Assert.That(CardRules.CanAttack(next.GetPlayer(PlayerId.Human).Field[0], bait, next.Order), Is.True);
        }

        /// <summary>验证对手隐藏手牌变化时，只要公开信息一致，固定种子的 AI 决策保持一致。</summary>
        [Test]
        public void HiddenOpponentCardsDoNotAffectDecision()
        {
            var own = CreatePlayer(PlayerId.Left, new[] { CreateCard(Suit.Hearts, Rank.King) });
            var right = CreatePlayer(PlayerId.Right, new[] { CreateJoker() });
            var first = CreateState(CreatePlayer(PlayerId.Human, new[] { CreateCard(Suit.Spades, Rank.Two) }), own, right, current: PlayerId.Left);
            var second = CreateState(CreatePlayer(PlayerId.Human, new[] { CreateCard(Suit.Clubs, Rank.Ace) }), own, right, current: PlayerId.Left);
            var a = new HeuristicAiPolicy(AiDifficulty.Normal, 21).ChooseAction(GameRules.GetObservation(first, PlayerId.Left));
            var b = new HeuristicAiPolicy(AiDifficulty.Normal, 21).ChooseAction(GameRules.GetObservation(second, PlayerId.Left));
            Assert.That(Describe(a), Is.EqualTo(Describe(b)));
        }

        /// <summary>使用实际随机和两档启发式策略各模拟一千局，检查合法性、结束条件和牌区守恒。</summary>
        /// <param name="policyKind">随机策略为 0，简单为 1，普通为 2。</param>
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void ActualAiPoliciesCompleteSeededGames(int policyKind)
        {
            int longest = 0;
            for (int seed = 0; seed < 1000; seed++)
            {
                IAiPolicy policy = policyKind == 0 ? (IAiPolicy)new RandomAiPolicy(seed + 10000) :
                    new HeuristicAiPolicy(policyKind == 1 ? AiDifficulty.Easy : AiDifficulty.Normal, seed + 10000);
                GameState state = GameFactory.CreateGame(seed);
                var history = new StringBuilder();
                try
                {
                    while (!state.IsEnded && state.TurnNumber < 500)
                    {
                        var turn = GameRules.BeginTurn(state);
                        Assert.That(turn.Succeeded, Is.True);
                        state = turn.State;
                        state.AssertCardConservation();
                        history.AppendLine($"回合 {state.TurnNumber}: {string.Join(",", turn.Events.Select(e => e.GetType().Name))}");
                        if (state.Phase != GamePhase.AwaitingAction) continue;
                        var view = GameRules.GetObservation(state, state.CurrentPlayerId.Value);
                        GameAction action = policy.ChooseAction(view);
                        Assert.That(view.LegalActions.Any(legal => ReferenceEquals(legal, action)), Is.True);
                        history.AppendLine(Describe(action));
                        var result = GameRules.ApplyAction(state, action);
                        Assert.That(result.Succeeded, Is.True);
                        state = result.State;
                        state.AssertCardConservation();
                        if (!state.IsEnded)
                            Assert.That(state.GetPlayer(state.CurrentPlayerId.Value).Status, Is.EqualTo(PlayerStatus.Active));
                    }
                    Assert.That(state.IsEnded, Is.True);
                    Assert.That(state.Winners, Is.Not.Empty);
                    longest = Math.Max(longest, state.TurnNumber);
                }
                catch (Exception error)
                {
                    Assert.Fail($"策略 {policyKind}, 种子 {seed}: {error}\n{history}");
                }
            }
            TestContext.WriteLine($"策略 {policyKind}: 1000 局完成，最长 {longest} 回合。");
        }

        /// <summary>将行动转换为稳定的复现日志文本。</summary>
        /// <param name="action">待描述的行动。</param>
        /// <returns>包含玩家和卡牌编号的文本。</returns>
        private static string Describe(GameAction action)
        {
            switch (action)
            {
                case DeployAction deploy: return $"{deploy.ActorId} 上阵 {deploy.CardId} 到 {deploy.FieldSlot}";
                case AttackAction attack: return $"{attack.ActorId} {attack.AttackerCardId} 攻击 {attack.TargetPlayerId} {attack.TargetCardId}";
                default: return $"{action.ActorId} 跳过";
            }
        }
    }
}
