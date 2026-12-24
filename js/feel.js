// ======================================================================
// feel.js - Katamari-style "feel" layer for DEEPMAW (self-contained: owns its DOM container #feel and its CSS).
//
//  1. layered milestone feedback: every size tier is a cheap beat (short sound + small camera kick, no text); a text
//     toast only about every 3rd tier; evolutions get one banner; ability toasts are queued (min 4 s apart, upgrades merged);
//     a sliding-window cap keeps the interruptive text events per minute bounded
//  2. camera: pull-back kick (spring) on tier / evolution / showdown, steady zoom rate limit, framing constants,
//     prefers-reduced-motion
//  3. size legibility: size multiple, real-world comparison, then-vs-now at evolutions, growth summary for the end screen
//  4. pickup feel: combo counter, pitch ladder, milestone bursts, haptics
//  5. digest meter  6. showdown chip + opening banner  7. "chapter complete" banner in sandbox free play
//  8. size read-out never drops abruptly on a hit (fast up, slow down)
//
// Everything is switchable through FLAGS (one boolean per feature). The game reaches this module only through
// `hud.feel` (see ui.js) with optional chaining, so the game still runs if the module or a hook is absent.
// Time base is game time (g.elapsed), never wall clock, so headless g.step() runs behave like real play.
// ======================================================================
import * as MON from './monster.js';
import { clamp, massToR, fmtSize, fmtTime, SIZE, skR, skU } from './util.js';
import { UNITS, fmtImpLen } from './units.js';   /* the Units setting */

export const FLAGS = {
  cadence: true,    // 1. layered milestone feedback + toast director (queue, merge, rate cap)
  kick: true,       // 2a. camera pull-back kick on tier / evolution / showdown / swallow
  zoomLimit: true,  // 2b. cap the steady camera zoom rate
  framing: true,    // 2c. camera distance TUNE.frameA * R + TUNE.frameB instead of 4.8 R + 5.5
  size: true,       // 3. multiple of start size, real-world comparison, then-vs-now, end-screen growth line
  combo: true,      // 4. pickup combo counter, pitch ladder, milestone bursts
  digest: true,     // 5. digest meter
  showdown: true,   // 6. showdown chip + banner
  chapter: true,    // 7. chapter-complete banner in sandbox free play
  haptics: true,    // window.dmHaptic?.(ms) pulses
};

export const TUNE = {
  frameA: 6.0, frameB: 5.0,            // camera distance = frameA * R + frameB (old game: 4.8, 5.5)
  zoomRate: 0.03, catchFrom: 0.10, catchK: 0.6, // steady zoom <= 3 %/s; if the camera lags by more than 10 % it may catch up faster
  kickTier: 0.04, kickEvolve: 0.09, kickShow: 0.07, kickSwallow: 0.05, kickChapter: 0.035,
  beatGap: 2.5,                        // min seconds between two tier beats (sound + kick)
  textEvery: 3,                        // text toast about every Nth tier
  abilityGap: 4.0,                     // min seconds between ability toasts
  infoGap: 6.0,                        // min seconds between low-priority info toasts (tower devoured, rival evolves)
  bannerGap: 10.0,                     // min seconds between low-priority banners (structural collapse)
  capAbility: 8, capText: 7, capInfo: 6, // sliding 60 s window: ability toasts are held at 8 shown, 'YOU GROW' text waits at 7, low-priority info is dropped at 6 (evolution / swallow / showdown are never capped)
  abilityAfterBanner: 2.2,             // ability toasts wait this long after an evolution banner
  toastLife: 3.0, bannerLife: 2.6,
  comboWin: 1.5, comboMin: Infinity, comboMilestones: [],   // the pickup counter and its milestone chords gave way to the feeding frenzy (js/combo.js); the pickup pitch ladder stays
  chainWin: 4.0, chainAt: [3, 7, 14, 24, 38, 60],   // rampage chain: weighted destruction events inside a 4 s window; the label steps up at these totals
  mouthful: 0.75, feast: 0.92,                    // a pickup this big relative to the widest thing the mouth takes gets the heavy treatment (kick, ring, label; feast: + hit-stop)
  flashGap: 1.4, popGap: 0.45,                      // min seconds between two impact frames / two label pops
  pickupGap: 0.22,                     // min seconds between pickup blips (<= ~4.5 extra voices/s)
  digestOn: 1.15, digestOff: 1.08,
  rdFall: 0.35,                        // read-out falls with this rate constant (1/s); rises instantly
  chapterDelay: 5.0,
};

// camera kick spring: damped (zeta .72, w 8 rad/s), peak ~0.14 s, settled (< 0.5 % of the arm distance) in ~0.5 s
const K_ZETA = 0.72, K_W = 8.0, K_S = K_ZETA * K_W, K_WD = K_W * Math.sqrt(1 - K_ZETA * K_ZETA);
const K_PEAK = (() => { const t = Math.atan2(K_WD, K_S) / K_WD; return Math.exp(-K_S * t) * Math.sin(K_WD * t) / K_WD; })(); // peak of the unit-impulse response
const PENT = [0, 2, 4, 7, 9];
const CHAIN = ['SMASH!', 'WRECKING SPREE', 'RAMPAGE!', 'DEVASTATION!', 'CATACLYSM!', 'EXTINCTION EVENT'];
// real-world references by height (m): [height, name]
const REFS = [[0.03, 'a ladybird'], [0.1, 'a mouse'], [0.25, 'a cat'], [0.6, 'a toddler'], [1.7, 'a person'], [3, 'a bus'], [8, 'a house'], [15, 'a tree'], [30, 'a church'], [60, 'a ship'], [100, 'a radio tower'], [200, 'a big ship'], [330, 'the Eiffel Tower']];
const len0 = (m) => (UNITS.imperial ? fmtImpLen(m) : m < 0.01 ? Math.max(1, Math.round(m * 1000)) + ' mm' : m < 1 ? Math.round(m * 100) + ' cm' : m < 10 ? m.toFixed(1) + ' m' : m < 1000 ? Math.round(m) + ' m' : (m / 1000).toFixed(2) + ' km');
const len = (m) => (SIZE.h && SIZE.fmt ? SIZE.fmt(m) : len0(m)); // ---- SCALE ---- tier worlds show displayed sizes (km / AU / light-years)
const titleCase = (s) => s.toLowerCase().replace(/(^|\s)([a-z])/g, (a, b, c) => b + c.toUpperCase()).replace(/\b(Ii|Iii)\b/g, (x) => x.toUpperCase());
const $ = (id) => document.getElementById(id);

function compare(H) {
  let r = null; for (const x of REFS) { if (x[0] <= H * 1.0001) r = x; else break; }
  if (!r) return 'Smaller than a ladybird';
  const q = H / r[0];
  if (q < 1.15) return 'As big as ' + r[1];
  if (q < 1.6) return 'Bigger than ' + r[1];
  return (q >= 10 ? Math.round(q) : Math.round(q * 2) / 2) + '× ' + r[1];
}

