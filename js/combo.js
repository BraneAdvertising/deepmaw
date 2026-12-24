// ======================================================================
// combo.js - FEEDING FRENZY: eating in quick succession builds a score multiplier (x1 ... x10) that breaks when you stop.
//
//  * Player only: not the CPU rivals, not Survival (the player is a person there), not during cut-scenes or the ascension
//    (the timer holds), not after the match has ended. Online: each PC keeps its own; nothing goes over the network.
//  * Size-proof: what counts is the meal's share of your own mass (after the game's growth multipliers, i.e. what the meal
//    adds to you), summed into BITES. A bite = FRENZY.bite of your mass; part-bites fade within ~2 s, so the hundreds of
//    crumbs a titan swallows per second never add up. The same chain needs real hunting at 2 m and at 2,000 km.
//  * Every bite refills the timer; FRENZY.steps bites in a row reach the next multiplier. Each step makes a bite bigger and
//    the window shorter. Swallowing a rival is FRENZY.rival bites at once.
//  * Score: every eat scores FRENZY.pts x (share of your mass) x the multiplier. The run score, the best frenzy and a
//    personal best per mode (localStorage 'dm_best') go to the end screen (ui.js showEnd reads res.combo).
//  * Score only: growth, balance and story pacing do not change.
//
// Hooks (kept small): game.js constructs it, resetSession -> reset(), onEat / swallow -> eat() / swallow(), step -> tick(),
// endScreen -> result(); monster.js gain() leaves the meal's effective mass in m.lastGain and eatBuildings reports building bites.
// It holds no reference to world objects (entities, buildings), only numbers, so a new world can never trip over it.
// ======================================================================
import { clamp } from './util.js';

export const FRENZY = {
  bite: 0.04,            // one bite = 4 % of your own mass (x1); summed over quick eats
  biteUp: 1.3,           // each multiplier step makes a bite 30 % bigger (x10: ~10.6 x the x1 bite)
  leak: 2.0,             // part-bites fade with this time constant (s): a trickle of crumbs never adds up
  perEat: 2,             // one swallow counts for at most this many bites (a whole island is still one mouthful)
  rival: 4,              // swallowing a rival monster: this many bites at once
  steps: [3, 7, 12, 18, 26, 35, 46, 60, 76],   // bites in a row for x2 ... x10
  win: [3.0, 3.5, 5.0, 6.5, 8.0, 8.0],         // seconds a chain survives without a bite, by world scale (tier): food is sparser further up the ladder
  shrink: 0.06,          // the window shrinks 6 % per step (x10: 46 % of it)
  pts: 1000,             // score for eating your own mass once, x the multiplier
  show: 1.7,             // seconds the "frenzy over" line stays
};
const MAXM = FRENZY.steps.length + 1;
export const multOf = (chain) => { let m = 1; for (let i = 0; i < FRENZY.steps.length; i++) if (chain >= FRENZY.steps[i]) m = i + 2; return m; };

