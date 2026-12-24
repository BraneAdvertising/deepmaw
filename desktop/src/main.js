'use strict';
// DEEPMAW desktop: one window that shows the game folder (the same files as the web version), offline.
// Command line:  --beta  every story chapter open and the cheat panel    --windowed  start in a window
//                 --safe  window, low graphics, small picture: for a computer on which the normal start fails
//   for tests:   --dm-data=<folder>  another data folder                 --dm-test   allow a remote debugger (refused otherwise)
const { app, BrowserWindow, Menu, protocol, session, ipcMain, screen, clipboard, dialog, powerSaveBlocker, shell, crashReporter } = require('electron');
const fs = require('fs'), path = require('path');
const { SaveFile } = require('./savefile'), { ORIGIN, handler } = require('./serve'), services = require('./services');
const { CrashWatch, stamp } = require('./crash'), monitors = require('./displays');

const cl = app.commandLine, TEST = cl.hasSwitch('dm-test'), DEV = !app.isPackaged;
const GAME = app.isPackaged ? path.join(process.resourcesPath, 'game') : path.join(__dirname, '..', '..');
app.setName('DEEPMAW');
app.setPath('userData', cl.getSwitchValue('dm-data') ? path.resolve(cl.getSwitchValue('dm-data')) : path.join(app.getPath('appData'), 'DEEPMAW'));
const DATA = app.getPath('userData'); fs.mkdirSync(DATA, { recursive: true });

// ---------------- log: <data folder>/log.txt, for bug reports; starts over when it gets long
const LOG = path.join(DATA, 'log.txt'); try { if (fs.statSync(LOG).size > 400000) fs.renameSync(LOG, path.join(DATA, 'log.old.txt')); } catch (e) { /* first start */ }
let logged = 0; const crash = new CrashWatch(DATA, (s) => log(s)); const log = (s) => { s = crash.scrub(s); crash.line(new Date().toISOString() + ' ' + s.slice(0, 600)); if (++logged > 2000) return; try { fs.appendFileSync(LOG, new Date().toISOString() + ' ' + s.slice(0, 600) + '\n'); } catch (e) { /* a full disk must not stop the game */ } };
process.on('uncaughtException', (e) => { log('app error ' + (e && e.stack || e)); crash.report('an error in the app itself'); }); process.on('unhandledRejection', (e) => { log('app promise ' + (e && e.stack || e)); });
log(`start ${app.getVersion()} ${process.platform} ${process.arch} electron ${process.versions.electron} chromium ${process.versions.chrome}`);

crash.about = [`Version: ${app.getVersion()}, electron ${process.versions.electron}, chromium ${process.versions.chrome}`];
/* Chromium's own memory pictures of a crash, for a developer; they stay in <data folder>/crashes/dumps, nothing is uploaded */
try { app.setPath('crashDumps', path.join(DATA, 'crashes', 'dumps')); crashReporter.start({ uploadToServer: false, compress: true }); } catch (e) { log('no crash dumps: ' + e.message); }
const FIRST = app.requestSingleInstanceLock(), cut = FIRST ? crash.begin() : null; if (cut) log(`the last run was cut off (${cut.stage}, failed starts ${cut.fails})`);
let safe = cl.hasSwitch('safe');

// ---------------- Chromium switches, before the app is ready
if (!TEST && !DEV) for (const s of ['remote-debugging-port', 'remote-debugging-pipe', 'inspect', 'inspect-brk']) cl.removeSwitch(s);
cl.appendSwitch('force_high_performance_gpu');            // laptops with two graphics cards: the fast one
for (const s of ['disable-domain-blocking-for-3d-apis', 'disable-gpu-process-crash-limit']) cl.appendSwitch(s);   // after a driver reset the picture may come back, every time
cl.appendSwitch('ignore-gpu-blocklist');                  // old drivers: try the graphics card anyway; js/platform.js says so when it ends up in software
cl.appendSwitch('autoplay-policy', 'no-user-gesture-required');   // a player with a gamepad never clicks
cl.appendSwitch('disable-features', 'HardwareMediaKeyHandling,MediaSessionService');   // keyboard media keys belong to the player's music app
/* offline for good: Chromium itself likes to fetch things (a spelling dictionary, found with a network log), past the page's own request filter. No name resolves, no proxy is used. Online play will need an exception here. */
cl.appendSwitch('host-resolver-rules', 'MAP * ~NOTFOUND'); for (const s of ['no-proxy-server', 'disable-background-networking', 'disable-component-update', 'disable-domain-reliability', 'no-pings']) cl.appendSwitch(s);
const store = services.open(log); for (const [k, v] of store.switches()) cl.appendSwitch(k, v);

