// ONLINE: how a monster or a person that lives on the other PC is moved here (js/net.js, js/coop.js). Pure helpers, no state of their own.
import { dampAngle } from './util.js';
export const netNow = () => performance.now();
export const LIVE = 0.45;   // seconds without a report after which the other's keys count as released: a cut line used to leave it walking on the spot with its ray burning
const AHEAD = 0.3;          // never guess further ahead than this
/** seconds since that report was true on the other PC: its age here and half the round trip */
export const ageOf = (at, trip) => (netNow() - at) / 1000 + Math.min(0.15, trip || 0);
/** pulls m to where the report says it is by now. S.snap: go there at once. Returns false when the report is stale */
export function follow(m, S, x, z, yaw, vx, vz, at, trip, dt, far = 6 * m.R + 4) {
  const live = (netNow() - at) / 1000 < LIVE, t = Math.min(AHEAD, ageOf(at, trip)), dx = x + vx * t - m.x, dz = z + vz * t - m.z;
  if (S.snap || Math.hypot(dx, dz) > far) { m.x += dx; m.z += dz; S.snap = false; } else { const k = 1 - Math.exp(-12 * dt); m.x += dx * k; m.z += dz * k; }
  m.vx = live ? vx : 0; m.vz = live ? vz : 0; m.yaw = dampAngle(m.yaw, yaw, 14, dt); return live;
}
/** repeats an ability the other PC reports as done: whatever this copy still counts (cooldown, a tail a little shorter here, a stagger) cannot forbid it */
export function mirrorCast(m, id, fy) {
  if (!m.alive) return; const st = m.stun, air = m.air, b = m.body; m.stun = 0; m.body = null;
  try {
    if (id === 'bite') { m.air = false; m.cd.bite = 0; m.body = b; m.bite(); return; }
    m.cd[id] = 0; m.wind = null; if (!(m.lvl[id] > 0)) m.lvl[id] = 1; m.air = false; if (id === 'roar') m.faceYaw = fy; m.cast(id);
  } finally { m.body = b; m.stun = st; if (id !== 'stomp') m.air = air; }
}
/** the heat ray in a report: 2 it burns, 1 it is about to, 0 no (also while the keys are held but the throat is spent) */
export const rayWord = (m) => (m.breathOn ? 2 : m.in.breath && m.heatLock <= 0 && m.heat > 0.04 ? 1 : 0);
/** ... and on the copy, whose own heat may have run out a moment earlier */
export function rayHere(m, w, live) { m.in.breath = live && w > 0; if (live && w === 2) { m.heat = Math.max(m.heat, 0.3); m.heatLock = 0; } }
