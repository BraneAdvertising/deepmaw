/* STORY military (chapters 5 CONTAINMENT and 6 FORT CALDER): soldiers on foot and the shared parts of the army's story systems.
     TROOPERS are rigged figures (npc.js, kind soldier, rifle) over a hidden 'trooper' person entity, so eating or crushing one works like any person.
     Each has a sight cone and needs a clear line past the buildings (a monster this big is seen over low roofs); awareness fills while it sees you
     ("?" turns and comes to look, "!" aims and fires short rifle bursts, radios your position). Rocket troopers fire a homing missile now and then.
     ALERT 0..5 (the army's version of the police heat): raised by troopers who see you, by eaten soldiers and by smashed defences; it sets how many
     squads are out hunting. It cools when nobody has seen you for a while.
   MilSys is the base class; Cordon (this file, chapter 5) and Fort (fort.js, chapter 6) extend it. Both are made by story.js (chapter.make) and
   ticked from Story.tick, their panel html is appended in Story.draw. */
import * as THREE from 'three';
import { buildHuman, poseHuman, muzzle, npcMat } from './npc.js';
import { Police } from './police.js';
import { SvBeats } from './svcine.js';
import { ROAD } from './city.js';
import { PLAT, SEA } from './world.js';
import { milAggro, MIL_ON } from './social.js';
import { fmtDistWord } from './units.js';   /* the Units setting */

export const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
export const angD = (a, b) => Math.atan2(Math.sin(b - a), Math.cos(b - a));
export const ALERT_NAMES = ['HOLDING', 'ALERT', 'CONTACT', 'ENGAGED', 'BREACH', 'ALL UNITS'];
const _v = new THREE.Vector3(), _w = new THREE.Vector3(), _m = new THREE.Matrix4(), _q = new THREE.Quaternion(), _e = new THREE.Euler(), _p = new THREE.Vector3(), _s = new THREE.Vector3(), _c = new THREE.Color();

