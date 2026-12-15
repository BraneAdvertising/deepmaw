// ONE WORLD, INTO SPACE. Two seams, both without a cut:
//   * homeSeam  (last sea -> solar system): while the hero grows through the last sea, the flat map curls up into a globe under its feet (js/bend.js) and the
//     day sky thins out into space; the solar system is drawn around that globe at its true relative size the whole time. At the hand-off nothing moves: the
//     globe simply IS the Earth of the solar system from then on (the very same lands and sea, frozen in their wrap), the hero stands on top of it and steps off.
//   * spaceSeam (solar system -> cosmos, see below): the same similarity as between the seas; everything that is still there shrinks into crumbs where it was.
import * as THREE from 'three';
import { BEND, bendable } from '../bend.js';
import { SEA } from '../world.js';
import { KINDS } from '../kinds.js';
import { clamp, lerp, smoothstep } from '../util.js';
import { matsOf } from './mini.js';
import { radialTexture } from './spacekit.js';
import { freeObject } from '../scale.js';

export const KS = 1.4 / 30;
const sm5 = (x) => { x = clamp(x, 0, 1); return x * x * x * (x * (6 * x - 15) + 10); };
const _v = new THREE.Vector3(), _m = new THREE.Matrix4(), _c = new THREE.Color(), _p = { x: 0, y: 0, z: 0 }, _cam = { position: new THREE.Vector3() };
// the sea of a planet seen from space: what its surface mirrors once the sky above it is black
const OCEAN_TOP = new THREE.Color(0x0b2350), OCEAN_HOR = new THREE.Color(0x2f62a8);

/** the thin blue line: a ring of air around the drawn globe (a camera-facing quad, sized so the ring hugs the limb from wherever the camera is) */
function makeAtmo() {
  const tex = radialTexture(256, [[0, 'rgba(90,160,255,0)'], [0.6, 'rgba(90,160,255,0)'], [0.685, 'rgba(120,185,255,0.55)'], [0.72, 'rgba(150,205,255,0.95)'], [0.76, 'rgba(110,170,255,0.42)'], [0.86, 'rgba(70,120,255,0.12)'], [1, 'rgba(60,100,255,0)']]);
  const mat = new THREE.MeshBasicMaterial({ map: tex, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, fog: false, opacity: 0 });
  const m = new THREE.Mesh(new THREE.PlaneGeometry(2, 2), mat); m.frustumCulled = false; m.renderOrder = 1; m.visible = false; m.name = 'atmo'; return m;
}
/** the sea bed: the sea of a flat map has nothing under it, a globe's sea needs a solid ball inside (or the far sky shows through the water) */
function makeBed(RP, color) {
  const g = new THREE.RingGeometry(1e-4, Math.PI * RP, 96, 56); g.rotateX(-Math.PI / 2); g.translate(0, -5, 0);
  const mat = bendable(new THREE.MeshBasicMaterial({ color, opacity: 0, blending: THREE.CustomBlending, blendSrc: THREE.SrcAlphaFactor, blendDst: THREE.OneMinusSrcAlphaFactor }));
  const m = new THREE.Mesh(g, mat); m.frustumCulled = false; m.visible = false; m.name = 'seabed'; return m;
}
function placeAtmo(m, camera, a) {
  const v = BEND.v, k = v[0]; if (!(k > 0) || a < 0.004) { m.visible = false; return; }
  const e = BEND.m, r = v[3] / k, cx = v[1], cy = -1 / k, cz = v[2]; m.position.set(e[0] * cx + e[4] * cy + e[8] * cz + e[12], e[1] * cx + e[5] * cy + e[9] * cz + e[13], e[2] * cx + e[6] * cy + e[10] * cz + e[14]);
  const D = m.position.distanceTo(camera.position), q = D > r * 1.02 ? r * D / Math.sqrt(D * D - r * r) : r * 5, s = Math.min(q, r * 5) / 0.7;
  m.scale.set(s, s, 1); m.lookAt(camera.position); m.material.opacity = a * (D > r * 1.02 ? 1 : 0); m.visible = m.material.opacity > 0.004;
}

/** true while the pack being built follows the last sea (the home planet comes along) */
export const followsSea = (game, world) => !!(game && game.world && game.world.isles && game.world.level === 3 && game.world !== world && game.world.waterMat);

