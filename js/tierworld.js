// TierWorld / TierCity: the generic world of a tier >= 1 (js/tiers/README.md documents the tierDef contract this implements).
//  * TierWorld extends World: same grid / heightAt / water / sky / sun / fog / shadow code, but
//      - height + coast come from tierDef.world (heightFn / terrain params / carve), the ground is painted by a macro texture (tierDef.world.macroGen | macroTex | default palette painter)
//        mapped over the WHOLE terrain (uv = world / 2E) plus a small tiled detail texture whose scale follows the tier,
//      - mode 'space': no sea, a glowing unlit plane (dust disc) + star sky,
//      - it can be built into a DETACHED scene (pregen) and attach()ed to the live scene at the swap.
//  * TierCity: a stub with every city.* member the rest of the game touches (no buildings, no roads).
import * as THREE from 'three';
import { World, MOODS, SEA } from './world.js';
import { RNG, clamp, lerp, smoothstep, TAU } from './util.js';
import { makeDetailTexture } from './textures.js';

const mk = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; };

// shared tiled detail texture (one per page, raw value ~0.59 +- 0.07: it MODULATES the macro colour, it is not a colour itself)
let DETAIL = null;
const detailTex = () => { if (!DETAIL) { DETAIL = makeDetailTexture(11, 256, 150, 28); DETAIL.colorSpace = THREE.NoColorSpace; DETAIL.userData.shared = true; } return DETAIL; };

/** Full mood (MOODS entry) for a tier: tierDef.mood is either overrides for every cfg mood, or { day:{..}, sunset:{..}, night:{..} } overrides per mood. */
export function resolveMood(def, key) {
  const base = MOODS[key] || MOODS.day, m = def.mood; if (!m || typeof m === 'string') return m && MOODS[m] ? MOODS[m] : base;
  const per = m.day || m.sunset || m.night; const o = per ? (m[key] || m.day || m.sunset || m.night) : m;
  return { ...base, ...o };
}

