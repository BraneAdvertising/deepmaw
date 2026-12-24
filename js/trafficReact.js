// ---- CARS ---- Monster / emergency / bus / wreck behaviour of the vehicles simulated by traffic.js.
// Everything that depends on how big the monster is goes through social.js (awareness / fear / hazard); no radius thresholds are hard coded here.
//   hatchling (hazard ~1):  drivers notice it late or on time (reaction time, distracted drivers), brake and honk; a car that arrives too fast hits it (roadkill: damage via Monster.hurt, knockback, stun)
//   form 1 (awareness 1, fear 0): drivers slow down, gawk, stop for the monster as for an obstacle; no damage either way
//   form 2+ (fear > 0): panic = flee routing, speed boost, red lights ignored, legal U-turns, abandoned cars; contact with the body crumples and launches the vehicle
//   police / ambulance / fire truck: respond to big monsters (sirens, cautious red-light running, others pull over), stop at a safe radius
// Also here: bus stops, blockers (U-turn arcs, wrecks), tow timers, parked-car curb placement, and the audio cue fall back (horn / siren / skid / crash).
import { smash } from './wreckage.js';   // ---- CITY LIFE ----
import { clamp } from './util.js';
import { CROWD, awareness, fear, hazard } from './social.js';
import { PITCH } from './city.js';
import { KINDS } from './kinds.js';
import { Seg, bakeBezier, segPoint, SEG_LANE, SEG_CONN, MODE_DRIVE, MODE_WRECK, MODE_DEAD, MODE_FREE } from './trafficNet.js';

const SIGHT0 = 22, SIGHT1 = 7;               // sight distance of a driver for a monster of body radius R: SIGHT0 + SIGHT1 * R metres along the road
const RK_GAP = 1.5;                          // seconds between two roadkill hits on the same monster
const MASS_F = { car: 1, taxi: 1, police: 1, jeep: 1, van: 1.1, ambulance: 1.2, bus: 1.3, truck: 1.25, firetruck: 1.3, bike: 0.45, tank: 1.4 };
const MAXM = 12;
const EM_MAX = 10;                           // simultaneously dispatched responders (cap keeps the road passable)
const _o = { x: 0, z: 0, yaw: 0, y: 0 }, _f = { x: 0, z: 0, yaw: 0, y: 0 }, _r = { x: 0, z: 0, yaw: 0, y: 0 }, _q = { x: 0, z: 0, yaw: 0, y: 0 };
const ss = (a, b, x) => { const t = x <= a ? 0 : x >= b ? 1 : (x - a) / (b - a); return t * t * (3 - 2 * t); };

export class React {
  constructor(tr) {
    this.tr = tr; this.routeBias = false; this.nM = 0; this.t = 0; this.stamp = 1; this.fr = 0;
    this.mx = new Float64Array(MAXM); this.mz = new Float64Array(MAXM); this.mR = new Float64Array(MAXM); this.mvx = new Float64Array(MAXM); this.mvz = new Float64Array(MAXM);
    this.mAw = new Float64Array(MAXM); this.mFe = new Float64Array(MAXM); this.mHz = new Float64Array(MAXM); this.mRef = new Array(MAXM).fill(null);
    this.blk = []; this.nblk = 0; this.blkPool = []; this.wrecks = []; this.ems = []; this.ems2 = []; this.near = []; this.segPool = [];
    this.lastHit = new WeakMap(); this.nextHorn = 0; this.nextSiren = 0; this.cueT = {}; this.native = {};
    this.stats = tr.stats; this.stats.dmg = 0; this.stats.launched = 0; this.stats.uturns = 0; this.stats.towed = 0; this.stats.busStops = 0; this.stats.abandoned = 0; this.stats.uturnWait = 0; this.stats.swaps = 0;
    this.stopsTotal = 0; this.nPanic = 0; this.nSeek = 0;
  }

  // ---------- life cycle ----------
  init(v) { /* all per-vehicle reaction fields are created by the V constructor */ }
  finalize() { this.placeParked(); this.findBusStops(); }
  dispose() { this.blk.length = 0; this.nblk = 0; this.wrecks.length = 0; this.ems.length = 0; this.ems2.length = 0; this.near.length = 0; this.segPool.length = 0; this.lastHit = new WeakMap(); for (let i = 0; i < MAXM; i++) this.mRef[i] = null; }
  released(v, launched) {
    this.dropBlocks(v); v.free = null; v.em = false; v.panic = 0;
    if (launched) { this.stats.launched++; v.e.launchT = this.t; }
  }

  // ---------- audio cues (own synth when the audio engine has no such cue) ----------
  cue(name, x, z, vol, n) {
    const g = this.tr.game, a = g && g.audio; if (!a || !a.play) return;
    if (g.state !== undefined && g.state !== 'play' && !g.attract) return;
    let nat = this.native[name]; if (nat === undefined) { let src = ''; try { src = String(a.play); } catch (err) { src = ''; } nat = this.native[name] = (typeof a.has === 'function' && a.has(name)) || src.indexOf("'" + name + "'") >= 0; }
    if (nat) { a.play(name, x, z, vol, 1); return; }
    this.synth(a, name, x, z, vol, n || 1);
  }
  synth(a, name, x, z, vol, n) {
    const c = a.ctx; if (!c || a.muted || !a.out || a.voices > 34) return; const now = c.currentTime;
    const gap = name === 'horn' ? 0.06 : name === 'siren' ? 0.3 : 0.12; if (this.cueT[name] && now - this.cueT[name] < gap) return; this.cueT[name] = now;
    const d = a.out(x, z, vol, 1); if (!d) return; a.voices++; setTimeout(() => { a.voices--; }, 900);
    if (name === 'horn') { for (let i = 0; i < n; i++) { const t0 = now + i * 0.24, du = n > 1 ? 0.16 : 0.34; a.tone(d, t0, du, 'sawtooth', 392, 392, 0.2, 0.01, 0.02); a.tone(d, t0, du, 'square', 494, 494, 0.14, 0.01, 0.02); } }
    else if (name === 'siren') { a.tone(d, now, 0.62, 'triangle', 640, 980, 0.2, 0.05, 0.12); a.tone(d, now + 0.62, 0.62, 'triangle', 980, 640, 0.2, 0.05, 0.02); a.tone(d, now, 1.2, 'sine', 1280, 1280, 0.04, 0.1, 0.01); }
    else if (name === 'skid') { a.noise(d, now, 0.55, 'bandpass', 2400, 1500, 2.2, 0.5, 0.001, 0.04); a.tone(d, now, 0.5, 'sawtooth', 900, 650, 0.05, 0.03, 0.001); }
    else if (name === 'crash') { a.noise(d, now, 0.45, 'lowpass', 3500, 200, 0.8, 1.0, 0.001, 0.002); a.noise(d, now + 0.03, 0.3, 'highpass', 2500, 4000, 0.6, 0.5, 0.001, 0.002); a.tone(d, now, 0.35, 'square', 150, 45, 0.3, 0.002, 0.001); }
  }
  honk(v, long) {
    const t = this.t; if (t < this.nextHorn) return; this.nextHorn = t + 0.1; this.stats.honks++; v.honkT = 2.6 + this.tr.rng.next() * 3.2;
    this.cue('horn', v.e.x, v.e.z, long ? 0.85 : 0.6, long ? 2 : 1);
  }

