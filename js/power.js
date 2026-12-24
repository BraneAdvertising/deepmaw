/* THE POWER GRID (round 32): heavy destruction takes the light of whole blocks away.
   Every city block has a feed; about eight blocks hang on one district line. A block whose houses are badly hit flickers and goes dark; when a district has lost too much its line trips and
   the rest of it follows block by block, outwards from the damage, while the districts next to it dip for a moment.
   What goes dark is one small texture (js/nightlight.js reads it): windows, rooms behind the glass, street lamps, signs, the lamp pools on the ground and the merged far houses all look it up by where they
   stand, so a block goes out without a single mesh being built again. Traffic signals ask powerAt(). A few windows keep a weak emergency light.
   Runs in Free Play, Feast and Duel on the city island only; everywhere else powerAt() is 1 and nothing is done. */
import { PITCH } from './city.js';
import { lightPulse } from './locallight.js';

const LOSS = 0.16, GONE = 0.34;           /* a block goes dark when this share of its houses is gone, or when one house in three has come down */
const TRIP = 0.3, KEEP = 0.2;             /* a district trips when this share of its blocks is dark; the last fifth of the city only goes dark block by block, where it is hit */
const FLICK = [0, 0.1, 0.07, 0.75, 0.42, 0.05, 0.5, 0.9, 0.95, 0.35, 1.35, 0.6, 1.9, 0];   /* time, level, time, level ..: two short dips, a last glow, out */
const W = { on: false, tried: null, city: null, list: [], map: new Map(), dist: new Map(), cut: 0, t: 0, seq: 0, live: 0, ver: 0, nd: 0, stats: { blocks: 0, dark: 0, trips: 0 } };
export const GRID = W;
const key = (i, j) => (i + 500) * 1000 + j + 500;

/** which matches have a grid at all */
export const siegeMode = (G) => !!G && !G.attract && !!G.cfg && !G.cfg.story && G.cfg.mode !== 'survival' && (G.tier | 0) === 0;

export function powerOff() { W.on = false; W.snd = undefined; /* a new match starts its clock at 0 */ W.city = W.tried = null; W.list = []; W.map.clear(); W.dist.clear(); W.cut = W.live = 0; W.ver++; W.stats = { blocks: 0, dark: 0, trips: 0 }; }
export function powerSetup(G) {
  powerOff(); const C = G.city; if (!C || C.isTierCity || !C.blocks || !C.buildings || !siegeMode(G)) return false;
  for (const q of C.blocks.values()) { const b = { i: q.i, j: q.j, x: q.cx, z: q.cz, v: 1, st: 0, t: 0, wait: 0, dip: 0, n: 0, n0: 0, c0: 0, d: null, h: [] }; W.list.push(b); W.map.set(key(q.i, q.j), b); }
  if (!W.list.length) return false;
  for (const h of C.buildings) { const b = blockOf(h.cx, h.cz); if (!b) continue; b.h.push(h); b.c0 += h.initialCount; b.n0++; }
  for (const b of W.list) { const k = key(Math.floor((b.i + 1) / 3), Math.floor((b.j + 1) / 3)); let d = W.dist.get(k); if (!d) W.dist.set(k, (d = { k, l: [], x: 0, z: 0, off: false })); d.l.push(b); b.d = d; }
  for (const d of W.dist.values()) { for (const b of d.l) { d.x += b.x / d.l.length; d.z += b.z / d.l.length; } }
  W.city = W.tried = C; W.on = true; W.stats.blocks = W.list.length; W.t = 0.5; W.ver++; return true;
}
function blockOf(x, z) { return W.map.get(key(Math.round(x / PITCH), Math.round(z / PITCH))); }
/** how much power there is at a place on the map: 1 on, 0 dark, in between while it flickers */
export function powerAt(x, z) { if (!W.on) return 1; const b = blockOf(x, z); return b ? b.v : 1; }
/** the block at (x, z) has gone dark for good (its flicker is over) */
export function powerDead(x, z) { if (!W.cut) return false; const b = blockOf(x, z); return !!b && b.st === 2; }

