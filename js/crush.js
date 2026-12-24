// THINGS BREAKING ALL AT ONCE (mixed into GameAudio, like sndbank.js). The heat ray held on a house, a titan wading through a block, a tail through a street: the game reports every lump and every person, ten to
// forty a second, and played one by one they were a thousand small ticks that filled the voice budget and threw the sirens out of it. Now:
//   crush      a small cue of breaking adds to one number, how much is breaking right now (rub). While that is little, every cue is heard. The more it is, the fewer are played singly (each name has a gap that
//              grows), and the rest becomes one continuous sound: rubble pouring, stone grinding, mass rolling. With a ray burning into it, molten hiss and the roar of the fire on top.
//   BACK       the town's own voices (sirens, screams, horns, alarms) have five places of the budget to themselves, two of them for sirens only, and a bus beside the effects' compressor: a fight does not push them down or steal them.
const clamp = (v, a, b) => (v < a ? a : v > b ? b : v), sm = (x) => { x = clamp(x, 0, 1); return x * x * (3 - 2 * x); }, fq = (hi, lo, B) => hi * Math.pow(lo / hi, clamp(B, 0, 1));
/* weight in rub, shortest gap between two single ones when little breaks and when a lot does (s) */
const SMALL = { pickup: [0.04, 0.1, 1.2], pop: [0.12, 0.05, 0.9], impact: [0.55, 0.08, 0.5], crumble: [0.9, 0.09, 0.9], debris: [0.8, 0.12, 1.1], glass: [0.35, 0.07, 0.45], crunch: [0.35, 0.05, 0.35], sizzle: [0.25, 0.12, 0.9], metal: [0.5, 0.1, 0.5], topple: [0.8, 0.12, 0.6], shatter: [0.7, 0.15, 0.7], fire: [0.2, 0.18, 0.9], zap: [0.2, 0.1, 0.6], bones: [0.2, 0.1, 0.6], collapse: [2.5, 0.5, 1.6], explode: [1, 0.08, 0.3], boom: [0.7, 0.06, 0.45] /* one for every car, tree and booth the ray touches: ten a second */, groan: [0.4, 0.5, 1.8], rumble: [0.5, 0.6, 2] };
const BIGS = new Set(['collapse', 'shatter', 'topple', 'explode']);   /* the events on top: a house gives way, a front of glass comes down */
export const BACK = new Set(['siren', 'sirenPolice', 'scream', 'horn', 'carAlarm', 'boatHorn', 'ooh', 'gasp', 'megaphone', 'alarm', 'crowd', 'police', 'ambulance']), BACK_CAP = 5, SIREN = /siren|police|ambulance/i, BG_LV = 0.5;

