import * as THREE from 'three';

// ------------------------------------------------------------------
// Geometry toolkit for the monster models:
//  * SDF primitives + smooth booleans (F.*), `sculpt` = radial-projection of a UV sphere onto an SDF
//    (identical topology for several SDFs -> morph targets, seamless SDF-gradient normals)
//  * `tube` = swept elliptical tube (limbs, tails, horns, blades, spikes) with rounded caps, optional vertex colours
//  * `skinByT` = bone weights along a tube, `mergeGeos` = bake many small parts into one mesh
// Everything is authored with +Y up, +Z forward, +X = monster's left (mirror with |x|).
// ------------------------------------------------------------------
const sq = Math.sqrt, TAU = Math.PI * 2;
export const smin = (a, b, k) => { const h = Math.max(k - Math.abs(a - b), 0) / k; return Math.min(a, b) - h * h * k * 0.25; };
export const smax = (a, b, k) => -smin(-a, -b, k);

export const F = {
  sphere(cx, cy, cz, r) { return (x, y, z) => sq((x - cx) * (x - cx) + (y - cy) * (y - cy) + (z - cz) * (z - cz)) - r; },
  ell(cx, cy, cz, rx, ry, rz) {
    const ix = 1 / rx, iy = 1 / ry, iz = 1 / rz, m = Math.min(rx, ry, rz);
    return (x, y, z) => { const px = (x - cx) * ix, py = (y - cy) * iy, pz = (z - cz) * iz; const k0 = sq(px * px + py * py + pz * pz); const k1 = sq(px * px * ix * ix + py * py * iy * iy + pz * pz * iz * iz); return k1 > 1e-9 ? k0 * (k0 - 1) / k1 : -m; };
  },
  // tapered capsule a->b with radii ra, rb
  cap(ax, ay, az, bx, by, bz, ra, rb) {
    const dx = bx - ax, dy = by - ay, dz = bz - az, l2 = dx * dx + dy * dy + dz * dz || 1e-9;
    return (x, y, z) => { let t = ((x - ax) * dx + (y - ay) * dy + (z - az) * dz) / l2; t = t < 0 ? 0 : t > 1 ? 1 : t; const px = ax + dx * t - x, py = ay + dy * t - y, pz = az + dz * t - z; return sq(px * px + py * py + pz * pz) - (ra + (rb - ra) * t); };
  },
  union(k, ...fs) { return (x, y, z) => { let d = fs[0](x, y, z); for (let i = 1; i < fs.length; i++) d = smin(d, fs[i](x, y, z), k); return d; }; },
  sub(a, b, k) { return (x, y, z) => smax(a(x, y, z), -b(x, y, z), k); },
  mirror(f) { return (x, y, z) => f(Math.abs(x), y, z); },
};

// march from an interior point `c` along unit direction `d` until the SDF turns positive. returns distance t (or -1)
export function march(f, c, d, maxIter = 64, tMax = 6) {
  let t = 0; const cx = c[0], cy = c[1], cz = c[2];
  for (let i = 0; i < maxIter; i++) { const v = f(cx + d[0] * t, cy + d[1] * t, cz + d[2] * t); if (v > -1.5e-4) break; t += Math.max(-v * 0.94, 4e-4); if (t > tMax) return -1; }
  for (let i = 0; i < 4; i++) { const v = f(cx + d[0] * t, cy + d[1] * t, cz + d[2] * t); t -= v * 0.95; }
  return t;
}
export function gradient(f, x, y, z, e = 0.004) {
  const nx = f(x + e, y, z) - f(x - e, y, z), ny = f(x, y + e, z) - f(x, y - e, z), nz = f(x, y, z + e) - f(x, y, z - e); const l = sq(nx * nx + ny * ny + nz * nz) || 1; return [nx / l, ny / l, nz / l];
}
// surface point + normal in direction `dir` (not necessarily unit) from centre `c`
export function surfacePoint(f, c, dir) {
  const l = Math.hypot(dir[0], dir[1], dir[2]) || 1, d = [dir[0] / l, dir[1] / l, dir[2] / l]; const t = Math.max(0, march(f, c, d));
  const p = [c[0] + d[0] * t, c[1] + d[1] * t, c[2] + d[2] * t]; return { p, n: gradient(f, p[0], p[1], p[2]), t };
}

