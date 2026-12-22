// Inspect the same file the artist opens. Optionally record its deterministic 30 Hz review.
const { chromium } = require("playwright");
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const { pathToFileURL } = require("node:url");

const dir = path.resolve(process.argv[2]);
const url = pathToFileURL(path.join(dir, "index.html")).href;
const output = path.join(dir, "..", "checks");
fs.mkdirSync(output, {recursive:true});

function header(filename) {
  const bytes=fs.readFileSync(filename);
  assert.equal(bytes.toString('ascii',0,4),'glTF');
  assert.equal(bytes.readUInt32LE(8),bytes.length);
  return JSON.parse(bytes.toString('utf8',20,20+bytes.readUInt32LE(12)));
}

function hierarchy({nodes,skins}) {
  assert.equal(skins.length,1);
  const joints=skins[0].joints;
  return Object.fromEntries(joints.map(i=>{
    const parent=joints.find(k=>nodes[k].children?.includes(i));
    return [nodes[i].name,nodes[parent]?.name];
  }));
}

const model=header(path.join(dir,'Hatchling.glb'));
assert.deepEqual(hierarchy(model),hierarchy(header('kaiju/abyssal/abyssal.glb')));
assert.equal(model.images.length,3);
assert(model.images.every(image=>image.bufferView!==undefined));
assert.equal(model.meshes.length,1);
for(const {attributes} of model.meshes[0].primitives){
  for(const key of ['POSITION','NORMAL','COLOR_0','JOINTS_0','WEIGHTS_0']){
    assert.equal(model.accessors[attributes[key]].count,model.accessors[attributes.POSITION].count);
  }
  assert(!('JOINTS_1' in attributes));
}

async function launch() {
  const browser = await chromium.launch({channel:'chrome',args:['--use-angle=metal']});
  try {
    const issues = [];
    const page = await browser.newPage();
    page.on("pageerror", e=>{console.error(e.message.slice(0,200));issues.push(e.message.slice(0,200))});
    page.on("console", m=>{if(m.type()==='error')issues.push(m.text().slice(0,200))});
    page.on("request", r=>{if(/^https?:/.test(r.url()))issues.push(r.url())});
    await page.goto(url);
    await page.waitForFunction(()=>window.inspectModel);
    const stats=await page.evaluate(()=>JSON.parse(JSON.stringify(inspectModel)));
    assert.equal(new Set(stats.joints).size,30);
    assert.deepEqual(stats.clips,['Idle','Walk','Bite','Swim','Roar','AtomicBreath']);
    assert(stats.meshes>0 && stats.meshes<=52092);
    console.log(stats.meshes,'triangles',stats.joints.length,'joints',stats.clips);
    for(const [width,height] of [[1440,900],[390,844]]){
      await page.setViewportSize({width,height});
      for(const selector of ['#moves button','#views button']){
        for(const button of await page.locator(selector).all()){
          await button.click();
          assert.equal(await button.getAttribute('aria-pressed'),'true');
        }
      }
      await page.locator('#views button').first().click();
      await page.locator('#moves button').first().click();
      await page.locator('#play').click();
      await page.locator('select').selectOption('.25');
      assert.equal(await page.locator('#play').textContent(),'Play');
      assert(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));
      await page.screenshot({path:path.join(output,width+'.png')});
    }
    await page.setViewportSize({width:1280,height:720});
    await page.goto(url+'?film');
    await page.waitForFunction(()=>window.inspectModel);
    const frame=async params=>Buffer.from(await page.evaluate(p=>inspectModel.frame(...p),params),'base64');
    assert.equal(await page.locator('#views button').count(),7);
    for(const [id,t] of [[0,0],[3,.67],[5,2.7]]){
      const png=await frame([id,t,-1.33,.19,1,4]);
      fs.writeFileSync(path.join(output,'Tail-'+stats.clips[id]+'.png'),png);
    }
    let n=0;
    const movie=process.argv.includes('--movie');
    const frames=path.join(output,'frames');
    if(movie)fs.mkdirSync(frames,{recursive:true});
    // Each cut changes the view or the action. Two complete strides and two swim cycles.
    for(const [clip,count,yaw,tilt,scale,focus,orbit] of [
      [0,60,-.93,.12,1.03,0,-.27],
      [1,60,-1.34,.16,1,0,-.33],
      [2,30,-.85,.12,1.98,1,-.19],
      [3,90,-1.02,.59,.98,0,-.8],
      [4,75,-.84,.14,1.13,0,-.21],
      [5,183,-1.39,.16,1.04,0,.34]
    ]){
      for(let i=0;i<count;i++){
        const mark=[15,7,11,19,33,96][clip];
        if(!movie&&i!==mark)continue;
        const duration=[3,1,1,1.5,2.5,6.1][clip];
        const png=await frame([clip,(i/30)%duration,yaw+orbit*i/count,tilt,scale,focus]);
        if(i===mark)fs.writeFileSync(path.join(output,stats.clips[clip]+'.png'),png);
        if(movie)fs.writeFileSync(path.join(frames,String(n).padStart(4,'0')+'.png'),png);
        n++;
      }
    }
    assert.equal(n,movie?498:6);
    if(movie){
      // Hold the camera still for two complete cycles per angle.
      for(const [clip,period,views] of [
        [1,30,[[-1.44,.13,1.02,0],[-Math.PI/2,.045,2.06,5],
               [-2.75,.15,1.78,5],[1.09,.18,1.03,0]]],
        [3,45,[[-Math.PI/2,1.565,1,6],[-1.04,.52,1.01,0],
               [-2.84,.39,1.05,3],[Math.PI/2,.13,1.02,0]]]
      ]){
        const label=stats.clips[clip].toLowerCase();
        const folder=path.join(output,label+'-frames');
        fs.mkdirSync(folder,{recursive:true});
        let step=0;
        for(const view of views){
          for(let i=0;i<2*period;i++){
            const png=await frame([clip,(i%period)/30,...view]);
            fs.writeFileSync(path.join(folder,String(step++).padStart(4,'0')+'.png'),png);
          }
        }
        assert.equal(step,clip===1?240:360);
        console.log('PASS',label,'review,',step,'frames');
      }
      const tail=path.join(output,'tail-frames');
      fs.mkdirSync(tail,{recursive:true});
      let k=0;
      // Orbit across the scale edges, follow one swimming stroke and the curl.
      for(const [id,count] of [[0,90],[3,45],[5,183]]){
        for(let i=0;i<count;i++){
          const t=i/(count-1);
          const yaw=id===0?-1.54+.7*Math.cos(Math.PI*t):-1.33;
          const pitch=id===0?.16+.43*Math.sin(Math.PI*t):.21;
          const png=await frame([id,i/30,yaw,pitch,id===0?.84:1,4]);
          fs.writeFileSync(path.join(tail,String(k++).padStart(4,'0')+'.png'),png);
        }
      }
      assert.equal(k,318);
      console.log('PASS tail close-up,',k,'frames');
    }
    assert.deepEqual(issues,[]);
    console.log('PASS two layouts, seven views, six clips, offline,',n,'frames, errors',issues);
  } finally { await browser.close() }
}
launch().catch(e=>{console.error(e);process.exitCode=1});
