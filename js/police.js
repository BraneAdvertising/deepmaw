// STORY police (chapter 3, MOST WANTED). You are person-sized and the city is looking for you.
//   HEAT 0..5: witnesses phone in what you eat, officers who see you radio it in, an officer you eat brings everyone. Heat sets how many cruisers are out.
//   CRUISERS drive the road grid with lights and siren (pure pursuit on the right lane, slowing for corners, braking behind traffic, pulling into the
//   oncoming lane to pass when stuck), skid to a stop at the kerb nearest where you were last seen, and two officers get out.
//   OFFICERS (rigged figures over a hidden person entity, so eating / crushing them works like any person) walk or run there and search with flashlights.
//   Each has a sight cone (shorter at night, longer down the torch beam) and needs a clear line past the buildings; awareness fills while you are in it
//   ("?" over the head: suspicious, turns and comes to look; "!" sees you: aims and fires, radios your position). Break the line, dive into the sea or get far
//   away and the heat cools; when it is gone the officers walk back, get in and drive off.
//   THE SEARCH AREA: the police look for you in a circle round where you were last seen or reported (bigger at higher heat; it is on the minimap).
//   Get out of it while no officer has eyes on you and they have lost you: the heat drains in seconds. Seen, the circle moves with you.
//   OUTGROWING THEM: a pistol round does less the bigger you are, officers are food from about 2.5 m, and a cruiser (a real entity under its model)
//   is eaten like any car once you are big enough for cars.
// The first spotting and the final "they lost you" reuse the survival beats (svcine.js): time slows, the camera floats to the officer and back.
import * as THREE from 'three';
import { buildHuman, poseHuman, muzzle, buildCar, poseCar, npcNight, groundGlow, decalMat } from './npc.js';
import { SvBeats } from './svcine.js';
import { ROAD } from './city.js';
import { fmtDistWord } from './units.js';   /* the Units setting */

/** DIFFICULTY KNOBS: every number that sets how hard chapter 3 is lives here (Police options o.firstCall, o.maxCars and o.shotHp override theirs).
 *  Distances in metres, times in seconds, rates per second. */
export const POLICE_TUNE = {
  /* dispatch */ firstCall: 14,   /* s before the first cruiser is sent (story.js passes 16) */
  dispatchGap: 9,                 /* s between further cruisers */
  maxCars: 4,                     /* cruisers out at once; one per heat level up to this */
  carSpeed: 17,                   /* m/s top speed of a responding cruiser (12 when it drives off) */
  /* sight */ sightDay: 42, sightNight: 20, sightTorch: 34,   /* base view range; times (0.75 + 0.33 R), x1.2 while you run, x0.8 while you keep still */
  torchCone: 0.32,                /* rad: inside this angle of a lit torch the long torch range applies */
  fov: 1.15,                      /* rad half-angle of an officer's view (closer than 2.5 m + R they notice you all round) */
  awareGain: 0.9, awareNear: 7,   /* awareness per s while in view: gain + near / (1 + d / 5); 0.3 = "?" (comes to look), 1 = "!" (sees you) */
  awareHotMul: 2.2,               /* ... times this once heat >= 2: they know what they are looking for */
  awareLoss: 0.3, awareLossSeen: 0.18,   /* awareness lost per s out of view (slower after a real sighting) */
  loseGrace: 1.6,                 /* s an officer keeps tracking you after the line of sight breaks */
  /* shooting */ aimTime: 0.55, fireGap: 0.75, fireJitter: 0.7,   /* aim before the first shot; then one shot every gap + random * jitter */
  hitBase: 0.82, hitFalloff: 55, hitMove: 0.035, hitSize: 0.12, hitMin: 0.12, hitMax: 0.85,   /* p(hit) = base - d / falloff - speed * move + R * size, clamped */
  shotHp: 0.04,                   /* health one hit takes */
  /* heat (0..5) */ heatSpot: 2.2,  /* an officer seeing you raises the heat to at least this */
  heatEatSeen: 0.65, heatEatHidden: 0.12,   /* per person eaten with / without a witness in sight */
  heatCop: 1.2,                   /* eating an officer: heat to at least 2, plus this */
  witnessDay: 34, witnessNight: 22,          /* how far a witness can see you eat */
  coolDelay: 10, coolHot: 0.07, coolLow: 0.05,   /* s unseen before heat cools; cooling per s above / below heat 2 */
  searchTime: 18,                 /* s officers search a report before it may cool */
  areaBase: 70, areaPer: 16,      /* m: the search area's radius is base + per x heat level (86 m at REPORTED, 150 m at LOCKDOWN) */
  areaHold: 1.5, areaCool: 1.1,   /* s unseen outside the area before the heat drains; heat lost per s while it does */
  shotRef: 1.2, shotMin: 0.08,    /* a round's damage is shotHp x (shotRef / R)^2, never under shotMin x shotHp: full at person size, about a quarter at 5.5 m */
  heatCar: 0.6,                   /* eating a cruiser: heat to at least 2, plus this */
  carScale: 0.925,                /* the cruiser's entity, against the 'Police car' kind: edible from 6.4 m, the size at which an ordinary car is (the model is drawn full size) */
  /* on foot */ runSpeed: 5.2, rushSpeed: 4.6, walkSpeed: 1.8, searchSpeed: 1.3, engageRange: 26,   /* engage: run in closer than this, then stand and shoot */
  /* look */ yellTime: 2.1,       /* s the "FREEZE!" caption stays over an officer who has just seen you */
};
const K = POLICE_TUNE;
const YELLS = ['FREEZE!', 'POLICE! DON\'T MOVE!', 'STOP RIGHT THERE!', 'FREEZE! HANDS UP!'];

const LANE = ROAD * 0.21, CURB = ROAD / 2 - 1.25;
const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
const angD = (a, b) => Math.atan2(Math.sin(b - a), Math.cos(b - a));
export const HEAT_NAMES = ['CALM', 'REPORTED', 'SEARCHING', 'PURSUIT', 'MANHUNT', 'LOCKDOWN'];
const _v = new THREE.Vector3(), _w = new THREE.Vector3();

function yellTex(txt) {
  if (typeof document === 'undefined') return null; const c = document.createElement('canvas'); c.width = 512; c.height = 128; const x = c.getContext('2d');
  x.font = 'italic 900 46px system-ui,sans-serif'; const w = Math.min(492, x.measureText(txt).width + 56), x0 = (512 - w) / 2, r = 22;
  x.fillStyle = 'rgba(14,16,30,.86)'; x.beginPath(); x.moveTo(x0 + r, 8); x.arcTo(x0 + w, 8, x0 + w, 98, r); x.arcTo(x0 + w, 98, x0, 98, r); x.lineTo(270, 98); x.lineTo(256, 122); x.lineTo(242, 98); x.arcTo(x0, 98, x0, 8, r); x.arcTo(x0, 8, x0 + w, 8, r); x.closePath(); x.fill();
  x.lineWidth = 5; x.strokeStyle = '#ff4a3a'; x.stroke(); x.fillStyle = '#fff4e0'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText(txt, 256, 55, w - 30);
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; return t;
}
function markTex(ch, col) {
  if (typeof document === 'undefined') return null; const c = document.createElement('canvas'); c.width = c.height = 64; const x = c.getContext('2d');
  x.fillStyle = 'rgba(20,20,30,.75)'; x.beginPath(); x.arc(32, 32, 28, 0, Math.PI * 2); x.fill(); x.lineWidth = 4; x.strokeStyle = col; x.stroke();
  x.fillStyle = col; x.font = '900 42px system-ui,sans-serif'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText(ch, 32, 35); const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; return t;
}

/** frees a cruiser's own buffers (its body, doors, wheels, light bar and lamp colours; the shared figure material stays) */
function freeCar(m) { m.root.traverse((o) => { if (o.geometry) o.geometry.dispose(); }); m.red.dispose(); if (m.blue !== m.red) m.blue.dispose(); }

