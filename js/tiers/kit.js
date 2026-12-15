// Tier toolkit: everything a tier definition (js/tiers/tN_*.js) needs and the engine shares.
//   * per-tier kind registry (kinds are def()'d with { tier: N }; they join KIND_LIST only while their tier is active)
//   * populate context (ctx.add / ctx.rng / ctx.world / ctx.budget ...) + scatterByMass (Katamari size distribution)
//   * canvas helpers for macro textures (no DOM needed to import this file: supply_check.js runs it in node)
import { KINDS, KIND_LIST, buildKind, def, Model } from '../kinds.js';
import { RNG, clamp, lerp, smoothstep, TAU, rToMass } from '../util.js';
import { SEA } from '../world.js';

export { def, Model, KINDS };

// ------------------------------------------------------------------
// kind registry per tier
// ------------------------------------------------------------------
/** kinds registered for tier `id` (tier >= 1), in registration order */
export const kindsOfTier = (id) => Object.values(KINDS).filter((k) => k.tier === id);
/** build the geometry of a tier's kinds (once); safe to call repeatedly; kinds are NOT yet visible to Entities / ai / HUD */
export function ensureTierKinds(id) { for (const k of kindsOfTier(id)) if (!k.geo) buildKind(k); }
/** make exactly tier `id`'s kinds (plus all tier-0 kinds) the active KIND_LIST. Call after the old Entities were disposed and k.batch cleared. */
export function activateTierKinds(id) {
  for (let i = KIND_LIST.length - 1; i >= 0; i--) if (KIND_LIST[i].tier) KIND_LIST.splice(i, 1);
  for (const k of kindsOfTier(id)) { if (!k.geo) buildKind(k); k.id = KIND_LIST.length; KIND_LIST.push(k); }
}

// ------------------------------------------------------------------
// populate context
// ------------------------------------------------------------------
/**
 * Where an entity queued with ctx.add(kind, x, z, opts) stands: opts.y when given, else max(ground, sea level) + kind.yoff.
 * The sea-level floor matters: a monster floats at max(ground, SEA - 0.72 R) and only reaches things whose top is above its mouth, so a static ship / satellite / station
 * that sat on the SEABED of a sea world (heightAt down to -60 m) could never be eaten (and a rival that picked it as a goal froze next to it).
 * Put things deliberately under water (or high above the ground) by passing opts.y. Shared by TierRuntime.commit and tools/supply_check.js.
 */
export const entityY = (world, k, x, z, o) => (o && o.y !== undefined ? o.y : Math.max(world.heightAt(x, z), SEA) + (k.yoff || 0));

/** Effective share of an eaten object's mass that becomes hero mass (monster.gain: 0.4 * early-game bonus). Used by the budget / supply maths. */
export const effGain = (R) => 0.4 * (1 + 1.4 * (1 - smoothstep(1.0, 6.5, R)));
const Mof = (R) => (4 / 3) * Math.PI * R * R * R;

/** Default edible-mass budget of a tier (entity mass units): enough to grow from rStart to rTop with `margin` x slack, given the gain efficiency. */
export function defaultBudget(def, margin = 1.6) {
  let tot = 0, R = def.rStart; const n = 200, dR = (def.rTop - def.rStart) / n;
  for (let i = 0; i < n; i++, R += dR) tot += (Mof(R + dR) - Mof(R)) / effGain(R + dR * 0.5);
  return tot * margin;
}

/**
 * Populate context handed to tierDef.populateGen(game, ctx). Pure data (no GL), so tools/supply_check.js can run any tier in node.
 *   ctx.add(kind, x, z, opts)   queue one entity. opts: { s (scale of the kind's base size), yaw, y (absolute; default ground + kind.yoff), tintI, drift:{...}, area:{...} }
 *   ctx.rng / ctx.world / ctx.def / ctx.budget (mass the tier should provide) / ctx.mass (mass queued so far) / ctx.count
 *   ctx.sLo, ctx.sHi            smallest / largest sensible entity size for this tier (metres, local)
 *   ctx.landPoint(minInland, maxSlope) -> {x,z} | null   random point on land
 *   ctx.seaPoint(minDepth)              -> {x,z} | null   random point in the sea
 *   ctx.free(x, z, r)  / ctx.claim(x, z, r)   coarse occupancy grid for big objects (so towns / dams do not overlap)
 *   ctx.decor(object3d)         attach a non-edible mesh (mountains, homeland...) to the tier's group
 */
