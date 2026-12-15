// Quick tier factory used by the placeholder tiers (T2..T5) and available to content builders for prototypes:
//   simpleTier(base, specs)  ->  a full tierDef: registers one kind per spec (shape library below) and builds populateGen from scatterByMass.
// A spec: { key, label, cat, shape, size, colors:[hex..], weight, minSize?, maxSize?, place?, massMul?, glow?, tint?, ai?, speed?, drift?:(size, rng, pt, ctx)=>drift, claim?, maxSlope? }
// Real content should replace these with dedicated models (see t1_country.js, the worked example).
import { def, scatterByMass, TAU, clamp, KINDS, defaultBudget } from './kit.js';

// shapes: (model, S = size in metres, c = colours) -> geometry roughly S big, standing on y = 0, centred on x/z = 0
const hash = (i) => { const x = Math.sin(i * 127.1 + 311.7) * 43758.5453; return x - Math.floor(x); };
export const SHAPES = {
  town(m, S, c) { m.box(S, S * 0.04, S, 0, S * 0.02, 0, c[3] ?? 0x7a7a72); for (let i = 0; i < 9; i++) { const a = (i % 3 - 1) * S * 0.3, b = (Math.floor(i / 3) - 1) * S * 0.3, h = S * (0.1 + hash(i) * 0.22); m.box(S * 0.22, h, S * 0.22, a, S * 0.04 + h / 2, b, c[i % 3]); m.box(S * 0.24, S * 0.02, S * 0.24, a, S * 0.04 + h, b, c[3] ?? 0x8a4a3a); } },
  skyline(m, S, c) { m.box(S, S * 0.03, S, 0, S * 0.015, 0, 0x55585f); for (let i = 0; i < 12; i++) { const a = (i % 4 - 1.5) * S * 0.24, b = (Math.floor(i / 4) - 1) * S * 0.3, h = S * (0.25 + hash(i + 3) * 0.75); m.box(S * 0.17, h, S * 0.17, a, S * 0.03 + h / 2, b, c[i % 3]); m.box(S * 0.12, S * 0.02, S * 0.12, a, S * 0.03 + h, b, c[3] ?? 0xffe9a0); } },
  peak(m, S, c) { m.cone(S * 0.62, S, 0, S * 0.5, 0, c[0], 7); m.cone(S * 0.22, S * 0.36, 0, S * 0.84, 0, c[1] ?? 0xf2f6fa, 7); m.cone(S * 0.38, S * 0.6, S * 0.4, S * 0.3, S * 0.18, c[2] ?? c[0], 6); },
  forest(m, S, c) { m.cyl(S * 0.5, S * 0.52, S * 0.03, 0, S * 0.015, 0, c[2] ?? 0x3a6a30, 8); for (let i = 0; i < 9; i++) { const a = hash(i) * TAU, r = S * 0.34 * Math.sqrt(hash(i + 9)); const h = S * (0.28 + hash(i + 5) * 0.3); m.cone(S * 0.11, h, Math.cos(a) * r, S * 0.03 + h / 2, Math.sin(a) * r, c[i % 2], 6); } },
  blob(m, S, c) { m.sph(S * 0.5, 0, S * 0.5, 0, c[0], {}, 10); m.sph(S * 0.3, S * 0.18, S * 0.7, S * 0.1, c[1] ?? c[0], {}, 8); },
  planet(m, S, c, o = {}) { m.sph(S * 0.5, 0, S * 0.5, 0, c[0], {}, 12); m.sph(S * 0.5, 0, S * 0.5 + S * 0.02, 0, c[1] ?? c[0], { sy: 0.55, sx: 1.01, sz: 1.01 }, 12); if (o.ring) m.cyl(S * 0.98, S * 0.98, S * 0.02, 0, S * 0.5, 0, c[2] ?? 0xd8c8a0, 16, { rz: 0.35 }); },
  ringed(m, S, c) { SHAPES.planet(m, S * 0.55, c, { ring: false }); m.cyl(S * 0.5, S * 0.5, S * 0.012, 0, S * 0.275, 0, c[2] ?? 0xd8c8a0, 18, { rz: 0.3 }); m.cyl(S * 0.4, S * 0.4, S * 0.016, 0, S * 0.275, 0, c[3] ?? 0xb0a080, 18, { rz: 0.3 }); },
  star(m, S, c) { m.sph(S * 0.5, 0, S * 0.5, 0, c[0], {}, 12); m.sph(S * 0.34, 0, S * 0.5, 0, c[1] ?? 0xffffff, {}, 8); },
  galaxy(m, S, c) { m.cyl(S * 0.5, S * 0.5, S * 0.04, 0, S * 0.1, 0, c[0], 18); m.cyl(S * 0.34, S * 0.34, S * 0.06, 0, S * 0.12, 0, c[1] ?? c[0], 14); m.sph(S * 0.14, 0, S * 0.14, 0, c[2] ?? 0xfff2c0, { sy: 0.7 }, 8); for (let i = 0; i < 4; i++) m.box(S * 0.46, S * 0.03, S * 0.06, Math.cos(i * 1.57) * S * 0.2, S * 0.14, Math.sin(i * 1.57) * S * 0.2, c[2] ?? 0xfff2c0, { ry: i * 1.57 + 0.5 }); },
  ship(m, S, c) { m.box(S * 0.28, S * 0.14, S, 0, S * 0.07, 0, c[0]); m.cone(S * 0.14, S * 0.3, 0, S * 0.07, S * 0.64, c[0], 4, { rx: Math.PI / 2, sz: 0.5 }); m.box(S * 0.2, S * 0.16, S * 0.2, 0, S * 0.22, -S * 0.25, c[1] ?? 0xe8e8e0); m.cyl(S * 0.03, S * 0.03, S * 0.2, 0, S * 0.36, -S * 0.25, c[2] ?? 0x333333, 5); },
  swirl(m, S, c) { for (let i = 0; i < 5; i++) m.sph(S * (0.5 - i * 0.08), 0, S * (0.08 + i * 0.1), 0, c[i % 2], { sy: 0.28 }, 9); m.sph(S * 0.06, 0, S * 0.5, 0, c[2] ?? 0x222222, {}, 5); },
  crystal(m, S, c) { m.cone(S * 0.3, S * 0.6, 0, S * 0.7, 0, c[0], 5); m.cone(S * 0.3, S * 0.4, 0, S * 0.2, 0, c[1] ?? c[0], 5, { rx: Math.PI }); m.cone(S * 0.14, S * 0.3, S * 0.25, S * 0.15, 0.1 * S, c[0], 4, { rz: -0.5 }); },
  rock(m, S, c) { m.ico(S * 0.5, 0, S * 0.4, 0, c[0], { sy: 0.8, sx: 1.2 }); m.ico(S * 0.28, S * 0.4, S * 0.2, S * 0.18, c[1] ?? c[0]); },
  plane(m, S, c) { m.cyl(S * 0.06, S * 0.06, S, 0, S * 0.06, 0, c[0], 6, { rx: Math.PI / 2 }); m.box(S * 0.9, S * 0.015, S * 0.18, 0, S * 0.06, 0, c[1] ?? c[0]); m.box(S * 0.3, S * 0.012, S * 0.1, 0, S * 0.07, -S * 0.42, c[1] ?? c[0]); m.box(S * 0.012, S * 0.14, S * 0.1, 0, S * 0.12, -S * 0.42, c[0]); },
  herd(m, S, c) { for (let i = 0; i < 7; i++) { const a = hash(i) * TAU, r = S * 0.3 * Math.sqrt(hash(i + 4)); m.box(S * 0.16, S * 0.12, S * 0.26, Math.cos(a) * r, S * 0.08, Math.sin(a) * r, c[i % c.length], { ry: hash(i + 9) * 3 }); } },
  tower(m, S, c) { m.cyl(S * 0.05, S * 0.1, S, 0, S * 0.5, 0, c[0], 6); m.sph(S * 0.12, 0, S * 0.98, 0, c[1] ?? 0xffe9a0, {}, 6); m.box(S * 0.4, S * 0.03, S * 0.03, 0, S * 0.75, 0, c[0]); },
  dam(m, S, c) { m.box(S, S * 0.22, S * 0.12, 0, S * 0.11, 0, c[0], { shade: 1 }); m.box(S * 0.96, S * 0.04, S * 0.5, 0, S * 0.02, -S * 0.3, c[1] ?? 0x3a7fa8); m.box(S * 0.08, S * 0.18, S * 0.16, S * 0.3, S * 0.2, 0.05 * S, c[2] ?? 0xcfd2d6); },
  turbine(m, S, c) { m.cyl(S * 0.025, S * 0.04, S * 0.8, 0, S * 0.4, 0, c[0], 6); m.box(S * 0.05, S * 0.05, S * 0.12, 0, S * 0.82, 0, c[0]); for (let i = 0; i < 3; i++) m.box(S * 0.025, S * 0.4, S * 0.01, 0, S * 0.82, S * 0.07, c[1] ?? 0xf0f0f0, { rz: i * 2.094 + 0.4 }); },
  smoke(m, S, c) { m.box(S * 0.7, S * 0.18, S * 0.5, 0, S * 0.09, 0, c[0]); m.cyl(S * 0.09, S * 0.12, S * 0.7, S * 0.18, S * 0.45, 0, c[1] ?? 0x8a8a8a, 8); m.cyl(S * 0.09, S * 0.12, S * 0.6, -S * 0.12, S * 0.4, 0, c[1] ?? 0x8a8a8a, 8); m.sph(S * 0.14, S * 0.2, S * 0.85, 0, c[2] ?? 0xcccccc, { sy: 0.7 }, 6); },
};

