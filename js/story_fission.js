// STORY chapter 8, FISSION. The boss fight against FERROX in the harbour, and the fallout that gives birth to GORMAUL and SKRITCH.
//   The hero (R 30) starts on the harbour quay; FERROX rises out of the sea in front of it (cfg.rivals, species 'ferrox').
//   FERROX is kept a little bigger than the hero (BOSS.ratio): neither can swallow the other, so the fight can only end in an atomic kill
//   (js/atomic_kill.js: cfg.atomicKill is set for this chapter). Three phases, one per knock-down:
//     1 ARMOURED     plain brawler;
//     2 OVERHEATING  faster, and it uses its own charged atomic breath;
//     3 REACTOR EXPOSED  every knock-down keeps it on the ground for BOSS.downLong seconds: long enough to charge the hero's atomic breath and fire.
//   Before phase 3 its armour refuses the kill (m.akGuard). The hero's atomic breath is granted and recharges in BOSS.roarCd seconds.
//   When it melts down, the closing scene: the reactor blast spreads over the city; in the fallout an ape in the city zoo and a rat in the sewers grow
//   into GORMAUL and SKRITCH (model-only actors built and compiled at chapter start, animated here).
// Story hooks (js/story.js): begin -> new Fission(g, story); tick -> fission.tick(dt); draw -> fission.hud(); card -> fission.card(); outro -> fission.outro(); remove -> fission.dispose().
import * as THREE from 'three';
import { buildMonster, animateMonster } from './monsterModel.js';
import { attachKaijuModel } from './kaijuModel.js';   /* KAIJU: the newborns in their GLB forms */
import { rToMass, clamp } from './util.js';
import { startMeltdown } from './atomic_kill.js';
import { SDIFF, diffOf } from './story_diff.js';
import { SEA } from './world.js';
import { shoot } from './story_paper.js';
import { openShots } from './story_open.js';

export const BOSS = { ratio: 1.1, downLong: 8, roarCd: 28, introT: 6, names: ['', 'ARMORED', 'OVERHEATING', 'REACTOR EXPOSED'] };
const CSS = `#fis-boss{position:fixed;left:50%;bottom:150px;transform:translateX(-50%);z-index:6;width:min(460px,40vw);text-align:center;pointer-events:none;font:900 13px/1.2 system-ui,sans-serif;letter-spacing:.1em;color:#fff3e0;text-shadow:0 2px 0 #23243a,0 0 8px rgba(0,0,0,.6)}
#fis-boss .hd,#fis-boss .tip{background:rgba(12,8,14,.62);border-radius:7px;padding:3px 9px}#fis-boss .tip{display:inline-block}#fis-boss .hd{display:flex;justify-content:space-between;gap:10px}#fis-boss .hd b{color:#ff8a7a}#fis-boss .hd i{font-style:normal;color:#ffd76a}
#fis-boss .bar{position:relative;height:15px;margin-top:4px;border:3px solid #23243a;border-radius:10px;background:#3b2a3a;overflow:hidden;box-shadow:0 3px 0 #23243a}
#fis-boss .fill{position:absolute;left:0;top:0;bottom:0;background:linear-gradient(#ff7a5a,#c8283a);transition:width .25s}
#fis-boss .seg{position:absolute;top:0;bottom:0;width:3px;background:#23243a}
#fis-boss .tip{margin-top:7px;font-size:14px;color:#c8ffb0;letter-spacing:.06em}#fis-boss .tip.hot{color:#b8ff8a;animation:fisblink .45s infinite alternate}
@keyframes fisblink{from{opacity:1}to{opacity:.35}}body.cine #fis-boss{display:none}@media (max-width:760px){#fis-boss{bottom:auto;top:96px;width:62vw;font-size:10px}#fis-boss .tip{font-size:12px}}`;

const gyOf = (g, x, z) => { let y = SEA; try { y = Math.max(g.ents.groundY(x, z), SEA); } catch (e) { /* none */ } return y; };

