using System.Collections;
using System.Linq;
using NUnit.Framework;
using ReverseCards.AI;
using ReverseCards.Core;
using ReverseCards.Presentation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ReverseCards.PlayMode.Tests
{
    public sealed class GreyboxGameTests
    {
        /// <summary>验证实际场景的 Canvas、交互高亮、取消、锁定及重新开局。</summary>
        /// <returns>逐帧运行的场景测试流程。</returns>
        [UnityTest]
        public IEnumerator GameSceneSupportsSelectionAndRestart()
        {
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            var controller = Object.FindObjectOfType<GreyboxGameController>();
            Assert.That(controller, Is.Not.Null);
            var canvas = Object.FindObjectOfType<Canvas>();
            Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            Assert.That(scaler.referenceResolution, Is.EqualTo(new Vector2(1920, 1080)));
            Assert.That(scaler.uiScaleMode, Is.EqualTo(CanvasScaler.ScaleMode.ScaleWithScreenSize));
            Assert.That(scaler.matchWidthOrHeight, Is.EqualTo(0.5f));
            Assert.That(Object.FindObjectOfType<EventSystem>(), Is.Not.Null);

            controller.SetFastMode(true);
            int seed = Enumerable.Range(0, 100).First(value => GameFactory.CreateGame(value).CurrentPlayerId == PlayerId.Human);
            controller.StartMatch(seed);
            yield return WaitForHumanOrEnd(controller);
            Assert.That(controller.CanHumanAct, Is.True);
            GameState before = controller.State;
            var hand = before.GetPlayer(PlayerId.Human).Hand.OrderBy(card => card.Rank).ThenBy(card => card.Suit).ThenBy(card => card.Id.Value).ToArray();
            Assert.That(hand.Length, Is.EqualTo(6));
            var visible = GameObject.Find("HandContent").GetComponentsInChildren<Button>()
                .Select(button => int.Parse(button.name.Substring(5))).ToArray();
            Assert.That(visible, Is.EqualTo(hand.Select(card => card.Id.Value)));

            Button cardButton = FindButton($"Hand_{hand[0].Id.Value}");
            Assert.That(cardButton.interactable, Is.True);
            Assert.That(FindButton("Field_Human_0").interactable, Is.False);
            cardButton.onClick.Invoke();
            Assert.That(FindButton("Field_Human_0").interactable, Is.True);
            Assert.That(FindButton("Field_Left_0").interactable, Is.False);
            Assert.That(FindButton("Field_Human_0").GetComponentInChildren<Text>().text, Does.Contain("可选"));
            cardButton.onClick.Invoke();
            Assert.That(FindButton("Field_Human_0").interactable, Is.False);
            cardButton.onClick.Invoke();
            FindButton("Cancel").onClick.Invoke();
            Assert.That(FindButton("Field_Human_0").interactable, Is.False);
            Assert.That(controller.State, Is.SameAs(before));
            cardButton.onClick.Invoke();
            FindButton("Field_Left_0").onClick.Invoke();
            Assert.That(controller.State, Is.SameAs(before));
            FindButton("Field_Human_0").onClick.Invoke();
            GameState settled = controller.State;
            Assert.That(settled.GetPlayer(PlayerId.Human).Field[0].Id, Is.EqualTo(hand[0].Id));
            Assert.That(controller.CanHumanAct, Is.False);
            Assert.That(FindButton("Skip").interactable, Is.False);
            FindButton("Skip").onClick.Invoke();
            FindButton("Field_Human_1").onClick.Invoke();
            Assert.That(controller.State, Is.SameAs(settled));

            controller.StartMatch(seed);
            yield return WaitForHumanOrEnd(controller);
            Assert.That(controller.State.TurnNumber, Is.EqualTo(1));
            Assert.That(controller.State.GetPlayer(PlayerId.Human).FieldCount, Is.Zero);
            Assert.That(controller.State.DrawPileCount, Is.EqualTo(38));
            Assert.That(GameObject.Find("HandContent").GetComponentsInChildren<Button>(true).Length, Is.EqualTo(6));
        }

        /// <summary>通过实际按钮驱动真人参与多局双 AI 对战，并验证动态跳过、攻击、淘汰和结果。</summary>
        /// <returns>跨越完整对局的逐帧测试流程。</returns>
        [UnityTest]
        public IEnumerator HumanAndTwoAiFinishMatchesThroughUi()
        {
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            var controller = Object.FindObjectOfType<GreyboxGameController>();
            controller.SetFastMode(true);
            bool sawAttack = false;
            bool sawReversal = false;
            bool sawElimination = false;
            for (int seed = 0; seed < 12; seed++)
            {
                var humanPolicy = new RandomAiPolicy(seed + 135);
                controller.StartMatch(seed);
                int actions = 0;
                while (!controller.State.IsEnded)
                {
                    yield return WaitForHumanOrEnd(controller);
                    if (controller.State.IsEnded) break;
                    GameState before = controller.State;
                    PlayerObservation observation = GameRules.GetObservation(before, PlayerId.Human);
                    bool canSkip = observation.LegalActions.Any(action => action is SkipAction);
                    Assert.That(FindButton("Skip").interactable, Is.EqualTo(canSkip));
                    if (!canSkip)
                    {
                        Assert.That(FindButton("Skip").GetComponentInChildren<Text>().text, Is.EqualTo("禁止跳过"));
                        FindButton("Skip").onClick.Invoke();
                        Assert.That(controller.State, Is.SameAs(before));
                    }

                    GameAction chosen = humanPolicy.ChooseAction(observation);
                    switch (chosen)
                    {
                        case DeployAction deploy:
                            FindButton($"Hand_{deploy.CardId.Value}").onClick.Invoke();
                            for (int i = 0; i < PlayerState.FieldCapacity; i++)
                            {
                                if (before.GetPlayer(PlayerId.Human).Field[i] != null) continue;
                                bool legal = observation.LegalActions.OfType<DeployAction>().Any(action => action.CardId.Equals(deploy.CardId) && action.FieldSlot == i);
                                Assert.That(FindButton($"Field_Human_{i}").interactable, Is.EqualTo(legal));
                            }
                            FindButton($"Field_Human_{deploy.FieldSlot}").onClick.Invoke();
                            break;
                        case AttackAction attack:
                            sawAttack = true;
                            int sourceSlot = FindSlot(before, PlayerId.Human, attack.AttackerCardId);
                            FindButton($"Field_Human_{sourceSlot}").onClick.Invoke();
                            foreach (PlayerState opponent in before.Players.Where(player => player.Id != PlayerId.Human))
                            for (int i = 0; i < PlayerState.FieldCapacity; i++)
                            {
                                Card target = opponent.Field[i];
                                bool legal = target != null && observation.LegalActions.OfType<AttackAction>().Any(action =>
                                    action.AttackerCardId.Equals(attack.AttackerCardId) && action.TargetPlayerId == opponent.Id && action.TargetCardId.Equals(target.Id));
                                Assert.That(FindButton($"Field_{opponent.Id}_{i}").interactable, Is.EqualTo(legal));
                            }
                            int targetSlot = FindSlot(before, attack.TargetPlayerId, attack.TargetCardId);
                            FindButton($"Field_{attack.TargetPlayerId}_{targetSlot}").onClick.Invoke();
                            if (controller.State.Order != before.Order)
                            {
                                sawReversal = true;
                                Assert.That(GameObject.Find("Notice").GetComponent<Text>().text, Does.Contain("反转"));
                            }
                            break;
                        default:
                            FindButton("Skip").onClick.Invoke();
                            break;
                    }
                    Assert.That(controller.State, Is.Not.SameAs(before));
                    Assert.That(controller.CanHumanAct, Is.False);
                    Assert.That(++actions, Is.LessThan(200));
                    Assert.That(controller.State.Players.Sum(player => player.TotalCardCount) + controller.State.DrawPileCount +
                        controller.State.DiscardPile.Count + controller.State.RemovedCards.Count, Is.EqualTo(54));
                }
                Assert.That(controller.State.Winners, Is.Not.Empty);
                Assert.That(GameObject.Find("ResultPanel"), Is.Not.Null);
                Assert.That(FindButton("Skip").interactable, Is.False);
                sawElimination |= controller.State.Players.Any(player => player.Status == PlayerStatus.Eliminated);
                if (controller.State.GetPlayer(PlayerId.Human).Status == PlayerStatus.Eliminated)
                    Assert.That(controller.State.GetPlayer(PlayerId.Human).TotalCardCount, Is.Zero);
            }
            Assert.That(sawAttack && sawReversal && sawElimination, Is.True,
                $"覆盖情况：攻击 {sawAttack}，反转 {sawReversal}，淘汰 {sawElimination}");
        }

        /// <summary>让两名 AI 依次合法跳过，验证跳过禁令及真人判负后的双 AI 残局。</summary>
        /// <returns>模拟连续跳过、判负和自动结束的逐帧测试。</returns>
        [UnityTest]
        public IEnumerator ConsecutiveSkipRestrictionAndSpectating()
        {
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            var controller = Object.FindObjectOfType<GreyboxGameController>();
            controller.SetFastMode(true);
            int seed = Enumerable.Range(0, 100).First(value => GameFactory.CreateGame(value).CurrentPlayerId == PlayerId.Left);
            controller.StartMatch(seed, new SkipFirstPolicy(), new SkipFirstPolicy());
            yield return WaitForHumanOrEnd(controller);
            Assert.That(controller.CanHumanAct, Is.True);
            GameState before = controller.State;
            Assert.That(before.ConsecutiveSkips, Is.EqualTo(2));
            Button skip = FindButton("Skip");
            Assert.That(skip.interactable, Is.False);
            Assert.That(skip.GetComponentInChildren<Text>().text, Is.EqualTo("禁止跳过"));
            skip.onClick.Invoke();
            Assert.That(controller.State, Is.SameAs(before));
            var deploy = GameRules.GetLegalActions(before).OfType<DeployAction>().First();
            FindButton($"Hand_{deploy.CardId.Value}").onClick.Invoke();
            FindButton($"Field_Human_{deploy.FieldSlot}").onClick.Invoke();
            Assert.That(controller.State.ConsecutiveSkips, Is.Zero);

            // 两名 AI 继续跳过，真人被迫填满三个场位，随后因无合法行动而退出。
            for (int count = 1; count < PlayerState.FieldCapacity; count++)
            {
                yield return WaitForHumanOrEnd(controller);
                Assert.That(controller.CanHumanAct, Is.True);
                Assert.That(controller.State.GetPlayer(PlayerId.Human).FieldCount, Is.EqualTo(count));
                var next = GameRules.GetLegalActions(controller.State).OfType<DeployAction>().First();
                FindButton($"Hand_{next.CardId.Value}").onClick.Invoke();
                FindButton($"Field_Human_{next.FieldSlot}").onClick.Invoke();
            }

            bool spectating = false;
            bool twoPlayerLimit = false;
            yield return WaitForHumanOrEnd(controller, state =>
            {
                if (state.IsEnded || state.GetPlayer(PlayerId.Human).Status != PlayerStatus.Eliminated || state.ActivePlayerCount != 2) return;
                spectating = true;
                Assert.That(state.GetPlayer(PlayerId.Human).TotalCardCount, Is.Zero);
                Assert.That(controller.CanHumanAct, Is.False);
                Assert.That(FindButton("Skip").interactable, Is.False);
                if (state.Phase != GamePhase.AwaitingAction || state.ConsecutiveSkips != 1) return;
                twoPlayerLimit = true;
                Assert.That(GameRules.GetLegalActions(state).Any(action => action is SkipAction), Is.False);
            });
            Assert.That(spectating && twoPlayerLimit, Is.True);
            Assert.That(controller.State.IsEnded, Is.True);
            Assert.That(controller.State.Winners.Contains(PlayerId.Human), Is.False);
            Assert.That(GameObject.Find("ResultPanel"), Is.Not.Null);
        }

        /// <summary>等待自动回合让出输入权，或完成当前整局。</summary>
        /// <param name="controller">正在运行的场景控制器。</param>
        /// <param name="observe">等待期间用于检查自动回合的可选观察操作。</param>
        /// <returns>带帧数上限的等待协程。</returns>
        private static IEnumerator WaitForHumanOrEnd(GreyboxGameController controller, System.Action<GameState> observe = null)
        {
            for (int frame = 0; frame < 1500; frame++)
            {
                observe?.Invoke(controller.State);
                if (controller.CanHumanAct || controller.State.IsEnded) yield break;
                yield return null;
            }
            Assert.Fail("自动回合未在诊断帧数内完成推进。");
        }

        /// <summary>在场景中查找指定名称的实际按钮。</summary>
        /// <param name="name">按钮对象名称。</param>
        /// <returns>已激活的按钮组件。</returns>
        private static Button FindButton(string name)
        {
            var gameObject = GameObject.Find(name);
            Assert.That(gameObject, Is.Not.Null, name);
            return gameObject.GetComponent<Button>();
        }

        /// <summary>确定公开场牌在三个场位中的索引。</summary>
        /// <param name="state">当前完整测试对局快照。</param>
        /// <param name="player">场牌所属玩家。</param>
        /// <param name="cardId">待定位的实体牌。</param>
        /// <returns>该牌所在场位的索引。</returns>
        private static int FindSlot(GameState state, PlayerId player, CardId cardId) => Enumerable.Range(0, PlayerState.FieldCapacity)
            .First(i => state.GetPlayer(player).Field[i] != null && state.GetPlayer(player).Field[i].Id.Equals(cardId));

        private sealed class SkipFirstPolicy : IAiPolicy
        {
            /// <summary>优先选择合法跳过，以确定性复现界面的连续跳过限制。</summary>
            /// <param name="observation">该 AI 的当前受限观察。</param>
            /// <returns>合法跳过或其余合法行动中的第一项。</returns>
            public GameAction ChooseAction(PlayerObservation observation) =>
                observation.LegalActions.OfType<SkipAction>().FirstOrDefault() ?? observation.LegalActions.FirstOrDefault();
        }
    }
}
