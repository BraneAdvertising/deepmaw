// CONTACT (owner: the fight lane): bodies have substance. The rigged monsters are balls on their posed bones (hips, spine, chest, neck, head, thighs, root of the tail ...), sized by the real skin; where the balls of
// two monsters overlap they are pushed apart, the lighter one further, and stop. Before, a monster was one circle round the point under its jaws: its trunk swept through everybody.
//   contacts(G, dt)     once per step, from meleeTick, after all monsters moved and posed        ringK(a, b)   Monster.update: size of the old circle for this pair (small when the balls do the work)
//   ballsOf(c)          the balls of a form (made once, while it loads)                            CT.of(a, b)  the contact of this step: overlap, direction a -> b, point
// The shoving match: two that lean on each other with their feet working lock up (m.lock): hands on the other's shoulders, heads past each other, the heavier one walks the other one back (js/clinch_pose.js poses it).
// Units: radii of the smaller of the two, seconds. No allocation per frame. Costs nothing while nobody is near.
import * as THREE from 'three';
import { clamp, angDiff, UNIT } from './util.js';
import { sitesOf, skel } from './melee_rig.js';
import { FH } from './building.js';

const V3 = THREE.Vector3;
/* part: which piece of the body, solid: how much of its overlap counts (0: only for hands and pictures) */
const GROUPS = [['hips', /^hips$/, 1], ['spine_1', /^spine_1$/, 1], ['spine_2', /^spine_2$/, 1], ['chest', /^chest$/, 1], ['neck_1', /^neck/, 0.75], ['head', /^(head|jaw)/, 0.7], ['thigh_L', /^thigh_L/, 0.8], ['thigh_R', /^thigh_R/, 0.8], ['upperarm_L', /^upperarm_L/, 0.5], ['upperarm_R', /^upperarm_R/, 0.5], ['shin_L', /^(shin|foot|toe)_L/, 0.4], ['shin_R', /^(shin|foot|toe)_R/, 0.4]];
const later = (f) => (typeof requestIdleCallback === 'function' ? requestIdleCallback(f, { timeout: 2000 }) : setTimeout(f, 80));
const kzOf = (m) => { const k = m && m.model && m.model.kz; return k && k.cur && !k.dead ? k.cur : null; };

/** { n, b: bone index, c: centre in the bind space, r: radius, s: solid } */
export function ballsOf(c) {
  const f = c.form; if (f._ct) return f._ct; const S = sitesOf(c), K = skel(c), out = { n: 0, b: [], c: [], r: [], s: [], id: [], lim: [] }, L = GROUPS.slice(); if (!K) return (f._ct = out);
  const tails = [...new Set(K.bones.map((b) => b.name).filter((n) => /^(x_)?tail_\d+$/.test(n)))].sort((a, b) => +a.match(/\d+/)[0] - +b.match(/\d+/)[0]), nt = tails.length; if (nt) for (let k = 0; k < 3; k++) { const a = Math.floor(k * nt / 3), z = Math.floor((k + 1) * nt / 3), set = new Set(tails.slice(a, z)); L.push([tails[Math.min(nt - 1, Math.floor((a + z - 1) / 2))], { test: (n) => set.has(n) }, k === 0 ? 0.7 : 0]); }
  for (const [bone, re, s] of L) {
    const bi = K.bones.findIndex((b) => b.name === bone); if (bi < 0) continue; const P = [], q = new V3(); for (let i = 0; i < S.n; i++) if (re.test(S.bone[i])) { const p = new V3(S.P[i * 3], S.P[i * 3 + 1], S.P[i * 3 + 2]); P.push(p); }
    const bp = f.bones[bone] ? new V3().fromArray(f.bones[bone].position) : null; if (!P.length && !bp) continue; if (P.length) { const lo = new V3(1e9, 1e9, 1e9), hi = new V3(-1e9, -1e9, -1e9); for (const p of P) { lo.min(p); hi.max(p); } q.addVectors(lo, hi).multiplyScalar(0.5); if (bp) q.lerp(bp, P.length < 4 ? 0.6 : 0.25); if (/^(hips|spine|chest|neck|head)/.test(bone)) q.x = 0; } else q.copy(bp);
    const D = P.map((p) => p.distanceTo(q)).sort((a, b) => a - b), r = D.length > 2 ? D[Math.floor(D.length * 0.42)] : 0.24; out.b.push(bi); out.c.push(q); out.r.push(clamp(r, 0.1, 0.62)); out.s.push(s); out.id.push(bone); out.lim.push(/arm/.test(bone) ? (bone.endsWith('L') ? 1 : 2) : /thigh|shin/.test(bone) ? (bone.endsWith('L') ? 3 : 4) : /tail/.test(bone) ? 5 : /head|neck/.test(bone) ? 0 : -1); out.n++;
  }
  return (f._ct = out);
}
export const warmBalls = (c) => { if (!c.form._ct) later(() => { try { ballsOf(c); } catch (e) { /* made at the first contact */ } }); };
const _m = new THREE.Matrix4(), _p = new V3(), _q = new V3();
/** the balls of a monster in the world now, into W (x, y, z, r per ball) */
export function ballsAt(m, c, W) {
  const B = ballsOf(c), K = skel(c), b = m.body; for (let i = 0; i < B.n; i++) { const j = i * 4; let r = B.r[i]; if (b && b.n && B.lim[i] >= 0) { const p = b.L[B.lim[i]]; if (p && p.len < (B.lim[i] === 0 ? 0.9 : 0.5)) r = 0; } _m.multiplyMatrices(K.bones[B.b[i]].matrixWorld, K.boneInverses[B.b[i]]); _p.copy(B.c[i]).applyMatrix4(_m); W[j] = _p.x; W[j + 1] = _p.y; W[j + 2] = _p.z; W[j + 3] = r * m.R; } return B;
}

