// KEYS: which key does what. The game's own code keeps asking for its standard keys (KeyW, KeyQ, Space ...) everywhere; this file translates the key that was
// pressed into the standard one before anybody else hears of it, so a changed key works in every module without touching them.
// Stored in settings.keys = { action: code }, only what differs from the standard. A code is a KeyboardEvent.code, or 'Mouse3' / 'Mouse4' (the side buttons).
export const ACTIONS = [
  ['fwd', 'Forward', 'KeyW'], ['back', 'Back', 'KeyS'], ['left', 'Left', 'KeyA'], ['right', 'Right', 'KeyD'],
  ['bite', 'Bite', 'KeyJ'], ['roar', 'Atomic Breath', 'KeyQ'], ['dash', 'Dash', 'ShiftLeft'], ['stomp', 'Stomp / rise', 'Space'],
  ['whirl', 'Tail Whirl', 'KeyE'], ['breath', 'Heat Ray', 'KeyF'], ['dive', 'Dive / sink', 'KeyC'], ['mute', 'Sound off', 'KeyM'], ['pause', 'Pause', 'KeyP'],
];
const STD = {}, ACT = {}; for (const [a, , c] of ACTIONS) { STD[a] = c; ACT[c] = a; }
const NONE = 'Unbound', FIXED = /^(Escape|Enter|NumpadEnter|Tab|F\d+|MetaLeft|MetaRight|ContextMenu)$/, MENU = /^(Arrow|Enter|Space|Tab|NumpadEnter|Backspace)/;
let raw = false, own = {}, to = null, layout = null, game = null, wait = null, onChange = () => {};
const held = new Map();

/** the key an action is on now */
export const codeOf = (a) => own[a] || STD[a];
function table() { to = null; if (!Object.keys(own).length) return; to = new Map(); for (const a in STD) to.set(STD[a], NONE); if (!own.dash) to.set('ShiftRight', 'ShiftRight'); else to.set('ShiftRight', NONE); for (const a in STD) to.set(codeOf(a), STD[a]); }
const NAMES = { Space: 'Space', ShiftLeft: 'Shift', ShiftRight: 'R Shift', ControlLeft: 'Ctrl', ControlRight: 'R Ctrl', AltLeft: 'Alt', AltRight: 'R Alt', ArrowUp: '\u2191', ArrowDown: '\u2193', ArrowLeft: '\u2190', ArrowRight: '\u2192', Mouse3: 'Mouse 4', Mouse4: 'Mouse 5', Backspace: 'Backspace', CapsLock: 'Caps', Backquote: '`', Minus: '-', Equal: '=', BracketLeft: '[', BracketRight: ']', Backslash: '\\', Semicolon: ';', Quote: "'", Comma: ',', Period: '.', Slash: '/' };
/** what is printed on that key (on the player's own keyboard layout, where the browser tells) */
export function nameOf(code) { const l = layout && layout.get(code); if (l && l.trim() && l.length === 1) return l.toUpperCase(); return NAMES[code] || code.replace(/^Key|^Digit/, '').replace(/^Numpad/, 'Num '); }
export const label = (a) => nameOf(codeOf(a));
/** the names of the standard keys inside a sentence ("Press Q to charge it") become the player's own */
export function inText(t) { return typeof t !== 'string' ? t : t.replace(/\b((?:[Pp]ress|[Hh]old|[Tt]ap) |, )(Space|Shift|[QEFCJ])\b(?!-)/g, (m, w, k) => { const a = ACT[k === 'Space' ? 'Space' : k === 'Shift' ? 'ShiftLeft' : 'Key' + k]; return a ? w + label(a) : m; }); }

export function setKey(a, code) {   /* the key was in use: the two actions change places */
  const was = codeOf(a), other = ACTIONS.find(([b]) => b !== a && codeOf(b) === code); if (other) own[other[0]] = was; own[a] = code;
  for (const b in own) if (own[b] === STD[b]) delete own[b]; table(); onChange(own);
}
export function resetKeys() { own = {}; table(); onChange(own); }
/** wait for the next key for this action; done(true | false) */
export function listen(a, done) { if (wait) wait.done(false); wait = { a, done }; }
export const listening = () => !!wait;
function take(code) { const w = wait; wait = null; if (code) setKey(w.a, code); w.done(!!code); }

export function initKeys(g, saved, changed) {
  game = g; own = {}; if (saved && typeof saved === 'object') for (const a in STD) if (typeof saved[a] === 'string' && /^[A-Za-z0-9]{2,20}$/.test(saved[a]) && !FIXED.test(saved[a]) && saved[a] !== STD[a]) own[a] = saved[a];
  onChange = changed || onChange; table();
  const stop = (e) => { e.preventDefault(); e.stopImmediatePropagation(); };
  const typing = (e) => e.target && (e.target.tagName === 'INPUT' && e.target.type !== 'range' || e.target.tagName === 'TEXTAREA');
  window.addEventListener('keydown', (e) => {
    if (wait) { stop(e); if (e.repeat) return; if (e.code === 'Escape') take(null); else if (e.code && !FIXED.test(e.code)) take(e.code); return; }
    if (raw || !to || game.state !== 'play' || typing(e) || (game.paused && MENU.test(e.code))) return;
    const c = to.get(e.code); if (c === undefined || c === e.code) return; held.set(e.code, c); Object.defineProperty(e, 'code', { value: c });
  }, true);
  window.addEventListener('keyup', (e) => { if (raw) return; const c = held.get(e.code); if (c === undefined) return; held.delete(e.code); Object.defineProperty(e, 'code', { value: c }); }, true);
  /* the side buttons of a mouse: they speak as the key they stand for */
  const side = (down) => (e) => {
    if (e.button !== 3 && e.button !== 4) return; const code = 'Mouse' + e.button; if (down && wait) { stop(e); take(code); return; }
    if (game.state === 'play') e.preventDefault();   /* not "one page back" in the middle of a game */
    const c = to && to.get(code); if (!c || c === NONE || (down && (game.state !== 'play' || game.paused))) return; raw = true; try { window.dispatchEvent(new KeyboardEvent(down ? 'keydown' : 'keyup', { code: c })); } finally { raw = false; }
  };
  window.addEventListener('mousedown', side(true), true); window.addEventListener('mouseup', side(false), true);
  try { if (navigator.keyboard && navigator.keyboard.getLayoutMap) navigator.keyboard.getLayoutMap().then((m) => { layout = m; onChange(null); }, () => {}); } catch (e) { /* not told */ }
}
