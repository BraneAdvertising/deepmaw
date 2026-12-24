// DEEPMAW online co-op SURVIVAL: two people, each on their own PC, outlast the CPU monsters together. Rides on js/net.js (same lobby, link and events).
// Authority: the host's PC runs every monster (on the guest's PC they follow the host's reports: MirrorBrain), the clock, every swallow, the helicopter and
// the end. Each PC owns its OWN survivor: it moves it, takes the damage that PC shows it (stomps, cars, debris, crossfire...) and reports pose + state.
// Revive: a lethal hit that is not a swallow knocks a survivor DOWN (crawl only, bleeds out in BLEED_T s). The teammate holds E / pad X / touch REVIVE next
// to them for REVIVE_T s; the reviver's PC counts the hold and reports a revive counter that the downed survivor's PC applies. Swallowed = out for good: that
// player spectates the teammate. Evacuation: everyone up and alive must board (the helicopter waits for them until its countdown ends); a downed one must be
// revived first. Hooks: game.js (resetSession spawns the teammate, checkEnd, the camera focus, the end screen numbers), net.js (snapshots, events, lobby
// config), survivor.js (onLethal / onKoHit / tickHook, survivalAI targets), evac.js (evacRule), endings.js (scene), ui.js (frame / hud / tag / map).
import * as THREE from 'three';
import { clamp, dampAngle } from './util.js'; import { packBody, unpackBody } from './body.js';   /* BODY */
import { HUMAN_PAL, makeHuman, animate as humanAnimate, die as humanDie } from './survivor.js';
import { Evac, BOARD_D } from './evac.js';
import { SEA } from './world.js';
import { fmtDist } from './units.js';   /* the Units setting */

export const TEAM_ID = 9;                        // the guest's survivor (the host's is id 0, the CPU monsters 1..n) - the same on both PCs
export const BLEED_T = 30, REVIVE_T = 3, REVIVE_D = 2.4;
const REVIVE_HP = 0.4, KO_HIT = 5, BOARD_HOLD = 8;   // health after a revive, bleed-out seconds lost to a hit while down, last evac seconds in which you may board without your downed friend
const CASTS = ['roar', 'dash', 'stomp', 'whirl', 'bite'], EST = ['inbound', 'descend', 'landed', 'boarding', 'leaving'];
const ST = { ok: 0, ko: 1, dead: 2, aboard: 3, eaten: 4, dying: 5 };
const f3 = (v) => Math.round((+v || 0) * 1000) / 1000;
const now = () => performance.now();
const fmt = (s) => { s = Math.max(0, Math.ceil(s)); return Math.floor(s / 60) + ':' + String(s % 60).padStart(2, '0'); };
export const MATE_PAL = Object.assign({}, HUMAN_PAL, { name: 'Your friend', title: 'Survivor', ui: '#62d6ff', glowHex: 0x62d6ff, colors: Object.assign({}, HUMAN_PAL.colors, { glow: '#62d6ff' }) });

/** game.js resetSession: turn a fresh Monster into the friend's survivor (moved by js/coop.js from the other PC's reports) */
export function teamMate(m, cfg) { makeHuman(m, cfg); m.isPlayer = false; m.mate = true; m.pal = MATE_PAL; m.name = 'Your friend'; m.invuln = 0; return m; }

/** the line under the end-screen title, from this player's side */
export function teamLine(own, mo) {
  if (own === 'escaped') return mo === 'escaped' ? 'BOTH ESCAPED' : mo === 'stranded' ? 'YOU ESCAPED — your friend was left behind' : mo === 'left' ? 'YOU ESCAPED — your friend had left the match' : 'YOU ESCAPED — your friend didn\'t make it';
  if (own === 'stranded') return mo === 'escaped' ? 'YOUR FRIEND ESCAPED — you were left behind' : mo === 'stranded' ? 'BOTH LEFT BEHIND — you outlasted the clock together' : 'LEFT BEHIND — your friend didn\'t make it';
  if (mo === 'escaped') return 'YOUR FRIEND ESCAPED — you didn\'t make it';
  if (mo === 'stranded') return 'YOUR FRIEND OUTLASTED THE CLOCK — but was left behind';
  if (mo === 'left') return (own === 'eaten' ? 'DEVOURED' : 'YOU DIED') + ' — your friend had left the match';
  return 'NOBODY MADE IT';
}

