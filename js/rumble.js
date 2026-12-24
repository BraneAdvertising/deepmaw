// RUMBLE: the gamepad's two motors. The heavy one follows the camera shake (js/fx.js: already weighed by size and distance: steps, blows, falling houses, blasts), the light one
// the short pulses that a phone gets as vibration (window.dmHaptic: bites, swallowing, growing) and the heat ray while it burns. Owned by js/pad.js; silent without a pad, in menus and when paused.
// Off: localStorage dm_rumble = "0" (Settings in the desktop app, js/platform.js), or game.pad.rumble.on = false.
const EVERY = 0.09, LONG = 0.16;   /* s: a new order every 90 ms, each a little longer, so the motors never fall silent between two */
export class Rumble {
  constructor(game, pad) {
    this.g = game; this.pad = pad; this.cd = 0; this.light = 0; this.lightT = 0; this.was = false; this.opt = { startDelay: 0, duration: LONG * 1000, strongMagnitude: 0, weakMagnitude: 0 };
    this.on = true; try { this.on = localStorage.getItem('dm_rumble') !== '0'; } catch (e) { /* storage blocked */ }
    if (typeof window !== 'undefined') { const old = window.dmHaptic; window.dmHaptic = (p) => { this.pulse(p); return old ? old(p) : false; }; if (old) Object.defineProperty(window.dmHaptic, 'enabled', { get: () => old.enabled, set: (v) => { old.enabled = v; } }); }
  }
  set(on) { this.on = !!on; try { localStorage.setItem('dm_rumble', on ? '1' : '0'); } catch (e) { /* storage blocked */ } if (on) { this.pulse(60); this.cd = 0; this.send(0.5, 0.6); } else this.stop(); }
  /** ms or a pattern of them, as for navigator.vibrate */
  pulse(p) { if (!this.pad.on) return; let ms = 0; if (Array.isArray(p)) for (let i = 0; i < p.length; i += 2) ms += +p[i] || 0; else ms = +p || 0; if (!(ms > 0)) return; this.light = Math.max(this.light, Math.min(1, 0.25 + ms / 70)); this.lightT = Math.max(this.lightT, Math.min(0.35, 0.05 + ms / 250)); }
  send(strong, weak) { const p = this.pad.get(), a = p && p.vibrationActuator; if (!a || typeof a.playEffect !== 'function') return; const o = this.opt; o.strongMagnitude = Math.min(1, strong); o.weakMagnitude = Math.min(1, weak); try { const r = a.playEffect('dual-rumble', o); if (r && r.catch) r.catch(() => {}); } catch (e) { this.on = false; /* this pad or browser cannot */ } }
  stop() { this.light = this.lightT = 0; if (!this.was) return; this.was = false; const p = this.pad.get(), a = p && p.vibrationActuator; try { if (a && a.reset) { const r = a.reset(); if (r && r.catch) r.catch(() => {}); } else this.send(0, 0); } catch (e) { /* gone with the pad */ } }
  /** once a frame, from Pad.poll */
  tick(dt, playing) {
    if (!this.on || !playing) { if (this.was) this.stop(); return; }
    this.cd -= dt; this.lightT -= dt; if (this.lightT <= 0) this.light = 0; if (this.cd > 0) return;
    const g = this.g, P = g.player, k = g.hud && g.hud.feel && g.hud.feel.reduced ? 0.4 : 1, s = g.fx ? g.fx.shake : 0, strong = s > 0.06 ? Math.min(1, s * 0.85) * k : 0, weak = Math.max(this.light, P && P.alive && P.breathOn ? 0.3 : 0, strong * 0.35) * k;
    if (strong < 0.04 && weak < 0.04) { this.was = false; return; } this.cd = EVERY; this.was = true; this.send(strong, weak);
  }
}
