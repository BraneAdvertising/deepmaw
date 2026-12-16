/* ENTRANCE (js/entrance.js): how each monster comes on at the start of a game. One place decides the type and plays it.
   Game.begin() calls beginEntrances(game) once every start position is final (after Story.begin: startIn, the chapter systems, a tier world's spread).
   Monster.updateIntro() asks m.ent.run(m, dt) first; Game.updateCamera() asks player.ent.cam(...) first. Monster.intro stays THE "still entering" flag:
   while intro > 0 a monster cannot act, cannot be hurt, eaten or pushed, exactly as before. Nothing here is sent over the network: the type is derived from
   the game config, the world tier and the monster's id, so both PCs of an online game play the same entrance.

   Types (cfg.entrance, else the default below):
     rise    the classic emergence out of the water (Monster.updateIntro). City worlds, where everybody spawns in the sea off the coast.
     stand   already there. No animation; a chapter card or the play camera does the work. With dur it stays put (and protected) that long before it
             may act: dur 'keep' = as long as its rise used to take, so a rival moved onto land starts eating no sooner than before.
     stride  walks in a few body lengths, on land, footfalls and all.
     wade    walks in out of deeper water, hip-deep to shin-deep. The sea worlds (tiers 1-3).
     drift   tumbles in out of the dark and settles. Space (tiers 4-5).

   cfg.entrance is a type name (the hero's) or { hero, rivals, hold }; hero / rivals are a type name or { type, dur, dist, at, roar }, rivals may be a list
   (one per rival). at: 'shore' first moves that monster from its sea spawn to the first dry ground on its way to the city. hold: the id of a cut-scene the
   hero's entrance waits for (it starts when that scene ends or sets hero.ent.go). An entrance never lasts longer than MAX seconds. */
import * as THREE from 'three';
import { clamp, lerp, smoothstep, damp, angDiff, skR, skU, UNIT } from './util.js';
import { SEA } from './world.js';
import { wadeFloor } from './water_fx.js';
import { animateMonster } from './monsterModel.js';

export const ENTRANCES = ['rise', 'stand', 'stride', 'wade', 'drift'];
const MAX = 3.2;                                    // seconds: no entrance is longer than the old emergence
const DUR = { stride: 2.4, wade: 3.0, drift: 2.9 }, EASE = 1.6;   // a walk-in arrives decelerating: it starts at EASE x its average pace
const _e = new THREE.Euler(), _v = new THREE.Vector3();
const one = (v) => (typeof v === 'string' ? { type: v } : v && typeof v === 'object' ? v : null);

/** the entrance of monster m: the chapter's / mode's own choice, else by where it stands */
export function entranceOf(g, m) {
  const c = g.cfg && g.cfg.entrance, o = typeof c === 'string' ? { hero: c } : c || {}; let s = null;
  if (m.isPlayer) s = one(o.hero); else { const r = Array.isArray(o.rivals) ? o.rivals[(g.monsters.filter((q) => !q.isPlayer && !q.human).indexOf(m)) % o.rivals.length] : o.rivals; s = one(r); }
  if (s && !ENTRANCES.includes(s.type)) s = null;
  if (!s) {
    if (!(m.intro > 0)) s = { type: 'stand' };                         // something already put it in place (a chapter's start spot, a scripted rival)
    else if (g.tier >= 4 || (g.world && g.world.mode === 'space')) s = { type: 'drift' };
    else if (g.tier > 0) s = { type: 'wade' };
    else s = { type: 'rise' };
  }
  s = Object.assign({}, s); if (m.isPlayer && o.hold) s.hold = o.hold; return s;
}

const floorAt = (g, m, x, z) => wadeFloor(g.world, m.ground(x, z, m.y), m.R, x, z);
const wet = (g, x, z) => { let h = SEA - 9; try { h = Math.max(g.world.heightAt(x, z), g.city && g.city.groundY ? g.city.groundY(x, z) : -1e9); } catch (e) { /* off the map */ } return h < SEA - 0.02 * UNIT.u; };
const solid = (g, x, y, z) => { try { return !!(g.city && g.city.camSolidAt && g.city.camSolidAt(x, y, z)); } catch (e) { return false; } };