export class TierWorld extends World {
  constructor(seed, def, opts = {}) {
    super(seed + def.id * 7919, { ...opts, defer: true, sizeMul: 1 });
    this.def = def; this.tierId = def.id; const W = (this.cfg = def.world || {});
    this.mode = W.mode || 'terrain'; this.hasSea = W.sea ?? this.mode === 'terrain';
    this.E = W.E ?? 1150; this.cs = W.cs ?? (opts.lowRes ? 6 : 4); this.N = Math.round((2 * this.E) / this.cs) + 1;
    this.mood = resolveMood(def, opts.mood || 'day'); this.moodKey = this.mode === 'space' ? 'night' : (opts.mood || 'day');
    this.R0 = W.landR ?? 820; this.limit = this.E * 0.94; this.macroSize = opts.macroSize ?? 2048; this.detScale = W.detScale ?? 0.12; this.detK = W.detK ?? 1;
    this.seed0 = seed; this.rngT = new RNG(seed * 31 + def.id * 101 + 5); this.sites = W.sites ? W.sites(this, this.rngT) : null; this.macroCanvas = null; this.scene = null; this.attached = false;
  }
  // ---------- shape ----------
  coastR(th) {
    const W = this.cfg, n = this.noise; if (this.mode === 'space') return this.R0;
    return this.R0 * (1 + (W.coastWob ?? 0.28) * n.fbm(Math.cos(th) * 1.3 + 3.1, Math.sin(th) * 1.3 + 7.7, 3) + 0.08 * Math.sin(3 * th + this.ph1) + 0.05 * Math.sin(5 * th + this.ph2));
  }
  rawHeight(x, z) {
    const W = this.cfg; if (W.heightFn) return W.heightFn(x, z, this);
    if (this.mode === 'space') { const d = Math.hypot(x, z); return d > this.R0 + 40 ? -60 : 1.0; }
    const T = W.terrain || {}, d = Math.hypot(x, z), th = Math.atan2(z, x), cr = this.coastR(th), u = cr - d;
    if (u < 0) { const s = -u; return -Math.min(80, 0.05 * s + 0.0009 * s * s); }
    const n = this.noise; let h = (T.plain ?? 3) * smoothstep(0, 70, u) + 0.12 * n.fbm(x * 0.05, z * 0.05, 2) * smoothstep(0, 30, u);
    if (T.hill) h += T.hill * smoothstep(50, 280, u) * (0.5 + 0.5 * n.fbm(x * (T.hillScale ?? 0.004) + 10, z * (T.hillScale ?? 0.004) - 20, 3));
    if (T.mount) { const mk2 = T.mountMask ? T.mountMask(x, z, this) : smoothstep(0.55, 0.9, d / cr); if (mk2 > 0) h += T.mount * mk2 * smoothstep(80, 240, u) * (0.25 + Math.abs(n.fbm(x * (T.mountScale ?? 0.0035) + 40, z * (T.mountScale ?? 0.0035) + 40, 4)) * 2.2); }
    return h;
  }
  *buildHeightsGen() { yield* super.buildHeightsGen(); if (this.cfg.carve) yield* this.cfg.carve(this); }
  /**
   * n spawn points {x,z,yaw,ang} on the coast, evenly spaced from angle a0 (yaw looks at the centre). Deterministic per angle (the starter packs of simple.js rely on that).
   * coastR() only describes the shore of the default terrain: with a custom heightFn (T3's archipelago) the coast point can be deep sea, so a point that is not dry, gentle land
   * is replaced by the nearest one that is (see findSpawn); the default terrain never needs it.
   */
  spawnPoints(n, a0 = 0, inland = 22) {
    const out = []; for (let i = 0; i < n; i++) {
      const a = a0 + (i * TAU) / n, r = this.coastR(a) - inland; let x = Math.cos(a) * r, z = Math.sin(a) * r;
      if (!this.spawnOk(x, z)) { const p = this.findSpawn(a, r); if (p) { x = p.x; z = p.z; } }
      out.push({ x, z, yaw: Math.atan2(-x, -z), ang: a });
    }
    return out;
  }
  /** dry land, gentle, inside the playable disc */
  spawnOk(x, z) { const h = this.heightAt(x, z); return h > 0.6 && h < 10 && this.slopeAt(x, z) < 0.5 && Math.hypot(x, z) < this.limit * 0.93; }
  /** nearest acceptable spawn to the ideal ring point (radius r0 at angle a): rings of 8 m growing steps (up to 160 m) around that point, 10..48 samples each; the spot must have land around it (8 samples at 14 m) */
  findSpawn(a, r0) {
    const px = Math.cos(a) * r0, pz = Math.sin(a) * r0;
    for (let ring = 1; ring <= 20; ring++) {
      const rho = ring * 8, n = 8 + 2 * ring; for (let j = 0; j < n; j++) {
        const t = a + (j * TAU) / n, x = px + Math.cos(t) * rho, z = pz + Math.sin(t) * rho; if (!this.spawnOk(x, z)) continue;
        let dry = 0; for (let q = 0; q < 8; q++) if (this.heightAt(x + Math.cos(q * 0.785) * 14, z + Math.sin(q * 0.785) * 14) > 0.3) dry++;
        if (dry >= 6) return { x, z };
      }
    }
    return null;
  }

