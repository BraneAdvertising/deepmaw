// THE ARMY IN MOTION (effects lane, round 33): what js/game.js, js/reactions.js and js/siege.js decide, made visible.
//   turrets      a tank's turret and gun, a launcher's box, turn and rise on their own (armyAim); the shot leaves the real muzzle (armyMuzzle); gun and hull recoil
//   shots        muzzle blast, dust off the road, back blast (armyShot); shells are tracers, rockets have a body, a flame and a trail that hangs in the air (shotTick, shotDraw); what they do where they hit (shotHit)
//   losses       a helicopter or a jet that is hit goes down burning and spinning (armyDown, armyFall) and blows up where it comes down; tanks, launchers, helicopters and cars leave a burnt wreck that stays
//                (armyWreck), a tank's turret is thrown off
// Everything is made with the world (armySetup, before the warm-up compiles what is in the scene). No lights, no allocation per frame, and one early return when nothing of it is there.
import * as THREE from 'three';
import { KINDS, def, Model as KMODEL } from './kinds.js';
import { LO } from './model_fx.js';
import { clamp, angDiff, TAU } from './util.js';
import { lightPulse } from './locallight.js';
import * as M from './model_army.js';

const O = 0xffffff, re = (key, build, far) => { const k = KINDS[key]; if (!k) return; if (!k.build0) k.build0 = k.build; k.build = build; if (!LO) { k.buildFar = far; k.farPx = 95; } };
re('tank', (m) => M.tankHull(m, LO), (m) => M.tankHull(m, true)); re('sam', (m) => M.samTruck(m, LO), (m) => M.samTruck(m, true)); re('heli', (m) => M.heli(m, LO), (m) => M.heli(m, true)); re('jet', (m) => M.jet(m, LO), (m) => M.jet(m, true)); re('jeep', (m) => M.patrol(m, LO), (m) => M.patrol(m, true)); if (KINDS.jeep) KINDS.jeep.tint = [0x7d7c68, 0x6b6c5a];
/* wrecks weigh nothing (the machine was counted when it blew up) and stay until there are too many */
const W = (name, label, build, size) => def(name, 'structure', build, { name: label, size, massMul: 1e-4, deco: true, colR: 0.9, tint: [O] });
W('wreckTank', 'Burnt-out tank', (m) => M.tankHull(m, LO, true), 7); W('wreckTurret', 'Tank turret', (m) => { M.tankTurret(m, LO, true); const i = m.p.length; M.tankGun(m, LO, true); for (let q = i; q < m.p.length; q += 3) { m.p[q + 1] += M.MOUNT.gun.y - 0.05; m.p[q + 2] += M.MOUNT.gun.z; } }, 5);
W('wreckSam', 'Burnt-out launcher', (m) => { M.samTruck(m, LO, true); const i = m.p.length; M.samBox(m, LO, true); for (let q = i; q < m.p.length; q += 3) { m.p[q + 1] += M.MOUNT.box.y; m.p[q + 2] += M.MOUNT.box.z; } }, 7); W('wreckHeli', 'Helicopter wreck', (m) => M.heli(m, LO, true), 7);

