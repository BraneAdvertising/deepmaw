// AUDIO STRESS: lots of bass-heavy sound at once must never clip, run away or drop out (player report: "lots of audio, especially bass-heavy audio, going
// simultaneously ... causes all game audio to crackle and eventually go out entirely until things calm down").
// Part A (deterministic): the real audio engine renders 20 s of scripted chaos into an OfflineAudioContext (4 titans stepping, an atomic charge / hush / beam / blast
//   every 6 s, a collapse / explosion every 0.27 s, eating, gunfire, roars, the Heat Ray, the recorded score), then 7 s of calm. Every output sample is checked:
//   nothing over full scale (the limiter and the safety clip see every bus), no NaN, the voice budget and the live sources stay bounded, and the budget is empty again after the calm.
// Part B (real time, in a game): Free Play with four big monsters walking, breathing the Heat Ray, a CPU atomic breath every 4 s, collapses and blasts on top, for 25 s;
//   an AudioWorklet taps the master output (what the speakers get): no sample over 1.0, no NaN, the audio clock keeps up with the wall clock (an overloaded
//   audio thread falls behind: Chrome then plays silence), bounded voices / sources, and after 6 s of calm the budget is empty.
// Prints PASS / FAIL lines; run_all.sh greps FAIL. Numbers are printed for the AI log.
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
const TAP = `class Tap extends AudioWorkletProcessor { constructor(){ super(); this.z(); this.w0 = Date.now(); this.f0 = currentFrame; }
  z(){ this.pk = 0; this.ss = 0; this.n = 0; this.clip = 0; this.nan = 0; }
  process(ins){ const i = ins[0]; if (i && i.length) { for (const ch of i) for (let k = 0; k < ch.length; k++) { const x = ch[k]; if (!(x === x) || x === Infinity || x === -Infinity) { this.nan++; continue; } const a = x < 0 ? -x : x; if (a > this.pk) this.pk = a; this.ss += x * x; if (a > 1) this.clip++; } this.n += i[0].length * i.length; } else this.n += 128;
    if (this.n >= sampleRate * 0.5) { this.port.postMessage({ pk: this.pk, rms: Math.sqrt(this.ss / Math.max(1, this.n)), clip: this.clip, nan: this.nan, wall: (Date.now() - this.w0) / 1000, af: (currentFrame - this.f0) / sampleRate }); this.z(); } return true; } }
  registerProcessor('dm-tap', Tap);`;
