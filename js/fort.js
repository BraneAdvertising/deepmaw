/* STORY military, chapter 6 FORT CALDER. The army's base district, built over three-by-three city blocks a short walk inland from where you come ashore:
     a fence with a gate, a runway, two hangars, three barracks, a radar mast, a fuel depot, a control tower, watchtowers, and HANGAR 9 (armoured, too big to break).
     Every structure has its own model (merged vertex-coloured meshes, npc.js material) over a hidden stand-in entity, so it blocks you like any big prop
     and can be eaten once you outgrow it. Bites, claws, stomps, the tail, the heat ray and plain shoving wear it down (destruction carves are read through
     hookCarve); a wreck burns, collapses and leaves rubble to eat. Fuel tanks go up in a fireball that sets their neighbours off.
   Soldiers guard the gate and the barracks (military.js troopers); the regular army (tanks, gunships, jets) answers through game.updateMilitary.
   When the base is down and the hero has grown, the reveal plays in mid chapter: the klaxons sound, the doors of Hangar 9 open and PROTO FERROX walks out,
   the machine in a cruder, unfinished form (an exposed frame, mismatched plating, one working eye), bigger than you. It roars.
   Then the last goal appears, 'Retreat to the sea': the machine walks after you through the city and hits what it reaches; deep water ends the chapter
   on the closing scene (you wade out, it waits on the shore), and chapter 7 opens with you rising from that sea. */
import * as THREE from 'three';
import { MilSys, MGeo, mmesh, charMat, lampMat, textTex, clamp, angD, segDist } from './military.js';
import { npcMat } from './npc.js';
import { primeMonsterGen, buildMonster, animateMonster } from './monsterModel.js';
import { attachKaijuModel } from './kaijuModel.js';   /* KAIJU: the prototype is the GLB's Proto Mk-I form */
import { PITCH } from './city.js';
import { PLAT, SEA } from './world.js';
import { weatherCue } from './weather.js';
import { shoot } from './story_paper.js';
import { fmtDist } from './units.js';   /* the Units setting */

const Y0 = PLAT + 0.2, HALF = 116, PROTO_SEED = 1957;
const _v = new THREE.Vector3(), _m4 = new THREE.Matrix4(), _q = new THREE.Quaternion(), _e = new THREE.Euler(), _s = new THREE.Vector3(1, 1, 1);
const ease = (u) => { u = clamp(u, 0, 1); return u * u * (3 - 2 * u); };
let RED = null; const redMat = () => RED || (RED = new THREE.MeshBasicMaterial({ color: 0xff2a1a }));

