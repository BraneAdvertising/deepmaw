// WHAT A RIVAL WANTS when it is not fighting (Duel and Free Play, offline; the story and online play keep their own order). js/ai.js decides who is prey, threat or equal, js/duel.js how a fight looks;
// this file sends the rival somewhere on purpose instead of from house to house:
//   seek     after a while of eating it picks somebody and goes there. Which one: whom it has a grudge against, who is hurt, who is near, whom it can beat. Not only you: rivals seek each other too.
//   ambush   SKRITCH nearly always, DEEPMAW often, the others seldom: it goes to a house beside your way, crouches behind it, waits, and jumps. While it lies there the map and its tag do not show it.
//   slip     hurt and out of your sight it is gone from the map as well, until it is seen again.
//   grudge   grows with every blow, limb, fall and stolen prize. A full grudge is said out loud and then acted on: it comes back for you, also a little too small for it.
//   prize    something is going on in the world (js/events.js): the greedy ones run there.
//   memory   how your matches against each species ended is kept (dm_rivals). Whoever lost to you last time starts with a grudge.
// Everything in body lengths and seconds, so every tier works. Runs inside Brain.decide (two or three times a second): a few numbers, nothing per frame.
import { clamp, skR } from './util.js';
import { CMB, downNeed } from './combat_core.js';
import { headless, moveK } from './body.js';

/** seek: seconds between two outings (Normal); ambush: chance that an outing is one; greed: chance to run for a prize; proud: how much grudge it takes; bold: how much bigger than itself (x) a grudge will take on; back: seconds it nurses its wounds before the grudge calls */
export const WILL = {
  gormaul: { seek: [34, 52], ambush: 0.08, greed: 0.5, proud: 0.9, bold: 1.22, back: 12 },
  skritch: { seek: [30, 50], ambush: 0.85, greed: 0.9, proud: 1.4, bold: 1.08, back: 20 },
  ferrox:  { seek: [38, 58], ambush: 0.12, greed: 0.45, proud: 1.3, bold: 1.15, back: 14 },
  deepmaw: { seek: [36, 56], ambush: 0.5, greed: 0.7, proud: 1.1, bold: 1.15, back: 16 },
};
const KEY = 'dm_rivals', SAY = 24;
const store = { get() { try { return JSON.parse(localStorage.getItem(KEY)) || {}; } catch (e) { return {}; } }, set(v) { try { localStorage.setItem(KEY, JSON.stringify(v)); } catch (e) { /* private mode */ } } };
export const memory = (pal) => store.get()[pal] || { won: 0, lost: 0, run: 0 };
/** the match is over: kind 'victory' = the player beat every rival. run: how often in a row the player won (minus: lost) */
export function remember(g, kind) { const c = g.cfg; if (!c || c.mode !== 'duel' || c.net || c.story || kind === 'time') return; const all = store.get(), P = g.player; for (const m of g.monsters) { if (m === P || m.human) continue; const r = all[m.palKey] || { won: 0, lost: 0, run: 0 }, w = kind === 'victory'; r[w ? 'won' : 'lost']++; r.run = w ? Math.max(1, r.run + 1) : Math.min(-1, r.run - 1); all[m.palKey] = r; } store.set(all); }

