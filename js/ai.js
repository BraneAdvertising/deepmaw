import { clamp, angDiff, lerp, skR } from './util.js';
import { KIND_LIST } from './kinds.js';
import { seaLeash } from './farsea.js';   /* OPEN SEA */
import { CELL_MASS } from './building.js';
import { SWALLOW, CELL_EAT_R, EAT_MAX, EAT_MIN, pvpOpen } from './monster.js';
import { CMB, downNeed } from './combat_core.js';
import { SEA } from './world.js';   // ---- P1:combat ----
import { headless, moveK } from './body.js';   /* BODY: missing limbs */
import { Instinct } from './instinct.js';   /* what it wants outside a fight */
import { Duel } from './duel.js';   /* DUEL: footwork, styles, telegraphs */

// rbUp = largest rubber-band boost when the human is bigger (default 1.45); Easy gets none so it never catches up on its own.
// the duel (js/duel.js): read = seconds before it answers what you start, wind = seconds the jaw is back before a bite (bigger attacks stretch with it), dodge = chance that the answer is the right one,
// bait = chance that a rush draws a bite that comes too early, rest = pause between two attacks (1 = Normal), feint = chance that an attack stops short.
export const DIFF = {
  easy:   { speed: 0.75, growth: 0.45, react: 0.7,  aggr: 0.15, rbUp: 1.0, read: 0.85, wind: 0.5, dodge: 0.12, bait: 0.55, rest: 1.8, feint: 0, name: 'Easy' },
  normal: { speed: 1, growth: 1.005, low: 0.27, react: 0.45, aggr: 0.4,  read: 0.42, wind: 0.28, dodge: 0.48, bait: 0.28, rest: 1, feint: 0.08, name: 'Normal' },   /* full duels, 480 s, frozen round 31 brain with human speed and growth as the player; it wins (old build -> this one): easy 6/6 -> 4/4, normal 10/16 -> 14/24, hard 4/16 -> 5/16, brutal 3/8 -> 1/8. n is small: +-10 to 17 points */
  hard:   { speed: 1.05, growth: 1.03,  react: 0.3,  aggr: 0.7,  read: 0.3, wind: 0.22, dodge: 0.67, bait: 0.14, rest: 0.62, feint: 0.17, low: 0.27, name: 'Hard' },
  brutal: { speed: 1.08, growth: 1.05,  react: 0.2,  aggr: 0.95, read: 0.24, wind: 0.2, dodge: 0.75, bait: 0.1, rest: 0.5, feint: 0.2, low: 0.22, name: 'Brutal' },
};

// does any live instance of a kind fall in the edible size band? (early exit; only used below the reference size)
const anyFits = (list, lo, hi) => { for (let i = 0; i < list.length; i++) { const z = list[i].size; if (z >= lo && z <= hi) return true; } return false; };

