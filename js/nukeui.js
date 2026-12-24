/* Atomic Breath unlock: no overlay. The world itself reacts. For a moment the game view drains to a dark, hard black-and-white
   (a CSS filter on the game canvas only, so the HUD keeps its colour), with a low rumble and a light shake. The one thing left in colour
   is the Atomic Breath button, which pops, spins a radiation ring and wears an UNLOCKED tag for a few seconds (desktop: the Q slot;
   phones: the touch button). Styles: index.html, body.nk-moment / .nk-new / .nk-call. */
import { label } from './keys.js';
export function showNukeUnlock(g, opts = {}) {
  if (typeof document === 'undefined') return;
  const touch = !!(g && g.touchMode), body = document.body, hold = opts.hold || 2100;
  body.classList.remove('nk-moment', 'nk-back'); void body.offsetWidth; body.classList.add('nk-moment');
  try { if (g) { g.slowT = Math.max(g.slowT || 0, 0.6); if (g.fx && g.fx.addShake) g.fx.addShake(0.55); if (g.audio && g.audio.play) g.audio.play('quake', null, null, 0.7); } } catch (e) { /* cosmetic */ }
  setTimeout(() => { body.classList.add('nk-back'); body.classList.remove('nk-moment'); setTimeout(() => body.classList.remove('nk-back'), 1400); }, hold);
  /* the button may not exist or still read as locked for a few frames after the unlock: wait for it (up to 3 s) */
  const t0 = performance.now();
  const find = () => {
    const el = document.querySelector(touch ? '.tb[data-a="roar"]' : '#h-abil .slot[data-id="roar"]');
    const ok = el && !el.classList.contains('locked') && !el.classList.contains('hidden') && el.getBoundingClientRect().width > 4;
    if (!ok) { if (performance.now() - t0 < 3000) setTimeout(find, 100); return; }
    tag(el);
  };
  const tag = (el) => {
    for (const o of el.querySelectorAll('.nk-call')) o.remove();
    const call = document.createElement('div'); call.className = 'nk-call';
    call.innerHTML = `<b>UNLOCKED</b><span>${touch ? 'tap ☢' : `press <u data-key="roar" style="text-decoration:none">${label('roar')}</u>`}</span>`;
    if (touch) {   /* round touch buttons clip their children: float the tag above the button instead */
      const r = el.getBoundingClientRect(); call.classList.add('fx'); call.style.left = `${r.left + r.width / 2}px`; call.style.top = `${r.top + r.height / 2 - (el.offsetHeight || r.height) / 2 - 16}px`;   /* from the unscaled size: the button may be mid-animation */ document.body.appendChild(call);
    } else el.appendChild(call);
    const pop = touch ? el : el.querySelector('.sl-t') || el;   /* the HUD rewrites a slot's own class list every frame: the pop lives on its inner tile */
    pop.classList.remove('nk-new'); void pop.offsetWidth; pop.classList.add('nk-new');
    setTimeout(() => { pop.classList.remove('nk-new'); call.classList.add('out'); setTimeout(() => call.remove(), 500); }, opts.tag || 6500);
  };
  find();
}
