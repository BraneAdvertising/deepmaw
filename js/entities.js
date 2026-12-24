import * as THREE from 'three';
import { KINDS, KIND_LIST, initKinds } from './kinds.js';
import { clamp, lerp, damp, dampAngle, angDiff, RNG, TAU } from './util.js';
import { BEND, bendable } from './bend.js';
import { PLAT, SEA } from './world.js';
import { PROP_ORDER, CAST } from './shadowproxy.js';
import { PITCH, HALF } from './city.js';
import { furnishFloor } from './interior.js';
import { Building, CELL, FH, SEC } from './building.js';
import * as RX from './reactions.js'; // SOCIAL: size-aware civilian / animal / military reactions
import { Traffic } from './traffic.js'; // ---- CARS ----
import { propFx, plantDepth, windTick, warmPlantDepth } from './model_fx.js'; // ---- P1:models ----

import { landLying } from './combat_world.js';   // ---- P1:combat ----
import { smash, wreckTick } from './wreckage.js'; import { StreetLife } from './streetlife.js';   // ---- CITY LIFE ----
import { grabTick } from './eatfx.js';   // ---- EAT FX ---- grab -> mouth -> gulp
const HS = 16; // hash cell size
const _m = new THREE.Matrix4(), _q = new THREE.Quaternion(), _e = new THREE.Euler(), _p = new THREE.Vector3(), _s = new THREE.Vector3(), _c = new THREE.Color();
const _q2 = new THREE.Quaternion(), _ax = new THREE.Vector3();   // ---- P1:combat ---- knock-over tilt
const _vm = new THREE.Matrix4(), _pm = new THREE.Matrix4(), _fr = new THREE.Frustum();