function killHome(nw) {
  const h = nw.home; if (!h || h.dead) return; h.dead = true; h.on = false; h.c = null;
  try { h.group.traverse(freeObject); } catch (e) { console.warn('home free', e); }
  if (h.group.parent) h.group.parent.remove(h.group); BEND.reset(); BEND.live = false;
}
/** the stand-in entity of the home planet (hidden; the planet itself is the old world). Called from the tier's populate. */
export function homeProxy(nw) {
  return (e, ents) => {
    e.prox = {
      fixed: true,
      grab: (en) => {
        const h = nw.home; if (!h || h.dead) return null; h.on = false;
        const c = new THREE.Group(); c.position.set(en.x, en.y + (en.oy || 0), en.z); c.updateMatrix(); h.L = c.matrix.clone().invert().multiply(h.M); h.c = c; nw.group.add(c); c.userData.end = () => killHome(nw); return c;
      },
      gone: () => killHome(nw),
    };
    e.sx = e.sy = e.sz = 0; ents.write(e); nw.homeE = e;
  };
}
/** per frame, from the tier's tierTick: the planet's sea keeps running, and the planet follows its stand-in into a mouth */
const v3 = (x) => clamp(x * 3 - 0.3, 0, 1);   // the air thins out as the planet shrinks into a mouth
export function homeTick(g, nw) {
  const h = nw.home; if (!h || h.dead) return;
  if (h.c) { h.c.updateMatrix(); BEND.setMatrix(_m.multiplyMatrices(h.c.matrix, h.L)); }
  if (h.on) {   // a ball to stand on only until everybody has stepped off it: afterwards it is a planet like the others (walking into it must not lift a monster back on top)
    let any = false; const rr = (0.8 * h.R + 0.25) ** 2; for (const m of g.monsters) if (m.alive && m.y > 1.5 && (m.x - h.x) ** 2 + (m.z - h.z) ** 2 < rr) { any = true; break; }
    h.offT = any ? 0 : (h.offT || 0) + 1; if (h.offT > 20) h.on = false;
  }
  if (h.atmo) placeAtmo(h.atmo, g.camera, 0.75 * v3(BEND.v[3] / h.K0));
  const U = h.mat.uniforms; U.uTime.value = g.t; U.uFogDen.value = (g.scene.fog ? g.scene.fog.density : 0) * BEND.v[3]; if (h.sunDir && nw.sunDir) h.sunDir.copy(nw.sunDir);
}

