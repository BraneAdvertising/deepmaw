// The home seam (tier 3 CONTINENTS -> tier 4 SOLAR SYSTEM, js/tiers/space.js homeSeam): Free Play from tier 3, the hero grown through the globe wrap into space.
// Checks: the swap happens; what stands on the lands (the tier-3 instance batches) rides along on the home planet instead of vanishing in the swap frame;
// the solar system's things, dissolved in over the seam, are fully there by its end; no shader program is linked in the swap frame (the carried materials were compiled against the solar system's lights during the pregen); no page errors.
// Usage: node tools/test/seam.js   (Q=low|medium, SHOT=1 saves out/seam_pre.png / out/seam_post.png)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
(async () => {
  const t = await H.start({ title: false, device: 'desktop', viewport: { width: 640, height: 360 } }); const pg = t.page; let ok = true;
  const fail = (m) => { ok = false; console.log('FAIL', m); };
  try {
    await t.load('?seed=7&q=' + (process.env.Q || 'low')); await t.manual();
    await pg.evaluate(async () => {
      const g = window.__dm; window.U = await import('./js/util.js'); window.KN = (await import('./js/kinds.js')).KINDS;
      await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: true, startR: 3, growth: 1, hero: 'deepmaw', rivals: [{ pal: 'magmaw', diff: 'easy' }], reach: 'cosmos', startTier: 3 }, () => {});
      g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false;
      window.__X = { TS: performance.now() }; g.lastTs = window.__X.TS; g.lastRaf = window.__X.TS; if (g.hzProbe) g.hzProbe.done = true;
      window.__fr = (n, R) => { const g = window.__dm, P = g.player; for (let k = 0; k < n; k++) { if (R && g.tier === 3 && P.R < R) { P.mass = P.massTarget = window.U.rToMass(R); P.R = R; } P.invuln = 5; /* the rival grows along: forced growth alone leaves it 24 times smaller, which ends the match in the swap frame ("You outgrew every rival"), and the end screen then came sooner or later by the speed of the machine */ for (const m of g.monsters) if (m !== P && g.tier === 3 && m.R < 0.5 * P.R) { m.R = 0.5 * P.R; m.mass = m.massTarget = window.U.rToMass(m.R); m.invuln = 5; } window.__X.TS += 33; g.frame(window.__X.TS); } };
    });
    // the pregen of the solar system (sliced, as in a real game: its warm stage compiles the carried materials)
    let w = 0; for (; w < 400; w++) if (await pg.evaluate(() => { const g = window.__dm; if (g.scale.pre && g.scale.pre.done) return true; window.__fr(10, 3.3); return false; })) break;
    console.log('pregen frames', w * 10);
    let pre = null, post = null, lastA = null;
    for (let i = 0; i < 160; i++) {
      const r = await pg.evaluate((i) => {
        const g = window.__dm, R = Math.min(31, 3.3 + i * 0.35), t0 = g.tier, p0 = g.renderer.info.programs.length;
        const t3 = () => { let n = 0; for (const k in window.KN) { const K = window.KN[k]; if (K.tier === 3 && K.batch) n += K.batch.list.length; } return n; };
        const n3 = t3(); window.__fr(1, R);
        const res = { tier: g.tier, R: +g.player.R.toFixed(2), progs: g.renderer.info.programs.length, dProgs: g.renderer.info.programs.length - p0, n3 };
        const pk = t0 === 3 && g.scale.pre && g.scale.pre.pack, S = pk && pk.seam; if (S && S.state && pk.ents) { res.a = +S.state.a.toFixed(3); res.fo = +pk.ents.propMat.opacity.toFixed(3); }
        if (t0 === 3 && g.tier === 4) { const h = g.world.home; let inst = 0; if (h && h.group) h.group.traverse((o) => { if (o.isInstancedMesh && o.visible) inst += o.count; }); res.swap = true; res.homeInst = inst; res.homeOk = !!(h && !h.dead); }
        return res;
      }, i);
      if (r.swap) { post = r; console.log('swap', JSON.stringify(r), 'before', JSON.stringify(pre)); if (process.env.SHOT) await t.shot('seam_post'); break; }
      if (r.a > 0.95) lastA = r;
      pre = r; if (i % 20 === 0) console.log(i, JSON.stringify(r));
      if (process.env.SHOT && r.R > 30) await t.shot('seam_pre');
      for (let k = 0; k < 3; k++) await pg.evaluate((R) => window.__fr(1, R), Math.min(31, 3.3 + i * 0.35));
    }
    if (!post) fail('no swap into the solar system');
    else {
      if (!post.homeOk) fail('the home planet is gone after the swap');
      if (!(post.homeInst >= 0.5 * pre.n3)) fail(`land features dropped at the swap: ${pre.n3} tier-3 instances before, ${post.homeInst} on the home planet after`);
      if (!lastA) fail('the seam never got near its end before the swap'); else if (lastA.fo < 0.99) fail(`the solar system's things are still faded out at the end of the seam (a ${lastA.a}, opacity ${lastA.fo})`);
      if (post.dProgs > 0) fail(`${post.dProgs} shader programs linked in the swap frame`);
    }
    for (let i = 0; i < 6; i++) await pg.evaluate(() => window.__fr(10));
    const st = await pg.evaluate(() => ({ tier: window.__dm.tier, st: window.__dm.state, ended: !!window.__dm.ended, rival: +(Math.max(0, ...window.__dm.monsters.filter((m) => m !== window.__dm.player && m.alive).map((m) => m.R / window.__dm.player.R))).toFixed(2) }));
    console.log('after', JSON.stringify(st)); if (st.tier !== 4 || st.st !== 'play' || st.ended) fail('after the swap: ' + JSON.stringify(st));
    console.log(ok ? 'PASS seam' : 'FAIL seam');
  } catch (e) { console.log('FAIL', e.message.slice(0, 1500)); }
  finally { console.log('errs', JSON.stringify(t.errs.slice(0, 12))); await t.stop(); }
})();
