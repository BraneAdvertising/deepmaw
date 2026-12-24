// ALIVE (owner: the alive lane): what makes the GLB monsters look like living creatures (FERROX: a running machine) when nothing happens. Pure pose work on the bones and morphs the
// four species really have (all have eye_L / eye_R bones and blink, brow and squint morphs; DEEPMAW gill fans and a lure of three bones, SKRITCH ears and quills, GORMAUL back vents, FERROX cowls,
// stacks, shutters and baffles, and one visor instead of eyelids). Order of a frame: poseKaiju, alivePose, meleePose, weightPose, aliveMouth (Slot.tick, js/kaijuModel.js).
//   attention  one thing at a time holds the eye: a blast, a collapse or lightning, a rival, a helicopter, prey close ahead, or else a look around. The eyes jump there first, the head follows on a
//              slow spring and in steps (it rests between two looks, the eyes do the following), the chest gives a little. The yaw is about the upright of the body whatever the neck's pitch, inside the
//              limits of SP. It fades out at once while the monster bites, eats, fires, roars, is held or lies on the ground.
//   mouth      M.mouth (where the game eats and fires from) is reported as if the head looked straight ahead: the look never moves the bite (aliveMouth); nor does an act.
//   breath     one breath phase per monster (al.br), quicker and deeper after effort (al.eff: running, fighting, damage; it calms down in half a minute), slower the bigger the body. weight.js moves the
//              flesh and the chest with it, this file the shoulders, gills, nostrils, vents. Vapour from the mouth by night and in rain (FERROX: haze from its stacks).
//   condition  al.hu 0..1 follows the missing health: the head sinks, the bad side (left) takes the weight badly at the SAME tempo, one fore limb is spared, shudders, a dragging tail. FERROX: joints that
//              stick and jump, sparks, a lamp that dies.
//   acts       after some seconds of standing still a long, rare action of the species (ACTS). Any input ends it within a few frames.
// Units: radii of the monster and seconds. No allocation per frame (an act, which is rare, makes a few short lists). Low quality and phones: attention and condition only.
import * as THREE from 'three';
import { UNIT } from './util.js';
import { SEA } from './world.js';
import { LO } from './model_fx.js';
import { WX } from './wx.js';
import { aimHand, handPt } from './melee_rig.js';   /* a hand brought exactly onto a point */

export const AL = { on: true, idle: true, vapour: true, first: 6, ms: 0, n: 0 };   /* on: false = the pose stays untouched (pictures: before); idle: the acts; first: seconds of standing still before the first act; ms / n: time spent here (tests) */
const TAU = Math.PI * 2, D = Math.PI / 180, clamp = (v, a, b) => (v < a ? a : v > b ? b : v), sm = (a, b, x) => { const u = clamp((x - a) / (b - a), 0, 1); return u * u * (3 - 2 * u); }, ease = (k, dt) => 1 - Math.exp(-k * dt), wrap = (a) => a - Math.round(a / TAU) * TAU, rnd = (a, b) => a + (b - a) * Math.random(), bump = (u, a, b) => (u <= a || u >= b ? 0 : Math.sin(Math.PI * (u - a) / (b - a)));
/** how far each species looks (degrees: yaw, up, down) by neck and chest, how the turn is shared out (chest, neck_1, neck_2, head), how far the eyes turn in their sockets, how quick the neck is (rad/s at 1.4 m) */
const SP = {
  deepmaw: { y: 50, up: 26, dn: 20, sh: [0.1, 0.27, 0.3, 0.33], ps: [0.1, 0.2, 0.3, 0.4], ey: 20, ep: 12, om: 7.5 },
  ferrox: { y: 58, up: 22, dn: 18, sh: [0.12, 0.28, 0.28, 0.32], ps: [0.05, 0.15, 0.3, 0.5], ey: 6, ep: 4, om: 0 },   /* a turret: it turns at an even speed and stops dead */
  gormaul: { y: 52, up: 24, dn: 24, sh: [0.12, 0.24, 0.3, 0.34], ps: [0.06, 0.2, 0.32, 0.42], ey: 20, ep: 12, om: 7 },
  skritch: { y: 56, up: 34, dn: 22, sh: [0.12, 0.26, 0.3, 0.32], ps: [0.08, 0.26, 0.3, 0.36], ey: 20, ep: 14, om: 11 },
};
const EYE = ['eye_L', 'eye_R'], COWL = ['x_chg_cowl_L', 'x_chg_cowl_R'], STACK = ['x_chg_stack_L', 'x_chg_stack_R'], SHUT = ['x_chg_shutter_L', 'x_chg_shutter_R'], QL = [0, 1, 2, 3, 4, 5].map((i) => 'x_chg_quill_' + i + '_L'), QR = QL.map((n) => n.slice(0, -1) + 'R'), CH = ['hips', 'spine_1', 'spine_2', 'chest', 'neck_1', 'neck_2', 'head'], V = () => new THREE.Vector3(), Q = () => new THREE.Quaternion();
const _p = V(), _v = V(), _x = V(), _q = Q(), _q1 = Q(), _a = Q(), _i = Q(), _m = new THREE.Matrix4();

function make(S) {
  return { t: 0, w: 0, gy: 0, gp: 0, hy: 0, hp: 0, vy: 0, vp: 0, ey: 0, ep: 0, ro: 0, roT: 0, fix: 0, tT: 0, wT: 0, wy: 0, wp: 0, k: '', src: null, ix: 0, iy: 0, iz: 0, sc: 0, on: 0, bored: 0, evT: 9, evW: 0, ex: 0, eyy: 0, ez: 0, evN: 0, fl: 0, plume: 9, start: 0, prey: null, prT: 0,
    eff: 0, br: Math.random() * TAU, bv: 0, ba: 0, vap: 0, hu: 0, shT: rnd(3, 7), sh: 0, sx: 0, sxT: 0, sxG: 0, jT: rnd(2, 5), jy: 0, jp: 0, jr: 0, jt: 0, lamp: 0, still: 0, act: null, u: 0, aw: 0, next: AL.first, nAct: 0, last: -1, hand: 0, stand: 0, gz: 0, b: [0, 0, 0, 0], G: [Q(), Q(), Q(), Q()], g: false, tw: rnd(4, 9), sp0: 0, da: 0, dv: 0, mt: 0, me: 0, m0x: 0, m0y: 0, m0z: 0 };
}

