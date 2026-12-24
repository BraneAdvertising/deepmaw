// FOOTFALL: the footstep of a monster (Monster.footsteps -> game.sfx('step') -> audio.play -> stepSnd). One sound per foot plant of the gait.
// It grows with the whole size ladder through the audio's bigness B (0..1: tier 0 runs R 0.1 .. 120 up to 0.75, every later tier climbs on to 1;
// audio.js bigOf), never through the local radius R alone (the later tiers re-base R to ~1.4, which used to pitch a continent's footfall UP):
//   * the recorded stomp (FERROX: its metal step) is played slower (lower and longer) and darker (a low-pass that closes) as B grows;
//   * under it a sub-bass thump that drops in pitch and lengthens, and from about 30 m a rolling ground rumble, longer and deeper with every tier.
// VOICE BUDGET (audio.js): a footstep is a voice like any other (priority 2.5, the hero's own 5, x its level at the listener), so when the mix is full the steps of far
// monsters are the first to go; at most stepSubCap footsteps carry a sub thump at once (the nearest / loudest).
// The ground rumble is ONE shared loop (stepBed): every footfall pushes its level up and it settles between steps. It used to be a separate brown-noise burst per step
// (0.6-2.4 s) plus, at the top of the ladder, a separate 16-19 Hz tone: four titans walking stacked a dozen sub layers in and out of phase, which ate the headroom
// and the audio thread. The bed is a leased loop (audioloops.js): it stops 2.5 s after the last step.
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
  vol = Number.isFinite(vol) ? vol : 1; if (au._sc && au._sc.tier > 0) vol = Math.max(vol, 0.8);   /* the later tiers re-base R to ~1.4: a continent's footfall is never faint */
  const sh = stepShape(B), A = au.att ? au.att(x, z, 2.4) : { g: 1, fc: 20000, pan: 0, dl: 0 }, near = A.g, fc = A.fc, pan = A.pan, dl = A.dl, uS = A.u, t = c.currentTime + dl;   /* DISTANCE (audio.js att): level, low-pass, pan and arrival delay of a step at the listener */
  const v = (fer ? 1.35 : 0.9) * vol * near * (au._trim || 1), gSub = sh.sub && au.dGain ? au.dGain(x, z, Math.min(1.2, vol), 1.6) : 0, lvl = Math.max(v, gSub); const cut = 0.01 * Math.min(1, au._trim || 1); if (!(lvl >= cut)) return true;
  if (sh.rumble) { const Ab = au.att ? au.att(x, z, 1.6) : null; stepBed(au, B, sh.rumble, Math.min(1.2, vol) * (au._trim || 1) * (Ab ? Ab.gs : 1), Ab ? Ab.u : 0); }   /* before the voice opens: the bed is nobody's voice */
  const r = au.vBegin ? au.vBegin('step', src && src.isPlayer ? 5 : 2.5, lvl, sh.sub ? sh.sub.dur : 0.6) : null; if (au.vBegin && !r) return true;   /* no room: a far step is the first to go */
  if (r) r.step = true; const bus = au.stepIn || au.sfxBus;
  try {
    // recorded layer: pitched down and darkened with size (FERROX's servo step a little less: it stays metal)
    if (v >= 1.2 * cut) {
      const s = c.createBufferSource(), f = c.createBiquadFilter(), g = c.createGain(), rate = (fer ? Math.max(0.6, sh.rate * 1.08) : sh.rate) * (0.93 + 0.14 * Math.random()), o0 = fer ? (B > 0.5 ? 0.58 : 0.44) : 0 /* the machine's recording swells for half a second before the foot comes down: it lands with the foot now */, len = Math.min(2.8, (b.duration - o0) / rate);
      s.buffer = b; s.playbackRate.value = rate; f.type = 'lowpass'; f.frequency.value = Math.min(fc, fer ? Math.max(1400, sh.lp * 1.6) : sh.lp) * (0.8 + 0.4 * Math.random());   /* no two steps alike */ f.Q.value = 0.6;
      g.gain.setValueAtTime(0.0001, t); g.gain.linearRampToValueAtTime(v * (1 + 0.35 * clamp((B - 0.4) / 0.6, 0, 1)), t + 0.02); g.gain.setValueAtTime(v, t + len * 0.6); g.gain.linearRampToValueAtTime(0.0001, t + len);
      const N = [f, g], out = au.dChain ? au.dChain(g, 20000, pan, N) : g; s.connect(f); f.connect(g); if (au.route) au.route(out, uS, bus, N); else out.connect(bus); s.start(t, o0);   /* FAR PATH (audio.js route) */ s.stop(t + len + 0.05); if (r) { r.nodes = N; r.fade.push(g.gain); } else s.onended = () => { for (const n of N) { try { n.disconnect(); } catch (e) { /* gone */ } } };
    }
    // sub-bass thump (synth, spatial, through the sub bus): what makes a big step feel heavy
    if (!sh.sub) return true;
    const vc = au.vchain ? au.vchain(x, z, Math.min(1.2, vol), 1.6, B > 0.6 ? 2 : 1, B, bus) : au.voice(x, z, Math.min(1.2, vol), 1.6, B > 0.6 ? 2 : 1, B); if (!vc) return true;
    if (r) { vc.rec = r; r.nodes = (r.nodes || []).concat(vc.nodes || []); r.fade.push(vc.m.gain); }
    au.os(au.subOf(vc), t + 0.004, sh.sub.dur, { f0: sh.sub.f0, f1: sh.sub.f1, tp: sh.sub.dur * 0.5, g: sh.sub.g, att: 0.006 });   /* refused by the sub cap: builds nothing */
    au.os(vc.m, t + 0.004, sh.sub.dur * 0.4, { type: 'triangle', f0: sh.sub.f0 * 2, f1: sh.sub.f1 * 1.6, tp: sh.sub.dur * 0.2, g: 0.25 * sh.sub.g, att: 0.004 });   /* the octave a phone speaker can play */
    return true;
  } finally { if (r) au.vClose(r); }
}

