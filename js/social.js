// Size-aware social reactions (shared by people, animals, cars, military, music, HUD).
// m = growthM(R) is the continuous evolution coordinate: 0 hatchling, 1 form 1 (R~2.2), 2 form 2 (R~5.5), 3 form 3 apex (R~13).
// Design intent (from the player): small = nobody cares and the music is peaceful; form 1 = people NOTICE but are only surprised;
// the military does not care; form 2 and 3 ("the later evolutions") = people get scared, the military engages.
// From tier 1 on (the hero has ascended past the city) the hero is always an apex: fear and military aggro are 1.
// Every system reads these curves (never hard-codes an R threshold), so retuning here retunes the whole game.
import { growthM } from './monsterModel.js';
const ss = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
export const evoM = (R, tier = 0) => (tier > 0 ? 3 : growthM(R));
export const awareness = (R, tier = 0) => ss(0.3, 0.95, evoM(R, tier));     // 0: ignored ... 1: everyone nearby stops and stares (ramps over R~2.1 .. 2.8, i.e. as form 1 appears)
export const fear = (R, tier = 0) => ss(1.3, 2.6, evoM(R, tier));            // 0 until form 2 begins (R~5), ~0.55 on the form-2 plateau (R 7..10), ~1 at the start of form 3
export const milAggro = (R, tier = 0) => ss(1.2, 1.8, evoM(R, tier));       // tanks, jets, SAMs ignore the hero until form 2 is well under way: 0.26 at R=5.5, > 0.5 (MIL_ON) from R~5.7, ~0.9 at R=6
export const hazard = (R, tier = 0) => 1 - ss(0.35, 1.1, evoM(R, tier));    // 1 for a hatchling, 0 by the middle of form 1: cars and other road hazards can hurt
// one-line stage name for HUD / music: 0 peaceful, 1 wonder, 2 unease, 3 terror, 4+ cosmic (tier >= 1)
export const stage = (R, tier = 0) => (tier > 0 ? 3 + Math.min(tier, 6) : Math.min(3, Math.floor(evoM(R, 0) + 0.5)));

// ---- SIEGE (round 32): the city's answer in clear steps, each one more than the last: 0 nothing, 1 the police close streets, 2 a helicopter keeps its eye (at night its light) on the monster,
// 3 the army comes in a column (MIL_ON), 4 gunships, 5 jets. The city island only.
export const SIEGE = { cordon: 2.4, eye: 3.3, gunship: 7, jets: 10 };   /* body radius R at which a step begins; the army's step is milAggro > MIL_ON (R ~5.7) */
export const siegeStep = (R, tier = 0) => (tier > 0 ? 0 : R >= SIEGE.jets ? 5 : R >= SIEGE.gunship ? 4 : milAggro(R, 0) > MIL_ON ? 3 : R >= SIEGE.eye ? 2 : R >= SIEGE.cordon ? 1 : 0);

/** what the crowd and the traffic know of a city under attack; js/siege.js fills it, everything stays as it was while `on` is false. inc: fires and collapses that call the fire brigade and the ambulances */
export const CROWD = { on: false, lite: false, inc: [], stats: { cross: 0, hide: 0, help: 0, look: 0, left: 0, called: 0, out: 0 } };

// ---- derived distances / thresholds used by the reaction code (reactions.js) and the tests ----
export const MIL_ON = 0.5;                                  // the military engages a monster once milAggro() exceeds this
export const FLEE_ON = 0.12;                                // a civilian runs once its personal panic (fear * 0.75..1.25) exceeds this
export const rNotice = (R) => 14 + 13 * R;                  // metres: people closer than this to an aware monster can notice it (R=3: 53 m, R=5: 79 m)
export const rPanic = (R, p = 1) => (12 + 12 * R) * (0.45 + 0.55 * p); // metres: scared people closer than this run (R=8, fear .56: ~82 m; R=15: ~190 m)
export const ringR = (R, h) => R * (3 + 4 * h);             // the curious ring: h in 0..1 -> 3R .. 7R from the monster
export const rBack = (R) => 1.7 * R + 1.2;                  // closer than this the watchers calmly step back (no fleeing)