const NT = 16, NP = 96, MAXW = LO ? 8 : 26, WK = { tank: 'wreckTank', sam: 'wreckSam', heli: 'wreckHeli' }, CARS = { car: 1, van: 1, taxi: 1, police: 1, bus: 1, truck: 1, jeep: 1, ambulance: 1, firetruck: 1, carH: 1, carS: 1, pickup: 1 };
const A = { G: null, E: null, tur: null, gun: null, box: null, rock: null, trace: null, wr: [], t: 0, stats: { shots: 0, hits: 0, down: 0, wrecks: 0, turrets: 0 } };
export const armyState = A;
const geoOf = {}, geo = (k, f) => { if (geoOf[k]) return geoOf[k]; const m = new KMODEL(); f(m); return (geoOf[k] = m.geometry()); };
const _a = new THREE.Matrix4(), _b = new THREE.Matrix4(), _c = new THREE.Matrix4(), _q = new THREE.Quaternion(), _e = new THREE.Euler(), _p = new THREE.Vector3(), _s = new THREE.Vector3(1, 1, 1), _d = new THREE.Vector3(), _Z = new THREE.Vector3(0, 0, 1), _w = new THREE.Color(1, 1, 1);
const inst = (g, mat, n, sh) => { const m = new THREE.InstancedMesh(g, mat, n); m.count = 0; m.visible = true; m.frustumCulled = false; m.instanceMatrix.setUsage(THREE.DynamicDrawUsage); if (sh) { for (let i = 0; i < n; i++) m.setColorAt(i, _w); m.castShadow = m.receiveShadow = true; } return m; };
/** with the world, before the warm-up */
export function armySetup(G) {
  armyOff(); if (!G.scene || !G.ents) return; A.G = G; A.E = G.ents; const mat = G.ents.propMat;
  A.tur = inst(geo('tur', (m) => M.tankTurret(m, LO)), mat, NT, true); A.gun = inst(geo('gun', (m) => M.tankGun(m, LO)), mat, NT, true); A.box = inst(geo('box', (m) => M.samBox(m, LO)), mat, 8, true); A.rock = inst(geo('rock', (m) => M.rocket(m, LO)), mat, NP, true); A.rock.castShadow = false;
  const g = new THREE.CylinderGeometry(0.02, 0.11, 7, 6); g.rotateX(Math.PI / 2); g.translate(0, 0, -3.2); A.trace = inst(g, new THREE.MeshBasicMaterial({ color: new THREE.Color(7, 3.6, 1.3), toneMapped: false }), NP, false);
  for (const m of [A.tur, A.gun, A.box, A.rock, A.trace]) G.scene.add(m);
}
export function armyOff() { for (const k of ['tur', 'gun', 'box', 'rock', 'trace']) if (A[k]) { if (A[k].parent) A[k].parent.remove(A[k]); if (k === 'trace') { A[k].geometry.dispose(); A[k].material.dispose(); } A[k].dispose(); A[k] = null; } A.G = A.E = null; A.wr.length = 0; for (const f of FL) f.t = -1; A.stats.shots = A.stats.hits = A.stats.down = A.stats.wrecks = A.stats.turrets = 0; }

