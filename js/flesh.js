/* THE MONSTERS' SHAPE (round 33, ultra lane): real geometry on the rigged bodies, made in code once per form, straight after its file is parsed (js/kaijuModel.js loadGltf) and before anything reads its vertices.
   Skeleton, bone names, binds, materials and mesh names stay as they are: js/body*.js, js/melee_rig.js and js/bitemarks.js work on the finer surface as on the old one.
     refine     large triangles are split by the length of their edges (both sides of an edge decide alike: no cracks) and bent towards their normals: round outlines instead of flat facets
     displace   muscles, folds, belly plates, scales with an edge, lips, lids: moved along the normal in the bind pose; where a sheet ends it stays put, so neighbouring sheets still meet
     grow       scutes, spikes, horns and claws standing on the skin: found with a ray, skinned like the skin below them
     flK        per vertex: x how deep in a crease, y tone of its plate, z horn 0 .. 1 (root to tip); the colour side is in js/skinlight.js
   Desktop only (the phone set has no LOD0). Work is cut into slices of a few ms, so that a form fetched in play does not stop the game. */
import * as THREE from 'three';
import { LO } from './model_fx.js';

export const FLESH = { on: typeof location === 'undefined' || new URLSearchParams(location.search).get('flesh') !== '0', ms: 0, slice: 0, tris: {}, log: [] };
/* longest edge left in the skin, in radii, by quality */
const EDGE = { ultra: 0.038, high: 0.07, medium: 0.16 }, FINE = { ultra: [6, 6, 9, 7], high: [5, 4, 7, 5], medium: [4, 2, 6, 3] }   /* cells of a scute (along, across) and of a spike (round, up) */;
export const fleshLevel = (g) => (!FLESH.on || LO || !g || !g.Q || g.Q.fpsCap || g.Q.mobile || g.quality === 'low' ? '' : g.quality === 'ultra' ? 'ultra' : g.quality === 'high' ? 'high' : 'medium');

const clamp = (v, a, b) => (v < a ? a : v > b ? b : v), sm = (a, b, x) => { const u = clamp((x - a) / (b - a), 0, 1); return u * u * (3 - 2 * u); }, lerp = (a, b, t) => a + (b - a) * t, bell = (x, w) => Math.exp(-(x * x) / (w * w));
const hs = (a, b = 0, c = 0) => { const x = Math.sin(a * 127.1 + b * 311.7 + c * 74.7) * 43758.5453; return x - Math.floor(x); };
function noise3(x, y, z) { const i = Math.floor(x), j = Math.floor(y), k = Math.floor(z); let u = x - i, v = y - j, w = z - k; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); w = w * w * (3 - 2 * w); const h = (a, b, c) => hs(i + a, j + b, k + c); return lerp(lerp(lerp(h(0, 0, 0), h(1, 0, 0), u), lerp(h(0, 1, 0), h(1, 1, 0), u), v), lerp(lerp(h(0, 0, 1), h(1, 0, 1), u), lerp(h(0, 1, 1), h(1, 1, 1), u), v), w); }
/* nearest two scattered points: C[0], C[1] distances, C[2] a number of the cell */
const C = [0, 0, 0];
function cell(x, y, z) { const i = Math.floor(x), j = Math.floor(y), k = Math.floor(z); let a = 9, b = 9, id = 0; for (let p = -1; p < 2; p++) for (let q = -1; q < 2; q++) for (let r = -1; r < 2; r++) { const X = i + p, Y = j + q, Z = k + r, dx = X + 0.15 + 0.7 * hs(X, Y, Z) - x, dy = Y + 0.15 + 0.7 * hs(Y, Z, X + 9) - y, dz = Z + 0.15 + 0.7 * hs(Z, X, Y + 17) - z, d = dx * dx + dy * dy + dz * dz; if (d < a) { b = a; a = d; id = hs(X + 3, Y, Z); } else if (d < b) b = d; } C[0] = Math.sqrt(a); C[1] = Math.sqrt(b); C[2] = id; }

