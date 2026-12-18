'use strict';
const R = window.CardRules;
const I = window.CardI18n;
const t = I.t;
const $ = id => document.getElementById(id);
const avatars = ['🐱', '🦊', '🐻'];
const playerName = id => t(['human', 'left', 'right'][id]);
const cardName = c => c.joker ? 'Joker' : `${c.suit}${c.rank}`;
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));
const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
let state;
let selection = null;
let busy = true;
let animating = false;
let generation = 0;
let lastEvent = () => t('initialEvent');
let hintOverride = '';

function cardMarkup(card, tag = 'span', extra = '', attrs = '') {
  const corner = card.joker ? 'JOKER' : `${card.rank}<small>${card.suit}</small>`;
  const face = card.joker ? '✦' : card.suit;
  return `<${tag} class="card ${card.color} ${extra}" ${attrs} aria-label="${cardName(card)}"><span class="corner">${corner}</span><span class="pip" aria-hidden="true">${face}</span><span class="corner bottom" aria-hidden="true">${corner}</span></${tag}>`;
}

function humanTurn() { return !busy && !state.ended && state.current === 0 && state.phase === 'action'; }
function legal() { return humanTurn() ? R.legalActions(state) : []; }

function selectionActions(actions) {
  if (!selection) return [];
  return actions.filter(a => selection.type === 'hand' ? a.type === 'deploy' && a.cardId === selection.id : a.type === 'attack' && a.slot === selection.slot);
}

function renderPlayer(player, actions, selectedActions) {
  const panel = $(`player-${player.id}`);
  const isHuman = player.id === 0;
  const current = !state.ended && player.active && state.current === player.id;
  const won = state.winners.includes(player.id);
  panel.classList.toggle('active', current || won);
  panel.classList.toggle('eliminated', !player.active);
  const status = won ? t('won') : !player.active ? t('eliminated') : current ? (isHuman ? t('yourTurn') : t('thinking')) : '';
  const head = `<div class="player-head"><div class="avatar" aria-hidden="true">${avatars[player.id]}</div><div class="player-info"><div class="player-name">${playerName(player.id)}${isHuman ? '' : ' · AI'}</div><div class="player-meta">${t('remaining',player.hand.length + player.field.filter(Boolean).length)}</div></div>${status ? `<span class="turn-tag">${status}</span>` : ''}</div>`;
  const field = `<div class="field-title"><span>${t('field')}</span><span>${player.field.filter(Boolean).length}/3</span></div><div class="field">${player.field.map((card, slot) => {
    const deployTarget = isHuman && !card && selectedActions.some(a => a.type === 'deploy' && a.slot === slot);
    const attackTarget = !isHuman && selectedActions.some(a => a.type === 'attack' && a.target === player.id && a.targetSlot === slot);
    const selected = isHuman && selection?.type === 'field' && selection.slot === slot;
    const enabled = deployTarget || attackTarget || (isHuman && !!card && humanTurn());
    const label = card ? `${playerName(player.id)} ${cardName(card)}${attackTarget ? t('validAttackSuffix') : ''}` : `${t('emptySlot',slot + 1)}${deployTarget ? t('validDeploySuffix') : ''}`;
    return `<button type="button" id="slot-${player.id}-${slot}" class="slot ${card ? 'occupied' : 'empty'}${deployTarget ? ' deploy-target' : ''}${attackTarget ? ' attack-target' : ''}${selected ? ' selected' : ''}" data-player="${player.id}" data-slot="${slot}" aria-label="${label}" ${enabled ? '' : 'disabled'}>${card ? cardMarkup(card) : '<span aria-hidden="true">+</span>'}</button>`;
  }).join('')}</div>`;
  if (!isHuman) {
    const backs = Array.from({length:Math.min(player.hand.length, 7)}, (_, i) => `<span class="mini-back" style="--tilt:${(i - 3) * 5}deg"></span>`).join('');
    panel.innerHTML = head + field + `<div class="hand-backs" aria-label="${t('hiddenHand',player.hand.length)}">${backs}<span class="hand-count">${t('handCount',player.hand.length)}</span></div>`;
    return;
  }
  const oldScroll = $('hand-cards')?.scrollLeft || 0;
  const cards = R.sortHand(player.hand).map(card => {
    const selected = selection?.type === 'hand' && selection.id === card.id;
    const available = actions.some(a => a.type === 'deploy' && a.cardId === card.id);
    return cardMarkup(card, 'button', `${selected ? 'selected' : ''} ${humanTurn() && !available ? 'unavailable' : ''}`, `type="button" data-hand="${card.id}" ${humanTurn() ? '' : 'disabled'} aria-pressed="${selected}"`);
  }).join('');
  const canSkip = actions.some(a => a.type === 'skip');
  const atLimit = state.skips >= R.activePlayers(state).length - 1;
  panel.innerHTML = `<div class="human-field">${head}${field}</div><div class="hand-area"><div class="field-title"><span>${t('myHand')}</span><span>${t('cardCount',player.hand.length)}</span></div><div id="hand-cards" class="hand-cards">${cards || `<span class="hand-empty">${t('noHand')}</span>`}</div></div><div class="human-actions"><button id="skip" class="primary-button" ${canSkip ? '' : 'disabled'}>${t('skip')}</button><button id="cancel" class="cancel-button" ${selection && humanTurn() ? '' : 'disabled'}>${t('cancel')}</button><div class="skip-note">${t(humanTurn() && atLimit ? 'skipLimit' : humanTurn() ? 'once' : !player.active ? 'spectating' : 'waiting')}</div></div>`;
  $('hand-cards').scrollLeft = oldScroll;
}

