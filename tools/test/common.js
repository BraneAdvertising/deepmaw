process.env.NODE_PATH=process.env.NODE_PATH||'/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const H = require('./h.js');
exports.OUT=require('path').join(__dirname,'out')+'/';
exports.startChapter = async (ch, done, q='low') => {
  const t=await H.start({device:'desktop'}); const pg=t.page; await t.load('?q='+q);
  await pg.evaluate((d)=>{ localStorage.setItem('dm_story', JSON.stringify({done:d,seen:true})); }, done);
  await pg.waitForFunction(()=>document.querySelector('.mode[data-m="story"]'),null,{timeout:120000});
  await pg.evaluate(()=>{ document.getElementById('menu').classList.remove('hidden'); document.querySelector('.mode[data-m="story"]').click(); });
  await pg.waitForTimeout(300); await pg.evaluate((c)=>document.querySelector('.chap[data-ch="'+c+'"]').click(), ch); await pg.waitForTimeout(200);
  await pg.evaluate(()=>document.getElementById('m-start').click());
  await pg.waitForFunction(()=>window.__dm && window.__dm.state==='play' && window.__dm.story, null, {timeout:240000});
  await t.manual();
  await pg.evaluate(()=>{ const g=window.__dm; window.__X={TS:performance.now()}; g.lastTs=window.__X.TS; g.lastRaf=window.__X.TS; if(g.hzProbe) g.hzProbe.done=true;
    window.__fr=(n)=>{ for(let k=0;k<n;k++){ window.__X.TS+=33; g.frame(window.__X.TS); } const c=g.cine; return { t:+g.t.toFixed(1), cine:c.active?c.active.scene.id:null, st:g.state, R:+g.player.R.toFixed(2), x:Math.round(g.player.x), z:Math.round(g.player.z), hp:g.player.hp!==undefined?+(+g.player.hp).toFixed(2):null, ex: window.__ex ? window.__ex(g) : null }; }; });
  return t;
};
/* static camera view via a cine shot: from [x,y,z] looking at [x,y,z] */
exports.view = async (pg, from, look, name, frames=6, fov=50) => {
  await pg.evaluate(({from,look,fov})=>{ const g=window.__dm; if(g.cine.active) g.cine.abort(); g.cine.play({id:'test-view', letterbox:false, skippable:false, hideHud:true, shots:[{dur:60, occlude:false, cam:{at:from, world:true, R:1, look, fov}}]}, {actors:{hero:g.player}}); }, {from,look,fov});
  for(let i=0;i<frames;i++) await pg.evaluate(()=>window.__fr(1));
  await pg.screenshot({path:exports.OUT+name+'.png'});
  await pg.evaluate(()=>{ const g=window.__dm; if(g.cine.active) g.cine.abort(); });
};
