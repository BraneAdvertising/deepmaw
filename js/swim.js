// DEEPMAW swimming. Every monster in every mode swims in a world with a sea (SwimSys below; the space tiers have none); story chapter 7 INTO THE DEEP sets up its own
// Swimmers (js/story_deep.js) and SwimSys stays out of it. A monster swims only when it carries a Swimmer in m.swim.
// * Swimmer: a monster in water deeper than about its own radius floats and swims (faster than wading), can DIVE (m.subm = hidden as soon as its head is under:
//   unseen by people, boats and fish, cannot be swallowed, eats nothing) and can strike from below with a SURFACING LUNGE that bursts out of the water, grabs the
//   prey above it and rams monsters. Monster.update hands it the vertical motion (hook marked STORY:water in monster.js).
//   DEEP DIVING (SwimSys swimmers, `free`): a dive first takes the whole body under (its measured top, spines included, below the surface), then the swimmer
//   holds its depth or sinks and rises under control (player: hold C / Space, pad D-pad down / up or A, touch SINK / RISE; moving forward also follows the camera
//   pitch a little; AI: a depth aim), down to the sea floor of its world; rising past the top surfaces. Chapter 7's own swimmers keep the old shallow dive.
// * UnderView: the look under the surface and the chase camera that follows a diving swimmer down. With `depth` (SwimSys): water colour, fog and light by the
//   camera's depth in REAL metres (turquoise shallows over sand, the sunlit blue, the twilight, the black of the midnight zone), the surface seen from below with
//   its bright window, light shafts and caustics near the surface, marine snow in the deep, the sea floor drawn where the island terrain stops, the sound
//   muffled and darker with depth. Without it (chapter 7, the title screen) the old fixed teal look.
// * DiveInput: C on the keyboard, D-pad down or a left-stick click on a gamepad, a DIVE thumb button on touch screens; holds for depth.
// * BREACH: a dived swimmer that keeps rising (player: hold Space / D-pad up or A / RISE; AI: an ambush from the deep; any swimmer a cut-scene films) builds speed
//   upward and, crossing the surface fast enough, launches up and out of the water (height and hang by size and speed: big bodies rise slower and hang longer), then
//   crashes back or lands on its feet on a shore. A cut-scene that films a swimmer (the endings) brings it up and holds it upright, treading water (SwimSys.tick).
// * The swim ANIMATION state (m.anim.sw: weight, depth, speed, climb, turn, stroke phase, upright, airborne) is written here every frame and read by the GLB poser
//   (js/kaijuAnim.js) and the procedural model (js/monsterModel.js); the whole body pitches with the climb and banks into turns (applyTransform hook).
import * as THREE from 'three';
import { SEA } from './world.js';
import { cruise, seaClear } from './farsea.js';   /* OPEN SEA */
import { clamp, damp, smoothstep, UNIT } from './util.js';
import { SWALLOW, wetReach } from './monster.js';
import { LO } from './model_fx.js';
import { CEIL_GLSL, UW, uwLook, uwOff } from './deepblue.js';   /* SEA: the light under water */
import { FerroxJets } from './ferrox_jets.js';

export const SWIM_IN = 1.1, SWIM_OUT = 0.95;   /* water depth, in body radii, where a monster starts / stops swimming */
const HEAD = 1.35;                              /* head height over the feet of a swimmer (pitched forward), in radii */
const TOP0 = 2.4, MARGIN = 0.08;                /* DEEP: top of the body over the feet in the swim pose (radii) until it is measured; how far under the surface the top stays */
/** live units per real metre in world w (the sea worlds keep real-metre depths in their own units) */
export const realU = (w) => (w && w.unit) || UNIT.u || 1;
const _v = new THREE.Vector3();
const TAU = Math.PI * 2;
/** per species: stroke rate (cycles per second at cruise for a ~10 m body), surface ride (feet under the surface, radii), pitch at the surface under way / dived, bank into turns.
 *  AFLOAT only the head shows (and what stands up from the back): the body lies just under the surface. hd: top of the head over the feet (radii); pI: the pitch at rest (- = the tail hangs);
 *  piv: height of the body's own axis, about which it pitches and rolls; keel: how far the belly is over the feet once the legs are folded (it may lie that much lower over the bed); tl: a long tail (see the pitch of a dive); cam: the lens this much closer (-: further) afloat */
const SPEC = { deepmaw: { f: 0.5, ride: 1.5, yg: 0.2, hd: 1.9, p0: -0.04, pI: -0.16, piv: 1.2, keel: 0.5, tl: 1, cam: -0.06, p1: 0.22, bank: 0.42, zeta: 0.3 }, ferrox: { f: 0.42, ride: 1.08, yg: -0.16, hd: 1.6, p0: -0.02, pI: -0.02, keel: 0, p1: 0.0, bank: 0.2, lie0: 1.4, lie1: 1.52, zeta: 0.42, plane: 0.06 }, gormaul: { f: 0.8, fd: 0.45, ride: 1.58, hd: 1.93, p0: -0.16, pI: -0.24, piv: 1.2, keel: 0.4, p1: 0.34, cg: 0.25, bank: 0.3, zeta: 0.3 }, skritch: { f: 1.05, ride: 0.9, yg: -0.1, hd: 1.25, p0: -0.24, pI: -0.34, piv: 0.8, keel: 0.3, tl: 1, cam: -0.04, p1: 0.2, bank: 0.36, zeta: 0.26 } };   /* ride: the float level (feet under the surface, radii): FERROX, heavy and lying level, shows least; fd: stroke rate dived when it differs (GORMAUL's breaststroke); zeta: the float spring's damping; plane: afloat, the bow-up pitch at cruise speed (default 0.1; FERROX planes like a hull, lying nearly flat: lie0); cg: pitch per unit of climb (default 0.6). GORMAUL's torso rises about 45 deg from hips to chest in its knuckle-walk rest pose: dived it pitches further forward (p1) to lie near level, and a climb or dive tips it only a little (cg) */
const swell = (x, z, t) => Math.sin(x * 0.011 + t * 0.6) * 0.32 + Math.sin(z * 0.017 - t * 0.5 + x * 0.004) * 0.26 + Math.sin((x + z) * 0.031 + t * 0.9) * 0.11;
/** BUOYANCY: the sea's swell height (world units) at x, z, the same as the water mesh's vertex shader (js/world.js WATER_VERT: swell, uVA / uVB, uMix) with the full height W.swA (the drawn surface goes flat for a giant, a floating body still rides);
 *  W.swO: where the origin of the pattern went at a scale swap, so that the swell under a swimmer goes on in phase; 0 without a sea */
export function seaH(W, x, z) { const U = W && W.waterMat && W.waterMat.uniforms; if (!U || !U.uAmp || !U.uVA) return 0; if (W.swO) { x -= W.swO.x; z -= W.swO.z; } const t = U.uTime.value, a = U.uVA.value || 1; let h = swell(x / a, z / a, t); const mx = U.uMix ? U.uMix.value : 0; if (mx > 0.002) { const b = U.uVB.value || a; h += (swell(x / b, z / b, t) - h) * mx; } return h * (W.swA ?? U.uAmp.value) + (W.shore ? W.shore.h(x, z, t) : 0); /* SHORE: the breaking waves (js/shore.js) */ }
const REAR = 1.02;   /* cut-scene: feet this many radii under the surface, body upright (chest and head out) */