protocol.registerSchemesAsPrivileged([{ scheme: 'app', privileges: { standard: true, secure: true, supportFetchAPI: true, stream: true, codeCache: true } }]);

// ---------------- the display settings belong to this computer, so they are not in the save
const DISP = path.join(DATA, 'display.json'), disp = { mode: 'full', scale: 1, cap: 0, bounds: null, monitor: null };
const clean = (o) => { const r = {}; if (!o || typeof o !== 'object') return r; if (o.mode === 'full' || o.mode === 'window') r.mode = o.mode; if (o.scale >= 0.5 && o.scale <= 1) r.scale = +o.scale; if (o.cap === 0 || (o.cap >= 24 && o.cap <= 500)) r.cap = Math.round(o.cap); return r; };
try { const o = JSON.parse(fs.readFileSync(DISP, 'utf8')); Object.assign(disp, clean(o)); const b = o.bounds; if (b && ['x', 'y', 'width', 'height'].every((k) => Number.isFinite(b[k]))) disp.bounds = { x: b.x | 0, y: b.y | 0, width: Math.max(800, b.width | 0), height: Math.max(450, b.height | 0) }; disp.monitor = monitors.cleanWant(o.monitor); } catch (e) { /* defaults */ }
if (cl.hasSwitch('windowed')) disp.mode = 'window';
let own = null;   /* in a safe start: the player's own { mode, scale }, which display.json keeps until one of them is changed */
const saveDisp = () => { try { fs.writeFileSync(DISP + '.tmp', JSON.stringify({ ...disp, ...own })); fs.renameSync(DISP + '.tmp', DISP); } catch (e) { log('display settings not saved: ' + e.message); } };

const save = new SaveFile(path.join(DATA, 'saves'), log, path.join(DATA, 'backups')); let win = null, bootSave = null, busy = false;
const hz = () => { try { return Math.round((win ? screen.getDisplayMatching(win.getBounds()) : screen.getPrimaryDisplay()).displayFrequency) || 60; } catch (e) { return 60; } };
const tell = (ch, v) => { if (win && !win.isDestroyed()) win.webContents.send(ch, v); };
const here = () => { const all = screen.getAllDisplays(); return (win && !win.isDestroyed() && monitors.under(all, win.getBounds())) || screen.getPrimaryDisplay(); };
const state = () => ({ mode: disp.mode, scale: disp.scale, cap: disp.cap, hz: hz(), monitors: monitors.names(screen.getAllDisplays()), monitor: here().id });
/** the monitor full screen belongs on: the chosen one, else the one under the window's last place, else the main one */
const home = () => { const all = screen.getAllDisplays(); return monitors.find(all, disp.monitor) || monitors.under(all, disp.bounds) || screen.getPrimaryDisplay(); };