export class Brain {
  constructor(m, game, diff = 'normal') {
    this.m = m; this.G = game; this.d = DIFF[diff] || DIFF.normal; this.mode = 'forage'; this.goal = null; this.t = Math.random() * 0.4; this.goalT = 0; this.tgt = null; this.rival = null;
    m.speedMul = this.d.speed; m.growth = this.d.growth; this.elig = []; this.eligTier = -99; this.wander = Math.random() * 6; this.stuckT = 0; this.lastPos = { x: m.x, z: m.z }; this.catchT = 0; this.act = 0;
    this.bl = new Map(); this.unT = 0; this.unDir = 0; // goal blacklist (object -> expiry in G.t) and "get unstuck" steering state
    this.mem = new Map(); this.foe = null; this.hideT = 0; this.searchT = 0; this.duel = new Duel(this); this.inst = new Instinct(this); this.tire = 0; this.tireAt = 24 + Math.random() * 8; this.tireT = 0; this.fellN = false; this.sOrb = Math.random() * 6.283;   /* SWIM: where each monster was last seen (a diver is lost), the monster it last fought, hiding / searching clocks */
  }
  /** BODY: js/body.js took a part of it. It breaks off to lick its wounds more often than not, unless the other one is worse off, or it can no longer run */
  lostPart(id, by) {
    const m = this.m, G = this.G, D = this.d, foe = by || this.foe; this.t = 0; if (id !== 'head') this.duel.maimed(id, by); if (m.akGuard || id === 'head' || !foe) return; const worse = foe.body && foe.body.n > (m.body ? m.body.n : 1) || foe.hp < m.hp - 0.25 || headless(foe);
    if (!worse && moveK(m) > 0.5 && Math.random() < 0.75 - 0.35 * D.aggr) { this.tire = 0; this.tireT = G.t + 7 + Math.random() * 6; }
  }
  isBad(o) { const t = this.bl.get(o); return t !== undefined && t > this.G.t; }
  /** ---- SCALE ---- (tier worlds) true when a monster of this size cannot reach e vertically: its mouth window is [y - 0.6, y + 2.3 R] with y = max(ground, SEA - 0.72 R) at e's spot (see Monster.eatEntities).
   *  Without it a forager picks things it can never eat (a static satellite on the seabed of a sea world) and stands next to them for ever. */
  unreach(e) { const m = this.m, y = Math.max(this.G.world.heightAt(e.x, e.z), -0.72 * m.R); return e.y > y + 2.3 * m.R || e.y + e.size * 0.5 < y - 0.6 * skR(m.R); }
  refreshElig() {
    const R = this.m.R, lo = EAT_MIN * R * 2.5, hi = EAT_MAX * R * 0.95, small = skR(R) < 1 || this.G.tier > 0;   /* ---- SCALE ---- so do the things of a sea world: every island, land and islet is an instance of one kind at its own scale */   // ---- SMALL START ---- below the reference size scaled-down instances (a 0.25 crab) hide behind their kind's base size: judge them by instance
    this.elig = KIND_LIST.filter((k) => k.batch && k.batch.list.length && !k.furn && !k.deco /* CITY LIFE: street things weigh nothing */ && !k.sea /* SEALIFE: the sea's own life (js/sealife.js) is out of a walker's reach */ && k.cat !== 'military' && k.ai !== 'jet' && (small || k.ai !== 'fish') && k.ai !== 'jelly' && k.name !== 'Whale' && (small ? anyFits(k.batch.list, lo, hi) : k.size >= lo && k.size <= hi));
    this.eligTier = this.m.lastTier;
  }
  pickForage() {
    const m = this.m, G = this.G, R = m.R, sk = skR(R), mk = 1 / (sk * sk * sk); let best = null, bs = -1;   // ---- SMALL START ---- sk: similarity scale of the absolute-metre ranges below; mk: mass in units of a reference-size monster's
    if (this.eligTier !== m.lastTier) this.refreshElig();
    // building candidates
    if (R >= CELL_EAT_R) {
      const bl = G.city.buildings, nb = (G.cfg.mode === 'duel' || G.cfg.mode === 'free') && G.cfg.apart > 0 && G.city.nearBuildings ? G.city.nearBuildings(m.x, m.z, 60 + 10 * R, []) : null, nn = nb ? Math.min(12, nb.length) : 0;   /* the short DUEL: the houses round it first. Fourteen random ones of the whole city sent it across town, hungry, for the first minute */
      for (let i = 0; i < 14 + nn; i++) {
        const b = i < nn ? nb[(Math.random() * nb.length) | 0] : bl[(Math.random() * bl.length) | 0]; if (!b || b.count <= 0 || this.isBad(b)) continue; if (nb && G.player && G.cfg.mode === 'duel' && Math.hypot(b.cx - G.player.x, b.cz - G.player.z) > 380) continue; const d = Math.hypot(b.cx - m.x, b.cz - m.z);
        const val = Math.min(b.count, 3000 + R * 80) * CELL_MASS * Math.min(1, R / 3); const s = val / (d + 60 + R * 3); if (s > bs) { bs = s; best = { x: b.cx, z: b.cz, kind: 'bld', b }; }
      }
    }
    // nearby entity candidates (spatial query) - strongly preferred
    { let cs = -1, cb = null; const mx = m.maxSize * 0.95, mn = m.minSize * 2.5;
      G.ents.query(m.x, m.z, (60 + 9 * R) * Math.max(sk, 0.3), (e) => { if (!e.alive || e.abs || e.indoor || e.furn || e.k.deco || e.k.sea || this.isBad(e) || e.size > mx || e.size < mn || e.k.cat === 'military' || e.k.ai === 'jet' || (e.k.ai === 'fish' && sk >= 1) || e.k.ai === 'jelly') return; if (G.tier > 0 && this.unreach(e)) return; /* ---- SCALE ---- */ const d = Math.hypot(e.x - m.x, e.z - m.z); const s = Math.pow(Math.max(0.05, e.mass * mk), 0.6) / (d + 10 * sk + R); if (s > cs) { cs = s; cb = e; } });
      if (cb) { const s = cs * 40 * (R < CELL_EAT_R ? 1.6 : 0.5); if (s > bs) { bs = s; best = { x: cb.x, z: cb.z, kind: 'ent', e: cb }; } } }
    // far entity candidates
    const el = this.elig; if (el.length) for (let i = 0; i < 24; i++) {
      const k = el[(Math.random() * el.length) | 0], list = k.batch.list; const e = list[(Math.random() * list.length) | 0]; if (!e || !e.alive || e.abs || e.indoor || this.isBad(e)) continue;
      if (G.tier > 0 && this.unreach(e)) continue; // ---- SCALE ----
      if ((sk < 1 || G.tier > 0) && (e.size < m.minSize * 2.5 || e.size > m.maxSize * 0.95)) continue;   // ---- SMALL START ---- the kind passed on some instance, not necessarily this one
      if (!G.ents.world.allReach && !G.ents.world.isLand(e.x, e.z) && e.k.cat !== 'life' && e.k.cat !== 'vehicle') continue;
      const d = Math.hypot(e.x - m.x, e.z - m.z); const s = Math.pow(Math.max(0.05, e.mass * mk), 0.75) / (d + 40 * sk + R * 2) * (R < 3 ? 1.5 : 1) * (1 + (e.k.cat === 'life' ? 0.3 : 0)); if (s > bs) { bs = s; best = { x: e.x, z: e.z, kind: 'ent', e }; }
    }
    if (!best) {   // ---- SMALL START ---- a small creature with nothing in sight explores around itself instead of trekking to the city
      const a = Math.random() * 6.283, small = sk < 1, r = small ? 20 + Math.random() * 60 : Math.random() * 300, hx = small ? m.x : G.city.center.x, hz = small ? m.z : G.city.center.z;
      best = { x: hx + Math.cos(a) * r, z: hz + Math.sin(a) * r, kind: 'wander' };
    }
    this.goal = best; this.goalT = 9 + Math.random() * 5;
  }
  update(dt) {
    const m = this.m, G = this.G; if (!m.alive || m.intro > 0 || headless(m)) { m.in.x = m.in.z = 0; return; }
    this.t -= dt; this.goalT -= dt; m.in.breath = this.breathHold ? true : false; m.in.look = 0;
    // rubber-band vs. human
    this.catchT -= dt; if (this.catchT <= 0) {
      this.catchT = 1.5; const p = G.player; if (p && p.alive && G.mode !== 'solo' && !G.cfg.noCatchup) { const r = p.mass / m.mass; m.catchup = r > 1 ? clamp(Math.pow(r, 0.3), 1, this.d.rbUp ?? 1.45) : clamp(Math.pow(r, 0.5), 0.45, 1); } else m.catchup = 1;
    }
    if (this.t <= 0) { this.t = this.d.react * (0.8 + Math.random() * 0.4); this.decide(); }
    { const h = this.prey; if (h && this.huntT > G.t && h.alive && !h.dead && this.mode === 'forage') { const tx = this.svX ?? h.x, tz = this.svZ ?? h.z, dx = tx - m.x, dz = tz - m.z, d = Math.hypot(dx, dz) || 1; this.goal = { x: tx + dx / d * 0.8 * m.R, z: tz + dz / d * 0.8 * m.R, kind: 'hunt' }; this.goalT = 0.6; if (this.stareT > G.t) { m.in.x = m.in.z = 0; m.faceYaw = Math.atan2(h.x - m.x, h.z - m.z); return; } }   /* it runs to where it last SAW you (survivalAI) */ else if (h && !(this.huntT > G.t && h.alive)) { this.prey = null; this.goalT = 0; } else if (this.sniff && this.mode === 'forage') { const q = this.sniff; this.goal = { x: q.x, z: q.z, kind: 'sniff' }; this.goalT = 0.6; if (q.at > 0) m.in.look = Math.sin(q.at * 1.9) * 0.9; } }   /* SURVIVAL: hunting the person (survivor.js) */
    { const fo = this.foe, in_ = this.mode === 'fight' && fo && fo.alive && Math.hypot(fo.x - m.x, fo.z - m.z) < 9 * m.R; this.tire = Math.max(0, this.tire + (in_ ? dt : -0.7 * dt)); if (m.downed > 0) { if (!this.fellN) this.tire += 8; this.fellN = true; } else this.fellN = false;
      if (this.tire > this.tireAt * (G.monsters.length > 2 ? 0.55 : 1.9) /* in a crowd somebody is always biting somebody: shorter rounds */ && !(m.downed > 0) && !m.akGuard) { this.tire = 0; this.tireAt = 24 + Math.random() * 8; this.tireT = G.t + (G.monsters.length > 2 ? 18 : 7) + Math.random() * 5; } }   /* DUEL: nobody brawls for ever: after half a minute (sooner when it was knocked down) it breaks off and eats, whoever is winning */
    if (this.duel.tick(dt)) { if (this.puff > 0 && (this.puff -= dt) <= 0) { this.ranT = 0; m.cruise = 1; } /* it gets its breath back in a fight too: the clock stood still here and it fought at half speed */ this.stuckT = 0; this.stuckGo = 0; this.lastPos.x = m.x; this.lastPos.z = m.z; this.unT = 0; if (this.goal) this.goalT = 2; seaLeash(this, dt); return; }   /* DUEL: it has the feet and the jaws */
    /* DUEL: a rival that has lost the race for size ran for ever, three times smaller, until the clock ran out. After twenty seconds of flight it is out of breath for ten */
    if (G.cfg.mode === 'duel' && !G.net && !m.isRemote) { const p = this.rival, f = this.mode === 'flee' && p && p.R > 1.45 * m.R && Math.hypot(p.x - m.x, p.z - m.z) < 40 * p.R; if (this.puff > 0) { this.puff -= dt; m.cruise = 0.5; if (this.puff <= 0) this.ranT = 0; } else { m.cruise = 1; this.ranT = f ? (this.ranT || 0) + dt : Math.max(0, (this.ranT || 0) - 0.5 * dt); if (this.ranT > 20) this.puff = 10; } }
    // move toward goal
    let gx = 0, gz = 0, run = 0;
    if (this.goal) {
      if (this.goal.e) { if (!this.goal.e.alive || this.goal.e.abs) this.goalT = 0; else { this.goal.x = this.goal.e.x; this.goal.z = this.goal.e.z; } }
      const dx = this.goal.x - m.x, dz = this.goal.z - m.z, d = Math.hypot(dx, dz);
      const sk = skR(m.R), arrive = this.goal.kind === 'bld' ? 0.5 * m.R + 3 * sk : this.mode === 'hunt' || this.mode === 'fight' ? 0.6 * m.R : (1.0 * m.R + sk) * (0.8 + 0.2 * sk);   // ---- SMALL START ---- sk: the +1 m / +3 m stop-short margins scale down; a small forager closes to 0.8x so it ends inside its (also scaled) reach
      if (G.tier > 0 || sk < 1) { // ---- SCALE ---- stall breaker (also below the reference size: a fish under the mouth window / a crab on a ledge): parked within reach of a forage target for 2.5 s without it dying (cannot be eaten from here) -> blacklist it and re-plan
        if (this.goal.e && this.mode === 'forage' && d <= arrive) { this.arriveT = (this.arriveT || 0) + dt; if (this.arriveT > 2.5) { this.bl.set(this.goal.e, G.t + 14); this.arriveT = 0; this.goalT = 0; } } else this.arriveT = 0;
      }
      if (d > arrive) { gx = dx / d; gz = dz / d; run = 1; } else if (this.goal.kind !== 'ent') this.goalT = Math.min(this.goalT, 0.3);
      if (this.mode === 'flee') { gx = this.goal.x; gz = this.goal.z; run = 1; }
      if (this.goalT <= 0 && this.mode === 'forage') this.pickForage();
    } else this.pickForage();
    // wander perturbation
    this.wander += dt * 0.7; const w = Math.sin(this.wander) * 0.18; const c = Math.cos(w), s = Math.sin(w); const ox = gx * c - gz * s, oz = gx * s + gz * c;
    m.in.x = ox * run; m.in.z = oz * run;
    { const rv = this.rival; if (rv && rv.alive && (this.mode === 'fight' || this.mode === 'hunt') && Math.hypot(rv.x - m.x, rv.z - m.z) < 0.7 * (m.R + rv.R)) { m.in.x *= 0.12; m.in.z *= 0.12; } }
    // get-unstuck steering: a random heading for 2-3.5 s after a stall, then re-plan (the goal that stalled stays blacklisted ~8 s)
    if (this.unT > 0) { this.unT -= dt; m.in.x = Math.sin(this.unDir); m.in.z = Math.cos(this.unDir); if (this.unT <= 0) { this.goalT = 0; if (this.mode === 'forage') this.goal = null; } }
    // stuck detection: it moved under half a body length in 1.2 s although its legs carried it at least three times as far (it walks into something). A heavy monster
    // that is still getting going or turning round (slow on its feet, wading) moves little but is not stuck: it used to be thrown onto a random heading, again and again.
    this.stuckT += dt; this.stuckGo = (this.stuckGo || 0) + Math.hypot(m.vx, m.vz) * dt; if (this.stuckT > 1.2) {
      this.stuckT = 0; const moved = Math.hypot(m.x - this.lastPos.x, m.z - this.lastPos.z), went = this.stuckGo; this.stuckGo = 0;
      const rv = this.rival, melee = (this.mode === 'hunt' || this.mode === 'fight') && rv && rv.alive && Math.hypot(rv.x - m.x, rv.z - m.z) < 1.6 * (m.R + rv.R); // pinned against the rival itself (melee) is not geometry-stuck: no break-off steering (verifier fix)
      if (this.unT <= 0 && run && !melee && moved < 0.5 * m.R && moved < 0.35 * went && m.stun <= 0) {
        const key = this.goal && (this.goal.e || this.goal.b); if (key) this.bl.set(key, G.t + 8 + Math.random() * 2);
        if (this.bl.size > 24) for (const [k, t] of this.bl) if (t < G.t) this.bl.delete(k);
        this.unDir = Math.atan2(m.in.x, m.in.z) + (Math.random() < 0.5 ? -1 : 1) * (1.5 + Math.random() * 1.3); this.unT = 2 + Math.random() * 1.5; this.goalT = 0; if (this.mode === 'forage') this.goal = null;
      }
      this.lastPos.x = m.x; this.lastPos.z = m.z;
    }
    // dash
    if (m.lvl.dash && m.cd.dash <= 0 && run && (this.mode === 'hunt' || this.mode === 'flee') && this.rival && (Math.hypot(this.rival.x - m.x, this.rival.z - m.z) > 5 * m.R) === (this.mode === 'hunt')) m.cast('dash');   /* hunting: to close a gap; fleeing: to make one */
    else if (m.lvl.dash && m.cd.dash <= 0 && run && this.mode === 'forage' && this.goal && Math.hypot(this.goal.x - m.x, this.goal.z - m.z) > 60 + 10 * m.R && Math.random() < dt * 0.5) m.cast('dash');
    seaLeash(this, dt);   /* OPEN SEA: not for ever out at sea (js/farsea.js) */
  }
  decide() {
    const m = this.m, G = this.G, d = this.d, ps = Math.max(skR(m.R), 0.3); let threat = null,   // ---- SMALL START ---- ps: perception range scale (a small creature still has to find its rival on a 2 km island)
       prey = null, rival = null, td = 1e9, pd = 1e9, rd = 1e9;
    const I = this.inst, io = I.on(); if (io) I.feel();
    const pvp = pvpOpen(G); // before the showdown rivals neither hunt, fear nor fight each other (monster-vs-monster damage is off)
    if (pvp) for (const o of G.monsters) {
      if (o === m || !o.alive || o.intro > 0 || o.human) continue; const dist = Math.hypot(o.x - m.x, o.z - m.z);   /* SURVIVAL: the person is prey only through survivalAI */
      if (!this.perceive(o, dist)) continue;   /* SWIM: a monster with its head under the surface is unseen (felt only when it brushes past) */
      // ---- P1:combat ---- health changes the picture: a DOWNED rival my own size is prey (it can be swallowed right now); I am no prey for a monster that is itself on the ground
      const down = o.downed > 0.25 || headless(o);   /* BODY */
      if (m.R >= (down ? downNeed(G) : SWALLOW) * o.R * 1.0) { if (dist < pd) { pd = dist; prey = o; } } else if (o.R >= SWALLOW * m.R * 0.97 && !down) { if (dist < td) { td = dist; threat = o; } } else if (dist < rd) { rd = dist; rival = o; }
    }
    // ---- P1:combat ---- badly hurt and the rival is in better shape: break off (the flee branch bends toward food, and eating heals); a hurt / downed rival is pressed
    const boss = !!m.akGuard;   /* a story boss never runs */
    if (this.heal && (m.hp > (G.monsters.length > 2 ? 0.72 : 0.55) || G.t - this.heal > 60)) { this.heal = 0; this.peaceT = 0; if (this.foe) this.duel.seen.delete(this.foe); }   /* DUEL: it has eaten itself well again: it comes back, and says so */
    const weak = rival && !boss && !(rival.downed > 0) && (m.hp < (this.d.low || CMB.aiLow) ? rival.hp > m.hp + 0.12 && rd < 14 * m.R + 30 * ps : this.heal > 0 && rival.hp > m.hp && rd < 9 * m.R + 15 * ps); const spent = G.t < this.tireT; const corner = !spent && weak && this.mode !== 'flee' && rd < (rival.breathOn ? 6 : 4) * m.R && !(rival.stun > 0.2) && !(m.lvl.dash && m.cd.dash <= 0 && !rival.breathOn) || weak && this.mode === 'flee' && rd < 3 * m.R && !(m.dashT > 0) && G.t - this.heal > 1.5;   /* too close to turn its back: it fights on until it has made room */ if (weak && !this.heal) this.heal = G.t;
    if ((weak && !corner || spent && rival && rd < 10 * m.R) && !threat) { threat = rival; td = rd; rival = null; }
    const bitten = corner || !spent && rival && m.hurtBy === rival && G.t - m.lastHurt < 1.5 && rd < 8 * m.R, press = rival && !spent && ((rival.downed > 0 || rival.hp < 0.45) && m.hp > rival.hp || bitten /* grazing or not: whoever bites it has a fight */);
    this.rival = null; this.breathHold = false;
    /* a vastly bigger monster (often the player) is only fled when it is actually near: before, its huge flee radius kept every rival running forever, and rivals stopped fighting each other */
    const tq = threat ? threat.R / Math.max(0.01, m.R) : 0, fleeR = tq < 2.5 ? 90 * ps + 9 * (threat ? threat.R : 0) : 40 * ps + 4 * threat.R + 8 * m.R;
    if (threat && td < fleeR) {
      if (io) { I.busy(); I.slip(threat, td); } this.mode = 'flee'; this.rival = threat; const dx = m.x - threat.x, dz = m.z - threat.z, dd = Math.hypot(dx, dz) || 1; let fx = dx / dd, fz = dz / dd;
      // bend toward the nearest food rich direction so we keep growing while fleeing
      if (this.goal && this.goal.kind !== 'wander') { const gx = this.goal.x - m.x, gz = this.goal.z - m.z, gl = Math.hypot(gx, gz) || 1; if ((gx * fx + gz * fz) / gl > -0.2) { fx = fx * 0.6 + gx / gl * 0.4; fz = fz * 0.6 + gz / gl * 0.4; } }
      // keep inside the island: steer around the edge
      const rr = Math.hypot(m.x, m.z); if (rr > 900) { fx -= m.x / rr * 0.8; fz -= m.z / rr * 0.8; }
      const fl = Math.hypot(fx, fz) || 1; this.goal = { x: fx / fl, z: fz / fl, kind: 'flee' };
      if (td < 3 * threat.R && m.lvl.whirl && m.cd.whirl <= 0) m.cast('whirl');
      this.combat(threat, td);
    } else if (io && I.plan && I.plan.k === 'ambush' && !(m.hurtBy && G.t - m.lastHurt < 0.6) && (prey || rival) === I.plan.o && I.follow(pvp)) { if (this.mode === 'fight') this.combat(this.rival, Math.min(pd, rd));   /* it lies in wait: no dice */
    } else if (prey && (pd < 140 * ps + 12 * m.R || Math.random() < d.aggr * 0.5)) {
      if (io) I.busy(); this.mode = 'hunt'; this.rival = prey; this.goal = { x: prey.x + prey.vx * 0.4, z: prey.z + prey.vz * 0.4, kind: 'hunt' }; this.goalT = 3; this.combat(prey, pd);
    } else if (rival && !(this.heal && !press && !corner) && rd < 25 * m.R + 60 * ps && (press || Math.random() < d.aggr || rd < 6 * m.R || (this.mode === 'fight' && rd < 14 * m.R + 30 * ps) /* DUEL: on its way it does not change its mind twice a second */ || (G.cfg.mode === 'free' && G.cfg.truce === 0 && !this.duel.seen.has(rival)) /* 'Monsters can fight: right away' means the first meeting too */) && (m.massTarget > m.startMass * 1.3 || ((G.cfg.mode === 'free' || G.cfg.mode === 'duel') && G.cfg.truce >= 0) /* the player chose when fighting starts */) && this.fightOk(press)) {
      if (this.mode !== 'fight') { this.fightT0 = G.t; this.fightEx = 0; this.fightLen = (G.monsters.length > 2 ? 11 : 30) + Math.random() * (G.monsters.length > 2 ? 6 : 14) /* FIGHT: with only the two of them there is nobody to run into: the round is longer */; this.chaseT = G.t; } else if (rd > 10 * m.R && G.t - this.chaseT < 25) this.fightT0 = G.t;   /* the walk there does not count */
      if (io) I.busy(); this.mode = 'fight'; this.rival = rival; this.goal = { x: rival.x, z: rival.z, kind: 'fight' }; this.goalT = 2; if (!this.duel.can(rival)) this.combat(rival, rd);
    } else if (this.searchOk()) {
      // SWIM: the monster it was fighting dived out of sight: it goes to where it last saw it and circles there (under the water itself where it can)
      const L = this.mem.get(this.foe); this.mode = 'search'; this.sOrb += 0.9; const r = 1.5 * m.R + 0.5 * this.foe.R, dl = Math.hypot(L.x - m.x, L.z - m.z);
      this.goal = dl > 2.5 * m.R ? { x: L.x, z: L.z, kind: 'search' } : { x: L.x + Math.cos(this.sOrb) * r, z: L.z + Math.sin(this.sOrb) * r, kind: 'search' }; this.goalT = 2;
    } else if (io && I.choose(pvp)) { if (this.mode === 'forage') this.forageAbilities();
    } else { if (this.mode !== 'forage') { this.goal = null; this.goalT = 0; } this.mode = 'forage'; this.forageAbilities();
      /* a DUEL with the short truce: somebody has to come. Soon after the fighting is open (Easy takes its time) it walks over, and again after every round; within its usual range the duel starts by itself */
      const meal = rival || prey; if (meal && pvp && G.cfg.mode === 'duel' && G.cfg.apart > 0 && !spent && !this.heal && G.elapsed > (G.cfg.truce || 0) + 50 * (1 - d.aggr) ** 2) {
        /* thirty seconds of coming that bring it no nearer (the other one swims about far out): it eats for half a minute, and then comes again. It used to swim after it for three minutes and did not grow */
        const cd = meal === rival ? rd : pd; if (this.comeAt === undefined || G.t - this.comeL > 4 || cd < this.comeD - 6 * m.R) { this.comeAt = G.t; this.comeD = cd; } this.comeL = G.t; if (G.t - this.comeAt > 30) { this.comeOff = G.t + 30; this.comeAt = undefined; }
        if (!(G.t < this.comeOff)) { this.goal = { x: meal.x, z: meal.z, kind: 'come' }; this.goalT = 3; } } }
    if (this.rival) this.foe = this.rival;
    this.water();
  }
  /** SWIM: can this monster see o? Seen: its last position is remembered. A submerged monster is felt only within about a body length (js/swim.js m.subm). */
  perceive(o, dist) {
    if (o.subm && Math.hypot(dist, o.y - this.m.y) > (this.m.subm ? 4.5 : 1.1) * (this.m.R + o.R)) return false;   /* FIGHT: two that are both under water feel each other from afar; from the surface a diver is lost */   /* a deep diver is out of reach of the senses even straight below */
    let k = this.mem.get(o); if (!k) { k = { x: 0, z: 0, t: 0 }; this.mem.set(o, k); } k.x = o.x; k.z = o.z; k.t = this.G.t; return true;
  }
  /** SWIM: lost a fight partner under the water less than 12 s ago, and it is still alive and still hidden */
  searchOk() {
    const o = this.foe, L = o && this.mem.get(o); if (!L || !o.alive || !o.subm || this.G.t - L.t > 12 || !pvpOpen(this.G)) { if (this.mode === 'search') this.foe = null; return false; }
    return this.mode === 'hunt' || this.mode === 'fight' || this.mode === 'search';
  }
  /** SWIM: the water as cover and as a hunting ground. Flee: dive where it is deep enough, else steer for deep water. Hunt / fight: stalk under the surface and burst
   *  out at the rival (Swimmer.lunge). Search: lurk under the water. Foraging: back up to the surface (a hidden monster eats nothing) once the hiding time is over. */
  water() {
    const m = this.m, G = this.G, sw = m.swim; if (!sw || !sw.mul) return; const R = m.R, can = sw.on && sw.canHide(R, m.groundY), o = this.rival;
    if (this.mode === 'flee') {
      if (can) { sw.dive = true; sw.aimK = 1; this.hideT = G.t + 5 + Math.random() * 5; }   /* DEEP: down to the floor */
      else if (this.goal && this.goal.kind === 'flee') {   /* steer for the nearest deep water that is not toward the threat */
        const fx = this.goal.x, fz = this.goal.z, need = 1.6 * R; let bx = 0, bz = 0, bd = 1e9;
        for (let i = 0; i < 8; i++) { const a = i * 0.785, dx = Math.sin(a), dz = Math.cos(a); if (dx * fx + dz * fz < -0.2) continue; for (const d of [3, 6, 10]) { if (G.world.heightAt(m.x + dx * d * R, m.z + dz * d * R) < -need) { if (d < bd) { bd = d; bx = dx; bz = dz; } break; } } }
        if (bd < 1e9) { const nx = fx * 0.4 + bx * 0.6, nz = fz * 0.4 + bz * 0.6, l = Math.hypot(nx, nz) || 1; this.goal.x = nx / l; this.goal.z = nz / l; }
      }
    } else if ((this.mode === 'hunt' || this.mode === 'fight') && o) {
      const dx = o.x - m.x, dz = o.z - m.z, d = Math.hypot(dx, dz) || 1, face = (dx * Math.sin(m.yaw) + dz * Math.cos(m.yaw)) / d;
      sw.aimK = o.subm && sw.lo < sw.hi ? Math.min(1, Math.max(0, (sw.hi - o.y - 0.9 * (o.R - R)) / (sw.hi - sw.lo))) : d < 6 * R + o.R ? 0 : 0.55;   /* DEEP: go to the depth of a rival it feels under the water; else stalk at depth, come up under the prey */
      if (o.subm && can) { sw.dive = true; return; }
      if (sw.sub && d < 2.8 * R + 0.8 * o.R && face > 0.5 && !(o.subm)) { if (sw.lunge(0.8)) this.hideT = 0; }   /* the ambush */
      else if (can && d > 3.4 * R + o.R && this.d.aggr > 0.3) sw.dive = true;   /* the bolder ones close in unseen */
      else if (!can) sw.dive = false;
    } else if (this.mode === 'search') { sw.dive = can; sw.aimK = 0.4; }
    else if (!(this.hideT > G.t)) sw.dive = false;
  }
  /** may this rival (keep) brawl? A hurt opponent is always pressed; otherwise a brawl lasts fightLen seconds, then the rival walks off and eats for 7-12 s. */
  fightOk(press) {
    const t = this.G.t; if (t < this.tireT) return false; if (press) return true; if (t < (this.peaceT || 0)) return false;
    if (this.mode === 'fight' && t - (this.fightT0 || 0) > (this.fightLen || 6)) { const m = this.m, o = this.foe; if (o && o.alive && (this.fightEx || 0) < 3 && m.hp > 0.55 && m.hp > o.hp - 0.15 && Math.hypot(o.x - m.x, o.z - m.z) < 7 * m.R) { this.fightEx = (this.fightEx || 0) + 1; this.fightT0 += 4; return true; }   /* DUEL: it does not turn its back on somebody it is beating */ this.peaceT = t + (this.G.monsters.length > 2 ? 7 : 3.5) + Math.random() * 4; return false; }
    return true;
  }
  combat(o, dist) {
    const m = this.m, G = this.G; const ang = Math.atan2(o.x - m.x, o.z - m.z); const off = Math.abs(angDiff(m.yaw, ang));
    // breath
    const du = this.duel; if (m.breathOn && !m.akGuard) { du.rayOn = (du.rayOn || 0) + this.d.react; if (du.rayOn > 1.8) { du.rayT = G.t + 8 + 5 * Math.random(); du.rayOn = 0; } } else du.rayOn = 0;   /* FIGHT: a burst of the ray, then it comes to bite (js/duel.js keeps the same clock on land) */
    if (m.lvl.breath && (G.t > (du.rayT || 0) || m.akGuard || this.mode === 'flee') && m.heat > 0.35 && dist < (10 + 7 * m.R) * 0.95 + 4 && (this.mode !== 'flee' || dist > 3 * m.R && (!this.heal || o.breathOn)) /* a beaten one runs, it does not back away spitting fire */) { m.faceYaw = ang; this.breathHold = true; m.in.breath = true; }
    if (m.lvl.whirl && m.cd.whirl <= 0 && dist < 2.7 * m.R + 3) m.windup('whirl', CMB.windWhirl);   // ---- P1:combat ---- telegraphed (was an instant cast)
    if (m.lvl.stomp && m.cd.stomp <= 0 && dist < 3.4 * m.R + 4 && Math.random() < 0.6) m.cast('stomp');
    if (m.lvl.roar && m.cd.roar <= 0 && this.mode !== 'flee' && dist > 4 * m.R + 2 * o.R && dist < 20 * m.R + 40 && off < 0.5 && Math.random() < 0.15) { if (m.cast('roar')) m.nukeAim = o; }   /* the big breath: only at range, facing the rival, and not the instant it is ready */
    if (dist < 1.7 * m.R + 0.7 * o.R && off < 0.6) m.windup('bite', o.downed > 0 ? 0.12 : CMB.windBite);   // ---- P1:combat ---- telegraphed bite: the jaw rears back first (a downed rival is torn at quickly)
  }
  forageAbilities() {
    const m = this.m, G = this.G;
    if (m.lvl.stomp && m.cd.stomp <= 0 && m.R >= 2 && Math.random() < 0.08) { const near = G.city.nearBuildings(m.x, m.z, 3 * m.R + 6, []); if (near.length) m.cast('stomp'); }
    // military threats
    if (m.lvl.breath && m.heat > 0.5) { const t = G.nearestMilitary(m.x, m.z, 14 * m.R + 30); if (t) { m.faceYaw = Math.atan2(t.x - m.x, t.z - m.z); this.breathHold = true; m.in.breath = true; } }
    if (m.lvl.whirl && m.cd.whirl <= 0 && G.projectilesNear(m.x, m.z, 3 * m.R + 4)) m.cast('whirl');
  }
}


