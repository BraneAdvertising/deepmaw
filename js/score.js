// THE SCORE FOLLOWS THE GAME (mixed into GameAudio, like sndbank.js). The recorded tracks stay; what changes is what happens round them:
//   loops    every track has two points that sound alike (found by comparing its own spectrum bar by bar, TRK): the end of one round is faded into the start of the next there, on the beat, so nothing stops or
//            starts again. The files themselves end in a fade: mus_small used to leave a hole of 10 s every 3 minutes.
//   size     small and big are two tempi, so they change over once (R 4.6 up, 3.8 down) in 8 s instead of playing over each other for as long as the hero is in between.
//   feeling  one number, heat: 0 calm, 0.3 hunted (the army is near), 0.6 and more in a fight, 0.85 and more against a boss. It rises in 2 s and falls slowly, over half a minute. Blows heard close to the hero
//            make a fight (scoreHit, from play), nothing else has to report.
//   layers   drums, a pulse and a low fifth, played by the synthesiser on the beat and in the key of the running track, come in with the heat. Calm: the big score is veiled and softer.
// Everything is planned on the audio clock 0.35 s ahead, by the frame loop.
const clamp = (v, a, b) => (v < a ? a : v > b ? b : v), sm = (x) => { x = clamp(x, 0, 1); return x * x * (3 - 2 * x); };
/** p: length of a beat (s), o: first beat, a / b: the loop (b - a is a whole number of bars), x: length of the crossfade, key: midi note of the tonic, lv: level trim */
export const TRK = {
  mus_small: { p: 0.564727, o: 0.4913, a: 5.009, b: 169.909, x: 1.13, key: 34, lv: 0.95 },
  mus_big: { p: 0.632551, o: 0.2668, a: 0.2668, b: 66.052, x: 0.08, key: 31, lv: 0.95 },
  mus_survival: { p: 0.834048, o: 0.0547, a: 10.063, b: 80.123, x: 1.6, key: 37, lv: 1.15 },
  mus_space: { p: 0.95, o: 0, a: 35.5, b: 197.75, x: 5, key: 32, lv: 1.1, free: true },
  mus_menu: { p: 0.70547, o: 0.327, a: 37.011, b: 82.162, x: 1.4, key: 0, lv: 1 },
};
const LOOK = 0.35, HITS = { hit: 0.2, tear: 0.25, chomp: 0.16, plate: 0.2, hurt: 0.25, down: 0.5, roar: 0.12, grab: 0.05, clunk: 0.2, explode: 0.06, shell: 0.05, missile: 0.05, breath_on: 0.15 };
/* sixteen eighths = two bars; levels of the big drum, the small drum, the tick */
const BIG = [1, 0, 0, 0.45, 0, 0, 0.7, 0, 0.9, 0, 0, 0.5, 0, 0.35, 0.75, 0.3], SMALL = [0, 0, 0.5, 0, 0.8, 0, 0, 0.4, 0, 0.3, 0.5, 0, 0.8, 0, 0.45, 0.6], TICK = [0.5, 0.2, 0.35, 0.2, 0.5, 0.2, 0.35, 0.25, 0.5, 0.2, 0.35, 0.2, 0.5, 0.25, 0.4, 0.3];

