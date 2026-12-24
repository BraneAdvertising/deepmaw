// Flight recorder. The frame loop swallows an exception in the simulation or in the renderer (so one bad frame cannot stop the game), which also
// means that a subsystem throwing every frame, a renderer that stopped drawing or a frame that took seconds leaves nothing behind but a frozen
// picture. This keeps a small record instead: caught errors (deduplicated, counted), frames whose JavaScript took over a second, gaps of over
// 1.5 s between frames while the game was running, a lost graphics context, and a snapshot of the game once a second. The record lives in
// localStorage, so it survives a tab that had to be closed; on the beta the next load shows it with a Copy button (initBlackbox).
import { BETA } from './channel.js';

const KEY = 'dm_blackbox', MAXE = 8, MAXS = 10, MAXC = 24;
let G = null, rec = null, prev = null, beat = 0, lastSnap = null, crumbs = [], line = null, dirty = false, playing = false, lastFrameAt = 0, quiet = false;
const now = () => Date.now();
const load = () => { try { return JSON.parse(localStorage.getItem(KEY) || 'null'); } catch (e) { return null; } };
const save = () => { dirty = false; try { localStorage.setItem(KEY, JSON.stringify(rec)); } catch (e) { /* storage blocked or full: the record stays in memory */ } };
const fresh = () => ({ v: 1, started: now(), clean: false, errors: [], stalls: [], last: null, crumbs: [] });

/** the machine and the build: which GPU, which browser, how many pixels */
function device() {
  const o = { beta: BETA };
  try {
    o.ua = String(navigator.userAgent).slice(0, 160); o.screen = [window.innerWidth, window.innerHeight, +(window.devicePixelRatio || 1).toFixed(2)]; o.cores = navigator.hardwareConcurrency || 0; if (navigator.deviceMemory) o.ramGB = navigator.deviceMemory;
    const gl = G && G.renderer && G.renderer.getContext(); if (gl) { const x = gl.getExtension('WEBGL_debug_renderer_info'); o.gpu = String(x ? gl.getParameter(x.UNMASKED_RENDERER_WEBGL) : gl.getParameter(gl.RENDERER)).slice(0, 120); }
  } catch (e) { o.devErr = String(e).slice(0, 80); }
  return o;
}
/** what the game is doing right now, in a few numbers */
function snap() {
  const g = G; if (!g) return null; const o = { at: now() };
  try {
    const P = g.player, c = g.cfg || {}, I = g.renderer && g.renderer.info, gv = g.governor, S = g.scale;
    o.mode = c.story ? 'story:' + c.story : c.mode; o.state = g.state + (g.paused ? ' paused' : '') + (g.ended ? ' ended' : ''); o.t = +(+g.t || 0).toFixed(1); o.tier = g.tier | 0; o.q = g.quality;
    if (P) { o.R = +(+P.R).toFixed(1); o.h = Math.round(g.dispH ? g.dispH(P.R) : P.R * 2.3); o.hp = +(+P.hp).toFixed(2); o.alive = !!P.alive; o.pos = [Math.round(P.x), Math.round(P.y), Math.round(P.z)]; }
    o.mons = (g.monsters || []).map((m) => (m.name || '?').slice(0, 4) + ' ' + Math.round(m.R) + (m.alive ? '' : ' dead') + (m.nukeT > 0 ? ' charging' : '') + (m.nukeFire > 0 ? ' firing' : '') + (m.downed > 0 ? ' down' : ''));
    o.blasts = g.nukes ? g.nukes.list.length : 0; o.cine = g.cine && g.cine.active ? g.cine.active.scene.id : null; o.fps = Math.round(g.fpsAvg || 0);
    if (gv) { o.gov = gv.level; const ch = gv.changes || []; if (ch.length) o.govLog = ch.slice(-3).map((x) => x.t + 's L' + x.level + ' ' + String(x.why).slice(0, 40)); }
    if (S) { o.pregen = S.pre ? (S.pre.done ? 'done' : +S.pregenFrac().toFixed(2)) : null; o.preview = !!S.pv; if (S.log && S.log.length) o.worldLog = S.log.slice(-4).map((e) => e.join(':')); }
    if (I) { o.gl = [I.memory.geometries, I.memory.textures, I.programs ? I.programs.length : 0]; }
    if (g.world && g.worldPct) o.eaten = Math.round(g.worldPct() * 100);
    if (performance.memory) o.heapMB = Math.round(performance.memory.usedJSHeapSize / 1048576);
    o.ctxLost = !!g.ctxLost;
    { const A = g.audio, c = A && A.ctx; if (c) { const ps = c.playoutStats; o.au = { st: c.state, v: A.voices | 0, src: A.srcLive | 0, stolen: A.stats ? A.stats.stolen | 0 : 0, drop: A.stats ? A.stats.dropped | 0 : 0, cull: A.stats ? A.stats.culled | 0 : 0, lsn: A.cam ? +(A.cam.L || 0).toPrecision(3) : 0, lim: A.lim ? +A.lim.reduction.toFixed(1) : 0, lat: +((c.baseLatency || 0) + (c.outputLatency || 0)).toFixed(3) }; if (ps) { o.au.under = ps.underrunEvents ?? ps.fallbackFramesEvents; o.au.underS = +(+(ps.underrunDuration ?? ps.fallbackDuration ?? 0)).toFixed(2); } } }   /* AUDIO: voices, live sources, limiter, dropouts (Chrome's playout stats when it has them) */
  } catch (e) { o.snapErr = String(e).slice(0, 120); }
  return o;
}
function show(text) {
  if (!BETA || typeof document === 'undefined') return;
  if (!line) { line = document.createElement('div'); line.style.cssText = 'position:fixed;left:50%;bottom:6px;transform:translateX(-50%);z-index:80;max-width:92vw;padding:4px 10px;border-radius:6px;background:rgba(120,0,0,.82);color:#fff;font:12px/1.3 monospace;pointer-events:none;white-space:nowrap;overflow:hidden;text-overflow:ellipsis'; document.body.appendChild(line); }
  line.textContent = text; line.style.display = 'block'; clearTimeout(show.t); show.t = setTimeout(() => { if (line) line.style.display = 'none'; }, 12000);
}

