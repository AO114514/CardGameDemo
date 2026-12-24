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
        [SerializeField] private Text lowerCorner;
        [SerializeField] private Outline border;
        [SerializeField] private Sprite face;
        [SerializeField] private Sprite back;
        [SerializeField] private Sprite empty;
        [SerializeField] private Sprite[] suits;
        public Button Button => button;
        public Sprite EmptySprite => empty;
        public bool IsFaceDown { get; private set; }
        public CardId? DisplayedCardId { get; private set; }
        private bool pulsing;

        private void Update()
        {
            if(!pulsing||border==null)return;
            Color color=border.effectColor; color.a=Mathf.Lerp(.65f,1,(Mathf.Sin(Time.unscaledTime*5)+1)*.5f); border.effectColor=color;
        }

        /// <summary>配置通用卡面、卡背和五种牌面图标。</summary>
        /// <param name="font">牌面字体。</param>
        /// <param name="faceSprite">圆角正面底图。</param>
        /// <param name="backSprite">卡背图案。</param>
        /// <param name="icons">按花色及 Joker 顺序排列的图标。</param>
        /// <param name="emptySprite">虚线空场位。</param>
        public void Configure(Font font, Sprite faceSprite, Sprite backSprite, Sprite[] icons, Sprite emptySprite)
        {
            face = faceSprite;
            back = backSprite;
            empty = emptySprite;
            suits = icons;
            button = GreyboxLayout.Button((RectTransform)transform, font, "＋", 30);
            label = button.GetComponentInChildren<Text>();
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = new Vector2(0.04f, 0.65f);
            labelRect.anchorMax = new Vector2(0.38f, 0.98f);
            label.resizeTextMaxSize = 20;
            label.resizeTextMinSize = 9;
            labelRect.offsetMin=labelRect.offsetMax=Vector2.zero;
            lowerCorner = GreyboxLayout.Text(GreyboxLayout.Rect(transform, "LowerCorner", new Vector2(0.62f, 0.02f), new Vector2(0.96f, 0.35f), 2), font, "", 20);
            lowerCorner.transform.localRotation = Quaternion.Euler(0, 0, 180);
            lowerCorner.resizeTextMinSize=9;
            emblem = GreyboxLayout.Background(GreyboxLayout.Rect(transform, "Emblem", new Vector2(0.18f, 0.27f), new Vector2(0.82f, 0.73f)), Color.white);
            emblem.preserveAspect = true;
            border = gameObject.AddComponent<Outline>();
            border.effectDistance = new Vector2(3, -3);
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
            DisplayedCardId=faceDown||card==null? (CardId?)null:card.Id;
            pulsing=target;
            button.image.sprite = faceDown ? back : card==null?empty:face;
            button.image.type = faceDown||card==null ? Image.Type.Simple : Image.Type.Sliced;
            button.image.color = faceDown || card==null ? Color.white : card.IsJoker ? new Color32(255, 242, 214, 255) : GreyboxLayout.Paper;
            border.effectColor = target ? (card == null ? GreyboxLayout.Highlight : GreyboxLayout.Attack) : selected ? GreyboxLayout.Selection : new Color32(48, 45, 67, 255);
            border.enabled = !faceDown&&(card!=null||target||selected);
            label.rectTransform.anchorMin = card == null ? new Vector2(0.04f, 0.04f) : new Vector2(0.04f, 0.65f);
            label.rectTransform.anchorMax = card == null ? new Vector2(0.96f, 0.98f) : new Vector2(0.38f, 0.98f);
            label.rectTransform.offsetMin=label.rectTransform.offsetMax=Vector2.zero;
            string corner = card == null ? "＋" : card.IsJoker ? "JOKER" : GreyboxGameView.CardLabel(card).Substring(1) + "\n" + GreyboxGameView.CardLabel(card).Substring(0, 1);
            label.text = faceDown ? string.Empty : corner + (card == null && target ? "\n可选" : "");
            label.color = card == null ? (target ? GreyboxLayout.Highlight : new Color32(167, 194, 182, 255)) : card.IsJoker ? new Color32(114, 84, 179, 255) : card.Color == CardColor.Red ? GreyboxLayout.Red : GreyboxLayout.Ink;
            lowerCorner.text = card == null || faceDown ? string.Empty : corner;
            lowerCorner.color = label.color;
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
