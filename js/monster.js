import * as THREE from 'three';
import { clamp, lerp, damp, dampAngle, angDiff, massToR, rToMass, smoothstep, skR, skU, metres, TAU, UNIT } from './util.js';
import { CELL, FH, CELL_MASS, CELL_SIZE } from './building.js';
import { SEA, PLAT } from './world.js';
import { seaMeal, seaEdge } from './farsea.js';   /* OPEN SEA */
import { wadeFloor } from './water_fx.js'; // ---- P1:water ----
import { buildMonster, animateMonster, PALETTES, growthM } from './monsterModel.js';
import { nukeRay } from './nuke.js';
const NUKE_HUSH = 0.42;   // seconds of dead silence between the end of the charge and the beam
import { CMB, hpLoss, knockDown, tickHealth, eatHeal, fxHit, popBig } from './combat_core.js';   // ---- P1:combat ---- health / knock-down
import { grabFx } from './eatfx.js';
import { tryGrab, heldTick } from './melee_grab.js';   /* MELEE: held before it is swallowed, and may break free */
import { tryBite, pushK, latched, heldBite } from './melee.js';   /* MELEE: the clinch and the chomp */
import { canUse, moveK } from './body.js';   /* BODY: lost parts */
import { attachKaiju } from './kaijuModel.js';   /* KAIJU: GLB models over the procedural one */   /* ---- EAT FX ---- grab -> mouth -> gulp presentation */
import { shoveEntity, worldHazards } from './combat_world.js';                  // ---- P1:combat ---- knock-over + the world fights back
export const formOfR = (R) => { const m = growthM(R); return m < 0.5 ? 0 : m < 1.5 ? 1 : m < 2.5 ? 2 : 3; };

export const START_R = 0.1;   // ---- SMALL START ---- a ~23 cm hatchling (was 1.1); every absolute-metre constant below is scaled with skR(R) so it plays like the same game, smaller
export const EAT_MAX = 1.25;   // largest edible item size, as a multiple of R
export const EAT_MIN = 0.045;  // smaller than this is crushed underfoot, no reward
export const SWALLOW = 1.3;    // monster can swallow another if R >= SWALLOW * other.R
export const CELL_EAT_R = CELL_SIZE / EAT_MAX; // 1.92: first R that can eat single building cells
export const BLD_EFF = 0.22; // fraction of a building's raw mass that becomes monster mass

// ---- pace / balance tunables (single source of truth; the headless harnesses may override fields at runtime) ----
export const PACE = {
  govC0: 0.042,      // growth governor: max fractional mass growth per second at R <= govR0 (before growth multipliers)
  govR0: 5.5,        // above this R the cap falls as (govR0 / R)^govExp
  govExp: 0.8,
  bankMax: 3.0,      // max massTarget / mass ("digest backlog"); anything above is discarded (satiety)
  speedA: 4.6, speedB: 2.2, speedExp: 0.8, speedSmallExp: 0.7,   // base speed = A + B * R^exp  (m/s)
  lamBase: 8.5, lamStop: 13, lamHeavy: 0.03, dashLam: 2.5, // velocity damping = lamBase / (1 + lamHeavy * R); x dashLam while dashing
  dmgScale: 0.4,     // monster-vs-monster damage multiplier
  dmgCapRatio: 2,    // attacker's effective mass is capped at this x the defender's mass
  formLatch: true,   // the model keeps the highest form reached even if damage shrinks the monster below the evolution size
  formFloor: false,  // alternative: hurt() mass floor at the current form's mass (creates an immunity band + swallow stalemates, see TUNING_LOG)
  armor: 0.02,      // military fire damage /= (1 + armor * R): a titan shrugs it off more than a hatchling (tested 0 / 0.02 / 0.04, see TUNING_LOG)
  envFloor: 0.85,   // military fire (non-monster damage) cannot cut a monster below this fraction of its peak mass
  verbGap: 20,       // min seconds between two brand-new (level 1) abilities for one monster
  unlockGap: 2.5,    // min seconds between any two ability unlock/upgrade events for one monster
  showdownMin: 200, showdownFrac: 0.5, showdownDefault: 480, // PvP gate: max(min, frac * timer (default when no timer)) seconds
};
const speedM = (R) => R >= 1.1 ? PACE.speedA + PACE.speedB * Math.pow(R, PACE.speedExp) : (PACE.speedA + PACE.speedB * Math.pow(1.1, PACE.speedExp)) * Math.pow(R / 1.1, PACE.speedSmallExp);   // below the reference size speed falls as R^0.7 (R 0.1 -> ~1.3 m/s: a quick critter, not a snail)
// ---- ONE WORLD ---- speed is a law of the monster's size in city metres, so it is the same number on both sides of a re-base. Above ~40 m the pace stops falling:
// a giant covers 1.25 of its own radius per second at any size (the old law, re-started in every bigger world, made the hero 6x faster in the frame after it grew).
export const GIANT_PACE = 1.25, HEAVY_R = 60;
/** gravity of a jump (live units / s^2): 34 m/s^2 for bodies up to R 20 (city metres), growing with size above that, so a jump of its own height takes the same two seconds for every giant.
 *  (A fixed 34 units/s^2 made the stomp of a 276 m monster last 5 s in the city and 0.6 s one frame later, when the unit of length changes.) */
export const jumpG = (R) => 34 * UNIT.u * Math.max(1, R / UNIT.u / 20);
const baseSpeed = (R) => { const u = UNIT.u, r = R / u; return u * Math.max(speedM(r), GIANT_PACE * r); };
const heavyR = (R) => Math.min(R / UNIT.u, HEAVY_R);
// Showdown gate: seconds before monster-vs-monster damage/stun and swallowing are enabled (0 = no rivals, no gate). HUD countdown uses this.
export function showdownTime(G) {
  const c = G.cfg; if (c && c.mode === 'survival') return c.truce ?? 40;   /* SURVIVAL: the monsters start fighting each other after a short truce */
  if (!c || c.mode === 'solo' || !(c.rivals && c.rivals.length)) return 0; if (c.mode === 'free' && c.truce >= 0) return c.truce;   /* FREE PLAY: 'Monsters can fight' in the menu; 0 = from the first second */
  return Math.min(Math.max(PACE.showdownMin, 300), Math.max(PACE.showdownMin, PACE.showdownFrac * (c.timer > 0 ? c.timer : PACE.showdownDefault)));   // capped: the default duel timer follows World scale (up to 60:00), the truce must not last 30 minutes
}
export const pvpOpen = (G) => G.elapsed >= showdownTime(G);
// mass at which each evolution form is entered (damage can never push a monster below its current form)
const FORM_R = (() => { const out = [0]; for (let f = 1; f <= 3; f++) { let lo = 0.5, hi = 80; for (let i = 0; i < 50; i++) { const mid = 0.5 * (lo + hi); if (growthM(mid) >= f - 0.5) hi = mid; else lo = mid; } out.push(hi * 1.001); } return out; })();
const FORM_MASS = FORM_R.map((r) => (r ? rToMass(r) : 0));

export const ABIL = {
  roar:   { id: 'roar',   cat: 'life',      name: 'Atomic Breath', key: 'Q',     th: [120, 400, 1200], R: [28, 50, 85], cd: [270, 270, 270] /* 4.5 min at every level: js/nuke_rules.js NUKE.cd */, icon: '☢', desc: 'Plant your feet and charge. You cannot move until it fires: one colossal beam, and an atomic explosion on the first thing it hits.' },
  dash:   { id: 'dash',   cat: 'vehicle',   name: 'Surge Dash',    key: 'SHIFT', th: [3, 20, 80],    R: [2.2, 5.5, 11], cd: [7, 6, 5],    icon: '»', desc: 'Burst of speed that rams rivals.' },
  stomp:  { id: 'stomp',  cat: 'structure', name: 'Quake Stomp',   key: 'SPACE', th: [40, 300, 2500], R: [6, 9, 12], cd: [9, 8, 7],    icon: '▼', desc: 'Leap and slam: shatters low floors, flings everything, stuns rivals.' },
  regen:  { id: 'regen',  cat: 'nature',    name: 'Verdant Skin',  key: 'PASSIVE', th: [5, 40, 150],  R: [1.7, 5, 10], cd: [0, 0, 0],    icon: '✚', desc: 'Heals wounds over time and hardens your hide.' },
  breath: { id: 'breath', cat: 'energy',    name: 'Heat Ray', key: 'F',     th: [2, 15, 60],    R: [2.8, 6.5, 12], cd: [0, 0, 0],    icon: '≋', desc: 'Hold to burn a beam through buildings, military and rivals.' },
  whirl:  { id: 'whirl',  cat: 'military',  name: 'Tail Whirl',    key: 'E',     th: [1, 6, 12],     R: [4, 8, 12], cd: [8, 7, 6],    icon: '↻', desc: 'Spin your tail: flings everything, hurts rivals, swats missiles.' },
};
/** seconds: when a computer rival may own the Atomic Breath (Monster.roarHeld), and the wait before its first shot */
export const AI_ROAR = { fight: 120, hero: 60, max: 420, first: 40 };
const UNLOCK_ORDER = ['dash', 'breath', 'regen', 'whirl', 'roar', 'stomp']; // tie-break when several verbs become available together
export const CAT_ABIL = { life: 'roar', vehicle: 'dash', structure: 'stomp', nature: 'regen', energy: 'breath', military: 'whirl' };
export const CAT_NAMES = { life: 'Life', vehicle: 'Vehicles', structure: 'Structures', nature: 'Nature', energy: 'Energy', military: 'Military' };

/** UNDER WATER two bodies can be over and under each other: is o within kR of m's radii + kO of its own, in all three directions, from m's body or from its jaws? */
export function wetReach(m, o, kR, kO) {
  const r = kR * m.R + kO * o.R, oy = o.y + 0.9 * o.R, p = m.mouthPos; if (Math.hypot(o.x - m.x, oy - (m.y + 0.9 * m.R), o.z - m.z) < r) return true;
  return Math.hypot(o.x - p.x, oy - p.y, o.z - p.z) < 0.6 * kR * m.R + kO * o.R;
}
const _tmpB = [];

