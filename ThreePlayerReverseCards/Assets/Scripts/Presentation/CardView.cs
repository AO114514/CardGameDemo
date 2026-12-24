using ReverseCards.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ReverseCards.Presentation
{
    public sealed class CardView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Text label;
        [SerializeField] private Image emblem;
        [SerializeField] private Sprite face;
        [SerializeField] private Sprite back;
        [SerializeField] private Sprite[] suits;
        public Button Button => button;
        public bool IsFaceDown { get; private set; }

        /// <summary>配置通用卡面、卡背和五种牌面图标。</summary>
        /// <param name="font">牌面字体。</param>
        /// <param name="faceSprite">圆角正面底图。</param>
        /// <param name="backSprite">卡背图案。</param>
        /// <param name="icons">按花色及 Joker 顺序排列的图标。</param>
        public void Configure(Font font, Sprite faceSprite, Sprite backSprite, Sprite[] icons)
        {
            face = faceSprite;
            back = backSprite;
            suits = icons;
            button = GreyboxLayout.Button((RectTransform)transform, font, "＋", 30);
            label = button.GetComponentInChildren<Text>();
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = new Vector2(0.04f, 0.47f);
            labelRect.anchorMax = new Vector2(0.96f, 0.98f);
            emblem = GreyboxLayout.Background(GreyboxLayout.Rect(transform, "Emblem", new Vector2(0.24f, 0.08f), new Vector2(0.76f, 0.48f)), Color.white);
            emblem.preserveAspect = true;
            Render(null, false, false, false);
        }

        /// <summary>以同一预制件呈现公开牌、空场位、选择状态或不含隐藏信息的卡背。</summary>
        /// <param name="card">公开牌或本人手牌；为空时显示空槽。</param>
        /// <param name="target">是否为合法目标。</param>
        /// <param name="selected">是否已选中。</param>
        /// <param name="interactable">是否可点击。</param>
        /// <param name="faceDown">是否仅显示卡背。</param>
        public void Render(Card card, bool target, bool selected, bool interactable, bool faceDown = false)
        {
            IsFaceDown = faceDown;
            button.image.sprite = faceDown ? back : face;
            button.image.type = faceDown ? Image.Type.Simple : Image.Type.Sliced;
            button.image.color = faceDown ? Color.white : target ? GreyboxLayout.Highlight : selected ? GreyboxLayout.Selected : card == null ? GreyboxLayout.Slot : GreyboxLayout.Paper;
            label.rectTransform.anchorMin = new Vector2(0.04f, card == null ? 0.04f : 0.47f);
            label.text = faceDown ? string.Empty : (card == null ? "＋" : GreyboxGameView.CardLabel(card)) + (target ? "\n可选" : selected ? "\n已选" : "");
            label.color = card == null && !target ? Color.white : card != null && card.Color == CardColor.Red ? GreyboxLayout.Red : GreyboxLayout.Ink;
            emblem.enabled = !faceDown && card != null;
            if (emblem.enabled)
            {
                emblem.sprite = suits[card.IsJoker ? 4 : (int)card.Suit];
                emblem.color = card.IsJoker ? new Color32(117, 83, 174, 255) : card.Color == CardColor.Red ? GreyboxLayout.Red : GreyboxLayout.Ink;
            }
            ColorBlock colors = button.colors;
            colors.disabledColor = Color.white;
            button.colors = colors;
            button.interactable = interactable;
        }
    }
}
