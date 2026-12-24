// ---- CITY LIFE ---- places with an event of their own. The fairground's big wheel turns, and breaks loose and rolls when something big hits it; a match is on in the stadium, with a crowd that roars, then runs;
// the works at the edge of town feed the blocks round them, and without them the lights go out ring by ring; harbour cranes, chimneys and floodlights fall and crush what they fall on; one office tower is still being built.
// What is added weighs nothing (deco kinds, js/kindsStreet.js), so the food on offer is unchanged. Phones / low: none of it. placeCity() runs while the city is generated, placesTick() once per step.
import { KINDS } from './kinds.js';
import { LO } from './model_fx.js';
import { SEC, CELL, FH } from './building.js';
import { PLAT } from './world.js';
import { RNG, TAU, clamp } from './util.js';

const Y0 = PLAT + 0.2, OWN_LOW = 128, HUB = 25, WR = 21.6;
export const PLACES = { roar: 0, panic: 0, loose: 0, dark: 0, fell: 0 };   /* what has happened in this match (tests) */

/** part of the city's generation (js/streetlife.js dressStreets) */
export function placeCity(C) {
  if (LO) return; const rng = new RNG((C.seed * 4513 + 71) >>> 0);
  for (const s of C.spawns.slice()) if (s.k === 'ferris') C.S('ferrisWheel', s.x, s.z, { y: s.y + HUB, yaw: s.yaw, tintI: 0 });
  const g = (C.supers || []).find((q) => q.kind === 'stadium');
  if (g) {
    const h = g.horiz, p = (u, v) => (h ? [g.mx + u, g.mz + v] : [g.mx + v, g.mz + u]), face = (du, dv) => { const [x, z] = h ? [du, dv] : [dv, du]; return Math.atan2(x, z); };
    /* three steps of seats on the roof of each long stand, looking down at the pitch */
    for (const sd of [-1, 1]) for (let row = 0; row < 3; row++) for (let u = -34; u <= 34; u += 3.4) { if (rng.chance(0.06)) continue; const [x, z] = p(u, sd * (17.6 + row * 2.1)); C.S('fans', x, z, { y: Y0 + 5 * FH + 0.3 + row * 0.75, yaw: face(0, -sd), tintI: rng.int(0, 5) }); }
    for (let i = 0; i < 22; i++) { const [x, z] = p(rng.range(-26, 26), rng.range(-12, 12)); C.S('person0', x, z, { y: Y0, s: 1, mk: 0.001, tintI: i < 11 ? 0 : 1, area: { x, z, hx: h ? 13 : 7, hz: h ? 7 : 13 } }); }
    for (const sd of [-1, 1]) { const [x, z] = p(sd * 44, 0); C.S('scoreboard', x, z, { y: Y0 + 4 * FH + 0.3, yaw: face(-sd, 0), tintI: 0 }); }
    C.match = { x: g.mx, z: g.mz };
  }
  /* the tower that is still being built: upper floors without walls or furniture, a crane on top */
  const c = C.core || { x: 0, z: 0 }, b = C.buildings.filter((q) => (q.style === 'office' || q.style === 'skyscraper') && q.ny >= 11 && q.ny <= 26 && !q.lmTop && !q.crown && Math.min(q.nx, q.nz) >= 5 && !q.pitched).sort((a, q) => Math.hypot(a.cx - c.x, a.cz - c.z) - Math.hypot(q.cx - c.x, q.cz - c.z))[2];
  if (b && b.wx && b.wz) {
    const y0 = Math.floor(b.ny * 0.6 / SEC) * SEC || SEC; b.raw = y0; C.raw = b; if (!b.furn) b.furn = [];
    for (let y = y0; y < b.ny; y++) { b.furn[y] = []; b.furnDone[y] = 1; for (let z = 0; z < b.nz; z++) for (let x = 0; x <= b.nx; x++) { const i = b.wxi(x, y, z), t = b.wx[i]; if (t & 127) { const a = b.has(x - 1, y, z), q = b.has(x, y, z); if (a !== q) b.wx[i] = t & OWN_LOW; } } for (let z = 0; z <= b.nz; z++) for (let x = 0; x < b.nx; x++) { const i = b.wzi(x, y, z), t = b.wz[i]; if (t & 127) { const a = b.has(x, y, z - 1), q = b.has(x, y, z); if (a !== q) b.wz[i] = t & OWN_LOW; } } }
    for (let s = Math.floor(y0 / SEC); s < b.sections; s++) if (!b.full[s]) { b.full[s] = 1; b.nShell--; b.shellDirty = true; }
    b.noFar = true;
    const f = b.foot[b.ny - 1], cx = (f[0] + f[2] - 1) >> 1, cz = (f[1] + f[3] - 1) >> 1; C.S('towercrane', b.x0 + (cx + 0.5) * CELL, b.z0 + (cz + 0.5) * CELL, { y: b.baseY + b.ny * FH + 0.3 + (b.decoTop ? b.decoTop(cx, cz) : 0), bld: b, cell: [cx, b.ny - 1, cz], yaw: rng.range(0, TAU), tintI: 0 });
  }
}

