// Abyssal's light-weight rig has three mesh resolutions and a single bind pose.
// Work in game model units (one radius), independent of the current growth tier.
import { AdditiveBlending, DoubleSide, Mesh, PlaneGeometry, Quaternion, RepeatWrapping, ShaderMaterial, TextureLoader, Vector3, Vector4 } from 'three';
import { LO } from './model_fx.js';

const clamp = (n, a, b) => Math.min(b, Math.max(a, n));
const angle = v => Math.atan2(v.z, -v.y);
const length = v => Math.hypot(v.z, v.y);
const cosine = (a, b, c) => Math.acos(clamp((a*a + b*b - c*c) / (2*a*b), -1, 1));

// Pitch of each successive tail segment in the braced pose, from base to tip.
const curl = [-.12, -.22, -.08, .71, 1.52, 2.01, 2.19, 1.9, .77, -.39];
const peakCurl = [.1, .09, .1, .49, 1.74, 2.61, 2.48, 1.4, .16, -.09];
const peakYaw = [.1, .09, .06, .02, .07, .08, .1, .08, .06, .02];
const right = new Vector3(1,0,0), toe = new Quaternion(), shoulder = new Vector3();
const identity = new Quaternion();
const ease = t => { t = clamp(t, 0, 1); return t*t*(3-2*t); };
// Seconds left on the charge clock when the neck starts down.
const downswing = .55;
// Impulse response of a critically damped spring, sampled on the beam clock.
function kick(time, peak) {
  const u = Math.max(0, time / peak);
  return u * Math.exp(1-u);
}

// One shared linear texture for every instance. The GLB stores UVs in
// normalized shorts, with (0,0) reserved for bare horns, teeth and soft tissue.
let scales;
function scaleMap() {
  if (!scales) scales = new TextureLoader().loadAsync('./kaiju/abyssal/scales-'+(LO ? 128 : 256)+'.png')
    .then(map => {
      map.flipY = false;
      map.wrapS = map.wrapT = RepeatWrapping;
      map.repeat.set(16,16);
      return map;
    }).catch(() => {
      scales = null;
      console.warn('Abyssal scale map unavailable, keeping the base skin');
      return null;
    });
  return scales;
}

// Use Three's skinned tangent frame. A single filtered read supplies surface
// slope, occlusion, roughness and the gaps for the charge. Smaller mip levels
// average the slopes towards zero as the creature recedes.
const scaleSurface = `
  float scaleMask = step(.001, vNormalMapUv.y) - .48*step(8., vNormalMapUv.x);
  vec4 tile = texture2D(normalMap, vNormalMapUv);
  vec2 slope = (tile.rg * 2. - 1.) * (scaleMask*1.22);
  normal = normalize(tbn * vec3(slope, 1.));
  diffuseColor.rgb *= mix(1., .15 + tile.b*1.46, scaleMask);
  roughnessFactor = mix(roughnessFactor, tile.a, scaleMask);
`;

// The pulse is evaluated in bind space so the fine lines stay on the moving
// plates. Both materials and every LOD are compiled by the standard warm draw.
function chargeSkin(material, energy) {
  const mapped = !!material.normalMap;
  material.customProgramCacheKey = () => mapped ? 'abyssal-scales-v2' : 'abyssal-charge-v2';
  material.onBeforeCompile = shader => {
    shader.uniforms.uAtomic = energy;
    shader.vertexShader = `attribute vec4 _pulse;
      varying vec4 vPlate; varying vec3 vRest;
    ` + shader.vertexShader.replace('#include <begin_vertex>', `
      #include <begin_vertex>
      vPlate = _pulse;
      vRest = position;
    `);
    if (mapped) shader.fragmentShader = shader.fragmentShader.replace('#include <normal_fragment_maps>', scaleSurface);
    shader.fragmentShader = `uniform vec4 uAtomic;
      varying vec4 vPlate; varying vec3 vRest;
    ` + shader.fragmentShader.replace('#include <emissivemap_fragment>', `
      #include <emissivemap_fragment>
      if (uAtomic.y > 0.001) {
        // Red is distance along the body, green is height up each blade.
        float behind = uAtomic.x - vPlate.r;
        float wave = smoothstep(-.012, .044, behind);
        float front = wave * (1. - smoothstep(.04,.14,behind));
        float tail = 1. - smoothstep(.33,.51,vPlate.r);
        totalEmissiveRadiance *= 1. + (wave + 2.6*front)*uAtomic.y*(1. - .55*tail);
        vec3 p = vRest * vec3(16., 12., 13.);
        float ridge = sin(p.z + .71*sin(1.3*p.y + p.x)) + .78*sin(p.y + .54*cos(p.z*2. - p.x));
        #ifdef USE_NORMALMAP
          // Filtering softens the narrow grooves around the tapering tail.
          float seam = 1. - smoothstep(.16 + .22*tail, .6 + .155*tail, tile.b);
          float veins = seam * scaleMask * mix(.24 + .3*tail, .96, smoothstep(.12, .88, ridge));
        #else
          float veins = 1. - smoothstep(.018,.112,abs(ridge));
        #endif
        vec3 cyan = vec3(.008, .51, 1.);
        // Only the dorsal blades light up across their faces. On the tail
        // even the leading edge of the pulse is confined to scale gaps.
        float blade = vPlate.g * (1. - tail) * (1.22*wave + 1.85*front);
        float cracks = vPlate.b * veins * (wave * (1.25*tail + 2.4*uAtomic.z) + 2.5*front*tail);
        totalEmissiveRadiance += uAtomic.y * (cyan * (blade + cracks)
          + vec3(.42,.96,1.) * vPlate.a * 2.15 * uAtomic.w);
      }
    `);
  };
}

