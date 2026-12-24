using System;
using System.Collections.Generic;
using System.Linq;
using ReverseCards.AI;
using ReverseCards.Core;
using UnityEngine;
using UnityEngine.UI;
using static ReverseCards.Presentation.GreyboxLayout;

namespace ReverseCards.Presentation
{
    public sealed class GreyboxGameView : MonoBehaviour
    {
        [SerializeField] private Image[] playerPanels;
        [SerializeField] private Text[] playerLabels;
        [SerializeField] private Button[] fieldButtons;
        [SerializeField] private RectTransform handContent;
        [SerializeField] private ScrollRect handScroll;
        [SerializeField] private Text handLabel;
        [SerializeField] private Text drawLabel;
        [SerializeField] private Text discardLabel;
        [SerializeField] private Text discardFaceLabel;
        [SerializeField] private Text orderLabel;
        [SerializeField] private Text turnLabel;
        [SerializeField] private Text hintLabel;
        [SerializeField] private Text noticeLabel;
        [SerializeField] private Text skipsLabel;
        [SerializeField] private Text logLabel;
        [SerializeField] private Button skipButton;
        [SerializeField] private Button cancelButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button closeSettingsButton;
        [SerializeField] private Button difficultyButton;
        [SerializeField] private Button speedButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Text resultLabel;
        [SerializeField] private Button resultRestartButton;
        [SerializeField] private Font presentationFont;
        [SerializeField] private Sprite roundedSprite;
        [SerializeField] private Sprite tableSprite;
        [SerializeField] private Sprite cardBack;
        [SerializeField] private Sprite[] avatars;
        [SerializeField] private GameObject cardPrefab;
        [SerializeField] private GameObject fieldPrefab;
        [SerializeField] private PlayerArea[] playerAreas;
        [SerializeField] private ActionPanel actionPanel;
        [SerializeField] private OrderIndicator orderIndicator;
        [SerializeField] private ResultPanel resultView;
        [SerializeField] private PresentationAnimator animator;
        [SerializeField] private Text roundLabel;
        [SerializeField] private Text removedLabel;
        [SerializeField] private Text centerHint;
        [SerializeField] private Text[] fieldCounts;
        [SerializeField] private Text[] turnTags;
        [SerializeField] private Text[] handCounts;
        [SerializeField] private Image[] miniBacks;
        [SerializeField] private GameObject mainMenu;
        [SerializeField] private GameObject creditsPanel;
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button menuQuitButton;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button creditsBackButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private Button helpButton;
        [SerializeField] private Button languageButton;
        [SerializeField] private GameObject languagePanel;
        [SerializeField] private Button[] languageOptions;
        [SerializeField] private Text ownHandCount;
        [SerializeField] private Button helpClose;
        [SerializeField] private Button helpPrevious;
        [SerializeField] private Button helpNext;
        [SerializeField] private GameObject helpPanel;
        [SerializeField] private Text helpText;
        [SerializeField] private Text helpNote;
        [SerializeField] private RectTransform helpIllustration;
        [SerializeField] private Text skipValue;
        [SerializeField] private Image[] skipDots;
        [SerializeField] private GameObject reversalPanel;
        [SerializeField] private Text reversalText;
        private int helpPage;

        private readonly List<Button> handButtons = new List<Button>();
        private readonly Dictionary<Button, Text> buttonLabels = new Dictionary<Button, Text>();
        private GreyboxGameController controller;
        private Font runtimeFont;
        private Func<GameObject, Transform, GameObject> instantiateField;
        public PresentationAnimator Animator => animator;
        public RectTransform DrawAnchor => (RectTransform)drawLabel.transform.parent.Find("PileIcon");
        public RectTransform DiscardAnchor => (RectTransform)discardLabel.transform.parent.Find("PileIcon");
        public RectTransform NoticeAnchor => noticeLabel.rectTransform;
        public bool HelpVisible => helpPanel.activeSelf;
        public RectTransform ReversalAnchor => reversalText.rectTransform;

        /// <summary>连接动作表现组件与按类型排列的音效资源。</summary>
        /// <param name="clips">事件音效剪辑。</param>
        public void ConfigureAnimator(AudioClip[] clips)
        {
            animator = gameObject.AddComponent<PresentationAnimator>();
            animator.Configure(this, cardPrefab, clips);
        }

        /// <summary>为语言切换按钮配置网页原型的地球仪图标。</summary><param name="sprite">地球仪精灵。</param>
        public void ConfigureGlobe(Sprite sprite)
        {
            Label(languageButton).text=string.Empty;
            Image icon=Background(Rect(languageButton.transform,"GlobeIcon",new Vector2(.18f,.17f),new Vector2(.82f,.83f)),Paper);
            icon.sprite=sprite; icon.type=Image.Type.Simple; icon.preserveAspect=true;
        }

        /// <summary>按座位和场位名称重新关联预制件实例，避免重新保存嵌套预制件时引用丢失或错位。</summary>
        public void ReconnectFieldViews()
        {
            fieldButtons = new Button[GameState.PlayerCount * PlayerState.FieldCapacity];
            for (int player = 0; player < GameState.PlayerCount; player++)
            for (int slot = 0; slot < PlayerState.FieldCapacity; slot++)
            {
                PlayerId seat = (PlayerId)player;
                Transform field = transform.Find($"Table/Player_{seat}/Field_{seat}_{slot}");
                if (field == null || field.GetComponent<Button>() == null)
                    throw new InvalidOperationException($"缺少玩家 {seat} 的场位 {slot}。");
                fieldButtons[player * PlayerState.FieldCapacity + slot] = field.GetComponent<Button>();
            }
        }

        /// <summary>获取指定玩家的场位中心控件。</summary>
        /// <param name="player">座位。</param><param name="slot">场位索引。</param>
        /// <returns>用于动画的场位矩形。</returns>
        public RectTransform FieldAnchor(PlayerId player, int slot) => (RectTransform)fieldButtons[(int)player * PlayerState.FieldCapacity + slot].transform;

        /// <summary>取得可见手牌的实际位置，或使用手牌区和对手公开区域作为动画锚点。</summary>
        /// <param name="player">座位。</param><param name="cardId">可选的本人手牌编号。</param>
        /// <returns>牌移动的起点或终点。</returns>
        public RectTransform HandAnchor(PlayerId player, CardId? cardId = null)
        {
            if (player != PlayerId.Human)
            {
                Image first = miniBacks[((int)player - 1) * 7];
                return first.gameObject.activeSelf ? first.rectTransform : playerLabels[(int)player].rectTransform;
            }
            if (cardId.HasValue)
            {
                Button match = handButtons.FirstOrDefault(button => button.gameObject.activeSelf && button.name == $"Hand_{cardId.Value.Value}");
                if (match != null)
                {
                    var rect = (RectTransform)match.transform;
                    Vector2 center = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
                    if (RectTransformUtility.RectangleContainsScreenPoint(handScroll.viewport, center)) return rect;
                }
            }
            return handScroll.viewport;
        }

        /// <summary>动画开始前立即禁用所有真人动作控件。</summary>
        public void LockInput()
        {
            foreach (Button button in handButtons) button.interactable = false;
            foreach (Button button in fieldButtons) button.interactable = false;
            skipButton.interactable = cancelButton.interactable = false;
            handScroll.StopMovement();
            handScroll.enabled = false;
        }

