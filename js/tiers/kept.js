// ---- ONE WORLD ---- the trees, cars, poles and ships of the city after it became the home island of the sea world (mini.js retainCity).
// In the city only what the camera can see is drawn: Entities.cull copies the visible instances of each kind into a small view mesh every frame, and terrain tiles far
// from the camera use their coarse index set. Both go on here in exactly the same way, with the camera expressed in the island's own metres, so the frame after the swap
// shows the same things as the frame before it (handing over the full lists instead made hundreds of props appear at once, drew every tile at full detail from then on
// and uploaded over 20 MB in the swap frame).
import * as THREE from 'three';
import { Entities } from '../entities.js';
import { KIND_LIST } from '../kinds.js';

const _inv = new THREE.Matrix4(), _m = new THREE.Matrix4(), _p = new THREE.Vector3(), _q = new THREE.Quaternion(), _s = new THREE.Vector3();

/** take the view meshes of the kinds `want(k)` out of a live Entities; `det` is the group they hang in from now on. No kinds when that quality level draws the full lists (the terrain tiles still need the per-frame call) */
export function keepViews(ents, world, det, want) {
  const kinds = [];
  if (ents && ents.view) for (const k of KIND_LIST) {
    const b = k.batch; if (!b || !b.list.length || !want(k)) continue; const v = ents.ensureView(b, k, b.list.length); ents.dropFar(b); if (k.geoFar) v.geometry = k.geoFar; /* CITY LIFE: seen from afar for good: the plain models */ if (v.parent) v.parent.remove(v); det.add(v);
    // a record of its own: the kind itself is free again (a new run builds a new batch for it), the full list stays in memory only
    kinds.push({ geo: k.geoFar || k.geo, mat: k.mat, glow: k.glow, size: k.size, pxCap: k.pxCap, batch: { ...b, view: v, viewF: null, far: null, list: b.list.map((e) => ({ size: e.size })) } }); k.batch = null;
  }
  return (det.userData.props = { kinds, world, cull: { bent: false, cullStats: {}, ensureView: (b) => b.view }, cam: new THREE.PerspectiveCamera(), keep: { x: 0, z: 0, r: 0 } });
}

/** per frame (Game.prepareView): the same visible set the city would have */
export function cullKept(game, isles) {
  for (const o of isles) {
    const det = o.detail, pr = det && det.userData.props; if (!pr || !o.group || !o.group.parent) continue; if (!o.group.visible || !det.visible) continue;
    const cam = game.camera, w = game.world, c = pr.cam; det.updateWorldMatrix(true, false); _inv.copy(det.matrixWorld).invert(); cam.updateMatrixWorld(); _m.multiplyMatrices(_inv, cam.matrixWorld).decompose(_p, _q, _s); const k = _s.x;   // k: island metres per world unit
    c.fov = cam.fov; c.aspect = cam.aspect; c.near = cam.near * k; c.far = cam.far * k; c.updateProjectionMatrix(); c.position.copy(_p); c.quaternion.copy(_q);
    const tg = _p.copy(w.sun.target.position).applyMatrix4(_inv), kp = pr.keep; kp.x = tg.x; kp.z = tg.z; kp.r = game.Q.entKeep ? Math.min((w.shadowS || 0) * k, game.Q.entKeep) : 0;
    Entities.prototype.cull.call(pr.cull, c, (w.fogFar || 40000) * k, game.cityPx(120), (game.H * 0.5) / Math.tan(cam.fov * Math.PI / 360), kp.r > 0 ? kp : null, pr.kinds);
    const tw = pr.world; if (tw && tw.lodOn) { if (tw.lodYK) tw.lodNear = tw.lodBase + tw.lodYK * Math.max(0, c.position.y); tw.updateTerrainLod(c.position); }
  }
}
