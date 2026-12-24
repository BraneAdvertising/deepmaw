// Procedural WebAudio: spatial SFX + adaptive generative score. No audio files.
//
// Signal path (the MIX BUS: every sound in the game reaches the speakers through `mix`, the limiter and the safety clip; nothing joins after them)
//   voice (gain -> distance low-pass -> pan) -> sfxBus -> saturation -> low shelf -> glue compressor -> fxOut -+
//   footsteps (recorded layer, shared rumble bed) -> stepIn -> step duck -> sfxBus                             |
//   voice sub layer (gain) -------------------> subBus -> harmonics -> low-pass -> sub limiter -> subOut ------+-> impact duck -> voice duck -+
//   voice sends -> short room / long dark hall (convolvers) -> glue compressor                                                             |
//   a placed sound away from the hero (route): the same three chains again (farBus / farStep / farSub), fed 1 / FAR_T louder, trimmed by FAR_T -> fxOut / subOut
//   blasts, the charge, the great beam (bigSmp) -> bigBus ---------------------------------------------------------------------------------+-> mix -> limiter -> safety clip -> master -> speakers
//   recorded score, stingers, title music -> musOut -> impact duck -> voice duck ----------------------------------------------------------+
//   voice lines, flat stings (UI), the spotted stings -> voxBus -----------------------------------------------------------------------------+
// The sub layer skips the glue compressor so a seismic footstep does not pump the whole mix. The limiter is a fast compressor (Chrome's has ~6 ms look-ahead);
// the safety clip after it is transparent below 0.9 and can never pass 0.975, so |out| < 1 even when the limiter's attack lets a transient through.
// VOICE BUDGET (vBegin / vClose): every one-shot is a voice with a priority (PRI) times its level at the listener. The budget caps the voices, the live sources
// (what the audio thread has to render) and the concurrent sub-bass layers; when it is full the weakest voice (far, quiet, nearly over) is faded out and stopped
// to make room for a stronger one. A voice lets go of its nodes when its last source ends.
//
// DISTANCE (att): one law for every sound placed in the world. The listener is the camera; distance is measured in 3D (the camera's height over the hero counts)
// in units of the listener's yardstick L = the chase camera's arm (>= 5 hero radii), so it reads the same at every tier, from 2 m to thousands of km.
// u = distance / (L * carry), carry = a little of the cue's own reach (reach^0.12: a roar carries only a bit further than a footstep) and the sqrt of the source's size against the hero's.
// Level of a fight: flat in the near zone (u < 1: the hero and what is next to it), then u^-1.57 with an air loss that grows with distance (the law: -9 dB at 2 L,
// -21 at 5 L, -33 at 10 L; at the speakers, after the mix bus's compressors, a whole fight measures about -7 / -14..-16 / -23..-27, one sound alone about
// -8 / -17..-21 / -28..-32, tools/test/audio_distance.js; the 2 L figure is the far path's, see FAR PATH below); it fades to nothing by u = 18, past which the sound is not built at all (no voice, no place in the budget). The sub layer has no air loss.
// Huge events (reach >= 4: the atomic blasts, the charge, the great beam, the air raid) keep a longer law: 10 dB per doubling, u = distance / (L * reach^0.35), cut at u = 30.
// Low-pass from 20 kHz down to ~300 Hz far away (far fights are dull), stereo pan, more hall, and an arrival delay of up to 0.45 s for far events.
// Held sounds (a monster's Heat Ray, its atomic charge) follow their monster every frame (follow). Sounds with no position (the interface, the hero's milestones,
// voice lines, music) are never attenuated.
// Size: every recipe takes B (0..1, "bigness"): 0 = a 20 cm hatchling, 0.75 = a 280 m titan at the end of the city, 1 = a universe eater.
// B changes the character of a sound, not just its level: lower pitch, longer decay, more sub and more hall.
import { MusicEngine } from './music.js';
import { BANK } from './sndbank.js';
import { LOOPS } from './audioloops.js';
import { SNDMIX, TRIM, FILE, START, trimAt, CR_LV, CR_SUB } from './sndmix.js';   /* the level of every cue by size, the monsters' voices */
import { AMBIENCE, AMB_LV } from './ambience.js';   /* rooms, under water, the beds of town, sea, wind, space */
import { SCORE, TRK } from './score.js';   /* loops without a seam, the layers that follow calm, hunt, fight, boss */
import { CRUSH, BACK, BACK_CAP, SIREN, BG_LV } from './crush.js';   /* a hundred things breaking are one sound; the town's own voices keep their places */
import { stepSnd } from './footfall.js';   /* monster footsteps: deeper, longer and heavier up the whole size ladder */
const SFX_LV = 0.36, SUB_LV = 0.52, MUS_LV = 0.11, STING_LV = 0.5, BIG_LV = 0.42;   // mix: effects, sub-bass, the looping score, a one-off stinger, the blast recordings (bigBus)
const FX_OUT = 0.62, SUB_OUT = 0.5, MIX_LV = 1;   // headroom: the effects and the sub bus sit ~4 dB under the limiter, so that a busy normal fight rarely touches it (it used to work 3-5 dB on every big footstep)
// FAR PATH (route): the glue compressor and the sub limiter press a loud fight next to the hero down 4-8 dB, and their make-up gain lifts every quiet sound: a fight 2 L
// away used to read only 3-4 dB under the same fight at 1 L. A placed sound away from the hero goes through a copy of the same chain (saturation, low shelf, glue compressor;
// sub: saturation, filters, limiter) that hears it FAR_T times louder, so a fight 2 L away is compressed there as a fight 1 L away is on the main chain, and is then
// trimmed by FAR_T: the drop from 1 to 2 L is the distance law's, not 3-4 dB less. Farther out the copy compresses less and gives back as the main chain did before.
// Crossfade by distance from u = FAR_U0 (all main: the hero and what touches it) to FAR_U1 (all far).
const FAR_U0 = 1.25, FAR_U1 = 1.9, FAR_T = 0.36;
// voice priority (x the voice's level at the listener = its score in the budget). >= 50: never stolen (the interface, the hero's own milestones).
const PRI = { ui: 50, unlock: 50, tier: 50, win: 50, lose: 50, quake: 8, roar: 7, down: 7, mutter: 3, collapse: 6, explode: 6, swallow: 6, breath_on: 6, hurt: 5, boom: 5, bigsplash: 5, getup: 4, thud: 4, hit: 4, impact: 4, rumble: 4, chomp: 4, whirl: 4, tear: 4, thunder: 6, plate: 4, harvest: 5, clunk: 3, servo: 2, nibble: 2, steam: 2,
  dash: 3.5, jump: 3.5, topple: 3, crumble: 3, groan: 3, shell: 3, missile: 3, splash: 3, bite: 3, gulp: 3, breath_off: 3, step: 2.5, shatter: 2.5, metal: 2.5, debris: 2, glass: 2, crunch: 2, wade: 2, ext: 2, fire: 1.5, alarm: 1.5, crowd: 1.5, zap: 1.2, sizzle: 1, pop: 1, pinch: 1,
  atomic: 6, grab: 3, bones: 2, scream: 1.5, siren: 2, sirenPolice: 2, carAlarm: 1.2, boatHorn: 2, apedeath: 7, cine_impact: 8, cine_whoosh: 8 };   /* recordings played for a cue (sample) take the cue's priority; the Heat Ray's beam (atomic) holds on */
const fin = (v, d) => (Number.isFinite(v) ? v : d);   // no NaN / Infinity ever reaches an AudioParam
// a filter whose frequency is automated: coefficients once per 128-frame block instead of every sample (Chrome recomputes a sample-accurate biquad per sample, the
// largest cost in a busy mix; a step every 2.9 ms is inaudible on these sweeps)
const kr = (f) => { try { f.frequency.automationRate = 'k-rate'; f.Q.automationRate = 'k-rate'; } catch (e) { /* older engine: a-rate */ } return f; };

 // SOCIAL: staged adaptive score lives in music.js
const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
const AT_U0 = 1.0, AT_N = 12, AT_P = 1.57, AT_AIR = 0.065, AT_UC = 18, AT_CE = 0.12, AH_SUB = 0.7;   /* DISTANCE (a fight): flat near zone to AT_U0 (the hero is at ~0.9), a sharp knee (AT_N), then distance^-AT_P and an air loss of AT_AIR nepers per yardstick: the law is -8 dB at 2 L, -21 at 5 L, -33 at 10 L; a whole fight measures about -3..-4 / -12..-16 / -23..-27 at the speakers (the compressors and limiters of the mix bus take back a few dB of a loud near fight); cut at AT_UC. The cue's reach counts only as reach^AT_CE; the sub layer has no air loss (it carries a little further far away, not near) */
const AT_HUGE = 4, AH_U0 = 1.2, AH_P = 1.7, AH_UC = 30, AH_CE = 0.35;   /* DISTANCE (huge events, reach >= AT_HUGE: the blasts, the charge, the great beam, the air raid): the older, longer law, 10 dB per doubling, cut at 30 x reach^0.35 */
const midi = (n) => 440 * Math.pow(2, (n - 69) / 12);
const sm01 = (x) => { x = clamp(x, 0, 1); return x * x * (3 - 2 * x); };
const smooth = (x) => { x = clamp(x, 0, 1); return x * x * (3 - 2 * x); };
const fq = (hi, lo, B) => hi * Math.pow(lo / hi, clamp(B, 0, 1));   // geometric blend: B = 0 -> hi, B = 1 -> lo
const du = (a, b, B) => a + (b - a) * clamp(B, 0, 1);
const rnd = (a, b) => a + (b - a) * Math.random();
// local radius R in tier `tier` -> bigness 0..1 (tier 0 runs R 0.1 .. 120, every later tier 1.4 .. 30 at an ever larger real scale)
export function bigOf(R, tier = 0) {
  if (!(R > 0)) R = 1;
  if (!(tier > 0)) return 0.75 * clamp(Math.log(R / 0.1) / Math.log(1200), 0, 1);
  return 0.75 + 0.25 * clamp((tier - 1 + clamp(Math.log(R / 1.4) / Math.log(30 / 1.4), 0, 1)) / 5, 0, 1);
}
// SOCIAL: crowd / traffic cues -> [min gap between plays (s), voice lifetime (s), distance scale]; handled by cue() below
const CUES = { ooh: [1.2, 0.62, 2], gasp: [0.5, 0.4, 1.6], scream: [0.3, 0.6, 1.5], horn: [0.12, 0.55, 0.9], siren: [5.5, 1.9, 1.7], skid: [0.25, 0.55, 0.8], crash: [0.12, 0.9, 1] };
const OO = [[310, 6, 1], [870, 8, 0.5], [2250, 10, 0.1]], AH = [[730, 6, 1], [1090, 8, 0.6], [2440, 10, 0.2]], EE = [[270, 6, 1], [2290, 8, 0.5], [3010, 10, 0.15]];
const HORNS = [[392, 494], [349, 440], [440, 554], [330, 415]];
// mean power of a sawtooth run through parallel bandpass formants (the vowel() graph), averaged over the glide f0 -> f1 and the +-3 % vibrato: lets vowel() give every draw the same level
// whatever the random pitch (a harmonic landing on a narrow formant used to make some screams 15 dB louder than others)
function vowPow(f0, f1, vow, vib) {
  let P = 0, N = 0;
  for (let s = 0; s < 6; s++) {
    const fb = f0 + (f1 - f0) * (s + 0.5) / 6;
    for (let v = vib ? -1 : 0; v <= (vib ? 1 : 0); v++) {
      const f = fb * (1 + 0.03 * v); let p = 0;
      for (let k = 1; k * f < 7000; k++) { const fk = k * f; let h = 0; for (let j = 0; j < vow.length; j++) { const q = vow[j], x = fk / q[0] - q[0] / fk; h += q[2] * q[2] / (1 + q[1] * q[1] * x * x); } p += h / (k * k); }
      P += p; N++;
    }
  }
  return P / N;
}
// generated reverb impulse: decaying noise that gets darker along the tail (a real space loses its highs first) + a few early reflections
function makeIR(c, secs, pow, fc0, fc1, early) {
  const sr = c.sampleRate, len = Math.max(64, Math.floor(sr * secs)), ir = c.createBuffer(2, len, sr), a0 = 1 - Math.exp(-6.2832 * fc0 / sr), a1 = 1 - Math.exp(-6.2832 * fc1 / sr);
  for (let ch = 0; ch < 2; ch++) {
    const d = ir.getChannelData(ch); let y = 0;
    for (let i = 0; i < len; i++) { const u = i / len, a = a0 + (a1 - a0) * Math.sqrt(u); y += a * (Math.random() * 2 - 1 - y); d[i] = y * Math.pow(1 - u, pow) / Math.sqrt(a); }
    for (let r = 0; r < early; r++) { const i = Math.floor(sr * (0.006 + 0.022 * (r + Math.random()))); if (i < len) d[i] += (Math.random() < 0.5 ? -1 : 1) * 2.2 / (r + 1.5); }
  }
  return ir;
}
function shaper(c, fn, n = 1024) { const w = c.createWaveShaper(), cv = new Float32Array(n); for (let i = 0; i < n; i++) cv[i] = fn(i / (n - 1) * 2 - 1); w.curve = cv; return w; }

// one-shot table: name -> [min gap (s), voice life (s, at B = 0; grows with B), distance scale, wet (0 dry, 1 room, 2 hall), music duck 0..1, needs the sub layer]
const K = {
  step: [0.12, 0.35, 1.4, 2, 0, 1], thud: [0.1, 0.5, 1.6, 2, 0.15, 1], quake: [0.3, 1.4, 3, 2, 0.6, 1], roar: [0.25, 1.6, 1.8, 2, 0.45, 1], splash: [0.15, 0.6, 1.3, 1, 0, 1], bigsplash: [0.3, 1.0, 2, 2, 0.25, 1], wade: [0.16, 0.5, 1, 1, 0, 0],
  crunch: [0.05, 0.25, 1, 1, 0, 1], pop: [0.045, 0.1, 1, 0, 0, 0], bite: [0.08, 0.2, 1, 1, 0, 1], chomp: [0.1, 0.4, 1.3, 1, 0.12, 1], gulp: [0.1, 0.35, 1, 1, 0, 1], swallow: [0.3, 1.1, 2.5, 2, 0.5, 1],
  tear: [0.1, 0.45, 1.3, 1, 0.08, 1], plate: [0.1, 0.5, 1.4, 1, 0.1, 1], nibble: [0.05, 0.12, 0.9, 1, 0, 0], clunk: [0.12, 0.4, 1.3, 1, 0.08, 1], servo: [0.2, 0.7, 1.2, 1, 0, 0], harvest: [0.4, 1.0, 1.6, 2, 0.15, 1], steam: [0.3, 0.8, 1.3, 1, 0, 0],   /* MELEE */
  hit: [0.08, 0.35, 1.5, 1, 0.12, 1], hurt: [0.12, 0.5, 1.4, 1, 0.15, 1], mutter: [1, 2, 2.2, 2, 0, 0], whoosh: [0.15, 0.8, 1.3, 1, 0, 0], down: [0.4, 1.2, 2.5, 2, 0.4, 1], getup: [0.4, 0.7, 1.6, 1, 0, 1], pinch: [0.1, 0.15, 1, 0, 0, 0], zap: [0.1, 0.4, 1.2, 1, 0, 0],
  dash: [0.2, 0.6, 1.3, 1, 0, 1], jump: [0.2, 0.45, 1.3, 1, 0, 1], whirl: [0.3, 0.95, 1.5, 1, 0.1, 1], breath_on: [0.2, 0.7, 2, 2, 0.3, 1], breath_off: [0.2, 0.6, 2, 2, 0, 0],
  crumble: [0.09, 0.6, 1.5, 2, 0.1, 1], collapse: [0.5, 2.8, 3, 2, 0.6, 1], debris: [0.12, 0.8, 1.4, 1, 0, 0], groan: [0.5, 1.4, 2, 2, 0, 1], rumble: [0.6, 2.2, 3, 2, 0.2, 1], topple: [0.12, 0.7, 1.4, 1, 0.08, 1],
  explode: [0.08, 0.9, 2.2, 2, 0.4, 1], boom: [0.06, 0.8, 2, 2, 0.3, 1], impact: [0.08, 0.4, 1.4, 1, 0, 1], shell: [0.1, 0.35, 1.8, 1, 0, 1], missile: [0.15, 0.9, 1.6, 1, 0, 0],
  glass: [0.07, 0.35, 1, 1, 0, 0], shatter: [0.15, 0.9, 1.5, 2, 0, 1], metal: [0.1, 0.6, 1.2, 1, 0, 1], fire: [0.18, 0.5, 1, 1, 0, 0], sizzle: [0.12, 0.5, 1, 0, 0, 0], alarm: [0.5, 0.9, 1, 1, 0, 0],
  thunder: [0.4, 5.5, 1000, 2, 0.3, 1],   /* WEATHER */ jetpass: [1.6, 3.2, 3.5, 2, 0.1, 0], sonic: [1.2, 1.4, 4, 2, 0.3, 1], megaphone: [5, 2.1, 1.7, 1, 0, 0], brown: [0.6, 1.1, 2.4, 1, 0, 0],   /* SIEGE */
  unlock: [0.2, 1.4, 1000, 2, 0.3, 1], tier: [0.2, 1.3, 1000, 2, 0.35, 1], ui: [0.03, 0.12, 1000, 0, 0, 0], win: [1, 3.6, 1000, 2, 0.7, 1], lose: [1, 3.4, 1000, 2, 0.7, 1],
};

// loudness trim by size [tiny, colossal]: the same cue is quieter as well as brighter / shorter for a hatchling
const LV = { quake: [0.5, 1], rumble: [0.2, 0.9], groan: [0.35, 0.85], down: [0.45, 1], swallow: [0.5, 0.9], breath_on: [0.4, 0.8], topple: [0.5, 0.9], getup: [0.55, 0.9], hurt: [0.55, 0.9], collapse: [0.45, 1], explode: [0.75, 1], boom: [0.75, 1],
  splash: [0.5, 1], bigsplash: [0.6, 1], shatter: [0.6, 0.9], zap: [0.5, 0.5], sizzle: [0.5, 0.5], tier: [0.75, 0.75], win: [0.8, 0.8], unlock: [0.9, 0.9], glass: [1.5, 1.5], bite: [1.8, 1], crunch: [3, 1], roar: [0.7, 1] };
