// ---- CARS ---- Traffic simulation: lanes, junctions, signals, car following, routing; hooks into Entities (see entities.js ---- CARS ---- hunks).
// Vehicles (cars, vans, buses, trucks, bikes, emergency vehicles, jeeps, tanks) drive on a lane network compiled from the city's road graph (trafficNet.js).
//  * one directed lane per travel direction (right-hand traffic), junction connectors are bezier paths with a curvature speed cap
//  * every lane and connector keeps a doubly linked list of its vehicles (front-most first): leader look-up is O(1), the whole step is O(vehicles)
//  * IDM car following plus a collision-free safe-speed clamp; virtual obstacles for stop lines, wrecks, bus stops and monsters
//  * junction boxes are entered through claims: a vehicle takes a claim on its connector only when no conflicting connector is occupied, the exit lane has room
//    for it (no gridlock) and signals / priorities allow it; signals are computed arithmetically from the clock (deterministic)
//  * trafficReact.js adds the size-aware reactions to monsters (honking, roadkill, panic, emergency vehicles), trafficViz.js the lamps, signal heads and stop lines
import { RNG, clamp, angDiff, TAU } from './util.js';
import { KINDS } from './kinds.js';
import { PLAT } from './world.js';
import { PITCH, ROAD } from './city.js';
import { compileNet, planSignals, signalAt, segPoint, SEG_LANE, SEG_CONN, TURN_STRAIGHT, TURN_RIGHT, TURN_LEFT, TURN_U, MODE_DRIVE, MODE_WRECK, MODE_DEAD, MODE_FREE } from './trafficNet.js';
import { React } from './trafficReact.js';
import { TrafficViz } from './trafficViz.js';

export { MODE_DRIVE, MODE_WRECK, MODE_DEAD, MODE_FREE };
export const STOP_BACK = 0.9;           // front bumper stops this far before the end of the lane (the painted line is just ahead)
const BC = 3.4, AGE = 12;                         // comfortable braking used for decision distances
const LANE_OFF_K = 0.21;                // lane centre = ROAD * K right of the road axis (2.94 m on a 14 m road)

// per class parameters: L length, W width, v0 desired speed, A accel, B comfortable decel, T headway, s0 minimum gap, bmax emergency decel, cap = curve speed factor
export const VEH = {
  car: { L: 4.3, W: 1.8, v0: 11.5, A: 2.4, B: 3.2, T: 1.2, s0: 2.0, bmax: 8.5, cap: 1.0, role: 0 },
  taxi: { L: 4.3, W: 1.8, v0: 12, A: 2.6, B: 3.2, T: 1.1, s0: 2.0, bmax: 8.5, cap: 1.0, role: 0 },
  police: { L: 4.5, W: 1.9, v0: 13, A: 3.2, B: 3.6, T: 1.0, s0: 2.0, bmax: 9, cap: 1.1, role: 1 },
  ambulance: { L: 5.6, W: 2.1, v0: 13, A: 2.8, B: 3.4, T: 1.0, s0: 2.0, bmax: 8, cap: 1.0, role: 2 },
  firetruck: { L: 8.6, W: 2.5, v0: 11.5, A: 2.0, B: 3.0, T: 1.1, s0: 2.2, bmax: 7, cap: 0.85, role: 2 },
  van: { L: 5.4, W: 2.0, v0: 9.5, A: 1.9, B: 3.0, T: 1.3, s0: 2.2, bmax: 7.5, cap: 0.95, role: 0 },
  bus: { L: 11.4, W: 2.55, v0: 8.5, A: 1.3, B: 2.4, T: 1.4, s0: 2.6, bmax: 5.5, cap: 0.78, role: 3 },
  truck: { L: 9.2, W: 2.5, v0: 8.5, A: 1.2, B: 2.4, T: 1.5, s0: 2.6, bmax: 6, cap: 0.78, role: 0 },
  bike: { L: 2.0, W: 0.75, v0: 13.5, A: 3.4, B: 3.8, T: 1.0, s0: 1.3, bmax: 9, cap: 1.15, role: 0 },
  jeep: { L: 4.4, W: 2.0, v0: 12.5, A: 2.6, B: 3.2, T: 1.2, s0: 2.0, bmax: 8.5, cap: 1.0, role: 0 },
  tank: { L: 7.4, W: 3.6, v0: 4.6, A: 1.0, B: 2.5, T: 1.5, s0: 3.0, bmax: 6, cap: 0.6, role: 0 },
};
export const ROLE_EM = 2;
const KEY_OF = new Map(); for (const [key, k] of Object.entries(KINDS)) KEY_OF.set(k, key);
for (const [k, L, W] of [['carH', 3.9, 1.74], ['carS', 4.6, 1.92], ['pickup', 5.2, 1.94]]) if (KINDS[k]) { VEH[k] = { ...VEH.car, L, W }; KEY_OF.set(KINDS[k], k); KINDS[k].drives = true; } // ---- P1:models ----