// ------------------------------------------------------------------------------------------------ a sheet of skin that can be refined
class Sheet {
  /** a generator, like all that takes longer than a few ms: const s = yield* Sheet.of(geometry) */
  static *of(geo) { const s = new Sheet(); yield* s.read(geo); return s; }
  *read(geo) {
    const at = geo.attributes, n = at.position.count; this.n = n; this.A = [];   /* arrays that are simply averaged on an edge */
    const add = (a, k, name, m) => { const F = new Float32Array(n * k); for (let i = 0; i < n; i++) for (let q = 0; q < k; q++) F[i * k + q] = a.getComponent(i, q); this.A.push({ F, k, name, m }); return this.A.length - 1; };
    add(at.position, 3, 'position'); add(at.normal, 3, 'normal'); if (at.uv) add(at.uv, 2, 'uv'); if (at.tangent) add(at.tangent, 4, 'tangent'); yield;
    this.S = new Uint16Array(n * 4); this.W = new Float32Array(n * 4); for (let i = 0; i < n * 4; i++) { this.S[i] = at.skinIndex.getComponent(i >> 2, i & 3); this.W[i] = at.skinWeight.getComponent(i >> 2, i & 3); }
    const mo = geo.morphAttributes; for (const k of ['position', 'normal']) if (mo[k]) for (let i = 0; i < mo[k].length; i++) { add(mo[k][i], 3, k, i); yield; } this.rel = geo.morphTargetsRelative;
    const ix = geo.index; this.I = new Uint32Array(ix ? ix.count : n); for (let i = 0; i < this.I.length; i++) this.I[i] = ix ? ix.getX(i) : i;
    /* one id per place in space */
    const map = new Map(), P = this.P, id = (this.id = new Uint32Array(n)); let w = 0; for (let i = 0; i < n; i++) { const k = ((Math.round(P[i * 3] * 2e4) + 65536) * 131072 + Math.round(P[i * 3 + 1] * 2e4) + 65536) * 131072 + Math.round(P[i * 3 + 2] * 2e4) + 65536; let v = map.get(k); if (v === undefined) map.set(k, (v = w++)); id[i] = v; } this.w = w; this.weldN();
  }
  get P() { return this.A[0].F; }
  get N() { return this.A[1].F; }
  /** mean normal of every place, and whether it is a crease (its normals disagree) */
  weldN() { const { N, id } = this, G = (this.G = new Float32Array(this.w * 3)), H = (this.hard = new Uint8Array(this.w)); for (let i = 0; i < this.n; i++) for (let q = 0; q < 3; q++) G[id[i] * 3 + q] += N[i * 3 + q]; for (let v = 0; v < this.w; v++) { const l = Math.hypot(G[v * 3], G[v * 3 + 1], G[v * 3 + 2]) || 1; for (let q = 0; q < 3; q++) G[v * 3 + q] /= l; } for (let i = 0; i < this.n; i++) { const v = id[i]; if (N[i * 3] * G[v * 3] + N[i * 3 + 1] * G[v * 3 + 1] + N[i * 3 + 2] * G[v * 3 + 2] < 0.72) H[v] = 1; } }
  key(a, b) { return a < b ? a * 1048576 + b : b * 1048576 + a; }
  /** places on an open edge of the sheet */
  *rim() { const E = new Map(), { I, id } = this; for (let t = 0; t < I.length; t += 3) { for (let e = 0; e < 3; e++) { const k = this.key(id[I[t + e]], id[I[t + (e + 1) % 3]]); E.set(k, (E.get(k) || 0) + 1); } if (t % 12000 === 0) yield; } yield; const R = (this.R = new Uint8Array(this.w)); this.open = new Set(); for (const [k, c] of E) if (c === 1) { this.open.add(k); R[Math.floor(k / 1048576)] = 1; R[k % 1048576] = 1; } return R; }
  /** split every edge longer than max(x, y, z); round: how far the new points bend towards the normals */
  *refine(max, passes, round) {
    for (let pass = 0; pass < passes; pass++) {
      yield* this.rim(); const { I, id, n } = this, P = this.P, cut = new Map(), pick = [], L2 = (a, b) => (P[a * 3] - P[b * 3]) ** 2 + (P[a * 3 + 1] - P[b * 3 + 1]) ** 2 + (P[a * 3 + 2] - P[b * 3 + 2]) ** 2, pair = new Map();
      const want = (a, b) => { const k = this.key(id[a], id[b]); let v = cut.get(k); if (v === undefined) { const m = max((P[a * 3] + P[b * 3]) / 2, (P[a * 3 + 1] + P[b * 3 + 1]) / 2, (P[a * 3 + 2] + P[b * 3 + 2]) / 2); v = L2(a, b) > m * m ? this.w++ : -1; cut.set(k, v); if (v >= 0) pick.push(a, b, v); } return v; };
      const out = [], nw = [], mid = (a, b, v) => { const k = this.key(a, b); let m = pair.get(k); if (m === undefined) { m = n + nw.length / 3; pair.set(k, m); nw.push(a, b, v); } return m; };
      for (let t = 0; t < I.length; t += 3) {
        const a = I[t], b = I[t + 1], c = I[t + 2], x = want(a, b), y = want(b, c), z = want(c, a), k = (x >= 0) + (y >= 0) + (z >= 0); if (!k) { out.push(a, b, c); continue; } const X = x >= 0 ? mid(a, b, x) : -1, Y = y >= 0 ? mid(b, c, y) : -1, Z = z >= 0 ? mid(c, a, z) : -1;
        if (k === 3) out.push(a, X, Z, X, b, Y, Z, Y, c, X, Y, Z); else if (k === 1) { if (X >= 0) out.push(a, X, c, X, b, c); else if (Y >= 0) out.push(b, Y, a, Y, c, a); else out.push(c, Z, b, Z, a, b); } else if (X < 0) out.push(c, Z, Y, Z, a, Y, a, b, Y); else if (Y < 0) out.push(a, X, Z, X, b, Z, b, c, Z); else out.push(b, Y, X, Y, c, X, c, a, X);
        if (t % 6000 === 0) yield;
      }
      const m = nw.length / 3; if (!m) return; const N1 = n + m, grow = (F, k, T) => { const G = new T(N1 * k); G.set(F); return G; };
      /* where the new places go: worked out once per place, from the mean normals */
      const G = this.G, G2 = new Float32Array(this.w * 3), H2 = new Uint8Array(this.w), Q = new Float32Array(this.w * 3); G2.set(G); H2.set(this.hard); for (let i = 0; i < pick.length; i += 3) { const a = pick[i], b = pick[i + 1], v = pick[i + 2], A = id[a], B = id[b], op = this.open.has(this.key(A, B)); let l = 0; for (let q = 0; q < 3; q++) l += (G2[v * 3 + q] = G[A * 3 + q] + G[B * 3 + q]) ** 2; l = Math.sqrt(l) || 1; for (let q = 0; q < 3; q++) G2[v * 3 + q] /= l; H2[v] = this.hard[A] & this.hard[B];
        const dn = G[A * 3] * G[B * 3] + G[A * 3 + 1] * G[B * 3 + 1] + G[A * 3 + 2] * G[B * 3 + 2]; if (op || this.hard[A] || this.hard[B] || dn < 0.2 || !round) continue; let da = 0, db = 0; for (let q = 0; q < 3; q++) { const h = 0.5 * (P[b * 3 + q] - P[a * 3 + q]); da += h * G[A * 3 + q]; db -= h * G[B * 3 + q]; } for (let q = 0; q < 3; q++) Q[v * 3 + q] = -0.5 * round * (da * G[A * 3 + q] + db * G[B * 3 + q]); }
      yield; for (const x of this.A) { const k = x.k, F = grow(x.F, k, Float32Array); for (let i = 0; i < m; i++) { const a = nw[i * 3] * k, b = nw[i * 3 + 1] * k, o = (n + i) * k; for (let q = 0; q < k; q++) F[o + q] = 0.5 * (F[a + q] + F[b + q]); if (x.name === 'position' && x.m === undefined) { const v = nw[i * 3 + 2] * 3; F[o] += Q[v]; F[o + 1] += Q[v + 1]; F[o + 2] += Q[v + 2]; } else if ((x.name === 'normal' && x.m === undefined) || x.name === 'tangent') { const l = Math.hypot(F[o], F[o + 1], F[o + 2]) || 1; F[o] /= l; F[o + 1] /= l; F[o + 2] /= l; if (k === 4) F[o + 3] = F[a + 3]; } } x.F = F; yield; }
      const S = grow(this.S, 4, Uint16Array), W = grow(this.W, 4, Float32Array), idn = grow(id, 1, Uint32Array), bj = [], bw = []; for (let i = 0; i < m; i++) { const o = (n + i) * 4; idn[n + i] = nw[i * 3 + 2]; bj.length = bw.length = 0; for (let e = 0; e < 2; e++) { const a = nw[i * 3 + e] * 4; for (let q = 0; q < 4; q++) { const w = W[a + q] * 0.5; if (w <= 0) continue; const j = bj.indexOf(S[a + q]); if (j < 0) { bj.push(S[a + q]); bw.push(w); } else bw[j] += w; } } let tot = 0; for (let q = 0; q < 4 && bj.length; q++) { let u = 0; for (let j = 1; j < bw.length; j++) if (bw[j] > bw[u]) u = j; S[o + q] = bj[u]; W[o + q] = bw[u]; tot += bw[u]; bj.splice(u, 1); bw.splice(u, 1); } for (let q = 0; q < 4; q++) W[o + q] /= tot || 1; }
      this.S = S; this.W = W; this.id = idn; this.G = G2; this.hard = H2; this.n = N1; this.I = Uint32Array.from(out); yield;
    }
  }
  /** normals of the faces round every place */
  faceN() { const { I, id } = this, P = this.P, G = new Float32Array(this.w * 3); for (let t = 0; t < I.length; t += 3) { const a = I[t] * 3, b = I[t + 1] * 3, c = I[t + 2] * 3, ux = P[b] - P[a], uy = P[b + 1] - P[a + 1], uz = P[b + 2] - P[a + 2], vx = P[c] - P[a], vy = P[c + 1] - P[a + 1], vz = P[c + 2] - P[a + 2], x = uy * vz - uz * vy, y = uz * vx - ux * vz, z = ux * vy - uy * vx; for (let e = 0; e < 3; e++) { const v = id[I[t + e]] * 3; G[v] += x; G[v + 1] += y; G[v + 2] += z; } } for (let v = 0; v < G.length; v += 3) { const l = Math.hypot(G[v], G[v + 1], G[v + 2]) || 1; G[v] /= l; G[v + 1] /= l; G[v + 2] /= l; } return G; }
  /** distance from the open edge of the sheet along the skin, up to `far` */
  *edgeDist(far) { const R = yield* this.rim(), D = (this.D = new Float32Array(this.w).fill(far)), { I, id } = this, P = this.P; for (let v = 0; v < this.w; v++) if (R[v]) D[v] = 0; for (let k = 0, ch = true; k < 24 && ch; k++) { ch = false; yield; for (let t = 0; t < I.length; t += 3) for (let e = 0; e < 3; e++) { const a = I[t + e], b = I[t + (e + 1) % 3], A = id[a], B = id[b]; if (D[A] >= far && D[B] >= far) continue; const l = Math.hypot(P[a * 3] - P[b * 3], P[a * 3 + 1] - P[b * 3 + 1], P[a * 3 + 2] - P[b * 3 + 2]); if (D[A] + l < D[B] - 1e-6) { D[B] = D[A] + l; ch = true; } else if (D[B] + l < D[A] - 1e-6) { D[A] = D[B] + l; ch = true; } } } return D; }
  /** fn(o): o.x y z, nx ny nz, e (distance from the open edge) in; o.h height, o.dx dy dz free shift, o.c crease, o.t tone, o.k horn out */
  *displace(fn, soft = 0.05, sink = 0) {   /* sink: a sheet that ends inside another one draws its edge in, so that no end of a tube shows */
    const { id, n } = this, P = this.P, N = this.N, D = yield* this.edgeDist(0.2), B0 = this.faceN(), seen = new Int32Array(this.w).fill(-1), K = (this.K = new Uint8Array(n * 4)), T = new Float32Array(this.w * 3), o = { x: 0, y: 0, z: 0, nx: 0, ny: 0, nz: 0, e: 0, h: 0, dx: 0, dy: 0, dz: 0, c: 0, t: 0.5, k: 0 }; yield;
    for (let i = 0; i < n; i++) { const v = id[i], r = seen[v]; if (r >= 0) { K.copyWithin(i * 4, r * 4, r * 4 + 4); continue; } seen[v] = i; o.x = P[i * 3]; o.y = P[i * 3 + 1]; o.z = P[i * 3 + 2]; o.nx = this.G[v * 3]; o.ny = this.G[v * 3 + 1]; o.nz = this.G[v * 3 + 2]; o.e = D[v]; o.h = o.dx = o.dy = o.dz = o.c = o.k = o.qx = o.qy = 0; o.t = 0.5; o.v = i; fn(o, this); const f = sm(0, soft, D[v]), si = sink * (1 - sm(0, 0.14, D[v])); T[v * 3] = (o.nx * o.h + o.dx) * f - o.nx * si + o.qx; T[v * 3 + 1] = (o.ny * o.h + o.dy) * f - o.ny * si + o.qy; T[v * 3 + 2] = (o.nz * o.h + o.dz) * f - o.nz * si; K[i * 4] = 255 * clamp(o.c, 0, 1); K[i * 4 + 1] = 255 * clamp(o.t, 0, 1); K[i * 4 + 2] = 255 * clamp(o.k, 0, 1); if ((i & 255) === 0) yield; }
    for (let i = 0; i < n; i++) { const v = id[i] * 3; P[i * 3] += T[v]; P[i * 3 + 1] += T[v + 1]; P[i * 3 + 2] += T[v + 2]; } yield; const B1 = this.faceN(); yield; for (let i = 0; i < n; i++) { const v = id[i] * 3, a = i * 3, x = N[a] + 1.0 * (B1[v] - B0[v]), y = N[a + 1] + (B1[v + 1] - B0[v + 1]), z = N[a + 2] + (B1[v + 2] - B0[v + 2]), l = Math.hypot(x, y, z) || 1; N[a] = x / l; N[a + 1] = y / l; N[a + 2] = z / l; } this.weldN();
  }
  /** back into the geometry of the mesh */
  into(geo) {
    const M = { position: [], normal: [] }, bytes = (F) => { const o = new Uint8Array(F.length); for (let i = 0; i < F.length; i++) o[i] = Math.round(F[i] * 255); return o; };
    for (const x of this.A) { const a = new THREE.BufferAttribute(x.F, x.k); if (x.m === undefined) geo.setAttribute(x.name, a); else M[x.name][x.m] = a; } for (const k in M) if (M[k].length) geo.morphAttributes[k] = M[k]; geo.setAttribute('skinIndex', new THREE.BufferAttribute(this.S, 4)); geo.setAttribute('skinWeight', new THREE.BufferAttribute(this.W, 4)); void bytes;
    geo.setAttribute('flK', new THREE.BufferAttribute(this.K || new Uint8Array(this.n * 4), 4, true)); geo.setIndex(new THREE.BufferAttribute(this.n > 65535 ? this.I : Uint16Array.from(this.I), 1)); geo.boundingSphere = geo.boundingBox = null;
  }
}

