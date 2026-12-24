/* DEEPMAW story, phase 7 (lateearth): chapters 9 THREE TITANS, 10 ISLES AND SEAS and 11 WORLDBREAKER, played on the scale ladder (js/scale.js, js/tiers/).
   Chapter 9 starts in the city at R 30 with GORMAUL and SKRITCH (born in chapter 8) as rivals and ends when the hero outgrows the city (the seamless
   re-base into tier 1, ISLES). Chapter 10 starts directly in tier 1 (cfg.startTier) and ends when the hero has ascended twice (tier 3, CONTINENTS).
   Chapter 11 starts in tier 3: kill one rival, grow until the map curls into a globe under your feet; the hand-off into the solar system (tier 4) is held
   back until a rival is dead, and the chapter closes with the step-off-Earth scene: the hero and the last rival walk off the planet into space.
   Size goals latch: after a re-base R drops back to the new tier's start size, so "grow to X" is read from the tier as well as from R.
   Story (js/story.js) creates a LateEarth for these chapters and calls begin / tick / outro / dispose. */
import { dispH, fmtDispLen, TIERS } from './scale.js';
import { minGap } from './apart.js';
import { ulen } from './units.js';   /* the Units setting */
import { rToMass, massToR } from './util.js';
import { SDIFF, diffOf } from './story_diff.js';
import { shoot } from './story_paper.js';
import { Pods } from './story_pods.js';   /* chapters 10 and 11: whales and ships on the empty stretches, and a cruising speed */

const LATE_IDS = ['titans', 'isles', 'world'];
export const isLate = (ch) => !!ch && LATE_IDS.includes(ch.id);
const hgt = (R, t) => fmtDispLen(dispH(R, t));
const rivals = (g) => g.monsters.filter((m) => m !== g.player && !m.human);
const alive = (g) => rivals(g).filter((m) => m.alive && !m.swallowed && !m.leftBehind);
/** rivals the hero has killed: swallowed (Monster.kills) or killed some other way that marks its killer (killedBy) */
export const heroKills = (g) => { const P = g.player; if (!P) return 0; let n = P.kills | 0; for (const m of rivals(g)) if (!m.alive && m.killedBy === P && !m.swallowed) n++; return n; };

/** "grow to <height>": done while the hero stands at R in tier t, or once the game has moved past tier t (latched) */
function sizeGoal(id, R, t, text) {
  return { id, get text() { return typeof text === 'function' ? text() : text || `Grow to ${hgt(R, t)}`; }, fn: (st) => {   /* worded at display time (the Units setting) */
    const g = st.g, P = g.player, L = st.late, key = 'sz_' + id; if (!P) return { ok: false, txt: '' };
    if ((L && L.got[key]) || (g.tier > t && (!L || L.since > 0.8))) { if (L) L.got[key] = true; return { ok: true, txt: '' }; }   /* a moment after the re-base, so the closing scene does not start in the swap frame */
    if (g.tier > t) return { ok: false, txt: '' };
    if (g.tier < t) return { ok: false, txt: '' };
    if (P.R >= R) return { ok: false, txt: L && L.id === 'world' && !killGoal.fn(st).ok ? 'kill first' : 'rising…' };   /* the re-base into the next tier ends this goal */
    return { ok: false, txt: Math.round(Math.min(1, P.R / R) * 100) + '%' };
  }, mk: (st) => food(st, t) };
}
/** the three best places to eat within reach: what fits its mouth is added up in squares of 6 R, the richest and nearest squares win, each marked at its biggest piece. "Grow to 5.91 km" in the
 *  middle of an empty sea said nothing about where. (The nearest big piece alone led it away from an island with a whole city on it.) Only in the bigger worlds; a city is food wherever you look */