export class Swimmer {
  constructor(m, g, o = {}) {
    this.m = m; this.g = g; this.player = !!o.player; this.open = o.open || 0; this.openK = o.openK || 0.8; this.base = m.speedMul; this.on = false; this.sub = false; this.dive = false; this.depthK = 0; this.pitch = 0;
    this.lunging = false; this.lungeCd = 0; this.apex = false; this.lungeN = 0; this.grabbed = 0; this.onStrike = o.onStrike || null; this.bubT = 0; this.lastSub = false;
    this.mul = !!o.mul;   /* SwimSys swimmers: the swim speed goes through m.swimK (Monster.speed); chapter 7's own set m.speedMul from `base` (its hunter tunes base) */
    this.free = this.mul;   /* DEEP: free depth control (SwimSys swimmers); chapter 7's keep the shallow dive */
    this.vin = 0; this.aimK = null; this.netY = null; this.vyS = 0; this.topK = TOP0; this.topT = 0; this.topM = null; this.topI = 0; this.ceilT = 0; this.hi = SEA; this.lo = -1e9;
    this.sp = SPEC[m.palKey] || SPEC.deepmaw; this.bank = 0; this.yawP = null; this.yawRate = 0; this.ph = Math.random() * TAU; this.w = 0; this.rear = 0; this.sceneUp = false; this.riseHeld = false; this.surge = 0; this.surgeT = 0; this.ambushT = 0; this.br = null; this.brW = 0; this.vMaxL = 1; this.lie = 0; this.wp = 0; this.wr = 0; this.heave = 0; this.hitP = 0; this.vP = 0; this.brake = 0; this.setK = 0; this.bobV = 0; this.fw = 0; this.fire = 0; this.pulse = 1; this.offY = 0; this.wet = false; this.calm = 1; this.hk = HEAD; this.jets = this.free && m.palKey === 'ferrox' ? new FerroxJets(this) : null;   /* FERROX: thruster pods, not strokes */
    this.A = { w: 0, dive: 0, v: 0, climb: 0, turn: 0, ph: 0, rear: 0, air: 0, burst: 0, sp: m.palKey }; if (m.anim) m.anim.sw = this.A;   /* the swim animation state (kaijuAnim.js, monsterModel.js) */
    if (m.swim && m.swim !== this) m.swim.dispose();   /* never two on one monster */
    m.swim = this; m.subm = false; m.swimK = 1;
    const grp = m.model && m.model.group; if (grp) grp.rotation.order = 'YXZ';
    const at = m.applyTransform; this._at = at; m.applyTransform = function () { at.call(this); const s = this.swim, g2 = this.model && this.model.group; if (s && g2 && (s.pitch || s.bank || s.lie || s.wp || s.wr || s.bobV)) { g2.rotation.order = 'YXZ'; g2.rotation.x = s.pitch + s.lie + s.wp; g2.rotation.z = s.bank + s.wr; if (s.pw > 0.001) { const o = s.pivot(this, _v); g2.position.x += o.x; g2.position.y += o.y; g2.position.z += o.z; } if (s.lie > 0.001) { const b = s.back(this); g2.position.x -= Math.sin(this.yaw) * b; g2.position.z -= Math.cos(this.yaw) * b; } g2.position.y += s.bobV; } };   /* the swim pose: pitched with the climb, banked into turns; a breach turns about the body's middle; afloat, the model alone rides the swell a little higher (bobV, floatStep: the camera follows m.y, so it does not rock with it) */
    const um = m.updateMouth; this._um = um; m.updateMouth = function () { um.call(this); const s = this.swim; if (s && (s.pitch || s.bank || s.lie || s.wp || s.wr)) s.tiltAnchors(this); };   /* the mouth (bite, beams) and chest follow the pitched body */
  }
  /** a body that lies forward turns about its feet, which would put FERROX's mouth 2.7 R ahead of the point the game eats, grabs and is hit around (m.x, m.z; the eat reach
   *  is about 1.4-1.8 R): things at its jaws were not eaten. The model (and with it the mouth) is drawn this much further back: its middle lies over that point, its jaws are where it eats */
  back(m) { return 1.5 * m.R * Math.sin(Math.min(this.lie, Math.PI / 2)); }
  /** how much the body turns about its own axis (SPEC piv; 1 R over the feet in a breach) instead of its feet */
  get pw() { return this.sp.piv ? Math.max(this.brW, this.w) : this.brW; }
  /** a swimmer pitches and rolls about its middle, not its feet: the offset of the feet for the current pitch and bank, world units (the rotation is Ry Rx Rz: js/monster.js applyTransform + the hook above) */
  pivot(m, out) { const c = (this.sp.piv || 1) * m.R * this.pw, p = this.pitch + this.lie + this.wp, b = this.bank + this.wr, fx = Math.sin(m.yaw), fz = Math.cos(m.yaw), f = -c * Math.cos(b) * Math.sin(p), s = c * Math.sin(b); out.set(fz * s + fx * f, c * (1 - Math.cos(b) * Math.cos(p)), -fx * s + fz * f); return out; }
  /** Monster.updateMouth placed the mouth and chest as if the body were level: turn them with the swim pitch and bank (and the breach pivot) */
  tiltAnchors(m) {
    const R = m.R, fx = Math.sin(m.yaw), fz = Math.cos(m.yaw), cp = Math.cos(this.pitch + this.lie + this.wp), sp = Math.sin(this.pitch + this.lie + this.wp), cb = Math.cos(this.bank + this.wr), sb = Math.sin(this.bank + this.wr), o = this.pw > 0.001 ? this.pivot(m, _v) : null;
    for (const P of [m.mouthPos, m.chest]) {
      const dx = P.x - m.x, dz = P.z - m.z, f = (dx * fx + dz * fz) / R, y = (P.y - m.y) / R; const s = (dx * fz - dz * fx) / R;   /* forward, up, side (the model's +x) (body frame, radii) */
      const s1 = s * cb - y * sb, yb = s * sb + y * cb, y2 = yb * cp - f * sp, f1 = yb * sp + f * cp - (this.lie > 0.001 ? this.back(m) / R : 0);   /* bank about the forward axis, then pitch about the side axis: the same order as the model's rotation (it had the bank's sign turned round: in a turn the mouth was up to 1 R beside the head) */
      P.set(m.x + (fx * f1 + fz * s1) * R, m.y + y2 * R + this.bobV, m.z + (fz * f1 - fx * s1) * R); if (o) P.add(o);
    }
  }
  dispose() { const m = this.m; if (this.jets) { this.jets.dispose(); this.jets = null; } if (m.swim === this) { m.swim = null; m.subm = false; } if (this._at) delete m.applyTransform; if (this._um) delete m.updateMouth; if (m.anim && m.anim.sw === this.A) m.anim.sw = null; if (this.zoomed && this.g.zoomK !== 1 && !(this.g.scale && this.g.scale.cin)) this.g.zoomK = 1; if (this.mul) m.swimK = 1; else m.speedMul = this.base; if (m.model && m.model.group) { m.model.group.rotation.x = 0; m.model.group.rotation.z = 0; } }
  speedK(k) { if (this.mul) this.m.swimK = k; else this.m.speedMul = this.base * k; }
  toggle() { this.dive = !this.dive; return this.dive; }
  /** feet height while swimming at the surface / fully dived, over sea bed height gnd */
  ySurf(R) { const rd = this.sp.ride + (this.sp.yg || 0) * clamp(1 - ((this.m.model && this.m.model.m) || 0) / 2, 0, 1); return SEA - (rd + (REAR - rd) * this.rear - 0.3 * this.fire * (1 - this.rear)) * R; }   /* species ride: the head out, the body under; upright in a cut-scene; a beam lifts the head clear of the water; yg: the young forms, with their long necks, lie that much deeper */
  /** STORY chapter 7 (o.open, metres): past the shallows the sea counts as deep enough for any body, so a monster that has outgrown the real sea bed can still swim and dive there.
      Open water starts at o.open m of depth, or o.openK x R (0.8: where a swimmer's feet would touch) for the biggest. */
  eff(R, gnd) { return this.open && SEA - gnd > Math.max(this.open, this.openK * R) ? Math.min(gnd, SEA - 2.3 * R) : gnd; }
  yDive(R, gnd) { gnd = this.eff(R, gnd); return Math.min(this.ySurf(R), Math.max(gnd + 0.15 * R, SEA - (this.free ? 1.75 : 2.15) * R)); }
  /** can this swimmer hide here (is the water deep enough to get the head under)? */
  canHide(R, gnd) { return this.yDive(R, gnd) + HEAD * R < SEA - 0.02 * R; }
  /** DEEP: the highest point of the body over its feet (units), measured on the posed model (skinned vertices, a rotating sample) every 1.2 s while under */
  measure(m) {
    const grp = m.model && m.model.group, R = m.R; if (!grp || !(R > 0)) return; if (this.topM !== m.model) { this.topM = m.model; this.topK = TOP0; }
    grp.updateMatrixWorld(true); const ms = []; let n = 0;
    grp.traverseVisible((o) => { if (o.isMesh && !o.isInstancedMesh && o.geometry && o.geometry.attributes.position && !(o.material && o.material.blending === THREE.AdditiveBlending)) { ms.push(o); n += o.geometry.attributes.position.count; } });
    if (!n) return; const step = Math.max(1, Math.ceil(n / (LO ? 1200 : 2600))), off = this.topI++ % step; let top = -Infinity;
    for (const o of ms) { const c = o.geometry.attributes.position.count; for (let i = off; i < c; i += step) { o.getVertexPosition(i, _v); o.localToWorld(_v); if (_v.y > top) top = _v.y; } }
    if (top > -Infinity) { const k = (top - m.y) / R + 0.04; this.topK = clamp(Math.max(k, this.topK * 0.97), 1.4, 3.2); }
  }
  /** Monster.update -> true when the swimmer owns the vertical motion this frame (else the normal walk / wade / jump code runs) */
  step(m, gnd, floorY, dt) { const r = this.step0(m, gnd, floorY, dt); this.animTick(m, dt); return r; }
  step0(m, gnd, floorY, dt) {
    const R = m.R, depth = SEA - this.eff(m.R, gnd); this.lungeCd = Math.max(0, this.lungeCd - dt);
    { const w = this.g.world; if (!w || w.mode === 'space' || w.hasSea === false) { this.lunging = false; this.leave(m); return false; } }   /* the space tiers have no sea */
    this.ambushT = Math.max(0, this.ambushT - dt); if (this.sceneUp && !(this.g.cine && this.g.cine.active)) this.sceneUp = false; this.rear = damp(this.rear, this.sceneUp && this.on && !this.br && !this.lunging ? 1 : 0, 2.5, dt);
    if (this.br) return this.breachStep(m, gnd, floorY, dt);
    if (this.lunging) return this.lungeStep(m, gnd, floorY, dt);
    if (m.downed > 0 && this.on && this.free && this.sub && m.y < SEA - 3 * R) { m.y = Math.max(m.y - 0.12 * R * dt, gnd + 0.2 * R); m.vy = 0; m.air = false; this.vyS = 0; this.speedK(1); return true; }   /* knocked out in the deep: it hangs there (the walk code would put it at the surface) */
    if (m.stompState === 1 || m.vy > 0 || m.downed > 0) { this.leave(m); return m.stompState === 1 || m.vy > 0 ? (this.wet = false) : this.settleOut(m, floorY, dt); }   /* a jump / stomp / knock-down plays by the normal rules */
    this.on = this.on ? depth > SWIM_OUT * R : depth > SWIM_IN * R;
    if (!this.on) { this.leave(m); return this.settleOut(m, floorY, dt); }
    this.wet = true;
    if (this.free) this.stepFree(m, gnd, dt);
    else {
      // dive or float
      const want = this.dive ? 1 : 0; this.depthK = damp(this.depthK, want, this.dive ? 1.6 : 2.4, dt);
      const ys = this.ySurf(R), yd = this.yDive(R, gnd), bob = Math.sin(m.anim.t * 1.3 + m.id) * 0.04 * R * (1 - this.depthK), ty = ys + (yd - ys) * this.depthK + bob;
      m.y += (ty - m.y) * (1 - Math.exp(-5 * dt)); m.vy = 0; m.air = false;
      this.sub = this.depthK > 0.5 && m.y + this.headK() * R < SEA - 0.02 * R; m.subm = this.sub;
      // a submerged swimmer that bites strikes from below
      if (this.sub && m.in.bite) { m.in.bite = false; this.lunge(); }
      const spd = Math.hypot(m.vx, m.vz); this.pitch = damp(this.pitch, this.sub ? 0.3 + 0.08 * clamp(spd / (0.5 * R + 1), 0, 1) : this.afloatPitch(spd / R), 4, dt);
    }
    this.speedK((this.sub ? 1.6 : 1.35) * cruise(this, m, dt));   /* OPEN SEA: a long straight swim picks up speed (js/farsea.js) */
    if (this.sub !== this.lastSub) { this.lastSub = this.sub; if (this.sub) this.gurgle(); else if (this.g.waterfx) this.g.waterfx.splash(m.x, m.z, R * 0.7, 0.5); }
    this.bubbles(dt);
    return true;
  }
  /** the head's top over the feet (radii): SPEC hd afloat, HEAD for a level diver and on land; never in a jump (js/water_fx.js watches it cross the surface) */
  headK() { return this.hk; }
  afloatPitch(v) { const sp = this.sp; return sp.pI + (sp.p0 - sp.pI) * smoothstep(0, 0.9, v); }   /* at rest the tail hangs, under way the body levels out */
  /** out of its depth (or knocked down): the swimmer lies lower in the water than the wading rule stands it (js/water_fx.js wadeFloor): the difference is walked off, not jumped */
  settleOut(m, floorY, dt) {
    if (this.wet) { this.wet = false; this.offY = m.y - floorY; }
    if (Math.abs(this.offY) < 0.01 * m.R) { this.offY = 0; return false; }
    this.offY = damp(this.offY, 0, 3.5, dt); m.y = floorY + this.offY; m.vy = 0; m.air = false; return true;
  }
  /** DEEP: the vertical swim. hi: the highest level at which the whole body is under (or the floor where the sea is too shallow for that), lo: just over the floor */
  stepFree(m, gnd, dt) {
    const R = m.R, ys = this.ySurf(R), lo = gnd + (this.dive ? 0.2 : 0.05 - this.sp.keel) * R, hi = Math.max(gnd + 0.2 * R, SEA - (this.topK + MARGIN) * R); this.lo = lo; this.hi = hi;
    this.topT -= dt; if ((this.dive || this.sub) && this.topT <= 0 && m.y > hi - R) { this.topT = 1.2; this.measure(m); }   /* measured near the top only: deeper down the pose may pitch more, nothing there can break the surface */
    const vMax = Math.max(0.6 * R, 0.75 * m.speed()), vPl = Math.max(2.4 * R, vMax);   /* held sink / rise; the plunge under and the climb back up are quick at every size */
    this.vMaxL = vMax; let vd;
    if (this.sceneUp && this.dive && this.netY === null) { this.dive = m.y < ys - 0.5 * R; }   /* a cut-scene films it: come up (a breach from the deep, see surgeStep) */
    if (!this.dive) { this.ceilT = 0; vd = null; }   /* afloat: the buoyancy spring (floatStep) */
    else if (m.y > hi + 0.02 * R) { vd = clamp((hi - m.y) * 5, -vPl, 0); this.ceilT = 0; }   /* taking the whole body under */
    else {
      if (this.netY !== null) vd = clamp((clamp(this.netY, lo, hi) - m.y) * 3, -vPl, vPl);   /* the other PC's monster: its depth */
      else if (!this.player && this.aimK !== null) vd = clamp((hi + (lo - hi) * clamp(this.aimK, 0, 1) - m.y) * 1.5, -vMax, vMax);   /* AI: a depth aim, 0 just under .. 1 at the floor */
      else vd = m.breathOn || m.nukeT > 0 || m.nukeFire > 0 ? 0 : clamp(this.vin, -1, 1) * vMax;   /* MOVES: a diver hovers while it fires */
      if (this.player && this.vin > 0.3 && m.y >= hi - 0.03 * R) { this.ceilT += dt; if (this.ceilT > 0.3) { this.dive = false; this.ceilT = 0; } } else this.ceilT = 0;   /* rising on past the top: surface */
    }
    let y = this.surgeStep(m, hi, ys, dt); if (this.br) return;
    if (y === null && vd === null) y = this.floatStep(m, ys, vPl, dt);
    else if (y === null) { this.vyS = damp(this.vyS, vd, 5, dt); y = m.y + this.vyS * dt; if (this.dive && m.y <= hi + 0.02 * R && y > hi) { y = hi; if (this.vyS > 0) this.vyS = 0; } }
    if (y < lo) { y = Math.min(lo, Math.max(y, m.y) + 6 * R * dt); if (this.vyS < 0) this.vyS = 0; }   /* the sea floor (a steep wall lifts the body over a few frames, never in one jump) */
    m.y = y; m.vy = 0; m.air = false;
    const head = m.y + this.headK() * R; this.sub = head < SEA - 0.02 * R && (this.dive || head < SEA - 0.4 * R); m.subm = this.sub;   /* hidden as soon as the head is under */
    this.depthK = damp(this.depthK, this.dive ? 1 : 0, 3, dt);
    if (this.sub && m.in.bite) { m.in.bite = false; if (!this.snap() && m.y > SEA - 4.5 * R) this.lunge(); }   /* a bite under water snaps at what is in front; with nothing there, near the surface, it bursts out */
    const spd = Math.hypot(m.vx, m.vz), vk = clamp(this.vyS / vMax, -1, 1), SP = this.sp, dk = smoothstep(0.1, 0.9, this.depthK); let pt = SP.p1 + 0.08 * clamp(spd / (0.5 * R + 1), 0, 1) - (SP.cg || 0.6) * vk;
    if (this.surge > 0.05) pt = pt * (1 - this.surge) - 1.0 * this.surge;   /* surging up for a breach: nose up */
    else if (m.y > hi - 0.6 * R) pt = clamp(pt, -0.15, 0.45);   /* near the top the body stays almost level: no nose or tail through the surface */
    if (SP.tl && this.dive && m.y <= hi + 0.02 * R && !(this.surge > 0.05)) pt = Math.min(pt, 0.25 + (hi - m.y) / (3.6 * R));   /* going down from just under the surface: the nose tips only as far as the water over the long tail allows (SKRITCH's tail came 1 R out of the sea) */
    pt = pt * dk + (1 - dk) * (this.afloatPitch(spd / R) - (SP.plane || 0) * clamp(spd / (1.5 * R + 1e-4), 0, 1.3) - (SP.cg || 0.6) * 0.5 * (this.dive ? vk : 0) - 0.12 * this.fire);   /* afloat: along the surface; going under, the nose leads */
    pt = pt * (1 - this.rear);   /* upright for a cut-scene */
    this.pitch = damp(this.pitch, clamp(pt, -1.1, 1.0), this.surge > 0.05 ? 5 : 3, dt);
  }
  /** BUOYANCY: afloat, the body rides a damped spring toward its float level plus the swell under it (sampled at five points: heave, pitch and roll with the slope,
   *  less for a big body). A drop in (from land, a breach, a hit, a stop after a sprint) overshoots, sinks a little and settles. The new height */
  floatStep(m, ys, vPl, dt) {
    const R = m.R, W = this.g.world, fx = Math.sin(m.yaw), fz = Math.cos(m.yaw), lg = Math.log10(Math.max(0.3, R / realU(W))), sp = this.sp;
    const h0 = seaH(W, m.x, m.z), hF = seaH(W, m.x + fx * 0.9 * R, m.z + fz * 0.9 * R), hB = seaH(W, m.x - fx * 0.9 * R, m.z - fz * 0.9 * R), hR = seaH(W, m.x + fz * 0.6 * R, m.z - fx * 0.6 * R), hL = seaH(W, m.x - fz * 0.6 * R, m.z + fx * 0.6 * R);
    const rk = clamp(1.25 - 0.22 * lg, 0.25, 1) * (1 - this.rear), heave = (2 * h0 + hF + hB + hR + hL) / 6; this.heave = heave;
    /* READABLE AT ANY SIZE: the swell's real height stops growing past a ~120 m body (js/world.js updateWaterScale), so a giant's true heave is a few hundredths of
       its radius. The model (not m.y, which the chase camera follows) rides it up to 3.5x higher, in phase with the swell, so the bob reads at a glance while the camera stays steady */
    const U = W && W.waterMat && W.waterMat.uniforms, aS = U && U.uAmp ? 0.69 * (W.swA ?? U.uAmp.value) : 0, gk = aS > 1e-6 ? clamp(0.045 * R / aS, 1, 3.5) : 1;
    this.fw = damp(this.fw, 1 - this.rear, 2, dt); this.bobV = damp(this.bobV, (gk - 1) * heave * this.fw, 6, dt);
    this.wp = damp(this.wp, -Math.atan2(hF - hB, 1.8 * R) * rk * Math.sqrt(gk), 2.5, dt); this.wr = damp(this.wr, Math.atan2(hR - hL, 1.2 * R) * rk * Math.sqrt(gk), 2.5, dt);   /* the body follows the swell's slope */
    const v = Math.hypot(m.vx, m.vz) / R, hk = m.anim ? m.anim.hit || 0 : 0; if (hk > this.hitP + 0.3) this.vyS -= 0.7 * R * Math.min(1, hk); this.hitP = hk;   /* a blow pushes it under a little */
    this.setK = Math.max(0, this.setK - dt / 7);   /* after a fall into the sea (breach, lunge): the spring rings longer, so the settle (dip, pop up, smaller dip) still shows once the crash splash has gone */
    this.calm = Math.max(0, this.calm - dt / 3); const ck = Math.min(1, 1.5 * this.calm);   /* the first seconds afloat (the entrance leaves it standing higher): it sinks to its level without a plunge that takes head and lens under */
    const tgt = ys + heave + 0.03 * R * clamp(v / 1.5, 0, 1.3) * (1 - this.rear), T = clamp(1.1 + 0.45 * lg, 1.0, 3.2) * (1 + 0.25 * this.setK), om = (TAU / T) * (1 - 0.35 * ck), z = (sp.zeta || 0.3) * (1 - 0.6 * this.setK) * (1 - ck) + ck;   /* the bow lifts at speed */
    this.vyS += (om * om * (tgt - m.y) - 2 * z * om * this.vyS) * dt; this.vyS = clamp(this.vyS, -1.5 * vPl, vPl);
    return m.y + this.vyS * dt;
  }
  leave(m) { if (this.on || this.sub || this.depthK > 0) { this.on = false; this.sub = false; m.subm = false; this.depthK = 0; this.lastSub = false; this.vyS = 0; this.ceilT = 0; this.surge = 0; this.surgeT = 0; } this.pitch = damp(this.pitch, 0, 4, 1 / 30); this.bank = damp(this.bank, 0, 5, 1 / 30); this.speedK(1); }
  /** UNDER WATER: a bite at a rival or a sea beast in front (above, below too): a dart at it, then the jaws. False: nothing in reach (then a bite is a lunge) */
  snap() {
    const m = this.m, g = this.g, R = m.R; if (m.cd.bite > 0) return this.snapT > g.t; const fx = Math.sin(m.yaw), fz = Math.cos(m.yaw); let best = null, bd = 1e9;
    for (const o of g.monsters) {
      if (o === m || !o.alive || o.intro > 0 || o.swallowed || !wetReach(m, o, 2.6, 0.8)) continue; if (!o.subm && o.y + 0.9 * o.R > SEA && m.y > SEA - 4.5 * R) continue;   /* it floats overhead: burst up at it */
      const dx = o.x - m.x, dz = o.z - m.z, d = Math.hypot(dx, dz) || 1; if ((dx * fx + dz * fz) / d < 0.1 && d > 0.5 * R) continue; if (d < bd) { bd = d; best = o; }
    }
    const mp = m.mouthPos, sl = g.sealife, hit = sl && sl.bitten ? sl.bitten(m, mp.x + fx * 0.5 * R, mp.y, mp.z + fz * 0.5 * R, 1.3 * R) : null;   /* the giants of the deep (js/leviathan.js) */
    if (!best && !hit) return false;
    if (best) { const dx = best.x - m.x, dz = best.z - m.z, d = Math.hypot(dx, dz) || 1; m.yaw += clamp(Math.atan2(Math.sin(Math.atan2(dx, dz) - m.yaw), Math.cos(Math.atan2(dx, dz) - m.yaw)), -0.6, 0.6); m.kx += dx / d * R * 2.6; m.kz += dz / d * R * 2.6; this.vyS += clamp((best.y + 0.9 * best.R - m.y - 0.9 * R) * 3, -3 * R, 3 * R); }
    m.bite(); this.snapT = g.t + 1.2; if (hit && !(m.cd.bite > 0)) m.cd.bite = m.cdMax.bite;
    { const wf = g.waterfx; if (wf && wf.bubbles) wf.bubbles(mp.x, mp.y, mp.z, R * 0.55, 14, fx * R, R * 0.6, fz * R); }
    return true;
  }
  /** burst up and forward out of the water */
  lunge(push = 1) {
    const m = this.m, R = m.R, g = this.g; if (this.lunging || this.lungeCd > 0 || !this.on || m.stun > 0 || m.intro > 0) return false;
    if (this.free && m.y < SEA - 4.5 * R) { if (this.player || this.netY !== null || !this.sub) return false; this.ambushT = 3; this.lungeCd = 3; return true; }   /* DEEP: too deep for one burst: an AI rises fast from the deep and BREACHES under its prey (surgeStep) */
    this.lunging = true; this.apex = false; this.lungeCd = 2.4; this.lungeN++; this.grabbed = 0; this.dive = false; this.depthK = 0; this.sub = false; m.subm = false; this.lastSub = false; this.vyS = 0;
    this.G = 8 * R + 20; const h = Math.max(0.7 * R, SEA + 0.45 * R - m.y); m.vy = Math.sqrt(2 * this.G * h);
    const fx = Math.sin(m.yaw), fz = Math.cos(m.yaw); m.kx += fx * R * 5.5 * push; m.kz += fz * R * 5.5 * push; m.dashT = Math.max(m.dashT || 0, 0.45);
    { const wf = g.waterfx; if (wf && m.y + HEAD * R > SEA - 0.6 * R) wf.splash(m.x + fx * 0.8 * R, m.z + fz * 0.8 * R, R * 1.1, 1.3); else if (wf && wf.bubbles) wf.bubbles(m.x + fx * 0.4 * R, m.y + 0.9 * R, m.z + fz * 0.4 * R, R * 0.9, 30, fx * R * 1.5, R * 2, fz * R * 1.5); }   /* the push-off: a splash only when the head is near the surface; from deeper down a burst of bubbles (js/water_fx.js finds the breach itself as the head comes out) */
    g.sfx('roar', m.x, m.z, 0.9, R, m); if (m.isPlayer && g.fx) g.fx.addShake(0.5);
    return true;
  }
  lungeStep(m, gnd, floorY, dt) {
    const R = m.R; m.vy -= this.G * dt; m.y += m.vy * dt; m.air = true; m.subm = false;
    this.pitch = damp(this.pitch, m.vy > 0 ? -0.45 : 0.35, 7, dt);
    if (!this.apex && m.y > SEA - 0.5 * R) { this.apex = true; this.strike(); }
    const deep = SEA - gnd > SWIM_OUT * R, rest = deep ? this.ySurf(R) : floorY;
    if (m.vy < 0 && m.y <= rest) { const vIn = -m.vy; m.y = rest; m.vy = 0; m.air = false; this.lunging = false; this.on = deep; if (deep && this.free) { this.vyS = -Math.min(0.3 * vIn, 1.2 * R); this.setK = 1; } if (this.g.waterfx && deep) this.g.waterfx.splash(m.x, m.z, R * 1.2, 1.2); else if (!deep) m.land(8); }
    return true;
  }
  /** BREACH tuning for this body: the time to the top of the leap (bigger: heavier, slower, a longer hang) and the rise of the feet at full speed (size-scaled) */
  bTune(m) { const R = m.R, lg = Math.log10(Math.max(0.3, R / realU(this.g.world))), tUp = clamp(0.5 + 0.14 * lg, 0.45, 1.25), H = (3.4 - 0.6 * clamp(lg - 1, 0, 4)) * R * (this.sp === SPEC.ferrox ? 0.8 : 1), G = 2 * H / (tUp * tUp); return { tUp, H, G, vB: G * tUp, run: 2.6 * R }; }
  /** a dived swimmer rising on with intent (held rise, an AI ambush, a cut-scene) builds speed toward the breach speed; crossing the top fast enough launches it.
   *  The new height (or null: not surging, the normal vertical swim runs) */
  surgeStep(m, hi, ys, dt) {
    const R = m.R, want = this.on && this.netY === null && m.y < hi + 0.02 * R && (this.sceneUp ? m.y < ys - 0.5 * R : this.ambushT > 0 ? true : this.player && this.dive && this.riseHeld);
    this.surgeT = want ? this.surgeT + dt : 0; if (!want || this.surgeT < (this.player && !this.sceneUp ? 0.15 : 0)) { this.surge = damp(this.surge, 0, 4, dt); return null; }
    const B = this.bTune(m), aB = (B.vB * B.vB) / (2 * B.run) * (this.sceneUp ? 1.8 : 1); this.vyS = Math.min(B.vB, Math.max(this.vyS, 0) + aB * dt); this.surge = damp(this.surge, clamp(this.vyS / (0.5 * B.vB), 0, 1), 6, dt);
    const y = m.y + this.vyS * dt; if (y < hi) return y;
    if (this.vyS >= 0.4 * B.vB && !this.sceneUp) { m.y = Math.max(m.y, hi); this.launch(m, this.vyS, B); return y; }   /* out of the water (not in a cut-scene: an ending films its beam from the surface, it must not fall back under) */
    this.dive = false; this.vyS = Math.min(this.vyS, 2 * R); return y;   /* not fast enough: it just surfaces */
  }
  /** out of the water: the leap (strike at the top for an ambush), the roar, the camera's emphasis */
  launch(m, v, B) {
    const R = m.R, g = this.g, fx = Math.sin(m.yaw), fz = Math.cos(m.yaw), k = clamp(v / B.vB, 0, 1);
    v = Math.sqrt(2 * B.G * Math.max(0, SEA - m.y + (0.35 + 0.65 * k) * B.H));   /* launched from the ceiling (the whole body still under): enough speed for the feet to clear the surface by up to H */
    this.br = { G: B.G, v0: v, t: 0, apex: false, k, side: Math.random() < 0.5 ? -1 : 1, strike: this.ambushT > 0 || (this.player && !this.sceneUp && k > 0.6) }; this.ambushT = 0; this.dive = false; this.depthK = 0; this.sub = false; m.subm = false; this.lastSub = false; this.surge = 1; this.surgeT = 0; this.vyS = 0;
    m.vy = v; m.air = true; m.kx += fx * R * 1.6 * k; m.kz += fz * R * 1.6 * k; this.brN = (this.brN || 0) + 1;
    const wf = g.waterfx; if (wf && typeof wf.breach === 'function') wf.breach(m, v); else if (wf && wf.splash) wf.splash(m.x + fx * 0.6 * R, m.z + fz * 0.6 * R, R * (0.9 + 0.6 * k), 0.9 + 0.6 * k);   /* water effects (js/water_fx.js): its breach() when it has one */
    if (k > 0.5) { m.roarT = Math.max(m.roarT || 0, 0.9 * B.tUp + 0.4); g.sfx('roar', m.x, m.z, 0.7 + 0.3 * k, R, m); }
    if (m.isPlayer) { if (g.fx) g.fx.addShake(0.35 + 0.5 * k); const F = g.hud && g.hud.feel; if (F && F.kick) F.kick(0.05 * k); try { if (typeof window !== 'undefined' && window.dmHaptic) window.dmHaptic(30); } catch (e) { /* none */ } }
  }
  /** the leap: a long, heavy arc (a little hang at the top), nose up on the rise and over and down after it; back into the sea with a crash, or onto a shore on its feet */
  breachStep(m, gnd, floorY, dt) {
    const R = m.R, b = this.br, g = this.g; b.t += dt; m.air = true; m.subm = false; this.sub = false; this.on = true;
    const hang = 0.5 + 0.5 * clamp(Math.abs(m.vy) / (0.35 * b.v0), 0, 1); m.vy -= b.G * hang * dt; m.y += m.vy * dt;
    const deep = SEA - gnd > SWIM_OUT * R, hv = Math.hypot(m.vx + m.kx, m.vz + m.kz), ang = Math.atan2(m.vy, Math.max(0.9 * R, hv)), land = !deep && m.vy < 0;
    this.pitch = damp(this.pitch, land ? 0 : clamp(-ang * 1.15 + (b.apex ? 0.35 : 0), -1.3, 1.3), land ? 6 : b.apex ? 5 : 4, dt);   /* nose up out of the water, over the top and nose down back in, an arc (a whale's breach) */ this.brW = damp(this.brW, land ? 0 : 1, 6, dt);
    if (!b.apex && m.vy <= 0) { b.apex = true; if (b.strike) this.strike(); }
    if (m.isPlayer && !(g.scale && g.scale.cin)) { const zk = 1 + 0.3 * b.k * Math.sin(Math.PI * clamp(b.t / (2.2 * this.bTune(m).tUp), 0, 1)); g.zoomK = zk; this.zoomed = true; }   /* the camera pulls back over the leap */
    const rest = deep ? this.ySurf(R) : floorY;
    if (m.vy < 0 && m.y <= rest) {
      const vIn = -m.vy; m.y = rest; m.air = false; this.br = null; this.surge = 0; if (this.zoomed) { if (!(g.scale && g.scale.cin)) g.zoomK = 1; this.zoomed = false; }
      if (deep) { this.on = true; this.vyS = -Math.min(0.35 * vIn, 1.6 * R); this.setK = 1; m.vy = 0; if (!(g.waterfx && typeof g.waterfx.breach === 'function') && g.waterfx && g.waterfx.splash) g.waterfx.splash(m.x, m.z, R * (1.1 + 0.4 * b.k), 1.1 + 0.4 * b.k); g.sfx('splash', m.x, m.z, 0.6 + 0.4 * b.k, R); if (m.isPlayer && g.fx) g.fx.addShake(0.4 + 0.6 * b.k); }
      else { this.on = false; m.vy = 0; this.brW = 0; m.land(Math.max(8, vIn)); }
    }
    return true;
  }
  /** the swim animation state for the posers (m.anim.sw), the stroke phase, the bank into turns */
  animTick(m, dt) {
    const A = this.A, R = m.R, on = (this.on || this.lunging || this.br) && !(m.downed > 0) ? 1 : 0; if (m.anim && m.anim.sw !== A) m.anim.sw = A;
    this.w = damp(this.w, on, on ? 3.2 : 2.6, dt); if (!this.br) this.brW = damp(this.brW, 0, 5, dt);
    let yr = 0; if (this.yawP !== null) { let d = m.yaw - this.yawP; d -= Math.round(d / TAU) * TAU; yr = d / Math.max(dt, 1e-3); } this.yawP = m.yaw; this.yawRate = damp(this.yawRate, clamp(yr, -3, 3), 5, dt);
    const v = Math.hypot(m.vx, m.vz) / Math.max(1e-4, R), lg = Math.log10(Math.max(0.3, R / realU(this.g.world))), sz = clamp(1.25 - 0.2 * (lg - 1), 0.5, 1.45), sp = this.sp;
    const burst = Math.max(this.surge, this.br ? 1 - clamp(this.br.t / 0.5, 0, 1) : 0, this.lunging ? 1 : 0), f = (sp.fd ? sp.f + (sp.fd - sp.f) * smoothstep(0.2, 0.8, this.depthK) : sp.f) * sz * (0.4 + 0.6 * clamp(v / 1.1, 0, 1.5)) * (1 + 0.9 * burst) * (1 - 0.25 * this.rear);
    this.ph += TAU * f * dt; if (this.ph > 1e4) this.ph -= TAU * 1000;
    if (this.jets) this.jets.update(m, dt);
    const tb = on && !this.br && !this.lunging ? -clamp(this.yawRate * 0.35, -1, 1) * sp.bank * (0.5 + 0.5 * this.depthK) * (1 - this.rear) : 0, drift = on ? Math.sin(this.ph * 0.25 + m.id) * 0.03 * (1 - clamp(v, 0, 1)) * (1 - this.rear) : 0;
    const roll = this.br && this.br.apex ? this.br.side * (0.35 + 0.45 * this.br.k) : 0;   /* falling back: onto one side */
    const slam = this.jets && on && m.anim ? (m.anim.swipe || 0) * (m.anim.swipeSide || 1) * 0.5 : 0;   /* FERROX's arms are locked back: its swipe rolls the whole armoured body into the blow */
    this.bank = damp(this.bank, tb + drift + roll + slam, this.br ? 2.5 : slam ? 9 : 3, dt);
    { const L0 = sp.lie0 || 0, L1 = sp.lie1 || L0, lieT = L0 || L1 ? (L0 + (L1 - L0) * smoothstep(0.1, 0.9, this.depthK)) * (this.free && this.on && !this.br && !this.lunging ? 1 : 0) * (1 - this.rear) - (this.jets && this.on && !this.sub && !this.br && (m.breathOn || m.nukeT > 0 || m.nukeFire > 0) ? 0.1 : 0) : 0;   /* FERROX fires with its head lifted a little further, so that the beam leaves its mouth above the water */ this.lie = damp(this.lie, lieT, 2.5, dt); }   /* a biped body (FERROX) lies forward along the water: its base swim attitude */
    if (!(this.on && this.free && !this.dive && !this.br)) { this.wp = damp(this.wp, 0, 3, dt); this.wr = damp(this.wr, 0, 3, dt); this.bobV = damp(this.bobV, 0, 4, dt); this.fw = damp(this.fw, 0, 4, dt); }   /* off the swell: level again */
    this.brake = damp(this.brake, on ? clamp((this.vP - v) / Math.max(dt, 1e-3) / 1.2, 0, 1) : 0, 5, dt); this.vP = v;   /* slowing down: the fins flare */
    A.w = this.w; A.dive = (A.dive || 0) + clamp(this.depthK - (A.dive || 0), -2.5 * dt, 4 * dt);   /* a diver that runs aground loses its depth at once (leave): the pose follows over 0.4 s, it does not snap */
     A.brake = this.brake; A.v = v; A.climb = this.br ? clamp(m.vy / Math.max(1e-4, this.br.v0), -1, 1) : clamp(this.vyS / Math.max(1e-4, this.vMaxL), -1, 1) * (this.surge > 0.05 ? 1 : 0.6); A.turn = clamp(this.yawRate / 1.2, -1, 1);
    this.fire = damp(this.fire, this.on && !this.dive && !this.br && !this.lunging && (m.breathOn || m.nukeT > 0 || m.nukeFire > 0 || m.sky) ? 1 : 0, 6, dt); A.fire = this.fire;   /* afloat, a beam: the head comes up out of the water first */
    this.hk = damp(this.hk, on && this.on && !this.dive && !this.br && !this.lunging ? sp.hd : HEAD, 4, dt);
    this.pulse = on && this.on ? 1 + (this.jets ? 0 : 0.14 * clamp(v, 0, 1) * Math.cos(2 * this.ph + 0.6)) : 1;   /* the speed surges with every beat of the tail / pull of an arm (Monster.update) */
    A.ph = this.ph; A.rear = this.rear; A.air = damp(A.air, this.br || this.lunging ? 1 : 0, 6, dt); A.burst = burst; A.sz = sz;
  }
  /** a cut-scene films this swimmer (SwimSys.tick: the endings): come up, from the deep with a breach, and tread water upright until the scene is over */
  sceneRise() { if (this.sceneUp || !(this.on || this.dive)) return false; this.sceneUp = true; const m = this.m, R = m.R; { const d0 = Math.max(this.topK + 0.6, 2.4) * R; if (this.free && this.dive && m.y < SEA - d0) { m.y = Math.max(m.y, SEA - d0, this.lo); this.vyS = 0; } } return true; }   /* far down: start from a few body lengths under (the scene opens on a cut) */
  /** the top of the lunge: snatch what floats over and in front of the swimmer, ram monsters */
  strike() {
    const m = this.m, g = this.g, R = m.R, fx = Math.sin(m.yaw), fz = Math.cos(m.yaw), cx = m.x + fx * 1.1 * R, cz = m.z + fz * 1.1 * R, rr = 2.3 * R; let budget = 14, n = 0;
    g.ents.query(cx, cz, rr + 30, (e) => {
      if (budget <= 0 || !e.alive || e.abs || e.indoor) return; const d = Math.hypot(e.x - cx, e.z - cz); if (d > rr + Math.min(e.r || 0, R) * 0.5) return;
      if (e.size > m.maxSize || e.size < m.minSize || e.k.ai === 'jet') return; if (e.y > SEA + 2.6 * R || e.y + e.size < SEA - 1.2 * R) return;
      budget--; n++; m.grab(e);
    });
    this.grabbed += n;
    if (g.sealife && g.sealife.lev) g.sealife.lev.struck(m, m.x + fx * 1.1 * R, m.y + 0.7 * R, m.z + fz * 1.1 * R, 1.4 * R, 1.5, 'lunge');   /* the hunters of the sea */
    for (const o of g.monsters) {
      if (o === m || !o.alive || o.intro > 0 || o.swallowed || o.human) continue; const dx = o.x - m.x, dz = o.z - m.z, d = Math.hypot(dx, dz); if (d > 1.9 * R + 0.8 * o.R) continue;
      if ((dx * fx + dz * fz) / (d || 1) < 0.1) continue;
      if (this.player && m.R >= SWALLOW * o.R && (!o.subm || wetReach(m, o, 1.3, 0.8))) { g.swallow(m, o); continue; }   /* the hero's ambush swallows a small rival whole; an AI's lunge only rams */
      o.hurt(m, 0.06 * Math.min(m.mass, o.mass * 2), 'ram', dx, dz); o.stunFor(1.2); const kb = this.player ? 3 : 6; o.kx += dx / (d || 1) * R * kb; o.kz += dz / (d || 1) * R * kb;   /* an AI's strike throws the hero clear: a beating and a chance to dive, not a death */
      if (o.swim) { o.swim.dive = false; o.swim.lunging = false; }
      { g.fx.flash(o.chest.x, o.chest.y, o.chest.z, R, 0xe8fbff); g.sfx('hit', o.x, o.z, 1, R); g.sfx('thud', o.x, o.z, 1, R); if (m.isPlayer || o.isPlayer) g.fx.addShake(0.9); }
      if (this.onStrike) this.onStrike('ram', o);
    }
    { const wf = g.waterfx, mp = m.mouthPos; if (wf) { if (mp && mp.y < SEA - 0.3 * R) { if (wf.bubbles) wf.bubbles(mp.x, mp.y, mp.z, R * 0.7, 26, fx * R * 1.5, R * 0.5, fz * R * 1.5); } else { if (mp && mp.y < SEA + 1.6 * R) wf.splash(cx, SEA, cz, R * 0.7, 0.8); if (wf.foam) wf.foam(cx, cz, R * 1.3, 6, 0.75); if (wf.ripple) wf.ripple(cx, cz, R * 2.4); } } }   /* the snap: water thrown up where the jaws close at the surface (foam and a ring wave on the water, no flat ring), bubbles when it is under */
    if (this.onStrike) this.onStrike('grab', n);
  }
  /** bubbles stream off a submerged swimmer */
  bubbles(dt) {
    const m = this.m, wf = this.g.waterfx; if (!this.sub || !wf || !wf.U) return; this.bubT -= dt; if (this.bubT > 0) return; const R = m.R, sp = Math.hypot(m.vx, m.vz);
    this.bubT = sp > 0.3 * R ? 0.05 : 0.22;
    const o = m.mouthPos; for (let i = 0; i < 2; i++) { const s = R * (0.025 + 0.04 * Math.random()), vy = R * (0.5 + 0.6 * Math.random()), life = Math.min(2.4, Math.max(0.3, (SEA - o.y) / vy)); wf.spawn(o.x + (Math.random() - 0.5) * 0.3 * R, o.y, o.z + (Math.random() - 0.5) * 0.3 * R, (Math.random() - 0.5) * 0.2 * R, vy, (Math.random() - 0.5) * 0.2 * R, s, life, -0.2 * R, 0, 0.55); }
  }
  gurgle() {
    const a = this.g.audio, m = this.m; if (!a || !a.ctx || a.muted || !a.out) return; const d = a.out(m.x, m.z, this.player ? 0.8 : 0.5, 1); if (!d) return; const t = a.ctx.currentTime;
    a.noise(d, t, 0.9, 'lowpass', 900, 140, 1.2, 0.7, 0, 0.02); for (let i = 0; i < 6; i++) a.tone(d, t + 0.08 + i * 0.09 + Math.random() * 0.05, 0.07, 'sine', 300 + Math.random() * 500, 700 + Math.random() * 600, 0.12, 0.004);
  }
}