export class GameAudio {
  constructor() {
    this.ctx = null; this.vol = 0.8; this.muted = false; this.last = {}; this.cam = { x: 0, z: 0, yaw: 0, R: 1, h: 0, L: 16, hr: 0 }; this._rs = 0; this._att = { g: 1, gs: 1, fc: 20000, pan: 0, dl: 0, u: 0 }; this.intensity = 0; this.musicOn = false; this.loops = {}; this.vl = []; this.xv = 0; this.srcLive = 0; this._cv = null; this.ready = false;
    // SOCIAL: music state (see music.js); _sc is the reused scene object, ctx0 lets tests inject an OfflineAudioContext
    this.music = null; this.ctx0 = null; this.lite = false; this._sceneDriven = false; this._sc = { stage: 0, form: 0, tier: 0, danger: 0, mood: 'day' };
    this.heroR = 0; this.cap = 28; this.srcCap = 96; this.subCap = 4; this.stepSubCap = 2; this.stats = { played: 0, dropped: 0, stolen: 0, subCut: 0, unknown: 0, errors: 0, culled: 0 }; this.dropBy = {}; this._trim = 1; this._src = null;
  }
  init() { this.init0(); this.loadSamples(); }
  init0() {
    if (this.ctx) { this.resume(); return; }
    try {
      const AC = window.AudioContext || window.webkitAudioContext; if (!AC && !this.ctx0) return; const c = (this.ctx = this.ctx0 || new AC()); // SOCIAL: ctx0 = injected context (offline render tests)
      try { if (navigator.audioSession) navigator.audioSession.type = 'playback'; } catch (e) {} // iOS 17+: the ringer switch must not mute the game
      c.onstatechange = () => { try { if (this.onState) this.onState(c.state); } catch (e) {} }; // 'interrupted' (call, Siri, lock) / 'suspended' -> UI shows a tap-to-enable chip
      try { this.lite = this.lite || !!(window.matchMedia && window.matchMedia('(pointer: coarse)').matches); } catch (e) { /* keep */ } // SOCIAL: phones get a lighter score (fewer voices)
      const lite = this.lite; this.cap = lite ? 18 : 28; this.srcCap = lite ? 56 : 96; this.subCap = lite ? 3 : 4; this.stepSubCap = lite ? 1 : 2; this.poly = lite ? 3 : 5; this.nlive = {};
      // VOICE BUDGET: every source made while a voice is being built belongs to it (its count is the render cost; its end frees the voice). cutMark wraps these again (it chains).
      for (const fn of ['createBufferSource', 'createOscillator']) { const f0 = c[fn].bind(c); c[fn] = () => { const n = f0(); if (this._cv) this.vTrack(this._cv, n); return n; }; }
      this.deadSub = c.createGain();   /* a sub layer the budget refused: nz / os build nothing into it */
      // ---- output chain: mix -> limiter -> safety clip -> master (volume) -> speakers ----
      this.master = c.createGain(); this.master.gain.value = this.muted ? 0 : this.vol; this.master.connect(c.destination);
      this.clip = shaper(c, (x) => { const a = Math.abs(x), t = 0.9, L = 0.995; return Math.sign(x) * (a < t ? a : t + (L - t) * Math.tanh((a - t) / (L - t))); }, 2048); this.clip.oversample = '2x'; this.clip.connect(this.master);
      this.lim = c.createDynamicsCompressor(); this.lim.threshold.value = -3.5; this.lim.knee.value = 2; this.lim.ratio.value = 20; this.lim.attack.value = 0.001; this.lim.release.value = 0.2;   /* with Chrome's make-up gain the ceiling is ~0.87: under the safety clip's knee */ this.lim.connect(this.clip);
      this.mix = c.createGain(); this.mix.gain.value = MIX_LV; this.mix.connect(this.lim);
      // ducks: impact (an atomic blast takes the air) and voice (a line is being said); one gain each so the two never fight over one automation timeline
      const dk = (to) => { const g = c.createGain(); g.gain.value = 1; g.connect(to); return g; };
      this.airInit(c);   /* the lens under water: lensF over the effects, lensM over the score */ this.fxDkV = dk(this.lensF); this.fxDk = dk(this.fxDkV); this.musDkV = dk(this.lensM); this.musDk = dk(this.musDkV);
      this.musOut = c.createGain(); this.musOut.gain.value = 1; this.roarDkM = dk(this.musDk); this.musOut.connect(this.roarDkM);   /* the recorded score, the stingers, the title music */
      this.voxBus = c.createGain(); this.voxBus.gain.value = 1; this.voxBus.connect(this.mix); this.voBus = c.createGain(); this.voBus.connect(this.voxBus);   /* voice lines (voBus: the player's Voices level), flat stings, the spotted / lost stings */
      this.bigBus = c.createGain(); this.bigBus.gain.value = BIG_LV; this.bigBus.connect(this.lensF);   /* blasts, the charge, the great beam: loud, but under the limiter now */
      this.fxOut = c.createGain(); this.fxOut.gain.value = FX_OUT; this.roarDk = dk(this.fxDk); this.fxOut.connect(this.roarDk); this.mixInit(c, dk); this.airEcho(c); this.crushInit(c);   /* the monsters' voices: beside the effects, which step back under them (js/sndmix.js roarDuck) */
      this.comp = c.createDynamicsCompressor(); this.comp.threshold.value = -17; this.comp.knee.value = 14; this.comp.ratio.value = 3.2; this.comp.attack.value = 0.012; this.comp.release.value = 0.24; this.comp.connect(this.fxOut);
      // ---- sfx bus: saturation for weight, low shelf for body ----
      this.shelf = c.createBiquadFilter(); this.shelf.type = 'lowshelf'; this.shelf.frequency.value = 130; this.shelf.gain.value = 4; this.shelf.connect(this.comp);
      const satF = (x) => Math.tanh(1.3 * x) / Math.tanh(1.3); this.sat = shaper(c, satF); this.sat.connect(this.shelf);
      this.sfxBus = c.createGain(); this.sfxBus.gain.value = SFX_LV; this.sfxBus.connect(this.sat);
      this.stepDk = c.createGain(); this.stepDk.gain.value = 1; this.stepDk.connect(this.sfxBus); this.stepIn = c.createGain(); this.stepIn.gain.value = 1; this.stepIn.connect(this.stepDk);   /* footsteps: their own duck (they step back first under a blast) */
      // ---- sub bus: asymmetric saturation adds 2nd / 3rd harmonics (so 35 Hz still reads on small speakers), own limiter, skips the glue compressor ----
      this.subLim = c.createDynamicsCompressor(); this.subLim.threshold.value = -12; this.subLim.knee.value = 6; this.subLim.ratio.value = 12; this.subLim.attack.value = 0.004; this.subLim.release.value = 0.16;
      this.subOut = c.createGain(); this.subOut.gain.value = (lite ? 0.8 : 1) * SUB_OUT; this.subLim.connect(this.subOut); this.subOut.connect(this.roarDk);
      const slp = c.createBiquadFilter(); slp.type = 'lowpass'; slp.frequency.value = 380; slp.Q.value = 0.5; slp.connect(this.subLim);
      const shp = c.createBiquadFilter(); shp.type = 'highpass'; shp.frequency.value = 20; shp.Q.value = 0.5; shp.connect(slp);
      const subSatF = (x) => { const y = x + 0.45 * x * x; return Math.tanh(1.7 * y) / Math.tanh(1.7); }; this.subSat = shaper(c, subSatF); this.subSat.connect(shp);
      this.subBus = c.createGain(); this.subBus.gain.value = SUB_LV; this.subBus.connect(this.subSat);
      // sub harmonics: the same sub signal driven hard and band-limited to 170 Hz - 1.3 kHz. A phone speaker cannot play 40 Hz, but it plays this, and the ear fills in the fundamental
      const subHarmOf = (from, to) => { const hx = shaper(c, (x) => Math.tanh(5 * x + 2.2 * x * x)), hh = c.createBiquadFilter(), hl = c.createBiquadFilter(), hg = c.createGain(); hh.type = 'highpass'; hh.frequency.value = 170; hh.Q.value = 0.6; hl.type = 'lowpass'; hl.frequency.value = 1300; hl.Q.value = 0.5; hg.gain.value = 0.2; from.connect(hx); hx.connect(hh); hh.connect(hl); hl.connect(hg); hg.connect(to); return hg; }; this.subHarm = subHarmOf(this.subBus, this.comp);
      // ---- far path (route): the same chain again, fed FAR_T times louder and trimmed by FAR_T after its compressors ----
      { const F = this.farFx = {}, trim = (to) => { const n = c.createGain(); n.gain.value = FAR_T; n.connect(to); return n; };
        F.comp = c.createDynamicsCompressor(); for (const k of ['threshold', 'knee', 'ratio', 'attack', 'release']) F.comp[k].value = this.comp[k].value; F.comp.connect(trim(this.fxOut));
        F.shelf = c.createBiquadFilter(); F.shelf.type = 'lowshelf'; F.shelf.frequency.value = 130; F.shelf.gain.value = 4; F.shelf.connect(F.comp); F.sat = shaper(c, satF); F.sat.connect(F.shelf);
        this.farBus = c.createGain(); this.farBus.gain.value = SFX_LV / FAR_T; this.farBus.connect(F.sat);
        this.farStepDk = c.createGain(); this.farStepDk.gain.value = 1; this.farStepDk.connect(this.farBus); this.farStep = c.createGain(); this.farStep.gain.value = 1; this.farStep.connect(this.farStepDk);
        F.lim = c.createDynamicsCompressor(); for (const k of ['threshold', 'knee', 'ratio', 'attack', 'release']) F.lim[k].value = this.subLim[k].value; F.lim.connect(trim(this.subOut));
        const lp = c.createBiquadFilter(), hp = c.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = 380; lp.Q.value = 0.5; lp.connect(F.lim); hp.type = 'highpass'; hp.frequency.value = 20; hp.Q.value = 0.5; hp.connect(lp);
        F.subSat = shaper(c, subSatF); F.subSat.connect(hp); this.farSub = c.createGain(); this.farSub.gain.value = SUB_LV / FAR_T; this.farSub.connect(F.subSat); subHarmOf(this.farSub, F.comp);
        this.farOf = new Map([[this.sfxBus, this.farBus], [this.stepIn, this.farStep], [this.subBus, this.farSub]]); }
      // ---- music bus with ducking ----
      this.duckG = c.createGain(); this.duckG.gain.value = 1; this.musU = c.createGain(); this.duckG.connect(this.musU); this.musU.connect(this.comp);
      this.musBus = c.createGain(); this.musBus.gain.value = 0.26; this.musBus.connect(this.duckG);
      // ---- reverbs: `verb` = the hall the score uses; verbL = long dark hall for huge events; verbS = short room for small ones ----
      this.verb = c.createConvolver(); this.verb.buffer = makeIR(c, 2.4, 2.4, 7000, 1400, 0); this.verbG = c.createGain(); this.verbG.gain.value = 0.35; this.verb.connect(this.verbG); this.verbG.connect(this.comp);
      { const v = c.createGain(); this.musBus.connect(v); v.connect(this.verb); this.musV = v; }
      if (lite) { this.verbL = this.verb; this.verbS = null; } else {
        this.verbL = c.createConvolver(); this.verbL.buffer = makeIR(c, 4.6, 2.0, 2600, 320, 0); const lg = this.roomL = c.createGain(); lg.gain.value = 0.5; this.verbL.connect(lg); this.verbLG = c.createGain(); lg.connect(this.verbLG); this.verbLG.connect(this.comp);   /* room (js/ambience.js), then the player's own level (setMix) */
        this.verbS = c.createConvolver(); this.verbS.buffer = makeIR(c, 0.8, 2.4, 9000, 2200, 7); const sg = this.roomS = c.createGain(); sg.gain.value = 0.3; this.verbS.connect(sg); this.verbSG = c.createGain(); sg.connect(this.verbSG); this.verbSG.connect(this.comp);
      }
      // ---- source buffers: white noise, brown noise (rumble) and "dust" (sparse grains: rubble, shards, gravel, crackle) ----
      const sr = c.sampleRate, nb = c.createBuffer(1, sr * 2, sr), nd = nb.getChannelData(0); for (let i = 0; i < nd.length; i++) nd[i] = Math.random() * 2 - 1; this.noiseBuf = nb;
      const bb = c.createBuffer(1, sr * 3, sr), bd = bb.getChannelData(0); { let y = 0, pk = 0; for (let i = 0; i < bd.length; i++) { y = (y + 0.02 * (Math.random() * 2 - 1)) / 1.02; bd[i] = y; if (Math.abs(y) > pk) pk = Math.abs(y); } const k = 0.9 / pk; for (let i = 0; i < bd.length; i++) bd[i] *= k; } this.brownBuf = bb;
      const db = c.createBuffer(1, sr * 3, sr), dd = db.getChannelData(0); { let left = 0, amp = 0; for (let i = 0; i < dd.length; i++) { if (left <= 0 && Math.random() < 0.0035) { left = 4 + Math.floor(Math.random() * 14); amp = Math.pow(Math.random(), 2); } if (left > 0) { dd[i] = (Math.random() * 2 - 1) * amp * Math.min(1, left / 6); left--; } } } this.dustBuf = db;
      this.grit = (x) => Math.tanh(3.2 * x + 0.6 * x * x * x); // voice-level distortion curve (roar, beam)
      this.ready = true; if (this.mx) this.setMix();
    } catch (e) { console.warn('audio init failed', e); this.ctx = null; }
  }
  resume() { if (this.ctx && this.ctx.state !== 'running') { try { const p = this.ctx.resume(); if (p && p.catch) p.catch(() => {}); } catch (e) {} } }
  setVolume(v) { this.vol = v; if (this.master) this.master.gain.setTargetAtTime(this.muted ? 0 : v, this.ctx.currentTime, 0.05); }
  setMuted(m) { this.muted = m; if (this.master) this.master.gain.setTargetAtTime(m ? 0 : this.vol, this.ctx.currentTime, 0.05); }
  // ---------- recorded samples (snd/*.mp3): fetched once after the context exists; everything falls back to the synth until they arrive ----------
  loadSamples() {
    if (this.smp || !this.ctx || typeof fetch !== 'function') return; this.smp = {}; this.growlT = 8;
    for (const n of ['scream', 'scream_m2', 'scream_m3', 'scream_w1', 'scream_w2', 'scream_w3', 'scream_w4', 'police', 'ambulance', 'airraid', 'swim', 'growl', 'growl2', 'atomic', 'stomp', 'nuke_charge', 'nuke_laser', 'nuke_ex1', 'nuke_ex2']) this.sndLoad(n).then((b) => { if (b) this.smp[n] = b; }).catch(() => {});
  }
  /** one-shot sample: distance-attenuated, optional slice (off, dur) with a fade out. Returns { s, g } or null. */
  sample(name, x, z, vol = 1, rate = 1, off = 0, dur = 0, carry = 0, held = false) {   /* carry: the recording's reach (DISTANCE: 1 a footstep, 2-3 a roar or a collapse); 0 = that of the cue it plays for. held: a sound that follows its source (see follow) */
    const b = this.smp && this.smp[name], c = this.ctx; if (!b || !c || this.muted) return null; if (START[name] && !(off > START[name])) off = START[name]; const q = this._pname && (K[this._pname] || CUES[this._pname]), A = this.att(x, z, carry || (q ? q[2] : 1)), fc = A.fc, pan = A.pan, dl = A.dl, g0 = A.g, u0 = A.u; const v = fin(vol * A.g * this._trim * (FILE[name] ? Math.pow(10, FILE[name] / 20) : 1), 0); if (v < 0.012) { if (x != null && vol > 0.012) this.stats.culled++; return null; }
    const nm = this._pname || name, r = this.vBegin(nm, PRI[nm] || 3, v, dl + (dur > 0 ? dur : Math.min(6, b.duration / Math.max(0.3, rate)))); if (!r) return null; r.held = held;   /* VOICE BUDGET: a recording is a voice like any other */
    try {
      const s = c.createBufferSource(), g = c.createGain(), t = c.currentTime + dl, N = [g]; s.buffer = b; s.playbackRate.value = fin(rate, 1); g.gain.setValueAtTime(0.0001, t); g.gain.linearRampToValueAtTime(v, t + 0.04);
      if (dur > 0) { g.gain.setValueAtTime(v, t + dur * 0.7); g.gain.linearRampToValueAtTime(0.0001, t + dur); }
      s.connect(g); const node = this.dChain(g, fc, pan, N, held); this.route(node, u0, this._bg ? this.bgBus : this.sfxBus, N, held); s.start(t, Math.max(0, Math.min(fin(off, 0), b.duration - 0.05))); if (dur > 0) s.stop(t + dur + 0.05); r.nodes = N; r.fade = [g.gain]; return held ? this.heldOf({ s, g, v }, N, g0) : { s, g, v };
    } finally { this.vClose(r); }
  }
  /** DISTANCE: after a voice's gain, the distance low-pass and the pan (only when they do something); returns the node to connect onward */
  dChain(node, fc, pan, N, held = false) {
    const c = this.ctx; if (held) { const dg = c.createGain(); node.connect(dg); node = dg; N.push(dg); N.dg = dg; }   /* LOOPS: a held sound gets all three nodes, so that follow() can move it */
    if (held || fc < 15000) { const lp = c.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = fc; lp.Q.value = 0.5; node.connect(lp); node = lp; N.push(lp); N.lp = lp; }
    if ((held || Math.abs(pan) > 0.04) && c.createStereoPanner) { const p = c.createStereoPanner(); p.pan.value = pan; node.connect(p); node = p; N.push(p); N.pn = p; } return node;
  }
  /** FAR PATH: share of a sound at distance u (yardsticks) that takes the far path */
  fwt(u) { return smooth((fin(u, 0) - FAR_U0) / (FAR_U1 - FAR_U0)); }
  /** FAR PATH: connect a placed sound's last node to its bus (sfxBus, stepIn, subBus) or to that bus's far path, by distance; in the crossfade both, through two gains
   *  (1 - w, w: the two paths carry the same signal, so the level is continuous as a sound crosses over). held: always both, so that follow() can move it. Other buses: as given. */
  route(node, u, bus, N, held = false) {
    const far = this.farOf && this.farOf.get(bus), w = far ? this.fwt(u) : 0; if (!far || (!held && w <= 0)) { node.connect(bus); return; } if (!held && w >= 1) { node.connect(far); return; }
    const c = this.ctx, a = c.createGain(), b = c.createGain(); a.gain.value = 1 - w; b.gain.value = w; node.connect(a); node.connect(b); a.connect(bus); b.connect(far); if (N) { N.push(a, b); N.fa = a; N.fb = b; }
  }
  /** the effects buses and their levels (pause, hush, stinger duck) */
  busLv() { const k = this.mx ? this.mx.sfx : 1; return [[this.sfxBus, SFX_LV * k], [this.subBus, SUB_LV * k], [this.farBus, SFX_LV / FAR_T * k], [this.farSub, SUB_LV / FAR_T * k], [this.crBus, CR_LV * k], [this.crSub, CR_SUB * k], [this.ambBus, AMB_LV * k], [this.bgBus, BG_LV * k]]; }
  /** the player's own mix (js/prefs.js): music, effects, voices, 0..1 each, on top of the volume */
  setMix(m) {
    this.mx = m || this.mx; const M = this.mx, c = this.ctx; if (!M || !c || !this.mix) return; const t = c.currentTime, to = (n, v) => { if (n) n.gain.setTargetAtTime(v, t, 0.05); };
    to(this.musOut, M.mus); to(this.musU, M.mus); to(this.musV, M.mus); to(this.voBus, M.vox); to(this.bigBus, BIG_LV * M.sfx); if (this.verbLG) to(this.verbLG, M.sfx); if (this.verbSG) to(this.verbSG, M.sfx); if (this.flatBus) to(this.flatBus, this.flatBus._lv * M.sfx); this.sfxLevel(this.sfxPaused);
  }
  /** LOOPS: the handle of a held sound: its distance nodes and the level it started at (follow() sets the distance gain to now / start) */
  heldOf(h, N, g0) { h.dg = N.dg; h.lp = N.lp || null; h.pn = N.pn || null; h.fa = N.fa || null; h.fb = N.fb || null; h.g0 = g0; h.done = false; try { h.s.addEventListener('ended', () => { h.done = true; }); } catch (e) { /* old engine */ } return h; }
  /** LOOPS: once a frame (from ambient): every held sound that belongs to a monster (the Heat Ray, the atomic charge and its layers) follows it. Level, low-pass and pan are set again
   *  from where the monster is now and where the listener is now; a monster that died, went down or lost its beam / charge without saying so is faded out (0.16 s). */
  follow() {
    const c = this.ctx; if (!c) return 0; const t = c.currentTime; let n = 0;
    const move = (m, h) => { if (!h || h.done || !h.dg) return; this._rs = m.R > 0 ? m.R : 0; const A = this.att(m.x, m.z, h.cy || 2), r = h.g0 > 0 ? A.g / h.g0 : 0; this._rs = 0;
      try { h.dg.gain.setTargetAtTime(fin(Math.min(r, 400), 0), t, 0.05); if (h.lp) h.lp.frequency.setTargetAtTime(A.fc, t, 0.05); if (h.pn) h.pn.pan.setTargetAtTime(A.pan, t, 0.05); if (h.fa) { const w = this.fwt(A.u); h.fa.gain.setTargetAtTime(1 - w, t, 0.05); h.fb.gain.setTargetAtTime(w, t, 0.05); } n++; } catch (e) { /* ended */ } };
    if (this.beamS) for (const [m, h] of [...this.beamS]) { if (!m || typeof m !== 'object') continue; if (h.done) { this.beamS.delete(m); continue; } if (m.alive === false || m.breathOn === false) { this.beamSnd(m, false); continue; } move(m, h); move(m, h.ini); }
    if (this.chgS) for (const [m, h] of [...this.chgS]) { if (!m || typeof m !== 'object') continue; if (h.done && !(h.lay || []).some((o) => !o.done)) { this.chgS.delete(m); continue; } if (m.alive === false || !(m.nukeT > 0)) { this.nukeCharge(m, false); continue; } move(m, h); for (const o of h.lay || []) move(m, o); }
    if (this.airH) this.airSet();   /* the air-raid siren: its tower stays, the listener moves */
    return n;
  }
  /** LOOPS: the held sounds end with the game (a new match, the title screen) */
  endHeld() { for (const M of [this.beamS, this.chgS]) if (M) for (const m of [...M.keys()]) { if (M === this.beamS) this.beamSnd(m, false); else this.nukeCharge(m, false); } }
  // ---------- the two breaths ----------
  /** the Heat Ray's sound, one per monster: starts with the beam, and is gone a fraction of a second after the beam stops */
  beamSnd(key, on, x, z) {
    const M = this.beamS || (this.beamS = new Map()), c = this.ctx, old = M.get(key); if (!c) return;
    if (old) { M.delete(key); for (const o of [old, old.ini]) { if (!o) continue; try { const t = c.currentTime; o.g.gain.cancelScheduledValues(t); o.g.gain.setValueAtTime(o.g.gain.value, t); o.g.gain.linearRampToValueAtTime(0.0001, t + 0.16); o.s.stop(t + 0.2); } catch (e) { /* ended */ } } }   /* the ignition crack (3 s) goes with it */
    if (on) { this._rs = key && key.R > 0 ? key.R : 0; const bB = this.big(key && key.R);   /* a titan's ray is deeper and stronger than a hatchling's */ const a = this.sample('atomic', x, z, 0.26 * du(0.35, 1, bB / 0.6) /* held, it leaves room for what it hits and for the town: 4 dB under a roar, not over it */, fq(1, 0.68, bB), 0, 0, 2, true), ini = this.laserInit ? this.laserInit(x, z) : null; this._rs = 0; if (ini) ini.cy = 2.5; if (a) { try { a.s.loop = true; } catch (e) { /* once is better than nothing */ } /* it lasts as long as the ray does (it used to fall silent after 5.6 s) */ a.cy = 2; a.ini = ini; M.set(key, a); } }   /* LOOPS: held: follow() keeps the beam and its crack on the monster every frame */
  }
  /** a sample that has to cut through everything (charging, the great beam, atomic blasts): its own bus, straight to the master */
  bigSmp(name, x, z, vol = 1, off = 0, fade = 0.02, rate = 1, held = false) {
    const b = this.smp && this.smp[name], c = this.ctx; if (!b || !c || this.muted || !this.master) return null; const A = this.att(x, z, 4), fc = A.fc, pan = A.pan, dl = A.dl, g0 = A.g, v = fin(vol * A.g, 0); if (v < 0.012) { if (x != null) this.stats.culled++; return null; }   /* DISTANCE: the blasts carry furthest (carry 4), but they too fall off and are cut */
    if (!this.bigBus) { this.bigBus = c.createGain(); this.bigBus.gain.value = BIG_LV; this.bigBus.connect(this.mix || this.master); }
    const s = c.createBufferSource(), g = c.createGain(), t = c.currentTime + dl, N = [g]; s.buffer = b; s.playbackRate.value = rate; g.gain.setValueAtTime(0.0001, t); g.gain.linearRampToValueAtTime(v, t + fade); s.connect(g); this.dChain(g, fc, pan, N, held).connect(this.bigBus); s.start(t, Math.min(off, b.duration - 0.05)); s.onended = () => { for (const n of N) { try { n.disconnect(); } catch (e) { /* gone */ } } }; const h = { s, g, v, dl }; if (held) { this.heldOf(h, N, g0); h.cy = 4; } return h;
  }
  /** charging: the last `dur` seconds of the charge-up recording, so that it peaks exactly as the silence falls */
  nukeCharge(key, on, x, z, dur) {
    const M = this.chgS || (this.chgS = new Map()), c = this.ctx, old = M.get(key); if (!c) return;
    if (old) { M.delete(key); for (const o of [old, ...(old.lay || [])]) try { const t = c.currentTime; o.g.gain.cancelScheduledValues(t); o.g.gain.setValueAtTime(o.g.gain.value, t); o.g.gain.linearRampToValueAtTime(0.0001, t + 0.12); o.s.stop(t + 0.15); } catch (e) { /* ended */ } }
    if (!on || !this.smp || !this.smp.nuke_charge) return; const b = this.smp.nuke_charge; this._rs = key && key.R > 0 ? key.R : 0; const a = this.bigSmp('nuke_charge', x, z, 0.85, Math.max(0, b.duration - dur), 0.3, 1, true); this._rs = 0; if (!a) return;   /* LOOPS: held (follow) */
    const t = c.currentTime; a.g.gain.setValueAtTime(a.v, t + dur - 0.04); a.g.gain.linearRampToValueAtTime(0.0001, t + dur); try { a.s.stop(t + dur + 0.02); } catch (e) { /* short file */ } if (this.chargeLayers) { this._rs = key && key.R > 0 ? key.R : 0; a.lay = this.chargeLayers(key, x, z, dur); this._rs = 0; } M.set(key, a);
  }
  /** dead silence: effects, sub and music all drop out for `pre` seconds (the breath fires into it), then stay out for `hold` more while the beam and the blast own the air */
  /** a cut-scene starts (Cine.play): every sound source made from now on is noted, so that a skipped scene can end its own sounds (cutStop). cutEnd forgets them (the scene ran its course). */
  cutMark() {
    const c = this.ctx; if (!c) return; const A = this;
    if (!c._dmCut) { c._dmCut = true; for (const fn of ['createBufferSource', 'createOscillator']) { const f0 = c[fn].bind(c); c[fn] = function () { const n = f0(), L = A.cutL; if (L) { if (L.length > 900) L.splice(0, 300); L.push(n); const st = n.stop.bind(n); n.stop = function (t) { n._dmStop = 1; return st(t); }; } return n; }; } }
    this.cutL = [];
  }
  cutEnd() { this.cutL = null; }
  /** the scene was skipped: its one-shot sounds stop now (a 50 ms dip, no click). Loops that were started without an end (ambience, the score) and the music's own notes play on. */
  cutStop() {
    const L = this.cutL, c = this.ctx; this.cutL = null; this.cutGen = (this.cutGen | 0) + 1; if (!L || !c || !L.length) return; const t = c.currentTime; let n = 0, sting = false;
    for (const s of L) { if (s._dmKeep) continue; const one = s._dmStop || (s.buffer && !s.loop); if (!one) continue; if (s._dmSting) sting = true; try { s.stop(t + 0.06); n++; } catch (e) { /* never started, or over */ } }
    if (!n) return; if (t < (this.hushEnd || 0)) this.hushEnd = t;   /* the skipped scene's hush ends with it (sfxLevel below would otherwise put it back) */
    if (sting) { this.duckEnd = t; this.stingEnd = t; if (this.trkBus) { const G = this.trkBus.gain; G.cancelScheduledValues(t); G.setTargetAtTime(1, t + 0.1, 0.8); } }   /* a stinger that was cut gives the score back */
    const p = this.sfxPaused ? 0 : t < (this.duckEnd || 0) ? 0.35 : 1;
    for (const [b, lv] of this.busLv()) { if (!b) continue; const G = b.gain; try { G.cancelScheduledValues(t); G.setValueAtTime(G.value, t); G.linearRampToValueAtTime(0, t + 0.05); G.setTargetAtTime(lv * p, t + 0.09, 0.04); } catch (e) { /* keep playing */ } }
    setTimeout(() => { try { this.sfxLevel(this.sfxPaused); } catch (e) { /* gone */ } }, 260);
    return n;
  }
  hush(pre, hold) {
    const c = this.ctx; if (!c) return; const t = c.currentTime, back = t + pre + hold, duck = this.duckEnd || 0, inDuck = back < duck, p = this.sfxPaused ? 0 : inDuck ? 0.35 : 1; this.hushEnd = back;
    const cut = (G, lv, tc) => { G.cancelScheduledValues(t); G.setValueAtTime(G.value, t); G.linearRampToValueAtTime(0, t + 0.05); G.setTargetAtTime(lv, back, tc); };
    for (const [b, lv] of this.busLv()) { if (!b) continue; cut(b.gain, lv * p, 0.7); if (inDuck && !this.sfxPaused) b.gain.setTargetAtTime(lv, duck, 0.9); }
    if (this.trkBus) { cut(this.trkBus.gain, inDuck ? 0 : 1, 0.9); if (inDuck) this.trkBus.gain.setTargetAtTime(1, duck, 1.5); }
    if (this.musBus) cut(this.musBus.gain, 0.26, 0.9);
    if (this.stingG && t < this.stingEnd) { cut(this.stingG.gain, STING_LV, 0.6); if (this.stingEnd - 2 > back) this.stingG.gain.setTargetAtTime(0, this.stingEnd - 2, 0.6); }   /* a stinger still playing goes silent too */
  }
  nukeLaser(x, z) { return this.bigSmp('nuke_laser', x, z, 1); }
  /** the blast: both recorded layers at once. Returns false when the files are not there (the caller falls back to the synth). */
  nukeBoom(x, z, rad) { if (!this.smp || !this.smp.nuke_ex1) return false; const a = this.bigSmp('nuke_ex1', x, z, 1); this.bigSmp('nuke_ex2', x, z, 0.9); if (a) this.impactDuck(Math.min(1, a.v), 1.3); return true; }   /* the rest of the mix steps back under the blast */
  /** the city's air-raid siren: ONE looped source at (x, z) (its radio tower). on = false (tower eaten / no alarm yet) fades it out. Level, low-pass and pan follow the listener every frame (airSet from follow). */
  airraid(on, x, z) {
    const c = this.ctx, S = this.smp; if (!c || !S || !S.airraid) return;
    if (!this.airL) { const s = c.createBufferSource(), g = c.createGain(), N = [g]; s.buffer = S.airraid; s.loop = true; g.gain.value = 0; s.connect(g); this.dChain(g, 20000, 0, N, true).connect(this.sfxBus); s.start(); this.airL = g; this.airH = { lp: N.lp, pn: N.pn || null, on: false, x, z };
      if (this.regLoop) this.regLoop('airraid', s, g, { lease: 2.5, nodes: N, onStop: () => { if (this.airL === g) { this.airL = null; this.airH = null; } } }); }
    if (this.touchLoop) this.touchLoop('airraid'); const H = this.airH; if (H) { H.on = !!on && !this.muted; H.x = x; H.z = z; } this.airSet();
  }
  /** LOOPS: the siren from where its tower is and where the listener is now (DISTANCE: a city-wide siren carries far, but not for ever) */
  airSet() { const H = this.airH, c = this.ctx; if (!H || !c || !this.airL) return; const t = c.currentTime, A = this.att(H.x, H.z, 4); try { this.airL.gain.setTargetAtTime(H.on ? 0.34 * A.g : 0, t, 0.5); if (H.lp) H.lp.frequency.setTargetAtTime(A.fc, t, 0.05); if (H.pn) H.pn.pan.setTargetAtTime(A.pan, t, 0.05); } catch (e) { /* closed */ } }
  /** WEATHER (js/weather.js, every step of a match with weather): the bed of rain (a hiss, the patter of near drops, a low wash when it pours) and the wind. cover: under a roof 0..1, under: the lens is under water */
  weather(rain, wind, cover, under, dt) {
    const c = this.ctx; if (!c || !this.sfxBus || !this.noiseBuf) return; const t = c.currentTime, quiet = this.muted ? 0 : 1; this._wxT = (this._wxT || 0) - dt;
    if (rain > 0.02 && !this.wxR) { const mk = (buf, rate, type, f, q) => { const s = c.createBufferSource(), b = c.createBiquadFilter(), g = c.createGain(); s.buffer = buf; s.loop = true; s.playbackRate.value = rate; b.type = type; b.frequency.value = f; b.Q.value = q; g.gain.value = 0; s.connect(b); b.connect(g); s.start(0, Math.random() * 1.5); return { s, b, g }; };
      const lp = c.createBiquadFilter(), out = c.createGain(); lp.type = 'lowpass'; lp.frequency.value = 9000; out.gain.value = 1; lp.connect(out); out.connect(this.sfxBus); const a = mk(this.noiseBuf, 0.9, 'bandpass', 4200, 0.35), b = mk(this.dustBuf, 1.2, 'highpass', 1800, 0.4), d = mk(this.brownBuf, 1, 'lowpass', 620, 0.4); a.g.connect(lp); b.g.connect(lp); d.g.connect(lp); const L = (this.wxR = { a, b, d, lp, out });
      if (this.regLoop) this.regLoop('wx-rain', [a.s, b.s, d.s], out, { lease: 2, nodes: [a.b, a.g, b.b, b.g, d.b, d.g, lp, out], onStop: () => { if (this.wxR === L) this.wxR = null; } }); }
    if (wind > 0.02 && !this.wxW) { const s = c.createBufferSource(), b = c.createBiquadFilter(), g = c.createGain(); s.buffer = this.brownBuf; s.loop = true; s.playbackRate.value = 1.3; b.type = 'bandpass'; b.frequency.value = 320; b.Q.value = 1.1; g.gain.value = 0; s.connect(b); b.connect(g); g.connect(this.sfxBus); s.start(); const L = (this.wxW = { s, b, g }); if (this.regLoop) this.regLoop('wx-wind', s, g, { lease: 2, nodes: [b, g], onStop: () => { if (this.wxW === L) this.wxW = null; } }); }
    if (this.touchLoop) { if (this.wxR) this.touchLoop('wx-rain'); if (this.wxW) this.touchLoop('wx-wind'); } if (this._wxT > 0) return; this._wxT = 0.12;
    const R = this.wxR, W = this.wxW, h = Math.max(0, (rain - 0.45) / 0.55), wet = under ? 0.25 : 1;
    if (R) { R.a.g.gain.setTargetAtTime(quiet * wet * (0.02 + 0.055 * rain) * Math.min(1, rain * 8) * (1 - 0.55 * cover), t, 0.4); R.b.g.gain.setTargetAtTime(quiet * wet * 0.16 * rain * (1 - 0.8 * cover), t, 0.4); R.d.g.gain.setTargetAtTime(quiet * wet * (0.08 * rain + 0.22 * h * h + 0.12 * cover * rain), t, 0.4); R.lp.frequency.setTargetAtTime(cover > 0.02 ? 9000 * Math.pow(0.085, cover) : 9000, t, 0.15); }
    if (W) { W.g.gain.setTargetAtTime(quiet * wet * 0.42 * wind * wind * (1 - 0.6 * cover), t, 0.5); W.b.frequency.setTargetAtTime(190 + 330 * wind, t, 0.6); }
  }
  /** thunder: near 0 (a long roll from far away) .. 1 (a crack overhead) */
  thunder(near, cover, R) { this._thN = near; this.play('thunder', null, null, (0.35 + 0.65 * near) * (1 - 0.35 * (cover || 0)), R); }
  /** hero ambience, once a frame: swimming loop while it moves through water, a passive growl now and then */
  ambient(P, dt) {
    if (this.follow) this.follow();   /* LOOPS: the Heat Ray and the charge follow their monsters */ if (P && P.game) { try { this.airTick(P.game, P, dt); this.crushTick(); this.mutters(P.game, P, dt); } catch (e) { if (this.stats.errors++ < 3) console.warn('audio.air', e); } }
    const c = this.ctx, S = this.smp; if (!c || !S || !P) return; const t = c.currentTime;
    if (S.swim && !this.swimL) { const s = c.createBufferSource(), g = c.createGain(); s.buffer = S.swim; s.loop = true; g.gain.value = 0; s.connect(g); g.connect(this.sfxBus); s.start(); this.swimL = g; this.swimSrc = s; if (this.regLoop) this.regLoop('swim', s, g, { lease: 2, onStop: () => { if (this.swimL === g) this.swimL = null; } }); }
    if (this.touchLoop) this.touchLoop('swim');   /* LOOPS: the frame loop keeps it; it stops when the frame loop does */
    if (this.swimL) { const on = P.alive && !this.muted && (P.wading > 0.15 || P.inWater) && Math.hypot(P.vx, P.vz) > 0.25 * P.speed(); const B = this.heroBig(); this.swimL.gain.setTargetAtTime(on ? du(0.16, 0.5, B) * (this.air && this.air.under ? 0.6 : 1) : 0, t, 0.3); this.swimSrc.playbackRate.setTargetAtTime(fq(1.25, 0.5, B), t, 0.5); }   /* slow, heavy water round a big body */
    if (this.bankAmbient && this.bankAmbient(P, dt)) return;   /* a species with its own voice (sndbank.js) */
  }
  // ---------- recorded score (snd/mus_*.mp3): loops chosen by the hero's size; the synth score plays only until a loop has loaded ----------
  loadTrack(n) { const T = this.trk || (this.trk = {}); if (T[n] !== undefined || !this.ctx || typeof fetch !== 'function') return; T[n] = null; fetch(new URL('../snd/' + n + '.mp3', import.meta.url)).then((r) => (r.ok ? r.arrayBuffer() : null)).then((b) => b && this.ctx.decodeAudioData(b)).then((b) => { if (b) T[n] = b; else this.trkMissed(n); }).catch(() => this.trkMissed(n)); }
  trkMissed(n) { (this.trkMiss || (this.trkMiss = {}))[n] = true; if (!['mus_breath', 'mus_menu', 'mus_space', 'mus_survival'].includes(n)) this.trkFail = true; }
  score(P, tier, tense) {   /* tense (SURVIVAL): only the dark score, never the starter loop, not even while the dark one loads */
    const c = this.ctx; if (!c || !this.master || !P) return; const t = c.currentTime, R = P.R; if (!tense && !(this.trkBig && R > 3.8) && !(tier || R > 4.6)) this.loadTrack('mus_small'); if (R > 1.6 && !tense) this.loadTrack('mus_breath');
    let BN = tense ? 'mus_survival' : tier >= 4 ? 'mus_space' : 'mus_big'; if (R > 2.4 || tier || tense) this.loadTrack(BN); if (BN === 'mus_space' && !(this.trk && this.trk.mus_space)) BN = 'mus_big'; else if (BN !== 'mus_big' && this.trkMiss && this.trkMiss[BN]) BN = 'mus_big';   /* survival and space have their own scores; the old big loop if theirs will not load */
    if (BN === 'mus_big' && (R > 2.4 || tier || tense)) this.loadTrack('mus_big');
    if (!this.trkBus) { this.trkBus = c.createGain(); this.trkBus.gain.value = 1; this.trkBus.connect(this.musOut || this.master); } if (!this.layG) this.scoreInit(c);
    const T = this.trk, L = this.trkL || (this.trkL = {}), now = c.currentTime, dt = clamp(now - (this._scT === undefined ? now : this._scT), 0, 0.25); this._scT = now; const H = this.heatTick(P, dt);
    /* small and big are two tempi: one change-over with a gap between up and down, not both at once for as long as the hero is in between */
    if (R > 4.6 || tier || tense) this.trkBig = true; else if (R < 3.8 || this.trkBig === undefined) this.trkBig = false; let k = this.trkBig ? 1 : 0; if (!T[BN] && !tense) k = 0; else if (!T.mus_small) k = 1;
    for (const n of ['mus_small', 'mus_big', 'mus_space', 'mus_survival']) {
      const w = n === BN ? k : n === 'mus_small' ? 1 - k : 0; if (!L[n] && !w) continue; this.trkRun(n, MUS_LV * w * (TRK[n].lv || 1) * (1 - 0.12 * H), w ? 1.6 : 2.2, n === 'mus_small' ? this.trkBus : this.trkF);
    }
    if (this.trkBig && T.mus_small && T[BN] && !L.mus_small) T.mus_small = undefined;   /* 70 MB: the small hero's score is let go once the big one has taken over; it loads again if the hero shrinks */
    this.trkF.frequency.setTargetAtTime(tense ? 20000 : 2600 * Math.pow(8, sm01(H / 0.45)), t, 1.2);   /* calm: the big score lies behind a veil */
    this.trkOn = L[BN] && k > 0.5 ? BN : L.mus_small ? 'mus_small' : L[BN] ? BN : null;
    { const l = this.trkOn && L[this.trkOn]; if (l && !this.muted) this.layers(l, H); }
    if (this.trkOn && this.music) { const m = this.music; this.music = null; this.musicOn = false; clearInterval(this.sched); m.stop(t); setTimeout(() => m.dispose(), 1100); }   /* a synth score that started before the files arrived */
    if (this.trkFail && !this.musicOn && !this.trkOn) this.startMusic();
  }
  stopScore() { const L = this.trkL; if (L && this.ctx) { const t = this.ctx.currentTime; for (const n in L) { const l = L[n]; l.g.gain.cancelScheduledValues(t); l.g.gain.setTargetAtTime(0, t, 0.3); try { l.s.stop(t + 2); } catch (e) { /* ended */ } } } this.trkL = null; this.trkOn = null; this.heat = 0; this.fightH = 0; this.hold = 0; this.trkBig = undefined; this.layL = null; }
  /** sound-effect level: silent while paused, pulled down while a stinger plays */
  sfxLevel(paused) {
    const c = this.ctx; if (!c || !this.sfxBus) return; const t = c.currentTime, end = this.duckEnd || 0, hb = this.hushEnd || 0, hush = !paused && t < hb, d = paused || hush ? 0 : t < end ? 0.35 : 1; this.sfxPaused = !!paused;
    /* inside a hush (the charged breath): silent now, back when the hush ends. This used to return without scheduling anything: a pause had by then cancelled the hush's own way back, and the effects stayed silent until the next pause */
    for (const [b, lv] of this.busLv()) { if (!b) continue; b.gain.cancelScheduledValues(t); b.gain.setTargetAtTime(lv * d, t, paused || hush ? 0.04 : 0.25); if (hush) b.gain.setTargetAtTime(lv * (hb < end ? 0.35 : 1), hb, 0.7); if (!paused && Math.max(t, hb) < end) b.gain.setTargetAtTime(lv, end, 0.9); }
  }
  /** a game begins, or a session is rebuilt (Game.resetSession: Restart / Quit in the pause menu, the title screen): the effects are back at their level. Those routes clear Game.paused without Game.setPaused(false),
   *  so the pause's silence (sfxPaused, both buses at 0) used to stay for the whole next game, until a pause and a resume. A hush left over from the old game ends here too. */
  sfxReset() { this.hushEnd = 0; if (this.stopLoops) this.stopLoops(); if (this.endHeld) this.endHeld(); /* LOOPS: no effect loop lives on into the next game (the bus comes back up just below) */ this.sfxLevel(false); }
  /** a one-off piece of music that owns the moment: the loops go silent under it, the sound effects are pulled down, both come back as it ends */
  stinger(n) {
    this.loadTrack(n); const inCut = !!this.cutL, gen = this.cutGen | 0; const go = (k) => { const b = this.trk[n], c = this.ctx; if (!c) return; if (inCut && (this.cutGen | 0) !== gen) return;   /* asked for by a cut-scene that was skipped while the track was still loading */ if (!b) { if (k > 0) setTimeout(() => go(k - 1), 500); return; }
      const t = c.currentTime, s = c.createBufferSource(), g = c.createGain(), end = t + b.duration - 2.5; s.buffer = b; g.gain.value = STING_LV; g.gain.setTargetAtTime(0, t + b.duration - 2, 0.6); s._dmSting = 1; s.connect(g); g.connect(this.musOut || this.master); s.start(); this.stingG = g; this.stingEnd = t + b.duration;
      if (this.trkBus) { const G = this.trkBus.gain; G.cancelScheduledValues(t); G.setTargetAtTime(0, t, 0.35); G.setTargetAtTime(1, end, 1.5); }
      this.duckEnd = end; this.sfxLevel(this.sfxPaused); }; go(16);
  }
  /** the listener (the camera): x, z, yaw; R the old size hint (crowd / siren levels); h the camera's height over the hero; L the yardstick (the chase camera's arm); hr the hero's radius.
   *  Callers that give only x, z, yaw, R (the title screen, attract mode) get a yardstick from R. */
  setListener(x, z, yaw, R, h, L, hr) { const k = this.cam; k.x = fin(x, 0); k.z = fin(z, 0); k.yaw = fin(yaw, 0); k.R = fin(R, 1); k.h = fin(h, 0); k.L = L > 0 ? L : 10 + 6 * k.R; k.hr = hr > 0 ? hr : 0; }
  /** DISTANCE: the one law (see the top of the file). carry: the cue's reach (its K-table scale); the source's size (this._rs, a monster's radius) carries further when it is bigger than the hero.
   *  Returns a shared object { g level 0..1, gs sub level, fc low-pass Hz, pan, dl arrival delay s, u distance in yardsticks after carry }; x == null: no position, full level. */
  att(x, z, carry = 1) {
    const A = this._att; if (x === undefined || x === null || !Number.isFinite(x) || !Number.isFinite(z)) { A.g = A.gs = 1; A.fc = 20000; A.pan = 0; A.dl = 0; A.u = 0; return A; }
    const cy = clamp(fin(carry, 1), 0.5, 6), huge = cy >= AT_HUGE, U0 = huge ? AH_U0 : AT_U0, UC = huge ? AH_UC : AT_UC;
    const L = this.cam, dx = x - L.x, dz = z - L.z, dh = Math.hypot(dx, dz), d = Math.hypot(dh, L.h), rs = this._rs, k = Math.pow(cy, huge ? AH_CE : AT_CE) * (rs > 0 && L.hr > 0 ? Math.pow(clamp(rs / L.hr, 1, 1000), 0.5) : 1), u = d / (Math.max(1e-6, L.L) * k);
    const cut = 1 - smooth((u - 0.6 * UC) / (0.4 * UC)), geo = (w) => Math.pow(1 + Math.pow(w / AT_U0, AT_N), -AT_P / AT_N), law = huge ? (w) => Math.pow(1 + Math.pow(w / AH_U0, 6), -AH_P / 6) : (w) => geo(w) * Math.exp(-AT_AIR * Math.max(0, w - AT_U0));   /* a fight: near zone, then u^-1.5 with air loss (steeper the further it is); huge events: 10 dB per doubling */
    A.u = u; A.g = u >= UC ? 0 : law(u) * cut; A.gs = u >= UC ? 0 : (huge ? law(u * AH_SUB) : geo(u)) * cut; A.fc = u <= U0 ? 20000 : clamp(20000 * Math.pow(U0 / u, 1.4), 300, 20000); A.dl = clamp(0.035 * (u - 4), 0, 0.45);
    A.pan = clamp(Math.sin(Math.atan2(dx, dz) - L.yaw) * 0.8, -0.9, 0.9) * clamp(dh / (0.5 * L.L), 0, 1); return A;
  }
  // bigness of the hero (the yardstick for every sound that does not name its own size) and of an explicit local radius
  heroBig() { return bigOf(this.heroR > 0 ? this.heroR : this.cam.R * 1.5, this._sc.tier); }
  big(R) { return R === undefined || R === null || R === 1 ? this.heroBig() : bigOf(R, this._sc.tier); }

