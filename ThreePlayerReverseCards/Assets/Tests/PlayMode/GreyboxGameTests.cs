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
            var canvas = controller.GetComponent<Canvas>();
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

        /// <summary>验证正式预制件、卡背隐藏、事件动画输入锁及重开时的清理行为。</summary>
        /// <returns>带正常与快速播放切换的逐帧测试。</returns>
        [UnityTest]
        public IEnumerator PresentationAssetsAndAnimationLock()
        {
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            var controller = Object.FindObjectOfType<GreyboxGameController>();
            var animator = Object.FindObjectOfType<PresentationAnimator>();
            Assert.That(animator, Is.Not.Null);
            Assert.That(Object.FindObjectsOfType<PlayerArea>().Length, Is.EqualTo(3));
            Assert.That(Object.FindObjectsOfType<FieldSlot>().Length, Is.EqualTo(9));
            Assert.That(Object.FindObjectOfType<ActionPanel>(), Is.Not.Null);
            Assert.That(Object.FindObjectOfType<OrderIndicator>(), Is.Not.Null);
            controller.SetFastMode(true);
            int seed = Enumerable.Range(0, 100).First(value => GameFactory.CreateGame(value).CurrentPlayerId == PlayerId.Human);
            controller.StartMatch(seed);
            yield return WaitForHumanOrEnd(controller);
            string previewPath = System.Environment.GetEnvironmentVariable("REVERSE_CARDS_PREVIEW_PATH");
            if (!string.IsNullOrEmpty(previewPath))
            {
                // 仅显式启用图形预览时输出截图，常规自动化不依赖截图文件。
                CapturePreview(previewPath);
            }
            var deploy = GameRules.GetLegalActions(controller.State).OfType<DeployAction>().First();
            Button hand = FindButton($"Hand_{deploy.CardId.Value}");
            CardView copy = Object.Instantiate(hand.GetComponent<CardView>());
            copy.Render(null, false, false, false, true);
            Assert.That(copy.IsFaceDown, Is.True);
            Assert.That(copy.GetComponentInChildren<Text>().text, Is.Empty);
            Assert.That(copy.Button.image.sprite, Is.SameAs(PrototypeArtCatalog.Get("Cards/back")));
            Object.Destroy(copy.gameObject);

            controller.SetFastMode(false);
            hand.onClick.Invoke();
            FindButton($"Field_Human_{deploy.FieldSlot}").onClick.Invoke();
            GameState settled = controller.State;
            Assert.That(settled.GetPlayer(PlayerId.Human).Field[deploy.FieldSlot].Id, Is.EqualTo(deploy.CardId));
            for (int frame = 0; frame < 20 && animator.VisibleGhostCount == 0; frame++) yield return null;
            Assert.That(controller.IsPresenting, Is.True);
            Assert.That(animator.VisibleGhostCount, Is.EqualTo(1));
            Assert.That(controller.CanHumanAct, Is.False);
            Assert.That(FindButton("Skip").interactable, Is.False);
            FindButton("Skip").onClick.Invoke();
            Assert.That(controller.State, Is.SameAs(settled));

            controller.SetFastMode(true);
            yield return WaitForHumanOrEnd(controller);
            Assert.That(animator.VisibleGhostCount, Is.Zero);
            Assert.That(controller.IsPresenting, Is.False);
            for (int slot = 0; slot < PlayerState.FieldCapacity; slot++)
            {
                Card card = controller.State.GetPlayer(PlayerId.Human).Field[slot];
                Assert.That(FindButton($"Field_Human_{slot}").GetComponent<CardView>().DisplayedCardId, Is.EqualTo(card == null ? (CardId?)null : card.Id));
            }

            controller.StartMatch(seed);
            yield return WaitForHumanOrEnd(controller);
            controller.SetFastMode(false);
            deploy = GameRules.GetLegalActions(controller.State).OfType<DeployAction>().First();
            FindButton($"Hand_{deploy.CardId.Value}").onClick.Invoke();
            FindButton($"Field_Human_{deploy.FieldSlot}").onClick.Invoke();
            for (int frame = 0; frame < 20 && animator.VisibleGhostCount == 0; frame++) yield return null;
            Assert.That(animator.VisibleGhostCount, Is.EqualTo(1));
            controller.SetFastMode(true);
            controller.StartMatch(seed);
            yield return WaitForHumanOrEnd(controller);
            Assert.That(animator.VisibleGhostCount, Is.Zero);
            Assert.That(controller.IsPresenting, Is.False);
            Assert.That(controller.State.GetPlayer(PlayerId.Human).FieldCount, Is.Zero);
        }

