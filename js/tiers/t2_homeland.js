// T2 CONTINENT - the homeland proxy: the whole T1 COUNTRY of THIS run as a toy in the sea (a recognizable miniature: its own coast outline, mountains, rivers, lakes, fields and the cities
// where they stood). Called at the END of the pregen (the old world is still intact); the group lives and dies with the tier. K = rStart / rAsc_old is the exact rebase factor of the hero.
// Cost: one terrain mesh (~120 x 120 vertices, only the land cells), a 512 x 512 copy of the old macro texture (own, disposed here) and 5 merged skyline meshes (a few thousand triangles).
// Interaction: like the T0 toy, the five skyline sectors are souvenirs: the hero walks up to one, it shrinks away (mass + score + debris).
import * as THREE from 'three';
import { Model, smoothstep, clamp, TAU, makeToy } from './kit.js';
import { Geo, hash } from './t12_geo.js';
import * as P from './t12_parts.js';

const NSEC = 5, VEX = 1.5, TEX = 512;

export function* makeHomeland2(game, oldWorld, oldCity, pack, def) {
  const A = game.tierDef || { rAsc: 30 }, K = def.rStart / A.rAsc, w = pack.world, sp = pack.spawns[0]; if (!oldWorld || !oldWorld.hg || !sp) return null;
  // ---- where: seaward of the hero's spawn, in water at least 3 m deep ----
  const d0 = Math.hypot(sp.x, sp.z) || 1, ux = sp.x / d0, uz = sp.z / d0; let dist = 28 + K * 600, cx = 0, cz = 0;
  for (let k = 0; k < 8; k++, dist += 22) { cx = sp.x + ux * dist; cz = sp.z + uz * dist; if (w.heightAt(cx, cz) < -3 && w.heightAt(cx + ux * K * 700, cz + uz * K * 700) < -3) break; }
  const grp = new THREE.Group(); grp.position.set(cx, 0, cz); grp.rotation.y = Math.atan2(ux, uz); grp.userData.homeland = true;
  // ---- terrain: the old height grid (cells of ~12 m), textured with a 512 copy of the old macro canvas ----
  const hg = oldWorld.hg, N0 = oldWorld.N, cs0 = oldWorld.cs, E0 = oldWorld.E, STRIDE = Math.max(1, Math.round(12 / cs0)), M = Math.floor((N0 - 1) / STRIDE) + 1;
  const pos = new Float32Array(M * M * 3), uv = new Float32Array(M * M * 2), idx = [], hOf = (i, j) => hg[Math.min(N0 - 1, j * STRIDE) * N0 + Math.min(N0 - 1, i * STRIDE)];
  for (let j = 0; j < M; j++) {
    if ((j & 15) === 15) yield;
    for (let i = 0; i < M; i++) {
      const h = hOf(i, j), k = (j * M + i) * 3, xo = -E0 + Math.min(N0 - 1, i * STRIDE) * cs0, zo = -E0 + Math.min(N0 - 1, j * STRIDE) * cs0;
      pos[k] = xo * K; pos[k + 1] = Math.max(h, -1.4) * K * VEX; pos[k + 2] = zo * K; uv[(j * M + i) * 2] = (xo + E0) / (2 * E0); uv[(j * M + i) * 2 + 1] = (zo + E0) / (2 * E0);
    }
  }
  yield;
  for (let j = 0; j < M - 1; j++) for (let i = 0; i < M - 1; i++) { if (Math.max(hOf(i, j), hOf(i + 1, j), hOf(i, j + 1), hOf(i + 1, j + 1)) < -0.6) continue; const a = j * M + i; idx.push(a, a + M, a + 1, a + 1, a + M, a + M + 1); }
  const tg = new THREE.BufferGeometry(); tg.setAttribute('position', new THREE.BufferAttribute(pos, 3)); tg.setAttribute('uv', new THREE.BufferAttribute(uv, 2)); tg.setIndex(idx); tg.computeVertexNormals(); tg.computeBoundingSphere();
  let tex = null; const mc = oldWorld.macroCanvas;
  if (mc && mc.width && typeof document !== 'undefined') { const c = document.createElement('canvas'); c.width = c.height = TEX; const g2 = c.getContext('2d'); g2.imageSmoothingEnabled = true; g2.imageSmoothingQuality = 'high'; g2.drawImage(mc, 0, 0, TEX, TEX); tex = new THREE.CanvasTexture(c); tex.colorSpace = THREE.SRGBColorSpace; tex.anisotropy = 2; }
  const mat = new THREE.MeshStandardMaterial({ map: tex, color: tex ? 0xffffff : 0x8aa060, roughness: 0.95, metalness: 0 }), terr = new THREE.Mesh(tg, mat); terr.receiveShadow = true; grp.add(terr); yield;
  // ---- skylines: the old settlements as T1's own city / capital / town kinds, shrunk (and exaggerated a little: x1.5), in 5 angular sectors ----
  const models = [], samples = [], ang = (x, z) => Math.floor((Math.atan2(z, x) + Math.PI) / TAU * NSEC) % NSEC;
  for (let s = 0; s < NSEC; s++) { models.push(new Model()); samples.push([]); }
  const gs = models.map((m) => { const g = new Geo(m); g.ao = 0.28; return g; }), S = oldWorld.sites || {}, HK = K * 1.5;
  const place = (s, fn) => { const sc = ang(s.x, s.z), g = gs[sc], gy = Math.max(0, oldWorld.heightAt(s.x, s.z)); g.push(s.x * K, gy * K * VEX, s.z * K, s.yaw || 0, HK); fn(g); g.pop(); samples[sc].push(s.x * K, s.z * K); };
  for (const s of S.capital || []) place(s, (g) => { P.skyline(g, 33, 9, 1.6, 17, 7, { gap: 0.09, p: 1.8, crown: true, setback: 0.4, ground: 0x777a80 }); g.lathe(8.5, 0, -8, [[0.7, 0], [0.4, 14], [0.3, 22], [0.9, 24], [0.3, 25]], 6, 0xd8d8d4, { ao: 0.25 }); });
  for (const s of S.city || []) place(s, (g) => P.skyline(g, 21, 7, 1.2, 11, 1 + ((s.x * 7) | 0), { gap: 0.1, p: 2.2, crown: true, setback: 0.3 }));
  for (const s of S.town || []) place(s, (g) => { g.slab(0, 0, 0, 8, 8, 0x93a56e); for (let i = 0; i < 6; i++) { const a = i * 1.05, r = 1.4 + 1.6 * hash(i + s.x); P.house(g, Math.cos(a) * r, Math.sin(a) * r, 1.4, 1.2, 0.8, 0.6, i, a, false); } });
  for (const s of S.power || []) place(s, (g) => { for (const x of [-1.5, 0.4]) P.coolingTower(g, x, 0.8, 0.85, 2.3, 8, 0xd6d4cc); g.box(0, 0, -1.2, 3.4, 0.9, 1.4, 0x9a9ea4, { ao: 0.3 }); });
  for (const s of S.nuclear || []) place(s, (g) => { P.coolingTower(g, -3.2, -0.6, 2.1, 7.2, 8, 0xe2e0d8); P.coolingTower(g, 0.8, -0.8, 2.1, 7.2, 8, 0xe2e0d8); });
  for (const s of S.windfarm || []) place(s, (g) => { for (let i = 0; i < 3; i++) P.turbine(g, (i - 1) * 2.4, hash(i) * 2 - 1, 3, 0.4, i); });
  for (const s of S.themepark || []) place(s, (g) => { g.cyl(-1, 0, 0, 0.3, 0.3, 4.4, 6, 0xe8e8e8, { ao: 0.2 }); g.cone(2, 0, 0, 1.2, 2.4, 6, 0xe0504a, { ao: 0.2 }); });
  const bm = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.85, metalness: 0.05 }), sec = [], cos = Math.cos(grp.rotation.y), sin = Math.sin(grp.rotation.y);
  for (let s = 0; s < NSEC; s++) {
    yield; if (!models[s].p.length) { sec.push(null); continue; }
    const g = models[s].geometry(), mesh = new THREE.Mesh(g, bm); mesh.castShadow = false; mesh.receiveShadow = false; grp.add(mesh);
    const sm = samples[s], wp = new Float32Array(sm.length); for (let i = 0; i < sm.length; i += 2) { wp[i] = cx + sm[i] * cos + sm[i + 1] * sin; wp[i + 1] = cz - sm[i] * sin + sm[i + 1] * cos; }   // sample points in WORLD space (the group is rotated + translated)
    sec.push({ mesh, pts: wp, t: -1, alive: true });
  }
  // ---- tick: eat a sector when the hero stands at it ----
  const colors = [0xbdb6a8, 0x8a8e96, 0x9a6a58];
  const tick = (g, dt) => {
    const Pl = g.player; if (!Pl || !Pl.alive) return;
    for (let s = 0; s < NSEC; s++) {
      const S2 = sec[s]; if (!S2) continue;
      if (S2.alive) {
        const reach = Pl.R * 1.25 + 1.2, r2 = reach * reach, pts = S2.pts; let hit = false;
        for (let i = 0; i < pts.length; i += 2) { const dx = pts[i] - Pl.x, dz = pts[i + 1] - Pl.z; if (dx * dx + dz * dz < r2) { hit = true; break; } }
        if (hit && Pl.R >= def.rStart * 0.9) {
          S2.alive = false; S2.t = 0; Pl.gain(def.massBudget ? def.massBudget(g) * 0.004 : 400, 'structure', 1, null);
          const x = pts[0], z = pts[1]; g.fx.burstDebris(x, 0.4, z, 1.6, 10, colors, 4, null); if (g.sfx) g.sfx('boom', x, z, 0.5, 1);
        }
      } else if (S2.t >= 0) { S2.t += dt; const u = clamp(S2.t / 0.7, 0, 1); S2.mesh.scale.y = Math.max(0.001, 1 - smoothstep(0, 1, u)); if (u >= 1) { S2.mesh.visible = false; S2.t = -1; } }
    }
  };
  const dispose = () => { tg.dispose(); mat.dispose(); if (tex) tex.dispose(); bm.dispose(); for (const S2 of sec) if (S2) S2.mesh.geometry.dispose(); };
  const toy = makeToy({ K, cx, cz, rot: grp.rotation.y, hg, N: N0, cs: cs0, E: E0, vex: VEX, floorH: -1.4 });
  return { group: grp, tick, dispose, center: { x: cx, z: cz }, toy };
}
