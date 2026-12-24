"""Writes LICENCES.txt for players: python3 -I tools/port/licences.py <out file> [--crlf]   (game.sh and mac.sh)
   Made from the credits page (godot/assets/credits.json), so no internal note and no mail address gets in; then the full texts, and the notices of .NET."""
import glob, json, os, re, shutil, sys
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'); read = lambda p: open(p, encoding='utf-8-sig', errors='replace').read()
c = json.load(open(R + '/godot/assets/credits.json', encoding='utf-8')); o = [read(R + '/godot/speedtest/LICENCES.txt').replace('DEEPMAW Speed Test', 'DEEPMAW').rstrip(), '', 'Everything made by others that is in the game:', '']
for p in c['parts']:
    if p['name'] in ('Made for this game', 'Also in the game'): continue
    o += [p['name'], ''] + ['- ' + ', '.join(q for q in (f'"{r["t"]}"' + (f' by {r["a"]}' if r['a'] else ''), r['l'], r['u'], 'changed' if r.get('c') else '') if q) for r in p['rows']] + ['']
for t in c['texts']: o += ['-' * 70, t['name'], '', t['text'], '']
root = os.path.dirname(os.path.realpath(shutil.which('dotnet') or 'dotnet')); n = sorted(q for q in glob.glob(os.path.expanduser('~/.nuget/packages/microsoft.netcore.app.runtime.*/*/*')) + glob.glob(root + '/*') if re.search(r'third-?party-?notices\.txt$', q, re.I))
if not n: sys.exit('FAILED: the third-party notices of .NET are not on this machine')
o += ['-' * 70, 'Third-party notices of .NET', '', read(n[-1]).replace('\r', '')]; t = '\n'.join(o) + '\n'; own = t[:t.index('Third-party notices of .NET')]
bad = re.findall(r'confirmed by the owner|before a sale|[\w.+-]+@[\w-]+\.\w+', own); assert not bad, bad
open(sys.argv[1], 'w', encoding='utf-8', newline='\r\n' if '--crlf' in sys.argv else '\n').write(t); print('LICENCES.txt:', len(t) // 1024, 'KB, notices from', n[-1])