// ---------------------------------------------------------------------------------------------- the view under the surface
const UW_CSS = `#uw-tint{position:fixed;inset:0;z-index:2;pointer-events:none;opacity:0;transition:opacity .35s}#uw-tint s,#uw-tint b{position:absolute;inset:0}
#uw-tint s{background:radial-gradient(ellipse at 50% 38%,rgba(70,190,200,.06) 0%,rgba(10,70,90,.30) 50%,rgba(2,22,34,.82) 100%)}#uw-tint b{opacity:0;background:radial-gradient(ellipse at 50% 38%,rgba(0,2,8,0) 0%,rgba(0,2,8,.22) 50%,rgba(0,1,5,.66) 100%)}
#uw-tint.on{opacity:1}#uw-tint i{position:absolute;left:0;right:0;top:0;height:22%;background:linear-gradient(rgba(180,245,250,.16),rgba(180,245,250,0))}#uw-tint.deep i{opacity:0}`;

// ---- DEEP: shared materials. Made once per page and never disposed, so their programs stay compiled (Game.warmup compiles them through warmUnder()).
let _tx = null, _bed = null, _snow = null, _shaft = null, _warm = null;
function texs() {
  if (_tx || typeof document === 'undefined') return _tx;
  const dc = document.createElement('canvas'); dc.width = dc.height = 32; { const x = dc.getContext('2d'), gr = x.createRadialGradient(16, 16, 0, 16, 16, 16); gr.addColorStop(0, 'rgba(255,255,255,1)'); gr.addColorStop(0.3, 'rgba(255,255,255,.5)'); gr.addColorStop(1, 'rgba(255,255,255,0)'); x.fillStyle = gr; x.fillRect(0, 0, 32, 32); }
  const w = 32, h = 128, sc = document.createElement('canvas'); sc.width = w; sc.height = h; { const x = sc.getContext('2d'), im = x.createImageData(w, h); for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) { const u = i / (w - 1), v = j / (h - 1), k = (j * w + i) * 4; im.data[k] = im.data[k + 1] = im.data[k + 2] = 255; im.data[k + 3] = Math.pow(Math.sin(Math.PI * u), 2.4) * Math.pow(1 - v, 1.5) * 255; } x.putImageData(im, 0, 0); }
  const dot = new THREE.CanvasTexture(dc), shaft = new THREE.CanvasTexture(sc); dot.colorSpace = shaft.colorSpace = THREE.SRGBColorSpace; return (_tx = { dot, shaft });
}
const NOISE_GLSL = 'float dmH(vec2 p){ p = fract(p*vec2(123.34,456.21)); p += dot(p,p+45.32); return fract(p.x*p.y); }\nfloat dmN(vec2 p){ vec2 i = floor(p), f = fract(p); f = f*f*(3.-2.*f); return mix(mix(dmH(i),dmH(i+vec2(1.,0.)),f.x),mix(dmH(i+vec2(0.,1.)),dmH(i+vec2(1.,1.)),f.x),f.y); }\n';
/** the sea floor: vertex colours, lit by the (dimmed) scene lights, caustics netting near the surface (uCaus strength, uCausK fall-off per unit of depth, uCS pattern size) */
function bedMat() {
  if (_bed) return _bed; const m = new THREE.MeshLambertMaterial({ vertexColors: true }), U = { uCaus: { value: 0 }, uCausK: { value: 0.05 }, uCS: { value: 3 }, uT: { value: 0 }, uSea: { value: SEA }, uCausC: { value: new THREE.Color(0xcff4ff) } }; m.userData.U = U;
  m.onBeforeCompile = (sh) => {
    Object.assign(sh.uniforms, U);
    sh.vertexShader = 'varying vec3 vWp;\n' + sh.vertexShader.replace('#include <project_vertex>', '#include <project_vertex>\nvWp = (modelMatrix * vec4(transformed, 1.0)).xyz;');
    sh.fragmentShader = 'varying vec3 vWp;\nuniform float uCaus, uCausK, uCS, uT, uSea; uniform vec3 uCausC;\n' + NOISE_GLSL + sh.fragmentShader.replace('#include <opaque_fragment>', '{ vec2 cp = vWp.xz/uCS; float a = dmN(cp + vec2(uT*0.13, -uT*0.09)), b = dmN(cp*1.9 - vec2(uT*0.08, uT*0.15) + a*1.3), q = 0.5*a + 0.5*b; float c = smoothstep(0.38,0.5,q)*smoothstep(0.62,0.5,q); outgoingLight += diffuseColor.rgb*uCausC*c*uCaus*exp(-max(0., uSea - vWp.y)*uCausK); }\n#include <opaque_fragment>');
  };
  m.customProgramCacheKey = () => 'dm-seabed-1'; return (_bed = m);
}
function snowMat() { if (!_snow) { const t = texs(); _snow = new THREE.PointsMaterial({ map: t ? t.dot : null, color: 0xc8dde0, size: 1, sizeAttenuation: true, transparent: true, opacity: 0.5, depthWrite: false, fog: true }); } return _snow; }
function shaftMat() { if (!_shaft) { const t = texs(); _shaft = new THREE.MeshBasicMaterial({ map: t ? t.shaft : null, color: 0xbfefff, transparent: true, opacity: 0.2, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide, fog: true }); } return _shaft; }
const CEIL_V = 'varying vec3 vW;\nvoid main(){ vec4 w = modelMatrix*vec4(position,1.0); vW = w.xyz; gl_Position = projectionMatrix*viewMatrix*w; }';
const CEIL_F = `uniform vec3 uCol, uSky, uFogC, uCam, uSunD, uSunC; uniform float uFogD, uK, uT, uU;
varying vec3 vW;
${NOISE_GLSL}
void main(){
  vec3 d = vW - uCam; float L = length(d); vec3 v = d/max(L,1e-6);
  vec2 p = vW.xz/uU; float w = dmN(p*0.8 + vec2(uT*0.25,-uT*0.2)) + 0.5*dmN(p*2.1 - vec2(uT*0.3,uT*0.22));
  float win = smoothstep(0.6, 0.7, v.y + (w - 0.75)*0.06)*uK;   // the bright window overhead (Snell: ~48 deg round the vertical), its edge rippling; outside it the surface mirrors the deep
  vec3 col = mix(uCol, uSky*(0.8 + 0.35*w), win) + uSunC*pow(max(dot(v, uSunD), 0.), 30.)*win*1.5;
  float f = 1. - exp(-pow(L*uFogD*(1. - 0.45*win), 2.)); col = mix(col, uFogC, f);
  gl_FragColor = vec4(col, mix(1.0, 0.72, win));   // outside the window the surface is a mirror (total internal reflection): nothing above the water shows through it
}`;
/** the surface seen from below (depth views): .color is the water colour outside the window (the title screen sets .color on the old basic material) */
function ceilMat(col) {
  const c = new THREE.Color(col), m = new THREE.ShaderMaterial({ uniforms: { uCol: { value: c }, uSky: { value: new THREE.Color(0x9fd8ea) }, uFogC: { value: new THREE.Color(0x0f5866) }, uCam: { value: new THREE.Vector3() }, uSunD: { value: new THREE.Vector3(0, 1, 0) }, uSunC: { value: new THREE.Color(0xfff2d0) }, uFogD: { value: 0.01 }, uK: { value: 1 }, uT: { value: 0 }, uU: { value: 4 }, ...UW },
    vertexShader: CEIL_V, fragmentShader: CEIL_GLSL, side: THREE.BackSide, transparent: true, depthWrite: true, fog: false });   /* writes depth and draws first among the see-through things (UnderView): land, spray and hulls above the surface stay hidden behind it, bubbles and jellies under it draw over it */
  m.color = c; return m;
}
/** stand-ins for Game.warmup: one of each underwater material, so the first dive compiles nothing */
export function warmUnder() {
  if (_warm) return _warm; const g = (_warm = new THREE.Group()); g.name = 'warmUnder'; const geo = new THREE.PlaneGeometry(1, 1);
  const bg = new THREE.BufferGeometry(); bg.setAttribute('position', new THREE.BufferAttribute(new Float32Array(9), 3)); bg.setAttribute('normal', new THREE.BufferAttribute(new Float32Array([0, 1, 0, 0, 1, 0, 0, 1, 0]), 3)); bg.setAttribute('color', new THREE.BufferAttribute(new Float32Array(9), 3));
  const pg = new THREE.BufferGeometry(); pg.setAttribute('position', new THREE.BufferAttribute(new Float32Array(3), 3));
  for (const o of [new THREE.Mesh(bg, bedMat()), new THREE.Points(pg, snowMat()), new THREE.Mesh(geo, shaftMat()), new THREE.Mesh(geo, ceilMat(0x0f5866))]) { o.frustumCulled = false; g.add(o); }
  return g;
}

