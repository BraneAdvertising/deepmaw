// Launch through Continue and Next Chapter. Keep real rAFs, including the very first step and render.
// node tools/test/cosmic.js       CH=world includes 11 -> 12, CH=horizon starts 13 directly.
// Q=medium or KAIJU=1 exercise the other composer or GLB path. Default is the main game.
// METAL=1 on macOS requests hardware. Always check the printed renderer. No timing thresholds.
const H = require('./h.js'), assert = require('node:assert/strict');
const { CH = 'solar', Q = 'low', METAL, KAIJU = '0' } = process.env;

async function instrument(first) {
  const { CHAPTERS } = await import('./js/story.js');
  const { kindsOfTier } = await import('./js/tiers/kit.js');
  const { Cosmic } = await import('./js/story_cosmic.js');
  const g = window.__dm, r = g.renderer, gl = r.getContext();
  const now = () => performance.now(), ms = t => +(now() - t).toFixed(1);
  let report, phase, warm, last;
  const bucket = () => ({ links: 0, reflect: 0, buffers: 0, textures: 0 });
  function wrap(obj, key, fn) {
    const orig = obj[key].bind(obj);
    obj[key] = (...args) => fn(orig, ...args);
  }
  // Program totals can hide a dispose + replacement. Count links and lazy reflection directly.
  for (const [key, label] of Object.entries({linkProgram:'links', bufferData:'buffers', texStorage2D:'textures', getProgramParameter:'reflect'})) {
    wrap(gl, key, (call, ...args) => {
      if (phase && (label !== 'reflect' || args[1] === gl.ACTIVE_UNIFORMS)) phase[label]++;
      return call(...args);
    });
  }
  wrap(Cosmic, 'prewarm', (call, ...args) => {
    const start = now(), result = call(...args);
    if (phase) phase.prewarmMs = ms(start);
    return result;
  });
  wrap(r, 'compile', (call, obj, ...args) => {
    if (phase) {
      phase.compiles = (phase.compiles || 0) + 1;
      if (obj === g.scene) phase.scene = { composer: r.getRenderTarget() === g.composer.readBuffer,
        hides: g.monsters.every(m => !!m.model.cosmic), fx: g._czWarm?.mats.length, projectile: !!g.projMesh };
    }
    return call(obj, ...args);
  });
  wrap(r, 'compileAsync', async (call, ...args) => {
    const start = now(), pending = call(...args);
    if (phase) phase.submitMs = ms(start);
    return pending;
  });
  wrap(g, 'warmup', async call => {
    if (!g.cfg.cosmic) return call();
    report = window.trace = { ch:g.cfg.story, warm:bucket(), begin:bucket(), frames:[], playFrames:0 };
    phase = report.warm;
    const start = now();
    await call();
    phase.ms = ms(start);
    phase.programs = r.info.programs.length;
    warm = g._czWarm;
    report.shortFx = kindsOfTier(g.tier).filter(k => {
      const a = k.geo.attributes;
      return a.aFx.count !== a.position.count;
    }).length;
    phase = report.begin;
  });
  wrap(g, 'begin', call => {
    const start = now();
    call();
    if (!report) return;
    phase.ms = ms(start);
    phase.reused = !!warm && warm === g._czWarm && warm.grp.parent === g.scene && !warm.grp.visible;
    report.tier = g.tier;
    report.card = g.cine.active?.scene.id;
    report.targetRestored = r.getRenderTarget() === null;
    report.buildMs = +g.buildStats.total.toFixed(1);
    report.compileMs = +g.buildStats.compile.toFixed(1);
    report.models = g.monsters.filter(m=>m.model.kz?.cur).length;
    last = now();
  });
  wrap(g, 'step', (call, dt) => {
    if (!report) return call(dt);
    phase = bucket();
    report.frames.push(phase);
    const start = now();
    phase.gapMs = ms(last);
    last = start;
    call(dt);
    phase.stepMs = ms(start);
  });
  wrap(g, 'render', (call, dt) => {
    if (!report) return call(dt);
    const start = now();
    call(dt);
    phase.renderMs = ms(start);
    phase.programs = r.info.programs.length;
    if (!g.cine.active && !g.player.intro && ++report.playFrames >= 3) {
      report.glError = gl.getError();
      report.ready = g.state === 'play' && !!g.story.cosmic && !g.paused;
      report = phase = warm = null;
    }
  });
  const done = CHAPTERS.slice(0, CHAPTERS.findIndex(c => c.id === first)).map(c => c.id);
  localStorage.setItem('dm_story', JSON.stringify({done, seen:true}));
  document.getElementById('menu').classList.remove('hidden');
  document.querySelector('.mode[data-m="story"]').click();
  document.querySelector('.chap[data-sm="cont"]').click();
  document.getElementById('m-start').click();
  return { ...JSON.parse(window.__dmDiag()).current.dev, parallel: !!gl.getExtension('KHR_parallel_shader_compile') };
}

