(function (root) {
  'use strict';

  const suits = ['♠', '♣', '♥', '♦'];
  const ranks = ['2', '3', '4', '5', '6', '7', '8', '9', '10', 'J', 'Q', 'K', 'A'];
  const names = ['你', '栗栗', '豆豆'];

  function makeDeck() {
    const deck = suits.flatMap((suit, s) => ranks.map((rank, r) => ({
      id: s * 13 + r, suit, rank, value: r, color: s < 2 ? 'black' : 'red', joker: false
    })));
    return deck.concat([52, 53].map(id => ({id, suit: '★', rank: 'JOKER', value: -1, color: 'joker', joker: true})));
  }

  // 手牌展示固定使用正序，Joker 置于末尾，同点数按实体编号稳定排列。
  function sortHand(cards) {
    return [...cards].sort((a, b) => (a.joker ? 13 : a.value) - (b.joker ? 13 : b.value) || a.id - b.id);
  }

  function seededRandom(seed) {
    let value = seed >>> 0;
    return () => {
      value = (Math.imul(1664525, value) + 1013904223) >>> 0;
      return value / 4294967296;
    };
  }

  function createGame(seed = Date.now()) {
    const random = seededRandom(seed);
    const deck = makeDeck();
    for (let i = deck.length - 1; i > 0; i--) {
      const j = Math.floor(random() * (i + 1));
      [deck[i], deck[j]] = [deck[j], deck[i]];
    }
    const players = names.map((name, id) => ({id, name, hand: [], field: [null, null, null], active: true}));
    for (let i = 0; i < 5; i++) for (const player of players) player.hand.push(deck.pop());
    return {seed, players, deck, discard: [], removed: [], current: Math.floor(random() * 3), reverse: false,
      skips: 0, turn: 0, winners: [], ended: false, phase: 'start'};
  }

  function activePlayers(state) { return state.players.filter(player => player.active); }

  function canAttack(attacker, target, reverse) {
    if (!attacker || !target) return false;
    if (attacker.joker) return true;
    if (target.joker || attacker.color === target.color) return false;
    return reverse ? attacker.value <= target.value : attacker.value >= target.value;
  }

  function triggersReverse(attacker, target) {
    return (attacker.joker && target.joker) || (!attacker.joker && !target.joker && attacker.value === target.value);
  }

  function wouldDeadlock(state, playerId, card, slot) {
    const players = activePlayers(state).map(player => {
      if (player.id !== playerId) return {handCount: player.hand.length, field: player.field};
      const field = player.field.slice();
      field[slot] = card;
      return {handCount: player.hand.length - 1, field};
    });
    if (!players.every(player => player.handCount === 0 || player.field.every(Boolean))) return false;
    const cards = players.flatMap(player => player.field.filter(Boolean));
    return cards.length > 0 && !cards.some(c => c.joker) && cards.every(c => c.color === cards[0].color);
  }

  function legalActions(state) {
    if (state.ended || state.phase !== 'action') return [];
    const player = state.players[state.current];
    if (!player.active) return [];
    const actions = [];
    player.hand.forEach(card => player.field.forEach((placed, slot) => {
      if (!placed && !wouldDeadlock(state, player.id, card, slot)) actions.push({type: 'deploy', cardId: card.id, slot});
    }));
    player.field.forEach((card, slot) => {
      if (!card) return;
      for (const opponent of activePlayers(state)) {
        if (opponent.id === player.id) continue;
        opponent.field.forEach((target, targetSlot) => {
          if (canAttack(card, target, state.reverse)) actions.push({type: 'attack', slot, target: opponent.id, targetSlot});
        });
      }
    });
    if (state.skips < activePlayers(state).length - 1) actions.push({type: 'skip'});
    return actions;
  }

  function sameAction(a, b) {
    return a.type === b.type && (a.type === 'skip' || (a.type === 'deploy' ?
      a.cardId === b.cardId && a.slot === b.slot : a.slot === b.slot && a.target === b.target && a.targetSlot === b.targetSlot));
  }

  function finish(state, players) {
    state.winners = players.map(player => player.id);
    state.ended = true;
    state.phase = 'ended';
  }

  function advance(state) {
    do { state.current = (state.current + 1) % state.players.length; } while (!state.players[state.current].active);
    state.phase = 'start';
  }

  function beginTurn(state) {
    if (state.ended || state.phase !== 'start') throw new Error('当前不能开始回合');
    const player = state.players[state.current];
    state.turn++;
    const drawn = state.deck.pop() || null;
    if (drawn) player.hand.push(drawn);
    state.phase = 'action';
    if (legalActions(state).length) return {player: player.id, drawn, eliminated: false};

    // 无合法行动时，所有剩余牌移出游戏，按原方向继续轮转。
    state.removed.push(...player.hand, ...player.field.filter(Boolean));
    player.hand.length = 0;
    player.field.fill(null);
    player.active = false;
    state.skips = 0;
    const remaining = activePlayers(state);
    if (remaining.length === 1) finish(state, remaining);
    else advance(state);
    return {player: player.id, drawn, eliminated: true};
  }

  function applyAction(state, action) {
    if (!legalActions(state).some(legal => sameAction(legal, action))) throw new Error('非法行动');
    const player = state.players[state.current];
    const event = {type: action.type, player: player.id, reversed: false};
    if (action.type === 'deploy') {
      const index = player.hand.findIndex(card => card.id === action.cardId);
      event.card = player.hand.splice(index, 1)[0];
      player.field[action.slot] = event.card;
      state.skips = 0;
    } else if (action.type === 'attack') {
      const opponent = state.players[action.target];
      event.card = player.field[action.slot];
      event.targetCard = opponent.field[action.targetSlot];
      state.discard.push(event.card, event.targetCard);
      player.field[action.slot] = opponent.field[action.targetSlot] = null;
      event.reversed = triggersReverse(event.card, event.targetCard);
      if (event.reversed) state.reverse = !state.reverse;
      state.skips = 0;
    } else state.skips++;

    // 双牌同时离场后统一检查全部活跃玩家，允许共同胜利。
    const winners = activePlayers(state).filter(p => p.hand.length === 0 && p.field.every(card => !card));
    if (winners.length) finish(state, winners);
    else advance(state);
    return event;
  }

  function observe(state) {
    return {current: state.current, reverse: state.reverse, deckCount: state.deck.length,
      hand: state.players[state.current].hand.slice(), players: state.players.map(p => ({
        id: p.id, active: p.active, handCount: p.hand.length, field: p.field.slice()
      }))};
  }

  function chooseAI(view, actions, random = Math.random) {
    const own = view.players[view.current];
    const opponents = view.players.filter(p => p.active && p.id !== view.current);
    let best = null, bestScore = -Infinity;
    for (const action of actions) {
      let score = -9;
      if (action.type === 'attack') {
        const target = view.players[action.target];
        const targetCount = target.handCount + target.field.filter(Boolean).length;
        const ownCount = view.hand.length + own.field.filter(Boolean).length;
        score = 12 + own.field.filter(Boolean).length;
        if (view.deckCount === 0 && targetCount === 1 && ownCount > 1) score -= 35;
        if (view.deckCount === 0 && ownCount === 1) score += 50;
      } else if (action.type === 'deploy') {
        const card = view.hand.find(c => c.id === action.cardId);
        const targets = opponents.flatMap(p => p.field.filter(Boolean));
        score = 5 + targets.filter(t => canAttack(card, t, view.reverse)).length * 1.5;
        if (targets.some(t => canAttack(t, card, view.reverse))) score += 1.5;
        if (card.joker) score += 2;
      }
      score += random() * 4;
      if (score > bestScore) { best = action; bestScore = score; }
    }
    return best;
  }

  const api = {makeDeck, sortHand, seededRandom, createGame, activePlayers, canAttack, triggersReverse,
    wouldDeadlock, legalActions, sameAction, beginTurn, applyAction, observe, chooseAI};
  if (typeof module !== 'undefined' && module.exports) module.exports = api;
  else root.CardRules = api;
})(typeof globalThis !== 'undefined' ? globalThis : this);
