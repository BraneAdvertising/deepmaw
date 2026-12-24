// DEEPMAW online duel: two PCs, one world.
// Transport: the claude.ai artifact `room` capability, presence only (anyone the platform admits may set presence, so no topic
// permissions are needed; presence is latest-wins, so a dropped update is replaced by the next one), in a named room per match
// code. For local tests, ?net=bc uses a BroadcastChannel between two tabs of one browser instead.
// Model: each PC simulates the whole world from the same seed and moves its OWN monster (no input lag); it reports that monster's
// pose, input and ability counters. The host's PC is the referee for mass, health, unlocked powers, swallows, the timer, the end
// and tier changes; the guest's PC applies those. Traffic and people are simulated on each PC on their own (cosmetic differences).
import { Brain } from './ai.js';
import { massToR } from './util.js'; import { packBody, unpackBody } from './body.js';   /* BODY */
import { follow, mirrorCast, rayWord, rayHere, netNow as now } from './netmove.js'; import { knockDown, getUp } from './combat_core.js';
import { NetWorld, NetHouses, guard } from './networld.js';   // what the world does to each player
import { Coop } from './coop.js';   // co-op Survival rides on this same link (js/coop.js)
import { STAR_WIN, starLoss, isStarMsg } from './starform.js';

const V = 1, HZ = 20, LOST_S = 30, GONE_S = 8, WEAK_S = 2.5;   // silence, a peer that is no longer in the room, and when the player is told
const CASTS = ['roar', 'dash', 'stomp', 'whirl', 'bite'];
const LV = ['roar', 'dash', 'stomp', 'regen', 'breath', 'whirl'], CNT = ['life', 'vehicle', 'structure', 'nature', 'energy', 'military'];
const f3 = (v) => Math.round(v * 1000) / 1000, f6 = (v) => +(+v).toPrecision(7);

/** the hooks of a match (Net.attach, Coop) out of the game again: they stayed for good, so a second match told everything twice and the old monsters were never let go */
export function unhook(g) { for (const [o, k] of [[g, 'swallow'], [g, 'end'], [g.scale, 'swap']]) if (o && Object.hasOwn(o, k) && o[k].net) delete o[k]; }
/** a 4-letter match code without look-alike letters */
export function newCode() { const A = 'ABCDEFGHJKMNPQRSTUVWXYZ'; let s = ''; for (let i = 0; i < 4; i++) s += A[Math.floor(Math.random() * A.length)]; return s; }
export function cleanCode(s) { return String(s || '').toUpperCase().replace(/[^A-Z]/g, '').slice(0, 4); }

// ---------------- transports ----------------
async function roomTransport(code) {
  const c = typeof window !== 'undefined' ? window.claude : null;
  if (!c || typeof c.use !== 'function') return { error: typeof window !== 'undefined' && window.dmDesktop ? 'desktop' : 'offsite' };   // the desktop app has no link service yet (docs/DESKTOP.md): say so at once
  const room = await Promise.race([c.use('room').catch(() => null), new Promise((r) => setTimeout(() => r(null), 25000))]);
  if (!room) return { error: 'noroom' };
  let r, late = false; try { const j = room.join('dm-' + code.toLowerCase()); j.then((x) => { if (late) x.leave().catch(() => {}); }, () => {}); r = await Promise.race([j, new Promise((res, rej) => setTimeout(() => { late = true; rej(new Error('timeout')); }, 25000))]); } catch (e) { return { error: e && e.code === 'not_permitted' ? 'noroom' : 'join' }; }
  let fn = null; const list = () => r.peers().filter((p) => !p.sameTab && p.presence && p.presence.dm).map((p) => ({ peer: p.peer, dm: p.presence.dm }));
  r.onPeers(() => fn && fn(list()), () => fn && fn([]));
  return { kind: 'room', send: (o, no) => { r.presence({ dm: o }).catch((e) => { if (e && e.code === 'invalid_argument' && no) no(e); }); }, onPeers: (f) => { fn = f; f(list()); }, leave: () => { r.leave().catch(() => {}); } };
}
function bcTransport(code) {
  if (typeof BroadcastChannel === 'undefined') return { error: 'offsite' };
  const ch = new BroadcastChannel('dm-' + code), me = Math.random().toString(36).slice(2, 10), peers = new Map(); let fn = null, last = null;
  const emit = () => fn && fn([...peers.values()]);
  ch.onmessage = (e) => { const d = e.data; if (!d || d.peer === me) return; if (d.bye) peers.delete(d.peer); else peers.set(d.peer, { peer: d.peer, dm: d.dm }); emit(); };
  const hb = setInterval(() => { if (last) ch.postMessage({ peer: me, dm: last }); }, 400);   // presence semantics: a newcomer hears the current state
  return { kind: 'bc', send: (o) => { last = o; ch.postMessage({ peer: me, dm: o }); }, onPeers: (f) => { fn = f; emit(); }, leave: () => { clearInterval(hb); try { ch.postMessage({ peer: me, bye: 1 }); ch.close(); } catch (e) { /* closed */ } } };
}
export async function connect(code, kind) { return kind === 'bc' ? bcTransport(code) : roomTransport(code); }

