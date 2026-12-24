// WEIGHT (owner: the weight lane): what makes the GLB monsters feel like thousands of tonnes, on top of the finished pose of js/kaijuAnim.js (and the melee lane's js/melee_pose.js).
//   weightPose   once a frame, last of all poses (Slot.tick, js/kaijuModel.js). It reads the final bones and adds:
//     springs    the tail is a chain of critically slow followers in the WORLD's heading: each joint chases the one before it, so a turn drags the tail behind the body and the
//                stop sends a whip down to the tip; the torso, hips, neck and head ride on springs kicked by the change of the body's velocity (a footfall, a stop, a landing,
//                a knock), the lure, ears, quills, gill fans, cables and plates on lighter ones. Kicks are changes of velocity (not accelerations), and the springs run in steps
//                of at most 1/120 s: the motion is the same at 20 and at 144 frames a second.
//     size       a spring's frequency goes with 1 / sqrt(size in city metres), the rule of the walk: the giant is slow.
//     feet       a planted foot keeps its place and heading in the world and stands on the ground that is there (Monster.ground: slopes, kerbs, ledges), the ankle tilted to it;
//                two-bone IK on the legs, and on the fore limbs of the quadrupeds. The hips drop to the lower foot, a quadruped's body pitches along the slope. Nothing of this in
//                the water, in the air, knocked down or held (blended out).
//     flesh      soft places (belly, throat, flanks, thighs) are lagging masses; the vertex shader moves the skin there (uWtB places, uWtD offsets, uWtE the same a moment ago: the
//                wave runs outward). FERROX has none: its plates, stacks and rams rattle on their bones instead, and it settles with a creak of small slips.
//     wet        wetness 0..1 and the height of the waterline on the body (rest pose, radii): full in the water, sinking and drying in about half a minute, faster in its own fire.
//   weightPatch  the material side: flesh and wet skin. The source is the same for every species (three keeps one program per material name), everything else is uniforms.
// Units: radii of the monster (the model's own units) and seconds, so every tier's scale works. No allocation per frame.
import * as THREE from 'three';
import { UNIT } from './util.js';
import { SEA } from './world.js';
import { LO } from './model_fx.js'; import { wadeFloor } from './water_fx.js';
import { DECAL } from './envfx.js';
import { rainOn } from './weather.js'; import { WX } from './wx.js';
import { movePre, movePost, sweepFoot, sweepFall } from './moves.js';

const TAU = Math.PI * 2, clamp = (v, a, b) => (v < a ? a : v > b ? b : v), sm = (a, b, x) => { const u = clamp((x - a) / (b - a), 0, 1); return u * u * (3 - 2 * u); }, soft = (x, l) => l * Math.tanh(x / l), ease = (k, dt) => 1 - Math.exp(-k * dt), wrap = (a) => a - Math.round(a / TAU) * TAU, fr = (q) => (((q / TAU) % 1) + 1) % 1;
const NB = 6;   /* soft places per creature */
export const WT = { on: true, dry: 32, ms: 0, n: 0 };   /* dry: seconds from soaked to dry; ms / n: time spent here (tests); on: false = pose untouched (pictures: before) */
const V = () => new THREE.Vector3(), Q = () => new THREE.Quaternion();
const _a = V(), _b = V(), _n = V(), _t = V(), _u = V(), _w = V(), _q = Q(), _q2 = Q(), _qi = Q(), X = new THREE.Vector3(1, 0, 0), Y = new THREE.Vector3(0, 1, 0);

/* the springs of the body: position, speed, frequency (rad/s at 1.4 m), damping ratio, target */
const SQ = 0, PI = 1, RO = 2, NP = 3, NY = 4, NR = 5, LX = 6, LZ = 7, FA = 8, RT = 9, NS = 10;   /* squash of the hips, torso pitch and roll, neck pitch / yaw / roll, danglers (lure, ears) fore-aft and sideways, fans and quills, FERROX's plate rattle */
const OM = [13, 9, 9, 12, 10, 11, 8, 8, 26, 62], ZE = [0.42, 0.42, 0.5, 0.42, 0.5, 0.45, 0.16, 0.16, 0.2, 0.09];
const OMF = [21, 14, 14, 20, 16, 18, 8, 8, 26, 62], ZEF = [0.5, 0.5, 0.55, 0.55, 0.6, 0.5, 0.2, 0.2, 0.2, 0.09];   /* FERROX: stiff, short */

/** everything this module remembers about a creature (made once, when its form is mounted) */
function build(S, c) {
  uni(c); const B = c.bones, ri = c.ri, fb = c.form.bones, metal = c.sp === 'ferrox', quad = ri.quad;
  const w = { c, metal, quad, t: 0, sf: 1, x: new Float64Array(NS), v: new Float64Array(NS), tg: new Float64Array(NS), om: metal ? OMF : OM, ze: metal ? ZEF : ZE, k: 0, ev: 0, busy: 0, px: 0, py: 0, pz: 0, yaw: 0, R: 0, vx: 0, vy: 0, vz: 0, om0: 0, first: true, hipV: 0, hipY: 0, hz0: B.hips.position.z, hd: 0, rd: 0, pit: 0, lo: 0, fo: 0, br: 0, sl: 0, wet: 0, line: 0, drip: 0, pr: { hit: 0, air: 0, eat: 0, roar: 0, down: 0, thr: 0 }, run: 0, creak: 0, dt: 0 };
  // the chains the feet hang on, walked from the hips
  const N = w.N = [], add = (n, p) => { const b = B[n]; if (!b) return -1; N.push({ b, p, P: V(), Q: Q() }); return N.length - 1; };
  const h = add('hips', -1), s1 = add('spine_1', h), s2 = add('spine_2', s1), ch = add('chest', s2); w.iH = h; w.iC = ch; w.n1 = add('neck_1', ch); w.n2 = add('neck_2', w.n1); w.hd0 = add('head', w.n2);
  w.L = []; const limb = (side, up, lo, en, p, off, y0) => { const a = add(up + side, p), b = add(lo + side, a), e = add(en + side, b); if (e < 0) return; const P = fb[en + side].position; w.L.push({ a, b, e, fore: p === ch, off, y0, sg: side === '_L' ? 1 : -1, T: V(), F: Q(), W: V(), wy: 0, wyaw: 0, dx: 0, dz: 0, dyaw: 0, set: false, toe: B['toe' + side] && p !== ch ? B['toe' + side] : null, ft: 0, roll: 0, plant: 0, k: 0, nx: 0, nz: 0, tx: 0, tz: 0, lift: 0, z0: P[2], err: 0, slip: 0, u: 0, st: false, step: 0 }); };
  for (const [s, o] of [['_L', 0], ['_R', Math.PI]]) limb(s, 'thigh', 'shin', 'foot', h, o, ri.footY0);
  if (quad) for (const [s, o] of [['_L', Math.PI], ['_R', 0]]) limb(s, 'upperarm', 'forearm', 'hand', ch, o, ri.handY0);
  for (const l of w.L) if (l.toe) { const t = fb['toe' + (l.sg > 0 ? '_L' : '_R')].position, f = fb['foot' + (l.sg > 0 ? '_L' : '_R')].position; l.ft = clamp(t[2] - f[2], 0.05, 0.6); l.ty = clamp(t[1], 0, 0.3); }
  w.bP = V(); w.bQ = Q(); { const up = []; let o = B.hips.parent; while (o && o !== c.scene) { up.unshift(o); o = o.parent; } for (const p of up) { w.bP.add(_a.copy(p.position).applyQuaternion(w.bQ)); w.bQ.multiply(p.quaternion); } }
  w.span = quad ? Math.max(0.5, (fb.hand_L.position[2] + fb.hand_R.position[2] - fb.foot_L.position[2] - fb.foot_R.position[2]) / 2) : 1;
  // the tail
  const T = c.tail, n = T.length; w.tn = n; w.ty = new Float64Array(n); w.tyv = new Float64Array(n); w.tp = new Float64Array(n); w.tpv = new Float64Array(n); w.ry = new Float64Array(n); w.rp = new Float64Array(n); w.seg = new Float64Array(n); w.sdy = new Float64Array(n);
  for (let i = 0; i < n; i++) { const m = fb[T[i].name], q = i + 1 < n && fb[T[i + 1].name]; const dz = q ? q.position[2] - m.position[2] : i ? -w.seg[i - 1] : -0.25; w.seg[i] = -dz; w.sdy[i] = q ? q.position[1] - m.position[1] : 0; } w.tail0 = n ? fb[T[0].name].position : null;
  // extras: bones only the charge writes, and only on one axis: the others are ours to write
  const own = {}; for (const st of c.form.charge) for (const k in st.bones) own[k] = st.bones[k][0]; w.X = [];
  const ex = (re, kind, amp) => { for (const k in B) if (B[k] && re.test(k)) { const ax = own[k] === 'x' || own[k] === 'y' || own[k] === 'z' ? own[k] : ''; w.X.push({ b: B[k], kind, amp, ax, sg: /_L$|L$/.test(k) ? 1 : -1, ph: w.X.length * 1.7, p0: B[k].position.clone(), tp: own[k] && own[k][0] === 't' ? own[k][1] : '' }); } };
  if (metal) { ex(/^x_chg_(cowl|stack|baffle|shutter)_/, 'plate', 1); ex(/^x_ram_/, 'ram', 1); ex(/^x_feed_/, 'cable', 1); } else { ex(/^x_chg_quill/, 'quill', 1); ex(/^x_chg_gill/, 'fan', 1); }
  w.lure = ri.lure; w.ears = ri.ears;
  // soft places, in the rest pose: centre, 1 / half axes; their masses
  const P = (k) => fb[k].position, y0 = P('hips')[1], bl = w.B = c.wtB, D = w.D = c.wtD, E = w.E = c.wtE, I = c.wtI; w.f = []; const put = (i, x, y, z, rx, ry, rz, om, am, bre) => { if (bl) { bl[i].set(x, y, z); I[i].set(1 / rx, 1 / ry, 1 / rz); } w.f.push({ i, om, am, bre, x: V(), v: V(), l: V(), side: Math.sign(x) }); };
  if (!metal) { const s2p = P('spine_2'), chp = P('chest'), nk = P('neck_1'), sp1 = P('spine_1'), th = P('thigh_L'), sh = P('shin_L'), body = clamp(y0, 0.6, 1.2);
    put(0, 0, sp1[1] - 0.3 * body, sp1[2] + 0.02, 0.62, 0.46 * body, 0.62, 15, 1, 1);   /* belly */
    put(1, 0, 0.5 * (chp[1] + nk[1]) - 0.3, 0.45 * chp[2] + 0.55 * nk[2], 0.42, 0.42, 0.5, 18, 0.85, 0.7);   /* throat, dewlap */
    for (const s of [1, -1]) { put(s > 0 ? 2 : 3, s * (0.4 * th[0] + 0.6 * sh[0]), 0.55 * th[1] + 0.45 * sh[1], 0.6 * th[2] + 0.4 * sh[2], 0.36, 0.42, 0.42, 20, 0.8, 0); put(s > 0 ? 4 : 5, s * 0.38, 0.5 * (sp1[1] + s2p[1]) - 0.02, 0.5 * (sp1[2] + s2p[2]), 0.34, 0.42, 0.5, 19, 0.6, 0.8); }   /* thighs, flanks */
  }
  return w;
}

