import { clamp, TAU, UNIT } from './util.js';
import { CELL, FH } from './building.js';
import { DECAL } from './envfx.js';
import { SEA } from './world.js';

// Environment effects of the six abilities (what they do to buildings, props, vehicles, ground and air). The gameplay side of each ability
// (cooldowns, damage to monsters, lure, entity launches, heat gauge) stays in monster.js; it calls the methods below.
// Everything scales with the ability level L (1..3) and the hero radius R (works for any R from ~1.1 up to ~30).

const T_WIN = 2, T_CURT = 4, T_SHOP = 5, OWN_LOW = 128;   // wall-edge codes of Building (building.js): read here, only ever cleared to "open"
const LOOSE = { cone: 1, bin: 1, crate: 1, barrel: 1, lounger: 1, umbrella: 1, mailbox: 1, bench: 1, dumpster: 1 };   // street furniture a roar sends skittering instead of knocking flat
const rr = (a, b) => a + Math.random() * (b - a);   // cosmetic randomness (particles); simulation-relevant draws use this.sr() = the world-seeded Destruction RNG

export class AbilFX {
  constructor(game, D) {
    this.G = game; this.D = D; this.fx = game.fx;
    this.waves = []; this.pq = []; this.pqFree = []; this.alarms = []; this.devils = [];
    this._oD = { heat: 0, sk: 1, dir: [0, 0] }; this._oW = { heat: 0, sk: 1, dir: [0, 0] }; this._oB = { heat: 0, sk: 1, dir: [0, 0] };   // reused carve option records (no per-frame allocation)
    this.sr = () => D.rng.next(); this.glassT = 0; this.alarmT = 0; this.stat = { waves: 0, windows: 0, plowed: 0, whirl: 0, thrown: 0, sprouts: 0, devils: 0, smashed: 0, marks: 0 };
    this.space = !!(game.world && game.world.mode === 'space');   // no street to scar out there: the fracture / furrow / gouge / burn marks are skipped
    this.tq = []; this.tqFree = []; this.bats = []; this._gf = (a, b) => D.gy(a, b); this._wm = null; this._wr = 0; this._qWh = (e) => this.whirlQuery(e);   // timed follow-ups, batted vehicles, shared ground sampler (no per-call closures)
  }
  opt(o, sk, heat, dx, dz) { o.sk = sk; o.heat = heat; o.dir[0] = dx; o.dir[1] = dz; return o; }
  nearPlayer(x, z, pad = 0) { const P = this.G.player; return !P || Math.hypot(P.x - x, P.z - z) < 380 + pad; }
  gm(m) { return m && m.alive ? m : null; }

  // ------------------------------------------------------------------
  // follow-ups that land a moment after their cause (second shock ring, dust front, cook-off pops): one pooled record each, no closures
  //   k 1 ring (a radius, b colour, c alpha) . 2 rolling dust front (a radius) . 3 cook-off pop (a size)
  // ------------------------------------------------------------------
  after(dt, k, x, y, z, a = 0, b = 0, c = 0) { if (this.tq.length >= 48) return; const q = this.tqFree.pop() || {}; q.t = dt; q.k = k; q.x = x; q.y = y; q.z = z; q.a = a; q.b = b; q.c = c; this.tq.push(q); }
  runLater(dt) {
    const fx = this.fx, Q = this.tq;
    for (let i = Q.length - 1; i >= 0; i--) {
      const q = Q[i]; q.t -= dt; if (q.t > 0) continue; Q[i] = Q[Q.length - 1]; Q.pop(); this.tqFree.push(q);
      if (q.k === 1) fx.shock(q.x, q.y, q.z, q.a, 0.7, q.b, q.c, 0.1);
      else if (q.k === 2) fx.roll(q.x, q.y, q.z, q.a, 10, 0xb8ae9c, 0.3, 1.1, 0.42);
      else if (q.k === 3) { const s = q.a; fx.flash(q.x, q.y + s * 0.5, q.z, s * 2.4, 0xffe0a0); fx.sparks(q.x, q.y + s * 0.5, q.z, s, 12, 0xffc060); fx.fire(q.x, q.y + s * 0.2, q.z, s * 0.8, 3); fx.smoke(q.x, q.y + s * 0.6, q.z, s, 2, 0x2c2a28); this.D.sfx('explode', q.x, q.z, 0.3, 1); }
    }
  }
  // a vehicle that has just been batted away (tail whirl, dash): followed until it lands; if it flies into a facade it punches a dent and drops as a wreck
  bat(e, m) { if (e._bat || e.wreck || this.bats.length >= 12) return; e._bat = true; this.bats.push({ e, m, t: 0 }); }
  updateBats(dt) {
    const G = this.G, D = this.D, fx = this.fx, city = G.city, B = this.bats;
    for (let i = B.length - 1; i >= 0; i--) {
      const q = B[i], e = q.e, p = e.phys; q.t += dt;
      if (!e.alive || e.abs || !p || q.t > 3.5) { e._bat = false; B[i] = B[B.length - 1]; B.pop(); continue; }
      const y = e.y + e.size * 0.3; if (!city || !city.solidAt || !city.solidAt(e.x, y, e.z)) continue;
      const sp = Math.hypot(p.vx, p.vz) || 1, ux = p.vx / sp, uz = p.vz / sp, r = clamp(e.size * 0.5, 1.5, 4.5), m = this.gm(q.m);
      D.carve(e.x, y, e.z, e.x + ux * r, y, e.z + uz * r, r, m, 0.3, 40, 1e9, this.opt(this._oD, 1.5, 0, ux * 0.6, uz * 0.6));   // the dent: an ordinary carve (same accounting as a thrown chunk landing)
      const bx = e.x - ux * r * 0.7, bz = e.z - uz * r * 0.7;
      fx.sparks(bx, y, bz, 1.8, 12, 0xffd090); fx.dust(bx, y, bz, r * 1.5, 5, 0xb4aa98); fx.glassShards(bx, y + 0.5, bz, 4, 0.5, -ux * 3, -uz * 3); fx.chips(bx, y, bz, r * 0.6, 5, 0x9a968c, -ux, -uz, 5); fx.flash(bx, y, bz, r * 1.6, 0xffe8c0);
      D.sfx('metal', e.x, e.z, 0.85, 2); D.sfx('impact', e.x, e.z, 0.5, 2);
      e.x = bx; e.z = bz; p.vx *= -0.22; p.vz *= -0.22; if (p.vy > 0) p.vy *= 0.3;   // drops back into the street as a wreck (maybe burning)
      D.flip(e, m, 0.45); D.juice(1.2, e.x, e.z, m); this.stat.smashed++;
      e._bat = false; B[i] = B[B.length - 1]; B.pop();
    }
  }

