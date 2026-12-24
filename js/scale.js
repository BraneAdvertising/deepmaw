// THE SCALE LADDER: tier table (+ display-size mapping + unit formatting) and TierRuntime (pregen, trigger, cinematic, swap/rebase, rival rebasing).
// Each tier is the same game replayed at a new scale: local R stays in ~[1.4, 30]; at rAsc the world is replaced by the next tier's world and R drops to rStart.
// Only the displayed (logical) size keeps growing: dispH(R, tier). The tierDef contract is documented in js/tiers/README.md.
import { apart } from './apart.js';
import { UNITS, fmtImpLen } from './units.js';   /* the Units setting */
import * as THREE from 'three';
import { TIERS } from './tiers/index.js';
import { takeGuests, guestTick, guestsDone } from './farsea.js';   /* OPEN SEA */
import { BEND } from './bend.js';
import { ensureTierKinds, activateTierKinds, kindsOfTier, makeCtx, supplyTable, entityY } from './tiers/kit.js';
import { KINDS, KIND_LIST, buildKind } from './kinds.js';
import { warmChunks } from './combat_core.js';   /* MELEE lane */
import { TierWorld, TierCity } from './tierworld.js';
import { Entities } from './entities.js';
import { FX } from './fx.js';
import { Destruction } from './destroy.js';
import { RNG, clamp, lerp, smoothstep, massToR, rToMass, SIZE, TAU, UNIT } from './util.js';
import { Brain } from './ai.js';
import { DRIFT } from './tiers/drift.js';
import { EAT_MAX } from './monster.js';

// Entities falls through to tierDyn for kinds with ai:'drift' (see the SCALE hunk in entities.js and tiers/drift.js)
Entities.prototype.tierDyn = function (e, dt, ctx) { const f = e.dr && DRIFT[e.dr.type]; if (f) f(e, dt, ctx, this); };

export { TIERS };

// ------------------------------------------------------------------
// tier table (normalised in tiers/index.js) + display-size mapping
// ------------------------------------------------------------------
export const REACH = { city: 0, planet: 3, cosmos: 5 };
/** last tier a config can reach (cfg.reach; unset = classic 'city' unless a start tier is requested) */
export function lastTierOf(cfg) { const r = cfg && cfg.reach !== undefined ? cfg.reach : (cfg && cfg.startTier > 0 ? 'cosmos' : 'city'); return Math.max(cfg && cfg.startTier | 0, REACH[r] ?? 0); }
/** displayed (logical) height in metres of a monster with local radius R in tier t: continuous across tiers; tier 0: 2.3 R (today's fmtSize) */
export function dispH(R, t = 0) { const d = TIERS[t] || TIERS[0]; return d.dispH0 * Math.pow(Math.max(R, 1e-6) / d.rStart, d.gamma); }
/** displayed metres per local metre at hero radius R in tier t (local lengths such as the eat window are shown through this) */
export const dispScale = (R, t = 0) => dispH(R, t) / (2.3 * Math.max(R, 1e-6));
export const FLOOR_RATIO = { easy: 0.3, normal: 0.55, hard: 0.75, brutal: 0.9 };

const AU = 1.495978707e11, LY = 9.4607e15;
const grp = (n) => Math.round(n).toString().replace(/\B(?=(\d{3})+(?!\d))/g, ',');
const sig = (v) => (v < 10 ? v.toFixed(1) : v < 100 ? v.toFixed(0) : grp(v));
/** format a displayed length (metres) with natural units: m, km, million km, AU, light-years, million/billion ly, the observable universe */
export function fmtDispLen(h) {
  if (UNITS.imperial && h > 0) { const t = fmtImpLen(h); if (t) return t; }   /* js/units.js: Imperial up to 0.3 AU, then AU / light-years as below */
  if (!(h > 0)) return UNITS.imperial ? '0 ft' : '0 m';
  if (h < 0.01) return Math.max(1, Math.round(h * 1000)) + ' mm';
  if (h < 1) return Math.round(h * 100) + ' cm';
  if (h < 10) return h.toFixed(1) + ' m';
  if (h < 1000) return Math.round(h) + ' m';
  if (h < 1e4) return (h / 1000).toFixed(2) + ' km';
  if (h < 1e5) return (h / 1000).toFixed(1) + ' km';
  if (h < 1e9) return grp(h / 1000) + ' km';
  if (h < 0.3 * AU) return (h / 1e9).toFixed(h < 1e10 ? 1 : 0) + ' million km';
  if (h < 0.1 * LY) { const a = h / AU; return (a < 10 ? a.toFixed(a < 1 ? 2 : 1) : grp(a)) + ' AU'; }
  if (h < 1e6 * LY) { const l = h / LY; return l < 10 ? l.toFixed(l < 1 ? 2 : 1) + ' light-years' : grp(l) + ' ly'; }
  if (h < 1e9 * LY) { const l = h / LY / 1e6; return sig(l) + ' million ly'; }
  if (h < 8.0e25) { const l = h / LY / 1e9; return l.toFixed(l < 10 ? 1 : 0) + ' billion ly'; }
  return 'the observable universe';
}
/** big multiples: 12.3 / 4,500 / 3.2 million / 1.2e9 */
export function fmtMult(x) {
  if (!isFinite(x)) return '∞'; if (x < 10) return x.toFixed(1); if (x < 1e4) return grp(x); if (x < 1e6) return (x / 1e3).toFixed(0) + 'K'; if (x < 1e9) return (x / 1e6).toFixed(1) + ' million'; if (x < 1e12) return (x / 1e9).toFixed(1) + ' billion';
  const e = Math.floor(Math.log10(x)); return (x / Math.pow(10, e)).toFixed(1) + '×10' + String(e).replace(/\d/g, (c) => '⁰¹²³⁴⁵⁶⁷⁸⁹'[+c]);
}
// comparison lines above Eiffel (feel.js owns the small ones): [displayed height m, text]
export const BIG_REFS = [[828, 'the Burj Khalifa'], [8849, 'Mount Everest'], [2.1e4, 'Manhattan'], [5e4, 'a metropolis'], [3.5e5, 'Switzerland'], [1.1e6, 'France'], [3.47e6, 'the Moon'], [1.27e7, 'the Earth'], [1.4e8, 'Jupiter'],
  [1.39e9, 'the Sun'], [AU, "Earth's orbit"], [9e12, "Neptune's orbit"], [LY, 'a light-year'], [1e18, 'a nebula'], [9.5e20, 'the Milky Way'], [9.5e22, 'the Local Group'], [9.5e23, 'a supercluster'], [8.8e26, 'the observable universe']];
/** chapter 12: while the Sun hangs in the sky, too big to swallow, the size line does not call the hero 24 times the Sun */
export const CMPF = { sun: false };
export function compareBig(H) {
  let t = null; for (const r of BIG_REFS) if (H >= r[0] && !(CMPF.sun && r[0] > 1e9 && r[0] < LY)) t = r; if (!t) return null;
  const ratio = H / t[0]; if (t[1] === 'the observable universe') return 'As wide as ' + t[1];
  if (ratio >= 2) return ratio < 1e3 ? `${ratio < 10 ? ratio.toFixed(1) : Math.round(ratio)}× ${t[1]}` : `${fmtMult(ratio)}× ${t[1]}`;
  return /^(the|a) /.test(t[1]) ? (['the Moon', 'the Earth', 'Jupiter', 'the Sun'].includes(t[1]) ? 'Bigger than ' + t[1] : 'As wide as ' + t[1]) : 'As wide as ' + t[1];
}

// util.js hooks: fmtSize(r) (HUD, versus rows, end screen) goes through these while a tier game runs
SIZE.fmt = fmtDispLen; SIZE.cmp = compareBig; SIZE.mult = fmtMult;
const setSizeHooks = (g) => { SIZE.h = g && g.tier > 0 ? (R) => dispH(R, g.tier) : null; };

// ------------------------------------------------------------------
// freeing scene content (same rules as Game.teardown)
// ------------------------------------------------------------------
export function freeObject(o) {
  if (o.geometry) o.geometry.dispose(); if (o.isInstancedMesh) o.dispose(); if (o.isSkinnedMesh && o.skeleton) o.skeleton.dispose();
  if (o.material) { const ms = Array.isArray(o.material) ? o.material : [o.material]; for (const m of ms) { if (m.userData && m.userData.keep) continue; for (const k in m) { const v = m[k]; if (v && v.isTexture && !(v.userData && v.userData.shared)) v.dispose(); } if (m.uniforms) for (const k in m.uniforms) { const v = m.uniforms[k].value; if (v && v.isTexture && !(v.userData && v.userData.shared)) v.dispose(); } m.dispose(); } }
}

