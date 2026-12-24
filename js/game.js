import { tick as ultraTick, watchShaders } from './ultrarule.js';   /* who gets Ultra */
import { warmPlantDepth } from './model_fx.js';
import { SvBeats } from './svcine.js';
import { Escape } from './escape.js';
import { Events } from './events.js';
import { Medals } from './medals.js';
import { Story, preloadVoice } from './story.js';
import { BEND } from './bend.js';
import { WaterFX } from './water_fx.js'; // ---- P1:water ----
import * as THREE from 'three';
import { EffectComposer } from 'three/addons/postprocessing/EffectComposer.js';
import { RenderPass } from 'three/addons/postprocessing/RenderPass.js';
import { UnrealBloomPass } from 'three/addons/postprocessing/UnrealBloomPass.js';
import { OutputPass } from 'three/addons/postprocessing/OutputPass.js';
import { birdsSetup } from './birds.js'; import { dayGrade } from './daylight.js'; import { createUltra, EYE as UEYE } from './ultra.js'; import { UL } from './ultra_glsl.js';   /* ULTRA: the highest level's own chain */
import { ShaderPass } from 'three/addons/postprocessing/ShaderPass.js';
import { Air, lookOf } from './atmos.js';   /* LIGHT AND AIR */
import { aoWanted, createAO } from './ssao.js';   // ---- AO ---- desktop-only depth-only SSAO pass (js/ssao.js)
import { World, MOODS, SEA, PLAT } from './world.js';
import { CityShadow, drawOrder } from './shadowproxy.js';
import { CityFar } from './cityfar.js';
import { seaSight } from './farsea.js';   /* OPEN SEA */
import { City, PITCH } from './city.js';
import { Entities } from './entities.js';
import { CMB, tickChunks } from './combat_core.js';            // ---- P1:combat ----
import { tickTopples, tickHazards } from './combat_world.js';   // ---- P1:combat ----
import { FX } from './fx.js';
import { SmokePass } from './smoke_draw.js';   /* SMOKE */
import { Nukes } from './nuke.js';
import { BB } from './blackbox.js';
import { Pad } from './pad.js';
import { makeHuman, humanModel, survivorSpawn, survivalAI, HUMAN_R } from './survivor.js';
import { TEAM_ID, teamMate } from './coop.js';   // online co-op Survival: the second survivor, revive, team end
import { makeAtlas } from './textures.js';
import { Governor, DisplayProbe, capK } from './governor.js';
import { isTouchDevice, snapHz } from './device.js';
import { KINDS, KIND_LIST, initKinds } from './kinds.js';
import { Monster, ABIL, CAT_ABIL, START_R, EAT_MAX, CELL_EAT_R, SWALLOW } from './monster.js';
import { Brain, DIFF, islandTick } from './ai.js';
import { showNukeUnlock } from './nukeui.js';
import { Destruction } from './destroy.js';
import { PALETTES, animateMonster, primeMonsterGen, clearPrimed } from './monsterModel.js';
import { prepKaiju } from './kaijuModel.js';   /* KAIJU */
import { formOfR, pvpOpen } from './monster.js';
import { SeaLife } from './sealife.js';   /* SEALIFE: corals, kelp, fish and the deep's own creatures in every sea world */
import { SwimSys, warmUnder } from './swim.js';   /* SWIM: swimming and diving in every mode */
import { warmWater } from './water_spray.js';   /* SEA SPRAY: the spray program, compiled at warm-up */
import { beginEntrances } from './entrance.js';   /* ENTRANCE: how each monster comes on (rise / stand / stride / wade / drift) */
import { atomicKill, tickMeltdowns } from './atomic_kill.js';
import { prewarmEvac } from './evac.js';   /* SURVIVAL: the rescue's shaders */
import { nukeLoss, directHit } from './nuke_rules.js';   /* a direct hit of a charged breath: much more mass, a longer knock-down */   /* STORY:atomic */
import { swallowAnim, swallowTick } from './eatfx.js';
import { meleeTick } from './melee.js'; import { beamBurst } from './blows.js';   /* MELEE */
import { bodyTick } from './body.js';   /* BODY */
import { grabsTick } from './melee_grab.js';
import { meleeClock } from './melee_feel.js'; import { meleeCam, meleeCamReset } from './meleecam.js';
import { Combo } from './combo.js';   /* FRENZY: the feeding-frenzy score multiplier */   // ---- EAT FX ---- monster swallows: clamp, lift, shake, gulp
import { CELL, FH, CELL_MASS, CELL_SIZE, F_REAL } from './building.js';
import { RNG, clamp, lerp, damp, dampAngle, angDiff, smoothstep, TAU, massToR, fmtTime, skR, skU, UNIT } from './util.js';
import { primeMini } from './tiers/mini.js';   /* SPEED */
import { cullKept } from './tiers/kept.js';   /* ONE WORLD: the city's props on the home island of the sea world */
import { indoorTick, syncIndoor, indoorArm, indoorShoulder, indoorView, monsterCut, canCut } from './indoor.js'; import { gapOf } from './apart.js'; import { ARM, armTick, overRivals, armReset, ownBack } from './camarm.js';   // ---- HOUSE ---- Survival: buildings open up around the person indoors
import { weatherSetup, weatherTick, weatherOff, weatherGrade } from './weather.js'; import { WX } from './wx.js';   /* WEATHER */
import { lightFrame, lightAfter, lightOff } from './light.js'; import { bounceGen, bounceOff } from './bounce.js';   /* BOUNCE, local light, weather, the eye */
import { nightSetup, nightTick, nightOff } from './nightlight.js';   /* ---- NIGHT ---- lamp pools and window light on the streets after dark (a baked light map, no lights) */
import { TierRuntime, TIERS, dispH as dispHTier } from './scale.js'; // ---- SCALE ----
import { milAggro, MIL_ON, SIEGE, stage as socialStage } from './social.js'; // SOCIAL: size-aware reactions + music stage
import { dangerLevel, warmFlash } from './reactions.js'; import { siegeSetup, siegeTick, siegeOff, siegeFall, airRaid } from './siege.js'; import { siegeMode } from './power.js'; import { armySetup, armyOff, armyTick, armyShot, shotTrail, shotHit, shotDraw, armyDown } from './army.js';   /* SIEGE: the city's answer, step by step */
import { Cine } from './cine.js';                                   // ---- CINE ---- cut-scene engine
import { Endings, registerActions, shownPct, worldDone, warmBeam } from './endings.js';
import { aimCam } from './aim.js'; import { warmHull } from './ferrox_hull.js';   // FERROX's swim hull and thrusters: compiled at world start   // ---- CINE ---- match endings + survival evacuation

const GRADE = {
  uniforms: { tDiffuse: { value: null }, uTime: { value: 0 }, uHurt: { value: 0 }, uFade: { value: 1 }, uVig: { value: 0.28 }, uSat: { value: 1.08 }, uAb: { value: 0 }, uTint: { value: new THREE.Color(1, 1, 1) }, uCon: { value: 1 }, uExp: { value: 1 }, uSh: { value: new THREE.Vector3(1, 1, 1) }, uHi: { value: new THREE.Vector3(1, 1, 1) }, uGrn: { value: new THREE.Vector3(0, 0, 0) } },
  vertexShader: 'varying vec2 vUv; void main(){ vUv=uv; gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.); }',
  fragmentShader: `uniform sampler2D tDiffuse; uniform float uTime,uHurt,uFade,uVig,uSat,uAb,uCon,uExp; uniform vec3 uTint,uSh,uHi,uGrn;
  #ifdef DM_DAY
  uniform sampler2D tEye; uniform vec2 uEye;
  #endif
  varying vec2 vUv;
  float h(vec2 p){ return fract(sin(dot(p,vec2(12.9898,78.233)))*43758.5453); }
  vec3 dmSafe(vec3 c){ return (any(isnan(c)) || any(isinf(c))) ? vec3(0.) : clamp(c, vec3(0.), vec3(64.)); }   /* a NaN / Inf pixel (Apple GPUs, half floats) never reaches the screen */
  void main(){ vec2 c=vUv-0.5; float r=length(c); vec2 off=c*uAb*r*0.02;
    vec3 col=dmSafe(vec3(texture2D(tDiffuse,vUv+off).r,texture2D(tDiffuse,vUv).g,texture2D(tDiffuse,vUv-off).b));
    float l=dot(col,vec3(.2126,.7152,.0722));
  #ifdef DM_SHARP
    { vec2 px=1.0/vec2(textureSize(tDiffuse,0)); vec3 nb=dmSafe(texture2D(tDiffuse,vUv+vec2(px.x,0.)).rgb+texture2D(tDiffuse,vUv-vec2(px.x,0.)).rgb+texture2D(tDiffuse,vUv+vec2(0.,px.y)).rgb+texture2D(tDiffuse,vUv-vec2(0.,px.y)).rgb)*0.25;
      float ln=dot(nb,vec3(.2126,.7152,.0722)); float k=1.0+0.45*clamp((l-ln)/max(max(l,ln),0.03),-0.3,0.3); col*=k; l*=k; }   /* ---- GFX ---- a light unsharp mask on brightness: texture detail reads at screen size */
  #endif
    col=mix(vec3(l),col,uSat); col*=uTint*uExp;
  #ifdef DM_DAY
    if(uEye.y>0.) col*=mix(1.,clamp(pow(uEye.x/exp(texelFetch(tEye,ivec2(0),0).r),0.78),0.55,1.8),uEye.y);
  #endif
    { float g=max(dot(col,vec3(.2126,.7152,.0722)),1e-5); col*=pow(g/0.2,(uCon-1.)*smoothstep(0.0,0.16,g))*mix(uSh,uHi,smoothstep(0.04,0.75,g)); }   /* LIGHT AND AIR: contrast around mid grey, cool shadows, warm lights */
  #ifdef DM_SHARP
    { float mg=max(col.r,col.b), gx=max(col.g-mg,0.); col.g-=gx*uGrn.x; col.r+=gx*uGrn.x*0.16; col*=1.-uGrn.y*clamp(gx/max(col.g,1e-3),0.,1.);   /* DAYLIGHT: leaves and grass are olive, not neon */
      float lb=dot(col,vec3(.2126,.7152,.0722)), bx=max(col.b-max(col.r,col.g),0.); col.b-=bx*uGrn.z*(1.-smoothstep(0.08,0.4,lb)); }   /* and the shade is cool grey, not blue paint */
  #endif
    col*=1.0-uVig*smoothstep(0.3,0.95,r*1.3);
    col=mix(col,vec3(1.0,0.1,0.06)*max(l,0.25),uHurt*smoothstep(0.15,0.85,r*1.4)*0.75);
    col+=(h(vUv*vec2(1280.,720.)+uTime)-0.5)*0.012;
    gl_FragColor=vec4(col*uFade,1.); }`,
};

export const QUALITY = {
  low: { pr: 0.7, msaa: 0, bloom: false, shadow: 1024, name: 'Low' },
  medium: { pr: 1.0, msaa: 2, bloom: true, ao: true, shadow: 2048, name: 'Medium' },
  high: { pr: 1.5, msaa: 4, bloom: true, ao: true, shadow: 2048, name: 'High' },
  /* for real graphics cards, off unless chosen: js/ultra.js. Its material variants are chosen when a world is built */
  ultra: { pr: 1.5, msaa: 2, bloom: true, ao: true, shadow: 4096, aniso: 16, ultra: true, name: 'Ultra' },
  // phone tier (MOBILE_REPORT 6.2). pr = hard cap, prBudget = pixel budget (pr <= sqrt(prBudget / (cssW * cssH))); bloomHalf = bloom works at half the usual size;
  // atlas/aniso/waterSeg/terrainLod are structural (applied when the world is built), the rest switches at runtime (setQuality / governor).
  mobile: { pr: 1.25, prBudget: 450000, msaa: 0, bloom: true, bloomHalf: true, shadow: 1024, atlas: 0.5, aniso: 2, waterSeg: 113, terrainLod: true, lodNear: 100, lodYK: 0, cityK: 1, bldShadow: 'near', entCull: true, entPx: 3, entKeep: 0, entShadow: false, lateSky: true, farClip: true, fpsCap: 60, name: 'Mobile' },
};
// defaults for fields a tier does not list (the desktop tiers keep exactly the look they had)
const QD = { ao: false, prBudget: 0, bloomHalf: false, atlas: 1, aniso: 4, waterSeg: 340, terrainLod: true, lodNear: 240, lodYK: 1.6, cityK: 1.45, bldShadow: 'all', entCull: true, entPx: 1.2, entKeep: 90, entShadow: true, lateSky: true, farClip: false, fpsCap: 0, ultra: false };
/* SEA: the first island's sea per level (js/shore.js): 0 the old one, 1 the plain version of the new one, 2 all of it. Chosen when the world is built; ?sea=old|plain|full overrides it */
const SEAQ = { mobile: 0, low: 0, medium: 1, high: 2, ultra: 2 }, seaOver = (() => { try { const v = new URLSearchParams(location.search).get('sea'); return v === null ? null : ({ old: 0, plain: 1, full: 2 })[v] ?? Math.min(2, Math.max(0, v | 0)); } catch (e) { return null; } })();
/* ONLINE: what decides the shape of the world (size of the island, how the later tiers are filled) is the match's, or the two PCs build different maps; everything else stays each player's own level */
const netShape = (cfg, Q) => { if (cfg && cfg.net && cfg.phone !== undefined) { Q.cityK = cfg.phone ? 1 : 1.45; Q.fpsCap = cfg.phone ? 60 : 0; } return Q; };
const qcfg = (q) => ({ ...QD, sea: seaOver ?? SEAQ[q] ?? 1, ...(QUALITY[q] || QUALITY.medium) });
// Governor ladders: level i = base tier + the changes of levels 1..i (cumulative). Level 0 = best. See governor.js.
const LADDER_MOBILE = [{}, { rival: 1 }, { px: 6 }, { bloom: false }, { pr: 0.75 }, { pr: 0.6 }, { shadow: 'off' }, { plr: 1, px: 10 }, { cap: 30 }];
const LADDER_DESKTOP = [{}, { pr: 0.85 }, { surf: 0 } /* SURFACES: rooms behind glass, mirrored houses, puddle mirrors */, { pr: 0.7, ao: false }, { shadow: 'near', px: 3 }, { pr: 0.55, px: 5 }, { shadow: 'off', px: 8 }];   /* the rungs after the resolution ones cut draw calls and triangles: a frame bound by geometry (a giant hero sees the whole city) gains nothing from fewer pixels */
const LADDER_ULTRA = [{}, { pr: 0.85 }, { ssr: 0 }, { gi: 0 }, { pr: 0.7 }, { surf: 0, ao: false }, { shadow: 'near', px: 3 }, { pr: 0.55, px: 5 }];   /* ULTRA: resolution first (the temporal filter hides most of it), then the mirrors, the bounce light, and on down the desktop ladder */
/* SPEED: what costs script time, step by step (governor `cut`), measured at R 52: people and animals 4 ms a frame, building the next world ahead 3.6 ms. Those first, they do not show: half: people and animals away from
   the monsters move every other frame; pre: share of the time for the next world while there is time; sim: how near far things begin to move in larger steps; then small props and the shadows of single houses */
const CUTS = [{}, { half: 1, pre: 0.6 }, { half: 1, pre: 0.4, sim: 0.4, px: 2.5 }, { half: 1, pre: 0.3, sim: 0.25, px: 4, shadow: 'near' }], SHN = { all: 0, near: 1, off: 2 };
const levelState = (lad, L) => { const s = {}; for (let i = 0; i <= L && i < lad.length; i++) Object.assign(s, lad[i]); return s; };
// macrotask yield through a MessageChannel (setTimeout(0) is clamped to >= 4 ms once nested); falls back to setTimeout
const yieldTask = (() => { let ch = null; const q = []; return () => new Promise((res) => { if (typeof MessageChannel === 'undefined') { setTimeout(res, 0); return; } if (!ch) { ch = new MessageChannel(); ch.port1.onmessage = () => { const f = q.shift(); if (f) f(); }; } q.push(res); ch.port2.postMessage(0); }); })();
const roman = ['', 'I', 'II', 'III'];

