// Every sound cue at five sizes of the monster, rendered offline and measured at the speakers.
//   node tools/dev/snd.js [cue,cue...]        table: M (LUFS, loudest 400 ms) / peak / centre Hz / s to -20 dB      HERO=deepmaw|gormaul|skritch|ferrox
//   FIT=1 node tools/dev/snd.js [cue,...]     brings the cues to tools/dev/sndgoal.js (2 rounds, never more than 10 dB up: beyond that the cue itself is too thin and only saturates; then mean of 3 takes; two of these may run at once) and writes the result into TRIM in js/sndmix.js. About a second a cue.
const fs = require('fs'), path = require('path'), lab = require('./sndlab.js'), GOAL = require('./sndgoal.js');
const measure = (L, cues, hero, takes, trim) => L.run(async ({ cues, hero, takes, trim }) => {
  const SM = ['scream', 'scream_m2', 'scream_m3', 'scream_w1', 'scream_w2', 'scream_w3', 'scream_w4', 'police', 'ambulance', 'growl', 'growl2', 'atomic', 'stomp', 'gulp', 'bone1', 'bone2', 'bone3', 'grab', 'grab_growl', 'crumble', 'car_alarm', 'boat_big', 'boat_small', 'grow', 'level_up'].concat({ deepmaw: ['dm_growl_l'], gormaul: ['ape_growl_s', 'ape_growl_m', 'ape_growl_l', 'ape_roar_m1', 'ape_roar_m2', 'ape_roar_l1'], skritch: ['rat_roar_s', 'rat_roar'], ferrox: ['bot_idle', 'bot_ready', 'bot_step_m', 'bot_step_l', 'bot_hurt', 'bot_charge'] }[hero]);
  const mix = await import('/js/sndmix.js'); for (const q in trim) mix.TRIM[q] = trim[q];
  const out = {}, S = [[0.3, 0], [2, 0], [8, 0], [40, 0], [5, 3]], jobs = []; for (const n of SM) await LAB.load(n); for (const q of cues) { out[q] = []; for (const [i, [R, tier]] of S.entries()) jobs.push([q, i, R, tier]); }
  const work = async () => { for (let j; (j = jobs.shift());) { const [q, i, R, tier] = j; let all = []; for (let k = 0; k < takes; k++) { const { buf } = await LAB.render({ dur: /roar|mutt|down|coll|quake|swal|thun|jet|grab|unl|tier|lev|sir|boat|scr|car/.test(q) ? 3.2 : 1.4, R, tier, smp: SM, pre: (A) => { A.last.screamS = A.last.sirenS = -9; }, ev: [[0.05, (A) => { const m = Math.random; if (q === 'bones') Math.random = () => 0.3; A.play(q, 0, 0, 1, R, { palKey: hero, R, isPlayer: true, x: 0, z: 0 }); Math.random = m; }]] }); all.push(LAB.measure(buf)); }
    const m = all[0]; m.M = Math.round(10 * all.reduce((a, o) => a + o.M, 0) / takes) / 10; m.pk = Math.max(...all.map((o) => o.pk)); out[q][i] = m; } }; await Promise.all([work(), work(), work(), work()]); return out;
}, { cues, hero, takes, trim });
exports.measure = measure;
if (require.main === module) (async () => {
  const L = await lab.open(), hero = process.env.HERO || 'deepmaw', cues = process.argv[2] ? process.argv[2].split(',') : Object.keys(GOAL); let trim = {}, rows;
  if (process.env.FIT) {
    const f = path.join(__dirname, '../../js/sndmix.js'), read = async () => L.run(async () => JSON.parse(JSON.stringify((await import('/js/sndmix.js')).TRIM))), old = await read(); for (const q of cues) trim[q] = old[q] || [0, 0, 0, 0, 0];
    for (let n = 0; n < 2; n++) { rows = await measure(L, cues, hero, n ? 3 : 1, trim); for (const q of cues) trim[q] = trim[q].map((v, i) => Math.max(-30, Math.min(10, Math.round(10 * (v + (rows[q][i].M < -90 ? 0 : 1.15 * (GOAL[q][i] - rows[q][i].M)))) / 10))); }
    const s = fs.readFileSync(f, 'utf8'), now = {}; for (const m of s.match(/export const TRIM = \{\n([\s\S]*?)\n?\};/)[1].matchAll(/(\w+): (\[[^\]]*\])/g)) now[m[1]] = JSON.parse(m[2]); const all = { ...now, ...trim }, body = Object.keys(all).map((q) => `  ${q}: [${all[q].join(', ')}],`).join('\n'); fs.writeFileSync(f, s.replace(/export const TRIM = \{\n[\s\S]*?\n?\};/, `export const TRIM = {\n${body}\n};`));
  }
  rows = await measure(L, cues, hero, 1, trim); console.log(hero, '| R 0.3, 2, 8, 40, stage 3 R 5 | each: M / peak / centre Hz / s to -20 dB');
  for (const q in rows) console.log(q.padEnd(10), rows[q].map((m, i) => `${String(m.M).padStart(6)}${GOAL[q] && Math.abs(m.M - GOAL[q][i]) > 2 ? '!' : ' '} ${m.pk.toFixed(2)} ${String(m.cen).padStart(4)} ${m.t20.toFixed(1)}${process.env.BANDS ? ' [' + m.bands.join(' ') + ']' : ''}`).join(' | '));
  if (L.errs.length) console.log('ERRORS', L.errs.slice(0, 6)); await L.close();
})();
