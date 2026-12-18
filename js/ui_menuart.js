// Menu portraits for the monster pickers. Each species gets a painted icon at once; behind the menu, one species at a time is built
// in time slices (buildMonsterGen, ~8 ms a frame), shot with the HUD's portrait camera (snapPortrait) and cached in memory and in
// localStorage, so later visits show the real face straight away. Any failure keeps the painted icon.
import { PALETTES, buildMonsterGen, animateMonster } from './monsterModel.js';
import { snapPortrait } from './ui_portrait.js';
import { paintFallback } from './ui_art.js';
import { KAIJU_ON, kaijuShowcase } from './kaijuModel.js';   /* KAIJU: with the GLB models on, the pickers show their faces (the namesake adult form) */

const STORE = KAIJU_ON ? 'dm_mpt_k2' : 'dm_mpt_v3', SHOT = new Map(), queue = [], FAIL = new Map();
let busy = false, retry = 0;
try { const o = JSON.parse(localStorage.getItem(STORE) || '{}'); for (const k in o) { if (!PALETTES[k]) continue; const im = new Image(); im.onload = () => { SHOT.set(k, im); refresh(k); }; im.src = o[k]; } } catch (e) { /* private mode / bad cache */ }

function save(k, cv) { try { const o = JSON.parse(localStorage.getItem(STORE) || '{}'); o[k] = cv.toDataURL('image/png'); localStorage.setItem(STORE, JSON.stringify(o)); } catch (e) { /* quota / private mode */ } }
// The beta mesh is loaded only when a match starts. Use the sculpt portrait
// here so a procedural fallback snapshot never overwrites its menu tile.
if (PALETTES.abyssal) {
  const im = new Image();
  im.onload = () => { SHOT.set('abyssal', im); refresh('abyssal'); };
  im.src = './kaiju/abyssal/portrait.png';
}

export function paintSculpt(cv, key) {
  if (key !== 'abyssal' || !SHOT.has(key)) return false;
  const ctx = cv.getContext('2d');
  ctx.clearRect(0, 0, cv.width, cv.height);
  ctx.drawImage(SHOT.get(key), 0, 0, cv.width, cv.height);
  return true;
}

function refresh(k) { document.querySelectorAll(`canvas.mpt[data-k="${k}"]`).forEach(draw); }

function paintRandom(cv) {
  const S = cv.width, c = cv.getContext('2d'); c.clearRect(0, 0, S, S);
  const g = c.createRadialGradient(S / 2, S * 0.45, S * 0.05, S / 2, S / 2, S * 0.5); g.addColorStop(0, '#2b4a52'); g.addColorStop(1, '#0b1317');
  c.fillStyle = g; c.beginPath(); c.arc(S / 2, S / 2, S * 0.44, 0, Math.PI * 2); c.fill(); c.lineWidth = S * 0.05; c.strokeStyle = '#05080a'; c.stroke();
  c.fillStyle = '#9ff7ff'; c.shadowColor = '#38f0ff'; c.shadowBlur = S * 0.08; c.font = `900 ${Math.round(S * 0.56)}px system-ui,sans-serif`; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillText('?', S / 2, S * 0.53); c.shadowBlur = 0;
}

function draw(cv) {
  const k = cv.dataset.k, c = cv.getContext('2d');
  if (k === 'random') { paintRandom(cv); return; }
  const s = SHOT.get(k);
  if (s) { c.clearRect(0, 0, cv.width, cv.height); c.imageSmoothingQuality = 'high'; c.drawImage(s, 0, 0, cv.width, cv.height); return; }
  try { paintFallback(cv, PALETTES[k], k); } catch (e) { /* keep blank */ }
  if (k !== 'abyssal' && PALETTES[k] && !queue.includes(k) && (FAIL.get(k) || 0) < 2) queue.push(k);
}

/** paint every picker portrait under `root` and start shooting the missing species in the background */
export function fillPortraits(root) { if (!root) return; root.querySelectorAll('canvas.mpt').forEach(draw); pump(); }

const frame = () => new Promise((r) => requestAnimationFrame(() => r()));
async function pump() {
  if (busy || !queue.length) return;
  const g = window.__dm;
  if (!g || !g.renderer || !g.scene || g.state !== 'attract' || document.hidden) { if (retry++ < 240) setTimeout(pump, 500); return; }   // the attract scene supplies the lights; wait for it
  busy = true;
  try {
    while (queue.length) {
      const k = queue[0], i = Object.keys(PALETTES).indexOf(k);
      if (SHOT.has(k)) { queue.shift(); continue; }
      if (g.state !== 'attract') break;   // a match is loading: leave the rest for the next menu visit
      let M = null;
      if (KAIJU_ON) { try { M = await kaijuShowcase(k, 2, g); } catch (e) { M = null; } if (g.state !== 'attract') { if (M) M.dispose(); break; } }
      if (!M) {
      const gen = buildMonsterGen(k, 9001 + i * 13); let r;
      for (;;) { const t0 = performance.now(); while (!(r = gen.next()).done && performance.now() - t0 < 8); if (r.done) break; await frame(); if (g.state !== 'attract') break; }
      if (!r || !r.done) break;
      M = r.value; }
      const grp = M.group; if (!M.kzShow) { const st = { t: 0, phase: 0.4, stride: 0, speedN: 0, eat: 0, roar: 0, breath: 0, crouch: 0, hit: 0, air: 0, turn: 0, look: 0, tailSwing: 0, charge: 0, R: 30 }; for (let n = 0; n < 4; n++) { st.t += 0.05; try { animateMonster(M, st, 0.05); } catch (e) { /* pose stays neutral */ } } M.flash = 0; M.pulse = 0; for (let n = 0; n < 3; n++) { st.t += 0.05; try { animateMonster(M, st, 0.05); } catch (e) { /* ignore */ } M.flash = 0; M.pulse = 0; } }   /* the adult form, posed: the face the player knows from the title screen */
      grp.position.set(0, -1e5, 0); grp.updateMatrixWorld(true); g.scene.add(grp);   // far below every camera: only the portrait camera (its own layer) sees it
      const cv = document.createElement('canvas'); cv.width = cv.height = 128; let ok = false;
      try { ok = await snapPortrait(g, { model: M }, cv); } catch (e) { ok = false; }
      g.scene.remove(grp); try { M.dispose(); } catch (e) { /* ignore */ }
      queue.shift();
      if (ok) { SHOT.set(k, cv); save(k, cv); refresh(k); } else FAIL.set(k, (FAIL.get(k) || 0) + 1);
      await frame();
    }
  } finally { busy = false; }
  if (queue.length) setTimeout(pump, 1000);
}
