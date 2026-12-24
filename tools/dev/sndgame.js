// What the sound engine makes of real places in the running game: node tools/dev/sndgame.js  -> per place: the numbers of sndPlace, the loops alive, heat of the score, errors, cost of a tick of airTick + score on the main thread
const H = require('../test/h.js');
(async () => {
  const t = await H.start({ viewport: { width: 480, height: 270 } }), pg = t.page;
  try {
    await t.load('?seed=7&q=low'); await pg.mouse.click(200, 130); await t.manual(); await pg.evaluate(() => { window.__dm.audio.init(); });
    for (const [n, o] of Object.entries({ start: { R: 1.1 }, town20: { R: 20 }, night: { R: 2, mood: 'night' }, fight: { R: 8, riv: 1 }, sea: { R: 3, sea: 1 }, street: { R: 1.5, street: 1 }, street20: { R: 20, street: 1 }, isles: { R: 3, tier: 1 }, solar: { R: 3, tier: 4 } }).filter(([k]) => !process.argv[2] || process.argv[2].split(',').includes(k))) {
      const r = await pg.evaluate(async (o) => {
        const g = window.__dm, A = g.audio; await g.build({ mode: 'free', seed: 7, mood: o.mood || 'day', size: 1, density: 1, timer: 0, military: !!o.riv, startR: o.tier ? 1.4 : o.R, growth: 1, hero: 'deepmaw', rivals: o.riv ? [{ pal: 'gormaul', diff: 'hard' }] : [], reach: 'cosmos', startTier: o.tier || 0 }, () => {}); g.begin(); g.paused = false; const P = g.player; let hot = 0;
        if (o.sea) { const w = g.world; for (let a = 0; a < 400; a++) { const x = Math.cos(a) * (900 + a), z = Math.sin(a) * (900 + a); if (w.heightAt(x, z) < -14) { P.x = x; P.z = z; break; } } }
        if (o.street) { let best = null, bs = -1; const S = new Set(); for (const a of g.city.bgrid.values()) for (const b of a) S.add(b); for (const b of S) { const x = b.x1 + 5 + o.R, z = (b.z0 + b.z1) / 2; let n = 0; for (const c of S) if (c.topY - c.baseY > 25 && Math.hypot((c.x0 + c.x1) / 2 - x, (c.z0 + c.z1) / 2 - z) < 60) n++; const hit = [...S].some((c) => x > c.x0 - 1 && x < c.x1 + 1 && z > c.z0 - 1 && z < c.z1 + 1); if (!hit && n > bs) { bs = n; best = [x, z]; } } P.x = best[0]; P.z = best[1]; P.y = g.world.heightAt(P.x, P.z); g.camYaw = 0; }
        const log = []; const NF = o.sea ? 260 : 90; for (let i = 0; i < NF; i++) { if (o.sea) { if (i === 120 && g.swim.input) g.swim.input.press(); g.keys.KeyC = i > 130; if (i > 130) g.camPitch = 0.1; } if (i === NF - 1) g.keys.KeyC = false; if (o.riv && i % 6 === 0) { const m = g.monsters.find((q) => q !== P); if (m) { m.x = P.x + 2.5 * P.R; m.z = P.z; g.sfx('hit', P.x, P.z, 1, P.R); } } g.step(1 / 30); if (i % 15 === 0) g.render(1 / 30); hot = Math.max(hot, A.heat || 0); await new Promise((q) => setTimeout(q, 25)); }
        const a = A.air, t0 = performance.now(); for (let i = 0; i < 400; i++) { A.airTick(g, P, 1 / 60); A.score(P, g.tier, false); } const ms = (performance.now() - t0) / 400;
        return { swim: P.swim && [P.swim.on, P.swim.dive, +P.y.toFixed(1)], lens: Math.round(A.lensF.frequency.value), R: +P.R.toFixed(1), tier: g.tier, camY: +g.camera.position.y.toFixed(1), under: a.under, street: +a.street.toFixed(2), town: +a.town.toFixed(2), shore: +a.shore.toFixed(2), high: +a.high.toFixed(2), night: a.night, loops: A.loopKeys().join(' '), heat: +hot.toFixed(2), danger: +A._sc.danger.toFixed(2), trk: A.trkOn, notes: A.layCount || 0, err: A.stats.errors, unknown: A.stats.unknown, ms: +ms.toFixed(4) };
      }, o); console.log(n.padEnd(7), JSON.stringify(r)); }
    console.log('errs', JSON.stringify(t.errs), JSON.stringify(t.warns.filter((w) => /audio/.test(w)).slice(0, 4)));
  } catch (e) { console.log('crashed', e.message.slice(0, 400)); } finally { await t.stop(); }
})();