// sea floor colours by real depth (metres): sand, shelf sand, silt, grey ooze, trench basalt; rock on steep walls
const BED = [[0, 0xd4c08e], [25, 0xc6b386], [90, 0x9c8f6e], [400, 0x6e6957], [2000, 0x4d4e50], [8000, 0x303238]].map(([d, h]) => [Math.log(1 + d), new THREE.Color(h)]), BED_ROCK = new THREE.Color(0x5b5853);
// water colours by the camera's real depth, by day: the sunlit blue, darker through the twilight zone, near black in the midnight zone (turquoise over shallow sand)
const WAT = [[0, 0x2a93bb], [30, 0x1b72a8], [200, 0x0c3a76], [1000, 0x04163a], [4000, 0x01050e]].map(([d, h]) => [Math.log(1 + d), new THREE.Color(h)]), WAT_TQ = new THREE.Color(0x3cc2bb), UW_FILL = new THREE.Color(0x3a6d9a);
const ramp = (T, d, out) => { const x = Math.log(1 + Math.max(0, d)); if (x <= T[0][0]) return out.copy(T[0][1]); for (let i = 1; i < T.length; i++) if (x <= T[i][0]) return out.copy(T[i - 1][1]).lerp(T[i][1], (x - T[i - 1][0]) / (T[i][0] - T[i - 1][0])); return out.copy(T[T.length - 1][1]); };
const _c = new THREE.Color();

