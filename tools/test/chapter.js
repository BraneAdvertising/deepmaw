const C=require('./common.js'); const OUT=require('path').join(__dirname,'out')+'/'; const CH=process.env.CH, END=process.env.END==='1';
(async()=>{ const t=await C.startChapter(CH,['spawn','beach','wanted','mercy','cordon','fort','deep','fission','titans','isles','world','solar']); const pg=t.page; const fr=(n)=>pg.evaluate((n)=>window.__fr(n),n); try{
 let r; for(let i=0;i<60;i++){ r=await fr(10); if(!r.cine && i>3 && await pg.evaluate(()=>!(window.__dm.player.intro>0))) break; if(r.cine && i>2) await pg.evaluate(()=>{ const c=window.__dm.cine; if(c.active && c.active.scene.skippable) c.skip(); }); }
 await fr(45);
 const info=()=>pg.evaluate(()=>{ const g=window.__dm,P=g.player,m=g.story.marks; const pins=[...document.querySelectorAll('#story-marks .smk')].filter(d=>d.style.display!=='none').map(d=>[d.className.replace('smk','').trim(), d.style.transform.replace('translate','') , d.lastChild.textContent]); return { panel:document.getElementById('story-obj').innerText.replace(/\n/g,' | ').slice(0,330), list:m.list.map(x=>[x.col,Math.round(x.d),x.label||'',x.dim?'dim':'' ]), pins, yaw:+P.yaw.toFixed(2), cam:+g.camYaw.toFixed(2), R:+P.R.toFixed(2) }; });
 console.log(CH, 'INFO', JSON.stringify(await info())); await pg.screenshot({path:OUT+'m_'+CH+'.png'});
 if(END){ await pg.evaluate(()=>{ const g=window.__dm; g.story.goalState=()=>({ok:true,txt:''}); }); let last=0;
  for(let i=0;i<60;i++){ r=await fr(8); if(r.cine==='story-done' && (i-last)>=6){ last=i; await pg.screenshot({path:OUT+'x_'+CH+'_'+i+'.png'}); console.log('X', JSON.stringify(r), await pg.evaluate(()=>{ const P=window.__dm.player; return [+P.y.toFixed(1), +Math.hypot(P.vx,P.vz).toFixed(1)]; })); } if(!r.cine && r.st==='end') break; }
  console.log('END', JSON.stringify(r)); }
 }finally{ console.log(CH,'errs',JSON.stringify(t.errs.slice(0,8))); await t.stop(); } })();
