// T1 COUNTRY - the homeland proxy (worked example, part 3/4).
// tierDef.homeland(game, oldWorld, oldCity, pack) -> { group, tick?(game, dt), dispose? } | null.  Called at the END of the pregen (so the old world is still alive and intact),
// the returned group is parented to the new tier's group, i.e. it lives and dies with the tier. It is the previous tier shrunk by K = rStart / rAsc_old (the exact rebase factor of the
// hero), floating where the hero will look at it: "the world you just ate is now a toy island in the sea". Cost: 1 terrain mesh (~9k verts) + 5 merged building meshes.
// Interaction: the five building sectors are edible souvenirs: the hero walks up to a sector, it shrinks away (small mass + score) and the island ends up bare.
import * as THREE from 'three';
import { Model, smoothstep, clamp, TAU, makeToy, toyY } from './kit.js';

const CELL = 3, FH = 3, STRIDE = 6, NSEC = 5, VEX = 2.2, LIFT = 0.5;   // ---- CONTINUITY ---- LIFT: the miniature of the city stands 0.5 m clear of the water (it used to lie at sea level and vanish under the waves)

export function* makeHomeland(game, oldWorld, oldCity, pack, def) {   // a generator: the pregen slices it (see README, TierDef.homeland)
  const A = game.tierDef || { rAsc: 30 }, K = def.rStart / A.rAsc, w = pack.world, sp = pack.spawns[0]; if (!oldWorld || !oldWorld.hg || !sp) return null;
  // ---- where: seaward of the hero's spawn, in water at least 3 m deep (push further out when not) ----
  const d0 = Math.hypot(sp.x, sp.z) || 1, ux = sp.x / d0, uz = sp.z / d0; let dist = 28 + K * 600, cx = 0, cz = 0;
  for (let k = 0; k < 8; k++, dist += 22) { cx = sp.x + ux * dist; cz = sp.z + uz * dist; if (w.heightAt(cx, cz) < -3 && w.heightAt(cx + ux * K * 700, cz + uz * K * 700) < -3) break; }
  const grp = new THREE.Group(); grp.position.set(cx, 0, cz); grp.rotation.y = Math.atan2(ux, uz); grp.userData.homeland = true;
  // ---- terrain: the old height grid at stride 6, coloured by height ----
  const hg = oldWorld.hg, N0 = oldWorld.N, cs0 = oldWorld.cs, E0 = oldWorld.E, M = Math.floor((N0 - 1) / STRIDE) + 1, pos = new Float32Array(M * M * 3), col = new Float32Array(M * M * 3), idx = [], c = new THREE.Color();
  const hOf = (i, j) => hg[Math.min(N0 - 1, j * STRIDE) * N0 + Math.min(N0 - 1, i * STRIDE)];
  const oc = (() => { try { const t = oldWorld.terrainTiles && oldWorld.terrainTiles[0], a = t && t.g && t.g.attributes.color; return a && a.array.length >= N0 * N0 * 3 ? a.array : null; } catch (e) { return null; } })();   // ---- CONTINUITY ---- the old terrain's own vertex colours (beach, lawns, forest, rock): the toy looks like the island you ate
  for (let j = 0; j < M; j++) { if ((j & 15) === 15) yield; for (let i = 0; i < M; i++) {
    const h = hOf(i, j), k = (j * M + i) * 3, x = (-E0 + Math.min(N0 - 1, i * STRIDE) * cs0) * K, z = (-E0 + Math.min(N0 - 1, j * STRIDE) * cs0) * K;
    pos[k] = x; pos[k + 1] = toyY(h, K, VEX, LIFT); pos[k + 2] = z;
    if (h < -0.4) c.setHex(0x9c9a7a); else if (h < 0.5) c.setHex(0xd8c48e); else if (h < 4.6) c.setHex(0x8a8c78); else if (h < 16) c.setHex(0x6a9a4a); else if (h < 34) c.setHex(0x78766a); else c.setHex(0xf0f2f4);
    col[k] = c.r; col[k + 1] = c.g; col[k + 2] = c.b;
    if (oc && h > -0.6) { const vi = (Math.min(N0 - 1, j * STRIDE) * N0 + Math.min(N0 - 1, i * STRIDE)) * 3; col[k] = oc[vi]; col[k + 1] = oc[vi + 1]; col[k + 2] = oc[vi + 2]; }
  } }
  yield;
  for (let j = 0; j < M - 1; j++) for (let i = 0; i < M - 1; i++) { if (Math.max(hOf(i, j), hOf(i + 1, j), hOf(i, j + 1), hOf(i + 1, j + 1)) < -0.6) continue; const a = j * M + i; idx.push(a, a + M, a + 1, a + 1, a + M, a + M + 1); }
  const tg = new THREE.BufferGeometry(); tg.setAttribute('position', new THREE.BufferAttribute(pos, 3)); tg.setAttribute('color', new THREE.BufferAttribute(col, 3)); tg.setIndex(idx); tg.computeVertexNormals(); tg.computeBoundingSphere();
  const mat = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.95, metalness: 0 }); const terr = new THREE.Mesh(tg, mat); terr.receiveShadow = true; terr.frustumCulled = true; grp.add(terr); yield;
  // ---- skyline: the old buildings as boxes (height follows what is left of them), grouped in 5 angular sectors ----
  const models = [], samples = [], ang = (x, z) => Math.floor((Math.atan2(z, x) + Math.PI) / TAU * NSEC) % NSEC;
  for (let s = 0; s < NSEC; s++) { models.push(new Model()); samples.push([]); }
  const B = (oldCity && oldCity.buildings) || [];
  let nb = 0;
  for (const b of B) {
    if ((++nb & 127) === 0) yield;
    const w3 = b.nx * CELL, d3 = b.nz * CELL, bx = b.x0 + w3 / 2, bz = b.z0 + d3 / 2, left = b.initialCount > 0 ? clamp(b.count / b.initialCount, 0, 1) : 1; if (left < 0.04) continue;
    const hh = b.ny * FH * (0.3 + 0.7 * left), gy = Math.max(0, oldWorld.heightAt(bx, bz)), s = ang(bx, bz);
    const by = toyY(gy, K, VEX, LIFT); models[s].box(w3 * K, hh * K * VEX, d3 * K, bx * K, by + hh * K * VEX / 2, bz * K, b.wallCol || 0xd8d0c0);
    if (b.style !== 'house') models[s].box(w3 * K * 1.02, 0.5 * K * VEX, d3 * K * 1.02, bx * K, by + hh * K * VEX, bz * K, b.roofCol || 0x6a6e76);
    if (samples[s].length < 60 || (nb % 19) === 0) samples[s].push(bx * K, bz * K);
  }
  const bm = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.85, metalness: 0.05 }), sec = [], cos = Math.cos(grp.rotation.y), sin = Math.sin(grp.rotation.y);
  for (let s = 0; s < NSEC; s++) {
    yield; if (!models[s].p.length) { sec.push(null); continue; }
    const g = models[s].geometry(), mesh = new THREE.Mesh(g, bm); mesh.castShadow = false; mesh.receiveShadow = false; grp.add(mesh);
    // sample points of the sector in WORLD space (the group is rotated + translated)
    const sm = samples[s], wp = new Float32Array(sm.length); for (let i = 0; i < sm.length; i += 2) { wp[i] = cx + sm[i] * cos + sm[i + 1] * sin; wp[i + 1] = cz - sm[i] * sin + sm[i + 1] * cos; }
    sec.push({ mesh, pts: wp, t: -1, alive: true });
  }
  // ---- tick: eat a sector when the hero stands at it ----
  const colors = [0xbdb6a8, 0x8a8e96, 0x9a6a58];
  const tick = (g, dt) => {
    const P = g.player; if (!P || !P.alive) return;
    for (let s = 0; s < NSEC; s++) {
      const S = sec[s]; if (!S) continue;
      if (S.alive) {
        const reach = P.R * 1.25 + 1.2, r2 = reach * reach, pts = S.pts; let hit = false;
        for (let i = 0; i < pts.length; i += 2) { const dx = pts[i] - P.x, dz = pts[i + 1] - P.z; if (dx * dx + dz * dz < r2) { hit = true; break; } }
        if (hit && P.R >= def.rStart * 0.9) {
          S.alive = false; S.t = 0; P.gain(def.massBudget ? def.massBudget(g) * 0.004 : 400, 'structure', 1, null);
          const x = pts[0], z = pts[1]; g.fx.burstDebris(x, 0.4, z, 1.6, 10, colors, 4, null); if (g.sfx) g.sfx('boom', x, z, 0.5, 1);
        }
      } else if (S.t >= 0) { S.t += dt; const u = clamp(S.t / 0.7, 0, 1); S.mesh.scale.y = Math.max(0.001, 1 - smoothstep(0, 1, u)); if (u >= 1) { S.mesh.visible = false; S.t = -1; } }
    }
  };
  const dispose = () => { tg.dispose(); mat.dispose(); bm.dispose(); for (const S of sec) if (S) S.mesh.geometry.dispose(); };
  const toy = makeToy({ K, cx, cz, rot: grp.rotation.y, hg, N: N0, cs: cs0, E: E0, vex: VEX, floorH: -1.4, lift: LIFT });
  return { group: grp, tick, dispose, center: { x: cx, z: cz }, toy };
}