  // ---------- visuals ----------
  *buildTerrainGen(group) {
    const N = this.N, E = this.E, cs = this.cs, hg = this.hg, space = this.mode === 'space', n = this.noise;
    yield* this.paintMacro();
    const NV = N * N + (this.terrainLod ? 2 * 11 * N : 0), pos = new Float32Array(NV * 3), nor = new Float32Array(NV * 3), col = new Float32Array(NV * 3), uv = new Float32Array(NV * 2);
    const inv2E = 1 / (2 * E);
    for (let j = 0; j < N; j++) {
      this.prog = 0.1 + 0.6 * (j / N); yield;
      for (let i = 0; i < N; i++) {
        const k = j * N + i, x = -E + i * cs, z = -E + j * cs, h = hg[k];
        pos[k * 3] = x; pos[k * 3 + 1] = h; pos[k * 3 + 2] = z; uv[k * 2] = (x + E) * inv2E; uv[k * 2 + 1] = (z + E) * inv2E;   // macro texture: canvas pixel (px,py) <-> x = (px/S*2-1)E, z = (1-py/S*2)E  (canvas top = +z; CanvasTexture flipY)
        const hl = hg[j * N + Math.max(0, i - 1)], hr = hg[j * N + Math.min(N - 1, i + 1)], hu = hg[Math.max(0, j - 1) * N + i], hd = hg[Math.min(N - 1, j + 1) * N + i];
        const dx = (hr - hl) / (2 * cs), dz = (hd - hu) / (2 * cs), il = 1 / Math.hypot(dx, 1, dz); nor[k * 3] = -dx * il; nor[k * 3 + 1] = il; nor[k * 3 + 2] = -dz * il;
        let v = 1; if (!space) { const slope = Math.hypot(dx, dz); v = 1 - 0.2 * smoothstep(0.35, 1.3, slope) + n.n2(x * 0.3, z * 0.3) * 0.05; } else v = 1;
        col[k * 3] = col[k * 3 + 1] = col[k * 3 + 2] = v;
      }
    }
    const posA = new THREE.BufferAttribute(pos, 3), norA = new THREE.BufferAttribute(nor, 3), colA = new THREE.BufferAttribute(col, 3), uvA = new THREE.BufferAttribute(uv, 2);
    this.terrainMat = this.makeTerrainMat(); this.terrainMeshes = []; this.terrainTiles = [];
    const SKD = 4, skMap = new Map(); let nv = N * N;
    const skirtOf = (v) => {
      let s = skMap.get(v); if (s !== undefined) return s; s = nv++; skMap.set(v, s);
      pos[s * 3] = pos[v * 3]; pos[s * 3 + 1] = pos[v * 3 + 1] - SKD; pos[s * 3 + 2] = pos[v * 3 + 2]; nor[s * 3] = nor[v * 3]; nor[s * 3 + 1] = nor[v * 3 + 1]; nor[s * 3 + 2] = nor[v * 3 + 2];
      col[s * 3] = col[v * 3]; col[s * 3 + 1] = col[v * 3 + 1]; col[s * 3 + 2] = col[v * 3 + 2]; uv[s * 2] = uv[v * 2]; uv[s * 2 + 1] = uv[v * 2 + 1]; return s;
    };
    const strip = (out, list, flip) => { for (let q = 0; q + 1 < list.length; q++) { const u = list[q], v = list[q + 1]; if (Math.max(hg[u], hg[v]) < -18) continue; const su = skirtOf(u), sv = skirtOf(v); if (flip) out.push(u, sv, v, u, su, sv); else out.push(u, v, sv, u, sv, su); } };
    const T = 10, per = Math.ceil((N - 1) / T);
    for (let ty = 0; ty < T; ty++) for (let tx = 0; tx < T; tx++) {
      const idx = []; let minH = 1e9, maxH = -1e9; const i0 = tx * per, i1 = Math.min(N - 1, i0 + per), j0 = ty * per, j1 = Math.min(N - 1, j0 + per);
      for (let j = j0; j < j1; j++) for (let i = i0; i < i1; i++) {
        const a = j * N + i, b = a + 1, c2 = a + N, d = c2 + 1; const m = Math.max(hg[a], hg[b], hg[c2], hg[d]); if (m < -18) continue;
        minH = Math.min(minH, hg[a], hg[d]); maxH = Math.max(maxH, hg[a], hg[d]); idx.push(a, c2, b, b, c2, d);
      }
      if (!idx.length) continue;
      let idxHiA = null, idxLoA = null;
      if (this.terrainLod) {
        const iss = [], jss = [], hiI = [], hiJ = []; for (let i = i0; i < i1; i += 4) iss.push(i); iss.push(i1); for (let j = j0; j < j1; j += 4) jss.push(j); jss.push(j1);
        for (let i = i0; i <= i1; i++) hiI.push(i); for (let j = j0; j <= j1; j++) hiJ.push(j);
        const lo = [];
        for (let q = 0; q + 1 < jss.length; q++) for (let p = 0; p + 1 < iss.length; p++) { const a = jss[q] * N + iss[p], b = jss[q] * N + iss[p + 1], c2 = jss[q + 1] * N + iss[p], d = jss[q + 1] * N + iss[p + 1]; if (Math.max(hg[a], hg[b], hg[c2], hg[d]) < -18) continue; lo.push(a, c2, b, b, c2, d); }
        const row = (j, l) => l.map((i) => j * N + i), colm = (i, l) => l.map((j) => j * N + i);
        strip(idx, row(j0, hiI), false); strip(idx, row(j1, hiI), true); strip(idx, colm(i0, hiJ), true); strip(idx, colm(i1, hiJ), false);
        strip(lo, row(j0, iss), false); strip(lo, row(j1, iss), true); strip(lo, colm(i0, jss), true); strip(lo, colm(i1, jss), false);
        idxHiA = new THREE.BufferAttribute(new Uint32Array(idx), 1); idxLoA = new THREE.BufferAttribute(new Uint32Array(lo), 1);
      }
      const g = new THREE.BufferGeometry(); g.setAttribute('position', posA); g.setAttribute('normal', norA); g.setAttribute('color', colA); g.setAttribute('uv', uvA); g.setIndex(idxHiA || idx);
      const cx = -E + (i0 + i1) * 0.5 * cs, cz = -E + (j0 + j1) * 0.5 * cs, rad = Math.hypot((i1 - i0) * cs, (j1 - j0) * cs, maxH - minH) * 0.55;
      g.boundingSphere = new THREE.Sphere(new THREE.Vector3(cx, (minH + maxH) / 2, cz), rad);
      const mesh = new THREE.Mesh(g, this.terrainMat); mesh.receiveShadow = true; group.add(mesh); this.terrainMeshes.push(mesh);
      this.prog = 0.7 + 0.1 * ((ty * T + tx) / (T * T));
      if (idxLoA) this.terrainTiles.push({ g, hi: idxHiA, lo: idxLoA, isLo: false, x0: -E + i0 * cs, x1: -E + i1 * cs, z0: -E + j0 * cs, z1: -E + j1 * cs, y0: minH, y1: maxH });
      yield;
    }
    this.lodOn = false; this.lodNear = 100;
  }
  makeTerrainMat() {
    const map = this.macroTex, space = this.mode === 'space', k = this.detK, ds = this.detScale, bright = this.cfg.bright ?? (space ? 1 : 0.8), det = detailTex();
    const mat = space ? new THREE.MeshBasicMaterial({ vertexColors: true, map }) : new THREE.MeshStandardMaterial({ vertexColors: true, map, roughness: 0.95, metalness: 0, envMapIntensity: 0.5 });
    mat.onBeforeCompile = (sh) => {
      sh.uniforms.uDet = { value: det }; sh.uniforms.uDetS = { value: ds }; sh.uniforms.uDetK = { value: k }; sh.uniforms.uBright = { value: bright };
      sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nvarying vec2 vWxz;').replace('#include <begin_vertex>', '#include <begin_vertex>\nvWxz = position.xz;');
      sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>\nvarying vec2 vWxz; uniform sampler2D uDet; uniform float uDetS,uDetK,uBright;')
        .replace('#include <map_fragment>', '#include <map_fragment>\n float dA = texture2D(uDet, vWxz*uDetS).r, dB = texture2D(uDet, vWxz*uDetS*0.21+0.37).r; diffuseColor.rgb *= uBright*(1.0 + uDetK*((dA-0.59)*1.5 + (dB-0.59)*1.1));');
    };
    mat.customProgramCacheKey = () => (space ? 'tt-space' : 'tt-lit');
    return mat;
  }
  /** paint the ground macro texture (generator: yields between canvas stages) */
  *paintMacro() {
    const W = this.cfg, S = this.macroSize; let c = null;
    if (W.macroGen) c = yield* W.macroGen(this, this.rngT, S);
    else if (W.macroTex) c = W.macroTex(this, this.rngT, S);
    else c = yield* defaultMacro(this, S);
    if (c && c.isTexture) this.macroTex = c; else { this.macroCanvas = c; const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4; t.wrapS = t.wrapT = THREE.ClampToEdgeWrapping; this.macroTex = t; }
    yield;
  }
  *buildWaterGen(group) { if (!this.hasSea) { this.waterMat = null; return; } yield* super.buildWaterGen(group); if (this.cfg.waveScale) this.waterMat.uniforms.uScale.value = this.cfg.waveScale; }
  setFog(density) { const d = density * (this.fogK ?? 1); this.scene.fog.density = d; if (this.waterMat) this.waterMat.uniforms.uFogDen.value = d; this.fogFar = 2.4 / density; }
  update(dt, time, camera, focus, focusR, quality = 1) {
    if (this.waterMat) return super.update(dt, time, camera, focus, focusR, quality);
    this.skyMat.uniforms.uTime.value = time; this.sky.position.copy(camera.position);
    const S = 34 + 13 * focusR, sh = this.sun.shadow, cam = sh.camera; const sd = this.sunDir; this.shadowS = S; const dist = S * 2.2 + 120;
    cam.left = -S; cam.right = S; cam.top = S; cam.bottom = -S; cam.near = 1; cam.far = dist * 2 + 200; cam.updateProjectionMatrix();
    const texel = (2 * S) / sh.mapSize.x; const fx = Math.round(focus.x / texel) * texel, fy = Math.round(focus.y / texel) * texel, fz = Math.round(focus.z / texel) * texel;
    this.sun.target.position.set(fx, fy, fz); this.sun.position.set(fx + sd.x * dist, fy + sd.y * dist, fz + sd.z * dist); this.sun.target.updateMatrixWorld();
    if (this.lodOn) { const cp = camera.position; this.lodNear = (this.lodBase || 100) + 2.5 * Math.hypot(cp.x - focus.x, cp.y - focus.y, cp.z - focus.z); this.updateTerrainLod(cp); }   // the camera arm grows with the hero: a fixed near radius made every tile of a tier world low-LOD (blocky coasts)
  }
  /** live-scene attach after a detached (pregen) build: the world's group is re-parented, fog / environment follow */
  attach(scene) {
    const src = this.scene; scene.add(this.group); if (src && src !== scene) { scene.fog = src.fog; scene.environment = src.environment; scene.environmentIntensity = src.environmentIntensity; src.fog = null; src.environment = null; }
    this.scene = scene; this.attached = true;
  }
  /** textures the GL upload warm-up should initialise ahead of the swap */
  textures() { const a = []; if (this.macroTex) a.push(this.macroTex); a.push(detailTex()); if (this.waterMat && this.waterMat.uniforms.uDepthTex) a.push(this.waterMat.uniforms.uDepthTex.value); return a; }
}

