// Miniature city islands. A bigger world is made of the SAME things as the city the game starts in: every island here is produced by the tier-0 generator itself
// (World: the island's heights; City: blocks, roads, buildings, trees) for another seed, and shown at the true scale K of the bigger world. Nothing is re-modelled:
//   terrain   the island's height grid at a coarser stride, coloured by world.js terrainColor (the function the city island uses)
//   ground    the City's own road / pavement / park mesh
//   buildings the exterior shells of the City's own voxel buildings, merged into one mesh (a building that is eaten collapses its vertex range)
//   decor     trees, rocks, towers ... of the City's spawn list as static instances of the tier-0 models
// Each island also carries a depth layer for the sea shader (shoreline colour / foam, see World.setIslands) and answers height queries in the bigger world's units.
// The island the hero grew up on is not rebuilt at all: retainCity() moves its real meshes (terrain tiles, roads, what is left of every building, trees, ships) into
// the island's group, so the world looks the same the moment its scale changes.
import * as THREE from 'three';
import { World, terrainColor, landColor, abyss } from '../world.js';
import { relief } from './relief.js';
import { City } from '../city.js';
import { DECOR_LV, packN, packC, unpack } from '../building.js';
import { KINDS, KIND_LIST } from '../kinds.js';
import { makeAtlasGen, makeDetailTexture } from '../textures.js';
import { RNG, TAU } from '../util.js';
import { bendable } from '../bend.js';
import { keepViews } from './kept.js';
import { LO, propFx, plantDepth } from '../model_fx.js';
import { facadeFx } from '../surfaces.js';

export const LAYER = 256;   // depth layer resolution per island
// ---- DEEP SEA ---- under the water an island falls away like a volcano's flank: the beach and shelf as before (60 m deep 200 m out, in the island's own shape units), then on down
// to ISLE_DMAX. Where a sea world's floor (js/tiers/bathy.js: the shelf, slope and basin round every island) is higher, that floor wins; near the edge of its grid an island
// sinks smoothly out of the height lookup (EDGE0..1 of its half size) so the floor takes over without a step.
export const ISLE_DMAX = 400;
const EDGE0 = 0.9, EDGE_DROP = 2e4;
const FLY = { heli: 1, jet: 1, fish: 1, jelly: 1, whale: 1, walker: 1, animal: 1, crab: 1 };
const DECOR = { tree: 1, treeS: 1, pine: 1, palm: 1, bigrock: 1, windturbine: 1, watertower: 1, radiotower: 1, crane: 1 };
const _m = new THREE.Matrix4(), _q = new THREE.Quaternion(), _e = new THREE.Euler(), _p = new THREE.Vector3(), _s = new THREE.Vector3(), _c = new THREE.Color();

/** the materials every miniature island of one world shares (their textures die with that world) */
/**
 * The ground of a LAND (an island tens of monsters wide, seen from kilometres up). Its vertex colours only say beach / green / rock / snow at the scale of the monster,
 * which reads as a blur under its feet; the cover is drawn in the fragment shader instead, in the land's own coordinates (uv = live units at the land's birth, so the
 * pattern is part of the land and rides through every later growth with it): woods in dark clumps, a patchwork of fields in the open ground between them, fine grain.
 * Each layer fades out where it would be smaller than a pixel.
 */
const LAND_FN = `
float lh(vec2 p){ return fract(sin(dot(p, vec2(127.1,311.7)))*43758.5453); }
float ln(vec2 p){ vec2 i=floor(p), f=fract(p); f=f*f*(3.-2.*f); return mix(mix(lh(i),lh(i+vec2(1.,0.)),f.x), mix(lh(i+vec2(0.,1.)),lh(i+vec2(1.,1.)),f.x), f.y); }
float lfbm(vec2 p){ return 0.5*ln(p)+0.3*ln(p*2.13+7.1)+0.2*ln(p*4.31+3.7); }
`;
const LAND_FRAG = `
  { vec2 q = vLQ; float fw = max(length(dFdx(q)), length(dFdy(q))); vec3 c = diffuseColor.rgb;
    float veg = smoothstep(0.03, 0.11, c.g - max(c.r, c.b));
    float w = lfbm(q / 0.62), wd = smoothstep(0.5, 0.56, w) * veg;
    float canopy = 0.8 + 0.4 * ln(q / 0.035);
    c = mix(c, c * 0.42 * mix(1., canopy, 1. - smoothstep(0.012, 0.04, fw)), wd * 0.85 * (1. - smoothstep(0.2, 0.7, fw)));
    vec2 fq = mat2(0.8, -0.6, 0.6, 0.8) * q / 0.11, fc = floor(fq), ff = fract(fq); float fr = lh(fc), fr2 = lh(fc + 17.3);
    float open = smoothstep(0.47, 0.40, w) * veg * step(0.3, fr2) * (1. - smoothstep(0.03, 0.1, fw));
    float hedge = smoothstep(0.0, 0.07, min(min(ff.x, 1. - ff.x), min(ff.y, 1. - ff.y)));
    vec3 fld = mix(vec3(0.50, 0.44, 0.16), vec3(0.24, 0.42, 0.10), fr); fld = mix(fld, vec3(0.25, 0.17, 0.09), step(0.84, fr));
    float furrow = 0.93 + 0.14 * step(0.5, fract((fr2 > 0.65 ? ff.x : ff.y) * 7.)) * (1. - smoothstep(0.004, 0.012, fw));
    c = mix(c, fld * furrow, open * hedge * 0.72);
    c *= mix(1., 0.9 + 0.2 * ln(q / 0.05), 1. - smoothstep(0.015, 0.05, fw));
    diffuseColor.rgb = c; }
`;
function landMat() {
  const m = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.95, metalness: 0, envMapIntensity: 0.5, polygonOffset: true, polygonOffsetFactor: -1, polygonOffsetUnits: -1 });
  m.onBeforeCompile = (sh) => {
    sh.vertexShader = 'varying vec2 vLQ;\n' + sh.vertexShader.replace('#include <begin_vertex>', '#include <begin_vertex>\n  vLQ = uv;');
    sh.fragmentShader = 'varying vec2 vLQ;\n' + LAND_FN + sh.fragmentShader.replace('#include <color_fragment>', '#include <color_fragment>\n' + LAND_FRAG);
  };
  m.customProgramCacheKey = () => 'dm-land-1'; return m;
}
/** give a land's ground cover its coordinates: live units at birth (k = model metre -> live unit) */
export function landUV(isl, k) { const g = isl.land.geometry, P = g.attributes.position.array, U = g.attributes.uv.array, ox = (isl.seed % 977) * 0.37, oz = (isl.seed % 613) * 0.53; for (let i = 0, j = 0; i < P.length; i += 3, j += 2) { U[j] = P[i] * k + ox; U[j + 1] = P[i + 2] * k + oz; } g.attributes.uv.needsUpdate = true; }
/** SPEED: painting these takes 150 ms in one piece: done behind the loading screen of the city (Game.build) and handed to the first miniMats. A world that comes later paints its own */
let primed = null; const paint = function* () { const a = yield* makeAtlasGen({ scale: 0.5, aniso: 2 }); yield; const ground = makeDetailTexture(23, 256, 160, 22); yield; const terrain = makeDetailTexture(11, 256, 150, 28); yield; return { a, ground, terrain }; };   /* SLICES: a little at a time when it has to be done in play */
export function primeMini() { if (primed) return; const p = paint(); for (;;) { const q = p.next(); if (q.done) { primed = q.value; return; } } }
export function* miniMatsGen(glow = 0) {
  const T0 = primed; primed = null; const T = T0 || (yield* paint()), a = T.a;
  const M = {
    atlas: a,
    bld: new THREE.MeshStandardMaterial({ map: a.map, emissiveMap: a.emissive, emissive: 0xffffff, emissiveIntensity: glow, roughnessMap: a.orm, metalnessMap: a.orm, roughness: 1, metalness: 1, vertexColors: true, envMapIntensity: 0.9 }),
    ground: new THREE.MeshStandardMaterial({ vertexColors: true, map: T.ground, roughness: 0.95, metalness: 0, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -3, envMapIntensity: 0.4 }),
    land: landMat(),
    terrain: new THREE.MeshStandardMaterial({ vertexColors: true, map: T.terrain, roughness: 0.95, metalness: 0, envMapIntensity: 0.5, polygonOffset: true, polygonOffsetFactor: -1, polygonOffsetUnits: -1 }),
    prop: new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.75, metalness: 0.05, envMapIntensity: 0.6 }),
  };
  if (!LO) { propFx(M.prop); facadeFx(M.bld); }   /* ---- SURFACES ---- the same leaves and glass as the city's own; phones keep the plain materials */
  // everything that stands on a sea world's map can be drawn on the globe (bend.js)
  for (const k of ['bld', 'ground', 'land', 'terrain', 'prop']) bendable(M[k]);
  // phones: the buildings' shadows come from their boxes (bldSh, the far look's geometry drawn into the shadow map only): the prop material's program, writing no colour or depth
  M.scars = relief(M, 560, 1100);   /* LATE: ridges, rivers, roads, footprints, burnt ground */
  if (LO) M.shade = bendable(new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.75, metalness: 0.05, envMapIntensity: 0.6, colorWrite: false, depthWrite: false }));
  return M;
}

