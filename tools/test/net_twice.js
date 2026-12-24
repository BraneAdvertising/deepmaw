// ONLINE, four matches in a row with the same friend and code, two browsers: duel, duel, duel with the friend as host, Survive together. What the friend reported at the end of one match may not reach the next:
// it fed the friend all it had eaten before, made its first blows count for nothing, and stopped the host's world for good when a Survive together came after a duel. No pictures, about three minutes.
const N = require('./netlib.js'), P = require('./netprobe.js'), C = N.checks(), sl = N.sleep;
(async () => { const m = await N.start({ q: ['low', 'low'] }), H = m.h, G = m.g;
  const both = (f, o) => Promise.all([H, G].map((s) => s.page.waitForFunction(f, null, { polling: 100, timeout: 60000, ...o })));
  const over = async (n, h = H) => { await h.ev(() => { window.__dm.timeLeft = 0.2; }); const L = await m.until(() => m.both(() => { const g = window.__dm; if (g.cine && g.cine.active) g.cine.finish(true); return g.state; }), (l) => l[0] === 'end' && l[1] === 'end', 20000); C.ok(L[0] === 'end' && L[1] === 'end', `match ${n} over on both`, L); await sl(1500);
    await m.both(() => document.getElementById('e-again').click()); await both(() => window.__dm.state === 'attract' && !document.getElementById('menu').classList.contains('hidden') && document.getElementById('loading').classList.contains('hidden')); await sl(500); };
  const again = async (mode, h = H, f = G) => { const code = await h.ev(async (mode) => { document.querySelector(`.mode[data-net="${mode}"]`).click(); for (let i = 0; i < 100; i++) { const t = document.getElementById('net-code').textContent; if (/^[A-Z]{4}$/.test(t)) return t; await new Promise((r) => setTimeout(r, 100)); } return null; }, mode);
    await f.ev((code) => { document.querySelector('.mode[data-net="join"]').click(); const st = document.getElementById('net-status').textContent; document.getElementById('net-in').value = code; if (!/Connected/.test(st) || code !== window.__code) document.getElementById('m-start').click(); window.__code = code; }, code);
    await h.page.waitForFunction(() => /joined/.test(document.getElementById('net-status').textContent), null, { polling: 100, timeout: 30000 }); await sl(300); await h.ev(() => document.getElementById('m-start').click()); await both(() => window.__dm.state === 'play' && window.__dm.net); await m.run(); };
  const eat = (f) => f.ev(() => { const g = window.__dm; g.net.world.T[3] += g.player.startMass * 6; g.net.cnt.bite += 30; }), fat = (h) => h.ev(() => { const g = window.__dm, o = g.monsters.find((x) => x.isRemote); return { fed: +(o.massTarget / o.startMass).toFixed(2), t: +g.elapsed.toFixed(1), host: g.net.host }; });
  const start = async (h, f, what) => { await sl(1500); const s = await fat(h); C.ok(s.host && s.t > 0.5 && s.fed < 1.5, what + ': the friend starts as small as it should', s); await m.awake(); await f.ev(() => { window.__dm.net.cnt.bite++; }); await sl(900);
    const seen = await h.ev(() => { const g = window.__dm, o = g.monsters.find((x) => x.isRemote); return [o.brain.seen, g.net.peerState && g.net.peerState.c]; }); C.ok(seen[0] && seen[0][4] >= 1 && seen[0][4] <= 5, '  and its first bites are counted', seen); };
  try {
    await m.lobby({ heroes: ['deepmaw', 'gormaul'] }); await m.run(); await P.install(m); await m.awake(); await sl(500);
    await eat(G); await sl(800); let s = await fat(H); C.ok(s.fed >= 2.5, 'the friend has eaten a lot in the first match, and the host knows', s);
    await over(1); await again('duel'); await start(H, G, 'duel after duel');
    await eat(G); await sl(500); await over(2); await again('duel', G, H); await start(G, H, 'the friend is the host now');
    await eat(H); await sl(500); await over(3, G); await again('coop'); await sl(500);
    const see = () => m.both(() => window.__dm.monsters.map((x) => [x.x, x.z])), way = (a, b) => a.map((q, i) => q.reduce((s, p, k) => s + (b[i][k] ? Math.hypot(p[0] - b[i][k][0], p[1] - b[i][k][1]) : 0), 0)); const a = await see(); await sl(4000); const d = way(a, await see()); C.ok(d[0] > 1 && d[1] > 1, 'Survive together after a duel: the monsters move on both PCs', d.map((x) => +x.toFixed(1)));
  } catch (e) { C.ok(false, 'EXC ' + e.message); }
  C.ok(!H.errs.length && !G.errs.length, 'no errors', [H.errs.slice(0, 3), G.errs.slice(0, 3)]); await m.stop(); C.end(); process.exit(); })();