class Cop {
  constructor(P, car, side, i) { this.P = P; this.car = car; this.side = side; this.h = buildHuman({ kind: 'police', seed: 11 + i * 7, beam: true }); this.h.night = P.night; this.e = null; this.st = 'car'; this.k = 0; this.aware = 0; this.sees = false; this.fireT = 1; this.aimT = 0; this.route = null; this.goal = null; this.stuckT = 0; this.lx = 0; this.lz = 0; this.dead = false; this.inCar = true; this.sayT = 0; this.name = 'Officer'; this.R = 0.8; this.mark = null; this.searchT = 0; this.losT = 0; this.goT = 0; }
  get alive() { return !this.dead && !!this.e && this.e.alive; }
  get x() { return this.e ? this.e.x : this.car.x; } get z() { return this.e ? this.e.z : this.car.z; } get y() { return this.e ? this.e.y : this.car.y; }
  get yaw() { return this.e ? this.e.yaw : this.car.yaw; } set yaw(v) { if (this.e) this.e.yaw = v; }
}

export class Police {
  constructor(g, o = {}) {
    this.g = g; this.o = o; this.night = !!o.night; this.heat = o.heat || 0; this.t = 0; this.cars = []; this.cops = []; this.lk = null; this.lastSeen = -1e9; this.seenNow = false; this.spotGap = -1e9; this.outT = 0; this.areaD = 0; this.eyes = false; this.leaving = false;
    this.dispT = o.firstCall ?? K.firstCall; this.radio = []; this.beats = new SvBeats(g); this.captured = false; this.copsEaten = 0; this.sirenT = 0; this.seenEver = false; this.wasHot = this.heat > 0.3;
    this.group = new THREE.Group(); this.group.name = 'police'; g.scene.add(this.group);
    this.tracers = []; const tm = new THREE.MeshBasicMaterial({ color: 0xffe9a0, transparent: true, opacity: 0.9, blending: THREE.AdditiveBlending, depthWrite: false }), tg = new THREE.BoxGeometry(0.035, 0.035, 1);
    for (let i = 0; i < 8; i++) { const m = new THREE.Mesh(tg, tm); m.visible = false; m.userData.life = 0; this.group.add(m); this.tracers.push(m); }
    const q = markTex('?', '#ffd23a'), x = markTex('!', '#ff4a3a'); this.markMat = q ? { q: new THREE.SpriteMaterial({ map: q, depthTest: false, transparent: true }), x: new THREE.SpriteMaterial({ map: x, depthTest: false, transparent: true }) } : null;
    this.yellTex = YELLS.map(yellTex); npcNight(this.night ? 1 : 0);
    if (this.heat > 0 && g.player) this.lk = { x: g.player.x, z: g.player.z };
    this.say(o.opening || 'DISPATCH: All units, reports of an animal attack near the beach.');
    this.warm();
  }
  /** compile the figure / car / beam / mark programs now (a first use mid-chase would stall a frame) */
  warm() {
    const g = this.g; if (!g.renderer || !g.camera) return; const h = buildHuman({ kind: 'police', beam: true }), c = buildCar('police'), tmp = new THREE.Group(); h.beam.visible = h.glint.visible = true; h.torch.visible = true; if (h.gun) h.gun.visible = true; tmp.add(h.root, c.root, groundGlow(decalMat(0xffffff, 0.5)));
    if (this.markMat) { const s = new THREE.Sprite(this.markMat.q); tmp.add(s); } if (this.yellTex[0]) tmp.add(new THREE.Sprite(new THREE.SpriteMaterial({ map: this.yellTex[0], depthTest: false, transparent: true })));
    tmp.position.set(g.camera.position.x, -500, g.camera.position.z); g.scene.add(tmp); const r = g.renderer, prev = r.getRenderTarget(); try { if (g.composer && g.composer.readBuffer) r.setRenderTarget(g.composer.readBuffer); r.compile(tmp, g.camera, g.scene); } catch (e) { /* compile is best effort */ } finally { r.setRenderTarget(prev); } g.scene.remove(tmp);   /* programs for the composer's render target (no tone mapping), the state the scene is drawn in */
  }
  dispose() { npcNight(0); for (const c of this.cops) if (c.e && c.e.alive) { c.e.cg = null; this.g.ents.remove(c.e); } this.cops.length = 0; for (const c of this.cars) { this.dropCar(c); freeCar(c.m); } this.cars.length = 0; for (const t of this.tracers) { t.geometry.dispose(); t.material.dispose(); } if (this.markMat) for (const m of [this.markMat.q, this.markMat.x]) { if (m.map) m.map.dispose(); m.dispose(); } if (this.group.parent) this.group.parent.remove(this.group); }
  say(s) { { const vo = this.g.story && this.g.story.vo; if (vo) vo.match(s); } /* STORY:voice the recorded radio line */ this.radio.unshift({ s, t: this.t }); this.radio.length = Math.min(this.radio.length, 3); this.radioSfx(); }
  level() { return this.heat < 0.3 ? 0 : Math.max(1, Math.min(5, Math.floor(this.heat + 0.5))); }
  /** radius of the search area round the last sighting or report */
  /** objective marker: the nearest way out of the search area (the point on its edge the suspect is already heading for) */
  exitMark() { const P = this.g.player; if (!P || this.heat <= 0) return null; const lk = this.lk || { x: P.x, z: P.z }; let dx = P.x - lk.x, dz = P.z - lk.z; const L = Math.hypot(dx, dz); if (L < 2) { dx = Math.sin(P.yaw); dz = Math.cos(P.yaw); } else { dx /= L; dz /= L; } const r = this.areaR() + 16, x = lk.x + dx * r, z = lk.z + dz * r; let y = 0; try { y = this.g.ents.groundY(x, z); } catch (e) { /* sea */ } return { x, y: Math.max(y, 0), z, h: 2.5, label: 'LEAVE THE AREA', near: 4 }; }
  areaR() { return K.areaBase + K.areaPer * Math.max(1, this.level()); }