let VID = 1;
export class V {
  constructor(e, vc, key) {
    this.e = e; this.vc = vc; this.key = key; this.id = VID++; this.L = vc.L; this.W = vc.W; this.mode = MODE_DRIVE; this.vi = -1;
    this.seg = null; this.pos = 0; this.spd = 0; this.acc = 0; this.vn = 0; this.ahead = null; this.behind = null; this.pseg = null; this.pd = null;
    this.nconn = null; this.claim = null; this.rsv = 0; this.rsvLane = null; this.ci = -1; this.tic = 0;
    this.v0 = vc.v0; this.v0e = vc.v0; this.A = vc.A; this.B = vc.B; this.T = vc.T; this.s0 = vc.s0; this.bmax = vc.bmax; this.cap = vc.cap;
    this.lat = 0; this.latT = 0; this.role = vc.role; this.em = false;
    this.blink = 0; this.brake = 0; this.hold = 0; this.stopT = 0; this.lastStop = -1; this.dwell = 0;
    this.lx = 0; this.lz = 0; this.lyaw = 0; this.tilt = 0; this.tiltV = 0; this.roll = 0;
    this.rt = 0; this.react = 0; this.flag = 0; this.free = null; this.dyn = null; this.age = 0; this.moved = 0; this.mx = 0; this.mz = 0; this.yawSm = 0;
    this.dn = 0; this.dh = null; this.aimed = false; this.dent = 0; this.steam = 0; this.honkT = 0; this.sirenT = 0; this.panic = 0; this.seen = 0; this.tow = 0; this.lampOn = 1; this.lm = 0; this.slot = -1;
    this.redrun = 0; this.hitT = 0; this.nmi = -1; this.nd = 1e9; this.sm = 1; this.yl = 0; this.tm = -1; this.emT = 0; this.rl = 0; this.uw = 0; this.lured = null; this.bsSt = null; this.bsId = -1; this.bsDw = 0; this.abT = 0; this.rtT = 0; this.hornT = 0; this.sirenOn = 0; this.abandoned = false; this.latT = 0; this.pm = -1; this.pass = 0; this.passT = 0;
  }
}

const _o = { x: 0, z: 0, yaw: 0, y: 0 }, _p = { x: 0, z: 0, yaw: 0, y: 0 };

export class Traffic {
  constructor(ents) {
    this.ents = ents; this.city = ents.city; this.world = ents.world; this.rng = new RNG((ents.world.seed * 7 + 13) >>> 0);
    this.cfg = { density: 1, maxVeh: 400, cueSource: 'auto', signals: true, lamps: true };
    this.laneOff = ROAD * LANE_OFF_K; this.road = ROAD;
    this.roadY = PLAT + 0.04;
    this.net = null; this.vs = []; this.pending = []; this.parkedList = []; this.ready = false; this.dirty = false;
    this.sigNodes = []; this.t = 0; this.frame = 0; this.stats = { n: 0, moving: 0, claims: 0, forced: 0, overlaps: 0, wrecks: 0, hits: 0, honks: 0, ms: 0, steps: 0 };
    this.laneMap = new Map();
    this.compile();
    this.react = new React(this);
    this.viz = null;
  }
  get game() { return this.ents.game || null; }
  mobile() { const g = this.game; return !!(g && g.Q && g.Q.fpsCap); } // integration: city made entCull a desktop default, so only fpsCap (phone tier) marks mobile
  tier() { const g = this.game; return (g && g.tier) || 0; }
  compile() {
    const city = this.city;
    this.net = compileNet(city, { road: ROAD, laneOff: this.laneOff, roadY: this.roadY, vLimit: 15, aLat: 2.8 });
    planSignals(this.net, this.world.seed, {});
    for (const n of this.net.nodes) if (n.sig) this.sigNodes.push(n);
    for (const l of this.net.lanes) this.laneMap.set(l.from.id * 100003 + l.node.id, l);
    this.nodeOf = (ref) => this.net.byRef.get(ref);
  }
  // lane that runs from city node a to city node b (right-hand lane of that direction)
  laneBetween(a, b) { const A = this.net.byRef.get(a), B = this.net.byRef.get(b); if (!A || !B) return null; return this.laneMap.get(A.id * 100003 + B.id) || null; }

