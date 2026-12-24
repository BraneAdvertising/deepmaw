'use strict';
// DEEPMAW desktop: one window that shows the game folder (the same files as the web version), offline.
// Command line:  --beta  every story chapter open and the cheat panel    --windowed  start in a window
//   for tests:   --dm-data=<folder>  another data folder                 --dm-test   allow a remote debugger (refused otherwise)
const { app, BrowserWindow, Menu, protocol, session, ipcMain, screen, clipboard, dialog, powerSaveBlocker } = require('electron');
const fs = require('fs'), path = require('path');
const { SaveFile } = require('./savefile'), { ORIGIN, handler } = require('./serve'), services = require('./services');

const cl = app.commandLine, TEST = cl.hasSwitch('dm-test'), DEV = !app.isPackaged;
const GAME = app.isPackaged ? path.join(process.resourcesPath, 'game') : path.join(__dirname, '..', '..');
app.setName('DEEPMAW');
app.setPath('userData', cl.getSwitchValue('dm-data') ? path.resolve(cl.getSwitchValue('dm-data')) : path.join(app.getPath('appData'), 'DEEPMAW'));
const DATA = app.getPath('userData'); fs.mkdirSync(DATA, { recursive: true });

// ---------------- log: <data folder>/log.txt, for bug reports; starts over when it gets long
const LOG = path.join(DATA, 'log.txt'); try { if (fs.statSync(LOG).size > 400000) fs.renameSync(LOG, path.join(DATA, 'log.old.txt')); } catch (e) { /* first start */ }
let logged = 0; const log = (s) => { if (++logged > 2000) return; try { fs.appendFileSync(LOG, new Date().toISOString() + ' ' + String(s).slice(0, 600) + '\n'); } catch (e) { /* a full disk must not stop the game */ } };
process.on('uncaughtException', (e) => { log('app error ' + (e && e.stack || e)); }); process.on('unhandledRejection', (e) => { log('app promise ' + (e && e.stack || e)); });
log(`start ${app.getVersion()} ${process.platform} ${process.arch} electron ${process.versions.electron} chromium ${process.versions.chrome}`);

// ---------------- Chromium switches, before the app is ready
if (!TEST && !DEV) for (const s of ['remote-debugging-port', 'remote-debugging-pipe', 'inspect', 'inspect-brk']) cl.removeSwitch(s);
cl.appendSwitch('force_high_performance_gpu');            // laptops with two graphics cards: the fast one
cl.appendSwitch('ignore-gpu-blocklist');                  // old drivers: try the graphics card anyway; js/platform.js says so when it ends up in software
cl.appendSwitch('autoplay-policy', 'no-user-gesture-required');   // a player with a gamepad never clicks
cl.appendSwitch('disable-features', 'HardwareMediaKeyHandling,MediaSessionService');   // keyboard media keys belong to the player's music app
/* offline for good: Chromium itself likes to fetch things (a spelling dictionary, found with a network log), past the page's own request filter. No name resolves, no proxy is used. Online play will need an exception here. */
cl.appendSwitch('host-resolver-rules', 'MAP * ~NOTFOUND'); for (const s of ['no-proxy-server', 'disable-background-networking', 'disable-component-update', 'disable-domain-reliability', 'no-pings']) cl.appendSwitch(s);
const store = services.open(log); for (const [k, v] of store.switches()) cl.appendSwitch(k, v);

protocol.registerSchemesAsPrivileged([{ scheme: 'app', privileges: { standard: true, secure: true, supportFetchAPI: true, stream: true, codeCache: true } }]);

// ---------------- the display settings belong to this computer, so they are not in the save
const DISP = path.join(DATA, 'display.json'), disp = { mode: 'full', scale: 1, cap: 0, bounds: null };
const clean = (o) => { const r = {}; if (!o || typeof o !== 'object') return r; if (o.mode === 'full' || o.mode === 'window') r.mode = o.mode; if (o.scale >= 0.5 && o.scale <= 1) r.scale = +o.scale; if ([0, 60, 120].includes(o.cap)) r.cap = o.cap; return r; };
try { const o = JSON.parse(fs.readFileSync(DISP, 'utf8')); Object.assign(disp, clean(o)); const b = o.bounds; if (b && ['x', 'y', 'width', 'height'].every((k) => Number.isFinite(b[k]))) disp.bounds = { x: b.x | 0, y: b.y | 0, width: Math.max(800, b.width | 0), height: Math.max(450, b.height | 0) }; } catch (e) { /* defaults */ }
if (cl.hasSwitch('windowed')) disp.mode = 'window';
const saveDisp = () => { try { fs.writeFileSync(DISP + '.tmp', JSON.stringify(disp)); fs.renameSync(DISP + '.tmp', DISP); } catch (e) { log('display settings not saved: ' + e.message); } };

