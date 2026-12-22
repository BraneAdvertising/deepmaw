// ---- HOUSE ---- being a person indoors (Survival). The camera keeps the ordinary over-the-shoulder chase angle indoors (so you can look out of a
// window or peek round a door frame): its arm is shortened to fit under the ceiling of the survivor's floor and nudged over the right shoulder, and
// whatever stands between the camera and the survivor (walls, furniture, a slab when the arm rises through a stairwell) is cut away by a tapered
// capsule from the camera to just short of the survivor. Walls beyond the survivor (the window you look out of) are never cut. The survivor bumps
// into furniture and slides along it. Monster sight is NOT affected: it still uses the real walls (glass panes do not hide you, see Building.rayBlocked).
// Cost: one varying + a point-to-segment test in the city / prop / glass shaders, compiled only while the player is a person (DM_CUT define); nothing
// at all in the monster modes. Shadows are not cut (walls and roofs keep casting them; a warm lamp follows the survivor indoors).
import * as THREE from 'three';
import { CELL, FH, SLAB, WALL_T } from './building.js';
import { kindBox, COL_R, NO_BLOCK, PLAN, furnishFloor } from './interior.js';
import { damp, clamp, lerp } from './util.js';
import { LO } from './model_fx.js';

const ARM = 3.3;       // indoor camera arm (m, x the user's zoom)
const SHOULDER = 0.42; // sideways offset of the indoor camera and its look point (m): over the right shoulder
const mkU = () => ({ uDmCutA: { value: new THREE.Vector4(0, 0, 0, 0) }, uDmCutB: { value: new THREE.Vector4(0, 0, 0, 0) } });   // capsule ends (xyz) and radii (w); radius 0 = no cut
export const CUT = { city: mkU(), prop: mkU() };
/* DM_CUT 1: the capsule above (a person indoors). DM_CUT 2 (monsters, js/camarm.js): one building is open in front of the hero: inside the box A.xyz .. B.xyz whatever is nearer to the camera than A.w metres (view depth) is not drawn; B.w: the width of the dithered edge */

