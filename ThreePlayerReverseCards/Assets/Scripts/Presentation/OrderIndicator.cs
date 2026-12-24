using ReverseCards.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ReverseCards.Presentation
{
    public sealed class OrderIndicator : MonoBehaviour
    {
        [SerializeField] private Text label;
        [SerializeField] private Image background;

        /// <summary>绑定牌序标识的文字和背景。</summary>
        /// <param name="text">牌序文字。</param>
        /// <param name="image">背景图像。</param>
        public void Configure(Text text, Image image) { label = text; background = image; }

        /// <summary>同步当前牌序，文字与颜色共同区分两种状态。</summary>
        /// <param name="order">正式规则返回的当前牌序。</param>
        public void Render(OrderDirection order)
        {
            label.text = GreyboxGameView.OrderLabel(order);
            label.color = GreyboxLayout.Ink;
            background.color = order == OrderDirection.Ascending ? GreyboxLayout.Selected : new Color32(188, 164, 245, 255);
        }
    }
}