export const SCORE = {
  /** a sound of the fight was heard at level g (0..1) at the listener: src and victim close to the hero count, a brawl on the horizon does not */
  scoreHit(name, g, vol) { const k = HITS[name]; if (k && g > 0.35) this.fightH = Math.min(1.25, (this.fightH || 0) + k * g * Math.min(1, vol)); },
  /** once a frame: what the hero feels, 0..1 */
  heatTick(P, dt) {
    const s = this._sc, d = clamp(s.danger || 0, 0, 1); this.fightH = (this.fightH || 0) * Math.exp(-dt / 7); const f = this.fightH; let boss = false;
    if (this._bossT === undefined || (this._bossT -= dt) <= 0) { this._bossT = 0.5; const g = P.game; this._boss = false; if (g && g.monsters) for (const m of g.monsters) if (m !== P && m.alive && !m.human && (m.akGuard || m.R > 1.6 * P.R) && Math.hypot(m.x - P.x, m.z - P.z) < 9 * (m.R + P.R)) this._boss = true; const lv = g && g.sealife && g.sealife.lev, L = lv && lv.list; if (L && P.swim && P.swim.on) for (const b of L) if (b && b.fade > 0.3 && Math.hypot(b.x - P.x, b.z - P.z) < 4 * b.L) this._boss = true; } boss = this._boss;
    const want = !P.alive ? 0 : Math.max(0.45 * d, f > 0.3 ? 0.55 + 0.3 * sm((f - 0.3) / 0.7) : 0.4 * sm(f / 0.3), boss ? (f > 0.3 ? 1 : 0.5) : 0), h = this.heat || 0;
    this.hold = want >= h - 0.02 ? 5 : Math.max(0, (this.hold || 0) - dt); this.heat = want > h ? Math.min(want, h + dt * 0.45) : this.hold > 0 ? h : Math.max(want, h - dt * 0.045); return this.heat;
  },
  /** start a track in its first round (or bring an already running one to a level); keeps the loop going. Returns its handle. */
  trkRun(n, vol, tc, dst) {
    const c = this.ctx, b = this.trk && this.trk[n], L = this.trkL || (this.trkL = {}), t = c.currentTime, q = TRK[n]; let l = L[n]; if (!l) {
      if (!b || vol <= 0.001) return null; const out = c.createGain(); out.gain.value = 0; out.connect(dst); l = L[n] = { g: out, n, t0: t + 0.03, p0: 0, s: null, sg: null, off: 0 }; this.trkSrc(l, b, q, t + 0.03, 0, 0);
      if (this.regLoop) l.reg = this.regLoop('trk:' + n, l.s, out, { kind: 'music', onStop: () => { if (this.trkL && this.trkL[n] === l) delete this.trkL[n]; } });
    }
    l.g.gain.setTargetAtTime(vol, t, tc); if (vol <= 0.001) { l.off += 1; if (l.off > 30 && l.g.gain.value < 0.0015) { if (this.endLoop) this.endLoop('trk:' + n, 0.05); delete L[n]; return null; } } else l.off = 0;
    if (q && b) { const B = Math.min(q.b, b.duration - 0.05); let end = l.t0 + (B - l.p0);
      if (t > end - q.x - 0.05 && !l.next) { const m = B - q.a, k = Math.max(0, Math.ceil((t - (end - q.x - 0.05)) / m)); end += k * m; l.t0 += k * m; if (k) l.t0 = end - (B - l.p0); }   /* the frame loop slept through a seam: the source looped by itself meanwhile */
      if (!l.next && end - q.x - t < 1.2) { const at = Math.max(t + 0.02, end - q.x), old = l.s, og = l.sg; l.next = end; og.gain.cancelScheduledValues(t); og.gain.setValueAtTime(1, at); this.fadeCurve(og.gain, at, q.x, false); try { old.stop(at + q.x + 0.05); } catch (e) { /* over */ } this.trkSrc(l, b, q, at, q.a - (end - at) + 0, q.x); if (l.reg) l.reg.srcs.unshift(l.s); }
      if (l.next && t > l.next) { l.next = 0; } }
    return l;
  },
  /** one round of a track: from `from` seconds of the file at time `at`, faded in over x */
  trkSrc(l, b, q, at, from, x) {
    const c = this.ctx, s = c.createBufferSource(), g = c.createGain(); s.buffer = b; s.loop = true; if (q) { s.loopStart = q.a; s.loopEnd = Math.min(q.b, b.duration - 0.05); } s._dmKeep = 1; const f = Math.max(0, from), late = f - from; if (x) { g.gain.setValueAtTime(0, at); this.fadeCurve(g.gain, at + late, Math.max(0.05, x - late), true); } else g.gain.value = 1;
    s.connect(g); g.connect(l.g); s.start(at + late, f); s.addEventListener('ended', () => { try { g.disconnect(); } catch (e) { /* gone */ } }); l.s = s; l.sg = g; l.t0 = at + late; l.p0 = f;
  },
  /** equal power, in 16 straight pieces (a curve event would lock the gain) */
  fadeCurve(p, at, x, up) { for (let i = 1; i <= 16; i++) { const w = i / 16; p.linearRampToValueAtTime(up ? Math.sin(w * Math.PI / 2) : Math.cos(w * Math.PI / 2), at + x * w); } },
  /** the drums, the pulse and the low fifth on the beat of track l */
  layers(l, H) {
    const c = this.ctx, q = l && TRK[l.n]; if (!q || !this.layG) return; const t = c.currentTime, e = q.p / 2, t1 = t + LOOK; if (this.layL !== l) { this.layL = l; this.layN = null; }
    const grid = l.t0 - l.p0 + q.o; let n = this.layN; if (n === null || grid + n * e < t - 0.05 || grid + n * e > t1 + 4 * e) n = Math.ceil((t + 0.02 - grid) / e);
    for (; grid + n * e < t1; n++) { const at = grid + n * e; if (at < (this.layT || 0) + 0.5 * e && at > (this.layT || 0) - 2) continue; this.layT = at;   /* across a seam the grid starts anew: nothing twice */ if (H > 0.08) this.beat(q, ((n % 16) + 16) % 16, grid + n * e, H, n); } this.layN = n;
  },
  beat(q, i, t, H, n) {
    if (t < this.ctx.currentTime) return; const v = { m: this.layG, s: this.layG, rec: null }, key = 440 * Math.pow(2, (q.key - 69) / 12), hunt = sm((H - 0.08) / 0.3), fight = sm((H - 0.45) / 0.2), boss = sm((H - 0.82) / 0.12), sp = !!q.free, D = this.layG, r = () => 0.85 + 0.3 * Math.random(); this.layCount = (this.layCount || 0) + 1;
    if (hunt > 0.02 && (i === 0 || i === 8 || ((i === 1 || i === 9) && !sp))) this.os(D, t + (i & 1 ? -0.12 : 0), 0.34, { f0: key * 1.9, f1: key * 0.95, tp: 0.09, g: 0.5 * hunt * (i & 1 ? 0.6 : 1), att: 0.004 });   /* a heart */
    if (hunt > 0.05 && i === 0 && ((n / 16) & 1) === 0) { const d = q.p * 16; for (const [m, a, ty] of [[1, 0.3, 'sawtooth'], [1.4983, 0.17, 'sawtooth'], [2, 0.12, 'triangle']]) this.os(this.layLP || D, t, d * 1.04, { type: ty, f0: key * m * 2, g: a * (0.35 * hunt + 0.4 * fight + 0.3 * boss), att: d * 0.22, hold: d * 0.5, det: 6 * Math.random() - 3 }); }   /* tonic, fifth, octave: four bars long */
    if (sp) { if (fight > 0.05 && (i === 0 || i === 6 || i === 8)) this.drum(D, t, 0.9 * fight * (i === 6 ? 0.5 : 1), 58); return; }
    if (fight > 0.03) { const a = BIG[i] * (0.55 + 0.45 * boss); if (a) this.drum(D, t, a * fight * r(), 78); const b = SMALL[i]; if (b) this.nz(D, t, 0.16, { type: 'bandpass', f0: 420, f1: 190, q: 1.1, g: 0.55 * b * fight * r(), att: 0.002 }); }
    const tk = TICK[i] * Math.max(0.5 * sm((H - 0.2) / 0.2), fight); if (tk > 0.03 && !(this.lite && i & 1)) this.nz(D, t, 0.045, { type: 'highpass', f0: 5200, q: 0.6, g: 0.14 * tk * r(), att: 0.001 });
    if (boss > 0.05 && i === 0) { const d = q.p * 3.4; for (const m of [1, 1.4983, 2.004]) this.os(this.layLP || D, t, d, { type: 'sawtooth', f0: key * m * 2, f1: key * m * 1.96, g: 0.55 * boss / m, att: 0.05, hold: d * 0.3 }); }   /* a low blast every two bars */
  },
  drum(d, t, a, f) { this.os(d, t, 0.5, { f0: f * 1.9, f1: f * 0.62, tp: 0.14, g: 0.95 * a, att: 0.003 }); this.nz(d, t, 0.09, { f0: 1100, f1: 260, q: 0.6, g: 0.4 * a, att: 0.001 }); },
  /** made once: the bus of the layers and the veil over the big score */
  scoreInit(c) {
    this.trkF = c.createBiquadFilter(); this.trkF.type = 'lowpass'; this.trkF.frequency.value = 20000; this.trkF.Q.value = 0.3; this.trkF.connect(this.trkBus); this.layG = c.createGain(); this.layG.gain.value = LAY_LV; this.layG.connect(this.trkBus); this.layLP = c.createBiquadFilter(); this.layLP.type = 'lowpass'; this.layLP.frequency.value = 420; this.layLP.Q.value = 0.7; this.layLP.connect(this.layG);
  },
};
export const LAY_LV = 0.2;
