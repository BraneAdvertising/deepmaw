// ---- WARM DRAW ---- GPU uploads and first draws behind the loader (pattern: warmGen in js/scale.js).
// Game.warmup only COMPILES programs; textures, vertex buffers and the driver's per-pipeline state (ANGLE / D3D11, Metal) are made by the first DRAW of each
// object, which used to be frame 0 of the session: ~100 MB of buffers and ~19 Mpx of textures in one frame on a tier-0 chapter.
//  prewarm(g)        called by Game.warmup before it compiles: builds what the first step would build lazily (traffic visuals, monster features at their play form),
//                    so their programs are compiled with everything else.
//  warmDrawGen(g)    generator for Game.runSliced at the end of build(): draws every VISIBLE drawable once into an 8x8 target with the composer's format and sample count.
//  warmDrawNow(g)    synchronous catch-up after Game.begin() (main.js), loader still up: draws only what is new or changed since (story props, patched materials).
// Hidden objects are never shown for the pass (they draw later, when they are first shown). Each chunk also draws its shadow casters into the shadow map (their depth programs
// are not made by compile()); the shadow map is redrawn by the next real frame. Phones cast shadows only near the hero (casters switch on in frame 0), so the first mesh of each
// material / variant casts during its chunk even when it does not cast in play.
import * as THREE from 'three';
import { growthM } from './monsterModel.js';

const shadowed = new WeakMap();   // material -> Set of mesh variants ('i' instanced, 's' skinned) whose shadow-depth program the pass has drawn
const done = new WeakMap();   // object -> key of what it was drawn with (geometry, materials and their versions)
const keyOf = (o) => { const ms = Array.isArray(o.material) ? o.material : [o.material]; let k = o.geometry ? o.geometry.uuid : ''; for (const m of ms) k += m ? m.uuid + ':' + m.version : ''; return k; };

export function prewarm(g) {
  try { if (g.ensureProjMesh) g.ensureProjMesh(); } catch (e) { console.warn('prewarm proj', e); }   /* the projectile mesh is made by the first step */
  try { const tr = g.ents && g.ents.traffic; if (tr && !tr.ready && tr.finalize) tr.finalize(); } catch (e) { console.warn('prewarm traffic', e); }   /* Traffic.finalize builds TrafficViz (signal lenses, stop lines, lamps): it ran in the first step */
  for (const m of g.monsters || []) {   /* models are built at form 0; the first animate moves them to their play form and rebuilds the species features (new meshes, new programs) */
    try { const M = m.model; if (M && M.setM && !M.human) M.setM(growthM(typeof m.formR === 'function' ? m.formR() : m.R)); } catch (e) { console.warn('prewarm form', e); }
  }
}

/* the drawables of the live scene that a frame would draw (whole chain visible) and that are not drawn yet in their current state */
function collect(g) {
  const out = [];
  const walk = (o) => { if (!o.visible) return; if ((o.isMesh || o.isPoints || o.isLine || o.isSprite) && o.material && done.get(o) !== keyOf(o)) { out.push(o); if (g.warmLog) g.warmLog.push([done.has(o) ? 'changed' : 'new', o.name || o.type, o.parent && (o.parent.name || o.parent.type), o.material.type, o.isInstancedMesh ? o.count : -1]); } for (const c of o.children) walk(c); };
  walk(g.scene); return out;
}

export function* warmDrawGen(g, opt = {}) {
  const r = g.renderer, cam = g.camera; if (!r || !cam || !g.scene || !g.composer || g.ctxLost) return;
  const objs = collect(g); if (!objs.length) return;
  const st = (g.warmStats = g.warmStats || { passes: 0, objs: 0, chunks: 0, calls: 0, ms: 0, each: [] }); st.passes++; st.objs += objs.length; const t0 = performance.now();
  const all = []; g.scene.traverse((o) => { if ((o.isMesh || o.isPoints || o.isLine || o.isSprite) && o.visible) all.push(o); });   // every drawable that draws: hidden during a chunk so the chunk draws alone
  const sh = r.shadowMap, prevAuto = sh.autoUpdate, prevNeeds = sh.needsUpdate, prevRT = r.getRenderTarget(), saved = all.map((o) => [o, o.frustumCulled]);
  const rt = new THREE.WebGLRenderTarget(8, 8, { type: THREE.HalfFloatType, samples: g.composer.readBuffer.samples | 0 });   // the composer's format + sample count: pipeline state is keyed on the attachments
  const cast = [];   // meshes made to cast for their chunk only
  const variant = (o) => { const ms = Array.isArray(o.material) ? o.material : [o.material], v = (o.isInstancedMesh ? 'i' : '') + (o.isSkinnedMesh ? 's' : ''); let need = false; for (const m of ms) { let set = shadowed.get(m); if (!set) shadowed.set(m, (set = new Set())); if (!set.has(v)) { set.add(v); need = true; } } return need; };
  for (const o of objs) if (o.isMesh && o.castShadow) variant(o); for (const o of objs) if (o.isMesh && !o.castShadow && variant(o)) cast.push(o);   // casters first: a variant one of them draws needs no stand-in
  const VB = opt.vb || (g.Q && g.Q.fpsCap ? 150000 : 400000); let i = 0, calls = 0;   // vertices per chunk (instances count up to 64 each): phones take smaller steps between yields
  try {
    for (const o of all) { o.visible = false; o.frustumCulled = false; } for (const o of cast) o.castShadow = true;
    while (i < objs.length) {
      const ch = []; let v = 0; while (i < objs.length && (v < VB || !ch.length) && ch.length < (opt.max || 256)) { const o = objs[i++], p = o.geometry && o.geometry.attributes.position; ch.push(o); v += (p ? p.count : 0) * (o.isInstancedMesh ? Math.max(1, Math.min(o.count, 64)) : 1); }
      for (const o of ch) o.visible = true;
      sh.needsUpdate = true; r.setRenderTarget(rt); r.render(g.scene, cam); calls += r.info.render.calls; r.setRenderTarget(prevRT);
      for (const o of ch) { o.visible = false; done.set(o, keyOf(o)); } st.chunks++;
      yield;
    }
  } catch (e) { console.warn('warm draw', e); } finally {
    for (const o of all) o.visible = true; for (const [o, f] of saved) o.frustumCulled = f; for (const o of cast) o.castShadow = false;
    sh.autoUpdate = prevAuto; sh.needsUpdate = prevNeeds || !prevAuto; r.setRenderTarget(prevRT); rt.dispose(); const ms = performance.now() - t0; st.ms += ms; st.calls += calls; st.each.push([objs.length, calls, Math.round(ms)]);
  }
}

export function warmDrawNow(g) { try { const it = warmDrawGen(g, { vb: Infinity, max: Infinity }); while (!it.next().done); } catch (e) { console.warn('warm draw', e); } }
