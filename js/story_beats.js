// STORY: one small scene in the middle of a chapter, at the moment it is about (two or three shots, a few seconds, a recorded line, once), and the silent film's written titles for what is eaten in space
// (chapters 12 and 13 have no narrator: docs/STORY_SCRIPT.md). Never during a fight, a fall, a dive or another scene. Story.begin makes one, Story.tick and Story.onEat drive it.
import { SEA } from './world.js';

const key = (at, look, fov) => ({ at, off: [0, 0, 0], world: true, R: 1, look, fov });
const near = (g, r, want) => { const P = g.player; let b = null, bd = 1e18; g.ents.query(P.x, P.z, r, (e) => { if (!e.alive || e.abs || !want(e)) return; const d = Math.hypot(e.x - P.x, e.z - P.z); if (d < bd) { bd = d; b = e; } }); return b && { e: b, d: bd }; };
const rival = (g, k) => g.monsters.find((m) => !m.isPlayer && m.alive && !m.human && !m.swallowed && (!k || m.palKey === k) && !(m.intro > 0) && !(m.downed > 0));
const film = (m, a, up = 1.3) => ({ from: { at: 'other', orbit: [a, 7.4, 1.5], look: { at: 'other', off: [0, 1.2, 0] }, fov: 45 }, to: { at: 'other', orbit: [a * 0.45, 6.2, 1.2], look: { at: 'other', off: [0, up, 0] }, fov: 43 } });

const BEATS = {
  /** the first one to notice: a gull, and this is what it sees */
  spawn: { when: (st) => (st.cnt.sea || 0) >= 12, make: (st, g) => (g.player.subm ? null : [{ dur: 4, ease: 'sine', occlude: false, timeScale: 0.6, cam: { from: { at: 'hero', R: 1, orbit: [2.2, 6, 9], look: { at: 'hero', off: [0, 0, 0] }, fov: 40 }, to: { at: 'hero', R: 1, orbit: [0.7, 3, 4.4], look: { at: 'hero', off: [0, 0, 0] }, fov: 26 } }, say: 'A gull circles overhead, doing arithmetic.' }]) },
  /** somebody on the beach looks twice, and the beach empties */
  beach: { when: (st) => st.g.player.R >= 0.5 && st.g.player.R < 0.72, make(st, g) {
    const P = g.player, q = near(g, 55, (e) => e.k.name === 'Civilian' && e.y > SEA + 0.1); if (!q || q.d < 4 || P.subm) return null; const e = q.e, l = q.d, dx = (P.x - e.x) / l, dz = (P.z - e.z) / l;
    return [{ dur: 3.4, ease: 'sine', occlude: false, timeScale: 0.6, cam: { from: key([e.x - dx * 5 - dz * 2.2, e.y + 2.1, e.z - dz * 5 + dx * 2.2], [(e.x + P.x) / 2, (e.y + P.y) / 2 + 0.9, (e.z + P.z) / 2], 44), to: key([e.x - dx * 3.4 - dz * 1.8, e.y + 1.8, e.z - dz * 3.4 + dx * 1.8], [e.x * 0.35 + P.x * 0.65, e.y * 0.35 + P.y * 0.65 + 0.8, e.z * 0.35 + P.z * 0.65], 38) }, say: 'Please do not feed the... what is that?', who: 'LIFEGUARD' },
      { dur: 2.6, ease: 'sine', occlude: false, timeScale: 0.7, cam: { from: { at: 'hero', orbit: [0.5, 8, 1.2], look: { at: 'hero', off: [0, 1.5, 0] }, fov: 44 }, to: { at: 'hero', orbit: [0.3, 7, 1], look: { at: 'hero', off: [0, 1.6, 0] }, fov: 43 } }, on: [{ t: 0.3, do: 'roar', who: 'hero' }, { t: 0.7, do: 'fn', fn: () => { st.beats.scare = 14; } }] }];
  } },
  /** the other two are eating the same city */
  titans: { when: (st) => st.g.player.R >= 52, make: (st, g) => { const m = rival(g, 'gormaul'); return m && [{ dur: 4.4, ease: 'sine', occlude: true, timeScale: 0.7, cam: film(m, 0.6), say: 'GIANT APE CLIMBS TOWER, FINDS IT SHORT, EATS IT.', who: 'NEWS', on: [{ t: 0.9, do: 'roar', who: 'other' }], other: m }]; } },
  /** one rival is dead, the last one has seen who did it */
  world: { when: (st) => { const g = st.g; return g.tier === 3 && g.monsters.some((m) => !m.isPlayer && !m.human && !m.alive) && !!rival(g); }, make: (st, g) => { const m = rival(g); return m && [{ dur: 4.4, ease: 'sine', occlude: false, timeScale: 0.6, cam: film(m, -0.6), say: 'TWO MONSTERS REMAIN. OFFICIALS CALL IT PROGRESS.', who: 'NEWS', on: [{ t: 1.2, do: 'roar', who: 'other' }], other: m }]; } },
};