const save = new SaveFile(path.join(DATA, 'saves'), log); let win = null, bootSave = null, busy = false;
const hz = () => { try { return Math.round((win ? screen.getDisplayMatching(win.getBounds()) : screen.getPrimaryDisplay()).displayFrequency) || 60; } catch (e) { return 60; } };
const tell = (ch, v) => { if (win && !win.isDestroyed()) win.webContents.send(ch, v); };
const state = () => ({ mode: disp.mode, scale: disp.scale, cap: disp.cap, hz: hz() });

function setMode(mode) {
  disp.mode = mode; if (win && win.isFullScreen() !== (mode === 'full')) win.setFullScreen(mode === 'full'); saveDisp(); tell('dm:display-changed', state());
}
function windowBounds() {   // the last place of the window, if a screen is still there
  const b = disp.bounds; if (b && screen.getAllDisplays().some((d) => { const a = d.workArea; return b.x < a.x + a.width - 80 && b.x + b.width > a.x + 80 && b.y >= a.y - 20 && b.y < a.y + a.height - 80; })) return b;
  const a = screen.getPrimaryDisplay().workArea, w = Math.min(a.width, Math.round(Math.max(1024, a.width * 0.8))); return { width: w, height: Math.min(a.height, Math.round(w * 9 / 16)) };
}
function createWindow() {
  win = new BrowserWindow({
    ...windowBounds(), minWidth: 800, minHeight: 450, title: 'DEEPMAW', show: false, backgroundColor: '#02080e', fullscreen: disp.mode === 'full', autoHideMenuBar: true,
    ...(process.platform === 'linux' && fs.existsSync(path.join(__dirname, '..', 'icon.png')) ? { icon: path.join(__dirname, '..', 'icon.png') } : {}),
    webPreferences: { preload: path.join(__dirname, 'preload.js'), contextIsolation: true, sandbox: true, nodeIntegration: false, nodeIntegrationInWorker: false, webSecurity: true, webviewTag: false, devTools: DEV || TEST, spellcheck: false, navigateOnDragDrop: false },
  });
  const wc = win.webContents;
  wc.setWindowOpenHandler(() => ({ action: 'deny' }));
  const stay = (e, url) => { let ok = false; try { const u = new URL(url || e.url); ok = u.protocol === 'app:' && u.host === 'localhost' && u.pathname === '/index.html'; } catch (x) { /* not an address */ } if (!ok) { e.preventDefault(); log('navigation refused'); } };
  wc.on('will-navigate', stay); wc.on('will-redirect', stay); wc.on('will-attach-webview', (e) => e.preventDefault());
  wc.on('before-input-event', (e, i) => { if (i.type === 'keyDown' && !i.isAutoRepeat && (i.key === 'F11' || (i.key === 'Enter' && i.alt))) { e.preventDefault(); setMode(disp.mode === 'full' ? 'window' : 'full'); } });
  wc.on('console-message', (d) => { if (d.level === 'error') log('page ' + d.message + ' ' + (d.sourceId || '') + ':' + (d.lineNumber || 0)); });
  wc.on('render-process-gone', (e, d) => { log('page process gone: ' + d.reason); if (d.reason === 'clean-exit') return; save.flush(); const r = dialog.showMessageBoxSync(win, { type: 'error', title: 'DEEPMAW', message: 'The game stopped unexpectedly.', detail: 'Your save is safe. The run you were in is lost.', buttons: ['Start again', 'Quit'], defaultId: 0 }); if (r === 0) win.reload(); else app.quit(); });
  let place = null; const keep = () => { if (win.isFullScreen() || win.isMinimized() || win.isMaximized()) return; disp.bounds = win.getBounds(); clearTimeout(place); place = setTimeout(saveDisp, 500); }; win.on('resize', keep); win.on('move', keep);
  const moved = () => tell('dm:display-changed', state()); win.on('moved', moved); win.on('leave-full-screen', () => { disp.mode = 'window'; moved(); }); win.on('enter-full-screen', () => { disp.mode = 'full'; moved(); }); screen.on('display-metrics-changed', moved);
  // out of focus: silent, and the screen may sleep again. (The game pauses itself on the page's own blur event.)
  let awake = -1; const focus = (on) => { if (win.isDestroyed()) return; wc.setAudioMuted(!on); if (on && awake < 0) awake = powerSaveBlocker.start('prevent-display-sleep'); else if (!on && awake >= 0) { powerSaveBlocker.stop(awake); awake = -1; } };
  win.on('focus', () => focus(true)); win.on('blur', () => focus(false));
  win.once('ready-to-show', () => win.show()); win.on('close', () => save.flush()); win.on('closed', () => { win = null; });
  win.loadURL(`${ORIGIN}/index.html${cl.hasSwitch('beta') ? '?beta=1' : ''}`);
}

