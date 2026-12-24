// THE AIR AROUND: what is heard when nothing happens, and the room every sound is heard in (mixed into GameAudio, like sndbank.js).
//   place   four times a second the listener's surroundings are asked for (sndPlace): under water, houses that stand higher than the lens (a street), water near by, height over the ground,
//           day or night, the stage of the ladder. Everything below follows these few numbers slowly, nothing is switched.
//   lens    under water one low-pass closes over all effects and one over the score: the sea takes the highs, the voices of the story stay clear.
//   room    the short room and the long hall (audio.js verbS / verbL) are turned up in a street and down in the open; a roar comes back from the houses as an echo.
//   beds    town (traffic far off, ventilation), surf (waves that arrive one by one), wind (grows with the height of the lens: a titan stands in it), the deep, space. Each is one looped noise, made when it
//           is first heard, leased (audioloops.js) and let go when it has been silent for a while; single birds, gulls, crickets, creaks of the deep. The town goes quiet with the houses that fall.
// Levels at the speakers: a bed lies near -38 LUFS, about 8 dB under the score. Phones: two beds at most, no echo.
const clamp = (v, a, b) => (v < a ? a : v > b ? b : v), rnd = (a, b) => a + (b - a) * Math.random(), sm = (x) => { x = clamp(x, 0, 1); return x * x * (3 - 2 * x); };
const BEDS = {   /* buffer, playback rate, filter, frequency, q, level at 1 */
  town: ['b', 0.9, 'lowpass', 300, 0.5, 0.06], tyres: ['w', 0.5, 'bandpass', 720, 0.5, 0.014], surf: ['w', 0.7, 'lowpass', 1100, 0.3, 0.05], wind: ['b', 1.4, 'bandpass', 340, 0.9, 0.12], deep: ['b', 0.45, 'lowpass', 170, 1.1, 0.075], space: ['b', 0.3, 'lowpass', 95, 1.4, 0.12],
};
export const AMB_LV = 1;
const DIR = [[1, 0], [0.707, 0.707], [0, 1], [-0.707, 0.707], [-1, 0], [-0.707, -0.707], [0, -1], [0.707, -0.707]];

/** the listener's surroundings, from the game; writes into o: under, street, shore (0..1), high (0..1), town (0..1), night, tier */
export function sndPlace(g, P, o) {
  const c = g.camera.position, w = g.world, tier = g.tier | 0, u = Math.max(1e-6, (P.R || 1)); o.tier = tier; o.night = !!w && w.moodKey === 'night'; o.dusk = !!w && w.moodKey === 'sunset';
  const vw = g.swim && g.swim.view; o.under = !!(vw && vw.under) || !!(g.wx && g.wx.under); o.street = 0; o.shore = 0; o.town = 0; o.park = 0;
  if (tier === 0 && w && w.heightAt) {
    const gy = Math.max(0, w.heightAt(c.x, c.z)); o.high = sm(Math.log(Math.max(1, (c.y - gy) / 6)) / Math.log(60)); let n = 0, wet = 0; const C = g.city;
    if (C && C.nearBuildings && C.bgrid) { const L = C.nearBuildings(c.x, c.z, Math.min(110, 38 + 2 * P.R), o.list || (o.list = [])); for (let i = 0; i < L.length; i++) n += clamp((L[i].topY - c.y) / 8, 0, 1); o.town = sm(L.length / 5) * (1 - 0.8 * o.high); o.street = sm(n / 4); o.park = L.length < 3 ? 1 : 0.35; }
    for (const [r, k] of [[25, 0.6], [80, 0.4]]) { let q = 0; for (let i = 0; i < 8; i += 2) { const d = DIR[(i + (r > 30 ? 1 : 0)) & 7]; if (w.heightAt(P.x + d[0] * (r + u), P.z + d[1] * (r + u)) < 0) q++; } wet += k * Math.min(1, q / 1.5); }
    o.shore = clamp(wet, 0, 1) * (1 - 0.6 * o.high);
  } else { o.high = tier >= 4 ? 0 : 0.7; o.shore = tier >= 1 && tier <= 2 ? 0.7 : 0; }
  return o;
}

