import { initPrefs } from './prefs.js';   /* the settings, for the title screen and the pause menu */
import { inText } from './keys.js';
import { Game, QUALITY } from './game.js';
import { openBench } from './bench.js'; import { may as ultraMay } from './ultrarule.js';   /* the performance test */
import { GameAudio } from './audio.js';
import { HUD, Menu } from './ui.js';
import { dropCheck, easier, storyCfg } from './story.js';
import { withDiff } from './story_diff.js';
import * as DEV from './device.js'; // namespace import: device.js is owned by the PERF agent, every call is guarded
import { initMobile } from './mobile.js';
import { initBlackbox } from './blackbox.js';
import { dmHaptic } from './touch.js';
import { Net, connect, newCode, cleanCode, unhook as netUnhook } from './net.js';
import { MenuDeep } from './menu_deep.js';   /* the title screen's backdrop: DEEPMAW under its own sea */
import { installCheats } from './cheats.js';   /* beta: cheat panel in the pause menu */   /* the Units setting */

const $ = (id) => document.getElementById(id);
const store = { get(k) { try { return JSON.parse(localStorage.getItem(k)); } catch (e) { return null; } }, set(k, v) { try { localStorage.setItem(k, JSON.stringify(v)); } catch (e) {} } };
const TIPS = [
  'Eat things smaller than you. Things much bigger will block your path.',
  'Eating life unlocks Atomic Breath. Press Q and hold still while it charges; the beam ends in an atomic explosion.',
  'Smash through the lowest floors and the whole tower above collapses.',
  'Grow to 1.3 times your rival\'s size, then touch it to swallow it whole.',
  'Energy unlocks the Heat Ray: hold F to burn buildings and rivals.',
  'While small you can walk through doors and eat the furniture inside.',
  'Bite your rival to steal its mass. Regeneration heals your wounds.',
  'Tanks and helicopters hit hard once you are big. Eat or burn them.',
];
const params = new URLSearchParams(location.search);
const settings = Object.assign({ q: 'medium', vol: 0.8 }, store.get('dm_settings') || {});
// touch devices start on the device tier (an explicit choice, settings.qSet, always wins); the key must exist in QUALITY or we fall back to medium
let isTouch = false; try { isTouch = !!(DEV.isTouchDevice && DEV.isTouchDevice()); } catch (e) {}
const wantTouch = params.get('touch') === '1' ? true : params.get('touch') === '0' ? false : isTouch;
if (wantTouch && !settings.qSet) { try { if (DEV.defaultQuality) settings.q = DEV.defaultQuality(); } catch (e) {} }
if (!QUALITY[settings.q]) settings.q = 'medium';
if (settings.q === 'ultra' && !ultraMay()) settings.q = 'high';   /* chosen before the rule, or failed since */
if (params.get('q') && QUALITY[params.get('q')]) settings.q = params.get('q');
dmHaptic.enabled = settings.haptic !== false;

const audio = new GameAudio(); audio.vol = settings.vol;
const hud = new HUD();
// touch wording for key hints (the unlock toast says "press Q"); wrapping the instance method keeps the toast code itself untouched
{ const toast0 = hud.toast.bind(hud); hud.toast = (title, sub, ...rest) => toast0(title, typeof sub === 'string' && document.body.classList.contains('touch') ? sub.replace(/press\s+[A-Z]+\b/, 'use its button') : inText(sub), ...rest); }
let game; try { game = new Game($('c'), audio, hud, settings.q); } catch (e) { const t = $('l-txt'); if (t) t.textContent = 'DEEPMAW needs WebGL. Enable hardware acceleration in your browser settings and reload.'; throw e; }
initMobile(game, audio, { params, isTouch: wantTouch, store });
try { initBlackbox(game); } catch (e) { console.warn('blackbox', e); }
// the title screen's backdrop (js/menu_deep.js): it takes over the title world's frame step while the menu is up and is taken down before any world is built
const deep = new MenuDeep(game); window.__dmDeep = deep;
{ const b0 = game.build; game.build = function (...a) { deep.leave(); return b0.apply(this, a); }; }
game.stepAttract = (dt) => { if (deep.grp && deep.step(dt)) return; Game.prototype.stepAttract.call(game, dt); };
let attractCfg = null, busy = false, firstStart = true;
const save = () => store.set('dm_settings', settings);
if (params.get('hud') !== 'a') document.body.classList.add('hudb');   /* the quiet dark HUD, like the menus (docs/UI.md); ?hud=a shows the old one */

