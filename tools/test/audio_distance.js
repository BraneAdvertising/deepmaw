// AUDIO DISTANCE: the sound of a fight far away gets quieter and duller the farther away it is, and is not played at all past the cutoff (player report:
// "If I am far away from the action among the other monsters, the sound of their battle should be quieter and quieter").
// Free Play with two CPU rivals (GORMAUL, FERROX). The world is not stepped while it measures (nothing else makes a sound); the camera is placed by the game's own
// chase camera and the listener set by the game's own code (Game.listen). The fight is placed at 1, 2, 5, 10, 20 and 100 yardsticks L from the listener
// (L = the chase camera's arm, >= 5 hero radii: the unit of the distance law in audio.js att), off to one side.
// Played there, every call through g.sfx / the game's breath routing with the rivals as the source and the arguments the game passes:
//   battle: the SAME scripted fight (roars, steps, hits, bites, a grab, the Heat Ray, collapses, explosions, crowd screams, a siren, shells, missiles);
//   the real game sounds one class at a time: roars, hits (hit + hurt), the Heat Ray (the recorded beam), footfalls;
//   blast: a huge event (charge, the great beam, the atomic boom), which keeps its own longer reach.
// An AudioWorklet taps the master output (what the speakers get) and integrates the energy of each window: the levels are printed in dB (RMS over the window).
// Checks (levels relative to the same sounds at 1 L, the hero's own distance from the camera): the battle and every class fall at every step out, the whole battle
// at least 6 dB down at 2 L (the far path, audio.js route: the mix bus no longer gives back what it takes off a loud fight next to the hero), about -15 dB at 5 L,
// -25 dB at 10 L (windows below); no window's peak reaches 0.98 (the limiter's ceiling holds); nothing of the battle is played at 20 L and beyond (no voice, silence); the blast falls too but
// carries further (still heard at 20 L, silent at 100 L); the far battle is duller (its
// high band falls faster); the hero's own sounds and the interface are as loud wherever the fight is, and within 1.5 dB of the same sounds unplaced.
// HELD SOUNDS: a CPU monster's Heat Ray and atomic charge follow it (audio.js follow, run by the frame's ambient()): the beam started 1.5 L away gets >= 15 dB
// quieter when the monster walks to 10 L, its pan follows it to the other side, and it stops (silence, no handle left) when the monster's beam ends without a
// stop call (knocked down); the same for the charge (>= 8 dB, a huge event) and its end. FAR PATH: a steady tone held on a monster that walks out from 1 to 2.6 L
// (through the crossfade from the main to the far path) falls smoothly: never up, no jump. The air-raid siren follows the listener every frame: its pan flips when the
// listener turns round (no new call from the game), and it is >= 6 dB quieter once the listener has walked 10 L away.
// Usage: node tools/test/audio_distance.js   (TIERS=0,2 by default)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
const TAP = `class Tap extends AudioWorkletProcessor { constructor(){ super(); this.z(); this.hp = [0, 0]; this.port.onmessage = (e) => { if (e.data === 'get') this.port.postMessage({ ss: this.ss, hs: this.hs, n: this.n, pk: this.pk }); else this.z(); }; }
  z(){ this.pk = 0; this.ss = 0; this.hs = 0; this.n = 0; }
  process(ins){ const i = ins[0]; if (i && i.length) { for (let c = 0; c < i.length && c < 2; c++) { const ch = i[c]; let y = this.hp[c], xp = this.xp ? this.xp[c] : 0; for (let k = 0; k < ch.length; k++) { const x = ch[k]; if (!(x === x)) continue; const a = x < 0 ? -x : x; if (a > this.pk) this.pk = a; this.ss += x * x; y = 0.84 * (y + x - xp); xp = x; this.hs += y * y; } this.hp[c] = y; (this.xp || (this.xp = [0, 0]))[c] = xp; } this.n += i[0].length * Math.min(2, i.length); } else this.n += 256; return true; } }
  registerProcessor('dm-dtap', Tap);`;