// Dorsal tips in model space (height, forward, weight on chest). Their
// offsets follow the same hip drop, heave and pitch that drive the mesh.
const crest = [
  [1.715,-.955,.09], [1.788,-.735,.34], [1.975,-.5,.62],
  [2.25,-.24,1], [2.115,.412,1], [1.94,.717,1]
];
function tip(out, i, bones, rest, chest) {
  const [y,z,w] = crest[i], c = bones.chest;
  out.set(0, y-rest-chest.y, z-bones.hips.position.z-chest.z);
  out.applyQuaternion(c.quaternion).add(c.position);
  return out.set(0, bones.hips.position.y + (y-rest)*(1-w) + out.y*w,
    z + (bones.hips.position.z + out.z-z)*w);
}

// One reusable strip, briefly visible as the current jumps the next gap.
function makeArc(scene) {
  const uniforms = {a:{value:new Vector3()}, b:{value:new Vector3()}, phase:{value:0}, gain:{value:0}};
  const material = new ShaderMaterial({
    uniforms, transparent:true, depthWrite:false, blending:AdditiveBlending,
    side:DoubleSide, toneMapped:false,
    vertexShader: `
      uniform vec3 a, b;
      varying vec2 v;
      void main() {
        vec3 p = (modelViewMatrix*vec4(a,1.)).xyz;
        vec3 q = (modelViewMatrix*vec4(b,1.)).xyz;
        vec3 side = cross(q-p,p);
        side /= max(length(side),.00001);
        vec3 pos = mix(p,q,uv.x) + side * position.y * length(modelViewMatrix[0].xyz)*.16;
        gl_Position = projectionMatrix*vec4(pos,1.);
        v = vec2(uv.x,position.y);
      }`,
    fragmentShader: `
      varying vec2 v;
      uniform float phase, gain;
      float zig(float x) { return abs(fract(x)*2.-1.)-.5; }
      void main() {
        float x = v.x, d = 4.*x*(1.-x);
        float path = d*(.34 + .58*zig(3.*x + phase) + .29*zig(7.*x - phase) + .16*zig(13.*x + phase));
        float gap = abs(v.y-path);
        float fork = abs(v.y - path + d*(.26+.27*zig(5.*x-phase)));
        float line = 1. - smoothstep(.014,.083,gap);
        float branch = (1.-smoothstep(.0,.052,fork))*d;
        vec3 color = vec3(.02,.58,1.) * exp(-6.*gap) + vec3(1.25,1.7,2.) * (line+.52*branch);
        gl_FragColor = vec4(color,gain);
      }`
  });
  material.forceSinglePass = true;
  const mesh = new Mesh(new PlaneGeometry(1,2), material);
  mesh.visible = mesh.frustumCulled = false;
  mesh.userData.warm = true;
  scene.add(mesh);
  return mesh;
}

