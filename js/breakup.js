/* ---- BREAK ---- the falling pieces of a collapse. A mass that has lost its support (Destruction.launchChunk) is drawn as what it is: the real facade of those rooms, torn off with broken edges
   (Building.buildPiece), in one to four pieces with a jagged break between them. The bookkeeping (when it lands, what it crushes, how much rubble it leaves) stays with the block model
   in destroy.js; this file only draws:
     hold     the tell: the mass stands for a moment, cracks run over its faces (the crack strips are part of the piece's mesh, the draw range grows over them), it shudders and starts to lean
     attached it follows the chunk's hinge, each piece a little behind the one below it
     free     the piece breaks away and tumbles on its own
     crush    it meets the ground: it goes on down into its own dust while blocks spill out at its foot, so nothing ever just disappears
   Pieces use the city's own wall material (compiled long before). No physics library, no allocation per frame. */
import * as THREE from 'three';
import { clamp, TAU, hash3 } from './util.js';
import { CELL, FH, WALL_T } from './building.js';
import { rubbleOf, bitCol, bitShape } from './rubble.js';
import { SHARD } from './shards.js';

const _st = [1, 0.5, 1], _o = { vx: 0, vy: 0, vz: 0, life: 6, stretch: _st, kind: SHARD.masonry, gen: 0 };
const _q = new THREE.Quaternion(), _dq = new THREE.Quaternion(), _ax = new THREE.Vector3();

