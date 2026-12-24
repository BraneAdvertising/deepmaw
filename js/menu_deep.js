// DEEPMAW title screen backdrop: the title world (Game.buildAttract) seen from deep under its own sea.
// * Integration, not a second scene: the menu keeps the attract world the game already builds behind the title (it doubles as the first game's world
//   when the settings match) and its hero, DEEPMAW (the GLB through js/kaijuModel.js, the procedural model with ?kaiju=0). This module only takes
//   over Game.stepAttract while the menu is up: the camera sinks ~30 m under the sea far off the island, the look under the surface is the game's
//   own (js/swim.js UnderView: water fog, the surface seen from below, the vignette), darkened to near-black, the lights turned down to a trace.
// * DEEPMAW stalks: slow arcs between waypoints in front of the lens, mostly a silhouette; its lure is the one bright thing. Every few passes it
//   comes close enough to show its face; when nobody has touched anything for a while it turns toward the camera and holds there.
// * Starting a mode: surge() sends it up toward the light with the camera following, then the loading screen takes over.
// * Cost: a few sprites, two Points clouds (fewer and a lower resolution under LO), three light shafts; no THREE lights. Everything this module
//   adds is compiled in enter() behind the loading screen (compileAsync of the scene with the composer's target bound, like Game.warmup) and
//   freed in leave(), which Game.build calls first (main.js wraps it), so repeated menu <-> game cycles leave nothing behind.
// * Sound: a low drone (a looping generated buffer on the music bus, registered with LOOPS as music) and now and then a distant call (a voice in
//   the audio budget). Nothing here edits js/audio.js.
import * as THREE from 'three';
import { SEA } from './world.js';
import { UnderView } from './swim.js';
import { LO } from './model_fx.js';
import { animateMonster } from './monsterModel.js';
import { clamp, damp, lerp, angDiff, smoothstep } from './util.js';

const CAM_D = 30;          /* camera depth under the surface (m) */
const FOG_COL = 0x031820;  /* the deep: dark teal-black water, so DEEPMAW's body reads as a darker shape against it */
const IDLE_T = 12;         /* seconds without input before DEEPMAW comes for the camera */
const N_SNOW = LO ? 150 : 520, N_BUB = LO ? 10 : 26;

function dotTex(n = 64) {
  const c = document.createElement('canvas'); c.width = c.height = n; const x = c.getContext('2d'), g = x.createRadialGradient(n / 2, n / 2, 0, n / 2, n / 2, n / 2);
  g.addColorStop(0, 'rgba(255,255,255,1)'); g.addColorStop(0.16, 'rgba(255,255,255,.7)'); g.addColorStop(0.4, 'rgba(255,255,255,.16)'); g.addColorStop(1, 'rgba(255,255,255,0)');
  x.fillStyle = g; x.fillRect(0, 0, n, n); const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; return t;
}
function shaftTex() {
  const w = 32, h = 128, c = document.createElement('canvas'); c.width = w; c.height = h; const x = c.getContext('2d'), im = x.createImageData(w, h);
  for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) { const u = i / (w - 1), v = j / (h - 1), a = Math.pow(Math.sin(Math.PI * u), 2.2) * Math.pow(1 - v, 1.7) * 255, k = (j * w + i) * 4; im.data[k] = im.data[k + 1] = im.data[k + 2] = 255; im.data[k + 3] = a; }
  x.putImageData(im, 0, 0); const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; return t;
}

