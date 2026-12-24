// ---- P1:combat ---- COMBAT core: health (monster.hp 0..1), knock-down (monster.downed seconds), shed chunks, healing.
// The numbers the HUD reads are plain fields on the Monster: hp, downed, lvl.regen. Everything tunable lives in CMB.
import * as THREE from 'three';
import { clamp, TAU } from './util.js';
import { def, KINDS } from './kinds.js';
import { GORE } from './bitemarks.js';
import { fallStart } from './finish.js';

export const CMB = {
  // ---- health ----
  hpMass: 0.12,        // a hit that removes this fraction of the victim's current mass empties a full health bar
  maxHit: 0.45,        // one hit from the world (car, crab, shell...) removes at most this much hp
  bossHp: 0.72,        // the same in FISSION: js/story_diff.js is tuned on this and on rayBoss, leave both
  pvpHp: 0.6,         // FIGHT: a blow or bite of a monster takes this share of the health it used to: hands strike too now, and a duel of equals should last a minute or two
  maxHitPvp: 0.6,      // one hit from a monster removes at most this much hp
  regenDelay: 3.0,     // seconds without damage before hp starts to come back
  regen: 0.03,         // hp per second out of combat ...
  regenLvl: [1, 1.7, 2.5, 3.6],   // ... x this for Verdant Skin level 0..3
  eatHeal: 1.6, eatHealMax: 0.05, eatHot: 0.2, /* FIGHT: with another monster at its throat a mouthful of street heals a fifth: two that fought through a block healed faster than they could bite */ // eating heals: hp += eatHeal * (item mass / own mass), at most eatHealMax per item
  limpHp: 0.35, limpSlow: 0.18,   // below limpHp the monster limps: speed falls by up to limpSlow at hp 0
  // ---- knock-down ----
  downT: 2.6,          // seconds on the ground
  upHp: 0.45,          // hp after getting up
  upInvuln: 1.5,       // seconds of invulnerability after getting up
  downDmg: 0.5,        // mass damage multiplier while on the ground (no further hp loss)
  shed: 0.12,          // fraction of massTarget dropped at a knock-down (never below the starting mass)
  shedKeep: 0.7,       // share of the dropped mass that lies on the ground as edible chunks
  chunks: 6, chunkMax: 60, chunkLife: 45, chunkThrow: 2.3,   // chunks per knock-down, most alive at once, seconds they last, how far they fly (monster radii)
  downSwallow: 1.12,    // a monster this many times the size of a DOWNED rival may swallow it (normally SWALLOW = 1.3)
  finisher: 3.0,       // bite damage multiplier on a downed rival
  // ---- the world fights back ----
  envInv: 0.7,         // seconds a monster cannot be hurt again by the world after a world hit (shells excepted)
  hazBig: 1.35,        // a creature attacks only a monster it is clearly bigger than: size > hazBig * monster.maxSize
  hazKb: 5.5,          // knock-back of a world hit, in monster radii per second
  // ---- monster vs monster ----
  windBite: 0.28, windWhirl: 0.3,   // AI wind-up (telegraph) before a bite / tail whirl
  brace: 0.55,         // a CPU monster that read the attack and planted its feet (Monster.braced, js/duel.js) takes this share of it and is not staggered
  rayPvp: 0.45, rayBoss: 0.6, /* FIGHT: between two monsters / the ray of a story boss, whose strength the story sets */         // the heat ray against another monster (it used to decide a fight of equals from ten body lengths away in four seconds: bites, dodges and charges never happened). Story bosses take it in full
  clashStun: 0.7, clashKb: 9,
  stunMax: 1.4, stunGap: 2.5,       // longest stun from one hit; seconds after a stun ends before the same monster can be stunned again (no stun-locking)
  // ---- knock-overs ----
  topBig: 2.4, shovePw: 2.2,         // a thing up to this many times the monster's maxSize can be shoved / tipped over (bigger: it is a wall)
  topMax: 24,          // most things rocking / falling at once (lying ones cost nothing)
  hazMax: 16,          // most creatures attacking at once, all monsters together
  hazGang: 2,          // most creatures attacking ONE monster at once
  ramGap: 2.5,         // seconds between two rams (boats, drifting things) on the same monster
  shellHp: 0.035, missileHp: 0.06,   // hp per military shell / missile (before size armour and Verdant Skin)
  aiLow: 0.38,         // AI: below this hp a rival breaks off and eats to heal
};
/** how much bigger a monster must be to swallow a downed one. In the short DUEL (cfg.apart) the 1.3 x of its plate counts on the ground as well: one fall used to be the end of the match after 70 seconds */
export const downNeed = (G) => (G && G.cfg && G.cfg.mode === 'duel' && G.cfg.apart > 0 ? 1.3 : CMB.downSwallow);

