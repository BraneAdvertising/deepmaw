// T3 PLANET - the homeland (part 3/4): the continent you just ate, shrunk by K = rStart / rAsc(old tier) and set down in the sea ahead of the hero as a glowing toy patch.
//   tierDef.homeland(game, oldWorld, oldCity, pack) -> { group, tick, dispose, center }. Called at the END of the pregen (the old world is still alive), a generator that yields every ~1 ms of work.
//   Robust for any old world: needs only `hg / N / cs / E` (height grid); colours come from the old macro canvas when there is one (drawn down to 72 x 72), else from heights.
//   Cost: ONE terrain mesh (5 sectors in contiguous vertex ranges, ~4k triangles) + 1 halo disc = 2 draw calls, 1 material, 1 small canvas texture.
//   Interaction: the five sectors are edible souvenirs (a sector shrinks away when the hero stands at it: small mass + score; its vertices are rewritten in place), the halo pulses slowly and fades with the last sector.
import * as THREE from 'three';
import { smoothstep, clamp, TAU, makeToy } from './kit.js';

const NSEC = 5, M_TARGET = 72, VEX = 1.6, BASE = 0.32;

/** radial glow texture for the halo (64 x 64, white centre -> transparent) */
function haloTexture() {
  const c = document.createElement('canvas'); c.width = c.height = 64; const g = c.getContext('2d'), gr = g.createRadialGradient(32, 32, 4, 32, 32, 31);
  gr.addColorStop(0, 'rgba(255,244,214,0.95)'); gr.addColorStop(0.45, 'rgba(255,214,150,0.45)'); gr.addColorStop(1, 'rgba(255,190,120,0)'); g.fillStyle = gr; g.fillRect(0, 0, 64, 64);
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; return t;
}
/** the old macro map downsampled to S x S RGBA bytes (null when there is no readable canvas) */
function sampleMacro(old, S) {
  const src = old && old.macroCanvas; if (!src || !src.width || typeof document === 'undefined') return null;
  try { const c = document.createElement('canvas'); c.width = c.height = S; const g = c.getContext('2d', { willReadFrequently: true }); g.drawImage(src, 0, 0, S, S); const d = g.getImageData(0, 0, S, S).data; c.width = 1; return d; } catch (e) { return null; }
}

