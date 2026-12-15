// ---- CARS ---- Road network compiler for the traffic simulation (pure maths, no THREE).
// Turns the city's road graph (city.roadNodes / nodeList / edges: nodes {x,z,adj}) into
//   * directed lanes (one per travel direction, right-hand traffic, lane centre = laneOff right of the road axis),
//   * junction connectors (cubic bezier through the box, arc-length tables, curvature speed cap),
//   * per-node conflict tables (which connectors cross / merge) used for conflict-free box entry,
//   * signal plans (greedy phase colouring, green / amber / all-red, per-node offset, state computed arithmetically from time).
// It reads only x / z / adj of nodes and the edge pairs, tolerates extra fields (u, v, y, hw ...), dead ends, T-junctions, any angle.
import { hash3 } from './util.js';

export const SEG_LANE = 0, SEG_CONN = 1;
export const TURN_STRAIGHT = 0, TURN_RIGHT = 1, TURN_LEFT = 2, TURN_U = 3;
export const MODE_DRIVE = 0, MODE_WRECK = 1, MODE_DEAD = 2, MODE_FREE = 3;      // vehicle modes (lane following / stationary obstacle / gone / kinematic path)
const PI = Math.PI, TAU = Math.PI * 2;

export class Seg {
  constructor(kind, id) {
    this.kind = kind; this.id = id; this.len = 0;
    this.head = null; this.tail = null; this.dep = null; this.n = 0;            // vehicle list (head = front-most), last vehicle that left this segment
    this.ax = 0; this.az = 0; this.dx = 0; this.dz = 1; this.yaw = 0; this.y0 = 0; this.y1 = 0;   // lane geometry (start of the lane centre line)
    this.px = null; this.pz = null; this.pyaw = null; this.ns = 0; this.step = 1;   // connector tables (uniform arc-length stations)
    this.node = null;                              // lane: the node at its end (stop line); connector: owning node
    this.from = null;                              // lane: node at its start
    this.inLane = null; this.out = null;           // connector: arriving lane / leaving lane
    this.conns = [];                               // lane: connectors leaving the lane's end node
    this.rev = null;                               // lane: opposite direction lane of the same edge
    this.vmax = 13; this.resv = 0;                 // speed limit / curve cap; lane: metres of exit space promised to claimed vehicles
    this.sg = 2; this.sgc = 0;                  // lane: signal state of the stop line (0 red, 1 amber, 2 green) / unused
    this.turn = 0; this.prio = 3; this.uturn = false; this.ci = 0; this.kappa = 0;   // connector data
    this.stops = null;                             // lane: bus stops [{s, id}]
    this.edge = -1; this.hw = 7; this.deadEnd = false; this.sigFree = false;
    this.hl = 0;                                   // lane: head-of-line vehicle ticket holder marker (unused by the compiler)
  }
}

export class NetNode {
  constructor(id, ref) {
    this.id = id; this.ref = ref; this.x = ref.x; this.z = ref.z; this.rb = 7; this.deg = 0;
    this.ins = []; this.outs = []; this.conns = [];     // incoming lanes / outgoing lanes / connectors
    this.act = [];                                       // vehicles holding a claim in the box
    this.nc = 0; this.cf = null; this.cs = null; this.ce = null;   // conflict tables nc*nc
    this.sig = null;                                     // signal plan or null
  }
}

// ---------- cubic bezier helpers ----------
function bez(p0, p1, p2, p3, t) { const u = 1 - t; return u * u * u * p0 + 3 * u * u * t * p1 + 3 * u * t * t * p2 + t * t * t * p3; }
function bezD(p0, p1, p2, p3, t) { const u = 1 - t; return 3 * u * u * (p1 - p0) + 6 * u * t * (p2 - p1) + 3 * t * t * (p3 - p2); }