// edible glowing lump a knocked-down monster sheds (tier-0 kind: present in every world)
def('mchunk', 'life', (m) => {
  m.ico(0.42, 0, 0.36, 0, 0xffffff, { sy: 0.8 }); m.ico(0.27, 0.3, 0.24, 0.12, 0xdddddd, { sy: 0.8 }); m.ico(0.22, -0.26, 0.2, -0.16, 0xbbbbbb, { sy: 0.85 }); m.ico(0.16, 0.05, 0.6, -0.05, 0xffffff);
}, { name: 'Monster chunk', glow: true, chunk: true, massMul: 1 });

const _col = new THREE.Color(), _meat = new THREE.Color();

/** hp lost for a hit that removes `amount` of mass (already scaled for armour / pvp), or the explicit hp amount when hpAmt >= 0 */
/** a per-world entity list kept on the Game (chunks, knocked-over props, hazards). It is emptied when the world changes (restart, new chapter, world swap):
 *  its entities belong to the old Entities and removing or moving them in the new one corrupted the instance lists (a frozen game). */
export function worldList(G, key) { const of = key + 'Of'; if (G[of] !== G.ents || !G[key]) { G[key] = []; G[of] = G.ents; } return G[key]; }
export function hpLoss(m, amount, hpAmt, isMon, boss = false) {
  if (m.downed > 0) return 0;
  const raw = hpAmt >= 0 ? hpAmt : amount * (isMon ? (boss ? CMB.bossHp : CMB.pvpHp) : 1) / (CMB.hpMass * Math.max(1e-9, m.mass));
  return Math.min(raw, isMon ? CMB.maxHitPvp : CMB.maxHit);
}

