/* PERFORMANCE TEST (round 33): Settings, "Performance test", or ?bench=1. Six fixed scenes in two worlds built from one seed; the camera and the monsters follow fixed paths in real time, so a slow
   machine shows fewer frames of the same film and finishes in the same time. Per scene: frames per second, the slowest 1 %, the worst frame, how long the processor (CPU) and the graphics card (GPU) worked
   on a frame, the speed without the limit of the display ("flat out": the same picture drawn again and again), draw calls, triangles, hitches and shaders compiled in play.
   Nothing is sent; only whether the computer passed at Ultra is kept (js/ultrarule.js). The test replaces a few methods of the running Game (its own properties) and takes them away again at the end; it never ends a match, so no record is written. */
import { rToMass } from './util.js';
import { SEA } from './world.js';
import { LO } from './model_fx.js';
import { QUALITY } from './game.js';
import { passed } from './ultrarule.js';
import { meleeClear } from './melee.js'; import { release } from './melee_grab.js'; import { lockEnd } from './clinch.js'; import { meleeCamReset } from './meleecam.js'; import { armReset } from './camarm.js';

export const BENCH_V = 1;
const lerp = (a, b, k) => a + (b - a) * k, ease = (k) => k * k * (3 - 2 * k);
const COAST = 1.2;                 /* the side of the island the beach scenes are on */
const ROADX = 42;

/** a repeatable stand-in for Math.random while the test runs */
export function rngOf(seed) { let a = seed >>> 0; return () => { a = (a + 0x6d2b79f5) >>> 0; let t = a; t = Math.imul(t ^ (t >>> 15), t | 1); t ^= t + Math.imul(t ^ (t >>> 7), t | 61); return ((t ^ (t >>> 14)) >>> 0) / 4294967296; }; }

