// COACH: teaches the game while it is played. One short line at a time over the claws; a line goes when the player has done it, and what was learned once never comes back
// ('dm_coach'). Nothing is locked and nobody has to wait for it. Not in Survival (a person has other keys, js/ui.js survUi). Called by the HUD at its own 12 times a second.
import { label } from './keys.js';
import { SWALLOW, pvpOpen } from './monster.js';

const KEY = 'dm_coach', load = () => { try { const a = JSON.parse(localStorage.getItem(KEY)); return Array.isArray(a) ? a : []; } catch (e) { return []; } };
const K = (a) => `<kbd>${label(a)}</kbd>`, B = (g, n) => `<kbd>${g.pad.glyph(n)}</kbd>`;
const FED = { dash: 'Cars', stomp: 'Buildings', roar: 'People and animals', whirl: 'Soldiers and tanks', breath: 'Street lamps and power poles' }, NAME = { dash: 'Dash', stomp: 'Stomp', roar: 'Atomic Breath', whirl: 'Tail Sweep', breath: 'Heat Ray' };
const near = (g) => { let b = null, d = 1e9; if (pvpOpen(g)) for (const m of g.monsters) if (m !== g.player && m.alive && !m.human && !(m.intro > 0)) { const q = Math.hypot(m.x - g.player.x, m.z - g.player.z); if (q < d) { d = q; b = m; } } return b && d < 25 * Math.max(b.R, g.player.R) ? b : null; };
/* id, when it may show, the line (mode: 'key' | 'pad' | 'touch'), when it is done. In this order; the last two wait for their moment and come first then */
const STEPS = [
  { id: 'big', now: true, when: (g) => { const m = near(g); return m && m.R >= SWALLOW * g.player.R; }, say: () => 'That one can swallow you. <b>Get away and grow.</b>', secs: 7 },
  { id: 'prey', now: true, when: (g) => { const m = near(g); return m && g.player.R >= SWALLOW * m.R; }, say: () => 'You are big enough now. <b>Touch it to swallow it.</b>', secs: 7 },
  { id: 'move', say: (g, m) => (m === 'pad' ? '<kbd>Left stick</kbd> Move' : `${K('fwd')}${K('left')}${K('back')}${K('right')} Move`), touch: false, done: (c, g) => c.walk > 3 * g.player.R },
  { id: 'look', say: (g, m) => (m === 'pad' ? '<kbd>Right stick</kbd> Look around' : '<kbd>Mouse</kbd> Look around'), touch: false, done: (c) => c.turn > 1.2 },
  { id: 'eat', say: () => 'Touch things <b>smaller than you</b> to eat them. <b>You grow.</b>', done: (c, g) => g.stats && g.stats.items - c.items >= 8 },
  { id: 'bite', say: (g, m) => (m === 'pad' ? `${B(g, 'RT')} Bite what is too big to swallow` : '<kbd>Left click</kbd> Bite what is too big to swallow'), touch: false, when: (g) => !g.story || g.player.R > 0.9, done: (c) => c.bites > 1 },
  { id: 'power', when: (g, c) => !!c.power(g), say: (g, m, c) => { const id = c.power(g); return id ? `${FED[id]} fill this claw: <b>${NAME[id]}</b>` : ''; }, secs: 9 },
];

export class Coach {
  constructor() { this.known = new Set(load()); this.el = null; this.cur = null; this.g = null; }
  ensure() { if (this.el) return; const e = this.el = document.createElement('div'); e.id = 'h-coach'; e.setAttribute('role', 'status'); document.getElementById('hud').appendChild(e); }
  reset(g) { this.ensure(); this.g = g; this.cur = null; this.t = 0; this.gap = 1.5; this.walk = this.turn = this.bites = 0; this.px = this.pz = this.yaw = null; this.items = g.stats ? g.stats.items : 0; this.late = new Set(); this.pw = null; this.html = ''; this.el.className = ''; const P = g.player; if (P && !P._coach && P.bite) { P._coach = true; const b = P.bite, c = this; P.bite = function (...a) { c.bites++; return b.apply(this, a); }; } }
  /** the first power that has begun to fill: the line points at its claw */
  power(g) { if (this.pw) return this.pw; const P = g.player, C = { dash: 'vehicle', stomp: 'structure', roar: 'life', whirl: 'military', breath: 'energy' }; for (const id in C) if (!P.lvl[id] && P.cnt[C[id]] >= 1) return (this.pw = id); return null; }
  learn(id) { this.known.add(id); try { localStorage.setItem(KEY, JSON.stringify([...this.known])); } catch (e) { /* private mode */ } }
  mark(id) { if (this.lit === id) return; if (this.lit) { const o = document.querySelector(`#h-abil .slot[data-id="${this.lit}"] .sl-t`); if (o) o.classList.remove('coach'); } this.lit = id; if (id) { const n = document.querySelector(`#h-abil .slot[data-id="${id}"] .sl-t`); if (n) n.classList.add('coach'); } }
  hide(gap) { this.cur = null; this.gap = gap; this.el.classList.remove('on'); this.mark(null); }
  tick(g, dt) {
    if (g !== this.g || !this.el || g.benching) return; const P = g.player; if (!P || !P.alive || P.human || g.ended) { if (this.cur) this.hide(9); return; }
    if (this.known.size >= STEPS.length) return;
    if (this.px !== null) { const d = Math.hypot(P.x - this.px, P.z - this.pz); if (d < 4 * P.R && (P.in.x || P.in.z)) this.walk += d; let a = g.camYaw - this.yaw; a = Math.atan2(Math.sin(a), Math.cos(a)); if (Math.abs(a) < 1 && g.t - (g.lastMouseT || -9) < 0.3 /* the player's hand, not the camera on its own */) this.turn += Math.abs(a); } this.px = P.x; this.pz = P.z; this.yaw = g.camYaw;
    const busy = (g.cine && g.cine.active) || (g.scale && g.scale.cin) || P.intro > 0 || (g.touchMode && !document.getElementById('tut').classList.contains('hidden')) /* the thumbs' own first lesson */; if (busy) { if (this.cur) this.hide(1); return; }
    const mode = g.touchMode ? 'touch' : g.pad && g.pad.on ? 'pad' : 'key', c = this.cur;
    for (const s of STEPS) if (!this.known.has(s.id) && s.done && s !== c && s.done(this, g)) this.learn(s.id);   /* done before it was asked: known */
    if (c) { this.t += dt; const ok = c.done ? c.done(this, g) : this.t >= c.secs; if (ok && this.t > 1.2) { this.learn(c.id); this.hide(1.2); return; } if (this.t > 24) { this.late.add(c.id); this.hide(6); return; } }
    else if ((this.gap -= dt) > 0) return;
    const next = STEPS.find((s) => !this.known.has(s.id) && !this.late.has(s.id) && !(mode === 'touch' && s.touch === false) && (s === c || !s.when || s.when(g, this)) && (!c || s === c || s.now)); if (!next) return;
    if (next !== c) { this.cur = next; this.t = 0; } const h = next.say(g, mode, this); if (h !== this.html || next !== c) { this.html = h; this.el.innerHTML = h; this.el.classList.add('on'); this.mark(next.id === 'power' && mode !== 'touch' ? this.pw : null); }
  }
}