const CSS = `
#feel{position:fixed;inset:0;z-index:21;pointer-events:none;overflow:hidden}
body:not(.playing) #feel{display:none}
#f-band{position:absolute;left:50%;top:132px;transform:translateX(-50%);width:min(94vw,760px);display:flex;flex-direction:column;align-items:center;gap:8px;text-align:center}
.f-chip{display:none;font-family:var(--disp,'Bungee',sans-serif);font-size:clamp(11px,1.4vw,15px);letter-spacing:.14em;padding:4px 14px;border-radius:999px;border:1px solid rgba(255,138,74,.55);background:rgba(40,14,8,.62);color:#ffb07a;text-shadow:0 0 12px rgba(255,120,40,.55);white-space:nowrap}
.f-chip.on{display:block}
.f-ban{opacity:0;display:none;text-shadow:0 3px 14px rgba(0,0,0,.85)}
.f-ban.on{display:block}
.f-ban .t1{font-family:var(--disp,'Bungee',sans-serif);font-size:clamp(20px,3.3vw,38px);letter-spacing:.12em;color:#ffb070;text-shadow:0 0 22px rgba(255,120,40,.75),0 3px 14px rgba(0,0,0,.85)}
.f-ban .t2,.f-toast .t2{display:inline-block;padding:1px 12px;border-radius:999px;background:rgba(4,14,26,.4)}
.f-ban .t2{font-family:var(--ui,'Rajdhani',sans-serif);font-size:clamp(14px,1.9vw,22px);color:#e8f6ff;margin-top:3px;letter-spacing:.04em;text-shadow:0 1px 3px #000,0 2px 12px rgba(0,0,0,.9)}
.f-ban.evolve .t1{color:#fff;text-shadow:0 0 26px var(--acc,#38f0ff),0 3px 14px rgba(0,0,0,.85)}
.f-ban.show .t1{color:#ff9a6a}
.f-ban.quiet .t1{font-size:clamp(16px,2.4vw,28px);color:#bfeaf5;text-shadow:0 0 18px rgba(120,230,255,.5),0 3px 12px rgba(0,0,0,.85)}
.f-ban.a1{animation:f-ban1 var(--bl,2.6s) both}.f-ban.a2{animation:f-ban2 var(--bl,2.6s) both}
@keyframes f-ban1{0%{opacity:0;transform:scale(1.35)}10%{opacity:1;transform:scale(1)}82%{opacity:1}100%{opacity:0}}
@keyframes f-ban2{0%{opacity:0;transform:scale(1.35)}10%{opacity:1;transform:scale(1)}82%{opacity:1}100%{opacity:0}}
.f-toasts{display:flex;flex-direction:column;align-items:center;gap:6px;width:100%}
.f-toast{text-align:center;animation:f-tin .35s cubic-bezier(.2,1.4,.4,1);transition:opacity .5s,transform .5s;text-shadow:0 3px 14px rgba(0,0,0,.85)}
.f-toast.out{opacity:0;transform:translateY(-12px)}
.f-toast .t1{font-family:var(--disp,'Bungee',sans-serif);font-size:clamp(18px,2.8vw,32px);letter-spacing:.06em;color:#fff}
.f-toast .t2{font-family:var(--ui,'Rajdhani',sans-serif);font-size:clamp(13px,1.7vw,19px);color:#e1f3fb;margin-top:1px;text-shadow:0 1px 3px #000,0 2px 12px rgba(0,0,0,.9)}
.f-toast.ability .t1{color:var(--acc,#38f0ff);text-shadow:0 0 24px var(--acc,#38f0ff)}
.f-toast.tier .t1{color:#ffe27a;text-shadow:0 0 22px rgba(255,200,60,.65)}
.f-toast.swallow .t1{color:#ff6a5a;text-shadow:0 0 28px rgba(255,80,60,.8)}
@keyframes f-tin{from{transform:scale(.7);opacity:0}}
#f-combo{position:absolute;left:calc(env(safe-area-inset-left,0px) + max(16px,2vw));top:34%;display:flex;align-items:baseline;gap:8px;opacity:0;transition:opacity .3s;text-shadow:0 2px 8px #000,0 0 14px rgba(0,0,0,.7);white-space:nowrap}
#f-combo.on{opacity:1}
#f-combo b{font-family:var(--disp,'Bungee',sans-serif);font-weight:400;font-size:clamp(22px,3.1vw,40px);color:#ffe27a;letter-spacing:.04em}
#f-combo i{font-style:normal;font-family:var(--ui,'Rajdhani',sans-serif);font-size:clamp(11px,1.3vw,14px);letter-spacing:.2em;color:#cfeaf5}
#f-combo.big b{color:#ffb070;text-shadow:0 0 18px rgba(255,150,60,.8)}
#f-combo.p1 b{animation:f-pop1 .22s}#f-combo.p2 b{animation:f-pop2 .22s}
@keyframes f-pop1{from{transform:scale(1.35)}}@keyframes f-pop2{from{transform:scale(1.35)}}
#f-chain{position:absolute;left:calc(env(safe-area-inset-left,0px) + max(16px,2vw));top:calc(34% + 3.4em + 18px);opacity:0;transition:opacity .3s;white-space:nowrap;padding:5px 13px 7px 11px;border-radius:8px;background:rgba(10,7,5,.8);border:1px solid rgba(255,150,80,.4);border-left:4px solid #ff7a3a;box-shadow:0 3px 10px rgba(0,0,0,.45);text-shadow:0 1px 0 #000,0 2px 6px #000}
#f-chain.on{opacity:1}
#f-chain b{display:inline-block;font-family:var(--disp,'Bungee',sans-serif);font-weight:900;font-size:clamp(13px,1.7vw,21px);letter-spacing:.08em;color:#ffb26e}
#f-chain i{font-style:normal;font-family:var(--ui,'Rajdhani',sans-serif);font-weight:800;font-size:clamp(13px,1.6vw,19px);color:#fff3dc;margin-left:.5em}
#f-chain s{display:block;text-decoration:none;height:3px;margin-top:4px;width:100%;min-width:90px;border-radius:2px;background:rgba(255,255,255,.14);overflow:hidden}
#f-chain s u{display:block;text-decoration:none;height:100%;width:100%;border-radius:2px;background:linear-gradient(90deg,#ff5a2a,#ffc060);transform-origin:0 50%}
#f-chain.t3 b,#f-chain.t4 b,#f-chain.t5 b{color:#ff8a4a;text-shadow:0 0 14px rgba(255,90,30,.8),0 1px 0 #000}
#f-chain.up{animation:f-chup .5s cubic-bezier(.2,1.5,.4,1)}@keyframes f-chup{0%{transform:scale(1.5);border-color:#fff;box-shadow:0 0 26px rgba(255,150,60,.95)}100%{transform:scale(1)}}#f-chain{transform-origin:0 50%}
#f-chain.p1 b{animation:f-pop1 .22s}#f-chain.p2 b{animation:f-pop2 .22s}
.f-pop{position:relative;margin-top:4px;white-space:nowrap;opacity:0;pointer-events:none;font-family:var(--disp,'Bungee',sans-serif);font-weight:900;letter-spacing:.07em;will-change:transform,opacity}
.f-pop.eat{color:#fff1cf;text-shadow:0 2px 0 #6a2a0a,0 0 18px rgba(255,150,50,.75),0 4px 12px rgba(0,0,0,.85)}
.f-pop.hit{color:#ffb27a;text-shadow:0 2px 0 #5a1208,0 0 22px rgba(255,80,30,.85),0 4px 12px rgba(0,0,0,.85)}
.f-pop.s1{font-size:clamp(12px,1.6vw,18px)}.f-pop.s2{font-size:clamp(15px,2.1vw,25px)}.f-pop.s3{font-size:clamp(19px,2.9vw,36px)}
.f-pop.a1{animation:f-pp1 1s both}.f-pop.a2{animation:f-pp2 1s both}
@keyframes f-pp1{0%{opacity:0;transform:scale(.4) rotate(var(--pr,0deg))}11%{opacity:1;transform:scale(1.16) rotate(var(--pr,0deg))}24%{transform:scale(1) rotate(var(--pr,0deg))}68%{opacity:1}100%{opacity:0;transform:translateY(-6px) scale(.96) rotate(var(--pr,0deg))}}
@keyframes f-pp2{0%{opacity:0;transform:scale(.4) rotate(var(--pr,0deg))}11%{opacity:1;transform:scale(1.16) rotate(var(--pr,0deg))}24%{transform:scale(1) rotate(var(--pr,0deg))}68%{opacity:1}100%{opacity:0;transform:translateY(-6px) scale(.96) rotate(var(--pr,0deg))}}
#f-flash{position:absolute;inset:0;opacity:0;background:radial-gradient(ellipse at 50% 55%,rgba(255,244,220,0) 38%,rgba(255,232,196,.5) 100%)}
#f-flash.a1{animation:f-fl1 .24s ease-out}#f-flash.a2{animation:f-fl2 .24s ease-out}
@keyframes f-fl1{0%{opacity:.55}100%{opacity:0}}@keyframes f-fl2{0%{opacity:.55}100%{opacity:0}}
#h-height.f-p1{animation:f-hp1 .5s}#h-height.f-p2{animation:f-hp2 .5s}
@keyframes f-hp1{30%{transform:scale(1.07);text-shadow:0 0 26px var(--acc,#38f0ff)}}@keyframes f-hp2{30%{transform:scale(1.07);text-shadow:0 0 26px var(--acc,#38f0ff)}}
#h-height{transform-origin:0 60%}
#h-height .f-mult{font-size:max(.42em,11px);margin-left:.45em;color:var(--acc,#38f0ff);font-weight:700;letter-spacing:.02em;text-shadow:none;white-space:nowrap}
#f-cmp{font-size:12px;color:#9fc9d8;margin:-3px 0 6px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;letter-spacing:.02em}
#f-dig{position:absolute;left:0;right:0;top:calc(100% + 4px);padding:3px 8px 5px;border-radius:8px;background:rgba(5,16,26,.66);border:1px solid rgba(255,190,90,.35);opacity:0;transition:opacity .35s;pointer-events:none}
#f-dig.on{opacity:1}
#f-dig u{display:block;text-decoration:none;font-size:10px;letter-spacing:.16em;text-transform:uppercase;color:#ffcf8a;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
#f-dig s{display:block;height:4px;margin-top:3px;border-radius:3px;background:rgba(255,255,255,.12);overflow:hidden;text-decoration:none}
#f-dig s i{display:block;height:100%;width:0;border-radius:3px;background:repeating-linear-gradient(115deg,#ffb050 0 8px,#ffd890 8px 16px);background-size:32px 100%;box-shadow:0 0 10px rgba(255,170,70,.8);animation:f-shim 1.1s linear infinite;transition:width .3s}
@keyframes f-shim{to{background-position:32px 0}}
#e-stats .f-grow{grid-column:1/3;flex-direction:row;justify-content:center;text-align:center}
#e-stats .f-grow b{color:#ffe27a;font-size:20px}
@media (pointer:coarse){
  #f-band{gap:4px}
  .f-ban .t1{font-size:clamp(16px,3.2vw,26px)}.f-toast .t1{font-size:clamp(15px,2.6vw,22px)}
  #f-cmp{font-size:11px;margin:-2px 0 4px}
  #f-dig u{letter-spacing:.05em;font-size:9px}
  #f-combo b{font-size:clamp(24px,6.5vw,34px)}
  .f-pop.s3{font-size:clamp(17px,4.2vw,28px)}.f-pop.s2{font-size:clamp(14px,3.3vw,21px)}
}
@media (max-width:520px) and (orientation:portrait){
  #e-stats{grid-template-columns:1fr;gap:2px}
  #e-stats .ab,#e-stats .f-grow,#e-stats .sc{grid-column:1}
  #f-chain{top:calc(55% + 3.4em + 18px)}
  #f-combo{top:55%} /* the full-width band (chip + banner + 2 toasts) reaches ~48 % of a 320x568 screen: keep the counter below it */
}
@media (pointer:coarse) and (orientation:landscape){
  #f-band{width:min(62vw,520px)}
  #e-stats div{padding:2px 0;font-size:15px}
}
@media (prefers-reduced-motion:reduce){
  .f-ban.a1,.f-ban.a2{animation-duration:.01s!important;animation-name:f-ban-rm!important}
  @keyframes f-ban-rm{from{opacity:1}to{opacity:1}}
  .f-toast,#f-combo.p1 b,#f-combo.p2 b,#h-height.f-p1,#h-height.f-p2{animation:none!important}
  #f-dig s i{animation:none!important}
  #f-flash{display:none!important}#f-chain.p1 b,#f-chain.p2 b,#f-chain.up{animation:none!important}
  .f-pop.a1,.f-pop.a2{animation-name:f-pp-rm!important}
  @keyframes f-pp-rm{0%{opacity:0}10%{opacity:1}75%{opacity:1}100%{opacity:0}}
}
`;

