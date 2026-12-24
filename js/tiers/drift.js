// Drift AI for tier kinds with ai:'drift' (storms, herds, comets, ships, planets that turn...). Entities.update falls through to Entities.tierDyn (installed by scale.js),
// which runs DRIFT[e.dr.type]. e.dr is set per entity by ctx.add(kind, x, z, { drift: {...} }) (or scatterByMass opts). All functions are allocation-free and take
// the accumulated dt of the entity (far entities are updated every 4th frame, see Entities.update).
//
//   wander : { type, home:{x,z}, rad, spd, turn?, h?, keep?:'land'|'sea', bob? }   random walk around home (turns back at rad)
//   path   : { type, pts:[{x,z},...], spd, h?, loop? }                              follows the waypoints
//   orbit  : { type, cx, cz, r, w, a0?, h? }                                        circles (cx,cz) at radius r with angular speed w rad/s
//   spin   : { type, rate, h?, bob? }                                               turns on the spot
//
// A content builder can add a type:  DRIFT.myType = (e, dt, ctx, ents) => { ... };   (units: local metres / seconds, e.y is set from the ground height + h)
import { dampAngle, TAU } from '../util.js';

/* SPEED: things that drift need the land above the water, never how deep the sea is (6000 of them asked for the floor twice a frame in the isles) */
const base = (ents, x, z) => { const w = ents.world; if (w.landTop) return w.landTop(x, z); const h = w.heightAt(x, z); return h > 0 ? h : 0; };

export const DRIFT = {
  wander(e, dt, ctx, ents) {
    const d = e.dr, t = ents.t, hx = d.home ? d.home.x : 0, hz = d.home ? d.home.z : 0, rad = d.rad ?? 60, sp = d.spd ?? e.spd;
    e.heading += Math.sin(t * 0.37 + e.phase) * (d.turn ?? 0.9) * dt;
    const dx = e.x - hx, dz = e.z - hz; if (dx * dx + dz * dz > rad * rad) e.heading = dampAngle(e.heading, Math.atan2(-dx, -dz), 2.2, dt);
    const nx = e.x + Math.sin(e.heading) * sp * dt, nz = e.z + Math.cos(e.heading) * sp * dt, w = ents.world;
    const sea = d.keep === 'sea', ok = d.keep === 'land' ? w.isLand(nx, nz) : sea ? (w.isSea ? w.isSea(nx, nz, d.depth ?? 1) : w.heightAt(nx, nz) < -(d.depth ?? 1)) : true;
    if (ok) { e.x = nx; e.z = nz; } else e.heading += 2.6 * dt + 0.4;
    e.yaw = e.heading; e.y = (sea ? 0 /* afloat: no second look at the sea floor */ : base(ents, e.x, e.z)) + (d.h ?? 0); e.oy = d.bob ? Math.sin(t * 1.3 + e.phase) * d.bob : 0;
  },
  path(e, dt, ctx, ents) {
    const d = e.dr, pts = d.pts, n = pts.length; if (!n) return; const sp = d.spd ?? e.spd; let i = e.pi | 0; if (i >= n) i = 0;
    const p = pts[i], dx = p.x - e.x, dz = p.z - e.z, dd = Math.hypot(dx, dz);
    if (dd < Math.max(2, sp * dt * 1.5)) { i++; if (i >= n) i = d.loop === false ? n - 1 : 0; e.pi = i; }
    else { e.x += (dx / dd) * sp * dt; e.z += (dz / dd) * sp * dt; e.yaw = dampAngle(e.yaw, Math.atan2(dx, dz), 3, dt); }
    e.y = base(ents, e.x, e.z) + (d.h ?? 0);
  },
  orbit(e, dt, ctx, ents) {
    const d = e.dr; if (e.th === undefined) e.th = d.a0 ?? Math.atan2(e.z - d.cz, e.x - d.cx); e.th += d.w * dt; if (e.th > TAU) e.th -= TAU; else if (e.th < -TAU) e.th += TAU;
    const c = Math.cos(e.th), s = Math.sin(e.th), sg = d.w < 0 ? -1 : 1; e.x = d.cx + c * d.r; e.z = d.cz + s * d.r; e.yaw = Math.atan2(-s * sg, c * sg);
    e.y = base(ents, e.x, e.z) + (d.h ?? 0);
  },
  /** knocked out of its orbit: it flies off, tumbling, slower and slower, and turns back at the edge of the world */
  loose(e, dt, ctx, ents) {
    const d = e.dr, k = Math.exp(-0.22 * dt); d.vx *= k; d.vz *= k; e.x += d.vx * dt; e.z += d.vz * dt; const r = Math.hypot(e.x, e.z), L = d.lim ?? 400; if (r > L) { const nx = e.x / r, nz = e.z / r, q = d.vx * nx + d.vz * nz; e.x = nx * L; e.z = nz * L; if (q > 0) { d.vx -= 1.6 * q * nx; d.vz -= 1.6 * q * nz; } }
    e.yaw += Math.min(2, 0.1 * Math.hypot(d.vx, d.vz)) * dt; e.y = base(ents, e.x, e.z) + (d.h ?? 0);
  },
  spin(e, dt, ctx, ents) {
    const d = e.dr; e.yaw += (d.rate ?? 0.3) * dt; e.oy = d.bob ? Math.sin(ents.t * 0.9 + e.phase) * d.bob : 0;
  },
};
