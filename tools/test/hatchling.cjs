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

const juvenile=process.argv.includes('--juvenile');
const model=header(path.join(dir,juvenile?'Juvenile.glb':'Hatchling.glb'));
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
    assert.deepEqual(stats.clips,['Idle','Walk','Run','Bite','Swim','Roar','AtomicBreath']);
    assert(stats.meshes>0 && stats.meshes<=(juvenile?56000:52092));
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
    const frame=async ([name,...params])=>Buffer.from(await page.evaluate(
      p=>inspectModel.frame(...p),[stats.clips.indexOf(name),...params]),'base64');
    assert.equal(await page.locator('#views button').count(),8);
    for(const [id,t] of [['Idle',0],['Swim',.67],['AtomicBreath',2.7]]){
      const png=await frame([id,t,-1.33,.19,1,4]);
      fs.writeFileSync(path.join(output,'Tail-'+id+'.png'),png);
    }
    let n=0;
    const movie=process.argv.includes('--movie');
    const frames=path.join(output,'frames');
    if(movie)fs.mkdirSync(frames,{recursive:true});
    // Keep the still and the cut with their action when adding clips.
    for(const [clip,count,period,mark,yaw,tilt,scale,focus,orbit] of [
      ['Idle',60,90,15,-.93,.12,1.03,0,-.27],
      ['Walk',60,30,7,-1.34,.16,1,0,-.33],
      ['Run',72,36,15,-1.55,.09,1.02,0,.54],
      ['Bite',30,30,11,-.85,.12,1.98,1,-.19],
      ['Swim',90,45,19,-1.02,.59,.98,0,-.8],
      ['Roar',75,75,33,-.84,.14,1.13,0,-.21],
      ['AtomicBreath',183,183,96,-1.39,.16,1.04,0,.34]
    ]){
      for(let i=0;i<count;i++){
        if(!movie&&i!==mark)continue;
        const png=await frame([clip,(i%period)/30,yaw+orbit*i/count,tilt,scale,focus]);
        if(i===mark)fs.writeFileSync(path.join(output,clip+'.png'),png);
        if(movie)fs.writeFileSync(path.join(frames,String(n).padStart(4,'0')+'.png'),png);
        n++;
      }
    }
    assert.equal(n,movie?570:7);
    if(movie){
      // Slow the front approach and the opposite profile to show the staggered catches.
      for(const [clip,period,count,views] of [
        ['Walk',30,60,[[-1.44,.13,1.02,0],[-Math.PI/2,.045,2.06,5],
               [-2.75,.15,1.78,5],[1.09,.18,1.03,0]]],
        ['Run',36,72,[[-Math.PI/2,.06,1.025,0],[0,.035,.84,7,.5,1.09],
               [-.84,.16,1.04,0],[Math.PI/2,.05,1.025,0,.5],
               [-1.78,.1,1.74,5,.5],[2.35,.17,.99,0]]],
        ['Swim',45,90,[[-Math.PI/2,1.565,1,6],[-1.04,.52,1.01,0],
               [-2.84,.39,1.05,3],[Math.PI/2,.13,1.02,0]]]
      ]){
        const label=clip.toLowerCase();
        const folder=path.join(output,label+'-frames');
        fs.mkdirSync(folder,{recursive:true});
        let step=0;
        for(const [yaw,tilt,scale,focus,speed=1,endScale=scale] of views){
          for(let i=0;i<count;i++){
            const zoom=scale+(endScale-scale)*i/(count-1);
            const png=await frame([clip,(i*speed%period)/30,yaw,tilt,zoom,focus]);
            fs.writeFileSync(path.join(folder,String(step++).padStart(4,'0')+'.png'),png);
          }
        }
        assert.equal(step,count*views.length);
        console.log('PASS',label,'review,',step,'frames');
      }
      const tail=path.join(output,'tail-frames');
      fs.mkdirSync(tail,{recursive:true});
      let k=0;
      // Orbit across the scale edges, follow one swimming stroke and the curl.
      for(const [id,count] of [['Idle',90],['Swim',45],['AtomicBreath',183]]){
        for(let i=0;i<count;i++){
          const t=i/(count-1);
          const yaw=id==='Idle'?-1.54+.7*Math.cos(Math.PI*t):-1.33;
          const pitch=id==='Idle'?.16+.43*Math.sin(Math.PI*t):.21;
          const png=await frame([id,i/30,yaw,pitch,id==='Idle'?.84:1,4]);
          fs.writeFileSync(path.join(tail,String(k++).padStart(4,'0')+'.png'),png);
        }
      }
      assert.equal(k,318);
      console.log('PASS tail close-up,',k,'frames');
    }
    assert.deepEqual(issues,[]);
    console.log('PASS two layouts, eight views, seven clips, offline,',n,'frames, errors',issues);
  } finally { await browser.close() }
}
launch().catch(e=>{console.error(e);process.exitCode=1});
