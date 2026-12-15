// STORY:voice  Recorded voice lines for story mode: Japanese audio, English subtitles.
//
//   snd/vo/lines.json   voice -> [{ id, ja, text, caption, ch, where, note, f, off, dur }]   (tools/voice_lines.py + tools/align_vo.py)
//   snd/vo/<f>.mp3      one file per chapter key (p = prologue, c1..c13 = chapters, x1..x4 = cut-scenes); a line is `dur` seconds at `off`
//
//   A chapter gets one Vo (Story.begin). It loads the chapter's file(s) and then speaks:
//     opening   the narrator's opening lines, once the chapter card is over
//     goal      the narrator's line for a goal, when that goal is met (Story.toast)
//     closing / failure   when the chapter ends (Story.outro)
//     match     any caption or radio line the game shows whose words are a recorded line (cine captions and cards, Police.say)
//     scene     the lines of a cut-scene (x1 Hangar 9, x2 the retreat, x3 the meltdown, x4 leaving Earth), when that scene starts
//     event     lines bound to something that happens (an officer eaten, spotted, lost ...): Vo.event(name)
//     ambient   everything else of the chapter (radio, PA, news, beach voices), in script order, one every AMBIENT seconds of play
//   One line at a time; a line never cuts another off. With no recording for a line nothing is said and nothing is shown.
//   Lines play through the game's master volume (so mute and the volume slider apply) and push the music down a little.

const AMBIENT = 17, FIRST = 9;          // seconds of play between ambient lines / before the first one
const SCENES = { 'fort-reveal': 'x1', 'deep-reveal': 'x2', 'fission-outro': 'x3', 'late-stepoff': 'x4' };   // cut-scene id -> its lines
const WITH = { c6: ['x1'], c7: ['x2'], c8: ['x3'], c11: ['x4'], c1: ['p'] };                                // extra files a chapter needs
// script notes that are wired to an event; every other noted line simply takes its turn in the ambient order
const EVENTS = [[/^an officer eaten$/, 'eat:Police Officer'], [/^after the dog is eaten$/, 'eat:Dog'], [/^a patient eaten/, 'eat:Patient'], [/^a jeep eaten/, 'eat:Jeep'],
  [/^spotted( after growth)?$/, 'spotted'], [/^heat reaches zero$/, 'lost'], [/^(\d+) eaten$/, 'count'], [/^(chapter start|fight start|on entering)$/, 'start'], [/^straight after the line above$/, 'chain'],
  [/^first solid hit$/, 'ferrox:hit'], [/^phase change$/, 'ferrox:phase2'], [/^final phase$/, 'ferrox:phase3'], [/^downed$/, 'ferrox:down'], [/^you charge the breath$/, 'ferrox:charge'], [/^it gets back up$/, 'ferrox:up']];   /* the FERROX fight: StoryFission */
