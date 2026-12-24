// BLOWS (owner: the fight lane): what a monster does with its hands, its skull and its weight, and what a blow does to the one it hits.
//   setupBlow      js/melee.js start(): a bite that cannot take hold (the other one was just bitten, is held, is moving) becomes a blow of the species instead of a snap at the air. A CPU rival also mixes them in.
//   blowStance     the feet: the shoulder comes to arm's length of the point that is hit (not nearer: a fist needs room)
//   blowTorso      js/melee_pose.js: hips, back and shoulders wind up, turn through, follow through
//   blowHands      js/melee.js contactPose: the hand (or the skull) travels on its arc, lands ON the skin and stays there for the moment of the impact
//   land           the impact: damage, sound, dust, the shock through the street, and
//   jolt           the answer of the body that was hit: it bends where it was hit, away from the blow, turns with it, rocks back slowly (slower with size); reactPose lays that on the bones before the feet find the
//                  ground (js/weight.js), so the soles stay while the trunk gives. skid: a body that is thrown or shoved slides on braced feet, with dust and furrows.
// Lengths in radii R, times in seconds (stretched with the size), no allocation per frame.
import * as THREE from 'three';
import { clamp, lerp, smoothstep, damp, metres, angDiff, TAU, UNIT } from './util.js';
import { sitesOf, sitePos, aimHand, aimMouth, handPt, mouthPt, armReach, shift, wpos, QUAD, REG } from './melee_rig.js';
import { lost, headless, biteBody } from './body.js';
import { limbAt } from './body_draw.js';
import { addMark, GORE } from './bitemarks.js';
import { hitStop } from './melee_feel.js';
import { DECAL } from './envfx.js';
import { LO } from './model_fx.js';

const V3 = THREE.Vector3, kzOf = (m) => { const k = m && m.model && m.model.kz; return k && k.cur && !k.dead ? k.cur : null; };
/** arm: 1 one hand, 2 both, 0 the head; path: the way there; wind / hit / dwell / rec: seconds at 1.4 m (stretched up to about 3 times for a titan); pw: share of a quick bite's damage; kn: how far it throws (radii of
 *  the smaller); h: height it aims at (victim R); n: how many in one go; tw: turn of the shoulders, pt: pitch of the back (- up and back while winding, + down on the hit) */
export const BLOW = {
  hook:   { arm: 1, path: 'hook',  wind: 0.1,  hit: 0.12, dwell: 0.09, rec: 0.3,  pw: 1.05, kn: 2.4, h: 1.65, n: 1, tw: 1,    pt: 0.1 },
  back:   { arm: 1, path: 'back',  wind: 0.12, hit: 0.12, dwell: 0.08, rec: 0.32, pw: 1,    kn: 2.8, h: 1.5,  n: 1, tw: -1,   pt: 0 },
  over:   { arm: 2, path: 'over',  wind: 0.2,  hit: 0.13, dwell: 0.14, rec: 0.42, pw: 1.45, kn: 1.2, h: 2.1,  n: 1, tw: 0,    pt: 1 },
  upper:  { arm: 1, path: 'upper', wind: 0.13, hit: 0.12, dwell: 0.08, rec: 0.34, pw: 1.15, kn: 2.0, h: 1.2,  n: 1, tw: 0.7,  pt: -0.7 },
  shove:  { arm: 2, path: 'jab',   wind: 0.12, hit: 0.14, dwell: 0.2,  rec: 0.3,  pw: 0.7,  kn: 4.6, h: 1.45, n: 1, tw: 0,    pt: 0.5 },
  jab:    { arm: 1, path: 'jab',   wind: 0.13, hit: 0.07, dwell: 0.1,  rec: 0.28, pw: 1.1,  kn: 2.6, h: 1.5,  n: 1, tw: 0.8,  pt: 0.1 },
  rake:   { arm: 1, path: 'rake',  wind: 0.05, hit: 0.08, dwell: 0.03, rec: 0.2,  pw: 0.42, kn: 0.5, h: 1.2,  n: 3, tw: 0.6,  pt: 0.35 },
  pounce: { arm: 2, path: 'over',  wind: 0.1,  hit: 0.16, dwell: 0.1,  rec: 0.34, pw: 1.05, kn: 2.4, h: 1.5,  n: 1, tw: 0,    pt: 0.5, hop: 0.55, off: 4.5 },
  butt:   { arm: 0, path: 'butt',  wind: 0.14, hit: 0.12, dwell: 0.08, rec: 0.32, pw: 1.05, kn: 2.8, h: 1.55, n: 1, tw: 0.8,  pt: 0.1 },
  ram:    { arm: 0, path: 'ram',   wind: 0.13, hit: 0.13, dwell: 0.12, rec: 0.32, pw: 0.95, kn: 3.6, h: 1.2,  n: 1, tw: 0,    pt: 0.7 },
  claw:   { arm: 1, path: 'rake',  wind: 0.09, hit: 0.1,  dwell: 0.05, rec: 0.26, pw: 0.55, kn: 0.8, h: 1.3,  n: 2, tw: 0.7,  pt: 0.3 },
};
/** what each species fights with; bite: how often it stays a quick bite; mix: how often a CPU rival opens an exchange with a blow instead of a full chomp */
export const SET = {
  deepmaw: { L: ['butt', 'claw', 'ram'], bite: 0.3, mix: 0.16 },
  gormaul: { L: ['hook', 'over', 'back', 'upper', 'shove'], bite: 0, mix: 0.45 },
  skritch: { L: ['rake', 'pounce', 'rake'], bite: 0.3, mix: 0.25 },
  ferrox:  { L: ['jab', 'over', 'hook', 'upper', 'shove'], bite: 0, mix: 0.4 },
};
export const blowStats = { n: 0, by: {}, gap: 0, last: 0 };
const armOk = (m, s) => lost(m, 'arm' + s) < 0.25;
const szT = (m) => clamp(0.8 + 0.75 * Math.pow(clamp(metres(m.R), 0.5, 150) / 14, 0.42), 0.85, 3);
const _p = new V3(), _n = new V3(), _s = new V3(), _a = new V3(), _b = new V3(), _t = new V3(), _d = new V3(), _w = new V3(), _u = new V3();