/** generator: heights + city of one island (no meshes). Returns { seed, world, city } (city null when the island is too small for a street grid). */
export function* islandDataGen(seed, wopts, density = 1) {
  const world = new World(seed, { ...wopts, defer: true }); yield* world.buildHeightsGen();
  let city = null;
  try { city = new City(world, seed, { density, spawnAngles: [] }); yield* city.generateGen(); } catch (e) { city = null; }
  return { seed, world, city };
}

/** the box a building occupies, in island metres */
export const bldBox = (b) => ({ cx: (b.x0 + b.x1) / 2, cz: (b.z0 + b.z1) / 2, w: b.x1 - b.x0, d: b.z1 - b.z0, h: Math.max(3, (b.topY ?? b.baseY + 3) - b.baseY), y: b.baseY });

/** generator: the island's meshes into isl.group (island metres; the caller scales the group). o.stride: terrain grid stride (3). */
/**
 * ---- DEEP SEA ---- the flank of an island under its shelf. The island mesh stops where the sea bed of the city it was made from is 18 m deep; from under the water that
 * edge hung in the open sea as a thin lens over the deep (the sea floor round it is kilometres down at the archipelago's scale). A skirt from that edge goes on out and
 * down like a volcano's flank (the fall-off of landData, rows SK_DS metres out; the last row is 12 km down, under any sea floor), so it runs into the bed wherever a bed is drawn and fades
 * into the dark water elsewhere. Grid edges whose neighbouring quad is not drawn are the rim; each rim vertex leaves along the smoothed outward normal of the rim.
 * Returns the vertex arrays grown by the skirt's vertices (the land and sea-bed index sets do not use them), its triangles and its bounding radius.
 */