/** DEEP: the sea floor round the camera, where the island terrain stops drawing (the city draws its terrain only down to ~18 m, the sea worlds have no floor mesh):
 *  a grid sampled from world.heightAt, re-centred in whole steps as the swimmer moves (so it does not swim), rebuilt when the world's floor changes (bathyV) */
class Seabed {
  constructor(g) {
    const N = (this.N = LO ? 48 : 88); this.g = g; this.cx = NaN; this.cz = NaN; this.H = 0; this.ver = -1; this.h = new Float32Array(N * N);
    const geo = new THREE.BufferGeometry(), idx = []; for (let j = 0; j < N - 1; j++) for (let i = 0; i < N - 1; i++) { const a = j * N + i; idx.push(a, a + N, a + 1, a + 1, a + N, a + N + 1); }
    geo.setIndex(idx); for (const [k, n] of [['position', 3], ['normal', 3], ['color', 3]]) { const at = new THREE.BufferAttribute(new Float32Array(N * N * n), n); at.setUsage(THREE.DynamicDrawUsage); geo.setAttribute(k, at); }
    this.mesh = new THREE.Mesh(geo, bedMat()); this.mesh.frustumCulled = false; this.mesh.visible = false; this.mesh.name = 'seabed'; g.scene.add(this.mesh);
  }
  /** x, z: the camera; R: the focus' radius; u: live units per real metre. true when rebuilt */
  update(x, z, R, u) {
    const W = this.g.world; if (!W || !W.heightAt) return false; const N = this.N; let H = Math.max(14 * R, 60 * u); const ok = this.H > 0 && H / this.H < 1.15 && H / this.H > 0.87; if (!ok) this.H = H; H = this.H;
    const cs = (2 * H) / (N - 1), sn = 4 * cs, cx = Math.round(x / sn) * sn, cz = Math.round(z / sn) * sn, ver = W.bathyV | 0;
    if (ok && cx === this.cx && cz === this.cz && ver === this.ver) return false; this.cx = cx; this.cz = cz; this.ver = ver;
    const geo = this.mesh.geometry, P = geo.attributes.position.array, Nn = geo.attributes.normal.array, C = geo.attributes.color.array, h = this.h, x0 = cx - H, z0 = cz - H, i0 = Math.round(x0 / cs), j0 = Math.round(z0 / cs);
    for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) h[j * N + i] = W.heightAt(x0 + i * cs, z0 + j * cs);
    const offA = 0.5 * u + 0.01 * R;   /* where the island terrain draws (shallower than ~25 m) the floor sits a little under it: no fighting over the same pixels */
    for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) {
      const k = j * N + i, v = h[k], a = h[j * N + Math.min(N - 1, i + 1)] - h[j * N + Math.max(0, i - 1)], b = h[Math.min(N - 1, j + 1) * N + i] - h[Math.max(0, j - 1) * N + i], dx = a / (2 * cs), dz = b / (2 * cs), sl = Math.hypot(dx, dz), il = 1 / Math.sqrt(1 + dx * dx + dz * dz);
      P[k * 3] = x0 + i * cs; P[k * 3 + 1] = v - offA * smoothstep(-40 * u, -22 * u, v) - (v > SEA ? v - SEA + 2 * offA : 0); P[k * 3 + 2] = z0 + j * cs; Nn[k * 3] = -dx * il; Nn[k * 3 + 1] = il; Nn[k * 3 + 2] = -dz * il;
      ramp(BED, (SEA - v) / u, _c); if (sl > 0.3) _c.lerp(BED_ROCK, smoothstep(0.3, 0.9, sl)); const ix = i0 + i, jz = j0 + j, r = Math.sin(ix * 127.1 + jz * 311.7) * 43758.5453, nz = 1 + 0.16 * (r - Math.floor(r) - 0.5); C[k * 3] = _c.r * nz; C[k * 3 + 1] = _c.g * nz; C[k * 3 + 2] = _c.b * nz;
    }
    geo.attributes.position.needsUpdate = true; geo.attributes.normal.needsUpdate = true; geo.attributes.color.needsUpdate = true; return true;
  }
  dispose() { if (this.mesh.parent) this.mesh.parent.remove(this.mesh); this.mesh.geometry.dispose(); }
}

