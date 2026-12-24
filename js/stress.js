/* ---- STRESS ---- what is left of a house has to carry itself. Before this, any room that touched any other room stood for ever: a tower rested on one row of rooms.
   After a blow or a bite the house is weighed (weak): rooms that reach out too far from the walls that carry them, a storey with too little of itself left for the floors above, and a mass whose
   middle hangs out beyond its supports. If something fails the house gives notice first (strain: it groans, dust runs out along the tear, panes crack), the longer the bigger it is, and then goes
   through the ordinary collapse (Destruction.startCollapse: same pieces, same rubble, same accounting).
   The verdict depends on the rooms alone (no random numbers). Nothing runs while no house is damaged; no allocation per frame. */
import { LO } from './model_fx.js';
import { clamp } from './util.js';
import { CELL, FH } from './building.js';
import { SHARD } from './shards.js';
import { rubbleOf, bitCol } from './rubble.js';

export const STRESS = { on: true, fell: 0, warned: 0, ms: 0 };
const INF = 250, SPAN = { clap: 3, siding: 4, brick: 3, stone: 3 };   /* rooms (3 m) that a floor can reach out beyond the last wall under it; 4 for concrete and steel */
let D = new Uint8Array(4096);

/* how far every room is from a room that stands on the ground, counted sideways; straight up costs nothing, hanging from above costs two */
function reach(b, C) {
  const nx = b.nx, nz = b.nz, ny = b.ny, L = nx * nz, N = L * ny; if (D.length < N) D = new Uint8Array(N * 2); D.fill(INF, 0, N);
  const side = (y) => { for (let pass = 0, ch = true; ch && pass < 6; pass++) { ch = false;
    for (let z = 0, k = y * L; z < nz; z++) for (let x = 0; x < nx; x++, k++) { if (!C[k]) continue; let v = D[k]; if (x && C[k - 1] && D[k - 1] + 1 < v) v = D[k - 1] + 1; if (z && C[k - nx] && D[k - nx] + 1 < v) v = D[k - nx] + 1; if (v < D[k]) { D[k] = v; ch = true; } }
    for (let z = nz - 1, k = y * L + L - 1; z >= 0; z--) for (let x = nx - 1; x >= 0; x--, k--) { if (!C[k]) continue; let v = D[k]; if (x < nx - 1 && C[k + 1] && D[k + 1] + 1 < v) v = D[k + 1] + 1; if (z < nz - 1 && C[k + nx] && D[k + nx] + 1 < v) v = D[k + nx] + 1; if (v < D[k]) { D[k] = v; ch = true; } } } };
  for (let y = 0; y < ny; y++) { for (let k = y * L, e = k + L; k < e; k++) if (C[k]) { if (!y) D[k] = 0; else if (C[k - L]) D[k] = D[k - L]; } side(y); }
  for (let y = ny - 2; y >= 0; y--) { let ch = false; for (let k = y * L, e = k + L; k < e; k++) if (C[k] && C[k + L] && D[k + L] + 2 < D[k]) { D[k] = D[k + L] + 2; ch = true; } if (ch) side(y); }
  return N;
}
/** the rooms of b that cannot hold, ascending, or null */
export function weak(b) {
  const C = b.cells, L = b.nx * b.nz, nx = b.nx, ny = b.ny;
  if (b._span === undefined) {   /* as it was built nothing may fail: its own largest reach is the least allowed */
    let far = 0; if (b.foot) { const I = new Uint8Array(L * ny); for (let y = 0; y < ny; y++) { const f = b.foot[y] || [0, 0, nx, b.nz]; for (let z = f[1]; z < f[3]; z++) for (let x = f[0]; x < f[2]; x++) I[(y * b.nz + z) * nx + x] = 1; } for (let k = 0; k < I.length; k++) if (C[k]) I[k] = 1; const N = reach(b, I); for (let k = 0; k < N; k++) if (I[k] && D[k] < INF && D[k] > far) far = D[k]; }
    b._span = Math.max(SPAN[b.facade] || 4, far + 2);
  }
  const N = reach(b, C), S = b._span; let cut = ny, n = 0;
  /* storeys, from the top down: what stands above them, and where its middle is */
  let W = 0, sx = 0, sz = 0;
  for (let y = ny - 1; y >= 0; y--) {
    let A = 0, ax = 0, az = 0, x0 = 1e9, x1 = -1, z0 = 1e9, z1 = -1;
    for (let k = y * L, e = k + L; k < e; k++) if (C[k] && D[k] <= S) { const x = k % nx, z = ((k - y * L) / nx) | 0; A++; ax += x; az += z; if (x < x0) x0 = x; if (x > x1) x1 = x; if (z < z0) z0 = z; if (z > z1) z1 = z; }
    if (W > 8 && A) { const mx = sx / W, mz = sz / W; if (W / A > Math.max(8, 4.2 * (ny - 1 - y)) || mx < x0 - 0.9 || mx > x1 + 0.9 || mz < z0 - 0.9 || mz > z1 + 0.9) { cut = y; W = sx = sz = 0; } }
    W += A; sx += ax; sz += az;
  }
  const lo = (cut + 1) * L, out = []; for (let k = 0; k < N; k++) if (C[k] && (D[k] > S || (cut < ny && k >= lo))) { out.push(k); n++; }
  out.crush = cut < ny; return n ? out : null;
}

