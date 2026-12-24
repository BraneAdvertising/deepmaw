// DEEPMAW online duel: two PCs, one world.
// Transport: the claude.ai artifact `room` capability, presence only (anyone the platform admits may set presence, so no topic
// permissions are needed; presence is latest-wins, so a dropped update is replaced by the next one), in a named room per match
// code. For local tests, ?net=bc uses a BroadcastChannel between two tabs of one browser instead.
// Model: each PC simulates the whole world from the same seed and moves its OWN monster (no input lag); it reports that monster's
// pose, input and ability counters. The host's PC is the referee for mass, health, unlocked powers, swallows, the timer, the end
// and tier changes; the guest's PC applies those. Traffic and people are simulated on each PC on their own (cosmetic differences).
import { Brain } from './ai.js';
import { massToR, dampAngle } from './util.js'; import { packBody, unpackBody } from './body.js';   /* BODY */
import { Coop } from './coop.js';   // co-op Survival rides on this same link (js/coop.js)
import { STAR_WIN, starLoss, isStarMsg } from './starform.js';

const V = 1, HZ = 20, LOST_S = 30;
const CASTS = ['roar', 'dash', 'stomp', 'whirl', 'bite'];
const LV = ['roar', 'dash', 'stomp', 'regen', 'breath', 'whirl'], CNT = ['life', 'vehicle', 'structure', 'nature', 'energy', 'military'];
const f3 = (v) => Math.round(v * 1000) / 1000, f6 = (v) => +(+v).toPrecision(7);
const now = () => performance.now();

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
  return { kind: 'room', send: (o) => { r.presence({ dm: o }).catch(() => {}); }, onPeers: (f) => { fn = f; f(list()); }, leave: () => { r.leave().catch(() => {}); } };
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
  constructor(m, net) { this.m = m; this.net = net; this.d = { name: 'Normal' }; this.seen = null; this.snapNext = true; }
  update(dt) {
    const m = this.m, s = this.net.peerState; if (!s || !s.me) { m.in.x = m.in.z = 0; m.in.breath = false; return; }
    const [x, , z, yaw, fy, vx, vz, ix, iz, look, br, ay, ap] = s.me;
    const g = this.net.g, sameTier = (g.tier | 0) === s.tier;   // mid tier-change the two PCs briefly use different maps: hold the pose until both are on the same one
    if (!sameTier) this.snapNext = true;
    if (m.intro <= 0 && sameTier) {
      const age = Math.min(0.25, (now() - s.at) / 1000), tx = x + vx * age, tz = z + vz * age, dx = tx - m.x, dz = tz - m.z;
      if (this.snapNext || Math.hypot(dx, dz) > 6 * m.R + 4) { m.x = tx; m.z = tz; this.snapNext = false; } else { const k = 1 - Math.exp(-12 * dt); m.x += dx * k; m.z += dz * k; }
      m.vx = vx; m.vz = vz; m.yaw = dampAngle(m.yaw, yaw, 14, dt);
    }
    m.faceYaw = fy; m.aimYaw = ay ?? undefined; m.aimPit = ap ?? undefined; m.in.x = ix; m.in.z = iz; m.in.look = look; m.in.breath = !!br;
    { const sw = m.swim, q = s.sw; if (sw) { if (q && sameTier) { sw.dive = !!q[0]; sw.netY = q[0] ? +q[1] : null; } else sw.netY = null; } }   /* SWIM: the other monster's dive and its depth (absent from an older build: it swims at the surface) */
    // abilities the other PC's monster used: counters, so a dropped update loses nothing
    const c = s.c || []; if (!this.seen) this.seen = c.slice();
    for (let i = 0; i < CASTS.length; i++) { const n = c[i] | 0; if (n > (this.seen[i] | 0)) { this.seen[i] = n; this.mirror(CASTS[i], fy); } }
  }
  mirror(id, fy) {
    const m = this.m; if (!m.alive) return;
    if (id === 'bite') { m.cd.bite = 0; m.bite(); return; }
    const st = m.stun, air = m.air; m.cd[id] = 0; if (!(m.lvl[id] > 0)) m.lvl[id] = 1; m.stun = 0; m.air = false; if (id === 'roar') m.faceYaw = fy;
    m.cast(id); m.stun = st; if (id !== 'stomp') m.air = air;
  }
}