const SKY_U = ['uTop', 'uHor', 'uGround', 'uSunCol', 'uCloudCol', 'uFogCol', 'uStars', 'uCloud'];
export class UnderView {
  constructor(g, o = {}) {
    this.g = g; this.under = false; this.k = 0; this.camK = 0; this.night = !!o.night; this.depth = !!o.depth; this.fogCol = new THREE.Color(this.night ? 0x062a36 : 0x0f5866); this.bubT = 0; this.armK = 1; this.lastT = 0; this.sndT = 0; this.dm = 0; this.lights = new Map();
    const geo = UnderView.ceilGeo();
    const mat = this.depth ? ceilMat(this.night ? 0x0a2a36 : 0x1d5c74) : new THREE.MeshBasicMaterial({ color: this.night ? 0x1d6070 : 0x4fb7c2, side: THREE.BackSide, fog: true, transparent: true, opacity: 0.8, depthWrite: false });   /* hulls and swimmers at the surface show through as dim shapes: prey to stalk */
    this.ceil = new THREE.Mesh(geo, mat); this.ceil.visible = false; this.ceil.renderOrder = this.depth ? -5 : 3; this.ceil.frustumCulled = false; g.scene.add(this.ceil);
    if (this.depth) {
      this.bed = new Seabed(g); const t = texs(); this.grp = new THREE.Group(); this.grp.name = 'underDeep'; g.scene.add(this.grp);
      const n = (this.snowN = LO ? 160 : 520), pg = new THREE.BufferGeometry(); pg.setAttribute('position', new THREE.BufferAttribute(new Float32Array(n * 3).fill(-1e7), 3)); pg.attributes.position.setUsage(THREE.DynamicDrawUsage);
      this.snow = new THREE.Points(pg, snowMat()); this.snow.frustumCulled = false; this.snow.visible = false; this.grp.add(this.snow); this.snowB = 0; this.snowV = new Float32Array(n); for (let i = 0; i < n; i++) this.snowV[i] = 0.3 + 0.7 * Math.random();
      this.shafts = []; const sg = new THREE.PlaneGeometry(1, 1); this.shaftG = sg; for (let i = 0; i < (LO ? 3 : 6); i++) { const s = new THREE.Mesh(sg, shaftMat()); s.frustumCulled = false; s.visible = false; s.userData.ph = Math.random() * 6.28; s.userData.set = false; this.grp.add(s); this.shafts.push(s); }
      if (!t) this.snow.visible = false;
    }
    if (typeof document !== 'undefined') {
      if (!document.getElementById('uw-css')) { const s = document.createElement('style'); s.id = 'uw-css'; s.textContent = UW_CSS; document.head.appendChild(s); }
      let el = document.getElementById('uw-tint'); if (!el) { el = document.createElement('div'); el.id = 'uw-tint'; el.innerHTML = '<s></s><b></b><i></i>'; document.body.appendChild(el); } this.el = el; el.classList.remove('on', 'deep');
    }
    // hooks on this game instance only (removed by dispose): the camera may follow a diving swimmer under the water; the fog turns to water while the lens is under
    const self = this, uc = g.updateCamera; g.updateCamera = function (dt, still) { uc.call(this, dt, still); self.afterCam(dt); };
    const w = g.world, sf = w.setFog; this.w = w; w.setFog = function (d) { sf.call(this, d); self.fog(); };
    this.audioIn();
  }
  /** the surface seen from below: a disc of unit diameter facing up, in rings that grow outward by a fixed ratio from a few millionths of its radius. It is scaled to
   *  thousands of units round the lens, which sits a hair under it: one quad that size was dropped whole by the rasteriser at the archipelago's scale (nothing of the
   *  ceiling was drawn, so islands, islets and hulls above the surface showed through as floating lenses); small triangles near the lens are clipped and drawn right */
  static ceilGeo() {
    const NR = 34, NS = 48, K = 1.48, r1 = 0.5 / Math.pow(K, NR - 1), P = [0, 0, 0], I = [];
    for (let i = 0; i < NR; i++) { const r = r1 * Math.pow(K, i); for (let j = 0; j < NS; j++) { const a = (j / NS) * Math.PI * 2; P.push(Math.cos(a) * r, 0, -Math.sin(a) * r); } }
    for (let j = 0; j < NS; j++) I.push(0, 1 + j, 1 + ((j + 1) % NS));
    for (let i = 0; i < NR - 1; i++) for (let j = 0; j < NS; j++) { const a = 1 + i * NS + j, b = 1 + i * NS + ((j + 1) % NS), c = a + NS, d = b + NS; I.push(a, c, b, b, c, d); }
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(P, 3)); g.setIndex(I); g.computeBoundingSphere(); return g;
  }
  /** compile the ceiling's shader (and the deep look's) now, not the first time the camera dips under */
  warm() {
    const g = this.g, L = [this.ceil]; if (this.depth) L.push(this.bed.mesh, this.snow, ...this.shafts); for (const o of L) o.visible = true;
    const r = g.renderer, prev = r.getRenderTarget(); try { if (g.composer && g.composer.readBuffer) r.setRenderTarget(g.composer.readBuffer); for (const o of L) r.compile(o, g.camera, g.scene); } catch (e) { /* first frame compiles it */ } finally { r.setRenderTarget(prev); }   /* into the target they are drawn to, and only these: the whole scene for the bare canvas was some 60 programs nobody draws with, in the first second of a match */ for (const o of L) o.visible = false;
  }
  afterCam(dt) {
    const g = this.g, P = g.player, cam = g.camera, s = P && P.swim; if (!cam) return; const cine = !!(g.cine && g.cine.active);
    const want = s && P.alive && !cine && (s.sub || (s.on && (s.free ? s.dive : s.depthK > 0.5))) ? 1 : 0; this.camK = damp(this.camK, want, want ? 5 : 3, Math.max(dt, 1 / 60));   /* out of the water a little slower: the surfacing reads as a crossing, not a cut */
    { const w = s && s.on && !s.sub && P.alive && !cine && g._cl ? s.w * (1 - s.depthK) : 0; this.nearK = damp(this.nearK || 0, w, 1.6, Math.max(dt, 1 / 60)); if (this.nearK > 0.004 && !cine && g._cl) { { const kz0 = s.sp.cam ?? 0.2, kz = kz0 + (0.34 - kz0) * clamp(1 - ((P.model && P.model.m) || 0) / 1.2, 0, 1) /* a hatchling's head is a speck from the usual distance: the lens comes much closer */, q = this.nearK; cam.position.lerp(g._cl, kz * q); if (kz < 0) cam.position.y += 0.75 * P.R * q; } if (cam.position.y < SEA + 0.35 * P.R && !(want > 0)) cam.position.y = SEA + 0.35 * P.R; cam.lookAt(g._cl); cam.updateMatrixWorld(); } }   /* afloat only the head shows: the lens comes a little closer to it; for the tail swimmers it stands a little higher and further off, so that the tail's stroke is in the picture */
    if (this.depth && s && s.free) this.freeCam(dt, P, cine);
    else if (this.camK > 0.01 && !cine) {
      const R = P.R, top = SEA - 0.12 * R, bed = Math.max(g.world.heightAt(cam.position.x, cam.position.z), g.city.groundY(cam.position.x, cam.position.z)) + 0.25 * R;
      if (cam.position.y > top) { cam.position.y += (Math.max(bed, top) - cam.position.y) * this.camK; const l = g._cl; if (l) cam.lookAt(l); cam.updateMatrixWorld(); }
    }
    this.under = cam.position.y < SEA - 0.01;
  }
  /** DEEP: the chase camera of a free swimmer. Game.updateCamera places the arm (g.uwCam: no clamp to the surface, the pitch may go under the body); here the arm is
   *  kept out of the sea floor and reef walls (shortened at once, let out slowly), the lens stays under the surface while the body is down and over it once it is up,
   *  never in the thin band at the waterline (no frame cut in half by the surface) */
  freeCam(dt, P, cine) {
    const g = this.g, cam = g.camera, k = this.camK, on = k > 0.005 && !cine; g.uwCam = on; if (!on) { this.armK = 1; return; }
    const R = P.R, l = g._cl, p = cam.position, W = g.world, band = Math.max(2.5 * cam.near, 0.04 * R), pad = 0.3 * R;
    if (l && l.y < SEA) {   /* a long arm (giants) would put the lens above the surface while the body is kilometres down: swing the arm down (same length) so the lens sits at most halfway up from the body to the surface */
      const cap = l.y + 0.5 * (SEA - l.y), dx = p.x - l.x, dy = p.y - l.y, dz = p.z - l.z;
      if (p.y > cap) { const L2 = dx * dx + dy * dy + dz * dz, ny = cap - l.y, h = Math.hypot(dx, dz), sc = h > 1e-6 ? Math.sqrt(Math.max(0, L2 - ny * ny)) / h : 0, w = smoothstep(0.25, 1, k); p.set(p.x + (l.x + dx * sc - p.x) * w, p.y + (cap - p.y) * w, p.z + (l.z + dz * sc - p.z) * w); }
    }
    if (l) {
      const dx = p.x - l.x, dy = p.y - l.y, dz = p.z - l.z, N = 12; let t = 1;
      for (let i = 1; i <= N; i++) { const f = i / N; if (l.y + dy * f < W.heightAt(l.x + dx * f, l.z + dz * f) + pad) { t = Math.max(0.12, (i - 1) / N); break; } }
      this.armK = t < this.armK ? t : damp(this.armK, t, 2.5, Math.max(dt, 1 / 60)); if (this.armK < 0.999) p.set(l.x + dx * this.armK, l.y + dy * this.armK, l.z + dz * this.armK);
    }
    const fl = W.heightAt(p.x, p.z) + 0.6 * pad; if (p.y < fl) p.y = fl;
    const yU = Math.min(p.y, SEA - band), yA = Math.max(p.y, SEA + band); let y = yA + (yU - yA) * k; if (Math.abs(y - SEA) < band) y = k > 0.5 ? SEA - band : SEA + band; p.y = y;
    if (l) cam.lookAt(l); cam.updateMatrixWorld();
  }
  fog() {
    const g = this.g, sc = g.scene, f = sc.fog, cam = g.camera; if (!f || !cam) return; const under = cam.position.y < SEA - 0.01;
    const sky = g.world && g.world.skyMat && g.world.skyMat.uniforms;
    if (under && !this.saved) { this.saved = { c: f.color.clone(), bg: sc.background && sc.background.isColor ? sc.background.clone() : null, sky: {} }; if (sky) for (const k of SKY_U) if (sky[k]) this.saved.sky[k] = sky[k].value && sky[k].value.isColor ? sky[k].value.clone() : sky[k].value; }
    if (under) {
      const P = g.player, R = P ? P.R : 10;
      if (this.depth) this.deepLook(R); else { f.color.copy(this.fogCol); f.density = 1.4 / (9 * R + 30); }
      if (this.saved && this.saved.bg) sc.background.copy(f.color); if (sky) for (const k of SKY_U) if (sky[k]) { if (sky[k].value && sky[k].value.isColor) sky[k].value.copy(f.color); else sky[k].value = 0; }   /* the sky behind the sea bed's far edge is water too */
    }
    else if (this.saved) this.restore(); if (!under) uwOff();
    this.ceil.visible = under; if (under) { const R = g.player ? g.player.R : 10, s = Math.max(4000, 40 * R); this.ceil.scale.set(s, 1, s); this.ceil.position.set(cam.position.x, SEA - Math.min(0.01, 0.002 * R, 0.1 * realU(g.world)), cam.position.z); }   /* at most 10 cm under the true surface (it was ~5 m at the archipelago's scale): what floats in the top metres stays under it */
    if (this.depth) { this.bed.mesh.visible = under && this.bedOwn !== false; this.snow.visible = under && this.snowOn; for (const s of this.shafts) s.visible = under && this.shaftOn; }
    if (this.depth) this.liftMonsters(under ? this.liftK || 0 : 0);
    if (under !== this.wasUnder) { this.wasUnder = under; if (this.el) this.el.classList.toggle('on', under); this.muffle(under); }
    { const W = g.world; if (W && W.skirts) W.skirts(under, (under && g.sealife && g.sealife.matF) || null); }   /* the islands' flanks under their shelves (js/tiers/isles_world.js) */
  }
  /** DEEP: colour, fog, light, sea floor, snow, shafts and sound by the camera's depth in real metres (dm) */
  deepLook(R) {
    const g = this.g, sc = g.scene, f = sc.fog, cam = g.camera, cp = cam.position, W = g.world, u = realU(W), t = g.t || 0, dt = clamp(t - this.lastT, 0, 0.1); this.lastT = t;
    const dm = (this.dm = Math.max(0, (SEA - cp.y) / u)), cineK = g.cine && g.cine.active ? 1 : 0, dL = cineK ? Math.min(dm, 40 + 0.12 * dm) : dm, bedM = Math.max(0, (SEA - W.heightAt(cp.x, cp.z)) / u), nt = this.night ? 1 : 0;
    ramp(WAT, dL, f.color); f.color.lerp(WAT_TQ, (1 - smoothstep(10, 45, bedM)) * (1 - smoothstep(4, 28, dL)) * 0.75);   /* a cut-scene lens is lit as if shallower (dL): a deep ending stays readable */ if (nt) f.color.multiplyScalar(0.22);
    f.density = 1.4 / (9 * R + (30 + seaClear(bedM)) * u);   /* OPEN SEA: clearer off the shelf */
    uwLook(W, f, cam, dL, bedM, nt, u, t);   /* SEA: js/deepblue.js */
    // the light: sunlight is gone below ~200 m, the sky's glow a little deeper; a trace stays so the swimmer's own body reads (glowing things keep their glow: emissive)
    const sunK = Math.exp(-dL / 45), ambK = 0.06 + 0.94 * Math.exp(-dL / 140); this.dimLights(sunK, ambK); this.sunK = sunK; this.ambK = ambK;   /* read by other modules (sea life) that darken by depth themselves, to avoid darkening twice */
    this.liftK = Math.max(smoothstep(250, 1300, dm), 0.7 * cineK * smoothstep(20, 200, dm)) * (1 - 0.4 * nt);   /* monsters stay readable deep: a bioluminescent rim and a faint fill (no light, no new shader) */
    // the surface from below: the bright window fades with depth
    const C = this.ceil.material.uniforms; if (C) { C.uFogC.value.copy(f.color); C.uFogD.value = f.density; C.uCam.value.copy(cp); C.uT.value = t; C.uU.value = 0.5 * R + 3 * u; C.uK.value = Math.exp(-dm / 70) * (1 - 0.8 * nt); this.ceil.material.color.copy(f.color).multiplyScalar(1.25);
      const S = this.saved && this.saved.sky; if (S && S.uHor && S.uHor.isColor) { C.uSky.value.copy(S.uHor); if (S.uTop && S.uTop.isColor) C.uSky.value.lerp(S.uTop, 0.5); } const sd = W.sunDir; if (sd) C.uSunD.value.set(sd.x * 0.6, Math.max(0.35, Math.abs(sd.y)), sd.z * 0.6).normalize(); }
    // the floor (caustics near the surface only)
    const SL = g.sealife; this.bedOwn = !(SL && SL.on && SL.floor);   /* the sea life module lays its own floor patch (lit by its own depth shader): then this one stays hidden, no second floor */
    if (this.bedOwn) this.bed.update(cp.x, cp.z, R, u); const B = bedMat().userData.U; B.uCaus.value = nt ? 0.08 : 0.55; B.uCausK.value = 1 / (16 * u); B.uCS.value = Math.max(2.4 * u, 0.16 * R); B.uT.value = t;
    // marine snow round the lens, from the twilight zone down
    this.snowOn = dm > 0.2; if (this.snowOn) this.snowStep(cp, R, u, dt, dm);
    // light shafts from the surface, by day near it
    this.shaftOn = !nt && dm < 240; if (this.shaftOn) this.shaftStep(cp, R, u, t, dm);
    if (this.el) { this.el.classList.toggle('deep', dm > 60); this.tintK(smoothstep(30, 400, dL)); }   /* the teal vignette gives way to a near-black one: deep water stays dark at the screen's edges, not teal */
    this.sndT -= dt; if (this.sndT <= 0) { this.sndT = 0.25; this.depthSound(dm); }
  }
  /** scale every scene light (and the environment) by the depth; a light someone else changed meanwhile is taken as its new base */
  dimLights(sunK, ambK) {
    const sc = this.g.scene; if (!this.lightList || this.lightT-- <= 0) { this.lightT = 60; this.lightList = []; sc.traverse((o) => { if (o.isLight) this.lightList.push(o); }); }
    for (const L of this.lightList) { let e = this.lights.get(L); if (!e) { e = { base: L.intensity, set: -1 }; this.lights.set(L, e); } if (Math.abs(L.intensity - e.set) > 1e-6) e.base = L.intensity; e.set = L.intensity = e.base * (L.isDirectionalLight || L.isSpotLight ? sunK : ambK); }
    if (sc.environmentIntensity !== undefined) { const e = this.envE || (this.envE = { base: sc.environmentIntensity, set: -1 }); if (Math.abs(sc.environmentIntensity - e.set) > 1e-6) e.base = sc.environmentIntensity; e.set = sc.environmentIntensity = e.base * ambK; }
  }
  undimLights() { for (const [L, e] of this.lights) if (Math.abs(L.intensity - e.set) < 1e-6) L.intensity = e.base; this.lights.clear(); this.lightList = null; const sc = this.g.scene, e = this.envE; if (e && sc && Math.abs(sc.environmentIntensity - e.set) < 1e-6) sc.environmentIntensity = e.base; this.envE = null; }
  snowStep(cp, R, u, dt, dm) {
    const B = 3 * R + 15 * u, A = this.snow.geometry.attributes.position, p = A.array, n = this.snowN, fresh = Math.abs(B - this.snowB) > 0.2 * B; if (fresh) this.snowB = B;
    for (let i = 0; i < n; i++) { const j = i * 3; if (fresh || p[j + 1] < -1e6) { p[j] = cp.x + (Math.random() * 2 - 1) * B; p[j + 1] = cp.y + (Math.random() * 2 - 1) * B; p[j + 2] = cp.z + (Math.random() * 2 - 1) * B; }
      p[j + 1] -= this.snowV[i] * (0.04 * R + 0.3 * u) * dt;
      for (let a = 0; a < 3; a++) { const c = a === 0 ? cp.x : a === 1 ? cp.y : cp.z, d = p[j + a] - c; if (d > B) p[j + a] -= 2 * B; else if (d < -B) p[j + a] += 2 * B; } }
    A.needsUpdate = true; const m = snowMat(); m.size = 0.02 * R + 0.12 * u; m.opacity = 0.16 + 0.39 * smoothstep(12, 220, dm);
  }
  shaftStep(cp, R, u, t, dm) {
    const H = clamp(2.2 * R + 30 * u, 20 * u, 170 * u), yaw = this.g.camYaw || 0, fx = -Math.sin(yaw), fz = -Math.cos(yaw), far = 7 * R + 60 * u;
    for (const s of this.shafts) { const d = s.userData; if (!d.set || Math.hypot(d.x - cp.x, d.z - cp.z) > far) { const a = (Math.random() - 0.5) * 1.6, r = (1.2 + 3.5 * Math.random()) * R + 15 * u, ca = Math.cos(a), sa = Math.sin(a); d.x = cp.x + (fx * ca - fz * sa) * r; d.z = cp.z + (fz * ca + fx * sa) * r; d.w = H * (0.08 + 0.12 * Math.random()); d.set = true; }
      s.position.set(d.x, SEA - H / 2, d.z); s.scale.set(d.w * (0.85 + 0.15 * Math.sin(t * 0.7 + d.ph)), H, 1); s.rotation.set(0, Math.atan2(cp.x - d.x, cp.z - d.z), 0); }
    shaftMat().opacity = 0.2 * Math.exp(-dm / 55);
  }
  /** the mix gets darker and quieter the deeper the lens */
  depthSound(dm) { const a = this.g.audio, lp = this.lp; if (!lp || !a || !a.ctx || !this.under) return; try { const t = a.ctx.currentTime; lp.frequency.setTargetAtTime(150 + 370 * Math.exp(-dm / 500), t, 0.3); if (this.gn) this.gn.gain.setTargetAtTime(1 - 0.45 * smoothstep(0, 1500, dm), t, 0.4); } catch (e) { /* closed */ } }
  /** ambient bubbles drifting up in front of the lens */
  tick(dt) {
    const g = this.g, wf = g.waterfx, cam = g.camera; if (!this.under || !wf || !wf.U || !cam) return; this.bubT -= dt; if (this.bubT > 0) return; this.bubT = 0.12;
    const R = g.player ? g.player.R : 10, fx = -Math.sin(g.camYaw), fz = -Math.cos(g.camYaw);
    for (let i = 0; i < 2; i++) { const d = R * (0.6 + 2.2 * Math.random()), x = cam.position.x - fx * d + (Math.random() - 0.5) * 2 * R, z = cam.position.z - fz * d + (Math.random() - 0.5) * 2 * R, y = cam.position.y - R * (0.3 + Math.random()), vy = R * (0.25 + 0.4 * Math.random());
      wf.spawn(x, y, z, 0, vy, 0, R * (0.012 + 0.02 * Math.random()), Math.min(3, Math.max(0.4, (SEA - y) / vy)), -0.1 * R, 0, 0.45); }
  }
  /** a low-pass (and, for the depth views, a level) on the whole mix while the lens is under water */
  audioIn() { const a = this.g.audio; try { if (!a || !a.ctx || !a.clip || !a.master) return; const lp = a.ctx.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = 20000; lp.Q.value = 0.4; a.clip.disconnect(a.master); a.clip.connect(lp); if (this.depth) { const gn = a.ctx.createGain(); gn.gain.value = 1; lp.connect(gn); gn.connect(a.master); this.gn = gn; } else lp.connect(a.master); this.lp = lp; } catch (e) { this.lp = null; } }
  muffle(on) { const a = this.g.audio, lp = this.lp; if (!lp || !a.ctx) return; try { const t = a.ctx.currentTime; lp.frequency.setTargetAtTime(on ? 520 : 20000, t, on ? 0.06 : 0.15); if (this.gn && !on) this.gn.gain.setTargetAtTime(1, t, 0.15); } catch (e) { /* closed */ } }
  /** DEEP: below ~300 m the lights are nearly gone and a monster would be only its glow spots. Raise every monster's own rim (the hide's fresnel edge, uRimI, set fresh each
   *  frame by animateMonster; GLB models read it as uKzR) and add a faint cool fill (the GLB's emissive boost uniform). Both programs already exist, so nothing compiles.
   *  Idempotent: a value this wrote last frame and nobody reset is taken back before adding again (a monster not animated this frame). k 0 takes everything back. */
  liftMonsters(k) {
    if (k <= 1e-3 && !this.lifted) return; this.lifted = k > 1e-3; const L = this.g.monsters || [], rim = (LO ? 0.5 : 0.6) * k, fill = 0.08 * k;
    for (const m of L) {
      const M = m && m.model; if (!M) continue; const U = M.U;
      if (U && U.uRimI) { const r = m._uwRim || (m._uwRim = { b: 0, l: NaN }), b = U.uRimI.value === r.l ? r.b : U.uRimI.value; r.b = b; U.uRimI.value = b + rim; r.l = U.uRimI.value; }
      const kz = M.kz; if (kz && kz.setEmissiveBoost) kz.setEmissiveBoost(fill, UW_FILL);
    }
  }
  restore() {
    const g = this.g, sc = g.scene, S = this.saved; if (!S) return; this.saved = null; if (sc.fog) sc.fog.color.copy(S.c); if (S.bg && sc.background && sc.background.isColor) sc.background.copy(S.bg);
    const sky = g.world && g.world.skyMat && g.world.skyMat.uniforms; if (sky) for (const k in S.sky) { if (!sky[k]) continue; if (S.sky[k] && S.sky[k].isColor) sky[k].value.copy(S.sky[k]); else sky[k].value = S.sky[k]; }
    if (this.depth) { this.undimLights(); this.sunK = this.ambK = 1; if (this.el) { this.el.classList.remove('deep'); this.tintK(0); } }
  }
  tintK(k) { const el = this.el; if (!el || Math.abs(k - (this._tk ?? -1)) < 0.02) return; this._tk = k; const a = el.querySelector('s'), b = el.querySelector('b'); if (a) a.style.opacity = (1 - k).toFixed(2); if (b) b.style.opacity = k.toFixed(2); }
  dispose() {
    const g = this.g; delete g.updateCamera; if (this.w) delete this.w.setFog; if (this.depth) { g.uwCam = false; this.liftMonsters(0); }
    this.restore();
    if (this.ceil.parent) this.ceil.parent.remove(this.ceil); this.ceil.geometry.dispose(); this.ceil.material.dispose(); if (this.el) this.el.classList.remove('on', 'deep');
    if (this.depth) { this.bed.dispose(); if (this.grp.parent) this.grp.parent.remove(this.grp); this.snow.geometry.dispose(); this.shaftG.dispose(); }
    const a = g.audio, lp = this.lp; if (lp) { try { a.clip.disconnect(lp); lp.disconnect(); if (this.gn) this.gn.disconnect(); a.clip.connect(a.master); } catch (e) { /* closed */ } this.lp = null; this.gn = null; }
  }
}

