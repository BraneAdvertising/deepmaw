// STORY: the stage of the newsreel (js/story.js prologue): what stood on the sea before OPERATION DEEPWATER. A steel tower on a barge with the device on top, a line of grey ships at "a safe distance",
// a launch going home. Built under the black cover of chapter 1, drawn with the soldiers' material (js/npc.js), taken away when the newsreel ends. No lights, no textures.
import * as THREE from 'three';
import { MGeo, mmesh } from './military.js';
import { SEA } from './world.js';

const G1 = 0x8b9196, G2 = 0x6d7378, DK = 0x34383c, WH = 0xd9dad6, RU = 0x5b4a42;
/** a hull lofted over stations: [z, half width at the deck, deck height, half width at the water] */
function hull(M, st, col, deck) {
  const V = (x, y, z) => [x, y, z], tri = (a, b, c, k) => { const u = new THREE.Vector3(b[0] - a[0], b[1] - a[1], b[2] - a[2]), v = new THREE.Vector3(c[0] - a[0], c[1] - a[1], c[2] - a[2]), n = u.cross(v).normalize(), C = new THREE.Color(k); for (const p of [a, b, c]) { M.p.push(...p); M.n.push(n.x, n.y, n.z); M.c.push(C.r, C.g, C.b); } }, quad = (a, b, c, d, k) => { tri(a, b, c, k); tri(a, c, d, k); };
  for (let i = 0; i < st.length - 1; i++) {
    const [z0, w0, h0, b0] = st[i], [z1, w1, h1, b1] = st[i + 1], y = -3;
    for (const s of [1, -1]) { const a = V(s * b0, y, z0), b = V(s * b1, y, z1), c = V(s * w1, h1, z1), d = V(s * w0, h0, z0); if (s > 0) quad(a, d, c, b, col); else quad(a, b, c, d, col); }
    quad(V(-w0, h0, z0), V(-w1, h1, z1), V(w1, h1, z1), V(w0, h0, z0), deck);
  }
  const [z0, w0, h0, b0] = st[0]; quad(V(-b0, -3, z0), V(-w0, h0, z0), V(w0, h0, z0), V(b0, -3, z0), col);
}
/** a gun house with its barrels, facing +z (d = 1) or -z */
function gun(M, z, y, d, k = 1) { M.box(4.6 * k, 2.3 * k, 5.2 * k, G1, 0, y + 1.15 * k, z).box(4 * k, 1.5 * k, 1.6 * k, G1, 0, y + 0.95 * k, z + d * 3 * k); for (const s of [-0.9, 0.9]) M.cyl(0.2 * k, 0.28 * k, 7.4 * k, G2, s * k, y + 1.9 * k, z + d * 6 * k, { rx: d * (Math.PI / 2 - 0.12) }, 8); }
/** a destroyer, 112 m */
function warship() {
  const M = new MGeo(); hull(M, [[-56, 4.2, 5, 3.4], [-44, 5.4, 5, 4.8], [-10, 5.9, 5.2, 5.6], [14, 5.7, 5.6, 5.1], [15, 5.7, 8, 5], [34, 4.6, 8.6, 3.3], [48, 2.4, 9.8, 1.2], [58, 0.12, 11, 0.05]], G1, G2);
  gun(M, 36, 8.7, 1); gun(M, 26, 11, 1, 0.95); M.box(6, 2.6, 7, G1, 0, 9.6, 25);
  M.box(8.4, 4.4, 13, G1, 0, 10, 13.5).box(7, 3, 9, G1, 0, 13.6, 13.6).box(7.4, 1.1, 0.25, DK, 0, 14.2, 18.2).box(5, 2.2, 5, G1, 0, 16.2, 12.5).box(8.6, 0.3, 6, G2, 0, 15.2, 13.4);
  M.cyl(0.24, 0.42, 19, G2, 0, 25, 9.5, {}, 8); for (const s of [-1, 1]) M.cyl(0.14, 0.2, 14, G2, s * 1.5, 22.5, 7.6, { rx: 0.2, rz: s * 0.1 }, 6); M.box(8, 0.16, 0.16, G2, 0, 27.5, 9.5).box(5, 0.16, 0.16, G2, 0, 31, 9.5).box(4.4, 1.3, 0.3, G2, 0, 34, 9.7).cyl(1.2, 1.2, 1.1, G1, 0, 19.6, 11, {}, 12);
  for (const [z, h] of [[0, 8.6], [-15, 8]]) { M.cyl(2, 2.3, h, G1, 0, 5 + h / 2, z, { sz: 1.45, rx: -0.09 }, 14).cyl(2.06, 2.06, 1.2, DK, 0, 5 + h - 0.3, z - 0.4, { sz: 1.45, rx: -0.09 }, 14); }
  M.box(6, 2.6, 30, G1, 0, 6.3, -7).box(6.6, 3.2, 8, G1, 0, 6.6, -27); gun(M, -38, 5, -1); gun(M, -28, 8.2, -1, 0.9);
  for (const s of [-1, 1]) { M.box(1.7, 1.4, 6.4, WH, s * 4.7, 8.2, -4).cyl(0.12, 0.12, 3.6, G2, s * 5.2, 8, -1, {}, 5).cyl(0.12, 0.12, 3.6, G2, s * 5.2, 8, -7, {}, 5); for (let z = -52; z < 54; z += 4) { const w = z > 34 ? 4.4 - (z - 34) * 0.19 : z > 14 ? 5.4 : z < -44 ? 4.6 : 5.5, y = z > 48 ? 10 : z > 14 ? 8.4 : 5; M.box(0.07, 1.1, 0.07, G2, s * w, y + 0.55, z); } }
  M.cyl(0.09, 0.09, 6, G2, 0, 8, -54, {}, 5); return M.geo();
}
/** the barge, the tower, the cab and the device in it (a riveted ball on a cradle, cables down the legs) */
function tower() {
  const M = new MGeo(), H = 46; M.box(26, 5, 40, RU, 0, -0.3, 0).box(26.6, 0.5, 40.6, DK, 0, 2.4, 0); const w = (y) => 5.4 - 3.2 * (y / H);
  for (const [sx, sz] of [[1, 1], [1, -1], [-1, 1], [-1, -1]]) { const a = Math.atan2(3.2, H); M.box(0.5, H, 0.5, G2, sx * (5.4 - 1.6), 2.4 + H / 2, sz * (5.4 - 1.6), { rz: sx * a, rx: -sz * a }); }
  for (let y = 0; y < H - 1; y += 5.7) { const a = w(y), b = w(y + 5.7), L = Math.hypot(a + b, 5.7), an = Math.atan2(5.7, a + b); for (const s of [1, -1]) { M.box(2 * a, 0.22, 0.22, G2, 0, 2.6 + y, s * a).box(0.22, 0.22, 2 * a, G2, s * a, 2.6 + y, 0); M.box(L, 0.14, 0.14, G2, 0, 2.6 + y + 2.85, s * (a + b) / 2, { rz: an }).box(L, 0.14, 0.14, G2, 0, 2.6 + y + 2.85, s * (a + b) / 2, { rz: -an }).box(0.14, 0.14, L, G2, s * (a + b) / 2, 2.6 + y + 2.85, 0, { rx: an }).box(0.14, 0.14, L, G2, s * (a + b) / 2, 2.6 + y + 2.85, 0, { rx: -an }); } }
  const y = 2.4 + H; M.box(8.4, 0.5, 8.4, DK, 0, y + 0.25, 0); for (const [a, b] of [[4, 4], [4, -4], [-4, 4], [-4, -4]]) M.box(0.3, 6.6, 0.3, G2, a, y + 3.6, b); M.box(9.4, 0.5, 9.4, WH, 0, y + 7, 0).box(8, 0.12, 0.12, G2, 0, y + 1.5, 4).box(8, 0.12, 0.12, G2, 0, y + 1.5, -4).box(0.12, 0.12, 8, G2, 4, y + 1.5, 0).box(0.12, 0.12, 8, G2, -4, y + 1.5, 0);
  M.sph(2.6, 0xa9adb0, 0, y + 3.2, 0, {}, 22).cyl(2.68, 2.68, 0.4, DK, 0, y + 3.2, 0, {}, 24).cyl(2.68, 2.68, 0.4, DK, 0, y + 3.2, 0, { rx: Math.PI / 2 }, 24).box(3, 1, 3, DK, 0, y + 0.9, 0); for (let i = 0; i < 12; i++) { const a = i / 12 * 6.283; M.cyl(0.2, 0.2, 0.3, WH, Math.cos(a) * 1.75, y + 3.2 + 1.5, Math.sin(a) * 1.75, {}, 6); }
  for (const s of [-0.5, 0.5]) M.cyl(0.12, 0.12, H, DK, 2.4 + s, 2.4 + H / 2, 3.6, { rz: 0.03 }, 5); M.box(3.2, 2.8, 5, WH, -8, 3.8, -11).box(0.8, 2, 0.1, DK, -8, 3.6, -8.4); for (const [a, b] of [[9, 8], [9, 11], [7, 11], [9, -14]]) M.cyl(0.9, 0.9, 2.2, RU, a, 3.7, b, {}, 10); return M.geo();
}
function launch() { const M = new MGeo(); hull(M, [[-6, 1.6, 1.5, 1.4], [0, 1.9, 1.5, 1.7], [4, 1.3, 1.8, 0.9], [7, 0.05, 2.2, 0.02]], WH, G2); M.box(2.4, 1.7, 3.6, WH, 0, 2.2, -1).box(2.5, 0.6, 0.1, DK, 0, 2.5, 0.85); return M.geo(); }