const SK_DS = LO ? [150, 700, 2600] : [90, 360, 1000, 2600], SK_A = new THREE.Color(), SK_B = new THREE.Color();
/** the sea-life floor patch's colour at depth d metres and steepness st (js/sealife.js updateFloor), so the flank is the same sand and rock as the bed it meets */
const bedColor = (d, st, c) => { if (d < 60) c.set(0xe2d4aa).lerp(SK_B.set(0xb8aa88), Math.max(0, d) / 60); else if (d < 1000) c.set(0xb8aa88).lerp(SK_B.set(0x7a7064), (d - 60) / 940); else if (d < 5000) c.set(0x7a7064).lerp(SK_B.set(0x5a4e44), (d - 1000) / 4000); else c.set(0x5a4e44).lerp(SK_B.set(0x6a6460), Math.min(1, (d - 5000) / 4000)); if (st > 0.25) c.lerp(SK_B.set(0x4a4642), Math.min(1, (st - 0.25) * 2.5)); return c; };
function* skirtOf(pos, nor, col, uv, M, inc) {
  const Q = M - 1, nV = M * M, vid = new Int32Array(nV).fill(-1), verts = [], acc = [], edges = [], ed = [];
  const inq = (a, b) => a >= 0 && b >= 0 && a < Q && b < Q && inc[b * Q + a] === 1;
  const rim = (p, q, da, db) => { for (const v of [p, q]) { if (vid[v] < 0) { vid[v] = verts.length; verts.push(v); acc.push(0, 0); } acc[vid[v] * 2] += da; acc[vid[v] * 2 + 1] += db; } edges.push(p, q); ed.push(da, db); };
  for (let b = 0; b < Q; b++) for (let a = 0; a < Q; a++) {
    if (inc[b * Q + a] !== 1) continue; const v00 = b * M + a, v10 = v00 + 1, v01 = v00 + M, v11 = v01 + 1;
    if (!inq(a + 1, b)) rim(v10, v11, 1, 0); if (!inq(a - 1, b)) rim(v00, v01, -1, 0); if (!inq(a, b + 1)) rim(v01, v11, 0, 1); if (!inq(a, b - 1)) rim(v00, v10, 0, -1);
  }
  yield; const n = verts.length, K = SK_DS.length, D = new Float32Array(n * 2), nb = Array.from({ length: n }, () => []);
  for (let k = 0; k < n; k++) { const v = verts[k], x = pos[v * 3], z = pos[v * 3 + 2], rl = Math.hypot(x, z) || 1, al = Math.hypot(acc[k * 2], acc[k * 2 + 1]) || 1; let dx = acc[k * 2] / al + 0.35 * x / rl, dz = acc[k * 2 + 1] / al + 0.35 * z / rl; const l = Math.hypot(dx, dz) || 1; D[k * 2] = dx / l; D[k * 2 + 1] = dz / l; }
  for (let i = 0; i < edges.length; i += 2) { const a = vid[edges[i]], b = vid[edges[i + 1]]; nb[a].push(b); nb[b].push(a); }
  for (let it = 0; it < 24; it++) { const S = D.slice(); for (let k = 0; k < n; k++) { let dx = S[k * 2], dz = S[k * 2 + 1]; for (const j of nb[k]) { dx += 0.5 * S[j * 2]; dz += 0.5 * S[j * 2 + 1]; } const l = Math.hypot(dx, dz) || 1; D[k * 2] = dx / l; D[k * 2 + 1] = dz / l; } }
  // the rim itself is a staircase of grid edges: the rows below it start from the rim smoothed along itself (more the deeper the row), so the flank has no teeth
  const B = new Float32Array(n * 2); for (let k = 0; k < n; k++) { B[k * 2] = pos[verts[k] * 3]; B[k * 2 + 1] = pos[verts[k] * 3 + 2]; }
  for (let it = 0; it < 12; it++) { const S = B.slice(); for (let k = 0; k < n; k++) { const L = nb[k]; if (!L.length) continue; let sx = 0, sz = 0; for (const j of L) { sx += S[j * 2]; sz += S[j * 2 + 1]; } B[k * 2] = 0.5 * S[k * 2] + (0.5 * sx) / L.length; B[k * 2 + 1] = 0.5 * S[k * 2 + 1] + (0.5 * sz) / L.length; } }
  yield; const T = nV + n * K, P2 = new Float32Array(T * 3), N2 = new Float32Array(T * 3), C2 = new Float32Array(T * 3), U2 = new Float32Array(T * 2); P2.set(pos); N2.set(nor); C2.set(col); U2.set(uv);
  let r2 = 0; const c = new THREE.Color(), U = new Uint8Array(T * 3), u8 = (j) => { U[j * 3] = Math.min(255, c.r * 255 + 0.5); U[j * 3 + 1] = Math.min(255, c.g * 255 + 0.5); U[j * 3 + 2] = Math.min(255, c.b * 255 + 0.5); };
  // the colours seen from under the water (IslesWorld.skirt swaps them in): the island's own sea bed runs from the wet sand at the waterline into the sand of the sea-life floor
  // within 1.5 m of depth, so its top has no band of the teal sea-bed colour of terrainColor between the beach and the flank
  for (let v = 0; v < nV; v++) { if ((v & 8191) === 8191) yield; const h = pos[v * 3 + 1]; c.setRGB(col[v * 3], col[v * 3 + 1], col[v * 3 + 2]); if (h < -0.05) c.lerp(bedColor(-h, 1 - nor[v * 3 + 1], SK_A), THREE.MathUtils.smoothstep(-h, 0.05, 1.5)); u8(v); }
  for (let k = 0; k < n; k++) {
    const v = verts[k], y = Math.min(pos[v * 3 + 1], -18), dx = D[k * 2], dz = D[k * 2 + 1];
    for (let r = 0; r < K; r++) {
      const s = SK_DS[r], j = nV + k * K + r, w = r ? 1 : 0.6, x = pos[v * 3] + (B[k * 2] - pos[v * 3]) * w, z = pos[v * 3 + 2] + (B[k * 2 + 1] - pos[v * 3 + 2]) * w;
      const m = 0.06 + 0.0024 * s, nl = Math.hypot(dx * m, 1, dz * m), px = x + dx * s, py = r === K - 1 ? Math.min(-12000, y - (0.06 * s + 0.0012 * s * s)) : y - (0.06 * s + 0.0012 * s * s), pz = z + dz * s;   /* m: the slope there; under the water the flank is drawn with the sea-life floor material (IslesWorld.skirts), lit by its own depth like the bed */
      P2[j * 3] = px; P2[j * 3 + 1] = py; P2[j * 3 + 2] = pz; N2[j * 3] = (dx * m) / nl; N2[j * 3 + 1] = 1 / nl; N2[j * 3 + 2] = (dz * m) / nl; U2[j * 2] = px / 14; U2[j * 2 + 1] = pz / 14;
      bedColor(-py, 1 - 1 / nl, c); if (!r) c.lerp(SK_A.setRGB(U[v * 3] / 255, U[v * 3 + 1] / 255, U[v * 3 + 2] / 255), 0.4); C2[j * 3] = c.r; C2[j * 3 + 1] = c.g; C2[j * 3 + 2] = c.b; u8(j);
      r2 = Math.max(r2, px * px + py * py + pz * pz);
    }
  }
  const idx = [], ring = (k, v, r) => (r === 0 ? v : nV + k * K + r - 1);
  for (let i = 0; i < edges.length; i += 2) {
    const p = edges[i], q = edges[i + 1], kp = vid[p], kq = vid[q], ox = ed[i], oz = ed[i + 1];
    // winding: the face must look out (toward the side the rim faces), so the flank is seen from the open water
    const ax = P2[q * 3] - P2[p * 3], az = P2[q * 3 + 2] - P2[p * 3 + 2], p1 = ring(kp, p, 1), by = P2[p1 * 3 + 1] - P2[p * 3 + 1];
    const flip = -az * by * ox + ax * by * oz < 0;   /* the x and z of (q - p) x (p1 - p) against the rim's outward side (the rim edge is level enough to drop its y) */
    for (let r = 0; r < K; r++) { const a0 = ring(kp, p, r), b0 = ring(kq, q, r), a1 = ring(kp, p, r + 1), b1 = ring(kq, q, r + 1); if (flip) idx.push(a0, a1, b0, b0, a1, b1); else idx.push(a0, b0, a1, b0, b1, a1); }
  }
  return { pos: P2, nor: N2, col: C2, colU: U, uv: U2, idx, r: Math.sqrt(r2) * 1.02 };
}
export function* islandMeshGen(isl, mats, o = {}) {
  const { world: w, city: c } = isl, N = w.N, E = w.E, cs = w.cs, hg = w.hg, S = o.stride || 3, grp = (isl.group = new THREE.Group());
  isl.E = E; isl.blds = []; isl.dead = false;
  // ---- terrain
  const ix = []; for (let i = 0; i < N - 1; i += S) ix.push(i); ix.push(N - 1); const M = ix.length;
  const pos = new Float32Array(M * M * 3), nor = new Float32Array(M * M * 3), col = new Float32Array(M * M * 3), uv = new Float32Array(M * M * 2);
  for (let b = 0; b < M; b++) {
    const j = ix[b];
    for (let a = 0; a < M; a++) {
      const i = ix[a], k = b * M + a, x = -E + i * cs, z = -E + j * cs, h = hg[j * N + i];
      const hl = hg[j * N + Math.max(0, i - 1)], hr = hg[j * N + Math.min(N - 1, i + 1)], hu = hg[Math.max(0, j - 1) * N + i], hd = hg[Math.min(N - 1, j + 1) * N + i];
      const dx = (hr - hl) / (2 * cs), dz = (hd - hu) / (2 * cs), il = 1 / Math.hypot(dx, 1, dz);
      pos[k * 3] = x; pos[k * 3 + 1] = h; pos[k * 3 + 2] = z; uv[k * 2] = x / 14; uv[k * 2 + 1] = z / 14; nor[k * 3] = -dx * il; nor[k * 3 + 1] = il; nor[k * 3 + 2] = -dz * il;
      if (isl.color) isl.color(w.noise, x, z, h, Math.hypot(dx, dz), _c); else terrainColor(w.noise, x, z, h, Math.hypot(dx, dz), _c); col[k * 3] = _c.r; col[k * 3 + 1] = _c.g; col[k * 3 + 2] = _c.b;
    }
    if ((b & 7) === 7) yield;
  }
  // two index sets on the same vertices: the land (every quad that reaches the waterline) and the sea bed. The sea bed is hidden while the island is only a
  // far backdrop of a smaller world (that world's own sea is drawn over it).
  const land = [], under = [], inc = new Uint8Array((M - 1) * (M - 1));
  for (let b = 0; b < M - 1; b++) for (let a = 0; a < M - 1; a++) {
    const v00 = b * M + a, v10 = v00 + 1, v01 = v00 + M, v11 = v01 + 1, hm = Math.max(pos[v00 * 3 + 1], pos[v10 * 3 + 1], pos[v01 * 3 + 1], pos[v11 * 3 + 1]);
    if (hm < -18) continue; inc[b * (M - 1) + a] = 1; (hm < -0.05 ? under : land).push(v00, v01, v10, v10, v01, v11);
  }
  const sk = yield* skirtOf(pos, nor, col, uv, M, inc), nU = under.length; for (const v of sk.idx) under.push(v);   /* ---- DEEP SEA ---- the flank under the shelf, after the sea bed's own triangles */
  const pa = new THREE.BufferAttribute(sk.pos, 3), na = new THREE.BufferAttribute(sk.nor, 3), ca = new THREE.BufferAttribute(sk.col, 3), ua = new THREE.BufferAttribute(sk.uv, 2);
  const tgeo = (idx, r = E * 1.45) => { const g = new THREE.BufferGeometry(); g.setAttribute('position', pa); g.setAttribute('normal', na); g.setAttribute('color', ca); g.setAttribute('uv', ua); g.setIndex(new THREE.BufferAttribute(new Uint32Array(idx), 1)); g.boundingSphere = new THREE.Sphere(new THREE.Vector3(0, 0, 0), r); return g; };
  const tm = isl.big && mats.land ? mats.land : mats.terrain;
  isl.land = new THREE.Mesh(tgeo(land), tm); isl.land.receiveShadow = true; grp.add(isl.land);
  isl.under = new THREE.Mesh(tgeo(under, Math.max(E * 1.45, sk.r)), tm); grp.add(isl.under);
  isl.under.geometry.setAttribute('aFx', new THREE.BufferAttribute(new Uint8Array(sk.pos.length / 3 * 4), 4, true));   /* no glow, no sway for the sea-life floor material (IslesWorld.skirts) */
  isl.under.geometry.userData.nU = nU; isl.under.geometry.setDrawRange(0, nU); { const cu = new THREE.BufferAttribute(sk.colU, 3, true); isl.land.geometry.setAttribute('colorB', cu); isl.under.geometry.setAttribute('colorB', cu); }   /* the flank is drawn only while the camera is under the water (IslesWorld.skirts); colorB: the colours from under the water (skirtOf; IslesWorld.skirt swaps them with 'color', both stay on the geometry so dispose frees both) */
  yield;
  // ---- depth layer (half floats, island metres)
  { const L = LAYER, d = (isl.depth = new Uint16Array(L * L)); for (let j = 0; j < L; j++) { const z = -E + (j / (L - 1)) * 2 * E; for (let i = 0; i < L; i++) { const x = -E + (i / (L - 1)) * 2 * E; d[j * L + i] = THREE.DataUtils.toHalfFloat(abyss(w.heightAt(x, z), Math.hypot(x, z), E, isl.wild ? 0.74 : 0.6)); } if ((j & 31) === 31) yield; } }
  if (!c) { yield* decorWild(isl, mats); return isl; }
  // ---- roads, pavements, parks: the City's own ground mesh
  isl.ground = new THREE.Mesh(c.groundGeo, mats.ground); isl.ground.receiveShadow = true; grp.add(isl.ground);
  // ---- buildings: every exterior shell merged into one mesh
  const parts = []; let nv = 0, ni = 0, n = 0;
  for (const b of c.buildings) {
    b.decor = Math.min(DECOR_LV, 1);   // ---- MODELS ---- miniatures keep the tower tops and stair heads and drop the small roof plant and the street-level pieces
    const full = b.full.slice(); b.full.fill(0); const d = b.buildShell(); b.full.set(full);
    if (d.I.length) { parts.push(d); isl.blds.push({ ...bldBox(b), v0: nv, v1: nv + d.vc, i0: ni, i1: ni + d.I.length, alive: true, style: b.style, wallCol: b.wallCol }); nv += d.vc; ni += d.I.length; }
    if ((++n & 31) === 31) yield;
  }
  if (nv) {
    const P = new Float32Array(nv * 3), Nn = new Float32Array(nv * 3), U = new Float32Array(nv * 2), C = new Float32Array(nv * 3), I = new Uint32Array(ni); let v = 0, q = 0;
    for (const d of parts) { P.set(d.P, v * 3); Nn.set(d.N, v * 3); U.set(d.U, v * 2); C.set(d.C, v * 3); for (let t = 0; t < d.I.length; t++) I[q + t] = d.I[t] + v; v += d.vc; q += d.I.length; }
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(P, 3)); g.setAttribute('normal', packN(Nn, nv)); g.setAttribute('uv', new THREE.BufferAttribute(U, 2)); g.setAttribute('color', packC(C, nv));
    g.setIndex(new THREE.BufferAttribute(I, 1)); g.boundingSphere = new THREE.Sphere(new THREE.Vector3(0, 60, 0), E * 1.45);
    isl.bld = new THREE.Mesh(g, mats.bld); isl.bld.castShadow = !mats.shade; isl.bld.receiveShadow = true; grp.add(isl.bld); isl.tris = ni / 3;
    addBoxLod(isl, mats);
  }
  yield;
  // ---- decor: the City's trees, rocks, towers as static instances of the tier-0 models
  const by = {}; if (o.decor !== false) for (const s of c.spawns) if (DECOR[s.k] && !s.bld) (by[s.k] || (by[s.k] = [])).push(s);
  addDecor(isl, mats, by);
  // the generator's working data is not needed any more (voxels, room plans, ~12k spawn records)
  isl.city = null; c.buildings.length = 0; c.spawns.length = 0; c.bgrid.clear();
  return isl;
}
function addDecor(isl, mats, by) {
  isl.decor = [];
  for (const k in by) {
    const K = KINDS[k], list = by[k]; if (!K || !K.geo || !list.length) continue;
    const im = new THREE.InstancedMesh(K.geoFar && K.cat === 'nature' ? K.geoFar : K.geo /* NATURE: an island's trees are small on the screen */, mats.prop, list.length);
    for (let i = 0; i < list.length; i++) { const s = list[i], sc = s.s ?? 1; _e.set(0, (s.yaw ?? 0) + (K.yawOff || 0), 0); _q.setFromEuler(_e); _m.compose(_p.set(s.x, s.y, s.z), _q, _s.set(sc, sc, sc)); im.setMatrixAt(i, _m); }
    im.instanceMatrix.needsUpdate = true; im.castShadow = K.size >= 6 && !LO; if (K.geo.userData.leafy) im.customDepthMaterial = plantDepth(); im.receiveShadow = true; im.frustumCulled = LO; if (LO) im.computeBoundingSphere(); isl.group.add(im); isl.decor.push(im);   /* phones: no tree shadows (as the city's own trees on a phone, js/game.js entShadow), and culled by its bounds in the main and the shadow pass */
  }
}
/** an island without a street grid: trees by height band */
function* decorWild(isl, mats) {
  const w = isl.world, rng = new RNG((isl.seed * 977 + 13) >>> 0), by = { pine: [], tree: [], palm: [], bigrock: [] }, R = w.R0 * 1.3, n = Math.min(isl.treeCap ?? 1400, Math.round(R * R / 700));
  for (let i = 0; i < n; i++) {
    const a = rng.range(0, TAU), r = Math.sqrt(rng.next()) * R, x = Math.cos(a) * r, z = Math.sin(a) * r, h = w.heightAt(x, z); if (h < 0.7 || h > 46) continue;
    const k = h < 2.2 ? 'palm' : rng.next() < 0.08 ? 'bigrock' : rng.next() < 0.6 ? 'pine' : 'tree'; by[k].push({ x, y: h, z, yaw: rng.range(0, TAU), s: rng.range(0.8, 1.5) });
  }
  addDecor(isl, mats, by); yield;
}