// ------------------------------------------------------------------------------------------------ what holds the eye
/** the direction to a world point in the body's frame: _p.x yaw, _p.y pitch (down +), _p.z distance */
function dir(c, yaw, x, y, z) { const e = c.bones.head.matrixWorld.elements, dx = x - e[12], dy = y - e[13], dz = z - e[14], h = Math.hypot(dx, dz); _p.set(wrap(Math.atan2(dx, dz) - yaw) / D, -Math.atan2(dy, Math.max(1e-6, h)) / D, Math.hypot(h, dy)); return _p; }
function events(al, G, m, R, dt) {
  al.evT += dt; al.start = Math.max(0, al.start - dt * 0.7);
  if (al.evT > 0.35) { const F = G.fx; let b = 0;   /* the blasts and collapses the effects of this frame know about */
    if (F && F.plumes) for (const p of F.plumes) if (p.t >= 0 && p.t < 0.12) { const d = Math.hypot(p.x - m.x, p.z - m.z), w = 1.6 / (1 + d / (22 * p.R + 14 * R)); if (d > 0.5 * R && w > b && w > 0.25) { b = w; al.ex = p.x; al.eyy = p.y + p.R; al.ez = p.z; } }
    if (F && F.fronts) for (const p of F.fronts) if (p.t < 0.12) { const d = Math.hypot(p.x - m.x, p.z - m.z), w = 1.1 / (1 + d / (5 * p.R + 12 * R)); if (d > 1.5 * R && w > b && w > 0.25) { b = w; al.ex = p.x; al.eyy = p.y + 0.3 * p.R; al.ez = p.z; } }
    if (WX.flash > 0.25 && al.fl < 0.1) { b = 0.9; const d = 60 * R; al.ex = m.x + WX.flashDir.x * d; al.eyy = m.y + WX.flashDir.y * d * 0.7; al.ez = m.z + WX.flashDir.z * d; }
    if (b > 0) aliveNoise(al, b); }
  al.fl = WX.flash;
}
function aliveNoise(al, w) { al.evT = 0; al.evW = w; al.evN++; al.start = Math.max(al.start, Math.min(1, w)); al.tT = 0; al.fix = 0; }
/** something loud at a world point (any system may call it): the monsters near it turn to look. w about 1 = loud */
export function noise(G, x, y, z, w = 1) { for (const m of (G && G.monsters) || []) { const al = m.model && m.model.kz && m.model.kz.al; if (!al) continue; const k = w / (1 + Math.hypot(x - m.x, z - m.z) / (30 * m.R)); if (k < 0.2) continue; al.ex = x; al.eyy = y; al.ez = z; aliveNoise(al, k); } }
const _pf = { m: null, R: 1, yaw: 0, best: null, s: 0, near: 0 }, preyCb = (e) => { const o = _pf; if (!e.alive || e.abs || !(e.size < 1.4 * o.R)) return; const dx = e.x - o.m.x, dz = e.z - o.m.z, d = Math.hypot(dx, dz) / o.R; if (d < 1.1 || d > 6) return; const c = e.cat, live = c === 'life' || c === 'vehicle' || c === 'military'; const a = Math.abs(wrap(Math.atan2(dx, dz) - o.yaw)); if (a > 1.25) return; const s = (live ? 1 : 0.35) * (1 - 0.13 * d) * (1 - 0.4 * a); if (s > o.s) { o.s = s; o.best = e; } };
function choose(al, S, c, m, G, R, yaw, dead) {
  let bs = 0.2, k = '', src = null; const try1 = (s, kk, o) => { if (al.k === kk && al.src === o) s *= al.bored > 0 ? 0.3 : 1.35; if (s > bs) { bs = s; k = kk; src = o; } };
  if (al.evT < 2.6) try1(2.2 * al.evW * (1 - al.evT / 2.6), 'loud', al);
  for (const o of G.monsters) { if (o === m || !o.alive || o.leftBehind || o.intro > 0 && o.y < SEA - 1.5 * o.R || o.swallowed) continue; const q = Math.max(R, o.R), d = Math.hypot(o.x - m.x, o.z - m.z) / q, fight = (o.mel && o.mel.on) || o.breathOn || o.roarT > 0 || o.nukeT > 0 ? 0.7 : 0, r = d / (fight ? 26 : 16), a = Math.abs(wrap(Math.atan2(o.x - m.x, o.z - m.z) - yaw)); try1((1.2 + fight) / (1 + r * r) * (a > 2 ? 0.35 : 1), 'rival', o); }
  if (!dead) for (const e of G.milList) { if (!e.alive || e.abs || !e.k) continue; const n = e.k.ai, tk = e.k.name === 'Tank'; if (n !== 'heli' && n !== 'jet' && !tk) continue; const d = Math.hypot(e.x - m.x, e.z - m.z) / (14 * R + 45 * UNIT.u); try1((tk ? 0.5 : 0.95) / (1 + d * d), 'heli', e); }
  if (!dead && R / UNIT.u < 26 && G.ents && !m.subm && (al.prT -= 0.3) <= 0) { al.prT = 0.6; _pf.m = m; _pf.R = R; _pf.yaw = yaw; _pf.best = null; _pf.s = 0; G.ents.query(m.x, m.z, Math.min(6 * R, 60 * UNIT.u), preyCb); al.prey = _pf.best; al.preyS = _pf.s; }
  if (al.prey) { if (al.prey.alive && !al.prey.abs) try1(0.62 * al.preyS, 'prey', al.prey); else al.prey = null; }
  if (k !== al.k || src !== al.src) { al.k = k; al.src = src; al.on = 0; al.bored = 0; al.hold = rnd(3.5, 8); if (k) al.fix = Math.min(al.fix, 0.05); else al.wT = 0; }
}

