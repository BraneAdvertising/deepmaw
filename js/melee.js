// MELEE (owner: the melee lane): the chomp. A bite with an opponent in reach is a lunge: whoever's mouth touches the other's body first sinks its teeth in, the two are tethered for one
// chomp (clamp, wrench, tear), a piece comes off, both recoil. Bite and damage follow the relative size. Both arriving together = the jaws clash.
//   Monster.bite -> tryBite (picks the skin point, starts the lunge)      Game.step -> meleeTick (after the monsters moved: states, tether, the exact contact pose)
//   js/melee_rig.js: skin points, mouth and hand solver     js/melee_pose.js: jaws, flinches     js/melee_eat.js: the consume     js/bitemarks.js: the marks
// The rules stay those of Monster.hurt (floors, PACE, invulnerability, the showdown). Online each PC runs the same clinch from the mirrored bite counter; every clinch ends by its own clock,
// so nobody can be left tethered, and the host's mass and health win as before.
import * as THREE from 'three';
import { clamp, lerp, angDiff, metres, smoothstep, TAU } from './util.js';
import { pvpOpen, PACE, wetReach, CELL_EAT_R } from './monster.js';
import { FH } from './building.js';
import { CMB, dropPieces, popBig } from './combat_core.js';
import { sitesOf, pickSite, sitePos, siteMat, aimMouth, aimHand, mouthPt, armReach, handPt, shift, REG, QUAD } from './melee_rig.js';
import { addMark, GORE } from './bitemarks.js';
import { tap } from './melee_grab.js';
import { hitStop, grabPrompt } from './melee_feel.js';
import { contacts, seaContacts } from './contact.js';
import { pickHold, holdZ, gripPose, throwPose, hurl } from './holds.js';
import { lockTick, lockStart, lockHands, lockEnd, canLock } from './clinch.js';
import { finishTick } from './finish.js';
import { wetHit, loose, blowFar, SET, setupBlow, blowStance, blowHands, land, jolt, skid } from './blows.js';   /* FIGHT: hands, skulls, and the answer of the body that is hit */
import { biteBody, siteBias, mayBehead, gripK, lost, headless, partHp } from './body.js';   /* BODY: pieces and limbs come off */

export const MEL = {
  bite: 0.045, power: 1.8, quick: 0.55, capMass: 2.2,   // mass a full chomp aims at: bite x power x (attacker mass, at most capMass x the victim's); a quick bite (no tether) takes this share
  clash: 0.3,            // both sides' damage when the jaws meet
  tie: 0.055,            // seconds between two arrivals that still count as together
  hold: [0.4, 2.3],      // seconds of the hold, smallest to largest body: a hatchling snaps, a titan tears
  wind: [0, 0.42],       // seconds the head draws back, jaws opening, before it lunges (the warning; time to get away)
  rec: [0.24, 0.95],     // recoil and chewing (no tether)
  heavy: 0.55,           // a titan's chomp is this much stronger: it bites less often
  tear: 0.7,             // share of the hold at which the piece comes off
  guard: 1.0,            // seconds after a chomp before the same victim can be tethered again (quick bites still land)
  victimK: 0.3,          // how much of its speed a victim of the attacker's size keeps
  cpu: { Easy: 0.03, Normal: 0.07, Hard: 0.13, Brutal: 0.17 },   // chance that a CPU monster tears itself loose from a chomp
  freeShare: 0.45,       // damage share of a chomp that was broken
  nip: 6,                // a small attacker latched onto a giant is not swallowed during its bite, once in this many seconds
  chunkQ: 0.55,          // from this size ratio on, pieces drop to the ground
};
/** species: teeth marks, how it wrenches (roll: death roll, side: sideways pull), number of bites in one chomp, how deep the jaws sink, jaw angle open / closed on the flesh, mouth width (R) */
export const SPEC = {
  deepmaw: { open: 66, shut: 24, roll: 0.62, side: 0.16, n: 1, sink: 0.42, wid: 0.27, f: 3.0 },
  gormaul: { open: 60, shut: 26, roll: 0.14, side: 0.34, n: 1, sink: 0.4, wid: 0.25, f: 1.4 },
  skritch: { open: 46, shut: 14, roll: 0.1, side: 0.07, n: 4, sink: 0.25, wid: 0.17, f: 4 },
  ferrox: { open: 55, shut: 30, roll: 0.0, side: 0.05, n: 1, sink: 0.12, wid: 0.2, f: 9 },
};
const _bs = { x: 0, z: 0 }, _t = new THREE.Vector3(), _n = new THREE.Vector3(), _d = new THREE.Vector3(), _a = new THREE.Vector3(), _b = new THREE.Vector3(), _c = new THREE.Vector3(), _p = { x: 0, z: 0 }, _inv = new THREE.Matrix4();
export const kzOf = (m) => { const k = m && m.model && m.model.kz; return k && k.cur && !k.dead ? k.cur : null; };
const melOf = (m) => m.mel || (m.mel = { on: false, ph: 0, t: 0, v: null, site: -1, quick: false, T0: 0, T1: 0, T2: 0, arr: 0, w: 0, gap: 0, dx: 0, dy: 0, dz: 0, fx: 0, fz: 1, amt: 0, torn: false, nib: 0, side: 1, clash: false, fin: false, sx: 0, sy: 0, sz: 0, jaw: 0, q: 1, k: 0, miss: false, pull: 0 });
export const REACH = 1, HOLD = 2, RECOIL = 3;
/** debug / tests */
export const melStats = { chomps: 0, quicks: 0, clashes: 0, misses: 0, beaten: 0, breaks: 0, maxGap: 0, lastGap: 0, pieces: 0 };

const big = (m) => clamp(Math.log2(1 + metres(m.R) / 3) / 4.5, 0, 1);   /* 0 a hatchling .. 1 a titan */
/** mass a bite of a at v aims to remove (before armour, floors): grows with the attacker's volume, never beyond capMass victims */
export function biteAmount(a, v, share = 1) { const x = MEL.bite * MEL.power * share * Math.min(a.mass, v.mass * MEL.capMass); return x / Math.min(1, PACE.dmgCapRatio * v.mass / Math.max(1, a.mass)); }   /* hurt() caps by the mass ratio once more: taken out here, so a bigger mouth never does less */
/** radius of the mark on the victim (its own R = 1) */
export const biteRadius = (a, v) => clamp((SPEC[a.palKey] || SPEC.deepmaw).wid * a.R / v.R, 0.045, 0.5);

