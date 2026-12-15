// Tier HUD: the ascension chip + ladder dots + "the world is stretching" hint inside #h-top, and the tier-aware minimap base.
// Own DOM + CSS (injected, like feel.js) so index.html does not change. Driven from ui.js (HUD.reset / update / tierChanged); every call is a cheap
// string compare in the steady state. A classic game (reach 'city', ladder length 1) shows none of it.
import { TIERS } from './scale.js';
import { TAU, smoothstep } from './util.js';

const CSS = `
#t-row{display:none;align-items:center;justify-content:center;gap:8px;max-width:100%;white-space:nowrap}
#t-row.on{display:flex}
#t-chip{font-family:var(--disp,'Bungee',sans-serif);font-size:12px;letter-spacing:.16em;padding:2px 10px;border-radius:999px;border:1px solid var(--tc,#38f0ff);color:var(--tc,#38f0ff);background:rgba(4,16,26,.5);text-shadow:0 0 10px var(--tc,#38f0ff)}
#t-dots{display:flex;gap:5px;align-items:center}
#t-dots i{display:block;width:8px;height:8px;border-radius:50%;border:1px solid rgba(190,230,245,.45);background:transparent;box-sizing:border-box}
#t-dots i.d{background:rgba(190,230,245,.55);border-color:transparent}
#t-dots i.c{background:var(--tc,#38f0ff);border-color:#fff;box-shadow:0 0 8px var(--tc,#38f0ff);transform:scale(1.25)}
#t-hint{display:none;font-size:12px;letter-spacing:.12em;color:#ffd9a0;text-transform:uppercase;animation:t-pulse 1.1s ease-in-out infinite}
#t-hint.on{display:block}
@keyframes t-pulse{50%{opacity:.45}}
body.tiered:not(.touch) #h-versus{top:146px}
body.stretch:not(.touch) #h-versus{top:168px}
body.touch #t-row{flex-direction:column;gap:2px}
body.touch #t-chip{font-size:calc(9px*var(--sf));letter-spacing:.06em;padding:0 6px;max-width:100%;overflow:hidden;text-overflow:ellipsis;box-sizing:border-box}
body.touch #t-chip.p{animation:t-pulse 1.1s ease-in-out infinite}
body.touch #t-dots{gap:4px}
body.touch #t-dots i{width:calc(5px*var(--sf));height:calc(5px*var(--sf))}
body.touch #t-hint{display:none}
body.touch #h-height.l1{font-size:calc(19px*var(--sf))}
body.touch #h-height.l2{font-size:calc(14px*var(--sf))}
body:not(.touch) #h-height.l1{font-size:32px}
body:not(.touch) #h-height.l2{font-size:24px}
body:not(.touch) #h-height{overflow-wrap:anywhere}
@media (orientation:portrait){
  body.touch.tiered #t-pause{top:calc(var(--sat) + 8px + 54px*var(--sf) + 24px*var(--sf))}
  body.touch.tiered #tut #tut-skip{top:calc(var(--sat) + 8px + 54px*var(--sf) + 54px*var(--sf) + 24px*var(--sf))}
  body.touch.tiered .chip{top:calc(var(--sat) + 26px + 98px*var(--sf) + 24px*var(--sf))}
}
@media (orientation:landscape){
  body.touch.tiered #h-versus{top:calc(var(--sat) + 8px + 54px*var(--sf) + 24px*var(--sf))}
  body.touch.tiered .chip{top:calc(var(--sat) + 8px + 54px*var(--sf) + 40px + 24px*var(--sf))}
}
`;
const TC = ['#38f0ff', '#7dff9a', '#ffd35a', '#ff9a5a', '#ff6ad5', '#c9a0ff'];   // chip colour per tier