  // ---------- adoption (Entities.add hook) ----------
  adopt(e) {
    if (e.veh) return e.veh; const k = e.k, key = KEY_OF.get(k); const vc = VEH[key]; const d = e.drive;
    if (!vc || !d || !d.a || (k.ai !== 'car' && k.ai !== 'tank') || e.parked) return null;
    const v = new V(e, vc, key); e.veh = v;
    const jitter = e.spd && k.speed ? clamp(e.spd / k.speed, 0.8, 1.15) : 1; v.v0 = vc.v0 * jitter; v.v0e = v.v0;
    v.A = vc.A * (0.9 + 0.2 * this.rng.next()); v.T = vc.T * (0.85 + 0.3 * this.rng.next()); v.s0 = vc.s0 * (0.9 + 0.2 * this.rng.next());
    v.react = 0.5 + this.rng.next() * 0.9; v.flag = this.rng.next() < 0.14 ? 1 : 0;      // flag 1: distracted driver (late reaction)
    v.dwell = 0.6 + this.rng.next() * 0.4;                                                 // personal bus-stop appetite
    this.react.init(v);
    if (!this.ready) { this.pending.push(v); return v; }
    if (!this.place(v, d)) { this.drop(v); return null; }
    return v;
  }
  drop(v) { const e = v.e; e.veh = null; v.mode = MODE_DEAD; if (e.k.ai === 'car') { e.parked = true; } }
  // place a vehicle on the lane described by e.drive {a,b,t}; shifts along the lane / tries other lanes when the spot is taken
  place(v, d) {
    let lane = this.laneBetween(d.a, d.b);
    if (!lane) { // unknown edge: try any lane out of node a
      const A = this.net.byRef.get(d.a); if (A && A.outs.length) lane = A.outs[0]; else return false;
    }
    const want = clamp((d.t || 0) - lane.from.rb, 0, lane.len);
    if (this.putOnLane(v, lane, want)) return true;
    const A = lane.from, cand = []; for (const l of A.outs) if (l !== lane) cand.push(l); for (const l of lane.node.outs) cand.push(l);
    for (const l of cand) if (this.putOnLane(v, l, clamp(want, 0, l.len))) return true;
    const L = this.net.lanes, i0 = Math.floor(this.rng.next() * L.length);
    for (let i = 0; i < L.length; i++) { const l = L[(i0 + i) % L.length]; if (this.putOnLane(v, l, this.rng.next() * l.len)) return true; }
    return false;
  }
  slotFree(lane, front, L, gap) {      // is [front-L-gap, front+gap] free of vehicles on this lane (and of connector tails at the entry)?
    for (let w = lane.head; w; w = w.behind) { if (w.pos - w.L < front + gap && w.pos + gap > front - L) return false; if (w.pos < front - L - gap - 30) break; }
    if (front - L < 0 && lane.from) { /* rear sticks out of the lane start into the box: require the box exits feeding it to be calm */ }
    return true;
  }
  putOnLane(v, lane, pos) {
    const L = v.L, step = 2.5; let best = -1, bd = 1e9;
    for (let off = 0; off <= lane.len; off += step) {
      for (let sgn = -1; sgn <= 1; sgn += 2) {
        const p = pos + sgn * off; if (p < L + 0.5 || p > lane.len - 3) continue; if (!this.slotFree(lane, p, L, 3.5 + v.s0)) continue;
        if (off < bd) { bd = off; best = p; } break;
      }
      if (best >= 0) break;
    }
    if (best < 0) return false;
    v.seg = lane; v.pos = best; v.spd = Math.min(Math.min(v.v0, lane.vmax) * (0.5 + 0.3 * this.rng.next()), Math.sqrt(2 * 2.8 * Math.max(0, lane.len - STOP_BACK - best))); v.pseg = null; v.pd = null; v.claim = null; v.mode = MODE_DRIVE;
    this.insert(lane, v); v.nconn = this.route(v, lane); this.addVeh(v); this.syncDrive(v, lane); return true;
  }
  addVeh(v) { if (v.vi < 0) { v.vi = this.vs.length; this.vs.push(v); } const e = v.e; if (e.di >= 0 && e.ai !== 'tank') this.ents.undyn(e); }

  // ---------- lists ----------
  insert(S, v) {
    let w = S.tail; while (w && w.pos < v.pos) w = w.ahead;
    if (w) { v.ahead = w; v.behind = w.behind; if (w.behind) w.behind.ahead = v; else S.tail = v; w.behind = v; }
    else { v.ahead = null; v.behind = S.head; if (S.head) S.head.ahead = v; else S.tail = v; S.head = v; }
    S.n++; v.seg = S;
  }
  unlink(S, v) {
    if (v.ahead) v.ahead.behind = v.behind; else S.head = v.behind; if (v.behind) v.behind.ahead = v.ahead; else S.tail = v.ahead;
    S.n--; v.ahead = v.behind = null;
  }

  // ---------- routing ----------
  // choose the connector a vehicle takes at the end of lane S (weighted: straight .62, right .2, left .18; U-turns only at dead ends)
  route(v, S) {
    const cs = S.conns; if (!cs.length) return null; if (cs.length === 1) return cs[0];
    let tot = 0; const W = this._w || (this._w = new Float64Array(16)), n = Math.min(cs.length, 16);
    const bias = this.react.routeBias;
    for (let i = 0; i < n; i++) {
      const c = cs[i]; let w = c.turn === TURN_STRAIGHT ? 0.62 : c.turn === TURN_RIGHT ? 0.2 : c.turn === TURN_LEFT ? 0.18 : 0;
      if (c.uturn && cs.length <= 1) w = 1;
      if (bias || (v.e.mr && v.e.mr.goal)) w = this.react.routeWeight(v, c, w);   // MERGE: responding military (reactions.js mr.goal) also steers toward its monster
      if (w < 0) w = 0; W[i] = w; tot += w;
    }
    if (tot <= 0) { for (let i = 0; i < n; i++) if (cs[i].uturn) return cs[i]; return cs[0]; }
    let r = this.rng.next() * tot; for (let i = 0; i < n; i++) { r -= W[i]; if (r <= 0) return cs[i]; }
    return cs[n - 1];
  }

