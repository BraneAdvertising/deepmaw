// start a story chapter on a device, skip the card by a tap, shoot the HUD + goals panel, finish the chapter, shoot the end screen
const H=require('./h2.js'); const DEV=process.argv[2]||'iPhone 13', TAG=process.argv[3]||'ip', CH=process.env.CH||'beach', TOUCH=process.env.TOUCH||'1';
(async()=>{ const t=await H.start(DEV==='desk'?{viewport:{width:1280,height:720}}:DEV); const pg=t.page; const T0=Date.now(); try{ await t.load('?q=low&beta=1&touch='+TOUCH);
 await pg.evaluate(()=>{ localStorage.setItem('dm_story', JSON.stringify({done:['spawn','beach'],seen:true})); localStorage.setItem('dm_tut_touch','1'); });
 if(process.env.PAD) await t.fakePad();
 await pg.evaluate((CH)=>{ document.getElementById('menu').classList.remove('hidden'); document.querySelector('.mode[data-m="story"]').click(); document.querySelector('.chap[data-ch="'+CH+'"]').click(); document.getElementById('m-start').click(); },CH);
 await pg.waitForFunction(()=>window.__dm && window.__dm.state==='play' && window.__dm.story, null, {timeout:240000});
 await pg.evaluate(()=>{ const g=window.__dm; g.raf=()=>{}; }); await pg.waitForTimeout(200);
 await pg.evaluate(()=>{ const g=window.__dm; window.__X={TS:performance.now()}; g.lastTs=window.__X.TS; g.lastRaf=window.__X.TS; if(g.hzProbe) g.hzProbe.done=true;
   window.__fr=(n)=>{ for(let k=0;k<n;k++){ window.__X.TS+=33; g.frame(window.__X.TS); } const c=g.cine; return { t:+g.t.toFixed(1), cine:c.active?c.active.scene.id+'@'+c.active.real.toFixed(1):null, st:g.state, R:+g.player.R.toFixed(2) }; }; });
 if(process.env.PAD){ await pg.evaluate(()=>{ window.__pad.axes[0]=0.9; }); } let r=await pg.evaluate(()=>window.__fr(2)); if(process.env.PAD){ await pg.evaluate(()=>{ window.__pad.axes[0]=0; }); } console.log('START', JSON.stringify(r), 'ms', Date.now()-T0);
 for(let i=0;i<10 && r.cine;i++){ r=await pg.evaluate(()=>window.__fr(4)); }
 console.log('CARD', JSON.stringify(r), await pg.evaluate(()=>JSON.stringify(window.__dm.cine.log.slice(-4)))); if(r.cine){ console.log('SKIPLABEL', await pg.evaluate(()=>document.querySelector('#cine .ck').textContent+' on='+document.querySelector('#cine .ck').classList.contains('on'))); await t.shot(TAG+'_card');
   if(process.env.PAD){ await pg.evaluate(()=>{ window.__pad.buttons[0]={pressed:true,value:1}; }); r=await pg.evaluate(()=>window.__fr(2)); await pg.evaluate(()=>{ window.__pad.buttons[0]={pressed:false,value:0}; }); }
   else { const vp=pg.viewportSize(); await pg.touchscreen.tap(vp.width/2, vp.height/2); }
   r=await pg.evaluate(()=>window.__fr(2)); console.log('AFTER SKIP', JSON.stringify(r), await pg.evaluate(()=>JSON.stringify(window.__dm.cine.log.slice(-3)))); }
 for(let i=0;i<6;i++) r=await pg.evaluate(()=>window.__fr(5));
 const rects=await pg.evaluate(()=>{ const out={}; const add=(k,el)=>{ if(!el) return; const cs=getComputedStyle(el); if(cs.display==='none'||cs.visibility==='hidden'||+cs.opacity===0) return; const b=el.getBoundingClientRect(); if(b.width<2||b.height<2) return; out[k]=[Math.round(b.left),Math.round(b.top),Math.round(b.right),Math.round(b.bottom)]; };
   add('story-obj',document.getElementById('story-obj'));
   for(const el of document.querySelectorAll('#hud > *, #touch *')){ const id=el.id||((el.className||'')+'').split(' ')[0]; if(!id) continue; add((el.closest('#touch')?'T:':'H:')+id,el); }
   return {vw:innerWidth,vh:innerHeight,touch:document.body.classList.contains('touch'),r:out}; });
 const so=rects.r['story-obj']; const ov=[]; if(so) for(const [k,b] of Object.entries(rects.r)){ if(k==='story-obj') continue; if(b[0]<so[2]&&b[2]>so[0]&&b[1]<so[3]&&b[3]>so[1]) ov.push(k+JSON.stringify(b)); }
 console.log('VIEW', rects.vw, rects.vh, 'touch', rects.touch, 'story-obj', JSON.stringify(so)); console.log('OVERLAPS', ov.join(' '));
 console.log('ALL', JSON.stringify(rects.r));
 await t.shot(TAG+'_play');
 if(process.env.MIN){ for(let i=0;i<60;i++){ r=await pg.evaluate(()=>window.__fr(5)); if(await pg.evaluate(()=>document.getElementById('story-obj').classList.contains('min'))) break; } const b=await pg.evaluate(()=>{ const e=document.getElementById('story-obj'); const b=e.getBoundingClientRect(); return e.className+' '+[b.left,b.top,b.right,b.bottom].map(Math.round); }); console.log('MIN', JSON.stringify(r), b); await t.shot(TAG+'_min'); }
 if(!process.env.NOEND){ await pg.evaluate(()=>window.__dm.story.complete()); for(let i=0;i<300;i++){ r=await pg.evaluate(()=>window.__fr(5)); if(r.cine && i===3) await t.shot(TAG+'_outro'); if(r.st==='end' && !r.cine) break; }
   console.log('END', JSON.stringify(r), await pg.evaluate(()=>{ const n=document.getElementById('e-next'); const b=n.getBoundingClientRect(); return JSON.stringify({hidden:n.classList.contains('hidden'),r:[b.left,b.top,b.width,b.height].map(Math.round), cfg:!!window.__dm.nextCfg}); }));
   console.log((r.st==='end'&&await pg.evaluate(()=>!document.getElementById('e-next').classList.contains('hidden'))?'PASS':'FAIL')+' the chapter ends on its end screen, with a way to the next one');   /* it stopped after 6 s of the last scene before, never saw the end, and passed */
   await t.shot(TAG+'_end');
   if(process.env.TAPNEXT){ const b=await pg.evaluate(()=>{ const r=document.getElementById('e-next').getBoundingClientRect(); return [r.left+r.width/2, r.top+r.height/2]; }); await pg.touchscreen.tap(b[0],b[1]); await pg.waitForFunction(()=>window.__dm.state==='play'&&window.__dm.story&&window.__dm.cfg.story!=='beach',null,{timeout:120000}).catch(()=>{}); console.log('TAP NEXT state', await pg.evaluate(()=>window.__dm.state+' '+window.__dm.cfg.story+' endHidden='+document.getElementById('end').classList.contains('hidden'))); }
   if(process.env.PAD){ const B=async(i)=>{ await pg.evaluate(i=>{ window.__pad.buttons[i]={pressed:true,value:1}; },i); try{ await pg.evaluate(()=>window.__fr(2)); }catch(e){ console.log('(started: '+e.message.slice(0,50)+')'); } await pg.evaluate(i=>{ window.__pad.buttons[i]={pressed:false,value:0}; },i); try{ await pg.evaluate(()=>window.__fr(2)); }catch(e){ console.log('(frame after press: '+e.message.slice(0,60)+')'); } };
     await B(13); console.log('PAD focus after DOWN:', await pg.evaluate(()=>document.activeElement.id)); await B(0); console.log('PAD after A:', await pg.evaluate(()=>document.activeElement.id)); await pg.waitForFunction(()=>window.__dm.state==='play'&&window.__dm.story&&window.__dm.cfg.story!=='beach',null,{timeout:120000}).catch(()=>{}); console.log('NEXT state', await pg.evaluate(()=>window.__dm.state+' '+(window.__dm.cfg&&window.__dm.cfg.story)+' endHidden='+document.getElementById('end').classList.contains('hidden')+' cine='+JSON.stringify(window.__dm.cine.log.slice(-4)))); }
 }
 console.log('ERRS', JSON.stringify(t.errs), 'ms', Date.now()-T0);
 }catch(e){ console.log('FAIL', e.message, JSON.stringify(t.errs)); } await t.stop(); })();
