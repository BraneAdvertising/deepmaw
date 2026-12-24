// RAYSOUND: the heat ray held for 10 s on the houses of the town (owner: "it just sounds like thousands of small ticks, removes background noise like police cars and sirens").
// 1. The real game is run (R 20, town, army and police on, the ray held for 10 s and swept over the block) and every sound it asks for is written down with its time and place.
// 2. That list is played through the real sound engine offline, 2.6 s before the ray, 10 s with it, 4 s after it. A siren is asked for three times, one after the other, beside the hero; its recording is replaced by a tone of 3141 Hz of the same
//    level, so that the siren can be measured inside the finished mix (what the speakers get) before, during and after the ray.
// Checks: at most 6 single sounds of breaking start per second under the ray; at most 5 of them at once; no voice of the town is ever thrown out, no siren refused (of screams three at once are enough); the siren is at most 6 dB lower during the ray
// and back within 1.5 dB half a second after it; a continuous sound is there while things break and gone afterwards.
// H_ROOT=<other tree>: the engine of another build with the same list (REC=<file> reuses a list; a list is always written to out/raysound.json). STORM=3 lays the list over itself three times.
const fs = require('fs'), path = require('path'), H = require('./h.js'), lab = require('../dev/sndlab.js');
const DEB = ['pop', 'impact', 'crumble', 'debris', 'glass', 'crunch', 'sizzle', 'metal', 'topple', 'shatter', 'fire', 'zap', 'bones', 'collapse', 'explode', 'boom', 'groan', 'rumble', 'f_pickup'], TOWN = ['siren', 'sirenPolice', 'police', 'ambulance', 'scream', 'crowd', 'horn', 'carAlarm', 'boatHorn', 'megaphone', 'ooh', 'gasp', 'alarm'];
async function record() {
  const t = await H.start({ title: false, viewport: { width: 320, height: 180 } }), pg = t.page;
  try {
    await t.load('?seed=7&q=low'); await pg.mouse.click(100, 90); await t.manual(); await pg.evaluate(() => window.__dm.audio.init());
    return await pg.evaluate(async () => {
      const g = window.__dm, A = g.audio; await g.build({ mode: 'free', seed: 7, mood: 'day', size: 1, density: 1, timer: 0, military: true, startR: 20, growth: 1, hero: 'deepmaw', rivals: [], reach: 'cosmos', startTier: 0 }, () => {}); g.begin(); g.paused = false; const P = g.player, S = new Set();
      for (const a of g.city.bgrid.values()) for (const b of a) S.add(b); let best = null, bs = -1; for (const b of S) { const x = (b.x0 + b.x1) / 2, z = b.z1 + 30; let n = 0; for (const c of S) { const dx = (c.x0 + c.x1) / 2 - x, dz = z - (c.z0 + c.z1) / 2; if (dz > 10 && dz < 130 && Math.abs(dx) < dz) n += c.count; } if (n > bs) { bs = n; best = [x, z]; } }
      const put = () => { P.x = best[0]; P.z = best[1]; P.y = g.world.heightAt(P.x, P.z); P.vx = P.vz = 0; }; P.lvl.breath = 3; put(); P.yaw = g.camYaw = Math.PI; g.step(1 / 30); g.render(1 / 30);
      const log = []; let T = 0, t0 = -1, on = false; const rec = (n, x, z, v, r, src) => { if (t0 >= 0) log.push([+(T - t0).toFixed(3), n, x == null ? null : +x.toFixed(1), z == null ? null : +z.toFixed(1), v === undefined ? 1 : +(+v).toFixed(2), r === undefined || r === null ? null : +(+r).toFixed(2), src ? 1 : 0]); };
      A.play = rec; A.feel = (n, a, b) => rec('f:' + n, a || 0, b || 0, 1); A.beamSnd = (k, o) => { if (k === P) { if (o && t0 < 0) { t0 = T; } on = o; } }; const c0 = [...S].reduce((a, b) => a + b.count, 0); let lit = 0;
      for (let i = 0; i < 700 && (t0 < 0 || T - t0 < 10); i++) { T = i / 30; g.keys.KeyF = true; P.heat = 1; P.heatLock = 0; put(); g.camYaw = Math.PI + 0.7 * Math.sin(i / 40); g.step(1 / 30); if (i % 30 === 0) g.render(1 / 30); if (t0 >= 0 && on) lit++; }
      const c = A.cam; return { log, lit: lit / 30, broken: c0 - [...S].reduce((a, b) => a + b.count, 0), P: [P.x, P.z, P.R], cam: { x: c.x, z: c.z, yaw: c.yaw, R: c.R, h: c.h, L: c.L, hr: c.hr } };
    });
  } finally { await t.stop(); }
}
(async () => {
  let fails = 0; const ok = (c, m, o) => { console.log((c ? 'PASS ' : 'FAIL ') + m + (o ? ' ' + JSON.stringify(o) : '')); if (!c) fails++; };
  const D = process.env.REC ? JSON.parse(fs.readFileSync(process.env.REC)) : await record(); if (!process.env.REC) fs.writeFileSync(path.join(H.OUT, 'raysound.json'), JSON.stringify(D));
  console.log(`recorded: the ray held for ${D.lit.toFixed(1)} s, ${D.broken} pieces of house broken, ${D.log.length} sounds asked for, ${D.log.filter((q) => DEB.includes(q[1]) || q[1] === 'f:pickup').length} of them of breaking`);
  ok(D.lit > 9 && D.broken > 100 && D.log.length > 40, 'the ray was held for 10 s and broke houses'); delete process.env.H_PORT; const L = await lab.open();
  try {
    const r = await L.run(async ({ D, DEB, TOWN, storm }) => {
      const B = 2.7, END = B + 10, st = { start: {}, stolen: {}, refused: {} }, P = { x: D.P[0], z: D.P[1], R: D.P[2], palKey: 'deepmaw', isPlayer: true, id: 0, alive: true, breathOn: true }, inc = (o, n) => { if (/siren|police|ambulance/i.test(n)) o.siren = (o.siren || 0) + 1; const k = DEB.includes(n) ? 'breaking' : TOWN.includes(n) ? 'town' : 'other'; o[k] = (o[k] || 0) + 1; }, S = ['scream', 'scream_m2', 'scream_w1', 'scream_w4', 'atomic', 'stomp', 'gulp', 'bone1', 'bone2', 'bone3', 'grab', 'crumble', 'laser_init', 'growl'];
      let seed = 7; const r0 = Math.random; Math.random = () => { seed = (seed * 16807) % 2147483647; return (seed - 1) / 2147483646; }; let now = 0, maxDeb = 0, at = ''; const ev = [[B, (A) => A.beamSnd(P, true, P.x, P.z)], [END - 0.05, (A) => { A.__ray = !!(A.beamS && A.beamS.get(P) && !A.beamS.get(P).done); }], [END, (A) => A.beamSnd(P, false)]];
      for (let k = 0; k < storm; k++) for (const [t, n, x, z, v, q, src] of D.log) { if (/^(siren|roar|levelup|f:(chapter|showdown|beat|woosh))/.test(n)) continue; ev.push([B + ((t + k * 0.31) % 9.95), (A) => (n.startsWith('f:') ? A.feel(n.slice(2), x, z) : A.play(n, x, z, v, q === null ? undefined : q, src ? P : null))]); }
      for (const t of [0.05, 5.6, 11.2]) ev.push([t, (A) => A.play('siren', P.x + 1.1 * D.cam.L, P.z, 1)]);
      for (let i = 1; i < 16.6 * 30; i++) ev.push([i / 30, (A, c) => { now = c.currentTime; A.follow(); if (A.crushTick) A.crushTick(1 / 30); if (now > B && now < END) { const v = A.vl.filter((o) => DEB.includes(o.name)); if (v.length > maxDeb) { maxDeb = v.length; at = now.toFixed(1) + ' s: ' + v.map((o) => o.name + ' ' + (now - o.t).toFixed(2)).join(', '); } } }]);
      const { buf, A } = await LAB.render({ dur: 16.8, R: P.R, smp: S, ev, pre: (A, c) => {
        const n = 6 * LAB.SR, b = c.createBuffer(1, n, LAB.SR), d = b.getChannelData(0); for (let i = 0; i < n; i++) d[i] = 0.2 * Math.sin(2 * Math.PI * 3141 * i / LAB.SR); A.smp.police = b; A.last.sirenS = A.last.screamS = -9; const k = D.cam; A.setListener(k.x, k.z, k.yaw, k.R, k.h, k.L, k.hr); A._sc.danger = 0;
        const vb = A.vBegin.bind(A), vs = A.vSteal.bind(A); A.vBegin = (nm, ...a) => { const r = vb(nm, ...a), t = c.currentTime; if (t >= B && t < END) inc(r ? st.start : st.refused, nm); return r; }; A.vSteal = (r) => { inc(st.stolen, r.name); return vs(r); }; } }); Math.random = r0;
      const x = buf.getChannelData(0), y = buf.getChannelData(1), tone = (a, b) => { const v = []; for (let t = a; t < b; t += 0.1) { const i0 = Math.floor(t * LAB.SR), N = 9600; let e = 0; for (const s of [x, y]) { let re = 0, im = 0; for (let i = 0; i < N; i++) { const w = 2 * Math.PI * 3141 * i / LAB.SR, h = 0.5 - 0.5 * Math.cos(2 * Math.PI * i / N); re += s[i0 + i] * h * Math.cos(w); im += s[i0 + i] * h * Math.sin(w); } e += (re * re + im * im) / (N * N / 16); } v.push(10 * Math.log10(e + 1e-12)); } v.sort((p, q) => p - q); return Math.round(10 * v[v.length >> 1]) / 10; };
      return { ray: LAB.measure(buf, END - 1.5, END - 0.1).S, rayOn: !!A.__ray, st, maxDeb, at, siren: { before: tone(0.6, 2.4), during: tone(B + 0.6, END - 0.4), after: tone(END + 0.5, END + 1.9) }, mix: { before: LAB.measure(buf, 0.5, 2.6).S, during: LAB.measure(buf, B + 0.5, END).S, after: LAB.measure(buf, END + 1.2, 16).S }, pk: LAB.measure(buf).pk, bed: !!A.rubL, hasBed: !!A.crushTick };
    }, { D, DEB, TOWN, storm: +(process.env.STORM || 1) });
    const n = (r.st.start.breaking || 0) / 10; console.log('sounds started per second under the ray:', JSON.stringify(Object.fromEntries(Object.entries(r.st.start).map(([k, v]) => [k, v / 10]))), 'thrown out:', JSON.stringify(r.st.stolen), 'refused:', JSON.stringify(r.st.refused));
    ok(n <= 6, `single sounds of breaking per second: ${n}`); ok(r.maxDeb <= 5, `voices of breaking at once: ${r.maxDeb} (${r.at})`); ok(!r.st.stolen.town && !r.st.refused.siren, 'no voice of the town thrown out, no siren refused');
    ok(r.siren.during > r.siren.before - 6 && Math.abs(r.siren.after - r.siren.before) < 1.5, 'the siren in the mix (dB): before, during, after the ray', r.siren); ok(r.rayOn, 'the ray is still heard after 10 s'); ok(r.hasBed && !r.bed, 'one continuous sound while things break, gone afterwards'); ok(r.pk < 1, `no clipping, peak ${r.pk}`); console.log('whole mix (LUFS)', JSON.stringify(r.mix)); ok(!L.errs.length, 'no errors ' + L.errs.slice(0, 2).join(' | '));
  } catch (e) { ok(false, 'crashed ' + (e.stack || e)); } finally { await L.close(); }
  console.log(fails ? `RESULT ${fails} failed` : 'RESULT all passed'); process.exit(fails ? 1 : 0);
})();
