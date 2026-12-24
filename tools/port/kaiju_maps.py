#!/usr/bin/env python3
"""The monsters for the Godot build: python3 tools/port/kaiju_maps.py [folder that holds kaiju/]   then: Godot --headless --import, tools/port/kaiju_import.sh, import again
From kaiju/<species>/<form>.glb: the model without its pictures (godot/assets/kaiju/<form>.glb) and its four pictures (hide/<form>_skin, _relief, _orm, _light.webp, unchanged). git ignores what Godot itself takes out of a .glb,
so pictures that must be stored compressed for the graphics card have to be files of their own.
From <form>_maps.webp, six pictures one after another (wounded colour, relief, orm, light; charge light; order: r when a place is wounded, g when it lights up): three at half size: _hurt (colour), _torn (relief), _when (r wound order, g charge order, b charge light)."""
import glob, io, json, os, struct, sys
from PIL import Image
only = [os.path.abspath(a) for a in sys.argv[1:] if a.endswith('.glb')]; src = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 and not only else '.'; os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../..')); os.makedirs('godot/assets/kaiju/hide', exist_ok=True)

def strip(f):
    b = open(f, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + n]); data = b[28 + n:]; name = os.path.basename(f)[:-4]; views = j['bufferViews']; img = [i['bufferView'] for i in j['images']]
    raw = lambda v: data[views[v].get('byteOffset', 0):][:views[v]['byteLength']]
    def pic(t): x = j['textures'][t['index']]; return x.get('source', x.get('extensions', {}).get('EXT_texture_webp', {}).get('source'))
    m = j['materials'][0]; p = m['pbrMetallicRoughness']
    for key, t in (('skin', p['baseColorTexture']), ('relief', m['normalTexture']), ('orm', p['metallicRoughnessTexture']), ('light', m['emissiveTexture'])): open(f'godot/assets/kaiju/hide/{name}_{key}.webp', 'wb').write(raw(img[pic(t)]))
    for q in j['materials']: assert q['pbrMetallicRoughness']['baseColorTexture'] == p['baseColorTexture'], 'one atlas for all'; q['extras'] = {'bump': q['normalTexture'].get('scale', 1)}; [q.pop(k, None) for k in ('normalTexture', 'occlusionTexture', 'emissiveTexture', 'emissiveFactor')]; q['pbrMetallicRoughness'] = {}
    out, keep, to = bytearray(), [], {}
    for i, v in enumerate(views):
        if i in img: continue
        while len(out) % 4: out.append(0)
        d = raw(i); v = dict(v, byteOffset=len(out)); out += d; to[i] = len(keep); keep.append(v)
    for a in j['accessors']:
        if 'bufferView' in a: a['bufferView'] = to[a['bufferView']]
        if 'sparse' in a: a['sparse']['indices']['bufferView'] = to[a['sparse']['indices']['bufferView']]; a['sparse']['values']['bufferView'] = to[a['sparse']['values']['bufferView']]
    j['bufferViews'] = keep; j['buffers'] = [{'byteLength': len(out)}]; [j.pop(k, None) for k in ('images', 'textures', 'samplers')]; used = [e for e in j.get('extensionsUsed', []) if 'texture' not in e]; j.pop('extensionsRequired', None); j.pop('extensionsUsed', None)
    if used: j['extensionsUsed'] = used
    assert not any('meshopt' in e or 'draco' in e for e in used)
    t = json.dumps(j, separators=(',', ':')).encode(); t += b' ' * (-len(t) % 4); out += b'\0' * (-len(out) % 4); open(f'godot/assets/kaiju/{name}.glb', 'wb').write(struct.pack('<4sII', b'glTF', 2, 28 + len(t) + len(out)) + struct.pack('<I4s', len(t), b'JSON') + t + struct.pack('<I4s', len(out), b'BIN\0') + out); return len(b), len(t) + len(out)

# The engine's models are finer than the web's (GORMAUL: tools/ape/engine.py, with an atlas of its own; DEEPMAW, SKRITCH, FERROX: tools/hero/finer.py <species> <form> <folder>), so models never come from the web's kaiju/: kaiju_maps.py gormaul_f0.glb ... cuts only those and leaves _hurt, _torn and _when; kaiju_maps.py <folder> takes everything in <folder>/kaiju/; without either only the _hurt, _torn and _when of the other three are made
for f in only or ([] if src == '.' else sorted(glob.glob(src + '/kaiju/*/*_f[0-3].glb'))): print(os.path.basename(f), *strip(f))
for f in [] if only else [g for g in sorted(glob.glob(src + '/kaiju/*/*_f[0-3]_maps.webp')) if src != '.' or 'gormaul' not in g]:
    b, at, pics = open(f, 'rb').read(), 0, []
    while at + 12 <= len(b) and b[at:at + 4] == b'RIFF': n = 8 + struct.unpack('<I', b[at + 4:at + 8])[0]; pics.append(Image.open(io.BytesIO(b[at:at + n])).convert('RGB')); at += n + (n & 1)
    assert len(pics) == 6, f; size = max(512, pics[0].width // 2); small = [p.resize((size, size), Image.BOX) for p in pics]; out = 'godot/assets/kaiju/hide/' + os.path.basename(f)[:-10]
    small[0].save(out + '_hurt.webp', quality=88); small[1].save(out + '_torn.webp', quality=92); o = small[5].split(); Image.merge('RGB', (o[0], o[1], small[4].convert('L'))).save(out + '_when.webp', quality=94)