  // ---------- blockers: stretches of a lane that vehicles must stop in front of (U-turn arcs, wrecks) ----------
  /* ---- SIEGE ---- fires and collapses call the fire brigade and the ambulances: the nearest one that the monster is not standing on */
  incident(v, e) {
    const L = CROWD.inc; let b = null, bd = 520 * 520; for (let i = 0; i < L.length; i++) { const q = L[i]; if (q.left <= 0 || (q.fire ? v.key !== 'firetruck' : v.key !== 'ambulance')) continue; const o = q.v; if (o && o !== v && o.inc === q && o.mode === MODE_DRIVE && (q.there || (o.e.x - q.x) ** 2 + (o.e.z - q.z) ** 2 < 2.2 * ((e.x - q.x) ** 2 + (e.z - q.z) ** 2))) continue;   /* a much nearer one takes over */ let hot = false; for (let j = 0; j < this.nM; j++) if (Math.hypot(this.mx[j] - q.x, this.mz[j] - q.z) < 18 + 3 * this.mR[j]) hot = true; if (hot) continue; const d = ((q.x - e.x) ** 2 + (q.z - e.z) ** 2) * (q === v.inc ? 0.5 : 1); if (d < bd) { bd = d; b = q; } }
    const w = v.inc; if (w && w.there && w.v === v && w.left > 0 && L.indexOf(w) >= 0) b = w;   /* it finishes what it began */
    if (b && b !== w) b.there = false;
    if (b && b.v !== v) { if (b.v && b.v.inc === b) b.v.inc = null; b.v = v; b.there = false; CROWD.stats.called++; } v.inc = b;
    if (b && v.mode === MODE_DRIVE && v.spd < 0.6 && Math.hypot(b.x - e.x, b.z - e.z) < b.r + 17) { b.left -= 0.5; if (!b.there) { b.there = true; CROWD.stats.out++; } }
  }
  addBlock(lane, a, b, lat, hw, owner, until) {
    const o = this.blkPool.pop() || {}; o.lane = lane; o.a = a; o.b = b; o.lat = lat; o.hw = hw; o.owner = owner; o.until = until; this.blk.push(o); this.nblk = this.blk.length; return o;
  }
  dropBlock(o) { const i = this.blk.indexOf(o); if (i >= 0) { this.blk[i] = this.blk[this.blk.length - 1]; this.blk.pop(); this.nblk = this.blk.length; o.owner = null; o.lane = null; this.blkPool.push(o); } }
  dropBlocks(owner) { for (let i = this.blk.length - 1; i >= 0; i--) if (this.blk[i].owner === owner) this.dropBlock(this.blk[i]); }
  exitBlocked(O, need, v) { for (let i = 0; i < this.blk.length; i++) { const b = this.blk[i]; if (b.lane === O && b.owner !== v && b.a < need + 4) return true; } return false; }