/** the first dry ground between a sea spawn and the city (Story.startOnShore does the same for the hero) */
function toShore(g, m) {
  const c = g.city, cx = c && c.center ? c.center.x : 0, cz = c && c.center ? c.center.z : 0; let dx = cx - m.x, dz = cz - m.z; const L = Math.hypot(dx, dz) || 1; dx /= L; dz /= L;
  let dry = 0; for (let d = 0; d < L - 20; d += 4) { const x = m.x + dx * d, z = m.z + dz * d; if (!wet(g, x, z) && m.ground(x, z, 0) > SEA + 0.5) { if (++dry >= 3) { m.x = x + dx * 10; m.z = z + dz * 10; m.yaw = Math.atan2(dx, dz); m.startPos = { x: m.x, z: m.z }; if (m.brain) m.brain.lastPos = { x: m.x, z: m.z }; return true; } } else dry = 0; }
  return false;
}

/** where a walk-in starts: `dist` behind the monster if that way is open, else the nearest open bearing; wading looks for water to come out of */
function walkPath(g, m, type, dist) {
  const R = m.R, back = m.yaw + Math.PI, lim = (g.world && g.world.limit) ?? 1085, offs = [0, 0.45, -0.45, 0.9, -0.9, 1.4, -1.4, 2.0, -2.0]; let best = null;
  for (const k of [1, 0.7, 0.45]) {
    for (let i = 0; i < offs.length; i++) {
      const a = back + offs[i] * (m.id & 1 ? -1 : 1), D = dist * k, sx = Math.sin(a), sz = Math.cos(a), x0 = m.x + sx * D, z0 = m.z + sz * D; if (Math.hypot(x0, z0) > lim * 0.98) continue;
      let ok = true, water = 0; const n = 8;
      for (let j = 1; j <= n && ok; j++) { const t = j / n, x = m.x + sx * D * t, z = m.z + sz * D * t, w = wet(g, x, z); if (w) water += t; if (type === 'stride' && w) ok = false; if (g.tier === 0 && (solid(g, x, m.y + R, z) || solid(g, x + sz * 0.5 * R, m.y + R, z - sx * 0.5 * R) || solid(g, x - sz * 0.5 * R, m.y + R, z + sx * 0.5 * R))) ok = false; }
      if (!ok) continue; const sc = (type === 'wade' ? water * 2 : 0) - i * 0.3 + k * 3;   /* wading: the wettest way in; otherwise straight from behind, as far as there is room */
      if (!best || sc > best.sc) best = { sc, x0, z0, D, a };
      if (type !== 'wade') break;
    }
    if (best) break;
  }
  return best;
}

function finish(m, e) {
  m.x = e.x1; m.z = e.z1; m.yaw = e.yaw1; m.vx = m.vz = m.vy = 0; m.air = false; m.intro = 0; m.invuln = Math.max(m.invuln || 0, 1.2); m.anim.air = 0; m.anim.roar = 0; m.roarT = 0; e.done = true;
  const g = m.game; m.groundY = m.ground(m.x, m.z, m.y); m.y = wadeFloor(g.world, m.groundY, m.R, m.x, m.z); m.updateMouth(); m.applyTransform();
}

/** the model in the look of its size, in place: the very first frame drawn is already right */
function pose(m, dt = 1e-4) {
  const g = m.game, a = m.anim; a.R = m.formR(); animateMonster(m.model, a, dt); if (g.tier > 0 && m.model.U && m.model.U.uGlowAmt) m.model.U.uGlowAmt.value *= 1 + 0.18 * g.tier;
  m.updateMouth(); m.applyTransform();
}

function roarAt(m, e, u, at) {
  if (e.roar === false) { m.roarT = Math.max(0, (m.roarT || 0) - e.dt); m.anim.roar = damp(m.anim.roar, m.roarT > 0 ? 1 : 0, 10, e.dt); return; }   /* a cut-scene may still make it roar */
  const g = m.game, on = u > at && u < at + 0.3; m.anim.roar = damp(m.anim.roar, on ? 1 : 0, 10, e.dt); m.roarT = on ? 1 : 0;
  if (!e.roared && u > at + 0.03) { e.roared = true; g.sfx('roar', m.x, m.z, 1, m.R, m); if (m.isPlayer) g.fx.addShake(0.7); }
}

