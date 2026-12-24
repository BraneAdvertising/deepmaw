const L = require('./cine_lib.js');
(async () => { const t = await L.H.start({ device: process.env.DEV || 'desktop' }); const p = t.page;
  try {
  await t.load('?seed=7'); await L.startMode(p, 'duel');
  const a = await p.evaluate(() => { endIntro(); const P = g.player, O = g.monsters[1]; g.elapsed = 1e4; O.brain = null; setR(6, P); setR(3, O); O.x = P.x + Math.sin(P.yaw) * 7; O.z = P.z + Math.cos(P.yaw) * 7; O.y = P.y; steps(5); g.swallow(P, O); steps(1); return { pre: cst(), alive: O.alive, ended: g.ended }; });
  console.log('swallow', JSON.stringify(a));
  const log = await L.film(p, 'duel', 12, [0.5, 1.5, 2.4, 3.2, 4.5, 6.0, 7.5, 9.0, 11.0]);
  for (const l of log) console.log(JSON.stringify(l));
  { const z = log[log.length - 1][1], good = !a.alive && z.ended && z.state === 'end' && z.title === 'VICTORY' && !z.endHidden; console.log((good ? 'PASS' : 'FAIL') + ' the rival is swallowed, the match ends and the victory screen is up', JSON.stringify(z)); }
  console.log('cinelog', JSON.stringify(await p.evaluate(() => g.cine.log.slice(-12))));
  } catch (e) { console.log('FAIL exception', e.message); }
  console.log('errs', JSON.stringify(t.errs.slice(0, 8))); await t.stop(); })();