class Feel {
  constructor() {
    this.logOn = false; this.log = []; this.dom = false;
    this.g = null; this.P = null; this.t = 0; this.slow = 0; this.layoutT = 0;
    this.sysCalm = false; this.wantCalm = false; this.shakeSet = 1; try { const mq = window.matchMedia('(prefers-reduced-motion: reduce)'); this.sysCalm = mq.matches; (mq.addEventListener ? mq.addEventListener('change', (e) => { this.sysCalm = e.matches; this.setMotion(this.wantCalm, this.shakeSet); }) : 0); } catch (e) {} this.reduced = this.sysCalm;
    this.kx = 0; this.kv = 0; this.kickMul = 1; this.shakeMul = this.reduced ? 0.35 : 1;
    this.win = new Float64Array(24); this.winI = 0;
    this.pend = new Map(); this.abilQ = []; this.live = []; this.pop = 0;
    this.reset(null);
  }

  // ---------------------------------------------------------------- session
  reset(g) {
    this.g = g; this.P = g ? g.player : null; this.t = 0; this.slow = 0;
    if (g && g.fx && !g.fx._feelShake && g.fx.addShake) { g.fx._feelShake = true; const o = g.fx.addShake.bind(g.fx), F = this; g.fx.addShake = (a) => o(a * F.shakeMul); } // prefers-reduced-motion: screen shake at 35 % (wraps the source, so the camera shake line stays untouched)
    this.kx = 0; this.kv = 0; this.kickMul = 1; this.cdInit = false; this.cdAuto = 10; this.cdMul = 1;
    this.tierN = 0; this.lastTextTier = 0; this.lastBeatT = -99; this.lastEvolveT = -99; this.pend.clear(); this.abilQ.length = 0; this.nextAbilT = 0; this.infoT = -99; this.bannerT = -99; this.win.fill(-999);
    this.c = 0; this.cLast = -99; this.cDirty = false; this.cShown = -1; this.pickT = -99; this.chunkT = -99; this.msT = -99;
    this.d = 0; this.dLast = -99; this.dTier = -1; this.dTxt = ''; this.dOn = false; this.dBest = 0; this.popT = -99; this.popI = 0; this.flashT = -99; this.stopT = -99; this.chompT = -99; this.nibT = -99;
    const P = this.P; this.Rd = P ? P.R : 1; this.startR = P ? massToR(P.startMass) : 1.1; this.prevH = 2.3 * this.startR;
    this.maxSize = 0; this.maxName = ''; this.maxKind = ''; this.runStartH = this.refH = SIZE.h ? SIZE.h(this.startR) : 2.3 * this.startR; /* refH: the height the size multiple counts from */ // ---- SCALE ----
    this.dgOn = false; this.dgTxt = ''; this.dgW = -1;
    this.sdOpened = false; this.sdChip = ''; this.sdCheck = 0; this.sdTotal = 0;
    this.chapterT = 0; this.chapterDone = false; this.hhTxt = ''; this.hhMult = null; this.cmpTxt = null; this.rdPrev = -1; this.dgMT = -1; this.banUntil = 0;
    this.log.length = 0; this.clearDom(); this.accent();
  }
  accent() { if (this.dom && this.P && this.P.pal) this.root.style.setProperty('--acc', this.P.pal.ui); }
  clearDom() {
    if (!this.dom) return;
    for (const o of this.live) o.el.remove(); this.live.length = 0;
    this.ban.className = 'f-ban'; this.chip.className = 'f-chip'; this.comboEl.className = ''; this.cShown = -1;
    if (this.chainEl) { this.chainEl.className = ''; this.flashEl.className = ''; for (const el of this.pops) el.className = 'f-pop'; }
    if (this.digEl) { this.digEl.className = ''; }
  }
  ended(g) { this.clearDom(); }