/** scene-space position and orientation of every joint of the chains, from the bones' local pose */
function fk(w, from = 0) { const N = w.N; for (let i = from; i < N.length; i++) { const n = N[i], p = n.p < 0 ? null : N[n.p], pq = p ? p.Q : w.bQ; n.P.copy(n.b.position).applyQuaternion(pq).add(p ? p.P : w.bP); n.Q.copy(pq).multiply(n.b.quaternion); } }
/** two-bone IK: joint e of limb l to T (scene space), oriented F; the bend keeps its own plane and side, a stretched limb runs softly against its full length */
function ik(w, l, T, F) {
  const N = w.N, A = N[l.a], B = N[l.b], C = N[l.e], pq = N[A.p].Q; _a.copy(B.P).sub(A.P); _b.copy(C.P).sub(B.P); const la = _a.length(), lb = _b.length(), L = la + lb; if (!(L > 1e-6)) return 0;
  _t.copy(T).sub(A.P); let d = _t.length(); const cur = _u.copy(C.P).sub(A.P).length(), max = 0.992 * L, s = Math.max(0.94 * L, Math.min(cur, max - 0.004 * L)); if (d < 1e-5) return 0; const want = d;
  if (d > s) d = s + (max - s) * (1 - Math.exp(-(d - s) / (max - s))); d = Math.max(d, Math.abs(la - lb) + 0.16 * L);
  const ang = (x) => Math.acos(clamp((la * la + lb * lb - x * x) / (2 * la * lb), -1, 1)), al = ang(cur) - ang(d);
  _n.crossVectors(_a, _b); if (_n.lengthSq() < 1e-8 * L * L) _n.copy(X).applyQuaternion(A.Q).multiplyScalar(l.fore ? -1 : 1); _n.normalize();
  _q.setFromAxisAngle(_n, al); B.Q.premultiply(_q); _b.applyQuaternion(_q); _u.copy(_a).add(_b).normalize(); _t.normalize(); _q2.setFromUnitVectors(_u, _t); A.Q.premultiply(_q2); B.Q.premultiply(_q2); _a.applyQuaternion(_q2); _b.applyQuaternion(_q2);
  B.P.copy(A.P).add(_a); C.P.copy(B.P).add(_b); C.Q.copy(F);
  A.b.quaternion.copy(_qi.copy(pq).invert()).multiply(A.Q); B.b.quaternion.copy(_qi.copy(A.Q).invert()).multiply(B.Q); C.b.quaternion.copy(_qi.copy(B.Q).invert()).multiply(C.Q); return Math.abs(want - d);
}

/** the ground under a world point, for this monster (Monster.ground: terrain, streets and kerbs, ledges it can step on) */
function gy(w, mon, x, z) { w.ng++; const g = mon.ground ? mon.ground(x, z, mon.y) : mon.game.ents.groundY(x, z); if (!mon.inWater) return g; const W = mon.game.world; return W && W.sea0 === undefined && !(W.wadeK > 0) ? wadeFloor(W, g, mon.R, x, z) : mon.y; }   /* MOVEMENT: in the water the feet go where the body stands (js/water_fx.js wadeFloor); in the sea worlds, whose rule looks at the whole footprint, on the level of the body */
/** MOVEMENT: how high a foot is carried over the ground in its swing (radii), how far the heel comes up before it leaves and the toes before it lands (radians) */
const STEP = { deepmaw: { h: 0.17, off: 0.6, toe: 0.24 }, ferrox: { h: 0.13, off: 0.16, toe: 0.06 }, gormaul: { h: 0.13, off: 0.5, toe: 0.2 }, skritch: { h: 0.12, off: 0.55, toe: 0.2 } };

/** once a frame, last of all poses: reads the final bones and adds springs. Same arguments as meleePose */
export function weightPose(S, c, M, st, dt) {
  if (!WT.on || !c.ri) return; const t0 = performance.now(); let w = S.wt; if (!w || w.c !== c) { const o = w; w = S.wt = build(S, c); if (o) { w.wet = o.wet; w.line = o.line; } }
  try { movePre(S, c, M, st, dt); step(w, S, c, M, st, Math.max(dt || 0, 1e-4)); movePost(S, c, M, st, dt); }   /* MOVES: stance and aim under the springs, the aim put right after them */ catch (e) { if (!w.err) { w.err = String(e && e.stack || e); console.warn('weight', w.err); } } WT.ms += performance.now() - t0; WT.n++;
}

