// THINGS THAT HAPPEN in Duel, Feast and Free Play (offline, first world; the later worlds bring their own whales and convoys). One at a time, a pause between two, never in a cut-scene.
//   prize      something worth running for lies in a street: a core that glows green with a mouthful of its size round it. Whoever eats the core grows faster for a while and gets its powers back.
//              Rivals hear of it too (js/instinct.js): it is where monsters meet. Only the glow says where it is; the pin and the map say it to the player.
//   bounty     a rival that is worn out, or far outgrown, is announced: swallow it before the time is up. It cannot hide from the map meanwhile. (Before, such a rival ran about until the clock was out.)
//   dare       a short task against the clock for points: towers, a frenzy, growth. Mostly in Feast, which has nobody to fight.
// What an event is worth goes to the run score (js/combo.js) and to the medals (js/medals.js). `off` in the settings of a match: cfg.events === 0. ?event=prize|bounty|dare starts one after five seconds.
// Everything is made of kinds that are in the world already; glows come from the pool of js/fx.js. Nothing is compiled, nothing allocated per frame.
import { clamp } from './util.js';
import { KINDS } from './kinds.js';
import { EAT_MAX, SWALLOW, pvpOpen } from './monster.js';
import { fmtDist } from './units.js';

export const EVT = { first: { solo: 22, free: 42, duel: 55 }, gap: [34, 56], prizeT: 55, bountyT: 60, grow: { solo: 1.7, free: 1.5, duel: 1.4 }, growT: 24, foeGrow: 1.25, far: [7, 17], n: 14 };
/** cores and what lies round them, by the size of the biggest that shall be able to eat it (kind, from R on) */
const CORES = [['barrel', 0.8], ['car', 3.7], ['van', 4.7], ['fueltank', 8.6]], ROUND = [['crate', 0.5, 1.1], ['barrel', 0.8, 0.9], ['cow', 1.9, 1.6], ['car', 3.6, 3.2], ['taxi', 3.6, 3.2], ['van', 4.6, 3.8], ['bus', 9.6, 8], ['truckS', 13.2, 11]];
const NAMES = ['REACTOR CORE', 'ISOTOPE SHIPMENT', 'GLOWING CARGO'];
const DARES = [
  { id: 'towers', ok: (P) => P.R > 4.5, n: (P) => (P.R > 40 ? 16 : P.R > 14 ? 7 : 3), T: 45, name: 'WRECKING ORDER', txt: (n) => `Bring down ${n} buildings`, val: (g) => g.stats.bldgs },
  { id: 'eat', ok: (P) => P.R < 12, n: (P) => (P.R < 3 ? 40 : 140), T: 35, name: 'FEEDING TIME', txt: (n) => `Eat ${n} things`, val: (g) => g.stats.items },
  { id: 'grow', ok: (P) => P.R < 45, n: () => 25, T: 45, name: 'GROWTH SPURT', txt: (n) => `Grow by ${n} %`, val: (g, D) => 100 * (g.player.R / D.R0 - 1) },
  { id: 'frenzy', ok: (P) => P.R > 1.6, n: () => 5, T: 40, name: 'FRENZY', txt: (n) => `Reach a \u00d7${n} frenzy`, val: (g) => g.combo.mult, abs: true },
];
const has = (k) => { const q = KINDS[k]; return !!(q && q.batch && q.batch.mesh); };

