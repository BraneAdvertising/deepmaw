// ---- CITY LIFE ---- what a blow does to the things of a street, up close. smash() is called by whoever shoves, throws, rams or drops something (combat_world.js, destroy.js, trafficReact.js, entities.js):
//   vehicles   buckle in three steps (Entities.hurtLook, drawn by the entity shader), lose glass, then a door, a bumper, hub caps, which stay in the road; the alarm goes, steam and oil come, some burn
//   poles      bend before they fall, lamps go out with a shower of sparks
//   trees      shed leaves and leave a carpet of them
// The loose parts are ordinary entities that weigh nothing; the oldest go when there are too many. Nothing here allocates per frame, and nothing runs while nothing is broken.
import { tornTick } from './torn.js'; import { placesTick } from './places.js';
import { KINDS } from './kinds.js';
import { LO } from './model_fx.js';
import { DECAL } from './envfx.js';

const POLE = { lamp: 1, trafficlight: 1, powerpole: 1, antenna: 0.5, roadsign: 1, meter: 1 }, LEAFY = { tree: 1, treeS: 0.7, pine: 1, palm: 0.6, oak: 1.4, bigtree: 2, bush: 0.4, planter: 0.4 };
const LEAFC = { pine: [0x2f4634, 0x3a5a40, 0x26382c], d: [0x55703a, 0x6a7d42, 0x465f30, 0x7f8a48] }, PARTS = 64;
const key = (k) => { if (k._dk === undefined) for (const n in KINDS) if (KINDS[n] === k) { k._dk = n; break; } return k._dk; };
const near = (G, x, z, r) => { const P = G.player; return !P || Math.hypot(P.x - x, P.z - z) < r; };

/** a loose part thrown from (x, y, z); it lands and stays */
function part(G, name, x, y, z, vx, vy, vz, tint, s = 1) {
  const S = G._wreckS, E = G.ents; if (LO || !KINDS[name]) return; while (S.parts.length >= PARTS) { const o = S.parts.shift(); if (o.alive && !o.abs) E.remove(o); }
  const e = E.add(name, x, y, z, { yaw: Math.random() * 6.28, s, tintI: 0 }); if (!e) return; if (tint != null) { e.tint = tint; E.recolor(e); } S.parts.push(e); E.launch(e, vx, vy, vz, 4 + Math.random() * 5);
}
const state = (G) => { let S = G._wreckS; if (!S || S.E !== G.ents) S = G._wreckS = { E: G.ents, parts: [], hot: [], n: { car: 0, pole: 0, tree: 0, parts: 0 } }; return S; };