  // ---------------------------------------------------------------- DOM
  ensure() {
    if (this.dom || typeof document === 'undefined' || !document.body) return this.dom;
    const st = document.createElement('style'); st.id = 'feel-css'; st.textContent = CSS; document.head.appendChild(st);
    const root = document.createElement('div'); root.id = 'feel';
    root.innerHTML = '<div id="f-band"><div class="f-chip"></div><div class="f-ban"><div class="t1"></div><div class="t2"></div></div><div class="f-toasts"></div><div class="f-pop"></div></div><div id="f-combo"><b></b><i>COMBO</i></div><div id="f-chain"><b></b><i></i><s><u></u></s></div><div id="f-flash"></div>';
    document.body.appendChild(root);
    this.root = root; this.band = root.querySelector('#f-band'); this.chip = root.querySelector('.f-chip'); this.ban = root.querySelector('.f-ban'); this.ban1 = this.ban.firstChild; this.ban2 = this.ban.lastChild; this.box = root.querySelector('.f-toasts');
    this.comboEl = root.querySelector('#f-combo'); this.comboB = this.comboEl.firstChild; this.banFlip = 0; this.cFlip = 0;
    this.chainEl = root.querySelector('#f-chain'); this.chainB = this.chainEl.firstChild; this.chainI = this.chainB.nextSibling; this.chainU = this.chainEl.querySelector('u'); this.pops = [...root.querySelectorAll('.f-pop')]; this.flashEl = root.querySelector('#f-flash'); this.dFlip = 0; this.fFlip = 0;
    window.addEventListener('resize', () => { if (!this.rz) { this.rz = true; requestAnimationFrame(() => { this.rz = false; this.measure(); }); } });
    this.ro = null; try { if (window.ResizeObserver) { this.ro = new ResizeObserver(() => this.measure()); for (const id of ['h-top', 'h-versus', 'h-size', 'h-map', 'tut-skip', 'chip-land', 'chip-snd']) { const el = $(id); if (el) this.ro.observe(el); } } } catch (e) { this.ro = null; } // size changes of the HUD panels re-park the band (no forced reflow in the game loop)
    this.dom = true; this.accent(); return true;
  }
  layout() { if (!this.ro) this.measure(); } // fallback without ResizeObserver
  measure() { // park the band just under the timer panel / versus rows, wherever the HUD puts them (runs from ResizeObserver / resize, never from the frame loop)
    let b = 0; for (const id of ['h-top', 'h-versus']) { const el = $(id); if (!el) continue; const r = el.getBoundingClientRect(); if (r.height > 0 && r.bottom > b) b = r.bottom; }
    if (innerWidth < 700) for (const id of ['h-size', 'h-map']) { const el = $(id); if (!el) continue; const r = el.getBoundingClientRect(); if (r.height > 0) b = Math.max(b, r.bottom + (id === 'h-size' && FLAGS.digest ? 34 : 0)); } // narrow screens: no room beside the panels, park below them (+ room for the digest meter)
    for (const id of ['tut-skip', 'chip-land', 'chip-snd']) { const el = $(id); if (!el) continue; const r = el.getBoundingClientRect(); if (r.height > 0) b = Math.max(b, r.bottom); } // touch overlays (first-run Skip button, landscape hint, tap-for-sound chip) sit over the band's spot: park below them while shown
    this.band.style.top = Math.round((b ? b / (window.__dmUz || 1) : 110) + 8) + 'px';   /* measured on the screen, set inside the scaled layer */
  }
  /** the settings Motion and Camera shake (js/prefs.js); the system's own wish for less motion counts as Less */
  setMotion(calm, shake) { this.wantCalm = !!calm; this.shakeSet = shake; this.reduced = this.sysCalm || this.wantCalm; this.shakeMul = (this.reduced ? 0.35 : 1) * shake; }
  rec(T, kind, title) { this.win[this.winI] = T; this.winI = (this.winI + 1) % this.win.length; if (this.logOn) this.log.push({ t: +T.toFixed(2), kind, title }); }
  winCount(T) { let n = 0; for (let i = 0; i < this.win.length; i++) if (T - this.win[i] < 60) n++; return n; }