  // ---------- per-frame perception ----------
  frame(dt, t, ctx) {
    const tr = this.tr, g = tr.game, vs = tr.vs, tier = (g && g.tier) || 0; this.t = t; this.fr++; this.stamp++; const stamp = this.stamp;
    // monsters
    let nM = 0, anyFear = 0; const mons = ctx && ctx.monsters;
    if (mons) for (let i = 0; i < mons.length && nM < MAXM; i++) {
      const m = mons[i]; if (!m || !m.alive) continue; const R = m.R || 1;
      this.mx[nM] = m.x; this.mz[nM] = m.z; this.mR[nM] = R; this.mvx[nM] = (m.vx || 0) + (m.kx || 0); this.mvz[nM] = (m.vz || 0) + (m.kz || 0); this.mRef[nM] = m;
      const fe = fear(R, tier); this.mAw[nM] = awareness(R, tier); this.mFe[nM] = fe; this.mHz[nM] = hazard(R, tier); if (fe > anyFear) anyFear = fe; nM++;
    }
    for (let i = nM; i < MAXM; i++) this.mRef[i] = null;
    this.nM = nM;
    // blockers / wrecks (tow)
    for (let i = this.blk.length - 1; i >= 0; i--) { const b = this.blk[i]; if (t >= b.until) this.dropBlock(b); }
    for (let i = this.wrecks.length - 1; i >= 0; i--) { const w = this.wrecks[i]; if (!w.e.alive) { this.dropBlock(w.b); this.wrecks.splice(i, 1); } else if (t >= w.until) { this.dropBlock(w.b); this.wrecks.splice(i, 1); this.stats.towed++; tr.ents.remove(w.e); } }
    // responders mark the vehicles ahead of them (pull over) using last frame's list
    const em = this.ems;
    for (let i = 0; i < em.length; i++) {
      const r = em[i]; if (r.mode !== MODE_DRIVE || !r.seg || r.seg.kind !== SEG_LANE || r.spd < 2) continue;
      for (let u = r.ahead, k = 0; u && k < 6; u = u.ahead, k++) { if (u.pos - u.L - r.pos > 70) break; if (u.seg.len - u.pos > 30 && u.mode === MODE_DRIVE && !u.em) u.yl = stamp; }
      for (let u = r.behind, k = 0; u && k < 3; u = u.behind, k++) { if (r.pos - r.L - u.pos > 8) break; if (u.mode === MODE_DRIVE && !u.em) u.yl = stamp; }
    }
    this.left = 0; const em2 = this.ems2; em2.length = 0; this.near.length = 0; let nP = 0, nS = 0, nNew = 0;
    for (let i = 0; i < vs.length; i++) {
      const v = vs[i]; if (v.mode === MODE_DEAD) continue; const e = v.e;
      if (v.hitT > 0) v.hitT -= dt; if (v.honkT > 0) v.honkT -= dt;
      if (v.steam > 0) { v.steam -= dt; if (g && ((this.fr + v.id) & 7) === 0) g.fx.smoke(e.x + Math.sin(e.yaw) * v.L * 0.3, e.y + 1.1, e.z + Math.cos(e.yaw) * v.L * 0.3, 1.1, 1, 0xd8d8d8); }
      if (v.mode === MODE_WRECK) { if (v.abandoned) this.left++; if (v.tow > 0) { v.tow -= dt; if (v.tow <= 0) { this.stats.towed++; tr.removeSilent(v); } } continue; }
      // ---- nearest monster / panic / responder target
      let nm = -1, bd = 1e18, pm = -1, pt = 0, bj = -1, bjd = 1e18; const role = v.role, resp = role === 1 || role === 2; v.rl = 0;
      for (let j = 0; j < nM; j++) {
        const dx = this.mx[j] - e.x, dz = this.mz[j] - e.z, d2 = dx * dx + dz * dz; if (d2 < bd) { bd = d2; nm = j; }
        const fe = this.mFe[j]; if (fe > 0.02) {
          const R = this.mR[j];
          if (resp) { if (fe > (role === 1 ? 0.25 : 0.3)) { const lim = 300 + 12 * R; if (d2 < lim * lim && d2 < bjd) { bjd = d2; bj = j; } } }
          else { const rp = 40 + 7 * R, dj0 = Math.sqrt(d2) - 0.6 * R; if (dj0 < rp) { const pr = fe * (dj0 <= 0.35 * rp ? 1 : 1 - (dj0 - 0.35 * rp) / (0.65 * rp)); if (pr > pt) { pt = pr; pm = j; } } }
        }
      }
      // lure (roar): vehicles drive toward the monster for a few seconds
      const lu = e.lure; v.lured = null;
      if (lu && lu.t > 0) { lu.t -= dt; if (lu.m && lu.m.alive) { v.lured = lu.m; pt = 0; pm = -1; } }
      if (v.lured) nS++;
      const ps = v.panic; v.panic = pt > ps ? Math.min(pt, ps + dt * 1.6) : Math.max(pt, ps - dt * 0.25); v.pm = pm; if (v.panic > 0.12) nP++;
      // responders
      if (resp) {
        if (CROWD.on && role === 2) { v.icT = (v.icT || 0) - dt; if (v.icT <= 0) { v.icT = 0.5; this.incident(v, e); } } else if (v.inc) v.inc = null;
        if ((bj >= 0 || v.inc) && (v.em || v.inc /* a call always goes out: ten at most */ || nNew + this.ems.length < EM_MAX)) { if (!v.em) nNew++; v.em = true; v.emT = 30; v.tm = v.inc ? -1 : bj; } else if (v.em) { v.emT -= dt; if (v.emT <= 0) { v.em = false; v.tm = -1; } else if (v.tm >= nM) v.tm = -1; }
        if (v.em) { em2.push(v); nS++; if (v.tm >= 0) v.rl |= 4; if (v.inc) v.rl |= 8; if (v.sirenT > 0) v.sirenT -= dt; else { v.sirenT = 1.25 + tr.rng.next() * 0.4; if (nM && t >= this.nextSiren) { this.nextSiren = t + 0.25; this.cue('siren', e.x, e.z, 0.55, 1); } } }
      }
      let d = 1e9;
      if (nm >= 0) { d = Math.sqrt(bd); const R = this.mR[nm]; if (d < SIGHT0 + SIGHT1 * R + 30 + R * 1.2) { v.nmi = nm; v.nd = d; v.rl |= 1; if (d < 12 + v.L + 0.7 * R) this.near.push(v); } else v.nmi = -1; } else v.nmi = -1;
      // ---- speed multiplier (gawking, panic, responders, lure, pulling over)
      let sm = 1;
      if (nm >= 0 && !v.lured) { const R = this.mR[nm], aw = this.mAw[nm], gR = 60 + 8 * R; if (aw > 0.05 && d < gR) sm *= 1 - 0.55 * aw * (1 - d / gR) * (1 - 0.8 * this.mFe[nm]); }
      if (v.panic > 0.05) sm *= 1 + 0.4 * v.panic;
      if (v.lured) sm *= 1.25;
      if (v.em) sm *= 1.12;
      if (v.yl === stamp) sm *= 0.6;
      // U-turn wish: panicking driver with the monster straight ahead slows down and turns around when the road allows
      v.uw = 0;
      if (v.panic > 0.3 && pm >= 0 && v.mode === MODE_DRIVE && v.seg && v.seg.kind === SEG_LANE && v.L <= 6.2 && role !== 3 && !v.em) {
        const dx = this.mx[pm] - e.x, dz = this.mz[pm] - e.z, dd = Math.sqrt(dx * dx + dz * dz) || 1; if ((dx * Math.sin(e.yaw) + dz * Math.cos(e.yaw)) / dd > 0.2) { v.uw = 1; sm *= 0.45; }
      }
      v.sm = sm < 0.22 ? 0.22 : sm > 1.6 ? 1.6 : sm;
      // ---- reroute while the situation changes (flee / seek)
      if ((v.panic > 0.12 || v.em || v.lured) && v.seg && v.seg.kind === SEG_LANE && !v.claim && v.mode === MODE_DRIVE) { v.rtT -= dt; if (v.rtT <= 0) { v.rtT = 1.2; if (v.seg.len - v.pos > 12 && v.seg.conns.length > 1) v.nconn = tr.route(v, v.seg); } }
      // ---- bus stops
      if (v.role === 3 && v.seg && v.seg.kind === SEG_LANE && v.seg.stops) v.rl |= 2;
      if (v.bsDw > 0) { v.bsDw -= dt; v.rl |= 2; if (v.bsDw <= 0) v.blink = 0; }
      // ---- abandon: terrified driver stuck next to the monster
      if (v.panic > 0.9 && v.spd < 0.3 && v.mode === MODE_DRIVE && !v.claim && v.seg && v.seg.kind === SEG_LANE && role === 0 && v.key !== 'tank') { v.abT += dt; if (v.abT > 4 && nm >= 0 && d < 25 + 3 * this.mR[nm]) this.abandon(v); } else if (CROWD.on && v.panic > 0.5 && v.spd < 0.3 && this.left < (CROWD.lite ? 5 : 16) && v.mode === MODE_DRIVE && !v.claim && v.seg && v.seg.kind === SEG_LANE && role === 0 && v.key !== 'tank' && v.key !== 'jeep') { v.abT += dt; if (v.abT > 3 + 5 * ((v.id * 37 % 11) / 11) && d < 50 + 6 * this.mR[nm]) { this.abandon(v); v.tow = 70 + 40 * tr.rng.next(); } }   /* SIEGE: in the jam in front of a roadblock people get out and run */ else if (v.abT > 0) v.abT = Math.max(0, v.abT - dt);
      // ---- U-turn start
      if (v.uw && v.spd < 4.6 && v.mode === MODE_DRIVE) { if (this.tryUturn(v)) continue; }
      // ---- drive around a small monster standing in the lane (hatchling): swerve inside the lane, slowly
      let lt = 0; const S = v.seg;
      if ((v.rl & 1) && nm >= 0 && S && S.kind === SEG_LANE && v.mode === MODE_DRIVE && !v.lured && this.mHz[nm] > 0.5) {
        const aw = this.mAw[nm], R = this.mR[nm];
        if ((v.pass !== 0 || v.seen >= v.react * (v.flag ? 1.5 : 1) * (1 - 0.5 * aw)) && this.proj(v, this.mx[nm], this.mz[nm])) {
          const rm = 0.5 * R + 0.35, along = this.pg, pl = this.pl;
          if (along > -(rm + v.L + 1.5) && along < 40) {
            const need = rm + v.W * 0.5 + 0.4, wl = pl - need, wr = pl + need; let want = 0;
            if (wl >= -2.65 && wl <= 0.65) want = wl; if (wr >= -2.65 && wr <= 0.65 && (want === 0 || Math.abs(wr) < Math.abs(want))) want = wr;
            v.pass = want; if (want !== 0) v.passT = 0.5;
          } else v.pass = 0;
        } else if (v.pass !== 0 && v.seen <= 0) v.pass = 0;
      } else if (v.pass !== 0) v.pass = 0;
      if (v.passT > 0) { v.passT -= dt; if (v.sm > 0.42) v.sm = 0.42; }
      if (S && S.kind === SEG_LANE && (S.len - v.pos > 14 || (v.uw && S.len - v.pos > 11))) {
        if (v.uw && v.pass === 0) lt = 0.7;
        else if (v.pass !== 0) lt = v.pass;
        else if (v.yl === stamp) lt = v.W > 2.3 ? 0.35 : 0.65;
        else if (v.em) {
          for (let u = v.ahead, k = 0; u && k < 3; u = u.ahead, k++) { if (u.pos - u.L - v.pos > 45) break; if (u.yl === stamp || u.lat > 0.3) { const q = u.lat - ((v.W + u.W) * 0.5 + 0.35); if (q < lt) lt = q; } }
          for (let u = v.behind, k = 0; u && k < 2; u = u.behind, k++) { if (v.pos - v.L - u.pos > 6) break; if (u.lat > 0.3 || u.yl === stamp) { const q = u.lat - ((v.W + u.W) * 0.5 + 0.35); if (q < lt) lt = q; } }
          if (lt < -2.3) lt = -2.3;
        }
      }
      if (v.lat !== lt) { const dl = lt - v.lat, st = (lt === 0 ? 1.8 : 1.1) * dt; v.lat = Math.abs(dl) <= st ? lt : v.lat + (dl > 0 ? st : -st); }
    }
    // swap lists
    this.ems = em2; this.ems2 = em; this.routeBias = nP > 0 || nS > 0 || anyFear > 0.05; this.nPanic = nP; this.nSeek = nS;
  }

