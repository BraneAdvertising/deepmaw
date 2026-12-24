// BODY, the readout (owner: the body lane): a little figure beside the health bar of whoever has lost something (js/ui.js widgets, hero and rivals alike). Seen from behind, like the hero: its left is your left.
// A hollow red limb is gone and fills up again while it grows; an amber one is half through; nothing is shown while a body is whole. Called from bodyTick ten times a second, touches the page only on a change.
import { partHp, lost, hasPart, headless } from './body.js';
const SHAPE = { torso: 'M9 9h14l2 5-2 11H9L7 14z', head: 'M12 1h8l2 4-2 3h-8l-2-3z', armL: 'M7 10L3 13 1 21l3 3 3-7z', armR: 'M25 10l4 3 2 8-3 3-3-7z', legL: 'M9 26h6l-1 8-1 5H6l2-6z', legR: 'M17 26h6l1 7 2 6h-7l-1-5z', tail: 'M14.7 26h2.6l1 9 3 6-6-2-1.6-5z' };
const CSS = `.bd-fig{position:absolute;z-index:6;width:30px;height:38px;right:-9px;bottom:-7px;opacity:0;transform:scale(.6);transition:opacity .25s,transform .25s;pointer-events:none;filter:drop-shadow(0 1px 1px #000) drop-shadow(0 0 2px rgba(0,0,0,.8))}.bd-fig.on{opacity:1;transform:none}.hw.foe .bd-fig{width:24px;height:31px;right:-8px;bottom:-6px}
.bd-fig path{fill:#efe6d0;stroke:#0b1114;stroke-width:1.1;transition:fill .2s}.bd-fig path.w{fill:#ffb02e}.bd-fig path.x{fill:rgba(20,6,6,.72);stroke:#ff4a3c;stroke-width:1.7;stroke-dasharray:2.6 1.6}.bd-fig path.g{fill:rgba(255,120,90,.55);stroke:#ff7a5c;stroke-width:1.5}.bd-fig path.no{display:none}`;
let styled = false;
function make(w) {
  if (!styled) { styled = true; const s = document.createElement('style'); s.textContent = CSS; document.head.appendChild(s); }
  const NS = 'http://www.w3.org/2000/svg', s = document.createElementNS(NS, 'svg'); s.setAttribute('viewBox', '0 0 32 42'); s.setAttribute('class', 'bd-fig'); s.setAttribute('aria-hidden', 'true'); const P = {}; for (const k of ['tail', 'torso', 'armL', 'armR', 'legL', 'legR', 'head']) { const p = document.createElementNS(NS, 'path'); p.setAttribute('d', SHAPE[k]); s.appendChild(p); P[k] = p; } w.pt.appendChild(s); return (w._bd = { s, P, key: '' });
}
let acc = 0;
export function bodyHud(G, dt) {
  if ((acc += dt) < 0.1) return; acc = 0; const H = G.hud; if (!H || !H.ws) return;
  for (const w of H.ws) {
    const m = w.m, b = m && m.body; if (!w._bd && !(b && (b.n || worn(b)))) continue; const B = w._bd || make(w); let key = ''; const on = !!b && m.alive && (b.n > 0 || worn(b));
    if (on) for (const k in B.P) { if (k === 'torso') continue; const l = lost(m, k); key += !hasPart(m, k) ? 'n' : l > 0.72 ? 'x' : l > 0 ? 'g' : k !== 'head' && partHp(m, k) < 0.55 ? 'w' : 'o'; } if (key === B.key) continue; B.key = key; B.s.classList.toggle('on', on); if (!on) continue; let i = 0; for (const k in B.P) { if (k === 'torso') continue; const c = key[i++]; B.P[k].setAttribute('class', c === 'o' ? '' : c === 'n' ? 'no' : c); }
  }
}
const worn = (b) => { for (const p of b.L) if (p.id !== 'head' && p.len >= 1 && p.hp < 0.55) return true; return false; };
