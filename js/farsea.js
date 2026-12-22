// THE OPEN SEA round the first island (tier 0; the sea world that follows takes over the same floor, js/tiers/isles_world.js nearFloor).
//  * FarSea: the sea floor as a plain function of (x, z), so it needs no grid and has no edge: the beach and shelf of world.js seaDepth, a slope down past the
//    twilight, then a basin about 2 km down with things worth finding: two reef banks a few metres under the surface, seamounts, a canyon that cuts the slope, a pit, a
//    whale fall, vent fields. The height grid of the city is filled from the same function, so there is no step where the grid ends.
//  * seaLimit / seaEdge: how far a monster may swim. Not a wall: past EDGE0 a current builds up that turns it back.
//  * seaLeash: a CPU monster may follow its prey out to sea, but not for ever.
//  * guests: the islands of the next, bigger world that stand on this one's horizon before the hero grows into it (js/scale.js preview). They are solid here too, and one
//    that would come up under a swimmer waits below until the swimmer has been carried clear.
// People keep the old limit (js/survivor.js), and so does the story chapter that is played in the sea (js/story_deep.js).
import { clamp, smoothstep, TAU, RNG } from './util.js';

/** how far out a monster can swim (m from the island's centre), and where the current begins */
export const SEA_LIMIT = 4000, SEA_EDGE0 = 3550, SHORE_LIMIT = 1085;
const SLOPE = 1.22, S1 = 310, D1 = 68.75 + 0.5 * 60 + 0.006 * 3600;   // world.js seaDepth up to S1 (slope 1.22 there), then straight on
const smin = (a, b, k) => { const h = clamp(0.5 + 0.5 * (b - a) / k, 0, 1); return b + (a - b) * h - k * h * (1 - h); };
const NA = 2048;