export function* makeHomeland(game, oldWorld, oldCity, pack, def) {
  const A = game.tierDef || { rAsc: 30 }, K = def.rStart / (A.rAsc || 30), w = pack.world, sp = pack.spawns && pack.spawns[0];
  if (!oldWorld || !oldWorld.hg || !sp || !w) return null;
  const hg = oldWorld.hg, N0 = oldWorld.N, cs0 = oldWorld.cs, E0 = oldWorld.E, STRIDE = Math.max(1, Math.round((N0 - 1) / M_TARGET)), M = Math.floor((N0 - 1) / STRIDE) + 1, rho = K * E0;   // rho = half extent of the toy
  // ---- where: the clear water nearest to the hero's start, preferably AHEAD of it (towards the planet's centre): cost = distance + 40 m per radian off the view direction ----
  const d0 = Math.hypot(sp.x, sp.z) || 1, a0 = Math.atan2(-sp.z / d0, -sp.x / d0), lim = w.E * 0.88, rc = rho * 0.72, cand = [];   // rc: clearance radius (the old LAND is ~0.7 of its extent)
  for (let dist = 64; dist <= 340; dist += 12) for (let q = -8; q <= 8; q++) { const da = q * 0.4; if (Math.abs(da) > Math.PI) continue; cand.push([dist + 40 * Math.abs(da), sp.x + Math.cos(a0 + da) * dist, sp.z + Math.sin(a0 + da) * dist]); }
  cand.sort((u, v) => u[0] - v[0]);
  const clear = (x, z, depth) => { if (Math.hypot(x, z) > lim - rc || w.heightAt(x, z) > -depth) return false; for (let q = 0; q < 12; q++) { const a = (q / 12) * TAU, r = q & 1 ? rc : rc * 0.55; if (w.heightAt(x + Math.cos(a) * r, z + Math.sin(a) * r) > -depth) return false; } return true; };
  let cx = null, cz = null;
  for (const depth of [3, 1.5, 0.5]) { for (const [, x, z] of cand) if (clear(x, z, depth)) { cx = x; cz = z; break; } if (cx !== null) break; }
  if (cx === null) { cx = sp.x + Math.cos(a0) * 90; cz = sp.z + Math.sin(a0) * 90; }
  yield;
  const grp = new THREE.Group(); grp.position.set(cx, 0, cz); grp.rotation.y = Math.atan2(sp.x - cx, sp.z - cz) + Math.PI; grp.userData.homeland = true;
  const cosR = Math.cos(grp.rotation.y), sinR = Math.sin(grp.rotation.y);
  // ---- colours ----
  const MS = 72, px = sampleMacro(oldWorld, MS); yield;
  const col = new THREE.Color(), colAt = (i, j, h) => {
    if (px) { const u = clamp(Math.round((i / (M - 1)) * (MS - 1)), 0, MS - 1), v = clamp(Math.round((1 - j / (M - 1)) * (MS - 1)), 0, MS - 1), k = (v * MS + u) * 4; col.setRGB(px[k] / 255, px[k + 1] / 255, px[k + 2] / 255, THREE.SRGBColorSpace); return col; }
    if (h < 0.5) col.setHex(0xd8c48e); else if (h < 5) col.setHex(0x7a9a58); else if (h < 40) col.setHex(0x5f8a4a); else if (h < 90) col.setHex(0x84786a); else col.setHex(0xf0f2f4); return col;
  };
  // ---- terrain: land cells only, flat-shaded triangles, split into NSEC angular sectors around the centre of the toy ----
  const HX = (i) => (-E0 + Math.min(N0 - 1, i * STRIDE) * cs0) * K, hOf = (i, j) => hg[Math.min(N0 - 1, j * STRIDE) * N0 + Math.min(N0 - 1, i * STRIDE)];
  const secPos = [], secCol = [], samples = []; for (let s = 0; s < NSEC; s++) { secPos.push([]); secCol.push([]); samples.push([]); }
  const ang0 = 0.3, secOf = (x, z) => Math.floor(((Math.atan2(z, x) + Math.PI + ang0) / TAU) * NSEC) % NSEC;
  const vx = (i, j) => { const h = hOf(i, j); return [HX(i), BASE + Math.max(h, -0.2) * K * VEX, HX(j), h]; };
  let work = 0;
  for (let j = 0; j < M - 1; j++) {
    if ((++work & 7) === 0) yield;
    for (let i = 0; i < M - 1; i++) {
      const a = vx(i, j), b = vx(i + 1, j), c = vx(i, j + 1), d = vx(i + 1, j + 1);
      if (Math.max(a[3], b[3], c[3], d[3]) < 0.2) continue;   // open sea of the old world: not drawn
      const s = secOf((a[0] + d[0]) * 0.5, (a[2] + d[2]) * 0.5), P = secPos[s], C = secCol[s];
      P.push(a[0], a[1], a[2], c[0], c[1], c[2], b[0], b[1], b[2], b[0], b[1], b[2], c[0], c[1], c[2], d[0], d[1], d[2]);
      const ca = colAt(i, j, a[3]), ar = ca.r, ag = ca.g, ab = ca.b, cc = colAt(i, j + 1, c[3]), cr = cc.r, cg = cc.g, cb2 = cc.b, cb = colAt(i + 1, j, b[3]), br = cb.r, bg = cb.g, bb = cb.b, cd = colAt(i + 1, j + 1, d[3]);
      C.push(ar, ag, ab, cr, cg, cb2, br, bg, bb, br, bg, bb, cr, cg, cb2, cd.r, cd.g, cd.b);
      if ((i + j * 3) % 9 === 0 && samples[s].length < 64) { const x = (a[0] + d[0]) * 0.5, z = (a[2] + d[2]) * 0.5; samples[s].push(x, z); }
    }
  }
  yield;
  // the material: lit (the hills read), plus a constant warm emissive so the toy glows even on the night side
  const mat = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.9, metalness: 0, emissive: 0x39322a, flatShading: false }), sec = [];
  // ONE mesh for all sectors (1 draw call); a sector is a contiguous float range, shrunk / collapsed by rewriting its y values (a collapsed sector is degenerate triangles)
  let tot = 0; for (let s = 0; s < NSEC; s++) tot += secPos[s].length;
  const allP = new Float32Array(tot), allC = new Float32Array(tot); let off = 0; const ranges = [];
  for (let s = 0; s < NSEC; s++) { yield; const P = secPos[s]; ranges.push(off, P.length); allP.set(P, off); allC.set(secCol[s], off); off += P.length; }
  const posA = new THREE.BufferAttribute(allP, 3), y0 = new Float32Array(tot / 3); for (let i = 0; i < y0.length; i++) y0[i] = allP[i * 3 + 1];
  const mg = new THREE.BufferGeometry(); mg.setAttribute('position', posA); mg.setAttribute('color', new THREE.BufferAttribute(allC, 3)); mg.computeVertexNormals(); mg.computeBoundingSphere();
  let mesh = null; if (tot > 0) { mesh = new THREE.Mesh(mg, mat); mesh.castShadow = false; mesh.receiveShadow = false; grp.add(mesh); }
  for (let s = 0; s < NSEC; s++) {
    if (secPos[s].length < 9) { sec.push(null); continue; }
    // sample points of the sector in WORLD space (the group is rotated + translated)
    const sm = samples[s], wp = new Float32Array(sm.length); for (let i = 0; i < sm.length; i += 2) { wp[i] = cx + sm[i] * cosR + sm[i + 1] * sinR; wp[i + 1] = cz - sm[i] * sinR + sm[i + 1] * cosR; }
    sec.push({ v0: ranges[s * 2] / 3, nv: ranges[s * 2 + 1] / 3, pts: wp, t: -1, alive: wp.length > 0 });
  }
  const setScaleY = (S, k) => { const a = posA.array, v1 = S.v0 + S.nv; if (k <= 0.001) { for (let v = S.v0; v < v1; v++) { a[v * 3] = 0; a[v * 3 + 1] = -100; a[v * 3 + 2] = 0; } } else for (let v = S.v0; v < v1; v++) a[v * 3 + 1] = y0[v] * k; posA.needsUpdate = true; };
  // ---- halo: a soft golden disc on the water around the toy ----
  const hTex = haloTexture(), hMat = new THREE.MeshBasicMaterial({ map: hTex, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, opacity: 0.55, fog: true }), hGeo = new THREE.PlaneGeometry(rho * 3.4, rho * 3.4);
  hGeo.rotateX(-Math.PI / 2); const halo = new THREE.Mesh(hGeo, hMat); halo.position.y = 0.2; halo.renderOrder = 7; halo.frustumCulled = false; grp.add(halo);
  yield;
  const colors = [0x6a9a58, 0xd8c48e, 0x8a7a6a], reward = () => (def.massBudget ? def.massBudget(game) * 0.0025 : 300);
  let left = sec.filter(Boolean).length, tAcc = 0;
  const tick = (g, dt) => {
    tAcc += dt; hMat.opacity = (left > 0 ? 0.5 : 0.18) + 0.1 * Math.sin(tAcc * 1.3); mat.emissiveIntensity = 0.85 + 0.15 * Math.sin(tAcc * 1.3 + 1);
    const P = g.player; if (!P || !P.alive) return;
    for (let s = 0; s < NSEC; s++) {
      const S = sec[s]; if (!S) continue;
      if (S.alive) {
        const reach = P.R * 1.25 + 1.2, r2 = reach * reach, pts = S.pts; let hit = false;
        for (let i = 0; i < pts.length; i += 2) { const dx = pts[i] - P.x, dz = pts[i + 1] - P.z; if (dx * dx + dz * dz < r2) { hit = true; break; } }
        if (hit && P.R >= def.rStart * 0.9) {
          S.alive = false; S.t = 0; left--; P.gain(reward(), 'structure', 1, null);
          const x = pts[0], z = pts[1]; g.fx.burstDebris(x, 0.5, z, 1.6, 10, colors, 4, null); if (g.sfx) g.sfx('boom', x, z, 0.5, 1);
        }
      } else if (S.t >= 0) { S.t += dt; const u = clamp(S.t / 0.7, 0, 1); setScaleY(S, u >= 1 ? 0 : 1 - smoothstep(0, 1, u)); if (u >= 1) S.t = -1; }
    }
  };
  const dispose = () => { mat.dispose(); hMat.dispose(); hTex.dispose(); hGeo.dispose(); mg.dispose(); };
  const toy = makeToy({ K, cx, cz, rot: grp.rotation.y, hg, N: N0, cs: cs0, E: E0, vex: VEX, base: BASE, floorH: -0.2 });
  return { group: grp, tick, dispose, center: { x: cx, z: cz }, sectors: sec, left: () => left, toy };   // sectors / left: read-only, for the tests
}