// ---- CITY ---- frees the GPU resources of one scene node (geometry, instance buffers, skeleton bone texture, material + uniform textures, material); used by Game.teardown and Game.resetSession
function freeNode(o) {
  if (o.geometry) o.geometry.dispose(); if (o.isInstancedMesh) o.dispose(); if (o.isSkinnedMesh && o.skeleton) o.skeleton.dispose();
  if (o.material) { const ms = Array.isArray(o.material) ? o.material : [o.material]; for (const m of ms) { for (const k in m) { const v = m[k]; if (v && v.isTexture) v.dispose(); } if (m.uniforms) for (const k in m.uniforms) { const v = m.uniforms[k].value; if (v && v.isTexture) v.dispose(); } m.dispose(); } }
}
export class Game {
  constructor(canvas, audio, hud) {
    this.canvas = canvas; this.audio = audio; this.hud = hud; this.quality = 'medium'; this.pr = 1; this.prCap = 1; this.state = 'boot'; this.t = 0; this.paused = false;
    initKinds();
    // WebKit bug 276959: 'high-performance' makes iOS Safari pick a worse path; phones have one GPU anyway
    this.renderer = new THREE.WebGLRenderer({ canvas, antialias: false, powerPreference: isTouchDevice() ? 'default' : 'high-performance', stencil: false });
    this.renderer.shadowMap.enabled = true; this.renderer.shadowMap.type = THREE.PCFSoftShadowMap; this.renderer.toneMapping = THREE.ACESFilmicToneMapping;
    this.camera = new THREE.PerspectiveCamera(62, 1, 0.3, 40000); this.scene = new THREE.Scene();
    this.keys = {}; this.mouse = { dx: 0, dy: 0, locked: false, down: 0, drag: false, moved: 0 };
    this.camYaw = 0; this.camPitch = 0.42; this.camDist = 10; this.camTarget = new THREE.Vector3(); this.camPos = new THREE.Vector3(); this.camLook = new THREE.Vector3(); this.camBlend = 0; this.zoom = 1; this.lastMouseT = 0;
    this.monsters = []; this.cfg = null; this.player = null; this.fpsAvg = 60; this.frameN = 0; this.eatenMass = 0; this.feedAgg = new Map(); this.feedT = 0;
    this.attract = false; this.fade = 1; this.fadeTarget = 1; this.projectiles = []; this.swallowAnims = []; this.milList = []; this.milT = 3;
    this.stats = { bldgs: 0, items: 0, collapses: 0, kills: 0 };
    this.world = null; this.city = null; this.ents = null; this.fx = null; this.destroy = null; this.testHooks();
    this.tier = 0; this.tierDef = TIERS[0]; this.zoomK = 1; this.scale = new TierRuntime(this); this.cine = new Cine(this); this.endings = new Endings(this); registerActions(this.cine, this.endings); this.sessionId = 0; this.combo = new Combo(this); /* FRENZY */ /* ---- CINE ---- */ // ---- SCALE ---- ascension state: g.tier (public), g.tierDef, g.scale (TierRuntime)
    watchShaders(this.renderer); this.initPerf(); this.setupComposer(); this.bindInput(); this.setupGovernor(); this.applySize(); this.bindPerfEvents();
    this.lastTs = 0; this.raf = (ts) => this.frame(ts); requestAnimationFrame(this.raf);
  }
  testHooks() { window.__dm = this; }

  // ------------------------------------------------------------------
  // Switch the quality tier (also at runtime): rebuilds the composer + governor, applies every runtime-switchable setting immediately.
  // Structural settings (atlas size, water grid, terrain LOD index sets) belong to the built world: key() includes them, so the next build() rebuilds.
  /** the graphics level. While a world is up (a match, the title's world) it is NOT changed: another shadow type, other passes and other material variants make the graphics card build dozens of programs in one frame and
   *  the rest whenever they come into view; on Direct3D that took seconds and ended in a crash. Only what needs no new program follows at once (resolution, glow and ambient shadow off when going down); the level itself is
   *  taken by the next build(), after the old world has been freed. Returns true when it has taken effect */
  setQuality(q) {
    if (!QUALITY[q]) q = 'medium';
    if (this.world) { this.nextQ = q === this.quality ? null : q; this.applySize(); this.applyLevelState(); return !this.nextQ; }
    this.nextQ = null;
    this.quality = q; const Q = (this.Q = netShape(this.cfg, qcfg(q)));
    this.setupComposer(); this.setupGovernor(); this.applySize(); this.applyQuality();
    if (this.world && this.world.sun) { this.world.sun.shadow.mapSize.set(Q.shadow, Q.shadow); if (this.world.sun.shadow.map) { this.world.sun.shadow.map.dispose(); this.world.sun.shadow.map = null; } }
  }
  setAO(on) { this.aoForce = on === undefined ? undefined : !!on; this.setupComposer(); this.applySize(); this.applyLevelState(); }   // ---- AO ---- QA / settings hook: true / false forces it, undefined goes back to the tier + ?ao= rule
  setupComposer() {
    const Q = this.Q || (this.Q = qcfg(this.quality)); const r = this.renderer;
    r.shadowMap.type = Q.ultra ? THREE.PCFShadowMap : THREE.PCFSoftShadowMap;   /* ULTRA: the sign by which every program knows its level (js/ultra_glsl.js); before the passes compile theirs */
    if (this.composer) { for (const p of this.composer.passes) if (p.dispose) p.dispose(); this.composer.renderTarget1.dispose(); this.composer.renderTarget2.dispose(); }   // passes too: every setQuality used to leak the bloom chain (11 textures)
    const rt = new THREE.WebGLRenderTarget(4, 4, { type: THREE.HalfFloatType, samples: Q.msaa });
    this.composer = new EffectComposer(r, rt); this.renderPass = new RenderPass(this.scene, this.camera); this.composer.addPass(this.renderPass);
    // ---- AO ---- depth-only SSAO between the scene and the bloom (needs depth textures on both composer buffers); null = off (low / mobile tier, ?ao=0, or it failed)
    this.ultra = null; let ul = null; if (Q.ultra && !(this.aoForce === false)) { ul = createUltra(this, this.composer, this.camera, () => { this.ao = null; if (this.ultra) { this.ultra.enabled = false; UL.K.value.x = 0; } }); }   /* ULTRA */
    this.ao = null; if (ul) { this.ao = ul.ao; this.composer.addPass(this.ao); } else if (this.aoForce !== undefined ? this.aoForce : aoWanted(Q)) { this.ao = createAO(this.composer, this.camera, () => { this.ao = null; }); if (this.ao) this.composer.addPass(this.ao); }
    this.smokePass = null; if (this.ao) { try { this.smokePass = new SmokePass(this); this.composer.addPass(this.smokePass); } catch (e) { console.warn('smoke pass', e); this.smokePass = null; } }   /* SMOKE: puffs and flames, sorted, soft against the depth of the frame */
    if (ul) { this.ultra = ul.ul; this.composer.addPass(this.ultra); }   /* ULTRA: after everything that belongs to the scene, before the glow */
    this.bloom = null;
    if (Q.bloom) {
      this.bloom = new UnrealBloomPass(new THREE.Vector2(256, 256), 0.25, 0.6, 0.95);
      if (Q.bloomHalf) { const sz = this.bloom.setSize.bind(this.bloom); this.bloom.setSize = (w, h) => sz(Math.max(2, w >> 1), Math.max(2, h >> 1)); }   // bloom chain at half the usual size
      if (this.ao && !ul) { const ao = this.ao; Object.defineProperty(this.bloom, 'sourceFromWrite', { get: () => ao.enabled && ao.didSwap }); }   // ---- AO ---- bloom extracts from the AO-free scene (AO dims the ambient light only, not the glow)
      { const hp = this.bloom.materialHighPassFilter, src = hp.fragmentShader, A = 'vec4 texel = texture2D( tDiffuse, vUv );';   /* ---- FLICKER ---- the bloom chain blurs one bad pixel into a black block: clean what it reads */
        if (src.includes(A)) { hp.fragmentShader = src.replace(A, A + ' if (any(isnan(texel)) || any(isinf(texel))) texel = vec4(0.); texel = clamp(texel, vec4(0.), vec4(64.));'); hp.needsUpdate = true; } }
      this.composer.addPass(this.bloom);
    }
    this.grade = new ShaderPass(Q.fpsCap || this.quality === 'low' ? GRADE : { ...GRADE, defines: Q.ultra ? { DM_SHARP: 1, DM_DAY: 1 } : { DM_SHARP: 1 } }); if (Q.ultra) { const U = this.grade.uniforms; U.tEye = UEYE.tex; U.uEye = UEYE.k; } this.composer.addPass(this.grade); this.composer.addPass(new OutputPass());
  }
  // resize() is debounced (150 ms: iOS fires several transient resize events per orientation change); applySize() is the immediate version
  resize() { clearTimeout(this._rsT); this._rsT = setTimeout(() => this.applySize(), 150); }
  applySize() {
    clearTimeout(this._rsT); const Q = this.nextQ ? { pr: qcfg(this.nextQ).pr, prBudget: qcfg(this.nextQ).prBudget } : this.Q /* the resolution of the level that waits (setQuality) */, w = window.innerWidth, h = window.innerHeight; this.W = w; this.H = h;
    let base = Math.min(window.devicePixelRatio || 1, Q.pr); if (Q.prBudget) base = Math.min(base, Math.sqrt(Q.prBudget / Math.max(1, w * h)));   // phone: ~450 k pixels whatever the screen
    this.prCap = base; const pr = Math.max(Math.min(base, 0.5), base * (this.prFactor || 1)); this.pr = pr;
    this.renderer.setPixelRatio(pr); this.renderer.setSize(w, h, false); this.composer.setPixelRatio(pr); this.composer.setSize(w, h);
    this.camera.aspect = w / h; this.camera.updateProjectionMatrix(); if (this.fx) this.fx.setScale(h * pr, (this.fovSet || 62) + (this.fovBonus || 0));
    if (this.governor) this.governor.reset();
  }

  // ------------------------------------------------------------------
  // input
  // ------------------------------------------------------------------
  bindInput() {
    this.lookK = this.lookK || 1; this.lookY = this.lookY || 1;   /* the look speed and direction settings (js/main.js): mouse and right stick */
    this.pad = new Pad(this);
    const gameKeys = new Set(['KeyW', 'KeyA', 'KeyS', 'KeyD', 'KeyQ', 'KeyE', 'KeyF', 'Space', 'ShiftLeft', 'ShiftRight', 'ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown', 'KeyJ', 'KeyC']);
    window.addEventListener('keydown', (e) => {
      if (e.target && (e.target.tagName === 'INPUT' || e.target.tagName === 'SELECT')) return;
      if (this.state === 'play' && gameKeys.has(e.code)) e.preventDefault();
      if (e.repeat) return; this.keys[e.code] = true;
      if (this.state === 'play' && !this.paused && this.player && this.player.alive && !(this.cine && this.cine.active) /* ---- CINE ---- */) {
        const p = this.player;
        if (e.code === 'KeyQ') p.cast('roar'); else if (e.code === 'KeyE') p.cast('whirl'); else if (e.code === 'Space') p.cast('stomp'); else if (e.code === 'ShiftLeft' || e.code === 'ShiftRight') p.cast('dash'); else if (e.code === 'KeyJ') p.in.bite = true;
      }
      if ((e.code === 'Escape' || e.code === 'KeyP') && (this.state === 'play')) this.setPaused(!this.paused);
      if (e.code === 'KeyM') { this.audio.setMuted(!this.audio.muted); this.hud.setMuted && this.hud.setMuted(this.audio.muted); }
    });
    window.addEventListener('keyup', (e) => { this.keys[e.code] = false; });
    // touch devices: window blur must NOT pause (iOS fires it for notification banners / Control Centre); desktop behaviour unchanged
    window.addEventListener('blur', () => { this.keys = {}; this.mouse.down = 0; if (!this.touchMode && this.state === 'play' && !this.paused) this.setPaused(true); });
    // leaving the page (app switch, lock screen, tab hidden) always pauses, clears every held key/finger and stops the breath loop
    const away = () => { this.keys = {}; this.mouse.down = 0; if (this.touch) this.touch.clear(); this.audio.loop('breath', false); if (this.state === 'play' && !this.paused) this.setPaused(true); };
    document.addEventListener('visibilitychange', () => { if (document.hidden) away(); }); window.addEventListener('pagehide', away);
    const cv = this.canvas;
    document.addEventListener('pointerlockchange', () => { const was = this.mouse.locked; this.mouse.locked = document.pointerLockElement === cv; if (was /* a capture that never came about is not a release: the click that asked for it opened the pause menu */ && !this.mouse.locked && this.state === 'play' && !this.paused && !this.lockFail) this.setPaused(true); });
    document.addEventListener('pointerlockerror', () => { if (this._relock) { this._relock = false; return; } this.lockFail = true; this.mouse.locked = false; });
    cv.addEventListener('mousedown', (e) => {
      if (this.touchMode) return; // touch devices drive the game through js/touch.js pointer events
      if (this.state !== 'play' || (this.cine && this.cine.active) /* ---- CINE ---- */) return; this.mouse.down |= 1 << e.button; this.mouse.moved = 0; this.mouse.drag = false;
      if (this.paused) return; if (!this.mouse.locked && !this.lockFail) this.requestLock();
      if (this.mouse.locked && e.button === 0 && this.player) this.player.in.bite = true;
    });
    window.addEventListener('mouseup', (e) => {
      if (this.touchMode) return;
      this.mouse.down &= ~(1 << e.button); /* also in a menu: a button let go there stayed down in the next match */ if (this.state !== 'play') return;
      if (!this.mouse.locked && e.button === 0 && this.mouse.moved < 5 && !this.paused && this.player) this.player.in.bite = true;
    });
    window.addEventListener('mousemove', (e) => {
      if (this.touchMode) return;
      if (this.state !== 'play' && !this.attract) return;
      if (this.mouse.locked) { this.mouse.dx += e.movementX; this.mouse.dy += e.movementY; this.mouse.moved += Math.abs(e.movementX) + Math.abs(e.movementY); }
      else if (this.mouse.down && this.state === 'play') { this.mouse.dx += e.movementX; this.mouse.dy += e.movementY; this.mouse.moved += Math.abs(e.movementX) + Math.abs(e.movementY); }
    });
    cv.addEventListener('contextmenu', (e) => e.preventDefault());
    cv.addEventListener('wheel', (e) => { if (this.state === 'play') { this.zoom = clamp(this.zoom * Math.exp(e.deltaY * 0.001), 0.55, 2.2); e.preventDefault(); } }, { passive: false });
  }
  /** after a cut-scene: the mouse back without a click. A refusal changes nothing (the next click asks again) */
  relock() { if (this.touchMode || this.paused || document.pointerLockElement) return; this._relock = true; try { const p = this.canvas.requestPointerLock(); if (p && p.then) p.then(() => { this._relock = false; }, () => { this._relock = false; }); } catch (e) { this._relock = false; } }
  requestLock() { this._relock = false; if (this.touchMode) return; /* iOS Safari has no Pointer Lock API */ try { const p = this.canvas.requestPointerLock(); if (p && p.catch) p.catch(() => { this.lockFail = true; }); } catch (e) { this.lockFail = true; } }
  setPaused(p) {
    if (this.state !== 'play') return; if (p && this.cine && this.cine.active) return; /* ---- CINE ---- no pause menu over a cut-scene (Escape skips it) */ this.paused = p; this.hud.showPause(p); if (this.audio && this.audio.sfxLevel) this.audio.sfxLevel(p); if (p) { if (this.touch) this.touch.clear(); try { document.exitPointerLock(); } catch (e) {} this.audio.loop('breath', false); } else { this.lockFail = false; this.audio.resume(); }
  }

