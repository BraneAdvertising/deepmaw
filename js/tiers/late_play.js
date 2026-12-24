// WHAT HAPPENS IN THE STAGES AFTER THE CITY: threats that answer the monster, hazards that move, and one small goal at a time. Called from each stage's tierTick.
//   stage 1 isles        carrier groups on patrol (kinds t1_destroyer / t1_carrier, DRIFT.hostile): they fire while they live, so eat them
//   stage 2, 3 seas      towns within reach launch ballistic missiles in volleys: arcs with a trail, a red ring where each comes down. Walk out of the ring, roar the volley out of the sky, or
//                        eat the town that fires. Cyclones cross the sea: they push a monster that is smaller than they are, and are food for a bigger one
//   stage 4 solar system solar storms: a front of plasma runs out from the Sun. Stand in the shade of a planet, or roar as it arrives
//   stage 5 cosmos       a giant star goes supernova: the same front from another place
//   everywhere           a chain of three goals per stage (a line next to the stage's name), paid with a little mass and health
// No story chapter gets the goals (it has its own); online nothing of this runs (both PCs would have to agree on it). No allocation in the steady state, nothing compiled in play.
import { KINDS } from './kit.js';
import { BEND } from '../bend.js';
import { clamp, smoothstep, TAU } from '../util.js';
import { PACE } from '../monster.js';
import { seaBlast } from '../nuke_sea.js';

export const LATE = { every: [24, 36], flight: 7.5, hp: 0.018, frontEvery: [55, 75], frontV: 46, frontHp: 0.035, reward: 0.04, stormBack: 35 };   /* seconds between volleys, flight time, health per missile, seconds between fronts, their speed (units/s), mass share per goal */
const is = (...k) => (e) => k.includes(e.kk);
const GOALS = {
  1: [{ t: 'Sink the carrier groups', n: 6, f: (e) => e.k.cat === 'military', d: 'FLEET SUNK' }, { t: 'Tear out whole islands', n: 5, f: is('t1_isle'), d: 'THE MAP HAS HOLES' }, { t: 'Raise your head above the clouds', R: (w) => (1500 * w.unit * 1.15) / 2.3, d: 'ABOVE THE WEATHER' }],
  2: [{ t: 'Black out the towns', n: 6, f: is('t2_city'), d: 'LIGHTS OUT' }, { t: 'Swallow a cyclone', n: 1, f: is('t2_cyclone'), d: 'STORM EATER' }, { t: 'Stand taller than the sky', R: (w) => (50000 * w.unit) / 2.3, d: 'NO AIR UP HERE' }],
  3: [{ t: 'Black out the great cities', n: 8, f: is('t3_metro', 't3_city'), d: 'A DARK CONTINENT' }, { t: 'Swallow cyclones', n: 2, f: is('t3_cyclone'), d: 'THE WEATHER IS YOURS' }, { t: 'Swallow whole lands', n: 3, f: (e) => e.kk === 't3_isle' && e.size > 8, d: 'CONTINENTS ARE CRUMBS' }],
  4: [{ t: 'Collect moons', n: 6, f: is('t4_moon', 't4_icemoon', 't4_moonlet', 't4_dwarf'), d: 'MOONSTRUCK' }, { t: 'Eat planets', n: 4, f: (e) => /^t4_(mercury|venus|earth|mars|jupiter|saturn|uranus|neptune)$/.test(e.kk), d: 'ORBITS CLEARED' }, { t: 'Swallow the Sun', n: 1, f: is('t4_sun'), d: 'LIGHTS OUT' }],
  5: [{ t: 'Drink nebulae', n: 10, f: is('t5_nebula', 't5_nursery', 't5_remnant', 't5_planetary'), d: 'COLOUR FADES' }, { t: 'Eat black holes', n: 4, f: is('t5_blackhole', 't5_quasar'), d: 'DARKER THAN DARK' }, { t: 'Swallow galaxies', n: 5, f: is('t5_spiral', 't5_barred', 't5_elliptical', 't5_dwarfgal'), d: 'THE SKY IS EMPTY' }],
};
const keyOf = new Map(); const keyName = (k) => { let s = keyOf.get(k); if (s === undefined) { s = ''; for (const n in KINDS) if (KINDS[n] === k) { s = KINDS[n].mirrorOf || n; break; } keyOf.set(k, s); } return s; };
const _p = { x: 0, y: 0, z: 0 }, _e = { k: null, kk: '', size: 0 }, rnd = (a, b) => a + (b - a) * Math.random();

