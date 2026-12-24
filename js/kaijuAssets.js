// KAIJU ASSETS: which file set of the kaiju pack a device loads, and the sharing / freeing of its GPU memory. Used by js/kaijuModel.js only.
//   * phone / low set: each form of kaiju/game.json carries `lo` (kaiju/<sp>/<sp>_f<N>_lo.glb + <sp>_f<N>_lo_<map>.webp side maps):
//     textures 512 (f0, f1) / 1024 (f2, f3) instead of 1024 / 2048, LOD0 meshes left out (setLOD clamps to minLOD = 1). Picked on LO tiers
//     (js/model_fx.js: q = low / mobile, phones) and whenever the game runs the mobile quality (Q.fpsCap). ?kzlo=1 / ?kzlo=0 force it.
//   * sharing: monsters of one species and form share one GLB parse (geometry + its 4 textures, through SkeletonUtils.clone and material.clone)
//     and the 6 side maps (sideTex below); each creature owns only its skeleton, materials and uniforms.
//   * freeing: every creature holds one reference on its GLB parse and its side maps (creature.free() gives them back); a parse or a map no creature
//     uses is disposed at the next collect() (after a growth swap, at the end of prepKaiju, when a new session starts).
import * as THREE from 'three';
import { LO } from './model_fx.js';

const qp = typeof location !== 'undefined' ? new URLSearchParams(location.search).get('kzlo') : null;
export const kzStats = { gltfLive: 0, gltfFreed: 0, texLive: 0, texFreed: 0 };
/** true: this device loads the lo set */
export const kzLo = (g) => (qp === '1' ? true : qp === '0' ? false : LO || !!(g && g.Q && g.Q.fpsCap));
const loForms = new WeakMap();
/** the form record to load (the same object for the same form, so caches can key on it) */
export function pickForm(form, g) {
  if (!form || !form.lo || !kzLo(g)) return form; let f = loForms.get(form);
  if (!f) { f = Object.assign({}, form, { glb: form.lo.glb, atlasResolution: form.lo.atlasResolution, totalBytes: form.lo.totalBytes, minLOD: form.lo.minLOD | 0, hi: form }); loForms.set(form, f); }
  return f;
}

// ---- refcounted caches: key -> { p: Promise, n: references, v: the value once loaded }
const gl = new Map(), tx = new Map();
function take(map, key, make) { let e = map.get(key); if (!e) { e = { n: 0, v: null, p: null }; e.p = make().then((v) => { e.v = v; return v; }); e.p.catch(() => { if (map.get(key) === e) map.delete(key); }); map.set(key, e); } e.n++; return e.p; }
function give(map, key) { const e = map.get(key); if (e) e.n = Math.max(0, e.n - 1); }
/** a GLB parse shared by every creature of that file: load(url) makes it the first time */
export const takeGltf = (key, load) => take(gl, key, load);
export const giveGltf = (key) => give(gl, key);
/** a side map shared by every creature of that form (flipY false, sRGB for colour maps, as kaiju/runtime.js loads them) */
const loader = new THREE.TextureLoader();
/* SPEED: these maps are the same file for the forms 0 and 1, and for 2 and 3: fetched and held once (tools/test/speed.js compares the files) */
export const SAME = { deepmaw: ['order', 'charge_emissive', 'wounded_emissive'], skritch: ['order', 'wounded_emissive'] };
export const sameAs = (url) => { const m = /(deepmaw|skritch)_f([13])(_lo)?_(\w+)\.webp$/.exec(url); return m && SAME[m[1]].includes(m[4]) ? url.slice(0, m.index) + `${m[1]}_f${m[2] - 1}${m[3] || ''}_${m[4]}.webp` : url; };
export const sideTex = (u0, srgb, url = sameAs(u0)) => take(tx, url, () => loader.loadAsync(url).then((t) => { t.flipY = false; if (srgb) t.colorSpace = THREE.SRGBColorSpace; return t; }));
export const giveTex = (url) => give(tx, sameAs(url));

function freeGltf(g) {
  const seen = new Set();
  g.scene.traverse((o) => { if (o.geometry && !seen.has(o.geometry)) { seen.add(o.geometry); o.geometry.dispose(); } const ms = o.material ? (Array.isArray(o.material) ? o.material : [o.material]) : []; for (const m of ms) { if (seen.has(m)) continue; seen.add(m); for (const k in m) { const v = m[k]; if (v && v.isTexture && !seen.has(v)) { seen.add(v); v.dispose(); } } m.dispose(); } if (o.isSkinnedMesh && o.skeleton && !seen.has(o.skeleton)) { seen.add(o.skeleton); o.skeleton.dispose(); } });
}
/** dispose every GLB parse and side map no creature holds (a load still in flight is left alone) */
export function collect() {
  for (const [k, e] of gl) if (e.n <= 0 && e.v) { gl.delete(k); try { freeGltf(e.v.g || e.v); } catch (err) { console.warn('kaiju free', err); } kzStats.gltfFreed++; }
  for (const [k, e] of tx) if (e.n <= 0 && e.v) { tx.delete(k); e.v.dispose(); kzStats.texFreed++; }
  kzStats.gltfLive = gl.size; kzStats.texLive = tx.size;
}
/** what is cached now (tests): GLB keys and side-map urls with their reference counts */
export const kzCache = () => ({ gltf: [...gl].map(([k, e]) => k + ':' + e.n), tex: [...tx].map(([k, e]) => k.split('/').pop() + ':' + e.n) });