const DIST = { u1: 1, u2: 2, u5: 5, u10: 10, u20: 20, u100: 100 };   /* the fight's distance from the listener, in yardsticks L */
const WANT = { u2: [-10, -6], u5: [-19, -10.5], u10: [-30, -19] };   /* the whole battle relative to 1 L: at least -6 at 2 L, about -15 at 5 L, -25 at 10 L (measured -6.5..-7.5 / -13..-16 / -23..-27; before the far path 2 L was -3..-4) */
const WANT_CLASS = { u2: [-11, -2.5], u5: [-23, -9.5], u10: [-36, -18] };   /* each class alone (the mix bus compresses a full battle a little; a single class less). At 10 L a quiet class may already be cut (a light footstep): only the upper bound */
const CLASSES = ['roar', 'hit', 'beam', 'step'];
(async () => {
  const t = await H.start({ title: false, viewport: { width: 640, height: 360 } }); const pg = t.page; let fails = 0;
  const ok = (c, msg, info) => { console.log((c ? 'PASS ' : 'FAIL ') + msg + (info !== undefined ? ' ' + JSON.stringify(info) : '')); if (!c) fails++; };
  try {
    await pg.addInitScript((code) => { window.__tapURL = URL.createObjectURL(new Blob([code], { type: 'text/javascript' })); }, TAP);
    for (const tier of (process.env.TIERS || '0,2').split(',').map(Number)) {
      await t.load('?seed=7&q=low'); await t.manual(); await pg.mouse.click(320, 180);
      await pg.evaluate(() => { const au = window.__dm.audio; au.init(); au.resume(); });
      await pg.waitForFunction(() => window.__dm.audio.ctx && window.__dm.audio.ctx.state === 'running', null, { timeout: 20000 });
      await pg.evaluate(async (tier) => {
        const g = window.__dm, U = await import('./js/util.js'); window.U = U;
        await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: true, startR: tier ? 1.4 : 1.1, growth: 1, hero: 'deepmaw', rivals: [{ pal: 'gormaul', diff: 'hard' }, { pal: 'ferrox', diff: 'hard' }], reach: 'cosmos', startTier: tier }, () => {});
        g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false;
        for (let i = 0; i < 600 && g.monsters.some((m) => m.intro > 0); i++) { g.player.invuln = 5; g.step(1 / 30); }
        const au = g.audio, c = au.ctx; await c.audioWorklet.addModule(window.__tapURL); const tap = new AudioWorkletNode(c, 'dm-dtap', { numberOfInputs: 1, numberOfOutputs: 1, channelCount: 2, channelCountMode: 'explicit' });
        const z = c.createGain(); z.gain.value = 0; tap.connect(z); z.connect(c.destination); au.master.connect(tap); window.__tap = tap;
        window.__get = () => new Promise((res) => { tap.port.onmessage = (e) => res(e.data); tap.port.postMessage('get'); });
      }, tier);
      await pg.waitForFunction(() => { const S = window.__dm.audio.smp || {}; return ['stomp', 'growl', 'atomic', 'nuke_ex1', 'nuke_ex2', 'nuke_charge', 'nuke_laser', 'ape_roar_l1', 'ape_roar_m1', 'bot_step_m', 'bot_hurt', 'crumble', 'grab', 'laser_init', 'nuke_wind', 'airraid'].every((n) => S[n]); }, null, { timeout: 60000 }).catch(() => console.log('note: not all samples loaded'));
      const r = await pg.evaluate(async ({ DIST, CLASSES }) => {
        const g = window.__dm, au = g.audio, P = g.player, [A, B] = g.monsters.filter((m) => m !== P), U = window.U, sleep = (ms) => new Promise((r) => setTimeout(r, ms));
        const setR = (R0, m) => { m.mass = U.rToMass(R0); m.massTarget = m.mass; m.R = R0; m.peakR = Math.max(m.peakR || 0, R0); };
        const R = g.tier ? 3 : 4; for (const m of g.monsters) { setR(R, m); m.brain = null; m.in.x = m.in.z = 0; m.in.breath = false; m.breathOn = false; m.invuln = 1e6; }
        au.stopScore(); if (au.stopLoops) au.stopLoops(); g.camDist = 0; for (let i = 0; i < 90; i++) g.updateCamera(1 / 30);
        const listen = () => g.listen(P);
        listen(); await sleep(3500);   /* the intro's sounds and the leased loops die away */
        const K = au.cam, Ly = K.L;   /* the listener and its yardstick, as the game set them */
        let seed = 1; const rnd0 = Math.random, seeded = () => { seed = (seed * 16807) % 2147483647; return (seed - 1) / 2147483646; };
        const win = async (ms, fn) => { await window.__get(); window.__tap.port.postMessage('z'); const p0 = au.stats.played, v0 = au.vl.length; let vmax = 0; au._tk = {}; au.rub = au.rubW = 0; /* the same takes of the voices at every distance */ seed = 7; Math.random = seeded; const T = []; try { await fn(T); } finally { Math.random = rnd0; }
          const t0 = performance.now(); while (performance.now() - t0 < ms) { vmax = Math.max(vmax, au.vl.length - v0); await sleep(30); } for (const id of T) clearTimeout(id); const e = await window.__get();
          return { db: +(10 * Math.log10(e.ss / Math.max(1, e.n) + 1e-14)).toFixed(1), hi: +(10 * Math.log10(e.hs / Math.max(1, e.n) + 1e-14)).toFixed(1), pk: +e.pk.toFixed(3), played: au.stats.played - p0, vmax }; };
        const at = (T, ms, f) => T.push(setTimeout(() => { seed = 7919 + 104729 * ms; /* every sound of the script draws its own fixed numbers: takes and pitches are the same at every distance and in every run, whatever the timers do */ Math.random = seeded; try { f(); } catch (e) { window.__berr = String(e); } finally { Math.random = rnd0; } }, ms));
        // a point u yardsticks from the listener (3D: the camera's height over the hero counts), at a bearing off the camera's axis
        const spot = (u, side = 1) => { const a = K.yaw + side * 0.6, dh = Math.sqrt(Math.max(0, (u * Ly) ** 2 - K.h * K.h)); return { x: K.x + Math.sin(a) * dh, z: K.z + Math.cos(a) * dh }; };
        const uOf = (x, z) => Math.hypot(Math.hypot(x - K.x, z - K.z), K.h) / Ly;
        // the fight: A and B face each other 2 R apart around the spot
        const place = (u) => { const p = spot(u), a = K.yaw + 0.6 + Math.PI / 2; A.x = p.x - Math.sin(a) * R; A.z = p.z - Math.cos(a) * R; B.x = p.x + Math.sin(a) * R; B.z = p.z + Math.cos(a) * R; for (const m of [A, B]) m.y = P.y; };
        const battle = (T) => {
          for (let k = 0; k < 8; k++) { at(T, 80 + k * 460, () => g.sfx('step', A.x, A.z, Math.min(1, A.R / 25 + 0.1), A.R, A)); at(T, 300 + k * 470, () => g.sfx('step', B.x, B.z, Math.min(1, B.R / 25 + 0.1), B.R, B)); }
          at(T, 100, () => g.sfx('roar', A.x, A.z, 1, A.R, A)); at(T, 1700, () => g.sfx('roar', B.x, B.z, 1, B.R, B));
          at(T, 700, () => g.sfx('hit', B.x, B.z, 1, A.R)); at(T, 760, () => g.sfx('hurt', B.x, B.z, 0.8, B.R, B)); at(T, 1300, () => g.sfx('bite', A.x, A.z, 0.7, A.R, A)); at(T, 1340, () => g.sfx('chomp', B.x, B.z, 1, A.R));
          at(T, 2100, () => g.sfx('grab', B.x, B.z, 0.8, A.R, A)); at(T, 2300, () => g.sfx('thud', B.x, B.z, 1, B.R)); at(T, 2500, () => g.sfx('quake', B.x, B.z, 1, B.R));
          at(T, 900, () => g.sndBeam(A, true)); at(T, 2300, () => g.sndBeam(A, false));
          at(T, 1100, () => g.sfx('collapse', A.x, A.z, 0.8)); at(T, 1500, () => g.sfx('explode', B.x, B.z, 0.8, Math.max(1, 0.4 * R))); at(T, 2700, () => g.sfx('crumble', A.x, A.z, 0.6)); at(T, 3000, () => g.sfx('debris', A.x, A.z, 0.8, 1));
          at(T, 600, () => g.sfx('scream', B.x, B.z, 0.9, 1)); at(T, 1900, () => g.sfx('siren', B.x, B.z, 0.8, 1)); at(T, 2000, () => g.sfx('shell', B.x, B.z, 1, 1)); at(T, 2900, () => g.sfx('missile', A.x, A.z, 1, 1));
        };
        const CL = {
          roar: (T) => { at(T, 20, () => g.sfx('roar', A.x, A.z, 1, A.R, A)); at(T, 1300, () => g.sfx('roar', B.x, B.z, 1, B.R, B)); },
          hit: (T) => { for (let k = 0; k < 3; k++) { at(T, 20 + k * 650, () => g.sfx('hit', B.x, B.z, 1, A.R)); at(T, 80 + k * 650, () => g.sfx('hurt', B.x, B.z, 0.8, B.R, B)); } },
          beam: (T) => { at(T, 20, () => g.sndBeam(A, true)); at(T, 1700, () => g.sndBeam(A, false)); },
          step: (T) => { for (let k = 0; k < 4; k++) { at(T, 20 + k * 520, () => g.sfx('step', A.x, A.z, Math.min(1, A.R / 25 + 0.1), A.R, A)); at(T, 280 + k * 520, () => g.sfx('step', B.x, B.z, Math.min(1, B.R / 25 + 0.1), B.R, B)); } },
        };
        const blast = (T) => { at(T, 50, () => { A.nukeT = 2; g.sndCharge(A, true, 1.2); }); at(T, 1250, () => { g.sndCharge(A, false); A.nukeT = 0; g.sndLaser(A); }); at(T, 1600, () => { if (!au.nukeBoom(B.x, B.z, 4 * R)) { au.play('explode', B.x, B.z, 1, 2 * R); } }); };
        const heroW = (T) => { at(T, 20, () => g.sfx('roar', P.x, P.z, 1, P.R, P)); at(T, 900, () => g.sfx('bite', P.x, P.z, 0.7, P.R, P)); at(T, 1300, () => g.sfx('step', P.x, P.z, 1, P.R, P)); at(T, 1700, () => g.sfx('hit', P.x, P.z, 1, P.R)); };
        const uiW = (T) => { at(T, 20, () => au.play('ui', null, null, 1)); at(T, 300, () => au.feel('combo', 2)); at(T, 900, () => au.play('pvp', null, null, 1)); };
        const out = { tier: g.tier, R, cam: +g.camDist.toFixed(1), L: +Ly.toFixed(1), h: +K.h.toFixed(1), heroU: +uOf(P.x, P.z).toFixed(2), rows: {} };
        for (const [k, u] of Object.entries(DIST)) {
          place(u); await sleep(1500); const row = (out.rows[k] = { u, uA: +uOf(A.x, A.z).toFixed(2), quiet: (await win(800, () => {})).db });   /* the floor: what is left of the last window's tails */
          if (u <= 10) for (const c of CLASSES) { row[c] = await win(2300, CL[c]); await sleep(500); }
          row.battle = await win(4600, battle); await sleep(500); row.blast = await win(5000, blast); await sleep(500);
          if (u === 1 || u === 5 || u === 100) { row.hero = await win(3000, heroW); row.ui = await win(1500, uiW); }   /* the hero's own sounds and the interface, with the fight at this distance */
          await sleep(300);
        }
        out.flat = await win(3000, (T) => { at(T, 20, () => g.sfx('roar', null, null, 1, P.R, P)); at(T, 900, () => g.sfx('bite', null, null, 0.7, P.R, P)); at(T, 1300, () => g.sfx('step', null, null, 1, P.R, P)); at(T, 1700, () => g.sfx('hit', null, null, 1, P.R)); });
        // HELD SOUNDS: the frame loop's ambient() moves them (dt 0: nothing else in it changes); a frame every 30 ms
        /* the crowd's panic loop (fed by the battle's screams) is let go first: ambient() would keep it at its level */ const frames = (ms) => new Promise((res) => { const t0 = performance.now(), id = setInterval(() => { au.ambient(P, 0); if (performance.now() - t0 >= ms) { clearInterval(id); res(); } }, 30); });
        const go = (m, u, side) => { const p = spot(u, side); m.x = p.x; m.z = p.z; };
        au.crowdK = 0; if (au.stopLoops) au.stopLoops(); await sleep(2500); const H = (out.held = {}); H.floor = (await win(600, () => {})).db;
        go(A, 1.5, 1); A.breathOn = true; g.sndBeam(A, true); const hb = au.beamS && au.beamS.get(A); await frames(150);
        H.beamNear = await win(1000, () => frames(1000)); H.panNear = hb && hb.pn ? +hb.pn.pan.value.toFixed(2) : null;
        for (let i = 1; i <= 10; i++) { go(A, 1.5 + 0.85 * i, 1); await frames(40); }   /* it walks off to 10 L */
        await frames(200); H.beamFar = await win(1000, () => frames(1000));
        go(A, 1.5, -1); await frames(300); H.panOther = hb && hb.pn ? +hb.pn.pan.value.toFixed(2) : null;   /* now on the other side of the listener */
        g.sndBeam(A, false); A.breathOn = false; await sleep(700);   /* a fresh beam for the next check: the recording is 5.6 s long and this one is near its end */
        A.breathOn = true; g.sndBeam(A, true); await frames(500); A.breathOn = false; await frames(400); H.beamGone = !(au.beamS && au.beamS.has(A)); H.beamAfter = (await win(800, () => frames(800))).db;   /* knocked down 0.5 s into the beam: it ended without a stop call */
        await sleep(1500); go(A, 1.5, 1); A.nukeT = 3; g.sndCharge(A, true, 2.6); await frames(150); H.chgNear = await win(700, () => frames(700));
        go(A, 12, 1); await frames(250); H.chgFar = await win(700, () => frames(700));
        A.nukeT = 0; await frames(300); H.chgGone = !(au.chgS && au.chgS.has(A)); H.chgAfter = (await win(800, () => frames(800))).db;
        // FAR PATH continuity: a steady 220 Hz tone, held (like the beam) on a stand-in monster that walks out from 1 to 2.6 L in steps of 0.1 L
        { const c = au.ctx, sr = c.sampleRate, tb = c.createBuffer(1, sr * 12, sr), td = tb.getChannelData(0); for (let i = 0; i < td.length; i++) td[i] = 0.5 * Math.sin(2 * Math.PI * 220 * i / sr); au.smp.__tone = tb;
          const M = { x: 0, z: 0, R: A.R, alive: true, breathOn: true }; go(M, 1, 1); au._rs = M.R; const th = au.sample('__tone', M.x, M.z, 0.6, 1, 0, 0, 2, true); au._rs = 0; H.walk = [];
          if (th) { th.s.loop = true; th.cy = 2; (au.beamS || (au.beamS = new Map())).set(M, th); await frames(300); for (let i = 0; i <= 16; i++) { go(M, 1 + 0.1 * i, 1); await frames(200); H.walk.push((await win(250, () => frames(250))).db); } au.beamS.delete(M); try { th.s.stop(); } catch (e) { /* over */ } }
          delete au.smp.__tone; await sleep(400); }
        // the air-raid siren: its tower 1.5 L off to one side; the listener turns round (the frame loop alone moves it), then walks 10 L away (the game calls airraid every 0.5 s)
        { const p = spot(1.5, 1), y0 = K.yaw, x0 = K.x, z0 = K.z; au.airraid(true, p.x, p.z); await frames(1200); H.airNear = await win(600, () => frames(600)); H.airPanA = au.airH && au.airH.pn ? +au.airH.pn.pan.value.toFixed(2) : null;
          au.airraid(true, p.x, p.z); K.yaw = y0 + Math.PI;   /* the game's last call (its lease is 2.5 s): from here only the frame loop */ await frames(400); H.airPanB = au.airH && au.airH.pn ? +au.airH.pn.pan.value.toFixed(2) : null; K.yaw = y0;
          K.x = x0 - Math.sin(y0 + 0.6) * 10 * Ly; K.z = z0 - Math.cos(y0 + 0.6) * 10 * Ly; for (let i = 0; i < 5; i++) { au.airraid(true, p.x, p.z); await frames(500); } H.airFar = await win(600, async () => { au.airraid(true, p.x, p.z); await frames(400); au.airraid(true, p.x, p.z); await frames(200); });
          au.airraid(false, p.x, p.z); K.x = x0; K.z = z0; await frames(300); if (au.stopLoops) au.stopLoops(); await sleep(500); }
        out.berr = window.__berr || null; out.stats = au.stats; return out;
      }, { DIST, CLASSES });
      console.log('tier ' + tier + ' (hero R ' + r.R + ', camera ' + r.cam + ', L ' + r.L + ', camera height ' + r.h + ', hero at u ' + r.heroU + ')', JSON.stringify(r));
      const Ks = Object.keys(DIST), rel = (k, f) => +(r.rows[k][f].db - r.rows.u1[f].db).toFixed(1);
      console.log(`tier ${tier} dB (RMS at the master over the window; relative to 1 L in brackets)   ` + Ks.map((k) => `${DIST[k]} L: battle ${r.rows[k].battle.db} (${rel(k, 'battle')}, played ${r.rows[k].battle.played})` + (r.rows[k].roar ? CLASSES.map((c) => `, ${c} ${r.rows[k][c].db} (${rel(k, c)})`).join('') : '') + `, blast ${r.rows[k].blast.db} (${rel(k, 'blast')}, played ${r.rows[k].blast.played})` + (r.rows[k].hero ? `, hero ${r.rows[k].hero.db}, ui ${r.rows[k].ui.db}` : '')).join(' | ') + ` | hero flat ${r.flat.db}`);
      console.log(`tier ${tier} held sounds`, JSON.stringify(r.held));
      ok(!r.berr, `tier ${tier}: the scripts ran`, r.berr);
      const b = Ks.map((k) => r.rows[k].battle.db), x = Ks.map((k) => r.rows[k].blast.db);
      ok(b[0] > -45 && b[0] > b[1] + 2 && b[1] > b[2] + 2 && b[2] > b[3] + 2 && b[3] > b[4] + 2, `tier ${tier}: the battle gets quieter at every step out (1 > 2 > 5 > 10 > 20 L)`, b);
      for (const k of Object.keys(WANT)) { const d = rel(k, 'battle'); ok(d >= WANT[k][0] && d <= WANT[k][1], `tier ${tier}: the battle at ${DIST[k]} L is ${WANT[k][0]}..${WANT[k][1]} dB under 1 L`, d); }
      for (const c of CLASSES) { const v = ['u1', 'u2', 'u5', 'u10'].map((k) => r.rows[k][c].db), d = Object.keys(WANT_CLASS).map((k) => rel(k, c)), inW = Object.keys(WANT_CLASS).every((k, i) => (k === 'u10' || d[i] >= WANT_CLASS[k][0]) && d[i] <= WANT_CLASS[k][1]);
        ok(v[0] > -60 && v[0] > v[1] + 2 && v[1] > v[2] + 2 && v[2] > v[3] + 2 && inW, `tier ${tier}: ${c} alone falls at every step and keeps to the curve (2 / 5 / 10 L: ${Object.values(WANT_CLASS).map((w) => w.join('..')).join(' / ')} dB)`, { db: v, rel: d }); }
      for (const k of ['u20', 'u100']) { const w = r.rows[k]; ok(w.battle.played === 0 && w.battle.vmax === 0 && w.battle.db < Math.max(-85, w.quiet + 3), `tier ${tier}: the battle at ${DIST[k]} L is cut: no voice, silence`, { played: w.battle.played, vmax: w.battle.vmax, db: w.battle.db, floor: w.quiet }); }
      ok(x[0] >= x[1] && x[1] > x[2] + 2 && x[2] > x[3] + 2 && x[3] > x[4] + 2, `tier ${tier}: the atomic blast gets quieter at every step out (its near zone reaches past 2 L)`, x);
      ok(x[4] > Math.max(-85, r.rows.u20.quiet + 6), `tier ${tier}: the blast (a huge event) keeps a longer reach: still heard at 20 L, where the battle is cut`, { db20: x[4], floor: r.rows.u20.quiet, battle20: b[4] });
      { const w = r.rows.u100; ok(w.blast.db < Math.max(-85, w.quiet + 3), `tier ${tier}: the blast too is cut at 100 L`, { db: w.blast.db, floor: w.quiet }); }
      const hiN = r.rows.u1.battle.hi - b[0], hiF = r.rows.u10.battle.hi - b[3]; ok(hiF < hiN - 3, `tier ${tier}: the far battle is duller (its high band, relative to the whole, is >= 3 dB lower at 10 L than at 1 L)`, { near: +hiN.toFixed(1), far: +hiF.toFixed(1) });
      const h = ['u1', 'u5', 'u100'].map((k) => r.rows[k].hero.db), u = ['u1', 'u5', 'u100'].map((k) => r.rows[k].ui.db);
      ok(Math.max(...h) - Math.min(...h) < 1.5 && Math.max(...u) - Math.min(...u) < 1.5, `tier ${tier}: the hero's own sounds and the interface do not change with the fight's distance`, { hero: h, ui: u });
      ok(Math.abs(h[2] - r.flat.db) < 1.5, `tier ${tier}: the hero's own sounds are within 1.5 dB of the same sounds unplaced (not attenuated)`, { placed: h[2], flat: r.flat.db });
      const Hd = r.held;
      ok(Hd.beamNear.played >= 0 && Hd.beamNear.db > -60 && Hd.beamNear.db - Hd.beamFar.db >= 15, `tier ${tier}: a CPU monster's Heat Ray follows it: >= 15 dB quieter once it has walked from 1.5 L to 10 L`, { near: Hd.beamNear.db, far: Hd.beamFar.db });
      ok(Hd.panNear !== null && Hd.panOther !== null && Hd.panNear * Hd.panOther < 0 && Math.abs(Hd.panOther) > 0.2, `tier ${tier}: the Heat Ray's pan follows the monster to the other side`, { before: Hd.panNear, after: Hd.panOther });
      ok(Hd.beamGone && Hd.beamAfter < Math.max(-85, Hd.floor + 3), `tier ${tier}: the Heat Ray stops when the monster's beam ends without a stop call (knocked down)`, { gone: Hd.beamGone, db: Hd.beamAfter, floor: Hd.floor });
      { const w = Hd.walk || [], dW = w.slice(1).map((v, i) => +(v - w[i]).toFixed(1)); ok(w.length === 17 && w[0] > -60 && dW.every((d) => d <= 0.4 && d >= -3) && w[0] - w[16] >= 5, `tier ${tier}: a steady sound walking out from 1 to 2.6 L (from the main to the far path) falls smoothly: never up, no step over 3 dB`, { db: w, steps: dW }); }
      ok(Hd.airNear.db > -60 && Hd.airPanA !== null && Hd.airPanB !== null && Hd.airPanA * Hd.airPanB < 0 && Math.abs(Hd.airPanB) > 0.2 && Hd.airNear.db - Hd.airFar.db >= 6, `tier ${tier}: the air-raid siren follows the listener (pan flips when it turns round, >= 6 dB down 10 L away)`, { near: Hd.airNear.db, far: Hd.airFar.db, pan: [Hd.airPanA, Hd.airPanB] });
      { const pk = Math.max(...Ks.flatMap((k) => Object.values(r.rows[k]).filter((v) => v && typeof v === 'object' && 'pk' in v).map((v) => v.pk)), r.flat.pk); ok(pk < 0.98, `tier ${tier}: no window's peak at the master reaches 0.98 (the limiter's ceiling)`, pk); }
      ok(Hd.chgNear.db > -60 && Hd.chgNear.db - Hd.chgFar.db >= 8 && Hd.chgGone && Hd.chgAfter < Math.max(-85, Hd.floor + 3), `tier ${tier}: the atomic charge follows its monster (>= 8 dB down from 1.5 L to 12 L) and stops when the charge is lost`, { near: Hd.chgNear.db, far: Hd.chgFar.db, gone: Hd.chgGone, after: Hd.chgAfter });
    }
    console.log(fails ? 'RESULT ' + fails + ' failed' : 'RESULT all passed');
  } catch (e) { console.log('FAIL', e.message.slice(0, 1500)); }
  console.log('errs', JSON.stringify(t.errs.slice(0, 12)));
  await t.stop(); process.exit(0);
})();
