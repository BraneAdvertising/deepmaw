// T3 PLANET - the world object (part 3/4): PlanetWorld = TierWorld + "Earth from orbit" dressing, all with stock materials and static geometry (no new shaders).
//   * the ocean is the engine water shader on ONE graded grid whose height follows a spherical cap: flat across the whole playable map, curving away beyond it. Back-face culling removes everything
//     past the tangent line, so the horizon is a true limb: a flat haze line for the little hero, a visibly curved edge for the big one (the dip is ~1 deg at R 1.4, ~9 deg at R 28)
//   * two scrolling cloud decks (alpha planes, parallax) on the same cap, tinted by the day/night terminator; a night veil over the ocean; emissive city lights on the terrain
//   * a thin additive glow ring on the limb (the atmosphere) and a sky that turns from blue to space with the hero's size (stars fade in)
import * as THREE from 'three';
import { TierWorld } from '../tierworld.js';
import { clamp, lerp, smoothstep, TAU } from '../util.js';
import { CAP, capY, layoutOf, terminator, nightK, t3Spawns } from './t3_world.js';
import { lightsT3, cloudTileT3 } from './t3_paint.js';

/** 1-D axis of the graded grid: cell c0 out to U0, then growing by g per cell up to L (mirrored) */
function capAxis(c0, U0, g, L) {
  const p = [0]; let u = 0, c = c0; while (u < L) { u += c; p.push(u); if (u >= U0) c *= g; }
  const n = p.length, out = new Float32Array(2 * n - 1); for (let i = 0; i < n; i++) { out[n - 1 + i] = p[i]; out[n - 1 - i] = -p[i]; } return out;
}
const UVK = 1 / 1000;   // uv = world metres / 1000 (each deck texture sets repeat/offset for its own tile size)

export class PlanetWorld extends TierWorld {
  constructor(seed, def, opts = {}) {
    super(seed, def, { ...opts, waterSeg: 1 });   // the engine's 3.4 km plane is replaced by the cap grid below; 1 segment keeps the throw-away plane free
    this.mobile = !!opts.lowRes; this.lightsTex = null; this.cap = null; this.capV = null; this.capW = null; this.deckL = null; this.deckH = null; this.veil = null; this.rim = null; this.t3 = { lastDip: 0, rho: 2600 };
  }

  spawnPoints(n, a0 = 0) { return t3Spawns(this, n, a0); }   // the 12 islet spawns (the engine's coast-ring search would land in the sea)

  // ---------------- ground maps ----------------
  *paintMacro() {
    yield* super.paintMacro();
    const c = yield* lightsT3(this, this.rngT, this.macroSize >> 1); const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 2; t.wrapS = t.wrapT = THREE.ClampToEdgeWrapping; this.lightsTex = t;
    yield;
  }
  makeTerrainMat() {
    const mat = super.makeTerrainMat();
    if (this.lightsTex) { mat.emissive = new THREE.Color(1, 1, 1); mat.emissiveMap = this.lightsTex; mat.emissiveIntensity = this.moodKey === 'night' ? 1.6 : 1.3; }
    return mat;
  }