// ------------------------------------------------------------------ a CPU monster on the guest's PC: follows the host's reports (pose, input, casts, prey)
class MirrorBrain {
  constructor(m, co) { this.m = m; this.co = co; this.d = { name: 'Normal' }; this.seen = null; this.snap = true; this.prey = null; this.huntT = 0; this.mode = 'forage'; }
  update(dt) {
    const m = this.m, co = this.co, s = co.mon[m.id]; if (!s) { m.in.x = m.in.z = 0; m.in.breath = false; return; }
    const d = s.d, [, x, z, yaw, fy, vx, vz, ix, iz, look, br, prey] = d; if (s.bd !== d) { s.bd = d; unpackBody(m, d[19]); } /* BODY */
    if (m.intro <= 0) {
      const age = Math.min(0.25, (now() - s.at) / 1000), tx = x + vx * age, tz = z + vz * age, dx = tx - m.x, dz = tz - m.z;
      if (this.snap || Math.hypot(dx, dz) > 6 * m.R + 4) { m.x = tx; m.z = tz; this.snap = false; } else { const k = 1 - Math.exp(-12 * dt); m.x += dx * k; m.z += dz * k; }
      m.vx = vx; m.vz = vz; m.yaw = dampAngle(m.yaw, yaw, 14, dt);
    }
    m.faceYaw = fy; m.aimYaw = d[17] ?? undefined; m.aimPit = d[18] ?? undefined; m.in.x = ix; m.in.z = iz; m.in.look = look; m.in.breath = !!br; m.guardYaw = Math.hypot(ix, iz) > 0.05 && ix * Math.sin(yaw) + iz * Math.cos(yaw) < 0.6 * Math.hypot(ix, iz) ? yaw : undefined;   /* DUEL: the host's monster steps aside or back while it faces its rival */
    this.prey = prey >= 0 ? co.byId(prey) : null; this.huntT = prey >= 0 ? co.g.t + 0.5 : 0;   /* the HUD's 'HUNTING YOU' */
    const c = d.slice(12, 17); if (!this.seen) this.seen = c.slice();
    for (let i = 0; i < CASTS.length; i++) { const n = c[i] | 0; if (n > (this.seen[i] | 0)) { this.seen[i] = n; this.mirror(CASTS[i], fy); } }
  }
  mirror(id, fy) {
    const m = this.m; if (!m.alive) return;
    if (id === 'bite') { m.cd.bite = 0; m.bite(); return; }
    const st = m.stun, air = m.air; m.cd[id] = 0; if (!(m.lvl[id] > 0)) m.lvl[id] = 1; m.stun = 0; m.air = false; if (id === 'roar') m.faceYaw = fy;
    m.cast(id); m.stun = st; if (id !== 'stomp') m.air = air;
  }
}

// ------------------------------------------------------------------
export class Coop {
  constructor(net, g) {
    this.net = net; this.g = g; this.host = net.host; g.coop = this;
    this.me = g.player; this.mate = g.monsters.find((m) => m.human && m !== g.player); this.team = [this.me, this.mate]; this.cpu = g.monsters.filter((m) => !m.human);
    this.mon = {}; this.cnt = {}; this.peer = null; this.pose = null; this.snapMate = true;
    this.rv = 0; this.revN = 0; this.seenRev = 0; this.lock = 0; this.koHold = 0; this.mateRv = 0; this.given = 0; this.got = 0; this.nearKo = false; this.mateD = 0;
    this.out = {}; this.outT = {}; this.final = null; this.done = false; this.line = ''; this.lastOut = null; this._lh = this.me.lastHurt; this._v = new THREE.Vector3();
    const me = this.me, mate = this.mate;
    // own survivor: E / pad X / the touch REVIVE button revive (held), they never dive; a lethal hit knocks you down
    const c0 = me.cast; me.cast = (id) => (id === 'whirl' ? false : c0(id));
    me.onLethal = (src, kind) => this.knockDown(src, kind); me.onKoHit = (src, kind) => this.koHit(src, kind); me.tickHook = (dt) => this.aboardTick(me, dt);
    // the friend's survivor: moved by the other PC's reports, hurt only there
    mate.tickHook = (dt) => this.remoteTick(dt); mate.hurt = () => 0; mate.stunFor = () => {}; mate.cast = () => false; mate.bite = () => {};
    // swallows: remember the eater; the host reports every swallow (monster or survivor) to the guest
    const sw = g.swallow.bind(g); g.swallow = (a, o) => { const was = o.swallowed; sw(a, o); if (!was && o.swallowed) { o.eatenBy = a; if (o.human) this.markOut(o, 'eaten'); if (this.host) net.event('sw', a.id, o.id); } }; g.swallow.net = true;   /* js/net.js unhook */
    if (this.host) for (const m of this.cpu) this.count(m); else for (const m of this.cpu) { m.brain = new MirrorBrain(m, this); m.isRemote = true; }
    try { this.buildUi(); } catch (e) { console.error('coop ui', e); }
  }
  byId(id) { return this.g.monsters.find((m) => m.id === id); }
  other(s) { return s === this.me ? this.mate : this.me; }
  /** '' while the survivor is still in the match (up, down or aboard), else why it is out */
  outOf(s) { return this.out[s.id] || (s.swallowed ? 'eaten' : !s.alive ? 'died' : ''); }
  inPlay(s) { return !this.outOf(s); }
  targets() { return this.team.filter((s) => this.inPlay(s)); }
  /** host: count every cast / bite of a CPU monster, so the guest's copy repeats it */
  count(m) {
    const c = (this.cnt[m.id] = [0, 0, 0, 0, 0]), oc = m.cast.bind(m), ob = m.bite.bind(m);
    m.cast = (id) => { const r = oc(id), i = CASTS.indexOf(id); if (r && i >= 0) c[i]++; return r; };
    m.bite = () => { const c0 = m.cd.bite; ob(); if (m.cd.bite > c0 + 0.01) c[4]++; };
  }
  markOut(s, why) {
    if (this.out[s.id]) return; this.out[s.id] = why; this.outT[s.id] = this.g.t; this.lastOut = s; s.ko = false;
    const h = this.g.hud; if (!h || !h.toast) return;
    if (s === this.me) { if (this.inPlay(this.mate)) h.toast(why === 'eaten' ? 'YOU WERE EATEN' : 'YOU DIED', 'Spectating your friend — hang in there', 'swallow'); }
    else if (why === 'died') h.toast('YOUR FRIEND DIED', this.inPlay(this.me) ? 'You are on your own now' : '', 'swallow');
    else if (why === 'eaten' && this.inPlay(this.me)) setTimeout(() => { try { if (this.g.coop === this && !this.done) h.toast('YOU ARE ON YOUR OWN', 'Survive for both of you', 'swallow'); } catch (e) { /* gone */ } }, 1800);
  }