// ------------------------------------------------------------------------------------------------ things that grow out of the skin
/** the triangles rays are shot at */
class Ground {
  constructor(list) { this.L = list.map((s) => { const P = s.P, I = s.I, n = I.length / 3, B = new Float32Array(n * 4); for (let t = 0; t < n; t++) { const a = I[t * 3] * 3, b = I[t * 3 + 1] * 3, c = I[t * 3 + 2] * 3, x = (P[a] + P[b] + P[c]) / 3, y = (P[a + 1] + P[b + 1] + P[c + 1]) / 3, z = (P[a + 2] + P[b + 2] + P[c + 2]) / 3; B[t * 4] = x; B[t * 4 + 1] = y; B[t * 4 + 2] = z; B[t * 4 + 3] = Math.max(Math.hypot(P[a] - x, P[a + 1] - y, P[a + 2] - z), Math.hypot(P[b] - x, P[b + 1] - y, P[b + 2] - z), Math.hypot(P[c] - x, P[c + 1] - y, P[c + 2] - z)) ** 2; } return { s, B }; }); }
  /** first hit from o along d (unit): { s, i: [3], u: [3], x y z, nx ny nz, t } */
  ray(ox, oy, oz, dx, dy, dz, far = 9) {
    let best = far, h = null; for (const { s, B } of this.L) { const P = s.P, I = s.I; for (let t = 0; t * 3 < I.length; t++) { const cx = B[t * 4] - ox, cy = B[t * 4 + 1] - oy, cz = B[t * 4 + 2] - oz, q = cx * dx + cy * dy + cz * dz; if (cx * cx + cy * cy + cz * cz - q * q > B[t * 4 + 3]) continue; const a = I[t * 3], b = I[t * 3 + 1], c = I[t * 3 + 2], ax = P[a * 3], ay = P[a * 3 + 1], az = P[a * 3 + 2], ux = P[b * 3] - ax, uy = P[b * 3 + 1] - ay, uz = P[b * 3 + 2] - az, vx = P[c * 3] - ax, vy = P[c * 3 + 1] - ay, vz = P[c * 3 + 2] - az, px = dy * vz - dz * vy, py = dz * vx - dx * vz, pz = dx * vy - dy * vx, det = ux * px + uy * py + uz * pz; if (det < 1e-10) continue; const wx = ox - ax, wy = oy - ay, wz = oz - az, u = (wx * px + wy * py + wz * pz) / det; if (u < 0 || u > 1) continue; const rx = wy * uz - wz * uy, ry = wz * ux - wx * uz, rz = wx * uy - wy * ux, v = (dx * rx + dy * ry + dz * rz) / det; if (v < 0 || u + v > 1) continue; const T = (vx * rx + vy * ry + vz * rz) / det; if (T > 0 && T < best) { best = T; h = h || { i: [0, 0, 0], u: [0, 0, 0] }; h.s = s; h.i[0] = a; h.i[1] = b; h.i[2] = c; h.u[0] = 1 - u - v; h.u[1] = u; h.u[2] = v; } } }
    if (!h) return null; const G = h.s.G, id = h.s.id; h.t = best; h.x = ox + dx * best; h.y = oy + dy * best; h.z = oz + dz * best; const n = [0, 0, 0]; for (let e = 0; e < 3; e++) for (let q = 0; q < 3; q++) n[q] += G[id[h.i[e]] * 3 + q] * h.u[e]; const l = Math.hypot(...n) || 1; h.nx = n[0] / l; h.ny = n[1] / l; h.nz = n[2] / l; return h;
  }
}
/** one mesh full of grown things: scutes and spikes with the attributes of a skin sheet */
class Grown {
  constructor() { this.p = []; this.n = []; this.uv = []; this.k = []; this.si = []; this.sw = []; this.i = []; this.c = 0; }
  skin(h) { const { S, W } = h.s, j = [], w = []; for (let e = 0; e < 3; e++) for (let q = 0; q < 4; q++) { const x = W[h.i[e] * 4 + q] * h.u[e]; if (x <= 0.001) continue; const b = S[h.i[e] * 4 + q], f = j.indexOf(b); if (f < 0) { j.push(b); w.push(x); } else w[f] += x; } const o = w.map((x, a) => a).sort((a, b) => w[b] - w[a]).slice(0, 4); let t = 0; for (const a of o) t += w[a]; h.J = [0, 1, 2, 3].map((q) => (o[q] === undefined ? 0 : j[o[q]])); h.V = [0, 1, 2, 3].map((q) => (o[q] === undefined ? 0 : w[o[q]] / t)); const U = h.s.A.find((x) => x.name === 'uv').F; h.uv = [0, 1].map((q) => h.i.reduce((a, v, e) => a + U[v * 2 + q] * h.u[e], 0)); }
  /** a grid of points f(a, b) -> [x, y, z, crease, horn] in the frame along l, across w, up n at the hit h; na x nb cells; the normals come from the grid */
  grid(h, lx, ly, lz, na, nb, f, tone = 0.5, uvk = 0.1) {
    if (!h.J) this.skin(h); let wx = h.ny * lz - h.nz * ly, wy = h.nz * lx - h.nx * lz, wz = h.nx * ly - h.ny * lx, l = Math.hypot(wx, wy, wz) || 1; wx /= l; wy /= l; wz /= l; lx = wy * h.nz - wz * h.ny; ly = wz * h.nx - wx * h.nz; lz = wx * h.ny - wy * h.nx; const v0 = this.c, Q = [], F = [];
    for (let b = 0; b <= nb; b++) for (let a = 0; a <= na; a++) { const q = f(a / na, b / nb); Q.push(q); F.push(h.x + lx * q[0] + wx * q[1] + h.nx * q[2], h.y + ly * q[0] + wy * q[1] + h.ny * q[2], h.z + lz * q[0] + wz * q[1] + h.nz * q[2]); }
    const N = new Float32Array(F.length), tri = (a, b, c) => { const x = [0, 1, 2].map((q) => F[b * 3 + q] - F[a * 3 + q]), y = [0, 1, 2].map((q) => F[c * 3 + q] - F[a * 3 + q]), z = [x[1] * y[2] - x[2] * y[1], x[2] * y[0] - x[0] * y[2], x[0] * y[1] - x[1] * y[0]]; for (const v of [a, b, c]) for (let q = 0; q < 3; q++) N[v * 3 + q] += z[q]; this.i.push(v0 + a, v0 + b, v0 + c); };
    for (let b = 0; b < nb; b++) for (let a = 0; a < na; a++) { const p = b * (na + 1) + a, q = p + na + 1; tri(p, p + 1, q); tri(p + 1, q + 1, q); }
    /* places that coincide (the seam and the tip of a spike) share their normal */
    const same = new Map(); for (let v = 0; v < Q.length; v++) { const k = F.slice(v * 3, v * 3 + 3).map((x) => Math.round(x * 1e4)).join(), e = same.get(k); if (e) e.push(v); else same.set(k, [v]); } for (const e of same.values()) if (e.length > 1) { const s = [0, 0, 0]; for (const v of e) for (let q = 0; q < 3; q++) s[q] += N[v * 3 + q]; for (const v of e) for (let q = 0; q < 3; q++) N[v * 3 + q] = s[q]; }
    for (let v = 0; v < Q.length; v++) { const q = Q[v], m = Math.hypot(N[v * 3], N[v * 3 + 1], N[v * 3 + 2]) || 1; this.p.push(F[v * 3], F[v * 3 + 1], F[v * 3 + 2]); this.n.push(N[v * 3] / m, N[v * 3 + 1] / m, N[v * 3 + 2] / m); this.uv.push(h.uv[0] + clamp(q[0] * uvk, -0.012, 0.012), h.uv[1] + clamp(q[1] * uvk, -0.012, 0.012)); this.k.push(255 * clamp(q[3], 0, 1), 255 * tone, 255 * clamp(q[4], 0, 1), 0); this.si.push(...h.J); this.sw.push(...h.V); this.c++; }
  }
  /** a keeled scute: length L along the body (l points to the tail), width W, height H, the keel leaning back */
  scute(h, l, L, W, H, seed, near) {
    const na = near ? this.fine[0] : 3, nb = near ? this.fine[1] : 2, back = 0.55 + 0.25 * hs(seed, 2); this.grid(h, l[0], l[1], l[2], na, nb, (a, b) => { const u = a * 2 - 1, v = b * 2 - 1, rim = Math.max(Math.abs(u), Math.abs(v)), round = Math.sqrt(Math.max(0, 1 - 0.42 * v * v)), ru = Math.sqrt(Math.max(0, 1 - 0.3 * u * u)), j = near ? 1 + 0.1 * (hs(seed, Math.round(u * 9), Math.round(v * 9)) - 0.5) : 1; const x = 0.5 * L * u * round * j, y = 0.5 * W * v * ru * j, along = Math.pow(clamp((u + 1) / (1 + 2 * back - 1 + 0.35), 0, 1), 1.3) * (1 - sm(back, 1, u) * 0.75), keel = Math.pow(1 - Math.abs(v), 1.35); let z = H * (0.24 + 0.76 * along * keel); if (rim > 0.99) z = -0.28 * H - 0.006; return [x + 0.5 * z * along * keel, y, z, rim > 0.99 ? 1 : 0.12 * (1 - keel), rim > 0.99 ? 0 : 0.35 + 0.65 * along * keel]; }, 0.25 + 0.6 * hs(seed, 5));
  }
  /** a horn or claw: radius r, height H, bent towards l by `bend` */
  spike(h, l, r, H, bend, seed, near, flat = 1) {
    const na = near ? this.fine[2] : 5, nb = near ? this.fine[3] : 3; this.grid(h, l[0], l[1], l[2], na, nb, (a, b) => { const t = -a * 6.283185, k = Math.pow(1 - b, 0.8) * (1 + 0.18 * Math.max(0, 1 - 5 * b)) * (near ? 1 + 0.05 * Math.sin(b * 34) * (1 - b) : 1), q = b * b; return [Math.cos(t) * r * k + bend * H * q, Math.sin(t) * r * k * flat, H * b * (1 - 0.3 * Math.abs(bend) * b) - 0.25 * r, near ? 0.55 * Math.max(0, 1 - 4 * b) + 0.18 * (0.5 - 0.5 * Math.sin(b * 34)) * (1 - b) : 0.3 * (1 - b), 0.35 + 0.65 * b]; }, 0.35 + 0.4 * hs(seed, 1));
  }
  mesh(like, name, lod, tan) {
    if (!this.c) return null; const g = new THREE.BufferGeometry(), F = (a, k) => new THREE.BufferAttribute(new Float32Array(a), k); g.setAttribute('position', F(this.p, 3)); g.setAttribute('normal', F(this.n, 3)); g.setAttribute('uv', F(this.uv, 2)); if (tan) { const T = new Float32Array(this.c * 4); for (let i = 0; i < this.c; i++) { const x = this.n[i * 3], y = this.n[i * 3 + 1], z = this.n[i * 3 + 2], a = Math.abs(y) < 0.9 ? [z, 0, -x] : [0, -z, y], l = Math.hypot(...a) || 1; T[i * 4] = a[0] / l; T[i * 4 + 1] = a[1] / l; T[i * 4 + 2] = a[2] / l; T[i * 4 + 3] = 1; } g.setAttribute('tangent', new THREE.BufferAttribute(T, 4)); }
    g.setAttribute('skinIndex', new THREE.BufferAttribute(new Uint16Array(this.si), 4)); g.setAttribute('skinWeight', F(this.sw, 4)); g.setAttribute('flK', new THREE.BufferAttribute(new Uint8Array(this.k), 4, true)); g.setIndex(this.i); const m = new THREE.SkinnedMesh(g, like.material); m.name = name + '_LOD' + lod; m.userData.lod = lod; m.frustumCulled = false; m.bind(like.skeleton, like.bindMatrix); m.position.copy(like.position); m.quaternion.copy(like.quaternion); m.scale.copy(like.scale); like.parent.add(m); return m;
  }
}
/** a line through bones of the bind pose, continued a little: at(t) the point, near(p) the length along it */
function line(pts) { const len = [0]; for (let i = 1; i < pts.length; i++) len.push(len[i - 1] + Math.hypot(pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1], pts[i][2] - pts[i - 1][2])); const tot = len[len.length - 1]; return { pts, len, tot, d2: 0, at(t) { let i = 0; while (i + 2 < pts.length && len[i + 1] < t) i++; const u = (t - len[i]) / (len[i + 1] - len[i]), a = pts[i], b = pts[i + 1]; return { p: [0, 1, 2].map((q) => lerp(a[q], b[q], u)), d: [0, 1, 2].map((q) => (b[q] - a[q]) / (len[i + 1] - len[i])) }; },
  near(x, y, z) { let bd = 1e9, s = 0; for (let i = 0; i + 1 < pts.length; i++) { const a = pts[i], b = pts[i + 1], L = len[i + 1] - len[i], ux = (b[0] - a[0]) / L, uy = (b[1] - a[1]) / L, uz = (b[2] - a[2]) / L, t = clamp((x - a[0]) * ux + (y - a[1]) * uy + (z - a[2]) * uz, i ? 0 : -9, i + 2 < pts.length ? L : 9), d = (x - a[0] - ux * t) ** 2 + (y - a[1] - uy * t) ** 2 + (z - a[2] - uz * t) ** 2; if (d < bd) { bd = d; s = len[i] + t; } } this.d2 = bd; return s; } }; }

