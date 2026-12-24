// KAIJU: the rigged GLB models of kaiju/ drawn in place of the procedural monster meshes.
// The procedural model (monsterModel.js) still exists and still animates: it is the source of every pose value the game writes (jaw, head yaw,
// eat / swallow poses, mouth point for fallback) and the automatic fallback. When a GLB form is ready it is added to the model's group
// (metres of the pack = R units of the game: the pack's height 2.3 is the game's displayed height 2.3 R) and the procedural root is hidden.
//   * on: both channels; off: ?kaiju=0. Load failure -> procedural model.
//   * loading: Game.build -> prepKaiju (behind the loading screen, before the warm-up compile): the current form of each monster.
//     The next form is prefetched (decoded, textures uploaded, programs compiled) once the monster is a fifth of the way to it, and swapped
//     in the frame the procedural model changes form.
//   * per frame: animateMonster -> M.kz.tick: walk cycle (setLimb), tail sway, head aim (setTurn), jaw (setJaw), charge (setCharge),
//     injury (setDamage), blink / snarl / squint, Ferrox visor (tick), LOD by size on screen, mouth and chest anchors (model.mouth / model.chestK).
//   * API for other modules: model.kz.setEmissiveBoost(k, colour) adds a uniform radiance to every kaiju material; model.kz.materials().
import { shadePatch, shadeK } from './bounce.js';   /* BOUNCE: the light of the street a monster stands in */
import * as THREE from 'three';
/* Loaded lazily: a host without the loader keeps the procedural models instead of failing the whole game. */
let GLTFLoader = null; const gltfMod = () => (GLTFLoader ? Promise.resolve() : import('three/addons/loaders/GLTFLoader.js').then((m) => { GLTFLoader = m.GLTFLoader; }));
import { clone as skClone } from 'three/addons/utils/SkeletonUtils.js';
import { bindKaiju } from '../kaiju/runtime.js';
import { bindAbyssal } from './abyssalRig.js';
import { growthM, PALETTES } from './monsterModel.js';
import { fleshOut } from './flesh.js';   /* ULTRA lane: finer bodies, scutes, horns */
import { pickForm, takeGltf, giveGltf, sideTex, giveTex, collect } from './kaijuAssets.js';   /* phone set, shared GLB parses / side maps, freeing */
import { canPack, pack as packTex } from './bc7.js';   /* SPEED: maps compressed on the graphics card */
import { kzCosmic } from './kaijuCosmic.js';   /* chapters 12-13: the space look */
import { bitePatch } from './bitemarks.js';   /* MELEE lane: bite marks in the skin */
import { bodyPose } from './body_pose.js';   /* BODY: limping, crawling, headless; last of all poses */
import { bodyPatch, bodyWarm, bodyFree } from './body_draw.js';   /* BODY: missing limbs, bites and burns that take pieces out */
import { meleePose } from './melee_pose.js';   /* MELEE lane: grapple, chomp and consume poses, after the base pose */
import { weightPose, weightPatch } from './weight.js';   /* WEIGHT lane: springs, feet, wet skin; last of all */
import { alivePose, aliveHands, aliveMouth } from './alive.js';   /* ALIVE lane: attention, breath, condition, acts of its own */
import { poseKaiju } from './kaijuAnim.js';   /* every pose of the procedural model, on the GLB */

const ROOT = './kaiju/';
const qp = typeof location !== 'undefined' ? new URLSearchParams(location.search).get('kaiju') : null;
export const KAIJU_ON = qp !== '0';   /* the rigged kaiju models are on in every build (main and beta); ?kaiju=0 falls back to the procedural monsters */
const SPECIES = ['deepmaw', 'ferrox', 'gormaul', 'skritch'], QUAD = { gormaul: 1, skritch: 1 };
const MAPS = ['wounded_basecolor', 'wounded_normal', 'wounded_orm', 'wounded_emissive', 'charge_emissive', 'order'];
const PACK = { map: false, roughnessMap: false, metalnessMap: false, aoMap: false, wounded_orm: false, emissiveMap: false, normalMap: true, wounded_basecolor: false, wounded_emissive: false, charge_emissive: false, wounded_normal: true, order: true };   /* true: BC5 (red and green only) */
const D2R = Math.PI / 180, R2D = 180 / Math.PI, clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
export const kaijuStats = { loads: 0, fails: 0, swaps: 0, prefetch: 0, prepMs: 0, ms: 0, frames: 0, log: [] };
let pack = null, game = null; const live = new Set();
const formOfM = (m) => (m < 0.5 ? 0 : m < 1.5 ? 1 : m < 2.5 ? 2 : 3);

