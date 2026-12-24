// THE BODY (owner: the body lane, round 33): what a monster (or a big sea animal) has left of itself. Parts are bitten off or burned away, change what the body can do, and grow back.
//   js/body.js        the rules: parts, their strength, what their loss does, regrowth, the torn pieces (this file)          js/body_draw.js   the picture on the rigged monsters
//   js/body_pose.js   limping, crawling, guarding a stump, the headless sway                                                js/body_hud.js    the little silhouette by the health plates
//   js/leviathan.js   the sea animals: their parts are rows of KINDS below, their picture is in js/leviathan_models.js
// The contract the other files rely on (signatures stay):
//   lost(m, part)            0 = whole .. 1 = gone (a part that grows back runs from 1 to 0)          part: one of PARTS (or of the kind's own table)
//   canUse(m, id)            may this body do that now? id: 'bite' 'roar' 'dash' 'stomp' 'whirl' 'breath' 'nuke'   (no tail: no whirl; no head: no bite, roar, beam)
//   moveK(m)                 factor on Monster.speed(): a lost leg makes it limp and crawl
//   burnBody(m, src, hit, dir, rad, dt, power)   a beam stands on this body for dt seconds: hit {x,y,z} world point on it, dir {x,y,z} unit, rad = radius of the beam (world), power 1 = heat ray level 1.
//                            Called for monsters AND for the giants of js/leviathan.js, by whoever owns the beam (js/monster.js fireBreath, js/nuke.js). Damage to health stays with the caller.
//   bodyTick(G, dt)          once per step, after the monsters moved
//   resetBody(m)             whole again (new match, cheat "heal", a cut-scene that needs a complete hero)
// More for the melee and the tests: biteBody, tearPart, growPart, siteBias, gripK, turnK, packBody / unpackBody (online).
import * as THREE from 'three';
import { clamp, lerp, smoothstep, angDiff, TAU } from './util.js';
import { LO } from './model_fx.js';
import { GORE } from './bitemarks.js';
import { popBig, dropPieces } from './combat_core.js';
import { sitesOf, sitePos, mouthPt, handPt } from './melee_rig.js';
import { bodyHud } from './body_hud.js';
import { drawBody, woundAxis, limbs, limbAt, limbR, axisAt, woundAt, nearSite, toBind, tearOff, limbPoint, NW } from './body_draw.js';

export const PARTS = ['head', 'armL', 'armR', 'legL', 'legR', 'tail'];
/** A KIND of body is one table. A part: tough (how many hits of 1 it takes), mass (share of the body that goes with it), wait (s the stump stays bare), grow (s from stump to whole), and what its loss does:
 *  move / swim / turn / grip: factors at a complete loss; no: abilities that are gone with it. Sea animals add at: where it sits on the body (length along the animal, z +.5 nose .. -.5 tail), which names the site. */
