/* THE CITY UNDER ATTACK (round 32): what the monster's size brings out, step by step (js/social.js siegeStep), as the player sees and hears it.
     1 cordon       police cruisers across the road with barriers, blue light, a megaphone; from the army's step on steel hedgehogs and a jeep
     2 the eye      an unarmed police helicopter; after dark every helicopter carries a searchlight that follows the monster, loses it behind towers, sweeps the streets and finds it again
     3 the army     tanks arrive as a column (js/game.js updateMilitary); the air-raid siren sounds once for the whole city
     4 gunships, 5 jets that come in low over the roofs; their boom is late
   Free Play, Feast and Duel on the city island; "Military: off" leaves only the grid (js/power.js) and the crowd. The rotors of all helicopters are drawn here in every mode.
   No lights are added to the scene: a beam is one instance of a soft additive cone, its pool of light is a slot of js/locallight.js. Everything is built with the world, so nothing is compiled in play. */
import * as THREE from 'three';
import { clamp } from './util.js';
import { LO } from './model_fx.js';
import { KINDS, def } from './kinds.js';
import { siegeStep, CROWD } from './social.js';
import { lightHold } from './locallight.js';
import { siegeMode } from './power.js';
import { rotorSound } from './evac.js';

const NB = 5, NR = 14, NG = 44, TAU = Math.PI * 2;
/* ---- things on the road ---- */
def('barrier', 'structure', (m) => { for (const x of [-1.05, 1.05]) { m.box(0.09, 1.12, 0.09, x, 0.55, 0.22, 0xd8d8d8); m.box(0.09, 1.12, 0.09, x, 0.55, -0.22, 0xd8d8d8); } for (const y of [0.98, 0.58]) for (let i = 0; i < 6; i++) m.box(0.42, 0.24, 0.06, -1.05 + i * 0.42, y, 0.26, i & 1 ? 0xf2f2ee : 0xd0241c); m.box(0.2, 0.2, 0.1, -1.0, 1.22, 0.2, 0xffa020); m.box(0.2, 0.2, 0.1, 1.0, 1.22, 0.2, 0xffa020); }, { name: 'Police barrier', size: 2, massMul: 0.25 });
def('hedgehog', 'military', (m) => { for (const [rx, rz] of [[0.75, 0.62], [-0.75, 0.62], [0, -1.05]]) m.box(0.22, 2.7, 0.22, 0, 0.85, 0, 0x4a4540, { rx, rz }); }, { name: 'Tank trap', size: 2, massMul: 0.6 });

const S = { grp: null, G: null, cone: null, rot: null, glo: null, uni: null, t: 0, sid: null };
const _m = new THREE.Matrix4(), _q = new THREE.Quaternion(), _q2 = new THREE.Quaternion(), _p = new THREE.Vector3(), _s = new THREE.Vector3(), _d = new THREE.Vector3(), _e = new THREE.Euler(), _Z = new THREE.Vector3(0, 0, 1), _Y = new THREE.Vector3(0, 1, 0), _c = new THREE.Color();
export const siegeState = S;
const reset = () => { CROWD.on = false; CROWD.inc.length = 0; S.step = 0; S.stepT = 0; S.rb = []; S.rbT = 3; S.air = 0; S.airAt = 0; S.mega = 6; S.eye = null; S.eyeT = 2; S.t = 0; S.boom = []; S.jets = new Map(); S.lit = 0; S.stats = { beams: 0, seen: 0, lost: 0, found: 0, blocks: 0, passes: 0, booms: 0, mega: 0, raids: 0, broken: 0, props: 0 }; if (S.snd) { S.snd.stop(); S.snd = null; } };
reset();