const SWL = 0.68;   /* how far ahead of the body a foot lands in a sweep (rad) */
function step(w, S, c, M, st, dt) {
  const B = c.bones, mon = S.mon, real = !!(mon && !mon.stub && mon.game && mon.x !== undefined && mon.alive && !mon.swallowed), g = M.group, R = Math.max(1e-6, real ? mon.R : g.scale.x), SW = real && mon.sw && mon.sw.kind !== 'torso' ? mon.sw : null, gx = real ? mon.x + (SW ? mon.mox || 0 : 0) : g.position.x, gY = real ? mon.y : g.position.y, gz = real ? mon.z + (SW ? mon.moz || 0 : 0) : g.position.z, yaw = real ? mon.yaw + (mon.spinOff || 0) : g.rotation.y;
  const e = S.dn || 0, swim = S.sw || 0, roar = Math.max(st.roar || 0, S.rr ? Math.max(S.rr.k, S.rr.a > 0.02 ? 0.04 : 0) : 0), heavy = st.heavy || 0, amp = clamp(st.speedN || 0, 0, 1.2), hurt = clamp(st.hurt || 0, 0, 1), eg = st.eg || null, sw = mon && mon.swim, inW = !!(mon && mon.inWater), wade = mon ? mon.wading || 0 : 0;
  w.ng = 0; w.t += dt; const met = clamp(R / UNIT.u, 0.7, 30); w.sf = Math.sqrt(1.4 / Math.max(1.4, met)); const sf = w.sf;
  // ---- how the body moved: a jump (teleport, new tier, long stall) starts the springs again
  const jump = w.first || dt > 0.3 || Math.abs(R / w.R - 1) > 0.15 || Math.hypot(gx - w.px, gz - w.pz) > (2 + 14 * dt) * R || Math.abs(gY - w.py) > (2 + 14 * dt) * R;
  /* MOVEMENT: a kerb or a terrace is stepped onto: the game lifts the body in one or two frames, here it follows in the time of its weight (w.yo, radii) while the feet are already on it */
  if (jump) w.yo = w.vyS = 0; else { if (real && !mon.air && !(st.air > 0.04) && !(S.sw > 0.1)) { const q = (gY - w.py) / R, v0 = w.vyS || 0; w.yo = clamp((w.yo || 0) - (q - v0 * dt), -0.4, 0.4); w.vyS = v0 + (q / dt - v0) * ease(5, dt); } else w.vyS = 0;   /* the steady climb of a hill is followed at once: only what comes suddenly is softened */ w.yo = (w.yo || 0) * Math.exp(-7 * Math.max(0.5, sf) * dt); } const yS = gY + w.yo * R;
  const cs = Math.cos(yaw), sn = Math.sin(yaw); let dvf = 0, dvl = 0, dvy = 0, dy = 0, dom = 0;
  if (jump) { w.first = false; w.vx = w.vy = w.vz = w.om0 = 0; w.fresh = 3; w.x.fill(0); w.v.fill(0); w.tyv.fill(0); w.tpv.fill(0); w.snap = true; for (const f of w.f) { f.x.set(0, 0, 0); f.v.set(0, 0, 0); f.l.set(0, 0, 0); } for (const l of w.L) { l.set = false; l.dx = l.dz = l.dyaw = 0; l.wy = gY; } w.hd = w.pit = w.lo = w.fo = 0; }
  else { const k = 1 / (dt * R), vx = (gx - w.px) * k, vy = (yS - (w.pys === undefined ? yS : w.pys)) * k, vz = (gz - w.pz) * k; dy = wrap(yaw - w.yaw); const om = clamp(dy / dt, -9, 9);
    if (w.fresh > 0) w.fresh--; else { const ax = vx - w.vx, az = vz - w.vz; dvl = clamp(ax * cs - az * sn, -4, 4); dvf = clamp(ax * sn + az * cs, -4, 4); dvy = clamp(vy - w.vy, -6, 6); dom = om - w.om0; }   /* the first frames after a jump only learn the speed */ w.vx = vx; w.vy = vy; w.vz = vz; w.om0 = om; }
  if (SW) { dvf = dvl = 0; dom *= 0.3; w.fresh = 2; }   /* SWEEP: the point of the game circles the hips: no blow to the body */
  w.px = gx; w.py = gY; w.pys = yS; w.pz = gz; w.R = R; w.yaw = yaw; const vf = w.vx * sn + w.vz * cs, land = (1 - swim) * (1 - e), D = c.wtU;
  // ---- moments: a landing, a knock, a bite, a roar
  const pr = w.pr, hit = clamp(st.hit || 0, 0, 1), eat = st.eat || 0, thr = eg ? eg.thr || 0 : 0, up = (a, b, th) => a - b > th, r1 = Math.sin(w.t * 91.7) >= 0 ? 1 : -1, x = w.x, v = w.v; let kick = 0;
  if (up(hit, pr.hit, 0.12)) { const k = hit - pr.hit; kick = k; v[SQ] -= 1.1 * k * sf; v[PI] -= 2.1 * k * sf; v[RO] += 1.3 * k * r1 * sf; v[NP] -= 3.0 * k * sf; v[NY] += 3.2 * k * r1 * sf; v[NR] += 2.6 * k * r1 * sf; for (let i = 0; i < w.tn; i++) { const u = (i + 1) / w.tn; w.tyv[i] += r1 * k * 4 * u * sf; w.tpv[i] += k * 1.5 * u * sf; } w.ev = 1; }
  if (up(eat, pr.eat, 0.02) && pr.eat < 0.05) { for (let i = 0; i < w.tn; i++) { w.tpv[i] += 1.5 * sf; w.tyv[i] += r1 * 1.1 * sf; } v[SQ] -= 0.25 * sf; }   /* the bite throws the tail up as a counterweight */
  if (up(roar, pr.roar, 0.02) && pr.roar < 0.05) for (let i = 0; i < w.tn; i++) w.tpv[i] += 1.2 * sf;
  if (dvy > 1.2) w.ev = Math.max(w.ev, clamp(dvy / 3, 0, 1)); w.ev *= Math.exp(-1.6 * Math.max(0.4, sf) * dt); pr.hit = hit; pr.eat = eat; pr.roar = roar;
  const mel = mon && ((mon.mel && mon.mel.on) || (mon.melV && mon.melV.on)) ? 1 : 0, busyT = Math.max(eat > 0.03 ? 1 : 0, eg && eg.n ? 1 : 0, (st.breath || 0) > 0.03 ? 1 : 0, S.nk > 0.02 || S.fire > 0.02 || S.sky > 0.01 ? 1 : 0, S.mvK > 0.02 ? 1 : 0, SW ? 0.7 : 0, mel); w.busy += (busyT - w.busy) * ease(busyT > w.busy ? 18 : 5, dt); const calm = 1 - w.busy;
  // ---- kicks: what the body's change of speed does to the masses it carries
  const kv = land * (1 - 0.6 * (dvy > 0 ? 0 : 1)); v[SQ] -= (0.3 * dvy + 0.13 * dvy * Math.abs(dvy)) * kv; v[PI] += (0.22 * Math.max(0, dvy) - (dvf > 0 ? 0.2 : 0.34) * dvf) * land; v[RO] += 0.2 * dvl * land; v[NP] += (0.3 * dvy - (dvf > 0 ? 0.16 : 0.34) * dvf) * land; v[NY] -= 0.4 * dom * land; v[NR] += 0.25 * dvl * land;
  v[LX] += (0.9 * dvy - 0.9 * dvf) * (1 - 0.6 * swim); v[LZ] += (0.9 * dvl - 0.35 * dom) * (1 - 0.6 * swim); v[FA] += (1.6 * Math.abs(dvy) + 1.2 * Math.abs(dvf) + 5 * kick) * sf; v[RT] += (3 * dvy + 2 * dvf + 9 * kick) * sf;
  w.tg[RO] = -clamp(0.05 * vf * w.om0, -0.09, 0.09) * land; w.tg[PI] = 0; w.tg[SQ] = 0;   /* it leans into the turn */
  for (let i = 0; i < w.tn; i++) { const u = (i + 1) / w.tn; w.tyv[i] += 0.75 * dvl * u; w.tpv[i] += (-0.95 * dvy * u + 0.25 * dvf * u) * land; }
  // ---- integrate everything in steps of 1/120 s or less
  const n = Math.max(1, Math.ceil(dt * 120 - 1e-6)), h = dt / n, tl = c.tail, Tn = w.tn, tw = land, zt = 0.56, delay = clamp(0.2 / sf, 0.2, 0.85), ot = Tn ? 2 * zt * Tn / delay : 0;
  for (let i = 0; i < Tn; i++) { const r = tl[i].rotation; w.ry[i] = r.y; w.rp[i] = r.x; }
  if (w.snap) { w.snap = false; let a = 0, b = 0; for (let i = 0; i < Tn; i++) { a += w.ry[i]; b += w.rp[i]; w.ty[i] = a; w.tp[i] = b; } }
  for (let s = 0; s < n; s++) {
    for (let i = 0; i < NS; i++) { const o = w.om[i] * sf; v[i] = (v[i] - h * o * o * (x[i] - w.tg[i])) / (1 + 2 * w.ze[i] * o * h); x[i] += h * v[i]; }
    let ay = 0, ap = 0; const dy0 = dy / n; for (let i = 0; i < Tn; i++) {   /* the angles are kept in the body's frame, the speeds in the world's: a turn leaves the tail where it was */
      w.ty[i] -= dy0; w.tyv[i] = (w.tyv[i] + h * ot * ot * (ay + w.ry[i] - w.ty[i])) / (1 + 2 * zt * ot * h); w.ty[i] += h * w.tyv[i]; w.tpv[i] = (w.tpv[i] + h * ot * ot * (ap + w.rp[i] - w.tp[i])) / (1 + 2 * zt * ot * h); w.tp[i] += h * w.tpv[i];
      const ly = SW ? 0.6 / Tn : 0.34, dy1 = w.ty[i] - ay - w.ry[i], dp1 = w.tp[i] - ap - w.rp[i]; if (dy1 > ly || dy1 < -ly) { w.ty[i] = ay + w.ry[i] + clamp(dy1, -ly, ly); w.tyv[i] *= 0.7; } if (dp1 > 0.22 || dp1 < -0.22) { w.tp[i] = ap + w.rp[i] + clamp(dp1, -0.22, 0.22); w.tpv[i] *= 0.7; }
      ay = w.ty[i]; ap = w.tp[i]; }
  }
  // ---- the ground under the feet
  const hz0 = w.hz0 + (S.al && S.al.hz || 0); B.hips.position.z = hz0;   /* the pose never writes z: last frame's squash must not reach the feet's targets */
  fk(w); for (const l of w.L) { l.T.copy(w.N[l.e].P); l.F.copy(w.N[l.e].Q); }   /* where the pose wants feet and paws, before the body sinks and leans over them */
  const sc = c.scene.scale.x || 1, oz = c.scene.position.z, oy = c.scene.position.y, air = S.air || 0, duty = S.duty || 0.6 - 0.1 * heavy, run = S.run || 0, SP = STEP[c.sp], whirl = mon && mon.whirlT > 0;
  const feet = real && S.lod < 2 && !(mon.intro > 0 && mon.y < SEA - 0.1 * R) ? (1 - swim) * (1 - sm(0, 0.3, e)) * (1 - sm(0.02, 0.25, air)) * (whirl && !SW && !(real && mon.sw) ? 0 : 1) : 0; w.k += (feet - w.k) * ease(feet > w.k ? 7 : 16, dt); if (w.k < 0.001) w.k = 0;
  const alv = S.al ? S.al.stand : 0, alh = S.al ? S.al.hand : 0; let lo = 9, avB = 0, avF = 0, rwB = 0, rwF = 0; const rb0 = w.rwB, rf0 = w.rwF; const moving = amp > 0.04 || (S.vt || 0) > 0.05;
  /* MOVEMENT: a turn. The foot in the air is set down ahead of it by half of what the body will turn while that foot stands */
  w.omS = (w.omS || 0) + (w.om0 - (w.omS || 0)) * ease(8, dt); if (jump) w.omS = 0; const tA = SW ? 0 : clamp(w.omS * 0.5 * duty * TAU / Math.max(1.4, S.cad || 1.4), -0.42, 0.42), cA = Math.cos(tA), sA = Math.sin(tA), trn = Math.min(1, Math.abs(w.omS));
  if (w.k > 0) {
    for (const l of w.L) {
      const T = l.T, u = l.u = SW ? sweepFoot(SW, l) : fr(S.ph + l.off), stance = SW ? u < 0.55 : u < duty || !moving && alv > 0.02, handOff = l.fore && (alh > 0.05 && (!S.al.handL || l.sg > 0) || (S.rr ? S.rr.k : roar) > 0.12 || (st.wind || 0) > 0.05 || (st.swipe > 0.02 && (st.swipeSide || 1) === l.sg) || S.nk > 0.05 || S.fire > 0.05 || S.dash > 0.3 || S.gs > 0.05);
      const Tz = T.z * sc + oz, Tx = T.x * sc, fx = gx + R * (Tx * cs + Tz * sn), fz = gz + R * (-Tx * sn + Tz * cs);   /* the posed foot in the world */
      if (!l.set) { l.set = true; l.fx = fx; l.fz = fz; l.ex = l.ez = l.ax = l.az = 0; l.st = false; l.wy = clamp(gy(w, mon, fx, fz), gY - 0.6 * R, gY + 0.6 * R); l.dx = l.dz = l.dyaw = 0; l.lift = 0; }
      if (stance) {
        if (!l.st) { l.st = true; l.W.set(fx + R * l.dx, 0, fz + R * l.dz); l.wyaw = yaw + l.dyaw; l.d0 = 0; l.fx = fx; l.fz = fz; l.W.y = gy(w, mon, l.W.x, l.W.z); slope(w, mon, l, l.W.x, l.W.z, R); l.step = 1; if (SW) sweepFall(mon, l.W.x, l.W.y, l.W.z); if (moving) { const s2 = 0.05 + 0.2 * heavy; w.v[SQ] -= s2 * amp * sf; for (const f of w.f) if (f.side === l.sg || !f.side) f.v.y -= (l.fore ? 0.35 : 0.6) * amp * (0.5 + 0.5 * heavy); if (w.metal) v[RT] += 1.4 * amp * sf; print(w, mon, l, R, yaw); } }
        { const ex = (fx - l.fx) / R, ez = (fz - l.fz) / R; l.ex = ex * cs - ez * sn; l.ez = ex * sn + ez * cs; }   /* how far the pose carried this foot over the ground during the stance, in the body's frame */ l.dx = (l.W.x - fx) / R; l.dz = (l.W.z - fz) / R; const d = Math.hypot(l.dx, l.dz), dm = 0.1 + (l.fore ? 0.2 : 0.24) * Math.max(Math.min(1, 1.6 * heavy), 1 - amp, 0.8 * run, trn) * (mel ? 0.25 : 1) + (SW ? 0.4 : 0.16 * trn);   /* a light, fast body outruns its own legs (the walk's cadence is fixed): its feet let go early */ if (d > dm) { const q = dm / d; l.slip += (d - dm) * R; l.dx *= q; l.dz *= q; l.W.x = fx + R * l.dx; l.W.z = fz + R * l.dz; l.W.y = gy(w, mon, l.W.x, l.W.z); } l.dyaw = wrap(l.wyaw - yaw); const lw = SW ? 0.9 : 0.5; if (Math.abs(l.dyaw) > lw) { l.dyaw = clamp(l.dyaw, -lw, lw); l.wyaw = yaw + l.dyaw; } l.d0 = Math.hypot(l.dx, l.dz) + 0.25 * Math.abs(l.dyaw); l.rx = l.dx; l.rz = l.dz; l.ry = l.dyaw; l.lift = 0;
        l.wy += (l.W.y - l.wy) * ease(26, dt);
      } else {
        if (l.st) { l.st = false; const m = Math.hypot(l.ex, l.ez), g1 = amp > 0.15 ? 0.5 * Math.min(1, 0.5 / Math.max(1e-6, m)) : 0; l.ax = l.ex * g1; l.az = l.ez * g1; if (l.d0 === undefined) { l.d0 = 0; l.rx = l.rz = l.ry = 0; } }
        const q = SW ? (u - 0.55) / 0.45 : (u - duty) / (1 - duty), f = 1 - sm(0.05, 0.9, q); const ah = sm(0.15, 1, q) * Math.min(1, 2 * amp), ax = l.ax * ah, az = l.az * ah;   /* it lands ahead by half of that, so the planted foot is held as long before the pose as behind it */ l.dx = (l.rx || 0) * f + ax * cs + az * sn; l.dz = (l.rz || 0) * f - ax * sn + az * cs; l.dyaw = (l.ry || 0) * f; l.lift = Math.min(0.12, 0.45 * (l.d0 || 0)) * Math.sin(Math.PI * q) * (1 - 0.7 * amp);
        if (tA && !SW) { const rx = fx - gx, rz = fz - gz, ah = sm(0.1, 0.95, q); let ox = (rx * cA + rz * sA - rx) / R, oz1 = (rz * cA - rx * sA - rz) / R; const m = Math.hypot(ox, oz1), k = ah * (m > 0.42 ? 0.42 / m : 1); l.dx += ox * k; l.dz += oz1 * k; l.dyaw += tA * ah; }
        if (SW) { const a = SW.side * SWL * sm(0.1, 0.95, q), ca = Math.cos(a), sa = Math.sin(a), hz = (M.hipZ || 0) * R, rx = fx - gx - sn * hz, rz = fz - gz - cs * hz; l.dx = (l.rx || 0) * f + (rx * ca + rz * sa - rx) / R; l.dz = (l.rz || 0) * f + (rz * ca - rx * sa - rz) / R; l.dyaw = (l.ry || 0) * f + a; l.lift = 0.15 * Math.sin(Math.PI * q); }   /* SWEEP: the foot is set down ahead of the turn */
        const wx = fx + R * l.dx, wz = fz + R * l.dz, gh = gy(w, mon, wx, wz); l.wy += (gh - l.wy) * ease(13, dt); if ((w.rr = (w.rr | 0) + 1) % 2 === 0) slope(w, mon, l, wx, wz, R);
      }
      if (SP) { const k = Math.max(Math.min(1, 1.8 * amp), Math.min(1, 1.2 * trn)) * (l.fore ? 0.9 : 1); if (stance) { l.clr = 0; const v = u / duty; l.roll = k * (SP.off * sm(0.62, 1, v) - SP.toe * (1 - sm(0, 0.16, v))); } else { const q = (u - duty) / (1 - duty); l.clr = k * SP.h * Math.sin(Math.PI * Math.pow(q, 0.8)); l.roll = k * (SP.off * (1 - sm(0, 0.45, q)) - SP.toe * sm(0.55, 0.9, q)); } if (!l.toe || SW) l.roll = 0; }
      const hh = (l.wy - gY) / R, rw = l.fore ? rf0 : rb0, ok = Math.abs(hh) < 1.3 && (rw === undefined || Math.abs(hh - rw) < 0.6) && !handOff && !(stance && T.y > l.y0 + (l.fore ? 0.35 : 0.3)) ? 1 : 0; l.k += (ok - l.k) * ease(ok > l.k ? 8 : 14, dt); l.plant += ((stance ? 1 : 0) - l.plant) * ease(stance ? 22 : 16, dt); l.h = clamp(hh, -1.2, 1.2); if (l.fore) rwF += 0.5 * hh; else rwB += 0.5 * hh;   /* the ground under each pair of feet, as it is: a long body on a hill has its hind feet far below the point of the game */
      l.tx += (l.nx - l.tx) * ease(12, dt); l.tz += (l.nz - l.tz) * ease(12, dt);
      const q = l.h * l.k; if (l.fore) avF += 0.5 * q; else { lo = Math.min(lo, q); avB += 0.5 * q; }
    }
    w.rwB = rwB; w.rwF = rwF;
  } else for (const l of w.L) { w.rwB = w.rwF = undefined; l.set = false; l.k = 0; l.h = 0; }
  // the hips go down to the lower foot; a quadruped lies along the slope
  /* the model stands back from the monster's point (Slot.shift: its jaws are over that point), so on a slope its feet are on higher or lower ground than the point: the whole body goes there, and pitches along the slope */
  if (lo > 8) lo = 0; w.lo = avB; w.fo = avF; const sl = S.shift > 0.3 ? clamp(-avB / S.shift, -0.6, 0.6) : 0, tHd = clamp(Math.max(lo, avB - 0.2), -1.1, 0.8), tPit = w.quad ? clamp(Math.atan2(avF - avB, w.span), -0.45, 0.45) * 0.92 : 0.55 * Math.atan(sl); const kb = ease(7 * Math.max(0.45, sf), dt); w.hd += (tHd * w.k - w.hd) * kb; w.pit += (tPit * w.k - w.pit) * kb;
  // ---- write the body
  const q0 = calm * land, sq = soft(x[SQ], 0.32) * (0.35 + 0.65 * calm) * land, s1 = Math.sin(S.ph), hips = B.hips; const ws = 0.05 * amp * (0.35 + 0.65 * heavy) * w.k * (w.quad ? 0.6 : 1), sh = s1 * ws, hlim = 0.05 + 0.16 * w.ev;
  hips.position.y += w.hd + w.yo * w.k - w.rd + Math.max(sq, -0.42 * c.hipY); hips.position.x += sh; hips.position.z = hz0 + (S.mvz || 0) - 0.35 * Math.max(0, -sq);   /* the pose sets x and y every frame, never z */
  const tp = soft(x[PI], 0.16) * land * (0.4 + 0.6 * calm), tr = soft(x[RO], 0.16) * land, bend = Math.max(0, -sq);
  // breathing: slow at rest, quick and deep when it is hurt or has run
  w.sl += ((amp > 0.5 ? 1 : 0) - w.sl) * ease(amp > 0.5 ? 0.25 : 0.12, dt); w.br += dt * (1.5 + 2.6 * hurt + 1.5 * w.sl) * (0.45 + 0.55 * sf) * (1 - 0.6 * (st.breath || 0)); if (w.br > TAU) w.br -= TAU; const al = S.al && S.al.ba > 0 ? S.al : null, bs = al ? al.bv : Math.sin(w.br), ba = (al ? 1.5 * al.ba : 0.35 + 0.9 * hurt + 0.4 * w.sl) * (w.metal ? 0 : 1) * (1 - 0.6 * swim);   /* ALIVE: js/alive.js keeps the breath */
  hips.rotation.x += 0.35 * tp - w.pit + 0.5 * bend; hips.rotation.z += 0.45 * tr;
  if (B.spine_1) { B.spine_1.rotation.x += 0.35 * tp + 0.35 * bend; B.spine_1.rotation.z += 0.3 * tr - 0.9 * sh; } if (B.spine_2) { B.spine_2.rotation.x += 0.3 * tp - 0.012 * bs * ba; B.spine_2.rotation.z += 0.25 * tr - 0.7 * sh; } if (B.chest) B.chest.rotation.x -= 0.014 * bs * ba;
  { const np = soft(x[NP], hlim) * q0, ny = soft(x[NY], hlim * 1.4) * q0, nr = soft(x[NR], hlim * 1.2) * q0, back = tp + 0.85 * bend, k1 = B.neck_1, k2 = B.neck_2, k3 = B.head;   /* the neck gives, the head stays level: it looks where it looked */
    if (k1) { k1.rotateX(0.7 * np - 0.5 * back - 0.45 * w.rd + 0.3 * w.pit + 0.012 * bs * ba); k1.rotateY(0.45 * ny); } if (k2) { k2.rotateX(0.55 * np - 0.2 * back + 0.1 * w.pit); k2.rotateY(0.35 * ny); } if (k3) { k3.rotateX(-0.45 * np - 0.25 * back + 0.15 * w.pit); k3.rotateY(0.2 * ny); k3.rotateZ(nr * 0.6 - 0.6 * tr + 1.2 * sh * calm); } }
  // ---- feet and paws back to the ground
  let rd = 0; if (w.k > 0) { fk(w);
    for (const l of w.L) { const k = w.k * l.k; if (k < 0.002) { l.err = 0; continue; } const T = _w.copy(l.T), F = _qF.copy(l.F);
      { const a = T.y - l.y0, b = l.clr || 0; T.y = l.y0 + (l.st ? Math.max(a, 0) : 0.5 * (a + b + Math.sqrt((a - b) * (a - b) + 0.0016 * b))); }   /* MOVEMENT: carried clear of the ground, never through it */
      T.y += (l.y0 - T.y) * l.plant + l.h + l.lift; T.x += (l.dx * cs - l.dz * sn) / sc; T.z += (l.dx * sn + l.dz * cs) / sc;
      if (l.roll) { const s = Math.sin(l.roll), k1 = Math.cos(l.roll), h = l.y0 - l.ty, o = h * s + l.ft * (1 - k1), cy = Math.cos(l.dyaw), sy = Math.sin(l.dyaw); F.premultiply(_q.setFromAxisAngle(X, l.roll)); if (l.roll > 0) { T.y += h * (k1 - 1) + l.ft * s; T.z += o * cy; T.x += o * sy; } else T.y -= 0; }   /* the heel comes up over the ball of the foot */
      if (l.dyaw) F.premultiply(_q.setFromAxisAngle(Y, l.dyaw));
      const tx = l.tx * cs - l.tz * sn, tz = l.tx * sn + l.tz * cs; if (Math.abs(tx) + Math.abs(tz) > 1e-4) { _n.set(-tx, 1, -tz).normalize(); _q.setFromUnitVectors(Y, _n); F.premultiply(_q); _t.set(0, l.y0, 0).applyQuaternion(_q); T.x += _t.x; T.y += _t.y - l.y0; T.z += _t.z; }
      const C = w.N[l.e]; if (k < 0.999) { T.lerp(C.P, 1 - k); F.slerp(C.Q, 1 - k); }   /* blended: toward where the leaning body would have carried the foot */
      if (!l.fore && l.plant > 0.5) { const A = w.N[l.a].P, L = w.N[l.b].P.distanceTo(A) + C.P.distanceTo(w.N[l.b].P); rd = Math.max(rd, T.distanceTo(A) - 0.955 * L); }   /* a planted leg that would have to stretch: the hips come down instead */
      l.err = ik(w, l, T, F); if (l.toe) l.toe.rotation.x = -0.9 * Math.max(0, l.roll) * k * (l.st ? 1 : 0.7); }
  }
  w.rd += (clamp(w.rd + 1.3 * rd - (rd > 0 ? 0 : 0.03), 0, w.quad ? 0.075 : 0.14) - w.rd) * ease(8, dt);
  // ---- the tail
  if (Tn && tw > 0.002) { let ay = 0, ap = 0; const hx = hips.rotation.x, fl = w.k > 0 && real; let yT = hips.position.y + w.tail0[1] - c.hipY, cp = -hx, cz = w.tail0[2];
    if (fl) { w.ts = (w.ts | 0) + 1; if (w.ts % 3 === 1 || w.tg0 === undefined) { let l0 = 0; for (let i = 0; i < Tn; i++) l0 += w.seg[i]; const q = (cz - 0.55 * l0) * sc + oz, q2 = (cz - l0) * sc + oz; w.tg0 = clamp((gy(w, mon, gx + R * q * sn, gz + R * q * cs) - gY) / R, -0.4, 0.7); w.tg1 = clamp((gy(w, mon, gx + R * q2 * sn, gz + R * q2 * cs) - gY) / R, -0.4, 0.9); w.tl0 = l0; } const kk = ease(9, dt); w.th0 = (w.th0 || 0) + (w.tg0 - (w.th0 || 0)) * kk; w.th1 = (w.th1 || 0) + (w.tg1 - (w.th1 || 0)) * kk; }
    let run = 0; for (let i = 0; i < Tn; i++) {
      const dy1 = w.ty[i] - ay - w.ry[i], dp1 = w.tp[i] - ap - w.rp[i]; ay = w.ty[i]; ap = w.tp[i]; let p = w.rp[i] + soft(dp1, 0.2) * tw;
      if (fl) { run += w.seg[i]; const a = run / w.tl0, gh = a < 0.55 ? w.th0 * a / 0.55 : w.th0 + (w.th1 - w.th0) * (a - 0.55) / 0.45, rest = c.form.bones[tl[Math.min(Tn - 1, i + 1)].name].position[1], need = (gh + Math.min(rest, 0.13) * 0.85) * w.k - 9 * (1 - w.k), t1 = cp + p, y1 = yT + w.sdy[i] * Math.cos(t1) + w.seg[i] * Math.sin(t1);
        if (y1 < need) p += clamp((need - y1) / w.seg[i], 0, 0.35); const t2 = cp + p; yT += w.sdy[i] * Math.cos(t2) + w.seg[i] * Math.sin(t2); cp = t2; }
      tl[i].rotation.set(p, w.ry[i] + soft(dy1, 0.3) * tw + (i ? 0 : S.tailY || 0), tl[i].rotation.z); }
  }
  // ---- danglers: the lure, the ears, fans and quills; FERROX's plates, rams and cables
  { const lx = soft(x[LX], 0.42), lz = soft(x[LZ], 0.42), L = w.lure; if (L.length) { L[0].rotation.x += 0.35 * lx * (1 - w.busy * 0.5); L[0].rotation.z += 0.35 * lz; if (L[1]) { L[1].rotation.x += 0.55 * lx; L[1].rotation.z = 0.5 * lz; } if (L[2]) L[2].rotation.set(0.7 * lx, 0, 0.6 * lz); }
    for (let i = 0; i < w.ears.length; i++) { const b = w.ears[i]; b.rotation.x += 0.4 * lx; b.rotation.z += 0.45 * lz; }
    const fa = x[FA], rt = x[RT]; if (w.metal && land > 0.5) { if (amp < 0.1 && w.sl > 0.02) { w.creak -= dt; if (w.creak <= 0) { w.creak = 0.35 + 0.5 * (0.5 + 0.5 * Math.sin(w.t * 57)); v[RT] += 0.9 * w.sl * sf; v[SQ] -= 0.05 * w.sl; v[RO] += 0.03 * r1 * w.sl; } } }   /* the machine settles: small slips after it stops */
    for (const q of w.X) { const b = q.b, k = q.kind; if (k === 'plate') { const a = soft(rt, 0.05) * Math.sin(q.ph + 1); if (q.ax !== 'z') b.rotation.z = a; if (q.ax !== 'y') b.rotation.y = 0.6 * a * q.sg; } else if (k === 'ram') b.position.y = q.p0.y - 0.5 * soft(rt, 0.045) * (q.ph % 2 < 1 ? 1 : -0.6); else if (k === 'cable') b.rotation.set(0.35 * lx, 0, 0.35 * lz); else if (k === 'quill') { b.rotation.z = 0.8 * soft(fa, 0.16) * Math.sin(q.ph * 2.1) ; } else { b.rotation.x = 0.5 * soft(fa, 0.2); } } }
  // ---- flesh
  if (!LO && w.f.length) { const hv = (hips.position.y - w.hipY) / dt, dh = w.hipS ? clamp(hv - w.hipV, -3, 3) : 0; w.hipV = hv; w.hipY = hips.position.y; w.hipS = !jump; const wr = roar > 0.05 ? roar * 9 * Math.sin(w.t * 58 * (0.4 + 0.6 * sf)) * sf : 0, lim = 0.075;
    for (const f of w.f) { const F = f.v, P = f.x; F.x += (-0.55 * dvl + 2.2 * kick * r1 * sf) * f.am; F.y += (-0.55 * dvy * land - 0.6 * dh) * f.am; F.z += (-0.5 * dvf - 1.6 * kick * sf) * f.am; const o = f.om * Math.max(0.3, sf), z = 0.2, a = 1 / (1 + 2 * z * o * h), o2 = o * o * h, gx2 = wr * (f.i < 2 ? 1 : 0.4);
      for (let s = 0; s < n; s++) { F.x = (F.x - o2 * P.x) * a; F.y = (F.y - o2 * P.y + h * gx2 * 4) * a; F.z = (F.z - o2 * P.z) * a; P.x += h * F.x; P.y += h * F.y; P.z += h * F.z; }
      if (P.length() > 0.16) { P.setLength(0.16); F.multiplyScalar(0.7); } f.l.lerp(P, ease(9 * Math.max(0.35, sf), dt)); const D1 = w.D[f.i], E1 = w.E[f.i]; D1.set(soft(P.x, lim), soft(P.y, lim), soft(P.z, lim), f.bre * ba * (0.014 + 0.014 * bs)); E1.set(soft(f.l.x, lim), soft(f.l.y, lim), soft(f.l.z, lim), D1.w); } }
  wet(w, S, c, M, st, dt, mon, real, R, gY, sw, inW, swim, wade, sf);
}
const _qF = Q();
/** slope of the ground under a foot (rise per unit, world x and z), from four samples about the sole; a step edge does not count as a slope */
function slope(w, mon, l, x, z, R) { if (mon.inWater) { l.nx = l.nz = 0; return; } const d = 0.2 * R, a = gy(w, mon, x + d, z), b = gy(w, mon, x - d, z), p = gy(w, mon, x, z + d), q = gy(w, mon, x, z - d); let sx = (a - b) / (2 * d), sz = (p - q) / (2 * d); const s = Math.hypot(sx, sz), m = 0.5; if (s > m) { sx *= m / s; sz *= m / s; } if (s > 1.6) sx = sz = 0; l.nx = sx; l.nz = sz; }