  // ---------- geometry: where is the monster relative to the vehicle's path ----------
  // sets this.pg = distance from the front bumper along the path to the monster centre (negative: behind), this.pl = monster offset to the right of the path
  proj(v, mx, mz) {
    let S = v.seg, acc = -v.pos; this.pg = -1e9; this.pl = 1e9;
    for (let n = 0; n < 3 && S; n++) {
      if (S.kind === SEG_LANE) {
        const rx = mx - S.ax, rz = mz - S.az, s = rx * S.dx + rz * S.dz;
        if (s <= S.len + 1.5 || n === 2) { this.pg = acc + s; this.pl = -rx * S.dz + rz * S.dx; return true; }
        acc += S.len; S = null;
      } else {
        const ns = S.ns, px = S.px, pz = S.pz; let bi = 0, bd = 1e18;
        for (let i = 0; i < ns; i++) { const dx = mx - px[i], dz = mz - pz[i], d2 = dx * dx + dz * dz; if (d2 < bd) { bd = d2; bi = i; } }
        const yw = S.pyaw[bi], sy = Math.sin(yw), cy = Math.cos(yw), dx = mx - px[bi], dz = mz - pz[bi], sl = bi * S.step + dx * sy + dz * cy;
        if (bi === ns - 1 && sl > S.len + 1 && n < 2) { acc += S.len; S = S.out; continue; }
        this.pg = acc + sl; this.pl = -dx * cy + dz * sy; return true;
      }
    }
    return false;
  }
  sight(v, R) { return v.flag ? 11 + 2.5 * R : SIGHT0 + SIGHT1 * R; }
  safeR(v, j) { return (v.role === 1 ? 38 : v.key === 'firetruck' ? 28 : 32) + 3.2 * this.mR[j]; }