// ------------------------------------------------------------------
// TierRuntime
// ------------------------------------------------------------------
const CIN = { dur: 2.4, peak: 1.7, slow: 0.35, zoom: 5, fov: 10 };
/** the length of one city metre in tier id's units (UNIT.u): each re-base shrinks the numbers by rStart / rAsc of the tier before */
export const unitOf = (id) => { let u = 1; for (let i = 1; i <= id; i++) u *= TIERS[i].rStart / (TIERS[i - 1].rAsc || 30); return u; };
// share of the pregen CPU per stage (measured: desktop + mobile, T1..T5 averages): names[i] starts at at[i]
const PRE_W = { names: ['world', 'heights', 'visuals', 'populate', 'commit', 'built', 'warm'], at: [0, 0.03, 0.55, 0.83, 0.88, 0.92, 0.93, 1] };   // heights ~52 %, visuals ~28 % (terrain mesh + macro texture), the rest ~17 %
export class TierRuntime {
  constructor(g) {
    this.g = g; this.tier = 0; this.last = 0; this.pre = null; this.cin = null; this.stats = []; this.t0 = 0; this.hint = ''; this.pregenMs = 0; this.maxSlice = 0; this.log = []; this.swapMs = 0;
    this.items0 = 0; this.score0 = 0; this.startTier = 0; this.fovAsc = 0; this.flashV = 0; this.ui = null; this.lastSwap = null; this.homeFx = null; this.tierTick = null;
  }
  get def() { return TIERS[this.tier]; }
  /** called by Game.build for every (re)build: reach / start tier of the new session */
  configure(cfg) { this.cancelPregen(); this.fails = 0; this.retryAt = 0; this.log = []; this.cin = null; this.lastSwap = null; this.cfg = cfg; this.last = lastTierOf(cfg); this.startTier = cfg.startTier | 0; this.stats = []; this.hint = ''; this.g.zoomK = 1; this.fovAsc = 0; this.setFlash(0); }
  teardown() { this.cancelPregen(); BEND.reset(); BEND.live = false; this.fails = 0; this.retryAt = 0; this.cin = null; this.lastSwap = null; this.tier = 0; this.g.tier = 0; this.g.tierDef = TIERS[0]; this.homeFx = null; this.tierTick = null; SIZE.h = null; UNIT.u = 1; this.pv = null; activateTierKinds(0); this.setFlash(0); this.g.zoomK = 1; this.fovAsc = 0; }
  setFlash(v) {
    this.flashV = v; let el = this.flashEl; if (!el) { if (v <= 0.002 || typeof document === 'undefined') return; el = this.flashEl = document.getElementById('ascend-flash') || (() => { const d = document.createElement('div'); d.id = 'ascend-flash'; d.style.cssText = 'position:fixed;inset:0;z-index:28;background:#fff;opacity:0;pointer-events:none;display:none'; document.body.appendChild(d); return d; })(); }
    const o = v <= 0.002 ? '0' : v.toFixed(3); if (el._v !== o) { el._v = o; el.style.opacity = o; el.style.display = v <= 0.002 ? 'none' : 'block'; }
  }
  get locked() { return !!this.cin; }
  get done() { return this.tier >= this.last; }

  // ---------- budgets / progress for the HUD ----------
  /** 0..1: how far through the tier's growth range the hero is (the % bar of a non-final tier shows max(world %, this)) */
  growthProgress() { const P = this.g.player, d = this.def; if (!P) return 0; return clamp((rToMass(P.R) - rToMass(d.rStart)) / (rToMass(d.rTop) - rToMass(d.rStart)), 0, 1); }

