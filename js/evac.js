// SURVIVAL evacuation: when the survival clock runs out a rescue helicopter comes in and lands at a marked landing zone near the survivor. Reach it before
// it has to leave (EVAC_T seconds from the end of the clock, its flight in included) and you escape; miss it and you are left behind. The monsters keep going.
// g.evac = the Evac object while it runs (read by game.js / ui.js / endings.js):
//   state: 'inbound' | 'descend' | 'landed' | 'boarding' | 'leaving'     result: '' | 'escaped' | 'stranded' | 'eaten' | 'died'
//   left (s to go), lz {x, y, z}, act (camera actor of the helicopter: x / y / z / R / yaw), hud(ui, $), map(ctx2d, toM), depart(), board(P), dispose()
import * as THREE from 'three';
import { KIND_LIST } from './kinds.js';
import { SEA } from './world.js';
import { fmtDist } from './units.js';   /* the Units setting */

export const EVAC_T = 45;           // seconds from the end of the clock until the helicopter must leave
export const BOARD_D = 5.2;          // boarding reach (m)
const ALT = 62, FAR = 300, SPEED = 34, DESC_T = 3.6, H_R = 3.4;   // approach altitude / distance (m), cruise speed, descent time, camera unit of the helicopter
const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
const smooth = (u) => { u = clamp(u, 0, 1); return u * u * (3 - 2 * u); };
const fmt = (s) => { s = Math.max(0, Math.ceil(s)); return Math.floor(s / 60) + ':' + String(s % 60).padStart(2, '0'); };