  showToast(title, sub, cls) {
    if (!this.ensure()) return; const T = this.t; this.rec(T, 'toast', title); this.layout();
    while (this.live.length >= 2) { this.live.shift().el.remove(); }
    this.popOff(); const d = document.createElement('div'); d.className = 'f-toast ' + cls; d.innerHTML = `<div class="t1">${title}</div>${sub ? `<div class="t2">${sub}</div>` : ''}`; this.box.appendChild(d);
    this.live.push({ el: d, until: T + TUNE.toastLife, kill: T + TUNE.toastLife + 0.55, out: false });
  }
  showBanner(t1, t2, cls, life = TUNE.bannerLife) {
    if (!this.ensure()) return; const T = this.t; this.rec(T, 'banner', t1); this.layout();
    this.ban1.textContent = t1; this.ban2.textContent = t2 || ''; this.ban2.style.display = t2 ? '' : 'none';
    this.popOff(); this.ban.style.setProperty('--bl', life + 's'); this.banFlip ^= 1; this.ban.className = 'f-ban on ' + (cls || '') + (this.banFlip ? ' a1' : ' a2'); this.banUntil = T + life;
  }

  // ---------------------------------------------------------------- toast director (HUD.toast / HUD.banner land here)
  toast(title, sub = '', cls = '') {
    if (!FLAGS.cadence) return this.showToast(title, sub, cls);
    const T = this.t;
    if (cls === 'ability') { this.abilQ.push({ title, sub, up: /^Ability upgraded/.test(sub) }); return; }
    if (cls === 'swallow') return this.showToast(title, sub, cls);
    if (T - this.infoT < TUNE.infoGap || this.winCount(T) >= TUNE.capInfo) return; // low-priority info: dropped, not queued
    this.infoT = T; this.showToast(title, sub, cls);
  }
  banner(text) {
    if (!FLAGS.cadence) return this.showBanner(text, '', '');
    const T = this.t; if (T - this.bannerT < TUNE.bannerGap || this.winCount(T) >= TUNE.capInfo) return;
    this.bannerT = T; this.showBanner(text, '', '');
  }
  flushAbility(T) {
    const q = this.abilQ, a = q.shift();
    if (!a.up) { this.nextAbilT = T + TUNE.abilityGap; return this.showToast(a.title, a.sub, 'ability'); }
    const ups = [a]; for (let i = 0; i < q.length;) { if (q[i].up) ups.push(q.splice(i, 1)[0]); else i++; }
    this.nextAbilT = T + TUNE.abilityGap;
    if (ups.length === 1) return this.showToast(a.title, a.sub, 'ability');
    this.showToast(ups.length + ' ABILITIES UPGRADED', ups.map((u) => titleCase(u.title)).join(' · '), 'ability');
  }

  // ---------------------------------------------------------------- per-frame (called from Game.updateCamera)
  update(g, dt, still) {
    if (g.player !== this.P) this.reset(g);
    const T = g.elapsed; this.t = T;
    if (this.kx !== 0 || this.kv !== 0) { // closed-form damped spring step: no allocation
      const e = Math.exp(-K_S * dt), cs = Math.cos(K_WD * dt), sn = Math.sin(K_WD * dt), x0 = this.kx, v0 = this.kv, B = (v0 + K_S * x0) / K_WD;
      const x1 = e * (x0 * cs + B * sn); this.kv = -K_S * x1 + e * (-x0 * K_WD * sn + B * K_WD * cs); this.kx = x1;
      if (Math.abs(this.kx) < 1e-5 && Math.abs(this.kv) < 1e-4) { this.kx = 0; this.kv = 0; }
      this.kickMul = 1 + this.kx;
    }
    const R = this.P.R; this.Rd = R >= this.Rd ? R : this.Rd + (R - this.Rd) * (1 - Math.exp(-TUNE.rdFall * dt));
    if (dt < 0.001 || still) return;
    this.slow += dt; if (this.slow < 0.1) return; this.slow = 0; this.slowTick(g, T);
  }
  slowTick(g, T) {
    if (!this.dom && !this.ensure()) return;
    // live toasts expire in game time
    for (let i = this.live.length - 1; i >= 0; i--) { const o = this.live[i]; if (!o.out && T >= o.until) { o.out = true; o.el.classList.add('out'); } if (T >= o.kill) { o.el.remove(); this.live.splice(i, 1); } }
    if (this.banUntil && T >= this.banUntil) { this.banUntil = 0; this.ban.className = 'f-ban'; }
    // ability queue: one at a time, min gap, held while the 60 s window is full
    if (this.abilQ.length && T >= this.nextAbilT && (!FLAGS.cadence || (this.winCount(T) < TUNE.capAbility && T - this.lastEvolveT > TUNE.abilityAfterBanner))) this.flushAbility(T);
    // combo
    if (this.c > 0 && T - this.cLast > TUNE.comboWin) this.endChain();
    if (this.cDirty) this.drawCombo();
    if (this.dOn || this.d > 0) this.drawChain(T);
    // showdown chip / opening
    if (FLAGS.showdown) this.showdownTick(g, T);
    // chapter-complete follow-up
    if (this.chapterT && T >= this.chapterT && this.winCount(T) < TUNE.capAbility) { this.chapterT = 0; this.chapterDone = true; this.showBanner('CHAPTER COMPLETE', 'the city is yours', 'quiet', 4.4); this.snd('chapter'); this.kick(TUNE.kickChapter); this.haptic(25); }
    if (!this.ro && (this.layoutT -= 0.1) <= 0) { this.layoutT = 1.5; this.measure(); }
  }

