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
        [SerializeField] private Image artwork;
        private Image halo;
        public Button Button => button;
        public Sprite EmptySprite => PrototypeArtCatalog.Get("UI/slot_empty");
        public bool IsFaceDown { get; private set; }
        public CardId? DisplayedCardId { get; private set; }
        private bool pulsing;

        private void Update()
        {
            if(!pulsing||halo==null||halo.sprite==null)return;
            Color color=halo.color; color.a=Mathf.Lerp(.65f,1,(Mathf.Sin(Time.unscaledTime*5)+1)*.5f); halo.color=color;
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

        /// <summary>在原有按钮内建立独立画面层，让高亮图在牌面背后显示且不改变点击区域。</summary>
        private void EnsureArtwork()
        {
            halo=GetComponent<Image>();
            if(artwork==null)
            {
                artwork=GreyboxLayout.Background(GreyboxLayout.Rect(transform,"PrototypeArtwork",Vector2.zero,Vector2.one),Color.white);
            }
            artwork.transform.SetAsLastSibling();
            artwork.raycastTarget=false;
            button.targetGraphic=artwork;
            halo.raycastTarget=true;
            var shadow=GetComponent<Shadow>(); if(shadow!=null)shadow.enabled=false;
            border.enabled=false;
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
            EnsureArtwork();
            Sprite cardArt=faceDown?PrototypeArtCatalog.Get("Cards/back"):card==null?PrototypeArtCatalog.Get(target?"UI/slot_deploy":"UI/slot_empty"):PrototypeArtCatalog.CardFace(card);
            artwork.sprite=cardArt; artwork.type=Image.Type.Simple; artwork.preserveAspect=true; artwork.color=Color.white;
            halo.sprite=!faceDown&&card!=null&&(target||selected)?PrototypeArtCatalog.Get(target?"UI/slot_attack":"UI/slot_selected"):null;
            halo.type=Image.Type.Simple; halo.color=halo.sprite==null?Color.clear:Color.white;
            label.rectTransform.anchorMin = card == null ? new Vector2(0.04f, 0.04f) : new Vector2(0.04f, 0.65f);
            label.rectTransform.anchorMax = card == null ? new Vector2(0.96f, 0.98f) : new Vector2(0.38f, 0.98f);
            label.rectTransform.offsetMin=label.rectTransform.offsetMax=Vector2.zero;
            string corner = card == null ? "＋" : card.IsJoker ? "JOKER" : GreyboxGameView.CardLabel(card).Substring(1) + "\n" + GreyboxGameView.CardLabel(card).Substring(0, 1);
            label.text = faceDown ? string.Empty : corner + (card == null && target ? "\n可选" : "");
            label.color = Color.clear;
            lowerCorner.text = card == null || faceDown ? string.Empty : corner;
            lowerCorner.color = label.color;
            emblem.enabled = false;
            ColorBlock colors = button.colors;
            colors.disabledColor = Color.white;
            button.colors = colors;
            button.interactable = interactable;
        }
    }
}