/* ---- numbers (pure, tested) ---- */
export function stats(iv) {
  const s = iv.slice().sort((a, b) => a - b), n = s.length; if (!n) return { n: 0, avg: 0, low: 0, worst: 0, med: 0, p95: 0, hit: 0 };
  const sum = s.reduce((a, b) => a + b, 0), k = Math.max(1, Math.ceil(n * 0.01)), tail = s.slice(n - k), med = s[n >> 1], lim = Math.max(50, 3 * med);
  return { n, avg: 1000 * n / sum, low: 1000 * k / tail.reduce((a, b) => a + b, 0), worst: s[n - 1], med, p95: s[Math.min(n - 1, Math.floor(n * 0.95))], hit: s.filter((v) => v > lim).length };
}
const mean = (a) => (a.length ? a.reduce((x, y) => x + y, 0) / a.length : null), p95 = (a) => { if (!a.length) return null; const s = a.slice().sort((x, y) => x - y); return s[Math.min(s.length - 1, Math.floor(s.length * 0.95))]; };
/** what the numbers mean, in plain words. rows: results of the scenes; o: { soft, q, up } */
export function verdict(rows, o = {}) {
  const r = rows.filter((x) => x.n > 0); if (!r.length) return ['The test was stopped before anything could be measured.'];
  const w = r.reduce((a, b) => (b.flat > a.flat ? b : a)), out = [], f = Math.round(1000 / w.flat);
  if (o.soft) out.push('The browser is drawing WITHOUT the graphics card. Switch on hardware acceleration in the browser settings, restart it and run the test again: these numbers say nothing about this PC.');
  else if (w.flat <= 8.4) out.push('Plenty of power: even the heaviest scene (' + w.name + ') could run at about ' + f + ' frames per second.' + (o.up ? ' Try the next higher graphics level.' : ''));
  else if (w.flat <= 13.4) out.push('Smooth: every scene can hold 60 frames per second with some reserve. The heaviest is ' + w.name + ' (about ' + f + ' without the limit of the display).');
  else if (w.flat <= 16.8) out.push('Just enough: 60 frames per second is reached everywhere, with little to spare in ' + w.name + '.');
  else if (w.flat <= 34) out.push('Playable, not smooth: ' + w.name + ' runs at about ' + f + ' frames per second. A lower graphics level will feel better.');
  else out.push('Too heavy for this PC: ' + w.name + ' runs at about ' + f + ' frames per second. Choose a lower graphics level.');
  if (!o.soft && w.gpu !== null && w.flat > 8.4) out.push(w.gpu > w.cpu * 1.15 ? 'The graphics card is the limit there.' : w.cpu > w.gpu * 1.15 ? 'The processor is the limit there: lower graphics help little.' : 'Graphics card and processor are about equally busy there.');
  const h = r.reduce((a, b) => a + b.hit, 0), sh = r.reduce((a, b) => a + b.shaders, 0); if (h) out.push(h + (h === 1 ? ' hitch' : ' hitches') + ' (single slow frames)' + (sh ? ', and ' + sh + ' shaders were compiled during the scenes' : '') + '.'); else if (sh) out.push(sh + ' shaders were compiled during the scenes, without a visible hitch.');
  if (r.some((x) => x.cut)) out.push('Some scenes were interrupted by another window and started again.');
  return out;
}
const n1 = (v) => (v === null || v === undefined || !isFinite(v) ? '-' : v >= 100 ? String(Math.round(v)) : v.toFixed(1));
/** the text of the Copy button */
export function report(res) {
  const i = res.info, L = ['DEEPMAW performance test v' + BENCH_V + ' | ' + i.q + ' | ' + i.w + 'x' + i.h + ' (window ' + i.cw + 'x' + i.ch + ', ratio ' + i.pr + ' of ' + i.dpr + ') | display ' + i.hz + ' Hz | msaa ' + i.msaa,
    'GPU: ' + i.gpu, i.browser + ' | ' + i.cores + ' threads' + (i.timer ? '' : ' | no GPU timer') + (i.beta ? ' | beta' : ''),
    'scene | fps | 1% low | worst ms | gpu ms avg/p95 | cpu ms avg/p95 | flat-out ms | hitches | new shaders | draw calls | tris k | first-look ms/shaders | frames'];
  for (const r of res.rows) L.push([r.name, n1(r.avg), n1(r.low), n1(r.worst), n1(r.gpu) + '/' + n1(r.gpu95), n1(r.cpu) + '/' + n1(r.cpu95), n1(r.flat), r.hit, r.shaders, r.calls, Math.round(r.tris / 1000), n1(r.first) + '/' + r.firstSh, r.n].join(' | '));
  if (res.load) L.push('loading s: ' + res.load.map((v) => v.toFixed(1)).join(', ')); if (res.stopped) L.push('(stopped early)');
  return L.concat(res.verdict).join('\n');
}
export function gpuInfo(gl) {
  let name = ''; try { const x = gl.getExtension('WEBGL_debug_renderer_info'); name = String(gl.getParameter(x ? x.UNMASKED_RENDERER_WEBGL : gl.RENDERER)); } catch (e) { /* hidden by the browser */ }
  return { name: name || 'unknown', soft: /swiftshader|llvmpipe|basic render|software/i.test(name) };
}
const browser = () => { const u = navigator.userAgent || '', m = /(Edg|OPR|Firefox)\/(\d+)/.exec(u) || /(Chrome)\/(\d+)/.exec(u) || /Version\/(\d+).*(Safari)/.exec(u); const os = /Windows/.test(u) ? 'Windows' : /Mac OS/.test(u) ? 'Mac' : /Android/.test(u) ? 'Android' : /Linux/.test(u) ? 'Linux' : ''; return (m ? (m[2] === 'Safari' ? 'Safari ' + m[1] : m[1].replace('Edg', 'Edge').replace('OPR', 'Opera') + ' ' + m[2]) : 'browser') + ' on ' + (os || 'unknown'); };

/* ---- GPU time of a frame (EXT_disjoint_timer_query_webgl2: Chrome and Edge on a PC) ---- */
class GpuTimer {
  constructor(gl) { this.gl = gl; this.x = gl.getExtension('EXT_disjoint_timer_query_webgl2'); this.q = []; this.free = []; this.cur = null; this.ms = []; }
  begin() { if (!this.x || this.q.length > 8) return; const q = this.free.pop() || this.gl.createQuery(); this.gl.beginQuery(this.x.TIME_ELAPSED_EXT, q); this.cur = q; }
  end() { if (!this.cur) return; this.gl.endQuery(this.x.TIME_ELAPSED_EXT); this.q.push(this.cur); this.cur = null; }
  poll() { if (!this.x) return; const gl = this.gl, bad = gl.getParameter(this.x.GPU_DISJOINT_EXT); while (this.q.length && (bad || gl.getQueryParameter(this.q[0], gl.QUERY_RESULT_AVAILABLE))) { const q = this.q.shift(); if (!bad) this.ms.push(gl.getQueryParameter(q, gl.QUERY_RESULT) / 1e6); this.free.push(q); } }
  dispose() { this.end(); for (const q of this.q.concat(this.free)) this.gl.deleteQuery(q); this.q = []; this.free = []; }
}

