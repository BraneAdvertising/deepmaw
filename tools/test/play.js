// What the playtest of round 33 found and fixed (docs/PLAYTEST.md), as numbers. Usage: node tools/test/play.js   (PART=1 or 2: only that half)
const H = require('./h.js'); let nf = 0; const ok = (c, what, x) => { console.log((c ? 'PASS ' : 'FAIL ') + what + (x !== undefined ? ' ' + JSON.stringify(x) : '')); if (!c) nf++; };
(async () => {
  const t = await H.start({ viewport: { width: 1280, height: 720 } }), p = t.page, PART = process.env.PART || '12';
  const chap = (id) => p.evaluate(async (id) => { const s = await import('./js/story.js'), g = window.__dm; g.raf = () => {}; await g.build(s.storyCfg(id), () => {}); g.begin(); document.getElementById('loading').classList.add('hidden'); g.render(1 / 30); for (let i = 0; i < 8; i++) { if (g.cine.active) g.cine.skip(); await new Promise((r) => setTimeout(r, 30)); for (let k = 0; k < 12; k++) g.step(1 / 30); } if (g.cine.active) g.cine.skip(); }, id);
  try {
    await t.load('?seed=7&q=low'); await t.manual();
    if (PART.includes('1')) {
      ok(await p.evaluate(() => { const g = window.__dm, s = document.getElementById('m-sens'); s.value = 2; s.dispatchEvent(new Event('input', { bubbles: true })); const a = g.lookK; document.querySelector('#m-inv [data-v="1"]').click(); const b = g.lookY; document.querySelector('#m-inv [data-v="0"]').click(); s.value = 1; s.dispatchEvent(new Event('input', { bubbles: true })); return a === 2 && b === -1 && g.lookK === 1 && g.lookY === 1; }), 'settings: look speed and inverted look reach the game');
      await chap('spawn');
      const c1 = await p.evaluate(() => { const g = window.__dm, P = g.player, m = g.story.marks; let far = null; for (let a = 0; a < 40 && !far; a++) for (let d = 5; d < 200; d += 5) { const x = P.x + Math.sin(a) * d, z = P.z + Math.cos(a) * d; if (g.world.heightAt(x, z) < -1.5) { far = [x, z]; break; } } if (far) { P.x = far[0]; P.z = far[1]; } P.invuln = 99; let bad = 0, n = 0; for (let i = 0; i < 90; i++) { g.step(1 / 30); m.scan(); for (const q of m.list) if (q.e) { n++; if (!!q.e.k.sea !== !!P.subm || q.e.indoor) bad++; } } return { n, bad, reef: g.ents.world === g.world, far: !!far }; });
      ok(c1.n > 0 && c1.bad === 0, 'chapter 1: no pin on what cannot be eaten from here', c1);
      await chap('wanted');
      const c3 = await p.evaluate(() => { const g = window.__dm, P = g.player; let n = 0; g.ents.query(P.x, P.z, 70, (e) => { if (e.alive && !e.abs && !e.indoor && Math.hypot(e.x - P.x, e.z - P.z) < 70 && e.size <= P.maxSize && e.mass > 0.1) n++; }); g.story.marks.scan(); g.story.draw(); return { n, R: +P.R.toFixed(2), row: document.querySelector('#story-obj .gs .g').innerText.replace(/\s+/g, ' ') }; });
      ok(c3.n >= 10, 'chapter 3: enough to eat within 70 m of the start', c3); ok(/too big yet/.test(c3.row), 'chapter 3: the goal says that people are too big yet');
      /* the end screen: the buttons can be clicked without scrolling */
      await p.evaluate(() => { const g = window.__dm; g.story.goalState = () => ({ ok: true, txt: '' }); for (let k = 0; k < 6; k++) g.step(1 / 30); });
      for (let i = 0; i < 40 && !(await p.locator('#e-next').isVisible()); i++) await p.evaluate(async () => { const g = window.__dm; if (g.cine.active) g.cine.skip(); await new Promise((r) => setTimeout(r, 40)); for (let k = 0; k < 20; k++) g.step(1 / 30); });
      for (const [w, h] of [[1280, 720], [1024, 600]]) { await p.setViewportSize({ width: w, height: h }); await p.waitForTimeout(500); const r = await p.evaluate(() => { const b = document.getElementById('e-next').getBoundingClientRect(), e = document.elementFromPoint(b.left + b.width / 2, b.top + b.height / 2); return { y: [Math.round(b.top), Math.round(b.bottom)], hit: e && e.id }; }); ok(r.hit === 'e-next' && r.y[1] <= h, `end screen ${w}x${h}: Next chapter is on the screen`, r); }
      await p.setViewportSize({ width: 1280, height: 720 });
    }
    if (PART.includes('2')) {
      await chap('deep');
      ok(await p.evaluate(() => { const g = window.__dm; for (let i = 0; i < 20; i++) g.step(1 / 30); return +document.getElementById('h-hint').style.opacity === 0; }), 'the key hints are gone after chapter 2');
      const c7 = await p.evaluate(() => { const g = window.__dm, P = g.player, D = g.story.deep; P.invuln = 99; const at = (on) => { D.sw.on = on; D.sw.lunging = false; P.air = false; D.tick(1 / 30); return P.growth; }; const land = at(false), sea = at(true), a0 = D.ambush; D.onStrike('grab', 10); D.onEat({ k: {} }); D.onEat({ k: {} }); return { land: +(land / sea).toFixed(2), one: D.ambush - a0 }; });
      ok(c7.land < 0.2, 'chapter 7: a meal ashore is worth little', c7); ok(c7.one === 1, 'chapter 7: one strike is one ambush');
      await chap('fission');
      const c8 = await p.evaluate(() => { const g = window.__dm, P = g.player, F = g.story.fission, B = F.boss; B.intro = 0; P.invuln = 0; const sw = P.swallowed; B.x = P.x; B.z = P.z + 0.3 * P.R; P.downed = 3; B.R = P.R * 1.2; B.swallowCheck(); const eaten = P.swallowed || !P.alive; P.downed = 0; B.downed = 0; B.hp = 0.4; F.tick(1 / 30); F.tick(1 / 30); B.hp = 1; F.tick(1 / 30); return { eaten: !!eaten, hp: +B.hp.toFixed(2) }; });
      ok(!c8.eaten, 'FISSION: FERROX cannot swallow a downed hero'); ok(c8.hp <= 0.61 && c8.hp >= 0.55, 'FISSION: FERROX wins back a fifth of its health at most in a phase', c8.hp);
      const cam = await p.evaluate(async () => { const { overRivals } = await import('./js/camarm.js'); const f = { R: 10, alive: true }, m = { R: 10, x: 0, y: 0, z: 0, alive: true, downed: 0, intro: 0 }; let last = null, jump = 0, inside = 0; for (let x = -30; x <= 30; x += 0.5) { const at = { x, y: 12, z: 0 }; overRivals([f, m], f, at); if (Math.abs(x) < 10 && at.y < 23) inside++; if (last !== null) jump = Math.max(jump, Math.abs(at.y - last)); last = at.y; } return { inside, jump: +jump.toFixed(2) }; });
      ok(cam.inside === 0 && cam.jump < 2, 'camera: over a rival, never in it, no jump', cam);
      const lv = await p.evaluate(async () => { const g = window.__dm; for (let i = 0; i < 20; i++) g.step(1 / 30); const L = g.sealife && g.sealife.lev; if (!L) return 'none'; try { return L.mayAttack({}, null) === false ? 'ok' : 'attack'; } catch (e) { return String(e.message); } });
      ok(lv === 'ok' || lv === 'none', 'a sea predator without prey does not throw', lv);
      await chap('fort');
      const h9 = await p.evaluate(() => { const g = window.__dm, F = g.story.sys, P = g.player, o = {}; const put = (u, v, yaw) => { const w = F.W(u, v); P.x = w.x; P.z = w.z; P.y = g.ents.groundY(w.x, w.z); P.vx = P.vz = 0; P.invuln = 9; const c = g.camera.position, h = F.W(u + yaw[0], v + yaw[1]); c.set(h.x, P.y + 14, h.z); return F.between(); }; o.behind = put(25, -120, [0, 40]); o.free = put(-22, 60, [0, 40]); return o; });
      ok(h9.behind === true && h9.free === false, 'Fort Calder: Hangar 9 is left out of the picture only when it is in the way', h9);
    }
  } catch (e) { ok(false, 'EXCEPTION ' + (e.stack || e).slice(0, 600)); } finally { ok(!t.errs.length, 'no page errors', t.errs.slice(0, 4)); console.log(nf ? `play: ${nf} FAILED` : 'play: all PASS'); await t.stop(); process.exitCode = nf ? 1 : 0; }
})();
