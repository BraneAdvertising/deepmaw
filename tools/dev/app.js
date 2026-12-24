// Drive the packed Linux app by hand under Xvfb: node tools/dev/app.js <folder for data> <script.js> [app arguments...]
// The script exports async ({ page, shot, log, wait, data, app, disp }) => {...}. SIZE=1920x1080 sets the screen, KEEP=1 leaves the data folder, REALWIN=1 does not write display.json.
const fs = require('fs'), path = require('path'), { spawn } = require('child_process');
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths(); const { chromium } = require('playwright');
const ROOT = path.join(__dirname, '..', '..'), EXE = path.join(ROOT, 'desktop/dist/DEEPMAW-linux-x64/deepmaw'), PORT = +(process.env.H_PORT || 9391), [data, script, ...args] = process.argv.slice(2), OUT = path.join(__dirname, 'out'), wait = (ms) => new Promise((r) => setTimeout(r, ms));
(async () => {
  fs.mkdirSync(OUT, { recursive: true }); if (!process.env.KEEP) fs.rmSync(data, { recursive: true, force: true }); fs.mkdirSync(data, { recursive: true });
  const disp = ':' + (100 + PORT % 100), [w, h] = (process.env.SIZE || '1280x720').split('x'), x = spawn('Xvfb', [disp, '-screen', '0', `${w}x${h}x24`, '-nolisten', 'tcp'], { stdio: 'ignore' }); await wait(1000); const wm = process.env.WM === '0' ? null : spawn('python3', [path.join(__dirname, 'miniwm.py')], { env: { ...process.env, DISPLAY: disp }, stdio: ['ignore', process.env.WMLOG ? 'inherit' : 'ignore', 'inherit'] }); await wait(400); const t0 = Date.now();
  const app = spawn(EXE, ['--no-sandbox', '--dm-test', '--dm-data=' + path.resolve(data), '--remote-debugging-port=' + PORT, '--use-angle=swiftshader', '--enable-unsafe-swiftshader', ...args], { env: { ...process.env, DISPLAY: disp }, stdio: 'ignore' }); let code = null; app.on('exit', (c, s) => { code = c === null ? s : c; });
  const attach = async () => { for (let i = 0; i < 100 && code === null; i++) { try { const b = await chromium.connectOverCDP('http://127.0.0.1:' + PORT), p = b.contexts()[0].pages()[0]; if (p) { p.setDefaultTimeout(200000); return p; } } catch (e) { /* not yet */ } await wait(200); } throw new Error('no page, exit ' + code); };
  const shot = (n) => new Promise((r) => { const p = spawn('import', ['-display', disp, '-window', 'root', path.join(OUT, n + '.png')]); p.on('exit', () => { console.log('shot', path.join(OUT, n + '.png'), Date.now() - t0, 'ms'); r(); }); });
  const log = () => { try { return fs.readFileSync(path.join(data, 'log.txt'), 'utf8'); } catch (e) { return ''; } };
  try { await require(path.resolve(script))({ attach, shot, log, wait, data, app, disp, t0, code: () => code }); } catch (e) { console.log('SCRIPT FAILED', e.stack || e); }
  if (code === null) { app.kill(); await wait(2500); if (code === null) app.kill('SIGKILL'); } console.log('exit', code, '\n--- log.txt\n' + log().slice(-2500)); if (wm) wm.kill(); x.kill(); process.exit(0);
})();