function makeCharge(scene, bones, rest, chest, energy) {
  const arc = makeArc(scene), u = arc.material.uniforms;
  const feet = [bones.foot_L, bones.foot_R, bones.hand_L, bones.hand_R];
  const point = new Vector3(), pulse = energy.value;
  let last = 0, cooling = 0, vent = 0, throat = 0;
  function update(mon, dt, k, firing, distant, lit) {
    const fx = mon.game.fx, R = mon.R;
    arc.visible = false;
    if (firing) {
      pulse.set(1.2, 1 + .5*ease((mon.nukeFire-.99)/.16), 1, 1);
      cooling = 1.65;
      vent = 0;
    } else if (mon.nukeT > 0) {
      cooling = 0;
      const power = ease(k/.055) * (.035 + .965*lit);
      pulse.set(k*1.23+.035, power, ease((k-.53)/.26), ease((k-.62)/.13));
      if (!distant && lit === 1) {
        const jump = (k-.39)*13;
        if (jump>=0 && jump<crest.length-1) {
          const i = Math.floor(jump), t = jump%1;
          tip(u.a.value,i,bones,rest,chest);
          tip(u.b.value,i+1,bones,rest,chest);
          u.phase.value = Math.floor(jump*5)*.618;
          u.gain.value = ease(t/.12)*ease((.9-t)/.34);
          arc.visible = u.gain.value > .01;
        }
        if (pulse.w>0 && (throat-=dt)<=0) {
          throat = .04;
          bones.anchor_mouth.getWorldPosition(point);
          fx.glow(point.x,point.y,point.z,(.19+.22*pulse.w)*R,.085,0x44faff,1.3*pulse.w);
        }
        if (!mon.air && !mon.inWater && mon.game.tier===0) {
          for (let i=0; i<feet.length; i++) {
            const plant = .19 + .054*i;
            if ((last < plant && k >= plant) || (last < .73 && k >= .73)) {
              feet[i].getWorldPosition(point);
              const dx = point.x-mon.x, dz = point.z-mon.z, len = Math.max(.001,Math.hypot(dx,dz));
              fx.pawGust(point.x, mon.y, point.z, R, dx/len, dz/len, k>.7 ? 1.48 : .86);
            }
          }
        }
      }
    } else if (cooling > 0) {
      cooling = Math.max(0,cooling-dt);
      pulse.set(1.2, ease(cooling/1.65), ease((cooling-.9)/.75), ease((cooling-1.29)/.36));
      vent -= dt;
      if (vent<=0 && cooling>.37 && !distant && !mon.subm) {
        vent = LO ? .26 : .135;
        const i = 1 + Math.floor(Math.random()*4);
        scene.localToWorld(tip(point,i,bones,rest,chest));
        fx.ventSteam(point.x,point.y,point.z,R);
      }
    } else {
      // Interruption: no discharge, residual glow or venting.
      pulse.set(0,0,0,0);
    }
    last = k;
  }
  return { arc, pulse, update, dispose() { arc.geometry.dispose(); arc.material.dispose(); } };
}

// A camera-facing ribbon starts between the jaws and flares towards the
// existing ray hit. The bright center and two arcs share one draw call.
function makeBeam(mouth) {
  const uniforms = {range:{value:1}, power:{value:0}, time:{value:0}};
  const material = new ShaderMaterial({
    uniforms, transparent:true, depthWrite:false, side:DoubleSide,
    blending:AdditiveBlending, toneMapped:false,
    vertexShader: `
      uniform float range, power;
      varying vec2 vRay;
      void main() {
        vec3 start = modelViewMatrix[3].xyz, axis = modelViewMatrix[2].xyz;
        vec3 side = cross(axis, start);
        side = dot(side,side) < .000001 ? vec3(1.,0.,0.) : normalize(side);
        float s = uv.y * range;
        float width = (.192 + min(.84, s*.224))*power*length(axis);
        vRay = vec2(position.x, s);
        gl_Position = projectionMatrix * vec4(start + s*axis + position.x*width*side, 1.);
      }`,
    fragmentShader: `
      uniform float time, power;
      varying vec2 vRay;
      float arc(float x, float t) {
        float gap = abs(x - .34 - .14*sin(t + sin(3.*t)) - .047*sin(8.*t));
        return 1. - smoothstep(.008,.045,gap);
      }
      void main() {
        float t = vRay.y*6. - time*19., x = vRay.x;
        float d = abs(x + .024*sin(t+sin(t*2.7)));
        float core = 1. - smoothstep(.045,.24,d);
        float halo = 1. - smoothstep(.2,1.,d);
        float bolts = arc(x,t) + arc(-x,t*.8+1.7);
        vec3 color = vec3(.016,.54,1.12)*halo + vec3(1.2,1.4,1.6)*core + vec3(.72,1.,1.)*bolts;
        gl_FragColor = vec4(color, power);
      }`
  });
  material.forceSinglePass = true;
  const mesh = new Mesh(new PlaneGeometry(2,1,1,32), material);
  mesh.visible = mesh.frustumCulled = false;
  mesh.userData.warm = true;
  mouth.add(mesh);
  const forward = new Vector3(0,0,1), dir = new Vector3();
  return {
    mesh,
    update(mon, beam, time) {
      mesh.visible = !!beam;
      if (!beam) return;
      uniforms.time.value = time;
      uniforms.power.value = ease(mon.nukeFire/.35);
      uniforms.range.value = beam.len / mon.R;
      mouth.getWorldQuaternion(mesh.quaternion).invert();
      dir.set(beam.dx,beam.dy,beam.dz).applyQuaternion(mesh.quaternion);
      mesh.quaternion.setFromUnitVectors(forward,dir);
    },
    dispose() { mesh.geometry.dispose(); material.dispose(); }
  };
}

