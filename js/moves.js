// MOVES (owner: the moves lane, round 33): two attacks with weight.
//   THE BEAM (Heat Ray, Atomic Breath)  a monster that fires stands: it brakes, plants its feet (or hangs in the water), draws breath, and then only its neck and torso move. mv.yaw / mv.pit is
//             where head, eyes and beam point, in the world. The hero aims at the point under the middle of the picture (js/aim.js), a CPU monster at its rival's chest, with an error by difficulty.
//             Past what neck and torso can do the feet turn the body, slowly, slower with size. aimPose brings the measured axis of the mouth exactly onto that line, whatever the species and pose.
//             The beam starts at the real mouth and ends at the first thing it meets (js/aim.js castRay); js/beam.js draws it, js/abilfx.js burns buildings and ground, js/body.js the flesh.
//   THE SWEEP (id 'whirl')  m.sw: wind-up (it looks over its shoulder and coils), one full turn on its hind feet, the tail trailing and whipping round (GORMAUL: both arms out; FERROX: the torso turns on the
//             hips like a turret), follow-through. Its length grows with the body. It hits where and when tail or fist really passes, each target once.
// Order in a step (Monster.update): aimTick (before the feet move), sweepTick (with the abilities), movePre / movePost (inside js/weight.js weightPose, on the bones), moveAfter (hits, beam: on the finished pose).
import * as THREE from 'three';
import { clamp, damp, lerp, smoothstep, angDiff, TAU, UNIT } from './util.js';
import { SEA } from './world.js';
import { AIM, K, beaming, playerAim, castRay } from './aim.js';
import { burnBody } from './body.js';
import { hitStop } from './melee_feel.js';
import { shoveEntity } from './combat_world.js'; import { rayBurn } from './rayfx.js';

const met = (m) => clamp(m.R / UNIT.u, 0.5, 90);
/** how much slower a body of this size does things: 1 at 8 m radius, 0.7 for the smallest, 2 for a giant */
export const sizeT = (m) => clamp(Math.pow(met(m) / 8, 0.3), 0.7, 2);
/** seconds of drawing breath before the beam */
export const drawT = (m) => 0.27 * sizeT(m);
const V3 = () => new THREE.Vector3(), Q4 = () => new THREE.Quaternion();
const mk = (m) => ({ w: 0, inh: 0, f: 0, kick: 0, yaw: m.yaw, pit: 0, turn: 0, tr: 0, after: 0, lit: false, len: 0, tickT: 0, fxT: 0, who: null, whoT: 0, t: 0, smoke: 0, ax: 0, ay: 0, az: 0, cx: 0, cy: 0, cz: 0, cT: -9, px: 0, py: 0, pz: 0, qx: 0, qy: 0, qz: 0, pc: false, lim: 1e9, limT: 0, d: { x: 0, y: 0, z: 1 }, hit: { t: 0, x: 0, y: 0, z: 0, kind: 0, who: null }, beam: { ox: 0, oy: 0, oz: 0, dx: 0, dy: 0, dz: 1, len: 0, w: 0, kind: 0, x: 0, y: 0, z: 0 } });
const state = (m) => m.mv || (m.mv = mk(m));
export const isPuppet = (m) => m.isRemote || !m.isPlayer || !!m.brain;
const ERR = { Easy: 0.11, Normal: 0.07, Hard: 0.045, Brutal: 0.028 };
const _T = { x: 0, y: 0, z: 0 }, _S = { x: 0, y: 0, z: 1 };

/** what a CPU monster fires at: a rival near the line it faces */
function pick(m, V, face, range) {
  const G = m.game; let b = null, bd = 1e9; for (const o of G.monsters) { if (o === m || !o.alive || o.intro > 0 || o.swallowed) continue; const dx = o.x - m.x, dz = o.z - m.z, d = Math.hypot(dx, dz); if (d > range + o.R || Math.abs(angDiff(face, Math.atan2(dx, dz))) > 0.6) continue; if (d < bd) { bd = d; b = o; } } V.who = b; V.whoT = 0.3;
}
/** where this monster aims now, into _T; false: straight ahead */
function target(m, V, dt) {
  const G = m.game, q = m.nukeT > 0 || m.nukeFire > 0 ? m.nukeAim : null, o = m.mouthPos; V.t += dt;
  if (q && q.alive && q.chest) { _T.x = q.chest.x; _T.y = q.chest.y; _T.z = q.chest.z; return true; }
  if (!isPuppet(m)) { const A = G.aim; if (!A || A.at < G.t - 0.2) return false; _T.x = A.x; _T.y = A.y; _T.z = A.z; return true; }
  const face = m.faceYaw ?? m.yaw; if (m.aimPit !== undefined) { const a = m.aimYaw ?? face, c = Math.cos(m.aimPit) * 50 * m.R; _T.x = o.x + Math.sin(a) * c; _T.y = o.y + Math.sin(m.aimPit) * 50 * m.R; _T.z = o.z + Math.cos(a) * c; return true; }   /* online: the other PC's aim */
  V.whoT -= dt; if (V.whoT <= 0 || V.who && !V.who.alive) pick(m, V, face, 1.4 * rayLen(m)); const w = V.who; if (!w) { _T.x = o.x + Math.sin(face) * 40 * m.R; _T.y = o.y - 2 * m.R; _T.z = o.z + Math.cos(face) * 40 * m.R; return true; }
  const d = Math.hypot(w.chest.x - o.x, w.chest.z - o.z), e = (ERR[m.brain && m.brain.d && m.brain.d.name] ?? 0.05) * (0.55 + 0.75 * Math.exp(-0.9 * Math.max(0, m.breathT || 0))) * d, a = G.t * 1.7 + m.id * 2.1, head = Math.sin(G.t * 0.6 + m.id) > 0.5 && w.mouthPos ? 1 : 0; _T.x = lerp(w.chest.x, w.mouthPos.x, head) + Math.sin(a) * e; _T.y = lerp(w.chest.y, w.mouthPos.y, head) + Math.sin(a * 1.37 + 1) * 0.6 * e; _T.z = lerp(w.chest.z, w.mouthPos.z, head) + Math.cos(a * 0.9) * e; return true;
}
/** THICKNESS of the heat ray by the level of the ability: 1 thin, 2 clearly thicker, 3 thick. Core, sheath, flare at the mouth, light, hit width and burn marks all follow it; what it does a second does not */
const THICK = [1, 1.6, 2.4];
export const beamK = (m) => THICK[clamp((m.lvl.breath | 0) - 1, 0, 2)];
/** drawn radius / width of what it hits (the old width at level 1) */
export const beamR = (m) => 0.25 * m.R * beamK(m);
export const beamW = (m) => 0.3 * m.R * beamK(m) + 0.8 * UNIT.u;
/** reach of the heat ray (world) */
export const rayLen = (m) => ((10 + 7 * m.R) * (1 + 0.18 * (Math.max(1, m.lvl.breath) - 1)) + 10) * 1.3;