function progress(p, t) { $('l-bar').firstElementChild.style.width = (p * 100).toFixed(0) + '%'; if (t) $('l-txt').textContent = t; }
function showLoading(on, tip = true) { const l = $('loading'); if (on) { l.classList.remove('hidden', 'fade'); if (tip) { const t = TIPS[Math.floor(Math.random() * TIPS.length)]; $('l-tip').textContent = document.body.classList.contains('touch') ? t.replace('hold F to', 'hold RAY to') : inText(t); } } else { l.classList.add('fade'); setTimeout(() => l.classList.add('hidden'), 520); } }

async function toMenu() { { const so = document.getElementById('story-obj'); if (so) so.style.display = 'none'; }
  if (audio.stopLoops) audio.stopLoops();   /* LOOPS (audioloops.js): the game's loops end with the game, not when the title world has been built */
  netAfterMatch();
  busy = true; hud.showHud(false); $('pause').classList.add('hidden'); $('end').classList.add('hidden'); showLoading(true); progress(0, 'Loading…');
  attractCfg = { mode: 'duel', seed: params.get('seed') ? +params.get('seed') : 1 + Math.floor(Math.random() * 999999), mood: 'sunset', size: 1, density: 1, timer: 480, military: true, startR: 1.1, growth: 1, hero: 'deepmaw', attract: true, rivals: [{ pal: 'gormaul', diff: 'normal' }] };
  try { await game.buildAttract(attractCfg, progress); } catch (e) { console.error(e); $('l-txt').textContent = 'Failed to build the world: ' + e.message; return; }
  firstStart = true; menu.show('main', null, true); $('menu').classList.remove('hidden');   /* shown at once, under the loading screen (tests hide it right when the title world exists) */
  try { await deep.enter(); } catch (e) { console.warn('menu deep', e); deep.leave(); }   /* the underwater backdrop, compiled while the loading screen is still up */
  showLoading(false); busy = false; menuMusic();
  if (params.get('auto')) startGame(menu.cfg());
}
const menu = new Menu((cfg) => startGame(cfg));

/* the title music: browsers allow sound only after a click or key press, so it starts on the first one while the menu is up */
function menuMusic() { const on = () => !$('menu').classList.contains('hidden'); if (audio.ctx) { if (on() && audio.menuMusic) audio.menuMusic(true); return; }
  const go = () => { removeEventListener('pointerdown', go, true); removeEventListener('keydown', go, true); if (!on()) return; audio.init(); audio.resume(); if (audio.menuMusic) audio.menuMusic(true); }; addEventListener('pointerdown', go, true); addEventListener('keydown', go, true); }