// ---------------- the match ----------------
export class Net {
  constructor(role, code, tr) {
    this.role = role; this.host = role === 'host'; this.guest = !this.host; this.code = code; this.tr = tr;
    this.ph = 'lobby'; this.pal = 'deepmaw'; this.cfg = null; this.peer = null; this.peerState = null; this.peerAt = 0; this.g = null;
    this.cnt = { roar: 0, dash: 0, stomp: 0, whirl: 0, bite: 0 }; this.ev = []; this.evN = 0; this.evSeen = 0; this.allowAsc = false; this.allowSwallow = false; this.allowEnd = false;
    this.onChange = null; this.lost = false; this.closed = false;
    tr.onPeers((list) => this.hear(list));
    this.iv = setInterval(() => this.tick(), 1000 / HZ);
  }
  get other() { return this.host ? 'g' : 'h'; }
  hear(list) {
    const o = list.find((p) => p.dm && p.dm.v === V && p.dm.r === this.other && p.dm.code === this.code);
    const was = this.peer; this.peer = o ? o.dm : null;
    if (o) { this.peerAt = now(); if (o.dm.me) this.peerState = { me: o.dm.me, c: o.dm.c, tier: o.dm.tr | 0, at: now(), sw: Array.isArray(o.dm.sw) ? o.dm.sw : null }; if (this.co) this.co.hear(o.dm); if (this.guest) this.fromHost(o.dm); }
    if (!!was !== !!this.peer || (o && was && (was.ph !== o.dm.ph || was.pal !== o.dm.pal || was.gm !== o.dm.gm))) this.onChange && this.onChange();
  }
  /** what this PC tells the other, 20 times a second */
  tick() {
    if (this.closed) return; const g = this.g, s = { v: V, r: this.host ? 'h' : 'g', code: this.code, ph: this.ph, pal: this.pal, lk: this.look || 'hoodie', gm: this.gm || 'duel' };   /* lk: the survivor look, gm: the host's game (duel / coop) */
    if (this.cfg && this.host) s.cfg = this.cfg;
    if (g && g.player && (this.ph === 'play' || this.ph === 'end')) {
      const P = g.player;
      s.me = [f3(P.x), f3(P.y), f3(P.z), f3(P.yaw), f3(P.faceYaw ?? P.yaw), f3(P.vx), f3(P.vz), f3(P.in.x), f3(P.in.z), f3(P.in.look || 0), P.in.breath ? 1 : 0, P.mv ? f3(P.mv.yaw) : null, P.mv ? f3(P.mv.pit) : null];   /* MOVES: where the beam points */
      s.c = CASTS.map((k) => this.cnt[k]); s.tr = g.tier | 0; if (P.swim) s.sw = [P.swim.dive ? 1 : 0, f3(P.y), P.subm ? 1 : 0];   /* SWIM: dived, feet height, hidden (an older build ignores it) */
      if (this.host) {
        s.a = { tl: g.timeLeft === Infinity ? -1 : f3(g.timeLeft), em: f6(g.eatenMass), tier: g.tier | 0, pg: g.scale && g.scale.pre ? 1 : 0,
          m: g.monsters.map((m) => [m.id, f6(m.mass), f6(m.massTarget), f3(m.hp), m.alive ? 1 : 0, LV.map((k) => m.lvl[k] | 0), CNT.map((k) => f3(m.cnt[k])), m.kills | 0, Math.round(m.score), f3(m.downed || 0), f3(m.stun || 0), f6(m.wound || 0), packBody(m) /* BODY */]) };
        s.ev = this.ev;
      }
    }
    if (this.co && s.me) this.co.report(s);   /* co-op: survivor state, revives; the host adds the monsters and the evacuation */
    this.tr.send(s);
    // silence: the other PC closed the page or lost its connection
    if (this.ph === 'play' && g && !this.lost && now() - this.peerAt > LOST_S * 1000) this.peerLost();
  }
  event(type, ...a) { this.ev.push([++this.evN, type, ...a]); if (this.ev.length > 10) this.ev.shift(); }

  // ---------------- match start ----------------
  /** host: the settings both PCs build from */
  hostCfg(menuCfg, game) {
    if (menuCfg.coop) { const c = Object.assign({}, menuCfg, { mode: 'survival', coop: true, net: { role: 'host' }, size: 1, density: 1, reach: 'city', mateLook: (this.peer && this.peer.lk) || 'jacket', q: game.quality }); this.cfg = c; return c; }   /* co-op Survival */
    const c = { mode: 'duel', net: { role: 'host' }, seed: menuCfg.seed, reach: menuCfg.reach, mood: menuCfg.mood, size: 1, density: 1, timer: menuCfg.timer, military: menuCfg.military, startR: menuCfg.startR, growth: 1,
      hero: this.pal, rivals: [{ pal: (this.peer && this.peer.pal) || 'gormaul', diff: 'normal' }], q: game.quality };
    this.cfg = c; return c;
  }
  /** guest: the host's settings, seen from this side (own monster = id 1, the host's = id 0) */
  guestCfg() {
    const h = this.peer && this.peer.cfg; if (!h) return null;
    if (h.coop) return Object.assign({}, h, { net: { role: 'guest' }, look: this.look || 'hoodie', mateLook: h.look });   /* co-op Survival: own look, the host's survivor is the teammate */
    return Object.assign({}, h, { net: { role: 'guest' }, hero: this.pal, rivals: [{ pal: h.hero, diff: 'normal' }] });
  }
  /** after Game.build: hook the session */
  attach(g) {
    unhook(g);
    this.g = g; g.net = this; this.ph = 'built'; this.lost = false; this.ev = []; this.evN = 0; this.evSeen = 0; this.cnt = { roar: 0, dash: 0, stomp: 0, whirl: 0, bite: 0 };
    this.co = null; if (g.cfg && g.cfg.coop) { this.co = new Coop(this, g); return; }   /* co-op Survival: js/coop.js hooks the session */
    const me = g.player, other = g.monsters.find((m) => m !== me); this.me = me; this.rm = other;
    other.brain = new RemoteBrain(other, this); other.isRemote = true;
    const oc = me.cast.bind(me); me.cast = (id) => { const r = oc(id); if (r) this.cnt[id]++; return r; };
    const ob = me.bite.bind(me); me.bite = () => { const c0 = me.cd.bite; ob(); if (me.cd.bite > c0 + 0.01) this.cnt.bite++; };
    if (this.host) {
      const sw = g.swallow.bind(g); g.swallow = (a, o) => { const was = o.swallowed; sw(a, o); if (!was && o.swallowed) this.event('sw', a.id, o.id); }; g.swallow.net = true;
      const en = g.end.bind(g); g.end = (kind, msg) => { if (g.ended) return; const win = kind === 'victory' ? 0 : kind === 'defeat' ? 1 : -1; this.event('end', win, isStarMsg(msg) ? 'star' /* the universe stage's star ending (js/starform.js) */ : /time/i.test(msg) ? 'time' : /outgrew|behind/i.test(msg) ? 'outgrown' : /lost/i.test(msg) ? 'lost' : 'swallow'); this.ph = 'end'; en(kind, msg); }; g.end.net = true;
      const sp = g.scale.swap.bind(g.scale); g.scale.swap = (pack) => { this.event('asc', pack.id, g.monsters.map((m) => [m.id, m.x, m.z, m.yaw, m.mass, m.massTarget])); return sp(pack); }; g.scale.swap.net = true;
    }
  }
  begin() { this.ph = 'play'; this.peerAt = now(); if (this.co) this.co.begin(); }