export class Monster {
  constructor(game, o) {
    this.game = game; this.id = o.id; this.palKey = o.pal; this.pal = PALETTES[o.pal]; this.name = this.pal.name; this.isPlayer = !!o.player; this.isAI = !o.player;
    this.x = o.x; this.z = o.z; this.yaw = o.yaw || 0; this.spinOff = 0; this.vx = 0; this.vz = 0; this.vy = 0; this.kx = 0; this.kz = 0;
    const startR = o.startR ?? START_R; this.startMass = rToMass(startR);
    this.mass = this.startMass; this.massTarget = this.mass; this.R = massToR(this.mass); this.peakR = this.R;
    this.alive = true; this.eliminated = false; this.hpFlash = 0; this.wound = 0; this.wasted = 0; this.healed = 0; /* stats: bank overflow discarded / mass regenerated */ this.lastVerbT = -99; this.lastUnlockT = -99; this.stun = 0; this.invuln = 0; this.hit = 0; this.lastHurt = -99;
    this.hp = 1; this.downed = 0; this.downN = 0; this.envInv = 0; this.wind = null; this.hzT = Math.random() * 0.1; this._hurtSfx = -9; this._woundFx = 0;   // ---- P1:combat ---- hp 0..1, downed = seconds left on the ground
    this.growth = o.growth ?? 1; this.speedMul = o.speedMul ?? 1; this.catchup = 1;
    this.in = { x: 0, z: 0, breath: false }; this.air = false; this.wading = 0; this.inWater = false;
    this.cnt = { life: 0, vehicle: 0, structure: 0, nature: 0, energy: 0, military: 0 }; this.lvl = { roar: 0, dash: 0, stomp: 0, regen: 0, breath: 0, whirl: 0 };
    this.cd = { roar: 0, dash: 0, stomp: 0, whirl: 0, bite: 0 }; this.cdMax = { roar: 1, dash: 1, stomp: 1, whirl: 1, bite: 0.8 };
    this.nukeT = 0; this.nukeFire = 0; this.nukeDur = 3; this.heavy = 0;
    this.heat = 1; this.heatLock = 0; this.breathOn = false; this.breathT = 0; this.dashT = 0; this.whirlT = 0; this.roarT = 0; this.stompState = 0; this.stompT = 0;
    this.eaten = 0; this.eatenMass = 0; this.kills = 0; this.score = 0; this.eatT = 0; this.mouthPos = new THREE.Vector3(); this.chest = new THREE.Vector3();
    this.model = o.model || buildMonster(o.pal, (this.game.seed | 0) + this.id * 7 + 1); this.model.group.visible = true; game.scene.add(this.model.group);
    this.anim = { t: 0, phase: Math.random() * 6, stride: 4, speedN: 0, eat: 0, roar: 0, breath: 0, crouch: 0, hit: 0, air: 0, turn: 0, look: 0, tailSwing: 0, charge: 0, R: this.R, hurt: 0, down: 0, wind: 0, downSide: (o.id & 1) ? -1 : 1 };
    this.model.form = formOfR(this.R); this.maxForm = this.model.form; this.model.onEvolve = (f) => this.game.onEvolve(this, f);
    this.intro = o.intro ?? 3.2; this.introT = 0; this.y = -2.8 * this.R; this.groundY = 0; this.stepPh = 0;
    this.eatBudget = 0; this.bldT = Math.random() * 0.05; this.abilT = 0; this.lastTier = this.tierOf(this.R);
    this.guardYaw = undefined; this.low = 0; this.braced = false; this.hurtBy = null;   /* DUEL (js/duel.js): facing kept while the feet go elsewhere, crouch 0..1, stance that takes a blow, the last monster that hurt it */
    this.brain = null; this.startPos = { x: this.x, z: this.z };
    attachKaiju(this);   /* KAIJU */
    this.updateMouth(); this.applyTransform();
  }
  tierOf(R) { return Math.floor(Math.log(R / START_R) / Math.log(1.18)); }
  /** ENTRANCE: the size the model is drawn at (form latch, full form in every tier world): the same rule while entering as in play, so the look never switches when the entrance ends */
  formR() { return PACE.formLatch ? Math.max(this.R, FORM_R[this.maxForm] || 0, this.game.tier > 0 ? 17 : 0) : this.R; }

  // ------------------------------------------------------------------
  get maxSize() { return EAT_MAX * this.R; }
  get minSize() { return EAT_MIN * this.R; }
  speed() {
    let s = baseSpeed(this.R) * (this.melK ?? 1);   /* MELEE: slowed while it bites or is held by a mouth */
    s *= this.speedMul * (this.swimK || 1) * moveK(this) /* BODY */;   /* SWIM: a swimmer is faster than a wader (js/swim.js) */
    if (this.dashT > 0) s *= 2.0 + 0.25 * Math.max(0, this.lvl.dash - 1);
    if (this.wading > 0) s *= 1 - (0.2 + 0.18 * skR(this.R)) * this.wading;   // ---- SMALL START ---- a hatchling wades almost as fast as it walks (a fish swims ~0.9 m/s)
    if (this.breathOn) s *= 0.7;
    if (this.nukeT > 0 || this.nukeFire > 0) s = 0;
    if (this.whirlT > 0) s *= 0.5;
    if (this.stun > 0) s *= 0.15;
    if (this.hp < CMB.limpHp) s *= 1 - CMB.limpSlow * (1 - this.hp / CMB.limpHp);   // ---- P1:combat ---- a badly hurt monster limps
    return s;
  }
  ground(x, z, feetY) {
    const G = this.game, w = G.world.heightAt(x, z), c = G.city.groundY(x, z); let g = Math.max(w, c);
    if (this.R < CELL_EAT_R) { const s = G.city.surfaceAt(x, z, feetY, 0.55 * skR(this.R) + 0.4 * this.R); if (s > g) g = s; }
    if (this.toy) { const t = this.toy.h(x, z); if (t > g) g = t; }   // ---- PERSISTENT RIVALS ---- a rival left behind in the previous chapter stands on the toy island
    return g;
  }
  updateMouth() {
    const R = this.R, fx = Math.sin(this.yaw), fz = Math.cos(this.yaw);
    const mo = this.model.mouth, my = mo ? mo.y : 1.62, mz = (mo ? mo.z : 0.93) + 0.12;
    this.mouthPos.set(this.x + fx * mz * R, this.y + my * R, this.z + fz * mz * R);
    this.chest.set(this.x + fx * 0.3 * R, this.y + 1.2 * R, this.z + fz * 0.3 * R);
    const ck = this.model.chestK; if (ck) this.chest.set(this.x + fx * ck.z * R, this.y + ck.y * R, this.z + fz * ck.z * R);   /* KAIJU: the GLB's chest anchor */
  }
  applyTransform() {
    const g = this.model.group; g.position.set(this.x, this.y, this.z); g.rotation.set(0, this.yaw + this.spinOff, 0); g.scale.setScalar(this.R);
  }

