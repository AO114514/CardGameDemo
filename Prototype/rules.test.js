'use strict';
const assert = require('node:assert/strict');
const R = require('./rules');
const deck = R.makeDeck();
const card = id => deck[id];

{
  const hand = [card(53), card(12), card(26), card(0), card(7), card(52), card(13)];
  const original = hand.map(c => c.id);
  assert.deepEqual(R.sortHand(hand).map(c => c.id), [0,13,26,7,12,52,53]);
  assert.deepEqual(hand.map(c => c.id), original);
  const state = R.createGame(42);
  const before = R.sortHand(state.players[0].hand).map(c => c.id);
  state.reverse = true;
  assert.deepEqual(R.sortHand(state.players[0].hand).map(c => c.id), before);
}

function fixture() {
  const state = R.createGame(1);
  state.deck = []; state.discard = []; state.removed = [];
  state.players.forEach(p => { p.hand = []; p.field = [null, null, null]; });
  state.current = 0; state.phase = 'action';
  return state;
}

assert.equal(deck.length, 54);
assert.equal(new Set(deck.map(c => c.id)).size, 54);
assert.deepEqual(R.createGame(13), R.createGame(13));
assert.equal(R.createGame(13).deck.length, 39);
for (const a of deck) for (const b of deck) for (const reverse of [false, true]) {
  const expected = a.joker || (!b.joker && a.color !== b.color && (reverse ? a.value <= b.value : a.value >= b.value));
  assert.equal(R.canAttack(a, b, reverse), expected);
}

{
  const s = fixture();
  s.players[0].field[0] = card(0); s.players[1].field[0] = card(26); s.players[2].hand = [card(1)];
  const e = R.applyAction(s, {type:'attack', slot:0, target:1, targetSlot:0});
  assert.equal(e.reversed, true); assert.equal(s.reverse, true);
  assert.deepEqual(s.winners, [0,1]); assert.equal(s.ended, true);
  assert.equal(R.legalActions(s).length, 0);
}
{
  const s = fixture();
  s.players[0].field[0] = card(52); s.players[1].field[0] = card(53); s.players[2].hand = [card(1)];
  assert.equal(R.applyAction(s, {type:'attack', slot:0, target:1, targetSlot:0}).reversed, true);
}
{
  const s = fixture();
  s.players[0].hand = [card(0), card(26)];
  s.players[0].field = [card(1), card(2), null];
  s.players[1].field = [card(3), card(4), card(5)];
  s.players[2].field = [card(6), card(7), card(8)];
  const snapshot = JSON.stringify(s);
  assert.equal(R.wouldDeadlock(s, 0, card(0), 2), true);
  assert.equal(R.wouldDeadlock(s, 0, card(26), 2), false);
  assert.throws(() => R.applyAction(s, {type:'deploy', cardId:0, slot:2}));
  assert.equal(JSON.stringify(s), snapshot);
  s.players[1].field[0] = card(52);
  assert.equal(R.wouldDeadlock(s, 0, card(0), 2), false);
}
{
  const s = fixture();
  s.players.forEach((p, i) => { p.field = [card(i*3),card(i*3+1),card(i*3+2)]; });
  s.skips = 2; s.phase = 'start';
  const result = R.beginTurn(s);
  assert.equal(result.eliminated, true); assert.equal(s.skips, 0); assert.equal(s.removed.length, 3);
  assert.equal(s.current, 1);
  R.beginTurn(s); R.applyAction(s, {type:'skip'}); assert.equal(s.skips, 1);
  R.beginTurn(s); assert.equal(s.ended, true); assert.deepEqual(s.winners, [1]);
}
{
  const s = fixture();
  s.players[0].hand = [card(0), card(1)];
  s.players[1].hand = [card(2)];
  s.players[2].hand = [card(3)];
  s.skips = 2;
  const legal = R.legalActions(s);
  assert.ok(legal.some(a => a.type === 'deploy'));
  assert.ok(!legal.some(a => a.type === 'skip'));
  assert.throws(() => R.applyAction(s,{type:'skip'}));
  R.applyAction(s,legal.find(a=>a.type==='deploy'));
  assert.equal(s.skips,0);
}

function verify(s) {
  const cards = [...s.deck, ...s.discard, ...s.removed, ...s.players.flatMap(p => [...p.hand,...p.field.filter(Boolean)])];
  assert.equal(cards.length, 54); assert.equal(new Set(cards.map(c => c.id)).size, 54);
  if (s.deck.length) for (const p of R.activePlayers(s)) assert.ok(p.hand.length >= 5);
  if (!s.ended) assert.equal(s.players[s.current].active, true);
}

let maxTurns = 0;
for (let seed = 0; seed < 3000; seed++) {
  const s = R.createGame(seed); const random = R.seededRandom(seed + 912);
  while (!s.ended && s.turn < 500) {
    R.beginTurn(s); verify(s);
    if (s.phase !== 'action') continue;
    const legal = R.legalActions(s);
    const action = seed % 2 ? R.chooseAI(R.observe(s), legal, random) : legal[Math.floor(random()*legal.length)];
    R.applyAction(s, action); verify(s);
  }
  assert.ok(s.ended, `未结束：种子 ${seed}`);
  maxTurns = Math.max(maxTurns, s.turn);
}
console.log(`规则测试通过：3000 局模拟全部结束（最多 ${maxTurns} 回合），每步保持 54 张牌唯一性。`);
