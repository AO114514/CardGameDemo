using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ReverseCards.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ReverseCards.Presentation
{
    public enum SoundCue { Click, Draw, Deploy, Attack, Discard, Reverse, Victory, Defeat }

    public sealed class PresentationAnimator : MonoBehaviour
    {
        [SerializeField] private GreyboxGameView view;
        [SerializeField] private GameObject cardPrefab;
        [SerializeField] private AudioClip[] sounds;
        [SerializeField] private AudioSource source;
        private RectTransform overlay;
        private readonly List<CardView> ghosts = new List<CardView>();
        private readonly List<CanvasGroup> hidden = new List<CanvasGroup>();
        public bool IsPlaying { get; private set; }
        public int VisibleGhostCount => ghosts.Count(card => card.gameObject.activeSelf);

        /// <summary>配置表现层的事件动画、通用卡牌和非循环音效。</summary>
        /// <param name="gameView">桌面控件访问入口。</param>
        /// <param name="prefab">通用卡牌预制件。</param>
        /// <param name="clips">按音效枚举顺序排列的剪辑。</param>
        public void Configure(GreyboxGameView gameView, GameObject prefab, AudioClip[] clips)
        {
            view = gameView; cardPrefab = prefab; sounds = clips;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false; source.spatialBlend = 0; source.volume = 0.65f;
        }

        /// <summary>按规则返回的事件顺序播放，不修改规则快照。</summary>
        /// <param name="events">已完成结算的有序事件。</param>
        /// <param name="skip">是否立即跳过尚未完成的表现。</param>
        /// <returns>逐帧播放的协程。</returns>
        public IEnumerator Play(IReadOnlyList<GameEvent> events, Func<bool> skip)
        {
            IsPlaying = true;
            view.LockInput();
            foreach (GameEvent gameEvent in events)
            {
                if (skip()) break;
                switch (gameEvent)
                {
                    case CardDrawn drawn:
                        PlaySound(SoundCue.Draw);
                        yield return Fly(0, drawn.PlayerId == PlayerId.Human ? drawn.Card : null, drawn.PlayerId != PlayerId.Human,
                            view.DrawAnchor, view.HandAnchor(drawn.PlayerId), 0.28f, skip);
                        HideGhosts();
                        break;
                    case CardDeployed deployed:
                        PlaySound(SoundCue.Deploy);
                        RectTransform hand = view.HandAnchor(deployed.PlayerId, deployed.Card.Id);
                        if (deployed.PlayerId == PlayerId.Human && hand != view.HandAnchor(PlayerId.Human)) Hide(hand);
                        yield return Fly(0, deployed.Card, false, hand, view.FieldAnchor(deployed.PlayerId, deployed.FieldSlot), 0.33f, skip);
                        break;
                    case AttackResolved attack:
                        PlaySound(SoundCue.Attack);
                        RectTransform attacker = view.FieldAnchor(attack.AttackerId, attack.AttackerSlot);
                        RectTransform target = view.FieldAnchor(attack.TargetId, attack.TargetSlot);
                        Hide(attacker); Hide(target);
                        CardView defender = ShowGhost(1, attack.TargetCard, false, Position(target));
                        yield return Fly(0, attack.AttackerCard, false, attacker, target, 0.26f, skip);
                        defender.transform.localScale = Vector3.one * 1.10f;
                        yield return Pause(0.10f, skip);
                        break;
                    case CardsDiscarded discarded:
                        PlaySound(SoundCue.Discard);
                        if (discarded.Cards.Count == 2 && ghosts.Count >= 2)
                            yield return DiscardPair(skip);
                        HideGhosts();
                        break;
                    case OrderReversed reversed:
                        PlaySound(SoundCue.Reverse);
                        view.ShowOrderNotice(reversed.NewOrder);
                        yield return Pulse(view.NoticeAnchor, 0.60f, skip);
                        break;
                    case PlayerEliminated eliminated:
                        PlaySound(SoundCue.Defeat);
                        view.HideSeatCards(eliminated.PlayerId, Hide);
                        view.ShowNotice($"{GreyboxGameView.PlayerLabel(eliminated.PlayerId)} 判负 · 移出 {eliminated.RemovedCards.Count} 张");
                        yield return Pulse(view.NoticeAnchor, 0.42f, skip);
                        break;
                    case PlayersWon won:
                        PlaySound(won.WinnerIds.Contains(PlayerId.Human) ? SoundCue.Victory : SoundCue.Defeat);
                        view.ShowNotice(won.WinnerIds.Count > 1 ? "共同胜利！" : "对局结束！");
                        yield return Pulse(view.NoticeAnchor, 0.48f, skip);
                        break;
                }
            }
            ResetVisuals();
        }

        /// <summary>播放指定事件的短音效，未配置剪辑时保持静音。</summary>
        /// <param name="cue">音效类别。</param>
        public void PlaySound(SoundCue cue)
        {
            int index = (int)cue;
            if (source != null && sounds != null && index < sounds.Length && sounds[index] != null) source.PlayOneShot(sounds[index]);
        }

        /// <summary>重开或结束事件播放时释放临时遮挡，避免残留旧牌或动画状态。</summary>
        /// <param name="stopSound">是否同时停止仍在播放的音效。</param>
        public void ResetVisuals(bool stopSound = false)
        {
            foreach (CanvasGroup group in hidden) if (group != null) group.alpha = 1;
            hidden.Clear();
            HideGhosts();
            if (view != null) view.NoticeAnchor.localScale = Vector3.one;
            if (stopSound && source != null) source.Stop();
            IsPlaying = false;
        }

        /// <summary>将正式界面坐标换算为不拦截点击的动画层坐标。</summary>
        /// <param name="rect">动画起点或终点。</param>
        /// <returns>动画层局部坐标。</returns>
        private Vector2 Position(RectTransform rect)
        {
            if (overlay == null)
            {
                overlay = GreyboxLayout.Rect(transform, "AnimationOverlay", Vector2.zero, Vector2.one);
                var group = overlay.gameObject.AddComponent<CanvasGroup>();
                group.blocksRaycasts = false; group.interactable = false;
            }
            overlay.SetAsLastSibling();
            return overlay.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
        }

        /// <summary>复用最多两张动画卡牌，并按事件所允许的信息设置牌面。</summary>
        /// <param name="index">动画卡序号。</param><param name="card">公开牌；卡背时为空。</param>
        /// <param name="back">是否显示卡背。</param><param name="position">动画层坐标。</param>
        /// <returns>已准备好的动画卡。</returns>
        private CardView ShowGhost(int index, Card card, bool back, Vector2 position)
        {
            while (ghosts.Count <= index)
            {
                CardView ghost = Instantiate(cardPrefab, overlay, false).GetComponent<CardView>();
                var rect = (RectTransform)ghost.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(100, 142);
                ghosts.Add(ghost);
            }
            CardView instance = ghosts[index];
            instance.gameObject.SetActive(true);
            instance.Render(card, false, false, false, back);
            ((RectTransform)instance.transform).anchoredPosition = position;
            instance.transform.localScale = Vector3.one;
            instance.transform.SetAsLastSibling();
            return instance;
        }

        /// <summary>让动画卡沿缓动轨迹从起点移动到终点。</summary>
        /// <param name="index">动画卡序号。</param><param name="card">可见牌面。</param><param name="back">是否显示卡背。</param>
        /// <param name="start">起点控件。</param><param name="end">终点控件。</param><param name="seconds">持续时间。</param><param name="skip">跳过条件。</param>
        /// <returns>移动协程。</returns>
        private IEnumerator Fly(int index, Card card, bool back, RectTransform start, RectTransform end, float seconds, Func<bool> skip)
        {
            Vector2 from = Position(start), to = Position(end);
            var rect = (RectTransform)ShowGhost(index, card, back, from).transform;
            for (float elapsed = 0; elapsed < seconds && !skip(); elapsed += Time.unscaledDeltaTime)
            {
                float t = Mathf.SmoothStep(0, 1, elapsed / seconds);
                rect.anchoredPosition = Vector2.Lerp(from, to, t) + Vector2.up * Mathf.Sin(t * Mathf.PI) * 48;
                yield return null;
            }
            rect.anchoredPosition = to;
        }

        /// <summary>同时将攻击双方的动画卡移动至弃牌堆。</summary>
        /// <param name="skip">是否跳过移动。</param>
        /// <returns>双牌同时移动的协程。</returns>
        private IEnumerator DiscardPair(Func<bool> skip)
        {
            var first = (RectTransform)ghosts[0].transform; var second = (RectTransform)ghosts[1].transform;
            Vector2 a = first.anchoredPosition, b = second.anchoredPosition, to = Position(view.DiscardAnchor);
            const float duration = 0.30f;
            for (float elapsed = 0; elapsed < duration && !skip(); elapsed += Time.unscaledDeltaTime)
            {
                float t = Mathf.SmoothStep(0, 1, elapsed / duration);
                first.anchoredPosition = Vector2.Lerp(a, to + Vector2.left * 14, t);
                second.anchoredPosition = Vector2.Lerp(b, to + Vector2.right * 14, t);
                first.localScale = second.localScale = Vector3.one * Mathf.Lerp(1, 0.55f, t);
                yield return null;
            }
        }

        /// <summary>临时隐藏正式卡面，避免动画卡与原始卡重复显示。</summary>
        /// <param name="rect">被动画替代的显示控件。</param>
        private void Hide(RectTransform rect)
        {
            var group = rect.GetComponent<CanvasGroup>();
            if (group == null) group = rect.gameObject.AddComponent<CanvasGroup>();
            if (!hidden.Contains(group)) hidden.Add(group);
            group.alpha = 0;
        }

        /// <summary>隐藏复用动画卡而不销毁预制件实例。</summary>
        private void HideGhosts()
        { foreach (CardView ghost in ghosts) ghost.gameObject.SetActive(false); }

        /// <summary>放大中央提示并恢复正常尺寸。</summary>
        /// <param name="rect">提示控件。</param><param name="seconds">持续时间。</param><param name="skip">跳过条件。</param>
        /// <returns>提示动画协程。</returns>
        private static IEnumerator Pulse(RectTransform rect, float seconds, Func<bool> skip)
        {
            for (float elapsed = 0; elapsed < seconds && !skip(); elapsed += Time.unscaledDeltaTime)
            {
                rect.localScale = Vector3.one * (1 + 0.25f * Mathf.Sin(elapsed / seconds * Mathf.PI));
                yield return null;
            }
            rect.localScale = Vector3.one;
        }

        /// <summary>在允许随时跳过的情况下短暂停留冲击画面。</summary>
        /// <param name="seconds">停留时长。</param><param name="skip">跳过条件。</param>
        /// <returns>等待协程。</returns>
        private static IEnumerator Pause(float seconds, Func<bool> skip)
        { for (float elapsed = 0; elapsed < seconds && !skip(); elapsed += Time.unscaledDeltaTime) yield return null; }
    }
}