// Build the station tables of a connector from four control points per axis. Fills len, px/pz/pyaw, kappa.
export function bakeBezier(S, x0, z0, x1, z1, x2, z2, x3, z3, startYaw) {
  const M = 96, ts = new Float64Array(M + 1), cum = new Float64Array(M + 1);
  let px = x0, pz = z0, L = 0;
  for (let i = 1; i <= M; i++) { const t = i / M, x = bez(x0, x1, x2, x3, t), z = bez(z0, z1, z2, z3, t); L += Math.hypot(x - px, z - pz); cum[i] = L; px = x; pz = z; ts[i] = t; }
  S.len = L; const ns = Math.max(3, Math.ceil(L / 0.5) + 1); S.ns = ns; S.step = L / (ns - 1);
  S.px = new Float32Array(ns); S.pz = new Float32Array(ns); S.pyaw = new Float32Array(ns);
  let j = 0, prevYaw = startYaw;
  for (let i = 0; i < ns; i++) {
    const s = i * S.step; while (j < M - 1 && cum[j + 1] < s) j++;
    const a = cum[j], b = cum[j + 1], u = b > a ? (s - a) / (b - a) : 0, t = ts[j] + (ts[j + 1] - ts[j]) * u;
    S.px[i] = bez(x0, x1, x2, x3, t); S.pz[i] = bez(z0, z1, z2, z3, t);
    const dx = bezD(x0, x1, x2, x3, t), dz = bezD(z0, z1, z2, z3, t); let yaw = Math.atan2(dx, dz);
    while (yaw - prevYaw > PI) yaw -= TAU; while (yaw - prevYaw < -PI) yaw += TAU;   // unwrapped: continuous along the path
    S.pyaw[i] = yaw; prevYaw = yaw;
  }
  // max curvature over a ~1.6 m window (robust against table noise)
  const w = Math.max(1, Math.round(1.6 / S.step)); let kmax = 0;
  for (let i = 0; i + w < ns; i++) { const k = Math.abs(S.pyaw[i + w] - S.pyaw[i]) / (w * S.step); if (k > kmax) kmax = k; }
  S.kappa = kmax;
}

// Point / heading on a segment: s metres from its start, dl metres to the right of the segment's centre line (positive = right of travel).
// Outside [0, len] the end tangents are extended linearly. Writes o.x, o.z, o.yaw, o.y.
export function segPoint(S, s, dl, o) {
  if (S.kind === SEG_LANE) {
    o.x = S.ax + S.dx * s - S.dz * dl; o.z = S.az + S.dz * s + S.dx * dl; o.yaw = S.yaw;
    const f = S.len > 0 ? s / S.len : 0; o.y = S.y0 + (S.y1 - S.y0) * (f < 0 ? 0 : f > 1 ? 1 : f); return o;
  }
  const f = s / S.step, ns = S.ns;
  if (f <= 0) { const yw = S.pyaw[0]; o.x = S.px[0] + Math.sin(yw) * s; o.z = S.pz[0] + Math.cos(yw) * s; o.yaw = yw; }
  else if (f >= ns - 1) { const yw = S.pyaw[ns - 1], r = s - S.len; o.x = S.px[ns - 1] + Math.sin(yw) * r; o.z = S.pz[ns - 1] + Math.cos(yw) * r; o.yaw = yw; }
  else { const i = f | 0, u = f - i; o.x = S.px[i] + (S.px[i + 1] - S.px[i]) * u; o.z = S.pz[i] + (S.pz[i + 1] - S.pz[i]) * u; o.yaw = S.pyaw[i] + (S.pyaw[i + 1] - S.pyaw[i]) * u; }
  o.y = S.y0; if (dl !== 0) { o.x -= Math.cos(o.yaw) * dl; o.z += Math.sin(o.yaw) * dl; }
  return o;
}

