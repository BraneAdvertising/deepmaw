#!/usr/bin/env python3
"""Makes the models of godot/assets/sea_life ready for the game: throws out those nobody draws, takes the pictures out of each .glb, makes them no larger than the animal needs and puts them beside it as .webp with
import settings that pack them for the graphics card quickly. The .glb then only names them, so a fresh copy needs no second step and nothing is stored uncompressed.
Run after build.py has made new models:  python3 tools/port/sea_life/pack.py"""
import glob, io, json, os, struct, sys
from PIL import Image
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../godot'); D = os.path.join(ROOT, 'assets/sea_life')
GIANT = 'sperm_whale humpback fin_whale blue_whale orca megalodon nightgape giant_squid'.split()
BIG = 'sea_turtle hawksbill manta eagle_ray reef_shark hammerhead tiger_shark bull_shark great_white dolphin octopus stingray moray lionfish coral_staghorn coral_elkhorn_reef coral_brain_reef coral_star mushroom_coral sponge_barrel sponge_tube giant_clam'.split()
SMALL = 'sardine mackerel yellowtail trevally barracuda blue_tang snapper butterflyfish parrotfish goatfish angelfish puffer bat_star spiny_lobster snow_crab sea_fan anemone'.split()
IMPORT = open(os.path.join(ROOT, 'assets/kaiju/hide/deepmaw_f0_hurt.webp.import')).read().split('[params]')[1]

def side(kind, what): return {'color': 2048, 'normal': 1024, 'glow': 1024}[what] if kind in GIANT else {'color': 1024, 'normal': 512, 'glow': 512}[what] if kind in BIG else {'color': 512, 'normal': 512, 'glow': 256}[what]

def settings(path, normal):
    rel = 'res://' + os.path.relpath(path, ROOT); p = IMPORT.replace('compress/normal_map=0', 'compress/normal_map=1' if normal else 'compress/normal_map=2')
    open(path + '.import', 'w').write(f'[remap]\n\nimporter="texture"\ntype="CompressedTexture2D"\n\n[deps]\n\nsource_file="{rel}"\n\n[params]{p}')

def shrink(f):
    """A picture that lies here already and is larger than side() allows now."""
    kind, what = next(((k, w) for k in GIANT + BIG + SMALL for w in ('color', 'normal', 'glow') if os.path.basename(f).startswith(f'{k}_{w}')), (None, None)); pic = Image.open(f); s = side(kind, what) if kind else 0
    if not kind or max(pic.size) <= s: return 0
    pic.resize((s * pic.size[0] // max(pic.size), s * pic.size[1] // max(pic.size)), Image.LANCZOS).save(f, quality=90 if what == 'normal' else 86, method=6); return 1

def pack(f):
    kind = os.path.basename(f)[:-4]; b = open(f, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + n]); data = b[28 + n:]
    if not any('bufferView' in i for i in j.get('images', [])): return 0
    use = {}
    for m in j['materials']:
        src = lambda t: j['textures'][t['index']].get('source', j['textures'][t['index']].get('extensions', {}).get('EXT_texture_webp', {}).get('source'))
        p = m.get('pbrMetallicRoughness', {})
        for what, t in (('color', p.get('baseColorTexture')), ('normal', m.get('normalTexture')), ('glow', m.get('emissiveTexture')), ('rough', p.get('metallicRoughnessTexture'))):
            if t is not None: use.setdefault(src(t), what if what != 'rough' else 'normal')
    drop = set()
    for i, im in enumerate(j['images']):
        what = use.get(i, 'color'); v = j['bufferViews'][im['bufferView']]; o = v.get('byteOffset', 0); pic = Image.open(io.BytesIO(data[o:o + v['byteLength']])); drop.add(im['bufferView']); s = side(kind, what)
        if max(pic.size) > s: pic = pic.resize((s * pic.size[0] // max(pic.size), s * pic.size[1] // max(pic.size)), Image.LANCZOS)
        name = f'{kind}_{what}{"" if [use.get(k) for k in range(i)].count(what) == 0 else i}.webp'; pic.convert('RGBA' if pic.mode in ('RGBA', 'LA', 'P') and what == 'color' else 'RGB').save(os.path.join(D, name), quality=90 if what == 'normal' else 86, method=6); settings(os.path.join(D, name), what == 'normal'); j['images'][i] = {'uri': name}
    for t in j.get('textures', []):
        w = t.pop('extensions', {}).get('EXT_texture_webp')
        if w: t['source'] = w['source']
    for k in ('extensionsUsed', 'extensionsRequired'):
        if k in j: j[k] = [e for e in j[k] if e != 'EXT_texture_webp'];
        if k in j and not j[k]: del j[k]
    out = bytearray(); new = {}; views = []
    for i, v in enumerate(j['bufferViews']):
        if i in drop: continue
        out += b'\0' * (-len(out) % 4); o = v.get('byteOffset', 0); new[i] = len(views); w = dict(v, byteOffset=len(out)); out += data[o:o + v['byteLength']]; views.append(w)
    for a in j['accessors']:
        if 'bufferView' in a: a['bufferView'] = new[a['bufferView']]
    assert 'sparse' not in json.dumps(j['accessors']); out += b'\0' * (-len(out) % 4); j['bufferViews'] = views; j['buffers'] = [{'byteLength': len(out)}]; t = json.dumps(j, separators=(',', ':'), ensure_ascii=False).encode(); t += b' ' * (-len(t) % 4)
    open(f, 'wb').write(struct.pack('<4sII', b'glTF', 2, 28 + len(t) + len(out)) + struct.pack('<I4s', len(t), b'JSON') + t + struct.pack('<I4s', len(out), b'BIN\0') + bytes(out)); return 1

if __name__ == '__main__':
    keep = set(GIANT + BIG + SMALL); gone = 0
    for f in glob.glob(D + '/*'):
        if os.path.basename(f).split('.')[0] not in keep and f.endswith(('.glb', '.glb.import')): os.remove(f); gone += 1
    done = sum(pack(f) for f in sorted(glob.glob(D + '/*.glb'))); small = sum(shrink(f) for f in sorted(glob.glob(D + '/*.webp'))); miss = [k for k in keep if not os.path.exists(f'{D}/{k}.glb')]; print(f'{gone} files thrown out, {done} models packed, {small} pictures made smaller, missing: {miss}')