export function makeCtx(game, def, world, rng, opts = {}) {
  const ctx = {
    game, def, world, rng, plan: [], decors: [], mass: 0, count: 0, byKind: {}, budget: opts.budget ?? (def.massBudget ? def.massBudget(game) : defaultBudget(def)),
    sLo: 0.07 * def.rStart, sHi: 1.2 * def.rTop, occ: new Map(), OC: 12, maxEdible: 1.25 * def.rTop, progMass: 0, tmpPt: { x: 0, z: 0 },
    add(kind, x, z, o = {}) {
      const k = KINDS[kind]; if (!k) throw new Error('unknown kind ' + kind);
      const s = o.s ?? 1, m = k.mass * s * s * s; this.plan.push({ kind, x, z, o, s, m }); this.mass += m; this.count++; this.byKind[kind] = (this.byKind[kind] || 0) + 1;
      if (k.size * s <= this.maxEdible) this.progMass += m;
      return this;
    },
    decor(obj) { this.decors.push(obj); },
    landPoint(minInland = 6, maxSlope = 0.7) {
      const w = this.world, r = this.rng, E = w.E * 0.97;
      for (let i = 0; i < 40; i++) {
        const x = r.range(-E, E), z = r.range(-E, E); if (w.inlandDist(x, z) < minInland || !w.isLand(x, z)) continue;
        if (maxSlope < 5 && w.slopeAt(x, z) > maxSlope) continue; this.tmpPt.x = x; this.tmpPt.z = z; return this.tmpPt;
      }
      return null;
    },
    seaPoint(minDepth = 3) {
      const w = this.world, r = this.rng, E = w.E * 0.97;
      for (let i = 0; i < 40; i++) { const x = r.range(-E, E), z = r.range(-E, E); if (w.heightAt(x, z) < -minDepth) { this.tmpPt.x = x; this.tmpPt.z = z; return this.tmpPt; } }
      return null;
    },
    occKey(x, z) { return (Math.floor(x / this.OC) + 400) * 1000 + Math.floor(z / this.OC) + 400; },
    free(x, z, r) { if (r < this.OC * 0.4) return true; const rr = Math.ceil(r / this.OC); for (let i = -rr; i <= rr; i++) for (let j = -rr; j <= rr; j++) { const o = this.occ.get(this.occKey(x + i * this.OC, z + j * this.OC)); if (o) for (const c of o) if (Math.hypot(c.x - x, c.z - z) < c.r + r) return false; } return true; },
    claim(x, z, r) { if (r < this.OC * 0.4) return; const rr = Math.ceil(r / this.OC); for (let i = -rr; i <= rr; i++) for (let j = -rr; j <= rr; j++) { const k = this.occKey(x + i * this.OC, z + j * this.OC); let o = this.occ.get(k); if (!o) this.occ.set(k, (o = [])); o.push({ x, z, r }); } },
  };
  return ctx;
}

/** Placement presets for scatterByMass groups: place: 'land' | 'inland' | 'coast' | 'sea' | 'any' | fn(rng, size, ctx) -> {x,z}|null */
function placer(g, ctx) {
  const p = g.place || 'land', w = ctx.world;
  if (typeof p === 'function') return p;
  if (p === 'sea') return (rng, s) => ctx.seaPoint(Math.max(2, s * 0.2));
  if (p === 'any') return (rng) => { const E = w.E * 0.96; ctx.tmpPt.x = rng.range(-E, E); ctx.tmpPt.z = rng.range(-E, E); return ctx.tmpPt; };
  if (p === 'coast') return (rng, s) => { for (let i = 0; i < 30; i++) { const pt = ctx.landPoint(0, 5); if (pt && w.inlandDist(pt.x, pt.z) < 40 + s) return pt; } return null; };
  if (p === 'inland') return (rng, s) => ctx.landPoint(120 + s, g.maxSlope ?? 0.5);
  return (rng, s) => ctx.landPoint(g.minInland ?? 6, g.maxSlope ?? Math.max(0.35, 0.9 - 0.02 * s));
}