  // ------------------------------------------------------------------
  // growth + damage
  // ------------------------------------------------------------------
  gain(mass, cat, units = 1, e = null) {
    const G = this.game; if (e) mass *= 1 + 1.4 * (1 - smoothstep(1.0, 6.5, this.R)); { const lk = G.tierDef?.lateK; if (lk) mass *= 1 + lk * smoothstep(G.tierDef.lateR0 ?? 8, G.tierDef.lateR1 ?? 40, this.R); /* ---- MASSIVE ---- late-game growth boost: eating the last of a map makes you tower over it */ } mass *= this.growth * G.cfg.growth * this.catchup; this.massTarget += mass; this.score += mass * (G.tierDef?.scoreMul ?? 1) /* ---- SCALE ---- */; this.eaten += units > 0 ? 1 : 0; this.eatenMass += mass; this.lastGain = mass; /* FRENZY: js/combo.js reads what this meal added */
    if (cat && units > 0) this.addCount(cat, units);
  }
  addCount(cat, units) { this.cnt[cat] += units; this.unlockAbility(CAT_ABIL[cat]); }
  /** a computer rival's Atomic Breath (level 1): never the moment fighting opens. It waits AI_ROAR.fight seconds after the truce, and AI_ROAR.hero seconds after the hero has its own
   *  (a hero who never earns it holds the rivals back for AI_ROAR.max seconds of open fighting at most). Scripted bosses (js/story_fission.js) set their level themselves. */
  roarHeld() {
    const G = this.game, P = G.player; if (this.isPlayer || this.isRemote || !this.brain || this.lvl.roar > 0) return false; const open = G.elapsed - showdownTime(G);
    if (open < AI_ROAR.fight) return true; if (!P || P.human || P === this || open > AI_ROAR.max) return false;
    return !(P.lvl.roar > 0) || G.elapsed - (P.roarAt ?? -1e9) < AI_ROAR.hero;
  }
  // an ability level needs BOTH its eat-count threshold (A.th) and a minimum size (A.R), so verbs arrive spread across the evolution forms
  unlockAbility(id) {
    const A = ABIL[id], c = this.cnt[A.cat]; let L = 0; for (let i = 0; i < 3; i++) { if (c >= A.th[i] && (this.R >= A.R[i] || this.game.tier > 0 /* ---- SCALE ---- tier worlds: counts only */)) L = i + 1; else break; }
    const cur = this.lvl[id], G = this.game; if (L <= cur) return; if (id === 'roar' && cur === 0 && this.roarHeld()) return;
    if (G.t - this.lastUnlockT < PACE.unlockGap) return;                                     // one unlock event at a time (retried by the periodic check)
    if (cur === 0) { if (G.t - this.lastVerbT < PACE.verbGap) return; this.lastVerbT = G.t; } // brand-new verbs arrive well apart
    this.lastUnlockT = G.t; this.lvl[id] = cur + 1; if (id === 'roar' && cur === 0) { this.roarAt = G.elapsed; if (this.brain && !this.isRemote) this.cd.roar = this.cdMax.roar = AI_ROAR.first * (0.8 + 0.6 * Math.random()); /* a rival's first one still has to build up */ } G.onAbility(this, id, cur + 1);          // levels are granted one step at a time (L1 is always announced as an unlock)
  }
  // progress toward an ability's next level: count and size gates separately (for the HUD)
  abilityNext(id) { const A = ABIL[id], L = this.lvl[id]; if (L >= 3) return null; const c = this.cnt[A.cat]; return { level: L + 1, th: A.th[L], R: A.R[L], cnt: c, countOk: c >= A.th[L], sizeOk: this.R >= A.R[L] || this.game.tier > 0 /* ---- SCALE ---- */ }; }
  // massTarget / mass (>= 1): how much eaten mass is still being digested (growth governor backlog); HUD "digesting" meter
  get digest() { return Math.min(PACE.bankMax, Math.max(1, this.massTarget / this.mass)); } // clamped to [1, bankMax]: the raw ratio can exceed bankMax for a frame (a big gain lands after the bank trim; measured up to 3.4 at growth 1, 4.0 at growth 4)
  // ---- P1:combat ---- every hit goes through here: mass loss (as before) AND health. hpAmt >= 0: explicit hp damage (world hazards), else hp is derived from the mass the hit removes.
  hurt(src, amount, kind = 'hit', dx = 0, dz = 0, hpAmt = -1) {
    if (!this.alive || this.invuln > 0 || this.intro > 0 || this.caught) return 0;
    const G = this.game, isMon = !!src && src !== this && src instanceof Monster;
    if (isMon) { // monster-vs-monster: closed before the showdown, softened and mass-capped after it
      if (!pvpOpen(G)) return 0;
      if (kind === 'breath' && !this.akGuard && !(src && src.akGuard)) amount *= CMB.rayPvp; else if (this.braced) amount *= CMB.brace;
      amount *= PACE.dmgScale * Math.min(1, PACE.dmgCapRatio * this.mass / Math.max(1, src.mass));
    } else {
      if (this.envInv > 0 && kind !== 'shell') return 0;   // brief mercy window after a hit from the world
      if (PACE.armor && kind !== 'nuke') { const a = 1 + PACE.armor * this.R; amount /= a; if (hpAmt > 0) hpAmt /= a; } // military fire: a titan shrugs it off more than a hatchling does
    }
    const L = this.lvl.regen, arm = L >= 3 ? 0.6 : L >= 2 ? 0.8 : 1; amount *= arm; if (hpAmt > 0) hpAmt *= arm;
    if (this.downed > 0) amount *= CMB.downDmg;
    const loss = hpLoss(this, amount, hpAmt, isMon), want = amount;
    // floor: never below the start mass, never below the mass of the evolution form the monster is in (damage cannot un-evolve), and
    // non-monster fire (military shells) can wound but never cut a monster below envFloor x its peak size (no endless late-game shrinking)
    const formFloor = PACE.formFloor ? FORM_MASS[this.model.form] || 0 : 0, peakFloor = isMon || kind === 'nuke' ? 0 : PACE.envFloor * rToMass(this.peakR),   /* an atomic blast is the one thing that can cut a titan far below its peak */ floor = Math.max(this.startMass, formFloor, peakFloor); amount = Math.min(amount, Math.max(0, this.massTarget - floor));
    if (amount <= 0 && loss <= 0) return 0;
    if (amount > 0) {
      this.massTarget -= amount; this.mass = Math.max(Math.min(floor, this.mass), this.mass - amount * 0.7); this.wound = Math.min(this.wound + amount, this.massTarget * 0.8);
      if (src && src !== this && src.alive) { const f = kind === 'bite' ? src.biteF ?? 0.4 /* MELEE: part of the piece may lie on the ground instead */ : kind === 'breath' ? 0.12 : 0.2; src.massTarget += amount * f; src.score += amount * f; }
    } else amount = 0;
    if (isMon) { this.hurtBy = src; if (this.wind && !this.braced && loss > 0.14 && kind !== 'breath') this.wind = null;   /* DUEL: a solid hit breaks a wind-up */ }
    this.hit = kind === 'bite' ? Math.max(this.hit, clamp(0.25 + 3 * loss, 0.3, 1)) : 1; this.lastHurt = G.t;
    const d = Math.hypot(dx, dz);
    if (d > 0 && kind !== 'breath') {
      if (hpAmt >= 0) { const k = (kind === 'shell' ? 2 : CMB.hazKb * (0.5 + Math.min(1, loss / 0.2))) * Math.max(0.2, skR(this.R)); this.kx += (dx / d) * k; this.kz += (dz / d) * k; }
      else { const k = Math.min(14, 4 + 5 * Math.sqrt(Math.max(want, 0) / (this.mass + 1)) * 4) * (src ? Math.min(2, src.R / this.R) : 1); this.kx += (dx / d) * k; this.kz += (dz / d) * k; }
    }
    if (kind !== 'breath') { G.fx.sparks(this.chest.x, this.chest.y, this.chest.z, Math.min(3, this.R * 0.4), 8, this.pal.glowHex); if (loss > 0.02) this.model.flash = Math.max(this.model.flash, kind === 'bite' ? 0.14 : 0.5); }
    if (loss > 0) {
      this.hp = Math.max(0, this.hp - loss); if (!isMon && kind !== 'shell') this.envInv = CMB.envInv;
      if (G.t - this._hurtSfx > (kind === 'breath' ? 0.5 : 0.3)) { this._hurtSfx = G.t; G.sfx(kind === 'breath' ? 'sizzle' : 'hurt', this.x, this.z, clamp(0.35 + loss * 2.5, 0.35, 1), this.R, this); }
      if (this.isPlayer && loss > 0.03 && kind !== 'breath') { G.fx.addShake(Math.min(0.7, 0.18 + loss)); const f = G.hud && G.hud.feel; if (f) { if (f.kick) f.kick(0.02 + 0.05 * loss); if (f.haptic) f.haptic(25); } }
      fxHit(this, kind, loss, dx, dz);
      if (this.hp <= 0 && !(this.downed > 0)) knockDown(this, src, floor);
    }
    return amount > 0 ? amount : 1e-9;
  }
  /** ---- P1:combat ---- telegraphed attack (AI): rears back for t seconds, then bites / casts. Returns false when it cannot start. */
  windup(id, t) {
    if (this.wind || this.stun > 0 || this.downed > 0 || this.intro > 0 || this.air) return false; if (id === 'bite' ? this.cd.bite > 0 : !this.can(id)) return false;
    this.wind = { id, t }; const G = this.game; G.fx.glow(this.mouthPos.x, this.mouthPos.y, this.mouthPos.z, this.R * 1.3, t + 0.1, this.pal.glowHex, 1.6); return true;
  }
  /** ---- P1:combat ---- wounds smoke and spit embers (existing emitters only), more the lower the health */
  woundFx(dt) {
    const hurt = 1 - this.hp; if (hurt < 0.4) return; this._woundFx -= dt; if (this._woundFx > 0) return; this._woundFx = 0.55 - 0.35 * hurt + Math.random() * 0.2;
    const G = this.game, R = this.R, a = Math.random() * TAU, x = this.x + Math.sin(a) * 0.45 * R, z = this.z + Math.cos(a) * 0.45 * R, y = this.y + (this.downed > 0 ? 0.5 : 0.9 + Math.random() * 0.7) * R, sz = Math.max(0.12 * R, Math.min(R * 0.45, 6));
    G.fx.smoke(x, y, z, sz, 1, 0x241a18); if (hurt > 0.65) G.fx.sparks(x, y, z, Math.min(2.5, R * 0.3), 3, 0xff4a20);
  }
  stunFor(t) { if (this.intro > 0 || this.invuln > 0 || this.braced && t < 1.5) return; this.hit = Math.max(this.hit, 0.6); const now = this.game.t; if (now < (this.stunGuard || 0)) return; t = Math.min(t, CMB.stunMax); this.stunGuard = now + t + CMB.stunGap; this.stun = Math.max(this.stun, t); this.breathOn = false; }

