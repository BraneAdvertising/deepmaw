// THE GRAB (owner: the melee lane): being caught is a fight. Before a monster that is big enough swallows another one, it holds it for about a second (pinned, clamped in the jaws, or in its hand):
// the prey is still alive, nothing is paid yet, and it can struggle free by tapping bite. Only when the time is up does Game.swallow run, and the consume (js/melee_eat.js) goes on from the held pose.
// No grab phase, swallowed at once as before: morsels (q > 8), people, dived monsters, online and co-op (both PCs must agree without a new message), a story chapter's rivals, and every scripted swallow.
import { clamp, lerp, UNIT } from './util.js';
import { FH } from './building.js';
import { pvpOpen, CELL_EAT_R } from './monster.js';
import { dropPieces, popBig } from './combat_core.js';
import { biteAmount, biteRadius, blood, meleeClear, kzOf } from './melee.js';
import { sitesOf, sitePos } from './melee_rig.js';
import { addMark, GORE } from './bitemarks.js';
import { eatPlan, eatFrame, eatDrop } from './melee_eat.js';
import { grabPrompt, hitStop } from './melee_feel.js';
import { gripK, headless } from './body.js';
import * as THREE from 'three';

export const GRAB = {
  win: { engulf: 1.1, clamp: 1.15, fruit: 1.1, heron: 0.95, harvest: 1.1 },          // seconds the prey can fight
  hold: { engulf: 0.31, clamp: 1.04, fruit: 0.7, heron: 0.72, harvest: 0.75 },        // where the consume stops and waits meanwhile (its own clock)
  taps: 5.2, tapsQ: 3.4, never: 3.5,                                                  // taps needed at the swallow limit, more per unit of size ratio, no chance from here on
  cpu: { Easy: 0.05, Normal: 0.13, Hard: 0.24, Brutal: 0.3 }, cpuCap: 0.18,           // chance that a CPU prey gets away at the limit; never more than cpuCap from ratio 1.5 on
  safe: 3.5, again: 1.2,                                                              // an escaped prey is safe from this eater that long; the eater cannot grab anyone that long
  torn: 0.6,                                                                          // what it loses: share of a full chomp
};
export const grabStats = { n: 0, free: 0, eaten: 0, quiet: 0 };
const _p = new THREE.Vector3(), _n = new THREE.Vector3(), _a = new THREE.Vector3();