const CUT_AFTER = { x3: 2 };   /* in a cut-scene the other voices come in after this many narrator lines (x3: FERROX's last words follow "A long one.") */
/* chapters whose goals are worded too differently from their recorded lines to match by shared words: goal index -> its line (null: none) */
const PIN = { c7: [/^Ambushes/, null, /^70 meters/], c8: [/staggered/, /destroyed/], c9: [/^276/, null], c10: [/^Islands eaten/, /^Seas crossed/, null], c11: [/^One rival dead/, null, null] };
/* goal lines that belong to a moment instead of a goal */
const MOMENT = [[/^FERROX lost you/, 'hunterlost'], [/is down\. Charge|^Rival down/, 'rivaldown'], [/^Bigger than both/, 'bigger'], [/^Big enough\. Pick/, 'held']];
const TAGS = { 'police.js': '', pa: 'P.A.', 'nature note': 'NATURE NOTE', ticker: 'NEWS' };
const VOICE_TAG = { dispatch: 'DISPATCH', officer_a: 'UNIT 12', officer_b: 'UNIT 7', hospital: 'ST. MERCY', military: 'COMMAND', ferrox: 'FERROX', news: 'NEWS', beach: '' };
const STOP = new Set(['the', 'and', 'eat', 'eaten', 'grow', 'out', 'now', 'you', 'for', 'are', 'not', 'big', 'enough', 'from', 'below', 'bonus', 'all', 'its']);
const norm = (t) => String(t || '').toLowerCase().replace(/^[a-z0-9 .'-]{2,24}:\s+/, '').replace(/[^a-z0-9]+/g, ' ').trim();

let LINES = null;                        // promise of lines.json (shared by every chapter)
const BUFS = {};                         // file key -> promise of an AudioBuffer (or null)
function lines() { return LINES || (LINES = fetch(new URL('../snd/vo/lines.json', import.meta.url)).then((r) => (r.ok ? r.json() : {})).catch(() => ({}))); }
function buffer(ctx, key) {
  if (!ctx || typeof fetch !== 'function') return Promise.resolve(null);
  return BUFS[key] || (BUFS[key] = fetch(new URL('../snd/vo/' + key + '.mp3', import.meta.url)).then((r) => (r.ok ? r.arrayBuffer() : null)).then((b) => (b ? ctx.decodeAudioData(b) : null)).catch(() => null));
}
/** fetch and decode a chapter's voice files ahead of time (Game.resetSession: the world takes seconds to build, the newsreel then starts in step with its lines) */
export function preload(ctx, key) { const keys = [key, ...(WITH[key] || [])]; return lines().then((L) => { const has = new Set(); for (const v of Object.keys(L)) for (const r of L[v]) if (r.f) has.add(r.f); return Promise.all(keys.filter((k) => has.has(k)).map((k) => buffer(ctx, k))); }).catch(() => null); }
const CSS = `#vo-sub{position:fixed;left:50%;bottom:23%;transform:translateX(-50%);z-index:41;max-width:min(880px,88vw);padding:7px 16px 8px;border-radius:10px;background:rgba(10,12,18,.72);color:#fff;font:600 17px/1.35 Inter,system-ui,sans-serif;text-align:center;letter-spacing:.01em;text-shadow:0 1px 2px #000;pointer-events:none;opacity:0;transition:opacity .18s}
#vo-sub.on{opacity:1}#vo-sub b{display:inline-block;margin-right:.6em;color:#ffd75e;font-weight:800;font-size:.78em;letter-spacing:.09em}
body.cine #vo-sub{bottom:21%}@media (max-width:760px),(max-height:500px){#vo-sub{font-size:13px;padding:5px 11px 6px;bottom:20%}}`;

export class Vo {
  constructor(g, key, goalTexts) {
    this.g = g; this.key = key; this.goalTexts = goalTexts || []; this.wait = []; this.q = []; this.cur = null; this.timer = 0; this.dead = false; this.rows = []; this.byText = new Map(); this.byId = {}; this.pool = []; this.ev = {}; this.said = new Set();
    this.t = 0; this.next = FIRST; this.opened = false; this.eaten = 0; this.sceneId = null; this.ready = false;
    if (typeof document !== 'undefined') {
      if (!document.getElementById('vo-css')) { const st = document.createElement('style'); st.id = 'vo-css'; st.textContent = CSS; document.head.appendChild(st); }
      this.el = document.getElementById('vo-sub'); if (!this.el) { this.el = document.createElement('div'); this.el.id = 'vo-sub'; document.body.appendChild(this.el); }
    }
    const keys = [key, ...(WITH[key] || [])];
    /* loaded: resolves once the lines are sorted and the chapter's files are decoded (the prologue waits for it, briefly) */
    this.loaded = lines().then((L) => { if (this.dead) return null; this.index(L, keys); this.ready = true; const ctx = g.audio && g.audio.ctx, ps = []; for (const k of keys) if (this.rows.some((r) => r.f === k)) ps.push(buffer(ctx, k));   /* a chapter with no recorded lines has no file */
      const now = Date.now(); for (const w of this.wait) if (now - w.t < 1500) this.match(w.text); this.wait.length = 0; if (this.sceneId) { const id = this.sceneId; this.sceneId = null; this.onScene(id); } return Promise.all(ps); }).catch(() => null);
  }
  /** sorts the chapter's recorded lines into what triggers them */
  index(L, keys) {
    const cuts = Object.values(SCENES);
    for (const v of Object.keys(L)) for (const r of L[v]) {
      if (!keys.includes(r.ch) || r.off === undefined) continue; r.voice = v; this.rows.push(r); this.byId[r.id] = r;
      for (const t of [r.caption, r.text]) { const n = norm(t); if (n && !this.byText.has(n)) this.byText.set(n, r); }
    }
    const order = (r) => Object.keys(L).indexOf(r.voice) * 1000 + +r.id.slice(-3);
    const of = (w) => this.rows.filter((r) => r.ch === this.key && r.voice === 'narrator' && r.where === w);
    this.opening = of('opening'); const gl = of('goal'); this.closing = of('closing'); this.failure = of('failure');
    /* a goal's line: the narrator line that shares the most words with the goal ("Eat soldiers" -> "Soldiers eaten. ..."); goal lines no goal claims are said at the end */
    const words = (t) => new Set(String(t).toLowerCase().replace(/[^a-z0-9 ]+/g, ' ').split(' ').filter((w) => w.length >= 3 || /^\d+$/.test(w)).filter((w) => !STOP.has(w)).map((w) => (/^\d/.test(w) ? w : w.slice(0, 5))));
    const free = gl.slice(), pin = PIN[this.key]; this.goals = pin ? this.goalTexts.map((t, i) => { const re = pin[i], r = re ? free.find((x) => re.test(x.text)) : null; if (r) free.splice(free.indexOf(r), 1); return r || null; }) : this.goalTexts.map((t) => { const a = words(t); let best = null, bs = 0; for (const r of free) { let n = 0; for (const w of words(r.text)) if (a.has(w)) n++; if (n > bs) { bs = n; best = r; } } if (best) free.splice(free.indexOf(best), 1); return best; });
    const moment = []; for (const r of free.slice()) { const m = MOMENT.find((x) => x[0].test(r.text)); if (m) { (this.ev[m[1]] || (this.ev[m[1]] = [])).push(r); moment.push(r); free.splice(free.indexOf(r), 1); } }
    this.closing = free.concat(this.closing);
    this.cut = {}; for (const k of cuts) { const l = this.rows.filter((r) => r.ch === k).sort((a, b) => order(a) - order(b)), n = CUT_AFTER[k]; if (n) { const nar = l.filter((r) => r.voice === 'narrator'), oth = l.filter((r) => r.voice !== 'narrator'); this.cut[k] = nar.slice(0, n).concat(oth, nar.slice(n)); } else this.cut[k] = l; }
    const fixed = new Set([...this.opening, ...this.goals, ...this.closing, ...this.failure, ...moment]);
    let prev = null;
    for (const r of this.rows) {
      if (r.ch !== this.key || fixed.has(r) || r.where === 'police.js' || r.where === 'countdown') { prev = r; continue; }   /* police.js lines are spoken when the game shows them */
      let hit = null; for (const [re, nm] of EVENTS) { const m = re.exec(r.note || ''); if (m) { hit = nm === 'count' ? 'count:' + m[1] : nm; break; } }
      if (hit === 'chain' && prev) prev.then = r; else if (hit && hit !== 'chain') (this.ev[hit] || (this.ev[hit] = [])).push(r); else this.pool.push(r);
      prev = r;
    }
  }
  tag(r) { if (r.voice === 'narrator') return TAGS[r.where] || ''; const w = r.where in TAGS ? TAGS[r.where] : r.where.toUpperCase(); return w || VOICE_TAG[r.voice] || ''; }
  /** queues lines (a line is said once per chapter unless `again`) */
  say(rows, o) {
    o = o || {}; if (this.dead || !rows) return; const items = [];
    for (const r of (Array.isArray(rows) ? rows : [rows])) {
      if (!r || (!o.again && this.said.has(r.id))) continue; this.said.add(r.id); items.push({ r, quiet: !!o.quiet });
      if (r.then && !this.said.has(r.then.id)) { this.said.add(r.then.id); items.push({ r: r.then }); }
    }
    if (o.front) this.q.unshift(...items); else this.q.push(...items);
    this.pump();
  }
  /** a caption, card or radio line the game is showing: speak it if it was recorded. True when it was. */
  match(text) { if (this.dead) return false; if (!this.ready) { this.wait.push({ text, t: Date.now() }); return false; } const r = this.byText.get(norm(text)); if (!r || this.said.has(r.id)) return false; this.say(r, { quiet: !this.cur && !this.q.length }); return true; }
  /** seconds a shown line takes to say (0: not recorded) */
  durOf(text) { const r = this.ready && this.byText.get(norm(text)); return r && r.dur ? r.dur : 0; }
  /** say a recorded line the game does not show itself: with its subtitle */
  speak(text) { const r = this.ready && this.byText.get(norm(text)); if (r) this.say(r); return !!r; }
  /** stop talking now and forget what was queued (a skipped newsreel) */
  hush() { this.q.length = 0; clearTimeout(this.timer); if (this.src) { try { this.src.stop(); } catch (e) { /* ended */ } this.src = null; } if (this.cur) this.duck(false); this.cur = null; if (this.el) this.el.classList.remove('on'); }
  event(name) { if (!this.ready || this.dead) return; const l = this.ev[name]; if (l && l.length) this.say(l.shift(), { front: true }); }
  goal(i) { if (this.ready && this.goals[i]) this.say(this.goals[i], { front: true }); }
  end(kind) { if (!this.ready) return; this.q.length = 0; this.say(kind === 'victory' ? this.closing : this.failure.slice(0, 1)); }
  onEat(e) { if (!this.ready) return; const n = e && e.k && e.k.name; if (n) this.event('eat:' + n); this.eaten++; this.event('count:' + this.eaten); }
  /** per frame of play (not in cut-scenes, not when the chapter is over): the opening lines, then the ambient ones */
  tick(dt) {
    if (!this.ready || this.dead) return; const g = this.g, cine = g.cine && g.cine.active;
    if (cine) return; this.t += dt;
    if (!this.opened) { this.opened = true; this.say(this.opening); this.event('start'); this.next = this.t + FIRST; return; }
    if (this.cur || this.q.length) { this.next = Math.max(this.next, this.t + AMBIENT * 0.6); return; }
    if (this.t >= this.next && this.pool.length) { this.say(this.pool.shift()); this.next = this.t + AMBIENT; }
  }
  /** a cut-scene starts (Cine.play): the lines of a scene that has its own */
  onScene(id) { if (this.dead) return; if (!this.ready) { this.sceneId = id; return; } const k = SCENES[id]; if (k && this.cut[k] && this.cut[k].length) { this.q.length = 0; this.say(this.cut[k]); } }
  pump() {
    if (this.cur || this.dead || !this.q.length) return; const it = this.q.shift(), r = it.r, g = this.g, A = g.audio, ctx = A && A.ctx; this.cur = it;
    const done = () => { if (this.cur !== it) return; this.cur = null; if (this.el) this.el.classList.remove('on'); this.duck(false); this.timer = setTimeout(() => this.pump(), 260); };
    const show = () => { if (!this.el || it.quiet) return; const tg = this.tag(r); this.el.innerHTML = ''; if (tg) { const b = document.createElement('b'); b.textContent = tg; this.el.appendChild(b); } this.el.appendChild(document.createTextNode(r.caption || r.text)); this.el.classList.add('on'); };
    buffer(ctx, r.f).then((buf) => {
      if (this.dead || this.cur !== it) return; show();
      if (buf && ctx && A.master && ctx.state === 'running') {
        try { const s = ctx.createBufferSource(), gn = ctx.createGain(); s.buffer = buf; gn.gain.value = 1.25; s.connect(gn); gn.connect(A.master); s.start(ctx.currentTime + 0.02, Math.max(0, r.off), r.dur + 0.05); this.src = s; this.duck(true); } catch (e) { /* no sound: the subtitle still shows */ }
      }
      this.timer = setTimeout(done, (r.dur + 0.1) * 1000);
    });
  }
  duck(on) { const A = this.g.audio, c = A && A.ctx; if (!c || !A.musBus) return; try { A.musBus.gain.setTargetAtTime(on ? 0.13 : 0.26, c.currentTime, on ? 0.12 : 0.5); } catch (e) { /* closed */ } }
  dispose() { this.dead = true; this.q.length = 0; clearTimeout(this.timer); if (this.src) { try { this.src.stop(); } catch (e) { /* ended */ } } if (this.cur) this.duck(false); this.cur = null; if (this.el) this.el.classList.remove('on'); }
}