async function startGame(cfg) {
  if (busy) return; busy = true; audio.init(); audio.resume(); audio.play('ui', null, null, 0.8); if (audio.menuMusic) audio.menuMusic(false);
  audio.stopMusic(); // SOCIAL: 'Play again' / pause-Restart: the old score fades out as loading starts (begin() starts a fresh one; no-op when no music is playing)
  if (firstStart && attractCfg && !cfg.seedSet) { /* reuse the already-built title world when the settings match */ const same = cfg.mood === attractCfg.mood && cfg.size === attractCfg.size && cfg.density === attractCfg.density; if (same && !($('seed') && $('seed').value.trim())) cfg.seed = attractCfg.seed; }
  if (deep.on && game.state === 'attract' && !$('menu').classList.contains('hidden')) { $('menu').classList.add('hidden'); try { await deep.surge(); } catch (e) { console.warn('menu deep', e); } }   /* DEEPMAW rises toward the light, then the loading screen */
  firstStart = false; $('menu').classList.add('hidden'); $('end').classList.add('hidden'); showLoading(true); progress(0, 'Loading…');
  // ---- SCALE ---- ?tier=N starts in that tier's world (QA / shortcuts), ?reach=city|planet|cosmos overrides the menu's "World scale"
  { const t = params.get('tier'), r = params.get('reach'); if (t !== null && t !== '' && !cfg.startTier) cfg.startTier = Math.max(0, Math.min(5, +t | 0)); if (r && ['city', 'planet', 'cosmos'].includes(r)) cfg.reach = r; }
  try { await game.build(cfg, progress); } catch (e) { console.error(e); $('l-txt').textContent = 'Failed to build the world: ' + e.message; busy = false; return; }
  if (cfg.net && net) { net.attach(game); const ok = await netWaitStart(); if (!ok) { busy = false; toMenu(); return; } }
  $('p-restart').classList.toggle('hidden', !!cfg.net);
  if (game.qNote) game.qNote(); game.begin(); if (cfg.net && net) net.begin(); game.firstFrames(); showLoading(false); busy = false; game.audio.setMuted(audio.muted);
}
$('m-start').addEventListener('click', () => { if (menu.mode === 'online') return netStart(); startGame(menu.cfg()); });

