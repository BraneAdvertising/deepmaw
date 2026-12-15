// DEEPMAW story chapter 7 INTO THE DEEP. The army's machine, PROTO FERROX (a FERROX rival held in its unfinished Proto Mk-I body, bigger than the hero),
// walks the coast hunting the hero. The sea is the hero's: it swims and dives (js/swim.js), hides with its head under the surface, and strikes from below.
// The hunter sees whatever is above the water within a few hundred metres; it loses a hidden swimmer, searches where it last saw it with sonar pings
// (a hidden swimmer that moves fast is heard), lurks under the water itself where the sea is deep, and lunges out at a swimmer that surfaces near it.
// Driven from js/story.js (cfg.deep): constructed in Story.begin, ticked from Story.tick, its HUD lines appended in Story.draw, eats reported by Story.onEat.
import { SEA } from './world.js';
import { clamp, angDiff } from './util.js';
import { Swimmer, UnderView, DiveInput } from './swim.js';

const AMBUSH_N = 6;
const PREY = [['boat', 5], ['fishboat', 4], ['sailboat', 4], ['whale', 7]];

export class Deep {
  constructor(g, story) {
    this.g = g; this.story = story; this.ambush = 0; this.rams = 0; this.t = 0; this.revealed = false; this.prey = []; this.preyT = 2; this.flash = 0;
    const P = g.player, night = g.cfg.mood === 'night';
    this.sw = new Swimmer(P, g, { player: true, onStrike: (k, x) => this.onStrike(k, x) });
    this.view = new UnderView(g, { night }); this.view.warm(); this.input = new DiveInput(g, this.sw);
    P.deathMsg = 'PROTO FERROX caught you. Chapter failed.';
    this.h = g.monsters.find((m) => m !== P && !m.human) || null; if (this.h) this.setupHunter(this.h);
    this.spawnPrey(true);
    if (story && story.vo) { story.vo.opened = true; this.voHeld = true; }   /* STORY:voice the narrator's opening lines wait for the reveal scene (reveal() lets them go) */
  }
  // ------------------------------------------------------------------ the hunter
  setupHunter(h) {
    const g = this.g, P = g.player, W = g.world, a0 = Math.atan2(P.z, P.x), th = a0 + 1.05, r = W.coastR(th) - 70;
    h.name = 'PROTO FERROX'; h.growth = 0; h.x = Math.cos(th) * r; h.z = Math.sin(th) * r; h.intro = 0; h.vx = h.vz = 0; h.yaw = Math.atan2(P.x - h.x, P.z - h.z);
    try { h.y = h.ground(h.x, h.z, 0); } catch (e) { h.y = 0; } h.startPos = { x: h.x, z: h.z }; h.updateMouth(); h.applyTransform();
    const M = h.model; if (M) { M.group.visible = true; M.suppressEvolve = true; const sm = M.setM; M.setM = (m, f) => sm(Math.min(m, 1.12), f); M.setM(1.12, true); }   /* the unfinished Proto Mk-I body, scaled up past the hero */
    this.hsw = new Swimmer(h, g, { onStrike: (k, x) => { if (k === 'ram' && x === P) { this.struck = (this.struck || 0) + 1; this.feed('PROTO FERROX struck from the water!'); } } });
    h.brain = new Hunter(h, g, this);
  }
  // ------------------------------------------------------------------ prey in the water: small boats and whales a hidden hero can ambush
  spawnPrey(first) {
    const g = this.g, W = g.world, P = g.player; let n = 0;
    this.prey = this.prey.filter((e) => e.alive && !e.abs);
    const want = PREY.reduce((s, x) => s + x[1], 0); if (this.prey.length >= want) return;
    for (const [k, cnt] of PREY) {
      let c = this.prey.filter((e) => e.kind === k).length;
      for (let i = 0; c < cnt && i < cnt * 6; i++) {
        const th = Math.random() * Math.PI * 2, s = 130 + Math.random() * 220, r = W.coastR(th) + s, x = Math.cos(th) * r, z = Math.sin(th) * r;
        if (Math.hypot(x, z) > (W.limit ?? 1085) - 40 || W.heightAt(x, z) > -18) continue; if (!first && P && Math.hypot(x - P.x, z - P.z) < 260) continue;
        const e = k === 'whale' ? g.ents.add('whale', x, -2, z, { swim: true, yaw: Math.random() * 6.283 }) : g.ents.add(k, x, 0, z, { boat: {}, yaw: Math.random() * 6.283 });
        if (!e) break; e.kind = k; this.prey.push(e); c++; n++;
      }
    }
    return n;
  }
  // ------------------------------------------------------------------ story hooks
  onEat(e) { const s = this.sw; if (s && (s.lunging || this.g.t - (s.lungeEnd || -9) < 0.6)) { this.ambush++; if (this.ambush === AMBUSH_N) this.story.toast({ text: 'Ambush prey from below' }); } }
  onStrike(k, x) {
    const g = this.g;
    if (k === 'grab' && x > 0) { const h = g.hud; if (h && h.toast) h.toast('AMBUSH', x > 1 ? `${x} snatched from below` : 'Snatched from below', 'tier'); }
    if (k === 'ram' && x === this.h) { this.rams++; if (this.rams === 1) this.story.toast({ text: 'Ram FERROX from below (bonus)', optional: true }); }
  }
  feed(t) { const h = this.g.hud; if (h && h.feed) h.feed(t); }
  tick(dt) {
    const g = this.g, P = g.player; this.t += dt; this.view.tick(dt); this.input.tick(dt);
    if (this.sw.lunging) this.sw.lungeEnd = g.t;
    if (!this.revealed && this.t > 0.6 && !(g.cine && g.cine.active) && P && P.intro <= 0) { this.revealed = true; this.reveal(); }
    this.preyT -= dt; if (this.preyT <= 0) { this.preyT = 9; this.spawnPrey(false); }
    if (this.h && this.h.brain && this.h.brain.tickHud) this.h.brain.tickHud(dt);
  }
  /** the objectives panel: swim state and what the hunter is doing */
  hud() {
    const g = this.g, P = g.player, s = this.sw; if (!P) return '';
    const pad = typeof document !== 'undefined' && document.body.classList.contains('pad'), touch = typeof document !== 'undefined' && document.body.classList.contains('touch'), key = touch ? 'DIVE' : pad ? 'D-pad ↓' : 'C';
    const st = s.lunging ? 'Striking!' : s.sub ? 'Submerged · <b style="color:#1f7a8c">HIDDEN</b>' : s.on ? (s.dive ? 'Diving… (too shallow to hide)' : 'Swimming') : 'On land';
    const hb = this.h && this.h.brain instanceof Hunter ? this.h.brain : null, hs = !hb || !this.h.alive ? '' : hb.st === 'chase' ? '<b style="color:#c0392b">FERROX is hunting you!</b>' : hb.st === 'search' ? `FERROX searching ${hb.lurk ? '(lurking under water)' : ''}` : 'FERROX patrols the coast';
    const d = this.h && this.h.alive ? Math.round(Math.hypot(this.h.x - P.x, this.h.z - P.z)) : 0;
    const ping = hb && g.t - hb.pingAt < 1.2 ? ' · <b>PING</b>' : '';
    return `<div class="g" style="margin-top:7px;border-top:2px dashed #23243a33;padding-top:6px"><i>≈</i><span>${st}</span><b>${key}</b></div>` + (hs ? `<div class="g"><i>⚠</i><span>${hs}${ping}</span><b>${d} m</b></div>` : '');
  }
  /** after the title card: the machine on the shore */
  reveal() {
    const g = this.g, h = this.h, vo = this.story && this.story.vo, open = () => { if (vo && this.voHeld) { this.voHeld = false; vo.opened = false; } }; if (!g.cine || !h || !h.alive) { open(); return; }
    /* STORY:voice with the scene's four lines recorded it is four shots, each as long as its line; the hint the old caption carried follows as a toast */
    const L0 = vo && vo.caps('x2'), L = L0 && L0.length >= 4 ? L0 : null;
    if (L) {
      const V = [vo.seq(Math.max(0.5, vo.busy() + 0.3), [L[0]]), vo.seq(0.3, [L[1]]), vo.seq(0.3, [L[2]]), vo.seq(0.3, [L[3]])], pc = (a, r, y) => ({ at: 'proto', orbit: [a, r, y], look: { at: 'proto', off: [0, 1.4, 0] }, fov: 40 }), hc = (a, r, y) => ({ at: 'hero', orbit: [a, r, y], look: { at: 'hero', off: [0, 0.55, 0] }, fov: 44 });
      const vs = [
        { dur: Math.max(2.6, V[0].end), blend: 0, ease: 'sine', timeScale: 0.5, occlude: false, cam: { from: pc(0.5, 3.4, 0.5), to: pc(0.25, 2.6, 0.35) },
          on: [{ t: 0.2, do: 'roar', who: 'proto' }, { t: 0.3, do: 'card', title: 'PROTO FERROX', sub: 'it followed you to the coast', dur: 2.2, style: 'bitter' }, { t: 0.4, do: 'fn', fn: () => this.servo(h, 1) }, ...V[0].on] },
        { dur: Math.max(2.6, V[1].end), blend: 0, ease: 'sine', timeScale: 0.6, occlude: false, cam: { from: hc(0.6, 5, 1.2), to: hc(0.4, 4.2, 0.6) }, on: V[1].on },
        { dur: Math.max(2.6, V[2].end), blend: 0, ease: 'sine', timeScale: 0.5, occlude: false, cam: { from: pc(-0.7, 4.4, 1.0), to: pc(-0.45, 3.6, 0.8) }, on: [{ t: 0.5, do: 'fn', fn: () => this.servo(h, 0.6) }, ...V[2].on] },
        { dur: Math.max(2.2, V[3].end), blend: 0, ease: 'sine', timeScale: 0.6, occlude: false, cam: { from: hc(0.3, 4.2, 0.6), to: hc(0.15, 3.4, 0.4) }, on: V[3].on },
      ];
      g.cine.play({ id: 'deep-reveal', letterbox: true, skippable: true, skipAfter: 0.3, shots: vs }, { actors: { hero: g.player, proto: h } }).then(() => { if (g.story === this.story && !g.ended && g.hud && g.hud.toast) g.hud.toast('THE DEEP IS YOURS', 'Hide under the surface. Strike from below.', 'tier'); open(); }).catch(() => open());
      return;
    }
    const shots = [
      { dur: 2.6, blend: 0, ease: 'sine', timeScale: 0.5, occlude: false, cam: { from: { at: 'proto', orbit: [0.5, 3.4, 0.5], look: { at: 'proto', off: [0, 1.4, 0] }, fov: 40 }, to: { at: 'proto', orbit: [0.25, 2.6, 0.35], look: { at: 'proto', off: [0, 1.5, 0] }, fov: 38 } },
        on: [{ t: 0.2, do: 'roar', who: 'proto' }, { t: 0.3, do: 'card', title: 'PROTO FERROX', sub: 'it followed you to the coast', dur: 2.2, style: 'bitter' }, { t: 0.4, do: 'fn', fn: () => this.servo(h, 1) }] },
      { dur: 2.6, blend: 0, ease: 'sine', timeScale: 0.6, occlude: false, cam: { from: { at: 'hero', orbit: [0.6, 5, 1.2], look: { at: 'hero', off: [0, 0.6, 0] }, fov: 44 }, to: { at: 'hero', orbit: [0.4, 4.2, 0.6], look: { at: 'hero', off: [0, 0.5, 0] }, fov: 44 } },
        on: [{ t: 0.2, do: 'caption', text: 'It is bigger than you. The deep is yours: hide under the surface, strike from below.', dur: 2.3 }] },
    ];
    g.cine.play({ id: 'deep-reveal', letterbox: true, skippable: true, skipAfter: 0.3, shots }, { actors: { hero: g.player, proto: h } }).then(open, open);
  }
  /** robot servo whine + clank (synthesised) */
  servo(m, v = 0.7) { const a = this.g.audio; if (!a || !a.ctx || a.muted || !a.out) return; const d = a.out(m.x, m.z, v, 2); if (!d) return; const t = a.ctx.currentTime; a.tone(d, t, 0.7, 'sawtooth', 180, 620, 0.12, 0.05); a.tone(d, t + 0.05, 0.6, 'square', 92, 300, 0.06, 0.05); a.noise(d, t + 0.72, 0.2, 'lowpass', 900, 200, 0.9, 0.6, 0, 0.002); }
  /** sonar ping: a falling sine with an echo */
  ping(m) { const a = this.g.audio; if (!a || !a.ctx || a.muted || !a.out) return; const d = a.out(m.x, m.z, 0.9, 3); if (!d) return; const t = a.ctx.currentTime; a.tone(d, t, 0.9, 'sine', 1480, 1380, 0.32, 0.003); a.tone(d, t + 0.45, 0.8, 'sine', 1480, 1380, 0.1, 0.003); }
  dispose() {
    if (this.h) { if (this.h.brain instanceof Hunter) this.h.brain = null; if (this.hsw) this.hsw.dispose(); }
    this.sw.dispose(); this.view.dispose(); this.input.dispose();
  }
}

