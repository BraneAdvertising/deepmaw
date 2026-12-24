process.env.NODE_PATH=process.env.NODE_PATH||'/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
const TAG=process.env.TAG||'mg';
(async()=>{ const t=await H.start({device:process.env.DEV||'desktop'}); try{ await t.load('?seed=7&q='+(process.env.Q||'medium')); await t.manual();
 const run=async(fn,arg)=>t.page.evaluate(fn,arg);
 const boot=await run(()=>{ const g=window.__dm; return {quality:g.quality,gl:g.renderer.getContext().getError()}; });
 if(boot.quality!==(process.env.Q||'medium') || boot.gl!==0) throw Error('Graphics startup '+JSON.stringify(boot));
 const RS=(process.env.RS||'0.3,3,15').split(',').map(Number);
 await run(async()=>{ const g=window.__dm; g.raf=()=>{}; const U=await import('./js/util.js'); window.U=U;
  await g.build({mode:'duel',seed:7,mood:'day',size:1,density:1,timer:600,military:true,startR:0.1,growth:1,hero:'deepmaw',rivals:[{pal:'magmaw',diff:'normal'}],reach:'cosmos',startTier:0},()=>{});
  g.begin(); g.paused=false; for(let i=0;i<30;i++) g.step(1/30); });
 for(const R of RS){
  const o=await run((R)=>{ const g=window.__dm,P=g.player; P.mass=P.massTarget=U.rToMass(R); P.R=R;
    g.keys.KeyW=true; let mx=0; for(let i=0;i<240;i++){ if(i%40===0){ g.keys.Space=true; g.keys.KeyQ=true; g.keys.KeyF=true; g.keys.KeyE=true; g.keys.ShiftLeft=true;} else { g.keys.Space=g.keys.KeyQ=g.keys.KeyE=g.keys.ShiftLeft=false; } const a=performance.now(); g.step(1/30); mx=Math.max(mx,performance.now()-a); if(i%60===0){ g.fade=1; g.render(1/30);} }
    g.fade=1; g.render(1/30);
    return {R:+P.R.toFixed(2),hp:P.hp,downed:P.downed,y:+P.y.toFixed(2),tier:g.tier,ents:g.ents.count,calls:g.renderer.info.render.calls,tris:g.renderer.info.render.triangles,mx:Math.round(mx),wfx:!!g.waterfx,rhp:g.monsters&&g.monsters.map(m=>m.hp)}; },R);
  console.log('R',R,JSON.stringify(o)); await t.shot(TAG+'_R'+R);
 }
 // hurt path
 console.log('hurt',JSON.stringify(await run(()=>{ const g=window.__dm,P=g.player; const r=g.monsters.find(m=>m!==P); P.invuln=0; const h0=P.hp; P.hurt(r,0.2,'bite',1,0); for(let i=0;i<10;i++) g.step(1/30); const h1=P.hp; P.hp=0.01; P.invuln=0; P.hurt(r,0.5,'bite',1,0); for(let i=0;i<10;i++) g.step(1/30); g.fade=1; g.render(1/30); return {h0,h1,hp:P.hp,downed:P.downed}; })));
 await t.shot(TAG+'_down');
 console.log('errs', JSON.stringify(t.errs.slice(0,12))); }catch(e){console.log('FAIL',e.message.slice(0,1500)); console.log('errs', JSON.stringify(t.errs.slice(0,12)));} process.exit(0); })();
