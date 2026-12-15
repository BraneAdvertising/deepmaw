// Placers shared by T1 COUNTRY and T2 CONTINENT: fn(rng, size, ctx) -> {x, z, ...} | null. They return ctx.tmpPt (reused; scatterByMass reads it immediately). pt.site / pt.pts / pt.yaw
// carry extra data to the opts() callbacks of the groups. No allocations in the returned closures except where noted (placement is a one-off generator, not a per-frame path).
import { TAU, clamp } from './kit.js';
import { networkPoint } from './t12_map.js';

const TYPE_W = { metro: 4, capital: 4, city: 3, town: 2.2, village: 1.2, harbour: 1.4, power: 0.8, airport: 0.6 };
export const dryLand = (w, x, z) => w.isLand(x, z) && w.waterDist(x, z) > 1.5;

/** random point around a settlement (weighted by type and area), within `spread` x the site radius; falls back to the open countryside (o.forest(x,z) keeps the fallback out of woods) */
export function aroundSites(ctx, types, spread, pFree = 0.3, hMax = 24, o = {}) {
  const w = ctx.world, rng = ctx.rng, list = [], cum = [], fo = o.forest; let tot = 0;
  for (const t of types) for (const s of w.sites[t] || []) { tot += (TYPE_W[t] || 1) * s.r; list.push(s); cum.push(tot); }
  return () => {
    if (list.length && rng.next() >= pFree) {
      for (let k = 0; k < 10; k++) {
        let a = 0, b = list.length - 1; const q = rng.next() * tot; while (a < b) { const m = (a + b) >> 1; if (cum[m] < q) a = m + 1; else b = m; }
        const s = list[a], t = rng.next() * TAU, d = s.r * (0.3 + spread * Math.sqrt(rng.next())), x = s.x + Math.cos(t) * d, z = s.z + Math.sin(t) * d;
        if (!dryLand(w, x, z) || w.heightAt(x, z) > hMax) continue; ctx.tmpPt.x = x; ctx.tmpPt.z = z; ctx.tmpPt.site = s; return ctx.tmpPt;
      }
    }
    for (let k = 0; k < 20; k++) { const p = ctx.landPoint(10, 0.3); if (p && w.heightAt(p.x, p.z) < hMax && (!fo || fo(p.x, p.z) < 0.25) && w.waterDist(p.x, p.z) > 2) { p.site = null; return p; } }
    return null;
  };
}
/** one object per site of `type`, in a shuffled cycle (null once the sites are used up: the weights are fitted so that this matches) */
export function atSites(ctx, type) {
  const w = ctx.world, rng = ctx.rng, list = (type instanceof Array ? type.flatMap((t) => w.sites[t] || []) : (w.sites[type] || [])).slice(); for (let i = list.length - 1; i > 0; i--) { const j = Math.floor(rng.next() * (i + 1)); [list[i], list[j]] = [list[j], list[i]]; }
  let n = 0;
  return () => { if (n >= list.length) return null; const s = list[n++]; ctx.tmpPt.x = s.x; ctx.tmpPt.z = s.z; ctx.tmpPt.site = s; return ctx.tmpPt; };
}
/** like atSites but cycles forever (several objects per site: jets over a base) */
export function cycleSites(ctx, type) { const list = type instanceof Array ? type.flatMap((t) => ctx.world.sites[t] || []) : (ctx.world.sites[type] || []); let n = 0; return () => { if (!list.length) return null; const s = list[n++ % list.length]; ctx.tmpPt.x = s.x; ctx.tmpPt.z = s.z; ctx.tmpPt.site = s; return ctx.tmpPt; }; }
/** point on a road / rail list, weighted by length (minCls: only roads of that class or better) */
export const onNetwork = (ctx, list, total, minCls = 0) => () => { for (let k = 0; k < 6; k++) { const p = networkPoint(list, total, ctx.rng, ctx.tmpPt); if (!p) return null; if (p.cls >= minCls) return p; } return null; };
/** points of the road network within `rad` m of a site of `type` (convoys around the base); falls back to any road */
export function roadsNear(ctx, type, rad) {
  const w = ctx.world, pts = []; for (const s of w.sites[type] || []) for (const r of w.roads) for (const p of r.pts) if (Math.hypot(p.x - s.x, p.z - s.z) < rad) pts.push([p, r]);
  const all = onNetwork(ctx, w.roads, w.roadLen || 0, 2);
  return () => { if (!pts.length) return all(); const [p, r] = pts[Math.floor(ctx.rng.next() * pts.length)]; if (!r.rev) r.rev = r.pts.slice().reverse(); ctx.tmpPt.x = p.x; ctx.tmpPt.z = p.z; ctx.tmpPt.pts = ctx.rng.next() < 0.5 ? r.pts : r.rev; ctx.tmpPt.cls = r.cls; return ctx.tmpPt; };
}
/** sea near the coast: offshore distance in [d0, d1] metres, water deeper than minDepth */
export const seaNear = (ctx, d0, d1, minDepth = 2) => () => {
  const w = ctx.world, rng = ctx.rng;
  for (let k = 0; k < 30; k++) { const a = rng.range(0, TAU), r = w.coastR(a) + rng.range(d0, d1), x = Math.cos(a) * r, z = Math.sin(a) * r; if (Math.hypot(x, z) < w.limit * 0.97 && w.heightAt(x, z) < -minDepth) { ctx.tmpPt.x = x; ctx.tmpPt.z = z; ctx.tmpPt.site = null; return ctx.tmpPt; } }
  return null;
};
/** a point on the shipping ring (or one of its spurs) with the path to follow: { x, z, pts } */
export const onLanes = (ctx, spurFrac = 0.25) => () => {
  const L = ctx.world.lanes; if (!L) return null; const rng = ctx.rng;
  if (L.spurs.length && rng.next() < spurFrac) { const sp = L.spurs[Math.floor(rng.next() * L.spurs.length)], p = sp.pts[Math.floor(rng.next() * sp.pts.length)]; ctx.tmpPt.x = p.x; ctx.tmpPt.z = p.z; ctx.tmpPt.pts = sp.pts; ctx.tmpPt.site = null; return ctx.tmpPt; }
  const rev = rng.next() < 0.5, pts = rev ? L.ringRev : L.ring, p = pts[Math.floor(rng.next() * pts.length)]; ctx.tmpPt.x = p.x; ctx.tmpPt.z = p.z; ctx.tmpPt.pts = pts; ctx.tmpPt.site = null; return ctx.tmpPt;
};
/** a point on an air route (both directions are in the path) */
export const onAirways = (ctx) => () => {
  const A = ctx.world.airways; if (!A || !A.length) return null; const rng = ctx.rng; let t = rng.next() * ctx.world.airLen, r = A[0]; for (const q of A) { if ((t -= q.len) <= 0) { r = q; break; } }
  const p = r.pts[Math.floor(rng.next() * r.pts.length)]; ctx.tmpPt.x = p.x; ctx.tmpPt.z = p.z; ctx.tmpPt.pts = r.pts; ctx.tmpPt.site = null; return ctx.tmpPt;
};
/** land point accepted by `ok(x, z)` (tries 60); p.site = null */
export const landWhere = (ctx, ok, inl = 10, sl = 0.4, tries = 60) => () => { for (let k = 0; k < tries; k++) { const p = ctx.landPoint(inl, sl); if (p && ok(p.x, p.z)) { p.site = null; return p; } } return null; };
