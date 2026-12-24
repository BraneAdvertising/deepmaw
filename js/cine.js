// DEEPMAW cut-scene engine. A scene is plain data (so a story mode can author many of them):
//
//   G.cine.play(scene, ctx) -> Promise<{ why: 'done' | 'skip' | 'abort' | 'error' | 'replaced' }>     G.cine.active (truthy while playing)     G.cine.skip()     G.cine.abort()
//
//   scene = {
//     id: 'victory',                  // for logs / tests
//     letterbox: true,                // cinema bars (a shot can override with bars: true / false)
//     skippable: true, skipAfter: 1,  // any key / click / tap / pad button skips after this many real seconds
//     timeScale: 1,                   // world speed while the scene plays (a shot can override; eased, never 0)
//     skipTo: 2, onJump(ctx, cine),   // a skip during the shots before number 2 goes there; the next one ends the scene
//     hideHud: true, lockInput: true, // defaults; drive(ctx) runs every step after the input lock and may steer actors (e.g. walk the hero to a door)
//     hold: { until: (ctx) => bool, max: 6 },   // optional: after the last shot keep the last framing until until() is true (or max seconds)
//     onStart(ctx, cine), onEnd(ctx, why, cine),    // optional hooks; onEnd ALWAYS runs (done, skip, abort, error)
//     shots: [{
//       dur: 2.5,                     // real seconds
//       timeScale: 0.25,              // slow motion for this shot
//       blend: 0.4,                   // seconds to blend from the previous camera (0 = hard cut, the default)
//       ease: 'inOut',                // linear | in | out | inOut | sine | expoOut  (camera from -> to)
//       cam: { from: KEY, to: KEY } | KEY,
//       shake: 1,                     // multiplier of the game's screen shake inside this shot (0 = steady)
//       occlude: true,                // pull the lens in front of buildings that hide the subject (city worlds; false = keep the exact framing)
//       on: [{ t: 0.3, do: 'roar', who: 'hero' }, { t: 1, do: 'card', title: 'UNRIVALLED', sub: '...', dur: 2.5, style: 'victory' }],
//       tick(ctx, u, rdt, cine) {}    // optional per-frame callback (u = 0..1 through the shot)
//     }],
//   }
//   KEY = { at: ANCHOR, orbit: [angle, dist, height] | off: [right, up, forward], world: false, look: ANCHOR | { at: ANCHOR, off: [r, u, f] }, fov: 50, R: 1, follow: false }
//     ANCHOR = actor name in ctx.actors ('hero', 'rival', ...), 'player', a world point [x, y, z], an object with x / y / z (/ R / yaw), or a function (ctx) -> such an object.
//     Distances are in units of the anchor's R (monster radius), so one scene works at every scale. orbit angle 0 = in front of the anchor (facing it), PI = behind it.
//     The anchor's facing (yaw) is captured when the scene starts (follow: true reads it live).
//   Built-in actions (`do`): roar, gulp, sfx, stinger, shake, flash, ring, card (title, sub, dur, style: victory | defeat | time | cosmic | escape | bitter, pos: center | low | high), caption, fade, haptic, fn. Add more with cine.actions.name = (ctx, ev, cine) => {}.
//
// While a scene plays: body.cine hides the HUD / touch layer, gameplay input is locked (Game.step / input handlers check cine.active), pausing is refused, the camera is
// driven from here (Game.updateCamera asks cine.camera first) and the world runs at cine.timeScale. Everything is restored on finish, also after an error, a skip or an abort.
import * as THREE from 'three';
import { SEA } from './world.js';

const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
const lerp = (a, b, t) => a + (b - a) * t;
export const EASE = {
  linear: (u) => u, in: (u) => u * u, out: (u) => 1 - (1 - u) * (1 - u), inOut: (u) => u * u * (3 - 2 * u),
  sine: (u) => 0.5 - 0.5 * Math.cos(Math.PI * u), expoOut: (u) => (u >= 1 ? 1 : 1 - Math.pow(2, -10 * u)), expoIn: (u) => (u <= 0 ? 0 : Math.pow(2, 10 * (u - 1))),
};
const ease = (name, u) => (EASE[name] || EASE.inOut)(clamp(u, 0, 1));