function coneGeo() {   /* unit cone along +z, open; z is also the way along the beam */
  const n = LO ? 14 : 28, k = 7, P = [], N = [], I = []; for (let j = 0; j <= k; j++) for (let i = 0; i <= n; i++) { const a = i / n * TAU, z = j / k, r = 0.012 + 0.988 * z; P.push(Math.cos(a) * r, Math.sin(a) * r, z); N.push(Math.cos(a), Math.sin(a), 0); }
  for (let j = 0; j < k; j++) for (let i = 0; i < n; i++) { const a = j * (n + 1) + i, b = a + n + 1; I.push(a, b, a + 1, a + 1, b, b + 1); }
  const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(P, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(N, 3)); g.setIndex(I); return g;
}
function rotorGeo() {   /* two crossed blades and the shimmer of the disc; the tail rotor beside the fin */
  const P = [], C = [], I = [], quad = (a, b, c, d, r, al) => { const o = P.length / 3; for (const v of [a, b, c, d]) { P.push(...v); C.push(r, r, r * 1.05, al); } I.push(o, o + 1, o + 2, o, o + 2, o + 3); };
  for (let i = 0; i < 4; i++) { const a = i * Math.PI / 2, c = Math.cos(a), s = Math.sin(a), w = 0.21, w2 = 0.17; quad([-s * w, 0, c * w], [s * w, 0, -c * w], [c * 6 + s * w2, -0.12, s * 6 - c * w2], [c * 6 - s * w2, -0.12, s * 6 + c * w2], 0.09, 0.85); }
  for (let i = 0; i < 20; i++) { const a = i / 20 * TAU, b = (i + 1) / 20 * TAU, o = P.length / 3; P.push(0, -0.05, 0, Math.cos(a) * 6, -0.12, Math.sin(a) * 6, Math.cos(b) * 6, -0.12, Math.sin(b) * 6); for (const al of [0.05, 0.16, 0.16]) C.push(0.3, 0.32, 0.35, al); I.push(o, o + 1, o + 2); }
  const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(P, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(C, 4)); g.setIndex(I); return g;
}
const inst = (geo, mat, n, col) => { const m = new THREE.InstancedMesh(geo, mat, n); m.count = 0; m.frustumCulled = false; m.castShadow = m.receiveShadow = false; m.instanceMatrix.setUsage(THREE.DynamicDrawUsage); if (col) { m.setColorAt(0, _c.set(0xffffff)); m.instanceColor.setUsage(THREE.DynamicDrawUsage); } return m; };
const CONE_V = `attribute float aK; varying vec3 vN, vV; varying float vZ, vK, vW; void main() { vZ = position.z; vK = aK; vW = length( instanceMatrix[ 0 ].xyz ); vec4 w = modelMatrix * instanceMatrix * vec4( position, 1.0 ); vec4 v = viewMatrix * w; vV = - v.xyz; mat3 m = mat3( modelViewMatrix * instanceMatrix ); vec3 c0 = m[ 0 ] / max( dot( m[ 0 ], m[ 0 ] ), 1e-6 ), c1 = m[ 1 ] / max( dot( m[ 1 ], m[ 1 ] ), 1e-6 ); vN = c0 * normal.x + c1 * normal.y; gl_Position = projectionMatrix * v; }`;
const CONE_F = `uniform vec3 uC; varying vec3 vN, vV; varying float vZ, vK, vW; void main() { float f = abs( dot( normalize( vN ), normalize( vV ) ) ); float a = f * f * f * ( 0.17 + 0.83 * pow( 1.0 - vZ, 1.8 ) ) * smoothstep( 1.0, 0.7, vZ ) * smoothstep( 0.4 * vW + 2.0, 2.6 * vW + 9.0, length( vV ) ); gl_FragColor = vec4( uC * a * vK, 1.0 ); }`;
/** with the world (Game.build, before the warm-up compiles what is in the scene) */
export function siegeSetup(G) {
  siegeOff(); if (!G.grp || !G.city || G.city.isTierCity) return; S.grp = G.grp; S.G = G; reset();
  const cg = coneGeo(); S.aK = new THREE.InstancedBufferAttribute(new Float32Array(NB), 1); S.aK.setUsage(THREE.DynamicDrawUsage); cg.setAttribute('aK', S.aK);
  S.uni = { uC: { value: new THREE.Color(0.62, 0.74, 0.92) } }; S.cone = inst(cg, new THREE.ShaderMaterial({ uniforms: S.uni, vertexShader: CONE_V, fragmentShader: CONE_F, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, side: THREE.DoubleSide, toneMapped: false }), NB); S.cone.renderOrder = 6;
  S.rot = inst(rotorGeo(), new THREE.MeshBasicMaterial({ vertexColors: true, transparent: true, depthWrite: false, side: THREE.DoubleSide }), NR); S.rot.renderOrder = 3;
  S.glo = inst(new THREE.IcosahedronGeometry(1, 1), new THREE.MeshBasicMaterial({ color: 0xffffff, toneMapped: false }), NG, true);
  for (const m of [S.cone, S.rot, S.glo]) S.grp.add(m);
}
export function siegeOff() { for (const k of ['cone', 'rot', 'glo']) if (S[k]) { if (S[k].parent) S[k].parent.remove(S[k]); S[k].geometry.dispose(); S[k].material.dispose(); S[k].dispose(); S[k] = null; } S.grp = S.G = null; S.hot = null; reset(); }

const list = (n) => { const k = KINDS[n]; return k && k.batch ? k.batch.list : null; };
/* ---- what flies ---- */
let ng = 0;
function dot(x, y, z, r, cr, cg, cb, sz = r, yaw = 0) { if (ng >= NG) return; _q.setFromAxisAngle(_Y, yaw); _m.compose(_p.set(x, y, z), _q, _s.set(r, r, sz)); S.glo.setMatrixAt(ng, _m); const a = S.glo.instanceColor.array, o = ng * 3; a[o] = cr; a[o + 1] = cg; a[o + 2] = cb; ng++; }
function flyers(G, dt) {
  const H = list('heli'), J = list('jet'), t = G.t, day = G.world.moodKey === 'day'; let n = 0; ng = 0;
  if (H) for (let i = 0; i < H.length && n < NR; i++) {
    const e = H[i]; if (e.abs) { continue; } const up = e.down ? Math.max(0.12, 0.7 - 0.25 * e.down.t) : e.phys ? 0.25 : clamp((e.mr && e.mr.born >= 0 ? G.ents.t - e.mr.born : 9) / 2, 0.08, 1); e.rt = (e.rt || e.id) + dt * 23 * up;
    _q.setFromEuler(_e.set(e.pitch, e.yaw, e.roll, 'YXZ')); _q2.setFromAxisAngle(_Y, e.rt); const s = e.s * e.sx; _p.set(0, 3.8 * s, 0).applyQuaternion(_q); _p.x += e.x; _p.y += e.y + e.oy; _p.z += e.z; _q.multiply(_q2); _m.compose(_p, _q, _s.set(s, s, s)); S.rot.setMatrixAt(n++, _m);
    if (e.phys) continue; const sn = Math.sin(e.yaw), cs = Math.cos(e.yaw), bl = ((t * 1.1 + e.id * 0.37) % 1) < 0.12;   /* a red beacon on the tail */
    if (bl) dot(e.x - sn * 7.5, e.y + 3.7, e.z - cs * 7.5, day ? 0.16 : 0.24, 6, 0.4, 0.3); if (!day) { dot(e.x - cs * 1.2, e.y + 1.9, e.z + sn * 1.2, 0.1, 0.3, 3.4, 0.9); dot(e.x + cs * 1.2, e.y + 1.9, e.z - sn * 1.2, 0.1, 3.4, 0.3, 0.2); }
  }
  if (J) for (const e of J) { if (e.abs || e.phys) continue; const sn = Math.sin(e.yaw), cs = Math.cos(e.yaw), f = 0.85 + 0.15 * Math.sin(t * 61 + e.id); dot(e.x - sn * 7.4, e.y + 0.05, e.z - cs * 7.4, 0.62 * f, 5.5, 2.3, 0.7, 2.6 * f, e.yaw); }
  const R = S.rot; R.count = n; R.visible = n > 0; if (n) { R.instanceMatrix.clearUpdateRanges(); R.instanceMatrix.addUpdateRange(0, n * 16); R.instanceMatrix.needsUpdate = true; }
  const L = S.glo; L.count = ng; L.visible = ng > 0; if (ng) { L.instanceMatrix.clearUpdateRanges(); L.instanceMatrix.addUpdateRange(0, ng * 16); L.instanceMatrix.needsUpdate = true; L.instanceColor.clearUpdateRanges(); L.instanceColor.addUpdateRange(0, ng * 3); L.instanceColor.needsUpdate = true; }
}