const Q = [];   /* houses that are about to give way: { b, by, t, T, at: places along the tear, n, d } */
let W0 = null;
/** called by Destruction.startCollapse once whatever hangs free has gone */
export function strain(De, b, by) {
  if (!STRESS.on || b.count <= 0 || b.noFail || De.game.tier) return; if (W0 !== De) { W0 = De; Q.length = 0; } for (const q of Q) if (q.b === b) { if (by) q.by = by; return; }
  const t0 = performance.now(), un = weak(b); STRESS.ms = Math.max(STRESS.ms, performance.now() - t0); if (!un || Q.length >= (LO ? 5 : 14)) return;
  /* the tear: failing rooms with a sound neighbour or an open side */
  const at = [], L = b.nx * b.nz, C = b.cells, step = Math.max(1, (un.length / 60) | 0); for (let i = 0; i < un.length && at.length < 48; i += step) { const k = un[i]; if (k >= L && C[k - L] && un.length > 20) continue; const y = (k / L) | 0, r = k - y * L; at.push(b.x0 + (r % b.nx + 0.5) * CELL, b.baseY + y * FH, b.z0 + (((r / b.nx) | 0) + 0.5) * CELL); }
  const T = clamp(0.3 + 0.075 * Math.sqrt(un.length), 0.45, 1.9); Q.push({ b, by, t: 0, T, at, n: un.length, d: 0 }); STRESS.warned++;
  if (un.length > 30) De.sfx('groan', b.cx, b.cz, clamp(un.length / 400, 0.35, 1), clamp(Math.sqrt(un.length) / 5, 1, 5));
}
const _o = { vx: 0, vy: 0, vz: 0, life: 5, kind: SHARD.masonry, gen: 0, stretch: [1, 0.4, 0.8] };
/** every step of Destruction.tick: at most one house goes in a step */
export function strainTick(De, dt) {
  if (W0 !== De) { W0 = De; Q.length = 0; } if (!Q.length) return; const G = De.game, fx = G.fx, P = G.player; let gone = false;
  for (let i = Q.length - 1; i >= 0; i--) {
    const q = Q[i], b = q.b; q.t += dt; if (b.count <= 0) { Q[i] = Q[Q.length - 1]; Q.pop(); continue; }
    if (q.t >= q.T && !gone) {
      Q[i] = Q[Q.length - 1]; Q.pop(); const un = weak(b); if (!un) continue; gone = true; STRESS.fell += un.length;
      De.startCollapse(b, q.by, un); if (b.count > 0) { b.supportDirty = true; De.mark(b, q.by); }   /* what stays is weighed again */ continue;
    }
    if (LO || !q.at.length || (P && Math.abs(P.x - b.cx) + Math.abs(P.z - b.cz) > 420) || (q.d -= dt) > 0) continue; const u = Math.min(1, q.t / q.T); q.d = 0.11 - 0.07 * u; const m = 1 + (q.n > 150 ? 1 : 0);
    for (let j = 0; j < m; j++) { const o = ((Math.random() * q.at.length / 3) | 0) * 3, x = q.at[o] + (Math.random() - 0.5) * 2.6, y = q.at[o + 1], z = q.at[o + 2] + (Math.random() - 0.5) * 2.6;
      fx.dust(x, y, z, 0.9 + 1.1 * u, 1, 0xcfc6b6, -4 / (0.9 + 1.1 * u)); _o.vx = (Math.random() - 0.5) * 1.5; _o.vz = (Math.random() - 0.5) * 1.5; _o.vy = -0.5; _o.life = 4 + Math.random() * 3; fx.addDebris(x, y - 0.2, z, 0.15 + 0.7 * u * Math.random() * Math.random() + 0.1, bitCol(rubbleOf(b), b.wallCol || 0xcccccc), _o);
      if (Math.random() < 0.25 * u) De.burstPanes(b, x, y + 1.5, z, 1.6, 5); }
    if (P && u > 0.4 && q.n > 80 && Math.hypot(P.x - b.cx, P.z - b.cz) < 160) fx.addShake(0.05 + 0.08 * u);
  }
}
export const strained = () => Q.length;