// ------------------------------------------------------------------
// sculpt: fns[0] is the base shape, further fns become relative morph targets (same topology)
// ------------------------------------------------------------------
export function sculpt(fns, { center = [0, 0, 0], nu = 56, nv = 40 } = {}) {
  const n = (nv + 1) * nu, cen = Array.isArray(center[0]) ? center : fns.map(() => center);
  const targets = fns.map((f, fi) => {
    const P = new Float32Array(n * 3), N = new Float32Array(n * 3), c = cen[fi]; let k = 0;
    for (let i = 0; i <= nv; i++) {
      const th = Math.PI * i / nv, st = Math.sin(th), ct = Math.cos(th);
      for (let j = 0; j < nu; j++) {
        const ph = TAU * j / nu, d = [st * Math.cos(ph), ct, st * Math.sin(ph)]; const t = Math.max(0.01, march(f, c, d));
        const x = c[0] + d[0] * t, y = c[1] + d[1] * t, z = c[2] + d[2] * t; const g = gradient(f, x, y, z);
        P[k] = x; P[k + 1] = y; P[k + 2] = z; N[k] = g[0]; N[k + 1] = g[1]; N[k + 2] = g[2]; k += 3;
      }
    }
    return { P, N };
  });
  const idx = [];
  for (let i = 0; i < nv; i++) for (let j = 0; j < nu; j++) { const a = i * nu + j, b = i * nu + (j + 1) % nu, c = (i + 1) * nu + j, d = (i + 1) * nu + (j + 1) % nu; idx.push(a, b, c, b, d, c); }
  const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(targets[0].P, 3)); g.setAttribute('normal', new THREE.BufferAttribute(targets[0].N, 3)); g.setIndex(idx);
  if (targets.length > 1) {
    g.morphAttributes.position = []; g.morphAttributes.normal = []; g.morphTargetsRelative = true;
    for (let t = 1; t < targets.length; t++) {
      const dP = new Float32Array(n * 3), dN = new Float32Array(n * 3);
      for (let i = 0; i < n * 3; i++) { dP[i] = targets[t].P[i] - targets[0].P[i]; dN[i] = targets[t].N[i] - targets[0].N[i]; }
      g.morphAttributes.position.push(new THREE.BufferAttribute(dP, 3)); g.morphAttributes.normal.push(new THREE.BufferAttribute(dN, 3));
    }
  }
  g.computeBoundingSphere(); g.boundingSphere.radius *= 1.6;
  return g;
}

// ------------------------------------------------------------------
// tube: sweep an ellipse along path(t)->[x,y,z], t in [0,1]. radius(t) (>=0), aspect = height/width of the cross-section
// opts: rings, sides, aspect, ref (initial "width" direction hint), capStart/capEnd ('round'), color(t,a)->[r,g,b]
// ------------------------------------------------------------------
const _v = new THREE.Vector3();
export function tube(path, radius, o = {}) {
  const rings = o.rings || 18, sides = o.sides || 10, aspect = o.aspect ?? 1, capR = o.capRings ?? 3;
  const ref = o.ref ? new THREE.Vector3(...o.ref).normalize() : null;
  const samples = []; const eps = 1e-3;
  const tangentAt = (t) => { const a = path(Math.max(0, t - eps)), b = path(Math.min(1, t + eps)); return new THREE.Vector3(b[0] - a[0], b[1] - a[1], b[2] - a[2]).normalize(); };
  let N = null;
  const mkFrame = (t) => {
    const p = path(t), T = tangentAt(t);
    if (!N) { N = (ref && Math.abs(ref.dot(T)) < 0.98 ? ref.clone() : (Math.abs(T.y) < 0.95 ? new THREE.Vector3(0, 1, 0) : new THREE.Vector3(1, 0, 0))); N.addScaledVector(T, -N.dot(T)).normalize(); }
    else { N.addScaledVector(T, -N.dot(T)); if (N.lengthSq() < 1e-8) N.set(1, 0, 0).addScaledVector(T, -T.x); N.normalize(); }
    return { p: new THREE.Vector3(p[0], p[1], p[2]), T, N: N.clone(), B: new THREE.Vector3().crossVectors(T, N).normalize(), t };
  };
  const body = []; for (let i = 0; i <= rings; i++) body.push(mkFrame(i / rings));
  const rows = []; // {c, N, B, rx, ry, t}
  const r0 = radius(0), r1 = radius(1);
  if (o.capStart) { const f = body[0]; rows.push({ c: f.p.clone().addScaledVector(f.T, -r0), N: f.N, B: f.B, rx: 0, ry: 0, t: 0 }); for (let k = 1; k <= capR; k++) { const a = Math.PI / 2 * (1 - k / (capR + 1)); rows.push({ c: f.p.clone().addScaledVector(f.T, -r0 * Math.sin(a)), N: f.N, B: f.B, rx: r0 * Math.cos(a), ry: r0 * Math.cos(a) * aspect, t: 0 }); } }
  for (const f of body) { const r = Math.max(radius(f.t), 0); rows.push({ c: f.p, N: f.N, B: f.B, rx: r, ry: r * aspect, t: f.t }); }
  if (o.capEnd) { const f = body[rings]; for (let k = 1; k <= capR; k++) { const a = Math.PI / 2 * (k / (capR + 1)); rows.push({ c: f.p.clone().addScaledVector(f.T, r1 * Math.sin(a)), N: f.N, B: f.B, rx: r1 * Math.cos(a), ry: r1 * Math.cos(a) * aspect, t: 1 }); } rows.push({ c: f.p.clone().addScaledVector(f.T, r1), N: f.N, B: f.B, rx: 0, ry: 0, t: 1 }); }
  const R = rows.length, nV = R * sides, pos = new Float32Array(nV * 3), ts = new Float32Array(nV), col = o.color ? new Float32Array(nV * 3) : null; let k = 0;
  for (let i = 0; i < R; i++) {
    const row = rows[i];
    for (let j = 0; j < sides; j++) {
      const a = TAU * j / sides, ca = Math.cos(a), sa = Math.sin(a);
      pos[k * 3] = row.c.x + row.N.x * ca * row.rx + row.B.x * sa * row.ry; pos[k * 3 + 1] = row.c.y + row.N.y * ca * row.rx + row.B.y * sa * row.ry; pos[k * 3 + 2] = row.c.z + row.N.z * ca * row.rx + row.B.z * sa * row.ry;
      ts[k] = row.t; if (col) { const c = o.color(row.t, a); col[k * 3] = c[0]; col[k * 3 + 1] = c[1]; col[k * 3 + 2] = c[2]; } k++;
    }
  }
  const idx = [];
  for (let i = 0; i < R - 1; i++) for (let j = 0; j < sides; j++) { const a = i * sides + j, b = i * sides + (j + 1) % sides, c = (i + 1) * sides + j, d = (i + 1) * sides + (j + 1) % sides; idx.push(a, b, c, b, d, c); }
  const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(pos, 3)); if (col) g.setAttribute('color', new THREE.BufferAttribute(col, 3)); g.setIndex(idx); g.computeVertexNormals(); g.userData.ts = ts;
  g.computeBoundingSphere(); g.boundingSphere.radius *= 1.5;
  return g;
}