  // ---------- main update ----------
  /** the pictures of the traffic (lamps, headlight pools, doors): made behind the loading screen (Game.warmup), so that their programs are compiled there and not in the first second of play */
  ensureViz() {
    if (!this.viz && this.cfg.lamps) { try { this.viz = new TrafficViz(this); } catch (err) { this.viz = null; if (typeof console !== "undefined") console.warn("[traffic] visuals disabled:", err && err.message); } }
  }
  finalize() {
    if (this.ready) return; this.ready = true;
    if (this.react.finalize) this.react.finalize();
    // vehicles queued before the network was ready: place them (largest first so buses find room)
    const pend = this.pending; this.pending = []; pend.sort((a, b) => b.L - a.L);
    for (const v of pend) { if (v.mode === MODE_DEAD) continue; if (!this.place(v, v.e.drive)) this.drop(v); }
    // mobile cap
    const cap = this.cfg.maxVeh = this.mobile() ? 70 : 400; if (this.vs.length > cap) { let ex = this.vs.length - cap; for (let i = this.vs.length - 1; i >= 0 && ex > 0; i--) { const v = this.vs[i]; if (v.role === ROLE_EM || v.e.k.ai === 'tank') continue; this.removeSilent(v); ex--; } }
    this.ensureViz();
    for (const n of this.sigNodes) signalAt(n, this.ents.t || 0);
    this.compact();
  }
  removeSilent(v) { const e = v.e; this.release(e); this.ents.remove(e); }
  compact() {
    if (!this.dirty) return; this.dirty = false; const vs = this.vs; let j = 0;
    for (let i = 0; i < vs.length; i++) { const v = vs[i]; if (v.mode === MODE_DEAD) { v.vi = -1; continue; } v.vi = j; vs[j++] = v; }
    vs.length = j;
  }
  update(dt, t, ctx) {
    if (!this.ready) this.finalize();
    if (this.dirty) this.compact();
    const t0 = this.stats.profile ? performance.now() : 0;
    this.frame++; this.t = t; if (!(dt > 0)) return; if (dt > 0.25) dt = 0.25;
    for (let i = 0; i < this.sigNodes.length; i++) { const n = this.sigNodes[i]; if (t >= n.sig.next) signalAt(n, t); }
    const steps = dt > 0.05 ? Math.min(5, Math.ceil(dt / 0.05)) : 1, h = dt / steps;
    this.react.frame(dt, t, ctx);
    for (let s = 0; s < steps; s++) { this.step(h, t - dt + (s + 1) * h); }
    this.sync(dt, ctx);
    if (this.viz) this.viz.update(dt, t);
    if (t0) { this.stats.ms += performance.now() - t0; this.stats.steps++; }
  }

  step(h, t) {
    const vs = this.vs, n = vs.length;
    for (let i = 0; i < n; i++) { const v = vs[i]; if (v.mode === MODE_DEAD) continue; if (v.mode === MODE_DRIVE || v.mode === MODE_WRECK) this.calc(v, h, t); }
    for (let i = 0; i < n; i++) { const v = vs[i]; if (v.mode === MODE_DEAD) continue; if (v.mode === MODE_FREE) this.react.freeStep(v, h, t); else this.advance(v, h, t); }
    this.react.after(h, t);
  }

  // rear bumper of vehicle D measured from the end of lane `lane` (the origin of the junction box) along D's own path; NaN when D did not come from that lane
  rearAt(D, lane) {
    const s = D.seg; if (!s) return NaN;
    if (s.kind === SEG_CONN) return s.inLane === lane ? D.pos - D.L : NaN;
    const P = D.pseg; return P && P.kind === SEG_CONN && P.inLane === lane && P.out === s ? P.len + D.pos - D.L : NaN;
  }
  // Leader of v: sets this.lg (gap bumper to bumper) and this.lv (its speed) and this.lw; gap 1e9 if none within reach.
  leader(v) {
    const S = v.seg, p = v.pos; let gap = 1e9, vl = 0, w = null;
    const u = v.ahead; if (u) { this.lg = u.pos - u.L - p; this.lv = u.spd; this.lw = u; return; }
    const off = S.len - p, lane = S.kind === SEG_LANE; const N = lane ? v.nconn : S.out;
    if (N) {
      const t1 = N.tail;
      if (t1) { gap = off + t1.pos - t1.L; vl = t1.spd; w = t1; }
      else if (lane) { const t2 = N.out.tail; if (t2) { gap = off + N.len + t2.pos - t2.L; vl = t2.spd; w = t2; } }
    }
    // a vehicle that just left this lane / came out of a sibling connector and whose rear is still in the box
    const D = lane ? S.dep : v.pd, origin = lane ? S : S.inLane;
    if (D && D !== v && D.mode !== MODE_DEAD && D.seg !== S) {
      const rf = this.rearAt(D, origin);
      if (rf === rf) { const g2 = lane ? off + rf : rf - p; if (g2 < gap && g2 > -D.L - 1 && g2 < 14) { gap = g2; vl = D.spd; w = D; } }
    }
    this.lg = gap; this.lv = vl; this.lw = w;
  }