/** pw about 1: walking into something of one's own weight; 2.5 and up: a ram, a fall, a blast. (dx, dz): the way it is pushed. by: the monster */
export function smash(G, e, pw, dx = 0, dz = 0, by = null) {
  if (!G || !G.ents || !e || !e.alive || e.abs || e.indoor || G.tier) return; const S = state(G), k = e.k, n = key(k), fx = G.fx, E = G.ents, show = near(G, e.x, e.z, 160);
  if (k.cat === 'vehicle' || n === 'jeep') {
    if (k.size > 12 || k.ai === 'boat') return; const lv = pw > 2.3 ? 3 : pw > 1.1 ? 2 : pw > 0.35 ? 1 : 0, old = e.dent | 0; if (lv <= old) return; E.hurtLook(e, lv); S.n.car++; if (!show) return;
    const h = k.dims[1] * e.s, sz = Math.min(3, k.dims[1] * 0.9), y = e.y + h * 0.7; fx.glassShards(e.x, y, e.z, 5 + lv * 4, 0.16 * sz, dx * 3, dz * 3); fx.sparks(e.x, e.y + 0.4, e.z, 0.8, 4 + lv * 2); G.sfx('metal', e.x, e.z, 0.35 + 0.18 * lv, 1.4);
    if (old < 1 && !e.veh && n !== 'bike') { S.hot.push({ e, t: 7 + 5 * Math.random(), a: Math.random() < 0.6 ? 1 : 0, s: 0, b: 0 }); }
    if (lv >= 2 && old < 2) { const c = Math.cos(e.yaw), s = Math.sin(e.yaw), big = k.dims[0] > 5 || k.dims[2] > 5; part(G, 'bumper', e.x + s * 2, e.y + 0.5, e.z + c * 2, dx * 3 + s * 2.4, 3, dz * 3 + c * 2.4, null); for (let i = 0; i < 2; i++) part(G, 'hubcap', e.x + c * (i ? 1 : -1), e.y + 0.4, e.z - s * (i ? 1 : -1), dx * 4 + (i ? c : -c) * 3, 2 + Math.random() * 2, dz * 4 - (i ? s : -s) * 3, null); S.n.parts += 3; if (G.fx.decal && !big) G.fx.decal(DECAL.scorch, e.x - s * 1.2, e.z - c * 1.2, 1.5, G.destroy._gf || ((a, b) => E.groundY(a, b)), Math.random() * 6, 0.5, 160); }
    if (lv >= 3 && old < 3) { const c = Math.cos(e.yaw), s = Math.sin(e.yaw), q = Math.random() < 0.5 ? 1 : -1; part(G, 'cardoor', e.x + c * q, e.y + 0.9, e.z - s * q, dx * 3 + c * q * 3.5, 3.6, dz * 3 - s * q * 3.5, e.tint); part(G, 'bonnet', e.x + s * 1.3, e.y + 1.1, e.z + c * 1.3, dx * 2 + s * 2, 5, dz * 2 + c * 2, e.tint); S.n.parts += 2;
      if (Math.random() < 0.16 && G.destroy && G.destroy.ignite && !e.veh) G.destroy.ignite(e.x + s, e.y + 0.7, e.z + c, 1.1, 10, by); }
    return;
  }
  if (POLE[n]) { const lv = Math.min(7, 3 + Math.ceil(Math.min(4, pw * 1.6))); if (lv <= (e.dent | 0)) return; const first = !e.dent; E.hurtLook(e, lv); S.n.pole++; if (first && show && (n === 'lamp' || n === 'trafficlight' || n === 'powerpole')) { fx.sparks(e.x, e.y + k.dims[1] * 0.9, e.z, 0.9, 12, 0xffe0a0); G.sfx('metal', e.x, e.z, 0.4, 1.2); if (n === 'lamp') fx.glassShards(e.x, e.y + 6.6, e.z, 4, 0.12, dx, dz); } return; }
  const L = LEAFY[n]; if (L && show && G.t - (e.lfT || -9) > 0.5) { e.lfT = G.t; S.n.tree++; const h = k.dims[1] * e.s; fx.burstDebris(e.x + dx * h * 0.1, e.y + h * 0.66, e.z + dz * h * 0.1, 0.16 * L + 0.1, Math.min(16, 5 + pw * 5) | 0, LEAFC[n] || LEAFC.d, 2.4); }
}
/** something that stood lies now (combat_world.js settle) */
export function fell(G, e, ux, uz) {
  if (!G || LO || G.tier || e.indoor) return; const n = key(e.k), h = e.k.dims[1] * e.s, x = e.x + ux * h * 0.65, z = e.z + uz * h * 0.65; if (!near(G, e.x, e.z, 160)) return; const S = state(G);
  if (LEAFY[n] && h > 1.6) { G.fx.burstDebris(x, e.y + 0.6, z, 0.2, 14, LEAFC[n] || LEAFC.d, 3.2); G.fx.dust(x, e.y + 0.2, z, Math.min(3, h * 0.3), 4, 0x8a8468); for (let i = 0; i < 2; i++) part(G, 'leafpile', x + (Math.random() - 0.5) * h * 0.4, e.y + 0.3, z + (Math.random() - 0.5) * h * 0.4, 0, 0.5, 0, null, 1.1); S.n.tree++; }
  else if (POLE[n]) { smash(G, e, 1.6, ux, uz); G.fx.glassShards(x, e.y + 0.3, z, 6, 0.14, ux * 2, uz * 2); G.fx.sparks(x, e.y + 0.3, z, 1.1, 14, 0xffe0a0); }
}
/** once per step: alarms, steam and drips of the cars that were hit */
export function wreckTick(G, dt) {
  tornTick(G, dt); placesTick(G, dt);
  const S = G._wreckS; if (!S || S.E !== G.ents || !S.hot.length) return; for (let i = S.hot.length - 1; i >= 0; i--) { const q = S.hot[i], e = q.e; q.t -= dt; if (q.t <= 0 || !e.alive || e.abs || S.hot.length > 14) { S.hot[i] = S.hot[S.hot.length - 1]; S.hot.pop(); continue; }
    if (e.phys) continue; const s = Math.sin(e.yaw), c = Math.cos(e.yaw), L = (e.k.yawOff !== undefined ? e.k.dims[0] : e.k.dims[2]) * 0.5; q.b -= dt; q.s -= dt;
    if (q.a) { if (q.a === 1) { q.a = 2; G.sfx('carAlarm', e.x, e.z, 1, 1); } if (q.b <= 0) { q.b = 0.62; for (const f of [1, -1]) for (const w of [1, -1]) G.fx.glow(e.x + s * L * f + c * 0.7 * w, e.y + 0.72, e.z + c * L * f - s * 0.7 * w, 0.75, 0.3, 0xffa030, 1.3); } }
    if (e.dent >= 2 && q.s <= 0) { q.s = 0.13; G.fx.smoke(e.x + s * L * 0.7, e.y + 0.95, e.z + c * L * 0.7, 0.55, 1, 0xd4d6d6); } }
}
