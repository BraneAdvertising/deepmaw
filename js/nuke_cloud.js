// Six-mesh land blast for Abyssal and low quality. The shared blast pool
// owns the materials. Targets, contact height and wave progress live on n.
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

// Shared R8 volume, 32 KiB. Hardware interpolation gives continuous noise in
// all three directions, including across the wrap. Keep the gameplay RNG untouched.
let volume;
function noiseVolume() {
  if (volume) return volume;
  const data = new Uint8Array(32 ** 3);
  let seed = 713;
  for (let i = 0; i < data.length; i++) {
    seed = (Math.imul(1664525, seed) + 1013904223) >>> 0;
    data[i] = seed >>> 24;
  }
  volume = new THREE.Data3DTexture(data, 32, 32, 32);
  volume.format = THREE.RedFormat;
  volume.wrapS = volume.wrapT = volume.wrapR = THREE.RepeatWrapping;
  volume.minFilter = volume.magFilter = THREE.LinearFilter;
  volume.needsUpdate = true;
  return volume;
}

const VS = `
uniform highp sampler3D uNoise;
uniform float uT, uAmp, uRoll;
uniform vec3 uFreq;
varying vec3 vQ;
varying vec3 vShade;
void main() {
  // Hot material pours up the center, then rolls out and down around the lip.
  float radius = length(position.xz);
  float flow = smoothstep(.48, 1.12, radius) * uRoll;
  vec3 q = position * uFreq;
  q.y += (1.19 * flow - .6) * uT;
  q.xz *= 1. - .09 * flow * min(uT, 2.);
  vQ = q / 32.;
  float n = texture(uNoise, vQ).r;
  n = .68*n + .32*texture(uNoise, vQ*2.13 + .23).r;
  vec3 p = position + normal * (n - .42) * uAmp;
  vec4 mv = modelViewMatrix * vec4(p, 1.);
  float facing = dot(normalize(normalMatrix * normal), normalize(-mv.xyz));
  vShade = vec3(n, normal.y * .5 + .5, clamp(facing, 0., 1.));
  gl_Position = projectionMatrix * mv;
}`;
const FS = `
uniform float uHeat, uAlpha, uIon;
uniform vec3 uSmoke;
varying vec3 vQ;
varying vec3 vShade;
uniform highp sampler3D uNoise;
void main() {
  // Cold smoke uses the interpolated vertex noise alone. Ease the extra
  // detail out before skipping the texture fetches across the entire draw.
  float n = vShade.x;
  if (uHeat > .14) {
    float detail = texture(uNoise, vQ*3.1).r;
#ifdef FINE
    float grain = texture(uNoise, vQ*7.4 + detail*.023).r;
    detail = .62*detail + .38*grain;
    float weight = .57;
#else
    float weight = .49;
#endif
    n = mix(n, detail, weight * smoothstep(.14, .26, uHeat));
  }
  float rim = 1. - vShade.z;
  float top = vShade.y;
  // The underside stays incandescent as the crests cool. Break the smoke up
  // at grazing angles, then erode the thinnest parts first as it disperses.
  float hot = clamp(uHeat*1.29 + (.5-n)*2.3*smoothstep(.14,.38,uHeat) - .36*top - .17*rim - .23, 0., 1.);
  vec3 smoke = uSmoke * (.16 + 1.1*top*top) * (.08 + 1.84*n);
  smoke += vec3(.48,.107,.018) * uHeat * (1. - top + rim*.42);
  vec3 fire = mix(vec3(1.25,.055,.004), vec3(4.,1.17,.085), smoothstep(.21,.72,hot));
  fire += vec3(1.,2.,1.65) * smoothstep(.7,1.,hot);
  fire = mix(fire, mix(vec3(.005,.24,1.65),vec3(.72,2.75,4.),hot*hot*hot), uIon);
  vec3 col = mix(smoke, fire, smoothstep(.04,.48,hot));
  float density = n + vShade.z*.49 + hot*.55;
  float alpha = uAlpha * smoothstep(.23, .68, density - .46*(1. - uAlpha));
  gl_FragColor = vec4(col, alpha);
}`;

