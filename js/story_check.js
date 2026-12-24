// STORY: CHECKPOINTS in the long chapters. A chapter that takes more than about five minutes remembers the hero after each big step; a defeat then offers "From the last checkpoint" and "From the start".
//
//   when      a required goal is met, a new world is reached, or the hero passes one of the sizes in MARKS (so that no mistake costs more than a few minutes); never while a scene runs, while it lies on
//             the ground or while it is almost dead: then it waits for the first calm moment. The step that ends the chapter makes none.
//   kept      exact size, body form, ability levels and the counts toward the next one, score, rivals swallowed, what the goals have counted, the share of the world eaten, what the chapter's own system needs
//             (Fort Calder: which buildings are down; FISSION: the phase of the fight).
//   not kept  health (full again), cooldowns (ready), the place (the start of that world) and the world itself: it is built fresh, so everything there can be eaten again.
//   rivals    the dead stay dead. The living come back at the size they had against the hero, but at most CAP x its size, and a little smaller after every defeat from the same checkpoint: one that had
//             outgrown the hero for good would only win again.
//   where     cfg.cp, a plain object: Play from there builds the match from it (Story.checkCfg), Game.resetSession applies it (applyCheck). It is saved with the story (localStorage 'dm_story', field cp), so
//             Continue in the menu goes on from it after the game was closed. Finishing the chapter, starting it over or a new story clears it.
import { rToMass, massToR, clamp } from './util.js';
import { TIERS, dispH, fmtDispLen } from './scale.js';
import { formOfR } from './monster.js';

const IDS = ['dash', 'breath', 'regen', 'whirl', 'stomp', 'roar'], CATS = ['life', 'vehicle', 'structure', 'nature', 'energy', 'military'];
/** chapter -> t = the worlds it is played in, R = sizes (in that world's own units) that make a checkpoint */
export const MARKS = { fort: { t: [0], R: [12] }, deep: { t: [0], R: [25] }, fission: { t: [0], R: [] }, titans: { t: [0], R: [60] }, isles: { t: [1, 2], R: [7, 16] }, world: { t: [3], R: [7, 16] }, solar: { t: [4], R: [5, 11] }, horizon: { t: [5], R: [4, 9, 18] } };
/** what a checkpoint is called, by the goal that made it */
const NAMES = { radar: 'The radar is down', fuel: 'The fuel depot is gone', barracks: 'The barracks are flat', hangar: 'The hangars are wrecked', armour: 'Its armour is broken', ambush: 'Six ambushes from below', kill: 'One rival is dead', planets: 'Three planets eaten', size: 'Big enough' };
export const CAP = [1.15, 1, 0.85];
const num = (v, d = 0) => (typeof v === 'number' && Number.isFinite(v) ? v : d), obj = (x) => (x && typeof x === 'object' && !Array.isArray(x) ? x : {});

/** a saved checkpoint, or null when it cannot be used (anything may be in localStorage) */
export function cleanCheck(c) {
  if (!c || typeof c !== 'object' || !Object.prototype.hasOwnProperty.call(MARKS, c.id)) return null; const M = MARKS[c.id], t = num(c.tier, -1), R = num(c.R); if (!M.t.includes(t) || !(R > 0)) return null;
  const lvl = {}, cnt = {}, goals = {}, got = {}; for (const k of IDS) lvl[k] = clamp(Math.floor(num(obj(c.lvl)[k])), 0, 3); for (const k of CATS) cnt[k] = clamp(num(obj(c.cnt)[k]), 0, 1e7);
  for (const k in obj(c.goals)) goals[k] = clamp(Math.floor(num(c.goals[k])), 0, 1e6); for (const k in obj(c.got)) if (c.got[k]) got[k] = true;
  return { v: 1, id: c.id, tier: t, R: t ? clamp(R, 0.8 * TIERS[t].rStart, 29) : clamp(R, 1, 119), name: typeof c.name === 'string' ? c.name.slice(0, 60) : '', lvl, cnt, form: clamp(Math.floor(num(c.form)), 0, 3), goals, got, pct: clamp(num(c.pct), 0, 0.79), kills: clamp(Math.floor(num(c.kills)), 0, 9), score: Math.max(0, num(c.score)),
    items: Math.max(0, Math.floor(num(c.items))), secs: Math.max(0, num(c.secs)), tries: clamp(Math.floor(num(c.tries)), 0, 99), sys: obj(c.sys),
    rivals: (Array.isArray(c.rivals) ? c.rivals : []).filter((r) => r && typeof r.pal === 'string').slice(0, 4).map((r) => ({ pal: r.pal, k: clamp(num(r.k, 1), 0.3, 4), dead: !!r.dead })) };
}
/** the match that starts at checkpoint c; cfg = the chapter's own match from its beginning */
export function cfgOf(cfg, c) {
  const o = Object.assign({}, cfg); o.cp = c; o.cpBase = cfg; if (c.tier > 0) o.startTier = c.tier; o.rivals = (cfg.rivals || []).filter((r) => !c.rivals.some((x) => x.pal === r.pal && x.dead));
  if (cfg.carry) o.carry = Object.assign({}, cfg.carry, { eaten: (cfg.carry.eaten | 0) + c.items, secs: num(cfg.carry.secs) + c.secs });   /* the totals of this life go on; its entry state stays the chapter's */
  return o;
}
/** the chapter from its beginning, whatever this match started from */
export const startCfg = (cfg) => cfg.cpBase || cfg;
export const checkText = (c) => `${c.name} · ${fmtDispLen(dispH(c.R, c.tier))}`;

