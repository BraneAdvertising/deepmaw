'use strict';
// The save file of the desktop app: one JSON file in the player's data folder, written safely and read with a fallback.
//   save.json      the save          { app, format, rev, savedAt, sum, data: { dm_story: "...", ... } }  (the values are the strings the game keeps in localStorage)
//   save.tmp.json  the next save while it is being written (only there after a crash in the middle of a write)
//   save.bak.json  the save before the last one
// and in a folder of its own (<data>/backups, not for a store's cloud), older saves the player can go back to in Settings:
//   save-<date>.json          the first save of each day the game was played, the newest DAYS of them
//   save-<date>-<time>.json   the save as it was just before chapters were lost (a story begun again, an import, an older save brought back), the newest LOST of them
// Write: temporary file, flushed to the disk, the old save copied to .bak, then renamed over the old one: at every moment one complete file exists.
// Read: save.json, else .tmp, else .bak; each must parse and match its checksum. A damaged save.json is kept as save.damaged.json and never overwritten in silence.
// The folder holds nothing else, so a store's automatic cloud save only has to be pointed at it (docs/DESKTOP.md).
const fs = require('fs'), path = require('path'), crypto = require('crypto');

const DAYS = 10, LOST = 10, FORMAT = 1, KEY = /^dm_[a-z0-9_]{1,48}$/, MAX_VALUE = 1 << 20, MAX_FILE = 16 << 20, WAIT_MS = 300;
const chapters = (data) => { try { const d = JSON.parse(data.dm_story || '{}').done; return Array.isArray(d) ? new Set(d).size : 0; } catch (e) { return 0; } };
const two = (n) => String(n).padStart(2, '0'), day = (d) => `${d.getFullYear()}-${two(d.getMonth() + 1)}-${two(d.getDate())}`;
const sum = (data) => crypto.createHash('sha256').update(JSON.stringify(data)).digest('hex');
const sleep = (ms) => Atomics.wait(new Int32Array(new SharedArrayBuffer(4)), 0, 0, ms);

