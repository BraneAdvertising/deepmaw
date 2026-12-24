// ---- P1:combat ---- COMBAT world rules.
//  1. Knock-overs: a thing that is too big to eat but roughly the monster's size (maxSize < size <= CMB.topBig x maxSize) is shoved, rocks, and tips over
//     when hit hard enough. State lives on the entity: e.top = { ux, uz (fall direction), a (tilt rad), va, s (0 rocking, 1 falling, 3 bounce, 2 lying) }.
//     Entities.write() applies the tilt; lying things are static again, passable, and still edible later (mass untouched).
//  2. The world fights back: a creature / mover / falling object clearly bigger than a monster (size > CMB.hazBig x maxSize) can hurt it. The rule is
//     data driven: the attack comes from the kind's ai (or an optional kind field `haz`: 'pinch' | 'kick' | 'bite' | 'zap' | 'none'), never from a kind name.
//     Every attack has a telegraph (wind-up), a per-attacker cooldown, and the victim gets CMB.envInv seconds of mercy after each hit.
import { smash, fell } from './wreckage.js';   // ---- CITY LIFE ----
import { clamp, damp, dampAngle, skR } from './util.js';
import { CMB, worldList } from './combat_core.js';
import { SEA } from './world.js';
import { knockFlat } from './reactions.js';

const hz01 = (id, n) => { let h = Math.imul((id + n * 7919) | 0, 0x9e3779b1) >>> 0; h ^= h >>> 15; h = Math.imul(h, 0x85ebca6b) >>> 0; return (h >>> 8) / 16777216; };