export const KINDS = {
  biped: {
    head: { tough: 1, mass: 0.04, wait: 6, grow: 8, waitP: 2.6, growP: 3.2, no: ['bite', 'roar', 'breath', 'nuke', 'dash', 'whirl', 'stomp'], move: 0 },
    armL: { tough: 1, mass: 0.03, wait: 7, grow: 18, grip: 0.82 }, armR: { tough: 1, mass: 0.03, wait: 7, grow: 18, grip: 0.82 },
    legL: { tough: 1.25, mass: 0.045, wait: 7, grow: 20, move: 0.6, swim: 0.93, turn: 0.75 }, legR: { tough: 1.25, mass: 0.045, wait: 7, grow: 20, move: 0.6, swim: 0.93, turn: 0.75 },
    tail: { tough: 1.15, mass: 0.05, wait: 8, grow: 20, move: 0.94, swim: 0.6, turn: 0.6, no: ['whirl'] },
  },
  quad: null,   // like biped, but it walks on its arms too (below)
  // ---- the sea
  shark: { tail: { tough: 1.1, mass: 0.05, wait: 10, grow: 30, swim: 0.42, turn: 0.5, at: -0.5 }, finL: { tough: 0.7, mass: 0.02, wait: 8, grow: 26, swim: 0.88, turn: 0.72, at: 0.12 }, finR: { tough: 0.7, mass: 0.02, wait: 8, grow: 26, swim: 0.88, turn: 0.72, at: 0.12 } },
  whale: { tail: { tough: 1.5, mass: 0.05, wait: 12, grow: 36, swim: 0.38, turn: 0.5, at: -0.5 }, finL: { tough: 1, mass: 0.02, wait: 10, grow: 30, swim: 0.92, turn: 0.75, at: 0.16 }, finR: { tough: 1, mass: 0.02, wait: 10, grow: 30, swim: 0.92, turn: 0.75, at: 0.16 } },
  squid: Object.fromEntries(Array.from({ length: 5 }, (_, i) => ['arm' + i, { tough: 0.55, mass: 0.03, wait: 6, grow: 24, swim: 0.93, grip: 0.8, at: 0.4 }])),
};
KINDS.quad = Object.fromEntries(Object.entries(KINDS.biped).map(([k, p]) => [k, k.startsWith('arm') ? { ...p, move: 0.74, turn: 0.85, tough: 1.15 } : k.startsWith('leg') ? { ...p, move: 0.68 } : p]));
const KIND_OF = { deepmaw: 'biped', ferrox: 'biped', gormaul: 'quad', skritch: 'quad' };
export const BODY = {
  hit: 0.58,            // what a full chomp of an attacker of equal size takes from a part (1 = gone for tough 1): two or three chomps on the same arm
  limb: 0.7,           // how much sooner jaws go for a limb than for the trunk (js/melee_rig.js pickSite score)
  near: 0.8,            // share of a bite into the trunk that the limb next to it takes
  quick: 0.5, fin: 1.6, // share of a quick bite; a bite into somebody on the ground
  heal: 0.03,           // strength a part that is still on gets back per second out of danger
  calm: 5,              // seconds without being hurt that count as out of danger; in danger things grow at ...
  busy: 0.3,            // ... this pace
  headQ: 0.85, headHp: 0.15, headGap: 50, headGapP: 90,   // the head: smallest attacker / victim size, health below which it can go, seconds until it can happen again (rival, player)
  woundLife: 34, burnLife: 40,
  burn: 0.21,           // what a heat ray of level 1 takes per second from a limb of a body of its own size
};
const kindOf = (m) => KINDS[m.kindBody || KIND_OF[m.palKey]] || null;
export const kzOf = (m) => { const k = m && m.model && m.model.kz; return k && k.cur && !k.dead ? k.cur : null; };
/** the record of a body (made at its first loss) */
function rec(m) {
  if (m.body) return m.body; const K = kindOf(m); if (!K || m.human) return null; const ids = Object.keys(K);
  return (m.body = { K, ids, L: ids.map((id) => ({ id, d: K[id], hp: 1, len: 1, cut: 0.3, thin: 0, heat: 0, seed: 1, t: -99, by: null })), W: [], n: 0, ver: 0, hits: 0, acc: 0, headT: -999, mt: m.massTarget || 0, food: 0, yaw: null, cine: false });
}
const gone = (p) => (p.len >= 1 ? 0 : clamp((1 - p.len) / (1 - p.cut), 0, 1));
const part = (m, id) => { const b = m.body; if (!b) return null; for (const p of b.L) if (p.id === id) return p; return null; };
export function lost(m, id) { const p = part(m, id); return p ? gone(p) : 0; }
/** what is left of the strength of a part 0..1 (1: untouched) */
export function partHp(m, id) { const p = part(m, id); return p ? (p.len < 1 ? 0 : p.hp) : 1; }
/** does this body have that part at all (gormaul and ferrox have no tail) */
export function hasPart(m, id) { const K = kindOf(m); if (!K || !K[id]) return false; if (id !== 'tail' || m.kindBody) return true; const c = kzOf(m); return c ? !!limbs(c)[5] : m.palKey === 'deepmaw' || m.palKey === 'skritch'; }
export function canUse(m, id) {
  const b = m.body; if (!b || !b.n) return true; let legs = 0; for (const p of b.L) { const g = gone(p); if (g <= 0) continue; if (p.id === 'head') { if (p.d.no.includes(id)) return false; } else if (g > 0.35) { if (p.d.no && p.d.no.includes(id)) return false; if (p.id[0] === 'l') legs++; } } return !(legs > 1 && (id === 'dash' || id === 'stomp' || id === 'whirl'));
}
function factor(m, key, floor) { const b = m.body; if (!b || !b.n) return 1; let k = 1; for (const p of b.L) { const f = p.d[key]; if (f === undefined || p.len >= 1) continue; k *= lerp(1, f, smoothstep(0.12, 0.8, gone(p))); } return Math.max(floor, k); }
export function moveK(m) { if (!m.body || !m.body.n) return 1; if (lost(m, 'head') > 0) return 0; const wet = !!(m.swim && m.swim.on); return factor(m, wet ? 'swim' : 'move', 0.3); }
/** how well it turns, and how hard its bites, grabs and clashes are with what is left of its arms */
export const turnK = (m) => factor(m, 'turn', 0.35);
export const gripK = (m) => factor(m, 'grip', 0.5);
export const headless = (m) => !!(m.body && m.body.n && lost(m, 'head') > 0);
const NAME = { head: 'HEAD', armL: 'LEFT ARM', armR: 'RIGHT ARM', legL: 'LEFT LEG', legR: 'RIGHT LEG', tail: 'TAIL', finL: 'FIN', finR: 'FIN' }; const nameOf = (id) => NAME[id] || (id.startsWith('arm') ? 'TENTACLE' : id.toUpperCase());

// ------------------------------------------------------------------------------------------------ sites
const _at = { k: -1, s: 0 }, _p = new THREE.Vector3(), _n = new THREE.Vector3(), _q = new THREE.Vector3(), _d = new THREE.Vector3(), _x = new THREE.Vector3(), _y = new THREE.Vector3(), _z = new THREE.Vector3(), _m4 = new THREE.Matrix4(), _qa = new THREE.Quaternion();
/** limb and place of every skin point of a form (once) */
function siteLimbs(c) { const f = c.form; if (f._bs) return f._bs; const S = sitesOf(c), k = new Int8Array(S.n), s = new Float32Array(S.n); for (let i = 0; i < S.n; i++) { limbAt(c, S.bone[i], S.P[i * 3], S.P[i * 3 + 1], S.P[i * 3 + 2], _at); k[i] = _at.k; s[i] = _at.s; } return (f._bs = { k, s }); }
export function mayBehead(a, v) { const q = a.R / v.R, G = v.game; if (v.human || v.akGuard || a.human || q < BODY.headQ || !(v.downed > 0 || v.hp < BODY.headHp)) return false; const b = v.body; return !b || (lost(v, 'head') <= 0 && G.t - b.headT > (v.isPlayer ? BODY.headGapP : BODY.headGap)); }
/** js/melee_rig.js pickSite: added to the score of skin point i (lower = bitten sooner): nothing to bite where the limb is gone; a wounded limb draws the next bite; the neck of a beaten one draws the last */
export function siteBias(v, c, i, a, head) {
  const T = siteLimbs(c), k = T.k[i], b = v.body; if (k < 0) { if (b) { const S = sitesOf(c), x = S.P[i * 3], y = S.P[i * 3 + 1], z = S.P[i * 3 + 2]; for (const w of b.W) if (w.r > 0.2 && (x - w.x) ** 2 + (y - w.y) ** 2 + (z - w.z) ** 2 < 0.4 * w.r * w.r) return 0.35; } return 0; }
  if (k === 0) return head ? -2.4 : b && b.L[0].len < 1 ? 50 : 0.7;   /* not into the face */ const p = b && b.L[k], lb = T.s[i] < 0.75 ? -BODY.limb : 0; if (!p) return lb; if (p.len < 1) return T.s[i] > p.len - 0.06 ? 50 : 0.8; return lb - 1.7 * (1 - p.hp);   /* FIGHT: a mouth that has tasted an arm comes back to that arm */
}

