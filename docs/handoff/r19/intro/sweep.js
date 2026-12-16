/* every start: per-render model check, frames 1/2/3/5/10 shots, then run to the end of the entrance and check where the hero stands */
const L=require('./lib.js'); const TAG=process.env.TAG||'pre', SHOTS=(process.env.SHOTS||'').split(',').filter(Boolean), ONLY=(process.env.ONLY||'').split(',').filter(Boolean);
const base={seed:7,mood:'sunset',size:1,density:1,timer:480,military:true,growth:1,hero:'deepmaw',rivals:[]};
const MODES={
  free:{...base,mode:'free',reach:'cosmos',startR:0.1,rivals:[{pal:'gormaul',diff:'normal',size:1},{pal:'skritch',diff:'normal',size:1}]},
  freebig:{...base,mode:'free',reach:'cosmos',startR:60,rivals:[{pal:'gormaul',diff:'normal',size:1},{pal:'ferrox',diff:'normal',size:0.5}]},
  solo:{...base,mode:'solo',reach:'cosmos',startR:1.1},
  duel:{...base,mode:'duel',reach:'cosmos',startR:1.1,rivals:[{pal:'gormaul',diff:'normal'}]},
  survival:{...base,mode:'survival',reach:'city',startR:1.2,timer:300,aiGrowth:2,aggr:0.55,look:'hoodie',noCatchup:true,rivals:[{pal:'deepmaw',diff:'normal',growth:1,speed:1,size:1},{pal:'gormaul',diff:'normal',growth:1,speed:1,size:1}]},
  tier2:{...base,mode:'free',reach:'cosmos',startR:1.1,startTier:2,rivals:[{pal:'gormaul',diff:'normal',size:1},{pal:'skritch',diff:'normal',size:1}]},
  tier4:{...base,mode:'duel',reach:'cosmos',startR:1.1,startTier:4,rivals:[{pal:'ferrox',diff:'normal'}]},
};
(async()=>{ const t=await L.open(process.env.Q||'low'); const pg=t.page; const res=[]; try{
  await pg.evaluate((d)=>{ localStorage.setItem('dm_story', JSON.stringify({done:d,seen:true})); }, L.ALL);
  const cases=[...L.ALL.map(c=>['ch_'+c,c]), ...Object.keys(MODES).map(k=>[k,null])].filter(c=>!ONLY.length||ONLY.includes(c[0]));
  for(const [name,ch] of cases){ const e0=t.errs.length; let out={name};
    try{
      const cfg = ch ? await pg.evaluate(async(c)=>{ const S=await import('./js/story.js'); const o=S.storyCfg(c); return JSON.parse(JSON.stringify(Object.assign({},o,{rivals:o.rivals}))); }, ch) : MODES[name];
      await L.mode(t, cfg);
      out.cfgEnt=cfg.entrance||null;
      const shots=[1,2,3,5,10,25,45,70]; let n=0; const want=SHOTS.includes(name)||SHOTS.includes('all');
      const SK=process.env.CINE==='skip'; out.ents=await pg.evaluate(()=>window.__dm.monsters.map(m=>m.palKey+':'+(m.ent?m.ent.type+(m.ent.fn?'':'-')+'/'+(+m.intro).toFixed(2):'none/'+(+m.intro).toFixed(2))));
      for(const s of shots){ const r=await pg.evaluate(({k,SK})=>{ let r; for(let i=0;i<k;i++){ if(SK){ const c=window.__dm.cine; if(c.active&&c.active.scene.skippable) c.skip(); } r=window.__fr(1); } return r; }, {k:s-n,SK}); n=s; if(s===1) out.f1=r; if(s===25){ out.f25=r; out.prot=await pg.evaluate(()=>{ const g=window.__dm,P=g.player; if(!(P.intro>0)||P.human) return 'n/a'; const hp=P.hp,ms=P.massTarget; const d=P.hurt(null,0.3*P.mass,'hit',1,0,0.5); P.stunFor(2); return (d===0&&P.hp===hp&&P.massTarget===ms&&P.stun===0&&!P.can('roar'))?'protected':'HURT d='+d; }); } if(want) await L.shot(pg, `${TAG}_${name}_f${s}`); }
      /* run to the end of the entrance (skip skippable cut-scenes after a moment) */
      let r, k=0, maxIntroT=0; for(;k<60;k++){ r=await pg.evaluate(()=>{ const g=window.__dm; const r=window.__fr(10); const c=g.cine; if(c.active && c.active.scene.skippable && c.active.t>1.2) c.skip(); r.allIn=g.monsters.every(m=>!(m.intro>0)); return r; }); if(!r.cine && r.intro===0 && r.allIn) break; }
      await pg.evaluate(()=>window.__fr(20)); if(want) await L.shot(pg, `${TAG}_${name}_end`);
      out.end=await pg.evaluate(async()=>{ const g=window.__dm, P=g.player; const MM=await import('./js/monsterModel.js'); const W=await import('./js/water_fx.js');
        const exp=(m)=> m.model.human?0:MM.growthM(Math.max(m.R, g.tier>0?17:0));
        const bad=[]; for(const e of window.__log) for(const m of e.mons){ if(m.p===undefined) continue; }
        /* model check over every rendered frame: m must match the size from the first render on */
        const mm=[]; for(const e of window.__log){ e.mons.forEach((m,i)=>{ const M=g.monsters[i]; if(!M||M.model.human) return; const want=MM.growthM(Math.max(m.R, m.tier>0?17:0)); if(Math.abs(m.m-want)>0.05 && m.vis) mm.push([e.n,m.p,m.m,+want.toFixed(2)]); }); }
        const inv=[]; for(const m of g.monsters){ if(m.human) continue; }
        let floor=null; try{ floor=W.wadeFloor(g.world, P.ground(P.x,P.z,P.y), P.R, P.x, P.z); }catch(e){ floor='ERR '+e.message; }
        return { t:+g.t.toFixed(1), frames:window.__log.length, tier:g.tier, intro:P.intro, y:+P.y.toFixed(3), floor:typeof floor==='number'?+floor.toFixed(3):floor, air:!!P.air, x:+P.x.toFixed(1), z:+P.z.toFixed(1), sp:P.startPos, ent:P.ent?P.ent.type+(P.ent.done?':done':':open'):null, offSpot:P.ent&&P.ent.x1!==undefined?+Math.hypot(P.x-P.ent.x1,P.z-P.ent.z1).toFixed(2):null, yawOff:P.ent&&P.ent.yaw1!==undefined?+(P.yaw-P.ent.yaw1).toFixed(3):null, rot:P.model.group.rotation.toArray().slice(0,4).map(v=>typeof v==='number'?+v.toFixed(2):v), inv:+P.invuln.toFixed(2), mons:g.monsters.map(m=>({p:m.palKey,intro:m.intro,alive:m.alive,y:+m.y.toFixed(2),R:+m.R.toFixed(2),m:+m.model.m.toFixed(2),ent:m.ent?m.ent.type:null})), mismatch:mm.length, mmFirst:mm.slice(0,3), mmLast:mm.slice(-1), bb:window.__bb() }; });
      out.loops=k;
    }catch(e){ out.exc=String(e&&e.stack||e).slice(0,500); }
    out.errs=t.errs.slice(e0).map(s=>s.slice(0,200)); res.push(out); console.log(JSON.stringify(out));
  }
 }catch(e){ console.log('EXC',String(e&&e.stack||e).slice(0,800)); }finally{ console.log('errs',JSON.stringify(t.errs.slice(0,8)).slice(0,1500)); await t.stop(); console.log('done'); } })();
