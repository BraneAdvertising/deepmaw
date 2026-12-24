// THE MIX TABLE and THE VOICES (mixed into GameAudio, like sndbank.js).
//   TRIM   the level of every cue at five sizes of the monster that makes it, in dB. Found by measuring (tools/dev/snd.js renders each cue offline at the speakers and fits it to
//          tools/dev/sndgoal.js), because recordings, synthesis, saturation and two compressors make the level at the speakers impossible to read off the code.
//   FILE   recordings of one family brought to one level (the screams were 13 dB apart, the car alarm 20 dB under everything).
//   VOICE  who cries how: every monster has its own takes; the same take never comes twice running, its pitch and length follow the size, and a synthesised throat (or, for the
//          machine, a horn) adds the chest the recordings do not have. Cries have a bus of their own (crBus), beside the effects' compressor, and the rest of the mix steps back under them.
const clamp = (v, a, b) => (v < a ? a : v > b ? b : v), rnd = (a, b) => a + (b - a) * Math.random();
const fq = (hi, lo, B) => hi * Math.pow(lo / hi, clamp(B, 0, 1)), du = (a, b, B) => a + (b - a) * clamp(B, 0, 1), dB = (x) => Math.pow(10, x / 20);
/** the sizes TRIM is given at, as bigness B (audio.js bigOf): R 0.3, 2, 8 and 40 in the city, R 5 in stage 3 */
export const TRIM_B = [0.116, 0.317, 0.464, 0.634, 0.871];
export const TRIM = {
  step: [-19.4, -14, -10.6, -8.2, -11.4],
  wade: [1.6, 4.6, 6.8, 8.6, 8.4],
  splash: [2.6, 2.5, 2.2, 3.2, 3.7],
  bigsplash: [0.8, 1.3, 4.8, 6.4, 2.3],
  roar: [-5.7, -1.7, 1.5, 2.6, 0.2],
  hurt: [-2.2, -2.7, 0.1, 3.1, 0.2],
  hit: [3.4, 7.3, 7.7, 7.8, 3],
  impact: [4.7, 6.9, 9, 9.5, 5],
  down: [-2.7, -2.8, -3, 0.5, -2.8],
  bite: [4.8, 6, 10, 10, 10],
  chomp: [0.5, 4.2, 7, 7.5, 2.5],
  tear: [2.4, 6.2, 8.6, 9.9, 9.9],
  plate: [10, 10, 10, 10, 10],
  nibble: [10, 10, 10, 10, 10],
  crunch: [7.8, 5.6, 1.3, 2.2, 2.4],
  bones: [-3.8, -0.7, 0.9, 1.8, 2.5],
  gulp: [-5.7, -3.2, -1.3, -0.6, -0.1],
  clunk: [6.7, 10, 10, 10, 9.5],
  servo: [2.1, 4.4, 6.1, 8.4, 8],
  steam: [-4.3, -2.6, -1.4, 0.6, 0.1],
  whirl: [-1.8, 0.6, 3, 5.4, 7.3],
  swallow: [-5.5, -2.4, 0.1, 1.6, -4.4],
  grab: [-10.3, -6.2, -3.1, -1.1, 0.9],
  dash: [-0.6, 1.6, 3.4, 5.7, 4.1],
  jump: [1.6, 4.3, 6.3, 9.3, 9.4],
  thud: [-2.2, 0.2, 0.7, 3.3, -0.1],
  getup: [-1.8, -4.5, -5.6, -5.7, -3.7],
  crumble: [2.6, 2, 3.9, 3.6, -0.9],
  debris: [7.2, 8.1, 10.4, 10.8, 10.6],
  quake: [-10.4, -6.7, -3.7, -0.4, -8.3],
  collapse: [-2, -1.7, -0.1, 0.5, -6.4],
  topple: [3.4, 0.4, 1, 1.5, -0.9],
  groan: [-4.4, -5.2, -4.8, -4.7, -7.3],
  glass: [7, 7.3, 5.6, 4.4, 3.8],
  shatter: [7.4, 6.6, 6.9, 6.4, 3.5],
  metal: [7.6, 5.8, 5.9, 5.2, 4.7],
  explode: [3.5, 1.8, 1.1, 0.9, -5.1],
  boom: [2.3, 1.1, 0.3, 0.4, -4],
  shell: [8.6, 8.4, 8.6, 6.9, 6.4],
  missile: [-2.9, -2.7, -4, -5.3, -5.6],
  fire: [2.2, 2.1, 0.4, 0.2, -0.6],
  horn: [-4.4, -4.5, -5.7, -7.7, -8],
  crash: [11.4, 10.6, 9.7, 8, 6.2],
  skid: [6.1, 6, 4.9, 3.7, 2.6],
  boatHorn: [-0.9, -0.6, -0.6, -1.6, -1.6],
  ui: [8.2, 8.3, 8.3, 8.2, 8.2],
  levelup: [6, 6, 6, 6, 6],
  tier: [2, 2, 2, 2, 2],
  unlock: [0, 0, -0.1, -0.2, -0.5],
  thunder: [0.3, -0.2, -0.2, 0.4, 0],
  scream: [5.2, 5.6, 9.4, 10, -3.3],
  carAlarm: [3.7, 3.7, 2.8, 0.7, -0.2],
  siren: [0.1, 0, -2, 9.5, -5.5],
  mutter: [-19.2, -15.3, -12.5, -13.5, -10.9],
  whoosh: [-4.9, -2.4, -1, 0.7, -1.1],
};
export const FILE = { scream: 1, scream_m2: 0.5, scream_m3: 0.5, scream_w1: -3, scream_w2: -9, scream_w3: -12, scream_w4: -12, car_alarm: 18, bone1: -2, bone3: -1.5, ambulance: -5, boat_small: -2, step_person: 30 };
/** seconds of silence at the head of a file: skipped, or a caught person screams a second late */
export const START = { scream: 0.05, scream_m2: 0.05, scream_m3: 0.08, scream_w1: 0.24, scream_w2: 0.76, scream_w3: 1.18, scream_w4: 0.74, car_alarm: 1.76, grab: 0.2, crumble: 0.55, boat_big: 0.45, boat_small: 0.12, police: 0.5 };
export const trimAt = (row, B) => {
  if (!row) return 1; const n = TRIM_B.length; if (B <= TRIM_B[0]) return dB(row[0]); if (B >= TRIM_B[n - 1]) return dB(row[n - 1]);
  let i = 0; while (B > TRIM_B[i + 1]) i++; return dB(row[i] + (row[i + 1] - row[i]) * (B - TRIM_B[i]) / (TRIM_B[i + 1] - TRIM_B[i]));
};
/* a take: [file, from (s), length (s), gain that brings its loudest 400 ms to about -14 (dB)]; small / big: which takes a hatchling or a titan uses (both: any size); rate: playback speed at B 0 and at B 1 */
export const VOICE = {
  deepmaw: { rate: [1.5, 0.66], len: [0.9, 4.4], f: [430, 58], throat: 0.55,
    roar: [['growl', 0.05, 3.2, -7.5], ['growl', 0.85, 2.4, -12], ['dm_growl_l', 0.35, 4.6, -7.4], ['dm_growl_l', 1.6, 3.6, -7.8], ['growl2', 12.95, 2.6, -4.3], ['growl2', 62.8, 2.6, -8.9], ['growl2', 0.95, 2.6, -7.2]],
    hurt: [['growl', 0.9, 0.9, -6.4], ['dm_growl_l', 1.1, 0.8, -2.3], ['growl2', 0.45, 1.1, -3.5], ['growl2', 6.9, 1.2, -2.5]],
    mutter: [['growl2', 21.7, 2.6, 1.8, 0.62], ['growl2', 6.2, 2.6, -2.7, 0.62], ['growl2', 26.4, 2.6, 6.5, 0.62], ['growl2', 40.05, 2.6, 4.3], ['growl2', 69.05, 2.6, 2.6, 0.62], ['growl2', 34.35, 2.6, -9.7], ['growl2', 42.45, 2.6, -8.2, 0.62], ['dm_growl_l', 3, 3.4, 6.9, 0, 0.45], ['dm_growl_l', 0.3, 2.6, 3.4, 0, 0.45], ['growl', 1.2, 2.4, -3.3, 0, 0.45]] },
  gormaul: { rate: [1.35, 0.72], len: [0.9, 5], f: [360, 66], throat: 0.4, lift: [4.5, 0],
    roar: [['ape_roar_m1', 1.62, 3.4, -19.9, 0.6], ['ape_roar_m2', 0, 3, -9.8, 0.6], ['ape_roar_m2', 3.95, 1.2, -13.4, 0.55], ['ape_roar_l1', 0, 3.4, -16.5, 0, 0.5], ['ape_roar_l1', 0.6, 4.2, -16.7, 0, 0.5], ['ape_growl_l', 1.7, 3.2, -7, 0, 0.5]],
    hurt: [['ape_growl_m', 0.2, 0.9, -14.6], ['ape_roar_m2', 3.85, 0.9, -17.5], ['ape_roar_m2', 2.3, 0.7, -17.4], ['ape_roar_m1', 0, 0.8, -21.4]],
    mutter: [['ape_growl_s', 4, 1.4, 2.5, 0.5], ['ape_growl_s', 6.4, 1.6, 7.6, 0.5], ['ape_growl_s', 11.4, 1.7, 7.6, 0.5], ['ape_growl_m', 0.2, 1.3, -7.8, 0, 0.35], ['ape_growl_l', 0.2, 2.2, -0.6, 0, 0.45], ['ape_growl_l', 1.6, 3, -1.4, 0, 0.45]] },
  skritch: { rate: [1.35, 0.78], len: [0.7, 3.4], f: [780, 120], throat: 0.25, lift: [4, 0.5],
    roar: [['rat_roar_s', 0.1, 2.4, -3, 0.6], ['rat_roar_s', 0.45, 1.8, -8.6], ['rat_roar', 0, 1.95, -16.8, 0, 0.25], ['rat_roar', 0.2, 1.7, -16.5, 0, 0.3]],
    hurt: [['rat_roar_s', 0.2, 0.7, -6.9], ['rat_roar', 0.15, 0.6, -17.4], ['rat_roar', 0.8, 0.6, -16.1], ['rat_roar_s', 0.75, 0.6, -4.8]],
    mutter: [['rat_roar_s', 1.3, 1.4, 4.4], ['rat_roar_s', 0.6, 1.2, 0.4], ['rat_roar', 0.9, 0.9, -9.4], ['rat_roar_s', 1.9, 1.6, 8.1]] },
  ferrox: { rate: [1.25, 0.7], len: [0.8, 3.6], horn: true, f: [196, 41], throat: 0.9, lift: [5, -1],
    roar: [['bot_hurt', 0, 1.4, -18.7], ['bot_charge', 0.4, 3.4, -30], ['bot_charge', 1.6, 3, -30], ['bot_hurt', 0.35, 1.1, -17.3]],
    hurt: [['bot_hurt', 0, 1.4, -15], ['bot_hurt', 0.5, 0.9, -14.7], ['bot_step_m', 0.4, 0.6, -10.7]],
    mutter: [['bot_idle', 2.6, 2.2, -6.4], ['bot_idle', 9, 2.6, -2.5], ['bot_idle', 17.5, 2.4, -1.3], ['bot_ready', 0.05, 1.1, -15.7]] },
};
export const CR_LV = 0.62, CR_SUB = 0.42;   /* the bus of the cries and its sub-bass */
const CRY = new Set(['roar', 'hurt', 'mutter']);

