using UnityEngine;
using UnityEngine.UI;

namespace ReverseCards.Presentation
{
    public sealed class ResultPanel : MonoBehaviour
    {
        [SerializeField] private Text label;
        [SerializeField] private Image background;

        /// <summary>关联结算面板的背景和文字。</summary>
        /// <param name="text">胜负结果文字。</param>
        /// <param name="image">背景图像。</param>
        public void Configure(Text text, Image image) { label = text; background = image; }

        /// <summary>显示正式结算结果，使用不同背景区分真人获胜和未获胜。</summary>
        /// <param name="value">包含全部胜者的文字。</param>
        /// <param name="won">真人是否获胜。</param>
        public void Show(string value, bool won)
        {
            label.text = value;
            PrototypeArtCatalog.Apply(background,"UI/dialog");
            label.color = won ? new Color32(88,74,125,255) : GreyboxLayout.Ink;
            gameObject.SetActive(true);
        }
    }
}
