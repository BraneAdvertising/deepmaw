// MELEE FEEL (owner: the melee lane): the split-second freeze and slow motion on big bites and finishing moves, and the "break free" prompt of a held player.
import { clamp, lerp, smoothstep } from './util.js';

// ------------------------------------------------------------------------------------------------ hit-stop
const HS = { min: 0.04, max: 0.09, still: 0.04, slowMin: 0.2, slowMax: 0.35, slow: 0.3, gap: 2 };
export const hitStats = { n: 0 };
const synced = (G) => !!(G.net || G.coop);   /* two PCs run the same clock: no slow motion there */
/** a big bite landed. k 0..1: how big; fin: a finisher or a bite that eats (adds the slow phase); a, v: attacker and victim. Only when the player is one of them, at most once in HS.gap seconds */
export function hitStop(G, k, fin, a, v) {
  if (!(a && a.isPlayer) && !(v && v.isPlayer)) return false; const F = G.hud && G.hud.feel; if (synced(G) || (G.scale && G.scale.cin) || (G.cine && G.cine.active) || (F && F.reduced) || G.slowT > 0) return false;
  if (G.elapsed - (G._hsT ?? -99) < HS.gap && G.elapsed >= (G._hsT ?? 0)) return false; G._hsT = G.elapsed; k = clamp(k, 0, 1); hitStats.n++; const h = G._hs || (G._hs = { on: false, t: 0, a: 0, b: 0, w: 0 }); h.on = true; h.t = 0; h.a = lerp(HS.min, HS.max, k); h.b = fin ? lerp(HS.slowMin, HS.slowMax, k) : 0; h.w = performance.now();
  if (F && F.kx !== undefined) { F.kx = Math.max(-0.09, Math.min(0, F.kx) - (fin ? 0.055 : 0.03) * (0.5 + 0.5 * k)); F.kickMul = 1 + F.kx; }   /* the camera punches in and springs back (js/feel.js kick spring) */
  return true;
}
/** Game.step: factor on this step's dt. rdt: the step's own length. It always runs out: by the steps, and by the wall clock */
export function meleeClock(G, rdt) {
  const h = G._hs; if (!h || !h.on) return 1; h.t += rdt; if (synced(G) || (G.scale && G.scale.cin) || (G.cine && G.cine.active) || G.ended || h.t >= h.a + h.b || performance.now() - h.w > 3000) { h.on = false; return 1; }
  return h.t <= h.a ? HS.still : lerp(HS.slow, 1, smoothstep(0.55, 1, (h.t - h.a) / h.b));
}

// ------------------------------------------------------------------------------------------------ the prompt
let el = null, bar = null, txt = null, shown = false, lastF = -1, lastW = '', offT = 0;
const CSS = `#mel-grab{position:fixed;left:50%;bottom:26%;transform:translateX(-50%);z-index:22;pointer-events:none;display:none;text-align:center;padding:7px 16px 9px;border-radius:12px;background:rgba(10,8,14,.66);border:1px solid rgba(255,170,90,.55);font-family:var(--disp,'Bungee',sans-serif);font-size:clamp(12px,1.6vw,18px);letter-spacing:.06em;color:#ffe3c0;text-shadow:0 1px 3px #000;white-space:nowrap}
#mel-grab.on{display:block}#mel-grab b{display:inline-block;min-width:1.5em;padding:0 .4em;border-radius:6px;background:#ffb060;color:#1c1008;text-shadow:none;animation:mel-tap .28s infinite alternate}#mel-grab i{display:block;height:6px;margin-top:6px;border-radius:3px;background:rgba(255,255,255,.16);overflow:hidden}#mel-grab u{display:block;height:100%;width:100%;transform-origin:0 50%;transform:scaleX(0);background:linear-gradient(90deg,#ff7a3a,#ffe07a);text-decoration:none}
@keyframes mel-tap{from{transform:scale(1)}to{transform:scale(.86)}}body.touch #mel-grab{bottom:calc(env(safe-area-inset-bottom,0px) + 9%);font-size:12px;padding:5px 12px 7px}@media (orientation:portrait){body.touch #mel-grab{bottom:44%}}@media (prefers-reduced-motion:reduce){#mel-grab b{animation:none}}body:not(.playing) #mel-grab{display:none}`;
/** f 0..1: how full the struggle meter is; f < 0: hide */
export function grabPrompt(G, f) {
  if (f < 0) { if (shown) { shown = false; el.classList.remove('on'); } return; } if (typeof document === 'undefined' || !document.body) return;
  if (!el) { const st = document.createElement('style'); st.textContent = CSS; document.head.appendChild(st); el = document.createElement('div'); el.id = 'mel-grab'; el.innerHTML = '<span></span><i><u></u></i>'; document.body.appendChild(el); txt = el.firstChild; bar = el.querySelector('u'); }
  const w = G.touchMode ? 'TAP <b>BITE</b> TO BREAK FREE' : G.pad && G.pad.on ? 'TAP <b>' + G.pad.glyph('RT') + '</b> TO BREAK FREE' : 'TAP <b>J</b> OR CLICK TO BREAK FREE'; if (w !== lastW) { lastW = w; txt.innerHTML = w; }
  if (!shown) { shown = true; el.classList.add('on'); lastF = -1; } f = clamp(f, 0, 1); if (Math.abs(f - lastF) > 0.01) { lastF = f; bar.style.transform = `scaleX(${f.toFixed(2)})`; }
}
export const promptOn = () => shown;
