/* ---- NIGHT ---- street light after dark, without a single light in the scene.
   One top-down light map of the city is painted on a canvas: a warm pool under the head of every street lamp that still stands, and a soft band of window
   light along the walls of every building whose lights are on. Building footprints are painted black, so nothing leaks indoors. The ground, the terrain,
   the building walls and the instanced props (people, cars, trees, benches) look it up by their world position and add it, times their own colour, to
   what they emit: asphalt, kerbs, road markings, the lower storeys and whatever stands under a lamp are lit; everything else keeps the moonlight.
   Walls look it up a step in front of themselves (along their normal), so a wall is lit by the street it faces and never by the one behind it.
   The map is repainted locally when a lamp falls or is eaten and when a building goes dark or comes down (checked twice a second).
   Cost: one texture read per pixel in those four shaders, compiled only at night (DM_NL define: day and sunset shaders are untouched). The low tiers
   read it on the ground and the terrain only, from a smaller map.
   POWER (js/power.js): a second, tiny map over the same rectangle says where there is still light: everything above, the windows and the lamps on the props are multiplied by it, at night and at sunset. */
import * as THREE from 'three';
import { LO } from './model_fx.js';
import { KINDS } from './kinds.js';
import { PITCH } from './city.js';
import { GRID, siegeMode, powerSetup, powerTick, powerOff, powerDead } from './power.js';   /* POWER: blocks whose light has failed */

const POOL_R = 14.5;      /* m: where a lamp's pool has faded to nothing */
const POOL_H = 3.9;     /* m: the falloff height of a pool (smaller = tighter pool; a little under the real 6.8 m, so the far side of a street stays darker than the lamp side) */
const HEAD_Z = 1.2;     /* m: the lamp head hangs this far in front of its pole (kinds.js / model_props.js lamp) */
const GAIN = 2.5;       /* pool brightness (times the surface colour) */
const MARGIN = 24;      /* m of black around the city (clamped lookups outside the map read black) */

const U = { uDmNLm: { value: null }, uDmNLr: { value: new THREE.Vector4(0, 0, 1, 1) } /* x0, z0, 1 / width, 1 / depth */, uDmNLk: { value: new THREE.Vector3(0, 0, 1.6) } /* gain, ground y, wall step (m) */, uDmPw: { value: null }, uDmNLs: { value: new THREE.Vector2(1, 1) } /* 1 / width, 1 / depth again, for the fragment stage */ };
/* the heads of the street lamps and the lit signals nearest to where the camera looks: the wet street mirrors them (js/surfaces.js). x, y, z, kind + strength: 1 lamp, 2 red, 3 amber, 4 green; 0 nothing */
export const LAMPS = 10, SIGS = 4; U.uDmLp = { value: Array.from({ length: LAMPS + SIGS }, () => new THREE.Vector4()) };
const PN = 96, PW = { d: new Uint8Array(PN * PN), idx: null, tex: null, ver: -1 }; PW.d.fill(255);
export { U as NL_U };   /* WEATHER: rain and splashes under a street lamp catch its light (js/weather.js reads the same map) */
const S = { cv: null, ctx: null, tex: null, spr: null, city: null, ents: null, world: null, lamps: [], seen: null, bst: null, x0: 0, z0: 0, k: 1, W: 0, H: 0, t: 0, up: false };

