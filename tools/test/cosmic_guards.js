// Exercise the chapter checks in isolation so deliberate failures never contaminate a measurement.
const H = require('./h.js'), assert = require('node:assert/strict');
const { enterChapter } = require('./cosmic.js');

async function checkAttribution(pg) {
  const { invalidEnum, invalidValue } = await pg.evaluate(() => {
    const gl = document.createElement('canvas').getContext('webgl2');
    window.__dm = { renderer: { getContext: () => gl } };
    document.getElementById('m-start').onclick = () => { window.trace = { ch: 'solar', ready: true }; };
    document.getElementById('e-next').onclick = () => {
      gl.enable(-1);   // actual error in the next chapter's startup
      window.trace = { ch: 'horizon', ready: true };
    };
    gl.lineWidth(-1); gl.enable(-1);   // two distinct pending menu errors
    return { invalidEnum: gl.INVALID_ENUM, invalidValue: gl.INVALID_VALUE };
  });
  const solar = await enterChapter(pg, 'solar', 'm-start');
  assert.deepEqual(solar.glBefore.sort(), [invalidEnum, invalidValue].sort());
  assert.deepEqual(solar.glErrors, []);
  await pg.evaluate(() => window.__dm.renderer.getContext().lineWidth(-1));   // outro
  await assert.rejects(enterChapter(pg, 'horizon', 'e-next'), error => {
    assert.match(error.message, /WebGL errors during horizon startup/);
    assert.deepEqual(error.actual, [invalidEnum]);
    return true;
  });
  console.log('PASS menu and outro errors separated from startup, new startup error caught');
}

// Use the real Game -> Story -> Cosmic path with a controllable renderer and clock.
async function warmupCases() {
  const { Game } = await import('./js/game.js'), { Cosmic } = await import('./js/story_cosmic.js');
  const THREE = await import('three');
  const delay = window.setTimeout, now = performance.now, results = {};
  let clock = 0;
  // Advance past the eight-second deadline on the first timer tick.
  performance.now = () => clock;
  window.setTimeout = (fn, ms, ...args) => delay(() => { clock += 8001; fn(...args); }, 0);
  try {
    for (const mode of ['compileTimeout', 'fenceTimeout', 'failed', 'lost', 'missing', 'parallel', 'signaled']) {
      const calls = results[mode] = [], programs = [], original = {}, group = new THREE.Group();
      let target = original, finish;
      const gl = Object.assign(Object.create(WebGL2RenderingContext.prototype), {
        fenceSync: () => mode === 'missing' ? null : {},
        flush() {}, isContextLost: () => mode === 'lost',
        clientWaitSync(fence, flags, timeout) {
          calls.push('poll ' + timeout);
          if (mode === 'fenceTimeout') return this.TIMEOUT_EXPIRED;
          if (mode === 'failed') return this.WAIT_FAILED;
          return mode === 'parallel' ? this.ALREADY_SIGNALED : this.CONDITION_SATISFIED;
        },
        deleteSync() { calls.push('delete'); }
      });
      const renderer = {
        getContext: () => gl, info: { programs }, getRenderTarget: () => target, setRenderTarget(rt) { target = rt; },
        extensions: { has: () => mode === 'parallel' || mode === 'compileTimeout' },
        compileAsync() {
          calls.push('compile');
          programs.push({ program: {}, getUniforms() { calls.push('reflect'); } });
          if (mode === 'compileTimeout') return new Promise(resolve => { finish = resolve; });
          return Promise.resolve();
        },
        render() { calls.push('draw'); }
      };
      const g = {
        cfg: { story: 'solar' }, renderer, scene: new THREE.Scene(), world: { layers: [] }, grp: new THREE.Group(),
        player: { x: 0, y: 0, z: 0, R: 1, yaw: 0 }, composer: { readBuffer: { viewport: new THREE.Vector4() } },
        nukes: { warmGroup: () => group }, ensureProjMesh() {}, runSliced: Game.prototype.runSliced
      };
      await Game.prototype.warmup.call(g);
      if (finish) { finish(); await new Promise(resolve => delay(resolve, 0)); }   // a late compile must not revive the warm draw
      if (target !== original || group.parent || g.nukes._warm !== group || !g._czWarm) throw Error('cleanup: ' + mode);
      Cosmic.unwarm(g);
    }
  } finally { window.setTimeout = delay; performance.now = now; }
  return results;
}

(async () => {
  const t = await H.start(), pg = t.page;
  try {
    // Load the real controls and module map without starting the game's frame loop.
    await pg.route('**/js/main.js', route => route.fulfill({ contentType: 'application/javascript', body: '' }));
    await pg.goto(`http://localhost:${H.PORT}/index.html`);
    await checkAttribution(pg);
    const results = await pg.evaluate(warmupCases);
    const poll = ['poll 0', 'delete'], draw = ['reflect', 'draw'];
    assert.deepEqual(results, {
      compileTimeout: ['compile'], fenceTimeout: ['compile', ...poll], failed: ['compile', ...poll],
      lost: ['compile', 'delete'], missing: ['compile'],
      parallel: ['compile', ...draw, ...poll], signaled: ['compile', ...poll, ...draw, ...poll]
    });
    assert.deepEqual(t.warns.filter(w => w.includes('shader warmup failed')), []);
    assert.deepEqual(t.errs, []);
    console.log('PASS compile and fence timeouts, failed/lost/missing fences, both ready paths and cleanup');
  } finally { await t.stop(); }
})().catch(e => { console.error('FAIL', e); process.exitCode = 1; });
