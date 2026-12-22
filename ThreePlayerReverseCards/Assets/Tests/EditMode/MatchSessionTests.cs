using System.Linq;
using NUnit.Framework;
using ReverseCards.AI;
using ReverseCards.Application;

namespace ReverseCards.Core.Tests
{
    public sealed class MatchSessionTests
    {
        /// <summary>验证会话拒绝错误座位、重复推进和非法操作，不改变规则快照。</summary>
        [Test]
        public void SessionRejectsOutOfTurnAndIllegalInput()
        {
            int seed = Enumerable.Range(0, 100).First(value => GameFactory.CreateGame(value).CurrentPlayerId == PlayerId.Human);
            var session = new MatchSession(seed, new RandomAiPolicy(1), new RandomAiPolicy(2));
            GameState initial = session.State;
            Assert.That(session.SubmitHumanAction(new SkipAction(PlayerId.Human)), Is.Null);
            Assert.That(session.State, Is.SameAs(initial));
            Assert.That(session.BeginTurn().Succeeded, Is.True);
            GameState ready = session.State;
            Assert.That(session.BeginTurn(), Is.Null);
            Assert.That(session.SubmitAiAction(), Is.Null);
            Assert.That(session.SubmitHumanAction(new SkipAction(PlayerId.Left)), Is.Null);
            var invalid = new DeployAction(PlayerId.Human, ready.GetPlayer(PlayerId.Human).Hand[0].Id, 99);
            Assert.That(session.SubmitHumanAction(invalid).Succeeded, Is.False);
            Assert.That(session.State, Is.SameAs(ready));
            Assert.That(session.SubmitHumanAction(session.HumanObservation.LegalActions[0]).Succeeded, Is.True);
            GameState advanced = session.State;
            Assert.That(session.SubmitHumanAction(new SkipAction(PlayerId.Human)), Is.Null);
            Assert.That(session.State, Is.SameAs(advanced));
        }

        /// <summary>验证一名真人策略和两个 AI 经过会话入口完成多局且保持牌区守恒。</summary>
        [Test]
        public void SessionCompletesMixedPolicyGames()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var session = new MatchSession(seed, new HeuristicAiPolicy(AiDifficulty.Normal, seed), new HeuristicAiPolicy(AiDifficulty.Easy, seed + 1));
                var human = new RandomAiPolicy(seed + 2);
                while (!session.State.IsEnded && session.State.TurnNumber < 500)
                {
                    ActionResult result;
                    if (session.State.Phase == GamePhase.AwaitingTurnStart) result = session.BeginTurn();
                    else if (session.State.CurrentPlayerId == PlayerId.Human) result = session.SubmitHumanAction(human.ChooseAction(session.HumanObservation));
                    else result = session.SubmitAiAction();
                    Assert.That(result.Succeeded, Is.True, $"种子 {seed}");
                    session.State.AssertCardConservation();
                }
                Assert.That(session.State.IsEnded, Is.True, $"种子 {seed}");
                GameState ended = session.State;
                Assert.That(session.BeginTurn(), Is.Null);
                Assert.That(session.SubmitAiAction(), Is.Null);
                Assert.That(session.SubmitHumanAction(new SkipAction(PlayerId.Human)), Is.Null);
                Assert.That(session.State, Is.SameAs(ended));
            }
        }
    }
}