/* Hosts that cannot serve .glb list each model's own URL in assets.json; a missing map means the relative path. */
const ON_FILE = typeof location === 'undefined' || location.protocol === 'file:' || /^(localhost|127\.|\[::1\])/.test(location.hostname); /* local dev serves .glb itself */
function loadPack() { return pack || (pack = Promise.all([fetch(ROOT + 'game.json').then((r) => { if (!r.ok) throw new Error('kaiju pack ' + r.status); return r.json(); }), ON_FILE ? {} : fetch(ROOT + 'assets.json').then((r) => (r.ok ? r.json() : {}), () => ({})).catch(() => ({}))]).then(([P, A]) => { P.glbUrl = (g) => (A && A[g]) || ROOT + g; P.hasGlb = (g) => ON_FILE || !!(A && A[g]); return P; })); }
/** one reference on the shared GLB parse of a form (the phone set on LO / mobile tiers, js/kaijuAssets.js): give it back with giveGltf(key) */
async function loadGltf(sp, f) {
  const [P] = await Promise.all([loadPack(), gltfMod()]), hi = sp === 'abyssal' ? { glb: 'abyssal/abyssal.glb', glow: PALETTES[sp].glowHex } : P.characters[sp].forms[f], lo = pickForm(hi, game), form = P.hasGlb(lo.glb) ? lo : hi, key = form.glb, url = P.glbUrl(form.glb);   /* a host whose asset map lacks the phone file keeps the full set */
  const g = await takeGltf(key, () => new GLTFLoader().loadAsync(url).catch((e) => { if (url === ROOT + form.glb) throw e; return new GLTFLoader().loadAsync(ROOT + form.glb); }).then((v) => sp === 'abyssal' ? v : fleshOut(v, sp, form, game)));
  return { g, form, key };
}
const _c = new THREE.Color();
/** every skinned mesh of a pack model is bound to the same skin, but the loader and SkeletonUtils.clone give each its own Skeleton: one bone texture
 *  and one bone-matrix update per mesh per frame (~70 visible meshes). Bind them all to the first one's skeleton when bones, inverses and bind matrix match. */
function oneSkeleton(scene) {
  let s0 = null, b0 = null; scene.traverse((o) => { if (!o.isSkinnedMesh || !o.skeleton) return; const s = o.skeleton; if (!s0) { s0 = s; b0 = o.bindMatrix; return; }
    if (s !== s0 && s.bones.length === s0.bones.length && o.bindMatrix.equals(b0) && s.bones.every((b, i) => b === s0.bones[i] && s.boneInverses[i].equals(s0.boneInverses[i]))) o.skeleton = s0; });
}
/** SPEED: three.js keeps one current program per material. Meshes of one material that need different programs (number of morph targets, colours ...) made it work out the program anew at every switch,
 *  some 36 times per creature and frame. So: a copy of the material for each kind of mesh, in the picture and in the shadow maps (the number of programs stays the same) */
