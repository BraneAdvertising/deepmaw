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
const adultStride = 1.44/(1-.84/5);
const juvenile = process.argv[3]==='Juvenile';
const stride = juvenile ? 1.34 : 1.22;
const runFrames = 18, runStride = juvenile ? 3.04 : 2.88;

// A four-beat walk for the hatchling's short legs. Move each girdle over
// its support paw, letting the shoulders counter the pelvis under the head.
function walkBody(bones, cycle) {
  const beat = cycle*tau, shoulders = beat+tau*.15;
  const {hips,chest} = bones;
  hips.position.x = -.058*Math.sin(beat-.4);
  hips.position.y = skeleton.hips.world[1]-.034-.019*Math.cos(2*beat-.85);
  hips.rotation.y = .076*Math.cos(beat-.24);
  chest.rotation.y = -hips.rotation.y-.055*Math.cos(shoulders-.24);
  bones.neck.rotation.y = .038*Math.cos(shoulders-.24);
}

// Cubic interpolation preserves the arc between the gather, push and landing.
function arcThrough(values, t) {
  const i = Math.floor(t), u = t-i;
  const key = j=>values[T.MathUtils.clamp(j,0,values.length-1)];
  return T.MathUtils.lerp(key(i),key(i+1),ease(u)) +
    .5*u*(1-u)*((1-u)*(key(i+1)-key(i-1))-u*(key(i+2)-key(i)));
}

function runBody(bones, cycle) {
  const beat = tau*cycle;
  const {hips,chest,neck,neck_upper,head,jaw} = bones;
  // Catch the weight on the right shoulder, pass it across the chest,
  // then drive the hindquarters up behind the forequarters.
  const play = Math.cos(.5*beat-2.38);
  // Let the shoulders start falling while the hind paws still carry weight.
  // Settle through both front contacts before lifting the chest again.
  const rear = .036+.119*Math.cos(beat-1.25);
  const fore = (juvenile ? .092 : .047)+(.16+.012*play)*Math.cos(beat-4.49);
  const pitch = (rear-fore)/(juvenile ? 1.56 : 1.32);
  const twist = .067*Math.sin(beat-2.45);
  hips.position.y = skeleton.hips.world[1]+rear;
  hips.position.x = .052*Math.sin(beat-.85);
  hips.rotation.set(pitch,twist,-.028*Math.sin(beat-1.4),'YXZ');
  chest.rotation.set(-.45*pitch,-twist+.094*Math.sin(beat-1.25),.064*Math.cos(beat-.37));
  neck.rotation.set(.012-.30*pitch,-.064*Math.sin(beat-1.25),-.025*Math.cos(beat-.37));
  neck_upper.rotation.set(-.018-.22*pitch,-.025*Math.sin(beat-1.25),0);
  head.rotation.set(-.025+.045*Math.sin(beat-.95),.043*play,.04*Math.sin(beat)+.061*play);
  jaw.rotation.x = .14-.074*Math.cos(beat-.4)+.026*play;

  // Follow the pelvic pitch at the base, keeping the wag centered between
  // the thighs. Spread the bend so the spines above the hips stay apart.
  let lastPitch = pitch, lastYaw = twist;
  let lift = 0, sway = 0;
  for(let i=0;i<10;i++){
    const wave = beat-.28*i;
    const up = .15+.027*i+.063*play+(.144+.01*i)*Math.cos(wave+.7);
    const across = (.20+.048*i)*Math.sin(wave-1.85)+(.08+.029*i)*Math.sin(.5*wave+.42);
    const flex = ease((i+2)/8);
    // Return the withheld swing over the outer tail to keep the tip's arc.
    lift += (up-pitch)*(1-flex);
    sway += across*(1-flex);
    const carry = .2*ease((i-2)/5);
    const tipPitch = T.MathUtils.lerp(pitch,up,flex)+carry*lift;
    const tipYaw = across*flex+carry*sway;
    bones['tail_'+i].rotation.set(tipPitch-lastPitch,tipYaw-lastYaw,0);
    lastPitch = tipPitch;
    lastYaw = tipYaw;
  }
}