function render() {
  const actions = legal();
  const selectedActions = selectionActions(actions);
  for (const player of state.players) renderPlayer(player, actions, selectedActions);
  $('round').textContent = t('round',Math.max(1,state.turn));
  $('order-panel').classList.toggle('reversed',state.reverse);
  $('order-label').textContent = t(state.reverse ? 'descending' : 'ascending');
  $('order-range').textContent = state.reverse ? '2 > 3 > … > A' : '2 < 3 < … < A';
  $('draw-count').textContent = state.deck.length;
  $('draw-pile').classList.toggle('empty', !state.deck.length);
  $('discard-count').textContent = state.discard.length;
  $('discard-pile').innerHTML = state.discard.length ? cardMarkup(state.discard.at(-1)) : '<span aria-hidden="true">◇</span>';
  $('removed-count').textContent = t('removed',state.removed.length);
  const limit = Math.max(0,R.activePlayers(state).length - 1);
  $('skip-count').textContent = `${state.skips}/${limit}`;
  $('skip-dots').innerHTML = Array.from({length:limit},(_,i)=>`<i class="skip-dot ${i < state.skips ? 'filled' : ''}"></i>`).join('');
  $('turn-text').textContent = state.ended ? t('ended') : state.current === 0 ? t('yourTurnPrompt') : t('otherTurn',playerName(state.current));
  let hint = t(state.ended ? 'restartHint' : busy ? 'settling' : 'chooseAction');
  if (!state.ended && !state.players[0].active) hint = t('spectatingHint');
  if (humanTurn() && selection?.type === 'hand') hint = t(selectedActions.length ? 'deployHint' : 'noDeploy');
  if (humanTurn() && selection?.type === 'field') hint = t(selectedActions.length ? 'attackHint' : 'noAttack');
  $('hint').textContent = hintOverride || hint;
  $('last-event').textContent = lastEvent();
}

function rect(element) { return element.getBoundingClientRect(); }