  // ---------------------------------------------------------------- link (net.js)
  /** what this PC adds to its 20 Hz report */
  report(s) {
    const me = this.me, g = this.g;
    const st = me.swallowed ? ST.eaten : me.aboard ? ST.aboard : !me.alive ? ST.dead : me.dead ? ST.dying : me.ko ? ST.ko : ST.ok;
    const o = { sv: [f3(me.hp), st, f3(me.bleed || 0), f3(this.rv), this.revN, f3(me.diveT || 0), me.air ? 1 : 0, me.inWater ? 1 : 0, me.inside ? 1 : 0, f3(me.crouch || 0)] };
    if (this.host) {
      o.mo = this.cpu.map((m) => { const B = m.brain, pr = B && B.prey && B.huntT > g.t ? B.prey.id : -1; return [m.id, f3(m.x), f3(m.z), f3(m.yaw), f3(m.faceYaw ?? m.yaw), f3(m.vx), f3(m.vz), f3(m.in.x), f3(m.in.z), f3(m.in.look || 0), m.in.breath ? 1 : 0, pr, ...(this.cnt[m.id] || [0, 0, 0, 0, 0]), m.mv ? f3(m.mv.yaw) : null, m.mv ? f3(m.mv.pit) : null, packBody(m)]; });   /* MOVES 17, 18: where the beam points; BODY 19: missing limbs */
      const E = g.evac; if (E) o.ev = [f3(E.left), EST.indexOf(E.state)];
    }
    s.co = o;
  }
  hear(dm) {
    if (!dm || !dm.co) return; this.peer = dm.co; if (dm.me) this.pose = { me: dm.me, at: now() };
    if (!this.host && dm.co.mo) { const t = now(); for (const r of dm.co.mo) this.mon[r[0]] = { d: r, at: t }; }
  }
  /** events: true when handled here */
  onEvent(e) {
    const g = this.g, t = e[1];
    if (t === 'evac') { if (!g.evac) { try { g.evac = new Evac(g, { lz: { x: e[2], y: e[3], z: e[4] } }); } catch (err) { console.error('coop evac', err); } } return true; }
    if (t === 'board') { const s = this.byId(e[2]); if (s && !s.aboard) this.board(s, false); return true; }
    if (t === 'cend') { this.applyEnd(e[2], e[3]); return true; }
    return false;
  }
  /** the match starts: the guest's survivor joins the host's, so the two start side by side */
  begin() {
    const g = this.g, me = this.me, mate = this.mate; this.snapMate = true;
    if (this.host || !this.pose) return;
    const [x, y, z] = this.pose.me; mate.x = x; mate.y = y; mate.z = z; const p = this.freeSpot(x, z);
    me.x = p.x; me.z = p.z; me.y = Math.max(me.ground(me.x, me.z, y + 50), SEA - 1.2); me.vx = me.vz = 0; me.applyTransform();
    g.camYaw = me.yaw; g.camCur = null; g.camSmooth = 0; if (g.camTarget) g.camTarget.set(me.x, me.y + 1, me.z);
  }
  freeSpot(x, z) {
    const C = this.g.city, gy = (px, pz) => this.me.ground(px, pz, 80);
    for (const r of [1.6, 2.4, 3.4]) for (let i = 0; i < 8; i++) { const a = i * Math.PI / 4 + 0.4, px = x + Math.cos(a) * r, pz = z + Math.sin(a) * r, y = gy(px, pz); if (y < SEA + 0.3) continue; if (C && C.solidAt && (C.solidAt(px, y + 0.9, pz) || C.solidAt(px, y + 1.6, pz))) continue; return { x: px, z: pz }; }
    return { x: x + 0.8, z: z + 0.8 };
  }