function leg(upper, lower, paw, front, offset, side) {
  const a = length(lower.position), b = length(paw.position);
  const alpha = angle(lower.position), beta = angle(paw.position);
  const y = -lower.position.y - paw.position.y, z = lower.position.z + paw.position.z;
  const bend = front ? -1 : 1;
  // Recover in staggered diagonal pairs, starting with the outstretched hand.
  const pickup = front ? (side > 0 ? .045 : .575) : (side > 0 ? .835 : .305);
  upper.rotation.order = 'ZXY';
  return (phase, run, amplitude, bounce, st, support, setback, lean, time, recovery) => {
    // The loaded paw travels backwards at ground speed. Ease the unloaded
    // foot forwards over the rest of the stride, with a rounded toe lift.
    const t = (phase + offset) % 1, stance = .5 - .18 * run;
    const u = Math.max(0, (t - stance) / (1 - stance));
    const swing = u*u*(3 - 2*u), lift = Math.sin(Math.PI*u) ** 2;
    const reach = (stance*.5 - t + swing) * amplitude;
    const swipe = front && st.swipeSide === side ? st.swipe || 0 : 0;
    // Unweight and lift before drawing the claws inward. Keep the target
    // fixed in model space on either side of the step, even as the chest rises.
    let plant = support, pickupLift = 0, roll = 0;
    if (recovery > 0) {
      const step = clamp((time-pickup)/.30, 0, 1);
      plant += recovery * (1 - ease((step-.13)/.74) - support);
      pickupLift = recovery * Math.sin(Math.PI*step)**2;
      roll = pickupLift * .13 * Math.sin(2*Math.PI*step);
    }
    const stagger = front ? (side > 0 ? .208 : -.123) : (side > 0 ? .27 : -.204);
    const forward = z + stagger*plant + (front ? .076*(plant-support) : 0) + setback + reach + (front ? -.044 : .058)*amplitude + .24 * swipe;
    // Hold the planted paw at a fixed width while the body compresses.
    const lateral = lower.position.x + paw.position.x;
    const width = lateral + side * (front ? .298 : .198) * plant - lean;
    const height = y + bounce - (front ? .071 : .054) * amplitude * lift - (front ? .15 : .13)*pickupLift - swipe*.32 - .12*(st.air || 0);
    const drop = Math.sqrt(height*height + width*width - lateral*lateral);
    const spread = Math.atan2(width,height) - Math.atan2(lateral,drop);
    const d = clamp(Math.hypot(forward,drop), Math.abs(a-b)+.001, a+b-.001);
    const line = Math.atan2(forward,drop);
    // Solve in the sagittal plane. Elbows point back and knees point forward.
    const top = alpha - (line + bend*cosine(d,a,b));
    const bottom = beta - (line - bend*cosine(d,b,a));
    upper.rotation.set(top,0,spread);
    lower.rotation.x = bottom - top;
    paw.quaternion.copy(upper.quaternion).multiply(lower.quaternion).invert();
    paw.quaternion.multiply(toe.setFromAxisAngle(right, lift*amplitude*.098*Math.sin(2*Math.PI*u) + roll));
    paw.rotateY(side * plant * (front ? .33 : .45));
    // The arm angles above are in body space, independent of chest pitch.
    if (front && upper.parent.rotation.x)
      upper.quaternion.premultiply(toe.copy(upper.parent.quaternion).invert());
  };
}