// ---------------------------------------------------------------------------------------------- sound (generated once, low sample rate: all of it sits under 400 Hz)
const SR = 11025;
/** a 12 s seamless loop: two beating low tones, a slow octave swell and filtered brown noise (every partial makes whole cycles in 12 s) */
function droneBuf(c) {
  const L = 12, n = L * SR, b = c.createBuffer(1, n, SR), d = b.getChannelData(0), X = SR, br = new Float32Array(n + X); let y = 0, lp = 0;
  for (let i = 0; i < n + X; i++) { y = (y + 0.02 * (Math.random() * 2 - 1)) / 1.02; lp += (y - lp) * 0.08; br[i] = lp; }
  let pk = 0; for (let i = 0; i < n; i++) { const v = i < X ? br[i] * (i / X) + br[n + i] * (1 - i / X) : br[i]; br[i] = v; pk = Math.max(pk, Math.abs(v)); }
  const k = 0.28 / (pk || 1), T = 2 * Math.PI;
  for (let i = 0; i < n; i++) { const t = i / SR, sw = 0.5 + 0.5 * Math.sin(T * t / 12), sw2 = 0.5 + 0.5 * Math.sin(T * t / 6 + 1);
    d[i] = (0.42 * Math.sin(T * 36.75 * t) + 0.3 * Math.sin(T * 55 * t + 0.5 * Math.sin(T * t / 12)) + 0.26 * Math.sin(T * (661 / 12) * t) + 0.1 * sw2 * Math.sin(T * (1321 / 12) * t)) * (0.72 + 0.28 * sw) + br[i] * k * (0.6 + 0.4 * sw2); }
  pk = 0; for (let i = 0; i < n; i++) pk = Math.max(pk, Math.abs(d[i])); for (let i = 0; i < n; i++) d[i] *= 0.6 / (pk || 1);
  return b;
}
/** a distant call: a slow falling moan with rough harmonics and two dark echoes, ~6 s */
function callBuf(c) {
  const n = Math.floor(6.2 * SR), b = c.createBuffer(1, n, SR), d = b.getChannelData(0); let ph = 0;
  for (let i = 0; i < n; i++) { const t = i / SR, f = 46 + 22 * Math.exp(-t / 1.3) + 1.6 * Math.sin(2 * Math.PI * 5.2 * t) * smoothstep(0.6, 1.6, t); ph += 2 * Math.PI * f / SR;
    const env = smoothstep(0, 0.9, t) * (1 - smoothstep(1.7, 3.1, t)), br = 0.5 + 0.5 * Math.sin(2 * Math.PI * 0.7 * t);
    let v = 0; for (let h = 1; h <= 7; h++) v += Math.sin(h * ph + h * h * 0.3) / Math.pow(h, 1.1) * (h > 2 ? br : 1); d[i] = v * env; }
  for (const [dl, g] of [[0.95, 0.42], [2.1, 0.22]]) { const o = Math.floor(dl * SR); let lp = 0; for (let i = n - 1; i >= o; i--) { lp = d[i - o]; d[i] += lp * g; } }
  let a = 0; for (let i = 0; i < n; i++) { a += (d[i] - a) * 0.35; d[i] = a; }   /* far away: the top end is gone */
  let pk = 0; for (let i = 0; i < n; i++) pk = Math.max(pk, Math.abs(d[i])); for (let i = 0; i < n; i++) d[i] *= 0.7 / (pk || 1); return b;
}

