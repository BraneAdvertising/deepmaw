// THE FINISH (owner: the fight lane): how a fight ends. The last blow: a breath of slow motion (js/melee_feel.js). The beaten one does not drop like a stone: it totters, its legs give way, it goes down as slowly as
// its size asks, and the ground answers when it lands. Whoever has swallowed an equal keeps the place for a moment and shows it, each species in its own way.
//   fallStart(m, src)   from knockDown: true when this fall is played (then it makes dust, noise and shaking at the landing, not at the blow)      fallDown(m, dt)   Monster.update: how far it lies, 0..1, or -1
//   falling(m)          still on its way down: nobody swallows it yet                      triumph(a, o)   from the end of the meal                  finishTick(G, dt)   once a step, from meleeTick
// Not online (two PCs would not agree), not for the old procedural models, not for a monster hurt by the world: those fall as before. No allocation per frame, no programs, no lights.
import { clamp, lerp, smoothstep, metres, UNIT } from './util.js';
import { stamp, wetHit, jolt } from './blows.js';
import { hitStop } from './melee_feel.js';
import * as THREE from 'three';

const kzOf = (m) => { const k = m && m.model && m.model.kz; return k && k.cur && !k.dead ? k.cur : null; }, _p = new THREE.Vector3();
export const FIN = { on: true, n: 0, wins: 0 };
const big = (m) => clamp(Math.log2(1 + metres(m.R) / 3) / 4.5, 0, 1);
/** per species: tot (totters, x), fall (falls, x), kink: how far it is down when it catches itself once more (0: it does not), hold: for how long (share of the fall) */
const WAY = { deepmaw: { tot: 1.15, fall: 1, kink: 0, hold: 0 }, gormaul: { tot: 0.7, fall: 0.85, kink: 0.42, hold: 0.45 }, skritch: { tot: 0.5, fall: 0.75, kink: 0, hold: 0 }, ferrox: { tot: 1, fall: 1.05, kink: 0.24, hold: 0.55 } };
export const falling = (m) => !!(m.fal && m.fal.on && !m.fal.hit && m.fal.t < 0.85 * (m.fal.T0 + m.fal.T1) && m.downed > 0);
const near = (G, m, k) => { const P = G.player; if (!P) return 0; return clamp(1.25 - Math.hypot(P.x - m.x, P.z - m.z) / (k * m.R), 0, 1); };

export function fallStart(m, src) {
  const G = m.game; if (!FIN.on || G.net || G.coop || !src || src === m || !src.palKey || !kzOf(m) || m.air || m.subm || m.swim && m.swim.on || m.human) { if (m.fal) m.fal.on = false; return false; }
  const f = m.fal || (m.fal = { on: false, t: 0, T0: 0, T1: 0, hit: false, puff: 0 }), b = big(m), W = WAY[m.palKey] || WAY.deepmaw; f.on = true; f.hit = false; f.t = 0; f.puff = 0; f.T0 = (0.12 + 0.34 * b) * W.tot; f.T1 = (0.3 + 0.85 * b) * W.fall * (1 + W.hold); f.W = W; m.downed += 0.7 * (f.T0 + f.T1); m.stun = Math.max(m.stun, m.downed); FIN.n++;
  if (hitStop(G, 1, true, src, m) || G._hs && G._hs.on) G._hs.b = Math.max(G._hs.b, 0.55); G.sfx(m.palKey === 'ferrox' ? 'servo' : 'roar', m.x, m.z, 0.6, m.R, m); _p.set(m.x, m.y + 1.5 * m.R, m.z); jolt(m, _p, m.x - src.x, 0.3, m.z - src.z, 0.9); return true;
}
/** the curve of the fall: knees first, then faster and faster */
function curve(f) {
  const W = f.W, u = clamp((f.t - f.T0) / f.T1, 0, 1); if (f.t < f.T0) return 0.13 * smoothstep(0, 1, f.t / f.T0) * (0.8 + 0.2 * Math.sin(f.t * 14)); if (!W.kink) return lerp(0.13, 1, u * u * (1.35 - 0.35 * u));
  const h = W.hold / (1 + W.hold), a = 0.42 * (1 - h); if (u < a) { const x = u / a; return lerp(0.13, W.kink, x * x); } if (u < a + h) return W.kink * (1 - 0.08 * Math.sin(Math.PI * (u - a) / h)); const x = (u - a - h) / (1 - a - h); return lerp(W.kink, 1, x * x);
}
export function fallDown(m, dt) {
  const f = m.fal; if (!f || !f.on) return -1; if (!(m.downed > 0)) { f.on = false; return -1; } f.t += dt; const G = m.game; if (!f.hit) { const k = Math.exp(-7 * dt); m.kx *= k; m.kz *= k; }   /* it goes down where it was hit */
  if (!f.hit && f.t >= f.T0 + f.T1) { f.hit = true; land(G, m); }
  if (!f.hit && m.palKey === 'ferrox' && (f.puff -= dt) <= 0) { f.puff = 0.14; G.fx.sparks(m.chest.x, m.chest.y, m.chest.z, Math.min(3, 0.4 * m.R), 5, 0xffc060); G.fx.steam(m.chest.x, m.chest.y + 0.3 * m.R, m.chest.z, 0.3 * m.R, 1); }
  if (f.hit) { const s = f.t - f.T0 - f.T1, w = 0.35 + 0.3 * big(m); if (m.downed <= 0.4) { f.on = false; return -1; } return 1 - (s < w ? 0.055 * Math.sin(Math.PI * s / w) : 0); }   /* it bounces once, heavily */ return curve(f);
}
/** the body meets the ground: dust all along it, the street jumps, panes fall, cars hoot */
function land(G, m) {
  const R = m.R, b = big(m), c = Math.cos(m.yaw), s = Math.sin(m.yaw), sd = m.anim.downSide || 1; if (m.inWater) wetHit(G, m, 0, 1, 1.8); else { stamp(G, m, 1); const A = G.destroy && G.destroy.abil; if (A && A.wave && b > 0.25) A.wave(1, m, 1, (3 + 5 * b) * R, (3 + 5 * b) * R / (0.6 + 0.5 * b)); for (let i = -1; i <= 1; i++) G.fx.dust(m.x + s * i * 1.1 * R - c * sd * 0.5 * R, m.y + 0.1 * R, m.z + c * i * 1.1 * R + s * sd * 0.5 * R, 0.85 * R, 6, 0xb0a694); G.fx.shock(m.x, m.y + 0.1 * R, m.z, (2.4 + 1.6 * b) * R, 0.55 + 0.4 * b, 0xcfc6b4, 0.4, 0.1); }
  if (R > 2 * UNIT.u && G.destroy && G.destroy.breakSphere) G.destroy.breakSphere(m.x, m.y + 0.4 * R, m.z, 1.25 * R, m.downBy || m, 0.4, 400, m.y + 1.4 * R); if (G.fx.knockdown) G.fx.knockdown(m.x, m.y, m.z, R, G._gfn || (G._gfn = (x, z) => G.ents.groundY(x, z)));
  G.sfx('down', m.x, m.z, 1, R); const k = near(G, m, 14); if (k > 0) G.fx.addShake((0.35 + 0.85 * b) * k);
}

