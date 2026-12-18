// RESTART_CHUNKS: chunks shed at a knock-down, then the game restarts (new world, new Entities) before they expire. The old run's chunks used to be
// removed from the NEW world's instance lists ("Cannot set properties of undefined (setting 'slot')" every second, then 'size' in Entities.cull every
// frame: a frozen game, player diagnostics, story:fission). Checks: no errors, every batch list without holes, world lists emptied by the restart.
// Prints PASS / FAIL lines and 'errs [...]'. Usage: node tools/test/restart_chunks.js
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
(async () => { const t = await H.start({ device: 'desktop', viewport: { width: 640, height: 360 } }); let bad = 0; const ck = (name, ok, v) => { if (!ok) bad++; console.log((ok ? 'PASS ' : 'FAIL ') + name, JSON.stringify(v)); };
  try {
    await t.load('?seed=7&q=low&kaiju=0'); await t.manual();
    const o = await t.page.evaluate(async () => {
      const g = window.__dm, C = await import('./js/combat_core.js'), KD = await import('./js/kinds.js'); g.raf = () => {}; const errs = [];
      const cfg = (seed) => ({ mode: 'free', seed, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: 20, growth: 0, hero: 'deepmaw', rivals: [{ pal: 'ferrox', R: 20 }] });
      const run = (n) => { for (let i = 0; i < n; i++) { try { g.step(1 / 30); } catch (e) { errs.push('step ' + e.message); } try { g.prepareView && g.prepareView(); } catch (e) { errs.push('view ' + e.message); } } };
      const holes = () => { let h = 0; for (const k of Object.values(KD.KINDS)) { const b = k.batch; if (b && b.list) for (let i = 0; i < b.list.length; i++) if (!b.list[i] || b.list[i].slot !== i) h++; } return h; };
      await g.build(cfg(7), () => {}); g.begin(); g.paused = false; g.player.intro = 0; run(10);
      const P = g.player; C.knockDown(P, null, 0); P.downed = 0; C.knockDown(P, null, 0); run(240); const landed = (g._chunks || []).filter((e) => e.alive && !e.phys).length;
      for (const e of g._chunks || []) e.oldRun = 1; const before = { chunks: (g._chunks || []).filter((e) => e.alive).length, ents: g.ents };
      await g.build(cfg(8), () => {}); g.begin(); g.paused = false; g.player.intro = 0;   /* restart into a new world */
      const newEnts = g.ents !== before.ents; run(10); const P2 = g.player; P2.mass = P2.massTarget = P2.mass * 1.5; C.knockDown(P2, null, 0); run(240);   /* the new run sheds its own chunks (fewer slots than the old run's) */
      g.t += 60; run(90);   /* past chunkLife: the old chunks would expire now */
      return { landed, chunksBefore: before.chunks, newEnts, after: (g._chunks || []).filter((e) => e.oldRun).length, newChunks: (g._chunks || []).length, holes: holes(), hasBatches: Object.values(KD.KINDS).some((k) => k.batch && k.batch.list.length), errs: errs.slice(0, 6), nerr: errs.length };
    });
    ck("chunks were shed and landed before the restart", o.chunksBefore > 0 && o.landed > 0, [o.chunksBefore, o.landed]);
    ck('the restart made a new Entities', o.newEnts, o.newEnts);
    ck('no errors after the restart', o.nerr === 0, o.errs);
    ck('instance lists without holes', o.holes === 0, [o.holes, o.hasBatches]);
    ck('no old-run chunk left in the list', o.after === 0, [o.after, o.newChunks]);
  } catch (e) { bad++; console.log('FAIL exception', e.message); }
  console.log('errs', JSON.stringify((t.errs || []).slice(0, 12))); await t.stop(); console.log(bad ? 'FAIL restart_chunks' : 'PASS restart_chunks'); process.exit(bad ? 1 : 0);
})();
