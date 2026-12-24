import { checkText } from './story_check.js';
import { chapterListHtml, storyStartHtml, hasProgress as storyHas, resetProgress as storyReset, current as storyCurrent, chapter as storyChapter, storyCfg, continueCfg as storyContinue, setDiff as storySetDiff, fellTwice as storyFellTwice, progress as storyProgress, CHAPTERS as STORY_CHAPTERS, STORY_CSS } from './story.js';
import { BETA } from './channel.js';
import { ABIL, CAT_ABIL, CAT_NAMES, START_R, EAT_MAX, SWALLOW, pvpOpen } from './monster.js';
import { PALETTES, growthM } from './monsterModel.js';
import { DIFF } from './ai.js';
import { PITCH } from './city.js';
import { clamp, fmtTime, fmtSize, fmtNum, TAU } from './util.js';
import { WEATHERS } from './weather.js';
import { SEA_EDGE0 } from './farsea.js';   /* OPEN SEA */
import { ICON, paintFallback } from './ui_art.js';
import { label as keyLabel } from './keys.js';
import { Coach } from './coach.js';
import { snapPortrait } from './ui_portrait.js';
import { fillPortraits } from './ui_menuart.js';

const $ = (id) => document.getElementById(id);
const roman = ['', 'I', 'II', 'III'];
const fmtLen = fmtDispLen; // ---- SCALE ---- (same text as before up to ~10 km; tier worlds go on to km / AU / light-years)
const dispLocal = (g, m) => (g.tier > 0 ? fmtDispLen(m * dispH(g.player.R, g.tier) / (2.3 * g.player.R)) : fmtDispLen(m)); // a LOCAL length (eat window, distance) as the player's displayed size
const store = { get(k) { try { return JSON.parse(localStorage.getItem(k)); } catch (e) { return null; } }, set(k, v) { try { localStorage.setItem(k, JSON.stringify(v)); } catch (e) {} } };
const ORDER = ['roar', 'dash', 'stomp', 'whirl', 'breath'];   // the five verbs on the bar; the passive (regen, Verdant Skin) lives on the hero's health widget
const FOOD = { roar: 'Creatures', dash: 'Vehicles', stomp: 'Buildings', whirl: 'Army', breath: 'Electric' };   /* what fills a claw, in the words of what you see */
const CAT_OF = { roar: 'life', dash: 'vehicle', stomp: 'structure', whirl: 'military', breath: 'energy', regen: 'nature' };
const KEYCAP = { Q: 'Q', SHIFT: 'SHIFT', SPACE: 'SPACE', E: 'E', F: 'F' };
import { FEEL } from './feel.js';
import { menuStars } from './medals.js';
import { pctHud } from './endings.js';
import { TierHud, mapBaseTier } from './tierui.js'; // ---- SCALE ----
import { fmtDispLen, dispH, fmtMult } from './scale.js'; // ---- SCALE ----

// ---- the HUD grows up with the hero: body[data-stage] picks the skin (css), see index.html ----
const STAGES = ['HATCHLING', 'BEAST', 'TITAN', 'COLOSSUS', 'WORLD-EATER', 'COSMIC'];
const formOf = (m) => { const mm = growthM(m.R), f = mm < 0.5 ? 0 : mm < 1.5 ? 1 : mm < 2.5 ? 2 : 3; return Math.max(f, m.maxForm || 0); };
const stageOf = (g, P) => { const t = g.tier | 0; if (t >= 4) return 5; if (t === 3) return 4; if (t >= 1) return 3; const f = formOf(P); return f >= 3 ? 2 : f >= 1 ? 1 : 0; };
// DOM writes only when the value changed (the HUD ticks at 12 Hz; most ticks change nothing)
const put = (el, v) => { if (el._t !== v) { el._t = v; el.textContent = v; } };
const sv = (el, k, v) => { const c = el._s || (el._s = {}); if (c[k] !== v) { c[k] = v; el.style.setProperty(k, v); } };
const cls = (el, v) => { if (el._c !== v) { el._c = v; el.className = v; } };
// a spiked collar: 18 teeth, in % of the box (clip-path)
const SPIKES = (() => { const n = 18, p = []; for (let i = 0; i < n * 2; i++) { const a = (i / (n * 2)) * TAU - Math.PI / 2, r = i % 2 ? 39 : 50; p.push((50 + Math.cos(a) * r).toFixed(1) + '% ' + (50 + Math.sin(a) * r).toFixed(1) + '%'); } return 'polygon(' + p.join(',') + ')'; })();
const PT_HTML = '<div class="pt-in"><canvas width="128" height="128"></canvas><svg class="pt-cr" viewBox="0 0 100 100" aria-hidden="true"><path d="M58 0 52 17 62 30 50 44 57 58M62 30 80 36 100 30M50 44 30 50 22 66 0 70M30 50 24 34"/><path class="w" d="M58 0 52 17 62 30 50 44 57 58M62 30 80 36 100 30M50 44 30 50 22 66 0 70M30 50 24 34"/><path d="M40 100 46 84 38 72M46 84 64 78 70 100"/></svg><i class="pt-fx"></i></div><div class="pt-ko"><i></i><i></i><i></i></div>';
const HP_HTML = '<i class="hp-lag"></i><i class="hp-fill"></i><i class="hp-heal"></i><i class="hp-seg"></i><div class="hp-ko"><span>DOWN!</span></div>';
const rgba = (hex, a) => { const n = parseInt(String(hex).replace('#', ''), 16) || 0; return `rgba(${(n >> 16) & 255},${(n >> 8) & 255},${n & 255},${a})`; };