/* ---- the scenes. prep(g): once; at(g, k, dt): before each step, k = 0..1 through the scene; cam(g, k): own camera (else the player's); after(g, k, t) ---- */
function put(g, P, R, x, z, y) { P.mass = P.massTarget = rToMass(R); P.R = R; P.peakR = Math.max(P.peakR || 0, R); P.hp = 1; P.stun = 0; P.x = x; P.z = z; P.y = y ?? g.world.heightAt(x, z); }
const keep = (P, R) => { P.mass = P.massTarget = rToMass(R); P.R = R; if (P.hp < 0.6) P.hp = 0.6; P.downed = 0; P.alive = true; };
function fight(name, R, x, z, boom) {
  return { name, world: 1, secs: 1.25, prep(g) {
    const [P, O] = g.monsters; O.model.group.visible = true; put(g, P, R, x, z); put(g, O, R * 0.92, x + 1.4 * R, z + 1.6 * R); P.yaw = Math.atan2(O.x - x, O.z - z); O.yaw = P.yaw + Math.PI; g.elapsed = Math.max(g.elapsed, 999); for (const id in P.lvl) P.lvl[id] = 3; this.n = 0;
    this.list = g.city.buildings.filter((b) => b.count > 0).map((b) => [Math.hypot(b.cx - x, b.cz - z), b]).sort((a, b) => a[0] - b[0]).slice(0, 14).map((a) => a[1]);
  }, at(g, k) {
    const [P, O] = g.monsters; keep(P, R); keep(O, R * 0.92); if (Math.hypot(P.x - x, P.z - z) > 2.5 * R) { P.x = lerp(P.x, x, 0.1); P.z = lerp(P.z, z, 0.1); } if (Math.hypot(O.x - P.x, O.z - P.z) > 3.4 * R) { O.x = lerp(O.x, P.x + 1.5 * R, 0.1); O.z = lerp(O.z, P.z + 1.5 * R, 0.1); }
    const c = (k * 4) % 1; g.keys = c < 0.45 ? { KeyF: true } : { KeyW: c < 0.6 }; if (c >= 0.45 && c < 0.5) P.in.bite = true; g.camYaw = Math.atan2(O.x - P.x, O.z - P.z) + 0.5 * Math.sin(k * 6.283); g.camPitch = 0.34;
  }, after(g, k) { const want = Math.floor(k * 9); if (want > this.n) { this.n = want; const b = this.list[want % this.list.length]; if (b) g.destroy.explode(b.cx, b.baseY + Math.min(b.topY - b.baseY, 2 * R) * 0.5, b.cz, boom, 1, g.player); } } };
}
export const SCENES = [
  { name: 'Street at night in the rain', world: 0, secs: 1, prep(g) { put(g, g.player, 0.8, ROADX, -70); }, at(g, k) { const P = g.player; keep(P, 0.8); P.x = ROADX; P.z = lerp(-70, 50, k); P.y = g.world.heightAt(P.x, P.z); P.yaw = 0; g.keys = { KeyW: true }; g.camYaw = 0.45 * Math.sin(k * 6.283); g.camPitch = 0.2; } },
  { name: 'Skyline from the harbour', world: 1, secs: 1, prep(g) { const r = g.world.coastR(COAST) + 60; put(g, g.player, 20, Math.cos(COAST) * r, Math.sin(COAST) * r, SEA - 14) /* a tall hero: the air is as clear as it gets for one */; }, at(g) { const P = g.player, r = g.world.coastR(COAST) + 60; keep(P, 20); P.x = Math.cos(COAST) * r; P.z = Math.sin(COAST) * r; g.keys = {}; },
    cam(g, k) { const a = COAST - 0.35 + 0.7 * k, r = g.world.coastR(a) + 95, c = g.camera, m = g.city.center; c.position.set(Math.cos(a) * r, SEA + 9 + 28 * ease(k), Math.sin(a) * r); c.lookAt(m.x, 45, m.z); c.near = 0.5; c.far = g.camFar(); c.fov = 55; c.updateProjectionMatrix(); } },
  { name: 'Beach', world: 1, secs: 1, prep(g) { const r = g.world.coastR(COAST) - 7; put(g, g.player, 2, Math.cos(COAST) * r, Math.sin(COAST) * r); }, at(g, k) { const P = g.player, a = COAST + 0.03 * k, r = g.world.coastR(a) - 7; keep(P, 2); P.x = Math.cos(a) * r; P.z = Math.sin(a) * r; P.y = g.world.heightAt(P.x, P.z); g.keys = { KeyW: true }; const out = Math.atan2(Math.cos(a), Math.sin(a)); g.camYaw = out + lerp(-1.3, 1.1, k); g.camPitch = 0.16; } },
  fight('Fight, 18 m tall', 8, ROADX, 40, 9), fight('Fight, 140 m tall', 60, 0, 40, 30),
  { name: 'Deep sea', world: 1, secs: 1, prep(g) { const W = g.world, P = g.player; let q = null; for (let d = 60; d < 420 && !q; d += 12) for (let i = 0; i < 24 && !q; i++) { const a = COAST + i * 0.2618, c = W.coastR(a) + d, x = Math.cos(a) * c, z = Math.sin(a) * c, h = W.heightAt(x, z); if (h < -34) q = [x, z, h, a]; } if (!q) { const a = COAST, c = W.coastR(a) + 300, x = Math.cos(a) * c, z = Math.sin(a) * c; q = [x, z, W.heightAt(x, z), a]; }
    this.q = q; put(g, P, 2, q[0], q[1], SEA - 1.6); const O = g.monsters[1]; if (O) { O.x = 0; O.z = 0; O.y = W.heightAt(0, 0); } this.dive = 0; },
  at(g, k) { const P = g.player, q = this.q, S = g.swim; keep(P, 2); if (P.swim && P.swim.on && !P.swim.dive && this.dive < 6 && S.input) { this.dive++; S.input.press(); } const a = q[3] + 1.57; P.x = q[0] + Math.cos(a) * 26 * k; P.z = q[1] + Math.sin(a) * 26 * k; if (P.swim && P.swim.dive) { P.y = Math.max(q[2] + 5, SEA - 13); if (P.swim.vyS) P.swim.vyS = 0; } g.keys = { KeyW: true }; g.camYaw = Math.atan2(Math.cos(a), Math.sin(a)) + 0.7 * Math.sin(k * 6.283); g.camPitch = 0.2; } },
];
const WORLDS = [{ mood: 'night', weather: 'rain', rivals: [] }, { mood: 'day', weather: 'clear', rivals: [{ pal: 'gormaul', diff: 'hard' }] }];
const cfgOf = (w) => ({ mode: 'free', seed: 7, mood: w.mood, size: 1, density: 1, timer: 0, military: false, startR: 1.1, growth: 1, hero: 'deepmaw', rivals: w.rivals, reach: 'city', startTier: 0, weather: w.weather, truce: 0, seedSet: true, bench: true });