export class Reel {
  /** (x, z): where the device stands; (dx, dz): the direction from the camera's shore toward it */
  constructor(g, x, z, dx, dz) {
    this.g = g; this.x = x; this.z = z; this.dx = dx; this.dz = dz; this.t = 0; this.hit = -1; const G = this.grp = new THREE.Group(); G.name = 'reel'; g.scene.add(G);
    const mk = (geo, a, d, yaw, sway) => { const m = mmesh(geo), p = this.at(a, d); m.position.set(p[0], SEA, p[1]); m.rotation.order = 'YXZ'; m.rotation.y = yaw; m.userData = { sway, d: Math.hypot(a, d), y: yaw }; m.frustumCulled = false; G.add(m); return m; };
    const wg = warship(), f = Math.atan2(dx, dz); this.tower = mk(tower(), 0, 0, f + 0.5, 0.25);
    /* a = across the view, d = nearer to the camera (metres from the device) */
    this.ships = [mk(wg, -120, 120, f + 1.75, 1), mk(wg, 118, 70, f - 1.35, 1), mk(wg, 250, -30, f - 1.2, 1), mk(wg, -270, -10, f + 1.9, 1), mk(wg, 66, 262, f + 1.25, 1)];
    this.boat = mk(launch(), -26, 190, f + 2.6, 2.4); this.away = this.move();
    { const r = g.renderer, prev = r && r.getRenderTarget(); if (r && g.camera) try { if (g.composer && g.composer.readBuffer) r.setRenderTarget(g.composer.readBuffer); r.compile(G, g.camera, g.scene); } catch (e) { /* the first frame does it */ } finally { r.setRenderTarget(prev); } }
  }
  /** a world point: a across the view, d toward the camera */
  at(a, d) { return [this.x - this.dx * d - this.dz * a, this.z - this.dz * d + this.dx * a]; }
  /** the game's own pleasure boats are not in a test area: they wait out of the picture */
  move() { const E = this.g.ents, L = []; try { E.query(this.x - this.dx * 150, this.z - this.dz * 150, 700, (e) => { if (e.alive && !e.abs && e.k.ai === 'boat') L.push([e, e.y]); }); for (const [e] of L) { e.y = -400; e.ai = 'static'; E.write(e); } } catch (er) { console.error('reel', er); } return L; }
  tick(dt) {
    this.t += dt; const G = this.grp; for (const m of G.children) {
      const u = m.userData, w = 0.012 * u.sway, k = this.hit < 0 ? 0 : Math.max(0, this.hit - u.d / 95), a = k > 0 ? 0.3 * Math.exp(-k * 0.42) * Math.sin(k * 1.9) * Math.min(1, k * 1.5) : 0;   /* the blast's sea reaches it and lays it over */
      m.rotation.z = w * Math.sin(this.t * 0.7 + u.d) + a * Math.min(1, u.sway); m.rotation.x = 0.4 * w * Math.sin(this.t * 0.9 + 2 * u.d) + 0.35 * a; m.position.y = SEA + 0.25 * u.sway * Math.sin(this.t * 0.8 + u.d) + 4 * a;
    }
    const b = this.boat; b.position.x += Math.sin(b.rotation.y) * 5 * dt; b.position.z += Math.cos(b.rotation.y) * 5 * dt; if (this.hit >= 0) this.hit += dt;
  }
  blast() { this.hit = 0; this.tower.visible = false; }
  dispose() {
    if (!this.grp) return; const E = this.g.ents; for (const [e, y] of this.away) if (e.alive && !e.abs) { e.y = y; e.ai = 'boat'; try { E.write(e); } catch (er) { /* that world is gone */ } }
    if (this.grp.parent) this.grp.parent.remove(this.grp); const s = new Set(); this.grp.traverse((o) => { if (o.geometry && !s.has(o.geometry)) { s.add(o.geometry); o.geometry.dispose(); } }); this.grp = null; this.away = [];
  }
}