// ---------------- the remote monster: follows the other PC's reports ----------------
class RemoteBrain {
  constructor(m, net) { this.m = m; this.net = net; this.d = { name: 'Normal' }; this.seen = null; this.snapNext = true; this.sy = null; this.vy = 0; }
  update(dt) {
    const m = this.m, s = this.net.peerState; if (!s || !s.me) { m.in.x = m.in.z = 0; m.in.breath = false; return; }
    const [x, , z, yaw, fy, vx, vz, ix, iz, look, br, ay, ap] = s.me;
    const g = this.net.g, sameTier = (g.tier | 0) === s.tier;   // mid tier-change the two PCs briefly use different maps: hold the pose until both are on the same one
    if (!sameTier) this.snapNext = true;
    let live = (now() - s.at) / 1000 < 0.45; if (m.intro <= 0 && sameTier) { this.snap = this.snapNext; live = follow(m, this, x, z, yaw, vx, vz, s.at, this.net.trip, dt); this.snapNext = false; }
    m.faceYaw = fy; m.aimYaw = ay ?? undefined; m.aimPit = ap ?? undefined; m.in.x = live ? ix : 0; m.in.z = live ? iz : 0; m.in.look = live ? look : 0; rayHere(m, br, live);
    { const sw = m.swim, q = s.sw; if (sw) { if (q && sameTier) { sw.dive = !!q[0]; if (s !== this.sy) { const p = this.sy, w = p && p.sw && s.at > p.at ? (q[1] - p.sw[1]) / Math.max(0.04, (s.at - p.at) / 1000) : 0; this.vy = p ? this.vy + (w - this.vy) * 0.5 : 0; this.sy = s; } if (q[0] || q[2]) { const t = Math.min(0.3, (now() - s.at) / 1000 + this.net.trip); m.y += (+q[1] + this.vy * t - m.y) * (1 - Math.exp(-12 * dt)); sw.netY = sw.dive ? m.y + this.vy / 3 : null; } else sw.netY = null; /* followed like its place; js/swim.js stepFree turns the rest (a third of the speed ahead) back into that speed, so it goes on evenly between reports */  } else sw.netY = null; } }   /* SWIM: the other monster's dive and its depth (absent from an older build: it swims at the surface) */
    // abilities the other PC's monster used: counters, so a dropped update loses nothing
    const c = s.c || []; if (!this.seen) this.seen = c.slice();
    for (let i = 0; i < CASTS.length; i++) { const n = c[i] | 0; if (n > (this.seen[i] | 0)) { this.seen[i] = n; mirrorCast(m, CASTS[i], fy); } }
  }
}