  // ------------------------------------------------------------------
  // session building
  // ------------------------------------------------------------------
  key(cfg) { const Q = this.Q; return [cfg.seed, cfg.mood, cfg.size, cfg.density, cfg.mode === 'duel' ? 'duel' : 'multi', (cfg.rivals || []).length, Q.atlas, Q.waterSeg, Q.terrainLod ? 1 : 0, Q.cityK, Q.sea, Q.ultra ? 1 : 0, cfg.startTier | 0 /* ---- SCALE ---- */].join('|'); }
  // ---- SCALE ---- public scale API: displayed (logical) height in metres of a monster with local radius R in the current tier; ascend() = QA hook
  dispH(R) { return dispHTier(R, this.tier); }
  ascend(force, opts) { return this.scale.ascend(force, opts); }
  // keepWorld: free the city, entities, fx and monsters but keep the (stateless) World objects (heights, terrain, water, sky, env map): a restart with the same world key skips ~half the build
  teardown(keepWorld) {
    const sc = this.scene, wg = keepWorld && this.world ? this.world.group : null;
    if (this.sealife) { this.sealife.dispose(); this.sealife = null; }   /* SEALIFE */
    const free = freeNode;   // ---- CITY ---- (body moved to the module-level freeNode: resetSession uses it too)
    nightOff(); siegeOff(); armyOff(); bounceOff(); lightOff(); if (this.ents) this.ents.disposeAll();
    if (wg) { for (const ch of sc.children.slice()) { if (ch === wg) continue; ch.traverse(free); sc.remove(ch); } }
    else {
      sc.traverse(free);
      if (this.world && this.world.envRT) this.world.envRT.dispose(); if (sc.environment) sc.environment = null;
      if (this.world && this.world.sun && this.world.sun.shadow.map) this.world.sun.shadow.map.dispose(); if (this.world && this.world.farSun && this.world.farSun.shadow.map) this.world.farSun.shadow.map.dispose();
    }
    for (const k of KIND_LIST) k.batch = null;
    if (this.nukes) { this.nukes.clear(); this.nukes = null; }
    this.scale.teardown(); // ---- SCALE ---- cancel a pregen, back to tier 0 (kind tables, size hooks, flash)
    if (!wg) { this.scene = new THREE.Scene(); this.renderPass.scene = this.scene; this.world = null; }
    this.city = this.ents = this.fx = this.destroy = null; this.monsters = []; this.player = null; this.projectiles = []; this.swallowAnims = []; this.milList = []; this.projMesh = null;
  }
  // Run a generator in time slices: ~12 ms of work, then yield to the event loop (MessageChannel: no 4 ms timer clamp) so input, the progress bar and rAF keep running.
  async runSliced(gen, tick) {
    const bs = this.buildStats; let t0 = performance.now(), r;
    for (;;) {
      const s0 = performance.now(); r = gen.next(); const e1 = performance.now(), sd = e1 - s0; if (bs && sd > bs.maxStep) { bs.maxStep = sd; bs.maxStepAt = this._stage; }
      if (r.done) return r.value;
      if (e1 - t0 >= 12) { if (bs) { bs.slices++; if (e1 - t0 > bs.maxChunk) { bs.maxChunk = e1 - t0; bs.maxChunkAt = this._stage; } } tick && tick(); await yieldTask(); t0 = performance.now(); }
    }
  }
  // build the models of the player + rivals ahead of resetSession (Monster's constructor then gets them from monsterModel's prime cache); same seed formula as monster.js
  async primeMonsters(cfg, tick) {
    const gst = cfg.net && cfg.net.role === 'guest', list = [...(cfg.mode === 'survival' ? [] : [[cfg.hero || 'deepmaw', gst ? 1 : 0]]), ...(cfg.rivals || []).map((rv, i) => [rv.pal, gst && cfg.mode !== 'survival' ? 0 : i + 1])];   /* co-op Survival: the CPU monsters keep their ids on both PCs */
    for (let i = 0; i < list.length; i++) { const [pal, id] = list[i]; await this.runSliced(primeMonsterGen(pal, (this.seed | 0) + id * 7 + 1), () => tick && tick((i + 0.5) / list.length)); }
  }
  // compile every shader program behind the loading screen instead of in the first rendered frame
  async warmup() {
    try {
      Story.prewarm(this); prewarmEvac(this); this.ensureProjMesh(); { const T = this.ents && this.ents.traffic; if (T && T.game) T.ensureViz(); }   /* STORY:cosmic a chapter's own shader programs (cosmic hides, scene fx), and the projectile mesh the first step would make, are compiled with the rest, not in the first frame */
      if (this.renderer.compileAsync && this.world) { const t0 = performance.now(), rt = this.composer && this.composer.readBuffer; if (rt) this.renderer.setRenderTarget(rt); this.scene.traverse((o) => { if (o.userData.ownScene) this.renderer.compile(o, this.camera, o.userData.ownScene); }); let wg = null; try { wg = this.nukes && this.nukes.warmGroup ? this.nukes.warmGroup() : null; if (wg) this.scene.add(wg); } catch (e) { wg = null; } let wf = null; try { wf = warmFlash(); this.scene.add(wf); } catch (e) { wf = null; } let wu = null; try { wu = warmUnder(); this.scene.add(wu); } catch (e) { wu = null; } let wb = null; try { wb = warmBeam(); this.scene.add(wb); } catch (e) { wb = null; } let ww = null; try { ww = warmWater(); this.scene.add(ww); } catch (e) { ww = null; } let wj = null; try { wj = warmHull(); this.scene.add(wj); } catch (e) { wj = null; } /* FERROX's swim hull and thruster pods */ /* the sea spray's shader */ /* the victory beam's shader */ /* SWIM: the deep look's materials (kept, never disposed) */ try { await Promise.race([this.renderer.compileAsync(this.scene, this.camera), new Promise((r) => setTimeout(r, 8000))]); { const pd = warmPlantDepth(), fog = this.scene.fog; if (pd) { this.scene.fog = null; try { this.renderer.compile(pd, this.camera, this.scene); } finally { this.scene.fog = fog; } pd.geometry.dispose(); } }   /* the shadow pass knows no fog: the plants' shadow as it is really drawn */ } finally { if (rt) this.renderer.setRenderTarget(null); if (wf) this.scene.remove(wf); if (wu) this.scene.remove(wu); if (wb) this.scene.remove(wb); if (ww) this.scene.remove(ww); if (wj) this.scene.remove(wj); if (wg) { this.scene.remove(wg); this.nukes._warm = wg; /* kept, not disposed: disposing would release the compiled programs again */ } } { const up = (t) => { if (t && t.isTexture && t.image) this.renderer.initTexture(t); }, A = this.atlas; if (A && !this.tier && !this.cfg.attract) for (const k of ['map', 'emissive', 'orm', 'normal']) up(A[k]); if (wj && this.monsters.some((m) => m.palKey === 'ferrox')) wj.traverse((o) => { if (o.material) for (const k of ['map', 'roughnessMap', 'metalnessMap', 'normalMap', 'emissiveMap']) up(o.material[k]); }); }   /* SPEED: the city's and the hull's pictures (49 and 12 MB) used to go to the card in the frame that first showed them; the sea hides the city at the start */ for (const p of this.renderer.info.programs) { p.getUniforms(); p.getAttributes(); } /* SPEED: three.js reads a program back at its first draw (up to 35 ms each here): now, not in play */ if (this.buildStats) this.buildStats.compile = performance.now() - t0; }   // programs are compiled for the composer's render target (no tone mapping, linear output), the state the scene is really drawn in
    } catch (e) { console.warn('compileAsync failed', e); }
  }
  async build(cfg, progress = () => {}) {
    { const OLD = { magmaw: 'gormaul', voidjaw: 'skritch', bonewraith: 'ferrox' }; if (cfg) { if (cfg.hero && !PALETTES[cfg.hero]) cfg.hero = 'deepmaw'; for (const r of cfg.rivals || []) if (!PALETTES[r.pal]) r.pal = OLD[r.pal] || 'gormaul'; } }   /* saved menus may still name a retired species */
    // The work is sliced into <= ~12 ms chunks (runSliced / the furnish loop) with a MessageChannel yield between them; this.buildStats records the chunk lengths.
    if (this.story) { try { this.story.remove(); } catch (e) { console.error('story', e); } this.story = null; }   /* STORY: end the old chapter (police officers, cruisers, panel) while its Entities still exist: a quit or restart mid-chapter used to dispose them later against the NEW world's Entities */
    weatherOff(this);   /* WEATHER: the last match's goes, and gives back what it changed */
    if (cfg.net || this.cfg && this.cfg.net) this.Q = netShape(cfg, qcfg(this.quality));   /* ONLINE */
    if (this.nextQ) { const q = this.nextQ; if (this.world) this.teardown(false); this.setQuality(q); }   /* the level chosen while the last world was up (setQuality): the old world is freed first */
    const Q = this.Q, yieldUI = () => yieldTask(), bs = (this.buildStats = { slices: 0, maxChunk: 0, maxChunkAt: '', maxStep: 0, maxStepAt: '', compile: 0, t0: performance.now() });
    const reuse = this.world && this.builtKey === this.key(cfg) && this.freshWorld;
    this.cfg = cfg; this.attract = false; this.state = 'loading'; this.fadeTarget = 1;
    this.scale.configure(cfg); // ---- SCALE ----
    if (!reuse && (cfg.startTier | 0) > 0) { await this.scale.buildStart(cfg, progress, yieldUI); } // ---- SCALE ---- ?tier=N: build that tier's world directly
    else if (!reuse) {
      const wkey = [cfg.seed, cfg.mood, cfg.size, cfg.attract ? 1 : 0, Q.waterSeg, Q.terrainLod ? 1 : 0, Q.cityK, Q.sea, Q.ultra ? 1 : 0].join('|'), keepW = !!this.world && this.worldKey === wkey;
      if (this.world) this.teardown(keepW);
      const rng = new RNG(cfg.seed * 7 + 1);
      this._stage = 'world'; progress(0.04, 'Shaping the island…'); await yieldUI();
      const a0 = rng.range(0, TAU); this.a0 = a0;
      if (!keepW) {
        const W = (this.world = new World(cfg.seed, { mood: cfg.mood, sizeMul: cfg.size, sunAz: cfg.attract ? a0 + 0.95 : undefined, defer: true, waterSeg: Q.waterSeg, terrainLod: Q.terrainLod, scale: Q.cityK, sea: Q.sea })); this.worldKey = wkey;
        await this.runSliced(W.buildHeightsGen(), () => progress(0.04 + 0.06 * (W.prog || 0), 'Shaping the island…'));
        await this.runSliced(W.buildGen(this.scene, this.renderer), () => progress(0.1 + 0.1 * (W.prog || 0), 'Shaping the island…'));
      }
      this.world.sun.shadow.mapSize.set(Q.shadow, Q.shadow);
      this._stage = 'city'; progress(0.2, 'Raising the city…'); await yieldUI();
      const nR = Math.max(1, (cfg.rivals || []).length); this.spawnAngles = []; for (let i = 0; i <= nR; i++) this.spawnAngles.push(a0 + (i * TAU) / (nR + 1));
      if (cfg.mode === 'duel') this.spawnAngles = [a0, a0 + Math.PI];
      this.city = new City(this.world, cfg.seed, { density: cfg.density, rich: this.quality !== 'medium' /* CITY LIFE: more people on the high levels (none on low: LO) */, spawnAngles: this.spawnAngles }); const C = this.city;
      await this.runSliced(C.generateGen(), () => progress(0.2 + 0.2 * (C.prog || 0), 'Raising the city…')); if (this.world.shore) this.world.shore.quays(C.supers); /* SHORE: no surf at the quays */
      this._stage = 'furnish'; progress(0.4, 'Furnishing every room…'); await yieldUI();
      this.fx = new FX(this.scene, Q); this.nukes = new Nukes(this); /* DESTROY-B4 */ this.fx.setScale(this.H * this.pr, 62 + (this.fovBonus || 0));
      this.grp = new THREE.Group(); this.scene.add(this.grp);
      this.atlas = makeAtlas({ scale: Q.atlas, aniso: Q.aniso, release: Q.atlas < 1, night: this.world.moodKey === 'night' /* ---- NIGHT ---- lit windows with a halo */ }); this.city.setShadowMode(Q.bldShadow === 'near' ? 'near' : 'all');
      if (this.scale.last > 0 && !cfg.attract) primeMini();   /* SPEED: the atlas of the next world's cities, painted here and not in one frame of play */
      this.city.attach(this.grp, this.atlas); this.city.setGlow(this.world.mood.glow, 0.55);
      const total = this.city.queue.length;
      while (this.city.queue.length) { const t0 = performance.now(); while (this.city.queue.length && performance.now() - t0 < 12) { const [b, s] = this.city.queue.pop(); this.city.buildNow(b, s); } const d = performance.now() - t0; if (d > bs.maxChunk) { bs.maxChunk = d; bs.maxChunkAt = 'furnish'; } bs.slices++; progress(0.4 + 0.35 * (1 - this.city.queue.length / total), 'Furnishing every room…'); await yieldUI(); }
      this._stage = 'ents'; progress(0.8, 'Populating the streets…'); await yieldUI();
      this.ents = new Entities(this.grp, this.world, this.city, this.fx); this.ents.game = this; this.ents.bindHooks(); /* ---- CARS ---- traffic reaches audio / hud / monsters through this */ this.ents.setView(Q.entCull, Q.entShadow);
      await this.runSliced(this.ents.setupGen(this.city.spawns), () => progress(0.8 + 0.08 * (this.ents.prog || 0), 'Populating the streets…'));
      this.destroy = new Destruction(this); try { nightSetup(this); siegeSetup(this); armySetup(this); await this.runSliced(bounceGen(this)); } catch (e) { console.error('night', e); }   /* ---- NIGHT ---- */
      this.builtKey = this.key(cfg); this.freshWorld = true;
      // progress denominator ignores far-offshore ships (never edible)
      let ship = 0; for (const k of KIND_LIST) if (k.batch && k.size > 60) for (const e of k.batch.list) ship += e.mass; this.progMass = Math.max(1, this.city.totalMass - ship);
      const mood = this.world.mood; this.renderer.toneMappingExposure = mood.exposure; if (this.bloom) { this.bloom.strength = mood.bloom; this.bloom.threshold = this.world.moodKey === 'night' ? 0.9 : 0.95;   /* lit windows glow, they do not flare */ }
      this.scene.add(this.camera);
    }
    this._stage = 'monsters'; progress(0.88, 'Waking the deep…'); await yieldUI();
    await this.primeMonsters(cfg, (f) => progress(0.88 + 0.05 * f, 'Waking the deep…'));
    this._stage = 'session'; progress(0.93, 'Waking the deep…'); await yieldUI();
    this.resetSession(cfg); clearPrimed();
    progress(0.94, 'Waking the deep…'); await prepKaiju(this);   /* KAIJU: each monster's GLB form, before the warm-up compile (the title screen's hero too) */
    this.applyQuality(); if (this.governor) this.governor.reset();
    this._stage = 'compile'; progress(0.96, 'Compiling shaders…'); await yieldUI();
    if (this.sealife) { this.sealife.dispose(); this.sealife = null; } if (!cfg.attract) { try { this.sealife = new SeaLife(this); } catch (e) { console.error('sealife', e); this.sealife = null; } }   /* SEALIFE: made before the warm-up so its shaders compile behind the loading screen */
    syncIndoor(this);   /* ---- HOUSE ---- compile the indoor-cut shader variant (person player) before the warm-up */
    if (!this.nukes && this.fx) this.nukes = new Nukes(this);   /* a game started in a later tier (?tier=N, story chapters with startTier) is built by scale.buildStart, which made no blast rig: its atomic blasts had no cloud at all */
    try { weatherSetup(this); } catch (e) { console.error('weather', e); }   /* WEATHER: before the warm-up, which compiles it */
    try { birdsSetup(this); } catch (e) { console.error('birds', e); }   /* gulls round a giant: before the warm-up, which compiles them */
    await this.warmup();
    bs.total = performance.now() - bs.t0; progress(1, 'Ready'); await new Promise((r) => setTimeout(r, 16));
  }
  /** SPEED: the first frames of a match (sea life, the depth of the sea, 20 to 70 MB of textures) while the loading screen is still up. After begin(); online only the pictures, the clock belongs to both */
  firstFrames(n = 3) { const s = performance.now(); try { for (let i = 0; i < n; i++) { if (!this.net) this.step(1 / 60); this.render(1 / 60); } } catch (e) { BB.error('first', e); } this.lastTs = performance.now(); if (this.buildStats) this.buildStats.first = performance.now() - s; }
  resetSession(cfg) { if (this.escape) { this.escape.dispose(); this.escape = null; } if (this.events) { this.events.dispose(); this.events = null; } if (cfg && cfg.story) preloadVoice(this, cfg.story); /* STORY:voice */
    if (this.swim) { this.swim.dispose(); this.swim = null; }   /* SWIM */
    // clear previous monsters
    for (const m of this.monsters) { this.scene.remove(m.model.group); m.model.group.traverse(freeNode); }   // ---- CITY ---- a same-world start (menu -> Start with the title settings) rebuilds the monsters and used to leave the old models on the GPU (renderer.info grew by ~74 geometries + 12 textures per start)
    if (this.coop) { try { this.coop.dispose(); } catch (e) { console.error(e); } } this.coop = null;   /* co-op: js/coop.js attaches after the build */
    this.monsters = []; this.outgrown = 0; this.eatenMass = 0; this.t = 0; this.stats = { bldgs: 0, items: 0, collapses: 0, kills: 0 }; this.timeLeft = cfg.timer > 0 ? cfg.timer : Infinity; this.elapsed = 0; this.ended = false; this.projectiles = []; this.swallowAnims = []; this.clash = null; /* a beam clash holds two monsters of the old match and its long pause */ this.sessionId = (this.sessionId || 0) + 1; this.endT = undefined; if (this.endings) this.endings.reset(this); /* ---- CINE ---- */ this.combo.reset(); /* FRENZY: per match */
    this.milT = 8; this.feedAgg.clear(); this.fade = 1; this.paused = false; if (this.audio.sfxReset) this.audio.sfxReset(); /* not through setPaused: the sound effects come back here */ this.lockFail = false;
    const W = this.world, mk = (i, pal, isP, diff, rv) => {
      const sR0 = cfg.startR ?? START_R, near = rv && cfg.mode === 'free' && cfg.truce === 0 && this.tier === 0 ? (i % 2 ? 1 : -1) * Math.ceil(i / 2) * Math.max(60, 1.08 * gapOf(this, sR0, sR0 * Math.max(1, +rv.size || 1))) /* near, not beside: one could rise 21 m from a small hero */ / W.coastR(this.spawnAngles[0]) : rv && (cfg.mode === 'duel' || cfg.mode === 'free') && cfg.apart > 0 && this.tier === 0 ? (cfg.mode === 'free' && !(i % 2) ? -1 : 1) * Math.ceil(i / 2) * Math.max(cfg.apart, 16 * sR0) /* a colossus needs more room */ / W.coastR(this.spawnAngles[0]) /* DUEL: along the same shore, not 1.6 km away */ : 0;   /* FREE PLAY, monsters can fight 'Right away': the rivals rise next to the hero, not on the far shores (1.7 km) */
      const ang = near ? this.spawnAngles[0] + near : this.spawnAngles[i], r = W.coastR(ang) - 2.5 + (cfg.mode === 'free' && cfg.truce === 0 && this.tier === 0 ? Math.min(62.5 * Math.pow(skR(sR0), 1.5), 0.6 * sR0) /* 'Right away': everybody rises in the shallows, where rivals fight with footwork (js/duel.js); from 60 m out they swam for part of the first fight (R 8: 8-9 s of the first 40, now 0-2.5) */ : 62.5 * Math.pow(skR(sR0), 1.5)) /* ---- SMALL START ---- a hatchling wades ashore from ~2.6 m out (knee-deep), a person-sized monster from 60 m as before */; let x = Math.cos(ang) * r, z = Math.sin(ang) * r, yaw = Math.atan2(-x + this.city.center.x, -z + this.city.center.z), sR = sR0;
      if (this.tier > 0) { const t = this.scale.startSpot(i, !isP, diff); x = t.x; z = t.z; yaw = t.yaw; sR = t.R; } // ---- SCALE ---- a ?tier=N session starts at that tier's spawn / start size
      if (rv && this.tier === 0) sR = Math.max(0.04, sR * clamp(+rv.size || 1, 0.25, 4));   // Free Play: the rival's own starting size (x the hero's)
      const m = new Monster(this, { id: i, pal, player: isP, x, z, yaw, startR: sR, intro: isP ? 3.4 : 3.4 + i * 0.4 });
      if (!isP) { m.brain = new Brain(m, this, diff); if (rv) { m.growth *= clamp(+rv.growth || 1, 0.1, 8) * clamp(+cfg.aiGrowth || 1, 0.1, 8); m.speedMul *= clamp(+rv.speed || 1, 0.3, 2); } } this.monsters.push(m); return m;
    };
    const guest = cfg.net && cfg.net.role === 'guest'; /* online guest: own monster = id 1 (second spawn), the host's = id 0, as on the host's PC */
    if (cfg.mode === 'survival') { const sp = survivorSpawn(this), cg = !!(cfg.coop && guest); this.player = makeHuman(new Monster(this, { id: cg ? TEAM_ID : 0, pal: 'deepmaw', player: true, x: sp.x, z: sp.z, yaw: Math.random() * 6.283, startR: HUMAN_R, intro: 0, model: humanModel(cfg.look) }), cfg); this.monsters.push(this.player);
      if (cfg.coop) this.monsters.push(teamMate(new Monster(this, { id: cg ? 0 : TEAM_ID, pal: 'deepmaw', player: false, x: sp.x + 1.3, z: sp.z + 0.9, yaw: this.player.yaw, startR: HUMAN_R, intro: 0, model: humanModel(cfg.mateLook || 'jacket') }), cfg)); }   /* co-op: the friend's survivor (host = id 0, guest = TEAM_ID on both PCs); js/coop.js moves it from the other PC's reports */   /* SURVIVAL: you are a person (survivor.js) */
    else this.player = mk(guest ? 1 : 0, cfg.hero || 'deepmaw', true);
    (cfg.rivals || []).forEach((rv, i) => mk(guest && cfg.mode !== 'survival' ? 0 : i + 1, rv.pal, false, rv.diff, rv));
    this.player.spawnAng = this.spawnAngles[this.player.id]; if (this.tier > 0) this.scale.afterStart(this.monsters); // ---- SCALE ----
    if (cfg.carry) Story.applyCarry(this);   /* STORY: the size and abilities the hero brings from the last chapter */
    this.camYaw = this.player.yaw; this.camPitch = 0.34; this.zoom = 1; meleeCamReset(); this.camSmooth = 0; this.camCur = null; this.lastTier = 0; this.hud.reset && this.hud.reset(this);
    this.camPos.set(this.player.x, 6, this.player.z); this.camTarget.set(this.player.x, 2, this.player.z);
    this.milList.length = 0; this._milResp = 0;
  }
  // title-screen: a living world with the hero emerging in the distance
  async buildAttract(cfg, progress) {
    await this.build(cfg, progress); this.attract = true; this.state = 'attract'; this.attractT = 0; const p = this.player; p.intro = 0; p.y = Math.max(this.world.heightAt(p.x, p.z), SEA - 0.72 * p.R); p.model.group.visible = true; this.paused = false;
    // pre-size the hero so the title shot reads well
    p.mass = p.massTarget = p.mass * 900; p.R = massToR(p.mass); p.anim.t = 0; p.anim.R = p.R; p.model.form = formOfR(p.R); p.maxForm = p.model.form;
    for (const m of this.monsters) if (m !== p) m.model.group.visible = false;
  }
  // SOCIAL: feed the score the hero's stage (social.stage of R and tier) and the combat pressure; also called by begin() so a new game starts in ITS stage, never the previous game's
  pushScene() { const P = this.player; if (!P || !this.world) return; const sc = this._scene || (this._scene = { stage: 0, form: 0, tier: 0, danger: 0, mood: 'day' }), T = this.tier | 0; sc.stage = socialStage(P.R, T); sc.form = P.model.form | 0; sc.tier = T; sc.danger = dangerLevel(this); sc.mood = this.world.moodKey; this.audio.setScene(sc); }
  begin() { if (this.audio.prep) this.audio.prep(this); this.svBeats = this.cfg && this.cfg.mode === 'survival' ? new SvBeats(this) : null; if (this.escape) this.escape.dispose(); this.escape = this.cfg && this.cfg.mode === 'survival' ? new Escape(this) : null; /* js/escape.js */ if (this.events) this.events.dispose(); this.events = new Events(this); this.medals = new Medals(this); /* MODES */ if (this.story) this.story.remove(); this.story = this.cfg && this.cfg.story ? new Story(this) : null; /* STORY (js/story.js): started at the end of begin() */ if (this.hud && this.hud.modeLabel) this.hud.modeLabel(this); /* STORY: chapter title in the HUD mode label */ if (this.audio.menuMusic) this.audio.menuMusic(false); this._pvpWas = undefined; this.state = 'play'; this.freshWorld = false; this.audio.stopMusic(); this.pushScene(); this.audio.startMusic(); this.fadeTarget = 1; this.fade = 0; this.attract = false; this.hud.showHud(true); this.t0 = performance.now(); this.paused = false; this.hud.showPause(false); if (this.story) this.story.begin(); beginEntrances(this); /* ENTRANCE: after every start position is final */ if (this.swim) this.swim.dispose(); this.swim = new SwimSys(this); /* SWIM: after Story.begin (chapter 7 brings its own) */ }

