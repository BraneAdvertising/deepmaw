// THE BODY (owner: the body lane, round 33): what a monster (or a big sea animal) has left of itself. Parts are bitten off or burned away, change what the body can do, and grow back.
// This is the CONTRACT the other files rely on; the first version does nothing (every body is whole). Signatures stay as they are; the body lane fills them in and adds its own.
//   lost(m, part)            0 = whole .. 1 = gone (a part that grows back runs from 1 to 0)          part: one of PARTS
//   canUse(m, id)            may this body do that now? id: 'bite' 'roar' 'dash' 'stomp' 'whirl' 'breath' 'nuke'   (no tail: no whirl; no head: no bite, roar, beam)
//   moveK(m)                 factor on Monster.speed(): a lost leg makes it limp and crawl
//   burnBody(m, src, hit, dir, rad, dt, power)   a beam stands on this body for dt seconds: hit {x,y,z} world point on it, dir {x,y,z} unit, rad = radius of the beam (world), power 1 = heat ray level 1.
//                            Called for monsters AND for the giants of js/leviathan.js, by whoever owns the beam (js/monster.js fireBreath, js/nuke.js). Damage to health stays with the caller.
//   bodyTick(G, dt)          once per step, after the monsters moved
//   resetBody(m)             whole again (new match, cheat "heal", a cut-scene that needs a complete hero)
export const PARTS = ['head', 'armL', 'armR', 'legL', 'legR', 'tail'];
export function lost(m, part) { return 0; }
export function canUse(m, id) { return true; }
export function moveK(m) { return 1; }
export function burnBody(m, src, hit, dir, rad, dt, power) { }
export function bodyTick(G, dt) { }
export function resetBody(m) { }