/* ---- searchlights ---- */
/** nothing of the city between two points (sampled every three metres or so) */
export function clearLine(C, ax, ay, az, bx, by, bz) { const d = Math.hypot(bx - ax, by - ay, bz - az), n = Math.min(60, Math.max(2, Math.ceil(d / 3))); for (let i = 1; i < n; i++) { const u = i / n; if (C.solidAt(ax + (bx - ax) * u, ay + (by - ay) * u, az + (bz - az) * u)) return false; } return true; }
function lamp(G, e, dt) {   /* where this helicopter's light points: it follows what the crew sees, and searches when they see nothing */
  const m = e.target && e.target.alive ? e.target : G.player; if (!m) return null; const L = e.sl || (e.sl = { x: m.x + 30, y: G.ents.groundY(m.x, m.z), z: m.z + 30, seen: false, chk: 0, lost: 0, lx: m.x, lz: m.z, a: e.id, hold: 0, len: 60, hx: m.x, hy: 0, hz: m.z, k: 0 });
  const sn = Math.sin(e.yaw), cs = Math.cos(e.yaw), ox = (L.ox = e.x + sn * 2.6), oy = (L.oy = e.y + 0.9), oz = (L.oz = e.z + cs * 2.6), cy = m.y + 1.15 * m.R, C = G.city;
  L.chk -= dt; if (L.chk <= 0) {
    L.chk = 0.22; const far = Math.hypot(m.x - ox, m.z - oz) > 130 + 16 * m.R, see = !far && !m.subm && (clearLine(C, ox, oy, oz, m.x, cy, m.z) || clearLine(C, ox, oy, oz, m.x, m.y + 2 * m.R, m.z)), was = L.seen;
    if (see) { L.hold += 0.22; const near = Math.hypot(L.x - m.x, L.z - m.z) < 10 + 2.2 * m.R; if (!L.seen && (near || L.hold > 2.6)) { L.seen = true; S.stats.found++; } } else { L.hold = 0; if (L.seen) { L.lost += 0.22; if (L.lost > 0.6) { L.seen = false; S.stats.lost++; } } }
    if (see) L.lost = 0; if (L.seen && was) { L.lx = m.x; L.lz = m.z; L.st = 0; }
  }
  let tx, ty, tz, sp;
  if (L.seen) { tx = m.x + Math.sin(G.t * 1.3 + e.id) * 0.35 * m.R; ty = cy; tz = m.z + Math.cos(G.t * 1.1 + e.id) * 0.35 * m.R; sp = 3.2; }
  else { L.st = (L.st || 0) + dt; L.a += dt * (0.55 + 0.25 * Math.sin(L.st * 0.4)); const r = Math.min(12 + 5 * m.R, 5 + 6 * L.st) * (0.55 + 0.45 * Math.sin(L.st * 0.9 + e.id)); tx = L.lx + Math.cos(L.a) * r; tz = L.lz + Math.sin(L.a) * r; ty = G.ents.groundY(tx, tz) + 0.5; sp = 1.5; if (L.st > 9) { L.lx += (m.x - L.lx) * 0.25 * dt; L.lz += (m.z - L.lz) * 0.25 * dt; } }   /* after a while word comes in from below where it went */
  const k = 1 - Math.exp(-sp * dt); L.x += (tx - L.x) * k; L.y += (ty - L.y) * k; L.z += (tz - L.z) * k;
  L.hit = (L.hit || 0) - dt; const dx = L.x - ox, dy = L.y - oy, dz = L.z - oz, d = Math.hypot(dx, dy, dz) || 1; L.dx = dx / d; L.dy = Math.min(-0.03, dy / d); L.dz = dz / d;
  if (L.hit <= 0) {   /* how far it reaches: a wall, a roof, the monster or the street */
    L.hit = 0.06; const on = L.seen && d > 0; let q = on ? d - 0.5 * m.R : d + 60, st = Math.max(2.5, q / 55), wall = 0; for (let s = 4; s < q; s += st) { const x = ox + L.dx * s, y = oy + L.dy * s, z = oz + L.dz * s; if (y < G.ents.groundY(x, z)) { q = s; break; } if (C.solidAt(x, y, z)) { q = s; wall = 1; break; } } L.to = Math.max(4, q); L.wall = wall;
  }
  L.len += (L.to - L.len) * Math.min(1, dt * 14); return L;
}
const BEST = [];
function beams(G, dt) {
  const cone = S.cone, mood = G.world.moodKey, H = list('heli'); if (!cone) return; let n = 0; const low = G.quality === 'low' || !!(G.Q && G.Q.mobile), lv = G.lvlState || null, cap = low ? 2 : lv && lv.pr < 0.8 ? 3 : NB, pools = low ? 0 : lv && lv.pr < 0.8 ? 1 : G.quality === 'high' ? 3 : 2;
  if (mood !== 'day' && H && H.length && S.on) {
    const cp = G.camera.position, K = mood === 'night' ? 1 : 0.45; BEST.length = 0;
    for (const e of H) { if (!e.alive || e.abs || e.phys || (e.mr && e.mr.born >= 0 && G.ents.t - e.mr.born < 4)) continue; const L = lamp(G, e, dt); if (!L) continue; L.k += (1 - L.k) * Math.min(1, dt * 1.2); L.e = e; L.cd = Math.hypot(e.x - cp.x, e.z - cp.z); BEST.push(L); }
    BEST.sort((a, b) => a.cd - b.cd); S.near = BEST.length ? BEST[0] : null; S.lit = 0; for (const L of BEST) if (L.seen) S.lit++;
    for (const L of BEST) {
      if (n >= cap) break; const m = L.e.target || G.player, R = m ? m.R : 1, w = clamp(L.len * 0.05 + 0.17 * R, 2, 0.16 * L.len + 2); _d.set(L.dx, L.dy, L.dz); _q.setFromUnitVectors(_Z, _d); _m.compose(_p.set(L.ox, L.oy, L.oz), _q, _s.set(w, w, L.len + 0.6 * w)); cone.setMatrixAt(n, _m); /* a camera near a beam or inside it sees less and less of it: haze, never a white picture */
      const vx = cp.x - L.ox, vy = cp.y - L.oy, vz = cp.z - L.oz, al = vx * L.dx + vy * L.dy + vz * L.dz, ra = Math.sqrt(Math.max(0, vx * vx + vy * vy + vz * vz - al * al)), ed = Math.hypot(Math.max(0, ra - w * clamp(al / L.len, 0, 1)), Math.max(0, -al, al - L.len)), fq = clamp(ed / (1.8 * w + 8), 0, 1);
      S.aK.array[n] = 0.6 * L.k * K * Math.max(0.035, fq * fq * (3 - 2 * fq));
      if (n < pools) { const b = Math.min(L.len, L.len - 0.35 * w); lightHold(L, L.ox + L.dx * b, L.oy + L.dy * b + 0.25 * w, L.oz + L.dz * b, 3.6 * w + 8, 0xd4e4ff, (L.seen ? 1.3 : 1.5) * L.k * K); }
      dot2(L); n++;
    }
  } else { S.lit = 0; S.near = null; }
  S.stats.beams = n; cone.count = n; cone.visible = n > 0; if (n) { cone.instanceMatrix.needsUpdate = true; S.aK.needsUpdate = true; }
}
function dot2(L) { if (ng < NG) { dot(L.ox, L.oy, L.oz, 0.34, 7, 7.6, 9); const g = S.glo; g.count = ng; g.visible = true; g.instanceMatrix.clearUpdateRanges(); g.instanceMatrix.addUpdateRange(0, ng * 16); g.instanceColor.clearUpdateRanges(); g.instanceColor.addUpdateRange(0, ng * 3); } }

