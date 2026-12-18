'use strict';

// 教程使用与对局相同的牌组和卡面组件，示意内容不接触实际对局状态。
const tutorialDeck = R.makeDeck();

function tutorialCard(suit, rank, highlight = '') {
  const card = tutorialDeck.find(item => item.suit === suit && item.rank === rank);
  return `<span class="tutorial-card-wrap ${highlight}">${cardMarkup(card)}</span>`;
}

function tutorialSlot(highlight = '') {
  return `<span class="slot empty ${highlight}" aria-label="${t('emptySlotGeneric')}">+</span>`;
}

function tutorialGroup(label, content) {
  return `<div class="tutorial-group"><div class="tutorial-visual-row">${content}</div><span class="tutorial-label">${label}</span></div>`;
}

const tutorialArrow = '<span class="tutorial-arrow" aria-hidden="true">➜</span>';
function buildTutorialPages() {
  return [
  {
    title: t('t1Title'), intro: t('t1Intro'),
    illustration: `<div class="tutorial-seats"><div class="tutorial-seat"><span>🦊</span><b>${playerName(1)}</b><small>${t('handCount',5)}</small></div><div class="tutorial-seat main-seat"><span>🐱</span><b>${playerName(0)}</b><small>${t('t1Goal')}</small></div><div class="tutorial-seat"><span>🐻</span><b>${playerName(2)}</b><small>${t('handCount',5)}</small></div></div><div class="tutorial-table-zone">${tutorialGroup(t('t1Slots'), tutorialSlot() + tutorialSlot() + tutorialSlot())}<span class="tutorial-divider"></span>${tutorialGroup(t('t1Deck'), '<span class="card back"><span class="pip">✦</span></span>')}</div>`,
    note: t('t1Note')
  },
  {
    title: t('t2Title'), intro: t('t2Intro'),
    illustration: `<div class="tutorial-flow">${tutorialGroup(t('t2Draw'), '<span class="card back"><span class="pip">✦</span></span>')}${tutorialArrow}<div class="tutorial-options"><div><span class="tutorial-action-icon deploy-icon">＋</span><b>${t('t2Deploy')}</b><small>${t('t2DeployDetail')}</small></div><div><span class="tutorial-action-icon attack-icon">⚔</span><b>${t('t2Attack')}</b><small>${t('t2AttackDetail')}</small></div><div><span class="tutorial-action-icon skip-icon">»</span><b>${t('t2Pass')}</b><small>${t('t2PassDetail')}</small></div></div></div>`,
    note: t('t2Note')
  },
  {
    title: t('t3Title'), intro: t('t3Intro'),
    illustration: `<div class="tutorial-flow">${tutorialGroup(t('t3Select'), tutorialCard('♥','8','blue-highlight'))}${tutorialArrow}${tutorialGroup(t('t3Slot'), tutorialSlot('deploy-target') + tutorialSlot('deploy-target'))}${tutorialArrow}${tutorialGroup(t('t3Done'), tutorialCard('♥','8'))}</div>`,
    note: t('t3Note')
  },
  {
    title: t('t4Title'), intro: t('t4Intro'),
    illustration: `<div class="tutorial-flow">${tutorialGroup(t('t4Own'), tutorialCard('♠','K','blue-highlight'))}${tutorialArrow}<div class="tutorial-targets">${tutorialGroup(t('t4Valid'), tutorialCard('♥','7','orange-highlight'))}${tutorialGroup(t('t4Same'), tutorialCard('♣','5','dim-card'))}${tutorialGroup(t('t4Stronger'), tutorialCard('♦','A','dim-card'))}</div></div><div class="tutorial-stage-caption">${t('t4Caption')}</div>`,
    note: t('t4Note')
  },
  {
    title: t('t5Title'), intro: t('t5Intro'),
    illustration: `<div class="tutorial-flow reverse-demo">${tutorialGroup(t('ascending'), '<span class="tutorial-order">2 ＜ … ＜ A</span>')}${tutorialArrow}${tutorialGroup(t('t5Equal'), tutorialCard('♥','8','blue-highlight') + tutorialCard('♣','8','orange-highlight'))}${tutorialArrow}${tutorialGroup(t('descending'), '<span class="tutorial-order reverse-order">2 ＞ … ＞ A</span>')}</div><div class="tutorial-reverse-title">↻　${t('reversal')}</div>`,
    note: t('t5Note')
  },
  {
    title: t('t6Title'), intro: t('t6Intro'),
    illustration: `<div class="tutorial-joker-grid"><div>${tutorialGroup(t('t6Ordinary'), tutorialCard('★','JOKER') + tutorialArrow + tutorialCard('♦','A'))}<span class="tutorial-tag">${t('t6NoReverse')}</span></div><div>${tutorialGroup(t('t6Jokers'), tutorialCard('★','JOKER') + tutorialArrow + tutorialCard('★','JOKER'))}<span class="tutorial-tag special-tag">${t('t6Reverse')}</span></div><div>${tutorialGroup(t('t6Forbidden'), tutorialCard('♠','A','dim-card') + tutorialArrow + tutorialCard('★','JOKER','dim-card'))}<span class="tutorial-tag forbidden-tag">${t('t6Invalid')}</span></div></div>`,
    note: t('t6Note')
  },
  {
    title: t('t7Title'), intro: t('t7Intro'),
    illustration: `<div class="tutorial-skip-row"><div><span>🦊</span><b>${playerName(1)}</b><small class="tutorial-tag">${t('t7Pass',1)}</small></div>${tutorialArrow}<div><span>🐻</span><b>${playerName(2)}</b><small class="tutorial-tag">${t('t7Pass',2)}</small></div>${tutorialArrow}<div><span>🐱</span><b>${playerName(0)}</b><span class="tutorial-disabled-skip">${t('skip')}</span></div></div><div class="tutorial-stage-caption">${t('t7Caption')}</div>`,
    note: t('t7Note')
  },
  {
    title: t('t8Title'), intro: t('t8Intro'),
    illustration: `<div class="tutorial-deadlock">${tutorialGroup(t('t8Full',playerName(1)), tutorialCard('♥','3') + tutorialCard('♦','6') + tutorialCard('♥','9'))}${tutorialGroup(t('t8Almost'), tutorialCard('♦','2') + tutorialCard('♥','7') + tutorialCard('♦','8','forbidden-highlight'))}${tutorialGroup(t('t8Full',playerName(2)), tutorialCard('♥','4') + tutorialCard('♦','5') + tutorialCard('♥','Q'))}</div><div class="tutorial-stage-caption danger-caption">${t('t8Caption')}</div>`,
    note: t('t8Note')
  },
  {
    title: t('t9Title'), intro: t('t9Intro'),
    illustration: `<div class="tutorial-victory"><div><span class="tutorial-trophy">🏆</span><b>${t('t9Empty')}</b><div class="tutorial-counter-pair"><span>${t('t9Hand')} <strong>0</strong></span><span>${t('t9Field')} <strong>0</strong></span></div></div><div><span class="tutorial-trophy">👑</span><b>${t('t9Survivor')}</b><div class="tutorial-counter-pair"><span>${t('t9Active')} <strong>1</strong></span></div></div></div>`,
    note: t('t9Note')
  }
  ];
}

let tutorialPages = buildTutorialPages();
let tutorialIndex = 0;

function renderTutorial() {
  tutorialPages = buildTutorialPages();
  const page = tutorialPages[tutorialIndex];
  $('tutorial-title').textContent = page.title;
  $('tutorial-intro').textContent = page.intro;
  $('tutorial-illustration').innerHTML = page.illustration;
  $('tutorial-note').textContent = page.note;
  $('tutorial-count').textContent = `${tutorialIndex + 1} / ${tutorialPages.length}`;
  $('tutorial-prev').disabled = tutorialIndex === 0;
  $('tutorial-next').textContent = t(tutorialIndex === tutorialPages.length - 1 ? 'backToGame' : 'next');
  $('tutorial-dots').innerHTML = tutorialPages.map((item, index) => `<button type="button" data-tutorial-page="${index}" aria-label="${t('tutorialPage',index+1,item.title)}" ${index === tutorialIndex ? 'aria-current="step"' : ''}></button>`).join('');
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
