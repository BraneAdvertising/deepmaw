// KAIJU ANIM: every pose of the procedural monster on the rigged GLB models of kaiju/ (js/kaijuModel.js mounts them, this module poses them).
// The procedural model (monsterModel.animateMonster, the species' C.updates, eatfx.eatPose) still runs and is the source of the pose STATE (st:
// speedN, roar, eat, breath, crouch, hit, air, wind, hurt, down, swipe, look, turn, the eat-grab record st.eg ...). poseKaiju turns that state into
// bone rotations and morphs of the GLB, written absolutely every frame (nothing accumulates). Called once a frame from Slot.tick, last in animateMonster.
//   gait      the GLB's own stride phase, advanced by the real ground speed of the model (so the planted foot does not slide) and written back to
//             st.phase (footstep sounds and dust follow the visible feet). Bipeds (DEEPMAW, FERROX) swing the arms against the legs; the quadrupeds
//             (GORMAUL on its knuckles, SKRITCH) move diagonal pairs, the fore limbs lifting the paw in the swing.
//   poses     idle breathing, turn (spine twist, tail lag), look (setTurn), bite / jaw, eat grab-hold-gulp (head dip, toss, shake, tongue flick, the
//             gulp_1..3 swallow running down the throat, cheek puff), roar (per species: arms flung wide, GORMAUL rears and drums its chest, SKRITCH
//             rears a little and whips the tail), heat ray, atomic breath (crouch and rear back while charging, thrust forward on the shot), dash lean,
//             jump tuck, attack wind-up, arm swipe, flinch, injury limp and droop, knocked down onto its side and back up, swim (DEEPMAW's own swim
//             posture, strokes, kicks and a tail that drives), the surfacing lunge, wading (a short body is lifted so it stands as high out of the
//             water as the procedural one did), the evolve pulse, struggling while being swallowed.

import * as THREE from 'three';
import { UNIT } from './util.js';
const D2R = Math.PI / 180, sm = (a, b, x) => { const u = Math.min(1, Math.max(0, (x - a) / (b - a))); return u * u * (3 - 2 * u); }, TAU = Math.PI * 2, clamp = (v, a, b) => (v < a ? a : v > b ? b : v), damp = (a, b, k, dt) => a + (b - a) * (1 - Math.exp(-k * dt));
const QUAD = { gormaul: 1, skritch: 1 };
const HEADUP = { ferrox: 24 };   /* SWIM: degrees of neck lift at the surface (the lying machine looks ahead) */
/** SWIM, afloat: the neck rises (n, degrees at its root) and the head comes level again on top of it (h: nose down +, over the water), so that the head alone is held out while the body lies under the surface */
const NECKUP = { deepmaw: { n: 44, h: 0 }, skritch: { n: 27, h: 4 }, gormaul: { n: 24, h: 0 } };
/** SWIM: the travelling wave of the tail swimmers. The body's centre line is x(s) = A(s) sin(q - K s): nothing at the neck (the head stays steady), a at the hips, b at the tail tip (radii), growing as
 *  the power p; K: waves along the whole length; lift: the tail carried toward the surface (radians at its root, then per bone) */
const WAVE = { deepmaw: { a: 0.09, b: 0.8, p: 1.7, K: 0.92, l0: 0.62, l1: -0.03 }, skritch: { a: 0.07, b: 0.74, p: 1.5, K: 1.35, l0: 0.16, l1: 0.012 } };
/** SWIM: the limbs of one side (i 0 left, 1 right) at stroke phase q for each species (degrees: hip / arm forward, knee / elbow flex, raise outward). k: stroke strength
 *  (speed, burst), d: dived 0..1, a: in the air (a breach), tn: turn (-1..1), br: braking (0..1).
 *  DEEPMAW and SKRITCH swim with the body and tail (spine and tail waves, below): the legs tuck and trail, the small fore limbs work as fins (the inside one out in a
 *  turn, both flared to slow down). GORMAUL dog-paddles at the surface (quick alternating paws pulling under the chin, the legs kicking) and does a breaststroke
 *  under it (both arms sweep out and back together, then a glide; a frog kick). FERROX makes no stroke at all: a machine, legs locked straight behind its level body,
 *  and together, arms locked back along its flanks, the head run out ahead on its collar (ferroxSwim); plates close the gaps between them (js/ferrox_hull.js) and
 *  its thrusters drive it (js/ferrox_jets.js). */
const FXH = 38, FXK = -96;   /* FERROX's legs straight out behind its lying body (its rest leg is angled back with the knee bent: measured on the posed bones) */
/** FERROX, a machine, slides its joints into a streamlined shape to swim: the head runs forward and up on its collar (at rest it sits low before the chest: lying down, that
 *  is under it), the shoulders draw in (only as far as the form's shoulders stand out), the legs close together behind. k: 0 on land .. 1 swimming. Positions: only these three bones */
function ferroxSwim(B, k) {
  const n = B.neck_1; if (n) { const p = n.userData.p0 || (n.userData.p0 = n.position.clone()); n.position.set(p.x, p.y + 0.38 * k, p.z - 0.54 * k); }
  for (const s of [1, -1]) { const S = s > 0 ? 'L' : 'R', u = B['upperarm_' + S], t = B['thigh_' + S]; if (u) { const x = u.userData.x0 === undefined ? (u.userData.x0 = u.position.x) : u.userData.x0; u.position.x = x - s * 0.14 * clamp((Math.abs(x) - 0.6) / 0.35, 0, 1) * k; } if (t) t.rotation.z -= s * 27 * D2R * k; }
}
/** MOVEMENT: lying on its side: h the height of the hips (radii), sb the side bend that keeps the shoulders on the ground (degrees); the limbs hang as their weight pulls them: t the side on top, b the side
 *  underneath: [arm forward, outward (minus: across the body), elbow, hip forward, knee, thigh outward] */
export const LIE = {
  deepmaw: { h: 0.46, sb: 0, t: [46, -78, 30, 40, 66, -68], b: [60, -36, 40, 70, 92, -36] }, ferrox: { h: 0.74, sb: 9, t: [36, -72, 20, 44, 56, -46], b: [62, -44, 40, 60, 70, -22] },
  gormaul: { h: 0.55, sb: 10, t: [48, -66, 30, 40, 64, -62], b: [78, -48, 40, 64, 88, -34] }, skritch: { h: 0.44, sb: 4, t: [26, -66, 30, 30, 60, -66], b: [50, -40, 50, 60, 86, -36] } };
/** MOVEMENT: how each species carries its body in the walk (degrees at full pace): py the pelvis turns with the forward leg, cy the shoulders against it, lat the back bends toward the standing leg,
 *  sr the shoulders sink over the standing fore limb, nod the head dips as a foot takes the weight, hs how much of the shoulders' turn the neck takes back (the eyes stay on the way) */
