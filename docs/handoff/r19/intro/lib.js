process.env.NODE_PATH='/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('/tmp/claude-0/s/187562438895/scratchpad/w4_scale/tools/h.js');
exports.OUT='/tmp/claude-0/s/187562438895/scratchpad/r19/intro/';
const ALL=['spawn','beach','wanted','mercy','cordon','fort','deep','fission','titans','isles','world','solar','horizon'];
exports.ALL=ALL;
/* installs the per-render log + manual frame driver; call before the game starts */
const HOOK=()=>{ const g=window.__dm; g.raf=()=>{}; window.__log=[]; window.__X={TS:performance.now()};
  if(!document.getElementById('t-css')){ const st=document.createElement('style'); st.id='t-css'; st.textContent='body.nohud #hud,body.nohud #feel,body.nohud #tut,body.nohud #story-obj,body.nohud #story-marks,body.nohud #chip-land,body.nohud #chip-snd,body.nohud #touch,body.nohud #cine,body.nohud #menu,body.nohud #loading,body.nohud #end,body.nohud > div[style*="rgba(120, 0, 0"],body.nohud > div[style*="rgba(120,0,0"]{display:none!important}'; document.head.appendChild(st); }
  if(g.__hooked) return; g.__hooked=true;
  const cr=g.composer.render.bind(g.composer); g.composer.render=(dt)=>{ window.__log.push({n:window.__log.length, st:g.state, t:+g.t.toFixed(3), cine:g.cine&&g.cine.active?g.cine.active.scene.id:null, mons:g.monsters.map(m=>({p:m.palKey,R:+m.R.toFixed(2),m:+m.model.m.toFixed(3),form:m.model.form,tier:g.tier,ent:m.ent?m.ent.type:null,intro:+(+m.intro).toFixed(2),y:+m.y.toFixed(2),gy:+m.model.group.position.y.toFixed(2),vis:m.model.group.visible,x:+m.x.toFixed(1),z:+m.z.toFixed(1)}))}); return cr(dt); };
  window.__fr=(n)=>{ for(let k=0;k<n;k++){ window.__X.TS+=33; g.frame(window.__X.TS); } const c=g.cine, P=g.player; return { t:+g.t.toFixed(2), n:window.__log.length, cine:c.active?c.active.scene.id:null, st:g.state, R:+P.R.toFixed(2), x:+P.x.toFixed(1), y:+P.y.toFixed(2), z:+P.z.toFixed(1), intro:+(+P.intro).toFixed(2), ent:P.ent?P.ent.type:null, inv:+P.invuln.toFixed(2), m:+P.model.m.toFixed(2), tier:g.tier }; };
  window.__bb=()=>JSON.parse(window.__dmDiag()).current.errors.map(e=>e.where+':'+e.msg+':'+e.n+' '+String(e.stack).slice(0,300)); };
exports.HOOK=HOOK;
exports.open = async (q='low', vp={width:640,height:360}) => { const t=await H.start({device:'desktop',viewport:vp}); await t.load('?seed=7&q='+q); return t; };
/* story chapter through the real menu path; frames are driven by hand from the very first one */
exports.chapter = async (t, ch, done) => { const pg=t.page;
  await pg.evaluate((d)=>{ localStorage.setItem('dm_story', JSON.stringify({done:d,seen:true})); }, done||ALL);
  await pg.waitForFunction(()=>document.querySelector('.mode[data-m="story"]'),null,{timeout:120000});
  await pg.evaluate(()=>{ document.getElementById('menu').classList.remove('hidden'); document.querySelector('.mode[data-m="story"]').click(); });
  await pg.waitForTimeout(300); await pg.evaluate((c)=>document.querySelector('.chap[data-ch="'+c+'"]').click(), ch); await pg.waitForTimeout(200);
  await pg.evaluate(HOOK); await pg.waitForTimeout(200);
  await pg.evaluate(()=>document.getElementById('m-start').click());
  await pg.waitForFunction(()=>window.__dm && window.__dm.state==='play' && window.__dm.story, null, {timeout:400000});
  await pg.evaluate(()=>{ const g=window.__dm; window.__X.TS=performance.now(); g.lastTs=window.__X.TS; g.lastRaf=window.__X.TS; if(g.hzProbe) g.hzProbe.done=true; const l=document.getElementById('loading'); l.style.display='none'; });
};
/* any mode via g.build(cfg) + begin, like main.js startGame */
exports.mode = async (t, cfg) => { const pg=t.page; await pg.evaluate(HOOK); await pg.waitForTimeout(200);
  await pg.evaluate(async(cfg)=>{ const g=window.__dm; document.getElementById('menu').classList.add('hidden'); await g.build(cfg,()=>{}); g.begin(); g.paused=false; document.body.classList.add('playing'); window.__X.TS=performance.now(); g.lastTs=window.__X.TS; g.lastRaf=window.__X.TS; if(g.hzProbe) g.hzProbe.done=true; const l=document.getElementById('loading'); l.style.display='none'; }, cfg); };
exports.shot = async (pg,name,hud)=>{ if(!hud) await pg.evaluate(()=>{ document.body.classList.add('nohud'); for(const d of document.querySelectorAll('body > div')) if(/no frames for/.test(d.textContent)&&d.textContent.length<60) d.style.display='none'; }); await pg.screenshot({path:exports.OUT+name+'.png',timeout:300000}); if(!hud) await pg.evaluate(()=>document.body.classList.remove('nohud')); };
