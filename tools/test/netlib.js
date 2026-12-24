// Two (or more) real browsers in one online match, through a stand-in for the platform's room (js/net.js roomTransport runs unchanged).
// The stand-in keeps the documented rules of the room: presence is merged, latest wins, sent whole at most 30 times a second; a merged object over 4 KiB of JSON is REFUSED and not applied;
// what is delivered is frozen; at most one delivery per picture; a page that goes away leaves. The line between the browsers can be slow, uneven and lossy (net.lag, net.jit in ms, net.loss 0..1) or cut (net.cut).
//   const N = require('./netlib.js'); const m = await N.start({ q: ['low', 'low'] }); await m.lobby({ game: 'duel', heroes: ['deepmaw', 'gormaul'] }); await m.run(); ... await m.stop();
//   m.h / m.g = { page, errs } host and guest; m.both(fn, arg) runs fn in both; m.net = the line and its counters
// It cannot show: the real service's own delays, sign-in, invitations, its limits beyond the documented ones.
const http = require('http'), fs = require('fs'), path = require('path');
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const { chromium } = require('playwright');
const ROOT = process.env.H_ROOT || path.join(__dirname, '..', '..'), OUT = path.join(__dirname, 'out'), PORT = +(process.env.H_PORT || 8609);
const mime = { '.js': 'text/javascript', '.html': 'text/html', '.css': 'text/css', '.json': 'application/json', '.png': 'image/png', '.woff2': 'font/woff2' };
try { fs.mkdirSync(OUT, { recursive: true }); } catch (e) { /* there */ }
exports.OUT = OUT; const sleep = (ms) => new Promise((r) => setTimeout(r, ms)); exports.sleep = sleep;

