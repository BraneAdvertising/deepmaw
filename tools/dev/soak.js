// node soak.js '<json cfg>' <wall s>
const H=require(process.env.H_ROOT+'/tools/test/h.js');const cfg=JSON.parse(process.argv[2]),WALL=+(process.argv[3]||150),Q=process.env.Q||'low',EV=+(process.env.EV||60);
(async()=>{const t=await H.start({viewport:{width:480,height:270}});const p=t.page;const errs=[];p.on('console',m=>{if(m.type()==='error')errs.push(m.text().slice(0,400));});p.on('pageerror',e=>errs.push('PAGE '+(e.stack||e.message).slice(0,500)));try{await t.load('?seed='+(cfg.seed||7)+'&q='+Q);await t.manual();
const T0=Date.now();const boot=await p.evaluate(async(cfg)=>{const g=window.__dm;const B=(await import('./js/ai.js')).Brain;const C=Object.assign({mode:'free',seed:7,mood:'day',size:1,density:1,timer:0,military:true,startR:1.1,growth:1,hero:'deepmaw',rivals:[],reach:'cosmos',startTier:0},cfg);
 window.__go=async()=>{await g.build(C,()=>{});g.begin();g.paused=false;if(g.governor)g.governor.enabled=false;if(!g.player.human)g.player.brain=new B(g.player,g,cfg.bot||'hard');};await window.__go();window.__bad=[];window.__n=0;
 window.__run=(n,ev)=>{const E=[];const f=Number.isFinite;for(let i=0;i<n;i++){if(g.state!=='play')break;try{g.step(1/30);}catch(e){E.push('step '+(e.stack||e).toString().slice(0,500));}
  if(++window.__n%ev===0){try{g.render(1/30);}catch(e){E.push('render '+(e.stack||e).toString().slice(0,500));}}
  if(window.__n%15===0){for(const m of g.monsters)if(!(f(m.x)&&f(m.y)&&f(m.z)&&f(m.R)&&f(m.mass)&&f(m.hp)&&f(m.yaw)))E.push('NaN '+m.palKey+' '+JSON.stringify([m.x,m.y,m.z,m.R,m.mass,m.hp,m.yaw]));const c=g.camera.position;if(!(f(c.x)&&f(c.y)&&f(c.z)))E.push('cam NaN');}
  if(E.length>5)break;}
  const I=g.renderer.info;let live=0;for(const k in {norm:1,add:1,sm:1}){const q=g.fx&&g.fx[k];if(q)for(let i=0;i<q.cap;i++)if(q.life[i]>0)live++;}
  return{E,st:g.state,t:+g.elapsed.toFixed(0),tier:g.tier,m:g.monsters.map(m=>[m.palKey||'?',+m.R.toFixed(1),+m.hp.toFixed(0),m.alive?1:0,m.brain&&m.brain.mode]),pr:I.programs.length,geo:I.memory.geometries,tex:I.memory.textures,fx:live,mb:performance.memory?Math.round(performance.memory.usedJSHeapSize/1e6):0,st2:g.stats};};
 return{pr:g.renderer.info.programs.length};},cfg);
console.log('boot',JSON.stringify(boot),((Date.now()-T0)/1000).toFixed(0)+'s');let last=-1e9,r,ends=0,all=0;
while((Date.now()-T0)/1000<WALL){r=await p.evaluate(([n,ev])=>window.__run(n,ev),[300,EV]);all+=300;if(r.E.length){errs.push(...r.E);if(errs.length>8)break;}if(r.t-last>=+(process.env.GAP||60)||r.st!=='play'){last=r.t;delete r.E;console.log(JSON.stringify(r));}
 if(r.st!=='play'){ends++;await p.evaluate(()=>window.__go());last=-1e9;console.log('--- restart');}}
console.log('steps',all,'game min',(all/1800).toFixed(1),'ends',ends);await p.evaluate(()=>window.__dm.render(1/30));await p.screenshot({path:__dirname+'/'+(process.env.TAG||'s')+'.png',timeout:200000});
}catch(e){console.log('EXC',e.message.slice(0,800));}finally{console.log('ERRS',JSON.stringify([...new Set(errs.concat(t.errs))].slice(0,8),null,1));await t.stop();}})();