const CARRY = { deepmaw: { py: 8, cy: 6, lat: 7, sr: 3, nod: 3.5, hs: 0.8 }, ferrox: { py: 4, cy: 3, lat: 0, sr: 0, nod: 0.6, hs: 1 }, gormaul: { py: 5, cy: 8, lat: 4, sr: 9, nod: 5, hs: 0.85 }, skritch: { py: 8, cy: 7, lat: 10, sr: 3, nod: 1.5, hs: 0.9 } };
const bell = (u, a, b) => (u <= a || u >= b ? 0 : Math.sin(Math.PI * (u - a) / (b - a)));
const fr = (q) => (((q / TAU) % 1) + 1) % 1, real = (m) => !!(m && !m.stub && m.speed && m.vx !== undefined);
function breast(q) {   /* one breaststroke cycle: pull (out to the sides and back at shoulder height, the elbows bending), recovery (hands in under the chin, shot forward), glide; the frog kick drives into the glide. GORMAUL's fore limbs are huge: swung straight down under the chest (or up over the back) they read as the whole body tipping over, so the hands stay within about 0.5 R of shoulder height (measured on the dived model: forward 75 reaches level ahead, raise lifts the hand as well as spreading it, the elbow bend lifts it) */
  const u = fr(q); let arm, raise, elb, hip, knee;
  if (u < 0.34) { const v = u / 0.34, s = Math.sin(Math.PI * v); arm = 75 - 60 * (1 - (1 - v) * (1 - v)); raise = 6 + 44 * s; elb = 15 + 80 * v * v; }
  else if (u < 0.52) { const v = (u - 0.34) / 0.18, e = v * v * (3 - 2 * v); arm = 15 + 60 * e; raise = 6; elb = 95 - 80 * e; }
  else { arm = 75; raise = 6; elb = 15; }
  if (u < 0.3) { hip = -18; knee = 12; } else if (u < 0.5) { const v = (u - 0.3) / 0.2; hip = -18 + 60 * v; knee = 12 + 95 * v; } else if (u < 0.66) { const v = (u - 0.5) / 0.16; hip = 42 - 60 * v; knee = 107 - 95 * v; } else { hip = -18; knee = 12; }
  return { arm, raise, elb, hip, knee };
}
/** one arm's dog-paddle cycle: a long pull (the paw reaches out ahead just under the surface, then sweeps down and back under the body, the elbow a little bent), a quick recovery (the elbow
 *  folds, the paw comes forward close under the chest and shoots out again). k: how hard it swims: afloat at rest the same circle small and slow. The leg of the same side kicks against it */
function paddle(q, k) {
  const u = fr(q), z = clamp(0.45 + 0.6 * k, 0.45, 1); let arm, elb, raise;
  if (u < 0.6) { const v = u / 0.6, e = v * v * (3 - 2 * v); arm = 42 - 68 * e; elb = 8 + 34 * Math.sin(Math.PI * v); raise = -2 - 14 * Math.sin(Math.PI * v); }
  else { const v = (u - 0.6) / 0.4, e = v * v * (3 - 2 * v); arm = -26 + 68 * v * v * v; elb = 8 + 62 * Math.sin(Math.PI * v); raise = -2 - 10 * Math.sin(Math.PI * v); }
  const m = 14; return { arm: m + (arm - m) * z, raise, elb: 22 + (elb - 22) * z, hip: -34 + 24 * Math.sin(q + Math.PI) * z, knee: 34 + 34 * Math.max(0, Math.cos(q + Math.PI)) * z };
}
function swimLimb(sp, quad, i, q, k, d, a, tn, br) {
  const off = i ? Math.PI : 0, s1 = Math.sin(q + off), c1 = Math.cos(q + off), k2 = 0.55 + 0.45 * Math.min(1.2, k), fin = Math.max(br, Math.max(0, (i ? -1 : 1) * tn)); let o;
  if (sp === 'gormaul') { const dp = paddle(q + off, k), bs = breast(q); o = {}; for (const n in dp) o[n] = dp[n] + (bs[n] - dp[n]) * d; }
  else if (sp === 'skritch') { o = { arm: -48 + 3 * s1 * k, raise: 4, elb: 72, hip: -46 + 15 * s1 * k2, knee: 6 + 24 * Math.max(0, c1) * k2 };   /* the hind feet kick small and quick */ o.arm += (25 - o.arm) * fin; o.raise += (45 - o.raise) * fin; o.elb += (20 - o.elb) * fin; }
  else if (sp === 'ferrox') o = { arm: -14, raise: -24, elb: -68, hip: FXH, knee: FXK };   /* the arms swept straight back along the flanks (the elbow opened out from its bent rest pose), the hands drawn in against the legs */
  else { o = { arm: -58 + 2 * s1 * k, raise: 4, elb: 80, hip: -60 + 5 * s1 * k2, knee: -14 + 9 * Math.max(0, c1) * k2 };   /* the legs trail beside the root of the tail, the feet below the back, and steer with small strokes (at -96 the shins, bent by nature, stood up over the back) */ o.arm += (10 - o.arm) * fin; o.raise += (55 - o.raise) * fin; o.elb += (25 - o.elb) * fin; }   /* DEEPMAW */
  if (a > 0.01 && sp !== 'ferrox') { const A = quad ? { arm: 55, raise: 14, elb: 22, hip: -22, knee: 24 } : { arm: 30, raise: 48, elb: 26, hip: -30, knee: 18 }; for (const n in A) o[n] += (A[n] - o[n]) * a; }   /* a breach: limbs flung out */
  return o;
}
const _inv = new THREE.Matrix4(), _a = new THREE.Vector3();
const BEND = [18.675, 16.56, 9.765].map((v) => v / 45), PITCH = [24.5, 25.2, 20.3].map((v) => v / 70), TWIST = [12.45, 11.04, 6.51].map((v) => v / 30);
const SPINE = ['spine_1', 'spine_2', 'chest'], NECK = ['neck_1', 'neck_2', 'head'];

/** per-creature constants from the manifest: flexion axes and signs, limb lengths */
function rig(c) {
  if (c.ri) return c.ri; const f = c.form, po = f.rom_test.poses, B = c.bones;
  const per = (A, Bn, bone, range) => { const a = po[A][bone], b = po[Bn][bone]; return { ax: a[0], k: (b[1] - a[1]) / range }; };
  const y = (n) => (f.bones[n] ? f.bones[n].position[1] : 1);
  const ri = c.ri = {
    quad: !!QUAD[c.sp], knee: per('Knee A', 'Knee B', 'shin_L', 140), elbow: per('Elbow A', 'Elbow B', 'forearm_L', 120),
    legL: Math.max(0.2, y('hips')), armL: Math.max(0.2, y('upperarm_L')), H: (f.measurements && f.measurements.height) || 2.3,
    swimPose: !!po.Swim, ears: ['x_ear_L', 'x_ear_R'].map((n) => B[n]).filter(Boolean), lure: ['x_lure_1', 'x_lure_2', 'x_lure_3'].map((n) => B[n]).filter(Boolean),
    reset: ['spine_1', 'spine_2', 'chest', 'forearm_L', 'forearm_R', 'hand_L', 'hand_R', 'foot_L', 'foot_R', 'toe_L', 'toe_R'].map((n) => B[n]).filter(Boolean),
  };
  calib(c, ri); return ri;
}
/** measured once per creature, in its rest pose: how far the foot / paw travels forward per unit sin(hip swing) (its stride radius), and its height at rest */
function calib(c, ri) {
  const B = c.bones, ft = B.foot_L || B.shin_L, hd = B.hand_L || B.forearm_L, at = (o) => { c.scene.updateMatrixWorld(true); _inv.copy(c.scene.matrixWorld).invert(); return _a.setFromMatrixPosition(o.matrixWorld).applyMatrix4(_inv).clone(); };
  B.hips.position.y = c.hipY; B.hips.rotation.set(0, 0, 0); const s20 = 2 * Math.sin(20 * D2R);
  try {
    limb(c, ri, 'L', 20, 20, 1); const f1 = at(ft), h1 = at(hd); limb(c, ri, 'L', -20, -20, 1); const f2 = at(ft), h2 = at(hd); limb(c, ri, 'L', 0, 0, 1); const f0 = at(ft), h0 = at(hd);
    ri.legK = clamp(Math.abs(f1.z - f2.z) / s20, 0.2, 3); ri.armK = clamp(Math.abs(h1.z - h2.z) / s20, 0.2, 3); ri.footY0 = f0.y; ri.handY0 = h0.y;
  } catch (e) { ri.legK = ri.legL; ri.armK = ri.armL; ri.footY0 = 0.1; ri.handY0 = 0.1; }
}
/** BEAT: GORMAUL drums its chest, one fist after the other. Angles solved on the bones of its model (tools/ape): the fist on the breast, and swung back out. w: how much of the pose, o: 0 on the breast .. 1 out */
const DRUM = [[85, -60, 70, -108], [30, -26, 58, -88]], _dq = new THREE.Quaternion(), _de = new THREE.Euler();
function drum(ua, fa, sg, w, o) {
  if (!(w > 0.001)) return; w = Math.min(1, w * 1.4); w = w * w * (3 - 2 * w); o = Math.pow(o, 0.7); const a = (k) => DRUM[0][k] + (DRUM[1][k] - DRUM[0][k]) * o;   /* a short blow, a longer swing out */
  ua.quaternion.slerp(_dq.setFromEuler(_de.set(D2R * a(0), sg * D2R * a(1), sg * D2R * a(2))), w); fa.rotation.x += (D2R * a(3) - fa.rotation.x) * w;
}
const flex = (bone, j, deg) => { if (bone) bone.rotation[j.ax] += D2R * j.k * deg; };
/** a limb pose: the pack's setLimb (thigh spread, knee fold, arm clearance) blended out by w toward a plain stride swing (w = 1 walking on the ground:
 *  the stance leg stays straight under the hip and the fore paws of a quadruped are not pushed forward by the hind leg's clearance rule) */
