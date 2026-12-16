// node tools/test/cosmic.js    Continue into 12, Next Chapter into 13, then quit.
// CH=world includes 11 -> 12. CH=horizon starts 13 directly. Q=medium or KAIJU=1 exercise bloom/AO or GLBs.
// METAL=1 on macOS requests hardware. Check the printed renderer. No timing thresholds.
const H = require('./h.js'), assert = require('node:assert/strict');
const { CH = 'solar', Q = 'low', METAL, KAIJU = '0' } = process.env;

// Install while still on the title screen. Waiting for play before attaching would miss the first rAF.
async function instrument(first) {
  const { CHAPTERS } = await import('./js/story.js');
  const { kindsOfTier } = await import('./js/tiers/kit.js');
  const { Cosmic } = await import('./js/story_cosmic.js');
  const g = window.__dm, r = g.renderer, gl = r.getContext();
  const now = () => performance.now(), ms = t => +(now() - t).toFixed(1);
  let report, phase, warm, last;
  const bucket = () => ({ compiles: 0, links: 0, reflect: 0, buffers: 0, textures: 0 });
  function wrap(obj, key, fn) {
    const orig = obj[key].bind(obj);
    obj[key] = (...args) => fn(orig, ...args);
  }
  // Program totals can hide a dispose + replacement. Count links and r170's first uniform scan directly.
  const counters = { linkProgram: 'links', bufferData: 'buffers', texStorage2D: 'textures', getProgramParameter: 'reflect' };
  for (const [key, label] of Object.entries(counters)) {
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
      phase.compiles++;
      if (obj === g.scene) phase.scene = {
        composer: r.getRenderTarget() === g.composer.readBuffer,
        hides: g.monsters.every(m => m.model.cosmic && m.model.m === 3),
        fx: g._czWarm?.mats.length, projectile: !!g.projMesh
      };
    }
    return call(obj, ...args);
  });
  wrap(r, 'compileAsync', (call, ...args) => {
    const start = now(), pending = call(...args);
    if (phase) phase.submitMs = ms(start);
    return pending;
  });
  wrap(r, 'render', (call, ...args) => {
    if (!report || phase !== report.warm || args[0] !== g.scene) return call(...args);
    phase.offscreen = r.getRenderTarget() === g.composer.readBuffer;
    const start = now(), result = call(...args);
    phase.drawMs = ms(start);
    return result;
  });
  wrap(g, 'warmup', async call => {
    if (!g.cfg.cosmic) return call();
    report = window.trace = { ch: g.cfg.story, warm: bucket(), begin: bucket(), frames: [], playFrames: 0 };
    phase = report.warm;
    const rt = g.composer.readBuffer, vp = rt.viewport.clone(), prev = r.getRenderTarget(), start = now();
    await call();
    phase.ms = ms(start);
    phase.programs = r.info.programs.length;
    report.restored = r.getRenderTarget() === prev && vp.equals(rt.viewport) && g.t === 0;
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
    report.buildMs = +g.buildStats.total.toFixed(1);
    report.compileMs = +g.buildStats.compile.toFixed(1);
    report.maxBuildStep = [g.buildStats.maxStepAt, +g.buildStats.maxStep.toFixed(1)];
    report.models = g.monsters.filter(m => m.model.kz?.cur).length;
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
      report.ready = g.state === 'play' && !!g.story.cosmic && !g.paused;
      report = phase = warm = null;
    }
  });
  const done = CHAPTERS.slice(0, CHAPTERS.findIndex(c => c.id === first)).map(c => c.id);
  localStorage.setItem('dm_story', JSON.stringify({ done, seen: true }));
  document.getElementById('menu').classList.remove('hidden');
  document.querySelector('.mode[data-m="story"]').click();
  document.querySelector('.chap[data-sm="cont"]').click();
  return { ...JSON.parse(window.__dmDiag()).current.dev, parallel: !!gl.getExtension('KHR_parallel_shader_compile') };
}

// WebGL error flags belong to the context, which survives the menu, builds and outros.
// Drain all pending flags in the same task as the click, before any chapter work runs.
function chapterBoundary(button) {
  const gl = window.__dm.renderer.getContext(), errors = [];
  for (let code = gl.getError(); code !== gl.NO_ERROR; code = gl.getError()) errors.push(code);
  if (!button) return { ...window.trace, glErrors: errors };
  document.getElementById(button).click();
  return errors;
}

