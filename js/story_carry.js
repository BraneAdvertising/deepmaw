// STORY: ONE CONTINUOUS LIFE. Each of the 13 chapters builds its own match (js/story.js); this file carries the hero from one to the next.
//
//   record    what the hero is when a chapter ends: h = displayed height in real metres (the same number in every world: js/scale.js dispH), lvl / cnt = ability
//             levels and the counts toward the next level, form = the highest body form reached, eaten / secs = totals of this life, gone = rivals it had
//             swallowed or killed, got = the abilities that were new in the chapter just finished.
//   where     localStorage 'dm_story' (js/story.js progress / save), field `at`: { chapterId: record } = how the hero ENTERS that chapter. Finishing chapter N writes
//             at[N + 1], and finishing it again overwrites it: a chapter always starts as the last run of the chapter before it ended (from Next chapter, Continue
//             or the list). A new story clears it all. The chapter just played keeps its own entry in its cfg, so Restart and Play again give the entry state.
//   entryOf   turns a record (or nothing: an old save, the beta's open list, a broken file) into the entry state of a chapter: anything unusable is replaced by what
//             a normal player has by then (DEF). A size outside what the chapter can be played with (possible with cheats only) is moved to its nearest limit, and
//             the start card says so (`was`).
//   pace      a hero that enters bigger than the chapter was made for grows more slowly there (paceOf), the hospital has more floors to empty (js/story_hospital.js) and the
//             cordon more roadblocks to smash (js/military.js): a big entry does not make a chapter short.
//   appetite  once the chapter's own size goal is met the hero fills up: growth fades to nothing at FULL x the goal. So a long stay does not finish the next
//             chapter's size goal in advance. The Carry object of a running chapter does that, holds back the Atomic Breath until FISSION (the story's own moment),
//             keeps size and abilities still while a closing scene runs, and draws the two small panels ("carried on") on the start card and the end screen.
import { TIERS, dispH, fmtDispLen } from './scale.js';
import { ABIL, formOfR } from './monster.js';
import { rToMass, massToR, clamp, smoothstep } from './util.js';

const ROMAN = ['', '', ' II', ' III'], IDS = ['dash', 'breath', 'regen', 'whirl', 'stomp', 'roar'];
const LV = (dash, breath, regen, whirl, stomp, roar) => ({ dash, breath, regen, whirl, stomp, roar });
export const FULL = 1.2, STEP = 1.2;   /* appetite ends at FULL x the size goal; a size goal is at least STEP x the size the hero comes in with */
export const SUN_SWELL = 29.6;         /* chapter 12: the size the swallowed Sun leaves (tier 4 ends at 30): chapter 13 begins at exactly that height */
const T5R = (r4) => rOf(dispH(r4, 4), 5);

/** the hero's local radius for a displayed height h (metres) in tier t: the inverse of dispH */
export function rOf(h, t = 0) { const d = TIERS[t] || TIERS[0]; return d.rStart * Math.pow(Math.max(h, 1e-9) / d.dispH0, 1 / d.gamma); }

/** chapter -> n = its number, t = the tier it starts in, r = the size it was tuned for, lo / hi = the sizes it can be played from, lv = the abilities a normal player has by then,
 *  floor = abilities the chapter itself gives, since = what happened between the last chapter and this one, aim = what to do next */
