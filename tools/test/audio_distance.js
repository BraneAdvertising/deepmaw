// AUDIO DISTANCE: the sound of a fight far away gets quieter and duller the farther away it is, and is not played at all past the cutoff (player report:
// "If I am far away from the action among the other monsters, the sound of their battle should be quieter and quieter").
// Free Play with two CPU rivals (GORMAUL, FERROX). The world is not stepped while it measures (nothing else makes a sound); the camera is placed by the game's own
// chase camera and the listener set by the game's own code (Game.listen). The SAME scripted battle (roars, steps, hits, bites, a grab, the Heat Ray, collapses, explosions,
// crowd screams, a siren, shells and missiles, each with the arguments the game passes: every call goes through g.sfx / the game's breath routing with the rivals as the source) and the SAME atomic blast
// (charge, laser, boom) are played with the two rivals near, mid, far and very far from the hero, at two tiers (0 the city, 2 the archipelago).
// An AudioWorklet taps the master output (what the speakers get) and integrates the energy of each window: the levels are printed in dB (RMS over the window).
// Checks: the level falls at every step out; by "far" it is at least 18 dB under "near"; past the cutoff nothing is played (no voice is opened, the output is silent);
// the far battle is duller (its high band falls faster than the whole); the hero's own sounds and the interface are as loud wherever the fight is, and the hero's own
// sounds are within 1.5 dB of the same sounds played flat (no position).
// Usage: node tools/test/audio_distance.js   (TIERS=0,2 by default)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
const TAP = `class Tap extends AudioWorkletProcessor { constructor(){ super(); this.z(); this.hp = [0, 0]; this.port.onmessage = (e) => { if (e.data === 'get') this.port.postMessage({ ss: this.ss, hs: this.hs, n: this.n, pk: this.pk }); else this.z(); }; }
  z(){ this.pk = 0; this.ss = 0; this.hs = 0; this.n = 0; }
  process(ins){ const i = ins[0]; if (i && i.length) { for (let c = 0; c < i.length && c < 2; c++) { const ch = i[c]; let y = this.hp[c], xp = this.xp ? this.xp[c] : 0; for (let k = 0; k < ch.length; k++) { const x = ch[k]; if (!(x === x)) continue; const a = x < 0 ? -x : x; if (a > this.pk) this.pk = a; this.ss += x * x; y = 0.84 * (y + x - xp); xp = x; this.hs += y * y; } this.hp[c] = y; (this.xp || (this.xp = [0, 0]))[c] = xp; } this.n += i[0].length * Math.min(2, i.length); } else this.n += 256; return true; } }
  registerProcessor('dm-dtap', Tap);`;