async function enterChapter(pg, ch, button) {
  const glBefore = await pg.evaluate(chapterBoundary, button);
  if (glBefore.length) console.log('WebGL errors before', ch, glBefore);
  if (ch === 'world') {
    await pg.waitForFunction(() => window.__dm.story?.ch.id === 'world' && !window.__dm.cine.active, null, { timeout: 180000 });
    return;
  }
  await pg.waitForFunction(id => window.trace?.ch === id && window.trace.ready, ch, { timeout: 180000 });
  const trace = await pg.evaluate(chapterBoundary);
  assert.deepEqual(trace.glErrors, [], 'WebGL errors during ' + ch + ' startup');
  return { ...trace, glBefore };
}

function check({ frames, ...data }) {
  const peak = key => Math.max(...frames.map(f => f[key]));
  const total = key => frames.reduce((n, f) => n + f[key], 0);
  const first = frames[0], { warm, begin } = data;
  const live = Object.fromEntries(['compiles', 'links', 'reflect', 'buffers', 'textures'].map(k => [k, total(k)]));
  console.log(data.ch, JSON.stringify({ ...data, frames: frames.length, first, live,
    maxMs: { gap: peak('gapMs'), step: peak('stepMs'), render: peak('renderMs') } }));
  assert.equal(data.tier, data.ch === 'solar' ? 4 : 5);
  assert.equal(data.shortFx, 0, 'space geometry must supply aFx for every vertex');
  assert.equal(data.card, 'story-card');
  assert.equal(data.models, KAIJU === '1' ? 2 : 0);
  assert(warm.scene.composer && warm.scene.hides && warm.scene.fx && warm.scene.projectile);
  assert(warm.offscreen && warm.reflect && warm.buffers && warm.textures);
  assert(begin.reused && data.restored);
  for (const k of ['compiles', 'links', 'reflect']) assert.equal(begin[k] + live[k], 0, 'late ' + k);
  // Effects can allocate buffers later in the entrance. The first frame should already have everything.
  assert.equal(first.buffers + first.textures, 0, 'first-frame GPU allocations');
}

module.exports = { enterChapter };
if (require.main === module) (async () => {
  const chapters = ['world', 'solar', 'horizon'];
  assert(chapters.includes(CH));
  const t = await H.start({ metal: METAL === '1', viewport: { width: 800, height: 450 } });
  const pg = t.page, wait = (fn, arg) => pg.waitForFunction(fn, arg, { timeout: 180000 });
  try {
    await t.load(`?seed=7&beta=0&q=${Q}&kaiju=${KAIJU}`);
    await wait(() => window.__dm.frameN > 1);
    console.log('browser', t.b.version(), Q, await pg.evaluate(instrument, CH));
    for (const ch of chapters.slice(chapters.indexOf(CH))) {
      const trace = await enterChapter(pg, ch, ch === CH ? 'm-start' : 'e-next');
      if (trace) check(trace);
      if (ch === 'horizon') break;
      // Bypass the goals, keep the outro, teardown, nextCfg and the actual Next Chapter handler.
      await pg.evaluate(() => window.__dm.story.complete());
      await wait(() => window.__dm.state === 'end');
      assert(await pg.evaluate(() => !window.__dm._czWarm && !document.getElementById('e-next').classList.contains('hidden')));
    }
    await pg.evaluate(() => { window.__dm.setPaused(true); document.getElementById('p-quit').click(); });
    await wait(() => window.__dm.state === 'attract');
    assert(await pg.evaluate(() => !window.__dm._czWarm && !window.__dm.story));
    const { errors, stalls } = await pg.evaluate(() => JSON.parse(window.__dmDiag()).current);
    console.log('diagnostics', { errors, stalls: stalls.map(s => [s.gapMs, s.stepMs, s.renderMs, s.after?.mode]) });
    assert.deepEqual(errors, []);
    assert.deepEqual(t.errs, []);
  } finally {
    console.log('errs', JSON.stringify(t.errs), 'warnings', t.warns.slice(0, 6));
    await t.stop();
  }
})().catch(e => { console.error('FAIL', e); process.exitCode = 1; });