// ---------- default macro painter: palette by height / slope + grain (T2..T5 placeholders and any tier without its own painter) ----------
//   cfg.palette = { deep, shallow, sand, low, mid, high, rock, snow, rockSlope, snowH, tint:[r,g,b] mult noise }   (hex colours)  |  space: cfg.dust = { core, mid, rim, ring: [r0,r1,hex] ... }
export function* defaultMacro(world, S) {
  const W = world.cfg, P = W.palette || {}, E = world.E, c = mk(S, S), g = c.getContext('2d'), n = world.noise, rng = new RNG(world.seed0 * 7 + world.def.id);
  const C = (hex) => { const col = new THREE.Color(hex).convertLinearToSRGB(); return [col.r * 255, col.g * 255, col.b * 255]; };
  const s = S >> 2, small = mk(s, s), sg = small.getContext('2d'), id = sg.createImageData(s, s), d = id.data;
  if (world.mode === 'space') {
    const D = W.dust || {}, core = C(D.core ?? 0xffd8a0), mid = C(D.mid ?? 0x6a4aa8), rim = C(D.rim ?? 0x10143a), ringS = D.rings || [];
    for (let j = 0; j < s; j++) { for (let i = 0; i < s; i++) {
      const x = ((i + 0.5) / s * 2 - 1) * E, z = (1 - (j + 0.5) / s * 2) * E, r = Math.hypot(x, z) / world.R0, k = (j * s + i) * 4;
      let t = clamp(1 - r, 0, 1); const fb = n.fbm(x * 0.006, z * 0.006, 4) * 0.5 + 0.5, a = Math.atan2(z, x), arm = 0.5 + 0.5 * Math.sin(a * (D.arms ?? 3) + r * 7 - fb * 2);
      let m = Math.pow(t, 0.7) * (0.45 + 0.55 * fb) * (0.6 + 0.4 * arm); for (const [r0, r1, h, amp] of ringS) m += (amp ?? 0.4) * Math.exp(-Math.pow((r - (r0 + r1) / 2) / ((r1 - r0) / 2 + 1e-3), 2) * 3) * (0.5 + 0.5 * fb);
      const kc = clamp(m * 1.2, 0, 1); const mix = kc < 0.5 ? kc * 2 : 1; const base = [rim[0] + (mid[0] - rim[0]) * mix, rim[1] + (mid[1] - rim[1]) * mix, rim[2] + (mid[2] - rim[2]) * mix];
      const hot = clamp((kc - 0.55) * 2.2, 0, 1); d[k] = base[0] + (core[0] - base[0]) * hot; d[k + 1] = base[1] + (core[1] - base[1]) * hot; d[k + 2] = base[2] + (core[2] - base[2]) * hot; d[k + 3] = 255;
    } if ((j & 15) === 15) yield; }
  } else {
    const deep = C(P.deep ?? 0x24506a), shallow = C(P.shallow ?? 0x7aa8a0), sand = C(P.sand ?? 0xd8c48e), low = C(P.low ?? 0x5f8f3e), mid = C(P.mid ?? 0x4a7a34), high = C(P.high ?? 0x2f5a2c), rock = C(P.rock ?? 0x77736a), snow = C(P.snow ?? 0xf2f6fa), snowH = P.snowH ?? 1e9, rockSlope = P.rockSlope ?? 0.5;
    for (let j = 0; j < s; j++) { for (let i = 0; i < s; i++) {
      const x = ((i + 0.5) / s * 2 - 1) * E, z = (1 - (j + 0.5) / s * 2) * E, h = world.heightAt(x, z), sl = Math.hypot(world.heightAt(x + 6, z) - world.heightAt(x - 6, z), world.heightAt(x, z + 6) - world.heightAt(x, z - 6)) / 12;
      const nz = n.fbm(x * 0.01, z * 0.01, 3) * 0.5 + 0.5, k = (j * s + i) * 4; let q;
      if (h < -0.3) { const t = smoothstep(2, 30, -h); q = [shallow[0] + (deep[0] - shallow[0]) * t, shallow[1] + (deep[1] - shallow[1]) * t, shallow[2] + (deep[2] - shallow[2]) * t]; }
      else if (h < 0.6) q = sand; else {
        const t = clamp(nz * 1.3 - 0.15, 0, 1), a = [low[0] + (mid[0] - low[0]) * t, low[1] + (mid[1] - low[1]) * t, low[2] + (mid[2] - low[2]) * t], f = smoothstep(2, 14, h) * 0.5 * nz;
        q = [a[0] + (high[0] - a[0]) * f, a[1] + (high[1] - a[1]) * f, a[2] + (high[2] - a[2]) * f];
        const rk = smoothstep(rockSlope, rockSlope + 0.4, sl); if (rk > 0) q = [q[0] + (rock[0] - q[0]) * rk, q[1] + (rock[1] - q[1]) * rk, q[2] + (rock[2] - q[2]) * rk];
        const sn = smoothstep(snowH, snowH + 12, h + nz * 6); if (sn > 0) q = [q[0] + (snow[0] - q[0]) * sn, q[1] + (snow[1] - q[1]) * sn, q[2] + (snow[2] - q[2]) * sn];
      }
      d[k] = q[0]; d[k + 1] = q[1]; d[k + 2] = q[2]; d[k + 3] = 255;
    } if ((j & 7) === 7) yield; }
  }
  sg.putImageData(id, 0, 0); yield;
  g.imageSmoothingEnabled = true; g.imageSmoothingQuality = 'high'; g.drawImage(small, 0, 0, S, S); yield;
  // grain: a few thousand speckles so the upscale does not read as blur
  const grain = W.grain ?? 1; if (grain > 0) { for (let b = 0; b < 8; b++) { for (let i = 0; i < 3500; i++) { const v = rng.next() < 0.5 ? 0 : 255; g.fillStyle = `rgba(${v},${v},${v},${0.04 + 0.05 * rng.next()})`; const z = 2 + rng.next() * 5; g.fillRect(rng.next() * S, rng.next() * S, z, z * (0.5 + rng.next())); } yield; } }
  return c;
}