/* SURVIVAL: body class (hides the monster-only HUD), touch button labels and the hint, swapped back for every other mode */
const SURV_LB = { bite: 'DIVE', breath: 'SPRINT', stomp: 'JUMP', dash: 'CROUCH', whirl: 'USE', roar: 'FLARE' }; let survOrig = null;
function survUi(on, two) {
  document.body.classList.toggle('surv', on); const hint = $('h-hint');
  if (!survOrig) { survOrig = { hint: hint ? hint.innerHTML : '', lb: {} }; document.querySelectorAll('#t-arc .tb').forEach((b) => { const s = b.querySelector('s'); if (s) survOrig.lb[b.dataset.a] = s.textContent; }); }
  document.querySelectorAll('#t-arc .tb').forEach((b) => { const s = b.querySelector('s'), a = b.dataset.a, ic = a === 'dash' ? b.querySelector('i') : null; if (ic) { if (survOrig.ic === undefined) survOrig.ic = ic.innerHTML; ic.innerHTML = on ? '▾' : survOrig.ic; } if (!s) return; if (s.textContent === '' && !survOrig.lb[a]) survOrig.lb[a] = s.textContent; s.textContent = on && SURV_LB[a] ? SURV_LB[a] : survOrig.lb[a] ?? s.textContent; });
  if (hint) hint.innerHTML = on ? '<kbd>Left click</kbd> Dive aside<br>' + [['dash', 'Sprint'], ['stomp', 'Jump'], ['dive', 'Crouch and hide (hold)'], ...(two ? [] : [['roar', 'Throw a flare'], ['whirl', 'Car alarm, manhole']])].map(([k, t]) => `<kbd data-key="${k}">${keyLabel(k)}</kbd> ${t}`).join('<br>') : survOrig.hint;
}
export class HUD {
  constructor() {
    this.root = $('hud'); this.acc = 0; this.mapAcc = 0; this.hintT = 0; this.slots = {}; this.rows = {}; this.mapBase = null; this.built = false; this.clock = 0; this.stage = -1; this.ws = [];
    this.mapC = $('h-map'); this.mapX = this.mapC.getContext('2d'); this.mapW = this.mapC.width; this.mapK = 1; this.toasts = [];
    this.buildHealth(); this.buildAbilityBar(); this.bindPause(); this.tierUI = new TierHud(); this.coach = new Coach(); // ---- SCALE ----
    if (!document.body.dataset.stage) document.body.dataset.stage = '2';
  }
  // ---------------- health widgets ----------------
  /** the hero's widget (static markup in index.html: #h-size > #h-pt, #h-name, #h-hp, #h-height, #h-eat) */
  buildHealth() {
    const el = $('h-size'), pt = $('h-pt'); pt.innerHTML = PT_HTML + '<div class="pt-lv"></div><div class="pt-rg" title="Verdant Skin">' + ICON.regen + '<u><i></i><i></i><i></i></u></div>'; $('h-hp').innerHTML = HP_HTML;
    const sp = document.createElement('div'); sp.className = 'pt-sp'; sp.innerHTML = '<i></i>'; sp.firstChild.style.clipPath = SPIKES; el.insertBefore(sp, pt);
    this.me = { el, pt, cv: pt.querySelector('canvas'), lv: pt.querySelector('.pt-lv'), rg: pt.querySelector('.pt-rg'), base: 'hw me' };
    this.slots.regen = { el: this.me.rg };   // flashSlot('regen') pops the leaf
    this.foes = $('h-foes');
  }
  /** a rival's widget (top right) */
  foeWidget(m) {
    const el = document.createElement('div'); el.className = 'hw foe'; el.style.setProperty('--fc', m.pal.ui);
    el.innerHTML = `<div class="pt">${PT_HTML}<div class="pt-rel"></div></div><div class="hw-nm"></div><div class="hp">${HP_HTML}</div><div class="hw-rel"><em></em><b></b></div>`;
    const w = { el, pt: el.firstChild, cv: el.querySelector('canvas'), rel: el.querySelector('.pt-rel'), nm: el.querySelector('.hw-nm'), tag: el.querySelector('.hw-rel em'), sz: el.querySelector('.hw-rel b'), base: 'hw foe' };
    w.nm.textContent = m.name; return w;
  }
  /** bind a widget to its monster: colours, fallback face, fresh state */
  bindW(w, m) {
    w.m = m; w.pct = -1; w.hitN = 0; w.hitT = -9; w.healT = -9; w.hurt0 = m.lastHurt; w.snapKey = ''; w.snapAt = 0; w.fails = 0; w.el._c = null;
    const c = m.pal.colors || {}, hx = (v, d) => (typeof v === 'number' ? '#' + v.toString(16).padStart(6, '0') : v || d);
    w.pt.style.setProperty('--pc', m.pal.ui); w.pt.style.setProperty('--pg', rgba(m.pal.ui, 0.6)); w.pt.style.setProperty('--pb1', rgba(m.pal.ui, 0.5)); w.pt.style.setProperty('--pb2', hx(c.dark, '#07161b'));
    try { paintFallback(w.cv, m.pal, m.palKey); } catch (e) {}
  }
  /** one widget, one tick: health bar (instant drop, the lost chunk drains after it), hit shake, heal shimmer, low pulse, down, dead */
  tickW(w, g) {
    const m = w.m, now = this.clock, hp = m.alive ? clamp(m.hp === undefined ? 1 : m.hp, 0, 1) : 0, pct = Math.round(hp * 100);
    let hit = m.lastHurt !== w.hurt0 && m.alive; w.hurt0 = m.lastHurt;
    if (pct !== w.pct) { if (w.pct >= 0 && pct < w.pct - 1) hit = true; else if (w.pct >= 0 && pct > w.pct && m.alive) w.healT = now; w.pct = pct; w.el.style.setProperty('--hp', pct); w.el.style.setProperty('--lag', pct); }
    if (hit && now - w.hitT > 0.22) { w.hitT = now; w.hitN ^= 1; }
    const ko = m.alive && m.downed > 0;
    cls(w.el, w.base + (hp > 0.6 ? ' h3' : hp > 0.3 ? ' h2' : ' h1') + (now - w.hitT < 0.4 ? (w.hitN ? ' hit1' : ' hit2') : '') + (now - w.healT < 0.9 && !ko ? ' heal' : '') + (ko ? ' ko' : '') + (m.alive ? '' : ' dead') + (w.rc ? ' ' + w.rc : ''));
  }
  /** portraits: the monster's real face, rendered once per form (and per world scale: the light changes); the painted glyph stays until a snapshot succeeds */
  tickPortraits(g) {
    if (this.snapBusy) return;
    for (const w of this.ws) {
      const m = w.m; if (!m.alive || !m.model || w.fails > 3) continue; const key = (m.model.kz && m.model.kz.cur ? 'k' + m.model.kz.f : m.model.form | 0) + '|' + (g.tier | 0);   /* KAIJU: re-shot when the GLB form is swapped in (it can come a little after the evolution) */
      if (key === w.snapKey) continue; if (w.wantKey !== key) { w.wantKey = key; w.snapAt = this.clock + (w.snapKey ? 1.6 : 0.6); w.fails = 0; }   // an evolution: wait for the new body to settle
      if (this.clock < w.snapAt) continue;
      this.snapBusy = true; const done = (ok) => { this.snapBusy = false; if (ok) w.snapKey = key; else { w.fails++; w.snapAt = this.clock + 2; } };
      let p = null; try { p = snapPortrait(g, m, w.cv); } catch (e) { p = null; }
      if (p && p.then) p.then(done, () => done(false)); else done(!!p);
      return;   // one snapshot at a time; the read-back is asynchronous
    }
  }
  setStage(s, quiet) {
    if (s === this.stage) return; const up = s > this.stage && this.stage >= 0; this.stage = s; document.body.dataset.stage = s; this.me.lv.textContent = STAGES[s]; this.me.pt.style.setProperty('--gs', s);
    if (up && !quiet) { const r = this.root; r.classList.remove('stage-pop'); void r.offsetWidth; r.classList.add('stage-pop'); clearTimeout(this.stageTo); this.stageTo = setTimeout(() => r.classList.remove('stage-pop'), 1500); }   // a beat of drama; nothing is hidden and input never waits on it
  }
  buildAbilityBar() {
    const bar = $('h-abil'); bar.innerHTML = '';
    for (const id of ORDER) {
      const A = ABIL[id]; const d = document.createElement('div'); d.className = 'slot locked'; d.dataset.id = id; const k = KEYCAP[A.key] || A.key;
      d.innerHTML = `<div class="sl-t"><div class="pb"></div><div class="ic">${ICON[id]}</div><div class="cdo"></div><div class="cdn"></div><u class="lk">${ICON.lock}</u></div><div class="key${k.length > 1 ? ' w' : ''}">${k}</div><div class="pips"><i></i><i></i><i></i></div><div class="nm">${id === 'roar' ? 'Atomic' : A.name.split(' ').pop()}</div><div class="need"><span class="cat">${FOOD[id]}</span> <b class="n">0/${A.th[0]}</b></div>`;
      bar.appendChild(d); this.slots[id] = { el: d, ic: d.querySelector('.ic'), pips: d.querySelectorAll('.pips i'), cdo: d.querySelector('.cdo'), cdn: d.querySelector('.cdn'), n: d.querySelector('.n'), pb: d.querySelector('.pb'), base: 'slot' };
    }
  }
  bindPause() {}
  /** the caps on the claws: the player's own keys (js/keys.js), or the gamepad's buttons while one is in use */
  keyCaps() { const pad = this.game && this.game.pad; for (const id of ORDER) { const k = this.slots[id].el.querySelector('.key'), kb = keyLabel(id); k.dataset.kb = kb; k.textContent = pad && pad.on ? pad.glyph(id) : kb; k.classList.toggle('w', k.textContent.length > 1); } }
  /* STORY: the story object is made after reset(), so game.begin() calls this again once it exists (or is gone) */
  modeLabel(g) { put($('h-mode'), g.cfg.story && g.story && g.story.ch ? `CHAPTER ${g.story.ch.n} · ${g.story.ch.title}` : { duel: 'DUEL', solo: 'SOLO FEAST', free: 'FREE PLAY', survival: 'SURVIVAL' }[g.cfg.mode] || ''); }
  reset(g) {
    this.game = g; this.hintT = 0; this.clock = 0; $('h-feed').innerHTML = ''; $('h-toast').innerHTML = ''; this.rows = {}; $('h-versus').innerHTML = ''; this.lastLvl = {}; this._rects = null;
    for (const id of ORDER) { const s = this.slots[id]; s.el._c = null; s.el.className = 'slot locked'; s.was = false; s.cdn._t = null; s.cdn.textContent = ''; }
    this.root.style.setProperty('--acc', g.player.pal.ui); this.root.classList.remove('low', 'stage-pop'); this.rgL = -1;
    this.stage = -1; this.setStage(stageOf(g, g.player), true); this.setForm(g.player);
    this.modeLabel(g);
    survUi(g.cfg.mode === 'survival', !!g.cfg.coop);
    // widgets: the hero, then one per rival
    this.foes.innerHTML = ''; this.ws = [this.me]; this.bindW(this.me, g.player); let n = 0;
    for (const m of g.monsters) { if (m === g.player) continue; const w = this.foeWidget(m); this.foes.appendChild(w.el); this.bindW(w, m); this.ws.push(w); this.rows[m.id] = w; n++; }
    this.foes.className = 'n' + n; for (const w of this.ws) this.tickW(w, g);
    this.buildMapBase(g); this.tierUI.reset(g); this.coach.reset(g); this.coachT = 0; // ---- SCALE ----
  }
  tierChanged(g, from, to, K) {
    // ---- ONE WORLD ---- a seamless re-base (K given) keeps the map: the old map becomes the close-up of the home patch, the view zooms out as the hero grows (drawIsleMap)
    if (K && g.world.isles) this.seamMap(g, K); else this.buildMapBase(g);
    this.tierUI.update(g, true); if (g.player) { this.setForm(g.player); this.setStage(stageOf(g, g.player)); }
  } // ---- SCALE ---- after an ascension: new minimap, chip, dots
  showHud(on) { this.root.classList.toggle('hidden', !on); document.body.classList.toggle('playing', on); }
  showPause(p) { $('pause').classList.toggle('hidden', !p); if (p) { const g = this.game, c = g && g.story && g.story.checkCfg ? g.story.checkCfg() : null; $('p-check').classList.toggle('hidden', !c); }   /* STORY: the last checkpoint */ }
  setMuted(m) { if (this.game && this.game.state === 'play') this.feed(m ? 'Sound off' : 'Sound on'); }
  setForm(m) { const fm = m.pal.forms[formOf(m)]; put($('h-name'), document.body.classList.contains('touch') ? fm : `${m.name} · ${fm}`); }   // phones: the form title alone (the full line was clipped)
  get feel() { return FEEL; } // the game reaches the Katamari-feel layer through hud.feel (optional-chained there)
  // toasts / banners are routed through the feel.js director (own container under the timer; queue, merge, rate cap)
  toast(title, sub = '', cls = '') { FEEL.toast(title, sub, cls); }
  banner(t) { FEEL.banner(t); }
  feed(line) { const box = $('h-feed'); const d = document.createElement('div'); d.textContent = line; box.appendChild(d); while (box.children.length > 6) box.removeChild(box.firstChild); setTimeout(() => d.classList.add('out'), 2200); setTimeout(() => d.remove(), 2800); }
  flashSlot(id) { const s = this.slots[id]; if (!s) return; s.el.classList.remove('flash'); void s.el.offsetWidth; s.el.classList.add('flash'); }

