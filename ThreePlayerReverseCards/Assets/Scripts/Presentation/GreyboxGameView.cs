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

        private readonly List<Button> handButtons = new List<Button>();
        private readonly Dictionary<Button, Text> buttonLabels = new Dictionary<Button, Text>();
        private GreyboxGameController controller;
        private Font runtimeFont;
        private Func<GameObject, Transform, GameObject> instantiateField;
        public PresentationAnimator Animator => animator;
        public RectTransform DrawAnchor => (RectTransform)drawLabel.transform.parent;
        public RectTransform DiscardAnchor => (RectTransform)discardLabel.transform.parent;
        public RectTransform NoticeAnchor => noticeLabel.rectTransform;

        /// <summary>连接动作表现组件与按类型排列的音效资源。</summary>
        /// <param name="clips">事件音效剪辑。</param>
        public void ConfigureAnimator(AudioClip[] clips)
        {
            animator = gameObject.AddComponent<PresentationAnimator>();
            animator.Configure(this, cardPrefab, clips);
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
            if (player != PlayerId.Human) return playerLabels[(int)player].rectTransform;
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
            discardFaceLabel.text = card == null ? string.Empty : CardLabel(card);
            discardFaceLabel.color = card != null && card.Color == CardColor.Red ? Red : Ink;
        }

        /// <summary>同步反转事件的牌序标记及中央文字。</summary>
        /// <param name="order">反转后的正式牌序。</param>
        public void ShowOrderNotice(OrderDirection order)
        { orderIndicator.Render(order); ShowNotice($"全局反转！{OrderLabel(order)}"); }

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
            Image table = Background(root, Color.white);
            table.sprite = tableSprite;
            table.type = Image.Type.Simple;
            playerPanels = new Image[GameState.PlayerCount];
            playerLabels = new Text[GameState.PlayerCount];
            playerAreas = new PlayerArea[GameState.PlayerCount];
            fieldButtons = new Button[GameState.PlayerCount * PlayerState.FieldCapacity];

            Text(Rect(root, "Title", new Vector2(0.02f, 0.91f), new Vector2(0.5f, 0.995f)), font,
                "三人反转牌  /  REVERSE CARDS", 42, TextAnchor.MiddleLeft);
            restartButton = Button(Rect(root, "Restart", new Vector2(0.73f, 0.925f), new Vector2(0.85f, 0.99f), 4), font, "重新开局", 25);
            settingsButton = Button(Rect(root, "Settings", new Vector2(0.86f, 0.925f), new Vector2(0.98f, 0.99f), 4), font, "设置", 25);

            CreateOpponent(root, font, PlayerId.Left, new Vector2(0.02f, 0.52f), new Vector2(0.32f, 0.91f));
            CreateOpponent(root, font, PlayerId.Right, new Vector2(0.68f, 0.52f), new Vector2(0.98f, 0.91f));
            RectTransform center = Rect(root, "Center", new Vector2(0.33f, 0.49f), new Vector2(0.67f, 0.91f), 4);
            Background(center, Panel);
            RectTransform order = Rect(center, "OrderIndicator", new Vector2(0.02f, 0.77f), new Vector2(0.98f, 0.98f), 6);
            Image orderBackground = Background(order, Selected);
            orderLabel = Text(Rect(order, "Order", Vector2.zero, Vector2.one, 6), font, "正序  2 < ... < A", 35);
            orderIndicator = order.gameObject.AddComponent<OrderIndicator>();
            orderIndicator.Configure(orderLabel, orderBackground);
            orderIndicator.Render(OrderDirection.Ascending);
            drawLabel = CreatePile(center, font, "DrawPile", new Vector2(0.08f, 0.39f), new Vector2(0.45f, 0.75f), "摸牌堆\n39");
            discardLabel = CreatePile(center, font, "DiscardPile", new Vector2(0.55f, 0.39f), new Vector2(0.92f, 0.75f), "弃牌堆\n0");
            turnLabel = Text(Rect(center, "CurrentTurn", new Vector2(0.02f, 0.26f), new Vector2(0.98f, 0.39f)), font, "等待开始", 32);
            noticeLabel = Text(Rect(center, "Notice", new Vector2(0.02f, 0.12f), new Vector2(0.98f, 0.26f)), font, "", 32);
            noticeLabel.color = Selected;
            skipsLabel = Text(Rect(center, "Skips", new Vector2(0.02f, 0.01f), new Vector2(0.98f, 0.12f)), font, "连续跳过 0/2", 23);

            RectTransform log = Rect(root, "Log", new Vector2(0.02f, 0.34f), new Vector2(0.98f, 0.49f), 4);
            Background(log, Panel);
            Text(Rect(log, "Heading", new Vector2(0.015f, 0), new Vector2(0.13f, 1)), font, "行动日志", 24);
            logLabel = Text(Rect(log, "Entries", new Vector2(0.14f, 0.03f), new Vector2(0.99f, 0.97f)), font,
                "新对局", 20, TextAnchor.UpperLeft);

            CreateHuman(root, font);
            CreateSettings(root, font);
            CreateResult(root, font);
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
            playerPanels[(int)player] = Background(panel, Panel);
            playerLabels[(int)player] = Text(Rect(panel, "Status", new Vector2(0.28f, 0.73f), new Vector2(0.96f, 0.98f)),
                font, PlayerLabel(player), 30, TextAnchor.MiddleLeft);
            CreatePlayerArea(panel, player, new Vector2(0.04f, 0.68f), new Vector2(0.27f, 0.99f));
            Image hiddenHand = Background(Rect(panel, "HiddenHand", new Vector2(0.76f, 0.57f), new Vector2(0.92f, 0.73f)), Color.white);
            hiddenHand.sprite = cardBack; hiddenHand.type = Image.Type.Simple; hiddenHand.preserveAspect = true;
            Text(Rect(panel, "FieldHeading", new Vector2(0.02f, 0.55f), new Vector2(0.98f, 0.72f)), font, "场牌（公开）", 24);
            CreateFields(panel, font, player, 0.08f, 0.92f, 0.10f, 0.55f);
        }

        /// <summary>创建真人面板、三个场位、可横向滚动的手牌及行动按钮。</summary>
        /// <param name="root">桌面布局根节点。</param>
        /// <param name="font">界面字体。</param>
        private void CreateHuman(RectTransform root, Font font)
        {
            RectTransform panel = Rect(root, "Player_Human", new Vector2(0.02f, 0.015f), new Vector2(0.98f, 0.34f), 4);
            playerPanels[0] = Background(panel, Panel);
            playerLabels[0] = Text(Rect(panel, "Status", new Vector2(0.09f, 0.68f), new Vector2(0.28f, 0.99f)), font, "你", 30, TextAnchor.MiddleLeft);
            CreatePlayerArea(panel, PlayerId.Human, new Vector2(0.015f, 0.62f), new Vector2(0.085f, 0.99f));
            CreateFields(panel, font, PlayerId.Human, 0.30f, 0.49f, 0.58f, 0.99f);
            RectTransform actions = Rect(panel, "ActionPanel", Vector2.zero, Vector2.one);
            hintLabel = Text(Rect(actions, "Hint", new Vector2(0.52f, 0.58f), new Vector2(0.99f, 0.99f), 6), font,
                "选择手牌或场牌", 27);
            handLabel = Text(Rect(panel, "HandHeading", new Vector2(0.015f, 0.44f), new Vector2(0.77f, 0.58f)), font,
                "我的手牌", 24, TextAnchor.MiddleLeft);
            RectTransform scroll = Rect(panel, "HandScroll", new Vector2(0.015f, 0.04f), new Vector2(0.77f, 0.44f), 3);
            Image scrollBackground = Background(scroll, Backdrop);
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
            skipButton = Button(Rect(actions, "Skip", new Vector2(0.79f, 0.24f), new Vector2(0.99f, 0.46f), 4), font, "跳过回合", 28);
            skipButton.image.color = Selected;
            Label(skipButton).color = Ink;
            cancelButton = Button(Rect(actions, "Cancel", new Vector2(0.79f, 0.04f), new Vector2(0.99f, 0.24f), 4), font, "取消选择", 24);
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
            Background(pile, Slot);
            Text count = Text(Rect(pile, "Label", new Vector2(0.43f, 0), Vector2.one, 5), font, value, 29);
            Image icon = Background(Rect(pile, "PileIcon", new Vector2(0.07f, 0.12f), new Vector2(0.43f, 0.88f)), Color.white);
            icon.sprite = name == "DrawPile" ? cardBack : roundedSprite;
            icon.type = Image.Type.Simple; icon.preserveAspect = true;
            if (name == "DiscardPile") discardFaceLabel = Text(Rect(icon.transform, "DiscardFace", Vector2.zero, Vector2.one, 4), font, string.Empty, 23);
            return count;
        }

        /// <summary>创建不阻塞回合流程的设置入口及退出按钮。</summary>
        /// <param name="root">桌面布局根节点。</param>
        /// <param name="font">界面字体。</param>
        private void CreateSettings(RectTransform root, Font font)
        {
            RectTransform settings = Rect(root, "SettingsPanel", new Vector2(0.69f, 0.56f), new Vector2(0.98f, 0.92f));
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

        /// <summary>绑定控制器输入，并统一使用随工程分发的中文字体。</summary>
        /// <param name="gameController">负责回合及合法行动的控制器。</param>
        public void Bind(GreyboxGameController gameController)
        {
            controller = gameController;
            ReconnectFieldViews();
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
            Label(difficultyButton).text = difficulty == AiDifficulty.Normal ? "AI：普通（下一局）" : "AI：简单（下一局）";
            Label(speedButton).text = fast ? "速度：快速" : "速度：正常";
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
                string status = player.Status == PlayerStatus.Eliminated ? "判负 · 已退出" : player.Status == PlayerStatus.Winner ? "胜者" :
                    $"手牌 {player.HandCount} · 场牌 {player.Field.Count(card => card != null)}/3";
                bool current = observation.CurrentPlayerId == player.Id;
                playerAreas[(int)player.Id].Render($"{PlayerLabel(player.Id)}{(current ? " · 当前回合" : "")}\n{status}", current, player.Status == PlayerStatus.Eliminated);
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
            drawLabel.text = $"摸牌堆\n{observation.DrawPileCount}";
            discardLabel.text = $"弃牌堆\n{observation.DiscardCount}";
            orderIndicator.Render(observation.Order);
            turnLabel.text = ended ? "对局结束" : observation.Phase == GamePhase.AwaitingTurnStart
                ? $"下一回合 · {PlayerLabel(observation.CurrentPlayerId.Value)}"
                : $"第 {observation.TurnNumber} 回合 · {PlayerLabel(observation.CurrentPlayerId.Value)}";
            noticeLabel.text = notice;
            skipsLabel.text = $"连续跳过 {observation.ConsecutiveSkips}/{Math.Max(0, activeCount - 1)} · 移出 {observation.RemovedCount}";
            bool canSkip = canAct && observation.LegalActions.Any(action => action is SkipAction);
            string hint = ended ? "可重新开局" : eliminated ? "你已判负，剩余玩家继续对局" : !canAct ? "等待其他玩家行动" :
                handSelection.HasValue ? (deployments.Length != 0 ? "点击绿色场位上阵" : "此手牌暂无合法上阵场位") :
                fieldSelection.HasValue ? (attacks.Length != 0 ? "点击绿色目标攻击" : "此场牌暂无合法攻击目标") : "选择手牌上阵，或选择场牌攻击";
            actionPanel.Render(canSkip, canAct && (handSelection.HasValue || fieldSelection.HasValue), canAct && !canSkip ? "禁止跳过" : "跳过回合", hint);
            logLabel.text = log;
            resultPanel.SetActive(ended);
            if (ended)
            {
                PublicPlayerState[] winners = observation.Players.Where(player => player.Status == PlayerStatus.Winner).ToArray();
                bool won = winners.Any(player => player.Id == PlayerId.Human);
                resultView.Show($"{(won ? "你获胜！" : "你未获胜")}\n{(winners.Length > 1 ? "共同胜利" : "单独胜利")}：{string.Join("、", winners.Select(player => PlayerLabel(player.Id)))}", won);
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
            handLabel.text = $"我的手牌：{ordered.Length} 张 · 正序排列（可横向滚动）";
            const float width = 94;
            const float gap = 8;
            handContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(handScroll.viewport.rect.width, gap + ordered.Length * (width + gap)));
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
        public static string PlayerLabel(PlayerId player) => player == PlayerId.Human ? "你" : player == PlayerId.Left ? "左侧 AI" : "右侧 AI";

        /// <summary>将牌序转换成文字和大小关系。</summary>
        /// <param name="order">当前游戏牌序。</param>
        /// <returns>用于界面展示的牌序字符串。</returns>
        public static string OrderLabel(OrderDirection order) => order == OrderDirection.Ascending ? "正序  2 < ... < A" : "反序  2 > ... > A";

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
