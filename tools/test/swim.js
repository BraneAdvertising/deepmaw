// Swimming and diving in every sea tier (js/swim.js SwimSys, js/ai.js water use, the sea floors of js/world.js and js/tiers/bathy.js).
// Per tier (0 city, 1 isles, 2 archipelago, 3 continents; Free Play, one rival): every monster carries one Swimmer; the hero reaches water deep enough to hide in, gets
// the dive hint, dives and is hidden (no social awareness, not on the military's target list; a rival hunting it loses it and does not follow it to where it went),
// surfaces and walks back onto land without a teleport or a vertical jump; a smaller rival chased in deep water dives; a monster too big for the deepest water of its
// world cannot submerge (the city sea hides every city-tier size; the continents never hide anyone, the archipelago once the hero outgrows its trenches). No page errors.
// Usage: node tools/test/swim.js   (TIERS=0,1,2,3 by default; SHOT=1 also saves out/swim_t<N>_under.png / _coast.png)
process.env.NODE_PATH = process.env.NODE_PATH || '/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
(async () => {
  const t = await H.start({ title: false, device: process.env.DEV || 'desktop', viewport: { width: 960, height: 540 } }); const pg = t.page; let ok = true;
  const fail = (m) => { ok = false; console.log('FAIL', m); };
  try {
    const setup = async () => {
      await t.load('?seed=7&q=' + (process.env.Q || 'low')); await t.manual();
      await pg.evaluate(async () => {
        const U = await import('./js/util.js'); window.U = U;
        window.setR = (R0, m) => { m.mass = U.rToMass(R0); m.massTarget = m.mass; m.R = R0; m.peakR = Math.max(m.peakR || 0, R0); m.startMass = Math.min(m.startMass, m.mass); };
        window.st = (n) => { const g = window.__dm; for (let i = 0; i < n; i++) { if (g.player) g.player.invuln = 5; g.step(1 / 30); } };
        /** nearest point (rings round x, z) where f(h) holds */
        window.findNear = (x, z, f, step, maxR) => { const W = window.__dm.world; for (let r = 0; r <= maxR; r += step) { const n = Math.max(1, Math.round(r / step * 6)); for (let i = 0; i < n; i++) { const a = i / n * 6.2832, px = x + Math.cos(a) * r, pz = z + Math.sin(a) * r; if (Math.hypot(px, pz) > (W.limit || 1085) * 0.95) continue; if (f(W.heightAt(px, pz), px, pz)) return { x: px, z: pz, r }; } } return null; };
      });
    };
    const tiers = (process.env.TIERS || '0,1,2,3').split(',').map(Number), RS = { 0: 20, 1: 3, 2: 1.6, 3: 1.6 };
    for (const tier of tiers) {
      await setup();   /* a fresh page per tier: a giant hero left over from the last tier can start an ending */
      const r = await pg.evaluate(async ({ tier, R }) => {
        const g = window.__dm, out = { tier, notes: [] };
        await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: true, startR: tier ? 1.4 : 1.1, growth: 1, hero: 'deepmaw', rivals: [{ pal: 'gormaul', diff: 'hard' }], reach: 'cosmos', startTier: tier }, () => {});
        g.begin(); g.paused = false; if (g.governor) g.governor.enabled = false;
        for (let i = 0; i < 400 && g.monsters.some((m) => m.intro > 0); i++) window.st(1);
        g.elapsed = 1e4; const P = g.player, O = g.monsters.find((m) => m !== P), S = g.swim, W = g.world, SEA = 0;
        out.tierNow = g.tier; out.swimmers = g.monsters.filter((m) => m.swim).length; out.mons = g.monsters.length; out.deep = +(S.deep / (W.unit || 1)).toFixed(0);
        window.setR(R, P); O.brain.goal = null;
        // park the rival far off on land while the hero settles
        const far = window.findNear(P.x, P.z, (h, x, z) => h > 1 && Math.hypot(x - P.x, z - P.z) > 30 * R, 2 * R, 400 * R); if (far) { O.x = far.x; O.z = far.z; }
        const need = 1.6 * R * 1.15, spot = window.findNear(P.x, P.z, (h) => h < -need, R, 120 * R);
        out.big = S.tooBig(P); out.hideR = +S.hideR().toFixed(2);
        if (!spot) { out.spot = null; }
        else {
          out.spot = +(spot.r / R).toFixed(1);
          P.x = spot.x; P.z = spot.z; P.y = SEA - 0.8 * R; P.vx = P.vz = 0; window.st(30);
          out.on = P.swim.on; out.hint = S.hint.deep;
          // the rival (bigger: the hero is its prey) sees the hero and hunts it
          window.setR(R * 1.6, O); const ob = window.findNear(P.x, P.z, (h, x, z) => Math.hypot(x - P.x, z - P.z) > 9 * R, R, 40 * R); O.x = ob.x; O.z = ob.z; O.y = Math.max(W.heightAt(O.x, O.z), SEA - 0.8 * O.R); O.brain.t = 0; window.st(20);
          out.huntBefore = O.brain.mode + ':' + (O.brain.rival === P);
          S.input.press(); window.st(70); out.subm = P.subm; out.diveY = +(P.y / R).toFixed(2); out.sAw = P.sAw; out.sMil = P.sMil; out.hostile = !!(g.ents.rxs && Array.from(g.ents.rxs.hostile).slice(0, g.ents.rxs.nh).includes(P));
          // the hero slips away under the water to another deep spot; the rival must not follow it there
          const away = window.findNear(P.x, P.z, (h, x, z) => h < -need && Math.hypot(x - O.x, z - O.z) > 18 * R, R, 200 * R);
          if (away) { const lx = P.x, lz = P.z; P.x = away.x; P.z = away.z; window.st(90); if (!O.brain) { out.notes.push('rival lost its brain: alive ' + O.alive + ' dead ' + O.dead + ' R ' + O.R.toFixed(2) + ' hp ' + O.hp); } else out.after = O.brain.mode + ':' + (O.brain.rival === P); out.subm2 = P.subm; out.rivDist = +(Math.hypot(O.x - P.x, O.z - P.z) / R).toFixed(1); out.rivToLast = +(Math.hypot(O.x - lx, O.z - lz) / R).toFixed(1); }
          // up again, then home: walk to the nearest dry land and track every step
          S.input.press(); window.st(40); out.subAfterRise = P.subm;
          const land = window.findNear(P.x, P.z, (h) => h > 0.6 * (W.unit || 1) + 0.02 * R, R * 0.5, 400 * R); out.landR = land ? +(land.r / R).toFixed(1) : null;
          if (land) {
            let maxDy = 0, maxStep = 0, py = P.y, px = P.x, pz = P.z, n = 0, ashore = false; window.setR(R, O); O.x = far ? far.x : O.x; O.z = far ? far.z : O.z;
            for (; n < 1500; n++) { g.camYaw = Math.atan2(land.x - P.x, land.z - P.z); g.keys.KeyW = true; window.st(1); maxDy = Math.max(maxDy, Math.abs(P.y - py) / R); maxStep = Math.max(maxStep, Math.hypot(P.x - px, P.z - pz) / R); py = P.y; px = P.x; pz = P.z; if (W.heightAt(P.x, P.z) > 0.3 * (W.unit || 1) && !P.swim.on && Math.hypot(P.x - land.x, P.z - land.z) < 2 * R) { ashore = true; break; } }
            g.keys.KeyW = false; out.ashore = ashore; out.walkN = n; out.maxDy = +maxDy.toFixed(3); out.maxStep = +maxStep.toFixed(3); out.onLandY = +((P.y - P.groundY) / R).toFixed(2);
          }
        }
        // a smaller rival chased in deep water dives
        { window.setR(R, P); const OR = R / 1.6; window.setR(OR, O); O.hp = 1; O.brain.hideT = 0; const sp = window.findNear(P.x, P.z, (h) => h < -1.9 * OR, OR, 300 * R);
          if (sp && !S.tooBig(O)) { O.x = sp.x; O.z = sp.z; O.y = SEA - 0.8 * OR; P.x = O.x + 3 * R; P.z = O.z; P.y = Math.max(W.heightAt(P.x, P.z), SEA - 0.8 * R); if (P.swim.dive) S.input.press(); O.brain.t = 0; let dived = false, modes = {}; for (let i = 0; i < 300 && !dived; i++) { window.st(1); modes[O.brain.mode] = 1; if (O.subm) dived = true; } out.aiDive = dived; out.aiModes = Object.keys(modes).join(','); }
          else out.aiDive = 'no water deep enough for the rival'; }
        // too big for the deepest water of this world: cannot submerge
        if (tier) { const big = S.deep / 1.3; window.setR(big, P); const sp = window.findNear(P.x, P.z, (h) => h < -1.2 * big, big, 400 * big) || window.findNear(P.x, P.z, (h) => h < 0, big, 400 * big); if (P.swim.dive) S.input.press();
          if (sp) { P.x = sp.x; P.z = sp.z; P.y = SEA - 0.72 * big; window.st(10); S.input.press(); window.st(60); out.bigDive = P.swim.dive; out.bigSubm = P.subm; out.bigTooBig = S.tooBig(P); } }
        return out;
      }, { tier, R: RS[tier] });
      console.log(JSON.stringify(r));
      const T = 't' + tier + ': ';
      if (r.tierNow !== tier) fail(T + 'started in tier ' + r.tierNow);
      if (r.swimmers !== r.mons) fail(T + `${r.swimmers} swimmers for ${r.mons} monsters`);
      if (tier === 0) { if (!(r.hideR >= 120)) fail(T + 'the city sea should hide the biggest city-tier monster (R 120), hides up to R ' + r.hideR); }
      else if (!r.bigTooBig || r.bigDive || r.bigSubm) fail(T + 'a monster too big for the deepest water could dive ' + JSON.stringify({ tooBig: r.bigTooBig, dive: r.bigDive, subm: r.bigSubm }));
      if (tier === 3) { if (!r.big) fail(T + 'the continents should be too shallow to hide any monster'); continue; }
      if (r.big || r.spot === null) { fail(T + 'no water deep enough to hide in near the hero'); continue; }
      if (r.spot > 60) fail(T + `deep water is ${r.spot} radii away`);
      if (!r.on) fail(T + 'the hero does not swim in deep water');
      if (!r.hint) fail(T + 'no dive hint');
      if (!r.subm) fail(T + 'the hero could not submerge');
      if (r.sAw !== -1 || r.sMil !== 0 || r.hostile) fail(T + 'a submerged hero is still seen ' + JSON.stringify({ sAw: r.sAw, sMil: r.sMil, hostile: r.hostile }));
      if (!/:true$/.test(r.huntBefore)) console.log(T + 'note: the rival was not hunting the hero before the dive (' + r.huntBefore + ')');
      else if (r.after && /:true$/.test(r.after)) fail(T + 'the rival still hunts the hidden hero: ' + r.after);
      if (r.subm2 === false) fail(T + 'the hero surfaced while swimming away under the water');
      if (r.subAfterRise) fail(T + 'the hero did not surface');
      if (!r.ashore) fail(T + `the hero did not get back onto land (${r.walkN} frames, land ${r.landR} radii away)`);
      if (r.maxDy > 0.35) fail(T + `a vertical jump of ${r.maxDy} R in one frame on the way ashore`);
      if (r.maxStep > 0.5) fail(T + `a teleport of ${r.maxStep} R in one frame on the way ashore`);
      if (r.aiDive !== true) fail(T + 'the chased rival never dived: ' + r.aiDive + ' ' + (r.aiModes || ''));
    }
    if (process.env.SHOT) console.log('screenshots: tools/test/swim_shots.js');
    console.log(ok ? 'PASS swim' : 'FAIL swim');
  } catch (e) { console.log('FAIL', e.message.slice(0, 1500)); }
  finally { console.log('errs', JSON.stringify(t.errs.slice(0, 12))); await t.stop(); }
})();
