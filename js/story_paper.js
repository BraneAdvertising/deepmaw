// STORY: the morning paper. Chapters that end with the town talking about it close on the front page of THE HARBOR HERALD: a headline for what was done, and on it a photograph of the player's own last moments,
// taken from the canvas while the closing shot runs. The paper gets thinner as the city does. Plain DOM inside the cut-scene layer (js/cine.js), nothing is loaded and nothing is drawn in 3D.
//   shoot(g)            keeps the picture that is drawn in this frame (a small grey copy), for the next page
//   page(g, story)      -> the element, or null when this chapter has no paper.  Story.paperShot puts it into the closing scene and takes it away again
import { fmtDispLen, dispH } from './scale.js';

const CSS = `#cine .np{--npc:calc(max(10px,2.4vh) + var(--sub) * 1.9 + 1vh + var(--sab,0px));position:absolute;left:50%;top:calc((100vh - var(--npc)) / 2 + 1vh);width:min(94vw,calc((100vh - var(--npc) - 4vh) * 1.42));aspect-ratio:1.42;transform:translate(-50%,-50%);pointer-events:none;color:#191612;font-family:Georgia,'Times New Roman',Times,serif;container-type:size;opacity:0}
#cine .np>div{position:absolute;inset:0;padding:3cqh 3.6cqw 0;overflow:hidden;background:#e9e1cc radial-gradient(120% 90% at 30% 20%,#f3ecd9,#e6ddc6 60%,#cfc4a8);box-shadow:0 1.4cqh 5cqh rgba(0,0,0,.65),inset 0 0 9cqh rgba(92,70,30,.22)}
#cine .np>div::after{content:'';position:absolute;left:0;right:0;top:50%;height:1.6cqh;transform:translateY(-50%);background:linear-gradient(rgba(60,44,20,.0),rgba(60,44,20,.16),rgba(255,250,235,.3),transparent)}
#cine .np .m{text-align:center;font-weight:700;font-size:8.2cqh;line-height:1;letter-spacing:.03em;white-space:nowrap}
#cine .np .d{display:flex;justify-content:space-between;margin-top:1.2cqh;padding:.7cqh .4cqw;border-top:.35cqh solid;border-bottom:.2cqh solid;font-size:2.1cqh;letter-spacing:.08em;white-space:nowrap}
#cine .np .h{margin:1.6cqh 0 1cqh;text-align:center;font-weight:700;font-size:10.6cqh;line-height:.98;letter-spacing:-.005em;text-transform:uppercase;white-space:nowrap}
#cine .np .s{text-align:center;font-style:italic;font-size:3.5cqh;line-height:1.2;margin-bottom:1.5cqh;text-wrap:balance}
#cine .np .b{display:grid;grid-template-columns:1fr 3.5fr 1fr;gap:2.2cqw;font-size:2.6cqh;line-height:1.32}#cine .np .b p{margin:0 0 1cqh;hyphens:auto}#cine .np .b b{display:block;font-size:2.9cqh;line-height:1.1;margin-bottom:.6cqh}
#cine .np .b>div+div{border-left:.12cqh solid rgba(25,22,18,.4);padding-left:1.4cqw}
#cine .np canvas{display:block;width:100%;filter:grayscale(1) contrast(1.25) sepia(.18);border:.2cqh solid #2a251c}#cine .np .c{font-size:1.95cqh;font-style:italic;margin-top:.6cqh}
@keyframes npin{from{opacity:0;transform:translate(-50%,-50%) rotate(-560deg) scale(.04)}12%{opacity:1}to{opacity:1;transform:translate(-50%,-50%) rotate(var(--np-r,-2.2deg)) scale(1)}}@keyframes npfade{from{opacity:0}to{opacity:1;transform:translate(-50%,-50%) rotate(var(--np-r,-2.2deg))}}
#cine .np.on{animation:npin .95s cubic-bezier(.16,.72,.3,1) forwards}#cine .np.on.soft{animation:npfade .6s forwards}
#cine .np.off{transition:opacity .4s;opacity:0!important;animation:none;transform:translate(-50%,-50%) rotate(var(--np-r,-2.2deg))}`;

