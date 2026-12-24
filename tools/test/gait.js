// GAIT (js/weight.js, js/kaijuAnim.js): what the feet of the four monsters do, at R 1, 8 and 40, measured by tools/dev/gait.js (numbers only).
//  walk, wade: planted soles stay where they are, swinging feet are carried clear of the ground, no foot goes under it, the step rate is the slow one the owner likes.
//  turn: the feet are set down round the turn instead of skating. stop, stand: the feet stay put.
// Usage: node tools/test/gait.js   (V=1 prints every number; R=8 one size only)
const { spawnSync } = require('child_process'), fs = require('fs'), path = require('path'); const dev = path.join(__dirname, '..', 'dev'), tag = 'test' + (process.env.H_PORT || '');
const r = spawnSync('node', [path.join(dev, 'gait.js')], { env: { ...process.env, PIC: '0', TAG: tag, SERVE: '', JS: '' }, encoding: 'utf8', timeout: 900000, maxBuffer: 1e8 }), f = path.join(dev, 'out', 'gait_' + tag + '.json'); let ok = true, n = 0;
const ck = (c, m, d) => { if (c) { n++; if (process.env.V) console.log('PASS', m, d); } else { ok = false; console.log('FAIL', m, d); } };
if (/^(ERR|errs)/m.test(r.stdout || '') || !fs.existsSync(f)) { console.log('FAIL gait', (r.stdout || '').slice(-900), (r.stderr || '').slice(-300)); process.exit(1); }
const D = JSON.parse(fs.readFileSync(f, 'utf8')); fs.unlinkSync(f);
/* steps per second of the walk before the feet were reworked: never more */
const CAD = { '1/deepmaw': 2.39, '1/ferrox': 1.79, '1/gormaul': 1.79, '1/skritch': 1.79, '8/deepmaw': 1.22, '8/ferrox': 0.98, '8/gormaul': 0.98, '8/skritch': 0.98, '40/deepmaw': 0.9, '40/ferrox': 0.68, '40/gormaul': 0.68, '40/skritch': 0.68 };
for (const k in D) { const o = D[k], [R, act, sp] = k.split('/'), q = sp === 'gormaul' || sp === 'skritch', c = CAD[R + '/' + sp]; ck(!o.err && Number.isFinite(o.slip + o.jerk + o.hovM), k + ': finite', o.err); ck(o.hovM > -0.09, k + ': no foot under the ground', o.hovM); if (c) ck(o.cad <= c * 1.03, k + ': steps no quicker than before', [o.cad, c]);
  if (act === 'walk') { ck(o.slip < (q ? 0.45 : 0.2), k + ': planted feet stay (all feet, per radius walked)', o.slip); ck(o.skim < 0.35, k + ': swinging feet clear the ground', o.skim); }
  if (act === 'wade') ck(o.slip < (q ? 0.45 : 0.25), k + ': feet stand on the sea bed', o.slip);
  if (act === 'turn') ck(o.slip < (R === '1' ? (q ? 3.2 : 1.6) : q ? 1.7 : 0.9), k + ': feet step round the turn (radii per second)', o.slip);
  if (act === 'stop' || act === 'stand') ck(o.slip < 0.4, k + ': feet stay when it stops', o.slip); }
ck(n > 60 || process.env.R, 'all of them were measured', n); console.log(ok ? 'PASS gait ' + n : 'FAIL gait'); process.exit(ok ? 0 : 1);