// ---------------- the match ----------------
export class Net {
  constructor(role, code, tr) {
    this.role = role; this.host = role === 'host'; this.guest = !this.host; this.code = code; this.tr = tr;
    this.ph = 'lobby'; this.pal = 'deepmaw'; this.cfg = null; this.peer = null; this.peerState = null; this.peerAt = 0; this.g = null;
    this.cnt = { roar: 0, dash: 0, stomp: 0, whirl: 0, bite: 0 }; this.ev = []; this.evN = 0; this.evSeen = 0; this.allowAsc = false; this.allowSwallow = false; this.allowEnd = false;
    this.onChange = null; this.lost = false; this.closed = false; this.n = 0; this.trip = 0; this.echo = null; this.goneAt = 0; this.weak = false; this.bgAt = 0; this.slim = 0; this.id = Math.random().toString(36).slice(2, 10); this.seat = null; this.full = false; this.strayAt = 0;
    tr.onPeers((list) => this.hear(list));
    this.iv = setInterval(() => this.tick(), 1000 / HZ);
  }
  get other() { return this.host ? 'g' : 'h'; }
  hear(list) {
    let o = null; const all = list.filter((p) => p.dm && p.dm.v === V && p.dm.r === this.other && p.dm.code === this.code);
    if (this.host) { o = all.find((p) => p.dm.id === this.seat); if (!o && (this.ph === 'lobby' || this.lost)) o = all[0] || null; if (o && this.ph === 'lobby') this.seat = o.dm.id; }   /* the first who comes has the seat, and keeps it for the match */
    else { o = all.find((p) => p.dm.to === this.id) || all[0] || null; const f = !!(o && o.dm.to && o.dm.to !== this.id); if (f !== this.full) { this.full = f; this.onChange && setTimeout(() => this.onChange(), 0); } }
    const was = this.peer; this.peer = o ? o.dm : null;
    if (o) { const t = now(); if (o.dm.n !== this.hn || o.dm.n === undefined) { this.hn = o.dm.n; this.peerAt = t; this.echo = o.dm.ts === undefined ? null : [o.dm.ts, t]; if (o.dm.te) { const r = (t - o.dm.te[0] - o.dm.te[1]) / 2000; if (r >= 0 && r < 2) this.trip = this.trip ? this.trip + (r - this.trip) * 0.1 : r; } }
      this.goneAt = 0; if (this.weak) { this.weak = false; this.say('CONNECTED AGAIN', '', 'ability'); } if (this.g && this.ph === 'play' && !this.lost && !!o.dm.pz !== !!this.pz) { this.pz = !!o.dm.pz; if (this.pz) this.say('YOUR FRIEND PAUSED', 'The match goes on', 'tier'); }
      if (o.dm.me) this.hadMe = true; if (o.dm.me) this.peerState = { me: o.dm.me, c: o.dm.c, tier: o.dm.tr | 0, at: this.peerAt, sw: Array.isArray(o.dm.sw) ? o.dm.sw : null }; if (this.host && this.world && o.dm.w) this.heardW = o.dm.w; if (o.dm.b && this.houses && this.g && this.ph === 'play') this.heardB = o.dm.b; if (this.co) this.co.hear(o.dm); if (this.guest) this.fromHost(o.dm); if (o.dm.bye && this.ph === 'play' && !this.lost) this.peerLost(); }
    else if (!this.goneAt) this.goneAt = now();
    if (!!was !== !!this.peer || (o && was && (was.ph !== o.dm.ph || was.pal !== o.dm.pal || was.gm !== o.dm.gm))) this.onChange && this.onChange();
  }
  say(a, b, k) { const h = this.g && this.g.hud; if (h && h.toast && !(this.g.cine && this.g.cine.active)) h.toast(a, b, k); }
  /** a hidden page gets no pictures, but its timers still run (about once a second): the world goes on in small steps, or the other PC would play against a statue */
  behind() {
    const g = this.g, t = now(), was = this.bgAt; this.bgAt = 0; if (!g || this.ph !== 'play' || g.state !== 'play' || typeof document === 'undefined' || !document.hidden) return;
    this.bgAt = t; if (was) for (let dt = Math.min(1.5, (t - was) / 1000); dt > 0.002; dt -= 0.05) { if (g.state !== 'play') break; try { g.step(Math.min(0.05, dt)); } catch (e) { console.error('net step', e); break; } }
  }
  /** what this PC tells the other, 20 times a second. bye: the last word before leaving */
  tick(bye) {
    if (!bye) this.behind();
    if (this.closed) return; const g = this.g, s = { v: V, r: this.host ? 'h' : 'g', code: this.code, ph: this.ph, pal: this.pal, lk: this.look || 'hoodie', gm: this.gm || 'duel', q: this.q, id: this.id, to: this.host ? this.seat : undefined, n: ++this.n, ts: Math.round(now()) };   /* lk: the survivor look, gm: the host's game (duel / coop) */
    if (bye === true) s.bye = 1; if (this.echo) s.te = [this.echo[0], Math.round(now() - this.echo[1])];   /* n: every report differs (a player who stands still is not a silent one); ts, te: the round trip */
    if (this.cfg && this.host && this.ph !== 'play' && this.ph !== 'end') s.cfg = this.cfg; if (g && g.paused) s.pz = 1;
    if (g && g.player && (this.ph === 'play' || this.ph === 'end')) {
      const P = g.player;
      s.me = [f3(P.x), f3(P.y), f3(P.z), f3(P.yaw), f3(P.faceYaw ?? P.yaw), f3(P.vx), f3(P.vz), f3(P.in.x), f3(P.in.z), f3(P.in.look || 0), rayWord(P), P.mv ? f3(P.mv.yaw) : null, P.mv ? f3(P.mv.pit) : null];   /* MOVES: where the beam points */
      s.c = CASTS.map((k) => this.cnt[k]); s.tr = g.tier | 0; if (this.houses) { const b = this.houses.report(); if (b) s.b = b; } if (this.world && this.guest) s.w = this.world.report(); if (P.swim) s.sw = [P.swim.dive ? 1 : 0, f3(P.y), P.subm ? 1 : 0];   /* SWIM: dived, feet height, hidden (an older build ignores it) */
      if (this.host) {
        s.a = { tl: g.timeLeft === Infinity ? -1 : f3(g.timeLeft), em: f6(g.eatenMass), el: f3(g.elapsed), tier: g.tier | 0, pg: g.scale && g.scale.pre ? 1 : 0, ...(this.world ? { k: this.world.report() } : null),
          m: g.monsters.map((m) => [m.id, f6(m.mass), f6(m.massTarget), f3(m.hp), m.alive ? 1 : 0, LV.map((k) => m.lvl[k] | 0), CNT.map((k) => f3(m.cnt[k])), m.kills | 0, Math.round(m.score), f3(m.downed || 0), f3(m.stun || 0), f6(m.wound || 0), packBody(m) /* BODY */, m.downN | 0]) };
        s.ev = this.ev;
      }
    }
    if (this.co && s.me) this.co.report(s);   /* co-op: survivor state, revives; the host adds the monsters and the evacuation */
    if (this.slim > 0) { this.slim--; delete s.b; if (s.ev) s.ev = s.ev.slice(-3); }
    this.tr.send(s, (e) => { if (!this.slim) console.warn('net: a report was refused', e.message); this.slim = 40; });   /* the room takes 4096 bytes at most and keeps the old report otherwise: the friend would see a frozen world. Two seconds without what can wait */
    /* it is there but no longer in this match (the page was loaded again, the world could not be built) */
    if (this.ph === 'play' && g && !this.lost && !bye && this.peer && !this.peer.me) { if (!this.strayAt) this.strayAt = now(); else if (now() - this.strayAt > (this.hadMe ? 3000 : this.peer.ph === 'ready' ? 60000 /* built, and slow with its first step: it comes */ : 15000)) this.peerLost(); } else this.strayAt = 0;
    // silence: the other PC closed the page or lost its connection
    if (this.ph === 'play' && g && !this.lost && !bye) { const q = (now() - this.peerAt) / 1000; if (q > LOST_S || (this.goneAt && now() - this.goneAt > GONE_S * 1000)) this.peerLost(); else if (q > WEAK_S && !this.weak) { this.weak = true; this.say('CONNECTION LOST', 'Waiting for your friend\u2026', 'hurt'); } }
  }
  event(type, ...a) { this.ev.push([++this.evN, type, ...a]); if (this.ev.length > 10) this.ev.shift(); }

