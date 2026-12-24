// THE EMPTY STRETCHES of chapters 10 and 11: twenty to forty seconds of straight swimming from islet to islet with nothing to eat, fear or look at.
//   cruise   a hero that swims on in one direction, with no rival near, gets faster step by step (up to CR times its speed); a turn, a stop, a blow or a rival ends it. It costs nothing and needs no key.
//   pods     when nothing its size is near on the way, a pod of whales comes up ahead of it (chapter 10, both worlds; the kinds of js/tiers/), or a convoy of ships crosses its course (first world only, while ships
//            are still a mouthful). They swim in formation, blow, are food like everything else, and are gone again when the hero has left them far behind. At most one group at a time.
import { KINDS } from './kinds.js';
import { DRIFT } from './tiers/drift.js';
import { clamp } from './util.js';

export const POD = { CR: 1.7, after: 1.2, ramp: 3, gap: 11, near: 10, enough: 0.7, ahead: [24, 31], n: [4, 7], size: [0.36, 0.7], lose: 75 };
const { sin, cos, hypot, atan2, random, PI } = Math;

/** one animal of a pod or one ship of a convoy: straight on, all of them on the same slowly turning course; rises out of the water when it comes, turns off before land */
DRIFT.pod = (e, dt, ctx, ents) => {
  const d = e.dr, G = d.grp, w = ents.world; d.up = Math.min(1, d.up + dt / d.rise); const sp = G.spd, nx = e.x + sin(G.yaw) * sp * dt, nz = e.z + cos(G.yaw) * sp * dt;
  if (w.heightAt(nx + sin(G.yaw) * 2 * e.size, nz + cos(G.yaw) * 2 * e.size) < -0.12 * e.size) { e.x = nx; e.z = nz; } else G.turn = 1;
  e.yaw = e.heading = G.yaw; e.y = 0; const u = d.up * d.up * (3 - 2 * d.up), a = ents.t * d.w + e.phase; e.oy = -(1 - u) * e.size + (d.whale ? 0.09 * e.size * (sin(a) - 0.6) : 0.004 * e.size * sin(a)); e.pitch = d.whale ? -0.1 * cos(a) : 0;
};