/** once a step, before the feet move. True: the monster stands (no walking, no swimming) */
export function aimTick(m, dt) {
  const V = state(m), G = m.game, on = beaming(m), sz = sizeT(m), nuke = m.nukeT > 0 || m.nukeFire > 0; if (!isPuppet(m) && (on || G.aim)) playerAim(G, m, dt);
  if (!on && V.lit) quench(m); if (!on && V.w <= 0) { V.after = 0; V.turn = 0; V.tr = 0; return false; }
  if (on && V.w <= 0) { V.yaw = m.yaw; V.pit = 0; V.turn = 0; V.who = null; V.whoT = 0; V.lit = false; }
  V.w = clamp(V.w + (on ? dt / (0.8 * drawT(m)) : -dt / (0.55 * sz)), 0, 1); V.kick *= Math.exp(-5.5 / sz * dt); const lit = m.breathOn && V.lit || m.nukeFire > 0;
  V.f = damp(V.f, lit ? 1 : 0, lit ? 16 : 5 / sz, dt); const inh = m.breathOn && !V.lit ? smoothstep(0, 1, (m.breathT || 0) / drawT(m)) : m.nukeT > 0 ? smoothstep(0, 0.4, 1 - m.nukeT / m.nukeDur) : 0; V.inh = damp(V.inh, inh, inh > V.inh ? 14 : 9, dt);
  if (!on) { V.after = Math.max(0, V.after - dt); V.tr = damp(V.tr, 0, 6, dt); V.pit = damp(V.pit, -0.12, 2.5 / sz, dt); V.smoke -= dt; return V.after > 0 && !(m.stun > 0); }
  V.after = 0.2 * sz; if (m.nukeFire > 0) return true;   /* once an atomic breath is out its line holds */
  let yw = m.yaw, pw = 0; if (target(m, V, dt)) { const o = m.mouthPos; let dx = _T.x - o.x, dz = _T.z - o.z, dy = _T.y - o.y; const bx = m.chest.x, bz = m.chest.z; if (Math.hypot(dx, dz) < 1.1 * m.R) { dx = _T.x - bx; dz = _T.z - bz; const h = Math.hypot(dx, dz) || 1e-6, q = Math.max(1, 1.1 * m.R / h); dx *= q; dz *= q; }   /* a point right at its feet: aim as if it were a step away */ yw = Math.atan2(dx, dz); pw = Math.atan2(dy, Math.hypot(dx, dz)); }
  if (m.nukeT > 0 && m.faceYaw !== undefined && isPuppet(m) && !(m.nukeAim && m.nukeAim.alive) && !V.who && m.aimPit === undefined) yw = m.faceYaw;
  const rel = angDiff(m.yaw, yw), lo = nuke ? 0.1 : 0.22, hi = nuke ? 0.16 : 0.85; if (Math.abs(rel) > hi) V.turn = 1; else if (Math.abs(rel) < lo) V.turn = 0;
  const wt = V.turn && m.aimPit === undefined /* online: the body's turn comes from the other PC */ ? clamp(rel * 2.5, -1, 1) * 1.35 / Math.pow(sz, 1.7) : 0; V.tr = damp(V.tr, wt, 5 / sz, dt); m.yaw += V.tr * dt; m.anim.turn = damp(m.anim.turn, clamp(V.tr * 0.5, -1, 1), 6, dt);   /* the feet follow */
  const hs = 3.3 / sz, k = 1 - Math.exp(-10 / sz * dt); V.yaw += clamp(angDiff(V.yaw, yw) * k, -hs * dt, hs * dt); V.pit += clamp((clamp(pw, AIM.dn, AIM.up) - V.pit) * k, -hs * 0.8 * dt, hs * 0.8 * dt);
  const r2 = angDiff(m.yaw, V.yaw); V.yaw = m.yaw + clamp(r2, -AIM.side, AIM.side); return true;
}
/** the heat ray catches: called by Monster.updateAbilities while breathOn; false while it still draws breath */
export function ignite(m) {
  const V = state(m); if (V.lit) return true; const G = m.game, R = m.R, o = m.mouthPos, k = clamp(m.breathT / drawT(m), 0, 1);
  G.fx.glow(o.x, o.y, o.z, R * (0.25 + 0.75 * k * k), 0.07, m.pal.glowHex, 0.8 + 1.6 * k); if (Math.random() < 0.5) { const a = Math.random() * TAU, b = Math.random() * 2 - 1, q = 1.1 * R; G.fx.streak(o.x + Math.cos(a) * q, o.y + b * 0.7 * q, o.z + Math.sin(a) * q, -Math.cos(a) * q * 5, -b * 3.5 * q, -Math.sin(a) * q * 5, 0.07 * R, 0.2, m.pal.glowHex); }
  if (m.breathT < drawT(m) || V.w < 0.98) return false;
  V.lit = true; V.kick = 1; V.len = 0.4 * R; V.tickT = 0; V.lim = 1e9; V.cT = -9; V.pc = false; G.sndBeam(m, true); const d = dirOf(V); G.fx.flash(o.x + d.x * 0.2 * R, o.y + d.y * 0.2 * R, o.z + d.z * 0.2 * R, (0.6 + 0.3 * beamK(m)) * R, 0xffffff); if (!(m.swim && m.swim.on)) G.fx.dust(m.x - d.x * R, m.y + 0.1 * R, m.z - d.z * R, 0.7 * R, 4, 0xb8ae9c, 0.5); if (m.isPlayer) G.fx.addShake(0.35); return true;
}
/** the beam is over (let go, out of heat, hit): the smoke that stays */
export function quench(m) { const V = m.mv; if (!V) return; if (V.lit) V.smoke = 1.3 * sizeT(m); V.lit = false; m.beam = null; }
const dirOf = (V) => { const c = Math.cos(V.pit), d = V.d; d.x = Math.sin(V.yaw) * c; d.y = Math.sin(V.pit); d.z = Math.cos(V.yaw) * c; return d; };
/** the line an atomic breath is fired along */
export const aimDir = (m) => dirOf(state(m));

