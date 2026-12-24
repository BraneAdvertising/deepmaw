// WHAT THE HEAT RAY DOES TO A WALL (effects lane, round 33): where the beam stands on a house, a machine or the street it throws fire back, melts, and leaves the place burning.
//   splash   tongues of fire and hot gas driven back and sideways off the surface
//   drops    molten stuff that runs out of the hole and falls, glowing, to the street, where it splashes
//   smoke    a dark column that climbs from the place, lit from below as long as it burns
//   after    the beam moves on or stops: the hole catches fire (Destruction.ignite), cinders keep falling for a moment
// Called by js/moves.js (impact) while the beam touches something, about 22 times a second; nothing here runs without a beam. Sizes in the width of the beam, which grows with the monster.
import { UNIT, clamp } from './util.js';
import { lightPulse } from './locallight.js';

const _c = [0, 0, 0, 0], _d = [0, 0, 0, 0], col = (o, r, g, b, a) => { o[0] = r; o[1] = g; o[2] = b; o[3] = a; return o; }, S = new WeakMap();
/** G, the monster, the place, the direction of the beam, its drawn radius vw; wall: a house (else a thing or the ground) */
export function rayBurn(G, m, x, y, z, d, vw, wall) {
  const F = G.fx, u = UNIT.u, lo = F.mobile || G.quality === 'low', N = F.norm, A = F.add, w = clamp(vw, 0.5 * u, 13 * u), rn = F.rnd, sp = 6 * u * Math.sqrt(w / u), T = clamp(Math.sqrt(w / (2.2 * u)), 0.8, 2.4); /* the fire of a giant is bigger and slower */ let s = S.get(m); if (!s) S.set(m, (s = { t: 0, x: 0, y: -1e9, z: 0, f: -9, n: 0 })); s.n++;
  /* which way is out of the wall: against the beam, flat */
  const h = Math.hypot(d.x, d.z) || 1, ox = -d.x / h, oz = -d.z / h, sx = -oz, sz = ox, gy = F.gyAt(x, z);
  for (let i = lo ? 1 : 3; i > 0; i--) { const a = rn(), b = rn(), v = sp * (0.7 + 0.8 * Math.random()), g = 1.1 - 0.5 * Math.random(); col(_c, 0.045, 0.038, 0.033, 0.75); N.as(N.spawn(x + ox * 0.3 * w, y + b * 0.5 * w, z + oz * 0.3 * w, ox * v * 0.8 + sx * a * v, (0.5 + 0.6 * b) * v, oz * v * 0.8 + sz * a * v, T * (0.7 + 0.7 * Math.random()), 0.8 * w, (2.4 + 1.6 * Math.random()) * w, _c, _c, -1.2 * u, 2.4 / T), 3, -1e5, g, 2.9 / T, 0.4); }
  if (s.n % (lo ? 3 : 1) === 0) for (let i = 0; i < 2; i++) { const v = sp * (0.3 + 1.1 * Math.random()), q = (0.08 + 0.13 * Math.random()) * w + 0.03 * u; col(_c, 5, 2.3 + rn() * 0.5, 0.7, 1); col(_d, 2.2, 0.35, 0.04, 0.7); A.spawn(x + ox * 0.35 * w, y - 0.2 * w, z + oz * 0.35 * w, ox * v * 0.7 + sx * rn() * v * 0.7, v * 0.55 * Math.random(), oz * v * 0.7 + sz * rn() * v * 0.7, T * (1 + 1.1 * Math.random()), q, q * 0.55, _c, _d, 11 * u, 0.12); }
  if (s.n % (lo ? 8 : 4) === 0) F.smokeCol(x + ox * 0.9 * w, y + 0.6 * w, z + oz * 0.9 * w, 1.5 * w, 1, 0x2a2623, 4.5 + Math.min(6, w / u), 1.5);
  if (wall && s.n % 3 === 0 && y - gy > 3 * w && y - gy < 80 * u) { const q = 0.15 * w + 0.03 * u; col(_c, 4, 1.7, 0.45, 1); col(_d, 1.6, 0.22, 0.02, 0.8); A.spawn(x + ox * 0.4 * w + sx * rn() * 0.7 * w, y - 0.7 * w, z + oz * 0.4 * w + sz * rn() * 0.7 * w, ox * 0.6 * u, -1 * u, oz * 0.6 * u, Math.sqrt(2 * (y - gy) / (11 * u)), q, q * 0.7, _c, _d, 11 * u, 0.02); }   /* it runs out of the hole and falls to the street */
  /* the place burns on when the beam has moved away by a few widths, or every second and a half */
  const mv = Math.hypot(x - s.x, y - s.y, z - s.z); if (wall && G.destroy && G.destroy.ignite && (mv > 3.2 * w && G.t - s.f > 0.3 || G.t - s.f > 1.4)) { s.x = x; s.y = y; s.z = z; s.f = G.t; G.destroy.ignite(x + ox * 0.35 * w, y - 0.3 * w, z + oz * 0.35 * w, clamp(0.85 * w, 0.8 * u, 7 * u), (9 + 7 * Math.random()) * Math.min(1.6, T), m); lightPulse(x + ox * w, y, z + oz * w, 10 * w, 0xff9a48, 1.1, 0.4); }
}