  // ---------------------------------------------------------------- per step (net.preStep, both PCs)
  preStep(dt) {
    if (!this.g || this.g.coop !== this) return;
    this.applyPeer(dt); this.reviveTick(dt); this.bleedTick(dt);
    for (const s of this.team) if (!this.out[s.id]) { if (s.swallowed) this.markOut(s, 'eaten'); else if (!s.alive) this.markOut(s, 'died'); }
  }
  /** the friend's report: health, down / dying / dead, revives they gave me */
  applyPeer(dt) {
    const m = this.mate, S = this.peer && this.peer.sv; if (!S || this.out[m.id] === 'left') return;
    const [hp, st, bleed, rv, revN] = S; this.koHold = Math.max(0, this.koHold - dt);
    if (!m.swallowed && m.alive) {
      m.hp = hp; m.bleed = bleed;
      const ko = st === ST.ko && this.koHold <= 0;
      if (ko && !m.ko) { m.ko = true; m.hit = 1; if (this.inPlay(this.me) && !this.me.aboard) this.g.hud.toast('YOUR FRIEND IS DOWN', this.reviveHint() + ' next to them to revive', 'swallow'); }
      else if (!ko && st !== ST.ko) m.ko = false;
      if ((st === ST.dying || st === ST.dead) && !m.dead) { m.koDead = m.ko || m.koDead; m.ko = false; m.dead = 1.6; }
      if (st === ST.dead) { m.alive = false; this.markOut(m, 'died'); }
      if (st === ST.aboard && !m.aboard && this.g.evac && !this.host) this.board(m, false);
    }
    this.mateRv = rv;   /* the friend's revive hold on ME (0..1): pauses my bleed-out, fills my bar */
    if (revN > this.seenRev) { this.seenRev = revN; const me = this.me; if (me.ko && me.alive && !me.dead) this.revived(); }
  }
  reviveHint() { const g = this.g; return document.body.classList.contains('touch') ? 'Hold REVIVE' : g.pad && g.pad.on ? 'Hold X' : 'Hold E'; }
  held() {
    const g = this.g; if (g.paused || (g.cine && g.cine.active)) return false; if (g.keys && g.keys.KeyE) return true;
    const pd = g.pad; if (pd && pd.on && pd.down(2)) return true;
    const t = g.touch; if (t && t.ptr) for (const p of t.ptr.values()) if (p.btn === 'whirl') return true;
    return false;
  }
  /** me reviving my downed friend */
  reviveTick(dt) {
    const me = this.me, m = this.mate, g = this.g; this.lock = Math.max(0, this.lock - dt);
    const can = me.alive && !me.dead && !me.ko && !me.aboard && !me.swallowed && m.alive && m.ko && !m.swallowed && !m.dead, d = Math.hypot(m.x - me.x, m.z - me.z);
    this.mateD = d; this.nearKo = can && d < REVIVE_D;
    if (me.lastHurt !== this._lh) { this._lh = me.lastHurt; if (this.rv > 0.02) { this.rv = 0; this.lock = 0.8; this.flash = { t: 1.4, txt: 'REVIVE INTERRUPTED' }; } }
    if (this.nearKo && this.held() && this.lock <= 0) {
      this.rv += dt / REVIVE_T;
      if (this.rv >= 1) { this.rv = 0; this.revN++; this.given++; this.lock = 1; this.koHold = 1; m.ko = false; m.hp = REVIVE_HP; m.bleed = 0; g.hud.toast('YOUR FRIEND IS BACK UP', 'Stick together', 'ability'); try { g.audio.play('ui', null, null, 0.9); } catch (e) { /* no audio */ } }
    } else if (this.rv > 0) { if (!this.nearKo && this.rv > 0.05) this.flash = { t: 1.4, txt: 'REVIVE INTERRUPTED' }; this.rv = 0; }
  }
  /** own survivor: a lethal hit that is not a swallow. false = die as in single player (nobody left who could come for you) */
  knockDown() {
    const me = this.me, m = this.mate; if (!(m.alive && !m.swallowed && !m.aboard && !m.dead && this.inPlay(m))) return false;
    me.ko = true; me.hp = 0; me.bleed = BLEED_T; me.diveT = 0; me.in.x = me.in.z = 0; me.invuln = Math.max(me.invuln, 0.6); me.winded = 0; return true;   /* the big YOU ARE DOWN panel (frame) says it */
  }
  koHit() { const me = this.me, g = this.g; if (g.t - (me._koHitT ?? -9) < 0.5) return 0; me._koHitT = g.t; me.bleed = Math.max(0, (me.bleed || 0) - KO_HIT); me.hit = 1; me.lastHurt = g.t; if (g.fx) g.fx.addShake(0.3); return 1e-9; }
  bleedTick(dt) {
    const me = this.me; if (!me.ko || !me.alive || me.dead) return;
    if (!(this.mateRv > 0.01)) me.bleed -= dt;   /* a friend at your side holding you stops the clock */
    if (me.bleed <= 0) { me.ko = false; me.koDead = true; humanDie(me, null, 'bleed'); me.deathMsg = 'You bled out before your friend could reach you.'; }
  }
  revived() { const me = this.me, g = this.g; me.ko = false; me.koDead = false; me.hp = REVIVE_HP; me.bleed = 0; me.invuln = 1.5; me.stun = 0.45; me.lastHurt = g.t; this.got++; g.hud.toast('BACK ON YOUR FEET', 'Your friend pulled you up', 'ability'); try { g.audio.play('ui', null, null, 0.9); } catch (e) { /* no audio */ } }