/** a wet foot leaves a damp patch on dry ground (the monster near the camera only, a few seconds) */
function print(w, mon, l, R, yaw) { if (LO || WX.wet > 0.3 /* the street is as wet as the foot */ || !(w.wet > 0.25) || !mon.isPlayer && !(mon.game.player && Math.hypot(mon.x - mon.game.player.x, mon.z - mon.game.player.z) < 14 * R)) return; const G = mon.game; if (!G.fx || !G.fx.decal || G.world && G.world.mode === 'space' || l.W.y < SEA + 0.02) return; w.gf = w.gf || ((a, b) => G.ents.groundY(a, b)); G.fx.decal(DECAL.scorch, l.W.x, l.W.z, R * (l.fore ? 0.62 : 0.8), w.gf, yaw, 0.42 * sm(0.25, 0.8, w.wet), 9 + 8 * w.wet); w.prints = (w.prints | 0) + 1; }

/* a drop of water: pale, small, falling */
const DC0 = [0.72, 0.84, 0.92, 0.75], DC1 = [0.72, 0.84, 0.92, 0.35];
/** wet skin: soaked in the water up to the line it reaches, then the line sinks and the film dries */
function wet(w, S, c, M, st, dt, mon, real, R, gY, sw, inW, swim, wade, sf) {
  const U = c.wtU, H = c.ri.H; let dip = -1; const rn = WX.rain > 0.02 && real && !(sw && sw.on || mon.subm) ? rainOn(mon.x, gY + 1.9 * R, mon.z, R) : 0;   /* RAIN: soaked from the head down */ if (real) { if (sw && sw.on || mon.subm) dip = 2.6; else if (inW || mon.intro > 0 && gY < SEA - 0.1 * R) dip = clamp((SEA - gY) / R + 0.1, 0, 2.6); }
  if (dip > 0) { const k = ease(5, dt); if (dip > w.line || w.wet < 0.2) w.line += (dip - w.line) * k; else w.line += (dip - w.line) * ease(2 / WT.dry, dt); w.wet += (1 - w.wet) * k; w.top = w.line; }
  else if (rn > 0.02) { w.wet += (Math.max(w.wet, 0.55 + 0.45 * rn) - w.wet) * ease(0.35, dt); w.line += (3 - w.line) * ease(0.8, dt); w.top = Math.max(w.top || 0, w.line); }
  else if (w.wet > 0) { const hot = Math.max(st.breath || 0, S.fire || 0, S.nk || 0); w.wet = Math.max(0, w.wet - dt / WT.dry * (1 + 5 * hot)); w.line = (w.top || 0) * (0.12 + 0.88 * sm(0, 0.85, w.wet)) - 0.35 * (1 - sm(0, 0.25, w.wet)); }
  w.run += dt * (0.35 + 0.65 * sf); if (w.run > 600) w.run -= 600;
  if (U) { U.uWtA.value.set(sm(0, 0.3, w.wet), w.line, w.run, sm(0.25, 0.85, w.wet)); U.uWtR.value = R; }
  // drips: many at first, then a few
  if (!real || LO || w.wet < 0.3 || dip > 1.2 || !(mon.game.fx && mon.game.fx.norm) || !M.group.visible) return; const P = mon.game.player; if (P && P !== mon && Math.hypot(mon.x - P.x, mon.z - P.z) > 12 * Math.max(R, P.R)) return;
  w.drip += dt * 16 * (w.wet - 0.25) * (w.wet - 0.25) * 1.8; while (w.drip > 1) { w.drip -= 1; const N = w.N, r = Math.random(), nd = r < 0.3 ? N[w.iH] : r < 0.55 ? N[w.iC] : r < 0.7 ? N[w.hd0] : N[w.L[(Math.random() * w.L.length) | 0].a], x0 = nd.P.x + (Math.random() - 0.5) * 0.5, z0 = nd.P.z + (Math.random() - 0.5) * 0.4 + c.scene.position.z, y0 = nd.P.y - 0.18; if (y0 > w.line) continue; const cs = Math.cos(w.yaw), sn = Math.sin(w.yaw), g = 9.8 * UNIT.u, hh = Math.max(0.05, y0) * R; w.drops = (w.drops | 0) + 1;
    mon.game.fx.norm.spawn(mon.x + R * (x0 * cs + z0 * sn), gY + y0 * R, mon.z + R * (-x0 * sn + z0 * cs), w.vx * R * 0.6, 0, w.vz * R * 0.6, Math.min(4, Math.sqrt(2 * hh / g)), R * 0.03, R * 0.02, DC0, DC1, g, 0); }
}