const VHEAD = '\n#ifdef DM_CUT\nvarying vec3 vDmCutW;\n#endif\n';
const VBODY = '\n#ifdef DM_CUT\n{ vec4 dmP = vec4( transformed, 1.0 );\n#ifdef USE_INSTANCING\ndmP = instanceMatrix * dmP;\n#endif\nvDmCutW = ( modelMatrix * dmP ).xyz; }\n#endif\n';
const FHEAD = '\n#ifdef DM_CUT\nvarying vec3 vDmCutW;\nuniform vec4 uDmCutA;\nuniform vec4 uDmCutB;\n#endif\n';
const FBODY = '\n#ifdef DM_CUT\n#if DM_CUT == 2\nif ( uDmCutA.w > 0.0 && all( greaterThan( vDmCutW, uDmCutA.xyz ) ) && all( lessThan( vDmCutW, uDmCutB.xyz ) ) ) { float dmN = fract( 52.9829189 * fract( dot( gl_FragCoord.xy, vec2( 0.06711056, 0.00583715 ) ) ) ); if ( vViewPosition.z < uDmCutA.w - dmN * uDmCutB.w ) discard; }\n#else\n{ vec3 dmAB = uDmCutB.xyz - uDmCutA.xyz, dmAP = vDmCutW - uDmCutA.xyz; float dmT = clamp( dot( dmAP, dmAB ) / max( dot( dmAB, dmAB ), 1e-4 ), 0.0, 1.0 ); vec3 dmQ = dmAP - dmAB * dmT; float dmR = mix( uDmCutA.w, uDmCutB.w, dmT ); if ( dot( dmQ, dmQ ) < dmR * dmR ) discard; }\n#endif\n#endif\n';
export function cutFx(mat, U = CUT.city) {
  if (!mat || mat.userData.dmCut) return mat; mat.userData.dmCut = true; const prev = mat.onBeforeCompile;
  mat.onBeforeCompile = (sh, r) => {
    if (prev) prev.call(mat, sh, r); if (!mat.defines || mat.defines.DM_CUT === undefined) return;
    sh.uniforms.uDmCutA = U.uDmCutA; sh.uniforms.uDmCutB = U.uDmCutB;
    sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>' + VHEAD).replace('#include <project_vertex>', '#include <project_vertex>' + VBODY);
    sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>' + FHEAD).replace('#include <clipping_planes_fragment>', '#include <clipping_planes_fragment>' + FBODY);
  };
  const pk = mat.customProgramCacheKey ? mat.customProgramCacheKey.bind(mat) : null;
  mat.customProgramCacheKey = () => (pk ? pk() : '') + (mat.defines && mat.defines.DM_CUT !== undefined ? '|dm-cut' + mat.defines.DM_CUT : '');
  return mat;
}
export function setDef(mat, on) { if (!mat) return; on = +on; mat.defines = mat.defines || {}; if ((mat.defines.DM_CUT || 0) === on) return; if (on) mat.defines.DM_CUT = on; else delete mat.defines.DM_CUT; mat.needsUpdate = true; }
let lamp = null;
const LAMP_I = 7;   // a warm room light that follows the survivor indoors (candela; 0 outdoors, the light stays in the scene so no shader recompiles)
/** switch the cut shaders on for a person player and off otherwise (Game.build calls it before the shader warm-up; indoorTick keeps it in step) */
export function syncIndoor(G) {
  const C = G.city, E = G.ents; if (!C || !C.mat || !E || !E.propMat) return false; const on = !!(G.player && G.player.human), mode = on ? 1 : LO || !G.Q || G.Q.mobile || G.quality === 'low' || G.attract ? 0 : 2;
  if (PLAN.walk !== on) { PLAN.walk = on; for (const b of C.buildings) if (b.furn) for (let y = 0; y < b.furn.length; y++) if (!b.furnDone[y]) b.furn[y] = null; }   /* plans not yet furnished are redone with / without the walk check */
  if (!C._planWarm) { C._planWarm = 1; const t0 = performance.now(); for (const b of C.buildings) { if (performance.now() - t0 > 30) break; if (b.rooms && b.rooms.length) for (let y = 0; y < Math.min(2, b.ny); y++) furnishFloor(b, y); } }   /* warm the planner's JIT at load (results discarded), so the first floors a monster opens do not hitch */
  if (C._cutOn === mode && E._cutOn === mode) return on;
  cutFx(C.mat, CUT.city); cutFx(E.propMat, CUT.prop); setDef(C.mat, mode); setDef(E.propMat, mode); if (C.glassMat) { cutFx(C.glassMat, CUT.city); setDef(C.glassMat, on); }
  C.cutDepth = null; for (const b of C.buildings) { for (const m of b.meshes) if (m) m.customDepthMaterial = undefined; if (!on && b.glass) { b.glass = 0; for (let s = 0; s < b.sections; s++) if (b.full[s] && b.meshes[s]) b.dirty.add(s); } }
  if (on && C.glassMat && !C._glassWarm && C.group) { const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute([0, -400, 0, 0.01, -400, 0, 0, -400, 0.01], 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute([0, 1, 0, 0, 1, 0, 0, 1, 0], 3)); g.setAttribute('color', new THREE.Float32BufferAttribute([1, 1, 1, 1, 1, 1, 1, 1, 1], 3)); C._glassWarm = new THREE.Mesh(g, C.glassMat); C.group.add(C._glassWarm); }   /* the glass shader is compiled by the build's warm-up, not by the first pane */
  if (on && !lamp) { lamp = new THREE.PointLight(0xffdcb0, 0, 15, 1.6); lamp.castShadow = false; } if (lamp) { if (on && G.scene && lamp.parent !== G.scene) G.scene.add(lamp); else if (!on && lamp.parent) lamp.parent.remove(lamp); lamp.intensity = 0; }
  C._cutOn = mode; E._cutOn = mode; C.cutB = null; noCut(); return on;
}
function noCut() { for (const U of [CUT.city, CUT.prop]) { U.uDmCutA.value.w = 0; U.uDmCutB.value.w = 0; } }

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

