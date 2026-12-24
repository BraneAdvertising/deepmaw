// ONLINE: the city falls alike on both PCs (js/networld.js NetHouses). The host tears through it on foot and with the ray; what is left of every house is compared. No pictures, under a minute.
const N = require('./netlib.js'), P = require('./netprobe.js'), C = N.checks();
(async () => { const m = await N.start({ q: ['low', 'low'] });
  const cmp = async () => { const r = await m.both(() => g.city.buildings.map((b) => b.count / b.initialCount)); let hit = 0; const bad = []; r[0].forEach((a, i) => { const b = r[1][i]; if (a < 0.98 || b < 0.98) { hit++; if (Math.abs(a - b) > 0.2) bad.push([i, +a.toFixed(2), +b.toFixed(2)]); } }); return { hit, bad }; };
  try {
    await m.lobby({ heroes: ['deepmaw', 'gormaul'] }); await m.run(); await P.install(m); await m.awake(); await m.both(() => { size(H, 14); size(G, 6); H.lvl.breath = 3; g.milT = 1e9; }); await m.g.ev(() => put(400, 300, 0));
    await m.h.ev(() => { const c = g.city.center; put(c.x - 120, c.z, 1.57); let t = 0; __play.each = (dt) => { t += dt; g.camYaw = 1.57 + Math.sin(t * 0.4) * 1.2; g.keys.KeyW = t % 4 < 2.8; g.keys.KeyF = t % 4 >= 2.8; }; }); await N.sleep(14000); await m.h.ev(() => { __play.each = null; keysOff(); });
    let L = await m.until(cmp, (l) => l.bad.length === 0 && l.hit > 2, 12000); C.ok(L.hit > 2 && !L.bad.length, 'after a rampage no house differs by more than a fifth', L);
    // one PC alone loses a tower, and the other one half of another
    const w = await m.g.ev(() => { const B = g.city.buildings.map((b, i) => [b, i]).filter(([b]) => b.count === b.initialCount && b.ny > 5).sort((a, b) => b[0].count - a[0].count); g.destroy.cutBase(B[2][0], null, 1); return [B[2][1], B[5][1]]; }); await m.h.ev((i) => { const b = g.city.buildings[i], up = []; for (let k = b.cells.length - 1; k >= 0 && up.length < b.initialCount * 0.5; k--) if (b.cells[k]) up.push(k); g.destroy.pushJob(b, up.reverse(), null); }, w[1]);
    await N.sleep(1500); L = await m.until(() => m.both((w) => w.map((i) => +(g.city.buildings[i].count / g.city.buildings[i].initialCount).toFixed(2)), w), (l) => l[0][0] < 0.2 && l[1][0] < 0.2 && l[0][1] < 0.6 && l[1][1] < 0.6, 14000); C.ok(L[0][0] < 0.2 && L[1][0] < 0.2, 'a tower that fell on the guest\'s PC only falls on the host\'s too', L); C.ok(Math.abs(L[0][1] - L[1][1]) < 0.15 && L[1][1] < 0.6, '  and half a house is half a house on both');
    const rm = await m.both(() => [__room.max, __room.refused, g.net.houses.fixed]); C.ok(rm[0][1] + rm[1][1] === 0, 'every report fits into the room; houses set right on each PC', rm);
  } catch (e) { C.ok(false, 'EXC ' + e.message); }
  C.ok(!m.h.errs.length && !m.g.errs.length, 'no errors', [m.h.errs, m.g.errs]); await m.stop(); C.end(); process.exit(); })();
