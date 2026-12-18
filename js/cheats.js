// Beta-only cheat panel in the pause menu, for playtesting. Not shown in the main game (BETA false).
import { BETA } from './channel.js';
import { ABIL } from './monster.js';
import { massToR } from './util.js';

const CSS = `#p-cheats{grid-column:1/-1;width:100%;box-sizing:border-box;margin-top:10px;padding:8px 10px;border:1px dashed rgba(255,200,80,.45);border-radius:10px;background:rgba(255,180,40,.06)}
#p-cheats .ch-t{font:700 11px/1 system-ui,sans-serif;letter-spacing:.14em;color:#ffc850;margin-bottom:6px;text-transform:uppercase}
#p-cheats .ch-g{display:flex;flex-wrap:wrap;gap:6px}#p-cheats .btn{flex:1 1 auto;padding:6px 8px;font-size:12px;min-width:0;width:auto;white-space:nowrap;line-height:1.1}
#p-cheats .btn.on{background:#ffc850;color:#201400}#p-cheats .ch-m{font:12px system-ui,sans-serif;color:#ffe2a0;min-height:15px;margin-top:5px}`;

const BTNS = [
  ['grow', 'Grow ×2'], ['shrink', 'Shrink ½'], ['heal', 'Heal'], ['god', 'God: OFF'],
  ['powers', 'Max powers'], ['recharge', 'Recharge'], ['win', 'Win chapter'],
];

export function installCheats(game) {
  if (!BETA || typeof document === 'undefined') return;
  const card = document.querySelector('#pause .card'); if (!card || document.getElementById('p-cheats')) return;
  const st = document.createElement('style'); st.textContent = CSS; document.head.appendChild(st);
  const box = document.createElement('div'); box.id = 'p-cheats';
  box.innerHTML = '<div class="ch-t">Cheats · beta only</div><div class="ch-g">' + BTNS.map(([k, t]) => `<button type="button" class="btn" data-ch="${k}">${t}</button>`).join('') + '</div><div class="ch-m" id="p-ch-msg"></div>';
  const row1 = card.querySelector(':scope > .row'); (row1 || card.firstChild).after(box);   /* right under Resume / Restart / Quit: visible without scrolling on a phone */
  const msg = (t) => { const e = document.getElementById('p-ch-msg'); if (e) e.textContent = t; };
  let god = false;
  const setMass = (P, k) => { const m = Math.max(P.startMass * 0.5, P.mass * k); P.mass = m; P.massTarget = m; P.R = massToR(m); P.peakR = Math.max(P.peakR, P.R); };
  const act = {
    grow(P) { setMass(P, 2); return 'Mass doubled'; },
    shrink(P) { setMass(P, 0.5); return 'Mass halved'; },
    heal(P) { P.hp = 1; P.downed = 0; P.stun = 0; P.bleed = 0; P.wound = 0; return 'Healed'; },
    god(P) { god = !god; P.invuln = god ? 1e6 : 0; box.querySelector('[data-ch="god"]').textContent = 'God: ' + (god ? 'ON' : 'OFF'); box.querySelector('[data-ch="god"]').classList.toggle('on', god); return god ? 'You take no damage and cannot be knocked down' : 'God mode off'; },
    powers(P) { let n = 0; for (const id in ABIL) { for (let L = (P.lvl[id] | 0) + 1; L <= 3; L++) { P.lvl[id] = L; try { game.onAbility(P, id, L); } catch (e) { console.warn('cheat onAbility', id, e); } n++; } } return n ? 'Every power at level 3' : 'Already at level 3'; },
    recharge(P) { for (const k in P.cd) P.cd[k] = 0; P.nukeT = 0; return 'Every power ready (Atomic Breath included)'; },
    win() { const s = game.story; if (!s) return 'Only in Story mode'; s.goalState = () => ({ ok: true, txt: '' }); return 'Chapter goal met: resume to finish it'; },
  };
  box.addEventListener('click', (ev) => {
    const b = ev.target.closest('[data-ch]'); if (!b) return; const P = game.player;
    if (!P || game.state !== 'play') { msg('Start a game first'); return; }
    try { msg(act[b.dataset.ch](P)); } catch (e) { console.error('cheat', e); msg('That cheat failed here'); }
  });
  // god mode must survive a restart or a new monster: re-applied while a game runs
  const keep = () => { const P = game.player; if (god && P && P.invuln < 1e5) P.invuln = 1e6; requestAnimationFrame(keep); }; requestAnimationFrame(keep);
}
