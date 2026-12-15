// ---- HOUSE ---- being a person indoors (Survival). When the survivor walks into a building, the part of it above their floor opens like a
// doll's house: walls are cut at chest height, the ceiling, the floors above and the roof are not drawn (nor do they cast shadows), within a
// block of cells around the survivor (a tower is opened locally, a house as a whole). The camera looks in from above over the cut walls; its
// arm ignores what is cut. The survivor bumps into furniture and slides along it. Monster sight is NOT affected: it still uses the real walls.
// Cost: one varying + one discard test in the city and prop shaders, compiled only while the player is a person (DM_CUT define); nothing at all
// in the monster modes.
import * as THREE from 'three';
import { CELL, FH, SLAB, WALL_T } from './building.js';
import { kindBox, COL_R, NO_BLOCK, PLAN, furnishFloor } from './interior.js';
import { damp } from './util.js';

const CUT_H = 1.3;     // the survivor's floor keeps its walls up to this height above the slab
const REACH = 5;       // cells around the survivor that are opened (houses: all of it)
const OFF = 1e6;
const mkU = () => ({ uDmCutBox: { value: new THREE.Vector4(0, 0, 0, 0) }, uDmCutY: { value: OFF } });
export const CUT = { city: mkU(), prop: mkU() };

const VHEAD = '\n#ifdef DM_CUT\nvarying vec3 vDmCutW;\n#endif\n';
const VBODY = '\n#ifdef DM_CUT\n{ vec4 dmP = vec4( transformed, 1.0 );\n#ifdef USE_INSTANCING\ndmP = instanceMatrix * dmP;\n#endif\nvDmCutW = ( modelMatrix * dmP ).xyz; }\n#endif\n';
const FHEAD = '\n#ifdef DM_CUT\nvarying vec3 vDmCutW;\nuniform vec4 uDmCutBox;\nuniform float uDmCutY;\n#endif\n';
const FBODY = '\n#ifdef DM_CUT\nif ( vDmCutW.y > uDmCutY && vDmCutW.x > uDmCutBox.x && vDmCutW.x < uDmCutBox.z && vDmCutW.z > uDmCutBox.y && vDmCutW.z < uDmCutBox.w ) discard;\n#endif\n';
function cutFx(mat, U) {
  if (!mat || mat.userData.dmCut) return mat; mat.userData.dmCut = true; const prev = mat.onBeforeCompile;
  mat.onBeforeCompile = (sh, r) => {
    if (prev) prev.call(mat, sh, r); if (!mat.defines || mat.defines.DM_CUT === undefined) return;
    sh.uniforms.uDmCutBox = U.uDmCutBox; sh.uniforms.uDmCutY = U.uDmCutY;
    sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>' + VHEAD).replace('#include <project_vertex>', '#include <project_vertex>' + VBODY);
    sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>' + FHEAD).replace('#include <clipping_planes_fragment>', '#include <clipping_planes_fragment>' + FBODY);
  };
  const pk = mat.customProgramCacheKey ? mat.customProgramCacheKey.bind(mat) : null;
  mat.customProgramCacheKey = () => (pk ? pk() : '') + (mat.defines && mat.defines.DM_CUT !== undefined ? '|dm-cut' : '');
  return mat;
}
function setDef(mat, on) { if (!mat) return; mat.defines = mat.defines || {}; if ((mat.defines.DM_CUT !== undefined) === on) return; if (on) mat.defines.DM_CUT = ''; else delete mat.defines.DM_CUT; mat.needsUpdate = true; }
let depthMat = null, lamp = null;
const LAMP_I = 24;   // a warm room light that follows the survivor indoors (candela; 0 outdoors, the light stays in the scene so no shader recompiles)
/** switch the cut shaders on for a person player and off otherwise (Game.build calls it before the shader warm-up; indoorTick keeps it in step) */
export function syncIndoor(G) {
  const C = G.city, E = G.ents; if (!C || !C.mat || !E || !E.propMat) return false; const on = !!(G.player && G.player.human);
  if (PLAN.walk !== on) { PLAN.walk = on; for (const b of C.buildings) if (b.furn) for (let y = 0; y < b.furn.length; y++) if (!b.furnDone[y]) b.furn[y] = null; }   /* plans not yet furnished are redone with / without the walk check */
  if (!C._planWarm) { C._planWarm = 1; const t0 = performance.now(); for (const b of C.buildings) { if (performance.now() - t0 > 30) break; if (b.rooms && b.rooms.length) for (let y = 0; y < Math.min(2, b.ny); y++) furnishFloor(b, y); } }   /* warm the planner's JIT at load (results discarded), so the first floors a monster opens do not hitch */
  if (C._cutOn === on && E._cutOn === on) return on;
  cutFx(C.mat, CUT.city); cutFx(E.propMat, CUT.prop); setDef(C.mat, on); setDef(E.propMat, on);
  if (on && !depthMat) { depthMat = cutFx(new THREE.MeshDepthMaterial({ depthPacking: THREE.RGBADepthPacking }), CUT.city); setDef(depthMat, true); }
  C.cutDepth = on ? depthMat : null; for (const b of C.buildings) for (const m of b.meshes) if (m) m.customDepthMaterial = on ? depthMat : undefined;
  if (on && !lamp) { lamp = new THREE.PointLight(0xffdcb0, 0, 15, 1.6); lamp.castShadow = false; } if (lamp) { if (on && G.scene && lamp.parent !== G.scene) G.scene.add(lamp); else if (!on && lamp.parent) lamp.parent.remove(lamp); lamp.intensity = 0; }
  C._cutOn = on; E._cutOn = on; C.cutB = null; CUT.city.uDmCutY.value = CUT.prop.uDmCutY.value = OFF; return on;
}

