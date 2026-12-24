// CAMERA ARM of the chase camera among buildings (monsters; the survivor indoors has js/indoor.js).
// The old test knew the thin wall slabs only (Building.solidAt) and looked at 24 points of the arm: it stepped over walls, and the camera sat in rooms with floors across the view.
//   1. the arm is tested against whole standing cells (rooms count as solid);
//   2. blocked: it rises over the obstacle, as far as LIFT, before it gets shorter;
//   3. it slides in and out instead of jumping;
//   4. a hero that is itself inside a building (or hard against one) has no free arm: the building is then cut open between the camera and the hero (js/indoor.js, DM_CUT 2: desktop tiers).
import { clamp, damp } from './util.js';
const LIFT = [0, 0.1, 0.2, 0.3, 0.42, 0.55], TOP = 1.25;
/** the building with a standing cell at this point, or null */
export function cellAt(C, x, y, z) {
  const a = C.bgrid.get(C.bkey(Math.floor(x / 32), Math.floor(z / 32))); if (!a) return null;
  for (const b of a) { if (b.count <= 0) continue; const lx = x - b.x0, lz = z - b.z0, ly = y - b.baseY; if (lx < 0 || lz < 0 || ly < 0) continue; const f = Math.floor((ly - 0.3) / 3); if (b.has(Math.floor(lx / 3), f < 0 ? 0 : f, Math.floor(lz / 3))) return b; }   /* 3 m cells and floors (building.js CELL, FH); the roof slab counts to its floor */
  return null;
}
/** free length of an arm of length d from s0 on; out.b: the building that stops it */
const HIT = { b: null };
function free(C, t, fx, fz, pe, d, s0, pad) {
  const cp = Math.cos(pe), sp = Math.sin(pe), n = clamp(Math.ceil((d - s0) / 1.4), 8, 64), st = (d - s0) / n; HIT.b = null;
  for (let i = 1; i <= n; i++) {
    const s = s0 + st * i, x = t.x - fx * cp * s, y = t.y + sp * s, z = t.z - fz * cp * s; let b = cellAt(C, x, y, z);
    if (!b && pad > 0 && i > n * 0.5) { const p = pad * (s / d); b = cellAt(C, x - fz * p, y, z + fx * p) || cellAt(C, x + fz * p, y, z - fx * p) || cellAt(C, x, y - p, z); }
    if (b) { HIT.b = b; return Math.max(s0, s - st); }
  }
  return d;
}
/** 0..1: how much of an arm of length d is free at this angle (js/meleecam.js asks before it chooses a side) */
export function armFree(G, t, yaw, pe, d, R) { const C = G.city; if (!C || !C.bgrid || !C.bkey || G.tier > 0) return 1; return free(C, t, Math.sin(yaw), Math.cos(yaw), pe, d, Math.min(1.0 * R, 0.4 * d), 0.35 + 0.12 * R) / d; }
export const ARM = { lift: 0, want: 0, hold: 0, dd: 0, cut: 0, b: null, depth: 0 };
export function armReset() { ARM.lift = ARM.want = ARM.hold = ARM.cut = ARM.depth = 0; ARM.dd = 0; ARM.b = null; }
/** once a frame. t: the arm's root (over the hero), d: the arm wanted, pe: the player's pitch, canCut: the cut shaders are in. Returns ARM: pitch to add (lift) and length (dd) */
export function armTick(G, t, fx, fz, pe, d, R, dt, canCut) {
  const A = ARM, C = G.city; A.pitch = pe; if (!C || !C.bgrid || !C.bkey || G.tier > 0) { armReset(); A.dd = d; return A; }
  const s0 = Math.min(1.0 * R, 0.4 * d), pad = 0.35 + 0.12 * R, inside = cellAt(C, t.x - fx * 0.6 * R, t.y, t.z - fz * 0.6 * R) || cellAt(C, t.x, t.y + 0.5 * R, t.z);
  /* a longer arm against a steeper look: a small rise is better than a short arm, a short arm better than looking straight down */
  let best = 0, bf = -1, bs = -9, ok = false; for (const l of LIFT) { const p = Math.min(TOP, Math.max(pe, pe + l)), f = free(C, t, fx, fz, p, d, s0, pad); const sc = f / d - 0.85 * l; if (sc > bs + 0.03) { bs = sc; bf = f; best = l; } if (f >= d * 0.985) { ok = best === l; break; } }
  if (!ok && bf < 0.45 * d && canCut) best = Math.min(best, 0.2);   /* no way over it: do not end up looking straight down as well */
  if (best >= A.want) { A.want = best; A.hold = 0.5; } else if ((A.hold -= dt) <= 0) A.want = best;
  A.lift = damp(A.lift, A.want, A.want > A.lift ? 6 : 1.6, dt); if (dt <= 0) A.lift = A.want;
  const pn = Math.min(TOP, Math.max(pe, pe + A.lift)), f = free(C, t, fx, fz, pn, d, s0, pad), b = HIT.b; let dn = f >= d * 0.985 ? d : f - 0.15 * pad;
  const near = Math.max(2.3 * R, 0.42 * d); let cut = 0;
  if (dn < near) { if (canCut) { dn = Math.max(dn, Math.min(d, Math.max(near, 0.72 * d))); cut = 1; } else dn = Math.max(dn, 1.2 * R + 0.6); }
  if (!(A.dd > 0) || Math.abs(A.dd - dn) > 3 * d) A.dd = dn; else A.dd = dn < A.dd ? (canCut ? damp(A.dd, dn, 11, dt) : dn) : damp(A.dd, dn, 2.6, dt);
  A.dd = Math.min(A.dd, d);
  /* the cut: while there is no free arm, and while the arm still slides in through a wall */
  const cp = Math.cos(pn), sp = Math.sin(pn), q = canCut && cellAt(C, t.x - fx * cp * A.dd, t.y + sp * A.dd, t.z - fz * cp * A.dd); if (q) { cut = 1; A.b = q; } else if (cut && b) A.b = b; else if (cut && inside) A.b = inside;
  A.cut = cut ? Math.min(1, A.cut + dt / 0.18) : Math.max(0, A.cut - dt / 0.3); if (!canCut) A.cut = 0; if (A.cut <= 0) A.b = null;
  A.pitch = pn; return A;
}
/** another monster's body where the chase camera wants to stand (it stood between FERROX's legs: a screen of red metal). The camera is lifted over it, the more the deeper it is in:
 *  a function of the two places only, so it neither pops nor drifts. at: the camera's place, changed here; f: the monster it follows */