export const AMBIENCE = {
  /** once from init0: the lenses, the bus of the beds, the echo */
  airInit(c) {
    const lp = () => { const f = c.createBiquadFilter(); f.type = 'lowpass'; f.frequency.value = 21000; f.Q.value = 0.4; f.connect(this.mix); return f; }; this.lensF = lp(); this.lensM = lp();
    this.air = { tier: 0, under: false, street: 0, shore: 0, high: 0, town: 0, park: 0, night: false, dusk: false, t: 0, bird: 3, gull: 6, cric: 1, creak: 5, list: [] }; this.beds = {};
  },
  airEcho(c) {
    this.ambBus = c.createGain(); this.ambBus.gain.value = AMB_LV; this.ambBus.connect(this.roarDk);
    if (this.lite || !this.crBus) return; const d = c.createDelay(1.5), f = c.createBiquadFilter(), fb = c.createGain(), g = c.createGain(); d.delayTime.value = 0.46; f.type = 'lowpass'; f.frequency.value = 850; f.Q.value = 0.4; fb.gain.value = 0.34; g.gain.value = 0; this.crBus.connect(d); d.connect(f); f.connect(fb); fb.connect(d); f.connect(g); g.connect(this.crDk); this.echoG = g; this.echoD = d;
  },
  /** once a frame (from ambient) */
  airTick(g, P, dt) {
    const c = this.ctx, A = this.air; if (!c || !A || !this.ambBus || !g || !g.camera) return; if (this.touchLoop) for (const k in this.beds) this.touchLoop('air:' + k);
    A.t -= dt; for (const k of ['bird', 'gull', 'cric', 'creak']) A[k] -= dt; if (A.t > 0) return; A.t = 0.25; const was = A.under; sndPlace(g, P, A); this.airSet2(A, was);
  },
  /** the numbers of the place -> levels (also called by tests with numbers of their own) */
  airSet2(A, was = A.under) {
    const c = this.ctx, t = c.currentTime, un = A.under, city = A.tier === 0, sp = A.tier >= 4, set = (p, v, tc) => p.setTargetAtTime(v, t, tc);
    set(this.lensF.frequency, un ? 620 : 21000, un ? 0.05 : 0.09); set(this.lensF.Q, un ? 0.9 : 0.4, 0.1); set(this.lensM.frequency, un ? 900 : 21000, un ? 0.12 : 0.25);
    const S = un ? 0.1 : city ? 0.1 + 1.5 * A.street : 0.1, H = un ? 0.6 : sp ? 0.5 : city ? 0.34 + 0.24 * A.street : 0.4; if (this.roomS) set(this.roomS.gain, S, 0.4); if (this.roomL) set(this.roomL.gain, H, 0.5);
    if (this.echoG) { set(this.echoG.gain, un || sp ? 0 : city ? 0.05 + 0.24 * Math.max(A.street, 0.7 * A.town) : 0.1, 0.5); }
    const seas = A.tier === 1 || A.tier === 2, dry = un ? 0 : 1; const w = 0.5 + 0.5 * Math.sin(t * 0.83 + 1.7 * Math.sin(t * 0.19)), gust = 0.72 + 0.28 * Math.sin(t * 0.37 + 2 * Math.sin(t * 0.11));   /* a wave every 6 to 9 s; the wind breathes */
    this.bed('town', dry * A.town * (A.night ? 0.6 : 1), 1.2); if (!this.lite) this.bed('tyres', dry * A.town * (A.night ? 0.4 : 1), 1.2); this.bed('surf', dry * (city || seas ? A.shore : 0) * (0.25 + 0.75 * w * w), 0.7, 700 + 1300 * w);
    if (!this.lite || !A.town) this.bed('wind', dry * (sp ? 0 : 0.12 + 0.88 * A.high) * gust, 0.9, 230 + 260 * gust); this.bed('deep', un ? 1 : 0, un ? 0.2 : 0.1); this.bed('space', sp ? 0.8 + 0.2 * gust : 0, 2);
    if (un !== was) { const n = this.lite ? 0.6 : 1; this.nz(this.ambBus, t, un ? 0.9 : 0.6, { f0: un ? 1400 : 500, f1: un ? 180 : 2600, q: 0.7, g: 0.12 * n, att: 0.05 }); }   /* the surface closes, or opens */
    if (this.muted || this.sfxPaused) return; const day = !A.night;
    if (city && !un && day && A.bird <= 0 && A.high < 0.6) { A.bird = rnd(1.5, 6) / (0.4 + A.park) * (A.dusk ? 0.7 : 1); this.birdAt(t + 0.05, 0.05 * (1 - A.high) * (0.5 + 0.5 * A.park)); }
    if (city && !un && A.night && A.cric <= 0 && A.high < 0.5) { A.cric = rnd(0.7, 1.6); this.cricketAt(t + 0.05, 0.035 * (1 - A.high) * A.park); }
    if ((city || seas) && !un && day && A.shore > 0.3 && A.gull <= 0) { A.gull = rnd(8, 22); this.gullAt(t + 0.05, 0.05 * A.shore * (1 - 0.6 * A.high)); }
    if (un && A.creak <= 0) { A.creak = rnd(14, 34); this.farCall(t + 0.05, 0.06); }
  },
  /** one bed to a level (0..1 of its own); made when first heard */
  bed(k, v, tc, f) {
    const c = this.ctx, B = this.beds, t = c.currentTime; let b = B[k]; if (this.muted) v = 0;
    if (!b) { if (v < 0.02) return; const q = BEDS[k], s = c.createBufferSource(), fl = c.createBiquadFilter(), g = c.createGain(); s.buffer = q[0] === 'b' ? this.brownBuf : this.noiseBuf; s.loop = true; s.playbackRate.value = q[1]; fl.type = q[2]; fl.frequency.value = q[3]; fl.Q.value = q[4]; g.gain.value = 0; s.connect(fl); fl.connect(g); g.connect(this.ambBus); s.start(t, Math.random() * 1.5); b = B[k] = { s, fl, g, off: 0 };
      if (this.regLoop) { const me = b; this.regLoop('air:' + k, s, g, { lease: 2, nodes: [fl, g], onStop: () => { if (B[k] === me) delete B[k]; } }); } }
    if (v < 0.01) { if (++b.off > 40 && this.endLoop) { this.endLoop('air:' + k); return; } } else b.off = 0; b.g.gain.setTargetAtTime(BEDS[k][5] * v, t, tc); if (f) b.fl.frequency.setTargetAtTime(f, t, 0.8);
  },
  /** a place for a single small sound: a gain and a pan, let go when the sound is over */
  airDot(pan, life, lp) { const c = this.ctx, g = c.createGain(); let n = g; const N = [g]; if (lp) { const f = c.createBiquadFilter(); f.type = 'lowpass'; f.frequency.value = lp; n.connect(f); n = f; N.push(f); } if (c.createStereoPanner) { const p = c.createStereoPanner(); p.pan.value = pan; n.connect(p); n = p; N.push(p); } n.connect(this.ambBus); setTimeout(() => { for (const x of N) { try { x.disconnect(); } catch (e) { /* gone */ } } }, 1000 * life + 400); return g; },
  birdAt(t, a) { const d = this.airDot(rnd(-0.8, 0.8), 2, rnd(3500, 9000)), k = Math.random(), n = 2 + ((Math.random() * 5) | 0), f = rnd(2300, 4700), st = rnd(0.07, 0.17), up = Math.random() < 0.5 ? 1.25 : 0.8; for (let i = 0; i < n; i++) { const f0 = f * (k < 0.4 ? 1 + 0.09 * (i & 1) : 1 - 0.035 * i) * rnd(0.98, 1.02); this.os(d, t + i * st, st * rnd(0.5, 0.8), { f0, f1: f0 * up, g: a * rnd(0.5, 1), att: 0.012 }); } },
  cricketAt(t, a) { if (a < 0.002) return; const d = this.airDot(rnd(-0.9, 0.9), 2), f = rnd(4100, 4900), n = 3 + ((Math.random() * 3) | 0); for (let i = 0; i < n; i++) this.os(d, t + i * 0.036, 0.032, { f0: f, g: a * rnd(0.7, 1), att: 0.008 }); },
  gullAt(t, a) { const d = this.airDot(rnd(-0.8, 0.8), 3, 3800), n = 1 + ((Math.random() * 4) | 0), f = rnd(950, 1300); for (let i = 0; i < n; i++) { const u = t + i * rnd(0.28, 0.4), q = rnd(0.2, 0.34); this.os(d, u, q, { type: 'sawtooth', f0: f * 1.35, f1: f * 0.82, tp: q, g: a * 0.5, att: 0.03, hold: q * 0.3 }); this.os(d, u, q, { type: 'triangle', f0: f * 2.7, f1: f * 1.66, tp: q, g: a * 0.35, att: 0.03 }); } },
  /** something very large and very far away in the sea */
  farCall(t, a) { const pan = rnd(-0.8, 0.8), d = this.airDot(pan, 8, 520), f = rnd(62, 118), n = 1 + ((Math.random() * 2) | 0); for (let i = 0; i < n; i++) { const L = rnd(2.2, 3.6), u = t + i * 3.4; this.os(d, u, L, { type: 'triangle', f0: f * (i ? 1.18 : 1), f1: f * (i ? 0.74 : 1.42), g: a, att: L * 0.35, hold: L * 0.2 }); this.os(d, u, L, { f0: f * 2.02, f1: f * (i ? 1.5 : 2.86), g: a * 0.35, att: L * 0.4, hold: L * 0.15 }); } if (this.verbL) { const s = this.ctx.createGain(); s.gain.value = 0.6; d.connect(s); s.connect(this.verbL); setTimeout(() => { try { s.disconnect(); } catch (e) { /* gone */ } }, 9000); } },
};