const shapeOf = (o) => { const g = o.geometry, a = g.attributes, m = g.morphAttributes, n = m.position || m.normal || m.color; return [o.isSkinnedMesh ? 's' : 'm', n ? n.length : 0, m.normal ? 1 : 0, m.color ? 1 : 0, a.color ? a.color.itemSize : 0, a.tangent ? 1 : 0].join(); };
const depths = new Map(); function depthOf(s) { let d = depths.get(s); if (!d) depths.set(s, (d = new THREE.MeshDepthMaterial({ depthPacking: THREE.RGBADepthPacking }))); return d; }
/** one independently driven creature: a clone of the cached GLB (geometry and GLB textures shared), its own materials, skeleton and uniforms */
/* SPEED: on the title screen and in the menu's portraits nobody is hurt or charging: the six side maps (2.8 MB a form) are not fetched, one black dot stands in */
let dot = null; const blank = () => dot || ((dot = new THREE.DataTexture(new Uint8Array([0, 0, 0, 255]), 1, 1)), (dot.needsUpdate = true), dot);
async function creature(sp, f, show = false) {
  const { g, form, key } = await loadGltf(sp, f), mm = new Map(), urls = []; let scene, c;
  try {
    scene = skClone(g.scene); oneSkeleton(scene);
    scene.traverse((o) => { if (o.material && !Array.isArray(o.material)) { const s = o.isMesh ? shapeOf(o) : '', q = o.material.uuid + s; let c = mm.get(q); if (!c) { c = o.material.clone(); mm.set(q, c); } o.material = c; if (s) o.customDepthMaterial = o.userData.dep = depthOf(s); } if (o.isMesh) { o.castShadow = true; o.receiveShadow = false; } });   /* SPEED: one material per program */
    c = sp === 'abyssal' ? await bindAbyssal(scene) : await bindKaiju({ scene }, form, ROOT + sp + '/', (u, srgb) => { if (show) return blank(); urls.push(u); return sideTex(u, srgb); });   /* side maps shared by every creature of the form */
  } catch (e) { giveGltf(key); for (const u of urls) giveTex(u); throw e; }
  c.form = form; c.f = f; c.sp = sp; c.side = {};
  if (form.minLOD) { const set = c.setLOD; c.setLOD = (L) => set(Math.max(form.minLOD, L)); c.setLOD(0); }   /* the phone set has no LOD0 meshes */
  /** give everything back: its materials and skeletons, its references on the GLB parse and the side maps (disposed by collect() once unused) */
  c.free = () => { if (c.freed) return; c.freed = true; if (c.scene.parent) c.scene.parent.remove(c.scene); try { bodyFree(c); for (const m of c.mats) m.dispose(); if (c.pose) c.dispose(); else c.scene.traverse((o) => { if (o.isSkinnedMesh && o.skeleton) o.skeleton.dispose(); }); } catch (e) { /* gone */ } for (const u of urls) giveTex(u); giveGltf(key); };
  /* extra uniforms on top of the pack's shader: glow amount, hit / evolve flash, an emissive boost for other modules (star ending) */
  const K = c.K = { uKzG: { value: 1 }, uKzF: { value: new THREE.Color(0) }, uKzR: { value: new THREE.Color(0) }, uKzB: { value: new THREE.Color(0) }, ...shadeK() }; c.mats = [...mm.values()];
  for (const mat of c.mats) {
    const ob = mat.onBeforeCompile, key = mat.customProgramCacheKey();
    mat.onBeforeCompile = function (sh, r) { ob.call(this, sh, r); c.U = sh.uniforms; Object.assign(sh.uniforms, K); sh.fragmentShader = 'uniform float uKzG; uniform vec3 uKzF, uKzR, uKzB;\n' + sh.fragmentShader.replace('#include <lights_fragment_begin>', 'totalEmissiveRadiance = totalEmissiveRadiance * uKzG + uKzF + uKzB + uKzR * pow( 1.0 - clamp( dot( normal, normalize( vViewPosition ) ), 0.0, 1.0 ), 2.0 );\n#include <lights_fragment_begin>'); if (!c.pose) { bitePatch(sh, mat, c); bodyPatch(sh, mat, c); weightPatch(sh, mat, c); } shadePatch(sh, K); };
    mat.customProgramCacheKey = () => key + '-kz4'; mat.needsUpdate = true;
  }
  for (const n of ['anchor_mouth', 'anchor_chest']) c.side[n] = scene.getObjectByName(n);
  kaijuStats.loads++;
  if (c.pose) return c;
  c.legL = Math.max(0.2, form.bones.hips.position[1]); const kp = form.rom_test.poses;
  c.kneeS = Math.sign((kp['Knee B'].shin_L[1] - kp['Knee A'].shin_L[1]) || 1);
  c.tail = []; for (const n in form.bones) if (/^(x_)?tail_\d+$/.test(n)) c.tail.push(c.bones[n]);
  c.hipY = c.bones.hips.position.y;
  return c;
}
/** upload the textures and compile the programs of a creature now (behind the loader, or for a prefetched form between frames) */
async function warm(c) {
  const G = game, r = G && G.renderer; if (!r || !G.camera) return;
  const rt = G.composer && G.composer.readBuffer, sc = G.scene, un = c.pose ? null : bodyWarm(c);
  try { if (rt) r.setRenderTarget(rt); const p = r.compileAsync(c.scene, G.camera, sc); if (rt) r.setRenderTarget(null); await p; } catch (e) { if (rt) r.setRenderTarget(null); /* the first frame compiles it */ } if (un) un();
  /* SPEED: a quarter of the memory: colours, roughness and metal as BC7, normals and the order map (two channels each) as BC5. Ultra keeps them as they are.
     In the middle of play one map a frame, not a form's ten (200 MB) in one */
  const seen = new Set(), bc = !c.pose && !(G.Q && G.Q.ultra) && canPack(r), up = async (t, k) => { if (!t || !t.isTexture || seen.has(t)) return; seen.add(t); if (G.state === 'play' && !r.properties.get(t).__webglTexture) await new Promise((q) => setTimeout(q, 24)); try { r.initTexture(t); if (bc && PACK[k] !== undefined) packTex(r, t, PACK[k]); } catch (e) { /* drawn later */ } };
  for (const m of c.mats) for (const k of ['roughnessMap', 'metalnessMap', 'aoMap', 'map', 'normalMap', 'emissiveMap']) await up(m[k], k);
  if (c.U) for (const k of MAPS) await up(c.U[k] && c.U[k].value, k);
}