  // ---------- hooks used by Traffic.calc ----------
  // gap to the nearest stationary virtual obstacle in front of the vehicle (monster, blocker, bus stop, collision hold), -1 when there is none
  obstacle(v, h, t) {
    if (v.hitT > 0) return 0;
    if (!v.rl && !this.nblk) return -1;
    let g = -1; const S = v.seg;
    // blockers
    if (this.nblk) {
      for (let k = 0; k < this.blk.length; k++) {
        const b = this.blk[k]; if (b.owner === v) continue; let gg;
        if (S.kind === SEG_LANE) { if (b.lane !== S) continue; if (v.pos - v.L > b.b) continue; gg = b.a - v.pos; }
        else { if (S.out !== b.lane) continue; gg = S.len - v.pos + b.a; }
        if (Math.abs(v.lat - b.lat) > b.hw + v.W * 0.5 + 0.25) continue;
        if (gg < 0) gg = 0; if (g < 0 || gg < g) g = gg;
      }
    }
    // monsters
    if (v.rl & 1) {
      const j = v.nmi; if (j >= 0 && j < this.nM && this.proj(v, this.mx[j], this.mz[j])) {
        const R = this.mR[j], aw = this.mAw[j], fe = this.mFe[j], hz = this.mHz[j], rm = 0.5 * R + 0.35, along = this.pg, lat = this.pl - v.lat;
        const inC = along > -rm * 0.5 && Math.abs(lat) < rm + v.W * 0.5 + 0.3 + (aw > 0.5 ? 0.4 : 0) && !v.lured;
        if (inC && along < this.sight(v, R)) {
          v.seen += h; const delay = v.react * (v.flag ? 1.5 : 1) * (1 - 0.5 * aw);
          if (v.seen >= delay) {
            const stand = 1.0 + 3.5 * aw + 0.25 * R * aw + 2.5 * fe; let gg = along - rm - stand; if (gg < 0) gg = 0;
            if (g < 0 || gg < g) g = gg;
            if (v.honkT <= 0 && gg < 24 && ((hz > 0.35 && v.spd > 1.0) || (fe > 0.3 && v.spd < 3))) this.honk(v, fe > 0.3);
          }
        } else if (v.seen > 0) v.seen = Math.max(0, v.seen - 2 * h);
      }
    }
    // responders stop at a safe radius from the monster they respond to
    if ((v.rl & 4) && v.tm >= 0 && v.tm < this.nM) {
      const j = v.tm, e = v.e, dx = this.mx[j] - e.x, dz = this.mz[j] - e.z, d = Math.sqrt(dx * dx + dz * dz) || 1, safe = this.safeR(v, j);
      if (d < safe + v.spd * v.spd / 7 + 6) { const dot = (dx * Math.sin(e.yaw) + dz * Math.cos(e.yaw)) / d; if (dot > -0.1 || d < safe) { let gg = d - safe; if (gg < 0) gg = 0; if (g < 0 || gg < g) g = gg; } }
    }
    if ((v.rl & 8) && v.inc) { if (v.inc.there && v.inc.v === v && S.kind === SEG_LANE) return 0; /* at work */ const q = v.inc, e = v.e, dx = q.x - e.x, dz = q.z - e.z, s = Math.sin(e.yaw), c = Math.cos(e.yaw), al = dx * s + dz * c, la = Math.abs(dx * c - dz * s); if (la < q.r + 14 && al > -5 && al < 60) { let gg = al - 7; if (gg < 0) gg = 0; if (g < 0 || gg < g) g = gg; } }   /* it drives up until the fire is beside it */
    // bus stops
    if ((v.rl & 2) && S.kind === SEG_LANE) {
      if (v.bsDw > 0) return 0;
      const st = S.stops;
      if (st && v.role === 3) {
        for (let k = 0; k < st.length; k++) {
          const s = st[k]; if (s.id === v.bsId) continue; const goal = s.goal(v.L); if (goal < v.pos - 0.8 || goal > S.len - 10 || goal < v.L + 3) continue;
          if (((v.id * 2654435761 + s.id * 40503) >>> 0) % 100 >= 70) continue;
          let gg = goal - v.pos; if (gg > 70) break; if (gg < 0) gg = 0;
          if (gg < 3.5 && v.spd < 0.4) { v.bsDw = 5 + 4 * (((v.id * 31 + s.id) % 10) / 10); v.bsId = s.id; v.blink = 2; this.stats.busStops++; return 0; }
          if (g < 0 || gg < g) g = gg; break;
        }
      }
    }
    return g;
  }
  speedMul(v) { return v.sm; }
  // lateral clearance lets vehicles slip past each other inside one lane (responders passing vehicles that pulled over)
  ignoreLeader(v, lw) {
    if (!(v.em || lw.em) || v.lat === lw.lat) return false;                                    // only responders overtake inside a lane
    return Math.abs(v.lat - lw.lat) - (v.W + lw.W) * 0.5 > 0.2 && lw.pos - lw.L < v.pos + 2.0;
  }
  emGo(v, S, dl) { return v.em && v.spd < 12; }
  pose(v, e) { if (v.dent > 0.01 && e.k.yawOff !== undefined) { e.sx = 1 - 0.07 * v.dent; e.sy = 1 + 0.02 * v.dent; } }
  // connector choice at a junction: fleeing drivers prefer exits away from the monster, responders / lured drivers toward it
  routeWeight(v, c, w) {
    const nM = this.nM; let mode = 0, tx = 0, tz = 0;
    if (v.lured && v.lured.alive) { mode = 2; tx = v.lured.x; tz = v.lured.z; }
    else if (v.em && v.inc) { mode = 2; tx = v.inc.x; tz = v.inc.z; for (let i = 0; i < this.blk.length; i++) if (this.blk[i].lane === c.out && this.blk[i].owner && this.blk[i].owner.blk) { w *= 0.02; break; } /* round the roadblocks */ }
    else if (v.em && v.tm >= 0 && v.tm < nM) { mode = 2; tx = this.mx[v.tm]; tz = this.mz[v.tm]; }
    else if (v.panic > 0.12 && v.pm >= 0 && v.pm < nM) { mode = 1; tx = this.mx[v.pm]; tz = this.mz[v.pm]; }
    else if (v.e.mr && v.e.mr.goal && v.e.mr.goal.alive) { mode = 2; tx = v.e.mr.goal.x; tz = v.e.mr.goal.z; }   // MERGE: responding tanks / jeeps drive toward the monster they answer to
    else return w;
    const O = c.out, d0 = Math.hypot(tx - O.ax, tz - O.az), d1 = Math.hypot(tx - (O.ax + O.dx * 70), tz - (O.az + O.dz * 70)), f = clamp((d1 - d0) / 70, -1, 1);
    const k = mode === 1 ? 2 + 4 * v.panic : 2.8, sc = mode === 1 ? f : -f;
    if (c.uturn) {
      const S = c.inLane, ahead = (tx - (S.ax + S.dx * S.len)) * S.dx + (tz - (S.az + S.dz * S.len)) * S.dz;
      if (mode === 1 ? (v.panic > 0.3 && ahead > -8) : ahead < -20) return 0.5 * Math.exp(k * sc);
      return w;
    }
    return w * Math.exp(k * sc);
  }