// ---------------- online duel lobby (js/net.js) ----------------
let net = null, netCode = null; const netKind = params.get('net') === 'bc' ? 'bc' : 'room';
const NET_ERR = { desktop: 'Playing with a friend is not in the PC version yet. It works in the browser version of DEEPMAW.', offsite: 'Online play works on the game’s claude.ai page: open it there while signed in.', noroom: 'Can’t connect. Both players must be signed in to claude.ai, and your friend must be invited to this game from its Share menu (people who only have the public link can’t connect).', join: 'Couldn’t open the match. Try again.' };
const netStatus = (t, cls = '') => { const e = $('net-status'); if (e) { e.textContent = t; e.className = 'netstat ' + cls; } };
const palName = (k) => ({ deepmaw: 'Deepmaw', gormaul: 'Gormaul', skritch: 'Skritch', ferrox: 'Ferrox', abyssal: 'Abyssal' })[k] || 'Your friend';
function netClose() { netPend = null; if (net) net.close(); net = null; }
function netUi() {
  if (menu.mode !== 'online') return; const host = (menu.netRole || 'host') === 'host'; const c = $('net-code'); if (c && netCode) c.textContent = netCode;
  if (!net) return; net.q = game.quality; net.pal = menu.hero; net.look = menu.look || ((menu.netRole || 'host') === 'host' ? 'hoodie' : 'jacket'); net.gm = menu.ngame === 'coop' ? 'coop' : 'duel';   /* co-op Survival: the survivor look, the host's game */
  if (host) netStatus(net.peer ? `${menu.ngame === 'coop' ? 'Your friend' : palName(net.peer.pal)} has joined. Press START MATCH.` : 'Waiting for your friend to join…', net.peer ? 'ok' : '');
  else if (net.full) netStatus(net.peer && net.peer.ph === 'play' ? 'A match with this code is already on. Ask your friend to finish it and host again.' : 'This match is full: somebody else has joined it.', 'bad');
  else if (net.peer && net.ph === 'lobby' && (net.peer.ph === 'play' || net.peer.ph === 'end')) netStatus('Your friend is still in a match. You can join as soon as it is over.', 'bad');
  else netStatus(net.peer ? (net.peer.ph === 'build' ? 'The host started the match…' : `Connected to the host (${net.peer.gm === 'coop' ? 'Survival co-op' : palName(net.peer.pal)}). Waiting for them to start…`) : 'Looking for the host…', net.peer ? 'ok' : '');
  // the guest builds as soon as the host starts
  if (!host && net.peer && net.peer.ph === 'build' && net.peer.cfg && net.ph === 'lobby' && !net.full && !busy) { const cfg = net.guestCfg(); if (cfg) { net.ph = 'build'; /* each PC keeps its own quality level (js/game.js netShape) */ cfg.seedSet = true; startGame(cfg); } }
}
let netPend = null;   /* one attempt at a time: choosing a monster while the room still answered opened it twice, and the forgotten link went on saying "lobby" all through the match */
function netOpen(role, code) { const key = role + code; if (netPend && netPend.key === key) return netPend.p; const me = (netPend = { key }); me.p = netOpen1(role, code, me).finally(() => { if (netPend === me) netPend = null; }); return me.p; }
async function netOpen1(role, code, me) {
  if (net) { net.close(); net = null; } netStatus('Connecting…'); const tr = await connect(code, netKind); if (netPend !== me) { if (tr.leave) tr.leave(); return null; }
  if (tr.error) { netStatus(NET_ERR[tr.error] || NET_ERR.join, 'bad'); const c = $('net-code'); if (c) c.textContent = '\u2014'; return null; }
  if (menu.mode !== 'online') { tr.leave(); return null; }
  net = new Net(role, code, tr); net.pal = menu.hero; net.look = menu.look || ((menu.netRole || 'host') === 'host' ? 'hoodie' : 'jacket'); net.gm = menu.ngame === 'coop' ? 'coop' : 'duel'; net.onChange = netUi; netUi(); return net;
}
menu.onNet = (why) => {
  if (menu.mode !== 'online') { netClose(); return; }
  if (net && net.g) return; // a match is on
  const host = (menu.netRole || 'host') === 'host';
  if (host) { if (!netCode) netCode = newCode(); if (!net || !net.host || net.code !== netCode) netOpen('host', netCode); else netUi(); }
  else { if (net && net.host) netClose(); if (net) netUi(); else netStatus('Type the code your friend gave you, then press JOIN MATCH.'); const i = $('net-in'); if (i && net && !net.host) i.value = net.code; }
  if (net) { net.pal = menu.hero; net.look = menu.look || ((menu.netRole || 'host') === 'host' ? 'hoodie' : 'jacket'); net.gm = menu.ngame === 'coop' ? 'coop' : 'duel'; }
};
async function netStart() {
  const host = (menu.netRole || 'host') === 'host';
  if (!host) { const code = cleanCode($('net-in') && $('net-in').value); if (code.length !== 4) { netStatus('Type the 4-letter code your friend gave you.', 'bad'); return; } if (!net || net.code !== code) await netOpen('guest', code); return; }
  if (!net) { await netOpen('host', netCode || (netCode = newCode())); return; }
  if (!net.peer) { netStatus('Your friend hasn’t joined yet. Give them the code ' + netCode + '.', 'bad'); return; }
  const cfg = net.hostCfg(menu.cfg(), game); cfg.seedSet = true; net.ph = 'build'; startGame(cfg);
}
/** after this PC's build: the host waits for the guest's PC to finish building, the guest for the host's go */
function netWaitStart() {
  return new Promise((res) => {
    const t0 = performance.now(); let seen = t0; progress(1, 'Waiting for your friend’s PC…');
    net.ph = net.host ? 'built' : 'ready';
    const iv = setInterval(() => {
      if (!net) { clearInterval(iv); return res(false); }
      const p = net.peer, go = net.host ? p && p.ph === 'ready' : p && p.ph === 'play';
      if (go) { clearInterval(iv); return res(true); }
      if (p) seen = performance.now();
      if (performance.now() - t0 > 180000 || performance.now() - seen > 15000 || (!net.host && p && p.ph === 'lobby')) { clearInterval(iv); netStatus('The match didn’t start: the other PC stopped answering.', 'bad'); if (net) net.ph = 'lobby'; return res(false); }
    }, 100);
  });
}
function netAfterMatch() {
  if (game.coop) { try { game.coop.dispose(); } catch (e) { console.error(e); } } if (game.net) game.net = null; netUnhook(game); if (net) { net.g = null; net.ph = 'lobby'; net.cfg = null; }
}
$('help-close').addEventListener('click', () => $('help').classList.add('hidden'));
const prefs = window.__dmPrefs = initPrefs(game, audio, settings, save, { touch: wantTouch, bench: (q) => bench(q) });   /* every setting, the pause menu's pages, keys, the size of the interface */

