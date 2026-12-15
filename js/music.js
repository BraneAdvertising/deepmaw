// Procedural adaptive score. No audio files: every sound is synthesised from oscillators / filtered noise.
//
//   stage 0  PEACEFUL   sunny seaside town: soft pad, music-box / kalimba motif (C major pentatonic, 76 bpm), tiny bass pulse, brushed shaker, city ambience
//   stage 1  WONDER     same key family + warm strings, harp arpeggios, a gentle rising line, light hand percussion (84 bpm)
//   stage 2  UNEASE     modal shift (A phrygian), low drone, slow heartbeat, sparse dissonant stabs, a detuned music-box lullaby; the ambience shrinks
//   stage 3  TERROR     the original "monster" track (A minor pulses, saw pad, kick / hats / arps) + low brass + taiko
//   stage 4..9 COSMIC   hero tier 1..6: country (open fifths + strings), continent (slow brass swells), planet (choir + bells),
//                       solar system (sparse bells + deep drone), galaxy / universe (vast pads, shimmer, long washes). No city ambience.
//
// One smooth state drives everything: a float `s` (the stage) that chases an integer target at <= 1 stage per SLEW_S seconds, plus a danger
// level (0..1) with a slow attack / slower release. Each instrument group has a presence per stage; between two stages the presences are
// interpolated equal-power (sqrt of a smoothstep-weighted sum of squares) so a fade-out + fade-in pair keeps the loudness constant.
//
// The scheduler is clock-agnostic: pump(now) schedules every note on the AudioContext clock up to now + lookahead and is the only entry point
// that advances time, so the engine renders identically in an OfflineAudioContext and can be driven by a mock in unit tests. All randomness
// comes from one seeded generator (mulberry32); the melodic motifs come from a second, fixed-seed generator so the "theme" is recognisable.
const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
const midi = (n) => 440 * Math.pow(2, (n - 69) / 12);
const smooth = (x) => { x = clamp(x, 0, 1); return x * x * (3 - 2 * x); };
export function mulberry32(a) {
  return function () { a |= 0; a = (a + 0x6D2B79F5) | 0; let t = Math.imul(a ^ (a >>> 15), 1 | a); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
}

export const NSTAGE = 10;
const LONG = 90;   // nominal length of a held chord voice (s); it is cut short by _relHeld() when the next chord starts
export const STAGE_NAMES = ['peaceful', 'wonder', 'unease', 'terror', 'country', 'continent', 'planet', 'solar', 'galaxy', 'universe'];
// presence of each instrument group at stage 0..9
export const PRES = {
  pad:    [1, .9, 0, 0, 0, 0, 0, 0, 0, 0],   box:   [1, .8, .35, 0, 0, 0, 0, 0, 0, 0],  bass:  [.8, .9, 0, 0, 0, 0, 0, 0, 0, 0],  shaker: [.6, .6, 0, 0, 0, 0, 0, 0, 0, 0],
  harp:   [0, .8, 0, 0, 0, 0, 0, 0, 0, 0],   str:   [0, .8, 0, 0, 0, 0, 0, 0, 0, 0],   rise:  [0, .7, 0, 0, 0, 0, 0, 0, 0, 0],  hand:   [0, .7, 0, 0, 0, 0, 0, 0, 0, 0],
  dpad:   [0, 0, 1, .5, 0, 0, 0, 0, 0, 0],   drone: [0, 0, .9, 1, .3, .4, .3, 1, .5, .6], heart: [0, 0, .8, .9, 0, 0, 0, 0, 0, 0], stab:   [0, 0, .8, .3, 0, 0, 0, 0, 0, 0],
  spad:   [0, 0, 0, 1, 0, 0, 0, 0, 0, 0],    hat:   [0, 0, 0, .8, 0, 0, 0, 0, 0, 0],  arp:   [0, 0, 0, 1, 0, 0, 0, 0, 0, 0],  brass:  [0, 0, 0, .9, .7, 1, .9, 1, .9, 1],
  taiko:  [0, 0, 0, 1, .7, .8, .8, .9, .9, 1], cpad: [0, 0, 0, 0, 1, 1, 1, 1, 1, 1],   bell:  [0, 0, 0, 0, .25, .2, .3, .5, .3, .25], sub: [0, 0, 0, 0, .5, .8, .45, .8, .6, .8],
  choir:  [0, 0, 0, 0, .15, .3, .9, .3, .7, 1], shim: [0, 0, 0, 0, 0, 0, .15, .25, .5, .5],
  braam:  [0, 0, .3, 1, .6, .8, .7, .8, .9, 1], pulse: [0, 0, .25, 1, .4, .6, .5, .7, .7, .9],   // the monster-movie low end: distorted low-brass blasts and a sub pulse that grow with the hero
};
export const GROUPS = Object.keys(PRES).concat(['dperc', 'dtens']);   // dperc / dtens = the danger layer (percussion, tension bed)
const AMB = [1, .55, .12, 0, 0, 0, 0, 0, 0, 0];                       // city ambience bed: loud when small, gone by terror
const BPM = [76, 84, 66, 96, 72, 60, 54, 46, 50, 46];
export const STAGE_DB = [0, 0, -2.5, -5.5, 2, 1.5, -1.5, -2, -2, -2];   // per-stage loudness trim in dB: measured offline (RMS of a 30 s render per stage through the game's output chain)
export const setStageTrim = (a) => { for (let i = 0; i < NSTAGE; i++) STAGE_DB[i] = a[i] || 0; };
const rowAt = (row, s) => { const i = clamp(Math.floor(s), 0, NSTAGE - 2), f = smooth(s - i), a = row[i], b = row[i + 1]; return Math.sqrt((1 - f) * a * a + f * b * b); };
export const presence = (group, s) => rowAt(PRES[group], s);
export const ambPresence = (s) => rowAt(AMB, s);
export const bpmAt = (s, dg = 0) => {
  const i = clamp(Math.floor(s), 0, NSTAGE - 2), f = clamp(s - i, 0, 1); let b = BPM[i] + (BPM[i + 1] - BPM[i]) * f;
  if (s > 2.5 && s < 3.5) b += 20 * dg * (1 - Math.abs(s - 3) * 2);   // the terror stage speeds up with the danger level
  return b;
};

// ---- state machine (pure functions, unit-tested) ----
// stage membership of the four generators (equal-power interpolated like the group presences)
const FAM_NAMES = ['maj', 'phr', 'min', 'cos'];
const FAM_ROW = { maj: [1, 1, 0, 0, 0, 0, 0, 0, 0, 0], phr: [0, 0, 1, 0, 0, 0, 0, 0, 0, 0], min: [0, 0, 0, 1, 0, 0, 0, 0, 0, 0], cos: [0, 0, 0, 0, 1, 1, 1, 1, 1, 1] };
export const SLEW_S = 5.5, HOLD_S = 2.5, D_ATK = 1.5, D_REL = 7;
export function stepStage(st, dt) {          // st = { s, target, cand, candT }: chase the integer target at <= 1 stage per SLEW_S seconds
  const d = st.target - st.s; if (d !== 0) { const m = dt / SLEW_S; st.s = Math.abs(d) <= m ? st.target : st.s + Math.sign(d) * m; } return st.s;
}
export function proposeStage(st, stage, dt) { // hysteresis: going up is accepted immediately, going down only after HOLD_S seconds of agreement
  stage = clamp(stage | 0, 0, NSTAGE - 1);
  if (stage >= st.target) { st.target = stage; st.cand = stage; st.candT = 0; return; }
  if (st.cand !== stage) { st.cand = stage; st.candT = 0; }
  st.candT += dt; if (st.candT >= HOLD_S) { st.target = stage; st.candT = 0; }
}
export function stepDanger(dg, target, dt) { return target > dg ? Math.min(target, dg + dt / D_ATK) : Math.max(target, dg - dt / D_REL); }

// ---- harmony ----
const C = (r, t) => ({ r, t });             // root midi note + chord tones (semitones above the root)
const CH = { C: C(48, [0, 4, 7, 11, 14]), F: C(53, [0, 4, 7, 11, 14]), Am: C(57, [0, 3, 7, 10, 14]), G: C(55, [0, 4, 7, 9, 14]), Em: C(52, [0, 3, 7, 10]), D: C(50, [0, 4, 7, 14]) };
const PROG_MAJ = [[CH.C, CH.F, CH.Am, CH.G], [CH.C, CH.Em, CH.F, CH.G], [CH.F, CH.C, CH.D, CH.G], [CH.Am, CH.F, CH.C, CH.G], [CH.C, CH.D, CH.F, CH.C], [CH.F, CH.G, CH.C, CH.Am]];
const PH = { Am: C(57, [0, 3, 7, 12]), Bb: C(58, [0, 4, 7, 12]), F: C(53, [0, 4, 7, 12]), Gm: C(55, [0, 3, 7, 12]), Dm: C(50, [0, 3, 7, 12]), E: C(52, [0, 4, 7, 12]) };
const PROG_PHR = [[PH.Am, PH.Bb, PH.Am, PH.Gm], [PH.Am, PH.Bb, PH.F, PH.E], [PH.Dm, PH.Am, PH.Bb, PH.Am]];
// the original track: Am F C G, absolute notes [45,52,57,60] [41,48,53,57] [48,55,60,64] [43,50,55,59]
const T3 = [C(45, [0, 7, 12, 15]), C(41, [0, 7, 12, 16]), C(48, [0, 7, 12, 16]), C(43, [0, 7, 12, 16])];
const ARP3 = [0, 3, 5, 7, 10, 12, 15, 19];
const PENT = [0, 2, 4, 7, 9], PHRY = [0, 1, 3, 5, 7, 8, 10];
// cosmic colours (index = hero tier - 1): root note, scale, chord shapes (semitones above root), pad wave / filter / envelope, bell chance, bars per chord
const CT = [
  { name: 'country',   r: 38, sc: [0, 2, 4, 5, 7, 9, 10], ch: [[0, 7, 12, 19], [0, 7, 12, 16], [5, 12, 17, 24], [-2, 5, 10, 17]], w: 'sawtooth', lp: 1100, att: 2.2, rel: 3.2, g: .05,  bell: .25, bars: 4 },
  { name: 'continent', r: 41, sc: [0, 2, 4, 6, 7, 9, 11], ch: [[0, 7, 12, 16], [0, 7, 14, 19], [-5, 2, 7, 14], [4, 11, 16, 23]],   w: 'sawtooth', lp: 900,  att: 3,   rel: 3.5, g: .05,  bell: .2,  bars: 4 },
  { name: 'planet',    r: 40, sc: [0, 2, 4, 6, 7, 9, 11], ch: [[0, 7, 11, 16, 19], [2, 9, 14, 18, 21], [-3, 4, 9, 16], [0, 4, 11, 14, 18]], w: 'sine', lp: 2400, att: 3.5, rel: 4, g: .06, bell: .45, bars: 4 },
  { name: 'solar',     r: 36, sc: [0, 2, 4, 6, 8, 10],    ch: [[0, 7, 14, 21], [0, 6, 14, 20], [0, 7, 12, 19]],                 w: 'sine',     lp: 2000, att: 4,   rel: 5,   g: .045, bell: .7,  bars: 2 },
  { name: 'galaxy',    r: 43, sc: [0, 2, 4, 7, 9, 11],    ch: [[0, 7, 12, 16, 23], [0, 5, 12, 19, 24], [-5, 4, 11, 16, 23]],    w: 'sine',     lp: 2800, att: 5,   rel: 6,   g: .055, bell: .35, bars: 4 },
  { name: 'universe',  r: 34, sc: [0, 2, 4, 7, 9],        ch: [[0, 7, 12, 19, 24], [0, 7, 16, 23, 28], [-7, 0, 7, 12, 19]],     w: 'sine',     lp: 3200, att: 6,   rel: 7,   g: .055, bell: .3,  bars: 4 },
];

export class MusicEngine {
  // core = { ctx, bus (destination node), verb (optional shared convolver), noiseBuf }
  constructor(core, o = {}) {
    this.core = core; this.ctx = core.ctx; this.noiseBuf = core.noiseBuf; this.brownBuf = core.brownBuf || core.noiseBuf; this.lastBraam = -99; this.dgPrev = 0; this.arpIn = null; this.shelf = null; this.lite = !!o.lite; this.cap = o.cap || (this.lite ? 44 : 80);
    this.rng = mulberry32((o.seed === undefined ? 20250611 : o.seed) >>> 0);
    this.st = { s: 0, target: 0, cand: 0, candT: 0 }; this.dg = 0; this.dgT = 0; this.tier = 0; this.form = 0; this.mood = 'day'; this.sceneSet = false; this.tScene = undefined;
    this.mute = false; this.live = 0; this.stats = { notes: 0, skipped: 0, maxLive: 0, chords: 0 }; this.trim = 1;
    this.W = {}; this.gl = {}; for (const g of GROUPS) { this.W[g] = 0; this.gl[g] = 0; }
    this.tPump = null; this.tNext = 0; this.k = 0; this.sd = 60 / BPM[0] / 4; this.bpm = BPM[0]; this.mode = 'maj'; this.pumpOn = false;
    this.fams = FAM_NAMES.map((n) => ({ name: n, row: FAM_ROW[n], w: 0, chord: null, cbLeft: 0, chStep: 0, chordN: 0, plan: [], planI: 0, prog: null, progI: 0, lastMotif: -1, timbre: 0, riseI: 0, held: [] }));
    this.motifs = null; this.lastStab = -99; this.spadF = null; this.noteLog = null;
    this.amb = null; this.aw = 1; this.ambOffT = 0; this.ambT = { bird: 0, cricket: 0, gull: 0 };
    this.out = null; this.G = {}; this.sends = []; this.echoNodes = []; this.spaceNodes = []; this.spaceIn = null; this.spaceSend = []; this.t0 = 0; this.vin = null; this.vfade = null;
  }

  // ---------- graph ----------
  start(now) {
    if (this.out) return; const c = this.ctx, core = this.core; this.t0 = now; this.pumpOn = true;
    this.out = c.createGain(); this.out.gain.setValueAtTime(0.0001, now); this.out.gain.linearRampToValueAtTime(1, now + 2.5); this.out.connect(core.bus);
    this.mix = c.createGain(); this.shelf = c.createBiquadFilter(); this.shelf.type = 'lowshelf'; this.shelf.frequency.value = 120; this.shelf.gain.value = 3; this.mix.connect(this.shelf); this.shelf.connect(this.out);
    if (core.verb) { this.vin = c.createGain(); this.vin.gain.value = 0.5; this.vfade = c.createGain(); this.vfade.gain.setValueAtTime(0.0001, now); this.vfade.gain.linearRampToValueAtTime(1, now + 2.5); this.vin.connect(this.vfade); this.vfade.connect(core.verb); }
    for (const g of GROUPS) { const n = c.createGain(); n.gain.value = 0; n.connect(this.mix); this.G[g] = n; }
    this.arpIn = c.createBiquadFilter(); this.arpIn.type = 'lowpass'; this.arpIn.frequency.value = 900; this.arpIn.Q.value = 1.4; this.arpIn.connect(this.G.arp);   // low spiccato strings: the filter opens with the danger
    // small-speaker presence: the low groups also feed a saturator; its harmonics (200 Hz - 1.7 kHz) carry the weight where a phone cannot play the fundamentals
    { const hin = c.createGain(), hx = c.createWaveShaper(), hh = c.createBiquadFilter(), hl = c.createBiquadFilter(), hg = c.createGain(), cv = new Float32Array(257); for (let i = 0; i < 257; i++) { const x = i / 128 - 1; cv[i] = Math.tanh(3 * x + 1.4 * x * x); } hx.curve = cv;
      hin.gain.value = 4; hh.type = 'highpass'; hh.frequency.value = 190; hl.type = 'lowpass'; hl.frequency.value = 1700; hg.gain.value = 0.3; hin.connect(hx); hx.connect(hh); hh.connect(hl); hl.connect(hg); hg.connect(this.mix); this.echoNodes.push(hin, hx, hh, hl, hg);
      for (const k of ['sub', 'pulse', 'taiko', 'braam', 'drone', 'heart', 'dperc']) this.G[k].connect(hin); }
    // airy echo (feedback delay) shared by the melodic groups
    const ein = c.createGain(), ed = c.createDelay(1.5), ef = c.createBiquadFilter(), efb = c.createGain(), eo = c.createGain();
    ed.delayTime.value = 0.56; ef.type = 'lowpass'; ef.frequency.value = 2600; efb.gain.value = 0.36; eo.gain.value = 0.5;
    ein.connect(ed); ed.connect(ef); ef.connect(efb); efb.connect(ed); ef.connect(eo); eo.connect(this.mix); this.echoIn = ein; this.echoNodes.push(ein, ed, ef, efb, eo);
    // sends per group: [echo, shared reverb, long "space" wash (cosmic)]
    const SENDS = { box: [.35, .25, 0], harp: [.3, .25, 0], rise: [.5, .3, 0], bell: [.25, .5, .7], shim: [.2, .6, .9], choir: [.1, .5, .9], stab: [.1, .7, .2], cpad: [0, .35, .8], str: [0, .2, 0], pad: [0, .2, 0], dpad: [0, .3, .2], brass: [0, .3, .3], dtens: [0, .4, .2], drone: [0, .1, .25], sub: [0, 0, .1], braam: [0, .45, .4], taiko: [0, .25, .3], arp: [0, .2, 0] };
    for (const g in SENDS) { const [e, v, sp] = SENDS[g]; if (e) this._send(this.G[g], this.echoIn, e); if (v && this.vin) this._send(this.G[g], this.vin, v); if (sp) this.spaceSend.push([this.G[g], sp]); }
    this.tPump = now; this.tNext = now + 0.12;
  }
  _send(from, to, amt) { const g = this.ctx.createGain(); g.gain.value = amt; from.connect(g); g.connect(to); this.sends.push(g); }
  _spaceOn() { // built lazily the first time a cosmic stage is approached: three feedback delays of unequal length = a long washy tail
    if (this.spaceIn) return; const c = this.ctx, si = (this.spaceIn = c.createGain()), o = c.createGain(); o.gain.value = 0.55; o.connect(this.mix); this.spaceNodes.push(si, o);
    for (const [dt, fb] of [[0.53, 0.64], [0.71, 0.6], [0.97, 0.56]]) {
      const d = c.createDelay(2), lp = c.createBiquadFilter(), g = c.createGain(); lp.type = 'lowpass'; lp.frequency.value = 3200; d.delayTime.value = dt; g.gain.value = fb;
      si.connect(d); d.connect(lp); lp.connect(g); g.connect(d); lp.connect(o); this.spaceNodes.push(d, lp, g);
    }
    for (const [g, a] of this.spaceSend) this._send(g, si, a);
  }
  stop(now) { // fade out over ~0.8 s; the owner calls dispose() a little later
    if (!this.out) return; this.pumpOn = false; const e = clamp((now - this.t0) / 2.5, 0.0001, 1);
    for (const n of [this.out, this.vfade]) { if (!n) continue; const p = n.gain; p.cancelScheduledValues(now); p.setValueAtTime(e, now); p.linearRampToValueAtTime(0.0001, now + 0.8); }
  }
  dispose() {
    if (!this.out) return; this.pumpOn = false; this._ambOff(); const now = this.ctx.currentTime;
    for (const F of this.fams) { for (const v of F.held) { try { v.osc.stop(now); } catch (e) { /* not started / already stopped */ } } F.held.length = 0; }
    const all = [this.out, this.mix, this.shelf, this.arpIn, this.vin, this.vfade, ...Object.values(this.G), ...this.sends, ...this.echoNodes, ...this.spaceNodes];
    for (const n of all) { if (n) { try { n.disconnect(); } catch (e) { /* already gone */ } } }
    this.out = null; this.G = {}; this.sends = []; this.echoNodes = []; this.spaceNodes = []; this.spaceIn = null; this.spaceSend = []; this.shelf = null; this.arpIn = null;
  }

  // ---------- scene input (called every frame by the game) ----------
  setScene(sc, now) {
    if (!sc) return; const dt = this.tScene === undefined ? 0 : clamp(now - this.tScene, 0, 1); this.tScene = now;
    const stage = clamp(sc.stage | 0, 0, NSTAGE - 1);
    if (!this.sceneSet) { this.sceneSet = true; this.st.s = this.st.target = this.st.cand = stage; this.dg = clamp(sc.danger || 0, 0, 1); }
    proposeStage(this.st, stage, dt); this.dgT = clamp(sc.danger || 0, 0, 1); this.tier = sc.tier | 0; this.form = sc.form | 0; if (sc.mood) this.mood = sc.mood;
  }

  // ---------- voices ----------
  _src() { if (this.mute || this.live >= this.cap) { this.stats.skipped++; return false; } this.live++; if (this.live > this.stats.maxLive) this.stats.maxLive = this.live; return true; }
  _end(node, extra, bus) { node._dmKeep = 1;   /* the score's notes are not a cut-scene's sound (Audio.cutStop) */   // free the voice's nodes when it ends; `bus` (a per-chord helper node) is released when its last voice is gone
    node.onended = () => {
      this.live--; try { node.disconnect(); } catch (e) { /* gone */ } if (extra) for (const x of extra) { try { x.disconnect(); } catch (e) { /* gone */ } }
      if (bus && --bus._n <= 0 && bus._sealed) this._free(bus);
    };
  }
  bus(dst, f, q = 0.5) { const fl = this.ctx.createBiquadFilter(); fl.type = 'lowpass'; fl.frequency.value = f; fl.Q.value = q; fl.connect(dst); fl._n = 0; fl._sealed = false; fl._x = null; return fl; }
  rawBus(extra) { const g = this.ctx.createGain(); g._n = 0; g._sealed = false; g._x = extra || null; return g; }
  seal(bus) { bus._sealed = true; if (bus._n <= 0) this._free(bus); }
  _free(bus) { try { bus.disconnect(); } catch (e) { /* gone */ } if (bus._x) for (const x of bus._x) { try { x.disconnect(); } catch (e) { /* gone */ } } bus._x = null; }
  // plucked / struck note: fast attack, exponential decay. o.p = extra partials [[ratio, gainMul, decayMul], ...], o.f1 = pitch glide target, o.det = detune cents
  pluck(dst, t, f, dur, g, type = 'sine', o = {}) {
    if (!this._src()) return; const c = this.ctx, osc = c.createOscillator(), gn = c.createGain(), a = o.att === undefined ? 0.004 : o.att;
    osc.type = type; osc.frequency.setValueAtTime(f, t); if (o.f1) osc.frequency.exponentialRampToValueAtTime(Math.max(10, o.f1), t + dur); if (o.det) osc.detune.value = o.det;
    gn.gain.setValueAtTime(0.0001, t); gn.gain.linearRampToValueAtTime(g, t + a); gn.gain.exponentialRampToValueAtTime(0.0001, t + dur);
    osc.connect(gn); gn.connect(dst); osc.start(t); osc.stop(t + dur + 0.04); this._end(osc, [gn], dst._n !== undefined ? dst : null); if (dst._n !== undefined) dst._n++; this.stats.notes++;
    if (o.p && !this.lite) for (const [r, gm, dm] of o.p) this.pluck(dst, t, f * r, dur * dm, g * gm, 'sine', { att: a, det: o.det });
  }
  // sustained voice: linear swell in, hold, linear release (pads, strings, drones)
  swell(dst, t, f, dur, g, type, att, rel, o = {}) {
    if (!this._src()) return; const c = this.ctx, osc = c.createOscillator(), gn = c.createGain(), t1 = t + (o.F ? LONG : dur); osc.type = type; osc.frequency.setValueAtTime(f, t); if (o.det) osc.detune.value = o.det;
    gn.gain.setValueAtTime(0.0001, t); gn.gain.linearRampToValueAtTime(g, t + att); gn.gain.setValueAtTime(g, Math.max(t + att, t1 - rel)); gn.gain.linearRampToValueAtTime(0.0001, t1);
    osc.connect(gn); gn.connect(dst); osc.start(t); osc.stop(t1 + 0.05); this._end(osc, [gn], dst._n !== undefined ? dst : null); if (dst._n !== undefined) dst._n++; this.stats.notes++;
    if (o.F) o.F.held.push({ osc, gn, t0: t, att, g, A: att });
  }
  // a chord's sustained voices live until the next chord of the same family starts; then they fade out over their own attack time (a symmetric cross-fade
  // that stays constant whatever the tempo did in between)
  _relHeld(F, t, mul = 1) {
    const h = F.held; for (let i = 0; i < h.length; i++) { const v = h[i], tf = Math.max(t, v.t0 + v.att), gp = v.gn.gain; gp.cancelScheduledValues(tf + 0.001); gp.setValueAtTime(v.g, tf); gp.linearRampToValueAtTime(0.0001, tf + v.A * mul); v.osc.stop(tf + v.A * mul + 0.05); } h.length = 0;
  }
  noise(dst, t, dur, type, f0, f1, q, g, att = 0.003) {
    if (!this._src()) return; const c = this.ctx, s = c.createBufferSource(), fl = c.createBiquadFilter(), gn = c.createGain(); s.buffer = this.noiseBuf; s.loop = true; fl.type = type; fl.frequency.setValueAtTime(f0, t);
    if (f1 !== f0) fl.frequency.exponentialRampToValueAtTime(Math.max(20, f1), t + dur); fl.Q.value = q;
    gn.gain.setValueAtTime(0.0001, t); gn.gain.linearRampToValueAtTime(g, t + att); gn.gain.exponentialRampToValueAtTime(0.0001, t + dur);
    s.connect(fl); fl.connect(gn); gn.connect(dst); s.start(t, this.rng() * 1.5); s.stop(t + dur + 0.04); this._end(s, [fl, gn], dst._n !== undefined ? dst : null); if (dst._n !== undefined) dst._n++; this.stats.notes++;
  }
  rr(a, b) { return a + (b - a) * this.rng(); }
  pickI(n) { return Math.floor(this.rng() * n); }

  // ---------- main pump: smooth the state, set the group gains, schedule every 16th step up to now + look ----------
  pump(now, look = 0.55) {
    if (!this.out || !this.pumpOn) return; const dt = this.tPump === null ? 0 : clamp(now - this.tPump, 0, 0.6); this.tPump = now; const st = this.st;
    stepStage(st, dt); this.dg = stepDanger(this.dg, this.dgT, dt); const s = st.s, dg = this.dg, W = this.W;
    const i = clamp(Math.floor(s), 0, NSTAGE - 2), f = clamp(s - i, 0, 1), trim = Math.pow(10, (STAGE_DB[i] + (STAGE_DB[i + 1] - STAGE_DB[i]) * f) / 20);
    for (let gi = 0; gi < GROUPS.length; gi++) {
      const g = GROUPS[gi]; let w;
      if (g === 'dperc') w = dg * (s < 2 ? 0.55 : s < 3.5 ? 0.9 : 0.5); else if (g === 'dtens') w = dg * (s < 3.5 ? 1 : 0.5); else w = presence(g, s);
      W[g] = w; const v = w * trim, last = this.gl[g];
      if (Math.abs(v - last) > 0.002 || (v === 0 && last !== 0)) { this.G[g].gain.setTargetAtTime(v, now, 0.07); this.gl[g] = v; }
    }
    this.trim = trim; this.aw = ambPresence(s); this._ambPump(now, dt);
    if (s > 3.15 && !this.spaceIn) this._spaceOn();
    if (this.spadF) this.spadF.frequency.setTargetAtTime(380 + 1800 * (0.5 + 0.5 * dg), now, 0.5);
    if (this.arpIn) this.arpIn.frequency.setTargetAtTime(700 + 1500 * dg, now, 0.4);
    if (dg > 0.6 && this.dgPrev <= 0.6 && W.braam > 0.1 && now - this.lastBraam > 9) this._braam(now + 0.05, this._root() - 12, 3.2, 1);   // the threat arrives: one low-brass blast
    this.dgPrev = dg;
    this.bpm = bpmAt(s, dg);
    if (this.tNext < now - 0.1) this.tNext = now + 0.05;         // fell behind (hidden tab, long stall): resync instead of firing a burst of stale notes
    let guard = 0; while (this.tNext < now + look && guard++ < 96) { this.sd = 60 / this.bpm / 4; this._step(this.tNext, this.k); this.tNext += this.sd; this.k++; }
  }

  // ---------- one 16th step ----------
  // Four "families" generate harmony / rhythm independently (maj, phr, min, cos); each runs while its stage membership is audible, so a stage change is a crossfade
  // between two live generators rather than a cut. The group weights (presence tables) decide how loud each instrument is.
  _step(t, k) {
    const p = k & 15, bar = k >> 4, W = this.W, s = this.st.s; let best = 0;
    for (const F of this.fams) {
      const w = rowAt(F.row, s); F.w = w;
      if (w <= 0.03) { if (F.chord) { this._relHeld(F, t, 1.5); F.chord = null; F.cbLeft = 0; F.plan.length = 0; F.planI = 0; } continue; }
      if (w > best) { best = w; this.mode = F.name; }
      this._famStep(F, t, p, bar);
    }
    if (W.dperc > 0.05) this._dperc(t, p);
    if (W.dtens > 0.05 && p === 0 && (bar & 1) === 0) this._dtens(t);
    if (W.bell > 0.03 && p === 0) this._bell(t);
    if (W.shim > 0.03 && (p & 3) === 0) this._shim(t);
  }
  _famStep(F, t, p, bar) {
    if (p === 0) {
      if (F.chord && F.cbLeft > 0 && F.name === 'cos' && F.chord.cos !== CT[this._ti()]) F.cbLeft = 0;       // tier changed: start the new colour on the next bar
      if (F.cbLeft <= 0) this._newChord(F, t); F.cbLeft--;
    } else if (!F.chord && (p & 3) === 0) { this._newChord(F, t); F.cbLeft = Math.max(1, F.cbLeft - 1); }   // family just woke up: start on the next beat, not at the next bar
    if (!F.chord) return; const W = this.W, name = F.name;
    while (F.planI < F.plan.length && F.plan[F.planI].at <= F.chStep) this._playPlan(t, F.plan[F.planI++], F);
    if (name === 'maj') {
      if (W.bass > 0.03) this._bass(t, p, F); if (W.shaker > 0.03) this._shaker(t, p); if (W.hand > 0.03) this._hand(t, p, bar); if (W.harp > 0.03) this._harp(t, p, F); if (W.rise > 0.03 && (p === 0 || p === 8)) this._rise(t, F);
    } else if (name === 'phr') {
      if (W.heart > 0.03) this._heart(t, p, bar, F); if (W.stab > 0.03 && p === 0) this._stab(t); if (W.pulse > 0.03) this._pulse(t, p, F);
      if (W.braam > 0.03 && F.chStep === 0 && F.chordN % 4 === 2) this._braam(t, F.chord.r - 24, 5, 0.6);
    } else if (name === 'min') {
      if (W.heart > 0.03) this._heart(t, p, bar, F); if (W.hat > 0.03 || W.arp > 0.03 || W.taiko > 0.03) this._drive(t, p, bar, F); if (W.brass > 0.03 && p === 0 && (bar & 1) === 0) this._brass(t, F);
      if (W.pulse > 0.03) this._pulse(t, p, F); if (W.braam > 0.03 && F.chStep === 0 && (F.chordN & 1 || this.dg > 0.3)) this._braam(t, F.chord.r - 12, 4 * 16 * this.sd * 0.8, 0.8);
    } else {
      if (W.taiko > 0.03) this._deepDrum(t, p, bar); if (W.brass > 0.03 && (F.chStep === 0 || F.chStep === 32)) this._brass(t, F);
      if (W.pulse > 0.03) this._pulse(t, p, F); if (W.braam > 0.03 && F.chStep === 0 && (F.chordN % 3 === 1 || this.dg > 0.4)) this._braam(t, F.chord.r - 12, 5.5, 0.9);
    }
    F.chStep++;
  }

  // ---------- chords ----------
  _ti() { const T = this.tier > 0 ? this.tier : Math.round(this.st.s) - 3; return clamp(T - 1, 0, 5); }
  _nextProg(F) { const bank = F.name === 'maj' ? PROG_MAJ : PROG_PHR; let i = this.pickI(bank.length); if (bank[i] === F.prog) i = (i + 1) % bank.length; F.prog = bank[i]; F.progI = 0; }
  _newChord(F, t) {
    const name = F.name, s = this.st.s, sd = this.sd, dg = this.dg, W = this.W; this._relHeld(F, t); F.chStep = 0; F.plan.length = 0; F.planI = 0; F.chordN++; this.stats.chords++;
    let bars = 2, ch;
    if (name === 'maj' || name === 'phr') { if (!F.prog || F.progI >= F.prog.length) this._nextProg(F); ch = F.prog[F.progI++]; bars = name === 'maj' ? 2 : 4; }
    else if (name === 'min') { ch = T3[F.progI++ % 4]; bars = 4; }
    else { const T = CT[this._ti()]; bars = T.bars; ch = { r: T.r, t: T.ch[this.pickI(T.ch.length)], cos: T }; }
    F.chord = ch; F.cbLeft = bars; const dur = bars * 16 * sd;
    if (name === 'maj') {
      if (W.pad > 0.03) {   // warm pad: detuned triangle pairs through a lowpass + soft root
        const fb = this.bus(this.G.pad, 1500); for (const n of this._voice(ch, 52, 72)) { this.swell(fb, t, midi(n), 0, 0.05, 'triangle', 1.8, 0, { det: -4, F }); if (!this.lite) this.swell(fb, t, midi(n), 0, 0.05, 'triangle', 1.8, 0, { det: 4, F }); }
        this.swell(fb, t, midi(ch.r - 12), 0, 0.09, 'sine', 1.8, 0, { F }); this.seal(fb);
      }
      if (W.str > 0.03) { const fb = this.bus(this.G.str, 1300); for (const n of this._voice(ch, 55, 79)) { this.swell(fb, t, midi(n), 0, 0.03, 'sawtooth', 1.4, 0, { det: -7, F }); if (!this.lite) this.swell(fb, t, midi(n), 0, 0.03, 'sawtooth', 1.4, 0, { det: 7, F }); } this.seal(fb); }
      this._planMotif(F, ch, bars, s);
    } else if (name === 'phr') {
      if (W.dpad > 0.03) { const fb = this.bus(this.G.dpad, 520, 1.2); for (const n of [ch.r - 12, ch.r - 5, ch.r + ch.t[1] - 12, ch.r + 7]) { this.swell(fb, t, midi(n), 0, 0.055, 'sawtooth', 2.6, 0, { det: -6, F }); this.swell(fb, t, midi(n), 0, 0.04, 'triangle', 2.6, 0, { det: 5, F }); } this.seal(fb); }
      if (W.drone > 0.03) { const fb = this.bus(this.G.drone, 170, 0.7); this.swell(fb, t, midi(33), 0, 0.2, 'sine', 3, 0, { F }); this.swell(fb, t, midi(33) * 1.006, 0, 0.12, 'sawtooth', 3, 0, { F }); this.seal(fb); }
      this._planMotif(F, ch, bars, s);
    } else if (name === 'min') {
      // the original monster track: saw pad (lowpass opens with the danger), sub root; kick / hats / arps come from _heart / _drive
      if (W.spad > 0.03) {
        const fb = this.bus(this.G.spad, 380 + 1800 * (0.5 + 0.5 * dg), 2); this.spadF = fb; const abs = [ch.r, ch.r + 7, ch.r + 12, ch.r + ch.t[3]];
        for (let i = 0; i < 6; i++) this.swell(fb, t, midi(abs[i % 4] + (i > 3 ? -12 : 0)), 0, i < 4 ? 0.035 : 0.09, i < 4 ? 'sawtooth' : 'sine', 0.8, 0, { det: (i % 2 ? 1 : -1) * (6 + i * 2), F });
        this.seal(fb);
      }
      if (W.drone > 0.03) this.swell(this.G.drone, t, midi(ch.r - 12), 3.5, 0.2, 'sine', 0.2, 3);
      if (W.dpad > 0.03) { const fb = this.bus(this.G.dpad, 480, 1.2); for (const n of [ch.r - 12, ch.r - 5]) this.swell(fb, t, midi(n), 0, 0.05, 'sawtooth', 2, 0, { det: 5, F }); this.seal(fb); }
    } else {
      const T = ch.cos, notes = ch.t.map((i) => ch.r + i);
      if (W.cpad > 0.03) {
        const fb = this.bus(this.G.cpad, T.lp, 0.6);
        for (const n of notes) { this.swell(fb, t, midi(n), 0, T.g, T.w, T.att, 0, { det: -5, F }); if (!this.lite) this.swell(fb, t, midi(n), 0, T.g * 0.8, T.w === 'sine' ? 'triangle' : T.w, T.att, 0, { det: 6, F }); }
        this.seal(fb);
      }
      if (W.sub > 0.03) this.swell(this.G.sub, t, midi(T.r - 24), 0, 0.16, 'sine', T.att, 0, { F });
      if (W.drone > 0.03 && T.name === 'solar') { const fb = this.bus(this.G.drone, 120, 0.8); this.swell(fb, t, midi(T.r - 12), 0, 0.2, 'sawtooth', T.att, 0, { det: -3, F }); this.swell(fb, t, midi(T.r - 12), 0, 0.2, 'sawtooth', T.att, 0, { det: 3, F }); this.seal(fb); }
      if (W.choir > 0.03) this._choir(F, t, notes);
      if (W.box > 0.03) this._planMotif(F, ch, bars, s);
    }
  }
  _voice(ch, lo, hi) { // close voicing of up to four chord tones inside [lo, hi] with a seeded inversion
    const out = [], inv = this.pickI(ch.t.length > 3 ? 4 : 3);
    for (let i = 0; i < ch.t.length && out.length < 4; i++) { let n = ch.r + ch.t[(i + inv) % ch.t.length]; while (n < lo) n += 12; while (n > hi) n -= 12; out.push(n); } return out;
  }

  // ---------- melody (music box / kalimba / soft bell) ----------
  _motifs() { // ten rhythmic cells with melodic contours, fixed seed: the "theme" of the game
    if (this.motifs) return this.motifs; const r = mulberry32(777), bank = [], slots = [2, 3, 4, 6, 8, 10, 12];
    for (let m = 0; m < 10; m++) {
      const n = 3 + Math.floor(r() * 3), pos = [0]; for (let i = 1; i < n; i++) { let q, guard = 0; do { q = slots[Math.floor(r() * slots.length)]; } while (pos.includes(q) && guard++ < 20); if (!pos.includes(q)) pos.push(q); }
      pos.sort((a, b) => a - b); const steps = []; let c = 0; for (let i = 0; i < pos.length; i++) { c += Math.floor(r() * 5) - 2; steps.push(c); } bank.push({ pos, steps });
    }
    return (this.motifs = bank);
  }
  _planMotif(F, ch, bars, s) {
    const W = this.W; if (W.box < 0.03) return; const phr = F.name === 'phr', cos = F.name === 'cos', ct = cos ? ch.cos : null;
    if (this.rng() < (phr || cos ? 0.45 : s < 0.6 ? 0.22 : 0.1)) return;                      // plenty of silence: some chords carry no melody
    const scale = phr ? PHRY : cos ? ct.sc : PENT, root = phr ? 57 : cos ? ct.r + 24 : 60, pool = [];
    for (let o = 0; o < 3; o++) for (const d of scale) pool.push(root + 12 + 12 * o + d);
    for (const i of ch.t) { const n = ch.r + i + 12 * (cos ? 2 : 1); if (!pool.includes(n) && n > root + 8) pool.push(n); } pool.sort((a, b) => a - b);
    const bank = this._motifs(); let mi, guard = 0; do { mi = this.pickI(bank.length); } while (mi === F.lastMotif && guard++ < 10); F.lastMotif = mi; const m = bank[mi];
    let base = Math.floor(pool.length * (0.25 + 0.3 * this.rng())); const tones = ch.t.map((i) => ch.r + i);
    for (let j = 0; j < 8; j++) { const q = Math.min(pool.length - 1, base + j); if (tones.some((x) => ((x - pool[q]) % 12 + 12) % 12 === 0)) { base = q; break; } } // start on a chord tone
    const slow = phr ? 2 : 1, g = phr ? 0.5 : 0.8, add = (at, idx, v) => { F.plan.push({ at: at * slow, n: pool[clamp(idx, 0, pool.length - 1)], v }); };
    for (let i = 0; i < m.pos.length; i++) add(m.pos[i], base + m.steps[i], (m.pos[i] % 8 === 0 ? 1 : 0.7) * g);
    if (bars >= 2 && this.rng() < 0.55) {                                                      // answer phrase: inverted or reversed contour
      const inv = this.rng() < 0.5, n = m.pos.length, last = m.steps[n - 1];
      for (let i = 0; i < n; i++) add(16 + m.pos[i], base + (inv ? -m.steps[i] : m.steps[n - 1 - i] - last + m.steps[0]), (m.pos[i] % 8 === 0 ? 0.8 : 0.55) * g);
    }
    F.plan.sort((a, b) => a.at - b.at);
    if (F.chordN % 8 === 0) F.timbre = (F.timbre + 1) % 3;                                    // box -> kalimba -> soft bell every 8 chords
  }
  _playPlan(t, e, F) {
    if (this.live > this.cap - 6) return; const g = this.G.box, f = midi(e.n), det = F.name === 'phr' ? -22 : 0, v = e.v, tm = F.name === 'cos' ? 2 : F.timbre;
    if (this.noteLog) this.noteLog.push(e.n);
    if (tm === 0) this.pluck(g, t, f, 1.5, 0.2 * v, 'sine', { det, p: [[4, 0.3, 0.28]] });                                    // music box
    else if (tm === 1) this.pluck(g, t, f, 1.1, 0.2 * v, 'triangle', { det, p: [[5.99, 0.14, 0.12]] });                       // kalimba
    else this.pluck(g, t, f, 2.2, 0.17 * v, 'sine', { det, p: [[3.5, 0.2, 0.15]] });                                           // soft bell
  }

  // ---------- rhythm / bass (stages 0..1) ----------
  _bass(t, p, F) {
    const ch = F.chord, g = this.G.bass, root = ch.r - 12;
    if (p === 0) this.pluck(g, t, midi(root), 0.9, 0.34, 'sine', { att: 0.01, p: [[2, 0.18, 0.5]] });
    else if (p === 8 && this.rng() < 0.55) this.pluck(g, t, midi(root + (this.rng() < 0.5 ? 7 : 0)), 0.7, 0.24, 'sine', { att: 0.01 });
    else if (this.W.harp > 0.1 && (p === 6 || p === 14) && this.rng() < 0.45) this.pluck(g, t, midi(root + 12), 0.4, 0.12, 'sine', { att: 0.01 });
  }
  _shaker(t, p) {
    const A = [0.9, 0, 0.3, 0, 0.6, 0, 0.3, 0.2, 0.8, 0, 0.3, 0, 0.6, 0, 0.3, 0.2][p];
    if (!A || (this.lite && A < 0.5)) { if (!this.lite && this.W.hand > 0.2 && (p & 1) && this.rng() < 0.25) this.noise(this.G.shaker, t, 0.03, 'bandpass', 7000, 7000, 1.5, 0.012); return; }
    this.noise(this.G.shaker, t, 0.05 + 0.03 * A, 'bandpass', 6200, 5200, 1.2, 0.06 * A);
  }
  _hand(t, p, bar) { // light hand drums (conga-ish): alternating low / high hits
    const pat = (bar >> 1) & 1 ? [0, 3, 6, 10, 12] : [0, 3, 6, 8, 11, 14], i = pat.indexOf(p); if (i < 0) return;
    if (this.lite && i % 2) return; const lo = i % 2 === 0, v = [0.8, 0.45, 0.6, 0.7, 0.4, 0.55][i] || 0.5, g = this.G.hand;
    this.pluck(g, t, lo ? 175 : 265, 0.11, 0.2 * v, 'sine', { f1: lo ? 112 : 190, att: 0.003 }); this.noise(g, t, 0.05, 'bandpass', 1900, 1500, 1.3, 0.05 * v);
  }
  _harp(t, p, F) { // short rising arpeggio of chord tones
    if (!(p === 0 || p === 8) || this.rng() > (p === 0 ? 0.6 : 0.3)) return;
    const ch = F.chord, n = 4 + this.pickI(3), tones = ch.t.map((i) => ch.r + 12 + i), q = this.pickI(2);
    for (let i = 0; i < n; i++) { const idx = q + i, note = tones[idx % tones.length] + 12 * Math.floor(idx / tones.length); this.pluck(this.G.harp, t + i * this.sd, midi(note), 1.5, 0.12 * (1 - i * 0.07), 'triangle', i < 3 ? { p: [[2, 0.3, 0.5]] } : undefined); }
  }
  _rise(t, F) { // a slow rising pentatonic line (ten notes, then a rest): the "wonder" gesture
    const i = F.riseI++; if (i > 9) { if (i > 11) F.riseI = 0; return; }
    this.pluck(this.G.rise, t, midi(64 + PENT[i % 5] + 12 * Math.floor(i / 5)), 1.8, 0.13, 'sine', { att: 0.08, p: [[2, 0.2, 0.6]] });
  }

  // ---------- stage 2 / 3 rhythm ----------
  _heart(t, p, bar, F) {
    const g = this.G.heart;
    if (F.name === 'min') {   // the original kick pattern (eighth index over two bars: 0 and 6, plus 8 and 14 when intense)
      if (p & 1) return; const e = (p >> 1) + 8 * (bar & 1), I = 0.5 + 0.5 * this.dg;
      if (e === 0 || e === 6 || (I > 0.55 && (e === 8 || e === 14))) this._kick(g, t, 0.8 * (0.5 + I * 0.5), 118, 0.5);
      return;
    }
    if (p !== 0 && p !== 8) return;   // lub-dub once per half bar
    const u = 0.6 + 0.3 * this.dg; this._kick(g, t, 0.55 * u, 84, 0.34); this._kick(g, t + 0.2, 0.38 * u, 74, 0.3);
  }
  _stab(t) { // a sparse glassy dissonance (minor second + fifth) with a low thud and a breath of noise
    if (t - this.lastStab < 6.5 || this.rng() > 0.2) return; this.lastStab = t; const g = this.G.stab, b = 69 + this.pickI(3) * 2;
    this.pluck(g, t, midi(b), 2.4, 0.06, 'sine', { att: 0.01, p: [[1.0595, 0.9, 1], [1.5, 0.5, 0.8]] }); this.pluck(g, t, midi(b - 24), 0.7, 0.25, 'sine', { f1: midi(b - 36), att: 0.01 }); this.noise(g, t, 1.0, 'bandpass', 2400, 3600, 1.4, 0.03, 0.5);
  }
  _drive(t, p, bar, F) { // the original hats / arps + taiko
    const ch = F.chord, I = 0.5 + 0.5 * this.dg, e = (p >> 1) + 8 * (bar & 1), half = !(p & 1), W = this.W;
    if (W.hat > 0.03 && half && I > 0.35 && (e & 3) === 2) this.noise(this.G.hat, t, 0.08, 'highpass', 7000, 9000, 0.5, 0.12 * I, 0.002);
    if (W.arp > 0.03 && (this.lite ? (p & 3) === 0 || p === 6 || p === 14 : half || I > 0.75)) {   // low spiccato strings (cellos / basses): a driving ostinato on the chord root, octave and fifth
      const pat = [0, 0, 12, 0, 7, 0, 12, 0, 0, 0, 12, 0, 7, 0, 15, 12], n = ch.r + pat[p], acc = (p & 3) === 0 ? 1 : 0.7, d = this.sd * 1.7;
      for (const det of this.lite || (p & 3) ? [0] : [-7, 7]) this.pluck(this.arpIn, t, midi(n), this.lite ? d * 0.75 : d, (0.1 + I * 0.07) * acc, 'sawtooth', { att: 0.006, det });
    }
    if (W.taiko > 0.03 && (p === 0 || p === 10 || (p === 6 && I > 0.6) || (p === 12 && I > 0.7) || (p === 14 && I > 0.85))) this._taiko(this.G.taiko, t, p === 0 ? 1 : 0.7, p === 0);
  }
  // ---------- drums with real weight: pitch-dropping body + octave + skin slap + low air ----------
  _kick(g, t, v, f = 110, dur = 0.45) {
    this.pluck(g, t, f, dur, v, 'sine', { f1: 33, att: 0.003 }); this.pluck(g, t, f * 1.9, dur * 0.45, v * 0.35, 'triangle', { f1: 60, att: 0.002 });
    if (!this.lite) this.noise(g, t, 0.05, 'lowpass', 1800, 300, 0.7, v * 0.25, 0.001);
  }
  _taiko(g, t, v, deep) {
    const f = deep ? 132 : 165, d = deep ? 0.9 : 0.5;
    this.pluck(g, t, f, d, 0.6 * v, 'sine', { f1: deep ? 40 : 58, att: 0.003 }); if (!this.lite) this.pluck(g, t, f * 1.52, d * 0.5, 0.28 * v, 'sine', { f1: f * 0.7, att: 0.003 });
    this.noise(g, t, 0.12, 'bandpass', 1300, 500, 0.8, 0.22 * v, 0.002); if (deep) this._low(g, t, d * 0.8, 320, 70, 0.3 * v);
  }
  _low(dst, t, dur, f0, f1, g) {   // brown-noise thump (the air a big drum moves)
    if (this.lite || !this._src()) return; const c = this.ctx, s = c.createBufferSource(), fl = c.createBiquadFilter(), gn = c.createGain(); s.buffer = this.brownBuf; s.loop = true; fl.type = 'lowpass'; fl.frequency.setValueAtTime(f0, t); fl.frequency.exponentialRampToValueAtTime(Math.max(20, f1), t + dur);
    gn.gain.setValueAtTime(0.0001, t); gn.gain.linearRampToValueAtTime(g, t + 0.004); gn.gain.exponentialRampToValueAtTime(0.0001, t + dur); s.connect(fl); fl.connect(gn); gn.connect(dst); s.start(t, this.rng() * 2); s.stop(t + dur + 0.04); this._end(s, [fl, gn], null); this.stats.notes++;
  }
  _root() { let F = null; for (const f of this.fams) if (f.chord && (!F || f.w > F.w)) F = f; return F ? F.chord.r : 45; }
  // sub pulse: the engine room under the terror stage, a slow giant heartbeat in the cosmic ones
  _pulse(t, p, F) {
    const g = this.G.pulse, ch = F.chord; let n = ch.r - 12; while (n < 28) n += 12; while (n > 40) n -= 12; const f = midi(n);
    if (F.name === 'min') { if (this.lite ? p & 3 : p & 1) return; const I = 0.5 + 0.5 * this.dg; this.pluck(g, t, f, this.sd * 1.8, (p & 7) === 0 ? 0.34 * I : 0.22 * I, 'sine', { att: 0.012 }); if (!this.lite && (p & 7) === 0) this.pluck(g, t, f * 2, this.sd * 1.2, 0.08 * I, 'triangle', { att: 0.01 }); }
    else if (F.name === 'cos') { if (p !== 0 && p !== 3) return; this.pluck(g, t, f * 1.5, 0.5, p === 0 ? 0.36 : 0.24, 'sine', { f1: f, att: 0.01 }); }
    else if (p === 0) this.pluck(g, t, f, 1.2, 0.26, 'sine', { att: 0.05 });
  }
  // "braam": a distorted low-brass blast (detuned saws -> waveshaper -> low-pass that opens fast and closes slowly) over a sub
  _braam(t, root, dur, v = 1) {
    if (this.mute || this.live > this.cap - 10 || t - this.lastBraam < 3.5) return; this.lastBraam = t; while (root < 26) root += 12; while (root > 38) root -= 12;
    const c = this.ctx, lp = c.createBiquadFilter(), sh = c.createWaveShaper(), cv = new Float32Array(257); for (let i = 0; i < 257; i++) { const x = i / 128 - 1; cv[i] = Math.tanh(2.6 * x); } sh.curve = cv;
    lp.type = 'lowpass'; lp.Q.value = 1.6; lp.frequency.setValueAtTime(180, t); lp.frequency.exponentialRampToValueAtTime(1500, t + 0.16); lp.frequency.exponentialRampToValueAtTime(230, t + dur); sh.connect(lp); lp.connect(this.G.braam);
    const b = this.rawBus([sh, lp]); b.connect(sh); const notes = this.lite ? [root, root + 12] : [root, root + 7, root + 12];
    for (const n of notes) { this.swell(b, t, midi(n), dur, 0.1, 'sawtooth', 0.05, dur * 0.6, { det: -11 }); if (!this.lite) this.swell(b, t, midi(n), dur, 0.1, 'sawtooth', 0.05, dur * 0.6, { det: 11 }); }
    this.seal(b); this.swell(this.G.braam, t, midi(root), dur, 0.24 * v, 'sine', 0.03, dur * 0.7); this._low(this.G.braam, t, Math.min(2, dur * 0.5), 500, 80, 0.3 * v);
    this.pluck(this.G.braam, t, midi(root) * 3, 0.6, 0.35 * v, 'sine', { f1: midi(root), att: 0.003 });   // the hit that launches it
  }
  _deepDrum(t, p, bar) {   // cosmic stages: a slow doom pattern that fills in as the hero's tier rises
    const T = this._ti(), odd = bar & 1; let v = 0;
    if (p === 0) v = odd ? (T >= 1 ? 0.7 : 0) : 1; else if (p === 8 && odd && T >= 2) v = 0.6; else if (p === 12 && odd && T >= 3) v = 0.5; else if (p === 14 && odd && T >= 4) v = 0.65; else if (p === 6 && !odd && T >= 5) v = 0.45;
    if (v) this._taiko(this.G.taiko, t, v * 0.9, p === 0);
  }
  _brass(t, F) {
    const ch = F.chord, cos = F.name === 'cos', g = this.G.brass, r = cos ? ch.r - 12 : ch.r, notes = cos ? (this.lite ? [r, r + 7, r + 12] : [r, r + 7, r + 12, r + 24]) : [r, r + 7];
    const d = cos ? 6.5 : 1.9 + this.dg * 0.4, a = cos ? 2.2 : 0.14, rl = cos ? 2.6 : 0.8, fb = this.bus(g, 260, 1.2);
    fb.frequency.setValueAtTime(260, t); fb.frequency.exponentialRampToValueAtTime(cos ? 2100 : 1300, t + (cos ? 2.6 : 0.5)); fb.frequency.exponentialRampToValueAtTime(300, t + d);
    for (const n of notes) { this.swell(fb, t, midi(n), d, this.lite ? 0.085 : 0.055, 'sawtooth', a, rl, { det: -8 }); if (!this.lite) this.swell(fb, t, midi(n), d, 0.055, 'sawtooth', a, rl, { det: 8 }); } this.seal(fb);
  }

  // ---------- cosmic ----------
  _bell(t) { // FM bell: sine carrier + sine modulator whose index decays
    const F = this.fams[3], ch = F.chord; if (!ch || !ch.cos || this.mute || this.live > this.cap - 8) return; const T = ch.cos; if (this.rng() > T.bell * 0.55) return;
    const f = midi(T.r + 12 * (1 + this.pickI(2)) + T.sc[this.pickI(T.sc.length)]), c = this.ctx, osc = c.createOscillator(), mod = c.createOscillator(), mg = c.createGain(), gn = c.createGain(), dur = 3.5 + 3 * this.rng();
    this.live += 2; if (this.live > this.stats.maxLive) this.stats.maxLive = this.live; osc.type = 'sine'; osc.frequency.value = f; mod.type = 'sine'; mod.frequency.value = f * (this.rng() < 0.5 ? 3.5 : 1.41);
    mg.gain.setValueAtTime(f * 1.6, t); mg.gain.exponentialRampToValueAtTime(f * 0.02, t + dur * 0.6); mod.connect(mg); mg.connect(osc.frequency);
    gn.gain.setValueAtTime(0.0001, t); gn.gain.linearRampToValueAtTime(0.1, t + 0.006); gn.gain.exponentialRampToValueAtTime(0.0001, t + dur); osc.connect(gn); gn.connect(this.G.bell);
    osc.start(t); mod.start(t); osc.stop(t + dur + 0.05); mod.stop(t + dur + 0.05); this._end(osc, [gn], null); this._end(mod, [mg], null); this.stats.notes += 2;
  }
  _shim(t) { // random high glints on the scale
    const ch = this.fams[3].chord; if (!ch || !ch.cos || this.rng() > 0.16 * (this.lite ? 0.6 : 1)) return; const T = ch.cos;
    this.swell(this.G.shim, t, midi(T.r + 36 + T.sc[this.pickI(T.sc.length)] + (this.rng() < 0.4 ? 12 : 0)), 3.8, 0.03, 'sine', 1.2, 2.2, { det: this.rr(-8, 8) });
  }
  _choir(F, t, notes) { // sawtooth voices through three vowel formants ("ah")
    const c = this.ctx, fl = [], mix = this.rawBus(fl);
    for (const [f, q, a] of [[700, 6, 1], [1220, 8, 0.6], [2600, 10, 0.3]]) { const b = c.createBiquadFilter(), ga = c.createGain(); b.type = 'bandpass'; b.frequency.value = f; b.Q.value = q; ga.gain.value = a; mix.connect(b); b.connect(ga); ga.connect(this.G.choir); fl.push(b, ga); }
    for (const n of (this.lite ? notes.slice(0, 3) : notes)) this.swell(mix, t, midi(n + 12), 0, 0.05, 'sawtooth', 3.2, 0, { det: this.rr(-9, 9), F }); this.seal(mix);
  }

  // ---------- danger layer ----------
  _dperc(t, p) {
    const g = this.G.dperc, dg = this.dg, hi = dg > 0.55, pat = hi ? [0, 3, 6, 8, 10, 12, 14] : [0, 6, 8, 14]; if (!pat.includes(p)) return; const v = (0.35 + 0.65 * dg) * (p === 0 ? 1 : 0.7);
    this._taiko(g, t, 0.75 * v, p === 0);
    if (hi && (p & 1) === 0 && this.W.dperc > 0.4) this.noise(g, t + this.sd * 0.5, 0.05, 'highpass', 7500, 9000, 0.5, 0.05 * dg, 0.002);
  }
  _dtens(t) { // a tritone-ish saw cluster swelling every second bar
    const cc = this.fams[3].chord, g = this.G.dtens, dur = 32 * this.sd + 1.5, fb = this.bus(g, 1800, 1.5), base = cc && cc.cos && this.st.s > 3.4 ? cc.cos.r + 36 : 69;
    for (const [n, d] of [[base, -6], [base + 1, 6], [base + 6, 0]]) this.swell(fb, t, midi(n), dur, 0.03, 'sawtooth', 1.6, 1.8, { det: d }); this.seal(fb);
  }

  // ---------- ambience bed (stages 0..2): traffic hum, surf, crowd murmur (looped noise) + scheduled birds / crickets / a gull ----------
  _ambOn(now) {
    if (this.amb || this.mute) return; const c = this.ctx, A = (this.amb = { nodes: [], srcs: [], n: 0, g: c.createGain() }); A.g.gain.value = 0; A.g.connect(this.out);
    const bed = (f, type, q, g, lfoHz, lfoD) => {
      if (this.live + 1 > this.cap) return; this.live++; A.n++; const s = c.createBufferSource(), fl = c.createBiquadFilter(), gn = c.createGain(), lg = c.createGain(), lf = c.createOscillator();
      s.buffer = this.noiseBuf; s.loop = true; fl.type = type; fl.frequency.value = f; fl.Q.value = q; gn.gain.value = g; lf.frequency.value = lfoHz; lg.gain.value = g * lfoD;
      lf.connect(lg); lg.connect(gn.gain); s.connect(fl); fl.connect(gn); gn.connect(A.g); s.start(now, this.rng() * 1.5); lf.start(now); A.srcs.push(s, lf); A.nodes.push(s, fl, gn, lg, lf);
    };
    bed(240, 'lowpass', 0.5, 0.30, 0.06, 0.3); bed(800, 'bandpass', 0.6, 0.035, 0.11, 0.5);                    // traffic hum + tyre hiss
    bed(700, 'lowpass', 0.4, 0.09, 0.09, 0.55);                                                                   // surf wash
    bed(520, 'bandpass', 0.8, 0.10, 0.17, 0.35); if (!this.lite) bed(1250, 'bandpass', 1.2, 0.03, 3.7, 0.5);   // crowd murmur (syllabic wobble)
  }
  _ambOff() {
    const A = this.amb; if (!A) return; for (const s of A.srcs) { try { s.stop(); } catch (e) { /* already stopped */ } }
    for (const n of A.nodes) { try { n.disconnect(); } catch (e) { /* gone */ } } try { A.g.disconnect(); } catch (e) { /* gone */ } this.live -= A.n; this.amb = null;
  }
  _ambPump(now, dt) {
    const w = this.aw; if (w > 0.01) { this.ambOffT = 0; if (!this.amb && !this.mute) this._ambOn(now); } else if (this.amb) { this.ambOffT += dt; if (this.ambOffT > 3) this._ambOff(); }
    if (this.mute && this.amb) this._ambOff(); if (!this.amb) return;
    this.amb.g.gain.setTargetAtTime(w * 0.55 * this.trim * (this.mood === 'night' ? 0.7 : 1), now, 0.15);
    const T = this.ambT, night = this.mood === 'night', dusk = this.mood === 'sunset';
    if (!night && now > T.bird && w > 0.06) { T.bird = now + this.rr(1.5, 5.5) / (dusk ? 0.6 : 1); this._bird(now + 0.05, w); }
    if (night && now > T.cricket && w > 0.06) { T.cricket = now + this.rr(3, 7); this._cricket(now + 0.05, w * 0.4); }
    if (!night && now > T.gull && w > 0.2) { T.gull = now + this.rr(14, 30); this._gull(now + 0.1, w); }
  }
  _bird(t, w) {
    if (this.live > this.cap - 8) return; const c = this.ctx, n = 2 + this.pickI(4), f0 = this.rr(2300, 4300), pan = this.rr(-0.8, 0.8); let node = this.amb.g, sp = null;
    if (c.createStereoPanner) { sp = c.createStereoPanner(); sp.pan.value = pan; sp.connect(this.amb.g); sp._n = 0; sp._sealed = false; sp._x = null; node = sp; }
    for (let i = 0; i < n; i++) this.pluck(node, t + i * 0.11, f0 * (1 + 0.06 * (i & 1)), 0.075, 0.06 * w, 'sine', { f1: f0 * 1.28, att: 0.01 });
    if (sp) this.seal(sp);
  }
  _cricket(t, w) { if (this.live > this.cap - 6) return; const f = 4300 + this.pickI(4) * 150; for (let i = 0; i < 3; i++) this.pluck(this.amb.g, t + i * 0.032, f, 0.028, 0.018 * w, 'sine', { att: 0.006 }); }
  _gull(t, w) { if (this.live > this.cap - 6) return; this.pluck(this.amb.g, t, 1250, 0.55, 0.035 * w, 'sawtooth', { f1: 880, att: 0.12 }); }

  debug() {
    const s = this.st; return { s: +s.s.toFixed(3), target: s.target, danger: +this.dg.toFixed(3), tier: this.tier, bpm: +this.bpm.toFixed(1), mode: this.mode, live: this.live, notes: this.stats.notes, skipped: this.stats.skipped, maxLive: this.stats.maxLive, chords: this.stats.chords, ambience: !!this.amb };
  }
}