export class Fission {
  constructor(g, story) {
    this.g = g; this.story = story; this.t = 0; this.phase = 1; this.downs = 0; this.wasDown = false; this.deadT = 0; this.site = null; this.el = null; this.html = '';
    this.grp = new THREE.Group(); this.grp.name = 'fission'; g.scene.add(this.grp);
    this.setup(); const c = g.cfg.cp, B = this.boss; if (c && B && c.sys.phase > 1) { this.phase = Math.min(3, c.sys.phase | 0); this.downs = this.phase - 1; B.lvl.roar = this.phase - 1; B.cd.roar = 12; B.speedMul *= this.phase > 2 ? 1.1 * 1.06 : 1.1; }   /* CHECKPOINT: the fight goes on in the phase it had reached */
    this.buildActors(); this.warm(); this.ui();
  }
  get boss() { return this._boss || (this._boss = this.g.monsters.find((m) => !m.isPlayer && m.palKey === 'ferrox') || null); }
  /** the hero on the harbour quay facing the sea, FERROX rising out of the water in front of it; abilities for a titan's fight */
  setup() {
    const g = this.g, P = g.player, B = this.boss, W = g.world; if (!P) return;
    const th = W.hth || 0, cr = W.coastR ? W.coastR(th) : 600, ux = Math.cos(th), uz = Math.sin(th);
    let hx = ux * (cr - 70), hz = uz * (cr - 70);
    const hb = g.city && g.city.blocks ? [...g.city.blocks.values()].filter((b) => b.kind === 'harbour') : [];
    if (hb.length) { const b = hb.reduce((m, q) => (Math.hypot(q.cx - ux * cr, q.cz - uz * cr) < Math.hypot(m.cx - ux * cr, m.cz - uz * cr) ? q : m), hb[0]); hx = b.cx + ux * 30; hz = b.cz + uz * 30; }
    P.x = hx; P.z = hz; try { P.y = g.ents.groundY(hx, hz); } catch (e) { /* keep */ } P.vx = P.vz = 0; P.yaw = Math.atan2(ux, uz); P.intro = 0; P.invuln = 1.5; if (P.model && P.model.group) P.model.group.visible = true;
    g.camYaw = P.yaw; g.camCur = null;
    const L = P.lvl; for (const [k, v] of [['roar', 1], ['breath', 2], ['dash', 2], ['stomp', 2], ['whirl', 1], ['regen', 1]]) L[k] = Math.max(L[k] || 0, v); P.cd.roar = 0;
    if (B) {
      const r = Math.hypot(hx, hz) + 12 * B.R; B.x = ux * r; B.z = uz * r; B.yaw = Math.atan2(hx - B.x, hz - B.z); B.intro = BOSS.introT; B.introT = 0; B.y = -2.7 * B.R; B.startPos = { x: B.x, z: B.z };
      B.startMass = B.mass * 0.6;   /* the AI brawls only once it is "fed" (massTarget > 1.3 x startMass) */
      const BL = B.lvl; for (const [k, v] of [['breath', 2], ['dash', 1], ['stomp', 2], ['whirl', 1]]) BL[k] = Math.max(BL[k] || 0, v); BL.roar = 0;
      B.akGuard = () => (this.phase < 3 ? 'Its armor held. Knock it down again to expose the reactor.' : null);
      B.swallowCheck = () => {};   /* the card promises that neither can swallow the other. The size lock below runs after the monsters have moved: in the frame a knock-down blew the hero small, FERROX was 1.12 x its size and took it whole */
      if (B.brain && B.brain.d) B.brain.d = Object.assign({}, B.brain.d, { react: 0.25 });   /* its temper and its skill: js/story_diff.js */
    }
  }
  // ------------------------------------------------------------------ the newborns (model-only actors for the closing scene)
  buildActors() {
    const g = this.g, mk = (key, seed) => { const M = buildMonster(key, seed); M.form = 0; M.group.visible = false; this.grp.add(M.group); attachKaijuModel(M, key, g, [0]); return M; };
    this.ape = { M: mk('gormaul', 811), R0: 0.55, R1: 11, R: 0.55, x: 0, y: 0, z: 0, yaw: 0, st: this.animSt(), pal: 'gormaul' };
    this.rat = { M: mk('skritch', 977), R0: 0.11, R1: 9, R: 0.11, x: 0, y: 0, z: 0, yaw: 0, st: this.animSt(), pal: 'skritch', sink: 0 };
    // zoo enclosure: concrete slab, bars, a roof frame and a sign; the sewer: a manhole lid
    const metal = new THREE.MeshStandardMaterial({ color: 0x5e656c, metalness: 0.6, roughness: 0.45 }), conc = new THREE.MeshStandardMaterial({ color: 0x6f6b62, roughness: 0.95 }), sign = new THREE.MeshStandardMaterial({ color: 0x2f6a3a, roughness: 0.7 }), iron = new THREE.MeshStandardMaterial({ color: 0x2b2a28, metalness: 0.5, roughness: 0.6 });
    const cage = this.cage = new THREE.Group(), W = 7, D = 5, H = 3.2, bar = new THREE.CylinderGeometry(0.05, 0.05, H, 6); cage.visible = false; this.grp.add(cage);
    const slab = new THREE.Mesh(new THREE.BoxGeometry(W + 0.6, 0.3, D + 0.6), conc); slab.position.y = 0.15; cage.add(slab); this.bars = [];
    for (let s = -W / 2; s <= W / 2 + 1e-6; s += 0.5) for (const zz of [-D / 2, D / 2]) { const b = new THREE.Mesh(bar, metal); b.position.set(s, 0.3 + H / 2, zz); cage.add(b); this.bars.push(b); }
    for (let s = -D / 2 + 0.5; s < D / 2 - 1e-6; s += 0.5) for (const xx of [-W / 2, W / 2]) { const b = new THREE.Mesh(bar, metal); b.position.set(xx, 0.3 + H / 2, s); cage.add(b); this.bars.push(b); }
    for (const [w, d, x, z] of [[W, 0.12, 0, -D / 2], [W, 0.12, 0, D / 2], [0.12, D, -W / 2, 0], [0.12, D, W / 2, 0]]) { const r = new THREE.Mesh(new THREE.BoxGeometry(w, 0.12, d), metal); r.position.set(x, 0.3 + H, z); cage.add(r); this.bars.push(r); }
    const sg = new THREE.Mesh(new THREE.BoxGeometry(2.2, 0.7, 0.08), sign); sg.position.set(-W / 2 - 1.6, 2.1, D / 2 + 0.4); cage.add(sg); for (const o of [-0.9, 0.9]) { const p = new THREE.Mesh(new THREE.BoxGeometry(0.08, 2.1, 0.08), metal); p.position.set(-W / 2 - 1.6 + o, 1.05, D / 2 + 0.4); cage.add(p); }
    const lid = this.lid = new THREE.Mesh(new THREE.CylinderGeometry(0.42, 0.42, 0.06, 18), iron); lid.visible = false; this.grp.add(lid);
  }
  animSt() { return { t: 0, phase: Math.random() * 6, stride: 2, speedN: 0, eat: 0, roar: 0, breath: 0, crouch: 0, hit: 0, air: 0, turn: 0, look: 0, tailSwing: 0, charge: 0, R: 1, hurt: 0, down: 0, wind: 0, downSide: 1 }; }
  /** compile the newborns' and props' programs now (a first use in the closing scene would stall a frame) */
  warm() {
    const g = this.g; if (!g.renderer || !g.camera) return; const c = g.camera.position, put = [];
    for (const [o, dx] of [[this.ape.M.group, 0], [this.rat.M.group, 3], [this.cage, 6], [this.lid, 9]]) { put.push([o, o.visible]); o.visible = true; o.position.set(c.x + dx, -500, c.z); }
    { const r = g.renderer, prev = r.getRenderTarget(); try { if (g.composer && g.composer.readBuffer) r.setRenderTarget(g.composer.readBuffer); r.compile(g.scene, g.camera); } catch (e) { /* best effort */ } finally { r.setRenderTarget(prev); } }
    for (const [o, v] of put) o.visible = v;
  }
  ui() {
    if (typeof document === 'undefined') return;
    if (!document.getElementById('fis-css')) { const s = document.createElement('style'); s.id = 'fis-css'; s.textContent = CSS; document.head.appendChild(s); }
    let el = document.getElementById('fis-boss'); if (!el) { el = document.createElement('div'); el.id = 'fis-boss'; document.body.appendChild(el); } el.style.display = ''; this.el = el;
  }
  dispose() {
    if (this.grp.parent) this.grp.parent.remove(this.grp); this.grp.traverse((o) => { if (o.geometry) o.geometry.dispose(); });
    for (const c of [this.ape, this.rat]) if (c && c.M && c.M.dispose) { try { if (c.M.kz) c.M.kz.free(); c.M.dispose(); } catch (e) { /* gone */ } }
    if (this.el) this.el.style.display = 'none';
  }

