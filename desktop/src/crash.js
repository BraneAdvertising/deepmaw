'use strict';
// What the app knows about its own bad endings.
//   running.json          there while the app runs and gone after a proper end: found at a start, it means that the last run was cut off (a crash, a power cut, the task manager)
//   crashes/crash-*.txt   one readable report for each crash or hang, the newest ten: why, versions, computer, the last lines of the log, the game's own flight recorder. No names, no save, sent nowhere.
// A start that never reached the title screen counts as failed; after BAD_STARTS of them in a row the app offers a safe start (src/main.js).
const fs = require('fs'), path = require('path'), os = require('os');

const KEEP = 10, BAD_STARTS = 2, two = (n) => String(n).padStart(2, '0');
const stamp = (d = new Date()) => `${d.getFullYear()}-${two(d.getMonth() + 1)}-${two(d.getDate())}-${two(d.getHours())}${two(d.getMinutes())}${two(d.getSeconds())}`;

class CrashWatch {
  constructor(dir, log = () => {}) { this.mark = path.join(dir, 'running.json'); this.dir = path.join(dir, 'crashes'); this.log = log; this.lines = []; this.fails = 0; this.last = null; this.file = null; this.about = []; this.n = 0; this.live = false; }
  /** the end of the log, kept for a report */
  line(s) { this.lines.push(s); if (this.lines.length > 80) this.lines.shift(); }
  /** once, after the single-instance lock. Returns null after a proper end, else { stage, fails, at } of the run that was cut off */
  begin() {
    let old = null; try { old = JSON.parse(fs.readFileSync(this.mark, 'utf8')); } catch (e) { if (e.code !== 'ENOENT') old = {}; }   // an unreadable mark is a cut-off run too
    if (old && typeof old !== 'object') old = {};
    this.last = old && { stage: old.stage === 'title' ? 'title' : 'start', at: typeof old.at === 'string' ? old.at.slice(0, 30) : '', fails: old.stage === 'title' ? 0 : Math.min(99, (old.fails | 0) + 1) };
    this.fails = this.last ? this.last.fails : 0; this.live = true; this.write('start'); return this.last;
  }
  write(stage) { if (this.live) try { fs.writeFileSync(this.mark, JSON.stringify({ at: new Date().toISOString(), stage, fails: this.fails })); } catch (e) { /* a full disk must not stop the game */ } }
  get wantSafe() { return this.fails >= BAD_STARTS; }
  /** the title screen is up: this start worked */
  title() { if (this.fails || !this.up) { this.up = true; this.fails = 0; this.write('title'); } }
  /** a proper end */
  end() { this.live = false; try { fs.rmSync(this.mark, { force: true }); } catch (e) { /* the next start will speak of a crash */ } }
  /** paths would carry the player's name */
  scrub(s) { let t = String(s); for (const h of new Set([os.homedir(), os.homedir().replace(/\\/g, '/'), os.homedir().replace(/\\/g, '\\\\')])) if (h.length > 3) t = t.split(h).join('~'); return t; }
  /** writes a report and returns its path (null: could not, or too many in this run) */
  report(why, extra = '') {
    if (++this.n > 5) return null;
    try {
      fs.mkdirSync(this.dir, { recursive: true }); let f = path.join(this.dir, `crash-${stamp()}.txt`); for (let i = 2; fs.existsSync(f); i++) f = path.join(this.dir, `crash-${stamp()}-${i}.txt`);
      const mem = (n) => (n / 2 ** 30).toFixed(1) + ' GB', cpu = os.cpus()[0];
      fs.writeFileSync(f, this.scrub(['DEEPMAW crash report. It stays on this computer until you send it to someone.', '', 'What: ' + why, 'When: ' + new Date().toISOString(), ...this.about, `System: ${os.type()} ${os.release()} ${os.arch()}`, `Processor: ${cpu ? cpu.model.trim() : '?'} (${os.cpus().length})`, `Memory: ${mem(os.totalmem())}, free ${mem(os.freemem())}`, ...(extra ? ['', String(extra)] : []), '', 'Last lines of the log:', ...this.lines, ''].join('\n')));
      this.file = f; const all = fs.readdirSync(this.dir).filter((x) => /^crash-.*\.txt$/.test(x)).sort(); for (const x of all.slice(0, -KEEP)) fs.rmSync(path.join(this.dir, x), { force: true });
      return f;
    } catch (e) { this.log('crash report not written: ' + e.message); return null; }
  }
  /** the page's flight recorder (js/blackbox.js) of the run that crashed, handed over by the page after the restart */
  record(text) { if (!this.file || this.gotRecord) return false; this.gotRecord = true; try { fs.appendFileSync(this.file, '\nFlight recorder of the game:\n' + this.scrub(String(text).slice(0, 200000)) + '\n'); return true; } catch (e) { return false; } }
}
module.exports = { CrashWatch, stamp, BAD_STARTS };