// ------------------------------------------------------------------------------------------------ the acts of the species
/** a smooth curve through (t, v, t, v, ...) */
const kf = (t, a) => { const n = a.length; if (t <= a[0]) return a[1]; for (let i = 2; i < n; i += 2) if (t < a[i]) { const u = (t - a[i - 2]) / (a[i] - a[i - 2]); return a[i - 1] + (a[i + 1] - a[i - 1]) * u * u * (3 - 2 * u); } return a[n - 1]; };
/** the same for a machine: an even run, a small overshoot, a hard stop */
const sv = (t, a) => { const n = a.length; if (t <= a[0]) return a[1]; for (let i = 2; i < n; i += 2) if (t < a[i]) { const u = (t - a[i - 2]) / (a[i] - a[i - 2]), e = u < 0.7 ? u / 0.7 * 1.05 : 1 + 0.05 * Math.cos((u - 0.7) / 0.3 * Math.PI * 2.5) * (1 - (u - 0.7) / 0.3); return a[i - 1] + (a[i + 1] - a[i - 1]) * e; } return a[n - 1]; };
/* the working set of one act in one frame: written by the act's function, laid on the bones by apply() with the weight al.aw. Degrees; arms: [forward, raise, elbow] per side, null = as posed */
const P = { hipX: 0, hipY: 0, hipZ: 0, spX: 0, spY: 0, spZ: 0, nX: 0, hX: 0, hY: 0, hZ: 0, jaw: 0, shut: 0, tongue: 0, nose: 0, snarl: 0, aL: null, aR: null, eyeY: 0, eyeP: 0, gz: 1, lure: 0, lureZ: 0, ears: 0, tail: 0, vent: 0, blinkL: 0, blinkR: 0, cheek: 0, hipB: 0, hand: 0, handL: 0 }, TL = { b: '', x: 0, y: 0, z: 0, w: 0 }, TR = { b: '', x: 0, y: 0, z: 0, w: 0 }, AL_ = [0, 0, 0], AR_ = [0, 0, 0];
const clr = () => { for (const k in P) P[k] = 0; P.aL = P.aR = null; P.gz = 1; TL.w = TR.w = 0; }, to = (o, b, x, y, z, w) => { o.b = b; o.x = x; o.y = y; o.z = z; o.w = clamp(w, 0, 1); }, arm = (o, a, r, e) => { o[0] = a; o[1] = r; o[2] = e; return o; };
/* each act: T seconds (at 1.4 m; a giant takes longer), sea: also afloat, f(t, al, S): writes P; ev(t0, t1): sounds and puffs once, as the clock passes them */
const K = { yH: [0, 0, 1.1, -13, 2.6, -17, 3.1, 6, 3.9, 0], yN: [0, 0, 1.1, -10, 2.6, -13, 3.1, 4, 3.9, 0], yJ: [0, 0, 0.5, 6, 1.5, 58, 2.65, 64, 2.95, 0, 3.4, 0, 3.6, 9, 4, 0], yS: [0, 0, 0.8, 0.6, 1.2, 1, 2.7, 1, 3.3, 0], yA: [0, 0, 1.2, 1, 2.5, 1, 3.3, 0] };
const yawn = (t, quad) => { const o = kf(t, K.yJ), s = kf(t, K.yA), tr = o > 50 ? Math.sin(t * 31) * 0.6 : 0; P.jaw = o; P.nX = kf(t, K.yN); P.hX = kf(t, K.yH) + tr; P.hZ = 7 * s; P.shut = kf(t, K.yS); P.tongue = bump(t, 1.3, 2.7) * 0.5 + bump(t, 3.2, 4) * 0.8; P.nose = sm(0.3, 1.2, t) * (1 - sm(2.6, 3, t)); P.spX = -7 * s; P.gz = 0.15; P.snarl = 0.35 * s; if (!quad) { P.aL = arm(AL_, 8 - 34 * s, 8 + 40 * s, 18 - 8 * s); P.aR = arm(AR_, 8 - 34 * s, 8 + 34 * s, 18 - 8 * s); } P.tail = 5 * s; P.ears = -0.4 * s; };
const shake = (t) => { const k = kf(t, [0, 0, 0.35, 1, 1.5, 1, 2.1, 0]), q = t * TAU * 2.3; P.hZ = 17 * k * Math.sin(q); P.hY = 11 * k * Math.sin(q + 0.5); P.nX = 9 * k; P.spZ = 7 * k * Math.sin(q - 0.9); P.spY = 5 * k * Math.sin(q - 1.3); P.hipZ = 2.5 * k * Math.sin(q - 2); P.shut = k; P.ears = k * Math.sin(q); P.cheek = 0.5 * k * Math.abs(Math.sin(q)); P.gz = 0.2; P.lureZ = 16 * k * Math.sin(q - 0.7); P.tail = 3 * k; P.shk = k; };
/* a rat on its haunches */
const SIT = (k) => { P.hipX = -62 * k; P.hipY = -0.24 * k; P.hipB = -0.22 * k; P.spX = 34 * k; P.nX = 14 * k; P.tail = 60 * k; P.aL = arm(AL_, -22 * k, 0, 70 * k); P.aR = arm(AR_, -22 * k, 0, 70 * k); };
const ACTS = {
  deepmaw: [
    { id: 'yawn', T: 4.1, sea: true, f: (t) => yawn(t, false), ev: [1.1, 'sigh'] },
    /* the lure comes down before its own eyes and dances: they follow it, a lazy snap */
    { id: 'lure', T: 5.6, sea: true, f: (t) => { const k = kf(t, [0, 0, 1, 1, 4.1, 1, 4.6, 0.2, 5.6, 0]), d = Math.sin(t * 2.6), n = bump(t, 1.6, 2.0) + bump(t, 2.5, 2.9) + bump(t, 3.5, 3.9); P.lure = 38 * k + 16 * n; P.lureZ = 24 * k * d; P.eyeP = -9 * k; P.eyeY = 14 * k * d; P.hX = -7 * k + 3 * n; P.hY = 7 * k * Math.sin(t * 2.6 - 0.5); P.jaw = 34 * bump(t, 3.95, 4.45); P.gz = 0.15; P.nose = 0.4 * n; } },
    { id: 'shake', T: 2.2, sea: true, wet: true, f: shake, ev: [0.4, 'drops'] },
  ],
  gormaul: [
    /* up on its hind legs, the fists fall on the chest by turns, then down on the knuckles again */
    { id: 'beat', T: 5.2, f: (t) => { const k = kf(t, [0, 0, 1.1, 1, 3.9, 1, 4.9, 0]), b = k * sm(0.9, 1.2, t) * (1 - sm(3.6, 3.9, t)), q = (t - 1.1) * TAU * 1.55, l = Math.pow(0.5 + 0.5 * Math.sin(q), 1.6), r = Math.pow(0.5 - 0.5 * Math.sin(q), 1.6); P.hipX = -36 * k; P.hipZ = 3 * b * Math.sin(q); P.hipY = 0.05 * k; P.hipB = -0.12 * k; P.spX = -5 * k; P.spY = 8 * b * Math.sin(q); P.nX = 14 * k; P.hX = 7 * k - 9 * bump(t, 1.2, 3.9); P.jaw = 26 * sm(1.2, 1.9, t) * (1 - sm(3.2, 3.9, t)); P.snarl = 0.7 * k;
      P.aL = arm(AL_, -36 * k, 40 * k, 92 * k); P.aR = arm(AR_, -36 * k, 40 * k, 92 * k); to(TL, 'chest', 0.2 + 0.4 * (1 - l), -0.4 - 0.42 * (1 - l), 0.12 + 0.1 * (1 - l), b); to(TR, 'chest', -0.2 - 0.4 * (1 - r), -0.4 - 0.42 * (1 - r), 0.12 + 0.1 * (1 - r), b); P.gz = 0.3; P.vent = b; P.hand = 1; }, beat: true },
    /* the left hand goes back to the ribs and scratches in bursts; the head leans to it, eyes half shut */
    { id: 'scratch', T: 6, f: (t) => { const k = kf(t, [0, 0, 1, 1, 4.9, 1, 5.9, 0]), b = bump(t, 1.1, 2.5) + bump(t, 2.9, 4.6), q = t * TAU * 3.1, s = Math.sin(q) * Math.min(1, 1.6 * b); P.aL = arm(AL_, -24 * k, 30 * k, 70 * k); to(TL, 'spine_2', 0.6 + 0.02 * s, 0.16 + 0.13 * s, 0.1 - 0.06 * s, k); P.hipX = -10 * k; P.hipZ = -5 * k; P.spZ = 9 * k; P.spY = 10 * k + 1.5 * s; P.nX = 6 * k; P.hY = 20 * k; P.hZ = 15 * k; P.hX = -4 * b; P.shut = 0.62 * Math.min(1, b); P.gz = 0.1; P.jaw = 5 * k + 5 * b; P.handL = 1; } },
    { id: 'yawn', T: 4.1, sea: true, f: (t) => yawn(t, true), ev: [1.1, 'sigh'] },
    { id: 'shake', T: 2.2, sea: true, wet: true, f: shake, ev: [0.4, 'drops'] },
  ],
  skritch: [
    /* up on its haunches, the paws before the chest, the nose works, a look to one side and the other */
    { id: 'sniff', T: 6.6, f: (t) => { const k = kf(t, [0, 0, 0.8, 1, 5.7, 1, 6.5, 0]), n = Math.max(0, Math.sin(t * 0.95)) * k, q = Math.sin(t * TAU * 3.6); SIT(k); P.hX = 4 * k - 16 * n + 1.8 * q * n; P.hY = kf(t, [0, 0, 1.5, 0, 1.9, 30, 3, 30, 3.4, -26, 4.6, -26, 5, 0]) * k; P.hZ = 5 * Math.sin(t * 1.7) * k; P.nose = k * (0.5 + 0.5 * q); P.cheek = 0.25 * k * (0.5 - 0.5 * q); to(TL, 'chest', 0.17, -0.3 + 0.012 * q * n, 0.5, k); to(TR, 'chest', -0.15, -0.34 - 0.012 * q * n, 0.47, k); P.ears = 0.5 * k * Math.sin(t * 5.2); P.gz = 0.2; P.hand = 1; } },
    /* it washes: both paws rub over the muzzle, the head pushes into them */
    { id: 'wash', T: 5.4, f: (t) => { const k = kf(t, [0, 0, 0.8, 1, 4.5, 1, 5.3, 0]), b = k * sm(0.7, 1.1, t) * (1 - sm(4.1, 4.5, t)), q = t * TAU * 1.9, s = Math.sin(q), s2 = Math.sin(q + 1.1); SIT(k); P.spX += 8 * k; P.nX += 44 * k; P.hX = 30 * k + 7 * b * s; P.hZ = 9 * b * Math.sin(q * 0.5); P.shut = 0.9 * b; to(TL, 'head', 0.16, -0.16 + 0.07 * s, 0.42 + 0.13 * s, k); to(TR, 'head', -0.16, -0.16 + 0.07 * s2, 0.42 + 0.13 * s2, k); P.ears = -0.7 * b * Math.max(0, s); P.gz = 0; P.cheek = 0.4 * b * Math.max(0, s2); P.hand = 1; } },
    { id: 'shake', T: 2.2, sea: true, wet: true, f: shake, ev: [0.4, 'drops'] },
    { id: 'yawn', T: 4.1, sea: true, f: (t) => yawn(t, true), ev: [1.1, 'squeak'] },
  ],
  ferrox: [
    /* self-check: the head to each stop, each arm run out and folded, the cowls and shutters cycled, the lamp dark for a moment */
    { id: 'check', T: 8.6, sea: false, f: (t) => { const a = sv(t, [2.6, 0, 3.1, 1, 3.9, 1, 4.4, 0]), b = sv(t, [4.2, 0, 4.7, 1, 5.5, 1, 6, 0]); P.hY = sv(t, [0.2, 0, 0.8, 46, 1.2, 46, 2.1, -46, 2.5, -46, 3, 0]); P.hX = sv(t, [6, 0, 6.3, -13, 6.8, -13, 7.1, 9, 7.5, 9, 7.8, 0]); P.aL = arm(AL_, 20 * a, 8, 18 - 50 * a + 74 * sv(t, [3.3, 0, 3.5, 1, 3.7, 1, 3.9, 0])); P.aR = arm(AR_, 20 * b, 8, 18 - 50 * b + 74 * sv(t, [4.9, 0, 5.1, 1, 5.3, 1, 5.5, 0])); P.spY = 9 * (b - a); P.vent = sv(t, [6.1, 0, 6.5, 1, 7.4, 1, 7.9, 0]); P.hipY = -0.045 * sv(t, [6.9, 0, 7.2, 1, 7.6, 1, 8.1, 0]); P.blinkL = P.blinkR = t > 6.05 && t < 6.2 || t > 7.95 && t < 8.05 || t > 8.15 && t < 8.25 ? 1 : 0; P.gz = 0; P.jaw = 16 * sv(t, [6.6, 0, 6.8, 1, 7.2, 1, 7.4, 0]); }, servo: [0.2, 1.2, 2.6, 3.3, 4.2, 4.9, 6.1, 7.4] },
    /* it clears its stacks: a settle, the cowls up, a blow of steam */
    { id: 'purge', T: 4, sea: true, f: (t) => { const k = sv(t, [0.2, 0, 0.6, 1, 2.8, 1, 3.4, 0]); P.vent = k; P.hipY = -0.05 * k; P.spX = 7 * k; P.nX = 5 * k; P.hX = -4 * k + (t > 0.9 && t < 2.6 ? 0.5 * Math.sin(t * 90) : 0); P.gz = 0.3; }, ev: [0.9, 'steam'], servo: [0.2, 2.8] },
  ],
};
/** tests and pictures: start an act now by name; false when the species has none of that name */
export function playAct(m, id) { const S = m && m.model && m.model.kz, c = S && S.cur, a = c && ACTS[c.sp].find((x) => x.id === id); if (!a || !S.al) return false; S.al.act = a; S.al.u = 0; S.al.nAct++; return true; }
export const actsOf = (sp) => ACTS[sp].map((a) => a.id);

