using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ReverseCards.AI;
using ReverseCards.Application;
using ReverseCards.Core;
using UnityEngine;

namespace ReverseCards.Presentation
{
    [RequireComponent(typeof(GreyboxGameView))]
    public sealed class GreyboxGameController : MonoBehaviour
    {
        [SerializeField, Min(1.0f)] private float aiDelay = 1.25f;
        [SerializeField, Min(0)] private float actionDelay = 0.25f;

        private readonly Queue<Func<string>> history = new Queue<Func<string>>();
        private GreyboxGameView view;
        private MatchSession session;
        private CardId? selectedHand;
        private CardId? selectedField;
        private bool locked;
        private AiDifficulty difficulty = AiDifficulty.Normal;
        private bool fast;
        private bool menuOpen;
        private string notice = string.Empty;

        public GameState State => session?.State;
        public bool IsPresenting => view != null && view.Animator != null && view.Animator.IsPlaying;
        public bool MenuOpen => menuOpen;
        public float AiDelaySeconds => Mathf.Max(1.25f, aiDelay);
        private bool Paused => menuOpen || view.HelpVisible;
        public bool CanHumanAct => session != null && !locked && !Paused && State.Phase == GamePhase.AwaitingAction &&
            State.CurrentPlayerId == PlayerId.Human;

        private void Awake()
        {
            view = GetComponent<GreyboxGameView>();
            view.Bind(this);
        }

        private void Start() => OpenMenu();

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (view.HelpVisible) CloseHelp();
                else if (menuOpen) ContinueMatch();
                else OpenMenu();
            }
        }

        /// <summary>打开主菜单并暂停后续回合；已经结算的事件仍会完整同步。</summary>
        public void OpenMenu()
        {
            menuOpen=true;
            view.SetSettingsVisible(false);
            view.SetMenuVisible(true,State!=null&&!State.IsEnded);
            if(State!=null) view.LockInput();
        }

        /// <summary>继续尚未结束的当前进程对局，不重新发牌或改变规则快照。</summary>
        public void ContinueMatch()
        {
            if(!menuOpen||State==null||State.IsEnded)return;
            menuOpen=false; view.SetMenuVisible(false,false);
            if(!IsPresenting) Refresh();
        }

        /// <summary>打开玩法说明并暂停下一次规则结算。</summary>
        public void OpenHelp()
        {
            if(menuOpen||State==null)return;
            view.SetHelpVisible(true); view.LockInput();
        }

        /// <summary>关闭玩法说明并恢复原来的回合流程。</summary>
        public void CloseHelp()
        {
            view.SetHelpVisible(false);
            if(State!=null&&!IsPresenting)Refresh();
        }

        /// <summary>语言切换后刷新当前公开快照，不推进回合。</summary>
        public void RefreshLanguage()
        {
            if(State!=null&&!IsPresenting)Refresh();
            view.UpdateSettings(difficulty,fast);
        }

        /// <summary>使用新的随机种子重新开始一局。</summary>
        public void Restart() => StartMatch(Guid.NewGuid().GetHashCode());

        /// <summary>停止旧流程并以指定种子开始新对局，便于复现测试。</summary>
        /// <param name="seed">对局与 AI 的确定性种子。</param>
        public void StartMatch(int seed) => StartMatch(seed, new HeuristicAiPolicy(difficulty, seed ^ 12345),
            new HeuristicAiPolicy(difficulty, seed ^ 67890));

        /// <summary>以指定 AI 策略开始新对局，供可复现的交互测试和策略切换使用。</summary>
        /// <param name="seed">对局种子。</param>
        /// <param name="left">左侧 AI 的策略。</param>
        /// <param name="right">右侧 AI 的策略。</param>
        public void StartMatch(int seed, IAiPolicy left, IAiPolicy right)
        {
            StopAllCoroutines();
            view.Animator.ResetVisuals(true);
            ClearSelection();
            history.Clear();
            notice = string.Empty;
            session = new MatchSession(seed, left, right);
            menuOpen=false;
            view.SetMenuVisible(false,false);
            view.SetHelpVisible(false);
            view.SetSettingsVisible(false);
            view.ResetHandScroll();
            view.ShowDiscard(null);
            AddLog(()=>PrototypeLocale.Text("initialEvent"));
            locked = true;
            Refresh();
            StartCoroutine(DriveTurns());
        }

        /// <summary>切换下一局的 AI 难度；进行中的对局继续使用原策略。</summary>
        public void ToggleDifficulty()
        {
            difficulty = difficulty == AiDifficulty.Normal ? AiDifficulty.Easy : AiDifficulty.Normal;
            view.UpdateSettings(difficulty, fast);
        }

        /// <summary>切换动画与自动推进速度，不影响规则结算。</summary>
        public void ToggleSpeed()
        {
            fast = !fast;
            view.UpdateSettings(difficulty, fast);
        }

        /// <summary>设置自动推进延时是否省略，以支持确定性的快速场景测试。</summary>
        /// <param name="enabled">是否省略 AI 和行动等待。</param>
        public void SetFastMode(bool enabled)
        {
            fast = enabled;
            view.UpdateSettings(difficulty, fast);
        }

        /// <summary>选择或取消一张当前真人手牌。</summary>
        /// <param name="id">手牌实体编号。</param>
        public void SelectHand(CardId id)
        {
            if (!CanHumanAct || !session.HumanObservation.OwnHand.Any(card => card.Id.Equals(id))) return;
            if (!fast) view.Animator.PlaySound(SoundCue.Click);
            bool deselect = selectedHand.HasValue && selectedHand.Value.Equals(id);
            ClearSelection();
            if (!deselect) selectedHand = id;
            Refresh();
        }

        /// <summary>按当前选择确定场位点击的含义，只有规则提供的行动可以提交。</summary>
        /// <param name="player">被点击的玩家座位。</param>
        /// <param name="slot">被点击的场位索引。</param>
        public void SelectField(PlayerId player, int slot)
        {
            if (!CanHumanAct || (int)player < 0 || (int)player >= GameState.PlayerCount ||
                slot < 0 || slot >= PlayerState.FieldCapacity) return;
            PlayerObservation observation = session.HumanObservation;
            Card card = observation.Players[(int)player].Field[slot];
            if (player == PlayerId.Human && card != null)
            {
                if (!fast) view.Animator.PlaySound(SoundCue.Click);
                bool deselect = selectedField.HasValue && selectedField.Value.Equals(card.Id);
                ClearSelection();
                if (!deselect) selectedField = card.Id;
                Refresh();
            }
            else if (player == PlayerId.Human && selectedHand.HasValue)
            {
                Submit(observation.LegalActions.OfType<DeployAction>().FirstOrDefault(action =>
                    action.CardId.Equals(selectedHand.Value) && action.FieldSlot == slot));
            }
            else if (player != PlayerId.Human && card != null && selectedField.HasValue)
            {
                Submit(observation.LegalActions.OfType<AttackAction>().FirstOrDefault(action =>
                    action.AttackerCardId.Equals(selectedField.Value) && action.TargetPlayerId == player &&
                    action.TargetCardId.Equals(card.Id)));
            }
        }

        /// <summary>取消当前真人选中的手牌或场牌。</summary>
        public void Cancel()
        {
            if (!CanHumanAct) return;
            if (!fast) view.Animator.PlaySound(SoundCue.Click);
            ClearSelection();
            Refresh();
        }

        /// <summary>在真人当前回合允许跳过时提交该合法行动。</summary>
        public void Skip()
        {
            if (!CanHumanAct) return;
            Submit(session.HumanObservation.LegalActions.OfType<SkipAction>().FirstOrDefault());
        }

        /// <summary>退出当前运行程序，编辑器内停止播放模式。</summary>
        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            UnityEngine.Application.Quit();