  // ------------------------------------------------------------------
  // expanding shock waves (roar, stomp): targets are collected once at cast time and hit when the front reaches them
  // ------------------------------------------------------------------
  wave(kind, m, L, max, v) {
    const G = this.G, D = this.D, TOP = D.TOPPLE, w = { kind, m, L, x: m.x, y: m.y, z: m.z, max, v, t: 0, front: 0, E: [], ei: 0, B: [], bi: 0, glass: 0 }, E = w.E, cap = D.mobile ? 140 : 300;
    G.ents.query(w.x, w.z, max, (e) => {
      if (!e.alive || e.abs || e.indoor || e.furn) return; const dx = e.x - w.x, dz = e.z - w.z, d = Math.sqrt(dx * dx + dz * dz); if (d > max) return;
      const k = e.k; let c = 0;
      if (TOP[k._dk] && !e.fallen) c = 1; else if (kind === 0 && k.cat === 'life' && (e.ai === 'walker' || e.ai === 'animal')) c = 2; else if (k.cat === 'vehicle' && e.ai === 'car') c = 3;
      if (c) E.push({ e, d, c });
    });
    E.sort((a, b) => a.d - b.d); if (E.length > cap) E.length = cap;
    const list = G.city.nearBuildings(w.x, w.z, max + 4, []);
    for (const b of list) { const dx = Math.max(b.x0 - w.x, 0, w.x - b.x1), dz = Math.max(b.z0 - w.z, 0, w.z - b.z1), d = Math.sqrt(dx * dx + dz * dz); if (d <= max) w.B.push({ b, d }); }
    w.B.sort((a, b) => a.d - b.d); this.waves.push(w); this.stat.waves++; return w;
  }

  // ---------------- Hypnotic Roar ----------------
  roar(m, L) {
    const G = this.G, R = m.R; m._roarAt = G.t; const max = (7 + 3.4 * R) * (0.78 + 0.28 * L);
    this.wave(0, m, L, max, max / 0.85);
    const fx = this.fx, col = m.pal ? m.pal.glowHex : 0xffe0b0;
    fx.shock(m.x, m.y + 0.4, m.z, max, 0.85, col, 0.5, 0.11);
    if (L >= 2) fx.shock(m.x, m.y + 0.4, m.z, max * 0.72, 0.7, 0xffffff, 0.3, 0.08);
    if (!this.nearPlayer(m.x, m.z)) return;
    // the voice made visible: three sound rings leave the chest one after the other, air streaks race outwards with the front
    const cy = m.y + R * 0.95; this.after(0.1, 1, m.x, cy, m.z, max * 0.92, col, 0.42); this.after(0.22, 1, m.x, cy + R * 0.25, m.z, max * 0.8, 0xffffff, 0.3); this.after(0.36, 1, m.x, cy, m.z, max * 0.66, col, 0.24);
    const n = fx.nn(12 + 4 * L), v = max / 0.85;
    for (let i = 0; i < n; i++) { const a = (i / n) * TAU + rr(-0.2, 0.2), c = Math.cos(a), s = Math.sin(a), r0 = R * 0.9; fx.streak(m.x + c * r0, m.y + rr(0.3, 1.5) * R, m.z + s * r0, c * v, 0, s * v, 0.7 + R * 0.1, 0.5, i & 1 ? col : 0xffffff); }
    fx.roll(m.x, this.D.gy(m.x, m.z), m.z, max * 0.3, 8, 0xc8c0b0, 0.3, 1.5, 0.28);
  }
  quakeMul(m) { return this.G.t - (m._roarAt ?? -9) < 3.2 ? 1.3 : 1; }   // roar shortly before the stomp lands (the jump alone takes ~1.2-1.8 s): a bigger quake

  // ---------------- Quake Stomp ----------------
  stomp(m, L, radius) {
    const G = this.G, D = this.D, fx = this.fx, R = m.R, big = this.quakeMul(m) > 1, gy = D.gy(m.x, m.z);
    this.wave(1, m, L, radius, radius / 0.6);
    fx.shock(m.x, gy + 0.25, m.z, radius, 0.62, 0xffe0b0, 0.6, 0.13);
    if (big) { fx.shock(m.x, gy + 0.3, m.z, radius * 1.12, 0.8, 0xfff2d8, 0.45, 0.11); if (m.isPlayer) fx.addShake(0.3); }
    D.cracks(m.x, m.z, radius * 0.6, (5 + 2 * L + (big ? 4 : 0)) | 0, 0.9);
    // the mark: a fracture star as wide as the quake with a sunken bowl in the middle (stays for minutes)
    const gf = this._gf; if (!this.space) fx.decal(DECAL.star, m.x, m.z, clamp(radius * 1.3, 6, 120), gf, Math.random() * TAU, 0.95, 260); this.stat.marks++;
    fx.decal(DECAL.crater, m.x, m.z, clamp(R * 2.6 + 2, 5, 38), gf, Math.random() * TAU, 0.85, 220);
    if (!this.nearPlayer(m.x, m.z)) return;
    if (gy < SEA - 0.02) {   // a stomp in the sea: rings on the surface and a column of spray, no dust or pavement
      this.after(0.16, 1, m.x, SEA + 0.15, m.z, radius * 0.82, 0xe8f6ff, 0.34); this.after(0.34, 1, m.x, SEA + 0.15, m.z, radius * 0.58, 0xcfe8f8, 0.24);
      if (G.waterfx && G.waterfx.splash) G.waterfx.splash(m.x, m.z, clamp(R * 1.6, 1, 60), 1); else fx.steam(m.x, SEA + 0.1, m.z, clamp(R * 1.2, 1, 30), 8);
      return;
    }
    // the consequence: after-rings, a dust skirt that rolls out along the ground, pavement slabs heaved up around the feet
    this.after(0.16, 1, m.x, gy + 0.3, m.z, radius * 0.82, 0xfff2d8, 0.34); this.after(0.34, 1, m.x, gy + 0.3, m.z, radius * 0.58, 0xd8cfbc, 0.24);
    fx.roll(m.x, gy, m.z, radius * 0.42, 12 + 3 * L, 0xb8ae9c, 0.3, 1.25, 0.5); this.after(0.22, 2, m.x, gy, m.z, radius * 0.3);
    const ns = fx.nn(8 + 3 * L), sz = clamp(0.3 * R + 0.5, 0.7, 5), sp = 3 + R * 0.35;
    for (let i = 0; i < ns; i++) { const a = (i / ns) * TAU + rr(-0.3, 0.3), c = Math.cos(a), s = Math.sin(a), r = R * rr(1.0, 1.9); fx.addDebris(m.x + c * r, gy + 0.3, m.z + s * r, sz * rr(0.6, 1.3), i % 3 ? 0x56565a : 0x8a867c, { vx: c * sp * rr(0.5, 1.5), vy: (6 + R * 0.5) * rr(0.6, 1.3), vz: s * sp * rr(0.5, 1.5), life: 5 + Math.random() * 3, stretch: [1.5, 0.3, 1.1] }); }
    fx.haze(m.x, gy + R * 0.4, m.z, clamp(radius * 0.35, 4, 30), 2); D.sfx('debris', m.x, m.z, 0.7, R);
  }

