// The scale ladder: TIERS[id]. Tier 0 is the existing island city (its content lives in city.js / kinds.js); tiers 1..5 are js/tiers/tN_*.js.
// See js/tiers/README.md for the tierDef contract.
import { T1 } from './t1_isles.js';
import { T2, T3 } from './seas.js';
import { T4 } from './t4_solar.js';
import { T5 } from './t5_cosmos.js';

export const T0 = { id: 0, key: 'city', name: 'CITY', noun: 'city', tagline: 'Rise from the deep', rStart: 0.1, rAsc: 120, dispH0: 2.3 * 0.1, dispH1: 2.3 * 120, lateK: 30, lateGov: 3, pctNeed: 0.75,   // ---- SMALL START ---- the hatchling begins ~23 cm tall (displayed size stays 2.3 R)
   govMul: 1, scoreMul: 1, music: 'city', kinds: [] };
export const TIERS = [T0, T1, T2, T3, T4, T5];

// normalisation shared by the engine (scale.js) and the node tools (tools/supply_check.js): rTop = the radius the tier ends at (rAsc, or rEnd on the last tier),
// gamma = exponent of the displayed-size mapping dispH(R) = dispH0 (R / rStart)^gamma
TIERS.forEach((d, i) => {
  d.id = i; d.rTop = d.rAsc ?? d.rEnd ?? 30; d.rEnd = d.rTop; d.noun = d.noun || d.name.toLowerCase(); d.scoreMul = d.scoreMul ?? 1; d.govMul = d.govMul ?? 1;
  d.gamma = Math.log(d.dispH1 / d.dispH0) / Math.log(d.rTop / d.rStart); d.last = i === TIERS.length - 1;
  if (!d.kinds) d.kinds = []; if (!d.world) d.world = { mode: 'terrain', sea: true };
});