  // ---------------------------------------------------------------- the bodies
  /** the friend's survivor on this PC: follows their reports (dead reckoning + smoothing), animated by survivor.js */
  remoteTick(dt) {
    const m = this.mate, P = this.pose, S = this.peer && this.peer.sv;
    m.anim.t += dt; m.hit = Math.max(0, m.hit - dt * 2.4); m.diveT = Math.max(0, (m.diveT || 0) - dt); if (m.dead > 0) m.dead = Math.max(0.0001, m.dead - dt);
    if (m.aboard) { this.ride(m); return true; }
    if (P) {
      const [x, y, z, yaw, , vx, vz] = P.me, age = Math.min(0.25, (now() - P.at) / 1000), tx = x + vx * age, tz = z + vz * age, dx = tx - m.x, dz = tz - m.z;
      if (this.snapMate || Math.hypot(dx, dz) > 6) { m.x = tx; m.z = tz; m.y = y; this.snapMate = false; } else { const k = 1 - Math.exp(-12 * dt); m.x += dx * k; m.z += dz * k; m.y += (y - m.y) * (1 - Math.exp(-14 * dt)); }
      m.vx = vx; m.vz = vz; m.yaw = dampAngle(m.yaw, yaw, 14, dt);
    }
    if (S) { m.air = !!S[6]; m.inWater = !!S[7]; m.inside = !!S[8]; m.crouch = +S[9] || 0; /* ---- HOUSE ---- the friend's crouch (older peers send none) */ const dv = S[5] > 0.05; if (dv && !m._dv) m.diveT = S[5]; m._dv = dv; }
    const spd = Math.hypot(m.vx || 0, m.vz || 0); humanAnimate(m, dt, spd, spd > 5); m.updateMouth(); m.applyTransform();
    return true;
  }
  aboardTick(s) { if (!s.aboard) return false; this.ride(s); return true; }
  ride(s) { const E = this.g.evac; if (E) { s.x = E.act.x; s.z = E.act.z; s.y = E.act.y + 1; } s.vx = s.vz = 0; s.in.x = s.in.z = 0; }
  board(s, emit) {
    const g = this.g, E = g.evac; if (!E || s.aboard) return; s.aboard = true; s.ko = false; E.board(s); if (emit) this.net.event('board', s.id);
    if (s === this.me) g.hud.toast('YOU ARE ABOARD', this.inPlay(this.mate) && !this.mate.aboard ? 'Waiting for your friend…' : 'Hold on tight', 'tier'); else if (this.inPlay(this.me)) g.hud.toast('YOUR FRIEND IS ABOARD', this.me.aboard ? '' : 'Get to the helicopter!', 'tier');
  }

  // ---------------------------------------------------------------- the match (host)
  /** game.js checkEnd in co-op (host only): the clock, the evacuation, the team wipe */
  checkEnd(dt) {
    const g = this.g; if (this.done) return;
    if (g.timeLeft !== Infinity) g.timeLeft -= dt;
    const live = this.targets();
    if (!live.length) { if (!g.swallowAnims.length) this.finish('wipe'); return; }
    if (g.timeLeft <= 0 && !g.evac) {
      const a = live.find((s) => !s.ko && !s.dead) || live[0];
      try { g.evac = new Evac(g, { anchor: a }); this.net.event('evac', f3(g.evac.lz.x), f3(g.evac.lz.y), f3(g.evac.lz.z)); } catch (e) { console.error('coop evac', e); this.finish('evac'); }
    }
  }
  /** evac.js update in co-op: the host boards whoever reaches the helicopter and sends it off; the guest follows the host's countdown */
  evacRule(E, low) {
    if (this.done) return;
    if (!this.host) { const p = this.peer && this.peer.ev; if (p) { E.left = p[0]; if (EST[p[1]] === 'landed' && E.state !== 'landed' && E.state !== 'leaving') { E.state = 'landed'; E.st = 0; E.act.y = E.lz.y; } } return; }
    const near = E.state === 'landed' || (E.state === 'descend' && low < 3), A = E.act;
    for (const s of this.team) {
      if (!near || s.aboard || !this.inPlay(s) || s.ko || !s.alive || s.dead || Math.hypot(s.x - A.x, s.z - A.z) >= BOARD_D) continue;
      const o = this.other(s); if (o.ko && this.inPlay(o) && E.left > BOARD_HOLD) continue;   /* not while your friend lies downed: revive them first (until the last seconds) */
      this.board(s, true);
    }
    const up = this.team.filter((s) => this.inPlay(s) && !s.ko && !s.aboard), ab = this.team.filter((s) => s.aboard && this.inPlay(s));
    if ((ab.length && !up.length) || E.left <= 0) this.finish('evac');
  }
  finish(why) {
    if (this.done) return;
    const list = this.team.map((s) => { const o = this.outOf(s); return [s.id, o || (s.aboard ? 'escaped' : why === 'evac' ? 'stranded' : 'died'), s.eatenBy ? s.eatenBy.id : -1]; });
    this.net.event('cend', list, why); this.applyEnd(list, why);
  }
  /** both PCs: the host's verdict ends the match (each PC then films its own side) */
  applyEnd(list) {
    if (this.final) return; this.done = true; this.final = {}; const g = this.g;
    for (const [id, o, eid] of list) { this.final[id] = o; const s = this.byId(id); if (s && eid >= 0 && !s.eatenBy) s.eatenBy = this.byId(eid); }
    const own = this.final[this.me.id] || 'died', mo = this.final[this.mate.id] || 'died'; if (g.evac) g.evac.result = own;
    if (!this.lastOut || this.outOf(this.lastOut) === '') this.lastOut = own !== 'escaped' && own !== 'stranded' ? this.me : this.mate;
    this.line = teamLine(own, mo); const kind = own === 'escaped' || own === 'stranded' ? 'victory' : 'defeat';
    this.net.allowEnd = true; try { g.end(kind, this.line); } finally { this.net.allowEnd = false; }
  }
  /** host: the guest's PC went silent - play on alone */
  peerLost() {
    const m = this.mate; if (!this.out[m.id] && this.inPlay(m)) this.out[m.id] = 'left';
    if (m.alive && !m.swallowed) { m.alive = false; m.ko = false; if (m.model && m.model.group) m.model.group.visible = false; }
    const h = this.g.hud; if (h && h.toast) h.toast('YOUR FRIEND LEFT', 'You are on your own now', 'swallow');
  }

