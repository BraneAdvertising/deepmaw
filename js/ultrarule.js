/* WHO GETS ULTRA (round 34). Ultra is offered to a computer that has shown in the performance test that it can hold it; a computer that then fails in play is told so and gets High with the next game.
     may()          the test was passed at Ultra on this computer (one entry in localStorage, nothing is sent)
     passed(res)    js/bench.js, after a test at Ultra: the heaviest scene in at most 20 ms on a real graphics card, not stopped, not broken off
     tick(g, ...)   once per drawn frame of play: ten seconds in a row under 25 frames per second, with the governor at the bottom of its ladder or a frame of over 120 ms again and again
     watchShaders   a program the graphics driver refuses goes into the flight recorder (js/blackbox.js) with the driver's own words, and so does a graphics card that is out of memory */
import { BB } from './blackbox.js';
const KEY = 'dm_ultra'; export const UR = { ms: 40, secs: 10, flat: 20 };
const get = () => { try { return JSON.parse(localStorage.getItem(KEY)) || {}; } catch (e) { return {}; } }, put = (o) => { try { localStorage.setItem(KEY, JSON.stringify(o)); } catch (e) { /* storage blocked */ } };
export const may = () => get().ok === true;
export function passed(res) {
  const r = (res.rows || []).filter((x) => x.n > 0); if (res.stopped || res.error || r.length < 6) return null; const w = r.reduce((a, b) => (b.flat > a.flat ? b : a)), ok = !(res.info && res.info.soft) && w.flat <= UR.flat; put({ ok, ms: Math.round(w.flat) });
  return ok ? 'This computer can run Ultra. You can choose it in the settings now.' : 'Ultra is too much for this computer, so it stays locked. High is the level to use.';
}
let bad = 0, last = 0;
export function tick(g, ts, iv) {
  if (!g.ultra || g.state !== 'play' || g.ended || g.nextQ) { bad = 0; return; } if (ts - last > 10000) { last = ts; try { const gl = g.renderer.getContext(), e = gl.getError(); if (e === gl.OUT_OF_MEMORY) BB.error('graphics', 'out of graphics memory'); } catch (e) { /* lost */ } }
  if (!(iv > 0) || iv > 3000) return; const G = g.governor, slow = iv > UR.ms && (iv > 120 || !G || G.level >= G.floor); bad = Math.max(0, bad + (slow ? iv : -2 * iv)); if (bad < UR.secs * 1000) return;
  bad = 0; put({ ok: false, ms: Math.round(iv), play: 1 }); BB.mark('Ultra too slow: High with the next game'); g.setQuality('high'); try { window.dispatchEvent(new CustomEvent('dm-ultra-fail')); } catch (e) { /* none */ }
}
export function watchShaders(r) {
  let n = 0; r.debug.onShaderError = (gl, p, vs, fs) => { const log = [gl.getProgramInfoLog(p), gl.getShaderInfoLog(vs), gl.getShaderInfoLog(fs)].map((s) => String(s || '').trim()).filter(Boolean).join(' / ').slice(0, 180), nm = (/#define SHADER_NAME (\S+)/.exec(gl.getShaderSource(fs) || '') || [])[1] || '?'; if (n++ < 6) { console.error('shader refused: ' + nm + ': ' + log); BB.error('shader ' + nm, log || 'no message'); } };
}