/** nothing pressed, nothing going on: the monster may do something of its own */
function calm(al, S, c, m, G, st, R, busy) {
  if (al.start > 0.3 || busy > 0.02 || !m.alive || m.air || m.downed > 0 || m.stun > 0 || m.intro > 0 || (st.hit || 0) > 0.05 || (st.speedN || 0) > 0.06 || (m.wading || 0) > 0.5 && !S.sw || G.state !== 'play' || G.paused || (G.cine && G.cine.active) || (G.scale && G.scale.cin)) return false;
  const I = m.in; if (I.x || I.z || I.breath || I.bite || m.dashT > 0 || m.whirlT > 0 || m.nukeT > 0 || m.wind || m.stompState || m.subm) return false;
  if (m.isPlayer) { const k = G.keys; for (const n in k) if (k[n] && n.slice(0, 5) !== 'Arrow') return false; if (G.mouse && G.mouse.down) return false; }
  for (const o of G.monsters) if (o !== m && o.alive && !o.leftBehind && Math.hypot(o.x - m.x, o.z - m.z) < 5 * R + 7 * o.R) return false;   /* with a rival at hand it stays on its guard */
  return true;
}

// ------------------------------------------------------------------------------------------------ the frame
/** Slot.tick, after poseKaiju and before meleePose. Same arguments as those */
export function alivePose(S, c, M, st, dt) {
  const al = S.al || (S.al = make(S)); al.g = false; if (!AL.on || !c.ri) { al.hz = al.stand = al.hand = al.wL = al.wR = al.aw = 0; al.act = null; return; } const t0 = performance.now();
  try { step(al, S, c, M, st, Math.max(dt || 0, 1e-4)); } catch (e) { if (!al.err) { al.err = String(e && e.stack || e); console.warn('alive', al.err); } } AL.ms += performance.now() - t0; AL.n++;
}
function step(al, S, c, M, st, dt) {
  const B = c.bones, m = S.mon, G = m && !m.stub && m.game || null, real = !!(G && m.x !== undefined && m.alive && !m.swallowed && G.monsters), g = M.group, R = Math.max(1e-6, g.scale.x), yaw = g.rotation.y, sp = c.sp, C = SP[sp], metal = sp === 'ferrox', quad = c.ri.quad, light = LO || !!(G && G.quality === 'low'), far = S.lod > 1;
  const met = clamp((real ? m.R : R) / UNIT.u, 0.7, 30), sf = Math.sqrt(1.4 / Math.max(1.4, met)), amp = clamp(st.speedN || 0, 0, 1.2), swim = S.sw || 0, down = st.down || 0, e = down * down * (3 - 2 * down), up = 1 - e, eg = st.eg, hit = clamp(st.hit || 0, 0, 1), roar = st.roar || 0;
  const mel = real && ((m.mel && m.mel.on) || (m.melV && m.melV.on)) ? 1 : 0, cine = !!(G && G.cine && G.cine.active), held = !real && !(m && m.stub);
  const busy = Math.max((st.eat || 0) > 0.03 ? 1 : 0, eg && (eg.n || eg.sw) ? 1 : 0, (st.breath || 0) > 0.03 ? 1 : 0, S.nk > 0.02 || S.fire > 0.02 || S.sky > 0.01 ? 1 : 0, mel, roar > 0.1 ? 1 : 0, (st.wind || 0) > 0.05 ? 1 : 0, (st.swipe || 0) > 0.05 ? 1 : 0, down > 0.02 ? 1 : 0, (st.air || 0) > 0.5 ? 1 : 0, S.lg > 0.05 ? 1 : 0, held ? 1 : 0);
  al.t += dt; al.hu += (clamp(((st.hurt || 0) - 0.12) / 0.76, 0, 1) - al.hu) * ease(2.5, dt); const hu = al.hu * up;

  // ---- effort and breath
  { const run = amp > 0.55 ? 0.35 + 0.4 * (st.charge > 0.3 ? 1 : 0) : 0, want = Math.max(run, 0.9 * mel, 0.55 * roar, 0.5 * (st.breath || 0), hit, (st.eat || 0) * 0.35, S.nk || 0, 0.75 * al.start); al.eff += (want - al.eff) * (want > al.eff ? ease(0.55 + 2.5 * Math.max(hit, mel), dt) : ease(0.11, dt));
    const q = Math.max(al.eff, 0.75 * al.hu), rate = (1.15 + 3.1 * q) * (0.42 + 0.58 * sf); al.br += rate * dt * (1 - 0.7 * (st.breath || 0)); if (al.br > TAU) { al.br -= TAU; al.nb = (al.nb | 0) + 1; }
    const u = al.br / TAU, inh = 0.4, x = u < inh ? sm(0, inh, u) : 1 - sm(inh, inh + 0.34 + 0.2 * q, u); al.bv = 2 * x - 1; al.ba = (metal ? 0 : 1) * (0.55 + 1.05 * q); }   /* in, out, a rest that shortens with effort. al.bv -1 empty .. 1 full */
  const bv = al.bv, ba = al.ba * up;

  // ---- attention
  const wAt = clamp((busy ? 0 : 1) * (1 - 0.35 * swim) * (cine ? 0.55 : 1), 0, 1); al.w += (wAt - al.w) * ease(wAt < al.w ? 20 : 3.5, dt); if (al.w < 1e-3) al.w = 0;
  const turn0 = clamp(M.parts.head.rotation.y * 63 * up, -60, 60), sw = m && m.swim, dived = real && m.subm ? 1 : 0;   /* the turn the pose already has (steering, the snap at a prey) */
  if (real) events(al, G, m, R, dt); al.on += dt; if (al.bored > 0) al.bored -= dt; else if (al.k && al.k !== 'loud' && al.on > al.hold) { al.bored = rnd(1.4, 3); al.on = 0; al.tT = 0; al.hold = rnd(3.5, 8); }
  if (real && al.w > 0 && (al.tT -= dt) <= 0) { al.tT = 0.3; choose(al, S, c, m, G, R, yaw, light && !m.isPlayer); }
  let ty = 0, tp = 0; { const s = al.src;
    if (al.k && s) { if (al.k === 'loud') dir(c, yaw, al.ex, al.eyy, al.ez); else if (al.k === 'rival') dir(c, yaw, s.x, s.y + 1.5 * s.R, s.z); else dir(c, yaw, s.x, s.y + 0.5 * (s.size || 0), s.z); ty = _p.x; tp = _p.y; if (Math.abs(ty) > 150) ty = Math.sign(al.hy || ty) * 150; }
    else { if ((al.wT -= dt) <= 0) { const move = amp > 0.2; al.wT = (move ? rnd(1.6, 4) : rnd(1.1, 4.4)) / Math.max(0.55, sf); const a = Math.random(); al.wy = a < 0.3 ? rnd(-6, 6) : (Math.random() < 0.5 ? -1 : 1) * rnd(12, 46) * (move ? 0.45 : 1); al.wp = rnd(-9, 7) + (a > 0.9 ? -12 : 0); al.fix = 0; } ty = al.wy; tp = al.wp; } }
  const dY = C.y * (1 - 0.3 * swim), des = clamp(ty, -dY, dY) - turn0, dep = clamp(tp, -C.up * (1 - 0.5 * swim), C.dn * (1 - 0.6 * swim)); al.fix -= dt;
  { const err = Math.hypot(des - al.gy, dep - al.gp); if (al.fix <= 0 && err > (al.k ? 6 : 3)) { if (err > 24 && !metal && Math.random() < 0.6 && !(M.blink > 0)) M.blink = 1; al.gy = clamp(des * (al.k ? 0.92 : 0.8), -dY - turn0, dY - turn0); al.gp = dep * 0.85; al.fix = rnd(0.35, 1.15) / Math.max(0.5, sf); if (Math.random() < 0.35) al.roT = metal ? 0 : rnd(-7, 7); } }   /* the head moves in looks, not like a radar; the eyes bridge the rest */
  al.gy = clamp(al.gy, -dY - turn0, dY - turn0);
  if (metal) { const v = 95 * Math.max(0.35, sf) * dt, a = al.gy - al.hy, b = al.gp - al.hp; al.vy = clamp(a, -v, v) / dt; al.hy += clamp(a, -v, v); al.hp += clamp(b, -0.6 * v, 0.6 * v); }
  else { const o = C.om * Math.max(0.32, sf) * (1 + 0.8 * al.start) * (1 - 0.35 * al.hu), k = 1 / (1 + 2 * o * dt + o * o * dt * dt); al.vy = (al.vy + dt * o * o * (al.gy - al.hy)) * k; al.vp = (al.vp + dt * o * o * (al.gp - al.hp)) * k; al.hy += dt * al.vy; al.hp += dt * al.vp; al.ro += (al.roT - al.ro) * ease(1.6 * Math.max(0.4, sf), dt); }
  let gy = al.hy * al.w, gp = al.hp * al.w; { if ((al.mt -= dt) <= 0) { al.mt = rnd(0.3, 1.5); al.me = rnd(-3.5, 3.5); } const k = ease(38, dt), a = C.ey, b = C.ep, open = busy ? 0.5 : 1; al.ey += (clamp(ty - turn0 - gy + al.me, -a, a) * open - al.ey) * k; al.ep += (clamp(tp - gp + 0.4 * al.me, -b, b) * open - al.ep) * k; }

  // ---- condition: how it carries itself
  const mv = Math.min(1, 1.6 * amp) * (1 - swim), land = up * (1 - swim), hips = B.hips; let nX = 0, hX = 0, hZ = 0, sX = 0, sZ = 0, hY = 0;
  if (hu > 0.003) {
    nX += hu * (metal ? 9 : sp === 'skritch' ? 7 - 6 * mv : quad ? 15 : 16) * (1 - 0.75 * swim); hX += hu * (metal ? 8 : 5) * (1 - swim); hZ += 7 * hu * land; sX += hu * (quad ? 2 : 7) * land; sZ += 3.5 * hu * land;   /* the head hangs, the back is round, it leans off the bad side */
    if (land > 0.01) { const u = ((S.ph / TAU) % 1 + 1) % 1, du = S.duty || 0.6 - 0.1 * (st.heavy || 0), bad = u < du ? Math.sin(Math.PI * u / du) : 0, good = u >= du ? Math.sin(Math.PI * (u - du) / (1 - du)) : 0, k = hu * land * mv;   /* the bad leg (left) stands from phase 0: the body drops over it and the head jerks up to take the weight off; the stride's clock is not touched */
      hips.position.y -= 0.075 * k * bad - 0.018 * k * good; hips.rotation.z += (0.12 * bad - 0.05 * good) * k; hips.position.x -= 0.07 * k * bad; nX -= 13 * k * bad; hX -= 4 * k * bad; sZ -= 6 * k * bad; sX += 4 * k * bad; const s = 1 - mv; hips.position.x -= 0.075 * hu * land * s; hips.rotation.z -= 0.035 * hu * land * s; }
    if ((al.shT -= dt * (0.4 + hu)) <= 0 && !busy) { al.shT = rnd(3.5, 8); al.sh = 1; const w = S.wt; if (w) { w.v[8] += 3 * hu * sf; w.v[9] += 7 * hu * sf; } }
    if (al.sh > 0) { al.sh = Math.max(0, al.sh - dt / (0.75 + 0.35 / Math.max(0.35, sf))); const k = bump(al.sh, 0, 1) * hu, q = al.t * TAU * (4 + 5 * sf); sZ += 2.6 * k * Math.sin(q); hZ += 4 * k * Math.sin(q + 1); nX += 2 * k * Math.sin(q * 0.5); if (B.chest) B.chest.rotation.y += 0.035 * k * Math.sin(q + 2); }   /* a shudder runs through it */
    { const T = c.tail; for (let i = 0; i < T.length && i < 6; i++) { T[i].rotation.x -= 0.075 * hu * land; } for (let i = 0; i < T.length; i++) T[i].rotation.y *= 1 - 0.55 * hu * land; }   /* the tail drags (weight.js keeps it on the ground) */
    if (!metal) { c.morph('brow_pain', hu); if (hu > 0.45) c.morph('blink_L', Math.max(0.55 * sm(0.45, 0.8, hu), M.blink > 0 ? 1 : 0)); }
  }
  if (metal) { al.jt -= dt; if (hu > 0.12 && !busy && (al.jT -= dt * (0.35 + 1.5 * hu)) <= 0) { al.jT = rnd(0.9, 3.4); al.jt = rnd(0.08, 0.28); al.jy = rnd(-9, 9) * hu; al.jp = rnd(-6, 8) * hu; al.jr = rnd(-7, 7) * hu; if (S.wt) S.wt.v[9] += 5 * hu * sf; if (real && !light && G.fx) spark(c, G, R, hu); }   /* a joint sticks, jumps, spits */
    if (al.jt > 0) { hY += al.jy; hX += al.jp; hZ += al.jr; sZ += 0.3 * al.jr; } else { al.jy *= Math.exp(-14 * dt); al.jr *= Math.exp(-14 * dt); }
    const s = Math.floor(al.t * 13), dead = hu > 0.62 && !(Math.sin(s * 12.99) * Math.sin(s * 4.1) > 0.5 + 0.9 * (0.9 - hu)); al.lamp = dead ? 1 : 0; if (al.lamp) { c.morph('blink_L', 1); c.morph('blink_R', 0.55); } }

  // ---- standing: the weight goes from one leg to the other
  if (!light && land > 0.02) { const s = (1 - mv) * land * (1 - al.aw) * (busy ? 0.3 : 1); if ((al.sxT -= dt) <= 0) { al.sxT = rnd(4, 9) / Math.max(0.5, sf); al.sxG = (al.sxG > 0 ? -1 : 1) * rnd(0.5, 1); } al.sx += (al.sxG - al.sx) * ease((metal ? 3 : 1.1) * Math.max(0.35, sf), dt); const k = al.sx * s * (metal ? 0.45 : 1) * (1 - 0.6 * hu); hips.position.x += 0.05 * k; hips.rotation.z += 0.028 * k; hips.rotation.y += 0.035 * k; sZ -= 2.6 * k; sX += 0; hY -= 1.5 * k;
    if (!metal && c.tail.length && S.wt && (al.tw -= dt) <= 0) { al.tw = rnd(5, 13); const n = c.tail.length, d = Math.random() < 0.5 ? -1 : 1; for (let i = 0; i < n; i++) S.wt.tyv[i] += d * 1.7 * ((i + 1) / n) * sf * s; } }   /* a flick of the tail */

  // ---- an act of its own
  if (!light && real) { const ok = AL.idle && calm(al, S, c, m, G, st, R, busy), forced = al.force; al.still = ok ? al.still + dt : 0; if (!ok && !al.stop) al.next = al.act ? AL.first + 3 : AL.first;
    if (ok && !al.act && al.still > al.next && al.hu < 0.55) { const L = ACTS[sp], sea = swim > 0.3, wet = S.wt && S.wt.wet > 0.45; let n = 0, pick = null; for (let i = 0; i < L.length; i++) { const a = L[i]; if (sea && !a.sea || a.wet && !wet || i === al.last && L.length > 2) continue; if (al.nAct === 0 && !a.wet && i === 0) { pick = a; break; } n += a.wet ? 3 : 1; if (Math.random() * n < (a.wet ? 3 : 1)) pick = a; } if (pick) { al.last = L.indexOf(pick); al.act = pick; al.u = 0; al.nAct++; } }
    if (al.act && !ok && !forced) al.stop = true; const a = al.act; if (a) { const u0 = al.u; al.u += dt * (0.6 + 0.4 * sf); const end = al.u >= a.T; al.aw += ((al.stop || end ? 0 : 1) - al.aw) * ease(al.stop ? 26 : 9, dt); if (end || al.stop && al.aw < 0.01) { al.act = null; al.stop = false; al.aw = 0; al.still = 0; al.next = rnd(9, 20); } else { if (!al.stop) cues(a, u0, al.u, S, c, m, G, R, al); clr(); a.f(al.u, al, S); } } }
  else if (al.act) { al.act = null; al.aw = 0; al.stop = false; }   /* quality went down, or the game took the body */
  const aw = al.aw; al.hz = 0; al.hand = 0; al.stand = 0; al.gz = 1; al.wL = al.wR = 0;
  if (al.act && aw > 0) { al.hand = P.hand || P.handL ? aw : 0; al.handL = !!P.handL; al.stand = aw; al.gz = 1 - aw * (1 - P.gz); nX += P.nX * aw; hX += P.hX * aw; hY += P.hY * aw; hZ += P.hZ * aw; sX += P.spX * aw; sZ += P.spZ * aw;
    const hx = P.hipX * D * aw * land; if (hx || P.hipY || P.hipZ) { hips.rotation.x += hx; hips.rotation.z += P.hipZ * D * aw; hips.position.y += P.hipY * aw * land; al.hz = P.hipB * aw * land; B.thigh_L.rotation.x -= hx; B.thigh_R.rotation.x -= hx; }
    if (B.spine_2) B.spine_2.rotation.y += 0.5 * P.spY * D * aw; if (B.chest) B.chest.rotation.y += 0.5 * P.spY * D * aw;
    if (P.aL) armTo(c, 'L', 1, P.aL, aw * (1 - (metal ? swim : 0)), quad); if (P.aR) armTo(c, 'R', -1, P.aR, aw * (1 - (metal ? swim : 0)), quad);
    if (P.tail && c.tail.length) c.tail[0].rotation.x += P.tail * D * aw * land; gy *= al.gz; gp *= al.gz; al.ey += (P.eyeY - al.ey) * aw * (P.eyeY || P.eyeP ? 1 : 0); al.ep += (P.eyeP - al.ep) * aw * (P.eyeY || P.eyeP ? 1 : 0); }

  // ---- the bad arm: DEEPMAW and GORMAUL hold their side (GORMAUL only while it stands), SKRITCH keeps the paw off the ground, FERROX's hangs dead and swings
  al.hurtL = false; al.sp0 += ((hu > 0.3 && land > 0.5 && !busy && !(al.act && aw > 0.05) ? sm(0.3, 0.65, hu) * (sp === 'gormaul' || sp === 'skritch' ? sm(0.35, 0, mv) : 1) : 0) - al.sp0) * ease(busy ? 14 : 3, dt); const a0 = al.sp0; if (a0 > 0.01) {
    if (metal) { al.dv += ((-0.55 * Math.sin(S.ph) * mv - 0.3 * al.sx * (1 - mv)) * 22 - al.da) * 9 * dt; al.dv *= Math.exp(-1.1 * dt); al.da += al.dv * dt * 3; armTo(c, 'L', 1, arm(AL_, -4 + al.da, 0, -46 + 0.4 * al.da), 0.85 * a0, false); sZ += 4 * a0; }
    else if (sp === 'skritch') { armTo(c, 'L', 1, arm(AL_, 24 + 3 * al.bv, 0, 62), a0, true); al.hand = Math.max(al.hand, a0); al.handL = true; al.stand = Math.max(al.stand, a0); }
    else { const dm = sp === 'deepmaw'; armTo(c, 'L', 1, dm ? arm(AL_, -30, 6, 60) : arm(AL_, -24, 30, 70), a0, quad); HL.b = 'spine_2'; if (dm) { HL.x = 0.42; HL.y = -0.22; HL.z = 0.32; } else { HL.x = 0.52; HL.y = -0.24; HL.z = 0.16; al.hand = Math.max(al.hand, a0); al.handL = true; al.stand = Math.max(al.stand, a0); } al.hurtL = true; al.wL = a0; } }

  // ---- breath on the bones: shoulders, gills, nostrils (chest and flesh: js/weight.js, with al.bv and al.ba)
  const lite = light || far; if (!lite && !metal && ba > 0) { const k = ba * (1 - 0.65 * swim) * D, q = Math.max(al.eff, 0.75 * al.hu);
    if (B.spine_2) B.spine_2.rotation.x -= 0.8 * k * bv; if (B.chest) B.chest.rotation.x -= 1.1 * k * bv; nX += 1.5 * ba * bv; hX += 0.4 * ba * bv; for (let s = 1; s > -2; s -= 2) { const a = B[s > 0 ? 'upperarm_L' : 'upperarm_R']; if (a && !quad) { a.rotation.z += s * 2.2 * k * bv; a.rotation.x += 1.6 * k * bv; } }
    c.morph('nostril_flare', Math.max(0.8 * Math.max(roar, st.breath || 0, S.nk || 0), clamp((0.2 + 0.6 * q) * (0.4 + 0.6 * bv), 0, 1), P.nose * aw)); }
  if (!lite) { const gl = B.x_chg_gill_L, gr = B.x_chg_gill_R; if (gl && gr) { const a = (5 + 9 * al.eff + 9 * swim + 8 * dived + 5 * al.hu) * D * (0.55 - 0.45 * bv) * up; gl.rotation.y -= a; gr.rotation.y += a; }
    if (metal) { const k = Math.max(P.vent * aw, 0.3 * al.eff + 0.12 * al.start) * up, s = 0.5 + 0.5 * Math.sin(al.t * 2.1); for (let i = 0; i < 2; i++) { const d = 1 - 2 * i, a = B[COWL[i]], b = B[STACK[i]], h = B[SHUT[i]]; if (a) a.rotation.x += 27 * D * k * (0.85 + 0.15 * s); if (b) b.position.y += 0.16 * k; if (h) h.position.x += d * 0.13 * k; } }
    else if (sp === 'gormaul') { const k = 0.06 * (0.25 * ba * (0.5 - 0.5 * bv) + P.vent * aw); if (B.x_chg_vent_L) B.x_chg_vent_L.position.y += k; if (B.x_chg_vent_R) B.x_chg_vent_R.position.y += k; }
    else if (sp === 'skritch' && al.start > 0.02) for (let i = 0; i < 6; i++) { const a = B[QL[i]], b = B[QR[i]]; if (a) a.rotation.x += 30 * D * al.start; if (b) b.rotation.x += 30 * D * al.start; } }   /* a fright raises the quills */
  { const L = c.ri.ears; if (L.length) { const lk = clamp((al.hy + al.ey) / 50, -1, 1) * al.w; for (let i = 0; i < L.length; i++) { const s = i ? -1 : 1; L[i].rotation.y += 0.3 * lk; L[i].rotation.x += 0.28 * al.start - 0.42 * hu + 0.4 * P.ears * aw; L[i].rotation.z -= s * (0.3 * hu); } } }   /* the ears go where it listens, up at a noise, down when it hurts */
  if (al.act && aw > 0 && !al.hurtL) { al.wL = TL.w * aw; al.wR = TR.w * aw; const L = c.ri.lure; if (L.length && (P.lure || P.lureZ)) { L[0].rotation.x += 0.5 * P.lure * D * aw; L[0].rotation.z += 0.4 * P.lureZ * D * aw; if (L[1]) L[1].rotation.x += 0.8 * P.lure * D * aw; if (L[2]) { L[2].rotation.x += 0.8 * P.lure * D * aw; L[2].rotation.z += 0.6 * P.lureZ * D * aw; } } }

  // ---- write: back, neck, head
  if (B.spine_1) { B.spine_1.rotation.x += 0.35 * sX * D; B.spine_1.rotation.z += 0.35 * sZ * D; } if (B.spine_2) { B.spine_2.rotation.x += 0.35 * sX * D; B.spine_2.rotation.z += 0.35 * sZ * D; } if (B.chest) { B.chest.rotation.x += 0.3 * sX * D; B.chest.rotation.z += 0.3 * sZ * D; }
  const n1 = B.neck_1, n2 = B.neck_2, hd = B.head; if (n1) { n1.rotateX(0.6 * nX * D); if (hY) n1.rotateY(0.3 * hY * D); } if (n2) { n2.rotateX(0.4 * nX * D); if (hY) n2.rotateY(0.33 * hY * D); } if (hd) { hd.rotateX((hX - 0.3 * nX * (al.act ? 0 : 1)) * D); if (hY) hd.rotateY(0.37 * hY * D); hd.rotateZ((hZ + al.ro * al.w * al.gz * (1 - 0.7 * swim)) * D); }
  look(al, c, gy, gp, C);
  // ---- write: eyes, lids, jaw
  if (!far) { const a = (al.ey) * D, b = al.ep * D, k = up; for (const n of EYE) if (B[n]) B[n].rotation.set(b * k, a * k, 0); }
  { let jaw = P.jaw * aw * (al.act ? 1 : 0) * (1 - (busy ? 1 : 0)); if (!lite && !metal && !busy) jaw += clamp(al.eff - 0.45, 0, 0.5) * (9 + 9 * -bv) + al.hu * (5 - 3 * bv); if (jaw > 0.2 || al.jw) { al.jw = jaw > 0.2; c.setJaw(clamp(M.parts.jaw.rotation.x * 65.9 + jaw, 0, 72)); }   /* panting, a hanging jaw */
    if (al.act && aw > 0) { if (P.shut) { const s = Math.max(P.shut * aw, M.blink > 0 ? Math.sin(Math.min(1, M.blink) * Math.PI) : 0); c.morph('blink_L', s); c.morph('blink_R', s); } if (P.blinkL) { c.morph('blink_L', P.blinkL); c.morph('blink_R', P.blinkR); } if (P.tongue) c.morph('tongue_out', P.tongue * aw); if (P.snarl) { c.morph('snarl_L', P.snarl * aw); c.morph('snarl_R', P.snarl * aw); } if (P.cheek) c.morph('cheek_puff', P.cheek * aw); } }
  if (!light && !far && real) vapour(al, S, c, m, G, R, sf, swim, dived, metal);
}
/** an arm (or fore leg) toward an absolute pose, by w: degrees forward, out, elbow; as js/kaijuAnim.js poses it */
function armTo(c, side, sg, a, w, quad) {
  const B = c.bones, ua = B['upperarm_' + side], fa = B['forearm_' + side], hd = B['hand_' + side], j = c.ri.elbow; if (!ua || w <= 0) return; const r = ua.rotation; r.x += (-a[0] * D - r.x) * w; r.y += -r.y * w; r.z += (sg * (4 + a[1]) * D - r.z) * w; if (fa) fa.rotation[j.ax] += (D * j.k * a[2] - fa.rotation[j.ax]) * w; if (hd && quad) hd.rotation.x += (0.25 - hd.rotation.x) * w;
}
/** the look: neck and head turned by (y, p) degrees about the body's own upright and side axis, whatever pitch the pose gave the neck; al.G keeps each joint's part for aliveMouth */
function look(al, c, y, p, C) {
  const B = c.bones; if (Math.abs(y) < 0.05 && Math.abs(p) < 0.05) return; al.g = true; _a.identity(); for (let i = 0; i < 3; i++) if (B[CH[i]]) _a.multiply(B[CH[i]].quaternion);
  let yy = 0; for (let i = 0; i < 4; i++) { const b = B[CH[i + 3]], g = al.G[i]; if (!b) { g.identity(); continue; } const dy = y * C.sh[i] * D, dp = p * C.ps[i] * D; _i.copy(_a).invert(); yy += dy; _v.set(0, 1, 0).applyQuaternion(_i); g.setFromAxisAngle(_v, dy); _x.set(Math.cos(yy), 0, -Math.sin(yy)).applyQuaternion(_i); g.premultiply(_q.setFromAxisAngle(_x, dp)); b.quaternion.premultiply(g); _a.multiply(b.quaternion); }
}
/** after the last pose, with the matrices up to date: the hands of an act (or of a hurt body) on their places */
export function aliveHands(S, c, R) { const al = S.al; if (!al || !AL.on) return; if (al.wL > 0.01) hand(c, 'L', al.hurtL ? HL : TL, al.wL, R); if (al.wR > 0.01) hand(c, 'R', TR, al.wR, R); }
const HL = { b: '', x: 0, y: 0, z: 0, w: 0 };
function hand(c, s, o, w, R) { const b = c.bones[o.b]; if (!b) return; _p.set(o.x, o.y, o.z).applyMatrix4(b.matrixWorld); aimHand(c, s, _p, w, 5); if (AL.dbg) AL.dbg(s, handPt(c, s, _v).distanceTo(_p) / R, c); }
/** after the last pose, with the matrices up to date: the mouth (group space, radii) as it would be without the look, so that eating and firing do not depend on where the eyes are. out: M.mouth */
export function aliveMouth(S, c, inv, ms, out) {
  const al = S.al, k = S.mvK || 0, M = S.M; if (k > 0) { const t = M.mouthT || (M.mouthT = { x: 0, y: 0, z: 0 }); t.x = out.x; t.y = out.y; t.z = out.z; } M.mvK = k;   /* MOVES: while it aims, Monster.updateMouth uses the mouth where it really is */
  if (!al || !AL.on) return; if (al.g) unlook(al, c, inv, ms, out);
  if (al.act && al.aw > 0) { out.x += (al.m0x - out.x) * al.aw; out.y += (al.m0y - out.y) * al.aw; out.z += (al.m0z - out.z) * al.aw; } else { al.m0x = out.x; al.m0y = out.y; al.m0z = out.z; }   /* during an act (sitting up, a yawn) the game keeps the mouth it had before: what walks up to a resting monster is still eaten */
}
function unlook(al, c, inv, ms, out) {
  const B = c.bones, h = B.head; if (!h || !B.chest) return;
  _v.setFromMatrixPosition(ms.matrixWorld); _p.copy(_v); h.worldToLocal(_v);
  for (let i = 3; i >= 0; i--) { const b = B[CH[i + 3]]; if (!b) continue; _q.copy(al.G[i]).invert().multiply(b.quaternion); _v.applyQuaternion(_q).add(b.position); }
  _v.applyMatrix4(B.chest.parent.matrixWorld).applyMatrix4(inv); al.mx = out.x - _v.x; al.my = out.y - _v.y; al.mz = out.z - _v.z; out.x = _v.x; out.y = _v.y; out.z = _v.z;
}