/** remove one building of a merged island mesh (its vertices collapse into one point: zero-area triangles) */
export function eatBuilding(isl, i) {
  const b = isl.blds[i]; if (!b || !b.alive) return; b.alive = false; eatBox(isl, i); if (isl.dead || !isl.bld) return;
  const a = isl.bld.geometry.attributes.position, P = a.array; for (let v = b.v0; v < b.v1; v++) { P[v * 3] = b.cx; P[v * 3 + 1] = -30; P[v * 3 + 2] = b.cz; }
  a.addUpdateRange(b.v0 * 3, (b.v1 - b.v0) * 3); a.needsUpdate = true;
}
/**
 * The far look of a city: one box per building in its wall colour (20 vertices each, so building i owns vertices 20 i .. 20 i + 19). IslesWorld.cullIsles shows it instead
 * of the full shells once the city is small on screen; clones of a city (bigger worlds) use the same geometry.
 */
export function boxGeo(blds) {
  const n = blds.length, P = new Float32Array(n * 60), Nn = new Float32Array(n * 60), C = new Float32Array(n * 60), I = new Uint32Array(n * 30);
  const F = [[1, 0, 0], [-1, 0, 0], [0, 0, 1], [0, 0, -1], [0, 1, 0]];
  for (let i = 0; i < n; i++) {
    const b = blds[i], hx = b.w / 2, hz = b.d / 2, y0 = b.y - 2, y1 = b.y + b.h; _c.set(b.wallCol ?? 0xb4b0a8);
    for (let f = 0; f < 5; f++) {
      const [nx, ny, nz] = F[f], v = i * 20 + f * 4, sh = f === 4 ? 0.62 : 0.9 + 0.1 * ((i * 7 + f) % 3) / 2;
      for (let q = 0; q < 4; q++) {
        const a = q === 1 || q === 2 ? 1 : -1, c2 = q >= 2 ? 1 : -1; let x, y, z;
        if (f < 2) { x = nx * hx; z = a * hz * nx; y = c2 > 0 ? y1 : y0; } else if (f < 4) { z = nz * hz; x = -a * hx * nz; y = c2 > 0 ? y1 : y0; } else { x = a * hx; z = -c2 * hz; y = y1; }
        const k = (v + q) * 3; P[k] = b.cx + x; P[k + 1] = y; P[k + 2] = b.cz + z; Nn[k] = nx; Nn[k + 1] = ny; Nn[k + 2] = nz; C[k] = _c.r * sh; C[k + 1] = _c.g * sh; C[k + 2] = _c.b * sh;
      }
      const k0 = v * 3, ax = P[k0 + 3] - P[k0], ay = P[k0 + 4] - P[k0 + 1], az = P[k0 + 5] - P[k0 + 2], bx = P[k0 + 6] - P[k0], by = P[k0 + 7] - P[k0 + 1], bz = P[k0 + 8] - P[k0 + 2];
      const out = (ay * bz - az * by) * nx + (az * bx - ax * bz) * ny + (ax * by - ay * bx) * nz > 0;
      I.set(out ? [v, v + 1, v + 2, v, v + 2, v + 3] : [v, v + 2, v + 1, v, v + 3, v + 2], i * 30 + f * 6);
    }
  }
  const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(P, 3)); g.setAttribute('normal', new THREE.BufferAttribute(Nn, 3)); g.setAttribute('color', new THREE.BufferAttribute(C, 3)); g.setIndex(new THREE.BufferAttribute(I, 1));
  g.computeBoundingSphere(); return g;
}
export function addBoxLod(isl, mats) {
  if (!isl.blds || !isl.blds.length || isl.bldLo) return; const m = (isl.bldLo = new THREE.Mesh(boxGeo(isl.blds), mats.prop)); m.castShadow = true; m.receiveShadow = true; m.visible = false; m.frustumCulled = false; isl.group.add(m);
  if (mats.shade) { const s = (isl.bldSh = new THREE.Mesh(m.geometry, mats.shade)); s.castShadow = true; s.visible = false; s.frustumCulled = false; s.renderOrder = -1; isl.group.add(s); }   /* phones: the shells' shadow, while the shells are shown (IslesWorld.lodIsle) */
}
function eatBox(isl, i) {
  const m = isl.bldLo; if (!m || isl.clone || isl.disposed) return; const a = m.geometry.attributes.position, P = a.array, b = isl.blds[i];
  for (let v = i * 20; v < i * 20 + 20; v++) { P[v * 3] = b.cx; P[v * 3 + 1] = -30; P[v * 3 + 2] = b.cz; } a.addUpdateRange(i * 60, 60); a.needsUpdate = true;
}
/** another copy of a city island (shares every geometry with `p`; p is a prototype that is never placed itself). Full shells only when close (cullIsles). */
export function cloneIsle(p, mats) {
  const g = new THREE.Group(), c = { seed: p.seed, world: p.world, city: null, E: p.E, blds: [], dead: false, group: g, clone: true, depth: p.depth, proto: p };
  c.land = new THREE.Mesh(p.land.geometry, mats.terrain); c.land.receiveShadow = true; g.add(c.land);
  if (p.under) { c.under = new THREE.Mesh(p.under.geometry, mats.terrain); c.under.visible = false; c.underDive = true; g.add(c.under); }   /* ---- DEEP SEA ---- the sea bed and flank of a copy: drawn only from under the water (IslesWorld.skirts) */
  if (p.ground) { c.ground = new THREE.Mesh(p.ground.geometry, mats.ground); c.ground.receiveShadow = true; g.add(c.ground); }
  if (p.bld) { c.bld = new THREE.Mesh(p.bld.geometry, mats.bld); c.bld.castShadow = true; c.bld.receiveShadow = true; c.bld.visible = false; g.add(c.bld); }
  if (p.bldLo) { c.bldLo = new THREE.Mesh(p.bldLo.geometry, mats.prop); c.bldLo.castShadow = true; c.bldLo.receiveShadow = true; c.bldLo.frustumCulled = false; g.add(c.bldLo); }
  return c;
}
/** every material / texture under an object (what a world must keep alive when these meshes move on into the next world) */
export function matsOf(obj, mats = new Set(), texs = new Set()) {
  obj.traverse((o) => { if (!o.material) return; for (const m of Array.isArray(o.material) ? o.material : [o.material]) { mats.add(m); for (const k in m) { const v = m[k]; if (v && v.isTexture) texs.add(v); } if (m.uniforms) for (const k in m.uniforms) { const v = m.uniforms[k].value; if (v && v.isTexture) texs.add(v); } } });
  return { mats, texs };
}
/** free an island's meshes (it was eaten in one piece, or its world ends) */
export function killIsland(isl) {
  if (isl.disposed) return; isl.disposed = true; isl.dead = true; const g = isl.group; if (!g) return;
  g.visible = false; if (g.parent) g.parent.remove(g);
  if (isl.retained) {   // the real city meshes: theirs alone, so everything goes (instanced kinds keep their shared model geometry)
    g.traverse((o) => { if (o.isInstancedMesh) { o.dispose(); return; } if (o.geometry) o.geometry.dispose(); if (o.material) for (const m of Array.isArray(o.material) ? o.material : [o.material]) { for (const k in m) { const v = m[k]; if (v && v.isTexture && !(v.userData && v.userData.shared)) v.dispose(); } m.dispose(); } });
    return;
  }
  if (!isl.clone) for (const o of [isl.land, isl.under, isl.bld, isl.bldLo]) if (o && o.geometry) o.geometry.dispose();
  for (const o of isl.decor || []) o.dispose();   // instance buffers only: the tier-0 kind geometries are shared
}