  /** the ascension cinematic starts: nothing of the old tier's banner / combo may overlap its text */
  cinStart(g) { try { this.c = 0; this.cDirty = true; this.d = 0; this.dTier = -1; if (this.pend) this.pend.clear(); if (this.abilQ) this.abilQ.length = 0; if (this.dom) { this.ban.classList.remove('on'); this.banUntil = 0; this.comboEl.classList.remove('on', 'big', 'p1', 'p2'); } } catch (e) { /* cosmetic */ } }
  // ---- SCALE ---- after an ascension (Game.scale swap): the camera arm, the read-out reference and the size multiple restart at the new tier's scale
  rebase(g) {
    const P = g.player; this.cdInit = false; this.kx = 0; this.kv = 0; this.kickMul = 1; this.Rd = P.R; this.startR = massToR(P.startMass); this.refH = SIZE.h ? SIZE.h(this.startR) : 2.3 * this.startR; this.prevH = SIZE.h ? SIZE.h(P.R) : 2.3 * P.R;
    this.rdPrev = -1; this.hhTxt = ''; this.hhMult = null; this.cmpTxt = null; this.tierN = 0; this.lastTextTier = 0; this.pend.clear(); this.lastBeatT = g.elapsed; this.lastEvolveT = -99; this.dgOn = false; this.dgW = -1; this.dgMT = -1; this.c = 0; this.cDirty = true;
  }

  // ---------------------------------------------------------------- camera helpers
  /** ---- ONE WORLD ---- the world was re-based by K (every length x K): the camera state follows, nothing is reset, so the picture does not move (nor does the size multiple start again at nothing: refH stays) */
  rescale(g, K) { const P = g.player; this.cdAuto *= K; this.Rd = P.R; this.rdPrev = -1; this.startR = massToR(P.startMass); this.prevH = SIZE.h ? SIZE.h(P.R) : 2.3 * P.R; this.pend.clear(); }
  frame(R) { const k = skU(R); return FLAGS.framing ? TUNE.frameA * R + TUNE.frameB * k : 4.8 * R + 5.5 * k; }   // ---- SMALL START ---- the constant part of the arm scales down with the hero
  camDist(fr, bm, dt) { // fr = framing distance (auto part), bm = user zoom * breath multiplier. Returns the steady camera distance.
    if (!this.cdInit) { this.cdAuto = fr; this.cdMul = bm; this.cdInit = true; }
    const k = 1 - Math.exp(-3 * dt); this.cdMul += (bm - this.cdMul) * k;
    let n = this.cdAuto + (fr - this.cdAuto) * k;
    if (FLAGS.zoomLimit && dt > 0.001) {
      const lag = Math.abs(Math.log(fr / this.cdAuto)), lim = (TUNE.zoomRate + (lag > TUNE.catchFrom ? TUNE.catchK * (lag - TUNE.catchFrom) : 0)) * dt, s = Math.log(n / this.cdAuto);
      if (s > lim) n = this.cdAuto * Math.exp(lim); else if (s < -lim) n = this.cdAuto * Math.exp(-lim);
    }
    if (n < fr * 0.65) n = fr * 0.65; else if (n > fr * 1.6) n = fr * 1.6; // safety band: never inside the monster / never lost far away, even after a huge growth jump
    this.cdAuto = n; return n * this.cdMul;
  }
  kick(amp) { if (!FLAGS.kick) return; this.kv = Math.min(this.kv + amp * (this.reduced ? 0.35 : 1) / K_PEAK, 0.12 / K_PEAK); }

  // ---------------------------------------------------------------- sound / haptics
  snd(name, a, b) { const g = this.g; if (g && g.audio && g.audio.feel) g.audio.feel(name, a, b); }
  haptic(ms) { if (FLAGS.haptics) { try { if (window.dmHaptic) window.dmHaptic(ms); } catch (e) {} } }

  // ---------------------------------------------------------------- milestones (called from Game)
  tier(g, m, R, items) { // items: [[name, size], ...] newly edible classes at this tier ('Buildings' etc. use huge sizes so they sort first)
    this.tierN++; const T = g.elapsed;
    if (!FLAGS.cadence) { if (items.length) { items.sort((a, b) => b[1] - a[1]); g.hud.toast('YOU GROW', 'Now edible: ' + items.slice(0, 4).map((x) => x[0]).join(', '), 'tier'); g.audio.play('tier', null, null, 1); } return; }
    for (const it of items) { const o = this.pend.get(it[0]); if (o === undefined || it[1] > o) this.pend.set(it[0], it[1]); }
    if (this.pend.size && this.tierN - this.lastTextTier >= TUNE.textEvery && T - this.lastEvolveT > 2.5 && this.winCount(T) < TUNE.capText) { // busy window: keep the names pending, try again next tier
      const names = [...this.pend.entries()].sort((a, b) => b[1] - a[1]).slice(0, 4).map((x) => x[0]); this.pend.clear(); this.lastTextTier = this.tierN;
      this.showToast('YOU GROW', 'Now edible: ' + names.join(', '), 'tier');
    }
    if (T - this.lastBeatT >= TUNE.beatGap && T - this.lastEvolveT > 1.2) { this.lastBeatT = T; this.snd('beat', this.tierN); this.kick(TUNE.kickTier); this.haptic(8); this.popSize(); this.sizeUp(g, m, 1); }
  }
  evolve(g, m, f, nm) {
    const T = g.elapsed; this.lastEvolveT = T; this.lastBeatT = T; this.lastTextTier = this.tierN; const H = SIZE.h ? SIZE.h(m.R) : 2.3 * m.R, from = this.prevH; this.prevH = H; // ---- SCALE ----
    const mult = H / (SIZE.h ? SIZE.h(this.startR) : 2.3 * this.startR), sub = FLAGS.size ? `From ${len(from)} to ${len(H)}` + (mult >= 1.05 ? `  ·  ×${mult < 10 ? mult.toFixed(1) : Math.round(mult)}` : '') : '';
    this.showBanner('EVOLVED — ' + nm.toUpperCase(), sub, 'evolve', 3.2);
    if (!FLAGS.cadence) this.showToast('EVOLUTION', `${m.name} has become ${nm}`, 'ability');
    this.kick(TUNE.kickEvolve); this.snd('woosh', 1); this.haptic(35); this.popSize(); this.sizeUp(g, m, 2); this.flash(T);
    const cfg = g.cfg || {}; if (FLAGS.chapter && f >= 3 && !this.chapterDone && !this.chapterT && cfg.mode === 'free' && ((cfg.rivals || []).length === 0 || !(cfg.timer > 0))) this.chapterT = T + TUNE.chapterDelay;
  }
  swallowed(g, a, o) { if (a.isPlayer || o.isPlayer) { this.haptic(45); this.kick(TUNE.kickSwallow); } }
  bld(g, b, m) { if (!m || !m.isPlayer) return; const h = (b.topY || 0) - (b.baseY || 0); if (h > this.maxSize) { this.maxSize = h; this.maxName = b.ny + '-floor building'; } }