        /// <summary>将判负座位的公开场牌及真人自己的手牌暂时隐藏。</summary>
        /// <param name="player">判负座位。</param><param name="hide">动画层提供的隐藏操作。</param>
        public void HideSeatCards(PlayerId player, Action<RectTransform> hide)
        {
            for (int slot = 0; slot < PlayerState.FieldCapacity; slot++) hide(FieldAnchor(player, slot));
            if (player == PlayerId.Human)
                foreach (Button button in handButtons.Where(button => button.gameObject.activeSelf)) hide((RectTransform)button.transform);
        }

        /// <summary>显示中央事件提示。</summary>
        /// <param name="value">提示文字。</param>
        public void ShowNotice(string value) => noticeLabel.text = value;

        /// <summary>更新弃牌堆最上方公开牌面，新对局时显示空白。</summary>
        /// <param name="card">最近进入弃牌堆的公开牌，空值表示牌堆为空。</param>
        public void ShowDiscard(Card card)
        {
            var icon=discardFaceLabel.transform.parent.GetComponent<Image>();
            icon.sprite=card==null?PrototypeArtCatalog.Get("UI/discard_empty"):PrototypeArtCatalog.CardFace(card);
            icon.color=Color.white; icon.type=Image.Type.Simple; icon.preserveAspect=true;
            discardFaceLabel.text = card == null ? string.Empty : CardLabel(card);
            discardFaceLabel.color = Color.clear;
        }

        /// <summary>将已拆分的原型 PNG 绑定到静态桌面和控件，保留动态文字与交互引用。</summary>
        public void ApplyPrototypeArtwork()
        {
            Transform root=transform.Find("Table");
            PrototypeArtCatalog.Apply(root.GetComponent<Image>(),"Backgrounds/shell");
            Transform board=root.Find("BoardFrame");
            PrototypeArtCatalog.Apply(board.GetComponent<Image>(),"Backgrounds/table");
            foreach(Transform child in board)child.gameObject.SetActive(false);
            var boardShadow=board.GetComponent<Shadow>();if(boardShadow!=null)boardShadow.enabled=false;
            Transform brand=root.Find("Brand");
            PrototypeArtCatalog.Apply(brand.GetComponent<Image>(),"UI/brand",true);brand.localRotation=Quaternion.identity;
            foreach(Transform child in brand)child.gameObject.SetActive(false);
            PrototypeArtCatalog.Apply(root.Find("Language/GlobeIcon").GetComponent<Image>(),"UI/globe",true);
            PrototypeArtCatalog.Apply(root.Find("MainMenu").GetComponent<Image>(),"Backgrounds/shell");
            PrototypeArtCatalog.Apply(root.Find("MainMenu/MenuFelt").GetComponent<Image>(),"Backgrounds/table");
            PrototypeArtCatalog.Apply(creditsPanel.GetComponent<Image>(),"UI/dialog");
            PrototypeArtCatalog.Apply(helpPanel.GetComponent<Image>(),"UI/dialog");
            PrototypeArtCatalog.Apply(resultPanel.GetComponent<Image>(),"UI/dialog");
            PrototypeArtCatalog.Apply(DrawAnchor.GetComponent<Image>(),"Cards/back",true);
            PrototypeArtCatalog.Apply(DiscardAnchor.GetComponent<Image>(),"UI/discard_empty",true);
            foreach(Image mini in miniBacks)PrototypeArtCatalog.Apply(mini,"Cards/mini_back",true);
            string[] portraitKeys={"Avatars/cat","Avatars/fox","Avatars/bear"};
            for(int i=0;i<3;i++)
            {
                PrototypeArtCatalog.Apply(playerPanels[i],"UI/player_panel");
                PrototypeArtCatalog.Apply(playerPanels[i].transform.parent.Find("Avatar").GetComponent<Image>(),portraitKeys[i],true);
            }
            foreach(Button button in root.GetComponentsInChildren<Button>(true))
            {
                if(button.GetComponent<CardView>()!=null||button==cancelButton)continue;
                string key=button==newGameButton||button==skipButton||button==helpNext||button==resultRestartButton?"UI/button_primary":"UI/button_plain";
                PrototypeArtCatalog.Apply(button.image,key);
                if (key == "UI/button_primary") Label(button).color = Ink;
                var shadow=button.GetComponent<Shadow>();if(shadow!=null)shadow.enabled=false;
            }
            orderIndicator.Render(OrderDirection.Ascending);
            EnsureSkipMeter();
            EnsureHelpIllustration();
        }

        /// <summary>在原有连续跳过条中建立两个可随活跃人数变化的原型指示灯。</summary>
        private void EnsureSkipMeter()
        {
            if(skipValue!=null&&skipDots!=null&&skipDots.Length==2)return;
            Transform meter=skipsLabel.transform.parent;
            skipsLabel.rectTransform.anchorMin=new Vector2(.02f,0);skipsLabel.rectTransform.anchorMax=new Vector2(.54f,1);
            skipValue=Text(Rect(meter,"SkipValue",new Vector2(.78f,0),new Vector2(.98f,1)),presentationFont,"0/2",18);
            skipDots=new Image[2];
            for(int i=0;i<2;i++)
            {
                skipDots[i]=Background(Rect(meter,$"SkipDot_{i}",new Vector2(.54f+i*.12f,.20f),new Vector2(.66f+i*.12f,.80f)),Color.white);
                PrototypeArtCatalog.Apply(skipDots[i],"UI/skip_dot",true);
            }
        }

        /// <summary>同步反转事件的牌序标记及中央文字。</summary>
        /// <param name="order">反转后的正式牌序。</param>
        public void ShowOrderNotice(OrderDirection order)
        { orderIndicator.Render(order); ShowNotice($"全局反转！{OrderLabel(order)}"); }

        /// <summary>设置与网页原型一致的全桌反转遮罩。</summary>
        /// <param name="visible">是否显示遮罩。</param><param name="order">反转后牌序。</param>
        public void ShowReversal(bool visible, OrderDirection order = OrderDirection.Ascending)
        {
            reversalText.text = "↻\n"+PrototypeLocale.Text("reversal")+"\n"+PrototypeLocale.Text(order==OrderDirection.Ascending?"reverseToAscending":"reverseToDescending");
            reversalPanel.SetActive(visible);
            if(!visible){CanvasGroup group=reversalPanel.GetComponent<CanvasGroup>();if(group!=null)group.alpha=1; reversalText.rectTransform.localScale=Vector3.one; reversalText.rectTransform.localRotation=Quaternion.identity;}
        }

        /// <summary>配置正式场景所使用的字体、美术和通用预制件。</summary>
        /// <param name="font">可随工程分发的中文字体。</param>
        /// <param name="rounded">圆角精灵。</param>
        /// <param name="table">桌布精灵。</param>
        /// <param name="back">卡背精灵。</param>
        /// <param name="portraits">三个玩家头像。</param>
        /// <param name="card">通用卡牌预制件。</param>
        /// <param name="field">场位预制件。</param>
        public void Configure(Font font, Sprite rounded, Sprite table, Sprite back, Sprite[] portraits, GameObject card, GameObject field)
        {
            presentationFont = font; roundedSprite = rounded; tableSprite = table; cardBack = back; avatars = portraits;
            cardPrefab = card; fieldPrefab = field;
            GreyboxLayout.RoundedSprite = rounded;
        }