// ---- eaten things fly into the mouth as themselves: Entities.unprox(e, true) asks for an Object3D whose origin is the entity; it then moves / shrinks it with the entity
const _t = new THREE.Matrix4();
function carrier(root, e, src) {
  let m = src; if (src.isObject3D) { src.updateMatrix(); m = src.matrix; }
  const c = new THREE.Group(), inner = new THREE.Group(); inner.matrixAutoUpdate = false; inner.matrix.copy(m).premultiply(_t.makeTranslation(-e.x, -e.y, -e.z)); c.add(inner); c.position.set(e.x, e.y, e.z); root.add(c); c.userData.inner = inner; return c;
}
/** a building of a merged island mesh: its triangles move into a mesh of their own (the merged mesh loses them) */
export function grabBuilding(root, isl, i, e) {
  const b = isl.blds[i]; if (!b || !b.alive || isl.dead || !isl.bld) { eatBuilding(isl, i); return null; }
  const src = isl.bld.geometry, g = new THREE.BufferGeometry(), n = b.v1 - b.v0;
  for (const [nm, sz] of [['position', 3], ['uv', 2]]) g.setAttribute(nm, new THREE.BufferAttribute(src.attributes[nm].array.slice(b.v0 * sz, b.v1 * sz), sz)); g.setAttribute('normal', packN(unpack(src.attributes.normal, b.v0, b.v1), n)); { const cl = unpack(src.attributes.color, b.v0, b.v1); g.setAttribute('color', packC(src.attributes.color.isInterleavedBufferAttribute ? cl : cl.slice(), n)); }
  const I = src.index.array, idx = new (n > 65535 ? Uint32Array : Uint16Array)(b.i1 - b.i0); for (let t = b.i0; t < b.i1; t++) idx[t - b.i0] = I[t] - b.v0; g.setIndex(new THREE.BufferAttribute(idx, 1));
  eatBuilding(isl, i);
  const c = carrier(root, e, isl.group), mesh = new THREE.Mesh(g, isl.bld.material); mesh.frustumCulled = false; c.userData.inner.add(mesh); c.userData.end = () => g.dispose(); return c;
}
/** a building of the island the hero grew up on: its real meshes */
export function grabHomeBuilding(root, isl, i, e) {
  const r = isl.blds[i], b = r && r.b; if (!r || !r.alive || !b || isl.dead) { eatHomeBuilding(isl, i); return null; }
  const c = carrier(root, e, isl.group), ms = b.meshes.filter((m) => m && m.parent === isl.detail);
  for (const m of ms) { m.frustumCulled = false; c.userData.inner.add(m); }
  r.alive = false; r.b = null; b.count = 0; eatBox(isl, i); c.userData.end = () => { for (const m of ms) if (m.geometry) m.geometry.dispose(); }; return c;
}
/** a whole island: its group */
export function grabIsland(root, isl, e, end) {
  if (!isl.group || isl.disposed) return null; const c = carrier(root, e, _t.identity().clone()); c.userData.inner.add(isl.group); c.userData.end = end; return c;
}

