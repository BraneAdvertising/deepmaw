// CREDITS AND LICENCES: what the player can read in the desktop app (Settings). Only facts that the repo itself proves stand here; who made the sounds, voices and models is
// the owner's to fill in before a sale (docs/STORE.md, "Papers"): add a line to MADE.
const MADE = [];   /* e.g. ['Sound', 'Name of the person'] */
const MIT = `Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.`;
const esc = (s) => String(s).replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
/** D: the desktop app's bridge, for the folder with the browser engine's own licences */
export function openCredits(D = null) {
  let el = document.getElementById('dm-credits'); const back = document.activeElement;
  if (!el) {
    el = document.createElement('div'); el.id = 'dm-credits'; el.className = 'overlay hidden'; el.style.zIndex = 80;
    el.innerHTML = `<div class="card help" role="dialog" aria-modal="true" style="max-width:760px"><h2>CREDITS</h2><p>DEEPMAW${D && D.boot ? ', version ' + esc(D.boot.version) : ''}. The story, its places, people and monsters are invented.</p>${MADE.map(([a, b]) => `<p><b>${esc(a)}:</b> ${esc(b)}</p>`).join('')}<h2 style="font-size:26px;margin-top:18px">LICENCES</h2><p><b>three.js</b> draws the picture. Copyright 2010-2024 three.js authors.</p><p><b>Electron</b> is the program around the game. Copyright Electron contributors, copyright 2013-2020 GitHub Inc. It contains <b>Chromium</b>, whose many parts have licences of their own: they lie beside the game as LICENSES.chromium.html.</p><p style="font-size:14px;white-space:pre-line">three.js and Electron are used under the MIT licence:\n\n${esc(MIT)}</p><div class="row"><button class="btn pri" type="button">Back</button>${D && D.licences ? '<button class="btn" type="button">Show the licence file</button>' : ''}</div></div>`;
    document.body.appendChild(el); const [b, f] = el.querySelectorAll('.btn'); b.addEventListener('click', () => { el.classList.add('hidden'); if (el._back && el._back.isConnected) el._back.focus({ preventScroll: true }); }); if (f) f.addEventListener('click', () => D.licences());
    addEventListener('keydown', (e) => { if (el.classList.contains('hidden')) return; if (e.code === 'Escape') { e.preventDefault(); e.stopImmediatePropagation(); b.click(); } else if (/^Arrow(Up|Down)$|^Page/.test(e.code)) { e.preventDefault(); e.stopImmediatePropagation(); el.firstChild.scrollBy(0, (/Up/.test(e.code) ? -1 : 1) * (/^Page/.test(e.code) ? 300 : 60)); } }, true);
  }
  el._back = back; el.classList.remove('hidden'); el.firstChild.scrollTop = 0; try { el.querySelector('.btn').focus({ preventScroll: true }); } catch (e) { /* not focusable */ }
}
