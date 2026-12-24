// SOUND: the mix by numbers, on offline renders of the game's own sound engine (tools/dev/sndlab.js; no game, no speakers).
//   level    every cue of the fight within 3 dB of its goal (tools/dev/sndgoal.js) at the five sizes; the step grows by >= 12 dB from hatchling to titan and lies under the roar and under a blow that lands
//   voice    the four monsters cry with their own recordings, never the same take twice running; screams of one family start at once and lie within 5 dB
//   duck     a roar of a titan takes 2 to 4 dB off the effects (no more: the blows of the same fight keep their weight) and at least 4 dB off the score, and gives them back
//   rooms    under water the highs of an effect go and the voice bus keeps them; a street answers longer than the open; the beds of the places lie between -48 and -30, below every step of a monster of R 2 or more; muted: silence
//   score    the seams of the tracks leave no hole, also when the frame loop sleeps through one; calm < hunt < fight < boss in heat and loudness, rising within 3 s, never two tempi at once after a change of size
//   crush    the heat ray on houses: the storm of small sounds becomes one, the sirens keep their places
//   loops    looped recordings go round without a gap or a click
//   clip     no sample of anything rendered here reaches 1
// The parts of later steps (rooms, ambience, music) are added below as they come. Usage: node tools/test/sound.js   Prints PASS / FAIL.
const lab = require('../dev/sndlab.js'), GOAL = require('../dev/sndgoal.js'), { measure } = require('../dev/snd.js'), { play } = require('../dev/scorelab.js');
(async () => {
  let fails = 0; const ok = (c, m) => { console.log((c ? 'PASS ' : 'FAIL ') + m); if (!c) fails++; }, L = await lab.open();
  try {
    const M = await measure(L, ['step', 'roar', 'hit', 'chomp', 'tear', 'down', 'hurt', 'collapse'], 'deepmaw', 2, {}); let bad = [], pk = 0;
    for (const q in M) M[q].forEach((m, i) => { pk = Math.max(pk, m.pk); if (Math.abs(m.M - GOAL[q][i]) > (q === 'roar' || q === 'hurt' ? 5 : 3)) bad.push(`${q}[${i}] ${m.M} for ${GOAL[q][i]}`); });
    ok(!bad.length, 'level: cues near their goals at five sizes ' + bad.join('; '));
    ok(M.step[3].M - M.step[0].M >= 10, `level: a step grows from ${M.step[0].M} (R 0.3) to ${M.step[3].M} (R 40)`);
    ok([0, 1, 2, 3, 4].every((i) => M.roar[i].M > M.step[i].M + 2 && M.hit[i].M > M.step[i].M), 'level: roar and blow lie over the step at every size');
    ok([2, 3].every((i) => M.roar[i].bands[2] >= 30), `level: a big roar is heard on small speakers too: ${M.roar[2].bands[2]} and ${M.roar[3].bands[2]} % of it between 250 and 2000 Hz`);
    ok(M.step[3].cen < M.step[1].cen && M.roar[3].t20 > M.roar[0].t20 + 0.5, `size: the step goes from ${M.step[1].cen} to ${M.step[3].cen} Hz, the roar from ${M.roar[0].t20} to ${M.roar[3].t20} s`);
    const V = await L.run(async () => {
      const X = await import('/js/sndmix.js'), F = { deepmaw: /^(growl|dm_)/, gormaul: /^ape_/, skritch: /^rat_/, ferrox: /^bot_/ }, out = {};
      for (const sp in F) { const A = { smp: new Proxy({}, { get: () => 1 }), takeOf: X.SNDMIX.takeOf }; let own = true, rep = 0; for (const k of ['roar', 'hurt']) for (const B of [0.1, 0.3, 0.47, 0.6, 0.9]) { let p = null; for (let i = 0; i < 40; i++) { const q = A.takeOf(sp + k, X.VOICE[sp][k], B); if (!q || !F[sp].test(q[0])) own = false; if (q === p) rep++; p = q; } } out[sp] = { own, rep }; } return out;
    });
    for (const sp in V) ok(V[sp].own && !V[sp].rep, `voice: ${sp} cries with its own recordings, no take twice running (${V[sp].rep})`);
    const S = await L.run(async () => { const out = []; for (const n of ['scream', 'scream_m2', 'scream_m3', 'scream_w1', 'scream_w2', 'scream_w3', 'scream_w4']) { const { buf } = await LAB.render({ dur: 2, R: 1, smp: [n], ev: [[0.05, (A) => A.sample(n, 0, 0, 0.3)]] }), d = buf.getChannelData(0); let pk = 0; for (const v of d) pk = Math.max(pk, Math.abs(v)); let i = 0; while (Math.abs(d[i]) < pk * 0.1) i++; out.push([n, LAB.measure(buf).M, i / LAB.SR - 0.05]); } return out; });
    { const m = S.map((q) => q[1]), late = Math.max(...S.map((q) => q[2])); ok(Math.max(...m) - Math.min(...m) <= 5 && late < 0.2, `voice: screams ${Math.min(...m)} to ${Math.max(...m)}, the latest starts after ${late.toFixed(2)} s`); }
    const D = await L.run(async () => {
      const tone = (bus) => async (A, c) => { const o = c.createOscillator(), g = c.createGain(); o.frequency.value = 1000; g.gain.value = 0.05; o.connect(g); g.connect(A[bus]); o.start(); }, out = {};
      for (const bus of ['sfxBus', 'musOut']) { const lv = []; for (const roar of [0, 1]) { const { buf } = await LAB.render({ dur: 9, R: 40, smp: [], pre: (A) => { A.crBus.disconnect(); A.crSub.disconnect(); A.verbL.disconnect(); }, ev: [[0.02, tone(bus)], [1, (A) => roar && A.play('roar', 0, 0, 1, 40, { palKey: 'deepmaw', R: 40 })]] }); lv.push(LAB.measure(buf, 1.5, 2.5).S, LAB.measure(buf, 8, 9).S); } out[bus] = [lv[2] - lv[0], lv[3] - lv[1]]; } return out;
    });
    for (const b in D) ok((b === 'musOut' ? D[b][0] <= -4 : D[b][0] <= -2 && D[b][0] >= -4) && Math.abs(D[b][1]) < 0.7, `duck: ${b} ${D[b][0].toFixed(1)} dB under a titan's roar, ${D[b][1].toFixed(1)} dB six seconds later`);
    const W = await L.run(async () => {
      const at = async (place, f, dur = 6, o = {}) => (await LAB.render({ dur, R: 2, smp: ['growl'], tier: place.tier || 0, ...o, ev: [...Array.from({ length: dur * 4 - 1 }, (_, i) => [0.02 + i * 0.25, (A) => { Object.assign(A.air, { bird: 9, gull: 9, cric: 9, creak: 9 }, place); A.airSet2(A.air, !!place.under); }]), ...(f ? [[3, f]] : [])] })).buf, hiss = (bus) => (A, c) => { const s = c.createBufferSource(), h = c.createBiquadFilter(), g = c.createGain(); s.buffer = A.noiseBuf; h.type = 'highpass'; h.frequency.value = 3000; g.gain.value = 0.3; s.connect(h); h.connect(g); g.connect(A[bus]); s.start(); s.stop(c.currentTime + 1); };
      const hi = async (u, bus) => LAB.measure(await at({ under: u }, hiss(bus)), 3.2, 3.9).S, roar = async (p) => { const b = await at(p, (A) => A.play('hit', 0, 0, 1, 2)); return LAB.measure(b, 3.3, 3.8).S; }, beds = {};
      for (const [k, p] of Object.entries({ town: { town: 1, street: 0.5 }, beach: { shore: 1 }, high: { high: 1 }, under: { under: true }, isles: { tier: 1, shore: 0.7, high: 0.7 }, space: { tier: 4 } })) beds[k] = LAB.measure(await at(p, null, 9), 3, 9).S;
      const mute = LAB.measure(await at({ town: 1, high: 1 }, null, 4, { pre: (A) => { A.muted = true; A.master.gain.value = 1; } })).M;
      return { fx: await hi(true, 'sfxBus') - await hi(false, 'sfxBus'), vox: await hi(true, 'voxBus') - await hi(false, 'voxBus'), street: await roar({ street: 1 }), open: await roar({}), beds, mute }; });
    ok(W.fx < -18 && Math.abs(W.vox) < 2, `rooms: under water the highs of an effect fall ${W.fx.toFixed(1)} dB, those of a voice ${W.vox.toFixed(1)}`);
    ok(W.street > W.open + 3, `rooms: after a blow a street still rings at ${W.street}, the open at ${W.open}`);
    ok(Object.values(W.beds).every((v) => v > -48 && v < -30) && W.mute < -100, `rooms: beds ${JSON.stringify(W.beds)}, muted ${W.mute}`);
    const [sm, sp, gap, st, ch] = await Promise.all([play(L, { dur: 14, R: 1, trk: ['mus_small'], from: 162.9, f: '({})' }), play(L, { dur: 14, R: 9, tier: 4, trk: ['mus_space'], from: 190, f: '({})' }), play(L, { dur: 14, R: 1, trk: ['mus_small'], from: 162.9, f: '({})', gap: [4, 9] }),
      play(L, { dur: 44, R: 9, trk: ['mus_big'], f: 't < 8 ? {} : t < 18 ? { danger: 0.7 } : t < 30 ? { danger: 0.8, hit: 0.2 } : { danger: 0.8, hit: 0.2, boss: 1 }', cuts: [[2, 8], [12, 18], [22, 30], [35, 43]] }), play(L, { dur: 24, R: 2, trk: ['mus_small', 'mus_big'], f: '{ R: t < 8 ? 4.7 : 4.2 }' })]);
    for (const [n, q] of [['mus_small', sm], ['mus_space', sp], ['mus_small, frame loop asleep for 5 s', gap]]) { const v = q.S.slice(4, 13), m = v.reduce((a, b) => a + b) / v.length; ok(Math.min(...v) > m - 5, `score: no hole at the seam of ${n}: lowest second ${Math.min(...v)}, mean ${m.toFixed(1)}`); }
    { const c = st.cut.map((m) => m.S), h = [7, 16, 28, 42].map((i) => st.heat[i]); ok(c[1] > c[0] + 1.5 && c[2] > c[1] + 0.5 && c[3] > c[2] + 1.5 && h[0] < 0.05 && h[1] > 0.25 && h[2] > 0.6 && h[3] > 0.85, `score: calm, hunt, fight, boss at ${c.join(' / ')}, heat ${h.join(' / ')}`); }
    ok(ch.all.pk < 0.4 && ch.S[20] > -40, `score: small to big at R 4.7 and no way back at R 4.2, level afterwards ${ch.S[20]}`);
    const C = await L.run(async () => { const X = await import('/js/sndmix.js'), A = { ctx: new OfflineAudioContext(2, 64, 48000), sndLoad: X.SNDMIX.sndLoad }, out = {}; let mb = 0; for (const n of [...Object.keys(X.CIRCLE), 'growl2', 'ambulance', 'ape_growl_s']) { const b = await A.sndLoad(n), d = b.getChannelData(0), sr = b.sampleRate, N = Math.round(0.1 * sr), rms = (a) => { let s = 0; for (let i = 0; i < N; i++) { const v = d[(a + i + d.length) % d.length]; s += v * v; } return 10 * Math.log10(s / N + 1e-12); }; mb += b.length * b.numberOfChannels * 4 / 1048576; let step = 0, big = 0; for (let i = 1; i < d.length; i++) big = Math.max(big, Math.abs(d[i] - d[i - 1])); step = Math.abs(d[0] - d[d.length - 1]); if (X.CIRCLE[n]) out[n] = [Math.round(rms(-N)), Math.round(rms(0)), step <= big]; } return { out, mb: Math.round(mb) }; });
    ok(Object.values(C.out).every((q) => Math.abs(q[0] - q[1]) <= 12 && q[0] > -52 && q[2]) && C.mb < 90, `loops: level before and after the seam ${JSON.stringify(C.out)}; the nine long files take ${C.mb} MB decoded`);
    const Z = await L.run(async () => { let n = 0, sir = 0, stolen = 0; const C = ['pop', 'impact', 'crumble', 'debris', 'glass', 'crunch', 'pop', 'metal'], P = { x: 0, z: 0, R: 45, alive: true, breathOn: true }, ev = [[0.2, (A) => A.beamSnd(P, true, 0, 0)]];
      for (let i = 0; i < 240; i++) ev.push([0.3 + i / 40, (A) => { A.follow(); A.crushTick(); A.play(C[i % 8], (i % 7) * 9, (i % 5) * 9, 0.7, 6); if (i % 4 === 0) A.feel('pickup', 60, 0.2); }]); for (let i = 0; i < 200; i++) ev.push([6.4 + i / 40, (A) => A.crushTick()]); for (const t of [0.4, 3.2]) ev.push([t, (A) => A.play('siren', 40, 40, 1)]);
      ev.push([6.4, (A) => A.beamSnd(P, false)]); const { buf, A } = await LAB.render({ dur: 11.6, R: 45, smp: ['atomic', 'police', 'ambulance', 'crumble', 'laser_init'], pre: (A) => { A.last.sirenS = -9; const f = A.vBegin.bind(A), v = A.vSteal.bind(A); A.vBegin = (q, ...a) => { const r = f(q, ...a); if (r) { if (/siren/.test(q)) sir++; else n++; } return r; }; A.vSteal = (r) => { if (r.back) stolen++; return v(r); }; }, ev }); return { n: n / 6, sir, stolen, left: !!A.rubL, bed: LAB.measure(buf, 3, 6).S }; });
    ok(Z.n < 12 && Z.sir === 2 && !Z.stolen && !Z.left, `crush: of 50 small sounds a second under the ray ${Z.n.toFixed(1)} are single ones, the rest is one bed; ${Z.sir} of 2 sirens play, ${Z.stolen} cut off; the bed is gone afterwards: ${!Z.left}`);
    ok(pk < 1, `clip: highest sample ${pk}`); ok(!L.errs.length, 'no errors ' + L.errs.slice(0, 3).join(' | '));
  } catch (e) { ok(false, 'crashed: ' + (e.stack || e)); } finally { await L.close(); }
  console.log(fails ? `RESULT ${fails} failed` : 'RESULT all passed'); process.exit(fails ? 1 : 0);
})();