  // ---------- building a tier into a pack (generator; yields often) ----------
  /** generator: build tier `id` completely into `scene` (a detached THREE.Scene for pregen, the live one for ?tier=N). Returns the pack. */
  *buildGen(id, scene, o = {}) {
    const g = this.g, def = TIERS[id], Q = g.Q, cfg = g.cfg, renderer = g.renderer; const pack = (this.building = { id, def, scene, t0: performance.now(), stage: 'world', ready: false }); if (o.onPack) o.onPack(pack);
    const rng = new RNG(((cfg.seed | 0) * 131 + id * 977 + 7) >>> 0); for (const k of kindsOfTier(id)) { if (!k.geo) buildKind(k); yield; }
    const world = (pack.world = def.createWorld ? def.createWorld(g, cfg, rng, TierWorld) : new TierWorld(cfg.seed, def, { mood: cfg.mood, sunAz: undefined, waterSeg: Q.waterSeg, terrainLod: Q.terrainLod, lowRes: !!Q.fpsCap, macroSize: Q.fpsCap ? 1024 : 2048 }));
    pack.stage = 'heights'; yield* world.buildHeightsGen();
    pack.stage = 'visuals'; yield* world.buildGen(scene, renderer); world.sun.shadow.mapSize.set(Q.shadow, Q.shadow);
    pack.stage = 'populate'; const city = (pack.city = new TierCity(world, def)); const grpO = (pack.grp = new THREE.Group()); scene.add(grpO);
    const fx = o.fx || g.fx; const ents = (pack.ents = new Entities(grpO, world, city, fx));
    ents.view = !!Q.entCull; ents.entShadow = Q.entShadow;   // NOT setView(): while the old tier is live KIND_LIST still holds ITS kinds (applyQuality at the swap runs the real setView)
    const ctx = (pack.ctx = makeCtx(g, def, world, new RNG(((cfg.seed | 0) * 313 + id * 53 + 11) >>> 0), {})); yield;
    if (def.populateGen) yield* def.populateGen(g, ctx);
    pack.stage = 'commit'; yield* this.commit(pack);
    for (const d of ctx.decors) grpO.add(d);
    const nMon = Math.max(1, g.monsters.length || ((cfg.rivals || []).length + 1)); pack.spawns = def.spawns ? def.spawns(g, world, nMon) : world.spawnPoints(nMon, g.a0 ?? 0.4);
    if (o.homeland !== false && id > 0 && def.homeland && o.prev) { let h = def.homeland(g, o.prev.world, o.prev.city, pack); if (h && typeof h.next === 'function') h = yield* h; pack.homeland = h || null; if (h) grpO.add(h.group || h); }   // homeland() may be a generator (sliced)   // after the spawns: the homeland floats next to the hero's start
    if (o.prev && def.seam) pack.seam = def.seam(g, o.prev, pack) || null;
    city.totalMass = pack.progMass = Math.max(1, ctx.progMass); pack.stage = 'built'; yield;
    if (o.warm !== false) yield* this.warmGen(pack);
    pack.stage = 'ready'; pack.ready = true; pack.buildMs = performance.now() - pack.t0; return pack;
  }
  *commit(pack) {
    const { ctx, ents, world } = pack, plan = ctx.plan; ents.capHint = {}; for (const p of plan) { const nm = KINDS[p.kind].name; ents.capHint[nm] = (ents.capHint[nm] || 0) + 1; }
    let sl0 = performance.now();
    for (let i = 0; i < plan.length; i++) {
      const p = plan[i], k = KINDS[p.kind], o = p.o; const gy = entityY(world, k, p.x, p.z, o);
      const e = ents.add(p.kind, p.x, gy, p.z, o.s === p.s && o.yaw !== undefined ? o : Object.assign({}, o, { s: p.s, yaw: o.yaw ?? 0 })); if (!e) continue;
      if (o.drift) e.dr = o.drift; else if (k.drift) e.dr = k.drift;
      if (o.init) o.init(e, ents);
      if ((i & 7) === 7 && performance.now() - sl0 > 2.5) { pack.prog = i / plan.length; yield; sl0 = performance.now(); }   // time-sliced: ~2.5 ms of entity creation per slice
    }
    ents.entMass = ctx.mass; pack.entMass = ctx.mass; pack.n = plan.length;
    // visible-set mode (mobile): create the per-kind view meshes now, so the warm render / compile sees their programs
    warmChunks(ents);   /* MELEE lane: the piece a bite tears off, compiled with the tier (no other glowing kind may be on show here) */
    if (ents.view) for (const k of kindsOfTier(pack.id)) { const b = k.batch; if (b && b.list.length) ents.ensureView(b, k, b.list.length); }
  }
  /** upload warm-up: init textures, compile programs (async where supported), draw the detached scene piecewise into a tiny target so GL buffers exist before the swap */
  *warmGen(pack) {
    const g = this.g, r = g.renderer, scene = pack.scene; pack.stage = 'warm';
    try { for (const t of pack.world.textures()) { const w0 = performance.now(); if (r.initTexture) r.initTexture(t); const wd = performance.now() - w0; if (wd > 8) (pack.warmSlow || (pack.warmSlow = [])).push(['texture ' + (t.image && t.image.width) + 'x' + (t.image && t.image.height), 1, Math.round(wd)]); yield; } } catch (e) { console.warn('warm tex', e); }
    /* SLICES: the first question to a program waits until it is linked, and for every link asked for before it. Asked one by one, each in a step of its own (and only once it is ready, where the browser can tell), no step pays for more than one program */
    const par = !!(r.extensions && r.extensions.has && r.extensions.has('KHR_parallel_shader_compile') && r.compileAsync), asked = new WeakSet(), depthOf = new Map(); for (const q of r.info.programs || []) asked.add(q);
    const settle = function* () { for (const q of (r.info.programs || []).slice()) { if (asked.has(q)) continue; asked.add(q); if (par) { const t1 = performance.now(); while (q.program && !q.isReady() && performance.now() - t1 < 10000) yield 'wait'; } if (q.program) { try { q.getUniforms(); q.getAttributes(); } catch (e) { console.warn('program', e); } } yield 'wait'; } };   /* 'wait': the frame goes on. One new program a frame: it costs this thread nothing, but the graphics side a lot, and several in one frame add up */
    const drawn = new Set(), first = (o) => { const ms = Array.isArray(o.material) ? o.material : [o.material], k = ms.map((m) => m.uuid).join() + (o.isInstancedMesh ? 'i' : '') + (o.castShadow ? 's' : '') + (o.customDepthMaterial ? 'd' : ''); if (drawn.has(k)) return false; drawn.add(k); return true; };
    // programs first. Two kinds of drawables: the new world (pack.scene; hidden ones too: entity views start invisible) and the PERSISTENT objects that live in the live scene (monsters, fx, projectile mesh):
    // their programs are keyed by the world's lights / fog / environment, so a world of another lighting class (T4+: the sun casts no shadow) recompiles ALL of them in the first live frame (~20 programs: a
    // multi-second freeze on a phone). Both are compiled against the pack's scene state now. With KHR_parallel_shader_compile everything compiles in the background (compileAsync, polled); without it a
    // compile() call links synchronously, so it is sliced object by object (one yield per program group) instead of one blocking call. The render-target state decides output colour space / tone mapping:
    // compile for the composer's buffer like Game.warmup.
    if (!this.sync && g.composer && r.compile) {
      const cam = g.camera, seen = new Set(), packList = [], persList = [];
      const drawable = (o) => (o.isMesh || o.isPoints || o.isLine || o.isSprite) && o.material;
      // the key: what of an object a program depends on besides its material. The geometry counts too: a monster's LOD meshes share one material but not their morph targets
      // (morphTargetsCount / morph normals are in the program), so compiling only the first of them left the others to link in the first frame they showed (at a swap: the rescale resets the LOD)
      const gsig = (o) => { const gm = o.geometry; if (!gm) return ''; const ma = gm.morphAttributes, ca = gm.attributes.color; let s = (ca ? 'C' + ca.itemSize : '') + (gm.attributes.tangent ? 'T' : '') + (gm.attributes.uv1 ? 'U1' : ''); for (const a in ma) if (ma[a] && ma[a].length) s += a[0] + ma[a].length; return s; };
      const take = (o, to) => { const ms = Array.isArray(o.material) ? o.material : [o.material]; const k = ms.map((m) => m.uuid).join() + (o.isInstancedMesh ? 'i' : '') + (o.instanceColor ? 'c' : '') + (o.isSkinnedMesh ? 's' : '') + (o.morphTargetInfluences ? 'm' : '') + gsig(o); if (!seen.has(k)) { seen.add(k); to.push(o); } };
      scene.traverse((o) => { if (drawable(o)) take(o, packList); });
      for (const c of g.scene.children) { if (c === g.world.group || c === g.grp || c.isCamera || c.isLight) continue; c.traverse((o) => { if (drawable(o)) take(o, persList); }); }
      const S = pack.seam, carry = S && S.carry ? (S.carry(g) || []) : [], liveList = []; for (const c of carry) if (c) c.traverse((o) => { if (drawable(o)) take(o, persList); });   // ONE WORLD: what of the live world moves into the next one
      if (S && S.show) { const seen2 = new Set(); for (const c of [...S.show(pack), ...carry]) if (c) c.traverse((o) => { if (!drawable(o)) return; const ms = Array.isArray(o.material) ? o.material : [o.material], k = ms.map((m) => m.uuid).join() + (o.isInstancedMesh ? 'i' : '') + (o.instanceColor ? 'c' : '') + gsig(o); if (!seen2.has(k)) { seen2.add(k); liveList.push(o); } }); }   // ... and the next world's preview is first drawn under the live world's lights
      /* SLICES: what casts a shadow has a second program, and that one depends on the number of lights too: without this it was compiled and linked in the draw (here, or for the monsters in the first live frame) */
      const casters = [], seenD = new Set(), side = { [THREE.FrontSide]: THREE.BackSide, [THREE.BackSide]: THREE.FrontSide, [THREE.DoubleSide]: THREE.DoubleSide };
      const depthMat = (o) => { if (o.customDepthMaterial) return o.customDepthMaterial; const m = Array.isArray(o.material) ? o.material[0] : o.material, s = m.shadowSide ?? side[m.side]; if (!depthOf.has(s)) depthOf.set(s, new THREE.MeshDepthMaterial({ depthPacking: THREE.RGBADepthPacking, side: s })); return depthOf.get(s); };
      const cast = (o) => { if (!o.castShadow || !o.isMesh || !o.geometry) return; const m = depthMat(o), mt = Array.isArray(o.material) ? o.material[0] : o.material, k = m.uuid + (mt.map ? 't' + (mt.map.channel | 0) : '') + (o.isInstancedMesh ? 'i' : '') + (o.instanceColor ? 'c' : '') + (o.isSkinnedMesh ? 's' : '') + (o.morphTargetInfluences ? 'm' : '') + gsig(o); if (!seenD.has(k)) { seenD.add(k); casters.push([o, m, mt.map || null]); } };
      if (pack.world.sun && pack.world.sun.castShadow) { scene.traverse(cast); for (const c of g.scene.children) if (c !== g.world.group && c !== g.grp && !c.isCamera && !c.isLight) c.traverse(cast); }
      const prev = r.getRenderTarget(); let left = 0; const t0 = performance.now();
      const fin = () => { if (--left <= 0) { pack.compiling = false; const f = pack.afterCompile; if (f) { pack.afterCompile = null; f(); } } };
      const syncOne = (o, tgt = scene) => { try { r.setRenderTarget(g.composer.readBuffer); r.compile(o, cam, o.userData.ownScene || tgt); /* ownScene: drawn in a small scene of its own (js/tiers/skydeck.js) */ } catch (e) { console.warn('compile', e); } finally { r.setRenderTarget(prev); } };
      // the PERSISTENT objects always take the synchronous, sliced path: compileAsync polls their materials from a detached timer, and a restart / quit meanwhile disposes them (pageerror 'reading isReady')
      for (const o of persList) { syncOne(o); yield; if (!par) yield* settle(); }
      for (const o of liveList) { syncOne(o, g.scene); yield; if (!par) yield* settle(); }
      for (const [o, m, map] of casters) { const m0 = o.material, p0 = m.map, f0 = scene.fog; o.material = m; m.map = map; scene.fog = null; /* as the shadow pass has it (three hands the colour map on and draws without the fog) */ try { syncOne(o); } finally { o.material = m0; m.map = p0; scene.fog = f0; } yield; if (!par) yield* settle(); }
      if (par) {
        // pack.compiling: three polls the programs of the pack's materials from a timer until they are ready; disposing one of them meanwhile makes that poll throw,
        // so cancelPregen() defers the disposal of a pending pack to pack.afterCompile
        try { r.setRenderTarget(g.composer.readBuffer); pack.compiling = true; left = packList.length; if (!left) pack.compiling = false; for (const o of packList) { try { r.compileAsync(o, cam, o.userData.ownScene || scene).then(fin, fin); } catch (e) { fin(); } } } catch (e) { left = 0; fin(); console.warn('compileAsync', e); } finally { r.setRenderTarget(prev); }
        while (left > 0 && performance.now() - t0 < 10000) yield 'wait';   // 'wait': stepPregen returns to the frame at once (a compile in flight needs the event loop, not our CPU)
        pack.compiling = false;
      } else {
        for (const o of packList) { syncOne(o); yield; yield* settle(); }
      }
      yield* settle();
      pack.nCompiled = packList.length + persList.length;
    }
    // collect drawables. The warm target has the composer's colour format and sample count: GPU pipeline state (Metal / Vulkan / D3D12 pipeline objects) is keyed on the attachment formats, so a warm pass into a plain RGBA8 target would leave every pipeline to be built in the first live frame
    const objs = []; scene.traverse((o) => { if ((o.isMesh || o.isPoints || o.isLine) && o.visible) objs.push(o); });
    const cam = new THREE.PerspectiveCamera(60, 1, 0.5, 60000); cam.position.set(0, 3000, 0); cam.lookAt(0, 0, 0); cam.updateMatrixWorld();
    const rt = new THREE.WebGLRenderTarget(8, 8, { type: THREE.HalfFloatType, samples: (g.Q && g.Q.msaa) | 0 }); const saved = objs.map((o) => [o, o.visible, o.frustumCulled]); const prevRT = r.getRenderTarget();
    try {
      for (const [o] of saved) { o.visible = false; o.frustumCulled = false; }
      // lights are not Meshes: keep them. chunks: terrain tiles in groups of 20, every other drawable alone
      const chunks = []; let tiles = []; for (const o of objs) { if (pack.world.terrainMeshes && pack.world.terrainMeshes.includes(o)) { tiles.push(o); if (tiles.length >= 20) { chunks.push(tiles); tiles = []; } } else chunks.push([o]); } if (tiles.length) chunks.push(tiles);
      pack.drawing = true;   /* tools/test/slices.js: from here on nothing may be compiled any more */
      for (const ch of chunks) {
        for (const o of ch) o.visible = true; const w0 = performance.now();
        if (pack.world.sun) scene.updateMatrixWorld(); r.setRenderTarget(rt); r.render(scene, cam); r.setRenderTarget(prevRT);
        const wd = performance.now() - w0; if (wd > 8) (pack.warmSlow || (pack.warmSlow = [])).push([(ch[0].name || ch[0].type) + (ch[0].isInstancedMesh ? '*' + ch[0].count : '') + ' v' + (ch[0].geometry && ch[0].geometry.attributes.position ? ch[0].geometry.attributes.position.count : 0) + ' ' + (ch[0].material && (ch[0].material.type + (ch[0].material.map ? ' map' : ''))), ch.length, Math.round(wd)]);   // diagnostics for tools/t_pregen.js
        for (const o of ch) o.visible = false; yield first(ch[0]) ? 'wait' : undefined;
      }
    } catch (e) { console.warn('warm render', e); } finally { for (const [o, v, f] of saved) { o.visible = v; o.frustumCulled = f; } r.setRenderTarget(prevRT); rt.dispose(); for (const m of depthOf.values()) m.dispose(); }
    yield;
  }