/* ------------------------------------------------------------------ models (local frame: +z = the side the doors / front face, origin on the ground) */
function hangarModel() {
  const g = new THREE.Group(), G = new MGeo(), W = 36, D = 30, H = 15, wall = 0x7c836c, dark = 0x2a2e26;
  G.add(new THREE.CylinderGeometry(W / 2, W / 2, D, 18, 1, false, -Math.PI / 2, Math.PI), wall, 0, 0, 0, { rx: -Math.PI / 2, sz: H / (W / 2), jit: 0.08 });
  for (let k = -3; k <= 3; k++) G.add(new THREE.TorusGeometry(W / 2 + 0.15, 0.22, 4, 18, Math.PI), 0x5c624f, 0, 0, k * 4.6, { sy: H / (W / 2) });
  G.box(W - 3, H * 0.78, 0.4, 0x5b6250, 0, H * 0.39, D / 2 + 0.05).box(0.5, H * 0.78, 0.5, 0xd8b43a, 0, H * 0.39, D / 2 + 0.3);
  for (let k = -2; k <= 2; k++) G.box(0.25, H * 0.75, 0.2, dark, k * 6.4, H * 0.38, D / 2 + 0.3);
  G.box(W - 3, 0.6, 0.6, 0xd8b43a, 0, 0.3, D / 2 + 0.35).box(4, 2, 0.3, 0x2e3328, W / 2 - 4.5, 1, D / 2 + 0.2);
  g.add(mmesh(G.geo())); return { root: g, r: 17, h: H, stand: ['hangar', 1.25] };
}
function barracksModel() {
  const g = new THREE.Group(), G = new MGeo(), L = 28, D = 10, H = 6.6, wall = 0xb9ad8e, roof = 0x4d5a3a, win = 0x1f2a33;
  G.box(L, H, D, wall, 0, H / 2, 0, { jit: 0.05 }).box(L + 0.6, 0.5, D + 0.6, 0x8a806a, 0, 0.25, 0);
  for (const sz of [-1, 1]) G.box(L + 1, 0.3, D / 2 + 1.4, roof, 0, H + 1.15, sz * (D / 4 + 0.15), { rx: sz * 0.42 });
  G.box(0.3, 2.1, D, wall, -L / 2 + 0.15, H + 0.9, 0, { sz: 0.5 }).box(0.3, 2.1, D, wall, L / 2 - 0.15, H + 0.9, 0, { sz: 0.5 });
  for (let k = 0; k < 8; k++) for (const fl of [1.6, 4.6]) { const x = -L / 2 + 2 + k * (L - 4) / 7; G.box(1.4, 1.3, 0.1, win, x, fl, D / 2 + 0.03).box(1.4, 1.3, 0.1, win, x, fl, -D / 2 - 0.03); }
  G.box(2, 2.6, 0.12, 0x4a3a28, 0, 1.3, D / 2 + 0.05).box(3, 0.2, 1.4, 0x6a6a64, 0, 2.8, D / 2 + 0.7).box(1.4, 1, 1, 0x9a9e98, L / 2 - 3, H + 0.5, -2);
  g.add(mmesh(G.geo())); return { root: g, r: 12, h: H + 2.4, stand: ['hangar', 0.9] };
}
function radarModel() {
  const g = new THREE.Group(), G = new MGeo(), H = 20, st = 0x8a8f86;
  for (const [x, z] of [[-1, -1], [1, -1], [-1, 1], [1, 1]]) G.cyl(0.18, 0.28, H, st, x * 1.6, H / 2, z * 1.6, { rz: -x * 0.06, rx: z * 0.06 }, 5);
  for (let y = 3; y < H; y += 3.4) { const w = 1.62 - y * 0.03; G.box(w * 2, 0.16, 0.16, st, 0, y, w).box(w * 2, 0.16, 0.16, st, 0, y, -w).box(0.16, 0.16, w * 2, st, w, y, 0).box(0.16, 0.16, w * 2, st, -w, y, 0); }
  G.box(5.2, 0.5, 5.2, 0x5a5f58, 0, H + 0.2, 0).box(3, 2.4, 3, 0xd8d8d0, 0, H + 1.7, 0).box(4, 0.4, 4, 0x4a4e48, 0, -0.1 + 0.2, 0);
  g.add(mmesh(G.geo()));
  const turn = new THREE.Group(); turn.position.set(0, H + 3.2, 0); g.add(turn); const A = new MGeo();
  A.cyl(0.5, 0.7, 1.2, 0x4a4e48, 0, 0.3, 0, {}, 8).box(11, 3.6, 0.5, 0xe6e6de, 0, 2.6, 0.4, { rx: -0.2 }); for (let i = -5; i <= 5; i++) A.box(0.12, 3.7, 0.56, 0x9a9e98, i, 2.6, 0.42, { rx: -0.2 }); A.box(11, 0.14, 0.6, 0x9a9e98, 0, 2.6, 0.45, { rx: -0.2 }).box(0.4, 0.4, 2.2, 0x4a4e48, 0, 1.4, -0.6);
  turn.add(mmesh(A.geo())); const lamp = new THREE.Mesh(new THREE.SphereGeometry(0.35, 8, 6), redMat()); lamp.position.set(0, H + 3.0, 0); g.add(lamp);
  return { root: g, r: 4, h: H + 6, stand: ['radiotower', 0.5], turn, lamp };
}
function fuelModel() {
  const g = new THREE.Group(), G = new MGeo(), r = 6, H = 9;
  G.cyl(r, r, H, 0xe6e4dc, 0, H / 2, 0, { jit: 0.04 }, 18).sph(r, 0xd8d6ce, 0, H, 0, { sy: 0.22 }, 18).cyl(r + 0.1, r + 0.1, 0.6, 0xb84a2a, 0, H * 0.7, 0, {}, 18).cyl(r + 0.1, r + 0.1, 0.25, 0x8a8a84, 0, 0.12, 0, {}, 18);
  for (let k = 0; k < 10; k++) { const a = k * 0.33, y = 0.6 + k * 0.85; G.box(1, 0.1, 0.5, 0x6a6a64, Math.sin(a) * (r + 0.4), y, Math.cos(a) * (r + 0.4), { ry: a + Math.PI / 2 }); }
  G.cyl(0.35, 0.35, 3, 0x7a7a74, r + 0.6, 0.8, 0, { rz: Math.PI / 2 }, 6);
  g.add(mmesh(G.geo())); return { root: g, r: r + 0.4, h: H + 1.4, stand: ['fueltank', 1.25] };
}
function towerModel() {
  const g = new THREE.Group(), G = new MGeo(), H = 16;
  G.box(4.4, H, 4.4, 0xc9c4b4, 0, H / 2, 0, { jit: 0.05 }).box(8, 0.5, 8, 0x8a867a, 0, H + 0.25, 0).box(7.6, 3.4, 7.6, 0x1d2c3c, 0, H + 2.2, 0).box(8.4, 0.5, 8.4, 0x8a867a, 0, H + 4.1, 0).cyl(0.1, 0.1, 5, 0xcccccc, 2, H + 6.6, 2, {}, 4);
  for (let y = 2; y < H; y += 3) G.box(1, 1.2, 0.1, 0x1d2c3c, 0, y, 2.25);
  g.add(mmesh(G.geo())); const lamp = new THREE.Mesh(new THREE.SphereGeometry(0.3, 8, 6), redMat()); lamp.position.set(2, H + 9.2, 2); g.add(lamp);
  return { root: g, r: 4.5, h: H + 4.4, stand: ['radiotower', 0.4], lamp };
}
function watchModel() {
  const g = new THREE.Group(), G = new MGeo(), H = 8;
  for (const [x, z] of [[-1, -1], [1, -1], [-1, 1], [1, 1]]) G.cyl(0.14, 0.18, H, 0x6a5a40, x * 1.3, H / 2, z * 1.3, {}, 5);
  G.box(3.4, 0.25, 3.4, 0x6a5a40, 0, H, 0).box(3.4, 1.1, 0.12, 0x7a6a4c, 0, H + 0.65, 1.65).box(3.4, 1.1, 0.12, 0x7a6a4c, 0, H + 0.65, -1.65).box(0.12, 1.1, 3.4, 0x7a6a4c, 1.65, H + 0.65, 0).box(0.12, 1.1, 3.4, 0x7a6a4c, -1.65, H + 0.65, 0)
    .add(new THREE.CylinderGeometry(0.01, 2.8, 1.4, 4, 1), 0x4d5a3a, 0, H + 2.9, 0, { ry: Math.PI / 4 }).box(0.12, 2, 0.12, 0x6a5a40, 1.5, H + 1.6, 1.5).box(0.12, 2, 0.12, 0x6a5a40, -1.5, H + 1.6, -1.5).box(0.12, 2, 0.12, 0x6a5a40, 1.5, H + 1.6, -1.5).box(0.12, 2, 0.12, 0x6a5a40, -1.5, H + 1.6, 1.5)
    .box(0.6, 0.5, 0.7, 0x2e3236, 1.1, H + 1.5, 1.4);
  g.add(mmesh(G.geo())); const l = new THREE.Mesh(new THREE.PlaneGeometry(0.45, 0.35), lampMat()); l.position.set(1.1, H + 1.5, 1.76); g.add(l);
  return { root: g, r: 2.4, h: H + 3.6, stand: ['antenna', 1.6] };
}
/** HANGAR 9: an armoured hall 80 x 70 m, 74 m tall, two sliding blast doors 68 m high; dark inside */
function hangar9Model() {
  const g = new THREE.Group(), G = new MGeo(), W = 80, D = 70, H = 74, wall = 0x9aa092, dark = 0x101214, trim = 0xd8b43a, fz = D / 2;
  G.box(5, H, D, wall, -W / 2 + 2.5, H / 2, 0, { jit: 0.05 }).box(5, H, D, wall, W / 2 - 2.5, H / 2, 0, { jit: 0.05 }).box(W, H, 4, wall, 0, H / 2, -D / 2 + 2, { jit: 0.05 }).box(W, 5, D, 0x575c52, 0, H - 2.5, 0).box(W, 6, 5, wall, 0, H - 3, fz - 2.5);
  G.box(W - 10, 0.4, D - 6, 0x1a1c1e, 0, 0.25, 0).box(0.8, H - 6, D - 6, dark, -W / 2 + 5.4, (H - 6) / 2, 0).box(0.8, H - 6, D - 6, dark, W / 2 - 5.4, (H - 6) / 2, 0).box(W - 10, H - 6, 0.8, dark, 0, (H - 6) / 2, -D / 2 + 4.4).box(W - 10, 0.8, D - 6, dark, 0, H - 5.4, 0);
  for (let k = 0; k < 6; k++) G.box(W - 12, 1.2, 1.2, 0x2a2c2e, 0, H - 7, -D / 2 + 8 + k * 10);
  G.box(W + 1, 1.2, 1, trim, 0, H - 6.4, fz + 0.2).box(4, H - 6, 1.4, 0x4a5046, -W / 2 + 2, (H - 6) / 2, fz).box(4, H - 6, 1.4, 0x4a5046, W / 2 - 2, (H - 6) / 2, fz);
  for (let k = 0; k < 8; k++) { const y = 8 + k * 8.4; G.box(0.5, 0.5, D + 0.4, 0x5d6358, -W / 2 - 0.1, y, 0).box(0.5, 0.5, D + 0.4, 0x5d6358, W / 2 + 0.1, y, 0).box(W + 0.4, 0.5, 0.5, 0x5d6358, 0, y, -D / 2 - 0.1); } /* bands on the side and back walls only: never across the open doorway */
  g.add(mmesh(G.geo()));
  const doors = []; for (const s of [-1, 1]) { const d = new THREE.Group(), DG = new MGeo(), dw = (W - 8) / 2; DG.box(dw, H - 6, 1.6, 0x868c7c, 0, (H - 6) / 2, 0, { jit: 0.03 }); for (let y = 6; y < H - 8; y += 7) DG.box(dw, 0.5, 1.8, 0x5e6458, 0, y, 0); for (let k = 0; k < 9; k++) DG.box(1.2, 1.2, 1.9, k & 1 ? 0x1a1a1a : trim, (k - 4) * dw / 9, 2, 0); DG.box(0.6, H - 8, 1.9, trim, -s * (dw / 2 - 0.3), (H - 6) / 2, 0);
    d.add(mmesh(DG.geo())); d.position.set(s * dw / 2, 0, fz + 1.2); d.userData.x0 = s * dw / 2; d.userData.open = s * (dw * 1.5 + 1); g.add(d); doors.push(d); }
  const nine = textTex(['9'], { w: 128, h: 128, bg: '#5a6052', fg: '#e8d27a', f0: 110 }), sign = textTex(['HANGAR 9', 'RESTRICTED · AUTHORISED PERSONNEL'], { w: 512, h: 128, bg: '#1f2420', fg: '#e8d27a', f0: 64, f1: 26 });
  if (nine) for (const d of doors) { const p = new THREE.Mesh(new THREE.PlaneGeometry(18, 18), new THREE.MeshBasicMaterial({ map: nine })); p.position.set(0, 44, 0.85); d.add(p); }
  if (sign) { const p = new THREE.Mesh(new THREE.PlaneGeometry(40, 10), new THREE.MeshBasicMaterial({ map: sign })); p.position.set(0, H - 3, fz + 0.8); g.add(p); }
  const lamps = []; for (const s of [-1, 1]) { const l = new THREE.Mesh(new THREE.SphereGeometry(0.9, 8, 6), redMat()); l.position.set(s * (W / 2 - 2), H - 9, fz + 1.2); g.add(l); lamps.push(l); }
  return { root: g, r: 38, h: H, stand: ['hangar', 2.4], doors, lamps, W, D, H };
}
const MAKERS = { hangar: hangarModel, barracks: barracksModel, radar: radarModel, fuel: fuelModel, tower: towerModel, watch: watchModel, hangar9: hangar9Model };
const HP = { hangar: 2.2, barracks: 1.3, radar: 1.2, fuel: 0.7, tower: 1.0, watch: 0.4, hangar9: 1e9 };
const NAMES = { hangar: 'HANGAR', barracks: 'BARRACKS', radar: 'RADAR', fuel: 'FUEL TANK', tower: 'CONTROL TOWER', watch: 'WATCHTOWER', hangar9: 'HANGAR 9' };