// ---------------- what the page may ask for
const mine = (e) => !!(win && e.sender === win.webContents && e.senderFrame && e.senderFrame.url.startsWith(ORIGIN + '/'));
ipcMain.on('dm:boot', (e) => { if (!mine(e)) { e.returnValue = null; return; } if (!bootSave) bootSave = save.load(); e.returnValue = { save: { state: bootSave.state, data: { ...save.data } }, display: state(), version: app.getVersion() }; bootSave.state = 'ok'; });   // a reload gets the save as it is now, without the warning again
ipcMain.on('dm:save', (e, k, v) => { if (mine(e)) save.set(k, v === null ? null : v); });
ipcMain.handle('dm:keep-copy', (e) => mine(e) && save.keepCopy('save.before-import.json'));
ipcMain.on('dm:display', (e, o) => { if (!mine(e)) return; const c = clean(o), mode = c.mode; delete c.mode; Object.assign(disp, c); if (mode && mode !== disp.mode) setMode(mode); else saveDisp(); });
ipcMain.on('dm:busy', (e, on) => { if (mine(e) && busy !== !!on) { busy = !!on; win.webContents.setBackgroundThrottling(!busy); } });
ipcMain.on('dm:achieve', (e, id) => { if (mine(e) && /^[a-z0-9_]{1,64}$/.test(id)) store.achieve(id); });
ipcMain.on('dm:gpu', (e, s) => { if (mine(e)) log('graphics: ' + String(s).slice(0, 200)); });
ipcMain.on('dm:grab', (e) => { if (mine(e)) win.webContents.executeJavaScript('window.__dmGrab && window.__dmGrab()', true).catch(() => {}); });   // true: counts as the player's own click, which Chromium asks for
ipcMain.on('dm:quit', (e) => { if (mine(e)) app.quit(); });
ipcMain.handle('dm:import', async (e, from) => {
  if (!mine(e)) return null; if (from === 'clipboard') return clipboard.readText().slice(0, 4 << 20);
  const r = await dialog.showOpenDialog(win, { title: 'Choose a DEEPMAW save', properties: ['openFile'], filters: [{ name: 'DEEPMAW save', extensions: ['json', 'txt'] }] }); if (r.canceled || !r.filePaths[0]) return null;
  try { if (fs.statSync(r.filePaths[0]).size > 4 << 20) return ''; return fs.readFileSync(r.filePaths[0], 'utf8'); } catch (x) { return ''; }
});

// ---------------- life of the app
if (!app.requestSingleInstanceLock()) app.quit(); else {
  app.on('second-instance', () => { if (win) { if (win.isMinimized()) win.restore(); win.focus(); } });
  app.on('child-process-gone', (e, d) => log(`process gone: ${d.type} ${d.reason} ${d.exitCode}`));
  app.on('web-contents-created', (e, wc) => { wc.on('will-attach-webview', (x) => x.preventDefault()); });
  app.on('before-quit', () => { save.flush(); store.stop(); }); app.on('window-all-closed', () => app.quit());
  app.whenReady().then(() => {
    Menu.setApplicationMenu(null);   // no menu: also no Ctrl+R, Ctrl+W, zoom or developer tools keys
    if (!fs.existsSync(path.join(GAME, 'index.html'))) { dialog.showErrorBox('DEEPMAW', 'The game files are missing (resources/game). Please unpack or install the game again.'); app.quit(); return; }
    const s = session.defaultSession; s.setSpellCheckerDictionaryDownloadURL(ORIGIN + '/no-dictionary/'); s.setSpellCheckerLanguages([]); s.setSpellCheckerEnabled(false);
    s.protocol.handle('app', handler(GAME, log));
    s.webRequest.onBeforeRequest((d, cb) => { const ok = /^(app:\/\/localhost\/|blob:app:\/\/localhost\/|data:|devtools:)/.test(d.url); if (!ok) log('request refused: ' + d.url.slice(0, 120)); cb({ cancel: !ok }); });   // offline: nothing leaves this computer
    const allow = new Set(['pointerLock', 'fullscreen', 'clipboard-sanitized-write', 'screen-wake-lock']); s.setPermissionRequestHandler((wc, p, cb) => cb(allow.has(p))); s.setPermissionCheckHandler((wc, p) => allow.has(p));
    s.on('will-download', (e) => e.preventDefault());
    store.start(); store.onOverlay((on) => { if (on) tell('dm:pause', true); }); createWindow();
  }).catch((e) => { log('start failed ' + e.stack); dialog.showErrorBox('DEEPMAW', 'The game could not start: ' + e.message); app.quit(); });
}