  // ---------------- match start ----------------
  /** host: the settings both PCs build from */
  hostCfg(menuCfg, game) {
    const phone = game.quality === 'mobile' || !!(this.peer && this.peer.q === 'mobile');   /* a phone in the match: both build the phone's smaller map (js/game.js netShape); each keeps its own quality level */
    if (menuCfg.coop) { const c = Object.assign({}, menuCfg, { mode: 'survival', coop: true, net: { role: 'host' }, size: 1, density: 1, reach: 'city', mateLook: (this.peer && this.peer.lk) || 'jacket', q: game.quality, phone }); this.cfg = c; return c; }   /* co-op Survival */
    const c = { mode: 'duel', net: { role: 'host' }, seed: menuCfg.seed, reach: menuCfg.reach, mood: menuCfg.mood, size: 1, density: 1, timer: menuCfg.timer, military: menuCfg.military, startR: menuCfg.startR, growth: 1,
      hero: this.pal, rivals: [{ pal: (this.peer && this.peer.pal) || 'gormaul', diff: 'normal' }], q: game.quality, phone };
    this.cfg = c; return c;
  }
  /** guest: the host's settings, seen from this side (own monster = id 1, the host's = id 0) */
  guestCfg() {
    const h = this.peer && this.peer.cfg; if (!h) return null;
    if (h.coop) return Object.assign({}, h, { net: { role: 'guest' }, look: this.look || 'hoodie', mateLook: h.look });   /* co-op Survival: own look, the host's survivor is the teammate */
    return Object.assign({}, h, { net: { role: 'guest' }, hero: this.pal, rivals: [{ pal: h.hero, diff: 'normal' }] });
  }
  /** after Game.build: hook the session */
  attach(g) { this.heardW = this.heardB = this.peerState = null; /* the last reports of the match before: they froze a Survive together after a duel, fed the friend all it ate before, and made its first blows count for nothing */
    unhook(g);
    this.g = g; g.net = this; this.ph = 'built'; this.lost = this.weak = this.pz = false; this.auth = null; this.ev = []; this.evN = 0; this.evSeen = 0; this.cnt = { roar: 0, dash: 0, stomp: 0, whirl: 0, bite: 0 };
    this.houses = new NetHouses(g); this.co = this.world = null; if (g.cfg && g.cfg.coop) { this.co = new Coop(this, g); return; }   /* co-op Survival: js/coop.js hooks the session */
    const me = g.player, other = g.monsters.find((m) => m !== me); this.me = me; this.rm = other;
    other.brain = new RemoteBrain(other, this); other.isRemote = true; this.world = new NetWorld(this, g, me, other); if (this.guest) for (const m of g.monsters) this.ward(m);
    const oc = me.cast.bind(me); me.cast = (id) => { const r = oc(id); if (r) this.cnt[id]++; return r; };
    const ob = me.bite.bind(me); me.bite = () => { const c0 = me.cd.bite; ob(); if (me.cd.bite > c0 + 0.01) this.cnt.bite++; };
    if (this.host) {
      const sw = g.swallow.bind(g); g.swallow = (a, o) => { const was = o.swallowed; sw(a, o); if (!was && o.swallowed) this.event('sw', a.id, o.id); }; g.swallow.net = true;
      const en = g.end.bind(g); g.end = (kind, msg) => { if (g.ended) return; const win = kind === 'victory' ? 0 : kind === 'defeat' ? 1 : -1; this.event('end', win, isStarMsg(msg) ? 'star' /* the universe stage's star ending (js/starform.js) */ : /time/i.test(msg) ? 'time' : /outgrew|behind/i.test(msg) ? 'outgrown' : /lost/i.test(msg) ? 'lost' : 'swallow'); this.ph = 'end'; en(kind, msg); }; g.end.net = true;
      const sp = g.scale.swap.bind(g.scale); g.scale.swap = (pack) => { this.event('asc', pack.id, g.monsters.map((m) => [m.id, m.x, m.z, m.yaw, m.mass, m.massTarget])); const r = sp(pack); if (this.world) this.world.tier(pack.id); return r; }; g.scale.swap.net = true;
    }
  }
  /** guest: ability levels come from the host's word only (this PC counts its own meals and used to announce a level, lose it 50 ms later and announce it again) */
  ward(m) { guard(m, m === this.me && this.world ? (l, a) => this.world.took(l, a) : null); m.unlockAbility = () => {}; m.dnN = m.stN = 0; m.dnOk = -9; }
  begin() { this.hadMe = false; this.strayAt = 0; this.ph = 'play'; this.peerAt = now(); if (this.co) this.co.begin(); }