  // ------------------------------------------------------------------
  // main update
  // ------------------------------------------------------------------
  update(dt) {
    if (!this.alive) return;
    if (this.humanTick) return this.humanTick(dt);   /* SURVIVAL: the person moves by its own rules (survivor.js) */
    if (this.caught) return heldTick(this, dt);   /* MELEE: in somebody's jaws or hand */
    const G = this.game, R0 = this.R; this.anim.t += dt;
    // timers
    for (const k in this.cd) if (this.cd[k] > 0) this.cd[k] -= dt * (this.lvl.regen >= 3 ? 1 : 1);
    this.stun = Math.max(0, this.stun - dt); this.invuln = Math.max(0, this.invuln - dt);
    if (this.stun > 0.05 && !(this.downed > 0) && this.intro <= 0 && (this._dzT = (this._dzT || 0) - dt) <= 0) { this._dzT = 0.25; const a = G.t * 7; G.fx.sparks(this.x + Math.sin(a) * 0.5 * R0, this.y + 2.05 * R0, this.z + Math.cos(a) * 0.5 * R0, Math.min(2.5, R0 * 0.3), 3, 0xfff2a0); }
    this.hit = Math.max(0, this.hit - dt * 2.4); this.eatT = Math.max(0, this.eatT - dt * 3);
    // mass smoothing. Growth governor: positive growth is rate-limited to a fraction of current mass per second; what is eaten faster waits in
    // massTarget (digesting, see get digest) up to bankMax x mass (the excess is discarded = satiety). Damage / shrinking is not limited.
    const bankCap = this.mass * PACE.bankMax; if (this.massTarget > bankCap) { this.wasted += this.massTarget - bankCap; this.massTarget = bankCap; }
    let dm = (this.massTarget - this.mass) * (1 - Math.exp(-(this.massTarget > this.mass ? 3.2 : 8) * dt));
    if (dm > 0) { const cap = PACE.govC0 * Math.min(1, Math.pow(PACE.govR0 / this.R, PACE.govExp)) * this.growth * (this.isPlayer ? G.cfg.growth : 1) * this.catchup * (G.tierDef?.govMul ?? 1) /* ---- SCALE ---- */ * (1 + (G.tierDef?.lateGov ?? 0) * smoothstep(G.tierDef?.lateR0 ?? 8, G.tierDef?.lateR1 ?? 40, this.R)); dm = Math.min(dm, this.mass * cap * dt); }
    this.mass = Math.max(this.startMass * 0.5, this.mass + dm);
    this.R = massToR(this.mass); this.peakR = Math.max(this.peakR, this.R);
    this.abilT -= dt; if (this.abilT <= 0) { this.abilT = 0.4; for (const id of UNLOCK_ORDER) this.unlockAbility(id); } // size-gated levels unlock as R grows
    // regen
    if (this.lvl.regen > 0 && this.wound > 0 && G.t - this.lastHurt > 1.0) { const h = Math.min(this.wound, this.massTarget * [0.006, 0.012, 0.022][this.lvl.regen - 1] * dt); this.wound -= h; this.massTarget += h; this.healed += h; }
    // intro emergence
    if (this.intro > 0) { this.updateIntro(dt); return; }
    tickHealth(this, dt);   // ---- P1:combat ---- regen / knock-down timer / get-up
    const R = this.R, can = this.stun <= 0;
    // ---- movement ----
    let ix = this.in.x, iz = this.in.z; const il = Math.hypot(ix, iz); if (il > 1) { ix /= il; iz /= il; }
    const rooted = this.nukeT > 0 || this.nukeFire > 0;   // charging / firing the big breath: feet planted
    if (!can || rooted) { ix = 0; iz = 0; }
    const sp = this.speed(); const want = il > 0.05 && !rooted ? 1 : 0;
    // weight: from about house size up a monster cannot pivot or change direction freely. It turns at a limited rate, walks where it faces, and each footfall checks its advance.
    const hR = heavyR(R), hv = this.air || !can || rooted ? 0 : smoothstep(2.5, 9, hR) * (this.dashT > 0 ? 0.45 : 1); this.heavy = damp(this.heavy || 0, hv, 6, dt);
    let tvx = ix * sp, tvz = iz * sp, hd = 0; const face = this.guardYaw !== undefined && can && !rooted && !this.air && this.whirlT <= 0 && !this.breathOn;   /* DUEL: footwork: the body faces the rival, the feet step aside (0.7) or back (0.55 of the pace) */
    if (face && want) { const c = (ix * Math.sin(this.yaw) + iz * Math.cos(this.yaw)) / Math.max(0.05, il), k = c > 0 ? 0.7 + 0.3 * c * c : 0.7 + 0.15 * c; tvx *= k; tvz *= k; this.anim.rev = c < -0.35 ? -1 : c > -0.15 ? 1 : this.anim.rev; } else this.anim.rev = 1;
    if (hv > 0 && want && can && !face && this.whirlT <= 0 && !this.breathOn) { hd = angDiff(this.yaw, Math.atan2(ix, iz)); const al = Math.max(0, Math.cos(hd)), k = Math.min(1, il) * (0.2 + 0.8 * al * Math.sqrt(al)); tvx = lerp(tvx, Math.sin(this.yaw) * sp * k, hv); tvz = lerp(tvz, Math.cos(this.yaw) * sp * k, hv); }
    const lam = (this.air ? 1.2 : (want ? PACE.lamBase : PACE.lamStop) * (this.dashT > 0 ? PACE.dashLam : 1)) / (1 + PACE.lamHeavy * heavyR(R)); // big monsters are heavier (up to 60 m: past that the weight stays, see heavyR) (slower to start/stop), dash stays snappy
    this.vx = damp(this.vx, tvx, lam, dt); this.vz = damp(this.vz, tvz, lam, dt);
    this.kx = damp(this.kx, 0, 3.5, dt); this.kz = damp(this.kz, 0, 3.5, dt);
    const spd = Math.hypot(this.vx, this.vz), gait = this.swim && this.swim.on ? this.swim.pulse ?? 1 /* SWIM: no footfalls in the water: the speed follows the strokes */ : 1 - 0.55 * this.heavy * Math.cos(2 * this.anim.phase) * clamp(spd / Math.max(0.01, 0.45 * sp), 0, 1);   // the body all but halts as a foot lands, then heaves forward
    let nx = this.x + (this.vx * gait + this.kx) * dt, nz = this.z + (this.vz * gait + this.kz) * dt;
    const turnMax = lerp(7, 1.25, hv) / (1 + 0.012 * Math.max(0, hR - 9));
    if (face) { const gd = angDiff(this.yaw, this.guardYaw), rt = clamp(gd * 5, -Math.min(turnMax, 3.2), Math.min(turnMax, 3.2)); this.guardW = damp(this.guardW || 0, rt, 7, dt); this.yaw += this.guardW * dt; this.anim.turn = damp(this.anim.turn, clamp(gd * 0.8, -1, 1), 6, dt); }
    else if (hv > 0 && want && can && this.whirlT <= 0 && !this.breathOn) { this.yaw += clamp(hd * 5 * dt, -turnMax * dt, turnMax * dt); this.anim.turn = damp(this.anim.turn, clamp(hd * 0.8, -1, 1), 6, dt); }
    else if (spd > 0.5 * Math.max(0.2, skR(R)) && can && this.whirlT <= 0 && !this.breathOn) { const ty = Math.atan2(this.vx, this.vz); const before = this.yaw; this.yaw = dampAngle(this.yaw, ty, (this.swim && this.swim.on ? 3.2 : 9) / (1 + 0.02 * heavyR(R)), dt);   /* SWIM: a long body swims round in an arc, it does not spin on the spot */  this.anim.turn = damp(this.anim.turn, clamp(angDiff(before, ty) * 0.8, -1, 1), 6, dt); } else this.anim.turn = damp(this.anim.turn, 0, 6, dt);
    if (this.breathOn && this.faceYaw !== undefined) { const d = angDiff(this.yaw, this.faceYaw), mx = lerp(8, 1.7, hv) * dt; this.yaw += clamp(d * (1 - Math.exp(-8 * dt)), -mx, mx); }   /* a titan sweeps its beam slowly */
    // collisions: buildings (small), big entities, other monsters
    const p = { x: nx, z: nz };
    if (R < CELL_EAT_R) G.city.collide(p, 0.5 * R, this.y + 0.35, this.y + Math.min(2.3 * R, FH * 0.92));
    this.collideEntities(p, dt);
    for (const o of G.monsters) { if (o === this || !o.alive || o.intro > 0) continue; if ((this.subm || o.subm) && (this.y > o.y + 2.3 * o.R || o.y > this.y + 2.3 * R)) continue; /* SWIM: a deep diver passes under a swimmer */ const dx = p.x - o.x, dz = p.z - o.z, d = Math.hypot(dx, dz) || 0.01, rr = 0.62 * (R + o.R); if (d < rr) { const push = (rr - d) * (o.mass / (o.mass + this.mass)) * pushK(this, o); p.x += dx / d * push; p.z += dz / d * push; if (this.dashT > 0 && o.stun <= 0 && G.t - (this._ramT || 0) > 0.8 && pvpOpen(G)) {
          this._ramT = G.t;
          if (o.dashT > 0 && this.vx * o.vx + this.vz * o.vz < 0) { // ---- P1:combat ---- two dashes meet head-on: a clash, both are thrown back and dazed
            o._ramT = G.t; const kb = CMB.clashKb + 0.5 * baseSpeed(Math.max(R, o.R)), w = o.mass / (o.mass + this.mass);
            this.hurt(o, 0.012 * Math.min(this.mass, o.mass) / PACE.dmgScale, 'clash', dx, dz); o.hurt(this, 0.012 * Math.min(this.mass, o.mass) / PACE.dmgScale, 'clash', -dx, -dz);
            this.kx += dx / d * kb * w * 2; this.kz += dz / d * kb * w * 2; o.kx -= dx / d * kb * (1 - w) * 2; o.kz -= dz / d * kb * (1 - w) * 2; this.dashT = 0; o.dashT = 0; this.stunFor(CMB.clashStun); o.stunFor(CMB.clashStun); if (this.isPlayer || o.isPlayer) popBig(G, 'CLASH!', 2);
            const mx = 0.5 * (this.chest.x + o.chest.x), my = 0.5 * (this.chest.y + o.chest.y), mz = 0.5 * (this.chest.z + o.chest.z); G.fx.flash(mx, my, mz, (R + o.R) * 1.4, 0xffffff); G.fx.ring(mx, this.y + 0.3 * R, mz, (R + o.R) * 2.5, 0xfff0c0, 0.7); G.fx.sparks(mx, my, mz, Math.min(4, R * 0.6), 18, 0xfff0c0);
            G.sfx('hit', mx, mz, 1, R); G.sfx('thud', mx, mz, 1, R); if (this.isPlayer || o.isPlayer) { G.fx.addShake(1.0); const f = G.hud && G.hud.feel; if (f && f.kick) f.kick(0.05); }
          } else { o.hurt(this, 0.03 * (1 + 0.3 * this.lvl.dash) * this.mass, 'ram', dx * -1, dz * -1); o.stunFor(0.9); G.sfx('hit', this.x, this.z, 1, R); G.fx.flash(o.chest.x, o.chest.y, o.chest.z, R, 0xfff0c0); if (this.isPlayer || o.isPlayer) G.fx.addShake(0.6); }
        } } }
    seaEdge(this, p, dt);   /* OPEN SEA: the world's limit (js/farsea.js) */
    this.x = p.x; this.z = p.z;
    // ---- height / jumping / water ----
    const g = this.ground(this.x, this.z, this.y); this.groundY = g; const floorY = wadeFloor(G.world, g, R, this.x, this.z); /* ---- P1:water ---- feet under the surface at every size */
    const depth = Math.max(0, SEA - g); this.inWater = depth > 0.15 * R; this.wading = clamp((depth - 0.12 * R) / (1.0 * R), 0, 1);
    const wasAir = this.air;
    if (this.swim && this.swim.step(this, g, floorY, dt)) { /* STORY:water a swimmer floats, dives and lunges (js/swim.js; only monsters given a Swimmer) */ }
    else if (this.stompState === 1 || this.vy > 0 || this.y > floorY + 0.15 * UNIT.u + 0.1 * R * smoothstep(10, 60, R / UNIT.u) /* a giant walking downhill steps down, it does not take off */) {
      this.vy -= jumpG(R) * dt; this.y += this.vy * dt; this.air = true;
      if (this.y <= floorY) { this.y = floorY; this.air = false; if (this.vy < -4 * UNIT.u) this.land(-this.vy / UNIT.u); this.vy = 0; if (this.stompState === 1) { this.stompState = 0; this.shockwave(); } }
    } else { this.air = false; const k = this.y < floorY ? 1 - Math.exp(-22 * dt) : 1 - Math.exp(-30 * dt); this.y += (floorY - this.y) * k; if (Math.abs(this.y - floorY) < 0.005) this.y = floorY; }
    if (this.air && !wasAir) { /* took off */ }
    // ---- eating ----
    if (this.subm && !(this.downed > 0)) this.swallowCheck();   /* UNDER WATER: rivals in reach of its jaws (sea life: js/sealife.js) */
    if (!(this.downed > 0) && !this.subm /* STORY:water a hidden swimmer eats nothing else but by lunging */) {   // ---- P1:combat ---- a monster on the ground eats nothing
    this.eatEntities(dt);
    this.bldT -= dt; if (this.bldT <= 0) { this.bldT = 0.05; this.eatBuildings(); }
    this.swallowCheck();
    }
    // ---- abilities ----
    this.updateAbilities(dt, can);
    // ---- footsteps / FX ----
    this.footsteps(dt, spd);
    // ---- anim ----
    const a = this.anim, effSpd = spd;
    a.speedN = damp(a.speedN, clamp(effSpd / Math.max(0.3, baseSpeed(R)), 0, 1.4), 8, dt); a.stride = clamp(effSpd / (R * lerp(1.5, 0.44, this.heavy) + 0.2 * skU(R)), 1.4, lerp(7.5, 3.3, this.heavy)) * (this.dashT > 0 ? 1.2 : 1); a.heavy = this.heavy;   /* heavy bodies take real steps (about 1.4 R each) instead of sliding */
    if (this.swipeT > 0) { this.swipeT -= dt; const u = clamp(1 - this.swipeT / 0.5, 0, 1); a.swipe = Math.sin(Math.PI * u); a.swipeU = u; a.swipeSide = this.swipeSide; } else a.swipe = 0;
    a.eat = damp(a.eat, this.eatT > 0 ? 1 : 0, 14, dt); a.roar = damp(a.roar, this.roarT > 0 ? 1 : 0, 10, dt); a.breath = damp(a.breath, this.breathOn || this.nukeFire > 0 ? 1 : 0, 10, dt);
    a.crouch = damp(a.crouch, this.stompState === 1 ? 0 : Math.max(this.inWater ? 0.18 * this.wading : 0, 0.75 * this.low), this.low > 0 ? 5 : 8, dt); a.hit = this.hit; a.air = damp(a.air, this.air ? 1 : 0, 10, dt);
    a.hurt = damp(a.hurt, 1 - this.hp, 4, dt); a.down = damp(a.down, this.downed > 0.4 ? 1 : 0, this.downed > 0 ? 8 : 4.5, dt); a.wind = damp(a.wind, this.wind ? 1 : 0, 18, dt); this.woundFx(dt);   // ---- P1:combat ---- injury drives the model
    a.look = damp(a.look, this.guardYaw !== undefined && this.duelAt !== undefined ? clamp(angDiff(this.yaw, this.duelAt) / 0.55, -1.8, 1.8) /* DUEL: the eyes stay on the rival */ : clamp(this.in.look || 0, -1, 1), 5, dt); a.charge = damp(a.charge, this.dashT > 0 || this.whirlT > 0 ? 1 : this.nukeT > 0 ? 0.3 + 1.5 * (1 - this.nukeT / this.nukeDur) : 0, 8, dt);
    if (this.whirlT > 0) { this.spinOff += dt * TAU * 2.4; } else { this.spinOff = damp(this.spinOff, Math.round(this.spinOff / TAU) * TAU, 8, dt); if (Math.abs(this.spinOff) < 0.001) this.spinOff = 0; }
    a.R = PACE.formLatch ? Math.max(R, FORM_R[this.maxForm] || 0, G.tier > 0 ? 17 : 0 /* ---- SCALE ---- full form in every tier world */) : R; animateMonster(this.model, a, dt); { const gl = 1 + 0.18 * G.tier; this.tierGlow = this.tierGlow === undefined ? gl : damp(this.tierGlow, gl, 0.4, dt); /* eased over a few seconds: the hide must not flash at the change of world */ if (this.tierGlow !== 1) this.model.U.uGlowAmt.value *= this.tierGlow; } // ---- SCALE ---- the creature glows brighter each ascension // latch: a monster that evolved never reverts to an earlier form
    this.updateMouth(); this.applyTransform();
    // tier change
    const tr = this.tierOf(this.R); if (tr !== this.lastTier) { if (tr > this.lastTier) G.onTier(this, this.R); this.lastTier = tr; }
  }

