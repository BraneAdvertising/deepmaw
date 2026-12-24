// NOBODY APPEARS NEXT TO THE PLAYER. Every place that puts a monster somewhere (a start, the change of world, a rival brought back in the story) keeps this distance; test: tools/test/spawn.js.
// Growing out of the continents every rival used to stand one or two body lengths beside the hero, and one that "followed" it in chapter 11 came back at four.
/** the least distance between the hero and a monster that is put into the world: it grows with both of them */
export const minGap = (g, P, m) => gapOf(g, P.R, m.R);
export const gapOf = (g, Rp, Rm) => (g.tier > 0 ? 10 * (Rp + Rm) : 8 * (Rp + Rm) + 25);
/** moves every living rival that stands nearer than that away: behind the hero if there is room (out of its sight), on land where the world has land, never into another monster */
export function apart(g, list) {
  const P = g.player, w = g.world; if (!P || !w) return 0; let n = 0; const lim = (w.limit || w.E || 1e9) * 0.94, land = (x, z) => { try { return g.tier > 3 || (w.isLand ? w.isLand(x, z) : w.heightAt(x, z) > 0.2); } catch (e) { return true; } };
  for (const m of list || g.monsters) {
    if (m === P || !m.alive || m.human || m.leftBehind || m.isRemote) continue; const gap = minGap(g, P, m); if (Math.hypot(m.x - P.x, m.z - P.z) >= gap) continue; let best = null, bs = -1e9;
    for (let k = 0; k < 60; k++) {
      const a = P.yaw + Math.PI + (k % 2 ? 1 : -1) * Math.ceil((k % 20) / 2) * 0.31, d = gap * (1.03 + 0.12 * Math.floor(k / 20)), x = P.x + Math.sin(a) * d, z = P.z + Math.cos(a) * d; if (Math.hypot(x, z) > lim) continue;
      let s = -0.05 * k + (land(x, z) ? 2 : 0); for (const o of g.monsters) if (o !== m && o !== P && o.alive && Math.hypot(o.x - x, o.z - z) < 6 * (o.R + m.R)) s -= 4; if (s > bs) { bs = s; best = { x, z }; }
    }
    if (!best) { const l = Math.hypot(P.x, P.z) || 1, c = P.x || P.z ? 1 : 0; best = { x: P.x - (c ? P.x / l : 1) * gap, z: P.z - (c ? P.z / l : 0) * gap }; }   /* at the edge of the world: toward its middle */
    m.x = best.x; m.z = best.z; let y = 0; try { y = w.heightAt(m.x, m.z); } catch (e) { /* flat */ } m.y = m.groundY = Math.max(y, -0.72 * m.R); m.yaw = Math.atan2(P.x - m.x, P.z - m.z); m.startPos = { x: m.x, z: m.z }; if (m.brain) { m.brain.lastPos = { x: m.x, z: m.z }; m.brain.goal = null; m.brain.goalT = 0; } if (m.updateMouth) m.updateMouth(); if (m.applyTransform) m.applyTransform(); n++;
  }
  return n;
}