// ------------------------------------------------------------------------------------------------ the four bodies
const bone = (form, n) => form.bones[n].position;
/** separate pieces of a mesh (claws, teeth): lists of places */
function pieces(s) { const p = new Int32Array(s.w).map((_, i) => i), f = (a) => { while (p[a] !== a) a = p[a] = p[p[a]]; return a; }; for (let t = 0; t < s.I.length; t += 3) { const a = f(s.id[s.I[t]]); p[f(s.id[s.I[t + 1]])] = a; p[f(s.id[s.I[t + 2]])] = a; } const M = new Map(); for (let i = 0; i < s.n; i++) { const r = f(s.id[i]); let e = M.get(r); if (!e) M.set(r, (e = [])); e.push(i); } return [...M.values()]; }
/** longer and thicker claws or teeth: every piece grows away from its root (the end nearest to `from`) */
function longer(s, from, kL, kW) { const P = s.P; for (const L of pieces(s)) { let r = L[0], t = L[0], dr = 1e9, c = [0, 0, 0]; for (const i of L) { const d = from(P[i * 3], P[i * 3 + 1], P[i * 3 + 2]); if (d < dr) { dr = d; r = i; } for (let q = 0; q < 3; q++) c[q] += P[i * 3 + q] / L.length; } let far = -1; for (const i of L) { const d = Math.hypot(P[i * 3] - P[r * 3], P[i * 3 + 1] - P[r * 3 + 1], P[i * 3 + 2] - P[r * 3 + 2]); if (d > far) { far = d; t = i; } } const T = [0, 1, 2].map((q) => P[t * 3 + q]), a = [0, 1, 2].map((q) => c[q] - (T[q] - c[q])), ax = [0, 1, 2].map((q) => T[q] - a[q]), l = Math.hypot(...ax) || 1, k = kL * (0.9 + 0.25 * hs(L.length, Math.round(c[0] * 50), Math.round(c[2] * 50))); for (let q = 0; q < 3; q++) ax[q] /= l; for (const i of L) { let d = 0; for (let q = 0; q < 3; q++) d += (P[i * 3 + q] - a[q]) * ax[q]; for (let q = 0; q < 3; q++) { const on = a[q] + ax[q] * d; P[i * 3 + q] = a[q] + ax[q] * d * (d > 0 ? k : 1) + (P[i * 3 + q] - on) * kW; } } } }

