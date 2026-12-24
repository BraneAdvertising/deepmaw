// Optional three.js r170 adapter. Use one loaded scene per independently driven character.
import {TextureLoader, SRGBColorSpace, ShaderChunk, MathUtils, Color, Quaternion, Vector3} from 'three';

const clamp = x => Math.min(1, Math.max(0, x));
// a normal map packed as BC5 (js/bc7.js) has no blue: z from x and y
export const KZN = 'vec3 kzN(vec3 c){ if(c.b==0.0){ vec2 q=c.rg*2.0-1.0; c.b=0.5+0.5*sqrt(max(0.0,1.0-dot(q,q))); } return c; }\n';
const maps = ['wounded_basecolor', 'wounded_normal', 'wounded_orm',
              'wounded_emissive', 'charge_emissive', 'order'];

// getTexture(url, srgb) (optional): a shared texture for a side map; the caller then owns those textures (dispose() leaves them alone).
export async function bindKaiju(gltf, form, directory = form.glb.slice(0, form.glb.lastIndexOf('/')+1), getTexture = null) {
  const scene = gltf.scene;
  const loader = new TextureLoader();
  const prefix = directory + form.glb.split('/').pop().replace(/\.glb$/, '_');
  const textures = await Promise.all(maps.map(async (name, i) => {
    if (getTexture) return getTexture(prefix + name + '.webp', [0,3,4].includes(i));
    const tex = await loader.loadAsync(prefix + name + '.webp');
    tex.flipY = false;
    if ([0,3,4].includes(i)) tex.colorSpace = SRGBColorSpace;
    return tex;
  }));
  const u = {visorPower: {value:1}, dmg: {value:0}, powerK: {value:0}, flux: {value:new Color(form.glow)}};
  maps.forEach((key,i) => u[key] = {value:textures[i]});
  const shaders = new Set(), targets = new Map(), levels = [];
  const bones = Object.fromEntries(Object.keys(form.bones).map(n => [n, scene.getObjectByName(n)]));
  scene.traverse(obj => {
    if (obj.userData.lod !== undefined) levels.push([obj, obj.name.replace(/_LOD\d$/, '')]);
    if (!obj.isMesh) return;
    obj.frustumCulled = false; // bounding spheres can be stale after procedural posing
    for (const [key,index] of Object.entries(obj.morphTargetDictionary || {})) {
      if (!targets.has(key)) targets.set(key, []);
      targets.get(key).push([obj,index]);
    }
    shaders.add(obj.material);
  });
  for (const material of shaders) {
    const throat = material.name === 'throat_glow';
    const visor = material.name === 'visor';
    material.customProgramCacheKey = () => 'kaiju-170-' + material.name;
    material.onBeforeCompile = shader => {
      Object.assign(shader.uniforms, u);
      let source = shader.fragmentShader;
      const change = (chunk, oldCode, newCode) => {
        const src = ShaderChunk[chunk];
        if (!src.includes(oldCode)) throw Error('Expected r170 shader chunk ' + chunk);
        source = source.replace('#include <' + chunk + '>', src.split(oldCode).join(newCode));
      };
      source = 'uniform float dmg, powerK, visorPower; uniform vec3 flux;\nuniform sampler2D ' + maps.join(', ') + ';\n' + KZN + source;
      source = source.replace('#include <map_fragment>', `
        vec2 timing = texture2D(order, vMapUv).rg;
        float injury = dmg == 0.0 ? 0.0 : smoothstep(1.0-dmg,1.046-dmg,timing.r);
        float ignite = powerK == 0.0 ? 0.0 : smoothstep(0.0, 0.1, powerK*1.12 - timing.g);
        vec3 injuredORM = texture2D(wounded_orm,vMapUv).rgb;
        diffuseColor *= mix(texture2D(map,vMapUv),texture2D(wounded_basecolor,vMapUv),injury);
      `);
      change('roughnessmap_fragment','texelRoughness.g','mix(texelRoughness.g,injuredORM.g,injury)');
      change('metalnessmap_fragment','texelMetalness.b','mix(texelMetalness.b,injuredORM.b,injury)');
      change('aomap_fragment','texture2D( aoMap, vAoMapUv ).r','mix(texture2D(aoMap,vAoMapUv).r,injuredORM.r,injury)');
      change('normal_fragment_maps','texture2D( normalMap, vNormalMapUv ).xyz','mix(kzN(texture2D(normalMap,vNormalMapUv).xyz),kzN(texture2D(wounded_normal,vMapUv).xyz),injury)');
      shader.fragmentShader = source.replace('#include <emissivemap_fragment>', `
        totalEmissiveRadiance *= mix(texture2D(emissiveMap,vEmissiveMapUv).rgb, texture2D(wounded_emissive,vMapUv).rgb,injury);
        totalEmissiveRadiance += 1.8*ignite*texture2D(charge_emissive,vMapUv).rgb;
      ` + (throat ? 'totalEmissiveRadiance += flux*powerK*1.5;' : '') + (visor ? 'totalEmissiveRadiance *= visorPower;' : ''));
    };
    material.needsUpdate = true;
  }
  let lod = 0, damageStage = 0, desiredJaw = form.jaw.rest;
  let swimAmount = 0, turn = 0;
  function update(){
    for (const [obj,name] of levels){
      let on = obj.userData.lod === lod;
      if (name.startsWith('brk_')) {
        const broken = name.endsWith('_broken');
        const rule = form.breakables[name.replace(/_broken$/, '')];
        on = on && ((damageStage >= rule.stage) === broken);
      }
      if (form.armor[name]) on = on && damageStage < form.armor[name].stage + 1;
      obj.visible = on;
    }
  }
  function morph(key,value){
    for (const [mesh,i] of targets.get(key) || []) mesh.morphTargetInfluences[i] = clamp(value);
  }
  function setCharge(value){
    u.powerK.value = clamp(value);
    for (const step of form.charge) {
      const t = MathUtils.smoothstep(value,step.start,step.end);
      morph(step.target,t);
      for (const [name,[axis,amt]] of Object.entries(step.bones)){
        if(name === 'jaw') continue;
        if(axis.startsWith('t')){
          const a=axis[1];
          bones[name].position[a] = form.bones[name].translation['xyz'.indexOf(a)] + amt*t;
        }else bones[name].rotation[axis] = MathUtils.degToRad(amt*t);
      }
    }
    if(form.character === 'FERROX') setJaw(desiredJaw);
    if(turn && form.character==='DEEPMAW') setTurn(turn);
  }
  function setDamage(value, stage = value >= .79 ? 3 : value >= .48 ? 2 : value > 0 ? 1 : 0){
    u.dmg.value = clamp(value); damageStage = stage; update();
    morph('wound_eye_L',stage >= 2 ? 1 : 0); morph('brow_pain',value);
    morph('wound_open',stage >= 3 ? 1 : stage === 2 ? .872 : 0);
  }
  function tick(seconds){
    const s = Math.floor(seconds*19);
    const dropout = Math.sin(s*35.71) + Math.sin(s*3.83) > 1.02;
    u.visorPower.value = damageStage >= 2 ? (dropout ? .09 : .84+.16*Math.cos(51*seconds)) : 1;
  }
  // Degrees in the character brief. Only the specified axes are written.
  function setJoint(side,joint,degrees){
    if (side!=='L' && side!=='R') throw new Error('Use L or R for side');
    const table={shoulder:['Swing','upperarm',-90,90],raise:['Raise','upperarm',0,100],
      elbow:['Elbow','forearm',0,120],hip:['Hip','thigh',-40,110],
      knee:['Knee','shin',0,140],ankle:['Ankle','foot',-60,60],wrist:['Wrist','hand',-60,60]};
    if(!Object.hasOwn(table,joint)||!Number.isFinite(degrees))throw new Error('Unknown joint or invalid angle');
    const [label,link,low,high]=table[joint], bone=link+'_'+side;
    const [axis,a]=form.rom_test.poses[label+' A'][bone], b=form.rom_test.poses[label+' B'][bone][1];
    const t=clamp((degrees-low)/(high-low));
    const angle=joint==='shoulder' ? b+(a-b)*t : a+(b-a)*t;
    bones[bone].rotation[axis]=MathUtils.degToRad(angle);
  }
  function setLimb(side,hipForward=0,armForward=0){
    if (side!=='L' && side!=='R') throw new Error('Use L or R for side');
    const p=form.limbGuide, rad=MathUtils.degToRad;
    const z=(a,b)=>MathUtils.smoothstep(a,5,b);
    const hip=MathUtils.clamp(hipForward,-40,110);
    const arm=Math.max(MathUtils.clamp(armForward,-90,90),hip>5 ? p.clearSwing*z(hip,44) : -90);
    const s=side==='L' ? 1 : -1;
    const spread=p.legSpread*z(hip,48);
    const lift=Math.max(p.armClearance*z(hip,44),p.foreSpread*z(arm,62),p.aftSpread*z(-arm,59));
    bones['thigh_'+side].rotation.set(rad(-hip),0,rad(s*spread),'XYZ');
    bones['shin_'+side].rotation.x=rad(p.kneeFold*z(hip,71));
    bones['upperarm_'+side].rotation.set(rad(-arm),0,rad(s*lift),'XYZ');
  }
  function setJaw(degrees){
    desiredJaw = MathUtils.clamp(degrees,0,75);
    const minimum = form.character === 'FERROX' ? 24*MathUtils.smoothstep(u.powerK.value, .4, .6) : 0;
    const angle = Math.max(desiredJaw,minimum);
    bones.jaw.rotation.x = MathUtils.degToRad(angle-form.jaw.rest);
    morph('jaw_open_fix',(angle-form.jaw.rest)/form.jaw.maximum);
    if(turn && form.character==='DEEPMAW') setTurn(turn);
  }
  // A base pose, like setLimb. Apply additional steering after this call.
  // The pelvis, jaw, eyes, charge controls and tail stay independent.
  function setSwim(value) {
    const swim = form.rom_test?.poses?.Swim;
    if (!swim) return;
    const t = swimAmount = clamp(value);
    for (const [name, [axis, angle]] of Object.entries(swim)) {
      bones[name].rotation[axis] = MathUtils.degToRad(t * angle);
    }
    if(turn) setTurn(turn);
  }
  // Optional coordinated aim. The neck alone can turn an open lower jaw
  // into the shoulder. Use some thoracic rotation and lift the muzzle.
  const X=new Vector3(1,0,0), Y=new Vector3(0,1,0), tmp=new Quaternion();
  const neck=['neck_1','neck_2','head'], fullChain=['spine_1','spine_2','chest',...neck];
  const ape={neck_1:.255,neck_2:.33,head:.415};
  function setTurn(degrees) {
    if(!Number.isFinite(degrees)) throw new Error('Expected a finite head angle');
    turn=MathUtils.clamp(degrees,-60,60);
    const pose=form.rom_test.poses, water=pose.Swim;
    const ramp=MathUtils.smoothstep, rad=MathUtils.degToRad;
    const arc=Math.abs(turn), pressure=ramp(u.powerK.value,.6,.8);
    const share=water ? Math.sign(turn)*30*ramp(arc,8,60)*
      Math.max(swimAmount,pressure,ramp(desiredJaw,25,59)) : 0;
    const lift=water ? (10+10*pressure)*(1-.5*swimAmount)*
      ramp(desiredJaw,31,67)*ramp(arc,0,35) : 0;
    let pitch=0;
    for(const name of water ? fullChain : neck) {
      const joint=pose['Look B'][name];
      const yaw=form.character==='GORMAUL' ? turn*ape[name] :
        joint ? (turn-share)*joint[1]/60 : share*pose['Twist B'][name][1]/30;
      const next=pitch+swimAmount*(water?.[name]?.[1] || 0)-(name==='head' ? lift : 0);
      // Untilt the parent's axis before yaw so the swimming pose stays level.
      bones[name].quaternion.setFromAxisAngle(X,rad(-pitch))
        .multiply(tmp.setFromAxisAngle(Y,rad(yaw)))
        .multiply(tmp.setFromAxisAngle(X,rad(next)));
      pitch=next;
    }
  }
  update();
  return {scene,bones,morph,setJoint,setLimb,tick,setTurn,setJaw,setSwim,setCharge,setDamage,setLOD(level){lod=level;update()},
          dispose(){if(!getTexture) textures.forEach(tex=>tex.dispose())}};
}