export function overRivals(mons, f, at) {
  let up = 0; for (let i = 0; i < mons.length; i++) {
    const m = mons[i]; if (m === f || !m.alive || m.human || m.swallowed || m.leftBehind || m.intro > 0 || m.R < 0.45 * f.R) continue; const top = m.y + (m.downed > 0 ? 1.6 : 2.7) * m.R; if (at.y > top || at.y < m.y - 0.3 * m.R) continue;
    const d = Math.hypot(at.x - m.x, at.z - m.z) / m.R; if (d >= 2) continue; const k = d <= 1.15 ? 1 : 1 - (d - 1.15) / 0.85; up = Math.max(up, (top - at.y) * k * k * (3 - 2 * k));
  } at.y += up; return up;
}
/** a camera close behind the hero (a room, a wall at its back): the arm has no more length, and its own back filled the picture. Its skin then lets the scene through, the more the nearer the lens is.
 *  dist: from the lens to the middle of the hero. Once a frame; the uniform is in the skin's shader all the time (js/body_draw.js), so nothing is compiled */
export function ownBack(P, dist, dt) {
  const c = P.model && P.model.kz && P.model.kz.cur, U = c && c.BD && c.BD.skin.uBdNear; if (!U) return; const x = clamp((2.9 - dist / P.R) / 1.1, 0, 1), k = P.alive && P.intro <= 0 ? 0.72 * x * x * (3 - 2 * x) : 0; U.value = dt > 0 ? damp(U.value, k, 9, dt) : k; if (U.value < 0.02) U.value = 0;
}