/** DEEPMAW: a hunter of the deep sea bed: keeled scutes from the neck to the tip of the tail, plates across the belly, heavy lids and lips, long needle teeth */
const deepmaw = {
  setup(form) { const b = (n) => bone(form, n), tail = []; for (let i = 1; i < 11; i++) tail.push(b('tail_' + i)); this.sp = line([b('neck_2'), b('neck_1'), b('chest'), b('spine_2'), b('spine_1'), b('hips'), ...tail, [0, b('tail_10')[1], b('tail_10')[2] - 0.25]]); this.eye = b('eye_L'); this.arm = line([b('upperarm_L'), b('forearm_L'), b('hand_L')]); this.leg = line([b('thigh_L'), b('shin_L'), b('foot_L')]); this.legK = this.leg.len[1]; this.armK = this.arm.len[1]; },
  sink: { limbs: 0.03 },
  /* which sheets, how fine (factor on the edge length), how round */
  parts: { mantle: [1, 0.75], limbs: [0.95, 0.8], rudder: [1, 0.75], digits: [0.75, 0.8], pads: [1.1, 0.6], head_skin: [0.8, 0.7], throat_folds: [1, 0.7], scapula: [0.9, 0.8], temple: [0.9, 0.6], ridges: [1.2, 0.5], gill_collar: [1.1, 0.5] },
  scales(o, s, h) { cell(o.x * s, o.y * s, o.z * s); const g = sm(0.0, 0.2, C[1] - C[0]); o.h += h * (0.75 * g - 0.4); o.c = Math.max(o.c, 0.7 * (1 - g)); o.t = C[2]; },
  /** towards the spine, not along the normal: the ends of these tubes are closed, their normals look out of the end */
  taper(o, k) { if (k > 0) { const p = this.sp.at(this.sp.near(o.x, o.y, o.z)).p; o.qx = (p[0] - o.x) * k; o.qy = (p[1] - o.y) * k; } },
  mantle(o) {
    this.taper(o, 0.3 * sm(this.end + 0.09, this.end, o.z));   /* hips and tail: each tube ends inside the other */
    const t = this.sp.near(o.x, o.y, o.z), under = sm(0.05, 0.62, -o.ny + 0.35 * Math.max(0, o.nz) * sm(0.9, 0.2, t)), mid = 1 - sm(0.2, 0.36, Math.abs(o.x) + 0.05 * noise3(o.z * 9, o.y * 9, 3)); const belly = under * mid;
    /* folds where the limbs and the neck bend the skin */
    const fold = bell(t - 0.12, 0.16) + 0.8 * bell(t - 0.95, 0.12) * (1 - belly), fw = Math.sin(t * 78 + 5 * noise3(o.x * 5, o.y * 5, o.z * 5)); o.h += 0.009 * fold * fw; o.c = 0.7 * fold * sm(0.2, -0.9, fw);
    /* ribs that show through the flank */
    const flank = (1 - Math.abs(o.ny)) * sm(0.45, 0.65, t) * sm(1.25, 1.0, t); o.h += 0.012 * flank * Math.sin(t * 46);
    if (belly < 0.98) { const k = o.h, c = o.c; this.scales(o, lerp(11, 14, noise3(o.x * 3, o.y * 3, o.z * 3)), 0.016 * (1 - belly)); o.c = lerp(o.c, c, belly); o.h = lerp(o.h, k, belly); }
    if (belly > 0.02) { const L = 0.088, q = t / L + 0.12 * Math.cos(o.x * 9), f = q - Math.floor(q); o.h += belly * (0.02 * Math.pow(f, 1.6) * (1 - sm(0.9, 1, f)) + 0.012 * mid - 0.004); o.c = Math.max(o.c, belly * Math.max(sm(0.86, 0.97, f), 1 - sm(0, 0.07, f))); o.t = lerp(o.t, hs(Math.floor(q), 4), belly); }
  },
  limb(o) {
    const s = o.x < 0 ? -1 : 1, x = o.x * s, fore = o.z > 0.55 && o.y > 0.85, L = fore ? this.arm : this.leg, t = L.near(x, o.y, o.z), K = fore ? this.armK : this.legK, r = fore ? 0.55 : 1; const nx = o.nx * s;
    if (!fore) { /* thigh, knee cap, calf, tendons to the foot */ o.h += 0.05 * bell(t - 0.18, 0.2) * sm(-0.2, 0.8, 0.8 * nx + 0.5 * o.nz) + 0.055 * bell(t - K - 0.08, 0.13) * sm(0, 0.9, -o.nz + 0.2 * nx) + 0.035 * bell(t - K, 0.07) * sm(0.2, 0.9, o.nz) - 0.028 * bell(t - K - 0.27, 0.09) * (1 - Math.abs(o.nz)); const g = Math.sin(6 * Math.atan2(o.nz, nx) + 9 * (t - 0.2)); o.h += 0.012 * g * bell(t - 0.22, 0.2); o.c = 0.4 * sm(-0.4, -1, g) * bell(t - 0.22, 0.2); }
    else { o.h += 0.026 * bell(t - 0.06, 0.09) * sm(-0.3, 0.7, nx + 0.4 * o.ny) + 0.018 * bell(t - K - 0.06, 0.07) * sm(-0.4, 0.6, nx) + 0.014 * bell(t - K, 0.04) * sm(0, 0.8, -o.nz - o.ny); }
    /* rings of loose skin in the bend of the joint */
    const j = bell(t - K, 0.09 * r) * sm(0.5, -0.4, fore ? -o.nz : o.nz) + 0.8 * bell(t - L.tot + 0.03, 0.07 * r), w = Math.sin(t * (fore ? 170 : 105) + 4 * noise3(o.x * 8, o.y * 8, o.z * 8)); o.h += 0.007 * r * j * w; const c0 = Math.max(o.c, 0.75 * j * sm(0.1, -0.9, w)); this.scales(o, fore ? 22 : 13.5, (fore ? 0.007 : 0.012) * (1 - 0.7 * j)); o.c = Math.max(c0, o.c * (1 - 0.6 * j));
  },
  limbs(o) { this.limb(o); },
  scapula(o) { this.scales(o, 13, 0.014); },
  rudder(o) { this.taper(o, 0.42 * sm(this.end - 0.3, this.end + 0.12, o.z)); /* the root of the tail slips into the hips */ const t = this.sp.near(o.x, o.y, o.z), k = clamp((this.sp.tot - t) / 1.6, 0.18, 1), L = 0.1, q = (t + 0.02 * noise3(o.x * 7, o.y * 7, 1)) / L, f = q - Math.floor(q), a = Math.atan2(o.ny, o.nx) * 6 / Math.PI + 0.5 * (Math.floor(q) & 1), ra = Math.abs(a - Math.round(a)) * 2, low = sm(-0.3, -0.8, o.ny); /* whorls of plates, each lying over the next */
    o.h += k * (0.024 * Math.pow(1 - f, 1.4) * sm(0, 0.12, f) * (1 - 0.35 * sm(0.7, 1, 1 - ra) * (1 - low))); o.c = Math.max(0.95 * (1 - sm(0, 0.14, f)), 0.8 * (1 - low) * sm(0.8, 0.97, ra)); o.t = hs(Math.floor(q), Math.round(a)); if (low < 0.5) o.h += 0.006 * k * (noise3(o.x * 30, o.y * 30, o.z * 30) - 0.5); },
  digits(o) { /* plates over the toes and fingers, thick at the knuckles */ const foot = o.y < 0.5, k = foot ? 1 : 0.42, L = 0.062 * k, q = (o.z * 0.94 - o.y * 0.35) / L, f = q - Math.floor(q), up = sm(-0.1, 0.6, o.ny + 0.3 * o.nz); o.h += k * (0.016 * up * (1 - Math.abs(2 * f - 1) ** 2.5) + 0.014 * bell(Math.sin(q * 1.05) - 1, 0.6)); o.c = up * (sm(0.84, 0.98, f) + 1 - sm(0.02, 0.16, f)) * 0.9; o.t = hs(Math.floor(q), Math.round(o.x * 14)); if (up < 0.4) o.h += 0.008 * k * noise3(o.x * 40, o.y * 40, o.z * 40); },
  pads(o) { if (o.ny > -0.4) this.scales(o, o.y < 0.5 ? 17 : 34, o.y < 0.5 ? 0.012 : 0.005); },
  throat_folds(o) { const w = Math.sin(o.x * 60); o.h = 0.012 * w; o.c = 0.8 * sm(0, -0.9, w); },
  temple(o) { this.scales(o, 17, 0.012); },
  ridges(o) { this.scales(o, 13, 0.01); },
  gill_collar(o) { this.scales(o, 20, 0.008); },
  head_skin(o) {
    const E = this.eye, x = Math.abs(o.x), dx = x - E[0], dy = o.y - E[1], dz = o.z - E[2], r = Math.hypot(dx * 0.6, dy * 1.25, dz); const lip = o.e;
    this.scales(o, lerp(19, 30, sm(1.6, 2.2, o.z)), 0.006); let cr = o.c;
    /* brow: a heavy ledge over the eye that runs back to the temple; cheek bone below it; a ridge from the eye to the nostril */
    const br = Math.hypot(o.y - (E[1] + 0.075 + 0.05 * sm(1.85, 1.5, o.z)), 0.75 * (x - E[0] - 0.02 - 0.14 * sm(1.9, 1.4, o.z))); const onb = sm(1.35, 1.5, o.z) * sm(1.99, 1.92, o.z); o.h += 0.05 * bell(br, 0.05) * onb; o.dy += 0.012 * bell(br, 0.05) * onb; o.k = 0.55 * bell(br, 0.035) * onb;
    o.h += 0.026 * bell(Math.hypot(o.y - E[1] + 0.12, (x - 0.33) * 0.7), 0.05) * sm(1.35, 1.6, o.z) * sm(1.98, 1.85, o.z); o.h += 0.02 * bell(x - 0.13 - 0.35 * (2.1 - o.z) * 0.3, 0.03) * sm(1.95, 2.02, o.z) * sm(2.2, 2.1, o.z) * sm(0.1, 0.5, o.ny);
    /* lids: a rolled edge, folds round it, a hollow where the ball sits */
    if (r < 0.16) { const roll = bell(r - 0.052, 0.013), f = Math.sin(r * 330) * sm(0.055, 0.07, r) * sm(0.14, 0.09, r); o.h += 0.016 * roll + 0.004 * f - 0.012 * bell(r - 0.08, 0.018); cr = Math.max(cr * sm(0.05, 0.12, r), 0.7 * bell(r - 0.078, 0.016), 0.5 * sm(0, -0.9, f)); }
    /* lips: a thick roll with a row of plates, a groove above it */
    if (lip < 0.13) { const q = Math.atan2(x, o.z - 1.35) * 26 + o.z * 14, f = Math.abs(q - Math.floor(q) - 0.5) * 2, roll = bell(lip - 0.032, 0.026); o.h += 0.022 * roll * (0.72 + 0.4 * (1 - f ** 3)) - 0.012 * bell(lip - 0.085, 0.018); cr = Math.max(cr * sm(0.03, 0.09, lip), roll * sm(0.75, 0.98, f), 0.85 * bell(lip - 0.085, 0.016)); o.t = lerp(o.t, hs(Math.floor(q), 8), roll); }
    o.c = cr;
  },
  *grow(gr, near, form, ground) {
    const S = this.sp; let id = 0; const rows = [[0.13, 0.2, 0.17, 0.12], [0.42, 0.17, 0.14, 0.075], [0.75, 0.15, 0.13, 0.05], [1.12, 0.13, 0.115, 0.034]];
    for (let ri = 0; ri < rows.length; ri++) { const [an, L, W, H] = rows[ri]; for (const side of [-1, 1]) for (let t = 0.2 + 0.05 * ri; t < S.tot - 0.12;) { const k = t < 1.15 ? lerp(0.72, 1, sm(0.1, 0.6, t)) : lerp(1, 0.3, sm(1.4, S.tot, t)), q = S.at(t), a = an * (1 + 0.08 * (hs(id, 3) - 0.5)), j = 0.85 + 0.3 * hs(id, 7); const up = [side * Math.sin(a), Math.cos(a), 0], h = ground.ray(q.p[0] + up[0] * 1.6, q.p[1] + up[1] * 1.6, q.p[2], -up[0], -up[1], 0, 1.6); if (h && !(ri === 3 && t > 1.7 && hs(id, 9) < 0.35)) gr.scute(h, q.d, L * k * j, W * k * j, H * k * (0.8 + 0.5 * hs(id, 11)), id, near); id++; t += L * k * 0.9; if (id % 4 === 0) yield; } }
    const E = this.eye, on = (x, y, z, dx, dy, dz, far = 0.8) => { const l = Math.hypot(dx, dy, dz); dx /= l; dy /= l; dz /= l; return ground.ray(x - dx * 0.5, y - dy * 0.5, z - dz * 0.5, dx, dy, dz, far); };
    for (const s of [-1, 1]) { /* horns along the brow, spurs on the cheek, on the elbow and the heel, barbels under the chin */
      yield; for (let i = 0; i < 4; i++) { const h = on(s * (E[0] + 0.02 + 0.045 * i), E[1] + 0.09 + 0.02 * i, E[2] + 0.02 - 0.11 * i, -s * 0.35, -1, 0.1); if (h) gr.spike(h, [s * 0.25, 0.1, -1], 0.03 - 0.002 * i, 0.075 + 0.028 * i, 0.75, id++, near, 0.8); }
      for (let i = 0; i < 5; i++) { const h = on(s * 0.42, 1.84 - 0.02 * i, 1.3 + 0.1 * i, -s, 0.1, 0); if (h) gr.spike(h, [0, -0.15, -1], 0.02, 0.055 + 0.03 * hs(i, 6), 0.9, id++, near, 0.8); }
      for (let i = 0; i < 4; i++) { const h = on(s * (0.07 + 0.05 * i), 1.6, 2.08 - 0.13 * i, 0, 1, 0); if (h) gr.spike(h, [0, 0, -1], 0.014, 0.12 + 0.05 * hs(i, s + 3), 0.6, id++, near); }
      yield; for (let i = 0; i < 4; i++) { const p = this.leg.at(this.legK + 0.05 + 0.085 * i).p, h = on(s * p[0], p[1], p[2], 0.05 * s, 0, 1, 0.9); if (h) gr.spike(h, [0, -1, -0.2], 0.036 - 0.004 * i, 0.1 - 0.012 * i, 0.55, id++, near, 0.7); } for (let i = 0; i < 3; i++) { const p = this.arm.at(this.armK - 0.02 + 0.06 * i).p, h = on(s * p[0], p[1], p[2], -s * 0.4, 0.5, 0.8, 0.9); if (h) gr.spike(h, [0, -0.4, -1], 0.022, 0.075 - 0.014 * i, 0.5, id++, near, 0.7); } }
  },
  eyes: [1.75, 0.004],
  pieces: { claws: [1.4, 1.22, (x, y, z) => -z + (y < 0.5 ? 0.6 * y * 0 : y) * 0.0], teeth: [1.35, 1.12] },
};
const BODY = { deepmaw };