(async () => {
  const chapters = ['world', 'solar', 'horizon'];
  assert(chapters.includes(CH));
  const t = await H.start({metal:METAL==='1', viewport:{width:800,height:450}});
  const pg = t.page, wait = (fn,arg) => pg.waitForFunction(fn,arg,{timeout:120000});
  try {
    await t.load(`?seed=7&beta=0&q=${Q}&kaiju=${KAIJU}`);
    await wait(() => window.__dm.frameN > 1);
    console.log('browser', t.b.version(), Q, await pg.evaluate(instrument, CH));
    for (const ch of chapters.slice(chapters.indexOf(CH))) {
      if (ch === 'world') await wait(() => window.__dm.story?.ch.id === 'world' && !window.__dm.cine.active);
      else {
        await wait(id => window.trace?.ch === id && window.trace.ready, ch);
        const {frames,...data} = await pg.evaluate(() => window.trace);
        const peak = key => Math.max(...frames.map(f => f[key]));
        const total = key => frames.reduce((n,f) => n + (f[key] || 0), 0);
        console.log(ch, JSON.stringify({ ...data, frames:frames.length, first:frames[0],
          maxMs:{gap:peak('gapMs'), step:peak('stepMs'), render:peak('renderMs')},
          live:{links:total('links'), reflect:total('reflect'), buffers:total('buffers'), textures:total('textures')} }));
        assert.equal(data.tier, ch === 'solar' ? 4 : 5);
        assert.equal(data.shortFx, 0, 'space geometry must supply aFx for every vertex');
        assert.equal(data.glError, 0, 'WebGL error during chapter startup');
        assert.equal(data.card, 'story-card');
        assert.equal(data.models, KAIJU === '1' ? 2 : 0);
        assert(data.warm.scene.composer && data.warm.scene.hides && data.warm.scene.fx && data.warm.scene.projectile);
        assert(data.begin.reused && data.targetRestored);
        assert.equal(data.begin.compiles || total('compiles'), 0);
        assert.equal(data.begin.links + total('links'), 0);
      }
      if (ch === 'horizon') break;
      // Bypass the goals, keep the outro, teardown, nextCfg and the actual Next Chapter handler.
      await pg.evaluate(() => window.__dm.story.complete());
      await wait(() => window.__dm.state === 'end');
      assert(await pg.evaluate(() => !window.__dm._czWarm && !document.getElementById('e-next').classList.contains('hidden')));
      await pg.evaluate(() => document.getElementById('e-next').click());
    }
    await pg.evaluate(() => { window.__dm.setPaused(true); document.getElementById('p-quit').click(); });
    await wait(() => window.__dm.state === 'attract');
    assert(await pg.evaluate(() => !window.__dm._czWarm && !window.__dm.story));
    const {errors, stalls} = await pg.evaluate(() => JSON.parse(window.__dmDiag()).current);
    console.log('diagnostics', {errors, stalls:stalls.length});
    assert.deepEqual(errors, []);
    assert.deepEqual(t.errs, []);
  } finally {
    console.log('errs', JSON.stringify(t.errs), 'warnings',t.warns.slice(0,6));
    await t.stop();
  }
})().catch(e => { console.error('FAIL',e); process.exitCode=1; });
