'use strict';

// 教程使用与对局相同的牌组和卡面组件，示意内容不接触实际对局状态。
const tutorialDeck = R.makeDeck();

function tutorialCard(suit, rank, highlight = '') {
  const card = tutorialDeck.find(item => item.suit === suit && item.rank === rank);
  return `<span class="tutorial-card-wrap ${highlight}">${cardMarkup(card)}</span>`;
}

function tutorialSlot(highlight = '') {
  return `<span class="slot empty ${highlight}" aria-label="空场牌位">+</span>`;
}

function tutorialGroup(label, content) {
  return `<div class="tutorial-group"><div class="tutorial-visual-row">${content}</div><span class="tutorial-label">${label}</span></div>`;
}

const tutorialArrow = '<span class="tutorial-arrow" aria-hidden="true">➜</span>';
const tutorialPages = [
  {
    title: '认识你的牌桌',
    intro: '你与左右两名 AI 同桌对战。每人起始 5 张手牌，最多可以同时放置 3 张场牌。',
    illustration: `<div class="tutorial-seats"><div class="tutorial-seat"><span>🦊</span><b>栗栗</b><small>手牌 5 张</small></div><div class="tutorial-seat main-seat"><span>🐱</span><b>你</b><small>目标：清空牌区</small></div><div class="tutorial-seat"><span>🐻</span><b>豆豆</b><small>手牌 5 张</small></div></div><div class="tutorial-table-zone">${tutorialGroup('你的 3 个场牌位', tutorialSlot() + tutorialSlot() + tutorialSlot())}<span class="tutorial-divider"></span>${tutorialGroup('剩余 39 张摸牌堆', '<span class="card back"><span class="pip">✦</span></span>')}</div>`,
    note: '手牌只对本人可见。场牌和其他玩家的手牌数量都是公开信息。'
  },
  {
    title: '每回合只能行动一次',
    intro: '轮到你时，若摸牌堆还有牌，先摸 1 张。接下来从三种行动中选择一种。',
    illustration: `<div class="tutorial-flow">${tutorialGroup('先摸 1 张', '<span class="card back"><span class="pip">✦</span></span>')}${tutorialArrow}<div class="tutorial-options"><div><span class="tutorial-action-icon deploy-icon">＋</span><b>上阵</b><small>放 1 张手牌</small></div><div><span class="tutorial-action-icon attack-icon">⚔</span><b>攻击</b><small>消除两张场牌</small></div><div><span class="tutorial-action-icon skip-icon">»</span><b>跳过</b><small>结束本回合</small></div></div></div>`,
    note: '摸牌堆耗尽后，不再摸牌。执行行动并结算后，按固定方向轮到下一名活跃玩家。'
  },
  {
    title: '上阵：从手里出一张牌',
    intro: '先点击一张手牌，随后点击绿色发光的空场牌位，即可将它上阵。',
    illustration: `<div class="tutorial-flow">${tutorialGroup('① 选中手牌', tutorialCard('♥','8','blue-highlight'))}${tutorialArrow}${tutorialGroup('② 点击可上阵空位', tutorialSlot('deploy-target') + tutorialSlot('deploy-target'))}${tutorialArrow}${tutorialGroup('③ 上阵完成', tutorialCard('♥','8'))}</div>`,
    note: '场牌位已满或上阵会触发死局禁令时，不能完成上阵。再次点选同一张牌可以取消选择。'
  },
  {
    title: '攻击：异色且不小于目标',
    intro: '先点击自己的场牌，再点击其他玩家橙色发光的场牌。攻击成功后两张牌同时进入弃牌堆。',
    illustration: `<div class="tutorial-flow">${tutorialGroup('己方 ♠K', tutorialCard('♠','K','blue-highlight'))}${tutorialArrow}<div class="tutorial-targets">${tutorialGroup('✓ 异色且更小', tutorialCard('♥','7','orange-highlight'))}${tutorialGroup('× 同色', tutorialCard('♣','5','dim-card'))}${tutorialGroup('× 点数更大', tutorialCard('♦','A','dim-card'))}</div></div><div class="tutorial-stage-caption">正序示例：K ≥ 7，红黑不同，攻击合法</div>`,
    note: '普通牌按当前全局牌序比较。自己的牌、手牌以及已经判负的玩家都不能作为攻击目标。'
  },
  {
    title: '等值攻击会反转全局牌序',
    intro: '不同颜色、相同点数的两张普通牌发生合法攻击时，双方离场，同时切换大小关系。',
    illustration: `<div class="tutorial-flow reverse-demo">${tutorialGroup('正序', '<span class="tutorial-order">2 ＜ … ＜ A</span>')}${tutorialArrow}${tutorialGroup('等值攻击', tutorialCard('♥','8','blue-highlight') + tutorialCard('♣','8','orange-highlight'))}${tutorialArrow}${tutorialGroup('反序', '<span class="tutorial-order reverse-order">2 ＞ … ＞ A</span>')}</div><div class="tutorial-reverse-title">↻　全局反转！</div>`,
    note: '反序时 2 最大、A 最小。再次触发反转便恢复正序，新的牌序持续到下一次反转。'
  },
  {
    title: 'Joker：唯一的特殊牌',
    intro: 'Joker 可以攻击任意其他玩家的场牌，忽略颜色和点数。只有 Joker 才能攻击 Joker。',
    illustration: `<div class="tutorial-joker-grid"><div>${tutorialGroup('✓ 攻击普通牌', tutorialCard('★','JOKER') + tutorialArrow + tutorialCard('♦','A'))}<span class="tutorial-tag">不反转</span></div><div>${tutorialGroup('✓ 两张 Joker 互攻', tutorialCard('★','JOKER') + tutorialArrow + tutorialCard('★','JOKER'))}<span class="tutorial-tag special-tag">立即反转</span></div><div>${tutorialGroup('× 普通牌攻击 Joker', tutorialCard('♠','A','dim-card') + tutorialArrow + tutorialCard('★','JOKER','dim-card'))}<span class="tutorial-tag forbidden-tag">不合法</span></div></div>`,
    note: '两张 Joker 在规则上完全相同，仍是两张独立实体牌。合法攻击时，双方依旧同时弃牌。'
  },
  {
    title: '跳过：不能无限等待',
    intro: '连续跳过最多允许 N−1 次，其中 N 是当前仍在对局中的玩家数量。',
    illustration: '<div class="tutorial-skip-row"><div><span>🦊</span><b>栗栗</b><small class="tutorial-tag">跳过 1/2</small></div><span class="tutorial-arrow">➜</span><div><span>🐻</span><b>豆豆</b><small class="tutorial-tag">跳过 2/2</small></div><span class="tutorial-arrow">➜</span><div><span>🐱</span><b>你</b><span class="tutorial-disabled-skip">跳过回合</span></div></div><div class="tutorial-stage-caption">3 人局：第 3 位不能再跳过，须上阵或攻击</div>',
    note: '2 人局最多连续跳过 1 次。任意合法上阵、攻击或玩家判负都会重置计数。没有任何合法行动时，当前玩家立即判负。'
  },
  {
    title: '死局禁令：避免同色满阵',
    intro: '若上阵后所有活跃玩家都满阵，场上至少有一张普通牌、没有 Joker，且所有场牌同色，该上阵将被禁止。',
    illustration: `<div class="tutorial-deadlock">${tutorialGroup('栗栗 · 满阵', tutorialCard('♥','3') + tutorialCard('♦','6') + tutorialCard('♥','9'))}${tutorialGroup('你 · 将要满阵', tutorialCard('♦','2') + tutorialCard('♥','7') + tutorialCard('♦','8','forbidden-highlight'))}${tutorialGroup('豆豆 · 满阵', tutorialCard('♥','4') + tutorialCard('♦','5') + tutorialCard('♥','Q'))}</div><div class="tutorial-stage-caption danger-caption">× 最后一张红牌上阵后会形成死局</div>`,
    note: '满阵表示场牌已满 3 张，或手牌数量为 0。死局规则只限制上阵，非法上阵不会消耗行动机会。'
  },
  {
    title: '怎样获得胜利？',
    intro: '每次合法行动完整结算后，检查所有活跃玩家。手牌与场牌同时为 0 的玩家获胜。',
    illustration: '<div class="tutorial-victory"><div><span class="tutorial-trophy">🏆</span><b>清空获胜</b><div class="tutorial-counter-pair"><span>手牌 <strong>0</strong></span><span>场牌 <strong>0</strong></span></div></div><div><span class="tutorial-trophy">👑</span><b>最后存活</b><div class="tutorial-counter-pair"><span>活跃玩家 <strong>1</strong></span></div></div></div>',
    note: '一次攻击可能让双方同时清空，从而共同获胜。判负玩家的牌全部移出本局，只剩一名活跃玩家时立即结束对局。'
  }
];