export const CT = { on: true, slack: 0.05, stats: { max: 0, n: 0 }, L: [] };   /* L: the contacts of this step: { a, b, o, x, z, px, py, pz } */
const WA = new Float32Array(24 * 4), WB = new Float32Array(24 * 4), POOL = []; const rec = () => { const i = CT.L.length; if (!POOL[i]) POOL[i] = { a: null, b: null, o: 0, x: 0, z: 0, px: 0, py: 0, pz: 0 }; CT.L.push(POOL[i]); return POOL[i]; };
/** 0..1: how much of b (hips, trunk, neck, head) is hidden behind a, seen from the point c. For the camera, twice a second; no allocation */
export function hides(a, b, c) {
  const ka = kzOf(a), kb = kzOf(b); if (!ka || !kb) return 0; const A = ballsAt(a, ka, WA), B = ballsAt(b, kb, WB); let all = 0, hid = 0;
  for (let j = 0; j < B.n; j++) { const l = B.lim[j]; if (l > 0 || !(WB[j * 4 + 3] > 0)) continue; all++; const dx = WB[j * 4] - c.x, dy = WB[j * 4 + 1] - c.y, dz = WB[j * 4 + 2] - c.z, L = Math.hypot(dx, dy, dz) || 1; for (let i = 0; i < A.n; i++) { const r = WA[i * 4 + 3], ex = WA[i * 4] - c.x, ey = WA[i * 4 + 1] - c.y, ez = WA[i * 4 + 2] - c.z, t = (ex * dx + ey * dy + ez * dz) / L; if (r > 0 && t > 0 && t < L && Math.hypot(ex - dx / L * t, ey - dy / L * t, ez - dz / L * t) < r) { hid++; break; } } }
  return all ? hid / all : 0;
}
const free = (m) => !m.alive || m.intro > 0 || m.swallowed || m.caught || m.clutch || m.human || (m.eatRec && !m.eatRec.done);
/** is this pair handled by the balls? */
export function solid(a, b) { return CT.on && !!kzOf(a) && !!kzOf(b) && a.R < 3 * b.R && b.R < 3 * a.R; }
export const ringK = (a, b) => (solid(a, b) ? 0.36 : 0.62);
/** overlap of two bodies now: fills and returns o (o.o <= 0: none) */
export function overlap(a, b, o) {
  const ca = kzOf(a), cb = kzOf(b), A = ballsAt(a, ca, WA), B = ballsAt(b, cb, WB); let mx = 0, sx = 0, sz = 0, w = 0, px = 0, py = 0, pz = 0;
  for (let i = 0; i < A.n; i++) { if (A.s[i] <= 0) continue; const i4 = i * 4, ra = WA[i4 + 3]; if (ra <= 0) continue; for (let j = 0; j < B.n; j++) { const sb = B.s[j]; if (sb <= 0) continue; const j4 = j * 4, rb = WB[j4 + 3]; if (rb <= 0) continue; const dx = WB[j4] - WA[i4], dy = WB[j4 + 1] - WA[i4 + 1], dz = WB[j4 + 2] - WA[i4 + 2], rr = ra + rb, d2 = dx * dx + dy * dy + dz * dz; if (d2 >= rr * rr) continue; const d = Math.sqrt(d2) + 1e-6, k = (rr - d) * Math.min(A.s[i], sb); const h = Math.hypot(dx, dz) + 1e-6; if (k > mx) mx = k; sx += dx / h * k; sz += dz / h * k; const t = ra / rr; px += (WA[i4] + dx * t) * k; py += (WA[i4 + 1] + dy * t) * k; pz += (WA[i4 + 2] + dz * t) * k; w += k; } }
  o.a = a; o.b = b; o.o = mx; if (mx <= 0) return o; /* the middle of the two trunks decides when they are deep in each other */ const cx = (WB[0] + WB[12]) / 2 - (WA[0] + WA[12]) / 2, cz = (WB[2] + WB[14]) / 2 - (WA[2] + WA[14]) / 2, cl = Math.hypot(cx, cz) + 1e-6, sl = Math.hypot(sx, sz) + 1e-6, mr = Math.min(a.R, b.R), q = clamp(mx / (0.5 * mr), 0, 1); let x = sx / sl * (1 - 0.5 * q) + cx / cl * (0.25 + 0.75 * q), z = sz / sl * (1 - 0.5 * q) + cz / cl * (0.25 + 0.75 * q); const l = Math.hypot(x, z) || 1; o.x = x / l; o.z = z / l; o.px = px / w; o.py = py / w; o.pz = pz / w; return o;
}
const _c = { x: 0, z: 0 };
function shove(G, m, dx, dz) { if (m.isRemote) return; _c.x = m.x + dx; _c.z = m.z + dz; if (m.R < 1.92 && G.city && G.city.collide) G.city.collide(_c, 0.5 * m.R, m.y + 0.35, m.y + Math.min(2.3 * m.R, FH * 0.92)); m.x = _c.x; m.z = _c.z; }
/** takes out of m's speed what runs into the other body: it stops there */
function halt(m, x, z, k) { let v = m.vx * x + m.vz * z; if (v > 0) { m.vx -= x * v * k; m.vz -= z * v * k; } v = m.kx * x + m.kz * z; if (v > 0) { m.kx -= x * v * k; m.kz -= z * v * k; } }
const want = (m, x, z) => m.in.x * x + m.in.z * z;
/** a moved a little: its matrices follow */
export function moved(m) { m.applyTransform(); m.model.group.updateMatrixWorld(true); }
export function contacts(G, dt) {
  const L = G.monsters; CT.L.length = 0; if (!CT.on || !(dt > 0) || G.ended && !(G.cine && G.cine.active) || (G.cine && G.cine.active) || (G.scale && G.scale.cin)) return;
  for (let i = 0; i < L.length; i++) { const a = L[i]; if (free(a)) continue; for (let j = i + 1; j < L.length; j++) {
    const b = L[j]; if (free(b) || !solid(a, b)) continue; const mx = Math.max(a.R, b.R), mn = Math.min(a.R, b.R); if (Math.hypot(a.x - b.x, a.z - b.z) > 3.4 * (a.R + b.R) || Math.abs(a.y - b.y) > 2.6 * mx) continue; if (a.air && b.y + 1.6 * b.R < a.y || b.air && a.y + 1.6 * a.R < b.y) continue;
    a.model.group.updateMatrixWorld(true); b.model.group.updateMatrixWorld(true); const o = rec(); overlap(a, b, o); if (o.o <= 0) { CT.L.length--; continue; }
    const ea = a.mel && a.mel.on && a.mel.v === b && !a.mel.miss && !a.mel.quick, eb = b.mel && b.mel.on && b.mel.v === a && !b.mel.miss && !b.mel.quick, bite = ea || eb; CT.stats.n++; if (!bite) CT.stats.max = Math.max(CT.stats.max, o.o / mn);
    const ov = o.o - (bite ? 0.16 : CT.slack) * mn; if (ov > 0) { const dn = a.downed > 0 || b.downed > 0 ? 0.12 : 1;   /* one lies there: the other may step in close, it is not pushed out of its reach */ const s = dn * Math.min(ov * (1 - Math.exp(-(bite ? 9 : 30) * dt)), 7 * mn * dt), wa = b.mass / (a.mass + b.mass); shove(G, a, -o.x * s * wa, -o.z * s * wa); shove(G, b, o.x * s * (1 - wa), o.z * s * (1 - wa)); moved(a); moved(b); }
    if (!bite) { const wa = b.mass / (a.mass + b.mass), k = (a.downed > 0 || b.downed > 0 ? 0.12 : 1) * (1 - Math.exp(-10 * dt)); halt(a, o.x, o.z, k * clamp(2 * wa, 0.1, 1)); halt(b, -o.x, -o.z, k * clamp(2 * (1 - wa), 0.1, 1)); }
  } }
}

