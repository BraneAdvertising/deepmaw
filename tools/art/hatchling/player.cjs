// Embed the repository's local renderer and the actual shipping GLB in one offline file.
const fs = require('node:fs');
const path = require('node:path');
const dst=process.argv[2];
const source=p=>fs.readFileSync(p,'utf8');
const moduleURL=s=>'data:text/javascript;base64,'+Buffer.from(s).toString('base64');
const imports={
  three:moduleURL(source('lib/three.module.min.js')),
  geometry:moduleURL(source('lib/addons/utils/BufferGeometryUtils.js')),
  loader:moduleURL(source('lib/addons/loaders/GLTFLoader.js').replace('../utils/BufferGeometryUtils.js','geometry'))
};
fs.writeFileSync(path.join(dst,'index.html'),source(path.join(__dirname,'player.html'))
  .replace('IMPORTS',JSON.stringify({imports}))
  .replace('BINARY',fs.readFileSync(path.join(dst,'Hatchling.glb')).toString('base64')));