/* ------------------------------------------------------------------ merged vertex-coloured primitives (same idea as npc.js: one shared material, one program) */
export class MGeo {
  constructor() { this.p = []; this.n = []; this.c = []; }
  add(g, col, x, y, z, o = {}) {
    _e.set(o.rx || 0, o.ry || 0, o.rz || 0); _q.setFromEuler(_e); _m.compose(_p.set(x, y, z), _q, _s.set(o.sx || 1, o.sy || 1, o.sz || 1));
    const ng = g.index ? g.toNonIndexed() : g; ng.applyMatrix4(_m); const p = ng.attributes.position.array, n = ng.attributes.normal.array; _c.set(col);
    const jit = o.jit || 0;
    for (let i = 0; i < p.length; i++) { this.p.push(p[i]); this.n.push(n[i]); }
    for (let i = 0; i < p.length / 9; i++) { const k = 1 + (jit ? (Math.sin(i * 12.9898 + x * 78.233 + z * 3.1) * 43758.5453 % 1) * jit : 0); for (let j = 0; j < 3; j++) this.c.push(_c.r * k, _c.g * k, _c.b * k); }
    if (ng !== g) ng.dispose(); g.dispose(); return this;
  }
  box(w, h, d, col, x, y, z, o) { return this.add(new THREE.BoxGeometry(w, h, d), col, x, y, z, o); }
  sph(r, col, x, y, z, o, seg = 8) { return this.add(new THREE.SphereGeometry(r, seg, Math.max(4, (seg * 0.75) | 0)), col, x, y, z, o); }
  cyl(rt, rb, h, col, x, y, z, o, seg = 8) { return this.add(new THREE.CylinderGeometry(rt, rb, h, seg), col, x, y, z, o); }
  cone(r, h, col, x, y, z, o, seg = 8) { return this.add(new THREE.ConeGeometry(r, h, seg), col, x, y, z, o); }
  get empty() { return this.p.length === 0; }
  geo() {
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(this.p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(this.n, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(this.c, 3)); g.computeBoundingSphere(); g.computeBoundingBox(); return g;
  }
}
export const mmesh = (geo, mat) => { const m = new THREE.Mesh(geo, mat || npcMat()); m.castShadow = true; m.receiveShadow = true; return m; };
let CHAR = null, LAMP = null;
/** the burnt look of a wreck: the same program as npcMat (vertex colours), only a dark tint */
export function charMat() { if (!CHAR) { CHAR = npcMat().clone(); CHAR.color.setHex(0x3a3532); } return CHAR; }
/** lit lamps (floodlights, warning lights): an unlit colour */
export function lampMat() { return LAMP || (LAMP = new THREE.MeshBasicMaterial({ color: 0xfff1c0 })); }
export function textTex(lines, o = {}) {
  if (typeof document === 'undefined') return null; const W = o.w || 256, Hh = o.h || 128, c = document.createElement('canvas'); c.width = W; c.height = Hh; const x = c.getContext('2d');
  x.fillStyle = o.bg || '#f2efe4'; x.fillRect(0, 0, W, Hh); x.strokeStyle = o.fg || '#b0201c'; x.lineWidth = 10; x.strokeRect(5, 5, W - 10, Hh - 10);
  x.fillStyle = o.fg || '#b0201c'; x.textAlign = 'center'; x.textBaseline = 'middle'; const n = lines.length;
  lines.forEach((s, i) => { x.font = `900 ${i === 0 ? o.f0 || 34 : o.f1 || 20}px system-ui,sans-serif`; x.fillText(s, W / 2, Hh * (i + 0.5) / n + (n === 1 ? 2 : 0)); });
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4; return t;
}
function markTex(ch, col) {
  if (typeof document === 'undefined') return null; const c = document.createElement('canvas'); c.width = c.height = 64; const x = c.getContext('2d');
  x.fillStyle = 'rgba(20,20,30,.75)'; x.beginPath(); x.arc(32, 32, 28, 0, Math.PI * 2); x.fill(); x.lineWidth = 4; x.strokeStyle = col; x.stroke();
  x.fillStyle = col; x.font = '900 42px system-ui,sans-serif'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText(ch, 32, 35); const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; return t;
}
/** a launcher tube on the shoulder of a rocket trooper */
let TUBE = null;
function tubeGeo() { return TUBE || (TUBE = new MGeo().cyl(0.09, 0.09, 1.15, 0x4a5532, 0, 0, 0, { rx: Math.PI / 2 }, 8).cyl(0.11, 0.09, 0.14, 0x2a2e22, 0, 0, 0.6, { rx: Math.PI / 2 }, 8).box(0.06, 0.16, 0.08, 0x222222, 0, -0.12, 0.1).geo()); }

/* runs fn(ax, ay, az, bx, by, bz, r, culprit) before every destruction carve (breath, bites, stomps, tail, shells): the story systems read hits on their own props from it */
export function hookCarve(g, fn) {
  const D = g.destroy; if (!D || !D.carve) return () => {}; const orig = D.carve, own = Object.prototype.hasOwnProperty.call(D, 'carve');
  const wrapped = function (...a) { try { fn(...a); } catch (e) { /* the hook never breaks destruction */ } return orig.apply(this, a); };
  D.carve = wrapped; return () => { if (D.carve === wrapped) { if (own) D.carve = orig; else delete D.carve; } };
}
/** distance from point p to the segment a-b (3D) */
export function segDist(px, py, pz, ax, ay, az, bx, by, bz) {
  const dx = bx - ax, dy = by - ay, dz = bz - az, L2 = dx * dx + dy * dy + dz * dz; let t = L2 > 1e-9 ? ((px - ax) * dx + (py - ay) * dy + (pz - az) * dz) / L2 : 0; t = clamp(t, 0, 1);
  return Math.hypot(px - ax - dx * t, py - ay - dy * t, pz - az - dz * t);
}

/* ------------------------------------------------------------------ a soldier */
class Trooper {
  constructor(sys, x, z, yaw, o = {}) {
    this.sys = sys; this.h = buildHuman({ kind: 'soldier', seed: 3 + sys.seq * 5 }); this.h.night = sys.night; sys.seq++;
    this.e = null; this.st = o.st || 'guard'; this.post = { x, z, yaw }; this.goal = null; this.aware = 0; this.sees = false; this.vis = false; this.losT = 0; this.fireT = 0.6 + Math.random(); this.aimT = 0; this.burst = 0; this.burstT = 0;
    this.rocket = !!o.rocket; this.rocketT = 4 + Math.random() * 4; this.squad = o.squad || null; this.dead = false; this.k = 0; this.sayT = 3 + Math.random() * 5; this.route = null; this.reT = 0; this.lx = x; this.lz = z; this.stuckT = 0; this.mark = null; this.searchT = 0; this.lookT = Math.random() * 0.2; this.far = false; this.scanPh = Math.random() * 6;
    if (this.rocket) { const t = mmesh(tubeGeo()); t.position.set(0.2, 0.55, -0.02); t.rotation.x = -0.12; this.h.torso.add(t); this.tube = t; }
  }
  get alive() { return !this.dead && !!this.e && this.e.alive && !this.e.abs; }
  get x() { return this.e ? this.e.x : this.post.x; } get z() { return this.e ? this.e.z : this.post.z; }
}

/* ------------------------------------------------------------------ the shared army system */
export class MilSys {
  constructor(g, story, o = {}) {
    this.g = g; this.story = story; this.o = o; this.t = 0; this.night = g.cfg && g.cfg.mood === 'night'; this.alert = o.alert || 0; this.troops = []; this.squads = []; this.seq = 0; this.radio = []; this.lk = null; this.lastSeen = -1e9; this.seenNow = false; this.seenEver = false; this.spotGap = -1e9; this.cineGap = -1e9;
    this.dispT = o.firstSquad ?? 12; this.beats = new SvBeats(g); this.soldiersEaten = 0; this.wasHot = false; this.flags = {};
    this.group = new THREE.Group(); this.group.name = 'military'; g.scene.add(this.group);
    this.tracers = []; const tm = new THREE.MeshBasicMaterial({ color: new THREE.Color(5, 3, 1.1), transparent: true, opacity: 0.95, blending: THREE.AdditiveBlending, depthWrite: false, toneMapped: false }), tg = new THREE.CylinderGeometry(0.03, 0.008, 1, 5); tg.rotateX(Math.PI / 2);
    for (let i = 0; i < 16; i++) { const m = new THREE.Mesh(tg, tm); m.visible = false; m.frustumCulled = false; m.userData.life = 0; m.userData.a = new THREE.Vector3(); m.userData.b = new THREE.Vector3(); this.group.add(m); this.tracers.push(m); }
    const q = markTex('?', '#ffd23a'), x = markTex('!', '#ff4a3a'); this.markMat = q ? { q: new THREE.SpriteMaterial({ map: q, depthTest: false, transparent: true }), x: new THREE.SpriteMaterial({ map: x, depthTest: false, transparent: true }) } : null;
    this.unhook = hookCarve(g, (ax, ay, az, bx, by, bz, r, culprit) => { if (culprit && culprit === g.player) this.onCarve(ax, ay, az, bx, by, bz, r, culprit); });
  }
  /* path helpers of the police (road graph search, walking around buildings, sight lines) */
  nodes() { return Police.prototype.nodes.call(this); }
  nearestNode(x, z) { return Police.prototype.nearestNode.call(this, x, z); }
  bfs(a, b) { return Police.prototype.bfs.call(this, a, b); }
  blocked(ax, az, bx, bz, y) { return Police.prototype.blocked.call(this, ax, az, bx, bz, y); }
  walk(tr, gx, gz, v, dt) { return Police.prototype.walk.call(this, tr, gx, gz, v, dt); }
  place(tr, x, z, yaw) { return Police.prototype.place.call(this, tr, x, z, yaw); }
  cue(name, x, z, v) { return Police.prototype.cue.call(this, name, x, z, v); }
  level() { return Math.min(5, Math.floor(this.alert + 0.5)); }
  say(s) { this.radio.unshift({ s, t: this.t }); this.radio.length = Math.min(this.radio.length, 3); this.radioSfx(); }
  onCarve() { /* subclasses */ }

  /** compile the programs of everything this system can put on screen (a first use mid-fight would stall a frame) */
  warm(extra) {
    const g = this.g; if (!g.renderer || !g.camera) return; const tmp = new THREE.Group(), h = buildHuman({ kind: 'soldier' }); tmp.add(h.root); const t = mmesh(tubeGeo()); tmp.add(t); const c = mmesh(tubeGeo(), charMat()); tmp.add(c); tmp.add(new THREE.Mesh(tubeGeo(), lampMat()));
    if (this.markMat) tmp.add(new THREE.Sprite(this.markMat.q)); if (extra) extra(tmp);
    tmp.position.set(g.camera.position.x, -500, g.camera.position.z); g.scene.add(tmp); try { g.renderer.compile(g.scene, g.camera); } catch (e) { /* compile is best effort */ } g.scene.remove(tmp);
  }
  dispose() {
    if (this.unhook) this.unhook(); this.unhook = null;
    for (const tr of this.troops) if (tr.e && tr.e.alive) { tr.e.cg = null; this.g.ents.remove(tr.e); } this.troops.length = 0;
    if (this.group.parent) this.group.parent.remove(this.group);
  }