  // ---------------------------------------------------------------- what the rest of the game asks
  /** the camera's subject (game.js): the teammate while you spectate (eaten, dead or aboard); the eater for a moment after you were swallowed */
  focus() {
    const me = this.me, m = this.mate, g = this.g; if (g.cine && g.cine.active) return null;
    if (!(me.swallowed || !me.alive || me.aboard)) return null;
    if (me.swallowed && me.eatenBy && me.eatenBy.alive && g.t - (this.outT[me.id] ?? g.t) < 2.6) return me.eatenBy;
    return m.alive && !m.swallowed && !m.aboard ? m : null;
  }
  /** the end cut-scene for this PC (endings.js pick) */
  scene(EN, g, kind, msg) {
    const own = (this.final && this.final[this.me.id]) || '', mo = (this.final && this.final[this.mate.id]) || '', m = this.mate;
    if (!own) return null;
    const near = (h) => { const x = EN.nearest(g, h); return x && Math.hypot(x.x - h.x, x.z - h.z) < 160 ? x : null; };   /* the farewell roar shot only for a monster that is actually there */
    if (own === 'escaped') return EN.escape(g, msg, { aboard: !!this.me.aboard, sub: msg, mon: near(this.me) });
    if (own === 'stranded') return EN.stranded(g, msg, { sub: msg });
    if (mo === 'escaped' && g.evac) return EN.escape(g, msg, { hero: m, aboard: true, mon: near(m), title: 'YOUR FRIEND ESCAPED', sub: 'You didn\'t make it out.' });
    if (mo === 'stranded' && g.evac) return EN.stranded(g, msg, { hero: m, title: 'LEFT BEHIND', sub: 'Your friend outlasted the clock, but the helicopter could not wait.' });
    const last = mo === 'left' ? this.me : this.lastOut || this.me, title = mo === 'left' ? (own === 'eaten' ? 'DEVOURED' : 'YOU DIED') : 'NOBODY MADE IT', sub = last === this.me ? (this.me.deathMsg || msg) : 'Your friend was the last to fall.';
    if (last.swallowed && last.eatenBy) return EN.survDevour(g, last.eatenBy, msg, { hero: last, title, sub });
    return EN.died(g, msg, { hero: last, title, sub });
  }
  /** end-screen numbers (game.js endScreen -> ui.js showEndSurv) */
  result() {
    const f = this.final || {}, own = f[this.me.id] || '', mo = f[this.mate.id] || this.outOf(this.mate) || '', ea = this.mate.eatenBy;
    const mateTxt = { escaped: 'Escaped', stranded: 'Left behind', eaten: ea ? `Eaten by ${ea.name}` : 'Eaten', died: 'Did not make it', left: 'Left the match' }[mo] || 'Still out there';
    return { own, mate: mo, line: this.line || 'The match ended: the connection was lost.', mateTxt, given: this.given, got: this.got };
  }
  /** ui.js survTick: a teammate's / a monster's status line in the top-right panels (null = the usual one) */
  tag(g, m, dist) {
    if (m === this.mate) {
      const o = this.outOf(m), d = dist(Math.hypot(m.x - this.me.x, m.z - this.me.z));
      if (o === 'eaten') return ['EATEN', '', 'skull']; if (o === 'died') return ['DID NOT MAKE IT', '', 'skull']; if (o === 'left') return ['LEFT THE MATCH', '', 'skull'];
      if (m.aboard) return ['ABOARD', 'truce', 'up']; if (m.ko) return ['DOWN! REVIVE · ' + d, 'danger', 'skull']; return ['FRIEND · ' + d, 'truce', 'up'];
    }
    const B = m.brain; if (m.alive && m.intro <= 0 && B && B.prey === this.mate && B.huntT > g.t && this.inPlay(this.mate)) return ['HUNTING YOUR FRIEND', 'danger', 'skull'];
    return null;
  }

