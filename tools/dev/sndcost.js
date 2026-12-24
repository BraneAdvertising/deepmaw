// What the sound costs the audio thread: seconds of work for 10 s of sound (offline), quiet play and a brawl. H_ROOT=<other tree> measures another build. LITE=1: phones. Run it alone.
const lab = require('./sndlab.js');
(async () => {
  const L = await lab.open(), r = await L.run(async (lite) => {
    const out = {}, S = ['stomp', 'growl', 'growl2', 'dm_growl_l', 'crumble', 'gulp', 'grab', 'scream', 'bone1']; for (const n of [...S, 'mus_big']) await LAB.load(n);
    for (const [name, rate] of [['quiet', 0], ['brawl', 14]]) { const T = []; for (let k = 0; k < 5; k++) {
      const P = { R: 20, alive: true, x: 0, z: 0, game: { monsters: [] } }, ev = [], C = ['step', 'hit', 'chomp', 'tear', 'crumble', 'step', 'thud', 'debris', 'explode', 'roar', 'collapse', 'glass', 'down', 'metal'];
      for (let i = 0; i < 199; i++) ev.push([0.02 + i * 0.05, (A) => { A._sc.danger = rate ? 0.8 : 0; try { A.score(P, 0, false); if (A.airSet2 && i % 5 === 0) { Object.assign(A.air, { town: 1, street: 1, shore: 0.5, high: 0.5, bird: 9, gull: 9, cric: 9 }); A.airSet2(A.air); } } catch (e) { console.error(e.stack); } if (rate && i % 20 < rate) { const q = C[(i * 7) % C.length]; A.play(q, (i % 5 - 2) * 40, (i % 3) * 30, 1, 20, { palKey: 'deepmaw', R: 20, id: i % 3, isAI: true }); } }]);
      const t = performance.now(), { buf } = await LAB.render({ dur: 10, R: 20, lite, smp: S, trk: ['mus_big'], pre: (A) => { A.loadTrack = () => {}; }, ev }); T.push((performance.now() - t) / 1000); } T.sort((a, b) => a - b); out[name] = { fastest: +T[0].toFixed(2), median: +T[2].toFixed(2) }; } return out;
  }, !!process.env.LITE); console.log(process.env.H_ROOT || 'this tree', process.env.LITE ? 'lite' : '', JSON.stringify(r)); if (L.errs.length) console.log(L.errs.slice(0, 3)); await L.close();
})();
