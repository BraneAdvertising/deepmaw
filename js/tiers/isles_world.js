// IslesWorld: a sea whose only land is islands placed at a scale (js/tiers/mini.js). No height grid and no terrain mesh of its own: heights come from the islands.
// The sea shader gets one coarse depth texture for the whole sea plus a fine depth layer for the ISL_MAX islands nearest to the hero (World.setIslands / setSea).
// Every sea world is the previous world seen from higher up: `unit` is the length of one city metre in this world's units.
import * as THREE from 'three';
import { TierWorld } from '../tierworld.js';
import { ISL_MAX } from '../world.js';
import { LAYER, killIsland } from './mini.js';
import { LO } from '../model_fx.js';
import { SPU } from './spacemat.js';
import { smoothstep } from '../util.js';
import { guestTop } from '../farsea.js';   /* OPEN SEA */
import { SkyDeck } from './skydeck.js';   /* ---- HIGH AIR ---- clouds, the sea from above, city lights */
import { bathyGen, bathyAt, bathyRedo } from './bathy.js';   /* ---- DEEP SEA ---- */

const _air = new THREE.Color(), _hi = new THREE.Color();
export class IslesWorld extends TierWorld {
  constructor(seed, def, opts = {}) {
    super(seed, def, opts);
    this.unit = opts.unit ?? def.rStart / 120;
    // the open sea's floor is the same number of LIVE units in every sea (the monster is 1.4 to 30 of them in each): a floor that shrank with the world's own unit
    // turned the widest sea into a pale shallow once the monster outgrew it
    this.uBase = this.unit; this.uRef = 30 * this.unit; this.allReach = true; this.isles = []; this.sea0 = -55 * this.unit; this.deep = -350; this.hg = null; this.R0 = this.limit; this.depthN = opts.depthN || 2048;
    this.isleGroup = new THREE.Group(); this.slots = new Array(ISL_MAX).fill(null); this.layT = 0; this.fine = null;
  }
  *buildHeightsGen() { /* no grid */ }
  // islands are looked up through a coarse grid (cells outside the grid clamp to its edge on both sides, so nothing is missed): heightAt is called for every drifting thing each frame
  buildGrid() {
    const G = (this.gN = 64), L = this.isles; let E = this.limit || 1; for (const o of L) E = Math.max(E, Math.abs(o.cx) + o.ext, Math.abs(o.cz) + o.ext);
    this.gE = E; this.gK = G / (2 * E); const g = (this.grid = new Array(G * G).fill(null)), ix = (v) => { const i = ((v + E) * this.gK) | 0; return i < 0 ? 0 : i >= G ? G - 1 : i; };
    for (const o of L) { if (o.dead) continue; const i0 = ix(o.cx - o.ext), i1 = ix(o.cx + o.ext), j0 = ix(o.cz - o.ext), j1 = ix(o.cz + o.ext); for (let j = j0; j <= j1; j++) for (let i = i0; i <= i1; i++) (g[j * G + i] || (g[j * G + i] = [])).push(o); }
    this.gDirty = false;
  }
  heightAt(x, z) {
    if (this.gDirty !== false) this.buildGrid();
    const G = this.gN, E = this.gE, K = this.gK; let i = ((x + E) * K) | 0, j = ((z + E) * K) | 0; if (i < 0) i = 0; else if (i >= G) i = G - 1; if (j < 0) j = 0; else if (j >= G) j = G - 1;
    const L = this.grid[j * G + i]; let h = this.bathy ? bathyAt(this.bathy, x, z) : this.sea0; if (this.near && this.bathy) h = this.nearMix(x, z, h);   /* ---- DEEP SEA ---- the floor between the islands (js/tiers/bathy.js) */ if (L) for (let n = 0; n < L.length; n++) { const o = L[n]; if (o.dead) continue; const t = o.h(x, z); if (t > h) h = t; }
    return h;
  }
  /** SPEED: the land at (x, z), 0 on the sea: heightAt without the floor (the floor is never above 0) */
  landTop(x, z) {
    if (this.gDirty !== false) this.buildGrid(); const G = this.gN, E = this.gE, K = this.gK; let i = ((x + E) * K) | 0, j = ((z + E) * K) | 0; if (i < 0) i = 0; else if (i >= G) i = G - 1; if (j < 0) j = 0; else if (j >= G) j = G - 1;
    const L = this.grid[j * G + i]; let h = 0; if (L) for (let n = 0; n < L.length; n++) { const o = L[n]; if (o.dead) continue; const t = o.h(x, z); if (t > h) h = t; } return h;
  }
  /** SPEED: is the water at (x, z) deeper than d? The islands first; the floor from the stored map where that is far deeper than asked, worked out only where it is close */
  isSea(x, z, d) {
    if (this.gDirty !== false) this.buildGrid(); const G = this.gN, E = this.gE, K = this.gK; let i = ((x + E) * K) | 0, j = ((z + E) * K) | 0; if (i < 0) i = 0; else if (i >= G) i = G - 1; if (j < 0) j = 0; else if (j >= G) j = G - 1;
    const L = this.grid[j * G + i]; if (L) for (let n = 0; n < L.length; n++) { const o = L[n]; if (!o.dead && o.h(x, z) >= -d) return false; }
    if (!this.bathy) return this.sea0 < -d; const b = bathyAt(this.bathy, x, z); return !this.near || b < -4 * d - 150 * this.unit ? b < -d : this.nearMix(x, z, b) < -d;
  }
  /** OPEN SEA: round the home island the floor is the city world's own (js/farsea.js), so nothing under a swimmer moves when the city becomes an island of this sea; it runs
   *  into this world's floor b between 4.6 and 7 km out. The other islands stand on steep flanks there, as they do on the city's horizon (guestTop) */
  nearMix(x, z, b) {
    const N = this.near; if (N.isl.dead) return b; const K = N.K, mx = x / K, mz = z / K, r2 = mx * mx + mz * mz; if (r2 > 49e6) return b;
    if (N.n !== this.isles.length) { N.n = this.isles.length; N.G = this.isles.filter((o) => !o.home && Math.hypot(o.cx, o.cz) - o.rad < 9600 * K).map((o) => ({ o, cx: o.cx / K, cz: o.cz / K, rad: o.rad / K, R: o.rad / K + 2600, get up() { return o.dead ? 0 : 1; }, h: () => -1e9 })); }
    const h = guestTop(N.G, mx, mz, N.far.at(mx, mz)) * K; if (r2 < 21.16e6) return h; const t = (Math.sqrt(r2) - 4600) / 2400; return h + (b - h) * t * t * (3 - 2 * t);
  }
  rawHeight(x, z) { return this.heightAt(x, z); }
  slopeAt(x, z) { const e = 8 * this.unit; return Math.hypot(this.heightAt(x + e, z) - this.heightAt(x - e, z), this.heightAt(x, z + e) - this.heightAt(x, z - e)) / (2 * e); }
  coastR() { return this.limit; }
  inlandDist(x, z) { return this.heightAt(x, z) > 0.3 * this.unit ? 1 : -1; }
  isLand(x, z) { return this.heightAt(x, z) > 0.3 * this.unit; }
  *buildTerrainGen() { this.terrainMeshes = []; this.terrainTiles = []; }
  *paintMacro() { /* no macro texture */ }
  *buildWaterGen(group) { this.noDepth = true; yield* super.buildWaterGen(group); group.add(this.isleGroup); this.deck = new SkyDeck(this, yield* SkyDeck.sheet()); }

