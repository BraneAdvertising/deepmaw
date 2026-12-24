// SPEED (round 31). What the camera cannot tell apart is not worth drawing.
//   * CityShadow: in the shadow maps an undamaged building is a few plain boxes (one per run of floors with the same outline, a prism for a pitched roof) instead of its whole mesh with every room
//     and window reveal. All of them are ONE mesh, drawn in one call. The far shadow map (js/atmos.js) always uses them; the sharp map only when one of its texels is larger than TEXEL, i.e. when
//     the hero is big. A building that lost a single cell casts with its real mesh again.
//   * drawOrder: opaque things from the most likely in front to the most likely behind (houses, small things, ground, terrain, sky). The ground is the biggest surface of a city and mostly
//     covered: drawn last it is only shaded where it is seen (14-24 % of a frame).
import * as THREE from 'three';
import { CELL, FH } from './building.js';
import { UNIT } from './util.js';

/** group: things only the shadow passes see (Entities.castOnly) */
export const CAST = { group: null };
const TEXEL = 0.2;   /* m per texel of the sharp map from which boxes are as good as houses */
const MIX = 0.07;    /* the same for blocks a little way off */
const IN = 0.06;     /* m: the boxes sit a little inside the walls, so that no wall shades itself */

function outline(b, P, N) {   // boxes and roof prisms of one building -> triangles (position, normal)
  const tri = (a, c, d, n) => { for (const v of [a, c, d]) { P.push(v[0], v[1], v[2]); N.push(n[0], n[1], n[2]); } };
  const quad = (a, c, d, e, n) => { tri(a, c, d, n); tri(a, d, e, n); };
  const box = (x0, y0, z0, x1, y1, z1) => {
    quad([x0, y0, z1], [x1, y0, z1], [x1, y1, z1], [x0, y1, z1], [0, 0, 1]); quad([x1, y0, z0], [x0, y0, z0], [x0, y1, z0], [x1, y1, z0], [0, 0, -1]);
    quad([x1, y0, z1], [x1, y0, z0], [x1, y1, z0], [x1, y1, z1], [1, 0, 0]); quad([x0, y0, z0], [x0, y0, z1], [x0, y1, z1], [x0, y1, z0], [-1, 0, 0]);
    quad([x0, y1, z1], [x1, y1, z1], [x1, y1, z0], [x0, y1, z0], [0, 1, 0]); quad([x0, y0, z0], [x1, y0, z0], [x1, y0, z1], [x0, y0, z1], [0, -1, 0]);
  };
  const F = b.foot || [], full = [0, 0, b.nx, b.nz], at = (y) => F[y] || full;
  for (let y = 0; y < b.ny;) {
    const f = at(y); let e = y + 1; while (e < b.ny) { const h = at(e); if (h[0] !== f[0] || h[1] !== f[1] || h[2] !== f[2] || h[3] !== f[3]) break; e++; }
    box(b.x0 + f[0] * CELL + IN, b.baseY + (y ? y * FH - 0.2 : -1), b.z0 + f[1] * CELL + IN, b.x0 + f[2] * CELL - IN, b.baseY + e * FH + (b.pitched && e === b.ny ? 0 : 0.25), b.z0 + f[3] * CELL - IN); y = e;
  }
  const top = b.baseY + b.ny * FH;
  if (b.pitched) {
    const h = b.ridgeH - IN, x0 = b.x0 + IN, x1 = b.x1 - IN, z0 = b.z0 + IN, z1 = b.z1 - IN, y = top - 0.1, cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
    if (b.nx >= b.nz) { const k = 1 / Math.hypot(h, (z1 - z0) / 2), a = h * k, c = (z1 - z0) / 2 * k; quad([x0, y, z1], [x1, y, z1], [x1, top + h, cz], [x0, top + h, cz], [0, c, a]); quad([x1, y, z0], [x0, y, z0], [x0, top + h, cz], [x1, top + h, cz], [0, c, -a]); tri([x1, y, z1], [x1, y, z0], [x1, top + h, cz], [1, 0, 0]); tri([x0, y, z0], [x0, y, z1], [x0, top + h, cz], [-1, 0, 0]); }
    else { const k = 1 / Math.hypot(h, (x1 - x0) / 2), a = h * k, c = (x1 - x0) / 2 * k; quad([x1, y, z1], [x1, y, z0], [cx, top + h, z0], [cx, top + h, z1], [a, c, 0]); quad([x0, y, z0], [x0, y, z1], [cx, top + h, z1], [cx, top + h, z0], [-a, c, 0]); tri([x0, y, z1], [x1, y, z1], [cx, top + h, z1], [0, 0, 1]); tri([x1, y, z0], [x0, y, z0], [cx, top + h, z0], [0, 0, -1]); }
  }
  const t = b.roofTier && b.roofTier(); if (t) box(b.x0 + (t.cx - t.r) * CELL + IN, top, b.z0 + (t.cz - t.r) * CELL + IN, b.x0 + (t.cx + t.r + 1) * CELL - IN, top + t.h, b.z0 + (t.cz + t.r + 1) * CELL - IN);
}

