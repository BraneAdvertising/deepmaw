// Weight fitting for site-bound Katamari groups. scatterByMass (kit.js) splits every size bin's mass over the groups that cover the bin proportionally to their weights; a
// group whose objects stand on map sites (cities, airports ...) must produce about as many objects as there are sites. fitWeights() replays the exact bin arithmetic of
// scatterByMass (a dry run, no placing) and rescales the weights of the groups that carry a `want` (target object count) until the expected counts match.
import { KINDS } from './kit.js';

/** dry run: object count per group (same carry / rounding rules as scatterByMass) */
export function dryCounts(specs, budget, sLo, sHi, alpha = 1.9) {
  const pw = 4 - alpha, nb = Math.max(1, Math.ceil(Math.log(sHi / sLo) / Math.log(1.3))), ratio = Math.pow(sHi / sLo, 1 / nb);
  const G = specs.map((g) => { const k = KINDS[g.kind]; return { g, k, w: g.weight ?? 1, lo: g.minSize ?? k.size * 0.6, hi: g.maxSize ?? k.size * 1.7, carry: 0, n: 0 }; });
  const wts = []; let wsum = 0; for (let b = 0; b < nb; b++) { const a0 = sLo * Math.pow(ratio, b), a1 = a0 * ratio, w = Math.abs(pw) < 1e-6 ? Math.log(a1 / a0) : (Math.pow(a1, pw) - Math.pow(a0, pw)) / pw; wts.push(w); wsum += w; }
  for (let b = 0; b < nb; b++) {
    const a0 = sLo * Math.pow(ratio, b), a1 = a0 * ratio, sMid = Math.sqrt(a0 * a1), mBin = budget * wts[b] / wsum, el = G.filter((x) => sMid >= x.lo && sMid <= x.hi); if (!el.length) continue;
    const tw = el.reduce((a, x) => a + x.w, 0);
    for (const x of el) {
      const mOne = x.k.mass * Math.pow(sMid / x.k.size, 3); let acc = x.carry + mBin * x.w / tw, cnt = Math.floor(acc / mOne);
      if (b === nb - 1 || sMid * ratio > x.hi) cnt = Math.max(cnt, acc > 0.55 * mOne ? Math.round(acc / mOne) : 0);
      acc -= cnt * mOne; x.carry = Math.max(0, acc); x.n += cnt;
    }
  }
  return G.map((x) => x.n);
}

/** rescale the weights of specs with `want` so that dryCounts ~ want. Specs with want === 0 get weight 0 (dropped by the caller). Returns the final counts. */
export function fitWeights(specs, budget, sLo, sHi, alpha = 1.9, iters = 40) {
  let counts = dryCounts(specs, budget, sLo, sHi, alpha);
  for (let it = 0; it < iters; it++) {
    let worst = 0;
    specs.forEach((s, i) => { if (s.want === undefined) return; if (s.want <= 0) { s.weight = 0; return; } const c = Math.max(0.25, counts[i]), f = Math.pow(s.want / c, 0.7); s.weight = Math.min(80, Math.max(1e-5, (s.weight ?? 1) * Math.min(3, Math.max(0.33, f)))); worst = Math.max(worst, Math.abs(counts[i] - s.want) / Math.max(1, s.want)); });
    counts = dryCounts(specs, budget, sLo, sHi, alpha); if (worst < 0.01) break;
  }
  return counts;
}