  // ---------- VOICE BUDGET ----------
  /** voices sounding now: the budgeted ones + any counted by hand elsewhere (trafficReact.js does voices++ / --) */
  get voices() { return (this.vl ? this.vl.length : 0) + (this.xv | 0); }
  set voices(n) { this.xv = (this.xv | 0) + (n - this.voices); }
  /** a voice's score, worn down as it plays out (a sound near its end is the cheapest to cut) */
  vEff(r, now) { return r.sc * (1 - 0.6 * clamp((now - r.t) / Math.max(0.1, r.life), 0, 1)); }
  vWeak(now) { let w = null, ws = 0; for (const r of this.vl) { if (r.pri >= 50 || !r.closed || r.back) continue; const e = this.vEff(r, now); if (!w || e < ws) { w = r; ws = e; } } return w; }
  /** a new voice asks for a place: score = priority x level at the listener. Full: the weakest voice is cut for it, or it is refused (null). Opens the voice: the sources made until vClose are its own. */
  vBegin(name, pri, lvl, life) {
    const c = this.ctx; if (!c) return null; const now = c.currentTime, sc = pri * Math.max(0.005, fin(lvl, 0)), back = BACK.has(name), si = back && SIREN.test(name); let nb = 0, same = 0; for (const o of this.vl) if (o.back) { nb++; if (SIREN.test(o.name) === si) same++; } if (back && same >= (si ? 2 : BACK_CAP - 2)) { this.stats.dropped++; return null; }   /* the town's voices: places of their own (js/crush.js) */
    if (!back && this.vl.length - nb >= this.cap - BACK_CAP) { const w = this.vWeak(now); if (!w || (pri < 50 && this.vEff(w, now) >= sc)) { this.stats.dropped++; this.dropBy[name] = (this.dropBy[name] || 0) + 1; return null; } this.vSteal(w); }
    const r = { name, back, pri, sc, t: now, life: Math.max(0.1, fin(life, 1)), src: [], fade: [], nodes: null, live: 0, closed: false, gone: false, sub: false, step: false, sg: null, tmo: 0, prev: this._cv };
    this.vl.push(r); this.nlive[name] = (this.nlive[name] || 0) + 1; this._cv = r; return r;
  }
  /** a source belongs to voice r: the voice lasts until the last one ends */
  vTrack(r, n) { if (r.gone) return; r.src.push(n); r.live++; this.srcLive++; n.addEventListener('ended', () => { if (r.gone) return; r.live--; this.srcLive--; if (r.live <= 0 && r.closed) this.vGone(r); }); }
  /** the voice is built: it stops collecting sources; the render budget (live sources) is enforced by cutting the weakest voices */
  vClose(r) {
    if (!r || r.closed) return; if (this._cv === r) this._cv = r.prev; r.prev = null; r.closed = true; const now = this.ctx.currentTime;
    for (let n = 0; this.srcLive > this.srcCap && n < 6; n++) { const w = this.vWeak(now); if (!w) break; this.vSteal(w); }
    if (r.gone) return; if (r.live <= 0) { this.vGone(r); return; }
    if (r.held) return;   /* ends with its ray or charge */
    r.tmo = setTimeout(() => this.vGone(r), 1000 * Math.min(20, 5 + 2.5 * r.life));   /* a backstop: a source that never ends cannot hold a place for ever */
  }
  /** cut a voice to make room: 30 ms fade, its sources stop, its place is free at once */
  vSteal(r) {
    this.vDrop(r); this.stats.stolen++; const c = this.ctx, t = c.currentTime;
    for (const p of r.fade) { try { if (p.cancelAndHoldAtTime) p.cancelAndHoldAtTime(t); else { p.cancelScheduledValues(t); p.setValueAtTime(p.value, t); } p.linearRampToValueAtTime(0, t + 0.03); } catch (e) { /* gone */ } }
    for (const s of r.src) { try { s.stop(t + 0.04); } catch (e) { /* never started, or over */ } }
    if (r.closed && r.live <= 0) this.vGone(r);
  }
  /** a weaker voice gives its sub-bass layer to a stronger one (40 ms fade) */
  vSubCut(r) { r.sub = false; this.stats.subCut++; const p = r.sg && r.sg.gain, t = this.ctx.currentTime; if (!p) return; try { if (p.cancelAndHoldAtTime) p.cancelAndHoldAtTime(t); else { p.cancelScheduledValues(t); p.setValueAtTime(p.value, t); } p.linearRampToValueAtTime(0, t + 0.04); } catch (e) { /* gone */ } }
  vDrop(r) { const i = this.vl.indexOf(r); if (i < 0) return; this.vl.splice(i, 1); this.nlive[r.name] = Math.max(0, (this.nlive[r.name] || 1) - 1); }
  /** the voice is over: out of the budget, its nodes let go */
  vGone(r) {
    if (r.gone) return; r.gone = true; clearTimeout(r.tmo); this.vDrop(r); this.srcLive = Math.max(0, this.srcLive - Math.max(0, r.live)); r.live = 0;
    if (r.nodes) for (const n of r.nodes) { try { n.disconnect(); } catch (e) { /* gone */ } } r.nodes = null; r.src.length = 0; r.fade.length = 0;
  }
  /** for tests and bug reports */
  vStats() { const by = {}; for (const r of this.vl) by[r.name] = (by[r.name] || 0) + 1; return { voices: this.vl.length, ext: this.xv | 0, srcLive: this.srcLive, subs: this.vl.filter((r) => r.sub).length, by, cap: this.cap, srcCap: this.srcCap }; }