/** hp reached 0: collapse, shed a chunk of mass as edible lumps. floor = lowest massTarget this hit may leave. */
// ---- optional effect entry points of the fx / water / ui streams (all guarded: this file runs without them) ----
const NO_HIT = { breath: 1, shell: 1, test: 1 };
/** a blow landed on monster m: impact star, and a glowing wound splash on heavier hits */
export function fxHit(m, kind, loss, dx, dz) {
  if (NO_HIT[kind]) return; const G = m.game, fx = G.fx; if (!fx || !fx.hitStar || G.t - (m._hitFx || -9) < 0.1) return; m._hitFx = G.t;
  const c = m.chest, col = m.pal.glowHex; fx.hitStar(c.x, c.y, c.z, m.R, col, dx, dz);
  if (loss > 0.08 && fx.ichor && GORE.on) fx.ichor(c.x, c.y, c.z, m.R, col, dx, dz, Math.round(clamp(4 + 50 * loss, 4, 14)));
}
export function fxHeal(m, gap) { const G = m.game, fx = G.fx; if (!fx || !fx.heal || G.t - (m._healFx || -9) < gap) return; m._healFx = G.t; fx.heal(m.x, m.y + m.R, m.z, m.R, m.pal.glowHex); }
/** big-moment label (finisher, clash): at most one a second, only when the player is part of it */
export function popBig(G, text, lvl) { const f = G.hud && G.hud.feel; if (!f || !f.popLabel || G.t - (G._popT || -9) < 1) return; G._popT = G.t; f.popLabel(text, lvl, 'hit'); }
export function knockDown(m, src, floor) {
  const G = m.game, R = m.R; m.hp = 0; m.downed = CMB.downT; m.downN = (m.downN || 0) + 1; m.downBy = src || null; m.downT0 = G.t;
  m.stun = Math.max(m.stun, CMB.downT); m.breathOn = false; m.dashT = 0; m.whirlT = 0; m.wind = null; m.in.bite = false;
  const shed = Math.max(0, Math.min(CMB.shed * m.massTarget, m.massTarget - floor));
  if (shed > 0) { m.massTarget -= shed; m.mass = Math.max(Math.min(floor, m.mass), m.mass - shed * 0.9); spawnChunks(G, m, shed * CMB.shedKeep); }
  const slow = fallStart(m, src);   /* FIGHT: it totters first; dust, noise and the splinters come when it lands (js/finish.js) */ if (!slow) { G.fx.ring(m.x, m.y + 0.2 * R, m.z, R * 3.2, m.pal.glowHex, 0.9); if (!(G.ents.world && G.ents.world.mode === 'space')) G.fx.dust(m.x, m.y + 0.2 * R, m.z, Math.min(R * 1.6, 30), 8, 0xb8ae9c); }   // no dust cloud in vacuum
  G.fx.sparks(m.chest.x, m.chest.y, m.chest.z, Math.min(4, R * 0.6), 14, 0xff5030);
  if (!slow) G.sfx('down', m.x, m.z, 1, R);
  if (!slow && G.fx.knockdown) G.fx.knockdown(m.x, m.y, m.z, R, G._gfn || (G._gfn = (x, z) => G.ents.groundY(x, z)));
  if ((m.inWater || (G.world && G.world.waterMat && -m.y > 0.15 * R)) && G.waterfx && G.waterfx.splash) G.waterfx.splash(m.x, m.z, 2 * R, 1);
  if (m.isPlayer) { G.fx.addShake(1.1); const f = G.hud && G.hud.feel; if (f) { if (f.kick) f.kick(0.05); if (f.haptic) f.haptic(60); } if (G.hud && G.hud.toast) G.hud.toast('KNOCKED DOWN', shed > 0 ? 'You dropped mass - eat it back' : 'Shake it off', 'hurt'); }
  else if (src && src.isPlayer && !m.akGuard /* a story boss says what to do itself (StoryFission.onDown) */ && G.hud && G.hud.toast) G.hud.toast(`${m.name} IS DOWN`, src.R >= downNeed(G) * m.R ? 'Swallow it now!' : 'Bite to tear it apart', 'swallow');
}
export function getUp(m) {
  const G = m.game; m.downed = 0; m.hp = Math.max(m.hp, CMB.upHp); m.invuln = Math.max(m.invuln, CMB.upInvuln); m.stun = Math.min(m.stun, 0.25); m.envInv = 0;
  G.sfx('getup', m.x, m.z, 0.9, m.R); G.fx.ring(m.x, m.y + 0.3 * m.R, m.z, m.R * 2.4, m.pal.glowHex, 0.7); fxHeal(m, 0);
}
/** per-frame health upkeep (called from Monster.update for every living monster) */
export function tickHealth(m, dt) {
  const G = m.game;
  if (m.envInv > 0) m.envInv -= dt;
  if (m.downed > 0) { m.downed -= dt; m.stun = Math.max(m.stun, Math.min(m.downed, 0.3)); if (m.downed <= 0) getUp(m); return; }
  if (m.hp < 1 && G.t - m.lastHurt > CMB.regenDelay) { m.hp = Math.min(1, m.hp + CMB.regen * CMB.regenLvl[m.lvl.regen | 0] * dt); if (m.lvl.regen > 0 && m.hp < 0.995) fxHeal(m, 1.5); }
}
/** eating heals a little (called from Monster.grab) */
export function eatHeal(m, mass) { if (m.hp < 1 && !(m.downed > 0)) m.hp = Math.min(1, m.hp + Math.min(CMB.eatHealMax, CMB.eatHeal * mass / Math.max(1e-9, m.mass)) * (m.hurtBy && m.game && m.game.t - m.lastHurt < 6 ? CMB.eatHot : 1)); }