/** Monster constructor: give a monster's procedural model a kaiju slot (nothing is loaded here) */
export function attachKaiju(mon) {
  if (KAIJU_ON && mon.game) { sweep(mon.game); if (mon.game.cfg && mon.game.cfg.attract) collect(); }   /* a new session frees the last one's forms (the title screen draws none) */
  const M = mon.model; if (!KAIJU_ON || !M || M.human || !M.root || M.kz || !PALETTES[mon.palKey] || (mon.game && mon.game.cfg && mon.game.cfg.attract && !mon.isPlayer)) return;   /* the title screen: only its hero (the rival is hidden there) */
  M.kz = new Slot(mon, M); game = mon.game;
}
/** a model-only actor (cut-scene newborns, the fort's prototype): a kaiju slot on a procedural model that has no Monster; animateMonster drives it as usual.
 *  forms: the forms to start loading now (in the background; the procedural model shows until the first is mounted) */
export function attachKaijuModel(M, key, g, forms = []) {
  if (!KAIJU_ON || !M || !M.root || M.kz || !SPECIES.includes(key)) return null; if (g) game = g;
  const kz = M.kz = new Slot({ palKey: key, game: g, stub: true }, M);
  for (const f of forms) kz.get(f).then((c) => { if (kz.f < 0 || (kz.f !== formOfM(M.m) && c.f === formOfM(M.m))) kz.mount(c); }, () => { /* procedural kept */ });
  return kz;
}
/** a posed, standalone creature for the menu pickers' portraits (ui_menuart.js): { group, parts.head, mouth, dispose() }. dispose() frees the GPU copy
 *  again unless a game had already loaded that form (a menu visit must not keep four large forms resident) */