/** the shared ground rumble: brown noise through a low-pass (and, from B 0.75, a deep sine on the sub bus), its level the loudest recent footfall, decaying (never the sum of them) */
export function stepBed(au, B, rm, lvl, u = 0) {
  const c = au.ctx; if (!c || !au.brownBuf || !(lvl > 0.005)) return; const t = c.currentTime; let L = au.bedL;
  if (!L) {
    const s = c.createBufferSource(), f = c.createBiquadFilter(), g = c.createGain(), o = c.createOscillator(), og = c.createGain(); s.buffer = au.brownBuf; s.loop = true; f.type = 'lowpass'; f.Q.value = 0.5; f.frequency.value = rm.f0; g.gain.value = 0; og.gain.value = 0; o.frequency.value = 30;
    const W = [];   /* FAR PATH (audio.js route): both paths, the share set by the footfall that drives the bed */
    s.connect(f); f.connect(g); if (au.route) { au.route(g, u, au.stepIn || au.sfxBus, W, true); W.ga = W.fa; W.gb = W.fb; au.route(og, u, au.subBus, W, true); } else { g.connect(au.stepIn || au.sfxBus); og.connect(au.subBus); } s.start(t, Math.random() * 2); o.start(t);
    L = au.bedL = { s, f, g, o, og, W, e: 0, te: t, tau: 1 };
    if (au.regLoop) au.regLoop('stepbed', [s, o], g, { lease: 2.5, nodes: [f, g, og, ...W], onStop: () => { if (au.bedL === L) au.bedL = null; } });
  }
  if (au.touchLoop) au.touchLoop('stepbed');
  const att = rm.dur * 0.15, tau = rm.dur * 0.1,   /* about the energy of the old per-step burst (linear rise over 18 %, then -80 dB by its end) */ e0 = L.e * Math.exp(-Math.max(0, t - L.te) / L.tau), e = Math.min(1.2, Math.max(e0, lvl * rm.g)), lo = B > 0.75 ? 0.5 * smooth((B - 0.75) / 0.1) : 0;
  L.e = e; L.te = t + att; L.tau = tau;
  if (lvl * rm.g >= e0 && L.W && L.W.ga && L.W.fa && au.fwt) { const w = au.fwt(u); for (const [a, b] of [[L.W.ga, L.W.gb], [L.W.fa, L.W.fb]]) { a.gain.setTargetAtTime(1 - w, t, 0.02); b.gain.setTargetAtTime(w, t, 0.02); } }   /* this footfall drives the bed: its share of the far path */
  const env = (p, v) => { if (p.cancelAndHoldAtTime) p.cancelAndHoldAtTime(t); else { p.cancelScheduledValues(t); p.setValueAtTime(p.value, t); } p.setTargetAtTime(v, t + 0.03, att / 3); p.setTargetAtTime(0, t + 0.03 + att, tau); };
  env(L.g.gain, e); env(L.og.gain, e * lo);
  L.f.frequency.setTargetAtTime(Math.max(60, rm.f0 * 0.7), t, 0.2); L.o.frequency.setTargetAtTime(fq(36, 25, (B - 0.75) / 0.25), t, 0.3);
}