/** Monster.swallowCheck: a wants to swallow o. True: nothing more to do (a grab began, or o is held / safe); false: swallow it now */
export function tryGrab(G, a, o) {
  if (o.caught || a.caught || a.clutch) return true; if (o.safeBy === a && G.t < o.safeT || G.t < (o.safeAll || 0) || G.t < (a.grabCd || 0)) return true;
  if (G.net || G.coop || G.cfg.mode === 'survival' || a.human || o.human || a.isRemote || o.isRemote || a.subm || o.subm || (o.swim && (o.swim.br || o.swim.lunging)) || (a.swim && (a.swim.br || a.swim.lunging)) || o.air || a.air || o.nukeT > 0 || o.nukeFire > 0) return false;
  if ((G.cfg.story && !o.isPlayer) || (G.scale && G.scale.cin) || (G.cine && G.cine.active) || o.leftBehind || a.leftBehind) return false;
  const s = eatPlan(G, a, o); if (!s || s.how === 'snap') return false; if (o.clutch) release(G, o.clutch, false); meleeClear(o); meleeClear(a);
  const q = a.R / o.R, W = GRAB.win[s.how], b = o.brain, r = { a, o, s, t: 0, W, n: 0, need: 0, esc: -1, last: -9, auto: 0, q };
  r.need = q >= GRAB.never ? 60 : (GRAB.taps + GRAB.tapsQ * Math.max(0, q - 1.3)) * (0.8 + 0.55 * Math.random()) * (1.2 - 0.2 * o.hp) * (o.downed > 0 || headless(o) ? 1.3 : 1) * gripK(a);
  if (!o.isPlayer) { let p = (GRAB.cpu[b && b.d && b.d.name] ?? 0.1) * clamp(1 - (q - 1.3) / 1.6, 0, 1) * (0.5 + 0.5 * o.hp) * (o.downed > 0 ? 0 /* it is out cold: whoever has won gets the meal */ : 1); if (q >= 1.5) p = Math.min(p, GRAB.cpuCap); if (Math.random() < p) r.esc = W * (0.55 + 0.4 * Math.random()); }
  o.caught = r; a.clutch = r; grabStats.n++; o.breathOn = false; o.whirlT = 0; o.dashT = 0; o.wind = null; o.in.bite = false; a.wind = null; (G._grabs || (G._grabs = [])).push(r); return true;
}
/** a tap on bite while held. Holding the button (repeats faster than a finger) hardly helps */
export function tap(G, r) { const gap = G.t - r.last; r.last = G.t; if (gap < 0.07) { if (G.t - r.auto > 0.4) { r.auto = G.t; r.n += 0.35; } return; } r.auto = G.t; r.n++; if (r.s) r.s.kick = 1; }
/** Monster.update of a held monster: it goes nowhere, it only struggles (its picture is made by grabsTick) */
export function heldTick(m, dt) { const r = m.caught; m.vx = m.vz = m.kx = m.kz = 0; m.vy = 0; m.stun = Math.max(m.stun, 0.05); for (const k in m.cd) if (m.cd[k] > 0) m.cd[k] -= dt; if (m.in.bite) { m.in.bite = false; tap(m.game, r); } }
/** Game.step, after meleeTick: the grabs */
export function grabsTick(G, dt) {
  const L = G._grabs; let mine = null; if (L && L.length) for (let i = L.length - 1; i >= 0; i--) {
    const r = L[i], a = r.a, o = r.o; if (o.caught !== r) { L.splice(i, 1); continue; }
    if (!G.monsters.includes(o) || !G.monsters.includes(a) || !o.alive || o.swallowed || (G.scale && G.scale.cin) || (G.cine && G.cine.active) || G.ended || r.tier !== undefined && r.tier !== G.tier) { release(G, r, false); L.splice(i, 1); continue; } r.tier = G.tier;
    if (!a.alive || a.caught || a.downed > 0 || a.stun > 0.6 || a.nukeT > 0 || a.nukeFire > 0) { release(G, r, true, 0); L.splice(i, 1); continue; }   /* somebody knocked the eater off it */
    r.t += dt; const s = r.s; if (!o.isPlayer && (r.nx = (r.nx || 0) - dt) <= 0) { r.nx = 0.18; s.kick = r.esc > 0 ? 1 : 0.6; } r.n = Math.max(0, r.n - 0.5 * dt);
    if (o.isPlayer ? r.n >= r.need : r.esc > 0 && r.t >= r.esc) { release(G, r, true, GRAB.torn); L.splice(i, 1); continue; }
    s.t = Math.min(GRAB.hold[s.how] * (s.how === 'fruit' || s.how === 'harvest' ? s.dur / 2.2 : 1), s.t + dt); s.grab = true; s.kick = Math.max(0, (s.kick || 0) - 4 * dt); s.wob = (s.wob || 0) + dt; eatFrame(G, s, dt); const g = o.model.group.position; o.x = g.x; o.z = g.z; o.y = g.y; o.yaw = Math.atan2(a.x - o.x, a.z - o.z); if (o.updateMouth) o.updateMouth();
    if (r.t >= r.W) { L.splice(i, 1); o.caught = null; a.clutch = null; s.grab = false; s.kick = 0; o.stun = 0; o.eatRec = s; grabStats.eaten++; G.swallow(a, o); if (!o.swallowed) { o.eatRec = null; eatDrop(s); o.applyTransform(); } continue; }
    if (o.isPlayer) mine = r;
  }
  if (mine) grabPrompt(G, mine.n / mine.need); else if (!G._clinchUI) grabPrompt(G, -1); G._clinchUI = false;
}
/** let go. free: it tore itself loose (or was rescued): thrown apart, torn: share of a chomp it pays; else quietly put back on its feet (world change, cut-scene) */
export function release(G, r, free, torn = 0) {
  const a = r.a, o = r.o, s = r.s; o.caught = null; if (a.clutch === r) a.clutch = null; a.melK = 1; eatDrop(s); if (o.stun <= 0.06) o.stun = 0; if (!o.alive || !(a.R > 0)) return; if (!free) { grabStats.quiet++; } else grabStats.free++;
  const fx = Math.sin(a.yaw), fz = Math.cos(a.yaw), d = 0.62 * (a.R + o.R) + 0.25 * o.R, p = { x: a.x + fx * d, z: a.z + fz * d }; if (o.R < CELL_EAT_R && G.city && G.city.collide) G.city.collide(p, 0.5 * o.R, a.y + 0.35, a.y + Math.min(2.3 * o.R, FH * 0.92)); o.x = p.x; o.z = p.z; const gy = o.ground(o.x, o.z, a.y + o.R); const wet = o.swim && o.swim.on; o.y = Math.max(gy, free || wet ? o.y : gy); if (wet) o.swim.vyS = 0; o.groundY = gy; o.vy = 0; o.vx = o.vz = 0; o.applyTransform(); o.model.group.updateMatrixWorld(true);
  o.safeBy = a; o.safeT = G.t + GRAB.safe; o.safeAll = G.t + 1; a.grabCd = G.t + GRAB.again; if (!free) return;
  if (torn > 0) {
    const c = kzOf(o); _a.copy(a.mouthPos); let i = -1; if (c) { const S = sitesOf(c); let b = 1e9; for (let k = 0; k < S.n; k++) { if (S.reg[k] === 0 || S.reg[k] === 4) continue; sitePos(c, k, _p, _n); const q = _p.distanceTo(_a) - 0.4 * o.R * (_n.x * -fx + _n.z * -fz); if (q < b) { b = q; i = k; } } if (i >= 0) { sitePos(c, i, _p, _n); const j = i * 3, rad = biteRadius(a, o) * 0.8; addMark(o, S.P[j], S.P[j + 1], S.P[j + 2], Math.min(0.32, rad), S.N[j], S.N[j + 1], S.N[j + 2], _a.set(1, 0, 0.01), a.palKey, 0.9); } } if (i < 0) { _p.copy(o.chest); _n.set(-fx, 0, -fz); }
    const inv = o.invuln; o.invuln = 0; o._hitFx = G.t; a.biteF = 0.2; const got = o.hurt(a, biteAmount(a, o, torn), 'bite', fx, fz); a.biteF = undefined; o.invuln = Math.max(inv, 0.4); if (GORE.on) blood(G, o, _p, _n, 0.8, 10); if (got > 1e-6) dropPieces(G, o, 0.2 * got, _p.x, _p.y, _p.z, 2, 0.26 * o.R, fx, fz); G.sfx(o.palKey === 'ferrox' ? 'plate' : 'tear', _p.x, _p.z, 1, o.R);
  }
  const m = Math.min(a.R, o.R); o.kx += fx * 5 * m; o.kz += fz * 5 * m; a.kx -= fx * 2.2 * m; a.kz -= fz * 2.2 * m; a.stunFor(0.5); G.fx.ring(o.x, o.y + 0.3 * o.R, o.z, 2.2 * o.R, o.pal.glowHex, 0.5); G.sfx('hit', o.x, o.z, 1, o.R); G.sfx('roar', o.x, o.z, 0.8, o.R, o); o.roarT = 0.5;
  if (o.isPlayer) { popBig(G, 'BROKE FREE!', 2); G.fx.addShake(0.6); } else if (a.isPlayer) { popBig(G, 'IT GOT AWAY!', 1); G.fx.addShake(0.5); }
}
/** Monster removed or world rebuilt while held */
export function dropGrabs(G) { const L = G._grabs; if (L) { for (const r of L) { r.o.caught = null; r.a.clutch = null; } L.length = 0; } grabPrompt(G, -1); }