export class FarSea {
  /** W: the World it belongs to (seed, noise, coastR). plain: no landmarks (the sister islands of the sea world) */
  constructor(W, plain) {
    this.W = W; this.n = W.noise; this.plain = plain; const c = (this.ct = new Float32Array(NA + 2)); for (let k = 0; k <= NA + 1; k++) c[k] = W.coastR((k / NA) * TAU - Math.PI);
    const r = new RNG(((W.seed * 7919) ^ 0x5ea5ea) >>> 0), a0 = r.range(0, TAU), sp = TAU / 8, at = (i, d, o) => { const a = a0 + sp * i + r.range(-0.14, 0.14), dd = Math.max(d, this.coast(a) + 520); return { a, d: dd, x: Math.cos(a) * dd, z: Math.sin(a) * dd, ...o }; };
    this.th0 = a0;
    // top: depth of the top (m), r: flat radius, s: steepness of the flank
    this.mounts = plain ? [] : [
      at(0, 1720, { type: 'bank', top: 13, r: 135, s: 2.1 }), at(3, 2050, { type: 'bank', top: 19, r: 175, s: 1.9 }),
      at(1.5, 2350, { type: 'mount', top: 70, r: 60, s: 1.9 }), at(4.6, 2700, { type: 'mount', top: 240, r: 90, s: 1.7 }), at(6.2, 2150, { type: 'mount', top: 480, r: 70, s: 1.8 }),
      at(2.2, 3350, { type: 'mount', top: 760, r: 110, s: 1.5 }), at(5.5, 3500, { type: 'mount', top: 120, r: 80, s: 2.0 }), at(7.3, 3250, { type: 'mount', top: 900, r: 90, s: 1.5 }),
    ];
    this.pit = plain ? null : at(4, 3050, { type: 'pit', r: 420, deep: 620 });
    const th = a0 + sp * 6.9; this.canyon = plain ? null : { th, w: 70, deep: 230 };
    /** the places a chart would name: { type, x, z, top? }. sealife.js grows the vents and the whale falls on them, the minimap shows the banks */
    this.marks = plain ? [] : [...this.mounts, this.pit];
    this.basin = 1980; if (!plain) this.flat([['fall', 700, 1450], ['vent', 1550, 2100], ['fall', 1500, 2100], ['vent', 1550, 2100]]);
  }
  /** picks level ground for the whale falls and the vents: the flattest of a few hundred places at the right depth, well apart from the others */
  flat(want) {
    const C = []; for (let r = 1500; r <= 3500; r += 100) for (let k = 0; k < 40; k++) { const t = this.th0 + (k + (r % 200 ? 0.5 : 0)) * (TAU / 40), x = Math.cos(t) * r, z = Math.sin(t) * r, h = this.at(x, z); if (h > -650) continue; let s = 0; for (const [a, b] of [[30, 0], [-30, 0], [0, 30], [0, -30], [70, 70], [-70, -70]]) s = Math.max(s, Math.abs(this.at(x + a, z + b) - h) / Math.hypot(a, b)); C.push([x, z, -h, s]); }
    for (const [type, lo, hi] of want) { let best = null, bs = 1e9; for (const c of C) { if (c[2] < lo || c[2] > hi) continue; let q = c[3] + 0.00002 * Math.hypot(c[0], c[1]); for (const m of this.marks) if (Math.hypot(m.x - c[0], m.z - c[1]) < (m.type === 'mount' || m.type === 'bank' ? 300 : 900)) q += 1; if (q < bs) { bs = q; best = c; } } if (best) this.marks.push({ type, x: best[0], z: best[1] }); }
  }
  coast(th) { const f = ((th / TAU + 0.5) - Math.floor(th / TAU + 0.5)) * NA, k = f | 0, w = f - k; return this.ct[k] * (1 - w) + this.ct[k + 1] * w; }
  /** height of the floor (m, negative) at (x, z); only meaningful off the shore. s: distance off the shore when the caller knows it */
  at(x, z, s) {
    const d = Math.hypot(x, z), n = this.n; if (s === undefined) s = d - this.coast(Math.atan2(z, x)); if (s <= 0) return 0;
    let D = s <= 250 ? 0.05 * s + 0.0009 * s * s : s <= S1 ? 68.75 + 0.5 * (s - 250) + 0.006 * (s - 250) * (s - 250) : D1 + SLOPE * (s - S1); if (s < 240) return -D;
    const k = smoothstep(240, 800, s);
    D = smin(D, this.basin + 260 * n.fbm(x / 1500 + 5.1, z / 1500 - 2.2, 2), 260);
    D += k * (70 * n.fbm(x / 330 + 1.7, z / 330 + 8.8, 3) + 60 * Math.abs(n.n2(x / 620 - 4, z / 620 + 3)));   // spurs and gullies down the slope, low hills in the basin
    const C = this.canyon; if (C) { let da = Math.atan2(z, x) - C.th - 0.16 * Math.sin(d / 330) - 0.07 * Math.sin(d / 140 + 1); da -= TAU * Math.round(da / TAU); const l = da * d / (C.w * (1 + d / 2600)); if (l < 2.6 && l > -2.6) D += C.deep * Math.exp(-l * l) * smoothstep(255, 420, s) * (1 - smoothstep(1500, 2300, s)); }
    const P = this.pit; if (P) { const q = Math.hypot(x - P.x, z - P.z) / P.r; if (q < 2) D += P.deep * (1 - smoothstep(0.35, 1.9, q)); }
    for (let i = 0; i < this.mounts.length; i++) {
      const m = this.mounts[i], dx = x - m.x, dz = z - m.z; if (dx > 1700 || dx < -1700 || dz > 1700 || dz < -1700) continue; const q = Math.hypot(dx, dz), w = Math.max(0, q - m.r); let t = m.top + m.s * w * (1 - 0.00022 * w); if (t > D + 300) continue;
      const e = smoothstep(0, 1.2 * m.r, q); t += 3 * n.fbm(x / 34 + i * 7, z / 34, 2) * (1 - e) + e * 26 * n.fbm(x / 120 + i * 3, z / 120 - 6, 2) + 0.35 * m.s * Math.max(0, m.r * 0.3 - Math.abs(q - m.r)) * (1 - e); D = smin(D, Math.max(m.top * 0.6, t), 30 + 0.05 * D * (1 - Math.exp(-q / m.r / 2)));
    }
    return -Math.max(D, 9);
  }
  /** the deepest water within the swimming limit (m) */
  deepest() { if (this._d === undefined) { let m = 0; for (let j = -50; j <= 50; j++) for (let i = -50; i <= 50; i++) { const x = i * 80, z = j * 80, d = Math.hypot(x, z); if (d > SEA_LIMIT || d < 700) continue; const h = -this.at(x, z); if (h > m) m = h; } this._d = m; } return this._d; }
  /** a coarse map of the floor (N x N over +-E) as half floats into d, for the sea shader: the banks show pale from above, the basin dark. Yields between rows.
   *  The shore itself stays out of it (the fine depth texture has it, and a 40 m texel would blur land into the surf) */
  *grid(d, N, E, half) { for (let j = 0; j < N; j++) { for (let i = 0; i < N; i++) { const x = -E + ((i + 0.5) / N) * 2 * E, z = -E + ((j + 0.5) / N) * 2 * E, s = Math.hypot(x, z) - this.coast(Math.atan2(z, x)); d[j * N + i] = half(s < 130 ? -60 : this.at(x, z, s)); } if ((j & 15) === 15) yield; } }
}