const raf = () => new Promise((r) => { let done = 0; const f = (t) => { if (!done) { done = 1; r(t); } }; requestAnimationFrame(f); });
let running = null;
export const benchRunning = () => !!running;
/** a scene starts afresh: a bite, a hold, a shoving match or a meal of the scene before ends here. The rival is put elsewhere while it still had its teeth in the hero, and the camera then backed off by its size to keep it in the picture: the deep sea was filmed from 130 to 330 m away */
function fresh(g) { for (const r of g._grabs || []) release(g, r, false); if (g._grabs) g._grabs.length = 0; for (const m of g.monsters) { if (m.lock) lockEnd(g, m.lock); meleeClear(m); m.in.bite = false; } if (g.swallowAnims) g.swallowAnims.length = 0; g.camDist = 0; meleeCamReset(); armReset(); }
/** run the test. o: { q quality, secs seconds a scene, only [scene numbers], settle seconds, onPhase(text, k, loading), onScene(name, game) } -> results, also when it was stopped with stopBench() */
export async function runBench(g, o = {}) {
  if (running) return null; const secs = o.secs || 9, say = o.onPhase || (() => {}), sav = { q: g.quality, raf: g.raf, rnd: Math.random, auto: g.renderer.info.autoReset, muted: g.audio && g.audio.muted, hud: g.hud }; const J = (running = { stop: false });
  const I = g.renderer.info, gl = g.renderer.getContext(), px = new Uint8Array(4), tm = new GpuTimer(gl), rows = [], load = [];
  const list = (o.only || SCENES.map((_, i) => i)).map((i) => SCENES[i]); let S = null, k = 0, hidden = false;
  const vis = () => { if (document.hidden) hidden = true; }; document.addEventListener('visibilitychange', vis);
  const lastId = () => { let m = 0; for (const p of I.programs || []) if (p.id > m) m = p.id; return m; };
  /* the game's own loop rests; a click, a key or a lost focus does not reach it */
  g.raf = () => {}; const own = { benching: true /* the coach teaches nobody here (js/coach.js) */, setPaused() {}, requestLock() {}, checkEnd() {} }; Object.assign(g, own);
  /* the camera: put over the one of the running match (js/swim.js has its own there and takes it away with the match) */
  const camOn = () => { const own1 = Object.prototype.hasOwnProperty.call(g, 'updateCamera') ? g.updateCamera : null, base = g.updateCamera; if (base.benchOver !== undefined) return; const f = function (dt, still) { if (S && S.cam) { S.cam(this, k); this.camera.updateMatrixWorld(); } else base.call(this, dt, still); }; f.benchOver = own1; g.updateCamera = f; };
  const camOff = () => { const f = Object.prototype.hasOwnProperty.call(g, 'updateCamera') ? g.updateCamera : null; if (f && f.benchOver !== undefined) { if (f.benchOver) g.updateCamera = f.benchOver; else delete g.updateCamera; } };
  const at = (dt) => { const P = g.player, x = P.x, y = P.y, z = P.z, c = g.camTarget; S.at(g, k, dt); c.x += P.x - x; c.y += P.y - y; c.z += P.z - z; };   /* the camera's target goes along with a body that is carried on its path: at a few frames per second it would be left behind */
  const one = (dt, timed) => { at(dt); g.mouse.dx = g.mouse.dy = 0; g.zoom = 1; g.slowT = 0; const c0 = performance.now(); g.step(dt); if (S && S.after) S.after(g, k); g.fade = g.fadeTarget = 1; I.reset(); if (timed) tm.begin(); try { g.render(dt); } finally { if (timed) tm.end(); } return performance.now() - c0; };
  const sync = () => gl.readPixels(0, 0, 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, px);
  let err = null;
  try {
    Math.random = rngOf(4242); if (o.q && o.q !== g.quality) g.setQuality(o.q); g.governor.enabled = false; sav.lv = g.governor.level; g.governor.force(0); /* SPEED: the test runs at full level whatever level the last match ended at */ I.autoReset = false; let world = -1;
    for (let i = 0; i < list.length && !J.stop; i++) {
      S = list[i];
      if (S.world !== world) { world = S.world; const s = S, t0 = performance.now(); S = null; say('Building the world…', i / list.length, true); await g.build(cfgOf(WORLDS[world]), (p) => say('Building the world… ' + Math.round(p * 100) + ' %', i / list.length, true)); load.push((performance.now() - t0) / 1000); if (J.stop) break;
        g.begin(); camOn(); g.governor.enabled = false; g.hud.showHud(false); g.paused = false; for (let n = 0; n < 400 && g.monsters.some((m) => m.intro > 0) && performance.now() - t0 < 60000; n++) { g.step(1 / 30); if (n % 20 === 19) await raf(); } S = s; }
      /* settle: the scene is set and drawn unmeasured until its models and shaders are in; what that costs is the "first look" */
      let cut = 0, r = null; do {
        hidden = false; k = 0; say(S.name, i / list.length, false); fresh(g); S.prep(g); { const P = g.player; g.camTarget.set(P.x, P.y + 1.25 * P.R, P.z); } g.camSmooth = 0; g.camCur = null; g._armDd = undefined; for (let n = 0; n < 60 && !J.stop; n++) { at(1 / 30); g.slowT = 0; g.step(1 / 30); if (n % 15 === 14) await raf(); } /* two seconds of the world: camera arm, bodies, water */ const id0 = lastId(), T1 = performance.now(), lim = (o.settle ?? 2.5) * 1000; let first = 0, n = 0;
        while (!J.stop && (n < 3 || performance.now() - T1 < lim || (S.wait && S.wait(g) && performance.now() - T1 < 3 * lim))) { const a = performance.now(); one(1 / 30, false); sync(); first = Math.max(first, performance.now() - a); n++; await raf(); if (performance.now() - T1 > 4 * lim) break; }
        const firstSh = lastId() - id0; if (J.stop) break;
        /* measured */
        const iv = [], cpu = [], sh0 = lastId(); let calls = 0, tris = 0, last = await raf(); const T = secs * (S.secs || 1) * 1000, t0 = last; tm.ms.length = 0;
        while (!J.stop && !hidden) { const now = last - t0; if (now >= T && iv.length >= 3) break; if (now > 3 * T) break; k = Math.min(1, now / T); const dt = Math.min(0.05, iv.length ? iv[iv.length - 1] / 1000 : 1 / 60); cpu.push(one(Math.max(0.001, dt), true)); calls = Math.max(calls, I.render.calls); tris = Math.max(tris, I.render.triangles); say(S.name, (i + k) / list.length, false); const t = await raf(); tm.poll(); iv.push(Math.max(0.1, t - last)); last = t; }
        if (hidden) { cut++; while (document.hidden && !J.stop) await new Promise((q) => setTimeout(q, 300)); if (cut < 4) continue; }
        const shaders = lastId() - sh0; if (o.onScene) await o.onScene(S.name, g);
        /* flat out: the last picture again and again, waiting for the graphics card only at the end */
        let flat = 0; if (!J.stop) { sync(); const a = performance.now(); g.render(1 / 60); sync(); const d = performance.now() - a, m = Math.max(2, Math.min(60, Math.floor(500 / Math.max(1, d)))), b = performance.now(); for (let q = 0; q < m; q++) g.render(1 / 60); sync(); flat = (performance.now() - b) / m; await raf(); tm.poll(); }
        const st = stats(iv), cs = mean(cpu), gm = mean(tm.ms);
        r = { name: S.name, ...st, cpu: cs, cpu95: p95(cpu), gpu: gm, gpu95: p95(tm.ms), flat: Math.max(flat, cs || 0) /* drawing without the display's limit, or the whole processor time of a frame if that is longer */, shaders, calls, tris, first, firstSh, cut }; break;
      } while (!J.stop);
      if (r && r.n > 0) rows.push(r); g.keys = {};
    }
  } catch (e) { err = e; console.error('performance test', e); }
  const gi = gpuInfo(gl), c = g.canvas, Q = g.Q, info = { q: Q.name, sea: ['old', 'plain', 'full'][Q.sea] || '', w: c.width, h: c.height, cw: window.innerWidth, ch: window.innerHeight, pr: +g.pr.toFixed(2), dpr: +(window.devicePixelRatio || 1).toFixed(2), hz: g.displayHz, msaa: Q.msaa, gpu: gi.name, soft: gi.soft, browser: browser(), cores: navigator.hardwareConcurrency || 0, timer: !!tm.x };
  /* everything back */
  document.removeEventListener('visibilitychange', vis); tm.dispose(); Math.random = sav.rnd; I.autoReset = sav.auto; for (const n in own) delete g[n]; camOff(); g.keys = {}; g.state = 'idle'; g.camera.fov = 62; try { g.audio.stopMusic(); if (g.audio.loop) g.audio.loop('breath', false); } catch (e) { /* no sound */ }
  if (g.quality !== sav.q) g.setQuality(sav.q); else if (g.governor) { g.governor.force(sav.lv || 0); g.governor.enabled = true; g.governor.reset(); }
  g.raf = sav.raf; g.lastTs = performance.now(); requestAnimationFrame(g.raf); running = null;
  const order = ['mobile', 'low', 'medium', 'high', 'ultra'], res = { info, rows, load, stopped: J.stop, error: err ? String(err.message || err) : null }; res.verdict = verdict(rows, { soft: gi.soft, up: order.slice(order.indexOf(o.q || sav.q) + 1).some((q) => QUALITY[q]) }); if (err) res.verdict.unshift('The test broke off: ' + res.error); if (info.q === QUALITY.ultra.name) { const v = passed(res); if (v) res.verdict.push(v); } res.text = report(res); return res;
}
export function stopBench() { if (running) running.stop = true; }

