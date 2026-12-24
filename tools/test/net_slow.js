// ONLINE: the friend's PC needs 25 s longer for its first step into the match (GAME=coop, the default, or duel). The host may not write it off: it is in the room and says "ready". No pictures.
const N = require('./netlib.js'), C = N.checks(), GAME = process.env.GAME || 'coop';
(async () => { const m = await N.start({ q: ['low', 'low'] }), sl = N.sleep, H = m.h, G = m.g;
  try {
    await m.lobby({ game: GAME, noStart: true });
    await G.ev(() => { const iv = setInterval(() => { const n = window.__dm && window.__dm.net; if (!n || n.ph !== 'built' && n.ph !== 'ready') return; clearInterval(iv); const b = n.begin.bind(n); n.begin = () => { window.__late = performance.now(); setTimeout(b, 25000); }; }, 20); });
    await H.ev(() => document.getElementById('m-start').click());
    await G.page.waitForFunction(() => window.__late && window.__dm.net && window.__dm.net.ph === 'play', null, { polling: 200, timeout: 600000 }); await sl(4000);
    const L = await m.both(() => { const n = window.__dm.net; return { ph: n.ph, lost: n.lost, peer: n.peer ? n.peer.ph : null, me: !!(n.peer && n.peer.me) }; });
    C.ok(L[1].ph === 'play' && L[1].peer === 'play', 'the slow guest is in the match', L[1]); C.ok(!L[0].lost && L[0].me, 'the host still plays with it', L[0]);
  } catch (e) { C.ok(false, 'EXC ' + e.message); }
  C.ok(!H.errs.length && !G.errs.length, 'no errors', [H.errs, G.errs]); await m.stop(); C.end(); process.exit(); })();