// ------------------------------------------------------------------------------------------------ islands of the next world on this one's horizon
const GR = 2600, GSL = 1.1;
/** the flank an island of the sea world stands on inside the first island's waters (m under the sea at r metres from its centre; rad: its shore) */
export const flank = (r, rad) => -(60 + GSL * Math.max(0, r - rad));
/** highest of floor h and the guest islands at (x, z). G: list of { cx, cz, rad, up (0 hidden .. 1 risen), h(x, z) } in metres of this world */
export function guestTop(G, x, z, h) {
  for (let i = 0; i < G.length; i++) { const o = G[i], dx = x - o.cx, dz = z - o.cz; if (dx > o.R || dx < -o.R || dz > o.R || dz < -o.R || o.up <= 0) continue; const f = flank(Math.hypot(dx, dz), o.rad), t = Math.max(f, o.h(x, z)); if (t > h) h += (t - h) * o.up; }
  return h;
}
/** the next world's islands within reach become guests of world W (called when the preview starts). K: next units per metre. mons: the monsters now */
export function takeGuests(W, nw, K, mons) {
  const out = [];
  for (const o of nw.isles) {
    if (o.home || o.dead) continue; const cx = o.cx / K, cz = o.cz / K, rad = o.rad / K; if (Math.hypot(cx, cz) - rad > SEA_LIMIT + GR) continue;
    out.push({ o, cx, cz, rad, R: rad + GR, up: 1, k: K, h: (x, z) => o.h(x * K, z * K) / K });
  }
  for (const q of out) if (mons.some((m) => m.alive && Math.hypot(m.x - q.cx, m.z - q.cz) < q.rad * 1.25 + 4 * m.R + 120)) { q.up = 0; q.held = true; }
  W.guests = out.length ? out : null; for (const q of out) if (q.up < 1) sink(q);
  return out;
}
const sink = (q) => { const g = q.o.group; if (g) g.position.y = -(1 - q.up) * 260 * q.k; };
/** per frame: a held island pushes swimmers off the place it needs, then rises. Returns true while one is still down */
export function guestTick(g, dt) {
  const G = g.world && g.world.guests; if (!G) return false; let wait = false;
  for (const q of G) {
    if (q.up >= 1) continue; wait = true; let busy = false;
    for (const m of g.monsters) { if (!m.alive) continue; const dx = m.x - q.cx, dz = m.z - q.cz, d = Math.hypot(dx, dz) || 1, need = q.rad * 1.1 + 2.5 * m.R + 60; if (d < need) { busy = true; const v = (0.9 * m.R + 14 + 0.12 * q.rad) * smoothstep(0, 60, need - d + 20); m.x += dx / d * v * dt; m.z += dz / d * v * dt; } }
    if (busy && !q.said) { q.said = true; if (g.hud && g.hud.toast) g.hud.toast('THE SEA BED HEAVES', 'Something is coming up from below. The water carries you clear', 'tier'); g.sfx('quake', q.cx, q.cz, 1, 60); }
    if (busy && q.up <= 0) continue; if (!q.up) g.sfx('rumble', q.cx, q.cz, 1, 80);
    q.up = Math.min(1, q.up + dt / 7); sink(q);
  }
  return wait;
}
/** the preview is taken down (the swap, or a cancelled one): nothing may be left half way */
export function guestsDone(W) { if (W && W.guests) { for (const q of W.guests) { q.up = 1; sink(q); } W.guests = null; } }