/* ------------------------------------------------------------------ the base */
export class Fort extends MilSys {
  /** goal readout for story.js: destroyed / total of one structure type */
  /** objective markers: the standing structures of one type */
  static marks(st, type) { const f = st.sys; if (!f || !f.st) return []; return f.st.filter((s) => s.type === type && !s.dead).map((s) => ({ x: s.x, y: s.y, z: s.z, h: s.h, near: s.r * 0.7 })); }
  /** objective marker: the nearest water deep enough to wade out into */
  static seaMark(st) { const f = st.sys, R = f && f.retreat; return R && R.sea ? [{ x: R.sea.x, y: SEA, z: R.sea.z, h: 3, label: 'THE SEA', near: 2 }] : []; }
  static goal(st, type) { const f = st.sys; if (!f || !f.st) return { ok: false, txt: '' };
    if (type === 'sea') { const R = f.retreat, P = f.g.player; if (!R || !P) return { ok: false, txt: '' }; let gy = 0; try { gy = f.g.ents.groundY(P.x, P.z); } catch (e) { /* keep */ } const ok = SEA - gy > 0.55 * P.R, d = R.sea ? Math.round(Math.hypot(R.sea.x - P.x, R.sea.z - P.z)) : 0; return { ok, txt: ok ? '' : d ? fmtDist(d, 1) : '' }; } const all = f.st.filter((s) => s.type === type), n = all.filter((s) => s.dead).length; return { ok: all.length > 0 && n >= all.length, txt: `${n}/${all.length}` }; }
  constructor(g, story) {
    super(g, story, { alert: 0.4, firstSquad: 25, maxTroops: 24, maxSquads: 3, squadGap: 14, shotHp: 0.005, shotMass: 0.0018, fleeR: 14, spotText: 'FORT CALDER · YOU HAVE BEEN SEEN' });
    this.st = []; this.fence = null; this.burning = []; this.rubbleN = 0; this.h9 = null; this.proto = null; this.protoGen = null; this.alarmT = 0; this.armT = -99; this.lostT = 0; this.wrecked = 0;
    try { this.locate(); this.clear(); this.pad(); this.buildFence(); this.layout(); this.garrison(); } catch (e) { console.error('fort build', e); }
    if (g.cfg.cp) { try { this.loadCheck(g.cfg.cp.sys); } catch (e) { console.error('fort check', e); } }
    try { this.protoGen = primeMonsterGen('ferrox', PROTO_SEED); } catch (e) { console.error('proto', e); this.protoGen = null; }
    this.flags.armor = this.flags.air = true; this.say('COMMAND: Fort Calder, condition red. The creature is coming ashore.');
    this.warm((tmp) => { const m = mmesh(new THREE.BoxGeometry(1, 1, 1), charMat()); tmp.add(m); if (this.fence) tmp.add(new THREE.InstancedMesh(this.fence.geometry, this.fence.material, 1)); tmp.add(new THREE.Mesh(new THREE.SphereGeometry(1), redMat())); });
  }
  /* ---------------- where: a 3 x 3 block square inland from the shore you come up on, the gate toward the sea */
  W(u, v) { return { x: this.bx + this.U.x * u + this.F.x * v, z: this.bz + this.U.z * u + this.F.z * v }; }
  loc(x, z) { const dx = x - this.bx, dz = z - this.bz; return { u: dx * this.U.x + dz * this.U.z, v: dx * this.F.x + dz * this.F.z }; }
  locate() {
    const g = this.g, C = g.city, P = g.player, cc = (C && C.center) || { x: 0, z: 0 }; let dx = cc.x - P.x, dz = cc.z - P.z; const L = Math.hypot(dx, dz) || 1; dx /= L; dz /= L;
    const tx = P.x + dx * 215, tz = P.z + dz * 215, has = (i, j) => C && C.blocks && C.blocks.get(C.bkey(i, j)); let best = null, bs = -1e9;
    for (const b of (C && C.blocks ? C.blocks.values() : [])) {
      let n = 0, sp = 0; for (let a = 0; a < 3; a++) for (let c = 0; c < 3; c++) { const q = has(b.i + a, b.j + c); if (q) { n++; if (q.sp) sp++; } }
      const cx = (b.i + 1) * PITCH, cz = (b.j + 1) * PITCH, score = n * 40 - sp * 120 - Math.hypot(cx - tx, cz - tz) - (Math.hypot(cx - P.x, cz - P.z) < 150 ? 400 : 0);
      if (score > bs) { bs = score; best = { i0: b.i, j0: b.j, cx, cz }; }
    }
    if (!best) best = { i0: 0, j0: 0, cx: tx, cz: tz };
    this.bx = best.cx; this.bz = best.cz; const ox = P.x - this.bx, oz = P.z - this.bz;
    this.F = Math.abs(ox) > Math.abs(oz) ? { x: Math.sign(ox), z: 0 } : { x: 0, z: Math.sign(oz) || 1 }; this.U = { x: this.F.z, z: -this.F.x }; this.yawF = Math.atan2(this.F.x, this.F.z);
    this.x0 = this.bx - HALF; this.x1 = this.bx + HALF; this.z0 = this.bz - HALF; this.z1 = this.bz + HALF;
  }
  inside(x, z, m = 0) { return x > this.x0 - m && x < this.x1 + m && z > this.z0 - m && z < this.z1 + m; }
  /** take the city out of the base square: its buildings, props, parked cars and people */
  clear() {
    const g = this.g, C = g.city; if (!C) return;
    C.meshV = (C.meshV | 0) + 1;   /* SPEED: js/shadowproxy.js, js/cityfar.js look again */
    for (const b of C.buildings || []) { if (!this.inside(b.cx, b.cz, 2) || !(b.count > 0)) continue; b.cells.fill(0); b.count = 0; for (const e of (b.entities || []).slice()) if (e.alive) g.ents.remove(e); for (const m of b.meshes) if (m) m.visible = false; if (b.dirty) b.dirty.clear(); b.shellDirty = false; }
    const kill = []; g.ents.query(this.bx, this.bz, HALF * 1.45, (e) => { if (e.alive && !e.abs && !e.cg && this.inside(e.x, e.z, 1)) kill.push(e); }); for (const e of kill) if (e.alive) g.ents.remove(e);
  }
  /** concrete over the whole square, a runway, taxi lines and pads (one mesh) */
  pad() {
    const G = new MGeo(), y = 0.05, q = (u0, v0, u1, v1, col, h = 0.04) => G.box(u1 - u0, h, v1 - v0, col, (u0 + u1) / 2, y + h / 2, (v0 + v1) / 2);
    q(-HALF, -HALF, HALF, HALF, 0x9a998f, 0.04);
    for (let k = -HALF; k < HALF; k += 16) { q(k - 0.08, -HALF, k + 0.08, HALF, 0x8a8980, 0.05); q(-HALF, k - 0.08, HALF, k + 0.08, 0x8a8980, 0.05); }
    q(-108, 56, 108, 82, 0x3a3b3e, 0.07); for (let u = -96; u < 92; u += 14) q(u, 68.6, u + 7, 69.4, 0xeeeade, 0.09); for (let k = 0; k < 7; k++) { q(-106, 58.5 + k * 3.3, -98, 60 + k * 3.3, 0xeeeade, 0.09); q(98, 58.5 + k * 3.3, 106, 60 + k * 3.3, 0xeeeade, 0.09); }
    q(-108, 56, 108, 56.5, 0xeeeade, 0.09); q(-108, 81.5, 108, 82, 0xeeeade, 0.09);
    q(-1, -40, 1, 56, 0x3a3b3e, 0.06); q(-0.2, -40, 0.2, 56, 0xe8c43a, 0.08); q(-108, 46, 108, 50, 0x55565a, 0.06); q(-108, 47.8, 108, 48.2, 0xe8c43a, 0.08);
    q(-7, 82, 7, HALF, 0x55565a, 0.06);
    for (const [u, v] of [[88, 28], [-88, -86]]) { G.cyl(7, 7, 0.08, 0x55565a, u, y + 0.09, v, {}, 20); G.box(1, 0.1, 6, 0xeeeade, u - 1.6, y + 0.12, v).box(1, 0.1, 6, 0xeeeade, u + 1.6, y + 0.12, v).box(3.2, 0.1, 1, 0xeeeade, u, y + 0.12, v); }
    const mat = npcMat().clone(); mat.polygonOffset = true; mat.polygonOffsetFactor = -4; mat.polygonOffsetUnits = -6; const m = mmesh(G.geo(), mat); m.castShadow = false; m.position.set(this.bx, Y0 + 0.02, this.bz); m.rotation.y = this.yawF; this.group.add(m); this.padMesh = m;
  }
  /** chain-link fence on the square's edge, a gate gap facing the sea; one instanced mesh, segments fall when you walk through */
  buildFence() {
    const SEG = 8, G = new MGeo(); G.cyl(0.1, 0.12, 3.6, 0x6a6e6a, 0, 1.8, 0, {}, 5).box(SEG, 2.9, 0.05, 0x8d9590, SEG / 2, 1.55, 0).box(SEG, 0.08, 0.08, 0x55585a, SEG / 2, 3.05, 0).box(SEG, 0.05, 0.05, 0x55585a, SEG / 2, 3.4, 0.25).box(SEG, 0.05, 0.05, 0x55585a, SEG / 2, 3.6, 0.45).box(0.06, 0.8, 0.06, 0x55585a, 0, 3.3, 0.25, { rx: -0.6 });
    const segs = [], E = HALF - 3, edge = (u0, v0, u1, v1, gate) => { const L = Math.hypot(u1 - u0, v1 - v0), n = Math.round(L / SEG); for (let k = 0; k < n; k++) { const a = k / n, b = (k + 1) / n, u = u0 + (u1 - u0) * a, v = v0 + (v1 - v0) * a, um = u0 + (u1 - u0) * (a + b) / 2; if (gate && Math.abs(um) < 10) continue; const p = this.W(u, v), q = this.W(u0 + (u1 - u0) * b, v0 + (v1 - v0) * b); segs.push({ x: p.x, z: p.z, yaw: Math.atan2(q.x - p.x, q.z - p.z) - Math.PI / 2, a: 0, ta: 0, sgn: 1, mx: (p.x + q.x) / 2, mz: (p.z + q.z) / 2 }); } };
    edge(-E, E, E, E, true); edge(E, E, E, -E); edge(E, -E, -E, -E); edge(-E, -E, -E, E);
    const im = new THREE.InstancedMesh(G.geo(), npcMat(), segs.length); im.castShadow = true; im.receiveShadow = true; im.frustumCulled = false; this.group.add(im); this.fence = im; this.segs = segs;
    segs.forEach((s, i) => this.fenceMat(s, i)); im.instanceMatrix.needsUpdate = true;
  }
  fenceMat(s, i) { const g = this.g; _e.set(0, s.yaw, 0, 'YXZ'); _q.setFromEuler(_e); const t = new THREE.Quaternion().setFromAxisAngle(_v.set(1, 0, 0), s.a * s.sgn); _q.multiply(t); _m4.compose(_v.set(s.x, g.ents.groundY(s.x, s.z), s.z), _q, _s); this.fence.setMatrixAt(i, _m4); }
  /** the structures, in base coordinates (u across, v toward the gate) */
  layout() {
    const add = (type, u, v, ry = 0) => { try { this.addStruct(type, u, v, ry); } catch (e) { console.error('fort', type, e); } };
    add('hangar9', 25, -76);
    add('hangar', -76, -10); add('hangar', -30, -10);
    add('barracks', -82, 26); add('barracks', -46, 26); add('barracks', -10, 26);
    add('radar', 78, -6);
    for (const [u, v] of [[-98, -98], [-80, -98], [-98, -80], [-80, -80]]) add('fuel', u, v);
    add('tower', 52, 34);
    for (const [u, v] of [[-106, -106], [106, -106], [106, 106], [-106, 106]]) add('watch', u, v, Math.PI / 4);
    /* the motor pool: parked jeeps (edible) */
    for (let k = 0; k < 5; k++) { const p = this.W(30 + k * 7, 10); const e = this.g.ents.add('jeep', p.x, this.g.ents.groundY(p.x, p.z) + 0.04, p.z, { yaw: this.yawF + Math.PI / 2 }); if (e) e.parked = true; }
  }
  addStruct(type, u, v, ry = 0) {
    const g = this.g, M = MAKERS[type](), p = this.W(u, v), yaw = this.yawF + ry, y = g.ents.groundY(p.x, p.z);
    const s = { type, name: NAMES[type], x: p.x, z: p.z, y, yaw, root: M.root, M, r: M.r, h: M.h, hp: HP[type], max: HP[type], dead: false, armored: type === 'hangar9', ent: null, fall: 0, acc: 0, hitT: 0 };
    M.root.position.set(p.x, y, p.z); M.root.rotation.y = yaw; this.group.add(M.root);
    if (M.stand) { const [k, sc] = M.stand, e = g.ents.add(k, p.x, y, p.z, { yaw, s: sc }); if (e) { e.cg = M.root; e.cg0 = { s: e.s, yaw: 0 }; e.sx = e.sy = e.sz = 1; M.root.userData.end = () => { if (!s.dead && !s.wrecking) { s.eaten = true; } }; g.ents.write(e); s.ent = e; e.fortS = s; } }
    if (type === 'hangar9') this.h9 = s;
    this.st.push(s); return s;
  }
  /** HANGAR 9 stands between the chase camera and the hero (or the camera is in it): the whole hall is left out of the picture, as the hospital does with its walls. The camera used to stand in its dark inside and showed nothing. Never in a cut-scene */
  between() {
    const g = this.g, P = g.player, H = this.h9, c = g.camera.position; if (!P || (g.cine && g.cine.active)) return false; const cs = Math.cos(H.yaw), sn = Math.sin(H.yaw), hw = H.M.W / 2 + 1, hd = H.M.D / 2 + 2, x0 = c.x - H.x, z0 = c.z - H.z, y0 = c.y - H.y, ex = P.x - H.x - x0, ez = P.z - H.z - z0, ey = P.y + 1.25 * P.R - H.y - y0;
    for (let i = 0; i <= 8; i++) { const t = i * 0.1, x = x0 + ex * t, z = z0 + ez * t; if (y0 + ey * t < H.M.H + 1 && Math.abs(x * cs - z * sn) < hw && Math.abs(x * sn + z * cs) < hd) return true; } return false;
  }
  /** soldiers: two at the gate, three by the barracks, a patrol along the runway */
  garrison() {
    for (const u of [-11, 11]) { const p = this.W(u, HALF - 2); const t = this.spawnTrooper(p.x, p.z, this.yawF, { st: 'guard' }); if (t) t.holdPost = true; }
    for (const u of [-64, -28, 8]) { const p = this.W(u, 36); this.spawnTrooper(p.x, p.z, this.yawF, { st: 'guard', rocket: u === -28 }); }
    const sq = { id: 1, members: [], patrol: true }; for (let k = 0; k < 3; k++) { const p = this.W(-20 + k * 2, 52); const t = this.spawnTrooper(p.x, p.z, this.yawF, { st: 'search', squad: sq }); if (t) { t.searchT = -80; sq.members.push(t); } } this.squads.push(sq);
    this.lk = this.W(0, 40);
  }
  squadSpawn() { const live = this.st.filter((s) => s.type === 'barracks' && !s.dead); const s = live[(Math.random() * live.length) | 0]; if (!s) return null; const p = this.W(this.loc(s.x, s.z).u, this.loc(s.x, s.z).v + 8); return { x: p.x, z: p.z, yaw: this.yawF }; }