const meshes = new Map();
function geos(lite) {
  if (meshes.has(lite)) return meshes.get(lite);
  // One draw per layer. Vary the overlapping lobes without consuming the game's RNG.
  // Indexed latitudes share displaced vertices. Drop subdivisions on small
  // ground puffs and on phones, where the impact occupies fewer pixels.
  const lobe = (x,y,z,w,h) => {
    const sides = w < .25 ? (lite ? 6 : 8) : (lite ? 8 : 12);
    const geo = new THREE.SphereGeometry(1, sides, sides/2 + 1);
    // Preserve round shading normals for the stem. These puffs only reach
    // their full height once the rising plume scales the entire column.
    const pos = geo.attributes.position;
    for (let i = 0; i < pos.count; i++) {
      pos.setXYZ(i, x + w*pos.getX(i), y + h*pos.getY(i), z + w*pos.getZ(i));
    }
    return geo;
  };
  const belt = (count, radius, width, height, y) => Array.from({ length: count }, (_,i) => {
    const a = i * Math.PI * 2 / count, k = 1 + .21 * Math.cos(4.7*i + .8);
    const r = radius + width * .24 * Math.sin(i*3.7);
    return lobe(r*Math.cos(a), y + .33*height*Math.sin(i*2.3), r*Math.sin(a), width*k, height*k);
  });
  const ball = new THREE.SphereGeometry(1, lite ? 14 : 22, lite ? 9 : 14);
  const cap = mergeGeometries([lobe(0,.26,0,.64,.62), ...belt(9,.51,.47,.49,.15)]);
  const roll = mergeGeometries([
    ...belt(16,.82,.315,.35,0),
    ...(lite ? [] : belt(13,.92,.173,.2,-.195))
  ]);
  const skirt = mergeGeometries(belt(32,1,.155,.167,0));
  const stem = mergeGeometries(Array.from({length: 11}, (_,i) =>
    lobe(.31*Math.cos(i*2.4), i/11, .31*Math.sin(i*2.4), .71 + .63*Math.cos(i*.314)**2, .146)));
  const ring = new THREE.TorusGeometry(1, .012, 4, lite ? 48 : 72);
  ring.rotateX(Math.PI / 2);
  const layers = { cap, ball, roll, skirt, stem, ring };
  for (const geo of Object.values(layers)) {
    geo.deleteAttribute('uv');
    geo.computeBoundingSphere();
    geo.boundingSphere.radius += .3;  // allow for shader displacement
  }
  meshes.set(lite, layers);
  return layers;
}
function puff(lite, amp, freq, smoke, roll = 0, verticalFreq = freq) {
  return new THREE.ShaderMaterial({
    vertexShader: VS, fragmentShader: FS, defines: lite ? {} : { FINE: 1 },
    transparent: true, depthWrite: true,
    uniforms: {
      uNoise: { value: noiseVolume() }, uRoll: { value: roll },
      uAmp: { value: amp }, uFreq: { value: new THREE.Vector3(freq, verticalFreq, freq) }, uSmoke: { value: new THREE.Color(smoke) },
      uIon: { value: 0 }, uT: { value: 0 }, uHeat: { value: 1 }, uAlpha: { value: 1 }
    }
  });
}
const glowMat = (col) => new THREE.MeshBasicMaterial({ color: col, transparent: true, opacity: 1, blending: THREE.AdditiveBlending, depthWrite: false, fog: false });
const ease = (t, k) => 1 - Math.exp(-t * k);