// ------------------------------------------------------------------ the helicopter (an original rescue design: white body, red nose band, yellow stripe)
function buildHeli() {
  const geos = [], mats = [], grp = new THREE.Group();
  const M = (c, o = {}) => { const m = new THREE.MeshStandardMaterial(Object.assign({ color: c, roughness: 0.45, metalness: 0.15 }, o)); mats.push(m); return m; };
  const add = (geo, mat, x, y, z, par = grp) => { geos.push(geo); const o = new THREE.Mesh(geo, mat); o.position.set(x, y, z); o.castShadow = true; par.add(o); return o; };
  const white = M(0xf1f1ec), red = M(0xd8261c), yel = M(0xf4c21a), dark = M(0x23262b, { roughness: 0.7 }), glass = M(0x1a3550, { roughness: 0.1, metalness: 0.6 }), lamp = M(0xff3020, { emissive: 0xff2010, emissiveIntensity: 2 });
  const body = add(new THREE.SphereGeometry(1.45, 18, 12), white, 0, 1.9, 0.3); body.scale.set(1, 0.92, 2.05);
  const nose = add(new THREE.SphereGeometry(1.2, 16, 10), red, 0, 1.75, 2.35); nose.scale.set(1.05, 0.9, 0.9);
  const cock = add(new THREE.SphereGeometry(1.05, 16, 10), glass, 0, 2.15, 2.0); cock.scale.set(1.08, 0.78, 1.05);
  const stripe = add(new THREE.BoxGeometry(2.92, 0.22, 3.6), yel, 0, 1.55, 0.2); stripe.scale.set(1, 1, 1);
  const boom = add(new THREE.CylinderGeometry(0.36, 0.62, 5.6, 10), white, 0, 2.25, -3.9); boom.rotation.x = Math.PI / 2;
  const fin = add(new THREE.BoxGeometry(0.16, 1.8, 0.95), red, 0, 2.95, -6.55); fin.rotation.x = -0.25;
  add(new THREE.BoxGeometry(1.7, 0.12, 0.6), white, 0, 2.35, -6.0);
  const door = add(new THREE.BoxGeometry(0.06, 1.15, 1.25), dark, 1.43, 1.95, 0.35); door.visible = true;
  add(new THREE.BoxGeometry(0.06, 1.15, 1.25), dark, -1.43, 1.95, 0.35);
  for (const s of [-1, 1]) { add(new THREE.CylinderGeometry(0.09, 0.09, 4.4, 8), dark, s * 1.15, 0.12, 0.4).rotation.x = Math.PI / 2; for (const z of [-0.5, 1.4]) { const st = add(new THREE.CylinderGeometry(0.07, 0.07, 1.0, 6), dark, s * 1.0, 0.6, z); st.rotation.z = s * 0.35; } }
  const mast = add(new THREE.CylinderGeometry(0.16, 0.22, 0.6, 8), dark, 0, 3.4, 0.4);
  const rotor = new THREE.Group(); rotor.position.set(0, 3.75, 0.4); grp.add(rotor); add(new THREE.CylinderGeometry(0.32, 0.32, 0.2, 10), dark, 0, 0, 0, rotor);
  for (let i = 0; i < 4; i++) { const b = add(new THREE.BoxGeometry(0.42, 0.05, 6.4), dark, 0, 0.02, 0, rotor); b.rotation.y = i * Math.PI / 2; b.position.set(Math.sin(i * Math.PI / 2) * 3.2, 0.02, Math.cos(i * Math.PI / 2) * 3.2); }
  const disc = add(new THREE.CircleGeometry(6.5, 32), new THREE.MeshBasicMaterial({ color: 0x202226, transparent: true, opacity: 0.16, depthWrite: false, side: THREE.DoubleSide }), 0, 0.03, 0, rotor); disc.rotation.x = -Math.PI / 2; disc.castShadow = false; mats.push(disc.material);
  const tail = new THREE.Group(); tail.position.set(0.22, 2.75, -6.6); grp.add(tail);
  for (let i = 0; i < 2; i++) { const b = add(new THREE.BoxGeometry(0.04, 1.6, 0.18), dark, 0, 0, 0, tail); b.rotation.x = i * Math.PI / 2; }
  const beacon = add(new THREE.SphereGeometry(0.16, 8, 6), lamp, 0, 3.0, -1.6); beacon.castShadow = false;
  const searchMat = new THREE.MeshBasicMaterial({ color: 0xfff2c8, transparent: true, opacity: 0.0, depthWrite: false, blending: THREE.AdditiveBlending, fog: false }); mats.push(searchMat);
  const cone = add(new THREE.ConeGeometry(4.5, 26, 18, 1, true), searchMat, 0, -11.5, 2.0); cone.castShadow = false;
  return { grp, rotor, tail, beacon, cone, door, geos, mats };
}

// ------------------------------------------------------------------ the landing zone marker (pulsing ground ring + light pillar)
function buildMarker() {
  const grp = new THREE.Group(), geos = [], mats = [];
  const ringM = new THREE.MeshBasicMaterial({ color: 0xffd040, transparent: true, opacity: 0.85, depthWrite: false, blending: THREE.AdditiveBlending, fog: false, side: THREE.DoubleSide }); mats.push(ringM);
  const ring = new THREE.Mesh(new THREE.RingGeometry(6.2, 7.0, 48), ringM); ring.rotation.x = -Math.PI / 2; ring.position.y = 0.12; geos.push(ring.geometry); grp.add(ring);
  const ring2 = new THREE.Mesh(new THREE.RingGeometry(3.2, 3.6, 40), ringM); ring2.rotation.x = -Math.PI / 2; ring2.position.y = 0.13; geos.push(ring2.geometry); grp.add(ring2);
  const hM = new THREE.MeshBasicMaterial({ color: 0xffe070, transparent: true, opacity: 0.9, depthWrite: false, blending: THREE.AdditiveBlending, fog: false, side: THREE.DoubleSide }); mats.push(hM);
  for (const [w, d, x] of [[0.5, 3.4, -0.9], [0.5, 3.4, 0.9], [1.3, 0.5, 0]]) { const b = new THREE.Mesh(new THREE.PlaneGeometry(w, d), hM); b.rotation.x = -Math.PI / 2; b.position.set(x, 0.14, 0); geos.push(b.geometry); grp.add(b); }
  const pM = new THREE.MeshBasicMaterial({ color: 0xffc848, transparent: true, opacity: 0.22, depthWrite: false, blending: THREE.AdditiveBlending, fog: false, side: THREE.DoubleSide }); mats.push(pM);
  const pillar = new THREE.Mesh(new THREE.CylinderGeometry(0.9, 1.6, 140, 16, 1, true), pM); pillar.position.y = 70; geos.push(pillar.geometry); grp.add(pillar);
  for (const o of grp.children) { o.castShadow = false; o.receiveShadow = false; o.renderOrder = 3; }
  return { grp, ring, ring2, pillar, ringM, pM, geos, mats };
}