let _id = 0;
/** register one spec as a kind of `tier` and return its key */
export function specKind(tier, sp) {
  const key = sp.key; const o = { tier, name: sp.label, size: sp.size, massMul: sp.massMul ?? 1, ai: sp.ai || (sp.drift ? 'drift' : 'static') };
  if (sp.speed) o.speed = sp.speed; if (sp.glow) o.glow = true; if (sp.tint) o.tint = sp.tint; if (sp.solid) o.solid = true; if (sp.yoff) o.yoff = sp.yoff;
  def(key, sp.cat, (m) => SHAPES[sp.shape](m, sp.size, sp.colors, sp), o);
  return key;
}

/**
 * Build a tierDef from a base (id, key, name, tagline, rStart, rAsc, dispH0, dispH1, govMul, mood, world, music...) and kind specs.
 * Everything else (createWorld, populateGen, spawns, kinds) is generated.
 */
export function simpleTier(base, specs, o = {}) {
  const keys = specs.map((sp) => specKind(base.id, sp));
  const T = {
    ...base, kinds: specs.map((sp) => sp.label),
    massBudget: base.margin ? () => defaultBudget(T, base.margin) : undefined,   // base.margin: slack factor of the edible-mass budget (default 1.6; raise it when supply_check reports a LOW ratio)
    populateGen: function* (game, ctx) {
      starterPacks(ctx, specs); yield;
      const groups = specs.map((sp) => ({ kind: sp.key, weight: sp.weight ?? 1, minSize: sp.minSize, maxSize: sp.maxSize, place: sp.place, claim: sp.claim, claimK: sp.claimK ?? 0.3, maxSlope: sp.maxSlope, minInland: sp.minInland,
        opts: sp.drift ? (s, rng, pt) => ({ drift: sp.drift(s, rng, pt, ctx) }) : undefined }));
      yield* scatterByMass(ctx, groups, ctx.budget, { alpha: o.alpha });
    },
    /** spawn angles snap to the 12 starter-pack angles (30 degrees apart): wherever the hero starts, ~12 mass of edible things lie within ~30 m */
    spawns(game, world, n) { return world.spawnPoints(n, Math.round((game.a0 ?? 0.4) / STEP) * STEP, base.world.spawnInland ?? 24); },
  };
  return T;
}