// ------------------------------------------------------------------------------------------------ losing
/** a mouth tore a piece out of v: site = skin point (or -1), rad = radius of the bite (R of the victim), share of a full chomp. Returns what happened: { part, off, piece } */
const _res = { part: null, off: false, piece: false };
export function biteBody(G, a, v, site, rad, share, o) {
  _res.part = null; _res.off = _res.piece = false; const b = rec(v); if (!b) return _res; const c = kzOf(v); if (c && !(site < sitesOf(c).n)) site = -1; /* it grew into another form during the bite: that point is gone */ const q = a.R / v.R, pow = Math.pow(clamp(q, 0.12, 2.6), 1.3) * share * (o.quick ? BODY.quick : 1) * (o.fin ? BODY.fin : 1) * gripK(a); b.hits += pow; let k = -1, s = 0.4, w = null;
  if (c && site >= 0) {
    const T = siteLimbs(c), S = sitesOf(c), L = limbs(c); k = T.k[site]; s = T.s[site]; const lim = k >= 0 && L[k] ? 0.82 * limbR(L[k], s, -1) : k === 0 ? 0.15 /* FIGHT: a notch in the face, not a hole where the snout was */ : v.palKey === 'ferrox' ? 0.28 : 0.44, i3 = site * 3; let x = S.P[i3], y = S.P[i3 + 1], z = S.P[i3 + 2]; if (o.jit) { x += (Math.random() - 0.5) * 1.6 * rad; y += (Math.random() - 0.5) * 1.6 * rad; z += (Math.random() - 0.5) * 1.6 * rad; }
    w = wound(v, b, c, site, x, y, z, S.N[i3], S.N[i3 + 1], S.N[i3 + 2], Math.min(lim, rad), k >= 0 ? 0.9 : 0.72, 'bite', k >= 0 ? lim * 1.1 : v.palKey === 'ferrox' ? 0.3 : 0.5);
  } else k = guess(v, a);
  if (k >= b.L.length) k = -1; if (k < 0 || k === 0 && !mayBehead(a, v)) { const j = c && site >= 0 && !o.quick ? nearLimb(v, b, c, site) : -1; if (j > 0) { const p = b.L[j]; p.hp -= BODY.near * BODY.hit * pow / p.d.tough; p.by = a; p.t = G.t; if (p.hp <= 0 && (b.hits > 1.5 || q > 1.6) && o.last) { _res.part = p.id; lose(G, v, j, 0.3, a, 'bite'); _res.off = true; touch(b); return _res; } p.hp = Math.max(0.02, p.hp); }
    if (w && o.last && q > 0.28) _res.piece = piece(G, a, v, c, -1, 0, w, q); touch(b); return _res; }
  const p = b.L[k]; _res.part = p.id; if (p.len < 1) { touch(b); return _res; }
  if (p.id === 'head') { if (o.last && !o.quick && mayBehead(a, v)) { lose(G, v, k, s, a, 'bite'); _res.off = true; } else if (w && o.last && q > 0.28) _res.piece = piece(G, a, v, c, -1, 0, w, q); touch(b); return _res; }
  p.hp -= BODY.hit * pow / p.d.tough; p.by = a; p.t = G.t; if (p.hp <= 0 && (b.hits > 1.5 || q > 1.6) && o.last && !(o.quick && q < 1)) { lose(G, v, k, s, a, 'bite'); _res.off = true; } else { p.hp = Math.max(0.02, p.hp); if (w && o.last && q > 0.28) _res.piece = piece(G, a, v, c, -1, 0, w, q); }
  touch(b); return _res;
}
const touch = (b) => { b.ver++; };
/** a bite into the trunk or the neck also tears at the limb that starts there: the nearest one, if it is near. That is where the next bite goes (siteBias) */
function nearLimb(v, b, c, site) { sitePos(c, site, _p, _n); let j = -1, bd = (1.3 * v.R) ** 2; for (let i = 1; i < b.L.length; i++) { if (b.L[i].len < 1 || !limbPoint(c, i, 0.25, _q, _d)) continue; const d = _q.distanceToSquared(_p) * (i > 4 ? 1.5 : 1) * (0.35 + 0.65 * b.L[i].hp) /* FIGHT: the one that is torn already goes on tearing */; if (d < bd) { bd = d; j = i; } } return j; }
/** without a rigged model: by where the biter stands and how high it reaches */
function guess(v, a) { const dx = a.x - v.x, dz = a.z - v.z, sd = dx * Math.cos(v.yaw) - dz * Math.sin(v.yaw), f = dx * Math.sin(v.yaw) + dz * Math.cos(v.yaw); if (f < -0.7 * Math.abs(sd) && hasPart(v, 'tail') && Math.random() < 0.6) return 5; if (Math.random() < 0.4) return -1; const low = a.R < 0.7 * v.R || Math.random() < 0.4; return (low ? 3 : 1) + (sd > 0 ? 0 : 1); }
function wound(v, b, c, site, x, y, z, nx, ny, nz, r, dk, kind, cap) {
  const G = v.game, W = b.W; r = Math.max(0.03, r); let w = null; for (const e of W) { const d = Math.hypot(e.x - x, e.y - y, e.z - z); if (d < 0.62 * Math.max(r, e.r)) { w = e; break; } }
  if (w) { const t = 0.35; w.x += (x - w.x) * t; w.y += (y - w.y) * t; w.z += (z - w.z) * t; w.r = w.r1 = Math.min(Math.max(cap, w.r), Math.sqrt(w.r * w.r + 0.55 * r * r)); w.dk = Math.min(1.05, w.dk + 0.08); w.t = G.t; if (kind === 'bite') { w.kind = 'bite'; w.char *= 0.5; } woundAt(c, w, nearSite(c, w.x, w.y, w.z)); touch(b); return w; }
  const mx = LO ? 4 : NW; while (W.length >= mx) { let o = 0; for (let i = 1; i < W.length; i++) if (W[i].r - 0.004 * (G.t - W[i].t) < W[o].r - 0.004 * (G.t - W[o].t)) o = i; W.splice(o, 1); }
  w = { x, y, z, nx, ny, nz, r, r1: r, r0: r, dk, kind, t: G.t, heat: 0, char: 0, seed: 1 + Math.random() * 9, k: -1, s: 0, e: 0 }; limbAt(c, sitesOf(c).bone[site], x, y, z, _at); w.k = _at.k; w.s = _at.s;
  /* it runs with the body: along the limb or the back, never twice the same way */ const l = w.k >= 0 ? limbs(c)[w.k] : null; if (l) axisAt(l, w.s, _q, _d); else _d.set(0, 0.35, 0.94); _d.x += (Math.random() - 0.5) * 0.9; _d.y += (Math.random() - 0.5) * 0.9; _d.z += (Math.random() - 0.5) * 0.9; woundAxis(w, _d); const mk = kind === 'bite' && v.marks && v.marks[v.marks.length - 1]; if (mk && Math.hypot(mk.x - x, mk.y - y, mk.z - z) < 0.5 * r) { mk.ax = w.ax; mk.ay = w.ay; mk.az = w.az; }
  woundAt(c, w, site); W.push(w); touch(b); return w;
}
/** limb k is gone from s on */
function lose(G, v, k, s, by, how) { if (how !== 'net' && G.net && G.net.guest) return false;   /* ONLINE: on the guest's PC a part comes off when the host says so (js/net.js) */
  const b = rec(v), p = b.L[k], c = kzOf(v), L = c && limbs(c)[k]; if (c && !L) return false; const s0 = L ? L.s0 : 0.3; s = p.id === 'head' ? s0 : clamp(s - 0.05, s0, s0 + 0.3); p.cut = p.len; if (p.len >= 1) p.cut = s; const pre = p.len; let pr = null; if (c && L && pre >= 1) pr = piece(G, by, v, c, k, s, null, by ? by.R / v.R : 0, how);
  p.len = p.cut = s; p.hp = 0; p.t = G.t; p.t0 = G.t; p.thin = 0; p.heat = how === 'burn' ? 1 : 0; p.seed = how === 'burn' ? -1 - Math.random() * 8 : 1 + Math.random() * 9; p.by = by; b.W = b.W.filter((w) => !(w.k === k && w.s > s - 0.12)); count(b); touch(b);
  /* the mass that goes with it lies on the ground, or in the mouth that tore it off */
  const mass = Math.max(0, Math.min(p.d.mass * v.massTarget, v.massTarget - v.startMass)); v.massTarget -= mass; if (pr) { pr.mass = 0.55 * mass; pr.tint = v.pal.glowHex; }
  if (p.id === 'head') { b.headT = G.t; b.yaw = v.yaw; v.breathOn = false; v.dashT = 0; v.whirlT = 0; v.wind = null; v.nukeT = 0; if (v.downed > 0) v.downed = Math.min(v.downed, 1.1); } else { if (!(v.downed > 0)) { v.stunFor(p.id[0] === 'l' ? 0.9 : 0.45); } if (p.id[0] === 'l') v.dashT = 0; if (p.id === 'tail') v.whirlT = 0; }
  if (c && limbPoint(c, k, s, _p, _d)) spray(G, v, _p, _d, 1.1, how); else { _p.set(v.x, v.y + v.R, v.z); }
  G.sfx(v.palKey === 'ferrox' ? 'plate' : 'tear', _p.x, _p.z, 1, v.R); G.sfx('bones', _p.x, _p.z, 1, v.R); if (p.id === 'head') G.sfx('down', _p.x, _p.z, 0.8, v.R); if (v.isPlayer || (by && by.isPlayer)) G.fx.addShake(p.id === 'head' ? 0.9 : 0.55);
  tell(G, v, p, by); if (v.brain && v.brain.lostPart) v.brain.lostPart(p.id, by); return true;
}
function count(b) { let n = 0; for (const p of b.L) if (p.len < 1) n++; b.n = n; }
function tell(G, v, p, by) {
  const nm = nameOf(p.id), H = G.hud; if (v.isPlayer) { if (H && H.toast) H.toast(p.id === 'head' ? 'YOU LOST YOUR HEAD' : 'YOU LOST YOUR ' + nm, p.id === 'head' ? 'It grows back in a moment. Hold on' : p.id === 'tail' ? 'No whirl until it grows back' : p.id[0] === 'l' ? 'You limp until it grows back' : 'Weaker bites until it grows back', 'hurt'); }
  else if (by && by.isPlayer) popBig(G, (p.id === 'head' ? 'HEAD' : nm) + (p.heat ? ' BURNED OFF!' : ' TORN OFF!'), p.id === 'head' ? 3 : 2);
}
function spray(G, v, p, n, k, how) {
  const R = v.R; if (how === 'burn') { G.fx.sparks(p.x, p.y, p.z, Math.min(4, 0.5 * R), 16, 0xffa040); return; } if (v.palKey === 'ferrox') { G.fx.sparks(p.x, p.y, p.z, Math.min(4, 0.6 * R), 22, 0xffc060); if (GORE.on && G.fx.ichor) G.fx.ichor(p.x, p.y, p.z, 0.7 * R, 0x7fe8ff, n.x, n.z, 6); } else if (GORE.on && G.fx.ichor) { G.fx.ichor(p.x, p.y, p.z, Math.min(1.2, k) * R, v.pal.glowHex, n.x, n.z, 14); } else G.fx.sparks(p.x, p.y, p.z, Math.min(3, 0.4 * R), 10, v.pal.glowHex);
}

