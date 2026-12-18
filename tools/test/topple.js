// A blast in an empty patch of the spatial hash. The last two lamps share
// a cell but only one lies inside the outer edge of the wave.
const boot = require('./boot.js');
boot({ mode:'free', startR:2 }, async (t, run) => {
  await run(() => {
    const x = 4000, z = 4000, y = 4, D = g.destroy;
    const add = (kind, dx, dz, yaw) => g.ents.add(kind, x+dx, y, z+dz, {yaw});
    const front = add('lamp', 0, 8, 0), side = add('lamp', 0, 12.99, Math.PI/2);
    const safe = add('lamp', 0, 13.01, 0), signal = add('trafficlight', -6, -6, .36);
    const hit = [front, side, signal];
    const n = g.nukes.spawn(x, y, z, 10, g.player);
    let early = false, launched = false, lowest = Infinity, sparks = 0;
    const saved = g.fx.sparks;
    g.fx.sparks = () => sparks++;
    for (let i=0; i<300; i++) {
      g.nukes.tick(n, 1/60);
      D.tickTopples(1/60);
      for (const e of hit) {
        if (e.fallen && Math.hypot(e.x-x,e.z-z) > n.wave) early = true;
        if (e.phys) launched = true;
        const m = e.k.batch.mesh.instanceMatrix.array, j = e.slot*16;
        const p = e.k.geo.attributes.position.array;
        for (let k=0; k<p.length; k+=3) {
          lowest = Math.min(lowest, m[j+1]*p[k] + m[j+5]*p[k+1] + m[j+9]*p[k+2] + m[j+13] - y);
        }
      }
    }
    g.fx.sparks = saved;
    ok('blast reaches only the swept area', !early && !safe.fallen && !safe.phys && side.fallen);
    ok('poles settle once without being launched', !launched && sparks===3 && hit.every(e=>e.top?.s===2 && !D.topple(e,1,0)), sparks);
    ok('pole and arm stay above pavement', lowest > -1e-4 && front.top.a < side.top.a && side.top.a <= Math.PI/2, lowest);
    ok('diagonal fall points away from blast', Math.abs(signal.top.ux+Math.SQRT1_2)<1e-6 && Math.abs(signal.top.uz+Math.SQRT1_2)<1e-6);
    ok('broken lamps go dark', front.tint!==safe.tint && side.tint===front.tint);

    const leaning = add('lamp', 0, 20, 0), removed = add('lamp', 0, 24, 0);
    const near = g.city.nearBuildings;
    g.city.nearBuildings = () => [{x0:x+4, x1:x+10, z0:z+16, z1:z+22, baseY:y, topY:y+10, ny:3, solidAt:()=>true}];
    D.topple(leaning, 1, 0);
    g.city.nearBuildings = near;
    D.topple(removed, 0, 1, .1);
    g.ents.remove(removed);
    for (let i=0; i<60; i++) D.tickTopples(1/30);
    ok('wall stops the fall and removed props leave the queue', leaning.top.s===2 && leaning.top.wall?.reach < 4 &&
      leaning.top.a < .65 && !D.topples.some(q=>q.e===removed));
  });
});