/* ---- the eye: one unarmed police helicopter until the gunships are there ---- */
function eye(G, dt, m) {
  let e = S.eye; if (e && (!e.alive || e.abs)) { S.eye = null; S.eyeT = 25; e = null; }
  const want = S.step >= 2 && S.step < 5; S.eyeT -= dt;
  if (!want) { if (e) { e.leave = (e.leave || 0) + dt; if (e.leave > 14 || S.step < 2) { if (Math.hypot(e.x - G.camera.position.x, e.z - G.camera.position.z) > 260 + 12 * m.R) { G.ents.remove(e); S.eye = null; } } } return; }
  if (e) { e.leave = 0; e.target = m; return; } if (S.eyeT > 0) return; S.eyeT = 4;
  const a = Math.random() * TAU, d = 190 + 9 * m.R, x = m.x + Math.cos(a) * d, z = m.z + Math.sin(a) * d; const h = G.ents.add('heli', x, G.ents.groundY(x, z) + 45 + 2 * m.R, z, { yaw: Math.atan2(m.x - x, m.z - z) }); if (!h) return;   /* it comes in from the air, from beyond the houses */
  h.police = true; h.target = m; h.tint = 0x9fb8ee; const b = h.k.batch; b.mesh.setColorAt(h.slot, _c.set(h.tint)); b.cdirty = true; h.mr = { t0: -1, dl: 1e9, act: false, goal: null, boost: false, born: -99, ft: 1e9 }; S.eye = h;
}