// ------------------------------------------------------------------------------------------------ the beam in the world
let _m = null, _V = null, _n = 0, _w = 0; const _ent = (e) => {
  const m = _m, V = _V, d = V.d, o = m.mouthPos, len = V.len; if (_n <= 0 || !e.alive || e.abs || e.indoor || e.furn || e.size > m.maxSize * 2.5 || e.size < m.minSize && (e.k.cat === 'life' || e.k.ai === 'static')) return;
  const hx = e.x - o.x, hy = e.y + 0.5 * e.size - o.y, hz = e.z - o.z, t = clamp(hx * d.x + hy * d.y + hz * d.z, 0, len), px = o.x + d.x * t, py = o.y + d.y * t, pz = o.z + d.z * t; if (Math.hypot(e.x - px, e.z - pz) > _w + e.r * 0.5 || e.y > py + _w || e.y + e.size < py - _w) return; _n--; m.game.blast(e, m);
};
function beamTick(m, dt) {
  const V = m.mv, G = m.game, R = m.R, L = Math.max(1, m.lvl.breath), o = m.mouthPos, d = dirOf(V), w = beamW(m), w0 = 0.3 * R + 0.8 * UNIT.u + 0.12 * R * (L - 1) / 3 /* the width it had before: the houses it eats a second are reckoned by it */, q3 = Math.max(1, Math.pow(w / w0, 3.5)) /* a bite grows in all three directions */, max = rayLen(m), H = V.hit, sub = o.y < SEA - 0.05 * R;
  V.tickT -= dt; const tick = V.tickT <= 0; if (tick) V.tickT = Math.max(V.tickT + 0.09, 0);
  castRay(G, m, o, d, 0.15 * R, max, H, tick ? Math.max(3 * UNIT.u, m.maxSize * 2.5) : 0, 0.3 * w); if (tick) { V.lim = H.kind === K.thing ? H.t : 1e9; } else if (V.lim < H.t) { H.t = V.lim; H.kind = K.thing; H.x = o.x + d.x * H.t; H.y = o.y + d.y * H.t; H.z = o.z + d.z * H.t; }
  const C = G.clash; if (C && C.t > 0 && (C.a === m || C.b === m)) { const t = (C.x - o.x) * d.x + (C.y - o.y) * d.y + (C.z - o.z) * d.z; if (t > 0 && t < H.t) { H.t = t; H.kind = K.none; H.x = C.x; H.y = C.y; H.z = C.z; H.who = null; V.clash = true; } } else V.clash = false;   /* two beams meet: both end in the knot of light */
  V.len = Math.min(H.t, V.len + 75 * R * dt); const there = V.len >= H.t - 1e-3 && (H.kind !== K.none || V.clash), B = V.beam; B.ox = o.x; B.oy = o.y; B.oz = o.z; B.dx = d.x; B.dy = d.y; B.dz = d.z; B.len = V.len; B.w = w; B.k = beamK(m); B.kind = there ? H.kind : 0; B.x = H.x; B.y = H.y; B.z = H.z; m.beam = B;
  const vw = beamR(m); if (G.fx.rays) G.fx.rays.draw(m, o, d, V.len, vw, m.pal.glowHex, clamp(0.25 + V.f, 0, 1), there, beamK(m));
  G.fx.glow(o.x + d.x * 0.12 * R, o.y + d.y * 0.12 * R, o.z + d.z * 0.12 * R, vw * 1.5, 0.06, m.pal.glowHex, 1.2); if (m.isPlayer) G.fx.addShake(0.08 + 0.05 * Math.min(1, R / 40));
  if (there) impact(m, V, H, d, vw, dt, sub);
  if (!tick) return; const T = 0.09;
  if (there && H.kind === K.monster && G.pvpOpen !== false) { const q = H.who; if (V.pvp(G)) {
    const lost = q.hurt(m, (0.05 + 0.016 * L) * m.mass * T, 'breath', 0, 0); if (lost > 0) { q.hit = Math.max(q.hit, 0.5); burnBody(q, m, H, d, w, T, 0.75 + 0.25 * L); const rr = clamp(R / Math.max(0.01, q.R), 0.15, 3), pk = 1.75 * q.R * Math.pow(rr, 1.2) * T * (1 + 0.15 * (L - 1)); q.kx += d.x * pk; q.kz += d.z * pk; } } }   /* SIZE BALANCE: the beam shoves a smaller rival back along it and barely moves a bigger one */
  const lev = G.sealife && G.sealife.lev; if (lev && lev.list.length) { lev.beam(m, o, d, V.len + 0.5 * w, w, 0.11 + 0.03 * L); if (there && H.kind === K.giant) burnBody(H.who, m, H, d, w, T, 0.75 + 0.25 * L); }
  _m = m; _V = V; _n = 26; _w = w; G.ents.query(o.x + d.x * V.len * 0.5, o.z + d.z * V.len * 0.5, V.len * 0.5 + w + 8 * UNIT.u, _ent); _m = _V = null;
  if (G.destroy && G.destroy.abil) { const ab = G.destroy.abil, wall = there && H.kind === K.building, mv = Math.hypot(H.x - V.cx, H.y - V.cy, H.z - V.cz), due = G.t - V.cT > (L >= 3 ? 0.08 : L === 2 ? 0.17 : 0.26) * q3;
    if (wall) {   /* a held beam digs, a bite at a time; a swept one draws a cut without gaps: along one wall, bites of the old, slimmer width all the way since the last one, together no more than one of them took; when it leaps to another house it finishes the old cut and starts the new one at once */
      const dt0 = G.t - V.cT, turned = Math.hypot(d.x - V.qx, d.y - V.qy, d.z - V.qz) * H.t > 0.35 * w0 /* the hole of a held beam only gets deeper: that is no sweep */, leap = turned && Math.hypot(H.x - V.px, H.y - V.py, H.z - V.pz) > 2.5 * w0, nib = (x, y, z, r) => { const sx = x - o.x, sy = y - o.y, sz = z - o.z, l = Math.hypot(sx, sy, sz) || 1; _S.x = sx / l; _S.y = sy / l; _S.z = sz / l; ab.breath(m, o, _S, l + 0.35 * w, r, L, Math.max(0.1 * R, l - 0.6 * r)); };
      const cut = (x, y, z) => { const ex = x - V.cx, ey = y - V.cy, ez = z - V.cz, e = Math.hypot(ex, ey, ez); const B = clamp(dt0 / 0.085, 1, q3); /* what the time since the last bite allows */ let n = 1, r = w0 * Math.cbrt(B); while (n < 6 && e / n > 1.3 * r) { n++; r = w0 * Math.cbrt(B / n); } for (let i = 1; i <= n; i++) nib(V.cx + ex * i / n, V.cy + ey * i / n, V.cz + ez * i / n, r); };
      if (leap && V.cT > 0 && dt0 < 2 && V.pc) { if (Math.hypot(V.px - V.cx, V.py - V.cy, V.pz - V.cz) > 0.5 * w0) cut(V.px, V.py, V.pz); nib(H.x, H.y, H.z, w0); V.cT = G.t; V.cx = H.x; V.cy = H.y; V.cz = H.z; }
      else if (turned && mv > 0.7 * w0 && dt0 > 0.085 && V.pc) { cut(H.x, H.y, H.z); V.cT = G.t; V.cx = H.x; V.cy = H.y; V.cz = H.z; }
      else if (due) { V.cT = G.t; V.cx = H.x; V.cy = H.y; V.cz = H.z; ab.breath(m, o, d, H.t + 0.35 * w, w, L, Math.max(0.1 * R, H.t - 0.6 * w)); V.pc = true; }
      V.px = H.x; V.py = H.y; V.pz = H.z; if (V.cT === G.t) { V.qx = d.x; V.qy = d.y; V.qz = d.z; } }
    if (!ab.space && (H.kind === K.ground || H.kind !== K.sea && !m.inWater) && ab.nearPlayer(m.x, m.z)) {   /* over water the end of the beam makes the steam, not its whole length */ const rb = Math.max(1.4 * UNIT.u, 0.85 * w); ab.groundBurn(m, o, d, V.len + 0.4 * rb, max, rb, Math.max(1.6 * UNIT.u, rb)); } }
}
/** what the end of the beam looks like where it stands */
function impact(m, V, H, d, vw, dt, sub) {
  const G = m.game, F = G.fx, R = m.R, x = H.x - d.x * 0.25 * vw, y = H.y - d.y * 0.25 * vw, z = H.z - d.z * 0.25 * vw, kd = H.kind; F.glow(x, y, z, vw * 1.7, 0.06, 0xffffff, 0.8); F.glow(x, y, z, vw * 3.4, 0.08, kd === K.sea ? 0xbfe8ff : m.pal.glowHex, 0.45);
  V.fxT -= dt; if (V.fxT > 0) return; V.fxT = 0.045; const s = Math.min(3.2 * UNIT.u + 0.12 * R, 0.55 * vw + 0.3 * UNIT.u);
  if (sub) { const W = G.waterfx; if (W && W.bubbles && Math.random() < 0.6) W.bubbles(x, y, z, vw, 5, -d.x * R, R, -d.z * R); return; }
  if (kd === K.sea) { const W = G.waterfx; if (W && W.steam) W.steam(x, z, vw * 1.6); else F.steam(x, SEA + 0.1 * vw, z, vw * 1.6, 3); return; }
  F.sparks(x, y, z, s, 5, kd === K.monster || kd === K.giant ? 0xffd0a0 : 0xffb866); if (kd === K.building || kd === K.thing || kd === K.ground) { rayBurn(G, m, x, y, z, d, vw, kd === K.building); F.embers(x, y, z, vw * 0.8, 3); if (Math.random() < 0.6) F.chips(x, y, z, Math.min(3 * UNIT.u, 0.35 * vw), 2, 0x8d867c, -d.x, -d.z, 7 * UNIT.u + 0.8 * R); if (Math.random() < 0.45) F.smoke(x, y + 0.4 * vw, z, vw * 0.9, 1, 0x3a3632); }
  else if (kd === K.monster || kd === K.giant) { if (Math.random() < 0.5) F.fire(x, y, z, vw * 0.55, 1); if (Math.random() < 0.4) F.smoke(x, y + 0.3 * vw, z, vw * 0.7, 1, 0x2a2422); }
}
/** Monster.update, last: on the finished pose */
export function moveAfter(m, dt, pvp) {
  const V = m.mv; if (V) { V.pvp = pvp; if (m.breathOn && V.lit) beamTick(m, dt); else if (m.beam && !m.breathOn) m.beam = null;
    if (V.smoke > 0 && !m.breathOn && !(m.swim && m.swim.sub) && (V.smT = (V.smT || 0) - dt) <= 0) { V.smT = 0.07; const o = m.mouthPos, R = m.R; m.game.fx.smoke(o.x, o.y + 0.05 * R, o.z, 0.2 * R, 1, 0x4a4642); } }
  if (m.sw) sweepAfter(m, dt, pvp);
}