export class CityShadow {
  constructor(city) {
    this.city = city; this.bs = city.buildings.slice(); /* a chapter may take houses out of the city's own list */ this.coarse = false; this.ver = -1; this.mode = ''; this.at = []; this.real = new Uint8Array(this.bs.length); this.nReal = 0; this.mixed = false; this.on = new Uint8Array(this.bs.length).fill(1); this.flip = -1; const P = [], N = [];
    for (const b of this.bs) { const s = P.length / 3; outline(b, P, N); this.at.push([s, P.length / 3 - s]); }
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(new Float32Array(P), 3)); g.setAttribute('normal', new THREE.BufferAttribute(new Float32Array(N), 3)); this.geo = g; this.src = g.attributes.position.array.slice();
    const m = (this.mesh = new THREE.Mesh(g, new THREE.MeshBasicMaterial())); m.name = 'cityShadow'; m.frustumCulled = false; m.visible = false; m.castShadow = false; m.receiveShadow = false; city.group.add(m);
    /* the far map (js/atmos.js) draws houses through boxes alone and is drawn seldom, so it has a set of its own in which EVERY undamaged house stands, whatever the sharp map uses at that moment (userData.bld: Air.hide lets it cast there) */
    const fg = new THREE.BufferGeometry(); fg.setAttribute('position', new THREE.BufferAttribute(this.src.slice(), 3)); fg.setAttribute('normal', g.attributes.normal); const f = (this.far = new THREE.Mesh(fg, m.material)); f.name = 'cityShadowFar'; f.frustumCulled = false; f.visible = false; f.userData.bld = 1; f.castShadow = false; f.receiveShadow = false; city.group.add(f);
  }
  /** the boxes are shown to the shadow passes alone: they become visible when a shadow map is set up (after the camera's own list was made) and are hidden again once the frame is drawn */
  hook(light) { const sh = light && light.shadow; if (!sh || sh._dmProxy === this) return; const had = !!sh._dmProxy; sh._dmProxy = this; if (had) return; /* a match on the same world: the hook is there and asks _dmProxy; hooking anew lost what Air (js/atmos.js) had put round it, and with it the far shadows after a restart */ const up = sh.updateMatrices; sh.updateMatrices = (l) => { if (sh._dmProxy && !sh._dmProxy.off) { sh._dmProxy.mesh.visible = !light.userData.far; sh._dmProxy.far.visible = !!light.userData.far; const t = CAST.group; if (t) t.visible = true; } up.call(sh, l); }; }
  after() { this.mesh.visible = this.far.visible = false; if (CAST.group) CAST.group.visible = false; }
  /** once per frame, before the view is drawn */
  frame(world) {
    if (this.off) return; const C = this.city; this.hook(world.sun); this.hook(world.farSun);
    const texel = 2 * (world.shadowS || 47) / Math.max(1, world.sun.shadow.mapSize.x) / UNIT.u, coarse = C.shadowMode !== 'off' && texel > (this.coarse ? TEXEL * 0.9 : TEXEL);
    /* between the two: near the hero every house casts with its own mesh, the blocks a little way off (drawn as one mesh, js/cityfar.js) cast as boxes */
    const F = C.farMesh, mixed = !coarse && !!F && F.on && !F.off && C.shadowMode === 'all' && texel > (this.mixed ? MIX * 0.9 : MIX);
    if (coarse === this.coarse && mixed === this.mixed && (!mixed || F.flip === this.flip) && this.ver === (C.meshV | 0) && this.mode === C.shadowMode) return; this.mixed = mixed; this.flip = F ? F.flip : 0;
    this.coarse = coarse; this.ver = C.meshV | 0; this.mode = C.shadowMode; this.mesh.castShadow = coarse || mixed; let lo = 1e9, hi = -1;
    for (let i = 0; i < this.at.length; i++) {
      const b = this.bs[i]; if (!this.real[i] && b.count < b.initialCount) { this.real[i] = 1; this.nReal++; const [s, n] = this.at[i], at = this.far.geometry.attributes.position; at.array.fill(0, s * 3, (s + n) * 3); at.addUpdateRange(s * 3, n * 3); at.needsUpdate = true; }
      { const c = mixed ? F.of.get(b) : null, on = !this.real[i] && (!mixed || !!(c && c.far)) ? 1 : 0; if (on !== this.on[i]) { this.on[i] = on; const [s, n] = this.at[i], a = this.geo.attributes.position.array; if (on) a.set(this.src.subarray(s * 3, (s + n) * 3), s * 3); else a.fill(0, s * 3, (s + n) * 3); lo = Math.min(lo, s); hi = Math.max(hi, s + n); } }
      const real = this.real[i]; for (const m of b.meshes) if (m) { m.userData.bld = real ? 1 : 0; if (this.mode === 'near') { if (coarse && !real) m.castShadow = false; } else m.castShadow = this.mode === 'all' && (!coarse || !!real); }
    }
    if (hi > 0) { const at = this.geo.attributes.position; /* ranges add up until the card has them */ at.addUpdateRange(lo * 3, (hi - lo) * 3); at.needsUpdate = true; }
  }
  /** may the mesh of building i cast into the sharp map? (City.updateShadowCasters asks) */
  boxed(b) { return this.coarse && !this.off && !(b.count < b.initialCount); }
  /** give every mesh its own shadow back (the city is handed over to the next bigger world) */
  release() { if (this.off) return; this.off = true; this.mesh.visible = this.far.visible = false; this.mesh.castShadow = false; for (const b of this.bs) for (const m of b.meshes) if (m) { m.userData.bld = 1; m.castShadow = true; } this.city.group.remove(this.mesh); this.city.group.remove(this.far); this.far.geometry.dispose(); this.geo.dispose(); this.mesh.material.dispose(); }
}

const LATE = { props: 3, ground: 5, terrain: 6 };
/** opaque draw order of a city or a sea world; called when a world is built and when the quality changes */
export function drawOrder(g) {
  const C = g.city, W = g.world; if (C && C.groundMesh) C.groundMesh.renderOrder = LATE.ground; if (C && C.groundMeshes) for (const m of C.groundMeshes) if (m && m.isObject3D && !(m.material && m.material.transparent)) m.renderOrder = LATE.ground;
  if (W && W.terrainMeshes) for (const m of W.terrainMeshes) if (m && !(m.material && m.material.transparent)) m.renderOrder = LATE.terrain;
}
export const PROP_ORDER = LATE.props;