// ------------------------------------------------------------------------------------------------ the torn pieces: in the jaws, swallowed, or on the ground
const MAXP = LO ? 3 : 8;
export const pieces = (G) => { if (G._bpOf !== G.ents) { if (G._bp) for (const x of G._bp) dropPiece(x, true); G._bp = []; G._bpOf = G.ents; } return G._bp; };
const dropPiece = (x, dead) => { if (x.g.parent) x.g.parent.remove(x.g); x.g.userData.dispose(); if (dead) x.dead = true; };
function piece(G, a, v, c, k, s, w, q, how) {
  if (!GORE.on && k < 0) return null; const L = pieces(G); let g = null; try { g = tearOff(c, k, s, w, v.R); } catch (e) { console.warn('body piece', e); } if (!g) return null; while (L.length >= MAXP) { dropPiece(L[0], true); L.shift(); }
  const F = g.userData.frame, x = { g, k, by: null, v, t: 0, mode: 'fall', R: v.R, len: g.userData.len, vx: 0, vy: 0, vz: 0, sp: (Math.random() - 0.5) * 3, ax: Math.random() * TAU, mass: 0, tint: v.pal.glowHex, e: null, T: 1, q0: new THREE.Quaternion(), rad: k >= 0 ? limbR(limbs(c)[k], s, -1) : w.r * 0.6, grip: 0 };
  F.decompose(g.position, g.quaternion, _x); g.scale.setScalar(v.R); x.q0.copy(g.quaternion); G.scene.add(g);
  const holds = a && how !== 'burn' && kzOf(a) && !headless(a) && q > (k >= 0 ? 0.55 : 0.25); if (holds) { for (const y of L) if (y.mode === 'mouth' && y.by === a) y.t = Math.max(y.t, y.T * 0.72);   /* the last mouthful goes down first */ x.mode = 'mouth'; x.by = a; const b = clamp(Math.log2(1 + a.R / 3) / 5, 0, 1); x.T = (k >= 0 ? 1.7 : 0.75) + (k >= 0 ? 1.8 : 0.9) * b; x.grip = k >= 0 ? 0.32 : 0.1; if (a.palKey === 'ferrox') { x.hand = true; x.T = 1.1 + 0.8 * b; } }
  else { const sq = Math.sqrt(v.R), f = _d.set(1, 0, 0).applyQuaternion(g.quaternion); x.vx = f.x * 0.8 * v.R; x.vz = f.z * 0.8 * v.R; x.vy = 1.4 * sq; }
  L.push(x); return x;
}
function fall(x) { x.mode = 'fall'; x.by = null; x.vy = 0.8 * Math.sqrt(x.R); x.vx = (Math.random() - 0.5) * x.R; x.vz = (Math.random() - 0.5) * x.R; x.t = 0; }
function tickPieces(G, dt) {
  const L = pieces(G); for (let i = L.length - 1; i >= 0; i--) {
    const x = L[i], g = x.g; x.t += dt; if (x.dead) { L.splice(i, 1); continue; }
    if (x.mode === 'mouth') {
      const a = x.by, c = kzOf(a); if (!a.alive || !c || headless(a) || a.downed > 0 || a.caught || (a.stun > 0.2 && x.t < 0.6 * x.T)) { fall(x); continue; } const u = x.t / x.T; if (x.hand) { /* FIGHT: a machine eats no flesh: it looks at what it has in its claw and throws it away */ handPt(c, 'R', _p); if (u >= 1 || lost(a, 'armR') > 0.25) { fall(x); x.vx += Math.cos(a.yaw) * -2.2 * a.R + Math.sin(a.yaw) * 1.2 * a.R; x.vz += Math.sin(a.yaw) * 2.2 * a.R + Math.cos(a.yaw) * 1.2 * a.R; continue; } _x.set(0.25 * Math.sin(x.t * 7) * (1 - u), -1, 0.15).normalize(); _z.crossVectors(_x, _y.set(0, 0, 1)).normalize(); _y.crossVectors(_z, _x); _m4.makeBasis(_x, _y, _z); _qa.setFromRotationMatrix(_m4); g.quaternion.copy(x.q0).slerp(_qa, smoothstep(0, 0.35, u)); _x.set(1, 0, 0).applyQuaternion(g.quaternion); g.position.copy(_p).addScaledVector(_x, -0.12 * x.len * x.R); continue; } if (u >= 1) { if (x.mass > 0) { a.massTarget += x.mass * (a.growth ?? 1); a.score += x.mass; a.hp = Math.min(1, a.hp + 0.06); } G.sfx('gulp', a.x, a.z, 0.8, a.R); dropPiece(x); L.splice(i, 1); continue; }
      mouthPt(c, lerp(0.25, 1, smoothstep(0.62, 1, u)), _p); _m4.extractRotation(c.bones.head.matrixWorld); _x.set(1, 0, 0).transformDirection(_m4); const sg = x.sp > 0 ? 1 : -1, big = x.len * x.R / a.R;   /* across the jaws, the far end hanging; at the end it goes in lengthwise */
      const fw = _y.set(Math.sin(a.yaw), 0, Math.cos(a.yaw)); _x.multiplyScalar(sg); _x.y -= 0.55 * Math.min(1, big); _x.addScaledVector(fw, 0.35 + 1.1 * smoothstep(0.6, 0.8, u)).normalize(); _x.y += 0.12 * Math.sin(x.t * 15) * (1 - u); _x.normalize(); _z.crossVectors(_x, _y.set(0, 1, 0)).normalize(); _y.crossVectors(_z, _x); _m4.makeBasis(_x, _y, _z); _qa.setFromRotationMatrix(_m4);
      g.quaternion.copy(x.q0).slerp(_qa, smoothstep(0, 0.3, u)); const k = 1 - 0.75 * smoothstep(0.6, 1, u), gr = lerp(0, x.grip, smoothstep(0, 0.3, u)) * (1 + 0.6 * smoothstep(0.55, 0.95, u)) * x.len * x.R * k; _x.set(1, 0, 0).applyQuaternion(g.quaternion); g.position.copy(_p).addScaledVector(_x, -gr); g.scale.setScalar(x.R * k); a._chewP = 1 - u; a.chew = Math.max(a.chew || 0, 0.12);
      if (GORE.on && u < 0.6 && (x.fx = (x.fx || 0) - dt) <= 0) { x.fx = 0.16; if (x.v.palKey === 'ferrox') G.fx.sparks(_p.x, _p.y, _p.z, Math.min(2.5, 0.2 * x.R), 3, 0xffc060); else if (G.fx.ichor) G.fx.ichor(_p.x, _p.y, _p.z, 0.4 * x.R, x.tint, 0, 0, 2); }
    } else if (x.mode === 'fall') {
      const wet = G.world && G.world.waterMat && g.position.y < 0 && !(G.ents.world && G.ents.world.mode === 'space'); x.vy -= (wet ? 1.2 : 12) * dt; if (wet) { const d = Math.exp(-2.5 * dt); x.vx *= d; x.vy *= d; x.vz *= d; } g.position.x += x.vx * dt; g.position.y += x.vy * dt; g.position.z += x.vz * dt; _qa.setFromAxisAngle(_y.set(Math.cos(x.ax), 0, Math.sin(x.ax)), x.sp * dt * (wet ? 0.3 : 1)); g.quaternion.premultiply(_qa); const h = G.ents.groundY(g.position.x, g.position.z) + 0.75 * x.rad * x.R;
      if (g.position.y <= h || x.t > 9) { g.position.y = Math.max(h, g.position.y); x.mode = 'lie'; x.t = 0; x.q0.copy(g.quaternion); _x.set(1, 0, 0).applyQuaternion(g.quaternion); _x.y = 0; if (_x.lengthSq() < 0.01) _x.set(1, 0, 0); _x.normalize(); _d.set(1, 0, 0).applyQuaternion(g.quaternion); x.q1 = new THREE.Quaternion().setFromUnitVectors(_d, _x).multiply(g.quaternion); G.sfx('hit', g.position.x, g.position.z, 0.6, x.R); if (x.R > 6) G.fx.dust(g.position.x, g.position.y, g.position.z, Math.min(20, x.len * x.R * 0.5), 5, 0xb0a898);
        if (x.mass > 0) { const n0 = G._chunks ? G._chunks.length : 0; if (dropPieces(G, x.v, x.mass, g.position.x + _x.x * 0.5 * x.len * x.R, g.position.y, g.position.z + _x.z * 0.5 * x.len * x.R, 1, Math.max(0.12, x.rad) * x.R * 1.1, _x.x, _x.z)) { x.e = G._chunks[G._chunks.length - 1]; if (G._chunks.length <= n0) x.e = null; } x.mass = 0; } }
    } else { if (x.t < 0.35) g.quaternion.copy(x.q0).slerp(x.q1, smoothstep(0, 0.35, x.t)); const gonee = x.e && !x.e.alive, end = x.k >= 0 ? 38 : 16; if (gonee && x.t < end) x.t = end; if (x.t > end) { const u = (x.t - end) / 0.8; g.scale.setScalar(x.R * Math.max(0.01, 1 - u)); if (u >= 1) { dropPiece(x); L.splice(i, 1); } } }
  }
}