  // ---------- ducks: the mix makes room ----------
  /** an atomic blast (a = its level at the listener, 0..1): the effects, the sub, the score and above all the footsteps step back for `hold` s, so the blast reads without pushing the limiter */
  impactDuck(a, hold = 1.2) {
    const c = this.ctx; if (!c || !this.fxDk) return; const t = c.currentTime; a = clamp(fin(a, 0), 0, 1); if (a < 0.05) return;
    for (const [n, k] of [[this.fxDk, 0.5], [this.stepDk, 0.7], [this.farStepDk, 0.7], [this.musDk, 0.6]]) { const p = n.gain, lv = 1 - k * a; try { if (p.cancelAndHoldAtTime) p.cancelAndHoldAtTime(t); else { p.cancelScheduledValues(t); p.setValueAtTime(p.value, t); } p.setTargetAtTime(Math.min(p.value, lv), t, 0.02); p.setTargetAtTime(1, t + hold, 0.6); } catch (e) { /* keep playing */ } }
  }
  /** a voice line is being said (vo.js): the score and the effects step back while it lasts */
  voDuck(on) { const c = this.ctx; if (!c || !this.fxDkV) return; const t = c.currentTime; try { this.fxDkV.gain.setTargetAtTime(on ? 0.7 : 1, t, on ? 0.12 : 0.5); this.musDkV.gain.setTargetAtTime(on ? 0.5 : 1, t, on ? 0.12 : 0.5); } catch (e) { /* closed */ } }