// ------------------------------------------------------------------------------------------------ the winner
/** what happens when (s, stretched by size): roar: for how long, drum / stomp: fists or feet on the ground, wave: the voice runs through the street, steam, spark */
const SHOW = {
  deepmaw: [[0.15, 'roar', 1.9], [0.45, 'wave'], [2.35, 'stomp']],
  gormaul: [[0.1, 'roar', 2.3], [0.45, 'drum'], [0.85, 'drum'], [1.25, 'wave'], [2.45, 'stomp']],
  skritch: [[0.05, 'roar', 0.38], [0.7, 'roar', 0.32], [1.25, 'roar', 0.6], [1.35, 'wave']],
  ferrox: [[0.1, 'steam'], [0.35, 'steam'], [0.6, 'steam'], [0.75, 'roar', 1.1], [0.85, 'wave'], [1.9, 'stomp']],
};
export function triumph(a, o) {
  const G = a.game; if (!FIN.on || !kzOf(a) || G.net || G.coop || !o || !(o.palKey) || o.R < 0.5 * a.R || a.subm || a.swim && a.swim.on) return false; const T = a.tri || (a.tri = { on: false, t: 0, i: 0, k: 1, hp: 1 }); T.on = true; T.t = 0; T.i = 0; T.k = 0.85 + 0.5 * big(a); T.hp = a.hp; FIN.wins++; return true;
}
export function finishTick(G, dt) {
  for (const m of G.monsters) { const T = m.tri; if (!T || !T.on) continue; const L = SHOW[m.palKey] || SHOW.deepmaw;
    if (!m.alive || m.downed > 0 || m.stun > 0.1 || m.mel && m.mel.on || m.breathOn || m.caught || m.hp < T.hp - 0.02 || m.dashT > 0) { T.on = false; continue; }   /* there is somebody else to deal with */ T.t += dt; T.hp = m.hp;
    while (T.i < L.length && T.t >= L[T.i][0] * T.k) { const e = L[T.i++], R = m.R, k = near(G, m, 12), A = G.destroy && G.destroy.abil;
      if (e[1] === 'roar') { m.roarT = Math.max(m.roarT, e[2] * T.k); G.sfx('roar', m.x, m.z, 1, R, m); if (m.isPlayer) G.fx.addShake(0.25); }
      else if (e[1] === 'wave') { if (A && A.wave) { const r = (5 + 3 * big(m)) * R; A.wave(0, m, 1, r, r / 0.85); } G.fx.shock(m.x, m.y + 0.5 * R, m.z, 5 * R, 0.8, 0xe8e0d0, 0.28, 0.08); G.fx.addShake(0.3 * k); }
      else if (e[1] === 'steam') { const c = Math.cos(m.yaw), s = Math.sin(m.yaw); for (const q of [1, -1]) G.fx.steam(m.x + c * q * 0.7 * R - s * 0.4 * R, m.y + 2.1 * R, m.z - s * q * 0.7 * R - c * 0.4 * R, 0.4 * R, 3); G.sfx('sizzle', m.x, m.z, 0.8, R); }
      else { if (!m.inWater) stamp(G, m, 1); G.fx.addShake((e[1] === 'drum' ? 0.2 : 0.5) * k); } }
    if (T.i >= L.length) T.on = false; }
}
