// ONLINE duel: who counts what the world does to a player. Cars, shells, falling walls, sharks and food are simulated on each PC by itself and are never quite the same on both, so the PC of the
// player they meet counts them (what you see is what hurts and feeds you) and tells the host, who adds it up. Blows of the other monster, atomic blasts, falls, limbs, levels and meals of
// monsters stay the host's (js/net.js).
//   guest   s.w = [tier, health lost, mass lost, mass eaten, the six counters]: totals since the match or the tier began, so a lost report loses nothing
//   host    s.a.k = the first three totals it has added, so the guest can lay what is still on the way over the host's numbers instead of seeing its health jump back
import { knockDown } from './combat_core.js';
const CNT = ['life', 'vehicle', 'structure', 'nature', 'energy', 'military'], r3 = (v) => Math.round(v * 1000) / 1000, r7 = (v) => +(+v).toPrecision(7);
const zero = (t) => [t | 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
const byWorld = (m, src, kind) => (!src || src === m || !m.game.monsters.includes(src)) && kind !== 'nuke' && kind !== 'blast';

/** guest: no monster falls by this PC's own counting (the host says when), and the world hurts only the monster that lives here. own(loss, mass): told what it took */
export function guard(m, own) {
  const h0 = m.hurt; m.hurt = function (src, amount, kind = 'hit', dx = 0, dz = 0, hpAmt = -1) {
    const w = byWorld(m, src, kind); if (w && !own) return 0; if (m.downed > 0) return h0.call(m, src, amount, kind, dx, dz, hpAmt);
    const hp = m.hp; m.hp = hp + 1; const got = h0.call(m, src, amount, kind, dx, dz, hpAmt); const loss = Math.max(0, hp + 1 - m.hp); m.hp = Math.max(Math.min(hp, 0.001), hp - loss); if (w) own(Math.min(loss, hp + 0.02), got > 1e-6 ? got : 0); return got; };
}
export class NetWorld {
  constructor(net, g, me, rm) {
    this.net = net; this.g = g; this.me = me; this.rm = rm; this.host = net.host; this.T = zero(g.tier); const T = () => this.T;
    if (this.host) {
      const h0 = rm.hurt, s0 = rm.stunFor, g0 = rm.grab, f0 = rm.gain; this.free = () => { rm.hurt = h0; rm.stunFor = s0; rm.grab = g0; rm.gain = f0; };   /* its player has left: it lives here from now on */ rm.hurt = function (src, a, kind = 'hit', ...r) { if (byWorld(rm, src, kind)) { rm._byW = g.t; return 0; } return h0.call(rm, src, a, kind, ...r); };
      rm.stunFor = (t) => { if (rm._byW !== g.t) s0.call(rm, t); }; rm.gain = () => {}; rm.grab = (e) => { const mt = rm.massTarget, hp = rm.hp, sc = rm.score; g0.call(rm, e); rm.massTarget = mt; rm.hp = hp; rm.score = sc; };   /* its copy still empties the streets here, but it is fed over there */
    } else {
      const n0 = me.gain, c0 = me.addCount, g0 = me.grab; me.gain = (...a) => { n0.apply(me, a); T()[3] += me.lastGain; }; me.addCount = (c, u) => { c0.call(me, c, u); const i = CNT.indexOf(c); if (i >= 0) T()[4 + i] += u; };
      me.grab = (e) => { const mt = me.massTarget, hp = me.hp; g0.call(me, e); if (e.chunk) T()[3] += me.massTarget - mt; T()[1] -= me.hp - hp; };
    }
  }
  /** guest: the world hurt me */
  took(loss, mass) { this.T[1] += loss; this.T[2] += mass; }
  report() { const T = this.T; return this.host ? [r7(T[1]), r7(T[2]), r7(T[3])] : T.map((v, i) => (i < 4 ? r7(v) : r3(v))); }
  /** a new tier: the units changed */
  tier(t) { this.T = zero(t); }
  /** host: add what the guest's PC counted since the last report */
  add(w) {
    const T = this.T, m = this.rm; if (!Array.isArray(w) || w.length !== 10 || w[0] !== (this.g.tier | 0) || !w.every(Number.isFinite)) return; if (T[0] !== w[0]) this.tier(w[0]); const A = this.T, hp = w[1] - A[1], ms = w[2] - A[2], fd = w[3] - A[3];
    if (m.alive && !m.swallowed) {
      if (ms > 0) { m.massTarget = Math.max(m.startMass, m.massTarget - ms); m.mass = Math.max(Math.min(m.startMass, m.mass), m.mass - 0.7 * ms); m.wound = Math.min(m.wound + ms, 0.8 * m.massTarget); }
      if (fd > 0) { m.massTarget += fd; m.score += fd; } if (!(m.downed > 0)) { m.hp = Math.max(0, Math.min(1, m.hp - hp)); if (hp > 0.002) { m.lastHurt = this.g.t; m.hit = Math.max(m.hit, 0.3); } if (m.hp <= 0) knockDown(m, null, m.startMass); }
      for (let i = 0; i < 6; i++) { const d = w[4 + i] - A[4 + i]; if (d > 0) m.addCount(CNT[i], d); }
    } this.T = w.slice();
  }
  /** guest: the host's numbers for me, plus what it has not heard of yet */
  lay(m, k) { if (!Array.isArray(k)) return; const T = this.T; if (!(m.downed > 0)) m.hp = Math.max(0.001, Math.min(1, m.hp - (T[1] - k[0]))); m.massTarget = Math.max(m.startMass, m.massTarget + (T[3] - k[2]) - (T[2] - k[1])); }
}
/** ONLINE: the houses. Each PC lets its own fall (shells, falling parts and chance differ), and one stood here that was long gone there. Both tell what is left of the damaged ones, a few in
 *  each report, in turn; whoever still has clearly more of a house for WAIT seconds lets it come down too. What is left never grows, so both end at the lesser of the two. First world only. */
const AT_ONCE = 8, SLACK = 0.12, WAIT = 1.6;
export class NetHouses {
  constructor(g) { this.g = g; this.at = 0; this.late = new Map(); this.fixed = 0; this.C = g.city; }
  on() { const g = this.g; return (g.tier | 0) === 0 && g.city === this.C && !!this.C && !!g.destroy && Array.isArray(this.C.buildings); }
  /** [index, percent left, ...] */
  report() { if (!this.on()) return null; const B = this.C.buildings, n = B.length, out = []; for (let k = 0; k < n && out.length < 2 * AT_ONCE; k++) { const i = this.at; this.at = (this.at + 1) % n; const b = B[i]; if (b.count < b.initialCount) out.push(i, Math.ceil(100 * b.count / b.initialCount)); } return out.length ? out : null; }
  hear(a) {
    if (!Array.isArray(a) || !this.on()) return; const B = this.C.buildings, t = this.g.t;
    for (let q = 0; q + 1 < a.length && q < 2 * AT_ONCE; q += 2) { const b = B[a[q]], left = a[q + 1] / 100; if (!b || !(left >= 0 && left <= 1)) continue; const more = b.count / b.initialCount - left;
      if (more <= SLACK || this.g.destroy.jobs.some((j) => j.b === b)) { this.late.delete(b); continue; } const l = this.late.get(b); if (l === undefined) this.late.set(b, t); else if (t - l > WAIT) { this.late.delete(b); this.fell(b, left); } }
  }
  fell(b, left) {
    const D = this.g.destroy; this.fixed++; if (left < 0.15) { if (D.cutBase(b, null, 1) > 0 && b.count / b.initialCount > left) return; }   /* the rest comes down by itself */
    let need = b.count - Math.round(left * b.initialCount); const up = []; for (let k = b.cells.length - 1; k >= 0 && need > 0; k--) if (b.cells[k]) { up.push(k); need--; } if (up.length) D.pushJob(b, up.reverse(), null);   /* from the roof down */
  }
}
