/* a chapter start played without skipping anything: screenshots through the card, the rivals' cut-scene (late chapters) or the prologue (chapter 1) */
const L=require('./lib.js'); const CH=process.env.CH||'titans', TAG=process.env.TAG||'c', EVERY=+(process.env.EVERY||30), MAXF=+(process.env.MAXF||700), FROM=process.env.FROM||'';
(async()=>{ const t=await L.open(process.env.Q||'low'); const pg=t.page; try{
  await pg.evaluate((d)=>{ localStorage.setItem('dm_story', JSON.stringify({done:d,seen:true})); }, L.ALL);
  const cfg=await pg.evaluate(async(c)=>{ const S=await import('./js/story.js'); const o=S.storyCfg(c); return JSON.parse(JSON.stringify(Object.assign({},o,{rivals:o.rivals}))); }, CH);
  await L.mode(t, cfg);
  let n=0, last='', seenFrom=!FROM, shots=0;
  while(n<MAXF){ const r=await pg.evaluate((k)=>{ const r=window.__fr(k); const g=window.__dm, c=g.cine.active; r.shot=c?c.i:null; r.mons=g.monsters.map(m=>m.palKey[0]+':'+(+m.intro).toFixed(1)+'/'+(m.ent?m.ent.type:'-')+'/y'+m.y.toFixed(1)+(m.model.group.visible?'':'/hidden')); return r; }, EVERY); n+=EVERY;
    if(!seenFrom && (r.cine===FROM || (FROM.includes(':') && r.cine+':'+r.shot===FROM))) seenFrom=true;
    console.log('f'+n, JSON.stringify(r));
    if(seenFrom && shots<24){ shots++; await L.shot(pg, `${TAG}_${CH}_f${String(n).padStart(4,'0')}`, true); }
    if(!r.cine && r.intro===0 && n>60 && seenFrom){ if(last==='done') break; last='done'; } }
  const end=await pg.evaluate(async()=>{ const g=window.__dm; const MM=await import('./js/monsterModel.js'); const mm=[]; for(const e of window.__log){ e.mons.forEach((m,i)=>{ const M=g.monsters[i]; if(!M||M.model.human) return; const want=MM.growthM(Math.max(m.R, m.tier>0?17:0)); if(Math.abs(m.m-want)>0.05 && m.vis) mm.push([e.n,m.p,m.m,+want.toFixed(2)]); }); } return {mismatch:mm.length, first:mm.slice(0,3), bb:window.__bb(), log:g.cine.log.slice(-8)}; });
  console.log('end', JSON.stringify(end));
 }catch(e){ console.log('EXC',String(e&&e.stack||e).slice(0,800)); }finally{ console.log('errs',JSON.stringify(t.errs.slice(0,8)).slice(0,1500)); await t.stop(); console.log('done'); } })();