  // ---------- pregen ----------
  startPregen() {
    if (this.pre || this.tier >= this.last) return; const g = this.g, id = this.tier + 1, scene = new THREE.Scene();
    this.pre = { id, scene, gen: null, pack: null, done: false, ms: 0, steps: 0, started: g.elapsed, t0: performance.now() };
    const rec = this.pre; rec.gen = this.buildGen(id, scene, { prev: { world: g.world, city: g.city }, onPack: (pk) => { rec.bpack = pk; } }); this.log.push(['pregen-start', +g.elapsed.toFixed(1), id]);
  }
  /** run the pregen for at most `ms` of CPU time. A throwing generator must never take the frame loop down: the pregen is dropped and retried once, then the tier simply stays the last one. */
  stepPregen(ms) {
    const p = this.pre; if (!p || p.done) return; const t0 = performance.now(); let r;
    try {
      do {
        const s0 = performance.now(), sg = p.bpack ? p.bpack.stage : '?'; r = p.gen.next(); const d = performance.now() - s0; if (d > this.maxSlice) this.maxSlice = d;
        const sm = this.stageMax || (this.stageMax = {}), st = this.stageMs || (this.stageMs = {}); if (d > (sm[sg] || 0)) sm[sg] = d; st[sg] = (st[sg] || 0) + d;
        p.steps++; if (r.done) { p.done = true; p.pack = r.value; break; } if (r.value === 'wait') break;
      } while (performance.now() - t0 < ms);
    } catch (e) {
      console.error('pregen failed', e); this.log.push(['pregen-fail', +this.g.elapsed.toFixed(1), p.id]); this.cancelPregen(); this.fails = (this.fails || 0) + 1; this.retryAt = this.g.elapsed + 20;
      if (this.fails >= 2) { this.last = this.tier; this.hint = ''; }   // two failures: stay in this tier rather than loop forever
      return;
    }
    p.ms += performance.now() - t0; if (p.done) { this.log.push(['pregen-done', +this.g.elapsed.toFixed(1), p.id, Math.round(p.ms)]); }
  }
  /** 0..1 estimate of how much of the pregen exists (stage weights measured on desktop + mobile: the generator has no total) */
  pregenFrac() {
    const p = this.pre; if (!p) return 0; if (p.done) return 1; const b = p.bpack; if (!b) return 0.02; const W = PRE_W, i = W.names.indexOf(b.stage); if (i < 0) return 0.02;
    const wp = b.world ? b.world.prog || 0 : 0, a = W.at[i], z = W.at[i + 1] ?? 1;
    const u = b.stage === 'heights' ? wp : b.stage === 'visuals' ? (wp > 0.85 ? 0 : clamp((wp - 0.1) / 0.7, 0, 1)) : b.stage === 'commit' ? b.prog || 0 : 0;   // world.prog is stale (1) when the visuals start
    p.fmax = Math.max(p.fmax || 0, clamp(a + (z - a) * clamp(u, 0, 1), 0, 0.995)); return p.fmax;
  }
  /** CPU ms the pregen may take in this frame: a trickle early on, more when the build is behind the hero's growth (it must be finished by 0.9 rAsc), everything affordable once the threshold is passed */
  pregenBudget(rdt, waiting, rEff) {
    const g = this.g, mob = !!g.Q.fpsCap; if (this.pregenMs) return this.pregenMs;
    const base = mob ? 1.2 : 2, cap = mob ? 6 : 9; let ms = base;
    if (waiting) ms = cap * 1.6;
    else { const rr = rEff, want = clamp((rr - (this.preFrom ?? 0.4)) / (this.preSpan ?? 0.5), 0, 1), behind = clamp((want - this.pregenFrac()) * 3, 0, 1); ms = base + (cap - base) * behind; if (rr >= 0.97) ms = Math.max(ms, cap); }
    return rdt > 0.045 ? ms * 0.6 : ms;   // a frame already past 45 ms: slow, but never zero (a device under 22 fps must still finish the build before the player gets there)
  }
  pregenSync() { this.startPregen(); const p = this.pre; if (!p) return null; this.sync = true; try { while (!p.done && this.pre === p) this.stepPregen(1e9); } finally { this.sync = false; } return p.pack; }
  cancelPregen() {
    const p = this.pre; if (!p) return; this.pre = null; try { p.gen.return(); } catch (e) { /* generator already finished */ }
    if (p.pack) this.endPreview(p.pack, true);
    const bp = p.bpack || p.pack, w = bp && bp.world;   // bpack exists from the first slice on (p.pack only once the build finished): a mid-build cancel must free the environment map / shadow map too
    const free = () => { try { p.scene.traverse(freeObject); if (w && w.envRT) w.envRT.dispose(); if (w && w.sun && w.sun.shadow.map) w.sun.shadow.map.dispose(); if (w && w.farSun && w.farSun.shadow.map) w.farSun.shadow.map.dispose(); } catch (e) { /* already freed */ } };
    if (bp && bp.compiling) { bp.afterCompile = free; setTimeout(() => { const f = bp.afterCompile; if (f) { bp.afterCompile = null; f(); } }, 60000); } else free();   // compileAsync still polling its materials: free when it settles (60 s safety net)
    this.clearTierBatches(p.id);   // only the pregen's OWN tier kinds (KIND_LIST holds the LIVE tier's kinds: never touch their batches)
  }
  clearTierBatches(id) { for (const k of Object.values(KINDS)) if (k.tier === id && k.batch) { try { k.batch.mesh.dispose(); if (k.batch.view) k.batch.view.dispose(); } catch (e) { /* ignore */ } k.batch = null; } }
  get pregenProgress() { return this.pregenFrac(); }