// ------------------------------------------------------------------ landing zone: open sky, dry walkable ground, 45..120 m from the survivor, away from the monsters
function pickLZ(g, P) {
  const C = g.city, gy = (x, z) => g.ents.groundY(x, z), open = (x, z) => {
    const y0 = gy(x, z); if (y0 < SEA + 0.4 || !C || !C.solidAt) return y0 >= SEA + 0.4;
    for (const [dx, dz] of [[0, 0], [5, 0], [-5, 0], [0, 5], [0, -5], [3.5, 3.5], [-3.5, -3.5], [3.5, -3.5], [-3.5, 3.5]]) for (let y = y0 + 0.8; y < y0 + 90; y += 4) if (C.solidAt(x + dx, y, z + dz)) return false;
    return true;
  };
  const pts = [];
  for (const k of KIND_LIST) if (k.group === 'person' && k.batch) for (const e of k.batch.list) if (e.alive && !e.abs && !e.indoor) { const d = Math.hypot(e.x - P.x, e.z - P.z); if (d > 40 && d < 125) pts.push(e); }
  let best = null, bs = -1e9;
  for (let i = 0; i < Math.min(90, pts.length * 2); i++) {
    const e = pts[(Math.random() * pts.length) | 0]; if (!e) continue; const x = e.x, z = e.z; if (!open(x, z)) continue;
    let s = -Math.abs(Math.hypot(x - P.x, z - P.z) - 75) * 0.4 + Math.random() * 8;
    for (const m of g.monsters) { if (m === P || !m.alive || m.human) continue; const d = Math.hypot(m.x - x, m.z - z) - 0.5 * m.R; s += clamp(d, 0, 140) * 0.25; }
    if (s > bs) { bs = s; best = { x, z }; }
  }
  if (!best) for (let k = 0; k < 40 && !best; k++) { const a = Math.random() * Math.PI * 2, r = 40 + Math.random() * 60, x = P.x + Math.cos(a) * r, z = P.z + Math.sin(a) * r; if (open(x, z)) best = { x, z }; }
  if (!best) best = { x: P.x + 8, z: P.z + 8 };
  best.y = gy(best.x, best.z); return best;
}