  // ---------------------------------------------------------------- HUD
  buildUi() {
    if (!document.getElementById('coop-css')) { const st = document.createElement('style'); st.id = 'coop-css'; st.textContent = CSS; document.head.appendChild(st); }
    const host = document.getElementById('hud'); if (!host) return;
    const el = document.createElement('div'); el.id = 'coop';
    el.innerHTML = '<div class="co-mk"><i><b></b></i><span class="nm"></span><span class="ds"></span></div><div class="co-spec"></div><div class="co-down"><h4>YOU ARE DOWN</h4><div class="bar"><i></i></div><p></p></div><div class="co-rv"><p></p><div class="bar"><i></i></div></div>';
    host.appendChild(el); const q = (s) => el.querySelector(s);
    this.el = { root: el, mk: q('.co-mk'), mkI: q('.co-mk b'), mkN: q('.co-mk .nm'), mkD: q('.co-mk .ds'), spec: q('.co-spec'), down: q('.co-down'), downB: q('.co-down .bar i'), downT: q('.co-down h4'), downP: q('.co-down p'), rv: q('.co-rv'), rvP: q('.co-rv p'), rvB: q('.co-rv .bar i'), rvBar: q('.co-rv .bar') };
    const b = document.querySelector('#t-arc .tb[data-a=whirl]'); if (b) { const i = b.querySelector('i'), s = b.querySelector('s'); this.tb = { b, i: i ? i.innerHTML : '', s: s ? s.textContent : '' }; if (i) i.textContent = '✚'; if (s) s.textContent = 'REVIVE'; }
    const hint = document.getElementById('h-hint'); if (hint) hint.insertAdjacentHTML('beforeend', '<br><kbd>E</kbd> (hold) next to your downed friend: revive');
  }
  /** per frame (ui.js update): the friend's marker, my downed panel, the revive prompt, the spectator label */
  frame(ui, dt) {
    const E0 = this.el, g = this.g; if (!E0) return; const me = this.me, m = this.mate, set = (e, k, v) => { if (k === 'show') v = !!v; if (e['_' + k] === v) return; e['_' + k] = v; if (k === 'txt') e.textContent = v; else if (k === 'show') e.style.display = v ? '' : 'none'; else if (k === 'cls') e.className = v; else e.style.setProperty(k, v); };
    const cine = !!(g.cine && g.cine.active), playing = g.state === 'play' && !g.ended && !cine;
    // the friend's marker: name tag above the head, an arrow on the screen edge when they are out of view
    const mk = E0.mk, showMk = playing && m.alive && !m.swallowed && !m.aboard && this.inPlay(m);
    set(mk, 'show', showMk);
    if (showMk) {
      const v = this._v.set(m.x, m.y + (m.ko ? 1.0 : 2.0), m.z).project(g.camera); let x = v.x, y = v.y; const behind = v.z > 1; if (behind) { x = -x; y = -y; }
      const off = behind || Math.abs(x) > 0.92 || Math.abs(y) > 0.86; if (off) { const k = Math.max(Math.abs(x), Math.abs(y), 1e-3); x = clamp(x / k * 0.82, -0.82, 0.82); y = clamp(y / k * 0.8, -0.8, 0.8); }
      y = clamp(y, -0.62, 0.6); mk.style.left = ((x * 0.5 + 0.5) * 100).toFixed(2) + '%'; mk.style.top = ((0.5 - y * 0.5) * 100).toFixed(2) + '%';
      const d = Math.round(Math.hypot(m.x - me.x, m.z - me.z)), watching = this.focus() === m;
      set(mk, 'cls', 'co-mk' + (m.ko ? ' ko' : '') + (off ? ' off' : '')); if (m.ko) set(mk, '--b', (clamp((m.bleed || 0) / BLEED_T, 0, 1) * 100).toFixed(1));
      set(E0.mkI, 'txt', off ? ['→', '↘', '↓', '↙', '←', '↖', '↑', '↗'][((Math.round(Math.atan2(-y, x) * 180 / Math.PI / 45) % 8) + 8) % 8] : m.ko ? '✚' : '★');
      set(E0.mkN, 'txt', m.ko ? 'REVIVE!' : 'FRIEND'); set(E0.mkD, 'txt', watching ? '' : m.ko ? `${fmtDist(d, 1)} · ${fmt(m.bleed || 0)}` : fmtDist(d, 1));
    }
    // spectating
    const spec = playing && this.focus() === m;
    set(E0.spec, 'show', spec); if (spec) set(E0.spec, 'txt', me.aboard ? 'ABOARD · WATCHING YOUR FRIEND' : 'SPECTATING · YOUR FRIEND');
    // I am down
    const dn = playing && me.ko && me.alive && !me.dead; set(E0.down, 'show', dn);
    if (dn) {
      const rv = this.mateRv > 0.01; set(E0.downT, 'txt', rv ? 'BEING REVIVED' : 'YOU ARE DOWN'); set(E0.down, 'cls', 'co-down' + (rv ? ' rv' : ''));
      E0.downB.style.width = ((rv ? clamp(this.mateRv, 0, 1) : clamp((me.bleed || 0) / BLEED_T, 0, 1)) * 100).toFixed(1) + '%';
      set(E0.downP, 'txt', rv ? 'Hold still — your friend is pulling you up' : (this.inPlay(m) && !m.aboard ? (m.ko ? 'Your friend is down too · ' : 'Crawl to cover · your friend can revive you · ') : 'Nobody can reach you · ') + 'bleeding out ' + fmt(me.bleed || 0));
    }
    // reviving / the boarding rule / an interrupted revive
    let rvTxt = '', bar = -1; const E = g.evac;
    if (playing && this.nearKo) { rvTxt = this.rv > 0 ? 'REVIVING YOUR FRIEND…' : (this.flash && this.flash.t > 0 ? this.flash.txt + ' · ' : '') + this.reviveHint().toUpperCase() + ' TO REVIVE'; bar = this.rv; }
    else if (playing && E && !me.aboard && this.inPlay(me) && !me.ko && m.ko && this.inPlay(m) && E.left > BOARD_HOLD && Math.hypot(me.x - E.act.x, me.z - E.act.z) < BOARD_D + 3) rvTxt = 'YOUR FRIEND IS DOWN — REVIVE THEM BEFORE YOU BOARD';
    else if (playing && this.flash && this.flash.t > 0) rvTxt = this.flash.txt;
    if (this.flash) this.flash.t -= dt;
    set(E0.rv, 'show', !!rvTxt); if (rvTxt) { set(E0.rvP, 'txt', rvTxt); set(E0.rvBar, 'show', bar >= 0); if (bar >= 0) E0.rvB.style.width = (clamp(bar, 0, 1) * 100).toFixed(1) + '%'; }
    const on = playing && this.nearKo; if (this._tbOn !== on) { this._tbOn = on; document.body.classList.toggle('coop-rv', on); }
  }
  /** ui.js survTick, after the evacuation's own line */
  hud(ui) {
    const E = this.g.evac, me = this.me, p = document.getElementById('h-pct'); if (!E || !p || this.done) return;
    if (me.aboard) p.textContent = (this.inPlay(this.mate) && !this.mate.aboard ? (this.mate.ko ? 'Aboard · your friend is down' : 'Aboard · waiting for your friend') : 'Aboard') + ' · leaves in ' + fmt(E.left);
    else if (!this.inPlay(me) && this.inPlay(this.mate)) p.textContent = 'Your friend must reach the helicopter · leaves in ' + fmt(E.left);
  }
  /** ui.js drawMap: the friend on the minimap (a pulsing red ring while down) */
  map(c, toM) {
    const m = this.mate; if (!m.alive || m.swallowed || m.aboard) return; const [px, pz] = toM(m.x, m.z), pu = 0.5 + 0.5 * Math.sin(this.g.t * 7);
    c.save(); c.lineWidth = 2; c.strokeStyle = m.ko ? '#ff4a3a' : '#62d6ff'; c.shadowColor = c.strokeStyle; c.shadowBlur = 8; c.beginPath(); c.arc(px, pz, m.ko ? 7 + 3 * pu : 7, 0, Math.PI * 2); c.stroke();
    if (m.ko) { c.fillStyle = '#ff4a3a'; c.font = 'bold 10px sans-serif'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillText('!', px, pz - 13); }
    c.restore();
  }
  dispose() {
    if (this.el && this.el.root && this.el.root.parentNode) this.el.root.parentNode.removeChild(this.el.root); this.el = null;
    if (this.tb) { const i = this.tb.b.querySelector('i'), s = this.tb.b.querySelector('s'); if (i) i.innerHTML = this.tb.i; if (s) s.textContent = this.tb.s; this.tb = null; }
    document.body.classList.remove('coop-rv'); if (this.g && this.g.coop === this) this.g.coop = null;
  }
}