  // ---------- per-step update (real dt) ----------
  update(rdt) {
    const g = this.g, P = g.player; if (!P || g.state !== 'play' || g.attract) return;
    const d = this.def; if (this.tierTick) this.tierTick(g, rdt);
    if (this.cin) return this.updateCin(rdt);
    if (this.tier >= this.last || g.ended || !P.alive) { if (this.pre) this.cancelPregen(); this.hint = ''; return; }
    // pregen: starts at 0.4 rAsc (mobile 0.5; not while the governor sits on its low rungs, unless 0.8 rAsc is reached); the budget follows the hero's growth (pregenBudget): the build is finished before the threshold on any frame rate
    const rr = P.R / d.rAsc, pct = g.worldPct(), pn = d.pctNeed ?? 0.75, wp85 = rr >= 0.7 && pct >= 0.9, nx0 = TIERS[this.tier + 1], trig = nx0 && nx0.seam ? rr >= 1 : (rr >= 1 && pct >= pn) || rr >= 1.6 || wp85 /* ---- MASSIVE ---- the next chapter starts only when most of this map is eaten AND the hero towers over it (was: R >= rAsc alone, ~30 % eaten) */, rEff = trig ? Math.max(rr, 0.95) : Math.min(rr, 0.99), retryOk = () => !this.retryAt || g.elapsed >= this.retryAt;
    const nx = TIERS[this.tier + 1], early = !!(nx && nx.seam); this.preFrom = early ? (g.Q.fpsCap ? 0.14 : 0.1) : (g.Q.fpsCap ? 0.5 : 0.4); this.preSpan = early ? 0.12 : 0.5;
    if (!this.pre && retryOk() && rr >= this.preFrom && (early || rr >= 0.8 || !(g.Q.fpsCap && g.governor && g.governor.level > 4))) this.startPregen();
    if (this.pre && this.pre.done && this.pre.pack && this.pre.pack.seam) { if (!this.pv) this.startPreview(this.pre.pack); this.tickPreview(this.pre.pack, rdt); }
    if (this.pre && !this.pre.done) this.stepPregen(this.pregenBudget(rdt, trig, rEff));
    // trigger: the cinematic only ever starts on a finished build (a half-built world would hold the screen white); until then the game keeps running with a progress hint
    if (this.canAscend() && trig) {
      if (this.pre && this.pre.done) { this.hint = ''; const sm = this.pre.pack.seam; if (sm) { if (!sm.ready || sm.ready(g, this.pre.pack)) this.swap(this.pre.pack); } else this.beginCinematic(); }
      else {
        this.waitT = (this.waitT || 0) + rdt; if (!this.pre && retryOk()) this.startPregen();
        const pc = Math.min(99, Math.floor(this.pregenFrac() * 20) * 5); this.hint = this.pre && !early ? 'the world is stretching\u2026' + (pc > 0 ? ' ' + pc + '%' : '') : '';
      }
    } else { this.waitT = 0; this.hint = ''; }   // the hint belongs to the trigger (R >= rAsc or 85 % eaten)
  }
  canAscend() { const g = this.g, P = g.player; if (g.net && g.net.guest && !g.net.allowAsc) return false; /* online guest: the host's PC starts every tier change */ if (g.cfg && g.cfg.mode === 'survival') return false; /* SURVIVAL: one city, no ladder */ return !this.cin && !(g.cine && g.cine.active) /* ---- CINE ---- */ && this.tier < this.last && !g.ended && P && P.alive && !g.swallowAnims.length && g.state === 'play'; }
  /** QA hook (window.__dm.ascend): force the next ascension now. opts.instant skips the cinematic (swap in this call). Returns false when there is nothing to ascend to. */
  ascend(force = false, opts = {}) {
    const g = this.g; if (this.cin || this.tier >= (force ? TIERS.length - 1 : this.last) || !g.player) return false;
    if (force && this.tier >= this.last) this.last = Math.min(TIERS.length - 1, this.tier + 1);
    if (!this.pre) this.startPregen(); if (!this.pre) return false; if (!this.pre.done) { if (force || opts.instant) this.pregenSync(); else return false; } if (!this.pre || !this.pre.done) return false;
    if (opts.instant || this.pre.pack.seam) { this.swap(this.pre.pack); return true; } this.beginCinematic(true); return true;
  }

  // ---------- cinematic ----------
  beginCinematic(forced) {
    const g = this.g, P = g.player; this.cin = { t: 0, swapped: false, hold: 0, rings: 0, forced: !!forced, from: this.tier }; this.log.push(['cin-start', +g.elapsed.toFixed(1), this.tier + 1]);
    for (const m of g.monsters) { m.in.x = m.in.z = 0; m.in.breath = false; }
    P.invuln = Math.max(P.invuln, CIN.dur + 0.5); g.fx.addShake(1.4); g.audio.play('tier', null, null, 1);
    const f = g.hud.feel; if (f && f.cinStart) f.cinStart(g);
  }
  updateCin(rdt) {
    const g = this.g, c = this.cin, P = g.player; c.t += rdt;
    const d = this.def, pk = CIN.peak;
    if (!c.swapped) {
      const u = clamp(c.t / pk, 0, 1), e = u * u * (3 - 2 * u); g.zoomK = 1 + (CIN.zoom - 1) * e; this.fovAsc = CIN.fov * e; this.setFlash(smoothstep(0.55, 1.0, u));
      const ringT = [0.05, 0.4, 0.75, 1.1, 1.4]; while (c.rings < ringT.length && c.t >= ringT[c.rings]) { const k = c.rings++, R = P.R; g.fx.ring(P.x, P.y + 0.4, P.z, R * (5 + 4 * k), k % 2 ? 0xffffff : P.pal.glowHex, 1.2); g.fx.flash(P.x, P.y + R * 1.3, P.z, R * (4 + 2 * k), 0xffffff); if (k === 2) g.fx.addShake(1.1); }
      P.invuln = Math.max(P.invuln, 1); for (const m of g.monsters) if (m.alive) { m.in.x = m.in.z = 0; m.in.breath = false; }
      if (c.t >= pk) {
        const p = this.pre;
        if (p && p.done) this.swap(p.pack);
        else { c.hold += rdt; if (!p) this.startPregen(); this.stepPregen(10); this.hint = ''; if (c.hold > 90) { /* the build never finishes: give up rather than freeze */ this.cin = null; this.setFlash(0); g.zoomK = 1; this.fovAsc = 0; return; } c.t = pk; }
      }
    } else {
      const u = clamp((c.t - pk) / (CIN.dur - pk), 0, 1); this.setFlash(1 - smoothstep(0, 0.9, u)); const e = u * u * (3 - 2 * u); g.zoomK = lerp(c.zk0, 1, e); this.fovAsc = lerp(c.fov0, 0, e);
      if (c.t >= CIN.dur) { g.zoomK = 1; this.fovAsc = 0; this.setFlash(0); this.cin = null; }
    }
  }
  /** time scale of the game clock during the cinematic */
  get timeScale() { return this.cin ? CIN.slow : 1; }