/** Monster.bite: an opponent in reach in front -> lunge at it. False: nothing there (the plain snap at the air plays) */
export function tryBite(m) {
  const G = m.game; if (m.mel && m.mel.on) { if (!(m.isRemote || m.mel.ph === RECOIL && m.mel.t > 0.6 * m.mel.T2)) return true; end(m); }   /* still chewing: the next chomp waits */
if (!pvpOpen(G)) return false; const fx = Math.sin(m.yaw), fz = Math.cos(m.yaw); let v = null, bd = 1e9;
  for (const o of G.monsters) {
    if (o === m || !o.alive || o.intro > 0 || o.human || o.swallowed || o.caught) continue; const dx = o.x - m.x, dz = o.z - m.z, d = Math.hypot(dx, dz); if (d > 1.7 * m.R + 0.7 * o.R) continue; if ((m.subm || o.subm) && !wetReach(m, o, 1.7, 0.7)) continue;
    if ((dx * fx + dz * fz) / (d || 1) < 0.35) continue; if (d - 0.7 * o.R < bd) { bd = d - 0.7 * o.R; v = o; }
  }
  if (!v) return false; if (m.lock) { m.lockOut = m.lock; lockEnd(G, m.lock, 'off'); } start(m, v); return true;
}
function start(m, v) {
  const G = m.game, e = melOf(m), c = kzOf(v), S = SPEC[m.palKey] || SPEC.deepmaw; e.on = true; e.by = m; e.v = v; e.ph = REACH; e.t = 0; e.w = 0; e.torn = false; e.nib = 0; e.clash = false; e.miss = false; e.bl = null; e.px = undefined; e.hold = ''; e.lx = undefined; e.hx = undefined; e.gap = 0; e.q = m.R / v.R; e.fin = v.downed > 0; e.side = Math.random() < 0.5 ? -1 : 1; e.pull = 0; e.jaw = 0; e.lost = 0;
  const h = v.melV, held = h && h.on && h.v === v && !h.quick; e.quick = held || G.t < (v.melGuard || 0) || v.air || v.dashT > 0 || v.whirlT > 0 || v.invuln > 0; if (v.stompState) e.quick = true;
  const dx = v.x - m.x, dz = v.z - m.z, d = Math.hypot(dx, dz) || 1; e.fx = dx / d; e.fz = dz / d; e.site = c ? pickSite(c, m.mouthPos, m.R, v.R, m.y, e.fx, e.fz, v.downed > 0, 0.35 * Math.random(), ((h, w) => (i) => siteBias(v, c, i, m, h) + (w ? 1.5 * clamp((0.1 * v.R - sitePos(c, i, _t, _n).y) / v.R, 0, 2) : 0))(mayBehead(m, v), afloat(m) && afloat(v)))   /* two that swim at the surface bite what is above the water, where it can be seen */ : -1;
  site(e, _t, _n); const D = Math.max(0, _t.distanceTo(m.mouthPos) - 0.05 * m.R), b = big(m); e.sx = m.x; e.sz = m.z; e.y0 = m.yaw;
  e.big = b; e.TW = e.quick ? 0 : lerp(MEL.wind[0], MEL.wind[1], b * b); e.T0 = e.TW + clamp(D / (m.R * (9 - 5.5 * b)), 0.09, 0.44) + clamp(0.03 * (D / m.R - 4), 0, 0.2);   /* a small one darts in between the legs */ e.T1 = e.quick ? 0.2 + 0.2 * b : lerp(MEL.hold[0], MEL.hold[1], Math.pow(b, 1.25)) * (S.n > 1 ? 1.05 : 1); e.T2 = lerp(MEL.rec[0], MEL.rec[1], b) * (e.quick ? 0.6 : 1); e.arr = G.t + e.T0;
  /* the approach: between the straight line and the skin's own normal, so that the jaws close on the flank, not across it */
  const nh = Math.hypot(_n.x, _n.z); let ax = _t.x - m.x, az = _t.z - m.z, al = Math.hypot(ax, az) || 1; ax /= al; az /= al; if (nh > 0.2) { const k = 0.45 * nh; ax += -_n.x / nh * k; az += -_n.z / nh * k; al = Math.hypot(ax, az) || 1; ax /= al; az /= al; } e.fx = ax; e.fz = az;
  e.bl = null; const mixed = !e.quick && !!m.brain && !held && !m.akGuard && !!kzOf(m) && Math.random() < (SET[m.palKey] ? SET[m.palKey].mix : 0); if (e.quick || mixed) setupBlow(m, v, e); pickHold(m, v, e); if (e.hold === 'throw') e.T1 *= 1.3;
}
/** the point (and normal) on the victim's skin now */
export function site(e, p, n) {
  const v = e.v, c = kzOf(v); if (c && e.site >= sitesOf(c).n) e.site = -1; /* the victim grew into another form */ if (c && e.site >= 0) { sitePos(c, e.site, p, n); return; }
  const R = v.R; p.set(v.x - e.fx * 0.55 * R, v.y + Math.min(1.1 * R, Math.max(0.3 * R, 1.4 * e.by.R)), v.z - e.fz * 0.55 * R); if (n) n.set(-e.fx, 0, -e.fz);
}
function end(m) { const G = m.game, o = m._lkO; if (o && G.t - m._lkC < 1.6) { m._lkO = null; if (o.mel && o.mel.on) { o._lkO = null; end(o); /* properly: its victim stayed bitten and slow when no lock came of it */ } m.mel.on = false; if (!lockStart(G, m, o)) m.mel.on = true; }   /* two sets of jaws met: now shoulder against shoulder */ const e = m.mel; if (!e) return; if (e.v && e.v.melV === e) { e.v.melV = null; e.v.melK = 1; } e.on = false; e.ph = 0; e.w = 0; e.v = null; m.melK = 1; m.melSoft = m.game.t; }
/** leave every clinch m is part of (world change, removal) */
export function meleeClear(m) { if (m.mel && m.mel.on) end(m); if (m.melV) { const b = m.melV.by; if (b && b.mel && b.mel.on) end(b); m.melV = null; } m.melK = 1; }
/** 0..1: how hard two bodies push each other apart (Monster.update): not at all while one bites the other, easing back in afterwards so nothing jumps */
export function pushK(a, b) {
  const x = a.mel, y = b.mel; if (x && x.on && x.v === b && !x.miss) return 0; if (y && y.on && y.v === a && !y.miss) return 0; const t = a.game.t, s = Math.max(a.melWith === b ? a.melSoft ?? -9 : -9, b.melWith === a ? b.melSoft ?? -9 : -9); return clamp((t - s) / 0.9, 0.02, 1);
}
/** Monster.bite: held by a mouth, or its own bite still running -> not now (pressed while held: it bites back as soon as it is free) */
export function heldBite(m) {
  const e = m.mel, h = m.melV; if (m.game.t - (m.eatN ?? -9) < 0.08 && !m.isRemote) return true;   /* its mouth is full (js/melee_eat.js) */
  if (e && e.on && e.ph !== RECOIL && !m.isRemote) return true;
  if (h && h.on && h.v === m && !h.quick && h.ph === HOLD && !m.isRemote && m.R < 1.6 * h.by.R) { m._bq = m.game.t; tap(m.game, h); return true; } return false;
}
/** a small monster hanging on a giant with its teeth is out of the giant's mouth for that bite (Monster.swallowCheck) */
export function latched(o, by) { const e = o.mel; return !!(e && e.on && e.v === by && e.nipOk && e.ph !== RECOIL); }