  // ---------------- wave arrivals ----------------
  update(dt) {
    const G = this.G, D = this.D, fx = this.fx;
    for (let i = this.waves.length - 1; i >= 0; i--) {
      const w = this.waves[i]; w.t += dt; const pf = w.front; w.front = Math.min(w.max, w.t * w.v);
      let bud = 80; while (w.ei < w.E.length && w.E[w.ei].d <= w.front && bud-- > 0) this.hitEnt(w, w.E[w.ei++]);
      bud = 3; const t0 = performance.now(); while (w.bi < w.B.length && w.B[w.bi].d <= w.front && bud-- > 0 && performance.now() - t0 < 1.3) this.hitBld(w, w.B[w.bi++]);   // building work is time-boxed
      if (w.kind === 1 && pf < w.max * 0.92 && this.nearPlayer(w.x, w.z)) {   // dust ring riding the quake front
        const n = fx.nn(2 + (fx.sc(w.m.R) * 0.7 | 0)), sz = clamp(w.m.R * 0.35, 1.6, 10);
        for (let q = 0; q < n; q++) { const a = Math.random() * TAU, px = w.x + Math.cos(a) * w.front, pz = w.z + Math.sin(a) * w.front; fx.dust(px, D.gy(px, pz) + 0.3, pz, sz, 1, 0xb8ae9c); }
      }
      if (w.front >= w.max && w.ei >= w.E.length && w.bi >= w.B.length) this.waves.splice(i, 1);
    }
    if (this.pq.length) this.popGlass(); this.updateAlarms(dt); if (this.devils.length) this.updateDevils(dt);
    if (this.tq.length) this.runLater(dt); if (this.bats.length) this.updateBats(dt);
  }
  hitEnt(w, o) {
    const e = o.e; if (!e.alive || e.abs) return; const G = this.G, D = this.D, m = w.m, L = w.L, f = clamp(1 - o.d / w.max, 0.12, 1), il = 1 / (o.d || 1), ux = (e.x - w.x) * il, uz = (e.z - w.z) * il;
    if (o.c === 1) {
      const p = clamp(D.TOPPLE[e.k._dk] * (0.3 + 0.4 * L) * (0.4 + 0.9 * f) * (w.kind ? 1.2 : 1), 0, 0.97); if (this.sr() < p) D.topple(e, ux, uz, this.sr() * 0.12);
      else if (w.kind === 0 && f > 0.15 && LOOSE[e.k._dk] && !(e.prox && e.prox.fixed)) { const sp = (2.5 + 5 * f) * (0.7 + 0.15 * L); G.ents.launch(e, ux * sp, 1.2 + 2.2 * f, uz * sp, 5); }   // loose street furniture skitters away from the roar
    } else if (o.c === 2) {
      if (f > 0.2) { const sp = (1.2 + 2.4 * f) * (0.7 + 0.15 * L); G.ents.launch(e, ux * sp, 3 + 4 * f, uz * sp, 3 + this.sr() * 4); }   // a startled hop, not a throw: the roar is also a lure, prey must stay near
    } else if (o.c === 3) {
      if (w.kind === 0) { const sp = (4 + 9 * f) * (L >= 2 ? 1 : 0.55); G.ents.launch(e, ux * sp, 2.5 + 5 * f, uz * sp, 2 + this.sr() * 3); this.alarm(e); }
      else if (f < 0.8) this.alarm(e);   // a quake sets off every car alarm it does not flatten
      if (this.sr() < (w.kind ? 0.12 * L : 0.05 + 0.3 * f * (L - 1)) * (0.5 + f)) D.flip(e, this.gm(m), 0.12);
    }
  }
  hitBld(w, o) {
    const b = o.b; if (b.count <= 0) return; const f = clamp(1 - o.d / w.max, 0.12, 1);
    if (w.kind === 0) { this.shatter(w, b, f); if (w.L >= 2 && f > 0.35) this.rattle(w, b, f); } else { this.quake(w, b, f); if (f > 0.2) this.shatter(w, b, f * 0.9); }   // the quake front blows the windows out floor by floor (queuePop times each pane by its distance)
  }

  // roar: a weak building sheds dust and loose cells from the roofline
  rattle(w, b, f) {
    const D = this.D, fx = this.fx; if (b.ny > 6 && b.style !== 'house') return; const weak = D.weakness(b); if (this.sr() > 0.22 * w.L * f + weak * 0.35) return;
    const x = b.cx + (this.sr() - 0.5) * b.rad, z = b.cz + (this.sr() - 0.5) * b.rad, y = b.baseY + b.ny * FH;
    fx.dust(x, y, z, 4 + b.rad * 0.15, 4, 0xb4aa98); fx.burstDebris(x, y, z, 2, 3, [b.wallCol || 0xcccccc, b.roofCol || 0x666666, 0x9a968c], 3);
    if (w.L >= 3 && this.sr() < 0.5 * f) D.carve(x, y - FH * 0.6, z, x, y - FH * 0.6, z, CELL * 0.9, this.gm(w.m), 0.3, 12, 1e9, { sk: 1.2 });
  }
  // quake: ground floor bitten off at the wall nearest to the quake, weak buildings give way altogether (everything above falls via findUnsupported)
  quake(w, b, f) {
    const D = this.D, fx = this.fx, m = this.gm(w.m), L = w.L, weak = D.weakness(b), pc = clamp(weak * 1.25 + 0.05 * L - 0.12, 0, 0.8) * Math.pow(f, 0.7);
    if (this.sr() < pc) { D.cutBase(b, m, 1 + (b.ny > 8 ? 1 : 0)); return; }
    const px = clamp(w.x, b.x0, b.x1), pz = clamp(w.z, b.z0, b.z1);
    if (this.sr() < 0.55 * f * (0.6 + 0.2 * L)) D.carve(px, b.baseY + FH * 0.8, pz, px, b.baseY + FH * 0.8, pz, CELL * (1.1 + 0.35 * L), m, 0.4, 60, b.baseY + FH * (1.6 + 0.6 * L), { sk: 1.6 });
    if (f > 0.25) { const y = b.baseY + b.ny * FH; fx.dust(b.cx + (Math.random() - 0.5) * b.rad, y, b.cz + (Math.random() - 0.5) * b.rad, 3 + b.rad * 0.18, 3, 0xb4aa98); if (f > 0.5 && Math.random() < 0.5) fx.burstDebris(px, b.baseY + FH * 0.5, pz, 1.6, 3, [b.wallCol || 0xcccccc, 0x9a968c], 4); }
  }