// pause / end buttons
$('p-resume').addEventListener('click', () => { game.setPaused(false); game.requestLock(); });
try { installCheats(game); } catch (e) { console.warn('cheats', e); }
// on touch, Restart / Quit need a second tap (a stray thumb must not throw the run away); desktop acts on the first click as before
const confirmed = (id, fn) => { const el = $(id).querySelector('b') || $(id), label = el.textContent; let t = 0; $(id).addEventListener('click', () => { if (!game.touchMode || t) { clearTimeout(t); t = 0; el.textContent = label; fn(); return; } el.textContent = 'Tap again to confirm'; t = setTimeout(() => { t = 0; el.textContent = label; }, 3000); }); };
/** Restart, Play again: a story chapter begins at its beginning, and its checkpoint is forgotten */
const fromStart = () => { const c = game.cfg; if (c && c.story) dropCheck(); return Object.assign({}, c && c.cpBase || c); };
confirmed('p-restart', () => { const cfg = fromStart(); $('pause').classList.add('hidden'); game.state = 'idle'; startGame(cfg); });
confirmed('p-check', () => { const cfg = game.story && game.story.checkCfg(); if (!cfg) return; $('pause').classList.add('hidden'); game.state = 'idle'; startGame(cfg); });
/* two defeats in one chapter: one step easier, from the last checkpoint or from the start */
$('e-easy').addEventListener('click', () => { const d = easier(), id = game.cfg && game.cfg.story; if (!id) return; const c = game.checkCfg, cfg = c ? withDiff(Object.assign({}, c, { cpBase: storyCfg(id), rivals: storyCfg(id).rivals.filter((r) => c.rivals.some((x) => x.pal === r.pal)) }), d, true) : storyCfg(id); $('end').classList.add('hidden'); startGame(cfg); });
$('e-check').addEventListener('click', () => { const cfg = game.checkCfg; if (!cfg) return; $('end').classList.add('hidden'); startGame(cfg); });   /* STORY: from the last checkpoint */
confirmed('p-quit', () => { if (game.net) netClose(); game.state = 'idle'; audio.stopMusic(); toMenu(); });
$('e-next').addEventListener('click', () => { const cfg = game.nextCfg; if (!cfg) return; $('end').classList.add('hidden'); startGame(Object.assign({}, cfg)); });   /* STORY: next chapter */
$('e-again').addEventListener('click', () => { if (game.cfg && game.cfg.net) { $('end').classList.add('hidden'); toMenu(); return; } const cfg = fromStart(); $('end').classList.add('hidden'); startGame(cfg); });
$('e-menu').addEventListener('click', () => { audio.stopMusic(); toMenu(); });
/* the performance test (js/bench.js): Settings, or ?bench=1 */
const bench = (q) => openBench(game, { q: typeof q === 'string' ? q : settings.q, busy: () => busy, start() { busy = true; $('menu').classList.add('hidden'); if (audio.menuMusic) audio.menuMusic(false); }, done() { toMenu(); } });
$('m-bench').addEventListener('click', bench);
$('c').addEventListener('click', () => { if (game.state === 'play' && !game.paused && !game.mouse.locked && !game.lockFail) game.requestLock(); });

toMenu().then(() => { if (params.get('bench') && !busy) bench(); });