function limb(c, ri, side, hip, arm, w) {
  const B = c.bones, sg = side === 'L' ? 1 : -1, G = c.form.limbGuide || {}; if (B['shin_' + side]) B['shin_' + side].rotation.set(0, 0, 0);   /* WEIGHT: the feet's IK (js/weight.js) turns it on every axis */ c.setLimb(side, hip, ri.quad ? 0 : arm);
  const th = B['thigh_' + side], sh = B['shin_' + side]; if (th) th.rotation.z *= 1 - 0.7 * w; if (sh) sh.rotation.x -= D2R * (G.kneeFold || 0) * sm(5, 71, hip) * w;
  if (ri.quad) { const ua = B['upperarm_' + side]; if (ua) ua.rotation.set(-arm * D2R, 0, sg * D2R * 4, 'XYZ'); }
}

const SKY = [['spine_2', 0.1], ['chest', 0.2], ['neck_1', 0.26], ['neck_2', 0.22], ['head', 0.22]], _j = new THREE.Vector3(), _h2 = new THREE.Vector3(), _ax = new THREE.Vector3(), _q0 = new THREE.Quaternion(), _q1 = new THREE.Quaternion();
/** THE WINNER'S BEAM: back, neck and head bend back together until the open mouth points at the sky (k 0..1), whatever the pose under it. The angle is measured on the posed bones and shared
 *  out, so it holds for every species, form and stance. M.sky: throat point and mouth axis in group space for the beam (js/endings.js SkyBeam) */
function skyPose(c, M, k) {
  const B = c.bones, a = c.side.anchor_mouth, hd = B.head, jb = B.jaw || hd, G = M.group; const o = M.sky || (M.sky = { p: new THREE.Vector3(), d: new THREE.Vector3(0, 1, 0), on: false }); if (!a || !hd) { o.on = false; return; }
  const meas = () => { G.updateMatrixWorld(true); _inv.copy(G.matrixWorld).invert(); _j.setFromMatrixPosition(jb.matrixWorld).applyMatrix4(_inv); _h2.setFromMatrixPosition(a.matrixWorld).applyMatrix4(_inv); return Math.atan2(_h2.y - _j.y, _h2.z - _j.z); };
  for (let pass = 0; pass < 2; pass++) {
    const need = (SKYA - meas()) * k; if (Math.abs(need) < 1e-3) break;
    for (const [n, w] of SKY) { const b = B[n]; if (!b) continue; b.parent.getWorldQuaternion(_q0); G.getWorldQuaternion(_q1); _ax.set(1, 0, 0).applyQuaternion(_q1).applyQuaternion(_q0.invert()); b.quaternion.premultiply(_q1.setFromAxisAngle(_ax, -need * w)); }
    if (k < 0.999) break;
  }
  meas(); o.p.copy(_j).lerp(_h2, 0.45); o.d.copy(_h2).sub(_j); o.d.x = 0; o.d.normalize(); o.on = k > 0.02;
}
const SKYA = 88 * D2R;   /* the mouth's axis over the horizon */
const _qa = new THREE.Quaternion(), _qi = new THREE.Quaternion(), _y = new THREE.Vector3();
/** SWIM: bend the body from side to side along the travelling wave of WAVE (and into a turn, tn: the body lies along the curve it swims). The joints are turned about the vertical of the
 *  scene (whatever their pitch), each by the change of the curve's direction, and the hips are set aside so that the neck stays on the course line: the head is steady, the tail drives.
 *  q: stroke phase, k: its strength, w: how much of it (blend) */
function swimWave(c, ri, W, q, k, w, tn) {
  const B = c.bones, Z = ri.zs || (ri.zs = (() => { const f = c.form.bones, z = (n) => f[n].position[2], T = c.tail.map((b, i) => f[b.name] ? z(b.name) : 0), zt = T[T.length - 1] - (T[T.length - 2] - T[T.length - 1]); return { z0: z('neck_1'), L: z('neck_1') - zt, F: ['hips', 'spine_1', 'spine_2', 'chest', 'neck_1'].map(z), T: [...T, zt] }; })());
  const K = TAU * W.K, bend = 0.55 * tn, uh = (Z.z0 - Z.F[0]) / Z.L, a0 = (W.a - W.b * Math.pow(uh, W.p)) / uh;   /* A(u) = a0 u (1 - u) + b u^p, about a at the hips */
  const x = (z) => { const u = (Z.z0 - z) / Z.L; return (k * (a0 * u * (1 - u) + W.b * Math.pow(u, W.p)) * Math.sin(q - K * u) + 0.5 * bend * u * u * Z.L) * w; };
  const dir = (z1, z2) => Math.atan2(x(z1) - x(z2), z1 - z2);   /* direction of the piece between z1 (ahead) and z2 */
  const turn = (b, a) => { _qi.copy(_qa).invert(); _y.set(0, 1, 0).applyQuaternion(_qi); _qi.setFromAxisAngle(_y, a); b.quaternion.premultiply(_qi); _qa.multiply(b.quaternion); };
  const F = ['hips', 'spine_1', 'spine_2', 'chest']; let d = 0, dh = 0; _qa.identity(); const qh = swimWave.qh || (swimWave.qh = new THREE.Quaternion());
  for (let i = 0; i < 4; i++) { const n = dir(Z.F[i + 1], Z.F[i]); turn(B[F[i]], n - d); d = n; if (!i) { dh = n; qh.copy(_qa); } }
  turn(B.neck_1, -d); B.hips.position.x = x(Z.F[0]);
  _qa.copy(qh); d = dh; for (let i = 0; i < c.tail.length; i++) { const n = dir(Z.T[i], Z.T[i + 1]); turn(c.tail[i], n - d); d = n; }
}

/** pose creature c (mounted in slot S on procedural model M) from the animation state st */
/** MOVEMENT: the fall and the way back up, in a time that fits the size (js/monster.js only says that it lies: downed, prone). S.dn: how far it lies on its side (0..1); S.gf / S.gff: how far hind and
 *  fore legs are folded under it; S.gu: 0..1 through the get-up. The knees give, the body topples like a felled weight and rebounds a little; then it rolls onto its belly, gathers its legs and
 *  heaves itself up (the four-legged ones fore end first, FERROX in two jerks). Visual only: time on the ground, stun and hits are the game's */