  // acceleration and next speed of v (positions of this step are untouched until advance())
  calc(v, h, t) {
    if (v.mode === MODE_WRECK) { v.vn = Math.max(0, v.spd - 9 * h); return; }
    const S = v.seg, p = v.pos, s = v.spd, lane = S.kind === SEG_LANE;
    let v0 = v.v0e; const lim = lane ? S.vmax : S.vmax * v.cap; if (lim < v0) v0 = lim;
    let inter = 0, vsafe = 1e9, aLim = 1e9; const bmx = v.bmax;
    // --- leader
    this.leader(v);
    let g = this.lg, vl = this.lv, lw = this.lw;
    if (g < 1e8 && lw && lw === v.ahead && lw.mode !== MODE_DEAD) {   // laterally clear of the leader (responder overtaking): follow the vehicle beyond it
      for (let k = 0; k < 3 && lw && this.react.ignoreLeader(v, lw); k++) { lw = lw.ahead; if (lw) { g = lw.pos - lw.L - p; vl = lw.spd; } else g = 1e9; }
    }
    if (g < 1e8) {
      if (lw && lw.mode !== MODE_DEAD && lw === v.ahead && this.react.ignoreLeader(v, lw)) { /* still clear (three vehicles abreast): ignore */ } else {
        const gg = g < 0.05 ? 0.05 : g, sx0 = v.s0 + (s > 0 ? s * v.T + (s * (s - vl)) / (2 * Math.sqrt(v.A * v.B)) : 0), sx = sx0 < v.s0 ? v.s0 : sx0; const q = sx / gg; inter = q * q;
        const tb = 0.35 * bmx, vs0 = -tb + Math.sqrt(tb * tb + vl * vl + 2 * bmx * Math.max(0, g - 0.45)); if (vs0 < vsafe) vsafe = vs0;
      }
    }
    // --- upcoming connector speed cap
    if (lane) {
      const N = v.nconn; if (N) {
        const d = S.len - p, cap = N.vmax * v.cap;
        if (d < 90) { const dd = d - 1 > 0.5 ? d - 1 : 0.5; if (s > cap) { const al = (cap * cap - s * s) / (2 * dd); if (al < aLim) aLim = al; } else if (d < 25 && cap < v0) v0 = Math.max(cap, 2.5); }
      }
    }
    // --- stop line (signals / claims / exit room) for the lane's head vehicle
    let stopG = 1e9;
    if (lane && !v.ahead) {
      const dLine = S.len - STOP_BACK - p;
      if (!v.claim && v.nconn) stopG = this.junction(v, S, dLine, t);
      else if (v.claim && v.hold > 0) stopG = dLine;
    }
    if (stopG < 1e8) {
      const gg = stopG < 0.05 ? 0.05 : stopG, sx0 = v.s0 * 0.4 + (s > 0 ? s * v.T * 0.7 + (s * s) / (2 * Math.sqrt(v.A * v.B)) : 0), q = sx0 / gg; if (q * q > inter) inter = q * q;
      const tb = 0.3 * bmx, vs1 = -tb + Math.sqrt(tb * tb + 2 * bmx * Math.max(0, stopG)); if (vs1 < vsafe) vsafe = vs1;
    }
    // --- reaction layer: monsters, bus stops, holds, emergency yielding
    const rs = this.react.obstacle(v, h, t); if (rs >= 0) { // rs = gap to a stationary virtual obstacle (>=0); -1 none
      const gg = rs < 0.05 ? 0.05 : rs, sx0 = v.s0 * 0.7 + (s > 0 ? s * v.T + (s * s) / (2 * Math.sqrt(v.A * v.B)) : 0), q = sx0 / gg; if (q * q > inter) inter = q * q;
      const tb = 0.3 * bmx, vs2 = -tb + Math.sqrt(tb * tb + 2 * bmx * Math.max(0, rs - 0.2)); if (vs2 < vsafe) vsafe = vs2;
    }
    v0 *= this.react.speedMul(v);
    let a; if (s <= v0) { const r = s / (v0 > 0.1 ? v0 : 0.1), r2 = r * r; a = v.A * (1 - r2 * r2 - inter); } else { a = -Math.min(v.B * 1.6, (s - v0) * 2.5) - v.A * inter; }
    if (aLim < a) a = aLim; if ((lane && (v.hold > 0 || v.e.aim)) || v.mode === MODE_WRECK) { a = -Math.max(v.B, s * 1.2); }
    if (a < -bmx) a = -bmx; else if (a > v.A) a = v.A;
    let vn = s + a * h; if (vn < 0) vn = 0;
    if (vn > vsafe) { const lo = s - bmx * h; vn = vsafe > lo ? vsafe : lo; if (vn < 0) vn = 0; }
    v.vn = vn;
  }

