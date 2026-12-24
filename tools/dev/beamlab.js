// Renders the calls that tools/dev/beamsnd.js recorded (the ray held on houses) through this tree, or another one with H_ROOT: single sounds started per second, sharp onsets per second in the picture of the sound,
// sirens played, stolen voices, loudness. NAME=x writes tools/dev/out/beamsnd_<x>_<R>.wav and .png
const lab = require('./sndlab.js'), fs = require('fs'), { execFileSync } = require('child_process');
(async () => {
  const L = await lab.open(), nm = process.env.NAME;
  for (const R of (process.env.RS || '14,45').split(',')) {
    const D = JSON.parse(fs.readFileSync(`${__dirname}/out/beam_${R}.json`)); D.log = D.log.filter((q) => q[0] > 0.3 && !['roar', 'levelup', 'f:chapter', 'f:showdown', 'f:beat', 'f:woosh'].includes(q[1]));
    { const M = +(process.env.MULT || 1), l = D.log; D.log = []; for (let k = 0; k < M; k++) for (const q of l) { if (k && /beam|siren|scream|roar/.test(q[1])) continue; const o = q.slice(); o[0] = (q[0] + k * 0.137) % 7.9; if (k && o[1][0] !== 'f' && o[2] !== null) o[2] += k * 6; D.log.push(o); } }   /* MULT: that many houses at once */
    const r = await L.run(async ({ D, R, wav }) => {
      const S = ['scream', 'scream_m2', 'scream_w1', 'scream_w4', 'police', 'ambulance', 'atomic', 'stomp', 'gulp', 'bone1', 'bone2', 'bone3', 'grab', 'grab_growl', 'crumble', 'laser_init'], P = { x: D.P[0], z: D.P[1], R: D.P[2], palKey: 'deepmaw', isPlayer: true, id: 0, alive: true, breathOn: true }, st = { siren: 0, single: 0 };
      const ev = D.log.map(([t, n, x, z, v, r2, src]) => [t + 0.02, (A) => { if (n === '+beam') return A.beamSnd(P, true, P.x, P.z); if (n === '-beam') return A.beamSnd(P, false); if (n.startsWith('f:')) return A.feel(n.slice(2), x, z); A.play(n, x, z, v, r2 === null ? undefined : r2, src ? P : null); }]); for (let i = 1; i < 240; i++) ev.push([i / 30, (A) => { A.follow(); if (A.crushTick) A.crushTick(1 / 30); }]);
      const { buf, A } = await LAB.render({ dur: 8, R: P.R, smp: S, ev, pre: (A) => { A.last.sirenS = A.last.screamS = -9; const c = D.cam; A.setListener(c.x, c.z, c.yaw, c.R, c.h, c.L, c.hr); const sm = A.sample.bind(A); A.sample = (n, ...a) => { const h = sm(n, ...a); if (h && /police|ambulance/.test(n)) st.siren++; return h; }; const vb = A.vBegin.bind(A); A.vBegin = (n, ...a) => { const r = vb(n, ...a); if (r && n !== 'atomic') st.single++; return r; }; } });
      const x = buf.getChannelData(0), H = 240, F = Math.floor(x.length / H), e = []; let y = 0, p = 0; for (let f = 0; f < F; f++) { let s = 0; for (let i = 0; i < H; i++) { const v = x[f * H + i]; y = 0.85 * (y + v - p); p = v; s += y * y; } e.push(Math.sqrt(s / H)); } let on = 0, last = -9; for (let f = 6; f < F; f++) { const m = (e[f - 1] + e[f - 2] + e[f - 3] + e[f - 4] + e[f - 5]) / 5; if (f * H / LAB.SR > 3.8 && e[f] > 1.6 * m + 0.002 && f - last > 5) { on++; last = f; } }
      const m = LAB.measure(buf, 3.8, 8); return { singles_s: +(st.single / 8).toFixed(1), onsets_s: +(on / 4.2).toFixed(1), sirens: st.siren, stolen: A.stats.stolen, S: m.S, pk: m.pk, bands: m.bands.join('/'), wav: wav ? LAB.wav(buf) : null };
    }, { D, R, wav: !!nm });
    if (nm) { const f = L.save(`beamsnd_${nm}_${R}.wav`, r.wav); execFileSync('ffmpeg', ['-v', 'error', '-y', '-i', f, '-lavfi', `aformat=channel_layouts=mono,showspectrumpic=s=900x220:legend=0:scale=log:fscale=log:stop=16000,drawtext=text='${nm} R ${R}':x=6:y=6:fontcolor=white:fontsize=16`, '-frames:v', '1', f.replace('.wav', '.png')]); } delete r.wav; console.log(nm || '', 'R', R, JSON.stringify(r));
  }
  if (L.errs.length) console.log('ERRORS', L.errs.slice(0, 4)); await L.close();
})();
