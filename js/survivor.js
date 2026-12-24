// SURVIVAL mode: the player is one person in the city while CPU monsters grow and fight. The survivor is a Monster object (flag `human`)
// so the camera, HUD, hazards, swallowing and every attack that loops over game.monsters reach it unchanged; this module replaces its
// body (a jointed person, not a monster model), its movement (jog / sprint with stamina / jump / dive-roll), its damage and its death.
import * as THREE from 'three';
import { clamp, lerp, damp, dampAngle, TAU, skR } from './util.js';
import { SEA } from './world.js';
import { KIND_LIST } from './kinds.js';
import { furnCollide } from './indoor.js';   // ---- HOUSE ----
import { ESC } from './escape.js';   /* the search, the flares, the car alarms, the manholes */

export const HUMAN_H = 1.75;                 // metres
export const HUMAN_R = 0.76;                 // monster-equivalent radius of a person (a monster stands ~2.3 R tall)
const CROUCH = 1.9, CRAWL = 0.95, RUN = 4.3, SPRINT = 7.6, SWIM = 1.7, ACC = 11, G_ACC = 20, JUMP_V = 5.6, DIVE_V = 9.5, DIVE_T = 0.46, DIVE_CD = 1.3, RAD = 0.3;

export const LOOKS = {
  hoodie: { name: 'Hoodie', top: 0xe8692a, legs: 0x2b3b5c, shoes: 0xf1f1f1, hair: 0x2a1c12, skin: 0xc98d62, cap: null },
  jacket: { name: 'Jacket', top: 0x3f6b3a, legs: 0x3a2e27, shoes: 0x3a2618, hair: 0x6b4a2a, skin: 0xe9b98f, cap: null },
  hivis: { name: 'Hi-vis', top: 0xd8f03a, legs: 0x1f2a3a, shoes: 0x2a2018, hair: 0x15110e, skin: 0x8a583a, cap: 0xf0a020 },
  suit: { name: 'Office', top: 0x2a2f3a, legs: 0x22262e, shoes: 0x141414, hair: 0xc9a24e, skin: 0xf3cfa9, cap: null, shirt: 0xf4f4f0 },
};

