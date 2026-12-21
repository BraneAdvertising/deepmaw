// Sample the game's actual leg, neck, jaw and charge solvers against fitted joints.
// The two anchor bones carry effects, so keep them even without skin weights.
import { readFileSync, writeFileSync } from 'node:fs';
import { registerHooks } from 'node:module';
import { resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import assert from 'node:assert/strict';
import * as T from '../../../lib/three.module.min.js';

registerHooks({resolve(id, context, next) {
  if (id === 'three') return {url:pathToFileURL(resolve('lib/three.module.min.js')).href,shortCircuit:true};
  return next(id,context);
}});
const {bindAbyssal} = await import('../../../js/abyssalRig.js');
const path = process.argv[2];
const bytes = readFileSync('kaiju/abyssal/abyssal.glb');
const {nodes,skins} = JSON.parse(bytes.toString('utf8',20,20+bytes.readUInt32LE(12)));
const joints = skins[0].joints.map(i=>nodes[i]);
const fit = path ? JSON.parse(readFileSync(path+'/landmarks.json')) : null;
const skeleton = {};
for (const n of joints) {
  const parent = joints.find(p=>p.children?.includes(nodes.indexOf(n)))?.name;
  const p = new T.Vector3(...n.translation);
  if (fit) p.fromArray(fit[n.name]);
  else if (parent) p.add(new T.Vector3(...skeleton[parent].world));
  const local = p.clone();
  if (parent) local.sub(new T.Vector3(...skeleton[parent].world));
  skeleton[n.name] = {parent,world:p.toArray(),local:local.toArray()};
}
assert.equal(joints.length,30);
const fps = 30;
const ease = x=>(x=T.MathUtils.clamp(x,0,1), x*x*(3-2*x));
const pulse = (t,a,b,c,d)=>ease((t-a)/(b-a))*ease((d-t)/(d-c));
const tau = 2*Math.PI;
const stride = 1.44/(1-.84/5);
const clips = {};
for (const [name,frames] of Object.entries({Idle:90, Walk:30, Bite:30, Swim:45, Roar:75, AtomicBreath:183})) {
  const scene = new T.Group(), bones = {};
  for (const [id,{parent,local}] of Object.entries(skeleton)) {
    const b = bones[id] = new T.Bone();
    b.position.fromArray(local);
    b.name = id;
    (parent ? bones[parent] : scene).add(b);
  }
  for (let i=0;i<3;i++){
    const m = new T.SkinnedMesh();
    m.name='Abyssal_LOD'+i;
    m.material.name='Luminous';
    scene.add(m);
  }
  const rig = await bindAbyssal(scene);
  const data = clips[name] = [];
  const mon = {x:0,y:0,z:0,R:1,yaw:0,nukeDur:3,nukeT:0,nukeFire:0,
    nukeBeam:{dx:0,dy:0,dz:1,len:9},game:{tier:0,fx:{pawGust(){},glow(){},ventSteam(){}}}};
  for (let f = -fps*4; f <= frames*2; f++) {
    const t = f/(fps*2), phase = tau*f/(frames*2);
    const state = {t, eat:0,breath:0,roar:0,crouch:0,look:0,turn:0,air:0,down:0};
    if(name==='Walk') { mon.z=t*stride; state.t=0; }
    if(name==='Idle') state.look=.22*Math.sin(phase);
    if(name==='Bite') state.eat=pulse(t,.04,.32,.4,.55);
    if(name==='Roar') {
      state.roar=pulse(t,.29,.8,1.53,2.31)*(.972+.028*Math.cos(21*t));
      state.crouch=.28*pulse(t,0,.22,.38,.68);
    }
    if(name==='AtomicBreath'){
      mon.nukeT=t>0 && t<3 ? 3-t : 0;
      mon.nukeFire=t>=3 && t<4.15 ? 4.15-t : 0;
    }
    rig.pose(mon,state,1/(fps*2),0);
    // The new jaws are parted in bind pose. The adult starts with a wider gape.
    bones.jaw.rotation.x = .77*(bones.jaw.rotation.x+.21);
    if(name==='Bite') bones.jaw.rotation.x -= .139*pulse(t,.47,.55,.615,.83);
    if(name==='AtomicBreath'){
      // The hatchling's tapered tip reaches back to the shaft at full curl.
      for(const joint of [bones.tail_7,bones.tail_8]){
        const bend=joint.rotation.x;
        joint.rotation.x=bend+.045*ease((-bend-.65)/.41);
      }
    }
    if(name==='Swim') {
      // A travelling lateral wave countered by the skull. Hands scull back,
      // thighs trail and the feet point downstream on the power stroke.
      const s = Math.sin(phase), c = Math.cos(phase);
      bones.hips.position.y = skeleton.hips.world[1]+.042*Math.cos(phase*2);
      bones.hips.position.x = .075*c;
      bones.hips.rotation.set(.04,.16*s,-.105*c);
      bones.chest.rotation.y = -.21*Math.sin(phase+.7);
      bones.neck.rotation.set(.08,.075*c,0);
      bones.head.rotation.set(.04,.085*c+.05*s,.05*c);
      bones.jaw.rotation.x = .015*c;
      for(let i=0;i<10;i++)
        bones['tail_'+i].rotation.set(.013*Math.cos(phase-.4*i),(.085+.014*i)*Math.sin(phase-.5*i),0);
      for(const [side,sign] of [['L',1],['R',-1]]) {
        bones['arm_'+side].rotation.set(.62+.26*s*sign,0,sign*(.61+.17*c*sign));
        bones['elbow_'+side].rotation.x=.18+.15*c*sign;
        bones['hand_'+side].rotation.set(-.56,sign*.62,0);
        bones['thigh_'+side].rotation.set(.9-.17*s*sign,0,sign*.19);
        bones['shin_'+side].rotation.x=-.51-.14*c*sign;
        bones['foot_'+side].rotation.set(1.16,sign*.16,0);
      }
    }
    if(f%2 || f<0) continue;
    const sample={};
    for (const [id,b] of Object.entries(bones)) {
      const value=[...b.position,...b.quaternion];
      assert(value.every(Number.isFinite),name+' '+id+' '+f);
      sample[id]=value;
    }
    data.push(sample);
  }
  // Remove the low-amplitude breathing phase offset at the loop boundary.
  if (['Idle','Walk','Swim'].includes(name)) {
    for (const id in bones) {
      const a=data[0][id], b=data[frames][id];
      for(let i=1;i<=frames;i++){
        const p=data[i][id], t=ease(i/frames);
        for(let k=0;k<7;k++) p[k]+=t*(a[k]-b[k]);
        new T.Quaternion().fromArray(p,3).normalize().toArray(p,3);
      }
    }
  }
  console.log(name,data.length,'jaw min/max',...['min','max'].map(op=>Math[op](...data.map(d=>2*Math.asin(d.jaw[3]))).toFixed(3)));
}
if(path) writeFileSync(path+'/motion.json',JSON.stringify({fps,stride,skeleton,clips}));
else console.log(Object.keys(skeleton));
