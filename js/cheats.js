// Beta-only cheat panel in the pause menu, for playtesting. Not shown in the main game (BETA false).
import { BETA } from './channel.js';
import { ABIL, showdownTime } from './monster.js';
import { massToR } from './util.js';
import { tearPart, growPart, resetBody, hasPart, lost, PARTS } from './body.js';   /* BODY */

const CSS = `#p-cheats{grid-column:1/-1;width:100%;box-sizing:border-box;margin-top:10px;padding:8px 10px;border:1px dashed rgba(255,200,80,.45);border-radius:10px;background:rgba(255,180,40,.06)}
#p-cheats .ch-t{font:700 11px/1 system-ui,sans-serif;letter-spacing:.14em;color:#ffc850;margin-bottom:6px;text-transform:uppercase}
#p-cheats .ch-g{display:flex;flex-wrap:wrap;gap:6px}#p-cheats .btn{flex:1 1 auto;padding:6px 8px;font-size:12px;min-width:0;width:auto;white-space:nowrap;line-height:1.1}
#p-cheats .btn.on{background:#ffc850;color:#201400}#p-cheats .ch-m{font:12px system-ui,sans-serif;color:#ffe2a0;min-height:15px;margin-top:5px}`;

const BTNS = [
  ['grow', 'Grow ×2'], ['shrink', 'Shrink ½'], ['heal', 'Heal'], ['god', 'God: OFF'],
  ['powers', 'Max powers'], ['recharge', 'Recharge'], ['win', 'Win chapter'],
];
/* BODY: take parts off the hero or the nearest rival at once, and put them back */
/* MODES: what otherwise takes minutes to appear (js/events.js, js/instinct.js, js/escape.js) */
const HAPPEN = [['e-prize', 'Event: glowing core'], ['e-bounty', 'Event: bounty'], ['e-dare', 'Event: dare'], ['e-ambush', 'Rival: ambush me'], ['e-revenge', 'Rival: wants revenge'], ['e-search', 'Survival: search for me']];
const BODY = [['b-arm', 'Lose an arm'], ['b-leg', 'Lose a leg'], ['b-tail', 'Lose the tail'], ['b-head', 'Lose the head'], ['b-heal', 'Whole again']];