// ------------------------------------------------------------------------------------------------
// the body: a small rig of capsules with shoulder / elbow / hip / knee pivots, animated in code
function buildBody(look) {
  const L = LOOKS[look] || LOOKS.hoodie, H = HUMAN_H / 1.75;
  const mat = (c, r = 0.75) => new THREE.MeshStandardMaterial({ color: c, roughness: r, metalness: 0 });
  const mSkin = mat(L.skin, 0.62), mTop = mat(L.top, 0.85), mLegs = mat(L.legs, 0.9), mShoe = mat(L.shoes, 0.6), mHair = mat(L.hair, 0.95), mEye = mat(0x111111, 0.3), mWhite = mat(0xf4f4f0, 0.5);
  const geos = [], mats = [mSkin, mTop, mLegs, mShoe, mHair, mEye, mWhite];
  const cap = (r, len, m, seg = 10) => { const g = new THREE.CapsuleGeometry(r, len, 4, seg); geos.push(g); const o = new THREE.Mesh(g, m); o.castShadow = true; o.receiveShadow = true; return o; };
  const sph = (r, m, ws = 14, hs = 10) => { const g = new THREE.SphereGeometry(r, ws, hs); geos.push(g); const o = new THREE.Mesh(g, m); o.castShadow = true; return o; };
  const box = (x, y, z, m) => { const g = new THREE.BoxGeometry(x, y, z); geos.push(g); const o = new THREE.Mesh(g, m); o.castShadow = true; return o; };
  const grp = () => new THREE.Group();
  const rig = grp(), pelvis = grp(); pelvis.position.y = 0.94 * H; rig.add(pelvis);
  const hipBlock = box(0.3 * H, 0.16 * H, 0.18 * H, mLegs); hipBlock.position.y = 0.0; pelvis.add(hipBlock);
  const spine = grp(); spine.position.y = 0.06 * H; pelvis.add(spine);
  const torso = cap(0.155 * H, 0.3 * H, mTop, 12); torso.scale.set(1.08, 1, 0.72); torso.position.y = 0.25 * H; spine.add(torso);
  if (L.shirt) { const v = box(0.09 * H, 0.2 * H, 0.02 * H, mWhite); v.position.set(0, 0.36 * H, 0.112 * H); spine.add(v); }
  const neck = cap(0.05 * H, 0.05 * H, mSkin, 8); neck.position.y = 0.5 * H; spine.add(neck);
  const head = grp(); head.position.y = 0.6 * H; spine.add(head);
  const skull = sph(0.112 * H, mSkin, 18, 14); skull.scale.set(0.92, 1.06, 1); head.add(skull);
  const hair = sph(0.118 * H, mHair, 18, 10); hair.scale.set(0.95, 0.82, 1.02); hair.position.set(0, 0.035 * H, -0.018 * H); head.add(hair);
  if (L.cap) { const c = cap(0.115 * H, 0.0, mat(L.cap, 0.8), 12); c.scale.set(1, 0.42, 1.02); c.position.set(0, 0.07 * H, -0.005 * H); head.add(c); const b = box(0.15 * H, 0.012 * H, 0.1 * H, mat(L.cap, 0.8)); b.position.set(0, 0.06 * H, 0.1 * H); head.add(b); }
  for (const s of [-1, 1]) { const e = sph(0.016 * H, mEye, 8, 6); e.position.set(s * 0.04 * H, 0.01 * H, 0.1 * H); head.add(e); const ear = sph(0.022 * H, mSkin, 8, 6); ear.scale.set(0.5, 1, 0.8); ear.position.set(s * 0.104 * H, 0, 0); head.add(ear); }
  const nose = sph(0.018 * H, mSkin, 8, 6); nose.scale.set(0.8, 1, 1.2); nose.position.set(0, -0.012 * H, 0.11 * H); head.add(nose);
  const limb = (parent, x, y, r1, l1, r2, l2, m1, m2, endFn) => {   // two-segment limb hanging down from a pivot
    const a = grp(); a.position.set(x, y, 0); parent.add(a); const up = cap(r1, l1, m1); up.position.y = -l1 / 2 - r1 * 0.4; a.add(up);
    const b = grp(); b.position.y = -l1 - r1 * 0.5; a.add(b); const lo = cap(r2, l2, m2); lo.position.y = -l2 / 2 - r2 * 0.3; b.add(lo);
    const end = endFn(); end.position.y = -l2 - r2 * 0.6; b.add(end); return { a, b, end };
  };
  const arms = [-1, 1].map((s) => limb(spine, s * 0.2 * H, 0.43 * H, 0.052 * H, 0.2 * H, 0.045 * H, 0.18 * H, mTop, L.shirt ? mTop : mSkin, () => { const h = sph(0.045 * H, mSkin, 10, 8); h.scale.set(0.8, 1.1, 0.9); return h; }));
  const legs = [-1, 1].map((s) => limb(pelvis, s * 0.088 * H, -0.04 * H, 0.072 * H, 0.32 * H, 0.06 * H, 0.32 * H, mLegs, mLegs, () => { const g = grp(); const f = box(0.1 * H, 0.07 * H, 0.24 * H, mShoe); f.position.set(0, -0.005 * H, 0.05 * H); g.add(f); return g; }));
  return { rig, pelvis, spine, head, arms, legs, geos, mats };
}

/** a fake monster model: the interface the rest of the game reads (group, parts.head, mouth, form, flash, U, setAttachLod, dispose) */
export function humanModel(look) {
  const B = buildBody(look), holder = new THREE.Group(); B.rig.scale.setScalar(1 / HUMAN_R); holder.add(B.rig);   // the holder is scaled by R (applyTransform): the rig undoes it
  const U = { uGlowAmt: { value: 0 }, uFlash: { value: 0 }, uTime: { value: 0 } };
  return { human: true, B, group: holder, root: B.rig, parts: { head: B.head }, mats: B.mats, U, rim: U, form: 0, m: 0, flash: 0, pulse: 0, mouth: { y: 1.5 / HUMAN_R, z: 0.12 / HUMAN_R }, setM() {}, setAttachLod() {}, dispose() { for (const g of B.geos) g.dispose(); for (const m of B.mats) m.dispose(); } };
}

export const HUMAN_PAL = { key: 'human', name: 'You', title: 'Survivor', ui: '#ffcf6a', glowHex: 0xffcf6a, forms: ['Survivor', 'Survivor', 'Survivor', 'Survivor'], colors: { skin: '#7a5236', glow: '#ffcf6a' } };