  // ---------------------------------------------------------------- pickups / combo
  pickup(g, m, e) { // from Game.onEat (player only)
    { const sz = SIZE.h ? e.size * SIZE.h(m.R) / (2.3 * m.R) : e.size; if (sz > this.maxSize && !e.furn && !e.indoor) { this.maxSize = sz; this.maxName = e.k.name; } } // ---- SCALE ---- largest eaten, in displayed units
    if (!FLAGS.combo || e.furn || e.indoor) return; const R = m.R; if (e.size < 0.08 * R) return;
    const s = clamp(e.size / (R * (MON.EAT_MAX || 1.25)), 0, 1); this.comboAdd(g, m, s); this.eatJuice(g, m, e, s);
  }
  // the bigger the mouthful, the heavier the answer: nothing for crumbs, a nudge for a snack, kick + ring + label for a mouthful, and a short hit-stop on top for a feast
  eatJuice(g, m, e, s) {
    const T = g.elapsed; if (s < 0.45) return;
    if (s < TUNE.mouthful) { if (T - this.nibT > 0.5) { this.nibT = T; this.kick(0.006); } return; }
    if (T - this.chompT < 0.9) return; this.chompT = T; const feast = s >= TUNE.feast, fx = g.fx;
    this.kick(feast ? 0.032 : 0.018); this.haptic(feast ? 30 : 16);
    if (fx) { const p = m.mouthPos; fx.addShake(feast ? 0.4 : 0.22); fx.shock(m.x, m.y + 0.3, m.z, m.R * (feast ? 3 : 2.2), 0.5, 0xffe8c8, 0.4, 0.13); fx.sparks(p.x, p.y, p.z, Math.min(5, m.R * 0.4 + 0.3), feast ? 12 : 6, 0xffe0b0); }
    if (feast && !this.reduced && T - this.stopT > 2.5 && !(g.slowT > 0)) { this.stopT = T; g.slowT = 0.28; }
    if (g.sfx) g.sfx('gulp', m.x, m.z, feast ? 1 : 0.7, m.R);
    this.popLabel((feast ? 'GULP! ' : 'CHOMP! ') + String(e.k.name || '').toUpperCase(), feast ? 3 : 2, 'eat');
  }
  // a torn-off piece of a building goes down the throat (from Destruction.tickFlying, already throttled there)
  bite(g, m, size) { this.kick(0.008); this.haptic(8); }
  // ---------------------------------------------------------------- rampage chain (from Destruction.juice: collapses, blasts, wrecks, smashes caused by the player)
  wreck(g, w, x, z) {
    if (!FLAGS.combo) return; const T = g.elapsed; if (this.d > 0 && T - this.dLast > TUNE.chainWin) { this.d = 0; this.dTier = -1; }
    this.d += w; this.dLast = T; if (this.d > this.dBest) this.dBest = this.d;
    let tier = -1; const A = TUNE.chainAt; for (let i = 0; i < A.length; i++) if (this.d >= A[i]) tier = i;
    if (tier > this.dTier) { this.dTier = tier; this.snd('combo', Math.min(3, tier)); this.haptic(14 + 8 * tier); this.kick(0.012 + 0.007 * tier); this.dUp = 1; if (tier >= 2) this.flash(T); }
    else if (w >= 3) this.flash(T);
  }
  drawChain(T) {
    const el = this.chainEl; if (!el) return; const left = 1 - (T - this.dLast) / TUNE.chainWin;
    if (this.d <= 0 || left <= 0 || this.dTier < 0) { if (left <= 0) { this.d = 0; this.dTier = -1; } if (this.dOn) { this.dOn = false; el.className = ''; this.dTxt = ''; } return; }
    const txt = CHAIN[this.dTier] + '|' + Math.round(this.d);
    if (txt !== this.dTxt) { this.dTxt = txt; this.chainB.textContent = CHAIN[this.dTier]; this.chainI.textContent = '\u00d7' + Math.round(this.d); this.dFlip ^= 1; if (this.dUp) { this.dUp = 0; el.className = ''; void el.offsetWidth; el.className = 'on up t' + this.dTier; } else el.className = 'on t' + this.dTier + (this.dFlip ? ' p1' : ' p2'); this.dOn = true; }
    this.chainU.style.transform = 'scaleX(' + left.toFixed(2) + ')';
  }
  // one short label under the top-centre chip (a single element inside the band's column, restarted by flipping between two identical keyframe sets).
  // Never two at once, never over a banner or toast: while the band shows one the label is dropped; a smaller label waits until the current one has played
  popLabel(text, sz, cls) {
    if (!this.dom) return; const T = this.t, el = this.pops[0]; if (!el || this.live.length || this.banUntil) return;
    if (T - this.popT < (sz >= (this.popSz || 0) ? TUNE.popGap : 0.85)) return; this.popT = T; this.popSz = sz; el._f = el._f ? 0 : 1;
    el.textContent = text; el.style.setProperty('--pr', ((Math.random() - 0.5) * 5).toFixed(1) + 'deg');
    el.className = 'f-pop s' + sz + ' ' + cls + (el._f ? ' a1' : ' a2');
  }
  popOff() { const el = this.pops && this.pops[0]; if (el && el.className !== 'f-pop') el.className = 'f-pop'; }
  // impact frame: one soft flash of the screen edges (never the centre, never more often than every TUNE.flashGap seconds, not with reduced motion)
  flash(T) { if (!this.dom || this.reduced || T - this.flashT < TUNE.flashGap) return; this.flashT = T; this.fFlip ^= 1; this.flashEl.className = this.fFlip ? 'a1' : 'a2'; }
  // growing a size class / evolving: a ring and rising motes in the hero's own colour (world space, pooled particles)
  sizeUp(g, m, k) {
    const fx = g.fx; if (!fx || !m || !m.pal) return; const R = m.R, col = m.pal.glowHex;
    fx.shock(m.x, m.y + 0.25, m.z, R * (2.2 + k), 0.6, col, 0.4, 0.12); if (fx.heal) fx.heal(m.x, m.y + R * 0.4, m.z, R * (0.8 + 0.3 * k), col); if (k > 1 && fx.roll) fx.roll(m.x, m.y, m.z, R * 1.6, 10, 0xc8c0b0, 0.3, 1.2, 0.35);
  }
  chunk(g, m) { if (!FLAGS.combo) return; const T = g.elapsed; if (T - this.chunkT < 0.3) return; this.chunkT = T; this.comboAdd(g, m, 0.5); }
  comboAdd(g, m, s) {
    const T = g.elapsed; if (this.c > 0 && T - this.cLast > TUNE.comboWin) this.endChain();
    const c = ++this.c; this.cLast = T; this.cDirty = true;
    if (T - this.pickT >= TUNE.pickupGap) { this.pickT = T; const n = Math.min(c, 8), semi = 76 - 20 * Math.sqrt(s) + PENT[n % 5] + 12 * ((n / 5) | 0); this.snd('pickup', semi, s); }
    const mi = TUNE.comboMilestones.indexOf(c); if (mi >= 0) this.milestone(g, m, mi, c);
  }
  milestone(g, m, i, c) {
    const T = g.elapsed; if (T - this.msT < 0.35) return; this.msT = T;
    this.snd('combo', i); this.haptic(12 + 6 * i); const fx = g.fx;
    if (fx) { const p = m.mouthPos, sz = Math.min(6, m.R * 0.5 + 0.5 * skR(m.R)); fx.sparks(p.x, p.y, p.z, sz, 10 + 4 * i, m.pal.glowHex); if (i >= 2) fx.glow(p.x, p.y, p.z, m.R * 2.2, 0.5, 0xffe27a); }
    this.cFlip ^= 1; if (this.dom) this.comboEl.classList.toggle('big', i >= 2); // (dom is created by the first slowTick; guard keeps a hook call before that harmless)
  }
  endChain() { this.c = 0; this.cDirty = true; }
  drawCombo() {
    this.cDirty = false; const c = this.c; if (c === this.cShown) return; this.cShown = c;
    if (c >= TUNE.comboMin) { this.comboB.textContent = '×' + c; this.cFlip ^= 1; this.comboEl.classList.add('on'); this.comboEl.classList.toggle('p1', !!this.cFlip); this.comboEl.classList.toggle('p2', !this.cFlip); }
    else this.comboEl.classList.remove('on', 'big', 'p1', 'p2');
  }