// ------------------------------------------------------------------ the material side
const VERT = `uniform vec3 uWtB[ ${NB} ], uWtI[ ${NB} ]; uniform vec4 uWtD[ ${NB} ], uWtE[ ${NB} ]; uniform float uWtF; varying vec3 vWtP, vWtN;
`;
/* the skin over a soft place goes where the mass under it went, its rim a moment later; the normal turns with the slope of that push */
const NRM = `
vec3 wtO = vec3( 0.0 ); vWtP = position; vWtN = objectNormal;
if ( uWtF > 0.5 ) { vec3 wtN0 = objectNormal; for ( int i = 0; i < ${NB}; i ++ ) { vec3 wq = ( position - uWtB[ i ] ) * uWtI[ i ]; float wd = dot( wq, wq );
 if ( wd < 1.0 ) { float wf = 1.0 - wd; vec4 wD = mix( uWtD[ i ], uWtE[ i ], wd ); vec3 wo = wD.xyz + wtN0 * wD.w; wtO += wo * wf * wf; objectNormal += 4.0 * wf * wq * uWtI[ i ] * dot( wo, wtN0 ); } }
 objectNormal = normalize( objectNormal ); }
`;
const FRAG = `uniform vec4 uWtA; uniform vec2 uWtM; uniform float uWtR; varying vec3 vWtP, vWtN;
float wtH( vec2 p ) { p = fract( p * vec2( 123.34, 345.45 ) ); p += dot( p, p + 34.345 ); return fract( p.x * p.y ); }
float wtS( vec2 p ) { vec2 i = floor( p ), f = fract( p ); f = f * f * ( 3.0 - 2.0 * f ); return mix( mix( wtH( i ), wtH( i + vec2( 1.0, 0.0 ) ), f.x ), mix( wtH( i + vec2( 0.0, 1.0 ) ), wtH( i + vec2( 1.0, 1.0 ) ), f.x ), f.y ); }
float wtRiv( vec2 p, float s, float t ) { float x = p.x * s + 0.55 * sin( p.y * 7.0 + p.x * 3.0 ) + 0.25 * sin( p.y * 19.0 ), i = floor( x ), r = wtH( vec2( i, s ) ), y = p.y * ( 1.1 + 1.3 * r ) * s * 0.09 + t * ( 0.10 + 0.22 * r ) + r * 9.0, f = fract( y ), on = step( 0.42, wtH( vec2( i, floor( y ) ) ) ), l = abs( fract( x ) - 0.5 ) * 2.0;
 return on * max( smoothstep( 0.0, 0.03, f ) * smoothstep( 0.16, 0.06, f ) * smoothstep( 0.8, 0.1, l ), 0.45 * smoothstep( 0.03, 0.08, f ) * smoothstep( 0.95, 0.2, f ) * smoothstep( 0.45, 0.0, l ) ); }
`;
const WET = LO ? `
float wtW = uWtA.x * uWtM.x * ( 1.0 - smoothstep( uWtA.y - 0.12, uWtA.y + 0.06, vWtP.y ) ); diffuseColor.rgb *= 1.0 - 0.42 * wtW; roughnessFactor = mix( roughnessFactor, 0.3, 0.7 * wtW );
` : `
if ( uWtA.x * uWtM.x > 0.002 ) { vec3 wn = normalize( vWtN ), wp = vWtP; float wn1 = wtS( wp.xy * vec2( 7.0, 3.0 ) + wp.z * 5.0 ), wn2 = wtS( wp.zy * vec2( 23.0, 9.0 ) + wp.x * 17.0 ), wl = uWtA.y + 0.26 * ( wn1 - 0.5 ) + 0.10 * ( wn2 - 0.5 );
 float wtW = uWtA.x * uWtM.x * ( 1.0 - smoothstep( wl - 0.09, wl + 0.03, wp.y ) );
 if ( wtW > 0.002 ) { float ax = wn.x * wn.x, az = wn.z * wn.z, wk = ax / max( ax + az, 1e-4 ); wk = smoothstep( 0.3, 0.7, wk ); float st = 1.0 - smoothstep( 0.55, 0.95, abs( wn.y ) ), fw = max( length( dFdx( wp ) ), length( dFdy( wp ) ) );
  float rv = 0.0; float dt1 = 1.0 - smoothstep( 0.012, 0.035, fw ); if ( dt1 > 0.0 && uWtA.w > 0.0 ) { if ( wk > 0.01 ) rv += wk * max( wtRiv( wp.zy, 15.0, uWtA.z ), 0.7 * wtRiv( wp.zy + 3.7, 31.0, uWtA.z ) ); if ( wk < 0.99 ) rv += ( 1.0 - wk ) * max( wtRiv( wp.xy, 15.0, uWtA.z ), 0.7 * wtRiv( wp.xy + 3.7, 31.0, uWtA.z ) ); }
  vec3 wc = floor( wp * 34.0 ); float bd = wtH( wc.xy + wc.z * 7.13 ), bl = length( fract( wp * 34.0 ) - 0.5 ); float be = step( 0.80, bd ) * smoothstep( 0.42, 0.12, bl ) * ( 1.0 - st * 0.65 * ( 1.0 - uWtM.y ) ) * ( 1.0 - smoothstep( 0.0025, 0.008, fw ) );
  float hg = ( rv * st + 0.6 * be * ( 1.0 - 0.75 * uWtM.y ) ) * uWtA.w * wtW * dt1;
  normal = normalize( mix( normal, nonPerturbedNormal, 0.35 * wtW ) );
  { vec3 sx = dFdx( - vViewPosition ), sy = dFdy( - vViewPosition ), R1 = cross( sy, normal ), R2 = cross( normal, sx ); float dd = dot( sx, R1 ) * faceDirection, hs = 0.010 * uWtR; vec3 gr = sign( dd ) * ( dFdx( hg ) * hs * R1 + dFdy( hg ) * hs * R2 ); normal = normalize( abs( dd ) * normal - gr ); }
  float lm = dot( diffuseColor.rgb, vec3( 0.3, 0.59, 0.11 ) ), dk = mix( 0.55, 0.2, uWtM.y ); diffuseColor.rgb = mix( diffuseColor.rgb, max( vec3( 0.0 ), mix( vec3( lm ), diffuseColor.rgb, 1.25 ) ) * ( 1.0 - dk ), wtW );
  roughnessFactor = mix( mix( roughnessFactor, mix( 0.24, 0.3, uWtM.y ) + 0.2 * smoothstep( 0.003, 0.012, fw ), 0.85 * wtW ), 0.2, clamp( hg * 1.6, 0.0, 1.0 ) ); }
}
`;
/** this creature's uniforms, shared by its materials */
function uni(c) {
  if (!c.wtU) { const arr = (T) => Array.from({ length: NB }, () => new T()); c.wtB = arr(THREE.Vector3); for (const b of c.wtB) b.set(0, -99, 0); c.wtI = arr(THREE.Vector3); for (const b of c.wtI) b.set(1, 1, 1); c.wtD = arr(THREE.Vector4); c.wtE = arr(THREE.Vector4); c.wtU = { uWtB: { value: c.wtB }, uWtI: { value: c.wtI }, uWtD: { value: c.wtD }, uWtE: { value: c.wtE }, uWtF: { value: c.sp === 'ferrox' ? 0 : 1 }, uWtA: { value: new THREE.Vector4() }, uWtR: { value: 1 } }; }
}
/** same contract as bitePatch (js/bitemarks.js), called right after it. Every hook is appended to three's own include line (which stays), so other patches of the same chunks keep working */
export function weightPatch(sh, mat, c) {
  uni(c); Object.assign(sh.uniforms, c.wtU); const nm = mat.name, k = nm === 'eye' || nm === 'visor' ? 0 : nm === 'glow' || nm === 'throat_glow' ? 0.35 : nm === 'mouth' ? 0.5 : 1; sh.uniforms.uWtM = { value: new THREE.Vector2(k, c.sp === 'ferrox' ? 1 : nm === 'hard' ? 0.5 : nm === 'fur' ? 0.6 : 0) };
  const rep = (s, a, b) => { if (!s.includes(a)) { console.warn('weight: shader hook missing', a); return s; } return s.replace(a, () => b); };
  let vs = sh.vertexShader; if (LO) vs = 'varying vec3 vWtP;\n' + rep(vs, '#include <begin_vertex>', '#include <begin_vertex>\n vWtP = position;'); else { vs = VERT + rep(vs, '#include <beginnormal_vertex>', '#include <beginnormal_vertex>\n' + NRM); vs = rep(vs, '#include <begin_vertex>', '#include <begin_vertex>\n transformed += wtO;'); } sh.vertexShader = vs;
  sh.fragmentShader = (LO ? 'uniform vec4 uWtA; uniform vec2 uWtM; varying vec3 vWtP;\n' : FRAG) + rep(sh.fragmentShader, '#include <lights_physical_fragment>', WET + '\n#include <lights_physical_fragment>');
}
