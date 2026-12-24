// 将原型 CSS 与牌面结构交给 Chromium 渲染，逐项导出透明 PNG。
const fs = require('node:fs');
const path = require('node:path');
const { spawn } = require('node:child_process');
const os = require('node:os');

const output = path.resolve(__dirname, '../ThreePlayerReverseCards/Assets/Art/PrototypeExtracted');
const chrome = process.env.CHROME_PATH || 'C:/Program Files/Google/Chrome/Application/chrome.exe';
const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'reverse-art-'));
const browser = spawn(chrome, ['--headless=new','--disable-gpu','--no-first-run','--remote-debugging-port=0',`--user-data-dir=${profile}`,'about:blank'], {windowsHide:true,stdio:'ignore'});
const sleep = ms => new Promise(resolve => setTimeout(resolve,ms));
const css = fs.readFileSync(path.join(__dirname,'style.css'),'utf8');
const assets=[];
const add=(name,html,w,h,extra='')=>assets.push({name,html,w,h,extra});
for(const [suit,letter,color] of [['♠','spades','black'],['♣','clubs','black'],['♥','hearts','red'],['♦','diamonds','red']]){
  for(const rank of ['2','3','4','5','6','7','8','9','10','J','Q','K','A']){
    const corner=`${rank}<small>${suit}</small>`;
    add(`Cards/${letter}_${rank}`,`<span class="card ${color}"><span class="corner">${corner}</span><span class="pip">${suit}</span><span class="corner bottom">${corner}</span></span>`,96,132);
  }
  add(`Symbols/${letter}`,`<span class="card ${color}" style="background:transparent;border:0;box-shadow:none"><span class="pip">${suit}</span></span>`,96,96,'.card:after{display:none}');
}
add('Cards/joker','<span class="card joker"><span class="corner">JOKER</span><span class="pip">✦</span><span class="corner bottom">JOKER</span></span>',96,132);
add('Cards/back','<span class="card back"><span class="pip">✦</span></span>',96,132);
add('Cards/mini_back','<span class="mini-back" style="display:block;margin:0"></span>',36,44);
add('Symbols/joker','<span class="card joker" style="background:transparent;border:0;box-shadow:none"><span class="pip">✦</span></span>',96,96,'.card:after{display:none}');
for(const [name,emoji,cls] of [['cat','🐱','human'],['fox','🦊','left-player'],['bear','🐻','right-player']]) add(`Avatars/${name}`,`<div class="${cls}" style="display:block;background:none;padding:0"><div class="avatar">${emoji}</div></div>`,75,75);
add('UI/brand','<div class="brand-mark">♠<span>♥</span></div>',90,90);
add('UI/globe','<span class="globe-icon" style="color:#fff1d3"></span>',48,48);
add('UI/slot_empty','<div class="slot empty">+</div>',96,132);
add('UI/slot_deploy','<div class="slot deploy-target">+</div>',120,156);
add('UI/slot_attack','<div class="slot attack-target"></div>',120,156);
add('UI/slot_selected','<div class="slot selected"></div>',120,156);
add('UI/button_plain','<span class="plain-button" style="display:block;width:140px;height:48px"></span>',160,68);
add('UI/button_primary','<span class="primary-button" style="display:block;width:140px;height:48px"></span>',160,68);
add('UI/button_disabled','<button class="primary-button" disabled style="width:140px;height:48px"></button>',160,68);
add('UI/player_panel','<div class="player-panel" style="width:300px;height:188px"></div>',330,218);
add('UI/player_active','<div class="player-panel active" style="width:300px;height:188px"></div>',340,228);
add('UI/order_normal','<div class="order-panel" style="width:330px;height:64px"></div>',350,84);
add('UI/order_reversed','<div class="order-panel reversed" style="width:330px;height:64px"></div>',350,84);
add('UI/turn_tag','<span class="turn-tag" style="display:block;width:88px;height:30px"></span>',108,50);
add('UI/skip_dot','<i class="skip-dot"></i>',26,26);
add('UI/skip_dot_filled','<i class="skip-dot filled"></i>',26,26);
add('UI/legend_deploy','<i class="legend-line green"></i>',36,26);
add('UI/legend_attack','<i class="legend-line orange"></i>',36,26);
add('UI/dialog','<div class="game-dialog" style="width:400px;height:260px"></div>',430,290);
add('UI/discard_empty','<div class="pile discard-pile">◇</div>',96,132);
add('UI/impact','<div class="impact" style="position:static;transform:none;animation:none"></div>',150,150);
add('Backgrounds/table','<div class="table" style="width:760px;height:460px;min-height:0;flex:none"><div class="table-decoration"><span>♠</span><span>♥</span><span>♣</span><span>♦</span></div></div>',800,500);
add('Backgrounds/shell','<div style="width:800px;height:450px;background:#201b39 radial-gradient(ellipse at 50% 0,#50416c 0%,#261e43 52%,#1b1930 100%)"></div>',800,450);