// ------------------------------------------------------------------------------------------------ bones
const _q = Q4(), _pq = Q4(), _gq = Q4(), _iq = Q4(), _ax = V3(), _a = V3(), _b = V3(), _c = V3(), _e = new THREE.Euler(), _mi = new THREE.Matrix4(), UP = V3().set(0, 1, 0);
/** the orientation of a bone's parent in the scene of its creature */
function parentQ(b, c, out) { out.identity(); let p = b.parent; while (p && p !== c.scene) { out.premultiply(p.quaternion); p = p.parent; } return out; }
/** turn a bone about an axis of the scene (x, y, z), whatever the pose of the bones over it */
function turn(c, b, x, y, z, a) { if (!b || Math.abs(a) < 1e-4) return; parentQ(b, c, _pq).invert(); _ax.set(x, y, z).applyQuaternion(_pq); b.quaternion.premultiply(_q.setFromAxisAngle(_ax, a)); }
const PRE = { deepmaw: [['spine_1', 0.08], ['spine_2', 0.13], ['chest', 0.17], ['neck_1', 0.22], ['neck_2', 0.18], ['head', 0.22]], gormaul: [['spine_1', 0.1], ['spine_2', 0.17], ['chest', 0.22], ['neck_1', 0.18], ['neck_2', 0.13], ['head', 0.2]], skritch: [['spine_2', 0.08], ['chest', 0.15], ['neck_1', 0.26], ['neck_2', 0.24], ['head', 0.27]], ferrox: [['spine_1', 0.16], ['spine_2', 0.18], ['chest', 0.16], ['neck_1', 0.17], ['neck_2', 0.13], ['head', 0.2]] };
const POST = [['neck_1', 0.3], ['neck_2', 0.3], ['head', 0.4]];
/** the axis of the open mouth (jaw joint to mouth) onto the line of the beam: the angle between them is measured on the posed bones and shared out over the chain, so it holds for every species and pose */
function aimPose(S, c, M, mon, V, k, chain) {
  const a = c.side.anchor_mouth, B = c.bones, jb = B.jaw || B.head, G = M.group; if (!a || !jb) return; G.updateMatrixWorld(true); _mi.copy(G.matrixWorld).invert(); _a.setFromMatrixPosition(jb.matrixWorld).applyMatrix4(_mi); _b.setFromMatrixPosition(a.matrixWorld).applyMatrix4(_mi).sub(_a).normalize();
  const d = dirOf(V), r = G.rotation; _a.set(d.x, d.y, d.z).applyQuaternion(_gq.setFromEuler(_e.set(r.x, mon.yaw + (mon.spinOff || 0), r.z, 'YXZ')).invert());   /* the beam's line in the body's frame (js/swim.js pitches and rolls a swimmer) */
  const an = _b.angleTo(_a) * k; if (an < 1e-4) return; const ax = _c.crossVectors(_b, _a); if (ax.lengthSq() < 1e-10) return; ax.normalize(); G.getWorldQuaternion(_gq).invert();
  for (const [n, w] of chain) { const b = B[n]; if (!b) continue; b.parent.getWorldQuaternion(_pq).premultiply(_gq).invert(); _ax.copy(ax).applyQuaternion(_pq); b.quaternion.premultiply(_q.setFromAxisAngle(_ax, an * w)); }   /* all about one axis: the shares add up */
}
/** before the springs and the feet (js/weight.js weightPose): the stance */
export function movePre(S, c, M, st, dt) {
  const mon = S.mon, V = mon && mon.mv, sw = mon && mon.sw; S.mvK = V && V.w > 0 && mon.alive && !(mon.downed > 0) ? smoothstep(0, 1, V.w) : 0; S.mvz = 0; if (S.mvK > 0) stance(S, c, M, st, mon, V, dt); if (sw && mon.alive) coilPose(S, c, M, st, mon, sw, dt);
}
/** after them: what the springs added is taken out of the line again */
export function movePost(S, c, M, st, dt) { if (S.mvK > 0.001 && (S.lod || 0) < 2) aimPose(S, c, M, S.mon, S.mon.mv, S.mvK, POST); }
function stance(S, c, M, st, mon, V, dt) {
  const B = c.bones, k = S.mvK, sp = c.sp, land = 1 - (S.sw || 0), inh = V.inh * k, f = V.f * k, kc = V.kick * k, t = st.t || 0, sz = sizeT(mon), tr = f * (0.6 + 0.8 * V.kick) * 0.011 * (Math.sin(t * 71) + 0.6 * Math.sin(t * 113 + 1)), X = (n, a) => turn(c, B[n], 1, 0, 0, a);
  // breath in: the back arches, the chest fills; out: it leans into the push of the beam, the kick throws it back
  X('spine_1', -0.05 * inh + 0.05 * f - 0.05 * kc); X('spine_2', -0.11 * inh + 0.04 * f - 0.07 * kc); X('chest', -0.1 * inh - 0.05 * kc + tr); X('neck_1', 0.1 * inh);
  if (land > 0.01) { const q = land; B.hips.position.y -= (0.05 * inh + 0.085 * f + 0.05 * kc) * q * (sp === 'ferrox' ? 1.35 : 1); S.mvz = (-0.05 * f - 0.13 * kc) * q; if (sp === 'skritch') { X('hips', 0.05 * f * q); X('spine_1', 0.14 * k * q); X('spine_2', -0.05 * k * q); } if (sp === 'ferrox') X('hips', 0.09 * f * q); }
  if (!c.ri.quad && land > 0.01) for (const s of ['L', 'R']) { const g = s === 'L' ? 1 : -1, u = B['upperarm_' + s], a = B['forearm_' + s], j = c.ri.elbow; if (u) { u.rotation.x += (0.5 * inh + (sp === 'ferrox' ? 0.75 : 0.35) * f) * land; u.rotation.z += g * (0.35 * inh + (sp === 'ferrox' ? 0.35 : 0.42) * f + tr * 2) * land; } if (a) a.rotation[j.ax] += j.k * (0.35 * inh + 0.5 * f) * land; }   /* arms spread and back, braced */
  aimPose(S, c, M, mon, V, k, PRE[sp] || PRE.deepmaw);
}