export class TierHud {
  constructor() { this.dom = false; this.key = ''; this.fitT = -9; this.fc = -1; }
  ensure() {
    if (this.dom) return true; const top = document.getElementById('h-top'); if (!top) return false;
    const st = document.createElement('style'); st.id = 'tier-css'; st.textContent = CSS; document.head.appendChild(st);
    const row = document.createElement('div'); row.id = 't-row'; row.innerHTML = '<div id="t-chip"></div><div id="t-dots"></div>';
    const hint = document.createElement('div'); hint.id = 't-hint';
    top.insertBefore(row, top.firstChild); top.appendChild(hint);
    this.row = row; this.chip = row.firstChild; this.dots = row.lastChild; this.hint = hint; this.dom = true; return true;
  }
  reset(g) { this.key = ''; this.fitT = -9; this.update(g, true); }
  /** phones: a long logical height (32,724 km / 6.0 million km) steps the big number down a size instead of wrapping the panel (4 Hz, class toggle only) */
  fit(g) {
    if (g.elapsed - this.fitT < 0.25 && g.elapsed >= this.fitT) return; this.fitT = g.elapsed; const el = this.hh || (this.hh = document.getElementById('h-height')); if (!el) return;
    const n = el.textContent.length, c = n > 11 ? 2 : n > 8 ? 1 : 0; if (c !== this.fc) { this.fc = c; el.classList.toggle('l1', c === 1); el.classList.toggle('l2', c === 2); }
  }
  update(g, force) {
    if (!this.ensure()) return; this.fit(g); const sc = g.scale, last = sc.last, tier = g.tier, hint = sc.hint || '';
    const touch = document.body.classList.contains('touch'), key = tier + '/' + last + '/' + hint + (touch ? 't' : ''); if (key === this.key && !force) return; this.key = key;
    const seam = !!((TIERS[tier + 1] && TIERS[tier + 1].seam && tier < last) || TIERS[tier].seam), on = last > 0 && !seam;   // ---- ONE WORLD ---- no stage chip / ladder dots where the world simply keeps growing
    this.row.classList.toggle('on', on); document.body.classList.toggle('tiered', on);
    if (on) {
      const d = TIERS[tier]; this.chip.textContent = touch && hint ? 'STRETCH\u2026' : touch ? (d.short || d.name) : d.name; this.chip.classList.toggle('p', touch && !!hint); this.row.style.setProperty('--tc', TC[tier] || TC[0]); this.row.parentNode.style.setProperty('--tc', TC[tier] || TC[0]);
      let h = ''; for (let i = 0; i <= last; i++) h += '<i class="' + (i < tier ? 'd' : i === tier ? 'c' : '') + '"></i>'; this.dots.innerHTML = h;
    }
    this.hint.textContent = hint; this.hint.classList.toggle('on', !!hint); document.body.classList.toggle('stretch', !!hint && on);   // desktop: the hint line makes the panel taller, the versus bar steps down
  }
}

/** minimap base of a tier world: the macro texture (or the height field) painted into a canvas; returns { canvas, ext, s } for ui.js (toM(x,z) = ((x+ext)*s, (z+ext)*s)) */
export function mapBaseTier(g, S) {
  const W = g.world, ext = W.E, s = S / (2 * ext), cv = document.createElement('canvas'); cv.width = cv.height = S; const c = cv.getContext('2d');
  c.fillStyle = W.mode === 'space' ? '#02030a' : '#06223a'; c.fillRect(0, 0, S, S);
  if (W.macroCanvas && W.macroCanvas.width) { c.save(); c.translate(0, S); c.scale(1, -1); c.imageSmoothingEnabled = true; c.drawImage(W.macroCanvas, 0, 0, S, S); c.restore(); }   // macro canvas: top = +z, the map: top = -z
  else {
    const img = c.getImageData(0, 0, S, S), d = img.data;
    for (let j = 0; j < S; j++) for (let i = 0; i < S; i++) {
      const x = (i + 0.5) / s - ext, z = (j + 0.5) / s - ext, h = W.heightAt(x, z), o = (j * S + i) * 4;
      let r, gg, b; if (h <= 0.3) { const t = smoothstep(-30, 0, h); r = 8 + 20 * t; gg = 40 + 70 * t; b = 70 + 80 * t; } else { const t = smoothstep(0, 60, h); r = 70 + 120 * t; gg = 120 + 40 * t - 40 * t * t; b = 60 + 120 * t; }
      d[o] = r; d[o + 1] = gg; d[o + 2] = b; d[o + 3] = 255;
    }
    c.putImageData(img, 0, 0);
  }
  c.strokeStyle = 'rgba(255,255,255,.18)'; c.lineWidth = 1; c.beginPath(); c.arc(S / 2, S / 2, S / 2 - 1, 0, TAU); c.stroke();
  return { canvas: cv, ext, s };
}
