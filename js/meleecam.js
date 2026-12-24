// MELEE CAMERA (owner: the melee lane): from behind, the hero's own back hides its mouth. While the player's monster bites, eats, is held or is swallowed, the view swings to its flank,
// lower and closer, and drifts back afterwards. Between the bites (THE DUEL VIEW) it stands aside of the hero's back, so that the rival it is fighting is never behind it. Only the picture turns: camYaw (steering, aim) is never written. Off for people, while breathing fire and with reduced motion (then it only comes closer).
import { clamp, damp } from './util.js';
import { cellAt, armFree, ARM } from './camarm.js';
import { HOLD } from './melee.js';
import { hides } from './contact.js';
import { pvpOpen } from './monster.js';
const wrap = (a) => a - Math.PI * 2 * Math.round(a / (Math.PI * 2));
//            swing: angle off the line of attack; max: the most it turns; near: arm length; pitch: the highest look; hold: s it stays after the end
const SHOT = { eat: { swing: 1.4, max: 1.6, near: 0.62, pitch: 0.24, hold: 0.25 }, held: { swing: 1.35, max: 1.6, near: 1, pitch: 0.24, hold: 0.2 }, bite: { swing: 1.25, max: 1.2, near: 0.66, pitch: 0.2, hold: 1.1 } };
const S = { k: 0, off: 0, want: 0, near: 1, nearW: 1, pitch: 1, s: null, key: null, hold: 0, by: null, bx: 0, by0: 0, bz: 0, foe: 0, tot: 0, up: 0, upW: 0, chk: 0, raw: 0 };
/* the duel view: fo swing now, fs side, fk weight, foe, held: s it stays after the fight has moved on */
const D = { fo: 0, fs: 1, fk: 0, o: null, held: 0, w: 0, open: 1, up: 0, upW: 0, chk: 0, mx: 0, mz: 0, far: 1 }; export const duelShot = D;
/** the rival that is being fought: near, in front of the lens, and one of the two has done something about it lately */
function foeOf(G, P) {
  if (!P.alive || P.intro > 0 || !pvpOpen(G) || P.dead) return null; let b = null, bd = 1e9; for (const o of G.monsters) { if (o === P || !o.alive || o.intro > 0 || o.human || o.swallowed || o.leftBehind || (o.subm !== P.subm && Math.abs(o.y - P.y) > 3 * P.R)) continue; const d = Math.hypot(o.x - P.x, o.z - P.z), m = Math.max(P.R, o.R); if (d > 7 * m || o.R < 0.3 * P.R || o.R > 3 * P.R) continue; const hot = o.hurtBy === P && G.t - o.lastHurt < 6 || P.hurtBy === o && G.t - P.lastHurt < 6 || o.downed > 0 || (o.brain && o.brain.rival === P && (o.brain.mode === 'fight' || o.brain.mode === 'hunt')) || d < 3.2 * m; if (!hot) continue; const a = Math.abs(wrap(Math.atan2(o.x - P.x, o.z - P.z) - G.camYaw)), s = d / m + 1.5 * a - (o === D.o ? 1 : 0); if (a < 1.25 && s < bd) { bd = s; b = o; } } return b;
}
/** the arm's root moves towards the rival only as far as the street is open */
function blockd(G, t, x, z, mv) { const C = G.city; if (!C || !C.bgrid || G.tier > 0) return mv; for (let i = 1; i <= 3; i++) if (cellAt(C, t.x + x * mv * i / 3, t.y, t.z + z * mv * i / 3)) return mv * (i - 1) / 3; return mv; }
function duelView(G, P, t, d, pe, dt, still) {
  const o = P.human || P.breathOn || G.cfg && G.cfg.mode === 'survival' ? null : foeOf(G, P); if (o) { if (D.o !== o && D.fk < 0.2) D.chk = 0; D.o = o; D.held = 0.8; } else if ((D.held -= dt) <= 0 || P.breathOn) D.held = 0; const on = D.held > 0 && D.o && D.o.alive && !still; D.fk = damp(D.fk, on ? 1 : 0, on ? 3 : 1.8, dt); if (!on && D.fk < 0.004) { D.fk = D.fo = D.up = 0; D.o = null; return; }
  const q = D.o; if (!q) return; const dx = q.x - P.x, dz = q.z - P.z, l = Math.hypot(dx, dz) || 1, ln = Math.atan2(dx, dz), dl = wrap(ln - G.camYaw), R = P.R; if (on) {
    /* how far round: enough for the rival to stand clear of the hero's shoulders; nothing when the player looks elsewhere */
    const th = Math.min(1.02, Math.asin(clamp((0.21 * (5.5 * R + l) + 0.75 * q.R + (P.palKey === 'deepmaw' ? 0.4 : P.palKey === 'skritch' ? 0.8 : 0) * R) / Math.max(l, 1.2 * R), 0, 0.97))); if ((D.chk -= dt) <= 0) { D.chk = 0.5; const sc = (s) => room(G, t, ln + s * th, d, pe, R) + (s === D.fs ? 0.8 : 0) + (D.fk < 0.15 ? 0.6 * Math.sign(-dl) * s * Math.min(1, 3 * Math.abs(dl)) : 0); if (sc(-D.fs) > sc(D.fs)) D.fs = -D.fs; const here = room(G, t, ln + D.fs * th, d, pe, R); D.upW = RM.up; /* houses on both sides: half as far round, or not at all, if it is open there */ D.open = 1; if (here < 2.6) { let b = here + 0.7; for (const k of [0.5, 0]) { const r = room(G, t, ln + D.fs * th * k, d, pe, R); if (r > b) { b = r; D.open = k; D.upW = RM.up; } } } } D.up = damp(D.up, D.upW, 3, dt);
    D.w = damp(D.w, clamp((1.25 - Math.abs(dl)) / 0.55, 0, 1), 4, dt); const want = (D.fs * th * D.open + 0.35 * dl) * D.w; D.fo = damp(D.fo, want, 2.6, dt); const mv = blockd(G, t, dx / l, dz / l, Math.min(0.3 * l, 1.3 * R)); D.mx = damp(D.mx, dx / l * mv, 4, dt); D.mz = damp(D.mz, dz / l * mv, 4, dt); D.far = damp(D.far, clamp((0.5 * l + 3.9 * Math.max(R, 0.8 * q.R)) / Math.max(1e-6, d), 0.9, 1.35), 2, dt); }
}
const V = { t: 0, w: 0, up: 0 };   /* hidden: how much higher the camera looks */
export const meleeShot = S;
export function meleeCamReset() { D.fo = D.fk = D.held = D.mx = D.mz = D.up = D.upW = V.w = V.up = 0; D.open = 1; D.far = 1; D.o = null; shotReset(); }
function shotReset() { S.k = S.off = S.want = S.hold = S.foe = S.raw = S.tot = S.up = S.upW = S.chk = 0; S.near = S.nearW = 1; S.s = S.key = S.by = null; }
/** which shot the moment asks for */
function pick(G, P) {
  const c = P.caught; if (c) return [SHOT.held, c, c.a, P]; for (const s of G.swallowAnims) if (s.gl && !s.done) { if (s.by === P) return [SHOT.eat, s, P, s.m]; if (s.m === P) return [SHOT.held, s, s.by, P]; }
  if (P.clutch) return [SHOT.eat, P.clutch, P, P.clutch.o]; const e = P.mel; if (e && e.on && !e.quick && e.v && e.ph <= HOLD) return [SHOT.bite, e, P, e.v]; const b = P.melV; if (b && b.on && !b.quick && b.by) return [SHOT.bite, b, b.by, P]; return null;
}
/** a place for the camera at this angle: how free the arm is there, with the least rise that clears the roofs. Up to 3, a little less for every rise; RM.up: the rise */
const RM = { up: 0 }, UP = [0, 0.18, 0.36, 0.54, 0.7], LOWP = { x: 0, y: 0, z: 0 };   /* LOWP: its hips and legs should be seen over the roofs too, not only its shoulders */
function room(G, t, yaw, d, pe, R) { let b = -9; RM.up = 0; LOWP.x = t.x; LOWP.y = t.y - 0.8 * R; LOWP.z = t.z; for (const u of UP) { const p = Math.min(1.1, pe + u), s = 3 * armFree(G, t, yaw, p, d, R) + 1.3 * armFree(G, LOWP, yaw, p, d, R) - 1.1 * u; if (s > b + 0.05) { b = s; RM.up = u; } if (s > 4.2 - 1.1 * u) break; } return b; }
/** once a frame, before the arm. f: the followed monster, t: the arm's root, d: the arm, pe: the pitch. Returns S: off (rad to add to the view), d, pitch; t is moved towards a bigger foe */
export function meleeCam(G, P, f, t, d, pe, dt) {
  const p = P.human || G.uwCam && P.breathOn || P.breathOn || (P.intro > 0) ? null : pick(G, P), still = !!(G.hud && G.hud.feel && G.hud.feel.reduced);
  duelView(G, P, t, d, pe, dt, still); if (p) {
    const [sh, key, a, o] = p; const fresh = S.key !== key && !(S.key && S.s === sh && sh === SHOT.bite && S.hold > 0 && S.k > 0.3); if (fresh || ((S.chk -= dt) <= 0 && ARM.cut > 0.2)) {   /* a new moment: choose the side once, and again only if a house has got in the way. Bites in a row keep the side they have */ S.chk = 0.8;
      const ax = o === a ? a.yaw : Math.hypot(o.x - a.x, o.z - a.z) > 0.2 * a.R ? Math.atan2(o.x - a.x, o.z - a.z) : a.yaw, l = wrap(ax + sh.swing - G.camYaw), r = wrap(ax - sh.swing - G.camYaw); const cl = clamp(l, -sh.max, sh.max), cr = clamp(r, -sh.max, sh.max);
      const pp = Math.min(pe, sh.pitch); let b = -9; for (const x of still ? [0] : [cl, cr, 0.55 * cl, 0.55 * cr, 0]) { const r = room(G, t, G.camYaw + x, Math.max(d * sh.near, a !== P ? 3 * a.R : 0), pp, P.R), v = r - 0.45 * Math.abs(x - S.tot) - (x === cl || x === cr ? 0 : x ? 1 : 2.1); if (v > b) { b = v; S.want = x; S.upW = RM.up; } }
    }
    S.key = key; S.s = sh; S.hold = sh.hold; S.nearW = sh.near; S.by = a !== P && a.R > P.R ? a : null;
  } else if ((S.hold -= dt) <= 0) { S.hold = 0; S.key = null; }
  /* the hero's own back is in front of the other one: look over it */ if ((V.t -= dt) <= 0) { V.t = 0.4; const o = p ? p[3] === P ? p[2] : p[3] : D.held > 0 ? D.o : null, h = o && o !== P && o.alive && !still && !P.subm ? hides(P, o, G.camera.position) : 0; V.w = h > 0.55 ? Math.min(0.55, V.w + 0.22) : h < 0.25 ? Math.max(0, V.w - 0.08) : V.w; } V.up = damp(V.up, V.w, 3, dt); pe += V.up * Math.max(D.fk, S.k);
  const on = S.hold > 0 && !P.breathOn; S.k = damp(S.k, on ? 1 : 0, on ? 5 : 2.4, dt); if (!on && S.k < 0.004) { shotReset(); S.d = d * (1 + (D.far - 1) * D.fk); S.pitch = pe + (D.up - 0.05) * D.fk; S.off = S.tot = D.fo * D.fk; t.mx = D.mx * D.fk; t.my = 0; t.mz = D.mz * D.fk; return S; }
  const f0 = D.fo * D.fk; if (on && S.k < 0.12) S.raw = f0; S.raw = on ? damp(S.raw || 0, S.want, 4.5, dt) : S.want * S.k; if (!on) S.want = S.k > 0.02 ? S.raw / S.k : 0; S.off = S.tot = S.raw * S.k + f0 * (1 - S.k); S.up = damp(S.up, on ? S.upW : 0, 4, dt); S.near = damp(S.near, on ? S.nearW : 1, on ? 4.5 : 2.4, dt); { const f = 1 + (D.far - 1) * D.fk; S.d = d * (f + (S.near - f) * S.k); } S.pitch = pe + (Math.min(pe, S.s ? S.s.pitch + V.up : pe) - pe) * S.k + S.up * S.k + (D.up - 0.05) * D.fk * (1 - S.k);
  /* held or bitten by something bigger: that one must be in the picture too */
  S.foe = damp(S.foe, on && S.by ? 1 : 0, on ? 4.5 : 2.4, dt); if (S.by) { S.bx = S.by.x; S.by0 = S.by.y + 1.1 * S.by.R; S.bz = S.by.z; const w = S.foe * (S.s === SHOT.held ? 0.55 : 0.4); t.mx = (S.bx - t.x) * w; t.my = (S.by0 - t.y) * w; t.mz = (S.bz - t.z) * w; S.d = S.d + (Math.max(S.d, (S.s === SHOT.held ? 3.4 : 2.9) * S.by.R) - S.d) * S.foe; } else { const u = D.fk * (1 - 0.6 * S.k); t.mx = D.mx * u; t.my = 0; t.mz = D.mz * u; }
  return S;
}