        /// <summary>生成正式场景的静态界面，并保存可运行的控件引用。</summary>
        /// <param name="instantiate">编辑器用于保留预制件连接的实例化函数。</param>
        public void BuildLayout(Func<GameObject, Transform, GameObject> instantiate = null)
        {
            instantiateField = instantiate;
            Font font = presentationFont != null ? presentationFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            RectTransform root = Rect(transform, "Table", Vector2.zero, Vector2.one);
            Background(root, Backdrop);
            // 桌面图片四周含木框、阴影和透明留白，需要为玩家面板保留足够内边距。
            RectTransform board = Rect(root, "BoardFrame", new Vector2(0.045f, 0.035f), new Vector2(0.955f, 0.91f));
            Image frame = Background(board, new Color32(52, 42, 74, 255));
            var shadow = frame.gameObject.AddComponent<Shadow>(); shadow.effectColor = new Color32(21, 21, 41, 255); shadow.effectDistance = new Vector2(0, -10);
            Background(Rect(board, "GoldFrame", Vector2.zero, Vector2.one, 7), new Color32(206, 153, 104, 255));
            Background(Rect(board, "WoodFrame", Vector2.zero, Vector2.one, 13), new Color32(141, 101, 78, 255));
            Image table = Background(Rect(board, "Felt", Vector2.zero, Vector2.one, 20), Color.white);
            table.sprite = tableSprite; table.type = Image.Type.Simple;
            for (int i = 0; i < 4; i++)
            {
                Vector2 position = new[] { new Vector2(.29f,.70f), new Vector2(.64f,.62f), new Vector2(.04f,.10f), new Vector2(.85f,.10f) }[i];
                Text decoration = Text(Rect(board, $"SuitDecoration_{i}", position, position + new Vector2(.13f,.24f)), font, new[] { "♠", "♥", "♣", "♦" }[i], 150);
                decoration.color = new Color(0.83f, 0.91f, 0.81f, 0.07f); decoration.transform.localRotation = Quaternion.Euler(0, 0, i % 2 == 0 ? 18 : -18);
            }
            playerPanels = new Image[GameState.PlayerCount];
            playerLabels = new Text[GameState.PlayerCount];
            playerAreas = new PlayerArea[GameState.PlayerCount];
            fieldButtons = new Button[GameState.PlayerCount * PlayerState.FieldCapacity];
            fieldCounts = new Text[3]; turnTags = new Text[3]; handCounts = new Text[3]; miniBacks = new Image[14];

            RectTransform brand = Rect(root, "Brand", new Vector2(.10f,.915f), new Vector2(.14f,.982f));
            Background(brand, Paper); brand.localRotation = Quaternion.Euler(0,0,8);
            Text brandSuit = Text(Rect(brand,"BrandSuit",Vector2.zero,Vector2.one,5),font,"♠",46); brandSuit.color = new Color32(58,49,93,255);
            Text brandHeart = Text(Rect(brand,"BrandHeart",new Vector2(.52f,.02f),new Vector2(.98f,.45f)),font,"♥",25); brandHeart.color = Red;
            Text(Rect(root, "Title", new Vector2(.148f,.946f), new Vector2(.45f,.991f)), font,"三人反转牌", 43, TextAnchor.MiddleLeft);
            Text subtitle = Text(Rect(root,"Subtitle",new Vector2(.148f,.915f),new Vector2(.45f,.949f)),font,"REVERSE CARDS  ·  PvE",19,TextAnchor.MiddleLeft); subtitle.color = Selected;
            roundLabel = Text(Rect(root,"Round",new Vector2(.52f,.928f),new Vector2(.60f,.973f)),font,"第 1 回合",22);
            menuButton = Button(Rect(root,"MainMenuButton",new Vector2(.60f,.924f),new Vector2(.654f,.977f),3),font,"菜单",22);
            helpButton = Button(Rect(root,"Help",new Vector2(.656f,.924f),new Vector2(.72f,.977f),3),font,"玩法",22);
            languageButton = Button(Rect(root,"Language",new Vector2(.722f,.924f),new Vector2(.758f,.977f),3),font,"◎",26);
            settingsButton = Button(Rect(root,"Settings",new Vector2(.76f,.924f),new Vector2(.817f,.977f),3),font,"设置",20);
            restartButton = Button(Rect(root,"Restart",new Vector2(.82f,.924f),new Vector2(.904f,.977f),3),font,"重新开局",22);

            CreateOpponent(root, font, PlayerId.Left, new Vector2(.125f,.42f), new Vector2(.355f,.72f));
            CreateOpponent(root, font, PlayerId.Right, new Vector2(.645f,.42f), new Vector2(.875f,.72f));
            RectTransform center = Rect(root, "Center", new Vector2(.374f,.38f), new Vector2(.626f,.74f), 4);
            RectTransform order = Rect(center, "OrderIndicator", new Vector2(0.02f, 0.77f), new Vector2(0.98f, 1.05f), 6);
            Image orderBackground = Background(order, Selected);
            Text orderIcon=Text(Rect(order,"OrderIcon",new Vector2(.07f,.15f),new Vector2(.16f,.85f)),font,"↻",42); orderIcon.color=Ink;
            Text orderCaption=Text(Rect(order,"OrderCaption",new Vector2(.17f,.49f),new Vector2(.49f,.84f)),font,"全局牌序",16,TextAnchor.MiddleLeft); orderCaption.color=Ink;
            orderLabel = Text(Rect(order,"Order",new Vector2(.17f,.17f),new Vector2(.49f,.53f)),font,"正序",32,TextAnchor.MiddleLeft);
            Text orderRange=Text(Rect(order,"OrderRange",new Vector2(.50f,.08f),new Vector2(.91f,.92f)),font,"2 < 3 < … < A",22,TextAnchor.MiddleRight); orderRange.color=Ink;
            orderIndicator = order.gameObject.AddComponent<OrderIndicator>();
            orderIndicator.Configure(orderLabel,orderBackground,orderCaption,orderRange);
            orderIndicator.Render(OrderDirection.Ascending);
            drawLabel = CreatePile(center, font, "DrawPile", new Vector2(.23f,.40f), new Vector2(.48f,.76f), "摸牌堆 39");
            discardLabel = CreatePile(center, font, "DiscardPile", new Vector2(.52f,.40f), new Vector2(.77f,.76f), "弃牌堆 0");
            turnLabel = Text(Rect(center, "CurrentTurn", new Vector2(.02f,.28f), new Vector2(.98f,.40f)), font, "等待开始", 30);
            turnLabel.color = new Color32(255,241,189,255);
            centerHint = Text(Rect(center,"CenterHint",new Vector2(.02f,.16f),new Vector2(.98f,.28f)),font,"选择手牌上阵，或选择场牌攻击。",19);
            noticeLabel = Text(Rect(center, "Notice", new Vector2(0.02f, 0.10f), new Vector2(0.98f, 0.16f)), font, "", 17);
            noticeLabel.color = Selected;
            RectTransform meter = Rect(center,"SkipMeter",new Vector2(.30f,.005f),new Vector2(.70f,.095f)); Background(meter,new Color32(20,63,74,255));
            skipsLabel = Text(Rect(meter,"Skips",Vector2.zero,Vector2.one),font,"连续跳过  ●●  0/2",18);

            logLabel = Text(Rect(root,"Entries",new Vector2(.10f,.012f),new Vector2(.63f,.052f)),font,"•  牌局已准备。",17,TextAnchor.MiddleLeft);
            RectTransform legend = Rect(root,"Legend",new Vector2(.63f,.012f),new Vector2(.81f,.052f));
            for (int i = 0; i < 2; i++)
            {
                float left = i * .5f;
                Image icon = Background(Rect(legend, $"Icon_{i}", new Vector2(left,.2f), new Vector2(left+.1f,.8f)), Color.white);
                PrototypeArtCatalog.Apply(icon, i == 0 ? "UI/legend_deploy" : "UI/legend_attack", true);
                Text(Rect(legend, $"Label_{i}", new Vector2(left+.11f,0), new Vector2(left+.49f,1)), font,
                    PrototypeLocale.Text(i == 0 ? "canDeploy" : "canAttack"), 17, TextAnchor.MiddleLeft).color = Selected;
            }
            removedLabel = Text(Rect(root,"Removed",new Vector2(.81f,.012f),new Vector2(.905f,.052f)),font,"移出 0 张",17);

            CreateHuman(root, font);
            CreateSettings(root, font);
            CreateResult(root, font);
            CreateMenus(root, font);
            RectTransform languages=Rect(root,"LanguageOptions",new Vector2(.69f,.76f),new Vector2(.80f,.92f));
            Image lb=Background(languages,Backdrop); lb.raycastTarget=true; languagePanel=languages.gameObject;
            languageOptions=new Button[3];
            for(int i=0;i<3;i++)languageOptions[i]=Button(Rect(languages,$"Language_{i}",new Vector2(.04f,1-(i+1)/3f),new Vector2(.96f,1-i/3f),4),font,new[]{"简体中文","English","日本語"}[i],20);
            languagePanel.SetActive(false);
            instantiateField = null;
        }