const CSS = `
/* the frame: scope bars (2.39:1, at most 13 % of the height each), --cbk = how far they are in (0..1, set per frame), --cbn = the bar height now */
#cine{position:fixed;inset:0;z-index:36;pointer-events:none;display:none;overflow:hidden;font-family:var(--ui,system-ui,sans-serif);--cbh:clamp(24px,calc((100vh - 100vw / 2.39) / 2),13vh);--cbk:0;--cbn:calc(var(--cbh) * var(--cbk));--sub:calc(clamp(14px,min(calc(8px + 1.1vw),4.6vh),26px)*var(--subk,1)*var(--uz,1))}
#cine.on{display:block;pointer-events:auto;cursor:pointer;-webkit-tap-highlight-color:transparent}
#cine .cb{position:absolute;left:0;right:0;height:var(--cbh);background:#000;will-change:transform}
#cine .cb.t{top:0;transform:translateY(-100%)}#cine .cb.b{bottom:0;transform:translateY(100%)}
#cine .cb::after{content:'';position:absolute;left:0;right:0;height:18px;pointer-events:none}#cine .cb.t::after{top:100%;background:linear-gradient(rgba(0,0,0,.28),transparent)}#cine .cb.b::after{bottom:100%;background:linear-gradient(transparent,rgba(0,0,0,.28))}
#cine .cf{position:absolute;inset:0;background:#000;opacity:0}
/* title / chapter cards: kicker (CHAPTER 3), title, a line under it between two rules that draw out as the card lands; a soft dark pool behind them so they read over a bright sky */
#cine .cc{position:absolute;left:4%;right:4%;top:50%;transform:translateY(-50%);text-align:center;opacity:0;pointer-events:none;isolation:isolate;--ck:1}
#cine .cc::before{content:'';position:absolute;left:50%;top:50%;width:min(1200px,118%);height:250%;transform:translate(-50%,-50%);background:radial-gradient(closest-side,rgba(0,0,0,.46),rgba(0,0,0,.22) 58%,transparent);z-index:-1}
#cine .cc .t0{display:none;margin-bottom:clamp(6px,1.4vh,14px);font-size:clamp(11px,min(1.35vw,3.2vh),17px);font-weight:800;letter-spacing:.42em;text-indent:.42em;color:rgba(255,240,214,.86);text-shadow:0 1px 0 #000,0 0 12px rgba(0,0,0,.9)}
#cine .cc.kick .t0{display:block}
#cine .cc .t1{font-family:var(--disp,var(--ui,system-ui));font-size:clamp(30px,min(7.2vw,15vh),100px);font-weight:900;line-height:1.02;letter-spacing:.06em;color:#ffe9b0;text-shadow:0 3px 0 #000,0 0 38px rgba(255,200,90,.55);white-space:normal;text-wrap:balance}
#cine .cc .t2{display:flex;align-items:center;justify-content:center;gap:.9em;margin:clamp(8px,1.8vh,18px) auto 0;max-width:min(46em,92%);font-size:clamp(13px,min(1.7vw,3.9vh),22px);font-weight:700;letter-spacing:.1em;line-height:1.3;color:#f6ead0;text-shadow:0 2px 0 #000,0 0 14px rgba(0,0,0,.85);text-wrap:balance}
#cine .cc .t2::before,#cine .cc .t2::after{content:'';flex:none;height:2px;width:calc(var(--ck) * clamp(18px,7vw,110px));background:linear-gradient(90deg,transparent,currentColor);opacity:.6}#cine .cc .t2::after{transform:scaleX(-1)}
#cine .cc.low{top:auto;bottom:calc(var(--cbn) + max(10px,2.4vh) + var(--sab,0px) + var(--caph,0px) + 3.5vh)}   /* a low card sits on the subtitle (or the bar), never under it */
#cine .cc.long .t1{font-size:clamp(24px,min(5.4vw,12vh),76px)}
#cine .cc.victory .t1{color:#ffe14a;text-shadow:0 3px 0 #2a1600,0 6px 0 #8a4a00,0 0 46px rgba(255,210,60,.75)}
#cine .cc.defeat .t1{color:#ff4a36;text-shadow:0 3px 0 #1a0000,0 6px 0 #4a0500,0 0 46px rgba(255,60,40,.75)}
#cine .cc.time .t1{color:#ffb23c;text-shadow:0 3px 0 #1a0a00,0 6px 0 #5a2c00,0 0 46px rgba(255,160,50,.7)}
#cine .cc.cosmic .t1{color:#f3ecff;letter-spacing:.14em;text-shadow:0 0 18px rgba(196,173,255,.95),0 0 60px rgba(140,110,255,.8)}
#cine .cc.cosmic .t2,#cine .cc.cosmic .t0{color:#d9ccff;letter-spacing:.16em}#cine .cc.cosmic::before{background:radial-gradient(closest-side,rgba(8,0,24,.5),rgba(8,0,24,.22) 58%,transparent)}
#cine .cc.escape .t1{color:#fff1c8;text-shadow:0 3px 0 #2a1600,0 0 40px rgba(255,190,110,.9)}
#cine .cc.bitter .t1{color:#ffc78a;text-shadow:0 3px 0 #1a0a00,0 6px 0 #4a2200,0 0 40px rgba(255,140,60,.6)}
/* subtitles: one size everywhere (scales with the screen, never under 14 px), white on a soft dark box per line, the speaker's name in amber small caps, at most ~2 lines, just above the lower bar */
#cine .cs{position:absolute;left:50%;bottom:calc(var(--cbn) + max(10px,2.4vh) + var(--sab,0px));transform:translateX(-50%);width:max-content;max-width:min(32em,90vw);text-align:center;font-size:var(--sub);font-weight:600;line-height:1.38;letter-spacing:.005em;color:#fff;opacity:0;text-wrap:balance;pointer-events:none}
#cine .cs .ln{padding:.1em .5em .14em;background:rgba(5,7,11,.64);border-radius:.28em;-webkit-box-decoration-break:clone;box-decoration-break:clone;text-shadow:0 1px 2px rgba(0,0,0,.9)}
#cine .cs .who{display:inline-block;margin-right:.5em;color:#ffd36b;font-size:.72em;font-weight:800;letter-spacing:.14em;vertical-align:.1em}
#cine .cs.big{font-size:calc(var(--sub) * 1.7);font-weight:900;letter-spacing:.2em}#cine .cs.big .ln{background:none;padding:0;text-shadow:0 2px 0 #000,0 0 18px rgba(0,0,0,.9)}
#cine:not(.on) .cc,#cine:not(.on) .cs{transition:opacity .35s}
/* skip: a small pill centred in the lower bar, the same words everywhere ("Press any key / Tap / Press any button to skip") */
#cine .ck{position:absolute;right:calc(max(12px,1.6vw) + var(--sar,0px));bottom:calc(max(var(--cbn) / 2, 16px) + var(--sab,0px));transform:translateY(50%);display:flex;align-items:center;gap:.7em;padding:.5em .95em .5em 1.05em;border:1px solid rgba(246,234,208,.28);border-radius:99px;background:rgba(0,0,0,.42);font-size:clamp(10px,min(1vw,2.5vh),12.5px);font-weight:800;letter-spacing:.16em;text-transform:uppercase;color:rgba(246,234,208,.8);opacity:0;transition:opacity .4s;pointer-events:none}
#cine .ck::after{content:'';width:.5em;height:.5em;border:2px solid currentColor;border-left:0;border-bottom:0;transform:rotate(45deg);margin-left:-.2em}
#cine .ck.on{opacity:1}@media (max-height:500px){#cine .ck{padding:.32em .75em .32em .85em;font-size:10px}}
/* other overlays during a scene: the voice subtitles take the subtitle slot (above a scene caption when one is up); nothing else may sit over the picture */
body.cine #vo-sub{bottom:calc(var(--cine-b,12vh) + max(10px,2.4vh) + var(--sab,0px) + var(--cine-cap,0px))}
body.cine #hud,body.cine #touch,body.cine #feel,body.cine #tut,body.cine #chip-land,body.cine #chip-snd{opacity:0!important;pointer-events:none!important;transition:opacity .25s}
#end.bitter h2{color:#ffc78a;text-shadow:var(--ol),0 7px 0 #4a2200,0 0 46px rgba(255,150,60,.6)}
`;