  // ---------- helpers ----------
  // a spatial voice: { m: main input, B, rich } (+ s: sub input, made on demand by subOf). Distance attenuates AND low-passes; the sub layer carries further than the rest.
  /** a voice for code outside this file (police, military, story scenes...): it takes a place in the budget (or null: no room) and its nz / os sounds are tracked through its input */
  voice(x, z, vol, scale = 1, wet = 1, B = 0) {
    if (!this.ctx) return null; if (this._cv) return this.vchain(x, z, vol, scale, wet, B);   /* inside a recipe that already holds a voice */
    const lvl = this.dGain(x, z, vol, scale); if (!(lvl >= 0.01)) return null; const r = this.vBegin('ext', PRI.ext, lvl, 1.5); if (!r) return null;
    this._cv = r.prev; r.prev = null; const v = this.vchain(x, z, vol, scale, wet, B); if (!v) { this.vClose(r); return null; }
    r.nodes = v.nodes; r.fade = [v.m.gain]; v.rec = r; v.m._rec = r; (typeof queueMicrotask === 'function' ? queueMicrotask : (f) => Promise.resolve().then(f))(() => this.vClose(r)); return v;
  }
  /** level of a voice at the listener (the same law as vchain) */
  dGain(x, z, vol, scale = 1) { vol = fin(vol, 0); if (x === undefined || x === null) return vol * this._trim; return fin(vol * this._trim * this.att(x, z, scale).g, 0); }
  vchain(x, z, vol, scale = 1, wet = 1, B = 0, bus = null) {
    const c = this.ctx; vol = fin(vol, 0) * this._trim; B = clamp(fin(B, 0), 0, 1); const A = this.att(x, z, scale), g = vol * A.g, gs = vol * A.gs, dn = A.u / 1.2, dl = A.dl, u = A.u; if (x !== undefined && x !== null && !(g >= 0.01)) return null;   /* DISTANCE: one law (att) */
    const m = c.createGain(); m.gain.value = Math.min(4, g); const N = [m], node = this.dChain(m, A.fc, A.pan, N);
    this.route(node, u, bus || (this._bg ? this.bgBus : this.sfxBus), N);   /* FAR PATH */
    if (wet) { const far = 0.25 * clamp((dn - 1) / 4, 0, 1), hall = wet === 2 && this.verbL, dst = hall ? this.verbL : this.verbS; if (dst) { const sg = c.createGain(); sg.gain.value = hall ? 0.1 + 0.5 * B + far : 0.16 + far; node.connect(sg); sg.connect(dst); N.push(sg); } }
    return { m, s: null, cr: bus === this.crBus && !!bus, gs: Math.min(4, gs), B, dn, dl, u, nodes: N, rec: null, rich: !this.lite && this.voices < this.cap * 0.6 };
  }
  /** the voice's sub-bass layer (made on demand). At most subCap of them at once (stepSubCap for footsteps): a weaker holder loses its sub layer (a 40 ms fade), or this voice gets none */
  subOf(v) {
    if (v.s) return v.s; const r = v.rec;
    if (r && !r.gone) {
      const now = this.ctx.currentTime, weakest = (pool) => { let w = null; for (const o of pool) if (o !== r && o.pri < 50 && (!w || this.vEff(o, now) < this.vEff(w, now))) w = o; return w; };
      for (const [pool, cap] of r.step ? [[this.vl.filter((o) => o.sub && o.step), this.stepSubCap], [this.vl.filter((o) => o.sub), this.subCap]] : [[this.vl.filter((o) => o.sub), this.subCap]]) {
        if (pool.length < cap) continue; const w = weakest(pool); if (!w || this.vEff(w, now) >= r.sc) { v.s = this.deadSub; return v.s; } this.vSubCut(w);
      }
      r.sub = true;
    }
    v.s = this.ctx.createGain(); v.s.gain.value = v.gs; const X = [v.s]; this.route(v.s, v.u, v.cr ? this.crSub : this.subBus, X); if (r) { r.sg = v.s; r.fade.push(v.s.gain); (r.nodes || (r.nodes = [])).push(...X); } else if (v.nodes) v.nodes.push(...X); return v.s;
  }
  out(x, z, vol, scale = 1) { const v = this.voice(x, z, vol, scale, 1, 0); return v ? v.m : null; } // legacy: plain gain node routed through the spatial chain (crowd cues)
  env(t, dur, g, att = 0.005, hold = 0, g1 = 0) { // linear attack -> optional hold -> exponential decay
    const n = this.ctx.createGain(), p = n.gain; dur = Math.max(0.005, fin(dur, 0.1)); g = Math.min(4, fin(g, 0)); g1 = Math.min(4, fin(g1, 0)); att = Math.min(Math.max(0.0005, fin(att, 0.005)), dur * 0.8); hold = Math.max(0, fin(hold, 0)); hold = Math.min(hold, Math.max(0, dur - att - 0.01));
    p.setValueAtTime(0.0001, t); p.linearRampToValueAtTime(Math.max(0.0002, g), t + att); if (hold > 0) p.setValueAtTime(Math.max(0.0002, g), t + att + hold); p.exponentialRampToValueAtTime(Math.max(0.0001, g1 || 0.0001), t + dur); return n;
  }
  // filtered noise burst. o = { buf: 'w' | 'b' (brown) | 'd' (dust), type, f0, f1, q, g, g1, att, hold }
  nz(dst, t, dur, o) {
    if (dst === this.deadSub) return null; const c = this.ctx, s = c.createBufferSource(), ny = 0.45 * c.sampleRate; dur = Math.max(0.005, fin(dur, 0.1)); s.buffer = o.buf === 'b' ? this.brownBuf : o.buf === 'd' ? this.dustBuf : this.noiseBuf; s.loop = true; s.playbackRate.value = clamp(fin(o.rate, 1), 0.05, 8) * (0.8 + Math.random() * 0.4);
    const f = kr(c.createBiquadFilter()), f0 = clamp(fin(o.f0, 1000) || 1000, 20, ny); f.type = o.type || 'lowpass'; f.frequency.setValueAtTime(f0, t); if (o.f1 && o.f1 !== o.f0) f.frequency.exponentialRampToValueAtTime(clamp(fin(o.f1, f0), 20, ny), t + dur); f.Q.value = o.q === undefined ? 0.7 : clamp(fin(o.q, 0.7), 0.0001, 30);
    const g = this.env(t, dur, o.g, o.att, o.hold, o.g1); s.connect(f); f.connect(g); g.connect(dst); s.start(t, Math.random() * 1.5); s.stop(t + dur + 0.05);
    if (!this._cv && dst && dst._rec) this.vTrack(dst._rec, s);   /* a voice built outside this file */
    s.onended = () => { try { f.disconnect(); g.disconnect(); } catch (e) { /* gone */ } }; return g;
  }
  // oscillator with a pitch envelope. o = { type, f0, f1, tp (pitch-drop time; default = dur), g, g1, att, hold, det }
  os(dst, t, dur, o) {
    if (dst === this.deadSub) return null; const c = this.ctx, k = c.createOscillator(), ny = 0.45 * c.sampleRate, f0 = clamp(fin(o.f0, 100), 8, ny); dur = Math.max(0.005, fin(dur, 0.1)); k.type = o.type || 'sine'; try { k.frequency.automationRate = 'k-rate'; } catch (e) { /* a-rate */ }
    k.frequency.setValueAtTime(f0, t); if (o.f1 && o.f1 !== o.f0) k.frequency.exponentialRampToValueAtTime(clamp(fin(o.f1, f0), 8, ny), t + Math.max(0.005, fin(o.tp, 0) || dur)); if (o.det) k.detune.value = clamp(fin(o.det, 0), -2400, 2400);
    const g = this.env(t, dur, o.g, o.att, o.hold, o.g1); k.connect(g); g.connect(dst); k.start(t); k.stop(t + dur + 0.05);
    if (!this._cv && dst && dst._rec) this.vTrack(dst._rec, k);
    k.onended = () => { try { g.disconnect(); } catch (e) { /* gone */ } }; return k;
  }
  // legacy primitives (crowd cues use them)
  noise(dst, t0, dur, type, f0, f1, q, g0, g1 = 0, att = 0.005) { return this.nz(dst, t0, dur, { type, f0, f1, q, g: g0, g1, att }); }
  tone(dst, t0, dur, type, f0, f1, g0, att = 0.005, g1 = 0) { this.os(dst, t0, dur, { type, f0, f1, g: g0, att, g1 }); }
  // the big-sound building block: sub drop + audible octave body + low air roar + optional transient crack + optional rolling tail
  boom(v, t, o) {
    const g = o.g === undefined ? 1 : o.g, dur = o.dur, s = this.subOf(v);
    this.os(s, t, dur, { f0: o.f0, f1: o.f1, tp: dur * 0.45, g: g * 0.95, att: 0.004 });
    this.os(v.m, t, dur * 0.55, { type: 'triangle', f0: o.f0 * 2, f1: o.f1 * 1.7, tp: dur * 0.2, g: g * 0.6, att: 0.003 });
    this.nz(v.m, t, dur * 0.5, { type: 'bandpass', f0: (o.body || 900) * 0.9, f1: 240, q: 0.9, g: g * 1.1, att: 0.003 });   // the "whump" between 170 and 500 Hz: what a phone speaker can still play of a boom
    this.nz(v.m, t, dur * 0.8, { buf: 'b', f0: o.body || 900, f1: 60, q: 0.6, g: g * 1.0, att: 0.004 });
    if (o.crack) this.nz(v.m, t, 0.07, { type: 'highpass', f0: 1600, f1: 800, q: 0.5, g: g * o.crack, att: 0.001 });
    if (o.tail && v.rich) this.nz(v.m, t + dur * 0.22, dur * 1.5, { buf: 'b', f0: 240, f1: 42, q: 0.5, g: g * o.tail, att: dur * 0.22 });
  }
  // resonant metal: a noise burst through a few inharmonic high-Q bandpasses
  ring(dst, t, dur, f, g, parts = [1, 1.6, 2.36, 4.1]) { for (let i = 0; i < parts.length; i++) this.nz(dst, t, dur * (1 - 0.15 * i), { type: 'bandpass', f0: f * parts[i] * rnd(0.96, 1.04), q: 14, g: g * (1 - 0.18 * i) * 3, att: 0.002 }); }
  // push the score down for a moment under a big hit
  duck(a, hold = 0.25) { const p = this.duckG && this.duckG.gain; if (!p || a <= 0.02) return; const t = this.ctx.currentTime; try { p.cancelScheduledValues(t); p.setTargetAtTime(1 - clamp(a, 0, 0.8), t, 0.015); p.setTargetAtTime(1, t + hold, 0.45); } catch (e) { /* keep playing */ } }
  // layered throaty voice (roar / growl / yelp): detuned saws -> grit -> moving formants, rough amplitude growl, sub growl, noise breath
  growl(v, t, dur, f, o = {}) {
    const c = this.ctx, B = v.B, g = o.g === undefined ? 1 : o.g, rise = o.rise === undefined ? 1.12 : o.rise, fall = o.fall === undefined ? 0.58 : o.fall;
    const outG = this.env(t, dur, g, 0.05 + 0.1 * B, dur * (o.hold === undefined ? 0.42 : o.hold)); outG.connect(v.m);
    const pre = c.createGain(); pre.gain.value = 0.55; const sh = shaper(c, this.grit, 256); pre.connect(sh);
    const F = [[fq(900, 430, B), 5, 1], [fq(2000, 1050, B), 6, 0.7], [fq(3300, 2500, B), 7, 0.3]];
    for (const [ff, q, a] of F) { const b = kr(c.createBiquadFilter()), ga = c.createGain(); b.type = 'bandpass'; b.Q.value = q; b.frequency.setValueAtTime(ff * 0.8, t); b.frequency.linearRampToValueAtTime(ff * 1.25, t + dur * 0.22); b.frequency.exponentialRampToValueAtTime(ff * 0.7, t + dur); ga.gain.value = a * 2.2; sh.connect(b); b.connect(ga); ga.connect(outG); }
    const lpd = c.createBiquadFilter(); lpd.type = 'lowpass'; lpd.frequency.value = fq(700, 300, B); const lg0 = c.createGain(); lg0.gain.value = 0.5; sh.connect(lpd); lpd.connect(lg0); lg0.connect(outG); // chest
    // growl: rough amplitude modulation shared by everything
    const am = c.createGain(); am.gain.value = 0.62; const lfo = c.createOscillator(); lfo.type = 'sawtooth'; lfo.frequency.setValueAtTime(fq(62, 26, B) * rnd(0.9, 1.1), t); lfo.frequency.linearRampToValueAtTime(fq(48, 19, B), t + dur); const ld = c.createGain(); ld.gain.value = o.rough === undefined ? 0.38 : o.rough; lfo.connect(ld); ld.connect(am.gain); am.connect(pre); lfo.start(t); lfo.stop(t + dur + 0.05);
    const wob = c.createOscillator(); wob.frequency.value = rnd(5, 8); const wg = c.createGain(); wg.gain.value = 45; wob.connect(wg); wob.start(t); wob.stop(t + dur + 0.05);
    for (const [r, det, a] of v.rich ? [[1, -9, 1], [1.004, 11, 1], [0.5, 4, 0.8]] : [[1, -8, 1.2], [0.5, 5, 0.9]]) {
      const k = c.createOscillator(), kg = c.createGain(); k.type = 'sawtooth'; k.detune.value = det; kg.gain.value = a * 0.5; wg.connect(k.detune);
      k.frequency.setValueAtTime(f * r * 0.7, t); k.frequency.linearRampToValueAtTime(f * r * rise, t + dur * 0.18); k.frequency.exponentialRampToValueAtTime(f * r * fall, t + dur); k.connect(kg); kg.connect(am); k.start(t); k.stop(t + dur + 0.05);
    }
    this.nz(outG, t, dur, { type: 'bandpass', f0: F[1][0] * 0.9, f1: F[0][0], q: 0.8, g: 0.3, att: 0.04, hold: dur * 0.4 });                                   // breath
    if (o.sub !== 0 && this.subOf(v) !== this.deadSub) { const so = this.env(t, dur, g * (o.sub === undefined ? 0.8 : o.sub) * smooth(B * 1.6), 0.08, dur * 0.45); so.connect(this.subOf(v)); const k = c.createOscillator(); k.frequency.setValueAtTime(Math.max(24, f * 0.5), t); k.frequency.exponentialRampToValueAtTime(Math.max(20, f * 0.5 * fall), t + dur); k.connect(so); k.start(t); k.stop(t + dur + 0.05); }
  }