// ------------------------------------------------------------------------------------------------ the clock: once per Game.step, after every monster has moved and posed
export function meleeTick(G, dt) {
  contacts(G, dt); seaContacts(G, dt); lockTick(G, dt); finishTick(G, dt);   /* FIGHT: bodies stop at each other; two that push lock up */
  const L = G.monsters; let n = 0; if (G._melTier !== G.tier) { G._melTier = G.tier; for (const m of L) meleeClear(m); }
  for (const m of L) { const e = m.mel; if (e && e.on) { n++; if (!m.alive || !e.v || !e.v.alive || e.v.swallowed || e.v.caught || m.caught || m.intro > 0 || !(dt >= 0) || G.ended && !e.v) { end(m); continue; } step(G, m, e, dt); } }
  for (const m of L) { if (m.jl) skid(G, m, dt); if (m.lock) lockHands(m); }
  if (!n) return; for (const m of L) { const e = m.mel; if ((e && e.on) || (m.melV && m.melV.on)) { m.applyTransform(); m.model.group.updateMatrixWorld(true); } }   /* the tether moved them after they were posed */
  for (const m of L) { const e = m.mel; if (e && e.on && e.v) contactPose(m, e); }
}
function step(G, m, e, dt) {
  const v = e.v, S = SPEC[m.palKey] || SPEC.deepmaw; e.t += dt; m.melWith = v;
  if (e.ph !== RECOIL && (m.stun > 0 || m.downed > 0 || m.nukeT > 0 || m.nukeFire > 0 || m.whirlT > 0)) { if (e.ph === HOLD) { melStats.breaks++; tear(G, m, e, 0.5); } recoil(m, e); }
  if (e.ph === REACH) {
    const u = clamp((e.t - e.TW) / (e.T0 - e.TW), 0, 1), wu = e.TW > 0 ? clamp(e.t / e.TW, 0, 1) : 1; e.w = u * u * (3 - 2 * u); e.back = e.TW > 0.02 ? smoothstep(0, 0.8, wu) * (1 - smoothstep(0, 0.45, u)) : 0; e.jaw = e.TW > 0.02 ? 0.35 * wu + 0.65 * smoothstep(0, 0.5, u) : smoothstep(0, 0.55, u); if (u > 0 || !(e.TW > 0.02)) stance(G, m, e, dt, 1 - Math.pow(1 - e.w, 0.6)); else { m.yaw += angDiff(m.yaw, Math.atan2(e.v.x - m.x, e.v.z - m.z)) * (1 - Math.exp(-5 * dt)); } m.melK = 0.35;
    if (e.t >= e.T0) {
      site(e, _t, _n); const far = _t.distanceTo(m.mouthPos); if (e.bl ? blowFar(m, e) : far > 1.75 * m.R + 0.25 * v.R) { e.miss = true; melStats.misses++; whyMiss(G, m, v); recoil(m, e); return; }   /* it got away: the jaws close on air */
      const y = v.mel; if (y && y.on && y.v === m && y.ph === REACH) { if (y.arr - e.arr < MEL.tie && e.arr - y.arr < MEL.tie) return clash(G, m, v, e, y); y.miss = true; melStats.beaten++; if (v.isPlayer) say(G, v, 'BEATEN TO IT'); recoil(v, y); }   /* both were biting: mine got there first */
      if (e.bl) strikeHome(G, m, e); else contact(G, m, e);
    }
  } else if (e.ph === HOLD && e.bl) { e.w = 1; m.melK = 0.15; if (!v.isRemote) { v.vx *= 0.7; v.vz *= 0.7; } if (e.t >= e.T1) { loose(m, e); if (e.bn < e.bN && v.alive && !(v.downed > 0)) { e.bs = -e.bs; e.ph = REACH; e.t = 0.35 * e.TW; e.hx = undefined; e.torn = false; e.arr = G.t + e.T0; } else recoil(m, e); }   /* a flurry: the other paw */
  } else if (e.ph === HOLD) {
    const u = clamp(e.t / e.T1, 0, 1); e.w = 1; if (!e.quick && (v.dashT > 0 || v.whirlT > 0 || v.stompState === 1)) { melStats.breaks++; tear(G, m, e, 0.6); recoil(m, e); return; }   /* it tears itself loose */
    if (e.free && !e.torn) { if (v.isPlayer) { e.n = Math.max(0, e.n - 0.5 * dt); G._clinchUI = true; grabPrompt(G, e.n / e.need); } if (v.isPlayer ? e.n >= e.need : e.esc > 0 && e.t >= e.esc) return broke(G, m, v, e); }
    /* the heaves: it sets its feet and hauls, two times or three, each to the other side; at the last one the piece comes off. e.hv 0..1 how far it has pulled, e.dv its change since the last step */
    { const N = e.quick ? 1 : e.big > 0.4 ? 3 : 2, x = u / MEL.tear * N, i = Math.min(N - 1, Math.floor(x)), f = x - i, h0 = e.hv || 0; e.hs = (i & 1 ? -1 : 1) * e.side; e.hv = e.torn && S.n === 1 ? h0 * Math.exp(-9 * dt) : i === N - 1 ? smoothstep(0.1, 1, Math.min(1, f)) : f < 0.62 ? smoothstep(0.05, 0.62, f) : 1 - 0.85 * smoothstep(0.62, 0.95, f); e.dv = e.hv - h0; if (i > (e.hi || 0) && !e.torn) { if (S.n === 1 && !e.quick && kzOf(v) && e.site >= 0) biteBody(G, m, v, e.site, biteRadius(m, v) * (0.45 + 0.2 * i), 0, { quick: false, fin: false, last: false, jit: false }); if (m.isPlayer || v.isPlayer) G.fx.addShake(0.12 + 0.22 * (e.big || 0)); } e.hi = i; }
    const mv = e.quick ? 1 : clamp(MEL.victimK + (1 - MEL.victimK) * smoothstep(1.0, 0.25, e.q), 0, 1); v.melK = Math.min(v.melK ?? 1, mv); m.melK = 0.12;
    if (S.n > 1 && !e.quick) {   /* nibbles */ const k = Math.min(S.n, 1 + Math.floor(u / (0.9 / S.n))); while (e.nib < k) { e.nib++; tear(G, m, e, 1 / S.n, e.nib); } e.jaw = 0.18 + 0.4 * (0.5 - 0.5 * Math.cos(u / 0.9 * S.n * TAU + Math.PI)); }
    else { e.jaw = u < 0.16 ? lerp(1, 0, u / 0.16) : 0; if (!e.torn && u >= MEL.tear) { tear(G, m, e, 1); if (e.hold === 'throw' && v.alive) { hurl(G, m, e); recoil(m, e); return; } } }
    /* the wrench: the victim is pulled about by the hold */
    const w = smoothstep(0.12, 0.3, u) * (1 - smoothstep(MEL.tear, 0.9, u)); e.pull = w * (0.7 + 0.5 * u); if (m.isPlayer || v.isPlayer) G.fx.addShake(0.1 * w * Math.min(1, e.q)); e.hz2 = 1 / (1 + 1.9 * (e.big || 0));
    if (!e.quick && !e.torn && S.n === 1) { const ph = Math.floor(e.t * S.f * 2 * e.hz2 + 0.5); if (u > 0.25 && ph !== e.rip) { e.rip = ph; site(e, _t, _n); if (GORE.on) blood(G, v, _t, _n, 0.35 + 0.3 * u, 4); if (e.big > 0.35) { G.sfx(v.palKey === 'ferrox' ? 'clunk' : 'tear', _t.x, _t.z, 0.35 + 0.35 * u, m.R); } v.hit = Math.max(v.hit, 0.35); } }   /* it gives a little at every pull */
    if (m.palKey === 'deepmaw' && !e.quick && u < 0.98) rollBoth(m, v, e, u);   /* FIGHT: the death roll of a crocodile, in the water */
    if (!e.quick) tether(G, m, v, e, dt); else stance(G, m, e, dt, 1);
    if (m.palKey === 'ferrox' && (e.fxT = (e.fxT || 0) - dt) <= 0) { e.fxT = 0.05; site(e, _t, _n); G.fx.sparks(_t.x, _t.y, _t.z, Math.min(2.5, 0.25 * m.R), 4, 0xffd070); }
    if (e.t >= e.T1) recoil(m, e);
  } else { const u = clamp(e.t / e.T2, 0, 1); e.w = (1 - smoothstep(0, 0.75, u)) * (e.miss ? 0.6 : 1); e.jaw = e.torn ? 0.22 * Math.abs(Math.sin(u * Math.PI * 2)) : 0.25 * (1 - u); m.melK = lerp(0.3, 1, u); if (e.t >= e.T2) end(m); }
}
/** the victim tore itself loose: a small wound, both thrown apart, and no new hold for a while */
function broke(G, m, v, e) {
  melStats.free = (melStats.free || 0) + 1; tear(G, m, e, MEL.freeShare); if (v.downed > 0) return recoil(m, e); const k = Math.min(m.R, v.R); recoil(m, e); v.melGuard = G.t + 2.2; v._bq = -9; m.kx -= e.fx * 4 * k; m.kz -= e.fz * 4 * k; v.kx += e.fx * 3 * k; v.kz += e.fz * 3 * k; m.stunFor(0.45); v.invuln = Math.max(v.invuln, 0.5);
  G.sfx('hit', v.x, v.z, 1, v.R); G.fx.ring(v.x, v.y + 0.4 * v.R, v.z, 1.8 * v.R, v.pal.glowHex, 0.4); if (v.isPlayer) { popBig(G, 'BROKE FREE!', 2); G.fx.addShake(0.45); }
}
/** in the water DEEPMAW turns about its own length with what it holds: one full turn during the hold (js/swim.js adds wr to the roll of the body) */
function rollBoth(m, v, e, u) { const a = m.swim, b = v.swim; if (!a || !a.on || !b || !b.on || e.q < 0.6 || e.q > 1.5 || LOW(m.game)) return; const th = TAU * smoothstep(0.16, 0.86, u) * e.side; if (e.wr0 === undefined) { e.wr0 = a.wr || 0; e.wr1 = b.wr || 0; } a.wr = e.wr0 + th; b.wr = e.wr1 + th * (Math.cos(v.yaw - m.yaw) >= 0 ? 1 : -1) * clamp(e.q, 0.4, 1); e.rolled = true; if (m.game.waterfx && m.game.waterfx.bubbles && Math.random() < 0.3) { site(e, _t, _n); if (m.subm) m.game.waterfx.bubbles(_t.x, _t.y, _t.z, 0.3 * m.R, 3, 0, m.R, 0); } }
const LOW = (G) => !!(G.net || G.coop);
const unroll = (e) => { if (!e.rolled) return; e.rolled = false; e.wr0 = e.wr1 = undefined; for (const m of [e.by, e.v]) if (m && m.swim) m.swim.wr -= Math.round(m.swim.wr / TAU) * TAU; };
function recoil(m, e) { unroll(e); if (e.bl) loose(m, e); const v = e.v; if (v && v.melV === e) { v.melV = null; v.melK = 1; v.melSoft = m.game.t; if (e.ph === HOLD && !e.quick) v.melGuard = m.game.t + MEL.guard; if (m.game.t - (v._bq ?? -9) < 0.7 && !v.isRemote) { v._bq = -9; v.in.bite = true; } } if (e.torn && !e.quick && e.ph === HOLD && v) { const k = 1.7 * Math.min(m.R, v.R); if (!m.isRemote) { m.kx -= e.fx * k; m.kz -= e.fz * k; } if (!v.isRemote) { v.kx += e.fx * k * Math.min(1.4, e.q); v.kz += e.fz * k * Math.min(1.4, e.q); } }   /* it gives all at once: both stagger back */ e.ph = RECOIL; e.t = 0; e.pull = e.hv = e.dv = e.hi = 0; m.melSoft = m.game.t; if (e.v) { site(e, _t, _n); e.hx = _t.x - m.x; e.hy = _t.y - m.y; e.hz = _t.z - m.z; } }
const afloat = (m) => !!(m.swim && m.swim.on && !m.subm && !m.swim.dive);
/** a chomp between two swimmers at the surface: both work themselves up out of the water with the hauls */
function heave(m, v, y, dt) { if (!afloat(m) || !afloat(v)) return; const k = 1 - Math.exp(-9 * dt), u = clamp(0.35 * v.R - y, 0, 0.9 * v.R) * k; if (!v.isRemote) { v.y += u + 0.5 * v.R * dt; if (v.swim.vyS < 0) v.swim.vyS = 0; } }
/** in the water the attacker also rises or sinks to the wound (only what the pose cannot reach is left over here) */
function level(m, v, y, dt) { if (m.isRemote || !(m.swim && m.swim.on && (v.swim && v.swim.on || m.subm))) return; const d = y - m.mouthPos.y, mx = Math.max(7 * m.R, 2.5 * v.R) * dt, dy = clamp(d, -mx, mx) * 0.8; if (Math.abs(d) < 0.05 * m.R) return; m.y += dy; if (m.swim.vyS * d < 0) m.swim.vyS = 0; }
/** slide the attacker to where its mouth meets the point without stretching: k 0..1 of the way there */
function stance(G, m, e, dt, k) {
  if (e.bl) { blowStance(m, e, _bs); const v = e.v, yw = Math.atan2(v.x - m.x, v.z - m.z), left = Math.max(dt, e.T0 - e.t), f = Math.min(1, dt / left); m.yaw += angDiff(m.yaw, yw) * (1 - Math.exp(-7 * dt)); if (!m.isRemote) move(G, m, _bs.x * f, _bs.z * f, 7 * m.R * dt); return; }
  site(e, _t, _n); const mz = (e.hold ? holdZ(m, e) : Math.max(m.palKey === 'skritch' ? 0.98 : m.palKey === 'ferrox' ? 0.75 : 0.55, (m.model.mouth ? m.model.mouth.z : 0.93)) * m.R), tx = _t.x - e.fx * mz, tz = _t.z - e.fz * mz, yw = Math.atan2(e.fx, e.fz), r = 1 - Math.exp(-dt * (6 + 26 * k)); m.yaw += angDiff(m.yaw, yw) * r; if (m.isRemote) return; if (e.ph === HOLD) heave(m, m.mel.v, _t.y, dt); level(m, m.mel.v, _t.y, dt); const dx = tx - m.x, dz = tz - m.z, D = Math.hypot(dx, dz), left = e.ph === REACH ? Math.max(dt, e.T0 - e.t) : 0.1; if (e.ph === REACH && D > 3 * m.R * left / 0.34) { const f = Math.min(1, dt / left); move(G, m, dx * f, dz * f, 60 * m.R * dt); } else move(G, m, dx * r, dz * r, 9 * m.R * dt);
}
function move(G, m, dx, dz, mx) {
  const d = Math.hypot(dx, dz); if (d > mx) { dx *= mx / d; dz *= mx / d; } _p.x = m.x + dx; _p.z = m.z + dz; if (m.R < CELL_EAT_R) G.city.collide(_p, 0.5 * m.R, m.y + 0.35, m.y + Math.min(2.3 * m.R, FH * 0.92)); m.x = _p.x; m.z = _p.z; m.vx *= 0.8; m.vz *= 0.8;
}
/** one chomp long the two are tied together: the lighter one is dragged */
function tether(G, m, v, e, dt) {
  site(e, _t, _n); const mz = (e.hold ? holdZ(m, e) : Math.max(m.palKey === 'skritch' ? 0.98 : m.palKey === 'ferrox' ? 0.75 : 0.55, (m.model.mouth ? m.model.mouth.z : 0.93)) * m.R), k = 1 - Math.exp(-14 * dt), wr = Math.sin(e.t * TAU * 1.6 * (e.hz2 || 1)) * e.pull * 0.14 * Math.min(m.R, v.R) * e.side, tx = _t.x - e.fx * mz + e.fz * wr, tz = _t.z - e.fz * mz - e.fx * wr, ex = (tx - m.x) * k, ez = (tz - m.z) * k, wa = clamp(v.mass / (v.mass + m.mass), 0.08, 1); heave(m, v, _t.y, dt); level(m, v, _t.y, dt);
  if (!m.isRemote) move(G, m, ex * wa, ez * wa, Math.max(6 * m.R, 2.5 * v.R) * dt); if (!v.isRemote && !(v.air)) move(G, v, -ex * (1 - wa) * 0.8, -ez * (1 - wa) * 0.8, 4 * v.R * dt);
  const pl = (e.dv > 0 ? 0.42 : 0.2) * (e.dv || 0) * Math.min(m.R, 1.5 * v.R) * Math.min(1, 0.4 + 0.6 * e.q);   /* it is hauled along, and strains back in between */ if (!v.isRemote) { v.x -= e.fx * pl; v.z -= e.fz * pl; } if (!m.isRemote) { m.x -= e.fx * pl; m.z -= e.fz * pl; m.yaw += angDiff(m.yaw, Math.atan2(e.fx, e.fz)) * k; }
}
function contact(G, m, e) {
  const v = e.v, S = SPEC[m.palKey] || SPEC.deepmaw; e.ph = HOLD; e.t = 0; e.w = 1; if (!(v.melV && v.melV.on && !v.melV.quick)) v.melV = e; e.nipOk = e.q < 0.85 && G.t - (m.nipT ?? -1e9) > MEL.nip; if (e.nipOk) m.nipT = G.t;
  /* the bitten one may tear itself loose before the piece is off: the player by tapping bite, a CPU now and then */ e.n = 0; e.last = -9; e.auto = 0; e.esc = -1; e.need = 2.6 + 1.6 * clamp(e.q - 0.6, 0, 1.2) + 0.8 * Math.random(); e.need *= gripK(m); e.free = !e.quick && !G.net && !G.coop && !e.fin && !m.isRemote && !v.isRemote;
  if (e.free && v.isPlayer && e.q >= 0.5) e.T1 *= 1.35; else if (e.free && !v.isPlayer) { const p = (MEL.cpu[v.brain && v.brain.d && v.brain.d.name] ?? 0.06) * clamp(1.6 - 0.6 * e.q, 0.2, 1.4); if (Math.random() < p) e.esc = e.T1 * MEL.tear * (0.55 + 0.4 * Math.random()); }
  if (!e.quick && v.breathOn && e.q > 0.5 && !v.isRemote && !v.akGuard) { v.breathOn = false; G.sndBeam(v, false); v.heatLock = Math.max(v.heatLock, 0.7); }   /* DUEL: a full chomp chokes the heat ray: closing in is the answer to it */
  if (e.quick) melStats.quicks++; else melStats.chomps++; site(e, _t, _n); e.dx = v.x - m.x; e.dz = v.z - m.z;
  /* which side of the victim the jaws are on (its left +) */ const rx = _t.x - v.x, rz = _t.z - v.z; e.vs = Math.sign(rx * Math.cos(v.yaw) - rz * Math.sin(v.yaw)) || 1; e.vf = (rx * Math.sin(v.yaw) + rz * Math.cos(v.yaw)) / v.R;
  if (!e.quick) jolt(v, _t, e.fx, -0.2, e.fz, 0.45 * clamp(e.q, 0.3, 1.5));   /* FIGHT: the body gives where the jaws strike */
  v.hit = Math.max(v.hit, clamp(0.25 + 0.6 * e.q, 0.2, 0.9)); G.sfx(e.fin ? 'chomp' : 'bite', _t.x, _t.z, clamp(0.6 + 0.4 * e.q, 0.4, 1), m.R); if (v.palKey === 'ferrox' || m.palKey === 'ferrox') G.sfx('clunk', _t.x, _t.z, 0.8, m.R); else G.sfx('bones', _t.x, _t.z, 0.6, m.R); if (m.palKey === 'ferrox') G.sfx('servo', m.x, m.z, 0.8, m.R);
  if (G.fx.hitStar) G.fx.hitStar(_t.x, _t.y, _t.z, Math.min(m.R, 1.2 * v.R) * 0.55, m.palKey === 'ferrox' ? 0xffe0a0 : 0xffe8d0, _n.x * 0.3, _n.z * 0.3); if (GORE.on) blood(G, v, _t, _n, 0.35 * Math.min(1, e.q), 4);
  if (m.isPlayer || v.isPlayer) { G.fx.addShake(0.12 + 0.28 * Math.min(1, v.isPlayer ? e.q : 1 / e.q)); const f = G.hud && G.hud.feel; if (f) { if (f.kick) f.kick(0.015 + 0.02 * Math.min(1, e.q)); if (f.haptic) f.haptic(18); } }
  const sr = kzOf(v) && e.site >= 0 ? sitesOf(kzOf(v)).reg[e.site] : 0; if (!e.quick && e.q < 1.6 && sr !== REG.arm && sr !== REG.hand && Math.random() < 0.75) { v.swipeT = 0.5; v.swipeSide = e.vs; }   /* it paws at the biter */
}
/** ichor in the victim's own colour; a machine leaks coolant and sparks */
export function blood(G, v, p, n, k, cnt) { const R = v.R * clamp(k, 0.12, 1.1), col = v.pal.glowHex; if (v.palKey === 'ferrox') { G.fx.sparks(p.x, p.y, p.z, Math.min(3, 0.4 * R), cnt, 0xffc060); if (G.fx.ichor) G.fx.ichor(p.x, p.y, p.z, 0.7 * R, 0x7fe8ff, n.x, n.z, Math.max(2, cnt >> 1)); } else if (G.fx.ichor) G.fx.ichor(p.x, p.y, p.z, R, col, n.x * 0.8, n.z * 0.8, cnt); }
/** the piece comes off: damage, mark, chunk */
function tear(G, m, e, share, nib = 0) {
  if (e.torn && !nib) return; const v = e.v, S = SPEC[m.palKey] || SPEC.deepmaw; e.torn = true; site(e, _t, _n); const last = !nib || nib >= S.n, q = e.q, dx = v.x - m.x, dz = v.z - m.z;
  const drop = q >= MEL.chunkQ && !v.human && last, amt = biteAmount(m, v, share * (e.quick ? MEL.quick : 1)) * (e.fin ? CMB.finisher : 1) * (1 + MEL.heavy * (e.big || 0)) * gripK(m) * (v.isPlayer && headless(v) ? 0.45 : 1) /* a player without a head is not simply eaten up */; m.biteF = drop ? 0.2 : 0.4;   /* what the biter swallows at once; the rest of its share lies on the ground */
  v._hitFx = G.t; const got = m.hurtOther(v, amt, 'bite', last ? dx : dx * 0.15, last ? dz : dz * 0.15); m.biteF = undefined; if (!(got > 0)) return; e.lost = (e.lost || 0) + Math.max(0, got);
  const rad = biteRadius(m, v) * (nib ? 0.55 : e.quick ? 0.8 : 1), kind = m.palKey;
  if (GORE.on && kzOf(v) && e.site >= 0) { const c = kzOf(v); siteMat(c, e.site, _inv).invert(); const ch = kzOf(m); if (ch) { _a.set(1, 0, 0).transformDirection(ch.bones.head.matrixWorld); } else _a.set(-e.fz, 0, e.fx); _a.transformDirection(_inv); const s = sitesOf(c), i = e.site * 3; addMark(v, s.P[i] + (nib ? (Math.random() - 0.5) * 1.5 * rad : 0), s.P[i + 1] + (nib ? (Math.random() - 0.5) * 1.5 * rad : 0), s.P[i + 2] + (nib ? (Math.random() - 0.5) * 1.5 * rad : 0), rad, s.N[i], s.N[i + 1], s.N[i + 2], _a, kind, clamp(0.45 + 0.4 * q, 0.4, 1)); }
  const bd = biteBody(G, m, v, e.site, rad * (nib ? 0.95 : 1.12), share, { quick: e.quick, fin: e.fin, last, jit: !!nib }); e.off = bd.off;   /* BODY: the piece is really gone; a limb may go with it */
  const cnt = Math.round(clamp(3 + 9 * Math.min(1, q), 3, 14) * (nib ? 0.6 : 1)); if (GORE.on) blood(G, v, _t, _n, 0.8 * Math.min(1.1, q), cnt); else G.fx.sparks(_t.x, _t.y, _t.z, Math.min(2.5, 0.25 * m.R), 5, 0xffe0b0);
  G.sfx(nib ? 'nibble' : v.palKey === 'ferrox' ? 'plate' : 'tear', _t.x, _t.z, clamp(0.45 + 0.5 * q, 0.35, 1), m.R); if (!nib || nib === S.n) G.sfx(e.fin ? 'chomp' : 'hit', _t.x, _t.z, clamp(0.5 + 0.5 * q, 0.35, 1), m.R);
  if (drop && got > 1e-6) { const n = bd.piece || bd.off ? 1 : q > 1.05 ? 3 : q > 0.8 ? 2 : 1; melStats.pieces += dropPieces(G, v, 0.2 * got, _t.x, _t.y, _t.z, e.quick ? 1 : n, rad * v.R * (n > 1 ? 1.15 : 1.4), _n.x, _n.z); }
  if (m.isPlayer || v.isPlayer) { G.fx.addShake((nib ? 0.12 : 0.2) + 0.35 * Math.min(1, v.isPlayer ? q : 1)); const f = G.hud && G.hud.feel; if (f && f.kick && !nib) f.kick(0.02 + 0.03 * Math.min(1, q)); }
  if (last && !e.quick) { const big = clamp(rad / 0.36, 0, 1); if (e.fin || big > 0.42 || e.off) hitStop(G, e.off ? 1 : big, e.fin || e.off, m, v); }
  if (e.fin && last) { if (m.isPlayer) popBig(G, 'FINISHER', 3); G.fx.ring(v.x, v.y + 0.3 * v.R, v.z, v.R * 2.2, 0xff6040, 0.6); }
  if (last && !e.quick && e.hold !== 'throw') { jolt(v, _t, -e.fx, 0.1, -e.fz, 0.7 * clamp(q, 0.3, 1.5)); if (S.n === 1) { _a.set(m.x + e.fx * m.R, m.y + 1.6 * m.R, m.z + e.fz * m.R); jolt(m, _a, -e.fx, 0.25, -e.fz, 0.55); } if (v.inWater && !v.subm) wetHit(G, v, e.fx, e.fz, 1); }   /* it comes away all at once: both rock back from it */
  if (last) { v.hit = Math.max(v.hit, clamp(0.3 + 0.7 * q, 0.25, 1)); if (m.palKey === 'gormaul') m.chew = 0.8; }
}
/** a blow lands (js/blows.js) */
function strikeHome(G, m, e) {
  const v = e.v; e.ph = HOLD; e.t = 0; e.w = 1; melStats.quicks++; if (e.bn === 0) melStats.blows = (melStats.blows || 0) + 1; e.dx = v.x - m.x; e.dz = v.z - m.z; e.lost = 0; land(G, m, e, (pw) => { v._hitFx = G.t; const got = m.hurtOther(v, biteAmount(m, v, MEL.quick * pw) * (1 + MEL.heavy * (e.big || 0)) * gripK(m) * (v.isPlayer && headless(v) ? 0.45 : 1), 'blow', 0, 0); e.lost += Math.max(0, got); return got; });
}
/** the player is told why nothing happened: a small word, at most one in 5 seconds */
function say(G, m, t) { if (!m.isPlayer || G.t - (m._sayT ?? -9) < 5) return; m._sayT = G.t; popBig(G, t, 1); }
function whyMiss(G, m, v) { if (kzOf(m)) G.sfx('whirl', m.x, m.z, 0.35, m.R); if (m.isPlayer) say(G, m, Math.hypot(v.vx + v.kx, v.vz + v.kz) > 0.5 * v.speed() ? 'IT SLIPPED AWAY' : 'OUT OF REACH'); }
function clash(G, a, b, e, y) {
  melStats.clashes++; const w = b.mass / (a.mass + b.mass); mouth(a, _a); mouth(b, _b); _c.copy(_a).lerp(_b, 0.5); for (const [m, o, x] of [[a, b, e], [b, a, y]]) { x.clash = true; x.cx = _c.x; x.cy = _c.y; x.cz = _c.z; m.biteF = 0; o.hurt(m, biteAmount(m, o, MEL.clash) * gripK(m), 'clash', 0, 0); m.biteF = undefined; const k = (m === a ? w : 1 - w) * (canLock(G, a, b) ? 1.5 : 7) * Math.min(a.R, b.R); m.kx -= x.fx * k; m.kz -= x.fz * k; m.hit = Math.max(m.hit, 0.7); x.miss = true; recoil(m, x); x.hx = _c.x - m.x; x.hy = _c.y - m.y; x.hz = _c.z - m.z; }
  if (canLock(G, a, b)) { a._lkC = G.t; a._lkO = b; }
  const R = Math.min(a.R, b.R); G.fx.flash(_c.x, _c.y, _c.z, R * 0.7, 0xffffff); G.fx.sparks(_c.x, _c.y, _c.z, Math.min(4, R * 0.6), 18, 0xfff0c0); G.sfx('chomp', _c.x, _c.z, 1, R); G.sfx('clunk', _c.x, _c.z, 1, R); if (a.isPlayer || b.isPlayer) { G.fx.addShake(0.7); popBig(G, 'JAW CLASH!', 1); const f = G.hud && G.hud.feel; if (f && f.kick) f.kick(0.04); }
}
export function mouth(m, out) { const c = kzOf(m); if (c) return mouthPt(c, 0, out); return out.copy(m.mouthPos); }