  // Decide what v does at the stop line of lane S. Returns the gap to a virtual stop obstacle or 1e9 when it may proceed (claim taken in that case).
  junction(v, S, dLine, t) {
    const s = v.spd, N = v.nconn, n = S.node; const dl = dLine < 0 ? 0 : dLine;
    const sig = S.hasSig && this.cfg.signals ? (S.sg === 0 && v.panic > 0.7 ? 2 : S.sg) : 2;     // a terrified driver (panic > 0.7) runs red lights; the claim rules still keep the box conflict free
    const canStop = s * s <= 2 * (v.bmax * 0.75) * Math.max(0, dl - 0.15);
    const comfort = s * s <= 2 * 4.2 * Math.max(0, dl - 0.3);
    const dReq = Math.max(6, (s * s) / (2 * BC) + 4);
    if (v.em && sig === 0 && this.react.emGo(v, S, dl)) { if (dl < dReq) { v.redrun = 1; const ok = this.tryClaim(v, N, t, false); v.redrun = 0; if (ok) return 1e9; } return dl < dReq ? dl : 1e9; }   // responders: cautious red run (yield to every conflicting approach)
    const sneak = N.prio < 3 && s < 1.2 && dl < 3.5 && (sig === 1 || S.sgc === 1);   // permissive left: a turner already at the line may use the amber / clearance time
    if (sig === 0) { if (sneak && this.tryClaim(v, N, t, false)) return 1e9; if (canStop || dl > 6) return dl; this.forced(v, 'red', dl); this.takeClaim(v, N, true); return 1e9; }
    if (sig === 1) { if (sneak) { if (this.tryClaim(v, N, t, false)) return 1e9; return dl; } if (comfort) return dl; if (dl < dReq || !canStop) { if (this.tryClaim(v, N, t, !canStop)) return 1e9; if (!canStop) { this.forced(v, 'amber', dl); this.takeClaim(v, N, true); return 1e9; } return dl; } return 1e9; }
    if (dl < dReq) { if (this.tryClaim(v, N, t, false)) return 1e9; if (!canStop) { this.forced(v, 'green', dl); this.takeClaim(v, N, true); return 1e9; } if (v.tic === 0) v.tic = t || 1e-3; return dl; }
    v.tic = 0; return 1e9;
  }