  // ---------------- per-frame ----------------
  update(g, dt) {
    const P = g.player; this.acc += dt; this.mapAcc += dt; this.hintT += dt; this.clock += dt;
    this.updateArrow(g); if (g.coop) g.coop.frame(this, dt);   /* co-op: the friend's marker, downed / revive / spectator overlays (js/coop.js) */
    if (this.acc < 0.08) return; this.acc = 0;
    const R = P.R, touch = document.body.classList.contains('touch');
    if (P.human) { this.survTick(g, P); return; }   /* SURVIVAL: its own readout */
    FEEL.readout(g, P); put($('h-eat'), (touch ? 'Eats up to ' : 'Eats things up to ') + dispLocal(g, EAT_MAX * R)); this.tierUI.update(g); // ---- SCALE ----
    const u = Math.log(R / START_R) / Math.log(1.18), gp = Math.round((u - Math.floor(u)) * 100); sv($('h-grow'), 'width', gp + '%'); sv(this.me.pt, '--grow', gp);   // the ring round the hero's face fills toward the next growth step
    const tl = g.timeLeft; const sp = g.cfg.story && g.story && tl === Infinity ? g.story.prog : null;   /* a story chapter has no clock: the top panel counts its objectives */
    const tEl = $('h-timer'); put(tEl, sp ? sp.done + '/' + sp.n : tl === Infinity ? fmtTime(g.elapsed) : fmtTime(tl)); const dg = tl < 30 && tl !== Infinity; if (tEl._d !== dg) { tEl._d = dg; tEl.classList.toggle('danger', dg); }
    // the bar slides to a new value (the world grows when the hero does: the share eaten falls, it does not snap)
    const pctNow = g.worldPctShown ? g.worldPctShown() : g.worldPct(); /* ---- CINE ---- the real share (endings.js) */ this.pctShown = this.pctShown === undefined || Math.abs(pctNow - this.pctShown) < 0.004 ? pctNow : this.pctShown + (pctNow - this.pctShown) * 0.12; const pct = this.pctShown;
    if (sp) { sv($('h-world'), 'width', (sp.n ? sp.done / sp.n * 100 : 0).toFixed(1) + '%'); put($('h-pct'), sp.done >= sp.n ? 'objectives complete' : 'objectives'); } else
    { const ph = pctHud(g, pct); /* endings.js: the universe stage counts to the star ending's 80 % */ sv($('h-world'), 'width', (ph.bar * 100).toFixed(1) + '%'); put($('h-pct'), ph.txt); }
    // stage (the skin follows the hero's form, then the world scale) + the form title
    const st = stageOf(g, P); if (st !== this.stage) { this.setStage(st); this.setForm(P); } else if ((this.fmK | 0) !== formOf(P) + 1) { this.fmK = formOf(P) + 1; this.setForm(P); }
    // rivals: who eats whom
    const open = pvpOpen(g);
    for (let i = 1; i < this.ws.length; i++) {
      const w = this.ws[i], m = w.m, ratio = P.R / m.R; let tag, rc, badge;
      if (!m.alive) { tag = 'DEVOURED'; rc = ''; badge = ICON.skull; } else if (!open) { tag = 'TRUCE'; rc = 'truce'; badge = ratio >= 1 ? ICON.down : ICON.up; } else if (m.hidden) { tag = 'OUT OF SIGHT'; rc = 'big'; badge = ICON.up; }
      else if (ratio >= SWALLOW) { tag = m.subm && !P.subm ? 'DIVE AFTER IT!' : 'SWALLOW IT!'; rc = 'prey'; badge = ICON.bite; } else if (ratio <= 1 / SWALLOW) { tag = 'RUN!'; rc = 'danger'; badge = ICON.skull; }
      else if (ratio >= 1) { tag = `${ratio.toFixed(2)}× · need ${SWALLOW}×`; rc = 'small'; badge = ICON.down; } else { tag = `${(1 / ratio).toFixed(2)}× your size`; rc = 'big'; badge = ICON.up; }
      w.rc = rc; put(w.tag, tag); put(w.sz, m.alive ? (g.tier > 0 ? fmtDispLen(dispH(m.R, g.tier)) : fmtSize(m.R)) : '—'); if (w.rel._b !== badge) { w.rel._b = badge; w.rel.innerHTML = badge; }
    }
    for (const w of this.ws) this.tickW(w, g);
    const low = P.alive && (P.hp === undefined ? 1 : P.hp) < 0.3; if (this.root._low !== low) { this.root._low = low; this.root.classList.toggle('low', low); }
    this.tickPortraits(g);
    // the passive on the hero's portrait: Verdant Skin level (leaf + pips) and the progress toward the next level (ring)
    { const A = ABIL.regen, L = P.lvl.regen | 0, cnt = P.cnt[CAT_OF.regen] || 0, next = L >= 3 ? A.th[2] : A.th[L], prev = L === 0 ? 0 : A.th[L - 1]; cls(this.me.rg, 'pt-rg l' + L + (this.me.rg.classList.contains('flash') ? ' flash' : '')); sv(this.me.rg, '--rp', L >= 3 ? 100 : Math.round(clamp((cnt - prev) / (next - prev), 0, 1) * 100));
      if (this.rgL >= 0 && L > this.rgL) this.flashSlot('regen'); this.rgL = L; }
    // abilities
    for (const id of ORDER) {
      const A = ABIL[id], s = this.slots[id], L = P.lvl[id], cnt = P.cnt[CAT_OF[id]];
      for (let i = 0; i < 3; i++) { const on = i < L; if (s.pips[i]._on !== on) { s.pips[i]._on = on; s.pips[i].classList.toggle('on', on); } }
      const next = L >= 3 ? A.th[2] : A.th[L]; const prev = L === 0 ? 0 : A.th[L - 1]; let nt = L >= 3 ? 'MAX' : `${Math.floor(cnt)}/${next}`; let szg = false; if (L < 3 && P.abilityNext) { const nx = P.abilityNext(id); if (nx && nx.countOk) { nt = nx.sizeOk ? 'soon' : 'size ' + fmtSize(nx.R); szg = true; } } put(s.n, nt); /* count met: show what still gates it (size, or the queue between brand-new verbs) instead of an over-threshold count; the category label hides so the line never wraps */ sv(s.pb, 'height', (L >= 3 ? 0 : Math.round(clamp((cnt - prev) / (next - prev), 0, 1) * 100)) + '%');
      let p = 0, ready = L > 0, sec = '';
      if (id === 'breath') { p = L > 0 ? 1 - P.heat : 0; ready = L > 0 && P.heatLock <= 0 && P.heat > 0.1; } else { p = L > 0 ? clamp(P.cd[id] / (P.cdMax[id] || 1), 0, 1) : 0; ready = L > 0 && P.cd[id] <= 0; if (L > 0 && P.cd[id] > 0.05) sec = P.cd[id] < 9.5 ? String(Math.ceil(P.cd[id])) : P.cd[id] >= 60 ? Math.floor(Math.ceil(P.cd[id]) / 60) + ':' + String(Math.ceil(P.cd[id]) % 60).padStart(2, '0') : String(Math.round(P.cd[id])); }
      sv(s.cdo, '--p', Math.round(p * 100)); put(s.cdn, sec);
      const act = (id === 'breath' && P.breathOn) || (id === 'dash' && P.dashT > 0) || (id === 'whirl' && P.whirlT > 0);
      if (ready && !s.was && s.seen) { s.popT = this.clock; if (id === 'roar' && L > 0 && !P.human) { if (P.palKey === 'ferrox' && this.game && this.game.audio) this.game.audio.play('botready', null, null, 1); this.toast('ATOMIC BREATH READY', this.game && this.game.touchMode ? 'Tap ☢ to charge it' : 'Press Q to charge it', 'ability'); this.flashSlot('roar'); } } s.was = ready; s.seen = true;   // back off cooldown: a pop you can feel in the corner of your eye
      cls(s.el, 'slot' + (L === 0 ? ' locked' : '') + (szg ? ' szgate' : '') + (ready ? ' ready' : '') + (act ? ' active' : '') + (this.clock - (s.popT === undefined ? -9 : s.popT) < 0.5 ? ' pop' : '') + (s.el.classList.contains('flash') ? ' flash' : ''));
    }
    sv($('h-hint'), 'opacity', '0'); this.coach.tick(g, Math.min(0.5, Math.max(0, this.clock - (this.coachT || 0)))); this.coachT = this.clock;   /* the first steps are taught one line at a time (js/coach.js); the box of keys is Survival's */
    if (this.mapAcc > 0.12) { this.mapAcc = 0; this.drawMap(g); }
  }
  survTick(g, P) {   /* SURVIVAL HUD: stamina, the clock, and what each monster is doing about you */
    const tl = g.timeLeft, tEl = $('h-timer'); put(tEl, fmtTime(Math.max(0, tl))); const dg = tl < 30; if (tEl._d !== dg) { tEl._d = dg; tEl.classList.toggle('danger', dg); }
    const T = g.cfg.timer || 1, done = clamp(g.elapsed / T, 0, 1); sv($('h-world'), 'width', (done * 100).toFixed(1) + '%'); put($('h-pct'), `${fmtTime(Math.max(0, tl))} left to survive`);
    sv($('h-grow'), 'width', Math.round(P.stamina * 100) + '%'); sv(this.me.pt, '--grow', Math.round(P.stamina * 100)); put($('h-eat'), P.winded > 0 ? 'Out of breath!' : P.inWater ? 'Swimming' : `Stamina ${Math.round(P.stamina * 100)}%`);
    put($('h-height'), fmtSize(P.R));
    const open = pvpOpen(g);
    for (let i = 1; i < this.ws.length; i++) {
      const w = this.ws[i], m = w.m; let tag, rc, badge; const d = Math.hypot(m.x - P.x, m.z - P.z) - 0.5 * m.R, hunting = m.brain && m.brain.prey === P && m.brain.huntT > g.t;
      const ct = g.coop && g.coop.tag(g, m, (d) => dispLocal(g, Math.max(0, d))); /* co-op: the friend's panel, monsters hunting the friend */ if (ct) { tag = ct[0]; rc = ct[1]; badge = ICON[ct[2]]; } else if (!m.alive) { tag = 'DEVOURED'; rc = ''; badge = ICON.skull; } else if (m.intro > 0) { tag = (m.ent && m.ent.tag) || 'RISING' /* ENTRANCE: ARRIVING while it walks or drifts in, WAKING while it stands; only the rise from the water is RISING */; rc = 'truce'; badge = ICON.up; } else if (hunting) { tag = 'HUNTING YOU!'; rc = 'danger'; badge = ICON.skull; } else if (m.brain && m.brain.sniff && m.alive) { tag = (m.brain.sniff.lure ? 'LURED AWAY · ' : 'SEARCHING · ') + dispLocal(g, Math.max(0, d)); rc = m.brain.sniff.lure ? 'truce' : 'danger'; badge = ICON.skull; } else if (d < 25 + 3 * m.R) { tag = 'NEAR YOU · ' + dispLocal(g, Math.max(0, d)); rc = 'danger'; badge = ICON.skull; } else { tag = (open ? 'ON THE PROWL · ' : 'FEEDING · ') + dispLocal(g, d); rc = 'big'; badge = ICON.up; }
      w.rc = rc; put(w.tag, tag); put(w.sz, m.alive ? fmtSize(m.R) : '—'); if (w.rel._b !== badge) { w.rel._b = badge; w.rel.innerHTML = badge; }
    }
    for (const w of this.ws) this.tickW(w, g);
    const low = P.alive && P.hp < 0.3; if (this.root._low !== low) { this.root._low = low; this.root.classList.toggle('low', low); }
    this.tickPortraits(g);
    if (this.mapAcc > 0.12) { this.mapAcc = 0; this.drawMap(g); }
    const hint = $('h-hint'), ho = this.hintT < 20 ? (this.hintT > 16 ? ((20 - this.hintT) / 4).toFixed(2) : '1') : '0'; sv(hint, 'opacity', ho);
    if (g.evac && g.evac.hud) g.evac.hud(this, $); if (g.coop) g.coop.hud(this); /* ---- CINE ---- the evacuation's countdown, distance and landing-zone marker (js/evac.js) */
  }
  updateArrow(g) {
    const a = $('h-arrow'); const P = g.player; let best = null, bd = 1e9; for (const m of g.monsters) { if (m === P || !m.alive || m.intro > 0 || m.human || m.hidden /* js/instinct.js: it lies in wait, or has slipped away */) continue; const d = Math.hypot(m.x - P.x, m.z - P.z) * (m.leftBehind ? 4 : 1); if (d < bd) { bd = d; best = m; } }
    if (!best || (g.scale && g.scale.lastSwap && g.elapsed - g.scale.lastSwap.t < 5)) { this.arrowM = null; if (a._o !== 0) { a._o = 0; a.style.opacity = 0; } return; } // ---- SCALE ---- the rival arrow steps aside while the ascension banner is up (they overlapped on phones)
    const cam = g.camera, v = this._v || (this._v = new (cam.position.constructor)()); v.set(best.x, best.y + best.R * 1.4, best.z).project(cam);
    const behind = v.z > 1; let x = v.x, y = v.y; if (behind) { x = -x; y = -y; } const off = behind || Math.abs(x) > 0.92 || Math.abs(y) > 0.88;
    if (!off) { this.arrowM = null; if (a._o !== 0) { a._o = 0; a.style.opacity = 0; } return; }
    const ang = Math.atan2(y, x), m = Math.max(Math.abs(x), Math.abs(y), 0.001); const ex = clamp(x / m * 0.93, -0.93, 0.93), ey = clamp(y / m * 0.86, -0.86, 0.86);
    const W = window.innerWidth || 1, H = window.innerHeight || 1; let fx = ex * 0.5 + 0.5, fy = 0.5 - ey * 0.5;
    // keep the pointer off the HUD panels (rects re-read once a second, never per frame): park it just past the panel's inner edge
    if (!this._rects || this.clock - this._rT > 1 || this._rW !== W) { this._rT = this.clock; this._rW = W; this._rects = []; for (const id of ['h-map', 'h-foes', 'h-size', 'story-obj' /* STORY the goals panel, under the size plate */, 'h-top', 'h-abil', 'frz' /* the frenzy panel lay over the rival's tag */]) { try { const r = document.getElementById(id).getBoundingClientRect(); if (r.width > 10 && r.height > 10) this._rects.push(r); } catch (e) {} } }
    for (const r of this._rects) { const px = fx * W, py = fy * H; if (px > r.left - 70 && px < r.right + 70 && py > r.top - 34 && py < r.bottom + 40) fy = r.top > H * 0.5 ? Math.max(0.08, (r.top - 56) / H) : Math.min(0.92, (r.bottom + 46) / H); }
    a._o = 1; a.style.opacity = 1; a.style.left = (fx * 100).toFixed(2) + '%'; a.style.top = (fy * 100).toFixed(2) + '%'; a.style.setProperty('--r', (-ang + Math.PI / 2) + 'rad'); { const mk = g.story && g.story.marks; a.style.setProperty('--c', (mk && mk.colFor && mk.colFor(best)) || best.pal.ui); this.arrowM = best; if (mk && mk.hideFor) mk.hideFor(best); } /* STORY a rival a goal is about: the tag takes the goal's colour and is its one marker while it is out of view (story_marks.js leaves its pin off) */ a.style.setProperty('--k', (ex / 0.93).toFixed(2));
    put(a.firstElementChild, best.name + ' · ' + dispLocal(g, bd)); // ---- SCALE ----
  }
  // ---------------- minimap ----------------
  buildMapBase(g) {
    this.isleMap = null; this.pctShown = undefined;
    if (g.tier > 0 && g.world.isles) { this.seamMap(g, 0); return; }
    if (g.tier > 0) { const o = mapBaseTier(g, this.mapW * 2); this.mapExt = o.ext; this.mapS = o.s / 2; this.mapBaseCanvas = o.canvas; this.mapBlocks = new Map(); this.mapT = 0; return; } // ---- SCALE ---- tier worlds: macro texture / height field, no buildings
    const S = this.mapW, W = g.world, ext = W.R0 * 1.42; this.mapExt = ext; this.mapS = S / (2 * ext);
    const b = (this.mapBase = document.createElement('canvas')); b.width = b.height = S * 2; const c = b.getContext('2d'); c.scale(2, 2);
    const gr = c.createRadialGradient(S / 2, S / 2, S * 0.1, S / 2, S / 2, S * 0.72); gr.addColorStop(0, '#0f5a78'); gr.addColorStop(1, '#06223a'); c.fillStyle = gr; c.fillRect(0, 0, S, S);
    const toM = (x, z) => [(x + ext) * this.mapS, (z + ext) * this.mapS];
    const path = (rf) => { c.beginPath(); for (let i = 0; i <= 160; i++) { const th = (i / 160) * TAU, r = W.coastR(th) * rf; const [px, pz] = toM(Math.cos(th) * r, Math.sin(th) * r); i ? c.lineTo(px, pz) : c.moveTo(px, pz); } c.closePath(); };
    path(1.04); c.fillStyle = '#2a8aa0'; c.fill(); path(1.0); c.fillStyle = '#c8b98a'; c.fill(); path(0.93); c.fillStyle = '#3f6f45'; c.fill(); path(0.72); c.fillStyle = '#4c7d50'; c.fill();
    this.mapBlocks = new Map(); for (const b2 of g.city.buildings) { const k = Math.round(b2.cx / PITCH) + ',' + Math.round(b2.cz / PITCH); let o = this.mapBlocks.get(k); if (!o) this.mapBlocks.set(k, (o = { x: Math.round(b2.cx / PITCH) * PITCH, z: Math.round(b2.cz / PITCH) * PITCH, bs: [], f: 1 })); o.bs.push(b2); }
    this.mapBaseCanvas = b; this.mapT = 0;
  }
  // ---- ONE WORLD ---- the map of a sea world. One canvas of the whole sea (islands by height), drawn through a view (centre + half extent) that starts as exactly the
  // previous map and widens with the hero's size; the previous map itself stays on top of its patch as the close-up (inset) while that patch is large on screen.
  seamMap(g, K) {
    const W = g.world, S = this.mapW, old = this.isleMap, P = g.player;
    const inset = K ? { cv: old ? old.cv : this.mapBaseCanvas, ext: (old ? old.E : this.mapExt) * K, blocks: old ? null : this.mapBlocks, K, isl: W.home || null } : null;
    const ext = K ? (old ? old.ext : this.mapExt) * K : Math.max(8, (W.home ? W.home.rad : 10) * 1.3);
    this.isleMap = { W, E: W.E, N: 640, cv: null, inset, ext, cx: old ? old.cx * K : 0, cz: old ? old.cz * K : 0, ext0: ext, R0: P ? P.R : 1.4, dead: -1 };
    this.mapBlocks = inset && inset.blocks ? inset.blocks : new Map(); this.mapT = 0; this.paintIsleMap();
  }
  paintIsleMap() {
    const M = this.isleMap, W = M.W, N = M.N, cv = M.cv || (M.cv = document.createElement('canvas')); cv.width = cv.height = N; const c = cv.getContext('2d'), u = W.unit || 1, s = N / (2 * M.E);
    c.fillStyle = '#06223a'; c.fillRect(0, 0, N, N); let dead = 0;
    for (const o of W.isles) {
      if (o.dead) { dead++; continue; }
      const x0 = Math.max(0, Math.floor((o.cx - o.ext + M.E) * s)), x1 = Math.min(N - 1, Math.ceil((o.cx + o.ext + M.E) * s)), z0 = Math.max(0, Math.floor((o.cz - o.ext + M.E) * s)), z1 = Math.min(N - 1, Math.ceil((o.cz + o.ext + M.E) * s)); if (x1 < x0 || z1 < z0) continue;
      const img = c.getImageData(x0, z0, x1 - x0 + 1, z1 - z0 + 1), d = img.data, w = x1 - x0 + 1;
      for (let j = z0; j <= z1; j++) for (let i = x0; i <= x1; i++) {
        const h = o.h((i + 0.5) / s - M.E, (j + 0.5) / s - M.E) / (u * (o.vk || 1)); if (h < -6) continue; const q = ((j - z0) * w + (i - x0)) * 4;
        let r, gg, b; if (h < 0.2) { r = 42; gg = 138; b = 160; } else if (h < 2) { r = 200; gg = 185; b = 138; } else if (h < 30) { r = 63 + (h > 9 ? 13 : 0); gg = 111 + (h > 9 ? 14 : 0); b = 69 + (h > 9 ? 11 : 0); } else { r = 120; gg = 118; b = 108; }
        d[q] = r; d[q + 1] = gg; d[q + 2] = b; d[q + 3] = 255;
      }
      c.putImageData(img, x0, z0);
    }
    M.dead = dead;
  }
  drawIsleMap(g, c, S) {
    const M = this.isleMap, W = M.W, P = g.player, f = P && P.alive ? P : (g.monsters.find((m) => m.alive) || P);
    let dead = 0; for (const o of W.isles) if (o.dead) dead++; if (dead !== M.dead) this.paintIsleMap();
    // the view: wider with the hero's size, never losing the hero, never leaving the sea
    let nr = 1e9; for (const o of W.isles) if (!o.dead) nr = Math.min(nr, Math.max(0, Math.hypot(o.cx - f.x, o.cz - f.z) - o.rad) + 0.4 * o.rad); const want = clamp(Math.max(M.ext0 * Math.pow(Math.max(1, f.R / M.R0), 1.25), nr < 1e9 ? 2.2 * nr : 0 /* out at sea it widens until the nearest land is on it: it was an empty blue disc */), M.ext0, M.E); M.ext += (want - M.ext) * 0.06;
    const dx = f.x - M.cx, dz = f.z - M.cz, d = Math.hypot(dx, dz), lim = 0.55 * M.ext; if (d > lim) { const k = (d - lim) / d; M.cx += dx * k * 0.3; M.cz += dz * k * 0.3; }
    const cl = Math.max(0, M.E - M.ext); M.cx = clamp(M.cx, -cl, cl); M.cz = clamp(M.cz, -cl, cl);
    const s = S / (2 * M.ext); this.mapS = s; this.mapExt = M.ext; this.mapCx = M.cx; this.mapCz = M.cz;
    c.fillStyle = '#06223a'; c.fillRect(0, 0, S, S); c.imageSmoothingEnabled = true;
    const ws = M.N / (2 * M.E); c.drawImage(M.cv, (M.cx - M.ext + M.E) * ws, (M.cz - M.ext + M.E) * ws, 2 * M.ext * ws, 2 * M.ext * ws, 0, 0, S, S);
    const I = M.inset; if (I && !(I.isl && I.isl.dead)) { const a = clamp((I.ext * 14 - M.ext) / (I.ext * 8), 0, 1); if (a > 0.01) { const px = (-I.ext - M.cx + M.ext) * s, pz = (-I.ext - M.cz + M.ext) * s, sz = 2 * I.ext * s; c.globalAlpha = a; c.drawImage(I.cv, px, pz, sz, sz); c.globalAlpha = 1; } }
  }
  drawMapIsles(g, c, S) {
    this.drawIsleMap(g, c, S); const M = this.isleMap, I = M.inset, s = this.mapS, toM = (x, z) => [(x - M.cx + M.ext) * s, (z - M.cz + M.ext) * s];
    // the city blocks of the home patch while it is large enough to read
    if (I && I.blocks && I.blocks.size && !(I.isl && I.isl.dead) && M.ext < I.ext * 5) {
      const K = I.K, bw = (PITCH - 14) * K * s; this.mapT += 0.12; if (this.mapT > 0.5) { this.mapT = 0; for (const o of I.blocks.values()) { let n = 0, n0 = 0; for (const b of o.bs) { n += Math.max(0, b.count); n0 += b.initialCount; } o.f = n0 ? n / n0 : 0; } }
      for (const o of I.blocks.values()) { const [px, pz] = toM(o.x * K, o.z * K); c.fillStyle = `rgba(${Math.round(200 - 140 * (1 - o.f))},${Math.round(190 - 130 * (1 - o.f))},${Math.round(170 - 110 * (1 - o.f))},${0.35 + 0.5 * o.f})`; c.fillRect(px - bw / 2, pz - bw / 2, bw, bw); if (o.f < 0.4) { c.fillStyle = 'rgba(30,20,20,0.5)'; c.fillRect(px - bw / 2, pz - bw / 2, bw, bw); } }
    }
    for (const m of g.monsters) { if (!m.alive || m.hidden) continue; const [px, pz] = toM(m.x, m.z), r = m === g.player ? 5 : 4; c.fillStyle = m.pal.ui; c.shadowColor = m.pal.ui; c.shadowBlur = 8; c.beginPath(); c.arc(px, pz, r, 0, TAU); c.fill(); c.shadowBlur = 0; if (m === g.player) { c.strokeStyle = '#fff'; c.lineWidth = 1.5; c.beginPath(); c.arc(px, pz, r + 2, 0, TAU); c.stroke(); const a = g.camYaw; c.fillStyle = 'rgba(255,255,255,0.18)'; c.beginPath(); c.moveTo(px, pz); c.arc(px, pz, 34, -a + Math.PI / 2 - 0.5 - Math.PI / 2 * 0, -a + Math.PI / 2 + 0.5 - Math.PI / 2 * 0); c.closePath(); } }
    c.restore();
  }
  drawMap(g) {
    const c = this.mapX, S = this.mapW, k = document.body.classList.contains('touch') ? 1 : Math.min(3, Math.max(1, (window.__dmUz || 1) * Math.min(2, window.devicePixelRatio || 1)));   /* as many dots as the map has on the screen */
    if (k !== this.mapK) { this.mapK = k; this.mapC.width = this.mapC.height = Math.round(S * k); } c.setTransform(k, 0, 0, k, 0, 0); c.clearRect(0, 0, S, S); c.save(); c.beginPath(); c.arc(S / 2, S / 2, S / 2 - 1, 0, TAU); c.clip();
    if (this.isleMap) return this.drawMapIsles(g, c, S);
    /* OPEN SEA: out at sea the map zooms out so that the island and the swimmer both stay on it, with the reef banks as pale spots and the reach of the swim as a faint ring */
    const P0 = g.player, F = g.world.far, zw = F && P0 ? Math.max(1, Math.hypot(P0.x, P0.z) / (0.86 * this.mapExt)) : 1; this.mapZ = this.mapZ > 0 && Math.abs(this.mapZ - zw) < 1.5 ? this.mapZ + (zw - this.mapZ) * 0.35 : zw; if (this.mapZ < 1.01) this.mapZ = 1;
    const Z = this.mapZ, ext = this.mapExt * Z, ms = this.mapS / Z, toM = (x, z) => [(x + ext) * ms, (z + ext) * ms], bw = (PITCH - 14) * ms;
    if (Z > 1) {
      c.fillStyle = '#0d3a58'; c.fillRect(0, 0, S, S); const [ox, oz] = toM(0, 0); c.strokeStyle = 'rgba(160,215,235,0.28)'; c.lineWidth = 1.5; c.setLineDash([5, 5]); c.beginPath(); c.arc(ox, oz, SEA_EDGE0 * ms, 0, TAU); c.stroke(); c.setLineDash([]);
      for (const m of F.marks) { if (m.type !== 'bank' && !(m.type === 'mount' && m.top < 130)) continue; const [px, pz] = toM(m.x, m.z), r = Math.max(2.5, m.r * 1.5 * ms); c.fillStyle = m.type === 'bank' ? 'rgba(110,215,205,0.75)' : 'rgba(70,140,170,0.6)'; c.beginPath(); c.arc(px, pz, r, 0, TAU); c.fill(); }
      const w = S / Z; c.save(); c.beginPath(); c.arc(S / 2, S / 2, w / 2 - 1, 0, TAU); c.clip(); c.drawImage(this.mapBaseCanvas, (S - w) / 2, (S - w) / 2, w, w); c.restore();
      if (g.world.guests) for (const q of g.world.guests) { if (q.up <= 0) continue; const [px, pz] = toM(q.cx, q.cz); c.fillStyle = '#c9b27c'; c.beginPath(); c.arc(px, pz, Math.max(2, q.rad * 0.85 * ms), 0, TAU); c.fill(); c.fillStyle = '#5f8f3e'; c.beginPath(); c.arc(px, pz, Math.max(1.2, q.rad * 0.7 * ms), 0, TAU); c.fill(); }
    } else c.drawImage(this.mapBaseCanvas, 0, 0, S, S);
    this.mapT += 0.12; if (this.mapT > 0.5 || !this.mapF) { this.mapT = 0; this.mapF = true; for (const o of this.mapBlocks.values()) { let n = 0, n0 = 0; for (const b of o.bs) { n += b.count; n0 += b.initialCount; } o.f = n0 ? n / n0 : 0; } }
    for (const o of this.mapBlocks.values()) { const [px, pz] = toM(o.x, o.z); c.fillStyle = `rgba(${Math.round(200 - 140 * (1 - o.f))},${Math.round(190 - 130 * (1 - o.f))},${Math.round(170 - 110 * (1 - o.f))},${0.35 + 0.5 * o.f})`; c.fillRect(px - bw / 2, pz - bw / 2, bw, bw); if (o.f < 0.4) { c.fillStyle = 'rgba(30,20,20,0.5)'; c.fillRect(px - bw / 2, pz - bw / 2, bw, bw); } }
    for (const m of g.monsters) { if (!m.alive || m.hidden) continue; const [px, pz] = toM(m.x, m.z), r = m === g.player ? 5 : 4; c.fillStyle = m.pal.ui; c.shadowColor = m.pal.ui; c.shadowBlur = 8; c.beginPath(); c.arc(px, pz, r, 0, TAU); c.fill(); c.shadowBlur = 0; if (m === g.player) { c.strokeStyle = '#fff'; c.lineWidth = 1.5; c.beginPath(); c.arc(px, pz, r + 2, 0, TAU); c.stroke(); const a = g.camYaw; c.fillStyle = 'rgba(255,255,255,0.18)'; c.beginPath(); c.moveTo(px, pz); c.arc(px, pz, 34, -a + Math.PI / 2 - 0.5 - Math.PI / 2 * 0, -a + Math.PI / 2 + 0.5 - Math.PI / 2 * 0); c.closePath(); } }
    if (g.evac && g.evac.map) g.evac.map(c, toM); if (g.events) g.events.map(c, toM); if (g.coop) g.coop.map(c, toM); if (g.story && g.story.police && g.story.police.map) g.story.police.map(c, toM, ms); if (g.story && g.story.marks) g.story.marks.map(c, toM);   /* objective markers */   /* STORY police: the search area */ /* ---- CINE ---- the landing zone on the minimap */
    c.restore();
  }
  // ---------------- end screen ----------------
  showEndSurv(r, g) {   /* SURVIVAL: time survived is the score */
    const S = r.surv, e = $('end'), ev = S.evac || '', beat = !!ev; /* ---- CINE ---- ev: the evacuation after the clock ran out ('escaped' | 'stranded' | 'eaten' | 'died'); any of them beat the clock */ e.classList.remove('hidden'); e.className = 'overlay ' + r.kind + (beat && r.kind !== 'victory' ? ' bitter' : ''); $('e-title').textContent = ev === 'escaped' ? 'ESCAPED' : r.kind === 'victory' ? 'SURVIVED' : beat ? 'OUTLASTED' : S.swallowed ? 'DEVOURED' : 'YOU DIED'; $('e-msg').textContent = beat && r.kind !== 'victory' ? (S.swallowed ? 'You outlasted the clock... not the monsters.' : 'You outlasted the clock, but not the city.') : r.msg;
    const key = 'dm_best_survival_' + (S.timer | 0), best = store.get(key) || { t: 0, won: false }, t = Math.floor(r.time), won = r.kind === 'victory' || beat, isBest = (won && !best.won) || (won === best.won && t > best.t && !won); if ((isBest || (won && !best.won)) && !S.coop) store.set(key, { t: won ? S.timer : t, won });
    const rows = [['Survived', fmtTime(t) + (won ? '' : ` of ${fmtTime(S.timer)}`)], ['Monsters still standing', `${S.left} of ${S.n}`], ['Biggest monster', S.bigName ? `${S.bigName} · ${fmtSize(S.big)}` : '—'], ['Distance run', fmtLen(S.dist)], ['Close calls', fmtNum(S.close)], ...(beat ? [['Evacuation', ev === 'escaped' ? 'Made the helicopter' : ev === 'stranded' ? 'Missed the helicopter' : 'Did not make it']] : []), ['Best', won || best.won ? (won && !best.won ? 'First survival  ★' : 'Survived the full clock') : (isBest ? fmtTime(t) + '  ★ NEW BEST' : fmtTime(best.t))]];
    if (S.coop) { const C = S.coop; $('e-title').textContent = ({ escaped: 'ESCAPED', stranded: 'LEFT BEHIND', eaten: 'DEVOURED', died: 'YOU DIED' })[C.own] || 'CONNECTION LOST'; $('e-msg').textContent = C.line; if (C.mate === 'escaped' && C.own !== 'escaped') e.classList.add('bitter'); rows.splice(rows.length - 1, 1, ['Your friend', C.mateTxt], ['Revives', `${C.given} given · ${C.got} received`]); }   /* co-op: your end, your friend's, the team line */
    $('e-stats').innerHTML = rows.map((x) => `<div${x[0] === 'Best' ? ' class="sc"' : ''}><span>${x[0]}</span><b>${x[1]}</b></div>`).join('');
    this.showHud(false);
  }
  /** the end screen after a lost chapter: from the last checkpoint (if there is one), or from its start */
  endCheck(cfg, lost) { const b = $('e-check'), a = $('e-again'); if (!b) return; b.classList.toggle('hidden', !cfg); a.classList.toggle('pri', !cfg); a.textContent = cfg ? 'From the start' : lost ? 'Try again' : 'Play again'; { const n = this.game && this.game.cfg && this.game.cfg.story && lost ? storyFellTwice(this.game.cfg.story) : false, e = $('e-easy'); if (e) e.classList.toggle('hidden', !n); }   /* offered, never forced */ if (cfg) $('e-msg').textContent += ` Checkpoint: ${checkText(cfg.cp)}.`; }
  showEnd(r, g) {
    if (r.surv) return this.showEndSurv(r, g);
    const e = $('end'); e.classList.remove('hidden'); e.className = 'overlay ' + r.kind; $('e-title').textContent = r.kind === 'victory' ? (g && g.cfg && g.cfg.story ? 'CHAPTER COMPLETE' : 'VICTORY') : r.kind === 'defeat' ? (g && g.cfg && g.cfg.story ? 'CHAPTER FAILED' : 'DEVOURED') : 'TIME UP'; $('e-msg').textContent = r.msg;
    const key = 'dm_best_' + r.mode + (r.tierInfo && r.tierInfo.last > 0 ? '_' + r.tierInfo.last : '') /* ---- SCALE ---- ladder runs (reach planet / cosmos) are tier-weighted: own best-score key, the classic key stays for reach = city */, best = store.get(key) || { score: 0 }; const isBest = r.score > best.score; if (isBest) store.set(key, { score: r.score, size: r.peak, pct: r.pct });
    const rows = [['Final height', fmtSize(r.peak)], [r.tierInfo && r.tierInfo.reached > 0 ? 'Scale devoured' : 'World devoured', (r.pct * 100).toFixed(0) + '%'], ['Things eaten', fmtNum(r.items)], ['Buildings razed', fmtNum(r.bldgs)], ['Rivals swallowed', r.kills], ['Time', fmtTime(Math.floor(r.time))], ['Score', fmtNum(r.score) + (isBest ? '  ★ NEW BEST' : `   (best ${fmtNum(best.score)})`)]];
    const cb = r.combo; if (cb) rows.splice(rows.length - 1, 1, ['Best frenzy', cb.mult > 1 ? `×${cb.mult} · ${cb.chain} bites` : 'none'], ['Score', cb.score.toLocaleString('en-US') + (cb.isBest ? '  ★ NEW BEST' : cb.best ? `   (best ${cb.best.toLocaleString('en-US')})` : '')]);   /* FRENZY (js/combo.js): the run score is what you ate x the frenzy multiplier; personal best per mode in 'dm_best' */
    const gr = r.grow; if (gr && gr.maxSize > 0) rows.splice(1, 0, ['Largest eaten', `${gr.maxName} · ${fmtLen(gr.maxSize)}`]);
    // ---- SCALE ---- the ladder: scale reached (+ displayed size) and the time / score per tier
    const ti = r.tierInfo; if (ti && (ti.last > 0 || ti.reached > 0)) { rows.splice(1, 0, ['Scale reached', `${ti.name} (${fmtLen(ti.disp)})`]); if (ti.tiers.length > 1) rows.splice(2, 0, ['Per tier', ti.tiers.map((t) => `${t.name} ${fmtTime(Math.floor(t.t1 - t.t0))}`).join(' · ')]); }
    const head = gr ? `<div class="ab f-grow"><b>${gr.mult >= 1.05 ? `You grew ${fmtMult(gr.mult)}${/[⁰¹²³⁴⁵⁶⁷⁸⁹]$/.test(fmtMult(gr.mult)) ? '' : '×'} — from ${fmtLen(gr.startH)} to ${fmtLen(gr.peakH)}` : `You stayed at ${fmtLen(gr.startH)}`}</b></div>` : ''; // ---- SCALE ---- fmtMult: 12 / 4,500 / 3.2 million / 1.2×10²⁷ instead of the raw number
    const BIG = ['Final height', 'Things eaten', 'Time']; rows.sort((a, b) => BIG.includes(b[0]) - BIG.includes(a[0]));
    $('e-stats').innerHTML = head + rows.map((x) => `<div${BIG.includes(x[0]) ? ' class="big"' : x[0] === 'Score' ? ` class="sc${cb && cb.isBest ? ' nb' : ''}"` : x[0] === 'Best frenzy' ? ' class="fz"' : ''}><span>${x[0]}</span><b>${x[1]}</b></div>`).join('') + `<div class="ab"><span>Abilities</span><b>${r.abilities.join(' · ')}</b></div>`.repeat(r.abilities.length ? 1 : 0);
    this.showHud(false);
  }
}

