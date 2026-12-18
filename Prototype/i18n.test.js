'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const I = require('./i18n');
const R = require('./rules');

// 检查每个翻译键的三语内容和占位符，防止某种语言缺少动态参数。
for (const [key, row] of Object.entries(I.messages)) {
  assert.equal(row.length, I.languages.length, key);
  const placeholders = row[0].match(/\{\d+\}/g)?.sort() || [];
  for (const text of row) {
    assert.ok(text.trim(), key);
    assert.deepEqual(text.match(/\{\d+\}/g)?.sort() || [], placeholders, key);
  }
}

const source = fs.readFileSync(path.join(__dirname,'tutorial.js'),'utf8');
const elements = new Map();
const element = id => {
  if (!elements.has(id)) elements.set(id, { addEventListener() {} });
  return elements.get(id);
};
const context = vm.createContext({R, t:I.t, $:element,
  playerName:id=>I.t(['human','left','right'][id]),
  cardMarkup:card=>`<span>${card.rank}</span>`});
vm.runInContext(source, context);

// 为三种语言实际生成全部九页教程，验证标题、正文、图解和页码均能渲染。
for (const language of I.languages) {
  assert.equal(I.setLanguage(language), true);
  for (let page = 0; page < 9; page++) {
    vm.runInContext(`changeTutorialPage(${page})`, context);
    assert.equal(element('tutorial-title').textContent, I.t(`t${page+1}Title`));
    assert.ok(element('tutorial-intro').textContent);
    assert.ok(element('tutorial-illustration').innerHTML);
    assert.ok(element('tutorial-note').textContent);
    assert.equal(element('tutorial-count').textContent, `${page+1} / 9`);
  }
}

assert.equal(I.setLanguage('invalid'), false);
assert.equal(I.getLanguage(), 'ja');
console.log('三语界面文本及 27 页教程渲染测试通过。');
