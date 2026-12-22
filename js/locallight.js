// LOCAL LIGHT (round 31): fire, blasts, the atomic breath and lightning light up what is around them, without a light in the scene.
// This file is the agreed interface; the lighting lane fills it in (a fixed number of slots read by the city, ground, prop and monster shaders). Callers never check whether it is on.
export const LL = { on: false, max: 0 };
/** a flash that dies away: world position, reach r (world units), colour 0xrrggbb, strength (1 = as bright as sunlight at the centre), seconds */
export function lightPulse(x, y, z, r, color, power = 1, dur = 0.4) {}
/** a light that burns on: call it every frame while it burns, with the same id (a string or an object); it fades by itself when the calls stop */
export function lightHold(id, x, y, z, r, color, power = 1) {}