  // ---------- contact: roadkill (hatchling), crumple + launch (big monsters), bumps ----------
  after(h, t) {
    // responders overtake vehicles that pulled over: re-order the lane list when the front passes (lateral clearance guaranteed by ignoreLeader)
    const em = this.ems;
    for (let i = 0; i < em.length; i++) {
      const r = em[i]; if (r.mode !== MODE_DRIVE || !r.seg || r.seg.kind !== SEG_LANE) continue;
      for (let k = 0; k < 3; k++) { const u = r.ahead; if (!u || r.pos <= u.pos || !this.ignoreLeader(r, u)) break; this.swapAhead(r, u); }
      for (let k = 0; k < 3; k++) { const w = r.behind; if (!w || w.pos <= r.pos || w.mode !== MODE_DRIVE || !this.ignoreLeader(w, r)) break; this.swapAhead(w, r); }   // a non-responder slips past a parked responder
    }
    const nr = this.near, nM = this.nM; if (!nr.length || !nM) return;
    for (let i = 0; i < nr.length; i++) {
      const v = nr[i]; if (v.mode === MODE_DEAD || v.mode === MODE_WRECK) continue; const o = this.tr.pose(v, _o);
      const sy = Math.sin(o.yaw), cy = Math.cos(o.yaw);
      for (let j = 0; j < nM; j++) {
        const R = this.mR[j], rm = 0.55 * R + 0.3, rx = this.mx[j] - o.x, rz = this.mz[j] - o.z; if (rx * rx + rz * rz > (rm + v.L) * (rm + v.L)) continue;
        const lx = rx * sy + rz * cy, lz = -rx * cy + rz * sy, ex = Math.abs(lx) - v.L * 0.5, ez = Math.abs(lz) - v.W * 0.5;
        if (Math.hypot(ex > 0 ? ex : 0, ez > 0 ? ez : 0) >= rm) continue;
        this.contact(v, j, t, o, lx, sy, cy);
        if (v.mode === MODE_DEAD) break;
      }
    }
  }
  swapAhead(r, u) {
    this.stats.swaps++; const S = r.seg, U2 = u.ahead, B = r.behind;
    r.ahead = U2; if (U2) U2.behind = r; else S.head = r;
    r.behind = u; u.ahead = r; u.behind = B; if (B) B.ahead = u; else S.tail = u;
  }
  contact(v, j, t, o, lx, sy, cy) {
    const m = this.mRef[j], hz = this.mHz[j], fe = this.mFe[j], R = this.mR[j]; if (!m) return;
    const mvx = this.mvx[j], mvz = this.mvz[j], rel = v.spd - (mvx * sy + mvz * cy);
    if (hz > 0.1 && fe < 0.15) {                   // small monster: roadkill
      if (lx > 0 && rel > 2.0) this.roadkill(v, m, j, t, rel, sy, cy); else if (v.spd > 0.5 && lx > 0) v.hitT = Math.max(v.hitT, 0.25);
      return;
    }
    if (fe > 0.15 && R >= 3) {                     // big monster: the vehicle is thrown aside, crumpled
      const ms = Math.hypot(mvx, mvz); if (v.spd > 2 || ms > 3) this.bump(v, j, ms, o);
      return;
    }
    if (v.spd > 0.5 && lx > 0) v.hitT = Math.max(v.hitT, 0.25);   // form 1: the monster is an obstacle, nothing else happens
  }
  roadkill(v, m, j, t, rel, sy, cy) {
    const tr = this.tr, g = tr.game; v.hitT = Math.max(v.hitT, 1.3);
    if (m.invuln > 0 || m.intro > 0) return;
    const last = this.lastHit.get(m); if (last !== undefined && t - last < RK_GAP) return;
    this.lastHit.set(m, t); const hz = this.mHz[j];
    const frac = Math.min(0.15, 0.14 * hz * clamp(rel / 11.5, 0.15, 1.15) * (MASS_F[v.key] || 1)), amt = frac * (m.massTarget || 0);
    const dx = sy * 0.85 + (m.x - v.e.x) * 0.02, dz = cy * 0.85 + (m.z - v.e.z) * 0.02;
    let got = 0; if (typeof m.hurt === 'function') got = m.hurt(null, amt, 'roadkill', dx, dz, 0.16 + 0.26 * clamp(rel / 11.5, 0, 1)) || 0;   // ---- P1:combat ---- a car costs health: 0.16 (slow) .. 0.42 (fast)
    if (got <= 1e-6) { const k = 5 + 0.4 * rel; m.kx = (m.kx || 0) + sy * k; m.kz = (m.kz || 0) + cy * k; }   // at the damage floor the car still shoves the monster
    if (typeof m.stunFor === 'function') m.stunFor(0.45 + 0.5 * hz);
    this.stats.hits++; this.stats.dmg += got; v.dent = Math.min(1, v.dent + 0.35); v.steam = 6; if (g) smash(g, v.e, 0.8, dx, dz, m); /* CITY LIFE */
    if (g) {
      const e = v.e; g.fx.sparks(m.x, (m.chest && m.chest.y) || e.y + 1, m.z, 1.2, 10, 0xffd890); g.fx.flash(m.x, e.y + 1.2, m.z, 2.2, 0xfff0c0);
      if (m.isPlayer) g.fx.addShake(0.25 + 0.5 * hz * clamp(rel / 11.5, 0.2, 1.2));
      if (g.sfx) g.sfx('hit', m.x, m.z, 0.8, 1);
    }
    this.cue('skid', v.e.x, v.e.z, 0.7, 1); this.cue('crash', m.x, m.z, 0.6, 1); this.honk(v, true);
  }
  bump(v, j, ms, o) {
    const tr = this.tr, g = tr.game, e = v.e, R = this.mR[j]; if (e.abs || !e.alive) return;
    let dx = o.x - this.mx[j], dz = o.z - this.mz[j], d = Math.hypot(dx, dz); if (d < 0.01) { dx = Math.sin(e.yaw); dz = Math.cos(e.yaw); d = 1; }
    const sp = clamp(4 + 0.45 * R + 0.35 * ms, 5, 20); v.dent = 1; if (g) smash(g, e, 1.4 + 0.08 * R, dx / d, dz / d); /* CITY LIFE */
    if (g) { g.fx.sparks(e.x, e.y + 1, e.z, 1.5, 12, 0xffc060); g.fx.dust(e.x, e.y + 0.2, e.z, 2, 4); if (R > 6) g.fx.addShake(0.12); }
    this.cue('crash', e.x, e.z, 0.9, 1);
    const rg = tr.rng; tr.ents.launch(e, dx / d * sp, 4 + 0.25 * R + rg.next() * 2, dz / d * sp, 3 + rg.next() * 3);
  }
  abandon(v) {
    v.mode = MODE_WRECK; this.tr.ents.pose(v.e, 0); /* CITY LIFE: the rider is gone */ v.tow = 25 + this.tr.rng.next() * 35; v.abandoned = true; v.blink = 2; this.stats.abandoned++; v.lat = 0; if (CROWD.on) { CROWD.stats.left++; if (CROWD.getOut) CROWD.getOut(v.e); }
  }