function food(st, t) {
  const g = st.g, P = g.player; if (!P || t < 1 || g.tier !== t || !g.ents) return []; const C = st.foodC; if (C && C.t === t && g.t - C.at < 1.6 && C.out.length && C.out.every((x) => x.e.alive && !x.e.abs)) return C.out;   /* looked up every 1.6 s (1 to 4 ms), at once when one of them has been eaten */ const lo = 0.06 * P.R, hi = Math.min(1.2 * P.R, P.maxSize), y1 = P.y + 2.3 * P.R, q = 6 * P.R, bins = new Map();
  g.ents.query(P.x, P.z, 60 * P.R, (e) => { if (!e.alive || e.abs || e.k.sea || e.size < lo || e.size > hi || e.y > y1 || e.k.ai === 'jet' || e.k.cat === 'military') return; const k = Math.floor(e.x / q) * 4096 + Math.floor(e.z / q), b = bins.get(k); if (!b) bins.set(k, { m: e.mass, e }); else { b.m += e.mass; if (e.mass > b.e.mass) b.e = e; } });
  const out = []; for (const b of bins.values()) { const e = b.e, d = Math.hypot(e.x - P.x, e.z - P.z), v = Math.pow(b.m, 0.6) / (d + q); if (out.length === 3 && v <= out[2].v) continue; out.push({ e, x: e.x, y: e.y, z: e.z, h: e.size, d, v }); out.sort((x, y) => y.v - x.v); if (out.length > 3) out.length = 3; }
  st.foodC = { t, at: g.t, out }; return out;
}
const killGoal = { id: 'kill', text: 'Kill a rival kaiju', mk: (st) => alive(st.g).map((m) => ({ m, x: m.x, y: m.y, z: m.z, h: 2.3 * m.R, near: 0, dim: st.g.player.R < 1.2 * m.R && !(m.downed > 0) /* pale until it can be beaten: the brightest pin led a hero that had to eat first into the jaws of a bigger rival */ })), fn: (st) => { const g = st.g, n = heroKills(g), none = !alive(g).length; return { ok: n >= 1 || none, txt: n >= 1 ? '' : none ? 'none left' : '0/1' }; } };
const swallowBonus = { id: 'gulp', text: 'Swallow a rival (bonus)', optional: true, fn: (st) => { const n = heroKills(st.g); return { ok: n >= 1, txt: n >= 1 ? '' : '0/1' }; } };
const leaveGoal = { id: 'leave', text: 'Step off the Earth', fn: (st) => { const L = st.late; return { ok: !!(L && L.left), txt: '' }; } };

/** the chapter entries (story.js CHAPTERS merges these in) */
export const LATE = {
  titans: {
    cfg: { startR: 30, mood: 'sunset', military: true, reach: 'planet', startIn: 'shore', entrance: { hero: 'stand', rivals: { type: 'stand', at: 'shore', dur: 'keep' } } /* ENTRANCE: chapter 8 ended on the quay; the newborns come from the zoo and the sewers, not from the sea: all three stand on the shore (the rivals' cut-scene introduces them) */, rivals: [{ pal: 'gormaul', diff: 'normal', size: 0.82, growth: 1.25 }, { pal: 'skritch', diff: 'normal', size: 0.79, growth: 1.35 }] },
    goals: [sizeGoal('size', 120, 0, () => `Grow to ${ulen(276, '276 m')} and outgrow the city`), swallowBonus],
    tip: 'GORMAUL and SKRITCH grow as fast as you do. Eat the city before they do, and never let one of them grow a third bigger than you.',
    done: 'The city is a toy now. Out on the sea there are more of them.',
  },
  isles: {
    cfg: { startTier: 1, reach: 'planet', mood: 'day', military: false, entrance: 'wade' /* ENTRANCE: through the sea between the isles (the rivals too, each a little later) */, rivals: [{ pal: 'gormaul', diff: 'normal', growth: 1.15 }, { pal: 'skritch', diff: 'normal', growth: 1.2 }] },
    goals: [sizeGoal('isles', 30, 1, () => `Grow to ${fmtDispLen(TIERS[1].dispH1)}: outgrow the ISLES`), sizeGoal('arch', 30, 2, () => `Grow to ${fmtDispLen(TIERS[2].dispH1)}: outgrow the ARCHIPELAGO`), swallowBonus],
    tip: 'Whole cities are a bite now, then whole islands. The rivals follow you up. Outgrow the sea twice.',
    done: 'The lands are crumbs. The Earth is starting to feel small.',
  },
  world: {
    cfg: { startTier: 3, truce: 60 /* the two of them were on it before it had eaten anything */, reach: 'cosmos', mood: 'day', military: false, atomicKill: true, entrance: 'wade', rivals: [{ pal: 'gormaul', diff: 'hard', growth: 1.1 }, { pal: 'skritch', diff: 'normal', growth: 1.15 }] },
    goals: [killGoal, sizeGoal('size', 30, 3, () => `Grow to ${fmtDispLen(TIERS[3].dispH1)}: the Earth curls under your feet`), leaveGoal],
    tip: 'Knock a rival down, then swallow it or hit it with a fully charged atomic breath. Then grow until the world is a ball under your feet.',
    done: 'Two monsters left the Earth. Nobody was left to miss them.',
  },
};

