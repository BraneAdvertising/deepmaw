// THE DUEL (owner: the fight lane): how a computer rival fights somebody of its own size. Brain.decide (js/ai.js) says WHO and WHETHER; this file says HOW: a small state machine that owns the
// rival's feet and its attacks while Brain.mode is 'fight' and both stand on the ground (or wade). Hunting, fleeing, foraging and every fight in deep water stay with js/ai.js and js/swim.js.
//   phases   approach  walk in from afar                      stare    first meeting: stop, face, roar once          circle   round the other one at its own distance, head turned to it
//            hold      stand and watch (FERROX: braced)       stalk    low and slow, a building in between          tell     the readable wind-up of a big attack: rooted, no turning at the end
//            commit    the attack run, heading fixed          strike   the jaw is back, the bite falls              recover  it missed: a moment open to be punished
//            brawl     the other one will not leave it alone: it stands its ground and trades, jaw for jaw
//            finish    the other one is down: straight in, tear and swallow
//            back      steps back out after an exchange       evade    a sidestep out of the way                    aim/beam the heat ray: a glow in the throat, then the beam
//   senses   the rival sees what you START (dash, stomp, whirl, ray, atomic charge, a rush, a bite into the air) and answers after DIFF.read seconds: rightly with the chance DIFF.dodge, or it is baited.
//   body     Monster.guardYaw (the way the body faces while the feet go elsewhere), Monster.low (0..1 crouch). Nothing here makes a rival faster or stronger than its DIFF row says.
// Distances are in m.R and reach(m, o) (where a bite can start), times in seconds: every tier works the same. No allocation per frame.
import { clamp, angDiff, dampAngle } from './util.js';
import { CELL_EAT_R } from './monster.js';
import { CMB } from './combat_core.js';
import { headless, lost } from './body.js';   /* BODY: what it has lost, and what the other one has */

/** ring: distance kept (in reach); pace: circling speed; circle / hold: seconds; big: the signature attack, bigP: how often it is used when ready; second: chance of a second bite at once; back: seconds and
 *  pace of the step out, turn: true = it turns and runs out instead of backing; grit: how long (in DIFF.read) it lets itself be crowded before it stands and trades; flank: comes in at the side; ray: use of the heat ray; whirl, stomp: use when crowded; meet: chance to meet a rush head-on */
export const STYLE = {
  deepmaw: { ring: 1.22,  pace: 0.42, circle: [1.2, 2.4], hold: [0.3, 0.8], big: 'lunge',  bigP: 0.75, tell: 0.62, second: 0.2,  back: [0.9, 0.7],  flank: 0,    ray: 0.5,  whirl: 0.7,  stomp: 0.35, meet: 0.55, low: 0.55, grit: 1.2 },
  ferrox:  { ring: 1.7, pace: 0.34, circle: [0.8, 1.6], hold: [1.0, 2.2], big: 'brace',  bigP: 0.5,  tell: 0.5,  second: 0.1,  back: [1.2, 0.62], flank: 0,    ray: 0.95, whirl: 0.9,  stomp: 0.3,  meet: 0.9,  low: 0,    grit: 1 },
  gormaul: { ring: 1.3, pace: 0.5,  circle: [0.7, 1.5], hold: [0.3, 0.7], big: 'charge', bigP: 0.9,  tell: 0.8,  second: 0.6,  back: [0.5, 0.5],  flank: 0,    ray: 0.35, whirl: 0.6,  stomp: 0.8,  meet: 0.8,  low: 0,    grit: 0.8 },
  skritch: { ring: 1.35,  pace: 0.72, circle: [0.8, 1.9], hold: [0.1, 0.3], big: 'dart',   bigP: 1,    tell: 0.2,  second: 0,    back: [1.5, 1],    flank: 0.55, ray: 0.35, whirl: 0.8,  stomp: 0.15,  meet: 0.2,  low: 0.3,  grit: 2.2, turn: true },
};
export const DUEL = { stareGap: 45, stare: [1.5, 2.4], recover: 0.7, commitMax: 2.6, on: true, stats: null };
const rnd = (a) => a[0] + Math.random() * (a[1] - a[0]);
/** centre distance at which m's bite can start on o (Monster.bite / tryBite) */
export const reach = (m, o) => 1.7 * m.R + 0.7 * o.R;
const T = (d, k, def) => (d[k] === undefined ? def : d[k]);