  updateIntro(dt) {
    if (this.ent && this.ent.run(this, dt)) return;   /* ENTRANCE (js/entrance.js): stride / wade / drift; the code below is the classic rise */
    const G = this.game; this.introT += dt; const u = clamp(this.introT / this.intro, 0, 1), R = this.R;
    const floorY = wadeFloor(G.world, this.ground(this.x, this.z, 0), R, this.x, this.z); /* ---- P1:water ---- */
    this.y = lerp(-2.7 * R, floorY, smoothstep(0, 0.8, u)); this.vy = 0;
    this.anim.roar = u > 0.62 && u < 0.95 ? 1 : 0; this.roarT = this.anim.roar;
    this.anim.speedN = 0; this.anim.crouch = 0; this.anim.stride = 2;
    if (Math.random() < 0.6) G.fx.spray(this.x + (Math.random() - 0.5) * R * 1.6, SEA, this.z + (Math.random() - 0.5) * R * 1.6, R * 0.7, 3, 1);
    if (!this._emFx && u > 0.35) { this._emFx = true; G.fx.ring(this.x, SEA + 0.2, this.z, R * 4, 0xdfffff, 1.1); G.sfx('splash', this.x, this.z, 1); }
    if (!this._roarFx && u > 0.66) { this._roarFx = true; G.sfx('roar', this.x, this.z, 1, this.R, this); if (this.isPlayer) G.fx.addShake(0.9); G.fx.ring(this.x, SEA + 0.5, this.z, R * 6, this.pal.glowHex, 1.2); }
    this.anim.R = this.formR() /* ENTRANCE: was the raw R, which drew a hatchling during the rise in every tier world */; animateMonster(this.model, this.anim, dt);
    this.updateMouth(); this.applyTransform(); this.model.group.visible = true;
    if (u >= 1) { this.intro = 0; this.invuln = 1.2; }
  }

  land(v) {
    const G = this.game, R = this.R, M = metres(R); if (M > 1.5) { G.fx.dust(this.x, this.y + 0.2 * UNIT.u, this.z, R * 0.8, 6); }   // v: city metres / s
    if (M > 3 && v > 8) { G.sfx('thud', this.x, this.z, Math.min(1, v / 30)); if (this.isPlayer) G.fx.addShake(Math.min(0.6, M * 0.02 + 0.1)); }
  }
  footsteps(dt, spd) {
    const a = this.anim, ph = a.phase / Math.PI; const f = Math.floor(ph);
    if (this.air || (this.swim && (this.swim.on || this.swim.br || this.swim.lunging))) { this.stepPh = f; return; }   /* SWIM: a swimmer takes no steps (it stamped, splashed and shook the camera with every stride of the walk cycle) */
    if (f !== this.stepPh) {
      this.stepPh = f; if (spd > 1.5 * Math.max(0.2 * UNIT.u, skU(this.R))) {
        const G = this.game, R = this.R, U = UNIT.u, M = metres(R), xl = Math.max(0, M - 60),   // M: every threshold is in city metres, or a monster's steps go silent and soft each time the unit of length changes
          side = (f & 1) ? 1 : -1, c = Math.cos(this.yaw), s = Math.sin(this.yaw);
        const px = this.x + c * side * 0.4 * R + s * 0.2 * R, pz = this.z - s * side * 0.4 * R + c * 0.2 * R;
        if (this.inWater && this.wading > 0.1) G.fx.spray(px, SEA, pz, Math.min((3 + 0.9 * xl) * U, R * 0.45), 4, 1);
        else if (M > 1.3) G.fx.dust(px, this.y + 0.1 * U, pz, Math.min(R * 0.4, (6 + 0.75 * xl) * U), M > 6 ? 3 : 2, 0xa89e8c, 0.6);
        if (M > 2.5) G.sfx('step', px, pz, Math.min(1, M / 25 + 0.1), R, this);
        G.destroy.abil.footstep(this, px, pz); // DESTROY-B4: footfall ring / cracks / lamp posts / sprouts
        if (this.isPlayer && M > 3) G.fx.addShake(Math.min(0.4, 0.02 + M * 0.004 + 0.1 * (this.heavy || 0)) * (1 - 0.4 * smoothstep(120, 2500, M)));
      }
    }
  }

  // ------------------------------------------------------------------
  // collisions with entities that are too big to eat
  // ------------------------------------------------------------------
  collideEntities(p, dt = 0) {
    const G = this.game, R = this.R, maxS = this.maxSize, ents = G.ents, topS = CMB.topBig * maxS, bs = baseSpeed(R), blockS = maxS * (G.tier > 0 ? 1.6 : 1); /* ---- SCALE ---- tier worlds: only things clearly bigger than the hero block it (no pockets between half-edible giants) */
    if (G.tier > 0 && this._ghostT > 0) { this._ghostT -= dt; return; } // ---- SCALE ---- anti-softlock: pushed by giants for >1.5 s without making headway -> the giants let the hero squeeze through for 1.6 s
    let hits = 0;
    ents.query(p.x, p.z, 0.5 * R + 14 * skR(R) + 2, (e) => {
      if (!e.alive || e.abs || e.size <= blockS || e.indoor || e.furn || e.k.ai !== 'static' || e.r < 0.25 * skR(R) || e.k.cat === 'life' || e.k.passable /* ---- SCALE ---- */) return;
      if (e.y > this.y + 2.2 * R || e.y + e.size * 0.2 < this.y - 4 * skR(R) || e.y + e.k.dims[1] * e.s < this.y + 0.3 * skR(R)) return;
      if (e.y > this.y + 2 * R) return;
      const dx = p.x - e.x, dz = p.z - e.z, d = Math.hypot(dx, dz) || 0.01, rr = 0.5 * R + (e.k.colR != null ? e.k.colR * e.s : Math.min(e.r * 0.85, e.size * 0.45)); /* colR: trunk/post radius in model units, so the space under canopies and signs is walkable */
      if (d < rr) {
        if (e.top && e.top.s === 2) return;   // ---- P1:combat ---- a thing lying on its side is stepped over
        if (dt > 0 && e.size <= topS) { const vn = -((this.vx + this.kx) * dx + (this.vz + this.kz) * dz) / d; if (vn > 0.3 * bs) shoveEntity(G, e, this, -dx / d, -dz / d, (vn / bs) * Math.sqrt(Math.min(4, this.mass / Math.max(1e-9, e.mass))) * (this.dashT > 0 ? 2.6 : 1) * CMB.shovePw, vn); }   // ---- P1:combat ---- similar size: shove it, maybe tip it over
        p.x = e.x + dx / d * rr; p.z = e.z + dz / d * rr; hits++;
      }
    });
    worldHazards(this, dt, 0.5 * R + 14 * skR(R) + 2, bs);   // ---- P1:combat ---- crabs pinch, people kick, big movers ram, debris falls
    if (G.tier > 0 && dt > 0) { // ---- SCALE ---- wedged = pushed by a giant while trying to move yet making < 30% of the way (no per-frame allocation)
      const stuck = hits > 0 && Math.hypot(this.in.x, this.in.z) > 0.4 && Math.hypot(p.x - this.x, p.z - this.z) < 0.3 * dt * this.speed();
      if (stuck) { this._pinT = (this._pinT || 0) + dt; if (this._pinT > 1.5) { this._ghostT = 1.6; this._pinT = 0; } } else if (this._pinT > 0) this._pinT = Math.max(0, this._pinT - 2 * dt);
    }
  }

