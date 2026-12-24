// Brings every take of the monsters' voices (VOICE in js/sndmix.js) to one level: each is rendered through the whole engine at a size it is used at and its gain is set so that the cue meets tools/dev/sndgoal.js.
//   node tools/dev/takefit.js [species,...]     prints the change per take (a take that needs more than 9 dB up is too thin: pick another) and writes the gains. Then: FIT=1 node tools/dev/snd.js roar,hurt,mutter
const fs = require('fs'), path = require('path'), lab = require('./sndlab.js'), GOAL = require('./sndgoal.js');
(async () => {
  const L = await lab.open(), want = process.argv[2] ? process.argv[2].split(',') : ['deepmaw', 'gormaul', 'skritch', 'ferrox'];
  const out = await L.run(async ({ want, GOAL }) => {
    const X = await import('/js/sndmix.js'), V = X.VOICE, jobs = [], res = []; for (const sp of want) for (const k of ['roar', 'hurt', 'mutter']) V[sp][k].forEach((q, i) => jobs.push([sp, k, i, q])); for (const n of new Set(jobs.map((j) => j[3][0]))) await LAB.load(n);
    const T0 = X.SNDMIX.takeOf, work = async () => { for (let j; (j = jobs.shift());) { const [sp, k, i, q] = j, R = q[5] ? 20 : q[4] ? 1 : 8, gi = q[5] ? 2.5 : q[4] ? 0.6 : 2, g = GOAL[k][Math.floor(gi)] * (1 - gi % 1) + GOAL[k][Math.ceil(gi)] * (gi % 1), old = q[3]; let m;
      for (let n = 0; n < 2; n++) { const { buf } = await LAB.render({ dur: k === 'hurt' ? 1.4 : 3, R, smp: [q[0]], pre: (A) => { A.takeOf = (key) => (/body/.test(key) ? null : q); }, ev: [[0.05, (A) => A.play(k, 0, 0, 1, R, { palKey: sp, R, x: 0, z: 0, id: 1 })]] }); m = LAB.measure(buf); q[3] = Math.round(10 * Math.max(-30, Math.min(20, q[3] + 1.1 * (g - m.M)))) / 10; }
      res.push([sp, k, i, old, q[3], m.M, m.bands.join(' '), q.slice(0, 3).join(' ')]); } }; await Promise.all([work(), work(), work(), work()]); return { res, V: want.map((sp) => [sp, V[sp]]) };
  }, { want, GOAL });
  for (const r of out.res) console.log(r[0], r[1], r[7].padEnd(24), `${r[3]} -> ${r[4]}`, `M ${r[5]} [${r[6]}]`, r[4] - r[3] > 9 ? 'THIN' : '');
  const f = path.join(__dirname, '../../js/sndmix.js'); let s = fs.readFileSync(f, 'utf8'); for (const [sp, V] of out.V) { const a = s.indexOf(`  ${sp}: { rate`), b = s.indexOf('\n  },', a) < 0 ? s.length : s.indexOf('] },', a) + 4; let p = s.slice(a, b); for (const k of ['roar', 'hurt', 'mutter']) p = p.replace(new RegExp(`${k}: \\[\\[[\\s\\S]*?\\]\\]`), `${k}: [${V[k].map((q) => `[${q.map((x) => (typeof x === 'string' ? `'${x}'` : x)).join(', ')}]`).join(', ')}]`); s = s.slice(0, a) + p + s.slice(b); }
  fs.writeFileSync(f, s); if (L.errs.length) console.log(L.errs.slice(0, 3)); await L.close();
})();