// ---------------------------------------------------------------- stride / wade: a kinematic walk along a checked path
function walk(m, e, dt) {
  const g = m.game, R = m.R, a = m.anim, u = clamp(m.introT / e.dur, 0, 1), s = 1 - Math.pow(1 - u, EASE), v = (e.D * EASE * Math.pow(1 - u, EASE - 1)) / e.dur;
  m.x = lerp(e.x0, e.x1, s); m.z = lerp(e.z0, e.z1, s); m.yaw = e.yaw0 + angDiff(e.yaw0, e.yaw1) * smoothstep(0.5, 1, u);
  const gy = m.ground(m.x, m.z, m.y), fl = wadeFloor(g.world, gy, R, m.x, m.z), depth = Math.max(0, SEA - gy); m.groundY = gy; m.y = e.t0 ? damp(m.y, fl, 22, dt) : fl; e.t0 = true; m.vy = 0; m.air = false;
  m.inWater = depth > 0.15 * R; m.wading = clamp((depth - 0.12 * R) / (1.0 * R), 0, 1); m.vx = Math.sin(m.yaw) * v; m.vz = Math.cos(m.yaw) * v;
  const hv = smoothstep(2.5, 9, Math.min(R / UNIT.u, 60)); m.heavy = hv; a.heavy = hv;
  a.speedN = damp(a.speedN, clamp(v / Math.max(0.3 * UNIT.u, e.sp), 0, 1.2), 8, dt); a.stride = clamp(v / (R * lerp(1.5, 0.44, hv) + 0.2 * skR(R)), 1.4, lerp(7.5, 3.3, hv)); a.crouch = damp(a.crouch, m.inWater ? 0.18 * m.wading : 0, 8, dt); a.air = 0; a.turn = 0;
  roarAt(m, e, u, 0.62);
  if (m.inWater && m.wading > 0.05 && u < 0.97) {   /* the bow wave: spray round the legs, a ring now and then */
    if (Math.random() < 0.5) g.fx.spray(m.x + (Math.random() - 0.5) * R * 1.4, SEA, m.z + (Math.random() - 0.5) * R * 1.4, R * 0.55, 3, 1);
    if (!e.splash) { e.splash = true; g.sfx('splash', m.x, m.z, m.isPlayer ? 0.8 : 0.5); }
    e.ringT -= dt; if (e.ringT <= 0) { e.ringT = 0.55; g.fx.ring(m.x, SEA + 0.02 * R, m.z, R * 2.6, 0xdfffff, 0.9); }
  }
  pose(m, dt); m.footsteps(dt, v); m.model.group.visible = true;
  if (u >= 1) finish(m, e);
}

// ---------------------------------------------------------------- stand with a wait: in place, idle, until its time is up
function idle(m, e, dt) {
  const g = m.game, a = m.anim, u = clamp(m.introT / e.dur, 0, 1); m.x = e.x1; m.z = e.z1; m.yaw = e.yaw1; m.vx = m.vz = m.vy = 0; m.air = false;
  m.groundY = m.ground(m.x, m.z, m.y); m.y = wadeFloor(g.world, m.groundY, m.R, m.x, m.z); a.speedN = damp(a.speedN, 0, 8, dt); a.stride = 2; a.air = 0; a.turn = 0;
  roarAt(m, e, u, 0.62); pose(m, dt); m.model.group.visible = true;
  if (u >= 1) finish(m, e);
}

