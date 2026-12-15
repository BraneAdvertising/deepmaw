// STORY:atomic  ATOMIC KILL. Monsters normally die only by being swallowed. With cfg.atomicKill set (story chapters from FISSION on; never in the
// other modes, so their balance is untouched) a fully charged atomic breath (Monster.castNuke: the charge is lost if the caster is hit or moves out of it)
// whose blast lands squarely on a DOWNED kaiju (hp 0, on the ground: combat_core.knockDown) kills it outright: its core goes critical, it glows,
// shakes and screams for a few seconds, then it erupts in a reactor blast of its own (Game.atomic, which can chain into other downed monsters).
//   Game.atomic -> atomicKill(G, m, caster, d, core): true when the blast starts a meltdown (the normal blast damage is then skipped for m)
//   Game step   -> tickMeltdowns(G, dt): advances every meltdown
//   m.akGuard(caster) -> optional: return a string to refuse the kill (a boss that must be broken down first); the string is shown to the caster
//   m.meltdown = { t, by } while it melts; m.dead = 'meltdown' afterwards (alive = false, model hidden)
import { clamp } from './util.js';
import { SEA } from './world.js';

export const AK = {
  melt: 3.6,        // seconds from the hit to the reactor blast
  reach: 0.5,       // the blast centre must be within core + reach x victim radius
  blastR: 1.1,      // the final blast, as Game.atomic's R in victim radii (Game.atomic: radius 5.8 R + 2)
  absorb: 0.3,      // share of the victim's mass the killer takes in from the fallout
};

/** the rule: called by Game.atomic for each monster inside the blast of a charged breath */
export function atomicKill(G, m, a, d, core) {
  if (!G.cfg || !G.cfg.atomicKill) return false;
  if (!a || a === m || !m.alive || m.meltdown || m.human || m.swallowed || !(m.downed > 0)) return false;
  if (d > core + AK.reach * m.R) return false;
  if (m.akGuard) { const no = m.akGuard(a); if (no) { if (a.isPlayer && G.hud && G.hud.toast) G.hud.toast('NOT YET', no, 'hurt'); return false; } }
  startMeltdown(G, m, a); return true;
}

export function startMeltdown(G, m, a) {
  const T = m.akMelt > 0 ? m.akMelt : AK.melt;   /* a monster may take longer to go (StoryFission: FERROX has last words) */
  m.meltdown = { t: 0, T, by: a || null, fx: 0, sid: G.sessionId }; m.hp = 0; m.downed = Math.max(m.downed, T + 1); m.stun = Math.max(m.stun, T + 1);
  m.breathOn = false; m.nukeT = 0; m.dashT = 0; m.whirlT = 0; m.wind = null; m.in.x = m.in.z = 0; m.in.bite = false; m.in.breath = false;
  if (m.isPlayer) m.deathMsg = `${a ? a.name : 'An atomic blast'} melted your core down.`;
  const H = G.hud; if (H && H.toast) { if (a && a.isPlayer) H.toast('MELTDOWN', `${m.name}'s core is going critical. Get clear!`, 'tier'); else if (m.isPlayer) H.toast('MELTDOWN', 'Your core is going critical', 'hurt'); }
  G.fx.flash(m.chest.x, m.chest.y, m.chest.z, m.R * 4, 0xd8ffd0); G.fx.ring(m.x, m.y + 0.3 * m.R, m.z, m.R * 4, 0x9fff9a, 1.2);
  whine(G, m); (G.meltdowns || (G.meltdowns = [])).push(m);
}

/** a rising synthesised whine and crackle while the core goes critical */
function whine(G, m) {
  const A = G.audio; if (!A || !A.ctx || A.muted || !A.out || !(G.state === 'play' || G.attract)) return; const d = A.out(m.x, m.z, 1, Math.max(1, m.R)); if (!d) return; const t = A.ctx.currentTime, T = (m.meltdown && m.meltdown.T) || AK.melt;
  try {
    A.tone(d, t, T, 'sawtooth', 70, 900, 0.16, 0.3, 0.3); A.tone(d, t + 0.2, T - 0.2, 'sine', 140, 1800, 0.22, 0.4, 0.35);
    for (let i = 0; i < 14; i++) { const u = t + (i / 14) * T * 0.95; A.noise(d, u, 0.05 + 0.08 * Math.random(), 'bandpass', 1800 + 2500 * Math.random(), 900, 2, 0.12 + 0.25 * i / 14, 0, 0.002); }
    A.noise(d, t + T - 0.5, 0.5, 'highpass', 600, 4000, 0.7, 0.05, 0.4, 0.4);
  } catch (e) { /* sound is best effort */ }
}