const S = { E: null, wheel: null, legs: null, loose: null, works: [], tall: [], cranes: [], fans: [], roar: 0, panic: 0, t: 0, dark: null };
const list = (n) => { const k = KINDS[n]; return k && k.batch ? k.batch.list : []; };
function find(G) {
  S.E = G.ents; S.wheel = list('ferrisWheel')[0] || null; S.legs = list('ferris')[0] || null; S.loose = null; S.works = []; S.tall = []; S.cranes = list('towercrane').slice(); S.fans = list('fans').slice(); S.roar = S.panic = 0; S.dark = null; S.t = 0;
  for (const n of ['cooltower', 'smokestack']) for (const e of list(n)) S.works.push({ e, x: e.x, z: e.z, out: false }); for (const n of ['gantry', 'smokestack', 'stadiumlight', 'crane']) for (const e of list(n)) S.tall.push({ e, done: false, t: 0 });
  for (const k in PLACES) PLACES[k] = 0;
}
const near = (G, x, z, f) => { let best = null, d0 = 1e9; for (const m of G.monsters) { if (!m.alive || m.intro > 0) continue; const d = Math.hypot(m.x - x, m.z - z) - f * m.R; if (d < d0) { d0 = d; best = m; } } NM.m = best; NM.d = d0; return NM; }, NM = { m: null, d: 0 };