/** Game.resetSession, when the monsters exist and nothing is drawn yet */
export function applyCheck(g) {
  const c = g.cfg.cp, P = g.player, set = (m, R) => { const ms = rToMass(R); m.mass = m.massTarget = ms; m.R = m.peakR = massToR(ms); m.startMass = Math.min(m.startMass, ms); m.anim.R = m.R; m.lastTier = m.tierOf(m.R); m._prevR = m.R; if (m.updateMouth) m.updateMouth(); if (m.applyTransform) m.applyTransform(); };
  set(P, c.R); P.startMass = P.mass; const cap = CAP[Math.min(c.tries, CAP.length - 1)];
  if (!g.cfg.deep /* the machine of chapter 7 has one size */) for (const m of g.monsters) if (m !== P) { const r = c.rivals.find((x) => x.pal === m.palKey); set(m, P.R * Math.min(cap, r ? r.k : 0.8)); m.startMass = m.mass; m.maxForm = Math.max(m.maxForm, formOfR(m.R)); m.model.form = m.maxForm; }
  for (const k of IDS) P.lvl[k] = c.lvl[k]; for (const k of CATS) P.cnt[k] = c.cnt[k]; P.kills = c.kills; P.score = c.score; P.maxForm = Math.max(formOfR(P.R), c.form, g.tier > 0 ? 3 : 0); P.model.form = P.maxForm; if (P.lvl.roar > 0) P.roarAt = 60;
  g.eatenMass = c.pct * g.progMass;
}

/** the checkpoints of one running chapter (Story.begin makes it for the chapters in MARKS) */
export class Checks {
  constructor(st) {
    const g = st.g, c = g.cfg.cp || null; this.st = st; this.g = g; this.M = MARKS[st.ch.id]; this.last = c; this.want = ''; this.told = 0; this.say = null; this.t = 0; this.secs0 = c ? c.secs : 0; this.items0 = c ? c.items : 0; this.tier = g.tier; this.mark = this.passed(); this.phase = st.fission ? st.fission.phase : 0;
    this.met = {}; for (const gl of st.ch.goals) if (!gl.optional && !gl.last && st.goalState(gl).ok) this.met[gl.id] = true;
  }
  passed() { const P = this.g.player; let n = 0; for (const R of this.M.R) if (P && P.R >= R) n++; return n; }
  tick(dt) {
    const st = this.st, g = this.g, P = g.player; if (!P || st.done || g.ended) return; this.t += dt;
    if (this.say && (this.say.t -= dt) <= 0) { const h = g.hud; if (h && h.toast) h.toast('CHECKPOINT', this.say.s, 'tier'); this.say = null; }
    if ((this.acc = (this.acc || 0) + dt) < 0.25) return; this.acc = 0; let left = 0;
    for (const gl of st.ch.goals) { if (gl.optional || gl.last) continue; const ok = st.goalState(gl).ok; if (!ok) left++; else if (!this.met[gl.id]) { this.met[gl.id] = true; this.want = NAMES[gl.id] || 'A goal is met'; } }
    if (st.fission && st.fission.phase !== this.phase) { if (st.fission.phase > this.phase && !this.want) this.want = 'Its armour is cracking'; this.phase = st.fission.phase; }
    if (g.tier !== this.tier) { this.tier = g.tier; this.mark = this.passed(); this.want = 'A bigger world'; } else { const n = this.passed(); if (n > this.mark) { this.mark = n; if (!this.want) this.want = 'Growing well'; } }
    if (!this.want || !this.M.t.includes(g.tier) || (!left && st.ch.id !== 'fort')) return;   /* nothing left to do: the chapter ends now (the fort still has its way out) */
    if (!P.alive || P.downed > 0 || P.hp < 0.25 || P.swallowed || (g.cine && g.cine.active) || (g.scale && g.scale.cin)) return; this.save(this.want); this.want = '';
  }
  save(name) {
    const st = this.st, g = this.g, P = g.player, got = Object.assign({}, st.got), lvl = {}, cnt = {}; for (const k of IDS) lvl[k] = P.lvl[k] | 0; for (const k of CATS) cnt[k] = +num(P.cnt[k]).toFixed(3);
    for (const gl of st.ch.goals) if (st.goalState(gl).ok) got[gl.id] = true;
    this.last = cleanCheck({ id: st.ch.id, tier: g.tier, R: P.R, name, lvl, cnt, form: P.maxForm, goals: st.cnt, got, pct: g.worldPct(), kills: P.kills, score: P.score, items: this.items0 + g.stats.items, secs: Math.round(this.secs0 + g.elapsed),
      rivals: (startCfg(g.cfg).rivals || []).map((r) => { const m = g.monsters.find((x) => x !== P && x.palKey === r.pal); return { pal: r.pal, k: m ? m.R / P.R : 1, dead: !m || ((!m.alive || !!m.swallowed) && !m.leftBehind) }; }),
      sys: st.sys && st.sys.saveCheck ? st.sys.saveCheck() : st.fission ? { phase: st.fission.phase } : st.deep ? { ambush: st.deep.ambush, rams: st.deep.rams } : {} });
    if (this.last) { this.say = { t: 2.6, s: `${this.last.name}. If you fall, you can go on from here.` }; if (st.keepCheck) st.keepCheck(this.last); }
  }
  /** the match "From the last checkpoint" starts (null: there is none) */
  cfg(fell) { if (!this.last) return null; const c = Object.assign({}, this.last, { tries: this.last.tries + (fell ? 1 : 0) }); return cfgOf(startCfg(this.g.cfg), c); }
}