const VHEAD = '\n#ifdef DM_PW\nvarying vec3 vDmNL;\nvarying float vDmPw;\nuniform vec4 uDmNLr;\nuniform vec3 uDmNLk;\nuniform sampler2D uDmPw;\n#endif\n';
/* walls and props ask the power map once per vertex (a prop once for the whole thing, where it stands), the ground per pixel */
const vbody = (kind) => { const wall = kind === 'wall', prop = kind === 'prop'; return '\n#ifdef DM_PW\n{ vec4 dmQ = vec4( transformed, 1.0 );\n#ifdef USE_INSTANCING\ndmQ = instanceMatrix * dmQ;\n#endif\ndmQ = modelMatrix * dmQ; vec2 dmXZ = dmQ.xz;' + (wall ? ' dmXZ += normalize( mat3( modelMatrix ) * objectNormal ).xz * uDmNLk.z;' : '') + ' vDmNL = vec3( ( dmXZ - uDmNLr.xy ) * uDmNLr.zw, dmQ.y - uDmNLk.y );'
  + (kind === 'ground' ? ' vDmPw = 1.0;' : wall ? ' vDmPw = texture2D( uDmPw, vDmNL.xy ).r;' : '\n#ifdef USE_INSTANCING\n dmXZ = ( modelMatrix * vec4( instanceMatrix[ 3 ].xyz, 1.0 ) ).xz;\n#endif\n vDmPw = texture2D( uDmPw, ( dmXZ - uDmNLr.xy ) * uDmNLr.zw ).r;') + ' vDmPw = smoothstep( 0.12, 0.88, vDmPw ); }\n#endif\n'; };
const FHEAD = '\n#ifdef DM_PW\nvarying vec3 vDmNL;\nvarying float vDmPw;\nuniform vec3 uDmNLk;\nuniform sampler2D uDmPw;\nuniform vec2 uDmNLs;\n#endif\n#ifdef DM_NL\nuniform sampler2D uDmNLm;\n#endif\n';
/* how a surface answers the light: a share of its own colour plus a little that even black asphalt gives back (so a pool reads on the road and does not blow out a white wall or van); walls and props fade with height */
const RESP = { ground: ['0.42', '0.075', ''], wall: ['0.45', '0.03', ' * 0.6 * ( 1.0 - smoothstep( 2.5, 10.5, vDmNL.z ) )'], prop: ['0.5', '0.02', ' * 0.6 * ( 1.0 - smoothstep( 2.5, 10.5, vDmNL.z ) )'] };
const fbody = (kind) => '\n#ifdef DM_NL\n{ vec3 dmL = texture2D( uDmNLm, vDmNL.xy ).rgb; dmL *= dmL; totalEmissiveRadiance += ( diffuseColor.rgb * ' + RESP[kind][0] + ' + ' + RESP[kind][1] + ' ) * dmL * ( uDmNLk.x' + RESP[kind][2] + ' ); }\n#endif\n';
/* the last word on what shines: no power, no light. One window in thirty keeps a weak emergency lamp (a cell of the wall about two windows wide, a storey high) */
const pbody = (kind) => '\n#ifdef DM_PW\n{ float dmP = ' + (kind === 'ground' ? 'smoothstep( 0.12, 0.88, texture2D( uDmPw, vDmNL.xy ).r )' : 'vDmPw') + ';' + (kind === 'wall' ? ' if ( dmP < 0.999 ) { vec2 dmC = floor( vec2( ( vDmNL.x / uDmNLs.x + vDmNL.y / uDmNLs.y ) / 3.1, vDmNL.z / 3.2 ) ); dmP = max( dmP, 0.34 * step( 0.967, fract( sin( dot( dmC, vec2( 12.9898, 78.233 ) ) ) * 43758.5453 ) ) ); }' : '') + ' totalEmissiveRadiance *= dmP; }\n#endif\n';

