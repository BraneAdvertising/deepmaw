const boot = require('./boot.js');
boot({ mode: 'duel', rivals: [{ pal: 'magmaw', diff: 'normal' }] }, async (t, run) => {
  await run(() => {
    endIntro(); const P = g.player, O = g.monsters[1], C = CC.CMB; O.brain = null; O.in.x = O.in.z = 0;
    ok('hp starts 1', P.hp === 1 && P.downed === 0 && O.hp === 1);
    // --- env hit + mercy window
    setR(3); P.hurt(null, 0, 'test', 1, 0, 0.3); const h1 = P.hp; P.hurt(null, 0, 'test', 1, 0, 0.3); const h2 = P.hp;
    ok('env hit 0.3 -> hp ~0.7 (size armour)', h1 < 0.75 && h1 > 0.68, h1); ok('mercy window blocks 2nd env hit', h2 === h1, h2);
    // --- regen
    steps(30 * 2.5); const h3 = P.hp; steps(30 * 3); const h4 = P.hp; ok('no regen for regenDelay (only eat-heal)', h3 - h1 < 0.03, +(h3 - h1).toFixed(3)); ok('regen after delay', h4 > h1 + 0.04 && h4 < h1 + 0.12, +(h4 - h1).toFixed(3));
    P.lvl.regen = 3; P.hp = 0.3; P.lastHurt = -99; steps(30); const r3 = P.hp - 0.3; P.lvl.regen = 0; P.hp = 0.3; steps(30); const r0 = P.hp - 0.3;
    ok('Verdant Skin regen faster', r3 > 3 * r0 && r0 > 0.02, [+r0.toFixed(3), +r3.toFixed(3)]);
    // --- knock-down
    setR(5); P.hp = 0.2; P.envInv = 0; P.invuln = 0; const mt0 = P.massTarget, em0 = g.eatenMass; P.hurt(null, 0, 'test', 1, 0, 0.3);
    ok('hp 0 -> downed', P.hp === 0 && P.downed > 2 && P.stun > 2, [P.hp, P.downed]);
    ok('sheds 12% mass', Math.abs(P.massTarget / mt0 - 0.88) < 0.01, +(P.massTarget / mt0).toFixed(3));
    const ch = (g._chunks || []).length, chM = (g._chunks || []).reduce((a, e) => a + e.mass, 0); ok('chunks spawned', ch >= 3, ch); ok('chunk mass = 70% of shed', Math.abs(chM / (0.12 * mt0) - 0.7) < 0.02, +(chM / (0.12 * mt0)).toFixed(3));
    const mtD = P.massTarget; P.hurt(null, 0, 'test', 1, 0, 0.3); ok('no hp loss / no 2nd knockdown while down', P.downN === 1 && P.massTarget === mtD);
    steps(30); const x1 = P.x; g.keys.KeyW = true; steps(20); g.keys.KeyW = false; ok('cannot walk while down', Math.hypot(P.x - x1, 0) < 0.6, +(P.x - x1).toFixed(2));
    let n = 0; while (P.downed > 0 && n++ < 200) steps(1); ok('gets up after ~2.6 s', n > 20 && n < 70 && P.downed === 0, n); ok('up with partial hp + i-frames', P.hp >= C.upHp && P.invuln > 1, [P.hp, +P.invuln.toFixed(2)]);
    // --- chunks are eaten: mass back, no world progress
    steps(60); const alive = (g._chunks || []).filter((e) => e.alive); ok('chunks land out of reach and survive', alive.length >= 5, alive.length); const c0 = alive[0], emA = g.eatenMass, mtA = P.massTarget; P.grab(c0); ok('grab(chunk): +mass, no world progress', Math.abs(P.massTarget - mtA - c0.mass) < 1e-6 && g.eatenMass === emA);
    const mt1 = P.massTarget; for (const e of alive) { if (!e.alive) continue; P.x = e.x; P.z = e.z; steps(4); } steps(20);
    ok('eating chunks returns mass', P.massTarget > mt1 * 1.03, +(P.massTarget / mt1).toFixed(3));
    // --- never below start size
    const Q = g.player; Q.mass = Q.massTarget = Q.startMass * 1.02; Q.R = U.massToR(Q.mass); Q.hp = 0.1; Q.invuln = 0; Q.envInv = 0; Q.hurt(null, Q.mass * 5, 'test', 1, 0); steps(5);
    ok('never below start mass', Q.massTarget >= Q.startMass * 0.999 && Q.mass >= Q.startMass * 0.999, [+(Q.massTarget / Q.startMass).toFixed(3), +(Q.mass / Q.startMass).toFixed(3)]);
    while (Q.downed > 0) steps(1);
    // --- pvp gate
    setR(5); setR(5, O); O.invuln = 0; P.invuln = 0; g.elapsed = 5; const open0 = MM.pvpOpen(g); const d0 = O.hurt(P, O.mass * 0.05, 'bite', 1, 0);
    ok('pvp closed: no damage, no hp loss', !open0 && d0 === 0 && O.hp === 1, [open0, d0, O.hp]);
    g.elapsed = 1e5; const open1 = MM.pvpOpen(g); const d1 = O.hurt(P, O.mass * 0.05, 'bite', 1, 0); ok('pvp open: hp drops', open1 && d1 > 0 && O.hp < 1, [+O.hp.toFixed(3)]);
    // --- downed swallow window
    O.hp = 1; O.invuln = 0; setR(5, O); setR(5.4); P.hp = 1; O.x = P.x + 4; O.z = P.z; O.y = P.y; steps(30); ok('same-size rival is not swallowed while standing', O.alive, +(P.R / O.R).toFixed(2));
    O.invuln = 0; O.x = P.x + 4; O.z = P.z; O.hp = 0.05; O.hurt(P, O.mass * 0.2, 'bite', 1, 0); const dn = O.downed; let k = 0; O.x = P.x + 3; O.z = P.z; while (O.alive && k++ < 75 /* it falls first (js/finish.js), and lies for 2.6 s after that */) { if (O.caught) O.caught.esc = -1; /* by chance a held rival tears itself loose (js/melee_grab.js): not here */ steps(1); }
    ok('rival knocked down by pvp', dn > 2, dn); ok('downed rival swallowed by a merely-bigger monster', !O.alive, [k, +(P.R / O.R).toFixed(2)]);
  });
});