/* ---- roadblocks ---- */
const seenBy = (G, x, y, z) => { const c = G.camera, p = c.position, dx = x - p.x, dy = y - p.y, dz = z - p.z, d = Math.hypot(dx, dy, dz); if (d < 45) return true; c.getWorldDirection(_d); if ((dx * _d.x + dy * _d.y + dz * _d.z) / d < 0.45) return false; return d < 900 && clearLine(G.city, p.x, p.y, p.z, x, y + 1.5, z); };
function spare(tr, cam, key) { let b = null, bd = 150 * 150; for (const v of tr.vs) { if (v.mode !== 0 || v.key !== key || v.em || !v.e.alive) continue; const d = (v.e.x - cam.x) ** 2 + (v.e.z - cam.z) ** 2; if (d > bd) { bd = d; b = v; } } return b; }
function build(G, m, step) {
  const E = G.ents, tr = E.traffic; if (!tr || !tr.net || !tr.react) return; const rc = 34 + 9 * m.R, lanes = tr.net.lanes, cam = G.camera.position; let S1 = null, bs = 1e9;
  const fx = m.x - cam.x, fz = m.z - cam.z, fd = Math.hypot(fx, fz) || 1; const far = 92 + 6 * m.R;   /* so far off they may be seen coming */
  for (let k = 0, q = 0, N = lanes.length; k < N + 26; k++) {   /* first the street the player looks down, then anywhere around */
    const L = k < N ? lanes[k] : lanes[(Math.random() * N) | 0]; if (k === N && S1) break; if (!L || !L.rev || L.len < 34 || L.n > 3 || L.rev.n > 3) continue;
    if (k < N) { const px = L.ax - m.x, pz = L.az - m.z; if (Math.abs(px * L.dz - pz * L.dx) > 10 + 0.4 * m.R || L.dx * fx + L.dz * fz > -0.75 * fd || ++q > 40) continue; } const x = L.ax + L.dx * L.len * 0.5, z = L.az + L.dz * L.len * 0.5, dx = m.x - x, dz = m.z - z, d = Math.hypot(dx, dz); if (d < rc * 0.75 || d > (k < N ? 330 + 10 * m.R : rc * 1.9 + 50)) continue;
    if ((dx * L.dx + dz * L.dz) / d < 0.55) continue;   /* the lane leads towards the monster: the cars it holds back come from outside */
    let ok = true; for (const b of S.rb) if (Math.hypot(b.x - x, b.z - z) < 70 + 3 * m.R) { ok = false; break; } if (!ok || (Math.hypot(x - cam.x, z - cam.z) < far && seenBy(G, x, L.y0 || 4, z))) continue;
    for (const v of tr.vs) if (v.mode !== 2 && Math.hypot(v.e.x - x, v.e.z - z) < (k < N ? 9 : 15)) { ok = false; break; } if (!ok) continue;
    const sc = Math.abs(d - rc) - 25 * ((m.x - cam.x) * -dx + (m.z - cam.z) * -dz > 0 ? 1 : 0); if (sc < bs) { bs = sc; S1 = L; }   /* rather in front of the player than behind */
  }
  if (!S1) return; const L = S1, lo = tr.laneOff, rx = -L.dz, rz = L.dx, cx = L.ax + L.dx * L.len * 0.5 - rx * lo, cz = L.az + L.dz * L.len * 0.5 - rz * lo, y = L.y0 || E.groundY(cx, cz), yaw = Math.atan2(L.dx, L.dz), army = step >= 3, H0 = L.len * 0.5, lite = LO || !!(G.Q && G.Q.mobile), rb = { x: cx, y, z: cz, t: 0, L, cars: [], props: [], blk: [], army, away: 0 };
  const put = (key, a, s, dy, car) => { const e = E.add(key, cx + L.dx * a + rx * s, y, cz + L.dz * a + rz * s, { yaw: yaw + dy }); if (!e) return null; if (car) { e.parked = true; if (e.di >= 0) E.undyn(e); rb.cars.push({ e, key, id: e.id, mode: 0, acc: 0, spd: 0, brake: 0, blink: 0, em: true, W: 1.9, still: true }); } else { rb.props.push(e); } return e; };
  for (let i = 0; i < 2; i++) { const key = army && i ? 'jeep' : 'police', v = key === 'police' ? spare(tr, cam, 'police') || spare(tr, cam, 'car') : spare(tr, cam, 'car'); if (!v) continue; tr.removeSilent(v); const a1 = i ? 0.6 : -0.4, s1 = i ? 3.3 : -3.3, y1 = (i ? -1 : 1) * (1.15 + 0.2 * Math.random()), a0 = i ? 14 - H0 : 5 - H0, e = put(key, a0, lo, 0, true); if (e) Object.assign(rb.cars[rb.cars.length - 1], { u: 0, a0, a1, s0: lo, s1, y1 }); }   /* they drive up the street, blue light on, and swing across it */   /* cruisers come out of the traffic far away: no more vehicles than before */
  if (!rb.cars.length) return; const np = lite ? 2 : 4; rb.left = np; rb.nt = 4.6; rb.next = () => { const i = --rb.left; put(army && (i & 1) ? 'hedgehog' : 'barrier', 6.2 + 0.5 * Math.random(), (i - (np - 1) / 2) * 12 / np, 0.12 * (Math.random() - 0.5), false); };   /* then the barriers go up, one after the other */
  const R = tr.react, mid = L.len * 0.5; rb.blk.push(R.addBlock(L, mid - 6, mid + 8, 0, 3.4, rb, 1e9)); rb.blk.push(R.addBlock(L.rev, L.rev.len * 0.5 - 8, L.rev.len * 0.5 + 6, 0, 3.4, rb, 1e9)); S.rb.push(rb); S.stats.blocks++;
}
const ease = (u) => u * u * (3 - 2 * u);
function arrive(G, b, dt) {
  const L = b.L, E = G.ents; for (const c of b.cars) { if (!(c.u < 1) || !c.e.alive || c.e.abs || c.e.phys) continue; c.u = Math.min(1, c.u + dt / 4.2); const e = c.e, u = c.u * (2 - c.u), w = ease(clamp((c.u - 0.45) / 0.5, 0, 1)), a = c.a0 + (c.a1 - c.a0) * u, s = c.s0 + (c.s1 - c.s0) * w; e.yaw = Math.atan2(L.dx, L.dz) + c.y1 * w; e.x = b.x + L.dx * a - L.dz * s; e.z = b.z + L.dz * a + L.dx * s; c.spd = 9 * (1 - c.u); c.acc = c.u > 0.5 ? -2 : 0; E.hashMove(e); E.write(e); }
  if (b.left > 0 && b.t > b.nt) { b.nt = b.t + 0.7; b.next(); }
}
function drop(G, rb, take) {
  const E = G.ents, tr = E.traffic; for (const b of rb.blk) if (b.owner === rb) tr.react.dropBlock(b); rb.blk.length = 0;
  if (take) { for (const c of rb.cars) if (c.e.alive && !c.e.abs) { E.remove(c.e); const N = G.city.nodeList; for (let k = 0; k < 12; k++) { const n = N[(Math.random() * N.length) | 0]; if (!n || Math.hypot(n.x - G.camera.position.x, n.z - G.camera.position.z) < 220) continue; E.add(c.key === 'jeep' ? 'car' : c.key, n.x, rb.y, n.z, { drive: { a: n, b: n.adj[0], t: 20, v: 0, lane: 1 } }); break; } } for (const e of rb.props) if (e.alive && !e.abs) E.remove(e); }
}
function cordon(G, dt, m) {
  const cam = G.camera.position; S.rbT -= dt; let np = 0;
  for (let i = S.rb.length - 1; i >= 0; i--) {
    const b = S.rb[i]; b.t += dt; arrive(G, b, dt); let up = 0; for (const c of b.cars) if (c.e.alive && !c.e.abs && !c.e.phys && !(c.e.top && c.e.top.s > 0)) up++; for (const e of b.props) if (e.alive) np++;
    if (up < b.cars.length) { S.stats.broken++; drop(G, b, false); S.rb.splice(i, 1); S.rbT = Math.max(S.rbT, 5); (S.left || (S.left = [])).push(b); if (S.left.length > 3) clean(G, S.left.shift()); continue; }   /* smashed: what is left stays lying there */
    const d = Math.hypot(b.x - m.x, b.z - m.z); b.away = d > 80 + 17 * m.R || !S.step ? b.away + dt : 0; if (b.away > 4 && !seenBy(G, b.x, b.y, b.z)) { drop(G, b, true); S.rb.splice(i, 1); }
  }
  S.stats.props = np; if (S.rbT > 0) return; S.rbT = 1.2; const lite = LO || !!(G.Q && G.Q.mobile), max = !S.step ? 0 : lite ? 1 : S.step === 1 ? 2 : S.step === 2 ? 3 : 4; if (S.rb.length < max) build(G, m, S.step);
}
function clean(G, b) { if (!seenBy(G, b.x, b.y, b.z)) drop(G, b, true); }
/** the vehicles of the roadblocks, for the lamps of js/trafficViz.js */
export const standing = [];
function lampsOf(G) { standing.length = 0; standing.ents = G.ents; if (S.G === G) for (const b of S.rb) for (const c of b.cars) if (c.e.alive && !c.e.abs && !c.e.phys) standing.push(c); }