// ---------- compile ----------
// opt: { road, laneOff, roadY, vLimit, seed, minLane }
export function compileNet(city, opt) {
  const road = opt.road, laneOff = opt.laneOff, roadY = opt.roadY, vLimit = opt.vLimit;
  const nodes = []; const byRef = new Map();
  const nl = city.nodeList || []; for (const r of nl) { if (byRef.has(r)) continue; const n = new NetNode(nodes.length, r); n.rb = (r.hw || road / 2); n.y = Number.isFinite(r.y) ? r.y : roadY; nodes.push(n); byRef.set(r, n); }
  const getNode = (r) => { let n = byRef.get(r); if (!n) { n = new NetNode(nodes.length, r); n.rb = (r.hw || road / 2); n.y = Number.isFinite(r.y) ? r.y : roadY; nodes.push(n); byRef.set(r, n); } return n; };
  // edge list: city.edges pairs, else derived from adjacency
  let pairs = city.edges && city.edges.length ? city.edges : null;
  if (!pairs) { pairs = []; const seen = new Set(); for (const r of nl) for (const q of r.adj || []) { const k = r.x < q.x || (r.x === q.x && r.z < q.z) ? [r, q] : [q, r]; const key = k[0].x + ',' + k[0].z + '|' + k[1].x + ',' + k[1].z; if (!seen.has(key)) { seen.add(key); pairs.push(k); } } }
  const lanes = [], conns = [], edges = []; let segId = 0;
  const seenEdge = new Set();
  for (const [ra, rb] of pairs) {
    if (!ra || !rb || ra === rb) continue; const A = getNode(ra), B = getNode(rb); const key = A.id < B.id ? A.id * 100003 + B.id : B.id * 100003 + A.id; if (seenEdge.has(key)) continue; seenEdge.add(key);
    const dx = B.x - A.x, dz = B.z - A.z, L = Math.hypot(dx, dz); if (L < 1) continue; const ux = dx / L, uz = dz / L;
    const len = L - A.rb - B.rb; if (len < (opt.minLane || 6)) continue;
    const ei = edges.length; const lo = ra.laneOff ?? rb.laneOff ?? laneOff;
    const mk = (P, Q, ux2, uz2, ys, ye) => {
      const S = new Seg(SEG_LANE, segId++); S.len = len; S.dx = ux2; S.dz = uz2; S.yaw = Math.atan2(ux2, uz2);
      const rx = -uz2, rz = ux2; S.ax = P.x + ux2 * P.rb + rx * lo; S.az = P.z + uz2 * P.rb + rz * lo; S.y0 = ys; S.y1 = ye; S.from = P; S.node = Q; S.edge = ei; S.vmax = vLimit; S.hw = road / 2; return S;
    };
    const l1 = mk(A, B, ux, uz, A.y, B.y), l2 = mk(B, A, -ux, -uz, B.y, A.y); l1.rev = l2; l2.rev = l1;
    lanes.push(l1, l2); edges.push({ a: A, b: B, ab: l1, ba: l2, len: L }); A.outs.push(l1); B.ins.push(l1); B.outs.push(l2); A.ins.push(l2);
  }
  // connectors
  for (const n of nodes) {
    n.deg = n.outs.length; if (!n.ins.length) continue;
    for (const li of n.ins) {                                    // arriving lane
      const tx = li.dx, tz = li.dz;                              // travel direction
      const ex = li.ax + tx * li.len, ez = li.az + tz * li.len;  // lane end = box boundary
      for (const lo of n.outs) {
        const isU = lo === li.rev;
        if (isU && n.deg > 1 && !opt.allowU) { /* U-turn connectors exist everywhere (panic / dead end); the router excludes them otherwise */ }
        const sx = lo.ax, sz = lo.az, ox = lo.dx, oz = lo.dz;
        const cr = tx * oz - tz * ox, dt = tx * ox + tz * oz, ang = Math.atan2(cr, dt);   // + = right
        const C = new Seg(SEG_CONN, segId++); C.node = n; C.inLane = li; C.out = lo; C.uturn = isU; C.edge = -1; C.hw = li.hw;
        const chord = Math.hypot(sx - ex, sz - ez); let k;
        if (isU) k = Math.max(6.5, chord * 1.05); else if (Math.abs(ang) < 0.12) k = chord / 3; else k = chord * (0.36 + 0.1 * Math.min(1, Math.abs(ang) / PI));
        // straight-ish connectors between offset lanes (small lateral shift): keep tangents, bezier handles it
        bakeBezier(C, ex, ez, ex + tx * k, ez + tz * k, sx - ox * k, sz - oz * k, sx, sz, li.yaw);
        C.y0 = n.y; C.y1 = n.y;
        C.turn = isU ? TURN_U : Math.abs(ang) < 0.46 ? TURN_STRAIGHT : ang > 0 ? TURN_RIGHT : TURN_LEFT;
        C.prio = C.turn === TURN_STRAIGHT || C.turn === TURN_RIGHT ? 3 : C.turn === TURN_LEFT ? 2 : 1;
        C.ci = n.conns.length; n.conns.push(C); conns.push(C); li.conns.push(C);
        C.vmax = Math.max(2.2, Math.min(vLimit, Math.sqrt((opt.aLat || 2.8) / Math.max(0.02, C.kappa))));
      }
    }
    n.nc = n.conns.length;
    // dead-end: the only connector is the U-turn
    for (const li of n.ins) li.deadEnd = n.deg === 1;
  }
  // conflict tables
  const thr = opt.conflictDist || 3.4;
  for (const n of nodes) {
    const nc = n.nc; if (!nc) continue;
    n.cf = new Uint8Array(nc * nc); n.cs = new Float32Array(nc * nc); n.ce = new Float32Array(nc * nc);
    for (let a = 0; a < nc; a++) {
      const A = n.conns[a];
      for (let b = 0; b < nc; b++) {
        if (a === b) continue; const B = n.conns[b]; if (A.inLane === B.inLane) continue;       // same arriving lane: they follow each other
        if (A.out === B.out) { n.cf[a * nc + b] = 2; n.cs[a * nc + b] = A.len; n.ce[a * nc + b] = A.len; continue; }   // merge into the same lane
        // sample distance
        let first = -1, last = -1;
        for (let i = 0; i < A.ns; i += 2) {
          const x = A.px[i], z = A.pz[i]; let hit = false;
          for (let j = 0; j < B.ns; j += 2) { const ddx = B.px[j] - x, ddz = B.pz[j] - z; if (ddx * ddx + ddz * ddz < thr * thr) { hit = true; break; } }
          if (hit) { if (first < 0) first = i; last = i; }
        }
        if (first >= 0) { n.cf[a * nc + b] = 1; n.cs[a * nc + b] = first * A.step; n.ce[a * nc + b] = Math.min(A.len, (last + 1) * A.step); }
      }
    }
  }
  return { nodes, lanes, conns, edges, byRef, segCount: segId };
}