  /* ---------------- damage */
  hurtStruct(s, a, why) {
    if (s.dead || s.wrecking) return; const g = this.g;
    if (s.armored) { if (this.t - this.armT > 9) { this.armT = this.t; if (g.hud && g.hud.toast) g.hud.toast('HANGAR 9', 'Blast doors. Nothing you have can open them.', 'tier'); this.say('COMMAND: Hangar 9 is holding. Hold the creature off Hangar 9!'); } g.fx.sparks(s.x, s.y + 20, s.z, 3, 6, 0xffe0a0); return; }
    s.hp -= a; s.hitT = 0.25; if (s.hp <= 0) this.wreck(s, why);
  }
  /** CHECKPOINT (js/story_check.js): how many buildings of each type are down; and taking them away again before the first picture, without a bang */
  saveCheck() { const n = {}; for (const s of this.st) if (s.dead) n[s.type] = (n[s.type] || 0) + 1; return { down: n }; }
  loadCheck(o) {
    const n = Object.assign({}, o && o.down); for (const s of this.st) { if (s.dead || s.armored || !(n[s.type] > 0)) continue; n[s.type]--; s.dead = s.wrecking = s.eaten = true; s.hp = 0; this.wrecked++; const e = s.ent; if (e && e.alive && !e.abs) { e.cg = null; s.root.userData.end = null; this.g.ents.remove(e); } s.root.visible = false; }
    this.alert = Math.max(this.alert, 2.2);
  }
  onCarve(ax, ay, az, bx, by, bz, r) {
    for (const s of this.st) { if (s.dead) continue; const d = segDist(s.x, s.y + s.h * 0.45, s.z, ax, ay, az, bx, by, bz) - s.r * 0.9; if (d < r) s.acc += 0.06 * r * (1 - 0.6 * clamp(d / Math.max(1, r), 0, 1)); }
  }
  wreck(s, why) {
    const g = this.g, P = g.player, fx = g.fx; s.wrecking = true; s.dead = true; s.hp = 0; this.wrecked++;
    if (s.ent && s.ent.alive && !s.ent.abs) { const e = s.ent; e.cg = null; s.root.userData.end = null; g.ents.remove(e); if (!s.root.parent) this.group.add(s.root); }
    if (s.eaten) { s.root.visible = false; } else {
      s.root.traverse((o) => { if (o.isMesh && o.material === npcMat()) o.material = charMat(); });
      s.fall = 0.0001; s.tilt = (Math.random() - 0.5) * 0.3; this.burning.push({ s, t: s.type === 'fuel' ? 30 : 20, k: 0 });
    }
    const big = s.type === 'fuel' ? 2.2 : s.type === 'hangar' ? 1.6 : 1;
    fx.flash(s.x, s.y + s.h * 0.5, s.z, 10 * big, 0xffc070); fx.fire(s.x, s.y + s.h * 0.4, s.z, 3 * big, 8); fx.smoke(s.x, s.y + s.h * 0.6, s.z, 5 * big, 6); fx.dust(s.x, s.y + 1, s.z, 8 * big, 10); fx.chips(s.x, s.y + s.h * 0.5, s.z, 2 * big, 10, 0x6a6a60);
    if (fx.shock) fx.shock(s.x, s.y + 1, s.z, s.r * 2.2 * big, 0.9); fx.addShake(Math.min(1, 0.4 * big * 30 / (30 + Math.hypot(P.x - s.x, P.z - s.z))));
    g.sfx && g.sfx('boom', s.x, s.z, 1, P.R); if (s.type === 'fuel' || s.type === 'hangar') g.sfx && g.sfx('crumble', s.x, s.z, 1, P.R);
    if (s.type === 'fuel') {
      if (fx.fireball) fx.fireball(s.x, s.y + 6, s.z, 9); const d = Math.hypot(P.x - s.x, P.z - s.z); if (d < 26 + P.R) P.hurt(null, P.massTarget * 0.004, 'shell', P.x - s.x, P.z - s.z, 0.06);
      for (const o of this.st) if (o !== s && !o.dead && Math.hypot(o.x - s.x, o.z - s.z) < 30) setTimeout(() => { if (!o.dead && this.group.parent) this.hurtStruct(o, o.type === 'fuel' ? 1 : 0.5, 'chain'); }, 350 + Math.random() * 400);
    }
    if (!s.eaten) for (let k = 0; k < Math.min(6, 2 + (s.r / 4) | 0); k++) { const a = Math.random() * Math.PI * 2, rr = Math.random() * s.r, x = s.x + Math.sin(a) * rr, z = s.z + Math.cos(a) * rr; g.ents.add('rubble', x, g.ents.groundY(x, z), z, { s: clamp(s.r / 5, 1, 3.5), yaw: Math.random() * 6 }); }
    this.alert = Math.min(5, Math.max(this.alert, 2.2) + 0.5); this.lk = { x: P.x, z: P.z };
    const lines = { radar: 'COMMAND: We have lost the radar! We are blind out here!', fuel: 'FORT CALDER: The fuel depot is going up! Get clear!', barracks: 'FORT CALDER: The barracks are down. Get everyone out!', hangar: 'FORT CALDER: It is tearing the hangars apart!', tower: 'FORT CALDER: The tower is gone. Switch to field radios.', watch: 'TROOPER: Watchtower down!' };
    if (lines[s.type] && this.t - (this.wSay || -99) > 3) { this.wSay = this.t; this.say(lines[s.type]); }
    if (this.wrecked === 1) this.klaxon(this.bx, this.bz, 4, 0.8);
  }