export async function kaijuShowcase(sp, f = 2, g) {
  if (!KAIJU_ON || !SPECIES.includes(sp)) return null; if (g) game = g;
  const c = await creature(sp, f, true); await warm(c);
  c.setLOD(0); c.setDamage(0); c.setCharge(0); c.setJaw(c.form.jaw.rest + 16); c.setTurn(0); for (const k of ['snarl_L', 'snarl_R']) c.morph(k, 0.45); c.morph('brow_angry', 0.6);
  const group = new THREE.Group(); group.add(c.scene); group.updateMatrixWorld(true); const a = c.side.anchor_mouth, mouth = { x: 0, y: 1.6, z: 1 };
  if (a) { _v.setFromMatrixPosition(a.matrixWorld); mouth.x = _v.x; mouth.y = _v.y; mouth.z = _v.z; }
  return { group, parts: { head: c.bones.head }, mouth, kzShow: c, dispose() { try { c.free(); } catch (e) { /* gone */ } collect(); } };   /* refcounted (js/kaijuAssets.js): a form a game still holds stays */
}
/** Game.build, behind the loading screen: load and mount each monster's current form, then start the prefetch of the next one */
export async function prepKaiju(g) {
  game = g; if (!KAIJU_ON) return; const t0 = performance.now();
  const L = (g.monsters || []).filter((m) => m.model && m.model.kz);
  await Promise.all(L.map(async (m) => {
    const kz = m.model.kz, R = m.formR ? m.formR() : Math.max(m.R, g.tier > 0 ? 17 : 0); let f = Math.max(formOfM(growthM(R)), m.maxForm | 0, g.tier > 0 ? 3 : 0);
    if (g.cfg && g.cfg.attract) f = 2;   /* Game.buildAttract pre-sizes the title hero to its adult form after the build */
    else if (g.cfg && g.cfg.deep && !m.isPlayer && m.palKey === 'ferrox') f = 1;   /* STORY:water story_deep.js holds PROTO FERROX at the Proto Mk-I body (m 1.12) */
    try { const c = await Promise.race([kz.get(f), new Promise((_, no) => setTimeout(() => no(new Error('kaiju load timeout')), 45000))]); kz.mount(c); } catch (e) { kaijuStats.fails++; console.warn('kaiju: procedural model kept', e && e.message); }
  }));
  try { warmDraw(g, L); } catch (e) { console.warn('kaiju warm draw', e); }
  sweep(g); collect();   /* forms of the last session that this one does not use */
  kaijuStats.prepMs = Math.round(performance.now() - t0);
}

/** one draw of the mounted creatures (every LOD and breakable shown) with the rest of the scene hidden, into the composer's buffer, behind the loader:
 *  the shadow-pass programs, morph-target and bone textures and vertex buffers are made now instead of in the first frames of play */
function warmDraw(g, L) {
  const r = g.renderer, sc = g.scene, rt = g.composer && g.composer.readBuffer, keep = new Set(L.map((m) => m.model.group)), hid = [], shown = [], undo = [];
  const lit = (o) => { let f = false; o.traverse((c) => { if (c.isLight) f = true; }); return f; };
  for (const ch of sc.children) if (ch.visible && !ch.isLight && !keep.has(ch) && !lit(ch)) { ch.visible = false; hid.push(ch); }
  for (const m of L) { const c = m.model.kz.cur; if (c && !c.pose) undo.push(bodyWarm(c)); if (c) c.scene.traverse((o) => { if ((o.userData.lod !== undefined || o.userData.warm) && !o.visible) { o.visible = true; shown.push(o); } }); }
  try { r.setRenderTarget(rt || null); r.render(sc, g.camera); } finally { r.setRenderTarget(null); for (const o of hid) o.visible = true; for (const o of shown) o.visible = false; for (const f of undo) f(); }
}

