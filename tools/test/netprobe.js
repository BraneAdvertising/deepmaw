// helpers of the online tests that run inside the page (installed by install(m))
exports.install = (m) => m.both(() => {
  const g = window.__dm, W = window; W.g = g; const n = g.net;
  W.me = g.player; W.H = g.monsters.find((x) => x.id === 0); W.G = g.monsters.find((x) => x.id === 1); W.oth = me === H ? G : H;
  /** size of a monster, on this PC */
  W.size = (x, R) => { const M = x.mass / x.R ** 3 * R ** 3; x.mass = x.massTarget = M; x.R = x.peakR = R; x.startMass = Math.min(x.startMass, M * 0.5); x.lastTier = x.tierOf(R); };
  /** open the fight, no truce */
  W.war = () => { g.elapsed = Math.max(g.elapsed, 1e4); g.t += 0; g.milT = 1e9; };
  /** puts my own monster somewhere (the other PC follows the report) */
  W.put = (x, z, yaw) => { me.x = x; me.z = z; me.yaw = yaw; me.vx = me.vz = me.kx = me.kz = 0; me.y = g.ents.groundY(x, z); g.camYaw = yaw; g.camCur = null; };
  W.keysOff = () => { for (const k in g.keys) g.keys[k] = false; g.mouse.down = 0; };
  W.see = (x) => ({ x: +x.x.toFixed(2), y: +x.y.toFixed(2), z: +x.z.toFixed(2), R: +x.R.toFixed(3), hp: +x.hp.toFixed(3), down: +(x.downed || 0).toFixed(2), stun: +x.stun.toFixed(2), alive: x.alive, sw: !!x.swallowed, body: x.body ? x.body.L.map((p) => +p.len.toFixed(2)).join() : '', breath: !!x.breathOn, sweep: x.sw ? x.sw.kind || 1 : 0, dive: x.swim ? [x.swim.on ? 1 : 0, x.swim.dive ? 1 : 0, x.subm ? 1 : 0].join('') : '' });
  W.both = () => ({ t: +g.elapsed.toFixed(1), H: see(H), G: see(G) });
});
/** the same instant on both sides */
exports.look = async (m) => { const [h, g] = await m.both(() => both()); return { h, g }; };
exports.line = (L) => ['H', 'G'].map((k) => `${k}: host sees ${JSON.stringify(L.h[k])}\n   guest sees ${JSON.stringify(L.g[k])}`).join('\n');