// ------------------------------------------------------------------------------------------------
/** pick a sidewalk spot inland: a live civilian's position (always walkable), not too close to the coast where the monsters land */
export function survivorSpawn(G, rnd = Math.random) {
  const W = G.world, C = G.city, cx = C.center ? C.center.x : 0, cz = C.center ? C.center.z : 0, pts = [];
  for (const k of KIND_LIST) if (k.group === 'person' && k.batch) for (const e of k.batch.list) if (e.alive && !e.abs && !e.indoor) pts.push(e);
  let best = null, bs = -1e9;
  for (let i = 0; i < Math.min(160, pts.length * 2); i++) { const e = pts[(rnd() * pts.length) | 0]; if (!e) continue; const a = Math.atan2(e.z, e.x), coast = W.coastR(a), r = Math.hypot(e.x, e.z), da = G.spawnAngles && G.spawnAngles.length > 1 ? Math.abs(Math.atan2(Math.sin(a - G.spawnAngles[1]), Math.cos(a - G.spawnAngles[1]))) : 0, s = -Math.abs(r / coast - 0.58) * 100 - 45 * Math.max(0, da - 0.25) /* within a minute's walk of the shore where the first one lands: from the far side it took two */ - Math.hypot(e.x - cx, e.z - cz) * 0.02 + rnd() * 6; if (s > bs && W.heightAt(e.x, e.z) > SEA + 0.3) { bs = s; best = e; } }
  if (best) return { x: best.x + 0.6, z: best.z + 0.6 };
  return { x: cx + 20, z: cz + 20 };
}

/** turn a freshly made Monster into the survivor */
export function makeHuman(m, cfg) {
  const G = m.game; m.human = true; m.pal = HUMAN_PAL; m.palKey = 'human'; m.name = 'You';
  m.intro = 0; m.invuln = 2.5; m.hp = 1; m.stamina = 1; m.winded = 0; m.diveT = 0; m.diveCd = 0; m.dead = 0; m.dist = 0; m.close = 0; m._closeT = 0; m.lvl.breath = 1; m.lvl.stomp = 1; m.lvl.dash = 0; m.heat = 1; m.crouch = 0; m.crouchTog = false;
  m.cdMax.stomp = 0.6; m.cdMax.bite = DIVE_CD; m.y = Math.max(m.ground(m.x, m.z, 50), SEA - 1.2); m.yaw = m.yaw || 0;
  m.humanTick = (dt) => tick(m, dt);
  m.cast = (id) => { if (id === 'stomp') return jump(m); if (G.escape && G.escape.solo) { if (id === 'whirl') return G.escape.use(); if (id === 'roar') return G.escape.flare(); } if (id === 'dash') return false; /* Shift is the sprint key; pad B and the touch dash slot crouch (tick reads them) */ return dive(m); };
  m.bite = () => { dive(m); };
  m.hurt = (src, amount, kind, dx, dz, hpAmt) => hurtHuman(m, src, amount, kind, dx, dz, hpAmt);
  m.stunFor = (t) => { if (m.invuln > 0 || m.dead || m.ko) return; m.stun = Math.max(m.stun, Math.min(t, 1.2)); };
  return m;
}

function jump(m) { if (m.air || m.stun > 0 || m.dead || m.ko || m.cd.stomp > 0 || m.diveT > 0) return false; m.vy = m.inWater ? 3 : JUMP_V; m.air = true; m.cd.stomp = m.cdMax.stomp; m.y += 0.02; return true; }
function dive(m) {
  if (m.dead || m.ko || m.stun > 0 || m.diveCd > 0 || m.inWater) return false;
  let dx = m.in.x, dz = m.in.z; const l = Math.hypot(dx, dz); if (l < 0.2) { dx = Math.sin(m.yaw); dz = Math.cos(m.yaw); } else { dx /= l; dz /= l; }
  m.diveT = DIVE_T; m.diveCd = DIVE_CD; m.cd.bite = DIVE_CD; m.diveX = dx; m.diveZ = dz; m.yaw = Math.atan2(dx, dz); m.invuln = Math.max(m.invuln, 0.38); m.stamina = Math.max(0, m.stamina - 0.12); return true;
}

