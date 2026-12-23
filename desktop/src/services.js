'use strict';
// The place for a store's services (achievements, overlay, cloud saves). The app only knows this interface; today it always gets the empty one below.
// A Steam version adds src/services_steam.js with the same methods and returns it from open() when it can start (docs/DESKTOP.md, "A store release").
//   name                     'none' | 'steam' | ...
//   switches() -> [[name, value]]   Chromium switches it needs before the app is ready (an overlay may need some)
//   start() -> bool          connect to the store's client; false = carry on without it
//   achieve(id)              unlock an achievement; called again for old progress at every start, so it must accept repeats.  ids: chapter_<story chapter id>
//   onOverlay(fn)            fn(true / false) when the store's overlay opens / closes: the game pauses
//   stop()
// Cloud saves need no call: the save is one small file in <data folder>/saves, made for a store that synchronises a folder by itself.
class NoServices {
  constructor(log) { this.name = 'none'; this.log = log; this.seen = new Set(); }
  switches() { return []; }
  start() { return false; }
  achieve(id) { if (!this.seen.has(id)) { this.seen.add(id); this.log('achievement ' + id + ' (no store service)'); } }
  onOverlay() {}
  stop() {}
}
const open = (log) => new NoServices(log);
module.exports = { open, NoServices };
