/* The web version's own shore life, beach things and the newsreel's ships as models for Godot: vertex colours, no textures. No browser needed.
   node tools/port/story_assets.mjs   ->   godot/assets/story/shore.glb, reel.glb and the table of sizes (printed; it is in godot/core/Story/Shore.cs) */
import { register } from 'node:module'; import fs from 'node:fs';
const root = new URL('../../', import.meta.url).href;
register('data:text/javascript,' + encodeURIComponent(`export async function resolve(s,c,n){ if(s==='three') return {url:'${root}lib/three.module.min.js',format:'module',shortCircuit:true}; if(s.startsWith('three/addons/')) return {url:'${root}lib/addons/'+s.slice(13),format:'module',shortCircuit:true}; return n(s,c);} export async function load(u,c,n){ if(!(u.startsWith('${root}')&&u.endsWith('.js'))) return n(u,c); const r=await n(u,{...c,format:'module'}); const X={'story_reel.js':'warship, tower, launch','story_hospital.js':'stretcherGeo, Mg','fort.js':'MAKERS','military.js':'roadblockGeo, tubeGeo'}, k=Object.keys(X).find((q)=>u.endsWith('/js/'+q)); if(k) return {format:'module',shortCircuit:true,source:String(typeof r.source==='string'?r.source:new TextDecoder().decode(r.source))+'\\nexport { '+X[k]+' };'}; return r; }`));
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

/* chapters 4 to 6: a tree of meshes (three.js groups) as one mesh in the colours of its corners */
const T3 = await import('three'), W = await import(root + 'js/story_hospital.js'), M5 = await import(root + 'js/military.js'), F6 = await import(root + 'js/fort.js'), NPC = await import(root + 'js/npc.js');
function flat(node, skip = () => false) {
  const g = new W.Mg(); node.updateMatrixWorld(true); node.traverse((o) => {
    if (!o.isMesh || o.isInstancedMesh || skip(o) || o.material.transparent || o.material.map) return; const q = o.geometry.index ? o.geometry.toNonIndexed() : o.geometry.clone(); q.applyMatrix4(o.matrixWorld); const n = q.attributes.position.count, C = q.attributes.color, m = o.material.color || new T3.Color(1, 1, 1), hot = Math.max(1, m.r, m.g, m.b);
    for (let i = 0; i < n * 3; i++) { g.p.push(q.attributes.position.array[i]); g.n.push(q.attributes.normal.array[i]); } for (let i = 0; i < n; i++) for (const e of ['r', 'g', 'b']) g.c.push((C ? C.array[i * C.itemSize + 'rgb'.indexOf(e)] : 1) * m[e] / hot);
  }); return g.geo();
}
const Bed = () => { const g = new W.Mg(), fr = 0xc4c9ce, d = 0x8d959c; g.box(1.0, 0.1, 2.05, fr, 0, 0.42, 0).box(0.96, 0.2, 1.98, 0xf0f0ec, 0, 0.6, 0).box(1.0, 0.1, 1.25, 0x6fa8a0, 0, 0.71, 0.36).box(1.01, 0.05, 0.22, 0xf6f6f2, 0, 0.735, -0.32).box(0.62, 0.12, 0.36, 0xffffff, 0, 0.75, -0.78);
  g.box(1.02, 0.75, 0.05, 0xe4e0d4, 0, 0.72, -1.05).box(1.02, 0.55, 0.05, 0xe4e0d4, 0, 0.62, 1.05); for (const s of [-1, 1]) { g.box(0.03, 0.03, 1.15, d, s * 0.53, 0.95, -0.2).box(0.03, 0.03, 1.15, d, s * 0.53, 0.82, -0.2); for (const z of [-0.75, -0.2, 0.35]) g.box(0.03, 0.4, 0.03, d, s * 0.53, 0.75, z); for (const z of [-0.9, 0.9]) g.box(0.05, 0.36, 0.05, d, s * 0.42, 0.24, z).cyl(0.08, 0.08, 0.05, 0x222428, s * 0.42, 0.08, z, { rz: Math.PI / 2 }, 10); } return g.geo(); };