export function installCheats(game) {
  if (!BETA || typeof document === 'undefined') return;
  const card = document.querySelector('#pause .card'); if (!card || document.getElementById('p-cheats')) return;
  const st = document.createElement('style'); st.textContent = CSS; document.head.appendChild(st);
  const box = document.createElement('div'); box.id = 'p-cheats';
  box.innerHTML = '<div class="ch-t">Cheats · beta only</div><div class="ch-g">' + BTNS.map(([k, t]) => `<button type="button" class="btn" data-ch="${k}">${t}</button>`).join('') + '</div><div class="ch-g" style="margin-top:6px"><button type="button" class="btn on" data-ch="b-who">Body of: YOU</button>' + BODY.map(([k, t]) => `<button type="button" class="btn" data-ch="${k}">${t}</button>`).join('') + '</div><div class="ch-g" style="margin-top:6px">' + HAPPEN.map(([k, t]) => `<button type="button" class="btn" data-ch="${k}">${t}</button>`).join('') + '</div><div class="ch-m" id="p-ch-msg"></div>';
  const row1 = card.querySelector(':scope > .row'); (row1 || card.firstChild).after(box);   /* right under Resume / Restart / Quit: visible without scrolling on a phone */
  const msg = (t) => { const e = document.getElementById('p-ch-msg'); if (e) e.textContent = t; };
  let god = false, rival = false;
  const whom = (P) => { if (!rival) return P; let b = null, d = 1e18; for (const m of game.monsters) if (m !== P && m.alive && !m.human) { const q = Math.hypot(m.x - P.x, m.z - P.z); if (q < d) { d = q; b = m; } } return b; };
  const tear = (P, id) => { const m = whom(P); if (!m) return 'No rival alive'; if (!hasPart(m, id)) return m.name + ' has no ' + id; return tearPart(m, id, null) ? `${m.name}: ${{ head: 'head', tail: 'tail', armL: 'left arm', armR: 'right arm', legL: 'left leg', legR: 'right leg' }[id]} gone. Resume to see it` : 'Already gone'; };
  const setMass = (P, k) => { const m = Math.max(P.startMass * 0.5, P.mass * k); P.mass = m; P.massTarget = m; P.R = massToR(m); P.peakR = Math.max(P.peakR, P.R); };
  const event = (k) => { const X = game.events; if (!X || !X.on || game.tier > 0) return 'Only in Duel, Feast and Free Play on the first island'; X.stop(); X.want = k; X.T = 0.5; return 'It begins when you resume'; };
  const send = (P, sneak) => { let b = null, d = 1e18; for (const m of game.monsters) if (m !== P && m.alive && m.brain && m.brain.inst && m.brain.inst.on()) { const q = Math.hypot(m.x - P.x, m.z - P.z); if (q < d) { d = q; b = m; } } if (!b) return 'Only in Duel and Free Play, with a rival alive'; const st = showdownTime(game); if (st > 36000) return 'Fighting is set to Never in this match'; game.elapsed = Math.max(game.elapsed, st + 5); const I = b.brain.inst; b.hp = 1; b.brain.heal = b.brain.tireT = 0; I.plan = { k: 'seek', o: P, T: game.t + 120, full: !sneak, sneak, wait: 0 }; return `${b.name} is on its way, ${Math.round(d)} m off. Resume`; };
  const act = {
    grow(P) { setMass(P, 2); return 'Mass doubled'; },
    shrink(P) { setMass(P, 0.5); return 'Mass halved'; },
    heal(P) { P.hp = 1; P.downed = 0; P.stun = 0; P.bleed = 0; P.wound = 0; resetBody(P); return 'Healed'; },
    god(P) { god = !god; P.invuln = god ? 1e6 : 0; box.querySelector('[data-ch="god"]').textContent = 'God: ' + (god ? 'ON' : 'OFF'); box.querySelector('[data-ch="god"]').classList.toggle('on', god); return god ? 'You take no damage and cannot be knocked down' : 'God mode off'; },
    powers(P) { let n = 0; for (const id in ABIL) { for (let L = (P.lvl[id] | 0) + 1; L <= 3; L++) { P.lvl[id] = L; try { game.onAbility(P, id, L); } catch (e) { console.warn('cheat onAbility', id, e); } n++; } } return n ? 'Every power at level 3' : 'Already at level 3'; },
    'b-who'() { rival = !rival; box.querySelector('[data-ch="b-who"]').textContent = 'Body of: ' + (rival ? 'RIVAL' : 'YOU'); return rival ? 'The buttons act on the nearest rival' : 'The buttons act on you'; },
    'b-arm': (P) => tear(P, lost(whom(P) || P, 'armL') > 0 ? 'armR' : 'armL'), 'b-leg': (P) => tear(P, lost(whom(P) || P, 'legL') > 0 ? 'legR' : 'legL'), 'b-tail': (P) => tear(P, 'tail'), 'b-head': (P) => tear(P, 'head'),
    'b-heal'(P) { const m = whom(P); if (!m) return 'No rival alive'; for (const k of PARTS) growPart(m, k); resetBody(m); m.hp = 1; m.downed = 0; m.stun = 0; return m.name + ' is whole'; },
    'e-prize': () => event('prize'), 'e-bounty': () => event('bounty'), 'e-dare': () => event('dare'), 'e-ambush': (P) => send(P, true), 'e-revenge': (P) => send(P, false),
    'e-search'(P) { const X = game.escape; if (!X) return 'Only in Survival'; X.who = null; X.lullT = 1e4; game.elapsed = Math.max(game.elapsed, game.cfg.truce ?? 40); return 'One of them has your scent. Resume'; },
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
