/* Atomic Breath unlock: the one ability that gets a full-screen moment.
   A radiation trefoil slams in, the title burns on, the world slows and shakes, then the trefoil flies down into its button
   (the Q slot on desktop, the touch button on phones), which from then on wears the hazard glow (index.html, .slot[data-id=roar] / .tb[data-a=roar]). */
const TREFOIL = '<svg viewBox="-50 -50 100 100" aria-hidden="true"><circle r="47" fill="#151505" stroke="#d8ff3a" stroke-width="4"/><g fill="#d8ff3a">'
  + [0, 120, 240].map((a) => `<path transform="rotate(${a})" d="M0,-9 L-20.8,-37 A43,43 0 0 1 20.8,-37 Z"/>`).join('')
  + '<circle r="7.5"/></g></svg>';

export function showNukeUnlock(g, opts = {}) {
  if (typeof document === 'undefined') return;
  const old = document.getElementById('nk-un'); if (old) old.remove();
  const touch = !!(g && g.touchMode), key = touch ? 'the ☢ button' : 'Q';
  const el = document.createElement('div'); el.id = 'nk-un';
  el.innerHTML = `<div class="nk-vig"></div><div class="nk-rays"></div><div class="nk-sym">${TREFOIL}</div>`
    + `<div class="nk-txt"><div class="nk-k">NEW POWER UNLOCKED</div><div class="nk-t">ATOMIC BREATH</div>`
    + `<div class="nk-s">Plant your feet and charge: one colossal beam, and an atomic blast that tears rivals apart. Press <b>${key}</b>.</div></div>`;
  document.body.appendChild(el);
  try { if (g) { g.slowT = Math.max(g.slowT || 0, 1.4); if (g.fx && g.fx.addShake) g.fx.addShake(1.1); if (g.audio && g.audio.play) g.audio.play('quake', null, null, 0.8); } } catch (e) { /* cosmetic */ }
  const fly = () => {
    const sym = el.querySelector('.nk-sym'); if (!sym) return;
    const tgt = document.querySelector(touch ? '.tb[data-a="roar"]' : '#h-abil .slot[data-id="roar"]');
    const r = tgt && tgt.getBoundingClientRect(), s = sym.getBoundingClientRect();
    if (r && r.width > 4 && s.width > 4) {
      const dx = r.left + r.width / 2 - (s.left + s.width / 2), dy = r.top + r.height / 2 - (s.top + s.height / 2), k = Math.max(0.12, r.width / s.width);
      sym.style.transition = 'transform .55s cubic-bezier(.6,0,.8,.4), opacity .55s'; sym.style.transform = `translate(${dx}px,${dy}px) scale(${k}) rotate(240deg)`; sym.style.opacity = '0.25';
    }
    el.classList.add('out');
    setTimeout(() => { if (tgt) { tgt.classList.remove('nk-land'); void tgt.offsetWidth; tgt.classList.add('nk-land'); } }, 520);
  };
  setTimeout(fly, opts.hold || 2600);
  setTimeout(() => el.remove(), (opts.hold || 2600) + 900);
}