  // ---------- one-shot SFX ----------
  has(name) { return !!CUES[name] || !!K[name]; }
  play(name, x, z, vol = 1, R, src) {
    try {
      if (!Number.isFinite(x) || !Number.isFinite(z)) x = z = null;   /* a NaN position never reaches a panner or a filter */
      this._src = src || null; this._trim = TRIM[name] ? trimAt(TRIM[name], this.big(R)) : 1;   /* MIX: js/sndmix.js */ this._pname = name;   /* the priority of the recordings sample() plays for this cue */ this._rs = x === null ? 0 : src && src.R > 0 ? src.R : R > 1 && Number.isFinite(R) ? R : 0;   /* DISTANCE: a source bigger than the hero (a monster over a survivor, a toppling tower) carries further */
      this._bg = !!this.bgBus && BACK.has(name); if (this.crush && this.crush(name, x, z, fin(vol, 1))) { this.stats.merged = (this.stats.merged | 0) + 1; return; }
      if (this.scoreHit && (x === null || src === null || src === undefined || src.isPlayer || src.isAI !== undefined)) this.scoreHit(name, x === null ? 0 : this.att(x, z, 1).g, fin(vol, 1));
      if (name === 'step' && stepSnd(this, x, z, vol, R, src)) return;   /* js/footfall.js */
      if (this.bankPlay && this.bankPlay(name, x, z, vol, R, src)) return;   /* src: the monster making the sound (its species picks the recording) */
      if (this.smp && this.smp.stomp && (name === 'step' || name === 'quake')) { const rt = Math.max(0.6, Math.min(1.4, 1.5 - 0.17 * Math.log2(1 + (R || 1))));
        if (name === 'step') { this.sample('stomp', x, z, 0.9 * vol, rt); return; }
        this.sample('stomp', x, z, vol, rt * 0.7); }
      if (name === 'hurt' && this.smp) { const H = this._hs || (this._hs = new Map()), k = src && src.id !== undefined ? src.id : -1, n = this.ctx ? this.ctx.currentTime : 0; if (n - (H.has(k) ? H.get(k) : -9) < 0.6) return; H.set(k, n); if (H.size > 40) H.clear(); }   /* one cry at a time from one throat */
      if (CUES[name]) return this.cue(name, x, z, vol, R); // SOCIAL
      if ((name === 'breath_on' || name === 'breath_off') && this.smp && this.smp.atomic) return;   /* recorded beam: see beamSnd */
      const q = K[name]; if (!q) { this.stats.unknown++; return; }                                   // unknown name: silent no-op
      if (!this.ctx || this.muted) return; const c = this.ctx, now = c.currentTime;
      if (this.last[name] !== undefined && now - this.last[name] < q[0]) return;
      const prio = q[4] > 0 || q[1] >= 0.9 || name === 'ui', nl = this.nlive; if (!prio && nl[name] >= this.poly) { this.stats.dropped++; this.dropBy[name] = (this.dropBy[name] || 0) + 1; return; }   // per-name polyphony: ten overlapping crunches sound like three, and cost like ten
      vol = fin(vol, 1); const B = this.big(R); if (name === 'step' && this._sc.tier > 0) vol = Math.max(vol, 0.8);   // later tiers re-base R to ~1.4: the footfall of a continent-sized monster is never faint
      const lv = LV[name], gv = Math.min(1.2, vol) * (lv ? lv[0] + (lv[1] - lv[0]) * B : 1), lvl = this.dGain(x, z, gv, q[2]); if (!(lvl >= 0.01)) { if (gv >= 0.01) this.stats.culled++; return; }   /* DISTANCE: past the cutoff no voice is built */
      const r = this.vBegin(name, PRI[name] || 2, lvl * (prio ? 1.5 : 1), this._att.dl + q[1] * (0.7 + 1.8 * B)); if (!r) return;   /* VOICE BUDGET: full -> the weakest voice makes room, or this one is dropped */
      try {
        const cry = this.crBus && this.isCry(name), v = this.vchain(x, z, gv, q[2], q[3], B, cry ? this.crBus : null); if (!v) return; if (name === 'roar') this.roarDuck(Math.min(1, vol) * Math.pow(this._att.g, 0.6) * (0.35 + 0.65 * smooth(B / 0.6)), 0.4 + 1.3 * B); v.rec = r; r.nodes = v.nodes; r.fade = [v.m.gain]; this.last[name] = now; this.stats.played++;
        if (q[4] && v.dn < 1.5) this.duck(q[4] * Math.min(1, vol) * (0.35 + 0.65 * B) / (1 + v.dn), 0.15 + q[1] * 0.3);
        this['_' + name](v, now + 0.003 + (v.dl || 0), Math.min(1.2, vol), B);   /* DISTANCE: a far event arrives a little late */
      } finally { this.vClose(r); }
    } catch (e) { if (this.stats.errors++ < 3) console.warn('audio.play', name, e); } finally { this._pname = null; this._rs = 0; this._trim = 1; this._src = null; this._bg = false; }
  }
  // ---- body: steps, landings, stomps ----
  _step(v, t, vol, B) {
    if (B < 0.2) { const u = B / 0.2; this.nz(v.m, t, 0.06, { f0: fq(1500, 800, u), f1: 320, q: 0.8, g: 1.6, att: 0.002 }); this.os(v.m, t, 0.07, { f0: fq(300, 170, u), f1: 100, g: 1.1, att: 0.002 }); return; } // hatchling: a light pat
    const k = smooth((B - 0.2) / 0.5), dur = du(0.2, 1.15, k);
    this.boom(v, t, { g: 0.5 + 0.5 * k, f0: fq(120, 54, k), f1: fq(50, 24, k), dur, body: fq(700, 300, k), tail: 0.4 * k });
    this.nz(v.m, t, 0.055, { f0: fq(520, 210, k), f1: 90, g: 0.8, att: 0.002 });                                                                   // dull knock of the sole
    if (v.rich && k > 0.25) this.nz(v.m, t + 0.03, dur * 0.6, { buf: 'd', type: 'bandpass', f0: 1900, f1: 650, q: 0.8, g: 1.1 * k, att: 0.012 });   // crushed pavement
  }
  _thud(v, t, vol, B) {
    const k = smooth(B / 0.7), dur = du(0.3, 1.5, k); this.boom(v, t, { g: 0.7 + 0.4 * k, f0: fq(150, 62, k), f1: fq(55, 24, k), dur, body: fq(900, 420, k), crack: 0.3, tail: 0.5 * k });
    this.nz(v.m, t, 0.07, { f0: fq(700, 260, k), f1: 100, g: 0.9, att: 0.002 }); if (v.rich) this.nz(v.m, t + 0.04, dur * 0.7, { buf: 'd', type: 'bandpass', f0: 2200, f1: 600, q: 0.8, g: 1.2 * (0.3 + k), att: 0.015 });
  }
  _quake(v, t, vol, B) {
    const dur = du(1.1, 3.0, B), s = this.subOf(v); this.boom(v, t, { g: 1.15, f0: fq(130, 72, B), f1: fq(42, 21, B), dur, body: 1600, crack: 0.75, tail: 0.9 });
    this.os(s, t + 0.12, dur * 0.85, { f0: fq(72, 46, B), f1: 21, g: 0.6, att: 0.04 });                                                               // the ground rolling away from the impact
    this.nz(v.m, t + 0.06, dur * 0.7, { buf: 'd', type: 'bandpass', f0: 2600, f1: 480, q: 0.7, g: 1.6, att: 0.02 }); if (v.rich) this.nz(v.m, t + dur * 0.3, dur * 0.6, { buf: 'd', type: 'bandpass', f0: 1400, f1: 380, q: 0.9, g: 1.0, att: 0.05 });
  }
  _thunder(v, t, vol, B) {
    const n = this._thN || 0, s = this.subOf(v), dur = 3.2 + 2 * Math.random();
    if (n > 0.45) { const k = (n - 0.45) / 0.55; for (let i = 0, a = 0; i < 4; i++) { this.nz(v.m, t + a, 0.05 + 0.09 * i, { type: 'highpass', f0: 2600 - 500 * i, f1: 900, q: 0.5, g: 0.9 * k * (1 - 0.18 * i), att: 0.001 }); a += 0.025 + 0.05 * Math.random(); } this.nz(v.m, t + 0.04, 0.7, { type: 'bandpass', f0: 900, f1: 180, q: 0.6, g: 1.3 * k, att: 0.004 }); }
    const t1 = t + (n > 0.45 ? 0.08 : 0); this.nz(v.m, t1, dur, { buf: 'b', f0: 240 + 700 * n, f1: 60, q: 0.5, g: 1.1 + 0.5 * n, att: n > 0.45 ? 0.02 : 0.5, hold: 0.3 });
    for (let i = 0; i < (v.rich ? 5 : 3); i++) { const a = 0.35 + i * (0.45 + 0.35 * Math.random()), d = 0.7 + 0.9 * Math.random(); this.nz(v.m, t1 + a, d, { buf: 'b', f0: 170 + 420 * n * Math.random(), f1: 55, q: 0.6, g: (0.55 + 0.6 * Math.random()) * (1 - 0.13 * i), att: d * 0.35 }); }
    this.os(s, t1, dur * 0.8, { f0: 46 + 18 * n, f1: 26, g: 0.35 + 0.5 * n, att: n > 0.45 ? 0.02 : 0.5 });
  }
  _rumble(v, t, vol, B) { const dur = du(1.6, 3.4, B), s = this.subOf(v); this.nz(v.m, t, dur, { buf: 'b', f0: 180, f1: 60, q: 0.6, g: 1.1, att: dur * 0.3, hold: dur * 0.2 }); const k = this.os(s, t, dur, { f0: fq(52, 34, B), f1: fq(40, 26, B), g: 0.8, att: dur * 0.3, hold: dur * 0.2 }); if (k) { const l = this.ctx.createOscillator(), lg = this.ctx.createGain(); l.frequency.value = 5.5; lg.gain.value = 4; l.connect(lg); lg.connect(k.frequency); l.start(t); l.stop(t + dur); } if (v.rich) this.nz(v.m, t + dur * 0.2, dur * 0.6, { buf: 'd', type: 'bandpass', f0: 900, f1: 400, q: 0.8, g: 0.6, att: dur * 0.2 }); }
  // ---- voice ----
  _roar(v, t, vol, B) { if (this.cry('roar', v, t, B, this._src && this._src.palKey)) return; const dur = du(0.5, 3.1, B), f = fq(460, 64, B) * rnd(0.94, 1.06); this.growl(v, t, dur, f, { g: 1.0 }); if (B > 0.35) this.nz(v.m, t, dur * 0.9, { buf: 'b', f0: 500, f1: 120, q: 0.6, g: 0.5 * B, att: 0.1, hold: dur * 0.3 }); }
  _mutter(v, t, vol, B) { this.cry('mutter', v, t, B, this._src && this._src.palKey); }
  _hurt(v, t, vol, B) { if (this.cry('hurt', v, t, B, this._src && this._src.palKey)) return; const dur = du(0.22, 0.75, B); this.growl(v, t + 0.03, dur, fq(620, 110, B) * rnd(0.95, 1.1), { g: 0.7, rise: 1.25, fall: 0.5, hold: 0.2, rough: 0.3, sub: 0.4 }); }
  _down(v, t, vol, B) { const dur = du(0.6, 1.9, B); this.growl(v, t, dur, fq(380, 70, B), { g: 0.8, rise: 1.0, fall: 0.4, hold: 0.25 }); const t2 = t + dur * 0.45, k = smooth(B / 0.7), d2 = du(0.4, 1.8, k); this.boom(v, t2, { g: 0.9 + 0.3 * k, f0: fq(150, 64, k), f1: fq(52, 22, k), dur: d2, body: 800, crack: 0.3, tail: 0.6 * k }); if (v.rich) this.nz(v.m, t2 + 0.05, d2 * 0.7, { buf: 'd', type: 'bandpass', f0: 1800, f1: 500, q: 0.8, g: 1.2, att: 0.02 }); }
  _getup(v, t, vol, B) { const dur = du(0.35, 1.1, B); this.growl(v, t, dur, fq(300, 60, B), { g: 0.6, rise: 1.5, fall: 1.2, hold: 0.5, rough: 0.5 }); this.nz(v.m, t, dur * 0.8, { buf: 'd', type: 'bandpass', f0: 700, f1: 1500, q: 0.8, g: 0.6, att: dur * 0.3 }); }
  // ---- water ----
  _splash(v, t, vol, B) {
    const dur = du(0.4, 1.8, B); this.nz(v.m, t, 0.05, { type: 'highpass', f0: fq(2600, 1200, B), g: 0.6, att: 0.001 });                                          // slap
    this.nz(v.m, t, dur, { f0: fq(4200, 2200, B), f1: fq(600, 220, B), q: 0.6, g: 0.9, att: 0.02 + 0.05 * B });                                                // body of water thrown up
    this.nz(v.m, t + dur * 0.2, dur * 0.9, { buf: 'd', type: 'highpass', f0: fq(3800, 2200, B), q: 0.5, g: 1.4, att: dur * 0.15 });                             // droplets raining back
    if (B > 0.25) { this.os(this.subOf(v), t, dur * 0.6, { f0: fq(110, 58, B), f1: fq(45, 24, B), tp: dur * 0.25, g: 0.8 * smooth(B * 1.5), att: 0.008 }); if (v.rich) this.nz(v.m, t + dur * 0.3, dur * 1.2, { f0: 5000, f1: 1500, type: 'bandpass', q: 0.5, g: 0.3 * B, att: dur * 0.3 }); }
  }
  _bigsplash(v, t, vol, B) { this._splash(v, t, vol, Math.min(1, B + 0.2)); const dur = du(0.8, 2.4, B); this.nz(v.m, t + 0.05, dur, { buf: 'b', f0: 700, f1: 90, q: 0.6, g: 0.9, att: 0.05 }); }
  _wade(v, t, vol, B) { const dur = du(0.25, 1.0, B); this.nz(v.m, t, dur, { f0: fq(1800, 700, B), f1: fq(500, 200, B), q: 0.9, g: 0.6, att: dur * 0.3 }); this.nz(v.m, t + dur * 0.15, dur * 0.8, { buf: 'd', type: 'bandpass', f0: fq(2600, 1400, B), f1: 3500, q: 0.6, g: 0.9, att: dur * 0.25 }); if (B > 0.4) this.nz(v.m, t, dur, { buf: 'b', f0: 260, f1: 90, g: 0.5 * B, att: dur * 0.35 }); }
  // ---- mouth ----
  _crunch(v, t, vol, B) {
    const k = rnd(0.75, 1.3), dur = du(0.1, 0.55, B) * (0.7 + 0.5 * vol);
    this.nz(v.m, t, dur, { buf: 'd', type: 'bandpass', f0: fq(3400, 1300, B) * k, f1: fq(1200, 350, B), q: 0.9, g: 1.9 * (1 + 1.3 * B), att: 0.002 });                           // the thing breaking between the teeth
    this.nz(v.m, t, dur * 0.7, { f0: fq(2400, 800, B) * k, f1: fq(500, 140, B), q: 0.9, g: 0.55 * (1 + 1.3 * B), att: 0.003 });
    if (B > 0.22) this.os(this.subOf(v), t, dur * 1.3, { f0: fq(150, 70, B) * k, f1: fq(60, 28, B), tp: dur * 0.5, g: 0.6 * smooth((B - 0.2) * 2) * (0.5 + 0.5 * vol), att: 0.004 });
  }
  _pop(v, t, vol, B) { const f = fq(820, 240, B) * rnd(0.85, 1.25); this.os(v.m, t, du(0.07, 0.12, B), { f0: f * 0.6, f1: f, tp: 0.025, g: 0.42, att: 0.004 }); }
  _bite(v, t, vol, B) { this.nz(v.m, t, 0.04 + 0.06 * B, { type: 'bandpass', f0: fq(2400, 900, B), f1: fq(1600, 420, B), q: 1.2, g: 1.0 + 1.8 * B, att: 0.001 }); this.os(v.m, t, du(0.07, 0.3, B), { type: 'triangle', f0: fq(420, 130, B), f1: fq(160, 55, B), g: 0.6, att: 0.002 }); if (B > 0.3) this.os(this.subOf(v), t, du(0.12, 0.45, B), { f0: fq(110, 66, B), f1: 30, g: 0.55 * B, att: 0.003 }); }
  _chomp(v, t, vol, B) { this._bite(v, t, vol, B); const d = du(0.16, 0.75, B); this.nz(v.m, t + 0.015, d * 1.1, { buf: 'b', f0: fq(1400, 600, B), f1: fq(260, 90, B), q: 0.7, g: 1.4, att: 0.006 }); for (let i = 1; i < (v.rich ? 4 : 2); i++) this.nz(v.m, t + d * 0.24 * i * rnd(0.8, 1.2), d * 0.22, { type: 'bandpass', f0: fq(1900, 620, B) * rnd(0.8, 1.2), f1: fq(700, 220, B), q: 1.3, g: 1.2 - 0.2 * i, att: 0.002 });   /* the jaw goes through in cracks */ this.nz(v.m, t + 0.03, d, { buf: 'd', type: 'bandpass', f0: fq(2800, 1100, B), f1: fq(900, 300, B), q: 0.9, g: 2.0, att: 0.004 }); this.nz(v.m, t + 0.02, d * 0.8, { f0: fq(1500, 600, B), f1: 160, g: 0.6, att: 0.005 }); this.os(this.subOf(v), t + 0.02, d * 1.2, { f0: fq(140, 72, B), f1: fq(55, 26, B), g: 0.75 * (0.3 + 0.7 * B), att: 0.004 }); }
  // MELEE: a wet rip in three catches, torn plate, small teeth, a clamp shutting, a servo, the furnace, vented steam
  _tear(v, t, vol, B) { const d = du(0.05, 0.13, B), n = v.rich ? 4 : 2; for (let i = 0; i < n; i++) { const a = t + i * d * rnd(0.8, 1.2); this.nz(v.m, a, d * 1.5, { buf: 'd', type: 'bandpass', f0: fq(2100, 800, B) * (1 + 0.12 * i), f1: fq(700, 240, B), q: 1.6, g: 1.5 - 0.22 * i, att: 0.004 }); } this.nz(v.m, t, d * n * 1.6, { f0: fq(900, 380, B), f1: 140, q: 2.2, g: 0.9, att: 0.02 }); this.os(v.m, t + d, d * 3, { f0: fq(260, 85, B), f1: fq(120, 40, B), g: 0.5, att: 0.01 }); }
  _plate(v, t, vol, B) { const d = du(0.16, 0.6, B), f = fq(1500, 420, B); this.nz(v.m, t, 0.05, { type: 'bandpass', f0: 3200, f1: 1500, q: 0.8, g: 1.5, att: 0.001 }); this.os(v.m, t, d, { type: 'square', f0: f, f1: f * 0.72, g: 0.16, att: 0.002 }); this.os(v.m, t + 0.01, d * 1.2, { type: 'sawtooth', f0: f * 1.47, f1: f * 0.9, g: 0.13, att: 0.004 }); this.nz(v.m, t + 0.04, d * 1.3, { buf: 'd', type: 'bandpass', f0: fq(3600, 1700, B), f1: fq(1400, 500, B), q: 3, g: 1.5, att: 0.02 }); if (B > 0.25) this.os(this.subOf(v), t, d, { f0: 90, f1: 36, g: 0.6 * B, att: 0.003 }); }
  _nibble(v, t, vol, B) { this.nz(v.m, t, 0.035 + 0.04 * B, { type: 'bandpass', f0: fq(4200, 1700, B), f1: fq(2200, 800, B), q: 1.5, g: 1.6, att: 0.001 }); this.os(v.m, t, 0.05 + 0.06 * B, { type: 'triangle', f0: fq(700, 230, B), f1: fq(320, 110, B), g: 0.4, att: 0.001 }); }
  _clunk(v, t, vol, B) { const d = du(0.1, 0.4, B); this.nz(v.m, t, 0.04, { type: 'bandpass', f0: fq(1900, 800, B), f1: 420, q: 1, g: 1.8, att: 0.001 }); this.os(v.m, t, d, { type: 'square', f0: fq(320, 105, B), f1: fq(170, 58, B), g: 0.3, att: 0.002 }); this.os(this.subOf(v), t, d * 1.5, { f0: fq(130, 64, B), f1: 28, g: 0.6 * (0.3 + 0.7 * B), att: 0.003 }); }
  _servo(v, t, vol, B) { const d = du(0.3, 0.85, B), f = fq(620, 170, B); this.os(v.m, t, d, { type: 'sawtooth', f0: f * 0.7, f1: f * 1.35, g: 0.12, att: d * 0.25 }); this.nz(v.m, t, d, { type: 'bandpass', f0: f * 3, f1: f * 5, q: 6, g: 0.8, att: d * 0.3 }); }
  _harvest(v, t, vol, B) { const d = du(0.6, 1.3, B); this.nz(v.m, t, d, { f0: fq(700, 260, B), f1: fq(2600, 1300, B), q: 1.4, g: 0.9, att: d * 0.35 }); this.os(v.m, t, d, { type: 'sawtooth', f0: fq(120, 52, B), f1: fq(260, 118, B), g: 0.2, att: d * 0.4 }); this.os(this.subOf(v), t, d, { f0: 38, f1: 62, g: 0.6 * B, att: d * 0.3 }); }
  _steam(v, t, vol, B) { const d = du(0.35, 1.1, B); this.nz(v.m, t, d, { type: 'bandpass', f0: fq(6000, 3000, B), f1: fq(3200, 1400, B), q: 0.6, g: 0.8, att: 0.02 }); }
  _gulp(v, t, vol, B) { const d = du(0.16, 0.5, B), f = fq(380, 95, B), c = this.ctx, k = c.createOscillator(), g = this.env(t, d, 0.8, d * 0.25); k.frequency.setValueAtTime(f, t); k.frequency.exponentialRampToValueAtTime(f * 0.45, t + d * 0.55); k.frequency.exponentialRampToValueAtTime(f * 0.8, t + d); k.connect(g); g.connect(v.m); k.start(t); k.stop(t + d + 0.05); this.nz(v.m, t, d, { f0: fq(900, 400, B), f1: 180, q: 1.5, g: 0.35, att: d * 0.2 }); if (B > 0.3) this.os(this.subOf(v), t, d * 1.2, { f0: f * 0.5, f1: Math.max(24, f * 0.22), g: 0.5 * B, att: 0.02 }); }
  _swallow(v, t, vol, B) { const d = du(0.7, 1.9, B); this._gulp(v, t, vol, Math.min(1, B + 0.1)); this.boom(v, t + 0.12, { g: 0.9, f0: fq(120, 70, B), f1: fq(40, 22, B), dur: d, body: 700, tail: 0.5 }); this.nz(v.m, t, d * 0.6, { f0: 1500, f1: 120, q: 1.2, g: 0.6, att: 0.03 }); }
  // ---- blows ----
  _hit(v, t, vol, B) { const d = du(0.2, 0.9, B); this.nz(v.m, t, d * 0.55, { type: 'bandpass', f0: fq(1500, 480, B), f1: fq(480, 150, B), q: 0.6, g: 1.5, att: 0.002 }); if (B > 0.25) this.nz(v.m, t + 0.01, d * 1.5, { buf: 'b', f0: fq(900, 420, B), f1: 80, q: 0.5, g: 1.5 * smooth(B * 1.4), att: 0.015 }); if (v.rich && B > 0.4) this.nz(v.m, t + 0.05, d * 0.9, { buf: 'd', type: 'bandpass', f0: 1500, f1: 420, q: 0.8, g: 1.1, att: 0.02 });   /* the flesh, the mass behind it, what comes loose: a blow is long and wide, not only loud */ this.nz(v.m, t, 0.05, { type: 'bandpass', f0: fq(2600, 1100, B), q: 0.8, g: 1.0, att: 0.001 }); this.nz(v.m, t, d * 0.6, { f0: fq(2400, 1000, B), f1: 140, q: 0.8, g: 0.9, att: 0.002 }); this.os(v.m, t, d * 0.5, { type: 'triangle', f0: fq(260, 120, B), f1: fq(90, 45, B), tp: d * 0.2, g: 0.7, att: 0.002 }); this.os(this.subOf(v), t, d, { f0: fq(130, 68, B), f1: fq(48, 24, B), tp: d * 0.4, g: 0.85 * (0.35 + 0.65 * B), att: 0.003 }); }
  _impact(v, t, vol, B) { const d = du(0.22, 0.9, B); this.os(this.subOf(v), t, d, { f0: fq(120, 60, B), f1: fq(46, 24, B), tp: d * 0.4, g: 0.8 * (0.4 + 0.6 * B), att: 0.003 }); this.nz(v.m, t, d * 0.7, { buf: 'b', f0: 1400, f1: 120, g: 1.0, att: 0.002 }); this.nz(v.m, t + 0.02, d * 0.8, { buf: 'd', type: 'bandpass', f0: 2000, f1: 600, q: 0.8, g: 1.2, att: 0.008 }); }
  _pinch(v, t, vol, B) { this.nz(v.m, t, 0.018, { type: 'highpass', f0: 3000, g: 0.7, att: 0.0008 }); this.nz(v.m, t + 0.045, 0.02, { type: 'bandpass', f0: 2200, q: 2, g: 0.6, att: 0.0008 }); this.os(v.m, t + 0.02, 0.09, { type: 'triangle', f0: fq(900, 420, B), f1: fq(520, 240, B), g: 0.25, att: 0.004 }); }
  _zap(v, t, vol, B) { const d = rnd(0.25, 0.45), c = this.ctx, g = c.createGain(); g.gain.setValueAtTime(0, t); for (let u = 0; u < d; u += 0.022) g.gain.setValueAtTime(Math.random() < 0.6 ? rnd(0.4, 1) * (1 - u / d) : 0, t + u); g.gain.setValueAtTime(0, t + d); g.connect(v.m); const k = c.createOscillator(); k.type = 'square'; k.frequency.value = rnd(98, 122); const kg = c.createGain(); kg.gain.value = 0.3; k.connect(kg); kg.connect(g); k.start(t); k.stop(t + d + 0.02); const s = c.createBufferSource(), f = c.createBiquadFilter(); s.buffer = this.noiseBuf; s.loop = true; f.type = 'highpass'; f.frequency.value = 2800; s.connect(f); f.connect(g); s.start(t, Math.random()); s.stop(t + d + 0.02); }
  // ---- moves ----
  _dash(v, t, vol, B) { const d = du(0.4, 1.0, B); this.nz(v.m, t, d, { type: 'bandpass', f0: fq(600, 260, B), f1: fq(2600, 1100, B), q: 1.0, g: 0.9, att: d * 0.25 }); this.nz(v.m, t, d * 0.7, { buf: 'b', f0: 300, f1: 900, g: 0.6 * (0.3 + B), att: d * 0.2 }); this.os(this.subOf(v), t, d * 0.6, { f0: fq(90, 46, B), f1: fq(150, 70, B), g: 0.6 * (0.3 + 0.7 * B), att: 0.03 }); }
  _whoosh(v, t, vol, B) { const d = du(0.45, 1.3, B); this.nz(v.m, t, d, { type: 'bandpass', f0: fq(420, 170, B), f1: fq(1500, 620, B), q: 0.9, g: 1, att: d * 0.55 }); this.nz(v.m, t + d * 0.5, d * 0.7, { type: 'bandpass', f0: fq(1300, 520, B), f1: fq(300, 120, B), q: 0.8, g: 0.8, att: 0.04 }); this.nz(v.m, t, d * 1.2, { buf: 'b', f0: 500, f1: 120, q: 0.5, g: 0.9 * B, att: d * 0.5 }); }   /* a lump of house flying past */
  _jump(v, t, vol, B) { const d = du(0.3, 0.9, B); this.os(this.subOf(v), t, d * 0.5, { f0: fq(140, 60, B), f1: fq(60, 28, B), g: 0.7 * (0.3 + 0.7 * B), att: 0.004 }); this.nz(v.m, t, 0.06, { f0: fq(900, 350, B), f1: 120, g: 0.6, att: 0.002 }); this.nz(v.m, t + 0.03, d, { type: 'bandpass', f0: fq(500, 220, B), f1: fq(2000, 900, B), q: 1, g: 0.6, att: d * 0.35 }); }
  _whirl(v, t, vol, B) { const n = 3, d = du(0.75, 1.2, B) / n; for (let i = 0; i < n; i++) { const t0 = t + i * d * 0.95; this.nz(v.m, t0, d * 1.3, { type: 'bandpass', f0: fq(500, 200, B), f1: fq(2400, 900, B), q: 1.4, g: 0.8 * (1 - 0.15 * i), att: d * 0.5 }); this.os(this.subOf(v), t0, d, { f0: fq(100, 48, B), f1: fq(64, 32, B), g: 0.45 * (0.3 + 0.7 * B), att: d * 0.35 }); } }
  // ---- atomic breath: ignition and die-down (the sustained beam is loop('breath')) ----
  _breath_on(v, t, vol, B) {
    this.os(v.m, t, 0.2, { type: 'sawtooth', f0: fq(160, 60, B), f1: fq(900, 340, B), g: 0.3, g1: 0.2, att: 0.12 }); this.nz(v.m, t, 0.2, { type: 'bandpass', f0: 500, f1: 4000, q: 1.5, g: 0.5, g1: 0.3, att: 0.14 });   // charge: a short rising whine
    const t1 = t + 0.14, d = du(0.5, 1.4, B); this.nz(v.m, t1, 0.06, { type: 'highpass', f0: 2000, g: 0.9, att: 0.001 }); this.boom(v, t1, { g: 0.9, f0: fq(170, 90, B), f1: fq(52, 26, B), dur: d, body: 2600, tail: 0.3 });           // ignition
    this.nz(v.m, t1, d * 0.6, { type: 'bandpass', f0: 3000, f1: 700, q: 0.8, g: 0.6, att: 0.01 });
  }
  _breath_off(v, t, vol, B) { const d = du(0.35, 1.0, B); this.nz(v.m, t, d, { type: 'bandpass', f0: 2400, f1: 200, q: 0.9, g: 0.5, att: 0.01 }); this.nz(v.m, t, d * 0.8, { buf: 'd', type: 'highpass', f0: 3000, q: 0.5, g: 0.8, att: 0.02 }); }
  // ---- destruction ----
  _crumble(v, t, vol, B) {
    const d = du(0.5, 1.5, B); this.os(this.subOf(v), t, d * 0.7, { f0: fq(130, 62, B), f1: fq(46, 25, B), tp: d * 0.3, g: 0.75 * (0.4 + 0.6 * B), att: 0.006 }); this.nz(v.m, t, d, { buf: 'b', f0: 1000, f1: 90, g: 1.0, att: 0.01 });
    this.nz(v.m, t + 0.02, d * 0.9, { buf: 'd', type: 'bandpass', f0: fq(2700, 1400, B), f1: 450, q: 0.8, g: 1.8, att: 0.015 }); if (v.rich) this.nz(v.m, t + d * 0.35, d * 0.7, { buf: 'd', type: 'bandpass', f0: 1500, f1: 350, q: 0.9, g: 1.1, att: 0.04 });
  }
  _debris(v, t, vol, B) { const d = du(0.6, 1.6, B); this.nz(v.m, t, d, { buf: 'd', type: 'bandpass', f0: fq(3000, 1500, B), f1: 500, q: 0.7, g: 2.0, att: 0.03 }); this.nz(v.m, t + d * 0.2, d * 0.8, { buf: 'd', type: 'bandpass', f0: 1300, f1: 300, q: 0.9, g: 1.3, att: 0.05 }); this.nz(v.m, t, d * 0.8, { buf: 'b', f0: 500, f1: 90, g: 0.5, att: 0.05 }); }
  _groanL(dst, t, d, B, g) { // steel and concrete under strain: slow beating saws through a wandering resonance + stress ticks
    const c = this.ctx, bp = c.createBiquadFilter(), e = this.env(t, d, g, d * 0.3, d * 0.3), f = fq(150, 62, B) * rnd(0.9, 1.1); bp.type = 'bandpass'; bp.Q.value = 6; bp.frequency.setValueAtTime(f * 3, t); bp.frequency.linearRampToValueAtTime(f * 5, t + d * 0.4); bp.frequency.linearRampToValueAtTime(f * 2.4, t + d); bp.connect(e); e.connect(dst);
    for (const r of [1, 1.07, 1.5]) { const k = c.createOscillator(); k.type = 'sawtooth'; k.frequency.setValueAtTime(f * r, t); k.frequency.linearRampToValueAtTime(f * r * rnd(0.8, 0.95), t + d * 0.6); k.frequency.linearRampToValueAtTime(f * r * rnd(0.6, 0.75), t + d); k.connect(bp); k.start(t); k.stop(t + d + 0.05); }
    this.nz(dst, t + d * 0.1, d * 0.8, { buf: 'd', type: 'bandpass', f0: 1600, f1: 900, q: 2, g: g * 1.5, att: d * 0.3 });
  }
  _groan(v, t, vol, B) { const d = du(0.9, 2.4, B); this._groanL(v.m, t, d, B, 1.6); this.os(this.subOf(v), t, d, { f0: fq(70, 40, B), f1: fq(52, 30, B), g: 0.5 * (0.3 + 0.7 * B), att: d * 0.3, hold: d * 0.3 }); }
  _collapse(v, t, vol, B) {
    const d = du(2.6, 5.4, B) * (0.75 + 0.35 * vol), s = this.subOf(v); this.boom(v, t, { g: 1.0, f0: fq(100, 58, B), f1: 21, dur: d * 0.45, body: 1300, crack: 0.55 });
    this.nz(v.m, t, d, { buf: 'b', f0: 480, f1: 55, q: 0.6, g: 1.2, att: d * 0.2, hold: d * 0.15 });                                                             // the roar of the falling mass: swells, then settles
    this.os(s, t, d, { f0: fq(62, 44, B), f1: 20, g: 0.9, att: d * 0.16, hold: d * 0.15 });
    for (let i = 0; i < (v.rich ? 3 : 2); i++) this.nz(v.m, t + d * (0.1 + 0.2 * i), d * 0.4, { buf: 'd', type: 'bandpass', f0: 2700 - 550 * i, f1: 480, q: 0.7, g: 1.8 - 0.3 * i, att: 0.05 });   // floors pancaking
    if (v.rich) this._groanL(v.m, t, d * 0.35, B, 0.5);
    this.os(s, t + d * 0.55, d * 0.4, { f0: fq(70, 52, B), f1: 23, g: 0.75, att: 0.01 }); this.nz(v.m, t + d * 0.55, d * 0.4, { buf: 'b', f0: 600, f1: 70, g: 0.7, att: 0.01 });      // the final settle
  }
  _topple(v, t, vol, B) { const lean = du(0.16, 0.5, B); this._groanL(v.m, t, lean + 0.1, Math.max(0, B - 0.15), 0.7); const t1 = t + lean, k = smooth(B / 0.7), d = du(0.22, 1.2, k); this.boom(v, t1, { g: 0.7 + 0.3 * k, f0: fq(170, 66, k), f1: fq(60, 25, k), dur: d, body: 900, crack: 0.3 }); this.nz(v.m, t1 + 0.02, d * 0.8, { buf: 'd', type: 'bandpass', f0: 2200, f1: 600, q: 0.8, g: 1.4, att: 0.01 }); }
  _explode(v, t, vol, B) {
    const d = du(0.7, 2.0, B) * (0.75 + 0.4 * vol); this.nz(v.m, t, 0.04, { type: 'highpass', f0: 2400, f1: 1000, g: 1.1, att: 0.0008 });                         // the crack of the shock front
    this.boom(v, t, { g: 1.05, f0: fq(160, 84, B), f1: fq(44, 23, B), dur: d, body: 3200, tail: 0.65 }); this.nz(v.m, t + 0.01, d * 0.5, { f0: 2600, f1: 180, q: 0.7, g: 0.85, att: 0.008 }); this.nz(v.m, t, d * 0.35, { type: 'bandpass', f0: 1400, f1: 380, q: 0.7, g: 1.0, att: 0.002 });  // fireball + the blast in the band every speaker can play
    if (v.rich) this.nz(v.m, t + 0.1, d * 0.7, { buf: 'd', type: 'bandpass', f0: 2400, f1: 700, q: 0.7, g: 1.0, att: 0.05 });
  }
  _boom(v, t, vol, B) { const d = du(0.6, 1.7, B) * (0.75 + 0.4 * vol); this.nz(v.m, t, 0.035, { type: 'highpass', f0: 2200, g: 0.9, att: 0.0008 }); this.boom(v, t, { g: 1.0, f0: fq(150, 80, B), f1: fq(46, 24, B), dur: d, body: 2400, tail: 0.5 }); this.nz(v.m, t + 0.01, d * 0.45, { f0: 2000, f1: 200, q: 0.7, g: 0.55, att: 0.008 }); }
  _shell(v, t, vol, B) { this.nz(v.m, t, 0.03, { type: 'highpass', f0: 1800, g: 0.9, att: 0.0008 }); this.nz(v.m, t, 0.3, { f0: 2400, f1: 250, q: 0.7, g: 0.8, att: 0.002 }); this.os(v.m, t, 0.2, { type: 'triangle', f0: 220, f1: 70, g: 0.5, att: 0.002 }); this.os(this.subOf(v), t, 0.35, { f0: 110, f1: 40, tp: 0.12, g: 0.7, att: 0.002 }); }
  /* SIEGE: a jet low overhead (a rising tear, then the falling roar behind it), its boom, a megaphone too far off to make out a word, the grid going down */
  _jetpass(v, t, vol, B) { this.nz(v.m, t, 1.0, { type: 'bandpass', f0: 1500, f1: 2600, q: 0.8, g: 0.5, att: 0.75, hold: 0.1 }); this.nz(v.m, t + 0.85, 2.2, { type: 'bandpass', f0: 1700, f1: 260, q: 0.6, g: 1.2, att: 0.08, hold: 0.25 }); this.nz(v.m, t + 0.8, 2.4, { buf: 'b', f0: 520, f1: 120, q: 0.6, g: 1.3, att: 0.12, hold: 0.4 }); }
  _sonic(v, t, vol, B) { this.boom(v, t, { g: 0.95, f0: 92, f1: 30, dur: 0.75, body: 1500, crack: 0.8, tail: 0.7 }); this.nz(v.m, t + 0.11, 0.05, { type: 'highpass', f0: 1500, g: 0.5, att: 0.001 }); }
  _megaphone(v, t, vol, B) {
    const c = this.ctx, hp = c.createBiquadFilter(), lp = c.createBiquadFilter(), g = c.createGain(); hp.type = 'highpass'; hp.frequency.value = 520; hp.Q.value = 1.1; lp.type = 'bandpass'; lp.frequency.value = 1450; lp.Q.value = 0.7; g.gain.value = 1.5; hp.connect(lp); lp.connect(g); g.connect(v.m);
    this.nz(g, t, 0.05, { type: 'bandpass', f0: 2400, q: 3, g: 0.3, att: 0.002 }); let u = t + 0.1; const f = 118 + Math.random() * 46, n = 4 + ((Math.random() * 3) | 0), V = [OO, AH, EE];
    for (let i = 0; i < n; i++) { const d = 0.13 + Math.random() * 0.15, k = f * (1.12 - 0.05 * i) * (0.95 + Math.random() * 0.1); this.vowel(hp, u, d, k, k * (i === n - 1 ? 0.8 : 1.04), V[(Math.random() * 3) | 0], 0.5, 0.02, 0.05, 0, 1, -8); u += d + (Math.random() < 0.3 ? 0.14 : 0.03); }
    this.nz(g, u + 0.03, 0.09, { type: 'bandpass', f0: 1800, f1: 900, q: 3, g: 0.25, att: 0.002 }); }
  _brown(v, t, vol, B) { this.os(v.m, t, 0.9, { type: 'sawtooth', f0: 100, f1: 42, tp: 0.8, g: 0.16, att: 0.02, hold: 0.2 }); this.nz(v.m, t, 0.08, { type: 'highpass', f0: 2600, g: 0.4, att: 0.001 }); this.nz(v.m, t + 0.05, 0.5, { type: 'bandpass', f0: 900, f1: 200, q: 1.4, g: 0.4, att: 0.01 }); }
  _missile(v, t, vol, B) { const d = 1.0; this.nz(v.m, t, d, { type: 'bandpass', f0: 900, f1: 3200, q: 0.9, g: 0.7, att: 0.06, hold: 0.3 }); this.nz(v.m, t, d * 0.8, { buf: 'b', f0: 700, f1: 300, g: 0.7, att: 0.03, hold: 0.25 }); this.os(this.subOf(v), t, 0.5, { f0: 80, f1: 50, g: 0.4, att: 0.02 }); }
  _glass(v, t, vol, B) { const k = rnd(0.8, 1.3) * fq(1.15, 0.7, B), d = du(0.28, 0.6, B); this.nz(v.m, t, 0.025, { type: 'highpass', f0: 2800 * k, g: 0.8, att: 0.0008 }); this.nz(v.m, t, d, { buf: 'd', type: 'highpass', f0: 3600 * k, f1: 5500 * k, q: 0.7, g: 2.2, att: 0.002 }); for (let i = 0; i < (v.rich ? 3 : 2); i++) this.os(v.m, t + 0.01 + Math.random() * 0.14, rnd(0.1, 0.2), { f0: rnd(2600, 6400) * k, g: 0.06, att: 0.001 }); }
  _shatter(v, t, vol, B) { const d = du(0.7, 1.7, B), k = fq(1.1, 0.7, B); this.nz(v.m, t, 0.04, { type: 'highpass', f0: 2000 * k, g: 1.0, att: 0.0008 }); this.nz(v.m, t, d * 0.5, { f0: 3000, f1: 300, g: 0.6, att: 0.003 }); this.nz(v.m, t, d, { buf: 'd', type: 'highpass', f0: 3000 * k, f1: 5000 * k, q: 0.7, g: 2.4, att: 0.01, hold: d * 0.15 }); this.nz(v.m, t + d * 0.25, d * 0.8, { buf: 'd', type: 'bandpass', f0: 5200 * k, f1: 3000 * k, q: 1.5, g: 1.6, att: d * 0.1 }); for (let i = 0; i < 5; i++) this.os(v.m, t + Math.random() * d * 0.5, rnd(0.12, 0.3), { f0: rnd(2200, 6000) * k, g: 0.05, att: 0.001 }); this.os(this.subOf(v), t, d * 0.4, { f0: fq(120, 70, B), f1: 36, g: 0.4 * (0.3 + 0.7 * B), att: 0.004 }); }
  _metal(v, t, vol, B) { const d = du(0.3, 1.1, B), f = fq(520, 150, B) * rnd(0.85, 1.2); this.ring(v.m, t, d, f, 0.5); this.nz(v.m, t, d * 0.5, { f0: 3000, f1: 300, q: 0.8, g: 0.8, att: 0.002 }); this.os(v.m, t + 0.03, d * 0.5, { type: 'sawtooth', f0: f * 2.8, f1: f * 1.7, g: 0.08, att: d * 0.15 }); this.os(this.subOf(v), t, d * 0.7, { f0: fq(140, 68, B), f1: fq(52, 26, B), tp: d * 0.25, g: 0.7 * (0.35 + 0.65 * B), att: 0.003 }); }
  _fire(v, t, vol, B) { const d = du(0.45, 1.0, B); this.nz(v.m, t, d, { f0: 300, f1: fq(1400, 700, B), q: 0.7, g: 0.6, att: d * 0.3 }); this.nz(v.m, t, d, { buf: 'd', type: 'bandpass', f0: 2600, f1: 1800, q: 0.7, g: 0.9, att: d * 0.2 }); this.nz(v.m, t, d * 0.8, { buf: 'b', f0: 260, f1: 120, g: 0.5, att: d * 0.3 }); }
  _sizzle(v, t, vol, B) { const d = rnd(0.35, 0.6), c = this.ctx, g = this.nz(v.m, t, d, { type: 'highpass', f0: 4200, f1: 7000, q: 0.6, g: 0.4, att: 0.02, hold: d * 0.3 }), l = c.createOscillator(), lg = c.createGain(); l.type = 'square'; l.frequency.value = rnd(22, 34); lg.gain.value = 0.15; l.connect(lg); lg.connect(g.gain); l.start(t); l.stop(t + d); this.nz(v.m, t, d, { buf: 'd', type: 'bandpass', f0: 3800, f1: 2400, q: 1, g: 1.0, att: 0.01 }); }
  _alarm(v, t) { const lp = this.ctx.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = 2600; lp.connect(v.m); for (let i = 0; i < 4; i++) this.os(lp, t + i * 0.22, 0.17, { type: 'square', f0: i % 2 ? 880 : 1180, g: 0.1, g1: 0.06, att: 0.004 }); }
  // ---- non-spatial stingers: heavy, low, brassy (no thin beeps) ----
  _brass(dst, t, d, notes, g, open = 1500) { // detuned saw stack through an opening low-pass
    const c = this.ctx, lp = kr(c.createBiquadFilter()), e = this.env(t, d, g, 0.03, d * 0.3); lp.type = 'lowpass'; lp.Q.value = 1.2; lp.frequency.setValueAtTime(260, t); lp.frequency.exponentialRampToValueAtTime(open, t + Math.min(0.25, d * 0.3)); lp.frequency.exponentialRampToValueAtTime(320, t + d); lp.connect(e); e.connect(dst);
    for (const n of notes) for (const det of [-9, 9]) { const k = c.createOscillator(), kg = c.createGain(); k.type = 'sawtooth'; k.frequency.value = midi(n); k.detune.value = det; kg.gain.value = 0.5 / Math.sqrt(notes.length); k.connect(kg); kg.connect(lp); k.start(t); k.stop(t + d + 0.05); }
  }
  _drum(v, t, g = 1, f = 100) { this.os(this.subOf(v), t, 0.7, { f0: f, f1: 34, tp: 0.25, g: g * 0.9, att: 0.003 }); this.os(v.m, t, 0.3, { type: 'triangle', f0: f * 1.8, f1: 60, tp: 0.1, g: g * 0.5, att: 0.002 }); this.nz(v.m, t, 0.16, { f0: 900, f1: 150, g: g * 0.5, att: 0.002 }); }
  _unlock(v, t) { this._drum(v, t, 0.9, 110); this._brass(v.m, t, 1.3, [33, 45, 52], 0.5, 1800); this._brass(v.m, t + 0.12, 1.1, [57, 64], 0.28, 2400); this.nz(v.m, t, 0.9, { type: 'bandpass', f0: 600, f1: 5000, q: 1.2, g: 0.25, g1: 0.1, att: 0.5 }); }
  _tier(v, t) { this.os(this.subOf(v), t, 0.5, { f0: 36, f1: 68, g: 0.7, g1: 0.4, att: 0.3 }); this.nz(v.m, t, 0.45, { buf: 'b', f0: 200, f1: 1200, g: 0.6, g1: 0.4, att: 0.35 }); const t1 = t + 0.38; this._drum(v, t1, 1.0, 120); this._brass(v.m, t1, 1.2, [33, 40, 45], 0.55, 1500); }
  _ui(v, t) { this.os(v.m, t, 0.09, { type: 'triangle', f0: 240, f1: 110, tp: 0.05, g: 0.5, att: 0.002 }); this.nz(v.m, t, 0.03, { type: 'bandpass', f0: 1400, q: 1.2, g: 0.3, att: 0.001 }); }
  _win(v, t) { const ch = [[45, 52, 57, 61], [50, 57, 62, 66], [52, 59, 64, 68], [45, 57, 64, 69, 73]]; ch.forEach((n, i) => { const t0 = t + i * 0.42, last = i === 3; this._drum(v, t0, last ? 1.1 : 0.8, last ? 120 : 100); this._brass(v.m, t0, last ? 2.6 : 0.6, n, 0.5, last ? 2600 : 1900); }); this.os(this.subOf(v), t + 1.26, 2.4, { f0: 55, f1: 41, g: 0.6, att: 0.05, hold: 0.8 }); }
  _lose(v, t) { const ch = [[45, 52, 57, 60], [43, 50, 55, 58], [41, 48, 53, 56], [33, 40, 45]]; ch.forEach((n, i) => { const t0 = t + i * 0.5, last = i === 3; this._brass(v.m, t0, last ? 2.6 : 0.7, n, 0.45, last ? 700 : 1100); if (last) { this._drum(v, t0, 1.1, 80); this.os(this.subOf(v), t0, 2.6, { f0: 55, f1: 27, g: 0.8, att: 0.02 }); this.nz(v.m, t0, 2.2, { buf: 'b', f0: 400, f1: 60, g: 0.7, att: 0.02 }); } }); }

