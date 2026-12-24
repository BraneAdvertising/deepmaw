// The story's scenes (js/story_open.js, story_reel.js, story_paper.js, js/cine.js skipTo). PART=open (default): chapter 2 opens on its place, a first skip leads to the hero's card, a second into play, the narrator does not
// repeat himself, Play again goes straight to the card, the closing scene shows the front page with a photograph and leaves nothing behind. PART=reel: the newsreel's test site comes and goes, the hero is back where it was.
process.env.H_PORT = process.env.H_PORT || '8890';
const H = require('./h.js'), start = H.start; H.start = async (o) => { const t = await start(o); await t.page.addInitScript(() => { const si = window.setInterval; window.setInterval = (fn, ms, ...a) => (/lastUpd/.test(String(fn)) ? 0 : si(fn, ms, ...a)); }); return t; };   /* no watchdog: js/cine.js ends a scene whose first picture takes 8 s, which happens on a busy machine */
const C = require('./common.js'), PART = process.env.PART || 'open'; let bad = 0;
const ok = (n, v, x) => { if (!v) bad++; console.log((v ? 'PASS ' : 'FAIL ') + n + (x !== undefined ? '  ' + JSON.stringify(x) : '')); };
(async () => {
  const done = { open: ['spawn'], beat: ['spawn'], reel: [], again: ['spawn', 'beach', 'wanted', 'mercy', 'cordon', 'fort', 'deep', 'fission'] }[PART], t = await C.startChapter({ reel: 'spawn', again: 'titans' }[PART] || 'beach', done), p = t.page;
  const ev = (f, a) => p.evaluate(f, a), fr = (n) => ev((n) => { const g = window.__dm; for (let k = 1; k < n && g.state === 'play'; k++) { g.pad.poll(1 / 30); g.step(1 / 30); } return window.__fr(1); }, n);   /* the last step is drawn, the others only counted: drawing takes a second here */
  try {
    await ev(() => { window.st = () => { const g = window.__dm, c = g.cine.active; return c ? { id: c.scene.id, i: c.i, to: c.scene.skipTo | 0, n: c.shots.length, cap: document.querySelector('#cine .cs').textContent } : null; }; });
    if (PART === 'open') {
      let s = null; for (let i = 0; i < 12 && !(s = await ev(() => st())); i++) await fr(2);
      ok('the chapter opens on shots of its place before the hero', s && s.id === 'story-card' && s.to >= 2 && s.n === s.to + 1, s); await fr(45); s = await ev(() => st());
      ok("the first caption is the narrator's own line", s && /SUNSET BEACH/.test(s.cap), s && s.cap);
      ok('the size strip waits for the hero', await ev(() => !document.querySelector('#cine .cy')));
      await ev(() => window.__dm.cine.skip()); s = await ev(() => st()); ok("a skip goes to the hero's card, not into play", s && s.i === s.to, s); await fr(20); ok('the strip is there now', await ev(() => !!document.querySelector('#cine .cy')));
      const head = await ev(() => { const g = window.__dm, P = g.player, h = window.innerHeight, v = P.mouthPos.clone().set(P.x, P.y + 2.3 * P.R, P.z).project(g.camera), b = document.querySelector('#cine .cb').getBoundingClientRect().height; return { y: Math.round((1 - v.y) / 2 * h), bar: Math.round(b) }; }); ok("the hero's head is under the upper bar", head.y > head.bar, head);
      await ev(() => window.__dm.cine.skip()); ok('a second skip ends the scene', !(await ev(() => st())));
      for (let i = 0; i < 20 && (await ev(() => window.__dm.player.intro > 0)); i++) await fr(10); await fr(40);
      ok('the narrator does not say his opening again', await ev(() => { const vo = window.__dm.story.vo; return vo.ready && vo.opening.length > 0 && vo.opening.every((r) => vo.said.has(r.id)) && !(vo.cur && vo.opening.includes(vo.cur.r)); }));
      const p0 = await ev(() => { const g = window.__dm; g.story.goalState = () => ({ ok: true, txt: '', v: 1 }); return g.renderer.info.programs.length; }); await fr(4);
      let page = null, all = [], y = null; for (let i = 0; i < 60; i++) { await fr(15); await p.waitForTimeout(20); const q = await ev(() => { const e = document.querySelector('#cine .np'); return { s: st(), np: e ? { h: e.querySelector('.h').textContent, pic: !!e.querySelector('canvas'), cap: document.querySelector('#cine .cs').textContent } : null, end: window.__dm.state }; }); if (q.np && !page) page = q.np; if (q.s) all.push(q.s.id); y = q; if (q.end === 'end') break; }
      ok('the closing scene ends on the front page, with a photograph', page && /beach/i.test(page.h) && page.pic, page); ok('then the end screen', y && y.end === 'end', y && y.end);
      ok('no program was compiled by the closing scene', (await ev(() => window.__dm.renderer.info.programs.length)) === p0, p0); await p.waitForTimeout(700); ok('the page is taken away', await ev(() => !document.querySelector('#cine .np')));
      ok('the photograph is kept for the credits', await ev(() => /^data:image\/jpeg/.test((JSON.parse(localStorage.getItem('dm_story_photos') || '{}')).beach || '')));
      const again = await ev(async () => { const m = await import('./js/story_open.js'); return m.openShots(window.__dm.story) === null; }); ok('played again in the same visit there is no introduction', again);
    } else if (PART === 'again') {
      /* chapter 9 built twice in one visit: the rivals wait for the introduction the second time too, over the card and over their own introduction */
      const run = async (n) => {
        await ev(() => { const g = window.__dm; window.r0 = g.monsters.filter((m) => !m.isPlayer).map((m) => m.mass); }); const seen = new Set(); let brains = 0, i = 0, quiet = 0;
        for (; i < 90 && quiet < 2; i++) { const q = await ev(() => { window.__fr(1); const g = window.__dm; for (let k = 0; k < 14 && g.cine.active; k++) g.step(1 / 30); const c = st(); return { id: c && c.id, b: c ? g.monsters.filter((m) => !m.isPlayer && m.brain).length : 0 }; }); if (q.id) { seen.add(q.id); brains = Math.max(brains, q.b); quiet = 0; } else if (seen.size) quiet++; await p.waitForTimeout(10); }
        const e = await ev(() => { const g = window.__dm, L = g.monsters.filter((m) => !m.isPlayer), P = g.player; return { grew: Math.max(...L.map((m, i) => m.mass / window.r0[i])), awake: L.every((m) => m.brain), inv: P.invuln, held: !!(g.story.carry && g.story.carry.held), k: L.map((m) => +(m.R / P.R).toFixed(2)) }; }); return { n, seen: [...seen], brains, ...e };
      };
      const a = await run(1); ok('the first time the rivals wait while the opening and the card run', a.seen.includes('story-card') && a.brains === 0 && a.grew < 1.15 /* what they stand on when they rise */, a); ok('then everybody is awake', a.awake && !a.held && a.inv <= 1.5, a);
      await ev(() => { window.old = window.__dm.story; document.getElementById('e-again').click(); }); await p.waitForFunction(() => window.__dm.state === 'play' && window.__dm.story && window.__dm.story !== window.old, null, { timeout: 240000 });
      const b = await run(2); ok('played again they wait too, over the card and over their own introduction', b.seen.includes('story-card') && b.seen.includes('late-intro') && b.brains === 0 && Math.abs(b.grew - a.grew) < 0.02, b); ok('and everybody is awake again', b.awake && !b.held && b.inv <= 1.5, b); ok('the rivals start as big as the first time', Math.max(...a.k.map((x, i) => Math.abs(x - b.k[i]))) < 0.03, { first: a.k, again: b.k });
    } else if (PART === 'beat') {
      for (let i = 0; i < 8; i++) { await fr(4); await ev(() => { const c = window.__dm.cine; if (c.active) c.skip(); }); } for (let i = 0; i < 20 && (await ev(() => window.__dm.player.intro > 0)); i++) await fr(10);
      const p0 = await ev(async () => { const g = window.__dm, P = g.player, U = await import('./js/util.js'); let e = null; g.ents.query(P.x, P.z, 120, (x) => { if (!e && x.alive && x.k.name === 'Civilian' && x.y > 0.3) e = x; }); P.x = e.x + 9; P.z = e.z; P.y = g.ents.groundY(P.x, P.z); P.mass = P.massTarget = U.rToMass(0.53); P.R = P.peakR = 0.53; P.invuln = 9; return g.renderer.info.programs.length; });
      let s = null; for (let i = 0; i < 60 && !(s && s.id === 'story-beat'); i++) { await fr(12); s = await ev(() => st()); } ok('at 1.2 m somebody on the beach looks twice', s && s.id === 'story-beat', s);
      await fr(20); s = await ev(() => st()); ok('and says so', s && /what is that/.test(s.cap), s && s.cap); for (let i = 0; i < 30 && (await ev(() => st())); i++) await fr(10); await fr(20);
      const f = await ev(() => { const g = window.__dm, P = g.player; let n = 0, all = 0; g.ents.query(P.x, P.z, 22, (e) => { if (e.alive && e.k.name === 'Civilian') { all++; if (e.rx && e.rx.s === 3) n++; } }); return { n, all, fled: g.ents.rxs.stats.flee, k: P.scareK, inv: P.invuln }; }); ok('the people near it run', f.fled > 0, f); ok('it can be hurt again', f.inv <= 1.5, f.inv);
      await fr(450); ok('the fright passes', (await ev(() => window.__dm.player.scareK)) === 0); ok('once only', !(await ev(() => st())) && (await ev(() => window.__dm.story.beats.done))); ok('no program was compiled', (await ev(() => window.__dm.renderer.info.programs.length)) === p0, p0);
    } else {
      let s = null; for (let i = 0; i < 40 && !(s && s.id === 'story-prologue'); i++) { await fr(2); await p.waitForTimeout(60); s = await ev(() => st()); }
      ok('the newsreel runs', s && s.id === 'story-prologue', s); await fr(6);
      const a = await ev(() => { const g = window.__dm, r = g.scene.getObjectByName('reel'), P = g.player; window.p0 = g.renderer.info.programs.length; window.boats = 0; for (const l of g.ents.hash.values()) for (const e of l) if (e.k.ai === 'boat' && e.y < -300) window.boats++; return { ships: r ? r.children.length : 0, boats: window.boats }; });
      ok('the test site stands in the sea and the pleasure boats are gone', a.ships >= 6 && a.boats > 0, a);
      let deep = null, blast = false; for (let i = 0; i < 90; i++) { const q = await ev(() => { window.__fr(1); const g = window.__dm; for (let k = 0; k < 29; k++) g.step(1 / 30); const c = g.cine.active; return { i: c && c.scene.id === 'story-prologue' ? c.i : -1, y: g.player.y, bw: document.body.classList.contains('bw'), nuke: g.nukes && g.nukes.list.length, reel: !!g.scene.getObjectByName('reel') }; }); if (q.nuke) blast = true; if (q.y < -50) deep = q; if (q.i < 0) break; }
      ok('the device goes off', blast); ok('then the hero hangs in the deep, in colour, and the fleet is gone', deep && !deep.bw && !deep.reel, deep);
      const e = await ev(() => { const g = window.__dm; let low = 0; for (const l of g.ents.hash.values()) for (const x of l) if (x.k.ai === 'boat' && x.y < -300) low++; return { y: +g.player.y.toFixed(2), low, reel: !!g.scene.getObjectByName('reel'), bw: document.body.classList.contains('bw'), prog: [window.p0, g.renderer.info.programs.length] }; });
      ok('afterwards everything is back in its place', e.y > -3 && !e.low && !e.reel && !e.bw, e);
    }
  } catch (e) { bad++; console.log('FAIL ' + e.message.slice(0, 400)); }
  finally { ok('no errors', !t.errs.length, t.errs.slice(0, 5)); await t.stop(); console.log(bad ? 'FAIL story ' + PART + ' ' + bad : 'PASS story ' + PART); process.exit(bad ? 1 : 0); }
})();