let tutorialIndex = 0;

function renderTutorial() {
  const page = tutorialPages[tutorialIndex];
  $('tutorial-title').textContent = page.title;
  $('tutorial-intro').textContent = page.intro;
  $('tutorial-illustration').innerHTML = page.illustration;
  $('tutorial-note').textContent = page.note;
  $('tutorial-count').textContent = `${tutorialIndex + 1} / ${tutorialPages.length}`;
  $('tutorial-prev').disabled = tutorialIndex === 0;
  $('tutorial-next').textContent = tutorialIndex === tutorialPages.length - 1 ? '返回对局' : '下一页';
  $('tutorial-dots').innerHTML = tutorialPages.map((item, index) => `<button type="button" data-tutorial-page="${index}" aria-label="第 ${index+1} 页：${item.title}" ${index === tutorialIndex ? 'aria-current="step"' : ''}></button>`).join('');
}

function changeTutorialPage(index) {
  if (index < 0 || index >= tutorialPages.length) return;
  tutorialIndex = index;
  renderTutorial();
}

$('help').addEventListener('click', () => {
  changeTutorialPage(0);
  $('help-dialog').showModal();
});
$('close-help').addEventListener('click', () => $('help-dialog').close());
$('tutorial-prev').addEventListener('click', () => changeTutorialPage(tutorialIndex - 1));
$('tutorial-next').addEventListener('click', () => {
  if (tutorialIndex === tutorialPages.length - 1) $('help-dialog').close();
  else changeTutorialPage(tutorialIndex + 1);
});
$('tutorial-dots').addEventListener('click', event => {
  const button = event.target.closest('[data-tutorial-page]');
  if (button) changeTutorialPage(Number(button.dataset.tutorialPage));
});
$('help-dialog').addEventListener('keydown', event => {
  if (event.key === 'ArrowLeft' || event.key === 'ArrowRight') {
    event.preventDefault();
    changeTutorialPage(tutorialIndex + (event.key === 'ArrowRight' ? 1 : -1));
  }
});