  // ---------- Katamari-feel one-shots (called by feel.js): pickup / combo / beat / woosh / showdown / chapter ----------
  // non-spatial; own rate gates so they never flood the voice cap. They grow up with the hero: cute blips for a hatchling, low thumps for a titan.
  feel(name, a = 0, b = 0) {
    try {
      if (!this.ctx || this.muted) return; const c = this.ctx, now = c.currentTime;
      const gap = { pickup: 0.1, combo: 0.3, beat: 0.4, woosh: 0.5, showdown: 1, chapter: 1 }[name], key = 'f_' + name; if (gap === undefined) return;
      if (this.last[key] && now - this.last[key] < gap) return; if (name === 'pickup' && this.crush && this.crush('pickup', null, null, 1)) return; this.last[key] = now; const B = this.heroBig();
      const r = this.vBegin('f_' + name, name === 'pickup' ? 2 : 50, 1, name === 'pickup' ? 0.25 : 1.4); if (!r) return; this._fr = r;
      const v = this.vchain(null, null, 1, 1, name === 'pickup' ? 0 : 2, B); v.rec = r; r.nodes = v.nodes; r.fade = [v.m.gain]; const d = v.m, t = now + 0.003;
      const PENT = [0, 2, 4, 7, 9];
      switch (name) {
        case 'pickup': { // a = midi note (higher for small items, rising with the combo), b = item size / max edible size
          const f = midi(a - Math.round(22 * B)), dur = du(0.12, 0.2, B); this.os(d, t, dur, { f0: f * 0.72, f1: f, tp: 0.03, g: 0.2 * (1 - 0.45 * B), att: 0.006 }); if (B < 0.4) this.os(d, t, 0.06, { type: 'triangle', f0: f * 2, g: 0.04, att: 0.004 });
          const w = Math.max(b, B * 0.8); if (w > 0.3) { this.os(d, t, 0.16 + 0.2 * B, { f0: fq(170, 100, B) - 40 * b, f1: fq(70, 42, B), tp: 0.07, g: 0.34 * w, att: 0.003 }); if (B > 0.3) { this.nz(d, t, 0.08 + 0.1 * B, { buf: 'd', type: 'bandpass', f0: fq(2400, 1200, B), f1: 500, q: 0.9, g: 0.9 * B, att: 0.002 }); this.os(this.subOf(v), t, 0.2 + 0.25 * B, { f0: fq(100, 62, B), f1: fq(50, 28, B), g: 0.4 * w * B, att: 0.004 }); } } break; }
        case 'combo': { const base = 52 + a * 2 - Math.round(8 * B), lp = c.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = 1900; lp.Q.value = 1; lp.connect(d); [0, 7, 12, 19].forEach((q, i) => { const f = midi(base + q); for (const det of [-8, 8]) this.os(lp, t + i * 0.06, 0.34, { type: 'sawtooth', f0: f, g: 0.11, att: 0.006, det }); }); this.os(this.subOf(v), t + 0.18, 0.5, { f0: 92, f1: 40, tp: 0.2, g: 0.5, att: 0.004 }); this.nz(d, t + 0.18, 0.12, { f0: 900, f1: 200, g: 0.3, att: 0.002 }); break; }
        case 'beat': { const n = 40 + PENT[a % 5] + 12 * (((a / 5) | 0) % 2); this._drum(v, t, 0.8, fq(150, 90, B)); this._brass(d, t, 0.7, [n, n + 7], 0.3, 1400); break; } // a = tier number: climbs a pentatonic ladder
        case 'woosh': { const k = 0.5 + 0.5 * clamp(a, 0, 1); this.nz(d, t, 0.7, { type: 'bandpass', f0: 250, f1: 2400, q: 1.0, g: 0.6 * k, att: 0.16 }); this.nz(d, t, 0.6, { buf: 'b', f0: 200, f1: 700, g: 0.5 * k, att: 0.15 }); this.os(this.subOf(v), t, 0.8, { f0: 90, f1: 32, g: 0.7 * k, att: 0.05 }); break; }
        case 'showdown': { this._drum(v, t, 1.1, 90); this._brass(d, t, 2.4, [25, 32, 37, 44], 0.7, 1100); this.os(this.subOf(v), t, 2.2, { f0: 49, f1: 34, g: 0.8, att: 0.02, hold: 0.6 }); this.nz(d, t, 1.2, { f0: 200, f1: 2600, q: 0.8, g: 0.3, g1: 0.2, att: 0.8 }); this.duck(0.6, 1.2); break; }
        case 'chapter': { this._brass(d, t, 3.0, [45, 52, 57, 61, 64], 0.4, 1700); this.os(this.subOf(v), t, 2.6, { f0: 55, f1: 50, g: 0.5, att: 0.4, hold: 1 }); [57, 64, 69, 73].forEach((q, i) => this.os(d, t + i * 0.12, 2.4, { type: 'triangle', f0: midi(q), g: 0.06, att: 0.4 })); break; }
      }
    } catch (e) { if (this.stats.errors++ < 3) console.warn('audio.feel', name, e); } finally { if (this._fr) { const r = this._fr; this._fr = null; this.vClose(r); } }
  }
  // ---------- continuous loops ----------
  // atomic breath: tearing core (noise through a fluttering band-pass) + distorted detuned saws + high sizzle + a throbbing sub. The game calls this every frame (R = hero radius).
  loop(name, on, x, z, R = 1) {
    if (name === 'siren') return this.sirenLoop(on, x, z); // SOCIAL
    if (name === 'breath' && R > 0 && x !== undefined && x !== null) this.heroR = R;   // the per-frame hero radius: the size yardstick for every cue that does not carry its own
    if (!this.ctx || name !== 'breath') return; if (this.smp && this.smp.atomic) on = false;   /* the recorded beam replaces the synth one */
    const c = this.ctx; let L = this.loops[name];
    try {
      if (on && !L) {
        const t = c.currentTime, g = c.createGain(), sg = c.createGain(), src = [], N = []; g.gain.value = 0; sg.gain.value = 0; g.connect(this.sfxBus); sg.connect(this.subBus); if (this.verbL) { const w = c.createGain(); w.gain.value = 0.35; g.connect(w); w.connect(this.verbL); N.push(w); }
        const osc = (type, f) => { const k = c.createOscillator(); k.type = type; k.frequency.value = f; k.start(t); src.push(k); return k; }, gain = (v) => { const n = c.createGain(); n.gain.value = v; N.push(n); return n; };
        const nsrc = () => { const s = c.createBufferSource(); s.buffer = this.noiseBuf; s.loop = true; s.start(t, Math.random()); src.push(s); return s; };
        // tearing core
        const bp = c.createBiquadFilter(); bp.type = 'bandpass'; bp.frequency.value = 1100; bp.Q.value = 0.8; const ng = gain(0.9); nsrc().connect(bp); bp.connect(ng); ng.connect(g);
        const fl = osc('sawtooth', 41), flg = gain(420); fl.connect(flg); flg.connect(bp.frequency);
        // distorted beam body
        const sh = shaper(c, this.grit, 256), bb = c.createBiquadFilter(), sg1 = gain(0.5), o1 = osc('sawtooth', 62), o2 = osc('sawtooth', 62.7), pg = gain(0.5); bb.type = 'bandpass'; bb.frequency.value = 600; bb.Q.value = 0.7; o1.connect(pg); o2.connect(pg); pg.connect(sh); sh.connect(bb); bb.connect(sg1); sg1.connect(g);
        // sizzle
        const hp = c.createBiquadFilter(), hg = gain(0.16), hl = osc('square', 27), hlg = gain(0.08); hp.type = 'highpass'; hp.frequency.value = 4800; nsrc().connect(hp); hp.connect(hg); hg.connect(g); hl.connect(hlg); hlg.connect(hg.gain);
        // throbbing sub
        const so = osc('sine', 40), tg = gain(0.7), tl = osc('sine', 8.5), tlg = gain(0.3); so.connect(tg); tg.connect(sg); tl.connect(tlg); tlg.connect(tg.gain);
        L = this.loops[name] = { g, sg, bp, o1, o2, so, src, nodes: N.concat([g, sg, bp, sh, bb, hp]), was: false };
        if (this.regLoop) { const LL = L; this.regLoop('loop:' + name, src, g, { lease: 2, nodes: LL.nodes, onStop: () => { clearTimeout(LL.stopT); if (this.loops[name] === LL) delete this.loops[name]; } }); }
      }
      if (!L) return; const t = c.currentTime; if (this.touchLoop) this.touchLoop('loop:' + name);
      if (on) {
        const d = this.cam, B = bigOf(R, this._sc.tier); const v = 0.6 * this.att(x, z, 2).g; void d;
        const m = this.muted ? 0 : v; L.g.gain.setTargetAtTime(m, t, 0.07); L.sg.gain.setTargetAtTime(m * (0.35 + 0.65 * B), t, 0.07);
        const f = fq(150, 46, B); L.o1.frequency.setTargetAtTime(f, t, 0.1); L.o2.frequency.setTargetAtTime(f * 1.012, t, 0.1); L.so.frequency.setTargetAtTime(fq(92, 36, B), t, 0.1); L.bp.frequency.setTargetAtTime(fq(1700, 800, B) + 180 * Math.sin(t * 7), t, 0.05);
        if (L.stopT) { clearTimeout(L.stopT); L.stopT = 0; } L.was = true;
      } else {
        L.g.gain.setTargetAtTime(0, t, 0.1); L.sg.gain.setTargetAtTime(0, t, 0.1); if (L.was) { L.was = false; this.play('breath_off', x, z, 0.8, R); }
        if (!L.stopT) L.stopT = setTimeout(() => { for (const s of L.src) { try { s.stop(); } catch (e) { /* stopped */ } } for (const n of L.nodes) { try { n.disconnect(); } catch (e) { /* gone */ } } delete this.loops[name]; }, 900);
      }
    } catch (e) { if (this.stats.errors++ < 3) console.warn('audio.loop', e); }
  }

