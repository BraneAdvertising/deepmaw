// GroundWorld: the TierWorld of T1 COUNTRY / T2 CONTINENT. Adds, on top of the macro-textured terrain:
//   * river / lake water (one merged ribbon mesh at the true water levels, MeshStandardMaterial with vertex colours, in the tier group so tier teardown frees it)
//   * bridges (one merged mesh), power-line wires (one LineSegments)
//   * an emissive map for city lights (sunset / night moods only: day builds nothing)
//   * a fog multiplier (cfg.fogK: T2 is hazier) and the shared DRIFT types: 'lane' (path that rides bridge decks), 'turret' (static gun), 'gunlane' (road convoy that shoots)
// Everything lives in def.world.ground = { fogK, lights, water:{deep,shallow,alpha}, wire:{col}, bridgeCols } ; all optional.
import * as THREE from 'three';
import { TierWorld } from '../tierworld.js';
import { Model } from './kit.js';
import { DRIFT } from './drift.js';
import { Geo } from './t12_geo.js';
import { lakeR } from './t12_map.js';
import { lightsLayer } from './t12_paint.js';

const TAU = Math.PI * 2;
const fr = (v) => v - Math.floor(v);

export class GroundWorld extends TierWorld {
  constructor(seed, def, opts = {}) {
    super(seed, def, opts); const G = (this.gcfg = (def.world && def.world.ground) || {});
    this.fogK = G.fogK ?? 1; this.useLights = !!G.lights && this.mood.glow > 0.05 && !opts.noLights; this.lightsTex = null;
  }
  *paintMacro() {
    // Chrome queues 2D canvas ops and the first readback / queue overflow rasterises ALL of them in one go (T2: a single 190 ms slice); a 1x1 readback at the slice boundaries (at most every 6 ms)
    // makes every slice pay for its own drawing only
    const gen = super.paintMacro(); let last = performance.now();
    for (;;) { const r = gen.next(); if (r.done) break; const g = this._paintCtx, t = performance.now(); if (g && t - last > 6) { g.getImageData(0, 0, 1, 1); last = performance.now(); } yield; }
    this._paintCtx = null;
    if (this.useLights) { const c = yield* (this.gcfg.lightsFn || lightsLayer)(this, Math.max(512, this.macroSize >> 1)); const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 2; this.lightsTex = t; }
  }
  makeTerrainMat() {
    const m = super.makeTerrainMat();
    if (this.lightsTex) { m.emissive = new THREE.Color(0xffffff); m.emissiveMap = this.lightsTex; m.emissiveIntensity = (this.gcfg.glowK ?? 1) * this.mood.glow * 0.85; }
    return m;
  }
  textures() { const a = super.textures(); if (this.lightsTex) a.push(this.lightsTex); return a; }
  setFog(d) { super.setFog(d * this.fogK); }
  *buildTerrainGen(group) { yield* super.buildTerrainGen(group); yield* this.buildDecor(group); }

  *buildDecor(group) {
    const G = this.gcfg, water = this.buildWaterMesh(G.water || {}); if (water) group.add(water); yield;
    const br = this.buildBridgeMesh(G); if (br) group.add(br); yield;
    const wr = this.buildWires(G.wire || {}); if (wr) group.add(wr); yield;
  }