  // ---------------- water + air ----------------
  *buildWaterGen(group) {
    // the engine builds the material + a 512^2 depth texture over +-1250 m (4.9 m texels); for this 740 m map a 2 m texel one is much sharper at the shore, so build the stock material
    // against a constant-height probe (cheap) and then swap in our own depth texture
    const probe = () => -60; this.heightAt = probe; try { yield* super.buildWaterGen(group); } finally { delete this.heightAt; }
    const u = this.waterMat.uniforms, EX = 400, N = this.mobile ? 256 : 400, data = new Uint16Array(N * N);
    for (let j = 0; j < N; j++) { const z = -EX + (j / (N - 1)) * 2 * EX; for (let i = 0; i < N; i++) data[j * N + i] = THREE.DataUtils.toHalfFloat(Math.max(-40, this.heightAt(-EX + (i / (N - 1)) * 2 * EX, z))); if ((j & 7) === 7) { this.prog = 0.85 + 0.1 * (j / N); yield; } }
    const tex = new THREE.DataTexture(data, N, N, THREE.RedFormat, THREE.HalfFloatType); tex.magFilter = tex.minFilter = THREE.LinearFilter; tex.wrapS = tex.wrapT = THREE.ClampToEdgeWrapping; tex.needsUpdate = true;
    u.uDepthTex.value.dispose(); u.uDepthTex.value = tex; u.uExt.value = EX;
    // the curved ocean
    group.remove(this.waterFar); this.waterFar.geometry.dispose(); this.waterFar = null; this.water.geometry.dispose();
    this.buildCap(); this.water.frustumCulled = false; yield;
    yield* this.buildAir(group);
  }