let moving = 0;   /* > 0: the app itself takes the window out of full screen and back, to change the monitor */
function setMode(mode) {
  if (mode === 'full' && disp.mode !== 'full') disp.monitor = monitors.remember(here());   // F11 in a window: full screen on the monitor the window is on
  if (own) delete own.mode; disp.mode = mode; if (win && win.isFullScreen() !== (mode === 'full')) win.setFullScreen(mode === 'full'); saveDisp(); tell('dm:display-changed', state());
}
/** puts the window on a monitor. A full screen window cannot be moved: it leaves full screen, moves, and goes back */
function moveTo(d) {
  if (!win || win.isDestroyed()) return; const full = disp.mode === 'full', r = monitors.windowRect(d, null);
  if (!full) { if (win.isMaximized()) win.unmaximize(); win.setBounds(r); tell('dm:display-changed', state()); return; }
  const my = ++moving, go = () => { if (my !== moving || !win || win.isDestroyed()) return; win.setBounds(r); setTimeout(() => { if (my !== moving || !win || win.isDestroyed()) return; win.setFullScreen(true); setTimeout(() => { if (my === moving) moving = 0; tell('dm:display-changed', state()); }, 400); }, 60); };
  if (win.isFullScreen()) { win.once('leave-full-screen', () => setTimeout(go, 60)); win.setFullScreen(false); setTimeout(() => { if (win && !win.isDestroyed() && !win.isFullScreen()) go(); }, 1500); } else go();
}
/** a monitor was plugged in, switched off or changed: full screen goes back to its own monitor, or to one that is there; a window must stay within reach */
let settle = null; const screensChanged = () => { clearTimeout(settle); settle = setTimeout(() => {
  if (!win || win.isDestroyed()) return; const all = screen.getAllDisplays(), b = win.getBounds(), at = monitors.under(all, b);
  if (disp.mode === 'full') { const d = home(); if (!at || at.id !== d.id || (win.isFullScreen() && (b.width !== d.bounds.width || b.height !== d.bounds.height))) { log('monitors changed: full screen moves'); moveTo(d); return; } }
  else if (!win.isMinimized() && !win.isMaximized()) { const r = monitors.windowRect(at || screen.getPrimaryDisplay(), b, all); if (r.x !== b.x || r.y !== b.y) { log('monitors changed: the window comes back into view'); win.setBounds(r); } }
  tell('dm:display-changed', state());
}, 700); };
function createWindow() {
  const full = disp.mode === 'full', d = full ? home() : monitors.under(screen.getAllDisplays(), disp.bounds) || screen.getPrimaryDisplay();
  win = new BrowserWindow({
    ...monitors.windowRect(d, full ? null : disp.bounds, screen.getAllDisplays()), minWidth: 800, minHeight: 450, title: 'DEEPMAW', show: false, backgroundColor: '#02080e', fullscreen: full, autoHideMenuBar: true,
    ...(process.platform === 'linux' && fs.existsSync(path.join(__dirname, '..', 'icon.png')) ? { icon: path.join(__dirname, '..', 'icon.png') } : {}),
    webPreferences: { preload: path.join(__dirname, 'preload.js'), contextIsolation: true, sandbox: true, nodeIntegration: false, nodeIntegrationInWorker: false, webSecurity: true, webviewTag: false, devTools: DEV || TEST, spellcheck: false, navigateOnDragDrop: false },
  });
  const wc = win.webContents;
  wc.setWindowOpenHandler(() => ({ action: 'deny' }));
  const stay = (e, url) => { let ok = false; try { const u = new URL(url || e.url); ok = u.protocol === 'app:' && u.host === 'localhost' && u.pathname === '/index.html'; } catch (x) { /* not an address */ } if (!ok) { e.preventDefault(); log('navigation refused'); } };
  wc.on('will-navigate', stay); wc.on('will-redirect', stay); wc.on('will-attach-webview', (e) => e.preventDefault());
  wc.on('before-input-event', (e, i) => { if (i.type === 'keyDown' && !i.isAutoRepeat && (i.key === 'F11' || (i.key === 'Enter' && i.alt))) { e.preventDefault(); setMode(disp.mode === 'full' ? 'window' : 'full'); } });
  wc.on('before-input-event', (e, i) => { if (i.type === 'keyDown' && !i.isAutoRepeat && i.key === 'F12' && store.name === 'none') { e.preventDefault(); picture(); } });   // a store's own overlay has the same key
  wc.on('console-message', (d) => { if (d.level === 'error') log('page ' + d.message + ' ' + (d.sourceId || '') + ':' + (d.lineNumber || 0)); });
  /* the game's own process ended: the first time it starts again by itself (a player with a gamepad cannot press a system dialog) and says so on the title screen; again within three minutes: ask */
  wc.on('render-process-gone', (e, d) => {
    if (d.reason === 'clean-exit') return; log('page process gone: ' + d.reason + ' ' + d.exitCode); save.flush(); crash.gotRecord = false; if (hung) { hung = false; well(); restart(false); return; } news = { why: 'crash', file: !!crash.report('the game process ended: ' + d.reason + ' ' + d.exitCode) };
    const now = Date.now(), again = now - lastGone < 180000; lastGone = now; if (!again) { restart(false); return; }
    const r = dialog.showMessageBoxSync(win, { type: 'error', title: 'DEEPMAW', message: 'The game stopped unexpectedly again.', detail: 'Your save is safe. The run you were in is lost.\n\nA safe start uses a window, low graphics and a smaller picture. You can change all of it back in Settings.', buttons: ['Safe start', 'Normal start', 'Quit'], defaultId: 0, cancelId: 2, noLink: true }); if (r === 2) app.quit(); else restart(r === 0);
  });
  /* the page does not answer: long steps are normal while a world is built, so ask only when it lasts */
  let hang = null, ask = null; const well = () => { clearTimeout(hang); hang = null; if (ask) { ask.abort(); ask = null; } };
  win.on('unresponsive', () => { if (hang || ask) return; log('the game does not answer'); hang = setTimeout(() => {
    hang = null; crash.report('the game did not answer for ' + Math.round(HANG / 1000) + ' seconds'); ask = new AbortController();
    dialog.showMessageBox(win, { type: 'warning', title: 'DEEPMAW', message: 'DEEPMAW does not answer.', detail: 'You can wait a little longer, or start the game again. Your save is safe.', buttons: ['Wait', 'Start again', 'Quit'], defaultId: 0, cancelId: 0, noLink: true, signal: ask.signal }).then(({ response }) => { const gone = !ask; ask = null; if (gone) return; log('answer: ' + response); if (response === 1) { news = { why: 'hang', file: true }; lastGone = Date.now(); hung = true; wc.forcefullyCrashRenderer(); } else if (response === 2) { save.flush(); app.exit(0); } }).catch(() => {});
  }, HANG); });
  win.on('responsive', () => { if (hang || ask) log('the game answers again'); well(); });
  let place = null; const keep = () => { if (moving || disp.mode === 'full' || win.isFullScreen() || win.isMinimized() || win.isMaximized()) return; disp.bounds = win.getBounds(); clearTimeout(place); place = setTimeout(saveDisp, 500); }; win.on('resize', keep); win.on('move', keep);
  const moved = () => tell('dm:display-changed', state()); win.on('moved', moved); win.on('leave-full-screen', () => { if (moving) return; disp.mode = 'window'; moved(); }); win.on('enter-full-screen', () => { disp.mode = 'full'; moved(); });
  // out of focus: silent, and the screen may sleep again. (The game pauses itself on the page's own blur event.)
  let awake = -1; const focus = (on) => { if (win.isDestroyed()) return; wc.setAudioMuted(!on); if (on && awake < 0) awake = powerSaveBlocker.start('prevent-display-sleep'); else if (!on && awake >= 0) { powerSaveBlocker.stop(awake); awake = -1; } };
  win.on('focus', () => focus(true)); win.on('blur', () => focus(false));
  win.once('ready-to-show', () => win.show()); win.on('close', () => save.flush()); win.on('session-end', () => { save.flush(); crash.end(); }); win.on('closed', () => { win = null; });
  win.loadURL(address());
}
const HANG = TEST && cl.hasSwitch('dm-hang') ? +cl.getSwitchValue('dm-hang') : 20000; let news = null, lastGone = 0, hung = false;   /* news: what the title screen should tell once: { why: 'crash' | 'hang' | 'cut', file } */
const address = () => { const q = [...(cl.hasSwitch('beta') ? ['beta=1'] : []), ...(safe ? ['q=low'] : [])]; return `${ORIGIN}/index.html${q.length ? '?' + q.join('&') : ''}`; };
function goSafe() { safe = true; own = own || { mode: disp.mode, scale: disp.scale }; disp.mode = 'window'; disp.scale = 0.55; log('safe start'); }
function restart(gentle) { if (gentle) { goSafe(); if (win.isFullScreen()) win.setFullScreen(false); } busy = false; win.loadURL(address()); }