export function makeCloud(lite, renderer) {
  renderer?.initTexture(noiseVolume());
  const g = geos(lite), grp = new THREE.Group();
  const mk = (geo, mat) => {
    // Dust stays translucent. Keep the cloud's depth test consistent
    // through the fade so the back of the crown never pops into view.
    if (geo === g.skirt) mat.depthWrite = false;
    const mesh = new THREE.Mesh(geo, mat);
    // Far and near water draw at 1 and 2 without writing depth. Their
    // horizon must stay behind the cloud even when its smoke turns translucent.
    mesh.renderOrder = 3;
    grp.add(mesh);
    return mesh;
  };
  return {
    grp,
    ball: mk(g.ball, puff(lite, .36, 3.4, 0x51454a)),
    cap: mk(g.cap, puff(lite, .27, 4.5, 0x746b68, .6)),
    roll: mk(g.roll, puff(lite, .17, 5.5, 0x585059, 1)),
    stem: mk(g.stem, puff(lite, .15, 1.72, 0x655e5c, 0, 8.6)),
    skirt: mk(g.skirt, puff(lite, .085, 9, 0xb2a694)),
    front: mk(g.ring, glowMat(0xffe5bd))
  };
}

export function drawCloud(n, front) {
  const t = n.t, R = n.rad, c = n.cloud;
  // Leave the simulation lifetime intact, but finish the translucent tail
  // sooner on phones so the largest billows stop covering the screen.
  const fade = 1 - THREE.MathUtils.smoothstep(t, n.mob ? 3.6 : 4.5, n.mob ? 7.6 : n.life);
  c.grp.visible = fade > .01;
  const grow = ease(t, 1.55), rise = ease(t, .32), heat = Math.exp(-t / 2.45);
  // Ignite at the beam contact. The first round pressure bubble opens into a rising crown.
  const ignition = n.hit ?? R * .1, ion = n.hit == null ? 0 : 1 - THREE.MathUtils.smoothstep(t, .14, .41);
  const H = ignition * (1 - rise) + R * (1.12 * rise + .095 * grow);
  const capR = R * (.075 + .47 * grow + .17 * rise), bs = R * (.065 + .31 * ease(t, 5));
  c.ball.position.y = H; c.ball.scale.setScalar(bs * (1 - THREE.MathUtils.smoothstep(t, .58, 1.38)));
  set(c.ball, t, heat, t < 1.38 ? 1 : 0, ion);
  // Momentum carries the rim out past the stem. The cooling crown
  // continues to spread and drifts with the upper air.
  const drift = R * .032 * Math.max(0, t - 1.3) * rise;
  c.cap.position.x = c.roll.position.x = drift;
  c.stem.rotation.z = -Math.atan2(drift, H);
  c.cap.position.y = H; c.cap.scale.set(capR, capR * (.88 - .24*grow), capR);
  set(c.cap, t, heat * .94, fade, ion);
  c.roll.position.y = H - capR * (.06 + .14*rise);
  const lip = capR * (.91 + .14*grow);
  c.roll.scale.set(lip, lip * (1 - .32*rise), lip);
  set(c.roll, t * 1.55, heat, fade, ion);
  const sw = R * (.062 + .086 * grow);
  c.stem.scale.set(sw, Math.max(.01,Math.hypot(H,drift)), sw);
  set(c.stem, t * 2.9, Math.exp(-t / 1.56), fade * ease(t, 4), ion);
  // A thin leading edge runs at the speed of the physical wave. Dust rolls in behind it.
  const sr = .84 * front;
  c.front.scale.set(front, R * 1.6, front); c.front.position.y = .018 * R;
  c.front.material.opacity = .52 * Math.max(0, 1 - t / 1.45);
  c.front.visible = t > 0 && c.front.material.opacity > .01;
  c.skirt.scale.set(sr, R * .59 * grow, sr); c.skirt.position.y = R * .018;
  set(c.skirt, t, .39 * heat, .88 * ease(t, 6) * Math.max(0, 1 - t / 4.6));
  n.height = H; n.capR = capR; n.dx = drift; n.dz = 0;
}

function set(mesh, t, heat, alpha, ion = 0) {
  const u = mesh.material.uniforms;
  u.uIon.value = ion; u.uT.value = t; u.uHeat.value = heat; u.uAlpha.value = alpha;
  mesh.visible = alpha > 0.01;
}
