/* ---- NIGHT ---- street light after dark, without a single light in the scene.
   One top-down light map of the city is painted on a canvas: a warm pool under the head of every street lamp that still stands, and a soft band of window
   light along the walls of every building whose lights are on. Building footprints are painted black, so nothing leaks indoors. The ground, the terrain,
   the building walls and the instanced props (people, cars, trees, benches) look it up by their world position and add it, times their own colour, to
   what they emit: asphalt, kerbs, road markings, the lower storeys and whatever stands under a lamp are lit; everything else keeps the moonlight.
   Walls look it up a step in front of themselves (along their normal), so a wall is lit by the street it faces and never by the one behind it.
   The map is repainted locally when a lamp falls or is eaten and when a building goes dark or comes down (checked twice a second).
   Cost: one texture read per pixel in those four shaders, compiled only at night (DM_NL define: day and sunset shaders are untouched). The low tiers
   read it on the ground and the terrain only, from a smaller map. */
import * as THREE from 'three';
import { LO } from './model_fx.js';
import { KINDS } from './kinds.js';

const POOL_R = 17;      /* m: where a lamp's pool has faded to nothing */
const POOL_H = 5.2;     /* m: the falloff height of a pool (smaller = tighter pool; a little under the real 6.8 m, so the far side of a street stays darker than the lamp side) */
const HEAD_Z = 1.2;     /* m: the lamp head hangs this far in front of its pole (kinds.js / model_props.js lamp) */
const GAIN = 1.9;       /* pool brightness (times the surface colour) */
const MARGIN = 24;      /* m of black around the city (clamped lookups outside the map read black) */

const U = { uDmNLm: { value: null }, uDmNLr: { value: new THREE.Vector4(0, 0, 1, 1) } /* x0, z0, 1 / width, 1 / depth */, uDmNLk: { value: new THREE.Vector3(0, 0, 1.6) } /* gain, ground y, wall step (m) */ };
export { U as NL_U };   /* WEATHER: rain and splashes under a street lamp catch its light (js/weather.js reads the same map) */
const S = { cv: null, ctx: null, tex: null, spr: null, city: null, ents: null, world: null, lamps: [], seen: null, bst: null, x0: 0, z0: 0, k: 1, W: 0, H: 0, t: 0, up: false };

const VHEAD = '\n#ifdef DM_NL\nvarying vec3 vDmNL;\nuniform vec4 uDmNLr;\nuniform vec3 uDmNLk;\n#endif\n';
const vbody = (wall) => '\n#ifdef DM_NL\n{ vec4 dmQ = vec4( transformed, 1.0 );\n#ifdef USE_INSTANCING\ndmQ = instanceMatrix * dmQ;\n#endif\ndmQ = modelMatrix * dmQ; vec2 dmXZ = dmQ.xz;' + (wall ? ' dmXZ += normalize( mat3( modelMatrix ) * objectNormal ).xz * uDmNLk.z;' : '') + ' vDmNL = vec3( ( dmXZ - uDmNLr.xy ) * uDmNLr.zw, dmQ.y - uDmNLk.y ); }\n#endif\n';
const FHEAD = '\n#ifdef DM_NL\nvarying vec3 vDmNL;\nuniform sampler2D uDmNLm;\nuniform vec3 uDmNLk;\n#endif\n';
/* how a surface answers the light: a share of its own colour plus a little that even black asphalt gives back (so a pool reads on the road and does not blow out a white wall or van); walls and props fade with height */
const RESP = { ground: ['0.42', '0.075', ''], wall: ['0.45', '0.03', ' * 0.6 * ( 1.0 - smoothstep( 2.5, 10.5, vDmNL.z ) )'], prop: ['0.5', '0.02', ' * 0.6 * ( 1.0 - smoothstep( 2.5, 10.5, vDmNL.z ) )'] };
const fbody = (kind) => '\n#ifdef DM_NL\n{ vec3 dmL = texture2D( uDmNLm, vDmNL.xy ).rgb; dmL *= dmL; totalEmissiveRadiance += ( diffuseColor.rgb * ' + RESP[kind][0] + ' + ' + RESP[kind][1] + ' ) * dmL * ( uDmNLk.x' + RESP[kind][2] + ' ); }\n#endif\n';

/** install the light-map lookup on a MeshStandardMaterial and switch it on. kind: 'ground' | 'wall' (looks up in front of the face, fades with height) | 'prop' (fades with height) */
export function nightFx(mat, kind) {
  if (!mat || !mat.isMeshStandardMaterial) return;
  if (!mat.userData.dmNL) {
    mat.userData.dmNL = kind; const prev = mat.onBeforeCompile;
    mat.onBeforeCompile = (sh, r) => {
      if (prev) prev.call(mat, sh, r); if (!mat.defines || mat.defines.DM_NL === undefined) return;
      sh.uniforms.uDmNLm = U.uDmNLm; sh.uniforms.uDmNLr = U.uDmNLr; sh.uniforms.uDmNLk = U.uDmNLk;
      sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>' + VHEAD).replace('#include <project_vertex>', '#include <project_vertex>' + vbody(kind === 'wall'));
      sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>' + FHEAD).replace('#include <emissivemap_fragment>', '#include <emissivemap_fragment>' + fbody(kind));
    };
    const pk = mat.customProgramCacheKey ? mat.customProgramCacheKey.bind(mat) : null;
    mat.customProgramCacheKey = () => (pk ? pk() : '') + (mat.defines && mat.defines.DM_NL !== undefined ? '|dm-nl-' + kind : '');
  }
  mat.defines = mat.defines || {}; if (mat.defines.DM_NL === undefined) { mat.defines.DM_NL = ''; mat.needsUpdate = true; }
}