export class Pods {
  constructor(g) { this.g = g; this.t = 0; this.gapT = 5; this.acc = 0; this.str = 0; this.dir = 0; this.grp = null; this.made = 0; this.told = false; this.stat = { pods: 0, convoys: 0, cruise: 0 }; }
  tick(dt) {
    const g = this.g, P = g.player; if (!P || !P.alive) return; this.t += dt; if (g.ents !== this.ents) { this.ents = g.ents; this.grp = null; this.gapT = 5; }   /* a new world: the old one took its whales along */ this.cruise(dt); if (this.grp) this.grp.yaw += this.grp.turn ? 1.2 * dt * this.grp.side : 0.03 * this.grp.side * dt; if (this.grp) this.grp.turn = 0;
    this.gapT -= dt; if ((this.acc += dt) < 0.5) return; this.acc = 0; if (this.grp) this.keep(); if (!this.grp && this.gapT <= 0 && !(g.cine && g.cine.active) && !(g.scale && g.scale.cin)) this.look();
  }
  /** in water deep enough to swim? */
  sea(x, z, d) { try { return this.g.world.heightAt(x, z) < -d; } catch (e) { return false; } }
  cruise(dt) {
    const g = this.g, P = g.player, v = hypot(P.in.x, P.in.z), a = atan2(P.in.x, P.in.z), da = Math.abs(atan2(sin(a - this.dir), cos(a - this.dir))); let ok = g.tier > 0 && v > 0.6 && P.stun <= 0 && !(P.downed > 0) && !P.breathOn && !(P.whirlT > 0) && g.t - P.lastHurt > 2 && !(g.cine && g.cine.active) && this.sea(P.x, P.z, 0.3 * P.R);
    if (ok) for (const m of g.monsters) if (m !== P && m.alive && !m.leftBehind && hypot(m.x - P.x, m.z - P.z) < 9 * Math.max(P.R, m.R)) ok = false;
    this.dir += atan2(sin(a - this.dir), cos(a - this.dir)) * Math.min(1, 2 * dt); this.str = ok && da < 0.6 ? this.str + dt : Math.max(0, Math.min(this.str, POD.after + POD.ramp) - 6 * dt);   /* 0.6 rad: a course may bend, not turn */
    P.cruise = 1 + (POD.CR - 1) * clamp((this.str - POD.after) / POD.ramp, 0, 1); if (P.cruise > 1.5) this.stat.cruise += dt;
  }
  /** nothing its size ahead of a swimming hero: send something */
  look() {
    const g = this.g, P = g.player, T = g.tier; if (T < 1 || T > 2 || !g.ents) return; const sp = hypot(P.vx, P.vz); if (sp < 0.3 * P.speed() || !this.sea(P.x, P.z, 0.3 * P.R)) return; const yaw = atan2(P.vx, P.vz), R = P.R;
    let food = 0; const lo = 0.25 * R, hi = P.maxSize; g.ents.query(P.x + sin(yaw) * 0.8 * POD.near * R, P.z + cos(yaw) * 0.8 * POD.near * R, POD.near * R, (e) => { if (e.alive && !e.abs && !e.k.sea && e.size > lo && e.size < hi) food += Math.pow(e.size / R, 3); }); if (food > POD.enough) { this.gapT = 2; return; }
    const whale = T === 2 || R > 4.5 || this.made % 2 === 0, kind = T === 2 ? 't2_whale' : whale ? 't1_whale' : random() < 0.5 ? 't1_cargo' : 't1_tanker', k = KINDS[kind]; if (!k) return;
    for (let q = 0; q < 8; q++) {
      const a = yaw + (random() - 0.5) * (0.5 + 0.12 * q), d = (POD.ahead[0] + random() * (POD.ahead[1] - POD.ahead[0])) * R, x = P.x + sin(a) * d, z = P.z + cos(a) * d; if (hypot(x, z) > (g.world.limit || 500) * 0.93 || !this.sea(x, z, 0.35 * R) || !this.sea(x + 4 * R, z, 0.3 * R) || !this.sea(x - 4 * R, z, 0.3 * R)) continue; if (g.monsters.some((m) => m !== P && m.alive && hypot(m.x - x, m.z - z) < 14 * m.R)) continue;
      this.send(kind, whale, x, z, a, R); return;
    }
    this.gapT = 3;
  }
  send(kind, whale, x, z, a, R) {
    const g = this.g, k = KINDS[kind], n = Math.round(POD.n[0] + random() * (POD.n[1] - POD.n[0])), side = random() < 0.5 ? 1 : -1, yaw = a + side * (PI / 2 + 0.5 * random()), G = { yaw, side, spd: 0.17 * g.player.speed(), turn: 0, list: [], whale };   /* across its course, a little away from it */
    for (let i = 0; i < n; i++) {
      const s = (POD.size[0] + random() * (POD.size[1] - POD.size[0])) * R, row = Math.ceil(i / 2) * 1.5 * R, off = (i % 2 ? 1 : -1) * Math.ceil(i / 2) * (whale ? 0.9 : 0.25) * R, ex = x - sin(yaw) * row + cos(yaw) * off, ez = z - cos(yaw) * row - sin(yaw) * off; if (!this.sea(ex, ez, 0.2 * s)) continue;
      const e = g.ents.add(kind, ex, 0, ez, { s: s / k.size, yaw }); if (!e) break; e.dr = { type: 'pod', grp: G, up: 0, rise: whale ? 2.2 + 0.5 * i : 1.2, w: 1.1, whale }; e.oy = -e.size; e.heading = yaw; g.ents.write(e); G.list.push(e);
    }
    if (!G.list.length) { this.gapT = 3; return; } this.grp = G; this.made++; this.stat[whale ? 'pods' : 'convoys']++; if (!this.told && g.hud && g.hud.toast) { this.told = true; g.hud.toast(whale ? 'WHALES AHEAD' : 'SHIPS AHEAD', 'The open sea is not empty. Eat on the way', 'tier'); }
    if (whale && g.sfx) g.sfx('splash', x, z, 0.6, R);
  }
  /** whales blow; a group that is eaten up or left behind ends */
  keep() {
    const g = this.g, P = g.player, G = this.grp; let near = 1e9, n = 0; for (const e of G.list) if (e.alive && !e.abs) { n++; near = Math.min(near, hypot(e.x - P.x, e.z - P.z)); if (G.whale && e.dr.up >= 1 && random() < 0.09) g.fx.smoke(e.x + sin(e.yaw) * 0.35 * e.size, 0.35 * e.size, e.z + cos(e.yaw) * 0.35 * e.size, 0.16 * e.size, 1, 0xeef4f6); }
    if (n && near < POD.lose * P.R) return; for (const e of G.list) if (e.alive && !e.abs) g.ents.remove(e); this.grp = null; this.gapT = POD.gap;
  }
  dispose() { const P = this.g.player; if (P) P.cruise = 1; this.grp = null; }
}