/* ---------------- turrets ---------------- */
const slew = (v, to, r) => v + clamp(to - v, -r, r), elev = (e, m, y, len) => { const c = m.chest || m, d = Math.hypot(c.x - e.x, c.z - e.z); return Math.atan2(c.y - e.y - y, Math.max(1, d)); };
/** turn the weapon of a tank or a launcher on m; true when it points there. The hull stands still */
export function armyAim(e, m, dt) {
  const sam = e.k._dk === 'sam', want = angDiff(e.yaw, Math.atan2(m.x - e.x, m.z - e.z)); if (e.ty === undefined) { e.ty = 0; e.te = 0; } e.tq = A.t;
  const d = angDiff(e.ty, want); e.ty += clamp(d, -(sam ? 0.6 : 0.85) * dt, (sam ? 0.6 : 0.85) * dt); const p = sam ? 0.72 : clamp(elev(e, m, 1.92, 0), -0.1, 0.62); e.te = slew(e.te, p, 0.45 * dt); return Math.abs(angDiff(e.ty, want)) < 0.05 && Math.abs(e.te - p) < 0.06;
}
/** where the shot leaves: the muzzle of the gun, the mouth of the launcher, the pod under the wing */
export function armyMuzzle(e, out) {
  const k = e.k._dk, s = e.s, sn = Math.sin(e.yaw), cs = Math.cos(e.yaw), up = e.te || 0, a = e.yaw + (e.ty || 0), n = (e.shN = (e.shN | 0) + 1);
  if (k === 'tank') { const T = M.MOUNT, r = T.gun.z + T.gun.len * Math.cos(up); out.x = e.x + (sn * T.turret.z + Math.sin(a) * r) * s; out.y = e.y + (T.turret.y + T.gun.y + T.gun.len * Math.sin(up)) * s; out.z = e.z + (cs * T.turret.z + Math.cos(a) * r) * s; return out; }
  if (k === 'sam') { const T = M.MOUNT, w = (n & 1 ? 0.43 : -0.43), h = n & 2 ? 1.24 : 0.42, r = T.boxLen * Math.cos(up) - h * Math.sin(up); out.x = e.x + (sn * T.box.z + Math.sin(a) * r + Math.cos(a) * w) * s; out.y = e.y + (T.box.y + T.boxLen * Math.sin(up) + h * Math.cos(up)) * s; out.z = e.z + (cs * T.box.z + Math.cos(a) * r - Math.sin(a) * w) * s; return out; }
  const w = (n & 1 ? 1 : -1) * (k === 'jet' ? 2.7 : 1.5); out.x = e.x + cs * w + sn * 0.8; out.y = e.y + (k === 'jet' ? -0.4 : 1.2); out.z = e.z - sn * w + cs * 0.8; return out;
}
function mount(mesh, n, base, y, z, yaw, pitch) { _e.set(-pitch, yaw, 0, 'YXZ'); _q.setFromEuler(_e); _b.compose(_p.set(0, y, z), _q, _s.set(1, 1, 1)); _c.multiplyMatrices(base, _b); mesh.setMatrixAt(n, _c); return _c; }
const flush = (m, n) => { m.count = n; m.visible = n > 0; if (n) { m.instanceMatrix.clearUpdateRanges(); m.instanceMatrix.addUpdateRange(0, n * 16); m.instanceMatrix.needsUpdate = true; } };
function turrets(G, dt) {
  const T = KINDS.tank.batch, B = KINDS.sam.batch; let n = 0, b = 0;
  for (const K of [T, B]) if (K && K.list.length) for (const e of K.list) {
    const sam = K === B; if (sam ? b >= 8 : n >= NT) break; if (e.ty === undefined) { e.ty = 0; e.te = 0; }
    if (!(A.t - (e.tq ?? -9) < 1.2)) { e.ty = slew(e.ty, 0, 0.5 * dt); e.te = slew(e.te, 0, 0.4 * dt); }   /* nobody to aim at: back to the travelling position */
    if (e.rc > 0) { e.rc = Math.max(0, e.rc - dt / 1.1); if (!e.abs && !e.phys && !e.top) { const u = 1 - e.rc, q = Math.sin(u * 13) * Math.exp(-u * 5) * (sam ? 0.02 : 0.05); e.pitch = -q * Math.cos(e.ty); e.roll = q * Math.sin(e.ty); if (e.rc === 0) e.pitch = e.roll = 0; G.ents.write(e); } }
    _a.fromArray(K.mesh.instanceMatrix.array, e.slot * 16); const Q = M.MOUNT;
    if (sam) { mount(A.box, b++, _a, Q.box.y, Q.box.z, e.ty, e.te); continue; }
    const base = mount(A.tur, n, _a, Q.turret.y, Q.turret.z, e.ty, 0); _a.copy(base); const u = e.rc || 0, back = u > 0.94 ? (1 - u) / 0.06 : Math.pow(u / 0.94, 2.2); mount(A.gun, n++, _a, Q.gun.y, Q.gun.z - 0.55 * back * (u > 0 ? 1 : 0), 0, e.te);
    if (!e.abs && !e.phys && !e.aim) { const v = Math.hypot(e.x - (e.ax ?? e.x), e.z - (e.az ?? e.z)) / Math.max(dt, 1e-3); e.ax = e.x; e.az = e.z; if (v > 1 && v < 40 && (e.dT = (e.dT || 0) - dt) <= 0) { e.dT = 0.16; const c = G.camera.position; if (Math.hypot(c.x - e.x, c.z - e.z) < 160) { const s = Math.sin(e.yaw), q = Math.cos(e.yaw), w = Math.random() < 0.5 ? 1.4 : -1.4; G.fx.dust(e.x - s * 3.4 + q * w, e.y + 0.1, e.z - q * 3.4 - s * w, 0.9, 1, 0x9a9080, 0.5); } } }   /* dust behind the tracks */
  }
  flush(A.tur, n); flush(A.gun, n); flush(A.box, b);
}

