// static census of a tier, direct start. TIER=1|2|3
const L = require('./lib.js'); const TIER = +(process.env.TIER || 1);
(async () => { const t = await L.open({ tier: TIER, rivals: [] }); const pg = t.page; try {
  const c = await pg.evaluate(() => window.__counts()); console.log('counts', JSON.stringify(c));
  const P = await pg.evaluate(() => { const P = window.__dm.player; return [P.x, P.z, P.R]; }); console.log('hero', P);
  const pts = L.PTS(c.limit); pts[0] = [P[0], P[1]];
  L.table(await pg.evaluate(({ Rs, pts }) => window.__census(Rs, pts), { Rs: L.RS, pts }));
} catch (e) { console.log('EXC', String(e && e.stack || e).slice(0, 800)); } finally { console.log('errs', JSON.stringify(t.errs.slice(0, 6)).slice(0, 1200)); await t.stop(); console.log('done'); } })();
