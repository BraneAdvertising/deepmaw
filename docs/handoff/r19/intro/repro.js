const L=require('./lib.js'); const CH=process.env.CH||'titans', TAG=process.env.TAG||'pre';
(async()=>{ const t=await L.open(process.env.Q||'low'); const pg=t.page; try{
  await L.chapter(t, CH);
  console.log('log before first frame', JSON.stringify(await pg.evaluate(()=>window.__log.length)));
  const shots=[1,2,3,5,10,20,40,70,100]; let n=0;
  for(const s of shots){ const r=await pg.evaluate((k)=>window.__fr(k), s-n); n=s; console.log('f'+s, JSON.stringify(r)); await L.shot(pg, `${TAG}_${CH}_f${s}`); }
  const log=await pg.evaluate(()=>window.__log.slice(0,12)); for(const e of log) console.log(JSON.stringify(e));
  console.log('bb', JSON.stringify(await pg.evaluate(()=>window.__bb())));
 }catch(e){ console.log('EXC',String(e&&e.stack||e).slice(0,800)); }finally{ console.log('errs',JSON.stringify(t.errs.slice(0,8)).slice(0,1500)); await t.stop(); console.log('done'); } })();
