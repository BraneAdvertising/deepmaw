// Test harness for the scale ladder: static server (port 8609) + ONE headless Chromium (software GL) + helpers. Usage:
//   const H = require('./h.js'); const t = await H.start({ device: 'desktop'|'iphone'|'iphone-land', q: 'medium'|'mobile', url: '?seed=7' }); ... await t.stop();
// stop() closes the browser and the server; the pids are also written to out/pids.txt so a crashed run can be cleaned up with: node tools/h.js kill
const http = require('http'), fs = require('fs'), path = require('path');
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const { chromium, devices } = require('playwright');
const ROOT = process.env.H_ROOT || path.join(__dirname, '..', '..'), OUT = path.join(__dirname, 'out'), PORT = +(process.env.H_PORT || 8609);
const mime = { '.js': 'text/javascript', '.html': 'text/html', '.css': 'text/css', '.json': 'application/json', '.png': 'image/png', '.woff2': 'font/woff2' };
const IGN = /GPU stall due to ReadPixels|KHR_parallel_shader_compile/;
try { fs.mkdirSync(OUT, { recursive: true }); } catch (e) { /* exists */ }
/* a test that never had the game on its page has shown nothing: it fails, whatever it printed */
let started = 0, loaded = 0; process.on('exit', () => { if (started && !loaded) { console.log('FAIL nothing ran: the game was never loaded'); process.exitCode = 1; } });
/* [].every(...) is true: a check over a list that came back empty says PASS and has looked at nothing. Such a place is printed as EMPTY with its line */
{ const every = Array.prototype.every, seen = new Set(), here = __dirname + path.sep; Array.prototype.every = function (...a) { if (this.length === 0) { const at = (new Error().stack.split('\n')[2] || '').match(/\(?([^()\s]+):(\d+):\d+\)?$/); if (at && at[1].startsWith(here) && at[1] !== __filename && !seen.has(at[1] + at[2])) { seen.add(at[1] + at[2]); console.log('EMPTY list checked at ' + path.basename(at[1]) + ':' + at[2]); } } return every.apply(this, a); }; }
exports.ran = () => { loaded++; };   /* for a test that opens its page by itself: call it when the game stands there */
exports.OUT = OUT; exports.PORT = PORT;
exports.cfg = (o = {}) => ({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: true, startR: 1.1, growth: 1, hero: 'deepmaw', rivals: [], ...o });
exports.start = async function (o = {}) { started++;
  /* title: false: a test that builds its own world does not need the title screen's world built, warmed and drawn first (js/main.js toMenu). The two calls are taken out of the served copy only; if main.js no longer has them the test stops */
  let mainJs = null; if (o.title === false) { mainJs = fs.readFileSync(path.join(ROOT, 'js/main.js'), 'utf8'); for (const [a, b] of [['await game.buildAttract(attractCfg, progress);', "game.raf = () => {}; game.state = 'attract';"], ['await deep.enter();', '']]) { if (mainJs.split(a).length !== 2) throw new Error('h.js title: false: not exactly once in js/main.js: ' + a); mainJs = mainJs.replace(a, () => b); } }
  const srv = http.createServer((q, res) => { let u = decodeURIComponent(q.url.split('?')[0]); if (u === '/') u = '/index.html'; const f = path.join(ROOT, u); if (mainJs && u === '/js/main.js') { res.writeHead(200, { 'content-type': mime['.js'], 'cache-control': 'no-store' }); return res.end(mainJs); } if (f.startsWith(ROOT) && fs.existsSync(f) && fs.statSync(f).isFile()) { res.writeHead(200, { 'content-type': mime[path.extname(f)] || 'application/octet-stream', 'cache-control': 'no-store' }); return fs.createReadStream(f).pipe(res); } res.writeHead(404); res.end('nf'); });
  await new Promise((r) => srv.listen(PORT, r));
  const b = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist', '--enable-webgl', ...(o.args || [])] });
  try { fs.writeFileSync(path.join(OUT, 'pids.txt'), String(b.process() && b.process().pid) + '\n'); } catch (e) { /* ignore */ }
  const dev = o.device || 'desktop'; let ctx;
  if (dev === 'iphone') ctx = await b.newContext({ ...devices['iPhone 13'] }); else if (dev === 'iphone-land') ctx = await b.newContext({ ...devices['iPhone 13 landscape'] }); else ctx = await b.newContext({ viewport: o.viewport || { width: 1280, height: 720 } });
  const page = await ctx.newPage(); page.setDefaultTimeout(180000); /* a picture can take more than the usual 30 s when several tests share the machine */ const errs = [], warns = [];
  page.on('console', (m) => { const t = m.text(); if (IGN.test(t)) return; if (m.type() === 'error') errs.push('console.error: ' + t.slice(0, 300)); else if (m.type() === 'warning') warns.push(t.slice(0, 200)); else if (o.echo) console.log('[page]', t.slice(0, 200)); });
  page.on('pageerror', (e) => errs.push('PAGEERROR ' + e.message + ' ' + (e.stack || '').split('\n').slice(0, 4).join('|')));
  const t = { b, ctx, page, errs, warns, srv, dev };
  t.stop = async () => { try { await b.close(); } catch (e) { /* closed */ } try { srv.close(); } catch (e) { /* closed */ } try { fs.writeFileSync(path.join(OUT, 'pids.txt'), ''); } catch (e) { /* ignore */ } };
  t.load = async (q = '?seed=7') => { if (!/[?&]beta=/.test(q)) q += (q.includes('?') ? '&' : '?') + 'beta=' + (process.env.H_BETA || '1'); /* tests pick chapters from the beta build's list */ await page.goto(`http://localhost:${PORT}/index.html${q}`); await page.waitForFunction(() => window.__dm && window.__dm.state === 'attract', null, { timeout: 120000 }); loaded++; await page.evaluate(() => { document.getElementById('menu').classList.add('hidden'); }); };
  // headless deterministic mode: no rAF loop; g.step(dt) is driven by the test
  t.manual = async () => { await page.evaluate(() => { window.__dm.raf = () => {}; }); await page.waitForTimeout(150); };
  t.shot = async (name) => { await page.screenshot({ path: path.join(OUT, name + '.png') }); return path.join(OUT, name + '.png'); };
  return t;
};
if (require.main === module && process.argv[2] === 'kill') { try { const p = fs.readFileSync(path.join(OUT, 'pids.txt'), 'utf8').trim(); if (p) process.kill(+p); } catch (e) { /* none */ } }