  // ---------- the swap ----------
  /** make a built pack the live tier (shared by the swap and the ?tier=N start) */
  adopt(pack) {
    const g = this.g, id = pack.id, B = pack.def;
    g.world = pack.world; g.city = pack.city; g.ents = pack.ents; g.ents.bindHooks(); g.grp = pack.grp; g.atlas = null; g.destroy = new Destruction(g); g.projMesh = null;
    g.spawnAngles = pack.spawns.map((s) => s.ang ?? 0); g.tier = id; g.tierDef = B; this.tier = id; this.startPack = pack; setSizeHooks(g); UNIT.u = pack.world.unit ?? unitOf(id);
    g.builtKey = null; g.worldKey = null; g.freshWorld = false;   // a tier world is never reused by a restart (Game.key also carries startTier)
    g.progMass = pack.progMass; g.eatenMass = 0; g.milList.length = 0; g.projectiles.length = 0;
    this.homeFx = pack.homeland || null; this.tierTick = B.tierTick ? (gg, dt) => B.tierTick(gg, dt, pack) : (pack.homeland && pack.homeland.tick ? (gg, dt) => pack.homeland.tick(gg, dt) : null);
    const mood = pack.world.mood; g.renderer.toneMappingExposure = mood.exposure; if (g.bloom) { g.bloom.strength = mood.bloom; g.bloom.threshold = pack.world.moodKey === 'night' ? 0.8 : 0.95; }
  }
  swap(pack) {
    if (this.g.nukes) this.g.nukes.clear();   /* a blast cloud belongs to the world it was born in: its work lists hold that world's buildings and its radius is in that world's units. Left alive across the swap it kept carving the old buildings (the simulation threw on about a third of the frames) and ate the new world at 80 times its size */
    if (pack.seam) return this.swapSeam(pack);
    this.endPreview(pack);
    this.fails = 0; this.retryAt = 0;   // a successful ascension clears the failure budget (two failures in different tiers must not cap the run)
    const g = this.g, P = g.player, t0 = performance.now(), from = this.tier, to = pack.id, A = TIERS[from], B = TIERS[to];
    // stats of the tier we leave
    this.stats.push({ tier: from, name: A.name, t0: this.t0, t1: g.elapsed, items: g.stats.items - this.items0, score: Math.round(P.score - this.score0), pct: g.worldPct() }); this.items0 = g.stats.items; this.score0 = P.score; this.t0 = g.elapsed;
    const arm = g.camDist || 10, Rold = P.R;
    // 1. free the old tier (its Entities batches, world group, buildings, atlas, environment map, shadow map)
    this.dropOld({ ents: g.ents, world: g.world });
    // 2. the new tier: its kinds join KIND_LIST (their batches were created during pregen), its group is re-parented from the detached scene into the live one
    activateTierKinds(to); pack.world.attach(g.scene); g.scene.add(pack.grp); this.adopt(pack);
    // 3. fx pools hold effects of the old world
    this.clearFX(g.fx);
    // 4. monsters keep their ability / score / size ratio; positions come from the new tier's spawns
    this.rebaseAll(pack, from, to);
    // 5. camera continuity: the arm keeps its on-screen size, then eases back to the tier's normal framing
    const fr = g.hud.feel ? g.hud.feel.frame(P.R) : 4.8 * P.R + 5.5, newArm = arm * (P.R / Rold); const c = this.cin;
    g.zoomK = clamp(newArm / fr, 1, 8); if (c) { c.swapped = true; c.zk0 = g.zoomK; c.fov0 = this.fovAsc; }
    g.camTarget.set(P.x, P.y + 1.25 * P.R, P.z); g.camCur = null; g.camSmooth = 0; g.camDist = newArm; g._armDd = undefined; g.camYaw = P.yaw; g.camPitch = 0.34;
    if (g.hud.feel && g.hud.feel.rebase) g.hud.feel.rebase(g);
    g.applyQuality(); g.world.sun.shadow.mapSize.set(g.Q.shadow, g.Q.shadow);
    if (g.hud.tierChanged) g.hud.tierChanged(g, from, to);
    // 6. score + banner
    P.score += 2500 * to * B.scoreMul; this.announce(B);
    this.pre = null; this.waitT = 0; this.hint = '';
    this.swapMs = performance.now() - t0; this.lastSwap = { from, to, ms: this.swapMs, R: P.R, Rold, t: g.elapsed }; this.log.push(['swap', +g.elapsed.toFixed(1), to, Math.round(this.swapMs)]);
    return true;
  }
  // ---------- ONE WORLD: the seamless re-base ----------
  // The next world is the live one seen from higher up. Before the hero grows into it, its far islands already stand on the horizon of the live world (preview: the
  // pack's island and entity groups hang in the live scene at 1 / K). The swap itself replaces containers and multiplies every length by K: the island the hero stands
  // on is handed over as it is (def.seam().retain), monsters, camera, particles, sea and shadow state are re-based by the same factor. Nothing is re-spawned, flashed
  // or announced, so the frame after the swap is the frame before it.
  startPreview(pack) {
    const g = this.g, S = pack.seam, pv = (this.pv = new THREE.Group()); pv.scale.setScalar(1 / S.K); pv.userData.preview = true;
    const back = (pv.userData.back = []); for (const o of S.show(pack)) { back.push([o, o.parent]); pv.add(o); } g.scene.add(pv); if (S.begin) S.begin(g, pack, pv); if (!this.tier && g.world.far && pack.world.isles) takeGuests(g.world, pack.world, S.K, g.monsters);   /* OPEN SEA: its islands are solid here too */ this.placePreview(S); pv.updateMatrixWorld(true); this.pvT = 0; this.log.push(['preview', +g.elapsed.toFixed(1), pack.id]);
  }
  /** the preview group: the next world, drawn in the live world's numbers (new = old * K + off) */
  placePreview(S) { const pv = this.pv, O = S.off, K = S.K; if (pv && O) pv.position.set(-O.x / K, -O.y / K, -O.z / K); }
  tickPreview(pack, dt) {
    const g = this.g, S = pack.seam, P = g.player, K = S.K, nw = pack.world, ow = g.world; if (!this.pv || !ow) return;
    if (S.tick) S.tick(g, pack, dt); this.placePreview(S); guestTick(g, dt);
    this.pvT -= dt; if (this.pvT <= 0 && ow.waterMat && !S.off) {
      this.pvT = 0.4; const px = P.x * K, pz = P.z * K;
      if (nw.cullIsles) nw.cullIsles(px, pz, (ow.fogFar || 1e9) * K, P.R * K);
      // shorelines of the far islands in the live sea: the fine layers when the live world has none of its own, the coarse sea texture always
      if (nw.updateLayers && !ow.isles) { nw.updateLayers(px, pz); nw.pushIslands(ow, 1 / K); }
      if (nw.depthTex) ow.setSea(nw.depthTex, nw.depthE, 1 / K, ow.isles ? 2 : 1);
    }
    // visible-set mode: the pack's entity views are filled against the live camera, in the pack's units
    const ents = pack.ents; if (ents && ents.view) {
      const c = this.pvCam || (this.pvCam = new THREE.PerspectiveCamera()), cam = g.camera; c.fov = cam.fov; c.aspect = cam.aspect; c.near = cam.near * K; c.far = cam.far * K; c.updateProjectionMatrix();
      c.position.copy(cam.position).multiplyScalar(K); if (S.off) c.position.add(S.off); c.quaternion.copy(cam.quaternion); c.updateMatrixWorld(true);
      /* small things of the next world come in one by one while the hero grows: in the city the smallest drawn size is up to 3 times the base (Game.cityPx), after the swap it is the base */ const b = g.entPxBase ?? g.Q.entPx, px = g.tier ? g.entPx : lerp(g.entPx, b, smoothstep(0.5, 0.95, P.R / this.def.rAsc));
      ents.cull(c, (S.far ? S.far(g) : (ow.fogFar || 40000)) * K, px, (g.H * 0.5) / Math.tan(cam.fov * Math.PI / 360), null, kindsOfTier(pack.id));
    }
  }
  /** take the preview apart: the pack's groups go back under the pack (dispose: a cancelled pregen frees them with the rest) */
  endPreview(pack, dispose) {
    const pv = this.pv; if (!pv) return; this.pv = null; const S = pack.seam, ow = this.g.world; guestsDone(ow);
    if (S && S.end) { try { S.end(this.g, pack, !!dispose); } catch (e) { console.warn('seam end', e); } }
    for (const [o, par] of pv.userData.back || []) { pv.remove(o); (par || pack.scene).add(o); }
    if (pv.parent) pv.parent.remove(pv);
    if (ow && ow.waterMat && ow.tierId !== pack.id) { if (!ow.isles) ow.setIslands(null, []); ow.setSea(null, 1, 1, ow.isles ? 2 : 1); }
  }
  swapSeam(pack) {
    this.fails = 0; this.retryAt = 0;
    const g = this.g, P = g.player, t0 = performance.now(), from = this.tier, to = pack.id, A = TIERS[from], B = TIERS[to], S = pack.seam, K = S.K, ow = g.world, nw = pack.world, Rold = P.R;
    if (S.fix) S.fix(g, pack); const O = S.off || null;   // the offset is final from here on
    this.stats.push({ tier: from, name: A.name, t0: this.t0, t1: g.elapsed, items: g.stats.items - this.items0, score: Math.round(P.score - this.score0), pct: g.worldPct() }); this.items0 = g.stats.items; this.score0 = P.score; this.t0 = g.elapsed;
    // 1. the preview groups go back into the pack; what stays of the old world moves into the new one (marked so that freeing the old world keeps it)
    this.endPreview(pack);
    const kept = S.retain(g, pack, { world: ow, city: g.city, ents: g.ents }) || { mats: [], texs: [] };
    for (const m of kept.mats) (m.userData || (m.userData = {})).keep = true; for (const t of kept.texs) if (!t.userData.shared) { t.userData.shared = true; t.userData._kept = true; }
    // 2. the sea and the shadow frustum keep their state (same pattern, same texel grid), in the new numbers
    for (const k of ['wLv', 'wLvPrev', 'wUn', 'wUnPrev', 'wMix']) if (ow[k] !== undefined) nw[k] = ow[k];
    if (ow.wSq !== undefined) { nw.wSq = ow.wSq * K; nw.wU = ow.wU * K; } if (ow.swA !== undefined) nw.swA = ow.swA * K; if (O || ow.swO) nw.swO = { x: (ow.swO ? ow.swO.x * K : 0) + (O ? O.x : 0), z: (ow.swO ? ow.swO.z * K : 0) + (O ? O.z : 0) }; if (ow._sLog !== undefined) nw._sLog = ow._sLog + Math.log(K);
    // 3. containers
    const pm = g.projMesh; g.projMesh = null;   // the shell mesh belongs to no world: freeing it here made the next frame link its program again
    this.dropOld({ ents: g.ents, world: ow });
    for (const m of kept.mats) delete m.userData.keep; for (const t of kept.texs) if (t.userData._kept) { delete t.userData._kept; delete t.userData.shared; }
    activateTierKinds(to); nw.attach(g.scene); g.scene.add(pack.grp); g.fx.carry = true; try { this.adopt(pack); } finally { g.fx.carry = false; } if (pm) { g.projMesh = pm; pm.count = 0; }
    if (S.after) S.after(g, pack);
    // 4. every monster: same place, same pose, same relative size
    const far = to === 4 && !g.net ? g.monsters.filter((m) => m !== P && m.alive && Math.hypot(m.x - P.x, m.z - P.z) > 5 * (P.R + m.R)) : null;
    for (const m of g.monsters) this.rescaleOne(m, K, B, O, S, g);
    for (const m of g.monsters) { m.leftBehind = !g.net && m !== P && m.alive && m.R < 0.2 * P.R; if (g.net && m !== P && m.alive) this.netCatchUp(m, P, B); }   /* ONLINE: two players, nobody is left behind (see netCatchUp) */
    if (far && far.length) apart(g, far.filter((m) => !m.leftBehind));   /* the map has curled into a ball: who was on the other side of the world stood next to the hero. One it was near to stays */
    // 5. particles, debris, marks on the ground, rings and spray on the sea; then the camera
    g.fx.rescale(K, O); if (g.waterfx) g.waterfx.rescale(K, O, nw);
    g.camTarget.multiplyScalar(K); if (g.camCur) g.camCur.multiplyScalar(K); g.camDist *= K; if (g._armDd !== undefined) g._armDd *= K; g.camera.position.multiplyScalar(K); g.zoomK = 1;
    if (O) { g.camTarget.add(O); if (g.camCur) g.camCur.add(O); g.camera.position.add(O); }
    if (S.settled) S.settled(g, pack);
    const F = g.hud.feel; if (F && F.rescale) F.rescale(g, K);
    g.applyQuality(); nw.sun.shadow.mapSize.set(g.Q.shadow, g.Q.shadow);
    if (g.hud.tierChanged) g.hud.tierChanged(g, from, to, K);
    this.pre = null; this.waitT = 0; this.hint = '';
    this.swapMs = performance.now() - t0; this.lastSwap = { from, to, ms: this.swapMs, R: P.R, Rold, t: g.elapsed, seam: true }; this.log.push(['swap', +g.elapsed.toFixed(1), to, Math.round(this.swapMs)]);
    return true;
  }
  /** ONLINE: at a tier change the smaller of the two players is lifted to a playable size in the new world (it would otherwise be stranded on the old map with nothing left to eat).
   *  Runs on both PCs with the same numbers; the host's PC stays the referee for mass afterwards. */
  netCatchUp(m, P, B) {
    const Rf = Math.max(0.35 * P.R, 0.8 * B.rStart); if (!(m.R < Rf)) return;
    const ms = rToMass(Rf); m.mass = ms; m.massTarget = Math.max(m.massTarget, ms); m.R = Rf; m.peakR = Math.max(m.peakR, Rf); m.anim.R = Rf;
    m.lastTier = m.tierOf(Rf); m._prevR = Rf; m.updateMouth(); m.applyTransform();
    const h = this.g.hud; if (h && h.toast) h.toast(m.isRemote ? 'YOUR FRIEND CAUGHT UP' : 'CATCH-UP SURGE', m.isRemote ? 'They grew so the duel goes on in the new world' : 'You grew so the duel goes on in the new world', 'swallow');
  }
  rescaleOne(m, K, B, O, S, g) {
    const f = K * K * K; m.mass *= f; m.massTarget *= f; m.wound *= f; m.wasted *= f; m.healed *= f;
    m.startMass = m.isPlayer ? Math.min(rToMass(B.rStart), m.mass) : m.startMass * f;
    m.R = massToR(m.mass); m.peakR *= K; m.anim.R = m.R;
    if (S && S.place) S.place(g, m);   // (in the old numbers: a seam may move a monster first, e.g. off the far side of a globe)
    m.x *= K; m.z *= K; m.y *= K; m.groundY *= K; m.vx *= K; m.vz *= K; m.vy *= K; m.kx *= K; m.kz *= K; if (m.startPos) { m.startPos.x *= K; m.startPos.z *= K; }
    if (O) { m.x += O.x; m.z += O.z; m.y += O.y; m.groundY += O.y; if (m.startPos) { m.startPos.x += O.x; m.startPos.z += O.z; } }
    { const w = m.swim; if (w) { for (const k of ['vyS', 'vMaxL', 'heave', 'bobV', 'offY', 'hi', 'lo', 'G', 'netY']) if (typeof w[k] === 'number') w[k] *= K; if (w.br) { w.br.G *= K; w.br.v0 *= K; } } }   // a swimmer's own speeds and heights: left in the old unit, a sink rate of a few cm/s became a plunge of a third of the body
    m.toy = null; if (m.sw) m.sw.fresh = true; /* MOVES: the tail's last line is in the old numbers: the sweep struck across the whole map */ m.lastTier = m.tierOf(m.R); m._prevR = m.R; m._lodFar = false; m.eatBudget = 0; m.updateMouth(); m.applyTransform();
    if (m.brain) { const b = m.brain; b.goal = null; b.goalT = 0; b.tgt = null; b.rival = null; if (b.bl) b.bl.clear(); b.arriveT = 0; b.eligTier = -99; b.elig = []; b.stuckT = 0; b.lastPos = { x: m.x, z: m.z }; b.unT = 0; b.catchT = 0; }
  }
  dropOld(old) {
    const g = this.g; try { old.ents.disposeAll(); } catch (e) { console.warn('dispose ents', e); }
    for (const k of KIND_LIST) k.batch = null;   // the OLD tier's kinds (the pregen batches belong to the new tier's kinds, which are not in KIND_LIST yet)
    const w = old.world; for (const o of [w && w.group, g.grp, g.projMesh]) if (o) { o.traverse(freeObject); if (o.parent) o.parent.remove(o); }
    if (w) { if (w.envRT) { w.envRT.dispose(); w.envRT = null; } if (w.sun && w.sun.shadow.map) { w.sun.shadow.map.dispose(); w.sun.shadow.map = null; } if (w.farSun && w.farSun.shadow.map) { w.farSun.shadow.map.dispose(); w.farSun.shadow.map = null; } }
    g.scene.environment = null; g.scene.fog = null; for (const a of g.swallowAnims) a.m.model.group.visible = false; g.swallowAnims.length = 0;
  }
  clearFX(fx) {
    for (const p of [fx.norm, fx.add, fx.sm]) if (p && p.life) { p.life.fill(0); if (p.size) p.size.fill(0); for (const a of [p.pa, p.ca, p.sa]) if (a) a.needsUpdate = true; }
    if (fx.debris) fx.debris.length = 0; if (fx.debrisMesh) fx.debrisMesh.count = 0; fx.shake = 0; if (fx.clearBlast) fx.clearBlast();
  }
  announce(B) {
    const g = this.g, f = g.hud.feel; const sub = B.tagline + ((B.nowEdible || B.kinds).length ? '  \u00b7  now edible: ' + (B.nowEdible || B.kinds).slice(0, 3).join(', ') : '');
    if (f) f.showBanner(`ASCENDED \u2014 ${B.name} SCALE`, sub, 'evolve', 4.6); else if (g.hud.banner) g.hud.banner(`ASCENDED \u2014 ${B.name} SCALE`);
    g.audio.play('unlock', null, null, 1);
  }
  onTier(m, R) {   // Game.onTier for tier > 0: the kinds that just became edible (feel.js turns it into a beat / a text toast about every 3rd tier)
    const g = this.g; if (!m.isPlayer) return; const lo = EAT_MAX * (m._prevR || R), hi = EAT_MAX * R, names = new Map();
    for (const k of KIND_LIST) { if (!k.tier || !k.batch || !k.batch.list.length || k.size < 0.3) continue; if (k.size > lo && k.size <= hi) names.set(k.name, Math.max(names.get(k.name) || 0, k.size)); }
    const arr = [...names]; if (g.hud.feel) g.hud.feel.tier(g, m, R, arr); else if (arr.length) { g.hud.toast('YOU GROW', 'Now edible: ' + arr.slice(0, 4).map((x) => x[0]).join(', '), 'tier'); g.audio.play('tier', null, null, 1); }
    m._prevR = R;
  }
  winMsg() { const d = this.def; return d.winMsg || (this.tier === 0 ? 'The city has been devoured.' : d.last ? 'The universe has been devoured.' : `The ${d.noun} has been devoured.`); }

