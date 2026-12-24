#!/usr/bin/env python3
"""Gets the source models named in sources.json into a cache outside the repo. Before each download the licence is read at its source (the public page data of the model on Sketchfab);
only CC0 and CC-BY pass, anything else is refused. What was read (name, author, licence, link, date) is written back into sources.json; credits.py makes the table in godot/LICENSES.md from it.
The files come from the public Objaverse collection (huggingface.co/datasets/allenai/objaverse), which holds them by the same id. No account, no key.
    python3 fetch.py [key ...]        SEA_CACHE=<folder> (default ~/.dmport/sea_src)"""
import gzip, json, os, sys, time, datetime, urllib.request, urllib.error
from concurrent.futures import ThreadPoolExecutor
HERE = os.path.dirname(os.path.abspath(__file__)); CACHE = os.environ.get('SEA_CACHE') or os.path.expanduser('~/.dmport/sea_src'); HF = 'https://huggingface.co/datasets/allenai/objaverse/resolve/main/'
OK = {'cc0': 'CC0 1.0', 'by': 'CC-BY 4.0'}


def get(url, out=None):
    for k in range(4):
        try:
            with urllib.request.urlopen(urllib.request.Request(url, headers={'User-Agent': 'asset-check'}), timeout=60) as r:
                if out is None: return r.read()
                with open(out + '.part', 'wb') as f:
                    while (b := r.read(1 << 20)): f.write(b)
                os.replace(out + '.part', out); return True
        except urllib.error.HTTPError as e:
            if e.code == 404: return None
            time.sleep(3 + 3 * k)
        except OSError: time.sleep(3 + 3 * k)
    return None


def one(kv):
    key, s = kv; out = os.path.join(CACHE, key + '.glb'); d = get('https://api.sketchfab.com/v3/models/' + s['uid'])
    if not d: s['refused'] = 'page not found'; return key, 'page not found: not used'
    d = json.loads(d); lic = (d.get('license') or {}).get('slug'); s.update(title=d['name'].strip(), author=d['user'].get('displayName') or d['user']['username'], licence=OK.get(lic, lic), link='https://sketchfab.com/3d-models/' + s['uid'], read=str(datetime.date.today()))
    if lic not in OK: s['refused'] = 'licence ' + str(lic); return key, 'licence %s: not used' % lic
    s.pop('refused', None)
    if not os.path.exists(out): get(HF + PATHS[s['uid']], out)
    return key, '%s %s %.1f MB' % (s['licence'], s['title'][:40], os.path.getsize(out) / 1e6)


if __name__ == '__main__':
    os.makedirs(CACHE, exist_ok=True); p = os.path.join(CACHE, 'object-paths.json.gz')
    if not os.path.exists(p): get(HF + 'object-paths.json.gz', p)
    PATHS = json.load(gzip.open(p)); J = os.path.join(HERE, 'sources.json'); S = json.load(open(J)); want = sys.argv[1:] or [k for k in S if S[k].get('uid')]
    with ThreadPoolExecutor(3) as ex:
        for k, r in ex.map(one, [(k, S[k]) for k in want]): print(k, r, flush=True)
    json.dump(S, open(J, 'w'), indent=1, ensure_ascii=False)