/** long files that lose nothing at half the rate (they are dark, or came at 24 kHz): half the memory */
const HALF = new Set(['growl2', 'airraid', 'ambulance', 'bot_idle', 'ape_growl_s', 'crowd_panic']);
/** files that are played in a circle: [from, to, crossfade] s: the end is blended into what comes before the start, so the circle has no gap */
export const CIRCLE = { atomic: [0.75, 6.2, 0.4], swim: [0.25, 21.7, 0.2], airraid: [10, 50, 2], bot_idle: [0.6, 36.6, 0.4], crowd_panic: [0.3, 20.6, 0.25], panic1: [0.1, 7.3, 0.1], panic2: [0.35, 7.7, 0.15] };
/** the part from..to of a buffer, its last x seconds blended into the x seconds before `from` */
export function circle(c, b, from, to, x) {
  const sr = b.sampleRate, a = Math.round(from * sr), z = Math.min(b.length, Math.round(to * sr)), n = z - a, k = Math.min(Math.round(x * sr), a, n >> 1), o = c.createBuffer(b.numberOfChannels, n, sr);
  for (let ch = 0; ch < b.numberOfChannels; ch++) { const s = b.getChannelData(ch), d = o.getChannelData(ch); d.set(s.subarray(a, z)); for (let i = 0; i < k; i++) { const w = (i + 1) / k * Math.PI / 2; d[n - k + i] = d[n - k + i] * Math.cos(w) + s[a - k + i] * Math.sin(w); } } return o;
}

