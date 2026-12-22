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

        /// <summary>保留模板场景的资源编号，将其转换为带静态 UI 的可运行灰盒场景。</summary>
        [MenuItem("Reverse Cards/Build Greybox Scene")]
        public static void Build()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SamplePath) != null)
            {
                string error = AssetDatabase.MoveAsset(SamplePath, GamePath);
                if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
            }

            var scene = EditorSceneManager.OpenScene(GamePath);
            if (scene.GetRootGameObjects().Any(root => root.name == "Canvas"))
                throw new InvalidOperationException("灰盒界面已存在，停止生成以保护现有场景内容。");

            var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var view = canvasObject.AddComponent<GreyboxGameView>();
            view.BuildLayout();
            canvasObject.AddComponent<GreyboxGameController>();
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("无法保存灰盒场景。");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(GamePath, true) };
            AssetDatabase.SaveAssets();
        }
    }
}