// straight limb along -Y with a radius profile, as a skinned-ready tube. segLens = [thigh, shin, ...]; returns geometry (t = arc fraction)
export function limbTube(segLens, radFn, o = {}) {
  const L = segLens.reduce((a, b) => a + b, 0), g = tube((t) => [0, -L * t, 0], (t) => radFn(t * L, L), { rings: o.rings || 22, sides: o.sides || 12, aspect: o.aspect ?? 1, capStart: o.capStart ?? true, capEnd: o.capEnd ?? true, ref: o.ref || [1, 0, 0] });
  const joints = []; let acc = 0; for (let i = 0; i < segLens.length - 1; i++) { acc += segLens[i]; joints.push(acc / L); }
  skinByT(g, joints, o.blend ?? 0.07); return g;
}
// weights along t: bone i covers t between joints[i-1] and joints[i]; smooth cross-fade of half-width `blend`
export function skinByT(g, joints, blend = 0.07) {
  const ts = g.userData.ts, n = ts.length, si = new Uint16Array(n * 4), sw = new Float32Array(n * 4), nb = joints.length + 1;
  for (let v = 0; v < n; v++) {
    const t = ts[v]; let prev = 1; const w = [];
    for (let b = 0; b < joints.length; b++) { const a = Math.min(1, Math.max(0, (t - (joints[b] - blend)) / (2 * blend))), u = a * a * (3 - 2 * a); w.push(prev - u); prev = u; }
    w.push(prev); let c = 0;
    for (let b = 0; b < nb; b++) if (w[b] > 1e-4 && c < 4) { si[v * 4 + c] = b; sw[v * 4 + c] = w[b]; c++; }
    let s = 0; for (let q = 0; q < 4; q++) s += sw[v * 4 + q]; for (let q = 0; q < 4; q++) sw[v * 4 + q] /= (s || 1);
  }
  g.setAttribute('skinIndex', new THREE.BufferAttribute(si, 4)); g.setAttribute('skinWeight', new THREE.BufferAttribute(sw, 4));
}
// weights for a sculpt along a vertical chain: boneYs = rest y of bone i (ascending), blend half-width
export function skinByY(g, boneYs, blend = 0.25) {
  const P = g.attributes.position, n = P.count, si = new Uint16Array(n * 4), sw = new Float32Array(n * 4), nb = boneYs.length;
  for (let v = 0; v < n; v++) {
    const y = P.getY(v); let prev = 1; const w = [];
    for (let b = 1; b < nb; b++) { const a = Math.min(1, Math.max(0, (y - (boneYs[b] - blend)) / (2 * blend))), u = a * a * (3 - 2 * a); w.push(prev - u); prev = u; }
    w.push(prev); let c = 0; for (let b = 0; b < nb; b++) if (w[b] > 1e-4 && c < 4) { si[v * 4 + c] = b; sw[v * 4 + c] = w[b]; c++; }
    let s = 0; for (let q = 0; q < 4; q++) s += sw[v * 4 + q]; for (let q = 0; q < 4; q++) sw[v * 4 + q] /= (s || 1);
  }
  g.setAttribute('skinIndex', new THREE.BufferAttribute(si, 4)); g.setAttribute('skinWeight', new THREE.BufferAttribute(sw, 4));
}