/** a city that stands on a bigger land (a child of that land's group): it leaves the land and flies as itself */
export function grabTown(root, t, e) {
  const g = t.group; if (!g || !g.parent) return null; g.updateWorldMatrix(true, false); const m = g.matrixWorld.clone(); g.parent.remove(g); m.decompose(g.position, g.quaternion, g.scale);
  const c = carrier(root, e, _t.identity().clone()); c.userData.inner.add(g); c.userData.end = () => { if (g.parent) g.parent.remove(g); }; return c;
}
/** place an island in a world of scale k (local units per island metre): group transform + the similarity map. Returns isl. */
export function placeIsland(isl, cx, cz, rot, k) {
  const c = Math.cos(rot), s = Math.sin(rot), E = isl.E, w = isl.world;
  isl.cx = cx; isl.cz = cz; isl.rot = rot; isl.k = k; isl.ext = E * k * 1.42; isl.rad = w.R0 * 1.15 * k;
  if (isl.group) { isl.group.position.set(cx, 0, cz); isl.group.rotation.y = rot; isl.group.scale.setScalar(k); isl.group.updateMatrixWorld(true); }
  isl.to = (mx, mz, out = {}) => { out.x = cx + k * (mx * c + mz * s); out.z = cz + k * (-mx * s + mz * c); return out; };
  isl.from = (x, z, out = {}) => { const dx = x - cx, dz = z - cz; out.x = (dx * c - dz * s) / k; out.z = (dx * s + dz * c) / k; return out; };
  isl.h = (x, z) => { const dx = x - cx, dz = z - cz; if (dx > isl.ext || dx < -isl.ext || dz > isl.ext || dz < -isl.ext) return -1e9; const mx = (dx * c - dz * s) / k, mz = (dx * s + dz * c) / k; if (mx >= E || mx <= -E || mz >= E || mz <= -E) return -1e9; const v = w.heightAt(mx, mz) * k, e = (mx > mz ? (mx > -mz ? mx : -mz) : (mz > -mx ? mz : -mx)) / E; if (e <= EDGE0) return v; const t = (e - EDGE0) / (1 - EDGE0); return v - (v + EDGE_DROP * k) * t * t * (3 - 2 * t); };   /* ---- DEEP SEA ---- the outer band sinks out of the lookup */
  // the height the sea is drawn with (see world.js abyss)
  isl.hw = (x, z) => { const dx = x - cx, dz = z - cz, mx = (dx * c - dz * s) / k, mz = (dx * s + dz * c) / k; if (mx >= E || mx <= -E || mz >= E || mz <= -E) return -1e9; return abyss(w.heightAt(mx, mz), Math.hypot(mx, mz), E, isl.wild ? 0.74 : 0.6) * k; };
  return isl;
}