export function homeSeam(game, prev, pack, site, yTop) {
  const ow = prev.world, nw = pack.world, K = KS, RP4 = site.size * 0.5, RP = RP4 / K;   // RP: the globe's radius in the sea's numbers
  if (!ow || !ow.isles || !ow.waterMat || !nw.floor) return null;
  const st = { s: 0, a: 0, sv: null, t: 0 }, off = new THREE.Vector3();
  const setOff = (g) => { const P = g.player; off.set(site.x - P.x * K, yTop - SEA * K, site.z - P.z * K); };
  const look = (g, a) => {
    const sv = st.sv, sc = g.scene, U = ow.waterMat.uniforms, a1 = smoothstep(0, 0.55, a), a2 = smoothstep(0.4, 1, a), cam = g.camera;
    // the next sky, laid over this one
    const su = nw.skyMat.uniforms; su.uFade.value = a1; su.uTime.value = g.t; nw.sky.position.copy(cam.position); nw.sky.visible = a1 > 0.002;
    const A = nw.sp.sunAt; if (A) { _cam.position.copy(cam.position).multiplyScalar(K).add(off); nw.aimSkySun(_cam, A.x, A.y, A.z, (nw.sp.sky && nw.sp.sky.sunAmt) ?? 0.5); }
    // light: the day's sun turns into the headlamp of space
    ow.sunDir.copy(sv.sunDir).lerp(nw.headlamp(cam, _v), a2).normalize();
    ow.sun.color.copy(sv.sunCol).lerp(nw.sun.color, a2); ow.sun.intensity = lerp(sv.sunI, nw.sun.intensity, a2); if (ow.sun.shadow) ow.sun.shadow.intensity = sv.shI * (1 - a2);
    ow.hemi.color.copy(sv.hemiSky).lerp(nw.hemi.color, a); ow.hemi.groundColor.copy(sv.hemiGr).lerp(nw.hemi.groundColor, a); ow.hemi.intensity = lerp(sv.hemiI, nw.hemi.intensity, a);
    // air
    _c.set(nw.mood.fog); if (sc.fog) sc.fog.color.copy(sv.fogCol).lerp(_c, a); U.uFogCol.value.copy(sv.wFog).lerp(_c, a); ow.fogK = lerp(1, nw.fogMul, a); ow.ampK = 1 - a;
    U.uCalm.value = a; if (st.atmo) placeAtmo(st.atmo, cam, 0.75 * a2);
    U.uSunCol.value.copy(sv.wSun).lerp(nw.sun.color, a2); U.uSkyTop.value.copy(sv.wTop).lerp(OCEAN_TOP, a); U.uSkyHor.value.copy(sv.wHor).lerp(OCEAN_HOR, a);
    sc.environmentIntensity = lerp(sv.env, 0.12, a);
    g.renderer.toneMappingExposure = lerp(sv.exp, nw.mood.exposure, a); if (g.bloom) { g.bloom.strength = lerp(sv.bS, nw.mood.bloom, a); g.bloom.threshold = lerp(sv.bT, 0.95, a); }
    nw.terrainMat.opacity = a; nw.floor.visible = a > 0.002;
  };
  const S = {
    K, off, state: st,
    show: (pk) => [pk.world.floor, pk.grp],
    begin(g) {
      const sc = g.scene, U = ow.waterMat.uniforms;
      st.sv = { sunDir: ow.sunDir.clone(), sunCol: ow.sun.color.clone(), sunI: ow.sun.intensity, shI: ow.sun.shadow ? (ow.sun.shadow.intensity ?? 1) : 1, hemiSky: ow.hemi.color.clone(), hemiGr: ow.hemi.groundColor.clone(), hemiI: ow.hemi.intensity,
        fogCol: sc.fog ? sc.fog.color.clone() : new THREE.Color(0), env: sc.environmentIntensity ?? 1, exp: g.renderer.toneMappingExposure, bS: g.bloom ? g.bloom.strength : 0, bT: g.bloom ? g.bloom.threshold : 1,
        wFog: U.uFogCol.value.clone(), wSun: U.uSunCol.value.clone(), wTop: U.uSkyTop.value.clone(), wHor: U.uSkyHor.value.clone() };
      st.atmo = makeAtmo(); ow.group.add(st.atmo); st.bed = makeBed(RP, _c.copy(U.uDeep.value).multiplyScalar(0.85).getHex()); ow.group.add(st.bed);
      st.skyPar = nw.sky.parent; sc.add(nw.sky); nw.sky.renderOrder = -9; nw.floor.renderOrder = -8; st.s = 0; st.a = 0; setOff(g); look(g, 0);
    },
    tick(g, pk, dt) {
      const P = g.player, tgt = sm5((P.R - 4) / 20);
      st.s += clamp(tgt - st.s, -0.25 * dt, 0.14 * dt); if (Math.abs(tgt - st.s) < 1e-4) st.s = tgt; st.a = smoothstep(0.3, 0.95, st.s);
      BEND.set(st.s / RP, P.x, P.z); BEND.live = st.s > 1e-4; setOff(g);
      ow.waterFar.visible = st.s < 0.23;
      if (st.bed) { const b = st.bed, o = smoothstep(0.22, 0.5, st.s); b.visible = o > 0.003; if (b.visible) { const k = 1 / Math.max(0.2, st.s); b.position.set(P.x, 0, P.z); b.scale.set(k, 1, k); b.material.opacity = o; } }
      st.t -= dt; if (st.t <= 0 && BEND.live) { st.t = 1; ow.isleGroup.traverse((o) => { if (o.isMesh) o.frustumCulled = false; }); }   // the wrap moves everything: no per-mesh frustum test
      look(g, st.a);
    },
    ready: () => st.s >= 0.9995,
    end(g, pk, cancelled) {
      if (st.skyPar) st.skyPar.add(nw.sky); nw.sky.renderOrder = -10; nw.sky.visible = true; nw.skyMat.uniforms.uFade.value = 1; nw.floor.renderOrder = -7; nw.floor.visible = true; nw.terrainMat.opacity = 1;
      st.envNow = g.scene.environmentIntensity;
      if (cancelled && st.bed) { const m = st.bed; st.bed = null; if (m.parent) m.parent.remove(m); m.geometry.dispose(); m.material.dispose(); }
      if (cancelled && st.atmo) { const m = st.atmo; st.atmo = null; if (m.parent) m.parent.remove(m); m.geometry.dispose(); m.material.map.dispose(); m.material.dispose(); }
      if (cancelled && st.sv) { look(g, 0); ow.fogK = 1; ow.ampK = 1; ow.waterFar.visible = true; BEND.reset(); BEND.live = false; }
    },
    fix(g) { setOff(g); },
    /** in the sea's numbers: where a monster stands on the drawn globe is where it is from now on (off the far side: beside the globe, in the air; it falls) */
    place(g, m) {
      const P = g.player; if (m === P) return; const dx = m.x - P.x, dz = m.z - P.z, l = Math.hypot(dx, dz) || 1e-6, th = l / RP, floor3 = (1 - off.y) / K;
      BEND.point(m.x, m.y, m.z, _p);
      if (th > 1.3) { m.x = P.x + dx / l * RP * 1.12; m.z = P.z + dz / l * RP * 1.12; } else { m.x = _p.x; m.z = _p.z; }
      m.y = Math.max(_p.y, floor3);
    },
    retain(g, pk, old) {
      const P = g.player, home = new THREE.Group(); home.name = 'home';
      // every land that is left rides along; those the wrap squeezes into the far pole (it closes there) are dropped
      for (const o of ow.isles || []) if (!o.dead && o.group) o.group.visible = Math.hypot(o.cx - P.x, o.cz - P.z) + 0.3 * (o.rad || 0) < 0.93 * Math.PI * RP;
      ow.isleGroup.traverse((o) => { if (o.isMesh) { o.frustumCulled = false; o.castShadow = false; } });
      home.add(ow.isleGroup); home.add(ow.water); if (st.atmo) home.add(st.atmo); if (st.bed) { const b = st.bed; b.position.set(P.x, 0, P.z); b.scale.set(1, 1, 1); b.material.opacity = 1; b.visible = true; home.add(b); } ow.water.frustumCulled = false; ow.waterFar.visible = false; nw.group.add(home);
      st.hx = P.x; st.hz = P.z;
      nw.home = { on: true, dead: false, x: site.x, z: site.z, R: RP4, r2: (0.8 * RP4) ** 2, cy: yTop - RP4, sink: (SEA - P.y) * K, group: home, atmo: st.atmo, K0: K, mat: ow.waterMat, sunDir: ow.sunDir, M: new THREE.Matrix4(), L: null, c: null, e: nw.homeE || null };
      const m = matsOf(home); if (ow.mats) for (const k in ow.mats) { const v = ow.mats[k]; if (v && v.isMaterial) m.mats.add(v); } m.mats.add(ow.waterMat);
      try { for (const t of ow.textures()) if (t) m.texs.add(t); } catch (e) { /* none */ }
      return { mats: [...m.mats], texs: [...m.texs] };
    },
    after(g, pk) { for (const h of nw.halos) h.a = 0; nw.env0 = st.envNow ?? 0.12; nw.setDecor(0); },
    settled(g, pk) {
      const h = nw.home; h.M.makeScale(K, K, K).setPosition(off.x, off.y, off.z); BEND.set(1 / RP, st.hx, st.hz); BEND.setMatrix(h.M); BEND.live = false;
      const U = h.mat.uniforms; U.uFogDen.value = (g.scene.fog ? g.scene.fog.density : 0) * K;
    },
  };
  return S;
}