// which building / floor is the survivor in (or at the street door of)
const _nb = [];
function locate(G, P, prev) {
  const C = G.city; let hit = null;
  for (const b of C.nearBuildings(P.x, P.z, 1.5, _nb)) {
    const lx = P.x - b.x0, lz = P.z - b.z0, f = Math.floor((P.y + 0.4 - b.baseY) / FH); if (f < 0 || f >= b.ny) continue;
    const W = b.nx * CELL, D = b.nz * CELL; let ok = false;
    if (lx > 0 && lz > 0 && lx < W && lz < D) ok = b.has(Math.floor(lx / CELL), f, Math.floor(lz / CELL));
    else if (lx > 0 && lx < W && lz > -1.5 && lz < D + 1.5) { const cx = Math.floor(lx / CELL), j = lz <= 0 ? 0 : b.nz, t = b.wz[b.wzi(cx, f, j)]; ok = (t & 127) === WALL_T.DOOR && b.has(cx, f, j ? b.nz - 1 : 0); }   // in front of a street door
    else if (lz > 0 && lz < D && lx > -1.5 && lx < W + 1.5) { const cz = Math.floor(lz / CELL), i = lx <= 0 ? 0 : b.nx, t = b.wx[b.wxi(i, f, cz)]; ok = (t & 127) === WALL_T.DOOR && b.has(i ? b.nx - 1 : 0, f, cz); }
    if (ok) { hit = { b, f }; if (prev && prev.b === b) return hit; }
  }
  return hit;
}