/** the island record of a LIVE tier-0 world (the one the hero grew up on): no meshes yet, retainCity() moves the real ones in at the swap */
export function* homeIslandGen(world, city) {   /* SLICES: a generator, a few rows of the depth layer at a time */
  const E = world.E, isl = { seed: world.seed, world, city: null, home: true, E, blds: [], dead: false, group: new THREE.Group(), src: city };
  const L = LAYER, d = (isl.depth = new Uint16Array(L * L)); for (let j = 0; j < L; j++) { const z = -E + (j / (L - 1)) * 2 * E; for (let i = 0; i < L; i++) { const x = -E + (i / (L - 1)) * 2 * E; d[j * L + i] = THREE.DataUtils.toHalfFloat(abyss(world.heightAt(x, z), Math.hypot(x, z), E)); } if ((j & 7) === 7) yield; }
  for (const b of city.buildings) if (b.count > 0) isl.blds.push({ ...bldBox(b), alive: true, style: b.style, wallCol: b.wallCol, b });
  return isl;
}

/**
 * Move what is left of a live tier-0 world into its island group (called by TierRuntime.swap BEFORE the old world is freed): terrain tiles, the city's ground mesh,
 * every building mesh, and the bigger kinds (trees, vehicles, ships) frozen as they are, still drawn as the visible set of the city (kept.js). Nothing is rebuilt, so the picture does not change.
 * minSize: kinds smaller than this (island metres) are too small to see from the new size and are freed with the old world.
 */
export function retainCity(game, isl, world, city, ents, minSize = 1.5) {
  const g = isl.group, det = (isl.detail = new THREE.Group()), take = (o, d) => { if (o.parent) o.parent.remove(o); (d ? det : g).add(o); }; g.add(det);
  if (city.farMesh) { city.farMesh.release(); city.farMesh = null; }
  if (city.shadowBox) { city.shadowBox.release(); city.shadowBox = null; }   /* SPEED: every house casts for itself again */
  for (const m of world.terrainMeshes || []) take(m);
  if (city.groundMesh) take(city.groundMesh);
  for (const b of city.buildings) for (const m of b.meshes) if (m) { if (b.count > 0 && m.visible) { take(m, true); if (isl.bldSh) m.castShadow = false; } }
  const want = (k) => !(k.tier || k.size < minSize || k.furn || k.group === 'person' || k.name === 'rubble' || FLY[k.ai]), pr = keepViews(ents, world, det, want); let kept = pr.kinds.length;
  for (const k of KIND_LIST) {   // quality levels without visible sets draw the full lists, before the swap and after it
    const b = k.batch; if (!b || !b.list.length || !want(k)) continue;
    const m = b.mesh; m.count = b.list.length; m.instanceMatrix.needsUpdate = true; if (m.instanceColor) m.instanceColor.needsUpdate = true; m.frustumCulled = false; m.visible = true; take(m, true); kept++;
    if (ents && ents.view && ents.entShadow === false) m.castShadow = false;   /* the batch casts as its view set did before the swap (phones: entities cast no shadow) */
    if (b.view) { if (b.view.parent) b.view.parent.remove(b.view); b.view.dispose(); b.view = null; } if (ents && ents.dropFar) ents.dropFar(b);
    k.batch = null;   // the old Entities must not dispose it
  }
  isl.kept = kept; isl.retained = true;
  // materials / textures shared with meshes that stay behind: the caller keeps them alive while the old world is freed
  const mats = new Set(), texs = new Set();
  g.traverse((o) => { if (!o.material) return; for (const m of Array.isArray(o.material) ? o.material : [o.material]) { mats.add(m); for (const k in m) { const v = m[k]; if (v && v.isTexture) texs.add(v); } if (m.uniforms) for (const k in m.uniforms) { const v = m.uniforms[k].value; if (v && v.isTexture) texs.add(v); } } });
  return { mats: [...mats], texs: [...texs] };
}
/** a retained building is eaten: its real meshes go */
export function eatHomeBuilding(isl, i) {
  const r = isl.blds[i]; if (!r || !r.alive) return; r.alive = false; eatBox(isl, i); const b = r.b; if (!b) return;
  for (const m of b.meshes) if (m) { m.visible = false; if (m.parent) m.parent.remove(m); if (m.geometry) m.geometry.dispose(); }
  b.count = 0; r.b = null;
}

/**
 * A wild island (no street grid): the cheap cousin of islandDataGen for the many islands of a bigger world. Same shape language as the city island (noisy coast,
 * beach, plateau, forested hills, rock on steep or high ground: all colours come from terrainColor), on a small grid of its own. Rm: coast radius in island metres.
 */
export function wildData(seed, Rm, Noise, o = {}) {
  const n = new Noise(seed), E = Rm * 1.5, N = o.N || Math.max(33, Math.min(121, Math.round(Rm / 9) | 1)), cs = (2 * E) / (N - 1), hg = new Float32Array(N * N), Hm = Math.max(6, Math.min(64, 0.05 * Rm)), f = 560 / Rm;
  const p1 = (seed % 97) * 0.13, p2 = (seed % 89) * 0.21, ax = 0.62 + 0.38 * ((seed % 53) / 52), ar = (seed % 61) * 0.103, ac = Math.cos(ar), as = Math.sin(ar), o1 = (seed % 71) * 0.37;   // every island its own outline: elongation, lobes, bays
  for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) {
    const x = -E + i * cs, z = -E + j * cs, ex = (x * ac + z * as) / (0.55 + 0.45 * ax), ez = (-x * as + z * ac) / ax, d = Math.hypot(ex, ez) * ax, th = Math.atan2(ez, ex);
    const cr = Rm * (0.86 + 0.46 * n.fbm(Math.cos(th) * 0.9 + 3.1 + o1, Math.sin(th) * 0.9 + 7.7, 3) + 0.1 * Math.sin(2 * th + p1) + 0.06 * Math.sin(5 * th + p2)), u = cr - d;
    let h;
    if (u < 0) { const s = -u * f; h = -Math.min(ISLE_DMAX, 0.06 * s + 0.0012 * s * s); }   /* ---- DEEP SEA ---- */
    else { const uu = u * f; h = 4.2 * Math.min(1, uu / 55) * (2 - Math.min(1, uu / 55)) + 0.5 * n.fbm(x * 0.02, z * 0.02, 2); const m = Math.max(0, Math.min(1, (uu - 70) / 260)); h += Hm * m * m * (3 - 2 * m) * (0.15 + 1.5 * Math.abs(n.fbm(x * 0.0045 * f + 40, z * 0.0045 * f + 40, 4))); }
    hg[j * N + i] = h;
  }
  const world = {
    seed, R0: Rm, E, N, cs, hg, noise: n,
    heightAt(x, z) { const fx = (x + E) / cs, fz = (z + E) / cs; if (!(fx >= 0 && fz >= 0 && fx <= N - 1 && fz <= N - 1)) return -ISLE_DMAX; const i = Math.min(N - 2, fx | 0), j = Math.min(N - 2, fz | 0), a = fx - i, b = fz - j; return (hg[j * N + i] * (1 - a) + hg[j * N + i + 1] * a) * (1 - b) + (hg[(j + 1) * N + i] * (1 - a) + hg[(j + 1) * N + i + 1] * a) * b; },
  };
  return { seed, world, city: null, wild: true };
}