  forced(v, why, dl) { this.stats.forced++; if (this.dbg) this.dbg(why, v, dl); }
  // ---------- claims ----------
  tryClaim(v, C, t, force) {
    const n = C.node, O = C.out;
    // exit room (gridlock avoidance): space at the start of the exit lane not taken by vehicles or by earlier claims
    let free = O.len; const tl = O.tail; if (tl) free = tl.pos - tl.L;
    const need = Math.min(v.L + 1.6, O.len * 0.9); if (free - O.resv < need - (v.em ? 2 : 0) && !force) { v.dn = 1; return false; }
    if (!force && this.react.exitBlocked(O, need, v)) { v.dn = 1; return false; }
    const act = n.act, nc = n.nc, ci = C.ci;
    for (let i = 0; i < act.length; i++) {
      const h = act[i]; if (h === v) continue; const hc = h.claim, cfv = n.cf[hc.ci * nc + ci]; if (!cfv) continue;
      if (this.cleared(h, hc, cfv, n.ce[hc.ci * nc + ci], n.cs[hc.ci * nc + ci], C, v)) continue;
      if (force) continue; v.dn = 2; v.dh = h; return false;
    }
    if (!force) {
      // approaching vehicles of conflicting higher priority that will be at their stop line soon (gap acceptance for turners) and waiting equal-priority tickets;
      // a vehicle that has waited a long time (aged) is promoted one priority step, so permissive turners cannot starve behind a continuous stream
      const ins = n.ins, pv = v.redrun ? -1 : C.prio + (v.tic > 0 && t - v.tic > AGE ? 1 : 0);
      for (let i = 0; i < ins.length; i++) {
        const l = ins[i]; if (l === v.seg) continue; if (l.hasSig && l.sg !== 2) continue; const w = l.head; if (!w || w.claim || !w.nconn || w.mode !== MODE_DRIVE) continue; const wc = w.nconn;
        const cfv = n.cf[wc.ci * nc + ci]; if (!cfv) continue;
        const pw = wc.prio + (w.tic > 0 && t - w.tic > AGE ? 1 : 0);
        if (pw > pv) {
          for (let u = w; u; u = u.behind) { const d = l.len - u.pos; if (d > 45) break; const uc = u.nconn; if (!uc || n.cf[uc.ci * nc + ci] === 0 || uc.prio + (u.tic > 0 && t - u.tic > AGE ? 1 : 0) <= pv) continue; const eta = Math.max(0, d - STOP_BACK) / Math.max(u.spd, 3.0); if (eta < 3.0 + (u.spd < 1.5 ? -1.0 : 0) && (u.spd > 0.5 || d < 4)) { v.dn = 3; v.dh = u; if (v.tic === 0) v.tic = t || 1e-3; return false; } }
        } else if (pw === pv && w.tic > 0 && (v.tic === 0 || w.tic < v.tic)) {
          if (v.tic === 0) v.tic = t || 1e-3; v.dn = 4; v.dh = w; return false;
        }
      }
    }
    this.takeClaim(v, C, false); return true;
  }
  // has holder h (claim hc) passed the conflict with connector C? crossing: its rear is beyond the conflict; merge: its front is on the exit lane
  cleared(h, hc, cfv, ce, cs, C, v) {
    const hs = h.seg;
    if (cfv === 2) return hs === hc.out || (hs === hc && h.pos >= hc.len);
    let rear;
    if (hs === hc) rear = h.pos - h.L; else if (hs === hc.out) rear = hc.len + h.pos - h.L; else return false;
    if (rear > ce + 0.8 + 0.12 * h.L) return true;
    // lower priority may slip through if the holder has not reached the conflict yet and will not before we are out (only for turners)
    return false;
  }
  takeClaim(v, C, forced) {
    if (v.claim) return; const n = C.node, O = C.out; v.claim = C; v.ci = n.act.length; n.act.push(v); this.stats.claims++;
    const need = Math.min(v.L + 1.6, O.len * 0.9); O.resv += need; v.rsv = need; v.rsvLane = O; v.tic = 0; v.cn = n;
  }
  releaseClaim(v) {
    const C = v.claim; if (!C) return; const n = C.node, a = n.act, i = v.ci;
    if (a[i] === v) { const last = a.pop(); if (last !== v) { a[i] = last; last.ci = i; } } else { const j = a.indexOf(v); if (j >= 0) { const last = a.pop(); if (last !== v) { a[j] = last; last.ci = j; } } }
    if (v.rsv > 0 && v.rsvLane) { v.rsvLane.resv -= v.rsv; if (v.rsvLane.resv < 1e-6) v.rsvLane.resv = 0; }
    v.rsv = 0; v.rsvLane = null; v.claim = null; v.ci = -1;
  }

  // ---------- integrate + segment transitions ----------
  advance(v, h, t) {
    const s0 = v.spd, vn = v.vn; v.acc = (vn - s0) / h; v.spd = vn;
    const dp = (s0 + vn) * 0.5 * h; v.pos += dp; v.moved += dp; v.age += h;
    let S = v.seg;
    while (v.pos >= S.len) { if (!this.cross(v, S)) { v.pos = S.len; v.spd = 0; break; } S = v.seg; }
    if (v.claim && S === v.claim.out && v.pos - v.L > 0.15) this.releaseClaim(v);
    if (v.rsv > 0 && S === v.rsvLane) { v.rsvLane.resv -= v.rsv; if (v.rsvLane.resv < 1e-6) v.rsvLane.resv = 0; v.rsv = 0; v.rsvLane = null; }
    if (v.ahead && v.pos > v.ahead.pos + 0.01 && !v.em && !v.ahead.em) this.stats.overlaps++;   // (a responder being passed is re-ordered in react.after)
  }
  cross(v, S) {
    if (S.kind === SEG_LANE) {
      const C = v.nconn || this.route(v, S); if (!C) return false;
      if (!v.claim) { this.forced(v, 'cross', 0); this.takeClaim(v, C, true); }
      else if (v.claim !== C) { this.releaseClaim(v); this.takeClaim(v, C, true); }
      this.unlink(S, v); v.pos -= S.len; v.pd = S.dep === v ? null : S.dep; S.dep = v; v.pseg = S; this.insert(C, v); v.nconn = null; v.blink = C.turn === TURN_RIGHT ? 1 : C.turn === TURN_LEFT ? -1 : 0;
    } else {
      const O = S.out; this.unlink(S, v); v.pos -= S.len; v.pseg = S; v.pd = null; this.insert(O, v); v.nconn = this.route(v, O); v.blink = 0;
      const d = v.e.drive; if (d) { d.a = O.from.ref; d.b = O.node.ref; }
    }
    return true;
  }