const _d = new V3();
/** the big animals of the sea (js/leviathan.js) have a body too: one that swims past or rounds a monster is turned aside by it, not through it. Not while it bites, holds or is eaten */
export function seaContacts(G, dt) {
  const lev = G.sealife && G.sealife.lev, L = lev && lev.list; if (!CT.on || !L || !L.length || !(dt > 0)) return;
  for (const m of G.monsters) { if (!m.alive || !m.swim || !m.swim.on || m.human || m.swallowed) continue; const c = kzOf(m); if (!c) continue; let B = null;
    for (const b of L) { if (b.held || b.st === 'gulp' || b.st === 'dead' || b.st === 'rush' && b.tgt === m || b.st === 'pass' && b.t < 0.5 || b.L < 1.6 * m.R) continue; if (Math.hypot(b.x - m.x, b.y - m.y, b.z - m.z) > 0.55 * b.L + 3 * m.R) continue; if (!B) { m.model.group.updateMatrixWorld(true); B = ballsAt(m, c, WA); }
      const cp = Math.cos(b.pitch), ax = Math.sin(b.yaw) * cp, ay = Math.sin(b.pitch), az = Math.cos(b.yaw) * cp, H = b.sh && b.sh.half; let mx = 0; for (let i = 0; i < B.n; i++) { if (B.s[i] < 0.6 || WA[i * 4 + 3] <= 0) continue; const j = i * 4, x = WA[j] - b.x, y = WA[j + 1] - b.y, z = WA[j + 2] - b.z, t = clamp(x * ax + y * ay + z * az, -0.36 * b.L, 0.44 * b.L), k = clamp((0.5 - t / b.L) * 40, 0, 40) | 0, r = (H && H[k] ? H[k] : 0.08) * b.L * 0.9 + 0.8 * WA[j + 3]; const qx = x - ax * t, qy = y - ay * t, qz = z - az * t, d = Math.hypot(qx, qy, qz) + 1e-6; if (r - d > mx) { mx = r - d; _d.set(qx / d, qy / d, qz / d); } }
      if (mx > 0.03 * m.R) { const s = Math.min(mx * (1 - Math.exp(-7 * dt)), 3 * m.R * dt), w = clamp(m.R / (0.3 * b.L), 0.15, 0.8); b.x -= _d.x * s * w; b.y -= _d.y * s * w; b.z -= _d.z * s * w; if (!m.isRemote) { m.x += _d.x * s * (1 - w); m.z += _d.z * s * (1 - w); if (m.subm) m.y += _d.y * s * (1 - w) * 0.6; moved(m); } } } }
}