export class Breakup {
  constructor(fx) { this.fx = fx; this.list = []; this.bits = []; this.rest = []; this.maxRest = fx.mobile ? 0 : 7; this.max = fx.mobile ? 5 : 14; this.stat = { tris: 0, made: 0, ms: 0 }; }
  /** ---- BITE ---- a piece of the house as it was, torn off by the jaws: the rooms k[0 .. n) (ascending) of house b that have just been eaten. fly() moves it, free() ends it. null: no room, or not worth it */
  bit(b, mat, k, n) {
    if (n > 1100) { k = k.subarray(n - 1100, n); n = 1100; }   /* of a whole tower the upper part is enough: meshing it all took 19 ms */
    if (this.fx.mobile || !mat || n < 6 || this.bits.length >= 5) return null; const nx = b.nx, nz = b.nz, L = nx * nz; let mk = this._mk; if (!mk || mk.length < b.cells.length) mk = this._mk = new Uint8Array(b.cells.length); let x0 = 1e9, x1 = -1, z0 = 1e9, z1 = -1;
    for (let i = 0; i < n; i++) { mk[k[i]] = 1; const x = k[i] % nx, z = ((k[i] / nx) | 0) % nz; if (x < x0) x0 = x; if (x > x1) x1 = x; if (z < z0) z0 = z; if (z > z1) z1 = z; }
    const t0 = performance.now(), y0 = (k[0] / L) | 0, y1 = (k[n - 1] / L) | 0, d = b.buildPiece(mk, y0, y1 + 1); for (let i = 0; i < n; i++) mk[k[i]] = 0; if (!d.I.length) return null;
    const mesh = new THREE.Mesh(b.toGeometry(d), mat); mesh.castShadow = false; mesh.receiveShadow = true; mesh.matrixAutoUpdate = false; mesh.frustumCulled = false; this.fx.group.add(mesh);
    const p = { mesh, cx: b.x0 + (x0 + x1 + 1) * 0.5 * CELL, cy: b.baseY + (y0 + y1 + 1) * 0.5 * FH, cz: b.z0 + (z0 + z1 + 1) * 0.5 * CELL, x: 0, y: 0, z: 0, k: 1, rot: new THREE.Quaternion(), box: [(x1 - x0 + 1) * CELL / 2, (y1 - y0 + 1) * FH / 2, (z1 - z0 + 1) * CELL / 2], size: Math.max(x1 - x0 + 1, y1 - y0 + 1, z1 - z0 + 1) * CELL }; this.bits.push(p); this.fly(p, p.cx, p.cy, p.cz, 1, 0, 0, 0, 0); this.stat.bit = Math.max(this.stat.bit || 0, performance.now() - t0); return p;
  }
  /** ---- BITE ---- the rest of what a huge mouth has broken loose (rooms k[0 .. n) of b, already eaten in the books): it drops as a mass of its own, a picture only. (dx, dz): the way it is shoved */
  loose(b, mat, k, n, dx, dz) {
    if (n < 40 || this.list.length >= this.max - 4) return false; const p = this.bit(b, mat, k, n); if (!p) return false; this.bits.splice(this.bits.indexOf(p), 1); p.mesh.frustumCulled = true; const e = p.box, m = Math.random, nI = p.mesh.geometry.index.count;
    Object.assign(p, { c: null, b, q: 0, np: 1, n, nI, nC: 0, hx: e[0], hy: e[1], hz: e[2], vx: dx * (3 + 4 * m()), vy: 0, vz: dz * (3 + 4 * m()), wx: dz * (0.1 + 0.25 * m()), wy: (m() - 0.5) * 0.2, wz: -dx * (0.1 + 0.25 * m()), st: 1, t: 0, em: 0, g: 24, rel: 0, ph: 0, col: b.wallCol || 0xcccccc, mat: rubbleOf(b), left: 0, sink: 0, stay: 0.1 + 0.4 * m(), done: m() < 0.3 }); this.list.push(p); this.stat.tris += nI / 3; return true;
  }
  fly(p, x, y, z, k, ax, ay, az, a) { p.x = x; p.y = y; p.z = z; p.k = k; p.rot.setFromAxisAngle(_ax.set(ax, ay, az), a); this.place(p); }
  /** ---- CRUSH ---- the lowest storeys of house b (rooms below floor y1), just before they are cut away: they stay in the picture for as long as the house takes to come down on them, and are squashed flat */
  crush(b, mat, y1, T) {
    if (this.fx.mobile || !mat || this.bits.length >= 5) return; const L = b.nx * b.nz, k = this._ck || (this._ck = new Int32Array(512)); let n = 0; for (let q = 0; q < L * y1 && n < 512; q++) if (b.cells[q]) k[n++] = q; const p = this.bit(b, mat, k, n); if (!p) return; p.sq = 0; p.T = T; p.h = y1 * FH; p.y0 = b.baseY; p.b = b;
  }
  tickCrush(dt) {
    for (let i = this.bits.length - 1; i >= 0; i--) { const p = this.bits[i]; if (p.sq === undefined) continue; p.sq += dt; const u = (p.sq - p.T) / (0.34 * Math.sqrt(p.h / FH)); if (u >= 1) { this.drop(p); continue; }
      const f = u <= 0 ? 1 - 0.012 * Math.max(0, p.sq / p.T) : Math.max(0.03, 1 - u * u), w = 1 + 0.05 * (1 - f), e = p.mesh.matrix.elements; e[0] = e[10] = w; e[5] = f; e[12] = p.cx * (1 - w); e[13] = p.y0 * (1 - f); e[14] = p.cz * (1 - w); p.mesh.matrixWorldNeedsUpdate = true;
      if (u > 0 && Math.random() < 0.8) { const s = Math.random() < 0.5, g = Math.random() < 0.5 ? -1 : 1, b = p.b, x = s ? (g < 0 ? b.x0 : b.x1) + g : b.x0 + Math.random() * (b.x1 - b.x0), z = s ? b.z0 + Math.random() * (b.z1 - b.z0) : (g < 0 ? b.z0 : b.z1) + g; this.fx.dust(x, p.y0 + 1.2 * f, z, 2.4, 1, 0xb4aa98, 0.3); _o.vx = s ? g * (4 + 7 * Math.random()) : 0; _o.vz = s ? 0 : g * (4 + 7 * Math.random()); _o.vy = 1 + 2 * Math.random(); _o.life = 6 + 5 * Math.random(); _o.gen = 0; _st[0] = 1; _st[1] = 0.4; _st[2] = 0.8; bitShape(rubbleOf(b), 0, _st); this.fx.addDebris(x, p.y0 + 1.5 * f, z, 0.35 + 0.9 * Math.random(), bitCol(rubbleOf(b), b.wallCol || 0xcccccc), _o); } }
  }
  /* ---- REST ---- a big piece does not sink away whole: what sticks out of the heap stays there, crooked, until a monster walks into it, it is old, or newer ones need the room */
  settle(p) {
    if (!this.maxRest || p.n < 12) return false; let tris = (p.nI + p.nC) / 3; if (tris > 16000) return false; for (const q of this.rest) tris += (q.nI + q.nC) / 3; while (this.rest.length && (this.rest.length >= this.maxRest || tris > 60000)) { const q = this.rest.shift(); tris -= (q.nI + q.nC) / 3; this.fall(q); }
    p.st = 3; p.t = 0; p.vx = p.vz = p.wx = p.wy = p.wz = 0; p.life = 50 + 25 * Math.random(); this.rest.push(p); return true;
  }
  /* a resting piece gives way: down it goes in its own dust */
  fall(p) { p.st = 2; p.t = 0; p.done = true; p.sink = Math.max(1, p.y + this.ext(p) - this.fx.gyAt(p.x, p.z)) * 0.5; this.list.push(p); this.stat.tris += (p.nI + p.nC) / 3; }
  tickRest(dt) {
    const L = this.rest; if (!L.length) return; const P = this.fx.heroOf && this.fx.heroOf(), M = P && P.game && P.game.monsters; for (let i = L.length - 1; i >= 0; i--) { const p = L[i]; p.t += dt; let go = p.t > p.life; if (M && !go) for (const m of M) { if (!m.alive) continue; const r = Math.max(p.hx, p.hz) * 0.9 + 0.55 * m.R; if (m.y < p.y + this.ext(p) && Math.abs(m.x - p.x) < r && Math.abs(m.z - p.z) < r) { go = true; this.spill(p, clamp(p.n * 0.1, 6, 24), p.y, 1.2); this.fx.dust(p.x, p.y, p.z, Math.min(14, p.hx + 2), 4, 0xb0a692, 0.6); if (this.fx.onThud) this.fx.onThud(p.x, p.y, p.z, p.hx, 8); break; } } if (go) { L.splice(i, 1); this.fall(p); } }
  }
  drop(p) { const i = this.bits.indexOf(p); if (i >= 0) this.bits.splice(i, 1); this.free(p); }
  clear() { for (const p of this.rest) this.free(p); this.rest.length = 0; for (const p of this.bits) this.free(p); this.bits.length = 0; for (const p of this.list) this.free(p); this.list.length = 0; this.stat.tris = 0; }
  free(p) { if (p.mesh.parent) p.mesh.parent.remove(p.mesh); p.mesh.geometry.dispose(); }