const _a = new THREE.Vector3(), _b = new THREE.Vector3(), _c = new THREE.Vector3(), _d = new THREE.Vector3();

export class Cine {
  constructor(g) {
    this.g = g; this.active = null; this.timeScale = 1; this.dom = null; this.log = [];
    this.pose = { pos: new THREE.Vector3(), look: new THREE.Vector3(), fov: 55, ok: false };
    this.prev = { pos: new THREE.Vector3(), look: new THREE.Vector3(), fov: 55 };
    this.actions = Object.assign({}, ACTIONS);
    this._key = (e) => this.onInput(e); this._ptr = (e) => this.onInput(e);
  }
  get playing() { return !!this.active; }

  // ---------------------------------------------------------------- lifecycle
  play(scene, ctx = {}) {
    if (this.active) { ctx.relock = this.active.relock; this.active.relock = false; this.finish('replaced'); } if (this.g && this.g.audio && this.g.audio.cutMark) this.g.audio.cutMark();   /* a skipped scene ends its own sounds */ { const vo = this.g && this.g.story && this.g.story.vo; if (vo && scene) vo.onScene(scene.id); }   /* STORY:voice a cut-scene with recorded lines */
    return new Promise((resolve) => {
      const g = this.g, S = { scene, ctx, shots: (scene.shots || []).filter(Boolean), i: -1, st: 0, T: 0, real: 0, resolve, yaw0: new Map(), fired: null, ts: 1, card: null, cap: null, fade: { col: '#000', a: 0, from: 0, to: 0, t0: 0, dur: 0 }, bars: 0, hold: 0, lastUpd: performance.now() };
      ctx.g = g; ctx.cine = this; ctx.actors = ctx.actors || {}; ctx.scene = scene;
      try {
        this.ensureDom();
        if (g.paused && g.setPaused) g.setPaused(false);   // a pause menu left open (online) must not sit over the scene
        this.active = S; this.timeScale = 1; S.ts = 1;
        g.keys = {}; if (g.mouse) { g.mouse.down = 0; g.mouse.dx = g.mouse.dy = 0; } if (g.touch && g.touch.clear) g.touch.clear();
        S.relock = !!(ctx.relock || (g.mouse && g.mouse.locked)); try { if (document.pointerLockElement) document.exitPointerLock(); } catch (e) { /* none */ }
        if (scene.hideHud !== false) document.body.classList.add('cine');
        const d = this.dom; d.root.classList.add('on'); d.skip.classList.remove('on'); d.skip.textContent = g.touchMode ? 'Tap to skip' : g.pad && g.pad.on ? 'Press any button to skip' /* STORY:pad */ : 'Press any key to skip';
        d.card.style.opacity = 0; d.cap.style.opacity = 0; d.fade.style.transition = 'none'; d.fade.style.opacity = 0; for (const b of d.bars) b.style.transition = 'none';
        window.addEventListener('keydown', this._key, true); d.root.addEventListener('pointerdown', this._ptr);
        const cam = g.camera; this.prev.pos.copy(cam.position); cam.getWorldDirection(_a); this.prev.look.copy(cam.position).addScaledVector(_a, 10); this.prev.fov = cam.fov;
        this.log.push(['start', scene.id || '?', +(g.elapsed || 0).toFixed(2)]);
        if (scene.onStart) scene.onStart(ctx, this);
        this.enterShot(S, 0);
        // watchdog: the game loop stopped calling update() (menu, lost context...): never leave a promise hanging
        const total = S.shots.reduce((a, s) => a + (s.dur || 0), 0) + ((scene.hold && scene.hold.max) || 0);
        S.dog = setInterval(() => { if (this.active !== S) return clearInterval(S.dog); const idle = performance.now() - S.lastUpd; if ((idle > 8000 && !document.hidden) || S.real > total + 20 || (g.state !== 'play' && idle > 1500)) this.finish('abort'); }, 1000);
      } catch (e) { console.error('cine start', e); this.finish('error'); if (this.active !== S) resolve({ why: 'error' }); }
    });
  }
  skip() { const S = this.active; if (!S || S.scene.skippable === false) return false; const to = S.scene.skipTo; if (to > S.i && to < S.shots.length) { this.jump(S, to); return true; } this.log.push(['skip', S.scene.id || '?', +S.T.toFixed(2)]); this.finish('skip'); return true; }
  /** scene.skipTo: the first press only leaves the introduction (the shots before it), a second one ends the scene: what comes after says how to play */
  jump(S, i) {
    this.log.push(['jump', S.scene.id || '?', S.i, i, +S.T.toFixed(2)]); try { if (S.scene.onJump) S.scene.onJump(S.ctx, this); } catch (e) { console.error('cine onJump', e); }
    const g = this.g, vo = g && g.story && g.story.vo, d = this.dom; if (vo && vo.hush) vo.hush(); if (g.audio && g.audio.cutStop) { g.audio.cutStop(); if (g.audio.cutMark) g.audio.cutMark(); }
    S.card = S.cap = null; S.fade = { col: '#000', a: 0, from: 0, to: 0, t0: 0, dur: 0 }; S.real = 0; d.skip.classList.remove('on'); this.enterShot(S, i);
  }
  abort() { if (this.active) this.finish('abort'); }
  onInput(e) {
    const S = this.active; if (!S) return;
    if (e.type === 'keydown') { if (e.repeat) return; if (e.code === 'KeyM') return; /* mute stays a mute */ e.preventDefault(); e.stopPropagation(); }
    if (S.real < (S.scene.skipAfter ?? 1)) return; this.skip();
  }
  finish(why) {
    const S = this.active; if (!S) return; this.active = null; this.timeScale = 1; clearInterval(S.dog);
    const g = this.g, d = this.dom;
    try { if (S.scene.onEnd) S.scene.onEnd(S.ctx, why, this); } catch (e) { console.error('cine onEnd', e); }
    try {
      window.removeEventListener('keydown', this._key, true); if (d) d.root.removeEventListener('pointerdown', this._ptr);
      document.body.classList.remove('cine');
      if (d) { d.root.classList.remove('on'); d.skip.classList.remove('on'); d.card.style.opacity = 0; d.cap.style.opacity = 0; for (const b of d.bars) { b.style.transition = 'transform .5s'; b.style.transform = ''; }
        d.fade.style.transition = 'opacity .7s'; d.fade.style.opacity = 0; d.root.style.display = 'block'; setTimeout(() => { if (!this.active) d.root.style.display = ''; }, 750); }   /* the bars slide out and the text fades (the root stays shown for that, without catching input) */
      document.body.style.setProperty('--cine-cap', '0px'); this._ck = null;
      // hand the camera back softly, looking the way the scene last looked
      if (g.camera && this.pose.ok) { const c = g.camera; _a.subVectors(this.pose.look, this.pose.pos); if (Math.hypot(_a.x, _a.z) > 1e-6) g.camYaw = Math.atan2(_a.x, _a.z); }
      g.camCur = null; g.camSmooth = 0.9; g.keys = {};
    } catch (e) { console.error('cine finish', e); }
    if (S.relock && g.relock && g.state === 'play' && !g.ended) g.relock();   /* the scene let go of the mouse: it takes it back, or the camera would be dead after every cut-scene until a click (which also bites) */
    this.pose.ok = false; this.log.push(['end', S.scene.id || '?', why, +S.T.toFixed(2)]); { const vo = this.g && this.g.story && this.g.story.vo; if (vo && vo.sceneEnd) vo.sceneEnd(S.scene.id, why); }   /* STORY:voice */
    { const au = this.g && this.g.audio; if (au && au.cutStop) { if (why === 'skip') au.cutStop(); else au.cutEnd(); } }   /* skipped: the scene's sounds stop with it */
    try { S.resolve({ why, skipped: why === 'skip' }); } catch (e) { /* resolved */ }
  }