// ======================================================================
// Menu
// ======================================================================
const seg = (name, opts, def, cls = '') => `<div class="seg ${cls}" data-name="${name}">${opts.map(([v, l]) => `<button type="button" data-v="${v}" class="${String(v) === String(def) ? 'on' : ''}">${l}</button>`).join('')}</div>`;
const pseg = (name, opts, def, cls = '') => `<div class="seg pick ${cls}" data-name="${name}">${opts.map(([v, l]) => `<button type="button" data-v="${v}" class="${String(v) === String(def) ? 'on' : ''}"><canvas class="mpt" data-k="${v}" width="112" height="112" aria-hidden="true"></canvas><span>${l}</span></button>`).join('')}</div>`;   /* monster picker: portrait + name */
const field = (label, html) => `<div class="fld"><label>${label}</label>${html}</div>`;
/** the questions few players ask: closed behind one button */
const more = (html) => `<button type="button" class="mn-more" aria-expanded="false">More options</button><div class="mn-adv hidden">${html}</div>`;
const fmtX = (v) => (+v).toFixed(2).replace(/0$/, '') + '×';   // 1 -> '1.0×', 0.25 -> '0.25×'
const rng = (id, min, max, step, val, lab = '') => `<div class="rvs">${lab ? `<span>${lab}</span>` : ''}<input type="range" id="${id}" min="${min}" max="${max}" step="${step}" value="${val}"><b id="${id}v">${fmtX(val)}</b></div>`;   // slider + live value
const HEROES = [['deepmaw', 'Deepmaw'], ['gormaul', 'Gormaul'], ['skritch', 'Skritch'], ['ferrox', 'Ferrox']];   // every species is playable, and every species can be a rival
const RIVALS = [['random', 'Random'], ...HEROES];
const DIFFS = [['easy', 'Easy'], ['normal', 'Normal'], ['hard', 'Hard'], ['brutal', 'Brutal']];
const STORY_DIFFS = [['easy', 'Easy'], ['normal', 'Normal'], ['hard', 'Hard']];
const FEAST_SIZES = [[0.1, '23 cm'], [1.1, '2.5 m'], [2.18, '5 m'], [5, '11 m']];   /* from 23 cm the first two minutes brought 5 cm: a hatchling's start is the story's, here it is a choice */
const DUEL_SIZES = [[0.1, '23 cm'], [1.1, '2.5 m'], [2.18, '5 m'], [5, '11 m'], [20, '46 m']];   /* the duel begins at a size that can fight */
const MOODS = [['day', 'Day'], ['sunset', 'Sunset'], ['night', 'Night']];
const TIMERS = [[300, '5:00'], [480, '8:00'], [720, '12:00'], [1200, '20:00'] /* ---- SCALE ---- */, [2400, '40:00'], [3600, '60:00'], [0, 'None']]; // duel match length; the default follows World scale (8:00 city, 40:00 planet, 60:00 cosmos): an 8-minute duel never leaves the first city
const SOLO_TIMERS = [[1200, '20:00'], [1620, '27:00'], [2400, '40:00'], [3600, '60:00'], [5400, '90:00']]; // ---- CITY ---- + ---- SCALE ---- the bigger island takes the pace bot ~33 % longer (840 s -> 1120 s to devour 90 %); the ladder adds ~20 min of human-bot play on top, so the Solo limits run 20..90 min
const REACH = [['city', 'Island only'], ['planet', 'To Earth'], ['cosmos', 'To the stars']]; // ---- SCALE ---- "World scale": how far the ladder goes
const SIZES = [[0.75, 'Small'], [1, 'Medium'], [1.2, 'Large']];
const STARTS = [[0, 'The city'], [1, 'Isles'], [2, 'Archipelago'], [3, 'Continents'], [4, 'Solar system'], [5, 'Cosmos']];   /* Free Play: straight into a later world (js/scale.js buildStart); the starting size is that world's own */
const DENS = [[0.7, 'Sparse'], [1, 'Normal'], [1.25, 'Dense']];
// the title screen's lists (index.html #menu): HUNT holds the single-player modes, TOGETHER the online ones
const HUNT = [['duel', 'Duel', 'One rival monster wakes on the far shore. Outgrow it and swallow it before it swallows you.'], ['solo', 'Feast', 'No rivals. Eat as much as you can, the island first, then the world, before the clock runs out.'], ['free', 'Free Play', 'Choose up to three rivals, their size and speed, the clock and how fast you grow.'], ['survival', 'Survival', 'You are a person in the street. Stay out of the monsters\' sight until the helicopter comes.']];
const TOGETHER = [['duel', 'Online duel', 'Host a match. You and a friend each play a monster on the same island.'], ['coop', 'Survive together', 'Host a match. You both play people and pull each other up until the helicopter comes.'], ['join', 'Join a friend', 'Type the four-letter code your friend\'s game shows.']];

