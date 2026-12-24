// GAMEPAD: a made-up pad behind navigator.getGamepads: button names by make, pulled cable pauses, rumble follows shake and pulses, silent in menus / paused / switched off, a real mouse movement ends pad use.
const H = require('./h.js');
(async () => {
  const t = await H.start({ viewport: { width: 640, height: 360 } }), p = t.page; let bad = 0; const ok = (n, c, x = '') => { if (!c) bad++; console.log((c ? 'PASS ' : 'FAIL ') + n + ' ' + JSON.stringify(x)); };
  try {
    await p.addInitScript(() => { const F = window.__fake = { on: true, calls: [], pad: { id: 'Xbox Wireless Controller (Vendor: 045e)', index: 0, connected: true, axes: [0, 0, 0, 0], buttons: Array.from({ length: 17 }, () => ({ value: 0, pressed: false })), vibrationActuator: { playEffect: (k, o) => { F.calls.push([k, o.strongMagnitude, o.weakMagnitude]); return Promise.resolve('complete'); }, reset: () => { F.calls.push(['reset']); return Promise.resolve('complete'); } } } }; navigator.getGamepads = () => (F.on ? [F.pad] : []); });
    await t.load('?seed=7&q=low'); await t.manual();
    const r = await p.evaluate(async () => {
      const g = window.__dm, F = window.__fake, P = g.pad, o = {}; const press = (i, v) => { F.pad.buttons[i] = { value: v, pressed: !!v }; };
      await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: 1.4, growth: 1, hero: 'deepmaw', rivals: [], startTier: 0 }, () => {}); g.begin(); g.paused = false; for (let i = 0; i < 5; i++) g.step(1 / 30);
      const run = (s, sh) => { F.calls.length = 0; for (let i = 0; i < s * 60; i++) { if (sh !== undefined) g.fx.shake = sh; P.poll(1 / 60); } return F.calls.slice(); }, names = () => [...document.querySelectorAll('#h-abil .slot .key')].map((k) => k.textContent).join(' ');
      o.idle = run(0.5, 1).length; press(12, 1); P.poll(1 / 60); press(12, 0); P.poll(1 / 60); o.on = P.on; o.xbox = names(); g.fx.shake = 0; o.calm = run(0.5, 0).filter((c) => c[0] !== 'reset').length;
      const sh = run(1, 0.9); o.shake = sh.length; o.strong = Math.max(...sh.map((c) => c[1])); const small = run(0.3, 0.2); o.small = Math.max(...small.map((c) => c[1])); run(0.5, 0); window.dmHaptic(30); const pu = run(0.5, 0); o.pulse = [pu.length, Math.max(...pu.map((c) => c[2] || 0)), Math.max(...pu.map((c) => c[1] || 0))];
      P.rumble.set(false); o.off = run(0.5, 1).length; o.kept = localStorage.getItem('dm_rumble'); P.rumble.set(true); g.setPaused(true); run(0.2, 1); o.paused = run(0.5, 1).length; g.setPaused(false);
      F.pad.id = 'DualSense Wireless Controller (STANDARD GAMEPAD Vendor: 054c)'; P.poll(1 / 60); o.sony = names(); F.pad.id = 'Pro Controller (Vendor: 057e)'; P.poll(1 / 60); o.nin = names() + P.glyph('RT');
      const off = () => { const e = new Event('gamepaddisconnected'); e.gamepad = F.pad; F.on = false; P.idx = 0; window.dispatchEvent(e); }; o.p0 = g.paused; off(); o.p1 = g.paused; F.on = true; P.poll(1 / 60); g.setPaused(false); press(12, 1); P.poll(1 / 60); press(12, 0); P.poll(1 / 60); o.back = P.on;
      const mv = (d) => { const e = new MouseEvent('mousemove'); Object.defineProperty(e, 'movementX', { value: d }); window.dispatchEvent(e); }; mv(8); o.nudge = P.on; for (let i = 0; i < 8; i++) mv(10); o.moved = P.on; off(); o.p2 = g.paused; o.kb = names(); return o;
    });
    ok('no rumble before the pad is used', r.idle === 0, r.idle); ok('the pad takes over with a press, and prints its buttons', r.on && /Y/.test(r.xbox) && /LT/.test(r.xbox), r.xbox); ok('calm: motors silent', r.calm === 0, r.calm);
    ok('shake reaches the heavy motor, more for more', r.shake >= 8 && r.shake <= 13 && r.strong > 0.6 && r.small > 0 && r.small < r.strong, [r.shake, r.strong, r.small]); ok('a pulse reaches the light motor alone', r.pulse[1] > 0.3 && r.pulse[2] === 0, r.pulse);
    ok('switched off: silent, and remembered', r.off === 0 && r.kept === '0', [r.off, r.kept]); ok('paused: silent', r.paused === 0, r.paused); ok('names of a PlayStation pad', /\u25b3/.test(r.sony) && /L2/.test(r.sony), r.sony); ok('names of a Nintendo pad', /ZL/.test(r.nin) && /ZR$/.test(r.nin) && /X/.test(r.nin), r.nin);
    ok('pulling the cable pauses', !r.p0 && r.p1 && r.back, [r.p0, r.p1, r.back]); ok('a nudged mouse changes nothing, a moved one takes over; then a pulled cable does not pause', r.nudge && !r.moved && !r.p2, [r.nudge, r.moved, r.p2]); ok('keyboard names come back', !/LT|ZL/.test(r.kb), r.kb);
  } catch (e) { bad++; console.log('FAIL ' + String(e.stack).slice(0, 700)); }
  console.log('errs', JSON.stringify(t.errs.slice(0, 5))); if (t.errs.length) bad++; await t.stop(); console.log(bad ? 'PAD FAIL ' + bad : 'PAD PASS'); process.exit(bad ? 1 : 0);
})();