  /** rivers (3 verts across, vertex colours deep centre / pale edge) + lakes (fan) in ONE mesh */
  buildWaterMesh(o) {
    const deep = new THREE.Color(o.deep ?? 0x2f7aa6), shal = new THREE.Color(o.shallow ?? 0x7fc0d4), pos = [], col = [], idx = [];
    const vtx = (x, y, z, c) => { pos.push(x, y, z); col.push(c.r, c.g, c.b); return pos.length / 3 - 1; };
    for (const rv of this.rivers || []) {
      const p = rv.pts, n = p.length; if (n < 2) continue; let prev = -1;
      for (let i = 0; i < n; i++) {
        const a = p[Math.max(0, i - 1)], b = p[Math.min(n - 1, i + 1)], dx = b.x - a.x, dz = b.z - a.z, il = 1 / (Math.hypot(dx, dz) || 1), nx = -dz * il, nz = dx * il, taper = Math.min(1, 0.45 + i / 5), r = p[i].r * 1.16 * taper, y = p[i].lv + 0.03;
        const l = vtx(p[i].x + nx * r, y, p[i].z + nz * r, shal), c = vtx(p[i].x, y, p[i].z, deep), rr = vtx(p[i].x - nx * r, y, p[i].z - nz * r, shal);
        if (prev >= 0) idx.push(prev, l, prev + 1, prev + 1, l, c, prev + 1, c, prev + 2, prev + 2, c, rr);
        prev = l;
      }
    }
    for (const lk of this.lakes || []) {
      const c0 = vtx(lk.x, lk.lv + 0.03, lk.z, deep), M = 40, ring = [];
      for (let i = 0; i < M; i++) { const th = (i / M) * TAU, r = lakeR(this, lk, th) * 1.04; ring.push(vtx(lk.x + Math.cos(th) * r, lk.lv + 0.03, lk.z + Math.sin(th) * r, shal)); }
      for (let i = 0; i < M; i++) idx.push(c0, ring[(i + 1) % M], ring[i]);
    }
    if (!idx.length) return null;
    // fix winding: all triangles must face up (+y); flip the ones that do not
    const P = pos; for (let t = 0; t < idx.length; t += 3) { const a = idx[t] * 3, b = idx[t + 1] * 3, c = idx[t + 2] * 3, ux = P[b] - P[a], uz = P[b + 2] - P[a + 2], vx = P[c] - P[a], vz = P[c + 2] - P[a + 2]; if (uz * vx - ux * vz < 0) { const q = idx[t + 1]; idx[t + 1] = idx[t + 2]; idx[t + 2] = q; } }
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(col, 3)); g.setIndex(idx); g.computeVertexNormals(); g.computeBoundingSphere();
    const m = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.16, metalness: 0, transparent: true, opacity: o.alpha ?? 0.9, envMapIntensity: 1.3, depthWrite: false });
    const mesh = new THREE.Mesh(g, m); mesh.renderOrder = 3; mesh.name = 'rivers'; return mesh;
  }

  buildBridgeMesh(G) {
    const B = this.bridges || []; if (!B.length) return null; const m = new Model(), g = new Geo(m); g.ao = 0.3;
    const cols = G.bridgeCols || {}, CONC = cols.road ?? 0xb7b8b2, DECK = cols.deck ?? 0x5c5e64, STEEL = cols.rail ?? 0x6b747e, PIER = cols.pier ?? 0xa0a29c;
    for (const b of B) {
      g.push(b.x, 0, b.z, b.yaw);
      const wd = b.rail ? 3.0 : [0, 2.6, 3.4, 4.6][b.cls] || 3.4, y = b.y, L = b.len;
      g.box(0, y - 0.55, 0, wd + 0.9, 0.5, L, CONC, { ao: 0.2 });
      g.box(0, y - 0.07, 0, wd, 0.07, L, DECK, { ao: 0.1 });
      for (const s of [-1, 1]) g.box(s * (wd / 2 + 0.3), y - 0.05, 0, 0.18, b.rail ? 1.0 : 0.5, L, b.rail ? STEEL : CONC, { ao: 0.2 });
      const np = Math.max(0, Math.floor(L / 14)); for (let i = 1; i <= np; i++) { const z0 = -L / 2 + (L * i) / (np + 1); g.box(0, y - 3.4, z0, wd * 0.8, 2.9, 0.9, PIER, { ao: 0.4 }); }
      g.pop();
    }
    const geo = m.geometry(), mat = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.9, metalness: 0, envMapIntensity: 0.4 }), mesh = new THREE.Mesh(geo, mat); mesh.castShadow = false; mesh.receiveShadow = true; mesh.name = 'bridges'; return mesh;
  }

  /** wires between consecutive pylons: 3 catenary wires (sag 4 % of the span) as one LineSegments */
  buildWires(o) {
    const L = this.plines || []; if (!L.length) return null; const S = this.pylonS ?? 1, H = (this.pylonH ?? 1.4) * S, pos = [], SEG = 4;
    const att = [[-0.33 * H, 0.6 * H], [0.33 * H, 0.6 * H], [0, 0.78 * H]];
    for (const pl of L) {
      const p = pl.pts; for (let i = 0; i + 1 < p.length; i++) {
        const a = p[i], b = p[i + 1], ya = this.heightAt(a.x, a.z), yb = this.heightAt(b.x, b.z), span = Math.hypot(b.x - a.x, b.z - a.z), sag = 0.04 * span;
        const ca = Math.cos(a.yaw), sa = Math.sin(a.yaw), cb = Math.cos(b.yaw), sb = Math.sin(b.yaw);
        for (const [ox, oy] of att) {
          let px = a.x + ox * ca, pz = a.z - ox * sa, py = ya + oy;
          for (let s = 1; s <= SEG; s++) { const t = s / SEG, qx = a.x + (b.x - a.x) * t + ox * (ca + (cb - ca) * t), qz = a.z + (b.z - a.z) * t - ox * (sa + (sb - sa) * t), qy = ya + oy + (yb + oy - (ya + oy)) * t - sag * 4 * t * (1 - t); pos.push(px, py, pz, qx, qy, qz); px = qx; py = qy; pz = qz; }
        }
      }
    }
    if (!pos.length) return null; const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); g.computeBoundingSphere();
    const mesh = new THREE.LineSegments(g, new THREE.LineBasicMaterial({ color: o.col ?? 0x2b2f35 })); mesh.name = 'wires'; mesh.frustumCulled = true; return mesh;
  }
}