export const ENTRY = {
  spawn: { n: 1, t: 0, r: 0.1, lo: 0.1, hi: 0.1, lv: LV(0, 0, 0, 0, 0, 0), since: '', aim: 'Eat what is smaller than you.' },
  beach: { n: 2, t: 0, r: 0.3, lo: 0.3, hi: 0.5, lv: LV(0, 0, 0, 0, 0, 0), since: 'By evening the shallows were empty. The sand was not.', aim: 'Go up the sand and outgrow the dogs.' },
  wanted: { n: 3, t: 0, r: 0.76, lo: 0.76, hi: 1.3, lv: LV(0, 0, 0, 0, 0, 0), since: 'Same evening. It followed the smell of dinner into town.', aim: 'Eat in the back streets. Stay out of the torchlight.' },
  mercy: { n: 4, t: 0, r: 1.6, lo: 1.6, hi: 3.3, lv: LV(0, 0, 0, 0, 0, 0), since: 'Two hours of sirens. The ambulances all drove one way. It followed them.', aim: 'Follow the ambulances. Empty the hospital.' },
  cordon: { n: 5, t: 0, r: 3, lo: 3, hi: 5, lv: LV(1, 1, 1, 0, 0, 0), since: 'Two days asleep under the harbor. The army used them to draw a line.', aim: 'Come out of the water and break the line.' },
  fort: { n: 6, t: 0, r: 8, lo: 8, hi: 12, lv: LV(2, 2, 2, 2, 1, 0), since: 'Same day. The trucks ran home along the shore. It walked behind them.', aim: 'Follow the trucks to Fort Calder and flatten it.' },
  deep: { n: 7, t: 0, r: 20, lo: 20, hi: 26, lv: LV(3, 3, 3, 3, 2, 0), since: 'It swam all night. The storm kept up. So did the machine.', aim: 'Dive. Grow where the machine cannot see you.' },
  fission: { n: 8, t: 0, r: 30, lo: 30, hi: 42, lv: LV(3, 3, 3, 3, 3, 1), floor: LV(2, 2, 1, 1, 2, 1), since: 'A week on the sea floor, by the old test site. What it drank there has reached its throat. Ashore, the army finished its machine.', aim: 'Come ashore and kill the machine with your new Atomic Breath.' },
  titans: { n: 9, t: 0, r: 30, lo: 22, hi: 62, lv: LV(3, 3, 3, 3, 3, 1), floor: LV(0, 0, 0, 0, 0, 1), since: 'You slept for a month. The city was rebuilt. The other two did not sleep: they ate.', aim: 'Eat the city before the newborns do.' },
  isles: { n: 10, t: 1, r: 1.4, lo: 1.4, hi: 2.2, lv: LV(3, 3, 3, 3, 3, 2), floor: LV(0, 0, 0, 0, 0, 1), since: 'The old city was gone by morning. All three of you swam on, toward the lights of the next.', aim: 'Wade out. Eat the islands, one after another.' },
  world: { n: 11, t: 3, r: 1.4, lo: 1.4, hi: 2.2, lv: LV(3, 3, 3, 3, 3, 3), floor: LV(0, 0, 0, 0, 0, 1), since: 'You ate your way to the far side of the world. More sea, some land, and the same two faces.', aim: 'Kill one rival. Then outgrow the Earth.' },
  solar: { n: 12, t: 4, r: 1.4, lo: 1.4, hi: 2.2, lv: LV(3, 3, 3, 3, 3, 3), floor: LV(0, 0, 0, 0, 0, 1), since: 'You stepped off the Earth. {rival} stepped off behind you. Below, the lights went out.', aim: 'Eat the planets, then the Sun.' },
  horizon: { n: 13, t: 5, get r() { return T5R(SUN_SWELL); }, get lo() { return T5R(22); }, hi: 2.2, lv: LV(3, 3, 3, 3, 3, 3), floor: LV(0, 0, 0, 0, 0, 1), since: 'The Sun is out. It is inside you. {rival} followed the only light left: yours.', again: 'The Sun is out. It is inside you. So was {rival}, until it cut its way out. Now it follows the only light left: yours.', aim: 'Eat the rest.' },
};
const num = (v, d = 0) => (typeof v === 'number' && Number.isFinite(v) ? v : d);