// ------------------------------------------------------------------------------------------------ the heat ray on a body
export function burnBody(m, src, hit, dir, rad, dt, power) {
  if (!m || !(dt > 0) || m.human) return; if (m.lvBurn) { m.lvBurn(src, hit, dir, rad, dt, power); return; } const G = m.game, b = rec(m); if (!b || m.intro > 0) return; const c = kzOf(m), q = src && src.R ? src.R / m.R : 1, pw = power * clamp(Math.pow(q, 1.4), 0.03, 4), rr = clamp(rad / m.R, 0.02, 0.4);
  if (!c) { const k = guess(m, src || m); if (k > 0) { const p = b.L[k]; if (p.len >= 1) { p.hp -= BODY.burn * pw * dt / p.d.tough; if (p.hp <= 0) { if (b.hits > 0.8 || q > 1.5) lose(G, m, k, 0.4, src, 'burn'); else p.hp = 0.02; } } } return; }
  /* the skin point next to the hit, on the side the ray comes from */
  const S = sitesOf(c), T = siteLimbs(c); let bi = -1, bd = 1e18; _q.set(hit.x, hit.y, hit.z); for (let i = 0; i < S.n; i++) { if (T.k[i] >= 0 && b.L[T.k[i]] && b.L[T.k[i]].len < 1 && T.s[i] > b.L[T.k[i]].len - 0.03) continue; sitePos(c, i, _p, _n); const d = _p.distanceToSquared(_q), f = _n.x * dir.x + _n.y * dir.y + _n.z * dir.z; const x = d + (f > 0 ? (0.5 + f) * m.R * m.R : 0); if (x < bd) { bd = x; bi = i; } } if (bi < 0) return;
  const i3 = bi * 3; toBind(c, bi, _q); let x = S.P[i3], y = S.P[i3 + 1], z = S.P[i3 + 2]; const nx = S.N[i3], ny = S.N[i3 + 1], nz = S.N[i3 + 2]; { let dx = _q.x - x, dy = _q.y - y, dz = _q.z - z; const h = dx * nx + dy * ny + dz * nz; dx -= nx * h; dy -= ny * h; dz -= nz * h; const l = Math.hypot(dx, dy, dz), k = l > 0.14 ? 0.14 / l : 1; x += dx * k; y += dy * k; z += dz * k; }
  const k = T.k[bi], s = T.s[bi], L = limbs(c), lim = k > 0 && L[k] ? 0.8 * limbR(L[k], s, -1) : k === 0 ? 0.24 : m.palKey === 'ferrox' ? 0.3 : 0.46; b.hits += 0.25 * pw * dt; let w = null, wd = 1e9; for (const e of b.W) { const d = Math.hypot(e.x - x, e.y - y, e.z - z); if (d < Math.max(0.9 * e.r, rr + 0.05) && d < wd) { wd = d; w = e; } }
  if (!w) { w = wound(m, b, c, bi, x, y, z, nx, ny, nz, 0.03 + 0.25 * rr, 0.45, 'burn', lim); w.e = 0; }
  else { const t = Math.min(0.5, 1.4 * dt); w.x += (x - w.x) * t; w.y += (y - w.y) * t; w.z += (z - w.z) * t; }
  w.e += pw * dt; w.t = G.t; w.heat = Math.min(1, w.heat + 3.2 * dt * Math.min(1.5, power)); w.char = Math.min(1, w.char + 1.6 * dt); const to = Math.min(lim, 0.25 * rr + 0.17 * Math.pow(w.e, 0.55)); if (to > w.r) { w.r = w.r1 = to; if (w.r > 1.25 * w.r0) woundAt(c, w, nearSite(c, w.x, w.y, w.z)); } w.dk = Math.min(1.1, Math.max(w.dk, 0.4 + 0.2 * w.e)); b.acc = 9;
  if ((b.fx = (b.fx || 0) - dt) <= 0) { b.fx = 0.09; sitePos(c, bi, _p, _n); if (m.palKey === 'ferrox') G.fx.sparks(_p.x, _p.y, _p.z, Math.min(4, 0.5 * m.R), 7, 0xffd080); else { G.fx.sparks(_p.x, _p.y, _p.z, Math.min(3, 0.35 * m.R), 4, 0xffa050); if (GORE.on && G.fx.ichor && Math.random() < 0.4) G.fx.ichor(_p.x, _p.y, _p.z, 0.45 * m.R, m.pal.glowHex, _n.x, _n.z, 2); } if (G.fx.dust && Math.random() < 0.35) G.fx.dust(_p.x, _p.y, _p.z, Math.min(12, 0.35 * m.R), 1, 0x2a2624); }
  if (k > 0 && b.L[k] && b.L[k].len >= 1) { const p = b.L[k]; p.hp -= BODY.burn * pw * dt / p.d.tough; p.t = G.t; if (p.hp <= 0) { if (b.hits > 0.8 || q > 1.5) lose(G, m, k, s, src, 'burn'); else p.hp = 0.02; } }
}