  // ---------------- guest: apply the host's word ----------------
  fromHost(dm) {
    const g = this.g; if (!g || g.state !== 'play' && g.state !== 'end') return;
    if (dm.a) this.auth = dm.a;
    for (const e of dm.ev || []) { if (e[0] <= this.evSeen) continue; this.evSeen = e[0]; try { this.onEvent(e); } catch (err) { console.error('net event', err); } }
  }
  byId(id) { return this.g.monsters.find((m) => m.id === id); }
  /** called by Game.step before the monsters move */
  preStep(dt) {
    if (this.co) this.co.preStep(dt);
    if (!this.guest || !this.auth || !this.g) return; const g = this.g, a = this.auth; this.auth = null;
    if (a.tl >= 0) g.timeLeft = a.tl; g.eatenMass = a.em;
    if (a.pg && g.scale && !g.scale.pre && !g.scale.cin && (g.tier | 0) === a.tier) { try { g.scale.startPregen(); } catch (e) { /* the host's tier change will build it */ } }   // build the next tier alongside the host
    for (const r of a.m) {
      const m = this.byId(r[0]); if (!m || (this.co && m.human)) continue; /* co-op: each PC owns its survivor */ const [, mass, mt, hp, alive, lv, cnt, kills, score, downed, stun, wound] = r;
      m.mass = mass; m.massTarget = mt; m.R = massToR(mass); m.peakR = Math.max(m.peakR, m.R); m.hp = hp; m.kills = kills; m.score = score; m.wound = wound; unpackBody(m, r[12]); /* BODY: missing limbs (absent from an older build) */
      if (m === this.rm) { m.downed = downed; m.stun = Math.max(m.stun, stun); }
      CNT.forEach((k, i) => { m.cnt[k] = cnt[i]; }); LV.forEach((k, i) => { if ((m.lvl[k] | 0) < lv[i]) { m.unlockAbility(k); if ((m.lvl[k] | 0) !== lv[i]) m.lvl[k] = lv[i]; } else if ((m.lvl[k] | 0) > lv[i]) m.lvl[k] = lv[i]; });
      if (!alive && m.alive && !m.swallowed) { m.alive = false; if (m.model && m.model.group) m.model.group.visible = false; }
    }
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
    g.camYaw = me.yaw; g.camPitch = 0.34; g.camCur = null; g.camSmooth = 0; if (g.camTarget) g.camTarget.set(me.x, me.y + 1.25 * me.R, me.z);
    if (hero.brain) hero.brain.snapNext = true;
  }
  peerLost() {
    this.lost = true; const g = this.g; if (!g) return;
    if (this.co && this.host) { this.co.peerLost(); return; }   /* co-op: the host plays on alone */
    if (this.host) {
      const m = this.rm; if (m && m.alive) { m.brain = new Brain(m, g, 'normal'); m.isRemote = false; }
      g.hud.toast && g.hud.toast('YOUR FRIEND LEFT', 'A wild monster takes their place', 'swallow');
    } else if (!g.ended) { this.allowEnd = true; try { g.end('time', 'The match ended: the connection to the host was lost.'); } finally { this.allowEnd = false; } }
  }
  close() { if (this.closed) return; this.closed = true; clearInterval(this.iv); try { this.tr.leave(); } catch (e) { /* gone */ } if (this.g && this.g.net === this) this.g.net = null; }
}