  // ---------------------------------------------------------------- size read-out, comparison, digest meter (from HUD.update)
  popSize() { const el = $('h-height'); if (!el) return; this.pop ^= 1; el.classList.toggle('f-p1', !!this.pop); el.classList.toggle('f-p2', !this.pop); }
  readout(g, P) {
    const hh = $('h-height'); if (!hh) return;
    if (!FLAGS.size) { hh.textContent = fmtSize(P.R); return; }
    if (!this.hhNode) { // build once: [text node][×mult span]; comparison line + digest meter hang off the size panel
      hh.textContent = ''; this.hhNode = document.createTextNode(''); hh.appendChild(this.hhNode); this.hhX = document.createElement('small'); this.hhX.className = 'f-mult'; hh.appendChild(this.hhX);
      const pan = $('h-size'), eat = $('h-eat'); if (pan) { this.cmpEl = document.createElement('div'); this.cmpEl.id = 'f-cmp'; if (eat && eat.parentNode === pan) pan.insertBefore(this.cmpEl, eat.nextSibling); else pan.appendChild(this.cmpEl); this.digEl = document.createElement('div'); this.digEl.id = 'f-dig'; this.digEl.innerHTML = '<u></u><s><i></i></s>'; this.digU = this.digEl.firstChild; this.digI = this.digEl.lastChild.firstChild; pan.appendChild(this.digEl); }
    }
    if (this.uv !== UNITS.v) { this.uv = UNITS.v; this.rdPrev = -1; this.dgMT = -1; this.hhTxt = null; }   /* the Units setting changed: write the texts again */
    const Rd = this.Rd; // text only when the displayed radius moved by > 0.15 % (no string work in the steady state)
    if (!(Math.abs(Rd - this.rdPrev) < 0.0015 * Rd)) {
      this.rdPrev = Rd; const txt = fmtSize(Rd); if (txt !== this.hhTxt) { this.hhTxt = txt; this.hhNode.nodeValue = txt; }
      const mult = (SIZE.h ? SIZE.h(Rd) : 2.3 * Rd) / this.refH, mt = mult >= 1.05 ? '×' + (SIZE.mult && SIZE.h ? SIZE.mult(mult) : mult < 10 ? mult.toFixed(1) : Math.round(mult)) : ''; if (mt !== this.hhMult) { this.hhMult = mt; this.hhX.textContent = mt; } // ---- SCALE ---- multiple of the size at the start
      if (this.cmpEl) { const H = SIZE.h ? SIZE.h(Rd) : 2.3 * Rd, cm = SIZE.cmp && SIZE.h && H >= 828 ? SIZE.cmp(H) : compare(H); // ---- SCALE ---- above the Eiffel Tower: Burj, Everest ... the observable universe
       if (cm !== this.cmpTxt) { this.cmpTxt = cm; this.cmpEl.textContent = cm; } }
    }
    if (FLAGS.digest && this.digEl) this.digest(P);
  }
  digest(P) {
    const dg = P.digest !== undefined ? P.digest : (P.mass > 0 ? P.massTarget / P.mass : 1);
    const on = this.dgOn ? dg > TUNE.digestOff : dg > TUNE.digestOn; if (on !== this.dgOn) { this.dgOn = on; this.digEl.classList.toggle('on', on); }
    if (!on) return;
    const w = Math.round(clamp(dg - 1, 0, 1) * 100); if (w !== this.dgW) { this.dgW = w; this.digI.style.width = w + '%'; }
    if (P.massTarget !== this.dgMT) { this.dgMT = P.massTarget; const tx = 'digesting → ' + fmtSize(massToR(P.massTarget)); if (tx !== this.dgTxt) { this.dgTxt = tx; this.digU.textContent = tx; } }
  }

  // ---------------------------------------------------------------- showdown
  showdownTick(g, T) {
    if ((this.sdCheck -= 0.1) > 0) return; this.sdCheck = 0.5;
    const fn = (typeof window !== 'undefined' && window.__feelTestShowdown) || MON.showdownTime; let st = 0; if (typeof fn === 'function') { try { st = +fn(g) || 0; } catch (e) { st = 0; } }
    if (!(st < 36000)) st = 0; // not finite / absurd (Infinity, NaN, > 10 h) = no showdown: never print "Infinity:NaN"
    this.sdTotal = st; const rem = st - T; let txt = '';
    const sv = g.cfg && g.cfg.mode === 'survival';   /* SURVIVAL: the truce ends for the monsters, and for you */
    if (st > 0 && rem > 0) txt = (sv ? 'MONSTERS HUNT IN ' : 'SHOWDOWN IN ') + fmtTime(rem);
    else if (st > 0 && !this.sdOpened) { this.sdOpened = true; if (rem > -3) { this.showBanner(sv ? 'THE HUNT IS ON' : 'SHOWDOWN', sv ? 'stay out of their sight' : 'monsters can fight now', 'show', 3.4); this.snd('showdown'); this.kick(TUNE.kickShow); this.haptic(40); } }
    if (!txt && g.events) txt = g.events.line;   /* what is going on (js/events.js) */ if (txt !== this.sdChip) { this.sdChip = txt; this.chip.textContent = txt; this.chip.classList.toggle('on', !!txt); }
  }

  // ---------------------------------------------------------------- end screen summary
  summary(g) {
    const P = g.player, s0 = this.startR, pk = P.peakR || P.R;
    if (SIZE.h) { const a = this.runStartH, b = SIZE.h(pk); return { startH: a, peakH: b, mult: b / a, maxName: this.maxName, maxSize: this.maxSize }; } // ---- SCALE ----
    return { startH: 2.3 * s0, peakH: 2.3 * pk, mult: pk / s0, maxName: this.maxName, maxSize: this.maxSize };
  }
}

export const FEEL = new Feel();
export { Feel, compare };