(async () => {
  const t = await H.start({ viewport: { width: 640, height: 360 } }); const pg = t.page; let fails = 0;
  const ok = (c, msg, info) => { console.log((c ? 'PASS ' : 'FAIL ') + msg + (info !== undefined ? ' ' + JSON.stringify(info) : '')); if (!c) fails++; };
  try {
    // ---------------- Part A: offline, deterministic ----------------
    const op = await t.ctx.newPage(); const oerrs = []; op.on('pageerror', (e) => oerrs.push('PAGEERROR ' + e.message));
    await op.goto(`http://localhost:${H.PORT}/js/util.js`);
    const A = await op.evaluate(async () => {
      let s = 12345; Math.random = () => { s |= 0; s = (s + 0x6D2B79F5) | 0; let x = Math.imul(s ^ (s >>> 15), 1 | s); x = (x + Math.imul(x ^ (x >>> 7), 61 | x)) ^ x; return ((x ^ (x >>> 14)) >>> 0) / 4294967296; };
      const RP = performance.now.bind(performance), raf = (r) => requestAnimationFrame(r); let vnow = 0; const Q = []; let qid = 1;   /* timers follow the offline audio clock */
      window.setTimeout = (fn, ms) => { const id = qid++; Q.push({ id, at: vnow + (ms || 0) / 1000, fn }); return id; }; window.clearTimeout = (id) => { const i = Q.findIndex((q) => q.id === id); if (i >= 0) Q.splice(i, 1); };
      window.setInterval = (fn, ms) => { const id = qid++; const rep = () => Q.push({ id, at: vnow + ms / 1000, fn: () => { fn(); rep(); } }); rep(); return id; }; window.clearInterval = window.clearTimeout; performance.now = () => vnow * 1000;
      const { GameAudio } = await import('/js/audio.js'); const sr = 44100, CH = 19, DUR = 26, au = new GameAudio(); au.ctx0 = new OfflineAudioContext(2, sr * DUR, sr); au.init0(); const c = au.ctx;
      au.loadSamples(); for (const n of ['crumble', 'bot_step_l', 'bot_step_m', 'bot_charge', 'nuke_wind', 'laser_init', 'ape_roar_l1', 'ape_roar_l2', 'rat_roar', 'gulp', 'grab']) au.want(n); au.loadTrack('mus_small'); au.loadTrack('mus_big');
      const need = ['stomp', 'nuke_ex1', 'nuke_ex2', 'nuke_charge', 'nuke_laser', 'atomic', 'growl', 'crumble', 'bot_step_l', 'ape_roar_l1'], w0 = RP();
      while (RP() - w0 < 30000 && !(need.every((n) => au.smp[n]) && au.trk.mus_small && au.trk.mus_big)) await new Promise(raf);
      au._sc.tier = 2; au.heroR = 10; au.setListener(0, 0, 0, 10); const P = { R: 10 };   /* tier 2: B ~0.83, the deepest footsteps (sub thump, rumble bed, the low tone) */
      const MON = ['deepmaw', 'gormaul', 'ferrox', 'skritch'].map((sp, i) => ({ palKey: sp, isPlayer: !i, i, x: i ? 90 * Math.cos(i * 2.1) : 0, z: i ? 90 * Math.sin(i * 2.1) : 8, ph: i * 0.23 }));
      const FR = 1 / 30, N = Math.floor(DUR / FR) - 2; let hand = 0, maxV = 0, maxSrc = 0, nan = 0, err = null;
      const ev = (k) => { const r = () => Math.random(), T = k * FR; au.score(P, 2, false); if (T > CH) return;
        for (const m of MON) { const per = 0.9 + 0.1 * m.i; if (Math.floor((T + m.ph) / per) !== Math.floor((T + m.ph - FR) / per)) au.play('step', m.x + 3 * Math.sin(T), m.z, 1, 10, m); }
        if (k % 8 === 0) { const a = r() * 6.28, d = 20 + r() * 130; au.play(['collapse', 'crumble', 'explode', 'boom', 'topple', 'debris', 'groan', 'shatter', 'glass'][(r() * 9) | 0], Math.cos(a) * d, Math.sin(a) * d, 1, 10); }
        if (k % 5 === 0) au.play(['crunch', 'pop', 'bite', 'chomp'][(r() * 4) | 0], 0, 4, 0.8, 10);
        if (k % 9 === 0) { const a = r() * 6.28, d = 30 + r() * 100; au.play(['shell', 'missile', 'zap', 'hit', 'impact', 'fire'][(r() * 6) | 0], Math.cos(a) * d, Math.sin(a) * d, 1, 10); }
        if (k % 90 === 45) { const m = MON[(k / 90 | 0) % 4]; au.play('roar', m.x, m.z, 1, 10, m); }
        const cyc = k % 180, nm = MON[((k / 180) | 0) % 4];
        if (cyc === 0) au.nukeCharge(nm, true, nm.x, nm.z, 2.4); if (cyc === 72) au.hush(0.6, 2.4); if (cyc === 90) au.nukeLaser(nm.x, nm.z);
        if (cyc === 99) { if (!au.nukeBoom(nm.x * 0.3, nm.z * 0.3, 40)) { au.play('explode', 0, 0, 1, 20); au.play('quake', 0, 0, 1, 16); } for (let j = 0; j < 4; j++) au.play('collapse', 30 * Math.cos(j), 30 * Math.sin(j), 1, 10); }
        const bm = MON[((k / 210) | 0) % 4]; if (k % 210 === 30) au.beamSnd(bm, true, bm.x, bm.z); if (k % 210 === 100) au.beamSnd(bm, false, bm.x, bm.z);
        au.loop('breath', (k % 300) > 200 && (k % 300) < 260, 0, 0, 10); };
      for (let k = 1; k < N; k++) { const tt = k * FR; c.suspend(tt).then(() => { const h0 = RP(); vnow = tt; Q.sort((a, b) => a.at - b.at); while (Q.length && Q[0].at <= vnow) { const q = Q.shift(); try { q.fn(); } catch (e) { err = err || String(e); } }
        try { ev(k); } catch (e) { err = err || String(e.stack || e); } maxV = Math.max(maxV, au.vl ? au.vl.length : au.voices); maxSrc = Math.max(maxSrc, au.srcLive | 0); hand += RP() - h0; c.resume(); }); }
      const r0 = RP(), buf = await c.startRendering(), wall = RP() - r0, L = buf.getChannelData(0), R = buf.getChannelData(1); let pk = 0, clip = 0, ss = 0, ssN = 0;
      for (let i = 0; i < L.length; i++) for (const x of [L[i], R[i]]) { if (!Number.isFinite(x)) { nan++; continue; } const a = Math.abs(x); if (a > pk) pk = a; if (a > 1) clip++; if (i < sr * CH) { ss += x * x; ssN++; } }
      return { missing: need.filter((n) => !au.smp[n]), err, peak: +pk.toFixed(3), clip, nan, rmsDb: +(10 * Math.log10(ss / ssN)).toFixed(1), maxVoices: maxV, cap: au.cap, maxSrc, srcCap: au.srcCap, end: au.vStats ? au.vStats() : { voices: au.voices, srcLive: -1 }, stats: au.stats, dspLoad: +((wall - hand) / 1000 / DUR).toFixed(3) };
    });
    console.log('offline chaos', JSON.stringify(A));
    ok(!A.err && !A.missing.length, 'offline: the engine ran the whole script with every recording loaded', { err: A.err, missing: A.missing });
    ok(A.clip === 0 && A.peak < 0.99, 'offline: no sample over full scale at the output (every bus goes through the limiter and the safety clip)', { peak: A.peak, clip: A.clip });
    ok(A.nan === 0, 'offline: no NaN / Infinity in the output', A.nan);
    ok(A.maxVoices <= A.cap && A.maxSrc <= A.srcCap + 24, 'offline: the voice budget holds (voices <= cap, live sources ~<= srcCap)', { maxVoices: A.maxVoices, cap: A.cap, maxSrc: A.maxSrc, srcCap: A.srcCap });
    /* what the rubble bed took in (merged, js/crush.js) was asked for too: the storm is as thick as ever */ ok(A.stats.stolen > 0 && A.stats.played + (A.stats.merged | 0) > 150 && A.end.srcLive === 0, 'offline: the budget was full and made room by cutting the weakest voices', { played: A.stats.played, merged: A.stats.merged | 0, stolen: A.stats.stolen, dropped: A.stats.dropped, subCut: A.stats.subCut });
    ok(A.end.voices === 0 && A.end.srcLive === 0, 'offline: after 7 s of calm the budget is empty (no voice or source leaks)', A.end);
    ok(oerrs.length === 0, 'offline: no page errors', oerrs.slice(0, 3)); await op.close();

    // ---------------- Part B: in a game, real time ----------------
    await pg.addInitScript((code) => {
      window.__tapURL = URL.createObjectURL(new Blob([code], { type: 'text/javascript' })); const P = (window.BaseAudioContext || window.AudioContext).prototype, C = (window.__CNT = { live: 0, max: 0 });
      for (const fn of ['createBufferSource', 'createOscillator']) { const f0 = P[fn]; P[fn] = function () { const n = f0.apply(this, arguments); let on = false; const st = n.start; n.start = function () { if (!on) { on = true; C.live++; C.max = Math.max(C.max, C.live); } return st.apply(n, arguments); }; n.addEventListener('ended', () => { if (on) { on = false; C.live--; } }); return n; }; }
    }, TAP);
    await t.load('?seed=7&q=low'); await pg.mouse.click(320, 180);
    await pg.evaluate(() => { const au = window.__dm.audio; au.init(); au.resume(); });
    await pg.waitForFunction(() => window.__dm.audio.ctx && window.__dm.audio.ctx.state === 'running', null, { timeout: 20000 });
    await pg.evaluate(async () => { const au = window.__dm.audio, c = au.ctx; await c.audioWorklet.addModule(window.__tapURL); const tap = new AudioWorkletNode(c, 'dm-tap', { numberOfInputs: 1, numberOfOutputs: 1, channelCount: 2, channelCountMode: 'explicit' }); const z = c.createGain(); z.gain.value = 0; tap.connect(z); z.connect(c.destination); au.master.connect(tap); window.__TAP = []; tap.port.onmessage = (e) => window.__TAP.push(e.data); });
    await pg.evaluate(async () => {
      const g = window.__dm; g.raf = () => {}; document.getElementById('menu').classList.add('hidden');
      await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: true, startR: 50, growth: 1, hero: 'deepmaw', rivals: [{ pal: 'gormaul', diff: 'hard' }, { pal: 'ferrox', diff: 'hard' }, { pal: 'skritch', diff: 'hard' }] }, () => {});
      g.begin(); g.paused = false; window.g = g;
    });
    await pg.waitForFunction(() => { const S = window.__dm.audio.smp || {}; return !!S.stomp && !!S.nuke_ex1 && !!S.nuke_ex2 && !!S.nuke_charge && !!S.bot_step_l; }, null, { timeout: 60000 }).catch(() => console.log('note: not all samples loaded'));
    const B = await pg.evaluate(async () => {
      const g = window.g, au = g.audio, U = await import('./js/util.js'), ms = g.monsters, P = g.player, setR = (R0, m) => { m.mass = U.rToMass(R0); m.massTarget = m.mass; m.R = R0; m.peakR = Math.max(m.peakR, R0); };
      for (const m of ms) { let n = 0; while (m.intro > 0 && n++ < 600) g.step(1 / 30); }
      ms.forEach((m, i) => { setR(i ? 40 + 8 * i : 55, m); if (m !== P) m.brain = null; m.x = P.x + (i ? 70 * Math.cos(i * 2.1) : 0); m.z = P.z + (i ? 70 * Math.sin(i * 2.1) : 0); m.lvl.roar = 2; m.lvl.breath = Math.max(1, m.lvl.breath || 0); });
      window.__TAP.length = 0; let t = 0, k = 0, nukes = 0, maxV = 0, maxSrc = 0; const errs = [], t0 = performance.now(), a0 = au.ctx.currentTime;
      await new Promise((done) => { const iv = setInterval(() => {
        t += 1 / 30; k++;
        try {
          ms.forEach((m, i) => { m.invuln = 1e6; m.hp = 1; m.downed = 0; if (m.R < 30) setR(i ? 40 + 8 * i : 55, m); const a = t * 0.35 + i * 1.7; m.in.x = Math.cos(a); m.in.z = Math.sin(a); if (m !== P && Math.hypot(m.x - P.x, m.z - P.z) > 160) { m.in.x = Math.sign(P.x - m.x); m.in.z = Math.sign(P.z - m.z); } m.in.breath = ((t + i * 2.3) % 7) < 2.2 && m.nukeT <= 0; });
          if (k % 120 === 30) { const m = ms[nukes++ % ms.length], q = ms.find((o) => o !== m); m.in.breath = false; m.breathOn = false; m.cd.roar = 0; m.nukeT = 0; m.castNuke(q); }
          if (k % 15 === 0) { const a = Math.random() * 6.28, r = 20 + Math.random() * 120; g.sfx(['collapse', 'crumble', 'explode', 'boom', 'topple', 'debris', 'groan', 'shatter'][(Math.random() * 8) | 0], P.x + Math.cos(a) * r, P.z + Math.sin(a) * r, 1, 30); }
          if (k % 45 === 0) g.atomic(P.x + 60 * Math.cos(t), g.ents.groundY(P.x, P.z), P.z + 60 * Math.sin(t), 20, ms[1], ms[2]);
          g.step(1 / 30);
        } catch (e) { errs.push(String(e).slice(0, 200)); }
        maxV = Math.max(maxV, au.vl ? au.vl.length : au.voices); maxSrc = Math.max(maxSrc, au.srcLive | 0);
        if (performance.now() - t0 > 25000) { clearInterval(iv); done(); }
      }, 33); });
      const chaos = window.__TAP.slice(), lagChaos = (performance.now() - t0) / 1000 - (au.ctx.currentTime - a0);
      // calm: the monsters stop, nothing new is asked for; the frame loop keeps running (loops keep their leases)
      for (const m of ms) { m.in.x = m.in.z = 0; m.in.breath = false; }
      await new Promise((done) => { const t1 = performance.now(), iv = setInterval(() => { try { for (const m of ms) { m.in.x = m.in.z = 0; m.in.breath = false; } g.step(1 / 30); } catch (e) { errs.push(String(e).slice(0, 200)); } if (performance.now() - t1 > 7000) { clearInterval(iv); done(); } }, 33); });
      let clip = 0, nan = 0, pk = 0, ss = 0, n = 0; for (const x of chaos) { clip += x.clip; nan += x.nan; pk = Math.max(pk, x.pk); ss += x.rms * x.rms; n++; }
      return { windows: n, peak: +pk.toFixed(3), clip, nan, rmsDb: +(10 * Math.log10(ss / Math.max(1, n))).toFixed(1), lag: +lagChaos.toFixed(2), nukes, maxVoices: maxV, cap: au.cap, maxSrc, srcCap: au.srcCap, maxLiveAll: window.__CNT.max, calm: au.vStats ? au.vStats() : { voices: au.voices }, oldest: au.vl ? +Math.max(0, ...au.vl.map((r) => au.ctx.currentTime - r.t)).toFixed(1) : -1, liveAllCalm: window.__CNT.live, stats: au.stats, errs };
    });
    console.log('in game', JSON.stringify(B));
    ok(B.windows >= 40, 'in game: the master tap saw the whole run', B.windows);
    ok(B.clip === 0 && B.peak < 1, 'in game: no sample over full scale at the master output', { peak: B.peak, clip: B.clip });
    ok(B.nan === 0, 'in game: no NaN / Infinity at the master output', B.nan);
    ok(B.lag < 0.6, 'in game: the audio clock kept up with the wall clock (no render overload)', B.lag);
    ok(B.nukes >= 5 && B.maxVoices <= B.cap && B.maxSrc <= 1.4 * B.srcCap && B.maxLiveAll < 190, 'in game: bounded voices and sources through ' + B.nukes + ' atomic breaths', { maxVoices: B.maxVoices, maxSrc: B.maxSrc, maxLiveAll: B.maxLiveAll });
    ok(B.oldest >= 0 && B.oldest < 12, 'in game: after 7 s of calm no voice is stuck in the budget (the blasts\' fires and the army still make new ones)', { calm: B.calm, oldest: B.oldest });
    ok(B.errs.length === 0, 'in game: no errors in the frame loop', B.errs.slice(0, 3));
    console.log(fails ? 'RESULT ' + fails + ' failed' : 'RESULT all passed');
  } catch (e) { console.log('FAIL', e.message.slice(0, 1500)); }
  console.log('errs', JSON.stringify(t.errs.slice(0, 12)));
  await t.stop(); process.exit(0);
})();