function hurtHuman(m, src, amount, kind, dx = 0, dz = 0, hpAmt = -1) {
  const G = m.game; if (!m.alive || m.dead || m.invuln > 0) return 0;
  if (m.ko && m.onKoHit) return m.onKoHit(src, kind, dx, dz);   /* co-op: already down (js/coop.js) */
  const mon = !!(src && src !== m && src.cd && src.lvl);
  let loss;
  if (mon) {
    const rel = amount / Math.max(1e-6, src.mass), small = clamp(src.R / (1.6 * HUMAN_R), 0.25, 1);   // a monster no bigger than you nips; a giant kills
    loss = (kind === 'breath' ? clamp(rel * 30, 0, 0.12) : kind === 'bite' ? 0.75 : clamp(0.3 + rel * 6, 0.3, 0.85)) * small;
  } else if (hpAmt >= 0) loss = Math.min(0.9, hpAmt * 1.35);
  else loss = 0.3;
  if (!mon && kind !== 'breath') { if (m.envInv > 0) return 0; m.envInv = kind === 'roadkill' ? 2.5 : 0.5; if (kind === 'roadkill') loss = Math.min(loss, 0.5); /* one car throws you aside; it used to run you over twice in half a second, from full health to dead */ }
  m.hp = Math.max(0, m.hp - loss); m.hit = 1; m.lastHurt = G.t;
  const d = Math.hypot(dx, dz); if (d > 0 && kind !== 'breath') { const k = 3 + 9 * loss; m.kx += (dx / d) * k; m.kz += (dz / d) * k; if (loss > 0.25) { m.vy = Math.max(m.vy, 2.5 + 3 * loss); m.air = true; m.stun = Math.max(m.stun, 0.35 + loss); } }
  if (G.t - (m._hurtSfx || -9) > 0.35) { m._hurtSfx = G.t; G.sfx('hit', m.x, m.z, clamp(0.4 + loss, 0.4, 1), 1); }
  G.fx.addShake(Math.min(0.6, 0.15 + loss)); const f = G.hud && G.hud.feel; if (f && f.haptic) f.haptic(30);
  if (m.hp <= 0 && !(m.onLethal && m.onLethal(src, kind))) die(m, src, kind);   /* co-op: a lethal hit (not a swallow) knocks you down instead (js/coop.js) */
  return loss > 0 ? loss : 1e-9;
}

export function die(m, src, kind) {
  if (m.dead) return; m.dead = 1.6; m.in.x = m.in.z = 0;
  const who = src && src.name && src !== m ? src.name : null;
  m.deathMsg = who ? ({ breath: `${who}'s breath burned you down.`, stomp: `${who} stomped you flat.`, bite: `${who} bit you.`, whirl: `${who}'s tail swept you away.`, ram: `${who} ran you over.` })[kind] || `${who} got you.` : ({ shell: 'Caught in the crossfire.', blast: 'Caught in the blast.', nuke: 'Vaporised by an atomic blast.', debris: 'Crushed by falling debris.', crush: 'Crushed under the rubble.', roadkill: 'Hit by a car.' })[kind] || 'You did not make it.';
}