  // ---------------- guest: apply the host's word ----------------
  fromHost(dm) {
    const g = this.g; if (!g || g.state !== 'play' && g.state !== 'end') return;
    if (dm.a) this.auth = dm.a;
    for (const e of dm.ev || []) { if (e[0] <= this.evSeen) continue; this.evSeen = e[0]; try { this.onEvent(e); } catch (err) { console.error('net event', err); } }
  }
  byId(id) { return this.g.monsters.find((m) => m.id === id); }
  /** called by Game.step before the monsters move */
  preStep(dt) {
    if (this.heardB) { this.houses.hear(this.heardB); this.heardB = null; }
    if (this.co) this.co.preStep(dt);
    if (this.heardW) { const w = this.heardW; this.heardW = null; if (this.world) this.world.add(w); }
    if (!this.guest || !this.auth || !this.g) return; const g = this.g, a = this.auth; this.auth = null;
    if (a.tl >= 0) g.timeLeft = a.tl; g.eatenMass = a.em; if (a.el > 0 && Math.abs(a.el + this.trip - g.elapsed) > 0.3) g.elapsed = a.el + this.trip;   /* one clock: it opens the fighting (js/duel.js) and turns the weather */
    if (a.pg && g.scale && !g.scale.pre && !g.scale.cin && (g.tier | 0) === a.tier) { try { g.scale.startPregen(); } catch (e) { /* the host's tier change will build it */ } }   // build the next tier alongside the host
    for (const r of a.m) {
      const m = this.byId(r[0]); if (!m || (this.co && m.human)) continue; /* co-op: each PC owns its survivor */ const [, mass, mt, hp, alive, lv, cnt, kills, score, downed, stun, wound] = r; this.fall(m, downed, stun, r[13] | 0, mt);
      m.mass = mass; m.massTarget = mt; m.R = massToR(mass); m.peakR = Math.max(m.peakR, m.R); m.hp = hp; m.kills = kills; m.score = score; m.wound = wound; unpackBody(m, r[12]); /* BODY: missing limbs (absent from an older build) */
      if (m === this.me && this.world && a.tier === (g.tier | 0)) this.world.lay(m, a.k); else CNT.forEach((k, i) => { m.cnt[k] = cnt[i]; }); LV.forEach((k, i) => { const up = (m.lvl[k] | 0) < lv[i]; if (m.lvl[k] !== lv[i]) m.lvl[k] = lv[i]; if (up) g.onAbility(m, k, lv[i]); });
      if (!alive && m.alive && !m.swallowed) { m.alive = false; if (m.model && m.model.group) m.model.group.visible = false; }
    }
  }
  /** guest: a fall and a stagger as the host saw them, for every monster, its own too. n = how often the host has seen it fall. Asked before the new mass is written: what it drops is the difference */
  fall(m, downed, stun, n, mt) {
    const t = this.g.t;
    if (n > m.dnN) { m.dnN = n; m.dnOk = t; if (downed > 0) { if (!(m.downed > 0)) knockDown(m, this.g.monsters.find((o) => o !== m && !o.human) || null, mt); m.downed = downed; } }
    else if (m.downed > 0) { if (m.dnOk > (m.downT0 ?? t) - 1) { if (downed > 0) m.downed = Math.max(0.05, downed); else getUp(m); } else if (t - (m.downT0 ?? t) > 0.7 + 2 * this.trip) { getUp(m); m.invuln = 0; m.stun = 0; } }   /* it fell here only: the host knows nothing of it */
    if (stun > m.stN + 0.12 && m.stun < stun - 0.1) { m.stun = stun; m.breathOn = false; } m.stN = stun;
  }
  onEvent(e) {
    const g = this.g, t = e[1]; if (this.co && this.co.onEvent(e)) return;
    if (t === 'sw') { const a = this.byId(e[2]), o = this.byId(e[3]); if (a && o && !o.swallowed) { this.allowSwallow = true; try { g.swallow(a, o); } finally { this.allowSwallow = false; } } }
    else if (t === 'asc') this.ascend(e[2], e[3]);
    else if (t === 'end') {
      if (g.ended) return; const win = e[2], why = e[3], me = this.me, them = this.rm, won = win === me.id;
      const kind = win < 0 ? 'time' : won ? 'victory' : 'defeat';
      const msg = why === 'star' ? (won ? STAR_WIN : starLoss(them)) : why === 'lost' ? 'The match ended: the connection was lost.' : why === 'time' ? (won ? "Time's up — you are the largest monster." : win < 0 ? "Time's up!" : `Time's up — ${them.name} is larger.`) : why === 'outgrown' ? (won ? 'You outgrew your rival.' : `${them.name} outgrew you.`) : won ? 'You swallowed your rival whole.' : 'You were swallowed whole.';
      this.ph = 'end'; this.allowEnd = true; try { g.end(kind, msg); } finally { this.allowEnd = false; }
    }
  }
  /** the host's world moved up a tier: do the same swap, computed from the host's exact positions and with the host's monster as the hero */
  ascend(to, pre) {
    const g = this.g; if (!g || (g.tier | 0) >= to) return;
    for (const [id, x, z, yaw, mass, mt] of pre) { const m = this.byId(id); if (!m) continue; m.x = x; m.z = z; m.yaw = yaw; m.mass = mass; m.massTarget = mt; m.R = massToR(mass); }
    const me = g.player, hero = this.rm; const ip = [me.isPlayer, hero.isPlayer];
    g.player = hero; hero.isPlayer = true; me.isPlayer = false; this.allowAsc = true;
    try { g.scale.ascend(true, { instant: true }); } catch (err) { console.error('net ascend', err); }
    finally { this.allowAsc = false; g.player = me; me.isPlayer = ip[0]; hero.isPlayer = ip[1]; }
    if (this.world) this.world.tier(g.tier); g.camYaw = me.yaw; g.camPitch = 0.34; g.camCur = null; g.camSmooth = 0; if (g.camTarget) g.camTarget.set(me.x, me.y + 1.25 * me.R, me.z);
    if (hero.brain) hero.brain.snapNext = true;
  }
  peerLost() {
    this.lost = true; const g = this.g; if (!g) return;
    if (this.co && this.host) { this.co.peerLost(); return; }   /* co-op: the host plays on alone */
    if (this.host) {
      const m = this.rm; if (m && m.alive) { m.brain = new Brain(m, g, 'normal'); m.isRemote = false; if (this.world) this.world.free(); m.aimYaw = m.aimPit = undefined; if (m.swim) m.swim.netY = null; }
      g.hud.toast && g.hud.toast('YOUR FRIEND LEFT', 'A wild monster takes their place', 'swallow');
    } else if (!g.ended) { this.allowEnd = true; try { g.end('time', 'The match ended: the connection to the host was lost.'); } finally { this.allowEnd = false; } }
  }
  close() { if (this.closed) return; try { if (this.peer) this.tick(true); } catch (e) { /* no matter */ } this.closed = true; clearInterval(this.iv); const L = () => { try { this.tr.leave(); } catch (e) { /* gone */ } }; if (this.peer) setTimeout(L, 150); else L(); if (this.g && this.g.net === this) this.g.net = null; }
}
