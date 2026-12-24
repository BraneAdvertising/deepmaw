// The step from the city to the sea world at a displayed 276 m (tier 0 -> 1): nothing on screen may jump. A swimming hero with a rival beside it, with debris in the air and
// ripples and spray on the water, grows past the threshold; the frame of the swap and the frames after it are compared with the frames before it: shader programs, bytes sent
// to the GPU, triangles, debris, ripples, spray, swell, the height of both bodies in the water, stride, glow, camera distance, the size multiple in the HUD, how loud the rival
// is; then the hero walks on the home island, where its steps must be heard. Usage: node seam_city.js   env Q (mobile), DEV (iphone-land), HERO (deepmaw; ferrox also checks its swim form)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js'); const Q = process.env.Q || 'mobile', HERO = process.env.HERO || 'deepmaw';
(async () => {
  const t = await H.start({ title: false, device: process.env.DEV || 'iphone-land', viewport: { width: 640, height: 360 } }); const pg = t.page; let ok = true;
  const check = (c, m) => { if (!c) ok = false; console.log(c ? 'ok  ' : 'FAIL', m); };
  try {
    await t.load('?seed=7&q=' + Q); await t.manual();
    await pg.evaluate(async (hero) => {
      const g = window.__dm, U = await import('./js/util.js'), SW = await import('./js/swim.js');
      await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: true, startR: 85, growth: 1, hero, rivals: [{ pal: 'gormaul', diff: 'easy', size: 0.9 }], reach: 'cosmos' }, () => {});
      g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false; if (g.hzProbe) g.hzProbe.done = true; g.capMs = 0; g.updateCap = () => { g.capMs = 0; }; g.scale.pregenMs = 60;
      const X = (window.__X = { TS: performance.now(), up: 0, link: 0, steps: 0 }); g.lastTs = g.lastRaf = X.TS; const gl = g.renderer.getContext(), I = g.renderer.info; I.autoReset = false;
      for (const n of ['bufferData', 'bufferSubData']) { const f = gl[n].bind(gl); gl[n] = (...a) => { for (const x of a) if (x && x.byteLength) { X.up += x.byteLength; break; } return f(...a); }; }
      { const f = gl.linkProgram.bind(gl); gl.linkProgram = (p) => { X.link++; return f(p); }; } { const f = g.audio.play.bind(g.audio); g.audio.play = (n, ...a) => { if (n === 'step') X.steps++; return f(n, ...a); }; }
      const P = g.player; P.intro = 0; window.__setR = (m, R) => { m.mass = m.massTarget = U.rToMass(R); m.R = R; };
      const w = g.world, d = (w.R0 || 600) * 3.5; P.x = Math.cos(0.6) * d; P.z = Math.sin(0.6) * d; P.y = -0.72 * P.R; g.camYaw = P.yaw = Math.atan2(-P.z, P.x); /* along the coast, so that it never comes ashore */ g.camCur = null; g.camPitch = 0.3;
      window.__fr = (R) => {
        const F = g.monsters.find((m) => m !== P), t0 = g.tier; if (R && P.R < R && g.tier === 0) window.__setR(P, R); P.invuln = 5; F.invuln = 5; X.TS += 33; X.up = 0; X.link = 0; X.steps = 0; I.reset(); g.frame(X.TS);
        const wm = g.world.waterMat, A = g.audio.att ? g.audio.att(F.x, F.z) : null, J = P.swim && P.swim.jets;
        return { tier: g.tier, swap: g.tier !== t0, link: X.link, mb: +(X.up / 1048576).toFixed(2), ktri: Math.round(I.render.triangles / 1000), deb: g.fx.dn, rip: g.waterfx.ripUsed, spr: g.waterfx.sp.live(), swell: +(wm.uniforms.uAmp.value / (g.world.unit || 1)).toFixed(3),
          lift: +(SW.seaH(g.world, P.x, P.z) / P.R).toFixed(4), liftA: +((g.world.swA || 0) / P.R).toFixed(4), y: +(P.y / P.R).toFixed(4), foeY: +(F.y / F.R).toFixed(4), stride: +(P.anim.stride || 0).toFixed(3), glow: +P.model.U.uGlowAmt.value.toFixed(3), cam: +(g.camDist / P.R).toFixed(3), mult: +(((document.getElementById('h-height') || {}).textContent || '').split('×')[1] || 0), steps: X.steps,
          db: A ? +(20 * Math.log10(Math.max(1e-4, A.g))).toFixed(2) : 0, u: A ? +A.u.toFixed(3) : 0, form: J && J.grp ? +(J.h ?? J.k).toFixed(3) : -1, formOn: !!(J && J.grp && J.grp.visible), hull: J && J.grp ? +(Math.cbrt(Math.abs(J.grp.matrixWorld.determinant())) / P.R).toFixed(4) : 0, swim: !!(P.swim && P.swim.on), done: !!(g.scale.pre && g.scale.pre.done) };
      };
    }, HERO);
    let n = 0; for (; n < 900; n++) if ((await pg.evaluate(() => window.__fr())).done) break; console.log('pregen frames', n);
    await pg.evaluate(() => { const g = window.__dm; g.keys.KeyW = true; }); const pre = [], post = [];
    for (let i = 0; i < 240 && !post.length; i++) {
      const r = await pg.evaluate((R) => { const g = window.__dm, P = g.player, F = g.monsters.find((m) => m !== P); if (g.tier === 0 && P.R > 105) { if (F.R < 0.8 * P.R) window.__setR(F, 0.8 * P.R); if (P.R < 118) { const a = P.yaw + 1.2; F.x = P.x + Math.sin(a) * 7 * P.R; F.z = P.z + Math.cos(a) * 7 * P.R; } }
        if (g.tier === 0 && P.R > 117) for (let k = g.fx.dn; k < 24; k++) g.fx.addDebris(P.x + (k % 7) * 30, 200, P.z + 200, 8, 0x888888, { vx: 0, vy: 30, vz: 0, life: 20 }); return window.__fr(R); }, Math.min(121, 85 + i * 0.6));
      (r.swap ? post : pre).push(r);
    }
    if (!post.length) throw new Error('no swap into the sea world');
    for (let i = 0; i < 12; i++) post.push(await pg.evaluate(() => window.__fr()));
    const a = pre[pre.length - 1], b = post[0], L = pre.slice(-10), med = (k) => L.map((r) => r[k]).sort((x, y) => x - y)[5]; for (const r of [...pre.slice(-3), ...post.slice(0, 6)]) console.log(JSON.stringify(r));
    const near = (k, tol, m) => { const own = Math.max(...L.slice(1).map((r, i) => Math.abs(r[k] - L[i][k]))), j = Math.abs(b[k] - a[k]); check(j <= Math.max(tol, 1.5 * own), `${m}: ${a[k]} -> ${b[k]} (step ${j.toFixed(3)}, the frames before step by up to ${own.toFixed(3)}, allowed ${tol})`); };
    check(post.slice(0, 4).every((r) => !r.link), `no shader program linked at the swap (${post.slice(0, 4).map((r) => r.link)})`);
    check(b.mb < (Q === 'mobile' ? 8 : 15), `upload in the swap frame ${b.mb} MB (normal ${med('mb')}; 20 to 27 when the city was handed over whole)`);
    check(b.ktri < 1.15 * a.ktri, `triangles ${a.ktri}k -> ${b.ktri}k`);
    check(a.deb >= 20 && b.deb >= 0.9 * a.deb, `debris in the air ${a.deb} -> ${b.deb}`); check(a.rip + a.spr > 0 && b.rip >= a.rip - 1 && b.spr >= 0.7 * a.spr, `ripples ${a.rip} -> ${b.rip}, spray ${a.spr} -> ${b.spr}`);
    near('swell', 0.05, 'height of the swell'); near('lift', 0.004, 'swell under the hero / R (it goes on in phase)'); check(a.liftA > 0.01 && Math.abs(b.liftA / a.liftA - 1) < 0.05 && post[8].liftA > 0.01, `the sea still lifts a swimmer after the swap: swell / R ${a.liftA} -> ${b.liftA} -> ${post[8].liftA}`); near('y', 0.02, 'swimming hero, height / R'); near('foeY', 0.02, 'rival, height / R'); near('stride', 0.05, 'stride'); near('glow', 0.05, 'glow'); near('cam', 0.05, 'camera distance / R'); near('db', 1, 'loudness of the rival, dB');
    { const dy = Math.max(...post.slice(0, 6).map((r) => Math.abs(r.y - a.y))); check((a.swim || Q !== 'mobile') && b.swim === a.swim && dy < 0.12, `the hero ${a.swim ? 'swims' : 'wades'} on: height moves ${dy.toFixed(3)} R in six frames`); }
    check(b.mult >= a.mult - 0.05 && post[8].mult >= a.mult - 0.05, `size multiple in the HUD ${a.mult} -> ${b.mult} -> ${post[8].mult}`);
    if (HERO === 'ferrox') { const sw = post.filter((r) => r.swim); check(a.form === 1 && a.formOn && sw.length >= 6 && sw.every((r) => r.form === 1 && r.formOn), `swim form stays out as long as it swims (${sw.length} frames): ${a.form} -> ${sw.map((r) => r.form)}`); check(a.hull > 0, 'the hull has a size'); near('hull', 0.005 * a.hull, 'size of the hull / R'); }
    const st = await pg.evaluate(() => { const g = window.__dm, P = g.player, h = g.world.home; if (!h) return null; const p = h.to(0, 0); P.x = p.x; P.z = p.z; P.y = P.groundY = g.world.heightAt(P.x, P.z); let n = 0, m = 0; for (let i = 0; i < 90; i++) { if (i % 30 === 0) { P.x = p.x; P.z = p.z; } n += window.__fr().steps; m++; } return { n, m }; });
    check(st && st.n >= 2, `footsteps heard on the home island after the swap: ${st && st.n} in ${st && st.m} frames`);
    check(!t.errs.length, 'no page errors');
  } catch (e) { ok = false; console.log('FAIL', e.message.slice(0, 1500)); }
  finally { console.log(ok ? 'PASS seam_city' : 'FAIL seam_city'); console.log('errs', JSON.stringify(t.errs.slice(0, 12))); await t.stop(); }
})();