// ------------------------------------------------------------------------------------------------
function tick(m, dt) {
  const G = m.game; if (!m.alive) return; if (m.tickHook && m.tickHook(dt)) return;   /* co-op: the teammate follows the other PC; a survivor aboard rides the helicopter */
  m.anim.t += dt; m.stun = Math.max(0, m.stun - dt); m.invuln = Math.max(0, m.invuln - dt); m.envInv = Math.max(0, (m.envInv || 0) - dt); m.hit = Math.max(0, m.hit - dt * 2.4);
  for (const k in m.cd) if (m.cd[k] > 0) m.cd[k] -= dt; m.diveCd = Math.max(0, m.diveCd - dt);
  if (m.dead) { m.dead -= dt; if (m.dead <= 0) { m.alive = false; } m.vx = damp(m.vx, 0, 6, dt); m.vz = damp(m.vz, 0, 6, dt); }
  if (G.t - m.lastHurt > 6 && m.hp > 0 && !m.dead && !m.ko) m.hp = Math.min(1, m.hp + 0.035 * dt);   // catch your breath: slow recovery out of trouble
  // input
  let ix = m.in.x, iz = m.in.z; const il = Math.hypot(ix, iz); if (il > 1) { ix /= il; iz /= il; }
  const can = !m.dead && m.stun <= 0, sprintKey = !!(G.keys.ShiftLeft || G.keys.ShiftRight || m.in.breath);
  const local = m === G.player, pd = local && G.pad && G.pad.on ? G.pad : null, crouchIn = local && !!(G.keys.KeyC || (pd && pd.down(1)) || m.crouchTog), crouching = crouchIn && can && !m.ko && !m.air && !m.inWater && m.diveT <= 0;   /* ---- HOUSE ---- crouch is a control (hold C / pad B, touch toggle), never automatic: low enough to hide behind a counter, a sofa or a car (sees() aims at the head) */
  m.crouch = damp(m.crouch || 0, crouching ? 1 : 0, crouching ? 9 : 12, dt);
  const sprint = can && !m.ko && !crouchIn && sprintKey && il > 0.2 && !m.inWater && m.winded <= 0 && m.stamina > 0.02;
  if (sprint) { m.stamina = Math.max(0, m.stamina - dt * 0.2); if (m.stamina <= 0.02) m.winded = 1.6; } else { m.winded = Math.max(0, m.winded - dt); m.stamina = Math.min(1, m.stamina + dt * (il > 0.2 ? 0.1 : 0.17)); }
  m.heat = m.stamina; m.heatLock = m.winded; m.breathOn = false;   // the touch SPRINT button's ring shows the stamina
  let sp = m.ko ? CRAWL : (m.inWater ? SWIM : sprint ? SPRINT : RUN) * (m.hp < 0.35 ? 0.8 : 1);   /* co-op: downed, you can only crawl */
  if (crouching) sp = Math.min(sp, lerp(RUN, CROUCH, m.crouch));   /* ---- HOUSE ---- creeping */
  if (!can) { ix = iz = 0; }
  let tvx = ix * sp, tvz = iz * sp;
  if (m.diveT > 0) { m.diveT -= dt; const u = 1 - m.diveT / DIVE_T; tvx = m.diveX * DIVE_V * (1 - 0.5 * u); tvz = m.diveZ * DIVE_V * (1 - 0.5 * u); m.vx = tvx; m.vz = tvz; }
  else { const a = m.air ? 2.5 : il > 0.05 ? ACC : ACC * 1.3; m.vx = damp(m.vx, tvx, a, dt); m.vz = damp(m.vz, tvz, a, dt); }
  m.kx = damp(m.kx, 0, 4, dt); m.kz = damp(m.kz, 0, 4, dt);
  const spd = Math.hypot(m.vx, m.vz);
  if (spd > 0.4 && can && m.diveT <= 0) m.yaw = dampAngle(m.yaw, Math.atan2(m.vx, m.vz), 14, dt);
  const p = { x: m.x + (m.vx + m.kx) * dt, z: m.z + (m.vz + m.kz) * dt };
  G.city.collide(p, RAD, m.y + 0.25, m.y + HUMAN_H * 0.95);
  if (furnCollide(G, p, RAD, m.y)) G.city.collide(p, RAD, m.y + 0.25, m.y + HUMAN_H * 0.95);   /* ---- HOUSE ---- furniture blocks (and the walls still win) */
  m.collideEntities(p, 0);
  for (const o of G.monsters) { if (o === m || !o.alive || o.intro > 0) continue; const dx = p.x - o.x, dz = p.z - o.z, d = Math.hypot(dx, dz) || 0.01, rr = 0.48 * o.R + RAD; if (d < rr && m.y < o.y + 1.6 * o.R) { p.x = o.x + dx / d * rr; p.z = o.z + dz / d * rr; } }
  const lim = G.world.limit ?? 1085, dd = Math.hypot(p.x, p.z); if (dd > lim) { p.x *= lim / dd; p.z *= lim / dd; }
  m.dist += Math.hypot(p.x - m.x, p.z - m.z); m.x = p.x; m.z = p.z;
  // height: ground, stairs onto low ledges, water
  const g = m.ground(m.x, m.z, m.y + 0.5); m.groundY = g; const depth = Math.max(0, SEA - g); m.inWater = depth > 1.1; m.wading = clamp((depth - 0.3) / 0.9, 0, 1);
  const floorY = m.inWater ? SEA - 1.25 : g;
  if (m.air || m.vy > 0 || m.y > floorY + 0.35) { m.vy -= G_ACC * dt; m.y += m.vy * dt; m.air = true; if (m.y <= floorY) { m.y = floorY; if (m.vy < -9 && !m.inWater) hurtHuman(m, null, 0, 'fall', 0, 0, clamp((-m.vy - 9) * 0.08, 0, 0.8)); m.vy = 0; m.air = false; } }
  else { m.air = false; m.vy = 0; m.y += (floorY - m.y) * (1 - Math.exp(-25 * dt)); }
  if (m.inWater) m.y = Math.max(m.y, SEA - 1.25);
  // danger: close calls and the hush of a giant nearby
  m._closeT -= dt; if (m._closeT <= 0) { m._closeT = 0.5; let near = 0; for (const o of G.monsters) { if (o === m || !o.alive || o.intro > 0) continue; const d = Math.hypot(o.x - m.x, o.z - m.z) - 0.5 * o.R; if (d < 2.5 + 0.6 * o.R && o.R > 1.3 * HUMAN_R) near = 1; } if (near && !m._near) m.close++; m._near = near; }
  if (m.in.bite) { m.in.bite = false; dive(m); }
  if (local) quake(G, m);   /* ---- HOUSE ---- the ground shakes under nearby monsters */
  animate(m, dt, spd, sprint);
  m.updateMouth(); m.applyTransform();
}