  /** the graded cap grids: positions on y = capY(r), uv = metres/1000, colour = night tint of the clouds; the veil gets its own RGBA colours on the same position buffer.
   *  The water needs the fine grid (swell + curvature); decks and veil only carry a texture / a tint, so on a phone they use every 2nd axis line (a quarter of the triangles) */
  capGeo(ax, withDeck) {
    const n = ax.length, pos = new Float32Array(n * n * 3), uv = new Float32Array(n * n * 2), col = withDeck ? new Float32Array(n * n * 3) : null, colV = withDeck ? new Float32Array(n * n * 4) : null;
    const T = terminator(this), night = this.moodKey === 'night', cloudNight = night ? [0.78, 0.82, 0.96] : [0.34, 0.42, 0.66], navy = [0.012, 0.035, 0.13], warm = [0.95, 0.42, 0.14], vA = night ? 0.3 : 0.58;
    for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) {
      const k = j * n + i, x = ax[i], z = ax[j]; pos[k * 3] = x; pos[k * 3 + 1] = capY(Math.hypot(x, z)); pos[k * 3 + 2] = z; uv[k * 2] = x * UVK; uv[k * 2 + 1] = z * UVK;
      if (!withDeck) continue;
      const nk = nightK(T, x, z); let bd = 1 - Math.abs(2 * nk - 1); bd *= bd;
      for (let q = 0; q < 3; q++) { col[k * 3 + q] = 1 + (cloudNight[q] - 1) * nk; colV[k * 4 + q] = navy[q] + (warm[q] - navy[q]) * bd * 0.75; }
      colV[k * 4 + 3] = vA * nk + 0.22 * bd;
    }
    const idx = new (n * n > 65535 ? Uint32Array : Uint16Array)((n - 1) * (n - 1) * 6); let q = 0;
    for (let j = 0; j < n - 1; j++) for (let i = 0; i < n - 1; i++) { const a = j * n + i, b = a + 1, c = a + n, d = c + 1; idx[q++] = a; idx[q++] = c; idx[q++] = b; idx[q++] = b; idx[q++] = c; idx[q++] = d; }   // CCW seen from above: the cap is a convex dome, so back-face culling drops the far side of the limb
    const g = new THREE.BufferGeometry(), posA = new THREE.BufferAttribute(pos, 3), idxA = new THREE.BufferAttribute(idx, 1);
    g.setAttribute('position', posA); g.setAttribute('uv', new THREE.BufferAttribute(uv, 2)); if (col) g.setAttribute('color', new THREE.BufferAttribute(col, 3)); g.setIndex(idxA); g.boundingSphere = new THREE.Sphere(new THREE.Vector3(0, -400, 0), 6000);
    let gv = null; if (withDeck) { gv = new THREE.BufferGeometry(); gv.setAttribute('position', posA); gv.setAttribute('color', new THREE.BufferAttribute(colV, 4)); gv.setIndex(idxA); gv.boundingSphere = g.boundingSphere; }
    return { g, gv, n };
  }
  buildCap() {
    const fine = capAxis(this.mobile ? 20 : 14, 420, this.mobile ? 1.19 : 1.17, 3600);
    if (this.mobile) {   // water: fine grid; decks + veil: every 2nd line of it (same limb, 1/4 of the triangles)
      const coarse = new Float32Array((fine.length + 1) >> 1); for (let i = 0; i < coarse.length; i++) coarse[i] = fine[i * 2];
      this.water.geometry = this.capW = this.capGeo(fine, false).g; const c = this.capGeo(coarse, true); this.cap = c.g; this.capV = c.gv; this.capN = c.n;
    } else { const c = this.capGeo(fine, true); this.cap = c.g; this.capV = c.gv; this.capN = c.n; this.capW = null; this.water.geometry = c.g; }
  }

  *buildAir(group) {
    const mood = this.mood, night = this.moodKey === 'night', mobile = this.mobile, L = layoutOf(this);
    // sky colours the update() blends toward space
    this.sk = { top: new THREE.Color(mood.skyTop), space: new THREE.Color(night ? 0x01040c : this.moodKey === 'sunset' ? 0x050a22 : 0x02071e), cur: new THREE.Color(), cloud: mood.cloud, stars: mood.stars, k: -1 };
    // ---- clouds ----
    const N = mobile ? 256 : 512, sa = this.sunDir ? Math.atan2(this.sunDir.z, this.sunDir.x) : L.sunAz, sun = [Math.cos(sa), -Math.sin(sa)];
    this.prog = 0.95; yield;
    const cvL = yield* cloudTileT3(N, { seed: this.seed0 * 3 + 1, cover: 0.31, cyclones: 2, scale: 6, warp: 1.0, soft: 0.17, sun }); const texL = new THREE.CanvasTexture(cvL);
    const cm = (tex, tile, opacity, ro) => { tex.colorSpace = THREE.SRGBColorSpace; tex.wrapS = tex.wrapT = THREE.RepeatWrapping; tex.repeat.set(1 / (tile * UVK), 1 / (tile * UVK)); tex.anisotropy = 4;
      const m = new THREE.MeshBasicMaterial({ map: tex, transparent: true, depthWrite: false, vertexColors: true, color: mood.cloudCol, opacity, fog: true }); const me = new THREE.Mesh(this.cap, m); me.renderOrder = ro; me.frustumCulled = false; me.userData.tile = tile; group.add(me); return me; };
    this.deckL = cm(texL, 330, 0.9, 4);
    if (!mobile) { const texH = texL.clone(); texH.needsUpdate = true; this.deckH = cm(texH, 620, 0.8, 5); }
    // ---- night veil over the ocean ----
    this.veil = new THREE.Mesh(this.capV, new THREE.MeshBasicMaterial({ vertexColors: true, transparent: true, depthWrite: false, fog: true })); this.veil.renderOrder = 3; this.veil.position.y = 0.22;   // above the water's coarser-chord sag too this.veil.frustumCulled = false; group.add(this.veil);
    // ---- atmosphere ring on the limb ----
    this.buildRim(group, sa);
    yield;
  }

  buildRim(group, sunAz) {
    const SEG = 96, ys = [-0.014, 0, 0.016, 0.07], ik = [0.55, 1, 0.34, 0], night = this.moodKey === 'night', sunset = this.moodKey === 'sunset';
    const pos = new Float32Array((SEG + 1) * 4 * 3), col = new Float32Array((SEG + 1) * 4 * 3), idx = [];
    const base = night ? [0.08, 0.16, 0.42] : sunset ? [0.42, 0.55, 0.95] : [0.36, 0.64, 1.0], hot = night ? [0.1, 0.2, 0.5] : sunset ? [1.0, 0.5, 0.2] : [0.7, 0.88, 1.0];
    for (let s = 0; s <= SEG; s++) {
      const a = (s / SEG) * TAU, sun = Math.max(0, Math.cos(a - sunAz)), w = Math.pow(sun, 3);   // brighter / warmer on the sun side
      for (let r = 0; r < 4; r++) { const o = (s * 4 + r) * 3; pos[o] = Math.cos(a); pos[o + 1] = ys[r]; pos[o + 2] = Math.sin(a); for (let q = 0; q < 3; q++) col[o + q] = (base[q] + (hot[q] - base[q]) * w) * ik[r] * (0.75 + 0.5 * w); }
    }
    for (let s = 0; s < SEG; s++) for (let r = 0; r < 3; r++) { const a = s * 4 + r, b = (s + 1) * 4 + r; idx.push(a, b, a + 1, b, b + 1, a + 1); }
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(pos, 3)); g.setAttribute('color', new THREE.BufferAttribute(col, 3)); g.setIndex(idx);
    const m = new THREE.MeshBasicMaterial({ vertexColors: true, blending: THREE.AdditiveBlending, transparent: true, depthWrite: false, fog: false });   // front side only (the winding faces the camera at the ring centre): one draw instead of two
    this.rim = new THREE.Mesh(g, m); this.rim.renderOrder = 6; this.rim.frustumCulled = false; group.add(this.rim);
  }

  // ---------------- per frame (no allocation) ----------------
  update(dt, time, camera, focus, focusR, quality = 1) {
    super.update(dt, time, camera, focus, focusR, quality);
    if (!this.rim) return;
    const cp = camera.position, R = focusR, H = Math.max(3, cp.y), T3 = this.t3;
    // limb: tangent point of the cap seen from height H (see CAP in t3_world.js); the glow ring sits at the dip angle below the horizontal
    const rt = Math.sqrt(CAP.Rf * CAP.Rf + 2 * CAP.Rp * H), tanDip = (rt - CAP.Rf) / CAP.Rp, rho = Math.min(2600, camera.far * 0.8);
    this.rim.position.set(cp.x, cp.y - rho * tanDip, cp.z); const gk = 0.35 + 0.5 * smoothstep(1.5, 24, R); this.rim.scale.set(rho, rho * gk, rho);
    const rimK = this.moodKey === 'night' ? 0.55 : 0.5 + 0.5 * smoothstep(1.4, 14, R); this.rim.material.color.setScalar(rimK); T3.lastDip = tanDip;
    // decks: below the camera and below the hero's head always (they are front-faced), fading in as the hero grows
    const dl = this.deckL, dh = this.deckH;
    dl.position.y = 0.3 * R + 0.5; dl.material.opacity = 0.72 * smoothstep(1.4, 5, R); this.scroll(dl, time, 1.7, 0.8);
    if (dh) { dh.position.y = 0.85 * R + 1.0; dh.material.opacity = 0.52 * smoothstep(2.2, 8, R); this.scroll(dh, time, -2.6, 0.5); }
    // sky: blue -> space with the hero's size
    const sk = this.sk, k = smoothstep(2.5, 26, R) * (this.moodKey === 'night' ? 0.5 : this.moodKey === 'sunset' ? 0.7 : 1), U = this.skyMat.uniforms;
    if (Math.abs(k - sk.k) > 0.002) {
      sk.k = k; U.uTop.value.copy(sk.top).lerp(sk.space, k); U.uStars.value = Math.max(sk.stars, 0.9 * k); U.uCloud.value = sk.cloud * (1 - 0.92 * k);
      if (this.waterMat) this.waterMat.uniforms.uSkyTop.value.copy(U.uTop.value);
    }
  }
  scroll(me, time, vx, vz) { const t = me.material.map, tile = me.userData.tile; t.offset.set(((-vx * time) / tile) % 1, ((-vz * time) / tile) % 1); }

  textures() { const a = super.textures(); if (this.lightsTex) a.push(this.lightsTex); if (this.deckL) a.push(this.deckL.material.map); if (this.deckH) a.push(this.deckH.material.map); return a; }
}