/* ---- LEFT-BEHIND RIVALS ---- a rival the hero outgrew at a stage change stays on its own island at its true size. It used to stand frozen there; now it lives:
   it ambles to land points near where it was left, pauses to look around, and runs from the hero when the hero comes close. It never steps toward water. */
export function islandTick(m, G, dt) {
  m.in.breath = false; m.in.bite = false; m.in.look = 0;
  if (!m.alive || m.intro > 0) { m.in.x = m.in.z = 0; return; }
  { const P = G.player; if (!G.net && P && P !== m && m.R >= 0.25 * P.R) { m.leftBehind = false; m._isl = null; if (m.brain) { m.brain.goal = null; m.brain.goalT = 0; } return; } }   /* it ate its way back up: it rejoins as a normal rival */
  const R = m.R, land = (x, z) => m.ground(x, z, m.y) > SEA + 0.1 * R;
  let s = m._isl; if (!s || s.tier !== G.tier || Math.abs(s.R - R) > 0.5 * R) s = m._isl = { tier: G.tier, R, hx: m.x, hz: m.z, gx: m.x, gz: m.z, t: 0, pause: 0.4 + Math.random() * 1.2, look: 0 };
  const onLand = land(m.x, m.z);
  const P = G.player; let fx = 0, fz = 0, flee = false, k = 0.5;
  if (P && P.alive && P !== m) { const dx = m.x - P.x, dz = m.z - P.z, d = Math.hypot(dx, dz) || 1; if (d < 1.5 * P.R + 12 * R) { fx = dx / d; fz = dz / d; flee = true; k = 1; s.pause = 0; s.t = 0; } }
  /* two rivals left behind on the same island brawl, in fight / peace cycles like the normal AI */
  if (!flee && m.brain && pvpOpen(G)) { const b = m.brain; let o = null, od = 1e9;
    for (const q of G.monsters) { if (q === m || !q.alive || !q.leftBehind || q.human || q.intro > 0) continue; const dd = Math.hypot(q.x - m.x, q.z - m.z); if (dd < od) { od = dd; o = q; } }
    if (o && od < 45 * Math.max(R, o.R) && b.fightOk(false)) { if (b.mode !== 'fight') { b.fightT0 = G.t; b.fightLen = 5 + Math.random() * 4; } b.mode = 'fight';
      if (od > 1.2 * R + 0.6 * o.R) { fx = (o.x - m.x) / od; fz = (o.z - m.z) / od; k = 0.9; } else { m.faceYaw = Math.atan2(o.x - m.x, o.z - m.z); k = 0; }
      b.combat(o, od); s.pause = 0; s.t = 0; flee = true; }
    else if (b.mode === 'fight') { b.fightOk(false); b.mode = 'island'; } }
  if (!flee) {
    s.t -= dt; let dx = s.gx - m.x, dz = s.gz - m.z, d = Math.hypot(dx, dz);
    if (d < 1.5 * R || s.t <= 0) {
      if (s.pause > 0) { s.pause -= dt; m.in.x = m.in.z = 0; s.look += dt; m.in.look = Math.sin(s.look * 1.3) * 0.6; return; }
      const cx = onLand ? s.hx : m.x, cz = onLand ? s.hz : m.z, span = onLand ? 26 : 60;
      for (let i = 0; i < 12; i++) { const a = Math.random() * 6.2832, r = (5 + Math.random() * span) * R, x = cx + Math.sin(a) * r, z = cz + Math.cos(a) * r;
        if (land(x, z) && land(0.5 * (x + m.x), 0.5 * (z + m.z))) { s.gx = x; s.gz = z; break; } }
      s.t = 2 + Math.hypot(s.gx - m.x, s.gz - m.z) / Math.max(0.05, 0.6 * m.speed()); s.pause = 0.4 + Math.random() * 1.4; dx = s.gx - m.x; dz = s.gz - m.z; d = Math.hypot(dx, dz);
      if (d < 1.5 * R) { m.in.x = m.in.z = 0; return; }
    }
    fx = dx / d; fz = dz / d; k = 0.85 + 0.15 * Math.sin(G.t * 0.7 + m.id);
  }
  /* edge guard: probe ahead; turn along the shore when the next step would be water, stop when every heading is */
  if (onLand) { const pr = 2.4 * R;
    if (!land(m.x + fx * pr, m.z + fz * pr)) { let ok = false;
      for (const a of [0.6, -0.6, 1.2, -1.2, 1.8, -1.8, 2.5, -2.5]) { const c = Math.cos(a), sn = Math.sin(a), x = fx * c - fz * sn, z = fx * sn + fz * c; if (land(m.x + x * pr, m.z + z * pr)) { fx = x; fz = z; ok = true; break; } }
      if (!ok) fx = fz = 0; if (!flee) s.t = Math.min(s.t, 0.5); } }
  m.in.x = fx * k; m.in.z = fz * k;
}