  /* ---------------- per frame */
  tick(dt) {
    const g = this.g, P = g.player; if (!P) return; this.tickArmy(dt);
    this.stepProto();
    /* every structure down and the hero grown: Hangar 9 opens (the reveal), then the last goal: get to the sea with the machine behind you */
    if (!this.revealed && !g.ended && !(g.cine && g.cine.active) && this.story && this.story.ch.goals.every((gl) => gl.id === 'sea' || gl.optional || this.story.goalState(gl).ok)) {
      this.revealed = true; weatherCue('reveal'); { const vo = this.story.vo; if (vo && vo.speak) vo.speak('Fort Calder is destroyed. Hangar 9 is open.'); } let p = null; try { p = this.reveal(); } catch (e) { console.error('reveal', e); } const go = () => { try { this.startRetreat(); } catch (e) { console.error('retreat', e); } }; if (p && p.then) p.then(go, go); else go();
    }
    if (this.retreat) { try { this.tickRetreat(dt); } catch (e) { console.error('retreat', e); } }
    /* structures: hits from carves (capped per frame), shoving, being eaten, being knocked over */
    const sp = Math.hypot(P.vx || 0, P.vz || 0);
    for (const s of this.st) {
      if (!s.dead) {
        if (s.ent && (!s.ent.alive || s.ent.abs)) { s.eaten = true; this.wreck(s, 'eaten'); continue; }
        if (s.ent && s.ent.top && Math.abs(s.ent.top.a || 0) > 0.6) { this.hurtStruct(s, 99, 'tipped'); continue; }
        if (s.acc > 0) { this.hurtStruct(s, Math.min(s.acc, 0.14), 'hit'); s.acc = 0; }
        const d = Math.hypot(P.x - s.x, P.z - s.z) - s.r - 0.45 * P.R; if (d < 1.5 && !s.armored) this.hurtStruct(s, dt * 0.22 * clamp(P.R / 8, 0.5, 3) * (sp > 1 ? 1 : 0.35) * (P.dashT > 0 ? 3 : 1), 'shove');
        else if (d < 1.5 && s.armored && sp > 2) this.hurtStruct(s, 0, 'shove');
        if (s.hitT > 0) { s.hitT -= dt; }
        if (s.M.turn) s.M.turn.rotation.y += dt * 1.2;
        if (s.M.lamp) s.M.lamp.visible = (this.t * 1.3) % 1 < 0.5;
      } else if (s.fall > 0 && s.fall < 1) { s.fall = Math.min(1, s.fall + dt * 0.7); const f = ease(s.fall); s.root.scale.y = 1 - 0.72 * f; s.root.rotation.z = s.tilt * f; if (s.M.turn) s.M.turn.rotation.x = 0.9 * f; }
    }
    if (this.h9) this.h9.root.visible = !this.between();
    if (this.h9 && this.h9.M.lamps) for (const l of this.h9.M.lamps) l.visible = (this.t * 1.1) % 1 < 0.55;
    for (let i = this.burning.length - 1; i >= 0; i--) { const b = this.burning[i]; b.t -= dt; b.k -= dt; if (b.k <= 0) { b.k = 0.25; const s = b.s, a = Math.random() * Math.PI * 2, rr = Math.random() * s.r * 0.8; g.fx.fire(s.x + Math.sin(a) * rr, s.y + s.h * 0.25, s.z + Math.cos(a) * rr, 1.2 + s.r * 0.12, 2); if (Math.random() < 0.4 && g.fx.smokeCol) g.fx.smokeCol(s.x, s.y + s.h * 0.5, s.z, 2 + s.r * 0.2, 1); } if (b.t <= 0) this.burning.splice(i, 1); }
    /* the fence: segments you walk through fall over */
    if (this.segs) { let dirty = false; for (let i = 0; i < this.segs.length; i++) { const s = this.segs[i]; if (s.ta === 0 && Math.hypot(P.x - s.mx, P.z - s.mz) < 0.45 * P.R + 4.5) { s.ta = 1.45; s.sgn = ((s.mx - P.x) * Math.sin(s.yaw) + (s.mz - P.z) * Math.cos(s.yaw)) > 0 ? 1 : -1; g.fx.dust(s.mx, g.ents.groundY(s.mx, s.mz) + 0.5, s.mz, 2, 3); }
      if (s.a < s.ta) { s.a = Math.min(s.ta, s.a + dt * 3); this.fenceMat(s, i); dirty = true; } } if (dirty) this.fence.instanceMatrix.needsUpdate = true; }
    /* the base alarm while it is under attack */
    this.alarmT -= dt; if (this.alarmT <= 0 && this.alert >= 2 && Math.hypot(P.x - this.bx, P.z - this.bz) < 320) { this.alarmT = 7; this.klaxon(this.bx, this.bz, 2, 0.6); }
    /* keep the base roads clear of civilian traffic */
    if ((this.trafT = (this.trafT || 0) - dt) <= 0) { this.trafT = 1; const kill = []; g.ents.query(this.bx, this.bz, HALF * 1.45, (e) => { if (e.veh && e.alive && !e.abs && e.k.cat === 'vehicle' && this.inside(e.x, e.z, -2)) kill.push(e); }); for (const e of kill) g.ents.remove(e); }
  }
  hud() { return this.meter('FORT CALDER'); }
  dispose() { if (this.proto && this.proto.M && this.proto.M.kz) { try { this.proto.M.kz.free(); } catch (e) { /* gone */ } } super.dispose(); const P = this.g.player; if (P && Object.prototype.hasOwnProperty.call(P, 'hurt')) delete P.hurt; for (const s of this.st) if (s.ent && s.ent.alive) { s.ent.cg = null; this.g.ents.remove(s.ent); } this.st.length = 0; if (this.proto) { try { this.proto.M.dispose(); } catch (e) { /* gone */ } } }

