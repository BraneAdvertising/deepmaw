// SPEED (round 31): the "Frame rate" setting. A small line in the corner: frames per second, the slowest frames, what the game had to turn down by itself, the size of the picture and the graphics
// chip the browser really uses ("software" = the browser draws without the graphics card). Nothing leaves the page. Its own loop runs only while it is shown.
let el = null, on = false, G = null, last = 0, n = 0, t0 = 0, buf = [], chip = null;
const short = (s) => { const m = /ANGLE \((.*)\)/.exec(s || ''); let q = m ? (m[1].split(',')[1] || m[1]) : s || ''; q = q.replace(/ANGLE Metal Renderer:|Direct3D.*|OpenGL.*|\(0x.*|\/PCIe.*|\(R\)|\(TM\)|vs_\S+.*/g, '').trim(); return /swiftshader|llvmpipe|basic render|software/i.test(s) ? 'no graphics card (software)' : q.slice(0, 40); };
function gpu() { if (chip !== null) return chip; chip = ''; try { const gl = G.renderer.getContext(), x = gl.getExtension('WEBGL_debug_renderer_info'); chip = short(gl.getParameter(x ? x.UNMASKED_RENDERER_WEBGL : gl.RENDERER)); } catch (e) { /* no name then */ } return chip; }
/** the line for a list of frame times in ms */
export function meterText(ms, q, lvl, max, w, h, chipName) {
  const s = ms.slice().sort((a, b) => a - b), avg = s.reduce((a, b) => a + b, 0) / (s.length || 1), slow = s[Math.min(s.length - 1, Math.floor(s.length * 0.95))] || avg;
  return Math.round(1000 / avg) + ' fps (slowest ' + Math.round(1000 / slow) + ') \u00b7 ' + q + (lvl ? ', turned down ' + lvl + ' of ' + max : ', full') + ' \u00b7 ' + w + ' \u00d7 ' + h + (chipName ? ' \u00b7 ' + chipName : '');
}
function loop(ts) {
  if (!on) return; requestAnimationFrame(loop); const d = ts - last; last = ts; if (d > 0 && d < 2000) buf.push(d); if (++n && ts - t0 < 1000) return; t0 = ts; if (!buf.length) return;
  const g = G.governor, c = G.canvas; el.textContent = meterText(buf, (G.Q && G.Q.name) || '', g ? g.level : 0, g ? g.n - 1 : 0, c.width, c.height, gpu()); buf.length = 0;
}
export function setMeter(game, show) {
  G = game; if (!!show === on) return; on = !!show;
  if (!el) { el = document.createElement('div'); el.id = 'fps'; el.setAttribute('aria-hidden', 'true'); el.style.cssText = 'position:fixed;left:50%;bottom:4px;transform:translateX(-50%);z-index:60;pointer-events:none;font:600 11px/1.3 system-ui,sans-serif;color:#dfeee9;background:rgba(0,0,0,.55);padding:2px 8px;border-radius:6px;max-width:94vw;white-space:nowrap;overflow:hidden;text-overflow:ellipsis'; document.body.appendChild(el); }
  el.style.display = on ? '' : 'none'; buf.length = 0; if (on) { last = t0 = performance.now(); el.textContent = '\u2026 fps'; requestAnimationFrame(loop); }
}