const S = { cur: null, y: OFF, py: OFF, k: 0 };
/** per frame from Game.updateCamera: finds the survivor's building, animates the cut, returns the camera blend 0..1 (0 = ordinary chase camera) */
export function indoorTick(G, dt) {
  const P = G.player, C = G.city; if (!C || !C.mat) return 0;
  if (!syncIndoor(G)) { S.cur = null; S.k = 0; S.y = OFF; return 0; }
  const live = P && P.alive && !P.dead; const at = live ? locate(G, P, S.cur) : null;
  if (at) {
    const b = at.b, f = at.f, top = b.topY + 2;
    if (!S.cur || S.cur.b !== b) { S.y = S.py = top; }   // a new building opens from the top down
    S.cur = at;
    const cx = Math.floor((P.x - b.x0) / CELL), cz = Math.floor((P.z - b.z0) / CELL);
    const bx0 = b.x0 + Math.max(0, cx - REACH) * CELL, bz0 = b.z0 + Math.max(0, cz - REACH) * CELL, bx1 = b.x0 + Math.min(b.nx, cx + REACH + 1) * CELL, bz1 = b.z0 + Math.min(b.nz, cz + REACH + 1) * CELL;
    const e = (v, edge) => (Math.abs(v - edge) < 0.01 ? 1.3 : 0);   // a cut that reaches the facade also takes its canopy / awning / balcony / eaves
    CUT.city.uDmCutBox.value.set(bx0 - e(bx0, b.x0), bz0 - e(bz0, b.z0), bx1 + e(bx1, b.x1), bz1 + e(bz1, b.z1)); CUT.prop.uDmCutBox.value.set(bx0 + 0.02, bz0 + 0.02, bx1 - 0.02, bz1 - 0.02);
    const ty = b.baseY + f * FH + SLAB + CUT_H, tpy = b.baseY + (f + 1) * FH + 0.12;
    S.y = damp(S.y, ty, 9, dt); S.py = damp(S.py, tpy, 9, dt); if (Math.abs(S.y - ty) < 0.01) S.y = ty;
    S.k = Math.min(1, S.k + dt / 0.45);
    C.cutB = b; C.cutY = S.y; C.cutBox = CUT.city.uDmCutBox.value;
  } else if (S.cur) {
    const b = S.cur.b, top = b.topY + 2; S.y = damp(S.y, top, 7, dt) + dt * 4; S.py = damp(S.py, top, 7, dt) + dt * 4; S.k = Math.max(0, S.k - dt / 0.35);
    C.cutY = S.y; if (S.y >= top - 0.05 && S.k <= 0) { S.cur = null; S.y = S.py = OFF; C.cutB = null; }
  }
  CUT.city.uDmCutY.value = S.y; CUT.prop.uDmCutY.value = S.py;
  const k = S.k, ks = k * k * (3 - 2 * k);
  if (lamp) { lamp.intensity = LAMP_I * ks; if (S.cur && P) { const ly = S.cur.b.baseY + S.cur.f * FH + SLAB + 2.5; if (lamp.intensity > 0 && lamp.position.distanceToSquared(P) < 400) { lamp.position.x = damp(lamp.position.x, P.x, 6, dt); lamp.position.z = damp(lamp.position.z, P.z, 6, dt); lamp.position.y = damp(lamp.position.y, ly, 6, dt); } else lamp.position.set(P.x, ly, P.z); } }
  return ks;
}
/** is the survivor indoors right now (the building, the floor) */
export function indoorAt() { return S.cur; }

/** the survivor against the furniture of furnished floors: oriented boxes (round pieces as circles), pushed out with sliding; chairs are brushed past */
export function furnCollide(G, p, r, feetY) {
  const E = G.ents; if (!E || !E.query) return false; let hit = false;
  E.query(p.x, p.z, r + 2.6, (e) => {
    if (!e.furn || !e.alive || e.abs || e.phys || NO_BLOCK[e.k.name] || (e.top && e.top.s === 2)) return;
    const kb = kindBox(e.k.name), s = e.s || 1; if (feetY > e.y + kb.h * s - 0.12 || feetY + 1.6 < e.y) return;   // jumped over it / another floor
    const cr = COL_R[e.k.name];
    if (cr) { const dx = p.x - e.x, dz = p.z - e.z, d = Math.hypot(dx, dz), rr = cr * s + r; if (d < rr) { const k = d > 1e-4 ? rr / d : 0; p.x = d > 1e-4 ? e.x + dx * k : e.x + rr; p.z = d > 1e-4 ? e.z + dz * k : p.z; hit = true; } return; }
    const c = Math.cos(e.yaw), sn = Math.sin(e.yaw), ox = e.x + (kb.lx * c + kb.lz * sn) * s, oz = e.z + (-kb.lx * sn + kb.lz * c) * s, hx = kb.hx * s, hz = kb.hz * s;
    const dx = p.x - ox, dz = p.z - oz, qx = dx * c - dz * sn, qz = dx * sn + dz * c;
    if (Math.abs(qx) > hx + r || Math.abs(qz) > hz + r) return;
    const nx = Math.max(-hx, Math.min(hx, qx)), nz = Math.max(-hz, Math.min(hz, qz)); let ux = qx - nx, uz = qz - nz; const d2 = ux * ux + uz * uz; let mx, mz;
    if (d2 > 1e-8) { const d = Math.sqrt(d2); if (d >= r) return; mx = nx + ux / d * r; mz = nz + uz / d * r; }
    else { const px = hx - Math.abs(qx), pz = hz - Math.abs(qz); if (px < pz) { mx = Math.sign(qx || 1) * (hx + r); mz = qz; } else { mx = qx; mz = Math.sign(qz || 1) * (hz + r); } }
    p.x = ox + mx * c + mz * sn; p.z = oz - mx * sn + mz * c; hit = true;
  });
  return hit;
}