export async function bindAbyssal(scene) {
  const bones = {}, levels = [], legs = [], tail = [];
  const energy = {value:new Vector4(0,0,0,0)}, surfaces = new Set();
  let light, skin;
  scene.traverse(o => {
    if (o.isBone) bones[o.name] = o;
    if (o.isSkinnedMesh && o.material.name === 'Basalt' && o.geometry.hasAttribute('uv')) skin = o.material;
    if (o.isSkinnedMesh) surfaces.add(o.material);
    if (o.isSkinnedMesh && o.material.name === 'Luminous') light = o.material;
  });
  if (skin) skin.normalMap = await scaleMap();
  for (const material of surfaces) chargeSkin(material, energy);
  for (let i = 0; i < 3; i++) {
    const level = scene.getObjectByName('Abyssal_LOD'+i);
    level.userData.lod = i;
    levels.push(level);
  }
  function setLOD(n) { for (let i = 0; i < levels.length; i++) levels[i].visible = i === n; }
  setLOD(0);
  for (const s of ['L','R']) {
    const left = s === 'L', side = left ? 1 : -1;
    legs.push(leg(bones['arm_'+s],bones['elbow_'+s],bones['hand_'+s],true,left ? 0 : .5,side));
    legs.push(leg(bones['thigh_'+s],bones['shin_'+s],bones['foot_'+s],false,left ? .5 : 0,side));
  }
  for (let i = 0; i < 10; i++) tail.push(bones['tail_'+i]);
  const rest = bones.hips.position.y, hipZ = bones.hips.position.z;
  const load = new Float32Array(tail.length), yawTarget = new Float32Array(tail.length);
  const chest = bones.chest.position.clone(), neck = bones.neck.position.clone();
  const mouth = bones.anchor_mouth.position.clone();
  const atomicBeam = makeBeam(bones.anchor_mouth);
  const atomicCharge = makeCharge(scene, bones, rest, chest, energy);
  let x, z, phase = 0, speed = 0, stance = 0, brace = 0, coil = 0, gape = 0;
  let recoveryTime = 0, recoveryWeight = 0, arch = 0, neckLift = 0, headLift = 0, droop = 0;
  function pose(mon, st, dt, charge) {
    // Track actual displacement so walking into a wall stops the feet. Ignore
    // teleports and cap the cadence during dashes and the small starting size.
    const distance = x === undefined ? 0 : Math.hypot(mon.x-x, mon.z-z) / mon.R;
    x = mon.x; z = mon.z;
    const rate = dt > 0 && distance < 1.5 ? Math.min(7.2,distance/dt) : 0;
    speed += (rate - speed) * (1 - Math.exp(-14 * dt));
    const firing = mon.nukeFire > 0;
    const k = firing ? 1 : mon.nukeT > 0 ? 1 - mon.nukeT / mon.nukeDur : 0;
    // Release gradually on a normal finish, a cancelled charge or a knockdown.
    const follow = (value, target, rate) => value + (target-value)*(1-Math.exp(-rate*dt));
    // Ease out of the crouch from rest. An instant change in hip velocity
    // would pass straight through to the tail at the end of the beam.
    stance = follow(stance, ease(k/.42), k ? 22 : 7);
    brace = follow(brace, stance, k ? 22 : 8);
    coil = follow(coil, brace, k ? 9 : 3.8);
    gape = follow(gape, ease((k-.46)/.29), k ? 15 : 8);
    // The neck leads. Chest and muzzle finish on the beam's first frame.
    if (k) {
      const remaining = mon.nukeT;
      arch = ease((k-.31)/.4) * ease(remaining/downswing);
      neckLift = ease((k-.4)/.30) * ease((remaining-.08)/(downswing-.08));
      headLift = ease((k-.49)/.30) * ease(remaining/.38);
      // Let the muzzle hang as the neck starts to lift the back of the skull.
      droop = .15 * ease((k-.25)/.20) * ease((.63-k)/.18);
      // Reverse the tilt as the neck pulls down. Clear it well before aim.
      droop -= .12 * ease((downswing-remaining)/.17) * ease((remaining-.16)/.22);
    } else {
      arch = follow(arch, 0, 8);
      neckLift = follow(neckLift, 0, 9);
      headLift = follow(headLift, 0, 7);
      droop = follow(droop, 0, 7);
    }
    // The head checks first, then the shoulders and finally the hind legs.
    // Keep some load on the stance until the beam pressure falls away.
    const elapsed = firing ? 1.15 - mon.nukeFire : 0;
    const pressure = firing ? ease(elapsed/.19)*ease(mon.nukeFire/.35) : 0;
    const snap = firing ? kick(elapsed,.064) : 0;
    const shoulders = firing ? kick(elapsed-.016,.096) + .26*pressure : 0;
    const haunches = firing ? kick(elapsed,.204)**3 + .23*pressure : 0;
    const back = .057*haunches, pull = .074*shoulders;
    // Only a completed, grounded discharge needs the four reset steps.
    // Blend straight into the gait if the player moves during recovery.
    if (firing) {
      recoveryTime = 0;
      recoveryWeight = mon.air || mon.inWater ? 0 : 1;
    } else if (recoveryWeight > 0) {
      recoveryTime += dt;
      if (k || recoveryTime > 1.3) recoveryWeight = 0;
      else if (speed > .12 || st.down || mon.air || mon.inWater || recoveryWeight < 1) {
        // Start the stride on the diagonal that was already lifting.
        if (recoveryWeight === 1 && speed > .12) phase = recoveryTime < .555 ? .5 : 0;
        recoveryWeight = Math.max(0, recoveryWeight - dt*4.5);
      }
    }
    const recovery = firing ? 0 : ease(recoveryWeight) * (1 - ease((recoveryTime-1.14)/.16));
    const support = brace + recovery * (1 - ease((recoveryTime-.27)/.78) - brace);
    const lean = recovery * .035 * (2*ease((recoveryTime-.19)/.24) - ease(recoveryTime/.16)
      - 2*ease((recoveryTime-.71)/.24) + ease((recoveryTime-.98)/.19));
    const run = clamp(speed/5,0,1), active = Math.min(1,speed*2.4)*(1-(st.down || 0))*(1-Math.max(brace,recovery));
    const amplitude = (1.44 + .84*run) * active;
    phase = (phase + rate*dt/(1.44 + .84*run)) % 1;
    const beat = phase * Math.PI * 2, breath = Math.sin(2.4*st.t);
    const sink = .166*arch, thrust = .096*arch;
    const bounce = .012*breath*(1-support) - active*(.045+.024*Math.cos(beat*2 - 1.7)) - .27*st.crouch*(1-support) - .217*support - .051*haunches - sink;
    bones.hips.position.y = rest + bounce;
    bones.hips.position.z = hipZ - back;
    // Counter the stride with a small lateral weight shift over the loaded pair.
    bones.hips.position.x = active*.037*Math.sin(beat + .6) + lean;
    const heave = .09*support - .036*shoulders + sink;
    bones.chest.rotation.x = -.32*arch;
    bones.chest.position.y = chest.y + heave;
    bones.chest.position.z = chest.z + .076*support - pull + thrust;
    bones.neck.position.y = neck.y + .103*neckLift;
    bones.neck.position.z = neck.z + .127*gape - .099*snap - .289*neckLift;
    // Offset the shoulder's arc in the foot solver so the claws stay put.
    const arm = bones.arm_L.position;
    shoulder.copy(arm).applyQuaternion(bones.chest.quaternion).sub(arm);
    const rise = heave + shoulder.y, draw = pull - thrust - shoulder.z;
    for (let i=0;i<legs.length;i++) legs[i](phase,run,amplitude,bounce + (i%2===0 ? rise : 0),st,support,back + (i%2===0 ? draw : 0),lean,recoveryTime,recovery);
    const roar = st.roar * (1 - coil);
    bones.neck.rotation.set(.13*st.eat - .34*roar + .035*active*Math.sin(beat*2), st.look*.19, 0);
    bones.head.rotation.set(.09*st.eat - .24*roar - .08*st.breath - .017*breath, st.look*.32, .035*active*Math.sin(beat));
    bones.jaw.rotation.x = -.21 + .68*Math.max(st.roar,st.breath,st.eat) + .015*breath;
    // During discharge the usual roar would throw the head skyward.
    // Aim the open mouth along the beam, with the throat behind the fangs.
    const beam = firing ? mon.nukeBeam : null;
    // Meet the crosshair on the downswing so the head doesn't snap when the ray locks.
    const aim = beam ? 1 : mon.nukeT > 0 ? ease(1 - mon.nukeT/.35) : 0;
    const target = beam ? Math.asin(clamp(beam.dy,-1,1)) : mon.mv?.pit ?? -.07;
    const pitch = -.07 + aim * (clamp(target,-.58,.58) + .07);
    const yaw = (beam ? Math.atan2(beam.dx,beam.dz) : mon.mv?.yaw ?? mon.yaw) - mon.yaw;
    const turn = aim * clamp(Math.atan2(Math.sin(yaw),Math.cos(yaw)), -.6,.6);
    bones.neck.rotation.x = bones.neck.rotation.x*(1-brace) - .144*gape - .083*snap - .045*haunches - .53*neckLift;
    bones.neck.rotation.y = bones.neck.rotation.y*(1-brace) + turn*.34;
    // Share the turn along the neck. The two rotations compose to the same
    // aim while the gills and overlapping plates follow a shallow curve.
    if (bones.neck_upper) {
      bones.neck_upper.quaternion.identity().slerp(bones.neck.quaternion,.38);
      bones.neck.quaternion.slerp(identity,.38);
    }
    bones.head.rotation.x = bones.head.rotation.x*(1-brace) - (.081+pitch)*gape + .054*shoulders;
    bones.head.rotation.y = bones.head.rotation.y*(1-brace) + turn*.66;
    // The skull inherits both parent rotations. Counter their pitch until
    // it catches up, leaving the neck free to carry the base of the skull.
    bones.head.rotation.x += .32*(arch-headLift) + .53*(neckLift-headLift) + droop;
    bones.jaw.rotation.x += (.72 - bones.jaw.rotation.x)*gape + .19*headLift;
    bones.anchor_mouth.position.y = mouth.y - .098*gape - .048*headLift;
    bones.anchor_mouth.position.z = mouth.z - .372*gape - .115*headLift;
    atomicBeam.update(mon, beam, st.t);
    // Each joint follows the preceding one. Use absolute pitch targets so
    // the delay along the chain cannot wind the hook into an extra turn.
    let drive = coil, priorPitch = 0;
    const yawBlend = 1 - Math.exp(-12*dt);
    for (let i = 0; i < tail.length; i++) {
      const old = load[i];
      const weight = load[i] = follow(old, drive, i===0 && !k ? 5.2 : 24 - i*.78);
      drive = (old + weight)*.5;
      const lag = i/9, time = elapsed - .045*i;
      const ripple = firing ? (kick(time,.22)**3 - .72*kick(time-.12,.27)**3)*ease(mon.nukeFire/.28) : 0;
      const tailPitch = (curl[i] + (peakCurl[i]-curl[i])*arch)*weight + lag*.16*ripple;
      const sway = .04*Math.sin(st.t*1.83 - i*.49) + active*.066*Math.sin(beat-i*.48);
      const wag = sway + clamp(st.turn || 0,-1,1)*.087;
      // Carry the side swing through the walk-to-brace transition. Filtering
      // both the target and the joint prevents a snap as the stride stops.
      const yaw = (i<3 ? .13 : .018)*(1-arch) + peakYaw[i]*arch;
      const sweep = wag*(1-weight) + weight*yaw + .03*(weight-coil);
      yawTarget[i] += (sweep-yawTarget[i])*yawBlend;
      const joint = tail[i].rotation;
      joint.set(tailPitch - priorPitch + .018*Math.sin(st.t*2-i*.5), joint.y + (yawTarget[i]-joint.y)*yawBlend, 0);
      priorPitch = tailPitch;
    }
    // Fade before the neck drops, independent of the later audio hush.
    const lit = mon.nukeT > 0 ? ease((mon.nukeT-downswing-.02)/.12) : 1;
    atomicCharge.update(mon,dt,k,firing,levels[2].visible,lit);
    const glow = 1.6 + (mon.breathOn ? 2.5*charge : 0) + .16*breath;
    light.emissiveIntensity = .22 + (glow-.22)*lit;
  }
  return { scene, bones, pose, setLOD, atomicBeam, atomicCharge, dispose() {
    atomicCharge.dispose();
    atomicBeam.dispose();
    scene.traverse(o => { if (o.isSkinnedMesh) o.skeleton.dispose(); });
  } };
}
