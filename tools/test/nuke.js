// ATOMIC BREATH regression (js/nuke.js, js/nuke_rules.js, js/nuke_sea.js, Game.atomic):
//   * the cooldown is 270 s at every level, for the player and a CPU monster, and the HUD shows it as m:ss
//   * a DIRECT hit (inside the blast core) knocks the victim down for 1.5x the normal time and takes far more mass; the splash outside the core is unchanged;
//     a titan much bigger than the caster is not floored by it
//   * 4 blasts in the same frame (land and sea, 3 monsters): no errors, the live blasts stay within the pool, no shader program is compiled mid-game,
//     the sea wave is started, every monster stays finite
const boot = require('./boot.js');
boot({ mode: 'free', military: false, startR: 1.1, reach: 'city', rivals: [{ pal: 'gormaul', diff: 'normal' }, { pal: 'skritch', diff: 'normal' }] }, async (t, run) => {
  await run(async () => {
    endIntro(); const NR = await import('./js/nuke_rules.js'), WD = await import('./js/world.js'), CMB = CC.CMB, P = g.player, [O, Q] = g.monsters.filter((m) => m !== P); g.elapsed = 9999;
    for (const m of g.monsters) { m.brain = null; m.in.x = m.in.z = 0; }
    const fresh = (m, R) => { setR(R, m); m.hp = 1; m.downed = 0; m.stun = 0; m.invuln = 0; m.envInv = 0; m.stunGuard = 0; m.kx = m.kz = 0; m.nukeT = 0; m.alive = true; };
    // ---- cooldown
    ok('roar cooldown 270 s at every level', MM.ABIL.roar.cd.every((c) => c === 270) && NR.NUKE.cd === 270, MM.ABIL.roar.cd);
    fresh(P, 10); P.lvl.roar = 1; P.cd.roar = 0; const c1 = P.cast('roar'); ok('player cast starts a 270 s cooldown', c1 && P.cdMax.roar === 270 && P.cd.roar > 269.9, [c1, P.cdMax.roar, P.cd.roar]);
    P.nukeT = 0; g.sndCharge(P, false); steps(3); g.hud.update(g, 1 / 30); const el = document.querySelector('#h-abil .slot[data-id="roar"] .cdn'), txt = el ? el.textContent : null;
    ok('HUD shows the cooldown as m:ss', /^4:(2\d|30)$/.test(txt || ''), txt);
    const hu = () => { for (let i = 0; i < 6; i++) g.hud.update(g, 0.2); }; P.cd.roar = 75.2; hu(); const txt2 = el ? el.textContent : null; ok('HUD 75 s -> 1:16', txt2 === '1:16', txt2);
    P.cd.roar = 42; hu(); const txt3 = el ? el.textContent : null; ok('HUD under a minute: seconds', txt3 === '42', txt3); P.cd.roar = 270;
    fresh(O, 10); O.lvl.roar = 2; O.cd.roar = 0; const c2 = O.cast('roar'); ok('CPU cast starts a 270 s cooldown', c2 && O.cdMax.roar === 270, [c2, O.cdMax.roar]); O.nukeT = 0; g.sndCharge(O, false);
    // ---- direct hit vs splash
    const hit = (victim, Rv, dist, hp = 1) => { fresh(P, 10); fresh(victim, Rv); victim.hp = hp; P.x = 0; P.z = 0; victim.x = 160; victim.z = 0; P.y = victim.y = Math.max(g.ents.groundY(0, 0), WD.SEA);
      const R = 1.5 * P.R, rad = 5.8 * R + 2, core = 0.36 * rad, mt0 = victim.massTarget; g.atomic(victim.x + dist * core, victim.y, victim.z, R, P, null, { nuke: true });
      const r = { loss: +(1 - victim.massTarget / mt0).toFixed(3), downed: +victim.downed.toFixed(2), core, rad }; let n = 0; while (victim.downed > 0 && n++ < 900) g.step(1 / 30); r.secs = +(n / 30).toFixed(2); g.nukes.clear(); return r; };
    const d0 = hit(O, 10, 0), dW = hit(O, 10, 0, 0.4), dE = hit(O, 10, 0.9), sp = hit(O, 10, 1.6), ti = hit(O, 40, 0);
    ok('direct hit: knocked down 1.5x the normal time', d0.downed >= CMB.downT * 1.5 - 0.01 && d0.secs >= CMB.downT * 1.5 - 0.1, [d0.downed, d0.secs, CMB.downT]);
    ok('direct hit: loses ~3/4 of its mass (was 30%)', d0.loss > 0.7 && d0.loss < 0.8, d0.loss);
    ok('direct hit on a wounded monster: same (was 38%)', dW.loss > 0.7 && dW.downed >= CMB.downT * 1.5 - 0.01, dW);
    ok('core edge is still direct', dE.loss > 0.7 && dE.downed >= CMB.downT * 1.5 - 0.01, dE);
    const f = 1 - 0.6 * Math.min(1, (0.6 * sp.core) / (sp.rad - sp.core)); ok('splash unchanged (0.3 x falloff, no knock-down from full health)', Math.abs(sp.loss - 0.3 * f) < 0.01 && sp.downed === 0, [sp.loss, +(0.3 * f).toFixed(3), sp.downed]);
    ok('a titan 4x the caster is not floored by a direct hit', ti.downed === 0, ti);
    // ---- 4 blasts at once, 3 monsters, land and sea
    let sea = null; for (let r = 150; r < 1400 && !sea; r += 50) for (let a = 0; a < 6.283 && !sea; a += 0.2) { const x = Math.cos(a) * r, z = Math.sin(a) * r; if (g.world.heightAt(x, z) < WD.SEA - 6) sea = { x, z }; }
    for (const m of [P, O, Q]) fresh(m, 12); P.x = -200; P.z = -60; O.x = 60; O.z = 40; Q.x = sea ? sea.x : 300; Q.z = sea ? sea.z : 300; for (const m of [P, O, Q]) m.y = Math.max(g.ents.groundY(m.x, m.z), WD.SEA);
    steps(5); g.fade = 1; g.render(1 / 30); const prog0 = g.renderer.info.programs.length, errs0 = (window.__errs || []).length;
    const U = g.world.waterMat && g.world.waterMat.uniforms;
    const t0 = performance.now();
    g.atomic(O.x, O.y, O.z, 18, P, null, { nuke: true }); g.atomic(P.x + 30, P.y, P.z, 18, O, null, { nuke: true }); g.atomic(Q.x, Q.y, Q.z, 18, O, null, { nuke: true }); g.atomic(10, g.ents.groundY(10, 10), 10, 24, P, O);
    const blastMs = performance.now() - t0;
    ok('4 blasts in one frame: live blasts within the pool', g.nukes.list.length <= g.nukes.max && g.nukes.pool.length <= g.nukes.max, [g.nukes.list.length, g.nukes.pool.length, g.nukes.max]);
    ok('sea blast starts the surface wave', !sea || !U || !U.uBlast || Array.from(U.uBlast.value).some((v, i) => i % 4 === 3 && v > 0), U && U.uBlast ? Array.from(U.uBlast.value).map((v) => +v.toFixed(1)) : 'no sea shader');
    let maxLive = 0, bad = null; for (let i = 0; i < 30 * 16; i++) { g.step(1 / 30); maxLive = Math.max(maxLive, g.nukes.list.length); if (i % 40 === 0) { g.fade = 1; g.render(1 / 30); } for (const m of g.monsters) if (!Number.isFinite(m.x + m.z + m.y + m.mass + m.R)) bad = [m.name, m.x, m.z, m.mass]; }
    g.fade = 1; g.render(1 / 30); const prog1 = g.renderer.info.programs.length; window.__newProg = g.renderer.info.programs.slice(prog0).map((p) => p.name + ' ' + String(p.cacheKey).slice(0, 160)); { const np = g.renderer.info.programs.slice(prog0), who = []; g.scene.traverse((o) => { const ms = o.material ? (Array.isArray(o.material) ? o.material : [o.material]) : []; for (const mt of ms) { const pr = g.renderer.properties.get(mt).currentProgram; if (pr && np.includes(pr)) who.push([o.type, o.name, mt.type, (o.parent && o.parent.type) || '', mt.vertexShader ? mt.vertexShader.slice(0, 80) : '']); } }); window.__newProg.push(JSON.stringify(who.slice(0, 4))); }
    ok('blasts run out and every live one stays in the pool', maxLive <= g.nukes.max && g.nukes.list.length === 0, [maxLive, g.nukes.list.length]);
    ok('no shader program compiled by the blasts', prog1 === prog0, [prog0, prog1, window.__newProg]);
    ok('monsters finite after the blasts', !bad, bad); ok('blast spawn cost (software GL, info only)', true, Math.round(blastMs) + ' ms');
  });
});
