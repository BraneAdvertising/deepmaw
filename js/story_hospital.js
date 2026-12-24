// STORY hospital (chapter 4, ST. MERCY). You are 3.7 m tall and growing; the nearest city block becomes St. Mercy General.
//   BUILDING: a white one-storey wing you can walk through (9.4 m ceilings, 6-7 m doorways): LOBBY with the reception desk and waiting chairs,
//   WARD (six beds, curtains, drips, monitors), ICU (three beds on monitors), EMERGENCY (gurneys, the ambulance door) and SURGERY (table, lamp).
//   A six-storey tower stands behind it with the red cross and a helipad; an ambulance bay with a canopy opens onto the side street.
//   Walls are real: the monster slides along them (an instance wrap of Monster.collideEntities, no shared-file change), sight lines stop at them
//   (City.rayBlocked is wrapped for the chapter, so the police cannot see through them either), and the camera cuts away whatever wall stands
//   between it and the monster (and the roof when the camera is above it).
//   PEOPLE: doctors, surgeons, nurses, patients (in beds, on gurneys, in the waiting room) and security guards are rigged figures (npc.js) over
//   hidden person entities, so eating them works as for anyone. Calm until one of them sees you; then a scream, the PA chime and CODE BLACK:
//   staff and walking patients run for the nearest exit away from you or hide in a corner; bedridden patients cower; guards radio the police
//   (the chapter 3 police start cold here and warm up on their calls) and use tasers while you are small enough.
//   AMBULANCES: until Code Black, one at a time drives in with lights and siren, parks at the kerb by the bay, the crew gets out, opens the rear
//   doors and wheels a stretcher patient into Emergency, then drives off. Heart monitors beep (and flatline when their patient is eaten).
// Sounds are synthesised (audio helpers) apart from the recorded ambulance siren already in snd/.
import * as THREE from 'three';
import { buildHuman, poseHuman, buildCar, poseCar, npcMat, OUTFITS } from './npc.js';
import { Police } from './police.js';

/* new looks for the rig builder (npc.js reads OUTFITS by kind) */
OUTFITS.patient = { shirt: 0xd6e8f0, sleeve: 0xbfd9e6, pants: 0xbfd9e6, shoe: 0xe6e6e6, belt: 0xbfd9e6, coat: 0xbfd9e6 };
OUTFITS.guard = { shirt: 0x3a3d44, sleeve: 0x3a3d44, pants: 0x22242a, shoe: 0x0e0e10, belt: 0x141414, hat: 'cap', hatCol: 0x22242a, badge: 0xc9c9c9, radio: true };
OUTFITS.surgeon = { shirt: 0x5f9a86, sleeve: 0x5f9a86, pants: 0x5f9a86, shoe: 0xe8e8e8, belt: 0x5f9a86, hat: 'bun', badge: 0xffffff };

const WH = 9.4, WX = 26, WZ = 16, TX = 22, TZ = 27, TH = 31;   /* wing half-width / half-depth, tower x half-width, tower back z, tower height (local metres) */
const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
const angD = (a, b) => Math.atan2(Math.sin(b - a), Math.cos(b - a));
const rnd = (a, b) => a + Math.random() * (b - a);
const _m4 = new THREE.Matrix4(), _q = new THREE.Quaternion(), _eu = new THREE.Euler(), _p3 = new THREE.Vector3(), _s3 = new THREE.Vector3(), _col = new THREE.Color(), _v = new THREE.Vector3();