/* ---- the screens ---- */
const CSS = `#bench{position:fixed;inset:0;z-index:70;font-family:var(--ui,system-ui,sans-serif);color:#ece5d3;pointer-events:none}#bench.hidden{display:none}#bench .bx{pointer-events:auto}
#bench .bn-card{position:absolute;inset:0;margin:auto;width:min(960px,94vw);height:fit-content;max-height:92vh;overflow:auto;box-sizing:border-box;padding:26px 30px;background:rgba(9,14,18,.94);border:1px solid rgba(236,229,211,.2);border-radius:8px}
#bench h2{margin:0 0 8px;font-size:24px;letter-spacing:.02em}#bench p{margin:8px 0;font-weight:500;font-size:15px;line-height:1.45;max-width:62em}#bench .bn-row{display:flex;flex-wrap:wrap;gap:8px;align-items:center;margin:16px 0 0}
#bench button{font:700 15px/1 inherit;font-family:inherit;color:#ece5d3;background:rgba(236,229,211,.07);border:1px solid rgba(236,229,211,.3);border-radius:5px;padding:11px 16px;cursor:pointer}#bench button:hover,#bench button:focus-visible{border-color:#56e3ff;outline:none}#bench button.on{border-color:#56e3ff;color:#56e3ff}#bench button.pri{background:#56e3ff;color:#06222b;border-color:#56e3ff}
#bench table{font-weight:500;border-collapse:collapse;width:100%;margin-top:14px;font-size:14px;font-variant-numeric:tabular-nums}#bench th,#bench td{padding:6px 8px;text-align:right;border-bottom:1px solid rgba(236,229,211,.14);white-space:nowrap}#bench th{font-size:12px;color:rgba(236,229,211,.62);font-weight:700;white-space:normal;vertical-align:bottom}#bench th:first-child,#bench td:first-child{text-align:left;white-space:normal}
#bench .bn-bar{position:absolute;left:0;right:0;bottom:0;display:flex;gap:14px;align-items:center;padding:10px 16px;background:rgba(0,0,0,.6);font-size:14px}#bench .bn-bar i{flex:1;height:4px;border-radius:2px;background:rgba(255,255,255,.18);overflow:hidden}#bench .bn-bar i b{display:block;height:100%;width:0;background:#56e3ff}
#bench.load{background:#05090c}#bench textarea{width:100%;height:120px;box-sizing:border-box;margin-top:12px;background:#05090c;color:#cfd8d6;border:1px solid rgba(236,229,211,.2);font:12px/1.4 monospace}#bench .dim{color:rgba(236,229,211,.62);font-size:13px}`;
let el = null; const esc = (s) => String(s).replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[c]);
const LEVELS = () => (LO ? ['mobile', 'low'] : ['medium', 'high', 'ultra']).filter((q) => QUALITY[q]);
/** o: { q start level, start(): the menu goes away, done(): back to the menu, busy(): true while something else loads } */
export function openBench(g, o) {
  if (running || (el && !el.classList.contains('hidden'))) return;
  if (!el) { const st = document.createElement('style'); st.textContent = CSS; document.head.appendChild(st); el = document.createElement('div'); el.id = 'bench'; document.body.appendChild(el); }
  let q = LEVELS().includes(o.q) ? o.q : LEVELS()[0], began = false; const close = () => { el.classList.add('hidden'); el.innerHTML = ''; document.removeEventListener('keydown', esck, true); if (began) o.done(); };
  const esck = (e) => { if (e.code !== 'Escape') return; e.preventDefault(); e.stopPropagation(); if (running) stopBench(); else close(); }; document.addEventListener('keydown', esck, true);
  const first = () => { el.className = ''; el.innerHTML = `<div class="bx bn-card" role="dialog" aria-label="Performance test"><h2>Performance test</h2><p>Six short scenes, about a minute and a half. Leave the mouse and keyboard alone and keep this window in front. For a fair result use the window size you play in. Your progress and records are not touched, and nothing is sent.</p><div class="bn-row"><span>Graphics level</span>${LEVELS().map((k) => `<button type="button" data-q="${k}">${esc(QUALITY[k].name)}</button>`).join('')}</div>${LO ? '<p class="dim">For the higher levels choose one in Settings first, then load the game again.</p>' : ''}<div class="bn-row"><button type="button" class="pri" data-a="go">Start the test</button><button type="button" data-a="x">Back</button></div></div>`; mark(); };
  const mark = () => el.querySelectorAll('[data-q]').forEach((b) => b.classList.toggle('on', b.dataset.q === q));
  const go = async () => {
    if (o.busy && o.busy()) return; began = true; o.start(); el.innerHTML = '<div class="bx bn-bar"><span data-t></span><i><b></b></i><button type="button" data-a="stop">Stop</button></div>'; const tx = el.querySelector('[data-t]'), bar = el.querySelector('i b');
    let was = '', wt = 0; const res = await runBench(g, { q, ...o.run, onPhase(t, k, ld) { const nw = performance.now(); if (t === was && nw - wt < 250) return; wt = nw; if (t !== was) { was = t; tx.textContent = t; } bar.style.width = (100 * k).toFixed(1) + '%'; el.classList.toggle('load', !!ld); } }); el.classList.add('load'); if (!res) return close(); openBench.last = res; if (res.stopped && !res.rows.length) return close(); show(res);
  };
  const show = (r) => {
    el.innerHTML = `<div class="bx bn-card" role="dialog" aria-label="Result of the performance test"><h2>Result: ${esc(r.info.q)}${r.info.sea ? ', sea: ' + esc(r.info.sea) : ''}</h2>${r.verdict.map((v) => '<p>' + esc(v) + '</p>').join('')}<table><thead><tr><th>Scene</th><th>Frames per second</th><th>Slowest 1&nbsp;%</th><th>Worst frame, ms</th><th>Graphics card, ms</th><th>Processor, ms</th><th>Flat out, ms</th><th>Hitches</th><th>New shaders</th></tr></thead><tbody>${r.rows.map((x) => `<tr><td>${esc(x.name)}</td><td>${x.avg < 10 ? n1(x.avg) : Math.round(x.avg)}</td><td>${x.low < 10 ? n1(x.low) : Math.round(x.low)}</td><td>${n1(x.worst)}</td><td>${n1(x.gpu)}</td><td>${n1(x.cpu)}</td><td>${n1(x.flat)}</td><td>${x.hit}</td><td>${x.shaders}</td></tr>`).join('')}</tbody></table>
<p class="dim">${esc(r.info.gpu)}. Picture ${r.info.w} x ${r.info.h}, display ${r.info.hz} Hz. A display shows at most ${r.info.hz} frames per second; "flat out" is the time for one frame without that limit (16.7 ms = 60 per second, 8.3 ms = 120).${r.info.timer ? '' : ' This browser does not tell how long the graphics card works; Chrome or Edge on a PC does.'}</p><div class="bn-row"><button type="button" class="pri" data-a="copy">Copy the result</button><button type="button" data-a="again">Test again</button><button type="button" data-a="x">Back to the menu</button></div></div>`;
    const cp = el.querySelector('[data-a="copy"]'); cp.onclick = async () => { let ok = false; try { await navigator.clipboard.writeText(r.text); ok = true; } catch (e) { /* not allowed here */ } if (!ok) { let ta = el.querySelector('textarea'); if (!ta) { ta = document.createElement('textarea'); ta.readOnly = true; ta.value = r.text; cp.closest('.bn-card').appendChild(ta); } ta.focus(); ta.select(); try { ok = document.execCommand('copy'); } catch (e) { /* by hand */ } } cp.textContent = ok ? 'Copied' : 'Select the text and copy it'; };
  };
  el.onclick = (e) => { const b = e.target.closest('button'); if (!b) return; if (b.dataset.q) { q = b.dataset.q; mark(); } else if (b.dataset.a === 'go') go(); else if (b.dataset.a === 'stop') { b.textContent = 'Stopping…'; stopBench(); } else if (b.dataset.a === 'again') first(); else if (b.dataset.a === 'x') close(); };
  first(); return { go, close };
}
