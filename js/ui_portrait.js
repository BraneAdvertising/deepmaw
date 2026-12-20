// Portrait snapshots for the health widgets: the monster's REAL model, shot once by a tiny camera in front of its face into a small render target
// and copied to a 2D canvas. No second model is built and no material changes: the portrait camera sees only layer 7, which is enabled on the
// monster's own meshes and on the scene's lights, so the light set (and with it every compiled program) is the one the game already uses.
// The scene is rendered straight into a target, exactly like the game's own RenderPass (linear, no tone mapping): no new shader variants.
// Called rarely (game start, evolution, world change); any failure returns false and the caller keeps the painted fallback.
import * as THREE from 'three';

const LAYER = 7, RT = 256;
let rt = null, cam = null, buf = null, tmp = null;
const _a = new THREE.Vector3(), _b = new THREE.Vector3(), _c = new THREE.Vector3(), _q = new THREE.Quaternion(), _s = new THREE.Vector3(), _col = new THREE.Color();

function ensure() {
  if (rt) return;
  rt = new THREE.WebGLRenderTarget(RT, RT, { type: THREE.UnsignedByteType, format: THREE.RGBAFormat, depthBuffer: true, stencilBuffer: false, generateMipmaps: false });
  cam = new THREE.PerspectiveCamera(30, 1, 0.01, 100); cam.layers.set(LAYER);
  buf = new Uint8Array(RT * RT * 4); tmp = document.createElement('canvas'); tmp.width = tmp.height = RT;
}

/** one render of `m`'s face into the shared target with the lights scaled by k; false when the monster cannot be shot right now */
function shoot(g, m, k) {
  const r = g.renderer, scene = g.scene, M = m && m.model, grp = M && M.group;
  if (!r || !scene || !grp || !grp.visible || !grp.parent) return false;
  let top = grp; while (top.parent && top.parent !== scene) top = top.parent; if (top.parent !== scene) return false;
  ensure();
  const lights = [], hidden = [];
  scene.traverse((o) => { if (o.isLight) { o.layers.enable(LAYER); lights.push(o); } });
  grp.traverse((o) => { if (o.isMesh || o.isPoints || o.isLine || o.isSprite) { o.layers.enable(LAYER); hidden.push(o); } }); // 'hidden' = the objects to take off the portrait layer again afterwards
  // frame the face: the head joint when the rig has one, else the mouth anchor
  grp.updateWorldMatrix(true, true);
  const kz = (M.kz && M.kz.cur) || M.kzShow; if (kz) { kz.setLOD(0); if (M.kz) M.kz.lod = -1; }   /* KAIJU: the GLB's own head, at full detail (its next tick picks the LOD again) */
  grp.matrixWorld.decompose(_a, _q, _s); const S = _s.x || 1, head = (kz && kz.bones.head) || (M.parts && M.parts.head), mo = M.mouth || { y: 1.6, z: 1 };
  if (head && head.matrixWorld) _b.setFromMatrixPosition(head.matrixWorld); else _b.set(0, mo.y + 0.1, mo.z - 0.45).applyMatrix4(grp.matrixWorld);
  _c.set(0, mo.y, mo.z).applyMatrix4(grp.matrixWorld); // mouth tip
  const up = new THREE.Vector3(0, 1, 0).applyQuaternion(_q), span = kz ? Math.max(0.45 * S, _b.distanceTo(_c) * 0.95) : Math.max(0.5 * S, _b.distanceTo(_c) * 1.3), tgt = kz ? _b.clone().lerp(_c, 0.42).addScaledVector(up, span * 0.08) : _b.clone().lerp(_c, 0.3).addScaledVector(up, span * 0.34);   // the head joint sits at the jaw hinge: aim above it, at the eyes
  const fwd = new THREE.Vector3(0, 0, 1).applyQuaternion(_q), right = new THREE.Vector3(1, 0, 0).applyQuaternion(_q);
  const d = span / Math.tan((cam.fov * Math.PI) / 360) * 1.12;
  cam.position.copy(tgt).addScaledVector(fwd, d * 0.86).addScaledVector(right, d * 0.46).addScaledVector(up, d * 0.1);
  cam.up.copy(up); cam.near = Math.max(1e-4, d - span * 2.6); cam.far = d + span * 3.2; cam.lookAt(tgt); cam.updateProjectionMatrix(); cam.updateMatrixWorld(true);

  const prevRT = r.getRenderTarget(), prevA = r.getClearAlpha(), prevAuto = r.shadowMap.autoUpdate, prevNeeds = r.shadowMap.needsUpdate, bg = scene.background, envI = scene.environmentIntensity;
  r.getClearColor(_col); const base = lights.map((l) => l.intensity), lit = lights.map((l) => l.userData.dmBase ?? l.intensity), envL = scene.userData.dmEnv ?? envI; let ok = true;   /* the title screen's deep (js/menu_deep.js) dims the lights and keeps their full levels in userData: portraits are lit at full */
  try {
    scene.background = null; r.shadowMap.autoUpdate = false; r.shadowMap.needsUpdate = false;
    for (let i = 0; i < lights.length; i++) lights[i].intensity = lit[i] * k; if (envI !== undefined) scene.environmentIntensity = envL * k;
    r.setRenderTarget(rt); r.setClearColor(0x000000, 0); r.clear(true, true, true); r.render(scene, cam);
  } catch (e) { ok = false; }
  for (let i = 0; i < lights.length; i++) lights[i].intensity = base[i]; if (envI !== undefined) scene.environmentIntensity = envI;
  for (const o of hidden) o.layers.disable(LAYER);
  scene.background = bg; r.shadowMap.autoUpdate = prevAuto; r.shadowMap.needsUpdate = prevNeeds; r.setRenderTarget(prevRT); r.setClearColor(_col, prevA);
  return ok;
}

