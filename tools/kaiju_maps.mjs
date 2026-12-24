// The six side maps of a monster form lie one after another, unchanged, in ONE file (<form>_maps.webp): the page may hold 512 files. A WebP file says itself how long it is, so no list is needed;
// a picture viewer shows the first one. Order: MAPS of kaiju/runtime.js. js/kaijuAssets.js takes them apart again.
//   node tools/kaiju_maps.mjs unpack <folder>   writes the single maps as <species>/<form>_<map>.webp
//   node tools/kaiju_maps.mjs pack <folder>     makes the _maps files in kaiju/ from such a folder
import fs from 'fs'; import path from 'path'; import { fileURLToPath } from 'url';
export const MAPS = ['wounded_basecolor', 'wounded_normal', 'wounded_orm', 'wounded_emissive', 'charge_emissive', 'order'];
const K = path.join(path.dirname(fileURLToPath(import.meta.url)), '../kaiju'), [, , what, dir] = process.argv;
export const split = (b) => { const out = []; for (let i = 0; i + 12 <= b.length;) { if (b.toString('latin1', i, i + 4) !== 'RIFF') throw new Error('not a row of WebP files'); const n = 8 + b.readUInt32LE(i + 4); out.push(b.subarray(i, i + n)); i += n + (n & 1); } return out; };
if (what && dir) for (const sp of ['deepmaw', 'ferrox', 'gormaul', 'skritch']) for (const f of [0, 1, 2, 3]) for (const lo of ['', '_lo']) {
  const n = `${sp}_f${f}${lo}`, one = path.join(K, sp, n + '_maps.webp'); fs.mkdirSync(path.join(dir, sp), { recursive: true });
  if (what === 'pack') { const L = MAPS.map((m) => fs.readFileSync(path.join(dir, sp, `${n}_${m}.webp`))); for (const b of L) if (b.toString('latin1', 0, 4) !== 'RIFF' || 8 + b.readUInt32LE(4) !== b.length || b.length & 1) throw new Error('unexpected WebP: ' + n); fs.writeFileSync(one, Buffer.concat(L)); }
  else split(fs.readFileSync(one)).forEach((b, i) => fs.writeFileSync(path.join(dir, sp, `${n}_${MAPS[i]}.webp`), b));
}