/* ---- sound ---- */
function sound(G, dt, m) {
  const A = G.audio, P = G.player; if (!A || !A.ctx) return;
  /* one rotor loop: the nearest helicopter; more of them make it fuller */
  const H = list('heli'), L = A.cam; let h = null, bd = 1e18, n = 0; if (H) for (const e of H) { if (!e.alive || e.abs || e.phys) continue; const d = (e.x - L.x) ** 2 + (e.z - L.z) ** 2 + (e.y - G.camera.position.y) ** 2; if (d < bd) { bd = d; h = e; } n++; }
  S.sT = (S.sT || 0) - dt; if (h && !S.snd && !A.muted) S.snd = rotorSound(A, 'siege-rotor', { lease: 2.5, rate: 11.5, gain: 0.55, onStop: () => { S.snd = null; } }); if (S.snd && S.sT <= 0) { S.sT = 0.1; if (h) S.snd.set(A.muted ? 0 : Math.min(1, 0.5 + 0.12 * n), h.x, h.z); else { S.quiet = (S.quiet || 0) + 0.1; S.snd.set(0, m.x, m.z); if (S.quiet > 3) { S.quiet = 0; S.snd.stop(); S.snd = null; } } if (h) S.quiet = 0; }
  if (!S.on) return;
  /* a megaphone at the nearest roadblock, else from the helicopter: a voice, no words */
  S.mega -= dt; if (S.mega <= 0 && S.step >= 1) { S.mega = 9 + 7 * Math.random(); let b = null, d0 = 90 + 14 * m.R; for (const r of S.rb) { const d = Math.hypot(r.x - m.x, r.z - m.z); if (d < d0) { d0 = d; b = r; } } const q = b || (S.eye && Math.hypot(S.eye.x - m.x, S.eye.z - m.z) < 120 + 8 * m.R ? S.eye : null); if (q) { G.sfx('megaphone', q.x, q.z, 0.55); S.stats.mega++; } else S.mega = 3; }
}
/** the siren of the whole city: once, when the army is called out. Everywhere but in the siege modes: as before (big = a monster of R 2 or more is about) */
export function airRaid(G, big) { if (!S.on || S.G !== G) return big; return S.air > 0; }

