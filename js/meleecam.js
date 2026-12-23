// MELEE CAMERA (owner: the melee lane): from behind, the hero's own back hides its mouth. While the player's monster bites, eats, is held or is swallowed, the view swings to its flank,
// lower and closer, and drifts back afterwards. Only the picture turns: camYaw (steering, aim) is never written. Off for people, while breathing fire and with reduced motion (then it only comes closer).
import { clamp, damp } from './util.js';
import { cellAt } from './camarm.js';
import { HOLD } from './melee.js';
const wrap = (a) => a - Math.PI * 2 * Math.round(a / (Math.PI * 2));
//            swing: angle off the line of attack; max: the most it turns; near: arm length; pitch: the highest look; hold: s it stays after the end
const SHOT = { eat: { swing: 1.4, max: 1.6, near: 0.62, pitch: 0.24, hold: 0.25 }, held: { swing: 1.35, max: 1.6, near: 1, pitch: 0.24, hold: 0.2 }, bite: { swing: 1.25, max: 1.2, near: 0.78, pitch: 0.22, hold: 1.1 } };
const S = { k: 0, off: 0, want: 0, near: 1, nearW: 1, pitch: 1, s: null, key: null, hold: 0, by: null, bx: 0, by0: 0, bz: 0, foe: 0 };
export const meleeShot = S;
export function meleeCamReset() { S.k = S.off = S.want = S.hold = S.foe = 0; S.near = S.nearW = 1; S.s = S.key = S.by = null; }
/** which shot the moment asks for */
function pick(G, P) {
  const c = P.caught; if (c) return [SHOT.held, c, c.a, P]; for (const s of G.swallowAnims) if (s.gl && !s.done) { if (s.by === P) return [SHOT.eat, s, P, s.m]; if (s.m === P) return [SHOT.held, s, s.by, P]; }
  if (P.clutch) return [SHOT.eat, P.clutch, P, P.clutch.o]; const e = P.mel; if (e && e.on && !e.quick && e.v && e.ph <= HOLD) return [SHOT.bite, e, P, e.v]; const b = P.melV; if (b && b.on && !b.quick && b.by) return [SHOT.bite, b, b.by, P]; return null;
}
/** is there room for the camera on this side? 0..3 points in the open */
function room(G, t, yaw, d) { const C = G.city; if (!C || !C.bgrid || G.tier > 0) return 3; let n = 0; for (let i = 1; i <= 3; i++) { const s = d * i / 3; if (!cellAt(C, t.x - Math.sin(yaw) * s, t.y + 0.25 * s, t.z - Math.cos(yaw) * s)) n++; } return n; }
/** once a frame, before the arm. f: the followed monster, t: the arm's root, d: the arm, pe: the pitch. Returns S: off (rad to add to the view), d, pitch; t is moved towards a bigger foe */
export function meleeCam(G, P, f, t, d, pe, dt) {
  const p = P.human || G.uwCam && P.breathOn || P.breathOn || (P.intro > 0) ? null : pick(G, P), still = !!(G.hud && G.hud.feel && G.hud.feel.reduced);
  if (p) {
    const [sh, key, a, o] = p; if (S.key !== key && !(S.key && S.s === sh && sh === SHOT.bite && S.hold > 0 && S.k > 0.3)) {   /* a new moment: choose the side once. Bites in a row keep the side they have */
      const ax = o === a ? a.yaw : Math.hypot(o.x - a.x, o.z - a.z) > 0.2 * a.R ? Math.atan2(o.x - a.x, o.z - a.z) : a.yaw, l = wrap(ax + sh.swing - G.camYaw), r = wrap(ax - sh.swing - G.camYaw); const cl = clamp(l, -sh.max, sh.max), cr = clamp(r, -sh.max, sh.max);
      const sc = (x) => room(G, t, G.camYaw + x, d * sh.near) - 0.45 * Math.abs(x - S.off); S.want = still ? 0 : sc(cl) >= sc(cr) ? cl : cr;
    }
    S.key = key; S.s = sh; S.hold = sh.hold; S.nearW = sh.near; S.by = a !== P && a.R > P.R ? a : null;
  } else if ((S.hold -= dt) <= 0) { S.hold = 0; S.key = null; }
  const on = S.hold > 0 && !P.breathOn; S.k = damp(S.k, on ? 1 : 0, on ? 5 : 2.4, dt); if (!on && S.k < 0.004) { meleeCamReset(); S.d = d; S.pitch = pe; return S; }
  S.off = on ? damp(S.off, S.want, 4.5, dt) : S.want * S.k; if (!on) S.want = S.k > 0.02 ? S.off / S.k : 0; S.near = damp(S.near, on ? S.nearW : 1, on ? 4.5 : 2.4, dt); S.d = d * S.near; S.pitch = pe + (Math.min(pe, S.s ? S.s.pitch : pe) - pe) * S.k;
  /* held or bitten by something bigger: that one must be in the picture too */
  S.foe = damp(S.foe, on && S.by ? 1 : 0, on ? 4.5 : 2.4, dt); if (S.by) { S.bx = S.by.x; S.by0 = S.by.y + 1.1 * S.by.R; S.bz = S.by.z; const w = S.foe * (S.s === SHOT.held ? 0.55 : 0.4); t.mx = (S.bx - t.x) * w; t.my = (S.by0 - t.y) * w; t.mz = (S.bz - t.z) * w; S.d = S.d + (Math.max(S.d, (S.s === SHOT.held ? 3.4 : 2.9) * S.by.R) - S.d) * S.foe; } else t.mx = t.my = t.mz = 0;
  return S;
}