/** keeps only what is usable of a saved `at` (anything may be in localStorage) */
export function cleanAt(at) {
  const out = {}; if (!at || typeof at !== 'object') return out;
  for (const id in ENTRY) { const r = at[id]; if (r && typeof r === 'object' && num(r.h) > 0) out[id] = r; }
  return out;
}
/** abilities as text: ['Dash', 'Heat Ray II', ...] */
export const abilNames = (lvl) => IDS.filter((k) => lvl[k] > 0).map((k) => ABIL[k].name + ROMAN[clamp(lvl[k] | 0, 0, 3)]);
/** the totals of one life: what it has eaten and how long it has been played */
export const lifeText = (r) => { const m = Math.max(1, Math.round((r.secs || 0) / 60)); return `${Math.round(r.eaten || 0).toLocaleString('en-US')} thing${Math.round(r.eaten || 0) === 1 ? '' : 's'} eaten in ${m >= 60 ? Math.floor(m / 60) + ' h ' + (m % 60) + ' min' : m + ' min'}`; };
export const heightText = (h) => fmtDispLen(h);

/** the entry state of a chapter from its record (null: the state of a normal player). Plain data, it lives in cfg.carry */
export function entryOf(id, rec) {
  const E = ENTRY[id] || ENTRY.spawn, ok = !!rec && num(rec.h) > 0 && E.n > 1, h0 = ok ? rec.h : dispH(E.r, E.t), R0 = rOf(h0, E.t), R = clamp(R0, E.lo, E.hi), moved = Math.abs(R - R0) > 1e-6 * R0;
  const h = moved ? dispH(R, E.t) : h0, lvl = {}, cnt = {}, src = ok && rec.lvl && typeof rec.lvl === 'object' ? rec.lvl : E.lv, had = {}, given = [];
  for (const k of IDS) {
    const A = ABIL[k]; had[k] = lvl[k] = clamp(Math.floor(num(src[k])), 0, 3); if (k === 'roar' && E.n < 8) lvl[k] = 0;   /* the Atomic Breath is FISSION's */
    const f = E.floor ? E.floor[k] : 0; if (lvl[k] < f) { lvl[k] = f; if (k !== 'roar' || E.n === 8) given.push(k); }
    const c = ok && rec.cnt && typeof rec.cnt === 'object' ? num(rec.cnt[A.cat]) : 0; cnt[A.cat] = clamp(Math.max(c, lvl[k] ? A.th[lvl[k] - 1] : 0), 0, 1e7);   /* never fewer than its level needs */
  }
  return { id, t: E.t, R, h, was: moved ? h0 : 0, known: ok, lvl, cnt, given, form: clamp(Math.floor(num(ok ? rec.form : 0)), 0, 3), gone: ok && Array.isArray(rec.gone) ? rec.gone.filter((x) => typeof x === 'string').slice(0, 3) : [], eaten: ok ? clamp(Math.floor(num(rec.eaten)), 0, 1e9) : 0, secs: ok ? clamp(num(rec.secs), 0, 1e8) : 0 };
}

/** Game.resetSession, when the monsters exist and nothing is drawn yet: the hero takes over the size and abilities it had. The HUD is reset after this, so nothing is announced again. */
export function applyCarry(g) {
  const C = g.cfg && g.cfg.story && g.cfg.carry, P = g.player; if (!C || !P || P.human) return;
  const k = C.R / P.R, set = (m, R) => { const ms = rToMass(R); m.mass = m.massTarget = ms; m.R = m.peakR = massToR(ms); m.startMass = Math.min(m.startMass, ms); m.anim.R = m.R; m.lastTier = m.tierOf(m.R); m._prevR = m.R; if (m.updateMouth) m.updateMouth(); if (m.applyTransform) m.applyTransform(); };
  if (Math.abs(k - 1) > 1e-9) { if (g.tier > 0) for (const m of g.monsters) if (m !== P) { set(m, m.R * k); m.startMass = m.mass; }   /* tier worlds start their rivals at a fixed size: they keep their ratio to the hero */ set(P, C.R); }
  P.startMass = P.mass; for (const id of IDS) P.lvl[id] = C.lvl[id] | 0; for (const c in C.cnt) if (c in P.cnt) P.cnt[c] = C.cnt[c];
  P.maxForm = Math.max(formOfR(P.R), C.form | 0, g.tier > 0 ? 3 : 0); P.model.form = P.maxForm; if (P.lvl.roar > 0) P.roarAt = 60;   /* the rivals still wait for theirs (Monster.roarHeld) */
}