  // ---------------- window shattering ----------------
  shatter(w, b, f) {
    if (!b.wx || w.glass >= (this.D.mobile ? 260 : 650)) return;
    const ox = w.x, oy = w.y + w.m.R * 0.8, oz = w.z, max = w.max, max2 = max * max, pr0 = clamp((0.28 + 0.2 * w.L) * (0.45 + 0.75 * f), 0, 0.95), capB = this.D.mobile ? 60 : 140, nx = b.nx, nz = b.nz;
    const i0 = Math.max(0, Math.floor((ox - max - b.x0) / CELL)), i1 = Math.min(nx, Math.floor((ox + max - b.x0) / CELL) + 1);
    const k0 = Math.max(0, Math.floor((oz - max - b.z0) / CELL)), k1 = Math.min(nz, Math.floor((oz + max - b.z0) / CELL) + 1);
    const j0 = Math.max(0, Math.floor((oy - max - b.baseY) / FH)), j1 = Math.min(b.ny - 1, Math.floor((oy + max - b.baseY) / FH)); let n = 0;
    for (let j = j0; j <= j1 && n < capB; j++) {
      const ey = b.baseY + (j + 0.5) * FH, dy = ey - oy;
      for (let k = k0; k <= Math.min(nz - 1, k1) && n < capB; k++) for (let i = i0; i <= i1; i++) {
        const idx = b.wxi(i, j, k), t = b.wx[idx], ty = t & 127; if (ty !== T_WIN && ty !== T_CURT && ty !== T_SHOP) continue;
        const own = (t & OWN_LOW) ? i - 1 : i; if (own < 0 || own >= nx) continue; const oc = b.ci(own, j, k); if (!b.cells[oc]) continue;
        const ex = b.x0 + i * CELL, ez = b.z0 + (k + 0.5) * CELL, dx = ex - ox, dz = ez - oz, d2 = dx * dx + dy * dy + dz * dz; if (d2 > max2) continue;
        const out = (t & OWN_LOW) ? 1 : -1, d = Math.sqrt(d2) || 1, face = -out * dx / d;
        if (this.sr() < pr0 * (0.35 + 0.65 * clamp(face * 1.3, 0, 1))) { n++; this.queuePop(w, b, 0, idx, oc, j, ex, ey, ez, out, 0, d); }
      }
      for (let k = k0; k <= k1 && n < capB; k++) for (let i = i0; i <= Math.min(nx - 1, i1); i++) {
        const idx = b.wzi(i, j, k), t = b.wz[idx], ty = t & 127; if (ty !== T_WIN && ty !== T_CURT && ty !== T_SHOP) continue;
        const own = (t & OWN_LOW) ? k - 1 : k; if (own < 0 || own >= nz) continue; const oc = b.ci(i, j, own); if (!b.cells[oc]) continue;
        const ex = b.x0 + (i + 0.5) * CELL, ez = b.z0 + k * CELL, dx = ex - ox, dz = ez - oz, d2 = dx * dx + dy * dy + dz * dz; if (d2 > max2) continue;
        const out = (t & OWN_LOW) ? 1 : -1, d = Math.sqrt(d2) || 1, face = -out * dz / d;
        if (this.sr() < pr0 * (0.35 + 0.65 * clamp(face * 1.3, 0, 1))) { n++; this.queuePop(w, b, 1, idx, oc, j, ex, ey, ez, 0, out, d); }
      }
    }
    w.glass += n;
  }
  queuePop(w, b, ax, idx, own, j, x, y, z, nx, nz, d) {
    const p = this.pqFree.pop() || {}; p.b = b; p.ax = ax; p.idx = idx; p.own = own; p.j = j; p.x = x; p.y = y; p.z = z; p.nx = nx; p.nz = nz; p.t = this.G.t + Math.max(0, (d - w.front) / w.v) + Math.random() * 0.05; this.pq.push(p);
  }
  popGlass() {
    const G = this.G, fx = this.fx, q = this.pq, t = G.t; let bud = this.D.mobile ? 14 : 28, snd = null;
    for (let i = q.length - 1; i >= 0 && bud > 0; i--) {
      const p = q[i]; if (p.t > t) continue; const b = p.b, arr = p.ax ? b.wz : b.wx;
      if (b.count > 0 && b.cells[p.own] && (arr[p.idx] & 127) !== 0) {
        arr[p.idx] = arr[p.idx] & OWN_LOW; b.dirtySec(p.j); fx.glassShards(p.x, p.y, p.z, 2, 0.4, p.nx * 2.5, p.nz * 2.5); this.stat.windows++; snd = p; bud--;
      }
      q[i] = q[q.length - 1]; q.pop(); p.b = null; this.pqFree.push(p);
    }
    if (snd && t - this.glassT > 0.14) { this.glassT = t; this.D.sfx('glass', snd.x, snd.z, 0.55); if (bud < (this.D.mobile ? 6 : 14)) this.D.sfx('shatter', snd.x, snd.z, 0.7, 3); }
  }

  // ---------------- car alarms ----------------
  alarm(e) {
    const G = this.G; if (this.alarms.length < 6) this.alarms.push({ e, t: 5, n: Math.random() * 0.4 });
    if (G.t - this.alarmT > 1.2 && this.nearPlayer(e.x, e.z)) { this.alarmT = G.t; this.D.sfx('alarm', e.x, e.z, 0.5); }
  }
  updateAlarms(dt) {
    const fx = this.fx;
    for (let i = this.alarms.length - 1; i >= 0; i--) { const a = this.alarms[i], e = a.e; a.t -= dt; if (a.t <= 0 || !e.alive || e.abs) { this.alarms[i] = this.alarms[this.alarms.length - 1]; this.alarms.pop(); continue; } a.n -= dt; if (a.n <= 0) { a.n = 0.45; fx.glow(e.x, e.y + e.size * 0.3, e.z, 1.7, 0.22, 0xffb030, 1.7); } }
  }

