using UnityEngine;
using UnityEngine.UI;

namespace ReverseCards.Presentation
{
    internal static class GreyboxLayout
    {
        public static readonly Color Backdrop = new Color32(28, 35, 45, 255);
        public static readonly Color Panel = new Color32(46, 56, 69, 255);
        public static readonly Color Slot = new Color32(82, 93, 106, 255);
        public static readonly Color Paper = new Color32(235, 235, 223, 255);
        public static readonly Color Ink = new Color32(22, 27, 31, 255);
        public static readonly Color Red = new Color32(162, 41, 53, 255);
        public static readonly Color Highlight = new Color32(139, 218, 159, 255);
        public static readonly Color Selected = new Color32(255, 211, 112, 255);

        /// <summary>创建使用相对锚点和内边距的矩形界面区域。</summary>
        /// <param name="parent">父矩形。</param>
        /// <param name="name">层级中的对象名称。</param>
        /// <param name="min">左下锚点。</param>
        /// <param name="max">右上锚点。</param>
        /// <param name="padding">每条边的内边距。</param>
        /// <returns>新建的矩形变换。</returns>
        public static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max, float padding = 0)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
            return rect;
        }

        /// <summary>为指定矩形添加不拦截输入的背景色。</summary>
        /// <param name="rect">需要背景的矩形。</param>
        /// <param name="color">背景颜色。</param>
        /// <returns>可供运行时更新的背景图像。</returns>
        public static Image Background(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>创建居中或指定对齐方式的自适应占位文本。</summary>
        /// <param name="rect">承载文本的矩形。</param>
        /// <param name="font">使用的灰盒字体。</param>
        /// <param name="value">初始文本。</param>
        /// <param name="size">参考分辨率中的字号上限。</param>
        /// <param name="alignment">文字对齐方式。</param>
        /// <returns>创建的文本组件。</returns>
        public static Text Text(RectTransform rect, Font font, string value, int size, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 13;
            text.resizeTextMaxSize = size;
            text.alignment = alignment;
            text.color = Color.white;
            text.text = value;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>创建带背景和独立文本子对象的按钮。</summary>
        /// <param name="rect">按钮所在矩形。</param>
        /// <param name="font">按钮使用的字体。</param>
        /// <param name="value">初始按钮文字。</param>
        /// <param name="size">按钮文字字号上限。</param>
        /// <returns>绑定点击和更新状态的按钮组件。</returns>
        public static Button Button(RectTransform rect, Font font, string value, int size)
        {
            Image image = Background(rect, Slot);
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f);
            colors.pressedColor = new Color(0.73f, 0.73f, 0.73f);
            colors.disabledColor = new Color(0.48f, 0.48f, 0.48f);
            colors.fadeDuration = 0;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            Text(Rect(rect, "Label", Vector2.zero, Vector2.one, 5), font, value, size);
            return button;
        }
    }
}
