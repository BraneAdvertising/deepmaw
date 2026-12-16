// nearest-edible bot. TIER=start tier, CROSS=1 continue through swaps until tier END, RIV=number of rivals, MAXT sim seconds per tier
const L = require('./lib.js'); const TIER = +(process.env.TIER || 1), END = +(process.env.END || TIER), RIV = +(process.env.RIV || 0), MAXT = +(process.env.MAXT || 900), GREED = +(process.env.GREED || 0.15);
const MARKS = [2, 2.8, 4, 5.6, 8, 11, 16, 22, 30];
(async () => { const rv = [{ pal: 'gormaul', diff: 'hard', growth: 1.1 }, { pal: 'skritch', diff: 'normal', growth: 1.15 }].slice(0, RIV);
  const t = await L.open({ tier: TIER, rivals: rv, seed: +(process.env.SEED || 7), reach: END >= 3 ? 'cosmos' : 'planet' }); const pg = t.page; try {
  if (process.env.SPREAD) await pg.evaluate((d) => { const g = window.__dm, P = g.player; g.monsters.filter((m) => m !== P).forEach((m, i) => { const a = 2 + i * 1.9; m.x = P.x + Math.sin(a) * d * P.R; m.z = P.z + Math.cos(a) * d * P.R; }); }, +process.env.SPREAD);
  for (let T = TIER; T <= END; T++) {
    console.log('counts', JSON.stringify(await pg.evaluate(() => { const c = window.__counts(); delete c.byKind; return c; })));
    let acc = 0, r;
    for (;;) { r = await pg.evaluate(({ T, MARKS, left, GREED }) => { const g = window.__dm; if (g.tier !== T) return { skip: g.tier }; const r = window.__bot({ maxT: Math.min(60, left), until: T < 3 ? 0 : 30, tier: T, cross: false, marks: MARKS.filter((m) => m > g.player.R), greed: GREED }); r.riv = g.monsters.filter((m) => m !== g.player).map((m) => +m.R.toFixed(2) + (m.alive ? '' : 'x') + (m.brain && m.brain.goal ? ':' + m.brain.goal.kind : '') + '@' + Math.round(Math.hypot(m.x, m.z))); return r; }, { T, MARKS, left: MAXT - acc, GREED });
      if (r.skip !== undefined) break; acc += r.t; console.log(`T${T} +${acc}s R ${r.R} tier ${r.tier} pos ${r.pos} pct ${r.pct} marks ${JSON.stringify(r.marks.map((m) => [m[0], m[1] + acc - r.t, m[3]]))} stall ${JSON.stringify(r.stall)} riv ${JSON.stringify(r.riv)} ${r.err ? 'ERR ' + r.err : ''} ${r.bb.length ? 'BB ' + JSON.stringify(r.bb) : ''}`);
      if (r.err || r.tier !== T || acc >= MAXT || (T >= 3 && r.R >= 30) || r.stall.some((s) => s[0] === 'NOFOOD')) break; }
    console.log(`== tier ${T} finished at ${acc}s: R ${r.R} tier ${r.tier}`, r.log || '');
    if ((await pg.evaluate(() => window.__dm.tier)) === T) break;
  }
} catch (e) { console.log('EXC', String(e && e.stack || e).slice(0, 800)); } finally { console.log('errs', JSON.stringify(t.errs.slice(0, 6)).slice(0, 1200)); await t.stop(); console.log('done'); } })();