/** Turns the attack e (js/melee.js) of m on e.v into a blow. False: it stays a bite. want: a name (tests) */
export function setupBlow(m, v, e, want) {
  e.bl = null; const c = kzOf(m), vc = kzOf(v), S = SET[m.palKey]; if (!c || !vc || !S || v.downed > 0 && !want || m.R > 2.6 * v.R || m.R < 0.4 * v.R || (m.swim && m.swim.on) || (v.swim && v.swim.on) || m.subm || v.subm) return false;
  let id = want || null; if (!id) { if (!headless(m) && Math.random() < S.bite) return false; const L = S.L, k0 = Math.floor(Math.random() * L.length); for (let i = 0; i < L.length; i++) { const x = L[(k0 + i) % L.length]; if (x === m._bl0 || x === 'shove' && m._bl1 === x) continue; id = x; break; } id = id || L[k0]; }
  let D = BLOW[id]; const okL = armOk(m, 'L'), okR = armOk(m, 'R'); if (D.arm === 2 && !(okL && okR)) { id = m.palKey === 'skritch' ? 'rake' : 'hook'; D = BLOW[id]; } if (D.arm && !okL && !okR) { if (headless(m)) return false; id = 'butt'; D = BLOW.butt; }
  let sg = m._blS = -(m._blS || 1); if (D.arm === 1) { if (!okL) sg = -1; else if (!okR) sg = 1; if (QUAD[m.palKey] && (lost(m, 'legL') > 0.5 || lost(m, 'legR') > 0.5) && id !== 'rake') { id = 'butt'; D = BLOW.butt; } }
  const fx = e.fx, fz = e.fz, lx = fz, lz = -fx; let bi = -1, bs = 1e9; const AR = armReach(c, 'L', m.R), T = sitesOf(vc), q = clamp(m.R / v.R, 0.5, 1.4), hy = v.y + clamp(D.h * q, 0.5, 2.1) * v.R, low = v.low > 0.4 || lost(v, 'head') > 0; vc.scene.updateMatrixWorld(true);
  for (let i = 0; i < T.n; i++) { const g = T.reg[i]; if (g === REG.hand || g === REG.foot || g === REG.tail) continue; if (v.body && v.body.n) { limbAt(vc, T.bone[i], T.P[i * 3], T.P[i * 3 + 1], T.P[i * 3 + 2], _at); const p = _at.k >= 0 && v.body.L[_at.k]; if (p && p.len < 1 && _at.s > p.len - 0.1) continue; }
    sitePos(vc, i, _p, _n); const dx = _p.x - m.x, dz = _p.z - m.z, face = -(_n.x * fx + _n.z * fz), side = (_n.x * lx + _n.z * lz) * sg; let s = Math.abs(_p.y - hy) / v.R * 1.3 + Math.hypot(dx, dz) / m.R * 0.55 + (D.path === 'over' ? 1.3 * (1 - _n.y) : 0.9 * (1 - face)) + 0.25 * Math.random(); if (D.path === 'hook' || D.path === 'butt') s -= 0.8 * side; else if (D.path === 'back') s += 0.6 * side; else if (D.path === 'upper') s += 0.8 * _n.y; if (g === REG.arm || g === REG.leg) s += 0.45; if (D.arm) s += 1.6 * Math.max(0, Math.hypot(_p.x - m.x - fx * AR * 0.2, _p.y - m.y - 1.45 * m.R, _p.z - m.z - fz * AR * 0.2) / AR - 0.95); if (g === REG.head) s -= low ? 0 : 0.1; if (s < bs) { bs = s; bi = i; } }
  if (bi < 0) return false; const k = szT(m), big = e.big || 0; e.bl = id; e.bs = sg; e.site = bi; e.quick = true; e.TW = D.wind * k; e.T0 = e.TW + D.hit * k; e.T1 = D.dwell * k; e.T2 = D.rec * k; e.arr = m.game.t + e.T0; e.bn = 0; e.bN = D.n; e.jet = false; m._bl1 = m._bl0; m._bl0 = id; blowStats.n++; blowStats.by[id] = (blowStats.by[id] || 0) + 1; if (m.palKey === 'ferrox') m.game.sfx('servo', m.x, m.z, 0.7, m.R); return true;
}
const _at = { k: -1, s: 0 };
const armSide = (e) => (e.bs > 0 ? 'L' : 'R');
/** how far, and where to, the attacker still has to come for its shoulder to be at arm's length: into out {x, z} */
export function blowStance(m, e, out) {
  const D = BLOW[e.bl], c = kzOf(m); out.x = out.z = 0; if (!c) return; sitePos(kzOf(e.v), e.site, _p, _n); if (!D.arm) { mouthPt(c, 0.5, _s); const dx = _p.x - _s.x, dz = _p.z - _s.z, l = Math.hypot(dx, dz) || 1, w = (l - 0.3 * m.R) / l; out.x = dx * w; out.z = dz * w; return; }
  const B = c.bones; if (D.arm === 2) { wpos(B.upperarm_L, _s).lerp(wpos(B.upperarm_R, _a), 0.5); } else wpos(B['upperarm_' + armSide(e)], _s);
  const A = armReach(c, 'L', m.R), dy = _p.y - _s.y, r = Math.sqrt(Math.max((0.3 * A) ** 2, (0.86 * A) ** 2 - dy * dy)), dx = _p.x - _s.x, dz = _p.z - _s.z, l = Math.hypot(dx, dz) || 1, w = (l - r) / l; out.x = dx * w; out.z = dz * w;
}
/** the moment it should land: is the place still within reach, and in front of it? */
export function blowFar(m, e) {
  const D = BLOW[e.bl], c = kzOf(m), vc = kzOf(e.v); if (!c || !vc) return true; sitePos(vc, e.site, _p, _n); if (D.arm) wpos(c.bones['upperarm_' + (D.arm === 2 ? 'L' : armSide(e))], _s); else mouthPt(c, 0.5, _s); if ((_p.x - _s.x) * Math.sin(m.yaw) + (_p.z - _s.z) * Math.cos(m.yaw) < (D.arm ? -0.25 : -1.1) * m.R) return true; /* behind its shoulder: no arm bends that way */ if (D.hop) _s.y += D.hop * m.R; /* it leaps: the pose adds the height later in this step */ return _s.distanceTo(_p) > (D.arm ? 1.15 * armReach(c, 'L', m.R) + (0.5 + (D.arm === 2 ? 0.45 : 0)) * m.R : 2.1 * m.R);
}
/** phase of the blow: wu 0..1 wound up, st 0..1 on its way, fo 0..1 follow-through (all of the current stroke) */
const PH = { wu: 0, st: 0, fo: 0, on: 0 };
export function phase(e) { const P = PH; if (e.ph === 1) { P.wu = smoothstep(0, 1, clamp(e.t / Math.max(1e-3, e.TW), 0, 1)); P.st = clamp((e.t - e.TW) / Math.max(1e-3, e.T0 - e.TW), 0, 1); P.fo = 0; } else if (e.ph === 2) { P.wu = 1; P.st = 1; P.fo = 0; } else { P.wu = 1; P.st = 1; P.fo = clamp(e.t / Math.max(1e-3, e.T2), 0, 1); } P.on = e.ph === 3 ? 1 - smoothstep(0.35, 1, P.fo) : 1; return P; }
const accel = (m, u) => (m.palKey === 'ferrox' ? Math.min(1, u * 1.02) : u * u * (1.6 - 0.6 * u));   /* flesh gathers speed, a piston has one speed */