/**
 * Katamari size distribution: queue entities until `budget` mass is spent. A generator (yield* it from populateGen).
 *   groups: [{ kind, weight, minSize?, maxSize?, place?, minInland?, maxSlope?, claim?, opts? }]
 *   The GLOBAL size distribution is fixed by the engine (log-spaced bins of ratio ~1.3 between ctx.sLo and ctx.sHi, bin mass ~ s^(3-alpha), alpha = count exponent,
 *   default 1.9: ~8-20 k objects per tier, equal-ish mass per e-fold of size at the top): that is what keeps the supply-vs-ladder invariant (tools/supply_check.js).
 *   The groups only choose WHAT sits in each size bin: in every bin the bin's mass is split over the groups whose [minSize, maxSize] (entity sizes in metres,
 *   default 0.6x..1.7x of kind.size) cover it, proportionally to `weight`. A bin no group covers loses its mass (reported in ctx.gaps) - give the groups overlapping ranges.
 *   Per group the bin counts use ascending carry-over (rounding slack ends in the biggest bin), the object is scaled uniformly: scale = size / kind.size.
 *   place: 'land' | 'inland' | 'coast' | 'sea' | 'any' | fn(rng, size, ctx) -> {x,z}|null ; claim: true reserves ground (radius claimK*size, default 0.5) for big objects (no overlap with other claimed ones).
 *   opts: extra ctx.add opts, or fn(size, rng, pt) -> opts (e.g. drift paths).
 */
export function* scatterByMass(ctx, groups, budget = ctx.budget, o = {}) {
  const rng = ctx.rng, alpha = o.alpha ?? 1.9, pw = 4 - alpha, lo = ctx.sLo, hi = ctx.sHi, nb = Math.max(1, Math.ceil(Math.log(hi / lo) / Math.log(1.3))), ratio = Math.pow(hi / lo, 1 / nb);
  const G = groups.map((g) => { const k = KINDS[g.kind]; if (!k) throw new Error('scatterByMass: unknown kind ' + g.kind); return { g, k, w: g.weight ?? 1, lo: g.minSize ?? k.size * 0.6, hi: g.maxSize ?? k.size * 1.7, place: placer(g, ctx), carry: 0 }; });
  const wts = []; let wsum = 0; for (let b = 0; b < nb; b++) { const a0 = lo * Math.pow(ratio, b), a1 = a0 * ratio; const w = Math.abs(pw) < 1e-6 ? Math.log(a1 / a0) : (Math.pow(a1, pw) - Math.pow(a0, pw)) / pw; wts.push(w); wsum += w; }
  ctx.gaps = ctx.gaps || []; let n = 0;
  for (let b = 0; b < nb; b++) {
    const a0 = lo * Math.pow(ratio, b), a1 = a0 * ratio, sMid = Math.sqrt(a0 * a1), mBin = budget * wts[b] / wsum;
    const el = G.filter((x) => sMid >= x.lo && sMid <= x.hi); if (!el.length) { ctx.gaps.push({ size: sMid, mass: mBin }); continue; }
    const tw = el.reduce((a, x) => a + x.w, 0);
    for (const x of el) {
      const k = x.k, mOne = k.mass * Math.pow(sMid / k.size, 3); let acc = x.carry + mBin * x.w / tw, cnt = Math.floor(acc / mOne);
      if (b === nb - 1 || sMid * ratio > x.hi) cnt = Math.max(cnt, acc > 0.55 * mOne ? Math.round(acc / mOne) : 0);   // last bin of this group: spend the remainder
      acc -= cnt * mOne; x.carry = Math.max(0, acc);
      for (let i = 0; i < cnt; i++) {
        const s = a0 * Math.pow(ratio, rng.next()); let pt = x.place(rng, s, ctx); if (!pt) continue;
        if (x.g.claim) { const rad = s * (x.g.claimK ?? 0.5); if (!ctx.free(pt.x, pt.z, rad)) { pt = x.place(rng, s, ctx); if (!pt || !ctx.free(pt.x, pt.z, rad)) continue; } ctx.claim(pt.x, pt.z, rad); }
        if (s >= 2.4 && ctx.def.keepOut && ctx.def.keepOut(ctx, pt.x, pt.z, s)) continue;   // integration: def.keepOut(ctx,x,z,size) -> true keeps big things (a canopy / dune bigger than the hero) off the start spots
        const ex = typeof x.g.opts === 'function' ? x.g.opts(s, rng, pt) : x.g.opts;
        ctx.add(x.g.kind, pt.x, pt.z, { s: s / k.size, yaw: rng.range(0, TAU), ...ex });
        if ((++n & 63) === 0) yield;
      }
    }
  }
}