  // ------------------------------------------------------------------ the fight
  tick(dt) {
    const g = this.g, P = g.player, B = this.boss; this.t += dt; if (!P) return;
    if (P.cdMax.roar > BOSS.roarCd) { P.cdMax.roar = BOSS.roarCd; P.cd.roar = Math.min(P.cd.roar, BOSS.roarCd); }   /* the atomic breath recharges quickly in this chapter */
    if (B && B.alive && !B.meltdown && B.intro <= 0) {
      // size lock: always a little bigger than the hero (no swallowing either way: only the atomic kill ends it)
      const tm = rToMass(BOSS.ratio * P.R); B.massTarget = tm; B.mass += (tm - B.mass) * Math.min(1, 1.5 * dt); if (P.R > B.R * 1.08) B.mass = rToMass(P.R * 1.08); if (B.R > P.R * BOSS.ratio * 1.01) { B.mass = rToMass(P.R * BOSS.ratio); B.R = P.R * BOSS.ratio; }   /* and a ceiling: when the hero is blown small (a direct atomic hit takes most of its bulk) FERROX shrinks with it at once, so it never gets big enough to swallow the downed hero */   /* eases back after a knock-down sheds mass; hard floor: never swallowable (combat_core downSwallow 1.12) */
      /* it does not eat itself well again while the hero is away eating: within a phase it wins back a fifth of its health at most. It was at 100 % again eight seconds after a lost round, so only one perfect round could ever break its armour */
      if (this.capP !== this.phase || B.downed > 0) { this.capP = this.phase; this.cap = 1; } else { this.cap = Math.min(this.cap, B.hp + 0.2); if (B.hp > this.cap) B.hp = this.cap; }
      const br = B.brain; if (br) { br.peaceT = 0; if (br.mode === 'fight') br.fightT0 = g.t; }   /* a boss never walks off to graze */
      const down = B.downed > 0; const vo = this.story && this.story.vo;   /* STORY:voice FERROX's own lines */
      if (vo && vo.ready && !this.lastT) { const l = vo.cut && vo.cut.x3 ? vo.cut.x3.filter((r) => r.voice === 'ferrox') : []; this.lastT = l.length ? l.reduce((a, r) => a + r.dur + 0.32, 0.25) : -1; if (this.lastT > 0) B.akMelt = Math.max(3.6, this.lastT); }   /* its core takes as long to go as its last words take to say */
      if (vo) { if (B.hp < 0.85) vo.event('ferrox:hit'); if (P.nukeT > 0 && this.phase >= 3) vo.event('ferrox:charge'); }
      if (down && !this.wasDown) { this.wasDown = true; this.downs++; this.onDown(); } else if (!down && this.wasDown) { this.wasDown = false; this.onUp(); }
      if (this.phase >= 3 && (this.glowT = (this.glowT || 0) - dt) <= 0) { this.glowT = 0.14; const c = B.chest, k = 0.5 + 0.5 * Math.sin(this.t * 5); g.fx.glow(c.x, c.y, c.z, B.R * (0.7 + 0.5 * k), 0.16, down ? 0xb8ff9a : 0xff5a3a, 1.2 + k); if (down) g.fx.sparks(c.x, c.y, c.z, Math.min(3, B.R * 0.2), 3, 0xb8ff9a); }
    }
    this.falls(P, B);
    if (B && B.dead === 'meltdown' && !this.deadT) { this.deadT = this.t; const vo = this.story && this.story.vo; if (vo) { vo.q.length = 0; vo.goal(1); } }   /* STORY:voice "FERROX destroyed. The reactor has other plans." as the reactor goes */
    if (B && B.meltdown && !this.site) { this.site = { x: B.x, z: B.z }; const vo = this.story && this.story.vo; if (vo) vo.sayCut('x3', 'ferrox'); }   /* STORY:voice its last words */
    this.bar();
  }
  /** the hero may be knocked down only so often (js/story_diff.js): the last time the machine stands over it and burns its core out */
  falls(P, B) {
    const on = P.downed > 0; if (on === !!this.pDown) return; this.pDown = on; if (!on || !B || !B.alive || B.meltdown || P.meltdown) return; const g = this.g, n = this.left = this.maxFalls() - (this.fell = (this.fell || 0) + 1);
    if (n <= 0) { startMeltdown(g, P, B); P.deathMsg = 'FERROX knocked you down once too often and burned your core out.'; } else if (g.hud && g.hud.toast) g.hud.toast(n === 1 ? 'THE NEXT FALL IS YOUR LAST' : `${n} FALLS LEFT`, 'Break off and eat to heal. It finishes what stays on the ground', 'hurt');
  }
  maxFalls() { return SDIFF[diffOf(this.g.cfg.sdiff)].boss.falls; }
  onDown() {
    const g = this.g, B = this.boss, vo = this.story && this.story.vo; if (vo) { vo.event('ferrox:down'); if (this.phase >= 3) vo.event('rivaldown'); }   /* STORY:voice */
    if (this.phase >= 3) { B.downed = Math.max(B.downed, BOSS.downLong); B.stun = Math.max(B.stun, 1); if (g.hud && g.hud.toast) g.hud.toast('REACTOR EXPOSED', 'It is down. Charge your atomic breath and hit it!', 'tier'); g.fx.ring(B.x, B.y + 0.4 * B.R, B.z, B.R * 5, 0xb8ff9a, 1.2); if (g.audio) g.audio.play('levelup', null, null, 0.6); }
    else if (g.hud && g.hud.toast) g.hud.toast('FERROX IS DOWN', this.phase === 1 ? 'Its armor is breaking. It will get back up.' : 'One more knock-down exposes the reactor.', 'tier');
  }
  onUp() {
    const B = this.boss, vo = this.story && this.story.vo; if (this.phase >= 3) { if (vo) vo.event('ferrox:up'); return; } this.phase++; if (vo) vo.event(this.phase === 2 ? 'ferrox:phase2' : 'ferrox:phase3');   /* STORY:voice */
    if (this.phase === 2) { B.lvl.roar = 1; B.cd.roar = 7; B.speedMul *= 1.1; this.beat('OVERHEATING', 'Its armor is cracking. Now it charges its own atomic breath.'); }
    else { B.lvl.roar = 2; B.speedMul *= 1.06; this.beat('REACTOR EXPOSED', 'Knock it down once more, then hit it with your atomic breath.'); }
  }
  /** a short phase beat: slow motion on FERROX as it gets up and roars */
  beat(title, sub) {
    const g = this.g, B = this.boss, P = g.player; if (!g.cine || g.cine.active || !B) { if (g.hud && g.hud.toast) g.hud.toast(title, sub, 'tier'); return; }
    g.cine.play({ id: 'fission-phase', letterbox: true, skippable: true, skipAfter: 0.3, shots: [{ dur: 2.8, timeScale: 0.35, ease: 'sine',
      occlude: false, cam: { from: { at: 'boss', orbit: [0.55, 5.6, 2.8], look: { at: 'boss', off: [0, 1.0, 0] }, fov: 46 }, to: { at: 'boss', orbit: [0.3, 4.6, 2.2], look: { at: 'boss', off: [0, 1.2, 0] }, fov: 44 } },
      on: [{ t: 0.1, do: 'roar', who: 'boss' }, { t: 0.1, do: 'ring', who: 'boss', size: 5, col: this.phase >= 3 ? 0xb8ff9a : 0xff5a3a }, { t: 0.25, do: 'card', title, sub: 'FERROX · PHASE ' + this.phase, dur: 2.2, style: 'defeat' }, { t: 1.2, do: 'caption', text: sub, dur: 1.6 }] }] }, { actors: { boss: B, hero: P } });
  }
  /** boss health: one third per phase */
  health() { const B = this.boss; if (!B) return 0; if (!B.alive) return 0; return clamp((3 - this.phase + (B.downed > 0 ? 0 : B.hp)) / 3, 0, 1); }
  bar() {
    const el = this.el, B = this.boss, P = this.g.player; if (!el || !B) return;
    let tip = '', hot = false;
    if (!B.alive || B.meltdown) { tip = B.meltdown ? 'MELTDOWN · GET CLEAR' : ''; hot = !!B.meltdown; }
    else if (B.intro > 0) tip = '';
    else if (this.phase >= 3 && B.downed > 0) { hot = true; tip = P.nukeT > 0 ? '☢ CHARGING · HOLD STEADY, FACE IT' : P.cd.roar <= 0 ? `☢ IT IS DOWN · ATOMIC BREATH NOW [Q] · ${Math.ceil(B.downed)} s` : `☢ ATOMIC BREATH RECHARGING · ${Math.ceil(P.cd.roar)} s`; }
    else if (this.phase >= 3) tip = 'Knock it down, then ☢ atomic breath [Q]';
    else tip = this.phase === 1 ? 'Knock it down to break its armor' : 'Knock it down again';
    const v = Math.round(this.health() * 1000) / 10, name = B.meltdown || !B.alive ? 'CRITICAL' : BOSS.names[this.phase];
    const html = `<div class="hd"><b>FERROX · ENGINE OF RUIN</b><i>${name}</i></div><div class="bar"><div class="fill" style="width:${v}%"></div><div class="seg" style="left:33.3%"></div><div class="seg" style="left:66.6%"></div></div>${tip ? `<div class="tip${hot ? ' hot' : ''}">${tip}</div>` : ''}`;
    if (html !== this.html) { this.html = html; el.innerHTML = html; }
  }
  /** story panel extra line */
  hud() { const B = this.boss; if (!B) return ''; const P = this.g.player, r = P && P.lvl.roar ? (P.cd.roar > 0 ? `${Math.ceil(P.cd.roar)} s` : 'READY') : '-'; return `<div class="g" style="margin-top:7px"><i>☢</i><span>Atomic breath</span><b>${r}</b></div><div class="g"><i>✖</i><span>Falls left</span><b>${Math.max(0, this.maxFalls() - (this.fell || 0))}</b></div>`; }
  /** the goals (story.js) */
  armourGoal() { const n = Math.min(2, this.phase - 1); return { ok: this.phase >= 3, txt: `${n}/2` }; }
  killGoal() { const ok = !!this.deadT && this.t - this.deadT > 4.2;   /* long enough for the narrator's line over the blast */ return { ok, txt: ok ? '' : this.boss && this.boss.meltdown ? 'critical' : '' }; }