// ------------------------------------------------------------------ rotor sound: filtered noise, chopped ~12 times a second, level by distance (silent when there is no audio); low-pass and pan from the listener (audio.js att) every step
export function rotorSound(audio, key = 'evac', o = {}) {   /* SIEGE: o.lease: the loop ends by itself when nobody sets it any more; o.rate: blade beats per second; o.gain */
  const c = audio && audio.ctx, out = audio && (audio.sfxBus || audio.master); if (!c || !out) return null;
  try {
    const len = c.sampleRate, buf = c.createBuffer(1, len, c.sampleRate), d = buf.getChannelData(0); for (let i = 0; i < len; i++) d[i] = Math.random() * 2 - 1;
    const src = c.createBufferSource(); src.buffer = buf; src.loop = true;
    const lp = c.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = 520; lp.Q.value = 0.8;
    const chop = c.createGain(); chop.gain.value = 0.55; const lfo = c.createOscillator(); lfo.type = 'triangle'; lfo.frequency.value = o.rate || 12.5; const lfoG = c.createGain(); lfoG.gain.value = 0.45; lfo.connect(lfoG); lfoG.connect(chop.gain);
    const vol = c.createGain(); vol.gain.value = 0; const dlp = c.createBiquadFilter(); dlp.type = 'lowpass'; dlp.frequency.value = 20000; dlp.Q.value = 0.5; const pn = c.createStereoPanner ? c.createStereoPanner() : null;
    src.connect(lp); lp.connect(chop); chop.connect(vol); vol.connect(dlp); if (pn) { dlp.connect(pn); pn.connect(out); } else dlp.connect(out); src.start(); lfo.start();
    if (audio.regLoop) audio.regLoop(key, [src, lfo], vol, { lease: o.lease || 0, onStop: o.onStop, nodes: [vol, chop, lp, lfoG, dlp, pn].filter(Boolean) });   /* LOOPS: a session reset or the title screen stops it even if the rescue was never disposed */
    return { set(v, x, z) { try { const t = c.currentTime; if (o.lease && audio.touchLoop) audio.touchLoop(key); vol.gain.setTargetAtTime(clamp(v, 0, 1) * 0.9 * (o.gain || 1) * (o.lease && audio.att && Number.isFinite(x) ? audio.att(x, z, 2).g : 1), t, 0.15); const A = audio.att && Number.isFinite(x) ? audio.att(x, z, 2) : null; if (A) { dlp.frequency.setTargetAtTime(A.fc, t, 0.05); if (pn) pn.pan.setTargetAtTime(A.pan, t, 0.05); } } catch (e) { /* closed */ } }, stop() { try { const t = c.currentTime; vol.gain.setTargetAtTime(0, t, 0.25); src.stop(t + 1.2); lfo.stop(t + 1.2); } catch (e) { /* stopped */ } } };
  } catch (e) { return null; }
}

/** Game.warmup, behind the loading screen: a Survival match gets its helicopter and its landing marks now, hidden far below, instead of six shader programs in the frame the clock runs out. They are drawn once in the
 *  first frame (still black), because the shadow's programs are made only by drawing; the rescue then takes these same objects. Any other game clears what the last match left */
export function prewarmEvac(g) {
  const old = g._evWarm; if (old) { g._evWarm = null; for (const x of [old.H, old.Mk]) { try { if (x.grp.parent) x.grp.parent.remove(x.grp); if (x.dispose) x.dispose(); else x.grp.traverse((o) => { if (o.geometry) o.geometry.dispose(); if (o.material) o.material.dispose(); }); } catch (e) { /* gone */ } } }
  if (!g.cfg || g.cfg.mode !== 'survival' || g.cfg.attract || !g.scene) return; const w = (g._evWarm = { H: buildHeli(), Mk: buildMarker(), cull: [] }); let last = null;
  for (const x of [w.H, w.Mk]) { x.grp.position.set(0, -900, 0); x.grp.traverse((o) => { if (o.isMesh) { w.cull.push([o, o.frustumCulled]); o.frustumCulled = false; last = o; } }); g.scene.add(x.grp); }
  if (last) last.onAfterRender = () => { last.onAfterRender = () => {}; setTimeout(() => { if (g._evWarm !== w) return; w.H.grp.visible = w.Mk.grp.visible = false; for (const [o, c] of w.cull) o.frustumCulled = c; }, 0); };
}

