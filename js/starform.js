// DEEPMAW star form: how the universe stage (the last tier of the ladder, COSMOS) ends, in every mode that can get there.
//   * radiance: the more of the universe is consumed (Game.worldPct, whoever consumed it), the brighter the kaiju burn. k = worldPct / STAR_AT (0 = the normal
//     look, 1 = a star). No new shader and no light: the hide's own uniforms (uFlash, uRimI, uRimC, uGlowAmt, the glow material's emissiveIntensity) are raised
//     every step after the monsters have animated, and three additive sprites follow the star candidate (corona, a wide spill that brightens what is near on
//     screen, a flat glow on the ground). The bloom pass (medium and up) does the rest. The candidate burns at full strength, every other kaiju at RIVAL_K.
//   * the trigger: at STAR_AT (a real 80 % of the universe's mass) the candidate becomes a star. Story chapter 13, Solo and Free Play: the player. Duel
//     (also online): the largest monster, so the player wins or loses on size, like "time's up". endings.js worldDone() / story.js decide the end; this
//     module supplies the scene. Swallowing THE UNIVERSE whole counts as the rest of the way to STAR_AT (an early trigger; nothing depends on it).
//   * the finale: monster -> star -> supernova -> black hole -> everything that is left falls in (entities, rivals, the sky) -> the hole fills the screen -> black.
//     One scene for every mode (finale()); the story rolls its credits after it, the other modes show their end screen.
//   * nothing is compiled or uploaded mid-game: every object of the finale is built in reset() (session start) when the ladder can reach the universe stage,
//     and sits hidden in the scene, so Game.warmup and the tier swap's warm pass (scale.js) compile its programs for each world. Disposed at the next reset().
// Hooks: Endings constructor -> new StarForm(g) (g.star); Endings.reset -> reset(); Endings.tick -> tick(g, dt, rdt).
import * as THREE from 'three';
import { KIND_LIST, KINDS } from './kinds.js';
import { TIERS } from './tiers/index.js';
import { Stream, Nova, Hole, Void, dotTex, droneSfx, novaSfx } from './story_cosmic.js';