  // ------------------------------------------------------------------
  // hooks used by monsters / destruction
  // ------------------------------------------------------------------
  sfx(name, x, z, vol = 1, R = 1, src = null) { if (this.state !== 'play' && !this.attract) return; this.audio.play(name, x, z, vol, R, src); }
  feedAdd(m, name, n = 1) { if (!m.isPlayer) return; this.feedAgg.set(name, (this.feedAgg.get(name) || 0) + n); if (name === 'Building chunk') this.hud.feel?.chunk(this, m); }
  onEat(m, e) { this.stats.items++; if (m.isPlayer) { this.combo.eat(m, e.chunk ? e.mass : m.lastGain); /* FRENZY: what the meal added to the hero (gain() leaves it in lastGain; a shed chunk is plain mass) */ this.feedAdd(m, e.k.name, 1); this.hud.feel?.pickup(this, m, e); if (this.story) this.story.onEat(e); /* STORY: chapter goals count what the hero swallows */ if (this.late && this.tier > 0) this.late.eat(e); /* LATE: goals of the later stages (js/tiers/late_play.js) */ } }
  onAbility(m, id, L) {
    if (!m.isPlayer) return; if (id === 'roar' && L === 1 && this.audio.stinger) this.audio.stinger('mus_breath'); const A = ABIL[id]; if (id === 'roar' && L === 1) { showNukeUnlock(this); this.hud.flashSlot && this.hud.flashSlot(id); this.audio.play('unlock', null, null, 1); this.fx.glow(m.x, m.y + m.R * 1.4, m.z, m.R * 7, 1.4, 0xd8ff3a); return; } this.hud.toast(A.name.toUpperCase() + (L > 1 ? ' ' + roman[L] : ''), L === 1 ? (A.key === 'PASSIVE' ? 'Ability unlocked — passive' : `Ability unlocked — press ${A.key}`) : 'Ability upgraded', 'ability'); this.hud.flashSlot && this.hud.flashSlot(id); this.audio.play('levelup', null, null, 1); this.fx.glow(m.x, m.y + m.R * 1.4, m.z, m.R * 4, 0.7, m.pal.glowHex);
  }
  onEvolve(m, f) {
    if (this.state !== 'play' || f <= (m.maxForm ?? -1)) return; m.maxForm = f; const nm = m.pal.forms[f] || '', big = m.R;
    this.fx.flash(m.x, m.y + big * 1.3, m.z, big * 5, 0xffffff); this.fx.glow(m.x, m.y + big * 1.4, m.z, big * 7, 1.2, m.pal.glowHex, 1);
    this.fx.ring(m.x, m.y + 0.4, m.z, big * 9, m.pal.glowHex, 1.3); this.fx.ring(m.x, m.y + 0.4, m.z, big * 5, 0xffffff, 0.9); this.fx.sparks(m.chest.x, m.chest.y, m.chest.z, Math.min(6, big * 0.5), 26, m.pal.glowHex);
    m.roarT = 1.4; this.sfx('roar', m.x, m.z, 1, big, m); this.sfx('unlock', m.x, m.z, 0.8, big);
    if (m.isPlayer) { this.fx.addShake(1.6); this.slowT = 1.1; this.audio.play('tier', null, null, 1); if (this.hud.feel) this.hud.feel.evolve(this, m, f, nm); else { this.hud.banner && this.hud.banner(`EVOLVED — ${nm.toUpperCase()}`); this.hud.toast('EVOLUTION', `${m.name} has become ${nm}`, 'ability'); } this.hud.setForm && this.hud.setForm(m); }
    else if (this.player) { const d = Math.hypot(this.player.x - m.x, this.player.z - m.z); if (d < 400 + 30 * big) this.hud.toast(`${m.name} EVOLVES`, nm, 'tier'); }
  }
  onTier(m, R) {
    if (this.tier > 0) return this.scale.onTier(m, R); // ---- SCALE ---- tier worlds list their own kinds
    if (!m.isPlayer) return; const lo = EAT_MAX * (m._prevR || START_R), hi = EAT_MAX * R; const names = new Map();
    for (const k of KIND_LIST) { if (!k.batch || !k.batch.list.length || k.furn || k.size < 0.9 || k.size > 60) continue; if (k.size > lo && k.size <= hi) names.set(k.name, Math.max(names.get(k.name) || 0, k.size)); }
    const L0 = R >= CELL_EAT_R ? Math.floor(Math.log2(EAT_MAX * (m._prevR || START_R) / CELL_SIZE) + 1) : -1, L1 = R >= CELL_EAT_R ? Math.floor(Math.log2(EAT_MAX * R / CELL_SIZE) + 1) : -1;
    const arr = [...names]; if (R >= CELL_EAT_R && (m._prevR || 0) < CELL_EAT_R) arr.push(['Buildings', 1e9]); else if (L1 > L0 && R >= CELL_EAT_R) arr.push(['Bigger building chunks', 1e9 - 1]);
    // [name, size] pairs: feel.js turns every tier into a cheap beat and shows the text only about every 3rd tier (merged); no feel layer = the old per-tier toast
    if (this.hud.feel) this.hud.feel.tier(this, m, R, arr); else if (arr.length) { this.hud.toast('YOU GROW', 'Now edible: ' + arr.slice(0, 4).map((x) => x[0]).join(', '), 'tier'); this.audio.play('tier', null, null, 1); }
    m._prevR = R;
  }
  onBuildingGone(b, m) { if (b.goneT) return; b.goneT = true; /* a tower that falls is reported when it breaks off and again when it lands: one building, one call */ this.stats.bldgs++; this.hud.feel?.bld(this, b, m); if (b.ny >= 14 && m && m.isPlayer) this.hud.toast('TOWER DEVOURED', `${b.ny} floors reduced to rubble`, 'tier'); }
  onCollapse(b, n) { siegeFall(this, b, n); this.stats.collapses++; if (n > 600 && this.player && Math.hypot(this.player.x - b.cx, this.player.z - b.cz) < 400) this.hud.banner && this.hud.banner('STRUCTURAL COLLAPSE'); }
  crush(e, m) { this.ents.remove(e); if (!e.chunk && !e.k.sea) this.eatenMass += e.mass;   /* sea life is not world progress */ { const sk = skR(m ? m.R : 1.1); if (e.size > 0.15 * sk) this.fx.dust(e.x, e.y, e.z, Math.max(0.6 * sk, e.size), 1); } }   // ---- SMALL START ---- dust minimum scales with a small monster
  // two atomic beams that cross: a knot of light grows where they meet, then an atomic explosion injures everything inside its radius (both monsters included)
  breathClash(dt) {
    const M = this.monsters, C = this.clash || (this.clash = { t: 0, cd: 0 }); C.cd = Math.max(0, C.cd - dt); let hit = false;
    if (C.cd <= 0) for (let i = 0; i < M.length && !hit; i++) { const a = M[i]; if (!a.alive || !a.breathOn || !a.beam) continue;
      for (let j = i + 1; j < M.length; j++) { const b = M[j]; if (!b.alive || !b.breathOn || !b.beam) continue; const A = a.beam, B = b.beam;
        // closest points of the two beam segments
        const rx = A.ox - B.ox, ry = A.oy - B.oy, rz = A.oz - B.oz, bb = A.dx * B.dx + A.dy * B.dy + A.dz * B.dz, c1 = A.dx * rx + A.dy * ry + A.dz * rz, f1 = B.dx * rx + B.dy * ry + B.dz * rz, den = 1 - bb * bb;
        let s = den > 1e-5 ? Math.min(A.len, Math.max(0, (bb * f1 - c1) / den)) : A.len * 0.5, t = Math.min(B.len, Math.max(0, bb * s + f1)); s = Math.min(A.len, Math.max(0, bb * t - c1));
        const px = A.ox + A.dx * s, py = A.oy + A.dy * s, pz = A.oz + A.dz * s, qx = B.ox + B.dx * t, qy = B.oy + B.dy * t, qz = B.oz + B.dz * t;
        if (Math.hypot(px - qx, py - qy, pz - qz) > A.w + B.w + 0.6) continue;
        hit = true; C.x = (px + qx) * 0.5; C.y = (py + qy) * 0.5; C.z = (pz + qz) * 0.5; C.a = a; C.b = b; break; } }
    if (!hit) { C.t = Math.max(0, C.t - dt * 2); return; }
    C.t += dt; const k = Math.min(1, C.t / 0.9), R = C.a.R + C.b.R;
    this.fx.glow(C.x, C.y, C.z, R * (0.9 + 2.6 * k), 0.12, 0xffffff, 2.6); this.fx.sparks(C.x, C.y, C.z, Math.min(5, R * 0.35), 3 + (4 * k | 0), 0xbfefff); if (k > 0.4) this.fx.shock(C.x, C.y, C.z, R * (1 + 2 * k), 0.25, 0xcfeeff, 0.35, 0.1);
    if (C.t >= 0.9) { C.t = 0; C.cd = 7; if (!(C.big <= this.elapsed && this.elapsed - C.big < 100) && (C.a.hp < 0.5 || C.b.hp < 0.5 || C.a.nukeT > 0 || C.b.nukeT > 0 || !(C.a.isPlayer || C.b.isPlayer || C.a.brain || C.b.brain))) { C.big = this.elapsed; this.atomic(C.x, C.y, C.z, R, C.a, C.b); } else beamBurst(this, C, R); }   /* FIGHT: the atomic clash is a rare thing, for the end of a fight; between two of them the knot of light bursts and throws both back */
  }
  /** an atomic explosion: two beams meeting (a, b = the two monsters) or a charged breath landing (o.nuke: a = the caster, who is spared) */
  atomic(x, y, z, R, a, b, o) {
    BB.mark((o && o.nuke ? 'charged-breath blast' : 'beam-clash blast') + ' R ' + Math.round(R) + (a && a.name ? ' by ' + a.name : ''));
    const nuke = !!(o && o.nuke), fx = this.fx, D = this.destroy, rad = 5.8 * R + 2, core = 0.36 * rad, srcR = a && a.R ? a.R : R / 1.5, gy = Math.max(this.ents.groundY(x, z), SEA), P = this.player;
    fx.flash(x, y, z, rad * 1.8, 0xffffff); fx.glow(x, gy + rad * 0.2, z, rad * 2.2, 0.8, 0xfff2d0, 2.6);   /* short: a sharp flash, then the fireball and the cloud are seen (js/nuke.js) */
    for (let i = 0; i < 3; i++) fx.shock(x, gy + 0.3, z, rad * (0.7 + 0.6 * i), 0.8 + 0.35 * i, i ? 0xffc890 : 0xffffff, 0.6 - 0.12 * i, 0.16);
    // the destruction (js/nuke.js): everything inside `core` is erased, things out to 1.3 rad are thrown back
    if (this.nukes) this.nukes.spawn(x, gy, z, rad, a, core); D.juice(3, x, z, a);
    const out = rad * 1.3; if (this.sealife && this.sealife.lev) this.sealife.lev.blast(a, x, y, z, out);   /* the hunters of the sea */
    for (const m of this.monsters) { if (!m.alive || m.intro > 0 || (nuke && m === a)) continue; let dx = m.x - x, dz = m.z - z, d = Math.hypot(dx, dz) || 0.01; if (d > out + m.R) continue;
      if (nuke && atomicKill(this, m, a, d, core)) continue;   /* STORY:atomic a charged breath on a DOWNED kaiju melts it down (cfg.atomicKill only: js/atomic_kill.js) */
      if (d < 0.3 * m.R) { const ax = a ? m.x - a.x : 1, az = a ? m.z - a.z : 0, al = Math.hypot(ax, az) || 1; dx = ax / al * d; dz = az / al * d; if (!a || al < 0.01) { dx = d; dz = 0; } }   /* dead-centre hit: push away from the caster */
      /* SIZE BALANCE: s = victim size / caster size. eff 1 for an equal, up to 2.2 for a small fry, down to ~0.15 for a titan that shrugs it off */
      const s = m.R / Math.max(0.01, srcR), eff = clamp(1.5 / (0.5 + s), 0.12, 2.2), fall = Math.max(0.12, 1 - d / out);
      const kb = (8 + 1.6 * rad) * fall * clamp(1.3 / (0.3 + s), 0.2, 3) * (nuke ? 1 : 0.6); m.kx += dx / d * kb; m.kz += dz / d * kb; m.hit = Math.max(m.hit, 0.8);   /* blowback: a same-size rival at the core flies ~3 body lengths, a small one much further */
      if (d > rad + m.R) { m.stunFor(0.5 * Math.min(1.5, eff)); continue; } const f = d < core ? 1 : 1 - 0.6 * Math.min(1, (d - core) / (rad - core));
      if (m.breathOn) { m.breathOn = false; this.sndBeam(m, false); } m.heat = 0; m.heatLock = 2.5;
      const direct = nuke && d < core, lossF = nukeLoss(direct, nuke, f, eff), hpF = Math.min(0.95, (nuke ? 0.45 : 0.28) * f * eff);   /* share of the victim's mass blown off / health lost */
      const got = m.hurt(null, lossF * m.mass, nuke ? 'nuke' : 'blast', dx, dz, hpF); m.stunFor((nuke ? 2.2 : 1.3) * Math.min(1.6, Math.max(0.35, eff))); if (direct) directHit(this, m, a, got, eff);
      if (nuke && got > 1e-6 && m.isPlayer && this.hud.toast) this.hud.toast('BLOWN APART', `The blast tore off ${Math.round(100 * got / Math.max(1e-9, m.mass + got))}% of your bulk`, 'swallow');
      if (nuke && got > 1e-6 && a && a.isPlayer && m !== a && this.hud.toast && lossF > 0.2) this.hud.toast('DIRECT HIT', `${m.name} lost ${Math.round(100 * lossF)}% of its bulk`, 'tier'); }
    if (this.state === 'play' || this.attract) { if (!this.audio.nukeBoom || !this.audio.nukeBoom(x, z, rad)) { this.audio.play('explode', x, z, 1, rad * 0.5); this.audio.play('quake', x, z, 1, rad * 0.4); } }
    if (P) { const d = Math.hypot(P.x - x, P.z - z); if (d < rad * 5) { fx.addShake(2 * (1 - d / (rad * 5))); this.slowT = 0.7; if (!nuke && this.hud.toast) this.hud.toast('ATOMIC CLASH', 'Two beams met — everything nearby is caught in the blast', 'tier'); } }
  }
  // ---- sound routing for the two breaths (audio.js): nothing plays outside a running game ----
  sndOk() { return this.state === 'play' || !!this.attract; }
  sndBeam(m, on) { const A = this.audio; if (A.beamSnd && (!on || this.sndOk())) A.beamSnd(m, on, m.x, m.z); }
  sndCharge(m, on, dur) { const A = this.audio; if (A.nukeCharge && (!on || this.sndOk())) A.nukeCharge(m, on, m.x, m.z, dur); }
  /** the breath is about to fire: everything goes silent (only when the player would hear it) */
  sndHush(m, pre) { const A = this.audio, P = this.player; if (!A.hush || !this.sndOk()) return; if (m === P || (P && Math.hypot(P.x - m.x, P.z - m.z) < 12 * m.R + 12 * P.R + 60)) A.hush(pre, 2.4); }
  sndLaser(m) { const A = this.audio; if (A.nukeLaser && this.sndOk()) A.nukeLaser(m.x, m.z); }
  blast(e, m) {
    if (armyDown(this, e, m)) return; /* FX: what flies goes down first */ const sz = e.size; if (!e.k.sea) this.eatenMass += e.mass; m.gain(e.mass * 0.4, e.cat, 1, e); this.stats.items++; if (m.isPlayer) this.feedAdd(m, e.k.name, 1);
    this.destroy.entBlast(e, m); // DESTROY-B4: fuel / vehicles / electrics explode (chain), plants burn
    const bk = skR(m.R); this.fx.flash(e.x, e.y + sz * 0.4, e.z, Math.max(2 * bk, sz), 0xffe0a0); this.fx.fire(e.x, e.y, e.z, Math.max(1 * bk, sz * 0.4), 3); this.fx.smoke(e.x, e.y + sz * 0.5, e.z, Math.max(1.5 * bk, sz * 0.6), 2); this.fx.sparks(e.x, e.y + sz * 0.4, e.z, Math.min(4, sz * 0.4), 6);   // ---- SMALL START ---- minimum blast sizes scale with a small monster
    if (sz > 2) this.fx.burstDebris(e.x, e.y + sz * 0.4, e.z, sz * 0.3, Math.min(8, 3 + sz), [e.tint && e.tint !== 0xffffff ? e.tint : 0x4a4a40, 0x26241f, 0x5a5146], 6); if (sz > 2.5) this.sfx('boom', e.x, e.z, clamp(sz / 10, 0.3, 1), 1);
    this.ents.remove(e);
  }
  swallow(a, o) {
    if (o.swallowed) return; if (this.net && this.net.guest && !this.net.allowSwallow) return; /* online guest: swallows come from the host's PC */ o.swallowed = true; o.alive = false; o.in.x = o.in.z = 0; if (o.human) o.deathMsg = `${a.name} swallowed you whole.`; this.stats.kills += a.isPlayer ? 1 : 0; a.kills++;
    a.massTarget += o.mass * 0.9; a.score += o.mass; if (a.isPlayer) this.combo.swallow(a, o); /* FRENZY */ this.swallowAnims.push(swallowAnim(this, a, o));   /* ---- EAT FX ---- clamp, lift, shake, gulp (eatfx.js) */
    this.fx.flash(a.mouthPos.x, a.mouthPos.y, a.mouthPos.z, a.R * 3, 0xffe8c0); this.fx.ring(a.x, a.y + 0.5, a.z, a.R * 5, a.pal.glowHex, 0.9); this.sfx('chomp', a.x, a.z, 1, a.R); if (o.palKey === 'gormaul') this.sfx('apedeath', o.x, o.z, 1, o.R); a.eatT = 1; /* ---- EAT FX ---- the swallow sound plays at the gulp and the roar after it (swallowTick) */
    if (a.isPlayer || o.isPlayer) { this.fx.addShake(1.3); this.hud.feel?.swallowed(this, a, o); }
    this.hud.toast(a.isPlayer ? `${o.name} ${a.palKey === 'ferrox' ? 'HARVESTED' : 'DEVOURED'}` : `${a.name} ${a.palKey === 'ferrox' ? 'HARVESTED' : 'DEVOURED'} ${o.isPlayer ? 'YOU' : o.name}`, a.isPlayer ? a.palKey === 'ferrox' ? 'Melted down in your furnace' : 'You swallowed your rival whole' : '', 'swallow');
  }
  killProjectilesNear(x, y, z, r) { for (let i = this.projectiles.length - 1; i >= 0; i--) { const p = this.projectiles[i]; if (Math.hypot(p.x - x, p.z - z) < r && Math.abs(p.y - y) < r) { this.explodeProjectile(p, false); this.projectiles.splice(i, 1); } } }
  projectilesNear(x, z, r) { for (const p of this.projectiles) if (Math.hypot(p.x - x, p.z - z) < r) return true; return false; }
  nearestMilitary(x, z, r, engagedOnly) { let best = null, bd = r; for (const e of this.milList) { if (!e.alive || e.abs || (engagedOnly && !(e.mr && e.mr.act))) continue; const d = Math.hypot(e.x - x, e.z - z); if (d < bd) { bd = d; best = e; } } return best; }

