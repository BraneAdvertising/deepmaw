// SURVIVAL, the hunt and the ways out of it (js/survivor.js holds the person and what a monster can see).
//   the searcher   a monster no longer finds the person only by accident: when nothing has happened for a while one of them catches the scent and comes to look, near but not exactly where the person is.
//                  It searches two or three spots there with its eyes; only what it SEES (survivor.js sees) starts a hunt. Every search leaves a longer pause behind it than the last near miss.
//   the size       it stays a match of a person against monsters: they grow toward a limit that rises with the clock instead of leaving the game as a tower of 200 m that cares for nobody.
//   ways out       E at a parked car: its alarm goes off and draws whoever hears it.  Q: a flare (two at the start, one more in every police car, ambulance or fire engine: E).
//                  (Low and phones have no lids in their streets, js/streetlife.js: there it is cars and flares)
//                  E at a manhole: down, and up again out of another one some streets on, on the side away from the monsters.
//   Q and E are the person's own keys only without a second player: in co-op E pulls the friend up and the host's PC runs the monsters (the search and the size work there too).
// Nothing here is made in play: lights are the pooled glows of js/fx.js, the cars and the lids are the city's. No allocation per frame.
import { clamp, lerp } from './util.js';
import { KINDS } from './kinds.js';
import { SEA } from './world.js';
import { label as keyLabel } from './keys.js';   /* the player may have moved the keys */

export const ESC = {
  lull: [60, 36, 20],      // seconds of peace before the next search: Wary, Hungry, Relentless
  first: 0, early: 36,               // the first one sets out `early` seconds before the hunt opens: they rise on the far shores and need a minute to come
  off: [15, 27],           // m: how far beside the person the first spot of a search lies
  stare: 1.5, chase: 8.7,   // it has seen you: it stands and roars this long first (s); its pace after a person (m/s; a person sprints 7.6 until out of breath): walls and corners save you, not your legs
  spots: 3, look: 2.6,     // spots a search visits (one fewer unless Relentless), seconds it looks about at each
  end: { 1: 6.5, 2: 9, 4: 14 }, hard: 26,   // R at the end of the clock per 'Monster growth'; above `hard` nobody notices a person any more
  flares: 2, burn: 11, throwD: 32, alarm: 13, hearCar: 170, seeFlare: 230, use: 3.4, holeCd: 26, under: 2.3, holeD: [45, 150],
};
const FLARE_CARS = ['police', 'ambulance', 'firetruck'], CARS = ['car', 'taxi', 'van', 'truck', 'bus', 'police', 'ambulance', 'firetruck'];
const pick = (a, k) => a[k < 0.4 ? 0 : k > 0.8 ? 2 : 1];