function fly(card, from, to, duration, options = {}) {
  const template = document.createElement('template');
  template.innerHTML = cardMarkup(card,'span','flying-card');
  const el = template.content.firstElementChild;
  Object.assign(el.style,{left:`${from.left}px`,top:`${from.top}px`,width:`${from.width}px`,height:`${from.height}px`});
  $('effect-layer').append(el);
  const dx = to.left + (to.width-from.width)/2 - from.left;
  const dy = to.top + (to.height-from.height)/2 - from.top;
  const scale = Math.min(to.width/from.width,to.height/from.height);
  const keys = [{transform:'translate(0,0) rotate(0deg)',opacity:1},
    {transform:`translate(${dx*.43}px,${dy*.43-24}px) rotate(${options.tilt || -10}deg)`,opacity:1,offset:.48},
    {transform:`translate(${dx}px,${dy}px) scale(${scale}) rotate(0deg)`,opacity:options.fade ? .15 : 1}];
  const animation = el.animate(keys,{duration:reducedMotion?1:duration,easing:'cubic-bezier(.18,.8,.3,1)',fill:'forwards'});
  return animation.finished.catch(()=>{}).finally(()=>el.remove());
}

function burst(at) {
  const el=document.createElement('div'); el.className='impact';
  el.style.left=`${at.left+at.width/2}px`;el.style.top=`${at.top+at.height/2}px`;
  $('effect-layer').append(el);setTimeout(()=>el.remove(),450);
}

async function animateAction(action, event, token) {
  if (action.type === 'skip') { await sleep(reducedMotion ? 10 : 270); return; }
  if (action.type === 'deploy') {
    const source = event.player === 0 ? document.querySelector(`[data-hand="${event.card.id}"]`) : $(`player-${event.player}`).querySelector('.mini-back');
    const from = rect(source || $(`player-${event.player}`).querySelector('.avatar'));
    const target = rect($(`slot-${event.player}-${action.slot}`));
    if (source) source.classList.add('source-hidden');
    await fly(event.card,from,target,440);
    return;
  }
  const source = $(`slot-${event.player}-${action.slot}`).querySelector('.card');
  const target = $(`slot-${action.target}-${action.targetSlot}`).querySelector('.card');
  const from = rect(source), to = rect(target), pile = rect($('discard-pile'));
  source.classList.add('source-hidden');
  await fly(event.card,from,to,300,{tilt:14});
  if (token!==generation) return;
  target.classList.add('source-hidden');
  burst(to);
  await Promise.all([fly(event.card,to,pile,360,{tilt:-24,fade:true}),fly(event.targetCard,to,pile,390,{tilt:24,fade:true})]);
}

async function showReverse(token) {
  $('reverse-message').textContent = t(state.reverse ? 'reverseToDescending' : 'reverseToAscending');
  $('reversal').hidden = false;
  await sleep(reducedMotion?550:1380);
  if (token===generation) $('reversal').hidden=true;
}

function showResult() {
  const won = state.winners.includes(0);
  $('result-icon').textContent = won ? '🏆' : '🎴';
  $('result-title').textContent = t(won ? (state.winners.length>1?'jointVictory':'victory') : 'ended');
  $('result-text').textContent = t('winners',state.winners.map(playerName).join(t('nameSeparator')),state.turn);
  if ($('help-dialog').open) $('help-dialog').close();
  if (!$('result-dialog').open) $('result-dialog').showModal();
}

async function execute(action, token) {
  if (token!==generation) return;
  busy=true;selection=null;hintOverride='';
  render();
  const event=R.applyAction(state,action);
  lastEvent=()=>action.type==='deploy'?t('deployed',playerName(event.player),cardName(event.card)):action.type==='attack'?t('attacked',playerName(event.player),cardName(event.card),playerName(action.target),cardName(event.targetCard))+(event.reversed?t('reversalSuffix'):''):t('passed',playerName(event.player));
  animating=true;
  await animateAction(action,event,token);
  if(token!==generation)return;
  animating=false;
  render();
  if(event.reversed)await showReverse(token);
  if(token!==generation)return;
  await sleep(reducedMotion?10:230);
  if(token===generation)await continueGame(token);
}