const CSS = `
#frz{position:absolute;left:calc(var(--sal,0px) + max(16px,2vw));top:calc(34% - 14px);display:flex;align-items:center;gap:11px;opacity:0;pointer-events:none;transition:opacity .25s;--fc:#f6ead0;--p:1;--edge:#070403;transform-origin:0 50%;white-space:nowrap}
#frz.on{opacity:1}
#frz .fr-r{position:relative;width:74px;height:74px;flex:none;display:grid;place-items:center;border-radius:50%;box-shadow:0 0 0 3px var(--edge),0 5px 0 3px rgba(0,0,0,.38)}
#frz .fr-r::before{content:'';position:absolute;inset:0;border-radius:50%;background:conic-gradient(var(--fc) calc(var(--p)*1turn),rgba(20,12,8,.78) 0)}
#frz .fr-r::after{content:'';position:absolute;inset:9px;border-radius:50%;background:radial-gradient(circle at 50% 30%,#3a2416,#0b0604 75%);box-shadow:0 0 0 3px var(--edge),inset 0 2px 0 rgba(255,255,255,.12)}
#frz .fr-r b{position:relative;z-index:1;font-family:var(--disp);font-weight:900;font-style:italic;font-size:29px;letter-spacing:-.03em;margin-left:-3px;color:var(--fc);text-shadow:var(--ol)}
#frz .fr-s{display:flex;flex-direction:column;gap:4px}
#frz .fr-s i{font-family:var(--disp);font-weight:900;font-style:italic;font-size:19px;letter-spacing:.04em;color:var(--fc);text-shadow:var(--ol),0 3px 0 rgba(0,0,0,.4)}
#frz .fr-s s{display:block;width:112px;height:8px;border-radius:4px;background:rgba(10,6,4,.7);box-shadow:0 0 0 2px var(--edge);overflow:hidden;text-decoration:none}
#frz .fr-s s em{display:block;height:100%;width:100%;background:var(--fc);transform-origin:0 50%;transform:scaleX(0);transition:transform .15s}
#frz .fr-s u{text-decoration:none;font-family:var(--round);font-weight:900;font-size:15px;color:#fff6dc;letter-spacing:.03em;text-shadow:var(--ol)}
#frz.s2{--fc:#ffe27a}#frz.s3{--fc:#ffc24a}#frz.s4{--fc:#ffa040}#frz.s5{--fc:#ff8030}#frz.s6{--fc:#ff6030}#frz.s7{--fc:#ff4a3a}#frz.s8{--fc:#ff3f6e}#frz.s9{--fc:#ff4fc0}
#frz.s10{--fc:#fff6e8}#frz.s10 .fr-r::before{filter:drop-shadow(0 0 6px #ff4fc0)}#frz.s10 .fr-r b{text-shadow:0 2px 0 #000,0 0 16px #ff4fc0}
#frz.u1 .fr-r{animation:frz-u1 .42s cubic-bezier(.2,1.7,.4,1)}#frz.u2 .fr-r{animation:frz-u2 .42s cubic-bezier(.2,1.7,.4,1)}
#frz.big.u1 .fr-r{animation:frz-b1 .7s cubic-bezier(.2,1.6,.4,1)}#frz.big.u2 .fr-r{animation:frz-b2 .7s cubic-bezier(.2,1.6,.4,1)}
@keyframes frz-u1{0%{transform:scale(1.45)}100%{transform:scale(1)}}@keyframes frz-u2{0%{transform:scale(1.45)}100%{transform:scale(1)}}
@keyframes frz-b1{0%{transform:scale(1.9) rotate(-8deg)}100%{transform:scale(1)}}@keyframes frz-b2{0%{transform:scale(1.9) rotate(-8deg)}100%{transform:scale(1)}}
#frz.brk{transition:opacity .6s}#frz.brk .fr-r{filter:saturate(.3) brightness(.75)}#frz.brk .fr-s i{color:#f6ead0}#frz.brk .fr-s u{color:var(--fc)}#frz.brk .fr-s s{display:none}
#frz.fade{opacity:0!important}
#f-combo{display:none!important}
body:has(#frz.on:not(.brk)) #f-chain{transform:translateY(16px)}
#e-stats .sc.nb{animation:frz-nb 1.2s ease-in-out infinite alternate}
@keyframes frz-nb{from{box-shadow:0 0 0 3px var(--edge),0 0 0 rgba(255,210,90,0)}to{box-shadow:0 0 0 3px var(--edge),0 0 22px rgba(255,210,90,.85)}}
#e-stats .fz b{color:#ffc24a}
@media (pointer:coarse){#frz .fr-r{width:54px;height:54px}#frz .fr-r::after{inset:7px}#frz .fr-r b{font-size:22px}#frz .fr-s i{font-size:14px}#frz .fr-s s{width:80px;height:6px}#frz .fr-s u{font-size:12px}#frz{gap:8px}}
@media (max-width:520px) and (orientation:portrait){#frz{top:calc(55% - 8px)}}
@media (pointer:coarse) and (orientation:landscape){#frz{top:calc(var(--sat,0px) + 124px)}}   /* under the size panel and its digest chip */
@media (prefers-reduced-motion:reduce){#frz.u1 .fr-r,#frz.u2 .fr-r{animation:none!important}}
`;

const fmtPts = (n) => { n = Math.round(n); return n >= 1e7 ? (n / 1e6).toFixed(1) + 'M' : n >= 1e5 ? Math.round(n / 1e3) + 'K' : n.toLocaleString('en-US'); };
const store = { get(k) { try { return JSON.parse(localStorage.getItem(k)); } catch (e) { return null; } }, set(k, v) { try { localStorage.setItem(k, JSON.stringify(v)); } catch (e) { /* private mode */ } } };