        /// <summary>创建 AI 玩家信息及三个公开场位。</summary>
        /// <param name="root">桌面布局根节点。</param>
        /// <param name="font">界面字体。</param>
        /// <param name="player">AI 座位。</param>
        /// <param name="min">面板左下锚点。</param>
        /// <param name="max">面板右上锚点。</param>
        private void CreateOpponent(RectTransform root, Font font, PlayerId player, Vector2 min, Vector2 max)
        {
            RectTransform panel = Rect(root, $"Player_{player}", min, max, 4);
            playerLabels[(int)player] = Text(Rect(panel, "Status", new Vector2(.23f,.73f), new Vector2(.72f,.97f)), font, PlayerLabel(player), 24, TextAnchor.MiddleLeft);
            CreatePlayerArea(panel, player, new Vector2(.04f,.73f), new Vector2(.21f,.97f));
            turnTags[(int)player] = Text(Rect(panel,"TurnTag",new Vector2(.73f,.78f),new Vector2(.97f,.93f)),font,"",17);
            Text(Rect(panel,"FieldHeading",new Vector2(.04f,.61f),new Vector2(.45f,.72f)),font,"场牌区",18,TextAnchor.MiddleLeft);
            fieldCounts[(int)player] = Text(Rect(panel,"FieldCount",new Vector2(.70f,.61f),new Vector2(.96f,.72f)),font,"0/3",18,TextAnchor.MiddleRight);
            CreateFields(panel, font, player, .19f, .81f, .19f, .60f);
            for (int i = 0; i < 7; i++)
            {
                Image mini = Background(Rect(panel,$"MiniBack_{i}",new Vector2(.22f+i*.033f,.045f),new Vector2(.27f+i*.033f,.16f)),Color.white);
                mini.sprite = cardBack; mini.type = Image.Type.Simple; mini.preserveAspect = true; mini.transform.localRotation = Quaternion.Euler(0,0,(3-i)*5);
                miniBacks[((int)player-1)*7+i]=mini;
            }
            handCounts[(int)player] = Text(Rect(panel,"HandCount",new Vector2(.53f,.04f),new Vector2(.89f,.16f)),font,"手牌 5 张",18,TextAnchor.MiddleLeft);
        }

        /// <summary>创建真人面板、三个场位、可横向滚动的手牌及行动按钮。</summary>
        /// <param name="root">桌面布局根节点。</param>
        /// <param name="font">界面字体。</param>
        private void CreateHuman(RectTransform root, Font font)
        {
            RectTransform panel = Rect(root, "Player_Human", new Vector2(.125f,.10f), new Vector2(.875f,.375f), 4);
            playerLabels[0] = Text(Rect(panel,"Status",new Vector2(.085f,.60f),new Vector2(.23f,.96f)),font,"你",25,TextAnchor.MiddleLeft);
            CreatePlayerArea(panel, PlayerId.Human, new Vector2(.018f,.62f), new Vector2(.078f,.95f));
            turnTags[0] = Text(Rect(panel,"TurnTag",new Vector2(.20f,.76f),new Vector2(.29f,.94f)),font,"",17);
            Text(Rect(panel,"FieldHeading",new Vector2(.35f,.89f),new Vector2(.52f,.99f)),font,"场牌区",18,TextAnchor.MiddleLeft);
            fieldCounts[0] = Text(Rect(panel,"FieldCount",new Vector2(.50f,.89f),new Vector2(.57f,.99f)),font,"0/3",18,TextAnchor.MiddleRight);
            CreateFields(panel,font,PlayerId.Human,.35f,.57f,.47f,.89f);
            RectTransform actions = Rect(panel, "ActionPanel", Vector2.zero, Vector2.one);
            hintLabel = Text(Rect(actions,"Hint",new Vector2(.86f,.14f),new Vector2(.98f,.35f),6),font,"每回合一次行动",16);
            handLabel = Text(Rect(panel,"HandHeading",new Vector2(.015f,.415f),new Vector2(.35f,.495f)),font,"我的手牌",18,TextAnchor.MiddleLeft);
            ownHandCount=Text(Rect(panel,"OwnHandCount",new Vector2(.65f,.415f),new Vector2(.84f,.495f)),font,"0 张",18,TextAnchor.MiddleRight);
            RectTransform scroll = Rect(panel,"HandScroll",new Vector2(.015f,.025f),new Vector2(.84f,.42f),3);
            Image scrollBackground = Background(scroll, new Color(0,0,0,0));
            scrollBackground.raycastTarget = true;
            scroll.gameObject.AddComponent<RectMask2D>();
            handScroll = scroll.gameObject.AddComponent<ScrollRect>();
            handScroll.horizontal = true;
            handScroll.vertical = false;
            handScroll.movementType = ScrollRect.MovementType.Clamped;
            handScroll.scrollSensitivity = 45;
            handScroll.viewport = scroll;
            handContent = Rect(scroll, "HandContent", new Vector2(0, 0), new Vector2(0, 1));
            handContent.pivot = new Vector2(0, 0.5f);
            handScroll.content = handContent;
            skipButton = Button(Rect(actions, "Skip", new Vector2(.86f,.52f),new Vector2(.98f,.73f),4),font,"跳过回合",25);
            skipButton.image.color = Selected;
            Label(skipButton).color = Ink;
            cancelButton = Button(Rect(actions,"Cancel",new Vector2(.86f,.36f),new Vector2(.98f,.51f),4),font,"取消选择",18);
            cancelButton.image.color = new Color(0,0,0,0);
            actionPanel = actions.gameObject.AddComponent<ActionPanel>();
            actionPanel.Configure(skipButton, cancelButton, hintLabel);
        }

        /// <summary>创建玩家头像并关联可复用的玩家区域组件。</summary>
        /// <param name="panel">玩家面板。</param><param name="player">座位编号。</param>
        /// <param name="min">头像左下锚点。</param><param name="max">头像右上锚点。</param>
        private void CreatePlayerArea(RectTransform panel, PlayerId player, Vector2 min, Vector2 max)
        {
            Image portrait = Background(Rect(panel, "Avatar", min, max, 8), Color.white);
            portrait.sprite = avatars[(int)player]; portrait.type = Image.Type.Simple; portrait.preserveAspect = true;
            var area = panel.gameObject.AddComponent<PlayerArea>();
            // 原型面板含发光留白，单独扩展底图，保持场位与手牌点击区域不变。
            RectTransform surface = Rect(panel, "PanelArtwork", new Vector2(-.06f,-.07f), new Vector2(1.06f,1.07f));
            surface.SetAsFirstSibling();
            playerPanels[(int)player] = Background(surface, Panel);
            area.Configure(playerPanels[(int)player], portrait, playerLabels[(int)player]);
            playerAreas[(int)player] = area;
        }