function drop(b, wait) { if (b.st) return false; b.st = 1; b.t = 0; b.wait = wait; W.live++; return true; }
/** a district line fails: its blocks go one after the other, the nearest to (x, z) first */
function trip(d, x, z) {
  if (d.off) return; d.off = true; W.stats.trips++; const l = d.l.filter((b) => !b.st).sort((p, q) => Math.hypot(p.x - x, p.z - z) - Math.hypot(q.x - x, q.z - z)); let t = 0.5;
  for (const b of l) { drop(b, t); t += 0.55 + 0.35 * ((b.i * 7 + b.j * 13) & 3) / 3; }
  for (const o of W.dist.values()) if (o !== d && !o.off && Math.hypot(o.x - d.x, o.z - d.z) < 3.4 * PITCH) for (const b of o.l) if (!b.st) { b.dip = 1.1; W.live++; }
}
/** for the tests and the lab: everything within r of (x, z) fails now */
export function cutPower(x, z, r = 1) { if (!W.on) return 0; let n = 0; const l = W.list.filter((b) => Math.hypot(b.x - x, b.z - z) <= r + PITCH * 0.5).sort((p, q) => Math.hypot(p.x - x, p.z - z) - Math.hypot(q.x - x, q.z - z)); for (const b of l) if (drop(b, 0.4 * n)) n++; return n; }

function look(G) {
  let dark = 0; for (const b of W.list) if (b.st) dark++; const keep = Math.ceil(W.list.length * (1 - KEEP));
  for (const b of W.list) {
    if (b.st) continue; let c = 0, down = 0; for (const h of b.h) { c += h.count; if (h.count <= 0.25 * h.initialCount) down++; }
    if (b.c0 > 0 && (1 - c / b.c0 >= LOSS || down >= Math.max(1, GONE * b.n0))) { drop(b, 0); dark++; }
  }
  for (const d of W.dist.values()) { if (d.off || d.l.length < 3) continue; let n = 0, x = 0, z = 0; for (const b of d.l) if (b.st) { n++; x += b.x; z += b.z; } if (n >= 2 && n >= TRIP * d.l.length && dark + d.l.length - n <= keep) { trip(d, x / n, z / n); dark += d.l.length - n; } }
  W.stats.dark = dark;
}
/* the moment a block fails: a transformer in the street goes with a blue flash and a bang */
function pop(G, b) {
  const P = G.player, night = G.world && G.world.moodKey !== 'day'; W.seq++; const a = (b.i * 5 + b.j * 3) & 3, x = b.x + (a & 1 ? 33 : -33), z = b.z + (a & 2 ? 33 : -33), y = G.ents.groundY(x, z) + 5; if (!P) return; const d = Math.hypot(P.x - x, P.z - z); if (d > 420) return;
  if (G.fx && G.fx.sparks) G.fx.sparks(x, y, z, 2.2, 9, 0x9fd0ff); if (night) lightPulse(x, y, z, 46, 0x8fc4ff, 0.7, 0.5); if (d < 260 && G.t - (W.snd || -9) > 0.9) { W.snd = G.t; G.sfx('brown', x, z, 0.6); }
}
function level(b, soft) {
  if (soft) return Math.max(0, 1 - b.t / 1.9); const F = FLICK; let k = 0; while (k + 2 < F.length && F[k + 2] <= b.t) k += 2; if (k + 2 >= F.length) return 0;
  const u = (b.t - F[k]) / (F[k + 2] - F[k]), a = F[k + 1], c = F[k + 3]; return a + (c - a) * Math.min(1, u * 2.2);
}
/** every step of a match; returns true when the picture of the grid changed */
export function powerTick(G, dt) {
  if (!W.on) return false; if (G.city !== W.city || !siegeMode(G)) { powerOff(); return true; }
  W.t -= dt; if (W.t <= 0) { W.t = 0.5; look(G); }
  if (!W.live) return false; const soft = !!(G.hud && G.hud.feel && G.hud.feel.reduced); let ch = false, live = 0;
  for (const b of W.list) {
    const v0 = b.v;
    if (b.st === 1) { live++; if (b.wait > 0) { b.wait -= dt; if (b.wait <= 0) pop(G, b); } else { if (b.t === 0 && b.wait === 0) pop(G, b); b.t += dt; b.v = level(b, soft); if (b.t >= 1.9) { b.v = 0; b.st = 2; live--; W.cut++; for (const h of b.h) h.dark = true; } } }   /* h.dark: js/destroy.js need not build the house again without its light */
    if (b.dip > 0 && b.st === 0) { b.dip -= dt; b.v = soft ? 1 : b.dip > 0.86 ? 0.45 : b.dip > 0.7 ? 0.9 : b.dip > 0.5 ? 0.55 : Math.min(1, 1 - 0.4 * b.dip); if (b.dip <= 0) { b.dip = 0; b.v = 1; } else live++; }
    if (b.v !== v0) ch = true;
  }
  W.live = live; if (ch) W.ver++; return ch;
}
