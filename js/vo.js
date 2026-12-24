// STORY:voice  Recorded voice lines for story mode: Japanese audio, English subtitles.
//
//   snd/vo/lines.json   voice -> [{ id, ja, text, caption, ch, where, note, f, off, dur }]   (tools/voice_lines.py + tools/align_vo.py)
//   snd/vo/<f>.mp3      one file per chapter key (p = prologue, c1..c13 = chapters, x1..x4 = cut-scenes); a line is `dur` seconds at `off`
//
//   A chapter gets one Vo (Story.begin). It loads the chapter's file(s) and then speaks:
//     opening   the narrator's opening lines, once the chapter card is over
//     goal      the narrator's line for a goal, when that goal is met (Story.toast)
//     closing / failure   when the chapter ends (Story.outro)
//     match     a radio line the game shows whose words are a recorded line (Police.say)
//     cue       a cut-scene caption or card whose words are a recorded line: said the moment it is shown, cutting off whatever was being said
//     scene     a cut-scene with recorded lines (x1 Hangar 9, x2 the retreat, x3 the meltdown, x4 leaving Earth) and every chapter's closing scene
//               show those lines as their captions (Vo.caps / Vo.closeCaps / Vo.seq), so what is read is what is heard
//     event     lines bound to something that happens (an officer eaten, spotted, lost ...): Vo.event(name)
//     ambient   everything else of the chapter (radio, PA, news, beach voices), in script order, one every AMBIENT seconds of play
//   One line at a time; a line never cuts another off. With no recording for a line nothing is said and nothing is shown.
//   Lines play through the game's master volume (so mute and the volume slider apply) and push the music down a little.
//   A line ends when its sound ends (the audio clock), not after a timer: the subtitle cannot run ahead of or behind the voice.
//   Each voice is heard through what carries it (voiceFx): police and army radio, a public-address horn, a broadcast, a beach
//   transistor, the old newsreel's optical track. The narrator and FERROX (recorded as a machine) are left as they are.

const AMBIENT = 17, FIRST = 9;          // seconds of play between ambient lines / before the first one
const SCENES = { 'fort-reveal': 'x1', 'fort-retreat': 'x2', 'fission-outro': 'x3', 'late-stepoff': 'x4' };   // cut-scene id -> its lines
const WITH = { c6: ['x1', 'x2'], c8: ['x3'], c11: ['x4'], c1: ['p'] };                                // extra files a chapter needs
// script notes that are wired to an event; every other noted line simply takes its turn in the ambient order
const EVENTS = [[/^a witness phones in$/, 'eat:Civilian'] /* it opened chapter 3, before anybody had been eaten */, [/^an officer eaten$/, 'eat:Police Officer'], [/^after the dog is eaten$/, 'eat:Dog'], [/^a patient eaten/, 'eat:Patient'], [/^a jeep eaten/, 'eat:Jeep'],
  [/^spotted( after growth)?$/, 'spotted'], [/^heat reaches zero$/, 'lost'], [/^(\d+) eaten$/, 'count'], [/^(chapter start|fight start|on entering)$/, 'start'], [/^straight after the line above$/, 'chain'],
  [/^first solid hit$/, 'ferrox:hit'], [/^phase change$/, 'ferrox:phase2'], [/^final phase$/, 'ferrox:phase3'], [/^downed$/, 'ferrox:down'], [/^you charge the breath$/, 'ferrox:charge'], [/^it gets back up$/, 'ferrox:up']];   /* the FERROX fight: StoryFission */