        /// <summary>在玩家面板内按比例创建三个独立场牌按钮。</summary>
        /// <param name="panel">玩家面板。</param>
        /// <param name="font">界面字体。</param>
        /// <param name="player">场位所属座位。</param>
        /// <param name="left">场牌区左锚点。</param>
        /// <param name="right">场牌区右锚点。</param>
        /// <param name="bottom">场牌区下锚点。</param>
        /// <param name="top">场牌区上锚点。</param>
        private void CreateFields(RectTransform panel, Font font, PlayerId player, float left, float right, float bottom, float top)
        {
            float width = (right - left) / PlayerState.FieldCapacity;
            for (int slot = 0; slot < PlayerState.FieldCapacity; slot++)
            {
                GameObject instance = instantiateField != null ? instantiateField(fieldPrefab, panel) : Instantiate(fieldPrefab, panel, false);
                instance.name = $"Field_{player}_{slot}";
                var rect = (RectTransform)instance.transform;
                rect.anchorMin = new Vector2(left + width * slot, bottom); rect.anchorMax = new Vector2(left + width * (slot + 1), top);
                rect.offsetMin = new Vector2(7, 7); rect.offsetMax = new Vector2(-7, -7);
                fieldButtons[(int)player * PlayerState.FieldCapacity + slot] = instance.GetComponent<CardView>().Button;
            }
        }

        /// <summary>创建桌面中央的牌堆图案与计数。</summary>
        /// <param name="parent">中央面板。</param>
        /// <param name="font">界面字体。</param>
        /// <param name="name">层级名称。</param>
        /// <param name="min">左下锚点。</param>
        /// <param name="max">右上锚点。</param>
        /// <param name="value">初始计数文本。</param>
        /// <returns>牌堆内的计数文本。</returns>
        private Text CreatePile(RectTransform parent, Font font, string name, Vector2 min, Vector2 max, string value)
        {
            RectTransform pile = Rect(parent, name, min, max, 5);
            Text count = Text(Rect(pile,"Label",new Vector2(0,0),new Vector2(1,.23f)),font,value,18); count.color = Selected;
            Image icon = Background(Rect(pile,"PileIcon",new Vector2(.22f,.26f),new Vector2(.78f,.99f)),Color.white);
            icon.sprite = name == "DrawPile" ? cardBack : fieldPrefab.GetComponent<CardView>().EmptySprite;
            icon.type = Image.Type.Simple; icon.preserveAspect = true;
            if (name == "DiscardPile") discardFaceLabel = Text(Rect(icon.transform, "DiscardFace", Vector2.zero, Vector2.one, 4), font, string.Empty, 23);
            return count;
        }

        /// <summary>创建不阻塞回合流程的设置入口及退出按钮。</summary>
        /// <param name="root">桌面布局根节点。</param>
        /// <param name="font">界面字体。</param>
        private void CreateSettings(RectTransform root, Font font)
        {
            RectTransform settings = Rect(root, "SettingsPanel", new Vector2(0.64f, 0.48f), new Vector2(0.90f, 0.87f));
            settingsPanel = settings.gameObject;
            Image background = Background(settings, Backdrop);
            background.raycastTarget = true;
            Text(Rect(settings, "Heading", new Vector2(0.04f, 0.80f), new Vector2(0.96f, 0.98f)), font, "设置", 30);
            difficultyButton = Button(Rect(settings, "Difficulty", new Vector2(0.06f, 0.60f), new Vector2(0.94f, 0.79f), 4), font, "AI：普通（下一局）", 25);
            speedButton = Button(Rect(settings, "Speed", new Vector2(0.06f, 0.40f), new Vector2(0.94f, 0.60f), 4), font, "速度：正常", 25);
            quitButton = Button(Rect(settings, "Quit", new Vector2(0.06f, 0.20f), new Vector2(0.94f, 0.40f), 4), font, "退出游戏", 25);
            closeSettingsButton = Button(Rect(settings, "CloseSettings", new Vector2(0.06f, 0.02f), new Vector2(0.94f, 0.20f), 4), font, "关闭", 25);
            settingsPanel.SetActive(false);
        }

        /// <summary>创建能够显示单独或共同胜利和真人结果的遮罩面板。</summary>
        /// <param name="root">桌面布局根节点。</param>
        /// <param name="font">界面字体。</param>
        private void CreateResult(RectTransform root, Font font)
        {
            RectTransform result = Rect(root, "ResultPanel", new Vector2(0.28f, 0.40f), new Vector2(0.72f, 0.77f));
            resultPanel = result.gameObject;
            Image background = Background(result, Backdrop);
            background.raycastTarget = true;
            resultLabel = Text(Rect(result, "ResultText", new Vector2(0.04f, 0.35f), new Vector2(0.96f, 0.95f)), font, "对局结束", 42);
            resultRestartButton = Button(Rect(result, "ResultRestart", new Vector2(0.25f, 0.09f), new Vector2(0.75f, 0.32f), 6), font, "再来一局", 30);
            resultView = result.gameObject.AddComponent<ResultPanel>();
            resultView.Configure(resultLabel, background);
            resultPanel.SetActive(false);
        }