  // ------------------------------------------------------------------
  // Surge Dash: a swept capsule plows everything lower than ~0.9 R; bigger things are shoved, vehicles flipped
  // ------------------------------------------------------------------
  dash(m, dt) {
    let st = m._dsh; if (!st) st = m._dsh = { x: m.x, z: m.z, on: false, run: 0, sx: 0 };
    if (!(m.dashT > 0)) { if (st.on && st.run > m.R && this.nearPlayer(m.x, m.z) && !this.wet(m)) { const gy = this.D.gy(m.x, m.z); this.fx.roll(m.x, gy, m.z, m.R * 1.3 + 1, 8, 0xc2b8a6, 0.4, 1.0, 0.4); } st.on = false; return; }   // the skid at the end of a dash
    if (!st.on) { st.on = true; st.x = m.x; st.z = m.z; st.run = 0; st.sx = 0; if (!this.wet(m)) this.fx.shock(m.x, this.D.gy(m.x, m.z) + 0.3, m.z, m.R * 2.4 + 5, 0.45, 0xffe0b0, 0.4, 0.13); }
    const G = this.G, D = this.D, fx = this.fx, R = m.R, L = m.lvl.dash || 1, dx = m.x - st.x, dz = m.z - st.z, len = Math.sqrt(dx * dx + dz * dz); if (len < 0.04) return;
    if (len > 4 * R + 40) { st.x = m.x; st.z = m.z; return; }   // teleported / rebased (tier change) since the last frame: no giant capsule
    const ux = dx / len, uz = dz / len, rc = (0.5 + 0.07 * L) * R + 1.2, y = m.y + 0.45 * R, ax = st.x, az = st.z, wet = this.wet(m);   /* through the sea: no dust, sparks, clods or furrow (js/water_fx.js throws the spray) */
    st.x = m.x; st.z = m.z; st.run += len; st.sx += len;
    const n = D.carve(ax - ux * 0.5, y, az - uz * 0.5, m.x + ux * 0.5, y, m.z + uz * 0.5, rc, m, 0.45, 150, m.y + 0.9 * R + 0.2, this.opt(this._oD, clamp(R / 5, 1, 8), 0, uz * 0.6, -ux * 0.6));
    if (n) {
      this.stat.plowed += n; const hx = m.x + ux * rc, hz = m.z + uz * rc; if (!wet) { fx.sparks(hx, m.y + 0.5, hz, Math.min(3, R * 0.2), 4, 0xffc890); fx.dust(hx, m.y + 0.6, hz, Math.min(R * 0.9 + 2, 18), 2, 0xc2b8a6, 0.55); }
      if (n >= 6 && !wet && G.t - (st.pt || -9) > 0.25 && this.nearPlayer(m.x, m.z)) {   // punching through a wall: glass and masonry burst out ahead, a ring marks the breach
        st.pt = G.t; fx.glassShards(hx, y, hz, 5, 0.6, ux * 6, uz * 6); fx.chips(hx, y, hz, Math.min(R * 0.35 + 0.5, 4), 6, 0x9a968c, ux, uz, 8 + R * 0.5); fx.shock(hx, y, hz, rc * 2.2, 0.4, 0xffe8c8, 0.4, 0.12); fx.haze(hx, y, hz, clamp(rc * 1.4, 3, 16), 1); D.sfx('debris', hx, hz, 0.6, R);
      }
    }
    // scatter the things that are too big (or too lively) to be eaten on the way
    const t = G.t, maxS = m.maxSize, qr = rc + len * 0.5 + 5; let bud = 24;
    G.ents.query((ax + m.x) * 0.5, (az + m.z) * 0.5, qr, (e) => {
      if (bud <= 0 || !e.alive || e.abs || e.indoor || e.furn || t - (e._ds || -9) < 0.9) return;
      const k = e.k, veh = k.cat === 'vehicle' && (e.ai === 'car' || e.parked), life = k.cat === 'life' && (e.ai === 'walker' || e.ai === 'animal'); if (!veh && !life) return;
      if (veh && e.size <= maxS * 0.55) return; if (e.size > maxS * 4) return;
      const rx = e.x - ax, rz = e.z - az, tt = clamp(rx * ux + rz * uz, 0, len), px = ax + ux * tt, pz = az + uz * tt, ddx = e.x - px, ddz = e.z - pz, dd = Math.sqrt(ddx * ddx + ddz * ddz); if (dd > rc + e.r * 0.5 + 0.5) return;
      bud--; e._ds = t; const side = dd > 0.05 ? 1 / dd : 0, sx = side ? ddx * side : -uz, sz = side ? ddz * side : ux, sp = veh ? 9 + 0.6 * R : 5 + 0.3 * R;
      G.ents.launch(e, sx * sp + ux * 4, (veh ? 5 : 3) + R * 0.12, sz * sp + uz * 4, 3 + this.sr() * 4); if (veh) this.bat(e, m);
      if (veh && this.sr() < 0.4 + 0.3 * (L - 1)) D.flip(e, m, 0.18);
      if (e.size > 2 && !wet) { fx.dust(e.x, e.y + 0.5, e.z, Math.min(e.size, 6), 3); fx.sparks(e.x, e.y + 0.6, e.z, 1.4, 5); }
    });
    // heavy dust + debris trail and scrape marks on the ground
    if (!wet && this.nearPlayer(m.x, m.z)) {
      const bx = m.x - ux * R * 0.9, bz = m.z - uz * R * 0.9; fx.dust(bx + uz * R * 0.5, m.y + 0.3, bz - ux * R * 0.5, R * 0.55, 1, 0xc8c0b0); fx.dust(bx - uz * R * 0.5, m.y + 0.3, bz + ux * R * 0.5, R * 0.55, 1, 0xc8c0b0);
      if (Math.random() < 0.5) fx.addDebris(bx, m.y + 0.4, bz, 0.3 + R * 0.05, 0x8a867c, { vx: -ux * 4 + rr(-3, 3), vy: 3 + Math.random() * 4, vz: -uz * 4 + rr(-3, 3), life: 2.5 });
      if (Math.random() < 0.6) { const s = Math.random() < 0.5 ? 1 : -1; fx.chips(bx + uz * R * 0.6 * s, m.y + 0.2, bz - ux * R * 0.6 * s, Math.min(R * 0.3 + 0.4, 3), 1, 0x6e6a60, uz * s * 0.8 - ux * 0.3, -ux * s * 0.8 - uz * 0.3, 4 + R * 0.3); }   // clods thrown off both flanks
      if (st.sx > 0.9 * R + 2) {   // the furrow: a ploughed trench with ridges, laid end to end along the run (stays for minutes)
        st.sx = 0; const yaw = Math.atan2(-uz, ux), fx0 = m.x - ux * R * 0.3, fz0 = m.z - uz * R * 0.3;
        if (!this.space) fx.decal(DECAL.furrow, fx0, fz0, R * 2.6 + 3.5, this._gf, yaw, 0.85, 170, 1, 0, 0.25, 0.5); fx.decal(DECAL.scrape, fx0, fz0, R * 1.8 + 3, this._gf, yaw, 0.4, 80); this.stat.marks++;
      }
    }
    if (m.whirlT > 0) this.devil(m);
  }