  // ------------------------------------------------------------------
  // eating things
  // ------------------------------------------------------------------
  eatEntities(dt) {
    const G = this.game, ents = G.ents, R = this.R, maxS = this.maxSize, minS = this.minSize;
    const sk = skR(R), reach = 1.35 * R + 0.5 * sk, qr = reach + Math.min(maxS * 0.6, 14) + sk;
    const top = this.y + 2.3 * R, bot = this.y - 0.6 * sk; let budget = 40 + Math.floor(R * 2);
    const self = this; const cx = this.x, cz = this.z;
    ents.query(cx, cz, qr, (e) => {
      if (budget <= 0 || !e.alive || e.abs || (e.torn && G.t - e.born < 1.3)) return;   /* MELEE: a piece just bitten off is seen to fall first */
      const dx = e.x - cx, dz = e.z - cz, d = Math.hypot(dx, dz); const rr = reach + Math.min(e.r * 0.5, maxS * 0.3);
      if (d > rr) return;
      const fly = e.k.ai === 'heli' || e.k.ai === 'jet'; const topLim = fly ? this.y + 3.4 * R + 4 : top;
      if (e.y > topLim || e.y + e.size * 0.5 < bot) return;
      if (e.size > maxS) return;
      if (e.size < minS && !(G.world.isles && (e.cat === 'nature' || e.cat === 'structure'))) { if (d < 0.8 * R + 0.3 * sk) { G.crush(e, self); budget--; } return; }   /* ---- SCALE ---- in the sea worlds a piece of land is never too small to eat: whoever swallows lands whole takes the islets, towns and woods between them as well (they were only trodden flat, and only when stepped on) */
      if (e.k.ai === 'jet') return; // too fast to grab; use breath
      budget--; self.grab(e);
    });
  }
  grab(e) {
    const G = this.game; const k = e.k; const m = e.mass;
    if (e.chunk) { G.ents.beginAbsorb(e, this, 0.2); this.massTarget += m; this.score += m * 0.5; eatHeal(this, m * 2.5); this.eatT = 0.35; G.onEat(this, e); G.sfx('gulp', e.x, e.z, 0.7, this.R); G.fx.glow(e.x, e.y + e.size * 0.4, e.z, e.size * 2, 0.3, e.tint, 1.4); return; }   // ---- P1:combat ---- a shed monster chunk: plain mass (no growth bonus, not world progress), heals
    G.ents.beginAbsorb(e, this, 0.22 + Math.min(0.35, e.size * 0.04)); grabFx(this, e);   /* ---- EAT FX ---- a living thing on screen is snatched, held and gulped (presentation only) */
    this.gain(e.k.name === 'Rubble' ? m * BLD_EFF : k.sea ? m * seaMeal(this) : m, e.cat, 1, e); if (!k.sea) G.eatenMass += m; G.onEat(this, e);   /* sea life (js/sealife.js) feeds the monster but is not world progress */ this.eatT = 0.35; eatHeal(this, m);
    if (e.size > this.R * 0.35) { G.fx.dust(e.x, e.y + e.size * 0.3, e.z, Math.min(6, e.size * 0.5), 4); G.sfx('crunch', e.x, e.z, clamp(e.size / (this.R * 1.25), 0.2, 1)); }
    else if (this.isPlayer && Math.random() < 0.35) G.sfx('pop', e.x, e.z, 0.4);
    if (e.k.cat === 'energy' && e.size > 2) G.fx.sparks(e.x, e.y + e.size * 0.5, e.z, 1.2, 8, 0x9ad8ff);
    if (e.k.cat === 'vehicle' && e.size > 2.5) G.fx.sparks(e.x, e.y + 1, e.z, 1.5, 6);
  }

  eatBuildings() {
    const R = this.R; if (R < CELL_EAT_R || this.intro > 0) return;
    const G = this.game, city = G.city, D = G.destroy;
    const L = Math.max(0, Math.floor(Math.log2(EAT_MAX * R / CELL_SIZE) + 1e-6)), s = 1 << L, bs = CELL * s;
    const fx = Math.sin(this.yaw), fz = Math.cos(this.yaw);
    const zones = [[this.x + fx * 0.45 * R, this.y + 1.1 * R, this.z + fz * 0.45 * R, 1.3 * R], [this.mouthPos.x, this.mouthPos.y, this.mouthPos.z, 0.9 * R]];
    let fxBudget = 14, any = false;
    for (const [cx, cy, cz, rz] of zones) {
      const list = city.nearBuildings(cx, cz, rz + 2, _tmpB);
      for (const b of list) {
        const nbx = Math.ceil(b.nx / s), nby = Math.ceil(b.ny / s), nbz = Math.ceil(b.nz / s);
        const i0 = Math.max(0, Math.floor((cx - rz - b.x0) / bs - 0.5)), i1 = Math.min(nbx - 1, Math.ceil((cx + rz - b.x0) / bs - 0.5));
        const j0 = Math.max(0, Math.floor((cy - rz - b.baseY) / bs - 0.5)), j1 = Math.min(nby - 1, Math.ceil((cy + rz - b.baseY) / bs - 0.5));
        const k0 = Math.max(0, Math.floor((cz - rz - b.z0) / bs - 0.5)), k1 = Math.min(nbz - 1, Math.ceil((cz + rz - b.z0) / bs - 0.5));
        let got = 0, gx = 0, gy = 0, gz = 0, ng = 0;
        for (let j = j0; j <= j1; j++) for (let k = k0; k <= k1; k++) for (let i = i0; i <= i1; i++) {
          const px = b.x0 + (i + 0.5) * bs, py = b.baseY + (j + 0.5) * bs, pz = b.z0 + (k + 0.5) * bs;
          const dx = px - cx, dy = py - cy, dz = pz - cz; if (dx * dx + dy * dy + dz * dz > rz * rz) continue;
          const n = b.eatBlock(i, j, k, L, null); if (!n) continue;
          got += n; ng++; gx += px; gy += py; gz += pz;
          const x0 = i * s, y0 = j * s, z0 = k * s;
          G.ents.removeInCells(b, x0, y0, z0, x0 + s, y0 + s, z0 + s, (e) => { this.gain(e.mass, e.cat, 1, e); G.eatenMass += e.mass; G.onEat(this, e); });
          if (fxBudget > 0) { fxBudget--; D.eatFx(this, b, px, py, pz, bs, n); } // DESTROY-B4: dust sized by R, debris, torn-off chunk flying to the mouth, swallow ring
        }
        if (got) {
          let mass = got * CELL_MASS * 1.25; mass -= D.spillEaten(this, b, gx / ng, gy / ng, gz / ng, mass, bs); /* DESTROY-B4: ~10% of a big bite stays as eatable rubble (mass-neutral) */ this.gain(mass * BLD_EFF, 'structure', got * 0.25); if (this.isPlayer) G.combo?.eat(this, this.lastGain); /* FRENZY */ G.eatenMass += mass; this.eatT = 0.5; any = true; eatHeal(this, mass * BLD_EFF);
          G.sfx('crunch', gx / ng, gz / ng, clamp(Math.sqrt(got) / 12 + 0.25, 0.25, 1)); G.feedAdd(this, 'Building chunk', ng);
          if (b.supportDirty) D.mark(b, this);
          if (b.count <= 0) G.onBuildingGone(b, this);
        }
      }
    }
    if (any && this.isPlayer) G.fx.addShake(0.05 + Math.min(0.1, R * 0.003));
  }

  swallowCheck() {
    const G = this.game; if (this.intro > 0 || this.stun > 1.5 || !pvpOpen(G) || !canUse(this, 'bite') /* BODY: no head, no meal */) return; if (this.subm && !(this.swim && this.swim.free)) return;
    for (const o of G.monsters) {
      if (o === this || !o.alive || o.intro > 0 || o.swallowed || o.human || (o.subm && !(o.swim && o.swim.free)) /* STORY:water chapter 7's own swimmers are safe under the surface */) continue;   /* SURVIVAL: only a monster that is hunting the person swallows it (survivalAI) */
      if (this.R < (o.downed > 0 ? CMB.downSwallow : SWALLOW) * o.R || latched(o, this) || this.clutch) continue;   // ---- P1:combat ---- a knocked-down rival can be swallowed by anything its own size or bigger
      if (this.subm || o.subm) { if (wetReach(this, o, 0.95, 0.55)) G.swallow(this, o); continue; }
      const d = Math.hypot(o.x - this.x, o.z - this.z); if (d < 0.95 * this.R + 0.55 * o.R && !tryGrab(G, this, o)) G.swallow(this, o);
    }
  }