  /* ------------------------------------------------------------------ sound (synthesised: radio, rifle bursts, klaxon) */
  au() { const a = this.g.audio; return a && a.ctx && !a.muted && a.out ? a : null; }
  radioSfx() {
    const a = this.au(), P = this.g.player; if (!a || !P) return; const d = a.out(P.x, P.z, 0.45, 1); if (!d) return; const t = a.ctx.currentTime;
    a.tone(d, t, 0.06, 'square', 1500, 1500, 0.1, 0.002); let u = t + 0.08; for (let i = 0; i < 6; i++) { const du = 0.05 + Math.random() * 0.1; a.noise(d, u, du, 'bandpass', 700 + Math.random() * 1200, 900 + Math.random() * 700, 3, 0.2, 0, 0.01); u += du + 0.02 + Math.random() * 0.04; }
    a.noise(d, u, 0.14, 'highpass', 2600, 2600, 0.7, 0.16, 0, 0.002);
  }
  rifleSfx(x, z, n) { const a = this.au(); if (!a) return; const d = a.out(x, z, 0.75, 1); if (!d) return; const t = a.ctx.currentTime; for (let i = 0; i < n; i++) { const u = t + i * 0.085; a.noise(d, u, 0.06, 'highpass', 2600, 1100, 0.7, 0.8, 0, 0.001); a.tone(d, u, 0.08, 'square', 190, 60, 0.28, 0.001); } a.noise(d, t + n * 0.085, 0.45, 'lowpass', 1200, 240, 0.7, 0.18, 0, 0.01); }
  klaxon(x, z, n = 3, vol = 0.7) { const a = this.au(); if (!a) return; const d = x === null ? a.out(this.g.player.x, this.g.player.z, vol, 1) : a.out(x, z, vol, 1); if (!d) return; const t = a.ctx.currentTime; for (let i = 0; i < n; i++) { const u = t + i * 0.9; a.tone(d, u, 0.62, 'sawtooth', 420, 300, 0.22, 0.02); a.tone(d, u, 0.62, 'square', 210, 150, 0.12, 0.02); } }

