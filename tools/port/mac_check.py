#!/usr/bin/env python3
# What can be checked of the Mac app without a Mac: python3 -I tools/port/mac_check.py DEEPMAW-mac.zip <rcodesign>   Structure, processors, right to run, Info.plist, a signature on every program and library, the seal over all files.
import hashlib, os, plistlib, struct, subprocess, sys, tempfile, zipfile
bad = 0
def ok(c, t):
    global bad; bad += not c; print(('PASS  ' if c else 'FAIL  ') + t)
d = tempfile.mkdtemp(); z = zipfile.ZipFile(sys.argv[1])
for i in z.infolist(): p = z.extract(i, d); os.chmod(p, (i.external_attr >> 16) & 0o777 or 0o644)
C = d + '/DEEPMAW.app/Contents'; p = plistlib.load(open(C + '/Info.plist', 'rb')); exe = f"{C}/MacOS/{p['CFBundleExecutable']}"
ok(os.path.exists(exe) and os.access(exe, os.X_OK), 'the program is there and may be run: ' + p['CFBundleExecutable']); ok(not [k for k, v in p.items() if isinstance(v, str) and '$' in v], 'nothing left open in Info.plist')
ok('NSLocalNetworkUsageDescription' in p, 'asks for the local network'); ok(len(p.get('NSMicrophoneUsageDescription', '')) > 20, 'says why it wants the microphone (without it the Mac ends the program)'); print('      ' + ', '.join(f'{k} {p.get(k)}' for k in ('CFBundleIdentifier', 'CFBundleShortVersionString', 'LSMinimumSystemVersion')))
NAME = {0x01000007: 'x86_64', 0x0100000c: 'arm64'}
def parts(b):
    if b[:4] == b'\xca\xfe\xba\xbe':
        for i in range(struct.unpack('>I', b[4:8])[0]): c, _, o, s, _ = struct.unpack('>5I', b[8 + 20 * i:28 + 20 * i]); yield c, b[o:o + s]
    elif b[:4] == b'\xcf\xfa\xed\xfe': yield struct.unpack('<I', b[4:8])[0], b
def look(b):
    n, at, sig, need = struct.unpack('<I', b[16:20])[0], 32, False, 0
    for _ in range(n):
        k, s = struct.unpack('<II', b[at:at + 8]); sig |= k == 0x1d
        if k == 0x32: need = struct.unpack('<I', b[at + 12:at + 16])[0]
        if k == 0x24: need = struct.unpack('<I', b[at + 8:at + 12])[0]
        at += s
    return sig, need
unsigned, wrong, least, n = [], [], {}, 0
for r, _, fs in os.walk(C):
    for f in fs:
        b = open(os.path.join(r, f), 'rb').read() if os.path.getsize(os.path.join(r, f)) > 32 else b''; kinds = []
        for c, q in parts(b):
            n += 1; sig, need = look(q); kinds.append(NAME.get(c, hex(c))); least[kinds[-1]] = max(least.get(kinds[-1], 0), need)
            if not sig: unsigned.append(f)
        if kinds and 'data_' in r and not any(r.endswith(k) for k in kinds): wrong.append(f)
        if os.path.join(r, f) == exe: ok(sorted(kinds) == ['arm64', 'x86_64'], 'the program holds both processors')
ok(n > 10 and not unsigned, f'{n} programs and libraries, all signed ' + ' '.join(unsigned[:5])); ok(not wrong, 'each folder of .NET has libraries of its own processor ' + ' '.join(wrong[:5])); print('      oldest macOS the libraries allow: ' + ', '.join(f'{k} {v >> 16}.{v >> 8 & 255}' for k, v in least.items()))
for a in ('arm64', 'x86_64'): f = f'{C}/Resources/data_DEEPMAW_macos_{a}/'; ok(all(os.path.exists(f + x) for x in ('DEEPMAW.dll', 'GodotSharp.dll', 'libcoreclr.dylib', 'libhostfxr.dylib', 'DEEPMAW.runtimeconfig.json', 'DEEPMAW.deps.json')), '.NET for ' + a + ' is whole')
h = lambda f: hashlib.sha256(open(f, 'rb').read()).hexdigest(); ok(h(f'{C}/Resources/data_DEEPMAW_macos_arm64/GodotSharp.dll') == h(f'{C}/Resources/data_DEEPMAW_macos_x86_64/GodotSharp.dll'), 'the repaired library is the same for both')
s = plistlib.load(open(C + '/_CodeSignature/CodeResources', 'rb'))['files2']; miss = []
for r, _, fs in os.walk(C):
    for f in fs:
        q = os.path.relpath(os.path.join(r, f), C)
        if q.startswith('_CodeSignature') or q in ('Info.plist', 'PkgInfo') or os.path.join(r, f) == exe: continue
        e = s.get(q)
        if e is None or (isinstance(e, dict) and 'hash2' in e and e['hash2'] != hashlib.sha256(open(os.path.join(r, f), 'rb').read()).digest()): miss.append(q)
ok(not miss, f'the seal fits {len(s)} files ' + ' '.join(miss[:4]))
v = subprocess.run([sys.argv[2], 'verify', exe], capture_output=True, text=True); print('      rcodesign verify: ' + (v.stdout + v.stderr).strip().replace('\n', ' | ')[:300])
i = subprocess.run([sys.argv[2], 'print-signature-info', exe], capture_output=True, text=True).stdout; ok(i.lower().count('adhoc') >= 1 and 'allow-jit' in i, 'signed ad hoc, with the rights .NET needs'); ok('com.apple.security.device.audio-input' in i, 'signed with the right to the microphone')
print('MAC PASS' if not bad else f'MAC FAIL {bad}'); sys.exit(bad > 0)