const lodOf = (o) => (o.userData.lod !== undefined ? o.userData.lod : o.parent && o.parent.userData.lod), base = (o) => (/_LOD\d/.test(o.name) ? o.name : o.parent ? o.parent.name : o.name).replace(/_LOD\d.*$/, '');
const blank = (g) => g.scene.traverse((o) => { if (o.isSkinnedMesh && !o.geometry.attributes.flK) o.geometry.setAttribute('flK', new THREE.BufferAttribute(new Uint8Array(o.geometry.attributes.position.count * 4), 4, true)); });
function* build(g, sp, form, lvl) {
  const B = BODY[sp], L = []; g.scene.traverse((o) => { if (o.isSkinnedMesh && !o.geometry.attributes.flK) L.push(o); }); let tris = 0; const t0 = L.filter((o) => lodOf(o) === 0).reduce((a, o) => a + o.geometry.index.count / 3, 0);
  if (B) {
    B.setup(form); const gd = [[], []], edge = EDGE[lvl]; for (const o of L) {
      const lod = lodOf(o), nm = base(o), mat = o.material.name; if (lod > 1 || lod === undefined) continue; const pc = /^tooth_/.test(nm) ? 'teeth' : nm;
      if (B.pieces[pc]) { const s = yield* Sheet.of(o.geometry), [kl, kw] = B.pieces[pc], dn = /upper/.test(nm) ? -1 : 1; longer(s, pc === 'teeth' ? (x, y) => dn * y : (x, y, z) => z, kl, kw); s.weldN(); s.K = new Uint8Array(s.n * 4); s.into(o.geometry); yield; continue; }
      if (B.eyes && /^(eyes|iris|pupil)$/.test(nm)) { const s = yield* Sheet.of(o.geometry), [kx, fwd] = B.eyes, E = B.eye; if (!lod) yield* s.refine(() => 0.012, 1, 0.9); for (const A of s.A) if (A.name === 'position') for (let i = 0; i < s.n; i++) { const F = A.F, q = i * 3; if (A.m !== undefined) { F[q] *= kx; F[q + 1] *= kx; F[q + 2] *= kx; } else { const X = F[q] < 0 ? -E[0] : E[0]; F[q] = X + (F[q] - X) * kx + Math.sign(X) * fwd; F[q + 1] = E[1] + (F[q + 1] - E[1]) * kx; F[q + 2] = E[2] + (F[q + 2] - E[2]) * kx + fwd; } }
        { const F = s.P, C0 = (x) => (x < 0 ? -E[0] - fwd : E[0] + fwd); if (nm === 'eyes') { let r = 0; for (let i = 0; i < s.n; i++) r = Math.max(r, Math.hypot(F[i * 3] - C0(F[i * 3]), F[i * 3 + 1] - E[1], F[i * 3 + 2] - E[2] - fwd)); B.ball = r; } else if (B.ball) for (let i = 0; i < s.n; i++) { /* iris and pupil lie on the ball, so that they stay on it when the eye turns */ const x = C0(F[i * 3]), d = [F[i * 3] - x, F[i * 3 + 1] - E[1], F[i * 3 + 2] - E[2] - fwd], l = Math.hypot(...d) || 1, k = B.ball * (nm === 'iris' ? 1.015 : 1.035) / l; F[i * 3] = x + d[0] * k; F[i * 3 + 1] = E[1] + d[1] * k; F[i * 3 + 2] = E[2] + fwd + d[2] * k; } } s.K = new Uint8Array(s.n * 4); s.into(o.geometry); yield; continue; }
      const P = B.parts[nm]; if (!P || !(mat === 'skin' || nm === 'head_skin')) continue; const s = yield* Sheet.of(o.geometry), e = edge * P[0] * (lod ? 2.6 : 1); yield; const mor = s.A.some((a) => a.m !== undefined && a.m > 5), many = mor && lvl !== 'ultra' ? 1.5 : 1; if (nm === 'mantle') { let q = 9; for (let i = 0; i < s.n; i++) q = Math.min(q, s.P[i * 3 + 2]); B.end = q; } yield* s.refine(nm === 'rudder' ? (x, y, z) => (z > B.end - 0.4 ? Math.min(e, 0.06) : e) : nm === 'mantle' ? (x, y, z) => (z < B.end + 0.25 ? Math.min(e, 0.06) : e * many) : () => e * many, lod ? (/^(rudder|mantle)$/.test(nm) ? 2 : 1) : 3, P[1]); if (mat === 'skin') yield* s.displace((q) => B[nm](q), nm === 'head_skin' ? 0.012 : 0.04, B.sink[nm] || 0); s.into(o.geometry); if (mat === 'skin' && /^(mantle|rudder|limbs|head_skin|temple|scapula)$/.test(nm)) gd[lod].push([s, o]); yield;
    }
    for (const lod of [0, 1]) if (gd[lod].length) { const gr = new Grown(); gr.fine = FINE[lvl]; const like = gd[lod].find((e) => e[1].name.startsWith('mantle')) || gd[lod][0]; const G = new Ground(gd[lod].map((e) => e[0])); yield; yield* B.grow(gr, lod === 0, form, G); yield; gr.mesh(like[1], 'flesh_spine', lod, !!like[1].geometry.attributes.tangent); yield; }
  }
  blank(g); g.scene.traverse((o) => { if (!o.isSkinnedMesh) return; if (lodOf(o) === 0) tris += o.geometry.index.count / 3; }); FLESH.tris[sp + form.form] = [Math.round(t0), Math.round(tris)];
}
/** js/kaijuModel.js loadGltf: g the parsed file, form its record. quiet: true behind the loader (no pauses) */
export async function fleshOut(g, sp, form, game) {
  const lvl = form.minLOD ? '' : fleshLevel(game); if (!lvl) { blank(g); return g; } const t0 = performance.now(), it = build(g, sp, form, lvl); let work = 0, most = 0, one = 0, prev = t0; try { for (;;) { const a = performance.now(), play = game.state === 'play', share = play ? clamp(0.12 * (a - prev), 4, 60) : 60; /* in play: 4 ms, more only where a frame is long anyway */ let d = false; prev = a; while (performance.now() - a < share) { const b = performance.now(); d = it.next().done; const q = performance.now() - b; if (q > one) one = q; if (d) break; } const q = performance.now() - a; work += q; if (q > most) most = q; if (d) break; await new Promise((r) => setTimeout(r, 0)); } } catch (e) { console.warn('flesh: body kept as it was', e); blank(g); }
  FLESH.ms += work; FLESH.slice = Math.max(FLESH.slice, most); FLESH.log.push(sp + form.form + ' ' + lvl + ' work ' + Math.round(work) + ' of ' + Math.round(performance.now() - t0) + ' ms, longest slice ' + Math.round(most) + ', step ' + Math.round(one)); return g;
}