  // ---------------------------------------------------------------- per frame (Game.step, real dt)
  update(rdt) {
    const S = this.active; if (!S) return; S.lastUpd = performance.now();
    try {
      rdt = Math.min(rdt, 0.1); S.real += rdt; S.T += rdt;
      // pad: any fresh button press skips
      const pad = this.g.pad; if (pad && pad.on && pad.cur && pad.prev) { for (let i = 0; i < 17; i++) if (pad.cur[i] > 0.5 && pad.prev[i] <= 0.5) { if (S.real >= (S.scene.skipAfter ?? 1)) { this.skip(); return; } break; } }
      if (S.i < S.shots.length) {
        S.st += rdt;
        while (S.i < S.shots.length && S.st >= (S.shots[S.i].dur || 0)) { this.fire(S, Infinity); const over = S.st - (S.shots[S.i].dur || 0); if (S.i + 1 >= S.shots.length) { S.st = S.shots[S.i].dur || 0; S.i = S.shots.length; break; } this.enterShot(S, S.i + 1); S.st = over; }
      }
      if (S.i >= S.shots.length) {   // all shots played: hold the last framing (optional), then finish
        const h = S.scene.hold; if (h && h.until && S.hold < (h.max ?? 5) && !h.until(S.ctx)) S.hold += rdt; else return this.finish('done');
      } else this.fire(S, S.st);
      const sh = this.shot(S), u = sh && sh.dur ? clamp(S.st / sh.dur, 0, 1) : 1;
      if (sh && sh.tick) sh.tick(S.ctx, u, rdt, this);
      if (!this.active) return;
      const want = clamp((sh && sh.timeScale) ?? S.scene.timeScale ?? 1, 0.03, 4); S.ts += (want - S.ts) * (1 - Math.exp(-(sh && sh.snapTime ? 60 : 9) * rdt)); this.timeScale = S.ts;
      this.overlay(S, rdt);
    } catch (e) { console.error('cine update', e); this.finish('error'); }
  }
  /** Game.step, before the monsters move: lock the player's input (scene.lockInput !== false); scene.drive(ctx) may then steer actors for this frame */
  input(P) {
    const S = this.active; if (!S || S.scene.lockInput === false) return false;
    if (P && !P.brain) { P.in.x = P.in.z = 0; P.in.breath = false; P.in.bite = false; }
    if (S.scene.drive) { try { S.scene.drive(S.ctx, this); } catch (e) { console.error('cine drive', e); } }
    return true;
  }
  shot(S) { return S.shots[Math.min(S.i, S.shots.length - 1)]; }
  enterShot(S, i) {
    S.i = i; S.st = 0; S.fired = new Set(); S.occK = 1; S.occY = 0; S.under = null; S.ux = 0; S.uy = undefined; const sh = S.shots[i]; if (!sh) return;
    if (this.pose.ok) { this.prev.pos.copy(this.pose.pos); this.prev.look.copy(this.pose.look); this.prev.fov = this.pose.fov; }
    if (sh.snapTime && sh.timeScale !== undefined) S.ts = sh.timeScale;
    this.log.push(['shot', S.scene.id || '?', i, +S.T.toFixed(2)]); if (i > 0 && this.g && this.g.audio) this.g.audio.play('cine_whoosh', null, null, 0.6);   /* a cut */
  }
  fire(S, t) {
    const sh = S.shots[S.i]; if (!sh || !sh.on) return;
    for (let k = 0; k < sh.on.length; k++) { const ev = sh.on[k]; if (S.fired.has(k) || (ev.t || 0) > t) continue; S.fired.add(k); if (t === Infinity && ev.skipLate) continue; this.run(S, ev); }
  }
  run(S, ev) {
    const f = this.actions[ev.do || (ev.fn ? 'fn' : '')]; if (!f) { console.warn('cine: unknown action', ev.do); return; }
    try { f(S.ctx, ev, this); } catch (e) { console.error('cine action ' + ev.do, e); }
  }