/** hips, back and shoulders: before the feet are set (js/melee_pose.js) */
export function blowTorso(c, m, e) {
  const D = BLOW[e.bl], P = phase(e), B = c.bones, s = accel(m, P.st), k = P.on, big = 0.8 + 0.35 * (e.big || 0), quad = QUAD[m.palKey], sg = e.bs * (D.tw < 0 ? -1 : 1), tw = Math.abs(D.tw) * k * sg * big * (0.5 * P.wu * (1 - s) - 0.62 * s * (1 - 0.35 * P.fo)), pt = D.pt * k * big * (-0.34 * P.wu * (1 - s) + 0.42 * s) , add = (n, x, y, z = 0) => { const b = B[n]; if (b) { b.rotation.x += x; b.rotation.y += y; b.rotation.z += z; } };
  add('hips', 0.25 * pt, 0.2 * tw, 0); add('spine_1', 0.3 * pt, 0.3 * tw, 0.12 * tw); add('spine_2', 0.3 * pt, 0.3 * tw, 0.08 * tw); add('chest', 0.25 * pt, 0.4 * tw, 0.1 * tw); if (D.arm) { add('neck_1', -0.4 * pt, -0.5 * tw); add('head', -0.4 * pt, -0.45 * tw); }
  B.hips.position.y -= (0.07 * P.wu * (1 - s) + 0.11 * s * (1 - P.fo)) * k * (D.path === 'upper' ? 1 - 1.6 * s : 1); if (quad && D.arm) { const up = (D.arm === 2 ? 0.52 : 0.2) * k * (D.path === 'over' ? 1 - 0.55 * s : 1) * P.wu; B.hips.rotation.x -= up; B.thigh_L.rotation.x += up; B.thigh_R.rotation.x += up; add('neck_1', 0.4 * up, 0); add('head', 0.35 * up, 0); }   /* the two that walk on their hands rise for it */
  c.setJaw(D.arm ? lerp(8, 34, s * (1 - P.fo)) : 6); if (c.morph) { c.morph('snarl_L', 0.8 * k); c.morph('snarl_R', 0.8 * k); c.morph('brow_angry', k); }
}
/** where a hand is before it strikes and on its way, relative to its shoulder: forward, outward, up (arm lengths) */
const WAY = { hook: [-0.3, 0.82, 0.12, 0.62, 0.95, 0.1], back: [0.28, -0.62, 0.12, 0.72, 0.35, 0.1], over: [-0.2, 0.1, 0.96, 0.55, 0.05, 0.98], upper: [-0.25, 0.3, -0.85, 0.55, 0.12, -0.75], jab: [-0.42, 0.3, -0.18, 0.2, 0.18, -0.08], rake: [0.12, 0.62, 0.7, 0.66, 0.5, 0.6] };
/** hand s of the attacker on its arc; returns the gap left */
function hand(c, m, e, D, s, P) {
  const sg = s === 'L' ? 1 : -1, A = armReach(c, s, m.R), W = WAY[D.path], fx = Math.sin(m.yaw), fz = Math.cos(m.yaw), at = (f, o, u, out) => out.set(_s.x + (fx * f + fz * sg * o) * A, _s.y + u * A, _s.z + (fz * f - fx * sg * o) * A); wpos(c.bones['upperarm_' + s], _s); sitePos(kzOf(e.v), e.site, _p, _n); _p.addScaledVector(_n, 0.1 * m.R); if (D.arm === 2) { _p.x += fz * sg * 0.24 * m.R; _p.z -= fx * sg * 0.24 * m.R; }
  const u = accel(m, P.st); at(W[0], W[1], W[2], _a); at(W[3], W[4], W[5], _b); if (e.ph === 1 && P.st <= 0) { return aimHand(c, s, _a, P.wu, 4); }
  if (e.ph === 3) { /* through and past it: along the last stretch of the arc, then the arm comes home */ if (e.miss || e.hx === undefined) { _t.copy(_p); } else _t.set(m.x + e.hx, m.y + e.hy, m.z + e.hz); _d.subVectors(_t, _b).normalize(); const f = Math.sin(Math.PI * Math.min(1, 1.2 * P.fo)) * (D.path === 'jab' ? -0.35 : 0.34) * A; _t.addScaledVector(_d, f); return aimHand(c, s, _t, P.on, 4); }
  const i = 1 - u; _t.set(0, 0, 0).addScaledVector(_a, i * i).addScaledVector(_b, 2 * i * u).addScaledVector(_p, u * u); let gap = aimHand(c, s, _t, 1, 5); if (P.st >= 0.98 && gap > 0.04 * m.R) { handPt(c, s, _u); _d.subVectors(_t, _u); const l = _d.length(), mx = 0.75 * m.R; if (l > mx) _d.multiplyScalar(mx / l); shift(c, _d); gap = Math.max(0, l - mx); } return gap;
}
const _o = { k: 0.5, R: 1, max: 1, wet: false, quad: false, roll: 0, hands: false };
/** the striking part onto the skin, on the final matrices (js/melee.js contactPose) */
export function blowHands(m, e) {
  const c = kzOf(m), D = BLOW[e.bl]; if (!c || !kzOf(e.v)) return; const P = phase(e); kzOf(e.v).scene.updateMatrixWorld(true); const hop = D.hop ? D.hop * m.R * (e.ph === 1 ? Math.sin(Math.PI * 0.5 * P.st) : e.ph === 2 ? 1 : 1 - smoothstep(0, 0.55, P.fo)) : 0; if (hop > 0) shift(c, _w.set(0, hop, 0));
  if (m.palKey === 'ferrox' && D.arm === 1 && e.ph === 1 && P.st > 0) { /* a rocket behind the elbow drives the fist */ const F = m.game.fx, b = c.bones['forearm_' + armSide(e)]; wpos(b, _a); const k = 0.3 * m.R; _a.x -= Math.sin(m.yaw) * k; _a.z -= Math.cos(m.yaw) * k; F.glow(_a.x, _a.y, _a.z, 0.32 * m.R, 0.08, 0xffb060, 1.6); F.fire(_a.x, _a.y, _a.z, 0.16 * m.R, 1); if (!e.jet) { e.jet = true; m.game.sfx('dash', m.x, m.z, 0.6, m.R); } }
  let gap = 0; if (D.arm === 2) gap = Math.max(hand(c, m, e, D, 'L', P), hand(c, m, e, D, 'R', P)); else if (D.arm) gap = hand(c, m, e, D, armSide(e), P);
  else {   /* the skull: drawn aside (or back), then swung in, the cheek or the brow first */
    const R = m.R, fx = Math.sin(m.yaw), fz = Math.cos(m.yaw), sg = e.bs, u = accel(m, P.st); if (e.ph === 3) { if (e.hx === undefined) return; _p.set(m.x + e.hx, m.y + e.hy, m.z + e.hz); _n.set(-fx, 0, -fz); } else sitePos(kzOf(e.v), e.site, _p, _n); const ram = D.path === 'ram'; mouthPt(c, 0.5, _a); _b.copy(_a).addScaledVector(_w.set(fz * sg, 0, -fx * sg), ram ? 0 : 0.75 * R).addScaledVector(_w.set(fx, 0, fz), ram ? -0.35 * R : -0.12 * R); _b.y += (ram ? -0.12 : 0.18) * R; _t.copy(_p).addScaledVector(_n, (ram ? 0.12 : 0.24) * R); const w1 = e.ph === 1 ? (P.st > 0 ? 1 : P.wu) : P.on; if (e.ph === 1) _t.lerpVectors(_b, _t, P.st > 0 ? u : 0);
    const tilt = ram ? 0 : 1.15 * (P.st > 0 ? 1 - 1.9 * u : 1); _d.set(fx * Math.cos(tilt) + fz * sg * Math.sin(tilt), ram ? -0.5 : -0.12, fz * Math.cos(tilt) - fx * sg * Math.sin(tilt)).normalize(); _o.R = R; _o.quad = !!QUAD[m.palKey]; _o.max = 0.95; gap = aimMouth(c, _t, _d, w1, _o);
    /* what neck and back cannot reach the body gives, as with the fists (hand): DEEPMAW's ram ended up to 0.34 R short. It comes in with the blow and goes out with it */
    if (e.ph === 3) { if (e.sk) shift(c, _u.set(e.sx * P.on, e.sy * P.on, e.sz * P.on)); }
    else if (e.ph === 1 && P.st <= 0.5) e.sk = false; else { mouthPt(c, 0.5, _u); _u.subVectors(_t, _u); const l = _u.length(), k = (e.ph === 1 ? smoothstep(0.5, 1, P.st) : 1) * Math.min(1, 0.5 * R / Math.max(1e-6, l)); _u.multiplyScalar(k); shift(c, _u); e.sk = true; e.sx = _u.x; e.sy = _u.y; e.sz = _u.z; gap = l * (1 - k); } }
  e.gap = gap; if (e.ph === 2) { blowStats.last = gap / Math.min(m.R, e.v.R); blowStats.gap = Math.max(blowStats.gap, blowStats.last); }
}