const sm = (u) => u * u * (3 - 2 * u);
export class LateEarth {
  constructor(story) {
    this.st = story; this.g = story.g; this.id = story.ch.id; this.got = {}; this.left = false; this.toasted = {}; this.saved = []; this.since = 99; if (this.g.cfg.cp) for (const gl of story.ch.goals) if (story.got[gl.id]) { this.toasted[gl.id] = true; if (gl.id !== 'kill' && gl.id !== 'gulp') this.got['sz_' + gl.id] = true; }   /* CHECKPOINT: what was met stays met, and is not announced again */
    const sc = this.g.scale;
    if (this.id === 'world' && sc) {   /* the hand-off into the solar system waits for a dead rival (instance override; dispose() removes it) */
      const proto = Object.getPrototypeOf(sc).canAscend; this.sc = sc;
      sc.canAscend = () => proto.call(sc) && (this.g.tier !== 3 || killGoal.fn(this.st).ok);
    }
    if ((this.g.cfg.startTier | 0) > 0) this.spread(); this.tier = this.g.tier; if (this.id !== 'titans') this.pods = new Pods(this.g);
  }
  /** chapter 10: the rivals follow the hero up the ladder. After a re-base a rival that fell behind is lifted to 0.8 of the hero's size (too big to swallow outright) and put back on the map */
  follow(minK = 0.7, why) {
    const g = this.g, P = g.player; if (!P) return; let n = 0; const up = [];
    for (const m of rivals(g)) {
      if (m.leftBehind && !m.alive) { m.alive = true; m.swallowed = false; g.outgrown = Math.max(0, (g.outgrown || 0) - 1); if (m.model && m.model.group) m.model.group.visible = true; }   /* Game.checkEnd retires a rival the re-base left on the toy world in the swap frame: bring it back */
      if (!m.alive || m.swallowed || m.R >= minK * P.R) continue; const Rn = Math.max(minK + 0.1, 0.55 + 0.08 * n++) * P.R, ms = rToMass(Rn); up.push(m);
      m.mass = ms; m.massTarget = Math.max(m.massTarget, ms); m.startMass = Math.min(m.startMass, ms); m.R = massToR(ms); m.peakR = Math.max(m.peakR || 0, m.R); m.anim.R = m.R; m.leftBehind = false; m.toy = null; m.lastTier = m.tierOf(m.R); m._prevR = m.R; m.invuln = Math.max(m.invuln || 0, 2);
      if (m.brain) { const b = m.brain; b.goal = null; b.goalT = 0; b.tgt = null; b.rival = null; if (b.bl) b.bl.clear(); b.elig = []; b.eligTier = -99; }
      if (m.updateMouth) m.updateMouth();
    }
    if (n) { this.spread(up, why ? 4 : 20); if (g.hud && g.hud.toast) g.hud.toast(why ? `${up[0].name} FOLLOWS YOU` : 'THEY FOLLOWED YOU', why || 'The rivals grew up with the world', 'tier'); }
  }
  /** a direct start in a tier world puts every monster a few metres apart on the home island: the rivals start on other land, 20-45 R away */
  spread(list, d0 = 20) {
    const g = this.g, P = g.player, w = g.world; if (!P || !w) return; const rs = list || alive(g), a0 = P.yaw + Math.PI;
    rs.forEach((m, i) => {
      let best = null; const base = a0 + (i - (rs.length - 1) / 2) * 1.9;
      for (let k = 0; k < 48 && !best; k++) { const a = base + (k % 8 - 3.5) * 0.18, d = Math.max(d0 * P.R, 1.03 * minGap(g, P, m)) + 3 * Math.floor(k / 8) * P.R, x = P.x + Math.sin(a) * d, z = P.z + Math.cos(a) * d; let land = false; try { land = w.isLand ? w.isLand(x, z) : w.heightAt(x, z) > 0.2; } catch (e) { /* none */ } if (land) best = { x, z }; }
      if (!best) { const d = Math.max((d0 + 5) * P.R, 1.03 * minGap(g, P, m)); best = { x: P.x + Math.sin(base) * d, z: P.z + Math.cos(base) * d }; }
      m.x = best.x; m.z = best.z; let y = 0; try { y = w.heightAt(m.x, m.z); } catch (e) { /* flat */ } m.y = m.groundY = Math.max(y, -0.72 * m.R); m.yaw = Math.atan2(P.x - m.x, P.z - m.z); m.startPos = { x: m.x, z: m.z };
      if (m.brain) m.brain.lastPos = { x: m.x, z: m.z }; if (m.applyTransform) m.applyTransform();
    });
  }
  /** after the chapter card: the rivals introduce themselves (chapters 9 and 11) */
  introduces() { return this.id !== 'isles' && !this.introduced && !!this.g.cine && alive(this.g).length > 0; }
  begin(cardPromise) {
    if (this.id === 'isles' || this.introduced) return; const g = this.g;
    Promise.resolve(cardPromise).then(() => { if (this.st.done || g.ended || !this.st.el || g.story !== this.st) return; return this.intro(); }).catch((e) => console.error('late intro', e)).then(() => { if (g.story === this.st) this.st.introOver(); });
  }
  intro() {
    const g = this.g, rs = alive(g).slice(0, 2); if (!g.cine || !rs.length) return null;
    const sub = this.id === 'titans' ? { gormaul: 'born in the zoo', skritch: 'born in the sewers' } : { gormaul: 'it followed you up', skritch: 'it followed you up' };
    const shots = []; const actors = { hero: g.player };
    rs.forEach((m, i) => {
      const k = 'r' + i; actors[k] = m; const key = (m.palKey || '').toLowerCase();
      shots.push({ dur: 3, blend: i ? 0 : 0.5, ease: 'sine', timeScale: 0.5, cam: key === 'skritch' /* on four legs, half as tall */ ? { from: { at: k, orbit: [0.45, 5.2, 1.5], look: { at: k, off: [0, 0.75, 0] }, fov: 44 }, to: { at: k, orbit: [0.2, 4.2, 1.1], look: { at: k, off: [0, 0.8, 0] }, fov: 42 } } : { from: { at: k, orbit: [0.3, 7, 1.7], look: { at: k, off: [0, 1.25, 0] }, fov: 44 }, to: { at: k, orbit: [0.05, 5.8, 1.3], look: { at: k, off: [0, 1.35, 0] }, fov: 43 } },
        on: [{ t: 0.3, do: 'roar', who: k }, { t: 0.4, do: 'card', title: m.name || key.toUpperCase(), sub: sub[key] || 'a rival', dur: 1.8, style: 'defeat', pos: 'low' }] });
    });
    shots.push({ dur: 2.4, blend: 0.4, ease: 'sine', timeScale: 0.7, cam: { from: { at: 'hero', orbit: [Math.PI * 0.85, 6, 2.2], look: { at: 'hero', off: [0, 1, 0] }, fov: 48 }, to: { at: 'hero', orbit: [Math.PI, 5, 1.8], look: { at: 'hero', off: [0, 1, 0] }, fov: 46 } },
      on: [{ t: 0.2, do: 'caption', text: this.id === 'titans' ? 'Three titans. One city.' : 'Only two of you can leave the Earth.', dur: 2 }] });
    return g.cine.play({ id: 'late-intro', letterbox: true, skippable: true, skipAfter: 0.4, shots }, { actors });
  }
  tick(dt) {
    const st = this.st, g = this.g; if (st.done || g.ended) return;
    for (const gl of st.ch.goals) if (gl.fn && !this.toasted[gl.id] && gl.fn(st).ok) { this.toasted[gl.id] = true; if (gl.id !== 'leave') st.toast(gl); }
    if (this.pods) this.pods.tick(dt);
    this.pace();
    if (g.tier !== this.tier) { this.tier = g.tier; this.since = 0; if (this.id === 'isles') this.follow(); } this.since += dt;
    if (this.id === 'world' && !this.left && g.tier >= 4 && this.since > 0.8) this.left = true;
    if (this.id === 'world' && g.tier === 3 && !this.lifted && g.player && g.player.R >= 22 && heroKills(g) >= 1) { this.lifted = true; this.follow(0.7, 'to the edge of the world'); }   /* the last rival comes along to the hand-off (else the re-base leaves it behind) */   /* the hand-off happened: the outro is the step-off scene */
    if (this.id === 'world' && g.tier === 3 && g.player && g.player.R >= 30 && !killGoal.fn(st).ok) { this.holdT = (this.holdT || 0) - dt; if (this.holdT <= 0 && g.hud && g.hud.toast) { this.holdT = 12; g.hud.toast('THE EARTH HOLDS YOU', 'Kill a rival before you can leave', 'tier'); if (st.vo) st.vo.event('held'); /* STORY:voice */ } }
  }
  /** the rivals follow the hero up, they do not leave it behind: past `cap` x its size they hardly gain (js/story_diff.js) */
  pace() {
    const P = this.g.player, cap = SDIFF[diffOf(this.g.cfg.sdiff)].cap; if (!P || !P.alive) return;
    for (const m of rivals(this.g)) { if (!m.alive) continue; if (m._g0 === undefined) m._g0 = m.growth; const over = m.R > cap * P.R; m.growth = m._g0 * (over ? 0.05 : 1); if (over && m.massTarget > m.mass * 1.02) m.massTarget = m.mass * 1.02; }
  }
  /** the chapter's closing scene (Story.outro asks here first); null = the default "chapter complete" scene */
  outro(kind) {
    if (kind !== 'victory' || !this.g.cine) return null;
    if (this.id === 'world') return this.stepOff();
    return this.pullBack();
  }
  /** chapters 9 and 10: the camera climbs away from the hero until the world it outgrew is a toy */
  pullBack() {
    const g = this.g, ch = this.st.ch, T = TIERS[g.tier] || TIERS[0];
    const vo = this.st.vo, caps = vo && vo.closeCaps(), end = { at: 'hero', orbit: [1.3, 26, 14], look: { at: 'hero', off: [0, 0, 0] }, fov: 52 }, N = this.st.paperShot(end, caps);   /* the front page closes these two as well (js/story_paper.js) */
    const shots = [{ dur: 5.4, ease: 'sine', timeScale: 0.4, occlude: false, cam: { from: { at: 'hero', orbit: [0.6, 6.4, 1.8], look: { at: 'hero', off: [0, 1.2, 0] }, fov: 45 }, to: end },
      on: [{ t: 0.1, do: 'roar', who: 'hero' }, { t: 0.4, do: 'card', title: 'CHAPTER COMPLETE', sub: `${ch.title} · ${T.name} SCALE`, dur: 2.4, style: 'victory', pos: 'low' }, { t: 2.6, do: 'fn', fn: () => shoot(g) }] }, N.shot];
    return g.cine.play({ id: 'story-done', letterbox: true, skippable: true, skipAfter: 0.5, shots, onEnd: N.off }, { actors: { hero: g.player } });
  }
  /** chapter 11: the hero and the last rival stand on the globe the map curled into and walk off it, toward the Sun */
  stepOff() {
    const g = this.g, P = g.player, w = g.world, home = w && w.home, rv = alive(g).sort((a, b) => Math.hypot(a.x - P.x, a.z - P.z) - Math.hypot(b.x - P.x, b.z - P.z))[0] || null;
    const sun = (w && w.sp && w.sp.sunAt) || { x: 0, y: 17.5, z: 0 }, cx = home ? home.x : P.x, cz = home ? home.z : P.z, top = home ? home.cy + home.R - home.sink : P.y;
    let dx = sun.x - cx, dz = sun.z - cz; const dl = Math.hypot(dx, dz); if (dl > 1e-3) { dx /= dl; dz /= dl; } else { dx = Math.sin(P.yaw); dz = Math.cos(P.yaw); }
    const yaw = Math.atan2(dx, dz), px = -dz, pz = dx;   /* side-by-side, both facing the Sun */
    const place = (m, side) => { const o = side * 0.95 * (P.R + (rv ? rv.R : P.R)) * 0.5; m.x = cx + px * o - dx * 0.3 * P.R; m.z = cz + pz * o - dz * 0.3 * P.R; let y = top; try { y = g.world.heightAt(m.x, m.z); } catch (e) { /* keep */ } m.y = m.groundY = y; m.vx = m.vz = m.vy = 0; m.yaw = yaw; m.in.x = m.in.z = 0; m.stun = 0; m.downed = 0; if (m.model && m.model.group) m.model.group.visible = true; if (m.applyTransform) m.applyTransform(); };
    const freeze = () => { if (rv && rv.brain) { this.saved.push([rv, rv.brain]); rv.brain = null; } };
    const unfreeze = () => { for (const [m, b] of this.saved) if (!m.brain) m.brain = b; this.saved = []; };
    let walk = 0;
    const mid = () => { const a = rv && rv.alive ? rv : P; return { x: (P.x + a.x) / 2, y: (P.y + a.y) / 2, z: (P.z + a.z) / 2, R: P.R, yaw }; };
    const globe = { x: cx, y: home ? home.cy : P.y - 4 * P.R, z: cz, R: P.R, yaw };
    const actors = { hero: P, mid, globe }; if (rv) { actors.rival = rv; try { localStorage.setItem('dm_story_rival', rv.palKey); } catch (e) { /* private mode */ } }   /* the rival that leaves with you is the one chapters 12 and 13 bring back (story_cosmic lastRival) */
    /* STORY:voice with its six lines recorded, the scene follows them: each shot lasts as long as its lines take to say */
    const vo = this.st.vo, L0 = vo && vo.caps('x4'), L = L0 && L0.length >= 6 ? L0 : null, done = { do: 'card', title: 'CHAPTER COMPLETE', sub: 'WORLDBREAKER · INTO SPACE', dur: 2.4, style: 'cosmic', hold: 0.5 };
    const S1 = L ? vo.seq(Math.max(0.3, vo.busy() + 0.3), [L[0], L[1]]) : null, S2 = L ? vo.seq(0.5, [L[2]]) : null, S3 = L ? vo.seq(1, [L[3], L[4], done, L[5]]) : null, D3 = S3 ? Math.max(6.5, S3.end + 0.2) : 6.5, pace = 6.5 / D3;
    const shots = [
      { dur: S1 ? Math.max(4, S1.end) : 4, ease: 'sine', timeScale: 0.6, occlude: false, cam: { from: { at: 'globe', orbit: [Math.PI * 0.5, 9, 1.2], look: { at: 'mid', off: [0, 0.6, 0] }, fov: 50 }, to: { at: 'globe', orbit: [Math.PI * 0.62, 7.5, 2.6], look: { at: 'mid', off: [0, 0.6, 0] }, fov: 46 } },
        on: [{ t: 0, do: 'fn', fn: () => { place(P, 1); if (rv) place(rv, -1); freeze(); } }, { t: 2.4, do: 'fn', fn: () => shoot(g) }, ...(S1 ? S1.on : [{ t: 0.3, do: 'caption', text: 'The Earth is a ball under your feet.', dur: 2.6 }])] },
      { dur: S2 ? Math.max(3.2, S2.end) : 3.2, ease: 'inOut', timeScale: 0.6, occlude: false, cam: { from: { at: 'mid', orbit: [Math.PI, 4.2, 1.2], look: { at: 'mid', off: [0, 1, 3] }, fov: 48 }, to: { at: 'mid', orbit: [Math.PI * 0.92, 3.6, 1.4], look: { at: 'mid', off: [0, 1, 3] }, fov: 46 } },
        on: [{ t: 0.2, do: 'roar', who: 'hero' }, { t: 0.9, do: 'roar', who: rv ? 'rival' : 'hero' }, ...(S2 ? S2.on : [{ t: 0.5, do: 'caption', text: rv ? `Only you and ${rv.name} are left to leave it.` : 'There is nobody left to leave it with.', dur: 2.4 }])] },
      { dur: D3, ease: 'sine', timeScale: 0.8, occlude: false, cam: { from: { at: 'globe', orbit: [Math.PI * 0.8, 7, 2.6], look: { at: 'mid', off: [0, 0.5, 0] }, fov: 50 }, to: { at: 'globe', orbit: [Math.PI * 0.68, 15, 5], look: { at: 'mid', off: [0, 0, 0] }, fov: 54 } },
        tick: (ctx, u) => { walk = u > 0.08 ? 1 : 0; },
        on: [{ t: 0.4, do: 'sfx', name: 'quake', who: 'hero' }, ...(S3 ? S3.on : [{ t: 1.8, do: 'caption', text: 'They step off the Earth.', dur: 2.4 }, { t: 4.2, do: 'card', title: 'CHAPTER COMPLETE', sub: 'WORLDBREAKER · INTO SPACE', dur: 2, style: 'cosmic' }])] },
    ];
    const drive = () => { const k = walk ? 0.75 * pace : 0;   /* a longer last shot is walked more slowly: the same few steps off the edge */ P.in.x = dx * k; P.in.z = dz * k; if (rv && rv.alive) { rv.in.x = dx * k; rv.in.z = dz * k; rv.in.breath = false; rv.in.bite = false; } };
    return g.cine.play({ id: 'late-stepoff', letterbox: true, skippable: true, skipAfter: 0.6, shots, drive, onEnd: () => { walk = 0; unfreeze(); } }, { actors, unit: P.R });
  }
  dispose() {
    if (this.pods) { this.pods.dispose(); this.pods = null; }
    for (const [m, b] of this.saved) if (!m.brain) m.brain = b; this.saved = [];
    if (this.sc && Object.prototype.hasOwnProperty.call(this.sc, 'canAscend')) delete this.sc.canAscend; this.sc = null;
  }
}