const CSS = `#cine .cy{position:absolute;left:50%;top:calc(var(--cbn) + max(10px,2.6vh) + var(--sat,0px));transform:translateX(-50%);width:max-content;max-width:min(60em,94vw);text-align:center;opacity:0;transition:opacity .5s;pointer-events:none;color:#f6ead0;text-shadow:0 1px 2px #000,0 0 10px rgba(0,0,0,.9);font-weight:700;font-size:clamp(12px,min(1.25vw,3.2vh),17px);line-height:1.5}
#cine .cy.on{opacity:1}#cine .cy>div:first-child{padding:.12em .5em}#cine .cy .k{font-size:.72em;font-weight:800;letter-spacing:.2em;opacity:.82}#cine .cy .v{margin:0 .7em 0 .5em;font-size:1.55em;font-weight:900;color:#ffe9b0;vertical-align:-.08em;white-space:nowrap}
#cine .cy .c{display:inline-block;margin:.12em .16em;padding:.02em .6em;border:1px solid rgba(246,234,208,.36);border-radius:99px;background:rgba(5,7,11,.55);white-space:nowrap}#cine .cy .c.n{border-color:#ffd36b;color:#ffd36b}
#cine .cy .w{font-weight:600;opacity:.9}
#e-stats .ab.cy{display:block;padding:3px 0 6px;border-bottom:2px dotted rgba(201,179,131,.3);margin-bottom:2px}#e-stats .cy>div{border-bottom:none;padding:2px 0;gap:14px}#e-stats .cy span{flex:none}#e-stats .ab.cy b{text-align:right;font-size:15px}#e-stats .ab.cy .cy1 b{font-size:17px}
@media (max-width:520px){#e-stats .ab,#e-stats .f-grow,#e-stats .sc{grid-column:1/-1!important}/* one column: the score row asked for two and squeezed all others into the left half */ #e-stats .cy>div{gap:8px}#e-stats .cy span{max-width:36%}#e-stats .ab.cy b,#e-stats .ab.cy .cy1 b{font-size:14px}}`;
const esc = (s) => String(s).replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));

