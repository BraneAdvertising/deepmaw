// Writes the list of script files into index.html (<link rel="modulepreload">), so that the browser asks for all of them at once instead of finding them import by import, 7 waves deep.
// Run it after adding, removing or renaming a script: node tools/preload.mjs      (node tools/preload.mjs check: only tells whether the list is right; exit 1 when it is not)
import fs from 'fs'; import path from 'path'; import { fileURLToPath } from 'url';
const ROOT = path.join(path.dirname(fileURLToPath(import.meta.url)), '..'), html = path.join(ROOT, 'index.html');
const res = (f, s) => (s === 'three' ? 'lib/three.module.min.js' : s.startsWith('three/addons/') ? 'lib/addons/' + s.slice(13) : s.startsWith('.') ? path.posix.normalize(path.posix.join(path.posix.dirname(f), s)) : null);
export function list() {
  const seen = new Set(), todo = ['js/platform.js', 'js/main.js'];
  while (todo.length) { const f = todo.shift(); if (seen.has(f)) continue; const p = path.join(ROOT, f); if (!fs.existsSync(p)) continue; seen.add(f); const t = fs.readFileSync(p, 'utf8'); for (const m of t.matchAll(/(?:^|[;\n}/])\s*(?:import|export)\s*(?:[\w*${},\s]+?\sfrom\s*)?['"]([^'"\n]+)['"]/g)) { const r = res(f, m[1]); if (r) todo.push(r); } }   /* static imports only: what is loaded on demand stays on demand */
  return [...seen].sort();
}
const A = '<!-- preload:start (tools/preload.mjs) -->', B = '<!-- preload:end -->', s = fs.readFileSync(html, 'utf8'), want = A + list().map((f) => `<link rel="modulepreload" href="./${f}">`).join('') + B, i = s.indexOf(A), j = s.indexOf(B);
if (process.argv[2] === 'check') { const ok = i > 0 && s.slice(i, j + B.length) === want; console.log(ok ? 'preload list is right' : 'preload list is old: run node tools/preload.mjs'); process.exit(ok ? 0 : 1); }
const at = s.indexOf('<script type="importmap">'), e = s.indexOf('</script>', at) + 9; fs.writeFileSync(html, i > 0 ? s.slice(0, i) + want + s.slice(j + B.length) : s.slice(0, e) + '\n' + want + s.slice(e)); console.log(list().length + ' files');
