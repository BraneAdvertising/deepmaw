// Placement / drift helpers shared by the two space tiers (T4 solar system, T5 cosmos): the hostile drift type (military kinds that shoot) and the placer + drift-option builders
// of the scatterByMass groups. Pure data (no GL): runs in node for tools/supply_check.js.
//   spaceKit(LIM) -> { clear, zones, mixPlace, wander, hostile, spinOpt }  (LIM = the radius things are kept inside, a little under the hero's playable limit)
import { DRIFT } from './drift.js';
import { TAU, lerp } from './kit.js';

const _from = { x: 0, y: 0, z: 0 };
/** wander + shoot: military kinds fire at a hero (or rival) big enough to matter (R > 2.2), at most one shot per second across the whole tier, only inside a range that grows with the target */
DRIFT.hostile = (e, dt, ctx, ents) => {
  DRIFT.wander(e, dt, ctx, ents);
  const d = e.dr; if ((d.cd -= dt) > 0 || !ctx || !ctx.monsters) return;
  const mons = ctx.monsters; let best = null, bd = 1e9;
  for (let i = 0; i < mons.length; i++) { const m = mons[i]; if (!m.alive || m.intro > 0 || m.R < (d.minR ?? 2.2)) continue; const dx = m.x - e.x, dz = m.z - e.z, q = dx * dx + dz * dz, rg = (d.rg ?? 60) + 5 * m.R; if (q < rg * rg && q < bd) { bd = q; best = m; } }
  if (!best) { d.cd = 0.6; return; }
  if (ents.t - (ents._shotT || -9) < (d.gap ?? 1.0)) { d.cd = 0.3; return; }
  ents._shotT = ents.t; d.cd = d.every * (0.8 + 0.4 * ((e.id * 0.618) % 1));
  _from.x = e.x; _from.y = e.y + e.size * 0.45; _from.z = e.z; if (ctx.fire) ctx.fire(e.size > 7 ? 'missile' : 'shell', _from, best, e);
};

export function spaceKit(LIM) {
  /** true when (x, z) is at least `pad` clear of every exclusion body (S.bodies: the Sun and the planets / the Universe) */
  const clear = (S, x, z, pad) => { const B = S.bodies; for (let i = 0; i < B.length; i++) { const b = B[i], dx = x - b.x, dz = z - b.z, rr = b.r + pad; if (dx * dx + dz * dz < rr * rr) return false; } return true; };
  /** zones: [[probability weight, rMin, rMax], ...] (area-uniform inside a zone) */
  const zones = (zs, pad = 0) => {
    let tot = 0; for (const z of zs) tot += z[0];
    return (rng, s, ctx) => {
      const S = ctx.world.sites;
      for (let t = 0; t < 16; t++) {
        let u = rng.next() * tot, z = zs[0]; for (const q of zs) { if ((u -= q[0]) <= 0) { z = q; break; } }
        const r = Math.sqrt(lerp(z[1] * z[1], Math.min(z[2], LIM) ** 2, rng.next())), a = rng.range(0, TAU), x = Math.cos(a) * r, zz = Math.sin(a) * r;
        if (clear(S, x, zz, pad + s * 0.5)) { const p = ctx.tmpPt; p.x = x; p.z = zz; p.body = null; return p; }
      }
      return null;
    };
  };
  const mixPlace = (pa, pb, pA) => (rng, s, ctx) => (rng.next() < pA ? pa(rng, s, ctx) : pb(rng, s, ctx));
  // drift option builders: (size, rng, pt) -> ctx.add opts
  const wander = (spd, rad, o = {}) => (s, rng, pt) => { const r0 = Math.hypot(pt.x, pt.z), rr = Math.min(typeof rad === 'function' ? rad(s) : rad, LIM + 2 - r0); if (rr < 6) return undefined; return { drift: { type: 'wander', home: { x: pt.x, z: pt.z }, rad: rr, spd: typeof spd === 'function' ? spd(s, rng) : spd * rng.range(0.7, 1.3), turn: o.turn ?? 0.7, keep: 'land', bob: o.bob ? o.bob * s : 0 } }; };
  const hostile = (spd, rad, every) => (s, rng, pt) => { const r0 = Math.hypot(pt.x, pt.z), rr = Math.min(rad, LIM + 2 - r0); return { drift: { type: 'hostile', home: { x: pt.x, z: pt.z }, rad: Math.max(rr, 1), spd: spd * rng.range(0.7, 1.2), turn: 0.5, keep: 'land', cd: rng.range(1, 6), every, gap: 2 /* was 1: a monster that had just arrived was shot to the ground within 40 s, whatever it did */ } }; };
  const spinOpt = (rate) => (s, rng) => ({ drift: { type: 'spin', rate: rate * rng.range(0.5, 1.5) * (rng.next() < 0.5 ? 1 : -1), bob: 0 } });
  return { clear, zones, mixPlace, wander, hostile, spinOpt, LIM };
}