/* ---- people and incidents ---- */
const PEOPLE = ['person0', 'person1', 'person2', 'person3', 'person4', 'person5'];
/* somebody of the everyday crowd far away whom nobody sees: the pool the streets near the monster are filled from (no more people than before) */
function farWalker(G, m, far) { const c = G.camera.position; for (let k = 0; k < 10; k++) { const L = list(PEOPLE[(Math.random() * 6) | 0]); if (!L || !L.length) continue; const e = L[(Math.random() * L.length) | 0]; if (!e.alive || e.abs || e.phys || !e.walk || e.lure || e.hzM || (e.rx && e.rx.s)) continue; if (Math.hypot(e.x - m.x, e.z - m.z) < far || seenBy(G, e.x, e.y, e.z)) continue; e.visT = 0; if (Math.hypot(e.x - c.x, e.z - c.z) < far * 0.8) continue; return e; } return null; }
function moveTo(G, e, x, z) { const E = G.ents; e.x = x; e.z = z; e.y = E.groundY(x, z); E.hashMove(e); }
function crowd(G, dt, m) {
  S.cT = (S.cT || 0) - dt; if (S.cT > 0 || !(m.R > 2)) return; S.cT = CROWD.lite ? 1.2 : 0.35; const near = 50 + 9 * m.R, cp = G.camera.position, fx = m.x - cp.x, fz = m.z - cp.z, fa = Math.atan2(fz, fx), want = CROWD.lite ? 8 : m.R < 4 ? 16 : m.R < 7 ? 26 : 38; let n = 0;
  for (const k of PEOPLE) { const L = list(k); if (L) for (const e of L) if (e.walk && e.alive && !e.abs && Math.abs(e.x - m.x) < near && Math.abs(e.z - m.z) < near && (e.x - m.x) * fx + (e.z - m.z) * fz > 0) n++; } S.stats.people = n; if (n >= want) return;
  const e = farWalker(G, m, near + 60); if (!e) return; const B = G.city.blocks; if (!B) return;
  for (let k = 0; k < 8; k++) { const a = fa + (Math.random() - 0.5) * 2, d = near * (0.35 + 0.6 * Math.random()), b = G.city.blocks.get(G.city.bkey(Math.round((m.x + Math.cos(a) * d) / 80), Math.round((m.z + Math.sin(a) * d) / 80))); if (!b || (b.sp && b.sp.blocks && b.sp.blocks.length > 1)) continue; const w = e.walk, s = Math.random() * 8 * w.edge, p = G.city.loopPos(b, s, w.edge); if (Math.hypot(p.x - m.x, p.z - m.z) < 9 + 1.6 * m.R || (Math.hypot(p.x - cp.x, p.z - cp.z) < 105 + 2 * m.R && seenBy(G, p.x, 5, p.z)) || G.city.solidAt(p.x, 6, p.z)) continue;   /* so far off that a figure is a few pixels, or out of sight */ e.walk = { b, s, dir: w.dir, edge: w.edge, lat: 0 }; moveTo(G, e, p.x, p.z); S.stats.moved = (S.stats.moved || 0) + 1; return; }
}
/* the driver of an abandoned car: gets out beside it and runs for the pavement */
CROWD.getOut = (c) => { const G = S.G; if (!G || !S.mode) return; const m = G.player, e = m && farWalker(G, m, 90 + 9 * m.R); if (!e || !G.city.blocks) return; const x = c.x - Math.cos(c.yaw) * -1.6, z = c.z + Math.sin(c.yaw) * -1.6, b = G.city.blocks.get(G.city.bkey(Math.round(x / 80), Math.round(z / 80))); if (!b || (b.sp && b.sp.blocks && b.sp.blocks.length > 1)) return; const w = e.walk, g = w.edge, X = clamp(x - b.cx, -g, g), Z = clamp(z - b.cz, -g, g), sideX = Math.abs(x - b.cx) > Math.abs(z - b.cz), s = sideX ? (x > b.cx ? 2 * g + Z + g : 6 * g + g - Z) : z < b.cz ? X + g : 4 * g + g - X; e.walk = { b, s, dir: 1, edge: g, lat: 0 }; moveTo(G, e, x, z); if (e.rx) e.rx.of = clamp(Math.max(Math.abs(x - b.cx), Math.abs(z - b.cz)) - g, 0, 9); };
/* how near a road leads to a place: the streets run between the blocks (80 m apart) */
const reachR = (x, z) => { const f = (v) => Math.abs(v - Math.round(v / 80) * 80); return clamp(40 - Math.max(f(x), f(z)) + 11, 16, 52); };
/** a building came down here (Game.onCollapse) */
export function siegeFall(G, b, n) { if (S.G !== G || !S.mode || n < 90) return; if (CROWD.inc.length < 10) CROWD.inc.push({ x: b.cx, z: b.cz, y: 0, r: reachR(b.cx, b.cz), fire: false, left: 14, t: 0, v: null, there: false }); }
/* the water: drops on a ballistic arc from the roof of the engine to the nearest flame, a splash where they land */
const W0 = [0.9, 0.95, 1, 0.5], W1 = [0.85, 0.92, 1, 0.14];
function hose(G, q) {
  const e = q.v.e, F = G.destroy.fires, P = G.fx && G.fx.norm; if (!P) return; let x = q.x, y = q.y + 0.6, z = q.z, bd = 1e9; for (const f of F) { const d = Math.hypot(f.x - e.x, f.z - e.z); if (d < bd && Math.hypot(f.x - q.x, f.z - q.z) < 16) { bd = d; x = f.x; y = f.y + 0.6; z = f.z; } }
  const ox = e.x, oy = e.y + 3.7, oz = e.z, d = Math.hypot(x - ox, z - oz), T = clamp(d / 19, 0.7, 2.2); for (let i = 0; i < 4; i++) { const j = 0.94 + 0.12 * Math.random(), a = (Math.random() - 0.5) * 0.7, u = Math.random() * 0.05, vx = (x - ox) / T * j + a, vy = (y - oy) / T + 4.9 * T, vz = (z - oz) / T * j + a; P.spawn(ox + vx * u, oy + vy * u, oz + vz * u, vx, vy, vz, T * j, 0.16, 0.8, W0, W1, 9.8, 0); }
  if (Math.random() < 0.25) G.fx.spray(x, y, z, 1.3, 4, 0.6);
}
/* an engine wedged in a jam that nobody looks at: it comes from another street instead (the same number of vehicles) */
function bypass(G, q, dt) {
  const v = q.v, E = G.ents, tr = E.traffic; if (!v || v.inc !== q || q.there || v.mode !== 0 || !v.e.alive) { q.st = 0; return; } q.st = v.spd < 0.5 ? (q.st || 0) + dt : Math.max(0, (q.st || 0) - 0.5 * dt); if (q.st < 6) return; const c = G.camera.position; if (seenBy(G, v.e.x, v.e.y, v.e.z) && (q.st < 13 || Math.hypot(v.e.x - c.x, v.e.z - c.z) < 110)) return;
  const m = G.player, A = tr.net.lanes; let B = null, bd = 0.75 * Math.hypot(v.e.x - q.x, v.e.z - q.z); for (let k = 0, k0 = (Math.random() * A.length) | 0; k < A.length; k++) { const L = A[(k0 + k) % A.length]; if (!L || L.len < 40 || L.n > 1) continue; const p = L.len * 0.45, x = L.ax + L.dx * p, z = L.az + L.dz * p, d = Math.hypot(x - q.x, z - q.z); if (d > bd || d < q.r + 20 || (q.x - x) * L.dx + (q.z - z) * L.dz < 0.05 * d || (m && Math.hypot(m.x - x, m.z - z) < 30 + 4 * m.R) || !tr.slotFree(L, p, 12, 6) || (Math.hypot(x - G.camera.position.x, z - G.camera.position.z) < 150 && seenBy(G, x, L.y0 || 4, z))) continue; let shut = false; for (const b of S.rb) if (b.L === L || b.L === L.rev) shut = true; if (shut) continue; B = L; bd = d; }
  if (!B) return; const L = B, p = L.len * 0.45, key = v.key; tr.removeSilent(v); E.add(key, L.ax + L.dx * p, L.y0 || 4, L.az + L.dz * p, { drive: { a: L.from.ref, b: L.node.ref, t: p + L.from.rb, v: 0, lane: 1 }, yaw: L.yaw }); q.v = null; q.st = 0; S.stats.bypass = (S.stats.bypass || 0) + 1;
}
function incidents(G, dt) {
  const I = CROWD.inc, D = G.destroy; for (let i = I.length - 1; i >= 0; i--) { const q = I[i]; q.t += dt; if (q.left <= 0 || q.t > 150) { I.splice(i, 1); continue; } bypass(G, q, dt);
    if (q.fire && q.there && q.v && q.v.e && q.v.mode === 0 && q.v.inc === q) { q.w = (q.w || 0) - dt; if (q.w <= 0) { q.w = LO ? 0.2 : 0.03; hose(G, q); } if (q.left < 4 && !q.done) { q.done = true; D.extinguish(q.x, q.z, 9); S.stats.outed = (S.stats.outed || 0) + 1; } } }
  S.iT = (S.iT || 0) - dt; if (S.iT > 0) return; S.iT = 1.4; const F = D && D.fires; if (!F || !F.length || I.length >= 8) return; const f = F[(Math.random() * F.length) | 0]; if (f.size !== undefined && f.size < 0.8) return; for (const q of I) if (q.fire && Math.hypot(q.x - f.x, q.z - f.z) < 30) return; I.push({ x: f.x, z: f.z, y: f.y, r: reachR(f.x, f.z), fire: true, left: 14, t: 0, v: null, there: false });
}