/** the impact. hurt: function that does the damage of a share of a chomp and returns what it took */
export function land(G, m, e, hurt) {
  const v = e.v, D = BLOW[e.bl], R = m.R, mn = Math.min(R, v.R), M = R / UNIT.u, c = kzOf(v), claw = D.path === 'rake'; sitePos(c, e.site, _p, _n); e.bn++; e.torn = true;
  const fx = Math.sin(m.yaw), fz = Math.cos(m.yaw), sg = e.bs * (D.tw < 0 ? -1 : 1); let dx = fx, dy = 0, dz = fz; if (D.path === 'hook' || D.path === 'butt' || D.path === 'back' || claw) { const k = claw ? 0.5 : 0.95; dx = fx * 0.55 - fz * sg * k; dz = fz * 0.55 + fx * sg * k; if (claw) dy = -0.5; } else if (D.path === 'over') { dx = fx * 0.35; dz = fz * 0.35; dy = -1; } else if (D.path === 'upper') { dx = fx * 0.6; dz = fz * 0.6; dy = 0.9; }
  const got = hurt(D.pw), q = clamp(R / v.R, 0.4, 2), hl = Math.hypot(dx, dz) || 1, w = clamp(Math.pow(q, 1.3), 0.25, 2); if (!(got > 0)) return got;
  const br = v.braced ? 0.45 : 1; e.px = dx / hl * D.kn * mn * w * br; e.pz = dz / hl * D.kn * mn * w * br; e.off2 = D.off ? D.off * mn : 0;   /* it flies when the fist lets go of it (loose), not before */ if (D.pw > 0.9 && !v.braced && !claw) v.stunFor(0.22 + 0.16 * w); if (v.breathOn && D.pw > 0.9 && !v.akGuard && !v.isRemote) { v.breathOn = false; G.sndBeam(v, false); v.heatLock = Math.max(v.heatLock, 0.5); }
  jolt(v, _p, dx, dy, dz, clamp(D.pw * w, 0.2, 1.6) * br); if (m.jl) m.jl.x *= 0.5;
  const mach = m.palKey === 'ferrox', vm = v.palKey === 'ferrox', F = G.fx; G.sfx('hit', _p.x, _p.z, clamp(0.55 + 0.4 * D.pw * q, 0.4, 1), R); if (!claw) G.sfx('thud', _p.x, _p.z, 0.8, Math.max(R, v.R)); else G.sfx('tear', _p.x, _p.z, 0.45, R); if (mach || vm) G.sfx('clunk', _p.x, _p.z, 0.8, R); if (vm && D.pw > 1) G.sfx('plate', _p.x, _p.z, 0.6, R); if (!claw && D.pw > 0.9) G.sfx('hurt', v.x, v.z, 0.6, v.R, v);
  if (F.hitStar) F.hitStar(_p.x, _p.y, _p.z, 0.34 * mn * (claw ? 0.6 : 1), 0xffeed8, dx, dz); F.dust(_p.x, _p.y, _p.z, 0.3 * mn, claw ? 2 : 4, vm ? 0x8d8a86 : 0xb7a994, 0.5); if (mach || vm) F.sparks(_p.x, _p.y, _p.z, Math.min(3, 0.3 * R), 9, 0xffd070); if (mach && F.steam && D.arm) { const cc = kzOf(m); wpos(cc.bones['forearm_' + armSide(e)], _a); F.steam(_a.x, _a.y, _a.z, 0.2 * R, 3); }
  if (GORE.on && c && (claw || mach)) { const i = e.site * 3, S = sitesOf(c); _a.set(0.2, 1, 0.1); addMark(v, S.P[i], S.P[i + 1], S.P[i + 2], clamp(0.13 * q, 0.05, 0.2), S.N[i], S.N[i + 1], S.N[i + 2], _a, claw ? 'skritch' : 'ferrox', claw ? 0.75 : 0.5); if (F.ichor && !vm) F.ichor(_p.x, _p.y, _p.z, 0.4 * mn, v.pal.glowHex, dx, dz, 4); biteBody(G, m, v, e.site, 0.06, D.pw * 0.8, { quick: true, fin: false, last: false, jit: false }); }
  if (v.inWater) wetHit(G, v, dx, dz, claw ? 0.5 : 1); if (M > 5 && D.arm !== 0 && D.path === 'over' && !v.inWater) stamp(G, v, 0.9); if (m.isPlayer || v.isPlayer) { F.addShake((claw ? 0.1 : 0.26 + 0.22 * clamp(M / 30, 0, 1)) * D.pw); const f = G.hud && G.hud.feel; if (f) { if (f.kick && !claw) f.kick(0.018 * D.pw); if (f.haptic) f.haptic(claw ? 8 : 22); } } if (D.pw > 0.98) hitStop(G, 0.3 * D.pw, false, m, v); return got;
}
/** in the shallows, or afloat: the water answers */
export function wetHit(G, v, dx, dz, k) { const W = G.waterfx; if (!W || v.subm) return; if (W.spray) W.spray(v.x, v.z, 0.55 * v.R * k, 6, 1.1, dx, dz, 0.6); if (k >= 1) { if (W.splash) W.splash(v.x, v.z, 0.8 * v.R, 0.6); G.sfx('splash', v.x, v.z, 0.7, v.R); } }
/** the end of the impact: now it is thrown */
export function loose(m, e) { const v = e.v; if (e.px === undefined) return; if (v && !v.isRemote) { v.kx += e.px; v.kz += e.pz; } if (e.off2 && !m.isRemote) { m.kx -= Math.sin(m.yaw) * e.off2; m.kz -= Math.cos(m.yaw) * e.off2; } e.px = undefined; }
/** the ground answers to a weight that comes down on it: ring, cracks, posts, cars (js/abilfx.js footstep does what a heavy step does) */
export function stamp(G, m, k = 1) { const A = G.destroy && G.destroy.abil; if (A && A.footstep && !m.inWater) { m._fsT = m._dvT = -9; A.footstep(m, m.x, m.z); } G.sfx('thud', m.x, m.z, k, m.R); }