/* ---------------- shots ---------------- */
const _k0 = [0, 0, 0, 0], tint = (c, a, m = 1) => { _w.set(c); _k0[0] = _w.r * m; _k0[1] = _w.g * m; _k0[2] = _w.b * m; _k0[3] = a; return _k0; };
/* a puff of the shot's own gas: hot for a moment, then smoke. norm pool, kind 3 (js/fx.js K_FIRE) */
const gas = (F, x, y, z, vx, vy, vz, s0, s1, life, col, al, heat, hk, gy) => { const N = F.norm, c = tint(col, al); N.as(N.spawn(x, y, z, vx, vy, vz, life, s0, s1, c, c, -0.1, 3.2), heat > 0 ? 3 : 1, gy, heat, hk, 0.2); };
/** a gun or a rocket goes off at `from`, along (dx, dy, dz) */
export function armyShot(G, type, from, dx, dy, dz, shooter) {
  const F = G.fx, k = shooter && shooter.size ? clamp(shooter.size / 7, 0.3, 1.3) : 0.45, x = from.x, y = from.y, z = from.z, gy = F.gyAt(x, z), lo = F.mobile || G.quality === 'low'; A.stats.shots++; if (shooter) shooter.rc = 1;
  if (type === 'shell') {
    F.flash(x + dx * 0.8 * k, y + dy * 0.8 * k, z + dz * 0.8 * k, 2.6 * k, 0xffc070); flame(x, y, z, dx, dy, dz, k); lightPulse(x + dx * 2 * k, y + 1 * k, z + dz * 2 * k, 30 * k, 0xffb060, 2.6, 0.16);
    const n = lo ? 3 : 7; for (let i = 0; i < n; i++) { const u = (i + 0.5) / n, v = (6 + 30 * u) * k, r = (0.4 - 0.25 * u) * v * 0.35; gas(F, x + dx * u * 2.2 * k, y + dy * u * 2.2 * k, z + dz * u * 2.2 * k, dx * v + F.rnd() * r, dy * v + F.rnd() * r, dz * v + F.rnd() * r, (1.1 - 0.4 * u) * k, (3.4 - 1.2 * u) * k, 0.9 + 0.9 * Math.random(), 0x9a958a, 0.6, 1.25, 11, gy); }
    if (!lo) for (const s of [-1, 1]) for (let i = 0; i < 2; i++) { const v = (9 + 7 * i) * k; gas(F, x - dx * 0.3 * k, y, z - dz * 0.3 * k, s * dz * v - dx * 2, F.rnd() * 1.5, -s * dx * v - dz * 2, 0.6 * k, 2.2 * k, 0.7 + 0.5 * Math.random(), 0x9a958a, 0.5, 1.2, 13, gy); }   /* what the muzzle brake turns aside */
    if (y - gy < 6 * k && gy > -1e4) F.roll(x - dx * 1.5 * k, gy + 0.1, z - dz * 1.5 * k, 5.2 * k, 9, 0xa99d88, 0.2, 1.5, 0.42);   /* the blast lifts the dust off the road */
  } else {
    F.flash(x, y, z, 3.4 * k, 0xffd0a0); lightPulse(x, y, z, 24 * k, 0xffb070, 1.8, 0.35);
    const n = lo ? 3 : 9; for (let i = 0; i < n; i++) { const v = (4 + 26 * Math.random()) * k, r = 0.22 * v; gas(F, x - dx * 1.5 * k, y - dy * 1.5 * k, z - dz * 1.5 * k, -dx * v + F.rnd() * r, -dy * v * 0.7 + F.rnd() * r + 0.5, -dz * v + F.rnd() * r, 0.8 * k, (2.4 + 1.4 * Math.random()) * k, 1.3 + 1.3 * Math.random(), 0xcfccc4, 0.62, i < 3 ? 1.1 : 0, 9, gy); }
  }
}
/* the tongue of fire at a muzzle: a few hundredths of a second, drawn with the tracers */
const FL = []; for (let i = 0; i < 8; i++) FL.push({ t: -1, x: 0, y: 0, z: 0, dx: 0, dy: 0, dz: 0, k: 1 }); let fli = 0;
function flame(x, y, z, dx, dy, dz, k) { const f = FL[fli++ & 7]; f.t = A.t; f.x = x; f.y = y; f.z = z; f.dx = dx; f.dy = dy; f.dz = dz; f.k = k; }
/** the trail of a shot in flight; called with its own clock (p.trail) by Game.updateProjectiles */
export function shotTrail(G, p) {
  const F = G.fx, v = Math.hypot(p.vx, p.vy, p.vz) || 1, x = p.x - p.vx / v * 1.2, y = p.y - p.vy / v * 1.2, z = p.z - p.vz / v * 1.2;
  if (p.type !== 'missile') { p.trail = 0.05; F.halo(p.x, p.y, p.z, p.vx, p.vy, p.vz, 0.06, 1.5, 1.2, tint(0xffb868, 0.7, 1.6), tint(0xffb868, 0, 1), 0, 0); return; }
  p.trail = F.mobile ? 0.06 : 0.026; F.halo(x, y, z, p.vx, p.vy, p.vz, 0.05, 1.9, 1.5, tint(0xffc080, 0.9, 2.2), tint(0xffa050, 0, 1), 0, 0);
  gas(F, x - p.vx * 0.012, y - p.vy * 0.012, z - p.vz * 0.012, p.vx * 0.06 + F.rnd() * 0.5, p.vy * 0.06 + F.rnd() * 0.5, p.vz * 0.06 + F.rnd() * 0.5, 0.5, 2.1 + 0.8 * Math.random(), 2.2 + 1.1 * Math.random(), 0xd3d1ca, 0.55, 1.15, 16, -1e5);
}
/** what a shell or a rocket does where it hits: a sharp small blast, bits of the wall or the road; on a monster sparks off the hide */
export function shotHit(G, p, mon) {
  const F = G.fx, big = p.type === 'missile', R = big ? 2.3 : 1.6, gy = F.gyAt(p.x, p.z), low = p.y - gy < 1.2; A.stats.hits++;
  F.fireball(p.x, p.y, p.z, R); F.sparks(p.x, p.y, p.z, big ? 2.2 : 1.7, 9); const v = Math.hypot(p.vx, p.vy, p.vz) || 1, bx = -p.vx / v, bz = -p.vz / v;
  if (!mon) { F.chips(p.x, p.y, p.z, 1.1, big ? 9 : 6, low ? 0x6a645a : 0x9a948a, bx, bz, 9); if (low) for (let i = 0; i < 4; i++) { const w = 0.35 * i; gas(F, p.x, gy + 0.2, p.z, F.rnd() * 1.5, (12 - 2.4 * i) * (big ? 1.2 : 1), F.rnd() * 1.5, 0.9, 2.6 + w, 1.5 + 0.7 * Math.random(), 0x7a6f5e, 0.75, 0, 1, gy); } }   /* a jet of earth */
}
/** draws the shots (after they moved) */
export function shotDraw(G, list) {
  const r = A.rock, t = A.trace; if (!r || A.G !== G) return; if (r.parent !== G.scene) for (const m of [A.tur, A.gun, A.box, r, t]) G.scene.add(m);   /* the scene was made anew */
  let n = 0, q = 0; for (let i = 0; i < list.length; i++) { const p = list[i], mis = p.type === 'missile'; if (mis ? n >= NP : q >= NP) continue; _d.set(p.vx, p.vy, p.vz).normalize(); _q.setFromUnitVectors(_Z, _d); _a.compose(_p.set(p.x, p.y, p.z), _q, _s.set(1, 1, mis ? 1 : clamp((p.t0 = (p.t0 || 0) + 1) * 0.3, 0.2, 1))); (mis ? r : t).setMatrixAt(mis ? n++ : q++, _a); }
  for (const f of FL) { const u = (A.t - f.t) / 0.09; if (f.t < 0 || u < 0 || u >= 1 || q >= NP) continue; const w = f.k * (7 - 4 * u), l = f.k * (0.35 + 0.35 * u); _d.set(f.dx, f.dy, f.dz); _q.setFromUnitVectors(_Z, _d); _a.compose(_p.set(f.x + f.dx * 6.2 * l, f.y + f.dy * 6.2 * l, f.z + f.dz * 6.2 * l), _q, _s.set(w, w, l)); t.setMatrixAt(q++, _a); }
  flush(r, n); flush(t, q);
}