  // ---------------------------------------------------------------- actors / camera
  actor(ctx, at) {
    if (at === undefined || at === null) at = 'hero';
    if (typeof at === 'function') return at(ctx);
    if (typeof at === 'string') { const a = at === 'player' ? this.g.player : ctx.actors[at]; return typeof a === 'function' ? a(ctx) : a || this.g.player; }
    if (Array.isArray(at)) return { x: at[0], y: at[1], z: at[2], R: ctx.unit || 1, yaw: 0 };
    return at;
  }
  yawOf(S, name, a, live) { if (live || typeof name !== 'string') return a.yaw || 0; if (!S.yaw0.has(name)) S.yaw0.set(name, a.yaw || 0); return S.yaw0.get(name); }
  /** world point of a KEY: out = camera position; look = look-at point; returns fov */
  evalKey(S, k, out, look) {
    const ctx = S.ctx, a = this.actor(ctx, k.at), R = k.R || (a && a.R) || ctx.unit || 1, yaw = this.yawOf(S, k.at, a, k.follow), sy = Math.sin(yaw), cy = Math.cos(yaw);
    if (k.orbit) { const [ang, dist, h] = k.orbit; out.set(a.x + Math.sin(yaw + ang) * dist * R, a.y + h * R, a.z + Math.cos(yaw + ang) * dist * R); }
    else if (k.off) { const [r, u, f] = k.off; if (k.world) out.set(a.x + r * R, a.y + u * R, a.z + f * R); else out.set(a.x + (f * sy - r * cy) * R, a.y + u * R, a.z + (f * cy + r * sy) * R); }
    else out.set(a.x, a.y + 2 * R, a.z - 6 * R);
    this.lookAt(S, k.look === undefined ? { at: k.at, off: [0, 1.3, 0] } : k.look, look, a);
    return k.fov ?? 55;
  }
  lookAt(S, L, out, fallback) {
    const ctx = S.ctx; let at = L, off = null; if (L && !Array.isArray(L) && typeof L === 'object' && ('at' in L || 'off' in L) && !('x' in L)) { at = L.at; off = L.off; }
    const a = at === undefined ? fallback : this.actor(ctx, at), R = (L && L.R) || a.R || ctx.unit || 1;
    if (!off) { out.set(a.x, a.y + (a.R ? 1.2 * a.R : 0), a.z); return; }
    const yaw = this.yawOf(S, typeof at === 'string' ? at : null, a, L.follow), sy = Math.sin(yaw), cy = Math.cos(yaw), [r, u, f] = off;
    if (L.world) out.set(a.x + r * R, a.y + u * R, a.z + f * R); else out.set(a.x + (f * sy - r * cy) * R, a.y + u * R, a.z + (f * cy + r * sy) * R);
  }
  /** Game.updateCamera asks here first; true = the scene placed the camera */
  camera(cam, dt) {
    const S = this.active; if (!S) return false; const sh = this.shot(S); if (!sh || !sh.cam) return false;
    try {
      const u = sh.dur ? clamp(S.st / sh.dur, 0, 1) : 1, e = ease(sh.ease || 'inOut', u), C = sh.cam, P = this.pose; let fov;
      if (C.from || C.to) {
        const A = C.from || C.to, B = C.to || C.from;
        if (A.orbit && B.orbit && A.at === B.at && !A.off && !B.off) {   // orbit -> orbit: interpolate the polar coordinates (a real arc, not a chord)
          const k = Object.assign({}, B, { orbit: [lerp(A.orbit[0], B.orbit[0], e), lerp(A.orbit[1], B.orbit[1], e), lerp(A.orbit[2], B.orbit[2], e)], R: A.R && B.R ? lerp(A.R, B.R, e) : B.R });
          this.evalKey(S, Object.assign(k, { look: A.look }), _a, _b); const fa = A.fov ?? 55; this.evalKey(S, k.look === B.look ? k : Object.assign({}, k, { look: B.look }), _c, _d); P.pos.copy(_c); P.look.lerpVectors(_b, _d, e); fov = lerp(fa, B.fov ?? fa, e);
        } else { const fa = this.evalKey(S, A, _a, _b), fb = this.evalKey(S, B, _c, _d); P.pos.lerpVectors(_a, _c, e); P.look.lerpVectors(_b, _d, e); fov = lerp(fa, fb, e); }
      } else fov = this.evalKey(S, C, P.pos, P.look);
      // keep the lens above the ground / sea. SWIM: a shot that opens on a subject under the water films it under the water (kept off the sea floor), every other one
      // from over the surface; the side is chosen once per shot, and the lens never sits in the thin band at the waterline (no frame cut in half by the surface)
      const g = this.g, sub = this.actor(S.ctx, (C.to || C.from || C).at) || {}, R0 = sub.R || 1, band0 = Math.max(0.05 * R0, 3 * (cam.near || 0.1)); let gy = -1e9; if (S.under === null || S.under === undefined) S.under = !!sub.subm; else if (S.under && !sub.subm) { S.under = false; S.ux = 1; if (S.uy === undefined) S.uy = SEA - band0; }   /* the subject came up: the lens follows it out, eased across the surface (S.ux) */
      const band = band0, hw = (x, z) => (g.world && g.world.heightAt ? g.world.heightAt(x, z) : -1e9);
      if (S.under) { try { const fl = hw(P.pos.x, P.pos.z); if (P.pos.y < fl + 0.3 * R0) P.pos.y = fl + 0.3 * R0; } catch (e) { /* no ground query */ } if (P.pos.y > SEA - band) P.pos.y = SEA - band; S.uy = P.pos.y; }
      else {
        try { gy = Math.max(hw(P.pos.x, P.pos.z), g.city && g.city.groundY ? g.city.groundY(P.pos.x, P.pos.z) : -1e9); } catch (e) { /* no ground query */ }
        if (gy > -1e8 && P.pos.y < gy + 0.12 * R0) P.pos.y = gy + 0.12 * R0;
        const sea = S.ctx.sea; if (sea !== undefined && sea !== null && P.pos.y < sea + 0.2 * R0) P.pos.y = sea + 0.2 * R0; else if (Math.abs(P.pos.y - SEA) < band && hw(P.pos.x, P.pos.z) < SEA) P.pos.y = SEA + band;
        if (S.ux > 0) { const e = S.ux * S.ux * (3 - 2 * S.ux); P.pos.y = P.pos.y + (S.uy - P.pos.y) * e; S.ux = Math.max(0, S.ux - (dt || 1 / 30) / 0.8); }   /* coming out from under: eased up through the surface over 0.8 s */
      }
      if (sh.occlude !== false && S.scene.occlude !== false) this.unblock(S, P, R0, dt);
      // blend from the previous shot
      const bl = sh.blend || 0; if (bl > 0 && S.st < bl) { const b = ease('inOut', S.st / bl); P.pos.lerpVectors(this.prev.pos, P.pos, b); P.look.lerpVectors(this.prev.look, P.look, b); fov = lerp(this.prev.fov, fov, b); }
      P.fov = fov; P.ok = true;
      cam.position.copy(P.pos);
      const shk = (sh.shake ?? 1) * ((g.fx && g.fx.shake) || 0); if (shk > 0.01) { const a = shk * 0.035 * R0; cam.position.x += (Math.random() - 0.5) * a; cam.position.y += (Math.random() - 0.5) * a; cam.position.z += (Math.random() - 0.5) * a; }
      cam.lookAt(P.look); const dist = cam.position.distanceTo(P.look);
      cam.near = Math.max(1e-4, Math.min(0.12 * R0, 0.05 * dist)); cam.far = g.camFar ? g.camFar() : 40000; cam.fov = fov; cam.updateProjectionMatrix();
      return true;
    } catch (e) { console.error('cine camera', e); this.finish('error'); return false; }
  }