export class Events {
  constructor(g) {
    this.g = g; const c = g.cfg, q = typeof location !== 'undefined' ? new URLSearchParams(location.search).get('event') : null; this.on = !!c && !c.story && !g.net && !c.net && !c.attract && c.events !== 0 && (c.mode === 'solo' || c.mode === 'free' || c.mode === 'duel');
    this.T = q ? 5 : EVT.first[c.mode] || 40; this.want = q; this.cur = null; this.prize = null; this.line = ''; this.n = 0; this.last = ''; this.el = null; this.fx = 0; this.sc = 0; this.boosts = []; this.stat = { prize: 0, mine: 0, theirs: 0, bounty: 0, paid: 0, dare: 0, done: 0 }; this.v = null; this.nm = Math.floor(Math.random() * 3); this.told = new Set();
  }
  dispose() { if (this.el) this.el.remove(); this.el = null; for (const b of this.boosts) b.m.growth /= b.k; this.boosts.length = 0; this.cur = this.prize = null; this.line = ''; }
  tick(dt) {
    const g = this.g, P = g.player; for (let i = this.boosts.length - 1; i >= 0; i--) { const b = this.boosts[i]; if ((b.t -= dt) <= 0 || !b.m.alive) { b.m.growth /= b.k; this.boosts.splice(i, 1); } else if (b.m === P && this.fx <= 0 && P.chest) g.fx.glow(P.chest.x, P.chest.y, P.chest.z, 0.9 * P.R, 0.3, 0x7dff5a, 0.7); }
    if (!this.on || !P || !P.alive || g.ended || g.state !== 'play') { if (this.line) this.line = ''; this.pin(null); return; } const cine = (g.cine && g.cine.active) || (g.scale && g.scale.cin); if ((this.fx -= dt) < 0) this.fx = 0.24;
    if (g.tier > 0) { if (this.cur) this.stop(); this.line = ''; this.pin(null); return; }
    if (this.cur) { if (!cine) this.cur.left -= dt; this[this.cur.k + 'Tick'](this.cur, dt); } else if (!cine && P.intro <= 0 && (this.T -= dt) <= 0) this.begin();
    if (cine) this.pin(null);
  }
  stop() { this.cur = null; this.prize = null; this.line = ''; this.pin(null); this.T = EVT.gap[0] + Math.random() * (EVT.gap[1] - EVT.gap[0]); }
  begin() {
    const g = this.g, w = this.want, solo = g.cfg.mode === 'solo' || !g.monsters.some((m) => m !== g.player && m.alive); this.T = 6; if (!w || w === 'bounty') { const b = solo ? null : this.weak(!!w); if (b) return this.startBounty(b); }
    const order = w ? [w] : solo ? (this.last === 'dare' ? ['prize', 'dare'] : ['dare', 'prize']) : this.last === 'prize' && Math.random() < 0.35 ? ['dare', 'prize'] : ['prize', 'dare']; for (const k of order) if (k === 'prize' ? this.startPrize() : k === 'dare' ? this.startDare() : false) { this.last = k; this.want = null; return; }
  }
  say(a, b) { const g = this.g; g.hud.feel && g.hud.feel.showBanner ? g.hud.feel.showBanner(a, b, 'show', 3) : g.hud.toast(a, b, 'swallow'); if (g.hud.feel && g.hud.feel.snd) g.hud.feel.snd('chapter'); }
  // ------------------------------------------------------------------ prize
  startPrize() {
    const g = this.g, P = g.player, R = P.R, E = g.city.edges || []; let core = null; for (const c of CORES) if (R >= c[1] && has(c[0])) core = c[0]; if (!core || !E.length) return false; const s0 = R < 1.1 ? 0.7 : 1;
    let b = null, bs = 1e9; const sp = P.speed(); for (let i = 0; i < 60; i++) { const e = E[(Math.random() * E.length) | 0], x = 0.5 * (e[0].x + e[1].x), z = 0.5 * (e[0].z + e[1].z), t = Math.hypot(x - P.x, z - P.z) / sp; if (g.world.heightAt(x, z) < 0.5 || t < EVT.far[0] * 0.8) continue; let s = Math.abs(t - 0.5 * (EVT.far[0] + EVT.far[1])); for (const m of g.monsters) if (m !== P && m.alive) s += 0.35 * Math.abs(Math.hypot(x - m.x, z - m.z) / m.speed() - t * 1.15); if (s < bs) { bs = s; b = e; } } if (!b || bs > 60) return false;
    const x = 0.5 * (b[0].x + b[1].x), z = 0.5 * (b[0].z + b[1].z), dx = b[1].x - b[0].x, dz = b[1].z - b[0].z, l = Math.hypot(dx, dz) || 1, ux = dx / l, uz = dz / l, yaw = Math.atan2(ux, uz), y = g.ents.groundY(x, z), e0 = g.ents.add(core, x, y, z, { yaw: yaw + 0.5, s: s0 }); if (!e0) return false;
    const list = [], K = ROUND.filter((q) => R >= q[1] && has(q[0]) && q[0] !== core).slice(-3); for (let i = 0; i < EVT.n && K.length; i++) { const q = K[(Math.random() * K.length) | 0], d = (i % 2 ? 1 : -1) * (3 + ((i >> 1) + 1) * Math.max(1.9, 1.15 * q[2])), sd = (Math.random() - 0.5) * 7, px = x + ux * d - uz * sd, pz = z + uz * d + ux * sd; if (Math.abs(d) > 0.46 * l || g.city.solidAt && g.city.solidAt(px, y + 0.6, pz)) continue; const e = g.ents.add(q[0], px, g.ents.groundY(px, pz), pz, { yaw: yaw + (Math.random() - 0.5) * 1.4 }); if (e) list.push(e); }
    const size = e0.size, z0 = (this.prize = this.cur = { k: 'prize', id: ++this.n, x, y, z, r: 14, left: EVT.prizeT, e: e0, list, fits: (m) => size <= EAT_MAX * m.R * 0.98 && size > 0.05 * m.R }); this.stat.prize++; const nm = NAMES[this.nm++ % NAMES.length]; this.name = nm; this.say(nm, 'Eat it and grow faster'); return z0;
  }
  prizeTick(c) {
    const g = this.g, P = g.player, e = c.e; if (e.abs || !e.alive) { const m = e.abs ? e.abs.mon : null; return this.taken(m); } c.x = e.x; c.y = e.y; c.z = e.z; if (c.left <= 0) { g.hud.toast('GONE COLD', 'The core has stopped glowing', 'tier'); return this.stop(); }
    if (this.fx >= 0.24 || this.fx === 0.24) { const s = Math.max(1.4, e.size) * (0.9 + 0.35 * Math.random()); g.fx.glow(e.x, e.y + 0.45 * e.size, e.z, s, 0.34, 0x7dff5a, 1.8); if (Math.random() < 0.3) g.fx.sparks(e.x, e.y + 0.6 * e.size, e.z, 0.2 * s, 2, 0xb8ff8a); }
    this.line = `${this.name} \u00b7 ${fmtDist(Math.hypot(c.x - P.x, c.z - P.z), 1)} \u00b7 ${this.clock(c.left)}`; this.pin(c, '#7dff5a', e.size + 1.2 * P.R * 0.3);
  }
  taken(m) {
    const g = this.g, P = g.player; if (m === P) { this.stat.mine++; const k = EVT.grow[g.cfg.mode] || 1.5; this.boost(P, k, EVT.growT); P.hp = Math.min(1, P.hp + 0.35); for (const k in P.cd) if (k !== 'roar') P.cd[k] = 0; g.combo.bonus(0.08); this.say('MUTATION', `You grow ${k}\u00d7 as fast for ${EVT.growT} seconds`); g.fx.ring(P.x, P.y + 0.4, P.z, 5 * P.R, 0x7dff5a, 1); for (const o of g.monsters) if (o !== P && o.alive && o.brain && o.brain.inst && o.brain.inst.plan && o.brain.inst.plan.k === 'prize') o.brain.inst.bear(P, 0.5); }
    else if (m) { this.stat.theirs++; this.boost(m, EVT.foeGrow, EVT.growT); g.hud.toast(`${m.name} TOOK IT`, 'It grows faster for a while', 'swallow'); } this.stop();
  }
  boost(m, k, t) { for (const b of this.boosts) if (b.m === m) { b.t = Math.max(b.t, t); return; } m.growth *= k; this.boosts.push({ m, k, t }); }
  // ------------------------------------------------------------------ bounty
  weak(any) { const g = this.g, P = g.player; if (!pvpOpen(g)) return null; let b = null, bs = 0; for (const m of g.monsters) { if (m === P || !m.alive || m.leftBehind || m.human) continue; const q = P.R / m.R, s = (m.hp < 0.35 ? 1.2 - m.hp : 0) + (q > 1.5 ? 0.5 * q : 0); if (q > 0.85 && (s > bs || any && !b) && !(this.told.has(m) && this.last === 'bounty')) { bs = s; b = m; } } return bs > 0.6 || any ? b : null; }
  startBounty(m) { this.told.add(m); this.last = 'bounty'; this.want = null; this.stat.bounty++; this.cur = { k: 'bounty', m, left: EVT.bountyT }; const big = this.g.player.R > SWALLOW * m.R; this.say(`HUNT ${m.name}`, big ? 'Small enough to swallow' : 'It is hurt: finish it'); return true; }
  bountyTick(c) { const g = this.g, P = g.player, m = c.m; m.hidden = false; if (!m.alive) { if (m.swallowed && P.kills > (this.k0 | 0)) { this.stat.paid++; g.combo.bonus(0.15); g.hud.toast('BOUNTY', 'Swallowed in time', 'swallow'); } this.k0 = P.kills; return this.stop(); } this.k0 = P.kills; if (c.left <= 0) { g.hud.toast(`${m.name} GOT AWAY`, 'It will not make that mistake again', 'tier'); return this.stop(); } this.line = `HUNT ${m.name} \u00b7 ${fmtDist(Math.hypot(m.x - P.x, m.z - P.z), 1)} \u00b7 ${this.clock(c.left)}`; c.x = m.x; c.y = m.y; c.z = m.z; /* the HUD's own rival tag points at the nearest one: a pin only for another */ this.pin(g.hud.arrowM === m ? null : c, '#ff6a5a', 2.6 * m.R); }
  // ------------------------------------------------------------------ dare
  startDare() { const g = this.g, P = g.player, L = DARES.filter((d) => d.ok(P) && d.id !== this.lastDare); if (!L.length) return false; const D = L[(Math.random() * L.length) | 0]; this.lastDare = D.id; const n = D.n(P), c = (this.cur = { k: 'dare', D, n, left: D.T, R0: P.R, v0: 0, v: 0 }); c.v0 = D.abs ? 0 : D.val(g, c); this.stat.dare++; this.say(D.name, `${D.txt(n)} in ${D.T} seconds`); return true; }
  dareTick(c) { const g = this.g; c.v = Math.max(c.v, c.D.val(g, c) - c.v0); if (c.v >= c.n) { this.stat.done++; const p = g.combo.bonus(0.12); g.hud.toast('DONE', `${c.D.name}: +${p.toLocaleString('en-US')} points`, 'swallow'); if (g.hud.feel && g.hud.feel.snd) g.hud.feel.snd('beat', 5); return this.stop(); } if (c.left <= 0) { g.hud.toast('TOO SLOW', c.D.name, 'tier'); return this.stop(); } this.line = `${c.D.txt(c.n)} \u00b7 ${Math.floor(Math.max(0, c.v))}/${c.n} \u00b7 ${this.clock(c.left)}`; }
  // ------------------------------------------------------------------ on the screen
  clock(s) { s = Math.max(0, Math.ceil(s)); return Math.floor(s / 60) + ':' + String(s % 60).padStart(2, '0'); }
  pin(o, col, h) {
    if (!o) { if (this.el && this._on) { this._on = false; this.el.style.opacity = 0; } return; } const g = this.g; if (!this.el) { const host = document.getElementById('hud'); if (!host) return; const e = (this.el = document.createElement('div')); e.id = 'ev-pin'; e.style.cssText = 'position:absolute;left:0;top:0;pointer-events:none;opacity:0;transition:opacity .2s;will-change:transform'; e.innerHTML = '<i style="display:block;width:20px;height:20px;margin:-10px 0 0 -10px;box-sizing:border-box;border:3px solid #120b05;transform:rotate(45deg);border-radius:4px;box-shadow:0 0 0 2px rgba(255,255,255,.7)"></i>'; host.appendChild(e); this.v = new g.camera.position.constructor(); }
    const v = this.v.set(o.x, o.y + h, o.z).project(g.camera); let x = v.x, y = v.y; if (v.z > 1) { x = -x; y = -Math.abs(y) - 0.5; } const m = Math.max(Math.abs(x) / 0.94, Math.abs(y) / 0.8); if (m > 1) { x /= m; y /= m; } y = clamp(y, -0.62, 0.5); if (this._col !== col) { this._col = col; this.el.firstChild.style.background = col; } this.el.style.transform = `translate(${((x * 0.5 + 0.5) * innerWidth).toFixed(1)}px,${((0.5 - y * 0.5) * innerHeight).toFixed(1)}px) scale(${m > 1 ? 1.15 : 0.9})`; if (!this._on) { this._on = true; this.el.style.opacity = 1; }
  }
  map(c, toM) { const o = this.cur; if (!o || o.x === undefined || this.g.tier > 0) return; const [x, z] = toM(o.x, o.z), r = 4.5 + 1.5 * Math.sin(this.g.t * 6); c.save(); c.fillStyle = o.k === 'prize' ? '#7dff5a' : '#ff6a5a'; c.strokeStyle = '#120b05'; c.lineWidth = 2; c.translate(x, z); c.rotate(Math.PI / 4); c.fillRect(-r, -r, 2 * r, 2 * r); c.strokeRect(-r, -r, 2 * r, 2 * r); c.restore(); }
}
