// DESKTOP: the standalone app (desktop/), offline. Prints PASS / FAIL lines.
//   1. the save file alone: round trip, torn write, damaged file, both files damaged, refused keys (no browser)
//   2. the file server alone: nothing outside the game folder, a policy that names the import map's hash (no browser)
//   3. the game in the app: title screen, Quit / Display rows, Together says no, import of a browser save, all four monsters' models, story chapter 1 and a duel
//      started from the menu, no page error, no request that is not local; then a restart (saves are there) and a restart with a damaged save (repaired, and says so)
// APP=1 runs 3 in the packed Linux app itself (desktop/dist/DEEPMAW-linux-x64, made by `node desktop/build/pack.js linux`) under Xvfb; without it, or when the
// packed app is not there, the same file layout is served to Chromium through the app's own server code, with a stand-in for desktop/src/preload.js.
// Software drawing by default. H_METAL=1 uses the Mac GPU for the Chromium stand-in. PART=menu | play runs half of 3, PART=unit only 1 and 2.
const http = require('http'), fs = require('fs'), os = require('os'), path = require('path'), { spawn } = require('child_process');
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const { chromium } = require('playwright');
const ROOT = process.env.H_ROOT || path.join(__dirname, '..', '..'), PORT = +(process.env.H_PORT || 8890), DESK = path.join(ROOT, 'desktop'), EXE = path.join(DESK, 'dist', 'DEEPMAW-linux-x64', 'deepmaw'), OUT = path.join(__dirname, 'out');
const { SaveFile } = require(path.join(DESK, 'src', 'savefile.js')), { handler, resolve, csp } = require(path.join(DESK, 'src', 'serve.js'));
const REAL = process.env.APP === '1' && fs.existsSync(EXE), PART = process.env.PART || 'all', TMP = fs.mkdtempSync(path.join(os.tmpdir(), 'dm-desktop-')), wait = (ms) => new Promise((r) => setTimeout(r, ms));
const METAL = !REAL && process.env.H_METAL === '1';
if (process.env.APP === '1' && !REAL) console.log('note: no packed app at ' + EXE + ', using the file layout');
fs.mkdirSync(OUT, { recursive: true }); let bad = 0; const ok = (c, m) => { console.log((c ? 'PASS ' : 'FAIL ') + m); if (!c) bad++; return c; };