// ---------------------------------------------------------------- drift: out of the dark, tumbling, then upright on the plane of the world
function drift(m, e, dt) {
  const g = m.game, R = m.R, a = m.anim, u = clamp(m.introT / e.dur, 0, 1), q = 1 - u, s = 1 - q * q * q, k = 1 - smoothstep(0, 0.86, u);   /* k: how much tumble is left */
  m.x = lerp(e.x0, e.x1, s); m.z = lerp(e.z0, e.z1, s); m.y = e.y1 + e.H * (1 - s) + Math.sin(Math.PI * smoothstep(0.7, 1, u)) * 0.06 * R; m.yaw = e.yaw1 + e.side * 2.6 * k; m.vx = m.vz = m.vy = 0; m.groundY = e.y1; m.inWater = false; m.wading = 0;
  a.speedN = 0; a.stride = 2; a.crouch = 0; a.air = damp(a.air, u < 0.8 ? 1 : 0, 9, dt); a.turn = e.side * k;
  roarAt(m, e, u, 0.66);
  if (u < 0.75 && Math.random() < 0.45) g.fx.sparks(m.x + (Math.random() - 0.5) * R, m.y + (0.6 + Math.random()) * R, m.z + (Math.random() - 0.5) * R, R * 0.22, 2, m.pal.glowHex);   /* a trail of its own light */
  if (!e.landed && u > 0.84) { e.landed = true; g.fx.ring(e.x1, e.y1 + 0.05 * R, e.z1, R * 4.5, m.pal.glowHex, 1.1); if (m.isPlayer) g.fx.addShake(0.35); }
  pose(m, dt);
  /* the tumble turns about the chest, not the feet */
  const G = m.model.group, h = 1.15 * R; _e.set(e.tx * k, G.rotation.y, e.tz * k, 'YXZ'); _v.set(0, h, 0).applyEuler(_e); G.rotation.copy(_e); G.position.set(m.x - _v.x, m.y + h - _v.y, m.z - _v.z); G.visible = true;
  if (u >= 1) { m.model.group.rotation.set(0, e.yaw1, 0, 'XYZ'); finish(m, e); }
}

/** the hero's entrance camera: a fixed tripod in front of the spot it is coming to, turning with it as it arrives. true = camera set */
function cam(game, desired, look) {
  const P = game.player, e = P && P.ent; if (!e || e.done || !e.fn || e.fn === idle || !(P.intro > 0)) return false;
  const R = P.R, sk = skU(R), u = clamp(P.introT / e.dur, 0, 1), a = e.yaw1 + 0.62 * e.camSide - u * 0.5 * e.camSide, d = 6.6 * R + 6 * sk;
  desired.set(e.x1 + Math.sin(a) * d, 0, e.z1 + Math.cos(a) * d); let gy = SEA; try { gy = Math.max(SEA, game.world.heightAt(desired.x, desired.z)); } catch (er) { /* off the map */ }
  desired.y = gy + 0.35 * R + 1.0 * sk + u * R * 1.1;
  look.set(lerp(e.x1, P.x, 0.75), lerp(e.y1, P.y, 0.75) + 1.2 * R, lerp(e.z1, P.z, 0.75));
  game.camYaw = e.yaw1; game.camSmooth = 1.3; game.camCur = null; return true;
}

/** per frame, from Monster.updateIntro: true = this frame was played here (false: the classic rise runs) */
function run(m, dt) {
  const e = this, g = m.game; if (e.done) return false; e.dt = dt;
  if (e.hold) {   /* waiting for a cut-scene: out of sight, the clock not started */
    const S = g.cine && g.cine.active, on = !!(S && S.scene && S.scene.id === e.hold); if (on) e.seen = true; else e.wait = (e.wait || 0) + dt;   /* the scene may start a moment after the game does (it waits for its voice files) */
    if (!e.go && (on || (!e.seen && e.wait < 4))) { if (e.fn) { m.x = e.x0; m.z = e.z0; if (e.fn === drift) m.y = e.y1 + e.H; } m.introT = 0; pose(m, dt); if (e.fn) m.model.group.visible = false; return true; }
    e.hold = null; m.model.group.visible = true;
  }
  if (!e.fn) return false;
  m.introT += dt; e.fn(m, e, dt); return true;
}