const S = { cur: null, k: 0 };
/** per frame from Game.updateCamera: finds the survivor's building and floor, returns the indoor blend 0..1 (0 = ordinary chase camera) */
export function indoorTick(G, dt) {
  const P = G.player, C = G.city; if (!C || !C.mat) return 0;
  if (!syncIndoor(G)) { S.cur = null; S.k = 0; return 0; }
  const live = P && P.alive && !P.dead; const at = live ? locate(G, P, S.cur) : null;
  glazeTick(G, dt);
  if (at) { S.cur = at; S.k = Math.min(1, S.k + dt / 0.45); }
  else if (S.cur) { S.k = Math.max(0, S.k - dt / 0.35); if (S.k <= 0) S.cur = null; }
  const k = S.k, ks = k * k * (3 - 2 * k);
  if (lamp) { lamp.intensity = LAMP_I * ks; if (S.cur && P) { const ly = S.cur.b.baseY + S.cur.f * FH + SLAB + 2.5; if (lamp.intensity > 0 && lamp.position.distanceToSquared(P) < 400) { lamp.position.x = damp(lamp.position.x, P.x, 6, dt); lamp.position.z = damp(lamp.position.z, P.z, 6, dt); lamp.position.y = damp(lamp.position.y, ly, 6, dt); } else lamp.position.set(P.x, ly, P.z); } }
  return ks;
}
/* ---- HOUSE ---- buildings within GLAZE_IN m of the survivor get real glass in their windows (their full sections are re-meshed with openings + panes); past GLAZE_OUT m they go back to painted windows */
const GLAZE_IN = 45, GLAZE_OUT = 75;
function glazeTick(G, dt) {
  const C = G.city, P = G.player; if (!P || !C.glassMat) return; S.gT = (S.gT || 0) - dt; if (S.gT > 0) return; S.gT = 0.2; let n = 0;
  for (const b of C.buildings) { if (b.count <= 0) continue; const d = Math.max(b.x0 - P.x, 0, P.x - b.x1, b.z0 - P.z, P.z - b.z1), want = b.glass ? d < GLAZE_OUT : d < GLAZE_IN; if (want === !!b.glass) continue;
    b.glass = want ? 1 : 0; for (let s = 0; s < b.sections; s++) if (b.full[s] && b.meshes[s]) b.dirty.add(s); if (++n >= 4) break; }
}
/** the indoor camera arm: the chase arm d (before wall collision) shortened to ARM x zoom and to what fits under the ceiling of the survivor's floor at pitch pe; blended with the outdoor (collided) arm dd by k */
export function indoorArm(G, d, dd, pe, ty, k) {
  const c = S.cur; if (!c || k <= 0) return dd; const ceil = c.b.baseY + (c.f + 1) * FH - 0.3, room = Math.max(0.2, ceil - ty), sp = Math.sin(pe);
  let a = Math.min(d, ARM * clamp(G.zoom || 1, 0.7, 1.4)); if (sp > 0.02) a = Math.min(a, Math.max(1.4, room / sp));
  return lerp(dd, a, k);
}
/** over the right shoulder: shift the camera and its look point sideways (camera right = (-fz, 0, fx)) */
export function indoorShoulder(cam, look, fx, fz, k) { const o = SHOULDER * k; cam.x -= fz * o; cam.z += fx * o; look.x -= fz * o; look.z += fx * o; }
/** monsters: open the building the camera arm runs into (js/camarm.js ARM) up to just in front of the hero. true while the cut shaders are in */
export const canCut = (G) => !!(G.city && G.city._cutOn === 2);
export function monsterCut(G, A, cam, R) {
  const P = G.player, b = A.b; if (!b || A.cut <= 0 || !P) { noCut(); return; } const e = cam.matrixWorldInverse.elements, z = -(e[2] * P.x + e[6] * (P.y + 1.1 * R) + e[10] * P.z + e[14]), k = A.cut * A.cut * (3 - 2 * A.cut), D = Math.max(0, z - 1.15 * R) * k;
  for (const U of [CUT.city, CUT.prop]) { U.uDmCutA.value.set(b.x0 - 1.5, b.baseY + 0.3, b.z0 - 1.5, D); U.uDmCutB.value.set(b.x0 + b.nx * CELL + 1.5, b.baseY + b.ny * FH + 30, b.z0 + b.nz * CELL + 1.5, 0.1 * R + 0.25); }
}
/** after the camera is placed: aim the cut capsule from the camera to just short of the survivor (cam null: no cut, e.g. a cut-scene owns the camera) */
export function indoorView(G, cam) {
  const P = G.player, k = S.k; if (P && !P.human && cam) return;   /* monsterCut has set it */ if (!cam || !S.cur || k <= 0 || !P || !P.human) { noCut(); return; }
  const ex = P.x, ey = P.y + 0.95 - 0.35 * (P.crouch || 0), ez = P.z, dx = cam.x - ex, dy = cam.y - ey, dz = cam.z - ez, L = Math.hypot(dx, dy, dz) || 1, ux = dx / L, uy = dy / L, uz = dz / L;
  const back = Math.min(0.6, L * 0.4), ks = k * k * (3 - 2 * k);
  for (const U of [CUT.city, CUT.prop]) { U.uDmCutA.value.set(cam.x + ux * 0.4, cam.y + uy * 0.4, cam.z + uz * 0.4, 1.0 * ks); U.uDmCutB.value.set(ex + ux * back, ey + uy * back, ez + uz * back, 0.62 * ks); }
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