  // dash + whirl: a short-lived dust devil is left behind and sucks small things up
  /** over deep water (swimming, lunging, or the bed well under the sea): no dust; js/water_fx.js throws the spray instead */
  wet(m) { return !!(m.swim && (m.swim.on || m.swim.lunging)) || this.D.gy(m.x, m.z) < SEA - 0.3 * m.R; }
  devil(m) {
    if (this.wet(m)) return; const D = this.D, cap = D.mobile ? 2 : 4; if (this.devils.length >= cap || this.G.t - (m._dvT ?? -9) < 0.5) return; m._dvT = this.G.t;
    this.devils.push({ x: m.x, z: m.z, R: Math.max(2, m.R * 0.7), t: 0, life: 3.2, a: Math.random() * TAU, q: 0, m }); this.stat.devils++;
  }
  updateDevils(dt) {
    const G = this.G, fx = this.fx, D = this.D;
    for (let i = this.devils.length - 1; i >= 0; i--) {
      const d = this.devils[i]; d.t += dt; d.a += dt * 7; if (d.t > d.life) { this.devils[i] = this.devils[this.devils.length - 1]; this.devils.pop(); continue; }
      const u = d.t / d.life, fade = u > 0.7 ? (1 - u) / 0.3 : 1, H = d.R * 3.2, gy = D.gy(d.x, d.z);
      if (this.nearPlayer(d.x, d.z)) { const n = fx.nn(3); for (let q = 0; q < n; q++) { const h = Math.random(), a = d.a + q * 2.1 + h * 5, r = d.R * (0.25 + 0.75 * h) * fade; fx.dust(d.x + Math.cos(a) * r, gy + h * H, d.z + Math.sin(a) * r, d.R * (0.5 + 0.4 * h), 1, 0xc8c0b0, 0.4); if ((q & 1) === 0) fx.streak(d.x + Math.cos(a) * r, gy + h * H, d.z + Math.sin(a) * r, -Math.sin(a) * d.R * 4, 2, Math.cos(a) * d.R * 4, 0.5 + d.R * 0.1, 0.3); } }
      d.q -= dt; if (d.q <= 0) {
        d.q = 0.2; const maxS = d.m && d.m.maxSize ? d.m.maxSize * 3 : 12;
        G.ents.query(d.x, d.z, d.R * 1.6, (e) => { if (!e.alive || e.abs || e.indoor || e.furn || e.size > maxS || e.k.ai === 'jet' || e.k.ai === 'heli') return; if (e.k.cat !== 'life' && e.k.cat !== 'vehicle') return; G.ents.launch(e, -(e.z - d.z) * 0.8, 8 + d.R * 0.5, (e.x - d.x) * 0.8, 6); });
      }
    }
  }

  // ------------------------------------------------------------------
  // Tail Whirl: the tail sweeps a disc (called every frame while spinning); L>=2 hurls debris that wrecks what it lands on
  // ------------------------------------------------------------------
  whirl(m, L, dt) {
    const G = this.G, D = this.D, fx = this.fx, R = m.R, rad = (2.7 + 0.25 * (L - 1)) * R + 2, rw = rad * 0.8, a1 = m.spinOff + Math.PI, a0 = a1 - TAU * 2.4 * dt;
    const x0 = m.x + Math.sin(a0) * rw, z0 = m.z + Math.cos(a0) * rw, x1 = m.x + Math.sin(a1) * rw, z1 = m.z + Math.cos(a1) * rw, y = m.y + 0.55 * R, tx = Math.cos(a1), tz = -Math.sin(a1);
    const n = D.carve(x0, y, z0, x1, y, z1, 0.55 * R + 1.4, m, 0.5, 220, m.y + (0.9 + 0.18 * L) * R, this.opt(this._oW, clamp(R / 5, 1, 8), 0, tx * 0.8, tz * 0.8)); this.stat.whirl += n;
    if (!this.nearPlayer(m.x, m.z)) return;
    // the blade made visible: a bright arc that trails the tail tip; where it bites, chips fly along the cut; the tip rakes gouges into the ground
    fx.marks.slash(m, m.x, y, m.z, rad, a1, m.pal ? m.pal.glowHex : 0xffffff, 1);
    if (n) { fx.chips(x1, y, z1, Math.min(R * 0.3 + 0.4, 3.5), 2, 0x9a968c, tx, tz, 8 + R * 0.6); fx.sparks(x1, y, z1, Math.min(2.5, R * 0.2 + 0.6), 3, 0xffd8a0); }
    m._whS = (m._whS || 0) - dt; if (m._whS <= 0) { const g1 = D.gy(x1, z1); if (!this.space && Math.abs(g1 - m.y) < R * 0.6 + 1) { m._whS = 0.085; fx.decal(DECAL.slash, x1, z1, clamp(R * 1.6 + 2.4, 3, 46), this._gf, Math.atan2(-tz, tx), 0.95, 150, 1, 0, 0.25, 0.6); this.stat.marks++; } }
    m._whB = (m._whB || 0) - dt; if (m._whB <= 0) { m._whB = 0.12; this._wm = m; this._wr = rad; G.ents.query(m.x, m.z, rad * 1.6, this._qWh); }   // batted vehicles are followed (they smash into facades); loose poles in reach are sheared
    const ns = fx.nn(3 + 2 * L);   // wind streaks follow the tail
    for (let i = 0; i < ns; i++) { const a = a1 + rr(-0.9, 0.1), r = rad * rr(0.35, 1), px = m.x + Math.sin(a) * r, pz = m.z + Math.cos(a) * r, sp = TAU * 2.4 * r * 0.6; fx.streak(px, m.y + rr(0.15, 1.4) * R, pz, Math.cos(a) * sp, 0, -Math.sin(a) * sp, 0.9 + R * 0.12, 0.34); }
    fx.dust(x1, D.gy(x1, z1) + 0.4, z1, Math.min(R * 0.7 + 1, 14), 1, 0xb8ae9c, 0.5);   // dust kicked up at the tail tip
    if (G.t - (m._whR ?? -9) > 0.22) { m._whR = G.t; fx.shock(m.x, D.gy(m.x, m.z) + 0.3 + R * 0.4, m.z, rad, 0.45, 0xffffff, 0.18, 0.1); }
    m._whD = (m._whD || 0) - dt; if (L >= 2 && m._whD <= 0 && fx.dn < fx.dcap * fx.k * 0.8) {   // debris hurled from the swept cells
      m._whD = 0.15; const nd = L - 1, imp = 1.5 + 0.1 * R;
      for (let i = 0; i < nd; i++) { const a = a1 - 0.3 + this.sr() * 0.5, sp = 17 + R * 0.9 + this.sr() * 6; fx.addDebris(m.x + Math.sin(a) * rw, m.y + 0.6 * R, m.z + Math.cos(a) * rw, 0.55 + R * 0.06, 0x8a867c, { vx: (Math.sin(a) * 0.55 + tx * 0.8) * sp, vy: 7 + R * 0.35 + this.sr() * 4, vz: (Math.cos(a) * 0.55 + tz * 0.8) * sp, life: 6, imp, by: this.gm(m) }); this.stat.thrown++; }
    }
    if (m.dashT > 0) this.devil(m);
  }