class SaveFile {
  constructor(dir, log = () => {}, old = null) {
    this.old = old; /* folder of the older saves; null: none are kept */ this.dir = dir; this.log = log; this.data = {}; this.rev = 0; this.timer = null; this.dirty = false;
    this.main = path.join(dir, 'save.json'); this.tmp = path.join(dir, 'save.tmp.json'); this.bak = path.join(dir, 'save.bak.json'); this.bad = path.join(dir, 'save.damaged.json');
  }
  static validKey(k) { return typeof k === 'string' && KEY.test(k); }
  /** null: not there; false: there but damaged; else the parsed file */
  read(file) {
    let raw; try { if (fs.statSync(file).size > MAX_FILE) return false; raw = fs.readFileSync(file, 'utf8'); } catch (e) { return e.code === 'ENOENT' ? null : false; }
    try {
      const o = JSON.parse(raw); if (!o || o.app !== 'deepmaw' || !o.data || typeof o.data !== 'object' || Array.isArray(o.data) || o.sum !== sum(o.data)) return false;
      const data = {}; for (const [k, v] of Object.entries(o.data)) if (SaveFile.validKey(k) && typeof v === 'string') data[k] = v;
      return { data, rev: o.rev | 0, format: o.format | 0, at: String(o.savedAt || '').slice(0, 30), sum: o.sum };
    } catch (e) { return false; }
  }
  /** state: 'new' (first start), 'ok', 'recovered' (an older copy took over) or 'damaged' (nothing readable) */
  load() {
    fs.mkdirSync(this.dir, { recursive: true });
    const main = this.read(this.main); let got = main || null, state = 'ok';
    if (main === false) { try { fs.copyFileSync(this.main, this.bad); } catch (e) { this.log('save: could not keep the damaged file: ' + e.message); } }
    if (!got) { for (const f of [this.tmp, this.bak]) { const o = this.read(f); if (o) { got = o; break; } } if (!got) for (const f of this.olderFiles().reverse()) { const o = this.read(path.join(this.old, f)); if (o) { got = o; break; } } state = got ? 'recovered' : main === null ? 'new' : 'damaged'; }
    if (got && got.format > FORMAT) { try { fs.copyFileSync(this.main, path.join(this.dir, 'save.newer.json')); } catch (e) { /* the copy is a courtesy */ } }   // written by a newer version: keep it before this one writes over it
    if (got) { this.data = got.data; this.rev = got.rev; }
    if (state !== 'ok') { this.log('save: ' + state); if (got) { this.dirty = true; this.flush(); } }
    if (got && Object.keys(got.data).length) this.keepOld('save-' + day(new Date()) + '.json');
    return { state, data: { ...this.data } };
  }
  set(key, value) {
    if (!SaveFile.validKey(key)) return false;
    if (value === null) { if (!(key in this.data)) return true; delete this.data[key]; }
    else { if (typeof value !== 'string' || value.length > MAX_VALUE) return false; if (this.data[key] === value) return true; this.data[key] = value; }
    this.dirty = true; if (!this.timer) this.timer = setTimeout(() => this.flush(), WAIT_MS); return true;
  }
  // ---------------- older saves
  olderFiles() { if (!this.old) return []; try { return fs.readdirSync(this.old).filter((f) => /^save-\d{4}-\d\d-\d\d(-\d{6}(-\d+)?)?\.json$/.test(f)).sort(); } catch (e) { return []; } }
  /** copies the save file as it is on the disk; an existing copy of that name stays */
  keepOld(name) {
    if (!this.old) return; const to = path.join(this.old, name); if (fs.existsSync(to) || !this.read(this.main)) return;
    try { fs.mkdirSync(this.old, { recursive: true }); fs.copyFileSync(this.main, to + '.part'); fs.renameSync(to + '.part', to); const all = this.olderFiles(), daily = all.filter((f) => f.length === 20), lost = all.filter((f) => f.length > 20); for (const f of [...daily.slice(0, -DAYS), ...lost.slice(0, -LOST)]) fs.rmSync(path.join(this.old, f), { force: true }); } catch (e) { this.log('save: no older copy kept: ' + e.message); }
  }
  /** the save as it is now, before something throws progress away */
  keepNow() { const d = new Date(), n = `save-${day(d)}-${two(d.getHours())}${two(d.getMinutes())}${two(d.getSeconds())}`; let f = n + '.json'; for (let i = 2; this.old && fs.existsSync(path.join(this.old, f)); i++) f = `${n}-${i}.json`; this.keepOld(f); }
  /** [{ name, at, chapters }], the newest first, each content once and never the one in use */
  older() {
    const seen = new Set([sum(this.data)]), r = []; for (const f of this.olderFiles()) { const o = this.read(path.join(this.old, f)); if (o) r.push({ name: f, at: o.at, chapters: chapters(o.data), sum: o.sum }); }
    return r.sort((a, b) => (a.at < b.at ? 1 : a.at > b.at ? -1 : 0)).filter((o) => !seen.has(o.sum) && seen.add(o.sum)).map(({ sum: s, ...o }) => o);
  }
  /** the content of one of them, or null */
  olderData(name) { const f = this.olderFiles().find((x) => x === name), o = f && this.read(path.join(this.old, f)); return o ? o.data : null; }
  /** before an import: the save as it is now, under another name */
  keepCopy(name) { this.flush(); try { fs.copyFileSync(this.main, path.join(this.dir, name)); return true; } catch (e) { return e.code === 'ENOENT'; } }
  flush() {
    clearTimeout(this.timer); this.timer = null; if (!this.dirty) return true;
    const body = JSON.stringify({ app: 'deepmaw', format: FORMAT, rev: ++this.rev, savedAt: new Date().toISOString(), sum: sum(this.data), data: this.data });
    try {
      const fd = fs.openSync(this.tmp, 'w'); try { fs.writeFileSync(fd, body); fs.fsyncSync(fd); } finally { fs.closeSync(fd); }
      const was = this.read(this.main); if (was && chapters(was.data) > chapters(this.data)) this.keepNow();
      if (was) fs.copyFileSync(this.main, this.bak);   // a damaged file never replaces the good copy
      for (let i = 0; ; i++) { try { fs.renameSync(this.tmp, this.main); break; } catch (e) { if (i >= 5) throw e; sleep(30 * (i + 1)); } }   // Windows: a virus scanner can hold the file for a moment
      this.dirty = false; return true;
    } catch (e) { this.log('save: write failed: ' + e.message); if (!this.timer) this.timer = setTimeout(() => this.flush(), 5000); return false; }
  }
}
module.exports = { SaveFile };