// A rotary gallop. The hind pair lands half a stride after the front pair.
// Hold the front paws one frame longer to carry the transfer to the hips.
function gallopPaw(goal,front,sign,frame,upper){
  const contact = front ? (sign>0 ? 3 : 0) : runFrames/2+(sign>0 ? 0 : 3);
  const t = (frame+runFrames-contact)%runFrames;
  const travel = runStride/runFrames;
  const offset = front ? -.088 : .135;
  if(front) goal.x += sign*(juvenile ? .02 : -.045);
  if(t<=(front ? 5 : 4)){
    goal.z += (2-t)*travel+offset;
    return 0;
  }
  // Trail the wrist past the elbow before turning the pads forward.
  // The reaching paw stays high while its partner takes the weight.
  const key = values=>arcThrough(values,t-3);
  const reach = front ? [offset-3*travel,-.746,-.892,-.841,-.56,-.228,.062,.287,.432,.51,.53,.476,.37] :
                         [-.26,-.316,-.385,-.391,-.327,-.237,-.07,.08,.2,.31,.405,.456,.486];
  goal.z += key([offset-travel,offset-2*travel,...reach,offset+2*travel,offset+travel]);
  const dy = upper.matrixWorld.elements[13]-skeleton[upper.name].world[1];
  const height = front ? [0,.11,.23,.29,.254,.184,.163,.223,.316,.389,.406,.312,.155] :
                          [.086,.18,.246,.257,.188,.125,.09,.025,-.012,.008,.029,.054,.039];
  const lift = Math.sin(Math.PI*(t-4)/(runFrames-4));
  const rise = front ? ease((t-7)/5)*ease((runFrames-t)/4) : ease(Math.min(t-4,runFrames-t)/4);
  goal.y += key([0,0,...height,0,0]) + dy*rise;
  if(!front && sign<0) goal.y += .095*pulse(t,12,14.7,15.2,18);
  if(front) goal.x += sign*(.072*pulse(t,11,14,15,18)-.065*lift*lift);
  else goal.x += sign*.116*lift*lift;
  return front ? .48*pulse(t,5,8,8.42,11.35)-.71*pulse(t,10.8,13.6,15.65,18)
               : .39*pulse(t,4,8,9,12.8)-.11*pulse(t,12,14,15,18);
}

function groundGait(bones, cycle, running) {
  if(running) runBody(bones,cycle);
  else walkBody(bones,cycle);
  bones.hips.updateMatrixWorld(true);

  // Set targets in the unrotated travel frame. Keep the sole stationary
  // through stance and swing it out past the body with a little toe roll.
  for (const [side,sign] of [['R',-1],['L',1]]) {
    for (const front of [false,true]) {
      const keys = front ? ['arm','elbow','hand'] : ['thigh','shin','foot'];
      const [upper,lower,paw] = keys.map(k=>bones[k+'_'+side]);
      const goal = new T.Vector3(...skeleton[paw.name].world);
      let roll;
      if(running){
        roll = gallopPaw(goal,front,sign,cycle*runFrames,upper);
      } else {
        const t = (cycle+(front ? .65 : 0)+(sign>0 ? .5 : 0))%1;
        const u = Math.max(0,(t-.6)/.4);
        const lift = Math.sin(Math.PI*u)**2;
        goal.z += stride*(.3-t+ease(u))+(front ? -.046 : .065);
        goal.y += lift*(front ? .125 : .112);
        goal.x += sign*lift*(front ? .042 : .058);
        roll = .17*lift*Math.sin(tau*u);
      }

      // Rotate the fixed-length chain out to the paw's lane, then solve
      // the two segments in that plane. A clamped reach would slide the paw.
      const delta = goal.sub(new T.Vector3().setFromMatrixPosition(upper.matrixWorld));
      const a = lower.position, b = paw.position, width = a.x+b.x;
      const drop = Math.sqrt(delta.y**2+delta.x**2-width**2);
      const spread = Math.atan2(delta.x,-delta.y)-Math.atan2(width,drop);
      const line = Math.atan2(delta.z,drop), d = Math.hypot(delta.z,drop);
      const l = Math.hypot(a.y,a.z), r = Math.hypot(b.y,b.z);
      assert(d<l+r && d>Math.abs(l-r), 'unreachable '+paw.name+' at '+cycle);
      const bend = front ? -1 : 1;
      const top = Math.atan2(a.z,-a.y)-line-bend*Math.acos((d*d+l*l-r*r)/(2*d*l));
      const bottom = Math.atan2(b.z,-b.y)-line+bend*Math.acos((d*d+r*r-l*l)/(2*d*r));
      upper.rotation.set(top,0,spread,'ZXY');
      if(running){
        // Swivel the bent knee or elbow outward about the shoulder-to-paw
        // line so the limb clears the ribs without moving the contact point.
        const flex = ease((-bend*top-.25)/.74);
        const swivel = -sign*bend*flex*(front ? .175 : .22);
        upper.quaternion.premultiply(new T.Quaternion().setFromAxisAngle(delta.normalize(),swivel));
      }
      lower.rotation.x = bottom-top;
      paw.quaternion.copy(upper.quaternion).multiply(lower.quaternion).invert();
      paw.rotateX(roll);
      upper.quaternion.premultiply(upper.parent.getWorldQuaternion(new T.Quaternion()).invert());
    }
  }
}