export const SNDMIX = {
  /** fetch and decode one effect */
  async sndLoad(n) {
    const r = await fetch(new URL('../snd/' + n + '.mp3', import.meta.url)); if (!r.ok) return null; const raw = await r.arrayBuffer(); let b = null; const OC = globalThis.OfflineAudioContext;
    if (HALF.has(n) && OC) { try { b = await new OC(1, 1, 24000).decodeAudioData(raw.slice(0)); } catch (e) { b = null; } } if (!b) b = await this.ctx.decodeAudioData(raw); const q = CIRCLE[n]; return q && b ? circle(this.ctx, b, ...q) : b;
  },
  /** the bus of the monsters' voices and the gains that step back under them; called once from init0 */
  mixInit(c, dk) {
    this.crDk = dk(this.fxDk);   /* an atomic blast still takes the air from a roar */
    this.crBus = c.createGain(); this.crBus.gain.value = CR_LV; const bq = (type, f, q, g) => { const b = c.createBiquadFilter(); b.type = type; b.frequency.value = f; b.Q.value = q; if (g) b.gain.value = g; return b; };
    /* the recorded growls lie almost wholly under 60 Hz, which few speakers play: the lowest is taken down (crSub carries what should be felt), the throat (300 to 1500 Hz) is lifted; overtones of the rumble are made in each voice (throatOf) */
    const hp = bq('highpass', 62, 0.75), th = bq('peaking', 620, 0.55, 9); this.wxCurve = new Float32Array(1024); for (let i = 0; i < 1024; i++) { const x = i / 511.5 - 1; this.wxCurve[i] = Math.tanh(6 * x + 2.5 * x * x); }
    this.crBus.connect(hp); hp.connect(th); th.connect(this.crDk);
    this.crSub = c.createGain(); this.crSub.gain.value = CR_SUB; this.crSub.connect(this.crDk);
  },
  isCry(name) { return CRY.has(name); },
  /** a roar near the listener: the effects, the sub-bass and the score step back while it lasts (a: 0..1, how much of the air it takes) */
  roarDuck(a, hold) {
    const c = this.ctx; if (!c || !this.roarDk || !(a > 0.08)) return; a = Math.min(1, a); const t = c.currentTime;
    for (const [n, k] of [[this.roarDk, 0.28] /* 3 dB: the blows of the same fight must keep their weight */, [this.roarDkM, 0.5]]) { const p = n.gain, lv = 1 - k * a; try { if (p.cancelAndHoldAtTime) p.cancelAndHoldAtTime(t); else { p.cancelScheduledValues(t); p.setValueAtTime(p.value, t); } p.setTargetAtTime(lv, t, 0.05); p.setTargetAtTime(1, t + hold, 0.45); } catch (e) { /* keep playing */ } }
  },
  /** one of `list` that this family did not play last (and that fits the size) */
  takeOf(key, list, B) {
    const L = this._tk || (this._tk = {}), ok = list.filter((q) => (!q[4] || B <= q[4]) && (!q[5] || B >= q[5]) && this.smp && this.smp[q[0]]); if (!ok.length) return null;
    const free = ok.length > 1 ? ok.filter((q) => q !== L[key]) : ok; return (L[key] = free[(Math.random() * free.length) | 0]);
  },
  /** the input of a voice for recorded takes: dry, and beside it the overtones of its rumble (before the distance, so a far roar keeps the law and the colour) */
  throatOf(v) {
    if (v.cm) return v.cm; const c = this.ctx, p = v.cm = c.createGain(), w = c.createWaveShaper(), h1 = c.createBiquadFilter(), h2 = c.createBiquadFilter(), g = c.createGain(); w.curve = this.wxCurve; h1.type = 'highpass'; h1.frequency.value = 190; h1.Q.value = 0.6; h2.type = 'lowpass'; h2.frequency.value = 1500; h2.Q.value = 0.5; g.gain.value = 0.3;
    p.connect(v.m); p.connect(w); w.connect(h1); h1.connect(h2); h2.connect(g); g.connect(v.m); if (v.nodes) v.nodes.push(p, w, h1, h2, g); return p;
  },
  /** play a take into a voice */
  takeTo(v, t, q, rate, len, g) {
    const c = this.ctx, b = this.smp[q[0]], s = c.createBufferSource(), e = c.createGain(), dur = Math.min(len, q[2] / rate, (b.duration - q[1]) / rate - 0.02); if (!(dur > 0.05)) return 0;
    const lv = g * dB(q[3]), a = Math.min(0.05, dur * 0.2); s.buffer = b; s.playbackRate.value = rate; e.gain.setValueAtTime(0.0001, t); e.gain.linearRampToValueAtTime(lv, t + a); e.gain.setValueAtTime(lv, t + dur * 0.62); e.gain.linearRampToValueAtTime(0.0001, t + dur);
    s.connect(e); e.connect(this.throatOf(v)); s.start(t, q[1]); s.stop(t + dur + 0.03); s.onended = () => { try { e.disconnect(); } catch (x) { /* gone */ } }; return dur;
  },
  /** the cry of a monster; false: no recording of it here (the synthesised one plays) */
  cry(kind, v, t, B, sp) {
    const V = VOICE[sp] || VOICE.deepmaw, q = this.smp && this.takeOf(sp + kind, V[kind], B); if (!q) return false; const hurt = kind === 'hurt', k = clamp(B / 0.9, 0, 1), lift = V.lift && hurt ? dB(du(V.lift[0], V.lift[1], k)) : 1, rate = fq(V.rate[0], V.rate[1], k) * (hurt ? 1.18 : kind === 'mutter' ? 1.2 : 1) * rnd(0.94, 1.07);
    const low = kind === 'mutter', len = hurt ? du(0.35, 1.1, k) : low ? du(0.7, 3.6, k) * rnd(0.7, 1) : du(V.len[0], V.len[1], k) * rnd(0.9, 1.1), d = this.takeTo(v, t, q, rate, len, lift); if (!d || hurt || low) return true;
    if (v.rich && k > 0.45) { const q2 = this.takeOf(sp + 'body', V.roar.filter((o) => o !== q), B); if (q2) this.takeTo(v, t + 0.04, q2, rate * 0.62, d, 0.55 * clamp((k - 0.45) * 3, 0, 1)); }   /* a second throat an octave down: the size of the chest */
    const f = fq(V.f[0], V.f[1], k) * rnd(0.95, 1.06); if (V.horn) this.horn(v, t, d, f, V.throat); else this.growl(v, t, d * 0.94, f, { g: V.throat * du(0.5, 1, k), sub: 0.42 });
    return true;
  },
  /** once a frame: monsters are not mute between fights. A rival near enough to be heard growls now and then from where it stands (you hear it before you see it); the hero mutters to itself, more seldom */
  mutters(g, P, dt) {
    this.mutT = (this.mutT === undefined ? 5 : this.mutT) - dt; if (this.mutT > 0) return; this.mutT = rnd(3.5, 8); const L = g.monsters; if (!L || P.human && !P.alive) return; let m = null, bg = 0.1;
    for (const o of L) { if (!o.alive || o.human || o === P || o.air || (o.stun > 0) || o.breathOn || o.nukeT > 0) continue; this._rs = o.R; const q = this.att(o.x, o.z, 2.2).g; this._rs = 0; if (q > bg && Math.random() < 0.75) { bg = q; m = o; } }
    if (m) { this.play('mutter', m.x, m.z, 1, m.R, m); return; } this.heroM = (this.heroM | 0) + 1; if (this.heroM % 3 === 0 && P.alive && !P.human && !P.breathOn && (P.palKey === 'deepmaw' || P.palKey === 'skritch')) this.play('mutter', null, null, 0.7, P.R, P);
  },
  /** FERROX: a ship's horn behind armour: a stack of saws on a fixed chord, driven, through the resonances of a steel case; it does not waver like a throat */
  horn(v, t, dur, f, g) {
    const c = this.ctx, B = v.B, out = this.env(t, dur, g, 0.05 + 0.08 * B, dur * 0.6), pre = c.createGain(), sh = c.createWaveShaper(), cv = new Float32Array(256); for (let i = 0; i < 256; i++) cv[i] = Math.tanh(2.6 * (i / 127.5 - 1)); sh.curve = cv; pre.gain.value = 0.4; pre.connect(sh); out.connect(v.m);
    for (const [ff, q, a] of [[fq(640, 210, B), 3, 1.1], [fq(1500, 620, B), 6, 0.9], [fq(3300, 1700, B), 9, 0.5]]) { const b = c.createBiquadFilter(), ga = c.createGain(); b.type = 'bandpass'; b.frequency.value = ff; b.Q.value = q; ga.gain.value = a; sh.connect(b); b.connect(ga); ga.connect(out); }
    for (const [r, a] of v.rich ? [[1, 1], [1.503, 0.7], [2.01, 0.5], [0.5, 0.8]] : [[1, 1], [1.503, 0.7]]) { const o = c.createOscillator(), og = c.createGain(); o.type = 'sawtooth'; og.gain.value = a * 0.5; o.frequency.setValueAtTime(f * r * 0.86, t); o.frequency.linearRampToValueAtTime(f * r, t + 0.09 + 0.1 * B); o.frequency.setValueAtTime(f * r, t + dur * 0.72); o.frequency.linearRampToValueAtTime(f * r * 0.8, t + dur); o.connect(og); og.connect(pre); o.start(t); o.stop(t + dur + 0.05); }
    this.nz(v.m, t, 0.18 + 0.3 * B, { type: 'bandpass', f0: 3800, f1: 1500, q: 0.7, g: 0.35 * g, att: 0.01 }); this.nz(v.m, t + dur * 0.8, 0.5 + 0.7 * B, { type: 'bandpass', f0: 2600, f1: 900, q: 0.6, g: 0.3 * g, att: 0.08 });   /* valves open and close */
    this.os(this.subOf(v), t, dur, { f0: Math.max(26, f * 0.5), f1: Math.max(22, f * 0.42), g: 0.8 * clamp(B * 1.6, 0, 1), att: 0.08, hold: dur * 0.6 });
  },
};