  /* ---------------- PROTO FERROX: built a slice per frame while you play, then hidden inside Hangar 9 */
  stepProto() {
    if (!this.protoGen || this.proto) return; const t0 = performance.now();
    try { while (performance.now() - t0 < 5) { if (this.protoGen.next().done) { this.protoGen = null; this.makeProto(); break; } } } catch (e) { console.error('proto build', e); this.protoGen = null; }
  }
  makeProto() {
    const g = this.g, M = buildMonster('ferrox', PROTO_SEED); M.setM(1.35, true); M.root.scale.setScalar(M.norm);
    /* the unfinished machine: one eye dead, bare frame members, pistons, mismatched plates in primer, raw steel and hazard paint */
    const U = M.U; try { if (U.uSkinA && U.uSkinA.value && U.uSkinA.value.isColor) U.uSkinA.value.set(0x5a5550); if (U.uSkinB && U.uSkinB.value && U.uSkinB.value.isColor) U.uSkinB.value.set(0x3a3632); if (U.uGlowCol && U.uGlowCol.value && U.uGlowCol.value.isColor) U.uGlowCol.value.set(0xff3a1a); } catch (e) { /* uniforms differ: keep the stock look */ }
    const dead = M.eyes && M.eyes[0]; if (dead) { for (const k of ['iris', 'pupil', 'hl1', 'hl2']) if (dead[k]) dead[k].visible = false; }
    const live = M.eyes && M.eyes[1]; if (live && live.iris) live.iris.scale.multiplyScalar(1.25);
    const P = M.parts, steel = 0x8a8c88, dark = 0x2a2c2e, primer = 0x9a3a22, hazard = 0xd8b43a, add = (bone, G, x, y, z, rx = 0, ry = 0, rz = 0) => { if (!bone || !bone.isObject3D) return; const m = mmesh(G.geo()); m.position.set(x, y, z); m.rotation.set(rx, ry, rz); bone.add(m); };
    const ribs = new MGeo(); for (let k = 0; k < 4; k++) ribs.box(0.62, 0.035, 0.05, dark, 0, -0.12 + k * 0.1, 0.27).cyl(0.025, 0.025, 0.12, steel, 0.31, -0.12 + k * 0.1, 0.24, { rx: Math.PI / 2 }, 5).cyl(0.025, 0.025, 0.12, steel, -0.31, -0.12 + k * 0.1, 0.24, { rx: Math.PI / 2 }, 5);
    ribs.box(0.04, 0.42, 0.05, dark, 0.12, 0.03, 0.29).box(0.04, 0.42, 0.05, dark, -0.12, 0.03, 0.29).cyl(0.06, 0.06, 0.06, 0xff5a2a, 0, 0.04, 0.3, { rx: Math.PI / 2 }, 8);
    add(P.chest, ribs, 0, 0, 0);
    const plateA = new MGeo().box(0.3, 0.26, 0.04, primer, 0, 0, 0, { jit: 0.12 }); for (const [x, y] of [[-0.12, 0.1], [0.12, 0.1], [-0.12, -0.1], [0.12, -0.1]]) plateA.sph(0.018, 0x555555, x, y, 0.025, {}, 4);
    add(P.chest, plateA, 0.26, 0.2, 0.18, 0, 0.5, 0.15);
    const plateB = new MGeo().box(0.28, 0.2, 0.04, hazard, 0, 0, 0); for (let k = -2; k <= 2; k++) plateB.box(0.04, 0.22, 0.045, 0x1a1a1a, k * 0.06, 0, 0.002, { rz: 0.6 });
    add(P.spine, plateB, -0.2, 0.05, 0.22, 0, -0.4, -0.1);
    const patch = new MGeo().box(0.16, 0.12, 0.04, steel, 0, 0, 0, { jit: 0.1 }).box(0.17, 0.02, 0.05, dark, 0, 0.02, 0).sph(0.012, 0x444444, 0.06, 0.04, 0.02, {}, 4).sph(0.012, 0x444444, -0.06, -0.04, 0.02, {}, 4);
    if (dead && dead.g) { const m = mmesh(patch.geo()); m.scale.setScalar(1.2); dead.g.add(m); m.position.set(0, 0, 0.05); }
    for (const arm of [P.armL, P.armR]) if (arm && arm.a) { const pis = new MGeo().cyl(0.035, 0.035, 0.3, steel, 0.08, -0.15, 0.04, {}, 6).cyl(0.05, 0.05, 0.16, dark, 0.08, -0.05, 0.04, {}, 6).cyl(0.02, 0.02, 0.28, 0xb8301a, -0.06, -0.15, 0.06, { rz: 0.1 }, 4); add(arm.a, pis, 0, 0, 0); }
    if (P.armL && P.armL.b) add(P.armL.b, new MGeo().box(0.16, 0.2, 0.16, primer, 0, -0.12, 0, { jit: 0.1 }), 0, 0, 0);
    for (const leg of [P.legL, P.legR]) if (leg && leg.a) { const pis = new MGeo().cyl(0.05, 0.05, 0.42, steel, 0, -0.2, 0.16, {}, 6).cyl(0.07, 0.07, 0.2, dark, 0, -0.04, 0.16, {}, 6).box(0.2, 0.04, 0.04, dark, 0, -0.3, 0.12); add(leg.a, pis, 0, 0, 0); }
    if (P.legR && P.legR.b) add(P.legR.b, new MGeo().box(0.2, 0.22, 0.2, 0x6a6e66, 0, -0.15, 0.02, { jit: 0.15 }), 0, 0, 0);
    if (P.head) { const cab = new MGeo(); for (let k = 0; k < 5; k++) cab.cyl(0.012, 0.012, 0.3, [0xb8301a, 0xd8b43a, 0x2a6ab8, 0x222222, 0xb8301a][k], -0.1 + k * 0.05, -0.12, -0.2, { rx: 0.5 + k * 0.08 }, 4); add(P.head, cab, 0, 0, 0); }
    const H = this.h9, a = this.W(this.loc(H.x, H.z).u, this.loc(H.x, H.z).v - 8);
    this.proto = { M, x: a.x, y: H.y, z: a.z, yaw: this.yawF, R: 27, st: { t: 0, phase: 0, stride: 2.2, speedN: 0, eat: 0, roar: 0, breath: 0, crouch: 0, hit: 0, air: 0, turn: 0, look: 0, tailSwing: 0, charge: 0, R: 27, hurt: 0, down: 0, wind: 0, downSide: 1, heavy: 1 } };
    attachKaijuModel(M, 'ferrox', g, [1]); this.placeProto(0); this.group.add(M.group);
    /* compile its programs now, out of sight, then hide it until the reveal */
    const gp = M.group.position.clone(); M.group.position.set(g.camera.position.x, -900, g.camera.position.z); M.group.visible = true; { const r = g.renderer, prev = r.getRenderTarget(); try { if (g.composer && g.composer.readBuffer) r.setRenderTarget(g.composer.readBuffer); /* the variant the game draws (output colour space): without it every program here was one that is never used */ r.compile(M.group, g.camera, g.scene); } catch (e) { /* best effort */ } finally { r.setRenderTarget(prev); } } M.group.position.copy(gp); M.group.visible = false;
  }
  placeProto(dt) { const p = this.proto, M = p.M; p.st.t += dt; p.st.R = p.R; animateMonster(M, p.st, dt, true); M.root.scale.setScalar(M.norm); M.group.position.set(p.x, p.y, p.z); M.group.rotation.set(0, p.yaw, 0); M.group.scale.setScalar(p.R); }
  /* klaxon + robot roar, synthesised over the bot samples */
  robotRoar(x, z) {
    const g = this.g, a = this.au(); try { if (g.audio.sample && g.audio.smp && g.audio.smp.bot_hurt) { g.audio.sample('bot_hurt', x, z, 1.0, 0.55); g.audio.sample('bot_charge', x, z, 0.8, 0.7); } else g.audio.play('roar', x, z, 1, 30); } catch (e) { /* quiet */ }
    if (!a) return; const d = a.out(x, z, 1.0, 2); if (!d) return; const t = a.ctx.currentTime;
    a.tone(d, t, 2.4, 'sawtooth', 110, 52, 0.4, 0.08); a.tone(d, t + 0.05, 2.2, 'square', 220, 96, 0.16, 0.1); a.noise(d, t, 2.4, 'bandpass', 900, 380, 2.5, 0.5, 0, 0.12); a.noise(d, t + 0.1, 1.6, 'highpass', 3200, 1800, 1.2, 0.18, 0, 0.2); a.tone(d, t + 0.2, 1.8, 'sawtooth', 1480, 620, 0.06, 0.3);
  }
  /* ---------------- the retreat: after the reveal the machine comes for the hero, which has to reach the sea */
  /** the nearest point of sea deep enough to wade out into (rays from the hero) */
  seaPoint() {
    const g = this.g, P = g.player; let best = null, bd = 1e9; const need = 0.6 * P.R + 2;
    for (let i = 0; i < 40; i++) { const a = i / 40 * Math.PI * 2, sx = Math.sin(a), sz = Math.cos(a); for (let d = 0; d < Math.min(bd, 1600); d += 10) { const x = P.x + sx * d, z = P.z + sz * d; let y = 0; try { y = g.ents.groundY(x, z); } catch (e) { y = -60; } if (SEA - y > need) { bd = d; best = { x, z }; break; } } }
    return best;
  }
  startRetreat() {
    const g = this.g, P = g.player; if (this.retreat || !P || g.ended) return;
    P.invuln = Math.min(P.invuln || 0, 2.5); P.deathMsg = 'PROTO FERROX caught you. Chapter failed.';
    this.retreat = { t: 0, hitT: 1.5, sea: this.seaPoint(), seaT: 1, stepPh: 0, vmax: 0, wreckT: 0 };
    if (g.hud && g.hud.toast) g.hud.toast('RETREAT TO THE SEA', 'The machine is bigger than you. Get to the water.', 'warn');
    const vo = this.story && this.story.vo; if (vo && vo.speak) vo.speak('Our creature made a sensible decision.');
    this.say('COMMAND: Proto is loose. All units, stay out of its way.');
  }
  /** PROTO FERROX walks after the hero in a straight line, through whatever is in the way; it hits what it reaches and does not go into deep water */
  tickRetreat(dt) {
    const g = this.g, P = g.player, R = this.retreat, pr = this.proto; R.t += dt; if (g.ended || (g.cine && g.cine.active)) return;
    if ((R.seaT -= dt) <= 0) { R.seaT = 1; R.sea = this.seaPoint() || R.sea; }
    if (!pr || !P.alive) return; const st = pr.st, Rp = pr.R, dx = P.x - pr.x, dz = P.z - pr.z, d = Math.hypot(dx, dz) || 1;
    R.vmax = Math.max(R.vmax, Math.hypot(P.vx || 0, P.vz || 0)); R.hitT -= dt;
    pr.yaw += clamp(angD(pr.yaw, Math.atan2(dx, dz)), -1.1 * dt, 1.1 * dt);
    let sp = R.t < 1.2 ? 0 : clamp(0.6 * Math.max(R.vmax, 16), 9, 70); const reach = 0.8 * (Rp + P.R); if (d < reach * 0.9) sp = 0;
    const nx = pr.x + Math.sin(pr.yaw) * sp * dt, nz = pr.z + Math.cos(pr.yaw) * sp * dt; let ny = 0; try { ny = g.ents.groundY(nx, nz); } catch (e) { ny = -60; }
    if (SEA - ny > 0.3 * Rp) sp = 0; else { pr.x = nx; pr.z = nz; pr.y = ny; }   /* it does not float */
    st.speedN = clamp(sp / 20, 0, 1); st.stride = sp / (0.44 * Rp); st.roar = Math.max(0, (st.roar || 0) - dt * 0.8); this.placeProto(dt);
    if (sp > 0) { const ph = Math.floor(st.phase / Math.PI); if (ph !== R.stepPh) { R.stepPh = ph; try { g.audio.play('step', pr.x, pr.z, 1, Rp, { palKey: 'ferrox' }); } catch (e) { /* quiet */ } if (d < 14 * Rp) g.fx.addShake(clamp(0.5 - d / (28 * Rp), 0.05, 0.5)); g.fx.dust(pr.x, pr.y + 0.5, pr.z, Rp * 0.5, 3); } }
    if (sp > 0 && !R.noWreck && (R.wreckT -= dt) <= 0) { R.wreckT = 0.22; try { g.destroy.carve(pr.x, pr.y + 0.5 * Rp, pr.z, pr.x, pr.y + 1.6 * Rp, pr.z, 0.85 * Rp, null, 0, 260, 1e9, { sk: 6 }); } catch (e) { console.error('proto wreck', e); R.noWreck = true; } }   /* a straight line through the city */
    if (d < reach && R.hitT <= 0 && !(P.invuln > 0)) { R.hitT = 2.8; st.roar = 1; try { this.robotRoar(pr.x, pr.z); } catch (e) { /* quiet */ } g.fx.addShake(0.9); P.hurt(null, P.massTarget * 0.03, 'hit', dx / d, dz / d, 0.17); P.vx += dx / d * 26; P.vz += dz / d * 26; if (g.hud && g.hud.toast) g.hud.toast('PROTO FERROX', 'It hits harder than you. Run for the sea!', 'warn'); }
  }
  /* ---------------- the closing scene: the hero wades out, the machine waits on the shore */
  outro(kind) {
    const g = this.g, P = g.player; if (kind !== 'victory' || !g.cine || !P) return null; const pr = this.proto;
    /* out to sea: the direction in which the bed falls away fastest from where the hero stands */
    let sa = P.yaw, low = 1e9; for (let i = 0; i < 24; i++) { const a = i / 24 * Math.PI * 2; let y = 0; for (const d of [60, 140, 260]) { try { y += g.ents.groundY(P.x + Math.sin(a) * d, P.z + Math.cos(a) * d); } catch (e) { y -= 60; } } if (y < low) { low = y; sa = a; } }
    const sx = Math.sin(sa), sz = Math.cos(sa); let shore = { x: P.x - sx * 80, z: P.z - sz * 80 }; for (let d = 0; d < 700; d += 8) { const x = P.x - sx * d, z = P.z - sz * d; let y = -9; try { y = g.ents.groundY(x, z); } catch (e) { /* sea */ } if (y > SEA + 0.6) { shore = { x: x - sx * 14, z: z - sz * 14 }; break; } }
    const Rp = pr ? pr.R : 27; let walk = 0;
    const stand = () => { if (!pr) return; pr.x = shore.x; pr.z = shore.z; try { pr.y = g.ents.groundY(pr.x, pr.z); } catch (e) { pr.y = 0; } pr.yaw = Math.atan2(P.x - pr.x, P.z - pr.z); pr.st.speedN = 0; pr.st.stride = 0; pr.M.group.visible = true; this.placeProto(0); };
    const eyeFx = () => { if (!pr) return; const e = pr.M.eyes && pr.M.eyes[1]; let p = null; if (e && e.g) { e.g.updateWorldMatrix(true, false); p = e.g.getWorldPosition(new THREE.Vector3()); } else p = new THREE.Vector3(pr.x, pr.y + 2 * Rp, pr.z); g.fx.glow(p.x, p.y, p.z, 8, 1.8, 0xff2a1a, 2.2); };
    const protoA = pr ? { get x() { return pr.x; }, get y() { return pr.y; }, get z() { return pr.z; }, get R() { return pr.R; }, get yaw() { return pr.yaw; }, alive: true } : P;
    const vo = this.story && this.story.vo, L0 = vo && vo.caps('x2'), L = L0 && L0.length >= 4 ? L0 : null, done = { do: 'card', title: 'CHAPTER COMPLETE', sub: 'FORT CALDER', dur: 2.6, style: 'victory', hold: 2.4 };
    const S1 = L ? vo.seq(Math.max(0.5, vo.busy() + 0.3), [L[1]]) : null, S2 = L ? vo.seq(0.5, [L[2]]) : null, S3 = L ? vo.seq(0.4, [L[3], done]) : null;
    const D1 = S1 ? Math.max(4.4, S1.end + 0.3) : 4.4, D2 = S2 ? Math.max(4.4, S2.end + 0.3) : 4.4, D3 = S3 ? Math.max(4.6, S3.end + 0.3) : 4.6;
    const shots = [
      { dur: D1, ease: 'sine', occlude: false, timeScale: 0.8, cam: { from: { at: 'hero', orbit: [Math.PI - 0.5, 4.6, 1.5], look: { at: 'hero', off: [0, 0.7, 0] }, fov: 48 }, to: { at: 'hero', orbit: [Math.PI - 0.15, 6.2, 2.4], look: { at: 'hero', off: [0, 0.4, 0] }, fov: 50 } },
        on: [{ t: 0, do: 'fn', fn: () => { P.yaw = sa; P.vx = P.vz = 0; P.invuln = Math.max(P.invuln || 0, 30); walk = 1; if (pr) stand(); } }, { t: 0.3, do: 'sfx', name: 'bigsplash', who: 'hero' }, ...(S1 ? S1.on : [{ t: 0.6, do: 'caption', text: 'The sea had made it. The sea would hide it.', dur: 3.2 }])] },
      { dur: D2, ease: 'sine', occlude: false, cam: { from: { at: 'hero', orbit: [0.95, 4.4, 1.7], look: { at: 'proto', off: [0, 1.2, 0] }, fov: 44 }, to: { at: 'hero', orbit: [0.8, 3.8, 1.5], look: { at: 'proto', off: [0, 1.4, 0] }, fov: 40 } },   /* from out at sea, past the hero's shoulder, back at the shore */
        tick: (ctx, u, rdt) => { walk = u < 0.5 ? 0.5 : 0; if (pr) this.placeProto(rdt); },
        on: [{ t: 0.4, do: 'fn', fn: eyeFx }, { t: 2.4, do: 'fn', fn: () => shoot(g) }, { t: 0.5, do: 'fn', fn: () => { if (pr) { pr.st.roar = 0.6; try { this.robotRoar(pr.x, pr.z); } catch (e) { /* quiet */ } } } }, ...(S2 ? S2.on : [{ t: 0.6, do: 'caption', text: 'Above, the machine waited. Machines are patient.', dur: 3.2 }])] },
      { dur: D3, ease: 'sine', occlude: false, cam: { from: { at: 'proto', orbit: [0.35, 3.4, 1.5], look: { at: 'proto', off: [0, 1.6, 0] }, fov: 46 }, to: { at: 'proto', orbit: [0.2, 4.2, 1.2], look: { at: 'proto', off: [0, 1.5, 0] }, fov: 44 } },
        tick: (ctx, u, rdt) => { walk = 0; if (pr) { pr.st.roar = Math.max(0, pr.st.roar - rdt); this.placeProto(rdt); } },
        on: [...(S3 ? S3.on : [{ t: 0.4, do: 'caption', text: 'So are trenches.', dur: 1.8 }, Object.assign({ t: 2.2 }, done)]), { t: D3 - 0.9, do: 'fade', to: 'black', dur: 0.8 }] },
    ];
    const drive = () => { P.in.x = sx * 0.55 * walk; P.in.z = sz * 0.55 * walk; };
    return g.cine.play({ id: 'fort-retreat', letterbox: true, skippable: true, skipAfter: 0.6, shots, drive, onEnd: () => { walk = 0; } }, { actors: { hero: P, proto: protoA } });
  }
  /* ---------------- Hangar 9 opens: the reveal (played from tick when the base is down and the hero has grown) */
  reveal() {
    const g = this.g, P = g.player; if (!g.cine || !P) return null;
    if (!this.proto) { try { while (this.protoGen && !this.protoGen.next().done); this.protoGen = null; this.makeProto(); } catch (e) { console.error('proto', e); return null; } }
    const H = this.h9, pr = this.proto, L = this.loc(H.x, H.z), fu = L.u, fv = L.v + H.M.D / 2, Rp = clamp(P.R * 1.42, 26, 29.5); pr.R = Rp;
    const door = this.W(fu, fv), pt = (du, dv, y) => { const p = this.W(fu + du, fv + dv); return [p.x, y, p.z]; }, inside = this.W(fu, fv - 36), outside = this.W(fu, fv + 46);
    const heroAt = this.W(fu - 18, fv + 46 + 2.2 * Rp + 1.5 * P.R);
    const st = pr.st; let stepPh = 0, doorU = 0, walkU = 0;
    let extra = 0; const setDoors = (u) => { doorU = u; for (const d of H.M.doors) d.position.x = d.userData.x0 + (d.userData.open - d.userData.x0) * u; };
    const walk = (u, rdt) => { const k = ease(u); const ox = pr.x, oz = pr.z; pr.x = inside.x + (outside.x - inside.x) * k + this.F.x * extra; pr.z = inside.z + (outside.z - inside.z) * k + this.F.z * extra; const v = rdt > 1e-4 ? Math.hypot(pr.x - ox, pr.z - oz) / rdt : 0; walkU = k; st.speedN = clamp(v / 18, 0, 1); st.stride = clamp(v / (0.44 * Rp * 0.9), 0, 3.3);   /* the legs turn as fast as the ground goes by: no sliding, no marching on the spot */
      const ph = Math.floor(st.phase / Math.PI); if (ph !== stepPh && st.speedN > 0.2) { stepPh = ph; try { g.audio.play('step', pr.x, pr.z, 1, Rp, { palKey: 'ferrox' }); } catch (e) { /* quiet */ } g.fx.addShake(0.45); g.fx.dust(pr.x, pr.y + 0.5, pr.z, Rp * 0.5, 4); } };
    const anim = (rdt) => { pr.y = g.ents.groundY(pr.x, pr.z); this.placeProto(rdt * 0.9); };
    const eye = () => { const e = pr.M.eyes && pr.M.eyes[1]; if (e && e.g) { e.g.updateWorldMatrix(true, false); return e.g.getWorldPosition(new THREE.Vector3()); } return new THREE.Vector3(pr.x, pr.y + 2 * Rp, pr.z); };
    const protoA = { get x() { return pr.x; }, get y() { return pr.y; }, get z() { return pr.z; }, get R() { return pr.R; }, get yaw() { return pr.yaw; }, alive: true };
    const setup = () => { P.x = heroAt.x; P.z = heroAt.z; P.y = g.ents.groundY(P.x, P.z); P.vx = P.vz = 0; P.yaw = Math.atan2(door.x - P.x, door.z - P.z); P.invuln = Math.max(P.invuln || 0, 40); if (!Object.prototype.hasOwnProperty.call(P, 'hurt')) P.hurt = () => 0; /* no stray rounds or shells land on the hero while the scene plays */ if (P.downed > 0) P.downed = 0.01; if (P.applyTransform) P.applyTransform(); pr.x = inside.x; pr.z = inside.z; pr.yaw = this.yawF; pr.M.group.visible = false; setDoors(0); anim(0); g.projectiles && (g.projectiles.length = 0); };
    const top = H.M.H;
    /* STORY:voice with the scene's six lines recorded they are its captions, one to a shot, and each shot lasts at least as long as its line */
    const vo = this.story && this.story.vo, VL0 = vo && vo.caps('x1'), VL = VL0 && VL0.length >= 6 ? VL0 : null;
    const V = VL ? [vo.seq(Math.max(0.5, vo.busy() + 0.3), [VL[0]]), vo.seq(0.5, [VL[1]]), vo.seq(0.3, [VL[2]]), vo.seq(1.3, [VL[3]]), vo.seq(0.4, [VL[4]]),
      vo.seq(0.3, [VL[5], { do: 'card', title: 'RETREAT TO THE SEA', sub: 'It is bigger than you', dur: 3.2, style: 'defeat', hold: 3 }])] : null;   /* the card is the chapter's closing line "Retreat to the sea.": Cine.card has it said */
    const D = (i, d) => (V ? Math.max(d, V[i].end) : d), cap = (i, own) => (V ? V[i].on : own), D6 = D(5, 4.6);
    const shots = [
      { dur: D(0, 3.0), ease: 'sine', occlude: false, cam: { from: { at: pt(-60, 150, 20), world: true, R: 1, look: pt(0, 0, 34), fov: 48 }, to: { at: pt(-48, 130, 22), world: true, R: 1, look: pt(0, 0, 36), fov: 46 } },
        on: [{ t: 0, do: 'fade', to: 'black', alpha: 1, dur: 0.01 }, { t: 0.02, do: 'fn', fn: setup }, { t: 0.1, do: 'fade', to: 'none', dur: 1 }, { t: 0.3, do: 'fn', fn: () => this.klaxon(door.x, door.z, 4, 1) }, ...cap(0, [{ t: 0.5, do: 'caption', text: 'FORT CALDER · HANGAR 9', dur: 2.3 }])],
        tick: (ctx, u, rdt) => anim(rdt) },
      { dur: D(1, 4.6), ease: 'inOut', occlude: false, cam: { from: { at: pt(-24, 112, 11), world: true, R: 1, look: pt(0, 0, 30), fov: 50 }, to: { at: pt(-14, 86, 9), world: true, R: 1, look: pt(0, 0, 34), fov: 52 } },
        on: [{ t: 0.2, do: 'fn', fn: () => { try { g.audio.play('botready', door.x, door.z, 1); } catch (e) { /* quiet */ } } }, ...cap(1, [{ t: 0.5, do: 'caption', text: 'The doors were never meant to open this soon.', dur: 3 }]), { t: 2.6, do: 'fn', fn: () => { const p = eye(); g.fx.glow(p.x, p.y, p.z, 5, 1.2, 0xff2a1a, 2); } }],
        tick: (ctx, u, rdt) => { pr.M.group.visible = true; setDoors(ease(u * 1.15)); if ((this.dG = (this.dG || 0) - rdt) <= 0) { this.dG = 0.2; g.fx.addShake(0.12); const d = H.M.doors[0]; d.updateWorldMatrix(true, false); const p = d.getWorldPosition(new THREE.Vector3()); g.fx.sparks(p.x, p.y + 1, p.z, 2, 3, 0xffd080); } anim(rdt); } },
      { dur: D(2, 5.2), ease: 'linear', occlude: false, timeScale: 1, cam: { from: { at: pt(56, 104, 4), world: true, R: 1, look: { at: 'proto', off: [0, 1.3, 0] }, fov: 56 }, to: { at: pt(50, 92, 3.5), world: true, R: 1, look: { at: 'proto', off: [0, 1.5, 0] }, fov: 58 } },   /* far enough back that the machine walks toward the lens without filling it */
        on: [{ t: 1.4, do: 'card', title: 'PROTO FERROX', sub: 'PROJECT FERROX · UNFINISHED', dur: 2.6, style: 'defeat' }, ...cap(2, [])],
        tick: (ctx, u, rdt) => { setDoors(1); walk(u, rdt); anim(rdt); } },
      { dur: D(3, 3.8), ease: 'out', occlude: false, shake: 1.4, cam: { from: { at: 'proto', orbit: [0.4, 3.1, 2.2], look: { at: 'proto', off: [0, 1.85, 0] }, fov: 46 }, to: { at: 'proto', orbit: [0.25, 2.6, 2.0], look: { at: 'proto', off: [0, 1.9, 0] }, fov: 42 } } /* level with the head: the roar and the one working eye in frame */,
        on: [{ t: 0.15, do: 'fn', fn: () => { st.roar = 1; this.robotRoar(pr.x, pr.z); g.fx.addShake(1.2); const p = eye(); g.fx.glow(p.x, p.y, p.z, 9, 1.6, 0xff2a1a, 2.2); g.fx.flash(p.x, p.y, p.z, 8, 0xff4a2a); } }, { t: 0.2, do: 'haptic', ms: 400 }, ...cap(3, [])],
        tick: (ctx, u, rdt) => { st.speedN = Math.max(0, st.speedN - rdt * 3); st.roar = u < 0.8 ? 1 : 1 - (u - 0.8) * 5; anim(rdt); } },
      { dur: D(4, 3.6), ease: 'sine', occlude: false, cam: { from: { at: 'proto', orbit: [1.3, 2.6, 2.5], look: { at: 'hero', off: [0, 0.6, 0] }, fov: 46 }, to: { at: 'proto', orbit: [1.45, 2.4, 2.35], look: { at: 'hero', off: [0, 0.7, 0] }, fov: 40 } },   /* from the machine's height, off its shoulder (clear of its head), down at the hero */
        on: cap(4, [{ t: 0.4, do: 'caption', text: 'It is bigger than you.', dur: 2.8 }]), tick: (ctx, u, rdt) => { st.roar = 0; anim(rdt); } },
      { dur: D6, ease: 'sine', occlude: false, cam: { from: { at: 'hero', orbit: [Math.PI - 0.95, 4.2, 1.6], look: { at: 'proto', off: [0, 1.2, 0] }, fov: 50 }, to: { at: 'hero', orbit: [Math.PI - 1.15, 5.0, 1.9], look: { at: 'proto', off: [0, 1.3, 0] }, fov: 52 } },   /* over the hero's shoulder, the machine clear of it */
        on: cap(5, [{ t: 0.2, do: 'card', title: 'RETREAT TO THE SEA', sub: 'It is bigger than you', dur: 3.6, style: 'defeat' }, { t: 1.0, do: 'caption', text: 'The base is burning. Its machine is not. Get to the water.', dur: 3.4 }]),
        tick: (ctx, u, rdt) => { extra = Math.min(34, extra + rdt * 9); walk(1, rdt); anim(rdt); } },   /* it keeps coming, at a walk */
    ];
    void top; void angD;
    return g.cine.play({ id: 'fort-reveal', letterbox: true, skippable: true, skipAfter: 1, shots, onEnd: () => { setDoors(1); pr.M.group.visible = true; if (Object.prototype.hasOwnProperty.call(P, 'hurt')) delete P.hurt; } }, { actors: { hero: P, proto: protoA } });
  }
}