async function continueGame(token) {
  while(token===generation) {
    // 阅读教程时保留当前局面，等待弹窗关闭后再推进回合。
    while ($('help-dialog').open && token === generation) await sleep(80);
    if (token !== generation) return;
    if(state.ended){busy=false;render();showResult();return;}
    if(state.phase==='start') {
      const event=R.beginTurn(state);
      if(event.eliminated){lastEvent=()=>t('eliminatedEvent',playerName(event.player));render();await sleep(650);continue;}
      if(event.drawn)lastEvent=()=>event.player===0?t('youDrew',cardName(event.drawn)):t('otherDrew',playerName(event.player));
    }
    if(state.current===0){busy=false;hintOverride='';render();return;}
    busy=true;render();
    await sleep(reducedMotion?150:650);
    while ($('help-dialog').open && token === generation) await sleep(80);
    if(token!==generation)return;
    const action=R.chooseAI(R.observe(state),R.legalActions(state));
    await execute(action,token);
    return;
  }
}

function startGame() {
  generation++;
  const token=generation;
  $('effect-layer').replaceChildren();$('reversal').hidden=true;
  if($('result-dialog').open)$('result-dialog').close();
  if($('help-dialog').open)$('help-dialog').close();
  state=R.createGame();busy=true;animating=false;selection=null;hintOverride='';
  const firstPlayer=state.current;
  lastEvent=()=>t('dealt',playerName(firstPlayer));
  render();continueGame(token);
}

document.querySelector('.table-grid').addEventListener('click',event=>{
  if(!humanTurn())return;
  const button=event.target.closest('button');
  if(!button || button.disabled)return;
  const actions=legal();
  if(button.id==='skip'){const action=actions.find(a=>a.type==='skip');if(action)execute(action,generation);return;}
  if(button.id==='cancel'){selection=null;render();return;}
  if(button.dataset.hand!==undefined){const id=Number(button.dataset.hand);selection=selection?.type==='hand'&&selection.id===id?null:{type:'hand',id};render();return;}
  if(button.dataset.slot===undefined)return;
  const player=Number(button.dataset.player),slot=Number(button.dataset.slot);
  const action=selectionActions(actions).find(a=>a.type==='deploy'?player===0&&a.slot===slot:player===a.target&&slot===a.targetSlot);
  if(action){execute(action,generation);return;}
  if(player===0&&state.players[0].field[slot]){selection=selection?.type==='field'&&selection.slot===slot?null:{type:'field',slot};render();}
});
document.addEventListener('keydown',event=>{if(event.key==='Escape'&&!$('help-dialog').open&&humanTurn()&&selection){selection=null;render();}});
$('restart').addEventListener('click',startGame);
$('play-again').addEventListener('click',startGame);
$('close-result').addEventListener('click',()=>{$('result-dialog').close();});

function closeLanguageMenu() {
  $('language-options').hidden = true;
  $('language-toggle').setAttribute('aria-expanded','false');
}

$('language-toggle').addEventListener('click',()=>{
  const menu=$('language-options');
  menu.hidden=!menu.hidden;
  $('language-toggle').setAttribute('aria-expanded',String(!menu.hidden));
});
$('language-options').addEventListener('click',event=>{
  const button=event.target.closest('[data-language]');
  if(!button || !I.setLanguage(button.dataset.language))return;
  I.applyStatic(document);
  closeLanguageMenu();
  // 行动动画保留原牌区直到结算完成，防止切换语言中途重建动画目标。
  if(!animating)render();
  if(!$('reversal').hidden)$('reverse-message').textContent=t(state.reverse?'reverseToDescending':'reverseToAscending');
  if($('help-dialog').open)renderTutorial();
});
document.addEventListener('click',event=>{if(!event.target.closest('.language-control'))closeLanguageMenu();});
document.addEventListener('keydown',event=>{if(event.key==='Escape'&&!$('language-options').hidden){closeLanguageMenu();$('language-toggle').focus();}});
I.applyStatic(document);
startGame();