const CUT_AFTER = { x3: 2 };   /* in a cut-scene the other voices come in after this many narrator lines (x3: FERROX's last words follow "A long one.") */
/* chapters whose goals are worded too differently from their recorded lines to match by shared words: goal index -> its line (null: none) */
const PIN = { c6: [/^Radar/, /^Fuel/, /^Barracks/, /^Hangars/, /^46 meters/, null], c7: [/^Ambushes/, null, /^70 meters/], c8: [/staggered/, /destroyed/], c9: [/^276/, null], c10: [/^Islands eaten/, /^Seas crossed/, null], c11: [/^One rival dead/, null, null] };
/* goal lines that belong to a moment instead of a goal */
const MOMENT = [[/^FERROX lost you/, 'hunterlost'], [/is down\. Charge|^Rival down/, 'rivaldown'], [/^Bigger than both/, 'bigger'], [/^Big enough\. Pick/, 'held']];
/* scenes whose captions are the recorded lines: nothing else is said while one runs */
const HELD = new Set(['fort-reveal', 'fort-retreat', 'deep-reveal', 'fission-outro', 'late-stepoff', 'story-done', 'story-prologue']);
/** what a line is heard through ('' = as recorded) */
function fxKind(r) {
  const v = r.voice, w = r.where || '';
  if (v === 'narrator') return r.ch === 'p' ? 'reel' : '';
  if (v === 'dispatch' || v === 'officer_a' || v === 'officer_b') return 'radio';
  if (v === 'military') return w === 'base pa' ? 'pa' : 'radio';
  if (v === 'hospital') return w === 'pa' ? 'pa' : 'near';
  if (v === 'news') return 'air';
  if (v === 'beach') return w === 'beach radio' ? 'tinny' : w === 'lifeguard' ? 'pa' : 'near';
  return '';
}
/* the recordings come at very different levels (the news reader 12 dB under FERROX; whole voices apart inside one file): every line is brought to one speech level */
const LEVEL = 0.119;   /* -18.5 dB RMS over the frames that hold speech */
/** the gain that brings a line to LEVEL, never past full scale (measured once per line from its samples) */
export function lineGain(buf, r) {
  if (r._g) return r._g; let g = 1.25;
  try {
    const d = buf.getChannelData(0), sr = buf.sampleRate, a = Math.max(0, Math.floor(r.off * sr)), z = Math.min(d.length, Math.floor((r.off + r.dur) * sr)), F = Math.floor(0.05 * sr); let e = 0, n = 0, pk = 0;
    for (let i = a; i + F <= z; i += F) { let q = 0; for (let j = i; j < i + F; j++) { const x = d[j]; q += x * x; if (x > pk) pk = x; else if (-x > pk) pk = -x; } if (q / F > 3.2e-5) { e += q; n += F; } }   /* frames above -45 dB are speech */
    if (n) g = Math.min(3.4, Math.max(0.4, LEVEL / Math.sqrt(e / n))); if (pk * g > 0.97) g = 0.97 / pk;
  } catch (e) { /* keep the default */ }
  return (r._g = g);
}
/* make-up gain per chain, measured (a level-matched line rendered through each chain): a band-limited voice carries further at the same level, so the radios sit 1-3 dB under the narrator */
const FX_GAIN = { radio: 0.22, pa: 0.385, air: 0.85, tinny: 0.44, reel: 0.645, near: 0.93 };
/**
 * the effect chain of a kind of voice: returns the node to connect a line's source to. `out` is where it ends (the game's master), `verb` an optional reverb input.
 *   radio  two-way radio: 480-2800 Hz, a presence peak, driven into soft clipping
 *   pa     public-address horn / megaphone: 320-3600 Hz, a little drive, a slap echo off the buildings
 *   air    a broadcast heard off a set: 160-5200 Hz
 *   tinny  a transistor radio on the sand: 520-2600 Hz
 *   reel   a 1950s newsreel's optical sound: 230-4300 Hz with a nasal peak and a touch of drive
 *   near   somebody shouting nearby: the full voice with some of the street's echo
 */