function setup(g, m, s) {
  const lag = m.isPlayer || (g.cfg && g.cfg.net) ? 0 : m.id;   /* rivals arrive a little after the hero, each in its own time; online both monsters are somebody's hero: no lag, the same on both PCs */
  const type = s.type, R = m.R, e = { type, tag: type === 'rise' ? 'RISING' : type === 'stand' ? 'WAKING' : 'ARRIVING' /* the HUD's word for a rival that is not in play yet */, run, cam, fn: null, done: false, hold: s.hold || null, go: false, roar: s.roar, x1: m.x, z1: m.z, yaw1: m.yaw, y1: 0, dt: 0, ringT: 0, camSide: m.id & 1 ? -1 : 1 }; m.ent = e;
  if (s.at === 'shore' && g.tier === 0) toShore(g, m);
  e.x1 = m.x; e.z1 = m.z; e.yaw1 = m.yaw; e.y1 = floorAt(g, m, m.x, m.z);
  if (type === 'rise') {   /* Monster.updateIntro plays it; a monster a chapter had already placed goes back under first */
    if (!(m.intro > 0)) { m.intro = 3.2; m.introT = 0; } m.y = -2.7 * R; m._emFx = m._roarFx = false; return e;
  }
  if (type === 'stride' || type === 'wade') {
    const sp = m.speed ? m.speed() : R, dur = clamp(s.dur ?? DUR[type] + Math.min(0.5, 0.2 * lag), 0.6, MAX), dist = s.dist ? s.dist * R : Math.min(sp * dur * 0.9, 9 * R) /* its own walking pace on average: a hatchling covers four body lengths, a titan takes two or three heavy steps */, p = walkPath(g, m, type, Math.max(dist, 2.2 * R));
    if (p && p.D >= 1.2 * R) {
      Object.assign(e, { fn: walk, dur, sp, D: p.D, x0: p.x0, z0: p.z0, yaw0: Math.atan2(e.x1 - p.x0, e.z1 - p.z0) }); if (e.roar === undefined) e.roar = type === 'wade' && m.isPlayer;
      m.intro = dur; m.introT = 0; m.x = p.x0; m.z = p.z0; m.yaw = e.yaw0; m.y = floorAt(g, m, m.x, m.z); return e;
    }
    e.type = 'stand'; e.tag = 'WAKING';   /* no room to walk in: it is simply there */
  }
  if (type === 'drift') {
    const dur = clamp(s.dur ?? DUR.drift + Math.min(0.3, 0.15 * lag), 0.6, MAX), side = m.id & 1 ? -1 : 1, a = m.yaw + Math.PI + side * (m.isPlayer ? 0.5 : 1.1), D = (s.dist || 7) * R;
    Object.assign(e, { fn: drift, dur, side, D, H: 4.2 * R, x0: m.x + Math.sin(a) * D, z0: m.z + Math.cos(a) * D, tx: 1.15 * side, tz: -0.8 * side }); if (e.roar === undefined) e.roar = m.isPlayer;
    m.intro = dur; m.introT = 0; m.x = e.x0; m.z = e.z0; m.y = e.y1 + e.H; return e;
  }
  /* stand */
  const wait = type === 'stand' ? (s.dur === 'keep' ? (m.intro > 0 ? m.intro : 0) : +s.dur || 0) : 0;
  if (wait > 0) { Object.assign(e, { fn: idle, dur: m.isPlayer ? Math.min(wait, MAX) : wait }); if (e.roar === undefined) e.roar = false; m.y = e.y1; m.intro = e.dur; m.introT = 0; return e; }
  if (m.intro > 0 || m.y < e.y1 - 0.5 * R) { m.y = e.y1; m.groundY = m.ground(m.x, m.z, m.y); } m.intro = 0; m.introT = 0; m.invuln = Math.max(m.invuln || 0, 1.2); e.done = true; return e;
}

/** Game.begin(): give every monster its entrance and put it in its first pose */
export function beginEntrances(g) {
  for (const m of g.monsters || []) {
    if (!m || m.human || !m.model || m.model.human || !m.alive || !m.formR) continue;
    try { const e = setup(g, m, entranceOf(g, m)); if (e.fn) { e.dt = 1e-4; e.fn(m, e, 1e-4); if (e.hold) m.model.group.visible = false; } else pose(m); }
    catch (er) { console.error('entrance', er); m.ent = null; }
  }
}