  // ---------- SOCIAL: crowd / traffic cues (play('ooh' | 'gasp' | 'scream' | 'horn' | 'siren' | 'skid' | 'crash', x, z, vol)) ----------
  vowel(dst, t0, dur, f0, f1, vow, g, att, rel, vib = 0, n = 2, ref = 0) { // a few sawtooth voices through vowel formants; ref (dB, < 0) = level-normalise against the formant response at this pitch
    if (ref) g *= clamp(Math.sqrt(Math.pow(10, ref / 10) / vowPow(f0, f1, vow, vib)), 0.35, 3);
    const c = this.ctx, mix = c.createGain(), env = c.createGain(); env.gain.setValueAtTime(0.0001, t0); env.gain.linearRampToValueAtTime(g, t0 + att); env.gain.setValueAtTime(g, Math.max(t0 + att, t0 + dur - rel)); env.gain.linearRampToValueAtTime(0.0001, t0 + dur); env.connect(dst);
    for (const v of vow) { const b = c.createBiquadFilter(), ga = c.createGain(); b.type = 'bandpass'; b.frequency.value = v[0]; b.Q.value = v[1]; ga.gain.value = v[2]; mix.connect(b); b.connect(ga); ga.connect(env); }
    let lg = null; if (vib) { const lfo = c.createOscillator(); lg = c.createGain(); lfo.frequency.value = vib; lg.gain.value = f0 * 0.03; lfo.connect(lg); lfo.start(t0); lfo.stop(t0 + dur + 0.05); }
    for (let i = 0; i < n; i++) { const o = c.createOscillator(); o.type = 'sawtooth'; o.frequency.setValueAtTime(f0 * (1 + 0.004 * i), t0); o.frequency.linearRampToValueAtTime(f1, t0 + dur); o.detune.value = (i % 2 ? 1 : -1) * (5 + Math.random() * 6); if (lg) lg.connect(o.frequency); o.connect(mix); o.start(t0); o.stop(t0 + dur + 0.05); }
  }
  cue(name, x, z, vol = 1, R = 1) {
    if (!this.ctx || this.muted) return; const c = this.ctx, now = c.currentTime, q = CUES[name];
    if (this.last[name] && now - this.last[name] < q[0]) return; 
    if (name === 'scream' && this.smp && this.smp.scream) { const P = ['scream', 'scream_m2', 'scream_m3', 'scream_w1', 'scream_w2', 'scream_w3', 'scream_w4'].filter((k) => this.smp[k] && k !== this.last.screamK), k = P[(Math.random() * P.length) | 0];   // recorded men and women, never the same one twice running
      if (now - (this.last.screamS || 0) > 0.7 && this.sample(k, x, z, 0.5 * vol * Math.min(1, Math.pow(3 / (this.cam.R || 1), 1.3)), 0.94 + Math.random() * 0.12, 0, Math.min(4, this.smp[k].duration))) { this.last.screamS = now; this.last.screamK = k; } return; }
    if (name === 'sirenPolice' && this.smp && this.smp.police) { if (now - (this.last.sirenS || 0) < 2.5) return; if (this.sample('police', x, z, 0.9 * Math.max(0.5, vol), 1, 0, Math.min(5.3, this.smp.police.duration), 2)) this.last.sirenS = now; return; }   /* STORY: a police cruiser always sounds like one */
    if (name === 'sirenPolice') return this.play('siren', x, z, vol, R);
    if (name === 'siren' && this.smp && (this.smp.police || this.smp.ambulance)) {   // recorded police / ambulance sirens: each responder is its own source, fainter with distance and with the monster's size
      if (now - (this.last.sirenS || 0) < 2.5 || (x != null && this.att(x, z, 2).g < 0.03)) return;   /* DISTANCE: far sirens are not played at all */
      const amb = this.smp.ambulance && (!this.smp.police || Math.random() < 0.4), k = amb ? 'ambulance' : 'police', dur = amb ? 8 : Math.min(5.3, this.smp.police.duration);
      if (this.sample(k, x, z, 0.9 * Math.max(0.5, vol) * Math.max(0.1, Math.min(1, 5 / (this.cam.R || 1))), 1, amb ? Math.random() * 9 : 0, dur, 2)) this.last.sirenS = now; return; }
    if (name === 'siren') vol *= Math.max(0.12, Math.min(1, 4 / (this.cam.R || 1)));   // the bigger the monster, the further its ears are from the street
    if (name === 'siren' && x != null && this.att(x, z, q[2]).g < 0.03) return;   // far sirens are not played at all
    const lvl = this.dGain(x, z, vol * 0.6, q[2]); if (!(lvl >= 0.01)) return; const r = this.vBegin('crowd', PRI.crowd, lvl, q[1]); if (!r) return;
    try { const v = this.vchain(x, z, vol * 0.6, q[2], 1, this.heroBig()); if (!v) return; v.rec = r; r.nodes = v.nodes; r.fade = [v.m.gain]; const d = v.m; this.last[name] = now; this.cueRun(name, v, d, now + (v.dl || 0), c); } finally { this.vClose(r); }
  }
  cueRun(name, v, d, now, c) {
    switch (name) {
      case 'ooh': { const f = 190 + Math.random() * 60; for (let i = 0; i < 3; i++) this.vowel(d, now + i * 0.035, 0.55, f * (1 + 0.13 * i), f * (1 + 0.13 * i) * 1.07, OO, 0.3, 0.14, 0.25, 0, 2, -8); this.noise(d, now, 0.5, 'bandpass', 700, 500, 0.8, 0.06, 0.15); break; }
      case 'gasp': this.noise(d, now, 0.32, 'bandpass', 1300, 3400, 1.3, 0.85, 0.11); this.noise(d, now + 0.05, 0.22, 'highpass', 3000, 5200, 0.6, 0.3, 0.08); break;
      case 'scream': { const f = 520 + Math.random() * 420, vw = Math.random() < 0.5 ? AH : EE; this.vowel(d, now, 0.55, f, f * (Math.random() < 0.5 ? 1.4 : 0.8), vw, 0.9, 0.04, 0.22, 6.5, 3, -10.5); this.noise(d, now, 0.5, 'bandpass', 1900, 2800, 1.5, 0.2, 0.03); break; }
      case 'horn': { const pr = HORNS[(Math.random() * HORNS.length) | 0], dur = 0.26 + Math.random() * 0.24, lp = c.createBiquadFilter(), env = c.createGain(); lp.type = 'lowpass'; lp.frequency.value = 2400; lp.connect(env);
        env.gain.setValueAtTime(0.0001, now); env.gain.linearRampToValueAtTime(0.28, now + 0.012); env.gain.setValueAtTime(0.28, now + dur - 0.05); env.gain.linearRampToValueAtTime(0.0001, now + dur); env.connect(d);
        for (const f of pr) for (let k = 0; k < 2; k++) { const o = c.createOscillator(); o.type = k ? 'sawtooth' : 'square'; o.frequency.value = f * (k ? 1.003 : 1); o.connect(lp); o.start(now); o.stop(now + dur + 0.03); } break; }
      case 'siren': { // two-tone "hi-lo" emergency horn: stepped pitch, square + saw through a low-pass, an octave-down body
        const lp = c.createBiquadFilter(), env = c.createGain(), seg = 0.44, F = [466, 622, 466, 622], T = seg * F.length; lp.type = 'lowpass'; lp.frequency.value = 1700; lp.Q.value = 0.7;
        env.gain.setValueAtTime(0.0001, now); env.gain.linearRampToValueAtTime(0.3, now + 0.06); env.gain.setValueAtTime(0.3, now + T - 0.12); env.gain.linearRampToValueAtTime(0.0001, now + T); lp.connect(env); env.connect(d);
        for (const [type, mul, gn] of [['square', 1, 0.5], ['sawtooth', 1.004, 0.35], ['triangle', 0.5, 0.6]]) { const o = c.createOscillator(), g = c.createGain(); o.type = type; g.gain.value = gn;
          F.forEach((f, k) => { const t = now + k * seg; if (k) o.frequency.setValueAtTime(F[k - 1] * mul, t - 0.02); o.frequency[k ? 'linearRampToValueAtTime' : 'setValueAtTime'](f * mul, t); });
          o.connect(g); g.connect(lp); o.start(now); o.stop(now + T + 0.05); }
        break; }
      case 'skid': this.noise(d, now, 0.5, 'bandpass', 2700, 1800, 4, 0.9, 0.05); this.tone(d, now, 0.5, 'sawtooth', 1150, 820, 0.13, 0.05); break;
      case 'crash': { // car wreck: body-panel crunch (resonant metal) + thump + a spray of glass
        this.nz(d, now, 0.03, { type: 'highpass', f0: 1800, g: 0.7, att: 0.0008 }); this.nz(d, now, 0.45, { f0: 3200, f1: 250, q: 0.8, g: 0.7, att: 0.002 }); this.ring(d, now, 0.5, rnd(260, 380), 0.3);
        this.os(this.subOf(v), now, 0.4, { f0: 120, f1: 42, tp: 0.15, g: 0.7, att: 0.002 }); this.nz(d, now + 0.06, 0.4, { buf: 'd', type: 'highpass', f0: 3800, q: 0.7, g: 1.3, att: 0.004 }); break; }
    }
  }
  sirenLoop(on, x, z) { // continuous emergency / patrol siren: slow wail, gain by distance
    if (!this.ctx) return; const c = this.ctx; let L = this.loops.siren;
    if (on && !L) {
      const g = c.createGain(), bp = c.createBiquadFilter(), o = c.createOscillator(), o2 = c.createOscillator(), lfo = c.createOscillator(), lg = c.createGain(); g.gain.value = 0; bp.type = 'bandpass'; bp.frequency.value = 950; bp.Q.value = 0.8;
      o.type = 'sawtooth'; o2.type = 'triangle'; o.frequency.value = o2.frequency.value = 800; lfo.type = 'triangle'; lfo.frequency.value = 0.42; lg.gain.value = 210; lfo.connect(lg); lg.connect(o.frequency); lg.connect(o2.frequency);
      o.connect(bp); o2.connect(bp); bp.connect(g); g.connect(this.sfxBus); o.start(); o2.start(); lfo.start(); L = this.loops.siren = { g, o, o2, lfo, nodes: [g, bp, o, o2, lfo, lg] };
      if (this.regLoop) { const LL = L; this.regLoop('loop:siren', [o, o2, lfo], g, { lease: 2, nodes: LL.nodes, onStop: () => { clearTimeout(LL.stopT); if (this.loops.siren === LL) delete this.loops.siren; } }); }
    }
    if (!L) return; if (this.touchLoop) this.touchLoop('loop:siren');
    if (on) { const v = 0.38 * this.att(x, z, 2).g; L.g.gain.setTargetAtTime(this.muted ? 0 : v, c.currentTime, 0.12); if (L.stopT) { clearTimeout(L.stopT); L.stopT = 0; } }
    else { L.g.gain.setTargetAtTime(0, c.currentTime, 0.12); if (!L.stopT) L.stopT = setTimeout(() => { try { L.o.stop(); L.o2.stop(); L.lfo.stop(); } catch (e) { /* stopped */ } for (const n of L.nodes) { try { n.disconnect(); } catch (e) { /* gone */ } } delete this.loops.siren; }, 700); }
  }

  // ---------- music (the score itself lives in music.js; this class owns the scheduler tick and the scene input) ----------
  startMusic(seed) {
    if (!this.ctx || this.musicOn) return; if (!this.trkFail && typeof fetch === 'function') { this.loadTrack('mus_small'); return; }   /* the recorded score replaces the synth score; the synth is only the fallback when the files cannot be loaded */
    this.musicOn = true; const c = this.ctx;
    const eng = new MusicEngine({ ctx: c, bus: this.musBus, verb: this.verb, noiseBuf: this.noiseBuf, brownBuf: this.brownBuf, subBus: this.subBus }, { seed: seed === undefined ? (Math.random() * 4294967296) >>> 0 : seed, lite: this.lite });
    eng.mute = this.muted; this.music = eng; eng.start(c.currentTime); eng.setScene(this._sc, c.currentTime);
    this.sched = setInterval(() => this.tick(), 90); this.tick();
  }
  stopMusic() {
    const s = this._sc; s.stage = s.form = s.tier = 0; s.danger = 0; this.heroR = 0; // the next game's score must not inherit this one's stage / danger (begin() re-seeds it from the new hero)
    this.stopScore(); if (!this.musicOn) return; this.musicOn = false; clearInterval(this.sched); const m = this.music; this.music = null;
    if (m && this.ctx) { m.stop(this.ctx.currentTime); setTimeout(() => m.dispose(), 1100); }
  }
  // setScene({ stage, form, tier, danger, mood }): called every frame by the game; the engine smooths it (stage slew + hysteresis, danger attack / release)
  setScene(o) {
    const s = this._sc; this._sceneDriven = true; s.stage = o.stage | 0; s.form = o.form | 0; s.tier = o.tier | 0; s.danger = +o.danger || 0; if (o.mood) s.mood = o.mood;
    if (this.music && this.ctx) this.music.setScene(s, this.ctx.currentTime);
  }
  // legacy 0..1 intensity (kept for old callers): only used until the first setScene
  setIntensity(v) {
    this.intensity = clamp(v, 0, 1); if (this._sceneDriven) return; const I = this.intensity, s = this._sc;
    s.stage = I < 0.1 ? 0 : I < 0.3 ? 1 : I < 0.55 ? 2 : 3; s.danger = I > 0.55 ? (I - 0.55) / 0.45 : 0; if (this.music && this.ctx) this.music.setScene(s, this.ctx.currentTime);
  }
  tick() {
    try {
      const m = this.music; if (!this.ctx || !this.musicOn || !m) return; m.mute = this.muted;
      m.pump(this.ctx.currentTime, typeof document !== 'undefined' && document.hidden ? 2 : 0.55); // a hidden tab throttles timers to ~1 Hz: schedule further ahead
    } catch (e) { if (this.stats.errors++ < 3) console.warn('audio.tick', e); }
  }
  debugState() {
    const m = this.music, st = m ? m.st : null;
    return { stage: st ? Math.round(st.s) : 0, stageF: st ? +st.s.toFixed(3) : 0, target: st ? st.target : 0, danger: m ? +m.dg.toFixed(3) : 0, tier: m ? m.tier : this._sc.tier, voices: this.voices + (m ? m.live : 0), sfxVoices: this.voices, musicVoices: m ? m.live : 0,
      ctxState: this.ctx ? this.ctx.state : 'none', musicOn: this.musicOn, muted: this.muted, bpm: m ? +m.bpm.toFixed(1) : 0, mode: m ? m.mode : '', ambience: !!(m && m.amb), mood: m ? m.mood : this._sc.mood, stats: m ? m.stats : null,
      big: +this.heroBig().toFixed(3), heroR: this.heroR, lite: this.lite, cap: this.cap, sfx: this.stats, budget: this.vStats() };
  }
}
Object.assign(GameAudio.prototype, BANK, LOOPS, SNDMIX, AMBIENCE, SCORE, CRUSH);   /* LOOPS (audioloops.js): every looping source registered, leased, stopped by sfxReset / the title screen */   // the later recordings and their events (sndbank.js)