// ---- shed chunks ----
function spawnChunks(G, m, mass) {
  const ents = G.ents, K = KINDS.mchunk; if (!ents || !K || !K.geo || mass <= 0) return;
  const list = worldList(G, '_chunks'); for (let i = list.length - 1; i >= 0; i--) if (!list[i].alive) list.splice(i, 1);
  const lite = !!(G.Q && G.Q.mobile) || G.quality === 'low', n = Math.max(1, Math.min(lite ? 4 : CMB.chunks, CMB.chunkMax - list.length)); if (list.length >= CMB.chunkMax) return;
  const R = m.R, size = clamp(0.34 * R, 0.05 * R, 1.0 * R), s = size / K.size, sq = Math.sqrt(R), a0 = Math.random() * TAU;
  for (let i = 0; i < n; i++) {
    const a = a0 + (i / n) * TAU + (Math.random() - 0.5) * 0.6, c = Math.cos(a), sn = Math.sin(a);
    const e = ents.add('mchunk', m.x + c * 0.4 * R, m.y + (0.6 + 0.6 * Math.random()) * R, m.z + sn * 0.4 * R, { s: s * (0.85 + 0.3 * Math.random()), yaw: Math.random() * TAU }); if (!e) break;
    e.mass = mass / n; e.chunk = true; e.born = G.t; e.tint = m.pal.glowHex; K.batch.mesh.setColorAt(e.slot, _col.set(m.pal.glowHex).lerp(_meat.set(m.palKey === 'ferrox' ? 0x17181a : 0x2a070b), 0.93)); K.batch.cdirty = true;
    const vy = 4.5 * sq + 0.5 + Math.random() * 2 * sq, v = (CMB.chunkThrow + 1.4 * Math.random()) * R / (vy / 12);   // lands chunkThrow..+1.4 radii away: out of the fallen monster's own reach
    ents.launch(e, c * v, vy, sn * v, 2 + Math.random() * 4); list.push(e);
  }
}
/** an empty mesh with the program of the torn pieces, so a world without other glowing kinds does not build it at the first bite */
export function warmChunks(ents) {
  const K = KINDS.mchunk; if (!K || !K.geo || !ents.glowMat) return; const o = new THREE.InstancedMesh(K.geo, ents.glowMat, 1); o.setColorAt(0, new THREE.Color(0xffffff)); o.count = 0; o.frustumCulled = false; o.receiveShadow = true; o.name = 'warm_chunk'; ents.group.add(o);
}
/** MELEE: n pieces torn off monster m at the world point (x, y, z), carrying `mass` together, size: their height in world units; (dx, dz): the way they fly. Same edible lumps as a knock-down's. Returns how many (the mass is split over them) */
export function dropPieces(G, m, mass, x, y, z, n, size, dx, dz) {
  const ents = G.ents, K = KINDS.mchunk; if (!ents || !K || !K.geo || !(mass > 0)) return 0; const list = worldList(G, '_chunks'); for (let i = list.length - 1; i >= 0; i--) if (!list[i].alive) list.splice(i, 1);
  n = Math.max(1, Math.min(n, CMB.chunkMax - list.length)); if (list.length >= CMB.chunkMax) return 0; const R = m.R, s = size / K.size, sq = Math.sqrt(R), a0 = Math.atan2(dz, dx); let k = 0;
  for (let i = 0; i < n; i++) {
    const a = a0 + (n > 1 ? (i / (n - 1) - 0.5) * 1.8 : 0) + (Math.random() - 0.5) * 0.7, c = Math.cos(a), sn = Math.sin(a), g = ents.groundY(x, z), e = ents.add('mchunk', x + c * 0.1 * R, Math.max(g, y - 0.4 * size), z + sn * 0.1 * R, { s: s * (n > 1 ? 0.75 + 0.5 * Math.random() : 1), yaw: Math.random() * TAU }); if (!e) break;
    e.mass = mass / n; e.chunk = true; e.torn = true; e.born = G.t; e.tint = m.pal.glowHex; K.batch.mesh.setColorAt(e.slot, _col.set(m.pal.glowHex).lerp(_meat.set(m.palKey === 'ferrox' ? 0x17181a : 0x24060a), 0.975)); /* BODY: a lump of flesh with a glow in it, not a lamp */ K.batch.cdirty = true; const vy = 2.6 * sq * (0.8 + 0.5 * Math.random()) + 0.3, v = (0.9 + 0.8 * Math.random()) * R / (vy / 6);
    ents.launch(e, c * v, vy, sn * v, 2 + Math.random() * 4); list.push(e); k++;
  }
  if (k && k < n) for (let i = list.length - k; i < list.length; i++) list[i].mass = mass / k; return k;
}
/** remove stale chunks (called about once a second) */
export function tickChunks(G) {
  const list = worldList(G, '_chunks'); if (!list.length) return;
  for (let i = list.length - 1; i >= 0; i--) { const e = list[i]; if (!e.alive) { list.splice(i, 1); continue; } if (G.t - e.born > CMB.chunkLife && !e.phys) { G.fx.glow(e.x, e.y + e.size * 0.4, e.z, e.size * 1.5, 0.4, e.tint, 1.2); G.ents.remove(e); list.splice(i, 1); } }
}