  // ------------------------------------------------------------------
  // military + projectiles
  // ------------------------------------------------------------------
  fire(type, from, target, shooter) {
    if (shooter && shooter.k && shooter.k.cat === 'military' && !(milAggro(target.R, this.tier | 0) > MIL_ON)) return; // SOCIAL: the military never shoots a monster it does not care about, whoever asks
    const spd = type === 'shell' ? 90 : 62; const tx = target.chest.x + target.vx * 0.3, ty = target.chest.y, tz = target.chest.z + target.vz * 0.3;
    let dx = tx - from.x, dy = ty - from.y, dz = tz - from.z; const d = Math.hypot(dx, dy, dz) || 1; dx /= d; dy /= d; dz /= d;
    this.projectiles.push({ type, x: from.x, y: from.y, z: from.z, vx: dx * spd, vy: dy * spd + (type === 'missile' ? 12 : 0), vz: dz * spd, target, life: 7, spd, shooter, trail: 0 });
    armyShot(this, type, from, dx, dy, dz, shooter); this.sfx(type, from.x, from.z, 0.8);
  }
  explodeProjectile(p, hitMon) {
    const big = p.type === 'missile'; shotHit(this, p, hitMon);
    this.sfx('boom', p.x, p.z, 0.8); if (!hitMon) this.destroy.breakSphere(p.x, p.y, p.z, big ? 4.5 : 3.2, null, 0, 120, 1e9);
  }
  updateProjectiles(dt) {
    const list = this.projectiles; const mesh = this.projMesh; const _m = this._pm || (this._pm = new THREE.Matrix4()), _q = this._pq || (this._pq = new THREE.Quaternion()), _p = this._pp || (this._pp = new THREE.Vector3()), _s = this._ps || (this._ps = new THREE.Vector3(1, 1, 1)), _up = new THREE.Vector3(0, 0, 1), _d = new THREE.Vector3();
    let n = 0;
    for (let i = list.length - 1; i >= 0; i--) {
      const p = list[i]; p.life -= dt;
      if (p.type === 'missile' && p.target && p.target.alive) { const tx = p.target.chest.x - p.x, ty = p.target.chest.y - p.y, tz = p.target.chest.z - p.z, d = Math.hypot(tx, ty, tz) || 1; const k = Math.min(1, 2.6 * dt); p.vx += (tx / d * p.spd - p.vx) * k; p.vy += (ty / d * p.spd - p.vy) * k; p.vz += (tz / d * p.spd - p.vz) * k; }
      p.x += p.vx * dt; p.y += p.vy * dt; p.z += p.vz * dt; p.trail -= dt; if (p.trail <= 0) shotTrail(this, p);
      let hit = false;
      for (const m of this.monsters) { if (!m.alive || m.intro > 0 || (p.shooter && p.shooter.isMonster)) continue; const dx = p.x - m.x, dz = p.z - m.z; const dh = Math.hypot(dx, dz); if (dh < 0.62 * m.R + 1 && p.y > m.y - 1 && p.y < m.y + 2.35 * m.R + 1) { m.hurt(null, (p.type === 'missile' ? 0.008 : 0.005) * m.mass + 0.3, 'shell', dx, dz, p.type === 'missile' ? CMB.missileHp : CMB.shellHp); m.stunFor(0.12);   /* ---- P1:combat ---- military fire costs health too */ hit = true; if (m.isPlayer) { this.fx.addShake(0.5); } break; } }
      if (!hit && p.y < this.ents.groundY(p.x, p.z) + 0.2) hit = 'ground';
      if (hit || p.life <= 0) { this.explodeProjectile(p, hit === true); list.splice(i, 1); continue; }
    }
    shotDraw(this, list); if (mesh) mesh.count = 0;
  }
  ensureProjMesh() {
    if (this.projMesh && this.projMesh.parent === this.scene) return; const g = new THREE.CylinderGeometry(0.18, 0.18, 2.4, 6); g.rotateX(Math.PI / 2);
    this.projMesh = new THREE.InstancedMesh(g, new THREE.MeshBasicMaterial({ color: new THREE.Color(3.0, 1.6, 0.6) }), 128); this.projMesh.count = 0; this.projMesh.frustumCulled = false; this.scene.add(this.projMesh);
  }
  updateMilitary(dt) {
    const cfg = this.cfg; if (!cfg.military || !this.player || this.attract || this.tier > 0) return; // ---- SCALE ---- (tier worlds have no road network: no ground military)
     this.milT -= dt; if (this.milT > 0) return; this.milT = 3.5;
    this.milList = this.milList.filter((e) => e.alive && !e.abs); const T = this.elapsed, tier = this.tier | 0, lv = this.monsters.filter((m) => m.alive);
    // SOCIAL gate: the force answers only to monsters with milAggro > MIL_ON (form 2+; from tier 1 on the hero is always hostile). Below that only jeeps patrol and nothing hostile exists.
    // Once a monster qualifies there is a visible response phase: tanks / SAMs spawn well outside the view and roll in along the roads, helis lift off the ground, jets arrive from far away; each unit fires only after its own delay (reactions.js).
    const hos = lv.filter((m) => milAggro(m.R, tier) > MIL_ON), R = Math.max(...lv.map((m) => m.R), 1), Rh = Math.max(...hos.map((m) => m.R), 0);
    if (hos.length && !this._milResp) { this._milResp = this.elapsed || 1e-3; this.milT = 0.6; }
    const burst = this._milResp && T - this._milResp < 14 ? 3 : 1;              // the first seconds of a response spawn several units per tick
    const count = (name) => this.milList.filter((e) => e.k.name === KINDS[name].name).length;
    const want = { jeep: Math.min(8, 2 + Math.floor(R * 0.4)), tank: hos.length ? Math.min(9, Math.floor(Rh / 2.2)) : 0, sam: Rh >= 6 ? Math.min(4, Math.floor(Rh / 6)) : 0, heli: Rh >= 5 ? Math.min(5, Math.floor(Rh / 5)) : 0, jet: Rh >= 10 ? Math.min(3, Math.floor(Rh / 12) + 1) : 0 };
    if (T < 18) want.jeep = Math.min(want.jeep, 1); const sg = siegeMode(this); let col = null; if (sg && Rh < SIEGE.gunship && want.heli) { want.heli = 0; want.tank++; }   /* SIEGE: the gunships are a step of their own; until then one more tank */
    const near = lv.length ? lv[(Math.random() * lv.length) | 0] : this.player, tgt = hos.length ? hos[(Math.random() * hos.length) | 0] : near, nodes = this.city.nodeList || [...this.city.roadNodes.values()];
    const pick = (c, lo, hi) => { for (let i = 0; i < 20; i++) { const n = nodes[(Math.random() * nodes.length) | 0]; if (!n) return null; const d = Math.hypot(n.x - c.x, n.z - c.z); if (d > lo && d < hi && n.adj && n.adj.length) return n; } return null; };
    for (const name of ['jeep', 'tank']) {
      const c = name === 'tank' ? tgt : near;
      for (let k = 0; k < (name === 'tank' ? burst : 1) && count(name) < want[name]; k++) {
        const n = name === 'tank' ? (sg && col) || (col = pick(c, 120 + c.R * 6, 320 + c.R * 14)) /* SIEGE: a column: they come up the same street, one behind the other */ : pick(c, 40 + c.R * 4, 280 + c.R * 12); if (!n) break; const nx = n.adj[name === 'tank' && sg ? 0 : (Math.random() * n.adj.length) | 0];
        const e = this.ents.add(name, n.x, PLAT + 0.04, n.z, { drive: { a: n, b: nx, t: name === 'tank' && sg ? 58 - 14 * k : 0, v: 0, lane: 1 }, yaw: Math.atan2(nx.x - n.x, nx.z - n.z) }); if (e) this.milList.push(e);
      }
    }
    if (count('sam') < want.sam) { const n = pick(tgt, 130 + tgt.R * 6, 340 + tgt.R * 12); if (n) { const e = this.ents.add('sam', n.x + 6, PLAT + 0.1, n.z + 6, { drive: { a: n, b: n.adj[0], t: 0, v: 0, lane: 1 } }); if (e) { e.parked = true; e.ai = 'tank'; this.milList.push(e); } } }
    for (let k = 0; k < burst && count('heli') < want.heli; k++) { // lift-off: spawn on the ground, far from the monster; the heli spools up and then climbs (reactions.js)
      const n = pick(tgt, 150 + tgt.R * 8, 420 + tgt.R * 14); let x, z; if (n) { x = n.x + 8; z = n.z + 8; } else { const a = Math.random() * TAU, d = 150 + tgt.R * 8; x = tgt.x + Math.cos(a) * d; z = tgt.z + Math.sin(a) * d; }
      const e = this.ents.add('heli', x, this.ents.groundY(x, z) + 0.3, z, {}); if (e) this.milList.push(e);
    }
    if (count('jet') < want.jet && Math.random() < 0.5) { const a = Math.random() * TAU, d = 900; const x = tgt.x + Math.cos(a) * d, z = tgt.z + Math.sin(a) * d; const e = this.ents.add('jet', x, (sg ? 46 + tgt.R * 3 : 70 + tgt.R * 4), z, { yaw: Math.atan2(tgt.x - x, tgt.z - z) }); if (e) { e.spd = 110; this.milList.push(e); } }
  }