export class Escape {
  constructor(g) {
    this.g = g; this.lullT = 0; this.wait = ESC.first; this.who = null; this.flares = ESC.flares; this.burning = null; this.car = null; this.used = new WeakSet(); this.holeT = 0; this.under = 0; this.to = null; this.sc = 0; this.near = null; this.txt = ''; this.n = 0; this.el = null; this.fxT = 0; this.capT = 0;
    this.stat = { searches: 0, hunts: 0, shaken: 0, alarms: 0, flares: 0, holes: 0, lured: 0, longest: 0 }; this.cur = 0; this.solo = !g.coop && !g.net && !(g.cfg && g.cfg.coop); if (this.solo && g.touchMode && g.player) g.player.lvl.whirl = g.player.lvl.roar = 1;   /* the touch buttons USE and FLARE */
  }
  dispose() { if (this.el) { this.el.remove(); this.fl.remove(); } this.el = null; this.car = this.burning = this.near = this.who = this.to = null; const P = this.g.player; if (P && P.human) { P.inside = false; if (P.model && P.model.group) P.model.group.visible = true; } if (this.under > 0) this.g.fadeTarget = 1; this.under = 0; }
  get aggr() { return clamp(+this.g.cfg.aggr || 0.5, 0, 1); }
  // ------------------------------------------------------------------ the monsters
  /** survivalAI, a few times a second: hs = the people still in play, open = the hunt has begun */
  think(hs, dt, open) {
    const g = this.g; if ((this.capT -= dt) <= 0) { this.capT = 1; this.cap(); }
    let hunting = 0, h0 = null; for (const o of g.monsters) { const B = o.brain; if (B && B.prey && B.prey.human && B.huntT > g.t) { hunting++; h0 = o; } }
    if (hunting) { if (!this.was) { this.stat.hunts++; this.cur = 0; } this.cur += dt; this.stat.longest = Math.max(this.stat.longest, this.cur); this.who = null; this.lullT = 0; } else if (this.was) { this.stat.shaken++; this.wait = pick(ESC.lull, this.aggr) * (0.6 + 0.3 * Math.random()); this.lullT = 0; }
    for (const o of g.monsters) { const B = o.brain; if (!B || o.human) continue; if (B.prey && B.prey.human && B.huntT > g.t) { o.cruise = 1; o.cruise = Math.min(1, ESC.chase / Math.max(0.1, o.speed())); B.slowed = true; } else if (B.slowed) { B.slowed = false; o.cruise = 1; } }
    this.was = hunting > 0; this.last = h0; if (!open && g.elapsed < (g.cfg.truce ?? 40) - ESC.early) return;
    for (const o of g.monsters) { const q = o.brain && o.brain.sniff; if (q && !this.step(o, q, dt)) { o.brain.sniff = null; o.brain.goalT = 0; if (this.who === o) { this.who = null; this.lullT = 0; this.wait = pick(ESC.lull, this.aggr) * (0.8 + 0.4 * Math.random()); } } }
    if (hunting || this.who) return; this.lullT += dt; if (this.lullT < this.wait) return;
    /* the scent: the nearest one that could eat a person and has nobody at its throat */
    const h = hs[(Math.random() * hs.length) | 0]; let b = null, bd = 1e9; for (const o of g.monsters) { if (o.human || !o.alive || o.intro > 0 || !o.brain || o.R < 1 || o.R > ESC.hard || o.downed > 0 || o.brain.sniff || o.brain.mode === 'fight' || o.brain.mode === 'flee') continue; const d = Math.hypot(o.x - h.x, o.z - h.z) * (0.8 + 0.4 * Math.random()); if (d < bd) { bd = d; b = o; } }
    if (!b) { this.lullT = this.wait - 3; return; }
    this.who = b; this.stat.searches++; this.lead(b, h, 0);
  }
  /** the next spot of a search: beside the person, later ones a little nearer; on dry open ground */
  lead(o, h, n) {
    const g = this.g, k = 1 - 0.18 * n; let x = h.x, z = h.z; for (let i = 0; i < 10; i++) { const a = Math.random() * 6.283, r = lerp(ESC.off[0], ESC.off[1], Math.random()) * k + 0.6 * o.R; x = h.x + Math.sin(a) * r; z = h.z + Math.cos(a) * r; if (g.world.heightAt(x, z) > SEA + 0.2 && !(g.city.solidAt && g.city.solidAt(x, g.world.heightAt(x, z) + 1.2, z))) break; }
    const q = o.brain.sniff || (o.brain.sniff = {}); q.x = x; q.z = z; q.h = h; q.n = n; q.t = 0; q.at = 0; q.lure = 0; q.T = 14 + Math.hypot(x - o.x, z - o.z) / Math.max(1, 0.5 * o.speed());
  }
  /** one monster on its way to a spot or looking about there. false: it gives up */
  step(o, q, dt) {
    if (!o.alive || o.downed > 0 || (q.t += dt) > q.T) return false; const d = Math.hypot(q.x - o.x, q.z - o.z); if (d > 0.9 * o.R + 2 && !q.at) return true;
    q.at += dt; if (q.lure) return this.g.t < q.lure; if (q.at < ESC.look) return true; if (q.n + 1 >= (this.stat.searches < 2 ? 1 : this.aggr > 0.8 ? ESC.spots : ESC.spots - 1) /* the very first visit is short: it teaches the plate and the keys */ || !q.h || !q.h.alive) return false; this.lead(o, q.h, q.n + 1); return true;
  }
  /** a noise or a light: everybody in reach who does not see the person this very moment goes there */
  lure(x, z, reach, secs) {
    const g = this.g; let n = 0; for (const o of g.monsters) { const B = o.brain; if (o.human || !o.alive || !B || o.intro > 0 || B.mode === 'fight' || B.mode === 'flee') continue; const d = Math.hypot(o.x - x, o.z - z); if (d > reach) continue; const P = B.prey;
      if (P && B.huntT > g.t) { if (g.t - (B.svT || 0) < 0.5 && Math.hypot(P.x - o.x, P.z - o.z) < 1.3 * d + 2 * o.R) continue; /* it looks at you, and you are nearer */ B.prey = null; B.huntT = 0; }
      const q = B.sniff || (B.sniff = {}); q.x = x; q.z = z; q.h = null; q.n = 9; q.t = 0; q.at = 0; q.T = 40; q.lure = g.t + secs + 2; B.goalT = 0; n++; }
    this.stat.lured += n; if (n && this.who) { this.who = null; this.lullT = 0; } return n;
  }
  /** they grow, but toward a limit that rises with the clock */
  cap() {
    const g = this.g, c = g.cfg, T = c.timer > 0 ? c.timer : 300, u = clamp(g.elapsed / T, 0, 1), e = ESC.end[+c.aiGrowth || 2] || 9, s = Math.max(0.4, +c.startR || 1.2); const lim = Math.max(1.35 * s, lerp(s * 1.6, Math.max(e, 1.6 * s), Math.pow(u, 0.75)));
    for (const o of g.monsters) { if (o.human || !o.brain) continue; if (o._g0 === undefined) o._g0 = o.growth; o.growth = o._g0 * clamp(3 * (1.12 - o.R / lim), 0.004, 1); if (o.R > lim) o.massTarget = Math.min(o.massTarget, o.mass * 1.002); }
  }
  // ------------------------------------------------------------------ the person
  tick(dt) {
    const g = this.g, P = g.player; if (!this.solo || !P || !P.human) return; const live = P.alive && !P.dead && g.state === 'play' && !g.ended;
    this.holeT = Math.max(0, this.holeT - dt); if (this.under > 0) { this.below(P, dt); return; }
    const F = this.burning; this.fxT -= dt; if (F) { F.t -= dt; if (F.air > 0) { F.air = Math.max(0, F.air - dt); const u = 1 - F.air / F.air0; F.y = lerp(F.y0, F.y1, u) + 9 * u * (1 - u); F.cx = lerp(F.x0, F.x, u); F.cz = lerp(F.z0, F.z, u); if (F.air <= 0) { g.sfx('sizzle', F.x, F.z, 0.9, 1); this.lure(F.x, F.z, ESC.seeFlare, ESC.burn); } } if (this.fxT <= 0) { g.fx.glow(F.cx, F.y + 0.25, F.cz, 1.5 + 0.5 * Math.random(), 0.16, 0xff4030, 2); g.fx.sparks(F.cx, F.y + 0.2, F.cz, 0.35, 2, 0xffa080); if (F.air <= 0) g.fx.smoke(F.x, F.y + 0.4, F.z, 0.7, 1, 0xc05048); } if (F.t <= 0) this.burning = null; }
    const C = this.car; if (C) { C.t -= dt; if (this.fxT <= 0 && C.e.alive && (C.t * 2.2) % 1 < 0.5) { const s = Math.sin(C.e.yaw), c = Math.cos(C.e.yaw); for (const k of [1, -1]) g.fx.glow(C.e.x + s * 1.9 * k, C.e.y + 0.7, C.e.z + c * 1.9 * k, 0.75, 0.14, 0xffa030, 2); } if ((C.s -= dt) <= 0) { C.s = 1.1; g.sfx('alarm', C.e.x, C.e.z, 0.75, 1); } if (C.t <= 0 || !C.e.alive) this.car = null; }
    if (this.fxT <= 0) this.fxT = 0.1; if ((this.sc -= dt) <= 0) { this.sc = 0.15; this.near = live ? this.find(P) : null; } this.hud(live && !(g.cine && g.cine.active));
  }
  /** what E would do here */
  find(P) {
    let best = null, bd = ESC.use; if (P.inWater || P.air || P.stun > 0) return null;
    this.g.ents.query(P.x, P.z, ESC.use + 1, (e) => { if (!e.alive || e.abs) return; const hole = !!KINDS.manhole && e.k === KINDS.manhole; if (!hole && !this.isCar(e)) return; if (hole && this.holeT > 0) return; const d = Math.hypot(e.x - P.x, e.z - P.z) - (hole ? 0.4 : 0.6 * e.r); if (Math.abs(e.y - P.y) > 2 || d > bd || (!hole && this.used.has(e))) return; bd = d; best = e; }); return best;
  }
  isCar(e) { if (!CARSET) { CARSET = new Set(CARS.map((n) => KINDS[n]).filter(Boolean)); FLARESET = new Set(FLARE_CARS.map((n) => KINDS[n]).filter(Boolean)); } return CARSET.has(e.k); }
  use() {
    const g = this.g, P = g.player; if (!this.solo || !P.alive || P.dead || P.stun > 0 || this.under > 0) return false; const e = this.find(P); if (!e) return false;
    if (e.k === KINDS.manhole) return this.down(P, e); this.used.add(e);
    if (FLARESET.has(e.k)) { this.flares = Math.min(5, this.flares + 1); g.hud.toast('FLARE FOUND', `Press ${keyLabel('roar')} to throw it. They go to the light`, 'ability'); g.audio.play('ui', null, null, 0.9); return true; }
    this.car = { e, t: ESC.alarm, s: 0 }; this.stat.alarms++; const n = this.lure(e.x, e.z, ESC.hearCar, ESC.alarm); g.hud.toast('CAR ALARM', n ? 'They heard it. Get away from here' : 'Nobody near enough to hear it', 'tier'); return true;
  }
  flare() {
    const g = this.g, P = g.player; if (!this.solo || !P.alive || P.dead || P.stun > 0 || this.under > 0 || this.burning || this.flares <= 0) return false; this.flares--; this.stat.flares++; const a = g.camYaw; let D = ESC.throwD; for (let d = 6; d < D; d += 2) if (g.city.solidAt && g.city.solidAt(P.x + Math.sin(a) * d, P.y + 5 * Math.sin(Math.PI * d / ESC.throwD) + 1.4, P.z + Math.cos(a) * d)) { D = d - 2; break; }
    const x = P.x + Math.sin(a) * D, z = P.z + Math.cos(a) * D, y1 = Math.max(SEA, g.ents.groundY(x, z)); this.burning = { x, z, y: P.y + 1.5, y0: P.y + 1.5, y1, x0: P.x, z0: P.z, cx: P.x, cz: P.z, air: 0.3 + D / 28, air0: 0.3 + D / 28, t: ESC.burn + 1.5 }; g.sfx('dash', P.x, P.z, 0.4, 0.6); return true;
  }
  /** down a manhole; where it leads: another lid some streets on, as far from every monster as there is */
  down(P, e) {
    const g = this.g, L = KINDS.manhole.batch ? KINDS.manhole.batch.list : []; let b = null, bs = -1e9; for (const h of L) { if (!h.alive || h.abs) continue; const d = Math.hypot(h.x - P.x, h.z - P.z); if (d < ESC.holeD[0] || d > ESC.holeD[1]) continue; let s = -0.1 * d + 8 * Math.random(); for (const m of g.monsters) if (!m.human && m.alive) s += 0.5 * Math.min(140, Math.hypot(m.x - h.x, m.z - h.z)); if (g.city.solidAt && g.city.solidAt(h.x, h.y + 1, h.z)) continue; if (s > bs) { bs = s; b = h; } }
    if (!b) { g.hud.toast('BLOCKED', 'This shaft leads nowhere', 'tier'); this.holeT = 4; return false; }
    this.to = { x: b.x, z: b.z }; this.under = ESC.under; this.holeT = ESC.holeCd; this.stat.holes++; this.up = false; P.inside = true; P.invuln = Math.max(P.invuln, ESC.under + 2); P.model.group.visible = false; P.vx = P.vz = P.kx = P.kz = 0; g.fadeTarget = 0; g.sfx('metal', e.x, e.z, 0.8, 0.8); return true;
  }
  below(P, dt) {
    const g = this.g; this.under -= dt; P.in.x = P.in.z = 0; P.vx = P.vz = 0; P.stamina = Math.min(1, P.stamina + 0.3 * dt); this.hud(false); if (!this.up && this.under < 0.75) { this.up = true; P.x = this.to.x; P.z = this.to.z; P.y = P.ground(P.x, P.z, g.ents.groundY(P.x, P.z) + 1); P.vy = 0; P.air = false; g.camCur = null; g.fadeTarget = 1; for (const o of g.monsters) if (o.brain && o.brain.prey === P) { o.brain.prey = null; o.brain.huntT = 0; o.brain.goalT = 0; } }
    if (this.under <= 0) { this.under = 0; P.inside = false; P.model.group.visible = true; g.sfx('metal', P.x, P.z, 0.7, 0.8); }
  }
  hud(on) {
    if (!this.el) { const host = document.getElementById('hud'); if (!host) return; const d = (this.el = document.createElement('div')); d.id = 'sv-use'; d.style.cssText = 'position:absolute;left:50%;bottom:calc(var(--sab,0px) + 168px);transform:translateX(-50%);padding:7px 14px;border-radius:10px;background:rgba(14,10,8,.72);color:#ffe9b8;font:800 15px/1.2 var(--round,system-ui);letter-spacing:.03em;white-space:nowrap;pointer-events:none;opacity:0;transition:opacity .15s'; host.appendChild(d); const f = (this.fl = document.createElement('div')); f.id = 'sv-flares'; f.style.cssText = 'position:absolute;right:calc(var(--sar,0px) + 22px);bottom:calc(var(--sab,0px) + 128px);color:#ff9a80;font:800 15px/1.2 var(--round,system-ui);letter-spacing:.03em;text-shadow:0 2px 0 #000,0 0 6px #000;pointer-events:none'; host.appendChild(f); }
    const g = this.g, e = this.near, tc = g.touchMode, pd = g.pad && g.pad.on, k = tc ? 'USE' : pd ? 'X' : keyLabel('whirl'), t = !on || !e ? '' : `${k}   ${e.k === KINDS.manhole ? 'Climb down the manhole' : FLARESET && FLARESET.has(e.k) ? 'Search for a flare' : 'Set off the car alarm'}`;
    if (t !== this.txt) { this.txt = t; if (t) this.el.textContent = t; this.el.style.opacity = t ? 1 : 0; } const q = on ? this.flares : -1; if (q !== this.n) { this.n = q; this.fl.textContent = q > 0 ? `${tc ? 'FLARE' : pd ? 'Y' : keyLabel('roar')}   Flare × ${q}` : ''; }
  }
}
let CARSET = null, FLARESET = null;