        /// <summary>创建启动菜单、制作人员页、翻页玩法说明和全局反转遮罩。</summary>
        /// <param name="root">界面根节点。</param><param name="font">界面字体。</param>
        private void CreateMenus(RectTransform root, Font font)
        {
            RectTransform reversal = Rect(root,"ReversalOverlay",new Vector2(.096f,.058f),new Vector2(.904f,.90f));
            Background(reversal,new Color32(33,19,64,156)); reversalPanel = reversal.gameObject;
            reversalText = Text(Rect(reversal,"ReverseBurst",new Vector2(.14f,.20f),new Vector2(.86f,.82f)),font,"↻\n全局反转！",90);
            reversalText.color = new Color32(255,245,203,255); reversalPanel.SetActive(false);

            RectTransform menu = Rect(root,"MainMenu",Vector2.zero,Vector2.one);
            Image menuBackground = Background(menu,Backdrop); menuBackground.raycastTarget = true;
            Canvas mc = menu.gameObject.AddComponent<Canvas>(); mc.overrideSorting = true; mc.sortingOrder = 30; menu.gameObject.AddComponent<GraphicRaycaster>();
            mainMenu = menu.gameObject;
            RectTransform menuTable = Rect(menu,"MenuFelt",new Vector2(.17f,.12f),new Vector2(.83f,.89f));
            Image felt = Background(menuTable,Color.white); felt.sprite = tableSprite; felt.type = Image.Type.Simple;
            Text title = Text(Rect(menu,"MenuTitle",new Vector2(.22f,.68f),new Vector2(.78f,.86f)),font,"♠  三人反转牌  ♥",72); title.color=Paper;
            Text sub = Text(Rect(menu,"MenuSubtitle",new Vector2(.28f,.61f),new Vector2(.72f,.69f)),font,"REVERSE CARDS  ·  PvE",27); sub.color=Selected;
            newGameButton = Button(Rect(menu,"NewGame",new Vector2(.39f,.49f),new Vector2(.61f,.57f),5),font,"新游戏",34);
            newGameButton.image.color = Selected; Label(newGameButton).color=Ink;
            continueButton = Button(Rect(menu,"ContinueGame",new Vector2(.39f,.39f),new Vector2(.61f,.47f),5),font,"继续游戏",30);
            menuQuitButton = Button(Rect(menu,"MenuQuit",new Vector2(.39f,.29f),new Vector2(.61f,.37f),5),font,"退出游戏",30);
            creditsButton = Button(Rect(menu,"Credits",new Vector2(.39f,.19f),new Vector2(.61f,.27f),5),font,"制作人员",30);
            RectTransform credits=Rect(menu,"CreditsPanel",new Vector2(.30f,.26f),new Vector2(.70f,.72f));
            Image cb=Background(credits,Paper); cb.raycastTarget=true; creditsPanel=credits.gameObject;
            Text ct=Text(Rect(credits,"CreditsText",new Vector2(.08f,.28f),new Vector2(.92f,.93f)),font,"制作人员\n\nH.S.\nChatGPT",43); ct.color=Ink;
            creditsBackButton=Button(Rect(credits,"CreditsBack",new Vector2(.30f,.07f),new Vector2(.70f,.23f)),font,"返回",25); creditsPanel.SetActive(false);

            RectTransform help=Rect(root,"HelpPanel",new Vector2(.26f,.22f),new Vector2(.74f,.80f));
            Image hb=Background(help,Paper); hb.raycastTarget=true; helpPanel=help.gameObject;
            Canvas hc=help.gameObject.AddComponent<Canvas>(); hc.overrideSorting=true; hc.sortingOrder=25; help.gameObject.AddComponent<GraphicRaycaster>();
            Text heading=Text(Rect(help,"HelpHeading",new Vector2(.08f,.83f),new Vector2(.78f,.94f)),font,"♠　玩法说明",32,TextAnchor.MiddleLeft); heading.color=Ink;
            helpClose=Button(Rect(help,"HelpClose",new Vector2(.83f,.83f),new Vector2(.93f,.94f)),font,"×",30);
            helpText=Text(Rect(help,"HelpText",new Vector2(.07f,.19f),new Vector2(.93f,.82f),10),font,"",30); helpText.color=Ink;
            helpPrevious=Button(Rect(help,"HelpPrevious",new Vector2(.08f,.075f),new Vector2(.32f,.17f)),font,"上一页",24);
            helpNext=Button(Rect(help,"HelpNext",new Vector2(.68f,.075f),new Vector2(.92f,.17f)),font,"下一页",24);
            helpPanel.SetActive(false); mainMenu.SetActive(false);
        }

        /// <summary>显示或关闭主菜单，只有尚未结束的对局才允许继续。</summary>
        /// <param name="visible">主菜单是否显示。</param><param name="canContinue">是否存在可继续的对局。</param>
        public void SetMenuVisible(bool visible, bool canContinue)
        {
            creditsPanel.SetActive(false); mainMenu.SetActive(visible); continueButton.interactable=canContinue;
            if (visible) { helpPanel.SetActive(false); languagePanel.SetActive(false); }
        }

        /// <summary>打开或关闭玩法说明，打开时从第一页开始。</summary>
        /// <param name="visible">是否显示玩法说明。</param>
        public void SetHelpVisible(bool visible)
        {
            helpPanel.SetActive(visible);
            if (visible) { helpPage=0; UpdateHelp(0); }
        }

        /// <summary>按指定方向翻阅规则说明页。</summary>
        /// <param name="direction">翻页方向。</param>
        private void UpdateHelp(int direction)
        {
            EnsureHelpIllustration();
            helpPage=Mathf.Clamp(helpPage+direction,0,8); int page=helpPage+1;
            helpText.text=$"{page} / 9　{PrototypeLocale.Text($"t{page}Title")}\n{PrototypeLocale.Text($"t{page}Intro")}";
            helpNote.text=PrototypeLocale.Text($"t{page}Note");
            PrototypeTutorialIllustration.Render(helpIllustration,presentationFont,page);
            helpPrevious.interactable=helpPage>0; helpNext.interactable=true;
            Label(helpNext).text=PrototypeLocale.Text(helpPage==8?"backToGame":"next");
        }

        /// <summary>将旧的纯文字帮助区域拆为标题说明、图示和底部规则备注。</summary>
        private void EnsureHelpIllustration()
        {
            if(helpIllustration!=null&&helpNote!=null)return;
            RectTransform help=(RectTransform)helpPanel.transform;
            helpText.rectTransform.anchorMin=new Vector2(.07f,.66f);helpText.rectTransform.anchorMax=new Vector2(.93f,.83f);
            helpText.rectTransform.offsetMin=helpText.rectTransform.offsetMax=Vector2.zero;helpText.resizeTextMaxSize=24;
            helpIllustration=Rect(help,"TutorialIllustration",new Vector2(.07f,.29f),new Vector2(.93f,.65f));
            helpNote=Text(Rect(help,"HelpNote",new Vector2(.08f,.16f),new Vector2(.92f,.28f)),presentationFont,"",18);helpNote.color=Ink;
        }

        /// <summary>绑定控制器输入，并统一使用随工程分发的中文字体。</summary>
        /// <param name="gameController">负责回合及合法行动的控制器。</param>
        public void Bind(GreyboxGameController gameController)
        {
            controller = gameController;
            ReconnectFieldViews();
            ApplyPrototypeArtwork();
            runtimeFont = presentationFont != null ? presentationFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            foreach (Text text in GetComponentsInChildren<Text>(true)) text.font = runtimeFont;
            for (int player = 0; player < GameState.PlayerCount; player++)
            for (int slot = 0; slot < PlayerState.FieldCapacity; slot++)
            {
                PlayerId capturedPlayer = (PlayerId)player;
                int capturedSlot = slot;
                fieldButtons[player * PlayerState.FieldCapacity + slot].onClick.AddListener(() => controller.SelectField(capturedPlayer, capturedSlot));
            }
            skipButton.onClick.AddListener(controller.Skip);
            cancelButton.onClick.AddListener(controller.Cancel);
            restartButton.onClick.AddListener(controller.Restart);
            resultRestartButton.onClick.AddListener(controller.Restart);
            settingsButton.onClick.AddListener(() => SetSettingsVisible(!settingsPanel.activeSelf));
            closeSettingsButton.onClick.AddListener(() => SetSettingsVisible(false));
            difficultyButton.onClick.AddListener(controller.ToggleDifficulty);
            speedButton.onClick.AddListener(controller.ToggleSpeed);
            quitButton.onClick.AddListener(controller.Quit);
            menuButton.onClick.AddListener(controller.OpenMenu);
            newGameButton.onClick.AddListener(controller.Restart);
            continueButton.onClick.AddListener(controller.ContinueMatch);
            menuQuitButton.onClick.AddListener(controller.Quit);
            creditsButton.onClick.AddListener(() => creditsPanel.SetActive(true));
            creditsBackButton.onClick.AddListener(() => creditsPanel.SetActive(false));
            helpButton.onClick.AddListener(controller.OpenHelp);
            helpClose.onClick.AddListener(controller.CloseHelp);
            helpPrevious.onClick.AddListener(() => UpdateHelp(-1)); helpNext.onClick.AddListener(() => {if(helpPage==8)controller.CloseHelp();else UpdateHelp(1);});
            languageButton.onClick.AddListener(()=>languagePanel.SetActive(!languagePanel.activeSelf));
            for(int i=0;i<3;i++){int index=i;languageOptions[i].onClick.AddListener(()=>{PrototypeLocale.Select(index);languagePanel.SetActive(false);ApplyLanguage();controller.RefreshLanguage();});}
            ApplyLanguage();
        }