  // ------------------------------------------------------------------
  // interiors (furniture + residents spawn lazily around small monsters)
  // ------------------------------------------------------------------
  updateInteriors(dt) {
    this.ents.tickFurn();   // ---- CITY ---- floors of freshly opened tower sections get furnished within a frame or two
    this.intT = (this.intT || 0) - dt; if (this.intT > 0) return; this.intT = 0.35; const ents = this.ents, city = this.city; let did = 0;
    { let mr = Infinity; for (const m of this.monsters) if (m.alive && m.R <= 40) mr = Math.min(mr, m.minSize * 1.2); ents.furnMinR = mr === Infinity ? 0 : mr; }   // ---- CITY ----
    // ---- CITY ---- a monster small enough to climb a tower's stairs (R < CELL_EAT_R) gets real floors around and above it: upper sections are otherwise an exterior-only shell (no slabs, no inner walls)
    for (const m of this.monsters) if (m.alive && m.R < CELL_EAT_R) for (const b of city.nearBuildings(m.x, m.z, 1, this._inList || (this._inList = []))) if (b.nShell > 0 && m.x > b.x0 && m.x < b.x1 && m.z > b.z0 && m.z < b.z1) { const f = Math.floor((m.y - b.baseY) / FH); if (f >= F_REAL - 3) b.openFloors(f - 1, f + 7); }
    for (const m of this.monsters) {
      if (!m.alive || m.R > 40) continue; if (did >= 1) break;
      const list = city.nearBuildings(m.x, m.z, 28 + m.R * 5, this._intList || (this._intList = []));   // ---- CITY ---- one activation per tick, the building NEAREST to the monster that still needs one (the nearest tower is the one being chewed); BASE3 compared against the un-clamped height, so a building shorter than the reach was re-picked forever and starved all others
      let best = null, bd = 1e18, bf = 0;
      for (const b of list) { const maxF = Math.min(b.ny, Math.ceil((m.y + 2.7 * m.R + 7 - b.baseY) / FH)); if (maxF > b.activeFloors && b.count > 0) { const dx = Math.max(b.x0 - m.x, 0, m.x - b.x1), dz = Math.max(b.z0 - m.z, 0, m.z - b.z1), d = dx * dx + dz * dz + 1e-3 * ((b.cx - m.x) ** 2 + (b.cz - m.z) ** 2); if (d < bd) { bd = d; best = b; bf = maxF; } } }   // d = distance to the footprint box (the building being touched comes first)
      if (best) { ents.activate(best, bf, m.minSize * 1.2); did++; }
    }
    for (const b of [...ents.activeB]) { let near = false; for (const m of this.monsters) { if (m.alive && Math.hypot(b.cx - m.x, b.cz - m.z) < 90 + 12 * m.R + b.rad) { near = true; break; } } if (!near || b.count <= 0) ents.deactivate(b); }
  }