const TITLE_B = typeof location !== 'undefined' && !/[?&]title=a\b/.test(location.search);   /* light on the monster (docs/UI.md); ?title=a shows the old one */
export class MenuDeep {
  constructor(g) {
    this.g = g; this.on = false; this.tok = 0; this.idle = 0; this.t = 0; this.surging = 0; this.grp = null; this.saved = null; this.uv = null; this.callT = 9;
    this.stats = { enters: 0, leaves: 0, frames: 0, mode: '', dist: 0 };
    const poke = () => { this.idle = 0; }; let mx = -1, my = -1;
    if (typeof window !== 'undefined') { for (const ev of ['pointerdown', 'keydown', 'wheel', 'touchstart']) window.addEventListener(ev, poke, { capture: true, passive: true });
      window.addEventListener('pointermove', (e) => { if (Math.abs(e.clientX - mx) + Math.abs(e.clientY - my) > 6) { if (mx >= 0) this.idle = 0; mx = e.clientX; my = e.clientY; } }, { capture: true, passive: true }); }
  }
  /** after Game.buildAttract, behind the loading screen: set the scene up and compile what it adds. false when the title world went away meanwhile */
  async enter() {
    const g = this.g, W = g.world, P = g.player, sc = g.scene; if (this.grp || !W || !P || !sc || !sc.fog || g.state !== 'attract') return false;
    const tok = ++this.tok; this.stats.enters++; this.t = 0; this.idle = 0; this.surging = 0; this.mode = 'roam'; this.passN = 0;
    // a spot far off the island over deep water, looking out to sea (the city is behind the lens)
    const a = (g.a0 || 0) + 0.6; let r = W.coastR(a) + 380; for (let i = 0; i < 6 && W.heightAt(Math.cos(a) * r, Math.sin(a) * r) > SEA - 70; i++) r += 70;
    const fx = Math.cos(a), fz = Math.sin(a); this.F = { x: fx, z: fz }; this.Rt = { x: -fz, z: fx }; this.C = new THREE.Vector3(fx * r, SEA - CAM_D, fz * r); this.camY = this.C.y; this.look = new THREE.Vector3();
    this.bed = Math.min(SEA - 40, W.heightAt(this.C.x + fx * 80, this.C.z + fz * 80));
    // the room's light, turned down (restored in leave; ui_portrait.js shoots the menu's pickers with the undimmed levels in userData.dmBase)
    const cam = g.camera, S = (this.saved = { exp: g.renderer.toneMappingExposure, env: sc.environmentIntensity, lights: [], fov: cam.fov, near: cam.near, far: cam.far, pr: g.prFactor, fadeT: g.fadeTarget });
    sc.traverse((o) => { if (o.isLight) { S.lights.push([o, o.intensity]); o.userData.dmBase = o.intensity; o.intensity *= o.isDirectionalLight ? (TITLE_B ? 0.4 : 0.05) : TITLE_B ? 3.4 : 0.2; } });
    if (sc.environmentIntensity !== undefined) { sc.userData.dmEnv = sc.environmentIntensity; sc.environmentIntensity *= TITLE_B ? 2.6 : 0.1; }
    if (LO && g.applySize) { g.prFactor = Math.min(g.prFactor || 1, 0.72); g.applySize(); }   /* phones: the menu renders at a lower resolution */
    // the game's own underwater look, on a stand-in game object so its hooks never touch the real Game / World (and no audio re-routing: audio null)
    try { const pw = Object.create(W), px = { scene: sc, world: pw, camera: cam, renderer: g.renderer, player: { R: 10 }, audio: null, updateCamera() {}, city: g.city, cine: null, camYaw: 0, waterfx: null };
      this.uv = new UnderView(px, { night: true }); this.pw = pw; this.px = px; if (this.uv.fogCol) this.uv.fogCol.set(FOG_COL); if (this.uv.ceil) this.uv.ceil.material.color.set(0x0d3540); } catch (e) { console.warn('menu deep: underwater look', e); this.uv = null; }
    // what this module adds
    const grp = (this.grp = new THREE.Group()); grp.name = 'menuDeep'; sc.add(grp); const dot = (this.dot = dotTex());
    const lm = new THREE.SpriteMaterial({ map: dot, color: new THREE.Color(0.3, 1.6, 2.1), blending: THREE.AdditiveBlending, transparent: true, depthWrite: false, fog: false });
    const cm = new THREE.SpriteMaterial({ map: dot, color: new THREE.Color(2.4, 3.2, 3.4), blending: THREE.AdditiveBlending, transparent: true, depthWrite: false, fog: false });
    this.halo = new THREE.Sprite(lm); this.core = new THREE.Sprite(cm); grp.add(this.halo, this.core);
    const mk = (n, col, size, op) => { const geo = new THREE.BufferGeometry(); geo.setAttribute('position', new THREE.BufferAttribute(new Float32Array(n * 3), 3)); const m = new THREE.PointsMaterial({ map: dot, color: col, size, sizeAttenuation: true, transparent: true, opacity: op, depthWrite: false, blending: THREE.AdditiveBlending, fog: true }); const p = new THREE.Points(geo, m); p.frustumCulled = false; grp.add(p); return p; };
    this.snow = mk(N_SNOW, 0x8fb4b8, 0.3, 0.5); this.bub = mk(N_BUB, 0xbfe9ee, 0.35, 0.6); this.snowV = new Float32Array(N_SNOW); this.bubL = new Float32Array(N_BUB).fill(-1);
    { const p = this.snow.geometry.attributes.position.array; for (let i = 0; i < N_SNOW; i++) { const q = this.boxPt(); p[i * 3] = q.x; p[i * 3 + 1] = q.y; p[i * 3 + 2] = q.z; this.snowV[i] = 0.15 + Math.random() * 0.35; } }
    { const p = this.bub.geometry.attributes.position.array; for (let i = 0; i < N_BUB * 3; i++) p[i] = 0; for (let i = 0; i < N_BUB; i++) p[i * 3 + 1] = SEA + 50; }
    const st = (this.shaftT = shaftTex()), sm = new THREE.MeshBasicMaterial({ map: st, color: 0x5aa8b4, transparent: true, opacity: 0.2, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide, fog: true }), sg = new THREE.PlaneGeometry(1, 1);
    this.shafts = []; for (const [f, s, w, h] of [[70, -38, 16, 80], [115, 24, 26, 110], [160, -4, 34, 140]]) { const m = new THREE.Mesh(sg, sm); m.position.set(this.C.x + fx * f + this.Rt.x * s, SEA - h / 2, this.C.z + fz * f + this.Rt.z * s); m.scale.set(w, h, 1); m.userData.k = Math.random() * 6; m.frustumCulled = false; grp.add(m); this.shafts.push(m); }
    // DEEPMAW: the swim pose (kaijuAnim reads mon.swim.on), pitched with the rotation order the swim code uses
    this.M = { x: 0, cy: 0, z: 0, yaw: 0, spd: 0, vy: 0, pitch: 0, wp: null, wpT: 0 };
    this.P = P; this.home = { x: P.x, y: P.y, z: P.z, yaw: P.yaw }; this.swim0 = P.swim; P.swim = { on: true, lunging: false, menu: true }; P.model.group.rotation.order = 'YXZ'; P.model.group.visible = true;
    { const R = P.R, s = cam.aspect < 1.2 ? 0 : 0.6; this.M.x = this.C.x + fx * 75 + this.Rt.x * 45 * s; this.M.z = this.C.z + fz * 75 + this.Rt.z * 45 * s; this.M.cy = SEA - 30; this.M.yaw = Math.atan2(this.Rt.x, this.Rt.z); this.M.spd = 0.3 * R; this.pick(); }
    this.step(1 / 60, true);
    // compile everything now (the composer's target bound, as Game.warmup does), not in the first frame of the menu
    const rt = g.composer && g.composer.readBuffer; if (rt) g.renderer.setRenderTarget(rt);
    try { await Promise.race([g.renderer.compileAsync(sc, cam), new Promise((res) => setTimeout(res, 6000))]); } catch (e) { console.warn('menu deep compile', e); } finally { if (rt) g.renderer.setRenderTarget(null); }
    if (tok !== this.tok) return false;   /* leave() ran meanwhile (a game was started, a test built a world): it already cleaned up */
    this.on = true; return true;
  }
  /** a random point of the snow box (in front of the camera) */
  boxPt() { const f = 2 + Math.random() * 70, s = (Math.random() - 0.5) * 80, C = this.C; return { x: C.x + this.F.x * f + this.Rt.x * s, y: C.y + (Math.random() - 0.5) * 44, z: C.z + this.F.z * f + this.Rt.z * s }; }
  /** the next waypoint: a wide arc far out, every third a pass close by the lens */
  pick() {
    const M = this.M, C = this.C, R = this.P.R, at = (f, s, y) => ({ x: C.x + this.F.x * f + this.Rt.x * s, y, z: C.z + this.F.z * f + this.Rt.z * s });
    const side = Math.sign((M.x - C.x) * this.Rt.x + (M.z - C.z) * this.Rt.z) || 1;
    this.passN++;
    if (this.passN % 3 === 0) { M.wp = at(1.9 * R + 4, side < 0 ? 1.6 * R + 5 : 0.4 * R, C.y - 0.4 * R + (Math.random() - 0.5) * 4); M.kind = 'pass'; }
    else { let w; for (let k = 0; k < 8; k++) { const f = 40 + Math.random() * 65, hw = f * 0.466 * this.g.camera.aspect; w = at(f, this.g.camera.aspect < 1.2 ? (Math.random() - 0.5) * 1.3 * hw : hw * (-0.25 + Math.random() * 1.1),   /* wide screens: the menu column covers the left third, so it roams mostly to the right; phones upright: across the middle */ clamp(SEA - 14 - Math.random() * 40, this.bed + 1.4 * R, SEA - 1.6 * R)); if (Math.hypot(w.x - M.x, w.z - M.z) > 45) break; } M.wp = w; M.kind = 'roam'; }
    M.wpT = 0;
  }
  /** Game.stepAttract while the menu is up */
  step(dt, first) {
    const g = this.g, P = this.P, M = this.M, C = this.C, cam = g.camera; if (!P || !g.world || !this.grp) return false;
    if (!first) { g.t += dt; g.attractT = (g.attractT || 0) + dt; this.t += dt; this.idle += dt; this.stats.frames++;
      /* the world behind the lens keeps living as in Game.stepAttract (people, traffic, effects, the city's build queue around the hero's spot) */
      g.ents.update(dt, g.t, { monsters: [], maxR: 1 }); g.fx.update(dt, g.world, g.city, (x, z) => g.ents.groundY(x, z)); g.city.processBuildQueue(3, g.fx, this.home.x, this.home.z); }
    const pd = g.pad; if (pd && pd.on && (Math.abs(pd.lx) + Math.abs(pd.ly) + Math.abs(pd.rx) + Math.abs(pd.ry) > 0.3 || pd.cur.some((v) => v > 0.5))) this.idle = 0;
    const R = P.R, t = this.t, fwd = this.F;
    // ---------------- behaviour
    let want = 0.3 * R, turn = 0.3, tx, ty, tz, face = null;
    if (this.surging) { const u = this.surging; this.surging += dt; want = 0.7 * R; M.vy = damp(M.vy, 2.4 * R, 3, dt); tx = M.x + Math.sin(M.yaw) * 10; tz = M.z + Math.cos(M.yaw) * 10; ty = M.cy; this.mode = 'surge'; void u; }
    else {
      if (this.idle > IDLE_T && this.mode !== 'come' && this.mode !== 'hold') { this.mode = 'come'; const d = 2.3 * R + 8; const k = cam.aspect < 1.2 ? 0 : 0.3; M.wp = { x: C.x + fwd.x * d + this.Rt.x * k * d, y: C.y - 0.55 * R, z: C.z + fwd.z * d + this.Rt.z * k * d };   /* right of the menu column on wide screens */ M.wpT = 0; }
      if ((this.mode === 'come' || this.mode === 'hold') && this.idle < 0.5) { this.mode = 'roam'; this.passN = 1; const s = Math.random() < 0.5 ? -1 : 1; M.wp = { x: C.x + fwd.x * 90 + this.Rt.x * 90 * s, y: SEA - 40, z: C.z + fwd.z * 90 + this.Rt.z * 90 * s }; M.kind = 'leave'; M.wpT = 0; }
      if (this.mode === 'roam' && M.kind === 'leave') { want = 0.45 * R; turn = 0.45; }
      if (this.mode === 'come') { want = 0.55 * R; turn = 0.5; }
      tx = M.wp.x; ty = M.wp.y; tz = M.wp.z; const dh = Math.hypot(tx - M.x, tz - M.z), d3 = Math.hypot(dh, ty - M.cy); M.wpT += dt;
      if (this.mode === 'come' && d3 < 0.6 * R + 3) this.mode = 'hold';
      if (this.mode === 'hold') { want = 0; face = Math.atan2(cam.position.x - M.x, cam.position.z - M.z); }
      else if (this.mode === 'roam' && (d3 < 0.8 * R + 4 || M.wpT > 30)) this.pick();
      if (M.kind === 'pass' && this.mode === 'roam') want = 0.26 * R;
      M.vy = damp(M.vy, clamp((ty - M.cy) * 0.25, -0.12 * R, 0.12 * R), 1.5, dt);
    }
    M.spd = damp(M.spd, want, 0.8, dt);
    const aim = face !== null ? face : Math.atan2(tx - M.x, tz - M.z), dyaw = angDiff(M.yaw, aim);
    M.yaw += clamp(dyaw, -turn * dt, turn * dt) * (face !== null ? 1.2 : 1);
    // keep clear of the lens (never swim through the camera)
    { const dx = M.x - cam.position.x, dz = M.z - cam.position.z, d = Math.hypot(dx, dz), lim = 1.55 * R + 3; if (d < lim && !this.surging) { M.x += dx / (d || 1) * (lim - d) * Math.min(1, 3 * dt); M.z += dz / (d || 1) * (lim - d) * Math.min(1, 3 * dt); } }
    M.x += Math.sin(M.yaw) * M.spd * dt; M.z += Math.cos(M.yaw) * M.spd * dt; M.cy += M.vy * dt;
    if (!this.surging) M.cy = clamp(M.cy, this.bed + 1.2 * R, SEA - 1.5 * R);
    const pitchW = this.surging ? -1.05 : 0.1 - Math.atan2(M.vy, Math.max(0.5, M.spd)) * 0.9 + (this.mode === 'hold' ? 0.12 : 0); M.pitch = damp(M.pitch, pitchW, this.surging ? 4 : 1.5, dt);
    // ---------------- pose
    P.x = M.x; P.z = M.z; P.y = M.cy - 1.05 * R + (this.mode === 'hold' ? Math.sin(t * 0.9) * 0.05 * R : 0); P.yaw = M.yaw; P.vx = Math.sin(M.yaw) * M.spd; P.vz = Math.cos(M.yaw) * M.spd;
    const A = P.anim; A.t += dt; A.speedN = clamp(M.spd / (0.6 * R), 0, 1); A.roar = damp(A.roar || 0, 0, 4, dt); A.stride = 1; A.crouch = 0; A.breath = 0; A.R = R;
    animateMonster(P.model, A, Math.max(dt, 1e-4)); P.updateMouth(); P.applyTransform(); P.model.group.rotation.x = M.pitch;
    // ---------------- camera: hanging in the water, drifting; it glances at DEEPMAW when it comes near, and follows it up in the surge
    const dM = Math.hypot(M.x - C.x, M.z - C.z), near = 1 - smoothstep(30, 90, dM); this.stats.dist = Math.round(dM); this.stats.mode = this.mode;
    if (this.surging) { this.camY = damp(this.camY, Math.min(SEA - 3, M.cy - 0.5 * R), 2.2, dt); cam.position.set(C.x, this.camY, C.z); this.look.set(M.x, M.cy + 0.4 * R, M.z); }
    else {
      cam.position.set(C.x + Math.sin(t * 0.13) * 1.4, C.y + Math.sin(t * 0.17 + 1) * 0.8, C.z + Math.cos(t * 0.11) * 1.2);
      const lk = this.look, bx = C.x + fwd.x * 60, by = C.y + (cam.aspect < 1.2 ? -10 : 4.5) /* phones upright: the open water is above the menu, so the lens tips down and DEEPMAW rides higher in the picture */, bz = C.z + fwd.z * 60, k = 0.28 * near;
      lk.set(lerp(bx, M.x, k), lerp(by, M.cy, k * 0.6), lerp(bz, M.z, k)); if (first) this.lk = lk.clone(); else { this.lk.x = damp(this.lk.x, lk.x, 1.2, dt); this.lk.y = damp(this.lk.y, lk.y, 1.2, dt); this.lk.z = damp(this.lk.z, lk.z, 1.2, dt); } lk.copy(this.lk);
    }
    cam.lookAt(this.look); cam.fov = 50; cam.near = 0.3; cam.far = 1600; cam.updateProjectionMatrix(); cam.updateMatrixWorld();
    // ---------------- the water: the game's underwater look, then the deep's density
    const den = 0.0125;
    if (this.uv && this.pw) { this.px.player.R = R; this.px.camYaw = Math.atan2(fwd.x, fwd.z); this.pw.setFog(den); const sk = g.world.skyMat && g.world.skyMat.uniforms; if (sk && sk.uSunCol && sk.uSunCol.value.isColor) sk.uSunCol.value.setRGB(0, 0, 0); }   /* no sun disc below the surface (UnderView restores the sky on leave) */ else { g.scene.fog.color.setHex(FOG_COL); }
    g.scene.fog.density = den; if (g.world.waterMat) g.world.waterMat.uniforms.uFogDen.value = den;
    g.world.update(dt, g.t, cam, { x: M.x, y: M.cy, z: M.z }, R);
    // ---------------- the lure: the one bright thing (a slow pulse, now and then it goes dark for a moment)
    const lp = this.lurePos(), ld = cam.position.distanceTo(lp), vis = Math.exp(-Math.pow(ld * den * 0.55, 2)), blink = 1 - smoothstep(0, 0.25, Math.max(0, 0.3 - Math.abs(((t + 3) % 11) - 0.3))), pulse = (0.78 + 0.22 * Math.sin(t * 1.4)) * blink * (this.surging ? 1.6 : 1);
    this.halo.position.copy(lp); this.core.position.copy(lp); this.halo.scale.setScalar(0.5 * R * (0.9 + 0.15 * pulse)); this.core.scale.setScalar(0.1 * R);
    this.halo.material.opacity = clamp(0.85 * pulse * (0.25 + 0.75 * vis), 0, 1); this.core.material.opacity = clamp(pulse * (0.4 + 0.6 * vis), 0, 1);
    // ---------------- marine snow drifting through the light, bubbles off the jaws
    { const p = this.snow.geometry.attributes.position, a = p.array; for (let i = 0; i < N_SNOW; i++) { const j = i * 3; a[j + 1] -= this.snowV[i] * dt; a[j] += Math.sin(t * 0.3 + i) * 0.05 * dt;
        const f = (a[j] - C.x) * fwd.x + (a[j + 2] - C.z) * fwd.z, s = (a[j] - C.x) * this.Rt.x + (a[j + 2] - C.z) * this.Rt.z;
        if (a[j + 1] < cam.position.y - 22 || f < 1 || f > 74 || Math.abs(s) > 42) { const q = this.boxPt(); a[j] = q.x; a[j + 2] = q.z; a[j + 1] = a[j + 1] < cam.position.y - 22 ? cam.position.y + 22 : q.y; } }
      p.needsUpdate = true; }
    { const p = this.bub.geometry.attributes.position, a = p.array, mo = P.mouthPos; for (let i = 0; i < N_BUB; i++) { const j = i * 3; this.bubL[i] -= dt;
        if (this.bubL[i] < 0) { if (Math.random() < dt * (this.surging ? 30 : 1.6)) { this.bubL[i] = 2.5 + Math.random() * 3; a[j] = mo.x + (Math.random() - 0.5) * 0.4 * R; a[j + 1] = mo.y; a[j + 2] = mo.z + (Math.random() - 0.5) * 0.4 * R; } else a[j + 1] = SEA + 50; continue; }
        a[j + 1] += (1.2 + 0.08 * R) * dt; a[j] += Math.sin(t * 3 + i) * 0.4 * dt; }
      p.needsUpdate = true; }
    for (const m of this.shafts) { m.rotation.y = Math.atan2(cam.position.x - m.position.x, cam.position.z - m.position.z); }
    this.shafts[0].material.opacity = 0.17 + 0.05 * Math.sin(t * 0.21);   /* one material: the light from above breathes */
    // ---------------- sound
    if (g.audio) { g.audio.setListener(cam.position.x, cam.position.z, Math.atan2(fwd.x, fwd.z), 5); if (!first) this.sound(dt); }
    return true;
  }
  /** world position of the lure's bulb: the GLB's last lure bone (a little past it), else above the jaws of the procedural model */
  lurePos() {
    const P = this.P, R = P.R, v = this._lp || (this._lp = new THREE.Vector3()), kz = P.model.kz && P.model.kz.cur, B = kz && kz.bones;
    const b = B && (B.x_lure_3 || B.x_lure_2 || B.x_lure_1);
    if (b && P.model.kz.f >= 0) { b.getWorldPosition(v); const p = b.parent; if (p) { const w = this._lq || (this._lq = new THREE.Vector3()); p.getWorldPosition(w); v.addScaledVector(w.sub(v).normalize(), -0.12 * R); } return v; }
    const fx = Math.sin(P.yaw), fz = Math.cos(P.yaw), mo = P.mouthPos; return v.set(mo.x + fx * 0.35 * R, mo.y + 0.55 * R, mo.z + fz * 0.35 * R);
  }
  // ---------------- sound
  sound(dt) {
    const A = this.g.audio, c = A && A.ctx; if (!c || c.state !== 'running' || !A.musOut) return;
    if (!this.drone && !this.surging) { try { const b = A.deepBuf || (A.deepBuf = droneBuf(c)), s = c.createBufferSource(), gn = c.createGain(), t = c.currentTime; s.buffer = b; s.loop = true; gn.gain.value = 0; s.connect(gn); gn.connect(A.musOut); s.start(); gn.gain.setTargetAtTime(A.muted ? 0 : 0.5, t, 1.6);
      const me = (this.drone = { s, g: gn }); if (A.regLoop) A.regLoop('menudeep', s, gn, { kind: 'music', onStop: () => { if (this.drone === me) this.drone = null; } }); } catch (e) { this.drone = { dead: true }; } }
    this.callT -= dt; if (this.callT <= 0 && !this.surging) { this.callT = 16 + Math.random() * 20; this.call(); }
  }
  /** a far call, as a voice in the audio budget (it can be refused when the budget is full) */
  call(lv = 0.5) {
    const A = this.g.audio, c = A && A.ctx; if (!c || A.muted) return; const b = A.deepCallBuf || (A.deepCallBuf = callBuf(c)), r = A.vBegin ? A.vBegin('deepcall', 2, lv, b.duration) : null; if (A.vBegin && !r) return;
    try { const s = c.createBufferSource(), gn = c.createGain(), pn = c.createStereoPanner ? c.createStereoPanner() : null; s.buffer = b; s.playbackRate.value = 0.8 + Math.random() * 0.35; gn.gain.value = lv; s.connect(gn); if (pn) { pn.pan.value = (Math.random() - 0.5) * 1.3; gn.connect(pn); pn.connect(A.musOut); } else gn.connect(A.musOut); s.start(); if (r) { r.nodes = [gn, pn].filter(Boolean); r.fade = [gn.gain]; } }
    catch (e) { /* closed */ } finally { if (r) A.vClose(r); }
  }
  /** the rush up toward the light when a mode starts */
  surgeSnd() {
    const A = this.g.audio, c = A && A.ctx; if (!c || A.muted || !A.noiseBuf || !A.musOut) return; const r = A.vBegin ? A.vBegin('deepsurge', 6, 0.8, 1.6) : null; if (A.vBegin && !r) return;
    try { const t = c.currentTime, s = c.createBufferSource(), f = c.createBiquadFilter(), gn = c.createGain(); s.buffer = A.noiseBuf; s.loop = true; f.type = 'lowpass'; f.Q.value = 0.7; f.frequency.setValueAtTime(140, t); f.frequency.exponentialRampToValueAtTime(1500, t + 1.2);
      gn.gain.setValueAtTime(0.0001, t); gn.gain.exponentialRampToValueAtTime(0.5, t + 0.5); gn.gain.exponentialRampToValueAtTime(0.0001, t + 1.5); s.connect(f); f.connect(gn); gn.connect(A.musOut); s.start(t); s.stop(t + 1.55); if (r) { r.nodes = [f, gn]; r.fade = [gn.gain]; } }
    catch (e) { /* closed */ } finally { if (r) A.vClose(r); }
    this.call(0.7);
  }
  /** a mode was picked: DEEPMAW surges up, the camera follows, the picture fades; resolves after ~1.3 s (by the clock, so a slow tab cannot hold the start) */
  surge() {
    if (!this.on || this.surging) return Promise.resolve(); this.surging = 1e-4; this.mode = 'surge';
    const A = this.g.audio; if (A && A.endLoop) A.endLoop('menudeep', 0.35); this.surgeSnd();
    setTimeout(() => { if (this.on) this.g.fadeTarget = 0; }, 650);
    return new Promise((res) => setTimeout(res, 1300));
  }
  /** back to the plain title world: every light, fog and camera value restored, every object and texture freed. Game.build calls this first */
  leave() {
    this.tok++; const g = this.g; if (!this.grp && !this.saved) { this.on = false; return; } this.stats.leaves++;
    const S = this.saved, sc = g.scene;
    if (S) { for (const [o, i] of S.lights) { o.intensity = i; delete o.userData.dmBase; } if (sc && S.env !== undefined) { sc.environmentIntensity = S.env; delete sc.userData.dmEnv; } g.renderer.toneMappingExposure = S.exp; const cam = g.camera; cam.fov = S.fov; cam.near = S.near; cam.far = S.far; cam.updateProjectionMatrix(); g.fadeTarget = S.fadeT === undefined ? 1 : S.fadeT; if (S.pr !== undefined && g.prFactor !== S.pr && g.applySize) { g.prFactor = S.pr; g.applySize(); } }
    if (this.uv) { try { this.uv.dispose(); } catch (e) { console.warn('menu deep: underwater look', e); } this.uv = null; this.pw = null; this.px = null; }
    if (this.grp) { const mats = new Set(), geos = new Set(); this.grp.traverse((o) => { if (o.geometry) geos.add(o.geometry); if (o.material) mats.add(o.material); }); if (this.grp.parent) this.grp.parent.remove(this.grp); for (const x of geos) x.dispose(); for (const x of mats) x.dispose(); }
    if (this.dot) this.dot.dispose(); if (this.shaftT) this.shaftT.dispose(); this.dot = this.shaftT = null; this.grp = null; this.shafts = null; this.snow = this.bub = this.halo = this.core = null;
    const P = this.P, H = this.home; if (P && H) { P.x = H.x; P.y = H.y; P.z = H.z; P.yaw = H.yaw; P.vx = P.vz = 0; } if (P && P.swim && P.swim.menu) P.swim = this.swim0 || null; if (P && P.model && P.model.group) { P.model.group.rotation.x = 0; P.model.group.rotation.order = 'XYZ'; } this.P = null;
    const A = g.audio; if (A && A.endLoop && this.drone) A.endLoop('menudeep', 0.4); this.drone = null;
    this.saved = null; this.on = false; this.surging = 0; this.mode = '';
  }
}
