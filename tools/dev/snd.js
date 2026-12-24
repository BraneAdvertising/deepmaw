// Every sound cue at several monster sizes, rendered offline: loudness, peak, spectrum, length. node tools/dev/snd.js [cue,cue...]   (HERO=deepmaw|gormaul|skritch|ferrox)
const lab = require('./sndlab.js');
(async () => {
  const L = await lab.open(), only = process.argv[2] ? process.argv[2].split(',') : null, hero = process.env.HERO || 'deepmaw';
  const cues = only || 'step,wade,splash,roar,hurt,hit,down,bite,chomp,tear,crunch,bones,gulp,swallow,grab,whirl,dash,jump,thud,quake,crumble,collapse,topple,glass,shatter,metal,explode,boom,shell,missile,fire,scream,siren,horn,crash,skid,carAlarm,boatHorn,ui,tier,unlock,levelup,thunder,jetpass,sonic'.split(',');
  const rows = await L.run(async ({ cues, hero }) => {
    const SM = ['scream', 'scream_m2', 'scream_m3', 'scream_w1', 'scream_w2', 'scream_w3', 'scream_w4', 'police', 'ambulance', 'growl', 'atomic', 'stomp', 'gulp', 'bone1', 'bone2', 'bone3', 'grab', 'grab_growl', 'crumble', 'car_alarm', 'boat_big', 'boat_small', 'grow', 'level_up'].concat({ deepmaw: ['dm_growl_l'], gormaul: ['ape_roar_m1', 'ape_roar_m2', 'ape_roar_l1', 'ape_roar_l2'], skritch: ['rat_roar_s', 'rat_roar'], ferrox: ['bot_step_m', 'bot_step_l', 'bot_hurt'] }[hero]);
    const out = {}, S = [[0.3, 0], [2, 0], [8, 0], [40, 0], [5, 3]];
    const jobs = []; for (const q of cues) { out[q] = []; for (const [i, [R, tier]] of S.entries()) jobs.push([q, i, R, tier]); } for (const n of SM) await LAB.load(n);
    const work = async () => { for (let j; (j = jobs.shift());) { const [q, i, R, tier] = j; const { buf } = await LAB.render({ dur: 5, R, tier, smp: SM, ev: [[0.05, (A) => A.play(q, 0, 0, 1, R, { palKey: hero, R, isPlayer: true, x: 0, z: 0 })]] }); out[q][i] = LAB.measure(buf); } }; await Promise.all([work(), work(), work(), work()]);
    return out;
  }, { cues, hero });
  console.log(hero, '| columns: R 0.3, 2, 8, 40, stage 3 R 5 | each: M (LUFS, loudest 400 ms) / peak / centre Hz / s to -20 dB');
  for (const q in rows) console.log(q.padEnd(10), rows[q].map((m) => `${String(m.M).padStart(6)} ${m.pk.toFixed(2)} ${String(m.cen).padStart(4)} ${m.t20.toFixed(1)}`).join(' | '));
  if (L.errs.length) console.log('ERRORS', L.errs.slice(0, 6)); await L.close();
})();