  whirlQuery(e) {
    if (!e.alive || e.abs || e.indoor || e.furn) return; const m = this._wm;
    if (e.phys) { if (e.k.cat === 'vehicle' && (e.ai === 'car' || e.parked)) this.bat(e, m); return; }
    if (e.fallen || !this.D.TOPPLE[e.k._dk] || e.y > m.y + 1.2 * m.R) return; const dx = e.x - m.x, dz = e.z - m.z, d = Math.hypot(dx, dz) || 1; if (d > this._wr || d < 0.5 * m.R) return;
    this.D.topple(e, dz / d, -dx / d, 0);   // sheared off in the direction the tail travels
  }

  // ------------------------------------------------------------------
  // Atomic Breath: a beam of limited penetration burns through walls (called once per beam tick). Returns the number of cells burnt
  // ------------------------------------------------------------------
  breath(m, o, dir, len, w, L) {
    const D = this.D, fx = this.fx, R = m.R, rb = Math.max(1.6, w * 0.9) * (1 + 0.1 * (L - 1)), step = Math.max(2.4, rb * 1.25), burn = L >= 3 ? 0.55 : 1;   // L3 pierces: the beam loses less strength per cell
    let pen = (36 + 9 * R) * (L >= 3 ? 2.2 : L === 2 ? 1.5 : 1), total = 0, lx = 0, lz = 0, any = false, t = w;
    for (; t < len && pen > 0; t += step) {
      const px = o.x + dir.x * t, py = o.y + dir.y * t, pz = o.z + dir.z * t; if (py < m.y - 2) break;
      const n = D.carve(px, py, pz, px + dir.x * step, py + dir.y * step, pz + dir.z * step, rb, m, 0.3, Math.ceil(pen), 1e9, this.opt(this._oB, clamp(rb / 2, 1, 6), 0.9, dir.x * 0.9, dir.z * 0.9));
      if (n) { pen -= n * burn; total += n; lx = px; lz = pz; any = true; }
    }
    if (any && this.G.t - (m._bdT ?? -9) > 0.35 && this.nearPlayer(lx, lz)) { m._bdT = this.G.t; fx.decal(DECAL.scorch, lx, lz, rb * 3.2, this._gf, Math.random() * TAU, 0.75, 110); }
    if (!this.space && this.nearPlayer(m.x, m.z)) this.groundBurn(m, o, dir, Math.min(t, len), len, rb, step);
    return total;
  }
  // where the beam grazes the ground it leaves a molten cut that cools to char: one long decal per beam tick, laid along the beam and widened to bridge the sweep
  // since the last one (a slow sweep draws a line, a fast one a fan). Over water it boils the sea instead (FX.steam: the water layer may call that too).
  groundBurn(m, o, dir, tEnd, len, rb, step) {
    const G = this.G, D = this.D, fx = this.fx, city = G.city && G.city.solidAt ? G.city : null, now = G.t; let t0 = -1, t1 = -1, w0 = -1, w1 = -1;
    for (let t = rb; t <= tEnd; t += step) {
      const px = o.x + dir.x * t, py = o.y + dir.y * t, pz = o.z + dir.z * t, g = D.gy(px, pz), rc = rb * (0.75 + 0.85 * t / len);
      if (g < SEA - 0.02) { if (py - rc <= SEA + 0.2) { if (w0 < 0) w0 = t; w1 = t; } continue; }
      if (py - rc > g + 0.2) continue; if (py + rc < g) break;   // not down yet / the ground has risen above the beam
      if (city && city.solidAt(px, g + 0.9, pz)) { if (t0 >= 0) break; continue; }   // inside a building: its floor is not the street
      if (t0 < 0) t0 = t; t1 = t;
    }
    const st = m._bg || (m._bg = { x: 0, z: 0, t: -9, sz: -9 });
    if (t0 >= 0) {
      const tm = (t0 + t1) * 0.5, L = t1 - t0 + step, cx = o.x + dir.x * tm, cz = o.z + dir.z * tm, mv = Math.hypot(cx - st.x, cz - st.z), wid = rb * 1.5;
      if (mv > wid * 0.3 || now - st.t > 0.7) {
        const width = Math.min(wid + (now - st.t < 0.3 ? mv : 0), wid * 3.2), size = Math.max(L, width) * 1.12;
        fx.decal(DECAL.molten, cx, cz, size, this._gf, Math.atan2(-dir.z, dir.x), 0.92, 210, 1, 1.25, D.mobile ? 0.3 : 0.2, clamp(width / size, 0.12, 1)); st.x = cx; st.z = cz; st.t = now; this.stat.marks++;
        if (Math.hypot(cx - (st.sx ?? 1e9), cz - (st.sz2 ?? 1e9)) > wid * 1.6) { st.sx = cx; st.sz2 = cz; const s2 = Math.max(L, wid * 3) * 1.05; fx.decal(DECAL.scorch, cx, cz, s2, this._gf, Math.atan2(-dir.z, dir.x), 0.5, 190, 1, 0, 0.25, clamp(wid * 3.4 / s2, 0.2, 1)); }   // soot bed under the seams: a swept burn reads as one scorched swath
      }
      const tr = t0 + Math.random() * (t1 - t0 + step * 0.5), ex = o.x + dir.x * tr, ez = o.z + dir.z * tr, ey = D.gy(ex, ez);   // the live contact: sparks, cinders, smoke
      fx.embers(ex, ey + 0.2, ez, rb * 0.8, 2); fx.sparks(ex, ey + 0.3, ez, Math.min(2.5, rb * 0.4), 3, 0xffb060); if (Math.random() < 0.5) fx.smoke(ex, ey + 0.4, ez, rb * 0.7, 1, 0x4a4642);
      if (now - st.sz > 1.1) { st.sz = now; D.sfx('sizzle', ex, ez, 0.5, m.R); }
    }
    if (w0 >= 0) {
      const tr = w0 + Math.random() * (w1 - w0 + step * 0.5), ex = o.x + dir.x * tr, ez = o.z + dir.z * tr; if (G.waterfx && G.waterfx.steam) G.waterfx.steam(ex, ez, rb * 1.3); else { fx.steam(ex, SEA + 0.1, ez, rb * 1.3, 3); if (Math.random() < 0.4) fx.spray(ex, SEA + 0.1, ez, Math.min(rb * 0.6, 3), 3, 0.6); }   // the water layer's own steam when it is there
      if (now - st.sz > 0.9) { st.sz = now; D.sfx('sizzle', ex, ez, 0.7, m.R); }
    }
  }