  // ------------------------------------------------------------------
  // main loop
  // ------------------------------------------------------------------
  frame(ts) {
    requestAnimationFrame(this.raf);
    // display refresh probe: raw rAF deltas (before any frame-cap skip), first ~48 samples, 25th percentile
    const hp = this.hzProbe; if (hp && !hp.done && this.state !== 'loading') { if (hp.sample(ts - (this.lastRaf || ts))) this.onDisplayHz(hp.ms); } if (this.pad) this.pad.poll(Math.min(0.1, (ts - (this.lastRaf || ts)) / 1000)); this.lastRaf = ts;
    if (!this.world || this.ctxLost) { this.lastTs = ts; return; }
    if (this.state === 'loading') { this.lastTs = ts; return; }   // build() owns the main thread; the canvas is hidden behind the loader
    // while the display probe runs, draw only every 6th frame: raw rAF deltas equal the display refresh only on an idle main thread, otherwise a phone that needs 40 ms per frame is
    // taken for a 30 Hz display and the governor accepts ~25 fps (verifier finding). Safety valve: never skip for more than 240 rAFs (the probe rejects deltas > 120 ms).
    if (hp && !hp.done && (this._probeN = (this._probeN || 0) + 1) < 240 && this._probeN % 6 !== 1) return;
    if (this.capMs > 0 && ts - this.lastTs < this.capMs) return;  // frame cap: this rAF is skipped (lastTs untouched, so dt spans the skipped refreshes)
    const iv = Math.max(0, ts - this.lastTs); let dt = Math.min(0.05, iv / 1000 || 0.016); this.lastTs = ts;   // lastTs is reset with performance.now() in event handlers: the next rAF timestamp can be older
    this.frameN++; this.fpsAvg = lerp(this.fpsAvg, 1 / Math.max(dt, 0.001), 0.05);
    const c0 = performance.now(); let c1 = c0;
    try {
      if (this.net) this.slowT = 0;   /* ONLINE: no slow motion on one PC only */ if (this.slowT > 0) { this.slowT -= dt; dt *= 0.3 + 0.7 * Math.min(1, Math.max(0, 1 - this.slowT / 1.1)) ** 2; }
      try { if (this.state === 'play' && (!this.paused || this.net)) this.step(dt); /* online: the world keeps running behind the pause menu */ else if (this.state === 'attract') this.stepAttract(dt); else if (this.state === 'play' && this.paused) { this.updateCamera(0.0001, true); } }
      catch (e) { BB.error('step', e); if (!this._err) { this._err = true; console.error('frame error', e); } }   // a throwing step must not also freeze the picture: render below still runs
      c1 = performance.now(); this.render(dt);
    } catch (e) { BB.error('render', e); if (!this._err) { this._err = true; console.error('frame error', e); } }
    const c2 = performance.now(); BB.frame(iv, c1 - c0, c2 - c1);   /* the flight recorder: caught errors, stalls and a snapshot a second (js/blackbox.js) */
    this.perfFeed(ts, iv, c2 - c0); if (this.ultra) ultraTick(this, ts, iv);
  }
  // feed the governor with (rAF-to-rAF interval of rendered frames, JS ms spent in the frame); pause / menus / background are not load
  perfFeed(ts, iv, cpu) {
    const g = this.governor; if (!g || !g.enabled) return;
    const active = ((this.state === 'play' && !this.paused) || this.state === 'attract') && !document.hidden;
    if (!active) { this._govIdle = true; return; }
    if (this._govIdle) { this._govIdle = false; g.reset(); return; }
    g.frame(ts, iv, cpu);
    if (this._govSaveAt && performance.now() >= this._govSaveAt) this.saveGov();
  }
  liveMons() { return this.monsters.filter((m) => m.alive); }
  step(dt) {
    // ---- SCALE ---- ascension: the game clock slows during the cinematic, the runtime runs on real dt and (between steps, before anything caches world refs) may swap the tier
    const rdt = dt; if (this.scale.cin) dt *= this.scale.timeScale; this.scale.update(rdt);
    if (this.cine && this.cine.active) { this.cine.update(rdt); dt *= this.cine.timeScale; } // ---- CINE ---- the cut-scene clock runs on real time; the world runs at the scene's time scale (slow motion)
    dt *= meleeClock(this, rdt);   /* MELEE: hit-stop and slow motion of a big bite; 1 online, in cut-scenes and while ascending */
    this.t += dt; this.elapsed += dt; const P = this.player, mons = this.monsters;
    // input
    if (this.net) this.net.preStep(dt);
    if (P && P.alive && !P.brain && this.paused) { P.in.x = P.in.z = 0; P.in.breath = false; P.in.bite = false; }
    if (P && P.alive && !P.brain && !this.paused) {
      const k = this.keys; let fz = (k.KeyW ? 1 : 0) - (k.KeyS ? 1 : 0), fx = (k.KeyD ? 1 : 0) - (k.KeyA ? 1 : 0);
      if (this.touchMode && this.touch) { this.touch.update(dt); if (this.touch.active) { fz = this.touch.fz; fx = this.touch.fx; } }
      const ps = this.pad && this.pad.state(); if (ps && (ps.fx || ps.fz)) { fz = ps.fz; fx = ps.fx; } /* gamepad left stick (analogue) */ // analogue stick replaces WASD while a finger is on it
      const sy = Math.sin(this.camYaw), cy = Math.cos(this.camYaw); P.in.x = sy * fz - cy * fx; P.in.z = cy * fz + sy * fx; P.in.look = fx;   // camera right = (-cos yaw, 0, sin yaw): D / stick-right move to the screen's right (the old signs were mirrored)
      P.in.breath = !!(k.KeyF || (this.mouse.locked && (this.mouse.down & 2))); P.faceYaw = this.camYaw;   /* the beam, and the charged breath, aim where the camera looks */
      if (this.touchMode && this.touch && this.touch.breath) P.in.breath = true; // BREATH thumb button (hold)
      if (ps) { if (ps.breath) P.in.breath = true; if (ps.bite) P.in.bite = true; if (ps.rx || ps.ry) { this.camYaw -= ps.rx * Math.abs(ps.rx) * dt * 2.8 * this.lookK; this.camPitch = clamp(this.camPitch + ps.ry * Math.abs(ps.ry) * dt * 1.6 * this.lookK * this.lookY, this.pitchLo ?? 0.05, 1.35); this.lastMouseT = this.t; } }
      this.camYaw -= ((k.ArrowRight ? 1 : 0) - (k.ArrowLeft ? 1 : 0)) * dt * 1.9; this.camPitch = clamp(this.camPitch + ((k.ArrowUp ? 1 : 0) - (k.ArrowDown ? 1 : 0)) * dt * 1.2, this.pitchLo ?? 0.05, 1.35);
    }
    if (this.scale.cin && P) { P.in.x = P.in.z = 0; P.in.breath = false; P.in.bite = false; } // ---- SCALE ---- input is locked while ascending
    if (this.cine && this.cine.active) this.cine.input(P); // ---- CINE ---- input is locked during a cut-scene (the scene may steer the hero)
    if (this.mouse.dx || this.mouse.dy) { this.camYaw -= this.mouse.dx * 0.0032 * this.lookK; this.camPitch = clamp(this.camPitch + this.mouse.dy * 0.0028 * this.lookK * this.lookY, this.pitchLo ?? 0.05, 1.35); this.mouse.dx = this.mouse.dy = 0; this.lastMouseT = this.t; }
    if (this.swim) this.swim.tick(dt);   /* SWIM: swimmers, dive input, the view under the surface */
    // monsters
    for (const m of mons) { if (m.leftBehind) { if (m.brain && !m.isRemote) islandTick(m, this, dt); else { m.in.x = m.in.z = 0; m.in.look = 0; } } else if (m.brain) m.brain.update(dt); m.update(dt); } this.breathClash(dt); if (this.cfg.mode === 'survival') survivalAI(this, dt);   // a rival left behind idles on its toy island (it would otherwise walk off into the new tier's sea)
    meleeTick(this, dt); grabsTick(this, dt); bodyTick(this, dt);   /* MELEE: clinches: tether, tear and the exact contact, on the final poses */
    // swallow animations
    for (let i = this.swallowAnims.length - 1; i >= 0; i--) {
      if (swallowTick(this, this.swallowAnims[i], dt)) this.swallowAnims.splice(i, 1);   /* ---- EAT FX ---- */
    }
    tickMeltdowns(this, dt);   /* STORY:atomic */
    // world sim
    const live = this.liveMons(); let maxR = 1; for (const m of live) maxR = Math.max(maxR, m.R);
    tickTopples(this, dt); tickHazards(this, dt); this._chT = (this._chT || 0) - dt; if (this._chT <= 0) { this._chT = 1; tickChunks(this); }   // ---- P1:combat ---- knock-overs, creature attacks, stale shed chunks
    this.ents.update(dt, this.t, { game: this, monsters: live, maxR, fire: (type, from, target, shooter) => this.fire(type, from, target, shooter) });
    this.destroy.tick(dt); nightTick(this, dt); siegeTick(this, dt); armyTick(this, dt); this.ensureProjMesh(); this.updateProjectiles(dt); this.updateMilitary(dt); this.updateInteriors(dt);
    const f = (this.coop && this.coop.focus()) || (P && P.alive ? P : (live[0] || P));   /* co-op: a spectator follows the teammate */
    this.city.processBuildQueue(this.quality === 'low' ? 3 : 5, this.fx, f.x, f.z);
    this.destroy.afterBuild(); // DESTROY-B4: scorch tint on freshly rebuilt sections
    this.fx.update(dt, this.world, this.city, (x, z) => this.ents.groundY(x, z)); if (this.nukes) this.nukes.update(dt);
    (this.waterfx || (this.waterfx = new WaterFX(this))).update(dt); // ---- P1:water ----
    // feed flush
    this.feedT -= dt; if (this.feedT <= 0) { this.feedT = 0.8; let n = 0; for (const [k, v] of this.feedAgg) { if (n++ < 4) this.hud.feed(`+${v} ${v > 1 && !/(s|fish)$/i.test(k) ? (/[^aeiou]y$/i.test(k) ? k.slice(0, -1) + 'ies' : /shelf$/i.test(k) ? k.slice(0, -1) + 'ves' : /(ch|sh|x)$/i.test(k) ? k + 'es' : /^rubble$/i.test(k) ? k : k + 's') : k}`); } this.feedAgg.clear(); }
    this.updateCamera(dt);
    // world visuals
    const R = f.R, fog = 1.98 / (700 * UNIT.u + 90 * R + seaSight(this.world, f.x, f.z)); this.world.setFog(fog); this.world.update(dt, this.t, this.camera, { x: f.x, y: f.y + f.R, z: f.z }, f.R); weatherTick(this, dt); /* WEATHER */ if (this.sealife) this.sealife.tick(dt);   /* SEALIFE */
    // audio
    this.listen(f);
    this.audio.loop('breath', !!(P && P.alive && P.breathOn), P && P.x, P && P.z, P && P.R); if (this.audio.ambient) this.audio.ambient(P, dt); if (this.audio.survTick && P && P.human) this.audio.survTick(this, P, dt); if (this.escape) this.escape.tick(dt); if (this.events) this.events.tick(dt); if (this.medals) this.medals.tick(); if (this.svBeats && P && P.human) this.svBeats.tick(); /* SPOTTED / LOST YOU beats (svcine.js) */   /* SURVIVAL: feet, breath, heartbeat, spotted / lost */
    { const op = this.state === 'play' && this.cfg.mode !== 'survival' && this.monsters.filter((m) => m.alive && !m.human).length > 1 && pvpOpen(this); if (op && this._pvpWas === false) this.audio.play('pvp', null, null, 1); this._pvpWas = !!op; }   /* the monsters may now fight each other */ if (this.audio.score) this.audio.score(P, this.tier, this.cfg.mode === 'survival');
    // air-raid siren: one per city, mounted on its clock tower (else the lighthouse / observation tower); sounds once a monster is big enough to alarm the city (military on or off) and until the tower is eaten
    this._airT = (this._airT || 0) - dt; if (this._airT <= 0 && this.audio.airraid) { this._airT = 0.5; const C = this.city || this; if (C._airK === undefined) C._airK = [KINDS.clocktower, KINDS.lighthouse, KINDS.obstower].find((k) => k && k.batch && k.batch.list.some((e) => e.alive && !e.abs)) || null; const K = C._airK, L = K && K.batch ? K.batch.list : null; let b = null, bd = 1e18;
      if (L && P && (this.tier > 0 || live.some((m) => m.R >= 2))) for (const e of L) { if (!e.alive || e.abs) continue; const d = (e.x - P.x) ** 2 + (e.z - P.z) ** 2; if (d < bd) { bd = d; b = e; } }
      this.audio.airraid(airRaid(this, !!b) && !!b && this.state === 'play', b ? b.x : 0, b ? b.z : 0); }
    this.pushScene(); // SOCIAL: music stage from the hero's size, danger = engaged military / incoming fire / rival
    // mode logic
    if (this.endings) this.endings.tick(this, dt); // ---- CINE ---- finale pre-triggers (the last swallow plays in slow motion), survival evacuation, scene fx
    this.checkEnd(dt); this.combo.tick(dt); /* FRENZY: timer + HUD */
    this.hud.update(this, dt);
  }
  stepAttract(dt) {
    this.t += dt; this.attractT += dt; const p = this.player; this.ents.update(dt, this.t, { monsters: [], maxR: 1 }); this.fx.update(dt, this.world, this.city, (x, z) => this.ents.groundY(x, z));
    this.city.processBuildQueue(3, this.fx, p.x, p.z);
    const R = p.R, sw = Math.sin(this.attractT * 0.12), ca = this.a0 + 0.35 * sw;
    // camera sits seaward of the monster, looking back over it at the island
    const cdx = Math.cos(this.a0 + 0.25 + 0.3 * sw), cdz = Math.sin(this.a0 + 0.25 + 0.3 * sw), d = 5.2 * R + 10;
    p.yaw = Math.atan2(cdx, cdz) + 0.55 + 0.12 * Math.sin(this.attractT * 0.3);
    p.y = Math.max(this.world.heightAt(p.x, p.z), SEA - 0.72 * R); const cyc = this.attractT % 16, roar = cyc > 6 && cyc < 8.2 ? 1 : 0; p.roarT = roar; p.anim.t += dt; p.anim.speedN = 0; p.anim.roar = damp(p.anim.roar, roar, 6, dt); p.anim.stride = 1; p.anim.crouch = 0; p.anim.breath = 0;
    p.anim.R = p.R; animateMonster(p.model, p.anim, dt); p.updateMouth(); p.applyTransform();
    const cam = this.camera; cam.position.set(p.x + cdx * d, Math.max(SEA + 1.2, p.y + 0.55 * R), p.z + cdz * d); cam.lookAt(p.x, p.y + 1.55 * R, p.z); cam.fov = 52; cam.near = 0.5; cam.far = this.camFar(); cam.updateProjectionMatrix();
    this.world.setFog(1.98 / (700 + 90 * R) * 1.3); this.world.update(dt, this.t, cam, { x: p.x, y: p.y + R, z: p.z }, R);
    this.audio.setListener(cam.position.x, cam.position.z, 0, 5);
  }
  /** the audio listener = the camera; distances are measured against the chase arm (>= 5 radii of the followed monster), so sound falls off alike at every tier (audio.js att) */
  listen(f) { const c = this.camera.position; this.audio.setListener(c.x, c.z, this.camYaw, c.y * 0.05 + f.R * 0.5, c.y - f.y, Math.max(this.camDist || 0, 5 * f.R), f.R); }
  updateCamera(dt, still) {
    const P = this.player, cam = this.camera; if (!P) return; if (this.cine && this.cine.active && this.cine.camera(cam, dt)) { indoorView(this, null); return; } /* ---- CINE ---- the cut-scene owns the camera */ const R = P.R; const f = (this.coop && this.coop.focus()) || (P.alive ? P : (this.liveMons()[0] || P));   /* co-op: the spectator camera follows the teammate */
    const sk = skU(R), U = UNIT.u, distBase = (4.8 * R + 5.5 * sk) * this.zoom * (this.camK || 1) * (P.human ? 0.62 : 1) /* SURVIVAL: a person is filmed from closer */ * (1 + 0.15 * smoothstep(0, 1, P.anim.breath));
    this.camDist = damp(this.camDist || distBase, distBase, 3, dt);
    const F = this.hud.feel; if (F) { F.update(this, dt, still); this.camDist = F.camDist(F.frame(R), distBase / (4.8 * R + 5.5 * sk), dt); } // Katamari-feel layer: kick spring + toast/combo clocks; rate-limited steady zoom x (user zoom, breath, any camK) taken from distBase, see feel.js
    { const zk = this.zoomK || 1; if (zk !== 1) this.camDist = (F ? this.camDist : distBase) * zk; } // ---- SCALE ---- ascension arm multiplier (cinematic pull-back, post-swap ease-in), applied after feel's rate limit / safety band
    const tx = f.x, ty = f.y + 1.25 * f.R, tz = f.z; const tgt = this.camTarget; const k = dt > 0.001 ? 1 - Math.exp(-12 * dt) : 1;
    tgt.x += (tx - tgt.x) * k; tgt.y += (ty - tgt.y) * k; tgt.z += (tz - tgt.z) * k;
    const desired = this._cd || (this._cd = new THREE.Vector3()), look = this._cl || (this._cl = new THREE.Vector3());
    const IK = indoorTick(this, dt);   /* ---- HOUSE ---- 0..1 while the survivor is indoors: the same chase angle on a short arm under the ceiling, what is in between cut away */
    if (P.intro > 0 && P.ent && P.ent.cam && P.ent.cam(this, desired, look)) { /* ENTRANCE: the walk-in / drift tripod (js/entrance.js) */ } else
    if (P.intro > 0) { // cinematic: low, in front of the rising monster, circling to its flank
      const u = clamp(P.introT / P.intro, 0, 1), a = P.yaw + 0.5 - u * 1.2, d = 7.5 * R + 6 * sk; look.set(P.x, P.y + 1.2 * R + 0.3 * R * u, P.z);
      desired.set(P.x + Math.sin(a) * d, Math.max(SEA + 0.9 * sk, 0.35 * R + 1.0 * sk + u * R * 1.2), P.z + Math.cos(a) * d); this.camYaw = P.yaw; this.camDist = distBase; this.camSmooth = 1.3; this.camCur = null;
    } else {
      look.set(tgt.x, tgt.y + 0.1 * R, tgt.z);
      const MC = meleeCam(this, P, f, tgt, this.camDist, this.camPitch, dt), my = this.camYaw + MC.off;   /* MELEE: a bite and a meal are seen from the flank (js/meleecam.js); steering keeps camYaw */
      let pe = MC.pitch, cp = Math.cos(pe), sp = Math.sin(pe); const d = MC.d; const fx = Math.sin(my), fz = Math.cos(my); const t0x = tgt.x, t0y = tgt.y, t0z = tgt.z; if (tgt.mx) { tgt.x += tgt.mx; tgt.y += tgt.my; tgt.z += tgt.mz; look.set(tgt.x, tgt.y + 0.1 * R, tgt.z); }
      let dd = d; // arm collision for small monsters
      const armM = !P.human && !this.uwCam, camR = armM ? 0 : 45 * U;   // ---- CITY ---- BASE3 tested the camera arm against buildings only for R < 9; the new landmark towers (up to ~200 m) put the camera of an R 10..40 monster inside a tower, so the test runs up to R 45
      if (R < camR) { const N = 24, pad = 0.55 * sk + 0.2 * R; for (let i = 1; i <= N; i++) { const t = i / N, x = tgt.x - fx * cp * d * t, y = tgt.y + sp * d * t, z = tgt.z - fz * cp * d * t; if (this.city.camSolidAt(x, y, z) || this.city.camSolidAt(x - fz * pad, y, z + fx * pad) || this.city.camSolidAt(x + fz * pad, y, z - fx * pad)) { dd = Math.max(1.2 * Math.max(sk, 0.1) + 1.2 * R, d * t - pad * 2.2); break; } } }
      { const pa = this._armDd; if (pa !== undefined && pa < dd) dd = Math.min(dd, pa + (dd - pa) * (1 - Math.exp(-5 * dt))); this._armDd = dd < d - 0.01 ? dd : undefined; } // a wall hit still snaps the arm in at once, but a release eases out: an arm that flips hit/miss every frame at a building edge used to strobe the camera by +-30 m
      if (armM) { const A = armTick(this, tgt, fx, fz, pe, d, R, dt, canCut(this)); pe = A.pitch ?? pe; cp = Math.cos(pe); sp = Math.sin(pe); dd = A.dd > 0.985 * d ? d : A.dd; } else armReset();   /* js/camarm.js: over, in, or cut open */
      if (F && F.kickMul !== 1 && dd === d) { const kd = d * F.kickMul; if (R >= camR || !this.city.camSolidAt(tgt.x - fx * cp * kd, tgt.y + sp * kd, tgt.z - fz * cp * kd)) dd = kd; } // kick pull-back is applied AFTER the arm-collision test (never fed into it, so it cannot flip hit/miss and pop the camera) and only where the kicked spot is clear
      if (IK > 0) dd = indoorArm(this, d, dd, pe, tgt.y, IK);   /* ---- HOUSE ---- */
      desired.set(tgt.x - fx * cp * dd, tgt.y + sp * dd, tgt.z - fz * cp * dd); if (IK > 0) indoorShoulder(desired, look, fx, fz, IK);
      if (R < camR && IK < 0.5 && this.city.camSolidAt(desired.x, desired.y, desired.z)) { const st = 0.8 * sk + 0.3 * R; for (let k = 0; k < 24 && this.city.camSolidAt(desired.x, desired.y, desired.z); k++) desired.y += st; }
      if (armM && this.monsters.length > 1) overRivals(this.monsters, f, desired);   /* not inside another monster (js/camarm.js) */
      const gy = Math.max(this.world.heightAt(desired.x, desired.z), this.uwCam ? -1e9 : this.city.groundY(desired.x, desired.z), this.uwCam ? -1e9 : SEA /* SWIM: a diving hero's camera goes under too (js/swim.js UnderView.freeCam keeps it over the sea floor) */) + 0.6 * sk + 0.04 * R; if (desired.y < gy) desired.y = gy;
      if (this.camSmooth > 0) { this.camSmooth = Math.max(0, this.camSmooth - dt); if (!this.camCur) this.camCur = cam.position.clone(); const kk = 1 - Math.exp(-3.5 * dt); this.camCur.lerp(desired, kk); desired.copy(this.camCur); }
      tgt.x = t0x; tgt.y = t0y; tgt.z = t0z;
    }
    aimCam(this, dt, desired, look); cam.position.copy(desired);   /* MOVES: beside the shoulder while a beam runs (js/aim.js) */
    const sh = this.fx.shake; if (sh > 0.01 && dt > 0.001) { const a = sh * (P.human ? 0.13 /* SURVIVAL: a person feels the ground shake (survivor.js quake) */ : 0.08 * sk + 0.01 * R); cam.position.x += (Math.random() - 0.5) * a * 2; cam.position.y += (Math.random() - 0.5) * a * 2; cam.position.z += (Math.random() - 0.5) * a * 2; }
    indoorView(this, cam.position);   /* ---- HOUSE ---- the indoor cut follows the camera */
    if (!P.human) ownBack(P, P.intro > 0 || f !== P ? 99 * R : Math.hypot(cam.position.x - P.x, cam.position.y - P.y - 1.1 * R, cam.position.z - P.z), dt);
    cam.lookAt(look); cam.near = Math.min(Math.max(3 * U, 0.02 * R), 0.2 * sk + 0.1 * R); cam.far = this.camFar(); cam.fov = (this.fovSet || 62) + (this.fovBonus || 0) + (this.scale.fovAsc || 0) /* ---- SCALE ---- */ + (P.dashT > 0 ? 8 : 0) + P.anim.breath * 2; cam.updateProjectionMatrix(); if (!P.human) { cam.updateMatrixWorld(); monsterCut(this, ARM, cam, R); }
  }
  checkEnd(dt) {
    if (this.ended) return; if (this.net && this.net.guest) return; /* online guest: the host's PC decides the end */ const cfg = this.cfg, P = this.player;
    // ---- PERSISTENT RIVALS ---- a rival left behind on an earlier tier's miniature world is quietly retired once the hero has outgrown it past the eat window (it can no longer be swallowed, so the duel would never end)
    for (const m of this.monsters) if (m.leftBehind && m.alive && !m.swallowed && P.alive && P.R > 20 * m.R) { m.alive = false; m.swallowed = true; m.in.x = m.in.z = 0; if (m.model && m.model.group) m.model.group.visible = false; this.outgrown = (this.outgrown || 0) + 1; if (this.hud && this.hud.feed) this.hud.feed(`${m.name || 'Rival'} is left far behind`); }
    if (cfg.mode === 'survival') {   /* SURVIVAL: outlast the clock */
      if (this.coop) return this.coop.checkEnd(dt);   /* co-op: the team's rules (js/coop.js) */
      if (this.timeLeft !== Infinity) this.timeLeft -= dt;
      if (!P.alive && !this.swallowAnims.length) return this.end('defeat', P.deathMsg || 'You were swallowed whole.');
      if (this.timeLeft <= 0 && P.alive && !P.dead) { if (this.endings && this.endings.evac(this)) return; /* ---- CINE ---- the clock ran out: the rescue helicopter comes (js/evac.js ends the match) */ const n = this.monsters.filter((m) => m.alive && m !== P).length; return this.end('victory', n ? `You outlasted ${n === 1 ? 'the monster' : n + ' monsters'}.` : 'You outlasted every monster.'); }
      return;
    }
    if (cfg.story && this.story) { if (!P.alive && !this.swallowAnims.length) return this.end('defeat', P.deathMsg || 'You were swallowed whole.'); return this.story.tick(dt); }   /* STORY: the chapter's goals decide the end */
    const alive = this.monsters.filter((m) => m.alive && m !== P);
    if (this.timeLeft !== Infinity) this.timeLeft -= dt;
    if (!P.alive && !this.swallowAnims.length) return this.end('defeat', 'You were swallowed whole.');
    if (cfg.mode !== 'solo' && (cfg.rivals || []).length && alive.length === 0 && P.alive && !this.swallowAnims.length) return this.end('victory', this.outgrown ? 'You outgrew every rival.' : cfg.mode === 'duel' ? 'You swallowed your rival whole.' : 'Last monster standing.');
    if (this.timeLeft <= 0) {
      if (cfg.mode === 'solo' || !(cfg.rivals || []).length) return this.end('time', "Time's up!");
      const best = this.monsters.filter((m) => m.alive).sort((a, b) => b.mass - a.mass)[0]; return this.end(best === P ? 'victory' : 'defeat', best === P ? "Time's up — you are the largest monster." : `Time's up — ${best.name} is larger.`);
    }
    { const wd = worldDone(this); if (wd) return this.end(wd.kind, wd.msg || this.scale.winMsg()); } /* ---- CINE ---- endings.js worldDone: Solo at 90 % of the final tier; Solo / Free Play / Duel in the universe stage at a real 80 %: the star ending (js/starform.js) */ // ---- SCALE ---- Solo is won at the final reachable tier (classic: 'The city has been devoured.')
  }
  worldPct() { return clamp(this.eatenMass / this.progMass, 0, 1); }
  worldPctShown() { return shownPct(this, this.worldPct()); } // ---- CINE ---- what the HUD / end screen show (the real share; the universe stage's star ending fires at 80 %, endings.js)
  end(kind, msg) {
    if (this.ended) return; if (this.net && this.net.guest && !this.net.allowEnd) return; this.ended = true; this.endT = this.elapsed; this.audio.loop('breath', false);
    // ---- CINE ---- a short ending scene plays first (the world keeps running in state 'play'); the end screen follows when it ends or is skipped
    let cut = null; try { cut = (this.story && this.story.outro(kind)) || (this.endings ? this.endings.onEnd(this, kind, msg) : null); } catch (e) { console.error('ending', e); cut = null; }
    if (cut) { const sid = this.sessionId, go = () => { if (this.sessionId === sid && this.ended && this.state === 'play') this.endScreen(kind, msg, true); }; cut.then(go, go); return; }
    this.endScreen(kind, msg, false);
  }
  endScreen(kind, msg, filmed) {
    this.state = 'end'; if (this.story) this.story.settle(kind); /* STORY: the end screen shows what is carried on */ const P = this.player; if (!filmed) this.audio.play(kind === 'victory' ? 'win' : kind === 'defeat' ? 'lose' : 'win', null, null, 1);
    try { document.exitPointerLock(); } catch (e) {}
    const res = { kind, msg, mode: this.cfg.mode, time: this.endT ?? this.elapsed, size: P.R, peak: P.peakR, mass: P.mass, pct: this.worldPctShown(), items: this.stats.items, bldgs: this.stats.bldgs, kills: P.kills, score: Math.round(P.score), abilities: Object.entries(P.lvl).filter(([k, v]) => v > 0).map(([k, v]) => ABIL[k].name + ' ' + roman[v]) };
    if (P.human) { const ms = this.monsters.filter((m) => m !== P && !m.human); res.surv = { left: ms.filter((m) => m.alive).length, n: ms.length, big: Math.max(0, ...ms.map((m) => m.peakR || m.R)), bigName: (ms.slice().sort((a, b) => (b.peakR || b.R) - (a.peakR || a.R))[0] || {}).name || '', dist: P.dist || 0, close: P.close || 0, swallowed: !!P.swallowed, timer: this.cfg.timer, evac: this.evac ? this.evac.result || 'eaten' : '' }; if (this.coop) res.surv.coop = this.coop.result(); }   /* SURVIVAL: end-screen numbers */
    res.combo = this.combo.result(); /* FRENZY: run score, best frenzy, personal best */ res.tierInfo = this.scale.summary(); // ---- SCALE ---- per-tier times / scale reached for the end screen
    res.grow = this.hud.feel?.summary(this); this.hud.feel?.ended(this); // growth line + largest thing eaten for the end screen
    this.hud.showEnd(res, this); if (this.medals) try { this.medals.show(res); } catch (e) { console.error('medals', e); }
    { const nb = typeof document !== 'undefined' && document.getElementById('e-next'), nc = this.story && kind === 'victory' ? this.story.nextCfg() : null; this.nextCfg = nc; this.checkCfg = this.story && kind === 'defeat' ? this.story.checkCfg(true) : null; this.hud.endCheck(this.checkCfg, !!(this.story && kind !== 'victory')); /* CHECKPOINT */ if (nb) nb.classList.toggle('hidden', !nc); if (this.story) this.story.remove(); }   /* STORY: the next chapter */
  }