/**
 * Supply-vs-ladder table for a populated ctx (also used by tools/supply_check.js): for hero radius R in [rStart, rTop]: mass of entities in [0.045R, 1.25R] ("window"),
 * mass needed to double the hero (M(R)/effGain), and the ratio. Rule of thumb for content: min ratio >= 1.5.
 */
export function supplyTable(plan, def, steps = 14) {
  const rows = [], items = plan.map((p) => [KINDS[p.kind].size * p.s, p.m]).sort((a, b) => a[0] - b[0]);
  const sizes = items.map((x) => x[0]), cum = new Float64Array(items.length + 1); items.forEach((x, i) => (cum[i + 1] = cum[i] + x[1]));
  const upper = (v) => { let a = 0, b = sizes.length; while (a < b) { const m = (a + b) >> 1; if (sizes[m] <= v) a = m + 1; else b = m; } return a; };
  for (let i = 0; i <= steps; i++) {
    const R = def.rStart * Math.pow(def.rTop / def.rStart, i / steps), lo = 0.045 * R, hi = 1.25 * R;
    const a = upper(lo), b = upper(hi), W = cum[b] - cum[a], need = Mof(R) / effGain(R);
    rows.push({ R, lo, hi, n: b - a, W, need, ratio: W / need });
  }
  return rows;
}

// ------------------------------------------------------------------
// canvas helpers (browser only; the functions create canvases lazily)
// ------------------------------------------------------------------
/** ---- PERSISTENT RIVALS ---- the toy island as a coordinate system: to(ox, oz) maps an OLD-world position to the new world, h(x, z) is the toy's surface height (-1e9 off the island),
 *  so a rival that was left behind can stand on it at its true relative size (Monster.toy). o = { K, cx, cz, rot, hg, N, cs, E, vex, base, floorH } */
/** Toy-island surface height for an old-world height h (metres): a plinth `lift` m above the sea with a short beach, so a tiny shrunken homeland stands clear of the water instead of lying in it. */
export function toyY(h, K, vex, lift) { const u = smoothstep(-0.7, 0.3, h); return (h > 0 ? h * K * vex : 0) + lift * u - 0.25 * (1 - u); }
export function makeToy(o) {
  const { K, cx, cz, rot, hg, N, cs, E, vex } = o, c = Math.cos(rot), s = Math.sin(rot), base = o.base || 0, fl = o.floorH ?? -1.4, lift = o.lift || 0;
  const hOld = (ox, oz) => { const fx = (ox + E) / cs, fz = (oz + E) / cs; if (!(fx >= 0 && fz >= 0 && fx <= N - 1 && fz <= N - 1)) return -1e9; const i = Math.min(N - 2, fx | 0), j = Math.min(N - 2, fz | 0), u = fx - i, v = fz - j; return (hg[j * N + i] * (1 - u) + hg[j * N + i + 1] * u) * (1 - v) + (hg[(j + 1) * N + i] * (1 - u) + hg[(j + 1) * N + i + 1] * u) * v; };
  return {
    K, rot, cx, cz,
    to(ox, oz) { const lx = ox * K, lz = oz * K; return { x: cx + lx * c + lz * s, z: cz - lx * s + lz * c }; },
    h(x, z) { const dx = x - cx, dz = z - cz, h = hOld((dx * c - dz * s) / K, (dx * s + dz * c) / K); return h < -0.6 ? -1e9 : (lift ? base + toyY(h, K, vex, lift) : base + Math.max(h, fl) * K * vex); },
  };
}
export const mkCanvas = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; };
/** colour int 0xrrggbb -> 'rgb(r,g,b)' with optional brightness multiplier */
export const cssCol = (hex, m = 1, a = 1) => `rgba(${Math.min(255, ((hex >> 16) & 255) * m) | 0},${Math.min(255, ((hex >> 8) & 255) * m) | 0},${Math.min(255, (hex & 255) * m) | 0},${a})`;
export const rngFrom = (seed) => new RNG(seed >>> 0);
export { RNG, clamp, lerp, smoothstep, TAU, rToMass };