function swim(bones, phase) {
  const {hips,chest,neck,neck_upper,head,jaw} = bones;
  const sway = Math.sin(phase), roll = Math.cos(phase);
  // Follow the pelvis with a small counter-turn through the ribs and neck.
  // The snout stays on course while the tail pushes water to either side.
  const pelvis = -.12*Math.sin(phase-.16);
  hips.position.x = .135*sway;
  hips.position.y = skeleton.hips.world[1]+.012*Math.cos(2*phase-.5);
  hips.rotation.set(.095,pelvis,.035*roll,'YXZ');
  chest.rotation.set(.025,-pelvis+.028*sway,-.023*roll);
  neck.rotation.set(.046,-.02*sway,0);
  neck_upper.rotation.set(.014,-.012*sway,0);
  head.rotation.set(-.10,.013*roll,-.01*roll);
  jaw.rotation.x = -.065+.006*Math.sin(2*phase);

  // Set each segment's heading, then key only the difference to its parent.
  // This gives the tip a delayed sweep without winding up the whole chain.
  let previous = pelvis;
  for (let i=0;i<10;i++) {
    const wave = phase-.38-.33*i;
    const heading = -(.22+.108*i)*Math.sin(wave);
    bones['tail_'+i].rotation.set(i===0 ? -.095 : .009*Math.cos(wave),heading-previous,0);
    previous = heading;
  }
  for(const [side,sign] of [['L',1],['R',-1]]) {
    const drift = sign*Math.sin(phase-.55);
    // Let the forearms turn along their own axes so the broad paws lie
    // against the flanks. The rear pair trails the base of the tail.
    const arm = bones['arm_'+side], elbow = bones['elbow_'+side], hand = bones['hand_'+side];
    arm.rotation.set(1.146+.022*drift,pelvis+sign*.053,0,'YXZ');
    elbow.rotation.set(.645,0,-sign*.008);
    elbow.rotateOnAxis(hand.position.clone().normalize(),-sign*.786);
    hand.rotation.set(.426+.025*drift,-sign*.359,0);

    const thigh = bones['thigh_'+side], shin = bones['shin_'+side], foot = bones['foot_'+side];
    const tuck = juvenile ? .062 : 0;
    thigh.rotation.set(.78+.022*drift,.165*Math.cos(phase+.08)-sign*tuck,sign*.02,'YXZ');
    shin.rotation.set(-.16,0,-sign*.11);
    shin.rotateOnAxis(new T.Vector3(...skeleton[foot.name].local).normalize(),-sign*1.16);
    foot.rotation.set(1.78+.025*drift,0,0);
    // Hold the back of the heel fixed in shin space as the toes fold aft.
    const heel = new T.Vector3(0,.01,-.14);
    const offset = heel.clone().sub(heel.applyQuaternion(foot.quaternion));
    foot.position.fromArray(skeleton[foot.name].local).add(offset);
  }
}

const clips = {};
for (const [name,frames] of Object.entries({Idle:90, Walk:30, Bite:30, Swim:45, Roar:75, AtomicBreath:183, Run:2*runFrames})) {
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
    // Drive the adult head and tail through one full beat per second.
    if(name==='Walk') { mon.z=t*adultStride; state.t=0; }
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
    if(name==='Swim') swim(bones,phase);
    if(fit && f>=0){
      if(name==='Walk') groundGait(bones,f/(2*frames),false);
      if(name==='Run') groundGait(bones,f/(2*runFrames),true);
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
  if (['Idle','Walk','Swim','Run'].includes(name)) {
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
if(path) writeFileSync(path+'/motion.json',JSON.stringify({fps,stride,runStride,skeleton,clips}));
else console.log(Object.keys(skeleton));