  // ------------------------------------------------------------------ sound (synthesised: radio squelch + garble, gunshot, doors)
  au() { const a = this.g.audio; return a && a.ctx && !a.muted && a.out ? a : null; }
  /** radio: key-up chirp and squelch, then band-limited chatter (formant syllables under a hiss bed, 380 Hz - 2.7 kHz), then the release burst */
  radioSfx() {
    const a = this.au(), P = this.g.player; if (!a || !P) return; const d = a.out(P.x, P.z, 0.55, 1); if (!d) return; const c = a.ctx, t = c.currentTime;
    const hp = c.createBiquadFilter(), lp = c.createBiquadFilter(); hp.type = 'highpass'; hp.frequency.value = 380; lp.type = 'lowpass'; lp.frequency.value = 2700; hp.connect(lp); lp.connect(d);
    a.nz(d, t, 0.05, { type: 'highpass', f0: 2600, f1: 1600, q: 0.6, g: 0.22, att: 0.001 });   /* squelch opens */
    a.os(d, t + 0.03, 0.05, { type: 'square', f0: 1250, f1: 1250, g: 0.06, att: 0.002 }); a.os(d, t + 0.085, 0.05, { type: 'square', f0: 1650, f1: 1650, g: 0.05, att: 0.002 });   /* talk-permit chirp */
    const VW = [[[730, 6, 1], [1090, 8, 0.6], [2440, 10, 0.2]], [[530, 6, 1], [1840, 8, 0.5], [2480, 10, 0.15]], [[300, 6, 1], [2200, 8, 0.45], [2900, 10, 0.12]], [[570, 6, 1], [840, 8, 0.6], [2410, 10, 0.15]], [[440, 6, 1], [1020, 8, 0.5], [2240, 10, 0.12]]];
    let u = t + 0.17; const base = 112 + Math.random() * 40, n = 7 + ((Math.random() * 6) | 0);
    for (let i = 0; i < n; i++) {
      const du = 0.06 + Math.random() * 0.12, f0 = base * (1 + (Math.random() - 0.4) * 0.22) * (1 - 0.1 * i / n), f1 = f0 * (0.86 + Math.random() * 0.22);
      if (Math.random() < 0.45) a.nz(hp, u - 0.02, 0.045, { type: 'highpass', f0: 2400, f1: 2400, q: 0.7, g: 0.3, att: 0.004 });   /* a consonant */
      a.vowel(hp, u, du, f0, f1, VW[(Math.random() * VW.length) | 0], 0.45, 0.012, 0.03, 0, 2); u += du + 0.012 + Math.random() * 0.03 + (Math.random() < 0.2 ? 0.09 : 0);
    }
    a.nz(hp, t + 0.12, u - t - 0.1, { type: 'bandpass', f0: 1700, f1: 1500, q: 0.5, g: 0.06, att: 0.02, hold: (u - t) * 0.6 });   /* carrier hiss */
    a.nz(d, u + 0.02, 0.15, { type: 'bandpass', f0: 3000, f1: 2200, q: 0.6, g: 0.3, att: 0.002 });   /* squelch tail "kssht" */
  }
  /** gunshot: crack (supersonic snap) + body (muzzle blast, low punch on the sub bus) + tail (street rumble and two slap-back echoes) */
  shotSfx(x, z) {
    const a = this.au(); if (!a) return; const v = a.voice(x, z, 1.0, 1.8, 2, 0.35); if (!v) return; const d = v.m, t = a.ctx.currentTime;
    a.nz(d, t, 0.026, { type: 'highpass', f0: 3400, f1: 1800, q: 0.6, g: 0.9, att: 0.0005 }); a.os(d, t, 0.012, { type: 'square', f0: 2600, f1: 900, g: 0.22, att: 0.0005 });
    a.nz(d, t + 0.002, 0.12, { type: 'bandpass', f0: 1200, f1: 420, q: 1.0, g: 0.85, att: 0.001 }); a.nz(d, t + 0.003, 0.3, { buf: 'b', type: 'lowpass', f0: 1000, f1: 170, q: 0.7, g: 0.8, att: 0.002 });
    a.os(a.subOf(v), t, 0.22, { type: 'sine', f0: 150, f1: 44, tp: 0.09, g: 0.7, att: 0.001 });
    if (v.rich) { a.nz(d, t + 0.03, 1.3, { buf: 'b', type: 'lowpass', f0: 620, f1: 90, q: 0.5, g: 0.6, att: 0.03, hold: 0.12 }); a.nz(d, t + 0.11, 0.16, { type: 'bandpass', f0: 950, f1: 380, q: 0.9, g: 0.38, att: 0.003 }); a.nz(d, t + 0.27, 0.2, { type: 'bandpass', f0: 800, f1: 320, q: 0.9, g: 0.2, att: 0.004 }); }
  }
  /** car door: open = latch click + unlatch clunk + a little panel ring; close = the slam (sub thump, body, panel rattle, latch catch) */
  doorSfx(x, z, close) {
    const a = this.au(); if (!a) return; const v = a.voice(x, z, close ? 0.85 : 0.55, 1, 1, 0); if (!v) return; const d = v.m, t = a.ctx.currentTime;
    if (close) {
      a.os(a.subOf(v), t, 0.3, { type: 'sine', f0: 118, f1: 46, tp: 0.12, g: 0.75, att: 0.001 }); a.nz(d, t, 0.32, { buf: 'b', type: 'lowpass', f0: 760, f1: 140, q: 0.8, g: 1.0, att: 0.001, hold: 0.03 });
      a.nz(d, t, 0.05, { type: 'bandpass', f0: 1500, f1: 700, q: 1.2, g: 0.45, att: 0.0008 }); a.ring(d, t + 0.004, 0.26, 610, 0.04); a.nz(d, t + 0.014, 0.018, { type: 'highpass', f0: 2900, f1: 2900, q: 0.7, g: 0.4, att: 0.0005 });
      if (v.rich) a.nz(d, t + 0.03, 0.08, { type: 'bandpass', f0: 3600, f1: 3000, q: 2, g: 0.07, att: 0.002 });
    } else {
      a.nz(d, t, 0.012, { type: 'highpass', f0: 2600, f1: 2600, q: 0.7, g: 0.5, att: 0.0005 }); a.os(d, t, 0.008, { type: 'square', f0: 3100, f1: 2500, g: 0.07, att: 0.0005 });
      a.nz(d, t + 0.028, 0.14, { buf: 'b', type: 'lowpass', f0: 620, f1: 200, q: 0.8, g: 0.85, att: 0.002 }); a.ring(d, t + 0.03, 0.16, 1350, 0.02);
    }
  }
  /** an officer's shout as it first sees you (two formant syllables over a breathy noise; not a word, a bark) */
  yellSfx(x, z) {
    const a = this.au(); if (!a) return; const v = a.voice(x, z, 0.4, 1, 1, 0); if (!v) return; const d = v.m, t = a.ctx.currentTime, f = 150 + Math.random() * 40;
    a.nz(d, t, 0.07, { type: 'bandpass', f0: 4200, f1: 3600, q: 1.2, g: 0.25, att: 0.01 });
    a.vowel(d, t + 0.05, 0.16, f * 1.25, f * 1.4, [[330, 6, 1], [2300, 8, 0.6], [3000, 10, 0.2]], 0.5, 0.02, 0.04, 0, 3);
    a.nz(d, t + 0.2, 0.06, { type: 'bandpass', f0: 4800, f1: 4200, q: 1.4, g: 0.15, att: 0.01 }); a.vowel(d, t + 0.23, 0.34, f * 1.5, f * 1.05, [[320, 6, 1], [2250, 8, 0.55], [2950, 10, 0.18]], 0.55, 0.02, 0.18, 5, 3);
    a.nz(d, t + 0.05, 0.5, { type: 'bandpass', f0: 1400, f1: 1100, q: 0.6, g: 0.06, att: 0.03 });
  }
  cue(name, x, z, v) { const tr = this.g.ents && this.g.ents.traffic, r = tr && tr.react; if (r && r.cue) r.cue(name, x, z, v, 1); }

  // ------------------------------------------------------------------ roads
  nodes() { return (this.g.city && this.g.city.nodeList) || []; }
  nearestNode(x, z) { let b = null, bd = 1e18; for (const n of this.nodes()) { const d = (n.x - x) ** 2 + (n.z - z) ** 2; if (d < bd) { bd = d; b = n; } } return b; }
  bfs(a, b) {
    if (!a || !b) return null; if (a === b) return [a]; const prev = new Map([[a, null]]), q = [a];
    for (let i = 0; i < q.length && i < 6000; i++) { const n = q[i]; if (n === b) break; for (const m of n.adj) if (!prev.has(m)) { prev.set(m, n); q.push(m); } }
    if (!prev.has(b)) return null; const out = []; for (let n = b; n; n = prev.get(n)) out.push(n); return out.reverse();
  }
  /** waypoints of a drive from node list ns, ending at the kerb next to (tx, tz) if given */
  waypoints(ns, tx, tz) {
    const w = [];
    for (let i = 0; i + 1 < ns.length; i++) { const A = ns[i], B = ns[i + 1], L = Math.hypot(B.x - A.x, B.z - A.z) || 1, ux = (B.x - A.x) / L, uz = (B.z - A.z) / L, rx = -uz, rz = ux;
      w.push({ x: A.x + ux * 11 + rx * LANE, z: A.z + uz * 11 + rz * LANE }); w.push({ x: B.x - ux * 11 + rx * LANE, z: B.z - uz * 11 + rz * LANE }); }
    if (tx !== undefined && ns.length) {
      const N = ns[ns.length - 1]; let best = null, bd = 1e18;
      for (const M of N.adj) { const L = Math.hypot(M.x - N.x, M.z - N.z) || 1, ux = (M.x - N.x) / L, uz = (M.z - N.z) / L, s = clamp((tx - N.x) * ux + (tz - N.z) * uz, 16, L - 16), px = N.x + ux * s, pz = N.z + uz * s, d = (px - tx) ** 2 + (pz - tz) ** 2; if (d < bd) { bd = d; best = { ux, uz, s }; } }
      if (best) { const { ux, uz, s } = best, rx = -uz, rz = ux; w.push({ x: N.x + ux * 11 + rx * LANE, z: N.z + uz * 11 + rz * LANE }); if (s > 24) w.push({ x: N.x + ux * (s - 9) + rx * LANE, z: N.z + uz * (s - 9) + rz * LANE }); w.push({ x: N.x + ux * s + rx * CURB, z: N.z + uz * s + rz * CURB, park: true }); }
    }
    return w;
  }
  blocked(ax, az, bx, bz, y) { const c = this.g.city; return !!(c && c.rayBlocked && c.rayBlocked(ax, y + 1.0, az, bx, y + 1.0, bz)); }