function fallRise(S, c, mon, st, dt, R) {
  const met = clamp(R / UNIT.u, 0.7, 40), Tf = clamp(0.36 * Math.sqrt(met / 1.4), 0.3, 0.95), Tg = clamp(0.8 * Math.sqrt(met / 1.4), 0.85, 1.8), d = S.dw || (S.dw = { m: 0, p: 0, u: 0, l: 0 }), g = mon && !mon.stub ? mon : null, known = g && (g.downed > 0 || g.prone > 0);
  const want = known ? g.downed > 0.7 * Tg || g.prone > 0.3 : st.down > 0.55; S.gu = 0; let e = 0, f = 0, ff = 0;
  if (want && d.m !== 1) { d.m = 1; d.p = d.u > 0 ? 0 : d.p; d.l = 0; d.u = 0; } else if (!want && d.m === 1) { d.m = 2; d.u = d.p < 0.6 ? 1 - d.p : 0; }
  if (d.m === 1) {
    if (d.p < 1) { d.p += dt / (g && g.air ? 0.3 : Tf); if (d.p >= 1) { d.p = 1; const w = S.wt; if (w) { const k = 0.5 + 0.5 * w.sf; w.v[0] -= 2.2 * k; w.v[3] += 2.5 * k; w.v[8] += 5 * k; w.v[9] += 14 * k; w.ev = 1; for (let i = 0; i < w.tn; i++) w.tpv[i] += 2.6 * k * (i + 1) / w.tn; for (const q of w.f) q.v.y -= 2.2; }
        if (g && g.game && g.game.fx && !g.air && !g.inWater && Tf > 0.45 && c.scene.parent.visible && !(g.game.world && g.game.world.mode === 'space')) { const a = g.yaw, sd = st.downSide || 1; g.game.fx.dust(g.x - Math.sin(a) * R - Math.cos(a) * sd * 0.8 * R, g.y + 0.1 * R, g.z - Math.cos(a) * R + Math.sin(a) * sd * 0.8 * R, Math.min(R * 0.9, 30 * UNIT.u), 5, 0xa89e8c); g.game.sfx('thud', g.x, g.z, 0.7, R); } } }
    else d.l += dt; const p = d.p; e = p < 1 ? Math.pow(sm(0.1, 1, p) * 0.35 + 0.65 * p * p, 1.25) : 1 - 0.07 * Math.exp(-5 * d.l) * Math.abs(Math.sin(d.l * 11 * Math.sqrt(1.4 / Math.max(1.4, met)))); f = 0.75 * sm(0, 0.55, p) * (1 - e); ff = f; }
  else if (d.m === 2) {
    d.u += dt / Tg * (g && !(g.stun > 0) && (g.in.x || g.in.z) ? 1.4 : 1); if (d.u >= 1) { d.m = 0; d.u = d.p = 0; } else { let u = d.u; if (c.sp === 'ferrox') u = u < 0.5 ? 0.5 * sm(0, 0.88, u * 2) : 0.5 + 0.5 * sm(0.08, 0.95, u * 2 - 1);
      if (d.u - dt / Tg < 0.88 && d.u >= 0.88 && S.wt) { S.wt.v[4] += 2.4 * S.wt.sf; S.wt.v[5] -= 1.6 * S.wt.sf; }   /* it shakes its head clear */
      S.gu = u; const q = QUAD[c.sp]; e = 1 - sm(0, 0.46, u); f = sm(0, 0.3, u) * (1 - sm(q ? 0.6 : 0.5, 1, u)); ff = q ? sm(0, 0.3, u) * (1 - sm(0.42, 0.74, u)) : f; } }
  if (e < 0.001) e = 0; S.dn = e; S.gf = f; S.gff = ff; return e;
}

/** MOVEMENT: the course of a roar, whatever its length: it draws breath (o.a: the body goes down and back, the head low), throws the head up (o.k 0..1), sweeps it slowly from side to side and shakes with
 *  the voice (o.w: the sweep -1..1, o.t its clock), and comes down again. A giant takes longer over each part. st.roar (js/monster.js) only says on or off */
function roarArc(S, st, dt) {
  const o = S.rr || (S.rr = { t: 9, k: 0, a: 0, w: 0, on: false }), on = (st.roar || 0) > 0.25, sf = S.wt ? S.wt.sf : 1, sl = 0.45 + 0.55 * sf, Ta = 0.2 / sl;
  if (on && !o.on && o.k < 0.4) o.t = 0; o.on = on; o.t += dt; const u = o.t / Ta, go = on && u > 0.75 ? 1 : 0;
  o.a = on ? sm(0, 0.6, u) * (1 - sm(0.8, 1.9, u)) : o.a * Math.exp(-9 * dt); o.k = damp(o.k, go, go ? 7.2 * sl : 4 + 5 * sl /* down again soon: what bites at it aims at where it stands */, dt); if (o.k < 0.002 && !go) o.k = 0; o.w = Math.sin(Math.max(0, o.t - Ta) * 3.4 * sl); return o.k;
}