/* the pages: h headline, s the line under it, a / b the columns left and right of the photograph (title, text), c what the photograph is said to show. {h} its height, {n} what it has eaten in this chapter */
const PAGES = {
  beach: { d: ['SUNDAY MORNING', 'FINE AND WARM', '5 CENTS'], h: 'Thing on the beach', s: 'Lifeguard describes it as “{h} tall and not a dog”', a: ['Biscuit still missing', 'The owner of a small brown dog has called off the search after speaking to a witness.'], b: ['Sausages', 'The boardwalk stand reports its whole stock gone, with the stand.'], c: 'Taken by a visitor, who then left.' },
  wanted: { d: ['LATE NIGHT EXTRA', 'RAIN', '5 CENTS'], h: 'Harbor Beast at large', s: 'Police lose it twice. It loses nobody.', a: ['Stay indoors', 'Residents are asked to lock their doors. A locksmith on Fifth Street reports that this does not help.'], b: ['Correction', 'Yesterday this paper called it “a large dog”. The dog’s family has complained.'], c: 'The Beast, {h}, on its way out of town.' },
  mercy: { d: ['MORNING EDITION', 'STORM PASSING', '5 CENTS'], h: 'Hospital has no patients', s: 'Nor doctors. Mayor telephones the army.', a: ['Visiting hours', 'St. Mercy is closed until further notice. Flowers may be left at the new entrance.'], b: ['By the numbers', 'Beds free: all. Waiting time: none. Height of the intruder: {h}.'], c: 'Leaving by the wall.' },
  cordon: { d: ['ARMY EDITION', 'MIST, THEN SUN', 'PASSED BY THE CENSOR'], h: 'The line held for nine hours', s: 'It was six. The army is falling back to Fort Calder, “to rest”.', a: ['No cause for alarm', 'A spokesman says the creature is contained in the area it has chosen.'], b: ['Hangar 9', 'There is no Hangar 9, the army confirms, unasked.'], c: 'The creature, {h}. Soldiers not shown.' },
  titans: { p: 'HERALD', d: ['ONE SHEET ONLY', 'DUST', 'FREE'], h: 'City eaten', s: 'All three want seconds. Last ferry leaves now.', a: ['For sale', 'Office block, twelve floors, now four. Sea view on all sides.'], b: ['Thank you', 'To our readers, wherever they are running. We print next from a boat.'], c: 'What used to be downtown. {h} of guest.' },
  isles: { p: 'The Herald, at sea', d: ['PRINTED ON A BOAT', 'WAVES', 'PAID IN FISH'], h: 'Atlas now a pamphlet', s: 'Mapmakers ask it to stop. It does not read.', a: ['Holidays', 'All island bookings are cancelled. So are the islands.'], b: ['Position', 'We do not know where we are. There is nothing left to compare it with.'], c: 'Seen from the last mast: {h}.' },
};

/* the album: one small photograph per chapter of this story, for the credits (localStorage 'dm_story_photos', about 15 KB each; forgotten by New story) */
const AKEY = 'dm_story_photos', TITLES = { spawn: 'The shallows. Nobody believed the fishermen.', beach: 'The beach, a holiday weekend.', wanted: 'The Harbor Beast, wanted.', mercy: 'St. Mercy, after visiting hours.', cordon: 'The line, as it was held.', fort: 'Fort Calder. Hangar 9 not shown.', deep: 'Somewhere off the coast.', fission: 'The harbor, the evening it glowed.', titans: 'Downtown, one sheet edition.', isles: 'Holiday season.', world: 'The last picture taken from the Earth.', solar: 'Not taken by us. Nobody is out there.' };
let ALBUM = null;
const album = () => { if (!ALBUM) { try { ALBUM = JSON.parse(localStorage.getItem(AKEY) || '{}') || {}; } catch (e) { ALBUM = {}; } } return ALBUM; };
function keep(id, c) { try { const s = document.createElement('canvas'); s.width = 360; s.height = 235; s.getContext('2d').drawImage(c, 0, 0, 360, 235); album()[id] = s.toDataURL('image/jpeg', 0.6); localStorage.setItem(AKEY, JSON.stringify(ALBUM)); } catch (e) { /* no room: this visit still has it */ } }
export function dropAlbum() { ALBUM = {}; try { localStorage.removeItem(AKEY); } catch (e) { /* private mode */ } }
/** the album for the credits, in the order of the story -> { html, n } or null */
export function albumHtml() { const A = album(), L = Object.keys(TITLES).filter((k) => typeof A[k] === 'string' && /^data:image\/jpeg;base64,[\w+/=]+$/.test(A[k])); return L.length ? { n: L.length, html: L.map((k, i) => `<figure style="--r:${i % 2 ? 1.2 : -1.4}deg"><img alt="" src="${A[k]}"><figcaption>${TITLES[k]}</figcaption></figure>`).join('') } : null; }

