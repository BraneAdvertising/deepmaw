// harness for the chapter-12 start investigation: static server + headless Chromium (software GL) with the autoplay flag so the AudioContext runs
const http = require('http'), fs = require('fs'), path = require('path');
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const { chromium } = require('playwright');
const ROOT = process.env.H_ROOT || '/home/user/deepmaw/.claude/worktrees/r19-ch12', PORT = +(process.env.H_PORT || 8531);
const mime = { '.js': 'text/javascript', '.html': 'text/html', '.css': 'text/css', '.json': 'application/json', '.png': 'image/png', '.woff2': 'font/woff2', '.mp3': 'audio/mpeg' };
const IGN = /GPU stall due to ReadPixels|KHR_parallel_shader_compile/;
exports.ALL = ['spawn', 'beach', 'wanted', 'mercy', 'cordon', 'fort', 'deep', 'fission', 'titans', 'isles', 'world', 'solar'];
exports.start = async function (o = {}) {
  const srv = http.createServer((q, res) => { let u = decodeURIComponent(q.url.split('?')[0]); if (u === '/') u = '/index.html'; const f = path.join(ROOT, u); if (f.startsWith(ROOT) && fs.existsSync(f) && fs.statSync(f).isFile()) { res.writeHead(200, { 'content-type': mime[path.extname(f)] || 'application/octet-stream', 'cache-control': 'no-store' }); return fs.createReadStream(f).pipe(res); } res.writeHead(404); res.end('nf'); });
  await new Promise((r) => srv.listen(PORT, r));
  const b = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist', '--enable-webgl', '--autoplay-policy=no-user-gesture-required'] });
  const ctx = await b.newContext({ viewport: o.viewport || { width: 640, height: 360 } });
  const page = await ctx.newPage(); const errs = [], warns = [];
  page.on('console', (m) => { const t = m.text(); if (IGN.test(t)) return; if (m.type() === 'error') errs.push('console.error: ' + t.slice(0, 300)); else if (m.type() === 'warning') warns.push(t.slice(0, 200)); else if (o.echo) console.log('[page]', t.slice(0, 300)); });
  page.on('pageerror', (e) => errs.push('PAGEERROR ' + e.message + ' ' + (e.stack || '').split('\n').slice(0, 4).join('|')));
  const t = { b, ctx, page, errs, warns, srv };
  t.stop = async () => { try { await b.close(); } catch (e) { /* closed */ } try { srv.close(); } catch (e) { /* closed */ } };
  t.load = async (q = '?q=low') => { if (!/[?&]beta=/.test(q)) q += (q.includes('?') ? '&' : '?') + 'beta=1'; await page.goto(`http://localhost:${PORT}/index.html${q}`); await page.waitForFunction(() => window.__dm && window.__dm.state === 'attract', null, { timeout: 180000 }); };
  t.manual = async () => { await page.evaluate(() => { window.__dm.raf = () => {}; }); await page.waitForTimeout(150); };
  return t;
};
/* page-side instrumentation: GL counters, a per-frame log from begin() on, long tasks, audio state */
exports.instrument = (pg) => pg.evaluate(() => {
  const g = window.__dm, gl = g.renderer.getContext(), I = g.renderer.info, W = (window.__gl = { link: 0, comp: 0, tex: 0, texPx: 0, buf: 0, bufB: 0 });
  const w = (n, f) => { if (!gl[n]) return; const o = gl[n].bind(gl); gl[n] = function (...a) { f(a); return o(...a); }; };
  w('linkProgram', () => { W.link++; }); w('compileShader', () => { W.comp++; });
  const px = (a) => { let p = 0; if (a.length >= 9 || (a.length >= 8 && typeof a[3] === 'number' && typeof a[4] === 'number' && typeof a[5] === 'number')) p = (a[3] | 0) * (a[4] | 0); else { const s = a[a.length - 1]; p = s && (s.width || s.videoWidth || 0) * (s.height || s.videoHeight || 0) || 0; } W.tex++; W.texPx += p; };
  w('texImage2D', px); w('texSubImage2D', (a) => { W.tex++; }); w('texStorage2D', (a) => { W.tex++; W.texPx += (a[3] | 0) * (a[4] | 0); }); w('texImage3D', (a) => { W.tex++; W.texPx += (a[3] | 0) * (a[4] | 0) * (a[5] | 0); }); w('texStorage3D', (a) => { W.tex++; W.texPx += (a[3] | 0) * (a[4] | 0) * (a[5] | 0); });
  w('bufferData', (a) => { W.buf++; const d = a[1]; W.bufB += (d && d.byteLength) || (+d || 0); });
  const snap = () => { const o = { link: W.link, comp: W.comp, tex: W.tex, texPx: W.texPx, buf: W.buf, bufKB: Math.round(W.bufB / 1024), prog: I.programs ? I.programs.length : -1 }; W.link = W.comp = W.tex = W.texPx = W.buf = W.bufB = 0; return o; };
  window.__snap = snap; const X = (window.__log = { frames: [], begin: null, long: [], build: null, loaderFade: -1, loaderHidden: -1, t0: 0, names: [] });
  try { new PerformanceObserver((l) => { for (const e of l.getEntries()) if (X.t0) X.long.push([Math.round(e.startTime - X.t0), Math.round(e.duration)]); }).observe({ entryTypes: ['longtask'] }); } catch (e) { /* none */ }
  window.__aud = () => { const A = g.audio, c = A.ctx; if (!c) return null; const v = (n) => (A[n] ? +A[n].gain.value.toFixed(4) : null); return { st: c.state, ct: +c.currentTime.toFixed(2), sfx: v('sfxBus'), sub: v('subBus'), trk: v('trkBus'), duck: v('duckG'), mus: v('musBus'), mas: v('master'), voices: A.voices, nlive: Object.entries(A.nlive || {}).filter(([k, n]) => n).map(([k, n]) => k + ':' + n).join(','), sp: !!A.sfxPaused, duckEnd: +(A.duckEnd || 0).toFixed(2), hushEnd: +(A.hushEnd || 0).toFixed(2), cut: A.cutL ? A.cutL.length : null, trkOn: A.trkOn || '', drop: A.stats.dropped, played: A.stats.played, errs: A.stats.errors }; };
  const b0 = g.begin.bind(g); g.begin = function () { X.build = snap(); const t = performance.now(); X.t0 = t; const r = b0(); X.begin = Object.assign({ ms: Math.round(performance.now() - t) }, snap()); return r; };
  const seen = new Set((I.programs || []).map((p) => p.id));
  const f0 = g.frame.bind(g); let n = 0; g.frame = function (ts) {
    if (!X.begin) return f0(ts); const fn0 = g.frameN, t = performance.now(); const r = f0(ts); const ms = performance.now() - t; if (g.frameN === fn0) return r;
    const L = document.getElementById('loading'); if (X.loaderFade < 0 && L.classList.contains('fade')) X.loaderFade = n; if (X.loaderHidden < 0 && L.classList.contains('hidden')) X.loaderHidden = n;
    const s = snap(), np = []; for (const p of I.programs || []) if (!seen.has(p.id)) { seen.add(p.id); np.push(p.name || '?'); }
    if (X.frames.length < 2000) X.frames.push({ n, at: Math.round(t - X.t0), ms: +ms.toFixed(1), st: g.state, cine: g.cine && g.cine.active ? g.cine.active.scene.id : '', pre: g.scale && g.scale.pre ? (g.scale.pre.done ? 'done' : (g.scale.pre.bpack ? g.scale.pre.bpack.stage : 'start')) : '', ...s, np: np.join(','), geo: I.memory.geometries, texm: I.memory.textures, a: window.__aud() }); n++; return r; };
});
/* menu -> story -> chapter -> start (the click on Start is a trusted mouse click) */
exports.pickChapter = async (t, ch, done) => {
  const pg = t.page; await pg.evaluate((d) => { localStorage.setItem('dm_story', JSON.stringify({ done: d, seen: true })); }, done);
  await pg.waitForFunction(() => document.querySelector('.mode[data-m="story"]'), null, { timeout: 120000 });
  await pg.evaluate(() => { document.getElementById('menu').classList.remove('hidden'); document.querySelector('.mode[data-m="story"]').click(); });
  await pg.waitForTimeout(300); await pg.evaluate((c) => document.querySelector('.chap[data-ch="' + c + '"]').click(), ch); await pg.waitForTimeout(200);
};
exports.fmt = (f) => `${String(f.n).padStart(3)} @${String(f.at).padStart(6)} ${String(f.ms).padStart(7)}ms ${f.st}${f.cine ? ' [' + f.cine + ']' : ''}${f.pre ? ' pre:' + f.pre : ''} link=${f.link} comp=${f.comp} tex=${f.tex}/${Math.round(f.texPx / 1024)}kpx buf=${f.buf}/${f.bufKB}KB prog=${f.prog}${f.np ? ' NEW[' + f.np + ']' : ''}` + (f.a ? ` | ${f.a.st} sfx=${f.a.sfx} sub=${f.a.sub} trk=${f.a.trk} duck=${f.a.duck} v=${f.a.voices}${f.a.nlive ? '(' + f.a.nlive + ')' : ''} sp=${f.a.sp ? 1 : 0} cut=${f.a.cut} ${f.a.trkOn}` : ' | no-ctx');