function saveFileTest() {
  const d = path.join(TMP, 'unit'), at = (f) => path.join(d, f), open = () => { const s = new SaveFile(d), r = s.load(); return { s, r }; };
  let { s, r } = open(); ok(r.state === 'new' && !Object.keys(r.data).length, 'save file: first start is new');
  s.set('dm_story', '{"done":["spawn"]}'); s.flush(); s.set('dm_story', '{"done":["spawn","beach"]}'); s.set('dm_hero', 'ferrox'); s.flush();
  ok(!s.set('other', 'x') && !s.set('dm_x', 5) && !s.set('__proto__', 'x') && !s.set('dm_big', 'x'.repeat(1 << 21)), 'save file: foreign keys, non-text and huge values are refused');
  ({ s, r } = open()); ok(r.state === 'ok' && r.data.dm_hero === 'ferrox' && /beach/.test(r.data.dm_story), 'save file: round trip');
  const full = fs.readFileSync(at('save.json')); fs.writeFileSync(at('save.tmp.json'), full.subarray(0, 60)); ({ s, r } = open()); ok(r.state === 'ok' && r.data.dm_hero === 'ferrox', 'save file: a torn temporary file is ignored');
  fs.writeFileSync(at('save.json'), full.subarray(0, full.length >> 1)); ({ s, r } = open()); ok(r.state === 'recovered' && /spawn/.test(r.data.dm_story) && fs.existsSync(at('save.damaged.json')), 'save file: a cut file is replaced by the copy before it, and kept');
  ({ s, r } = open()); ok(r.state === 'ok' && /spawn/.test(r.data.dm_story), 'save file: the repaired file is whole again');
  fs.writeFileSync(at('save.json'), fs.readFileSync(at('save.json'), 'utf8').replace('spawn', 'solar')); ({ s, r } = open()); ok(r.state === 'recovered' && !/solar/.test(r.data.dm_story), 'save file: one changed word fails the checksum');
  for (const f of fs.readdirSync(d)) fs.writeFileSync(at(f), Buffer.alloc(200)); ({ s, r } = open()); ok(r.state === 'damaged' && !Object.keys(r.data).length, 'save file: nothing readable is reported, not hidden');
  s.set('dm_hero', 'skritch'); s.flush(); ({ s, r } = open()); ok(r.state === 'ok' && r.data.dm_hero === 'skritch', 'save file: saving works again after that');
}
function serverTest() {
  const g = path.join(TMP, 'x', 'game'), no = ['app://localhost/../secret', 'app://localhost/%2e%2e/secret', 'app://localhost/%2e%2e%2fsecret', 'app://localhost/..%5csecret', 'app://localhost/a%00b', 'app://other/index.html', 'nonsense'].map((u) => resolve(g, u));
  ok(no.every((f) => f === null || f.startsWith(g + path.sep)), 'server: no address leaves the game folder'); ok(resolve(g, 'app://localhost/') === path.join(g, 'index.html') && resolve(g, 'app://localhost/js/main.js?x=1') === path.join(g, 'js', 'main.js'), 'server: the game files are found');
  const p = csp(ROOT); ok(/script-src 'self' 'sha256-/.test(p) && !/script-src[^;]*unsafe|https?:/.test(p), 'server: scripts only from the game folder and by hash');
}

// ---------------------------------------------------------------- one start of the game: { page, errs, urls, quit() }
let layout = null, xvfb = null;
async function start(data, { fake = null } = {}) {
  const errs = [], urls = new Set(), watch = (page) => { page.setDefaultTimeout(240000); page.on('pageerror', (e) => errs.push('PAGEERROR ' + e.message + ' ' + String(e.stack).split('\n').slice(1, 3).join('|'))); page.on('console', (m) => { if (m.type() === 'error' && !/GPU stall|KHR_parallel/.test(m.text())) errs.push('console.error: ' + m.text().slice(0, 300)); }); page.on('request', (r) => { if (!/^(data|blob):/.test(r.url())) urls.add(r.url()); }); };
  if (REAL) {
    const disp = ':' + (90 + PORT % 100); if (!xvfb) { xvfb = spawn('Xvfb', [disp, '-screen', '0', '1280x720x24', '-nolisten', 'tcp'], { stdio: 'ignore' }); await wait(1500); }
    fs.mkdirSync(data, { recursive: true }); if (!fs.existsSync(path.join(data, 'display.json'))) fs.writeFileSync(path.join(data, 'display.json'), JSON.stringify({ mode: 'window', scale: 0.55, bounds: { x: 0, y: 0, width: 960, height: 540 } }));
    const p = spawn(EXE, [...(process.getuid && process.getuid() === 0 ? ['--no-sandbox'] : []), '--dm-test', '--dm-data=' + data, '--remote-debugging-port=' + PORT, '--log-net-log=' + path.join(TMP, 'net.json'), '--use-angle=swiftshader', '--enable-unsafe-swiftshader'], { env: { ...process.env, DISPLAY: disp }, stdio: 'ignore' }); let gone = null; const end = new Promise((r) => p.on('exit', (c) => { gone = c; r(c); }));
    let b = null; for (let i = 0; i < 80 && !b && gone === null; i++) { await wait(500); b = await chromium.connectOverCDP('http://127.0.0.1:' + PORT).catch(() => null); } if (!b) { try { p.kill(); } catch (e) { /* gone */ } throw new Error('the app did not start, exit ' + gone); }
    let page = null; for (let i = 0; i < 40 && !page; i++) { page = b.contexts()[0].pages()[0]; if (!page) await wait(250); } watch(page);
    return { page, errs, urls, log: () => fs.readFileSync(path.join(data, 'log.txt'), 'utf8'), quit: async (how) => { if (how === 'button') await page.evaluate(() => document.getElementById('dm-quit').click()).catch(() => {}); else p.kill(); const c = await Promise.race([end, wait(20000).then(() => 'stuck')]); if (c === 'stuck') p.kill('SIGKILL');
      const out = new Set([...fs.readFileSync(path.join(TMP, 'net.json'), 'utf8').matchAll(/"(?:wss?|https?):\/\/([^"\/:]+)/g)].map((m) => m[1]).filter((h) => !/^(127\.0\.0\.1|localhost|\[::1\])$/.test(h))); ok(!out.size, 'Chromium itself asks for nothing outside ' + [...out].slice(0, 4)); return c; } };
  }
  if (!layout) { layout = path.join(TMP, 'app', 'resources', 'game'); require(path.join(DESK, 'build', 'pack.js')).copyGame(layout); }
  const serve = handler(layout), srv = http.createServer(async (q, res) => { const r = await serve({ method: q.method, url: 'http://localhost' + q.url }); res.writeHead(r.status, Object.fromEntries(r.headers)); res.end(Buffer.from(await r.arrayBuffer())); }); await new Promise((r) => srv.listen(PORT, r));
  const gl = METAL && !fake?.nogl ? ['--enable-gpu', '--use-angle=metal'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'];
  const save = new SaveFile(path.join(data, 'saves')), boot = save.load(), b = await chromium.launch({ args: [...gl, '--autoplay-policy=no-user-gesture-required', ...(fake && fake.nogl ? ['--disable-gpu', '--disable-3d-apis'] : [])] }), ctx = await b.newContext({ viewport: { width: 960, height: 540 } });
  await ctx.route((u) => u.hostname !== 'localhost', (r) => r.abort()); const page = await ctx.newPage(); watch(page); let quit; const wants = new Promise((r) => { quit = r; });
  await page.exposeFunction('__dmCall', (fn, ...a) => { if (fn === 'save') save.set(a[0], a[1]); else if (fn === 'quit') quit('button'); else if (fn === 'keepCopy') return save.keepCopy('save.before-import.json'); else if (fn === 'importText') return (fake && fake.clip) || ''; else if (fn === 'boot') return { state: 'ok', data: { ...save.data } }; });
  await page.addInitScript(({ boot }) => { const c = (n) => (...a) => window.__dmCall(n, ...a); const s = sessionStorage.getItem('t') ? { state: 'ok', data: JSON.parse(sessionStorage.getItem('t')) } : boot; const keep = { ...s.data }; window.dmDesktop = { boot: { save: s, display: { mode: 'window', scale: 0.55, cap: 0, hz: 144 }, version: 'test' }, save: (k, v) => { if (v === null) delete keep[k]; else keep[k] = v; sessionStorage.setItem('t', JSON.stringify(keep)); window.__dmCall('save', k, v); }, keepCopy: c('keepCopy'), display() {}, busy() {}, achieve(id) { (window.__ach = window.__ach || []).push(id); }, importText: c('importText'), gpu() {}, grab() {}, quit: c('quit'), onDisplay() {}, onPause(f) { window.__overlay = f; } }; }, { boot });
  await page.goto(`http://localhost:${PORT}/index.html`);
  return { page, errs, urls, log: () => '', quit: async (how) => { let c = 0; if (how === 'button') { await page.evaluate(() => document.getElementById('dm-quit').click()); c = (await Promise.race([wants, wait(5000)])) === 'button' ? 0 : 'stuck'; } save.flush(); await b.close(); await new Promise((r) => srv.close(r)); return c; } };
}
const menuUp = (pg) => pg.waitForFunction(() => window.__dm && window.__dm.state === 'attract' && document.getElementById('loading').classList.contains('hidden'), null, { timeout: 240000 });
const noteText = (pg) => pg.evaluate(() => { const n = document.getElementById('dm-note'); return n && !n.classList.contains('hidden') ? n.innerText.replace(/\s+/g, ' ') : ''; });
const click = (pg, sel) => pg.evaluate((s) => { const e = document.querySelector(s); if (!e) throw new Error('missing ' + s); e.click(); }, sel);   /* a slow software frame makes playwright's own click wait for "stable" for minutes */
const closeNotes = async (pg) => { const seen = []; for (let i = 0; i < 5; i++) { const t = await noteText(pg); if (!t) break; seen.push(t); await click(pg, '#dm-note [data-back]'); await wait(100); } return seen; };
const local = (s) => { const out = [...s.urls].filter((u) => !/^(app:\/\/localhost\/|http:\/\/localhost[:/])/.test(u)); ok(!out.length && s.urls.size > (REAL ? 0 : 100) /* the packed app has loaded most files before the test can listen; its network log is read at the end */, `every request is local (${s.urls.size}) ${out.slice(0, 3)}`); };
/** the game's own frame loop runs; wait until the world is up and n frames were drawn */
async function playing(pg, n = 6) { await pg.waitForFunction(() => window.__dm.state === 'play' && document.getElementById('loading').classList.contains('hidden'), null, { timeout: 400000 }); const f0 = await pg.evaluate(() => window.__dm.frameN); await pg.waitForFunction((x) => window.__dm.frameN >= x, f0 + n, { timeout: 200000 }).catch(() => {}); return pg.evaluate((f0) => { const g = window.__dm; return { state: g.state, mode: g.cfg.mode, story: !!g.story, id: g.cfg.story && (g.cfg.story.id || g.cfg.story), frames: g.frameN - f0, mons: g.monsters.length, kz: g.monsters.map((m) => (m.model.kz && m.model.kz.cur ? m.model.kz.cur.form.glb : 'proc')), music: g.audio.ctx && g.audio.ctx.state, pr: g.pr }; }, f0); }