// ------------------------------------------------------------------------------------------------ puffs and sounds
const V0 = [0.86, 0.89, 0.93, 0.2], V1 = [0.86, 0.89, 0.93, 0], H0 = [0.3, 0.29, 0.28, 0.22], H1 = [0.3, 0.29, 0.28, 0];
const seen = (m, G, R) => { const c = G.camera.position; return Math.hypot(c.x - m.x, c.z - m.z) < 26 * R && m.model.group.visible; };
/** warm breath in cold or wet air, once per breath out */
function vapour(al, S, c, m, G, R, sf, swim, dived, metal) {
  const u = al.br / TAU, out = u > 0.42 && u < 0.72, F = G.fx; if (!out) { al.vap = 0; return; } if (!AL.vapour || !F || !F.norm || dived || F.lite || !(G.world && G.world.mode !== 'space')) return; const cold = G.world.moodKey === 'night' ? 1 : clamp(WX.rain * 1.4, 0, 1); if (cold < 0.15 || !seen(m, G, R)) return;
  const n = metal ? 3 : 5 + (al.eff > 0.4 ? 1 : 0), k = Math.floor((u - 0.42) / 0.3 * n); if (k < al.vap) return; al.vap = k + 1; const q = Math.max(al.eff, 0.7 * al.hu);
  const a = metal ? c.bones[STACK[al.nb & 1]] : c.side.anchor_mouth; if (!a) return;
  _v.setFromMatrixPosition(a.matrixWorld); const e = c.bones.head.matrixWorld.elements, L = 1 / Math.max(1e-9, Math.hypot(e[8], e[9], e[10])), sp = R * (0.55 + 0.9 * q) * (0.6 + 0.4 * sf), P2 = F.norm, life = (1.5 + 0.7 * Math.random()) / Math.max(0.5, sf); al.puffs = (al.puffs | 0) + 1;
  if (metal) { H0[3] = 0.2 * cold; P2.lit(P2.spawn(_v.x, _v.y, _v.z, 0, 0.8 * sp, 0, life * 1.3, 0.16 * R, 0.75 * R, H0, H1, -0.02 * R, 0.6)); return; }
  V0[3] = (0.24 + 0.16 * q) * cold; const x = e[8] * L, y = e[9] * L, z = e[10] * L; P2.lit(P2.spawn(_v.x + x * 0.05 * R, _v.y + 0.02 * R, _v.z + z * 0.05 * R, (x + rnd(-0.12, 0.12)) * sp, (y * 0.6 + rnd(0.05, 0.2)) * sp, (z + rnd(-0.12, 0.12)) * sp, life * 1.25, 0.16 * R, (0.62 + 0.35 * q) * R, V0, V1, -0.04 * R, 1.6));
}
const SPN = ['x_ram_upper_L', 'forearm_L', 'neck_1', 'x_feed_L', 'shin_L', 'x_chg_cowl_R'];
function spark(c, G, R, hu) { const b = c.bones[SPN[(Math.random() * SPN.length) | 0]] || c.bones.neck_1; if (!b) return; _v.setFromMatrixPosition(b.matrixWorld); G.fx.sparks(_v.x, _v.y, _v.z, Math.min(2.2, 0.2 * R), 2 + Math.round(5 * hu), 0xffb050); }
/** sounds and puffs of an act, once, as its clock passes them */
function cues(a, u0, u1, S, c, m, G, R, al) {
  const at = (t) => u0 < t && u1 >= t; if (a.servo) for (const t of a.servo) if (at(t)) G.sfx('servo', m.x, m.z, 0.22, R);
  if (a.beat && u1 > 1.2 && u1 < 3.75) { const k0 = Math.floor((u0 - 1.1) * 3.1), k1 = Math.floor((u1 - 1.1) * 3.1); if (k1 > k0) { G.sfx('thud', m.x, m.z, 0.4, R); const w = S.wt; if (w) for (const f of w.f) if (f.i === 0 || f.i === 1) f.v.z -= 1.1; } }
  if (a.ev && at(a.ev[0])) { const k = a.ev[1]; if (k === 'sigh') { if (R / UNIT.u > 1) G.sfx('hurt', m.x, m.z, 0.22, R * 1.3, m); } else if (k === 'steam') { G.sfx('steam', m.x, m.z, 0.35, R); for (const n of STACK) { const o = c.bones[n]; if (o && G.fx.steam && seen(m, G, R)) { _v.setFromMatrixPosition(o.matrixWorld); G.fx.steam(_v.x, _v.y, _v.z, 0.3 * R, 3); } } } else if (k === 'drops' && G.fx.spray && seen(m, G, R)) { G.fx.spray(m.x, m.y + 1.3 * R, m.z, 0.4 * R, 14, 0.6); if (S.wt) S.wt.wet *= 0.75; } }
}
