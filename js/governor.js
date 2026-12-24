// Runtime quality governor. Pure logic: no DOM, no timers, no storage (the host passes time in and persists the level itself).
//
//   const gov = new Governor({ levels, ks, vsyncMs, start, floor, onChange });
//   gov.frame(nowMs, intervalMs, cpuMs)   once per RENDERED frame (rAF-to-rAF interval of rendered frames, JS ms spent in the frame)
//   gov.reset(skip)                       after load / resize / visibility return / pause resume / context restore
//   gov.setVsync(ms, ks, floor)           after the display refresh interval has been measured (see DisplayProbe)
//
// Level 0 is the best quality, level levels-1 the cheapest. ks[level] = number of display refreshes per rendered frame at that level
// (1 = every vsync, 2 = half rate ...). The budget of a level is ks[level] * vsyncMs, so a 30 Hz display (iOS Low Power Mode) has a 33 ms
// budget at EVERY level and is not treated as a failure, and the "30 fps" level of a 60 Hz display has a 33 ms budget.
//
// Rules (see mobile/MOBILE_REPORT.md 6.3):
//  1. React to a high quantile (p90 of 90 frames), never to an EMA: a single 300 ms hitch must not move quality.
//  2. Degrade fast (0.75 s of "bad"), upgrade slowly (10 s of clean headroom), at least 2.5 s between any two changes.
//  3. An upgrade is an experiment (GPU cost is invisible while vsync-locked). A degrade within `memory` seconds of an upgrade INTO the current level
//     bans that level for banBase s, doubling up to banMax and decaying after 5 quiet minutes: stops 10-second flapping on a marginal device.
//     holdAgain: the clean seconds asked before going back to a level that has failed once (default: holdUp). A passing heavy moment is still made up for quickly.
//  3b. cuts > 0: a second scale for the script. When the script alone misses the budget (p90 cpu > cutAt x budget), fewer pixels gain nothing: `cut` goes up instead (onCut), one step at a time, and the level
//     stays. At the last cut the level only moves if the frame is far longer than its script (the card is slow too). A cut is taken back after cutHold s of script under cutBack x budget; one that had to be made again
//     within a minute waits twice as long each time.
//  4. Ignore frames that are not caused by render load: the first `skip` frames after reset, 12 frames after every change, any interval > 250 ms.
export class Governor {
  constructor(o) {
    this.n = o.levels; this.ks = (o.ks || new Array(this.n).fill(1)).slice(); this.vsync = o.vsyncMs || 1000 / 60;
    this.onChange = o.onChange || (() => {}); this.level = Math.max(0, Math.min(this.n - 1, o.start || 0)); this.floor = o.floor ?? this.n - 1;
    this.enabled = o.enabled !== false;
    this.win = []; this.W = o.window || 90;
    this.downQ = o.downQuantile || 0.9; this.downK = o.downFactor || 1.25;   // degrade if p90(interval) > 1.25 x budget (>= ~10 % missed vsyncs) ...
    this.cpuK = o.cpuFactor || 0.92;                                        // ... or p90(cpu) > 0.92 x budget
    this.upK = o.upFactor || 1.10; this.upCpuK = o.upCpuFactor || 0.55;     // upgrade candidate: p90(interval) <= 1.10 x budget AND p90(cpu) <= 0.55 x the budget of the level above
    this.holdDown = o.holdDown ?? 0.75; this.holdUp = o.holdUp ?? 10; this.holdAgain = o.holdAgain ?? this.holdUp; this.minGap = o.minGap ?? 2.5;   // seconds
    this.banBase = o.banBase ?? 30; this.banMax = o.banMax ?? 240; this.memory = o.memory ?? 60;
    this.ban = new Array(this.n).fill(0); this.banDur = new Array(this.n).fill(this.banBase); this.banAt = []; this.arrivedUp = [];
    this.t0 = null; this.lastChange = -1e9; this.badSince = null; this.goodSince = null; this.skip = o.skip ?? 60; this.changes = []; this.upAttempts = 0; this.last = null;
    this.cuts = o.cuts || 0; this.cut = 0; this.onCut = o.onCut || (() => {}); this.cutAt = o.cutAt || 0.92; this.cutBack = o.cutBack || 0.6; this.cutHold = this.cutHold0 = o.cutHold || 12; this.lightSince = null; this.cutOffAt = -1e9;
  }
  budget(level = this.level) { return Math.max(this.cap || 0, this.vsync * (this.ks[level] || 1)); }   /* cap: the player's own frame limit in ms a frame; a picture held at 30 is not a slow machine */
  setVsync(ms, ks, floor) { if (ms > 0) this.vsync = ms; if (ks) this.ks = ks.slice(); if (floor !== undefined) this.floor = floor; if (this.level > this.floor) this.level = this.floor; this.reset(); }
  reset(skip = 60) { this.win.length = 0; this.skip = skip; this.badSince = this.goodSince = null; }
  q(a, p) { const s = a.slice().sort((x, y) => x - y); return s[Math.min(s.length - 1, Math.floor(p * s.length))]; }
  frame(nowMs, interval, cpu) {
    if (!this.enabled) return;
    const t = nowMs / 1000; if (this.t0 === null) this.t0 = t;
    if (this.skip > 0) { this.skip--; return; }
    /* a single frame over 250 ms is a tab switch, a GC or a debugger and is ignored; eight of them in a row is a game that runs under 4 fps, and no window of normal frames will ever form to say so */
    if (interval > 250 && interval < 5000) { this.stall = (this.stall || 0) + 1; if (this.stall >= 8 && this.level < this.floor && t - this.lastChange >= this.minGap) { this.stall = 0; return this.set(Math.min(this.floor, this.level + 2), +1, 'stalled: ' + interval.toFixed(0) + ' ms frames', t); } return; }
    this.stall = 0;
    if (!(interval > 0) || interval > 250) return;                          // tab switch / GC / debugger, not a quality problem
    this.win.push([interval, cpu]); if (this.win.length > this.W) this.win.shift();
    if (this.win.length < this.W * 0.66) return;
    const iv = this.q(this.win.map((w) => w[0]), this.downQ), cp = this.q(this.win.map((w) => w[1]), this.downQ);
    const T = this.budget(this.level), Tu = this.budget(Math.max(0, this.level - 1));  // an upgrade is judged against the budget of the level we would move to
    this.last = { iv, cp, T };
    const bad = iv > T * this.downK || cp > T * this.cpuK, good = iv <= T * this.upK && cp <= Tu * this.upCpuK;
    this.badSince = bad ? (this.badSince ?? t) : null; this.goodSince = good ? (this.goodSince ?? t) : null;
    const script = this.cuts > 0 && cp > T * this.cutAt, light = this.cut > 0 && cp <= T * this.cutBack; this.lightSince = light ? (this.lightSince ?? t) : null;
    if (t - this.lastChange < this.minGap) return;
    if (bad && script && t - this.badSince >= this.holdDown) {
      if (this.cut < this.cuts) { if (t - this.cutOffAt < 60) this.cutHold = Math.min(300, this.cutHold * 2); return this.setCut(this.cut + 1, 'script ' + cp.toFixed(1) + ' ms of ' + iv.toFixed(1), t); }
      if (iv < Math.max(cp * 1.3, Math.ceil(cp / this.vsync) * this.vsync * 1.15)) return;   /* the script is the limit and nothing is left to cut: fewer pixels would only look worse */
    }
    if (light && t - this.lightSince >= this.cutHold) { this.cutOffAt = t; return this.setCut(this.cut - 1, 'script light', t); }
    // degrade (fast). A degrade that follows an upgrade INTO the current level within `memory` s means the upgrade was a failed experiment: ban that level.
    if (bad && this.badSince !== null && t - this.badSince >= this.holdDown && this.level < this.floor) {
      const L = this.level, up = this.arrivedUp[L], failed = up !== undefined && t - up < this.memory;
      if (failed) { const quiet = Math.floor((t - (this.banAt[L] ?? -1e9)) / 300); const dur = Math.max(this.banBase, this.banDur[L] / 2 ** quiet); this.ban[L] = t + dur; this.banDur[L] = Math.min(this.banMax, dur * 2); this.banAt[L] = t; }
      const steps = iv > T * 2.9 && this.level + 2 <= this.floor ? 2 : 1;   // p90 >= ~50 ms at a 16.7 ms budget: skip a level
      return this.set(Math.min(this.floor, this.level + steps), +1, 'p90 ' + iv.toFixed(1) + ' ms / cpu ' + cp.toFixed(1) + ' ms vs ' + T.toFixed(1) + (failed ? ' (failed upgrade, banned ' + L + ')' : ''), t);
    }
    // upgrade (slow): needs `holdUp` s of clean headroom and the target level must not be banned
    if (good && this.goodSince !== null && t - this.goodSince >= (this.banAt[this.level - 1] === undefined ? this.holdUp : this.holdAgain) && this.level > 0 && t >= this.ban[this.level - 1]) { this.upAttempts++; this.arrivedUp[this.level - 1] = t; return this.set(this.level - 1, -1, 'headroom', t); }
  }
  // user / test override (does not touch ban state); `silent` skips the callback
  force(level, silent) { level = Math.max(0, Math.min(this.n - 1, level)); if (level === this.level) return; this.level = level; this.win.length = 0; this.badSince = this.goodSince = null; this.skip = 12; if (!silent) this.onChange(level, 0, 'forced'); }
  setCut(c, why, t) { this.cut = c; this.lastChange = t; this.changes.push({ t: +(t - this.t0).toFixed(1), level: this.level, cut: c, why }); this.win.length = 0; this.badSince = this.goodSince = this.lightSince = null; this.skip = 12; this.onCut(c, why); }
  set(lv, dir, why, t) { this.level = lv; this.lastChange = t; this.changes.push({ t: +(t - this.t0).toFixed(1), level: lv, why }); this.win.length = 0; this.badSince = this.goodSince = null; this.skip = 12; this.onChange(lv, dir, why); }
}

// Measures the display refresh interval from the first rAF deltas. The caller feeds RAW rAF deltas (not the deltas of rendered frames) while the
// main thread is idle or only doing small build slices, so the cadence reflects the display (30 Hz in iOS Low Power Mode, 60/90/120/144 Hz otherwise).
// Uses the 25th percentile: load can only make a delta longer than a vsync, never shorter.
export class DisplayProbe {
  constructor(need = 48) { this.need = need; this.a = []; this.done = false; this.ms = 1000 / 60; }
  sample(deltaMs) {
    if (this.done || !(deltaMs > 2) || deltaMs > 120) return false;          // > 120 ms: the tab was busy or hidden, not a cadence
    this.a.push(deltaMs); if (this.a.length < this.need) return false;
    const s = this.a.slice().sort((x, y) => x - y); this.ms = s[Math.floor(s.length * 0.25)]; this.done = true; return true;
  }
}

// frame-rate caps: how many display refreshes to wait between rendered frames so the game runs at <= maxFps (45..75 fps window for the 60 fps cap)
export function capK(displayHz, maxFps) { return Math.max(1, Math.ceil(displayHz / maxFps - 0.02)); }