export const BB = {
  /** a named moment (a blast, a world swap): the last few travel with every stall and error */
  mark(text) { if (!rec) return; crumbs.push((G ? (+G.t || 0).toFixed(1) : '?') + 's ' + String(text).slice(0, 80)); if (crumbs.length > MAXC) crumbs.shift(); },
  /** an exception the frame loop caught. where: 'step' | 'render' | ... */
  error(where, e) {
    if (!rec) return; const msg = String(e && e.message !== undefined ? e.message : e).slice(0, 200), stack = e && e.stack ? String(e.stack).split('\n').slice(0, 7).join(' | ').slice(0, 900) : '';
    let r = rec.errors.find((x) => x.where === where && x.msg === msg);
    if (r) { r.n++; r.lastAt = now(); dirty = true; if (r.n === 30 || r.n === 300) show('still failing (' + r.n + 'x) in ' + where + ': ' + msg); return; }
    if (rec.errors.length >= MAXE) return;
    rec.errors.push({ where, msg, stack, n: 1, at: now(), lastAt: now(), snap: snap(), crumbs: crumbs.slice(-8) }); save(); show('error in ' + where + ': ' + msg + ' (recorded)');
  },
  /** once per rendered frame. iv: ms since the frame before; stepMs / renderMs: JavaScript time of the two halves */
  frame(iv, stepMs, renderMs) {
    if (!rec || !G) return; const g = G, live = g.state === 'play' && !g.paused && (typeof document === 'undefined' || !document.hidden); lastFrameAt = now(); quiet = false;
    if (live && playing) {
      const js = stepMs + renderMs;
      if (iv > 1500 || js > 1000) {
        if (rec.stalls.length >= MAXS) rec.stalls.shift();
        rec.stalls.push({ gapMs: Math.round(iv), stepMs: Math.round(stepMs), renderMs: Math.round(renderMs), before: lastSnap, after: snap(), crumbs: crumbs.slice(-8) }); save();
        show('stall ' + (Math.max(iv, js) / 1000).toFixed(1) + ' s (' + (js > 1000 ? (stepMs > renderMs ? 'simulation' : 'renderer') : 'outside the game code') + ', recorded)');
      }
    }
    playing = live;   /* the first frame after a load, a pause or a hidden tab is not a stall */
    const t = now(); if (t - beat >= 1000) { beat = t; if (live) { lastSnap = snap(); rec.last = lastSnap; rec.crumbs = crumbs.slice(-10); dirty = true; } if (dirty) save(); }
  },
  /** the record of the session before this one, if it holds anything worth reading */
  previous() { return prev; },
  text() { return prev ? JSON.stringify(prev, null, 1) : ''; },
  clearPrevious() { prev = null; },
};

