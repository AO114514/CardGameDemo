using System;
using System.Linq;
using ReverseCards.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ReverseCards.Debugging
{
    public static class GreyboxSceneBuilder
    {
        private const string SamplePath = "Assets/Scenes/SampleScene.unity";
        private const string GamePath = "Assets/Scenes/Game.unity";

        /// <summary>保留正式场景资源编号，生成第五阶段的美术、预制件和桌面布局。</summary>
        [MenuItem("Reverse Cards/Build Presentation Scene")]
        public static void Build()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SamplePath) != null)
            {
                string error = AssetDatabase.MoveAsset(SamplePath, GamePath);
                if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
            }

            var scene = EditorSceneManager.OpenScene(GamePath);
            GameObject canvasObject = scene.GetRootGameObjects().FirstOrDefault(root => root.name == "Canvas");
            if (canvasObject == null) canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            else
            {
                Transform oldTable = canvasObject.transform.Find("Table");
                if (oldTable != null) UnityEngine.Object.DestroyImmediate(oldTable.gameObject);
                var oldAnimator = canvasObject.GetComponent<PresentationAnimator>();
                if (oldAnimator != null) UnityEngine.Object.DestroyImmediate(oldAnimator);
                var oldAudio = canvasObject.GetComponent<AudioSource>();
                if (oldAudio != null) UnityEngine.Object.DestroyImmediate(oldAudio);
            }
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var view = canvasObject.GetComponent<GreyboxGameView>();
            if (view == null) view = canvasObject.AddComponent<GreyboxGameView>();
            Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/NotoSansSC-Regular.otf");
            if (font == null) throw new InvalidOperationException("未找到授权中文字体。");
            Sprite rounded = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Rounded.png");
            Sprite table = PrototypeArtCatalog.Get("Backgrounds/table");
            Sprite back = PrototypeArtCatalog.Get("Cards/back");
            Sprite empty = PrototypeArtCatalog.Get("UI/slot_empty");
            Sprite[] suits = new[]{"spades","clubs","hearts","diamonds","joker"}.Select(name=>PrototypeArtCatalog.Get("Symbols/"+name)).ToArray();
            Sprite[] avatars = new[]{"cat","fox","bear"}.Select(name=>PrototypeArtCatalog.Get("Avatars/"+name)).ToArray();
            view.Configure(font, rounded, table, back, avatars, null, null);
            GameObject card = CreateCardPrefab(font, rounded, back, suits, empty, false);
            GameObject field = CreateCardPrefab(font, rounded, back, suits, empty, true);
            view.Configure(font, rounded, table, back, avatars, card, field);
            view.BuildLayout((prefab, parent) => (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent));
            view.ConfigureGlobe(PrototypeArtCatalog.Get("UI/globe"));
            view.ApplyPrototypeArtwork();
            Transform tableRoot = canvasObject.transform.Find("Table");
            Connect(tableRoot.Find("Player_Human/ActionPanel"), "Assets/Prefabs/UI/ActionPanel.prefab");
            Connect(tableRoot.Find("Center/OrderIndicator"), "Assets/Prefabs/UI/OrderIndicator.prefab");
            Connect(tableRoot.Find("ResultPanel"), "Assets/Prefabs/UI/ResultPanel.prefab");
            Connect(tableRoot.Find("Player_Human"), "Assets/Prefabs/Players/PlayerArea.prefab");
            Connect(tableRoot.Find("Player_Left"), "Assets/Prefabs/Players/PlayerAreaLeft.prefab");
            Connect(tableRoot.Find("Player_Right"), "Assets/Prefabs/Players/PlayerAreaRight.prefab");
            view.ReconnectFieldViews();
            string[] cueNames = Enum.GetNames(typeof(SoundCue));
            AudioClip[] clips = cueNames.Select(name => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/SFX/{name}.wav")).ToArray();
            view.ConfigureAnimator(clips);
            if (canvasObject.GetComponent<GreyboxGameController>() == null) canvasObject.AddComponent<GreyboxGameController>();
            if (!scene.GetRootGameObjects().Any(root => root.name == "EventSystem")) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("无法保存灰盒场景。");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(GamePath, true) };
            AssetDatabase.SaveAssets();
        }

        /// <summary>保存通用卡牌或带场位组件的预制件，统一使用同一套牌面资源。</summary>
        /// <param name="font">牌面字体。</param><param name="face">正面底图。</param><param name="back">卡背底图。</param>
        /// <param name="suits">图标数组。</param><param name="empty">空位精灵。</param><param name="field">是否生成场位。</param>
        /// <returns>已保存的预制件资源。</returns>
        private static GameObject CreateCardPrefab(Font font, Sprite face, Sprite back, Sprite[] suits, Sprite empty, bool field)
        {
            string name = field ? "FieldSlot" : "CardView";
            var instance = new GameObject(name, typeof(RectTransform), typeof(CardView));
            instance.GetComponent<CardView>().Configure(font, face, back, suits, empty);
            if (field) instance.AddComponent<FieldSlot>();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, $"Assets/Prefabs/Cards/{name}.prefab");
            UnityEngine.Object.DestroyImmediate(instance);
            return prefab;
        }

        /// <summary>将桌面组件保存并连接到对应预制件，保留场景已有的组件引用。</summary>
        /// <param name="root">待保存组件的根节点。</param><param name="path">预制件资源路径。</param>
        private static void Connect(Transform root, string path)
        {
            if (root == null || PrefabUtility.SaveAsPrefabAssetAndConnect(root.gameObject, path, InteractionMode.AutomatedAction) == null)
                throw new InvalidOperationException($"无法保存预制件：{path}");
        }
    }
}