  // ------------------------------------------------------------------
  // abilities
  // ------------------------------------------------------------------
  can(id) { return this.lvl[id] > 0 && canUse(this, id) /* BODY */ && this.cd[id] <= 0 && this.stun <= 0 && this.intro <= 0 && this.alive && this.whirlT <= 0 && this.stompState === 0 && !(this.nukeT > 0 || this.nukeFire > 0) && !(this.game.scale && this.game.scale.cin); } // integration: no casts during the ascension cinematic
  startCd(id) { const A = ABIL[id]; this.cdMax[id] = A.cd[Math.max(0, this.lvl[id] - 1)]; this.cd[id] = this.cdMax[id]; }
  cast(id) {
    if (!this.can(id) || this.air) return false;
    if (id === 'stomp' && this.swim && this.swim.free && this.swim.dive && this.swim.on) return false;   /* SWIM: under the water Space / A rise instead (js/swim.js DiveInput) */
    switch (id) {
      case 'roar': return this.castNuke();
      case 'dash': this.dashT = 1.2 + 0.35 * (this.lvl.dash - 1); this.startCd('dash'); this.game.sfx('dash', this.x, this.z, 0.8); this.game.fx.glow(this.x, this.y + this.R, this.z, this.R * 3, 0.4, this.pal.glowHex); return true;
      case 'stomp': {
        const L = this.lvl.stomp, R = this.R; this.vy = Math.sqrt(2 * jumpG(R) * (0.7 + 0.12 * L) * R) + 2 * UNIT.u; this.stompState = 1; this.air = true; this.startCd('stomp');
        this.vx += Math.sin(this.yaw) * R * 0.5; this.vz += Math.cos(this.yaw) * R * 0.5; this.game.sfx('jump', this.x, this.z, 0.7); return true;
      }
      case 'whirl': this.whirlT = 0.95; this.whirlHitT = 0; this.startCd('whirl'); this.game.sfx('whirl', this.x, this.z, 0.9); return true;
    }
    return false;
  }
  // ---- the big breath: stand, charge, one colossal beam, an atomic explosion on the first thing it hits ----
  castNuke(aim) {
    const G = this.game, L = this.lvl.roar; this.startCd('roar'); this.nukeDur = [3.4, 3.1, 2.8][L - 1]; this.nukeT = this.nukeDur; this.nukeHushed = false; this.nukeAim = aim || null; this.nukeFx = 0;
    this.dashT = 0; if (this.breathOn) { this.breathOn = false; G.sndBeam(this, false); }
    G.sndCharge(this, true, this.nukeDur - NUKE_HUSH); G.fx.ring(this.x, this.y + 0.4, this.z, 3 * this.R, this.pal.glowHex, 0.9); return true;
  }
  updateNuke(dt, can) {
    const G = this.game, R = this.R, o = this.mouthPos;
    if (this.nukeT > 0) {
      if (!can || this.downed > 0) { this.nukeT = 0; this.cd.roar = Math.min(this.cd.roar, 15); G.sndCharge(this, false); return; }   // knocked out of it: the charge is lost
      this.nukeT -= dt; const k = clamp(1 - this.nukeT / this.nukeDur, 0, 1), q = this.nukeAim; if (q && q.alive) this.faceYaw = Math.atan2(q.x - this.x, q.z - this.z);
      if (this.faceYaw !== undefined) { const d = angDiff(this.yaw, this.faceYaw), mx = 0.85 * dt; this.yaw += clamp(d, -mx, mx); }
      // light gathers in the throat, sparks are drawn in, the ground trembles
      G.fx.glow(o.x, o.y, o.z, R * (0.5 + 1.9 * k * k), 0.1, k > 0.8 ? 0xffffff : this.pal.glowHex, 1.2 + 2.2 * k);
      this.nukeFx -= dt; if (this.nukeFx <= 0) { this.nukeFx = 0.07; const a = Math.random() * TAU, rr = R * (1.6 + 2 * Math.random()), py = this.y + R * (0.4 + 2 * Math.random());
        G.fx.sparks(this.x + Math.cos(a) * rr, py, this.z + Math.sin(a) * rr, Math.min(3, R * 0.25), 2 + (4 * k | 0), k > 0.6 ? 0xffffff : this.pal.glowHex);
        if (Math.random() < 0.25 + 0.5 * k) G.fx.ring(this.x, this.y + 0.4, this.z, R * (1.2 + 2.4 * k), this.pal.glowHex, 0.5);
        if (this.isPlayer) G.fx.addShake(0.05 + 0.16 * k); }
      if (!this.nukeHushed && this.nukeT <= NUKE_HUSH) { this.nukeHushed = true; G.sndHush(this, NUKE_HUSH); }
      if (this.nukeT <= 0) { this.nukeT = 0; this.fireNuke(); }
    }
    if (this.nukeFire > 0) {
      this.nukeFire -= dt; const B = this.nukeBeam, u = clamp(this.nukeFire / 0.35, 0, 1), w = B.w * (0.25 + 0.75 * u), n = Math.min(44, Math.ceil(B.len / Math.max(2, w * 0.9)));
      for (let i = 0; i < n; i++) { const t = (i + Math.random()) / n * B.len, px = o.x + B.dx * t, py = o.y + B.dy * t, pz = o.z + B.dz * t; G.fx.beam(px, py, pz, B.dx * R * 2, B.dy * R * 2, B.dz * R * 2, w * 1.5, 0x9feaff); if (i % 2 === 0) G.fx.beam(px, py, pz, B.dx * R * 2, B.dy * R * 2, B.dz * R * 2, w * 0.7, 0xffffff); }
      G.fx.glow(o.x + B.dx * w, o.y + B.dy * w, o.z + B.dz * w, w * 3.2, 0.12, 0xffffff, 3); if (this.isPlayer) G.fx.addShake(0.25 * u);
      if (this.nukeFire <= 0) this.nukeFire = 0;
    }
  }
  fireNuke() {
    const G = this.game, R = this.R, o = this.mouthPos, len = 26 * R + 60; let yaw = this.yaw, pitch = -0.07, best = null, bd = 1e9;
    for (const m of G.monsters) { if (m === this || !m.alive || m.intro > 0) continue; const dx = m.chest.x - o.x, dz = m.chest.z - o.z, d = Math.hypot(dx, dz); if (d > len || d < 0.5 * R || d >= bd) continue; if (Math.abs(angDiff(yaw, Math.atan2(dx, dz))) < (this.isPlayer ? 0.17 : 0.3)) { bd = d; best = m; } }   // a rival close to the line of fire is aimed at properly
    if (best) { yaw = Math.atan2(best.chest.x - o.x, best.chest.z - o.z); pitch = Math.atan2(best.chest.y - o.y, bd); }
    const cp = Math.cos(pitch), dir = { x: Math.sin(yaw) * cp, y: Math.sin(pitch), z: Math.cos(yaw) * cp }, h = nukeRay(G, this, o, dir, len);
    this.nukeFire = 1.15; this.nukeBeam = { dx: dir.x, dy: dir.y, dz: dir.z, len: Math.max(R, h.t), w: 0.6 * R + 2 }; this.roarT = 1.3; this.kx -= dir.x * R * 1.6; this.kz -= dir.z * R * 1.6;
    G.sndLaser(this); G.fx.flash(o.x, o.y, o.z, R * 5, 0xffffff); G.atomic(h.x, h.y, h.z, 1.5 * R, this, null, { nuke: true }); if (this.isPlayer) G.fx.addShake(1.3);
  }
  shockwave() {
    const G = this.game, R = this.R, L = this.lvl.stomp || 1; const radius = ((3.6 + 0.9 * (L - 1)) * R + 5 * UNIT.u) * G.destroy.abil.quakeMul(this); // DESTROY-B4: roar + stomp = bigger quake
    G.fx.ring(this.x, this.y + 0.3, this.z, radius * 0.55, 0xffe0b0, 0.8); G.fx.ring(this.x, this.y + 0.3, this.z, radius * 0.3, 0xffffff, 0.6); G.fx.dust(this.x, this.y + 0.3, this.z, Math.min(R * 2.4, 40), 14, 0xb8ae9c);
    G.destroy.abil.stomp(this, L, radius); // DESTROY-B4: quake ring, cracks, crater, collapse of weak buildings
    G.sfx('quake', this.x, this.z, 1, R); if (this.isPlayer) G.fx.addShake(1.0); else if (G.player && Math.hypot(G.player.x - this.x, G.player.z - this.z) < 80 + 4 * R) G.fx.addShake(0.5);
    if (G.sealife && G.sealife.lev) G.sealife.lev.struck(this, this.x, this.y, this.z, radius * 0.6, 0.9, 'stomp');   /* the hunters of the sea (js/leviathan.js) */
    const maxS = this.maxSize * 3.2;
    G.ents.query(this.x, this.z, radius, (e) => {
      if (!e.alive || e.abs || e.size > maxS || e.indoor || e.furn) return; const dx = e.x - this.x, dz = e.z - this.z, d = Math.hypot(dx, dz) || 1; if (d > radius) return;
      if (e.k.ai === 'heli' || e.k.ai === 'jet') return; const f = (1 - d / radius) * 0.9 + 0.3; e.launch ? 0 : 0;
      if (e.size > this.maxSize && e.k.cat !== 'life' && shoveEntity(G, e, this, dx / d, dz / d, 1.2 + 3 * f, (2 + 6 * f) * Math.max(0.15, skR(R)))) return;   // ---- P1:combat ---- a thing about my size is knocked over by the quake, not thrown
      G.ents.launch(e, dx / d * (6 + 12 * f) * (1 + R * 0.04), 7 + 14 * f + Math.min(18, R * 0.9), dz / d * (6 + 12 * f) * (1 + R * 0.04), 2 + Math.random() * 5, this);
    });
    G.destroy.breakSphere(this.x, this.y + 0.3 * R, this.z, Math.min(radius, 1.7 * R + 3), this, 0.5, 700, this.y + 1.4 * R);
    for (const o of G.monsters) { if (o === this || !o.alive || !pvpOpen(G)) continue; const d = Math.hypot(o.x - this.x, o.z - this.z); if (d < radius + o.R * 0.5 && !o.air) { o.hurt(this, (0.025 + 0.012 * L) * this.mass, 'stomp', o.x - this.x, o.z - this.z); o.stunFor(1.2 + 0.4 * L); } }
  }
  updateAbilities(dt, can) {
    const G = this.game, R = this.R; this.updateNuke(dt, can);
    if (this.roarT > 0) this.roarT -= dt;
    // dash
    if (this.dashT > 0 && this.inWater && G.sealife && G.sealife.lev) G.sealife.lev.struck(this, this.chest.x, this.chest.y, this.chest.z, 1.2 * this.R, 1.1, 'dash');
    if (this.dashT > 0) { this.dashT -= dt; if (Math.random() < 0.8 && !(this.swim && (this.swim.on || this.swim.lunging))) G.fx.dust(this.x - Math.sin(this.yaw) * R * 0.4, this.y + 0.2, this.z - Math.cos(this.yaw) * R * 0.4, R * 0.5, 2, 0xc8c0b0); }
    G.destroy.abil.swipe(this, dt); G.destroy.abil.dash(this, dt); // DESTROY-B4: plow capsule, shoved / flipped vehicles, scrape marks
    G.destroy.abil.regen(this, dt); // DESTROY-B4: Verdant Skin sprouts / repairs scorch
    // whirl
    if (this.whirlT > 0) {
      if (this.inWater && G.sealife && G.sealife.lev) G.sealife.lev.struck(this, this.chest.x, this.chest.y, this.chest.z, 2.4 * this.R, 1.2, 'whirl'); this.whirlT -= dt; this.whirlHitT -= dt; G.destroy.abil.whirl(this, this.lvl.whirl, dt); // DESTROY-B4: tail sweep carves cells every frame, wind streaks, thrown debris
      if (this.whirlHitT <= 0) {
        this.whirlHitT = 0.15; const L = this.lvl.whirl, rad = (2.7 + 0.25 * (L - 1)) * R + 2, maxS = this.maxSize * 4;
        G.ents.query(this.x, this.z, rad, (e) => {
          if (!e.alive || e.abs || e.size > maxS || e.indoor || e.furn || e.k.ai === 'jet') return; const dx = e.x - this.x, dz = e.z - this.z, d = Math.hypot(dx, dz) || 1; if (d > rad || d < 0.6 * R) return;
          if (e.size <= this.maxSize && e.k.cat !== 'life') return; if (e.y > this.y + 1.6 * R) return;
          const tx = -dz / d, tz = dx / d; if (e.size > this.maxSize && e.k.cat !== 'life' && shoveEntity(G, e, this, dx / d * 0.7 + tx * 0.7, dz / d * 0.7 + tz * 0.7, 3.4, (3 + 0.5 * R) * Math.max(0.15, skR(R)))) return;   // ---- P1:combat ---- the tail sweeps a similar-size thing off its feet
          G.ents.launch(e, (dx / d * 0.7 + tx * 0.7) * (10 + R * 0.8), 5 + Math.random() * 8 + R * 0.4, (dz / d * 0.7 + tz * 0.7) * (10 + R * 0.8), 6, this);
        });
        const a0 = this.spinOff; // DESTROY-B4: (the three sample spheres moved to AbilFX.whirl, which sweeps the tail path every frame)
        for (const o of G.monsters) { if (o === this || !o.alive || !pvpOpen(G)) continue; const d = Math.hypot(o.x - this.x, o.z - this.z); if (d < rad + o.R * 0.5) { if (G.t - (o._whT || 0) > 0.45) { o._whT = G.t; o.hurt(this, (0.03 + 0.012 * L) * this.mass, 'whirl', o.x - this.x, o.z - this.z); o.stunFor(0.6); G.sfx('hit', o.x, o.z, 1); } } }
        G.killProjectilesNear(this.x, this.y + R, this.z, rad);
        G.fx.dust(this.x + Math.sin(a0 + 3) * rad * 0.7, this.y + 0.3, this.z + Math.cos(a0 + 3) * rad * 0.7, R * 0.8, 3, 0xc8c0b0);
      }
    }
    // breath
    const L = this.lvl.breath; this.heatLock = Math.max(0, this.heatLock - dt);
    const want = L > 0 && this.in.breath && can && canUse(this, 'breath') && this.heatLock <= 0 && this.intro <= 0 && this.stompState === 0 && this.heat > 0.04 && !this.air && !(this.nukeT > 0 || this.nukeFire > 0);
    if (want && !this.breathOn) { this.breathOn = true; this.breathT = 0; G.sndBeam(this, true); }
    if (!want && this.breathOn) { this.breathOn = false; G.sndBeam(this, false); if (this.heat <= 0.04) { this.heatLock = 2.0; } }
    if (this.breathOn) {
      this.heat -= dt * [0.26, 0.22, 0.18][L - 1]; if (this.heat <= 0) { this.heat = 0; this.breathOn = false; G.sndBeam(this, false); this.heatLock = 2.2; }
      this.breathT += dt; this.fireBreath(dt, L);
    } else if (this.heat < 1) this.heat = Math.min(1, this.heat + dt * (this.heatLock > 0 ? 0.1 : 0.2) * (1 + 0.3 * L));
    // bite
    if (this.wind) { const w = this.wind; w.t -= dt; if (this.stun > 0) this.wind = null; else if (w.t <= 0) { this.wind = null; if (w.id === 'bite') this.bite(); else this.cast(w.id); } }   // ---- P1:combat ---- AI attacks are telegraphed
    if (this.in.bite) { this.in.bite = false; this.bite(); }
  }
  bite() {
    const G = this.game; if (heldBite(this) || !canUse(this, 'bite') || this.cd.bite > 0 || this.stun > 0 || this.intro > 0 || this.air) return; this.cd.bite = this.cdMax.bite; const mel = tryBite(this); if (!mel) { this.eatT = 0.6; G.sfx('bite', this.x, this.z, 0.7); }
    const fx = Math.sin(this.yaw), fz = Math.cos(this.yaw); if (!this.subm && this.inWater && G.sealife && G.sealife.bitten) G.sealife.bitten(this, this.mouthPos.x + fx * 0.5 * this.R, this.mouthPos.y - 0.4 * this.R, this.mouthPos.z + fz * 0.5 * this.R, 1.5 * this.R);   /* afloat: a hunter at the surface (under water js/swim.js snap has done it) */
    if (mel) return;   /* MELEE: a lunge at a rival: js/melee.js lands it. The snap below only finds a person (or nobody) */
    for (const o of G.monsters) {
      if (o === this || !o.alive || o.intro > 0) continue; const dx = o.x - this.x, dz = o.z - this.z, d = Math.hypot(dx, dz); if (d > 1.7 * this.R + 0.7 * o.R) continue; if ((this.subm || o.subm) && !wetReach(this, o, 1.7, 0.7)) continue;
      const dot = (dx * fx + dz * fz) / (d || 1); if (dot < 0.35) continue;
      const fin = o.downed > 0, dmg = this.hurtOther(o, 0.045 * Math.min(this.mass, o.mass * 2.2) * (fin ? CMB.finisher : 1), 'bite', dx, dz); if (dmg > 0) { G.sfx(fin ? 'chomp' : 'hit', o.x, o.z, 1, this.R); if (fin) { if (this.isPlayer) popBig(G, 'FINISHER', 3); G.fx.sparks(o.chest.x, o.chest.y, o.chest.z, Math.min(4, o.R * 0.6), 16, o.pal.glowHex); G.fx.ring(o.x, o.y + 0.3 * o.R, o.z, o.R * 2.2, 0xff6040, 0.6); } G.fx.flash(o.chest.x, o.chest.y, o.chest.z, this.R * 0.8, 0xffe0b0); if (this.isPlayer || o.isPlayer) G.fx.addShake(0.35); }
    }
  }
  hurtOther(o, amount, kind, dx, dz) { return o.hurt(this, amount, kind, dx, dz); }