export class Menu {
  constructor(onStart) {
    this.onStart = onStart; this.mode = 'duel'; this.root = $('menu'); this.free = { n: 2 }; this.surv = { n: 2 }; this.hero = 'deepmaw'; try { const h = localStorage.getItem('dm_hero'); if (h && HEROES.some((x) => x[0] === h)) this.hero = h; } catch (e) { /* private mode */ }
    this.view = 'main'; this.from = {}; this.build(); this.select('duel'); this.show('main', null, true);
  }
  build() {
    $('modes').innerHTML = HUNT.map(([k, t, d]) => `<button class="mode" data-m="${k}" type="button"><b>${t}</b><span>${d}</span></button>`).join('');
    $('modes-net').innerHTML = TOGETHER.map(([k, t, d]) => `<button class="mode" data-m="online" data-net="${k}" type="button"><b>${t}</b><span>${d}</span></button>`).join('');
    this.root.querySelectorAll('.mode').forEach((b) => b.addEventListener('click', () => { const n = b.dataset.net; if (n) { this.netRole = n === 'join' ? 'join' : 'host'; if (n !== 'join') this.ngame = n; } this.select(b.dataset.m); this.ui(); this.show('setup', b); }));
    this.root.querySelectorAll('[data-go]').forEach((b) => b.addEventListener('click', () => { this.ui(); this.show(b.dataset.go, b); }));
    this.root.querySelectorAll('.mn-back').forEach((b) => b.addEventListener('click', () => { this.ui(); this.back(); }));
    document.addEventListener('keydown', (e) => this.key(e));
    this.root.addEventListener('input', (e) => { const t = e.target; if (t && t.type === 'range') { const b = $(t.id + 'v'); if (b) b.textContent = fmtX(t.value); } });
    this.root.addEventListener('click', (e) => { const mb = e.target.closest('.mn-more'); if (mb) { const a = mb.nextElementSibling, open = a.classList.toggle('hidden'); mb.setAttribute('aria-expanded', String(!open)); mb.textContent = open ? 'More options' : 'Fewer options'; this.ui(); if (!open) mb.scrollIntoView({ block: 'start', behavior: 'smooth' }); return; } const chp = e.target.closest('.chap'); if (chp && chp.dataset.sm) { const had = document.activeElement === chp; this.storyPick = chp.dataset.sm; this.select('story'); this.ui(); if (had) { const nf = this.root.querySelector(`.chap[data-sm="${chp.dataset.sm}"]`); if (nf) nf.focus({ preventScroll: true }); } return; } /* main build: Continue / New story */ if (chp && !chp.disabled) { const had = document.activeElement === chp; this.storyCh = chp.dataset.ch; this.select('story'); this.ui(); if (had) { const nf = this.root.querySelector(`.chap[data-ch="${chp.dataset.ch}"]`); if (nf) nf.focus({ preventScroll: true }); } /* STORY:pad the list is re-rendered: keep pad / keyboard focus on the picked chapter */ return; } const b = e.target.closest('.seg button'); if (!b) return; const s = b.parentElement; s.querySelectorAll('button').forEach((x) => x.classList.remove('on')); b.classList.add('on'); this.ui(); if (s.dataset.name === 'n') { this.free.n = +b.dataset.v; this.renderFree(); } if (s.dataset.name === 'sn') { this.surv.n = +b.dataset.v; this.renderSurv(); } if (s.dataset.name === 'net') { this.netRole = b.dataset.v; this.select('online'); return; } if (s.dataset.name === 'ngame') { this.ngame = b.dataset.v; this.select('online'); if (this.onNet) this.onNet('game'); return; } if (s.dataset.name === 'look') { this.look = b.dataset.v; if (this.onNet) this.onNet('look'); }
      if (s.dataset.name === 'hero') { this.hero = b.dataset.v; if (this.onNet) this.onNet('hero'); try { localStorage.setItem('dm_hero', this.hero); } catch (e) { /* private mode */ } }
      if (s.dataset.name === 'timer') this.timerTouched = true; else if (s.dataset.name === 'reach' && !this.timerTouched) { const want = this.mode === 'solo' ? ({ city: '1620', planet: '3600', cosmos: '5400' })[b.dataset.v] : (this.mode === 'duel' || this.mode === 'online') ? ({ city: '480', planet: '2400', cosmos: '3600' })[b.dataset.v] : (b.dataset.v === 'city' ? '1200' : '1800'), ts = this.root.querySelector('.seg[data-name="timer"]'); if (ts) ts.querySelectorAll('button').forEach((x) => x.classList.toggle('on', x.dataset.v === want)); } // ---- SCALE ---- solo / free time limit default: 20:00 for the city, 30:00 for the ladder
    });
  }
  ui() { if (window.__dm && window.__dm.audio) { window.__dm.audio.init(); window.__dm.audio.play('ui', null, null, 0.6); } }
  select(m) {
    this.mode = m; this.timerTouched = false; this.root.querySelectorAll('.mn-list .mode').forEach((b) => b.classList.toggle('on', b.dataset.m === m && (m !== 'online' || b.dataset.net === this.netKey()))); const p = $('cfg'); { const h = $('mn-setup-h'); if (h) h.textContent = m === 'online' ? (TOGETHER.find((x) => x[0] === this.netKey()) || TOGETHER[0])[1] : m === 'story' ? 'Story' : (HUNT.find((x) => x[0] === m) || HUNT[0])[1]; }
    if (m === 'online') { const host = (this.netRole || 'host') === 'host';
      p.innerHTML = field('Online', seg('net', [['host', 'Host a match'], ['join', 'Join a match']], host ? 'host' : 'join')) + (host
        ? field('Match code', '<div id="net-code" class="netcode">\u2026</div><div class="hint">Give this code to your friend. On their computer they open Together, then Join a friend.</div>') + '<div id="net-status" class="netstat"></div>' + field('Game', seg('ngame', [['duel', 'Duel'], ['coop', 'Survival co-op']], this.ngame === 'coop' ? 'coop' : 'duel')) + (this.ngame === 'coop' ? this.survHtml() + '<div class="hint">Co-op: you and your friend are both people. A crushing blow knocks you down instead of killing you: your friend holds E (pad X, touch REVIVE) next to you to pull you up. Being swallowed is final. When the clock runs out, a helicopter comes for you both.</div>' : field('Time of day', seg('mood', MOODS, 'sunset')) + field('Match length', seg('timer', TIMERS, 1200)) + more(field('World scale', seg('reach', REACH, 'cosmos')) + field('Military', seg('mil', [[1, 'On'], [0, 'Off']], 1)) + field('Seed', '<input id="seed" placeholder="random" maxlength="9" inputmode="numeric">')))
        : field('Match code', '<input id="net-in" class="netin" placeholder="ABCD" maxlength="4" autocomplete="off" spellcheck="false">') + '<div id="net-status" class="netstat"></div>' + field('Your look (Survival co-op)', seg('look', [['hoodie', 'Hoodie'], ['jacket', 'Jacket'], ['hivis', 'Hi-vis'], ['suit', 'Office']], this.look || 'jacket')));
    }
    else if (m === 'story') { if (!document.getElementById('story-css')) { const s = document.createElement('style'); s.id = 'story-css'; s.textContent = STORY_CSS; document.head.appendChild(s); } this.storyCh = this.storyCh || storyCurrent().id; if (BETA) p.innerHTML = field('Chapter', chapterListHtml(this.storyCh)) + field('Difficulty', seg('sdiff', STORY_DIFFS, storyProgress().diff)) + '<div class="hint">You play DEEPMAW. A chapter ends when you reach its size and finish its goals. Beta build: every chapter is open.</div>';
      else { if (!storyHas() || !this.storyPick) this.storyPick = storyHas() ? 'cont' : 'new'; p.innerHTML = field('Story', storyStartHtml(this.storyPick)) + field('Difficulty', seg('sdiff', STORY_DIFFS, storyProgress().diff)) + '<div class="hint">You play DEEPMAW. A chapter ends when you reach its size and finish its goals. Finishing a chapter opens the next one.</div>'; } }
    else if (m === 'duel') p.innerHTML = field('Rival', pseg('rival', RIVALS, 'random')) + field('Difficulty', seg('diff', DIFFS, 'normal')) + field('Time of day', seg('mood', MOODS, 'sunset')) + more(field('Starting size', seg('start', DUEL_SIZES, 2.18)) + field('Fighting starts', seg('truce', [[0, 'At once'], [30, 'After 0:30'], [120, 'After 2:00'], ['auto', 'After 3 to 5 min']], 30)) + field('Match length', seg('timer', TIMERS, 480)) + field('Weather', seg('wx', WEATHERS, 'clear')) + field('World scale', seg('reach', REACH, 'city')) + field('Military', seg('mil', [[1, 'On'], [0, 'Off']], 1)) + field('Seed', '<input id="seed" placeholder="random" maxlength="9" inputmode="numeric">'));
    else if (m === 'survival') p.innerHTML = this.survHtml() + '<div class="hint">They come for you if they see you. Get out of sight, set off a car alarm, throw a flare or go down a manhole.</div>';
    else if (m === 'solo') p.innerHTML = field('Time limit', seg('timer', SOLO_TIMERS, 1620)) + field('Starting size', seg('start', FEAST_SIZES, 1.1)) + field('Time of day', seg('mood', MOODS, 'sunset')) + more(field('Weather', seg('wx', WEATHERS, 'clear')) + field('World scale', seg('reach', REACH, 'city')) + field('Island size', seg('size', SIZES, 1)) + field('City density', seg('dens', DENS, 1)) + field('Military', seg('mil', [[1, 'On'], [0, 'Off']], 1)) + field('Seed', '<input id="seed" placeholder="random" maxlength="9" inputmode="numeric">'));
    else { p.innerHTML = field('Rival monsters', seg('n', [[0, '0'], [1, '1'], [2, '2'], [3, '3']], this.free.n)) + field('Starting size', seg('start', [[0.05, 'Mite'], [0.1, 'Hatchling'], [0.4, 'Small'], [1.1, 'Person'], [5, 'Huge'], [20, 'Titan'], [60, 'Colossus']], 1.1 /* from 23 cm five minutes brought 18 cm, and the rivals were three times as big by then */)) + field('Time of day', seg('mood', MOODS, 'day')) + field('Weather', seg('wx', WEATHERS, 'clear')) + more('<div id="frivals"></div>' + field('Time limit', seg('timer', [[0, 'None'], [300, '5:00'], [480, '8:00'], [900, '15:00'], [1200, '20:00'], [1800, '30:00'], [2700, '45:00'], [3600, '60:00']], 1800)) + field('World scale', seg('reach', REACH, 'cosmos')) + field('Island size', seg('size', SIZES, 1)) + field('City density', seg('dens', DENS, 1)) + field('Begins in', seg('stier', STARTS, 0)) + field('Events', seg('evt', [[1, 'On'], [0, 'Off']], 1)) + field('Your growth speed', rng('growth', 0.25, 4, 0.25, 1)) + field('Military', seg('mil', [[1, 'On'], [0, 'Off']], 1)) + field('Seed', '<input id="seed" placeholder="random" maxlength="9" inputmode="numeric">')); this.renderFree(); }
    const coopHost = m === 'online' && (this.netRole || 'host') === 'host' && this.ngame === 'coop';   /* online co-op Survival: you are a person, not a monster */
    if (m !== 'survival' && m !== 'story' && !coopHost) p.insertAdjacentHTML('afterbegin', field('Your monster', pseg('hero', HEROES, this.hero))); else this.renderSurv();
    const st = $('m-start'); if (st) st.textContent = m === 'story' ? (BETA ? `Start chapter ${storyChapter(this.storyCh).n}` : this.storyPick === 'new' ? (storyHas() ? 'Start over at chapter 1' : 'Start chapter 1') : `Continue chapter ${storyCurrent().n}`) : m !== 'online' ? ({ duel: 'Start duel', solo: 'Start feast', free: 'Start free play', survival: 'Start survival' })[m] || 'Start' : (this.netRole || 'host') === 'host' ? 'Start match' : 'Join match';
    if (this.onNet) this.onNet('mode');
    fillPortraits(p);
  }
  netKey() { return (this.netRole || 'host') === 'join' ? 'join' : this.ngame === 'coop' ? 'coop' : 'duel'; }
  /** switch the visible view: main | hunt | together | settings | setup. `from` is the button that opened it (Back returns focus to it) */
  show(v, from, quiet) {
    const prev = this.view; if (v !== 'main' && from) this.from[v] = { el: from, view: prev };
    this.view = v; this.root.dataset.view = v; this.root.querySelectorAll('.mn-view').forEach((el) => el.classList.toggle('hidden', el.dataset.v !== v));
    if (v === 'main') this.storySub(); if (v === 'hunt') menuStars(this.root); /* js/medals.js */
    if (v === 'setup') { const sc = this.root.querySelector('.mn-scroll'); if (sc) sc.scrollTop = 0; }
    if (!quiet) this.focusIn(v, from && from._back ? from : null);
  }
  back() {
    if (this.view === 'main') return false; const f = this.from[this.view], to = this.view === 'setup' ? (f && f.view && f.view !== 'setup' ? f.view : 'main') : 'main';
    const el = f && f.el; if (el) el._back = true; this.show(to, el || null); if (el) el._back = false; return true;
  }
  /** keyboard / pad focus: the item that opened the view when going back, else the first item of the view */
  focusIn(v, el) {
    if (this.root.classList.contains('hidden')) return; const view = this.root.querySelector(`.mn-view[data-v="${v}"]`); if (!view) return;
    const first = (...q) => { for (const s of q) { const e = view.querySelector(s); if (e && !e.closest('.hidden')) return e; } return null; };   /* by priority, not document order: Back comes first in the markup */
    const t = el && view.contains(el) ? el : v === 'setup' ? first('#cfg .on', '#cfg button', '#cfg input', '#m-start') : first('.mode.on', '.mn-item', '.mode', '.seg .on', 'input', 'button:not(.mn-back)', 'button');
    if (t) try { t.focus({ preventScroll: true }); if (v === 'setup' && t.scrollIntoView) t.scrollIntoView({ block: 'nearest' }); } catch (e) { /* not focusable */ }
  }
  /** keyboard on the title screen: arrows move between items (nearest on screen, the gamepad's rule), Esc / Backspace go back */
  key(e) {
    if (this.root.classList.contains('hidden')) return; const help = $('help'); if (help && !help.classList.contains('hidden')) return;
    const t = e.target, typing = t && (t.tagName === 'INPUT' && t.type !== 'range' || t.tagName === 'SELECT' || t.tagName === 'TEXTAREA');
    if (e.code === 'Escape' || (e.code === 'Backspace' && !typing)) { if (this.back()) { e.preventDefault(); this.ui(); } return; }
    const d = { ArrowUp: 'u', ArrowDown: 'd', ArrowLeft: 'l', ArrowRight: 'r' }[e.code]; if (!d || typing || (t && t.type === 'range' && (d === 'l' || d === 'r'))) return;
    const view = this.root.querySelector(`.mn-view[data-v="${this.view}"]`), pad = window.__dm && window.__dm.pad; if (!view) return; e.preventDefault();
    const items = pad ? pad.items(view) : [...view.querySelectorAll('button, input')]; if (!items.length) return; const f = items.includes(document.activeElement) ? document.activeElement : null;
    let n = !f ? items[0] : pad ? pad.nearest(f, items, d) : items[(items.indexOf(f) + (d === 'u' || d === 'l' ? items.length - 1 : 1)) % items.length];
    if (n && f && pad && n.matches('.chap') && !f.matches('.chap')) { const on = items.find((x) => x.matches('.chap.on')); if (on) n = on; }
    if (n) try { n.focus({ preventScroll: true }); n.scrollIntoView({ block: 'nearest' }); } catch (err) { /* not focusable */ }
  }
  /** STORY's line on the main list: where the story stands */
  storySub() {
    const el = $('mn-story-sub'); if (!el) return; const tc = (s) => String(s).toLowerCase().replace(/(^|\s|-)(\S)/g, (a, b, c) => b + c.toUpperCase()), n = STORY_CHAPTERS.length;
    if (BETA) { el.textContent = `${n} chapters, all open in the beta`; return; }
    const c = storyCurrent(); el.textContent = storyHas() ? `Continue chapter ${c.n}: ${tc(c.title)}` : `${n} chapters. Chapter 1: ${tc(STORY_CHAPTERS[0].title)}`;
  }
  survHtml() { return field('Monsters', seg('sn', [[1, '1'], [2, '2'], [3, '3'], [4, '4']], this.surv.n)) + field('Survive for', seg('timer', [[180, '3:00'], [300, '5:00'], [480, '8:00'], [720, '12:00'], [1200, '20:00']], 300)) + field('Monsters are', seg('aggr', [[0.25, 'Wary'], [0.55, 'Hungry'], [0.9, 'Relentless']], 0.55)) + field('Time of day', seg('mood', MOODS, 'sunset')) + more('<div id="srivals"></div>' + field('Monster size at start', seg('msz', [[0.4, 'Small'], [1.2, 'Your size'], [3, 'Big'], [8, 'Huge']], 1.2)) + field('Monster growth', seg('mgr', [[1, 'Normal'], [2, 'Fast'], [4, 'Frenzy']], 2)) + field('Your look', seg('look', [['hoodie', 'Hoodie'], ['jacket', 'Jacket'], ['hivis', 'Hi-vis'], ['suit', 'Office']], this.look || 'hoodie')) + field('Military', seg('mil', [[1, 'On'], [0, 'Off']], 1)) + field('Seed', '<input id="seed" placeholder="random" maxlength="9" inputmode="numeric">')); }   /* SURVIVAL settings (also the host's co-op settings in ONLINE) */
  renderSurv() {   /* SURVIVAL: one species picker per monster (choices survive a change of count) */
    const box = $('srivals'); if (!box) return; const keep = {}; box.querySelectorAll('.seg[data-name]').forEach((s) => { const on = s.querySelector('.on'); if (on) keep[s.dataset.name] = on.dataset.v; });
    let h = ''; for (let i = 0; i < this.surv.n; i++) h += `<div class="fld rv"><label>Monster ${i + 1}</label>${pseg('sp' + i, HEROES, keep['sp' + i] || HEROES[i % HEROES.length][0])}</div>`;
    box.innerHTML = h; fillPortraits(box);
  }
  renderFree() {
    const box = $('frivals'); if (!box) return; const pals = HEROES.map((x) => x[0]).filter((x) => x !== this.hero);   /* default rivals: the other three */
    const keep = { seg: {}, rng: {} };   // survive a change of the rival count: remember every choice already made
    box.querySelectorAll('.seg[data-name]').forEach((s) => { const on = s.querySelector('.on'); if (on) keep.seg[s.dataset.name] = on.dataset.v; });
    box.querySelectorAll('input[type=range]').forEach((r) => { keep.rng[r.id] = r.value; });
    const sv = (name, def) => (keep.seg[name] !== undefined ? keep.seg[name] : def), rv = (id, def) => (keep.rng[id] !== undefined ? keep.rng[id] : def);
    let h = '';
    if (this.free.n > 0) {
      h += field('Monsters can fight', seg('truce', [[0, 'Right away'], [30, 'After 0:30'], [60, 'After 1:00'], [120, 'After 2:00'], ['auto', 'After 3 to 5 min'], [99999, 'Never']], sv('truce', 120)) + '<div class="hint">Right away: your rivals also start close to you. After 3 to 5 min: on the far shores.</div>') + field('Rival start size', seg('rsz', [[0.5, 'Half'], [1, 'Same'], [2, 'Double'], [4, '4×']], sv('rsz', 1))) + field('Rival catch-up help', seg('rb', [[1, 'On'], [0, 'Off']], sv('rb', 1)) + '<div class="hint">On: a rival eases off when far ahead of you and hurries when far behind. Off: pure growth speed.</div>');
    }
    for (let i = 0; i < this.free.n; i++) h += `<div class="fld rv"><label>Rival ${i + 1}</label>${pseg('rp' + i, HEROES, sv('rp' + i, pals[i]))}${seg('rd' + i, DIFFS, sv('rd' + i, 'normal'), 'sm')}${rng('rg' + i, 0.25, 4, 0.25, rv('rg' + i, 1), 'Growth')}${rng('rs' + i, 0.5, 1.5, 0.05, rv('rs' + i, 1), 'Speed')}</div>`;
    box.innerHTML = h; fillPortraits(box);
  }
  val(name, def) { const s = this.root.querySelector(`.seg[data-name="${name}"] .on`); return s ? s.dataset.v : def; }
  cfg() {
    if (this.mode === 'story') { storySetDiff(this.val('sdiff', storyProgress().diff)); if (BETA) return storyCfg(this.storyCh || storyCurrent().id);   /* STORY: each chapter has a fixed world */
      if (this.storyPick === 'new' || !storyHas()) { storyReset(); this.storyPick = 'cont'; return storyCfg(STORY_CHAPTERS.find((c) => c.ready).id); }   /* main build: a new story starts over (cfg() is only asked for when a game starts) */
      return storyContinue(); }
    const m = this.mode, seedT = ($('seed') && $('seed').value.trim()) || ''; const seed = seedT && !isNaN(+seedT) ? Math.abs(Math.floor(+seedT)) % 1000000 + 1 : 1 + Math.floor(Math.random() * 999999);
    const cfg = { mode: m, seed, reach: this.val('reach', 'cosmos') /* ---- SCALE ---- */, mood: this.val('mood', 'sunset'), size: +this.val('size', 1), density: +this.val('dens', 1), timer: +this.val('timer', 480), military: +this.val('mil', 1) === 1, rivals: [], startR: START_R, growth: 1, hero: this.val('hero', this.hero || 'deepmaw') };
    if (m === 'duel' || m === 'solo' || m === 'free') { const wx = this.val('wx', 'clear'); if (wx !== 'clear') cfg.weather = wx; }   /* js/weather.js; not there = clear */
    if (m === 'duel') { let pal = this.val('rival', 'random'); if (pal === 'random') { const o = HEROES.map((x) => x[0]).filter((x) => x !== cfg.hero); pal = o[Math.floor(Math.random() * o.length)]; } cfg.rivals = [{ pal, diff: this.val('diff', 'normal') }]; cfg.startR = +this.val('start', 2.18); const tr = this.val('truce', '30'); if (tr !== 'auto') { cfg.truce = +tr; cfg.apart = 300; } /* 'After 3 to 5 min' is the old duel: opposite shores */ }
    const coop = m === 'online' && (this.netRole || 'host') === 'host' && this.ngame === 'coop'; if (coop) cfg.coop = true;   /* online co-op Survival: net.js hostCfg turns this into a survival match */
    if (m === 'survival' || coop) { const aggr = +this.val('aggr', 0.55), diff = aggr < 0.4 ? 'easy' : aggr > 0.8 ? 'hard' : 'normal'; for (let i = 0; i < this.surv.n; i++) cfg.rivals.push({ pal: this.val('sp' + i, HEROES[i % HEROES.length][0]), diff, growth: 1, speed: 1, size: 1 }); cfg.startR = +this.val('msz', 1.2); cfg.aiGrowth = +this.val('mgr', 2); cfg.aggr = aggr; cfg.look = this.val('look', 'hoodie'); this.look = cfg.look; cfg.noCatchup = true; cfg.reach = 'city'; cfg.timer = +this.val('timer', 300); }
    if (m === 'solo') cfg.startR = +this.val('start', 1.1);
    if (m === 'free') { const rsz = +this.val('rsz', 1), num = (id, d) => { const e = $(id); return e ? +e.value : d; }; for (let i = 0; i < this.free.n; i++) cfg.rivals.push({ pal: this.val('rp' + i, 'gormaul'), diff: this.val('rd' + i, 'normal'), growth: num('rg' + i, 1), speed: num('rs' + i, 1), size: rsz }); cfg.startR = +this.val('start', 1.1); cfg.growth = num('growth', 1); if (this.val('evt', '1') === '0') cfg.events = 0; { const st = +this.val('stier', 0); if (st > 0) { cfg.startTier = st; cfg.reach = 'cosmos'; } } cfg.noCatchup = +this.val('rb', 1) === 0; const tr = this.val('truce', '120'); if (tr !== 'auto' && cfg.rivals.length) { cfg.truce = +tr; if (+tr > 0) cfg.apart = 420; } }
    return cfg;
  }
}