// ---------------------------------------------------------------------------------------------------------------------------------------------
// space -> space: the solar system becomes a speck of the cosmos, where it is
// ---------------------------------------------------------------------------------------------------------------------------------------------
/** every kind of tier `from` gets a twin in tier `to` (same model): what is left of a world goes on existing in the next one, K times smaller */
export function mirrorKinds(from, to) {
  for (const key of Object.keys(KINDS)) { const k = KINDS[key]; if (k.tier !== from || k.mirrorOf) continue; const nk = 't' + to + 'm_' + key.replace(/^t\d+_/, ''); if (!KINDS[nk]) KINDS[nk] = { ...k, tier: to, mirrorOf: key, drift: undefined, geo: undefined, batch: undefined, id: undefined }; }
}
const mirrorOfKey = new Map();
const twin = (k, to) => { if (!mirrorOfKey.size) for (const key in KINDS) if (KINDS[key].mirrorOf) mirrorOfKey.set(KINDS[KINDS[key].mirrorOf], key); const t = mirrorOfKey.get(k); return t && KINDS[t].tier === to ? t : null; };
/** true while the pack being built follows a space world that is live */
export const followsSpace = (game, world) => !!(game && game.world && game.world.sp && game.world.floor && game.world !== world && game.ents);

/** populate, seam mode: the crumbs (hidden until the hand-off) of everything that is alive in the live world. site: where that world's origin lies in the new one. */
export function* mirrorGen(game, ctx, site, to, minSize = 0.02) {
  const w = ctx.world, ow = game.world, K = KS, oy = 1.02 - K; w.mirror = []; w.site = site; let n = 0;
  const seen = new Set();
  for (const key of Object.keys(KINDS)) {
    const k0 = KINDS[key]; if (k0.tier !== game.tier || !k0.batch || seen.has(k0)) continue; seen.add(k0); const tk = twin(k0, to); if (!tk) continue;
    for (const e of k0.batch.list) {
      if (!e.alive || e.abs || e.size * K < minSize) continue;
      if (e.prox) { if (ow.home && !ow.home.dead && ow.homeE === e) ctx.add(tk, site.x + e.x * K, site.z + e.z * K, { s: e.s * K, y: e.y * K + oy, yaw: 0, init: (e2, ents) => { homeProxy(w)(e2, ents); e2.src = e; w.mirror.push(e2); } }); continue; }
      ctx.add(tk, site.x + e.x * K, site.z + e.z * K, { s: e.s * K, y: e.y * K + oy, yaw: e.yaw, tintI: k0.tint ? Math.max(0, k0.tint.indexOf(e.tint)) : 0, init: (e2, ents) => { e2.src = e; e2.tint = e.tint; e2.sx = e2.sy = e2.sz = 0; ents.write(e2); w.mirror.push(e2); } });
      if ((++n & 255) === 255) yield;
    }
  }
}