// ======================================================================================================================
// knock-overs
// ======================================================================================================================
export function canTopple(e, maxS) {
  if (!e.alive || e.abs || e.phys || e.prox || e.cg || e.indoor || e.furn || e.bld || e.chunk || e.fallen || e.wreck) return false;
  const k = e.k; if (k.cat === 'life' || k.ai === 'heli' || k.ai === 'jet' || k.passable || k.noTopple || k.name === 'Rubble') return false;
  if (k._round === undefined) k._round = /ball|boulder|rock|orb|sphere|moon|planet|asteroid|comet|star/i.test(k._dk || k.name || '');   // round things have no 'over' to be knocked
  if (k._round) return false;
  if (e.top && e.top.s >= 1) return false;
  return e.size > maxS && e.size <= CMB.topBig * maxS;
}
// width of the kind's footprint AT THE BASE along its narrow axis (kind units): a tree stands on its trunk, a car on its full width. Cached per kind.
function baseW(k) {
  if (k._wb !== undefined) return k._wb; const w = Math.min(k.dims[0], k.dims[2]), g = k.geo, pos = g && g.attributes && g.attributes.position; if (!pos) return (k._wb = w);
  const a = pos.array, n = pos.count, narrowX = k.dims[0] <= k.dims[2]; let y0 = 1e9, y1 = -1e9; for (let i = 0; i < n; i++) { const y = a[i * 3 + 1]; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  const lim = y0 + 0.18 * (y1 - y0); let lo = 1e9, hi = -1e9; for (let i = 0; i < n; i++) { if (a[i * 3 + 1] > lim) continue; const v = a[i * 3 + (narrowX ? 0 : 2)]; if (v < lo) lo = v; if (v > hi) hi = v; }
  return (k._wb = hi > lo ? clamp(hi - lo, 0.04 * w, w) : w);
}
// how far a thing of overall width w, base width wb, height h tips before it lies: a top-heavy thing (tree) rests on its base edge and its crown, a box lies flat on its side
const restAngle = (w, wb, h) => Math.min(Math.PI / 2, Math.atan2(0.72 * h, Math.max(1e-4, 0.5 * (w - wb))));

// A blast tips scenery about its base just like a shove. A lamp's arm can
// reach the road before its shaft does, depending on which way it falls.
export function propFall(e, dx, dz) {
  const k = e.k, d = Math.hypot(dx, dz), ux = d ? dx / d : 1, uz = d ? dz / d : 0;
  const h = k.dims[1], w = Math.min(k.dims[0], k.dims[2]);
  let wb = baseW(k), max = restAngle(w, wb, h);
  if (k._dk === 'lamp' || k._dk === 'trafficlight') {
    // Project the mesh onto the fall direction once, in local space.
    const yaw = e.yaw + (k.yawOff || 0), c = Math.cos(yaw), s = Math.sin(yaw);
    const x = ux*c - uz*s, z = ux*s + uz*c, p = k.geo.attributes.position.array;
    let foot = 0, slope = 0;
    for (let i = 0; i < p.length; i += 3) {
      if (p[i+1] < .01) foot = Math.max(foot, x*p[i] + z*p[i+2]);
    }
    for (let i = 0; i < p.length; i += 3) {
      if (p[i+1] >= .01) slope = Math.max(slope, (x*p[i] + z*p[i+2] - foot) / p[i+1]);
    }
    wb = 2 * foot;
    max = Math.atan2(1, slope);
  }
  return { ux, uz, a: 0, va: 1.1, max, s: 1, wb, h };
}

// Integrate the tilt only. Combat and scenery have different impact effects.
export function advanceFall(t, scale, dt) {
  const acc = clamp(22 / Math.sqrt(Math.max(1, t.h * scale)), 2.5, 14);
  t.va += acc * Math.max(.25, Math.abs(Math.sin(t.a))) * dt;
  if (t.s === 1 && t.va < .6) t.va = .6;
  t.a = Math.min(t.max, t.a + t.va * dt);
  return t.a >= t.max;
}
/** a monster pushes / rams entity e along (ux, uz) (unit, from the monster to e). pw: strength (about 1 = walking into something of its own weight,
 *  2.5+ = dash / tail whirl); vn: push speed in m/s (how fast the thing slides away). Returns true when the entity took the shove. */
export function shoveEntity(G, e, m, ux, uz, pw, vn) {
  if (!canTopple(e, m.maxSize)) return false;
  const now = G.t, ents = G.ents, k = e.k; let t = e.top;
  if (!t) {
    const list = worldList(G, '_tops'); if (list.length >= CMB.topMax) return false;
    const d0 = k.dims[0], d2 = k.dims[2], h = k.dims[1], w = Math.min(d0, d2);
    const wb = baseW(k); t = e.top = { ux, uz, a: 0, va: 0, max: restAngle(w, wb, h) * (0.97 + 0.03 * hz01(e.id, 2)), s: 0, vx: 0, vz: 0, w, wb, h, tip: w > 2.2 * h ? 9 : clamp(Math.atan2(0.5 * (w + wb), h), 0.1, 0.9), f: 1, fl: false, by: m, cd: 0, sT: -9, rel: false };
    t.fl = k.ai !== 'boat' && e.y > Math.max(ents.groundY(e.x, e.z), ents.world.heightAt(e.x, e.z) < SEA ? SEA : -1e9) + 0.35 * e.size;   // hangs in the air / in space: it only rocks and drifts
    if (e.veh) { ents.traffic.release(e, true); t.rel = true; }
    list.push(e);
  }
  if (now < t.cd) return true; t.cd = now + 0.12; t.by = m;
  if (t.a < 0.06) { // (re)choose the fall direction while it still stands
    let fx = ux, fz = uz, f = 1; const d0 = k.dims[0], d2 = k.dims[2];
    if (Math.max(d0, d2) > 1.35 * Math.min(d0, d2)) { // long footprint (car, bench, ship): it rolls about its long axis
      const yw = e.yaw + (k.yawOff || 0), c = Math.cos(yw), s = Math.sin(yw); let ax = d0 < d2 ? c : s, az = d0 < d2 ? -s : c; const dot = ax * ux + az * uz; if (dot < 0) { ax = -ax; az = -az; }
      fx = ax; fz = az; f = 0.3 + 0.7 * Math.abs(dot);
    }
    t.ux = fx; t.uz = fz; t.f = f;
    if (k.cat === 'vehicle' && pw * f > 3.2 && !t.fl) t.max = Math.PI;   // a hard ram puts a car on its roof
  }
  t.va = Math.min(9, t.va + pw * t.f * 2.6);
  const sl = Math.min(1.2, 0.35 + 0.4 * pw) * vn, sv = t.vx * ux + t.vz * uz; if (sv < sl) { t.vx += ux * (sl - sv); t.vz += uz * (sl - sv); }
  if (pw > 0.6 && now - t.sT > 0.6) { t.sT = now; smash(G, e, pw, ux, uz, m); /* CITY LIFE */ G.sfx(k.cat === 'vehicle' ? 'metal' : 'thud', e.x, e.z, clamp(0.25 + 0.2 * pw, 0.25, 0.9), e.size); G.fx.dust(e.x, e.y + 0.05 * e.size, e.z, clamp(e.size * 0.3, 0.05, 6), 2); }
  return true;
}
/** a flung thing that lands may stay lying down (called from Entities.updatePhys when a static object comes to rest) */
export function landLying(G, e, vx, vz) {
  const k = e.k; if (e.top || e.prox || e.cg || e.bld || e.chunk || k.cat === 'life' || k.name === 'Rubble' || k.passable || k.noTopple || k.dims[1] < 1.5 * Math.min(k.dims[0], k.dims[2]) || hz01(e.id, 5) > 0.7) return;
  const d = Math.hypot(vx, vz); let ux = 1, uz = 0; if (d > 0.01) { ux = vx / d; uz = vz / d; } else { const a = hz01(e.id, 6) * 6.283; ux = Math.cos(a); uz = Math.sin(a); }
  const w = Math.min(k.dims[0], k.dims[2]), wb = baseW(k), ra = restAngle(w, wb, k.dims[1]); e.top = { ux, uz, a: ra, va: 0, max: ra, s: 2, vx: 0, vz: 0, w, wb, h: k.dims[1], tip: 0, f: 1, fl: false, by: null, cd: 0, sT: -9, rel: false }; e.fallen = true;
}
function settle(G, e, t, lying) {
  const ents = G.ents; t.vx = t.vz = 0; t.va = 0;
  if (lying) { t.s = 2; t.a = t.max; if (e.k.cat === 'vehicle') { e.wreck = true; smash(G, e, 1.6, t.ux, t.uz); } else fell(G, e, t.ux, t.uz); /* CITY LIFE */ } else e.top = null;
  if (t.rel && (e.k.ai === 'car' || e.k.ai === 'tank')) ents.traffic.settle(e);
  ents.write(e);
}
function toppleLand(G, e, t) {
  const ents = G.ents, H = t.h * e.s, hw = 0.5 * t.w * e.s, cx = e.x + t.ux * H * 0.5, cz = e.z + t.uz * H * 0.5, big = e.size;
  G.fx.dust(cx, e.y + 0.1 * hw, cz, clamp(H * 0.35, 0.08, 12), 6, 0xb8ae9c); G.fx.dust(e.x + t.ux * H, e.y + 0.1 * hw, e.z + t.uz * H, clamp(H * 0.25, 0.06, 8), 3, 0xb8ae9c);
  G.sfx(e.k.cat === 'vehicle' ? 'metal' : 'topple', cx, cz, clamp(0.45 + big * 0.04, 0.45, 1), big);
  G._topN = (G._topN || 0) + 1;   // how many things have been knocked over this game (stat / tests)
  if (G.fx.thud) G.fx.thud(cx, e.y, cz, big);
  if (G.waterfx && G.waterfx.splash && ents.world.heightAt(cx, cz) < SEA) G.waterfx.splash(cx, cz, big, 1);
  const P = G.player; if (P && P.alive && Math.hypot(P.x - cx, P.z - cz) < H * 3 + 4 * P.R) G.fx.addShake(clamp(0.16 * big / P.R, 0.05, 0.5));
  const ms = G.monsters;
  for (let i = 0; i < ms.length; i++) { // it lands on a small monster
    const o = ms[i]; if (!o.alive || o === t.by || o.intro > 0 || big <= CMB.hazBig * o.maxSize || Math.abs(o.y - e.y) > H) continue;
    const rx = o.x - e.x, rz = o.z - e.z, al = clamp(rx * t.ux + rz * t.uz, 0, H), px = rx - t.ux * al, pz = rz - t.uz * al, dd = Math.hypot(px, pz);
    if (dd < hw + 0.5 * o.R) { const hp = clamp(0.12 + 0.05 * big / o.R, 0.12, 0.4); if (o.hurt(null, hp * 0.2 * o.massTarget, 'crush', dd > 0.001 ? px : -t.uz, dd > 0.001 ? pz : t.ux, hp) > 0) o.stunFor(0.5); }
  }
  let n = 0;
  ents.query(cx, cz, H * 0.5 + 1, (q) => { // ... and on small things: people are knocked flat, loose objects hop away
    if (n >= 6 || q === e || !q.alive || q.abs || q.phys || q.indoor || q.furn || q.prox || q.bld || q.top || q.size > 0.6 * big) return;
    const rx = q.x - e.x, rz = q.z - e.z, al = clamp(rx * t.ux + rz * t.uz, 0, H), px = rx - t.ux * al, pz = rz - t.uz * al, dd = Math.hypot(px, pz); if (dd > hw + q.r) return;
    if (q.ai === 'walker') { knockFlat(ents, q, 1.6 + 1.2 * hz01(q.id, 7)); n++; }
    else if (q.k.cat !== 'life' && q.k.ai === 'static' && q.size > 0.08 * big) { const v = 1.5 * Math.sqrt(Math.max(0.02, big)), sg = dd > 0.001 ? 1 / dd : 0; ents.launch(q, px * sg * v, 1.6 * v, pz * sg * v, 3); n++; }
  });
}
/** per-frame: rocking / falling / sliding things (bounded by CMB.topMax; lying things are not in the list) */
export function tickTopples(G, dt) {
  const list = worldList(G, '_tops'); if (!list.length) return; const ents = G.ents;
  for (let i = list.length - 1; i >= 0; i--) {
    const e = list[i], t = e.top;
    if (!e.alive || e.abs || !t || e.phys || t.s === 2) { list[i] = list[list.length - 1]; list.pop(); continue; }
    const sv = t.vx * t.vx + t.vz * t.vz; let done = 0;
    if (sv > 1e-6) { // slide
      const grounded = !t.fl && e.di < 0, g0 = grounded ? ents.groundY(e.x, e.z) : 0; e.x += t.vx * dt; e.z += t.vz * dt; const kf = Math.exp(-3.5 * dt); t.vx *= kf; t.vz *= kf;
      if (grounded) e.y += ents.groundY(e.x, e.z) - g0; if (e.hk !== null) ents.hashMove(e);
    }
    if (t.s === 0) {
      t.va += (-(t.fl ? 12 : 26) * t.a - (t.fl ? 2.5 : 3.2) * t.va) * dt; t.a += t.va * dt;
      if (t.a < 0) { t.a = 0; t.va = Math.abs(t.va) * 0.35; }
      if (t.a > t.tip && !t.fl) { t.s = 1; e.fallen = true; if (e.di >= 0) ents.undyn(e); }
      else if (t.a < 0.004 && Math.abs(t.va) < 0.06 && sv < 0.0004 * e.size * e.size) done = 1;
    } else if (advanceFall(t, e.s, dt)) {
      if (t.s === 1) { toppleLand(G, e, t); if (t.va > 1.4) { t.va *= -0.22; t.s = 3; } else done = 2; } else done = 2;
    }
    if (done) { settle(G, e, t, done === 2); list[i] = list[list.length - 1]; list.pop(); } else ents.write(e);
  }
}

// ======================================================================================================================
// the world fights back
// ======================================================================================================================
// wind: telegraph seconds; cd: seconds before the same attacker may try again; hp: health removed (0..1, before armour); reach: strike range in attacker sizes;
// rear: wind-up pitch; lunge: forward snap in attacker sizes; share: fraction of individuals that fight (the rest stay harmless); chase: extra range (sizes) from which
// it runs at the monster first, for at most chaseT seconds
const PROF = {
  pinch: { type: 'pinch', wind: 0.45, cd: 2.4, hp: 0.15, reach: 0.75, rear: -0.6, lunge: 0.5, share: 1, chase: 0, chaseT: 0, sfx: 'pinch', col: 0xff8a3a },
  kick: { type: 'kick', wind: 0.42, cd: 2.2, hp: 0.13, reach: 0.42, rear: -0.32, lunge: 0.3, share: 0.4, chase: 0, chaseT: 0, sfx: 'hit', col: 0xffd040 },
  bite: { type: 'bite', wind: 0.5, cd: 3.2, hp: 0.2, reach: 0.85, rear: 0.3, lunge: 0.8, share: 1, chase: 3.5, chaseT: 2.2, sfx: 'chomp', col: 0xff5a3a },
  zap: { type: 'zap', wind: 0.35, cd: 1.8, hp: 0.12, reach: 0.7, rear: 0, lunge: 0, share: 1, chase: 0, chaseT: 0, sfx: 'zap', col: 0x9ad8ff },
};
function profOf(k) {
  if (k._hz !== undefined) return k._hz;
  const h = k.haz, ty = h || (k.ai === 'crab' ? 'pinch' : k.ai === 'walker' ? 'kick' : k.ai === 'animal' ? (k.speed >= 2 ? 'bite' : 'kick') : k.ai === 'jelly' ? 'zap' : (k.ai === 'fish' && k.speed >= 3.5 ? 'bite' : null));
  return (k._hz = (ty && PROF[ty]) || null);
}
export const HAZ = { PROF, profOf };

function startAttack(G, e, m, p, wind) {
  const list = worldList(G, '_hz'); if (list.length >= CMB.hazMax) return;
  e.hzM = m; e.hzP = p; e.hzS = wind ? 1 : 0; e.hzW = wind ? p.wind : p.chaseT; e.hzCd = G.t + p.cd + 0.8 * hz01(e.id, 3 + (G.t | 0)); m.hzN = (m.hzN | 0) + 1; list.push(e);
  if (wind) telegraph(G, e, p);
}
function telegraph(G, e, p) { // the warning the player reads: a ring on the ground + a spark over the attacker (existing emitters only)
  G.fx.ring(e.x, e.y + 0.06 * e.size, e.z, e.size * 0.75, p.col, p.wind + 0.12); G.fx.glow(e.x, e.y + e.size * 1.1, e.z, e.size * 0.4, p.wind + 0.15, p.col, 1.7);
}
function endAttack(G, e) { const m = e.hzM; if (m && m.hzN > 0) m.hzN--; e.hzM = null; e.hzP = null; e.pitch = 0; e.oy = 0; }
/** per-frame: attackers that are chasing / winding up / recovering. The creature's own updater stands still while e.hzM is set (reactions.js). */
export function tickHazards(G, dt) {
  const list = worldList(G, '_hz'); if (!list.length) { const ms = G.monsters; for (let i = 0; i < ms.length; i++) ms[i].hzN = 0; /* a world change drops the list, not this count: two left over and nothing ever attacked it again */ return; } const ents = G.ents;
  for (let i = list.length - 1; i >= 0; i--) {
    const e = list[i], m = e.hzM, p = e.hzP;
    if (!m || !e.alive || e.abs || e.phys || !m.alive || (e.rx && e.rx.trip > 0)) { if (m) endAttack(G, e); list[i] = list[list.length - 1]; list.pop(); continue; }
    const dx = m.x - e.x, dz = m.z - e.z, d = Math.hypot(dx, dz) || 0.01, reach = 0.5 * m.R + p.reach * e.size; let end = false;
    e.yaw = dampAngle(e.yaw, Math.atan2(dx, dz) - (e.k.yawOff || 0) * 0, 14, dt); e.hzW -= dt;
    if (e.hzS === 0) { // run at it
      if (e.size <= CMB.hazBig * m.maxSize || e.hzW <= 0 || m.downed > 0 || d > reach + (p.chase + 2) * e.size) end = true;
      else if (d < reach * 0.9) { e.hzS = 1; e.hzW = p.wind; telegraph(G, e, p); }
      else { const sp = (e.spd || 1) * 1.7, nx = e.x + dx / d * sp * dt, nz = e.z + dz / d * sp * dt, a = e.area; if (e.ai === 'fish') { if (ents.seaOK(nx, nz, 0.3 * e.size)) { e.x = nx; e.z = nz; } } else { e.x = a ? clamp(nx, a.x - a.hx, a.x + a.hx) : nx; e.z = a ? clamp(nz, a.z - a.hz, a.z + a.hz) : nz; e.y = ents.groundY(e.x, e.z); } e.oy = Math.abs(Math.sin(G.t * 16 + e.id)) * 0.06 * e.size; }
    } else if (e.hzS === 1) { // wind-up: rears back, then snaps
      e.pitch = damp(e.pitch, p.rear, 14, dt); e.oy = Math.abs(Math.sin(G.t * 30)) * 0.03 * e.size;
      if (e.hzW <= 0) {
        const lg = Math.max(0, Math.min(p.lunge * e.size, d - 0.5 * m.R - 0.25 * e.size)); if (lg > 0 && e.ai !== 'fish') { e.x += dx / d * lg; e.z += dz / d * lg; }
        const d2 = Math.max(0.01, d - lg), yOk = e.y < m.y + 2.2 * m.R && e.y + e.k.dims[1] * e.s > m.y - 0.3 * m.R;
        e.pitch = -p.rear * 0.8 + 0.25; e.oy = 0; e.hzS = 2; e.hzW = 0.32;
        if (yOk && d2 < reach * 1.12 + 0.05 * e.size && e.size > CMB.hazBig * m.maxSize && !(m.downed > 0)) {
          const got = m.hurt(null, p.hp * 0.2 * m.massTarget, p.type, dx, dz, p.hp);
          if (got > 0) { m.stunFor(0.22); G.sfx(p.sfx, m.x, m.z, 0.85, e.size); G.fx.flash(m.chest.x, m.chest.y, m.chest.z, Math.max(0.6 * m.R, 0.25 * e.size), p.col); }
        } else G.sfx('whoosh', e.x, e.z, 0.3, e.size);
      }
    } else { e.pitch = damp(e.pitch, 0, 8, dt); if (e.hzW <= 0) end = true; }
    if (end) { endAttack(G, e); list[i] = list[list.length - 1]; list.pop(); }
    if (e.hk !== null) ents.hashMove(e); ents.write(e);
  }
}

let sM = null, sG = null, sBs = 0, sSafe = false;
function scan(e) {
  const m = sM, maxS = m.maxSize; if (e.size <= maxS || !e.alive || e.abs || e.chunk || e.indoor || e.furn) return;
  const G = sG, now = G.t, R = m.R, k = e.k, dx = m.x - e.x, dz = m.z - e.z, d = Math.sqrt(dx * dx + dz * dz) || 0.01;
  if (e.phys) { // flung / falling things (debris, a thrown car)
    const p = e.phys, sp = Math.sqrt(p.vx * p.vx + p.vy * p.vy + p.vz * p.vz), sk = Math.max(0.15, skR(R));
    if (sSafe || now < (e.hzCd || 0) || now - (e.lt || 0) < (e.by === m ? 0.9 : 0.35) || sp < 3 * sk || d > 0.5 * R + Math.min(e.r, 0.5 * e.size) || e.y > m.y + 2.2 * R || e.y < m.y - e.size) return;
    const hp = clamp(0.06 + 0.04 * (e.size / R) * Math.min(2, sp / (8 * sk)), 0.06, 0.4); e.hzCd = now + 1;
    if (m.hurt(null, hp * 0.15 * m.massTarget, 'debris', dx, dz, hp) > 0) { m.stunFor(0.3); G.sfx('debris', m.x, m.z, 0.8, e.size); p.vx *= -0.3; p.vz *= -0.3; }
    return;
  }
  const yOk = e.y < m.y + 2.2 * R && e.y + k.dims[1] * e.s > m.y - 0.3 * R, big = e.size > CMB.hazBig * maxS;
  if (k.cat === 'life') {
    if (!yOk) return;
    if (e.ai === 'walker' && e.size <= CMB.topBig * maxS && d < 0.5 * R + 0.3 * e.size && !(e.rx && e.rx.trip > 0)) { // a person about the monster's size is bowled over
      const vn = -((m.vx + m.kx) * dx + (m.vz + m.kz) * dz) / d;
      if (m.dashT > 0 || m.whirlT > 0 || vn > 0.55 * sBs) { knockFlat(G.ents, e, 1.5 + 1.2 * hz01(e.id, 7), -dx / d, -dz / d, 0.3 * e.size); G.sfx('thud', e.x, e.z, 0.5, e.size); G.fx.dust(e.x, e.y + 0.05, e.z, e.size * 0.4, 3); return; }
    }
    if (sSafe || !big || e.hzM || now < (e.hzCd || 0) || m.hzN >= CMB.hazGang || m.envInv > 0 || (e.rx && e.rx.trip > 0)) return;
    const p = profOf(k); if (!p || (p.share < 1 && hz01(e.id, 11) >= p.share)) return;
    const reach = 0.5 * R + p.reach * e.size;
    if (d < reach) startAttack(G, e, m, p, true); else if (p.chase > 0 && d < reach + p.chase * e.size && e.size < 12 * R) startAttack(G, e, m, p, false);
    return;
  }
  if (yOk && k.ai !== 'static' && e.size <= CMB.topBig * maxS && d < 0.5 * R + Math.min(e.r * 0.85, e.size * 0.45)) { // a car / boat / drifting thing about the monster's size is no wall: running into it shoves or rolls it
    const vn = -((m.vx + m.kx) * dx + (m.vz + m.kz) * dz) / d; if (vn > 0.3 * sBs) shoveEntity(G, e, m, -dx / d, -dz / d, (vn / sBs) * Math.sqrt(Math.min(4, m.mass / Math.max(1e-9, e.mass))) * (m.dashT > 0 ? 2.6 : 1) * CMB.shovePw, vn);
  }
  if (sSafe || !big || !yOk || e.di < 0 || e.veh || k.ai === 'tank' || k.ai === 'heli' || k.ai === 'jet') return;
  // movers (boats, ships, anything that drifts): a ram when it runs into the monster at speed
  const dtv = now - (e.hzt === undefined ? -9 : e.hzt);
  if (dtv > 0.02) {
    if (dtv < 0.3 && now >= (e.hzCd || 0) && now >= (m.ramCd || 0) && d < 0.5 * R + Math.min(e.r * 0.85, e.size * 0.45)) {
      const vx = (e.x - e.hzx) / dtv, vz = (e.z - e.hzz) / dtv, vc = (vx * dx + vz * dz) / d - (m.vx * dx + m.vz * dz) / d;
      if (vc > Math.max(0.6 * sBs, 1.2 * skR(R))) { const hp = clamp(0.08 + 0.08 * vc / Math.max(0.01, sBs), 0.08, 0.3); e.hzCd = now + 3; m.ramCd = now + CMB.ramGap; if (m.hurt(null, hp * 0.2 * m.massTarget, 'ram', dx, dz, hp) > 0) { m.stunFor(0.4); G.sfx('thud', m.x, m.z, 0.9, e.size); G.fx.flash(m.chest.x, m.chest.y, m.chest.z, Math.max(0.8 * R, 0.2 * e.size), 0xfff0c0); } }
    }
    e.hzx = e.x; e.hzz = e.z; e.hzt = now;
  }
}
/** called from Monster.update for every monster (hero and rivals alike): 20 Hz scan of the things around it. qr: query radius, bs: the monster's base speed */
export function worldHazards(m, dt, qr, bs) {
  m.hzT += dt; if (m.hzT < 0.05) return; m.hzT = 0;
  const G = m.game; sSafe = m.invuln > 0 || m.downed > 0 || !!(G.cfg && G.cfg.hazards === false);   // safe: nothing attacks, but things are still shoved
  sM = m; sG = G; sBs = bs; G.ents.query(m.x, m.z, qr, scan); sM = null; sG = null;
}
/** hook for the destruction / fx code (not called by the combat stream itself): something heavy came down at (x, z) within `radius` metres.
 *  size: the size of the falling mass in metres. Monsters clearly smaller than it are hurt and thrown outwards. by: the monster that caused it (never hurt). */
export function debrisHit(G, x, z, radius, size, by = null) {
  const ms = G.monsters;
  for (let i = 0; i < ms.length; i++) {
    const o = ms[i]; if (!o.alive || o === by || o.intro > 0 || size <= CMB.hazBig * o.maxSize) continue; const dx = o.x - x, dz = o.z - z, d = Math.hypot(dx, dz); if (d > radius + 0.5 * o.R) continue;
    const hp = clamp(0.1 + 0.04 * size / o.R, 0.1, 0.4); if (o.hurt(null, hp * 0.2 * o.massTarget, 'debris', d > 0.001 ? dx : 1, d > 0.001 ? dz : 0, hp) > 0) { o.stunFor(0.4); G.sfx('debris', o.x, o.z, 0.9, size); }
  }
}