/** one running chapter (Story.begin makes it) */
export class Carry {
  constructor(story) {
    const g = story.g, P = g.player; this.st = story; this.g = g; this.E = ENTRY[story.ch.id]; this.C = (g.cfg && g.cfg.carry) || entryOf(story.ch.id, null); this.rec = null; this.land = 1; /* what a meal is worth where the hero stands (js/story_deep.js sets it): Carry alone writes P.growth */ this.told = false; this.fullT = false; this.on = !!P && !P.human; this.pace = this.on ? this.paceOf() : 1; this.base = P ? P.growth * this.pace : 1; if (this.pace < 1) { P.growth = this.base; if (story.ch.id === 'titans') for (const m of g.monsters) if (m !== P) m.growth *= this.pace; /* a race: the newborns wait along */ }
    if (typeof document !== 'undefined' && !document.getElementById('carry-css')) { const s = document.createElement('style'); s.id = 'carry-css'; s.textContent = CSS; document.head.appendChild(s); }
    /* before FISSION the Atomic Breath does not come, however much has been eaten: something is lit in its throat, and that is said once */
    if (this.on && this.E.n < 8) P.roarHeld = () => { if (!this.told && P.R >= ABIL.roar.R[0] && !(g.cine && g.cine.active)) { this.told = true; if (g.hud && g.hud.toast) g.hud.toast('SOMETHING GLOWS IN YOUR THROAT', 'Not yet. It has not drunk enough of the sea floor.', 'tier'); } return true; };
  }
  /** a hero that comes in bigger than the size the chapter was made for grows more slowly, so that reaching the size goal takes about as long as it does from the normal size (from 9.9 m chapter 5 was won in 74 s) */
  paceOf() { const gl = this.st.ch.goals.find((x) => x.R), r = this.E.r, R = this.C.R, G = this.st.ch.id === 'titans' ? 120 : gl && this.C.t === 0 ? this.goalR(gl) : 0; return G > R && R > r * 1.02 ? clamp(Math.log(G / R) / Math.log(G / r), 0.4, 1) : 1; }
  /** a goal "grow to R" for this run: never closer than STEP x the size the hero came in with (only chapter 4 after the big way out of chapter 3) */
  goalR(gl) { const m = this.on && this.C.t === 0 ? this.C.R * STEP : 0; if (m <= gl.R) return gl.R; const h = 2.3 * m; return (h < 10 ? Math.ceil(h * 10) / 10 : Math.ceil(h)) / 2.3; }
  raised(gl) { return !!gl.R && this.goalR(gl) > gl.R; }
  goalText(gl) { return this.raised(gl) ? 'Grow to ' + fmtDispLen(2.3 * this.goalR(gl)) : gl.text; }
  /** where the appetite starts to fade and where it ends (null: a chapter whose size has no limit, or that ends when it is reached) */
  range() {
    if (this.rg !== undefined) return this.rg; const ch = this.st.ch, gl = ch.goals.find((x) => x.R); let r = null;
    if (ch.id === 'fission') r = [this.C.R * 1.1, Math.min(58, this.C.R * 1.45)]; else if (ch.id === 'solar') r = [23, 27.5]; else if (gl && !ch.alt) { const R = this.goalR(gl); r = [R, R * FULL]; }
    return (this.rg = r);
  }
  /** while the introduction runs what it steps on does not fill it: play begins at the height the card shows (it stood in a beach full of things for twenty seconds) */
  hold(on) { const P = this.g.player; if (!this.on || !P || this.rec) return; this.held = on; P.growth = on ? 0 : this.base * this.land; }
  tick() {
    if (this.held) return; const g = this.g, P = g.player, r = this.on && this.range(); if (!P || !this.on || this.rec) return; if (!r) { if (this.land !== this.landWas) { this.landWas = this.land; P.growth = this.base * this.land; } return; } const k = P.R <= r[0] ? 1 : 1 - smoothstep(r[0], r[1], P.R);
    P.growth = this.base * this.land * k; if (k < 1) { const top = rToMass(r[1]); if (P.massTarget > top) P.massTarget = Math.max(P.mass, top);
      if (!this.fullT && k < 0.75) { this.fullT = true; if (g.hud && g.hud.toast) g.hud.toast('FULL', this.st.ch.id === 'fission' ? 'Enough eaten. The machine is waiting.' : 'It will not grow much more here. Finish the chapter.', 'tier'); } }
  }
  /** the chapter is won: what the hero is now is what it carries on. Nothing digests, heals or hurts any more while the closing scene runs */
  freeze() {
    const g = this.g, P = g.player; if (!this.on || !P) return null; P.growth = 0; P.massTarget = P.mass; P.wound = 0; P.invuln = Math.max(P.invuln || 0, 600); this.mass = P.mass;
    const lvl = {}, cnt = {}; for (const k of IDS) lvl[k] = P.lvl[k] | 0; for (const c in P.cnt) cnt[c] = +P.cnt[c].toFixed(3);
    const gone = this.g.monsters.filter((m) => m !== P && !m.human && (!m.alive || m.swallowed) && !m.leftBehind).map((m) => m.palKey), got = IDS.filter((k) => lvl[k] > (this.C.lvl[k] | 0));
    return (this.rec = { v: 1, h: dispH(P.R, g.tier), lvl, cnt, form: P.maxForm | 0, gone, got, eaten: this.C.eaten + (g.stats.items | 0), secs: Math.round(this.C.secs + (g.elapsed || 0)) });
  }
  /** the end screen is about to be built: the numbers on it are the ones that were saved */
  settle() { const P = this.g.player; if (!this.rec || !P) return; P.mass = P.massTarget = this.mass; P.R = P.peakR = massToR(this.mass); for (const k of IDS) P.lvl[k] = this.rec.lvl[k]; for (const c in this.rec.cnt) P.cnt[c] = this.rec.cnt[c]; }