  /** ---- DEEP SEA ---- generator: the sea floor (open sea, trenches, every island's cone), once every island is placed. sea0 stays the depth the footprint wading rule
   *  (water_fx.js wadeFloor) treats as 'fully in the sea'. */
  *buildBathy(mobile) { this.bathy = null; const B = yield* bathyGen(this, mobile ? 192 : 320); this.bathy = B; this.maxDepth = B.deepest; }
  deepest() { return this.maxDepth || -this.sea0; }
  addIsle(isl) { isl.slot = -1; this.gDirty = true; this.isles.push(isl); if (isl.group) this.isleGroup.add(isl.group); if (this.skirtOn) this.skirt(isl, true, this.skirtMat); return isl; }
  /** ---- DEEP SEA ---- the islands' flanks under their shelves (mini.js skirtOf) and the sea beds of copied islands: drawn only while the camera is under the water
   *  (from above they would darken the sea round every shore). Called by the dive view (js/swim.js UnderView) when the camera crosses the surface.
   *  mat: the material the sea beds and flanks are drawn with meanwhile (the sea-life floor patch's, js/sealife.js: lit by their own depth and fogged like the bed round them) */
  skirts(on, mat = null) { on = !!on; if (on === !!this.skirtOn && mat === this.skirtMat) return; this.skirtOn = on; this.skirtMat = mat; for (const o of this.isles) this.skirt(o, on, mat); }
  skirt(o, on, mat) { const m = o.under; if (!m || !m.geometry) return; const n = m.geometry.userData.nU; if (n !== undefined) m.geometry.setDrawRange(0, on ? Infinity : n); if (o.underDive) m.visible = on; if (!m.userData.mat0) m.userData.mat0 = m.material; m.material = on && mat && m.geometry.attributes.aFx ? mat : m.userData.mat0; for (const q of [o.land, m]) { const g = q && q.geometry, b = g && g.attributes.colorB; if (!b || !!g.userData.wet === on) continue; g.userData.wet = on; g.setAttribute('colorB', g.attributes.color); g.setAttribute('color', b); } }   /* from under the water the shallow sea bed is drawn in the sand colours of the floor (mini.js skirtOf) */
  /** after every island is placed: the layer texture (filled by updateLayers) and the coarse depth texture of the whole sea */
  /** generator (SLICES): the depth textures, a few islands a step */
  *finishIsles() {
    const L = LAYER, data = (this.layerData = new Uint16Array(L * L * ISL_MAX)); data.fill(THREE.DataUtils.toHalfFloat(-60)); yield;
    const tex = (this.islTex = new THREE.DataArrayTexture(data, L, L, ISL_MAX)); tex.format = THREE.RedFormat; tex.type = THREE.HalfFloatType; tex.minFilter = tex.magFilter = THREE.LinearFilter; tex.wrapS = tex.wrapT = THREE.ClampToEdgeWrapping; tex.needsUpdate = true;
    const N = this.depthN, E = (this.depthE = this.E + 10), d = (this.depthData = new Uint16Array(N * N)), sea = THREE.DataUtils.toHalfFloat(this.deep); d.fill(sea); yield; let n = 0;
    for (const o of this.isles) if (!o.fine && !o.hold) { this.stampDepth(o, false); if ((++n & 7) === 0) yield; }   /* hold: no shore in the sea until it rises (seas.js HOLD) */
    const dt = (this.depthTex = new THREE.DataTexture(d, N, N, THREE.RedFormat, THREE.HalfFloatType)); dt.magFilter = dt.minFilter = THREE.LinearFilter; dt.wrapS = dt.wrapT = THREE.ClampToEdgeWrapping; dt.needsUpdate = true;
    yield; this.setSea(dt, E, 1); this.updateLayers(0, 0, true); yield; this.pushBathy();
  }
  /** ---- DEEP SEA ---- the floor grid as a texture for the sea shader (world.js uBathy: the water keeps darkening with real depth, km down) */
  pushBathy() {
    const B = this.bathy, W = this.waterMat; if (!B || !W || !W.uniforms.uBathy) return; const G = B.G, d = (this.bathyData = new Uint16Array(G * G)); for (let k = 0; k < d.length; k++) d[k] = THREE.DataUtils.toHalfFloat(B.g[k]);
    const t = (this.bathyTex = new THREE.DataTexture(d, G, G, THREE.RedFormat, THREE.HalfFloatType)); t.magFilter = t.minFilter = THREE.LinearFilter; t.wrapS = t.wrapT = THREE.ClampToEdgeWrapping; t.needsUpdate = true;
    W.uniforms.uBathy.value = t; W.uniforms.uBathyA.value.set(B.E * (G / (G - 1)), 1, 1); this.bathyV = (this.bathyV | 0) + 1;
  }
  /** ---- DEEP SEA ---- an eaten island's cone leaves the sea floor, a few rows a frame (bathy.js bathyRedo) */
  bathyStep() {
    const J = this.bathyJobs; if (!J || !J.length) return; const t0 = performance.now();
    while (J.length && performance.now() - t0 < 2.5) { const r = J[0].next(); if (!r.done) continue; J.shift(); const b = r.value, B = this.bathy; if (!b || !B) continue; this.maxDepth = B.deepest; this.bathyV = (this.bathyV | 0) + 1;
      const d = this.bathyData; if (d && this.bathyTex) { for (let j = b.j0; j <= b.j1; j++) for (let i = b.i0; i <= b.i1; i++) d[j * B.G + i] = THREE.DataUtils.toHalfFloat(B.g[j * B.G + i]); this.bathyTex.needsUpdate = true; } }
  }
  stampDepth(o, clear) { this.stampInto(this, o, clear, 1); const I = this.inner; if (I && Math.abs(o.cx) - o.ext < I.depthE && Math.abs(o.cz) - o.ext < I.depthE) { this.stampInto(I, o, clear, I.vs); I.tex.needsUpdate = true; } }
  stampInto(T, o, clear, vs) {
    const N = T.depthN, E = T.depthE, d = T.depthData, deep = this.deep / vs, sea = THREE.DataUtils.toHalfFloat(deep), tx = (v) => Math.round(((v + E) / (2 * E)) * (N - 1));
    const i0 = Math.max(0, tx(o.cx - o.ext)), i1 = Math.min(N - 1, tx(o.cx + o.ext)), j0 = Math.max(0, tx(o.cz - o.ext)), j1 = Math.min(N - 1, tx(o.cz + o.ext));
    for (let j = j0; j <= j1; j++) { const z = -E + (j / (N - 1)) * 2 * E; for (let i = i0; i <= i1; i++) { if (clear) { d[j * N + i] = sea; continue; } const h = o.hw(-E + (i / (N - 1)) * 2 * E, z) / vs; if (h > deep) d[j * N + i] = THREE.DataUtils.toHalfFloat(Math.max(h, THREE.DataUtils.fromHalfFloat(d[j * N + i]))); } }
  }
  /** the sea this one grew out of keeps its own (finer) depth texture for the islands that came along: `from` is that world, K the scale between the two */
  adoptInner(from, K) { if (!from.depthTex || !this.waterMat) return; this.inner = { tex: from.depthTex, depthData: from.depthData, depthN: from.depthN, depthE: from.depthE * K, vs: K }; this.setSea(from.depthTex, from.depthE, K, 3); }
  /** the fine depth layers follow the hero: the ISL_MAX nearest islands (by distance to their shore). Called a few times a second; uploads only the layers that changed. */
  updateLayers(px, pz, force) {
    if (!this.islTex) return false; const cand = [];
    for (const o of this.isles) { if (o.dead || o.fine || !o.depth) continue; o._d = Math.hypot(o.cx - px, o.cz - pz) - o.rad; cand.push(o); }
    cand.sort((a, b) => a._d - b._d); const want = cand.slice(0, ISL_MAX), S = this.slots; let ch = !!force;
    for (let i = 0; i < ISL_MAX; i++) { const o = S[i]; if (o && (o.dead || o.fine || !want.includes(o))) { o.slot = -1; S[i] = null; ch = true; } }
    const L = LAYER, tex = this.islTex;
    for (const o of want) {
      if (o.slot >= 0) continue; const i = S.indexOf(null); if (i < 0) break; S[i] = o; o.slot = i; this.layerData.set(o.depth, i * L * L); ch = true;
      if (tex.addLayerUpdate) tex.addLayerUpdate(i); tex.needsUpdate = true;
    }
    if (ch) this.pushIslands(); return ch;
  }
  slotList() { return this.slots.map((o) => (o ? { cx: o.cx, cz: o.cz, rot: o.rot, k: o.k, E: o.E, on: !o.dead } : { cx: 0, cz: 0, rot: 0, k: 1, E: 1, on: false })); }
  /** write the layer uniforms into a water material: this world's own, or (f = 1 / K) the smaller world's that shows these islands on its horizon before it grows into this one */
  pushIslands(target = this, f = 1) { if (target.waterMat) target.setIslands(this.islTex, this.slotList(), f); }
  /** the island the hero grew up on keeps the city world's own depth texture (finer than a layer) */
  adoptFine(isl, tex, ext) { const U = this.waterMat.uniforms; this.fine = { isl, tex }; isl.fine = true; U.uDepthTex.value = tex; U.uExt.value = ext * isl.k; U.uDepthK.value = isl.k; }
  dropFine() { const f = this.fine; if (!f) return; this.fine = null; f.isl.fine = false; const U = this.waterMat.uniforms; U.uExt.value = 0; if (!f.isl.dead && this.depthData) { this.stampDepth(f.isl, false); this.depthTex.needsUpdate = true; } }
  /** islands whose shore is beyond the fog are not drawn */
  cullIsles(px, pz, fogFar, R = 0) {
    const arm = 4 * R, sl = this.deck ? 0.019 * this.deck.alt : 0;   /* SPEED: the thin air of the heights shows four times as many islands: the ones that are a sliver of a few pixels are left out */
    for (const o of this.isles) {
      if (o.dead || !o.group) continue; const d = Math.hypot(o.cx - px, o.cz - pz) - o.rad; o.group.visible = !o.hold && d - o.rad * 0.3 < fogFar && o.rad > d * sl * (o.group.visible ? 0.9 : 1); if (!o.group.visible) continue;   /* hold: see seas.js HOLD */
      if (o.bldLo || o.detail || o.decor) this.lodIsle(o, Math.max(0, d) + arm);   /* phones: an island without a city drops its trees with the same distance as a city does (they are under a pixel by then) */
      if (o.kids) for (const t of o.kids) if (!t.dead) this.lodIsle(t, Math.max(0, Math.hypot(t.wx - px, t.wz - pz) - t.rad) + arm);
    }
  }
  /** a city by its size on screen: 0 the real thing (full shells, trees, the retained city's own meshes), 1 one box per building, 2 only its ground */
  lodIsle(o, d) {
    if (o.home && !o.detail) return;   // the island the hero still lives on (its real meshes arrive at the swap)
    if (!LO && o.decor) { const near = d < 5600 * this.unit; if (o.trees !== near) { o.trees = near; for (const m of o.decor) m.visible = near; } if (!o.bldLo && !o.detail) return; }   /* SPEED: a tree is a pixel and a half at 5.6 km; the ground under it is painted as forest. A stage of a dozen towns drew 4 million triangles of them, twice with the shadows */
    const l = d < (LO ? 6 : 14) * o.rad ? 0 : d < 240 * o.rad ? 1 : 2; if (o.lod === l) return; o.lod = l;   /* phones: the full shells and the trees go at 6 island radii (a building is ~3 px there) */
    if (o.bldSh) o.bldSh.visible = l === 0;
    if (o.bld) o.bld.visible = l === 0; if (o.detail) o.detail.visible = l === 0; if (o.bldLo) o.bldLo.visible = l === 1; if (o.ground) o.ground.visible = l < 2;
    if (o.decor) for (const m of o.decor) m.visible = l === 0 && (LO || o.trees !== false);
  }
  update(dt, time, camera, focus, focusR, quality = 1) {
    super.update(dt, time, camera, focus, focusR, quality); if (this.deck) { SPU.uTime.value = time; if (!this.airWx) this.airK = (1 - 0.7 * this.deck.alt) * (1 - smoothstep(0.02, 0.09, this.deck.dip || 0));   /* the haze pass (js/air_glsl.js) thinks of a flat world with air up to the monster's head: from orbit it drew a bright bar across space at eye level */
      this.deck.update(Math.min(0.1, dt || 0), focus.x, focus.z, focusR || 1, this.mons, camera); }
    this.bathyStep(); this.layT -= dt; if (this.layT <= 0) { this.layT = 0.4; this.updateLayers(focus.x, focus.z); this.cullIsles(focus.x, focus.z, this.fogFar || 1e9, focusR || 0); }
  }
  /** ---- HIGH AIR ---- every town of this sea and of the smaller one that comes along, for the lights at night. extra: more of them (the metropolis instances of the third sea) */
  townLights(extra = []) {
    if (!this.deck) return; const L = extra;
    for (const o of this.isles) {
      if (o.src) { const r = o, s = o.src, live = () => this.attached && !r.dead; for (const t of s.kids || []) if (!t.dead) { const K = r.k / s.k; L.push({ x: t.wx * K, z: t.wz * K, y: Math.max(0, s.h(t.wx, t.wz)) * K, r: t.rad * K * 0.95, on: () => live() && !t.dead }); } if (s.clone || (s.blds && s.blds.length)) L.push({ x: r.cx, z: r.cz, y: 4 * r.k, r: r.rad * 0.62, on: live }); continue; }
      for (const t of o.kids || []) L.push({ x: t.wx, z: t.wz, y: Math.max(0, o.h(t.wx, t.wz)), r: t.rad * 0.95, on: () => !t.dead && !o.dead });
      if (o.clone || (o.blds && o.blds.length)) L.push({ x: o.cx, z: o.cz, y: 4 * o.k, r: o.rad * 0.62, on: () => !o.dead && !o.hold });
    }
    this.deck.buildLights(L);
  }
  /** an island leaves the world (grabbed whole): no height and no shoreline from now on; its meshes live on until dropIsle (they fly into the mouth) */
  takeIsle(isl) {
    if (isl.dead) return; if (this.fine && this.fine.isl === isl) { this.fine = null; isl.fine = false; this.waterMat.uniforms.uExt.value = 0; }
    isl.dead = true; if (this.bathy) (this.bathyJobs || (this.bathyJobs = [])).push(bathyRedo(this, this.bathy, isl));   /* ---- DEEP SEA ---- its cone goes too */
    if (this.depthData) { this.stampDepth(isl, true); for (const o of this.isles) if (!o.dead && !o.fine && o !== isl && Math.hypot(o.cx - isl.cx, o.cz - isl.cz) < o.ext + isl.ext) this.stampDepth(o, false); this.depthTex.needsUpdate = true; }
    this.updateLayers(isl.cx, isl.cz, true);
  }
  dropIsle(isl) { this.takeIsle(isl); killIsland(isl); }
  /** the air thins with height: haze from the ground up to a few km, hardly any from orbit (deck.alt: 0 .. 1, a function of the monster's real size) */
  setFog(density) {
    const D = this.deck, a = D ? D.alt : 0, k = 1 - 0.5 * a, d = density * (this.fogK ?? 1) * k; this.scene.fog.density = d; const U = this.waterMat.uniforms; U.uFogDen.value = d; this.fogFar = 2.4 / (density * k);
    if (D && this.attached && Math.abs(a - (this.airA ?? 0)) > 0.004) { this.airA = a; const m = this.mood, night = this.moodKey === 'night'; _air.set(m.fog); _hi.set(night ? 0x0a1c40 : this.moodKey === 'sunset' ? 0xc07a6a : 0x7fb2e6); _air.lerp(_hi, a * 0.75); this.scene.fog.color.copy(_air); U.uFogCol.value.copy(_air); }
  }
  textures() { const a = []; if (this.islTex) a.push(this.islTex); if (this.depthTex) a.push(this.depthTex); if (this.bathyTex) a.push(this.bathyTex); if (this.inner) a.push(this.inner.tex); if (this.mats) { const m = this.mats; for (const t of [m.atlas.map, m.atlas.emissive, m.atlas.orm, m.ground.map, m.terrain.map]) if (t) a.push(t); } return a; }
}