/** Game step: advance every meltdown; the reactor blast at the end */
export function tickMeltdowns(G, dt) {
  const L = G.meltdowns; if (!L || !L.length) return;
  for (let i = L.length - 1; i >= 0; i--) { const m = L[i], s = m.meltdown; if (!s || s.sid !== G.sessionId || m.swallowed || !m.alive) { L.splice(i, 1); continue; } if (meltStep(G, m, s, dt)) L.splice(i, 1); }
}

function meltStep(G, m, s, dt) {
  s.t += dt; const MT = s.T || AK.melt, k = clamp(s.t / MT, 0, 1), R = m.R, c = m.chest, fx = G.fx, P = G.player;
  m.hp = 0; m.downed = Math.max(m.downed, 0.6); m.stun = Math.max(m.stun, 0.6); m.in.x = m.in.z = 0; m.breathOn = false; m.nukeT = 0;
  const pulse = 0.5 + 0.5 * Math.sin(s.t * (7 + 34 * k)); if (m.model) m.model.flash = Math.max(m.model.flash || 0, 0.25 + 0.75 * k * pulse);
  fx.glow(c.x, c.y, c.z, R * (0.9 + 2.6 * k * k), 0.12, k > 0.75 ? 0xffffff : 0xa8ff9a, 1.4 + 2.4 * k);
  s.fx -= dt; if (s.fx <= 0) { s.fx = 0.09 - 0.05 * k;
    fx.sparks(c.x + (Math.random() - 0.5) * R, c.y + (Math.random() - 0.3) * R, c.z + (Math.random() - 0.5) * R, Math.min(4, R * 0.3), 3 + (6 * k | 0), Math.random() < 0.5 ? 0xb8ff9a : 0xffffff);
    if (Math.random() < 0.35) fx.smoke(m.x + (Math.random() - 0.5) * R, m.y + R * (0.6 + Math.random()), m.z + (Math.random() - 0.5) * R, Math.min(R * 0.8, 30), 1, 0x9aa69a);
    if (Math.random() < 0.3 + 0.5 * k) fx.ring(m.x, m.y + 0.3 * R, m.z, R * (1.4 + 3 * k), 0x9fff9a, 0.5);
    if (P && Math.hypot(P.x - m.x, P.z - m.z) < 30 * R + 200) fx.addShake(0.06 + 0.3 * k); }
  if (!s.hush && s.t > MT - 0.45) { s.hush = true; if (G.sndHush) G.sndHush(m, 0.45); }
  if (s.t < MT) return false;
  // ---- the reactor blast ----
  const x = m.x, z = m.z, y = Math.max(m.y + 0.6 * R, SEA), by = s.by && s.by.alive ? s.by : null, mass = m.mass;
  m.alive = false; m.dead = 'meltdown'; m.meltdown = null; m.downed = 0; m.in.x = m.in.z = 0; if (m.model && m.model.group) m.model.group.visible = false;
  try { G.atomic(x, y, z, AK.blastR * R, by || m, null, { nuke: true }); } catch (e) { console.error('meltdown blast', e); }
  fx.flash(x, y + R, z, R * 10, 0xeaffe0); fx.glow(x, y + R, z, R * 3, 1.6, 0xb8ffb0, 1.6); for (let i = 0; i < 3; i++) fx.shock(x, Math.max(G.ents.groundY(x, z), SEA) + 0.5, z, R * (6 + 4 * i), 1.2 + 0.4 * i, i ? 0x9fff9a : 0xffffff, 0.55, 0.12);
  fx.burstDebris(x, y + R, z, R * 0.8, 14, [m.pal ? m.pal.glowHex : 0x9fff9a, 0x333333, 0x888888], 10);
  if (by && by !== m) { by.massTarget += AK.absorb * mass; by.score += mass; by.kills++; if (by.isPlayer && G.stats) G.stats.kills++; }
  const H = G.hud; if (H && H.toast) { if (m.isPlayer) H.toast('MELTED DOWN', m.deathMsg || '', 'hurt'); else H.toast(`${m.name} DESTROYED`, by && by.isPlayer ? 'Atomic meltdown. You took in its core.' : 'Atomic meltdown', 'swallow'); }
  if (H && H.feed) H.feed(`${m.name} melted down`);
  if (P && Math.hypot(P.x - x, P.z - z) < 40 * R + 300) { fx.addShake(2); G.slowT = 1; }
  return true;
}