  // ------------------------------------------------------------------ the start card
  /** what happened since the last chapter ('' for the first) */
  since() {
    const C = this.C, n = (k) => { const m = this.g.monsters.find((x) => x.palKey === k); return (m && m.name) || k.toUpperCase(); }, rv = this.g.monsters.find((m) => !m.isPlayer && m.alive), here = C.gone.filter((k) => this.g.monsters.some((m) => !m.isPlayer && m.palKey === k));
    if (here.length && this.E.again && rv) return this.E.again.replace('{rival}', rv.name);   /* one text for a rival that was swallowed and is back, not two that contradict each other */
    let s = this.E.since.replace('{rival}', rv ? rv.name : 'The other one'); if (here.length && this.E.n > 9) s += here.length > 1 ? ' You had swallowed them both. Neither agreed with you.' : ` You had swallowed ${n(here[0])}. It did not agree with you.`; return s;
  }
  stripHtml() {
    const C = this.C, chips = abilNames(C.lvl).map((t, i) => { const k = IDS.filter((x) => C.lvl[x] > 0)[i], nw = C.given.includes(k); return `<span class="c${nw ? ' n' : ''}">${nw ? 'NEW · ' : ''}${esc(t)}${nw && ABIL[k].key !== 'PASSIVE' ? ` [${ABIL[k].key}]` : ''}</span>`; }).join('');
    return `<div><span class="k">${C.known ? 'CARRIED ON' : 'YOU ARE'}</span><span class="v">${esc(heightText(C.h))}</span>${chips}</div>${C.was ? `<div class="w">${C.was < C.h ? `It was ${esc(heightText(C.was))}. It ate on the way.` : `It was ${esc(heightText(C.was))}. It went hungry on the way.`}</div>` : ''}`;
  }
  /** over the chapter's title card (inside the cut-scene layer, so it leaves with it) */
  strip(pr) {
    if (this.E.n < 2 || typeof document === 'undefined') return; const root = document.getElementById('cine'); if (!root) return; const old = root.querySelector('.cy'); if (old) old.remove();
    const el = document.createElement('div'); el.className = 'cy'; el.innerHTML = this.stripHtml(); root.appendChild(el); setTimeout(() => el.classList.add('on'), 60); const off = () => { el.classList.remove('on'); setTimeout(() => el.remove(), 600); }; if (pr && pr.then) pr.then(off, off); else setTimeout(off, 8000);
  }
  // ------------------------------------------------------------------ the end screen
  /** after HUD.showEnd: its "Abilities" line becomes "carried on", with what is new and where to go next */
  endBlock(next) {
    const st = typeof document !== 'undefined' && document.getElementById('e-stats'), r = this.rec; if (!st || !r || !next) return; const last = [...st.querySelectorAll('.ab')].filter((x) => !x.classList.contains('f-grow')).pop(); if (last) last.remove();
    const N = ENTRY[next.id], row = (cls, a, b) => `<div class="${cls}"><span>${esc(a)}</span><b>${esc(b)}</b></div>`, have = abilNames(r.lvl), nw = {}; for (const k of r.got) nw[k] = r.lvl[k];
    const h = `<div class="ab cy">` + row('cy1', 'Carried on', [heightText(r.h), ...have].join(' · ')) + (r.got.length ? row('cy2', 'New in this chapter', abilNames(nw).join(' · ')) : '') + row('cy2', 'This life so far', lifeText(r)) + (N && N.aim ? row('cy2', `Next: ${next.title}`, N.aim) : '') + '</div>';
    const gr = st.querySelector('.f-grow'); if (gr) gr.insertAdjacentHTML('afterend', h); else st.insertAdjacentHTML('afterbegin', h);   /* at the top: on a small screen the rest scrolls */
  }
  dispose() { const P = this.g.player; if (P && Object.prototype.hasOwnProperty.call(P, 'roarHeld')) delete P.roarHeld; }
}
