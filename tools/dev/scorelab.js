// The score by numbers (offline): the seams of every track, and level / spectrum of calm, hunt, fight, boss. node tools/dev/scorelab.js   WAV=1 writes them with spectrograms to tools/dev/out/
const lab = require('./sndlab.js'), { execFileSync } = require('child_process');
/** plays the score for dur s of audio with the hero's feelings given by f(t) -> { danger, hit, boss }; from: the first round starts that many seconds into the file */
exports.play = (L, o) => L.run(async (o) => {
  const F = new Function('t', 'return ' + o.f), n = Math.floor(o.dur * 20), P = { R: o.R || 1, alive: true, x: 0, z: 0, game: { monsters: [] } }, heat = [];
  const r = await LAB.render({ dur: o.dur, R: P.R, tier: o.tier || 0, trk: o.trk, lite: o.lite, pre: (A) => { A.loadTrack = () => {}; if (o.from) { const f = A.trkSrc; let first = true; A.trkSrc = function (l, b, q, at, from, x) { f.call(this, l, b, q, at, first ? o.from : from, x); first = false; }; } },
    ev: Array.from({ length: n - 1 }, (_, i) => [0.02 + i * 0.05, (A) => { const t = i * 0.05, k = F(t); if (o.gap && t > o.gap[0] && t < o.gap[1]) return; A._sc.danger = k.danger || 0; if (k.hit && i % 16 === 0) A.fightH = Math.min(1.25, (A.fightH || 0) + k.hit); P.game.monsters = k.boss ? [{ alive: true, R: 9 * P.R, x: 9, z: 9 }] : []; if (k.R) P.R = k.R; A.score(P, o.tier || 0, !!o.tense); if (i % 20 === 0) heat.push(Math.round(100 * A.heat) / 100); }]) });
  const S = []; for (let t = 0; t + 1 <= o.dur; t++) S.push(LAB.measure(r.buf, t, t + 1).S); const cut = (o.cuts || []).map(([a, b]) => LAB.measure(r.buf, a, b)); return { S, heat, cut, all: LAB.measure(r.buf), wav: o.wav ? LAB.wav(r.buf) : null, notes: r.A.layCount || 0 };
}, o);
if (require.main === module) (async () => {
  const L = await lab.open(), wav = !!process.env.WAV, F = [];
  const T = { mus_small: 169.909, mus_big: 66.052, mus_survival: 80.123, mus_space: 197.75 };
  const jobs = Object.keys(T).map((n) => [n + ' seam', { dur: 14, R: n === 'mus_small' ? 1 : 9, tier: n === 'mus_space' ? 4 : 0, tense: n === 'mus_survival', trk: ['mus_small', n], from: T[n] - 7, f: '({})', wav }]);
  const STORY = 't < 10 ? {} : t < 22 ? { danger: 0.7 } : t < 36 ? { danger: 0.8, hit: 0.2 } : { danger: 0.8, hit: 0.2, boss: 1 }', cuts = [[2, 10], [15, 22], [27, 36], [41, 50]];
  for (const [n, o] of [['small', { R: 1 }], ['big', { R: 9 }], ['space', { R: 9, tier: 4 }]]) jobs.push([n + ' calm hunt fight boss', { dur: 50, ...o, trk: ['mus_small', 'mus_big', 'mus_space'].filter((q) => q === 'mus_' + n), f: STORY, cuts, wav }]);
  await Promise.all(jobs.map(async ([k, o]) => { const r = await exports.play(L, o); console.log(k.padEnd(28), r.cut.length ? r.cut.map((m) => `${m.S} (${m.cen} Hz)`).join(' | ') + ' heat ' + r.heat.filter((_, i) => i % 5 === 4).join(' ') : 'level per s ' + r.S.join(' '), 'peak', r.all.pk, 'notes', r.notes); if (r.wav) F.push([k, L.save(`score_${k.replace(/ /g, '_')}.wav`, r.wav)]); }));
  if (F.length) { const a = ['-v', 'error', '-y']; for (const [, f] of F) a.push('-i', f); a.push('-filter_complex', F.map(([k], i) => `[${i}]showspectrumpic=s=900x140:legend=0:scale=log:fscale=log:stop=16000,drawtext=text='${k}':x=6:y=6:fontcolor=white:fontsize=14[p${i}]`).join(';') + ';' + F.map((_, i) => `[p${i}]`).join('') + `vstack=inputs=${F.length}`, '-frames:v', '1', __dirname + '/out/score.png'); execFileSync('ffmpeg', a); }
  if (L.errs.length) console.log('ERRORS', L.errs.slice(0, 5)); await L.close();
})();