        /// <summary>同步标题、菜单及其他不依赖规则快照的翻译文字。</summary>
        private void ApplyLanguage()
        {
            Transform root=transform.Find("Table");
            root.Find("Title").GetComponent<Text>().text=PrototypeLocale.Text("title");
            Label(helpButton).text=PrototypeLocale.Text("help"); Label(restartButton).text=PrototypeLocale.Text("restart");
            Label(menuButton).text=PrototypeLocale.Choose("菜单","Menu","メニュー"); Label(settingsButton).text=PrototypeLocale.Choose("设置","Settings","設定");
            settingsPanel.transform.Find("Heading").GetComponent<Text>().text = Label(settingsButton).text;
            Label(quitButton).text = PrototypeLocale.Choose("退出游戏", "Quit game", "ゲーム終了");
            Label(closeSettingsButton).text = PrototypeLocale.Choose("关闭", "Close", "閉じる");
            Label(newGameButton).text=PrototypeLocale.Choose("新游戏","New game","新規ゲーム"); Label(continueButton).text=PrototypeLocale.Choose("继续游戏","Continue","続ける");
            Label(menuQuitButton).text=PrototypeLocale.Choose("退出游戏","Quit","終了"); Label(creditsButton).text=PrototypeLocale.Choose("制作人员","Credits","制作スタッフ");
            Label(creditsBackButton).text=PrototypeLocale.Choose("返回","Back","戻る"); Label(helpPrevious).text=PrototypeLocale.Text("previous"); Label(helpNext).text=PrototypeLocale.Text("next");
            Label(resultRestartButton).text=PrototypeLocale.Text("playAgain"); Label(cancelButton).text=PrototypeLocale.Text("cancel");
            root.Find("Legend/Label_0").GetComponent<Text>().text=PrototypeLocale.Text("canDeploy");
            root.Find("Legend/Label_1").GetComponent<Text>().text=PrototypeLocale.Text("canAttack");
            root.Find("MainMenu/MenuTitle").GetComponent<Text>().text="♠  "+PrototypeLocale.Text("title")+"  ♥";
            root.Find("MainMenu/CreditsPanel/CreditsText").GetComponent<Text>().text=PrototypeLocale.Choose("制作人员","Credits","制作スタッフ")+"\n\nH.S.\nChatGPT";
            root.Find("HelpPanel/HelpHeading").GetComponent<Text>().text=PrototypeLocale.Text("tutorialHeading");
            for(int i=0;i<3;i++)root.Find($"Player_{(PlayerId)i}/FieldHeading").GetComponent<Text>().text=PrototypeLocale.Text("field");
            if(helpPanel.activeSelf)UpdateHelp(0);
        }

        /// <summary>设置浮层的显示状态。</summary>
        /// <param name="visible">是否显示设置面板。</param>
        public void SetSettingsVisible(bool visible) => settingsPanel.SetActive(visible);

        /// <summary>将新对局的手牌滚动位置恢复至最左侧。</summary>
        public void ResetHandScroll()
        {
            handScroll.StopMovement();
            handContent.anchoredPosition = Vector2.zero;
            handScroll.horizontalNormalizedPosition = 0;
        }

        /// <summary>更新设置项的当前值及生效时机。</summary>
        /// <param name="difficulty">下一局使用的 AI 难度。</param>
        /// <param name="fast">是否加速自动回合。</param>
        public void UpdateSettings(AiDifficulty difficulty, bool fast)
        {
            Label(difficultyButton).text = difficulty == AiDifficulty.Normal ? PrototypeLocale.Choose("AI：普通（下一局）","AI: Normal (next game)","AI：標準（次の対局）") : PrototypeLocale.Choose("AI：简单（下一局）","AI: Easy (next game)","AI：簡単（次の対局）");
            Label(speedButton).text = fast ? PrototypeLocale.Choose("速度：快速","Speed: Fast","速度：高速") : PrototypeLocale.Choose("速度：正常","Speed: Normal","速度：通常");
        }

        /// <summary>从真人受限观察更新所有可见牌区、合法目标、回合提示和结果。</summary>
        /// <param name="observation">真人合法可见的信息。</param>
        /// <param name="canAct">真人输入是否已解锁。</param>
        /// <param name="handSelection">当前选中的手牌编号。</param>
        /// <param name="fieldSelection">当前选中的己方场牌编号。</param>
        /// <param name="notice">最近一次全局反转提示。</param>
        /// <param name="log">最近的公开行动日志。</param>
        public void Render(PlayerObservation observation, bool canAct, CardId? handSelection, CardId? fieldSelection, string notice, string log)
        {
            // 高亮与可点击状态直接由合法行动决定，不在界面中重复实现攻击或死局规则。
            DeployAction[] deployments = observation.LegalActions.OfType<DeployAction>().Where(action => handSelection.HasValue && action.CardId.Equals(handSelection.Value)).ToArray();
            AttackAction[] attacks = observation.LegalActions.OfType<AttackAction>().Where(action => fieldSelection.HasValue && action.AttackerCardId.Equals(fieldSelection.Value)).ToArray();
            RenderHand(observation.OwnHand, canAct, handSelection);
            handScroll.enabled = canAct;
            foreach (PublicPlayerState player in observation.Players)
            {
                int count = player.Field.Count(card => card != null);
                string status = PrototypeLocale.Text("remaining",player.HandCount+count);
                bool current = observation.CurrentPlayerId == player.Id;
                playerAreas[(int)player.Id].Render($"{PlayerLabel(player.Id)}\n{status}",current || player.Status == PlayerStatus.Winner,player.Status==PlayerStatus.Eliminated);
                turnTags[(int)player.Id].text = player.Status==PlayerStatus.Eliminated?PrototypeLocale.Text("eliminated"):player.Status==PlayerStatus.Winner?PrototypeLocale.Text("won"):current?PrototypeLocale.Text(player.Id==PlayerId.Human?"yourTurn":"thinking") : "";
                turnTags[(int)player.Id].color=Selected;
                fieldCounts[(int)player.Id].text=$"{count}/3";
                if(player.Id!=PlayerId.Human){handCounts[(int)player.Id].text=PrototypeLocale.Text("handCount",player.HandCount); for(int i=0;i<7;i++) miniBacks[((int)player.Id-1)*7+i].gameObject.SetActive(i<player.HandCount);}
                for (int slot = 0; slot < PlayerState.FieldCapacity; slot++)
                {
                    Card card = player.Field[slot];
                    bool own = player.Id == PlayerId.Human;
                    bool target = canAct && (own && card == null ? deployments.Any(action => action.FieldSlot == slot) :
                        !own && card != null && attacks.Any(action => action.TargetPlayerId == player.Id && action.TargetCardId.Equals(card.Id)));
                    bool selected = own && card != null && fieldSelection.HasValue && card.Id.Equals(fieldSelection.Value);
                    Button button = fieldButtons[(int)player.Id * PlayerState.FieldCapacity + slot];
                    SetCard(button, card, target, selected, canAct && (target || own && card != null));
                }
            }

            // 对局级控件统一根据真人输入权和活跃座位状态更新。
            int activeCount = observation.Players.Count(player => player.Status == PlayerStatus.Active);
            bool ended = observation.Phase == GamePhase.Ended;
            bool eliminated = observation.Players[(int)PlayerId.Human].Status == PlayerStatus.Eliminated;
            drawLabel.text = $"{PrototypeLocale.Text("drawPile")} {observation.DrawPileCount}";
            discardLabel.text = $"{PrototypeLocale.Text("discardPile")} {observation.DiscardCount}";
            orderIndicator.Render(observation.Order);
            roundLabel.text=PrototypeLocale.Text("round",Math.Max(1,observation.TurnNumber));
            turnLabel.text=ended?PrototypeLocale.Text("ended"):observation.CurrentPlayerId==PlayerId.Human?PrototypeLocale.Text("yourTurnPrompt"):PrototypeLocale.Text("otherTurn",PlayerLabel(observation.CurrentPlayerId.Value));
            noticeLabel.text = notice;
            int limit=Math.Max(0,activeCount-1);
            skipsLabel.text=PrototypeLocale.Text("consecutiveSkips"); skipValue.text=$"{observation.ConsecutiveSkips}/{limit}";
            for(int i=0;i<2;i++){skipDots[i].gameObject.SetActive(i<limit);PrototypeArtCatalog.Apply(skipDots[i],i<observation.ConsecutiveSkips?"UI/skip_dot_filled":"UI/skip_dot",true);}
            removedLabel.text=PrototypeLocale.Text("removed",observation.RemovedCount);
            bool canSkip = canAct && observation.LegalActions.Any(action => action is SkipAction);
            string hint = PrototypeLocale.Text(ended?"restartHint":eliminated?"spectatingHint":!canAct?"settling":handSelection.HasValue?(deployments.Length!=0?"deployHint":"noDeploy"):fieldSelection.HasValue?(attacks.Length!=0?"attackHint":"noAttack"):"chooseAction");
            centerHint.text=hint;
            actionPanel.Render(canSkip,canAct&&(handSelection.HasValue||fieldSelection.HasValue),canAct&&!canSkip?PrototypeLocale.Choose("禁止跳过","Pass disabled","パス不可"):PrototypeLocale.Text("skip"),PrototypeLocale.Text(canAct?(canSkip?"once":"skipLimit"):eliminated?"spectating":"waiting"));
            logLabel.text = "•  " + log.Split('\n')[0];
            resultPanel.SetActive(ended);
            if (ended)
            {
                PublicPlayerState[] winners = observation.Players.Where(player => player.Status == PlayerStatus.Winner).ToArray();
                bool won = winners.Any(player => player.Id == PlayerId.Human);
                resultView.Show($"{PrototypeLocale.Text(won?(winners.Length>1?"jointVictory":"victory"):"ended")}\n{PrototypeLocale.Text("winners",string.Join(PrototypeLocale.Text("nameSeparator"),winners.Select(player=>PlayerLabel(player.Id))),observation.TurnNumber)}",won);
                settingsPanel.SetActive(false);
            }
        }