/** once per step (js/wreckage.js) */
export function placesTick(G, dt) {
  if (LO || G.tier || !G.city || G.city.isTierCity) return; if (S.E !== G.ents) find(G); const E = G.ents, fx = G.fx, D = G.destroy;
  /* ---- the wheel ---- */
  const w = S.wheel; if (w && w.alive && !w.abs) {
    const L = S.loose; if (!L) { w.roll += dt * 0.09; E.write(w); const l = S.legs, gone = !l || !l.alive || l.abs || l.fallen; const n = near(G, w.x, w.z, 1.15); if (gone || (n.m && n.m.R >= 3 && n.d < 17)) loosen(G, w, n.m); }
    else roll(G, w, L, dt);
  } else if (S.loose) S.loose = null;
  S.cranes.forEach((e, i) => { if (e.alive) { e.yaw += dt * 0.05 * (i & 1 ? -1 : 1) * Math.sin(G.t * 0.11 + 1); E.write(e); } });
  /* ---- the match ---- */
  if (S.fans.length) match(G, dt);
  /* ---- the works ---- */
  for (const q of S.works) if (!q.out && (!q.e.alive || q.e.abs || q.e.fallen)) { q.out = true; if (!S.dark) { S.dark = { x: q.x, z: q.z, r: 30, t: 0 }; PLACES.dark++; D.sfx('explode', q.x, q.z, 0.8, 5); } }
  const K = S.dark; if (K && K.r < 330) { K.t -= dt; K.r += dt * 75; if (K.t <= 0) { K.t = 0.24; D.blackout(K.x, K.z, K.r); for (let i = 0; i < 3; i++) { const a = Math.random() * TAU, x = K.x + Math.cos(a) * K.r * Math.random(), z = K.z + Math.sin(a) * K.r * Math.random(), y = E.groundY(x, z) + 6; fx.sparks(x, y, z, 1.4, 9, 0xbfe6ff); fx.flash(x, y, z, 2.6, 0xcfe8ff); } D.sfx('zap', K.x + (Math.random() - 0.5) * K.r, K.z + (Math.random() - 0.5) * K.r, 0.7, 2); } }
  /* ---- tall things that have come down ---- */
  for (const q of S.tall) if (!q.done && q.e.fallen) { if (!q.t) for (const o of D.topples) if (o.e === q.e) { /* so tall a thing falls along one of its own axes: tilted about two at once it would twist */ const a = q.e.yaw + (q.e.k.yawOff || 0), c = Math.cos(a), s = Math.sin(a), fz = o.dx * s + o.dz * c, rx = o.dx * c - o.dz * s; if (Math.abs(fz) > Math.abs(rx)) { const g = Math.sign(fz) || 1; o.dx = s * g; o.dz = c * g; } else { const g = Math.sign(rx) || 1; o.dx = c * g; o.dz = -s * g; } } q.t += dt; if (!q.e.alive || q.e.abs) { q.done = true; continue; } if (q.t < 1.4) continue; q.done = true; PLACES.fell++; const e = q.e, h = e.k.dims ? e.k.dims[1] * e.s : e.size, a = e.yaw + (e.k.yawOff || 0), cp = Math.cos(a), sp = Math.sin(a), fz = Math.sin(e.pitch), rx = -Math.sin(e.roll), ux = rx * cp + fz * sp, uz = -rx * sp + fz * cp, l = Math.hypot(ux, uz) || 1;
    for (let i = 1; i <= 3; i++) { const d = h * i * 0.32, x = e.x + ux / l * d, z = e.z + uz / l * d; D.chunkImpact(x, E.groundY(x, z) + 2, z, 2.6, null, 4); fx.sparks(x, E.groundY(x, z) + 1, z, 1.6, 8, 0xffd080); } fx.addShake(0.35); D.sfx('impact', e.x, e.z, 0.9, 4); }
}
function loosen(G, w, m) {
  /* it rolls in its own plane, away from who did it */
  const ax = Math.cos(w.yaw), az = -Math.sin(w.yaw), s = m && (w.x - m.x) * ax + (w.z - m.z) * az < 0 ? -1 : 1; S.loose = { v: 2, s, ax: ax * s, az: az * s, by: m, y: w.y, hit: 0, fall: 0, t: 0, gone: false }; PLACES.loose++;
  G.fx.sparks(w.x, w.y, w.z, 3, 22, 0xffd080); G.fx.dust(w.x, w.y, w.z, 4, 5, 0xb4aa98); G.destroy.sfx('groan', w.x, w.z, 1, 5); G.fx.addShake(0.25);
}
function roll(G, w, L, dt) {
  const E = G.ents, D = G.destroy, fx = G.fx; if (L.gone) return; L.t += dt; const gy = E.groundY(w.x, w.z), y1 = gy + WR;
  if (L.fall > 0) {   /* it has run out: it lies down on its side */
    L.fall += dt; const u = Math.min(1, L.fall / 1.7); w.pitch = L.p0 + 1.5 * u * u * L.side; w.y = gy + WR * Math.cos(1.5 * u * u) + 1.6; E.write(w);
    if (u >= 1) { L.gone = true; for (let i = 0; i < 4; i++) { const a = i * 1.57 + 0.4; D.chunkImpact(w.x + Math.cos(a) * 12, gy + 2, w.z + Math.sin(a) * 12, 4.5, L.by, 4); } fx.dust(w.x, gy + 1, w.z, 14, 8, 0xb4aa98, 0.4); fx.addShake(0.5); D.sfx('impact', w.x, w.z, 1, 5); D.sfx('debris', w.x, w.z, 0.9, 4); } return;
  }
  L.y += (y1 - L.y) * Math.min(1, dt * 3.4); const down = E.groundY(w.x + L.ax * 6, w.z + L.az * 6) - gy; L.v = clamp(L.v + dt * (L.t < 3 ? 6 : -0.5) - down * dt * 5, 0, 17); const st = L.v * dt; w.x += L.ax * st; w.z += L.az * st; w.y = L.y; w.roll -= L.s * st / WR; E.write(w); if (w.hk !== null) E.hashMove(w);
  L.hit -= dt; if (L.hit <= 0) { L.hit = 0.16; const x = w.x + L.ax * 5, z = w.z + L.az * 5; D._cr = { x, z, r: 4.2, by: L.by }; E.query(x, z, 4.2, D._qCr); fx.dust(w.x, gy + 0.5, w.z, 2.4, 2, 0xa8a090);
    for (const f of [0.35, 0.8]) { const X = w.x + L.ax * WR * Math.sin(f * 1.4), Y = w.y - WR * Math.cos(f * 1.4) + 1, Z = w.z + L.az * WR * Math.sin(f * 1.4); if (G.city.solidAt(X, Y, Z)) { D.breakSphere(X, Y, Z, 5.2, L.by, 0.3, 70); L.v *= 0.66; fx.sparks(X, Y, Z, 2.4, 14, 0xffd080); fx.addShake(0.3); D.sfx('crumble', X, Z, 0.9, 4); break; } } }
  if ((L.t > 3 && L.v < 2.2) || L.t > 26 || E.world.heightAt(w.x, w.z) < -1) { L.fall = 0.01; L.side = Math.random() < 0.5 ? -1 : 1; L.p0 = w.pitch; }
}
function match(G, dt) {
  const M = G.city.match, F = S.fans, fx = G.fx; if (!M) return; S.t -= dt; if (S.t > 0) return; S.t = 0.09; const n = near(G, M.x, M.z, 1), m = n.m; if (!m) return; const P = G.player, seen = P && Math.hypot(P.x - M.x, P.z - M.z) < 420;
  const big = m.R >= 1.6; if (big && n.d < 130 && !S.roar) { S.roar = 9; PLACES.roar++; G.sfx('ooh', M.x, M.z, 1, 1); G.sfx('gasp', M.x, M.z, 1, 1); }
  if (S.roar > 0) { S.roar = Math.max(0.01, S.roar - 0.09); if (seen && S.roar > 0.02) for (let i = 0; i < 2; i++) { const e = F[(Math.random() * F.length) | 0]; if (e && e.alive) fx.glow(e.x + (Math.random() - 0.5) * 2.4, e.y + 1.2, e.z + (Math.random() - 0.5) * 2.4, 0.5, 0.09, 0xffffff, 3); } }   /* telephones flash */
  if (big && n.d < 62 && S.panic < 1) { S.panic = 1; PLACES.panic++; G.sfx('scream', M.x, M.z, 1, 1); }
  if (S.panic && F.length) { const e = F.splice((Math.random() * F.length) | 0, 1)[0]; if (e && e.alive && !e.abs) { if (seen) fx.burstDebris(e.x, e.y + 0.8, e.z, 0.16, 5, SCARF, 3); G.ents.remove(e); } if (F.length % 25 === 0) G.sfx('scream', M.x, M.z, 0.8, 1); }   /* row after row empties, scarves and papers stay in the air */
}
const SCARF = [0xb83a30, 0xf0ece0, 0x2f5f9a, 0xe0b030];