export class Evac {
  constructor(g, o = {}) {   /* co-op (js/coop.js): o.anchor = the survivor to land near, o.lz = the host's landing zone on the guest's PC */
    this.g = g; const P = o.anchor || g.player; this.state = 'inbound'; this.result = ''; this.left = EVAC_T; this.t = 0; this.st = 0; this.boarded = false;
    this.lz = o.lz ? { x: o.lz.x, y: o.lz.y, z: o.lz.z } : pickLZ(g, P);
    // come in from the sea side of the landing zone, high and fast
    const a0 = Math.atan2(this.lz.z, this.lz.x), ax = Math.cos(a0), az = Math.sin(a0); this.from = { x: this.lz.x + ax * FAR, z: this.lz.z + az * FAR };
    const w = g._evWarm; g._evWarm = null; this.H = w ? w.H : buildHeli(); this.Mk = w ? w.Mk : buildMarker(); if (w) { for (const [o, c] of w.cull) o.frustumCulled = c; this.H.grp.visible = this.Mk.grp.visible = true; } g.scene.add(this.H.grp); g.scene.add(this.Mk.grp);
    this.Mk.grp.position.set(this.lz.x, this.lz.y, this.lz.z);
    this.act = { x: this.from.x, y: this.lz.y + ALT, z: this.from.z, R: H_R, yaw: Math.atan2(this.lz.x - this.from.x, this.lz.z - this.from.z), alive: true };
    this.lzAct = { x: this.lz.x, y: this.lz.y, z: this.lz.z, R: H_R, yaw: this.act.yaw };
    this.pitch = 0; this.roll = 0; this.spin = 0; this.dustT = 0; this.flyDir = null;
    this.snd = rotorSound(g.audio);
    this.place();
    try { g.hud.toast('THE CLOCK RAN OUT', 'A rescue helicopter is coming. Get to the landing zone!', 'swallow'); } catch (e) { /* no hud */ }
    try { g.sfx('alarm', P.x, P.z, 0.5, 1); } catch (e) { /* no audio */ }
    this.mkEl = null;
  }
  get heliDist() { const P = this.g.player; return Math.hypot(P.x - this.act.x, P.z - this.act.z); }
  get lzDist() { const P = this.g.player; return Math.hypot(P.x - this.lz.x, P.z - this.lz.z); }
  /** per game step (scaled dt) */
  update(dt) {
    const g = this.g, P = g.player, A = this.act; this.t += dt; this.st += dt;
    if (this.state !== 'leaving' && this.state !== 'boarding' && !this.result) this.left -= dt;
    if (this.state === 'inbound') {
      const dx = this.lz.x - A.x, dz = this.lz.z - A.z, d = Math.hypot(dx, dz), sp = Math.min(SPEED, 4 + d * 0.5);
      if (d < 1.5) { this.state = 'descend'; this.st = 0; this.y0 = A.y; }
      else { const k = Math.min(d, sp * dt) / d; A.x += dx * k; A.z += dz * k; A.yaw = Math.atan2(dx, dz); this.pitch = 0.18 * clamp(d / 60, 0, 1); A.y = this.lz.y + ALT - 18 * (1 - clamp(d / 120, 0, 1)); }
    } else if (this.state === 'descend') {
      const u = smooth(this.st / DESC_T); A.y = this.y0 + (this.lz.y - this.y0) * u; this.pitch *= 0.95; A.x += (this.lz.x - A.x) * 0.1; A.z += (this.lz.z - A.z) * 0.1;
      if (this.st >= DESC_T) { this.state = 'landed'; this.st = 0; A.y = this.lz.y; }
    } else if (this.state === 'leaving') {
      const t = this.st, climb = Math.min(t, 3) * 7 + Math.max(0, t - 3) * 9; A.y = this.lz.y + climb + (this.leaveY0 || 0);
      if (t > 1.6) { const f = this.flyDir || (this.flyDir = this.sunward()), sp = Math.min(46, (t - 1.6) * 16); A.x += f.x * sp * dt; A.z += f.z * sp * dt; let dy = Math.atan2(f.x, f.z) - A.yaw; dy = Math.atan2(Math.sin(dy), Math.cos(dy)); A.yaw += dy * Math.min(1, dt * 1.6); this.pitch = Math.min(0.26, (t - 1.6) * 0.12); }
    }
    // rotor wash on the ground while low
    const gy = this.lz.y, low = A.y - gy; this.dustT -= dt; if (low < 22 && this.dustT <= 0 && g.fx) { this.dustT = 0.12; const r = 4 + Math.random() * 5, a = Math.random() * 6.283; g.fx.dust(A.x + Math.cos(a) * r, gy + 0.3, A.z + Math.sin(a) * r, 2.2, 2, 0xc8bca8, 0.6); }
    // boarding (offered while the skids are near the ground)
    if (g.coop) g.coop.evacRule(this, low);   /* co-op: boarding and departure follow the team rule (js/coop.js) */
    else if (!this.result && P && P.alive && !P.dead && (this.state === 'landed' || (this.state === 'descend' && low < 3)) && this.heliDist < BOARD_D) { this.result = 'escaped'; this.state = 'boarding'; this.st = 0; g.end('victory', 'You reached the helicopter and escaped the city.'); }
    else if (!this.result && this.left <= 0 && P && P.alive && !P.dead) { this.result = 'stranded'; g.end('victory', 'You outlasted the clock, but the helicopter had to leave without you.'); }
    this.place(dt);
    if (this.snd) { const cam = g.camera.position, d = Math.hypot(cam.x - A.x, cam.y - A.y, cam.z - A.z); this.snd.set(1 / (1 + d / 45), A.x, A.z); }
  }
  sunward() { const w = this.g.world, s = (w && w.sunDir) || { x: 1, z: 0.3 }; let x = s.x, z = s.z, l = Math.hypot(x, z); if (l < 0.1) { x = 1; z = 0; l = 1; } return { x: x / l, z: z / l }; }
  depart() { if (this.state === 'leaving') return; this.state = 'leaving'; this.st = 0; this.leaveY0 = Math.max(0, this.act.y - this.lz.y); }
  board(P) { this.boarded = true; if (P && P.model && P.model.group) P.model.group.visible = false; if (P) { P.invuln = 1e6; P.in.x = P.in.z = 0; } }
  place(dt = 0) {
    const H = this.H, A = this.act, M = this.Mk; this.spin += dt * 38; H.rotor.rotation.y = this.spin; H.tail.rotation.x = this.spin * 1.6;
    H.grp.position.set(A.x, A.y, A.z); H.grp.rotation.set(0, 0, 0); H.grp.rotateY(A.yaw); H.grp.rotateX(this.pitch);
    H.beacon.visible = (this.t * 1.6) % 1 < 0.35; H.cone.material.opacity = this.state === 'inbound' || this.state === 'descend' ? 0.12 : 0;
    const pu = 0.5 + 0.5 * Math.sin(this.t * 5); M.ringM.opacity = 0.45 + 0.45 * pu; M.ring.scale.setScalar(1 + 0.06 * pu); M.pM.opacity = this.state === 'leaving' ? Math.max(0, M.pM.opacity - dt) : 0.14 + 0.1 * pu;
    M.grp.visible = !this.result || this.state !== 'leaving';
  }
  // ---------------- HUD (ui.js survTick calls this every ~0.08 s)
  hud(ui, $) {
    const g = this.g, P = g.player, tEl = $('h-timer'), pEl = $('h-pct'), d = Math.round(this.lzDist), txt = this.state === 'inbound' ? 'Helicopter inbound' : this.state === 'descend' ? 'Helicopter landing' : 'Board the helicopter';
    if (tEl) { tEl.textContent = fmt(this.left); tEl.classList.toggle('danger', true); }
    if (pEl) pEl.textContent = `${txt}! · ${fmtDist(d, 1)} · leaves in ${fmt(this.left)}`;
    const w = $('h-world'); if (w) w.style.width = (clamp(this.left / EVAC_T, 0, 1) * 100).toFixed(1) + '%';
    this.marker(g, P, d);
  }
  marker(g, P, d) {
    let el = this.mkEl; if (!el) { const host = document.getElementById('hud'); if (!host) return; el = this.mkEl = document.createElement('div'); el.id = 'evac-mk'; el.innerHTML = '<i></i><b></b>';
      el.style.cssText = 'position:absolute;left:0;top:0;transform:translate(-50%,-50%);display:flex;flex-direction:column;align-items:center;gap:2px;pointer-events:none;z-index:3;font-weight:900;font-size:13px;letter-spacing:.06em;color:#ffe070;text-shadow:0 2px 0 #000,0 0 8px #000;white-space:nowrap';
      el.firstChild.style.cssText = 'display:block;width:26px;height:26px;border:3px solid #ffd040;border-radius:50%;box-shadow:0 0 12px rgba(255,208,64,.8),inset 0 0 8px rgba(255,208,64,.6);background:rgba(0,0,0,.35) center/14px 14px no-repeat;position:relative';
      el.firstChild.innerHTML = '<span style="position:absolute;inset:0;display:flex;align-items:center;justify-content:center;font-size:14px;color:#ffe070">H</span>'; host.appendChild(el); }
    const cam = g.camera, v = this._v || (this._v = new THREE.Vector3()); v.set(this.lz.x, this.lz.y + 6, this.lz.z).project(cam);
    let x = v.x, y = v.y; const behind = v.z > 1; if (behind) { x = -x; y = -y; }
    const off = behind || Math.abs(x) > 0.9 || Math.abs(y) > 0.86; if (off) { const m = Math.max(Math.abs(x), Math.abs(y), 1e-3); x = clamp(x / m * 0.9, -0.88, 0.88); y = clamp(y / m * 0.8, -0.8, 0.8); }
    y = clamp(y, -0.55, 0.5);   /* keep clear of the rival panels (top) and the ability bar / sticks (bottom) */
    el.style.left = ((x * 0.5 + 0.5) * 100).toFixed(2) + '%'; el.style.top = ((0.5 - y * 0.5) * 100).toFixed(2) + '%'; el.lastChild.textContent = (off ? '◀ ' : '') + fmtDist(d, 1);
    if (off) { const ang = Math.atan2(-y, x) * 180 / Math.PI; el.lastChild.textContent = fmtDist(d, 1); el.firstChild.style.transform = ''; el.style.opacity = 1; el.firstChild.style.borderColor = '#ffd040'; el.firstChild.firstChild.textContent = ['→', '↘', '↓', '↙', '←', '↖', '↑', '↗'][((Math.round(ang / 45) % 8) + 8) % 8]; }
    else el.firstChild.firstChild.textContent = 'H';
  }
  // ---------------- minimap (ui.js drawMap calls this after the monsters)
  map(c, toM) {
    const [px, pz] = toM(this.lz.x, this.lz.z), pu = 0.5 + 0.5 * Math.sin(this.t * 6);
    c.save(); c.strokeStyle = '#ffd040'; c.shadowColor = '#ffd040'; c.shadowBlur = 10; c.lineWidth = 2.5; c.beginPath(); c.arc(px, pz, 6 + 3 * pu, 0, Math.PI * 2); c.stroke();
    c.fillStyle = '#ffe070'; c.font = 'bold 10px sans-serif'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillText('H', px, pz + 0.5);
    if (this.state === 'inbound') { const [hx, hz] = toM(this.act.x, this.act.z); c.fillStyle = '#ffffff'; c.beginPath(); c.arc(hx, hz, 2.5, 0, Math.PI * 2); c.fill(); }
    c.restore();
  }
  dispose() {
    const g = this.g; if (this.snd) this.snd.stop(); this.snd = null;
    for (const o of [this.H, this.Mk]) { if (!o) continue; g.scene.remove(o.grp); for (const x of o.geos) x.dispose(); for (const m of o.mats) m.dispose(); }
    if (this.mkEl && this.mkEl.parentNode) this.mkEl.parentNode.removeChild(this.mkEl); this.mkEl = null;
  }
}