// ------------------------------------------------------------------
// TierCity: the city.* surface the game touches, with nothing in it
// ------------------------------------------------------------------
export class TierCity {
  constructor(world, def) {
    this.world = world; this.def = def; this.center = { x: 0, y: 0, z: 0 }; this.spawns = []; this.buildings = []; this.bgrid = new Map(); this.blocks = new Map(); this.roadNodes = new Map(); this.nodeList = []; this.edges = [];
    this.queue = []; this.totalMass = 0; this.buildingMass = 0; this.shadowMode = 'all'; this.prog = 1; this.groundMeshes = []; this.lampPoints = []; this.isTierCity = true; this._lp = { x: 0, z: 0, yaw: 0 };
  }
  *generateGen() { /* nothing to build */ }
  attach() {} buildNow() {} setGlow() {} updateShadowCasters() {} processBuildQueue() {}
  setShadowMode(m) { this.shadowMode = m; }
  groundY(x, z) { return this.world.heightAt(x, z); }
  surfaceAt() { return -1e9; }
  solidAt() { return false; }
  camSolidAt() { return false; }   // ---- HOUSE ---- camera arm test (City.camSolidAt)
  collide() {}
  nearBuildings(x, z, r, out) { if (out) { out.length = 0; return out; } return []; }   // like City.nearBuildings: callers pass module-level scratch lists (monster.js _tmpB), which must not replay the previous tier's buildings
  loopPos() { return this._lp; }
  blockRange() { return [0, 0, 0, 0]; }
}