/* ---------------- losses ---------------- */
/** a machine in the air is hit: it does not vanish, it goes down. true: the caller leaves it alone. A second hit after half a second finishes it */
export function armyDown(G, e, by) {
  const k = e.k._dk; if ((k !== 'heli' && k !== 'jet') || !e.alive || e.abs || G.tier > 0 || A.G !== G) return false; if (e.down) return !(e.down.done || e.down.t > 1.5); const gy = G.ents.groundY(e.x, e.z); if (e.y - gy < 7) return false;
  const jet = k === 'jet', sn = Math.sin(e.yaw), cs = Math.cos(e.yaw), sp = jet ? e.spd * 0.85 : 9, dx = by ? e.x - by.x : 0, dz = by ? e.z - by.z : 0, d = Math.hypot(dx, dz) || 1;
  e.down = { t: 0, by, vx: jet ? sn * sp : dx / d * 6 + sn * 3, vy: jet ? 2 : 3.5, vz: jet ? cs * sp : dz / d * 6 + cs * 3, w: 0, dir: e.id & 1 ? 1 : -1, tr: 0, done: false }; if (e.mr) { e.mr.act = false; e.mr.ft = 1e9; } A.stats.down++;
  G.fx.fireball(e.x, e.y + 2, e.z, jet ? 2.2 : 1.9); G.fx.sparks(e.x, e.y + 2, e.z, 2, 12); G.fx.chips(e.x, e.y + 2, e.z, 1.4, 8, 0x3c3e36, 0, 0, 8); G.sfx('boom', e.x, e.z, 0.6, 1); return true;
}
/** every step of the way down (js/reactions.js heli and jet) */
export function armyFall(E, e, dt) {
  const D = e.down, G = E.game, F = G.fx, jet = e.k._dk === 'jet'; D.t += dt; D.vy -= (jet ? 9 : 7.5) * dt; if (D.vy < -30) D.vy = -30; if (!jet) { D.w = Math.min(7, D.w + 3.4 * dt); const q = Math.exp(-0.5 * dt); D.vx *= q; D.vz *= q; }
  e.x += D.vx * dt; e.y += D.vy * dt; e.z += D.vz * dt; if (jet) { e.roll += D.dir * (1 + D.t * 2) * dt; e.pitch = Math.atan2(-D.vy, Math.hypot(D.vx, D.vz)); } else { e.yaw += D.dir * D.w * dt; const a = Math.min(1, D.t) * 0.38; e.pitch = a * (0.6 + 0.4 * Math.sin(D.t * 5)); e.roll = a * Math.sin(D.t * 3.7) * 0.9; }
  D.tr -= dt; if (D.tr <= 0) { D.tr = F.mobile ? 0.12 : 0.05; const sn = Math.sin(e.yaw), cs = Math.cos(e.yaw), y = e.y + (jet ? 0.3 : 2.9), x = e.x - sn * 1.6, z = e.z - cs * 1.6, S = F.sm, c = tint(0x24211e, 0.85); S.as(S.spawn(x, y, z, D.vx * 0.25 + F.rnd(), D.vy * 0.15 + 1.5, D.vz * 0.25 + F.rnd(), 3.2 + 1.6 * Math.random(), 1.2, 4.6 + 1.6 * Math.random(), c, c, -0.3, 0.9), 3, -1e5, 1.05, 3.2, 0.5); if (Math.random() < 0.6) F.flame(x, y - 0.3, z, 1.3, 1); }
  const gy = E.groundY(e.x, e.z), hit = e.y <= gy + 0.6 || (D.t > 0.25 && E.city.solidAt && E.city.solidAt(e.x, e.y + 1.5, e.z)); if (e.hk !== null) E.hashMove(e);
  if (hit || D.t > 9) { D.done = true; e.y = Math.max(e.y, gy); F.addShake(clamp(0.5 - Math.hypot(e.x - G.camera.position.x, e.z - G.camera.position.z) / 260, 0, 0.45)); G.blast(e, D.by && D.by.alive ? D.by : G.player); }
}
/** the burnt-out shell of a machine that blew up (Destruction.wreckHusk). h: { k, s, yaw, ty, tint }. false: no such wreck, the caller leaves its own mark */
export function armyWreck(G, x, z, h) {
  if (A.G !== G || G.tier > 0 || !G.ents) return false; const E = G.ents, car = CARS[h.k], n = WK[h.k] || (car && KINDS[h.k] ? h.k : null); if (!n) return false; const gy = E.groundY(x, z); if (gy < -0.05) return false;
  const e = E.add(n, x, gy, z, car ? { yaw: h.yaw, tintI: 0, mk: 1e-5 } : { yaw: h.yaw }); if (!e) return false; const w = { e, t: 0, L: 26 + 20 * Math.random(), s: 0, big: !car }; if (car) { e.tint = 0x1a1613; e.parked = true; e.wreck = true; e.boomQ = true; e.stunned = 1e9; if (e.di >= 0) E.undyn(e); E.recolor(e); E.hurtLook(e, 3); } else { e.pitch = (Math.random() - 0.5) * 0.08; e.roll = (Math.random() - 0.5) * (h.k === 'heli' ? 0.7 : 0.1); E.write(e); }
  A.stats.wrecks++; keep(E, w);
  if (h.k === 'tank') { const t = E.add('wreckTurret', x, gy + 1.7, z, { yaw: h.yaw + (h.ty || 0) }); if (t) { const a = Math.random() * TAU, v = 3 + 4 * Math.random(); E.launch(t, Math.cos(a) * v, 13 + 5 * Math.random(), Math.sin(a) * v, 2.2 + 2 * Math.random()); A.stats.turrets++; keep(E, { e: t, t: 0, L: 5, s: 0.1, big: false, fly: true }); } }
  return true;
}
function keep(E, w) { while (A.wr.length >= MAXW) { const o = A.wr.shift(); if (o.e.alive && !o.e.abs) E.remove(o.e); } A.wr.push(w); }
function smoulder(G, dt) {
  const F = G.fx, c = G.camera.position; for (let i = A.wr.length - 1; i >= 0; i--) { const w = A.wr[i], e = w.e; if (!e.alive) { A.wr.splice(i, 1); continue; } if (e.abs || w.t > w.L) continue; w.t += dt; w.s -= dt; if (w.s > 0) continue; const u = 1 - w.t / w.L; w.s = w.fly && e.phys ? 0.05 : 0.38 + 0.5 * (1 - u); if (Math.hypot(e.x - c.x, e.z - c.z) > 420) continue;
    if (w.fly) { if (e.phys) F.smokeCol(e.x, e.y + 0.4, e.z, 0.7, 1, 0x2a2623, 1.6, 0.9); continue; } const y = e.y + (w.big ? 1.6 : 1); F.smokeCol(e.x, y, e.z, (w.big ? 1.5 : 1) * (0.6 + 0.5 * u), 1, 0x2b2724, 4 + 2.5 * u, 0.9 * u); if (u > 0.55 && Math.random() < 0.8) F.flame(e.x + F.rnd() * 0.7, y - 0.3, e.z + F.rnd() * 0.7, (w.big ? 1.2 : 0.8) * u, 1); }
}
/** once a step, after the entities moved */
export function armyTick(G, dt) { if (A.G !== G) return; if (A.E !== G.ents || (G.tier | 0) > 0) { if (A.tur.count) { flush(A.tur, 0); flush(A.gun, 0); flush(A.box, 0); } A.wr.length = 0; if (A.E !== G.ents) { A.E = G.ents; A.rock.material = G.ents.propMat; } return; } A.t += dt; turrets(G, dt); if (A.wr.length) smoulder(G, dt); }