// ------------------------------------------------------------------------------------------------ the sweep
/** seconds: wind-up, turn, follow-through */
export function sweepTime(m) { const s = 0.62 * Math.pow(Math.max(1, met(m)) / 4, 0.42) * (m.palKey === 'gormaul' ? 1.05 : m.palKey === 'skritch' ? 0.88 : 1), T1 = clamp(s, 0.42, 2.2); return { T0: 0.6 * T1, T1, T2: 0.8 * T1 }; }
export function sweepStart(m) {
  const T = sweepTime(m), G = m.game, k = m.palKey === 'ferrox' ? 'torso' : m.palKey === 'gormaul' ? 'arms' : 'tail', I = m.in, il = Math.hypot(I.x, I.z); let side = m.swSide = -(m.swSide || 1), best = null, bd = 1e9;
  for (const o of G.monsters) { if (o === m || !o.alive || o.intro > 0 || o.swallowed) continue; const d = Math.hypot(o.x - m.x, o.z - m.z) - 0.5 * o.R; if (d < 4 * m.R && d < bd) { bd = d; best = o; } }
  if (best) { const a = angDiff(m.yaw, Math.atan2(best.x - m.x, best.z - m.z)); if (Math.abs(a) > 0.15) side = a > 0 ? -1 : 1; }   /* the way round that brings the tail to it on the faster half of the turn */
  else if (il > 0.2) { const a = angDiff(m.yaw, Math.atan2(I.x, I.z)); if (Math.abs(a) > 0.4) side = a > 0 ? 1 : -1; }
  m.sw = { t: 0, ...T, T: T.T0 + T.T1 + T.T2, kind: k, side, th: 0, om: 0, bias: 0, hold: 0, u: 0, ph: 0, n: 0, hit: [], lev: false, p: new Float32Array(18), q: new Float32Array(18), np: 0, fresh: true, whoosh: false, splash: false, eT: 0, adv: best ? clamp((Math.hypot(best.x - m.x, best.z - m.z) - 0.5 * best.R) / m.R - REACH[m.palKey] , 0, 1.4) : k === 'torso' ? 0.4 : 0.8, rem: TAU, vx: 0, vz: 0, stepT: 0 };
  m.whirlT = m.sw.T; m.breathOn && (m.breathOn = false, G.sndBeam(m, false), quench(m)); if (m.isPlayer || m.R > 6 * UNIT.u) G.sfx('hurt', m.x, m.z, 0.3, m.R * 1.2, m); return true;
}
/** the angle of the body (0 .. 1 turn), wound back first, past the end and back at the last */
const COIL = 0.34, OVER = 0.13;
export function sweepTick(m, dt) {
  const s = m.sw; if (!s) return; if (m.whirlT <= 0 || m.stun > 0 || m.downed > 0 || m.caught || m.air) { sweepEnd(m); return; }
  if (s.hold > 0) { s.hold -= dt; dt *= 0.08; } s.t += dt; const t = s.t, I = m.in, il = Math.hypot(I.x, I.z), th0 = s.th; if (t < s.T0 + 0.7 * s.T1 && il > 0.2) s.bias = damp(s.bias, clamp(angDiff(m.yaw, Math.atan2(I.x, I.z)), -0.7, 0.7), 4, dt);   /* steering: the turn ends facing where the player pushes */
  const end = TAU * s.side + s.bias; if (t < s.T0) { s.ph = 0; s.u = t / s.T0; s.th = -COIL * s.side * smoothstep(0, 0.8, s.u); } else if (t < s.T0 + s.T1) { s.ph = 1; s.u = (t - s.T0) / s.T1; const v = s.u, e = v * v * (3 - 2 * v) * 0.55 + 0.45 * smoothstep(0.08, 0.86, v); s.th = -COIL * s.side + (end + (COIL + OVER) * s.side) * e; } else { s.ph = 2; s.u = clamp((t - s.T0 - s.T1) / s.T2, 0, 1); s.th = end + OVER * s.side * (1 - smoothstep(0, 0.7, s.u)); }
  s.om = dt > 1e-6 ? (s.th - th0) / dt : s.om; s.rem = Math.abs(end - s.th); m.whirlT = Math.max(1e-3, s.T - t); m.spinOff = s.kind === 'torso' ? 0 : s.th;
  if (!s.whoosh && s.ph === 1 && s.u > 0.12) { s.whoosh = true; m.game.sfx('whirl', m.x, m.z, 0.95, m.R); }
  if (t >= s.T) sweepEnd(m);
}
function sweepEnd(m) { const s = m.sw; if (!s) return; if (s.kind !== 'torso') { pivotOff(m); m.x += m.mox || 0; m.z += m.moz || 0; m.yaw += angDiff(0, m.spinOff); } m.spinOff = 0; m.mox = m.moz = 0; m.sw = null; m.whirlT = 0; }
/** forward pace of the step into the blow (radii per second): it closes just the gap that tail or fist cannot reach (adv), from the end of the wind-up to the moment the blow comes round to the front */
export const sweepStep = (m) => { const s = m.sw; if (!s || !(s.adv > 0)) return 0; const a = 0.5 * s.T0, T = 0.5 * s.T0 + 0.42 * s.T1, x = (s.t - a) / T; return x <= 0 || x >= 1 ? 0 : s.adv * 0.5 * Math.PI / T * Math.sin(Math.PI * x); };
/** how far ahead of the monster's point tail or fist passes (radii; measured on the posed models) */
const REACH = { deepmaw: 0.95, gormaul: 1.1, skritch: 1.5, ferrox: 1.0 };
/** the body turns about its hips, not about the point of the game ahead of them (Slot.shift): what the model is set aside by */
export function pivotOff(m) { const s = m.sw; if (!s || !m.spinOff) { m.mox = m.moz = 0; return; } const h = (m.model.hipZ || 0) * m.R, a = m.yaw, b = a + m.spinOff; m.mox = h * (Math.sin(a) - Math.sin(b)); m.moz = h * (Math.cos(a) - Math.cos(b)); }
function coilPose(S, c, M, st, mon, s, dt) {
  const B = c.bones, sd = s.side, land = 1 - (S.sw || 0), w1 = s.ph === 0 ? smoothstep(0, 0.7, s.u) : 0, w2 = s.ph === 1 ? 1 : 0, w3 = s.ph === 2 ? 1 - smoothstep(0, 0.8, s.u) : 0, on = Math.max(w1, w2, w3), omK = clamp(Math.abs(s.om) * s.T1 / 10, 0, 1), Yw = (n, a) => turn(c, B[n], 0, 1, 0, a), X = (n, a) => turn(c, B[n], 1, 0, 0, a), low = w1 + 0.55 * w2 + 0.4 * w3; S.swK = damp(S.swK || 0, on, 14, dt);
  M.hipZ = c.scene.position.z + B.hips.position.z * (c.scene.scale.x || 1); B.hips.position.y -= 0.13 * low * land; const lead = s.ph === 0 ? w1 : s.ph === 1 ? 1 - smoothstep(0.45, 0.95, s.u) : 0;   /* the head turns first and arrives first: it looks for its target over the shoulder */
  if (s.kind === 'torso') {   /* FERROX: the whole upper body turns on the hips */
    for (const q of ['L', 'R']) { const g = q === 'L' ? 1 : -1, u = B['upperarm_' + q], a = B['forearm_' + q], j = c.ri.elbow; if (u) { u.rotation.x *= 1 - 0.8 * S.swK; u.rotation.z += g * 1.05 * S.swK; } if (a) a.rotation[j.ax] *= 1 - 0.9 * S.swK; } turn(c, B.spine_1, 0, 1, 0, s.th); X('spine_2', 0.12 * on); Yw('neck_1', 0.2 * lead * sd); Yw('head', 0.25 * lead * sd); }
  else {
    turn(c, B.hips, 0, 0, 1, -0.1 * sd * omK * land); X('spine_1', 0.1 * low); Yw('spine_1', 0.1 * lead * sd); Yw('spine_2', 0.14 * lead * sd); Yw('chest', 0.12 * lead * sd); Yw('neck_1', 0.3 * lead * sd); Yw('neck_2', 0.24 * lead * sd); Yw('head', 0.32 * lead * sd); X('neck_1', -0.12 * on);
    if (s.kind === 'tail') { if (land > 0.01 && !c.ri.quad) for (const q of ['L', 'R']) { const u = B['upperarm_' + q]; if (u) u.rotation.z += (q === 'L' ? 1 : -1) * 0.55 * on * land; }
      const tl = c.tail, n = tl.length; let lag = s.ph === 0 ? 0.075 * w1 : s.ph === 1 ? 0.075 - 0.19 * smoothstep(0.0, 0.35, s.u) + 0.17 * smoothstep(0.5, 1, s.u) : 0.055 * w3; lag *= 10 / n; for (let i = 0; i < n; i++) { const v = i / Math.max(1, n - 1); tl[i].rotation.y += sd * lag * (0.6 + 0.8 * v); tl[i].rotation.x += (i < 2 ? 0.17 : -0.012 * 10 / n) * S.swK * land; }
      /* and really off the ground, whatever the body does with its hips: the height of the outer half is measured on the posed bones and the root of the tail raised until it is right */
      const mb = M.mvB; if (S.tls !== s) { S.tls = s; S.tlf = S.tlm !== undefined ? S.tlm : mon.palKey === 'skritch' ? 0.42 : 0.12; } if (s.ph === 1 && s.u > 0.6) S.tlm = S.tlf; if (mb && M.mvC === c && mb.length === 5 && land > 0.5) { const y = (mb[2].matrixWorld.elements[13] + mb[4].matrixWorld.elements[13]) / 2, e = 0.75 - (y - mon.y) / Math.max(1e-6, mon.R); S.tlf = clamp((S.tlf || 0) + clamp(e, -0.6, 0.6) * Math.min(0.2, 0.8 * dt / Math.max(0.3, s.T0)), -0.1, 1.1); } const tf = (S.tlf || 0) * S.swK * land; if (tf) for (let i = 0; i < 3 && i < n; i++) turn(c, tl[i], 1, 0, 0, tf / 3); } }   /* the tail: wound up, dragged behind the turn, whipped past it; carried off the ground */
  // the bones that strike
  if (M.mvB === undefined || M.mvC !== c) { M.mvC = c; const t = c.tail, n = t.length, g = (n0) => B[n0]; M.mvB = s.kind === 'tail' && n ? [0.3, 0.5, 0.7, 0.87, 1].map((f) => t[Math.round(f * (n - 1))]) : [g('forearm_L'), g('hand_L'), g('forearm_R'), g('hand_R')].filter(Boolean); }
}
const _E = { m: null, s: null, a0: 0, a1: 0, x: 0, z: 0, r: 0, t: 0 };
const _sweepEnt = (e) => {
  const m = _E.m, s = _E.s, R = m.R; if (!e.alive || e.abs || e.indoor || e.furn || e.size > m.maxSize * 4 || e.k.ai === 'jet' || (e.size <= m.maxSize * 0.3 && e.k.cat === 'life')) return; const dx = e.x - _E.x, dz = e.z - _E.z, d = Math.hypot(dx, dz) || 1; if (d > _E.r + 0.4 * e.r || d < 0.5 * R || e.y > m.y + 1.4 * R) return;
  let a = (Math.atan2(dx, dz) - _E.a0) * s.side; a -= Math.floor(a / TAU) * TAU; if (a > _E.a1) return; const tx = dz / d * s.side, tz = -dx / d * s.side, G = m.game, v = Math.min(3.2, Math.abs(s.om)) * d;
  if (e.size > m.maxSize && e.k.cat !== 'life' && shoveEntity(G, e, m, tx * 0.85 + dx / d * 0.4, tz * 0.85 + dz / d * 0.4, 3.2, 0.5 * v)) return; G.ents.launch(e, tx * 0.85 * v + dx / d * 0.35 * v, 0.25 * v + 3 * UNIT.u, tz * 0.85 * v + dz / d * 0.35 * v, 5, m);
};
function sweepAfter(m, dt, pvp) {
  const s = m.sw, G = m.game, R = m.R, M = m.model, g = M.group, B = M.mvB, q = s.q, p = s.p; let n = 0; if (s.ph === 0) { s.fresh = true; return; } p.set(q);
  if (B && B.length && M.hipZ !== undefined) { g.updateMatrixWorld(true); for (const b of B) { const e = b.matrixWorld.elements; q[n * 3] = e[12]; q[n * 3 + 1] = e[13]; q[n * 3 + 2] = e[14]; n++; } if (s.kind === 'tail') { const i = (n - 1) * 3, k = 0.55; for (let j = 0; j < 3; j++) q[i + j] += (q[i + j] - q[i - 3 + j]) * k; } }
  else { const a = m.yaw + (s.kind === 'torso' ? s.th : m.spinOff) + (s.kind === 'tail' ? Math.PI : 0); for (let i = 0; i < 5; i++) { const r = (s.kind === 'tail' ? 0.9 + 0.45 * i : 0.5 + 0.25 * i) * R; q[i * 3] = m.x + (m.mox || 0) + Math.sin(a) * r; q[i * 3 + 1] = m.y + 0.6 * R; q[i * 3 + 2] = m.z + (m.moz || 0) + Math.cos(a) * r; } n = 5; }   /* no GLB: the line of the tail */
  s.np = n; if (s.fresh) { s.fresh = false; p.set(q); return; } const spd = Math.abs(s.om) * s.T1; if (spd < 1.6 || dt < 1e-6) return;
  const L = Math.max(1, m.lvl.whirl), wet = m.inWater && !(m.swim && m.swim.sub);
  // rivals: the swept path of every point, in small steps
  if (pvp(G)) for (const o of G.monsters) { if (o === m || !o.alive || o.intro > 0 || o.swallowed || s.hit.includes(o)) continue; if (Math.hypot(o.x - m.x, o.z - m.z) > 6 * R + o.R) continue; const rr = 0.52 * o.R + 0.17 * R; let at = -1, u = 0;
    for (let k = 1; k <= 4 && at < 0; k++) { u = k / 4; for (let i = n - 1; i >= 0; i--) { const j = i * 3, x = lerp(p[j], q[j], u), y = lerp(p[j + 1], q[j + 1], u), z = lerp(p[j + 2], q[j + 2], u); if (y > o.y + 2.1 * o.R + 0.2 * R || y < o.y - 0.35 * R) continue; let d = Math.hypot(x - o.x, z - o.z); if (o.model && o.model.hipZ) d = Math.min(d, Math.hypot(x - o.x - Math.sin(o.yaw) * o.model.hipZ * 0.7 * o.R, z - o.z - Math.cos(o.yaw) * o.model.hipZ * 0.7 * o.R)); if (d < rr) { at = i; break; } } }
    if (at >= 0) strike(m, s, o, at * 3, u, L); }
  const lev = G.sealife && G.sealife.lev; if (!s.lev && lev && lev.list.length && m.inWater) for (let i = n - 1; i >= 0 && !s.lev; i -= 2) if (lev.struck(m, q[i * 3], q[i * 3 + 1], q[i * 3 + 2], (m.swim && m.swim.sub ? 1.3 : 0.8) * R /* the water the tail throws counts too: a giant right in front of a diver was missed */, 1.8, 'whirl')) { s.lev = true; s.hold = 0.05 * sizeT(m); }
  // cars, trees, poles: the sector the tail has just passed
  { const cx = m.x + (m.mox || 0) + Math.sin(m.yaw + m.spinOff) * (M.hipZ || 0) * R, cz = m.z + (m.moz || 0) + Math.cos(m.yaw + m.spinOff) * (M.hipZ || 0) * R, arms = s.kind === 'tail' ? 1 : 2; for (let h = 0; h < arms; h++) { const i = (arms === 1 ? n - 1 : h ? n - 1 : 1) * 3, a0 = Math.atan2(p[i] - cx, p[i + 2] - cz), a1 = Math.atan2(q[i] - cx, q[i + 2] - cz); let da = (a1 - a0) * s.side; da -= Math.floor(da / TAU) * TAU; if (da > 2) continue; _E.m = m; _E.s = s; _E.a0 = a0; _E.a1 = da + 0.05; _E.x = cx; _E.z = cz; _E.r = Math.hypot(q[i] - cx, q[i + 2] - cz) + 0.15 * R; G.ents.query(cx, cz, _E.r + 6 * UNIT.u, _sweepEnt); } _E.m = _E.s = null; }
  { const i = (n - 1) * 3; if (G.killProjectilesNear) G.killProjectilesNear(q[i], q[i + 1], q[i + 2], 1.1 * R); }
  if (G.destroy && G.destroy.abil) s.n += G.destroy.abil.whirl(m, L, dt, p, q, n, s) || 0;
  if (wet) { const W = G.waterfx, i = (n - 1) * 3, x = q[i], z = q[i + 2], vx = (q[i] - p[i]) / dt, vz = (q[i + 2] - p[i + 2]) / dt, v = Math.hypot(vx, vz) || 1; if (W && W.spray && q[i + 1] < SEA + 1.2 * R) { W.spray(x, z, 0.5 * R, 5, 1.3, vx / v, vz / v, 0.55); W.spray((x + m.x) / 2, (z + m.z) / 2, 0.35 * R, 2, 0.9, vx / v, vz / v, 0.6); if (W.foam) W.foam(x, z, 0.6 * R, 2, 0.6); if (!s.splash && s.u > 0.4) { s.splash = true; if (W.splash) W.splash(x, z, 0.8 * R, 0.9); G.sfx('splash', x, z, 0.8, R); } } }
}
/** the blow: once per target */
function strike(m, s, o, i, u, L) {
  const G = m.game, R = m.R, p = s.p, q = s.q, x = lerp(p[i], q[i], u), y = lerp(p[i + 1], q[i + 1], u), z = lerp(p[i + 2], q[i + 2], u); s.hit.push(o); let tx = q[i] - p[i], tz = q[i + 2] - p[i + 2]; const tl = Math.hypot(tx, tz) || 1; tx /= tl; tz /= tl; const ox = o.x - m.x, oz = o.z - m.z, ol = Math.hypot(ox, oz) || 1; let dx = tx * 0.86 + ox / ol * 0.42, dz = tz * 0.86 + oz / ol * 0.42; const dl = Math.hypot(dx, dz) || 1; dx /= dl; dz /= dl;
  const k = clamp(Math.abs(s.om) * s.T1 / 9, 0.45, 1), got = o.hurt(m, (0.085 + 0.03 * L) * m.mass * k, 'whirl', 0, 0); if (!(got > 0)) return; const rr = clamp(Math.pow(R / Math.max(1e-6, o.R), 1.4), 0.12, 2.2), v = 8.5 * R * k * rr; o.kx += dx * v; o.kz += dz * v; o.hit = 1;   /* thrown along the sweep, a bigger body hardly */
  o.stunFor(clamp(0.5 + 0.5 * rr, 0.35, 1.3)); s.hold = 0.055 * sizeT(m) * clamp(1.3 / rr, 0.6, 1.8); hitStop(G, 0.6 * k, false, m, o); const F = G.fx; F.flash(x, y, z, 0.3 * R, 0xffe2b8); F.sparks(x, y, z, Math.min(3 * UNIT.u + 0.05 * R, 0.4 * R), 12, 0xffe0b0); if (F.hitStar) F.hitStar(x, y, z, 0.6 * R, 0xfff0c8, dx, dz); F.dust(x, o.y + 0.2 * R, z, 0.7 * R, 6, 0xb8ae9c); G.sfx('hit', x, z, 1, R); G.sfx('thud', x, z, 1, Math.max(R, o.R)); if (m.isPlayer || o.isPlayer) F.addShake(0.75 * k);
}

/** the feet of a sweep (js/weight.js): 0..1, below 0.55 the foot stands. They step with the angle of the turn, one after the other, not with a clock */
export function sweepFoot(s, l) { if (s.ph === 0) return 0.1; const a = Math.max(0, s.th * s.side + COIL), P = 2.3, u = (a / P + (l.off ? 0.02 : 0.52)) % 1; return s.rem < 0.35 || s.ph === 2 ? Math.min(u, 0.3) : u; }
/** a foot comes down in the turn */
export function sweepFall(m, x, y, z) { const s = m.sw, G = m.game, R = m.R; if (!s || s.ph !== 1) return; G.sfx('thud', x, z, 0.5, R); if (!m.inWater) G.fx.dust(x, y + 0.08 * R, z, 0.4 * R, 2, 0xb8ae9c, 0.5); if (m.isPlayer && met(m) > 6) G.fx.addShake(0.12); }
