// The air around: loudness and spectrum of the beds and of the rooms in staged places (offline). node tools/dev/air.js   WAV=1 writes wav files and a spectrogram sheet (ffmpeg) to tools/dev/out/
const lab = require('./sndlab.js'), { execFileSync } = require('child_process');
const PL = { town_day: { town: 1, street: 1, park: 0.3 }, park_day: { park: 1, town: 0.2 }, beach_day: { shore: 1, park: 0.6 }, night: { night: true, park: 1, town: 0.3 }, high_R70: { high: 1, town: 0.3 }, under: { under: true }, isles: { tier: 1, shore: 0.7, high: 0.7 }, space: { tier: 4 } };
(async () => {
  const L = await lab.open(), out = await L.run(async ({ PL, wav }) => {
    const r = {}; for (const k in PL) {
      const go = async (roar) => (await LAB.render({ dur: 14, R: roar || 1, smp: ['growl', 'dm_growl_l', 'growl2'], tier: PL[k].tier || 0, ev: Array.from({ length: 55 }, (_, i) => [0.02 + i * 0.25, (A) => { Object.assign(A.air, PL[k]); for (const q of ['bird', 'gull', 'cric', 'creak']) A.air[q] -= 0.25; A.airSet2(A.air, i ? !!PL[k].under : false); if (roar && i === 20) A.play('roar', 0, 0, 1, roar, { palKey: 'deepmaw', R: roar }); }]) })).buf;
      const b = await go(0), b2 = await go(8); r[k] = { bed: LAB.measure(b, 4, 14), roar: LAB.measure(b2, 5, 8.5), tail: LAB.measure(b2, 9, 11).S, wav: wav ? LAB.wav(b2) : null }; } return r; }, { PL, wav: !!process.env.WAV });
  const F = []; for (const k in out) { const o = out[k]; console.log(k.padEnd(10), 'bed', o.bed.S, 'max', o.bed.M, 'centre', o.bed.cen, 'bands <60 <250 <2k <8k >', o.bed.bands.join(' '), '| roar R 8', o.roar.M, 'centre', o.roar.cen, 'afterwards', o.tail); if (o.wav) F.push([k, L.save(`air_${k}.wav`, o.wav)]); }
  if (F.length) { const a = ['-v', 'error', '-y']; for (const [, f] of F) a.push('-i', f); a.push('-filter_complex', F.map(([k], i) => `[${i}]showspectrumpic=s=640x140:legend=0:scale=log:fscale=log:stop=16000:mode=combined,drawtext=text='${k}':x=6:y=6:fontcolor=white:fontsize=14[p${i}]`).join(';') + ';' + F.map((_, i) => `[p${i}]`).join('') + `vstack=inputs=${F.length}`, '-frames:v', '1', __dirname + '/out/air.png'); execFileSync('ffmpeg', a); console.log('sheet tools/dev/out/air.png'); }
  if (L.errs.length) console.log('ERRORS', L.errs.slice(0, 5)); await L.close();
})();