export function poseKaiju(S, c, M, st, dt) {
  dt = Math.max(dt || 0, 1e-4); const B = c.bones, p = M.parts, ri = rig(c), quad = ri.quad, sp = c.sp, mon = S.mon, t = st.t || 0;
  // ---------------- inputs
  const mv = mon && mon.mv && S.mvK > 0 ? mon.mv : null, swp = mon && mon.sw && mon.alive ? mon.sw : null, amp = swp && swp.kind !== 'torso' ? 0 : clamp(st.speedN || 0, 0, 1.2) /* MOVES: a sweep has its own steps (js/weight.js) */, roar = roarArc(S, st, dt), ra = S.rr.a, rw = S.rr.w * roar, breath = st.breath || 0, eat = st.eat || 0, hit = clamp(st.hit || 0, 0, 1), wind = st.wind || 0;
  const crouch = Math.max(st.crouch || 0, 0.75 * ra), heavy = st.heavy || 0, hurt = clamp(st.hurt || 0, 0, 1), e = fallRise(S, c, mon, st, dt, Math.max(1e-6, M.group.scale.x)), up = 1 - e, gf = S.gf, gff = S.gff, rise = S.gu > 0 ? Math.sin(Math.PI * sm(0.35, 1, S.gu)) : 0, sd = st.downSide || 1;
  const hv = clamp((hurt - 0.22) / 0.6, 0, 1), idle = 1 - clamp(amp * 2, 0, 1), swipe = st.swipe || 0, eg = st.eg || null, lean = st.turn || 0;
  const sw = mon && mon.swim, swimOn = sw && (sw.on || sw.lunging || sw.br) && !(mon.downed > 0) ? 1 : 0, lunge = sw && sw.lunging ? 1 : 0; S.sw = damp(S.sw || 0, swimOn, 4, dt); S.lg = damp(S.lg || 0, lunge, 8, dt);
  /* SWIM (js/swim.js Swimmer.animTick, st.sw): the stroke phase, speed, depth, climb, turn; upright treading for a cut-scene (rear); a breach in the air (swAir) */
  const SA = st.sw || null, upr = SA ? SA.rear * S.sw : 0, swAir = SA ? SA.air * S.sw : 0, air = S.air = (st.air || 0) * (1 - S.sw) * (mon && mon.alive && !mon.swallowed && !mon.stub && mon.groundY !== undefined ? sm(0.06, 0.32, (mon.y - mon.groundY) / Math.max(1e-6, mon.R)) : 1);   /* WEIGHT: stepping off a kerb is a step, not a jump; the legs reach for the ground before a landing */
  const swim = S.sw * up * (1 - upr), tread = upr * up, wade = mon ? clamp(mon.wading || 0, 0, 1) * (1 - S.sw) : 0, sq = SA ? SA.ph : 0, swK = SA ? 0.35 + 0.65 * clamp(SA.v / 1.0, 0, 1.3) + 0.35 * (SA.burst || 0) : 0, swD = SA ? sm(0.1, 0.9, SA.dive) : 0, ag = amp * (1 - swim);   /* ag: the walk's body motion (hip roll, bob, lean), none in the water */
  const nk = mon ? (mon.nukeT > 0 ? clamp(1 - mon.nukeT / (mon.nukeDur || 3), 0, 1) : 0) : 0, fire = mon && mon.nukeFire > 0 ? clamp(mon.nukeFire / 0.4, 0, 1) : 0;
  S.nk = damp(S.nk || 0, nk, 6, dt); S.fire = damp(S.fire || 0, fire, 12, dt); const dash = mon && (mon.dashT > 0) ? 1 : 0; S.dash = damp(S.dash || 0, dash, 8, dt);
  S.sky = damp(S.sky || 0, mon && mon.sky ? 1 : 0, 4.5, dt); const sky = S.sky > 0.002 ? S.sky * up : 0;   /* the winner's beam: head thrown all the way back (skyPose) */
  const flail = air > 0.5 && amp > 1.1 && (st.stride || 0) > 9;   /* eatfx.swallowTick: a victim kicking in the jaws */

  { const w = quad && !(e > 0.1) && !swimOn ? (swp ? 1 : sp === 'gormaul' && mv ? 0.9 * S.mvK : 0) : 0; S.gs = damp(S.gs || 0, w, 9 / (1 + 0.012 * Math.max(0, (mon && mon.R || 1) / UNIT.u)), dt); if (S.gs < 0.004) S.gs = 0; if (w > 0) S.gsw = !!swp; }   /* MOVES: the two that walk on four legs rise on their hind legs for a sweep, GORMAUL for a beam too */
  // ---------------- gait phase from the real ground speed (model units = R per second)
  const g = M.group, R = Math.max(1e-5, g.scale.x); let v = 0;
  if (S.px !== undefined && S.pR > 0) { const d = Math.hypot(g.position.x - S.px, g.position.z - S.pz) / R; if (d < 2.5 && Math.abs(R / S.pR - 1) < 0.2) v = d / dt; }
  S.px = g.position.x; S.pz = g.position.z; S.pR = R;
  if (mon && !mon.stub && mon.vx !== undefined) { const vc = Math.hypot(mon.vx, mon.vz) / R; if (vc > 0.01) v = vc; }   /* a Monster: its walking speed (Monster.update itself surges and slows the body with the stride: the measured speed would feed back) */
  let vt = 0; const yw = g.rotation.y; if (S.yw !== undefined && dt > 0) { let dy = yw - S.yw; dy -= Math.round(dy / TAU) * TAU; vt = swp && swp.kind !== 'torso' ? 0 : Math.min(4, Math.abs(dy) / dt * ((S.shift || 0) * (1 - 0.6 * heavy) + 0.6 * ri.legL)); } S.yw = yw;   /* turning on the spot: the hips swing round the body's centre (ahead of them, see Slot.shift), so the legs step */
  S.vt = damp(S.vt || 0, vt * up * (1 - swim), 6, dt); v = Math.hypot(v, S.vt);
  S.v = damp(S.v || 0, v, 8, dt);
  // cadence: the procedural stride rate (Monster.update a.stride: about 1.4 R per step for a heavy body, slowing as it grows) is the slow, heavy walk
  // that sells the size; a light body may step up to twice as often where its feet would otherwise skate far. The stance (a share duty of the cycle,
  // in which the planted foot sweeps back at the body's speed: linear for a light body, sinusoidal for a heavy one, whose body Monster.update slows as
  // a foot lands at st.phase = 0, pi) covers the ground with a long stride (up to Acap of hip swing) and a slow swing; past that the foot slips a little.
  const duty0 = 0.6 - 0.1 * heavy, Amax = (quad ? 24 : 30) * (1 - 0.12 * heavy), Acap = quad ? 42 : 46, reach = (a) => 2 * ri.legK * Math.sin(a * D2R);
  let A = Amax * clamp(Math.max(amp, S.vt * 0.8), 0, 1) * up * (1 - gf) * (1 - air) * (1 - swim);
  let base = st.stride > 0 ? st.stride : 0; let duty = duty0;
  if (S.vt > 0.05 && real(mon)) base = Math.max(base, Math.min(1.1 * S.vt / (1.5 - 1.06 * heavy), clamp(mon.speed() / (R * (1.5 - 1.06 * heavy)), 1.4, 7.5 - 4.2 * heavy)));   /* MOVEMENT: a turn is stepped as quickly as the walk steps at full pace, never quicker */
  let rate = base;
  if (S.v > 0 && A > 1) { const lock = TAU * duty0 * S.v / reach(Acap); rate = base > 0 ? clamp(lock, base, base * (2 - clamp(heavy, 0, 1))) : lock; if (!swimOn) duty = clamp(1.12 * rate * reach(Acap) / (TAU * S.v), Math.min(duty0, 0.27 + 0.8 * heavy), duty0); /* MOVEMENT: a body too quick for its legs runs: the foot stays on the ground only as long as the leg can follow it, and the body flies between two steps. The step rate is untouched */ A = Math.max(A, Math.min(Acap, Math.asin(clamp(TAU * duty * S.v / Math.max(rate, 1e-3) / (2 * ri.legK), 0, 0.99)) / D2R)); }
  duty = S.duty = damp(S.duty || duty0, duty, 9, dt); const run = S.run = (1 - sm(0.4, 0.5, duty)) * up * (1 - air) * (1 - swim);
  S.cad = rate;   /* tests: the cadence in rad/s (two steps per cycle) */
  if (swim > 0.01) rate = rate * (1 - swim) + swim * (2.2 + 2.4 * clamp(S.v, 0, 2));
  if (flail) rate = 2.6 * TAU;
  rate = Math.min(rate, 2.6 * TAU * 1.2); S.ph = (S.ph === undefined ? st.phase || 0 : S.ph) + rate * (st.rev || 1) * dt; if (S.ph > 1e4) S.ph -= 2 * TAU * 1000; st.phase = S.ph;
  const ph = S.ph;
  /** leg wave at phase q: x = +1 (forward) .. -1 (back); lift 0..1 in the swing */
  const wave = (q) => { const u = (((q / TAU) % 1) + 1) % 1; if (u < duty) { const k = u / duty; return [(1 - 2 * k) * (1 - heavy) + Math.cos(Math.PI * k) * heavy, 0]; } const w = (u - duty) / (1 - duty); return [-Math.cos(Math.PI * w), Math.sin(Math.PI * w)]; };

  // ---------------- base: clear the bones this module adds to
  for (const b of ri.reset) b.rotation.set(0, 0, 0);
  if (ri.swimPose) c.setSwim(swim);

  // ---------------- legs and arms
  const sA = Math.sin(ph), cA = Math.cos(ph), lg = S.lg * up;
  const Af = quad ? Math.asin(clamp(ri.legK * Math.sin(A * D2R) / ri.armK, 0, 0.9)) / D2R : 0;   /* the fore paws cover the same ground as the hind feet */
  for (let i = 0; i < 2; i++) {
    const side = i ? 'R' : 'L', sg = i ? -1 : 1, off = i ? Math.PI : 0, [s, sw1] = wave(ph + off);
    // hind legs
    let hip = A * s + crouch * 25 + air * 38 - 10 * hv * up * (i ? 0 : 1) * amp;
    let knee = (30 + 40 * run) * amp * sw1 * up * (1 - swim) + crouch * 40 + air * 62 + (i ? 0 : 10 * hv * up);
    let sP = null; if (swim > 0.01 || tread > 0.01) { sP = swimLimb(sp, quad, i, sq, swK, swD, swAir, SA ? SA.turn : 0, SA ? SA.brake || 0 : 0); const trd = sp === 'ferrox' ? 0 : tread; hip = hip * (1 - swim) + swim * sP.hip + trd * (18 + 16 * Math.sin(sq + off)); knee += swim * sP.knee + trd * (35 + 20 * Math.max(0, Math.cos(sq + off))); }
    if (flail) { hip = 30 * Math.sin(ph + off) + 20; knee = 40 + 35 * sw1; }
    // fore limbs: arms (bipeds) or front legs (quadrupeds)
    let arm, raise = 0, elb = 0;
    if (quad) {
      const [fs, fw] = wave(ph + off + Math.PI);
      arm = Af * fs * up * (1 - swim) + air * 30; elb = 38 * amp * fw * up * (1 - swim) + air * 40 + crouch * 15;
      if (sP) { arm = arm * (1 - swim) + swim * sP.arm + tread * (30 + 14 * Math.sin(sq + off)); elb += swim * sP.elb + tread * 30; raise += swim * sP.raise; }
    } else {
      arm = -0.6 * A * s * (1 - 0.6 * roar) + air * 45 + breath * 10 - 25 * S.dash * up;
      raise = 8 + air * 25 + 12 * idle * Math.sin(t * 1.6 + i) * 0.15; elb = 18 + 25 * Math.max(0, s) * ag + 15 * S.dash;
      if (sP) { arm = arm * (1 - swim) + swim * sP.arm + tread * (22 + 12 * Math.sin(sq + off)); raise += swim * sP.raise + tread * 28; elb += swim * sP.elb + tread * 35; }
    }
    const lk = sp === 'ferrox' ? 1 - swim : 1;   /* SWIM: FERROX's arms and legs are locked to the plates between them (js/ferrox_hull.js): no gesture moves them; it strikes with its whole body (Swimmer.animTick rolls it) */
    // roar: bipeds fling the arms up and wide; GORMAUL rears and drums its chest; SKRITCH paws the air a little
    if (roar > 0.001) {
      if (!quad) { arm += roar * 55 * lk; raise += roar * 45 * lk; elb += roar * 35 * lk; }
      else if (sp === 'gormaul') hip -= roar * 22;   /* its arms: BEAT, below */
      else { arm += roar * 25; elb += roar * 30; hip -= roar * 10; }
    }
    if (S.gs > 0) { const g = S.gs, go = sp === 'gormaul', f = mv ? mv.inh : 0, dr = f * Math.sin(t * 15 + i * 2.6); hip -= g * (go ? 26 : 22); knee += g * 14; if (S.gsw) { arm += g * ((go ? 34 : 30) - arm); raise += g * ((go ? 78 : 24) - raise); elb += g * ((go ? 16 : 55) - elb); } else { arm += g * (-14 + 66 * f + 10 * dr - arm); raise += g * (64 - 50 * f - raise); elb += g * (38 + 56 * f + 16 * dr - elb); } }   /* arms wide for the blow; it beats its chest as it draws breath, then holds them out against the push */
    // atomic breath: arms out and back while it charges, braced on the shot
    if (S.nk > 0.001 || S.fire > 0.001) { const k = Math.max(S.nk, S.fire) * lk; if (!quad) { arm -= 30 * k; raise += 35 * k; elb += 20 * k; } hip += 12 * k; knee += 22 * k; if (quad) { elb += 18 * k; } }
    // wind-up and swipe (one arm)
    if (wind > 0.01) { arm += (quad ? 10 * wind : -20 * wind) * lk; raise += 15 * wind * lk; }
    const sws = (st.swipeSide || 1) === sg ? swipe * lk : 0;
    if (sws > 0.01) { const u = st.swipeU || 0; arm = arm * (1 - sws) + sws * (-29 + 85 * u); raise = raise * (1 - sws) + sws * 75; elb = elb * (1 - sws) + sws * 10; }
    // the surfacing lunge: reach out
    if (lg > 0.01 && lk > 0.5) { arm = arm * (1 - lg) + lg * 70; raise += lg * 20; elb = elb * (1 - lg); }
    // injury: the left arm hangs
    if (hv > 0) { arm -= 12 * hv * up * (i ? 0.4 : 1) * lk; elb += 10 * hv * up * lk; }
    // knocked down: curled up on the ground
    let thz = 0; if (e > 0.001) { const L = sg === sd ? LIE[sp].t : LIE[sp].b, tw = Math.sin(t * 2.1 + i * 2) * 2 * Math.sin(t * 0.77); hip = hip * up + e * (L[3] + tw); knee = knee * up + e * L[4]; arm = arm * up + e * (L[0] + tw); raise = raise * up + e * L[1]; elb = elb * up + e * L[2]; thz = e * L[5]; }
    if (gf > 0.001 || gff > 0.001) { const g = gf * up; hip += g * (quad ? 66 : 72); knee += g * (quad ? 100 : 112); if (quad) { arm += gff * up * 34; elb += gff * up * 78; } else { arm += g * 26 + rise * 14; raise += rise * 20; elb += rise * 20; } }   /* MOVEMENT: legs gathered under the body, going down and coming up */
    limb(c, ri, side, hip, arm, up * (1 - air) * (1 - swim));
    if (sP && sp !== 'ferrox') { const h = B['thigh_' + side]; if (h) { h.rotation.x += (-D2R * hip - h.rotation.x) * swim; h.rotation.z += ((sp === 'deepmaw' ? (i ? 1 : -1) * 0.34 : h.rotation.z * 0.25) - h.rotation.z) * swim; } }   /* SWIM: the legs trail behind the body (the pack's setLimb stops at -40) */
    if (!quad && sP && B['upperarm_' + side]) { const u = B['upperarm_' + side]; u.rotation.x += (-D2R * arm - u.rotation.x) * swim; }   /* a swimmer's arm as asked: the pack's setLimb stops at 90 (the reach over the head) and keeps the arms clear of a raised thigh (a lying swimmer's legs) */
    const th = B['thigh_' + side], sh = B['shin_' + side], ua = B['upperarm_' + side], fa = B['forearm_' + side], hd = B['hand_' + side], ft = B['foot_' + side];
    if (thz) th.rotation.z += sg * D2R * thz;
    flex(sh, ri.knee, knee); if (ua) ua.rotation.z += sg * D2R * raise; flex(fa, ri.elbow, elb);
    if (sp === 'gormaul' && ua && fa) drum(ua, fa, sg, Math.max(roar, S.gs > 0 && !S.gsw && mv ? S.gs * mv.inh : 0) * up, 0.5 + 0.5 * Math.sin(t * 13 / (1 + 0.012 * Math.max(0, (mon && mon.R || 1) / UNIT.u)) + i * Math.PI));
    if (sp === 'gormaul' && B['x_finger_1_' + side]) { const o = clamp(Math.max(air, 0.8 * swim, S.gsw ? S.gs : 0, 0.35 * Math.max(0, s) * ag, 0.5 * e) * (1 - Math.min(1, 1.4 * roar)), 0, 1);   /* the fingers open for a blow, a jump, a stroke and as a hand leaves the ground; a fist otherwise */
      B['x_finger_1_' + side].rotation.x = -D2R * 58 * o; B['x_finger_2_' + side].rotation.x = -D2R * 66 * o; B['x_thumb_' + side].rotation.z = -sg * D2R * 24 * o; }
    if (ft) ft.rotation.x = -(th.rotation.x + sh.rotation.x) * (0.85 * up * (1 - swim)) + swim * (sp === 'ferrox' ? 0.6 : 0.75);   /* the sole stays level with the ground; a swimmer points its feet */
    if (hd && quad) hd.rotation.x = -(ua.rotation.x + fa.rotation.x) * 0.8 * up * (1 - swim) * (sp === 'gormaul' ? 1 - Math.min(1, 1.4 * Math.max(roar, S.gs || 0)) : 1);   /* the paw / knuckles stay flat */
  }

  if (sp === 'ferrox') ferroxSwim(B, swim);
  if (quad && roar > 0.001) for (const n of ['foot_L', 'foot_R']) if (B[n]) B[n].rotation.x += D2R * roar * (sp === 'gormaul' ? 24 : 12) * up * (1 - swim);   /* rearing, its soles stay on the ground */

  const CR = CARRY[sp], cg = ag * up * (1 - 0.5 * air) * (1 - gf), cph = Math.cos(ph) * cg, sph = Math.sin(ph) * cg;   /* cph: +1 as the left foot lands ahead; sph: +1 as the body stands on it */
  // ---------------- hips: stride drop and roll, crouch, breathing, rearing
  const hy = c.hipY, imp = Math.pow(Math.max(0, Math.cos(2 * ph)), 3) * ag * heavy;
  const rear = quad ? Math.max(roar * (sp === 'gormaul' ? 24 : 12), S.gs * (sp === 'gormaul' ? 28 : 24)) * up : 0;
  B.hips.position.x = 0; B.hips.position.y = hy * (1 - 0.2 * crouch - 0.06 * Math.max(S.nk, S.fire)) - 0.04 * hv * up + (quad ? 0 : 0.02 * air);
  B.hips.rotation.set(D2R * (2.5 * ag - rear + 4 * S.dash), -D2R * CR.py * cph, sA * 0.05 * ag * (1 + 1.6 * heavy) + (hv * 0.04 + hv * ag * 0.08 * Math.max(0, sA)) * up);
  // ground contact: the lower foot rests on the ground (the stride, crouch and roar poses move the body, not the planted foot)
  const gnd = up * (1 - air) * (1 - swim); if (gnd > 0.01 && B.foot_L && B.foot_R) {
    c.scene.updateMatrixWorld(true); _inv.copy(c.scene.matrixWorld).invert();
    const yl = _a.setFromMatrixPosition(B.foot_L.matrixWorld).applyMatrix4(_inv).y, yr = _a.setFromMatrixPosition(B.foot_R.matrixWorld).applyMatrix4(_inv).y;
    let gy = clamp(ri.footY0 - Math.min(yl, yr), -0.5 * hy, 0.5 * hy);
    if (gy < 0 && S.lod < 2 && real(mon)) gy *= 1 - 0.7 * clamp(ag * 1.5, 0, 1) * (1 - crouch);   /* MOVEMENT: a walking body keeps its height: the legs reach for the ground (feet: js/weight.js), it does not sink until a straight leg touches */
    if (run > 0.001) {   /* MOVEMENT: in a run the body does not sink onto the lower foot: it rides at the height of the standing leg and flies in an arc from step to step (free fall over the time both feet are off) */
      const u = fr(ph) % 0.5, fl = u > duty && duty < 0.49 ? (u - duty) / (0.5 - duty) : 0, T = (0.5 - duty) * TAU / Math.max(1, rate), h = Math.min(0.13, 9.8 * UNIT.u * T * T / (8 * R)); if (S.hgv === undefined || !(S.run0 > 0.001)) S.hgv = gy; if (!fl) S.hgv = damp(S.hgv, gy, 14, dt); gy += (S.hgv + 4 * h * fl * (1 - fl) - gy) * run; }
    S.run0 = run; B.hips.position.y += gy * gnd;
  }
  B.hips.position.y += -imp * 0.075 + Math.sin(t * 1.4) * 0.012 * idle;   /* the weight landing on a heavy step, breathing */

  // ---------------- spine: lean, roar arch, flinch, twist into the turn, breathing; a swimmer undulates
  let bend = (14 * ra + 4 * ag + 7 * run + 6 * breath + 8 * hv - 14 * roar * (quad ? 0.3 : 1) - 12 * wind + 10 * S.dash + 8 * S.fire - 6 * S.nk - 10 * hit) * up + e * 10 + rise * (quad ? 5 : 15) + (quad && (roar || S.gs) ? rear * 0.2 : 0);
  if (sp === 'ferrox') bend *= 1 - 0.9 * swim;   /* the spine is braced by the plates */
  if (sp === 'gormaul') bend += 9 * swim * swD;   /* its trunk stands steeper than the others': dived it stretches out */
  if (eg) bend += 5 * (eg.lunge || 0) * Math.max(0, eg.dip || 0) - 3 * (eg.toss || 0);
  const twist = (lean * 14 + 13 * rw) * up + (CR.py + CR.cy) * cph + swim * Math.cos(sq) * (sp === 'gormaul' ? -9 * swK * (1 - swD) : 0), roll = hit * Math.sin(t * 38) * 6 * up + Math.sin(t * 1.5) * 0.6 * idle + (sp === 'gormaul' ? 5 * ag * up * (1 - swim) * Math.cos(ph) : 0) /* the shoulders sink over the planted fist */ + sd * e * LIE[sp].sb + CR.lat * sph;
  for (let i = 0; i < 3; i++) { const b = B[SPINE[i]]; if (!b) continue; if (ri.swimPose) continue; b.rotation.set(D2R * bend * BEND[i], D2R * twist * TWIST[i], D2R * (roll * BEND[i] + (sp === 'gormaul' ? swim * (1 - swD) * 7 * swK * Math.cos(sq) * BEND[i] : 0)), 'XYZ'); }   /* GORMAUL rolls its shoulders into the reaching arm */

  // ---------------- charge (atomic breath and heat ray) and injury
  const nAll = S.nk > 0.001 ? S.nk : 0, chg = mon ? (mon.nukeFire > 0 ? 1 : mon.breathOn ? 0.35 : nAll) : 0; S.chg = damp(S.chg || 0, chg, chg > (S.chg || 0) ? 10 : 3, dt); c.setCharge(S.chg);
  if (Math.abs(hurt - S.dmg) > 0.01 || S.dmg < 0) { S.dmg = hurt; c.setDamage(Math.min(0.16, 0.2 * hurt));   /* FIGHT: the second skin of the pack (all of the hide raw below half health) looked painted on: real wounds show the damage now (js/body.js, js/bitemarks.js), this only adds scrapes */ }

  // ---------------- jaw (the procedural bite / roar / eat / breath / hang) and head aim
  let jaw = clamp(p.jaw.rotation.x * 57.29578 * 1.15, 0, 75) + 40 * S.fire + 45 * lg + 60 * sky;
  if (mv) jaw = Math.max(jaw * (1 - 0.5 * S.mvK), S.mvK * (14 * mv.inh + 60 * mv.f + 6 * mv.kick)); if (swp) jaw = Math.max(jaw, swp.ph === 1 ? 34 : 14);   /* MOVES: a crack while it draws breath, wide open while it burns */
  if (S.rr.t < 30 && (roar > 0 || ra > 0.01)) jaw = jaw * (1 - 0.65 * ra) * (st.roar > roar ? 0.25 + 0.75 * roar : 1) + roar * 2.5 * Math.sin(t * 41 * (0.45 + 0.55 * (S.wt ? S.wt.sf : 1)));
  c.setJaw(clamp(jaw, 0, 75)); c.setTurn(clamp(p.head.rotation.y * 57.29578 * 1.1 * up + 15 * rw * up, -60, 60));
  // spine for the species whose setTurn drives the whole chain (DEEPMAW): add the lean on top
  if (ri.swimPose) for (let i = 0; i < 3; i++) { const b = B[SPINE[i]]; if (b) { b.rotateX(D2R * bend * BEND[i] * (1 - 0.7 * swim)); b.rotateZ(D2R * roll * BEND[i]); if (!swim) b.rotateY(D2R * twist * TWIST[i]); } }
  // neck and head pitch (+ = down): roar rears the head back, eating dips and tosses it, the heat ray levels it, a swimmer looks ahead
  let pitch = (22 * ra - 18 * roar + 9 * Math.abs(S.rr.w) * roar + 1.1 * roar * Math.sin(t * 47 * (0.45 + 0.55 * (S.wt ? S.wt.sf : 1)))) * up - 10 * wind + 6 * eat + 4 * breath + 14 * hv * up + 18 * S.fire - 22 * S.nk - 4 * hit + e * 12 - 34 * (S.gu > 0 ? bell(S.gu, 0, 0.55) : 0) + 12 * rise;   /* the head comes up first, then swings down as the body heaves */
  if (eg) pitch += 57.29578 * (1 - 0.5 * swim * (1 - swD)) /* afloat it feeds without throwing the head about */ * ((eg.lunge || 0) * (eg.dip || 0) * 0.5 - 0.3 * (eg.lift || 0) - 0.45 * (eg.toss || 0));
  const NU = NECKUP[sp], fl = NU && SA ? swim * (1 - swD) * (1 - swAir) : 0;   /* fl: afloat */
  if (sw && swim > 0.01) pitch -= (swim - fl) * ((sw.pitch || 0) * (ri.swimPose ? 0.4 : 0.9) + (sw.lie || 0) * 0.7) * 57.29578;
  if (SA && swim > 0.01) pitch -= swim * ((HEADUP[sp] || 0) + 10 * clamp(SA.climb, -1, 1) * (1 - fl));   /* FERROX, lying level, looks ahead; the head leads a climb / a dive */
  pitch -= lg * 25; if (quad && (roar || S.gs)) pitch += rear * 0.6;
  for (let i = 0; i < 3; i++) { const b = B[NECK[i]]; if (b) b.rotateX(D2R * pitch * PITCH[i] * 1.2); }
  if (fl > 0.001) {   /* SWIM, afloat: the neck up, the head level over the water whatever the body's pitch under it (gp: the whole model's pitch, js/swim.js) */
    const gp = ((sw.pitch || 0) + (sw.wp || 0) * 0.6) * 57.29578, up1 = NU.n + 14 * (SA.fire || 0), back = up1 - gp + NU.h - 10 * (SA.fire || 0);
    if (B.neck_1) B.neck_1.rotateX(-D2R * up1 * fl); if (B.neck_2) B.neck_2.rotateX(D2R * back * 0.45 * fl); if (B.head) B.head.rotateX(D2R * back * 0.55 * fl);
  }
  if (cg > 0.01) { const hy2 = -D2R * CR.hs * CR.cy * cph, nd = D2R * CR.nod * Math.cos(2 * ph - 0.7) * cg; if (B.neck_1) { B.neck_1.rotateY(0.5 * hy2); B.neck_1.rotateX(0.6 * nd); } if (B.head) { B.head.rotateY(0.5 * hy2); B.head.rotateX(-0.25 * nd); } if (B.chest && CR.sr) B.chest.rotateZ(D2R * CR.sr * (quad ? 1 : -1) * sph); if (B.neck_1 && CR.sr) B.neck_1.rotateZ(-0.8 * D2R * (CR.sr * (quad ? 1 : -1) + CR.lat) * sph); }
  if (eg && eg.shY) { const b = B.head; if (b) b.rotateZ(eg.shY * 1.4); }
  if (e > 0.001 && B.head) B.head.rotateZ(-sd * 0.25 * e);

  // ---------------- tail: sway, lag into turns, stride swing; whip on a roar, drive when swimming, limp when down
  const tl = c.tail, n = tl.length;
  for (let i = 0; i < n; i++) {
    const b = tl[i], u = i / Math.max(1, n - 1);
    let yaw = Math.sin(t * 1.9 - i * 0.6 + ph * 0.25) * (0.04 + amp * 0.07) + lean * 0.08 * (1 + u) * swim /* on land the tail drags behind a turn (js/weight.js) */ + Math.sin(ph - i * 0.55) * 0.05 * amp - 0.055 * rw * up;
    let lift = Math.sin(t * 1.3 - i * 0.5) * 0.02 - 0.05 * hv * up;
    if (i === 0) yaw += st.tailSwing || 0;
    if (roar > 0.01 && sp === 'skritch') yaw += Math.sin(t * 9 - i * 0.8) * 0.1 * roar * u * 2;
    if (swim > 0.01) { const Wv = WAVE[sp]; yaw *= 1 - swim; if (Wv) lift = lift * (1 - swim) + swim * ((i ? Wv.l1 : Wv.l0 - (sw.pitch || 0) * fl / swim) * (1 - 0.85 * swD) - (i < 4 ? 0.13 * swD * clamp(sw.pitch || 0, 0, 1) : 0) /* nose down: the tail trails along the path */ - swAir * 0.05 * u); }   /* SWIM: the tail is carried up toward the surface; its strokes: swimWave, below */
    if (flail) yaw += Math.sin(t * 12 - i) * 0.25;
    if (e > 0.001) { yaw = yaw * up + e * sd * 0.12; lift = lift * up + e * 0.01; }
    b.rotation.set(lift, yaw, 0);
  }
  if (swim > 0.01 && SA && WAVE[sp]) swimWave(c, ri, WAVE[sp], sq, swK * (1 - 0.6 * swAir), swim, SA.turn * (1 - swAir));   /* DEEPMAW and SKRITCH: the whole body swims, from the shoulders to the tail tip */
  S.tailY = 0.85 * D2R * CR.py * cph;   /* the tail does not follow the pelvis: it is the counterweight (js/weight.js adds it after its springs) */
  // ---------------- species extras: the lure sways (DEEPMAW), the ears flick and pin back (SKRITCH)
  if (ri.lure.length) { const b = ri.lure[0]; b.rotation.x += (Math.sin(t * 1.7) * 0.1 + roar * 0.35 - amp * 0.05) * up; b.rotation.z = Math.sin(t * 1.1) * 0.08; if (ri.lure[1]) ri.lure[1].rotation.x += Math.sin(t * 2.3 + 1) * 0.08; }
  for (let i = 0; i < ri.ears.length; i++) { const b = ri.ears[i], s = i ? -1 : 1, fl = Math.pow(Math.max(0, Math.sin(t * 0.83 + i * 2)), 28); b.rotation.set(-amp * 0.22 - roar * 0.45 + fl * 0.3, 0, -s * (fl * 0.22 + roar * 0.25)); }

  if (sky > 0 || (M.sky && M.sky.on)) skyPose(c, M, sky);

  // ---------------- face: blink, eyes shut when down, snarl, squint, brow, nostrils, the eat flick of the tongue and the gulp
  const bl = M.blink > 0 ? Math.sin(Math.min(1, M.blink) * Math.PI) : 0, shut = Math.max(bl, e, 0.5 * hv * (0.5 + 0.5 * Math.sin(t * 0.7)));
  c.morph('blink_L', shut); c.morph('blink_R', shut);
  c.morph('snarl_L', Math.max(roar, 0.6 * wind)); c.morph('snarl_R', Math.max(roar, 0.6 * wind)); c.morph('lip_upper_up', 0.5 * roar);
  c.morph('squint', Math.max(hit, 0.5 * wind, 0.6 * S.nk)); c.morph('brow_angry', Math.max(wind, roar, S.nk)); c.morph('nostril_flare', Math.max(roar, breath, S.nk) * 0.8);
  c.morph('mouth_wide', Math.max(0.6 * roar, 0.5 * S.fire)); c.morph('mouth_funnel', 0.5 * breath * (1 - roar));
  const op = eg ? eg.open || 0 : 0, tongue = eg ? sm(0.55, 0.95, op) * clamp((eg.lunge || 0) * 1.5, 0, 1) * (1 - (eg.hold || 0)) : 0; c.morph('tongue_out', tongue * (jaw > 40 ? 1 : jaw / 40));
  // gulp: the swallow runs down the throat (gulp_1, _2, _3 with overlap), cheeks puffed, started when the eat record says the prey goes down
  const thr = eg ? eg.thr || 0 : 0; if (thr > 0.2 && !(S.gulpT >= 0)) S.gulpT = 0; if (S.gulpT >= 0) { S.gulpT += dt; if (S.gulpT > 0.75) S.gulpT = thr > 0.2 ? 0.75 : -1; }
  const gT = S.gulpT >= 0 ? S.gulpT / 0.75 : -1, bump = (a, b) => (gT <= a || gT >= b ? 0 : Math.sin(Math.PI * (gT - a) / (b - a)));
  c.morph('gulp_1', bump(0, 0.5)); c.morph('gulp_2', bump(0.25, 0.75)); c.morph('gulp_3', bump(0.5, 1)); c.morph('cheek_puff', Math.max(bump(0, 0.45) * 0.8, 0.4 * (eg ? eg.hold || 0 : 0)));
  if (sp === 'ferrox') c.tick(t);

  // ---------------- the whole body: knocked down (rolled onto its side about the hips), lifted in water when it is short, the evolve pulse
  const rz = sd * 1.42 * e, hipLie = LIE[sp].h, lift = wade * Math.max(0, 0.6 * (2.3 - ri.H));   /* a short body wading (SKRITCH) keeps its back out of the water; swimming already floats it */
  c.scene.rotation.set(0, 0, rz); c.scene.position.set(hy * Math.sin(rz) * e, lift + e * (hipLie - hy * Math.cos(rz)) + e * 0, -(S.shift || 0));
  c.scene.scale.setScalar(1 + 0.06 * (M.pulse || 0) * (M.pulse || 0));
}
