// Eating rivals under water, the rivals' Atomic Breath and the winner's beam (js/monster.js swallowCheck / wetReach / roarHeld, js/swim.js Swimmer.snap, js/kaijuAnim.js skyPose,
// js/endings.js SkyBeam). Free Play in the isles (deep water at any size) and Free Play in the city:
//  1. EAT: a dived hero swallows a much smaller dived rival by swimming into it; not one far below or above it; a dived rival is not eaten by a hero floating high over it.
//  2. BITE: a dived hero deep down bites a dived rival its own size in front of it (health falls; no lunge); a knocked-down one is swallowed.
//  3. AI: a far bigger dived rival swallows the dived hero, too (fair both ways); chapter 7's own swimmers (not free) stay safe.
//  4. BREATH: a rival that has eaten and grown enough does not own the Atomic Breath when fighting opens, nor before the hero does; it gets it later, with a wait before the first shot.
//  6. START: after the entrance of a new game a floating hatchling sinks to its level without a plunge, and the lens stays above the water (the mix is not muffled).
//  5. WIN: before the beam fires the open mouth points at the sky (over 80 degrees), the beam starts at the throat and follows the mouth's axis; afterwards the head comes down again.
// Usage: node tools/test/wet_fight.js   (V=1 also prints the passes)
const H = require('./h.js');
(async () => {
  const t = await H.start({ title: false, device: 'desktop', viewport: { width: 320, height: 180 } }); const pg = t.page; let ok = true, np = 0;
  const ck = (c, m, d) => { if (c) { np++; if (process.env.V) console.log('PASS', m, d === undefined ? '' : JSON.stringify(d)); } else { ok = false; console.log('FAIL', m, d === undefined ? '' : JSON.stringify(d)); } };
  try {
    await t.load('?seed=7&q=low'); await t.manual();
    const r = await pg.evaluate(async () => {
      const U = await import('./js/util.js'), MM = await import('./js/monster.js'), g = window.__dm, out = {};
      const build = async (tier) => {
        await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: 1.4, growth: 1, hero: 'deepmaw', rivals: [{ pal: 'gormaul', diff: 'easy' }, { pal: 'skritch', diff: 'easy' }], reach: 'cosmos', startTier: tier }, () => {});
        g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false; for (let i = 0; i < 500 && g.monsters.some((m) => m.intro > 0); i++) g.step(1 / 30); g.elapsed = 1e4;
      };
      await build(1); const W = g.world, P = g.player, F = g.monsters.find((m) => m !== P && m.palKey === 'gormaul'), S = g.monsters.find((m) => m.palKey === 'skritch');
      const set = (m, R) => { m.mass = U.rToMass(R); m.massTarget = m.mass; m.R = R; m.peakR = R; m.growth = 0; m.hp = 1; };
      const R = 2.5; let b = null; for (let rr = 0; rr < 900 * R && !b; rr += R) for (let i = 0; i < 24; i++) { const a = i / 24 * 6.283, x = P.x + Math.cos(a) * rr, z = P.z + Math.sin(a) * rr; if (Math.hypot(x, z) > (W.limit || 1085) * 0.9) continue; let k = true; for (let j = -2; j <= 2 && k; j++) k = W.heightAt(x, z + j * 5 * R) < -16 * R; if (k) { b = { x, z }; break; } }
      if (!b) return { err: 'no deep water' };
      for (const m of [F, S]) m.brain = null; const park = (m) => { m.x = b.x + 400 * R; m.z = b.z; m.y = -R; };
      const put = (m, dx, y, dz, dive) => { m.x = b.x + dx; m.z = b.z + dz; m.y = y; m.vx = m.vz = 0; m.yaw = 0; m.invuln = 0; m.stun = 0; m.swim.dive = dive; m.swim.netY = dive ? y : null; m.swim.vyS = 0; };
      const st = (n, f) => { for (let i = 0; i < n; i++) { for (const m of [F, S]) { m.in.x = m.in.z = 0; m.in.bite = false; } g.keys = {}; if (f) f(i); g.step(1 / 30); } };
      const D = -8 * R; park(S);
      // 1. far below / over: no; then into it: yes
      set(P, R); set(F, R * 0.5); put(P, 0, D, 0, true); put(F, 0, D - 4 * R, 1.2 * R, true); st(12, () => { P.swim.netY = D; F.swim.netY = D - 4 * R; }); out.subm = [P.subm, F.subm]; out.below = F.alive;
      put(P, 0, P.swim.ySurf(R), 0, false); put(F, 0, D, 0.5 * R, true); st(12); out.over = [F.alive, P.subm, F.subm];
      // 2. bite at depth, own size
      set(P, R); set(F, R); put(P, 0, D, 0, true); put(F, 0, D, 2.0 * R, true); st(8, () => { P.swim.netY = D; F.swim.netY = D; F.z = b.z + 2.0 * R; }); const h0 = F.hp, l0 = P.swim.lungeN; P.cd.bite = 0; P.in.bite = true; let bn = 0; st(140 /* a titan here (tier 1): wind-up, hauls, then the piece comes off (round 33: slow at this size) */, () => { F.swim.netY = D; P.swim.netY = D; if (F.hp >= h0) bn++; }); out.bite = { h0, h1: +F.hp.toFixed(3), s: +(bn / 30).toFixed(1), lunges: P.swim.lungeN - l0, sub: [P.subm, F.subm] };
      // 1b. swim into it
      set(P, R); set(F, R * 0.5); put(P, 0, D, 0, true); put(F, 0, D, 4 * R, true); let n = 0; st(90, () => { P.swim.netY = D; F.swim.netY = D; g.camYaw = 0; g.keys = F.alive ? { KeyW: true } : {}; if (F.alive) n++; }); out.eat = { alive: F.alive, frames: n, kills: P.kills, anims: g.swallowAnims.length, ended: g.ended };
      // 3. the hero is eaten by a giant that dived after it
      set(P, R); set(S, 2 * R); put(P, 0, D, 0, true); put(S, 0, D, -1.0 * R, true); P.kx = P.kz = 0; st(6, () => { P.invuln = 0; P.swim.netY = D; S.swim.netY = D; }); out.heroEaten = !P.alive;
      // 3b. a swimmer that is not free (chapter 7)
      await build(1); const P2 = g.player, F2 = g.monsters.find((m) => m !== P2); F2.brain = null; for (const m of g.monsters) if (m !== P2 && m !== F2) { m.brain = null; m.x += 900; } set(P2, 5); set(F2, 2); F2.x = P2.x + 1; F2.z = P2.z; F2.y = P2.y; F2.subm = true; F2.swim = F2.swim || {}; const fr = F2.swim.free; F2.swim.free = false; P2.swallowCheck(); out.ch7 = F2.alive; F2.swim.free = fr;
      // 4. the breath
      await build(0); { const P0 = g.player; out.start = { cam: 99, sub: 0, y0: +(P0.y / P0.R).toFixed(2), lo: 9 /* the lowest point under its float level, radii; the swell is worth about 0.4 */, on: P0.swim.on }; for (let i = 0; i < 90; i++) { g.keys = {}; P0.invuln = 5; g.step(1 / 30); out.start.cam = Math.min(out.start.cam, g.camera.position.y); out.start.lo = Math.min(out.start.lo, (P0.y - P0.swim.ySurf(P0.R)) / P0.R); if (P0.subm) out.start.sub++; } out.start.on = P0.swim.on; out.start.end = +(P0.y / P0.R).toFixed(2); }   /* the first three seconds after the entrance, a hatchling afloat */
      const P3 = g.player, A = g.monsters.find((m) => m !== P3); set(P3, 30); set(A, 40); for (const m of g.monsters) { m.x += m === P3 ? 0 : 500; } A.cnt.life = 5000; const open = MM.showdownTime(g); const at = (e) => { g.elapsed = e; A.lastVerbT = A.lastUnlockT = -1e9; A.unlockAbility('roar'); return A.lvl.roar; };
      out.breath = { open, atOpen: at(open + 1), at119: at(open + 119), noHero: at(open + 200) }; P3.cnt.life = 5000; P3.lastVerbT = P3.lastUnlockT = -1e9; g.elapsed = open + 210; P3.unlockAbility('roar'); out.breath.hero = P3.lvl.roar; out.breath.soon = at(open + 240); out.breath.later = at(open + 275); out.breath.cd = +A.cd.roar.toFixed(1);
      const A2 = g.monsters.find((m) => m !== P3 && m !== A); set(A2, 40); A2.cnt.life = 5000; P3.lvl.roar = 0; g.elapsed = open + 421; A2.lastVerbT = A2.lastUnlockT = -1e9; A2.unlockAbility('roar'); out.breath.max = A2.lvl.roar;
      return out;
    });
    if (r.err) ck(false, r.err); else {
      ck(r.subm[0] && r.subm[1], 'both dived', r.subm); ck(r.below, 'a rival 4 radii below is out of reach'); ck(r.over[0] && !r.over[1] && r.over[2], 'a hero afloat does not eat a rival 8 radii down', r.over);
      ck(r.bite.h1 < r.bite.h0 - 0.01 && r.bite.lunges === 0 && r.bite.sub[0], 'a bite at depth hurts the rival in front, without a lunge', r.bite); ck(!r.eat.alive && r.eat.kills > 0 && r.eat.frames > 2, 'a dived hero swallows a dived rival by swimming into it', r.eat);
      ck(r.heroEaten, 'a giant that dives after the hero can swallow it'); ck(r.ch7, "chapter 7's own swimmers stay safe under the surface");
      ck(r.start.on && r.start.cam > 0.1 && r.start.sub === 0 && r.start.lo > -0.5, 'a new game: after the entrance the hatchling settles to its float level, no plunge, the lens stays over the water', r.start);
      const b = r.breath; ck(!b.atOpen && !b.at119, 'no Atomic Breath for a rival when fighting opens, nor for two minutes after', b); ck(!b.noHero && b.hero === 1 && !b.soon, 'nor before the hero has had its own for a while', b); ck(b.later === 1 && b.cd > 25, 'then it gets it, and has to build up the first shot', b); ck(b.max === 1, 'a hero who never earns it does not hold it back for ever', b);
    }
    // 5. the winner's beam, every species
    for (const hero of (process.env.HERO || 'deepmaw,ferrox,gormaul,skritch').split(',')) {
      const w = await pg.evaluate(async (hero) => {
        const U = await import('./js/util.js'), g = window.__dm; await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: false, startR: 12, growth: 1, hero, rivals: [{ pal: hero === 'gormaul' ? 'skritch' : 'gormaul', diff: 'easy' }], reach: 'city', startTier: 0 }, () => {});
        g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false; for (let i = 0; i < 500 && g.monsters.some((m) => m.intro > 0); i++) g.step(1 / 30); g.elapsed = 1e4; const P = g.player, F = g.monsters.find((m) => m !== P); F.brain = null;
        const set = (m, R) => { m.mass = U.rToMass(R); m.massTarget = m.mass; m.R = R; m.peakR = R; m.growth = 0; m.startMass = Math.min(m.startMass, m.mass); /* else a rival that breaks free springs back to its size at the start, too big to swallow */ }; for (let i = 0; i < 40 && !(P.model.kz && P.model.kz.cur); i++) { g.step(1 / 30); await new Promise((q) => setTimeout(q, 100)); }
        set(P, 12); set(F, 5); let nSw = 0; for (let i = 0; i < 260 /* it is held for about a second first and may break free once: then it is safe for 3.5 s and held again, 5.7 s in all */ && F.alive; i++) { nSw++; F.x = P.x + 8; F.z = P.z; F.y = P.y; g.step(1 / 30); }
        const o = { kz: !!(P.model.kz && P.model.kz.cur), dead: !F.alive, nSw, fire: null, off: 0, tilt: 0 }; const v = P.mouthPos.clone();
        for (let i = 0; i < 260; i++) { g.step(1 / 30); const B = g.endings.fxs.find((x) => x.core), S = P.model.sky; if (!B || !S) continue; const a = Math.atan2(S.d.y, S.d.z) * 57.3; if (o.fire === null) o.fire = +a.toFixed(1); if (B.t > 0.2 && B.t < 2) { B.update(0); P.model.group.updateMatrixWorld(true); v.copy(S.p).applyMatrix4(P.model.group.matrixWorld); o.off = Math.max(o.off, v.distanceTo(B.core.position) / P.R); v.set(0, 1, 0).applyQuaternion(B.core.quaternion); o.tilt = Math.max(o.tilt, Math.acos(Math.min(1, v.y)) * 57.3); o.mouth = +(Math.hypot(P.mouthPos.x - B.core.position.x, P.mouthPos.y - B.core.position.y, P.mouthPos.z - B.core.position.z) / P.R).toFixed(2); } if (B.t > 2) break; }
        g.endings.clearFx(); o.cleared = P.sky === false; o.off = +o.off.toFixed(3); o.tilt = +o.tilt.toFixed(1); return o;
      }, hero);
      ck(w.kz && w.dead && w.fire > 80 && w.fire < 95, hero + ': the mouth points at the sky before the beam fires', w); ck(w.off < 0.05 && w.mouth < 0.9 && w.tilt < 12, hero + ': the beam starts in the throat and goes straight up', w); ck(w.cleared, hero + ': the head comes down afterwards', w);
    }
    ck(!t.errs.length, 'no page errors', t.errs.slice(0, 5));
  } catch (e) { ok = false; console.log('FAIL', e.message.slice(0, 1200)); }
  finally { console.log((ok ? 'PASS' : 'FAIL') + ' wet_fight (' + np + ' checks passed)'); console.log('errs', JSON.stringify(t.errs.slice(0, 8))); await t.stop(); }
})();