const DIST = { near: 3, mid: 20, far: 80, veryfar: 600 };   /* the fight's distance from the hero, in hero radii */
(async () => {
  const t = await H.start({ viewport: { width: 640, height: 360 } }); const pg = t.page; let fails = 0; const rows = [];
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
      await pg.waitForFunction(() => { const S = window.__dm.audio.smp || {}; return ['stomp', 'growl', 'atomic', 'nuke_ex1', 'nuke_ex2', 'nuke_charge', 'nuke_laser', 'ape_roar_l1', 'ape_roar_m1', 'bot_step_m', 'bot_hurt', 'crumble', 'grab', 'laser_init'].every((n) => S[n]); }, null, { timeout: 60000 }).catch(() => console.log('note: not all samples loaded'));
      const r = await pg.evaluate(async ({ DIST }) => {
        const g = window.__dm, au = g.audio, P = g.player, [A, B] = g.monsters.filter((m) => m !== P), U = window.U, sleep = (ms) => new Promise((r) => setTimeout(r, ms));
        const setR = (R0, m) => { m.mass = U.rToMass(R0); m.massTarget = m.mass; m.R = R0; m.peakR = Math.max(m.peakR || 0, R0); };
        const R = g.tier ? 3 : 4; for (const m of g.monsters) { setR(R, m); m.brain = null; m.in.x = m.in.z = 0; m.in.breath = false; m.breathOn = false; m.invuln = 1e6; }
        au.stopScore(); if (au.stopLoops) au.stopLoops(); g.camDist = 0; for (let i = 0; i < 90; i++) g.updateCamera(1 / 30);
        const listen = () => { if (g.listen) g.listen(P); else au.setListener(g.camera.position.x, g.camera.position.z, g.camYaw, g.camera.position.y * 0.05 + P.R * 0.5); };
        listen(); await sleep(3500);   /* the intro's sounds and the leased loops die away */
        let seed = 1; const rnd0 = Math.random, seeded = () => { seed = (seed * 16807) % 2147483647; return (seed - 1) / 2147483646; };
        const win = async (ms, fn) => { await window.__get(); window.__tap.port.postMessage('z'); const p0 = au.stats.played, v0 = au.vl.length; let vmax = 0; seed = 7; Math.random = seeded; const T = []; try { await fn(T); } finally { Math.random = rnd0; }
          const t0 = performance.now(); while (performance.now() - t0 < ms) { vmax = Math.max(vmax, au.vl.length - v0); await sleep(30); } for (const id of T) clearTimeout(id); const e = await window.__get();
          return { db: +(10 * Math.log10(e.ss / Math.max(1, e.n) + 1e-14)).toFixed(1), hi: +(10 * Math.log10(e.hs / Math.max(1, e.n) + 1e-14)).toFixed(1), pk: +e.pk.toFixed(3), played: au.stats.played - p0, vmax }; };
        const at = (T, ms, f) => T.push(setTimeout(() => { Math.random = seeded; try { f(); } catch (e) { window.__berr = String(e); } finally { Math.random = rnd0; } }, ms));
        // the fight: A and B face each other 2 R apart, at distance D from the hero, off to the side of the camera's view (so the pan works too)
        const place = (D) => { const a = g.camYaw + 0.6, cx = P.x + Math.sin(a) * D, cz = P.z + Math.cos(a) * D; A.x = cx - R; A.z = cz; B.x = cx + R; B.z = cz; for (const m of [A, B]) m.y = P.y; };
        const battle = (T) => {
          for (let k = 0; k < 8; k++) { at(T, 80 + k * 460, () => g.sfx('step', A.x, A.z, Math.min(1, A.R / 25 + 0.1), A.R, A)); at(T, 300 + k * 470, () => g.sfx('step', B.x, B.z, Math.min(1, B.R / 25 + 0.1), B.R, B)); }
          at(T, 100, () => g.sfx('roar', A.x, A.z, 1, A.R, A)); at(T, 1700, () => g.sfx('roar', B.x, B.z, 1, B.R, B));
          at(T, 700, () => g.sfx('hit', B.x, B.z, 1, A.R)); at(T, 760, () => g.sfx('hurt', B.x, B.z, 0.8, B.R, B)); at(T, 1300, () => g.sfx('bite', A.x, A.z, 0.7, A.R, A)); at(T, 1340, () => g.sfx('chomp', B.x, B.z, 1, A.R));
          at(T, 2100, () => g.sfx('grab', B.x, B.z, 0.8, A.R, A)); at(T, 2300, () => g.sfx('thud', B.x, B.z, 1, B.R)); at(T, 2500, () => g.sfx('quake', B.x, B.z, 1, B.R));
          at(T, 900, () => g.sndBeam(A, true)); at(T, 2300, () => g.sndBeam(A, false));
          at(T, 1100, () => g.sfx('collapse', A.x - 3 * R, A.z + 2 * R, 0.8)); at(T, 1500, () => g.sfx('explode', B.x + 2 * R, B.z, 0.8, Math.max(1, 0.4 * R))); at(T, 2700, () => g.sfx('crumble', A.x, A.z - 2 * R, 0.6)); at(T, 3000, () => g.sfx('debris', A.x, A.z, 0.8, 1));
          at(T, 600, () => g.sfx('scream', A.x + R, A.z + 3 * R, 0.9, 1)); at(T, 1900, () => g.sfx('siren', B.x, B.z + 4 * R, 0.8, 1)); at(T, 2000, () => g.sfx('shell', B.x, B.z, 1, 1)); at(T, 2900, () => g.sfx('missile', A.x, A.z, 1, 1));
        };
        const blast = (T) => { at(T, 50, () => g.sndCharge(A, true, 1.2)); at(T, 1250, () => { g.sndCharge(A, false); g.sndLaser(A); }); at(T, 1600, () => { if (!au.nukeBoom(B.x, B.z, 4 * R)) { au.play('explode', B.x, B.z, 1, 2 * R); } }); };
        const out = { tier: g.tier, R, cam: +g.camDist.toFixed(1), rows: {} };
        for (const [k, D] of Object.entries(DIST)) {
          place(D * R); listen(); await sleep(400);
          await sleep(2500); const row = (out.rows[k] = { D: D * R, quiet: (await win(1000, () => {})).db });   /* the floor: what is left of the last window's tails */
          row.battle = await win(5600, battle); await sleep(300); row.blast = await win(6500, blast); await sleep(300);
          // the hero's own sounds and the interface, with the fight at this distance
          row.hero = await win(3200, (T) => { at(T, 20, () => g.sfx('roar', P.x, P.z, 1, P.R, P)); at(T, 900, () => g.sfx('bite', P.x, P.z, 0.7, P.R, P)); at(T, 1300, () => g.sfx('step', P.x, P.z, 1, P.R, P)); at(T, 1700, () => g.sfx('hit', P.x, P.z, 1, P.R)); });
          row.ui = await win(1600, (T) => { at(T, 20, () => au.play('ui', null, null, 1)); at(T, 300, () => au.feel('combo', 2)); at(T, 900, () => au.play('pvp', null, null, 1)); });
          await sleep(300);
        }
        out.flat = await win(3200, (T) => { at(T, 20, () => g.sfx('roar', null, null, 1, P.R, P)); at(T, 900, () => g.sfx('bite', null, null, 0.7, P.R, P)); at(T, 1300, () => g.sfx('step', null, null, 1, P.R, P)); at(T, 1700, () => g.sfx('hit', null, null, 1, P.R)); });
        out.berr = window.__berr || null; out.stats = au.stats; return out;
      }, { DIST });
      console.log('tier ' + tier + ' (hero R ' + r.R + ', camera ' + r.cam + ')', JSON.stringify(r));
      const L = Object.keys(DIST), b = L.map((k) => r.rows[k].battle.db), x = L.map((k) => r.rows[k].blast.db), h = L.map((k) => r.rows[k].hero.db), u = L.map((k) => r.rows[k].ui.db);
      console.log(`tier ${tier} dB (RMS at the master over the window)   ` + L.map((k, i) => `${k} ${(DIST[k])}R: battle ${b[i]} (hi ${r.rows[k].battle.hi}, played ${r.rows[k].battle.played}), blast ${x[i]}, hero ${h[i]}, ui ${u[i]}`).join(' | ') + ` | hero flat ${r.flat.db}`);
      rows.push({ tier, b, x, h, u });
      ok(!r.berr, `tier ${tier}: the battle script ran`, r.berr);
      ok(b[0] > -45 && b[0] > b[1] + 2 && b[1] > b[2] + 2 && b[2] > b[3] + 2, `tier ${tier}: the battle gets quieter at every step out (near > mid > far > very far)`, b);
      ok(x[0] > x[1] + 2 && x[1] > x[2] + 2 && x[2] > x[3] + 2, `tier ${tier}: the atomic blast gets quieter at every step out`, x);
      ok(b[0] - b[2] >= 18 && x[0] - x[2] >= 12, `tier ${tier}: by "far" (${DIST.far} R) the battle is >= 18 dB and the blast >= 12 dB under "near"`, { battle: +(b[0] - b[2]).toFixed(1), blast: +(x[0] - x[2]).toFixed(1) });
      const vf = r.rows.veryfar; ok(vf.battle.played === 0 && vf.battle.vmax === 0 && vf.battle.db < Math.max(-85, vf.quiet + 3) && vf.blast.db < Math.max(-85, vf.quiet + 3), `tier ${tier}: past the cutoff (${DIST.veryfar} R) nothing is played: no voice, silence`, { played: vf.battle.played, vmax: vf.battle.vmax, db: vf.battle.db, blast: vf.blast.db, floor: vf.quiet });
      const hiN = r.rows.near.battle.hi - b[0], hiF = r.rows.far.battle.hi - b[2]; ok(hiF < hiN - 3, `tier ${tier}: the far battle is duller (its high band, relative to the whole, is >= 3 dB lower than near)`, { near: +hiN.toFixed(1), far: +hiF.toFixed(1) });
      ok(Math.max(...h) - Math.min(...h) < 1.5 && Math.max(...u) - Math.min(...u) < 1.5, `tier ${tier}: the hero's own sounds and the interface do not change with the fight's distance`, { hero: h, ui: u });
      ok(Math.abs(h[3] - r.flat.db) < 1.5, `tier ${tier}: the hero's own sounds are within 1.5 dB of the same sounds unplaced (not attenuated)`, { placed: h[3], flat: r.flat.db });
    }
    console.log(fails ? 'RESULT ' + fails + ' failed' : 'RESULT all passed');
  } catch (e) { console.log('FAIL', e.message.slice(0, 1500)); }
  console.log('errs', JSON.stringify(t.errs.slice(0, 12)));
  await t.stop(); process.exit(0);
})();