import { gasCard, GS } from './tiers/spacemat.js';
import { noise3, N3_GLSL } from './tiers/noise3.js';
import { coronaMat } from './tiers/spacekit.js';
import { STAR_AT } from './starpct.js';   // 0.8: the share of the universe's mass that must be gone before the star ignites
export { STAR_AT };
const RIVAL_K = 0.35;         // kaiju that will not become the star burn this much dimmer
// radiance at k (0..1): hide uniforms (flash whitens the whole body: kept low so the monster stays readable; rim = the fresnel outline; glow = the glowing
// features) and the sprites (corona: depth-tested, so it shows around the silhouette; spill: drawn over everything, faint; ground: the lit floor). g.star.T = this object.
export const TUNE = { flash: 0.18, flashP: 1.6, rim: 2.2, glow: 1.0, glowE: 1.4, warm: 0.9, coS: 4.5, coS1: 3.5, coO: 0.5, coP: 1.15, spS: 9, spS1: 7, spO: 0.08, grS: 2.5, grS1: 3, grO: 0.35 };
const WARM = new THREE.Color(1.0, 0.8, 0.48);
const clamp = (v, a, b) => (v < a ? a : v > b ? b : v), lerp = (a, b, t) => a + (b - a) * t, sstep = (a, b, x) => { const t = clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
const lowQ = (g) => g.quality === 'low' || g.quality === 'mobile' || !!(g.Q && g.Q.fpsCap);

/** the universe stage: the last tier of the whole ladder (cosmos) */
export function starStage(g) { return !!(g && g.tierDef && g.tierDef.last && g.tier > 0); }
/** who becomes the star when the universe is consumed: the player; in a duel the largest monster alive */
export function starOf(g) {
  const P = g.player, c = g.cfg || {}; if (!P) return null;
  if (c.mode !== 'duel' || c.story) return P;
  let b = P.alive ? P : null; for (const m of g.monsters) { if (m === P || !m.alive || m.swallowed || m.human) continue; if (!b || m.mass > b.mass) b = m; }
  return b || P;
}
export const STAR_WIN = 'You became a star, and the star swallowed everything.';
export const starLoss = (m) => `${(m && m.name) || 'Your rival'} became a star. Everything fell in, you included.`;
export const isStarMsg = (msg) => /became a star/i.test(msg || '');

// the star's surface: slow granulation, darker toward the limb, whitening with uHeat
const STAR_V = 'varying vec3 vN; varying vec3 vV; varying vec3 vP; void main(){ vec4 wp = modelMatrix * vec4(position, 1.0); vN = normalize(mat3(modelMatrix) * normal); vV = normalize(cameraPosition - wp.xyz); vP = position; gl_Position = projectionMatrix * viewMatrix * wp; }';
const STAR_F = `uniform float uT, uOp, uHeat; varying vec3 vN; varying vec3 vV; varying vec3 vP;
${N3_GLSL}
// the face of a star: boiling grains between dark lanes, slow currents, spots with bright rims, darker and redder toward the limb; uHeat: blue-white before the end
void main(){ float mu = clamp( dot( normalize( vN ), normalize( vV ) ), 0.0, 1.0 ); vec3 p = normalize( vP ), w = p * 2.2 + 0.7 * ( n4( p * 1.7 + uT * 0.03 ).rgb - 0.5 );
  vec4 a = n4( w * 2.6 + vec3( 0.0, uT * 0.06, 0.0 ) ), b = n4( p * 17.0 + a.rgb * 1.5 + uT * 0.10 ), d = n4( p * 39.0 - uT * 0.16 );
  float gr = 0.55 * b.r + 0.30 * d.g + 0.35 * ( a.g - 0.5 ), lane = smoothstep( 0.30, 0.62, gr ), spot = smoothstep( 0.71, 0.80, fb( w * 1.5 + 5.0 ) + 0.10 * d.r ), fac = smoothstep( 0.62, 0.71, fb( w * 1.5 + 5.0 ) ) * ( 1.0 - spot );
  vec3 c = mix( vec3( 0.95, 0.20, 0.02 ), vec3( 1.0, 0.62, 0.20 ), lane ) + vec3( 1.0, 0.75, 0.4 ) * fac * 0.8 * b.g; c *= 1.0 - 0.8 * spot; c *= mix( vec3( 0.55, 0.20, 0.06 ), vec3( 1.25 ), pow( mu, 0.55 ) );
  c = mix( c, vec3( 0.80, 0.90, 1.0 ) * ( 0.75 + 0.7 * lane ), uHeat ) * ( 1.05 + 1.5 * uHeat ); gl_FragColor = vec4( c, uOp ); }`;
const sprite = (c, test) => new THREE.SpriteMaterial({ map: dotTex(), color: c, transparent: true, opacity: 0, blending: THREE.AdditiveBlending, depthWrite: false, depthTest: test, fog: false, toneMapped: false });
const layer1 = (o) => { o.traverse((c) => { c.layers.enable(1); c.frustumCulled = false; }); return o; };

/** THE ONE PLACE that touches a monster's materials: raise its glow to radiance k (0..1; above 1 only in the finale), t = a clock in seconds for the flicker.
 *  The procedural model (js/monsterModel.js) reassigns these uniforms in animateMonster every step, so they are raised after that, once per step: a monster that
 *  did not animate this step still holds the raised values (uFlash is what was written last) and is left alone. Another model type plugs in here. */
export function applyRadiance(m, k, t = 0, T = TUNE) {
  const M = m.model, U = M && M.U; if (!U || !U.uFlash) return false;
  const s = m._rad || (m._rad = { w: NaN, rim: U.uRimC ? U.uRimC.value.clone() : null, rw: null, ph: Math.random() * 6 });
  if (k <= 0.001 || U.uFlash.value === s.w) return true;
  const kk = Math.min(1, k), hot = Math.max(0, k - 1), p = 1 + 0.07 * Math.sin(t * 1.9 + s.ph);
  U.uFlash.value += (T.flash * Math.pow(kk, T.flashP) + 2.4 * hot) * p; s.w = U.uFlash.value;
  if (U.uRimI) U.uRimI.value += (T.rim * kk + 2 * hot) * p; if (U.uGlowAmt) U.uGlowAmt.value *= 1 + T.glow * kk + 2 * hot;
  if (s.rim && U.uRimC) { const c = U.uRimC.value; if (s.rw && !c.equals(s.rw)) s.rim.copy(c); /* the look changed the rim colour (a new form): that is the new base */ c.copy(s.rim).lerp(WARM, T.warm * Math.min(1, kk * 1.25)); (s.rw || (s.rw = new THREE.Color())).copy(c); }
  if (M.mats && M.mats.glow) M.mats.glow.emissiveIntensity *= 1 + T.glowE * kk;
  return true;
}

export class StarForm {
  constructor(g) { this.g = g; this.T = TUNE; this.on = false; this.kit = null; this.fin = null; this.vd = null; this.sky = null; this.world = null; this.t = 0; this.k = 0; this.cand = null; this.log = []; }

  // ---------------------------------------------------------------------------------------- session
  /** Endings.reset (Game.resetSession, before Game.warmup): undo what the last finale left, rebuild the kit if this session can reach the universe stage */
  reset() {
    const g = this.g; this.fin = null; this.world = null; this.uni = null; this.uniDone = false; this.k = 0; this.cand = null; this.t = 0;
    if (this.vd) { try { this.vd.dispose(); } catch (e) { console.error('star void', e); } this.vd = null; }
    this.skyBack(); this.dropKit(); this.hush(false);
    const c = g.cfg || {}; this.on = !c.attract && !c.coop && (c.mode === 'solo' || c.mode === 'free' || c.mode === 'duel');   /* story chapters run as 'solo'; Survival has no star */
    try { if (this.on && g.scale && TIERS[g.scale.last] && TIERS[g.scale.last].last) this.build(); } catch (e) { console.error('star kit', e); this.dropKit(); }
  }
  build() {
    const g = this.g; if (this.kit || !g.scene || typeof document === 'undefined') return; const K = (this.kit = { own: [] }), low = lowQ(g);
    const grp = (K.grp = new THREE.Group()); grp.name = 'starform';
    K.corona = new THREE.Sprite(sprite(0xffc070, true)); K.spill = new THREE.Sprite(sprite(0xffa040, false)); K.flare = new THREE.Sprite(sprite(0xfff2d0, true));
    K.gg = new THREE.PlaneGeometry(2, 2); K.gg.rotateX(-Math.PI / 2);
    K.ground = new THREE.Mesh(K.gg, new THREE.MeshBasicMaterial({ map: dotTex(), color: 0xffa040, transparent: true, opacity: 0, blending: THREE.AdditiveBlending, depthWrite: false, depthTest: false, fog: false, toneMapped: false }));
    K.sg = new THREE.SphereGeometry(1, low ? 28 : 44, low ? 14 : 22);
    K.ball = new THREE.Mesh(K.sg, new THREE.ShaderMaterial({ uniforms: { uT: { value: 0 }, uOp: { value: 0 }, uHeat: { value: 0 }, uN3: { value: noise3() } }, vertexShader: STAR_V, fragmentShader: STAR_F, transparent: true, depthWrite: false, fog: false, toneMapped: false }));
    K.corona.renderOrder = 4; K.ground.renderOrder = 3; K.spill.renderOrder = 6; K.ball.renderOrder = 5; K.flare.renderOrder = 6;
    for (const o of [K.ground, K.corona, K.spill, K.ball, K.flare]) { o.visible = false; grp.add(o); K.own.push(o); }
    layer1(grp); g.scene.add(grp);
    // the finale's own actors, built now and kept hidden (their programs compile with the world; nothing is created when the scene plays)
    const Z = { x: 0, y: 0, z: 0 };
    K.nova = new Nova(g, Z, 1); K.nova.grp.visible = false; K.hole = new Hole(g, Z, 1); K.hole.grp.visible = false; K.hole.disc2.scale.setScalar(0.9);   /* the second (lensed) ring: turned to the camera every frame (stepFinale), it rings the hole without crossing its face, so the hole reads black */
    K.pull = new Stream(g, low ? 140 : 300, (s) => { s.sx = s.sy = s.sz = 0; s.dur = 1; }, () => Z, { swirl: 0.6, size: () => 1, cols: [[1, 1, 1], [0.75, 0.85, 1], [1, 0.8, 0.6], [0.9, 0.7, 1]] }); K.pull.pts.visible = false;
    if (!low) {   // the hole bends the light of its own disc and the supernova leaves a cloud of torn gas: the same shaders as the bodies of the cosmos (js/tiers/spacemat.js)
      const L = (K.lens = gasCard(GS.hole)); L.scale.setScalar(3.85); L.renderOrder = 9; K.hole.grp.add(L); K.hole.disc.visible = K.hole.disc2.visible = K.hole.ball.visible = false; L.rotation.set(0.32, 0, 0.14);
      const N = (K.cloud = gasCard(GS.remnant)); N.renderOrder = 7; K.nova.grp.add(N); K.nova.rem.visible = false; const J = (K.veil = gasCard(GS.planetary)); J.renderOrder = 7; K.nova.grp.add(J); const Q = (K.crown = new THREE.Mesh(new THREE.PlaneGeometry(1, 1), coronaMat(0.22))); Q.renderOrder = 4.5; Q.visible = false; grp.add(Q); K.gas = [L, N, J, Q]; for (const o of K.gas) layer1(o);
    }
    try { if (g.renderer && g.renderer.initTexture) g.renderer.initTexture(dotTex()); } catch (e) { /* uploaded on first draw */ }
  }
  dropKit() {
    const K = this.kit; if (!K) return; this.kit = null; const g = this.g;
    try { g.scene.remove(K.grp); for (const o of K.own) o.material.dispose(); K.gg.dispose(); K.sg.dispose(); if (K.gas) for (const o of K.gas) { o.geometry.dispose(); o.material.dispose(); if (o.parent) o.parent.remove(o); } K.nova.dispose(); if (K.crown) K.crown.visible = false; K.hole.dispose(); K.pull.dispose(); } catch (e) { console.error('star kit dispose', e); }
  }
  /** the game's score falls silent for the finale and stays silent through the end screen / credits (Game.step would restart it every step): until the next session */
  hush(on) {
    const a = this.g.audio; if (!a) return;
    if (on) { if (!a._dmStarHush) { a._dmStarHush = true; a.score = () => {}; } try { if (a.stopMusic) a.stopMusic(); } catch (e) { /* no sound */ } }
    else if (a._dmStarHush) { a._dmStarHush = false; delete a.score; }   /* the prototype's score() again */
  }
  skyBack() { const S = this.sky; this.sky = null; if (!S) return; try { const u = S.w.skyMat.uniforms; u.uStars.value = S.st; u.uBandAmt.value = S.ba; u.uNebAmt.value = S.ne; S.w.dustK = S.dk; S.w.haloK = S.hk; } catch (e) { /* the world is gone */ } }

  // ---------------------------------------------------------------------------------------- every step
  /** after the monsters moved and animated (Endings.tick): radiance, the early trigger, the finale's actors (rdt = real seconds) */
  tick(g, dt, rdt) {
    this.t += rdt; const F = this.fin;
    if (!this.on || !starStage(g)) { if (this.cand) this.dim(); return; }
    if (g.world !== this.world) { this.world = g.world; this.uni = null; this.uniDone = false; const b = KINDS.t5_universe && KINDS.t5_universe.batch; if (b) this.uni = b.list.find((e) => e.alive && !e.abs) || null; }   /* the kit was built at session start (reset): nothing is built here */
    // THE UNIVERSE swallowed whole (by any mouth; a blast does not count): that is the rest of the way
    if (this.uni && !this.uniDone && !g.ended && this.uni.abs && this.uni.abs.mon && g.monsters.includes(this.uni.abs.mon)) { this.uniDone = true; g.eatenMass = Math.max(g.eatenMass, STAR_AT * g.progMass * 1.0001); this.log.push(['universe swallowed', +g.elapsed.toFixed(1)]); }
    const base = clamp(g.worldPct() / STAR_AT, 0, 1), cand = F ? F.S : starOf(g), a = 1 - Math.exp(-2.5 * rdt); this.cand = cand;
    for (const m of g.monsters) {
      if (m.human || !m.model) continue;
      const s = m._star || (m._star = { k: 0 });
      const want = m === cand ? base : RIVAL_K * base; s.k += (want - s.k) * a; if (Math.abs(want - s.k) < 0.002) s.k = want;
      if (m.alive && !m.swallowed) applyRadiance(m, s.k + (F && m === F.S ? F.boost : 0), this.t, this.T);
    }
    this.k = cand && cand._star ? cand._star.k : 0;
    this.glow(cand, this.k + (F ? F.boost : 0), F);
    if (F && !F.done) this.stepFinale(F, rdt);
  }
  /** the sprites around the star candidate */
  glow(m, k, F) {
    const K = this.kit; if (!K) return; const on = !!m && k > 0.015 && !(F && F.hide) && m.model && m.model.group.visible !== false;
    K.corona.visible = K.spill.visible = K.ground.visible = on; if (!on) return;
    const T = this.T, R = m.R, kk = Math.min(1, k), hot = Math.max(0, k - 1), p = 1 + 0.05 * Math.sin(this.t * 2.3), cy = m.y + 1.15 * R;
    K.corona.position.set(m.x, cy, m.z); K.corona.scale.setScalar(R * (T.coS + T.coS1 * kk + 3 * hot) * p); K.corona.material.opacity = Math.min(1, T.coO * Math.pow(kk, T.coP) + 0.4 * hot);
    K.spill.position.set(m.x, cy, m.z); K.spill.scale.setScalar(R * (T.spS + T.spS1 * kk + 6 * hot)); K.spill.material.opacity = T.spO * Math.pow(kk, 1.5) + 0.2 * hot;
    K.ground.position.set(m.x, m.y + 0.03 * R, m.z); K.ground.scale.setScalar(R * (T.grS + T.grS1 * kk)); K.ground.material.opacity = T.grO * Math.pow(kk, 1.3);
  }
  dim() { this.cand = null; const K = this.kit; if (K) K.corona.visible = K.spill.visible = K.ground.visible = false; }

  // ---------------------------------------------------------------------------------------- the finale
  /** the scene (cine.js data). o.star = the monster that becomes the star (default: the player); o.story: the credits follow (o.cover() puts their black cover up) */
  finale(o = {}) {
    const g = this.g, P = g.player, S = o.star || starOf(g) || P, self = this, mine = S === P, R = S.R, name = S.name || 'It';
    if (!this.kit) this.build();   /* a session that was not expected to get here: built late (compiles now) */
    const K = this.kit, C = { x: S.x, y: S.y + 1.15 * R, z: S.z, R, yaw: S.yaw || 0 };
    const F = { S, C, R, boost: 0, hide: false, ball: 0, heat: 0, bs: 1, nova: false, hole: false, pull: false, holeK: 1, vict: [], vt: -1, sky: -1, eaten: false, done: false, story: !!o.story };
    const others = g.monsters.filter((m) => m !== S && m.alive && !m.swallowed && !m.human), rv = others[0];
    const far = (s) => { const a = Math.random() * 6.283, r = R * (10 + Math.random() * 60), y = (Math.random() * 2 - 1) * R * 8; s.sx = C.x + Math.cos(a) * r; s.sy = C.y + y; s.sz = C.z + Math.sin(a) * r; s.dur = 1.1 + Math.random() * 1.2 + r / (R * 60); };
    const black = () => { if (!self.vd) self.vd = new Void(g); self.vd.apply(); };
    const shots = [
      // 1. too much to hold: the hide burns white and a star swells out of the body
      { dur: 4.0, timeScale: 0.5, ease: 'sine', shake: 0.6, cam: { from: { at: 'star', orbit: [0.6, 4.4, 1.4], look: { at: 'star', off: [0, 1.3, 0] }, fov: 48 }, to: { at: 'star', orbit: [0.38, 6.6, 1.9], look: { at: 'star', off: [0, 1.4, 0] }, fov: 54 } },
        on: [{ t: 0, do: 'fn', fn: () => droneSfx(g, 6.4, true) }, { t: 0.2, do: 'caption', text: mine ? 'Most of the universe is inside you now. It is too much to hold.' : `${name} holds most of the universe now. It is too much to hold.`, dur: 3.4 },
          { t: 0.6, do: 'roar', who: 'star', dur: 2.8, shake: 0.6 }, { t: 2.4, do: 'shake', amt: 1.1 }],
        tick: (ctx, u) => { F.boost = 1.6 * u * u; F.ball = sstep(0.45, 1, u); F.bs = lerp(0.7, 1.75, sstep(0.4, 1, u)); F.heat = 0.5 * (1 - u); } },
      // 2. a star: the monster is gone inside it; it burns, then its core gives way
      { dur: 3.4, ease: 'sine', shake: 0.25, cam: { from: { at: C, orbit: [0.55, 7.5, 1.6], look: { at: C, off: [0, 0, 0] }, fov: 52 }, to: { at: C, orbit: [0.85, 10.5, 2.2], look: { at: C, off: [0, 0, 0] }, fov: 50 } },
        on: [{ t: 0, do: 'fn', fn: () => { F.hide = true; self.hideStar(F); } }, { t: 0.3, do: 'card', title: mine ? 'YOU ARE A STAR' : `${name} IS A STAR`, sub: mine ? 'Everything you ate is burning.' : 'It ate more of the universe than you did.', dur: 2.4, style: 'cosmic', pos: 'low' },
          { t: 0.3, do: 'sfx', name: 'tier', vol: 0.8 }, { t: 2.5, do: 'shake', amt: 0.9 }],
        tick: (ctx, u) => { F.boost = 1.6; F.ball = 1; const fall = sstep(0.78, 1, u); F.bs = lerp(1.75, 2.15, sstep(0, 0.7, u)) * (1 - 0.72 * fall); F.heat = 0.15 + 0.85 * fall; } },
      // 3. SUPERNOVA
      { dur: 4.4, timeScale: 0.5, ease: 'expoOut', shake: 1.4, cam: { from: { at: C, orbit: [0.7, 9, 2.4], look: { at: C, off: [0, 0, 0] }, fov: 56 }, to: { at: C, orbit: [0.9, 60, 14], look: { at: C, off: [0, 0, 0] }, fov: 62 } },
        on: [{ t: 0, do: 'fade', to: 'white', alpha: 1, dur: 0.08 }, { t: 0, do: 'fn', fn: () => { F.ball = 0; self.startNova(F); novaSfx(g, S); try { g.fx.addShake(2); } catch (e) { /* none */ } } }, { t: 0.15, do: 'fade', to: 'none', dur: 1.6 },
          { t: 1.3, do: 'card', title: 'SUPERNOVA', sub: mine ? 'You burned brighter than everything you ever ate.' : 'Too bright to last.', dur: 2.6, style: 'cosmic', pos: 'low' }, { t: 0, do: 'haptic', ms: 120 }] },
      // 4. collapse: the light falls back in and a hole opens where the star was
      { dur: 4.0, timeScale: 0.6, ease: 'sine', shake: 0.3, cam: { from: { at: C, orbit: [1.1, 26, 6], look: { at: C, off: [0, 0, 0] }, fov: 56 }, to: { at: C, orbit: [1.3, 11, 2.6], look: { at: C, off: [0, 0, 0] }, fov: 50 } },
        on: [{ t: 0, do: 'fn', fn: () => { K.nova.fade(); self.startHole(F); droneSfx(g, 11, false); } }, { t: 0.6, do: 'caption', text: 'What was left fell inward, and kept falling.', dur: 3.0 }] },
      // 5. BLACK HOLE: everything that is left goes in - the things, the rivals, the stars of the sky
      { dur: 6.0, ease: 'sine', shake: 0.25, cam: { from: { at: C, orbit: [1.5, 15, 4.6], look: { at: C, off: [0, 0, 0] }, fov: 54 }, to: { at: C, orbit: [2.0, 9, 2.4], look: { at: C, off: [0, 0, 0] }, fov: 48 } },
        on: [{ t: 0, do: 'fn', fn: () => { self.startPull(F, far); self.consume(F, 4.6); F.vict = others.map((m) => self.grab(m, C)); F.vt = 0; F.sky = 0; } },
          { t: 0.4, do: 'card', title: 'BLACK HOLE', sub: 'Every star. Every galaxy. Everything.', dur: 2.8, style: 'cosmic', pos: 'low' },
          ...(rv ? [{ t: 1.9, do: 'caption', text: `${mine ? rv.name : 'You'} went in with the rest.`, dur: 2.2 }] : []),
          { t: 5.3, do: 'fade', to: 'black', alpha: 1, dur: 0.6 }] },
      // 6. the hole takes the screen
      { dur: 4.2, ease: 'in', shake: 0, cam: { from: { at: C, orbit: [2.0, 9, 2.4], look: { at: C, off: [0, 0, 0] }, fov: 48 }, to: { at: C, orbit: [2.25, 6.5, 1.5], look: { at: C, off: [0, 0, 0] }, fov: 44 } },
        on: [{ t: 0, do: 'fn', fn: () => { black(); K.pull.stop(); self.settle(F); } }, { t: 0.05, do: 'fade', to: 'none', dur: 0.7 }, { t: 0.9, do: 'caption', text: 'And then there was nothing at all.', dur: 2.4 }, { t: 3.3, do: 'fade', to: 'black', alpha: 1, dur: 0.8 },
          { t: 4.1, do: 'fn', fn: () => { if (o.cover) o.cover(); } }],
        tick: (ctx, u) => { const d = Math.hypot(g.camera.position.x - C.x, g.camera.position.y - C.y, g.camera.position.z - C.z); F.holeK = lerp(1, Math.max(1, 0.8 * d / (R * 1.15)), sstep(0.1, 0.8, u)); } },
    ];
    const sc = { id: o.story ? 'story-finale' : 'star-finale', letterbox: true, skippable: true, skipAfter: 1.5, shots, ctx: { actors: { hero: P, star: S }, msg: '' },
      onStart: () => { self.fin = F; self.log.push(['finale', mine ? 'player' : name, +(g.worldPct() * 100).toFixed(1)]); for (const m of g.monsters) { m.invuln = 1e6; if (m !== P && !m.isRemote) { F.br = F.br || []; F.br.push([m, m.brain]); m.brain = null; m.in.x = m.in.z = 0; m.in.breath = false; m.in.bite = false; } } self.hush(true); },
      onEnd: () => { try { if (o.cover) o.cover(); black(); self.hideStar(F); self.settle(F); self.consume(F, 0); self.endFinale(F); } catch (e) { console.error('star finale end', e); } } };
    return sc;
  }
  hideStar(F) { F.hide = true; const m = F.S; if (m.model && m.model.group) m.model.group.visible = false; m.in.x = m.in.z = 0; }
  startNova(F) { const N = this.kit.nova, C = F.C; N.grp.position.set(C.x, C.y, C.z); N.R = F.R; N.t = 0; N.fadeAt = undefined; N.grp.visible = true; F.nova = true; N.update(0); }
  startHole(F) { const H = this.kit.hole, C = F.C; H.grp.position.set(C.x, C.y, C.z); H.R = F.R * 1.15; H.t = 0; H.endT = undefined; H.grp.visible = true; F.hole = true; H.update(0); }
  startPull(F, far) { const S = this.kit.pull, C = F.C, R = F.R; S.spawnFn = far; S.to = () => C; S.size = () => 0.4 * R; S.t = 0; S.stopping = false; for (const s of S.s) S.spawn(s, Math.random() * 1.4); S.pts.visible = true; F.pull = true; }
  /** a kaiju the hole takes: it spirals in, shrinking */
  grab(m, C) { m.in.x = m.in.z = 0; m.vx = m.vz = 0; return { m, r: Math.hypot(m.x - C.x, m.z - C.z), a: Math.atan2(m.z - C.z, m.x - C.x), y: m.y, R: m.R }; }
  /** everything that is still there falls into the hole (dur seconds for the farthest; 0 = gone at once) and counts as consumed */
  consume(F, dur) {
    if (F.eaten) return; F.eaten = true; const g = this.g, C = F.C, ents = g.ents; if (!ents) return; const mon = { mouthPos: new THREE.Vector3(C.x, C.y, C.z) }, list = []; let far = 1;
    for (const k of KIND_LIST) { if (!k.batch) continue; for (const e of k.batch.list) if (e.alive && !e.abs) { list.push(e); const d = Math.hypot(e.x - C.x, e.z - C.z); if (d > far) far = d; } }
    for (const e of list) { try { if (dur > 0) ents.beginAbsorb(e, mon, 0.9 + (dur - 0.9) * Math.pow(Math.hypot(e.x - C.x, e.z - C.z) / far, 0.6)); else ents.remove(e); } catch (err) { /* a stand-in that cannot be carried: it stays, unseen in the void */ } }
    g.eatenMass = Math.max(g.eatenMass, g.progMass); this.log.push(['consumed', list.length]);
  }
  /** the state the finale leaves (also when it is skipped): no star, no rivals, a dark sky */
  settle(F) {
    const g = this.g; if (F.vt < 0) F.vict = g.monsters.filter((m) => m !== F.S && m.alive && !m.swallowed && !m.human).map((m) => this.grab(m, F.C));
    for (const v of F.vict) { const m = v.m; m.alive = false; m.swallowed = true; m.in.x = m.in.z = 0; if (m.model && m.model.group) m.model.group.visible = false; } F.vt = 2;
    this.skyDim(1); F.sky = 2;
  }
  skyDim(u) {
    const w = this.g.world; if (!w || !w.skyMat || !w.skyMat.uniforms.uStars) return; const U = w.skyMat.uniforms;
    if (!this.sky || this.sky.w !== w) this.sky = { w, st: U.uStars.value, ba: U.uBandAmt.value, ne: U.uNebAmt.value, dk: w.dustK, hk: w.haloK };
    const S = this.sky, k = 1 - u; U.uStars.value = S.st * k; U.uBandAmt.value = S.ba * k; U.uNebAmt.value = S.ne * k; w.dustK = (S.dk ?? 1) * k; w.haloK = (S.hk ?? 1) * k;
  }
  stepFinale(F, rdt) {
    const K = this.kit; if (!K) return; const C = F.C, R = F.R;
    // the star
    const B = K.ball, bu = B.material.uniforms; B.visible = F.ball > 0.01 && !F.done; K.flare.visible = B.visible;
    if (B.visible) { const p = 1 + 0.03 * Math.sin(this.t * 3.1); B.position.set(C.x, C.y, C.z); B.scale.setScalar(R * F.bs * p); bu.uT.value = this.t; bu.uOp.value = F.ball; bu.uHeat.value = F.heat;
      K.flare.position.set(C.x, C.y, C.z); K.flare.scale.set(R * F.bs * 9, R * F.bs * 0.9, 1); K.flare.material.opacity = (K.crown ? 0.22 : 0.55) * F.ball; if (K.crown) { K.crown.position.set(C.x, C.y, C.z); K.crown.scale.setScalar(R * F.bs * p / 0.11); K.crown.quaternion.copy(this.g.camera.quaternion); K.crown.material.uniforms.uA.value = F.ball * (0.55 + 0.6 * F.heat); } }
    if (K.crown) K.crown.visible = B.visible;
    if (F.hide && !F.done) { const on = F.ball > 0.01; K.corona.visible = K.spill.visible = on; if (on) { K.corona.position.set(C.x, C.y, C.z); K.corona.scale.setScalar(R * F.bs * 4.6); K.corona.material.opacity = K.crown ? 0.18 : 0.9; K.spill.position.set(C.x, C.y, C.z); K.spill.scale.setScalar(R * F.bs * 11); K.spill.material.opacity = (K.crown ? 0.10 : 0.3) + 0.3 * F.heat; } K.ground.visible = false; }
    if (F.nova) { K.nova.update(rdt); if (K.cloud) { const N = K.nova, t = N.t, out = 1 - sstep(N.fadeAt || 99, (N.fadeAt || 99) + 1.1, t); N.ring.material.uniforms.uOp.value *= 0.3; K.cloud.scale.setScalar(R * (1.5 + 30 * (1 - Math.exp(-t * 0.55)))); K.cloud.material.uniforms.uFade.value = 1.5 * sstep(0.25, 1.3, t) * out; K.veil.scale.setScalar(R * (1 + 15 * (1 - Math.exp(-t * 0.5)))); K.veil.material.uniforms.uFade.value = 0.9 * sstep(0.5, 1.6, t) * out; } }
    if (F.hole) { K.hole.R = R * 1.15 * F.holeK; K.hole.update(rdt); K.hole.disc2.quaternion.copy(this.g.camera.quaternion);
      /* while the hole grows over the picture its disc stays where it was and goes out: grown with it, the camera ended up inside it and half the screen was a grey slab */ const q = 1 - sstep(1.2, 2.6, F.holeK); K.hole.disc.scale.setScalar(1 / F.holeK); K.hole.disc2.scale.setScalar(0.6 / F.holeK); K.hole.disc.material.uniforms.uOp.value *= q; K.hole.disc2.material.uniforms.uOp.value *= q; K.hole.glow.material.opacity *= q; if (K.lens) { K.lens.material.uniforms.uFade.value = Math.min(1, K.hole.k * 1.3); K.hole.ball.visible = F.holeK > 1.5; K.hole.glow.material.opacity *= 0.35; } }
    if (F.pull) K.pull.update(rdt);
    // the kaiju that go in
    if (F.vt >= 0 && F.vt < 1) {
      F.vt = Math.min(1, F.vt + rdt / 4.2); const e = F.vt * F.vt;
      for (const v of F.vict) { const m = v.m, r = v.r * (1 - e), a = v.a + 5 * e; m.x = C.x + Math.cos(a) * r; m.z = C.z + Math.sin(a) * r; m.vx = m.vz = 0; if (m.model && m.model.group) { m.model.group.position.set(m.x, lerp(v.y, C.y - 0.5 * v.R * (1 - e), e), m.z); m.model.group.scale.setScalar(Math.max(1e-3, v.R * (1 - 0.97 * e))); m.model.group.rotation.y += rdt * 3 * e; } }
      if (F.vt >= 1) { for (const v of F.vict) { v.m.alive = false; v.m.swallowed = true; if (v.m.model && v.m.model.group) v.m.model.group.visible = false; } F.vt = 2; }
    }
    if (F.sky >= 0 && F.sky < 1) { F.sky = Math.min(1, F.sky + rdt / 4.6); this.skyDim(sstep(0, 1, F.sky)); }
  }
  /** the scene is over (played or skipped): only the black is left; the kit stays hidden until the next session */
  endFinale(F) {
    F.done = true; F.boost = 0; const K = this.kit; if (K) { for (const o of K.own) o.visible = false; if (K.crown) K.crown.visible = false; K.nova.grp.visible = false; K.hole.grp.visible = false; K.pull.pts.visible = false; } F.nova = F.hole = F.pull = false;
    if (F.br) for (const [m, b] of F.br) if (m.brain === null) m.brain = b;
    this.log.push(['finale end']);
  }
}
