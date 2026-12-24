// ONLINE, a duel between two real browsers (tools/test/netlib.js): both must see the same fight. Low quality, no pictures, about a minute.
const N = require('./netlib.js'), P = require('./netprobe.js'), C = N.checks();
(async () => { const m = await N.start({ q: ['low', 'low'] }); const look = () => P.look(m), sl = N.sleep;
  const secs = (l, f) => { let t = 0; for (let i = 1; i < l.length; i++) if (f(l[i])) t += (l[i].T - l[i - 1].T) / 1000; return t; };
  /** samples both sides every 60 ms while fn runs on s */
  const film = async (s, ms, fn) => { const r = m.both((ms) => new Promise((ok) => { const L = [], t0 = performance.now(), l0 = __play.lost || 0; const f = () => { L.push(both()); L[L.length - 1].T = performance.now() - t0; if (performance.now() - t0 < ms) setTimeout(f, 60); else { L[0].lost = (__play.lost || 0) - l0; ok(L); } }; f(); }), ms); await sl(100); if (fn) await s.ev(fn); const [h, g] = await r; return { h, g, lost: [h[0].lost, g[0].lost].map((x) => +x.toFixed(2)) }; };
  /** Only a film in which neither page stood still can show whether both see the same for as long. Up to five tries; if none is clean, that is said and it fails */
  const clean = async (before, s, ms, fn) => { let f; for (let i = 0; i < 5; i++) { await before(); f = await film(s, ms, fn); if (Math.max(...f.lost) < 0.15) return f; console.log('     a page stood still, seconds lost', f.lost, 'once more'); await sl(1500); } C.ok(false, 'no film without a standstill in five tries: this machine is too busy to judge', f.lost); return f; };
  try {
    await m.lobby({ heroes: ['deepmaw', 'gormaul'] }); await m.run(); await P.install(m); await m.awake(); await m.both(async () => { window.B = await import('/js/body.js'); war(); size(H, 8); size(G, 8); });
    await m.h.ev(() => put(100, -173.2, 0)); await m.g.ev(() => put(100, -157.2, Math.PI)); let L = await m.until(look, (L) => Math.hypot(L.h.G.x - L.g.G.x, L.h.G.z - L.g.G.z) < 1 && Math.hypot(L.h.H.x - L.g.H.x, L.h.H.z - L.g.H.z) < 1, 4000); C.ok(Math.hypot(L.h.G.x - L.g.G.x, L.h.G.z - L.g.G.z) < 1 && Math.hypot(L.h.H.x - L.g.H.x, L.h.H.z - L.g.H.z) < 1, 'both stand at the same places on both PCs');
    // a fall
    for (const [who, s] of [['guest', 'G'], ['host', 'H']]) { const f = await clean(() => m.both(() => { H.hp = G.hp = 1; H.downed = G.downed = 0; H.invuln = G.invuln = 0; }), m.h, 4200, s === 'G' ? () => { G.hp = 0.02; G.hurt(H, G.mass * 0.1, 'bite', 0, 1); } : () => { H.hp = 0.02; H.hurt(G, H.mass * 0.1, 'bite', 0, 1); });
      const T = (l) => secs(l, (x) => x[s].down > 0), a = T(f.h), b = T(f.g), drop = (l) => { let d = 0; for (let i = 1; i < l.length; i++) d = Math.max(d, 1 - (l[i][s].R / l[0][s].R) ** 3); return d; }; C.ok(a > 1.5 && Math.abs(a - b) < 0.7, `the ${who}'s fall is seen by both, as long`, `${a.toFixed(1)} s on the host's PC, ${b.toFixed(1)} s on the guest's`); C.ok(drop(f.g) > 0.05 && Math.abs(drop(f.g) - drop(f.h)) < 0.04, '  and costs as much mass on both', [drop(f.h).toFixed(2), drop(f.g).toFixed(2)]); }
    const nd = await m.g.ev(() => __play.toasts.filter((t) => /KNOCKED DOWN/.test(t[1])).length); C.ok(nd === 1, 'the guest is told once that it fell', nd);
    // a fall the host knows nothing of
    { await m.both(() => { H.hp = G.hp = 1; H.invuln = G.invuln = 0; }); await sl(200); await m.g.ev(() => { G.hp = 0.001; G.hurt(H, G.mass * 0.2, 'bite', 0, 1); }); await sl(1400); L = await look(); C.ok(L.g.G.down === 0 && L.h.G.down === 0 && Math.abs(L.g.G.R - L.h.G.R) < 0.05, 'a fall that only the guest\'s PC counted is taken back', [L.h.G.down, L.g.G.down]); }
    // limbs
    await m.h.ev(() => { B.tearPart(G, 'armL', H); B.tearPart(H, 'tail', G); }); await sl(500); L = await look(); C.ok(L.g.G.body.split(',')[1] < 0.6 && L.g.H.body.split(',')[5] < 0.6, 'limbs torn off on the host\'s PC are gone on the guest\'s', [L.g.G.body, L.g.H.body]);
    await m.g.ev(() => { B.tearPart(G, 'legL', H); }); await sl(100); L = await look(); C.ok(+L.g.G.body.split(',')[3] === 1 && +L.h.G.body.split(',')[3] === 1, 'the guest\'s PC takes off no limb by itself', L.g.G.body);
    // abilities: every one the owner casts is seen, also the sweep of a tail that is shorter on the copy
    await m.both(() => { for (const p of ['armL', 'tail']) { B.growPart(H, p); B.growPart(G, p); } for (const x of [H, G]) { x.cnt.energy = x.cnt.life = x.cnt.vehicle = x.cnt.structure = x.cnt.nature = x.cnt.military = 1e6; for (const k of ['breath', 'whirl', 'dash', 'stomp']) x.lvl[k] = 2; x.hp = 1; } }); await sl(900);
    for (const [who, s, k] of [['host', m.h, 'H'], ['guest', m.g, 'G']]) {
      const o = s === m.h ? m.g : m.h; await o.ev((k) => { const x = window[k], r = B.bodyRec(x); if (k === 'H') { r.L[5].len = 0.5; r.n = 1; } }, k);
      const f = await film(s, 3400, () => { me.stun = 0; me.cd.whirl = 0; me.cast('whirl'); }); const A = (l) => secs(l, (x) => x[k].sweep); C.ok(A(f.h) > 0.4 && Math.abs(A(f.h) - A(f.g)) < 0.5, `the ${who}'s sweep is seen by both`, `${A(f.h).toFixed(1)} and ${A(f.g).toFixed(1)} s`);
      await m.both(() => { H.stun = G.stun = 0; H.downed = G.downed = 0; H.hp = G.hp = 1; });
      const b = await film(s, 1800, () => { me.heat = 1; me.heatLock = 0; g.keys.KeyF = true; setTimeout(keysOff, 1100); }); const Q = (l) => secs(l, (x) => x[k].breath); C.ok(Q(b.h) > 0.5 && Math.abs(Q(b.h) - Q(b.g)) < 0.4, `the ${who}'s heat ray is seen by both`, `${Q(b.h).toFixed(1)} and ${Q(b.g).toFixed(1)} s`);
      await sl(500); await m.both(() => { H.hp = G.hp = 1; });
    }
    // no level is announced twice
    const tw = await m.both(() => { const c = {}; for (const t of __play.toasts) if (/unlocked|upgraded/.test(t[2])) c[t[1]] = (c[t[1]] || 0) + 1; return Object.entries(c).filter(([, v]) => v > 1); }); C.ok(!tw[1].length, 'the guest hears of each level once', tw);
    const rm = await m.both(() => [__room.max, __room.refused]); C.ok(rm[0][1] + rm[1][1] === 0 && rm[0][0] < 3000, 'every report fits into the room (4096 bytes)', rm);
    console.log('     standstills, [game second, how long]: host', JSON.stringify(await m.h.ev(() => __play.gaps || [])), 'guest', JSON.stringify(await m.g.ev(() => __play.gaps || [])));
  } catch (e) { C.ok(false, 'EXC ' + e.message); }
  C.ok(!m.h.errs.length && !m.g.errs.length, 'no errors', [m.h.errs, m.g.errs]); await m.stop(); C.end(); process.exit(); })();