async function main(){
  let port;
  for(let i=0;i<100;i++){try{port=fs.readFileSync(path.join(profile,'DevToolsActivePort'),'utf8').split('\n')[0];break;}catch{await sleep(100);}}
  if(!port)throw Error('Chromium did not start');
  const list=await (await fetch(`http://127.0.0.1:${port}/json/list`)).json();
  const ws=new WebSocket(list.find(x=>x.type==='page').webSocketDebuggerUrl);
  await new Promise((resolve,reject)=>{ws.addEventListener('open',resolve,{once:true});ws.addEventListener('error',reject,{once:true});});
  let id=0; const pending=new Map();
  ws.addEventListener('message',event=>{const msg=JSON.parse(event.data);if(!msg.id)return;const p=pending.get(msg.id);if(!p)return;pending.delete(msg.id);msg.error?p.reject(Error(msg.error.message)):p.resolve(msg.result);});
  const call=(method,params={})=>new Promise((resolve,reject)=>{const next=++id;pending.set(next,{resolve,reject});ws.send(JSON.stringify({id:next,method,params}));});
  await call('Page.enable');
  await call('Emulation.setDeviceMetricsOverride',{width:1920,height:1080,deviceScaleFactor:2,mobile:false});
  await call('Emulation.setDefaultBackgroundColorOverride',{color:{r:0,g:0,b:0,a:0}});
  const manifest=[];
  for(const a of assets){
    const filename=path.join(output,a.name+'.png');
    // 保留已接入的第三方牌面和卡背，避免重新导出界面时覆盖授权素材。
    if(/^Cards\/(spades|clubs|hearts|diamonds)_/.test(a.name)||a.name==='Cards/back'||a.name==='Cards/mini_back'){
      const png=fs.readFileSync(filename);
      manifest.push({file:a.name+'.png',width:png.readUInt32BE(16),height:png.readUInt32BE(20)});
      continue;
    }
    const markup=`<!doctype html><meta charset="utf-8"><style>${css}\nhtml,body{margin:0;background:transparent!important;min-height:0}*{animation:none!important;transition:none!important}#capture{width:${a.w}px;height:${a.h}px;display:flex;align-items:center;justify-content:center;position:relative;overflow:hidden;--card-w:82px;--card-h:114px}${a.extra}</style><div id="capture">${a.html}</div>`;
    await call('Runtime.evaluate',{expression:`document.open();document.write(${JSON.stringify(markup)});document.close();`,awaitPromise:true});
    await call('Runtime.evaluate',{expression:'document.fonts.ready.then(()=>new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(r))))',awaitPromise:true});
    const result=await call('Page.captureScreenshot',{format:'png',captureBeyondViewport:true,clip:{x:0,y:0,width:a.w,height:a.h,scale:1}});
    fs.mkdirSync(path.dirname(filename),{recursive:true});fs.writeFileSync(filename,Buffer.from(result.data,'base64'));
    manifest.push({file:a.name+'.png',width:a.w*2,height:a.h*2});
  }
  fs.writeFileSync(path.join(output,'manifest.json'),JSON.stringify(manifest,null,2)+'\n');
  console.log(`${manifest.length} PNG files exported`);ws.close();
}
main().catch(error=>{console.error(error.message);process.exitCode=1;}).finally(()=>{browser.kill();});