// ------------------------------------------------------------------------------------------------ growing back
function grow(G, m, b, dt) {
  const calm = G.t - (m.lastHurt ?? -99) > BODY.calm && !(m.downed > 0) && !m.melV, reg = 1 + 0.4 * ((m.lvl && m.lvl.regen) | 0), dm = (m.massTarget || 0) - b.mt; b.mt = m.massTarget || 0; if (dm > 0) b.food = Math.min(6, b.food + 60 * dm / Math.max(1e-9, m.mass)); const eat = Math.min(b.food, 3 * dt); b.food -= eat; const t = dt * (calm ? 1 : BODY.busy) * reg + eat; let ch = false, any = false;
  for (const p of b.L) {
    if (p.heat > 0) { p.heat = Math.max(0, p.heat - dt / 4); ch = true; }
    if (p.len >= 1) { if (p.hp < 1) { any = true; if (calm) p.hp = Math.min(1, p.hp + BODY.heal * reg * dt + eat * 0.05); } continue; } any = true;
    const hd = p.id === 'head', pl = hd && m.isPlayer, tt = hd ? dt : t; p.wait = (p.wait ?? (pl ? p.d.waitP : p.d.wait)) - tt; if (p.wait > 0) continue; const T = pl ? p.d.growP : p.d.grow; p.g = (p.g || 0) + tt / T; const u = clamp(p.g, 0, 1); p.len = lerp(p.cut, 1, u); p.thin = (hd ? 0.5 : 0.42) * (1 - smoothstep(0.45, 1, u)); ch = true;
    if (m.palKey === 'ferrox' && (p.fx = (p.fx || 0) - dt) <= 0) { p.fx = 0.22; const c = kzOf(m); if (c && limbPoint(c, b.L.indexOf(p), p.len, _p, _d)) G.fx.sparks(_p.x, _p.y, _p.z, Math.min(2, 0.25 * m.R), 3, 0xbfe8ff); }
    if (u >= 1) { p.len = 1; p.hp = hd ? 1 : 0.6; p.wait = p.g = undefined; p.thin = 0; count(b); if (hd) { b.yaw = null; m.invuln = Math.max(m.invuln, m.isPlayer ? 1.2 : 0.4); if (m.isPlayer) m.hp = Math.max(m.hp, 0.4); } if (m.isPlayer && G.hud && G.hud.toast) G.hud.toast('YOUR ' + nameOf(p.id) + ' IS BACK', '', 'ability'); }
  }
  for (let i = b.W.length - 1; i >= 0; i--) { const w = b.W[i], life = (w.kind === 'burn' ? BODY.burnLife : BODY.woundLife) * (0.5 + 1.4 * w.r1) / reg; any = true; w.age = (w.age || 0); const a = (G.t - w.t) / life; if (w.heat > 0) { w.heat *= Math.exp(-dt / 2.4); if (w.heat < 0.01) w.heat = 0; ch = true; } if (w.char > 0 && a > 0.3) { w.char = Math.max(0, w.char - dt * 0.05); ch = true; } if (a > 0.4) { w.r = w.r1 * (1 - smoothstep(0.4, 1, a)); ch = true; } if (a >= 1 || a < -1) { b.W.splice(i, 1); ch = true; } }
  if (ch) { b.acc += dt; if (b.acc > (LO ? 0.25 : 0.1)) { b.acc = 0; touch(b); } } return any;
}
export function bodyTick(G, dt) {
  const cin = !!((G.cine && G.cine.active) || (G.scale && G.scale.cin));
  for (const m of G.monsters) {
    const b = m.body; if (!b) { const c = kzOf(m); if (c && c.BD && c.BD.on) drawBody(c, null, G); /* a creature used again after a restart */ continue; } if (!m.alive && !m.swallowed) continue; if ((cin && !b.cine) || m.intro > 0) { if (b.n || b.W.length) resetBody(m); } b.cine = cin; if (m.body !== b) continue;
    const c = kzOf(m); if (c && b.form !== c.form) { if (b.form) reseat(b, c); b.form = c.form; touch(b); }
    if (m.alive) grow(G, m, b, dt); if (c) drawBody(c, b, G);
    if (headless(m)) { m.in.x = m.in.z = 0; m.in.bite = m.in.breath = false; m.breathOn = false; m.wind = null; if (b.yaw === null) b.yaw = m.yaw; if (!m.isRemote && !m.melV) { m.yaw = b.yaw; m.applyTransform(); } else b.yaw = m.yaw; if (GORE.on && b.L[0].len <= b.L[0].cut + 0.001 && (b.hf = (b.hf || 0) - dt) <= 0 && c && limbPoint(c, 0, b.L[0].len, _p, _d)) { b.hf = 0.5 + 0.12 * (G.t - b.L[0].t0); if (m.palKey === 'ferrox') G.fx.sparks(_p.x, _p.y, _p.z, Math.min(3, 0.3 * m.R), 8, 0xffc060); else if (G.fx.ichor) G.fx.ichor(_p.x, _p.y, _p.z, 0.8 * m.R, m.pal.glowHex, _d.x, _d.z, 5); } }
    else if (b.n) { const k = turnK(m); if (k < 1 && b.py !== undefined && !m.isRemote && !(m.mel && m.mel.on)) { const d = angDiff(b.py, m.yaw); if (Math.abs(d) < 1) m.yaw = b.py + d * k; } }
    b.py = m.yaw;
  }
  tickPieces(G, dt); bodyHud(G, dt);
}
/** the body changed its form (it grew): wounds move to the nearest skin of the new one */
function reseat(b, c) { for (const w of b.W) { const S = sitesOf(c), i = nearSite(c, w.x, w.y, w.z); if (i < 0) continue; w.x = S.P[i * 3]; w.y = S.P[i * 3 + 1]; w.z = S.P[i * 3 + 2]; w.nx = S.N[i * 3]; w.ny = S.N[i * 3 + 1]; w.nz = S.N[i * 3 + 2]; w.ax = undefined; woundAt(c, w, i); w.r0 = w.r1; } }
export function resetBody(m) { if (!m) return; const b = m.body; m.body = null; const c = kzOf(m); if (b && c) drawBody(c, null, m.game); if (b && m.lvReset) m.lvReset(); }