(async () => {
  saveFileTest(); serverTest(); if (PART === 'unit') { fs.rmSync(TMP, { recursive: true, force: true }); process.exit(bad ? 1 : 0); }
  const data = path.join(TMP, 'data');
  console.log(REAL ? 'the packed Linux app under Xvfb' : 'the app file layout in Chromium');
  const t = await start(data, { fake: { clip: 'x {"deepmaw_save":1,"data":{"dm_story":"{\\"done\\":[\\"spawn\\",\\"beach\\"],\\"seen\\":true}","dm_hero":"gormaul","dm_mpt_k2":"{}","evil":"1"}} y' } }); let pg = t.page;
  try {
    await menuUp(pg); await wait(600); const notes = await closeNotes(pg);
    const warned = notes.some((x) => /graphics card/i.test(x));
    if (METAL) {
      const card = await pg.locator('#m-dm-gpu').textContent();
      ok(/Metal/i.test(card) && !warned, 'Metal is named without a software warning: ' + card);
    } else ok(warned, 'software drawing is said plainly: ' + (notes[0] || '').slice(0, 60));
    ok(!notes.some((x) => /save/i.test(x)), 'a first start says nothing about saves');
    const m = await pg.evaluate(() => { const vis = (id) => { const e = document.getElementById(id); return !!e && !e.closest('.hidden'); }; document.querySelector('[data-go="settings"]').click(); const set = vis('m-dm-mode') && vis('m-dm-scale'); document.querySelector('#mv-settings .mn-back').click(); document.querySelector('[data-go="together"]').click(); const tog = document.getElementById('mv-together').innerText; document.querySelector('#mv-together .mn-back').click(); return { set, tog, quit: vis('dm-quit'), pr: window.__dm.pr, music: window.__dm.audio.ctx && window.__dm.audio.ctx.state, req: typeof window.require, node: typeof window.process, beta: document.getElementById('mn-story-sub').textContent }; });
    ok(m.quit && m.set, 'Quit, Display and Resolution are in the menu'); ok(/not in the PC version/i.test(m.tog) && !/host a match/i.test(m.tog), 'Together says that online play is not here'); ok(Math.abs(m.pr - 0.55) < 0.01, 'resolution scale is applied (' + m.pr + ')'); ok(m.music === 'running', 'the title music needs no click (' + m.music + ')'); ok(m.req === 'undefined' && m.node === 'undefined', 'the page has no access to Node');
    const net = await pg.evaluate(async () => { const N = await import('./js/net.js'), t0 = performance.now(), r = await N.connect('ABCD', 'room'); return { e: r.error, ms: performance.now() - t0 }; }); ok(net.e === 'desktop' && net.ms < 1000, 'online play is refused at once: ' + JSON.stringify(net));
    /* gamepad: the dialog and the menu answer to a pad */
    const pad = await pg.evaluate(async () => { const g = window.__dm, p = g.pad, B = (o) => { const b = Array.from({ length: 17 }, (x, i) => ({ value: o === i ? 1 : 0, pressed: o === i })); p.get = () => ({ connected: true, index: 0, buttons: b, axes: [0, 0, 0, 0] }); p.poll(0.5); p.get = () => ({ connected: true, index: 0, buttons: b.map(() => ({ value: 0 })), axes: [0, 0, 0, 0] }); p.poll(0.5); }; const raf = g.raf; g.raf = () => {}; await new Promise((r) => setTimeout(r, 300)); document.querySelector('[data-go="settings"]').click(); const seen = new Set(); for (let i = 0; i < 40; i++) { B(13); const a = document.activeElement; seen.add(a.id || (a.parentElement && a.parentElement.id)); } const link = document.getElementById('m-save-bring'); link.focus(); B(0); const n = document.getElementById('dm-note'), up = n && !n.classList.contains('hidden'); B(15); const f = document.activeElement.textContent; B(1); const shut = n.classList.contains('hidden'); B(1); const main = document.getElementById('menu').dataset.view; delete p.get; g.raf = raf; requestAnimationFrame(raf); return { rows: [...seen], up, f, shut, main }; });
    ok(pad.rows.includes('m-dm-scale') && pad.rows.includes('m-vol') && pad.rows.includes('m-save-bring') && pad.up && pad.shut && pad.main === 'main', 'a gamepad reaches the new rows and the dialog: ' + JSON.stringify(pad));
    if (PART !== 'play' && !REAL) {   /* the import: only here, the packed app would need a real clipboard */
      await click(pg, '#m-save-bring'); await click(pg, '#dm-note .btn'); await pg.waitForFunction(() => /REPLACE/i.test(document.getElementById('dm-note').innerText)); const q = await noteText(pg); await Promise.all([pg.waitForNavigation(), click(pg, '#dm-note .btn')]); await menuUp(pg); await closeNotes(pg);
      const s = await pg.evaluate(() => ({ st: localStorage.getItem('dm_story'), hero: localStorage.getItem('dm_hero'), evil: localStorage.getItem('evil'), sub: document.getElementById('mn-story-sub').textContent, ach: window.__ach })); ok(/2 story chapters/.test(q) && /beach/.test(s.st) && s.hero === 'gormaul' && s.evil === null && /chapter 3/i.test(s.sub) && (s.ach || []).includes('chapter_beach'), 'a browser save is brought over: ' + s.sub + ' ' + s.ach);
      await pg.evaluate(() => { localStorage.removeItem('dm_story'); localStorage.setItem('dm_hero', 'deepmaw'); });
    }
    if (PART !== 'menu') {
      const four = await pg.evaluate(async () => { const g = window.__dm; await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: 1.4, growth: 1, hero: 'deepmaw', rivals: ['ferrox', 'gormaul', 'skritch'].map((pal) => ({ pal, diff: 'normal', size: 1 })), startTier: 0 }, () => {}); g.begin(); return g.monsters.map((m) => (m.model.kz && m.model.kz.cur ? m.model.kz.cur.form.glb : m.name + ' proc')); });
      ok(four.length === 4 && ['deepmaw', 'ferrox', 'gormaul', 'skritch'].every((s) => four.some((f) => f.startsWith(s + '/') && !/_lo/.test(f))), 'all four monsters come from their local models: ' + four.join(' '));
      await click(pg, '#p-quit'); await menuUp(pg);
      await click(pg, '#mv-main [data-m="story"]'); await wait(200); await click(pg, '#m-start'); const st = await playing(pg); ok(st.state === 'play' && st.story && st.id === 'spawn' && st.frames > 0 && !st.kz.includes('proc'), 'story chapter 1 starts from the menu: ' + JSON.stringify(st)); await pg.screenshot({ path: path.join(OUT, 'desktop_story.png'), timeout: 200000 }).catch(() => {});
      await click(pg, '#p-quit'); await menuUp(pg);
      await click(pg, '[data-go="hunt"]'); await click(pg, '#modes [data-m="duel"]'); await wait(200); await click(pg, '#m-start'); const du = await playing(pg); ok(du.state === 'play' && du.mode === 'duel' && du.mons === 2 && du.frames > 0 && !du.kz.includes('proc'), 'a duel starts from the menu: ' + JSON.stringify(du)); await pg.screenshot({ path: path.join(OUT, 'desktop_duel.png'), timeout: 200000 }).catch(() => {});
      await click(pg, '#p-quit'); await menuUp(pg);
    }
    await pg.evaluate(() => { localStorage.setItem('dm_story', JSON.stringify({ done: ['spawn'], seen: true })); const v = document.getElementById('m-vol'); v.value = 0.35; v.dispatchEvent(new Event('input', { bubbles: true })); }); await wait(700);
    await pg.evaluate(() => localStorage.setItem('dm_best_solo', '123'));   /* the very last moment before Quit */
    ok(!t.errs.length, 'no page errors ' + JSON.stringify(t.errs.slice(0, 4))); local(t); if (REAL) ok(!/refused|app error|not found/.test(t.log()), 'nothing refused or missing in the app log');
    ok((await t.quit('button')) === 0, 'Quit ends the app');
  } catch (e) { ok(false, 'exception ' + String(e && e.stack || e).slice(0, 400)); await t.quit().catch(() => {}); }
  const S = path.join(data, 'saves', 'save.json'), look = (pg) => pg.evaluate(() => ({ st: localStorage.getItem('dm_story'), vol: JSON.parse(localStorage.getItem('dm_settings') || '{}').vol, best: localStorage.getItem('dm_best_solo'), sub: document.getElementById('mn-story-sub').textContent }));
  if (!bad || fs.existsSync(S)) {
    for (const k of ['Local Storage', 'Session Storage']) fs.rmSync(path.join(data, k), { recursive: true, force: true });   /* only the file is left: it must be enough */
    let r = await start(data); try { await menuUp(r.page); await wait(600); const n = await closeNotes(r.page), v = await look(r.page); ok(/spawn/.test(v.st) && v.vol === 0.35 && v.best === '123' && /chapter 2/i.test(v.sub) && !n.some((x) => /SAVE/.test(x)), 'after a restart the save is there: ' + JSON.stringify(v)); ok(!r.errs.length, 'no page errors after the restart ' + JSON.stringify(r.errs.slice(0, 3))); } catch (e) { ok(false, 'exception ' + String(e.message).slice(0, 300)); } finally { await r.quit(); }
    fs.writeFileSync(S, fs.readFileSync(S).subarray(0, 90)); for (const k of ['Local Storage', 'Session Storage']) fs.rmSync(path.join(data, k), { recursive: true, force: true });
    r = await start(data); try { await menuUp(r.page); await wait(600); const n = await closeNotes(r.page), v = await look(r.page); ok(n.some((x) => /SAVE REPAIRED/i.test(x)) && /spawn/.test(v.st), 'a damaged save is repaired from the copy, and the player is told: ' + JSON.stringify(v)); ok(!r.errs.length, 'no page errors with a damaged save ' + JSON.stringify(r.errs.slice(0, 3))); } catch (e) { ok(false, 'exception ' + String(e.message).slice(0, 300)); } finally { await r.quit(); }
  }
  if (!REAL && PART !== 'play') { const r = await start(path.join(TMP, 'nogl'), { fake: { nogl: true } }); try { await r.page.waitForFunction(() => document.getElementById('dm-note') && !document.getElementById('dm-note').classList.contains('hidden'), null, { timeout: 60000 }); ok(/NO 3D GRAPHICS/i.test(await noteText(r.page)), 'without WebGL 2 the player reads what to do'); } catch (e) { ok(false, 'no message without WebGL 2: ' + String(e.message).slice(0, 200)); } finally { await r.quit(); } }
  if (xvfb) xvfb.kill(); fs.rmSync(TMP, { recursive: true, force: true }); console.log(bad ? 'FAIL desktop: ' + bad : 'desktop: all passed'); process.exit(bad ? 1 : 0);
})();