  // ------------------------------------------------------------------ scenes
  /** FERROX waits under the water until its shot begins */
  hush() { const B = this.boss; if (B && B.alive) { B.intro = BOSS.introT; B.introT = 0; B.y = -2.7 * B.R; if (B.applyTransform) B.applyTransform(); } }
  card() {
    const O = openShots(this.story); if (O) return this.story.cardOf(O);
    const g = this.g, ch = this.story.ch, P = g.player, B = this.boss; if (!g.cine) return null;
    const bossA = () => ({ x: B ? B.x : P.x, y: B ? Math.max(B.y, SEA - 0.6 * B.R) : P.y, z: B ? B.z : P.z, R: B ? B.R : P.R, yaw: B ? B.yaw : 0 });
    const since = this.story.carry ? this.story.carry.since() : '', sd = since ? 6.6 : 3.4;
    const shots = [
      { dur: sd, blend: 0.6, ease: 'sine', timeScale: 0.6, cam: { from: { at: 'hero', orbit: [0.9, 7, 2.6], look: { at: 'hero', off: [0, 0.6, 0] }, fov: 46 }, to: { at: 'hero', orbit: [0.35, 5, 1.6], look: { at: 'hero', off: [0, 0.6, 0] }, fov: 44 } },
        on: [{ t: 0.2, do: 'card', title: ch.title, sub: `CHAPTER ${ch.n} · ${ch.act.split('·')[1].trim()}`, dur: 2.6, style: 'time' }, ...(since ? [{ t: 0.8, do: 'caption', text: since, dur: 5.6 }] : [])] },
      { dur: 5.2, ease: 'sine', timeScale: 1, occlude: false, cam: { from: { at: bossA, orbit: [0.35, 6, 0.5], look: { at: bossA, off: [0, 1.0, 0] }, fov: 40 }, to: { at: bossA, orbit: [0.2, 4.6, 0.8], look: { at: bossA, off: [0, 1.7, 0] }, fov: 44 } },
        on: [{ t: 0.2, do: 'caption', text: 'Something is coming up the harbor.', dur: 2 }, { t: 2.6, do: 'card', title: 'FERROX', sub: 'ENGINE OF RUIN', dur: 2.4, style: 'defeat' }] },
      { dur: 4, blend: 0.8, ease: 'sine', occlude: false, cam: { at: 'hero', orbit: [Math.PI * 0.82, 3.4, 1.6], look: { at: bossA, off: [0, 1.4, 0] }, fov: 50 }, on: [{ t: 0.2, do: 'caption', text: ch.tip, dur: 3.6 }] },
    ];
    if (this.story.carry) this.story.carry.hold(true); this.story.holdRivals(); const over = () => this.story.introOver();   /* played again: nobody eats while it runs, as the first time */
    const pr = g.cine.play({ id: 'story-card', letterbox: true, skippable: true, skipAfter: 0.4, shots }, { actors: { hero: P, boss: bossA } }); if (pr && pr.then) pr.then(over, over); else over(); if (this.story.carry) this.story.carry.strip(pr); return pr;
  }
  /** where the newborns appear: a park block between the blast and the city centre (the zoo), and a street crossing (the sewer) */
  places() {
    const g = this.g, P = g.player, B = this.boss, s = this.site || (B ? { x: B.x, z: B.z } : { x: P.x, z: P.z }), C = g.city, cx = C && C.center ? C.center.x : 0, cz = C && C.center ? C.center.z : 0;
    let ix = cx - s.x, iz = cz - s.z; const il = Math.hypot(ix, iz) || 1; ix /= il; iz /= il;
    const blocks = C && C.blocks ? [...C.blocks.values()] : [], at = (f, side) => ({ x: s.x + ix * il * f - iz * side, z: s.z + iz * il * f + ix * side });
    const near = (list, p, key) => list.reduce((m, q) => { const d = Math.hypot(key(q).x - p.x, key(q).z - p.z); return d < m.d ? { q, d } : m; }, { q: null, d: 1e18 }).q;
    const zp = at(0.55, 120), park = near(blocks.filter((b) => b.kind === 'park'), zp, (b) => ({ x: b.cx, z: b.cz })) || near(blocks, zp, (b) => ({ x: b.cx, z: b.cz }));
    const zoo = park ? { x: park.cx, z: park.cz } : zp;
    const sp = at(0.6, -160), node = C && C.nodeList ? near(C.nodeList.filter((n) => n.adj.length >= 3 && Math.hypot(n.x - zoo.x, n.z - zoo.z) > 150), sp, (n) => n) : null;
    const sewer = node ? { x: node.x, z: node.z } : sp;
    /* it comes up looking down a street, and the camera stands in that street: from between the houses only a roof was to be seen */
    sewer.yaw = Math.atan2(s.x - sewer.x, s.z - sewer.z); if (node) { let bd = 9; for (const q of node.adj) { if (Math.hypot(q.x - node.x, q.z - node.z) < 60) continue; const a = Math.atan2(q.x - node.x, q.z - node.z), d = Math.abs(Math.atan2(Math.sin(a - sewer.yaw), Math.cos(a - sewer.yaw))); if (d < bd) { bd = d; sewer.dir = a; } } if (sewer.dir !== undefined) sewer.yaw = sewer.dir; }
    return { s, ix, iz, il, zoo, sewer, cx, cz };
  }
  /** a newborn: grows from R0 to R1 as u goes 0 -> 1 (exponential, so every doubling takes the same time) */
  growTo(c, u) { c.R = c.R0 * Math.pow(c.R1 / c.R0, clamp(u, 0, 1)); }
  animC(c, dt) {
    if (!c.M.group.visible) return; const st = c.st; st.t += dt; st.R = c.R; st.roar = clamp(c.roarT || 0, 0, 1); c.roarT = Math.max(0, (c.roarT || 0) - dt);
    st.speedN = 0; try { animateMonster(c.M, st, Math.max(1e-4, dt)); } catch (e) { /* pose stays */ } c.M.flash = Math.min(c.M.flash || 0, 0.3);   /* each new form flashes; keep the hide's colours readable while it races through them */
    const g = c.M.group; g.position.set(c.x, c.y - (c.sink || 0) * c.R, c.z); g.rotation.set(0, c.yaw, 0); g.scale.setScalar(c.R);
  }
  roarC(c, vol = 1) { c.roarT = 1.6; const a = this.g.audio; if (a) a.play('roar', c.x, c.z, vol, c.R, { palKey: c.pal }); this.g.fx.ring(c.x, c.y + 0.3 * c.R, c.z, c.R * 4, c.pal === 'gormaul' ? 0xff9a3a : 0x9a8aff, 1); }
  /** game.end (victory) -> the reactor blast spreads over the city; in the fallout GORMAUL and SKRITCH are born */
  outro() {
    const g = this.g, P = g.player, ch = this.story.ch; if (!g.cine || !P) return null;
    const L = this.places(), { s, ix, iz, il } = L, A = this.ape, R = this.rat, fall = 0x9fff7a;
    for (const c of [A, R]) if (c.M.kz) c.M.kz.want([1, 2]);   /* KAIJU: the forms they race through, loading while the blast spreads */
    const spread = (f, rad) => () => { const x = s.x + ix * il * f, z = s.z + iz * il * f, y = gyOf(g, x, z); try { if (g.nukes) g.nukes.spawn(x, y, z, rad, P, rad * 0.3); if (g.audio && g.audio.nukeBoom) g.audio.nukeBoom(x, z, rad); g.fx.addShake(0.8); } catch (e) { console.error('fission spread', e); } };
    // the newborns' places
    A.x = L.zoo.x; A.z = L.zoo.z; A.y = gyOf(g, A.x, A.z) + 0.3; A.yaw = Math.atan2(s.x - A.x, s.z - A.z); A.R = A.R0; A.M.form = 0;
    R.x = L.sewer.x; R.z = L.sewer.z; R.y = gyOf(g, R.x, R.z); R.yaw = L.sewer.yaw; R.R = R.R0; R.sink = 1.2; R.M.form = 0;
    this.cage.position.set(A.x, A.y - 0.3, A.z); this.cage.rotation.y = A.yaw; this.lid.position.set(R.x, R.y + 0.03, R.z); this.lid.rotation.set(0, 0, 0);
    const apeA = () => ({ x: A.x, y: A.y, z: A.z, R: Math.max(A.R, 0.8), yaw: A.yaw }), ratA = () => ({ x: R.x, y: R.y, z: R.z, R: Math.max(R.R, 0.3), yaw: R.yaw });
    const wide = { at: [s.x - ix * 420 + iz * 120, gyOf(g, s.x, s.z) + 120, s.z - iz * 420 - ix * 120], off: [0, 0, 0], world: true, R: 1, look: [s.x + ix * il * 0.35, 150, s.z + iz * il * 0.35], fov: 62 };
    const wide2 = Object.assign({}, wide, { at: [s.x - ix * 500 - iz * 160, gyOf(g, s.x, s.z) + 160, s.z - iz * 500 + ix * 160], fov: 64 });
    const pr = P.R, faceIn = Math.atan2(ix, iz), heroK = (back, side, up) => ({ at: [P.x - ix * back * pr - iz * side * pr, P.y + up * pr, P.z - iz * back * pr + ix * side * pr], off: [0, 0, 0], world: true, R: 1, look: [P.x + ix * 4 * pr, P.y + 0.9 * pr, P.z + iz * 4 * pr], fov: 56 });
    const away = (s.x - P.x) * -iz + (s.z - P.z) * ix > 0 ? -1 : 1;   /* the last shot stands on the side where the wreck does not lie: it filled the picture */
    let clock = 0; const self = this, anim = (rdt) => { clock += rdt; self.animC(A, rdt); self.animC(R, rdt); };
    const falloutRain = (c, n) => { for (let i = 0; i < n; i++) { const a = Math.random() * 6.283, r = Math.random() * 8 * Math.max(1, c.R); g.fx.glow(c.x + Math.cos(a) * r, c.y + (2 + Math.random() * 8) * Math.max(1, c.R), c.z + Math.sin(a) * r, 0.6 * Math.max(1, c.R), 0.5, fall, 1.4); } };
    const burst = () => { for (const b of this.bars) b.visible = false; g.fx.burstDebris(A.x, A.y + 1.5, A.z, 2, 12, [0x5e656c, 0x9a968c, 0x444444], 6); g.sfx('crash', A.x, A.z, 1, 2); };
    /* STORY:voice with the scene's nine narrator lines recorded they are its captions: the blasts, the cloud, the zoo and the sewer each come with the line that names them */
    const vo = this.story && this.story.vo, N0 = vo && vo.caps('x3'), N = N0 && N0.length >= 9 ? N0 : null, done = { do: 'card', title: 'CHAPTER COMPLETE', sub: ch.title, dur: 2.4, style: 'victory', pos: 'low', hold: 0.5 };
    const V1 = N ? vo.seq(Math.max(0.4, vo.busy() + 0.3), [N[0], N[1], { do: 'fn', fn: spread(0.4, 130), dt: 0.3 }, { do: 'fn', fn: spread(0.8, 130), dt: 2.1 }, N[2], { do: 'fade', to: '#7dff6a', alpha: 0.2, dur: 1.6, dt: 0.6 }, N[3]]) : null;
    const V2 = N ? vo.seq(0.3, [N[4]]) : null, V3 = N ? vo.seq(0.3, [N[5]]) : null, V4 = N ? vo.seq(0.4, [N[6], N[7], done, N[8]]) : null;
    const shots = [
      { dur: V1 ? Math.max(6, V1.end + 0.2) : 6, ease: 'sine', occlude: false, timeScale: 0.8, cam: { from: wide, to: wide2 }, tick: (c, u, rdt) => anim(rdt),
        on: [{ t: 0, do: 'fade', to: 'none', dur: 0.4 }, ...(V1 ? V1.on : [{ t: 0.3, do: 'caption', text: 'Its reactor breached.', dur: 2 }, { t: 0.6, do: 'fn', fn: spread(0.4, 130) }, { t: 2.4, do: 'fn', fn: spread(0.8, 130) },
          { t: 3.0, do: 'caption', text: 'The fallout drifted over the city.', dur: 2.6 }, { t: 3.6, do: 'fade', to: '#7dff6a', alpha: 0.2, dur: 1.6 }])] },
      { dur: 7.5, ease: 'sine', timeScale: 1, cam: { from: { at: apeA, orbit: [0.55, 6, 1.6], look: { at: apeA, off: [0, 0.9, 0] }, fov: 46, follow: true }, to: { at: apeA, orbit: [0.3, 5.8, 1.0], look: { at: apeA, off: [0, 1.45, 0] }, fov: 48, follow: true } },
        tick: (c, u, rdt) => { anim(rdt); const T = u * 7.5; if (T > 1 && T < 6 && Math.random() < 0.5) falloutRain(A, 2); if (T > 1.8) { const was = A.R; self.growTo(A, (T - 1.8) / 3.6); if (was < 1.7 && A.R >= 1.7) burst(); if (Math.random() < 0.3 && A.R > was) g.fx.glow(A.x, A.y + A.R, A.z, A.R * 2, 0.3, fall, 1.6); } },
        on: [{ t: 0, do: 'fn', fn: () => { A.M.group.visible = true; this.cage.visible = true; for (const b of this.bars) b.visible = true; } }, { t: 0, do: 'fade', to: 'none', dur: 1 }, ...(V2 ? V2.on : [{ t: 0.3, do: 'caption', text: 'THE CITY ZOO', dur: 1.8 }]),
          { t: 1.6, do: 'fn', fn: () => { if (g.audio) g.audio.play('grow', A.x, A.z, 1, 2); } }, { t: 3.8, do: 'fn', fn: () => this.roarC(A, 0.8) }, { t: 5.2, do: 'fn', fn: () => this.roarC(A, 1) }, { t: 5.2, do: 'card', title: 'GORMAUL', sub: 'BORN IN THE FALLOUT', dur: 2.2, style: 'time', pos: 'low' }] },
      { dur: 7.5, ease: 'sine', timeScale: 1, cam: { from: { at: ratA, orbit: [0.4, 7, 1.4], look: { at: ratA, off: [0, 0.6, 0] }, fov: 46, follow: true }, to: { at: ratA, orbit: [0.07, 6.2, 0.9], look: { at: ratA, off: [0, 1.25, 0] }, fov: 50, follow: true } },
        tick: (c, u, rdt) => { anim(rdt); const T = u * 7.5; R.sink = T < 0.8 ? 1.2 : Math.max(0, 1.2 * (1 - (T - 0.8) / 0.8)); if (T > 0.8 && !self.lidOff) { self.lidOff = true; self.lid.position.x += 0.7; self.lid.rotation.z = 0.5; g.sfx('crash', R.x, R.z, 0.4, 0.5); }
          if (Math.random() < 0.3) g.fx.smoke(R.x, R.y + 0.2, R.z, Math.max(0.6, R.R), 1, 0x8a9a88); if (T > 1 && T < 6 && Math.random() < 0.5) falloutRain(R, 2); if (T > 1.9) { const was = R.R; self.growTo(R, (T - 1.9) / 3.5); if (Math.random() < 0.3 && R.R > was) g.fx.glow(R.x, R.y + R.R, R.z, R.R * 2, 0.3, fall, 1.6); } },
        on: [{ t: 0, do: 'fn', fn: () => { R.M.group.visible = true; this.lid.visible = true; } }, ...(V3 ? V3.on : [{ t: 0.3, do: 'caption', text: 'BENEATH THE STREETS', dur: 1.8 }]), { t: 1.8, do: 'fn', fn: () => { if (g.audio) g.audio.play('grow', R.x, R.z, 1, 2); } },
          { t: 3.9, do: 'fn', fn: () => this.roarC(R, 0.8) }, { t: 5.2, do: 'fn', fn: () => this.roarC(R, 1) }, { t: 5.2, do: 'card', title: 'SKRITCH', sub: 'BORN IN THE FALLOUT', dur: 2.2, style: 'time', pos: 'low' }] },
      { dur: V4 ? Math.max(6, V4.end + 0.2) : 6, ease: 'sine', occlude: false, timeScale: 0.7, cam: { from: heroK(5, 1.6 * away, 3.4), to: heroK(6.2, 2.4 * away, 4.2) }, tick: (c, u, rdt) => anim(rdt),
        on: [{ t: 0, do: 'fade', to: 'none', dur: 0.6 }, { t: 0, do: 'fn', fn: () => { P.yaw = faceIn; P.faceYaw = faceIn; P.in.x = P.in.z = 0; } }, { t: 0.3, do: 'fn', fn: () => { this.growTo(A, 1); this.growTo(R, 1); this.roarC(A, 0.7); } }, { t: 0.9, do: 'fn', fn: () => this.roarC(R, 0.7) }, { t: 1.6, do: 'roar', who: 'hero' }, { t: 2.2, do: 'fn', fn: () => shoot(g) },
          ...(V4 ? V4.on : [{ t: 2.0, do: 'card', title: 'CHAPTER COMPLETE', sub: ch.title, dur: 2.4, style: 'victory' }, { t: 4.2, do: 'caption', text: ch.done || '', dur: 1.8 }])] },
    ];
    const end = () => { this.growTo(A, 1); this.growTo(R, 1); R.sink = 0; for (const b of this.bars) b.visible = false; A.M.group.visible = R.M.group.visible = true; this.animC(A, 0.016); this.animC(R, 0.016); };
    return g.cine.play({ id: 'fission-outro', letterbox: true, skippable: true, skipAfter: 0.6, shots, onEnd: end }, { actors: { hero: P, ape: apeA, rat: ratA } });
  }
}