export class Instinct {
  constructor(b) { this.b = b; this.m = b.m; this.G = b.G; this.gr = new Map(); this.plan = null; this.next = 0; this.t0 = -1; this.said = -99; this.spot = { x: 0, z: 0 }; this.hitT = 0; this.wasDown = false; this.lostN = 0; this.count = { seek: 0, ambush: 0, pounce: 0, revenge: 0, prize: 0, slip: 0 }; this.met = false; }
  get W() { return WILL[this.m.palKey] || WILL.deepmaw; }
  on() { const G = this.G, c = G.cfg; return !!c && (c.mode === 'duel' || c.mode === 'free') && !c.story && !G.net && !this.m.leftBehind && !this.m.isRemote && !c.attract; }
  grudge(o) { return this.gr.get(o) || 0; }
  bear(o, k) { if (!o || o === this.m) return; const w = this.W, was = this.grudge(o), v = Math.min(3, was + k); this.gr.set(o, v); if (was < w.proud && v >= w.proud) { this.next = Math.min(this.next, this.G.t + w.back); if (o.isPlayer && this.G.t - this.said > SAY) { this.said = this.G.t; this.G.hud.toast(`${this.m.name} WILL REMEMBER THAT`, 'It will come back for you', 'tier'); } } }
  /** Brain.decide, before it chooses: what has been done to it since */
  feel() {
    const m = this.m, G = this.G; if (!this.met) { this.met = true; if (G.cfg.mode === 'duel') { const r = memory(m.palKey); if (r.run > 0) this.gr.set(G.player, Math.min(this.W.proud * 0.9, 0.35 * r.run)); } this.next = G.t + 8 + 10 * Math.random(); }
    if (m.lastHurt > this.hitT + 0.4 && m.hurtBy && m.hurtBy !== m && m.hurtBy.alive) { this.hitT = m.lastHurt; this.bear(m.hurtBy, 0.06); }
    if (m.downed > 0 !== this.wasDown) { this.wasDown = m.downed > 0; if (this.wasDown && m.hurtBy) this.bear(m.hurtBy, 0.6); } const n = m.body ? m.body.n : 0; if (n > this.lostN && m.hurtBy) this.bear(m.hurtBy, 0.7); this.lostN = n;
    if (this.plan && this.plan.k !== 'ambush' || m.hidden && !this.plan && !this.covered(G.player)) m.hidden = false;   /* seen again */
    if (this.plan && this.plan.k === 'ambush' && G.tier > 0) this.drop();   /* the house it lay behind stood in the last world */
  }
  /** it runs and nobody can see it any more: off the map */
  slip(from, d) { const m = this.m, G = this.G; const h = !!from && d > 9 * m.R && this.covered(from); if (h && !m.hidden) this.count.slip++; m.hidden = h; }
  covered(o) { const m = this.m, G = this.G; if (m.subm && !o.subm) return true; if (G.tier > 0 || !G.city.rayBlocked) return false; return G.city.rayBlocked(o.x, o.y + 1.6 * o.R, o.z, m.x, m.y + 1.1 * m.R, m.z); }
  drop() { this.plan = null; this.m.low = 0; this.m.hidden = false; }
  busy() { const p = this.plan; this.m.hidden = false; if (p) { this.plan = null; this.m.low = 0; this.next = this.G.t + this.pause(); } }
  pause() { const w = this.W.seek; return (w[0] + Math.random() * (w[1] - w[0])) * (1.45 - 0.75 * this.b.d.aggr); }
  /** Brain.decide, when it would only eat. pvp: fighting is open. true: goal and mode are set */
  choose(pvp) {
    const b = this.b, m = this.m, G = this.G, t = G.t; if (this.plan && this.follow(pvp)) return true;
    const E = G.events, pz = E && E.prize; if (pz && pz.id !== this.pzN && !(m.hp < 0.5)) { const d = Math.hypot(pz.x - m.x, pz.z - m.z); if (pz.fits(m) && d < 14 * m.speed() + 60 * skR(m.R)) { this.pzN = pz.id; if (Math.random() < this.W.greed * (0.6 + 0.6 * b.d.aggr)) { this.plan = { k: 'prize', pz, id: pz.id, T: t + pz.left }; this.count.prize++; return this.follow(pvp); } } }
    if (!pvp || t < this.next || t < b.tireT || b.heal || m.hp < 0.65 || moveK(m) < 0.6 || G.elapsed < (G.cfg.truce >= 0 ? G.cfg.truce : 0) + 4) return false;
    let o = null, bs = -1e9; for (const q of G.monsters) { if (q === m || !q.alive || q.human || q.leftBehind || q.intro > 0 || q.subm && !m.subm) continue; const k = q.R / m.R, gr = this.grudge(q), full = gr >= this.W.proud; if (k > (full ? this.W.bold : 1.06) && !(q.downed > 0.5)) continue; if (k < 0.12) continue; const d = Math.hypot(q.x - m.x, q.z - m.z) / m.speed(); if (d > (full ? 60 : 32)) continue; /* not across the whole island: it would arrive hungry and small */ const s = 1.4 * gr + 0.8 * (1 - q.hp) - 0.02 * d + (q.isPlayer ? 0.35 : 0) + 0.5 * Math.random() - 0.6 * Math.max(0, k - 1); if (s > bs) { bs = s; o = q; } }
    if (!o) { this.next = t + 9; return false; } const full = this.grudge(o) >= this.W.proud; this.count.seek++; if (full) this.count.revenge++;
    this.plan = { k: 'seek', o, T: t + 45 + 0.6 * Math.hypot(o.x - m.x, o.z - m.z) / m.speed(), full, sneak: Math.random() < this.W.ambush && G.tier === 0, told: false, wait: 0 }; if (full && o.isPlayer) this.say(`${m.name} WANTS REVENGE`, 'It is coming for you');
    return this.follow(pvp);
  }
  say(a, s) { if (this.G.t - this.said < 6) return; this.said = this.G.t; this.G.hud.toast(a, s, 'tier'); }
  follow(pvp) {
    const p = this.plan, b = this.b, m = this.m, G = this.G, t = G.t, R = m.R; if (t > p.T && p.k === 'ambush' && p.wait && p.o.alive) { if (Math.hypot(p.o.x - m.x, p.o.z - m.z) < 9 * R) { this.pounce(p.o); return true; } p.k = 'seek'; p.sneak = false; p.T = t + 30; m.low = 0; m.hidden = false; }   /* tired of waiting: it walks over */ if (t > p.T) { this.drop(); this.next = t + this.pause(); return false; }
    if (p.k === 'prize') { const z = G.events && G.events.prize; if (!z || z.id !== p.id || !z.fits(m)) { this.drop(); return false; } b.mode = 'forage'; b.goal = { x: z.x, z: z.z, kind: 'prize', e: z.e }; b.goalT = 3; return true; }
    const o = p.o; if (!o.alive || o.leftBehind || !pvp || o.R > (p.full ? 1.12 : 1.05) * this.W.bold * R || o.subm && !m.subm) { this.drop(); this.next = t + 0.5 * this.pause(); return false; }
    const dx = o.x - m.x, dz = o.z - m.z, d = Math.hypot(dx, dz) || 1, near = d < 24 * R + 40 * Math.max(skR(R), 0.3);
    if (p.k === 'seek') {
      if (p.sneak && d < 34 * R + 60 && d > 9 * R && this.den(o)) { p.k = 'ambush'; p.T = t + 26; p.wait = 0; this.count.ambush++; }
      else { b.mode = near ? 'fight' : 'forage'; if (near) { this.open(o, false); return true; } b.goal = { x: o.x + o.vx, z: o.z + o.vz, kind: 'seek' }; b.goalT = 3; return true; }
    }
    /* behind the house */
    const s = this.spot, l = Math.hypot(s.x - m.x, s.z - m.z); if (l > 1.1 * R + 1 && !p.wait) { if (d < 5 * R) { this.pounce(o); return true; } b.mode = 'forage'; b.goal = { x: s.x, z: s.z, kind: 'ambush' }; b.goalT = 3; m.hidden = this.covered(o); return true; }
    if (!p.wait) { p.wait = t; p.T = t + 13 + 6 * Math.random(); } m.low = 0.85; m.hidden = this.covered(o); b.mode = 'lurk'; b.goal = { x: m.x, z: m.z, kind: 'lurk' }; b.goalT = 3; m.faceYaw = Math.atan2(dx, dz); if (d < 6.5 * R + o.R || G.t - m.lastHurt < 0.6 || t - p.wait > 4 && !m.hidden && d < 14 * R) { this.pounce(o); return true; }
    if (d > 45 * R + 60) { p.k = 'seek'; p.sneak = Math.random() < 0.5; m.low = 0; } return true;
  }
  /** the fight begins now, whatever the dice of Brain.decide say */
  open(o, jump) { const b = this.b, t = this.G.t; b.mode = 'fight'; b.rival = b.foe = o; b.fightT0 = b.chaseT = t; b.fightEx = 0; b.fightLen = 26 + 10 * Math.random(); b.peaceT = 0; b.goal = { x: o.x, z: o.z, kind: 'fight' }; b.goalT = 2; b.duel.pounce = jump; if (jump) b.duel.seen.set(o, t); this.plan = null; this.m.low = 0; this.m.hidden = false; this.next = t + this.pause(); this.gr.set(o, 0.4 * this.grudge(o)); }
  pounce(o) { const m = this.m, G = this.G; this.count.pounce++; m.roarT = 0.7; G.sfx('roar', m.x, m.z, 0.9, m.R, m); if (o.isPlayer && G.t - this.said > 3) { this.said = G.t; G.hud.toast('AMBUSH!', `${m.name} was waiting for you`, 'swallow'); } this.open(o, true); }
  /** a house beside the other one's way to crouch behind: near its next few seconds, tall enough, the wall between them */
  den(o) {
    const m = this.m, G = this.G, R = m.R; if (G.tier > 0 || !G.city.nearBuildings) return false; const sp = Math.hypot(o.vx, o.vz), lead = sp > 0.3 * o.speed() ? 6 : 0, px = o.x + o.vx * lead, pz = o.z + o.vz * lead; _nb.length = 0; G.city.nearBuildings(px, pz, 13 * R + 10, _nb); let bs = 1e9;
    for (let i = 0; i < Math.min(16, _nb.length); i++) { const q = _nb[(i * 7) % _nb.length]; if (!q || q.count <= 0) continue; const ax = q.cx - o.x, az = q.cz - o.z, al = Math.hypot(ax, az) || 1; const x = q.cx + ax / al * (q.rad * 0.75 + 0.9 * R), z = q.cz + az / al * (q.rad * 0.75 + 0.9 * R), dp = Math.hypot(x - px, z - pz), dm = Math.hypot(x - m.x, z - m.z); if (dp < 4 * R || G.world.heightAt(x, z) < 0.3 || G.city.solidAt && G.city.solidAt(x, G.ents.groundY(x, z) + R, z)) continue; if (!G.city.rayBlocked(o.x, o.y + 1.6 * o.R, o.z, x, G.ents.groundY(x, z) + 1.1 * R, z)) continue; const s = 1.6 * dp + 0.4 * dm; if (s < bs) { bs = s; this.spot.x = x; this.spot.z = z; } }
    _nb.length = 0; return bs < 1e9;
  }
}
const _nb = [];