const CSS = `#coop{position:absolute;inset:0;pointer-events:none;z-index:3}
#coop .co-mk{position:absolute;left:0;top:0;transform:translate(-50%,-100%);display:flex;flex-direction:column;align-items:center;gap:1px;color:#62d6ff;text-shadow:0 2px 0 #000,0 0 8px #000;font-family:var(--disp);font-style:italic;font-weight:900;font-size:13px;letter-spacing:.06em;white-space:nowrap;text-transform:uppercase}
#coop .co-mk.off{transform:translate(-50%,-50%)}
#coop .co-mk i{display:block;width:24px;height:24px;border-radius:50%;border:3px solid currentColor;background:rgba(0,0,0,.4);box-shadow:0 0 10px currentColor;position:relative}
#coop .co-mk i b{position:absolute;inset:0;display:flex;align-items:center;justify-content:center;font-size:13px;font-style:normal;color:#e8fbff}
#coop .co-mk .ds{font-size:11px;color:#d8f6ff}
#coop .co-mk.ko{color:#ff4a3a;font-size:16px}
#coop .co-mk.ko .ds{color:#ffd0c8;font-size:12px}
#coop .co-mk.ko i{width:34px;height:34px;background:radial-gradient(circle,rgba(0,0,0,.65) 52%,transparent 54%),conic-gradient(#ff4a3a calc(var(--b,100)*1%),rgba(60,0,0,.55) 0);animation:copulse .7s ease-in-out infinite alternate}
@keyframes copulse{to{transform:scale(1.14)}}
#coop .co-spec{position:absolute;left:50%;bottom:13%;transform:translateX(-50%);padding:6px 18px;border-radius:6px;background:rgba(0,0,0,.6);border:2px solid #62d6ff;color:#c8f2ff;font-family:var(--disp);font-style:italic;font-weight:900;font-size:clamp(14px,2.4vw,20px);letter-spacing:.14em;text-shadow:0 2px 0 #000;white-space:nowrap}
#coop .co-down{position:absolute;left:50%;top:56%;transform:translateX(-50%);text-align:center;color:#ff6a50;text-shadow:0 2px 0 #000,0 0 10px #000;width:min(420px,84vw)}
#coop .co-down h4{margin:0;font-family:var(--disp);font-style:italic;font-weight:900;font-size:clamp(22px,4vw,34px);letter-spacing:.08em;animation:copulse .9s ease-in-out infinite alternate}
#coop .co-down.rv{color:#7fe6ff}
#coop .bar{width:min(320px,70vw);height:12px;margin:6px auto;border-radius:6px;background:rgba(0,0,0,.65);border:2px solid #000;overflow:hidden;box-shadow:0 0 0 1px rgba(255,255,255,.25)}
#coop .bar i{display:block;height:100%;width:0;background:linear-gradient(90deg,#ff3a20,#ff9a40)}
#coop .co-down.rv .bar i,#coop .co-rv .bar i{background:linear-gradient(90deg,#3ad0ff,#b0ffea)}
#coop .co-down p{margin:2px 0 0;font-size:14px;color:#ffe9d0}
#coop .co-rv{position:absolute;left:50%;top:67%;transform:translateX(-50%);text-align:center;width:min(440px,86vw)}
#coop .co-rv p{margin:0;font-family:var(--disp);font-style:italic;font-weight:900;font-size:clamp(15px,2.6vw,20px);letter-spacing:.08em;color:#bff4ff;text-shadow:0 2px 0 #000,0 0 10px #000;text-transform:uppercase}
body.touch #coop .co-rv{top:57%}
body.touch #coop .co-spec{bottom:auto;top:36%}
body.surv.coop-rv #t-arc .tb[data-a=whirl]{display:flex!important;color:#7fe6ff;box-shadow:0 0 0 2px #7fe6ff,0 0 18px 4px rgba(98,214,255,.6)}`;
