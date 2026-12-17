// ATOMIC RULES: what a charged atomic breath does to a monster it hits DIRECTLY (inside the blast core, Game.atomic `core`).
// Splash outside the core is unchanged (Game.atomic). A direct hit:
//   * blows off far more of the victim's bulk: share = min(directCap, directLoss x eff) of its mass (splash at the core edge: 0.3 x eff, max 0.55),
//     then the knock-down sheds its usual CMB.shed on top;
//   * always knocks it down (unless it is a titan that shrugs the blast off: eff < minEff, i.e. more than ~2.5x the caster's size),
//     for downMul x the normal time on the ground (CMB.downT).
// Both PCs of an online duel run Game.atomic for every blast, so both apply the same rule (the host's mass / hp stay authoritative, js/net.js).
// The cooldown of the ability itself (ABIL.roar.cd in js/monster.js) is NUKE.cd for every level, every monster, every mode
// (story FISSION shortens the hero's on purpose: js/story_fission.js BOSS.roarCd).
import { CMB, knockDown } from './combat_core.js';

export const NUKE = {
  cd: 270,            // seconds between two atomic breaths (4.5 minutes)
  directLoss: 0.72,   // share of the victim's mass a direct hit blows off, x size factor eff (Game.atomic: eff 1 = same size as the caster)
  directCap: 0.8,     // ... at most
  downMul: 1.5,       // a direct hit keeps the victim down this many times CMB.downT
  minEff: 0.45,       // below this size factor the blast cannot floor it (a titan hit by a hatchling)
};

/** share of the victim's mass a blast takes: direct hits (charged breath, inside the core) much more than the splash */
export function nukeLoss(direct, nuke, f, eff) { return direct ? Math.min(NUKE.directCap, NUKE.directLoss * eff) : Math.min(0.55, (nuke ? 0.3 : 0.18) * f * eff); }

/** after the blast hurt m (got = what hurt() returned): floor it, for longer than a normal knock-down. a = the caster (credited with the knock-down) */
export function directHit(G, m, a, got, eff) {
  if (!m || !m.alive || m.human || m.swallowed || m.meltdown || !(got > 0) || eff < NUKE.minEff) return false;
  if (!(m.downed > 0)) { m.hp = 0; knockDown(m, a && a !== m ? a : null, m.startMass || 0);   /* floor: the start mass, as hurt() uses for a nuke */ }
  const T = CMB.downT * NUKE.downMul; m.downed = Math.max(m.downed, T); m.stun = Math.max(m.stun, T); m.nukeHitT = G.t;
  return true;
}