        /// <summary>使用可复用按钮呈现固定正序排列的真人手牌。</summary>
        /// <param name="cards">真人当前手牌。</param>
        /// <param name="canAct">是否允许真人选择。</param>
        /// <param name="selection">已选中的实体牌编号。</param>
        private void RenderHand(IReadOnlyList<Card> cards, bool canAct, CardId? selection)
        {
            Card[] ordered = cards.OrderBy(card => card.Rank).ThenBy(card => card.Suit).ThenBy(card => card.Id.Value).ToArray();
            handLabel.text = PrototypeLocale.Text("myHand"); ownHandCount.text=PrototypeLocale.Text("cardCount",ordered.Length);
            const float width = 82;
            const float gap = 8;
            handContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(handScroll.viewport.rect.width, gap + ordered.Length * (width + gap)));
            float start = Mathf.Max(gap,(handContent.rect.width-ordered.Length*(width+gap)+gap)/2f);
            for (int i = 0; i < ordered.Length; i++)
            {
                if (i == handButtons.Count)
                {
                    var instance = Instantiate(cardPrefab, handContent, false);
                    var rect = (RectTransform)instance.transform;
                    rect.anchorMin = new Vector2(0, 0); rect.anchorMax = new Vector2(0, 1);
                    rect.offsetMin = new Vector2(gap + i * (width + gap), 5);
                    rect.offsetMax = new Vector2(gap + i * (width + gap) + width, -5);
                    handButtons.Add(instance.GetComponent<CardView>().Button);
                }
                Card card = ordered[i];
                Button button = handButtons[i];
                var cardRect=(RectTransform)button.transform;
                cardRect.offsetMin=new Vector2(start+i*(width+gap),5);
                cardRect.offsetMax=new Vector2(start+i*(width+gap)+width,-5);
                button.name = $"Hand_{card.Id.Value}";
                button.gameObject.SetActive(true);
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => controller.SelectHand(card.Id));
                SetCard(button, card, false, selection.HasValue && selection.Value.Equals(card.Id), canAct);
            }
            for (int i = ordered.Length; i < handButtons.Count; i++) handButtons[i].gameObject.SetActive(false);
        }

        /// <summary>更新卡牌或场位的文字、选择、高亮及按钮状态。</summary>
        /// <param name="button">要更新的按钮。</param>
        /// <param name="card">显示的牌，空值表示空场位。</param>
        /// <param name="target">是否为当前合法目标。</param>
        /// <param name="selected">是否已被真人选中。</param>
        /// <param name="interactable">是否可接收点击。</param>
        private void SetCard(Button button, Card card, bool target, bool selected, bool interactable)
        {
            button.GetComponent<CardView>().Render(card, target, selected, interactable);
        }

        /// <summary>读取并缓存按钮内独立的文字组件。</summary>
        /// <param name="button">目标按钮。</param>
        /// <returns>该按钮的文字组件。</returns>
        private Text Label(Button button)
        {
            if (!buttonLabels.TryGetValue(button, out Text text))
            {
                text = button.GetComponentInChildren<Text>(true);
                buttonLabels.Add(button, text);
            }
            return text;
        }

        /// <summary>将座位编号转换为玩家可见名称。</summary>
        /// <param name="player">玩家座位编号。</param>
        /// <returns>座位名称。</returns>
        public static string PlayerLabel(PlayerId player) => PrototypeLocale.Text(player==PlayerId.Human?"human":player==PlayerId.Left?"left":"right")+(player==PlayerId.Human?"":" · AI");

        /// <summary>将牌序转换成文字和大小关系。</summary>
        /// <param name="order">当前游戏牌序。</param>
        /// <returns>用于界面展示的牌序字符串。</returns>
        public static string OrderLabel(OrderDirection order) => PrototypeLocale.Text(order==OrderDirection.Ascending?"ascending":"descending")+(order==OrderDirection.Ascending?"  2 < 3 < … < A":"  2 > 3 > … > A");

        /// <summary>将实体牌转换为包含花色和点数的牌面文字。</summary>
        /// <param name="card">公开或真人自己的牌。</param>
        /// <returns>不区分大小 Joker 的牌面字符串。</returns>
        public static string CardLabel(Card card)
        {
            if (card.IsJoker) return "Joker";
            string suit = card.Suit == Suit.Spades ? "♠" : card.Suit == Suit.Clubs ? "♣" : card.Suit == Suit.Hearts ? "♥" : "♦";
            string rank = card.Rank == Rank.Jack ? "J" : card.Rank == Rank.Queen ? "Q" : card.Rank == Rank.King ? "K" :
                card.Rank == Rank.Ace ? "A" : ((int)card.Rank).ToString();
            return suit + rank;
        }
    }
}