/**
 * A land far bigger than an island, in the same shape language: built as a MODEL of radius Rv (model metres) and placed at whatever scale the bigger world needs, so its beach,
 * hills and colour bands keep their proportions at any size. Mountain ranges (ridged noise) rise out of plains; o.pads flat building sites of radius o.padR are levelled into
 * the plains for the cities that stand on it (returned as isl.sites, model metres). o.N: grid size, o.relief: highest ground as a fraction of Rv.
 */
export function landData(seed, Rv, Noise, o = {}) {
  const n = new Noise(seed), E = Rv * 1.5, N = (o.N || 97) | 1, cs = (2 * E) / (N - 1), hg = new Float32Array(N * N), Hm = (o.relief ?? 0.055) * Rv, f = 560 / Rv;
  const p1 = (seed % 97) * 0.13, p2 = (seed % 89) * 0.21, ax = 0.6 + 0.4 * ((seed % 53) / 52), ar = (seed % 61) * 0.103, ac = Math.cos(ar), as = Math.sin(ar), o1 = (seed % 71) * 0.37;
  let top = 1;
  for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) {
    const x = -E + i * cs, z = -E + j * cs, ex = (x * ac + z * as) / (0.55 + 0.45 * ax), ez = (-x * as + z * ac) / ax, d = Math.hypot(ex, ez) * ax, th = Math.atan2(ez, ex);
    const cr = Rv * (0.84 + 0.5 * n.fbm(Math.cos(th) * 1.1 + 3.1 + o1, Math.sin(th) * 1.1 + 7.7, 4) + 0.12 * Math.sin(2 * th + p1) + 0.07 * Math.sin(3 * th + p2)) + 0.05 * Rv * n.fbm(x * 6 / Rv + 11, z * 6 / Rv + 5, 3), u = cr - d;
    let h;
    if (u < 0) { const s = -u * f; h = -Math.min(ISLE_DMAX, 0.06 * s + 0.0012 * s * s); }   /* ---- DEEP SEA ---- */
    else {
      const uu = u * f, b = Math.min(1, uu / 45); h = 4.2 * b * (2 - b) + 1.6 * (0.5 + 0.5 * n.fbm(x * 0.012 * f, z * 0.012 * f, 2)) * b;
      const m = Math.max(0, Math.min(1, (uu - 55) / 230)), mask = Math.max(0, n.fbm(x * 0.0026 * f + 40, z * 0.0026 * f + 40, 3) * 1.6 + 0.25), rd = 1 - Math.abs(n.fbm(x * 0.0058 * f + 9, z * 0.0058 * f + 3, 4));
      h += Hm * m * m * (3 - 2 * m) * Math.min(1.5, mask) * (0.12 + 0.88 * rd * rd * rd);
    }
    hg[j * N + i] = h; if (h > top) top = h;
  }
  // building sites: flat plain, away from the coast and from each other
  const sites = [], want = o.pads | 0, padR = o.padR || 0, rng = new RNG((seed * 131 + 71) >>> 0), at = (x, z) => { const i = Math.round((x + E) / cs), j = Math.round((z + E) / cs); return i < 0 || j < 0 || i >= N || j >= N ? -60 : hg[j * N + i]; };
  for (let t = 0; t < want * 60 && sites.length < want; t++) {
    const a = rng.range(0, TAU), r = Math.sqrt(rng.next()) * Rv * 0.8, x = Math.cos(a) * r, z = Math.sin(a) * r, h0 = at(x, z); if (h0 < 4.4 || h0 > 4.4 + 0.22 * Hm) continue;
    let ok = true; for (let q = 0; q < 8 && ok; q++) { const hq = at(x + Math.cos(q * 0.785) * padR * 1.3, z + Math.sin(q * 0.785) * padR * 1.3); if (hq < 3.6 || Math.abs(hq - h0) > 0.1 * Hm + 3) ok = false; }
    if (!ok || sites.some((s) => Math.hypot(s.x - x, s.z - z) < padR * 2.6 + 3 * cs)) continue;
    sites.push({ x, z, h: h0, r: padR });
  }
  for (const s of sites) {
    const R1 = s.r + 1.6 * cs, R2 = R1 + Math.max(2.5 * cs, s.r), i0 = Math.max(0, Math.floor((s.x - R2 + E) / cs)), i1 = Math.min(N - 1, Math.ceil((s.x + R2 + E) / cs)), j0 = Math.max(0, Math.floor((s.z - R2 + E) / cs)), j1 = Math.min(N - 1, Math.ceil((s.z + R2 + E) / cs));
    for (let j = j0; j <= j1; j++) for (let i = i0; i <= i1; i++) { const d = Math.hypot(-E + i * cs - s.x, -E + j * cs - s.z); if (d >= R2) continue; const w = d <= R1 ? 1 : 1 - (d - R1) / (R2 - R1), q = j * N + i; if (hg[q] > 0.5) hg[q] += (s.h - hg[q]) * w * w * (3 - 2 * w); }
  }
  const world = {
    seed, R0: Rv, E, N, cs, hg, noise: n, top,
    heightAt(x, z) { const fx = (x + E) / cs, fz = (z + E) / cs; if (!(fx >= 0 && fz >= 0 && fx <= N - 1 && fz <= N - 1)) return -ISLE_DMAX; const i = Math.min(N - 2, fx | 0), j = Math.min(N - 2, fz | 0), a = fx - i, b = fz - j; return (hg[j * N + i] * (1 - a) + hg[j * N + i + 1] * a) * (1 - b) + (hg[(j + 1) * N + i] * (1 - a) + hg[(j + 1) * N + i + 1] * a) * b; },
  };
  return { seed, world, city: null, wild: true, big: true, sites, treeCap: 0, color: (nn, x, z, h, sl, c) => landColor(nn, x, z, h, sl, c, top) };
}