  /* ------------------------------------------------------------------ troopers */
  spawnTrooper(x, z, yaw, o = {}) {
    const g = this.g; if (this.troops.filter((t) => t.alive).length >= (this.o.maxTroops || 30)) return null;
    const tr = new Trooper(this, x, z, yaw, o), e = g.ents.add('trooper', x, g.ents.groundY(x, z), z, { yaw }); if (!e) return null;
    e.cg = tr.h.root; e.cg0 = { s: e.s, yaw: 0 }; e.sx = e.sy = e.sz = 1; tr.h.root.userData.end = () => { tr.dead = true; }; this.group.add(tr.h.root); tr.e = e; g.ents.write(e);
    this.troops.push(tr); return tr;
  }
  /** can this trooper see the hero? (cone, range, line past the buildings, a monster under water is hidden) */
  look(tr) {
    const g = this.g, P = g.player, e = tr.e; if (!P || !P.alive || !e) return false;
    const dx = P.x - e.x, dz = P.z - e.z, d = Math.hypot(dx, dz) || 0.01; if (P.subm || (P.inWater && (P.wading || 0) > 0.6 && P.R < 7)) return false;   /* SWIM: a diver is unseen */
    const ang = Math.abs(angD(e.yaw + (tr.h.torso.rotation.y || 0), Math.atan2(dx, dz))), mv = Math.hypot(P.vx || 0, P.vz || 0);
    const rng = (55 + 9 * P.R) * (this.night ? 0.6 : 1) * (mv > 4 ? 1.15 : mv < 0.4 ? 0.85 : 1);
    if (d > rng || (ang > 1.25 && d > 4 + P.R)) return false;
    const c = g.city, ey = e.y + 1.6, ty = P.y + 1.5 * P.R, s0 = 0.4 / d, s1 = Math.max(s0, 1 - (0.5 * P.R + 0.5) / d);
    if (c && c.rayBlocked && c.rayBlocked(e.x + dx * s0, ey + (ty - ey) * s0, e.z + dz * s0, e.x + dx * s1, ey + (ty - ey) * s1, e.z + dz * s1)) return false;
    const w = g.world; if (w && w.heightAt) for (let i = 1; i < 5; i++) { const u = i / 5; if (w.heightAt(e.x + dx * u, e.z + dz * u) > ey + (ty - ey) * u) return false; }
    tr.dist = d; return true;
  }
  shot(tr) {
    const g = this.g, P = g.player, e = tr.e; tr.h.recoil = 1; tr.h.root.updateMatrixWorld(true); const m = muzzle(tr.h, _v);
    const d = Math.hypot(P.x - e.x, P.z - e.z), mv = Math.hypot(P.vx || 0, P.vz || 0), pHit = clamp(0.78 - d / 150 - mv * 0.02 + 0.03 * P.R, 0.15, 0.9), hit = Math.random() < pHit;
    _w.set(P.x + (Math.random() - 0.5) * 0.6 * P.R, P.y + (0.9 + Math.random() * 0.9) * P.R, P.z + (Math.random() - 0.5) * 0.6 * P.R); if (!hit) _w.add(_p.set((Math.random() - 0.5) * (4 + P.R), (Math.random() - 0.3) * (2 + P.R), (Math.random() - 0.5) * (4 + P.R)));
    this.tracer(m, _w); g.fx.flash(m.x, m.y, m.z, 0.9, 0xffd890);
    if (hit) { const hp = this.o.shotHp ?? 0.007; if (P.hurt(null, P.massTarget * (this.o.shotMass ?? 0.0025), 'shot', P.x - e.x, P.z - e.z, hp) > 0) { g.fx.sparks(_w.x, _w.y, _w.z, 0.4 + 0.08 * P.R, 4, 0xffe0a0); } }
    else g.fx.dust(_w.x, g.ents.groundY(_w.x, _w.z) + 0.1, _w.z, 0.4, 1);
  }
  rocketShot(tr) {
    const g = this.g, P = g.player, e = tr.e; if (!g.fire || !P) return; tr.h.root.updateMatrixWorld(true); const t = tr.tube; t.updateWorldMatrix(true, false); _v.set(0, 0, 0.7).applyMatrix4(t.matrixWorld);
    g.fire('missile', { x: _v.x, y: _v.y, z: _v.z }, P, null); g.fx.smoke(_v.x - Math.sin(e.yaw) * 1.2, _v.y, _v.z - Math.cos(e.yaw) * 1.2, 1.4, 3, 0xaaaaaa);
    if ((this.rkSay = (this.rkSay || 0) - 1) <= 0) { this.rkSay = 3; this.say('TROOPER: Rocket out!'); }
  }
  tracer(a, b) { const t = this.tracers.find((x) => !x.visible) || this.tracers[0]; const u = t.userData, len = a.distanceTo(b); u.a.copy(a); u.b.copy(b); u.len = len; u.s = 0; u.life = len / 260; t.position.copy(a); t.lookAt(b); t.scale.set(1, 1, Math.min(4.5, len)); t.visible = true; }   /* a round on its way: a short streak at 260 m a second, not a line from gun to target */
  setMark(tr, kind) {
    if (!this.markMat) return; if (!kind) { if (tr.mark) tr.mark.visible = false; return; }
    if (!tr.mark) { tr.mark = new THREE.Sprite(this.markMat.q); tr.mark.scale.set(0.6, 0.6, 1); tr.mark.position.set(0, 2.35, 0); tr.mark.renderOrder = 9; tr.h.root.add(tr.mark); }
    tr.mark.material = kind === '!' ? this.markMat.x : this.markMat.q; tr.mark.visible = true;
  }
  tickTrooper(tr, dt) {
    const g = this.g, P = g.player, h = tr.h, e = tr.e; tr.k += dt; if (tr.dead) return;
    if (!e || e.abs || !e.alive) { tr.dead = true; return; }
    const cam = g.camera, dc = cam ? Math.hypot(cam.position.x - e.x, cam.position.z - e.z) : 0; tr.far = dc > 190 + 6 * (P ? P.R : 0); h.root.visible = !tr.far;
    /* perception (staggered) */
    tr.lookT -= dt; if (tr.lookT <= 0) { tr.lookT = tr.far ? 0.4 : 0.18; tr.vis = this.look(tr); }
    const d = P ? Math.hypot(P.x - e.x, P.z - e.z) : 1e9;
    if (tr.vis) { tr.aware = Math.min(1.4, tr.aware + dt * (0.8 + 9 / (1 + d / 8)) * (this.alert >= 2 ? 2.2 : 1)); tr.losT = 0; } else { tr.losT += dt; tr.aware = Math.max(0, tr.aware - dt * (tr.sees ? 0.15 : 0.28)); }
    const was = tr.sees; tr.sees = tr.aware >= 1 && tr.losT < 2; if (tr.sees) { this.lk = { x: P.x, z: P.z }; this.lastSeen = this.t; this.seenNow = true; if (!was) this.onSpot(tr); }
    this.setMark(tr, tr.sees ? '!' : tr.aware > 0.3 ? '?' : null);
    const toP = P ? Math.atan2(P.x - e.x, P.z - e.z) : 0;
    /* behaviour */
    if (tr.sees && tr.st !== 'flee') tr.st = 'engage';
    if (P && this.o.fleeR && P.R >= this.o.fleeR && d < 6 + 1.6 * P.R && tr.st !== 'flee') { tr.st = 'flee'; tr.k = 0; }
    if (tr.st === 'engage') {
      if (!tr.sees) { tr.st = 'go'; tr.goal = this.lk ? { x: this.lk.x + (Math.random() - 0.5) * 10, z: this.lk.z + (Math.random() - 0.5) * 10 } : { x: e.x, z: e.z }; tr.aimT = 0; tr.burst = 0; }
      else {
        const near = d < 4 + 1.0 * P.R;
        if (d > 95 && !near) { this.walk(tr, P.x, P.z, 5, dt); h.mode = 'run'; tr.aimT = 0; tr.burst = 0; }
        else {
          e.yaw += clamp(angD(e.yaw, toP), -6 * dt, 6 * dt); if (near) { const b = toP + Math.PI; this.walk(tr, e.x + Math.sin(b) * 6, e.z + Math.cos(b) * 6, 2.2, dt); e.yaw = toP; } else this.place(tr, e.x, e.z);
          h.mode = 'aim'; tr.aimT += dt; tr.fireT -= dt; const facing = Math.abs(angD(e.yaw, toP)) < 0.3;
          if (tr.burst > 0) { tr.burstT -= dt; if (tr.burstT <= 0) { tr.burst--; tr.burstT = 0.085; this.shot(tr); } }
          else if (tr.aimT > 0.5 && tr.fireT <= 0 && tr.vis && facing) { tr.fireT = 1.2 + Math.random() * 1.1; tr.burst = 3 + ((Math.random() * 3) | 0); tr.burstT = 0; if (!tr.far) this.rifleSfx(e.x, e.z, tr.burst); }
          if (tr.rocket) { tr.rocketT -= dt; if (tr.rocketT <= 0 && tr.vis && facing && this.alert >= 1.5 && d > 12) { tr.rocketT = 7 + Math.random() * 5; this.rocketShot(tr); } }
        }
        if ((tr.sayT -= dt) <= 0) { tr.sayT = 10 + Math.random() * 8; this.say(this.lineEngage(tr, P)); }
      }
    } else if (tr.st === 'go') {
      if (tr.aware > 0.3 && P) { e.yaw += clamp(angD(e.yaw, toP), -3 * dt, 3 * dt); this.walk(tr, P.x, P.z, 1.4, dt); h.mode = 'walk'; }
      else { const left = this.walk(tr, tr.goal.x, tr.goal.z, this.alert >= 2 ? 4.8 : 1.9, dt); h.mode = this.alert >= 2 ? 'run' : 'walk'; if (left < 3) { tr.st = 'search'; tr.searchT = 0; tr.sp = null; } }
    } else if (tr.st === 'search') {
      tr.searchT += dt; if (!tr.sp || Math.hypot(tr.sp.x - e.x, tr.sp.z - e.z) < 2 || tr.k > 8) { const c0 = this.lk || { x: e.x, z: e.z }, a = Math.random() * Math.PI * 2, r = 6 + Math.random() * 22; tr.sp = { x: c0.x + Math.sin(a) * r, z: c0.z + Math.cos(a) * r }; tr.k = 0; tr.pause = 1 + Math.random() * 1.5; }
      if (tr.pause > 0) { tr.pause -= dt; h.mode = 'search'; h.spd = 0; this.place(tr, e.x, e.z); } else { this.walk(tr, tr.sp.x, tr.sp.z, 1.6, dt); h.mode = 'search'; }
      if (tr.searchT > (this.alert >= 1 ? 30 : 14)) { tr.st = 'return'; tr.route = null; }
    } else if (tr.st === 'return') {
      const left = this.walk(tr, tr.post.x, tr.post.z, 1.7, dt); h.mode = 'walk'; if (left < 1.5) { tr.st = 'guard'; }
      if (this.alert >= 1.5 && this.lk) { tr.st = 'go'; tr.goal = { x: this.lk.x, z: this.lk.z }; }
    } else if (tr.st === 'flee') {
      const b = toP + Math.PI; this.walk(tr, e.x + Math.sin(b) * 20, e.z + Math.cos(b) * 20, 5.2, dt); h.mode = 'run'; if (P && d > 20 + 3 * P.R && tr.k > 4) { tr.st = 'go'; tr.goal = { x: e.x, z: e.z }; }
    } else { /* guard: stand the post, scan the street, turn to anything suspicious */
      this.place(tr, tr.post.x, tr.post.z); const want = tr.aware > 0.3 ? toP : tr.post.yaw + Math.sin(this.t * 0.35 + tr.scanPh) * 0.7; e.yaw += clamp(angD(e.yaw, want), -2.5 * dt, 2.5 * dt); h.mode = tr.aware > 0.3 ? 'aim' : 'idle'; h.spd = 0;
      if (this.alert >= 2.5 && this.lk && Math.hypot(this.lk.x - e.x, this.lk.z - e.z) < 140 && !tr.holdPost) { tr.st = 'go'; tr.goal = { x: this.lk.x, z: this.lk.z }; }
    }
    if (h.mode !== 'run' && h.mode !== 'walk' && h.mode !== 'search') h.spd = 0;
    h.look = P && tr.aware > 0.3 ? angD(e.yaw, toP) : 0; if (!tr.far) poseHuman(h, dt); else h.ph += dt * (h.spd || 0) * 4.3;
  }
  lineEngage(tr, P) { const big = P.R > 5, lines = big ? ['TROOPER: Contact! It is the size of a building!', 'TROOPER: Rounds are bouncing off it!', 'SERGEANT: Keep firing! Do not let it through!'] : ['TROOPER: Contact front! Engaging!', 'SERGEANT: Short bursts! Aim for the head!', 'TROOPER: I have eyes on the target!']; return lines[(Math.random() * lines.length) | 0]; }
  onSpot(tr) {
    const g = this.g; this.alert = Math.max(this.alert, 2.2); this.say(`TROOPER: Target in sight! ${fmtDistWord(tr.dist || 0)}!`);
    const now = performance.now() / 1000, d = tr.dist || 30;
    if (now - this.spotGap > 4 && g.audio && g.audio.svSting) { this.spotGap = now; g.audio.svSting('spot', d); }
    if (!this.seenEver) { this.seenEver = true; if (now - this.cineGap > 40 && this.beats.cineOk(tr) && !(g.cine && g.cine.active) && !tr.far) { this.cineGap = now; this.beats.play('spot', tr, this.o.spotText || 'THE ARMY HAS SEEN YOU'); } }
  }
  /** a squad of 3-4 troopers (one with a launcher once the alert is high) that runs to the last sighting */
  squad(x, z, yaw, n = 4, why = '') {
    const sq = { id: this.squads.length + 1, members: [] }; const ux = Math.cos(yaw), uz = -Math.sin(yaw);
    for (let i = 0; i < n; i++) { const o = (i - (n - 1) / 2) * 1.6, tr = this.spawnTrooper(x + ux * o, z + uz * o, yaw, { st: 'go', squad: sq, rocket: i === 0 && this.alert >= 2.5 }); if (!tr) break; tr.goal = this.lk ? { x: this.lk.x + (Math.random() - 0.5) * 12, z: this.lk.z + (Math.random() - 0.5) * 12 } : { x, z }; sq.members.push(tr); }
    if (!sq.members.length) return null; this.squads.push(sq); this.say(why || `COMMAND: Squad ${sq.id}, move to the last sighting.`); return sq;
  }
  /** an eaten entity (Story.onEat) */
  onEat(e) {
    const g = this.g, P = g.player; if (!e || !e.k || !P) return; const k = e.k;
    if (k.name === 'Soldier') { this.soldiersEaten++; this.alert = Math.min(5, Math.max(this.alert, 1.5) + 0.6); this.lk = { x: P.x, z: P.z }; if (this.t - (this.manT || -99) > 8) { this.manT = this.t; this.say(Math.random() < 0.5 ? 'SERGEANT: Man down! MAN DOWN!' : 'TROOPER: It ate him! It just ate him!'); } return; }
    if (k.cat === 'military') { this.alert = Math.min(5, this.alert + 0.8); this.lk = { x: P.x, z: P.z }; return; }
    if (k.group === 'person' || k.ai === 'walker') { this.alert = Math.min(5, this.alert + 0.08); }
  }
  /** once a frame (subclass tick calls this) */
  tickArmy(dt) {
    const g = this.g, P = g.player; if (!P) return; this.t += dt; this.seenNow = false;
    for (const tr of this.troops) this.tickTrooper(tr, dt);
    for (const t of this.tracers) if (t.visible) { const u = t.userData; if ((u.life -= dt) <= -0.02) t.visible = false; else { u.s = Math.min(u.len, u.s + 260 * dt); const l = Math.min(4.5, u.s); t.scale.z = Math.max(0.3, l); t.position.copy(u.a).lerp(u.b, Math.max(0, u.s - l * 0.5) / Math.max(0.01, u.len)); } }
    const ago = this.t - this.lastSeen;
    if (!this.seenNow && ago > 12 && this.alert > 0) this.alert = Math.max(this.o.alertFloor || 0, this.alert - dt * (this.alert > 2 ? 0.06 : 0.04));
    const hot = this.alert >= 2; if (this.wasHot && !hot && this.seenEver) this.onLost(); this.wasHot = hot;
    /* squads: one per alert level (max 4 out at once) */
    this.squads = this.squads.filter((s) => s.members.some((m) => m.alive)); this.dispT -= dt;
    const want = this.alert < 0.6 ? 0 : Math.min(this.o.maxSquads || 4, Math.ceil(this.alert - 0.4)), active = this.squads.filter((s) => s.members.some((m) => m.alive && m.st !== 'return' && m.st !== 'guard')).length;
    if (want > active && this.dispT <= 0 && this.lk) { this.dispT = this.o.squadGap || 11; const sp = this.squadSpawn(); if (sp) this.squad(sp.x, sp.z, sp.yaw, 4); }
    this.troops = this.troops.filter((tr) => !tr.dead);
    /* the regular military answers at its own sizes (game.updateMilitary); the radio tells you when it does */
    const ag = milAggro(P.R, g.tier | 0);
    if (!this.flags.armor && ag > MIL_ON && g.cfg.military) { this.flags.armor = true; this.alert = Math.max(this.alert, 2.5); this.say('COMMAND: Armor is cleared to engage. Tanks moving in.'); this.klaxon(null, null, 2, 0.5); }
    if (!this.flags.air && ag > MIL_ON && P.R >= 6 && g.cfg.military) { this.flags.air = true; this.say('COMMAND: Gunships are lifting off. Clear the airspace.'); }
    if (!this.flags.jets && P.R >= 10 && g.cfg.military) { this.flags.jets = true; this.say('COMMAND: Fast movers inbound. Danger close.'); }
  }
  squadSpawn() { return null; }
  onLost() { const g = this.g; this.say('COMMAND: We have lost visual. All squads, sweep the area.'); if (g.audio && g.audio.svSting) g.audio.svSting('lost', 0); }
  /** the panel's alert meter + last radio line */
  meter(label) {
    const L = this.level(), cols = ['#3a8a3a', '#c9a227', '#e07b22', '#d8452a', '#b0203a', '#7a1030'], bars = [1, 2, 3, 4, 5].map((i) => `<span style="display:inline-block;width:16px;height:8px;margin-right:3px;border-radius:2px;background:${i <= L ? cols[L] : 'rgba(35,36,58,.18)'}"></span>`).join('');
    const r = this.radio[0], seen = this.troops.some((c) => c.sees), sus = !seen && this.troops.some((c) => c.alive && c.aware > 0.3);
    return `<div class="g" style="margin-top:7px"><i>${seen ? '👁' : sus ? '?' : '·'}</i><span style="font-weight:800;letter-spacing:.06em;color:${cols[L]}">${label} ${ALERT_NAMES[L]}</span></div><div style="margin:3px 0 0 22px">${bars}</div>` + (r && this.t - r.t < 9 ? `<div style="margin-top:6px;font:600 11px/1.3 system-ui,sans-serif;opacity:.8">📻 ${r.s}</div>` : '');
  }
}

/* ------------------------------------------------------------------ roadblock (chapter 5): sandbags, a boom gate, a floodlight, a sign, two jeeps, three guards */
let RB_GEO = null;
function sandbagWall(len, layers, col0) {
  /* a curved wall of sandbags in local x (across the road), centred, split into chunks that fly apart when it is smashed */
  const chunks = [], n = Math.max(2, Math.round(len / 3.2)), bagW = 0.62, bagH = 0.26, bagD = 0.42;
  for (let c = 0; c < n; c++) {
    const G = new MGeo(), x0 = -len / 2 + c * len / n, x1 = x0 + len / n, cx = (x0 + x1) / 2;
    for (let y = 0; y < layers; y++) { const off = (y & 1) ? bagW / 2 : 0; for (let x = x0 + off + bagW / 2; x < x1 - bagW / 2 + 0.01; x += bagW + 0.02) { const z = 0.015 * (x * x); const k = 0.86 + 0.28 * Math.abs(Math.sin(x * 7.1 + y * 3.3)); G.box(bagW, bagH, bagD, new THREE.Color(col0).multiplyScalar(k).getHex(), x - cx, bagH / 2 + y * (bagH - 0.02), z, { ry: 0.04 * Math.sin(x * 5 + y) }); } }
    chunks.push({ geo: G.geo(), x: cx, z: 0.015 * cx * cx });
  }
  return chunks;
}
function roadblockGeo() {
  if (RB_GEO) return RB_GEO; const R = {};
  R.wallA = sandbagWall(10.5, 4, 0xb8a47a); R.wallB = sandbagWall(10.5, 4, 0xa8966c);
  R.post = new MGeo().box(0.35, 1.2, 0.35, 0xf2f2ee, 0, 0.6, 0).box(0.4, 0.3, 0.4, 0xd8261e, 0, 1.05, 0).box(0.5, 0.06, 0.5, 0x555555, 0, 0.03, 0).geo();
  const arm = new MGeo(); for (let i = 0; i < 9; i++) arm.box(0.8, 0.14, 0.14, i & 1 ? 0xf2f2ee : 0xd8261e, -0.4 - i * 0.8, 0, 0); R.arm = arm.geo();
  R.light = new MGeo().cyl(0.09, 0.13, 6.4, 0x55585c, 0, 3.2, 0, {}, 6).box(1.6, 0.08, 0.08, 0x55585c, 0, 6.3, 0).box(0.9, 0.6, 0.5, 0x2e3236, -0.55, 6.1, 0.2).box(0.9, 0.6, 0.5, 0x2e3236, 0.55, 6.1, 0.2).box(1.2, 0.12, 1.2, 0x3a3e42, 0, 0.06, 0)
    .cyl(0.08, 0.08, 1.4, 0x55585c, 0.5, 0.7, 0.5, { rz: 0.5 }, 5).cyl(0.08, 0.08, 1.4, 0x55585c, -0.5, 0.7, 0.5, { rz: -0.5 }, 5).geo();
  R.lamp = new THREE.PlaneGeometry(0.75, 0.45);
  R.jersey = new MGeo().box(3.2, 0.3, 0.7, 0xc8c4bc, 0, 0.15, 0).box(3.2, 0.55, 0.3, 0xd2cec6, 0, 0.55, 0).box(3.2, 0.1, 0.22, 0xd8261e, 0, 0.86, 0).geo();
  R.sign = new MGeo().box(0.1, 2.0, 0.1, 0x55585c, -0.95, 1.0, 0).box(0.1, 2.0, 0.1, 0x55585c, 0.95, 1.0, 0).geo();
  R.signFace = new THREE.PlaneGeometry(2.2, 1.1);
  return (RB_GEO = R);
}
let SIGN_MAT = null;
function signMat() { if (SIGN_MAT !== null) return SIGN_MAT; const t = textTex(['MILITARY', 'CHECKPOINT · NO ENTRY'], { f0: 40, f1: 22 }); SIGN_MAT = t ? new THREE.MeshBasicMaterial({ map: t, side: THREE.DoubleSide }) : false; return SIGN_MAT; }

class Roadblock {
  /* (x, z): where the road crosses the cordon line; (ix, iz): unit vector pointing into the cordon (the guards face it) */
  constructor(sys, x, z, ix, iz, i) {
    const g = sys.g; this.sys = sys; this.x = x; this.z = z; this.ix = ix; this.iz = iz; this.i = i; this.hp = 1; this.broken = false; this.parts = []; this.guards = []; this.jeeps = []; this.flying = [];
    this.yaw = Math.atan2(ix, iz); const y = g.ents.groundY(x, z); this.y = y; const G = roadblockGeo(), root = new THREE.Group(); root.position.set(x, y, z); root.rotation.y = this.yaw; sys.group.add(root); this.root = root;
    const add = (geo, px, py, pz, ry = 0, mat) => { const m = mmesh(geo, mat); m.position.set(px, py, pz); m.rotation.y = ry; root.add(m); this.parts.push(m); return m; };
    for (const c of G.wallA) add(c.geo, c.x - 4.2, 0, -1.6 + c.z);
    for (const c of G.wallB) add(c.geo, c.x + 4.2, 0, 2.2 + c.z, Math.PI);
    add(G.post, 9.6, 0, -4.8); this.arm = add(G.arm, 9.6, 1.0, -4.8); this.arm.userData.boom = true;
    add(G.jersey, -9.4, 0, -4.5, 0.15); add(G.jersey, 9.4, 0, 4.6, -0.12);
    const lt = add(G.light, -10.6, 0, 3.4, Math.PI); for (const s of [-1, 1]) { const l = new THREE.Mesh(G.lamp, lampMat()); l.position.set(s * 0.55, 6.1, -0.06); l.rotation.y = Math.PI; lt.add(l); }
    const sm = signMat(); if (sm) { const sg = add(G.sign, 6.2, 0, -7.5, 0); const f = new THREE.Mesh(G.signFace, sm); f.position.set(0, 1.55, -0.07); f.rotation.y = Math.PI; sg.add(f); const f2 = new THREE.Mesh(G.signFace, sm); f2.position.set(0, 1.55, 0.07); sg.add(f2); }
    /* jeeps: real entities, parked behind the line (edible once the hero outgrows them) */
    const L = (lx, lz) => ({ x: x + lx * Math.cos(this.yaw) + lz * Math.sin(this.yaw), z: z - lx * Math.sin(this.yaw) + lz * Math.cos(this.yaw) });
    for (const [lx, lz, a] of [[-5.5, -7.5, 0.5], [5.2, -9.2, -0.35]]) { const p = L(lx, lz), e = g.ents.add('jeep', p.x, g.ents.groundY(p.x, p.z) + 0.04, p.z, { yaw: this.yaw + a + Math.PI / 2 }); if (e) { e.parked = true; this.jeeps.push(e); } }
    /* guards: behind the sandbags, facing into the cordon */
    for (const [lx, lz] of [[-3.5, -2.8], [3.8, 1.0], [0.4, -5.6]]) { const p = L(lx, lz), tr = sys.spawnTrooper(p.x, p.z, this.yaw, { st: 'guard', rocket: lx > 3 && i % 2 === 0 }); if (tr) { tr.rb = this; this.guards.push(tr); } }
    this.L = L;
  }
  /** local coordinates of a world point (x across the road, z along it, + into the cordon) */
  local(px, pz) { const dx = px - this.x, dz = pz - this.z, c = Math.cos(this.yaw), s = Math.sin(this.yaw); return { lx: dx * c - dz * s, lz: dx * s + dz * c }; }
  damage(a) { if (this.broken) return; this.hp -= a; if (this.hp <= 0) this.smash(); }
  smash() {
    const sys = this.sys, g = sys.g, P = g.player; this.broken = true; this.hp = 0;
    const fx = g.fx; fx.dust(this.x, this.y + 1, this.z, 6, 10, 0xb8a47a); fx.chips(this.x, this.y + 1, this.z, 2, 8, 0xb8a47a); fx.addShake(0.35); g.sfx && g.sfx('crunch', this.x, this.z, 0.9, P.R);
    for (const m of this.parts) { const wp = m.getWorldPosition(_v), dx = wp.x - P.x, dz = wp.z - P.z, d = Math.hypot(dx, dz) || 1, sp = 7 + Math.random() * 6 + P.R; m.userData.v = { x: dx / d * sp + (Math.random() - 0.5) * 3, y: 5 + Math.random() * 6, z: dz / d * sp + (Math.random() - 0.5) * 3, wx: (Math.random() - 0.5) * 8, wz: (Math.random() - 0.5) * 8 }; this.flying.push(m); }
    sys.alert = Math.min(5, Math.max(sys.alert, 2) + 1.2); sys.lk = { x: P.x, z: P.z };
    sys.say(['CHECKPOINT ' + (this.i + 1) + ': We are overrun! Fall back!', 'COMMAND: Checkpoint ' + (this.i + 1) + ' is down. Plug that hole!', 'CHECKPOINT ' + (this.i + 1) + ': It went straight through the sandbags!'][this.i % 3]);
    for (const tr of this.guards) if (tr.alive) { tr.st = 'engage'; tr.aware = 1.2; }
    if (sys.onBreak) sys.onBreak(this);
  }
  tick(dt) {
    const sys = this.sys, g = sys.g, P = g.player; if (!P) return;
    if (!this.broken) {
      const { lx, lz } = this.local(P.x, P.z), r = 0.45 * P.R;
      if (Math.abs(lz) < 4 + r && Math.abs(lx) < 11 + r) { const sp = Math.hypot(P.vx || 0, P.vz || 0); this.damage(dt * (0.7 + 0.12 * sp) * (P.dashT > 0 ? 3 : 1) * clamp(P.R / 3, 0.4, 3)); }
      for (const e of this.jeeps) if (!e.alive || e.abs || e.top) { this.jeeps = this.jeeps.filter((x) => x !== e); this.damage(0.35); }
    }
    for (let i = this.flying.length - 1; i >= 0; i--) {
      const m = this.flying[i], v = m.userData.v; v.y -= 22 * dt; const wp = m.getWorldPosition(_v); let nx = wp.x + v.x * dt, ny = wp.y + v.y * dt, nz = wp.z + v.z * dt; const gy = g.ents.groundY(nx, nz);
      m.rotation.x += v.wx * dt; m.rotation.z += v.wz * dt;
      if (ny < gy) { ny = gy; v.x *= 0.4; v.z *= 0.4; v.y = Math.abs(v.y) > 4 ? -v.y * 0.25 : 0; v.wx *= 0.5; v.wz *= 0.5; if (Math.abs(v.y) < 0.5 && Math.hypot(v.x, v.z) < 0.6) { this.flying.splice(i, 1); } }
      _w.set(nx, ny, nz); this.root.worldToLocal(_w); m.position.copy(_w);
    }
  }
}

/* ------------------------------------------------------------------ chapter 5: CONTAINMENT */
export class Cordon extends MilSys {
  constructor(g, story) {
    super(g, story, { alert: 0.6, firstSquad: 20, maxTroops: 34, shotHp: 0.0065, shotMass: 0.0025, spotText: 'THE ARMY · YOU HAVE BEEN SEEN' });
    const P = g.player, Cc = (g.city && g.city.center) || { x: 0, z: 0 }; const sx = P.x, sz = P.z; let dx = Cc.x - sx, dz = Cc.z - sz; const L = Math.hypot(dx, dz) || 1; dx /= L; dz /= L;
    /* the cordon: a ring around the stretch of shore where the beast came ashore; you start inside it, near the water */
    this.RC = 235; this.cx = sx + dx * 175; this.cz = sz + dz * 175; this.out = false; this.blocks = []; this.brokenN = 0;
    this.buildRoadblocks(); this.ring(); this.patrols(); { const R0 = g.player ? g.player.R : 3; this.need = Math.max(3, Math.min(this.blocks.length - 1, 6, 3 + Math.ceil((R0 - 3.1) / 0.3))); }   /* a hero that comes in bigger than the 7 m of a normal player has more of the ring to smash: three roadblocks, up to six (it was through in 74 s) */
    this.say('COMMAND: The quarantine line is closed. Nothing gets out.');
    this.warm((tmp) => { const G = roadblockGeo(); tmp.add(mmesh(G.wallA[0].geo)); const sm = signMat(); if (sm) tmp.add(new THREE.Mesh(G.signFace, sm)); if (this.ringMesh) tmp.add(new THREE.Mesh(this.ringMesh.geometry, this.ringMesh.material)); });
  }
  dist() { const P = this.g.player; return Math.hypot(P.x - this.cx, P.z - this.cz); }
  /** roadblocks where the roads cross the ring (spread around it, on land) */
  buildRoadblocks() {
    const g = this.g, ns = this.nodes(), RC = this.RC, cand = [], seen = new Set();
    for (const a of ns) for (const b of a.adj || []) {
      const key = a.x < b.x || (a.x === b.x && a.z < b.z) ? a.x + ',' + a.z + ',' + b.x + ',' + b.z : b.x + ',' + b.z + ',' + a.x + ',' + a.z; if (seen.has(key)) continue; seen.add(key);
      const da = Math.hypot(a.x - this.cx, a.z - this.cz), db = Math.hypot(b.x - this.cx, b.z - this.cz); if ((da - RC) * (db - RC) > 0) continue;
      const inn = da < db ? a : b, out = da < db ? b : a, di = Math.min(da, db), dO = Math.max(da, db), u = (RC - di) / Math.max(1e-3, dO - di), x = inn.x + (out.x - inn.x) * u, z = inn.z + (out.z - inn.z) * u;
      let ix = inn.x - out.x, iz = inn.z - out.z; const l = Math.hypot(ix, iz) || 1; ix /= l; iz /= l;
      if (g.world.heightAt(x, z) < SEA + 0.5) continue; cand.push({ x, z, ix, iz, a: Math.atan2(x - this.cx, z - this.cz) });
    }
    cand.sort((p, q) => p.a - q.a); const pick = []; for (const c of cand) if (pick.every((p) => Math.hypot(p.x - c.x, p.z - c.z) > 60)) pick.push(c);
    pick.slice(0, 8).forEach((c, i) => { try { this.blocks.push(new Roadblock(this, c.x, c.z, c.ix, c.iz, i)); } catch (e) { console.error('roadblock', e); } });
  }
  /** the quarantine line on the ground: a red band that follows the terrain */
  ring() {
    const g = this.g, N = 160, pos = [], idx = []; for (let i = 0; i <= N; i++) { const a = i / N * Math.PI * 2; for (const r of [this.RC - 1.2, this.RC + 1.2]) { const x = this.cx + Math.sin(a) * r, z = this.cz + Math.cos(a) * r; pos.push(x, Math.max(g.ents.groundY(x, z), SEA) + 0.35, z); } if (i < N) { const k = i * 2; idx.push(k, k + 1, k + 2, k + 1, k + 3, k + 2); } }
    const geo = new THREE.BufferGeometry(); geo.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); geo.setIndex(idx); geo.computeBoundingSphere();
    const m = new THREE.Mesh(geo, new THREE.MeshBasicMaterial({ color: 0xff3a2a, transparent: true, opacity: 0.45, depthWrite: false, side: THREE.DoubleSide, polygonOffset: true, polygonOffsetFactor: -4, polygonOffsetUnits: -4 })); m.renderOrder = 2; m.frustumCulled = false; this.group.add(m); this.ringMesh = m;
  }
  /** two patrols walking the streets inside the line */
  patrols() {
    const ns = this.nodes().filter((n) => { const d = Math.hypot(n.x - this.cx, n.z - this.cz); return d < this.RC - 50 && d > 40; }); const P = this.g.player;
    for (let k = 0; k < 2 && ns.length; k++) { let n = null; for (let i = 0; i < 20; i++) { const c = ns[(Math.random() * ns.length) | 0]; if (Math.hypot(c.x - P.x, c.z - P.z) > 90) { n = c; break; } } if (!n) continue;
      const sq = { id: this.squads.length + 1, members: [], patrol: true }; for (let i = 0; i < 3; i++) { const tr = this.spawnTrooper(n.x + i * 1.6, n.z + i * 0.8, 0, { st: 'search', squad: sq }); if (tr) { tr.searchT = -60; sq.members.push(tr); } } if (sq.members.length) this.squads.push(sq); }
  }
  /** objective marker: the way out: just past the nearest checkpoint on the line (a smashed one first) */
  exitMark() { const P = this.g.player; if (!P || this.out) return null; let best = null, bd = 1e9; for (const b of this.blocks) { const d = Math.hypot(b.x - P.x, b.z - P.z) + (b.broken ? 0 : 60); if (d < bd) { bd = d; best = b; } } let x, z; if (best) { const dx = best.x - this.cx, dz = best.z - this.cz, L = Math.hypot(dx, dz) || 1; x = best.x + dx / L * 26; z = best.z + dz / L * 26; } else { let dx = P.x - this.cx, dz = P.z - this.cz; const L = Math.hypot(dx, dz) || 1; x = this.cx + dx / L * (this.RC + 20); z = this.cz + dz / L * (this.RC + 20); } let y = 0; try { y = this.g.ents.groundY(x, z); } catch (e) { /* sea */ } return { x, y: Math.max(0, y), z, h: 3, label: 'WAY OUT', near: 5 }; }
  squadSpawn() {
    const P = this.g.player, live = this.blocks.filter((b) => !b.broken); let best = null, bd = 1e9;
    for (const b of (live.length ? live : this.blocks)) { const d = Math.hypot(b.x - P.x, b.z - P.z); if (d > 60 && d < bd) { bd = d; best = b; } }
    if (!best) return null; const p = best.L(0, -12); return { x: p.x, z: p.z, yaw: best.yaw };
  }
  onCarve(ax, ay, az, bx, by, bz, r) { for (const b of this.blocks) if (!b.broken) { const d = segDist(b.x, b.y + 1, b.z, ax, ay, az, bx, by, bz); if (d < r + 10) b.damage(0.08 * r * (1 - clamp((d - r) / 10, 0, 1)) + 0.02); } }
  onBreak() { this.brokenN = this.blocks.filter((b) => b.broken).length; }
  tick(dt) {
    const g = this.g, P = g.player; if (!P) return; this.tickArmy(dt);
    for (const b of this.blocks) b.tick(dt);
    if (this.ringMesh) this.ringMesh.material.opacity = 0.32 + 0.16 * Math.sin(this.t * 3);
    if (!this.out && this.dist() > this.RC + 25 && !P.inWater && g.world.heightAt(P.x, P.z) > SEA + 0.5) { this.out = true; this.alert = Math.min(5, this.alert + 1.5); this.lk = { x: P.x, z: P.z }; this.say('COMMAND: It is through the line! The cordon is broken!'); this.klaxon(null, null, 3, 0.6); }
  }
  hud() { return this.meter('CORDON'); }
}