/** merges coloured primitives into one BufferGeometry (vertex colours) */
class Mg {
  constructor() { this.p = []; this.n = []; this.c = []; }
  add(g, col, x, y, z, o = {}) {
    _eu.set(o.rx || 0, o.ry || 0, o.rz || 0); _q.setFromEuler(_eu); _m4.compose(_p3.set(x, y, z), _q, _s3.set(o.sx || 1, o.sy || 1, o.sz || 1));
    const ng = g.index ? g.toNonIndexed() : g; ng.applyMatrix4(_m4); const p = ng.attributes.position.array, n = ng.attributes.normal.array; _col.set(col);
    for (let i = 0; i < p.length; i++) { this.p.push(p[i]); this.n.push(n[i]); } for (let i = 0; i < p.length / 3; i++) this.c.push(_col.r, _col.g, _col.b);
    if (ng !== g) ng.dispose(); g.dispose(); return this;
  }
  box(w, h, d, col, x, y, z, o) { return this.add(new THREE.BoxGeometry(w, h, d), col, x, y, z, o); }
  /** an axis-aligned box from corner to corner */
  bx(x0, y0, z0, x1, y1, z1, col) { return this.box(Math.abs(x1 - x0), Math.abs(y1 - y0), Math.abs(z1 - z0), col, (x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2); }
  cyl(rt, rb, h, col, x, y, z, o, seg = 10) { return this.add(new THREE.CylinderGeometry(rt, rb, h, seg), col, x, y, z, o); }
  get empty() { return !this.p.length; }
  geo() { const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(this.p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(this.n, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(this.c, 3)); g.computeBoundingSphere(); return g; }
}

function textTex(lines, fg, bg, w = 512, h = 128) {
  if (typeof document === 'undefined') return null; const c = document.createElement('canvas'); c.width = w; c.height = h; const x = c.getContext('2d');
  x.fillStyle = bg; x.fillRect(0, 0, w, h); x.fillStyle = fg; x.textAlign = 'center'; x.textBaseline = 'middle';
  lines.forEach((l, i) => { x.font = `900 ${l[1]}px system-ui,sans-serif`; x.fillText(l[0], w / 2, h * (i + 0.5) / lines.length + 2); });
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4; return t;
}
function markTex(ch, col) {
  if (typeof document === 'undefined') return null; const c = document.createElement('canvas'); c.width = c.height = 64; const x = c.getContext('2d');
  x.fillStyle = 'rgba(20,20,30,.75)'; x.beginPath(); x.arc(32, 32, 28, 0, Math.PI * 2); x.fill(); x.lineWidth = 4; x.strokeStyle = col; x.stroke();
  x.fillStyle = col; x.font = '900 42px system-ui,sans-serif'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText(ch, 32, 35); const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; return t;
}
/** a stretcher (gurney): frame, mattress, wheels; origin on the floor, long axis z */
function stretcherGeo() {
  const g = new Mg(); g.box(0.62, 0.12, 2.0, 0xb8bcc2, 0, 0.78, 0).box(0.58, 0.1, 1.9, 0xf2f2ee, 0, 0.88, 0).box(0.5, 0.1, 0.4, 0xffffff, 0, 0.96, -0.7);
  for (const [x, z] of [[-0.26, -0.85], [0.26, -0.85], [-0.26, 0.85], [0.26, 0.85]]) g.box(0.04, 0.66, 0.04, 0x9a9ea4, x, 0.42, z).cyl(0.07, 0.07, 0.05, 0x222222, x, 0.07, z, { rz: Math.PI / 2 }, 8);
  for (const s of [-1, 1]) g.box(0.03, 0.18, 1.5, 0xc8ccd2, s * 0.31, 0.98, 0.1);
  return g.geo();
}

/* rooms of the wing (local rects) and the doors between them; 'out' is the street */
const ROOMS = { lobby: [-10, -16, 10, -2], ward: [-26, -16, -10, 16], icu: [-10, -2, 10, 16], er: [10, -16, 26, 0], or: [10, 0, 26, 16] };
const DOORS = [
  { a: 'lobby', b: 'out', x: 0, z: -16, ax: 'z', w: 7 }, { a: 'ward', b: 'out', x: -19.5, z: -16, ax: 'z', w: 5 }, { a: 'er', b: 'out', x: 26, z: -9, ax: 'x', w: 7 },
  { a: 'lobby', b: 'ward', x: -10, z: -9, ax: 'x', w: 6 }, { a: 'icu', b: 'ward', x: -10, z: 8, ax: 'x', w: 6 }, { a: 'lobby', b: 'er', x: 10, z: -9, ax: 'x', w: 6 },
  { a: 'icu', b: 'or', x: 10, z: 8, ax: 'x', w: 6 }, { a: 'lobby', b: 'icu', x: 0, z: -2, ax: 'z', w: 6 }, { a: 'er', b: 'or', x: 18, z: 0, ax: 'z', w: 6 },
];
const HIDE = { lobby: [[-9, -15], [9, -15], [-9, -3], [8.6, -3]], ward: [[-11, 15], [-11, -15], [-14, 1]], icu: [[-9, 15], [9, 15], [-9, 0]], er: [[25, -15], [11, -15], [25, -1]], or: [[25, 15], [11, 15], [25, 1]] };
const PA_CALM = ['PA: Visiting hours are now over. Thank you.', 'PA: Dr. Adeyemi to Radiology, please.', 'PA: Housekeeping to the second floor.', 'PA: Dr. Lindqvist, please call the switchboard.', 'PA: The cafeteria is now closed.'];

class Npc {
  constructor(H, role, kind, look, seed, o = {}) {
    this.H = H; this.role = role; this.kind = kind; this.h = buildHuman({ kind: look, seed, beam: role === 'guard' }); this.h.night = H.night; this.e = null; this.dead = false; this.fled = false;
    this.st = o.st || 'post'; this.k = 0; this.lookT = Math.random() * 0.3; this.vis = false; this.path = null; this.pts = o.pts || null; this.pi = 0; this.wait = rnd(1, 4); this.yaw0 = 0; this.lie = !!o.lie; this.y0 = 0; this.room = o.room || null;
    this.stuckT = 0; this.lx = 0; this.lz = 0; this.mark = null; this.zapT = 1; this.sayT = 0; this.spd = role === 'patient' ? 1.5 : role === 'guard' ? 4.2 : 3.9; this.delay = 0; this.monitor = null;
  }
  get alive() { return !this.dead && !!this.e && this.e.alive && !this.e.abs; }
  get x() { return this.e ? this.e.x : 0; } get z() { return this.e ? this.e.z : 0; }
}

/* THE UPPER FLOORS: a hero that comes in bigger than the 3.7 m of a normal player (up to 7.6 m after the big way out of chapter 3) emptied the wing in 27 s. So the bigger it comes in, the more of the
   tower's five floors is still occupied: after Code Black they come down the stairs, a group at a time, at the two ends of the wing in turn */
const GROUP = ['nurse', 'patient', 'doctor', 'patient', 'nurse', 'patient'], STAIRS = [[-17, 14.7], [21, 14.7]], floorsFor = (R) => clamp(Math.ceil((R - 1.65) / 0.03), 0, 5);   /* 3.7 m: none, from 4.1 m: all five (with two floors a hero of 5 m was through in 48 s, with three one of 4.4 m in 81 s) */
const BREAK_R = 2.6;   /* from this size on (6 m) the walls of the wing give way: after a second's push, at once from 7.7 m */
export class Hospital {
  constructor(g, story) {
    this.g = g; this.story = story; this.night = g.cfg.mood === 'night'; this.t = 0; this.npcs = []; this.ambs = []; this.mons = []; this.walls = []; this.furn = []; this.lines = []; this.alert = false; this.alertT = -1; this.seen = false;
    this.eaten = { staff: 0, pats: 0 }; this.fledN = 0; this.ambN = 0; this.ambT = 1.5; this.paT = 22; this.beep = 0; this.flats = []; this.zaps = []; this.toasted = {}; this.floors = this.up = floorsFor(g.player ? g.player.R : 0); this.upT = 12; this.pend = []; this.stair = 0;
    this.drv = Object.create(Police.prototype); this.drv.g = g;   /* the police road helpers (bfs, kerb waypoints, pure-pursuit driving) work on any car object */
    this.root = new THREE.Group(); this.root.name = 'hospital'; g.scene.add(this.root);
    { const gg = new THREE.BufferGeometry(); gg.setAttribute('position', new THREE.Float32BufferAttribute([0, 0, 0, 0, 0, 0, 0, 0, 0], 3)); const pm = new THREE.Mesh(gg, new THREE.MeshBasicMaterial({ colorWrite: false, depthWrite: false })); pm.frustumCulled = false; pm.renderOrder = -1e3;
      pm.onBeforeRender = () => { if (this.story.done || g.ended) this.cut(); }; this.root.add(pm); }   /* once the chapter has ended the story no longer ticks: the outro camera still needs the walls cut away */
    this.mat = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.82, metalness: 0.02, emissive: 0xffffff, emissiveIntensity: this.night ? 0.1 : 0.02 });
    this.matIn = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.78, metalness: 0.02, emissive: 0xffffff, emissiveIntensity: this.night ? 0.42 : 0.12 });   /* the rooms are lit (fluorescent tubes): no dynamic lights */
    this.matIn.onBeforeCompile = (sh) => { sh.fragmentShader = sh.fragmentShader.replace('vec3 totalEmissiveRadiance = emissive;', 'vec3 totalEmissiveRadiance = emissive * vColor.rgb;'); };   /* self-light tinted by each face's own colour, so the pale walls keep their colour and the dado rail and floor lines stay readable */
    this.matIn.customProgramCacheKey = () => 'hospIn';
    /* the lot and the room floors sit a few cm over the city's lot ground, which is itself pulled toward the camera (polygonOffset -2): pull ours harder or the grass shows through them at a distance */
    this.matG = this.mat.clone(); this.matF = this.matIn.clone(); this.matF.onBeforeCompile = this.matIn.onBeforeCompile; this.matF.customProgramCacheKey = this.matIn.customProgramCacheKey;
    for (const m of [this.matG, this.matF]) { m.polygonOffset = true; m.polygonOffsetFactor = -4; m.polygonOffsetUnits = -8; }
    this.glow = new THREE.MeshBasicMaterial({ vertexColors: true });
    this.scrOn = new THREE.MeshBasicMaterial({ color: 0x38e07a }); this.scrFlat = new THREE.MeshBasicMaterial({ color: 0x6a1010 });
    this.zapMat = new THREE.MeshBasicMaterial({ color: 0xb8e4ff, transparent: true, opacity: 0.95, blending: THREE.AdditiveBlending, depthWrite: false });
    const mx = markTex('!', '#ff4a3a'); this.markMat = mx ? new THREE.SpriteMaterial({ map: mx, depthTest: false, transparent: true }) : null;
    this.site(); this.clear(); this.build(); this.furnish(); this.people(); this.hook(); this.startSpot();
    this.say('PA: Visiting hours are now over. Thank you.', true);
    const pol = story.police; if (pol) { pol.heat = 0; pol.lk = null; pol.wasHot = false; pol.radio.length = 0; pol.o.maxCars = 2 + (this.floors >> 1); pol.dispT = 6; pol.say('DISPATCH: All units, the animal was last seen heading inland. Stay alert.'); }
    this.warm();
  }

  // ------------------------------------------------------------------ the site: the city block nearest the hero, front facing the hero
  site() {
    const g = this.g, C = g.city, P = g.player; let best = null, bd = 1e18;
    for (const b of C.blocks.values()) { if ((b.sp && b.sp.blocks.length > 1) || b.kind === 'harbour' || b.kind === 'landmark' || b.kind === 'factory') continue; const d = (b.cx - P.x) ** 2 + (b.cz - P.z) ** 2; if (d < bd) { bd = d; best = b; } }
    this.blk = best; const cx = best.cx, cz = best.cz, dx = P.x - cx, dz = P.z - cz; const f = Math.abs(dx) > Math.abs(dz) ? [Math.sign(dx), 0] : [0, Math.sign(dz) || 1];
    const th = Math.atan2(-f[0], -f[1]); this.cx = cx; this.cz = cz; this.th = th; this.co = Math.cos(th); this.si = Math.sin(th); this.y0 = (C.groundY ? C.groundY(cx, cz) : 4.2) + 0.02;
    /* the ambulance bay goes on the side (local +x before the mirror) that has a street along it */
    const ns = C.nodeList || [], has = (x, z) => ns.some((n) => (n.x - x) ** 2 + (n.z - z) ** 2 < 25);
    this.sx = 1; const ok = (s) => { this.sx = s; const a = this.w(40, -40), b = this.w(40, 40); return has(a.x, a.z) && has(b.x, b.z); };
    if (!ok(1) && !ok(-1)) this.sx = 1;
  }
  /** the hero starts across the street from the front door (the nearest block can be hundreds of metres from the shore) */
  startSpot() {
    const g = this.g, P = g.player; if (!P) return; const p = this.w(0, -44), q = this.w(0, 0); P.x = p.x; P.z = p.z; P.yaw = Math.atan2(q.x - p.x, q.z - p.z); P.vx = P.vz = 0; P.intro = 0; P.introT = 0;
    P.y = P.groundY = g.ents.groundY(P.x, P.z); if (P.model && P.model.group) P.model.group.visible = true; if (P.applyTransform) P.applyTransform();
    g.camYaw = P.yaw; g.camPitch = 0.3; g.camSmooth = 0; g.camCur = null; if (g.camPos) g.camPos.set(P.x - Math.sin(P.yaw) * 10, P.y + 6, P.z - Math.cos(P.yaw) * 10); if (g.camTarget) g.camTarget.set(P.x, P.y + 2, P.z);
  }
  /** local (x, z) -> world */
  w(lx, lz) { return { x: this.cx + this.sx * lx * this.co + lz * this.si, z: this.cz - this.sx * lx * this.si + lz * this.co }; }
  /** world -> local */
  l(x, z) { const dx = x - this.cx, dz = z - this.cz; return { x: this.sx * (dx * this.co - dz * this.si), z: dx * this.si + dz * this.co }; }
  wyaw(ly) { return this.th + this.sx * ly; }
  inWing(x, z, m = 0) { const p = this.l(x, z); return Math.abs(p.x) < WX + m && Math.abs(p.z) < WZ + m; }
  roomOf(x, z) { const p = this.l(x, z); for (const k in ROOMS) { const r = ROOMS[k]; if (p.x >= r[0] && p.x <= r[2] && p.z >= r[1] && p.z <= r[3]) return k; } return null; }

  /** the block is cleared: its buildings (and their furniture) and everything standing on it go */
  clear() {
    const g = this.g, C = g.city, E = g.ents, cx = this.cx, cz = this.cz, H = 34.5;
    for (const b of C.buildings.slice()) {
      if (b.x1 < cx - H || b.x0 > cx + H || b.z1 < cz - H || b.z0 > cz + H) continue;
      for (const e of b.entities.slice()) E.remove(e); b.count = 0; b.dirty.clear(); b.shellDirty = false;
      for (const m of b.meshes) if (m) { m.visible = false; if (m.parent) m.parent.remove(m); }
      const i = C.buildings.indexOf(b); if (i >= 0) C.buildings.splice(i, 1); if (E.activeB) E.activeB.delete(b); if (E.needFurn) E.needFurn.delete(b);
      for (const a of C.bgrid.values()) { const j = a.indexOf(b); if (j >= 0) a.splice(j, 1); }
    }
    C.meshV = (C.meshV | 0) + 1;   /* SPEED: js/shadowproxy.js, js/cityfar.js look again */
    const kill = []; E.query(cx, cz, 50, (e) => { if (e.alive && !e.abs && Math.abs(e.x - cx) < H && Math.abs(e.z - cz) < H) kill.push(e); }); for (const e of kill) E.remove(e);
  }

  // ------------------------------------------------------------------ geometry
  mesh(geo, mat, parent) { const m = new THREE.Mesh(geo, mat || this.mat); m.castShadow = true; m.receiveShadow = true; (parent || this.bg).add(m); return m; }
  /** a wall from (ax, az) to (bx, bz) along one axis; o: { ext: outward sign (windows on that face), t, h, y0, col, glow: false, noCol } */
  wall(ax, az, bx, bz, o = {}) {
    const t = o.t || (o.ext ? 0.5 : 0.35), h = o.h || WH, yb = o.y0 || 0, alongX = az === bz, L = alongX ? Math.abs(bx - ax) : Math.abs(bz - az); if (L < 0.05) return;
    const gr = new THREE.Group(); this.bg.add(gr); const m = new Mg(), col = o.col || (o.ext ? 0xeef0ee : 0xdcefe8);
    if (alongX) m.bx(Math.min(ax, bx), yb, az - t / 2, Math.max(ax, bx), yb + h, az + t / 2, col); else m.bx(ax - t / 2, yb, Math.min(az, bz), ax + t / 2, yb + h, Math.max(az, bz), col);
    if (!o.ext && !o.y0) { if (alongX) m.bx(Math.min(ax, bx), 0, az - t / 2 - 0.02, Math.max(ax, bx), 1.1, az + t / 2 + 0.02, 0x9fb7ae); else m.bx(ax - t / 2 - 0.02, 0, Math.min(az, bz), ax + t / 2 + 0.02, 1.1, Math.max(az, bz), 0x9fb7ae); }   /* a darker dado rail band */
    this.mesh(m.geo(), o.ext || o.y0 ? this.mat : this.matIn, gr);
    if (o.ext && !o.y0 && L > 2.6) {   /* two bands of lit windows on the outer face (the wing reads as two storeys from the street) */
      const wg = new Mg(), off = o.ext * (t / 2 + 0.03), n = Math.floor((L - 1.2) / 3.4), a0 = (alongX ? Math.min(ax, bx) : Math.min(az, bz)) + (L - n * 3.4) / 2 + 1.7;
      for (let i = 0; i < n; i++) for (const y of [3.0, 6.7]) { const s = a0 + i * 3.4, lit = (i * 7 + y * 3) % 5 !== 1, c = lit ? (y > 5 ? 0xd9ecff : 0xfff1cf) : 0x33404a; if (alongX) wg.box(2.0, 2.0, 0.06, c, s, y, az + off); else wg.box(0.06, 2.0, 2.0, c, ax + off, y, s); }
      if (!wg.empty) this.mesh(wg.geo(), this.glow, gr).castShadow = false;
    }
    const A = this.w(ax, az), B = this.w(bx, bz); this.walls.push({ ax: A.x, az: A.z, bx: B.x, bz: B.z, ht: t / 2, top: yb + h, bot: yb, gr, col: !o.noCol, tower: !!o.tower });
  }
  /** walls along x at z from x0 to x1 with door gaps [[a, b], ...] (lintels above the gaps) */
  hw(z, x0, x1, gaps, o = {}) { let a = x0; for (const [g0, g1] of gaps) { this.wall(a, z, g0, z, o); this.wall(g0, z, g1, z, Object.assign({}, o, { y0: 7.7, h: WH - 7.7, noCol: true })); a = g1; } this.wall(a, z, x1, z, o); }
  vw(x, z0, z1, gaps, o = {}) { let a = z0; for (const [g0, g1] of gaps) { this.wall(x, a, x, g0, o); this.wall(x, g0, x, g1, Object.assign({}, o, { y0: 7.7, h: WH - 7.7, noCol: true })); a = g1; } this.wall(x, a, x, z1, o); }
  build() {
    const y0 = this.y0; this.bg = new THREE.Group(); this.bg.position.set(this.cx, y0, this.cz); this.bg.rotation.y = this.th; this.bg.scale.x = this.sx; this.root.add(this.bg);
    // the lot: paving, a lawn strip, parking bays, painted paths
    const gm = new Mg(); gm.bx(-30.5, -0.1, -30.5, 30.5, 0.03, 30.5, 0x9ea19c);
    gm.bx(-30, 0.03, -29.5, -13, 0.06, -21, 0x4c8a3a).bx(13, 0.03, -29.5, 25, 0.06, -21, 0x4c8a3a).bx(-30, 0.03, 18, -24, 0.06, 30, 0x4c8a3a);
    gm.bx(-5, 0.03, -30.5, 5, 0.06, -16, 0xc9c6bc);   /* the front walk */
    for (let i = 0; i < 8; i++) gm.bx(-28 + i * 3.1, 0.03, 23, -27.88 + i * 3.1, 0.065, 29, 0xf2f2ee);
    gm.bx(26.3, 0.03, -14, 33, 0.06, -4, 0xd7c64a); gm.bx(26.6, 0.035, -13.6, 32.6, 0.065, -4.4, 0x9ea19c);   /* the ambulance bay box */
    this.mesh(gm.geo(), this.matG).castShadow = false;
    // floors of the rooms, wayfinding lines
    const fm = new Mg(), FC = { lobby: 0xd8d2c4, ward: 0xc9ddd6, icu: 0xcfd9e2, er: 0xddd6c4, or: 0xb9d6cf };
    for (const k in ROOMS) { const r = ROOMS[k]; fm.bx(r[0], 0.06, r[1], r[2], 0.1, r[3], FC[k]); }
    fm.bx(-0.3, 0.1, -16, 0.3, 0.115, -9, 0x2f6fc0).bx(-0.3, 0.1, -9.3, 26, 0.115, -8.7, 0x2f6fc0).bx(4, 0.1, -16, 4.6, 0.115, -6, 0xc03030).bx(4, 0.1, -6.3, 18, 0.115, -5.7, 0xc03030).bx(17.7, 0.1, -6, 18.3, 0.115, 8, 0xc03030);
    this.mesh(fm.geo(), this.matF).castShadow = false;
    // walls
    this.hw(-WZ, -WX, WX, [[-22, -17], [-3.5, 3.5]], { ext: -1 }); this.hw(WZ, -WX, WX, [], { ext: 1 }); this.vw(-WX, -WZ, WZ, [], { ext: -1 }); this.vw(WX, -WZ, WZ, [[-12.5, -5.5]], { ext: 1 });
    this.vw(-10, -WZ, WZ, [[-12, -6], [5, 11]]); this.vw(10, -WZ, WZ, [[-12, -6], [5, 11]]); this.hw(-2, -10, 10, [[-3, 3]]); this.hw(0, 10, WX, [[15, 21]]);
    // the roof (and the ceiling seen from inside): one group hidden when the camera rises above it with the monster inside
    this.roof = new THREE.Group(); this.bg.add(this.roof); const rm = new Mg(); rm.bx(-WX - 0.3, WH, -WZ - 0.3, WX + 0.3, WH + 0.5, WZ + 0.3, 0xcfd3d2);
    for (const [x0, z0, x1, z1] of [[-WX - 0.3, -WZ - 0.3, WX + 0.3, -WZ + 0.1], [-WX - 0.3, WZ - 0.1, WX + 0.3, WZ + 0.3], [-WX - 0.3, -WZ, -WX + 0.1, WZ], [WX - 0.1, -WZ, WX + 0.3, WZ]]) rm.bx(x0, WH + 0.5, z0, x1, WH + 1.3, z1, 0xeef0ee);
    for (const [x, z] of [[-18, -6], [-14, 8], [16, -8], [20, 9]]) rm.box(2.4, 1.2, 1.6, 0xa9aeb2, x, WH + 1.1, z);
    this.mesh(rm.geo(), this.mat, this.roof); const ce = new Mg(); ce.bx(-WX, WH - 0.12, -WZ, WX, WH - 0.02, WZ, 0xf1f3f0); this.mesh(ce.geo(), this.matIn, this.roof).castShadow = false;
    const lm = new Mg(); for (const k in ROOMS) { const r = ROOMS[k]; for (let x = r[0] + 2.5; x < r[2] - 1; x += 5) for (let z = r[1] + 2.5; z < r[3] - 1; z += 5) lm.box(2.4, 0.05, 0.6, 0xf4f8ff, x, WH - 0.03, z); }
    this.mesh(lm.geo(), this.glow, this.roof).castShadow = false;
    // the tower behind (solid), its windows, the red cross and the helipad
    this.tower = new THREE.Group(); this.bg.add(this.tower); const tm = new Mg(); tm.bx(-TX, 0, WZ, TX, TH, TZ, 0xeef1f0).bx(-TX - 0.4, TH, WZ - 0.4, TX + 0.4, TH + 1.1, TZ + 0.4, 0xd6dad9);
    for (let y = WH + 3; y < TH - 1; y += 3.6) tm.bx(-TX - 0.05, y - 0.25, WZ - 0.06, TX + 0.05, y - 0.05, TZ + 0.06, 0xc2c9cc);
    this.mesh(tm.geo(), this.mat, this.tower);
    const tw = new Mg(); for (let y = 1.6; y < TH - 1.5; y += 3.6) { const hi = y > WH + 1; for (let i = 0; i < 12; i++) { const x = -TX + 1.9 + i * 3.6, lit = (i * 5 + Math.round(y) * 3) % 7 > 1, c = lit ? 0xf3ecd4 : 0x2c3640; if (hi && Math.abs(x) > 4.5) tw.box(2.2, 1.9, 0.06, c, x, y + 1, WZ - 0.04); tw.box(2.2, 1.9, 0.06, c, x, y + 1, TZ + 0.04); }
      for (let i = 0; i < 3; i++) { const z = WZ + 2 + i * 3.6; if (!hi) continue; const c = (i + Math.round(y)) % 4 ? 0xf3ecd4 : 0x2c3640; tw.box(0.06, 1.9, 2.2, c, -TX - 0.04, y + 1, z); tw.box(0.06, 1.9, 2.2, c, TX + 0.04, y + 1, z); } }
    tw.bx(-3.4, WH + 4.4, WZ - 0.12, 3.4, WH + 15.8, WZ - 0.06, 0xf6f6f2);   /* the white panel behind the cross */
    tw.bx(-1.1, WH + 5.2, WZ - 0.22, 1.1, WH + 15, WZ - 0.12, 0xff2a22).bx(-4.9, WH + 9, WZ - 0.22, 4.9, WH + 11.2, WZ - 0.12, 0xff2a22);
    this.mesh(tw.geo(), this.glow, this.tower).castShadow = false;
    for (const [ax, az, bx, bz] of [[-TX, WZ, -TX, TZ], [-TX, TZ, TX, TZ], [TX, TZ, TX, WZ]]) { const A = this.w(ax, az), B = this.w(bx, bz); this.walls.push({ ax: A.x, az: A.z, bx: B.x, bz: B.z, ht: 0.3, top: TH, bot: 0, gr: null, col: true, tower: true }); }
    // canopies: the main entrance and the ambulance bay (posts, slab, glowing fascia)
    const cm = new Mg(); cm.bx(-6, 7.7, -23, 6, 8.2, -16, 0xe8ebea); for (const x of [-5.4, 5.4]) cm.bx(x - 0.2, 0, -22.6, x + 0.2, 7.7, -22.2, 0xb9bfc2);
    cm.bx(26, 7.7, -15, 33.5, 8.2, -3, 0xe8ebea); for (const z of [-14.5, -3.5]) cm.bx(32.8, 0, z - 0.2, 33.2, 7.7, z + 0.2, 0xb9bfc2);
    this.mesh(cm.geo());
    const cg = new Mg(); cg.bx(-6, 8.2, -23.06, 6, 8.7, -23.0, 0x1f5fb0).bx(33.5, 8.2, -15, 33.56, 8.8, -3, 0xd82a26).bx(-0.5, 8.75, -23.1, 0.5, 10.35, -23.04, 0xff2a22).bx(-1.3, 9.15, -23.1, 1.3, 9.95, -23.04, 0xff2a22);
    for (const [x] of STAIRS) cg.bx(x - 1.7, 5.3, WZ - 0.34, x + 1.7, 5.9, WZ - 0.28, 0x2fae5a);   /* the lit sign over a stairs door */
    this.mesh(cg.geo(), this.glow).castShadow = false;
    // signs (not under the mirrored group, so the letters read the right way)
    const sMerc = textTex([['ST. MERCY', 74], ['GENERAL HOSPITAL', 34]], '#ffffff', '#1f4f96', 512, 160), sEmer = textTex([['EMERGENCY', 92]], '#ffffff', '#c8201c', 512, 112);
    const sign = (tex, w, h, lx, ly, lz, nx, nz) => { if (!tex) return; const m = new THREE.Mesh(new THREE.PlaneGeometry(w, h), new THREE.MeshBasicMaterial({ map: tex })); const p = this.w(lx, lz), q = this.w(lx + nx, lz + nz); m.position.set(p.x, this.y0 + ly, p.z); m.rotation.y = Math.atan2(q.x - p.x, q.z - p.z); this.root.add(m); return m; };
    sign(sMerc, 11, 3.4, 0, WH + 2.2, WZ - 0.25, 0, -1); sign(sMerc, 6.5, 2.0, 0, 6.6, -23.1, 0, -1); sign(sEmer, 9, 1.95, 33.6, 9.8, -9, 1, 0);
    // the helipad on the tower roof (an instanced prop)
    const hp = this.w(0, 21.5), he = this.g.ents.add('helipad', hp.x, this.y0 + TH + 1.1, hp.z, { yaw: this.th, s: 0.7 }); if (he) this.furn.push(he);
  }

  // ------------------------------------------------------------------ furniture (instanced props: they can be eaten) and fixed medical gear
  put(k, lx, lz, ly = 0, o = {}) { const p = this.w(lx, lz), e = this.g.ents.add(k, p.x, this.y0 + 0.1 + ly, p.z, { yaw: this.wyaw(o.yaw || 0), tintI: o.tintI ?? 0, s: o.s, lit: this.inWing(p.x, p.z) ? 2 : 0 /* ---- NIGHT ---- furniture under the ward's tubes */ }); if (e) this.furn.push(e); return e; }
  monitor(lx, lz, ly = 0) {
    const m = new Mg(); m.bx(lx - 0.25, 0, lz - 0.2, lx + 0.25, 0.9, lz + 0.2, 0x8e959b).bx(lx - 0.04, 0.9, lz - 0.04, lx + 0.04, 1.3, lz + 0.04, 0x6a7076).bx(lx - 0.32, 1.3, lz - 0.08, lx + 0.32, 1.78, lz + 0.08, 0x2a2e33);
    this.mesh(m.geo(), this.matIn, this.fix); const s = new THREE.Mesh(new THREE.BoxGeometry(0.52, 0.36, 0.02), this.scrOn); s.position.set(lx, 1.54, lz + 0.085); this.fix.add(s);
    const w = this.w(lx, lz); const mon = { s, x: w.x, z: w.z, pat: null, flat: false, beatT: Math.random() }; this.mons.push(mon); return mon;
  }
  furnish() {
    this.fix = new THREE.Group(); this.fix.position.y = 0.1; this.bg.add(this.fix); const dm = new Mg();
    // lobby: reception, waiting rows, plants, a TV
    this.put('reception', 0, -7, 0, { yaw: Math.PI }); this.put('cabinet', -2.2, -4.4); this.put('cabinet', 2.2, -4.4);
    for (let i = 0; i < 4; i++) { this.put('chair', -8.6 + i * 0.9, -13.2, 0, { yaw: 0 }); this.put('chair', -8.6 + i * 0.9, -10.4, 0, { yaw: Math.PI }); this.put('chair', 5.2 + i * 0.9, -13.2); }
    for (const [x, z] of [[-9.2, -15.2], [9.2, -15.2], [-9.2, -2.8], [9.2, -2.8]]) this.put('plantpot', x, z); this.put('tv', -9.5, -11.8, 1.2, { yaw: Math.PI / 2 });
    // ward: six beds along the west wall with curtains, drips, monitors; a nurses' station
    this.wardBeds = []; for (let i = 0; i < 6; i++) { const z = -12.5 + i * 5; this.put('bed', -24.6, z, 0, { yaw: Math.PI / 2 }); this.wardBeds.push([-24.6, z]); dm.bx(-26, 0, z + 2.38, -21.6, 2.4, z + 2.44, 0x9cc8c0); dm.bx(-21.62, 2.3, z - 2.5, -21.56, 2.42, z + 2.5, 0xb9bfc2); dm.cyl(0.02, 0.02, 1.9, 0xb9bfc2, -25.4, 0.95, z + 1.3, {}, 6).box(0.2, 0.3, 0.06, 0xdff2ff, -25.4, 1.85, z + 1.3); }
    for (const i of [0, 1, 3, 5]) this.monitor(-25.4, -12.5 + i * 5 - 1.4); this.put('counter', -14.5, 0.5, 0, { yaw: Math.PI / 2 }); this.put('desk', -12.3, 0.5, 0, { yaw: -Math.PI / 2 }); this.put('cabinet', -11, 14.6);
    // ICU: three beds on monitors against the back wall
    this.icuBeds = []; for (const x of [-6, 0, 6]) { this.put('bed', x, 14.6, 0, { yaw: Math.PI }); this.icuBeds.push([x, 14.6]); this.monitor(x + 1.5, 15.3); dm.cyl(0.02, 0.02, 1.9, 0xb9bfc2, x - 1.3, 0.95, 15.2, {}, 6).box(0.2, 0.3, 0.06, 0xdff2ff, x - 1.3, 1.85, 15.2); dm.bx(x + 2.7, 0, 12.2, x + 2.76, 2.4, 16, 0x9cc8c0); }
    this.put('desk', 0, 4, 0, { yaw: Math.PI }); this.put('cabinet', -9, 1); this.put('plantpot', 9, 1);
    // emergency: gurneys, curtain bays, cabinets
    const sg = stretcherGeo(); this.gurneys = [];
    for (const [x, z] of [[13, -13], [17.5, -13], [22, -13]]) { const m = this.mesh(sg, npcMat(), this.fix); m.position.set(x, 0, z); this.gurneys.push([x, z]); dm.bx(x + 2.2, 0, -16, x + 2.26, 2.4, -11.4, 0x9cc8c0); }
    this.put('cabinet', 11, -1); this.put('cabinet', 12, -1); this.put('cabinet', 25, -1); this.monitor(15.2, -14.8);
    // surgery: the table, the lamp, the trolley, the machines
    dm.bx(16.9, 0, 6.6, 19.1, 0.8, 10.4, 0x6f7a82).bx(16.6, 0.8, 6.2, 19.4, 0.98, 10.8, 0x3f8f86);
    dm.cyl(0.08, 0.08, 6.4, 0xb9bfc2, 18, WH - 3.2, 8.5, {}, 8).box(0.12, 0.12, 2.2, 0xb9bfc2, 18, 6.3, 7.5).cyl(1.0, 0.7, 0.35, 0xdfe3e6, 18, 5.4, 6.6, {}, 16).cyl(0.75, 0.75, 0.05, 0xfffbe8, 18, 5.2, 6.6, {}, 16);
    dm.bx(21, 0, 5.6, 22.2, 0.9, 6.4, 0xb9bfc2).bx(20.9, 0.9, 5.5, 22.3, 0.95, 6.5, 0xdfe3e6).bx(13.6, 0, 10, 14.6, 1.6, 11.2, 0x8a9ea8);
    this.monitor(14.6, 7.8); this.put('cabinet', 25, 15); this.put('cabinet', 25, 13.5); this.put('shelf', 11.2, 15.2);
    for (const [x] of STAIRS) dm.bx(x - 2, 0, 15.62, x + 2, 5.1, 15.9, 0x8a969e).bx(x - 1.7, 0, 15.56, x - 0.06, 4.8, 15.66, 0x55707c).bx(x + 0.06, 0, 15.56, x + 1.7, 4.8, 15.66, 0x55707c);   /* the doors to the tower's stairs */
    this.mesh(dm.geo(), this.matIn, this.fix);
    // the lot: trees and benches by the front walk, lamps
    for (const [x, z] of [[-27, -25], [-20, -25], [-14.5, -27.5], [16, -25], [22, -27.5]]) this.put('treeS', x, z, 0, { yaw: x });
    this.put('bench', -8, -26, 0, { yaw: Math.PI / 2 }); this.put('bench', 8, -26, 0, { yaw: -Math.PI / 2 });
  }

  // ------------------------------------------------------------------ people
  spawn(n, lx, lz, lyaw, ly = 0) {
    const g = this.g, p = this.w(lx, lz), e = g.ents.add(n.kind, p.x, this.y0 + 0.1 + ly, p.z, { yaw: this.wyaw(lyaw) }); if (!e) { n.dead = true; return null; }
    e.cg = n.h.root; e.cg0 = { s: e.s, yaw: 0 }; e.sx = e.sy = e.sz = 1; n.h.root.userData.end = () => { n.dead = true; }; this.root.add(n.h.root); n.e = e; n.y0 = this.y0 + 0.1 + ly; g.ents.write(e); this.npcs.push(n); return e;
  }
  person(role, look, lx, lz, lyaw, o = {}) { const kind = role === 'patient' ? 'patient' : role === 'guard' ? 'guard' : look === 'medic' ? 'medic' : look === 'nurse' ? 'nurse' : 'doctor'; const n = new Npc(this, role, kind, look, (this.npcs.length * 37 + 11) | 0, o); this.spawn(n, lx, lz, lyaw, o.ly || 0); if (o.lie) { n.h.mode = 'down'; for (let i = 0; i < 30; i++) poseHuman(n.h, 0.1); } else if (o.sit) n.h.mode = 'sit'; return n; }
  people() {
    const pts = (a) => a.map(([x, z]) => this.w(x, z));
    // patients: in beds (lying), on a gurney, waiting
    const bed = (x, z, yaw, dz) => this.person('patient', 'patient', x + Math.sin(yaw) * dz, z + Math.cos(yaw) * dz, yaw, { lie: true, ly: 0.66, st: 'bed' });
    for (const i of [0, 1, 3, 5]) { const [x, z] = this.wardBeds[i], n = bed(x, z, Math.PI / 2, 0.15); const mon = this.mons.find((m) => !m.pat && Math.abs(this.l(m.x, m.z).z - z) < 2 && this.l(m.x, m.z).x < -20); if (mon) { mon.pat = n; n.monitor = mon; } }
    this.icuBeds.forEach(([x, z], i) => { if (i === 2) return; const n = bed(x, z, Math.PI, 0.15); const mon = this.mons.find((m) => !m.pat && Math.abs(this.l(m.x, m.z).x - (x + 1.5)) < 0.5); if (mon) { mon.pat = n; n.monitor = mon; } });
    { const n = this.person('patient', 'patient', 18, 8.5, 0, { lie: true, ly: 0.75, st: 'bed' }); const mon = this.mons.find((m) => !m.pat && this.l(m.x, m.z).x < 15 && this.l(m.x, m.z).z > 5); if (mon) { mon.pat = n; n.monitor = mon; } }
    { const n = this.person('patient', 'patient', 17.5, -12.85, 0, { lie: true, ly: 0.74, st: 'bed' }); const mon = this.mons.find((m) => !m.pat && this.l(m.x, m.z).z < -10); if (mon) { mon.pat = n; n.monitor = mon; } }
    this.person('patient', 'patient', -7.25, -10.1, Math.PI, { sit: true, st: 'sit' });
    // staff
    this.person('staff', 'nurse', 0, -5.6, Math.PI, { st: 'post' });   /* reception */
    this.person('staff', 'nurse', -20, -6, 0, { st: 'rounds', pts: pts([[-21, -12], [-21, -2], [-21, 8], [-15, 2]]) });
    this.person('staff', 'doctor', -22.4, 3, -Math.PI / 2, { st: 'post' });
    this.person('staff', 'nurse', -2, 11.5, 0, { st: 'rounds', pts: pts([[-6, 12], [6, 12], [0, 6]]) });
    this.person('staff', 'doctor', 16, -10.5, Math.PI, { st: 'post' });
    this.person('staff', 'nurse', 21, -7, 0, { st: 'rounds', pts: pts([[13, -10], [22, -10], [20, -4]]) });
    this.person('staff', 'surgeon', 16.1, 8.5, Math.PI / 2, { st: 'post' }); this.person('staff', 'surgeon', 19.9, 8.7, -Math.PI / 2, { st: 'post' }); this.person('staff', 'nurse', 20.6, 6.9, -Math.PI / 2, { st: 'post' });
    // security: one walks the lobby and the front, one walks round the outside
    this.person('guard', 'guard', -7, -4, 0, { st: 'patrol', pts: pts([[-7, -4], [7, -4], [7, -13.5], [-7, -13.5]]) });
    this.person('guard', 'guard', 29, -12, 0, { st: 'patrol', pts: pts([[29, -12], [29, 29], [-29, 29], [-29, -12], [-29, 29], [29, 29]]) });
    for (const n of this.npcs) { n.home = { x: n.e.x, z: n.e.z, yaw: n.e.yaw }; n.room = this.roomOf(n.e.x, n.e.z); }
  }
  setMark(n, on) { if (!this.markMat) return; if (!on) { if (n.mark) n.mark.visible = false; return; } if (!n.mark) { n.mark = new THREE.Sprite(this.markMat); n.mark.scale.set(0.5, 0.5, 1); n.mark.position.set(0, 2.25, 0); n.mark.renderOrder = 9; n.h.root.add(n.mark); } n.mark.visible = true; }

  // ------------------------------------------------------------------ walls: collision, sight, the camera cut
  /** pushes the circle (p.x, p.z, radius r) out of every wall it overlaps; feet height y */
  collide(p, r, y = 0) {
    let hit = false;
    for (let it = 0; it < 2; it++) for (const s of this.walls) {
      if (!s.col) continue; const dx = s.bx - s.ax, dz = s.bz - s.az, L2 = dx * dx + dz * dz || 1, u = clamp(((p.x - s.ax) * dx + (p.z - s.az) * dz) / L2, 0, 1), qx = s.ax + dx * u, qz = s.az + dz * u;
      let ex = p.x - qx, ez = p.z - qz, d = Math.hypot(ex, ez); const m = r + s.ht; if (d >= m) continue;
      if (d < 1e-4) { const L = Math.sqrt(L2); ex = -dz / L; ez = dx / L; d = 1e-4; } else { ex /= d; ez /= d; }
      p.x += ex * (m - d); p.z += ez * (m - d); hit = true;
    }
    return hit;
  }
  /** a hero of 6 m and more walks through the ward's walls: it leans on one for a moment and the wall comes down. It used to be stopped like by steel by walls that reached to its chest, and the last nurse sat behind one. The tower behind the wing holds */
  ram(p, r, dt) {
    const g = this.g, P = g.player; for (const s of this.walls) {
      if (!s.col || s.tower || !s.gr) continue; const near = segDist(p.x, p.z, s) < r + s.ht + 0.05; if (!near) { if (s.lean) s.lean = Math.max(0, s.lean - dt); continue; }
      if (Math.hypot(P.in.x, P.in.z) < 0.3) continue; if ((s.lean = (s.lean || 0) + dt) < (P.R < 3.35 ? 0.9 : 0.25)) continue;
      s.col = false; s.broken = true; s.gr.visible = false; this.brokenN = (this.brokenN || 0) + 1; const L = Math.hypot(s.bx - s.ax, s.bz - s.az), n = Math.min(6, 2 + Math.round(L / 3)), y = this.y0 + 0.4 * (s.top - s.bot);
      for (let i = 0; i < n; i++) { const u = (i + 0.5) / n, x = s.ax + (s.bx - s.ax) * u, z = s.az + (s.bz - s.az) * u; g.fx.dust(x, y, z, 1.6, 7); if (i < 4) g.ents.add('rubble', x + (Math.random() - 0.5), this.y0 + 0.05, z + (Math.random() - 0.5), { yaw: Math.random() * 6.283, s: 0.7 + 0.5 * Math.random() }); }
      g.sfx('crumble', p.x, p.z, 0.8, P.R); g.fx.addShake(0.25);
    }
  }
  /** does a wall stand between the two points (2D, both below the wall tops)? */
  blocked(ax, az, bx, bz, ay, by) {
    for (const s of this.walls) { if (!s.col) continue; if (ay !== undefined && Math.min(ay, by) > this.y0 + s.top) continue; if (segX(ax, az, bx, bz, s.ax, s.az, s.bx, s.bz)) return true; }
    return false;
  }
  hook() {
    const g = this, P = this.g.player, C = this.g.city;
    if (P) { const base = Object.getPrototypeOf(P).collideEntities; P.collideEntities = function (p, dt) { base.call(this, p, dt); if (this.R >= BREAK_R) g.ram(p, 0.5 * this.R, dt || 1 / 30); g.collide(p, 0.5 * this.R); }; this._P = P; }   /* the hero slides along the hospital walls */
    if (C) { const rb = C.rayBlocked; C.rayBlocked = function (ax, ay, az, bx, by, bz) { return rb.call(this, ax, ay, az, bx, by, bz) || g.blocked(ax, az, bx, bz, ay, by); }; this._C = C; }   /* police and the hospital share the same sight lines */
  }
  unhook() { if (this._P) { delete this._P.collideEntities; this._P = null; } if (this._C) { delete this._C.rayBlocked; this._C = null; } }
  /** whatever wall stands between the camera and the hero is hidden; the roof too when the camera is above it with the hero inside */
  cut() {
    const g = this.g, P = g.player, cam = g.camera; if (!P || !cam) return; const cine = g.cine && g.cine.active, cx = cam.position.x, cz = cam.position.z, px = P.x, pz = P.z;
    const inP = this.inWing(px, pz, 0.6), lc = this.l(cx, cz), camIn = Math.abs(lc.x) < WX && Math.abs(lc.z) < WZ;
    let any = false; for (const s of this.walls) { if (!s.gr || s.broken) continue; let hide = false; { hide = segX(cx, cz, px, pz, s.ax, s.az, s.bx, s.bz) || segDist(cx, cz, s) < 1.2; } s.gr.visible = !hide; if (hide) any = true; }
    const ct = Math.abs(lc.x) < TX && lc.z > WZ && lc.z < TZ; let tw = true; if (!ct) for (const s of this.walls) if (s.tower && segX(cx, cz, px, pz, s.ax, s.az, s.bx, s.bz)) { tw = false; break; } this.tower.visible = tw;
    this.roof.visible = !(inP ? (!camIn || cam.position.y > this.y0 + WH - 0.4) : any) && (this.brokenN || 0) < 3;   /* no roof on walls that are gone */
    this.indoor(inP);   /* the same cut applies in cut-scenes (the chapter outro films the hero wherever it stands) */
  }
  /** fluorescent wards: while the hero is inside, the scene's hemisphere light eases toward a cool white so people and furniture read (no new lights) */
  indoor(on) {
    const W = this.g.world, h = W && W.hemi; if (!h) return; if (!this.hemi0) this.hemi0 = { sky: h.color.clone(), gr: h.groundColor.clone(), i: h.intensity, k: 0, sky1: new THREE.Color(0xdfe9f2), gr1: new THREE.Color(0x8a948e) };
    const o = this.hemi0, k1 = clamp(o.k + (on ? 1 : -1) * 0.04, 0, 1); if (k1 === o.k) return; o.k = k1;
    h.color.copy(o.sky).lerp(o.sky1, k1 * (this.night ? 0.75 : 0.35)); h.groundColor.copy(o.gr).lerp(o.gr1, k1 * (this.night ? 0.7 : 0.3)); h.intensity = this.night ? o.i + (Math.max(o.i, 1.6) - o.i) * k1 /* ---- NIGHT ---- the same ward level as before, whatever the moonlit level outside is */ : o.i * (1 + k1 * 0.1);
  }

  // ------------------------------------------------------------------ sound (synthesised)
  au() { const a = this.g.audio; return a && a.ctx && !a.muted && a.out ? a : null; }
  chime() { const a = this.au(), P = this.g.player; if (!a || !P) return; const d = a.out(P.x, P.z, 0.55, 1); if (!d) return; const t = a.ctx.currentTime; [784, 659, 523].forEach((f, i) => { a.tone(d, t + i * 0.42, 1.3, 'sine', f, f, 0.32, 0.004); a.tone(d, t + i * 0.42, 0.8, 'sine', f * 2, f * 2, 0.06, 0.004); }); }
  beepSfx(x, z, flat) { const a = this.au(); if (!a) return; const d = a.out(x, z, flat ? 0.45 : 0.3, 1); if (!d) return; const t = a.ctx.currentTime; if (flat) a.tone(d, t, 2.6, 'sine', 980, 980, 0.22, 0.01, 0.2); else a.tone(d, t, 0.11, 'sine', 980, 980, 0.26, 0.003); }
  zapSfx(x, z) { const a = this.au(); if (!a) return; const d = a.out(x, z, 0.7, 1); if (!d) return; const t = a.ctx.currentTime; for (let i = 0; i < 6; i++) a.noise(d, t + i * 0.07, 0.05, 'bandpass', 3200 + Math.random() * 2400, 2600, 2, 0.5, 0, 0.001); a.tone(d, t, 0.45, 'square', 62, 58, 0.12, 0.005); }
  sobSfx(x, z) { const a = this.au(); if (!a) return; const d = a.out(x, z, 0.35, 1); if (!d) return; const t = a.ctx.currentTime; for (let i = 0; i < 3; i++) a.noise(d, t + i * 0.32, 0.22, 'bandpass', 900, 600, 3, 0.25, 0, 0.03); }
  say(s, chime) { this.lines.unshift({ s, t: this.t }); this.lines.length = Math.min(this.lines.length, 3); if (chime) this.chime(); else { const pol = this.story.police; if (pol && pol.radioSfx) pol.radioSfx(); } }

  // ------------------------------------------------------------------ alarm
  /** someone saw the monster: they scream; a moment later the PA calls CODE BLACK and everyone reacts */
  alarm(n) {
    if (n && n.st !== 'react' && n.st !== 'flee' && n.st !== 'away' && n.st !== 'hide' && n.st !== 'hidden' && n.st !== 'cower' && n.st !== 'engage') this.react(n, 0);
    if (!this.seen) { this.seen = true; this.alertT = this.t + 1.6; }
  }
  react(n, delay) { if (n.dead || n.fled) return; n.st = 'react'; n.k = -delay; n.path = null; if (delay <= 0.05 && n.e && this.g.audio && this.g.audio.cue) this.g.audio.cue('scream', n.e.x, n.e.z, 0.9); }
  codeBlack() {
    this.alert = true; this.say('PA: CODE BLACK. CODE BLACK. ALL STAFF TO SAFE AREAS.', true);
    for (const n of this.npcs) if (!n.dead && !n.fled && (n.st === 'post' || n.st === 'rounds' || n.st === 'bed' || n.st === 'sit' || n.st === 'patrol' || n.st === 'gurney')) this.react(n, rnd(0.4, 2.8));
    this.callPolice('SECURITY: Code Black at St. Mercy! Something is in the building!');
  }
  callPolice(s) { const pol = this.story.police, P = this.g.player; if (!pol || !P) return; pol.heat = Math.min(3.2, Math.max(pol.heat, 1.4) + 0.4); pol.lk = { x: P.x, z: P.z }; pol.lastSeen = pol.t; pol.dispT = Math.min(pol.dispT, 4); pol.say(s); }
  /** what a reacting person does next */
  decide(n) {
    const P = this.g.player, inside = this.inWing(n.e.x, n.e.z, 0.3);
    if (n.role === 'guard') { if (P.R < 2.4) { n.st = 'engage'; n.zapT = 0.8; } else this.flee(n); return; }
    if (n.lie && Math.random() < 0.55) { n.st = 'cower'; return; }
    if (inside && n.role !== 'guard' && Math.random() < (n.role === 'patient' ? 0.25 : 0.35)) { this.hide(n); return; }
    this.flee(n);
  }
  hide(n) {
    const P = this.g.player, room = this.roomOf(n.e.x, n.e.z); if (!room) return this.flee(n); let best = null, bd = -1;
    for (const [x, z] of HIDE[room]) { const p = this.w(x, z), d = Math.hypot(p.x - P.x, p.z - P.z) + Math.random() * 3; if (d > bd) { bd = d; best = p; } }
    this.unLie(n); n.st = 'hide'; n.goal = best;
  }
  unLie(n) { if (n.lie) { n.lie = false; n.y0 = this.y0 + 0.1; n.e.y = n.y0; } }
  /** a route out: through the rooms (doors) to the exit furthest from the monster, then away down the street */
  flee(n) {
    const P = this.g.player; this.unLie(n); let room = this.roomOf(n.e.x, n.e.z), path = [];
    if (room) {
      const prev = new Map([[room, null]]), q = [room]; for (let i = 0; i < q.length; i++) for (const d of DOORS) { const o = d.a === q[i] ? d.b : d.b === q[i] ? d.a : null; if (!o || prev.has(o + (o === 'out' ? ':' + DOORS.indexOf(d) : ''))) continue; if (o === 'out') { prev.set('out:' + DOORS.indexOf(d), { r: q[i], d }); continue; } prev.set(o, { r: q[i], d }); q.push(o); }
      let best = null, bs = -1e9; for (const [key, v] of prev) { if (!key.startsWith('out:')) continue; const dw = this.w(v.d.x, v.d.z); let len = 0, r = v.r; while (prev.get(r)) { len++; r = prev.get(r).r; } const sc = Math.hypot(dw.x - P.x, dw.z - P.z) - len * 6 - Math.hypot(dw.x - n.e.x, dw.z - n.e.z) * 0.25; if (sc > bs) { bs = sc; best = key; } }
      if (best) { const ch = []; let key = best; while (prev.get(key)) { const v = prev.get(key); ch.unshift({ d: v.d, from: v.r }); key = v.r; } for (const { d, from } of ch) { const rr = ROOMS[from], cxr = (rr[0] + rr[2]) / 2, czr = (rr[1] + rr[3]) / 2, s = d.ax === 'x' ? Math.sign(cxr - d.x) : Math.sign(czr - d.z), o = (dx, dz) => this.w(d.x + dx, d.z + dz); if (d.ax === 'x') path.push(o(s * 1.6, 0), o(-s * 2.4, 0)); else path.push(o(0, s * 1.6), o(0, -s * 2.4)); } n.exitD = ch.length ? ch[ch.length - 1].d : null; }
    }
    /* then out to the street in front of the exit, along it to the corner away from the monster, and one block further (the streets are clear of buildings) */
    const ex = path.length ? path[path.length - 1] : { x: n.e.x, z: n.e.z }, d = room ? n.exitD : null, lp = this.l(ex.x, ex.z); let cs;
    if (d) { if (d.ax === 'z') { path.push(this.w(lp.x, -40)); cs = [[-40, -40], [40, -40]]; } else { path.push(this.w(40, lp.z)); cs = [[40, -40], [40, 40]]; } } else cs = [[-40, -40], [40, -40], [-40, 40], [40, 40]];
    let bc = null, bs = -1e9; for (const [x, z] of cs) { const c = this.w(x, z), sc = Math.hypot(c.x - P.x, c.z - P.z) - 0.7 * Math.hypot(c.x - ex.x, c.z - ex.z); if (sc > bs) { bs = sc; bc = c; } }
    const N = this.drv.nearestNode(bc.x, bc.z); if (N && Math.hypot(N.x - bc.x, N.z - bc.z) < 12) { path.push({ x: N.x, z: N.z }); let nx = null, nd = -1; for (const M of N.adj) { const dd = Math.hypot(M.x - P.x, M.z - P.z) + Math.hypot(M.x - this.cx, M.z - this.cz); if (dd > nd) { nd = dd; nx = M; } } path.push(nx ? { x: nx.x, z: nx.z, far: true } : { x: N.x + (N.x - this.cx) * 0.8, z: N.z + (N.z - this.cz) * 0.8, far: true }); }
    else path.push({ x: bc.x + (bc.x - this.cx) * 0.8, z: bc.z + (bc.z - this.cz) * 0.8, far: true });
    n.st = 'flee'; n.path = path; n.pi = 0;
  }

  // ------------------------------------------------------------------ per person
  place(n, x, z, yaw) { const e = n.e, g = this.g; if (!e || !e.alive || e.abs) return; e.x = x; e.z = z; e.y = n.lie ? n.y0 : (this.inWing(x, z, 0.5) ? this.y0 + 0.1 : g.ents.groundY(x, z)); if (yaw !== undefined) e.yaw = yaw; g.ents.hashMove(e); g.ents.write(e); }
  /** walks toward (tx, tz) at v m/s, sliding along walls; returns the distance left */
  walk(n, tx, tz, v, dt) {
    const e = n.e, D = Math.hypot(tx - e.x, tz - e.z), want = Math.atan2(tx - e.x, tz - e.z); e.yaw += clamp(angD(e.yaw, want), -8 * dt, 8 * dt);
    const step = Math.abs(angD(e.yaw, want)) < 1.2 ? Math.min(v * dt, D) : v * dt * 0.25, p = { x: e.x + Math.sin(e.yaw) * step, z: e.z + Math.cos(e.yaw) * step }; this.collide(p, 0.3);
    this.place(n, p.x, p.z); n.h.spd = step / Math.max(dt, 1e-4);
    if (Math.hypot(e.x - n.lx, e.z - n.lz) > 0.5) { n.lx = e.x; n.lz = e.z; n.stuckT = 0; } else if (D > 1) { n.stuckT += dt; if (n.stuckT > 2) { n.stuckT = 0; e.yaw += rnd(-1.5, 1.5); } }
    return D;
  }
  sees(n) {
    const P = this.g.player, e = n.e; if (!P || !P.alive) return false; const dx = P.x - e.x, dz = P.z - e.z, d = Math.hypot(dx, dz); n.dist = d;
    const rng = (this.night && !this.inWing(e.x, e.z) ? 18 : 24) * (0.8 + 0.25 * P.R) * (n.role === 'guard' && this.night ? 1.25 : 1); if (d > rng) return false;
    if (!this.alert && n.st !== 'engage' && d > 4 + P.R && Math.abs(angD(e.yaw + (n.h.torso.rotation.y || 0) + (n.h.head.rotation.y || 0), Math.atan2(dx, dz))) > 1.2) return false;   /* calm people notice what is in front of them (or right next to them) */
    if (this.blocked(e.x, e.z, P.x, P.z)) return false; return true;
  }
  tickNpc(n, dt) {
    const g = this.g, P = g.player, h = n.h, e = n.e; n.k += dt; if (!e || n.dead) return;
    if (e.abs || !e.alive) { n.dead = true; return; }
    if (n.st === 'crew' || n.st === 'carried' || n.st === 'car') { if (n.st !== 'car') { n.lookT -= dt; if (n.lookT <= 0) { n.lookT = 0.3; if (this.sees(n) && n.dist < 22) this.alarm(null); } } poseHuman(h, dt); return; }
    n.lookT -= dt; if (n.lookT <= 0) { n.lookT = 0.25 + Math.random() * 0.1; n.vis = this.sees(n); if (n.vis && (n.st === 'post' || n.st === 'rounds' || n.st === 'bed' || n.st === 'sit' || n.st === 'patrol' || n.st === 'gurney')) { this.alarm(n); if (n.role === 'guard') this.callPolice('SECURITY: I have eyes on it! Requesting backup at St. Mercy!'); } }
    const d = P ? Math.hypot(P.x - e.x, P.z - e.z) : 1e9, toP = P ? Math.atan2(P.x - e.x, P.z - e.z) : 0; h.look = 0; h.torchOn = this.night && n.role === 'guard';
    switch (n.st) {
      case 'post': h.mode = 'idle'; h.spd = 0; h.look = Math.sin(this.t * 0.4 + n.h.ph) * 0.5; break;
      case 'sit': h.mode = 'sit'; h.spd = 0; break;
      case 'bed': case 'gurney': h.mode = 'down'; h.spd = 0; break;
      case 'rounds': case 'patrol': {
        const T = n.pts[n.pi % n.pts.length]; if (n.wait > 0) { n.wait -= dt; h.mode = 'idle'; h.spd = 0; h.look = Math.sin(this.t * 0.7) * 0.6; break; }
        const left = this.walk(n, T.x, T.z, n.st === 'patrol' ? 1.3 : 1.1, dt); h.mode = 'walk'; if (left < 0.6) { n.pi++; n.wait = n.st === 'patrol' ? rnd(0.5, 2) : rnd(2, 5); } break; }
      case 'react': h.spd = 0; if (n.lie) { h.mode = 'down'; } else { h.mode = 'cower'; e.yaw += clamp(angD(e.yaw, toP), -5 * dt, 5 * dt); this.place(n, e.x, e.z); } if (n.k > 0.7) this.decide(n); else if (n.k > -0.05 && n.k - dt <= -0.05 && g.audio && g.audio.cue && Math.random() < 0.6) g.audio.cue('scream', e.x, e.z, 0.8); break;
      case 'cower': h.mode = 'down'; h.spd = 0; if (n.lie) { const s = Math.sin(this.t * 31 + n.h.ph) * 0.03; h.root.rotation.z = s; } if (d < 3 + P.R && n.k > 2 && Math.random() < 0.01) { this.flee(n); } break;
      case 'hide': { const left = this.walk(n, n.goal.x, n.goal.z, n.spd, dt); h.mode = 'run'; if (left < 0.7) { n.st = 'hidden'; n.k = 0; } break; }
      case 'hidden': h.mode = 'cower'; h.spd = 0; e.yaw += clamp(angD(e.yaw, toP), -3 * dt, 3 * dt); this.place(n, e.x, e.z); if (n.vis && d < 5 + 1.5 * P.R && n.k > 1.5) this.flee(n); break;
      case 'flee': case 'away': {
        if (!n.path || n.pi >= n.path.length) { n.st = 'away'; h.mode = 'idle'; h.spd = 0; if (d > 75 && !this.inWing(e.x, e.z, 8)) this.gone(n); else if (d < 14) this.flee(n); break; }
        const T = n.path[n.pi], v = n.role === 'patient' ? (n.k < 3 ? 1.2 : 1.7) : n.spd * (d < 8 + P.R ? 1.1 : 1); const left = this.walk(n, T.x, T.z, v, dt); h.mode = v > 2 ? 'run' : 'walk';
        if (left < (T.far ? 3 : 0.8)) n.pi++; if (T.far && d > 70 && !this.inWing(e.x, e.z, 10)) this.gone(n); break; }
      case 'engage': {
        if (P.R >= 2.4 || !n.vis && n.k > 6) { this.flee(n); break; } if (n.vis) n.k = 0;
        if (d > 6.5 + P.R * 0.6) { this.walk(n, P.x, P.z, 3.2, dt); h.mode = 'run'; }
        else { e.yaw += clamp(angD(e.yaw, toP), -6 * dt, 6 * dt); this.place(n, e.x, e.z); h.mode = 'aim'; h.spd = 0; n.zapT -= dt; if (n.zapT <= 0 && n.vis && Math.abs(angD(e.yaw, toP)) < 0.3) { n.zapT = 1.2 + Math.random() * 0.6; this.zap(n); } }
        if ((n.sayT -= dt) <= 0) { n.sayT = 10 + Math.random() * 5; this.callPolice(Math.random() < 0.5 ? 'SECURITY: Taser is not stopping it!' : 'SECURITY: It is in the hospital! Send everyone!'); }
        this.setMark(n, true); break; }
    }
    if (n.st !== 'engage' && n.role === 'guard') this.setMark(n, false);
    if (h.mode !== 'run' && h.mode !== 'walk') h.spd = 0; poseHuman(h, dt);
  }
  gone(n) { n.fled = true; if (n.e && n.e.alive) { n.e.cg = null; this.g.ents.remove(n.e); } if (n.h.root.parent) n.h.root.parent.remove(n.h.root); n.dead = true; this.fledN++; }
  zap(n) {
    const g = this.g, P = g.player, e = n.e; n.h.recoil = 1; n.h.root.updateMatrixWorld(true); n.h.elbowR.updateWorldMatrix(true, false); const a = _v.set(0, -0.3, 0.05).applyMatrix4(n.h.elbowR.matrixWorld).clone();
    const hit = Math.random() < 0.7, b = new THREE.Vector3(P.x + (hit ? 0 : rnd(-1.5, 1.5)), P.y + Math.min(1.4 * P.R, 1.2 + 0.5 * P.R), P.z + (hit ? 0 : rnd(-1.5, 1.5)));
    let z = this.zaps.find((q) => !q.visible); if (!z) { z = new THREE.Mesh(new THREE.BoxGeometry(0.04, 0.04, 1), this.zapMat); this.root.add(z); this.zaps.push(z); } z.position.copy(a).lerp(b, 0.5); z.lookAt(b); z.scale.set(1, 1, a.distanceTo(b)); z.visible = true; z.userData.life = 0.35;
    this.zapSfx(e.x, e.z); g.fx.flash(a.x, a.y, a.z, 0.6, 0xbfe6ff);
    if (hit) { if (P.hurt(null, P.massTarget * 0.005, 'shot', P.x - e.x, P.z - e.z, 0.018) > 0) { g.fx.sparks(b.x, b.y, b.z, 0.6, 8, 0xbfe6ff); if (P.isPlayer) g.fx.addShake(0.15); } }
  }

  // ------------------------------------------------------------------ ambulances
  bayCorner() {
    const drv = this.drv, A = this.w(40, -40), B = this.w(40, 40), nA = drv.nearestNode(A.x, A.z), nB = drv.nearestNode(B.x, B.z); if (!nA || !nB) return null;
    for (const [N, O] of [[nA, nB], [nB, nA]]) { const ux = O.x - N.x, uz = O.z - N.z, rx = -uz, rz = ux; if (rx * (this.cx - N.x) + rz * (this.cz - N.z) > 0) return N; }
    return nA;
  }
  dispatchAmb(near) {
    const g = this.g, drv = this.drv, ns = drv.nodes(), N = this.bayCorner(); if (!N || !ns.length) return false; const hz = this.l(N.x, N.z).z < 0 ? 1 : -1, T = this.w(34, -9 - hz * 3.2);   /* stop at the kerb just short of the bay, then pull in */
    let start = null; for (let i = 0; i < 60; i++) { const n = ns[(Math.random() * ns.length) | 0], d = Math.hypot(n.x - N.x, n.z - N.z), dp = Math.hypot(n.x - g.player.x, n.z - g.player.z); if (d > (near ? 70 : 160) && d < (near ? 170 : 380) && dp > 90 && n.adj.length) { start = n; break; } }
    if (!start) return false; const path = drv.bfs(start, N); if (!path || path.length < 2) return false; const wps = drv.waypoints(path, T.x, T.z); if (wps.length < 2) return false;
    const m = buildCar('ambulance'), w0 = wps[0], w1 = wps[1]; const c = { m, x: w0.x, z: w0.z, y: g.ents.groundY(w0.x, w0.z), yaw: Math.atan2(w1.x - w0.x, w1.z - w0.z), spd: 11, steer: 0, wps, pi: 1, st: 'drive', lights: true, blockT: 0, ov: 0, k: 0, vmax: 15, sirT: 0, id: this.ambN++, crew: [], hz };
    this.root.add(m.root); this.ambs.push(c); const lab = 'MEDIC ' + (7 + c.id * 3); this.say(`${lab}: Inbound to St. Mercy with one patient, ETA two minutes.`); return true;
  }
  /** a medic gets out of the cab on side s (crouched, then steps out) */
  crewOut(c, s) {
    const n = new Npc(this, 'medic', 'medic', 'medic', 70 + c.id * 13 + (s > 0 ? 1 : 0)); n.st = 'crew'; n.side = s; const p = this.drv.local(c, s * c.m.seatX, c.m.seatZ), e = this.g.ents.add('medic', p.x, this.g.ents.groundY(p.x, p.z), p.z, { yaw: c.yaw + s * Math.PI / 2 }); if (!e) return null;
    e.cg = n.h.root; e.cg0 = { s: e.s, yaw: 0 }; e.sx = e.sy = e.sz = 1; n.h.root.userData.end = () => { n.dead = true; }; this.root.add(n.h.root); n.e = e; n.y0 = this.y0; this.g.ents.write(e); this.npcs.push(n); n.h.mode = 'crouch'; c.crew.push(n); return n;
  }
  tickAmb(c, dt) {
    const g = this.g, drv = this.drv; c.k += dt; const t = c.k, live = c.crew.filter((n) => !n.dead && !n.fled && n.st === 'crew');
    if (c.st === 'drive') { if (drv.driveCar(c, dt)) { c.st = 'pull'; c.k = 0; const p = this.l(c.x, c.z); c.p0 = p; } }
    else if (c.st === 'pull') {   /* an S-curve off the street into the painted bay box, slowing to a stop */
      const D = 2.6, u = clamp(t / D, 0, 1), e = u * u * (3 - 2 * u), p0 = c.p0, hz = c.hz, p3 = { x: 29.6, z: -9 + hz * 0.6 }, k1 = 2.2, b = (a0, a1, a2, a3) => (1 - e) ** 3 * a0 + 3 * (1 - e) ** 2 * e * a1 + 3 * (1 - e) * e * e * a2 + e ** 3 * a3;
      const lx = b(p0.x, p0.x, p3.x, p3.x), lz = b(p0.z, p0.z + hz * k1, p3.z - hz * k1, p3.z), W = this.w(lx, lz), dx = W.x - c.x, dz = W.z - c.z, dd = Math.hypot(dx, dz);
      if (dd > 1e-3) { c.yaw = Math.atan2(dx, dz); c.steer = clamp((p3.x - lx) * 0.1 * hz * this.sx, -0.5, 0.5) * (u < 0.5 ? 1 : -1); } c.spd = dd / Math.max(dt, 1e-3); c.x = W.x; c.z = W.z; c.y = g.ents.groundY(W.x, W.z);
      if (u >= 1) { c.yaw = this.wyaw(hz > 0 ? 0 : Math.PI); c.spd = 0; c.steer = 0; c.st = 'unload'; c.k = 0; c.lights = true; }
    }
    else if (c.st === 'unload') {
      c.spd = 0; const L = c.m.L;
      if (t > 0.3 && !c.out) { c.out = true; for (const d of c.m.doors) d.userData.want = 1; this.doorSfx(c.x, c.z, false); this.crewOut(c, -1); this.crewOut(c, 1); }
      for (const n of live) { const u = clamp((t - 0.3) / 1.1, 0, 1); if (u < 1) { const p = drv.local(c, n.side * (c.m.seatX + (c.m.W / 2 + 0.7 - c.m.seatX) * u), c.m.seatZ); this.place(n, p.x, p.z, c.yaw + n.side * Math.PI / 2); n.h.mode = u < 0.45 ? 'crouch' : 'walk'; n.h.spd = 1; } }
      if (t > 1.5 && !c.shut) { c.shut = true; for (const d of c.m.doors) d.userData.want = 0; this.doorSfx(c.x, c.z, true); }
      if (t > 1.5 && t < 3.6) for (const n of live) { const p = drv.local(c, n.side * 0.75, -L / 2 - 0.7); this.walk(n, p.x, p.z, 1.6, dt); n.h.mode = 'walk'; }
      if (t > 3.6 && !c.rearOpen) { c.rearOpen = true; for (const d of c.m.rear) d.userData.want = 1; this.doorSfx(c.x, c.z, false); for (const n of live) { n.h.mode = 'idle'; n.h.spd = 0; this.place(n, n.e.x, n.e.z, c.yaw + Math.PI); } }
      if (t > 4.4 && !c.str) { const m = new THREE.Mesh(stretcherGeo(), npcMat()); m.castShadow = true; this.root.add(m); c.str = { m, s: 0 }; const pt = new Npc(this, 'patient', 'patient', 'patient', 90 + c.id * 7, { lie: true }); pt.st = 'carried'; const p = drv.local(c, 0, -L / 2 + 1.2), e = g.ents.add('patient', p.x, this.y0 + 0.72, p.z, { yaw: c.yaw }); if (e) { e.cg = pt.h.root; e.cg0 = { s: e.s, yaw: 0 }; e.sx = e.sy = e.sz = 1; pt.h.root.userData.end = () => { pt.dead = true; }; this.root.add(pt.h.root); pt.e = e; pt.y0 = this.y0 + 0.72; pt.h.mode = 'down'; for (let i = 0; i < 30; i++) poseHuman(pt.h, 0.1); this.npcs.push(pt); c.pat = pt; } }
      if (c.str && t <= 5.8) { const u = clamp((t - 4.4) / 1.3, 0, 1), p = drv.local(c, 0, -L / 2 + 1.2 - 2.6 * u); this.strAt(c, p.x, p.z, c.yaw); }
      if (t > 5.8 && c.str) { const P0 = drv.local(c, 0, -L / 2 - 1.4); c.route = [P0, this.w(30.5, -9), this.w(27.5, -9), this.w(23, -9), this.w(...[[19, -6.5], [14, -6], [22.5, -4]][c.id % 3])]; c.ri = 1; c.sx0 = P0.x; c.sz0 = P0.z; c.st = 'carry'; c.k = 0; }
    } else if (c.st === 'carry') {
      const T = c.route[c.ri]; if (T) { const dx = T.x - c.sx0, dz = T.z - c.sz0, D = Math.hypot(dx, dz), st = Math.min(D, 1.35 * dt); if (D < 0.05) c.ri++; else { c.sx0 += dx / D * st; c.sz0 += dz / D * st; c.syaw = Math.atan2(dx, dz); } }
      const yaw = c.syaw ?? c.yaw; this.strAt(c, c.sx0, c.sz0, yaw);
      live.forEach((n, i) => { const s = i === 0 ? 1 : -1, x = c.sx0 + Math.sin(yaw) * 1.45 * s, z = c.sz0 + Math.cos(yaw) * 1.45 * s; const was = { x: n.e.x, z: n.e.z }; this.place(n, x, z, yaw); n.h.mode = 'walk'; n.h.spd = Math.hypot(x - was.x, z - was.z) / Math.max(dt, 1e-3); });
      if (c.ri >= c.route.length) { c.st = 'back'; c.k = 0; if (c.pat && !c.pat.dead) { c.pat.st = 'gurney'; c.pat.room = 'er'; } c.done = true; this.say('NURSE: New arrival in Emergency, bay three.'); }
    } else if (c.st === 'back') {
      let all = true; for (const n of live) { const p = drv.local(c, n.side * (c.m.W / 2 + 0.7), c.m.seatZ), left = this.walk(n, p.x, p.z, 2.1, dt); n.h.mode = 'walk'; if (left > 0.5) all = false; else { n.h.mode = 'crouch'; n.inCab = true; } }
      if (all || c.k > 25) { for (const n of live) { n.e.cg = null; g.ents.remove(n.e); if (n.h.root.parent) n.h.root.parent.remove(n.h.root); n.dead = true; n.st = 'car'; } for (const d of c.m.rear) d.userData.want = 0; this.doorSfx(c.x, c.z, true); c.st = 'leave'; c.k = 0; this.leaveAmb(c); }
    } else if (c.st === 'leave') { drv.driveCar(c, dt); if (c.pi >= c.wps.length || Math.hypot(c.x - g.player.x, c.z - g.player.z) > 300) c.st = 'gone'; }
    else if (c.st === 'abandoned') { c.spd = 0; }
    /* Code Black: the crew drops everything and runs */
    if (this.alert && (c.st === 'pull' || c.st === 'unload' || c.st === 'carry' || c.st === 'back')) { for (const n of live) this.react(n, rnd(0, 0.6)); if (c.pat && !c.pat.dead && c.pat.st === 'carried') { c.pat.st = 'cower'; c.pat.lie = true; } c.st = 'abandoned'; }
    if (this.alert && c.st === 'drive' && !c.turned) { c.turned = true; this.leaveAmb(c); c.st = 'leave'; c.lights = false; }
    if (c.st === 'drive' && c.lights) { c.sirT -= dt; if (c.sirT <= 0) { c.sirT = 7.5; const a = g.audio; if (a && a.sample && a.smp && a.smp.ambulance) a.sample('ambulance', c.x, c.z, 0.85, 1, Math.random() * 6, 7.6, 120); else if (a) a.play('siren', c.x, c.z, 0.7, 1); } }
    c.m.root.position.set(c.x, c.y, c.z); c.m.root.rotation.y = c.yaw; poseCar(c.m, dt, c.spd, c.steer, c.lights, this.t + c.id * 0.41);
  }
  strAt(c, x, z, yaw) { const m = c.str.m; m.position.set(x, this.inWing(x, z, 0.5) ? this.y0 + 0.1 : this.g.ents.groundY(x, z), z); m.rotation.y = yaw; const p = c.pat; if (p && !p.dead && p.st === 'carried') { p.y0 = m.position.y + 0.74; p.lie = true; this.place(p, x - Math.sin(yaw) * 0.15, z - Math.cos(yaw) * 0.15, yaw + Math.PI); } }
  leaveAmb(c) { const drv = this.drv, ns = drv.nodes(); let far = null; for (let i = 0; i < 40; i++) { const n = ns[(Math.random() * ns.length) | 0]; if (Math.hypot(n.x - c.x, n.z - c.z) > 260) { far = n; break; } } const path = far && drv.bfs(drv.nearestNode(c.x, c.z), far); c.wps = path ? drv.waypoints(path) : []; c.pi = 0; c.lights = false; c.vmax = 12; }
  doorSfx(x, z, close) { const pol = this.story.police; if (pol && pol.doorSfx) pol.doorSfx(x, z, close); }

  // ------------------------------------------------------------------ the chapter
  /** an eaten entity (Story.onEat) */
  onEat(e) {
    const n = this.npcs.find((q) => q.e === e); const P = this.g.player; if (!n) return; const inside = this.inWing(e.x, e.z, 1.2), lp = this.l(e.x, e.z);
    if (Math.abs(lp.x) < 34 && Math.abs(lp.z) < 34) { if (n.role === 'patient') this.eaten.pats++; else this.eaten.staff++; }   /* inside or on the hospital grounds */
    if (n.monitor && !n.monitor.flat) this.flats.push(n.monitor);
    if (inside) for (const o of this.npcs) if (o !== n && !o.dead && o.e && Math.hypot(o.e.x - e.x, o.e.z - e.z) < 14 && !this.blocked(o.e.x, o.e.z, e.x, e.z)) this.alarm(o);
    if (n.role === 'guard') this.callPolice('DISPATCH: We lost contact with St. Mercy security. All units respond!');
    this.checkToasts(); if (P && !this.seen) this.alarm(null);
  }
  checkToasts() { for (const gl of this.story.ch.goals) if (gl.fn && !gl.R && !this.toasted[gl.id] && gl.id !== 'shake') { const s = this.story.goalState(gl); if (s.ok) { this.toasted[gl.id] = true; this.story.toast(gl); } } }
  inside() { let n = 0; for (const q of this.npcs) if (!q.dead && !q.fled && q.e && q.e.alive && !q.e.abs && q.st !== 'car' && this.inWing(q.e.x, q.e.z, 0.5)) n++; return n; }
  /** still upstairs in the tower */
  above() { return this.up * GROUP.length + this.pend.length; }
  /** the floors above come down the stairs into the wing: one person every 0.6 s, a group every 24 s (later when the wing is still full) */
  upstairs(dt) {
    if (!this.alert) return;
    if (this.pend.length) {
      if ((this.pendT -= dt) > 0) return; this.pendT = 0.6; const look = this.pend.shift(), [x, z] = STAIRS[this.stair]; const n = this.person(look === 'patient' ? 'patient' : 'staff', look, x + rnd(-1, 1), z, Math.PI, { st: 'react' });
      if (n.e) { n.home = { x: n.e.x, z: n.e.z, yaw: n.e.yaw }; n.room = this.roomOf(n.e.x, n.e.z); this.decide(n); } return;
    }
    if (this.up <= 0 || (this.upT -= dt) > 0 || this.inside() > 14) return; this.stair ^= 1; this.pend = GROUP.slice(); this.pendT = 0; this.upT = 24; this.say(`PA: Floor ${this.up + 1}, use the stairs. ${['Do not run.', 'Do not look down.', 'Bring your own shoes.', 'The lift is closed.', 'Yes, those stairs.'][this.up - 1]}`, true); this.up--;
  }
  /** objective markers: who a goal is about (staff, patients, anyone still inside); before the alarm, the building itself */
  marks(id) {
    const out = []; for (const q of this.npcs) { const e = q.e; if (q.dead || q.fled || !e || !e.alive || e.abs || q.st === 'car') continue; const pat = q.role === 'patient'; if (id === 'staff' ? pat : id === 'pats' ? !pat : !this.inWing(e.x, e.z, 0.5)) continue; out.push({ e, x: e.x, y: e.y, z: e.z, h: 1.9 }); }
    if (!out.length && id === 'empty' && !this.seen) { const p = this.w(0, 0); out.push({ x: p.x, y: this.y0, z: p.z, h: 14, label: 'ST. MERCY', near: 30 }); }
    if (!out.length && this.seen && this.above()) { const [x, z] = STAIRS[this.pend.length ? this.stair : this.stair ^ 1], p = this.w(x, z); out.push({ x: p.x, y: this.y0, z: p.z, h: 5, label: 'STAIRS', near: 6 }); }   /* the next group comes out here */
    return out;
  }
  goal(id) {
    const F = this.floors, ns = 5 + F, np = 4 + F; if (id === 'staff') return { ok: this.eaten.staff >= ns, txt: `${Math.min(ns, this.eaten.staff)}/${ns}` };
    if (id === 'pats') return { ok: this.eaten.pats >= np, txt: `${Math.min(np, this.eaten.pats)}/${np}` };
    if (id === 'empty') { const n = this.inside() + this.above(); return { ok: this.seen && n === 0, txt: n ? `${n} inside` : 'empty' }; }
    return { ok: false, txt: '' };
  }
  tick(dt) {
    const g = this.g, P = g.player; if (!P) return; this.t += dt;
    if (!this.alert && this.seen && this.t >= this.alertT) this.codeBlack();
    if (this.floors) this.upstairs(dt); for (const n of this.npcs) this.tickNpc(n, dt);
    if (this.npcs.length > 40 || (this.t | 0) % 5 === 0) this.npcs = this.npcs.filter((n) => !n.dead || (n.e && n.e.abs));
    // ambulances: one at a time until Code Black
    if (!this.alert) { this.ambT -= dt; if (this.ambT <= 0 && !this.ambs.some((c) => c.st !== 'gone' && c.st !== 'leave') && this.ambN < 4) { this.ambT = this.dispatchAmb(this.ambN === 0) ? rnd(45, 60) : 5; } }
    for (const c of this.ambs) this.tickAmb(c, dt);
    for (let i = this.ambs.length - 1; i >= 0; i--) { const c = this.ambs[i]; if (c.st === 'gone') { this.root.remove(c.m.root); this.ambs.splice(i, 1); } }
    for (const z of this.zaps) if (z.visible && (z.userData.life -= dt) <= 0) z.visible = false; else if (z.visible) z.scale.x = z.scale.y = 0.6 + Math.random() * 1.4;
    // heart monitors: the two nearest beep (faster once the patient is afraid); a monitor whose patient was eaten flatlines
    for (const m of this.flats) { if (m.flat) continue; m.flat = true; m.s.material = this.scrFlat; if (Math.hypot(m.x - P.x, m.z - P.z) < 45) this.beepSfx(m.x, m.z, true); } this.flats.length = 0;
    const near = this.mons.filter((m) => !m.flat && m.pat && !m.pat.dead && Math.hypot(m.x - P.x, m.z - P.z) < 32).sort((a, b) => Math.hypot(a.x - P.x, a.z - P.z) - Math.hypot(b.x - P.x, b.z - P.z)).slice(0, 2);
    for (const m of near) { const bpm = m.pat.st === 'bed' || m.pat.st === 'gurney' ? 72 : 132; m.beatT -= dt * bpm / 60; if (m.beatT <= 0) { m.beatT += 1; this.beepSfx(m.x, m.z, false); } m.s.scale.y = m.beatT > 0.85 ? 1.15 : 1; }
    // the PA: chatter while calm; hidden people sob now and then
    this.paT -= dt; if (this.paT <= 0) { this.paT = rnd(28, 40); if (!this.alert) this.say(PA_CALM[(Math.random() * PA_CALM.length) | 0], true); else { const hid = this.npcs.filter((n) => !n.dead && (n.st === 'hidden' || n.st === 'cower') && this.inWing(n.x, n.z)); if (hid.length) { const n = hid[(Math.random() * hid.length) | 0]; this.sobSfx(n.x, n.z); this.paT = rnd(6, 10); } } }
    this.cut(); this.checkToasts();
  }
  /** the story panel: people still inside, the PA line */
  hud() {
    const up = this.above(), n = this.inside() + up, r = this.lines[0];
    return `<div class="g" style="margin-top:7px"><i style="color:#d8262a">✚</i><span style="font-weight:800;letter-spacing:.06em;color:${this.alert ? '#b0203a' : '#2f6fc0'}">${this.alert ? 'CODE BLACK' : 'ST. MERCY'}</span><b>${n} inside</b></div>` + (up && this.alert ? `<div style="font:700 11px/1.4 system-ui,sans-serif;opacity:.85">${up} of them still upstairs</div>` : '') + (r && this.t - r.t < 9 ? `<div style="margin-top:6px;font:600 11px/1.3 system-ui,sans-serif;opacity:.8">📢 ${r.s}</div>` : '');
  }
  /** Story.outro: the closing shot walks the hero off along `dir` (unit, world) for about `len` metres. Returns { dir, spot, side }: `dir` turned just far enough that the walk
      meets no wall (the hospital's for certain, the town's where a clear way exists); `spot`, only when the hero stands indoors or in a doorway, is the middle of the street outside
      the front doors (or outside the ambulance bay, when that is the way it is heading) where the scene cuts to before the walk; `side` (1 / -1) is the side of the walk away from the hospital. */
  wayOut(dir, len = 44) {
    const g = this.g, P = g.player, C = g.city; if (!P || !dir) return null; const r = 0.5 * P.R + 0.6; let x = P.x, z = P.z, spot = null;
    if (this.inWing(x, z, 0.5 * P.R + 0.3)) {
      const lx = this.sx * (dir[0] * this.co - dir[1] * this.si), lz = dir[0] * this.si + dir[1] * this.co, ns = (C && C.nodeList) || [], has = (p) => ns.some((n) => (n.x - p.x) ** 2 + (n.z - p.z) ** 2 < 25);
      spot = lx > 0.3 - lz && has(this.w(40, -40)) && has(this.w(40, 40)) ? this.w(40, -9) : this.w(0, -40); x = spot.x; z = spot.z;
    }
    /* a direction is refused when the walk would come within the hero's girth of a wall (door lintels count: no walking back in) and nearer to it than where it starts */
    const walls = (dx, dz) => { for (const s of this.walls) { const d0 = segDist(x, z, s); for (let t = 1; t <= len; t++) { const d = segDist(x + dx * t, z + dz * t, s); if (d < r && d < d0 - 0.05) return false; } } return true; };
    const town = (dx, dz) => { if (!C || !C.rayBlocked) return true; const y = this.y0 + 1.5; try { for (const o of [0, r, -r]) { const ax = x - dz * o, az = z + dx * o; if (C.rayBlocked(ax, y, az, ax + dx * len, y, az + dz * len)) return false; } } catch (e) { /* no sight test: the walls alone decide */ } return true; };
    /* tried in order of how far they turn from the way asked for: every 15 degrees, and the four street directions */
    const a0 = Math.atan2(dir[0], dir[1]), cand = []; for (let k = -11; k <= 12; k++) cand.push(k * Math.PI / 12); for (let k = 0; k < 4; k++) cand.push(angD(a0, this.th + k * Math.PI / 2)); cand.sort((a, b) => Math.abs(a) - Math.abs(b));
    let best = null, ok = null; for (const a of cand) { const dx = Math.sin(a0 + a), dz = Math.cos(a0 + a); if (!walls(dx, dz)) continue; if (!ok) ok = [dx, dz]; if (Math.abs(a) <= 1.6 && town(dx, dz)) { best = [dx, dz]; break; } }
    const d = best || ok || dir; return { dir: d, spot, side: (x - this.cx) * d[1] - (z - this.cz) * d[0] < 0 ? -1 : 1 };
  }
  /** Story.card: an establishing shot of the hospital before the hero's card */
  cardShots() {
    const f = this.w(0, -70), f2 = this.w(-14, -58), c = this.w(0, 6), y = this.y0;
    return [{ dur: 4.2, ease: 'sine', occlude: false, cam: { from: { at: [f.x, y + 9, f.z], off: [0, 0, 0], world: true, R: 1, look: [c.x, y + 15, c.z], fov: 44 }, to: { at: [f2.x, y + 7, f2.z], off: [0, 0, 0], world: true, R: 1, look: [c.x, y + 12, c.z], fov: 40 } },
      on: [{ t: 0.3, do: 'caption', text: 'ST. MERCY GENERAL · 2:10 AM', dur: 3.4 }] }];
  }
  /** compile the new programs now (sign texture, glow, screens, the zap) so nothing stalls mid-game */
  warm() {
    const g = this.g; if (!g.renderer || !g.camera) return; const tmp = new THREE.Group(), z = new THREE.Mesh(new THREE.BoxGeometry(0.04, 0.04, 1), this.zapMat), s = this.markMat ? new THREE.Sprite(this.markMat) : null, c = buildCar('ambulance'), st = new THREE.Mesh(stretcherGeo(), npcMat());
    tmp.add(z, c.root, st); if (s) tmp.add(s); tmp.position.set(g.camera.position.x, -500, g.camera.position.z); g.scene.add(tmp); { const r = g.renderer, prev = r.getRenderTarget(); try { if (g.composer && g.composer.readBuffer) r.setRenderTarget(g.composer.readBuffer); r.compile(g.scene, g.camera); } catch (e) { /* best effort */ } finally { r.setRenderTarget(prev); } } g.scene.remove(tmp);
  }
  dispose() {
    this.unhook(); const E = this.g.ents; const W = this.g.world; if (this.hemi0 && W && W.hemi) { W.hemi.color.copy(this.hemi0.sky); W.hemi.groundColor.copy(this.hemi0.gr); W.hemi.intensity = this.hemi0.i; }
    for (const n of this.npcs) if (n.e && n.e.alive && !n.e.abs) { n.e.cg = null; E.remove(n.e); } this.npcs.length = 0;
    if (this.root.parent) this.root.parent.remove(this.root);
  }
}
/** do the segments AB and CD cross (2D)? */
function segX(ax, az, bx, bz, cx, cz, dx, dz) {
  const d1 = (dx - cx) * (az - cz) - (dz - cz) * (ax - cx), d2 = (dx - cx) * (bz - cz) - (dz - cz) * (bx - cx); if (d1 * d2 > 0) return false;
  const d3 = (bx - ax) * (cz - az) - (bz - az) * (cx - ax), d4 = (bx - ax) * (dz - az) - (bz - az) * (dx - ax); return d3 * d4 <= 0;
}
function segDist(x, z, s) { const dx = s.bx - s.ax, dz = s.bz - s.az, L2 = dx * dx + dz * dz || 1, u = clamp(((x - s.ax) * dx + (z - s.az) * dz) / L2, 0, 1); return Math.hypot(x - s.ax - dx * u, z - s.az - dz * u) - s.ht; }