  render(dt) {
    if (this.ctxLost) return;
    const G = this.grade.uniforms, P = this.player;
    this.fade = damp(this.fade, this.fadeTarget, 2.2, dt || 0.016); G.uFade.value = this.fade; G.uTime.value = this.t % 100;
    G.uHurt.value = P ? 0.42 * Math.max(0, P.hit) * (P.alive ? 1 : 0) : 0; G.uAb.value = P && P.dashT > 0 ? 1.2 : P ? P.hit * 0.5 : 0;   /* FIGHT: a warm edge, not a red picture: the blow itself must be seen */
    this.prepareView(dt || 0.016);
    { const L = lookOf(this.world), sp = this.world && this.world.mode === 'space', G1 = this.grade.uniforms; G1.uCon.value = sp ? 1 : L.con; G1.uSat.value = sp ? 1.08 : L.sat * (1 - 0.3 * WX.dark - 0.12 * WX.fog) /* WEATHER: colour drains out of a dark day */; if (sp) { G1.uSh.value.set(1, 1, 1); G1.uHi.value.set(1, 1, 1); } else { G1.uSh.value.fromArray(L.sh); G1.uHi.value.fromArray(L.hi); weatherGrade(G1); if (this.ultra) { G1.uCon.value += 0.05; G1.uSh.value.multiplyScalar(1.14); G1.uHi.value.multiplyScalar(1.03); } dayGrade(this, G1); /* ULTRA: corners are truly dark now, so the open shade may be a little lighter */ } }
    if (!this.air) this.air = new Air(this); this.air.frame(dt || 0.016); lightFrame(this, dt || 0.016);   /* LIGHT AND AIR */
    if (this.ao) { this.ao.scale = P ? P.R : 1; this.ao.sea = SEA; this.ao.world = this.world; }   // ---- AO ---- the effect's world radius / distance fade follow the monster's size
    if (BEND.live) for (const m of this.monsters) if (m !== P && m.alive && m.model) BEND.rigid(m.model.group, m.x, m.y, m.z, m.yaw + (m.spinOff || 0));   // the rivals stand on the globe the map is drawn on
    if (this.fx) this.fx.frame(this.camera, this);   /* SMOKE */
    if (this.ultra) this.ultra.begin();
    this.composer.render(dt); if (this.ultra) this.ultra.end(); this.air.after(); lightAfter(); if (this.city && this.city.shadowBox) this.city.shadowBox.after();
  }
  // Per-frame prep of what gets drawn (mobile tier + governor levels): rival attachment LOD, entity visible sets, near-player building shadow casters.
  prepareView(dt) {
    const Q = this.Q, cam = this.camera, cp = cam.position;
    /* a giant hero sees the whole city at once (about 2,100 draw calls and 5.7 M triangles a frame at 200 m, measured): props that are specks on screen leave the visible set earlier (x1 at R 25 to x3 from R 75), and only the buildings round the hero cast shadows (R 60 on, R 52 off) */
    { const R = this.player ? this.player.R : 0, b = this.entPxBase ?? Q.entPx; /* ONE WORLD: the size of a city metre is not the size of a unit of the bigger worlds, hence the tier test (their own kinds are few and big) */ this.entPx = this.tier ? b : this.cityPx(R); const big = this.bigHero ? R > 52 : R >= 60; if (big !== !!this.bigHero) { this.bigHero = big; if (this.city) this.setBldShadow(this.bldShadowMode()); } }
    if (Q.fpsCap) {                                // monster attachment LOD (eyes, teeth, claws, plates, horns, species features): rivals beyond 6R + 25 m, or all rivals at governor level >= 1
      for (const m of this.monsters) {
        const md = m.model; if (!md || !md.setAttachLod) continue; if (m.isPlayer) { md.setAttachLod(this.playerAlways); continue; }
        // the camera trails the player by ~7R, so judge a rival by its distance to the PLAYER too (+25% of the camera arm): the rival you are fighting keeps its eyes / teeth / horns at big sizes
        const pl = this.player || cam, d = Math.min(Math.hypot(m.x - cp.x, m.y - cp.y, m.z - cp.z), Math.hypot(m.x - pl.x, m.y - pl.y, m.z - pl.z) + 0.25 * (this.camDist || 0)), T = 6 * m.R + 25; const far = m._lodFar ? d > T * 0.9 : d > T * 1.1; m._lodFar = far; md.setAttachLod(this.rivalAlways || far);
      }
    }
    if (this.ents && this.ents.view && this.world) { const kp = this._keep || (this._keep = { x: 0, z: 0, r: 0 }), tg = this.world.sun.target.position; kp.x = tg.x; kp.z = tg.z; kp.r = this.Q.entKeep ? Math.min(this.world.shadowS || 47, this.Q.entKeep) : 0;   // ---- CITY ---- entities near the shadow focus keep casting when off screen
      this.ents.cull(cam, this.world.fogFar || 40000, this.entPx, (this.H * 0.5) / Math.tan(cam.fov * Math.PI / 360), kp.r > 0 ? kp : null); }
    if (this.world && this.world.isles) cullKept(this, this.world.isles);
    if (this.city && this.city.shadowBox && this.world.sun) this.city.shadowBox.frame(this.world); if (this.city && this.city.farMesh && this.player && !this.tier) this.city.farMesh.frame(this.player.x, this.player.z, this.player.R, this.world, this.city.shadowBox.coarse);   /* SPEED: boxes instead of houses in the shadow maps */
    if (this.city && this.city.shadowMode === 'near' && this.world) {
      this._shT = (this._shT || 0) - dt; if (this._shT <= 0) { this._shT = 0.25; const t = this.world.sun.target.position; this.city.updateShadowCasters(t.x, t.z, this.world.shadowS || 47, this.bigHero && !Q.fpsCap ? 0.45 : 0.6); }
    }
  }
  /** smallest thing on screen (CSS px) that a city still draws for a hero of R city metres; the home island of the sea world goes on with it (js/tiers/kept.js) */
  cityPx(R) { const b = this.entPxBase ?? this.Q.entPx; return b > 0 ? Math.min(Math.max(12, b), b * clamp(R / 25, 1, 3)) : b; }
  camFar() { const w = this.world, sc = this.scale, S = sc && sc.pv && sc.pre && sc.pre.pack && sc.pre.pack.seam; /* while the next world is shown behind this one: at least as far as that world will see from its first frame (300 of its units), or its far things appear all at once at the swap */ return this.Q.farClip && w && w.fogFar ? Math.max(S && S.K > 0 ? 300 / S.K : 300, w.fogFar) : 40000; }

  // ------------------------------------------------------------------
  // performance: governor, display refresh, frame cap, context loss. API for UI / tests:
  //   game.setQuality('mobile'|'low'|'medium'|'high')   also ?q=mobile via main.js
  //   game.governor.level / .onChange(level, dir, why) / .force(level) / .enabled ; window event 'dm-governor' {level, dir, why}
  //   game.resize() debounced 150 ms, game.applySize() immediate ; game.setDisplayHz(hz) overrides the measured refresh rate
  //   window events 'dm-contextlost' / 'dm-contextrestored'
  // ------------------------------------------------------------------
  initPerf() {
    this.Q = qcfg(this.quality); this.displayHz = 60; this.hzProbe = new DisplayProbe(48); this.prFactor = 1; this.capMs = 0; this.lvlState = {}; this.entPx = this.Q.entPx; this.rivalAlways = false; this.playerAlways = false; this.ctxLost = false; this.onGovernor = null;
  }
  ladderKs(hz) {
    const n = this.ladder.length; if (!this.Q.fpsCap) return { ks: new Array(n).fill(1), floor: n - 1 };
    const k60 = capK(hz, 75), k30 = capK(hz, 38); return { ks: this.ladder.map((_, i) => (i === n - 1 ? k30 : k60)), floor: k30 === k60 ? n - 2 : n - 1 };   // 30 Hz display: the 30 fps level is meaningless
  }
  setupGovernor() {
    const Q = this.Q, mob = !!Q.fpsCap, lad = (this.ladder = mob ? LADDER_MOBILE : Q.ultra ? LADDER_ULTRA : this.quality === 'high' ? LADDER_DESKTOP.slice(0, 5) : this.quality === 'medium' ? LADDER_DESKTOP.slice(0, 6) : LADDER_DESKTOP.filter((r) => r.surf === undefined)), n = lad.length; let start = 0;
    /* SPEED: a PC too starts where it ended, not at the top with 12 slow seconds */ { try { const s = JSON.parse(localStorage.getItem('dm_gov') || 'null'); if (s && s.q === this.quality && s.n === n) start = Math.max(0, Math.min(n - 1, s.lvl | 0)); } catch (e) { /* storage blocked */ } }
    const { ks, floor } = this.ladderKs(this.displayHz);
    // desktop: a fixed 60 fps budget whatever the monitor (no frame cap there), degrade only below ~34 fps like the old adaptRes
    this.governor = new Governor({ levels: n, ks, vsyncMs: mob ? 1000 / this.displayHz : 1000 / 60, floor, start: Math.min(start, floor), onChange: (lvl, dir, why) => this.onGovChange(lvl, dir, why), ...(mob ? {} : { downFactor: 1.75, upFactor: 1.15, cpuFactor: 99, upCpuFactor: 99, cuts: CUTS.length - 1, onCut: (c, why) => { this.applyLevelState(); BB.mark('script cut ' + c + ' (' + why.slice(0, 40) + ')'); }, holdAgain: 30, memory: 1200, banBase: 90, banMax: 1200 /* SPEED: a level that failed is left alone for longer: half the changes on a borderline machine (tools/dev/gov_sim.mjs) */ }) });   // desktop ladder only changes the pixel ratio (GPU): a JS-heavy frame that still makes 60 fps must not cost resolution
    this.governor.cap = this.userCap || 0;   /* the player's own frame limit (js/prefs.js) outlives a new governor */
    this.prFactor = 1; this.applyLevelState();
  }
  onDisplayHz(ms) { this.setDisplayHz(snapHz(ms)); }
  setDisplayHz(hz) {
    this.hzProbe.done = true; this.displayHz = hz;
    if (this.governor) { const { ks, floor } = this.ladderKs(hz); this.governor.setVsync(this.Q.fpsCap ? 1000 / hz : 1000 / 60, ks, floor); }
    this.applyLevelState();
  }
  onGovChange(lvl, dir, why) {
    this.applyLevelState(); this._govSaveAt = performance.now() + 8000;
    try { window.dispatchEvent(new CustomEvent('dm-governor', { detail: { level: lvl, dir, why } })); } catch (e) { /* no CustomEvent */ }
    if (this.onGovernor) this.onGovernor(lvl, dir, why);
  }
  saveGov() { this._govSaveAt = 0; try { localStorage.setItem('dm_gov', JSON.stringify({ q: this.quality, n: this.ladder.length, lvl: this.governor.level, hz: this.displayHz })); } catch (e) { /* storage blocked */ } }
  // push the level's settings onto the renderer / scene
  applyLevelState() {
    const g = this.governor, st = (this.lvlState = levelState(this.ladder, g ? g.level : 0)), Q = this.Q; const ct = CUTS[g ? g.cut | 0 : 0]; if (ct.px) st.px = Math.max(st.px || 0, ct.px); if (ct.shadow && !(SHN[st.shadow] >= SHN[ct.shadow])) st.shadow = ct.shadow; this.preK = ct.pre || 1; if (this.ents) { this.ents.simK = ct.sim || 1; this.ents.half = !!ct.half; }
    const pf = st.pr ?? 1; if (pf !== this.prFactor) { this.prFactor = pf; this.applySize(); }
    const down = this.nextQ ? qcfg(this.nextQ) : Q; if (this.bloom) this.bloom.enabled = st.bloom !== false && !!down.bloom;
    if (this.ao) { this.ao.enabled = !this.ao.failed; this.ao.aoOn = st.ao !== false && !!down.ao; } /* LIGHT AND AIR: the haze stays when the AO goes */ if (this.ultra) { this.ultra.mirror = st.ssr === 0 ? 0 : 1; this.ao.bounce = st.gi === 0 ? 0 : 1; }   // ---- AO ---- the desktop ladder drops it with the resolution
    this.entPxBase = this.entPx = st.px ?? Q.entPx; this.rivalAlways = !!st.rival; this.playerAlways = !!st.plr;
    if (this.city) this.setBldShadow(this.bldShadowMode());
    this.updateCap();
  }
  updateCap() { const g = this.governor; this.capMs = this.Q.fpsCap && g ? ((g.ks[g.level] || 1) - 0.5) * (1000 / this.displayHz) : 0; }
  /** building shadow casters: all of them, only those near the shadow focus (phones, a governor rung, a giant hero: see prepareView), or none */
  bldShadowMode() { const st = this.lvlState || {}; return st.shadow === 'off' ? 'off' : this.Q.bldShadow === 'near' || st.shadow === 'near' || this.bigHero ? 'near' : 'all'; }
  setBldShadow(mode) { if (this.city && this.city.shadowMode !== mode) { this.city.setShadowMode(mode); this._shT = 0; } }
  // push the tier's runtime-switchable settings onto the built world (after build() and on setQuality)
  applyQuality() {
    const Q = this.Q, w = this.world;
    drawOrder(this); if (this.city && !this.city.isTierCity && !this.city.shadowBox && this.city.group && this.city.buildings && !this.tier) { this.city.shadowBox = new CityShadow(this.city); this.city.farMesh = new CityFar(this.city); }   /* SPEED */
    if (w) { w.setLateSky(Q.lateSky); w.setFarClip(Q.farClip); w.setTerrainLod(Q.terrainLod, Q.lodNear, Q.lodYK); }
    if (this.ents) this.ents.setView(Q.entCull, Q.entShadow);
    if (this.city) { this.city.shadowMode = '?'; this.applyLevelState(); }   // force setBldShadow to re-apply the mode
    else this.applyLevelState();
    if (!Q.fpsCap) for (const m of this.monsters) if (m.model && m.model.setAttachLod) m.model.setAttachLod(false);
  }
  bindPerfEvents() {
    const rs = () => this.resize();
    window.addEventListener('resize', rs); window.addEventListener('orientationchange', rs); if (window.visualViewport) window.visualViewport.addEventListener('resize', rs);
    document.addEventListener('visibilitychange', () => { this.lastTs = performance.now(); this._govIdle = true; if (this.governor) this.governor.reset(); });
    const cv = this.canvas;                        // three.js registered its own handlers first (preventDefault on lost, re-init on restored)
    cv.addEventListener('webglcontextlost', () => { this.ctxLost = true; try { window.dispatchEvent(new CustomEvent('dm-contextlost')); } catch (e) { /* ignore */ } }, false);
    cv.addEventListener('webglcontextrestored', () => this.onContextRestored(), false);
  }
  onContextRestored() {
    try {
      if (this.atlas && this.atlas.regen && this.atlas.map.image === null) this.atlas.regen();   // CPU canvases were released after upload
      if (this.world && this.world.rebuildEnv) this.world.rebuildEnv(this.renderer);              // PMREM target comes back blank
    } catch (e) { console.warn('context restore', e); }
    this.ctxLost = false; this.lastTs = performance.now(); if (this.governor) this.governor.reset();
    try { window.dispatchEvent(new CustomEvent('dm-contextrestored')); } catch (e) { /* ignore */ }
  }
}

