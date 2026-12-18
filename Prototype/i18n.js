(function (root) {
  'use strict';

  // 三种语言的文本集中管理，数值和玩家名称在渲染时按占位符填充。
  const messages = {
    title: ['三人反转牌', 'Reverse Cards', '三人反転カード'],
    pageTitle: ['三人反转牌 · PvE 原型', 'Reverse Cards · PvE Prototype', '三人反転カード · PvE プロトタイプ'],
    subtitle: ['PvE 原型', 'PvE Prototype', 'PvE プロトタイプ'],
    help: ['玩法', 'How to play', '遊び方'],
    restart: ['重新开局', 'New game', '新しい対局'],
    language: ['语言', 'Language', '言語'],
    round: ['第 {0} 回合', 'Turn {0}', '{0} ターン目'],
    table: ['三人牌桌', 'Three-player table', '3人用テーブル'],
    leftAI: ['左侧 AI', 'Left AI', '左側のAI'],
    rightAI: ['右侧 AI', 'Right AI', '右側のAI'],
    yourArea: ['你的牌区', 'Your cards', '自分のカードエリア'],
    order: ['全局牌序', 'Rank order', '全体の強さ順'],
    ascending: ['正序', 'Normal', '正順'],
    descending: ['反序', 'Reversed', '逆順'],
    drawPile: ['摸牌堆', 'Draw pile', '山札'],
    discardPile: ['弃牌堆', 'Discard', '捨て札'],
    preparing: ['准备开局', 'Getting ready', '対局準備中'],
    dealing: ['正在发牌…', 'Dealing cards…', '配札中…'],
    consecutiveSkips: ['连续跳过', 'Consecutive passes', '連続パス'],
    reversal: ['全局反转！', 'Order reversed!', '全体反転！'],
    initialEvent: ['牌局已准备。', 'The table is ready.', '対局の準備ができました。'],
    canDeploy: ['可上阵', 'Deploy', '配置可'],
    canAttack: ['可攻击', 'Attack', '攻撃可'],
    removed: ['移出 {0} 张', '{0} removed', '{0}枚除外'],
    tutorialHeading: ['♠　玩法说明', '♠　How to play', '♠　遊び方'],
    closeTutorial: ['关闭玩法说明', 'Close tutorial', '遊び方を閉じる'],
    tutorialNav: ['教程翻页', 'Tutorial navigation', 'チュートリアルのページ切替'],
    previous: ['上一页', 'Previous', '前へ'],
    next: ['下一页', 'Next', '次へ'],
    backToGame: ['返回对局', 'Back to game', '対局に戻る'],
    tutorialPage: ['第 {0} 页：{1}', 'Page {0}: {1}', '{0}ページ：{1}'],
    viewTable: ['查看牌桌', 'View table', '盤面を見る'],
    playAgain: ['再来一局', 'Play again', 'もう一局'],
    human: ['你', 'You', 'あなた'],
    left: ['栗栗', 'Kuri', 'クリクリ'],
    right: ['豆豆', 'Mame', 'マメマメ'],
    won: ['获胜', 'Winner', '勝利'],
    eliminated: ['已判负', 'Eliminated', '脱落'],
    yourTurn: ['你的回合', 'Your turn', 'あなたの番'],
    thinking: ['思考中', 'Thinking', '思考中'],
    remaining: ['剩余 {0} 张牌', '{0} cards left', '残り{0}枚'],
    field: ['场牌区', 'Field', '場札'],
    emptySlot: ['空场牌位 {0}', 'Empty slot {0}', '空き枠 {0}'],
    emptySlotGeneric: ['空场牌位', 'Empty field slot', '空き場札枠'],
    validAttackSuffix: ['，可攻击', ', can attack', '、攻撃可'],
    validDeploySuffix: ['，可上阵', ', can deploy', '、配置可'],
    hiddenHand: ['{0} 张隐藏手牌', '{0} hidden cards', '非公開の手札{0}枚'],
    handCount: ['手牌 {0} 张', 'Hand: {0}', '手札 {0}枚'],
    cardCount: ['{0} 张', '{0} cards', '{0}枚'],
    myHand: ['我的手牌', 'My hand', '自分の手札'],
    noHand: ['没有手牌', 'No cards in hand', '手札なし'],
    skip: ['跳过回合', 'Pass turn', 'パスする'],
    cancel: ['取消选择', 'Cancel selection', '選択解除'],
    skipLimit: ['已达连续跳过上限', 'Pass limit reached', '連続パス上限'],
    once: ['每回合一次行动', 'One action per turn', '1ターン1行動'],
    spectating: ['已判负 · 观战', 'Eliminated · Spectating', '脱落・観戦中'],
    waiting: ['等待当前回合', 'Waiting', '待機中'],
    ended: ['对局结束', 'Game over', '対局終了'],
    yourTurnPrompt: ['轮到你出牌！', 'Your turn!', 'あなたの番です！'],
    otherTurn: ['{0} 的回合', '{0}’s turn', '{0}の番'],
    restartHint: ['点击重新开局，开启下一场对战。', 'Select New game to play another round.', '「新しい対局」で次の対戦を始めましょう。'],
    settling: ['正在结算行动…', 'Resolving action…', '行動を処理中…'],
    chooseAction: ['选择手牌上阵，或选择场牌攻击。', 'Select a hand card to deploy or a field card to attack.', '手札を配置するか、場札を選んで攻撃しましょう。'],
    spectatingHint: ['你已判负，可以继续观看剩余 AI 的对局。', 'You are eliminated. You can watch the remaining AIs.', '脱落しました。残りのAIの対局を観戦できます。'],
    deployHint: ['点击绿色发光的空场牌位上阵。', 'Click a glowing green empty slot to deploy.', '緑に光る空き枠をクリックして配置します。'],
    noDeploy: ['这张手牌当前无法上阵。', 'This card cannot be deployed right now.', 'この手札は現在配置できません。'],
    attackHint: ['点击橙色发光的对手场牌攻击。', 'Click a glowing orange opponent card to attack.', 'オレンジに光る相手の場札をクリックして攻撃します。'],
    noAttack: ['这张场牌当前没有合法攻击目标。', 'This card has no legal attack target.', 'この場札で攻撃できる対象はありません。'],
    reverseToDescending: ['正序变为反序 · 2 最大', 'Normal → Reversed · 2 is strongest', '正順から逆順へ・2が最強'],
    reverseToAscending: ['反序变为正序 · A 最大', 'Reversed → Normal · A is strongest', '逆順から正順へ・Aが最強'],
    jointVictory: ['共同胜利！', 'Joint victory!', '同時勝利！'],
    victory: ['你赢啦！', 'You win!', 'あなたの勝ち！'],
    winners: ['获胜者：{0} · 共 {1} 回合', 'Winners: {0} · {1} turns', '勝者：{0}・全{1}ターン'],
    nameSeparator: ['、', ', ', '、'],
    deployed: ['{0} 上阵了 {1}', '{0} played {1}', '{0}が{1}を配置'],
    attacked: ['{0} 用 {1} 攻击 {2} 的 {3}，双方弃牌', '{0} attacked {2}’s {3} with {1}; both discarded', '{0}が{1}で{2}の{3}を攻撃、両方を捨て札に'],
    reversalSuffix: [' · 全局反转！', ' · Order reversed!', '・全体反転！'],
    passed: ['{0} 跳过了回合', '{0} passed', '{0}がパス'],
    eliminatedEvent: ['{0} 无合法行动，已判负，剩余玩家继续。', '{0} had no legal action and was eliminated.', '{0}は合法な行動がなく脱落しました。'],
    youDrew: ['你摸到了 {0}', 'You drew {0}', '{0}を引きました'],
    otherDrew: ['{0} 摸了一张牌', '{0} drew a card', '{0}が1枚引きました'],
    dealt: ['发牌完成，{0} 先手。', 'Cards dealt. {0} goes first.', '配札完了。{0}が先手です。'],
    t1Title: ['认识你的牌桌', 'Meet your table', 'テーブルを見てみよう'],
    t1Intro: ['你与左右两名 AI 同桌对战。每人起始 5 张手牌，最多可以同时放置 3 张场牌。', 'You face two AIs on your left and right. Each player starts with 5 cards and may have up to 3 cards on the field.', '左右のAIと3人で対戦します。手札は各5枚、場札は最大3枚です。'],
    t1Note: ['手牌只对本人可见。场牌和其他玩家的手牌数量都是公开信息。', 'Only you can see your hand. Field cards and hand counts are public.', '手札の内容は本人だけが見られます。場札と手札の枚数は公開情報です。'],
    t1Goal: ['目标：清空牌区', 'Goal: empty your cards', '目標：カードをなくす'],
    t1Slots: ['你的 3 个场牌位', 'Your 3 field slots', '自分の場札枠3つ'],
    t1Deck: ['剩余 39 张摸牌堆', '39 cards in draw pile', '山札は残り39枚'],
    t2Title: ['每回合只能行动一次', 'One action per turn', '1ターンに1回の行動'],
    t2Intro: ['轮到你时，若摸牌堆还有牌，先摸 1 张。接下来从三种行动中选择一种。', 'Draw one card at the start of your turn if the pile is not empty. Then choose one of three actions.', '自分の番に山札があれば1枚引き、3つの行動から1つ選びます。'],
    t2Note: ['摸牌堆耗尽后，不再摸牌。执行行动并结算后，按固定方向轮到下一名活跃玩家。', 'Stop drawing when the pile is empty. After your action resolves, the next active player takes their turn.', '山札がなくなればドローを省略します。行動を処理したら次の残存プレイヤーの番です。'],
    t2Draw: ['先摸 1 张', 'Draw 1 card', '1枚引く'],
    t2Deploy: ['上阵', 'Deploy', '配置'], t2DeployDetail: ['放 1 张手牌', 'Play 1 card', '手札1枚を出す'],
    t2Attack: ['攻击', 'Attack', '攻撃'], t2AttackDetail: ['消除两张场牌', 'Discard 2 cards', '場札2枚を捨てる'],
    t2Pass: ['跳过', 'Pass', 'パス'], t2PassDetail: ['结束本回合', 'End your turn', 'ターン終了'],
    t3Title: ['上阵：从手里出一张牌', 'Deploy a card from your hand', '手札を1枚配置する'],
    t3Intro: ['先点击一张手牌，随后点击绿色发光的空场牌位，即可将它上阵。', 'Select a card in your hand, then click a glowing green empty field slot to deploy it.', '手札を選んでから、緑に光る空き枠をクリックすると配置できます。'],
    t3Note: ['场牌位已满或上阵会触发死局禁令时，不能完成上阵。再次点选同一张牌可以取消选择。', 'You cannot deploy into a full field or create a deadlock. Select the same card again to cancel.', '場札が満杯の場合や膠着状態になる配置はできません。同じカードを再選択すると解除できます。'],
    t3Select: ['① 选中手牌', '① Pick a hand card', '① 手札を選択'],
    t3Slot: ['② 点击可上阵空位', '② Pick a green slot', '② 緑の空き枠を選択'],
    t3Done: ['③ 上阵完成', '③ Card deployed', '③ 配置完了'],
    t4Title: ['攻击：异色且不小于目标', 'Attack: opposite color, equal or stronger', '攻撃：異なる色で同等以上'],
    t4Intro: ['先点击自己的场牌，再点击其他玩家橙色发光的场牌。攻击成功后两张牌同时进入弃牌堆。', 'Select your field card, then a glowing orange opponent card. A successful attack discards both cards together.', '自分の場札を選び、オレンジに光る相手の場札をクリックします。攻撃成功時は両方を同時に捨て札にします。'],
    t4Note: ['普通牌按当前全局牌序比较。自己的牌、手牌以及已经判负的玩家都不能作为攻击目标。', 'Normal cards use the current rank order. You cannot attack your own cards, hand cards, or eliminated players.', '通常カードの強さは現在の全体順に従います。自分のカード、手札、脱落したプレイヤーは攻撃対象外です。'],
    t4Own: ['己方 ♠K', 'Your ♠K', '自分の♠K'],
    t4Valid: ['✓ 异色且更小', '✓ Different, weaker', '✓ 異色・弱い'],
    t4Same: ['× 同色', '× Same color', '× 同色'],
    t4Stronger: ['× 点数更大', '× Stronger', '× 強い'],
    t4Caption: ['正序示例：K ≥ 7，红黑不同，攻击合法', 'Normal order: K ≥ 7, opposite colors, valid attack', '正順の例：K ≥ 7、異なる色なので攻撃可'],
    t5Title: ['等值攻击会反转全局牌序', 'Equal ranks reverse the order', '同じ数字で全体順が反転'],
    t5Intro: ['不同颜色、相同点数的两张普通牌发生合法攻击时，双方离场，同时切换大小关系。', 'When two normal cards of different colors and equal ranks fight, both are discarded and the rank order flips.', '色が異なり数字が同じ通常カードで攻撃すると、両方を捨て札にし、強さ順が反転します。'],
    t5Note: ['反序时 2 最大、A 最小。再次触发反转便恢复正序，新的牌序持续到下一次反转。', 'In reversed order, 2 is strongest and A is weakest. A later reversal restores normal order.', '逆順では2が最強、Aが最弱です。再度反転すると正順に戻り、次の反転まで順序は維持されます。'],
    t5Equal: ['等值攻击', 'Equal-rank attack', '同じ数字で攻撃'],
    t6Title: ['Joker：唯一的特殊牌', 'Joker: the special card', 'ジョーカー：特殊カード'],
    t6Intro: ['Joker 可以攻击任意其他玩家的场牌，忽略颜色和点数。只有 Joker 才能攻击 Joker。', 'A Joker can attack any opponent field card regardless of color or rank. Only a Joker can attack another Joker.', 'ジョーカーは色と数字を無視して相手の場札を攻撃できます。ジョーカーを攻撃できるのはジョーカーだけです。'],
    t6Note: ['两张 Joker 在规则上完全相同，仍是两张独立实体牌。合法攻击时，双方依旧同时弃牌。', 'Both Jokers behave identically but are distinct cards. A legal attack still discards both cards together.', '2枚のジョーカーのルールは同一ですが、別々のカードです。合法な攻撃では両方を同時に捨て札にします。'],
    t6Ordinary: ['✓ 攻击普通牌', '✓ Attack normal card', '✓ 通常札を攻撃'],
    t6NoReverse: ['不反转', 'No reversal', '反転なし'],
    t6Jokers: ['✓ 两张 Joker 互攻', '✓ Joker versus Joker', '✓ ジョーカー同士'],
    t6Reverse: ['立即反转', 'Reverse order', '即時反転'],
    t6Forbidden: ['× 普通牌攻击 Joker', '× Normal versus Joker', '× 通常札→ジョーカー'],
    t6Invalid: ['不合法', 'Not allowed', '不可'],
    t7Title: ['跳过：不能无限等待', 'Passes have a limit', 'パスの回数には上限がある'],
    t7Intro: ['连续跳过最多允许 N−1 次，其中 N 是当前仍在对局中的玩家数量。', 'At most N−1 consecutive passes are allowed, where N is the number of active players.', '連続パスは最大N−1回です。Nは現在対局中のプレイヤー数です。'],
    t7Note: ['2 人局最多连续跳过 1 次。任意合法上阵、攻击或玩家判负都会重置计数。没有任何合法行动时，当前玩家立即判负。', 'With two players, only one consecutive pass is allowed. Deploying, attacking or elimination resets the count. A player with no legal action is eliminated.', '2人の場合は連続パス1回まで。配置・攻撃・脱落で回数がリセットされ、合法な行動がなければ脱落します。'],
    t7Pass: ['跳过 {0}/2', 'Pass {0}/2', 'パス {0}/2'],
    t7Caption: ['3 人局：第 3 位不能再跳过，须上阵或攻击', '3 players: the third must deploy or attack', '3人局：3人目はパス不可、配置か攻撃が必要'],
    t8Title: ['死局禁令：避免同色满阵', 'Deadlock prevention', '膠着状態を防ぐルール'],
    t8Intro: ['若上阵后所有活跃玩家都满阵，场上至少有一张普通牌、没有 Joker，且所有场牌同色，该上阵将被禁止。', 'Deployment is forbidden if it fills every active formation, leaves at least one normal field card, no Joker, and all field cards are the same color.', '配置後に全員が満陣となり、場に通常札が1枚以上あり、ジョーカーがなく、すべて同色なら配置は禁止です。'],
    t8Note: ['满阵表示场牌已满 3 张，或手牌数量为 0。死局规则只限制上阵，非法上阵不会消耗行动机会。', 'A formation is full when all 3 slots are occupied or the hand is empty. This rule applies to deployment; an illegal attempt does not consume your action.', '満陣とは場札が3枚、または手札が0枚のことです。この制限は配置のみで、不正な配置で行動は消費されません。'],
    t8Full: ['{0} · 满阵', '{0} · Full', '{0}・満陣'],
    t8Almost: ['你 · 将要满阵', 'You · About to fill', 'あなた・満陣直前'],
    t8Caption: ['× 最后一张红牌上阵后会形成死局', '× Playing the last red card would create a deadlock', '× 最後の赤札を配置すると膠着状態になる'],
    t9Title: ['怎样获得胜利？', 'How to win', '勝利するには？'],
    t9Intro: ['每次合法行动完整结算后，检查所有活跃玩家。手牌与场牌同时为 0 的玩家获胜。', 'After every legal action resolves, all active players are checked. A player with zero hand and field cards wins.', '合法な行動の処理後に全員を確認し、手札と場札が両方0枚のプレイヤーが勝利します。'],
    t9Note: ['一次攻击可能让双方同时清空，从而共同获胜。判负玩家的牌全部移出本局，只剩一名活跃玩家时立即结束对局。', 'An attack can empty both players’ cards for a joint victory. Eliminated players’ cards are removed, and the last active player wins immediately.', '攻撃で双方のカードがなくなれば同時勝利です。脱落者のカードは除外し、残り1人になれば即座に勝利します。'],
    t9Empty: ['清空获胜', 'Empty your cards', 'カードをなくす'],
    t9Hand: ['手牌', 'Hand', '手札'],
    t9Field: ['场牌', 'Field', '場札'],
    t9Survivor: ['最后存活', 'Last player standing', '最後まで残る'],
    t9Active: ['活跃玩家', 'Active players', '残存プレイヤー']
  };

  const languages = ['zh-CN', 'en', 'ja'];
  let language = 'zh-CN';
  try {
    const saved = root.localStorage?.getItem('reverse-cards-language');
    if (languages.includes(saved)) language = saved;
  } catch (_) { /* 浏览器禁用本地存储时仍可切换语言。 */ }

  function t(key, ...values) {
    const row = messages[key];
    if (!row) throw new Error(`Unknown translation: ${key}`);
    return row[languages.indexOf(language)].replace(/\{(\d+)\}/g, (_, index) => String(values[Number(index)] ?? ''));
  }

  function setLanguage(next) {
    if (!languages.includes(next)) return false;
    language = next;
    try { root.localStorage?.setItem('reverse-cards-language', next); } catch (_) { /* 存储不可用时仅保留本次选择。 */ }
    return true;
  }

  function applyStatic(document) {
    document.documentElement.lang = language;
    document.title = t('pageTitle');
    document.querySelectorAll('[data-i18n]').forEach(el => { el.textContent = t(el.dataset.i18n); });
    document.querySelectorAll('[data-i18n-label]').forEach(el => { el.setAttribute('aria-label', t(el.dataset.i18nLabel)); });
    document.querySelectorAll('[data-language]').forEach(el => { el.setAttribute('aria-pressed', String(el.dataset.language === language)); });
  }

  const api = { t, setLanguage, applyStatic, getLanguage: () => language, languages, messages };
  if (typeof module !== 'undefined' && module.exports) module.exports = api;
  else root.CardI18n = api;
})(typeof globalThis !== 'undefined' ? globalThis : this);