/* ---- HOUSE ---- ground shake felt by the survivor: a thump for every footfall of a monster nearby (stronger the closer and bigger it is) and a low rumble while one is right on top of you.
   Footfalls are read from Monster.footsteps' step counter (stepPh). Capped; FX.addShake is scaled down by the feel layer under prefers-reduced-motion. */
function quake(G, m) {
  if (m.dead || !G.fx) return; let rum = 0;
  for (const o of G.monsters) {
    if (o === m || o.human || !o.alive || o.intro > 0 || o.swallowed) continue; const f = o.stepPh, seen = o._qPh; o._qPh = f;
    const d = Math.max(0, Math.hypot(o.x - m.x, o.z - m.z) - 0.5 * o.R), reach = 12 + 8 * o.R, p = 1 - d / reach; if (p <= 0 || o.R < HUMAN_R) continue;
    const big = clamp((o.R - 1) / 6, 0.1, 1.3);
    if (seen !== undefined && f !== seen && !o.air && Math.hypot(o.vx || 0, o.vz || 0) > 1.5 * Math.max(0.2, skR(o.R))) G.fx.addShake(Math.min(0.6, 0.12 + 0.55 * big * p * p));
    const near = 2 + 2.5 * o.R; if (d < near) rum = Math.max(rum, big * (1 - d / near));
  }
  if (rum > 0.02) G.fx.addShake(Math.min(0.25, 0.25 * rum));
}

export function animate(m, dt, spd, sprint) {
  const B = m.model.B, a = m.anim; if (!B) return;
  const run = clamp(spd / SPRINT, 0, 1), moving = spd > 0.3 && !m.air;
  a.phase = (a.phase || 0) + dt * (moving ? 2.2 + spd * 1.35 : 0); const ph = a.phase, sw = Math.sin(ph), cw = Math.cos(ph);
  const amp = moving ? lerp(0.35, 1.05, run) : 0; a.amp = damp(a.amp || 0, amp, 10, dt); const A = a.amp;
  const swim = m.inWater && !m.ko, air = m.air && !swim, crawl = !!(m.ko || m.koDead);   /* co-op: downed = prone, crawling */
  for (let i = 0; i < 2; i++) {
    const s = i ? 1 : -1, leg = B.legs[i], arm = B.arms[i], q = s * sw;
    leg.a.rotation.x = air ? (i ? -0.7 : 0.35) : -q * A * 0.9; leg.b.rotation.x = air ? 0.9 : Math.max(0, (s * cw) * A * 1.25) + 0.08 * A;
    arm.a.rotation.x = air ? -1.9 : swim ? -2.6 + Math.sin(ph * 1.2 + i * Math.PI) * 1.1 : q * A * 0.95; arm.a.rotation.z = s * (air ? 0.5 : 0.12 + 0.06 * A); arm.b.rotation.x = air ? -0.3 : -(0.25 + 0.95 * A * (0.5 + 0.5 * Math.max(0, -q)));
  }
  if (crawl) for (let i = 0; i < 2; i++) { const s = i ? 1 : -1, q = Math.sin(ph * 0.8 + i * Math.PI) * Math.min(1, A * 2 + (m.koDead ? 0 : 0.15)), leg = B.legs[i], arm = B.arms[i]; arm.a.rotation.x = -2.5 + q * 0.6; arm.a.rotation.z = s * 0.35; arm.b.rotation.x = -0.5 - 0.4 * Math.max(0, q); leg.a.rotation.x = 0.1 + q * 0.35; leg.b.rotation.x = 0.35 + 0.5 * Math.max(0, -q); }
  const lean = crawl ? -0.25 : swim ? 1.1 : air ? 0.15 : 0.1 + 0.35 * run * (sprint ? 1 : 0.7);
  B.spine.rotation.x = damp(B.spine.rotation.x, lean, 10, dt); B.spine.rotation.y = sw * 0.12 * A; B.pelvis.position.y = 0.94 * (HUMAN_H / 1.75) + Math.abs(cw) * 0.05 * A - (swim ? 0.7 : 0);
  B.head.rotation.x = crawl ? -0.7 : -lean * 0.6;
  { const c = m.crouch || 0; if (c > 0.01 && !crawl && !m.dead && m.diveT <= 0) { const w = moving ? clamp(spd / CROUCH, 0, 1) : 0; for (let i = 0; i < 2; i++) { const s = i ? 1 : -1; B.legs[i].a.rotation.x = lerp(B.legs[i].a.rotation.x, -1.3 + i * 0.25 * (1 - w) - s * sw * 0.55 * w, c); B.legs[i].b.rotation.x = lerp(B.legs[i].b.rotation.x, 2.15 - i * 0.3 * (1 - w) - 0.35 * w + Math.max(0, s * cw) * 0.5 * w, c); B.arms[i].a.rotation.x = lerp(B.arms[i].a.rotation.x, -0.55, c); B.arms[i].b.rotation.x = lerp(B.arms[i].b.rotation.x, -0.9, c); } B.pelvis.position.y -= 0.42 * c * (HUMAN_H / 1.75); B.spine.rotation.x = lerp(B.spine.rotation.x, 0.42, c); B.head.rotation.x = lerp(B.head.rotation.x, -0.3, c); } }   /* ---- HOUSE ---- crouch */
  // the dive is a forward roll; a knock-down / death lays the body flat
  let rx = 0; if (crawl) rx = Math.PI / 2 * 0.94; else if (m.diveT > 0) rx = (1 - m.diveT / DIVE_T) * TAU; else if (m.dead) rx = -Math.min(1, (1.6 - m.dead) / 0.45) * Math.PI / 2; else if (m.stun > 0) rx = -0.35;
  const c = 0.5; if (m.diveT > 0) { B.rig.rotation.x = rx; B.rig.position.set(0, c - c * Math.cos(rx), -c * Math.sin(rx)); } else { B.rig.rotation.x = damp(B.rig.rotation.x % TAU, rx, 12, dt); B.rig.position.set(0, crawl ? 0.2 : m.dead ? 0.1 : 0, damp(B.rig.position.z, crawl ? -1.15 : 0, 8, dt)); }   /* the roll turns about the waist, not the feet */
}