/** install the lookups on a MeshStandardMaterial and switch them on. kind: 'ground' | 'wall' (looks up in front of the face, fades with height) | 'prop' (fades with height). map: with the street light map (night); without it only the power map */
export function nightFx(mat, kind, map = true) {
  if (!mat || !mat.isMeshStandardMaterial) return;
  if (!mat.userData.dmNL) {
    mat.userData.dmNL = kind; const prev = mat.onBeforeCompile;
    mat.onBeforeCompile = (sh, r) => {
      if (prev) prev.call(mat, sh, r); if (!mat.defines || mat.defines.DM_PW === undefined) return;
      sh.uniforms.uDmNLm = U.uDmNLm; sh.uniforms.uDmNLr = U.uDmNLr; sh.uniforms.uDmNLk = U.uDmNLk; sh.uniforms.uDmPw = U.uDmPw; sh.uniforms.uDmNLs = U.uDmNLs;
      sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>' + VHEAD).replace('#include <project_vertex>', '#include <project_vertex>' + vbody(kind));
      sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>' + FHEAD).replace('#include <emissivemap_fragment>', '#include <emissivemap_fragment>' + fbody(kind)).replace('#include <lights_physical_fragment>', pbody(kind) + '#include <lights_physical_fragment>');
    };
    const pk = mat.customProgramCacheKey ? mat.customProgramCacheKey.bind(mat) : null;
    mat.customProgramCacheKey = () => (pk ? pk() : '') + (mat.defines && mat.defines.DM_PW !== undefined ? '|dm-nl2-' + kind : '');
  }
  mat.defines = mat.defines || {}; if (mat.defines.DM_PW === undefined) { mat.defines.DM_PW = ''; mat.needsUpdate = true; } if (map && mat.defines.DM_NL === undefined) { mat.defines.DM_NL = ''; mat.needsUpdate = true; }
}

/* ---- the power map: one byte per 96th of the map, filled from the blocks when one of them changes ---- */
function powerMap() {
  const r = U.uDmNLr.value, id = (PW.idx = new Int32Array(PN * PN).fill(-1)), L = GRID.list, at = new Map(); L.forEach((b, i) => at.set(b.i + ',' + b.j, i));
  for (let j = 0; j < PN; j++) for (let i = 0; i < PN; i++) { const x = r.x + (i + 0.5) / PN / r.z, z = r.y + (j + 0.5) / PN / r.w, k = at.get(Math.round(x / PITCH) + ',' + Math.round(z / PITCH)); if (k !== undefined) id[j * PN + i] = k; }
}
function powerMap0() { if (!PW.tex) { PW.tex = new THREE.DataTexture(PW.d, PN, PN, THREE.RedFormat); PW.tex.magFilter = PW.tex.minFilter = THREE.LinearFilter; PW.tex.unpackAlignment = 1; } U.uDmPw.value = PW.tex; powerMap(); powerPaint(true); }
function powerPaint(force) {
  if (!PW.tex || (!force && PW.ver === GRID.ver)) return; PW.ver = GRID.ver; const d = PW.d, id = PW.idx, L = GRID.on ? GRID.list : null;
  for (let i = 0; i < d.length; i++) { const k = L && id ? id[i] : -1; d[i] = k >= 0 && k < L.length ? Math.round(255 * L[k].v) : 255; } PW.tex.needsUpdate = true;
}

function mk(w, h) { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; }
/* one lamp's pool, seen from above: the light on the ground under a lamp POOL_H up, faded out at POOL_R. Stored as its square root (the shaders square it): smoother dark end in 8 bits */
function sprite() {
  const n = 64, c = mk(n, n), g = c.getContext('2d'), gr = g.createRadialGradient(n / 2, n / 2, 0, n / 2, n / 2, n / 2);
  for (let i = 0; i <= 20; i++) { const u = i / 20, r = u * POOL_R, e = Math.min(1, Math.max(0, (u - 0.5) / 0.5)), I = Math.pow(1 / (1 + (r / POOL_H) * (r / POOL_H)), 1.5) * (1 - e * e * (3 - 2 * e)), v = Math.sqrt(I) * 0.9; gr.addColorStop(u, `rgb(${Math.round(255 * v)},${Math.round(214 * v)},${Math.round(156 * v)})`); }
  g.fillStyle = '#000'; g.fillRect(0, 0, n, n); g.fillStyle = gr; g.fillRect(0, 0, n, n); return c;
}
const lampOk = (e) => !!e.alive && !e.phys && !e.abs && !(e.top && e.top.s > 0) && !powerDead(e.x, e.z);
const bldState = (b) => (b.count <= 0 ? 0 : b.dark || powerDead(b.cx, b.cz) ? 1 : 2);

