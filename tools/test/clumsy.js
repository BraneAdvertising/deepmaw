// How often a clumsy player eats in the web version: walks only, aims up to 35 degrees off, reacts after 0.4 s. The size is held. Same pilot as godot/test/play (clumsy).
// node tools/test/clumsy.js      RS=0.3,0.6,1,2,3  SEEDS=3  SECS=60
process.env.NODE_PATH=process.env.NODE_PATH||'/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
(async()=>{ const t=await H.start({device:'desktop'}); try{ await t.load('?seed=7&q=low&kaiju=0'); await t.manual();
 const RS=(process.env.RS||'0.3,0.6,1,2,3').split(',').map(Number), SECS=+(process.env.SECS||60), N=+(process.env.SEEDS||3);
 for(const place of (process.env.PLACES||'beach,town').split(',')) for(const R of RS){ const all=[]; for(let seed=1;seed<=N;seed++) all.push(await t.page.evaluate(async({R,SECS,seed,place})=>{
   const g=window.__dm, U=await import('./js/util.js'); g.raf=()=>{}; if(window.__cs!==seed){ window.__cs=seed; } await g.build({mode:'free',seed:7,mood:'day',size:1,density:1,timer:0,military:false,startR:R,growth:1,hero:'deepmaw',rivals:[],reach:'city',startTier:0},()=>{});
   g.begin(); g.paused=false; for(let i=0;i<30;i++) g.step(1/30); const P=g.player; let s=seed*7919; const rnd=()=>{ s=(s*1103515245+12345)&0x7fffffff; return s/0x7fffffff; };
   if(place==='town'){ const e=g.ents.list?g.ents.list.find(e=>e.alive&&e.k.group==='person'):null; let best=null; const L=[]; g.ents.query(0,0,220,(e)=>{ if(e.alive&&e.k.group==='person') L.push(e); }); best=L[Math.floor(rnd()*L.length)]; if(best){ P.x=best.x+6; P.z=best.z+6; } }
   let meals=0, life=0, people=0; const kinds={}; const oe=g.onEat.bind(g); g.onEat=(m,e)=>{ if(m===P){ meals++; if(e.k.cat==='life') life++; if(e.k.group==='person') people++; kinds[e.k.name]=(kinds[e.k.name]||0)+1; } return oe(m,e); };
   let prey=null, err=0, think=0, roll=0, look=P.yaw, seen=null, dir=P.yaw; const hist=[]; const x0=P.x,z0=P.z; let runs=0,n=0;
   for(let i=0;i<SECS*30;i++){ P.mass=P.massTarget=U.rToMass(R); P.R=R; P.hp=1; P.downed=0; P.stun=0; const dt=1/30; think-=dt; roll-=dt; if(roll<=0){ roll=0.7; err=(rnd()*2-1)*35*Math.PI/180; }
     if(think<=0){ think=0.4; if(prey&&(!prey.alive||prey.abs||(prey._cl=(prey._cl||0)+0.4)>8)) prey=null; if(!prey){ let bv=0; g.ents.query(P.x,P.z,25+22*R,(e)=>{ if(!e.alive||e.abs||e.size>1.25*R||e.size<0.12*R||e._cl>8||e.k.ai==='heli'||e.k.ai==='jet') return; const dx=e.x-P.x,dz=e.z-P.z,d=Math.hypot(dx,dz); if(Math.abs(e.y-P.y)>2*R+1) return; let a=Math.atan2(dx,dz)-P.yaw; a=Math.atan2(Math.sin(a),Math.cos(a)); if(d>3*R&&Math.abs(a)>1.2) return; const v=e.size/(d+2*R)*(0.5+0.5*rnd()); if(v>bv){ bv=v; prey=e; } }); }
       if(prey) dir=Math.atan2(prey.x-P.x,prey.z-P.z); else { dir+= (rnd()-0.5)*1.6; if(Math.hypot(P.x-x0,P.z-z0)>120) dir=Math.atan2(x0-P.x,z0-P.z); } }
     hist.push(dir); const a=(hist.length>12?hist[hist.length-13]:dir)+err; g._cin=[Math.sin(a),Math.cos(a)];
     const st=P.step?null:null; const up=P.update; P.in.x=Math.sin(a); P.in.z=Math.cos(a); if(!P._cw){ P._cw=1; Object.defineProperty(P.in,'x',{get:()=>g._cin[0],set:()=>{},configurable:true}); Object.defineProperty(P.in,'z',{get:()=>g._cin[1],set:()=>{},configurable:true}); }
     g.step(dt); if(prey&&prey.rx&&prey.rx.s===3) runs++; n++; }
   g.onEat=oe; return {meals,life,people,kinds,sp:+P.speed().toFixed(2),moved:+Math.hypot(P.x-x0,P.z-z0).toFixed(0),runs:Math.round(100*runs/n)}; },{R,SECS,seed,place}));
  const k={}; for(const a of all) for(const q in a.kinds) k[q]=(k[q]||0)+a.kinds[q]; const top=Object.entries(k).sort((a,b)=>b[1]-a[1]).slice(0,6).map(q=>q.join(' ')).join(', ');
  console.log(`WEB ${place} R ${R}: meals a minute ${all.map(a=>(a.meals*60/SECS).toFixed(0)).join(' ')}; alive ${all.map(a=>a.life).join(' ')}; people ${all.map(a=>a.people).join(' ')}; walks ${all[0].sp} m/s; prey running ${all.map(a=>a.runs).join(' ')} %; moved ${all.map(a=>a.moved).join(' ')} | ${top}`); }
 console.log('errs', JSON.stringify(t.errs.slice(0,6))); }catch(e){ console.log('FAIL',e.message.slice(0,1500)); console.log(JSON.stringify(t.errs.slice(0,6))); } process.exit(0); })();