export class Combo {
  constructor(g) { this.g = g; this.dom = null; this.reset(); }
  /** a new match / restart / new world from the menu: everything back to zero */
  reset() {
    const g = this.g, cfg = g.cfg || {};
    this.on = cfg.mode !== 'survival';
    this.chain = 0; this.mult = 1; this.timer = 0; this.full = 1; this.acc = 0;
    this.score = 0; this.chainPts = 0; this.bestMult = 1; this.bestChain = 0; this.bites = 0; this.breaks = 0; this.steps = 0;
    this.brkT = 0; this.flip = 0; this.shown = ''; this.final = null;
    if (this.dom) { this.dom.className = ''; this.shown = ''; }
  }
  /** counting right now? (the hero, a running match, no cut-scene / ascension) */
  live(m) { const g = this.g, P = g.player; return this.on && !!P && m === P && !P.human && P.alive && g.state === 'play' && !g.ended && !this.frozen(); }
  frozen() { const g = this.g; return !!((g.cine && g.cine.active) || (g.scale && g.scale.cin)); }
  biteSize() { return FRENZY.bite * Math.pow(FRENZY.biteUp, this.mult - 1); }
  window() { const T = clamp(this.g.tier | 0, 0, FRENZY.win.length - 1); return FRENZY.win[T] * (1 - FRENZY.shrink * (this.mult - 1)); }
  /** the hero ate something: mass = what it added to the hero (after the growth multipliers) */
  eat(m, mass) {
    if (!this.live(m)) return; const M = m.mass; if (!(M > 0) || !(mass > 0)) return;
    const r = Math.min(mass / M, 4), pts = FRENZY.pts * r * this.mult; this.score += pts;
    this.acc += r; const f = this.biteSize(); let n = 0; while (this.acc >= f && n < FRENZY.perEat) { this.acc -= f; n++; }
    if (this.acc > f) this.acc = f * 0.5;   /* a huge single meal is still one mouthful: the rest does not bank bites */
    if (n) this.add(n); if (this.chain > 0) this.chainPts += pts;
  }
  /** the hero swallowed a rival monster */
  swallow(a, o) { if (!this.live(a) || !o) return; const r = Math.min(o.mass * 0.9 / Math.max(a.mass, 1e-9), 4), pts = FRENZY.pts * r * this.mult; this.score += pts; this.add(FRENZY.rival); this.chainPts += pts; }
  /** an event of js/events.js was won: a share of the score so far (at least a floor), returned as points */
  bonus(k) { if (!this.on) return 0; const p = Math.round(Math.max(1500, k * this.score) / 100) * 100; this.score += p; return p; }
  add(n) {
    const was = this.mult; this.chain += n; this.bites += n; this.mult = multOf(this.chain); this.timer = this.full = this.window(); this.brkT = 0;
    if (this.mult > this.bestMult) this.bestMult = this.mult; if (this.chain > this.bestChain) this.bestChain = this.chain;
    if (this.mult > was) this.stepUp(was);
  }
  stepUp(was) {
    const g = this.g, m = this.mult, big = m === 5 || m === MAXM; this.steps++; this.flip ^= 1; this.popBig = big;
    const A = g.audio; if (A && A.feel && g.sndOk && g.sndOk()) { A.feel('combo', m - 2); if (big) A.feel('beat', m); }   /* the chord climbs two semitones a step; x5 and x10 add the drum */
    try { if (window.dmHaptic) window.dmHaptic(10 + 4 * m); } catch (e) { /* no vibration */ }
    const P = g.player, fx = g.fx; if (fx && P && P.mouthPos && P.pal) { const p = P.mouthPos; fx.sparks(p.x, p.y, p.z, Math.min(6, P.R * 0.5 + 0.3), 6 + 2 * m, P.pal.glowHex); if (big) fx.glow(p.x, p.y, p.z, P.R * 2.2, 0.5, 0xffe27a); }
  }
  breakChain() {
    if (this.mult >= 2 || this.chain >= 3) { this.brkT = FRENZY.show; this.brkMult = this.mult; this.brkPts = this.chainPts; if (this.mult >= 3) { const g = this.g, A = g.audio; if (A && A.feel && g.sndOk && g.sndOk()) A.feel('woosh', 0.25); } }
    this.chain = 0; this.mult = 1; this.timer = 0; this.acc = 0; this.chainPts = 0; this.breaks++;
  }
  /** from Game.step (game time): drain the timer, break the chain, draw */
  tick(dt) {
    if (!this.on) return; this.acc *= Math.exp(-dt / FRENZY.leak);
    if (this.chain > 0 && !this.frozen() && !this.g.ended) { this.timer -= dt; if (this.timer <= 0) this.breakChain(); }
    if (this.brkT > 0) this.brkT -= dt;
    this.draw();
  }
  // ---------------------------------------------------------------- HUD
  ensure() {
    if (this.dom) return this.dom; if (typeof document === 'undefined') return null; const hud = document.getElementById('hud'); if (!hud) return null;
    if (!document.getElementById('frz-css')) { const st = document.createElement('style'); st.id = 'frz-css'; st.textContent = CSS; document.head.appendChild(st); }
    const d = document.createElement('div'); d.id = 'frz'; d.setAttribute('aria-hidden', 'true'); d.innerHTML = '<div class="fr-r"><b>\u00d71</b></div><div class="fr-s"><i>FRENZY</i><s><em></em></s><u></u></div>'; hud.appendChild(d);
    this.dom = d; this.bEl = d.querySelector('b'); this.iEl = d.querySelector('i'); this.eEl = d.querySelector('em'); this.uEl = d.querySelector('u'); return d;
  }
  /** the story's checklist (js/story.js) stands on the same side of the screen: the frenzy goes under it, or beside it when there is no room below. Read when it appears and twice a second, never per frame */
  place(d) {
    const now = performance.now(); if (this.placeT && now - this.placeT < 500) return; this.placeT = now; let top = '', left = '';
    const el = document.body.classList.contains('story-on') ? document.getElementById('story-obj') : document.getElementById('f-dig') /* without a checklist the digesting bar hangs there (shown or not: the frenzy keeps its place) */, r = el && el.style.display !== 'none' ? el.getBoundingClientRect() : null;
    if (r && r.width > 10 && r.height > 10) { d.style.top = d.style.left = ''; const f = d.getBoundingClientRect(), h = Math.max(74, f.height), w = Math.max(210, f.width), H = window.innerHeight, W = window.innerWidth, low = document.getElementById('h-abil'), a = low && low.getBoundingClientRect(), touch = document.body.classList.contains('touch');
      const floor = touch ? H * 0.56 /* the thumb stick is below */ : a && a.height > 10 && a.left < r.left + w ? a.top : H - 20;
      if (f.top < r.bottom + 14 && f.top + h > r.top - 8 && f.left < r.right + 10) { if (r.bottom + 16 + h < floor) top = Math.round(r.bottom + 16) + 'px'; else if (r.right + 16 + w < W * 0.62) { left = Math.round(r.right + 18) + 'px'; top = Math.round(Math.min(Math.max(r.top, 8), floor - h)) + 'px'; } else top = Math.round(r.bottom + 10) + 'px'; } }
    { const z = window.__dmUz || 1; d.style.top = top && z !== 1 ? parseFloat(top) / z + 'px' : top; d.style.left = left && z !== 1 ? parseFloat(left) / z + 'px' : left; }
  }
  draw() {
    const d = this.ensure(); if (!d) return;
    if (this.chain > 0 || this.brkT > 0) this.place(d);
    if (this.chain > 0) {
      const m = this.mult, lo = m > 1 ? FRENZY.steps[m - 2] : 0, hi = FRENZY.steps[m - 1], nx = hi ? clamp((this.chain - lo) / (hi - lo), 0, 1) : 1;
      const hold = this.frozen(), key = 'c' + m + '|' + this.steps + '|' + this.flip + '|' + hold; if (key !== this.shown) { this.shown = key; d.className = 'on s' + m + (this.steps ? (this.flip ? ' u1' : ' u2') : '') + (this.popBig ? ' big' : '') + (hold ? ' fade' : '') /* the ascension's titles own the screen: the held chain stays hidden until play resumes */; this.bEl.textContent = '\u00d7' + m; this.iEl.textContent = m === MAXM ? 'MAX FRENZY' : 'FRENZY'; }
      d.style.setProperty('--p', clamp(this.timer / this.full, 0, 1).toFixed(3)); this.eEl.style.transform = 'scaleX(' + nx.toFixed(3) + ')'; const u = fmtPts(this.score); if (u !== this.uTxt) { this.uTxt = u; this.uEl.textContent = u; }
    } else if (this.brkT > 0) {
      const key = 'b' + this.brkMult + '|' + (this.brkT < 0.6 ? 1 : 0); if (key !== this.shown) { this.shown = key; d.className = 'on brk s' + this.brkMult + (this.brkT < 0.6 ? ' fade' : ''); this.bEl.textContent = '\u00d7' + this.brkMult; this.iEl.textContent = 'FRENZY OVER'; this.uTxt = '+' + fmtPts(this.brkPts); this.uEl.textContent = this.uTxt; d.style.setProperty('--p', '0'); }
    } else if (this.shown !== '') { this.shown = ''; d.className = ''; }
  }
  // ---------------------------------------------------------------- end of the match
  modeKey() { const c = this.g.cfg || {}; return (c.story ? 'story:' + c.story : c.net ? 'online' : c.mode || 'free') + (c.reach && c.reach !== 'city' && !c.story ? ':' + c.reach : ''); }
  /** end screen numbers; saves the personal best for this mode (once per match) */
  result() {
    if (!this.on) return null; if (this.final) return this.final;
    const key = this.modeKey(), all = store.get('dm_best') || {}, prev = all[key] || { score: 0, mult: 1, chain: 0 }, score = Math.round(this.score), isBest = score > (prev.score | 0);
    if (isBest || this.bestMult > (prev.mult | 0)) { all[key] = { score: Math.max(score, prev.score | 0), mult: Math.max(this.bestMult, prev.mult | 0), chain: Math.max(this.bestChain, prev.chain | 0) }; store.set('dm_best', all); }
    this.final = { score, mult: this.bestMult, chain: this.bestChain, bites: this.bites, best: prev.score | 0, bestMult: prev.mult | 0, isBest: isBest && score > 0, key };
    return this.final;
  }
}
export const fmtScore = (n) => Math.round(n).toLocaleString('en-US');