const _bp = { x: 0, y: 0, z: 0 };
const litC = (c, e) => { if (e.lit) c.r += 2 * e.lit; if (e.dent) c.b += 2 * e.dent; if (e.pose) c.g += 2 * e.pose; /* CITY LIFE: 1 .. 3 crumpled, 4 .. 7 bent (model_fx.js) */ return c; };
/* CITY LIFE: no two cars leave the factory in one colour: a few steps of brightness and warmth, which also seeds each vehicle's dirt, dents and livery in the shader */
const jit = (t, id) => { const h = Math.imul(id * 2654435761 >>> 0, 1597334677) >>> 0, a = (h & 15) - 8, b = ((h >>> 5) & 7) - 4, q = (v, d) => Math.max(0, Math.min(254, v + d)); return (q((t >> 16) & 255, a + b) << 16) | (q((t >> 8) & 255, a) << 8) | q(t & 255, a - b); };   /* ---- NIGHT ---- the room-lit flag rides in the instance colour's red (see model_fx.js COLOR_VERT) */
/* CITY LIFE: kinds whose shadow is moved like themselves: plants in the wind, crumpled cars, bent poles */
/* the shadow pass draws the first userData.ns instances of a batch, the picture all of them */
function SC_ON() { const u = this.userData; u.n0 = this.count; if (u.ns !== undefined) this.count = Math.min(u.ns, this.count); } function SC_OFF() { this.count = this.userData.n0; }
const mv = (M, C, a, b) => { const o = a * 16, q = b * 16; for (let j = 0; j < 16; j++) M[q + j] = M[o + j]; const o3 = a * 3, q3 = b * 3; C[q3] = C[o3]; C[q3 + 1] = C[o3 + 1]; C[q3 + 2] = C[o3 + 2]; };
const SLOW = { walker: 1, animal: 1, crab: 1, fish: 1, jelly: 1, drift: 1 };
const ownShadow = (k) => !!(k.geo.userData.leafy || k.cat === 'vehicle' || k === KINDS.lamp || k === KINDS.trafficlight || k === KINDS.powerpole || k === KINDS.antenna);
export class Entities {
  constructor(group, world, city, fx) {
    initKinds(); this.group = group; CAST.group = this.castOnly = new THREE.Group(); this.castOnly.visible = false; this.castOnly.name = 'castOnly'; this.group.add(this.castOnly); this.world = world; this.city = city; this.fx = fx;
    this.hash = new Map(); this.dyn = []; this.absorbing = []; this.count = 0; this.nextId = 1; this.t = 0; this.rng = new RNG(world.seed + 99); this.frame = 0;
    this.propMat = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.75, metalness: 0.05, envMapIntensity: 0.6 });
    propFx(this.propMat); // ---- P1:models ----
    { const w = warmPlantDepth(); if (w) group.add(w); }   /* ---- SURFACES ---- the trees' shadow program is compiled with the world */
    this.glowMat = new THREE.MeshBasicMaterial({ vertexColors: true });
    // the things of a sea world stand on its map: they go round the globe with it (bend.js)
    if (world && world.isles) { bendable(this.propMat); bendable(this.glowMat); this.bent = true; }
    this.activeB = new Set(); this.capHint = {}; this.massTotal = 0; this.cats = {}; this.totalByKind = {};
    this.projectiles = [];
    // visible-set mode (mobile): the per-kind master InstancedMesh stays a CPU-side store (not in the scene); cull() copies only the instances
    // that are inside the frustum, closer than the fog distance and large enough on screen into a small per-kind "view" InstancedMesh each frame.
    this.view = false; this.entShadow = true; this.lodK = city && city.cfg && city.cfg.rich ? 0.62 : 1; this.nearMax = city && city.cfg && city.cfg.rich ? 1e9 : 16; this.nearCut = 1e9; this.nearD = new Float32Array(17); /* people drawn with the full figure at once: the nearest ones (medium; no limit on the high levels, phones have the plain figure anyway) */ /* CITY LIFE: how early the plain models take over (high levels: later) */ this.cullStats = { total: 0, shown: 0, kinds: 0 };
    this.game = null; this.traffic = new Traffic(this); // ---- CARS ---- traffic simulation (js/traffic.js); game is set by Game.build so it can reach audio / hud
    this.life = new StreetLife(this, world, city);   /* CITY LIFE: contact shadows, grass, pigeons, steam */
    // ---- CITY ---- lazy interiors: buildings whose upper sections were just opened (see Building.dirtySec) wait here to get their floors furnished within a frame or two
    this.needFurn = new Set(); this.furnMinR = 0;
  }
  /** Building.hooks is module-level state: only the LIVE Entities may own it (a pregen builds a second Entities while the old tier is live and must not hijack the live city's lazy-interior hooks) */
  bindHooks() { const H = Building.hooks; H.owner = this; H.expose = (b) => { if (b.activeFloors > 0) this.needFurn.add(b); }; H.beforeEat = (b, y0, y1) => this.furnishBeforeEat(b, y0, y1); }
  // ---------- batches ----------
  batch(k) {
    if (k.batch) return k.batch;
    const cap = this.capHint[k.name] ? Math.ceil(this.capHint[k.name] * 1.2 + 64) : (k.group === 'person' ? 900 : k.name === 'rubble' ? 1500 : 4000);
    const mesh = new THREE.InstancedMesh(k.geo, k.mat || (k.glow ? this.glowMat : this.propMat), cap); /* SEALIFE: k.mat, a kind's own material (js/sealife.js) */ mesh.count = 0; mesh.frustumCulled = false;
    mesh.instanceMatrix.setUsage(THREE.DynamicDrawUsage); mesh.setColorAt(0, _c.set(0xffffff)); mesh.instanceColor.setUsage(THREE.DynamicDrawUsage);
    mesh.castShadow = k.size >= 2.2 && !k.furn && !k.mat; if (ownShadow(k)) mesh.customDepthMaterial = plantDepth(); /* SURFACES */ mesh.receiveShadow = true; if (!this.view) this.group.add(mesh);
    if (k.cullR === undefined) { const g = k.geo; if (!g.boundingSphere) g.computeBoundingSphere(); k.cullR = g.boundingSphere.center.length() + g.boundingSphere.radius; }
    // rad / vis: per-slot cull radius (world units) and "was visible last frame" flag, kept in typed arrays so cull() never has to touch the entity objects of the ~90 % it rejects
    k.batch = { mesh, list: [], cap, dirty: false, cdirty: false, view: null, vcap: 0, viewF: null, fcap: 0, far: k.geoFar ? new Uint8Array(cap) : null, rad: new Float32Array(cap), vis: new Uint8Array(cap) }; return k.batch;
  }
  resetKinds() { for (const k of KIND_LIST) { if (k.batch) { this.group.remove(k.batch.mesh); k.batch.mesh.dispose(); this.dropTwin(k.batch); if (k.batch.view) { this.group.remove(k.batch.view); k.batch.view.dispose(); } this.dropFar(k.batch); k.batch = null; } } }
  // free the GPU buffers of every batch (called from Game.teardown); the CPU arrays go with the objects
  disposeAll() {
    if (Building.hooks.owner === this) { Building.hooks.owner = null; Building.hooks.expose = null; Building.hooks.beforeEat = null; } this.needFurn.clear();   // ---- CITY ----
    for (const k of KIND_LIST) { const b = k.batch; if (!b) continue; this.group.remove(b.mesh); b.mesh.dispose(); this.dropTwin(b); if (b.view) { this.group.remove(b.view); b.view.dispose(); b.view = null; } this.dropFar(b); }
    RX.dispose(this); // SOCIAL: phone-flash sprites
    this.traffic.dispose(); this.life.dispose(); // ---- CARS ----
  }
  // enable/disable visible-set mode at runtime; shadow=false: instanced entities do not cast shadows (the shadow pass only sees the camera-visible view set)
  setView(on, shadow = true) {
    on = !!on; this.entShadow = shadow;
    if (on !== this.view) {
      this.view = on;
      for (const k of KIND_LIST) {
        const b = k.batch; if (!b) continue;
        if (on) { this.group.remove(b.mesh); if (b.list.length) this.ensureView(b, k, b.list.length); }
        else { this.dropTwin(b); if (b.view) { this.group.remove(b.view); b.view.dispose(); b.view = null; b.vcap = 0; } this.dropFar(b); this.group.add(b.mesh); b.dirty = b.cdirty = true; }
      }
    }
    if (on) for (const k of KIND_LIST) { const b = k.batch; if (b && b.view) { const c = shadow && k.size >= 2.2 && !k.furn && !k.mat; b.view.castShadow = c && !b.twin; if (b.twin) b.twin.castShadow = c; if (b.viewF) b.viewF.castShadow = c; } }
  }
  /* CITY LIFE: the second visible set of a kind, drawn with its plain model (k.geoFar) where it is small on the screen */
  dropFar(b) { if (b.viewF) { this.group.remove(b.viewF); b.viewF.dispose(); b.viewF = null; b.fcap = 0; } }
  dropTwin(b) { if (b.twin) { this.castOnly.remove(b.twin); b.twin = null; } }
  ensureFar(b, k, need) {
    if (b.viewF && need <= b.fcap) return b.viewF; this.dropFar(b); const cap = Math.min(b.cap, Math.max(64, Math.ceil(need * 1.25) + 16)), v = new THREE.InstancedMesh(k.geoFar, this.propMat, cap); v.count = 0; v.frustumCulled = false; v.visible = false;
    v.instanceMatrix.setUsage(THREE.DynamicDrawUsage); v.setColorAt(0, _c.set(0xffffff)); v.instanceColor.setUsage(THREE.DynamicDrawUsage); v.castShadow = this.entShadow && k.size >= 2.2; if (ownShadow(k)) v.customDepthMaterial = plantDepth(); v.receiveShadow = true; v.renderOrder = PROP_ORDER; v.onBeforeShadow = SC_ON; v.onAfterShadow = SC_OFF; this.group.add(v); b.viewF = v; b.fcap = cap; return v;
  }
  ensureView(b, k, need) {
    if (b.view && need <= b.vcap) return b.view;
    const vcap = Math.min(b.cap, Math.max(64, Math.ceil(need * 1.25) + 16)), old = b.view;
    const v = new THREE.InstancedMesh(k.geo, k.mat || (k.glow ? this.glowMat : this.propMat), vcap); v.count = 0; v.frustumCulled = false; v.visible = false;
    v.instanceMatrix.setUsage(THREE.DynamicDrawUsage); v.setColorAt(0, _c.set(0xffffff)); v.instanceColor.setUsage(THREE.DynamicDrawUsage);
    v.castShadow = this.entShadow && k.size >= 2.2 && !k.furn && !k.mat; if (ownShadow(k)) v.customDepthMaterial = plantDepth(); /* SURFACES */ v.receiveShadow = true; v.onBeforeShadow = SC_ON; v.onAfterShadow = SC_OFF; if (!v.material.transparent) v.renderOrder = PROP_ORDER; /* SPEED: after the houses */ this.group.add(v);
    if (old) { this.group.remove(old); old.dispose(); } this.dropTwin(b);
    if (k.geoFar && k.cat === 'vehicle' && v.castShadow) { const t = new THREE.InstancedMesh(k.geoFar, v.material, 0); t.instanceMatrix = v.instanceMatrix; t.instanceColor = v.instanceColor; t.frustumCulled = false; t.castShadow = true; t.customDepthMaterial = v.customDepthMaterial; v.castShadow = false; this.castOnly.add(t); b.twin = t; }   /* SPEED: a car near the camera throws the shadow of its plain model: a twin on the same buffers that only the shadow passes see (js/shadowproxy.js) */
    b.view = v; b.vcap = vcap; return v;
  }
  // Rebuild the per-kind visible sets. Call once per rendered frame after the camera matrices are final (and after update()).
  //  dFog   : view-space depth beyond which fog hides everything (2.4 / fogDensity = where exp(-(d*den)^2) < 0.4 %)
  //  px     : minimum on-screen size in CSS px (0 = off); hysteresis 20 % per entity (appear at px, vanish below 0.8 px)
  //  focal  : CSS px per metre at depth 1 = (cssHeight / 2) / tan(fov / 2)
  // Includes entities that are being absorbed (alive = false, still in b.list). The depth test uses view-space depth, like the fog does.
  //  keep   : optional {x, z, r}: entities within r (horizontal) of it stay in the set even outside the frustum - the shadow pass only sees the view set, so things just behind the camera still cast ---- CITY ----
  cull(camera, dFog, px, focal, keep, kindList = KIND_LIST) {
    camera.updateMatrixWorld(); _vm.copy(camera.matrixWorld).invert(); const vm = _vm.elements;
    _pm.multiplyMatrices(camera.projectionMatrix, _vm); _fr.setFromProjectionMatrix(_pm);
    const P = this._pl || (this._pl = new Float64Array(20)); let pi = 0;
    for (let i = 0; i < 6; i++) { if (i === 4) continue; const pl = _fr.planes[i]; P[pi++] = pl.normal.x; P[pi++] = pl.normal.y; P[pi++] = pl.normal.z; P[pi++] = pl.constant; }   // far plane skipped: dFog does it
    const a0 = P[0], b0 = P[1], c0 = P[2], d0 = P[3], a1 = P[4], b1 = P[5], c1 = P[6], d1 = P[7], a2 = P[8], b2 = P[9], c2 = P[10], d2 = P[11], a3 = P[12], b3 = P[13], c3 = P[14], d3 = P[15], a4 = P[16], b4 = P[17], c4 = P[18], d4 = P[19];
    const m2 = vm[2], m6 = vm[6], m10 = vm[10], m14 = vm[14], f1 = px > 0 ? focal / px : 1e9, f2 = px > 0 ? focal / (px * 0.8) : 1e9, usePx = px > 0;
    const W = this.world, deepY = W && W.water && camera.position.y > SEA + 0.02 ? SEA - 14 * (W.unit || 1) : -1e9;
    const life = this.life && this.life.on && kindList === KIND_LIST ? this.life : null; if (life) life.begin();   /* CITY LIFE */
    /* SPEED: the sharp shadow map covers a square round the hero (about 50 m to each side for a small one): in every batch the things inside it come first, and the shadow pass draws only those (SC_ON) */
    const sun = W && W.sun, SH = sun && sun.castShadow && sun.shadow && sun.shadow.camera, sm4 = SH && SH.matrixWorldInverse ? SH.matrixWorldInverse.elements : null, sO = sm4 && SH.isOrthographicCamera ? Math.max(SH.right, SH.top) + 8 * (W.unit || 1) + 0.12 * Math.max(SH.right, SH.top) : 1e9, l0 = sm4 ? sm4[0] : 0, l4 = sm4 ? sm4[4] : 0, l8 = sm4 ? sm4[8] : 0, l12 = sm4 ? sm4[12] : 0, l1y = sm4 ? sm4[1] : 0, l5 = sm4 ? sm4[5] : 0, l9 = sm4 ? sm4[9] : 0, l13 = sm4 ? sm4[13] : 0;
    const nMax = kindList === KIND_LIST ? this.nearMax : 1e9, nD = this.nearD, nCut = nMax < 1e9 ? this.nearCut : 1e9; let nN = 0, nAll = 0;
    let total = 0, shown = 0, kinds = 0; const bent = BEND.on && !!this.bent, kp = !!keep, kx = kp ? keep.x : 0, kz = kp ? keep.z : 0, kr2 = kp ? keep.r * keep.r : 0;
    for (const k of kindList) {
      const b = k.batch; if (!b) continue; const L = b.list, nL = L.length, pc = k.pxCap && px > k.pxCap ? px / k.pxCap : 1, tiny = k.furn ? 9 : k.deco ? 5 : 0, tp = tiny > px, g1 = tp ? focal / tiny : f1, g2 = tp ? focal / (tiny * 0.8) : f2, useP = usePx || tp;   /* SPEED: furniture (seen through a window) and the small things of the street leave the picture earlier */   /* pxCap: land kinds of the sea worlds stay drawn down to that many pixels whatever the governor asks (they read as land rising in front of the hero) */
      if (!nL) { if (b.view && b.view.visible) { b.view.visible = false; b.view.count = 0; if (b.twin) b.twin.visible = false; } if (b.viewF) { b.viewF.visible = false; b.viewF.count = 0; } continue; }
      const v = this.ensureView(b, k, nL), dm = v.instanceMatrix.array, dc = v.instanceColor.array, sm = b.mesh.instanceMatrix.array, sc = b.mesh.instanceColor.array, rad = b.rad, vis = b.vis;
      let n = 0, nf = 0, ns = 0, nfs = 0; const casts = v.castShadow || !!b.twin, sF = k.geo.userData.leafy ? 1e9 : focal / 12 /* a shadow of something under 12 pixels is not worth drawing */, dy = k.mat ? deepY : -1e9, F = b.far, fv = F ? this.ensureFar(b, k, nL) : null, fm = F ? fv.instanceMatrix.array : null, fc = F ? fv.instanceColor.array : null, l0p = F ? focal / (k.farPx * this.lodK) : 0, ppl = F && nMax < 1e9 && k.group === 'person', l1 = ppl && nCut < l0p ? nCut : l0p, bl = life && k.blob ? k.blob : null;
      for (let i = 0; i < nL; i++) {                 // position comes from the master matrix (exactly what the unculled renderer would have drawn)
        const s = i << 4, r = rad[i]; let x = sm[s + 12], y = sm[s + 13], z = sm[s + 14];
        if (y + r < dy) { vis[i] = 0; continue; }   /* SPEED: too deep to be seen from above the water */
        if (bent) { BEND.point(x, y, z, _bp); x = _bp.x; y = _bp.y; z = _bp.z; }
        const d = -(m2 * x + m6 * y + m10 * z + m14);
        let see = 1, ok = d - r <= dFog
          && a0 * x + b0 * y + c0 * z + d0 >= -r && a1 * x + b1 * y + c1 * z + d1 >= -r && a2 * x + b2 * y + c2 * z + d2 >= -r && a3 * x + b3 * y + c3 * z + d3 >= -r && a4 * x + b4 * y + c4 * z + d4 >= -r;
        if (!ok && kp) { const dx = x - kx, dz = z - kz; ok = dx * dx + dz * dz < kr2; see = 0; }   // ---- CITY ---- shadow keep disc
        if (ok && useP) ok = d <= L[i].size * pc * (vis[i] ? g2 : g1);
        vis[i] = ok ? 1 : 0; if (!ok) continue;
        if (ppl && see) { const q = d / L[i].size; if (q < l0p) { nAll++; let j = nN < nMax + 1 ? nN++ : nD[nMax] > q ? nMax : -1; if (j >= 0) { while (j > 0 && nD[j - 1] > q) { nD[j] = nD[j - 1]; j--; } nD[j] = q; } } }   /* the nearest nMax + 1 in order: how far the full figure reaches in the next frame */
        if (F && (F[i] = (ppl && !see) || d > L[i].size * l1 * (F[i] ? 0.9 : 1) ? 1 : 0)) { let at = nf; if (casts && d <= L[i].size * sF && Math.abs(l0 * sm[s + 12] + l4 * sm[s + 13] + l8 * sm[s + 14] + l12) < sO + r && Math.abs(l1y * sm[s + 12] + l5 * sm[s + 13] + l9 * sm[s + 14] + l13) < sO + r) { at = nfs++; if (at < nf) mv(fm, fc, at, nf); } const o = at * 16, s3 = i * 3, o3 = at * 3; for (let j = 0; j < 16; j++) fm[o + j] = sm[s + j]; fc[o3] = sc[s3]; fc[o3 + 1] = sc[s3 + 1]; fc[o3 + 2] = sc[s3 + 2]; nf++; continue; }   /* CITY LIFE */
        if (bl && d < 70) life.blob(L[i], bl);
        let at = n; if (casts && d <= L[i].size * sF && Math.abs(l0 * sm[s + 12] + l4 * sm[s + 13] + l8 * sm[s + 14] + l12) < sO + r && Math.abs(l1y * sm[s + 12] + l5 * sm[s + 13] + l9 * sm[s + 14] + l13) < sO + r) { at = ns++; if (at < n) mv(dm, dc, at, n); }
        const o = at * 16; for (let j = 0; j < 16; j++) dm[o + j] = sm[s + j];
        const s3 = i * 3, o3 = at * 3; dc[o3] = sc[s3]; dc[o3 + 1] = sc[s3 + 1]; dc[o3 + 2] = sc[s3 + 2]; n++;
      }
      total += nL; shown += n + nf; if (n || nf) kinds++; if (F) { fv.count = nf; fv.visible = nf > 0; if (nf) { const im = fv.instanceMatrix, ic = fv.instanceColor; im.clearUpdateRanges(); im.addUpdateRange(0, nf * 16); im.needsUpdate = true; ic.clearUpdateRanges(); ic.addUpdateRange(0, nf * 3); ic.needsUpdate = true; } }
      v.count = n; v.visible = n > 0; v.userData.ns = ns; if (fv) fv.userData.ns = nfs; if (b.twin) { b.twin.count = ns; b.twin.visible = ns > 0; }
      if (n) { const im = v.instanceMatrix, ic = v.instanceColor; im.clearUpdateRanges(); im.addUpdateRange(0, n * 16); im.needsUpdate = true; ic.clearUpdateRanges(); ic.addUpdateRange(0, n * 3); ic.needsUpdate = true; }
    }
    if (nMax < 1e9) { this.nearCut = nAll > nMax ? (nD[nMax - 1] + nD[nMax]) * 0.5 : 1e9; this.cullStats.near = Math.min(nAll, nMax); }
    if (life) life.end(camera); const cs = this.cullStats; cs.total = total; cs.shown = shown; cs.kinds = kinds;
  }

  // ---------- spatial hash ----------
  hkey(x, z) { return ((Math.floor(x / HS) + 2000) * 5000) + Math.floor(z / HS) + 2000; }
  hashAdd(e) { const k = this.hkey(e.x, e.z); let a = this.hash.get(k); if (!a) this.hash.set(k, (a = [])); e.hk = k; e.hi = a.length; a.push(e); }
  hashRemove(e) { if (e.hk === undefined || e.hk === null) return; const a = this.hash.get(e.hk); if (a) { let i = e.hi; if (a[i] !== e) i = a.indexOf(e); if (i >= 0) { const last = a.pop(); if (last !== e) { a[i] = last; last.hi = i; } } } e.hk = null; }   /* an entity of an old world is not in this hash: leave the cell alone */
  hashMove(e) { const k = this.hkey(e.x, e.z); if (k !== e.hk) { this.hashRemove(e); this.hashAdd(e); } }
  query(x, z, r, cb) {
    const x0 = Math.floor((x - r) / HS), x1 = Math.floor((x + r) / HS), z0 = Math.floor((z - r) / HS), z1 = Math.floor((z + r) / HS);
    for (let gx = x0; gx <= x1; gx++) for (let gz = z0; gz <= z1; gz++) { const a = this.hash.get((gx + 2000) * 5000 + gz + 2000); if (!a) continue; for (let i = a.length - 1; i >= 0; i--) { const e = a[i]; if (e) cb(e); } }
  }

  // ---------- create / remove ----------
  add(name, x, y, z, o = {}) {
    const k = KINDS[name]; if (!k) return null; const b = this.batch(k); if (b.list.length >= b.cap) return null;
    const s = o.s ?? 1;
    const e = { id: this.nextId++, k, x, y, z, yaw: o.yaw ?? 0, s, sx: 1, sy: 1, sz: 1, oy: 0, pitch: 0, roll: 0, size: k.size * s, r: k.radius * s, mass: k.mass * s * s * s, cat: k.cat, alive: true, slot: b.list.length, hk: null, hi: 0, di: -1, state: 0, abs: null, phys: null, bld: o.bld || null, cell: o.cell || null, spec: o.spec || null, lit: k.glow ? 0 : (o.lit | 0) /* ---- NIGHT ---- 1 / 2: stands in a lit room (model_fx.js PROP_FX.room) */,
      /* SPEED: every field a thing may get later is there from the start, so that all of them have one layout (2468 walkers had 33) */ tint: 0xffffff, ai: undefined, walk: null, area: null, drive: null, boat: null, swim: null, heading: 0.5, phase: 0.5, spd: 0.5, acc: 0.5, fixedY: null, indoor: false, dmin: 1e9, nm: null, fm: 0, stand: null, pose: 0, dent: 0, rx: null, idle: 0.5, tx: undefined, tz: undefined, fs: 0 }; e.idle = 0; e.acc = 0;
    if (o.mk) e.mass *= o.mk; if (o.stand) e.stand = o.stand; /* CITY LIFE */ b.list.push(e);
    const tint = k.tint ? k.tint[(o.tintI ?? Math.floor(this.rng.next() * k.tint.length)) % k.tint.length] : 0xffffff; e.tint = (k.cat === 'vehicle' || k.cat === 'nature' /* NATURE: its colour is also the dice for its shape (js/flora.js) */) && !k.tier ? jit(tint, e.id) : tint;
    b.mesh.setColorAt(e.slot, litC(_c.set(e.tint), e)); b.cdirty = true;
    if (k.dynScale) { e.size *= o.dscale || 1; e.mass *= (o.dscale || 1) ** 3; }
    this.write(e); b.mesh.count = b.list.length;
    this.hashAdd(e);
    if (e.bld) { e.bi = e.bld.entities.length; e.bld.entities.push(e); }
    // dynamic setup
    if (k.ai !== 'static' || o.walk || o.area || o.drive || o.boat || o.swim) {
      e.ai = o.walk || o.area ? 'walker' : o.drive ? (k.ai === 'tank' ? 'tank' : 'car') : k.ai; if (k.ai === 'animal' || k.ai === 'crab') e.ai = k.ai;
      if (k.ai === 'walker') e.ai = 'walker';
      e.walk = o.walk || null; e.area = o.area || null; e.drive = o.drive || null; e.boat = o.boat || null; e.swim = o.swim || null; e.heading = this.rng.range(0, TAU); e.phase = this.rng.range(0, 100);
      e.spd = (k.speed || 1) * this.rng.range(0.8, 1.15) * Math.min(1, Math.pow(s, 0.6)); e.acc = 0; if (o.walk && o.walk.v) e.spd = o.walk.v;   /* CITY LIFE: people who walk together keep step */
      // ---- SMALL START ---- a scaled-down instance (s < 1: a 0.25 crab / fish) is slower than a full-size one, and so slower than a hatchling
      e.fixedY = o.indoorY ?? null; e.indoor = !!o.indoor;
      if (e.ai === 'whale' || e.boat || e.swim) e.ai = e.boat ? 'boat' : (k.ai === 'whale' ? 'whale' : k.ai === 'jelly' ? 'jelly' : 'fish');
      e.di = this.dyn.length; this.dyn.push(e);
    }
    if (e.drive && this.traffic) { this.traffic.adopt(e); if (KINDS.bike === k && e.veh) this.pose(e, 1); /* CITY LIFE: the rider sits on it while it drives */ } // ---- CARS ---- driving vehicles are simulated by traffic.js (they leave the dyn list once placed)
    this.count++;
    return e;
  }
  write(e) {
    const k = e.k, b = k.batch;
    if (!e.top && !e.cg) {   /* SPEED: the common case straight into the buffer (the same matrix as below: turn about y, then x, then z), no objects in between */
      const M = b.mesh.instanceMatrix.array, o = e.slot * 16, yw = e.yaw + (k.yawOff || 0), c = Math.cos(yw), d = Math.sin(yw), sc = e.s, X = sc * e.sx, Y = sc * e.sy, Z = sc * e.sz;
      if (e.pitch === 0 && e.roll === 0) { M[o] = c * X; M[o + 1] = 0; M[o + 2] = -d * X; M[o + 4] = 0; M[o + 5] = Y; M[o + 6] = 0; M[o + 8] = d * Z; M[o + 9] = 0; M[o + 10] = c * Z; }
      else { const A = Math.cos(e.pitch), B = Math.sin(e.pitch), E = Math.cos(e.roll), F = Math.sin(e.roll), dB = d * B, cB = c * B; M[o] = (c * E + dB * F) * X; M[o + 1] = A * F * X; M[o + 2] = (cB * F - d * E) * X; M[o + 4] = (dB * E - c * F) * Y; M[o + 5] = A * E * Y; M[o + 6] = (d * F + cB * E) * Y; M[o + 8] = A * d * Z; M[o + 9] = -B * Z; M[o + 10] = A * c * Z; }
      M[o + 3] = M[o + 7] = M[o + 11] = 0; M[o + 12] = e.x; M[o + 13] = e.y + e.oy; M[o + 14] = e.z; M[o + 15] = 1; b.dirty = true; const q = e.sx > e.sy ? e.sx : e.sy; b.rad[e.slot] = k.cullR * sc * (q > e.sz ? q : e.sz); return;
    }
    _e.set(e.pitch, e.yaw + (k.yawOff || 0), e.roll, 'YXZ'); _q.setFromEuler(_e);
    const sc = e.s; _p.set(e.x, e.y + e.oy, e.z);
    if (e.top) { const t = e.top, a = t.a; _ax.set(t.uz, 0, -t.ux); _q2.setFromAxisAngle(_ax, a); _q.premultiply(_q2); _p.y += (0.5 * t.wb * Math.abs(Math.sin(a)) + t.h * Math.max(0, -Math.cos(a))) * sc * e.sy; }   // ---- P1:combat ---- knocked-over things: tilt about the base, lifted so they lie ON the ground
    if (e.cg) _s.set(0, 0, 0); else _s.set(sc * e.sx, sc * e.sy, sc * e.sz); _m.compose(_p, _q, _s); b.mesh.setMatrixAt(e.slot, _m); b.dirty = true;
    b.rad[e.slot] = k.cullR * sc * Math.max(e.sx, e.sy, e.sz); if (e.cg) this.carry(e);
  }
  /** CITY LIFE: write an entity's colour again (new tint, new damage) */
  recolor(e) { const b = e.k.batch; if (b && e.slot >= 0 && b.list[e.slot] === e) { b.mesh.setColorAt(e.slot, litC(_c.set(e.tint), e)); b.cdirty = true; } }
  /** knock a vehicle (1 .. 3) or a pole (4 .. 7) about; never repairs it */
  pose(e, p) { if ((e.pose | 0) !== p) { e.pose = p; this.recolor(e); } }   /* what a person does with arms and legs (model_fx.js) */
  hurtLook(e, lv) { if (lv > (e.dent | 0)) { e.dent = lv; this.recolor(e); } }
  removeInstance(e) {
    const b = e.k.batch; if (!b || !b.list || e.slot < 0 || b.list[e.slot] !== e) { e.slot = -1; return; } /* not in this batch (it went with an old world at a swap or restart): never pop someone else's slot */ const last = b.list.pop();
    if (last !== e) { b.list[e.slot] = last; last.slot = e.slot; b.vis[e.slot] = b.vis[b.list.length]; if (b.far) b.far[e.slot] = b.far[b.list.length]; b.mesh.setColorAt(e.slot, litC(_c.set(last.tint), last)); b.cdirty = true; this.write(last); }
    b.mesh.count = b.list.length; b.dirty = true; e.slot = -1;
  }
  remove(e) {
    if (!e.alive) return; if (e.veh) this.traffic.release(e); // ---- CARS ----
    if (e.prox) this.unprox(e); if (e.cg && !e.abs) this.endCarry(e);
    e.alive = false; this.hashRemove(e);
    if (e.di >= 0) { const last = this.dyn.pop(); if (last !== e) { this.dyn[e.di] = last; last.di = e.di; } e.di = -1; }
    if (e.bld) { const a = e.bld.entities; const last = a.pop(); if (last !== e) { a[e.bi] = last; last.bi = e.bi; } e.bld = null; }
    if (!e.abs) this.removeInstance(e); this.count--;
  }
  /** a hidden stand-in entity (a building / island of a sea world, see js/tiers/mini.js) is about to leave. carry: it is being grabbed or thrown, so the real thing
   *  (p.grab(e) returns an Object3D holding it, origin at the entity) follows the entity until it is gone; otherwise the owner just removes the real thing (p.gone). */
  unprox(e, carry) {
    const p = e.prox; if (!p) return; e.prox = null;
    if (carry && p.grab) { const c = p.grab(e); if (c) { e.cg = c; e.cg0 = { s: e.s, yaw: e.yaw }; e.sx = e.sy = e.sz = 1; this.carry(e); return; } }
    if (p.gone) p.gone(e);
  }
  carry(e) { const c = e.cg, o = e.cg0; c.position.set(e.x, e.y + e.oy, e.z); c.rotation.set(e.pitch, e.yaw - o.yaw, e.roll, 'YXZ'); c.scale.setScalar(Math.max(1e-4, (e.s / o.s) * e.sx)); }
  endCarry(e) { const c = e.cg; e.cg = null; if (!c) return; if (c.parent) c.parent.remove(c); if (c.userData.end) c.userData.end(e); }
  beginAbsorb(e, mon, dur) { // called when a monster grabs an entity
    if (!e.alive || e.abs) return; if (e.veh) this.traffic.release(e); // ---- CARS ----
    if (e.prox) this.unprox(e, true);
    if (e.spec && e.bld) e.bld.eatenFurn.add(e.spec);
    this.hashRemove(e); if (e.di >= 0) { const last = this.dyn.pop(); if (last !== e) { this.dyn[e.di] = last; last.di = e.di; } e.di = -1; }
    if (e.bld) { const a = e.bld.entities; const last = a.pop(); if (last !== e) { a[e.bi] = last; last.bi = e.bi; } e.bld = null; }
    e.abs = { mon, t: 0, dur, x: e.x, y: e.y, z: e.z, s: e.s, yaw: e.yaw }; e.alive = false; this.absorbing.push(e); this.count--;
  }
  launch(e, vx, vy, vz, spin = 3, by = null) { if (!e.alive || e.abs) return; if (e.prox) { if (e.prox.fixed) return; this.unprox(e, true); } if (e.veh) { this.traffic.release(e, true); if (e.pose) this.pose(e, 0); } /* ---- CARS ---- */ e.phys = { vx, vy, vz, spin }; e.top = null; e.lt = this.t; e.by = by; /* ---- P1:combat ---- by: the monster that threw it (its own throw cannot hurt it) */ e.stunned = 3; if (e.di < 0) { e.di = this.dyn.length; this.dyn.push(e); e.acc = 0; } }
  undyn(e) { if (e.di < 0) return; const last = this.dyn.pop(); if (last !== e) { this.dyn[e.di] = last; last.di = e.di; } e.di = -1; }

  // ---------- setup from city spawns ----------
  setup(spawns) { for (const _ of this.setupGen(spawns)); }
  *setupGen(spawns) {                            // generator form: yields every 256 spawns so the caller can slice the build
    for (const s of spawns) this.capHint[s.k] = (this.capHint[s.k] || 0) + 1;
    this.capHint.rubble = 1000;
    let cnt = 0;
    for (const s of spawns) {
      if ((++cnt & 255) === 0) { this.prog = cnt / spawns.length; yield; }
      const o = { yaw: s.yaw, s: s.s, tintI: s.tintI, bld: s.bld, cell: s.cell, walk: s.walk, area: s.area, drive: s.drive, boat: s.boat, swim: s.swim, mk: s.mk, stand: s.stand };
      const e = this.add(s.k, s.x, s.y, s.z, o); if (!e) continue;
      if (s.parked) { e.parked = true; if (e.di >= 0) this.undyn(e); this.traffic.parked(e); } /* ---- CARS ---- parked cars never update */ if (s.whale) e.ai = 'whale';
      if (e.k.cat === 'life' && e.k.ai === 'fish') e.y = s.y;
    }
    // totals for HUD
    let m = 0; for (const k of KIND_LIST) if (k.batch) for (const e of k.batch.list) m += e.mass; this.entMass = m;
    if (this.view) for (const k of KIND_LIST) { const b = k.batch; if (b && b.list.length) this.ensureView(b, k, b.list.length); }   // create the view meshes now so compileAsync sees their programs
    this.city.totalMass = this.city.buildingMass + m + this.city.buildingMass * 0.12;
  }
  flush() {
    if (this.view) return;                       // visible-set mode: the master meshes are never rendered, cull() uploads the view sets
    for (const k of KIND_LIST) { const b = k.batch; if (!b) continue; if (b.dirty) { b.mesh.instanceMatrix.needsUpdate = true; b.dirty = false; } if (b.cdirty) { b.mesh.instanceColor.needsUpdate = true; b.cdirty = false; } }
  }

  // ---------- interiors ----------
  // ---- CITY ---- per-floor lazy furnishing. A floor is furnished when (a) a monster that can see inside has asked for it (y < b.activeFloors) AND its section has the full interior mesh,
  // or (b) its section was opened (cell removed -> b.touched). Floors that are still hidden behind the merged exterior shell stay empty; eatBlock furnishes them just before they vanish
  // (furnishBeforeEat) so the credit path sees exactly the furniture BASE3 would have credited.
  activate(b, maxFloor, minR) {
    maxFloor = Math.min(b.ny, maxFloor);
    if (b.activeFloors >= maxFloor) return;
    b.activeFloors = maxFloor; this.activeB.add(b);
    this.furnishFloors(b, minR, false, 0, b.ny, 2); if (this.furnPending(b)) this.needFurn.add(b);   /* the rest is spread over the next frames by tickFurn (eatBlock still furnishes a floor before it vanishes) */
  }
  // furnishes up to `budget` floors of the range; returns how many it did
  furnishFloors(b, minR, force, y0 = 0, y1 = b.ny, budget = 1e9) {
    let n = 0;
    for (let y = y0; y < y1 && n < budget; y++) {
      if (b.furnDone[y]) continue; const sec = (y / SEC) | 0;
      if (!(y < b.activeFloors || b.touched[sec])) continue; if (!force && !b.full[sec]) continue;
      this.furnishFloor(b, y, minR); n++;
    }
    return n;
  }
  furnishFloor(b, y, minR) {
    if (!b.furn) b.furn = []; b.furnDone[y] = 1;
    if (!b.furn[y]) b.furn[y] = furnishFloor(b, y);
    for (const sp of b.furn[y]) {
      if (b.eatenFurn.has(sp.id)) continue; if (!b.cells[b.ci(sp.cx, sp.cy, sp.cz)]) continue; const k = KINDS[sp.k]; if (k.size < minR) continue;
      const e = this.add(sp.k, sp.x, sp.y, sp.z, { yaw: sp.yaw, bld: b, cell: [sp.cx, sp.cy, sp.cz], spec: sp.id, area: sp.area, indoor: true, indoorY: sp.y, lit: 1 }); if (e) { e.furn = true; e.indoor = true; }
    }
  }
  furnishBeforeEat(b, y0, y1) { if (b.activeFloors > 0) this.furnishFloors(b, this.furnMinR, true, Math.max(0, y0 - 1), Math.min(b.ny, y1 + 1)); }
  // per-frame fast path (Game.updateInteriors): furnish the floors of freshly opened sections of active buildings; <= 2 buildings per call
  tickFurn() {
    if (!this.needFurn.size) return; let budget = 4; const t0 = performance.now();   // <= 4 floors (~1.3 ms each for a dense office floor) per frame: a freshly opened 12-floor cut is furnished within ~3 frames, no hitch
    for (const b of this.needFurn) {
      if (b.activeFloors <= 0 || b.count <= 0) { this.needFurn.delete(b); continue; }
      budget -= this.furnishFloors(b, this.furnMinR, false, 0, b.ny, budget);
      if (!this.furnPending(b)) this.needFurn.delete(b);
      if (budget <= 0 || performance.now() - t0 > 1.5) break;   /* time cap too: the room planner costs more per floor than the old one */
    }
  }
  furnPending(b) { for (let y = 0; y < b.ny; y++) { const sec = (y / SEC) | 0; if (!b.furnDone[y] && (y < b.activeFloors || b.touched[sec]) && b.full[sec]) return true; } return false; }
  deactivate(b) {
    for (const e of b.entities.slice()) { if (e.indoor) { this.remove(e); } }
    b.activeFloors = 0; b.furnDone.fill(0); this.activeB.delete(b); this.needFurn.delete(b);
  }
  // remove entities that were inside the removed cells range; credit = function(e) called for each
  removeInCells(b, x0, y0, z0, x1, y1, z1, credit) {
    const a = b.entities.slice();
    for (const e of a) { if (!e.cell) continue; const [cx, cy, cz] = e.cell; if (cx >= x0 && cx < x1 && cy >= y0 && cy < y1 && cz >= z0 && cz < z1 && !b.cells[b.ci(cx, cy, cz)] /* a round bite leaves some rooms of the block */) { if (credit) credit(e); this.remove(e); } }
  }
  removeUnsupported(b) { // after collapse: remove entities whose cell is now absent
    for (const e of b.entities.slice()) { if (!e.cell) continue; const [cx, cy, cz] = e.cell; if (!b.cells[b.ci(cx, cy, cz)]) this.remove(e); }
  }

  // ---------- update ----------
  update(dt, t, ctx) {
    this.t = t; this.frame++; windTick(dt, ctx.game && ctx.game.player, ctx.game && ctx.game.lvlState);   /* ---- SURFACES ---- */
    const mons = ctx.monsters; RX.prepare(this, mons, dt); // SOCIAL: per-monster awareness / fear / milAggro, caches for this frame
    // absorbing animation
    for (let i = this.absorbing.length - 1; i >= 0; i--) {
      const e = this.absorbing[i], a = e.abs; if (a.fx) { const done = grabTick(a.fx, e, dt); if (done) { a.fx = null; if (e.cg) this.endCarry(e); this.removeInstance(e); this.absorbing.splice(i, 1); } else this.write(e); continue; }   /* ---- EAT FX ---- snatched, held in the jaws, gulped */
      a.t += dt / a.dur; const u = Math.min(1, a.t); const eu = u * u * (3 - 2 * u);
      const mp = a.mon.mouthPos;
      e.x = a.x + (mp.x - a.x) * eu; e.z = a.z + (mp.z - a.z) * eu; e.y = a.y + (mp.y - a.y) * eu + Math.sin(u * Math.PI) * Math.min(2, e.size * 0.5);
      const sc = Math.max(0.02, 1 - eu * 0.95); e.sx = e.sy = e.sz = sc; e.yaw += dt * 6; this.write(e);
      if (u >= 1) { if (e.cg) this.endCarry(e); this.removeInstance(e); this.absorbing.splice(i, 1); }
    }
    this.traffic.update(dt, t, ctx); // ---- CARS ----
    // dynamic entities
    const dynL = this.dyn; const n = dynL.length;
    for (let i = n - 1; i >= 0; i--) {
      const e = dynL[i]; if (!e || !e.alive) continue;
      if (e.veh && e.ai !== 'tank') continue; // ---- CARS ----
      // distance LOD for updates ---- CITY ---- e.fm (set by farMask from the last distance scan): a far entity skips both the monster-distance scan and its update on (frame + id) & fm != 0 frames; e.acc carries the elapsed time
      e.acc += dt; if (e.fm && ((this.frame + e.id) & e.fm) !== 0) continue;
      // nearest-monster distance: min of squared distances, one sqrt (Math.hypot was ~15x slower; equal to hypot up to 1 ulp, 1e9 when there is no monster)
      let d2m = 1e18; for (const m of mons) { const dx = m.x - e.x, dz = m.z - e.z, d2 = dx * dx + dz * dz; if (d2 < d2m) d2m = d2; }
      const dmin = Math.sqrt(d2m);
      e.dmin = dmin; e.nm = null; { let fm = this.farMask(dmin, ctx.maxR); if (fm < 3 && dmin > (ctx.maxR < 12 ? 24 + 5 * ctx.maxR : 60 + 2 * ctx.maxR) && e.slot >= 0) { const v = e.k.batch.vis; if (v && this.view && !v[e.slot] && !e.phys && SLOW[e.ai]) fm = 3; else if (fm === 0 && dmin > 90 * (this.simK || 1) * e.size && SLOW[e.ai]) fm = 1; else if (fm === 0 && this.half && SLOW[e.ai] && !e.phys && dmin > 8 + 3 * ctx.maxR) fm = 1; } e.fm = fm; }   /* SPEED: who is not on the screen and not near a monster moves every fourth step, who is a few pixels tall every second (the time adds up in e.acc) */
      const dtt = e.acc; e.acc = 0;
      if (e.phys) { this.updatePhys(e, dtt, ctx); continue; }
      switch (e.ai) {
        case 'walker': this.updWalker(e, dtt, ctx); break; case 'animal': case 'crab': this.updAnimal(e, dtt, ctx); break;
        case 'car': this.updCar(e, dtt, ctx); break; case 'tank': this.updTank(e, dtt, ctx); break; case 'fish': case 'jelly': this.updFish(e, dtt, ctx); break;
        case 'whale': this.updFish(e, dtt, ctx); break; case 'boat': this.updBoat(e, dtt, ctx); break; case 'heli': this.updHeli(e, dtt, ctx); break; case 'jet': this.updJet(e, dtt, ctx); break;
        default: if (this.tierDyn) this.tierDyn(e, dtt, ctx); break; // ---- SCALE ---- tier kinds (ai:'drift'), see tiers/drift.js
      }
      if (e.hk !== null) this.hashMove(e); this.write(e);
    }
    this.life.update(dt, ctx); if (ctx.game) wreckTick(ctx.game, dt); this.flush();
  }
  // ---- CITY ---- far sim LOD helper (shared with the CARS / social updaters): frame-skip mask for an entity `dmin` metres from the nearest monster. 0 = every frame
  // (within 260 + 30 R), 3 = every 4th frame (up to 3x that range), 7 = every 8th beyond. The skipped time is accumulated in e.acc, so every update* already receives
  // dt = (time since this entity was last updated) and motion stays exact. A per-entity updater that wants to throttle its own extra work can test `e.fm` (the current mask) the same way.
  farMask(dmin, maxR) { const nr = (260 + (maxR > 0 ? maxR : 1) * 30) * (this.simK || 1); return dmin < nr ? 0 : dmin < nr * 3 ? 3 : 7; }
  nearestMon(e, mons) { let best = null, bd = 1e18; for (const m of mons) { const dx = m.x - e.x, dz = m.z - e.z, d2 = dx * dx + dz * dz; if (d2 < bd) { bd = d2; best = m; } } return [best, Math.sqrt(bd)]; }
  groundY(x, z) { return Math.max(this.world.heightAt(x, z), this.city.groundY(x, z)); }

  updatePhys(e, dt, ctx) {
    const p = e.phys; p.vy -= 24 * dt; e.x += p.vx * dt; e.y += p.vy * dt; e.z += p.vz * dt; e.pitch += p.spin * dt; e.roll += p.spin * 0.6 * dt; e.yaw += p.spin * 0.3 * dt;
    const g = e.fixedY !== null && e.fixedY !== undefined ? e.fixedY : this.groundY(e.x, e.z);
    if (e.y <= g) { e.y = g; if (Math.abs(p.vy) > 6 && e.size > 0.5) { if (e.k.cat === 'vehicle' && ctx.game) smash(ctx.game, e, 1.8, 0, 0, e.by); /* CITY LIFE */ p.vy *= -0.3; p.vx *= 0.5; p.vz *= 0.5; this.fx.dust(e.x, e.y, e.z, Math.min(3, e.size * 0.6), 3); } else { e.phys = null; e.pitch = e.roll = 0; if (e.k.ai === 'static' && !e.area && !e.walk && !e.drive && !e.boat) { this.undyn(e); if (e.size > 0.8 && ctx.game) landLying(ctx.game, e, p.vx, p.vz); /* ---- P1:combat ---- a flung pole / tree may stay lying */ } else if (e.k.ai === 'car' || e.k.ai === 'tank') this.traffic.settle(e); /* ---- CARS ---- */ } }
    if (e.hk !== null) this.hashMove(e); this.write(e);
  }
  threatRadius(e, m) { return e.k.ai === 'car' ? 18 + m.R * 6 : e.k.ai === 'fish' ? 6 + m.R * 3 : 10 + m.R * 6; }
  updWalker(e, dt, ctx) { RX.walker(this, e, dt, ctx); } // SOCIAL: calm -> watch -> step back -> flee by awareness + fear (reactions.js); lure still wins
  updAnimal(e, dt, ctx) { RX.animal(this, e, dt, ctx); } // SOCIAL: ignore / look / flee by awareness + fear (reactions.js)
  edgeInfo(e) { const d = e.drive; const dx = d.b.x - d.a.x, dz = d.b.z - d.a.z, L = Math.hypot(dx, dz); return [dx / L, dz / L, L]; }
  // ---- CARS ---- road following for cars / vans / buses / trucks / bikes / jeeps moved to js/traffic.js (Traffic.update drives every vehicle that has e.veh);
  // parked cars and wrecks have nothing to update. Kept as a method so external callers / tests that reference it keep working.
  updCar(e, dt, ctx) {}
  updTank(e, dt, ctx) {
    if (RX.tank(this, e, dt, ctx)) { e.aim = 1; return; } // SOCIAL: holds position + fires only at a monster with milAggro > 0.5 after a response delay (reactions.js); aim=1 tells traffic.js to stand still
    e.aim = 0; // ---- CARS ---- not firing: traffic.js moves the tank along the road
  }
  seaOK(x, z, minDepth) { return this.world.heightAt(x, z) < -minDepth; }
  updFish(e, dt, ctx) { RX.fish(this, e, dt, ctx); } // SOCIAL: size-aware flee radius (reactions.js)
  updBoat(e, dt, ctx) {
    const b = e.boat, k = e.k; const bob = Math.sin(this.t * 0.9 + e.phase) * 0.12 * (k.size > 30 ? 0.3 : 1);
    if (b.moored) { e.x = b.x; e.z = b.z; e.yaw = b.yaw; } else   // ---- CITY ---- ships moored at the harbour quay just bob
    if (k.size > 40) { // big ships: orbit far offshore
      b.th += (b.sp * 1) * dt / Math.max(300, b.d) * 12; e.x = Math.cos(b.th) * b.d; e.z = Math.sin(b.th) * b.d; e.yaw = b.th + (b.sp > 0 ? Math.PI / 2 : -Math.PI / 2) * -1 + (b.sp > 0 ? 0 : Math.PI); e.yaw = Math.atan2(-Math.sin(b.th) * Math.sign(b.sp) * -1 * -1, 0) + 0;
      const dx = -Math.sin(b.th) * Math.sign(b.sp), dz = Math.cos(b.th) * Math.sign(b.sp); e.yaw = Math.atan2(dx, dz);
    } else {
      const m = RX.boatScare(e, ctx.monsters), flee = !!m; // SOCIAL: size-aware (reactions.js)
      if (flee && !e.fled && this.game) this.game.sfx('boatHorn', e.x, e.z, 1, e.k.size > 30 ? 2 : 0.5); e.fled = flee;   /* the horn as it turns to run */
      if (flee) e.heading = dampAngle(e.heading, Math.atan2(e.x - m.x, e.z - m.z), 2, dt); else if (Math.random() < dt * 0.1) e.heading += (Math.random() - 0.5) * 1.2;
      const sp = e.spd * (flee ? 2 : 1); const ahx = e.x + Math.sin(e.heading) * 30, ahz = e.z + Math.cos(e.heading) * 30;
      if (!this.seaOK(ahx, ahz, 3) || Math.hypot(ahx, ahz) > this.world.E - 50) e.heading += 1.3 * dt; else { e.x += Math.sin(e.heading) * sp * dt; e.z += Math.cos(e.heading) * sp * dt; }
      e.yaw = e.heading;
    }
    e.y = (b.my ?? -(k.draft || 0.4) * 0.35) + bob; e.roll = Math.sin(this.t * 0.7 + e.phase) * 0.03; e.pitch = Math.sin(this.t * 0.5 + e.phase * 2) * 0.02;   // ---- CITY ---- b.my: fixed water level of a moored boat (park lake)
  }
  updHeli(e, dt, ctx) { RX.heli(this, e, dt, ctx); } // SOCIAL: lift-off phase, then orbit + fire at the hostile monster (reactions.js)
  updJet(e, dt, ctx) { RX.jet(this, e, dt, ctx); } // SOCIAL: fires only at monsters with milAggro > 0.5 (reactions.js)
}