#endif
        }

        /// <summary>锁定输入后结算真人行动，并启动后续回合推进。</summary>
        /// <param name="action">来自真人观察中的合法行动，空值表示非法目标。</param>
        private void Submit(GameAction action)
        {
            if (!CanHumanAct || action == null) return;
            locked = true;
            ActionResult result = session.SubmitHumanAction(action);
            if (result == null || !result.Succeeded)
            {
                locked = false;
                Refresh();
                return;
            }
            ClearSelection();
            if (fast)
            {
                Consume(result);
                StartCoroutine(DriveTurns(true));
            }
            else StartCoroutine(ResolveHuman(result));
        }

        /// <summary>在真人行动完成规则结算后播放事件，再推进下一回合。</summary>
        /// <param name="result">已结算的真人行动。</param>
        /// <returns>完整表现与回合推进协程。</returns>
        private IEnumerator ResolveHuman(ActionResult result)
        {
            yield return Present(result);
            yield return DriveTurns(true);
        }

        /// <summary>按规则阶段推进回合，直到等待真人选择或对局结束。</summary>
        /// <param name="afterHumanAction">是否先等待刚完成的真人行动提示。</param>
        /// <returns>Unity 调度的回合推进协程。</returns>
        private IEnumerator DriveTurns(bool afterHumanAction = false)
        {
            if (afterHumanAction) yield return Wait(actionDelay);
            while (!State.IsEnded)
            {
                while(Paused) yield return null;
                if (State.Phase == GamePhase.AwaitingTurnStart)
                {
                    ActionResult turn = session.BeginTurn();
                    if (fast) Consume(turn);
                    else yield return Present(turn);
                    if (State.Phase != GamePhase.AwaitingAction)
                    {
                        yield return Wait(actionDelay);
                        continue;
                    }
                }

                if (State.CurrentPlayerId == PlayerId.Human)
                {
                    locked = false;
                    Refresh();
                    yield break;
                }

                yield return Wait(AiDelaySeconds);
                while(Paused) yield return null;
                ActionResult action = session.SubmitAiAction();
                if (fast) Consume(action);
                else yield return Present(action);
                yield return Wait(actionDelay);
            }
            locked = true;
            Refresh();
        }

        /// <summary>提供可加速的表现等待，并至少让出一帧以防同帧推进多次。</summary>
        /// <param name="seconds">正常速度下的等待秒数。</param>
        /// <returns>Unity 调度的等待协程。</returns>
        private IEnumerator Wait(float seconds)
        {
            while(Paused) yield return null;
            if (fast || seconds <= 0) { yield return null; yield break; }
            for (float elapsed = 0; elapsed < seconds && !fast;)
            {
                if(!Paused) elapsed+=Time.unscaledDeltaTime;
                yield return null;
            }
        }

        /// <summary>在锁定真人输入的情况下顺序播放事件，并在结束或跳过时统一同步最终快照。</summary>
        /// <param name="result">已经由规则核心完成的结算。</param>
        /// <returns>表现播放协程。</returns>
        private IEnumerator Present(ActionResult result)
        {
            if (result == null || !result.Succeeded) throw new InvalidOperationException("回合流程与规则状态不一致。");
            // 规则状态已一次性结算，画面保留旧位置供事件动画使用，直到所有事件播放完毕。
            if (!fast) yield return view.Animator.Play(result.Events, () => fast);
            Consume(result);
        }

        /// <summary>按结算顺序更新公开日志和反转提示，不记录 AI 隐藏的摸牌牌面。</summary>
        /// <param name="result">会话执行的成功规则结算。</param>
        private void Consume(ActionResult result)
        {
            if (result == null || !result.Succeeded) throw new InvalidOperationException("回合流程与规则状态不一致。");
            // 反转提示保留到下一次实际行动，避免 AI 或真人新回合开始时过早消失。
            if (result.Events.Any(gameEvent => gameEvent is CardDeployed || gameEvent is AttackResolved ||
                gameEvent is PlayerSkipped || gameEvent is PlayerEliminated)) notice = string.Empty;
            foreach (GameEvent gameEvent in result.Events)
            {
                switch (gameEvent)
                {
                    case CardDrawn drawn:
                        AddLog(()=>drawn.PlayerId==PlayerId.Human?PrototypeLocale.Text("youDrew",GreyboxGameView.CardLabel(drawn.Card)):PrototypeLocale.Text("otherDrew",GreyboxGameView.PlayerLabel(drawn.PlayerId)));
                        break;
                    case CardDeployed deployed:
                        AddLog(()=>PrototypeLocale.Text("deployed",GreyboxGameView.PlayerLabel(deployed.PlayerId),GreyboxGameView.CardLabel(deployed.Card)));
                        break;
                    case AttackResolved attack:
                        AddLog(()=>PrototypeLocale.Text("attacked",GreyboxGameView.PlayerLabel(attack.AttackerId),GreyboxGameView.CardLabel(attack.AttackerCard),GreyboxGameView.PlayerLabel(attack.TargetId),GreyboxGameView.CardLabel(attack.TargetCard)));
                        break;
                    case CardsDiscarded discarded:
                        view.ShowDiscard(discarded.Cards.LastOrDefault());
                        break;
                    case OrderReversed reversed:
                        notice = $"全局反转！{GreyboxGameView.OrderLabel(reversed.NewOrder)}";
                        AddLog(()=>PrototypeLocale.Text("reversal")+GreyboxGameView.OrderLabel(reversed.NewOrder));
                        break;
                    case PlayerSkipped skipped:
                        AddLog(()=>PrototypeLocale.Text("passed",GreyboxGameView.PlayerLabel(skipped.PlayerId)));
                        break;
                    case PlayerEliminated eliminated:
                        AddLog(()=>PrototypeLocale.Text("eliminatedEvent",GreyboxGameView.PlayerLabel(eliminated.PlayerId)));
                        break;
                    case PlayersWon won:
                        AddLog(()=>PrototypeLocale.Text("winners",string.Join(PrototypeLocale.Text("nameSeparator"),won.WinnerIds.Select(GreyboxGameView.PlayerLabel)),State.TurnNumber));
                        break;
                }
            }
            Refresh();
        }

        /// <summary>保留最近的公开事件，避免长局导致界面日志无限增长。</summary>
        /// <param name="message">按当前语言生成公开事件文本的函数。</param>
        private void AddLog(Func<string> message)
        {
            history.Enqueue(message);
            if (history.Count > 6) history.Dequeue();
        }

        /// <summary>清除两类互斥的卡牌选择。</summary>
        private void ClearSelection()
        {
            selectedHand = null;
            selectedField = null;
        }

        /// <summary>将真人可见快照和交互锁同步至界面。</summary>
        private void Refresh() => view.Render(session.HumanObservation, CanHumanAct, selectedHand, selectedField,
            notice, string.Join("\n", history.Reverse().Select(message=>message())));
    }
}