let PHOTO = null;
/** the picture on the canvas when this frame has been drawn: a microtask runs after the frame's callback, while the drawing buffer still holds it */
export function shoot(g) {
  const id = g && g.story && g.story.ch && g.story.ch.id; PHOTO = null; const src = g && g.renderer && g.renderer.domElement; if (!src || typeof document === 'undefined') return;
  Promise.resolve().then(() => { try {
    const w = 460, h = 300, c = document.createElement('canvas'), W = src.width, H = src.height; c.width = w; c.height = h; const x = c.getContext('2d'), k = Math.min(W / w, H / h) * 0.74, sw = w * k, sh = h * k; x.drawImage(src, (W - sw) / 2, (H - sh) * 0.5, sw, sh, 0, 0, w, h);
    const d = x.getImageData(0, 0, w, h), p = d.data; let lo = 255, hi = 0; for (let i = 0; i < p.length; i += 64) { const v = 0.3 * p[i] + 0.6 * p[i + 1] + 0.1 * p[i + 2]; if (v < lo) lo = v; if (v > hi) hi = v; } if (hi - lo < 6) return;   /* a blank picture is none */
    const f = 235 / Math.max(40, hi - lo);   /* press contrast: night pictures would print black */ for (let y = 0; y < h; y++) for (let q = 0; q < w; q++) { const i = (y * w + q) * 4, v = Math.pow(Math.max(0, (0.3 * p[i] + 0.6 * p[i + 1] + 0.1 * p[i + 2] - lo) * f / 235), 0.72) * 235, s = (Math.sin((q + y) * 1.15) + Math.sin((q - y) * 1.15)) * 16; p[i] = p[i + 1] = p[i + 2] = 12 + v * 0.93 + s; }
    x.putImageData(d, 0, 0); PHOTO = c; if (id) keep(id, c);
  } catch (e) { /* no picture: the page prints without one */ } });
}
export const hasPaper = (id) => !!PAGES[id];
export function page(g, story) {
  const P = PAGES[story.ch.id]; if (!P || typeof document === 'undefined') return null; const root = document.getElementById('cine'); if (!root) return null;
  if (!document.getElementById('np-css')) { const s = document.createElement('style'); s.id = 'np-css'; s.textContent = CSS; document.head.appendChild(s); }
  const hgt = fmtDispLen(dispH(g.player.R, g.tier)), T = (t) => t.replace('{h}', hgt), mk = (tag, cls, txt, up) => { const e = document.createElement(tag); if (cls) e.className = cls; if (txt) e.textContent = T(txt); up.appendChild(e); return e; };
  const el = document.createElement('div'); el.className = 'np' + (g.hud && g.hud.feel && g.hud.feel.reduced ? ' soft' : ''); const b = mk('div', '', '', el);
  mk('div', 'm', P.p || 'The Harbor Herald', b); { const d = mk('div', 'd', '', b); for (const t of P.d) mk('span', '', t, d); } mk('div', 'h', P.h, b).style.fontSize = Math.min(10.6, 188 / P.h.length).toFixed(2) + 'cqh'; /* one line across the page */ mk('div', 's', P.s, b);
  const B = mk('div', 'b', '', b), col = (c) => { const e = mk('div', '', '', B); mk('b', '', c[0], e); mk('p', '', c[1], e); }; col(P.a); { const m = mk('div', '', '', B); if (PHOTO) m.appendChild(PHOTO); mk('div', 'c', P.c, m); } col(P.b);
  root.insertBefore(el, root.querySelector('.cc')); PHOTO = null; return el;
}