export function spaceSeam(game, prev, pack, site) {
  const ow = prev.world, nw = pack.world, K = KS; if (!ow || !ow.sp || !ow.floor || !nw.floor || !nw.mirror) return null;
  const st = { a: 0, s: 1, sv: null }, off = new THREE.Vector3(site.x, 1.02 - K, site.z), A = game.tierDef ? game.tierDef.rAsc || 30 : 30;
  const SKY_C = ['uTop', 'uHor', 'uGround', 'uFogCol', 'uBandCol', 'uNebA', 'uNebB', 'uSunCol'], SKY_F = ['uBandAmt', 'uNebAmt', 'uStars'];
  const look = (g, a) => {
    const sv = st.sv, sc = g.scene, U = ow.skyMat.uniforms, N = nw.skyMat.uniforms;
    for (const k of SKY_C) U[k].value.copy(sv.sky[k]).lerp(N[k].value, a); for (const k of SKY_F) U[k].value = lerp(sv.sky[k], N[k].value, a); U.uBandN.value.copy(sv.sky.uBandN).lerp(N.uBandN.value, a).normalize();
    ow.sunAmtK = lerp(1, ((nw.sp.sky && nw.sp.sky.sunAmt) ?? 0) > 0 ? 1 : 0, a);
    ow.sun.color.copy(sv.sunCol).lerp(nw.sun.color, a); ow.sun.intensity = lerp(sv.sunI, nw.sun.intensity, a); ow.keyElev = lerp(sv.keyElev, nw.keyElev, a); ow.keySide = lerp(sv.keySide, nw.keySide, a);
    ow.hemi.color.copy(sv.hemiSky).lerp(nw.hemi.color, a); ow.hemi.groundColor.copy(sv.hemiGr).lerp(nw.hemi.groundColor, a); ow.hemi.intensity = lerp(sv.hemiI, nw.hemi.intensity, a);
    if (ow.rim) { ow.rim.intensity = sv.rimI * (1 - a); }
    _c.set(nw.mood.fog); if (sc.fog) sc.fog.color.copy(sv.fogCol).lerp(_c, a); ow.fogMul = lerp(sv.fogMul, nw.fogMul, a);
    sc.environmentIntensity = lerp(sv.env, 0.12, a); ow.haloK = 1 - a; ow.dustK = 1 - a;
    for (const f of ow.follow) { const m = f.obj.material; if (m) { if (m.userData.o0 === undefined) m.userData.o0 = m.opacity; m.opacity = m.userData.o0 * (1 - a); } }
    g.renderer.toneMappingExposure = lerp(sv.exp, nw.mood.exposure, a); if (g.bloom) { g.bloom.strength = lerp(sv.bS, nw.mood.bloom, a); g.bloom.threshold = lerp(sv.bT, 0.95, a); }
    nw.terrainMat.opacity = a; nw.floor.visible = a > 0.002;
  };
  const S = {
    K, off, state: st,
    show: (pk) => [pk.world.floor, pk.grp],
    begin(g) {
      const sc = g.scene, U = ow.skyMat.uniforms, sky = {}; for (const k of SKY_C) sky[k] = U[k].value.clone(); for (const k of SKY_F) sky[k] = U[k].value; sky.uBandN = U.uBandN.value.clone();
      st.sv = { sky, sunCol: ow.sun.color.clone(), sunI: ow.sun.intensity, keyElev: ow.keyElev, keySide: ow.keySide, hemiSky: ow.hemi.color.clone(), hemiGr: ow.hemi.groundColor.clone(), hemiI: ow.hemi.intensity, rimI: ow.rim ? ow.rim.intensity : 0,
        fogCol: sc.fog ? sc.fog.color.clone() : new THREE.Color(0), fogMul: ow.fogMul, env: sc.environmentIntensity ?? 1, exp: g.renderer.toneMappingExposure, bS: g.bloom ? g.bloom.strength : 0, bT: g.bloom ? g.bloom.threshold : 1 };
      nw.floor.renderOrder = -8; st.a = 0; look(g, 0);
    },
    tick(g, pk, dt) { const tgt = smoothstep(0.45 * A, 0.86 * A, g.player.R); st.a += clamp(tgt - st.a, -0.3 * dt, 0.2 * dt); if (Math.abs(tgt - st.a) < 1e-4) st.a = tgt; look(g, st.a); },
    ready: () => st.a >= 0.9995,
    end(g, pk, cancelled) {
      nw.floor.renderOrder = -7; nw.floor.visible = true; nw.terrainMat.opacity = 1; st.envNow = g.scene.environmentIntensity;
      if (cancelled && st.sv) { look(g, 0); ow.sunAmtK = 1; ow.haloK = 1; ow.dustK = 1; }
    },
    retain(g, pk, old) {
      const drop = (e) => { if (e && e.alive) { e.prox = null; pk.progMass -= e.mass; pk.ents.remove(e); } }, oy = off.y;
      for (const e2 of nw.mirror) {
        const e = e2.src; e2.src = null; if (!e2.alive) continue;
        if (e2.prox) { const h = ow.home; if (!h || h.dead || h.c || !e || !e.alive || e.abs) { drop(e2); continue; } e2.x = e.x * K + off.x; e2.z = e.z * K + off.z; e2.y = e.y * K + oy; if (e2.hk !== null) pk.ents.hashMove(e2); pk.ents.write(e2); continue; }
        if (!e || !e.alive || e.abs) { drop(e2); continue; }
        e2.x = e.x * K + off.x; e2.z = e.z * K + off.z; e2.y = e.y * K + oy; e2.oy = (e.oy || 0) * K; e2.yaw = e.yaw; e2.sx = e2.sy = e2.sz = 1; if (e2.hk !== null) pk.ents.hashMove(e2); pk.ents.write(e2);
      }
      nw.mirror.length = 0; pk.progMass = Math.max(1, pk.progMass); pk.city.totalMass = pk.progMass;
      // the old floor stays as a disc lying on the new one; it thins out as the hero outgrows it (SpaceWorld.update)
      const keep = new THREE.Group(); keep.name = 'oldFloor'; keep.position.copy(off); keep.scale.setScalar(K); keep.add(ow.floor); ow.floor.renderOrder = -6; nw.group.add(keep); nw.oldFloor = { group: keep, mat: ow.terrainMat, R0: 3, R1: 9 };
      const mats = new Set([ow.terrainMat]), texs = new Set(); if (ow.macroTex) texs.add(ow.macroTex);
      // the planet the hero grew up on, if it is still there: it comes along once more
      const h = ow.home; if (h && !h.dead && !h.c && nw.homeE && nw.homeE.alive) {
        nw.group.add(h.group); const mm = matsOf(h.group); for (const m of mm.mats) mats.add(m); for (const t of mm.texs) texs.add(t); mats.add(h.mat);
        nw.home = { ...h, on: false, K0: h.K0 * K, M: new THREE.Matrix4().makeScale(K, K, K).setPosition(off.x, off.y, off.z).multiply(h.M), L: null, c: null, e: nw.homeE }; st.home = true; ow.home = null;
      } else if (h && !h.dead) { /* being eaten right now: it ends with its world */ BEND.reset(); BEND.live = false; }
      return { mats: [...mats], texs: [...texs] };
    },
    after(g, pk) { for (const h of nw.halos) h.a = 0; nw.env0 = st.envNow ?? 0.12; nw.setDecor(0); },
    settled(g, pk) { if (st.home && nw.home) { BEND.setMatrix(nw.home.M); BEND.live = false; } },
  };
  return S;
}