const Table = () => new W.Mg().box(0.9, 0.78, 0.9, 0x7d8890, 0, 0.39, 0).box(0.8, 0.14, 2.3, 0xa8b2b8, 0, 0.84, 0).box(0.76, 0.1, 2.2, 0x3f8f86, 0, 0.94, 0).geo();
const Bench = (k) => K.KINDS[k].geo, amb = NPC.buildCar('ambulance'), lamps = new Set([amb.red, amb.blue]);
glb(out + 'ward.glb', [['ward_bed', Bed()], ['cot', W.stretcherGeo()], ['table', Table()], ...['chair', 'desk', 'counter', 'reception', 'cabinet', 'plantpot'].map((k) => [k, Bench(k)]), ['ambulance', flat(amb.root, (o) => lamps.has(o.material))]]);
const B = M5.roadblockGeo(), gun = () => new W.Mg().box(0.045, 0.09, 0.5, 0x23261f, 0, 0, 0.18).box(0.05, 0.12, 0.24, 0x2f3428, 0, -0.03, -0.16).cyl(0.014, 0.014, 0.34, 0x15171a, 0, 0.015, 0.56, { rx: Math.PI / 2 }, 6).box(0.035, 0.17, 0.07, 0x1a1c18, 0, -0.11, 0.12).box(0.03, 0.06, 0.12, 0x15171a, 0, 0.075, 0.08).geo(), pistol = () => new W.Mg().box(0.03, 0.035, 0.19, 0x17191c, 0, 0.02, 0.06).box(0.03, 0.12, 0.045, 0x24272b, 0, -0.045, 0, { rx: 0.2 }).geo();
glb(out + 'army.glb', [...B.wallA.map((c, i) => ['bagsA' + i, c.geo]), ...B.wallB.map((c, i) => ['bagsB' + i, c.geo]), ['post', B.post], ['boom', B.arm], ['floodlight', B.light], ['jersey', B.jersey], ['signpost', B.sign], ['tube', M5.tubeGeo()], ['rifle', gun()], ['pistol', pistol()]]);
console.log('bags at', B.wallA.map((c) => [c.x, c.z]), B.wallB.map((c) => [c.x, c.z]));
const fort = []; for (const [k, f] of Object.entries(F6.MAKERS)) { const m = f(), moving = new Set([...(m.doors || []), ...(m.turn ? [m.turn] : [])]); const inside = (o) => { for (let q = o; q; q = q.parent) if (moving.has(q)) return true; return false; }; fort.push([k, flat(m.root, inside)]); if (m.turn) { m.turn.position.set(0, 0, 0); m.root.remove(m.turn); fort.push([k + '_dish', flat(m.turn)]); } if (m.doors) { const d = m.doors[0]; m.root.remove(d); d.position.set(0, 0, 0); fort.push([k + '_door', flat(d)]); } console.log('fort', k, 'r', m.r, 'h', m.h, 'stand', m.stand); }
{ const g = new W.Mg(); g.cyl(0.1, 0.12, 3.6, 0x6a6e6a, 0, 1.8, 0, {}, 5).box(8, 0.08, 0.08, 0x55585a, 4, 3.05, 0).box(8, 0.05, 0.05, 0x55585a, 4, 3.4, 0.25).box(8, 0.05, 0.05, 0x55585a, 4, 3.6, 0.45).box(0.06, 0.8, 0.06, 0x55585a, 0, 3.3, 0.25, { rx: -0.6 }); fort.push(['fence', g.geo()]); }
glb(out + 'fort.glb', fort);
for (const n of ['chair', 'desk', 'counter', 'reception', 'cabinet', 'plantpot', 'jeep']) { const k = K.KINDS[n]; console.log(`${n} size ${k.size.toFixed(4)} mul ${k.massMul} yawOff ${k.yawOff}`); }
