// LOOPS: every looping sound the game starts is registered here (mixed into GameAudio, like sndbank.js), so that no loop can play on after its game.
// Why: the looped recordings (FERROX's machine hum, the swim wash, the air-raid siren, the crowd, the survivor's heartbeat...) were started once and then only
// had their level set by the frame loop. When the frame loop stopped calling (Quit to the title screen, the end screen, a new game with another hero) the level
// stayed where it was, and the next session's sfxReset turned the effects bus back up: FERROX's hum played on the title screen and into every later game.
// Two guarantees now:
//   lease  a loop registered with lease > 0 stops itself when its driver has not touched it (touchLoop) for that many seconds; the driver makes a new one when it wants it again
//   reset  stopLoops() stops every registered loop now: sfxReset (a game begins, a session is rebuilt) and main.js toMenu (back to the title screen).
//          Loops of kind 'music' (the recorded score, the title music) have their own on / off and are left alone unless stopLoops(true).
export const LOOPS = {
  /** register a looping source (or several that make one sound) and the gain that sets its level. o: { lease (s), kind: 'sfx' | 'music', onStop (the owner forgets its handle), nodes (to disconnect) } */
  regLoop(key, srcs, gain, o = {}) {
    const R = this.liveL || (this.liveL = new Map()), old = R.get(key); if (old) this.endLoop(key, 0.05);
    const e = { srcs: (Array.isArray(srcs) ? srcs : [srcs]).filter(Boolean), g: gain || null, lease: o.lease || 0, kind: o.kind || 'sfx', onStop: o.onStop || null, nodes: o.nodes || null, seen: this.loopNow() };
    R.set(key, e); const s0 = e.srcs[0]; if (s0 && s0.addEventListener) s0.addEventListener('ended', () => { if (R.get(key) !== e) return; if (e.srcs[0] !== s0) { e.srcs = e.srcs.filter((s) => s !== s0); return; } /* the score: the next round has taken over (js/score.js) */ R.delete(key); });   /* stopped by its owner: gone from the register */
    if (e.lease && !this.loopDog && typeof setInterval === 'function') this.loopDog = setInterval(() => this.loopWatch(), 250);
    return e;
  },
  loopNow() { return typeof performance !== 'undefined' ? performance.now() / 1000 : Date.now() / 1000; },
  /** the loop's driver still wants it (called with every level update) */
  touchLoop(key) { const e = this.liveL && this.liveL.get(key); if (e) e.seen = this.loopNow(); },
  /** stop one registered loop: a short fade, then the sources stop and the nodes are let go */
  endLoop(key, tc = 0.12) {
    const R = this.liveL, e = R && R.get(key); if (!e) return; R.delete(key);
    try { if (e.onStop) e.onStop(); } catch (err) { /* the owner is gone */ }
    const c = this.ctx; if (!c) return; const t = c.currentTime;
    if (e.g) { try { e.g.gain.cancelScheduledValues(t); e.g.gain.setValueAtTime(e.g.gain.value, t); e.g.gain.setTargetAtTime(0, t, tc); } catch (err) { /* closed */ } }
    for (const s of e.srcs) { try { s.stop(t + 6 * tc + 0.02); } catch (err) { /* never started, or over */ } }
    if (e.nodes || e.g) setTimeout(() => { for (const n of e.nodes || [e.g]) { try { n.disconnect(); } catch (err) { /* gone */ } } }, (6 * tc + 0.3) * 1000);
  },
  /** every 250 ms: a leased loop nobody has touched for its lease stops (the frame loop that drove it is not running: title screen, end screen, pause, a hidden tab) */
  loopWatch() {
    const R = this.liveL; if (!R || !R.size) return; const now = this.loopNow();
    for (const [k, e] of [...R]) if (e.lease && now - e.seen > e.lease) this.endLoop(k, 0.25);
  },
  /** stop every registered loop now (the score and the title music too when `all`) */
  stopLoops(all = false) { const R = this.liveL; if (!R) return 0; let n = 0; for (const [k, e] of [...R]) if (all || e.kind !== 'music') { this.endLoop(k, 0.08); n++; } return n; },
  /** for tests and bug reports: the loops alive now */
  loopKeys() { return this.liveL ? [...this.liveL.keys()] : []; },
};