// ------------------------------------------------------------------------------------------------ the edge
/** the furthest monster m may go from the centre of this world */
export function seaLimitOf(m) { const G = m.game, W = G.world; if (W.limit !== undefined) return W.limit; return !m.human && W.far && !(G.story && G.story.deep) && !(G.cfg && G.cfg.deep) && !(G.attract) ? SEA_LIMIT : SHORE_LIMIT; }
/** fish are lighter than houses: round the starting island what the hero eats at sea counts for more, so that going out to feed is a real choice (the city still feeds faster) */
export function seaMeal(m) { const G = m.game; return G.tier || !m.isPlayer ? 1 : 1 + 1.3 * (1 - smoothstep(25, 90, m.R)); }
/** Monster.update: keeps position p inside the world. In the open sea a current builds up over the last stretch and carries the swimmer back */
export function seaEdge(m, p, dt) {
  const lim = seaLimitOf(m), d = Math.hypot(p.x, p.z); if (lim === SEA_LIMIT && d > SEA_EDGE0) {
    const k = (d - SEA_EDGE0) / (SEA_LIMIT - SEA_EDGE0), v = (m.speed() * 1.25 + 0.4) * k * k * (3 - 2 * Math.min(1, k)); p.x -= (p.x / d) * v * dt; p.z -= (p.z / d) * v * dt;
    const G = m.game; if (m.isPlayer && k > 0.25 && !(G.t - (m._edgeT ?? -99) < 40)) { m._edgeT = G.t; if (G.hud && G.hud.toast) G.hud.toast('THE CURRENT TURNS YOU BACK', 'The wide ocean is too strong for you yet. Grow, and it opens', 'tier'); G.sfx('wade', m.x, m.z, 0.8, m.R); }
  }
  if (lim === SEA_LIMIT && d > SHORE_LIMIT + 60 && m.isPlayer && !m._openSea) { m._openSea = true; const G = m.game; if (G.t > 20 && G.hud && G.hud.toast) G.hud.toast('THE OPEN SEA', 'Your island is on the map. Not everything out here is smaller than you', 'tier'); }
  const e = Math.hypot(p.x, p.z); if (e > lim) { p.x *= lim / e; p.z *= lim / e; }
}
/** Brain.update, last: a CPU monster that has gone past the shelf after its prey turns home after LEASH seconds, or at once when there is nothing to chase */
export function seaLeash(b, dt) {
  const m = b.m, G = b.G, W = G.world; if (W.limit !== undefined || !W.far) return; const d = Math.hypot(m.x, m.z), out = d > SHORE_LIMIT - 60;
  if (!out) { if (d < 800) b.seaT = 0; else b.seaT = Math.max(0, (b.seaT || 0) - 0.3 * dt); return; }
  const r = b.rival, chase = r && r.alive && (b.mode === 'hunt' || b.mode === 'fight') && Math.hypot(r.x - m.x, r.z - m.z) < 30 * m.R + 260; b.seaT = (b.seaT || 0) + (chase ? dt : 6 * dt);
  if (b.seaT > 35 || !chase) { const l = d || 1, w = 0.35 * Math.sin(b.wander || 0); m.in.x = -(m.x + m.z * w) / l; m.in.z = -(m.z - m.x * w) / l; if (m.swim && !(b.hideT > G.t)) m.swim.dive = false; }
}

// ------------------------------------------------------------------------------------------------ long swims
/** CRUISE: a swimmer that keeps going straight through open water picks up speed, the more the smaller it is (a hatchling would need a quarter of an hour to the slope).
 *  Falls off at once on a turn, a stop, a hit or in shallow water. Returns the factor on the swim speed (1..) */
export function cruise(sw, m, dt) {
  const W = m.game.world, u = W.unit || 1, r = m.R / u, dep = -m.groundY / u; if (!m.isPlayer || W.far === undefined && W.limit === undefined) return 1;
  const go = Math.hypot(m.in.x, m.in.z) > 0.6 && m.stun <= 0 && dep > Math.max(6, 2.2 * r) && !(m.game.t - m.lastHurt < 4), yaw = m.yaw; let da = yaw - (sw.cyaw ?? yaw); da -= TAU * Math.round(da / TAU); sw.cyaw = yaw; const turn = Math.abs(da) / Math.max(dt, 1e-3);
  sw.cr = clamp((sw.cr || 0) + (go ? dt / 5 : -dt / 0.8) - Math.max(0, turn - 0.7) * dt * 0.8, 0, 1);
  const top = 1 + 2.6 / (1 + 0.55 * r) + 0.25; return 1 + (top - 1) * sw.cr * sw.cr * (3 - 2 * sw.cr);
}

// ------------------------------------------------------------------------------------------------ how far one sees
/** m from the centre past which a swimmer is out at sea: the air over the open water is clearer, so its island stays in sight (added to the 700 m of the fog law, js/game.js) */
export const seaSight = (W, x, z) => (W.far && W.limit === undefined ? 1.35 * Math.max(0, Math.hypot(x, z) - 950) : 0);
/** clear blue water off the shelf: how much further than 30 m one sees under water (m, js/swim.js deepLook; js/sealife.js reads the fog) */
export const seaClear = (bedM) => 50 * smoothstep(60, 320, bedM);