  /** a building between the subject and the lens: slide the lens toward the subject (snap in, ease back out) */
  unblock(S, P, R0, dt) {
    const c = this.g.city; if (!c || !c.solidAt) return; const L = P.look, C = P.pos, n = 14;
    const clear = (x, y, z) => { for (let i = 1; i <= n; i++) { const f = i / n; if (c.solidAt(L.x + (x - L.x) * f, L.y + (y - L.y) * f, L.z + (z - L.z) * f)) return Math.max(0.1, (i - 1) / n - 0.02); } return 1; };
    let k = 1, lift = 0;
    try {
      if (c.solidAt(L.x, L.y, L.z)) return;
      k = clear(C.x, C.y, C.z);
      if (k < 0.45) for (const h of [1.5, 3, 5]) { const kh = clear(C.x, C.y + h * R0, C.z); if (kh > 0.9) { k = 1; lift = h * R0; break; } }   /* too close to the subject: look over the roofs instead */
    } catch (e) { return; }
    S.occK = k < S.occK ? k : Math.min(k, S.occK + (dt || 0.016) * 0.8);
    S.occY = lift > (S.occY || 0) ? lift : Math.max(lift, (S.occY || 0) - (dt || 0.016) * 2 * R0);
    if (S.occY > 0) C.y += S.occY;
    if (S.occK < 0.999) { C.x = L.x + (C.x - L.x) * S.occK; C.y = L.y + (C.y - L.y) * S.occK; C.z = L.z + (C.z - L.z) * S.occK; }
  }
  // ---------------------------------------------------------------- 2D overlay (bars, fades, cards, captions) - driven per frame from scene time
  ensureDom() {
    if (this.dom) return;
    const st = document.createElement('style'); st.id = 'cine-css'; st.textContent = CSS; document.head.appendChild(st);
    const r = document.createElement('div'); r.id = 'cine'; r.setAttribute('aria-live', 'polite');
    r.innerHTML = '<div class="cb t"></div><div class="cb b"></div><div class="cf"></div><div class="cc"><div class="t0"></div><div class="t1"></div><div class="t2"></div></div><div class="cs"></div><div class="ck"></div>';
    document.body.appendChild(r);
    this.dom = { root: r, bars: [...r.querySelectorAll('.cb')], fade: r.querySelector('.cf'), card: r.querySelector('.cc'), t0: r.querySelector('.t0'), t1: r.querySelector('.t1'), t2: r.querySelector('.t2'), cap: r.querySelector('.cs'), skip: r.querySelector('.ck') };
  }
  overlay(S, rdt) {
    const d = this.dom, sh = this.shot(S), T = S.T;
    const bw = (sh && sh.bars !== undefined ? sh.bars : S.scene.letterbox !== false) ? 1 : 0; S.bars += (bw - S.bars) * (1 - Math.exp(-5 * rdt)); const bv = (1 - S.bars) * 100;
    d.bars[0].style.transform = `translateY(${-bv.toFixed(1)}%)`; d.bars[1].style.transform = `translateY(${bv.toFixed(1)}%)`; d.root.style.setProperty('--cbk', S.bars.toFixed(3));
    { const vk = innerWidth + 'x' + innerHeight; if (vk !== this._vk) { this._vk = vk; this._bh = d.bars[1].offsetHeight || 0; } const bh = Math.round(S.bars * this._bh); if (bh !== this._cb) { this._cb = bh; document.body.style.setProperty('--cine-b', bh + 'px'); } }   /* the voice subtitles (vo.js) sit above the lower bar too (bar height measured once per screen size) */
    const F = S.fade, fu = F.dur > 0 ? clamp((T - F.t0) / F.dur, 0, 1) : 1; F.a = lerp(F.from, F.to, ease('inOut', fu)); d.fade.style.opacity = F.a.toFixed(3); d.fade.style.background = F.col;
    for (const [c, el] of [[S.card, d.card], [S.cap, d.cap]]) {
      if (!c) { el.style.opacity = 0; continue; }
      const k = T - c.t0, fi = c.fin ?? 0.45, fo = c.fout ?? 0.6, a = k < 0 ? 0 : k < fi ? k / fi : k < fi + c.dur ? 1 : Math.max(0, 1 - (k - fi - c.dur) / fo);
      el.style.opacity = a.toFixed(3);
      if (el === d.card) { const s = 1.1 - 0.1 * ease('expoOut', clamp(k / 0.9, 0, 1)); el.style.transform = `${c.low ? '' : 'translateY(-50%) '}scale(${s.toFixed(4)})`; d.t1.style.letterSpacing = (0.04 + 0.05 * clamp(k / (fi + c.dur + fo), 0, 1)).toFixed(3) + 'em';
        el.style.setProperty('--ck', ease('expoOut', clamp((k - 0.15) / 0.9, 0, 1)).toFixed(3)); const u = clamp((k - 0.2) / 0.5, 0, 1); d.t2.style.opacity = d.t0.style.opacity = u.toFixed(3); d.t2.style.transform = `translateY(${((1 - ease('out', u)) * 8).toFixed(1)}px)`; }   /* the line under the title follows it in */
      else { const r = c.fin > 0.1 ? 1 - ease('out', clamp(k / c.fin, 0, 1)) : 0; el.style.transform = `translate(-50%,${(r * 6).toFixed(1)}px)`; }   /* a subtitle rises a few pixels as it fades in */
    }
    { const on = !!S.cap && Number(d.cap.style.opacity) > 0.02, vo = this._vo || (this._vo = document.getElementById('vo-sub')), vOn = !!(vo && vo.classList.contains('on')), key = (on ? d.cap.textContent : '') + '|' + (vOn ? vo.textContent : '');
      if (key !== this._ck) { this._ck = key; const h = on ? d.cap.offsetHeight + 8 : 0, hv = vOn ? vo.offsetHeight + 8 : 0; document.body.style.setProperty('--cine-cap', h + 'px'); d.root.style.setProperty('--caph', h + hv + 'px'); } }   /* a low card clears both subtitles */   /* a voice subtitle during the scene stacks above the scene's own, never on it */
    if (S.scene.skippable !== false && S.real >= (S.scene.skipAfter ?? 1) && !d.skip.classList.contains('on')) { const g = this.g; if (g) d.skip.textContent = g.touchMode ? 'Tap to skip' : g.pad && g.pad.on ? 'Press any button to skip' : 'Press any key to skip'; /* STORY:pad the hint names the input in use when it shows */ d.skip.classList.add('on'); }
  }
  card(ev) { const S = this.active; if (!S) return; { const vo = this.g && this.g.story && this.g.story.vo; if (vo && ev.title) vo.cue(ev.title); } /* STORY:voice */ if (this.g && this.g.audio) this.g.audio.play('cine_impact', null, null, 0.85); const d = this.dom; let sub = ev.sub || '', kick = ev.kicker || ''; { const m = !kick && /^(CHAPTER\s+\w+)\s*[·:\-]\s*(.+)$/.exec(sub); if (m) { kick = m[1]; sub = m[2]; } }   /* 'CHAPTER 3 · THE CITY': the chapter number above the title, the act under it */
    d.t0.textContent = kick; d.t1.textContent = ev.title || ''; d.t2.textContent = sub; d.t2.style.display = sub ? '' : 'none'; d.t2.style.opacity = d.t0.style.opacity = 0; d.card.className = 'cc ' + (ev.style || '') + ((ev.title || '').length > 13 ? ' long' : '') + (kick ? ' kick' : '') + (ev.pos === 'low' ? ' low' : ''); d.card.style.top = ev.pos === 'low' ? '' : ev.pos === 'high' ? '30%' : '50%'; S.card = { t0: S.T, dur: ev.dur ?? 2.5, fin: ev.fin, fout: ev.fout, low: ev.pos === 'low' }; }
  caption(ev) { const S = this.active; if (!S) return; let said = 0; { const vo = this.g && this.g.story && this.g.story.vo; if (vo && ev.text) said = vo.cue(ev.text) || 0; } /* STORY:voice a recorded caption is said as it appears and stays up for as long as it is being said */ const was = S.cap && Number(this.dom.cap.style.opacity) > 0.5; this.setCap(ev.text || ''); S.cap = { t0: S.T, dur: Math.max(ev.dur ?? 2.5, said ? said + 0.2 : 0), fin: was ? 0.06 : 0.22, fout: 0.35 }; }   /* one caption straight after another: a cut, not a blink through black */
  /** a subtitle line: 'SPEAKER: words' shows the speaker as a tag; a short all-caps word alone (a countdown) is shown big */
  setCap(text) { const el = this.dom.cap, m = /^([A-Z][A-Z0-9 .'’&\-]{0,22}):\s+(.+)$/.exec(text), big = !m && text.length <= 8 && /^[A-Z0-9 !.]+$/.test(text); el.textContent = ''; el.classList.toggle('big', big); const ln = document.createElement('span'); ln.className = 'ln'; if (m) { const w = document.createElement('span'); w.className = 'who'; w.textContent = m[1]; ln.appendChild(w); } ln.appendChild(document.createTextNode(m ? m[2] : text)); el.appendChild(ln); }
  fadeTo(ev) { const S = this.active; if (!S) return; const F = S.fade; F.from = F.a; F.to = ev.alpha ?? (ev.to === null || ev.to === 'none' ? 0 : 1); F.t0 = S.T; F.dur = ev.dur ?? 0.5; if (ev.to && ev.to !== 'none') F.col = ev.to === 'black' ? '#000' : ev.to === 'white' ? '#fff' : ev.to; }
}

// ---------------------------------------------------------------- built-in actions
const posOf = (cine, ctx, ev) => { const a = cine.actor(ctx, ev.who); if (!a) return null; const R = a.R || 1, m = a.mouthPos && ev.mouth !== false ? a.mouthPos : null; return m ? { x: m.x, y: m.y, z: m.z, R } : { x: a.x, y: a.y + (ev.h ?? 1.2) * R, z: a.z, R }; };
export const ACTIONS = {
  roar(ctx, ev, cine) { const m = cine.actor(ctx, ev.who); if (!m || !m.alive) return; m.roarT = Math.max(m.roarT || 0, ev.dur ?? 1.6); if (ev.sfx !== false) ctx.g.sfx('roar', m.x, m.z, ev.vol ?? 1, m.R); if (ev.shake !== 0) ctx.g.fx.addShake(ev.shake ?? 0.6); },
  gulp(ctx, ev, cine) { const m = cine.actor(ctx, ev.who); if (!m) return; m.eatT = Math.max(m.eatT || 0, ev.dur ?? 1); ctx.g.sfx(ev.name || 'gulp', m.x, m.z, ev.vol ?? 1, m.R); },
  sfx(ctx, ev, cine) { const a = ev.who ? cine.actor(ctx, ev.who) : null; const au = ctx.g.audio; if (!au) return; if (a) au.play(ev.name, a.x, a.z, ev.vol ?? 1, a.R); else au.play(ev.name, null, null, ev.vol ?? 1); },
  stinger(ctx, ev) { const au = ctx.g.audio; if (au && au.stinger) au.stinger(ev.name); },
  shake(ctx, ev) { ctx.g.fx.addShake(ev.amt ?? 0.8); },
  flash(ctx, ev, cine) { const p = posOf(cine, ctx, ev); if (p) ctx.g.fx.flash(p.x, p.y, p.z, (ev.size ?? 3) * p.R, ev.col ?? 0xfff0c0); },
  ring(ctx, ev, cine) { const a = cine.actor(ctx, ev.who); if (a) { let y = a.y + (ev.h ?? 0.4) * (a.R || 1); if (a.swim && a.swim.on && !a.subm) y = Math.max(y, SEA + 0.05 * (a.R || 1)); /* SWIM: a swimmer's ring on the water, not under it */ ctx.g.fx.ring(a.x, y, a.z, (ev.size ?? 5) * (a.R || 1), ev.col ?? 0xffffff, ev.life ?? 0.9); } },
  card(ctx, ev, cine) { cine.card(ev); },
  caption(ctx, ev, cine) { cine.caption(ev); },
  fade(ctx, ev, cine) { cine.fadeTo(ev); },
  haptic(ctx, ev) { try { if (window.dmHaptic) window.dmHaptic(ev.ms ?? 40); } catch (e) { /* none */ } },
  fn(ctx, ev, cine) { if (ev.fn) ev.fn(ctx, ev, cine); },
};