  // ------------------------------------------------------------------ cruisers
  dispatch() {
    const g = this.g, P = g.player, lk = this.lk; if (!lk || !P) return false; const ns = this.nodes(); if (!ns.length) return false;
    let start = null; for (let i = 0; i < 40; i++) { const n = ns[(Math.random() * ns.length) | 0], d = Math.hypot(n.x - lk.x, n.z - lk.z), dp = Math.hypot(n.x - P.x, n.z - P.z); if (d > 170 && d < 420 && dp > 130 && n.adj.length) { start = n; break; } }
    if (!start) start = ns[(Math.random() * ns.length) | 0]; const path = this.bfs(start, this.nearestNode(lk.x, lk.z)); if (!path || path.length < 2) return false;
    const wps = this.waypoints(path, lk.x, lk.z), m = buildCar('police'), w0 = wps[0], w1 = wps[1];
    const c = { m, x: w0.x, z: w0.z, y: g.ents.groundY(w0.x, w0.z), yaw: Math.atan2(w1.x - w0.x, w1.z - w0.z), spd: 12, steer: 0, wps, pi: 1, st: 'drive', lights: true, cops: [], blockT: 0, ov: 0, k: 0, vmax: K.carSpeed, id: this.cars.length }; m.night = this.night ? 1 : 0.15;
    this.group.add(m.root); this.cars.push(c);
    { const e = g.ents.add('police', c.x, c.y, c.z, { yaw: c.yaw, s: K.carScale }); if (e) { e.parked = true; e.cg = m.root; e.cg0 = { s: e.s, yaw: 0 }; e.sx = e.sy = e.sz = 1; m.root.userData.end = () => { c.eaten = true; }; g.ents.write(e); c.e = e; } }   /* a real 'Police car' under the model: it blocks, and is eaten or wrecked like any car (the model rides it: Entities.carry) */
    for (const s of [1, -1]) { const cop = new Cop(this, c, s, this.cops.length); c.cops.push(cop); this.cops.push(cop); }
    this.say(this.cars.length === 1 ? 'UNIT 12: Responding, lights and siren.' : `UNIT ${12 + c.id * 7}: En route to assist.`); return true;
  }
  driveCar(c, dt) {
    const g = this.g, wp = c.wps; if (!wp || c.pi >= wp.length) { c.spd = Math.max(0, c.spd - 10 * dt); return true; }
    const T = wp[c.pi], last = c.pi === wp.length - 1, dx = T.x - c.x, dz = T.z - c.z, d = Math.hypot(dx, dz);
    if (!last && d < 7.5) { c.pi++; return false; }
    if (last && d < 0.9) { c.spd = Math.max(0, c.spd - 12 * dt); if (c.spd < 0.3) { c.pi++; c.spd = 0; return true; } }
    if (last && (c.lastT = (c.lastT || 0) + dt) > 12) { c.pi++; c.spd = 0; return true; }   /* failsafe: could not reach the kerb spot (blocked by a stopped vehicle, or circling it): park here */
    let ax = T.x, az = T.z; const fx = Math.sin(c.yaw), fz = Math.cos(c.yaw);
    if (c.ov > 0) { c.ov -= dt; if (!last) { ax += fz * 2 * LANE; az -= fx * 2 * LANE; } }   /* passing: aim one lane to the left (left of heading = (cos, -sin)) */
    const want = Math.atan2(ax - c.x, az - c.z), turn = angD(c.yaw, want), rate = Math.min(2.0, 0.3 + c.spd / 5);
    c.yaw += clamp(turn, -rate * dt, rate * dt); c.steer = clamp(turn * 1.6, -1, 1);
    let vt = c.vmax; if (!last && c.pi + 1 < wp.length) { const n = wp[c.pi + 1], bend = Math.abs(angD(Math.atan2(dx, dz), Math.atan2(n.x - T.x, n.z - T.z))); if (bend > 0.45) vt = Math.min(vt, 6.5 + Math.max(0, d - 9) * 0.5); }
    if (last) vt = Math.min(vt, Math.sqrt(2 * 6.5 * Math.max(0, d - 0.6)) + 0.5); if (Math.abs(turn) > 0.7) vt = Math.min(vt, 5);
    // traffic ahead: brake behind it, pass after a moment stuck
    let gap = 1e9; g.ents.query(c.x + fx * 9, c.z + fz * 9, 12, (e) => { if (!e.veh || !e.alive) return; const rx = e.x - c.x, rz = e.z - c.z, al = rx * fx + rz * fz, la = Math.abs(rx * fz - rz * fx); if (al > 1 && al < 22 && la < 2.0 && al < gap) gap = al; });
    if (gap < 1e9) { vt = Math.min(vt, Math.max(0, (gap - 6.5) * 1.3)); if (c.spd < 2.5 && !last) { c.blockT += dt; if (c.blockT > 1.2) { c.ov = 3.2; c.blockT = 0; } } } else c.blockT = Math.max(0, c.blockT - dt);
    const acc = vt > c.spd ? 5.5 : 10; c.spd += clamp(vt - c.spd, -acc * dt, acc * dt);
    c.x += Math.sin(c.yaw) * c.spd * dt; c.z += Math.cos(c.yaw) * c.spd * dt; c.y += (g.ents.groundY(c.x, c.z) - c.y) * Math.min(1, 10 * dt);
    if (last && d < 9 && c.spd > 5 && !c.skid) { c.skid = true; this.cue('skid', c.x, c.z, 0.8); }
    return false;
  }
  local(c, lx, lz) { const co = Math.cos(c.yaw), si = Math.sin(c.yaw); return { x: c.x + lx * co + lz * si, z: c.z - lx * si + lz * co }; }
  door(c, s) { return c.m.doors[s < 0 ? 0 : 1]; }
  tickCar(c, dt) {
    const g = this.g, P = g.player; c.k += dt; if (c.eaten || c.taken || (c.e && (!c.e.alive || c.e.abs))) return;   /* eaten */
    if (c.st === 'drive' && this.heat < 0.3 && c.cops.every((x) => x.st === 'car')) { this.leave(c); }   /* called off on the way */
    else if (c.st === 'drive') { if (this.driveCar(c, dt)) { c.st = 'parked'; c.k = 0; for (const cop of c.cops) if (cop.inCar && !cop.dead) { cop.st = 'exit'; cop.k = -0.25 - 0.35 * (cop.side < 0 ? 1 : 0); } } }
    else if (c.st === 'parked') {
      c.spd = 0; const live = c.cops.filter((x) => !x.dead); if (!live.length) { c.st = 'empty'; return this.poseC(c, dt); }   /* both officers eaten: an abandoned cruiser, no longer an active unit (it used to block every later dispatch) */
      if (live.length && live.every((x) => x.st === 'car')) { if (this.heat < 0.3) this.leave(c); else if (this.lk && Math.hypot(this.lk.x - c.x, this.lk.z - c.z) > 70) this.redrive(c); else if (c.k > 2) { c.k = 0; for (const x of live) { x.st = 'exit'; x.k = -0.2 - 0.35 * (x.side < 0 ? 1 : 0); } } }
    } else if (c.st === 'leave') { this.driveCar(c, dt); if (c.pi >= c.wps.length || (P && Math.hypot(P.x - c.x, P.z - c.z) > 260)) c.st = 'gone'; }
    this.poseC(c, dt);
  }
  poseC(c, dt) {
    const e = c.e; if (c.eaten || c.taken || (e && (!e.alive || e.abs))) return;   /* being swallowed: the entity system has the model */
    if (e) { e.x = c.x; e.z = c.z; e.y = c.y; e.yaw = c.yaw; this.g.ents.hashMove(e); this.g.ents.write(e); }
    c.m.root.position.set(c.x, c.y, c.z); c.m.root.rotation.y = c.yaw; poseCar(c.m, dt, c.spd, c.steer, c.lights, this.t + c.id * 0.37);
  }
  /** take a cruiser's entity out of the world (it drove off, or the chapter is over) */
  dropCar(c) { const e = c.e; c.e = null; c.m.root.userData.end = null; if (e && e.alive && !e.abs) { e.cg = null; this.g.ents.remove(e); } }
  redrive(c) { const path = this.bfs(this.nearestNode(c.x, c.z), this.nearestNode(this.lk.x, this.lk.z)); if (!path) return; c.wps = this.waypoints(path, this.lk.x, this.lk.z); c.pi = 0; c.st = 'drive'; c.skid = false; c.lastT = 0; this.say(`UNIT ${12 + c.id * 7}: Relocating to the last sighting.`); }
  leave(c) {
    const ns = this.nodes(); let far = null; for (let i = 0; i < 30; i++) { const n = ns[(Math.random() * ns.length) | 0]; if (Math.hypot(n.x - c.x, n.z - c.z) > 300) { far = n; break; } }
    const path = far && this.bfs(this.nearestNode(c.x, c.z), far); c.wps = path ? this.waypoints(path) : []; c.pi = 0; c.st = 'leave'; c.lights = false; c.vmax = 12; c.lastT = 0;
  }