/* (re)paint the map inside the world rectangle x0..x1, z0..z1 */
function paint(x0, z0, x1, z1) {
  const c = S.ctx, k = S.k, X = (x) => (x - S.x0) * k, Z = (z) => (z - S.z0) * k;
  c.save(); c.beginPath(); c.rect(Math.floor(X(x0)), Math.floor(Z(z0)), Math.ceil((x1 - x0) * k) + 1, Math.ceil((z1 - z0) * k) + 1); c.clip();
  c.globalCompositeOperation = 'source-over'; c.fillStyle = '#000'; c.fillRect(0, 0, S.W, S.H);
  c.globalCompositeOperation = 'screen' /* square-root values: screening them adds the light itself closely enough, and where many lamps overlap it levels off instead of burning out */; const d = POOL_R * 2 * k;
  for (const L of S.lamps) { if (!L.ok || L.x + POOL_R < x0 || L.x - POOL_R > x1 || L.z + POOL_R < z0 || L.z - POOL_R > z1) continue; c.drawImage(S.spr, X(L.x) - d / 2, Z(L.z) - d / 2, d, d); }
  const B = S.city.buildings;
  /* window light on the pavement and up the wall: three stacked bands along the footprint, strongest at the wall */
  for (const b of B) {
    if (b.x1 + 6 < x0 || b.x0 - 6 > x1 || b.z1 + 6 < z0 || b.z0 - 6 > z1 || bldState(b) < 2) continue;
    const f = Math.min(1.15, Math.max(0, (b.litChance ?? 0.5) * (b.litMul ?? 1) / 0.55)); if (f < 0.08) continue; const v = 0.2 * Math.sqrt(f);
    c.strokeStyle = `rgb(${Math.round(255 * v)},${Math.round(206 * v)},${Math.round(150 * v)})`;
    for (const w of [2.4, 5.5, 10]) { c.lineWidth = w * k; c.strokeRect(X(b.x0), Z(b.z0), (b.x1 - b.x0) * k, (b.z1 - b.z0) * k); }
  }
  c.globalCompositeOperation = 'source-over'; c.fillStyle = '#000'; const ins = Math.min(0.6, 0.5 / k) * k;
  for (const b of B) { if (b.x1 < x0 || b.x0 > x1 || b.z1 < z0 || b.z0 > z1 || bldState(b) < 1) continue; c.fillRect(X(b.x0) + ins, Z(b.z0) + ins, (b.x1 - b.x0) * k - 2 * ins, (b.z1 - b.z0) * k - 2 * ins); }
  c.restore(); S.up = true;
}

/* new lamps (a chapter can plant its own) and lamps that fell, burned or were eaten since the last look; buildings that went dark or came down */
function scan(repaint) {
  const K = KINDS.lamp, list = K && K.batch ? K.batch.list : null, A = S.lamps;
  if (list) for (const e of list) { if (S.seen.has(e)) continue; S.seen.add(e); const s = e.s || 1; A.push({ e, x: e.x + Math.sin(e.yaw) * HEAD_Z * s, z: e.z + Math.cos(e.yaw) * HEAD_Z * s, ok: false }); }
  for (let i = A.length - 1; i >= 0; i--) {
    const L = A[i], ok = lampOk(L.e); if (ok !== L.ok) { L.ok = ok; if (repaint) paint(L.x - POOL_R, L.z - POOL_R, L.x + POOL_R, L.z + POOL_R); }
    if (!L.e.alive && !L.e.abs) { A[i] = A[A.length - 1]; A.pop(); }
  }
  const B = S.city.buildings, st = S.bst;
  for (let i = 0; i < B.length && i < st.length; i++) { const b = B[i], s = bldState(b); if (s !== st[i]) { st[i] = s; if (repaint) paint(b.x0 - 6, b.z0 - 6, b.x1 + 6, b.z1 + 6); } }
}

