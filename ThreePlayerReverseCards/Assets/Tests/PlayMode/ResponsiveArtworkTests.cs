using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using ReverseCards.Core;
using ReverseCards.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ReverseCards.PlayMode.Tests
{
    /// <summary>
    /// 检查实时界面状态在多种分辨率下的渲染结果。
    /// </summary>
    public sealed class ResponsiveArtworkTests
    {
        private static readonly int[][] Sizes =
        {
            new[] { 1280, 720 },
            new[] { 1600, 900 },
            new[] { 1920, 1080 },
            new[] { 2560, 1440 },
            new[] { 1024, 768 }
        };

        /// <summary>
        /// 通过实际按钮事件依次呈现主菜单、选中手牌、合法攻击目标、待选空位及英文教程，并逐分辨率留存截图。
        /// </summary>
        /// <returns>逐帧执行并生成验收截图的协程。</returns>
        [UnityTest]
        public IEnumerator CaptureLiveInteractionAcrossResolutions()
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/Acceptance"));
            if (System.Environment.GetCommandLineArgs().Contains("-artPreview")) Directory.CreateDirectory(folder);
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            GreyboxGameController controller = Object.FindObjectOfType<GreyboxGameController>();
            Assert.That(controller, Is.Not.Null);
            controller.SetFastMode(true);
            Canvas canvas = controller.GetComponent<Canvas>();

            // 主菜单在未开始对局时呈现，先检查四种横屏和一种窄屏。
            yield return CaptureSet(canvas, "MainMenu", folder);

            int seed = Enumerable.Range(0, 200).First(value => GameFactory.CreateGame(value).CurrentPlayerId == PlayerId.Human);
            controller.StartMatch(seed);
            yield return WaitForHumanOrEnd(controller);
            Assert.That(controller.CanHumanAct, Is.True);
            yield return CaptureSet(canvas, "Board", folder);

            // 用真实按钮的 onClick 事件选择并取消手牌，核对底图和高亮精灵确实切换。
            DeployAction deploy = GameRules.GetLegalActions(controller.State).OfType<DeployAction>().First();
            Button hand = FindButton($"Hand_{deploy.CardId.Value}");
            Button field = FindButton($"Field_Human_{deploy.FieldSlot}");
            hand.onClick.Invoke();
            yield return null;
            Assert.That(hand.GetComponent<Image>().sprite, Is.SameAs(PrototypeArtCatalog.Get("UI/slot_selected")));
            Assert.That(field.image.sprite, Is.SameAs(PrototypeArtCatalog.Get("UI/slot_deploy")));
            yield return CaptureSet(canvas, "HandSelected", folder);

            hand.onClick.Invoke();
            yield return null;
            Assert.That(hand.GetComponent<Image>().sprite, Is.Not.SameAs(PrototypeArtCatalog.Get("UI/slot_selected")));
            Assert.That(field.image.sprite, Is.SameAs(PrototypeArtCatalog.Get("UI/slot_empty")));

            // 再次选择后点击合法空场位完成上阵，再通过界面推进到出现合法攻击的真人回合。
            hand.onClick.Invoke();
            yield return null;
            field.onClick.Invoke();
            AttackAction attack = null;
            for (int turn = 0; turn < 80; turn++)
            {
                yield return WaitForHumanOrEnd(controller);
                if (controller.State.IsEnded) break;
                Assert.That(controller.CanHumanAct, Is.True);
                var actions = GameRules.GetLegalActions(controller.State);
                attack = actions.OfType<AttackAction>().FirstOrDefault();
                if (attack != null) break;
                DeployAction next = actions.OfType<DeployAction>().FirstOrDefault();
                if (next != null)
                {
                    FindButton($"Hand_{next.CardId.Value}").onClick.Invoke();
                    yield return null;
                    FindButton($"Field_Human_{next.FieldSlot}").onClick.Invoke();
                }
                else
                {
                    FindButton("Skip").onClick.Invoke();
                }
            }
            Assert.That(attack, Is.Not.Null, "界面推进后未找到可用于验收高亮的合法攻击。");
            Assert.That(controller.State.IsEnded, Is.False);

            int ownSlot = Enumerable.Range(0, PlayerState.FieldCapacity)
                .First(index => controller.State.GetPlayer(PlayerId.Human).Field[index]?.Id.Equals(attack.AttackerCardId) == true);
            int targetSlot = Enumerable.Range(0, PlayerState.FieldCapacity)
                .First(index => controller.State.GetPlayer(attack.TargetPlayerId).Field[index]?.Id.Equals(attack.TargetCardId) == true);
            GameObject attacker = GameObject.Find($"Field_Human_{ownSlot}");
            GameObject target = GameObject.Find($"Field_{attack.TargetPlayerId}_{targetSlot}");
            attacker.GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.That(attacker.GetComponent<Image>().sprite, Is.SameAs(PrototypeArtCatalog.Get("UI/slot_selected")));
            Assert.That(target.GetComponent<Image>().sprite, Is.SameAs(PrototypeArtCatalog.Get("UI/slot_attack")));
            yield return CaptureSet(canvas, "AttackTarget", folder);

            // 英文第 5 页文本最长，用其检查教程弹窗在最小与最大目标分辨率下的换行和边界。
            controller.Cancel();
            int originalLanguage = PrototypeLocale.Current;
            try
            {
                FindButton("Language").onClick.Invoke();
                FindButton("Language_1").onClick.Invoke();
                FindButton("Help").onClick.Invoke();
                for (int page = 0; page < 4; page++) FindButton("HelpNext").onClick.Invoke();
                yield return null;
                yield return CaptureSet(canvas, "HelpEnglishPage5", folder);
            }
            finally
            {
                controller.CloseHelp();
                PrototypeLocale.Select(originalLanguage);
            }
            Debug.Log("[ResponsiveArtwork] 所有多分辨率交互状态截图已完成。");
        }

        /// <summary>
        /// 对当前界面逐一渲染到所有验收分辨率并保存 PNG。
        /// </summary>
        /// <param name="canvas">正在运行的场景 Canvas。</param>
        /// <param name="label">文件状态前缀。</param>
        /// <param name="folder">验收截图输出目录。</param>
        /// <returns>逐分辨率渲染的协程。</returns>
        private static IEnumerator CaptureSet(Canvas canvas, string label, string folder)
        {
            foreach (int[] size in Sizes)
            {
                yield return null;
                Canvas.ForceUpdateCanvases();
                string path = Path.Combine(folder, $"{label}_{size[0]}x{size[1]}.png");
                if (System.Environment.GetCommandLineArgs().Contains("-artPreview")) Capture(canvas, size[0], size[1], path);
                Debug.Log($"[ResponsiveArtwork] {label} {size[0]}x{size[1]} -> {path}");
            }
        }

        /// <summary>
        /// 使用临时正交相机与渲染纹理输出 Canvas，并在结束后恢复原始播放设置。
        /// </summary>
        /// <param name="canvas">待输出的场景 Canvas。</param>
        /// <param name="width">输出宽度。</param>
        /// <param name="height">输出高度。</param>
        /// <param name="path">PNG 保存路径。</param>
        private static void Capture(Canvas canvas, int width, int height, string path)
        {
            GameObject cameraObject = new GameObject("ResponsiveArtworkCamera", typeof(Camera));
            Camera camera = cameraObject.GetComponent<Camera>();
            RenderTexture target = new RenderTexture(width, height, 24);
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false);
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
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = oldTarget;
                canvas.renderMode = oldMode;
                canvas.worldCamera = oldCamera;
                canvas.planeDistance = oldDistance;
                camera.targetTexture = null;
                Object.Destroy(cameraObject);
                Object.Destroy(target);
                Object.Destroy(texture);
                Canvas.ForceUpdateCanvases();
            }
        }

        /// <summary>
        /// 等待两名自动玩家完成当前流程并让出真人输入或结束对局。
        /// </summary>
        /// <param name="controller">正在运行的场景控制器。</param>
        /// <returns>带帧数上限的等待协程。</returns>
        private static IEnumerator WaitForHumanOrEnd(GreyboxGameController controller)
        {
            for (int frame = 0; frame < 1500; frame++)
            {
                if (controller.CanHumanAct || controller.State.IsEnded) yield break;
                yield return null;
            }
            Assert.Fail("自动回合未在诊断帧数内完成推进。");
        }

        /// <summary>
        /// 查找当前激活的实际场景按钮。
        /// </summary>
        /// <param name="name">按钮对象名称。</param>
        /// <returns>对应按钮组件。</returns>
        private static Button FindButton(string name)
        {
            GameObject gameObject = GameObject.Find(name);
            Assert.That(gameObject, Is.Not.Null, name);
            return gameObject.GetComponent<Button>();
        }
    }
}