export function initBlackbox(game) {
  G = game; const old = load();
  if (old && old.v === 1 && ((old.errors && old.errors.length) || (old.stalls && old.stalls.length) || (!old.clean && old.last && old.last.state && /^play/.test(old.last.state) && !/paused|ended/.test(old.last.state)))) { prev = old; if (!old.clean) prev.note = 'the session did not close normally: "last" is the state within a second of the end'; }
  rec = fresh(); rec.dev = device(); save();
  if (typeof window !== 'undefined') {
    window.addEventListener('pagehide', () => { if (rec) { rec.clean = true; save(); } });
    window.addEventListener('pageshow', () => { if (rec && rec.clean) { rec.clean = false; save(); } });
    window.addEventListener('dm-contextlost', () => { BB.mark('graphics context lost'); if (rec && rec.stalls.length < MAXS) { rec.stalls.push({ ctxLost: true, before: lastSnap, after: snap(), crumbs: crumbs.slice(-8) }); save(); } show('graphics context lost (recorded)'); });
    window.addEventListener('dm-contextrestored', () => BB.mark('graphics context restored'));
    window.addEventListener('dm-governor', (e) => { const d = e.detail || {}; BB.mark('quality level ' + d.level + ' (' + String(d.why).slice(0, 40) + ')'); });
    window.addEventListener('error', (e) => { if (e && e.error) BB.error('window', e.error); });
    window.addEventListener('unhandledrejection', (e) => { if (e && e.reason) BB.error('promise', e.reason); });
    /* frames stopped coming although the page is alive and visible (the browser no longer calls the game: a hung graphics process, a lost context that was never reported) */
    setInterval(() => { const g = G; if (!g || !rec || quiet || !playing || !lastFrameAt || g.state !== 'play' || g.paused || g.ctxLost || document.hidden) return; const gap = now() - lastFrameAt; if (gap < 3000) return; quiet = true; if (rec.stalls.length >= MAXS) rec.stalls.shift(); rec.stalls.push({ noFrames: true, gapMs: gap, before: lastSnap, after: snap(), crumbs: crumbs.slice(-8) }); save(); show('no frames for ' + (gap / 1000).toFixed(0) + ' s (recorded)'); }, 1000);
    window.__dmDiag = () => JSON.stringify({ previous: prev, current: rec, now: snap() }, null, 1);
  }
  if (prev && BETA && typeof document !== 'undefined') panel();
}

/** beta: what the last session left behind, with a Copy button */
function panel() {
  const p = document.createElement('div'), n = (prev.errors || []).length, s = (prev.stalls || []).length;
  p.style.cssText = 'position:fixed;left:10px;bottom:10px;z-index:90;width:min(460px,94vw);padding:10px 12px;border-radius:9px;background:rgba(18,12,8,.95);border:1px solid #c9b383;color:#fff4d8;font:13px/1.35 system-ui,sans-serif;box-shadow:0 6px 24px rgba(0,0,0,.5)';
  const h = document.createElement('div'); h.style.cssText = 'font-weight:700;margin-bottom:4px'; h.textContent = 'Diagnostics from your last session';
  const d = document.createElement('div'); d.style.cssText = 'margin-bottom:6px;color:#cbb894';
  d.textContent = [n ? n + ' error' + (n > 1 ? 's' : '') : '', s ? s + ' stall' + (s > 1 ? 's' : '') : '', !prev.clean ? 'did not close normally' : ''].filter(Boolean).join(', ') + '. Copy this and paste it into the chat.';
  const pre = document.createElement('textarea'); pre.readOnly = true; pre.value = BB.text(); pre.style.cssText = 'width:100%;height:110px;box-sizing:border-box;background:#0c0806;color:#d8cba8;border:1px solid #4a3a2a;border-radius:6px;font:11px/1.3 monospace;resize:vertical';
  const row = document.createElement('div'); row.style.cssText = 'display:flex;gap:8px;margin-top:7px';
  const btn = (label, fn) => { const b = document.createElement('button'); b.type = 'button'; b.textContent = label; b.style.cssText = 'flex:1;min-height:34px;border-radius:6px;border:1px solid #c9b383;background:#35281f;color:#fff4d8;font:600 13px system-ui,sans-serif;cursor:pointer'; b.addEventListener('click', fn); row.appendChild(b); return b; };
  const cp = btn('Copy', () => { const done = () => { cp.textContent = 'Copied'; }; pre.select(); try { if (navigator.clipboard && navigator.clipboard.writeText) navigator.clipboard.writeText(pre.value).then(done, () => { try { document.execCommand('copy'); done(); } catch (e) { /* selected: the user can copy by hand */ } }); else { document.execCommand('copy'); done(); } } catch (e) { /* selected: the user can copy by hand */ } });
  btn('Dismiss', () => { BB.clearPrevious(); p.remove(); });
  p.appendChild(h); p.appendChild(d); p.appendChild(pre); p.appendChild(row); document.body.appendChild(p);
}
