/* The web version's own shore life, beach things and the newsreel's ships as models for Godot: vertex colours, no textures. No browser needed.
   node tools/port/story_assets.mjs   ->   godot/assets/story/shore.glb, reel.glb and the table of sizes (printed; it is in godot/core/Story/Shore.cs) */
import { register } from 'node:module'; import fs from 'node:fs';
const root = new URL('../../', import.meta.url).href;
register('data:text/javascript,' + encodeURIComponent(`export async function resolve(s,c,n){ if(s==='three') return {url:'${root}lib/three.module.min.js',format:'module',shortCircuit:true}; if(s.startsWith('three/addons/')) return {url:'${root}lib/addons/'+s.slice(13),format:'module',shortCircuit:true}; return n(s,c);} export async function load(u,c,n){ if(!(u.startsWith('${root}')&&u.endsWith('.js'))) return n(u,c); const r=await n(u,{...c,format:'module'}); if(u.endsWith('/js/story_reel.js')) return {format:'module',shortCircuit:true,source:String(new TextDecoder().decode(r.source))+'\\nexport { warship, tower, launch };'}; return r; }`));
globalThis.window = globalThis; globalThis.location = { search: '?q=medium' }; globalThis.localStorage = { getItem: () => null, setItem() {} };
const K = await import(root + 'js/kinds.js'); await import(root + 'js/kindsCity.js'); await import(root + 'js/kindsStreet.js'); K.initKinds();
const srgb = (v) => Math.round(255 * Math.min(1, Math.max(0, v <= 0.0031308 ? v * 12.92 : 1.055 * v ** (1 / 2.4) - 0.055)));

function glb(file, list) {
  const bufs = [], views = [], acc = [], meshes = [], nodes = []; let at = 0;
  const put = (arr, comp, type, target, extra = {}) => { const b = Buffer.from(arr.buffer, arr.byteOffset, arr.byteLength), pad = (4 - (b.length % 4)) % 4; views.push({ buffer: 0, byteOffset: at, byteLength: b.length, target }); bufs.push(b, Buffer.alloc(pad)); at += b.length + pad; const n = type === 'SCALAR' ? 1 : type === 'VEC3' ? 3 : 4; acc.push({ bufferView: views.length - 1, componentType: comp, count: arr.length / n, type, ...extra }); return acc.length - 1; };
  for (const [name, g] of list) {
    const P = g.attributes.position, N = g.attributes.normal, C = g.attributes.color, n = P.count, seen = new Map(), idx = [], keep = [], all = g.index ? [...g.index.array] : [...Array(n).keys()], X = g.attributes.aFx;
    /* people carry a phone (0.405) and an umbrella (0.415) that the web's shader folds away: left out */
    const away = (i) => X && [0, 1, 2, 3].some((e) => { const v = X.array[i * 4 + e]; return Math.abs(v - 0.415) < 0.002 || Math.abs(v - 0.405) < 0.002; }), order = []; for (let q = 0; q < all.length; q += 3) if (!away(all[q])) order.push(all[q], all[q + 1], all[q + 2]);
    for (const i of order) { const k = [0, 1, 2].map((e) => P.array[i * 3 + e].toFixed(5) + ',' + N.array[i * 3 + e].toFixed(3) + ',' + C.array[i * C.itemSize + e].toFixed(4)).join(); let j = seen.get(k); if (j === undefined) { j = keep.length; seen.set(k, j); keep.push(i); } idx.push(j); }
    const p = new Float32Array(keep.length * 3), q = new Float32Array(keep.length * 3), c = new Uint8Array(keep.length * 4), lo = [1e9, 1e9, 1e9], hi = [-1e9, -1e9, -1e9];
    keep.forEach((i, j) => { for (let e = 0; e < 3; e++) { const v = P.array[i * 3 + e]; p[j * 3 + e] = v; lo[e] = Math.min(lo[e], p[j * 3 + e]); hi[e] = Math.max(hi[e], p[j * 3 + e]); q[j * 3 + e] = N.array[i * 3 + e]; c[j * 4 + e] = srgb(C.array[i * C.itemSize + e]); } c[j * 4 + 3] = 255; });
    const at0 = { POSITION: put(p, 5126, 'VEC3', 34962, { min: lo, max: hi }), NORMAL: put(q, 5126, 'VEC3', 34962), COLOR_0: put(c, 5121, 'VEC4', 34962, { normalized: true }) }, ix = put(new Uint32Array(idx), 5125, 'SCALAR', 34963);
    meshes.push({ name, primitives: [{ attributes: at0, indices: ix }] }); nodes.push({ name, mesh: meshes.length - 1 }); console.log('  ', name, idx.length / 3, 'triangles', keep.length, 'corners');
  }
  const js = Buffer.from(JSON.stringify({ asset: { version: '2.0', generator: 'DEEPMAW' }, scene: 0, scenes: [{ nodes: nodes.map((_, i) => i) }], nodes, meshes, accessors: acc, bufferViews: views, buffers: [{ byteLength: at }] })), jp = Buffer.concat([js, Buffer.alloc((4 - (js.length % 4)) % 4, 32)]), bin = Buffer.concat(bufs), h = Buffer.alloc(12), a = Buffer.alloc(8), b = Buffer.alloc(8);
  h.write('glTF'); h.writeUInt32LE(2, 4); h.writeUInt32LE(28 + jp.length + bin.length, 8); a.writeUInt32LE(jp.length); a.write('JSON', 4); b.writeUInt32LE(bin.length); b.write('BIN\0', 4); fs.writeFileSync(file, Buffer.concat([h, a, jp, b, bin])); console.log(file, (28 + jp.length + bin.length) >> 10, 'KB');
}
const SHORE = 'krill shrimp hopper cap periwinkle cockle minnow mussel pebble urchin hermit seastar can sardine kelp straw bottle flipflop tang bucket beachball fish fish2 crab jelly tuna sandcastle dog barrel bin cone crate person0 person1 person2 person3 person4 person5 umbrella lounger surfboard'.split(' ');
const out = new URL('../../godot/assets/story/', import.meta.url).pathname; glb(out + 'shore.glb', SHORE.map((k) => [k, K.KINDS[k].geo]));
const TOWN = 'cop personB0 personB1 personB2 personB3 personB4 personB5 car carS taxi van police hydrant mailbox bench newsrack dumpster lamp trafficlight busstop litter'.split(' '); glb(out + 'town.glb', TOWN.map((k) => [k, K.KINDS[k].geo]));
const R = await import(root + 'js/story_reel.js'); glb(out + 'reel.glb', [['warship', R.warship()], ['tower', R.tower()], ['launch', R.launch()]]);
for (const n of [...SHORE, ...TOWN]) { const k = K.KINDS[n]; console.log(`${n} size ${k.size.toFixed(4)} mul ${k.massMul} dims ${k.dims.map((v) => v.toFixed(3))} speed ${k.speed || 0} ai ${k.ai} cat ${k.cat} yoff ${k.yoff || 0} tint ${(k.tint || []).length}`); }