  // ---------- entity transform ----------
  // position of the body centre / heading from the two-axle model
  pose(v, o) {
    if (v.mode === MODE_FREE) return this.react.freePose(v, o);
    const S = v.seg, L = v.L, p = v.pos, lat = v.lat; const fS = p - 0.15 * L, rS = p - 0.8 * L;
    segPoint(S, fS, lat, _o);
    const fx = _o.x, fz = _o.z, fy = _o.y, fyaw = _o.yaw;
    if (rS >= 0) segPoint(S, rS, lat, _p);
    else { const P = v.pseg; if (P) segPoint(P, P.len + rS, lat, _p); else segPoint(S, rS, lat, _p); }
    const dx = fx - _p.x, dz = fz - _p.z, d2 = dx * dx + dz * dz;
    o.yaw = d2 > 0.04 ? Math.atan2(dx, dz) : fyaw; o.x = (fx + _p.x) * 0.5; o.z = (fz + _p.z) * 0.5; o.y = fy;
    return o;
  }
  syncDrive(v, S) { const d = v.e.drive; if (d) { if (S.kind === SEG_LANE) { d.a = S.from.ref; d.b = S.node.ref; d.t = S.from.rb + v.pos; } d.v = v.spd; } this.writeEntity(v, 1 / 30, true); }
  sync(dt, ctx) {
    const vs = this.vs, n = vs.length, ents = this.ents; let moving = 0;
    const fr = this.frame, mons = ctx && ctx.monsters ? ctx.monsters : null;
    for (let i = 0; i < n; i++) {
      const v = vs[i]; if (v.mode === MODE_DEAD) continue;
      if (v.spd > 0.3) moving++;
      // far LOD: entities far from every monster are rewritten every 2nd / 4th frame only
      let lod = 1;
      if (mons && mons.length) { let d2 = 1e18; const e = v.e; for (let j = 0; j < mons.length; j++) { const m = mons[j]; const dx = m.x - e.x, dz = m.z - e.z, q = dx * dx + dz * dz; if (q < d2) d2 = q; } const R = ctx.maxR || 1; const near = 260 + R * 30; lod = d2 < near * near ? 1 : d2 < 4 * near * near ? 2 : 4; }
      v.lm += dt; if (lod > 1 && ((fr + v.id) % lod) !== 0) continue;
      this.writeEntity(v, v.lm, false); v.lm = 0;
    }
    this.stats.n = n; this.stats.moving = moving;
  }
  writeEntity(v, dt, force) {
    const e = v.e; this.pose(v, this._pose || (this._pose = { x: 0, z: 0, yaw: 0, y: 0 })); const q = this._pose;
    e.x = q.x; e.z = q.z; e.y = q.y; const aim = e.aim;
    if (aim) { /* tank aiming at a target: the turret code owns the yaw */ v.aimed = true; }
    else if (v.aimed) { e.yaw += angDiff(e.yaw, q.yaw) * Math.min(1, dt * 5); if (Math.abs(angDiff(e.yaw, q.yaw)) < 0.05) v.aimed = false; }
    else e.yaw = q.yaw;
    // body attitude: dive when braking, squat when accelerating, lean in curves (yawOff kinds: e.roll = nose pitch, e.pitch = roll; others swapped)
    const kk = e.k, off = kk.yawOff !== undefined; const tgt = -clamp(v.acc, -6, 3) * 0.006; v.tilt += (tgt - v.tilt) * Math.min(1, dt * 8);
    let lean = 0; if (v.seg && v.seg.kind === SEG_CONN) { lean = clamp(v.spd * v.spd * v.seg.kappa, 0, 4) * 0.008 * (v.seg.turn === TURN_LEFT ? 1 : v.seg.turn === TURN_RIGHT ? -1 : 0); }
    v.roll += (lean - v.roll) * Math.min(1, dt * 6);
    if (off) { e.roll = v.tilt + v.tiltV; e.pitch = v.roll; } else { e.pitch = v.tilt + v.tiltV; e.roll = v.roll; }
    this.react.pose(v, e);
    if (e.hk !== null) this.ents.hashMove(e); this.ents.write(e);
    const d = e.drive; if (d) { d.v = v.spd; if (v.seg && v.seg.kind === SEG_LANE) d.t = v.seg.from.rb + v.pos; }
  }

  // ---------- removal ----------
  release(e, launched) { // vehicle leaves traffic (launched, eaten, removed, crushed); frees claims, reservations and list slots
    const v = e.veh; if (!v) return; e.veh = null; if (v.mode === MODE_DEAD) return;
    this.releaseClaim(v); if (v.seg && v.mode !== MODE_FREE) this.unlink(v.seg, v);
    this.unlinkDep(v); v.mode = MODE_DEAD; this.dirty = true; v.seg = null; if (e.k.ai !== 'tank') e.drive = null; else if (launched) e.drive = null;
    this.react.released(v, launched);
  }
  unlinkDep(v) { const P = v.pseg; if (P && P.dep === v) P.dep = null; }
  // after a launched vehicle lands
  settle(e) { this.react.settle(e); }
  parked(e) { this.parkedList.push(e); }
  vehClass(e) { return VEH[KEY_OF.get(e.k)] || null; }
  dispose() { if (this.viz) { this.viz.dispose(); this.viz = null; } this.react.dispose(); this.vs.length = 0; this.pending.length = 0; }

  // ---------- diagnostics ----------
  // exact overlap audit between all vehicle pairs on the same / adjacent segments using oriented rectangles; returns {pairs, worst}
  audit() { return this.react.auditOverlaps(); }
}