/** the picture on the screen, as a PNG in the player's Pictures folder */
let shooting = false; async function picture() {
  if (shooting || !win) return; shooting = true;
  try { const img = await win.webContents.capturePage(), d = cl.hasSwitch('dm-data') ? path.join(DATA, 'pictures') : path.join(app.getPath('pictures'), 'DEEPMAW'); if (img.isEmpty()) throw new Error('empty'); fs.mkdirSync(d, { recursive: true }); let f = path.join(d, `DEEPMAW ${stamp()}.png`); for (let i = 2; fs.existsSync(f); i++) f = path.join(d, `DEEPMAW ${stamp()} ${i}.png`); await fs.promises.writeFile(f, img.toPNG()); tell('dm:shot', true); }
  catch (e) { log('picture not saved: ' + e.message); tell('dm:shot', false); } finally { shooting = false; }
}

// ---------------- what the page may ask for
const mine = (e) => !!(win && e.sender === win.webContents && e.senderFrame && e.senderFrame.url.startsWith(ORIGIN + '/'));
ipcMain.on('dm:boot', (e) => { if (!mine(e)) { e.returnValue = null; return; } if (!bootSave) bootSave = save.load(); e.returnValue = { save: { state: bootSave.state, data: { ...save.data } }, display: state(), version: app.getVersion(), news, safe }; bootSave.state = 'ok'; news = null; });   // a reload gets the save as it is now, without the warning again
ipcMain.on('dm:save', (e, k, v) => { if (mine(e)) save.set(k, v === null ? null : v); });
ipcMain.handle('dm:keep-copy', (e) => { if (!mine(e)) return false; save.flush(); save.keepNow(); return save.keepCopy('save.before-import.json'); });
ipcMain.handle('dm:older', (e, name) => { if (!mine(e)) return null; save.flush(); return typeof name === 'string' ? save.olderData(name) : save.older(); });
ipcMain.on('dm:folder', (e, what) => { if (!mine(e)) return; const f = what === 'crash' ? crash.file : path.join(DATA, 'saves', 'save.json'); if (f && fs.existsSync(f)) shell.showItemInFolder(f); else shell.openPath(DATA); });
ipcMain.on('dm:licences', (e) => { if (!mine(e)) return; const f = path.join(path.dirname(process.execPath), 'LICENSES.chromium.html'); if (fs.existsSync(f)) shell.showItemInFolder(f); });
ipcMain.on('dm:record', (e, text) => { if (mine(e) && typeof text === 'string') crash.record(text); });
ipcMain.on('dm:monitor', (e, id) => { if (!mine(e)) return; const d = screen.getAllDisplays().find((x) => x.id === id); if (!d) return; disp.monitor = monitors.remember(d); saveDisp(); if (here().id !== d.id || disp.mode === 'full') moveTo(d); });
ipcMain.on('dm:display', (e, o) => { if (!mine(e)) return; const c = clean(o), mode = c.mode; delete c.mode; if (own && c.scale) delete own.scale; Object.assign(disp, c); if (mode && mode !== disp.mode) setMode(mode); else saveDisp(); });
ipcMain.on('dm:busy', (e, on) => { if (mine(e) && !on) crash.title(); if (mine(e) && busy !== !!on) { busy = !!on; win.webContents.setBackgroundThrottling(!busy); } });
ipcMain.on('dm:achieve', (e, id) => { if (mine(e) && /^[a-z0-9_]{1,64}$/.test(id)) store.achieve(id); });
ipcMain.on('dm:gpu', (e, s) => { if (!mine(e)) return; const t = 'graphics: ' + String(s).slice(0, 200); log(t); crash.about[1] = t; });
ipcMain.on('dm:grab', (e) => { if (mine(e)) win.webContents.executeJavaScript('window.__dmGrab && window.__dmGrab()', true).catch(() => {}); });   // true: counts as the player's own click, which Chromium asks for
ipcMain.on('dm:quit', (e) => { if (mine(e)) app.quit(); });
ipcMain.handle('dm:import', async (e, from) => {
  if (!mine(e)) return null; if (from === 'clipboard') return clipboard.readText().slice(0, 4 << 20);
  const r = await dialog.showOpenDialog(win, { title: 'Choose a DEEPMAW save', properties: ['openFile'], filters: [{ name: 'DEEPMAW save', extensions: ['json', 'txt'] }] }); if (r.canceled || !r.filePaths[0]) return null;
  try { if (fs.statSync(r.filePaths[0]).size > 4 << 20) return ''; return fs.readFileSync(r.filePaths[0], 'utf8'); } catch (x) { return ''; }
});

