/* BUILDINGS strips: a house bitten, struck by the tail, cut by the ray, falling. One browser, one city, many scenes; one sheet per scene, taken in the page.
 *   node bstrip.js '[{"act":"bite","R":3,"b":"apartment"}, ...]'
 *   act: bite | tail | ray | fall | shove | look (nothing happens)     b: style[:facade][:minFloors-maxFloors], k: the how-manieth such house (0)
 *   door: true: measured from the street door instead of the middle
 *   n pictures (12), gap s (0.25), pre s, cam: "own" (the player's own) or [dx, dy, dz, tx, ty, tz] in metres from the middle of the house's front foot, d: how far the hero stands (in R), side: tail from the side
 * env H_ROOT Q MOOD WX PFX W HH. Writes out/bs_<PFX>_<tag>.jpg */
const H = require((process.env.H_ROOT || require('path').join(__dirname, '../..')) + '/tools/test/h.js'), fs = require('fs'), path = require('path'); const L = JSON.parse(process.argv[2]), OUT = path.join(__dirname, 'out'); fs.mkdirSync(OUT, { recursive: true });
(async () => {
  const t = await H.start({ viewport: { width: +(process.env.W || 480), height: +(process.env.HH || 270) } }), pg = t.page; try {
    await t.load('?seed=7&q=' + (process.env.Q || 'medium')); await t.manual();
    await pg.evaluate(async ([mood, wx]) => { window.U = await import('./js/util.js'); const g = (window.g = window.__dm); await g.build({ mode: 'free', seed: 7, mood, size: 1, density: 1, timer: 0, military: false, startR: 1.1, growth: 1, hero: 'deepmaw', rivals: [], reach: 'city', startTier: 0, weather: wx }, () => {}); g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false; g.checkEnd = () => {}; for (let i = 0; i < 500 && g.monsters.some((m) => m.intro > 0); i++) g.step(1 / 30); g.elapsed = 1e5; g.player.maxForm = 3;
      window.used = new Set(); window.free = (b, d) => !g.city.buildings.some((q) => q !== b && q.count > 0 && q.x0 < b.x1 + 1 && q.x1 > b.x0 - 1 && q.z0 > b.z1 - 1 && q.z0 < b.z1 + d);
      window.find = (spec, k, d) => { const [st, fa, fl] = spec.split(':'), [f0, f1] = (fl || '1-99').split('-').map(Number); return g.city.buildings.filter((b) => b.count === b.initialCount && !used.has(b) && (!st || b.style === st) && (!fa || b.facade === fa) && b.ny >= f0 && b.ny <= f1 && free(b, d) && (!window.wantDoor || doorX(b) != null)).sort((a, b) => Math.hypot(a.cx, a.cz) - Math.hypot(b.cx, b.cz))[k || 0]; };
      window.doorX = (b) => { for (let x = 0; x < b.nx; x++) if ((b.wz[b.wzi(x, 0, b.nz)] & 127) === 6) return b.x0 + (x + 0.5) * 3; return null; };
      window.setR = (R) => { const P = g.player; P.mass = P.massTarget = U.rToMass(R); P.R = R; P.peakR = Math.max(P.peakR, R); P.invuln = 9; P.hp = 1; }; }, [process.env.MOOD || 'day', process.env.WX || 'clear']);
    for (let i = 0; i < L.length; i++) {
      const s = Object.assign({ act: 'bite', R: 3, b: 'apartment', n: 12, gap: 0.25, pre: 0, cam: 'own' }, L[i]); s.tag = s.tag || [s.act, s.R, s.b.replace(/:/g, '')].join('_'); const t0 = Date.now();
      const r = await pg.evaluate(async (s) => {
        window.wantDoor = !!s.door; const P = g.player, b = find(s.b, s.k, 6 + 2 * s.R); if (!b) return { err: 'no such house' }; used.add(b); const z1 = b.z1, cx = s.door ? doorX(b) : b.cx, d = s.d ?? (s.act === 'tail' ? 1.7 : s.act === 'ray' ? 5 : s.act === 'bite' || s.act === 'shove' ? 2.2 : 4); let hold = true, T = 0;
        const hx = cx + (s.dx || 0) * s.R, hz = z1 + d * s.R; for (const k in P.lvl) P.lvl[k] = 0; P.whirlT = 0; P.sw = null; g.keys = {}; if (g.fx.clear) g.fx.clear();
        const step = (h) => { setR(s.R); if (h) { P.x = hx; P.z = hz; P.vx = P.vz = 0; P.yaw = Math.PI; P.y = Math.max(g.world.heightAt(hx, hz), g.city.groundY(hx, hz)); g.camYaw = Math.PI + (s.cyaw || 0); P.bldT = 9; } g.camPitch = s.pitch ?? 0.3; g.step(1 / 30); };
        for (let i = 0; i < 45; i++) { step(true); if (i % 22 === 0) { g.render(1 / 30); await new Promise((q) => setTimeout(q, 30)); } } P.bldT = 0;
        const act = () => { const k = s.act; if (k === 'bite' || k === 'shove') { g.keys.KeyW = true; g.camYaw = Math.PI + (s.cyaw || 0); } else if (k === 'tail') { if (T === 0) { P.lvl.whirl = 2; for (const c in P.cd) P.cd[c] = 0; P.cast('whirl'); } } else if (k === 'ray') { P.lvl.breath = 2; P.heat = 1; g.keys.KeyF = T < (s.fire || 2.2); const u = Math.min(1, T / (s.fire || 2.2)); g.camYaw = Math.PI + (s.sweep ?? 0.35) * (1 - 2 * u); g.camPitch = s.pitch ?? 0.1; } else if (k === 'fall') { if (T === 0) g.destroy.cutBase(b, P, s.floors || 1); } };
        const c = g.renderer.domElement, w = s.w || 400, h = Math.round(w * c.height / c.width), cols = s.cols || 4, C = document.createElement('canvas'); C.width = cols * w; C.height = Math.ceil(s.n / cols) * h; const x = C.getContext('2d'); x.fillStyle = '#fff'; x.font = '13px sans-serif';
        const own = s.cam === 'own', pv = g.prepareView.bind(g), y0 = b.baseY; if (!own) g.prepareView = (dt) => { const k = g.camera, q = s.cam; k.position.set(cx + q[0], y0 + q[1], z1 + q[2]); k.lookAt(cx + q[3], y0 + q[4], z1 + q[5]); k.updateMatrixWorld(); pv(dt); };
        const c0 = b.count; let ms = 0, mx = 0; const run = (n) => { for (let i = 0; i < n; i++) { act(); const t1 = performance.now(); setR(s.R); if (s.act === 'fall' || s.act === 'look') { P.x = hx; P.z = hz; } if (own ? 0 : s.act === 'fall') { P.x = cx + 200; } g.step(1 / 30); const e = performance.now() - t1; ms += e; mx = Math.max(mx, e); T += 1 / 30; } };
        const log = []; g.fade = g.fadeTarget = 1; if (s.pre) run(Math.round(s.pre * 30));
        for (let k = 0; k < s.n; k++) { if (k || s.act !== 'look') run(Math.max(1, Math.round(s.gap * 30))); g.fade = 1; g.render(1 / 30); x.drawImage(c, (k % cols) * w, Math.floor(k / cols) * h, w, h); x.fillText(T.toFixed(2) + ' cells ' + b.count + '/' + c0, (k % cols) * w + 5, Math.floor(k / cols) * h + 14); }
        g.prepareView = pv; g.keys = {}; P.breathOn = false; return { u: C.toDataURL('image/jpeg', 0.86), id: b.id, st: b.style + '/' + b.facade, dim: [b.nx, b.ny, b.nz], left: b.count, of: c0, ms: +(ms / (T * 30)).toFixed(1), max: +mx.toFixed(0), at: [Math.round(cx), Math.round(z1)], bit: g.fx.breakup.stat }; }, s);
      if (r.err) { console.log(s.tag, r.err); continue; } fs.writeFileSync(path.join(OUT, 'bs_' + (process.env.PFX || 'a') + '_' + s.tag + '.jpg'), Buffer.from(r.u.split(',')[1], 'base64')); delete r.u; console.log(s.tag, JSON.stringify(r), ((Date.now() - t0) / 1000).toFixed(0) + 's');
    }
  } catch (e) { console.log('ERR', e.message.slice(0, 900)); } finally { console.log('errs', JSON.stringify([...new Set(t.errs)].slice(0, 4))); await t.stop(); }
})();