function mk(w, h) { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; }
/* one lamp's pool, seen from above: the light on the ground under a lamp POOL_H up, faded out at POOL_R. Stored as its square root (the shaders square it): smoother dark end in 8 bits */
function sprite() {
  const n = 64, c = mk(n, n), g = c.getContext('2d'), gr = g.createRadialGradient(n / 2, n / 2, 0, n / 2, n / 2, n / 2);
  for (let i = 0; i <= 20; i++) { const u = i / 20, r = u * POOL_R, e = Math.min(1, Math.max(0, (u - 0.5) / 0.5)), I = Math.pow(1 / (1 + (r / POOL_H) * (r / POOL_H)), 1.5) * (1 - e * e * (3 - 2 * e)), v = Math.sqrt(I) * 0.9; gr.addColorStop(u, `rgb(${Math.round(255 * v)},${Math.round(222 * v)},${Math.round(172 * v)})`); }
  g.fillStyle = '#000'; g.fillRect(0, 0, n, n); g.fillStyle = gr; g.fillRect(0, 0, n, n); return c;
}
const lampOk = (e) => !!e.alive && !e.phys && !e.abs && !(e.top && e.top.s > 0);
const bldState = (b) => (b.count <= 0 ? 0 : b.dark ? 1 : 2);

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
    const f = Math.min(1.15, Math.max(0, (b.litChance ?? 0.5) * (b.litMul ?? 1) / 0.55)); if (f < 0.08) continue; const v = 0.17 * Math.sqrt(f);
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

/** after the city and its props exist: bake the map and switch the lookups on (night only; Game.build) */
export function nightSetup(G) {
  const C = G.city, E = G.ents, W = G.world; nightOff();
  if (!C || !E || !W || W.moodKey !== 'night' || C.isTierCity || !C.buildings || !C.groundMat) return false;
  let x0 = 1e9, z0 = 1e9, x1 = -1e9, z1 = -1e9, y = 0, n = 0;
  for (const b of C.buildings) { x0 = Math.min(x0, b.x0); z0 = Math.min(z0, b.z0); x1 = Math.max(x1, b.x1); z1 = Math.max(z1, b.z1); }
  const K = KINDS.lamp, list = K && K.batch ? K.batch.list : [];
  for (const e of list) { x0 = Math.min(x0, e.x); z0 = Math.min(z0, e.z); x1 = Math.max(x1, e.x); z1 = Math.max(z1, e.z); y += e.y; n++; }
  if (x1 <= x0 || z1 <= z0) return false;
  x0 -= MARGIN; z0 -= MARGIN; x1 += MARGIN; z1 += MARGIN; const ext = Math.max(x1 - x0, z1 - z0), cap = LO ? 768 : 1024 /* small enough to upload again in a millisecond or two when a lamp falls */, k = Math.min(1.25, cap / ext);   /* texels per metre */
  S.city = C; S.ents = E; S.world = W; S.x0 = x0; S.z0 = z0; S.k = k; S.W = Math.max(8, Math.ceil((x1 - x0) * k)); S.H = Math.max(8, Math.ceil((z1 - z0) * k));
  S.cv = mk(S.W, S.H); S.ctx = S.cv.getContext('2d'); if (!S.spr) S.spr = sprite();
  S.lamps = []; S.seen = new WeakSet(); S.bst = new Uint8Array(C.buildings.length); for (let i = 0; i < S.bst.length; i++) S.bst[i] = bldState(C.buildings[i]);
  scan(false); paint(x0, z0, x1, z1);
  const t = (S.tex = new THREE.CanvasTexture(S.cv)); t.colorSpace = THREE.NoColorSpace; t.flipY = false; t.wrapS = t.wrapT = THREE.ClampToEdgeWrapping; t.generateMipmaps = true; t.minFilter = THREE.LinearMipmapLinearFilter; t.magFilter = THREE.LinearFilter; S.up = false;
  U.uDmNLm.value = t; U.uDmNLr.value.set(x0, z0, k / S.W, k / S.H); U.uDmNLk.value.set(GAIN, n ? y / n : (C.buildings[0] ? C.buildings[0].baseY : 0), Math.max(1.6, 1.4 / k));
  nightFx(C.groundMat, 'ground'); nightFx(W.terrainMat, 'ground'); if (!LO) { nightFx(C.mat, 'wall'); nightFx(E.propMat, 'prop'); }
  S.t = 0.5; return true;
}
/** per frame (Game.step): keeps the map in step with what was knocked down */
export function nightTick(G, dt) {
  if (!S.tex) return; if (G.city !== S.city || G.ents !== S.ents) { U.uDmNLk.value.x = Math.max(0, U.uDmNLk.value.x - dt * 2); return; }   /* the hero outgrew the island (scale.js swap): its kept meshes fade back to plain moonlight */
  S.t -= dt; if (S.t > 0) return; S.t = 0.5;
  scan(true); if (S.up) { S.up = false; S.tex.needsUpdate = true; }
}
/** the world is torn down (Game.teardown) or rebuilt */
export function nightOff() {
  if (S.tex) S.tex.dispose(); S.tex = null; S.cv = null; S.ctx = null; S.city = null; S.ents = null; S.world = null; S.lamps = []; S.seen = null; S.bst = null; U.uDmNLm.value = null;
}