// ---------------- life of the app
if (!FIRST) app.quit(); else {
  app.on('second-instance', () => { if (win) { if (win.isMinimized()) win.restore(); win.focus(); } });
  app.on('child-process-gone', (e, d) => { log(`process gone: ${d.type} ${d.reason} ${d.exitCode}`); if (d.type === 'GPU' && d.reason !== 'clean-exit' && d.reason !== 'killed') crash.report('the graphics process ended: ' + d.reason + ' ' + d.exitCode); });
  app.on('web-contents-created', (e, wc) => { wc.on('will-attach-webview', (x) => x.preventDefault()); });
  app.on('before-quit', () => { save.flush(); store.stop(); }); app.on('will-quit', () => { save.flush(); crash.end(); }); app.on('window-all-closed', () => app.quit());
  app.whenReady().then(() => {
    Menu.setApplicationMenu(null);   // no menu: also no Ctrl+R, Ctrl+W, zoom or developer tools keys
    if (!fs.existsSync(path.join(GAME, 'index.html'))) { dialog.showErrorBox('DEEPMAW', 'The game files are missing (resources/game). Please unpack or install the game again.'); app.quit(); return; }
    const s = session.defaultSession; s.setSpellCheckerDictionaryDownloadURL(ORIGIN + '/no-dictionary/'); s.setSpellCheckerLanguages([]); s.setSpellCheckerEnabled(false);
    s.protocol.handle('app', handler(GAME, log));
    s.webRequest.onBeforeRequest((d, cb) => { const ok = /^(app:\/\/localhost\/|blob:app:\/\/localhost\/|data:|devtools:)/.test(d.url); if (!ok) log('request refused: ' + d.url.slice(0, 120)); cb({ cancel: !ok }); });   // offline: nothing leaves this computer
    const allow = new Set(['pointerLock', 'fullscreen', 'clipboard-sanitized-write', 'screen-wake-lock']); s.setPermissionRequestHandler((wc, p, cb) => cb(allow.has(p))); s.setPermissionCheckHandler((wc, p) => allow.has(p));
    s.on('will-download', (e) => e.preventDefault());
    store.start(); store.onOverlay((on) => { if (on) tell('dm:pause', true); }); for (const n of ['display-added', 'display-removed', 'display-metrics-changed']) screen.on(n, screensChanged);
    if (cut) news = { why: 'cut', file: !!crash.report(cut.stage === 'title' ? 'the last run was cut off (a crash, a power cut or the task manager), started ' + cut.at : 'the last start never reached the title screen') };
    if (!safe && crash.wantSafe) { const r = dialog.showMessageBoxSync({ type: 'warning', title: 'DEEPMAW', message: 'DEEPMAW did not start properly the last times.', detail: 'A safe start uses a window, low graphics and a smaller picture. You can change all of it back in Settings.\n\nIf that does not help, install the newest driver of your graphics card.', buttons: ['Safe start', 'Normal start', 'Quit'], defaultId: 0, cancelId: 2, noLink: true }); if (r === 2) { app.quit(); return; } if (r === 0) goSafe(); }
    else if (safe) goSafe();
    createWindow();
  }).catch((e) => { log('start failed ' + e.stack); dialog.showErrorBox('DEEPMAW', 'The game could not start: ' + e.message); app.quit(); });
}