  // ---------- U-turn (panic): kinematic arc across the road onto the opposite lane ----------
  tryUturn(v) {
    const tr = this.tr, S = v.seg;
    if (!S || S.kind !== SEG_LANE || v.claim || v.free || v.mode !== MODE_DRIVE) return false;
    const R = S.rev; if (!R || v.L > 6.2 || v.role === 3) return false;
    const L = v.L, len = S.len, s0 = v.pos - 0.15 * L;
    if (len < 36 || s0 < 10 || s0 > len - 12 || R.len < len - 0.5 || Math.abs(v.lat - 0.7) > 0.12 || v.yl === this.stamp) return false;
    const u = v.ahead; if (u && u.pos - u.L - v.pos < 15) return false;
    for (let w = v.behind, k = 0; w && k < 3; w = w.behind, k++) if (w.pos > v.pos - L - 0.8) return false;     // someone abreast (a responder that just slipped past): not now
    const q = R.len - s0, fB = q + 0.15 * L;
    for (let w = R.head; w; w = w.behind) { if (w.pos < fB - L - 75) break; if (w.pos > fB - L - 75 && w.pos - w.L < fB + 12) { this.stats.uturnWait++; return false; } }
    for (let i = 0; i < this.blk.length; i++) { const b = this.blk[i]; if (b.lane === R && b.b > fB - L - 75 && b.a < fB + 12) return false; }
    segPoint(S, s0, v.lat, _f); segPoint(R, q, 0.7, _r);          // start 0.7 m to the right inside the lane, end 0.7 m right of the opposite lane centre: a 7.3 m wide U
    const F = this.segPool.pop() || new Seg(SEG_CONN, -1), uxx = Math.sin(_f.yaw), uzz = Math.cos(_f.yaw), k = 5.5;
    bakeBezier(F, _f.x, _f.z, _f.x + uxx * k, _f.z + uzz * k, _r.x + uxx * k, _r.z + uzz * k, _r.x, _r.z, _f.yaw);
    F.y0 = _f.y; F.y1 = _r.y; F.kind = SEG_CONN; F.out = R; F.inLane = S;
    const kap = F.kappa > 0.01 ? F.kappa : 0.01, vArc = clamp(Math.sqrt(2.0 / kap), 1.8, 4.0);
    if (kap > 0.36) { this.segPool.push(F); return false; }          // tighter than a car can turn
    // leave the lane list (followers keep a blocker at our rear until we are out of their way), hold the merge area on the opposite lane
    tr.unlink(S, v); tr.unlinkDep(v); v.mode = MODE_FREE; v.free = { F, fs: 0, q, R, S, vArc, bS: null, bR: null, ph: 0 }; v.seg = null; v.nconn = null; v.pseg = null; v.pd = null; v.uw = 0;
    v.free.bS = this.addBlock(S, v.pos - L - 0.2, v.pos + 2, 0, 1.4, v, 1e9);
    v.free.bR = this.addBlock(R, q - 10, q + 3, 0, 1.6, v, 1e9);
    v.blink = -1; this.stats.uturns++;
    return true;
  }
  freeStep(v, h, t) {
    const F = v.free; if (!F) { v.mode = MODE_DEAD; return; }
    const A = F.F, len = A.len; let vt = F.vArc; const rem = len - F.fs; if (rem < 5) vt = Math.max(1.2, vt * rem / 5);
    const dv = vt - v.spd; v.spd += dv > 0 ? Math.min(dv, 2.2 * h) : Math.max(dv, -4 * h); if (v.spd < 0) v.spd = 0;
    F.fs += v.spd * h; v.acc = dv > 0 ? 2.2 : -2;
    if (F.bS && F.fs > 2) { // once the rear axle is clear of the old lane the followers may pass
      segPoint(A, F.fs - 0.65 * v.L, 0, _q); const S = F.S, l = -(_q.x - S.ax) * S.dz + (_q.z - S.az) * S.dx; if (F.fs > 4 && l < -(1.4 + v.W * 0.5 + 0.3)) { this.dropBlock(F.bS); F.bS = null; }
    }
    if (F.fs >= len) {
      const R = F.R, pos = F.q + 0.15 * v.L;
      if (!this.tr.slotFree(R, pos, v.L, 0.8)) { F.fs = len; v.spd = 0; return; }
      if (F.bS) this.dropBlock(F.bS); this.dropBlock(F.bR); F.bS = F.bR = null;
      v.free = null; v.mode = MODE_DRIVE; v.seg = null; v.pos = pos; v.lat = 0.7; v.pseg = null; v.pd = null; v.blink = 0; this.tr.insert(R, v); v.nconn = this.tr.route(v, R);
      const d = v.e.drive; if (d) { d.a = R.from.ref; d.b = R.node.ref; }
      this.segPool.push(A);
    }
  }
  freePose(v, o) {
    const F = v.free; if (!F) { o.x = v.e.x; o.z = v.e.z; o.yaw = v.e.yaw; o.y = v.e.y; return o; }
    segPoint(F.F, F.fs, 0, _f); segPoint(F.F, F.fs - 0.65 * v.L, 0, _r);
    const dx = _f.x - _r.x, dz = _f.z - _r.z; o.yaw = dx * dx + dz * dz > 0.04 ? Math.atan2(dx, dz) : _f.yaw; o.x = (_f.x + _r.x) * 0.5; o.z = (_f.z + _r.z) * 0.5; o.y = _f.y; return o;
  }