export const CRUSH = {
  crushInit(c) { this.bgBus = c.createGain(); this.bgBus.gain.value = BG_LV; this.bgBus.connect(this.roarDk); this.rub = 0; this.rubX = this.rubZ = null; this.rubT = {}; },
  /** a heat ray burns close enough to matter (one on the horizon thins nothing out here) */
  rayNear() { if (!this.beamS || !this.beamS.size) return false; for (const m of this.beamS.keys()) if (!m || typeof m !== 'object' || this.att(m.x, m.z, 2).g > 0.3) return true; return false; },
  /** true: swallowed by the continuous sound */
  crush(name, x, z, vol) {
    const q = SMALL[name]; if (!q || !this.ctx) return false; const now = this.ctx.currentTime, big = this.heroBig(), g = x === null ? 1 : this.att(x, z, 1.4).g; vol = clamp(vol, 0, 1.2); this.rub = Math.min(6, (this.rub || 0) + q[0] * vol * g);
    if (x !== null && g > 0.02) { this.rubW = Math.min(6, (this.rubW || 0) + q[0] * vol); if (name === 'glass' || name === 'shatter' || name === 'metal') this.rubS = Math.min(3, (this.rubS || 0) + 2 * q[0] * vol);   /* the material: glass and steel ring over the stone */ const k = this.rubX === null || !this.rubL ? 1 : clamp(0.4 * g / Math.max(0.05, this.rubG || 0.05), 0.02, 0.6); this.rubG = Math.max(g, (this.rubG || 0) * 0.97); this.rubX = k === 1 ? x : this.rubX + (x - this.rubX) * k; this.rubZ = k === 1 ? z : this.rubZ + (z - this.rubZ) * k; }
    if ((name === 'pop' || name === 'pickup') && big > 0.42 && Math.random() < (big - 0.42) * 4) return true;   /* a titan does not hear every person go pop */
    const m = sm((this.rub - 0.5) / 2.5), gap = (q[1] + (q[2] - q[1]) * m) * (0.7 + 0.6 * Math.random()), T = this.rubT, hot = m > 0.6 || this.rayNear(); if (hot) { let k = 0; for (const o of this.vl) if (SMALL[o.name]) k++; if (k >= (BIGS.has(name) || name === 'pickup' ? 5 : 3)) return true; }   /* a handful of voices for everything that breaks */
    if (T[name] !== undefined && now >= T[name] && now - T[name] < gap) return true;
    if (hot && !BIGS.has(name)) { if (T.any !== undefined && now >= T.any && now - T.any < 0.24) return true; T.any = now; }   /* under a ray, or in a storm: four single small sounds a second in all, whatever their names */
    T[name] = now; return false;
  },
  /** once a frame */
  crushTick() {
    const c = this.ctx; if (!c || this.rub === undefined) return; const now = c.currentTime, dt = clamp(now - (this.rubAt === undefined ? now : this.rubAt), 0, 2); this.rubAt = now; const beam = this.rayNear(), fall = Math.exp(-dt / (beam ? 0.8 : 0.45)); this.rub *= fall; this.rubW = (this.rubW || 0) * fall; this.rubS = (this.rubS || 0) * Math.exp(-dt / 0.8);   /* by the audio clock: slow motion does not stretch it */ let L = this.rubL; const e = this.rubW; if (e < 0.04 && !L) return; const t = now;
    if (!L) {
      const mk = (buf, rate, type, f, q) => { const s = c.createBufferSource(), b = c.createBiquadFilter(), g = c.createGain(); s.buffer = buf; s.loop = true; s.playbackRate.value = rate; b.type = type; b.frequency.value = f; b.Q.value = q; g.gain.value = 0; s.connect(b); b.connect(g); s.start(t, Math.random() * 1.5); return { s, b, g }; }, out = c.createGain(), N = [out], n = this.dChain(out, 20000, 0, N, true); n.connect(this.sfxBus);
      const a = mk(this.dustBuf, 0.5, 'lowpass', 1500, 0.4), b = mk(this.noiseBuf, 0.35, 'bandpass', 520, 0.5), d = mk(this.brownBuf, 0.8, 'lowpass', 190, 0.6), h = mk(this.noiseBuf, 0.8, 'bandpass', 2600, 0.5), g2 = mk(this.dustBuf, 0.9, 'highpass', 3200, 0.7), P = [a, b, d, h, g2]; for (const p of P) p.g.connect(out);
      const me = L = this.rubL = { a, b, d, h, g2, out, N, quiet: 0 }; if (this.regLoop) this.regLoop('crush', P.map((p) => p.s), out, { lease: 2, nodes: [...P.flatMap((p) => [p.b, p.g]), ...N], onStop: () => { if (this.rubL === me) this.rubL = null; } });
    }
    if (this.touchLoop) this.touchLoop('crush'); if (e < 0.03) { L.quiet += dt; if (L.quiet > 1.5) { if (this.endLoop) this.endLoop('crush', 0.1); this.rubL = null; return; } } else L.quiet = 0;
    const B = this.heroBig(), k = this.muted ? 0 : Math.pow(clamp(e / 3, 0, 1.3), 0.7), w = 0.8 + 0.2 * Math.sin(t * 5.1 + 2 * Math.sin(t * 1.7)), A = this.rubX === null ? null : this.att(this.rubX, this.rubZ, 1.6), Lg = A ? A.g : 1, set = (p, v, tc) => p.setTargetAtTime(v, t, tc), up = 0.09;
    set(L.out.gain, Lg, 0.1); set(L.a.g.gain, 1.1 * k * w, up); set(L.b.g.gain, 0.42 * k * (1.6 - w), up); set(L.d.g.gain, (0.5 + 0.8 * B) * k, up); set(L.h.g.gain, beam ? 0.16 * Math.min(1, 2 * k) * w : 0, up);
    set(L.g2.g.gain, this.muted ? 0 : 0.9 * Math.min(1, this.rubS || 0), up); set(L.a.b.frequency, fq(2600, 900, B), 0.3); set(L.b.b.frequency, fq(900, 330, B), 0.3); set(L.a.s.playbackRate, fq(0.8, 0.38, B), 0.3); if (A) { set(L.N.lp.frequency, A.fc, 0.1); if (L.N.pn) set(L.N.pn.pan, A.pan, 0.1); }   /* how much breaks is one thing (rubW), how far away it is another (Lg): the distance law stays what it is */
  },
  isBack(name) { return BACK.has(name); },
};