  /** pieces for chunk c (cells comp of building b, still marked in the building's own cell order). mat: the city's wall material. false when there is no room: the caller then shows the plain blocks */
  launch(c, b, comp, mat, cast) {
    const fx = this.fx, nx = b.nx, nz = b.nz, layer = nx * nz, n = comp.length, y0 = (comp[0] / layer) | 0, y1 = (comp[n - 1] / layer) | 0, H = y1 - y0 + 1; let np = clamp(Math.round(H / (fx.mobile ? 9 : 4.5)), 1, fx.mobile ? 2 : 4); if (n < 40) np = 1;
    const room = this.max - this.list.length; if (room < 1 || !mat) return false; np = Math.min(np, room);
    const t0 = performance.now(), hf = H / np; let mk = this._mk; if (!mk || mk.length < b.cells.length) mk = this._mk = new Uint8Array(b.cells.length);
    c.parts = 0;
    for (let q = 0; q < np; q++) {
      let m = 0, a0 = 1e9, a1 = -1, x0 = 1e9, x1 = -1, z0 = 1e9, z1 = -1;
      for (let i = 0; i < n; i++) { const k = comp[i], x = k % nx, z = ((k / nx) | 0) % nz, y = (k / layer) | 0, jg = np > 1 ? ((hash3(b.id + (x >> 1), z >> 1, 5) * 2) | 0) : 0; if (clamp(Math.floor((y - y0 + jg) / hf), 0, np - 1) !== q) continue; mk[k] = 1; m++; if (y < a0) a0 = y; if (y > a1) a1 = y; if (x < x0) x0 = x; if (x > x1) x1 = x; if (z < z0) z0 = z; if (z > z1) z1 = z; }
      if (!m) continue;
      const d = b.buildPiece(mk, a0, a1 + 1), nI = d.I.length, full = this.cracks(d, b, mk, a0, a1, x0, x1, z0, z1, q); for (let i = 0; i < n; i++) mk[comp[i]] = 0;
      if (!nI) continue; const cx = b.x0 + (x0 + x1 + 1) * 0.5 * CELL, cy = b.baseY + (a0 + a1 + 1) * 0.5 * FH, cz = b.z0 + (z0 + z1 + 1) * 0.5 * CELL;   /* the mesh keeps the city's own coordinates (place() turns it about its middle): the rooms behind its windows and the stains on its walls are looked up by them (surfaces.js) and stay what they were */
      const g = b.toGeometry(full); g.setDrawRange(0, nI); const mesh = new THREE.Mesh(g, mat); mesh.castShadow = !!cast; mesh.receiveShadow = true; mesh.matrixAutoUpdate = false; mesh.matrixWorldAutoUpdate = true; fx.group.add(mesh);
      this.list.push({ mesh, c, b, q, np, n: m, nI, nC: full.I.length - nI, cx, cy, cz, x: cx, y: cy, z: cz, hx: (x1 - x0 + 1) * CELL / 2, hy: (a1 - a0 + 1) * FH / 2, hz: (z1 - z0 + 1) * CELL / 2, rot: new THREE.Quaternion(), vx: 0, vy: 0, vz: 0, wx: 0, wy: 0, wz: 0, st: 0, t: 0, em: 0, g: 26, rel: 0.34 + 0.2 * (np - 1 - q) + Math.random() * 0.12, ph: Math.random() * TAU, col: b.wallCol || 0xcccccc, mat: rubbleOf(b), left: 0, sink: 0, k: 1, stay: 0.1 + 0.45 * Math.random(), done: Math.random() < 0.2 }); this.stat.tris += full.I.length / 3; c.parts++; this.stat.made++;
      this.place(this.list[this.list.length - 1]);
    }
    this.stat.ms = Math.max(this.stat.ms, performance.now() - t0); return c.parts > 0;
  }
  /* append crack strips on the outer faces of the piece: jagged lines that climb from its foot, drawn a hair in front of the wall. Returns the mesh arrays with the cracks at the end of the index list (in the order they run). */
  cracks(d, b, mk, y0, y1, x0, x1, z0, z1, q) {
    const nC = this.fx.mobile ? 5 : Math.min(30, 8 + (((x1 - x0 + z1 - z0) * 1.1) | 0)), seg = 12, S = [], W = (y1 - y0 + 1) * FH, OL = WALL_T.OWN_LOW;
    for (let i = 0; i < nC; i++) {
      const side = i & 3, h = (k) => hash3(b.id * 5 + i, k, q * 7 + 3), ax = side < 2, lo = ax ? z0 : x0, hi = (ax ? z1 : x1) + 1, base = ax ? b.x0 : b.z0, u0 = ax ? b.z0 : b.x0, fix = side === 0 ? x0 : side === 1 ? x1 : side === 2 ? z0 : z1, sg = side & 1 ? 1 : -1; let u = lo * CELL + (hi - lo) * CELL * h(1), v = h(2) < 0.7 ? 0 : W * h(3) * 0.6, dir = (h(4) - 0.5) * 1.2, wd = (0.018 + 0.04 * h(5)) * (1 + W / 22);
      for (let s = 0; s < seg; s++) {
        const len = 0.7 + 2.4 * h(10 + s) * h(20 + s), zz = clamp(dir + (s & 1 ? 1 : -1) * (0.25 + 0.75 * h(30 + s)), -1.5, 1.5); const u2 = u + Math.sin(zz) * len, v2 = v + Math.cos(zz) * len, wi = wd * (1 - (s + 1) / (seg + 1)), um = (u + u2) / 2, vm = (v + v2) / 2, cu = Math.floor(um / CELL), cv = y0 + Math.floor(vm / FH);
        const ok = (uu, vv) => { const a = Math.floor(uu / CELL), f = y0 + Math.floor(vv / FH), X = ax ? fix : a, Z = ax ? a : fix; if (a < lo || a >= hi || f < y0 || f > y1 || X < 0 || Z < 0 || X >= b.nx || Z >= b.nz) return false; if (!mk[b.ci(X, f, Z)]) return false; const w = ax ? b.wx[b.wxi(sg > 0 ? X + 1 : X, f, Z)] : b.wz[b.wzi(X, f, sg > 0 ? Z + 1 : Z)]; return (w & 127) > 1 && !!(w & OL) === sg > 0; };
        if (!ok(u, v + 0.01) || !ok(u2, v2) || !ok(um, vm) || cu < lo || cv > y1) break;
        S.push({ s, ax, sg, p: base + (fix + (sg > 0 ? 1 : 0)) * CELL + sg * 0.05, u: u0 + u, v: b.baseY + y0 * FH + v, u2: u0 + u2, v2: b.baseY + y0 * FH + v2, w0: wd * (1 - s / (seg + 1)) * (0.7 + 0.6 * h(50 + s)), w1: wi * (0.7 + 0.6 * h(51 + s)) }); u = u2; v = v2;
      }
    }
    if (!S.length) return d; S.sort((a, e) => a.s - e.s); const m = S.length, V0 = d.vc, V = V0 + m * 4, P = new Float32Array(V * 3), N = new Float32Array(V * 3), U = new Float32Array(V * 2), C = new Float32Array(V * 3), n0 = d.I.length, I = V > 65000 ? new Uint32Array(n0 + m * 6) : new Uint16Array(n0 + m * 6); P.set(d.P); N.set(d.N); U.set(d.U); C.set(d.C); I.set(d.I);
    const u5 = U[0], v5 = U[1];
    for (let i = 0; i < m; i++) {
      const o = S[i], l = Math.hypot(o.u2 - o.u, o.v2 - o.v) || 1, nu = (o.v2 - o.v) / l, nv = -(o.u2 - o.u) / l; const Q = [[o.u - nu * o.w0, o.v - nv * o.w0], [o.u + nu * o.w0, o.v + nv * o.w0], [o.u2 + nu * o.w1, o.v2 + nv * o.w1], [o.u2 - nu * o.w1, o.v2 - nv * o.w1]]; const flip = o.ax ? o.sg > 0 : o.sg < 0;
      for (let k = 0; k < 4; k++) { const v = (V0 + i * 4 + k) * 3, e = Q[flip ? 3 - k : k]; P[v] = o.ax ? o.p : e[0]; P[v + 1] = e[1]; P[v + 2] = o.ax ? e[0] : o.p; N[v] = o.ax ? o.sg : 0; N[v + 2] = o.ax ? 0 : o.sg; C[v] = 0.035; C[v + 1] = 0.03; C[v + 2] = 0.028; U[(V0 + i * 4 + k) * 2] = u5; U[(V0 + i * 4 + k) * 2 + 1] = v5; }
      const a = V0 + i * 4, z = n0 + i * 6; I[z] = a; I[z + 1] = a + 1; I[z + 2] = a + 2; I[z + 3] = a; I[z + 4] = a + 2; I[z + 5] = a + 3;
    }
    return { P, N, U, C, I, vc: V };
  }
  /* write the mesh matrix from the piece's place and turn */
  place(p) { const e = p.mesh.matrix.elements, q = p.rot, x2 = q.x * 2, y2 = q.y * 2, z2 = q.z * 2, xx = q.x * x2, xy = q.x * y2, xz = q.x * z2, yy = q.y * y2, yz = q.y * z2, zz = q.z * z2, wx = q.w * x2, wy = q.w * y2, wz = q.w * z2, k = p.k;
    e[0] = (1 - yy - zz) * k; e[1] = (xy + wz) * k; e[2] = (xz - wy) * k; e[4] = (xy - wz) * k; e[5] = (1 - xx - zz) * k; e[6] = (yz + wx) * k; e[8] = (xz + wy) * k; e[9] = (yz - wx) * k; e[10] = (1 - xx - yy) * k; { const X = p.cx, Y = p.cy, Z = p.cz; e[12] = p.x - e[0] * X - e[4] * Y - e[8] * Z; e[13] = p.y - e[1] * X - e[5] * Y - e[9] * Z; e[14] = p.z - e[2] * X - e[6] * Y - e[10] * Z; } p.mesh.matrixWorldNeedsUpdate = true; }
  /* half the height the turned piece takes up */
  ext(p) { const e = p.mesh.matrix.elements; return Math.abs(e[1]) * p.hx + Math.abs(e[5]) * p.hy + Math.abs(e[9]) * p.hz; }
  /* blocks and splinters out of the foot (or the whole body) of a piece */
  spill(p, n, y, up, whole) {
    const fx = this.fx, r = Math.min(p.hx, p.hz), big = clamp(r * 0.16, 0.7 * p.k, 2.6 * Math.max(1, p.k)); n = fx.nn(n);
    for (let i = 0; i < n; i++) {
      const a = Math.random() * TAU, rr = Math.sqrt(Math.random()), dx = Math.cos(a) * rr * Math.max(p.hx, 1), dz = Math.sin(a) * rr * Math.max(p.hz, 1), sp = (2 + Math.random() * 6) * up, f = Math.random(); _o.vx = Math.cos(a) * sp + p.vx * 0.3; _o.vz = Math.sin(a) * sp + p.vz * 0.3; _o.vy = (0.5 + Math.random() * 4.5) * up; _o.life = 7 + Math.random() * 7; const s = big * (0.35 + f * f * 1.25); _o.gen = s > 1.3 ? 1 : 0; _st[1] = 0.22 + 0.6 * Math.random(); _st[2] = 0.6 + 0.9 * Math.random();
      const col = p.mat === 'rubble' ? (i % 3 === 0 ? 0x9a9488 : p.col) : bitCol(p.mat, p.col); _st[0] = 1; bitShape(p.mat, col, _st);
      fx.addDebris(p.x + dx, whole ? y + Math.random() * this.ext(p) * 1.4 : y + Math.random() * 2, p.z + dz, s, col, _o);
    }
  }
  release(p, w) {
    if (p.st !== 0) return; p.st = 1; const c = p.c; p.c = null; if (!c) return; const wx = c.ux * w, wz = c.uz * w, rx = p.x - c.hx, ry = p.y - (c.hy + c.dyy), rz = p.z - c.hz; p.vx = -wz * ry; p.vz = wx * ry; p.vy = wz * rx - wx * rz + c.vy; p.wx = wx * 1.15 + (Math.random() - 0.5) * 0.35; p.wz = wz * 1.15 + (Math.random() - 0.5) * 0.35; p.wy = (Math.random() - 0.5) * 0.3;
    if (c.pan) { p.wx = (Math.random() - 0.5) * 0.35; p.wz = (Math.random() - 0.5) * 0.35; p.wy = 0; p.stay -= 0.25; p.st = 2; p.sink = this.ext(p); p.t = 0; }
  }
  update(dt) {
    dt = Math.min(dt, 0.05); if (this.bits.length) this.tickCrush(dt); this.tickRest(dt); const fx = this.fx, L = this.list; if (!L.length) return;
    for (let i = L.length - 1; i >= 0; i--) {
      const p = L[i], c = p.c; p.t += dt;
      if (p.st === 0) {
        if (!c || c.landed) { this.release(p, c ? c.om : 0); if (!c) p.st = 1; }
        else {
          const u = c.hold > 0 ? clamp(c.t / c.hold, 0, 1) : 1; p.mesh.geometry.setDrawRange(0, p.nI + 6 * Math.floor(p.nC / 6 * Math.min(1, u * 1.15)));
          const th = c.th * (1 - 0.05 * p.q), sh = u < 1 ? (0.02 + 0.09 * u) * Math.min(1.6, p.hy * 0.12) : 0, cs = Math.cos(c.th), sn = Math.sin(c.th), ux = c.ux, uz = c.uz, om = 1 - cs, ox = p.cx - c.hx, oy = p.cy - c.hy, oz = p.cz - c.hz;
          if (c.pan) { p.x = p.cx + Math.sin(c.t * 61 + p.ph) * sh; p.z = p.cz + Math.cos(c.t * 53 + p.ph) * sh; p.y = p.cy + c.dyy; const w = Math.min(0.05, -c.dyy * 0.0025) * (p.q & 1 ? 1 : -1); p.rot.set(ux * w, 0, uz * w, 1).normalize(); }
          else { p.x = c.hx + (cs + om * ux * ux) * ox - sn * uz * oy + om * ux * uz * oz + Math.sin(c.t * 61 + p.ph) * sh; p.y = c.hy + c.dyy + sn * uz * ox + cs * oy - sn * ux * oz; p.z = c.hz + om * ux * uz * ox + sn * ux * oy + (cs + om * uz * uz) * oz + Math.cos(c.t * 53 + p.ph) * sh; const s = Math.sin(th / 2); p.rot.set(ux * s, 0, uz * s, Math.cos(th / 2)); }
          if (c.pan && u >= 1) { const e = this.ext(p), g = fx.gyAt(p.x, p.z); p.em += dt; if (p.em > 0.1 && p.y - e < g && p.y + e > g) { p.em = 0; this.spill(p, clamp(p.n * 0.03, 2, 7), g + 0.4, 1.1); } }
          if (!c.pan && c.th > p.rel) { fx.dust(p.x, p.y - p.hy, p.z, Math.min(12, p.hx + 1), 4, 0xb4aa98); this.spill(p, 5, p.y - p.hy, 0.5); this.release(p, c.om); }
        }
      } else if (p.st === 1) {
        p.vy -= p.g * dt; p.x += p.vx * dt; p.y += p.vy * dt; p.z += p.vz * dt; const w = Math.hypot(p.wx, p.wy, p.wz); if (w > 1e-5) { _dq.setFromAxisAngle(_ax.set(p.wx / w, p.wy / w, p.wz / w), w * dt); p.rot.premultiply(_dq).normalize(); }
      }
      this.place(p); const ex = this.ext(p), gy = fx.gyAt(p.x, p.z);
      if (p.st === 1 && p.y - ex * 0.92 < gy) {   /* the ground */
        const v = Math.min(-p.vy, 40); p.st = 2; p.t = 0; p.sink = ex; p.vx *= 0.3; p.vz *= 0.3; p.wx *= 0.25; p.wz *= 0.25; p.wy *= 0.2; this.spill(p, clamp(p.n * 0.14, 6, 34), gy + 0.5, 1); fx.dust(p.x, gy + 1, p.z, Math.min(20, ex * 1.3), 5, 0xb0a692, 0.6); if (fx.onThud) fx.onThud(p.x, gy, p.z, Math.max(p.hx, p.hz) * 1.2, v);
      }
      if (p.st === 2) {
        const T = clamp(0.55 + p.sink * 0.03, 0.55, 1.25); p.vy = -(2 * p.sink + 1) / T; p.x += p.vx * dt; p.y += p.vy * dt; p.z += p.vz * dt; { const w = Math.hypot(p.wx, p.wy, p.wz); if (w > 1e-4) { _dq.setFromAxisAngle(_ax.set(p.wx / w, p.wy / w, p.wz / w), w * dt); p.rot.premultiply(_dq).normalize(); } } this.place(p);
        p.em += dt; if (p.em > 0.09) { p.em = 0; this.spill(p, clamp(p.n * 0.03, 2, 7), gy + 0.4, 0.9); fx.dust(p.x + (Math.random() - 0.5) * p.hx, gy + 0.6, p.z + (Math.random() - 0.5) * p.hz, Math.min(14, p.sink), 2, 0xb0a692, 0.7); }
        if (!p.done && p.y < gy + ex * p.stay) { this.spill(p, clamp(p.n * 0.05, 3, 10), gy + 0.6, 0.8); if (this.settle(p)) { L[i] = L[L.length - 1]; L.pop(); this.stat.tris -= (p.nI + p.nC) / 3; continue; } p.done = true; }   /* REST */
        if (p.y + ex < gy || p.t > T * 1.4) { this.free(p); L[i] = L[L.length - 1]; L.pop(); this.stat.tris -= (p.nI + p.nC) / 3; }
      }
    }
  }
  /* the world is re-based while pieces are in the air: they burst where they are (FX.rescale then takes the loose blocks along) */
  burst() { for (const p of this.rest) this.free(p); this.rest.length = 0; for (const p of this.bits) this.free(p); this.bits.length = 0; for (const p of this.list) { this.spill(p, clamp(p.n * 0.2, 8, 40), p.y - this.ext(p), 0.5, true); this.fx.dust(p.x, p.y, p.z, Math.min(16, p.hx + p.hz), 5, 0xb0a692, 0.4); this.free(p); } this.list.length = 0; this.stat.tris = 0; }
}