/** runs in the page before the game: window.claude.use('room') */
function fakeRoom(me) {
  const freeze = (o) => { if (o && typeof o === 'object' && !Object.isFrozen(o)) { Object.freeze(o); Object.values(o).forEach(freeze); } return o; };
  const S = (window.__room = { max: 0, sent: 0, refused: 0, bytes: 0, last: null });
  const held = new Map(); /* joining a name you are in gives the same object */ const join = (name) => { if (!held.has(name)) held.set(name, join1(name)); return held.get(name); };
  const join1 = async (name) => {
    const peers = new Map(), subs = new Set(); let mine = {}, dirty = false, open = true, lastT = 0;
    const self = () => ({ peer: me, isMe: true, sameTab: true, kind: 'viewer', guest: false, by: null, presence: mine, updatedAt: Date.now() });
    const list = () => [self(), ...peers.values()]; let q = false; const tell = () => { if (q || !open) return; q = true; setTimeout(() => { q = false; for (const f of subs) f({ peers: list(), joined: [], left: [], updated: [] }); }, 16); };
    const es = new EventSource(`/__room?peer=${me}&name=${name}`);
    es.onmessage = (e) => { const d = JSON.parse(e.data); if (d.left) peers.delete(d.peer); else peers.set(d.peer, freeze({ peer: d.peer, isMe: false, sameTab: false, kind: 'viewer', guest: false, by: null, presence: d.p, updatedAt: Date.now() })); tell(); };
    await new Promise((r) => { es.onopen = r; });
    const flush = () => { if (!open || !dirty) return; const t = performance.now(), w = 33 - (t - lastT); if (w > 1) { setTimeout(flush, w); return; } lastT = t; dirty = false; const b = JSON.stringify(mine); S.sent++; S.bytes += b.length; S.last = b; fetch(`/__room?peer=${me}&name=${name}`, { method: 'POST', body: b, keepalive: true }).catch(() => {}); };
    return Object.freeze({ name, connected: () => open, peers: () => Object.freeze(list()), onConnection: (f) => { f(true); return () => {}; }, on: () => () => {}, emit: async () => {},
      onPeers: (f) => { subs.add(f); tell(); return () => subs.delete(f); },
      presence: async (patch) => { const n = { ...mine, ...JSON.parse(JSON.stringify(patch)) }, len = new TextEncoder().encode(JSON.stringify(n)).length; S.max = Math.max(S.max, len); if (len > 4096) { S.refused++; S.big = JSON.stringify(n).slice(0, 6000); throw Object.assign(new Error('presence over 4 KiB: ' + len), { code: 'invalid_argument' }); } mine = freeze(n); if (!dirty) { dirty = true; flush(); } },
      leave: async () => { if (!open) return; open = false; held.delete(name); subs.clear(); es.close(); fetch(`/__room?peer=${me}&name=${name}&bye=1`, { method: 'POST', keepalive: true }).catch(() => {}); } });
  };
  window.claude = Object.freeze({ use: async (n) => (n === 'room' ? Object.freeze({ join }) : null) });
}
/** runs in the page: the world steps in real time without pictures (software pictures take too long to play by); __play.k = 0 stands still like a hidden tab */
function driver() {
  const g = window.__dm; if (!window.__play) window.__play = { k: 1, n: 0, max: 0, log: [], toasts: [] }; const D = window.__play; g.raf = () => {}; if (D.on) return; D.on = true;
  const ot = g.hud.toast.bind(g.hud); g.hud.toast = (a, b, ...r) => { D.toasts.push([+g.elapsed.toFixed(1), a, b]); return ot(a, b, ...r); };
  let last = performance.now(); const loop = () => { const t = performance.now(), gap = (t - last) / 1000; if (gap > 0.25) { D.lost = (D.lost || 0) + gap - 0.25; (D.gaps = D.gaps || []).push([+g.elapsed.toFixed(1), +gap.toFixed(2)]); } /* the page stood still: the game drops that time */ let dt = Math.min(0.25, gap); last = t; if (D.k) while (dt > 0.004) { const s = Math.min(1 / 25, dt); dt -= s; const c = performance.now(); try { if (g.state === 'play' || g.state === 'end') { if (D.each) D.each(s); if (g.state === 'play') g.step(s); } } catch (e) { console.error('step', e); } D.max = Math.max(D.max, performance.now() - c); D.n++; } setTimeout(loop, 12); }; loop();
}
exports.start = async function (o = {}) {
  const rooms = new Map(), net = { lag: 0, jit: 0, loss: 0, cut: false, n: 0, lost: 0, bytes: {} };
  const get = (n) => { if (!rooms.has(n)) rooms.set(n, new Map()); return rooms.get(n); };
  const push = (r, from, d, sure) => { const wire = 'data: ' + JSON.stringify(d) + '\n\n'; for (const [k, p] of r) { if (k === from) continue; net.n++; if (!sure && (net.cut || Math.random() < net.loss)) { net.lost++; continue; } const at = Math.max(p.next || 0, Date.now() + net.lag + Math.random() * net.jit); p.next = at; setTimeout(() => { try { p.res.write(wire); } catch (e) { /* gone */ } }, at - Date.now()); } };
  const bye = (r, k) => { if (r.delete(k)) push(r, k, { peer: k, left: 1 }, !net.cut); };
  const srv = http.createServer((q, res) => {
    const U = new URL(q.url, 'http://x'); let u = decodeURIComponent(U.pathname);
    if (u === '/__room') {
      const k = U.searchParams.get('peer'), r = get(U.searchParams.get('name'));
      if (q.method === 'GET') { res.writeHead(200, { 'content-type': 'text/event-stream', 'cache-control': 'no-store' }); res.write(':\n\n'); for (const [o2, p] of r) if (p.last) res.write('data: ' + JSON.stringify({ peer: o2, p: p.last }) + '\n\n'); r.set(k, { res, last: null }); q.on('close', () => { const p = r.get(k); if (p && p.res === res) bye(r, k); }); return; }
      let b = ''; q.on('data', (c) => (b += c)); q.on('end', () => { res.writeHead(204); res.end(); if (U.searchParams.get('bye')) return bye(r, k); const p = r.get(k); if (!p) return; p.last = JSON.parse(b); net.bytes[k] = (net.bytes[k] || 0) + b.length; push(r, k, { peer: k, p: p.last }); }); return;
    }
    if (u === '/') u = '/index.html'; const f = path.join(ROOT, u); if (f.startsWith(ROOT) && fs.existsSync(f) && fs.statSync(f).isFile()) { res.writeHead(200, { 'content-type': mime[path.extname(f)] || 'application/octet-stream', 'cache-control': 'no-store' }); return fs.createReadStream(f).pipe(res); } res.writeHead(404); res.end('nf');
  });
  await new Promise((r) => srv.listen(PORT, r)); const Q = o.q || ['low', 'low'], list = [];
  const open = async (name, q) => {
    const b = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist', '--enable-webgl', '--autoplay-policy=no-user-gesture-required'] });
    const ctx = await b.newContext({ viewport: o.viewport || { width: 640, height: 360 } }), page = await ctx.newPage(), errs = []; page.setDefaultTimeout(240000);
    page.on('console', (m) => { const t = m.text(); if (m.type() === 'error' && !/GPU stall|Failed to load resource/.test(t)) errs.push(t.slice(0, 400)); if (process.env.ECHO && m.type() !== 'warning') console.log(name, t.slice(0, 200)); }); page.on('pageerror', (e) => errs.push('PAGEERROR ' + e.message + ' ' + (e.stack || '').split('\n').slice(0, 4).join('|')));
    await page.addInitScript(fakeRoom, name); await page.goto(`http://localhost:${PORT}/index.html?seed=7&beta=1&q=${q}${o.flags || ''}`);
    await page.waitForFunction(() => window.__dm && window.__dm.state === 'attract' && document.getElementById('loading').classList.contains('hidden'), null, { polling: 200 }); await page.evaluate(() => { window.__dm.raf = () => {}; });
    const s = { b, page, errs, name, ev: (f, a) => page.evaluate(f, a) }; list.push(s); return s;
  };
  const [h, g] = await Promise.all([open('host', Q[0]), open('guest', Q[1])]);
  const m = { h, g, net, rooms, open, both: (f, a) => Promise.all([h.ev(f, a), g.ev(f, a)]) };
  /** through the real menus: host, code, join, start; ends when both play */
  m.lobby = async (c = {}) => {
    m.code = await h.ev(async (c) => { const pick = (n, v) => { const b = document.querySelector(`.seg[data-name="${n}"] [data-v="${v}"]`); if (b) b.click(); else if (v !== undefined) console.warn('no choice', n, v); };
      document.querySelector(`.mode[data-net="${c.game || 'duel'}"]`).click(); for (const [k, v] of Object.entries({ hero: c.heroes && c.heroes[0], ...(c.set || {}) })) if (v !== undefined) pick(k, v);
      for (let i = 0; i < 100; i++) { const t = document.getElementById('net-code').textContent; if (/^[A-Z]{4}$/.test(t)) return t; await new Promise((r) => setTimeout(r, 100)); } return null; }, c);
    await g.ev(([c, code]) => { document.querySelector('.mode[data-net="join"]').click(); if (c.heroes) { const b = document.querySelector(`.seg[data-name="hero"] [data-v="${c.heroes[1]}"]`); if (b) b.click(); } document.getElementById('net-in').value = code; document.getElementById('m-start').click(); }, [c, m.code]);
    await h.page.waitForFunction(() => /joined/.test(document.getElementById('net-status').textContent), null, { polling: 100 });
    if (c.noStart) return; await sleep(300); await h.ev(() => document.getElementById('m-start').click());
    await Promise.all([h, g].map((s) => s.page.waitForFunction(() => window.__dm.state === 'play' && window.__dm.net, null, { polling: 100 })));
  };
  m.run = () => m.both(driver);
  /** waits until fn(look) holds, at most ms; the page may stall for half a second in software */
  m.until = async (look, fn, ms = 2600) => { const t0 = Date.now(); let L; do { L = await look(); if (fn(L)) break; await sleep(60); } while (Date.now() - t0 < ms); return L; };
  /** both past their entrance */
  m.awake = async () => { await m.both(() => { for (const x of window.__dm.monsters) { x.intro = 0; x.invuln = 0; if (x.model) x.model.group.visible = true; } }); await sleep(300); };
  m.shot = async (s, name) => { await s.ev(() => { const g = window.__dm; g.render(1 / 30); }); const f = path.join(OUT, name + '.png'); await s.page.screenshot({ path: f, timeout: 200000 }); return f; };
  m.stop = async () => { for (const s of list) { try { await s.b.close(); } catch (e) { /* closed */ } } srv.closeAllConnections && srv.closeAllConnections(); srv.close(); };
  return m;
};
/** small reporter: PASS / FAIL lines, exit code */
exports.checks = () => { let bad = 0; return { ok: (c, t, v = '') => { if (!c) bad++; console.log((c ? 'PASS ' : 'FAIL ') + t + (v === '' ? '' : ' ' + (typeof v === 'string' ? v : JSON.stringify(v)))); }, end: () => { console.log(bad ? `${bad} FAIL` : 'all passed'); process.exitCode = bad ? 1 : 0; } }; };