  // ------------------------------------------------------------------ officers
  spawnFig(cop, x, z, yaw) {
    const g = this.g, e = g.ents.add('cop', x, g.ents.groundY(x, z), z, { yaw }); if (!e) return false;
    e.cg = cop.h.root; e.cg0 = { s: e.s, yaw: 0 }; e.sx = e.sy = e.sz = 1; cop.h.root.userData.end = () => { if (!cop.inCar) cop.dead = true; }; this.group.add(cop.h.root);
    cop.e = e; cop.inCar = false; g.ents.write(e); return true;
  }
  place(cop, x, z, yaw) { const e = cop.e, g = this.g; if (!e || !e.alive) return; e.x = x; e.z = z; e.y = g.ents.groundY(x, z); if (yaw !== undefined) e.yaw = yaw; g.ents.hashMove(e); g.ents.write(e); }
  /** walks toward (gx, gz) at speed v, around buildings (road route when the line is blocked); returns the distance left */
  walk(cop, gx, gz, v, dt) {
    const e = cop.e; if (!e) return 0; let tx = gx, tz = gz; const D = Math.hypot(gx - e.x, gz - e.z), key = Math.round(gx / 4) * 100003 + Math.round(gz / 4);   /* goal cell (4 m): a moving target does not re-route every frame */
    if (!cop.route || cop.routeFor !== key || cop.reT <= 0) { cop.reT = 3; cop.routeFor = key; cop.route = null;
      if (D > 6 && this.blocked(e.x, e.z, gx, gz, e.y)) { const p = this.bfs(this.nearestNode(e.x, e.z), this.nearestNode(gx, gz)); if (p) { if (p.length > 1 && Math.hypot(p[1].x - e.x, p[1].z - e.z) < Math.hypot(p[1].x - p[0].x, p[1].z - p[0].z)) p.shift(); /* STORY:playtest the officer is already past the nearest node: going back to it every re-plan made him pace around it for ever (search never began, so the heat never cooled) */ cop.route = p.map((n) => ({ x: n.x, z: n.z })); } } }
    cop.reT -= dt;
    if (cop.route && cop.route.length) { const r = cop.route[0]; if (Math.hypot(r.x - e.x, r.z - e.z) < 3 || !this.blocked(e.x, e.z, gx, gz, e.y)) cop.route.shift(); else { tx = r.x; tz = r.z; } }
    let want = Math.atan2(tx - e.x, tz - e.z);
    for (const off of [0, 0.6, -0.6, 1.2, -1.2, 1.9, -1.9]) { const a = want + off; if (!this.blocked(e.x, e.z, e.x + Math.sin(a) * 1.3, e.z + Math.cos(a) * 1.3, e.y)) { want = a; break; } }
    e.yaw += clamp(angD(e.yaw, want), -7 * dt, 7 * dt); const step = Math.abs(angD(e.yaw, want)) < 1.3 ? Math.min(v * dt, D) : 0;
    this.place(cop, e.x + Math.sin(e.yaw) * step, e.z + Math.cos(e.yaw) * step); cop.h.spd = step / Math.max(dt, 1e-4);
    const moved = Math.hypot(e.x - cop.lx, e.z - cop.lz); if (moved > 0.6) { cop.lx = e.x; cop.lz = e.z; cop.stuckT = 0; } else if (v > 0 && D > 1) { cop.stuckT += dt; if (cop.stuckT > 2.5) { cop.reT = 0; cop.stuckT = 0; e.yaw += (Math.random() - 0.5) * 2; } }
    return D;
  }
  /** can this officer see the hero? (cone, range, line past the buildings, the sea hides a diver) */
  look(cop) {
    const P = this.g.player, e = cop.e; if (!P || !P.alive || !e) return false;
    const dx = P.x - e.x, dz = P.z - e.z, d = Math.hypot(dx, dz) || 0.01; if (P.subm || (P.inWater && (P.wading || 0) > 0.55)) return false;   /* SWIM: a diver is unseen */
    const ang = Math.abs(angD(e.yaw + (cop.h.torso.rotation.y || 0), Math.atan2(dx, dz))), torch = this.night && cop.h.torch.visible && ang < K.torchCone;
    const mv = Math.hypot(P.vx || 0, P.vz || 0), rng = (torch ? K.sightTorch : this.night ? K.sightNight : K.sightDay) * (0.75 + 0.33 * P.R) * (mv > 4 ? 1.2 : mv < 0.4 ? 0.8 : 1);
    if (d > rng || (ang > K.fov && d > 2.5 + P.R)) return false;
    const c = this.g.city, ey = e.y + 1.65, ty = P.y + Math.min(1.9 * P.R, 1.3 + 0.6 * P.R), s0 = 0.4 / d, s1 = Math.max(s0, 1 - (0.6 * P.R + 0.3) / d);
    if (c && c.rayBlocked && c.rayBlocked(e.x + dx * s0, ey + (ty - ey) * s0, e.z + dz * s0, e.x + dx * s1, ey + (ty - ey) * s1, e.z + dz * s1)) return false;
    const w = this.g.world; if (w && w.heightAt) for (let i = 1; i < 6; i++) { const u = i / 6; if (w.heightAt(e.x + dx * u, e.z + dz * u) > ey + (ty - ey) * u) return false; }
    cop.dist = d; return true;
  }
  fire(cop) {
    const g = this.g, P = g.player, e = cop.e; cop.h.recoil = 1; cop.h.root.updateMatrixWorld(true); const m = muzzle(cop.h, _v);
    const d = Math.hypot(P.x - e.x, P.z - e.z), mv = Math.hypot(P.vx || 0, P.vz || 0), pHit = clamp(K.hitBase - d / K.hitFalloff - mv * K.hitMove + K.hitSize * P.R, K.hitMin, K.hitMax), hit = Math.random() < pHit;
    const cy = P.y + Math.min(1.5 * P.R, 1.1 + 0.4 * P.R); _w.set(P.x, cy, P.z); if (!hit) _w.add(new THREE.Vector3((Math.random() - 0.5) * 3, (Math.random() - 0.3) * 1.6, (Math.random() - 0.5) * 3));
    this.tracer(m, _w); g.fx.flash(m.x, m.y, m.z, 1.1, 0xffd890); this.shotSfx(e.x, e.z);
    if (hit) { const hp = (this.o.shotHp ?? K.shotHp) * Math.max(K.shotMin, Math.min(1, (K.shotRef / Math.max(0.1, P.R)) ** 2));   /* a pistol against something the size of a bus */ if (P.hurt(null, P.massTarget * 0.01, 'shot', P.x - e.x, P.z - e.z, hp) > 0) { g.fx.sparks(_w.x, _w.y, _w.z, 0.5, 6, 0xffe0a0); if (P.isPlayer) g.fx.addShake(0.22); } }
    else g.fx.dust(_w.x, g.ents.groundY(_w.x, _w.z) + 0.1, _w.z, 0.4, 2);
  }
  tracer(a, b) { const t = this.tracers.find((x) => !x.visible) || this.tracers[0]; const len = a.distanceTo(b); t.position.copy(a).lerp(b, 0.5); t.lookAt(b); t.scale.set(1, 1, len); t.visible = true; t.userData.life = 0.06; }
  setMark(cop, kind) {
    if (!this.markMat) return; if (!kind) { if (cop.mark) cop.mark.visible = false; return; }
    if (!cop.mark) { cop.mark = new THREE.Sprite(this.markMat.q); cop.mark.scale.set(0.5, 0.5, 1); cop.mark.position.set(0, 2.25, 0); cop.mark.renderOrder = 9; cop.h.root.add(cop.mark); }
    cop.mark.material = kind === '!' ? this.markMat.x : this.markMat.q; cop.mark.visible = true;
  }
  tickCop(cop, dt) {
    const g = this.g, P = g.player, c = cop.car, h = cop.h; cop.k += dt; if (cop.dead) return;
    if (cop.e && (cop.e.abs || !cop.e.alive) && !cop.inCar) { cop.dead = true; cop.sees = false; cop.aware = 0; return; }
    if (cop.st === 'car') return;
    if (cop.st === 'exit') {
      const D = this.door(c, cop.side), seat = cop.side * c.m.seatX, out = cop.side * (c.m.W / 2 + 0.8);
      if (cop.k >= 0 && !D.userData.want) { D.userData.want = 1; this.doorSfx(c.x, c.z, false); }
      if (cop.k >= 0.35 && !cop.e) { const p = this.local(c, seat, c.m.seatZ); if (!this.spawnFig(cop, p.x, p.z, c.yaw + cop.side * Math.PI / 2)) { cop.dead = true; return; } h.mode = 'crouch'; }
      if (cop.e) { const u = clamp((cop.k - 0.35) / 0.8, 0, 1), p = this.local(c, seat + (out - seat) * u, c.m.seatZ); this.place(cop, p.x, p.z, c.yaw + cop.side * Math.PI / 2); h.mode = u < 0.45 ? 'crouch' : 'walk'; h.spd = 1; }
      if (cop.k >= 1.35) { D.userData.want = 0; this.doorSfx(c.x, c.z, true); cop.st = 'go'; cop.goal = this.lk ? { x: this.lk.x + (Math.random() - 0.5) * 6, z: this.lk.z + (Math.random() - 0.5) * 6 } : { x: cop.e.x, z: cop.e.z }; if (cop.side > 0) this.say('UNIT 12: On scene. Searching on foot.'); }
      poseHuman(h, dt); return;
    }
    if (cop.st === 'enter') {
      const D = this.door(c, cop.side), seat = cop.side * c.m.seatX, out = cop.side * (c.m.W / 2 + 0.8);
      if (!D.userData.want) { D.userData.want = 1; this.doorSfx(c.x, c.z, false); }
      const u = clamp((cop.k - 0.3) / 0.7, 0, 1), p = this.local(c, out + (seat - out) * u, c.m.seatZ); this.place(cop, p.x, p.z, c.yaw - cop.side * Math.PI / 2); h.mode = u > 0.5 ? 'crouch' : 'walk'; h.spd = 1;
      if (cop.k >= 1.05 && cop.e) { cop.inCar = true; const e = cop.e; cop.e = null; this.g.ents.remove(e); this.setMark(cop, null); }
      if (cop.k >= 1.3) { D.userData.want = 0; this.doorSfx(c.x, c.z, true); cop.st = 'car'; }
      poseHuman(h, dt); return;
    }
    const e = cop.e; if (!e) return;
    // ---- perception (staggered)
    cop.lookT = (cop.lookT || 0) - dt; if (cop.lookT <= 0) { cop.lookT = 0.15; cop.vis = this.look(cop); }
    const d = P ? Math.hypot(P.x - e.x, P.z - e.z) : 1e9;
    if (cop.vis) { cop.aware = Math.min(1.3, cop.aware + dt * (K.awareGain + K.awareNear / (1 + d / 5)) * (this.heat >= 2 ? K.awareHotMul : 1)); cop.losT = 0; } else { cop.losT += dt; cop.aware = Math.max(0, cop.aware - dt * (cop.sees ? K.awareLossSeen : K.awareLoss)); }
    const was = cop.sees; cop.sees = cop.aware >= 1 && cop.losT < K.loseGrace; if (cop.sees) { this.lk = { x: P.x, z: P.z }; this.lastSeen = this.t; this.seenNow = true; if (!was) this.onSpot(cop); }
    this.setMark(cop, cop.sees ? '!' : cop.aware > 0.3 ? '?' : null);
    h.torchOn = this.night; const toP = P ? Math.atan2(P.x - e.x, P.z - e.z) : 0;
    // ---- behaviour
    if (this.heat < 0.3 && cop.st !== 'return') { cop.st = 'return'; cop.route = null; } else if (this.heat >= 0.3 && cop.st === 'return') { cop.st = 'go'; cop.goal = this.lk ? { x: this.lk.x, z: this.lk.z } : { x: e.x, z: e.z }; }
    if (cop.sees && cop.st !== 'return') cop.st = 'engage';
    if (cop.st !== 'go') cop.goT = 0;
    if (cop.st === 'engage') {
      if (!cop.sees) { cop.st = 'go'; cop.goal = this.lk ? { x: this.lk.x, z: this.lk.z } : { x: e.x, z: e.z }; cop.aimT = 0; }
      else {
        const big = P.maxSize >= e.size * 0.98, near = d < 4.5 + 0.8 * P.R;
        if (d > K.engageRange && !near) { this.walk(cop, P.x, P.z, K.runSpeed, dt); h.mode = 'run'; cop.aimT = 0; }
        else { e.yaw += clamp(angD(e.yaw, toP), -6 * dt, 6 * dt); if (big && near) { const b = toP + Math.PI; this.place(cop, e.x + Math.sin(b) * 2.4 * dt, e.z + Math.cos(b) * 2.4 * dt); } else this.place(cop, e.x, e.z);
          h.mode = 'aim'; cop.aimT += dt; cop.fireT -= dt; if (cop.aimT > K.aimTime && cop.fireT <= 0 && cop.vis && Math.abs(angD(e.yaw, toP)) < 0.25) { cop.fireT = K.fireGap + Math.random() * K.fireJitter; this.fire(cop); } }
        if ((cop.sayT -= dt) <= 0) { cop.sayT = 9 + Math.random() * 6; this.say(Math.random() < 0.5 ? `OFFICER: Shots fired! Suspect is ${big ? 'huge' : 'right here'}!` : 'OFFICER: I have eyes on it! Send everyone!'); }
      }
    } else if (cop.st === 'go') {
      if ((cop.goT = (cop.goT || 0) + dt) > 60 && cop.aware <= 0.3) { cop.goT = 0; cop.st = 'search'; cop.searchT = 0; cop.sp = null; }   /* STORY:playtest an officer who cannot reach the last sighting gives up and searches where he is */
      if (cop.aware > 0.3 && P) { e.yaw += clamp(angD(e.yaw, toP), -3 * dt, 3 * dt); this.walk(cop, P.x, P.z, 1.1, dt); h.mode = 'walk'; }
      else { const left = this.walk(cop, cop.goal.x, cop.goal.z, this.heat >= 2 ? K.rushSpeed : K.walkSpeed, dt); h.mode = this.heat >= 2 ? 'run' : 'walk'; if (left < 2 || cop.goT > 45) { /* goT is counted once, by the line above */ cop.st = 'search'; cop.searchT = 0; cop.sp = null; } }
    } else if (cop.st === 'search') {
      cop.searchT += dt; if (!cop.sp || Math.hypot(cop.sp.x - e.x, cop.sp.z - e.z) < 1.5 || cop.k > 7) { const c0 = this.lk || { x: e.x, z: e.z }, a = Math.random() * Math.PI * 2, r = 4 + Math.random() * 16; cop.sp = { x: c0.x + Math.sin(a) * r, z: c0.z + Math.cos(a) * r }; cop.k = 0; cop.pause = 1 + Math.random() * 1.5; }
      if (cop.pause > 0) { cop.pause -= dt; h.mode = 'search'; h.spd = 0; if (cop.aware > 0.3) e.yaw += clamp(angD(e.yaw, toP), -3 * dt, 3 * dt); this.place(cop, e.x, e.z); }
      else { this.walk(cop, cop.sp.x, cop.sp.z, K.searchSpeed, dt); h.mode = 'search'; }
    } else if (cop.st === 'return') {
      const p = this.local(c, cop.side * (c.m.W / 2 + 0.8), c.m.seatZ), left = this.walk(cop, p.x, p.z, 1.6, dt); h.mode = 'walk'; h.torchOn = false;
      if (left < 0.5 && c.st === 'parked') { cop.st = 'enter'; cop.k = 0; }
    }
    if (h.mode !== 'run' && h.mode !== 'walk' && h.mode !== 'search') h.spd = 0;
    h.look = P && (cop.aware > 0.3) ? angD(e.yaw, toP) : 0; poseHuman(h, dt); this.torchPool(cop); this.tickYell(cop, dt);
  }
  /** the spot where the torch beam meets the ground: a soft additive pool, stretched along the beam, dimmer the farther it lands */
  torchPool(cop) {
    const h = cop.h, e = cop.e; let p = cop.pool; const on = !!(h.beam && h.beam.visible && e);
    if (!on) { if (p) p.visible = false; return; }
    if (!p) { p = cop.pool = groundGlow(decalMat(0xfff0c8, 0)); this.group.add(p); }
    h.elbowL.updateWorldMatrix(true, false); const M = h.elbowL.matrixWorld; _v.set(0, -0.45, 0.02).applyMatrix4(M); _w.set(0, -1, 0).transformDirection(M);
    const gy = e.y + 0.05, dy = -_w.y; if (dy < 0.06) { p.visible = false; return; } const t = (_v.y - gy) / dy; if (t <= 0 || t > 14) { p.visible = false; return; }
    const r = 0.1 + t * 0.21, L = Math.min(3.2, 1 / Math.max(0.3, dy)); p.visible = true; p.position.set(_v.x + _w.x * t, gy, _v.z + _w.z * t); p.rotation.y = Math.atan2(_w.x, _w.z);
    p.scale.set(r * 2.6, 1, r * 2.6 * L); p.material.opacity = clamp(0.9 / (1 + t * 0.3), 0, 0.5);
  }
  /** "FREEZE!": a caption over an officer the first time it sees you (pops in, floats up, fades) */
  yell(cop) {
    this.yellN = (this.yellN || 0) + 1; const tex = this.yellTex[(this.yellN - 1) % YELLS.length]; if (!tex) return;
    if (!cop.yellS) { cop.yellS = new THREE.Sprite(new THREE.SpriteMaterial({ map: tex, depthTest: false, transparent: true })); cop.yellS.renderOrder = 10; cop.h.root.add(cop.yellS); }
    cop.yellS.material.map = tex; cop.yellT = K.yellTime; cop.yellS.visible = true; this.yellSfx(cop.x, cop.z);
  }
  tickYell(cop, dt) {
    const s = cop.yellS; if (!s || !s.visible) return; cop.yellT -= dt; if (cop.yellT <= 0) { s.visible = false; return; }
    const age = K.yellTime - cop.yellT, pop = age < 0.14 ? 0.6 + 0.6 * (age / 0.14) : age < 0.24 ? 1.2 - 0.2 * ((age - 0.14) / 0.1) : 1, cam = this.g.camera;
    const dist = cam ? Math.hypot(cam.position.x - cop.x, cam.position.y - cop.y, cam.position.z - cop.z) : 8, hgt = clamp(dist * 0.055, 0.42, 2.4) * pop;
    s.scale.set(hgt * 4, hgt, 1); s.position.set(0, 2.55 + hgt * 0.5 + age * 0.12, 0); s.material.opacity = Math.min(1, cop.yellT / 0.4);
  }
  onSpot(cop) {
    const g = this.g, P = g.player; if (!this.seenEver && g.story && g.story.vo) g.story.vo.event('spotted'); /* STORY:voice */ this.heat = Math.max(this.heat, K.heatSpot); if (!this.seenEver) { this.seenEver = true; } if (!cop.yelled) { cop.yelled = true; this.yell(cop); }
    this.say(`OFFICER: Visual on the suspect! ${fmtDistWord(cop.dist || 0)}!`);
    const now = performance.now() / 1000, d = cop.dist || 20;
    if (now - this.spotGap > 3.5 && g.audio && g.audio.svSting) { this.spotGap = now; g.audio.svSting('spot', d); }
    if (now - (this.cineGap || -1e9) > 28 && this.beats.cineOk(cop) && !(g.cine && g.cine.active)) { this.cineGap = now; this.beats.play('spot', cop, 'POLICE · YOU HAVE BEEN SEEN'); }
  }
  /** an eaten entity (Story.onEat) */
  onEat(e) {
    const g = this.g, P = g.player; if (!e || !e.k || !P) return; const k = e.k;
    if (k.name === 'Police Officer') { this.copsEaten++; this.heat = Math.min(5, Math.max(this.heat, 2) + K.heatCop); this.lk = { x: P.x, z: P.z }; this.say('DISPATCH: OFFICER DOWN. All units, officer down!'); return; }
    if (k.name === 'Police car') { const c = this.cars.find((x) => x.e === e); if (c) { c.taken = true; c.st = 'empty'; c.lights = false; /* the model goes down with the entity (Entities.carry); userData.end marks it eaten when the swallow is over */ let n = 0; for (const cop of c.cops) if (cop.inCar && !cop.dead) { cop.dead = true; n++; } this.copsEaten += n; this.heat = Math.min(5, Math.max(this.heat, 2) + K.heatCar + n * K.heatCop); this.lk = { x: P.x, z: P.z }; this.say(n ? 'DISPATCH: We have lost a unit. The whole unit.' : 'DISPATCH: Somebody just ate a cruiser.'); } return; }
    if (k.group !== 'person' && k.ai !== 'walker') return;
    let wit = 0, n = 0; g.ents.query(P.x, P.z, this.night ? K.witnessNight : K.witnessDay, (o) => { if (n > 6 || o === e || !o.alive || o.abs || o.ai !== 'walker') return; n++; if (!this.blocked(o.x, o.z, P.x, P.z, o.y)) wit++; });
    if (wit) { this.heat = Math.min(5, this.heat + K.heatEatSeen); this.lk = { x: P.x, z: P.z }; if (this.t - (this.callT || -99) > 12) { this.callT = this.t; this.say(Math.random() < 0.5 ? 'DISPATCH: 911 caller reports a person attacked by "some kind of animal".' : 'DISPATCH: Multiple callers. Something is eating people.'); } }
    else this.heat = Math.min(5, this.heat + K.heatEatHidden);
  }
  /** once a frame from Story.tick */
  tick(dt) {
    const g = this.g, P = g.player; if (!P) return; this.t += dt; this.seenNow = false;
    for (const c of this.cars) this.tickCar(c, dt);
    for (const cop of this.cops) if (!cop.dead) this.tickCop(cop, dt);
    for (const t of this.tracers) if (t.visible && (t.userData.life -= dt) <= 0) t.visible = false;
    // heat: cools once nobody has seen you for a while
    const ago = this.t - this.lastSeen, busy = (this.heat >= 0.3 && !this.cars.some((c) => c.st === 'drive' || c.st === 'parked')) || (this.heat >= 0.9 && this.cars.some((c) => c.st === 'drive')) || this.cops.some((c) => c.e && !c.dead && (c.st === 'exit' || c.st === 'go' || (c.st === 'search' && c.searchT < K.searchTime)));   /* a report stays hot until officers have been there and searched */
    if (!this.seenNow && !busy && ago > K.coolDelay && this.heat > 0) { this.heat = Math.max(0, this.heat - dt * (this.heat > 2 ? K.coolHot : K.coolLow)); }
    // the search area: out of it with no officer's eyes on you, they have lost you
    { const lk = this.lk; this.areaD = lk ? Math.hypot(P.x - lk.x, P.z - lk.z) : 0; this.eyes = this.seenNow || this.cops.some((c) => c.alive && (c.sees || c.aware > 0.3));
      const out = !!lk && this.heat > 0 && !this.eyes && this.areaD > this.areaR(); this.outT = out ? this.outT + dt : 0; this.leaving = out && this.outT > K.areaHold;
      if (this.leaving) { if (this.heat >= 0.3 && !this.saidOut) { this.saidOut = true; this.say('DISPATCH: Suspect is outside the search area. We have nothing.'); } this.heat = Math.max(0, this.heat - dt * K.areaCool); } else if (this.heat >= 0.3 && !out) this.saidOut = false; }
    const hot = this.heat >= 0.3; if (this.wasHot && !hot) this.onLost(); this.wasHot = hot;
    // dispatch: one cruiser per heat level (max 4), the first after a short delay
    this.dispT -= dt; const want = this.heat < 0.3 ? 0 : Math.min(this.o.maxCars || K.maxCars, Math.ceil(this.heat - 0.2)), active = this.cars.filter((c) => c.st === 'drive' || c.st === 'parked').length;
    if (want > active && this.dispT <= 0 && this.lk) { this.dispT = K.dispatchGap; this.dispatch(); }
    // siren: the nearest moving cruiser
    this.sirenT -= dt; if (this.sirenT <= 0) { let best = null, bd = 1e9; for (const c of this.cars) if (c.lights && (c.st === 'drive' || c.st === 'parked' && this.heat >= 2)) { const d = Math.hypot(c.x - P.x, c.z - P.z); if (d < bd) { bd = d; best = c; } } if (best && bd < 400 && g.audio) { this.sirenT = 5.2; g.audio.play('sirenPolice', best.x, best.z, 0.7, 1); } else this.sirenT = 1; }
    // tidy: cars that left, officers gone
    for (let i = this.cars.length - 1; i >= 0; i--) { const c = this.cars[i]; if (c.st === 'gone' || c.eaten) { this.dropCar(c); this.group.remove(c.m.root); freeCar(c.m); this.cars.splice(i, 1); for (const cop of c.cops) if (c.st === 'gone' || cop.inCar) cop.dead = true; } }   /* an eaten cruiser takes the officers still inside; the ones on foot fight on */
    for (const c of this.cops) if (c.dead && c.pool) { this.group.remove(c.pool); c.pool = null; }
    this.cops = this.cops.filter((c) => !c.dead);
    // capture: knocked down by gunfire with officers around
    if (P.downed > 0 && this.heat >= 2 && this.cops.some((c) => c.alive && Math.hypot(c.x - P.x, c.z - P.z) < 25)) this.captured = true;
  }
  onLost() {
    const g = this.g, P = g.player; if (g.story && g.story.vo) g.story.vo.event('lost'); /* STORY:voice */ this.say('DISPATCH: All units, suspect lost. Resume patrol.'); if (g.audio && g.audio.svSting) g.audio.svSting('lost', 0);
    let best = null, bd = 1e9; for (const c of this.cops) if (c.alive) { const d = Math.hypot(c.x - P.x, c.z - P.z); if (d < bd) { bd = d; best = c; } }
    if (best && this.seenEver && this.beats.cineOk(best) && !(g.cine && g.cine.active)) this.beats.play('lost', best, 'THEY LOST YOU'); this.seenEver = false;
  }
  /** ui.js drawMap: the search area (flashing red and blue, as on a police scanner) and the cruisers */
  map(c, toM, s) {
    if (this.heat < 0.3 || !this.lk) return; const [px, pz] = toM(this.lk.x, this.lk.z), r = this.areaR() * s, fl = Math.floor(this.t * 2.5) % 2 === 0;
    c.save(); c.fillStyle = fl ? 'rgba(226,60,48,0.16)' : 'rgba(60,110,240,0.16)'; c.strokeStyle = fl ? 'rgba(255,90,70,0.95)' : 'rgba(90,150,255,0.95)'; c.lineWidth = 2; c.beginPath(); c.arc(px, pz, r, 0, Math.PI * 2); c.fill(); c.stroke();
    for (const k of this.cars) { if (k.eaten || k.taken || k.st === 'gone') continue; const [x, z] = toM(k.x, k.z); c.fillStyle = k.lights && fl ? '#ff5a46' : '#5a96ff'; c.fillRect(x - 2.5, z - 2.5, 5, 5); }
    c.restore();
  }
  /** the story panel's heat meter + last radio line */
  hud() {
    const L = this.level(), cols = ['#3a8a3a', '#c9a227', '#e07b22', '#d8452a', '#b0203a', '#7a1030'], bars = [1, 2, 3, 4, 5].map((i) => `<span style="display:inline-block;width:16px;height:8px;margin-right:3px;border-radius:2px;background:${i <= L ? cols[L] : 'rgba(35,36,58,.18)'}"></span>`).join('');
    const r = this.radio[0], seen = this.cops.some((c) => c.sees), sus = !seen && this.cops.some((c) => c.alive && c.aware > 0.3);
    return `<div class="g" style="margin-top:7px"><i>${seen ? '👁' : sus ? '?' : '·'}</i><span style="font-weight:800;letter-spacing:.06em;color:${cols[L]}">HEAT ${HEAT_NAMES[L]}</span></div><div style="margin:3px 0 0 22px">${bars}</div>` + (L > 0 && this.lk ? `<div style="margin:5px 0 0 22px;font:700 11px/1.3 system-ui,sans-serif;letter-spacing:.04em;color:${seen ? '#d8452a' : this.leaving ? '#3a8a3a' : 'inherit'}">${seen ? 'THEY SEE YOU · break their line of sight' : this.areaD > this.areaR() ? (sus ? 'OUT OF THE AREA · an officer is looking your way' : 'OUT OF THE AREA · losing them') : `SEARCH AREA · ${Math.max(1, Math.ceil(this.areaR() - this.areaD))} m to the edge`}</div>` : '') + (r && this.t - r.t < 9 ? `<div style="margin-top:6px;font:600 11px/1.3 system-ui,sans-serif;opacity:.8">📻 ${r.s}</div>` : '');
  }
}