  // ------------------------------------------------------------------
  // Verdant Skin: sprouts at every stride and around a healing body, scorch repaired, small fires smothered
  // ------------------------------------------------------------------
  regen(m, dt) {
    const L = m.lvl.regen; if (!L) return; const R = m.R, G = this.G, D = this.D, fx = this.fx;
    m._rgT = (m._rgT || 0) - dt; if (m._rgT > 0) return; m._rgT = 0.35; if (!this.nearPlayer(m.x, m.z)) return;
    if ((m._rgC = (m._rgC || 0) + 1) % 3 === 0) {   // every ~1 s
      const rad = R * (1.1 + 0.35 * L) + 3; D.cleanChar(m.x, m.y + R * 0.8, m.z, rad, 70 * L); if (L >= 2) D.extinguish(m.x, m.z, rad * (L >= 3 ? 1.2 : 0.8));
    }
  }
  sprouts(m, x, z, n) {
    const env = this.fx.env, R = m.R, L = m.lvl.regen || 1, D = this.D, sz = clamp(0.5 + R * 0.07, 0.5, 3.2);
    for (let i = 0; i < n * L; i++) { const px = x + rr(-1, 1) * R * 0.5, pz = z + rr(-1, 1) * R * 0.5; env.sprout(px, D.gy(px, pz), pz, sz * rr(0.7, 1.3), rr(0.16, 0.34), rr(0.55, 0.82), rr(0.16, 0.3), 55 + Math.random() * 30); this.stat.sprouts++; }
  }

  // ------------------------------------------------------------------
  // footfall of a big monster: shock ring, dust, ground cracks, lamp posts knocked over, sprouts
  // ------------------------------------------------------------------
  // walking past a building: now and then the arm on that side lashes out and rips a hole in the wall
  swipe(m, dt) {
    if (m.R < 3 || this.space) return; const st = m._sw || (m._sw = { t: 1 + Math.random() * 2, hit: 0, side: 1 });
    if (st.hit > 0) { st.hit -= dt; if (st.hit <= 0) this.swipeHit(m, st); return; }
    st.t -= dt; if (st.t > 0) return; st.t = 0.3;
    const G = this.G, R = m.R; if (m.stun > 0 || m.downed > 0 || m.air || m.breathOn || m.dashT > 0 || m.whirlT > 0 || m.intro > 0 || !G.city || !G.city.nearBuildings || Math.hypot(m.vx, m.vz) < 0.2 * m.speed()) return;
    const c = Math.cos(m.yaw), s = Math.sin(m.yaw), list = G.city.nearBuildings(m.x, m.z, 2.4 * R + 8, this._swL || (this._swL = []));
    for (const b of list) {
      if (!(b.count > 0)) continue; const top = b.baseY + b.ny * FH; if (top < m.y + 0.6 * R) continue;
      const qx = clamp(m.x, b.x0, b.x0 + b.nx * CELL), qz = clamp(m.z, b.z0, b.z0 + b.nz * CELL), dx = qx - m.x, dz = qz - m.z, d = Math.hypot(dx, dz), lat = dx * c - dz * s, fwd = dx * s + dz * c;   /* nearest point of the footprint; lat > 0 = on the monster's left */
      if (d > 1.9 * R || d < 0.25 * R || Math.abs(lat) < Math.abs(fwd) * 0.8) continue;
      st.side = lat > 0 ? 1 : -1; st.hit = 0.16; st.t = 1.4 + Math.random() * 2.2; st.ux = dx / d; st.uz = dz / d; st.d = d; st.y = Math.min(m.y + 1.15 * R, top - FH * 0.5); m.swipeT = 0.5; m.swipeSide = st.side; return;
    }
  }
  swipeHit(m, st) {
    const D = this.D, fx = this.fx, R = m.R, ux = st.ux, uz = st.uz, y = st.y, ax = m.x + ux * 0.5 * R, az = m.z + uz * 0.5 * R, bx = m.x + ux * (st.d + 0.6 * R), bz = m.z + uz * (st.d + 0.6 * R);
    const n = D.carve(ax, y, az, bx, y, bz, 0.42 * R + 0.5, m, 0.3, 70, m.y + 2 * R, this.opt(this._oD, clamp(R / 5, 1, 8), 0, ux, uz));
    if (!n || !this.nearPlayer(m.x, m.z)) return; this.stat.plowed += n;
    fx.dust(bx, y, bz, Math.min(R * 0.8 + 1.5, 14), 3, 0xc2b8a6, 0.55); fx.chips(bx, y, bz, Math.min(R * 0.3 + 0.5, 4), 7, 0x9a968c, -ux, -uz, 6 + R * 0.4); fx.glassShards(bx, y, bz, 4, 0.5, -ux * 4, -uz * 4);
    D.sfx('debris', bx, bz, 0.55, R); if (m.isPlayer) fx.addShake(0.14);
  }
  footstep(m, px, pz) {
    const G = this.G, D = this.D, fx = this.fx, R = m.R, U = UNIT.u, M = R / U;   // M, U: thresholds and fixed lengths in city metres (the unit of length changes from world to world)
    if (M >= 2.5 && !D.mobile && !this.space && G.t - (m._fpT ?? -9) > 0.4 && this.nearPlayer(px, pz) && Math.abs(D.gy(px, pz) - m.y) < 0.6 * U) { m._fpT = G.t; fx.decal(DECAL.foot, px, pz, R * 0.95, this._gf, Math.atan2(-Math.cos(m.yaw), Math.sin(m.yaw)), 0.42, 45); }   // a footprint pressed into the street
    if (M >= 4 && !this.space && G.t - (m._dvT ?? -9) > 0.3 && this.nearPlayer(px, pz) && Math.abs(D.gy(px, pz) - m.y) < 0.6 * U) {   // the ground gives way under the weight: a short-lived divot with rubble thrown up around it
      m._dvT = G.t; fx.decal(DECAL.crater, px, pz, R * 0.85, this._gf, Math.random() * TAU, 0.7, D.mobile ? 8 : 14); fx.chips(px, m.y + 0.15 * U, pz, Math.min(M * 0.22 + 0.3, 3.5) * U, D.mobile ? 3 : 7, 0x6e675c, 0, 0, (3 + M * 0.45) * U);
    }
    if (M < 6 || !this.nearPlayer(px, pz)) return;
    if (G.t - (m._fsT ?? -9) > 0.22) { m._fsT = G.t; fx.shock(px, m.y + 0.2 * U, pz, clamp(M * 0.8 + 2, 5, Math.max(30, 0.25 * M)) * U, 0.5, 0xcfc6b4, 0.2, 0.14); }
    fx.dust(px, m.y + 0.15 * U, pz, Math.min(M * 0.7, Math.max(16, 0.13 * M)) * U, 1 + (fx.sc(M) * 0.5 | 0), 0xa89e8c, 0.6);
    if (M >= 10) D.cracks(px, pz, R * 0.7, 1, 0.55);
    D.stride(m, px, pz);
  }
}
