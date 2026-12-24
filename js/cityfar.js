// SPEED (round 31): one draw call per city block. A house has two or three meshes (its lower floors with every room inside, the shell of the floors above); for a block a little way off the hero the
// OUTSIDE of all its untouched houses is one mesh. The outside comes from the same mesher (Building.meshRange, shell mode), so nothing changes to the eye. A house that is rebuilt for any reason
// (a bite, a fire, a blackout, a hero climbing inside) leaves the merged mesh for good and is drawn by its own meshes again.
// The merged meshes are made in the background, a house or two per frame, once the city itself stands. Not on phones (memory).
import * as THREE from 'three';
import { SEC, unpack } from './building.js';
import { LO } from './model_fx.js';
import { UNIT } from './util.js';

const CELL_M = 84;       /* m: size of a merged cell */
const BUDGET = 1.2;      /* ms per frame for making them */

export class CityFar {
  constructor(city) {
    this.city = city; this.on = !LO; this.ver = -1; this.cells = []; this.of = new Map(); this.i = 0; this.done = false; this.flip = 0; if (!this.on) return; const m = new Map();
    for (const b of city.buildings) { const k = Math.floor(b.cx / CELL_M) * 1000 + Math.floor(b.cz / CELL_M); let c = m.get(k); if (!c) m.set(k, (c = { bs: [], at: [], live: [], parts: [], q: 0, mesh: null, far: false, x0: 1e9, x1: -1e9, z0: 1e9, z1: -1e9 })); c.bs.push(b); this.of.set(b, c); c.x0 = Math.min(c.x0, b.x0); c.x1 = Math.max(c.x1, b.x1); c.z0 = Math.min(c.z0, b.z0); c.z1 = Math.max(c.z1, b.z1); }
    this.cells = [...m.values()];
  }
  whole(b) { return b.count === b.initialCount && b.count > 0 && !b.dirty.size && !b.shellDirty && !b.glass && !b.noFar && !!b.meshes[0] && !!b.meshes[0].parent; }
  /** the outside of one house: its shell as it is, and the lower floors meshed as a shell too */
  part(b) {
    const parts = []; for (let s = 0; s < b.sections; s++) if (b.full[s]) { let e = s; while (e + 1 < b.sections && b.full[e + 1]) e++; parts.push(b.buildOutside(s * SEC, Math.min(b.ny, (e + 1) * SEC))); s = e; }
    const sh = b.meshes[b.sections], g = sh && sh.visible && sh.geometry; if (g && g.index) parts.push({ P: g.attributes.position.array, N: unpack(g.attributes.normal), U: g.attributes.uv.array, C: unpack(g.attributes.color), I: g.index.array, vc: g.attributes.position.count }); return parts;
  }
  make(c) {
    let nv = 0, ni = 0; for (const ps of c.parts) if (ps) for (const p of ps) { nv += p.vc; ni += p.I.length; } if (!ni) { c.parts = []; c.empty = true; return; }
    const P = new Float32Array(nv * 3), U = new Float32Array(nv * 2), N = new Int8Array(nv * 4), C = new Uint16Array(nv * 4), I = nv > 65000 ? new Uint32Array(ni) : new Uint16Array(ni); let v = 0, q = 0;
    c.bs.forEach((b, i) => {
      const s = q; if (c.parts[i]) for (const p of c.parts[i]) { P.set(p.P, v * 3); U.set(p.U, v * 2); for (let k = 0; k < p.vc; k++) { const o = (v + k) * 4, k3 = k * 3; for (let j = 0; j < 3; j++) { N[o + j] = Math.round(p.N[k3 + j] * 127); C[o + j] = Math.min(65535, Math.round(p.C[k3 + j] * 65535)); } } for (let k = 0; k < p.I.length; k++) I[q + k] = p.I[k] + v; v += p.vc; q += p.I.length; }
      c.at[i] = [s, q - s];
    });
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(P, 3)); g.setAttribute('normal', new THREE.InterleavedBufferAttribute(new THREE.InterleavedBuffer(N, 4), 3, 0, true)); g.setAttribute('uv', new THREE.BufferAttribute(U, 2)); g.setAttribute('color', new THREE.InterleavedBufferAttribute(new THREE.InterleavedBuffer(C, 4), 3, 0, true)); g.setIndex(new THREE.BufferAttribute(I, 1)); g.computeBoundingSphere(); g.computeBoundingBox();
    const m = (c.mesh = new THREE.Mesh(g, this.city.mat)); m.name = 'cityFar'; m.receiveShadow = true; m.castShadow = false; m.visible = false; this.city.group.add(m); c.parts = []; this.ver = -1;
  }
  work() {
    const C = this.city; if (this.done || C.queue.length) return; const t0 = performance.now();
    while (this.i < this.cells.length) {
      const c = this.cells[this.i]; if (c.q < c.bs.length) { const b = c.bs[c.q], ok = this.whole(b); c.live[c.q] = ok; c.parts[c.q] = ok ? this.part(b) : null; b.revFar = b.rev | 0; c.q++; } else { this.make(c); this.i++; }
      if (performance.now() - t0 > BUDGET) return;
    }
    this.done = true;
  }
  drop(c, i) { const [s, n] = c.at[i]; c.live[i] = false; if (!n) return; const ix = c.mesh.geometry.index; ix.array.fill(0, s, s + n); ix.addUpdateRange(s, n); ix.needsUpdate = true; }
  show(c, far) { this.flip++; c.far = far; c.mesh.visible = far; c.bs.forEach((b, i) => { if (!c.live[i]) return; for (const m of b.meshes) if (m) { if (far) { if (m.visible) { m.visible = false; m.userData.farOff = 1; } } else if (m.userData.farOff) { m.visible = true; m.userData.farOff = 0; } } }); }
  back(b) { for (const m of b.meshes) if (m && m.userData.farOff) { m.userData.farOff = 0; if (b.count > 0) m.visible = true; } }
  /** once per frame, before the view is drawn: x, z = the hero, R its radius (world units) */
  frame(x, z, R, world, coarse) {
    if (!this.on || this.off) return; this.work(); const C = this.city, v = C.meshV | 0, mode = C.shadowMode, chk = v !== this.ver; this.ver = v;
    const near = Math.max(30 * UNIT.u + 2.5 * R, mode === 'near' && !coarse ? 0.75 * (world.shadowS || 47) : 0), cast = mode === 'all' && !coarse && !(C.shadowBox && C.shadowBox.mixed), f0 = this.flip;
    for (const c of this.cells) {
      if (!c.mesh) continue;
      if (chk) for (let i = 0; i < c.bs.length; i++) { const b = c.bs[i]; if (c.live[i] && ((b.rev | 0) !== b.revFar || b.count !== b.initialCount || b.noFar)) { this.drop(c, i); this.back(b); } }
      const d = Math.max(c.x0 - x, x - c.x1, c.z0 - z, z - c.z1, 0), far = c.far ? d > near * 0.85 : d > near; if (far !== c.far) this.show(c, far); c.mesh.castShadow = cast;
    }
    if (this.flip !== f0 && C.shadowBox && C.shadowBox.mixed) C.shadowBox.frame(world);
  }
  /** every house is drawn by its own meshes again (the city is handed over to the next bigger world) */
  release() { if (this.off) return; this.off = true; for (const c of this.cells) { if (c.mesh) { if (c.far) this.show(c, false); c.mesh.visible = false; this.city.group.remove(c.mesh); c.mesh.geometry.dispose(); c.mesh = null; } c.parts = []; } this.cells.length = 0; }
}