const STEP = TAU / 12;
/**
 * Starter packs for the generic factory: at each of the 12 snapped spawn angles queue ~12 mass units of the smallest kinds (sizes a hero of radius rStart can eat)
 * on a ring 4..30 m around the spawn point, so the first minute never starves (the size-distribution scatter alone leaves ~0.1..4 mass there).
 * A kind's `drift` spec is honoured. Content builders with hand-made tiers should do the same (t1_country.js: starterPacks).
 */
export function starterPacks(ctx, specs, target = 12.5) {
  const w = ctx.world, rng = ctx.rng, R0 = ctx.def.rStart, sMax = 1.15 * R0, sMin = Math.max(0.1, 0.07 * R0);
  const cand = specs.filter((sp) => (sp.minSize ?? sp.size * 0.6) <= sMax * 1.05 && (sp.maxSize ?? sp.size * 1.7) >= sMin * 1.5);
  if (!cand.length) return;
  for (let k = 0; k < 12; k++) {
    const sp0 = w.spawnPoints(1, k * STEP, ctx.def.world.spawnInland ?? 24)[0]; let mass = 0, guard = 0;
    while (mass < target && guard++ < 600) {
      const sp = cand[Math.floor(rng.next() * cand.length)], kd = KINDS[sp.key];
      const lo = Math.max(sMin, sp.minSize ?? 0), hi = Math.min(sMax, sp.maxSize ?? sMax), s = lo * Math.pow(hi / lo, rng.next()), t = rng.range(0, TAU), r = rng.range(4, 30);
      const x = sp0.x + Math.cos(t) * r, z = sp0.z + Math.sin(t) * r;
      if (sp.place === 'sea' ? w.heightAt(x, z) > -1.5 : sp.place !== 'any' && w.mode !== 'space' && !w.isLand(x, z)) continue;   // 'sea' kinds on water, 'any' anywhere, the rest on land
      const pt = { x, z, site: null }, o = { s: s / kd.size, yaw: rng.range(0, TAU) }; if (sp.drift) o.drift = sp.drift(s, rng, pt, ctx);
      ctx.add(sp.key, x, z, o); mass += kd.mass * Math.pow(s / kd.size, 3);
    }
  }
}
export { clamp };