/** after the city and its props exist: bake the map and switch the lookups on (Game.build). At sunset only the power map: windows, signs and lamps burn then, but there are no pools */
export function nightSetup(G) {
  const C = G.city, E = G.ents, W = G.world; nightOff();
  powerSetup(G); if (!C || !E || !W || (W.moodKey !== 'night' && W.moodKey !== 'sunset') || C.isTierCity || !C.buildings || !C.groundMat) return false; const night = W.moodKey === 'night';
  let x0 = 1e9, z0 = 1e9, x1 = -1e9, z1 = -1e9, y = 0, n = 0;
  for (const b of C.buildings) { x0 = Math.min(x0, b.x0); z0 = Math.min(z0, b.z0); x1 = Math.max(x1, b.x1); z1 = Math.max(z1, b.z1); }
  const K = KINDS.lamp, list = K && K.batch ? K.batch.list : [];
  for (const e of list) { x0 = Math.min(x0, e.x); z0 = Math.min(z0, e.z); x1 = Math.max(x1, e.x); z1 = Math.max(z1, e.z); y += e.y; n++; }
  if (x1 <= x0 || z1 <= z0) return false;
  x0 -= MARGIN; z0 -= MARGIN; x1 += MARGIN; z1 += MARGIN; const ext = Math.max(x1 - x0, z1 - z0), cap = LO ? 768 : 1024 /* small enough to upload again in a millisecond or two when a lamp falls */, k = Math.min(1.25, cap / ext);   /* texels per metre */
  U.uDmNLr.value.set(x0, z0, 1 / (x1 - x0), 1 / (z1 - z0)); U.uDmNLk.value.set(GAIN, n ? y / n : (C.buildings[0] ? C.buildings[0].baseY : 0), 1.6); U.uDmNLs.value.set(1 / (x1 - x0), 1 / (z1 - z0));
  if (!night) { powerMap0(); nightFx(C.mat, 'wall', false); nightFx(E.propMat, 'prop', false); return true; }
  S.city = C; S.ents = E; S.world = W; S.x0 = x0; S.z0 = z0; S.k = k; S.W = Math.max(8, Math.ceil((x1 - x0) * k)); S.H = Math.max(8, Math.ceil((z1 - z0) * k));
  S.cv = mk(S.W, S.H); S.ctx = S.cv.getContext('2d'); if (!S.spr) S.spr = sprite();
  S.lamps = []; S.seen = new WeakSet(); S.bst = new Uint8Array(C.buildings.length); for (let i = 0; i < S.bst.length; i++) S.bst[i] = bldState(C.buildings[i]);
  scan(false); paint(x0, z0, x1, z1);
  const t = (S.tex = new THREE.CanvasTexture(S.cv)); t.colorSpace = THREE.NoColorSpace; t.flipY = false; t.wrapS = t.wrapT = THREE.ClampToEdgeWrapping; t.generateMipmaps = true; t.minFilter = THREE.LinearMipmapLinearFilter; t.magFilter = THREE.LinearFilter; S.up = false;
  U.uDmNLm.value = t; U.uDmNLr.value.set(x0, z0, k / S.W, k / S.H); U.uDmNLk.value.set(GAIN, n ? y / n : (C.buildings[0] ? C.buildings[0].baseY : 0), Math.max(1.6, 1.4 / k)); U.uDmNLs.value.set(k / S.W, k / S.H); powerMap0();
  nightFx(C.groundMat, 'ground'); nightFx(W.terrainMat, 'ground'); nightFx(C.mat, 'wall', !LO); nightFx(E.propMat, 'prop', !LO);
  S.t = 0.5; return true;
}
const ND = new Float64Array(LAMPS + 1), NI = new Int32Array(LAMPS + 1);
/* the n nearest of m things: d2(i) their squared distance (below 0: not there). Fills NI / ND, returns how many. The last of them fades out, so none ever pops */
function nearest(m, n, d2) { let c = 0; for (let i = 0; i < m; i++) { const d = d2(i); if (d < 0 || (c === n + 1 && d >= ND[c - 1])) continue; let j = c < n + 1 ? c++ : c - 1; while (j > 0 && ND[j - 1] > d) { ND[j] = ND[j - 1]; NI[j] = NI[j - 1]; j--; } ND[j] = d; NI[j] = i; } return c; }
let _px = 0, _pz = 0; const lampD = (i) => { const L = S.lamps[i]; return L.ok ? (L.x - _px) * (L.x - _px) + (L.z - _pz) * (L.z - _pz) : -1; };
let _V = null; const sigD = (i) => { const h = _V.heads[i], o = i * 48 + 12, a = _V.lensM; return h.vis && h.st >= 0 && h.st < 3 ? (a[o] - _px) * (a[o] - _px) + (a[o + 2] - _pz) * (a[o + 2] - _pz) : -1; };
function lampsNear(G) {
  const c = G.camera, e = c.matrixWorld.elements, l = Math.hypot(e[8], e[10]) || 1, A = U.uDmLp.value; _px = e[12] - e[8] / l * 20; _pz = e[14] - e[10] / l * 20;
  const far = (n, k) => { const q = k > n ? Math.sqrt(ND[n]) : 1e9; return (i) => Math.min(1, Math.max(0, (1 - Math.sqrt(ND[i]) / q) * 5)) * 0.98 + 0.01; };
  let k = nearest(S.lamps.length, LAMPS, lampD), f = far(LAMPS, k); for (let i = 0; i < LAMPS; i++) { if (i >= k) { A[i].w = 0; continue; } const L = S.lamps[NI[i]]; A[i].set(L.x, L.e.y + 6.84 * (L.e.s || 1), L.z, 1 + f(i)); }
  _V = G.ents.traffic && G.ents.traffic.viz; if (!_V || !_V.lensM || !_V.heads) k = 0; else k = nearest(_V.heads.length, SIGS, sigD); f = far(SIGS, k);
  for (let i = 0; i < SIGS; i++) { const a = A[LAMPS + i]; if (i >= k) { a.w = 0; continue; } const h = _V.heads[NI[i]], o = (NI[i] * 3 + h.st) * 16 + 12; a.set(_V.lensM[o], _V.lensM[o + 1], _V.lensM[o + 2], 2 + h.st + f(i)); }
}
/** per frame (Game.step): keeps the map in step with what was knocked down */
export function nightTick(G, dt) {
  if (!GRID.on && GRID.tried !== G.city && siegeMode(G)) { powerSetup(G); GRID.tried = G.city; if (PW.tex) powerMap(); }   /* a world built for another kind of match */
  if (powerTick(G, dt) || PW.ver !== GRID.ver) powerPaint(false);
  if (!S.tex) return; if (G.city !== S.city || G.ents !== S.ents) { U.uDmNLk.value.x = Math.max(0, U.uDmNLk.value.x - dt * 2); return; }   /* the hero outgrew the island (scale.js swap): its kept meshes fade back to plain moonlight */
  if (!LO) lampsNear(G);
  S.t -= dt; if (S.t > 0) return; S.t = 0.5;
  scan(true); if (S.up) { S.up = false; S.tex.needsUpdate = true; }
}
/** the world is torn down (Game.teardown) or rebuilt */
export function nightOff() {
  powerOff(); if (PW.tex) { PW.tex.dispose(); PW.tex = null; } PW.idx = null; PW.ver = -1; PW.d.fill(255);   /* the uniform keeps the (empty) texture: a material of the old world never samples nothing */
  if (S.tex) S.tex.dispose(); S.tex = null; S.cv = null; S.ctx = null; S.city = null; S.ents = null; S.world = null; S.lamps = []; S.seen = null; S.bst = null; U.uDmNLm.value = null; for (const a of U.uDmLp.value) a.w = 0;
}
