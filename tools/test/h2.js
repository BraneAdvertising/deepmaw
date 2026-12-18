// small launcher: like w4_scale/tools/h.js but with any Playwright device (no deviceScaleFactor override)
process.env.NODE_PATH=process.env.NODE_PATH||'/opt/node22/lib/node_modules'; require('module').Module._initPaths();
const http=require('http'),fs=require('fs'),path=require('path'); const { chromium, devices } = require('playwright');
const ROOT=process.env.H_ROOT||path.join(__dirname,'..','..'), PORT=+(process.env.H_PORT||8881); exports.OUT=__dirname+'/out/'; fs.mkdirSync(exports.OUT,{recursive:true});
const mime={'.js':'text/javascript','.html':'text/html','.css':'text/css','.json':'application/json','.png':'image/png','.woff2':'font/woff2','.mp3':'audio/mpeg','.ogg':'audio/ogg'};
exports.start=async(dev)=>{ const srv=http.createServer((q,res)=>{let u=decodeURIComponent(q.url.split('?')[0]); if(u==='/')u='/index.html'; const f=path.join(ROOT,u); if(f.startsWith(ROOT)&&fs.existsSync(f)&&fs.statSync(f).isFile()){res.writeHead(200,{'content-type':mime[path.extname(f)]||'application/octet-stream','cache-control':'no-store'}); return fs.createReadStream(f).pipe(res);} res.writeHead(404); res.end('nf');});
 await new Promise(r=>srv.listen(PORT,r)); const b=await chromium.launch({args:process.env.H_METAL==='1'?['--enable-gpu','--use-angle=metal']:['--use-angle=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist','--enable-webgl']});
 const ctx=await b.newContext(dev? (typeof dev==='string'? {...devices[dev]} : dev) : {viewport:{width:1280,height:720}}); const page=await ctx.newPage(); const errs=[];
 page.on('console',m=>{ if(m.type()==='error'&&!/ReadPixels|KHR_parallel/.test(m.text())) errs.push('console.error: '+m.text().slice(0,300)); });
 page.on('pageerror',e=>errs.push('PAGEERROR '+e.message+' '+(e.stack||'').split('\n').slice(0,3).join('|')));
 const t={b,ctx,page,errs,srv}; t.stop=async()=>{ try{await b.close();}catch(e){} try{srv.close();}catch(e){} };
 t.load=async(q)=>{ await page.goto(`http://localhost:${PORT}/index.html${q}`); await page.waitForFunction(()=>window.__dm&&window.__dm.state==='attract',null,{timeout:150000}); };
 t.shot=async(n)=>{ await page.screenshot({path:exports.OUT+n+'.png'}); console.log('SHOT',n); };
 // a fake standard gamepad driven from the test: window.__pad.press(i) / hold
 t.fakePad=async()=>{ await page.evaluate(()=>{ const P={buttons:Array.from({length:17},()=>({pressed:false,value:0})),axes:[0,0,0,0],connected:true,index:0,id:'fake',mapping:'standard'}; window.__pad=P; navigator.getGamepads=()=>[P]; }); };
 return t; };