/** PROTO FERROX: patrol the coast -> chase what it sees -> search (sonar, lurk under water) where it lost it */
class Hunter {
  constructor(m, g, deep) {
    this.m = m; this.g = g; this.deep = deep; this.st = 'patrol'; this.last = null; this.lostT = 0; this.searchT = 0; this.pingT = 3; this.pingAt = -9; this.lurk = false; this.orb = Math.random() * 6.283; this.sweep = Math.random() * 6.283; this.roarT = 0; this.stuckT = 0; this.lp = { x: m.x, z: m.z };
  }
  coastPt(th, inland) { const W = this.g.world, r = W.coastR(th) - inland; return { x: Math.cos(th) * r, z: Math.sin(th) * r }; }
  go(x, z, run) { const m = this.m, dx = x - m.x, dz = z - m.z, d = Math.hypot(dx, dz) || 1; m.in.x = dx / d * run; m.in.z = dz / d * run; return d; }
  update(dt) {
    const m = this.m, g = this.g, P = g.player, sw = m.swim; m.in.breath = false; m.in.bite = false; m.in.look = 0;
    if (!m.alive || m.intro > 0 || (g.cine && g.cine.active && g.cine.active.scene && g.cine.active.scene.id === 'deep-reveal')) { m.in.x = m.in.z = 0; return; }
    if (!P || !P.alive) { m.in.x = m.in.z = 0; return; }
    const dx = P.x - m.x, dz = P.z - m.z, d = Math.hypot(dx, dz), R = m.R;
    const sees = !P.subm && P.intro <= 0 && d < 300 + 4 * P.R, feels = P.subm && d < 0.95 * (R + P.R);
    if (sees || feels) { if (this.st !== 'chase') this.spotted(sees); this.st = 'chase'; this.last = { x: P.x, z: P.z }; this.lostT = 0; }
    else if (this.st === 'chase') { this.lostT += dt; if (this.lostT > 0.9) { this.st = 'search'; this.searchT = 18; this.pingT = 1.5; this.deep.feed('PROTO FERROX lost sight of you'); { const vo = this.g.story && this.g.story.vo; if (vo) vo.event('hunterlost'); } /* STORY:voice */ } }
    if (sw) { sw.dive = false; }
    this.lurk = false;
    if (this.st === 'chase') {
      sw && (sw.base = 0.62); const lead = clamp(d / 60, 0, 1.2); this.go(P.x + P.vx * lead, P.z + P.vz * lead, 1);
      const dot = (dx * Math.sin(m.yaw) + dz * Math.cos(m.yaw)) / (d || 1);
      if (d < 1.7 * R + 0.7 * P.R && dot > 0.35) m.in.bite = true;
      if (sw && sw.on && !P.subm && d < 3.4 * R && d > 1.2 * R && dot > 0.6 && sw.lungeCd <= 0 && !P.air && sw.lunge(0.55)) { this.recT = 2; this.deep.servo(m, 1); }   /* out of the water at a swimmer within reach, then it stands a moment, recovering */
    } else if (this.st === 'search') {
      this.searchT -= dt; sw && (sw.base = 0.5); const L = this.last || { x: m.x, z: m.z }, dl = Math.hypot(L.x - m.x, L.z - m.z);
      if (dl > 1.6 * R) this.go(L.x, L.z, 1); else { this.orb += dt * 0.25; const r = 2.4 * R; this.go(L.x + Math.cos(this.orb) * r, L.z + Math.sin(this.orb) * r, 0.55); }
      if (sw && sw.on && sw.canHide(R, m.groundY)) { sw.dive = true; this.lurk = true; }   /* where the sea is deep enough it waits under the surface */
      this.pingT -= dt; if (this.pingT <= 0) { this.pingT = 4; this.sonar(d); }
      if (this.searchT <= 0) { this.st = 'patrol'; this.deep.feed('PROTO FERROX gives up and walks back to the coast'); }
    } else {
      sw && (sw.base = 0.45); this.sweep += dt * 0.05;
      const W = g.world, ah = Math.atan2(m.z, m.x), goal = Math.atan2(P.z, P.x) + 0.7 * Math.sin(this.sweep), step = clamp(angDiff(ah, goal), -0.3, 0.3);
      const pt = this.coastPt(ah + step, 60); this.go(pt.x, pt.z, Math.abs(step) < 0.02 ? 0.25 : 1);
      if (W.heightAt(m.x, m.z) < -0.5 * R) { const back = this.coastPt(ah, 80); this.go(back.x, back.z, 1); }
    }
    if (this.recT > 0) { this.recT -= dt; m.in.x = m.in.z = 0; m.in.bite = false; }
    // stuck: something big in the way -> step sideways for a moment
    this.stuckT += dt; if (this.stuckT > 2) { this.stuckT = 0; const mv = Math.hypot(m.x - this.lp.x, m.z - this.lp.z); this.lp = { x: m.x, z: m.z }; if (mv < 0.3 * R && Math.hypot(m.in.x, m.in.z) > 0.3) this.unT = 1.2; }
    if (this.unT > 0) { this.unT -= dt; const a = Math.atan2(m.in.x, m.in.z) + 1.2; m.in.x = Math.sin(a); m.in.z = Math.cos(a); }
  }
  spotted(eyes) {
    const g = this.g, m = this.m; if (g.t - this.roarT > 6) { this.roarT = g.t; g.sfx('roar', m.x, m.z, 1, m.R, m); this.deep.servo(m, 0.8); }
    this.deep.feed(eyes ? 'PROTO FERROX has seen you!' : 'PROTO FERROX felt you move under the water!'); const h = g.hud; if (h && h.toast && eyes) h.toast('SPOTTED', 'Dive to break its line of sight', 'warn');
  }
  /** a sonar ping: a hidden swimmer close by that is moving fast is heard */
  sonar(d) {
    const g = this.g, m = this.m, P = g.player; this.pingAt = g.t; this.deep.ping(m);
    if (g.fx) g.fx.ring(m.x, SEA + 0.3, m.z, m.R * 5, 0x9ff0ff, 1.6);
    const sp = Math.hypot(P.vx, P.vz); if (P.subm && d < 5.5 * m.R && sp > 0.3 * P.R) { this.last = { x: P.x, z: P.z }; this.st = 'chase'; this.lostT = -2.5; this.deep.feed('The sonar found you: you moved too fast'); }
  }
  tickHud() {}
}