  // ---------- wrecks: launched vehicles that landed ----------
  settle(e) {
    const tr = this.tr, ents = tr.ents; e.parked = true; e.drive = null; if (e.di >= 0) ents.undyn(e);
    if (e.k.ai !== 'car') return;
    const vc = tr.vehClass(e); if (!vc) return;
    const sy = Math.sin(e.yaw), cy = Math.cos(e.yaw), lanes = tr.net.lanes; let best = null, bl = 1e9, bs = 0;
    for (let i = 0; i < lanes.length; i++) {
      const S = lanes[i], rx = e.x - S.ax, rz = e.z - S.az, s = rx * S.dx + rz * S.dz; if (s < -4 || s > S.len + 4) continue;
      const l = -rx * S.dz + rz * S.dx; if (Math.abs(l) < Math.abs(bl)) { bl = l; best = S; bs = s; }
    }
    if (!best || Math.abs(bl) > 4.8) return;
    const cs = best.dx * sy + best.dz * cy, sn = -best.dz * sy + best.dx * cy, ext = 0.5 * (Math.abs(cs) * vc.L + Math.abs(sn) * vc.W), hw = 0.5 * (Math.abs(sn) * vc.L + Math.abs(cs) * vc.W);
    if (Math.abs(bl) - hw - 1.3 > 0) return;       // lies beside the lane: traffic passes
    const b = this.addBlock(best, bs - ext - 0.3, bs + ext + 0.3, bl, hw, e, 1e9); this.wrecks.push({ e, b, until: tr.t + 25 + tr.rng.next() * 35 });
  }

  // ---------- parked cars (curb) and bus stops ----------
  placeParked() {
    const tr = this.tr, ents = tr.ents, P = tr.parkedList, rows = new Map();
    for (let i = 0; i < P.length; i++) {
      const e = P[i]; if (!e.alive || e.k.ai !== 'car') continue; const sy = Math.sin(e.yaw), alongX = Math.abs(sy) > 0.7, c = alongX ? e.z : e.x, axis = (Math.round(c / PITCH - 0.5) + 0.5) * PITCH, lat = c - axis;
      if (Math.abs(lat) < 4.2 || Math.abs(lat) > 5.4) continue;
      const side = lat > 0 ? 1 : -1; if (alongX) e.z = axis + side * 5.65; else e.x = axis + side * 5.65;
      const key = (alongX ? 1 : 0) + ',' + axis + ',' + side, along = alongX ? e.x : e.z; let a = rows.get(key); if (!a) rows.set(key, (a = []));
      a.push({ e, along, alongX, L: (tr.vehClass(e) || { L: 4.3 }).L });
    }
    for (const a of rows.values()) {
      a.sort((p, q) => p.along - q.along);
      let prev = null;
      for (let i = 0; i < a.length; i++) {
        const c = a[i], e = c.e, cb = Math.round(c.along / PITCH) * PITCH, lim = PITCH * 0.5 - 13.5;   // keep the 13.5 m before every junction centre free: buses / trucks swing wide in turns, crosswalks stay clear
        let al = c.along; if (prev && prev.cb === cb) { const need = prev.along + (prev.L + c.L) * 0.5 + 0.7; if (al < need) al = need; }
        if (Math.abs(al - cb) > lim) { ents.remove(e); continue; }
        if (al !== c.along) { if (c.alongX) e.x = al; else e.z = al; c.along = al; }
        prev = { cb, along: c.along, L: c.L }; if (e.hk !== null) ents.hashMove(e); ents.write(e);
      }
    }
  }
  findBusStops() {
    const tr = this.tr, k = KINDS.busstop; if (!k || !k.batch) return; const list = k.batch.list, lanes = tr.net.lanes; let id = 1;
    for (let i = 0; i < list.length; i++) {
      const e = list[i]; let best = null, bd = 1e9, bs = 0;
      for (let j = 0; j < lanes.length; j++) {
        const S = lanes[j], rx = e.x - S.ax, rz = e.z - S.az, s = rx * S.dx + rz * S.dz; if (s < S.len * 0.15 || s > S.len * 0.85) continue;
        const l = -rx * S.dz + rz * S.dx; if (l < 3.5 || l > 12) continue; if (l < bd) { bd = l; best = S; bs = s; }
      }
      if (!best) continue; if (!best.stops) best.stops = [];
      best.stops.push({ id: id++, sc: bs, goal(L) { return this.sc + 0.4 * L; } }); this.stopsTotal++;
    }
    for (let j = 0; j < lanes.length; j++) { const S = lanes[j]; if (S.stops) { S.stops.sort((a, b) => a.sc - b.sc); } }
  }

  // ---------- diagnostics ----------
  // exact oriented-rectangle overlap audit between nearby vehicles; returns { pairs, worst } (worst = penetration depth in metres)
  auditOverlaps() {
    const vs = this.tr.vs, cell = 12, grid = new Map(); let pairs = 0, worst = 0;
    for (const v of vs) { if (v.mode === MODE_DEAD) continue; const e = v.e, k = Math.floor(e.x / cell) * 10007 + Math.floor(e.z / cell); let a = grid.get(k); if (!a) grid.set(k, (a = [])); a.push(v); }
    for (const v of vs) {
      if (v.mode === MODE_DEAD) continue; const gx = Math.floor(v.e.x / cell), gz = Math.floor(v.e.z / cell);
      for (let i = -1; i <= 1; i++) for (let j = -1; j <= 1; j++) { const a = grid.get((gx + i) * 10007 + gz + j); if (!a) continue; for (const w of a) { if (w.id <= v.id) continue; const p = rectPen(v, w, 0.05); if (p > 0.02) { pairs++; if (p > worst) worst = p; } } }
    }
    return { pairs, worst };
  }
}
function rectPen(a, b, shrink) {
  const ea = a.e, eb = b.e, ca = Math.cos(ea.yaw), sa = Math.sin(ea.yaw), cb = Math.cos(eb.yaw), sb = Math.sin(eb.yaw);
  const ua0 = sa, ua1 = ca, ra0 = -ca, ra1 = sa, ub0 = sb, ub1 = cb, rb0 = -cb, rb1 = sb;
  const hl1 = a.L / 2 - shrink, hw1 = a.W / 2 - shrink * 0.5, hl2 = b.L / 2 - shrink, hw2 = b.W / 2 - shrink * 0.5, dx = eb.x - ea.x, dz = eb.z - ea.z; let min = 1e9;
  for (let k = 0; k < 4; k++) {
    const ax0 = k === 0 ? ua0 : k === 1 ? ra0 : k === 2 ? ub0 : rb0, ax1 = k === 0 ? ua1 : k === 1 ? ra1 : k === 2 ? ub1 : rb1;
    const pa = hl1 * Math.abs(ua0 * ax0 + ua1 * ax1) + hw1 * Math.abs(ra0 * ax0 + ra1 * ax1), pb = hl2 * Math.abs(ub0 * ax0 + ub1 * ax1) + hw2 * Math.abs(rb0 * ax0 + rb1 * ax1);
    const pen = pa + pb - Math.abs(dx * ax0 + dz * ax1); if (pen <= 0) return 0; if (pen < min) min = pen;
  }
  return min;
}
