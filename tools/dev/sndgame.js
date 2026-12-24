// What the sound engine makes of real places in the running game: node tools/dev/sndgame.js  -> per place: the numbers of sndPlace, the loops alive, heat of the score, errors, cost of a tick of airTick + score on the main thread
const H = require('../test/h.js');
(async () => {
  const t = await H.start({ viewport: { width: 480, height: 270 } }), pg = t.page;
  try {
    await t.load('?seed=7&q=low'); await pg.mouse.click(200, 130); await t.manual(); await pg.evaluate(() => { window.__dm.audio.init(); });
    for (const [n, o] of Object.entries({ start: { R: 1.1 }, town20: { R: 20 }, night: { R: 2, mood: 'night' }, fight: { R: 8, riv: 1 }, sea: { R: 3, sea: 1 }, isles: { R: 3, tier: 1 }, solar: { R: 3, tier: 4 } }).filter(([k]) => !process.argv[2] || process.argv[2].split(',').includes(k))) {
      const r = await pg.evaluate(async (o) => {
        const g = window.__dm, A = g.audio; await g.build({ mode: 'free', seed: 7, mood: o.mood || 'day', size: 1, density: 1, timer: 0, military: !!o.riv, startR: o.tier ? 1.4 : o.R, growth: 1, hero: 'deepmaw', rivals: o.riv ? [{ pal: 'gormaul', diff: 'hard' }] : [], reach: 'cosmos', startTier: o.tier || 0 }, () => {}); g.begin(); g.paused = false; const P = g.player; let hot = 0;
        if (o.sea) { const w = g.world; for (let a = 0; a < 400; a++) { const x = Math.cos(a) * (900 + a), z = Math.sin(a) * (900 + a); if (w.heightAt(x, z) < -14) { P.x = x; P.z = z; break; } } }
        const log = []; for (let i = 0; i < 90; i++) { if (o.sea) g.keys.ControlLeft = g.keys.KeyC = true; if (o.riv && i % 6 === 0) { const m = g.monsters.find((q) => q !== P); if (m) { m.x = P.x + 2.5 * P.R; m.z = P.z; g.sfx('hit', P.x, P.z, 1, P.R); } } g.step(1 / 30); if (i % 15 === 0) g.render(1 / 30); hot = Math.max(hot, A.heat || 0); await new Promise((q) => setTimeout(q, 25)); }
        const a = A.air, t0 = performance.now(); for (let i = 0; i < 400; i++) { A.airTick(g, P, 1 / 60); A.score(P, g.tier, false); } const ms = (performance.now() - t0) / 400;
        return { R: +P.R.toFixed(1), tier: g.tier, camY: +g.camera.position.y.toFixed(1), under: a.under, street: +a.street.toFixed(2), town: +a.town.toFixed(2), shore: +a.shore.toFixed(2), high: +a.high.toFixed(2), night: a.night, loops: A.loopKeys().join(' '), heat: +hot.toFixed(2), danger: +A._sc.danger.toFixed(2), trk: A.trkOn, notes: A.layCount || 0, err: A.stats.errors, unknown: A.stats.unknown, ms: +ms.toFixed(4) };
      }, o); console.log(n.padEnd(7), JSON.stringify(r)); }
    console.log('errs', JSON.stringify(t.errs), JSON.stringify(t.warns.filter((w) => /audio/.test(w)).slice(0, 4)));
  } catch (e) { console.log('crashed', e.message.slice(0, 400)); } finally { await t.stop(); }
})();