/* ---- jets ---- */
function jets(G, dt) {
  const J = list('jet'), cp = G.camera.position;
  if (J) for (const e of J) { if (!e.alive || e.abs || e.phys) continue; const d = Math.hypot(e.x - cp.x, e.z - cp.z), q = e.jp || (e.jp = { d, min: 1e9, s: 0 }); const v = (q.d - d) / Math.max(dt, 1e-3); q.d = d; q.min = Math.min(q.min, d);
    if (q.s === 0 && v > 20 && d < v * 1.5 && d < 420) { q.s = 1; S.stats.passes++; G.sfx('jetpass', e.x + Math.sin(e.yaw) * 60, e.z + Math.cos(e.yaw) * 60, 0.9); }
    if (q.s === 1 && v < 0) { q.s = 2; S.boom.push({ t: clamp(q.min / 340 + 0.45, 0.5, 1.8), x: e.x, z: e.z, v: clamp(1 - q.min / 520, 0.25, 1) }); } }
  for (let i = S.boom.length - 1; i >= 0; i--) { const b = S.boom[i]; b.t -= dt; if (b.t > 0) continue; S.boom.splice(i, 1); S.stats.booms++; G.sfx('sonic', b.x, b.z, 0.9 * b.v); if (G.fx) G.fx.addShake(0.16 * b.v); if (b.v > 0.55 && Math.random() < 0.6) G.sfx('glass', b.x, b.z, 0.5); }
}

/** every step of a match, after the entities have moved */
export function siegeTick(G, dt) {
  if (!S.grp || S.G !== G || S.grp !== G.grp || (G.tier | 0) > 0) { if (S.snd && S.G) { S.snd.stop(); S.snd = null; } standing.length = 0; if (S.G === G || !S.G) CROWD.on = false; if (S.cone) S.cone.visible = S.rot.visible = S.glo.visible = false; return; }
  if (S.sid !== G.sessionId) { S.sid = G.sessionId; for (const b of S.rb) for (const q of b.blk) if (q.owner === b && G.ents.traffic) G.ents.traffic.react.dropBlock(q); reset(); }
  S.t += dt; S.mode = siegeMode(G); CROWD.on = S.mode; CROWD.lite = LO || G.quality === 'low' || !!(G.Q && G.Q.mobile); S.on = S.mode && !!G.cfg.military;   /* ONLINE: each PC has its own army; what it hits counts there (js/networld.js) */
  let m = G.player, big = 0; for (const q of G.monsters) if (q.alive && !q.human && q.R > big) { big = q.R; if (!m || !m.alive || q.R > 1.6 * m.R) m = q; } if (!m || !m.alive) return;
  if (S.mode) { incidents(G, dt); crowd(G, dt, m); }
  const st = S.on ? siegeStep(big, 0) : 0; if (st > S.step) { S.stepT += dt; if (S.stepT > 1.2 || st - S.step > 1) { if (st >= 3 && !S.airAt) { S.airAt = S.t; S.air = 42; S.stats.raids++; } S.step++; S.stepT = 0; } } else { S.stepT = 0; if (st < S.step) S.step = st; }   /* one step at a time, so that each is seen */
  if (S.air > 0) S.air -= dt;
  flyers(G, dt);
  if (S.on) { eye(G, dt, m); cordon(G, dt, m); jets(G, dt); beams(G, dt); } else { if (S.eye) { if (S.eye.alive) G.ents.remove(S.eye); S.eye = null; } if (S.cone) S.cone.visible = false; }
  lampsOf(G); sound(G, dt, m);
}
