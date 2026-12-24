// LOOK (js/alive.js): the hero turns its head to a helicopter, a blast and a lightning strike. A real match, no rival. Usage: node tools/test/look.js   (HERO=ferrox for another monster)
const boot=require('./boot.js');
boot({mode:'free',truce:0,startR:6,military:true,rivals:[],hero:process.env.HERO||'deepmaw',mood:'night'},async(t,run)=>{await run(async()=>{endIntro();const {AL}=await import('./js/alive.js');const {WX}=await import('./js/wx.js');AL.idle=false;const P=g.player;for(let i=0;i<200&&!(P.model.kz.cur&&P.model.kz.f===2);i++){g.step(1/30);await new Promise(q=>setTimeout(q,30));}
g.updateMilitary=()=>{};const D=180/Math.PI;const kz=P.model.kz,W=U.angDiff||((a,b)=>Math.atan2(Math.sin(b-a),Math.cos(b-a)));
const head=()=>{P.model.group.updateMatrixWorld(true);const e=kz.cur.bones.head.matrixWorld.elements;return Math.atan2(e[8],e[10]);};
const want=(x,z)=>Math.atan2(x-P.x,z-P.z);const n=(a)=>+(Math.atan2(Math.sin(a),Math.cos(a))*D).toFixed(0);
const rest=(k)=>{for(let i=0;i<k;i++){P.invuln=9;P.hp=1;g.step(1/30);}};rest(60);
const watch=(k,f)=>{const o=[];for(let i=0;i<k;i++){P.invuln=9;P.hp=1;if(f)f(i);g.step(1/30);if(i%5===4)o.push(n(head()-P.yaw));}return o;};
const at=(deg,d)=>{const a=P.yaw+deg/D;return[P.x+Math.sin(a)*d,P.z+Math.cos(a)*d];};
{const[x,z]=at(35,40);const e=g.ents.add('heli',x,P.y+16,z,{});const k=e&&e.k.name;if(e&&!g.milList.includes(e))g.milList.push(e);const o=watch(75,()=>{if(e){e.x=x;e.z=z;e.y=P.y+16;e.alive=true;}});ok('heli at +35',!!e&&Math.max(...o.slice(5))>15,{k,o,on:kz.al.on||kz.al.kind});if(e){const i=g.milList.indexOf(e);if(i>=0)g.milList.splice(i,1);try{g.ents.kill?g.ents.kill(e):g.ents.remove(e);}catch(q){}}}
rest(120);
{const[x,z]=at(-35,45);const fx=g.fx;let err='';try{g.destroy.explode?g.destroy.explode(x,P.y+4,z,10):0;}catch(q){err=String(q);}try{fx.explosion&&fx.explosion(x,P.y+4,z,10);}catch(q){err+=q;}const o=watch(75);ok('blast at -35',Math.min(...o)<-15,{o,err});}
rest(120);
{const[x,z]=at(30,1);const dx=x-P.x,dz=z-P.z;const o=watch(75,(i)=>{WX.flashDir.x=dx;WX.flashDir.y=0.4;WX.flashDir.z=dz;WX.flash=i<4?0.9:0;});ok('lightning at +30',Math.max(...o)>12,{o});}
});});