/**
 * Shoot `m` (a Monster with .model.group in g.scene) into `canvas`. Resolves true when a usable picture was written.
 * One render and a NON-BLOCKING read-back (the frame never waits on the GPU); exposure is fixed on the CPU afterwards, with a single
 * re-shoot only when the first picture is clipped or too dark for 8 bits. Callers must not run two snapshots at once (one shared target).
 */
export async function snapPortrait(g, m, canvas) {
  if (!g || !g.renderer || !g.scene || !m || !canvas) return false;
  let k = 0.6, gain = 1;
  for (let pass = 0; pass < 2; pass++) {
    if (!shoot(g, m, k)) return false;
    try { const p = g.renderer.readRenderTargetPixelsAsync(rt, 0, 0, RT, RT, buf); const gl = g.renderer.getContext(); gl.bindBuffer(gl.PIXEL_PACK_BUFFER, null); await p; } catch (e) { return false; }   // three leaves its pack buffer bound while it waits: unbind so nothing else reads into it
    if (!rt) return false;   // disposed while waiting
    // exposure on the covered pixels (linear): aim the 90th percentile of luminance at ~0.58
    const hist = new Uint32Array(64); let n = 0;
    for (let i = 0; i < buf.length; i += 16) { if (buf[i + 3] < 128) continue; const l = (buf[i] * 0.2126 + buf[i + 1] * 0.7152 + buf[i + 2] * 0.0722) / 255; hist[Math.min(63, (l * 64) | 0)]++; n++; }
    if (n < RT * RT / 16 * 0.04) return false; // (almost) nothing in view: hidden, under the sea, culled
    let acc = 0, p90 = 1; for (let i = 0; i < 64; i++) { acc += hist[i]; if (acc >= n * 0.9) { p90 = (i + 0.5) / 64; break; } }
    if (pass === 0 && (p90 >= 0.97 || p90 < 0.1)) { k *= p90 >= 0.97 ? 0.35 : Math.min(6, 0.5 / Math.max(0.02, p90)); continue; }
    gain = Math.max(0.5, Math.min(6, 0.58 / p90)); break;
  }
  // linear -> display (exposure gain + gamma), flip Y, then downsample through a 2D canvas for clean edges
  const cx = tmp.getContext('2d'), img = cx.createImageData(RT, RT), o = img.data, lut = makeLUT(gain);
  for (let y = 0; y < RT; y++) { const src = (RT - 1 - y) * RT * 4, dst = y * RT * 4; for (let x = 0; x < RT * 4; x += 4) { o[dst + x] = lut[buf[src + x]]; o[dst + x + 1] = lut[buf[src + x + 1]]; o[dst + x + 2] = lut[buf[src + x + 2]]; o[dst + x + 3] = buf[src + x + 3]; } }
  cx.putImageData(img, 0, 0);
  const c = canvas.getContext('2d'); c.setTransform(1, 0, 0, 1, 0, 0); c.globalAlpha = 1; c.globalCompositeOperation = 'source-over'; c.shadowBlur = 0; c.filter = 'none'; c.clearRect(0, 0, canvas.width, canvas.height); c.imageSmoothingEnabled = true; c.imageSmoothingQuality = 'high'; c.drawImage(tmp, 0, 0, canvas.width, canvas.height);
  return true;
}
function makeLUT(gain) { const t = new Uint8ClampedArray(256); for (let i = 0; i < 256; i++) { t[i] = Math.round(255 * Math.pow(Math.min(1, i / 255 * gain), 1 / 2.2)); } return t; }
export function disposePortraits() { if (rt) { rt.dispose(); rt = null; } }