// ------------------------------------------------------------------------------------------------ the contact itself
const _o = { k: 0, R: 1, max: 1, wet: false, quad: false, roll: 0, hands: false };
/** the attacker's mouth onto the skin (every frame of the clinch, on the final poses) */
function contactPose(m, e) {
  if (e.bl) return blowHands(m, e); const c = kzOf(m), v = e.v, S = SPEC[m.palKey] || SPEC.deepmaw; if (!c || (e.w < 0.002 && !(e.back > 0.01))) return; const R = m.R, u = e.ph === HOLD ? e.t / e.T1 : 0;
  if (e.ph === RECOIL) { _t.set(m.x + e.hx, m.y + e.hy, m.z + e.hz); _d.set(e.fx, clamp(e.dy, -0.8, 0.5), e.fz).normalize(); if (e.torn || e.clash) _t.y += (e.torn && !e.quick ? 0.55 : 0.35) * R * Math.sin(Math.PI * Math.min(1, 1.2 * e.t / e.T2)); }   /* the head jerks up and back from where it bit */
  else {
    const vc = kzOf(v); if (vc) vc.scene.updateMatrixWorld(true); site(e, _t, _n); _d.copy(_n).multiplyScalar(-0.62); _d.x += 0.5 * e.fx; _d.z += 0.5 * e.fz; _d.y = clamp(_d.y, -0.75, 0.45); _d.normalize(); e.dy = _d.y;
    if (e.ph === REACH) { const s = (1 - e.w) * 0.25 * R; _t.addScaledVector(_n, s); }
  }
  const sway = e.ph === HOLD && !e.quick && S.f < 8 ? 0.35 * Math.sin(e.t * TAU * S.f * (e.hz2 || 1)) * e.pull * e.side + 1.05 * (e.hs || 1) * (e.hv || 0) : e.ph === HOLD ? Math.sin(e.t * TAU * S.f * (e.quick ? 1.5 : 1) * (e.hz2 || 1)) * e.pull * e.side : 0;
  if (e.ph === REACH && e.back > 0.01 && c.bones.neck_1) { const k = e.back, B = c.bones; B.neck_1.rotation.x -= 0.3 * k; if (B.neck_2) B.neck_2.rotation.x -= 0.26 * k; B.chest.rotation.x -= 0.13 * k; B.head.rotation.x += 0.2 * k; c.scene.updateMatrixWorld(true); }
  _o.R = R; _o.k = e.ph === HOLD ? S.sink * smoothstep(0, 0.2, u) * clamp(1.3 - 0.5 * (e.q < 1 ? 1 - e.q : 0), 0.3, 1.3) : 0.1; _o.max = Math.max(1.9, 0.5 * v.R / R); _o.wet = !!(m.swim && (m.swim.on || m.swim.lunging)); _o.quad = !!QUAD[m.palKey]; _o.roll = S.roll * sway; _o.hands = false;
  if (sway) { _c.set(e.fz, 0, -e.fx); _d.addScaledVector(_c, S.side * 2.2 * sway).normalize(); }
  if (e.ph === HOLD && !e.quick && e.hv > 0.01) { const B = c.bones, k = e.hv * (0.75 + 0.45 * (e.big || 0)) * (_o.wet ? 0.6 : 1), sd = e.hs || 1; if (B.spine_1) { B.spine_1.rotation.x -= 0.16 * k; B.spine_1.rotation.y += 0.12 * sd * k; } if (B.chest) { B.chest.rotation.x -= 0.2 * k; B.chest.rotation.y += 0.2 * sd * k; B.chest.rotation.z += 0.1 * sd * k; } if (B.neck_1) B.neck_1.rotation.y -= 0.14 * sd * k; c.scene.updateMatrixWorld(true); }   /* the whole back pulls, not the head alone */
  const wet = _o.wet; if (e.hold) { e.gap = e.hold === 'grip' ? gripPose(m, e, _t, _d) : throwPose(m, e); if (e.ph === HOLD) melStats.lastGap = e.gap / Math.min(R, v.R); return; } e.gap = aimMouth(c, _t, _d, e.w, _o); if (e.ph === HOLD) { melStats.lastGap = e.gap / Math.min(R, v.R); if (e.t > 0.02 && melStats.lastGap > melStats.maxGap) melStats.maxGap = melStats.lastGap; }
  if (!e.miss && (e.ph !== RECOIL)) { arms(m, c, e, _t, _d, wet); fend(m, c, e); }
}
/** the bitten one fights back: its hands push at the head that holds it (those it still has) */
function fend(m, c, e) {
  const v = e.v, vc = kzOf(v); if (!vc || e.ph !== HOLD || e.quick || v.downed > 0 || v.stun > 0.4 || headless(v) || e.q > 2.4 || e.q < 0.35) return; const u = e.t / e.T1, w = 0.85 * smoothstep(0.08, 0.3, u) * (1 - smoothstep(0.8, 1, u)); if (w < 0.02) return; _b.setFromMatrixPosition(c.bones.head.matrixWorld); const beat = Math.sin(e.t * TAU * 1.5 * (e.hz2 || 1));
  for (const s of ['L', 'R']) { const sg = s === 'L' ? 1 : -1; if (partHp(v, 'arm' + s) <= 0 || (QUAD[v.palKey] && sg !== e.vs)) continue; _a.copy(_b); _a.x += Math.cos(v.yaw) * sg * 0.22 * m.R; _a.z -= Math.sin(v.yaw) * sg * 0.22 * m.R; _a.y += (0.12 + 0.16 * beat * sg) * m.R; _c.setFromMatrixPosition(vc.bones['upperarm_' + s].matrixWorld); const A = armReach(vc, s, v.R), d = _c.distanceTo(_a), k = clamp((1.7 * A - d) / (0.6 * A), 0, 1); if (k > 0.02) aimHand(vc, s, _a, w * k, 3); }
}
/** hands: they reach for the body beside the bite when it is within arm's length */
function arms(m, c, e, T, D, wet) {
  const R = m.R, S = m.palKey, v = e.v, w = e.w * (e.ph === HOLD ? 1 : 0.8); if (e.quick && S !== 'ferrox') return; const both = S !== 'gormaul' || e.q > 0.75; _c.set(D.z, 0, -D.x).normalize();   /* to the biter's left */
  for (const s of ['L', 'R']) { const sg = s === 'L' ? 1 : -1; if (lost(m, 'arm' + s) > 0.25) continue; if (!both && sg !== e.side) continue; const spread = (S === 'deepmaw' ? 0.34 : S === 'skritch' ? 0.2 : S === 'gormaul' ? 0.55 : 0.5) * R, drop = (S === 'gormaul' ? 0.12 : S === 'ferrox' ? 0.3 : 0.32) * R; _a.copy(T).addScaledVector(_c, sg * Math.min(spread, 0.75 * v.R)); _a.y -= Math.min(drop, 0.3 * v.R); _a.x += D.x * 0.08 * R; _a.z += D.z * 0.08 * R;
    const sh = c.bones['upperarm_' + s], d = _b.setFromMatrixPosition(sh.matrixWorld).distanceTo(_a), A = armReach(c, s, R), k = clamp((1.35 * A - d) / (0.35 * A), 0, 1); if (k > 0.02) aimHand(c, s, _a, w * k, 4); }
}