// ---------------------------------------------------------------------------------------------- dive input
const BTN_CSS = `#swim-dive,#swim-sink{position:fixed;right:calc(18px + env(safe-area-inset-right));bottom:calc(210px * var(--s,1) + env(safe-area-inset-bottom));z-index:7;width:calc(64px * var(--sf,1));height:calc(64px * var(--sf,1));border-radius:50%;border:3px solid #23243a;background:#bfeaf0;color:#23243a;font:800 12px/1 system-ui,sans-serif;letter-spacing:.06em;display:none;touch-action:none;box-shadow:0 3px 0 #23243a}
#swim-sink{right:calc(30px + 64px * var(--sf,1) + env(safe-area-inset-right));background:#1f6f86;color:#e8fbff}
body.touch.playing #swim-dive.show,body.touch.playing #swim-sink.show{display:block}body.cine #swim-dive,body.cine #swim-sink{display:none!important}#swim-dive.on{background:#1f6f86;color:#e8fbff}#swim-dive.held,#swim-sink.held{transform:translateY(2px);box-shadow:0 1px 0 #23243a}`;
const TAP_MS = 230;   /* a press shorter than this is a tap (dive / surface), a longer one a hold (sink / rise) */
const nowMs = () => (typeof performance !== 'undefined' ? performance.now() : Date.now());
/**
 * The dive controls. Keyboard: C dives; once under, hold C to sink and Space to rise (rising on past the top surfaces), a quick tap of C surfaces. Gamepad: D-pad down
 * as C (or a left-stick click to dive / surface), hold D-pad up or A to rise. Touch: DIVE dives; then the button reads RISE (hold to rise, tap to surface) and a SINK
 * button (hold) appears. While under and moving, the camera's pitch steers a little: looking down from high sinks, looking up from below rises.
 */