// ------------------------------------------------------------------------------------------------ the one that is hit
/** a blow of strength k at the world point p in the world direction (dx, dy, dz) */
export function jolt(m, p, dx, dy, dz, k) {
  if (!kzOf(m)) return;   /* the old procedural models have no such bones */
  const J = m.jl || (m.jl = { x: 0, v: 0, y: 0, w: 0, f: 0, l: 0, h: 0, u: 0, sk: 0, gx: 0, gz: 0, br: 0 }); const cs = Math.cos(m.yaw), sn = Math.sin(m.yaw), l = Math.hypot(dx, dy, dz) || 1, f = (dx * sn + dz * cs) / l, s = (dx * cs - dz * sn) / l, rf = ((p.x - m.x) * sn + (p.z - m.z) * cs) / m.R, rl = ((p.x - m.x) * cs - (p.z - m.z) * sn) / m.R, h = smoothstep(0.5, 1.5, (p.y - m.y) / m.R), o = J.x, wn = clamp(Math.abs(o) + k, 0.01, 9), a = Math.abs(o) / wn;
  J.f = J.f * a + f * (1 - a); J.l = J.l * a + s * (1 - a); J.h = J.h * a + h * (1 - a); J.u = J.u * a + dy / l * (1 - a); const om = freq(m); J.v += om * 1.05 * k; J.w += om * 0.9 * k * clamp(rf * s - rl * f, -1, 1);
}
const freq = (m) => 11 * Math.sqrt(1.4 / clamp(m.R / UNIT.u, 1.4, 26));
/** js/melee_pose.js, before the feet are planted */
export function reactPose(c, m, dt) {
  const J = m.jl; if (!J) return; const om = freq(m), n = Math.max(1, Math.ceil(dt * 90)), h = Math.min(0.1, dt) / n; for (let i = 0; i < n; i++) { J.v = (J.v - h * om * om * J.x) / (1 + 0.76 * om * h); J.x += h * J.v; J.w = (J.w - h * om * om * J.y) / (1 + 0.8 * om * h); J.y += h * J.w; }
  const B = c.bones, k = clamp(J.x, -1.1, 1.3), tw = clamp(J.y, -0.9, 0.9), up = 1 - clamp((m.anim && m.anim.down || 0) * 1.5, 0, 1); if (Math.abs(k) + Math.abs(tw) > 0.004 && up > 0) {
    /* high: the back goes with the blow and the head whips after it; low: the hips give and the trunk folds over it; from above: the knees */ const hi = J.h, a = 0.62 * k * up * (0.3 + 0.7 * hi) , b = -0.4 * k * up * (1 - hi), fw = J.f * (a + b), sd = -J.l * (a + b), t = 0.6 * tw * up, dn = Math.max(0, -J.u) * k * up, ri = Math.max(0, J.u) * k * up; const add = (q, x, y, z) => { const o = B[q]; if (o) { o.rotation.x += x; o.rotation.y += y; o.rotation.z += z; } };
    add('hips', 0.18 * fw, 0.1 * t, 0.2 * sd); add('spine_1', 0.3 * fw + 0.16 * dn, 0.2 * t, 0.3 * sd); add('spine_2', 0.3 * fw + 0.16 * dn, 0.25 * t, 0.3 * sd); add('chest', 0.24 * fw + 0.12 * dn - 0.1 * ri, 0.3 * t, 0.25 * sd); add('neck_1', 0.35 * fw + 0.25 * dn - 0.4 * ri, 0.35 * t, 0.3 * sd); add('head', 0.3 * fw + 0.3 * dn - 0.45 * ri, 0.4 * t, 0.35 * sd); B.hips.position.y -= clamp(0.1 * Math.abs(k) * up + 0.22 * dn, -0.05, 0.3); B.hips.position.x += 0.1 * J.l * k * up * (1 - 0.5 * hi); B.hips.position.z += 0; if (c.setJaw && !(m.mel && m.mel.on)) c.setJaw(Math.max(6, 42 * clamp(k, 0, 1))); }
  /* sliding: knees bent, the trunk against the way it is pushed */
  const v = Math.hypot(m.kx, m.kz) / m.R, tg = m.downed > 0 || m.air || (m.swim && m.swim.on) ? 0 : smoothstep(0.35, 2.4, v); J.br = damp(J.br, tg, tg > J.br ? 14 : 3.5, dt); if (J.br > 0.01) { if (v > 0.1) { const sn = Math.sin(m.yaw), cs = Math.cos(m.yaw); J.gx = damp(J.gx, (m.kx * sn + m.kz * cs) / (v * m.R), 10, dt); J.gz = damp(J.gz, (m.kx * cs - m.kz * sn) / (v * m.R), 10, dt); } const q = J.br; B.hips.position.y -= 0.13 * q; B.hips.rotation.x -= 0.16 * J.gx * q; B.hips.rotation.z += 0.12 * J.gz * q; if (B.spine_1) { B.spine_1.rotation.x -= 0.1 * J.gx * q; B.spine_1.rotation.z += 0.08 * J.gz * q; } if (B.neck_1) B.neck_1.rotation.x += 0.12 * J.gx * q; }
}
/** once per step: what a body that slides does to the ground */
export function skid(G, m, dt) {
  const J = m.jl; if (!J || !(dt > 0) || m.air || m.inWater || !m.alive || (m.swim && m.swim.on) || G.ents.world && G.ents.world.mode === 'space') return; const v = Math.hypot(m.kx, m.kz); if (v < 0.7 * m.R) { J.sk = Math.min(J.sk, 0.3 * m.R); return; } J.sk += v * dt; if (J.sk < 0.42 * m.R) return; J.sk = 0; const c = kzOf(m), F = G.fx, M = m.R / UNIT.u, A = G.destroy && G.destroy.abil;
  for (const s of ['foot_L', 'foot_R']) { if (c && c.bones[s]) wpos(c.bones[s], _a); else _a.set(m.x, m.y, m.z); F.dust(_a.x, m.y + 0.08 * m.R, _a.z, 0.34 * m.R, 2, 0xa89e8c, 0.6); if (LO || M < 1.2) continue; if (A && A._gf && A.nearPlayer(_a.x, _a.z)) { F.decal(DECAL.scrape, _a.x, _a.z, 0.8 * m.R, A._gf, Math.atan2(-m.kz, m.kx), 0.5, 60); if (M > 3 && F.chips) F.chips(_a.x, m.y + 0.1 * m.R, _a.z, Math.min(3 * UNIT.u, 0.1 * m.R), 3, 0x6e675c, m.kx / v, m.kz / v, 0.9 * m.R + 3 * UNIT.u); } }
  if (M > 3) G.sfx('thud', m.x, m.z, 0.3, m.R);
}