  // ---------- ?tier=N start (Game.build) ----------
  async buildStart(cfg, progress, yieldUI) {
    const g = this.g, id = cfg.startTier | 0, def = TIERS[id], ST = { world: 0.05, heights: 0.08, visuals: 0.14, populate: 0.3, commit: 0.6, built: 0.85, warm: 0.9, ready: 0.92 };
    if (g.world) g.teardown(false);
    g.a0 = new RNG(cfg.seed * 7 + 1).range(0, TAU); activateTierKinds(id); g._stage = 'world'; progress(0.04, 'Stretching the world\u2026'); await yieldUI();
    g.fx = new FX(g.scene, g.Q); g.fx.setScale(g.H * g.pr, 62 + (g.fovBonus || 0));
    const pack = await g.runSliced(this.buildGen(id, g.scene, { warm: false, homeland: false, fx: g.fx }), () => { const b = this.building; if (b) progress((ST[b.stage] ?? 0.5) + (b.stage === 'commit' ? 0.25 * (b.prog || 0) : 0), `${def.name} scale\u2026`); });
    this.building = null; this.adopt(pack); g.scene.add(g.camera); this.t0 = 0; this.items0 = 0; this.score0 = 0;
  }
  /** spawn spot + start radius of monster i of a ?tier=N session (Game.resetSession) */
  startSpot(i, rival) { const sp = this.startPack.spawns, s = sp[i % sp.length], B = this.def; return { x: s.x, z: s.z, yaw: s.yaw, R: B.rStart * (rival ? 0.9 : 1) }; }
  afterStart(mons) {
    const B = this.def; for (const m of mons) { m.maxForm = 3; m.model.form = 3; m.startMass = rToMass(B.rStart); m.lastTier = m.tierOf(m.R); m._prevR = m.R; m.intro = Math.min(m.intro, 1.4 + 0.3 * m.id); }
    if (!this.g.net) apart(this.g, mons);
  }