// ---------- signals ----------
// Plan: phases [{lanes:[...], g}], amber, allRed, cycle, off. state(t) -> fills lane.sg for all arriving lanes.
export function planSignals(net, seed, opt) {
  const amber = opt.amber ?? 3.0, allRed = opt.allRed ?? 1.5; let count = 0;
  for (const n of net.nodes) {
    n.sig = null; const ins = n.ins.filter((l) => l.conns.length); if (n.deg < 3 || ins.length < 3) continue;
    // lanes ordered by approach angle so phases are stable
    ins.sort((a, b) => Math.atan2(-a.dx, -a.dz) - Math.atan2(-b.dx, -b.dz));
    const conflict = (la, lb) => {
      for (const ca of la.conns) { if (ca.prio < 3) continue; for (const cb of lb.conns) { if (cb.prio < 3) continue; if (n.cf[ca.ci * n.nc + cb.ci]) return true; } } return false;
    };
    const groups = [];
    for (const l of ins) {
      let placed = false;
      for (const g of groups) { let ok = true; for (const m of g) if (conflict(l, m)) { ok = false; break; } if (ok) { g.push(l); placed = true; break; } }
      if (!placed) groups.push([l]);
    }
    if (groups.length < 2) { continue; }                   // nothing conflicts: no signal needed
    const h = hash3(n.ref.u ?? Math.round(n.x), n.ref.v ?? Math.round(n.z), seed | 0);
    const ph = groups.map((g, i) => ({ lanes: g, g: (g.length >= 2 ? 13 : 9) + Math.floor(hash3(i, n.id, seed | 0) * 4) }));
    let cyc = 0; for (const p of ph) { p.t0 = cyc; cyc += p.g + amber + allRed; }
    n.sig = { phases: ph, amber, allRed, cycle: cyc, off: h * cyc, next: 0, idx: -1, sub: -1 };
    for (const p of ph) for (const l of p.lanes) l.sgPhase = ph.indexOf(p);
    for (const l of ins) l.hasSig = true;
    count++;
  }
  return count;
}

// advance a node's signal to time t; returns true when the state changed. Sets lane.sg (0 red, 1 amber, 2 green) and n.sig.next (time of the next change).
export function signalAt(n, t) {
  const s = n.sig; if (!s) return false;
  const tt = (((t + s.off) % s.cycle) + s.cycle) % s.cycle; let k = 0; const P = s.phases;
  while (k + 1 < P.length && tt >= P[k + 1].t0) k++;
  const p = P[k], u = tt - p.t0; let sub, rem;
  if (u < p.g) { sub = 2; rem = p.g - u; } else if (u < p.g + s.amber) { sub = 1; rem = p.g + s.amber - u; } else { sub = 0; rem = (k + 1 < P.length ? P[k + 1].t0 : s.cycle) - tt; }
  s.next = t + rem + 1e-6;
  if (k === s.idx && sub === s.sub) return false;
  s.idx = k; s.sub = sub;
  const clr = sub === 0 && u >= p.g + s.amber ? 1 : 0;
  for (let i = 0; i < P.length; i++) { const st = i === k ? sub : 0, c = i === k ? clr : 0; for (const l of P[i].lanes) { l.sg = st; l.sgc = c; } }
  return true;
}