class Slot {
  constructor(mon, M) { this.single = mon.palKey === 'abyssal'; this.sid = mon.game && mon.game.sessionId; live.add(this); this.mon = mon; this.M = M; this.cur = null; this.f = -1; this.ready = new Map(); this.busy = new Map(); this.lod = -1; this.dmg = -1; this.down = 0; this.chg = 0; this.boost = new THREE.Color(0); this.t0 = performance.now(); this.lost = false; }
  get(f) { if (this.single) f = 0; let p = this.busy.get(f); if (!p) { const lg = kaijuStats.log, t0 = performance.now(), sp = this.mon.palKey; p = creature(sp, f, !!(game && game.cfg && game.cfg.attract)).then(async (c) => { const t1 = performance.now(); await warm(c); if (this.dead) { c.free(); throw new Error('kaiju: session over'); } this.ready.set(f, c); if (lg.length < 64) lg.push(sp + f + ' load ' + Math.round(t1 - t0) + ' warm ' + Math.round(performance.now() - t1)); return c; }); p.catch(() => { if (!this.dead) { kaijuStats.fails++; this.lost = true; } }); this.busy.set(f, p); } return p; }
  mount(c) {
    const M = this.M, old = this.cur; if (old === c) return; if (old) { M.group.remove(old.scene); this.ready.delete(old.f); old.free(); collect(); }
    c.K.uKzB.value = this.boost; if (this.cz) kzCosmic(c, this.cz[0], this.cz[1], M); this.cur = c; this.f = c.f; M.group.add(c.scene); M.root.visible = false; this.lod = -1; this.dmg = -1; kaijuStats.swaps++; if (this.onSwap) try { this.onSwap(c); } catch (e) { /* listener */ }
    /* the procedural model's uniforms drive the GLB's glow, flash and rim, read at draw time: the game changes them after animateMonster (tier glow, cosmic finale, starform.applyRadiance) */
    const U = M.U || {}, glow = new THREE.Color(c.form.glow), F = new THREE.Color(), Rc = new THREE.Color(), v = (u, d) => (u ? u.value : d);
    Object.defineProperty(c.K.uKzG, 'value', { get: () => clamp(0.55 + 0.45 * v(U.uGlowAmt, 1), 0.4, 6), configurable: true });
    Object.defineProperty(c.K.uKzF, 'value', { get: () => F.copy(glow).lerp(_w, 0.35).multiplyScalar(1.4 * v(U.uFlash, 0)), configurable: true });
    Object.defineProperty(c.K.uKzR, 'value', { get: () => (U.uRimC ? Rc.copy(U.uRimC.value) : Rc.copy(glow)).multiplyScalar((c.atomicBeam ? .6 - .4*this.chg : .6) * Math.max(0, v(U.uRimI, 0))), configurable: true });
  }
  materials() { return this.cur ? this.cur.mats : []; }
  /** story_cosmic.js applyCosmic: the cosmic look on this creature and every later one (js/kaijuCosmic.js) */
  cosmic(CU, C) { this.cz = [CU, C]; for (const c of this.ready.values()) kzCosmic(c, CU, C, this.M); if (this.cur) kzCosmic(this.cur, CU, C, this.M); }
  /** start loading (and warming) these forms now, e.g. a cut-scene that is about to race through them */
  want(forms) { for (const f of forms) if (f >= 0 && f <= 3) this.get(f).catch(() => { /* procedural kept */ }); }
  /** the session is over: free every creature (the procedural model shows again if the group is ever drawn) */
  free() { this.dead = true; live.delete(this); const all = new Set([this.cur, ...this.ready.values()].filter(Boolean)); for (const c of all) { try { if (c.scene.parent) c.scene.parent.remove(c.scene); c.free(); } catch (e) { /* gone */ } } this.ready.clear(); this.cur = null; this.f = -1; if (this.M.root) this.M.root.visible = true; }
  setEmissiveBoost(k, col = 0xffffff) { this.boost.set(col).multiplyScalar(Math.max(0, k)); }
  /** end of animateMonster: the GLB follows the procedural pose state */
  tick(M, st, dt, silent) {
    if (M.suppressKz || (silent && this.single)) return; const t0 = performance.now(), f = this.single ? 0 : formOfM(M.m);
    if (f !== this.f) { const c = this.ready.get(f); if (c) this.mount(c); else this.get(f); }
    if (!this.single && this.f >= 0 && this.f < 3 && M.m > this.f + 0.2 && !this.busy.has(this.f + 1)) { kaijuStats.prefetch++; this.get(this.f + 1); }   /* the next form, well before the swap */
    const c = this.cur; if (!c) { if (!this.mon.stub) M.root.visible = !(this.busy.size && !this.lost && performance.now() - this.t0 < 8000); return; }   /* a monster that arrives mid-game: hidden (not the procedural body for a moment) while its GLB loads; shown procedural if that fails or takes over 8 s */
    const G = M.group, gR = G.scale.x || 1;
    // LOD by the creature's height on screen
    const cam = game && game.camera; if (cam) { G.getWorldPosition(_v); const d = Math.max(0.01, Math.hypot(cam.position.x - _v.x, cam.position.y - (_v.y + gR), cam.position.z - _v.z)), px = (2.3 * gR / (d * Math.tan(cam.fov * D2R * 0.5))) * 0.5 * (game.H || 720), cut = this.lod; let L = px > (cut === 0 ? 220 : 280) ? 0 : px > (cut === 1 ? 55 : 70) ? 1 : 2; if (c.pose && this.mon.isPlayer) L = px >= (cut === 0 ? 85 : 110) && !game.Q.fpsCap ? 0 : 1; if (M.attachOff && L < 1) L = 1; if (L !== this.lod) { this.lod = L; c.setLOD(L); } }
    if (c.pose) {
      // Abyssal's single rig handles its own aim, foot planting and atomic recoil.
      const mon = this.mon, down = st.down || 0;
      const n = mon.nukeT > 0 ? clamp(1 - mon.nukeT / (mon.nukeDur || 3), 0, 1) : mon.nukeFire > 0 ? 1 : mon.breathOn ? 0.35 : 0;
      this.chg += (n - this.chg) * Math.min(1, dt * (n > this.chg ? 10 : 3));
      c.pose(mon, st, dt, this.chg);
      const e = down * down * (3 - 2 * down), sd = st.downSide || 1;
      c.scene.rotation.z = sd * 1.3 * e; c.scene.position.y = 0.25 * e;
    } else {
      /* the GLB's jaws reach 2.0-3.0 R ahead of its hips, the procedural model's 0.6-1.1 R: the GLB sits back by the difference, so the jaws you see are where the game eats and fires from (eat reach and balance unchanged) */
      if (c.mz0 === undefined) { const a = c.side.anchor_mouth; c.mz0 = 0; if (a) { c.scene.updateMatrixWorld(true); _v.setFromMatrixPosition(a.matrixWorld); c.scene.worldToLocal(_v); c.mz0 = _v.z; } }
      const mon = this.mon, calm = !(st.eat > 0.05) && !(st.eg && st.eg.n) && !(st.roar > 0.05) && !(mon && mon.downed > 0), pz = M.mouth.z;
      if (this.pz0 === undefined || this.pzF !== c) { this.pz0 = pz; this.pzF = c; } else if (calm) this.pz0 += (pz - this.pz0) * (1 - Math.exp(-2 * dt));
      this.shift = clamp(c.mz0 - this.pz0, 0, 2.5);
      poseKaiju(this, c, M, st, dt); alivePose(this, c, M, st, dt); meleePose(this, c, M, st, dt); weightPose(this, c, M, st, dt); bodyPose(this, c, M, st, dt);   /* js/kaijuAnim.js: gait, idle, bite, eat / gulp, roar, breath, charge, hit, down, swim, wade ... */
    }
    // anchors for the game's effects (model units = R)
    c.scene.updateMatrixWorld(true); aliveHands(this, c, gR); const inv = _m.copy(M.group.matrixWorld).invert(), ms = c.side.anchor_mouth, ch = c.side.anchor_chest;   /* group space: the game scales the group by R */
    if (ms) { _v.setFromMatrixPosition(ms.matrixWorld).applyMatrix4(inv); M.mouth.x = _v.x; M.mouth.y = _v.y; M.mouth.z = _v.z; aliveMouth(this, c, inv, ms, M.mouth); }
    if (ch) { _v.setFromMatrixPosition(ch.matrixWorld).applyMatrix4(inv); const k = M.chestK || (M.chestK = { x: 0, y: 0, z: 0 }); k.x = _v.x; k.y = _v.y; k.z = _v.z; }
    kaijuStats.frames++; kaijuStats.ms += performance.now() - t0;
  }
}
const _m = new THREE.Matrix4(), _v = new THREE.Vector3(), _w = new THREE.Color(1, 1, 1);
/** free the slots of an older session (an eaten rival keeps its form until then: story_late.js can bring a left-behind monster back) */
function sweep(g) { for (const s of live) if (s.mon.game !== g || s.sid !== g.sessionId) s.free(); }
export const _kzTest = { creature, warm };   /* tests */