  // ---------- rebasing ----------
  /** exact rebase of every monster (see js/tiers/README.md "Rebasing"): hero first, rivals relative to it */
  rebaseAll(pack, from, to) {
    const g = this.g, A = TIERS[from], B = TIERS[to], P = g.player, mons = g.monsters, sp = pack.spawns, world = pack.world, toy = pack.homeland && pack.homeland.toy;
    const olds = new Map(); for (const m of mons) olds.set(m, { x: m.x, z: m.z, yaw: m.yaw, R: m.R }); const Rh = B.rStart * clamp(P.R / A.rTop, 1, 1.3), Rp = P.R;
    for (const m of mons) m.toy = null;
    this.rebaseOne(P, Rh, B, sp[0], world);
    mons.forEach((m, i) => {
      if (m === P || !m.alive) return;
      // ---- PERSISTENT RIVALS ---- a rival far behind the hero (< 35 % of its size) is NOT lifted to the new tier's scale: it stays on the toy island of the old world at its true relative size, visible and swallowable
      const o = olds.get(m);
      if (toy && o && o.R / Rp < 0.35 && !g.net) {   /* ONLINE: the other player always comes along (rebaseOne + the size floor below) */
        const Rn = Math.max(Rh * o.R / Rp, 0.1 * B.rStart), q = toy.to(o.x, o.z);
        this.rebaseOne(m, Rn, B, { x: q.x, z: q.z, yaw: o.yaw + toy.rot }, world); m.startMass = rToMass(Rn); m.toy = toy; m.leftBehind = true; m.y = Math.max(m.y, toy.h(m.x, m.z)); m.groundY = m.y;
        return;
      }
      m.leftBehind = false;
      const key = m.brain && m.brain.d && m.brain.d.name ? m.brain.d.name.toLowerCase() : 'normal', fl = (FLOOR_RATIO[key] ?? 0.55) * P.R;
      // 0.8 rStart: Monster clamps mass >= 0.5 startMass (R >= 0.794 rStart); a smaller target would be silently raised on its first update
      const Rn = Math.max(B.rStart * clamp(m.R / A.rTop, 0.3, 1.3), fl, 0.8 * B.rStart); this.rebaseOne(m, Rn, B, sp[i % sp.length], world);
    });
    if (!g.net) apart(g);   /* js/apart.js: no rival beside the hero in the new world */
  }
  rebaseOne(m, Rn, B, s, world) {
    const old = m.R, newMass = rToMass(Rn), f = newMass / m.mass, peakRatio = Math.max(1, m.peakR / old);
    m.mass = newMass; m.massTarget *= f; m.wound *= f; m.wasted *= f; m.healed *= f; m.startMass = rToMass(B.rStart); m.R = massToR(m.mass); m.peakR = m.R * peakRatio; m.anim.R = m.R;
    // the ascension reward: half of the open wound is closed and a quarter of what was lost versus the peak comes back (hero only)
    if (m.isPlayer) { const gap = Math.max(0, rToMass(m.peakR) - m.massTarget); m.massTarget += 0.25 * gap + 0.5 * m.wound; m.wound *= 0.5; }
    m.vx = m.vz = m.vy = m.kx = m.kz = 0; m.in.x = m.in.z = 0; m.in.breath = false; m.stun = 0; m.dashT = 0; m.whirlT = 0; m.breathOn = false; m.stompState = 0; m.stompT = 0; m.air = false; m.roarT = 0; m.wading = 0; m.inWater = false;
    for (const k in m.cd) m.cd[k] = 0; m.heat = 1; m.heatLock = 0; m.catchup = 1; m.hit = 0; m.spinOff = 0; m.eatBudget = 0;
    m.x = s.x; m.z = s.z; m.yaw = s.yaw; m.startPos = { x: s.x, z: s.z }; m.y = Math.max(world.heightAt(s.x, s.z), -0.72 * m.R); m.groundY = m.y; m.intro = 0; m.introT = 0; m.invuln = Math.max(m.invuln, 1.6);
    m.lastTier = m.tierOf(m.R); m._prevR = m.R; m._lodFar = false; m.model.group.visible = true; m.maxForm = Math.max(m.maxForm, 3); m.model.form = 3; m.updateMouth(); m.applyTransform();
    if (m.brain) { const b = m.brain; b.goal = null; b.goalT = 0; b.tgt = null; b.rival = null; if (b.bl) b.bl.clear(); b.arriveT = 0; b.eligTier = -99; b.elig = []; b.stuckT = 0; b.lastPos = { x: m.x, z: m.z }; b.t = 0.2 + Math.random() * 0.3; b.mode = 'forage'; b.unT = 0; b.catchT = 0; }
  }

  // ---------- results ----------
  /** per-tier stats for the end screen; the total score is the hero's score (already tier-weighted in Monster.gain, so one monotone number) */
  summary() {
    const g = this.g, P = g.player, cur = { tier: this.tier, name: this.def.name, t0: this.t0, t1: g.elapsed, items: g.stats.items - this.items0, score: Math.round(P.score - this.score0), pct: g.worldPct() };
    return { tiers: [...this.stats, cur], reached: this.tier, name: this.def.name, disp: dispH(P.peakR || P.R, this.tier), last: this.last };
  }
}

export { supplyTable };