// ------------------------------------------------------------------------------------------------
/** monsters notice the survivor: a monster that could swallow you and comes near may turn and hunt you for a few seconds */
/* SURVIVAL AI: monsters are not generally interested in a person. One notices you only when
   - it can swallow you and is still small enough that a person is worth a meal (R <= SV_EARLY_R),
   - you are in front of it, inside its sight range,
   - and nothing solid (a building, a hill) stands between its eyes and you.
   Then it may come for you (chance from the aggression setting). It chases where it LAST SAW you: lose its sight and it searches that spot, then gives up.
   Only a monster that is hunting you can swallow you; stomps, breath, bodies and traffic stay dangerous by accident. */
export const SV_EARLY_R = 8;
export function sees(G, o, h) {
  const ex = o.x, ez = o.z, ey = o.y + 1.9 * o.R, tx = h.x, tz = h.z, ty = h.y + 1.45 - 0.55 * (h.crouch || 0) /* ---- HOUSE ---- ducking */, dx = tx - ex, dz = tz - ez, d = Math.hypot(dx, dz) || 0.01;
  const fy = o.faceYaw ?? o.yaw, ang = Math.abs(Math.atan2(Math.sin(Math.atan2(dx, dz) - fy), Math.cos(Math.atan2(dx, dz) - fy)));
  if (ang > 1.25 && d > 0.9 * o.R + 1.5) return false;   /* behind it: unseen, unless practically under its nose */
  const city = G.city, world = G.world, a0 = Math.min(0.9, (0.8 * o.R) / d), a1 = Math.max(a0, 1 - 0.7 / d), n = Math.max(2, Math.ceil(d * (a1 - a0) / 1.25));
  if (city && city.rayBlocked) { const s0 = Math.min(a0, (0.25 * o.R) / d), b1 = Math.max(s0, 1 - 0.32 / d), dy = ty - ey; if (city.rayBlocked(ex + dx * s0, ey + dy * s0, ez + dz * s0, ex + dx * b1, ey + dy * b1, ez + dz * b1)) return false; }   /* ---- HOUSE ---- exact walls / floors / tall furniture: the samples below stepped over most 0.25 m walls */
  for (let i = 0; i <= n; i++) { const u = a0 + (a1 - a0) * i / n, x = ex + dx * u, z = ez + dz * u, y = ey + (ty - ey) * u;
    if (city && !city.rayBlocked && city.solidAt && city.solidAt(x, y, z)) return false;   /* ---- HOUSE ---- rayBlocked above is exact (and lets the sight line through window panes); a point sample inside a glazed wall would not */
    if (world && world.heightAt && world.heightAt(x, z) > y + 0.3) return false; }
  return true;
}
export function survivalAI(G, dt) {
  if (G.net && G.net.guest) return;   /* online co-op: the host's PC runs every monster (js/coop.js) */
  const hs = (G.coop ? G.coop.targets() : [G.player]).filter((x) => x && x.human && x.alive && !x.dead && !x.aboard); if (!hs.length) return;   /* co-op: either survivor (not one already aboard the helicopter) */
  G._svT = (G._svT || 0) - dt; const think = G._svT <= 0; if (think) G._svT = 0.25;
  const aggr = clamp(+G.cfg.aggr || 0.5, 0, 1), grace = G.elapsed < (G.cfg.truce ?? 40); if (think && G.escape) G.escape.think(hs, 0.25, !grace);   /* same clock as the HUD's 'MONSTERS HUNT IN' (showdownTime) */
  const loudOf = (x) => { const mv = Math.hypot(x.vx || 0, x.vz || 0); return x.ko ? 1.35 : mv > 5 ? 1.2 : (x.crouch || 0) > 0.5 ? (mv < 0.5 ? 0.55 : 0.65) : mv < 0.5 ? 0.75 : 1; };   /* a sprinting figure catches the eye, a still one does not, a crouching one even less; a downed one (co-op) cries out */
  for (const o of G.monsters) {
    if (o.human || !o.alive || o.intro > 0 || !o.brain) continue;
    const B = o.brain, canEat = o.R >= 1.3 * HUMAN_R, early = o.R <= (G.escape ? ESC.hard : SV_EARLY_R), range = (x) => Math.min(80, (22 + 5 * o.R) * (0.7 + 0.6 * aggr)) * loudOf(x);
    if (B.prey && B.prey.human && !hs.includes(B.prey)) { B.prey = null; B.huntT = 0; }   /* its prey is gone (eaten, aboard): forget it */
    const h = B.prey && B.prey.human ? B.prey : null, hunting = !!h && B.huntT > G.t;
    // swallow: only a hunter that has reached you (mouth reach, a little generous so a lunge connects)
    if (hunting && canEat && !grace && !(B.stareT > G.t)) { const d = Math.hypot(h.x - o.x, h.z - o.z); if (d < 1.0 * o.R + 0.45 && h.y < o.y + 2.4 * o.R && h.invuln <= 0) { G.swallow(o, h); h.deathMsg = `${o.name} swallowed you whole.`; if (!G.coop) return; continue; } }
    if (!think) continue;
    if (grace || !canEat || (!early && !hunting)) { if (h) { B.prey = null; B.huntT = 0; } continue; }
    if (hunting) {
      const d = Math.hypot(h.x - o.x, h.z - o.z), vis = d < range(h) && !h.inside && sees(G, o, h);
      if (vis) { B.svX = h.x; B.svZ = h.z; B.svT = G.t; B.huntT = G.t + 4; }
      else { const ls = Math.hypot((B.svX ?? h.x) - o.x, (B.svZ ?? h.z) - o.z); if (ls < 0.8 * o.R + 1 || G.t - (B.svT || 0) > 5) { B.prey = null; B.huntT = 0; B.goal = null; B.goalT = 0; } else B.huntT = Math.max(B.huntT, G.t + 0.5); }
    } else if (B.mode === 'forage') {   /* the nearest visible survivor (a downed one counts as much nearer) */
      let best = null, bs = 1e9; for (const x of hs) { const d = Math.hypot(x.x - o.x, x.z - o.z), r = range(x); if (d < r && !x.inside && sees(G, o, x)) { const sc = d / r - (x.ko ? 0.5 : 0); if (sc < bs) { bs = sc; best = x; } } }
      if (best && Math.random() < aggr * (best.ko ? 0.9 : 0.5) * (B.sniff && !B.sniff.lure ? 1.6 : B.sniff ? 0.35 : Math.min(1, SV_EARLY_R / o.R)) /* one that is looking for you notices sooner; one that follows a noise later; a giant hardly */) { B.prey = best; B.svX = best.x; B.svZ = best.z; B.svT = G.t; B.huntT = G.t + 4; if (G.escape && !(G.t - (B.stareT || -99) < 12)) { B.stareT = G.t + ESC.stare; o.roarT = 1.1; G.sfx('roar', o.x, o.z, 0.8, o.R, o); } }
    }
  }
}