export class DiveInput {
  constructor(g, sw, o = {}) {
    this.g = g; this.sw = sw; this.padWas = false; this.tooBig = o.tooBig || null;   /* o.tooBig(): SwimSys, true when no water in this world is deep enough to hide the hero */
    this.cTap = 0; this.dTap = 0; this.riseHold = 0; this.sinkHold = false; this.diveHold = false; this.lsWas = false;
    this.kd = (e) => { if (e.code !== 'KeyC' || e.repeat) return; if (e.target && (e.target.tagName === 'INPUT' || e.target.tagName === 'SELECT')) return; const s = this.sw; if (s.free && s.dive && s.on) this.cTap = nowMs(); else { this.cTap = 0; this.press(); } };
    this.ku = (e) => { if (e.code !== 'KeyC') return; if (this.cTap && nowMs() - this.cTap < TAP_MS) this.press(); this.cTap = 0; };
    if (typeof window !== 'undefined') { window.addEventListener('keydown', this.kd); window.addEventListener('keyup', this.ku); }
    if (typeof document !== 'undefined') {
      if (!document.getElementById('swim-css')) { const s = document.createElement('style'); s.id = 'swim-css'; s.textContent = BTN_CSS; document.head.appendChild(s); }
      let b = document.getElementById('swim-dive'); if (!b) { b = document.createElement('button'); b.id = 'swim-dive'; b.type = 'button'; document.body.appendChild(b); }
      let k = document.getElementById('swim-sink'); if (!k) { k = document.createElement('button'); k.id = 'swim-sink'; k.type = 'button'; k.textContent = 'SINK'; document.body.appendChild(k); }
      this.btn = b; this.sinkBtn = k; b.textContent = 'DIVE';
      this.bd = (e) => { e.preventDefault(); e.stopPropagation(); const s = this.sw; if (s.free && s.dive && s.on) { this.riseHold = nowMs(); } else { this.press(); this.diveHold = !!s.dive; } b.classList.add('held'); };
      this.bu = (e) => { if (this.riseHold && nowMs() - this.riseHold < TAP_MS) this.press(); this.riseHold = 0; this.diveHold = false; b.classList.remove('held'); };
      this.kdn = (e) => { e.preventDefault(); e.stopPropagation(); this.sinkHold = true; k.classList.add('held'); }; this.kup = () => { this.sinkHold = false; k.classList.remove('held'); };
      b.addEventListener('pointerdown', this.bd); k.addEventListener('pointerdown', this.kdn); for (const ev of ['pointerup', 'pointercancel', 'pointerleave']) { b.addEventListener(ev, this.bu); k.addEventListener(ev, this.kup); }
    }
  }
  ok() { const g = this.g, P = g.player; return g.state === 'play' && !g.paused && P && P.alive && P.swim === this.sw && !(g.cine && g.cine.active); }
  /** dive / surface (a tap) */
  press() {
    if (!this.ok()) return; const s = this.sw, m = s.m;
    if (!s.dive && this.tooBig && this.tooBig()) { const h = this.g.hud; if (h && h.toast) h.toast('TOO BIG TO DIVE', 'No sea in this world is deep enough to hide you now: you wade', 'warn'); else this.toast('Too big to dive: no sea here is deep enough'); return; }
    const on = s.toggle(); if (on && !s.on) this.toast('Too shallow to dive: swim further out'); else if (on && this.tooBig && !s.canHide(m.R, m.groundY)) this.toast('Too shallow to hide here: swim out to deeper water'); if (typeof window !== 'undefined' && window.dmHaptic) try { window.dmHaptic('tick'); } catch (e) { /* none */ } }
  toast(t) { const h = this.g.hud; if (h && h.feed) h.feed(t); }
  tick() {
    const g = this.g, p = g.pad, s = this.sw, pd = !!(p && p.on), under = s.free && s.dive && s.on, now = nowMs();
    // pad: D-pad down dives (tap) / sinks (hold) / surfaces (quick tap while under); a left-stick click dives or surfaces
    const dn = pd && p.down(13); if (dn && !this.padWas) { if (under) this.dTap = now; else { this.dTap = 0; this.press(); } } else if (!dn && this.padWas) { if (this.dTap && now - this.dTap < TAP_MS) this.press(); this.dTap = 0; } this.padWas = dn;
    const ls = pd && p.down(10); if (ls && !this.lsWas) this.press(); this.lsWas = ls;
    // DEEP: the vertical input of a free swimmer (Swimmer.stepFree)
    if (s.free) {
      let v = 0; s.riseHeld = false; if (under && this.ok()) {
        const k = g.keys || {}, P = s.m;
        if (k.KeyC && !(this.cTap && now - this.cTap < 90)) v -= 1; if (k.Space) v += 1;
        if (pd) { if (dn && !(this.dTap && now - this.dTap < 90)) v -= 1; if (p.down(12) || p.down(0)) v += 1; }
        if (this.sinkHold || this.diveHold) v -= 1; if (this.riseHold && now - this.riseHold > 90) v += 1;
        s.riseHeld = v > 0.5;   /* BREACH: an explicit rise (not the camera's pitch) builds speed (Swimmer.surgeStep) */
        const mv = Math.min(1, Math.hypot(P.in.x, P.in.z)), pe = (g.camPitch ?? 0.42) - 0.42, pf = Math.sign(pe) * Math.max(0, Math.abs(pe) - 0.12);   /* the camera's pitch steers a little while moving */
        if (v === 0 && mv > 0.2) v = -clamp(pf * 1.6, -0.7, 0.7) * mv;
      }
      s.vin = clamp(v, -1, 1);
    }
    if (this.btn) { this.btn.classList.toggle('show', !!s.on || s.dive); this.btn.classList.toggle('on', !!s.dive); const t = s.dive ? 'RISE' : 'DIVE'; if (this.btn.textContent !== t) this.btn.textContent = t; }
    if (this.sinkBtn) { const sh = !!(s.free && s.dive && s.on); this.sinkBtn.classList.toggle('show', sh); if (!sh && this.sinkHold) this.kup(); }
  }
  dispose() {
    if (typeof window !== 'undefined') { window.removeEventListener('keydown', this.kd); window.removeEventListener('keyup', this.ku); }
    if (this.btn) { this.btn.removeEventListener('pointerdown', this.bd); for (const ev of ['pointerup', 'pointercancel', 'pointerleave']) this.btn.removeEventListener(ev, this.bu); this.btn.classList.remove('show', 'on', 'held'); }
    if (this.sinkBtn) { this.sinkBtn.removeEventListener('pointerdown', this.kdn); for (const ev of ['pointerup', 'pointercancel', 'pointerleave']) this.sinkBtn.removeEventListener(ev, this.kup); this.sinkBtn.classList.remove('show', 'held'); }
    this.sw.vin = 0;
  }
}

// ---------------------------------------------------------------------------------------------- every mode: SwimSys
/** deepest water of a world (local units), and the biggest radius that can still get its head under there (Swimmer.canHide: depth > ~1.52 R) */
export const deepestOf = (w) => (w && w.deepest ? w.deepest() : 0);
export const HIDE_K = 1.55;
const keyHint = () => { const b = typeof document !== 'undefined' ? document.body.classList : null; return b && b.contains('touch') ? ['Tap DIVE', 'DIVE', 'hold SINK to go deeper, RISE to come up'] : b && b.contains('pad') ? ['D-pad down (or click the left stick)', 'D-pad down', 'hold D-pad down to go deeper, D-pad up or A to rise'] : ['Press C', 'C', 'hold C to go deeper, Space to rise']; };
/**
 * Swimming in every mode (Game.begin makes one, Game.step ticks it before the monsters move, Game.resetSession disposes it). Gives every monster a Swimmer (the people
 * of Survival excepted), the hero the dive input (C, D-pad down or a left-stick click, the DIVE thumb button) and the view under the surface, rebuilt when a tier swap
 * brings a new world (none in the space tiers). Chapter 7 (cfg.deep) has its own (js/story_deep.js): this one then does nothing.
 */
export class SwimSys {
  constructor(g) {
    this.g = g; this.off = !!((g.cfg && g.cfg.deep) || (g.story && g.story.deep)); this.list = []; this.view = null; this.input = null; this.w = null; this.warmed = false; this.ensT = 0;
    this.hint = { deep: false, sub: false, big: null }; this.deep = 0; this.pSw = null;
    if (!this.off) this.ensure();
  }
  /** a Swimmer for every monster that has none */
  ensure() {
    const g = this.g; for (const m of g.monsters) { if (m.swim || m.human || !m.alive) continue; this.list.push(new Swimmer(m, g, { player: m === g.player, mul: true })); }
    const P = g.player, ps = P && P.swim;
    if (ps && ps !== this.pSw) { if (this.input) this.input.dispose(); this.pSw = ps; this.input = new DiveInput(g, ps, { tooBig: () => this.tooBig(P) }); }
  }
  seaOK(w) { return !!w && w.mode !== 'space' && w.hasSea !== false; }
  /** no water in this world is deep enough to get the head of monster m under */
  tooBig(m) { return !m || this.deep < HIDE_K * m.R; }
  /** the biggest radius that can still hide in this world */
  hideR() { return this.deep / HIDE_K; }
  tick(dt) {
    const g = this.g; if (this.off) return;
    if (g.story && g.story.deep) { this.dispose(); this.off = true; return; }   /* chapter 7 took over */
    if (g.state !== 'play') { if (this.input && this.input.btn) { this.input.btn.classList.remove('show'); this.input.sinkBtn.classList.remove('show'); } return; }
    this.ensT -= dt; if (this.ensT <= 0) { this.ensT = 0.5; this.ensure(); }
    // a new world (start, tier swap): the deepest water, and the view under the surface (rebuilt: it hooks the world's fog)
    if (this.w !== g.world) {
      this.w = g.world; this.deep = deepestOf(g.world); this.hint.big = null;
      if (this.view) { this.view.dispose(); this.view = null; }
      if (this.seaOK(g.world)) { this.view = new UnderView(g, { night: g.world.moodKey === 'night', depth: true }); if (!this.warmed) { this.warmed = true; this.view.warm(); } }   /* the programs are compiled once (Game.warmup has them already); a rebuilt view reuses them */
    }
    if (this.view) this.view.tick(dt); if (this.input) this.input.tick(dt);
    for (const s of this.list) if (s.jets && !s.m.alive) s.jets.fold(dt);   /* a dead FERROX is not updated any more: its hull still folds away */
    // the scene that closes a match films its monsters above the water: they come up (a breach from the deep) and tread water upright (Swimmer.sceneRise)
    { const S = g.cine && g.cine.active; if (S && S !== this.sceneS && (g.ended || (g.endings && g.endings.played))) { this.sceneS = S; const A = (S.ctx && S.ctx.actors) || {}; for (const k in A) { const a = A[k]; if (a && a.swim && a.alive && !a.swallowed && a.swim.sceneRise) a.swim.sceneRise(); } } }
    // DEEP: under the water the camera may look up from below the body; back at the surface the limit eases back
    { const lo = this.view && this.view.camK > 0.5 ? -0.75 : 0.05, cur = g.pitchLo ?? 0.05; g.pitchLo = lo < cur ? lo : damp(cur, lo, 2.5, dt); if (g.camPitch < g.pitchLo) g.camPitch = g.pitchLo; }
    if (this.w && this.w.deepest && this.w.bathyV !== this.bv) { this.bv = this.w.bathyV; this.deep = deepestOf(this.w); }   /* an eaten island deepens the sea a little */
    this.hints();
  }
  /** the first time the hero is in water deep enough to dive; the first time it is hidden; the day it outgrows the deepest sea of its world */
  hints() {
    const g = this.g, P = g.player, s = P && P.swim, h = g.hud; if (!s || !P.alive || !h || !h.toast || (g.cine && g.cine.active) || (g.scale && g.scale.cin)) return;
    const can = s.on && !this.tooBig(P) && s.canHide(P.R, P.groundY);
    if (can && !this.hint.deep && !s.dive) { this.hint.deep = true; const [k] = keyHint(); h.toast('DEEP WATER', `${k} to dive. Under the surface nobody ashore can see you`, 'tier'); }
    if (s.sub && !this.hint.sub) { this.hint.sub = true; const kh = keyHint(); h.toast('HIDDEN', `People, the army and the other monsters lose you. ${kh[2][0].toUpperCase() + kh[2].slice(1)}. Bite near the surface to burst out`, 'tier'); }
    if (this.seaOK(g.world) && this.deep > 0) { const big = this.tooBig(P); if (this.hint.big === null) this.hint.big = big; else if (big && !this.hint.big) { this.hint.big = true; if (h.feed) h.feed('You have outgrown the deepest sea of this world: no more hiding under water'); } }
  }
  dispose() {
    for (const s of this.list) s.dispose(); this.list = [];
    if (this.view) { this.view.dispose(); this.view = null; } if (this.input) { this.input.dispose(); this.input = null; } this.pSw = null; this.g.pitchLo = 0.05; this.g.uwCam = false;
  }
}