  fireBreath(dt, L) {
    const G = this.game, R = this.R; const fx = Math.sin(this.yaw), fz = Math.cos(this.yaw);
    const len = (10 + 7 * R) * (1 + 0.18 * (L - 1)) + 10, w = 0.35 * R + 1.1 + 0.3 * L, pitch = -0.1;
    const dir = { x: fx * Math.cos(pitch), y: Math.sin(pitch), z: fz * Math.cos(pitch) }; const o = this.mouthPos;
    this.beam = { ox: o.x, oy: o.y, oz: o.z, dx: dir.x, dy: dir.y, dz: dir.z, len, w };
    // visuals
    const n = Math.min(30, Math.ceil(len / Math.max(1.5, w * 1.1)));
    for (let i = 0; i < n; i++) { const t = (i + Math.random()) / n * len; G.fx.beam(o.x + dir.x * t, o.y + dir.y * t, o.z + dir.z * t, dir.x * 8 * R * 0.2, dir.y * 3, dir.z * 8 * R * 0.2, w * (0.7 + 0.8 * t / len), 0x8fe8ff); }
    G.fx.glow(o.x + dir.x * w, o.y + dir.y * w, o.z + dir.z * w, w * 2.4, 0.12, 0xffffff, 2);
    if (Math.random() < 0.6) { const t = len * (0.6 + 0.4 * Math.random()); G.fx.sparks(o.x + dir.x * t, o.y + dir.y * t, o.z + dir.z * t, Math.min(3, w * 0.3), 3, 0x9ad8ff); }
    this.beamT = (this.beamT || 0) - dt; if (this.beamT > 0) return; this.beamT = 0.09;
    const tickDt = 0.09;
    // monsters
    for (const m of G.monsters) {
      if (m === this || !m.alive || m.intro > 0 || !pvpOpen(G)) continue; const rx = m.x - o.x, rz = m.z - o.z, d = Math.hypot(rx, rz); if (d > len + m.R) continue;
      const t = clamp(rx * dir.x + rz * dir.z, 0, len), px = o.x + dir.x * t, pz = o.z + dir.z * t, dd = Math.hypot(m.x - px, m.z - pz); const py = o.y + dir.y * t;
      if (dd < w + 0.55 * m.R && py < m.y + 2.4 * m.R + w && py > m.y - w) { m.hurt(this, (0.05 + 0.016 * L) * this.mass * tickDt, 'breath', 0, 0); m.hit = Math.max(m.hit, 0.5); { const rr = clamp(R / Math.max(0.01, m.R), 0.15, 3), pk = 1.75 * m.R * Math.pow(rr, 1.2) * tickDt * (1 + 0.15 * (L - 1)); m.kx += dir.x * pk; m.kz += dir.z * pk; }   /* SIZE BALANCE: the beam shoves a smaller rival back along it and barely moves a bigger one */ G.fx.fire(m.chest.x, m.chest.y, m.chest.z, m.R * 0.5, 2); G.fx.sparks(m.chest.x, m.chest.y, m.chest.z, Math.min(3, m.R * 0.3), 2, 0xffa040); }
    }
    if (G.sealife && G.sealife.lev) G.sealife.lev.beam(this, o, dir, len, w, 0.11 + 0.03 * L);
    // entities along the beam
    let budget = 26; const midx = o.x + dir.x * len * 0.5, midz = o.z + dir.z * len * 0.5;
    G.ents.query(midx, midz, len * 0.5 + w + 8, (e) => {
      if (budget <= 0 || !e.alive || e.abs) return; if (e.k.cat === 'life' && e.size < this.minSize) return; if (e.k.ai === 'static' && e.size < this.minSize) return;
      const rx = e.x - o.x, rz = e.z - o.z, t = rx * dir.x + rz * dir.z; if (t < 0 || t > len) return; const px = o.x + dir.x * t, pz = o.z + dir.z * t, dd = Math.hypot(e.x - px, e.z - pz); if (dd > w + e.r * 0.5) return;
      const py = o.y + dir.y * t; if (e.y > py + w + e.size || e.y + e.size < py - w - 6) return;
      if (e.size > this.maxSize * 2.5) return; if (e.indoor || e.furn) return;
      budget--; G.blast(e, this);
    });
    // buildings along the beam
    if (L >= 1) G.destroy.abil.breath(this, o, dir, len, w, L); // DESTROY-B4: carve + char + ignite along the beam (limited penetration; L3 pierces)
    if (this.isPlayer) G.fx.addShake(0.12 + Math.min(0.18, R * 0.004));
  }
}