// ------------------------------------------------------------------ shared drift types
const STEP = (e, dt, ents, d, onBridge) => {
  const pts = d.pts, n = pts.length; if (!n) return; const sp = d.spd ?? e.spd; let i = e.lp; if (i === undefined) { i = 0; let bd = 1e18; for (let q = 0; q < n; q++) { const ex = pts[q].x - e.x, ez = pts[q].z - e.z, dq = ex * ex + ez * ez; if (dq < bd) { bd = dq; i = q; } } } if (i >= n) i = 0;
  const p = pts[i], dx = p.x - e.x, dz = p.z - e.z, dd = Math.hypot(dx, dz);
  if (dd < Math.max(2, sp * dt * 1.5)) { i++; if (i >= n) i = 0; e.lp = i; } else { e.lp = i; e.x += (dx / dd) * sp * dt; e.z += (dz / dd) * sp * dt; let da = Math.atan2(dx, dz) - e.yaw; da = Math.atan2(Math.sin(da), Math.cos(da)); e.yaw += da * Math.min(1, 3 * dt); }
  const w = ents.world, g = w.heightAt(e.x, e.z), dk = onBridge && w.deckAt ? w.deckAt(e.x, e.z) : -1e9; e.y = Math.max(g > 0 ? g : 0, dk) + (d.h ?? 0);
};
const GUN = (e, dt, ctx, d) => {
  if (!ctx || !ctx.monsters || !ctx.fire) return; d.cool = (d.cool === undefined ? d.rate * (0.3 + 0.7 * fr(e.phase || 0.5)) : d.cool) - dt; if (d.cool > 0) return;
  let best = null, bd = 1e18; for (const m of ctx.monsters) { if (!m.alive || m.R < (d.minR ?? 2.4)) continue; const dx = m.x - e.x, dz = m.z - e.z, q = dx * dx + dz * dz, rg = (d.range ?? 40) + (d.rangeK ?? 8) * m.R; if (q < rg * rg && q < bd) { bd = q; best = m; } }
  if (!best) { d.cool = 0.5; return; }
  d.cool = d.rate * (0.8 + 0.4 * fr((e.phase || 0.5) * 7.3)); ctx.fire(d.shot || 'missile', { x: e.x, y: e.y + (d.muzzle ?? e.size * 0.6), z: e.z }, best, e);
};
/** path along a road / rail that rides bridge decks: { type:'lane', pts, spd, h? } */
DRIFT.lane = (e, dt, ctx, ents) => STEP(e, dt, ents, e.dr, true);
/** static gun: { type:'turret', shot:'missile'|'shell', rate, range, rangeK, minR, muzzle } */
DRIFT.turret = (e, dt, ctx, ents) => { const w = ents.world; e.y = Math.max(w.heightAt(e.x, e.z), 0) + (e.dr.h ?? 0); GUN(e, dt, ctx, e.dr); };
/** convoy: lane + gun */
DRIFT.gunlane = (e, dt, ctx, ents) => { STEP(e, dt, ents, e.dr, true); GUN(e, dt, ctx, e.dr); };
/** a storm: drifts like 'wander' but its swirl keeps turning: { type:'swirl', home, rad, spd, spin } */
DRIFT.swirl = (e, dt, ctx, ents) => { e.sy = (e.sy || 0) + (e.dr.spin ?? 0.5) * dt; DRIFT.wander(e, dt, ctx, ents); e.yaw = e.sy; };
/** ship that roams and shoots: wander + gun */
DRIFT.wgun = (e, dt, ctx, ents) => { DRIFT.wander(e, dt, ctx, ents); GUN(e, dt, ctx, e.dr); };