export function voiceFx(ctx, kind, out, verb) {
  const inp = ctx.createGain(), mk = ctx.createGain(); mk.gain.value = FX_GAIN[kind] || 1; mk.connect(out);
  const bq = (type, f, q, db) => { const b = ctx.createBiquadFilter(); b.type = type; b.frequency.value = f; if (q !== undefined) b.Q.value = q; if (db !== undefined) b.gain.value = db; return b; };
  const drive = (k) => { const n = 1024, c = new Float32Array(n), d = Math.tanh(k); for (let i = 0; i < n; i++) c[i] = Math.tanh(k * (i / (n - 1) * 2 - 1)) / d; const w = ctx.createWaveShaper(); w.curve = c; w.oversample = '2x'; return w; };
  const link = (...n) => { for (let i = 0; i < n.length - 1; i++) n[i].connect(n[i + 1]); return n[n.length - 1]; };
  if (kind === 'radio') link(inp, bq('highpass', 480, 0.8), bq('highpass', 480, 0.7), bq('peaking', 1750, 1, 7), drive(4.5), bq('lowpass', 2800, 0.9), bq('lowpass', 2800, 0.7), mk);
  else if (kind === 'pa') {
    const dry = link(inp, bq('highpass', 320, 0.8), bq('highpass', 320, 0.7), bq('peaking', 1200, 0.9, 5), drive(2.4), bq('lowpass', 3600, 0.8), bq('lowpass', 3600, 0.7)); dry.connect(mk);
    const dl = ctx.createDelay(0.5), fb = ctx.createGain(), wet = ctx.createGain(), lp = bq('lowpass', 1900, 0.7); dl.delayTime.value = 0.17; fb.gain.value = 0.3; wet.gain.value = 0.34;
    link(dry, dl, lp, wet, mk); lp.connect(fb); fb.connect(dl);
    if (verb) { const sv = ctx.createGain(); sv.gain.value = 0.2; dry.connect(sv); sv.connect(verb); }
  } else if (kind === 'air') link(inp, bq('highpass', 160, 0.7), bq('peaking', 2600, 0.8, 2.5), bq('lowpass', 5200, 0.8), bq('lowpass', 5200, 0.7), mk);
  else if (kind === 'tinny') link(inp, bq('highpass', 520, 0.9), bq('highpass', 520, 0.7), bq('peaking', 1500, 1.2, 5), drive(2), bq('lowpass', 2600, 0.9), bq('lowpass', 2600, 0.7), mk);
  else if (kind === 'reel') link(inp, bq('highpass', 230, 0.8), bq('highpass', 230, 0.7), bq('peaking', 2300, 1.1, 4.5), drive(1.7), bq('lowpass', 4300, 0.8), bq('lowpass', 4300, 0.7), mk);
  else if (kind === 'near') { link(inp, bq('lowpass', 7000, 0.7), mk); if (verb) { const sv = ctx.createGain(); sv.gain.value = 0.3; inp.connect(sv); sv.connect(verb); } }
  else inp.connect(mk);
  return inp;
}
const TAGS = { 'police.js': '', pa: 'P.A.', 'nature note': 'NATURE NOTE', ticker: 'NEWS' };
const VOICE_TAG = { dispatch: 'DISPATCH', officer_a: 'UNIT 12', officer_b: 'UNIT 7', hospital: 'ST. MERCY', military: 'COMMAND', ferrox: 'FERROX', news: 'NEWS', beach: '' };
const STOP = new Set(['the', 'and', 'eat', 'eaten', 'grow', 'out', 'now', 'you', 'for', 'are', 'not', 'big', 'enough', 'from', 'below', 'bonus', 'all', 'its']);
const norm = (t) => String(t || '').toLowerCase().replace(/^[a-z0-9 .'-]{2,24}:\s+/, '').replace(/[^a-z0-9]+/g, ' ').trim();

let LINES = null, LV = null;             // promise of lines.json (shared by every chapter)
const BUFS = {};                         // file key -> promise of an AudioBuffer (or null)
function lines() { return LINES || (LINES = fetch(new URL('../snd/vo/lines.json', import.meta.url)).then((r) => (r.ok ? r.json() : {})).catch(() => ({})).then((L) => (LV = L))); }
function buffer(ctx, key) {
  if (!ctx || typeof fetch !== 'function') return Promise.resolve(null);
  return BUFS[key] || (BUFS[key] = fetch(new URL('../snd/vo/' + key + '.mp3', import.meta.url)).then((r) => (r.ok ? r.arrayBuffer() : null)).then((b) => (b ? ctx.decodeAudioData(b) : null)).catch(() => null));
}
/** fetch and decode a chapter's voice files ahead of time (Game.resetSession: the world takes seconds to build, the newsreel then starts in step with its lines) */
export function preload(ctx, key) { const keys = [key, ...(WITH[key] || [])]; return lines().then((L) => { const has = new Set(); for (const v of Object.keys(L)) for (const r of L[v]) if (r.f) has.add(r.f); return Promise.all(keys.filter((k) => has.has(k)).map((k) => buffer(ctx, k))); }).catch(() => null); }
/* the same subtitle look as the cut-scene captions (cine.js): one size that scales with the screen, a soft dark box, the speaker in amber small caps; in a cut-scene it takes the subtitle slot above the lower bar (cine.js sets --cine-b / --cine-cap) */
const CSS = `#vo-sub{position:fixed;left:50%;bottom:23%;transform:translate(-50%,4px);z-index:41;width:max-content;max-width:min(32em,90vw);padding:.18em .6em .22em;border-radius:.3em;background:rgba(5,7,11,.66);color:#fff;font:600 calc(clamp(14px,min(calc(7px + 1vw),4.2vh),23px)*var(--subk,1)*var(--uz,1))/1.38 var(--ui,system-ui,sans-serif);text-align:center;letter-spacing:.005em;text-shadow:0 1px 2px rgba(0,0,0,.9);text-wrap:balance;pointer-events:none;opacity:0;transition:opacity .2s,transform .2s}
#vo-sub.on{opacity:1;transform:translate(-50%,0)}#vo-sub b{display:inline-block;margin-right:.5em;color:#ffd36b;font-weight:800;font-size:.72em;letter-spacing:.14em;vertical-align:.1em}
@media (max-width:760px),(max-height:500px){#vo-sub{bottom:20%}}`;

export class Vo {
  constructor(g, key, goalTexts) {
    this.g = g; this.key = key; this.goalTexts = goalTexts || []; this.wait = []; this.q = []; this.cur = null; this.timer = 0; this.dead = false; this.rows = []; this.byText = new Map(); this.byId = {}; this.pool = []; this.ev = {}; this.said = new Set();
    this.t = 0; this.next = FIRST; this.opened = false; this.eaten = 0; this.sceneId = null; this.ready = false; this.node = null; this.fx = {}; this.hold = null;
    if (typeof document !== 'undefined') {
      if (!document.getElementById('vo-css')) { const st = document.createElement('style'); st.id = 'vo-css'; st.textContent = CSS; document.head.appendChild(st); }
      this.el = document.getElementById('vo-sub'); if (!this.el) { this.el = document.createElement('div'); this.el.id = 'vo-sub'; document.body.appendChild(this.el); }
    }
    const keys = [key, ...(WITH[key] || [])];
    /* loaded: resolves once the lines are sorted and the chapter's files are decoded (the prologue waits for it, briefly) */
    if (LV) { this.index(LV, keys); this.ready = true; }   /* loaded while the world was built: the chapter's first scene can be cut to its lines */
    this.loaded = lines().then((L) => { if (this.dead) return null; if (!this.ready) this.index(L, keys); this.ready = true; const ctx = g.audio && g.audio.ctx, ps = []; for (const k of keys) if (this.rows.some((r) => r.f === k)) ps.push(buffer(ctx, k));   /* a chapter with no recorded lines has no file */
      const now = Date.now(); for (const w of this.wait) if (now - w.t < 1500) { if (w.cue) this.cue(w.text); else this.match(w.text); } this.wait.length = 0; if (this.sceneId) { const id = this.sceneId; this.sceneId = null; this.onScene(id); } return Promise.all(ps); }).catch(() => null);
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
  /** a radio line the game is showing (Police.say): speak it if it was recorded. True when it was. Said at once it needs no subtitle; said later, after another line, it gets one. */
  match(text) { if (this.dead) return false; if (!this.ready) { this.wait.push({ text, t: Date.now() }); return false; } const r = this.byText.get(norm(text)); if (!r || this.said.has(r.id)) return false; this.say(r, { quiet: !this.cur && !this.q.length }); return true; }
  /** a cut-scene caption or card on screen now (Cine.caption / Cine.card): if its words were recorded they are said now, in place of whatever was being said. Returns the line's length in seconds (0: not recorded). */
  cue(text) {
    if (this.dead) return 0; if (!this.ready) { this.wait.push({ text, t: Date.now(), cue: true }); return 0; }
    const r = this.byText.get(norm(text)); if (!r) return 0; this.said.add(r.id);
    this.stop(0.06); this.q = this.q.filter((it) => !it.cue); this.q.unshift({ r, quiet: true, cue: true }); this.pump(); return r.dur || 0;
  }
  /** seconds a shown line takes to say (0: not recorded) */
  durOf(text) { const r = this.ready && this.byText.get(norm(text)); return r && r.dur ? r.dur : 0; }
  /** seconds until whatever is being said now is over */
  busy() { const n = this.node; if (!this.cur || !n) return 0; return Math.max(0, n.end - n.ctx.currentTime); }
  /** the captions of a cut-scene's recorded lines, in script order (null: none, or not loaded: the scene keeps its own captions) */
  caps(k, voice) { const l = this.ready && !this.dead && this.cut[k]; if (!l) return null; const o = l.filter((r) => r.voice === (voice || 'narrator')).map((r) => r.caption || r.text); return o.length ? o : null; }
  /** the chapter's closing lines as captions (null: none) */
  closeCaps() { if (!this.ready || this.dead) return null; const o = this.closing.filter((r) => r.where === 'closing').map((r) => r.caption || r.text); return o.length ? o : null; }
  /** a caption track for a cut-scene shot: strings are captions (each stays for as long as its line takes to say, or to read), numbers are pauses, objects are cine events ({ hold } seconds). -> { on, end } */
  seq(t0, items) {
    let t = t0; const on = [];
    for (const it of items) { if (typeof it === 'number') t += it; else if (typeof it === 'string') { const d = this.durOf(it) || Math.max(1.5, 0.8 + it.length * 0.05); on.push({ t, do: 'caption', text: it, dur: d + 0.25 }); t += d + 0.42; } else if (it) { on.push(Object.assign({}, it, { t: t + (it.dt || 0) })); t += it.hold || 0; } }   /* an event's dt places it that long after the caption that follows it starts */
    return { on, end: t };
  }
  /** say a recorded line the game does not show itself: with its subtitle */
  speak(text) { const r = this.ready && this.byText.get(norm(text)); if (r) this.say(r); return !!r; }
  /** end the line being said (a short fade, no click); what is queued stays */
  stop(fade) {
    clearTimeout(this.timer); const n = this.node; this.node = null;
    if (n) { n.src.onended = null; const f = fade || 0.04; try { const c = n.ctx.currentTime; n.g.gain.cancelScheduledValues(c); n.g.gain.setTargetAtTime(0, c, f / 3); n.src.stop(c + f + 0.02); if (n.hiss) { n.hg.gain.cancelScheduledValues(c); n.hg.gain.setTargetAtTime(0, c, f / 3); n.hiss.stop(c + f + 0.02); } } catch (e) { /* ended */ } }
    if (this.cur) { this.duck(false); this.cur = null; } if (this.el) this.el.classList.remove('on');
  }
  /** stop talking now and forget what was queued (a skipped newsreel) */
  hush() { this.q.length = 0; this.stop(); }
  event(name) { if (!this.ready || this.dead) return; const l = this.ev[name]; if (l && l.length) this.say(l.shift(), { front: true }); }
  goal(i) { if (this.ready && this.goals[i]) this.say(this.goals[i], { front: true }); }
  /** the chapter is over. A defeat gets its line; a victory's closing lines are the captions of the closing scene (`shown`), or are said here when there is no scene */
  end(kind, shown) { if (!this.ready) return; this.q.length = 0; if (kind !== 'victory') this.say(this.failure.slice(0, 1)); else if (!shown) this.say(this.closing); }
  onEat(e) { if (!this.ready) return; const n = e && e.k && e.k.name; if (n) this.event('eat:' + n); this.eaten++; this.event('count:' + this.eaten); }
  /** per frame of play (not in cut-scenes, not when the chapter is over): the opening lines, then the ambient ones */
  tick(dt) {
    if (!this.ready || this.dead) return; const g = this.g, cine = g.cine && g.cine.active;
    if (cine) return; this.t += dt; if (this.hold) { this.hold = null; this.pump(); }
    if (!this.opened) { if (this.t < 0.35) return;   /* not in the one frame between two cut-scenes (the newsreel, then the chapter card) */ this.opened = true; this.say(this.opening); this.event('start'); this.next = this.t + FIRST; return; }
    if (this.cur || this.q.length) { this.next = Math.max(this.next, this.t + AMBIENT * 0.6); return; }
    if (this.t >= this.next && this.pool.length) { this.say(this.pool.shift()); this.next = this.t + AMBIENT; }
  }
  /** a cut-scene starts (Cine.play): one that carries the recorded lines as its captions has the floor to itself; anything else waits for it to end */
  onScene(id) { if (this.dead) return; this.hold = HELD.has(id) ? id : null; }
  /** a cut-scene is over (Cine.finish): skipped, its line stops with its caption */
  sceneEnd(id, why) { if (this.dead) return; if (this.hold === id) this.hold = null; this.q = this.q.filter((it) => !it.cue); if (this.cur && (why === 'skip' || (this.cur.cue && why !== 'done'))) this.stop(0.12);   /* skipped: whoever is speaking stops, a scene line or not */ if (!this.cur && this.q.length) { clearTimeout(this.timer); this.timer = setTimeout(() => this.pump(), 400); } }
  /** the lines one voice has in a cut-scene, said now with their subtitles in place of whatever was being said (FERROX's last words, as its core goes) */
  sayCut(k, voice) { const l = this.ready && !this.dead && this.cut[k]; if (!l) return 0; const rows = l.filter((r) => r.voice === voice && !this.said.has(r.id)); if (!rows.length) return 0; this.q.length = 0; this.stop(0.08); this.say(rows); return rows.reduce((a, r) => a + r.dur + 0.3, 0); }
  /** the effect chain of a kind of voice, built once */
  chain(kind) { const A = this.g.audio, ctx = A.ctx, out = A.voBus || A.voxBus || A.master; /* MIX BUS: voice lines go under the master limiter */ if (!kind) return out; return this.fx[kind] || (this.fx[kind] = voiceFx(ctx, kind, out, A.verb || null)); }
  pump() {
    if (this.cur || this.dead || !this.q.length || (this.hold && !this.q[0].cue)) return; const it = this.q.shift(), r = it.r, g = this.g, A = g.audio, ctx = A && A.ctx; this.cur = it;
    const done = () => { if (this.cur !== it) return; clearTimeout(this.timer); this.node = null; this.cur = null; if (this.el) this.el.classList.remove('on'); this.duck(false); this.timer = setTimeout(() => this.pump(), 260); };
    const show = () => { if (!this.el || it.quiet) return; const tg = this.tag(r); this.el.innerHTML = ''; if (tg) { const b = document.createElement('b'); b.textContent = tg; this.el.appendChild(b); } this.el.appendChild(document.createTextNode(r.caption || r.text)); this.el.classList.add('on'); };
    buffer(ctx, r.f).then((buf) => {
      if (this.dead || this.cur !== it) return; show(); let wait = r.dur + 0.1;
      if (buf && ctx && A.master && ctx.state === 'running') {
        try {
          const kind = fxKind(r), s = ctx.createBufferSource(), gn = ctx.createGain(), t0 = ctx.currentTime + 0.02, len = r.dur + 0.05; s.buffer = buf; gn.gain.value = lineGain(buf, r) * (r.voice === 'ferrox' ? 1.25 : 1) /* the boss speaks up */; s.connect(gn); gn.connect(this.chain(kind));
          const node = { src: s, g: gn, ctx, end: t0 + len };
          if (kind === 'radio' && A.noiseBuf) {   /* a radio opens and closes with a burst of static and hisses a little under the voice */
            const h = ctx.createBufferSource(), bp = ctx.createBiquadFilter(), hg = ctx.createGain(); h.buffer = A.noiseBuf; h.loop = true; bp.type = 'bandpass'; bp.frequency.value = 2300; bp.Q.value = 0.7; h.connect(bp); bp.connect(hg); hg.connect(A.voxBus || A.master);
            const e = hg.gain; e.setValueAtTime(0, t0 - 0.015); e.linearRampToValueAtTime(0.11, t0 - 0.005); e.setTargetAtTime(0.012, t0 + 0.03, 0.03); e.setValueAtTime(0.012, t0 + len); e.linearRampToValueAtTime(0.1, t0 + len + 0.012); e.setTargetAtTime(0, t0 + len + 0.05, 0.02);
            h.start(Math.max(ctx.currentTime, t0 - 0.015)); h.stop(t0 + len + 0.2); node.hiss = h; node.hg = hg;
          }
          s.onended = done;   /* the line is over when its sound is: the audio clock, which is what the ear is following */
          s.start(t0, Math.max(0, r.off), len); this.node = node; this.src = s; this.duck(true); wait = r.dur + 1.2;   /* the timer is only a backstop (a context that stalls never fires onended) */
        } catch (e) { /* no sound: the subtitle still shows */ }
      }
      this.timer = setTimeout(done, wait * 1000);
    });
  }
  duck(on) { const A = this.g.audio, c = A && A.ctx; if (!c || !A.musBus) return; try { A.musBus.gain.setTargetAtTime(on ? 0.13 : 0.26, c.currentTime, on ? 0.12 : 0.5); if (A.voDuck) A.voDuck(on); /* the recorded score and the effects step back too */ } catch (e) { /* closed */ } }
  dispose() { this.q.length = 0; this.stop(); this.dead = true; this.hold = null; }
}