/* written titles: what was eaten -> the title, each once. A first match wins */
const TITLES = {
  solar: [[/^(The )?Moon$|moon/i, 'In which a moon is mistaken for an appetizer.'], [/^Mars$/, 'The red planet. Dry, but filling.'], [/asteroid/i, 'An asteroid belt, served loose.'], [/^Saturn$/, 'The ringed giant is eaten, rings first.'], [/^Jupiter$|^Neptune$|^Uranus$/, 'The gas giant proves to be mostly gas.'], [/^Earth$|^The Earth$/, 'Home. It tasted of salt.'], [/^Venus$|^Mercury$/, 'Served hot.']],
  horizon: [[/galaxy/i, 'A galaxy, swallowed like an oyster.'], [/nebula/i, 'A nebula: light, airy, slightly sweet.'], [/black hole/i, 'It bit back.'], [/quasar/i, 'Rich. One was enough. There were others.']],
};
const CSS = `#story-title{position:fixed;left:50%;bottom:23%;transform:translateX(-50%);z-index:7;pointer-events:none;max-width:min(34em,86vw);padding:.55em 1.5em .6em;background:rgba(4,4,8,.86);color:#f2ead8;font:italic 500 clamp(15px,min(1.5vw,3.6vh),25px)/1.35 Georgia,'Times New Roman',serif;text-align:center;text-wrap:balance;outline:1px solid rgba(242,234,216,.55);outline-offset:-6px;opacity:0;transition:opacity .5s}#story-title.on{opacity:1}body.cine #story-title{opacity:0}@media (max-width:760px),(max-height:500px){#story-title{bottom:26%}}`;

export class Beats {
  constructor(st) { this.st = st; this.g = st.g; this.def = BEATS[st.ch.id] || null; this.done = !!(st.g.cfg.cp); this.t = 0; this.next = 12; this.scare = 0; this.rows = (TITLES[st.ch.id] || []).slice(); this.q = []; this.showT = 0; this.gap = 0; this.el = null; }
  /** a moment when nobody minds a few seconds of film */
  calm() { const g = this.g, P = g.player; if (!P.alive || P.downed > 0 || P.stun > 0 || P.meltdown || P.intro > 0 || P.air || P.nukeT > 0 || (g.cine && g.cine.active) || g.ended) return false; if (P.hp !== undefined && P.hp < 0.35) return false; return !g.monsters.some((m) => m !== P && m.alive && !m.human && Math.hypot(m.x - P.x, m.z - P.z) < 6 * (m.R + P.R)); }
  tick(dt) {
    const g = this.g, P = g.player; this.t += dt; if (this.scare > 0) { this.scare -= dt; P.scareK = this.scare > 0 ? 0.8 : 0; }
    if (this.rows.length || this.q.length || this.showT > 0) this.titles(dt);
    if (this.done || !this.def || (this.next -= dt) > 0) return; this.next = 0.5; try { if (this.def.when(this.st) && this.calm()) this.play(); } catch (e) { console.error('beat', e); this.done = true; }
  }
  play() {
    const g = this.g, L = this.def.make(this.st, g); if (!L) { this.next = 2; return; } this.done = true; const vo = this.st.vo, P = g.player, actors = { hero: P }; let T = 0;
    const shots = L.map((s) => { if (s.other) actors.other = s.other; const d = s.say ? Math.max(s.dur, ((vo && vo.durOf(s.say)) || 0) + 0.9) : s.dur; T += d; return Object.assign({}, s, { dur: d, on: [...(s.say ? [{ t: 0.35, do: 'caption', text: (s.who ? s.who + ': ' : '') + s.say, dur: d - 0.8 }] : []), ...(s.on || [])] }); });
    P.invuln = Math.max(P.invuln || 0, T + 1.5); const yaw = g.camYaw, back = () => { if (g.story === this.st) g.camYaw = yaw; }; g.cine.play({ id: 'story-beat', letterbox: true, skippable: true, skipAfter: 0.3, shots, onEnd: () => { P.invuln = Math.min(P.invuln, 1.5); } }, { actors }).then(back, back);   /* the player goes on looking where they looked before */
  }
  onEat(e) { const n = e && e.k && e.k.name; if (!n || !this.rows.length) return; const i = this.rows.findIndex((r) => r[0].test(n)); if (i < 0) return; if (this.q.length < 2) this.q.push(this.rows[i][1]); this.rows.splice(i, 1); }
  titles(dt) {
    if (typeof document === 'undefined') return; if (this.g.cine && this.g.cine.active) return; if (this.showT > 0) { this.showT -= dt; if (this.showT <= 0 && this.el) { this.el.classList.remove('on'); this.gap = 9; } return; } if ((this.gap -= dt) > 0 || !this.q.length) return;
    if (!this.el) { if (!document.getElementById('story-title-css')) { const s = document.createElement('style'); s.id = 'story-title-css'; s.textContent = CSS; document.head.appendChild(s); } this.el = document.getElementById('story-title') || document.createElement('div'); this.el.id = 'story-title'; document.body.appendChild(this.el); }
    const t = this.q.shift(); this.el.textContent = t; this.el.classList.add('on'); this.showT = 2 + t.length * 0.05;
  }
  dispose() { if (this.el) { this.el.remove(); this.el = null; } const P = this.g.player; if (P) P.scareK = 0; }
}