export class Duel {
  constructor(b) { this.b = b; this.m = b.m; this.G = b.G; this.ph = ''; this.t = 0; this.T = 0; this.o = null; this.dir = Math.random() < 0.5 ? 1 : -1; this.h = 0; this.pace = 0; this.lock = 0; this.seen = new Map(); this.ev = ''; this.evT = 0; this.was = { dash: 0, stomp: 0, whirl: 0, ray: 0, nuke: 0, cd: 0, rush: 0 };
    this.pd = 0; this.close = 0; this.rest = 0; this.mel = false; this.held = false; this.big = ''; this.sx = this.m.x; this.sz = this.m.z; this.st = 0; this.go = 0; this.prT = 0; this.flips = 0; this.cx = 0; this.cz = 0; this.free0 = 0; this.log = null; this.fireT = 0; this.glowT = 0; this.spun = false; this.dazed = false; this.fell = false; this.guardT = 0; this.cook = 0; this.crT = 0; this.press = 0; this.brT = 0; this.active = false; this.feint = false; }
  get S() { return STYLE[this.m.palKey] || STYLE.deepmaw; }
  /** may the duel run this rival now? */
  can(o) { const m = this.m; return DUEL.on && !!o && o.alive && !o.human && !m.leftBehind && !o.leftBehind && !(m.swim && (m.swim.on || m.swim.lunging || m.swim.br)) && !(o.swim && o.swim.on) && !m.subm && !o.subm && !m.isRemote; }
  set(ph, T) { this.ph = ph; this.t = 0; this.T = T || 0; if (this.log) this.log.push([+this.G.t.toFixed(2), ph, +(T || 0).toFixed(2), this.big]); if (ph !== 'stalk' && ph !== 'tell') this.m.low = 0; }
  release() { if (!this.active) return; this.active = false; this.fireT = this.glowT = 0; this.ph = ''; this.m.guardYaw = undefined; this.m.low = 0; this.m.braced = false; this.ev = ''; }
  /** Brain.update, instead of walking at the goal. True: m.in is set */
  tick(dt) {
    const b = this.b, m = this.m, G = this.G, o = b.rival; if (b.mode !== 'fight' || !this.can(o)) { this.release(); return false; }
    const S = this.S, D = b.d, R = m.R, dx = o.x - m.x, dz = o.z - m.z, d = Math.hypot(dx, dz) || 1, ang = Math.atan2(dx, dz), rch = reach(m, o), ring = S.ring * rch;
    if (!this.active || this.o !== o) { this.active = true; this.o = o; this.press = 0; this.brT = 0; this.pd = d; this.close = 0; this.h = ang; this.ev = ''; this.mel = this.held = false; this.was.cd = o.cd.bite; this.set('approach'); if (this.pounce) { this.pounce = false; if (m.lvl.dash && m.cd.dash <= 0) m.cast('dash'); this.rest = 0; this.run(o, 'snap'); } /* out of an ambush (js/instinct.js): no walk in, no stare */ }
    this.t += dt; this.rest -= dt; this.close += ((this.pd - d) / Math.max(dt, 1e-3) - this.close) * Math.min(1, 6 * dt); this.pd = d; const off = Math.abs(angDiff(m.yaw, ang)); b.breathHold = false; m.in.breath = false; m.in.look = 0; m.braced = (this.guardT -= dt) > 0;
    if (m.lock) { m.guardYaw = undefined; m.in.x = Math.sin(ang); m.in.z = Math.cos(ang); m.in.breath = false; m.in.bite = false; m.wind = null; this.ev = ''; this.locked = true; return true; }   /* FIGHT: shoulder against shoulder */ if (this.locked) { this.locked = false; if (m.stun > 0) this.dazed = true; else this.run(o, 'snap'); }
    if (headless(m)) { m.guardYaw = undefined; m.in.x = m.in.z = 0; m.low = 0; this.dazed = this.fell = true; return true; }   /* BODY: no head */
    if (m.stun > 0 || m.downed > 0 || m.caught || m.nukeT > 0 || m.nukeFire > 0) { m.guardYaw = undefined; m.in.x = m.in.z = 0; if (this.ph !== 'back') { this.set('back', S.back[0]); this.big = ''; } this.t = 0; this.dazed = true; if (m.downed > 0) this.fell = true; m.low = 0; return true; }
    if (this.dazed) { this.dazed = false; this.rest = 0; const fell = this.fell; this.fell = false; if (fell && d < 2.2 * rch) { this.brT = G.t + 1.6; this.run(o, 'snap'); } /* up again, and furious: nothing hurts it for a moment */ else if (o.whirlT > 0.25) this.out(o); else if (this.pressed(d)) this.brawl(); else if (d < 1.4 * rch && Math.random() < 0.35 + 0.8 * T(D, 'dodge', 0.4)) this.run(o, 'snap'); else this.out(o); }   /* on its feet again with the other one on top of it: it bites back, or gets out */
    /* an exchange of bites just ended: mine (did it land?) or its */
    const e = m.mel, mine = !!(e && e.on), held = !!(m.melV && m.melV.on && !m.melV.quick);
    if (mine) this.hitOK = !e.miss && (e.torn || e.ph === 2); if (this.mel && !mine) this.after(this.hitOK, o, d); if (this.held && !held) this.freed(o, d); this.mel = mine; this.held = held;
    if (mine || held) { m.guardYaw = undefined; m.in.x = Math.sin(ang) * 0.05; m.in.z = Math.cos(ang) * 0.05; this.ev = ''; return true; }
    this.press = d < 1.3 * rch ? (G.t - m.lastHurt < 1.2 || -(o.vx * Math.sin(ang) + o.vz * Math.cos(ang)) > 0.4 * o.speed() ? Math.min(2, this.press + dt) : this.press) : Math.max(0, this.press - 1.5 * dt);
    this.sense(o, d, ang, dt); this.step(o, d, ang, off, rch, ring, dt);
    this.fire(o, d, ang, off, rch, dt);
    return true;
  }
  /** the heat ray is a layer over the footwork: a glow in the throat first (that is the warning), then it burns while the feet or the tail do something else, as long as the head is on the target */
  fire(o, d, ang, off, rch, dt) {
    const m = this.m, S = this.S, R = m.R, ph = this.ph; if (m.breathOn && !m.akGuard) this.rayT = this.G.t + (S.ray > 0.8 ? 7 : 11) / this.zeal * (0.8 + 0.5 * Math.random());   /* FIGHT: the ray opens a fight or breaks it up; the fight itself is teeth and hands */ if (!m.lvl.breath || ph === 'beam' || ph === 'aim' || ph === 'finish') return; const free = ph !== 'evade' && ph !== 'tell' && ph !== 'hide' && ph !== 'stalk' && ph !== 'stare' && !(S.turn && ph === 'back');
    if (this.glowT > 0) { if (!free || off > 0.8) { this.glowT = 0; return; } this.glowT -= dt; G_glow(this, R * 0.8); if (this.glowT <= 0) this.fireT = (2.2 + 1.6 * Math.random()) * (0.6 + 0.6 * S.ray) * this.zeal; return; }
    if ((this.fireT -= dt) > 0) { if (free && off < 0.55 && m.heat > 0.08) { m.in.breath = true; this.b.breathHold = true; m.faceYaw = ang; } else if (off > 0.9 || m.heat <= 0.08) this.fireT = 0; return; }
    const boss = !!m.akGuard;   /* the machine of FISSION lives by its beam, near and far */
    if (free && (boss || this.G.t > (this.rayT || 0)) && off < (boss ? 0.8 : 0.45) && m.heat > (boss ? 0.25 : this.zeal > 1.2 ? 0.35 : 0.5) && m.heatLock <= 0 && d < (10 + 7 * R) * 0.95 && (boss || d > 0.9 * rch) && Math.random() < (0.6 + 4 * S.ray) * this.zeal * this.zeal * dt) this.glowT = 0.34 * this.wk;
  }
  // ------------------------------------------------------------------ reading the other one
  sense(o, d, ang, dt) {
    const m = this.m, G = this.G, w = this.was, D = this.b.d, R = m.R, rch = reach(m, o), back = Math.abs(angDiff(o.yaw, Math.atan2(-Math.sin(ang), -Math.cos(ang)))); let k = '';
    const dash = o.dashT > 0, stomp = o.stompState === 1, whirl = o.whirlT > 0, ray = o.breathOn, nuke = o.nukeT > 0, whiff = o.cd.bite > 0.55 && !(w.cd > 0.55) && !(o.mel && o.mel.on), rush = -(o.vx * Math.sin(ang) + o.vz * Math.cos(ang)) > 0.6 * o.speed() && back < 0.6 && d < 2.4 * rch && d > 0.7 * rch;
    if (nuke && !w.nuke) k = 'nuke'; else if (dash && !w.dash && back < 0.7 && d < 12 * R) k = 'dash'; else if (stomp && !w.stomp && d < 6 * o.R + 6) k = 'stomp'; else if (whirl && !w.whirl && d < 4.5 * o.R) k = 'whirl'; else if (ray && !w.ray && back < 0.8) k = 'ray'; else if (whiff && d < 1.7 * rch) k = 'whiff'; else if (rush && !w.rush) k = 'rush';
    w.nuke = nuke; w.dash = dash; w.stomp = stomp; w.whirl = whirl; w.ray = ray; w.rush = rush; w.cd = o.cd.bite;
    if (k && (!this.ev || k !== 'rush')) { this.ev = k; this.evT = T(D, 'read', 0.5) * (0.8 + 0.45 * Math.random()); if (DUEL.stats) DUEL.stats(this, 'see', k, this.evT); }
    /* it stands in the ray: it has to do something, now */
    if (ray && G.t - m.lastHurt < 0.2 && this.ph !== 'beam' && this.ph !== 'aim') { this.cook = (this.cook || 0) + dt; if (this.cook > T(D, 'read', 0.5) && !this.ev) { this.cook = 0; this.ev = 'ray'; this.evT = 0; } } else this.cook = 0;
    if (this.ev && (this.evT -= dt) <= 0) { const ev = this.ev; this.ev = ''; if ((this.ph === 'strike' || this.ph === 'commit') && (ev === 'whirl' || ev === 'dash' || ev === 'rush')) { if (Math.random() < T(D, 'dodge', 0.4)) this.guardT = 0.9; } else if (this.ph !== 'strike' && (this.ph !== 'commit' || ev === 'ray' && d > 2 * rch) && this.ph !== 'recover' && this.ph !== 'finish') this.answer(ev, o, d, ang, rch); }
  }
  answer(ev, o, d, ang, rch) {
    const S = this.S, D = this.b.d, m = this.m, ok = Math.random() < T(D, 'dodge', 0.4); if (DUEL.stats) DUEL.stats(this, 'answer', ev, ok);
    if (ev === 'nuke') { if (d < 6 * m.R) return this.run(o, 'snap'); if (ok && this.cover(o, ang)) return this.set('hide', 2.6); return this.side(o, ang, 1.4); }
    if (ev === 'whiff') { if (ok || Math.random() < 0.3) this.run(o, 'snap'); return; }   /* you bit the air: it comes in behind it */
    if (ev === 'dash') { if (ok) { if (d > 2.2 * rch || S.meet < 0.3) return this.side(o, ang, 0.8); return this.plant(); } if (d < 1.4 * rch) this.bite(D); return; }   /* baited: it snaps from where it stands */
    if (ev === 'stomp') { if (ok) this.set('back', 0.9); return; }
    if (ev === 'whirl') { if (ok) { if (d < 3.4 * m.R + 0.5 * o.R) this.plant(); else { this.set('back', 0.8); this.rest = 0; } } return; }
    if (ev === 'ray') { if (this.ph === 'aim' || this.ph === 'beam') return; if (m.lvl.breath && m.heat > 0.3 && m.heatLock <= 0 && (this.G.t > (this.rayT || 0) || m.akGuard) && d > 1.3 * rch && Math.random() < 0.65 + 0.3 * S.ray && d < (10 + 7 * m.R) * 0.95) return this.set('aim', 0.2 * this.wk);   /* beam against beam (Game.breathClash) */
      if (!ok && Math.random() < 0.35) return; if (d < 2 * rch) return this.run(o, 'snap'); if (d > 1.8 * rch && this.cover(o, ang)) return this.set('hide', 1.6); if (d < 3 * rch) return this.run(o, 'snap'); return this.side(o, ang, 1.1); }
    if (ev === 'rush') { if (this.ph === 'tell' || this.ph === 'aim' || this.ph === 'beam') return;
      if (Math.random() < T(D, 'bait', 0.3)) return void this.bite(D);   /* it bites too early: step in, stop, and it is open */
      if (!ok) return; if (this.ph === 'back' || Math.random() < S.meet) this.plant(); else this.side(o, ang, 0.7); }
  }
  // ------------------------------------------------------------------ BODY: lost limbs, its own and the other one's
  /** it just lost a part (js/body.js): it recoils, then guards that side for a while, or (Brain.lostPart) runs */
  maimed(id, by) { this.maimT = this.G.t + 9; this.maim = id; if (!this.active) return; if (id === 'head') { this.set('back', 1); return; } this.rest = 1.6; this.brT = 0; if (id[0] === 'l') { this.guardT = 1.4; this.set('hold', 1.6); } else this.out(by || this.o); }
  /** a cripple is pressed: less resting, and circling goes to the side where the arm or the leg is missing; its own missing side is turned away */
  hurtLimb(o, d, ang, dt) {
    const bo = o.body, bm = this.m.body; if (bo && bo.n) { this.rest -= dt * 1.2; const l = lost(o, 'armL') + lost(o, 'legL'), r = lost(o, 'armR') + lost(o, 'legR'); if (Math.abs(l - r) > 0.4 && this.ph === 'circle') { const sd = Math.sin(ang + Math.PI - o.yaw); /* > 0: I stand at its left */ const want = l > r ? 1 : -1; if (sd * want < 0.7) { const c = Math.cos(o.yaw) * want, s = -Math.sin(o.yaw) * want, q = Math.cos(ang) * c - Math.sin(ang) * s; if (Math.abs(q) > 0.2) this.dir = q > 0 ? 1 : -1; } } }
    if (bm && bm.n && this.G.t < (this.maimT || 0) && !(bo && bo.n)) this.rest = Math.max(this.rest, 0.25);
  }
  // ------------------------------------------------------------------ choices
  /** the two have not met for a while, and nobody has been hurt: time for a stare-down */
  fresh(o) { const m = this.m, L = this.seen.get(o); return (L === undefined || this.G.t - L > DUEL.stareGap) && m.hp > 0.6 && o.hp > 0.5 && this.G.t - m.lastHurt > 1.5; }
  /** it saw that coming: feet wide, head down (Monster.braced: it takes less, and is not staggered), then it answers */
  plant() { this.guardT = 0.9; this.big = 'meet'; if (this.ph !== 'strike' && this.ph !== 'brawl') this.set('hold', 0.9); }
  /** sidestep: across the line to the rival, to the freer side */
  side(o, ang, t) { this.dir = this.freer(o, ang, this.m.R * 1.6, this.dir); this.lock = ang + this.dir * 1.75; this.set('evade', t); }
  run(o, big) { this.big = big; this.feint = false; const S = this.S, k = this.wk; if (big === 'snap') return this.set('commit', DUEL.commitMax); if (big === 'brace') { this.set('hold', 1.2 + 1.4 * Math.random()); return; }
    this.set('tell', S.tell * k * (0.9 + 0.25 * Math.random())); this.m.windFx = 0; }
  /** how keen it is: 1 on Normal, about 0.5 on Easy and 1.9 on Brutal */
  get zeal() { return clamp(0.45 / T(this.b.d, 'read', 0.45), 0.5, 2); }
  /** wind-ups stretch with the difficulty: 1 on Normal */
  get wk() { return T(this.b.d, 'wind', 0.28) / 0.28; }
  /** the exchange that just ended was mine */
  after(hit, o, d) {
    const S = this.S; this.rest = (0.3 + 0.45 * Math.random()) * T(this.b.d, 'rest', 1); this.big = '';
    { const e = this.m.mel; if (hit && e && e.off && !(o.downed > 0.3)) { e.off = false; const m = this.m; m.roarT = 1.1; this.G.sfx('roar', m.x, m.z, 0.9, m.R, m); this.rest = 0.2; return this.set('hold', 1.2); } }   /* FIGHT: it has torn something off: it stands there and lets everybody know */
    if (this.pressed(d)) return this.brawl();
    if (!hit) return this.set('recover', DUEL.recover * this.wk);
    if (o.downed > 0.3 || Math.random() < S.second * (o.hp < 0.4 ? 1.4 : 1)) return this.run(o, 'snap');
    this.out(o);
  }
  /** the other one let go of me */
  freed(o, d) { const S = this.S; if (this.pressed(d)) return this.brawl(); if (this.m.cd.bite <= 0.1 && Math.random() < 0.5 + 0.6 * T(this.b.d, 'dodge', 0.4)) return this.run(o, 'snap'); this.out(o); }
  /** it is being crowded and stepping back does not shake the other one off */
  pressed(d) { return this.G.t < (this.brT || 0) || this.press > T(this.b.d, 'read', 0.45) * this.S.grit && d < 1.35 * reach(this.m, this.o); }
  brawl() { if (this.G.t >= (this.brT || 0)) this.brT = this.G.t + 2.5 + 2.5 * Math.random(); this.set('brawl', 3); }
  /** step out: back, or (SKRITCH) turn and slip away past its flank */
  out(o) { const S = this.S, m = this.m, ang = Math.atan2(o.x - m.x, o.z - m.z); this.lock = this.open(ang + Math.PI, S.turn ? 0.9 * this.dir : 0); this.set('back', S.back[0] * (0.8 + 0.4 * Math.random())); }
  /** the snap itself: the jaw goes back first (Monster.windup) */
  bite(D, k = 1) { const m = this.m, w = clamp(T(D, 'wind', 0.28) * k, 0.12, 1.2); if (!m.windup('bite', w)) return false; this.lock = Math.atan2(this.o.x - m.x, this.o.z - m.z); this.set('strike', w + 0.3); this.hitOK = false; return true; }
  // ------------------------------------------------------------------ the ground
  /** how bad is it to stand at (x, z)? deep water, a step of its own height, a wall it cannot eat */
  bad(x, z) { const m = this.m, G = this.G, h = G.world.heightAt(x, z), R = m.R; let s = 0; if (h < -0.45 * R) s += 2 + Math.min(3, -h / R); if (Math.abs(h - m.groundY) > 1.1 * R) s += 1; if (R < CELL_EAT_R && G.city.nearBuildings(x, z, 0.6 * R, _nb).length) s += 2; _nb.length = 0; if (m.game.world.limit === undefined && Math.hypot(x, z) > 1000 && !G.tier) s += 2; return s; }
  freer(o, ang, r, cur) { const m = this.m; let a = 0, c = 0; for (let i = 1; i <= 2; i++) { a += this.bad(m.x + Math.sin(ang + 1.5) * r * i, m.z + Math.cos(ang + 1.5) * r * i); c += this.bad(m.x + Math.sin(ang - 1.5) * r * i, m.z + Math.cos(ang - 1.5) * r * i); } return Math.abs(a - c) < 0.5 ? (Math.random() < 0.65 ? cur : -cur) : a < c ? 1 : -1; }
  /** the heading nearest to a (+ lean) that is open ground */
  open(a, lean) { const m = this.m, r = 2.2 * m.R; let best = a, bs = 1e9; for (let i = 0; i < 7; i++) { const q = ((i + 1) >> 1) * 0.55 * (i & 1 ? 1 : -1), h = a + lean + q, s = 2 * this.bad(m.x + Math.sin(h) * r, m.z + Math.cos(h) * r) + Math.abs(q); if (s < bs) { bs = s; best = h; } } return best; }
  /** a spot with a building between us, within a few strides */
  cover(o, ang) {
    const m = this.m, G = this.G, R = m.R, d0 = Math.hypot(o.x - m.x, o.z - m.z); let bs = 1e9; if (G.tier > 0 || R > 26) return false;
    for (let i = 0; i < 10; i++) { const a = ang + Math.PI + ((i + 1) >> 1) * 0.32 * (i & 1 ? 1 : -1); for (let k = 0; k < 2; k++) { const rr = Math.max(d0, 3 * R) * (k ? 1.35 : 1), x = o.x + Math.sin(a) * rr, z = o.z + Math.cos(a) * rr, s = Math.hypot(x - m.x, z - m.z) + 3 * R * this.bad(x, z); if (s > bs || s > 7 * R) continue; const y = o.y + 1.2 * o.R; if (G.city.rayBlocked(o.x + Math.sin(a) * 1.6 * o.R, y, o.z + Math.cos(a) * 1.6 * o.R, x - Math.sin(a) * 1.4 * R, m.y + R, z - Math.cos(a) * 1.4 * R)) { bs = s; this.cx = x; this.cz = z; } } }
    return bs < 1e9;
  }
  /** what next, from the ring */
  next(o, d, rch, off) {
    const m = this.m, S = this.S, D = this.b.d, G = this.G; if (m.cd.bite > 0.15 || off > 1.0) return this.ringUp(o);
    if (this.ray(o, d, rch, off, S.ray)) return;
    if (m.lvl.roar && m.cd.roar <= 0 && d > 4 * m.R + 2 * o.R && d < 20 * m.R + 40 && off < 0.5 && Math.random() < 0.4) { if (m.cast('roar')) { m.nukeAim = o; return; } }
    if (this.rest > 0) return this.ringUp(o); const dash = m.lvl.dash && m.cd.dash <= 0.3;
    if (S.big === 'lunge' && !this.hid && m.R > CELL_EAT_R && Math.random() < 0.4 && this.cover(o, Math.atan2(o.x - m.x, o.z - m.z))) { this.hid = true; return this.set('stalk', 2.6); }
    this.hid = false; this.feint = Math.random() < T(D, 'feint', 0.1); this.run(o, Math.random() < S.bigP && (S.big !== 'charge' || dash) ? S.big : 'snap');
  }
  /** FERROX plants itself and burns from a distance (the others spit fire on the move: fire()) */
  ray(o, d, rch, off, p) { const m = this.m; if (this.G.t < (this.rayT || 0) && !m.akGuard) return false; if (!(this.S.ray > 0.8 && m.lvl.breath && m.heat > 0.55 && m.heatLock <= 0 && d < (10 + 7 * m.R) * 0.85 && d > 1.05 * rch && off < 0.5 && Math.random() < p)) return false; this.set('aim', 0.36 * this.wk); return true; }
  ringUp(o) { const S = this.S, m = this.m; this.laps = (this.laps || 0) + 1; if (Math.random() < 0.55) this.dir = this.freer(o, Math.atan2(o.x - m.x, o.z - m.z), 2 * m.R, -this.dir); if (this.ph !== 'hold' && Math.random() < (S.big === 'brace' ? 0.75 : 0.4)) return this.set('hold', rnd(S.hold) * Math.sqrt(T(this.b.d, 'rest', 1))); this.set('circle', rnd(S.circle) * Math.sqrt(T(this.b.d, 'rest', 1))); }
  // ------------------------------------------------------------------ one frame of footwork
  step(o, d, ang, off, rch, ring, dt) {
    const m = this.m, S = this.S, D = this.b.d, G = this.G, R = m.R, t = this.t; let hd = ang, pace = 0, guard = ang, quick = 4;
    if (o.breathOn && d < 1.4 * rch && off < 1 && m.cd.bite <= 0.1 && (this.ph === 'back' || this.ph === 'circle' || this.ph === 'hold') && t > T(D, 'read', 0.45)) this.run(o, 'snap');   /* fire at arm's length: the jaws shut that throat */
    /* it is down: no more dancing. Go to it, tear at it, swallow it if the jaws are wide enough */
    if ((o.downed > 0.25 || headless(o)) && d < 16 * R) { if (this.ph !== 'finish') { this.set('finish'); this.brT = 0; this.glowT = this.fireT = 0; }
      if (m.lvl.dash && m.cd.dash <= 0 && d > 3.5 * R && off < 0.4 && Math.random() < 3 * dt) m.cast('dash'); if (d < rch && off < 0.8 && m.cd.bite <= 0 && !m.wind) m.windup('bite', 0.12); if (m.lvl.breath && m.heat > 0.08 && m.heatLock <= 0 && off < 0.5 && d > 0.8 * rch) { m.in.breath = true; this.b.breathHold = true; m.faceYaw = ang; } this.h = ang; this.pace = 1; m.in.x = Math.sin(ang); m.in.z = Math.cos(ang); m.guardYaw = undefined; m.duelAt = ang; return; }
    if (this.ph === 'finish') { this.rest = 0.3; this.out(o); }   /* it is getting up: make room, it wakes up angry */
    const down = o.downed > 0.4, openUp = down || o.stun > 0.25;
    this.hurtLimb(o, d, ang, dt);
    /* crowded: a whirl or a stomp makes room; whoever walks into its reach is met by a bite timed on the approach (stop short of it and the bite is wasted) */
    const coming = o.dashT > 0 || -(o.vx * Math.sin(ang) + o.vz * Math.cos(ang)) > 0.6 * o.speed(), calm = !coming && (d > 1.15 * rch || (this.ph === 'approach' || this.ph === 'stare') && this.fresh(o));   /* standing off is no attack: the reflexes below wait until it really comes */
    if (!calm && this.ph !== 'strike' && this.ph !== 'tell' && this.ph !== 'recover' && this.ph !== 'evade' && (this.ph !== 'commit' || this.big === 'snap') && !m.wind && d < 1.9 * rch) {
      const w = T(D, 'wind', 0.28), pred = d - clamp(this.close, 0, 2.2 * m.speed()) * w * 0.85, sharp = T(D, 'dodge', 0.4), ww = CMB.windWhirl * (0.5 + 0.5 * this.wk);
      if ((this.crT = (this.crT || 0) - dt) <= 0) {
        if (m.lvl.whirl && m.cd.whirl <= 0 && d - clamp(this.close, 0, 2.2 * m.speed()) * ww * 0.85 < 2.75 * R + 0.45 * o.R && this.close > -0.3 * m.speed()) { this.crT = 0.2 / this.zeal; if (Math.random() < S.whirl * (this.ph === 'brawl' ? 1 : 0.4) + sharp * 0.6 && m.windup('whirl', ww)) return this.set('strike', 1.1); }
        if (m.lvl.stomp && m.cd.stomp <= 0 && d < 3.2 * R && o.whirlT <= 0) { this.crT = 0.2 / this.zeal; if (Math.random() < S.stomp * (0.3 + sharp) && m.cast('stomp')) return this.set('back', 1.2); }
        if (this.ph !== 'commit' && off < 0.8 && m.cd.bite <= 0 && pred < 0.95 * rch && (this.ph !== 'back' || this.t > 0.12)) { this.crT = 0.25 * T(D, 'read', 0.45); const busy = openUp || o.cd.bite > 0.3 || o.mel && o.mel.on; if (busy || Math.random() < 0.45 + 0.7 * sharp) return void this.bite(D, busy ? 0.6 : 0.8); }
      }
    }
    if ((this.ph === 'back' && t > 0.2 || this.ph === 'circle' || this.ph === 'hold') && this.pressed(d)) this.brawl();
    if (openUp && d < 2.4 * rch && (this.ph === 'circle' || this.ph === 'hold' || this.ph === 'stare' || this.ph === 'back' || this.ph === 'stalk')) this.run(o, 'snap');
    switch (this.ph) {
      case 'approach': {
        pace = d > 1.8 * ring ? 1 : 0.7; if (S.low && d < 2.2 * ring && d > ring) m.low = 0.6 * S.low;
        if (this.ray(o, d, rch, off, (2 + 6 * S.ray) * dt)) break;
        if (d < 1.15 * ring || (d < 1.35 * ring && this.fresh(o)) || (d < 1.7 * ring && Math.abs(this.close) < 0.1 * m.speed() && t > 6)) { if (this.fresh(o) && d > 1.1 * rch) { this.seen.set(o, G.t); this.roared = false; this.set('stare', rnd(DUEL.stare)); } else { this.seen.set(o, G.t); this.ringUp(o); } } break; }
      case 'stare':
        if (t > 0.2 && G.t - m.lastHurt < 0.2) { this.rest = 0; if (o.breathOn && Math.random() < 0.5) this.side(o, ang, 0.8); else this.run(o, 'snap'); break; }   /* no manners: neither has it */
        if (!this.roared && t > 0.45 && off < 0.6) { this.roared = true; m.roarT = 1.1; G.sfx('roar', m.x, m.z, 0.85, R, m); if (S.big === 'charge') G.fx.dust(m.x, m.y + 0.1 * R, m.z, Math.min(R, 20), 5); } if (t > this.T || d < 0.9 * rch) { this.rest = 0; this.ringUp(o); } break;
      case 'circle': {
        const er = clamp((d - ring) / ring * 2.2, -0.9, 0.75); hd = ang + this.dir * (Math.PI / 2 - er); pace = S.pace * (Math.abs(er) > 0.6 ? 1.25 : 1); guard = ang + this.dir * (0.75 - 0.25 * Math.abs(er)); if (S.low) m.low = 0.5 * S.low;
        if ((this.prT -= dt) <= 0) { this.prT = 0.35; if (this.bad(m.x + Math.sin(hd) * 2.4 * R, m.z + Math.cos(hd) * 2.4 * R) >= 2) { if (this.flips++ > 1) { this.flips = 0; this.set('hold', 0.7); } else { this.dir = -this.dir; } } }
        if (d > 1.9 * ring) this.set('approach'); else if (t > this.T) this.next(o, d, rch, Math.max(0, off - 0.75)); break; }
      case 'hold': {
        const br = S.big === 'brace' || this.big === 'meet'; if (br && t > 0.3) m.braced = true; m.low = br ? 0.35 * Math.min(1, t * 3) : 0.5 * S.low; /* it waits for you to come: the bite is timed on your rush */
        const w = T(D, 'wind', 0.28) * 0.75; if (br && off < 0.6 && m.cd.bite <= 0 && this.close > 0.25 * m.speed() && d - Math.min(this.close * w, 0.6 * R) < 0.95 * rch) { this.big = 'counter'; this.bite(D, 0.75); break; }
        if (d < 0.8 * ring && !br) { this.lock = this.open(ang + Math.PI, 0); hd = this.lock; pace = 0.4; }
        if (d > 1.9 * ring) this.set('approach'); else if (t > this.T) { this.big = ''; if (S.big === 'brace' && this.rest <= 0 && (this.laps || 0) > 1) { this.laps = 0; this.run(o, 'snap'); } else this.next(o, d, rch, off); } break; }
      case 'stalk': case 'hide': {
        const x = this.cx - m.x, z = this.cz - m.z, l = Math.hypot(x, z); m.low = this.ph === 'stalk' ? 0.8 : 0.3; if (l > 0.6 * R) { hd = Math.atan2(x, z); pace = this.ph === 'stalk' ? 0.55 : 1; guard = this.ph === 'stalk' ? ang + clamp(angDiff(ang, hd), -1, 1) : hd; }
        if (d < 1.2 * rch || t > this.T || (l < 0.7 * R && this.ph === 'stalk' && t > 0.8)) { if (this.ph === 'stalk') this.run(o, S.big); else this.ringUp(o); } break; }
      case 'tell': {
        /* the readable part: rooted and turning with you until the last third, then the line is fixed */
        const u = t / this.T; if (this.big === 'lunge') m.low = Math.min(1, 1.6 * u); else if (this.big === 'charge') { if (!this.roared2) { this.roared2 = true; m.roarT = 0.75 * this.T; G.sfx('roar', m.x, m.z, 0.55, R, m); } } else m.low = 0.5;
        if (u < 0.66) this.lock = ang; guard = this.lock; if ((m.windFx = (m.windFx || 0) - dt) <= 0) { m.windFx = 0.22; const s = Math.random() < 0.5 ? -1 : 1; G.fx.dust(m.x - Math.sin(m.yaw) * 0.5 * R + Math.cos(m.yaw) * s * 0.4 * R, m.y + 0.08 * R, m.z - Math.cos(m.yaw) * 0.5 * R - Math.sin(m.yaw) * s * 0.4 * R, Math.min(0.5 * R, 12), 2, 0xa89e8c); }
        if (this.big === 'dart') { pace = 0.3; hd = ang + this.dir * 1.2; }
        if (u >= 1) { this.roared2 = false; if (off > 1.1) { this.ringUp(o); break; } if (m.lvl.dash && m.cd.dash <= 0 && d > 1.15 * rch) m.cast('dash'); else if (this.big === 'charge') this.big = 'snap'; if (this.big === 'dart') this.dir = this.freer(o, ang, R, this.dir); this.set('commit', this.big === 'charge' ? 1.5 : DUEL.commitMax); } break; }
      case 'commit': {
        pace = 1; const w = T(D, 'wind', 0.28) * (this.big === 'snap' ? 1 : this.big === 'dart' ? 0.5 : 0.45), cl = Math.max(0, this.close);
        if (this.big === 'charge' || this.big === 'lunge') { const lead = clamp(angDiff(this.lock, ang), -0.35 * dt, 0.35 * dt); this.lock += lead; hd = guard = this.lock; if (Math.abs(angDiff(this.lock, ang)) > 1.2 && t > 0.3) { m.dashT = Math.min(m.dashT, 0.15); this.set('recover', DUEL.recover * this.wk); break; } /* it ran past you */ }
        else { hd = ang + (d > 1.3 * rch ? this.dir * S.flank : 0); guard = hd; }
        if (this.feint && d < 1.35 * rch) { this.feint = false; this.out(o); break; }
        if (o.whirlT > 0.3 && d < 3.4 * R + 0.5 * o.R && this.big !== 'charge' && this.big !== 'lunge' && t > T(D, 'read', 0.45) * 0.7) { pace = 0; if (d < 3 * R + 0.45 * o.R) { pace = 0.7; hd = ang + Math.PI; } break; }   /* it does not walk into a swinging tail: it waits it out */
        if (off < 0.6 && m.cd.bite <= 0 && d - Math.min(cl * w * 0.85, 1.9 * R) < 0.95 * rch) { this.bite(D, w / T(D, 'wind', 0.28)); break; }
        if (t > this.T) { if (d < 1.6 * rch) this.set('recover', 0.4); else this.set('approach'); } break; }
      case 'strike': if (m.wind && m.wind.id === 'bite' && m.wind.t < 0.06 && d > 0.96 * rch && this.close > 0.1 * m.speed() && t < this.T + 0.35) m.wind.t = 0.06;   /* jaws open, waiting for you to run into them */
        pace = m.dashT > 0 ? 1 : d > 0.75 * rch ? 0.4 : 0.05; hd = guard = this.lock = this.lock + clamp(angDiff(this.lock, ang), -0.6 * dt, 0.6 * dt); if (m.whirlT > 0) this.spun = true; if (!m.wind && t > 0.05) { if (m.whirlT > 0) break; if (this.spun) { this.spun = false; if (openUp || d < 1.3 * rch) this.run(o, 'snap'); else this.ringUp(o); break; } /* the tail has made room or knocked it silly: go in */ this.after(false, o, d); } else if (t > this.T + 1) this.ringUp(o); break;
      case 'recover': guard = m.yaw; m.low = 0.25; if (t > this.T) this.out(o); break;
      case 'back': {
        hd = this.lock; if (this.T <= 0 || t === 0) hd = this.lock = this.open(ang + Math.PI, 0); if (Math.abs(angDiff(hd, ang + Math.PI)) > 1.5) hd = this.lock = this.open(ang + Math.PI, 0); pace = S.back[1]; guard = S.turn && t < 0.75 * this.T ? hd : ang;
        if (t > this.T || d > 1.15 * ring) this.ringUp(o); break; }
      case 'brawl': {
        const w = T(D, 'wind', 0.28), busy = openUp || o.cd.bite > 0.25 || o.mel && o.mel.on; pace = d > 0.85 * rch ? 0.9 : 0.05; m.low = 0.3;
        if (o.whirlT > 0.25 && !(m.whirlT > 0)) { hd = ang + Math.PI; pace = 0.8; } else if (off < 0.95 && m.cd.bite <= 0 && d - clamp(this.close, 0, 2.2 * m.speed()) * w * 0.7 < 0.97 * rch) { this.bite(D, busy ? 0.4 : 0.65); break; }
        if (d > 1.7 * rch || t > this.T) { this.brT = 0; this.press = 0; this.ringUp(o); } break; }
      case 'evade': hd = this.lock; pace = 1; if (S.turn) guard = ang + this.dir * 0.9; if (t > this.T) { if (openUp || o.cd.bite > 0.3 || o.dashT > 0) this.run(o, 'snap'); else this.ringUp(o); } break;
      case 'aim': this.lock = ang; G.fx.glow(m.mouthPos.x, m.mouthPos.y, m.mouthPos.z, R * (0.3 + 0.9 * t / this.T), 0.1, m.pal.glowHex, 1.4); if (t > this.T) { this.set('beam', (2.2 + 1.4 * Math.random()) * (S.ray > 0.8 ? 1.4 : 1)); this.fireT = this.T; } if (d < 0.8 * rch) this.set('back', 0.6); break;
      case 'beam': this.lock += clamp(angDiff(this.lock, ang), -0.8 * dt, 0.8 * dt); m.faceYaw = guard = this.lock; m.in.breath = true; this.b.breathHold = true; { const far = d > 1.25 * ring; pace = far ? 0.55 : S.ray > 0.8 && d < ring ? 0.4 : 0; hd = far ? ang : ang + Math.PI; }   /* it walks in behind its own fire; FERROX gives ground behind it */ if (t > this.T || m.heat < 0.08 || d < 0.95 * rch || Math.abs(angDiff(this.lock, ang)) > 0.9) { this.rest = 0.4; this.ringUp(o); } break;
      default: this.set('approach');
    }
    /* walking into something (a tower too big to eat, a cliff): other way round, or come straight in */
    this.st += dt; this.go += Math.hypot(m.vx, m.vz) * dt; if (this.st > 0.9) { const mv = Math.hypot(m.x - this.sx, m.z - this.sz); if (pace > 0.3 && this.go > 0.6 * R && mv < 0.35 * this.go && this.ph !== 'strike') { this.stucks = (this.stucks || 0) + 1; this.dir = -this.dir; if (this.ph === 'back' || this.ph === 'evade') this.lock = this.open(ang + this.dir * 1.5, 0); else if (this.ph === 'commit' || this.ph === 'approach') { this.lock = ang + this.dir * 1.3; this.set('evade', 0.9); } } this.st = 0; this.go = 0; this.sx = m.x; this.sz = m.z; }
    /* the feet: heading and pace are eased, a heavy body does not twitch */
    if (pace > 0) { if (this.pace < 0.08) this.h = hd; else this.h = dampAngle(this.h, hd, this.ph === 'circle' ? 3 : 9, dt); } const up = this.ph === 'commit' || this.ph === 'evade' ? 9 : 5; this.pace += (pace - this.pace) * Math.min(1, up * dt); if (this.pace < 0.04 && pace === 0) this.pace = 0;
    m.in.x = Math.sin(this.h) * this.pace; m.in.z = Math.cos(this.h) * this.pace; m.guardYaw = guard; m.duelAt = ang;
  }
}
const _nb = [];
const G_glow = (u, s) => { const m = u.m; u.G.fx.glow(m.mouthPos.x, m.mouthPos.y, m.mouthPos.z, s, 0.1, m.pal.glowHex, 1.4); };