// ------------------------------------------------------------------
// small authored shapes (all return BufferGeometry with a `color` attribute when `col` is given: root -> tip gradient)
// ------------------------------------------------------------------
const gradCol = (a, b) => { const A = new THREE.Color(a), B = new THREE.Color(b); return (t) => { const k = Math.min(1, Math.max(0, t)); return [A.r + (B.r - A.r) * k, A.g + (B.g - A.g) * k, A.b + (B.b - A.b) * k]; }; };
// curved horn / spike: length L, base radius r, curve = sideways bend (in local +Z), sweep = bend in local +X; points along +Y
export function horn(L, r, { curve = 0.3, sweep = 0, aspect = 1, rings = 14, sides = 8, col = null, taper = 1.0, ref = [1, 0, 0] } = {}) {
  const c = col ? gradCol(col[0], col[1]) : null;
  return tube((t) => [sweep * L * t * t, L * t, curve * L * t * t], (t) => r * Math.pow(1 - t, taper) * (t < 0.04 ? 0.6 + t * 10 : 1) + 1e-4, { rings, sides, aspect, ref, capStart: true, color: c ? (t) => c(t) : null });
}
// flat blade (plate / fin): width w (along local X), height h (+Y), thickness th, tilt backwards by `curve`
export function blade(w, h, th, { curve = 0.25, rings = 10, col = null, sides = 8 } = {}) {
  const c = col ? gradCol(col[0], col[1]) : null;
  return tube((t) => [0, h * t, -curve * h * t * t], (t) => w * 0.5 * Math.pow(1 - t, 0.8) + 1e-4, { rings, sides, aspect: th / w, ref: [1, 0, 0], capStart: true, color: c ? (t) => c(t) : null });
}
// transforms a geometry (returns it)
export function xf(g, { pos = [0, 0, 0], rot = [0, 0, 0], scl = [1, 1, 1] } = {}) {
  const m = new THREE.Matrix4().compose(new THREE.Vector3(...pos), new THREE.Quaternion().setFromEuler(new THREE.Euler(rot[0], rot[1], rot[2], 'YXZ')), new THREE.Vector3(...(Array.isArray(scl) ? scl : [scl, scl, scl])));
  g.applyMatrix4(m); return g;
}
// merge geometries that share the same attribute set into one (non-indexed -> indexed concat)
export function mergeGeos(list) {
  list = list.filter(Boolean); if (!list.length) return new THREE.BufferGeometry();
  const names = Object.keys(list[0].attributes); let nv = 0, ni = 0; for (const g of list) { nv += g.attributes.position.count; ni += g.index ? g.index.count : g.attributes.position.count; }
  const out = new THREE.BufferGeometry(), idx = new Uint32Array(ni); let vo = 0, io = 0;
  for (const nm of names) { const sz = list[0].attributes[nm].itemSize; out.setAttribute(nm, new THREE.BufferAttribute(new Float32Array(nv * sz), sz)); }
  for (const g of list) {
    const cnt = g.attributes.position.count; for (const nm of names) { const a = g.attributes[nm]; if (!a) continue; out.attributes[nm].array.set(a.array, vo * a.itemSize); }
    if (g.index) for (let i = 0; i < g.index.count; i++) idx[io++] = g.index.array[i] + vo; else for (let i = 0; i < cnt; i++) idx[io++] = vo + i;
    vo += cnt;
  }
  out.setIndex(new THREE.BufferAttribute(idx, 1)); out.computeBoundingSphere(); out.boundingSphere.radius *= 1.3; return out;
}
export function disposeObj(o) { o.traverse((c) => { if (c.geometry) c.geometry.dispose(); }); }
export const smooth = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