#if UNITY_EDITOR
        /// <summary>逐项核对原型目录与实际导入的精灵，防止资源缺失或键名错配。</summary>
        [Test]
        public void CatalogMatchesImportedSprites()
        {
            const string root = "Assets/Art/PrototypeExtracted";
            string[] ids = UnityEditor.AssetDatabase.FindAssets("t:Texture2D", new[] { root });
            Assert.That(ids.Length, Is.EqualTo(88));
            foreach (string id in ids)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(id);
                string key = path.Substring(root.Length + 1, path.Length - root.Length - 5);
                Sprite imported = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Assert.That(imported, Is.Not.Null, path);
                Assert.That(PrototypeArtCatalog.Get(key), Is.SameAs(imported), key);
            }
        }
#endif

        /// <summary>验证实际牌桌及三语九页玩法说明使用对应的原型素材，并且翻页不改变对局。</summary>
        /// <returns>逐页检查图示与对局状态的测试流程。</returns>
        [UnityTest]
        public IEnumerator PrototypeArtworkAndIllustratedHelp()
        {
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            var controller = Object.FindObjectOfType<GreyboxGameController>();
            controller.SetFastMode(true);
            int seed = Enumerable.Range(0, 100).First(value => GameFactory.CreateGame(value).CurrentPlayerId == PlayerId.Human);
            controller.StartMatch(seed);
            yield return WaitForHumanOrEnd(controller);
            Assert.That(GameObject.Find("BoardFrame").GetComponent<Image>().sprite, Is.SameAs(PrototypeArtCatalog.Get("Backgrounds/table")));
            Card card = controller.State.GetPlayer(PlayerId.Human).Hand[0];
            Assert.That(FindButton($"Hand_{card.Id.Value}").image.sprite, Is.SameAs(PrototypeArtCatalog.CardFace(card)));
            GameState before = controller.State;
            string[] diagrams = { "Avatars/fox", "Cards/back", "Cards/hearts_8", "Cards/spades_K", "UI/order_normal", "Cards/joker", "Avatars/fox", "Cards/hearts_3", "UI/slot_empty" };
            CaptureArtPreview("Board");
            int originalLanguage = PrototypeLocale.Current;
            try
            {
                for (int language = 0; language < 3; language++)
                {
                    FindButton("Language").onClick.Invoke();
                    FindButton($"Language_{language}").onClick.Invoke();
                    Assert.That(PrototypeLocale.Current, Is.EqualTo(language));
                    FindButton("Help").onClick.Invoke();
                    for (int page = 1; page <= diagrams.Length; page++)
                    {
                        yield return null;
                        var illustration = GameObject.Find("TutorialIllustration");
                        Assert.That(illustration, Is.Not.Null);
                        Assert.That(illustration.GetComponentsInChildren<Image>().Select(image => image.sprite),
                            Does.Contain(PrototypeArtCatalog.Get(diagrams[page - 1])));
                        Assert.That(GameObject.Find("HelpText").GetComponent<Text>().text,
                            Does.Contain(PrototypeLocale.Text($"t{page}Title")));
                        Assert.That(GameObject.Find("HelpNote").GetComponent<Text>().text,
                            Is.EqualTo(PrototypeLocale.Text($"t{page}Note")));
                        Assert.That(controller.State, Is.SameAs(before));
                        CaptureArtPreview($"Help-{language}-{page}");
                        FindButton("HelpNext").onClick.Invoke();
                    }
                    Assert.That(GameObject.Find("TutorialIllustration"), Is.Null);
                }
            }
            finally
            {
                PrototypeLocale.Select(originalLanguage);
            }
        }

        /// <summary>显式指定预览参数时，将实际界面离屏渲染到构建目录，供批处理后核对排版。</summary>
        /// <param name="name">标识界面和语言页码的文件名。</param>
        private static void CaptureArtPreview(string name)
        {
            if (!System.Environment.GetCommandLineArgs().Contains("-artPreview")) return;
            string folder = System.IO.Path.Combine(Application.dataPath, "../../Builds/ArtPreview");
            System.IO.Directory.CreateDirectory(folder);
            CapturePreview(System.IO.Path.Combine(folder, name + ".png"));
        }

        /// <summary>验证启动菜单、制作人员、继续当前对局及正常 AI 等待期间暂停。</summary>
        /// <returns>实际界面操作和计时验证协程。</returns>
        [UnityTest]
        public IEnumerator MainMenuContinuationAndAiDelay()
        {
            yield return SceneManager.LoadSceneAsync("Game"); yield return null;
            var controller=Object.FindObjectOfType<GreyboxGameController>();
            Assert.That(controller.MenuOpen,Is.True); Assert.That(controller.State,Is.Null);
            Assert.That(FindButton("ContinueGame").interactable,Is.False);
            string menuPreview=System.Environment.GetEnvironmentVariable("REVERSE_CARDS_MENU_PREVIEW_PATH");
            if(!string.IsNullOrEmpty(menuPreview))CapturePreview(menuPreview);
            FindButton("Credits").onClick.Invoke();
            Assert.That(GameObject.Find("CreditsText").GetComponent<Text>().text,Does.Contain("H.S.").And.Contain("ChatGPT"));
            FindButton("CreditsBack").onClick.Invoke();
            controller.SetFastMode(true);
            int humanSeed=Enumerable.Range(0,100).First(seed=>GameFactory.CreateGame(seed).CurrentPlayerId==PlayerId.Human);
            controller.StartMatch(humanSeed); yield return WaitForHumanOrEnd(controller);
            GameState current=controller.State;
            FindButton("MainMenuButton").onClick.Invoke();
            Assert.That(controller.MenuOpen,Is.True); Assert.That(controller.CanHumanAct,Is.False);
            Assert.That(FindButton("ContinueGame").interactable,Is.True);
            FindButton("ContinueGame").onClick.Invoke();
            Assert.That(controller.State,Is.SameAs(current)); Assert.That(controller.CanHumanAct,Is.True);
            FindButton("Language").onClick.Invoke(); FindButton("Language_1").onClick.Invoke();
            Assert.That(GameObject.Find("Title").GetComponent<Text>().text,Is.EqualTo("Reverse Cards")); Assert.That(controller.State,Is.SameAs(current));
            FindButton("Settings").onClick.Invoke();
            Assert.That(GameObject.Find("SettingsPanel/Heading").GetComponent<Text>().text, Is.EqualTo("Settings"));
            Assert.That(FindButton("Quit").GetComponentInChildren<Text>().text, Is.EqualTo("Quit game"));
            Assert.That(FindButton("CloseSettings").GetComponentInChildren<Text>().text, Is.EqualTo("Close"));
            Assert.That(FindButton("Difficulty").GetComponentInChildren<Text>().text, Is.EqualTo("AI: Normal (next game)"));
            Assert.That(FindButton("Speed").GetComponentInChildren<Text>().text, Is.EqualTo("Speed: Fast"));
            CaptureArtPreview("Settings-English");
            FindButton("Difficulty").onClick.Invoke();
            Assert.That(FindButton("Difficulty").GetComponentInChildren<Text>().text, Is.EqualTo("AI: Easy (next game)"));
            FindButton("Language").onClick.Invoke(); FindButton("Language_2").onClick.Invoke();
            Assert.That(GameObject.Find("SettingsPanel/Heading").GetComponent<Text>().text, Is.EqualTo("設定"));
            Assert.That(FindButton("Quit").GetComponentInChildren<Text>().text, Is.EqualTo("ゲーム終了"));
            Assert.That(FindButton("CloseSettings").GetComponentInChildren<Text>().text, Is.EqualTo("閉じる"));
            Assert.That(FindButton("Difficulty").GetComponentInChildren<Text>().text, Is.EqualTo("AI：簡単（次の対局）"));
            Assert.That(FindButton("Speed").GetComponentInChildren<Text>().text, Is.EqualTo("速度：高速"));
            CaptureArtPreview("Settings-Japanese");
            FindButton("Difficulty").onClick.Invoke();
            FindButton("CloseSettings").onClick.Invoke();
            Assert.That(controller.State, Is.SameAs(current));
            FindButton("Language").onClick.Invoke(); FindButton("Language_0").onClick.Invoke();
            controller.SetFastMode(false);
            int aiSeed=Enumerable.Range(0,100).First(seed=>GameFactory.CreateGame(seed).CurrentPlayerId==PlayerId.Left);
            controller.StartMatch(aiSeed);
            for(int frame=0;frame<120&&controller.State.Phase!=GamePhase.AwaitingAction;frame++)yield return null;
            GameState waiting=controller.State;
            Assert.That(waiting.CurrentPlayerId,Is.EqualTo(PlayerId.Left)); Assert.That(controller.AiDelaySeconds,Is.GreaterThanOrEqualTo(1.25f));
            yield return new WaitForSecondsRealtime(.35f);
            Assert.That(controller.State,Is.SameAs(waiting));
            FindButton("MainMenuButton").onClick.Invoke();
            yield return new WaitForSecondsRealtime(1.40f);
            Assert.That(controller.State,Is.SameAs(waiting));
            FindButton("ContinueGame").onClick.Invoke(); controller.SetFastMode(true);
            yield return WaitForHumanOrEnd(controller); Assert.That(controller.MenuOpen,Is.False);
        }

        /// <summary>验证正常攻击动画同时生成双方卡牌，快速跳过后正确同步弃牌与牌序。</summary>
        /// <returns>寻找可攻击局面并执行真实按钮操作的协程。</returns>
        [UnityTest]
        public IEnumerator AttackPresentationSynchronizesAfterSkip()
        {
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            var controller = Object.FindObjectOfType<GreyboxGameController>();
            var animator = Object.FindObjectOfType<PresentationAnimator>();
            controller.SetFastMode(true);
            controller.StartMatch(0);
            var policy = new RandomAiPolicy(135);
            for (int turn = 0; turn < 100 && !controller.State.IsEnded; turn++)
            {
                yield return WaitForHumanOrEnd(controller);
                if (controller.State.IsEnded) break;
                GameState before = controller.State;
                var observation = GameRules.GetObservation(before, PlayerId.Human);
                var attack = observation.LegalActions.OfType<AttackAction>().FirstOrDefault();
                if (attack != null)
                {
                    controller.SetFastMode(false);
                    FindButton($"Field_Human_{FindSlot(before, PlayerId.Human, attack.AttackerCardId)}").onClick.Invoke();
                    FindButton($"Field_{attack.TargetPlayerId}_{FindSlot(before, attack.TargetPlayerId, attack.TargetCardId)}").onClick.Invoke();
                    GameState settled = controller.State;
                    Assert.That(settled.DiscardPile.Count, Is.EqualTo(before.DiscardPile.Count + 2));
                    for (int frame = 0; frame < 20 && animator.VisibleGhostCount < 2; frame++) yield return null;
                    Assert.That(animator.VisibleGhostCount, Is.EqualTo(2));
                    Assert.That(controller.CanHumanAct, Is.False);
                    controller.SetFastMode(true);
                    yield return WaitForHumanOrEnd(controller);
                    Assert.That(animator.VisibleGhostCount, Is.Zero);
                    Assert.That(GameObject.Find("DiscardPile").GetComponentInChildren<Text>().text, Does.Contain(controller.State.DiscardPile.Count.ToString()));
                    Assert.That(GameObject.Find("DiscardFace").GetComponent<Text>().text, Is.EqualTo(GreyboxGameView.CardLabel(controller.State.DiscardPile.Last())));
                    Assert.That(GameObject.Find("Order").GetComponent<Text>().text, Is.EqualTo(PrototypeLocale.Text(controller.State.Order==OrderDirection.Ascending?"ascending":"descending")));
                    yield break;
                }
                GameAction chosen = policy.ChooseAction(observation);
                if (chosen is DeployAction deploy)
                {
                    FindButton($"Hand_{deploy.CardId.Value}").onClick.Invoke();
                    FindButton($"Field_Human_{deploy.FieldSlot}").onClick.Invoke();
                }
                else FindButton("Skip").onClick.Invoke();
            }
            Assert.Fail("固定种子未产生真人合法攻击局面。");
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

        /// <summary>将实际桌面临时渲染至指定大小的画布截图，并恢复原始画布设置。</summary>
        /// <param name="path">显式指定的预览图片路径。</param>
        private static void CapturePreview(string path)
        {
            Canvas canvas = Object.FindObjectOfType<GreyboxGameController>().GetComponent<Canvas>();
            var camera = new GameObject("PreviewCamera", typeof(Camera)).GetComponent<Camera>();
            var target = new RenderTexture(1920, 1080, 24);
            var texture = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            RenderMode oldMode = canvas.renderMode;
            Camera oldCamera = canvas.worldCamera;
            float oldDistance = canvas.planeDistance;
            RenderTexture oldTarget = RenderTexture.active;
            try
            {
                camera.enabled = false;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                camera.orthographic = true;
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 10;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                texture.Apply();
                System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = oldTarget;
                canvas.renderMode = oldMode;
                canvas.worldCamera = oldCamera;
                canvas.planeDistance = oldDistance;
                camera.targetTexture = null;
                Object.Destroy(camera.gameObject); Object.Destroy(target); Object.Destroy(texture);
                Canvas.ForceUpdateCanvases();
            }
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