class Director {
  constructor(g, w, tier) {
    this.g = g; this.w = w; this.tier = tier; this.i = 0; this.n = 0; this.t = 0; this.next = rnd(9, 14); this.M = Array.from({ length: 6 }, () => ({ on: false, t: 0, T: 1, x: 0, y: 0, z: 0, tx: 0, tz: 0, px: 0, pz: 0, tr: 0, tel: 0, src: null })); this.queue = 0; this.qt = 0; this.src = []; this.srcT = 0;
    this.front = null; this.down = new Map(); this.roar = 0; this.stormT = 0; this.tnT = 0; this.fires = []; this.flT = 0; this.text = ''; this.stat = { volleys: 0, hits: 0, shot: 0, fronts: 0, shaded: 0, goals: 0, storms: 0 };
  }
  get goal() { const L = GOALS[this.tier]; return !L || this.g.cfg.story ? null : L[this.i] || null; }
  /** Game.onEat for the hero */
  eat(e) { const G = this.goal; if (!G || !G.f) return; _e.k = e.k; _e.kk = keyName(e.k); _e.size = e.size; if (!G.f(_e)) return; this.n++; if (this.n >= G.n) this.done(G); else this.line(true); }
  done(G) {
    const g = this.g, P = g.player, F = g.hud && g.hud.feel; this.i++; this.n = 0; this.stat.goals++; P.massTarget += LATE.reward * P.massTarget; P.hp = Math.min(1, P.hp + 0.25); if (F && F.showBanner) F.showBanner(G.d, this.goal ? 'next: ' + this.goal.t.toLowerCase() : 'this world has nothing left to teach you', 'evolve', 3.2); g.audio.play('unlock', null, null, 0.8);
    g.fx.ring(P.x, P.y + 0.3 * P.R, P.z, 7 * P.R, 0xffe0a0, 1.4); if (this.w.deck) this.w.deck.shock(P.x, P.z, 20 * P.R, 1); this.line(true);
  }
  /** the goal's line beside the stage name (tierui.js row; on phones only the toasts speak) */
  line(force) {
    const G = this.goal, s = !G ? '' : '\u25c6 ' + G.t + (G.f && G.n > 1 ? ' ' + this.n + '/' + G.n : ''); if (s === this.text && !force) return; this.text = s; let el = document.getElementById('lt-goal'); const row = document.getElementById('t-row');
    if (!el && row) { el = document.createElement('div'); el.id = 'lt-goal'; const st = document.createElement('style'); st.textContent = '#lt-goal{font-size:12px;letter-spacing:.05em;color:#ffe2a8;text-shadow:0 1px 3px #000}#lt-goal:empty{display:none}body.touch #lt-goal{display:none}'; document.head.appendChild(st); row.appendChild(el); } if (el && el.textContent !== s) el.textContent = s;
  }
  tick(dt) {
    const g = this.g, P = g.player; if (!P || !P.alive || dt <= 0) return; this.t += dt; const G = this.goal, cut = g.cine && g.cine.active;
    if (this.t > 4) { this.line(false); if (!this.said && G) { this.said = true; g.hud.toast(G.t.toUpperCase(), G.f && G.n > 1 ? `0 of ${G.n}` : '', 'tier'); } }
    if (G && G.R && P.R >= G.R(this.w)) this.done(G);
    this.bodies(); this.ground(dt); if (cut) return;
    if (this.tier === 2 || this.tier === 3) { this.volleys(dt); this.storms(dt); } else if (this.tier > 3) this.fronts(dt);
  }
  /** a body that goes down, lands or roars is felt in the air round it */
  bodies() {
    const g = this.g, D = this.w.deck; for (let i = 0; i < g.monsters.length; i++) {
      const m = g.monsters[i]; if (!m.alive || m.leftBehind) continue; let s = this.down.get(m); if (!s) this.down.set(m, (s = { n: m.downN || 0, r: false, a: false }));
      const n = m.downN || 0, r = m.roarT > 0, a = !!m.air; if (n > s.n) { this.crash(m); if (D) D.shock(m.x, m.z, 22 * m.R, 1); else g.fx.ring(m.x, m.y + 0.2 * m.R, m.z, 7 * m.R, 0xffd0a0, 1.6); } else if (r && !s.r) { if (D) D.shock(m.x, m.z, 14 * m.R, 0.8); } else if (!a && s.a && D) D.shock(m.x, m.z, 9 * m.R, 0.6); s.n = n; s.r = r; s.a = a;
    }
  }
  /** what the land remembers: footprints, towns set on fire by a monster that stands among them, burnt ground where a town was */
  ground(dt) {
    const g = this.g, w = this.w, S = w.mats && w.mats.scars; if (!S || this.tier > 3) return; if (S.lv !== this.tier) { if (S.lv) S.scale(1.4 / 30); S.lv = this.tier; } S.tick(dt); S.amt.value = this.tier === 1 ? smoothstep(1.45, 3, g.player.R) : 1;   /* the land the city hands over looks as it did there, its face comes with the height */
    for (const m of g.monsters) { if (!m.alive || m.leftBehind) continue; let s = this.down.get(m); if (!s || s.f === m.stepPh) continue; const first = s.f === undefined; s.f = m.stepPh; if (first || m.air || m.inWater || (m.swim && m.swim.on)) continue; const k = m.stepPh & 1 ? 0.4 : -0.4, c = Math.cos(m.yaw), q = Math.sin(m.yaw); S.foot(m.x + (c * k + q * 0.2) * m.R, m.z + (-q * k + c * 0.2) * m.R, 0.36 * m.R); }
    if (w.towns && (this.tnT -= dt) <= 0) { this.tnT = 0.3; for (const t of w.towns) { if (t.hot || (t.land && t.land.dead)) continue; let near = t.dead; if (!near) for (const m of g.monsters) if (m.alive && !m.leftBehind && Math.hypot(m.x - t.wx, m.z - t.wz) < 0.8 * t.rad + 1.6 * m.R) near = true; if (!near) continue; t.hot = true; S.burn(t.wx, t.wz, t.rad * 2.4); if (this.fires.length < 5) this.fires.push({ t, T: 28 }); } }
    for (let i = this.fires.length - 1; i >= 0; i--) { const f = this.fires[i], t = f.t; f.T -= dt; if (f.T <= 0 || (t.land && t.land.dead)) { this.fires.splice(i, 1); continue; } if (Math.random() > dt * 5) continue; const a = Math.random() * TAU, r = t.rad * Math.sqrt(Math.random()) * 0.9, x = t.wx + Math.cos(a) * r, z = t.wz + Math.sin(a) * r; this.at(x, 0.12 * t.rad, z); if (Math.random() < 0.5) g.fx.fire(_a[0], _a[1], _a[2], t.rad * 0.35, 2); g.fx.smoke(_a[0], _a[1] + 0.2 * t.rad, _a[2], t.rad * 0.6, 1, 0x2c2826); }
  }
  /** a monster goes down: the sea takes the blow as a wave that runs over the islands; out in space the nearest moon is torn from its orbit */
  crash(m) {
    if (this.tier <= 3) { if (m.inWater || this.w.heightAt(m.x, m.z) < 0) seaBlast(this.w, m.x, m.z, 1.5 * m.R); return; } if (this.tier !== 4) return; let b = null, bd = 34 * m.R;
    for (const n of ['t4_moon', 't4_icemoon', 't4_moonlet']) { const B = KINDS[n] && KINDS[n].batch; if (B) for (const e of B.list) { if (!e.alive || e.abs || !e.dr) continue; const d = Math.hypot(e.x - m.x, e.z - m.z); if (d < bd) { bd = d; b = e; } } } if (!b) return;
    const d = bd || 1, v = 7 + 1.6 * m.R; b.dr = { type: 'loose', vx: (b.x - m.x) / d * v, vz: (b.z - m.z) / d * v, lim: this.w.limit * 0.96 }; this.stat.loose = (this.stat.loose || 0) + 1; if (this.stat.loose === 1) this.g.hud.toast('A MOON BREAKS LOOSE', '', 'tier');
  }
  reduced() { const F = this.g.hud && this.g.hud.feel; return !!(F && F.reduced); }
  hurt(m, hp, x, z) { const a = PACE.armor ? 1 + PACE.armor * m.R : 1; return m.hurt(null, hp * 0.25 * m.mass * a, 'shell', m.x - x, m.z - z, hp * a); }
  // ---- volleys -------------------------------------------------------------------------------------------------------------------------------
  /** the towns that can reach the monster: the nearest few that still stand */
  sources() {
    const P = this.g.player, S = this.src; S.length = 0; const put = (x, z, y, on) => { const d = Math.hypot(x - P.x, z - P.z); if (d < 5 * P.R || d > 70 + 9 * P.R) return; if (S.length < 5) S.push({ x, y, z, d, on }); else { let w = 0; for (let i = 1; i < 5; i++) if (S[i].d > S[w].d) w = i; if (d < S[w].d) S[w] = { x, y, z, d, on }; } };
    for (const t of this.w.towns || []) if (!t.dead && !(t.land && t.land.dead)) put(t.wx, t.wz, 0.02, () => !t.dead); const b = KINDS.t3_metro && KINDS.t3_metro.batch; if (this.tier === 3 && b) for (const e of b.list) if (e.alive && !e.abs && e.sx > 0) put(e.x, e.z, e.y, () => e.alive && !e.abs); return S;
  }
  launchVolley() {
    const S = this.sources(); if (!S.length) return false; this.queue = Math.min(6, 2 + Math.floor(S.length * 0.8) + (this.g.player.R > 12 ? 1 : 0)); this.qt = 0; this.stat.volleys++; if (!this.toldV) { this.toldV = true; this.g.hud.toast('MISSILES', 'leave the red rings, or roar them out of the sky', 'warn'); } this.g.sfx && this.g.sfx('missile', S[0].x, S[0].z, 1); return true;
  }
  volleys(dt) {
    const g = this.g, P = g.player, fx = g.fx, R = P.R; if (g.cfg.military === false) return;
    if (this.queue <= 0 && this.t > this.next) this.next = this.t + (this.launchVolley() ? rnd(...LATE.every) : 6);
    if (this.queue > 0 && (this.qt -= dt) <= 0) { this.qt = 0.45; this.queue--; const s = this.src[(Math.random() * this.src.length) | 0], m = this.M.find((q) => !q.on); if (s && m && s.on()) { m.on = true; m.t = 0; m.T = LATE.flight * rnd(0.9, 1.15); m.x = s.x; m.y = s.y; m.z = s.z; m.tx = P.x + rnd(-1, 1) * R; m.tz = P.z + rnd(-1, 1) * R; m.tr = 0; m.tel = 0; m.H = Math.max(5 * R, 0.32 * s.d); m.R = R; fx.flash(...this.at(s.x, s.y, s.z), R * 0.5, 0xffd8a0); } }
    const roar = P.roarT > 0; for (const m of this.M) {
      if (!m.on) continue; m.t += dt; const u = m.t / m.T; if (u < 0.72) { const k = Math.min(1, 0.8 * dt), left = (m.T - m.t) * 0.75; m.tx += (P.x + (P.vx || 0) * left - m.tx) * k; m.tz += (P.z + (P.vz || 0) * left - m.tz) * k; }   /* they lead: a straight run meets them, a turn does not */
      const x = m.x + (m.tx - m.x) * u, z = m.z + (m.tz - m.z) * u, y = m.y + 4 * m.H * u * (1 - u) * (1 - 0.25 * u); m.px = x; m.pz = z;
      if (roar && Math.hypot(x - P.x, z - P.z) < 8 * R && u > 0.35) { m.on = false; this.stat.shot++; fx.flash(...this.at(x, y, z), R * 0.8, 0xffc080); fx.smoke(..._a, R * 0.35, 3, 0x777777); continue; }
      if ((m.tr -= dt) <= 0) { m.tr = 0.035; this.at(x, y, z); fx.glow(_a[0], _a[1], _a[2], R * 0.16, 0.16, 0xffc070, 2.4); fx.smoke(_a[0], _a[1], _a[2], R * 0.19, 1, 0xe4e8ec); }
      if (u > 0.66 && m.tel < 1 || u > 0.86 && m.tel < 2) { m.tel++; this.at(m.tx, 0.05 * R, m.tz); fx.ring(_a[0], _a[1], _a[2], 1.35 * R, 0xff4030, 1.1); }
      if (u >= 1) { m.on = false; this.at(m.tx, 0.3 * R, m.tz); if (!this.reduced()) fx.flash(_a[0], _a[1], _a[2], R * 1.3, 0xfff0d0); else fx.glow(_a[0], _a[1], _a[2], R, 0.5, 0xffc080, 1); fx.fire(_a[0], _a[1], _a[2], R * 0.35, 5); fx.smoke(_a[0], _a[1], _a[2], R * 0.5, 4, 0x6a6460); g.sfx && g.sfx('boom', m.tx, m.tz, 0.9); if (this.w.deck) this.w.deck.shock(m.tx, m.tz, 7 * R, 0.7);
        for (const q of g.monsters) if (q.alive && !q.leftBehind && Math.hypot(q.x - m.tx, q.z - m.tz) < 1.35 * m.R + 0.4 * q.R) { if (this.hurt(q, LATE.hp, m.tx, m.tz) && q === P) { this.stat.hits++; fx.addShake(0.5); } } }
    }
  }
  at(x, y, z) { BEND.point(x, y, z, _p); _a[0] = _p.x; _a[1] = _p.y; _a[2] = _p.z; return _a; }
  // ---- cyclones ------------------------------------------------------------------------------------------------------------------------------
  storms(dt) {
    const g = this.g, P = g.player, w = this.w, D = w.deck, k = KINDS['t' + this.tier + '_cyclone'], b = k && k.batch; if (!D || !b) return; let j = 0;
    for (const e of b.list) {
      if (!e.alive || e.abs || j >= 3) continue; const s = D.storms[j] || (D.storms[j] = { x: 0, z: 0, r: 0, spin: 1 }); s.x = e.x; s.z = e.z; s.r += (e.size * 2.3 - s.r) * Math.min(1, dt * 0.5); s.spin = (e.id & 1 ? 1 : -1) * 0.95; s.e = e; j++;
      const dx = P.x - e.x, dz = P.z - e.z, d = Math.hypot(dx, dz) || 1; e.heading += clamp(Math.atan2(Math.sin(Math.atan2(dx, dz) - e.heading), Math.cos(Math.atan2(dx, dz) - e.heading)), -1, 1) * (d > 60 ? 0.12 : 0.03) * dt;   // they drift towards trouble
      if (d < e.size * 1.2 && e.size > 1.25 * P.R) { const q = (1 - d / (e.size * 1.2)) * P.R * 1.6 * dt * s.spin; P.kx += (-dz / d) * q; P.kz += (dx / d) * q; if (!this.toldS) { this.toldS = true; g.hud.toast('CYCLONE', 'too big to swallow yet: it will throw you about', 'warn'); } }
      if ((this.flT -= dt) <= 0 && d < 120 && !this.reduced()) { this.flT = rnd(0.9, 2.6); const a = Math.random() * TAU, r = e.size * rnd(0.1, 0.55); this.at(e.x + Math.cos(a) * r, D.h * 1.1, e.z + Math.sin(a) * r); g.fx.glow(_a[0], _a[1], _a[2], e.size * 0.16, 0.22, 0xc8dcff, 1.6); }
    }
    for (; j < D.storms.length; j++) { const s = D.storms[j]; if (!(s.r > 0)) continue; const m = s.e && s.e.abs && s.e.abs.mon; if (m) { s.x += (m.x - s.x) * Math.min(1, 3 * dt); s.z += (m.z - s.z) * Math.min(1, 3 * dt); } s.r = Math.max(0, s.r - (s.r * 1.4 + 0.5) * dt); s.spin *= 1 + dt; if (Math.abs(s.spin) > 1.6) s.spin = 1.6 * Math.sign(s.spin); }   // swallowed: it winds up into the mouth
    if (b.list.length < 3 && (this.stormT += dt) > LATE.stormBack) { this.stormT = 0; const a = Math.random() * TAU, d = Math.min(w.limit * 0.8, 90 + 5 * P.R), x = P.x + Math.cos(a) * d, z = P.z + Math.sin(a) * d; if (Math.hypot(x, z) < w.limit * 0.9) { addStorm(g.ents, this.tier, x, z, clamp(P.R * rnd(0.7, 1.15), 5, 26)); this.stat.storms++; } }
  }
  // ---- fronts of plasma ----------------------------------------------------------------------------------------------------------------------
  fronts(dt) {
    const g = this.g, P = g.player, w = this.w, F = this.front, M = w.front; if (!M) return; if (this.t > 20 && !F && this.t > this.next) this.fire();
    if (!F) return; const f = this.front; f.t += dt; if (f.t < f.warn) return; f.r += LATE.frontV * dt; const u = M.material.uniforms; M.visible = true; M.position.set(f.x, f.y, f.z); M.scale.set(f.r, Math.max(9, 2.6 * P.R), f.r); u.uA.value = smoothstep(0, 30, f.r) * (1 - smoothstep(f.end * 0.75, f.end, f.r));
    for (const m of g.monsters) { if (!m.alive || m.leftBehind || f.hit.has(m)) continue; const dx = m.x - f.x, dz = m.z - f.z, d = Math.hypot(dx, dz) || 1; if (d > f.r) continue; f.hit.add(m); if (d < f.r - 3 * m.R - 12) continue;
      if (this.shade(m, f)) { if (m === P) { this.stat.shaded++; P.hp = Math.min(1, P.hp + 0.1); g.hud.toast('SHADED', 'a world took it for you', 'tier'); } continue; } if (m.roarT > 0) { if (m === P) g.hud.toast('ROARED THROUGH', '', 'tier'); continue; }
      m.kx += dx / d * m.R * 2.2; m.kz += dz / d * m.R * 2.2; this.hurt(m, LATE.frontHp, f.x, f.z); if (m === P) { this.stat.hits++; g.fx.addShake(0.8); g.sfx && g.sfx('boom', m.x, m.z, 0.8); } }
    if (f.r > f.end) { M.visible = false; this.front = null; this.next = this.t + rnd(...LATE.frontEvery); }
  }
  /** start a front now (also the test's switch) */
  fire() {
    const g = this.g, P = g.player; let x = 0, y = 17.5, z = 0; if (this.tier === 4) { const b = KINDS.t4_sun && KINDS.t4_sun.batch; if (!b || !b.list.some((e) => e.alive && !e.abs)) { this.next = this.t + 30; return false; } }
    else { const b = KINDS.t5_giant && KINDS.t5_giant.batch; let best = null, bd = 1e9; if (b) for (const e of b.list) { const d = Math.hypot(e.x - P.x, e.z - P.z); if (e.alive && !e.abs && d > 60 && d < bd) { bd = d; best = e; } } if (!best) { this.next = this.t + 20; return false; } x = best.x; y = best.y + best.size * 0.5; z = best.z; g.fx.glow(x, y, z, best.size * 2.2, 2.6, 0xfff0d8, 2.4); }
    this.front = { x, y, z, r: 4, t: 0, warn: 2.6, end: Math.min(this.w.limit * 1.15, Math.hypot(P.x - x, P.z - z) + 140), hit: new Set() }; this.stat.fronts++; g.hud.toast(this.tier === 4 ? 'SOLAR STORM' : 'SUPERNOVA', this.tier === 4 ? 'get behind a planet, or roar as it arrives' : 'get behind something big, or roar as it arrives', 'warn'); return true;
  }
  /** a body at least as big as the monster stands between it and the source */
  shade(m, f) { const dx = f.x - m.x, dz = f.z - m.z, D = Math.hypot(dx, dz) || 1, ux = dx / D, uz = dz / D; let ok = false; this.g.ents.query(m.x + ux * 14, m.z + uz * 14, 26, (e) => { if (ok || !e.alive || e.abs || e.size < 1.5 * m.R) return; const ex = e.x - m.x, ez = e.z - m.z, a = ex * ux + ez * uz, s = Math.abs(ex * uz - ez * ux); if (a > 0 && a < D && s < e.size * 0.5) ok = true; }); return ok; }
}
const _a = [0, 0, 0];

/** a cyclone is an entity without a body (the cloud deck draws it): it can be found, chased and swallowed like anything else */
export const STORM_KIND = { size: 10, massMul: 0.12 };
export function addStorm(ents, tier, x, z, size) { const e = ents.add('t' + tier + '_cyclone', x, 0, z, { s: size / STORM_KIND.size }); if (!e) return null; e.dr = stormDrift(x, z); hideStorm(e, ents); return e; }
export const stormDrift = (x, z) => ({ type: 'wander', home: { x: 0, z: 0 }, rad: 480, spd: 1.1, turn: 0.12 });
export const hideStorm = (e, ents) => { e.sx = e.sy = e.sz = 0; ents.write(e); };

/** per frame from a stage's tierTick */
export function lateTick(game, dt, pack) { if (game.net || !game.player || game.attract || game.state !== 'play') return; let D = game.late; if (!D || D.w !== pack.world) D = game.late = new Director(game, pack.world, pack.id); D.tick(Math.min(dt, 0.1)); }
