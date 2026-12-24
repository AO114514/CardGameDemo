using ReverseCards.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ReverseCards.Presentation
{
    public sealed class OrderIndicator : MonoBehaviour
    {
        [SerializeField] private Text label;
        [SerializeField] private Image background;
        [SerializeField] private Text caption;
        [SerializeField] private Text range;

        /// <summary>绑定牌序标识的文字和背景。</summary>
        /// <param name="text">牌序文字。</param>
        /// <param name="image">背景图像。</param>
        /// <param name="heading">牌序标题。</param><param name="rangeLabel">点数范围。</param>
        public void Configure(Text text, Image image, Text heading, Text rangeLabel) { label = text; background = image; caption=heading; range=rangeLabel; }

        /// <summary>同步当前牌序，文字与颜色共同区分两种状态。</summary>
        /// <param name="order">正式规则返回的当前牌序。</param>
        public void Render(OrderDirection order)
        {
            label.text = PrototypeLocale.Text(order==OrderDirection.Ascending?"ascending":"descending");
            caption.text=PrototypeLocale.Text("order");
            range.text=order==OrderDirection.Ascending?"2 < 3 < … < A":"2 > 3 > … > A";
            label.color = GreyboxLayout.Ink;
            background.color = order == OrderDirection.Ascending ? new Color32(249,217,152,255) : new Color32(212,197,255,255);
        }
    }
}
