// AIM (owner: the moves lane, round 33): where a beam is pointed, and what it meets on the way.
//   castRay(G, m, o, d, t0, len, out, big)   the first thing on a line: ground, sea, standing cell of a building, monster, giant of the sea, large object. out { t, x, y, z, kind, who } (one of K)
//   playerAim(G, m, dt)                      once a step for the hero while a beam runs: G.aim.x, y, z = the world point under the middle of the picture
//   aimCam(G, dt, desired, look)             Game.updateCamera: while a beam runs the lens comes down beside the shoulder and looks where the player looks (up too), not at the hero's back
// The reticle is a small ring in the middle of the picture, only while a beam runs.
import * as THREE from 'three';
import { clamp, damp, lerp, smoothstep, angDiff, skU, UNIT } from './util.js';
import { SEA } from './world.js';
import { CELL, FH } from './building.js';
import { cellAt } from './camarm.js';

export const K = { none: 0, ground: 1, sea: 2, building: 3, monster: 4, giant: 5, thing: 6 };
export const AIM = { up: 1.13, dn: -0.87, side: 1.22, bias: 0.34, lo: -0.82 };   /* what neck and torso can do: 65 deg up, 50 deg down, 70 deg to the side; bias: the chase view looks down on the hero by about this much, the beam view starts level */
const _list = [], _sph = [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
const hasSea = (G) => { const w = G.world; return !!w && w.mode !== 'space' && w.hasSea !== false; };

/** a monster's body as four balls (chest, head, hips, legs), written into _sph: x, y, z, r */
function body(q) {
  const R = q.R, s = _sph, fx = Math.sin(q.yaw), fz = Math.cos(q.yaw), c = q.chest, h = q.mouthPos, lie = q.downed > 0 ? 0.35 : 1;
  s[0] = c.x; s[1] = c.y; s[2] = c.z; s[3] = 0.55 * R; s[4] = h.x - fx * 0.25 * R; s[5] = h.y; s[6] = h.z - fz * 0.25 * R; s[7] = 0.36 * R;
  s[8] = 2 * q.x - c.x * 1 - fx * 0.5 * R; s[9] = q.y + 0.85 * R * lie; s[10] = 2 * q.z - c.z * 1 - fz * 0.5 * R; s[11] = 0.58 * R; s[12] = q.x - fx * 0.5 * R; s[13] = q.y + 0.4 * R * lie; s[14] = q.z - fz * 0.5 * R; s[15] = 0.45 * R; return s;
}
/** distance along the ray to a body, or -1; pad: half the beam's width */
export function hitBody(q, o, d, pad = 0) {
  const s = body(q); let b = -1; for (let i = 0; i < 16; i += 4) { const x = s[i] - o.x, y = s[i + 1] - o.y, z = s[i + 2] - o.z, tc = x * d.x + y * d.y + z * d.z; if (tc < 0) continue; const r = s[i + 3] + pad, q2 = x * x + y * y + z * z - tc * tc; if (q2 > r * r) continue; const t = Math.max(0, tc - Math.sqrt(r * r - q2)); if (b < 0 || t < b) b = t; } return b;
}
/** the first standing cell of a building on the ray (cell to cell), or len */
function hitCells(b, o, d, t0, len) {
  const nx = b.nx, ny = b.ny, nz = b.nz; let ta = t0, tb = len;
  for (let a = 0; a < 3; a++) { const p = a === 0 ? o.x - b.x0 : a === 1 ? o.y - b.baseY : o.z - b.z0, v = a === 0 ? d.x : a === 1 ? d.y : d.z, hi = a === 0 ? nx * CELL : a === 1 ? ny * FH : nz * CELL; if (Math.abs(v) < 1e-9) { if (p < 0 || p > hi) return len; continue; } let u = -p / v, w = (hi - p) / v; if (u > w) { const q = u; u = w; w = q; } if (u > ta) ta = u; if (w < tb) tb = w; if (ta > tb) return len; }
  const e = ta + 1e-4, px = o.x + d.x * e - b.x0, py = o.y + d.y * e - b.baseY, pz = o.z + d.z * e - b.z0; let i = clamp(Math.floor(px / CELL), 0, nx - 1), j = clamp(Math.floor(py / FH), 0, ny - 1), k = clamp(Math.floor(pz / CELL), 0, nz - 1), t = ta;
  const si = d.x > 0 ? 1 : -1, sj = d.y > 0 ? 1 : -1, sk = d.z > 0 ? 1 : -1, ix = 1 / Math.max(1e-9, Math.abs(d.x)), iy = 1 / Math.max(1e-9, Math.abs(d.y)), iz = 1 / Math.max(1e-9, Math.abs(d.z));
  let tx = ta + (d.x > 0 ? (i + 1) * CELL - px : px - i * CELL) * ix, ty = ta + (d.y > 0 ? (j + 1) * FH - py : py - j * FH) * iy, tz = ta + (d.z > 0 ? (k + 1) * CELL - pz : pz - k * CELL) * iz;
  for (let n = 0; n < 400; n++) { if (b.cells[(j * nz + k) * nx + i]) return t; if (tx <= ty && tx <= tz) { t = tx; tx += CELL * ix; i += si; if (i < 0 || i >= nx) return len; } else if (ty <= tz) { t = ty; ty += FH * iy; j += sj; if (j < 0 || j >= ny) return len; } else { t = tz; tz += CELL * iz; k += sk; if (k < 0 || k >= nz) return len; } if (t > tb) return len; }
  return len;
}
let _qm = null, _qo = null, _qd = null, _qt = 0, _q0 = 0, _qe = null, _qs = 0;
const thing = (e) => {   /* a large object the beam cannot blast away: a ship, a monument, a helicopter for the crosshair */
  if (!e.alive || e.abs || e.indoor || e.furn || e.size < _qs) return; const x = e.x - _qo.x, z = e.z - _qo.z, y = e.y + 0.5 * e.size - _qo.y, t = x * _qd.x + y * _qd.y + z * _qd.z; if (t < _q0 || t > _qt) return;
  const px = _qo.x + _qd.x * t, py = _qo.y + _qd.y * t, pz = _qo.z + _qd.z * t; if (Math.hypot(e.x - px, e.z - pz) < e.r * 0.6 && py < e.y + e.size && py > e.y) { _qt = t; _qe = e; }
};
export function castRay(G, m, o, d, t0, len, out, big = 0, pad = 0) {
  let best = len, kind = K.none, who = null; const W = G.world, U = UNIT.u, R = m ? m.R : U;
  // the sea is a plane; the land is felt for in growing steps, then halved in
  if (hasSea(G) && o.y > SEA && d.y < -1e-5) { const t = (o.y - SEA) / -d.y; if (t >= t0 && t < best) { best = t; kind = K.sea; } }
  if (W && G.ents && d.y < 0.9) { const gy = (t) => G.ents.groundY(o.x + d.x * t, o.z + d.z * t), top = o.y + 1200 * U; let a = t0, st = Math.max(0.35 * R, 1.2 * U); for (let n = 0; n < 90 && a < best; n++) { const t = Math.min(best, a + st), y = o.y + d.y * t; if (y > top) break; if (y < gy(t)) { let lo = a, hi = t; for (let i = 0; i < 6; i++) { const q = (lo + hi) / 2; if (o.y + d.y * q < gy(q)) hi = q; else lo = q; } if (hi < best || kind === K.sea) { best = Math.min(best, hi); kind = K.ground; } break; } a = t; st *= 1.06; } }
  const C = G.city; if (C && C.nearBuildings) { for (const b of C.nearBuildings(o.x + d.x * best * 0.5, o.z + d.z * best * 0.5, Math.hypot(d.x, d.z) * best * 0.5 + CELL, _list)) { if (!(b.count > 0)) continue; const t = hitCells(b, o, d, t0, best); if (t < best) { best = t; kind = K.building; who = b; } } }
  for (const q of G.monsters) { if (q === m || !q.alive || q.intro > 0 || q.swallowed) continue; const t = hitBody(q, o, d, pad); if (t >= 0 && t < best && t >= t0 * 0.5) { best = t; kind = K.monster; who = q; } }
  const lev = G.sealife && G.sealife.lev; if (lev && lev.list.length) for (const b of lev.list) { if (b.st === 'gulp' || b.st === 'dead') continue; if (Math.hypot(b.x - o.x, b.y - o.y, b.z - o.z) > best + b.L) continue; let t = t0; for (let n = 0; n < 14 && t < best; n++) { const q = lev.dist(b, o.x + d.x * t, o.y + d.y * t, o.z + d.z * t) - pad; if (q < 0.03 * R) { best = t; kind = K.giant; who = b; break; } t += q; } }
  if (big > 0 && G.ents && best > t0) { _qo = o; _qd = d; _qt = best; _q0 = t0; _qe = null; _qs = big; G.ents.query(o.x + d.x * best * 0.5, o.z + d.z * best * 0.5, Math.hypot(d.x, d.z) * best * 0.5 + 10 * U, thing); if (_qe) { best = _qt; kind = K.thing; who = _qe; } _qe = null; }
  out.t = best; out.x = o.x + d.x * best; out.y = o.y + d.y * best; out.z = o.z + d.z * best; out.kind = kind; out.who = who; return out;
}

// ------------------------------------------------------------------------------------------------ the hero's aim
const _o = { x: 0, y: 0, z: 0 }, _d = { x: 0, y: 0, z: 0 }, _h = { t: 0, x: 0, y: 0, z: 0, kind: 0, who: null }, _v = new THREE.Vector3(), _p = new THREE.Vector3();
export function aimState(G) { let A = G.aim; if (!A || A.sid !== G.sessionId) A = G.aim = { sid: G.sessionId, k: 0, want: 0, x: 0, y: 0, z: 0, kind: 0, who: null, side: 1, px: 0, py: 0, pz: 0, set: false, at: -1, lift: 0, so: 1.5, f: 1, len: 0, qT: 0 }; return A; }
/** a beam of the hero runs (or loads) */
export const beaming = (m) => !!m && (m.breathOn || m.nukeT > 0 || m.nukeFire > 0);
export function playerAim(G, m, dt) {
  const A = aimState(G), on = beaming(m) && !(G.cine && G.cine.active) && !(G.scale && G.scale.cin); A.want = on ? 1 : 0;
  if (on) { G.pitchLo = Math.min(G.pitchLo ?? 0.05, AIM.lo); A.low = true; }   /* the view may go up past the hero while it fires */
  else if (A.low && A.k < 0.02) { A.low = false; if (!G.swim) G.pitchLo = 0.05; }
  if (!on && !G.swim && A.low) G.pitchLo = damp(G.pitchLo ?? 0.05, 0.05, 3, dt); if (!on && A.low && G.camPitch < 0.05 && !G.uwCam) G.camPitch = damp(G.camPitch, 0.06, 5, dt);
  if (!on) { mark(G, 0); return A; }
  const cam = G.camera; if (A.set && !G.uwCam) { _o.x = A.px; _o.y = A.py; _o.z = A.pz; const vp = G.camPitch - AIM.bias, c = Math.cos(vp); _d.x = Math.sin(G.camYaw) * c; _d.y = -Math.sin(vp); _d.z = Math.cos(G.camYaw) * c; }
  else { cam.getWorldDirection(_v); _o.x = cam.position.x; _o.y = cam.position.y; _o.z = cam.position.z; _d.x = _v.x; _d.y = _v.y; _d.z = _v.z; if (!G.uwCam) { const vp = G.camPitch - AIM.bias, c = Math.cos(vp); _d.x = Math.sin(G.camYaw) * c; _d.y = -Math.sin(vp); _d.z = Math.cos(G.camYaw) * c; } }
  const o = m.mouthPos, R = m.R, t0 = Math.max(0, (o.x - _o.x) * _d.x + (o.y - _o.y) * _d.y + (o.z - _o.z) * _d.z) + 0.6 * R, far = t0 + 40 * R + 300 * UNIT.u; A.qT -= dt; const q = A.qT <= 0; if (q) A.qT = 0.12;
  castRay(G, m, _o, _d, t0, far, _h, q || A.bigT > G.t ? Math.max(1.5 * UNIT.u, 0.12 * R) : 0); if (_h.kind === K.thing) A.bigT = G.t + 0.2;
  // gamepad and touch: a gentle pull toward a rival close to the line (never with a mouse)
  let hx = _h.x, hy = _h.y, hz = _h.z; const ps = G.pad && G.pad.on, soft = G.touchMode || ps; A.who = _h.who; A.kind = _h.kind;
  if (soft && _h.kind !== K.monster) { let b = null, ba = 0.1; for (const w of G.monsters) { if (w === m || !w.alive || w.intro > 0 || w.swallowed) continue; const x = w.chest.x - _o.x, y = w.chest.y - _o.y, z = w.chest.z - _o.z, L = Math.hypot(x, y, z), t = x * _d.x + y * _d.y + z * _d.z; if (t < t0 || t > far) continue; const a = Math.acos(clamp(t / L, -1, 1)) - Math.atan(0.5 * w.R / L); if (a < ba) { ba = a; b = w; } } if (b) { const k = 0.65 * (1 - clamp(ba / 0.1, 0, 1)); hx = lerp(hx, b.chest.x, k); hy = lerp(hy, b.chest.y, k); hz = lerp(hz, b.chest.z, k); } }
  A.x = hx; A.y = hy; A.z = hz; A.at = G.t; mark(G, 1, A.kind === K.monster || A.kind === K.giant); return A;
}

const SIDE = [1.6, 1.25, 0.85];   /* how far aside of the body (radii) */
/** the beam view. k 0..1 blends it with the chase view that Game.updateCamera has just worked out in desired (the lens) and look */
export function aimCam(G, dt, desired, look) {
  const P = G.player, A = G.aim; if (!P || !A || A.sid !== G.sessionId || P.human) return; const on = A.want && P.alive && !G.uwCam && G.state === 'play';
  A.k = damp(A.k, on ? 1 : 0, on ? 6.5 : 4, Math.min(dt, 0.05)); if (A.k < 0.004 || G.uwCam) { if (!on) A.k = 0; A.set = false; A.lift = 0; return; }
  const R = P.R, sk = skU(R), yaw = G.camYaw, vp = G.camPitch - AIM.bias, lk = smoothstep(0, -0.65, vp), d = (0.98 - 0.42 * lk) * G.camDist, t = G.camTarget, fx = Math.sin(yaw), fz = Math.cos(yaw), C = G.city, near = G.tier === 0 && C && C.bgrid && C.bkey;
  const ux = t.x, uy = t.y + (0.95 - 1.9 * lk) * R, uz = t.z, pp0 = Math.max(0.05, 0.15 + 0.62 * vp);   /* aiming up it goes down behind the legs, so that the head stays in the picture */
  // it stands well aside, so that the beam crosses the picture. Among buildings: the free side, nearer to the body, higher (over the roofs), at last closer
  const free = (so, pp) => { if (!near) return 1; const cp = Math.cos(pp), sp = Math.sin(pp); for (let i = 1; i <= 12; i++) { const f = i / 12, s = Math.min(1, 2.5 * f) * so, x = ux - fz * s - fx * cp * d * f, z = uz + fx * s - fz * cp * d * f; if (cellAt(C, x, uy + sp * d * f, z)) return (i - 1) / 12; } return 1; };
  if (!A.set) { A.side = 1; A.f = 1; const r = free(1.7 * R, pp0), l = free(-1.7 * R, pp0); if (l > r + 0.1) A.side = -1; }
  let bf = 1, bl = 0, bs = SIDE[0], best = -9; for (let i = 0; i < 5; i++) { for (const w of SIDE) { const f = free(A.side * w * R, Math.min(1.25, pp0 + i * 0.13)), q = f - 0.11 * i - 0.13 * (SIDE[0] - w); if (q > best + 0.01) { best = q; bf = f; bl = i * 0.13; bs = w; } } if (best >= 0.99 - 0.11 * (i + 1)) break; }
  if (!A.set) { A.lift = bl; A.so = bs; } A.lift = damp(A.lift, bl, bl > A.lift ? 5 : 1.5, dt); A.so = damp(A.so, bs, bs < A.so ? 6 : 1.5, dt); const f1 = Math.max(0.42, bf); A.f = f1 < A.f ? damp(A.f, f1, 9, dt) : damp(A.f, f1, 2, dt);
  const pp = Math.min(1.25, pp0 + A.lift), cp = Math.cos(pp), sp = Math.sin(pp), s = A.so * R * A.side, L = d * A.f; let x = ux - fz * s - fx * cp * L, y = uy + sp * L, z = uz + fx * s - fz * cp * L;
  const gy = Math.max(G.world.heightAt(x, z), C ? C.groundY(x, z) : -1e9, hasSea(G) ? SEA : -1e9) + 0.6 * sk + 0.04 * R; if (y < gy) y = gy;
  A.px = x; A.py = y; A.pz = z; A.set = true; const c = Math.cos(vp), k = A.k; _p.set(x + fx * c * d, y - Math.sin(vp) * d, z + fz * c * d); _v.set(x, y, z); desired.lerp(_v, k); look.lerp(_p, k);
}

// ------------------------------------------------------------------------------------------------ the reticle
const CSS = `#dm-aim{position:fixed;left:50%;top:50%;width:34px;height:34px;margin:-17px 0 0 -17px;z-index:9;pointer-events:none;opacity:0;transform:scale(1.7);transition:opacity .18s,transform .28s cubic-bezier(.2,.8,.3,1)}
#dm-aim.on{opacity:.82;transform:scale(1)}#dm-aim svg{width:100%;height:100%;overflow:visible;filter:drop-shadow(0 0 1.5px rgba(0,0,0,.85))}#dm-aim circle,#dm-aim path{fill:none;stroke:#f4fbff;stroke-width:1.6;stroke-linecap:round}#dm-aim .d{fill:#f4fbff;stroke:none}#dm-aim.hit circle,#dm-aim.hit path{stroke:#ffb04a}#dm-aim.hit .d{fill:#ffb04a}body:not(.playing) #dm-aim{opacity:0}`;
let el = null, st = 0;
function mark(G, on, hit) {
  const s = on ? (hit ? 2 : 1) : 0; if (s === st) return; st = s; if (typeof document === 'undefined' || !document.body) return;
  if (!el || !el.isConnected) { if (!on) return; const c = document.createElement('style'); c.textContent = CSS; document.head.appendChild(c); el = document.createElement('div'); el.id = 'dm-aim'; el.innerHTML = '<svg viewBox="0 0 34 34"><path d="M17 3v5M17 26v5M3 17h5M26 17h5"/><circle cx="17" cy="17" r="8.5" stroke-dasharray="8.9 4.45" stroke-dashoffset="2.2" opacity=".75"/><circle class="d" cx="17" cy="17" r="1.5"/></svg>'; document.body.appendChild(el); void el.offsetWidth; }
  el.classList.toggle('on', s > 0); el.classList.toggle('hit', s === 2);
}
export function aimReset(G) { G.aim = null; mark(G, 0); }
