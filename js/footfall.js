// FOOTFALL: the footstep of a monster (Monster.footsteps -> game.sfx('step') -> audio.play -> stepSnd). One sound per foot plant of the gait.
// It grows with the whole size ladder through the audio's bigness B (0..1: tier 0 runs R 0.1 .. 120 up to 0.75, every later tier climbs on to 1;
// audio.js bigOf), never through the local radius R alone (the later tiers re-base R to ~1.4, which used to pitch a continent's footfall UP):
//   * the recorded stomp (FERROX: its metal step) is played slower (lower and longer) and darker (a low-pass that closes) as B grows;
//   * under it a sub-bass thump that drops in pitch and lengthens, and from about 30 m a rolling ground rumble, longer and deeper with every tier.
// One-shot nodes only (every source is stopped within 3 s: tools/test/audio_leak.js); no loop is started here.
const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
const fq = (hi, lo, k) => hi * Math.pow(lo / hi, clamp(k, 0, 1));
const du = (a, b, k) => a + (b - a) * clamp(k, 0, 1);
const smooth = (x) => { x = clamp(x, 0, 1); return x * x * (3 - 2 * x); };

/** bigness -> the recorded layer's playback rate and low-pass, the sub layer's pitch / length / level (exported for tests) */
export function stepShape(B) {
  const k = smooth((B - 0.3) / 0.7);   /* 0 at ~R 2.5 in the city, 1 at the top of the ladder */
  return {
    rate: fq(1.1, 0.36, (B - 0.3) / 0.55), lp: fq(9000, 520, (B - 0.25) / 0.75),   /* slower = lower and longer */
    sub: k > 0 ? { f0: fq(92, 30, k), f1: fq(52, 17, k), dur: du(0.3, 1.7, k), g: 0.15 + 0.95 * k } : null,
    rumble: B > 0.5 ? { dur: du(0.6, 2.4, (B - 0.5) / 0.5), g: 0.25 + 0.75 * smooth((B - 0.5) / 0.5), f0: fq(320, 110, (B - 0.5) / 0.5) } : null,
  };
}

/** audio.play('step', ...): true when handled (the recorded set is loaded); false lets the synth step (audio._step) play as before */
export function stepSnd(au, x, z, vol, R, src) {
  const c = au.ctx, S = au.smp; if (!c || !S || au.muted) return false;
  const fer = src && src.palKey === 'ferrox', B = au.big(R), n = fer ? (B > 0.5 ? 'bot_step_l' : 'bot_step_m') : 'stomp', b = S[n]; if (!b) return false;
  if (au._sc && au._sc.tier > 0) vol = Math.max(vol, 0.8);   /* the later tiers re-base R to ~1.4: a continent's footfall is never faint */
  const sh = stepShape(B), t = c.currentTime;
  // recorded layer: pitched down and darkened with size (FERROX's servo step a little less: it stays metal)
  let v = (fer ? 0.85 : 0.9) * vol; if (x != null) v /= 1 + Math.pow(Math.hypot(x - au.cam.x, z - au.cam.z) / (40 + 8 * au.cam.R), 1.6);
  if (v >= 0.012) {
    const s = c.createBufferSource(), f = c.createBiquadFilter(), g = c.createGain(), rate = (fer ? Math.max(0.6, sh.rate * 1.08) : sh.rate) * (0.96 + 0.08 * Math.random()), len = Math.min(2.8, b.duration / rate);
    s.buffer = b; s.playbackRate.value = rate; f.type = 'lowpass'; f.frequency.value = fer ? Math.max(1400, sh.lp * 1.6) : sh.lp; f.Q.value = 0.6;
    g.gain.setValueAtTime(0.0001, t); g.gain.linearRampToValueAtTime(v * (1 + 0.35 * clamp((B - 0.4) / 0.6, 0, 1)), t + 0.02); g.gain.setValueAtTime(v, t + len * 0.6); g.gain.linearRampToValueAtTime(0.0001, t + len);
    s.connect(f); f.connect(g); g.connect(au.sfxBus); s.start(t); s.stop(t + len + 0.05); s.onended = () => { try { g.disconnect(); f.disconnect(); } catch (e) { /* gone */ } };
  }
  // sub-bass thump and ground rumble (synth, spatial, through the sub bus): what makes a big step feel heavy
  if (!sh.sub || au.voices >= au.cap) return true;
  const vc = au.voice(x, z, Math.min(1.2, vol), 1.6, B > 0.6 ? 2 : 1, B); if (!vc) return true;
  const life = sh.sub.dur + (sh.rumble ? sh.rumble.dur * 0.5 : 0); au.voices++; setTimeout(() => { au.voices--; }, life * 1000);
  au.os(au.subOf(vc), t + 0.004, sh.sub.dur, { f0: sh.sub.f0, f1: sh.sub.f1, tp: sh.sub.dur * 0.5, g: sh.sub.g, att: 0.006 });
  au.os(vc.m, t + 0.004, sh.sub.dur * 0.4, { type: 'triangle', f0: sh.sub.f0 * 2, f1: sh.sub.f1 * 1.6, tp: sh.sub.dur * 0.2, g: 0.25 * sh.sub.g, att: 0.004 });   /* the octave a phone speaker can play */
  if (sh.rumble) { const r = sh.rumble; au.nz(vc.m, t + 0.05, r.dur, { buf: 'b', f0: r.f0, f1: 38, q: 0.5, g: r.g, att: r.dur * 0.18 }); if (B > 0.75) au.os(au.subOf(vc), t + 0.08, r.dur * 0.9, { f0: fq(34, 19, (B - 0.75) / 0.25), f1: 16, g: 0.5 * r.g, att: r.dur * 0.2 }); }
  return true;
}