/** a story boss's heat ray burns for RAY.on seconds at most, then the machine lets off steam for RAY.off: the moment to come close. (Its ray from 200 m away was 97 % of all damage in FISSION.) */
export const RAY = { on: 2.4, off: 5 };
export function bossRay(G, m, dt) {
  if (m.breathOn) { if ((m._rayT = (m._rayT || 0) + dt) > RAY.on) { m._rayT = 0; m.heatLock = Math.max(m.heatLock, RAY.off); m._vent = RAY.off; G.sfx('sizzle', m.x, m.z, 0.9, m.R); } } else m._rayT = Math.max(0, (m._rayT || 0) - 0.5 * dt);
  if (m._vent > 0) { const t = m._vent; m._vent -= dt; if (Math.floor(t * 5) !== Math.floor(m._vent * 5)) { const s = Math.floor(t * 5) & 1 ? 1 : -1, c = Math.cos(m.yaw), n = Math.sin(m.yaw); G.fx.steam(m.x + c * s * 0.7 * m.R - n * 0.4 * m.R, m.y + 2 * m.R, m.z - n * s * 0.7 * m.R - c * 0.4 * m.R, 0.35 * m.R, 2); } }
}
/** two heat rays have pushed against each other: the knot between them bursts. Both are thrown back, their rays choked; no crater, no cloud (Game.breathClash) */
export function beamBurst(G, C, R) {
  const F = G.fx, x = C.x, y = C.y, z = C.z; F.flash(x, y, z, 0.9 * R, 0xe8f8ff); F.shock(x, y, z, 2.6 * R, 0.6, 0xcfeeff, 0.5, 0.1); F.sparks(x, y, z, Math.min(5, 0.5 * R), 26, 0xcfeeff); G.sfx('hit', x, z, 1, R); G.sfx('thud', x, z, 1, R);
  for (const m of [C.a, C.b]) { if (!m || !m.alive) continue; const dx = m.x - x, dz = m.z - z, d = Math.hypot(dx, dz) || 1; m.breathOn = false; G.sndBeam(m, false); m.heatLock = Math.max(m.heatLock, 1.6); m.heat *= 0.5; if (m.isRemote) continue; m.kx += dx / d * 4.2 * m.R; m.kz += dz / d * 4.2 * m.R; m.stunFor(0.5); _p.set(m.chest.x, m.chest.y, m.chest.z); jolt(m, _p, dx / d, 0.1, dz / d, 0.9); } if (C.a.isPlayer || C.b.isPlayer) F.addShake(0.7);
}