// ------------------------------------------------------------------------------------------------ by hand (tests, Free Play) and online
/** take a part off now */
export function tearPart(m, id, by = null, how = 'bite') { const b = rec(m); if (!b || !hasPart(m, id)) return false; const k = b.ids.indexOf(id); if (k < 0 || b.L[k].len < 1) return false; return lose(m.game, m, k, 0, by, how); }
/** put it back now */
export function growPart(m, id) { const p = part(m, id); if (!p) return; p.len = 1; p.hp = 1; p.thin = p.heat = 0; p.wait = p.g = undefined; count(m.body); m.body.yaw = null; touch(m.body); }
/** online: the lengths of the limbs as a short list, null when whole; the other PC shows the same losses (js/net.js, js/coop.js) */
export function packBody(m) { const b = m.body; return b && b.n ? b.L.map((p) => (p.len >= 1 ? 100 : Math.round(p.len * 99))) : 0; }
export function unpackBody(m, a) {
  if (!Array.isArray(a)) { if (m.body && m.body.n) for (const p of m.body.L) if (p.len < 1 && m.game.t - p.t > 1.2) growPart(m, p.id); return; } const b = rec(m); if (!b) return;
  a.forEach((x, k) => { const p = b.L[k]; if (!p) return; if (x < 100 && p.len >= 1) { if (m.game.t - p.t > 0.4 || p.t0 === undefined) lose(m.game, m, k, x / 99, null, 'net'); } else if (x >= 100 && p.len < 1) { if (m.game.t - p.t > 1.2) growPart(m, p.id); } else if (x < 100) { p.wait = 1; p.len = x / 99; p.thin = 0.42 * (1 - clamp((p.len - p.cut) / (1 - p.cut), 0, 1)); } }); touch(b);
}
export { rec as bodyRec, axisAt };
