"""The parts that stand on and hang from the houses of the town (water tanks, spires, balconies, signs ...), modelled by script in Blender.
Run:  python3.13 -m venv ~/.dmport/blender/v; pip install bpy==5.3.1;  python tools/port/city_kit.py   writes godot/core/City/KitData.cs (with -- picture.png also a picture of all parts)
Every part stands on the ground at 0,0 and looks towards -y in Blender (+z in the game). Parts marked "unit" fill a box of 1 x 1 x 1 and are stretched where they are used. All of it is our own work."""
import bpy, bmesh, math, struct, base64, sys, os
from mathutils import Matrix, Vector

C = dict(wood=0, brick=1, white=2, steel=3, copper=4, slate=5, stone=6, glass=7, warm=8, red=9, blue=10, awning=11, yellow=12, concrete=13, gold=14, rust=15, barn=16, water=17)
parts = {}

class Part:
    def __init__(s, name): s.bm = bmesh.new(); s.lay = s.bm.faces.layers.int.new('c'); parts[name] = s
    def paint(s, geom, col):
        for f in {f for v in geom if isinstance(v, bmesh.types.BMVert) for f in v.link_faces}: f[s.lay] = C[col]
    def box(s, x0, y0, z0, x1, y1, z1, col, bevel=0):
        g = bmesh.ops.create_cube(s.bm, size=1, matrix=Matrix.Translation(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)) @ Matrix.Diagonal((abs(x1 - x0), abs(y1 - y0), abs(z1 - z0), 1))); s.paint(g['verts'], col)
        if bevel:
            e = list({e for v in g['verts'] for e in v.link_edges}); r = bmesh.ops.bevel(s.bm, geom=e, offset=bevel, segments=1, affect='EDGES'); 
            for f in r['faces']: f[s.lay] = C[col]
        return s
    def cone(s, x, y, z0, z1, r0, r1, n, col, turn=0.0, caps=True):
        g = bmesh.ops.create_cone(s.bm, cap_ends=caps, segments=n, radius1=r0, radius2=r1, depth=z1 - z0, matrix=Matrix.Translation((x, y, (z0 + z1) / 2)) @ Matrix.Rotation(turn, 4, 'Z')); s.paint(g['verts'], col); return s
    def bar(s, a, b, r, col, n=4):
        a, b = Vector(a), Vector(b); d = b - a; m = Matrix.Translation((a + b) / 2) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4(); g = bmesh.ops.create_cone(s.bm, cap_ends=False, segments=n, radius1=r, radius2=r, depth=d.length, matrix=m); s.paint(g['verts'], col); return s
    def ball(s, x, y, z, r, col, u=8, v=6, sz=1): g = bmesh.ops.create_uvsphere(s.bm, u_segments=u, v_segments=v, radius=r, matrix=Matrix.Translation((x, y, z)) @ Matrix.Diagonal((1, 1, sz, 1))); s.paint(g['verts'], col); return s
    def face(s, pts, col): f = s.bm.faces.new([s.bm.verts.new(p) for p in pts]); f[s.lay] = C[col]; return s
    def spin(s, prof, n, col):
        """a turned body: prof = [(radius, height), ...] from the top down"""
        rings = [[s.bm.verts.new((r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n), z)) for i in range(n)] if r > 1e-4 else [s.bm.verts.new((0, 0, z))] for r, z in prof]
        for q, (a, b) in enumerate(zip(rings, rings[1:])):
            for i in range(n):
                j = (i + 1) % n; v = ([a[i], b[i], b[j], a[j]] if len(a) > 1 and len(b) > 1 else [a[0], b[i], b[j]] if len(b) > 1 else [a[i], b[0], a[j]]); f = s.bm.faces.new(v); f[s.lay] = C[col if isinstance(col, str) else col[q]]
        return s

GLYPH = {'A': '01110 10001 10001 11111 10001 10001 10001', 'C': '01111 10000 10000 10000 10000 10000 01111', 'E': '11111 10000 10000 11110 10000 10000 11111', 'H': '10001 10001 10001 11111 10001 10001 10001', 'L': '10000 10000 10000 10000 10000 10000 11111',
         'M': '10001 11011 10101 10101 10001 10001 10001', 'N': '10001 11001 10101 10101 10011 10001 10001', 'O': '01110 10001 10001 10001 10001 10001 01110', 'R': '11110 10001 10001 11110 10100 10010 10001', 'S': '01111 10000 10000 01110 00001 00001 11110',
         'T': '11111 00100 00100 00100 00100 00100 00100', 'Y': '10001 10001 01010 00100 00100 00100 00100', '.': '00000 00000 00000 00000 00000 01100 01100', ' ': '00000 ' * 7, 'P': '11110 10001 10001 11110 10000 10000 10000', 'D': '11110 10001 10001 10001 10001 10001 11110', 'I': '01110 00100 00100 00100 00100 00100 01110'}
def text(p, words, px, col, y=0.0, z0=0.0, thick=0.18):
    w = len(words) * 6 * px - px
    for k, ch in enumerate(words):
        for r, row in enumerate(GLYPH[ch].split()):
            i = 0
            while i < 5:
                if row[i] == '1':
                    j = i
                    while j < 5 and row[j] == '1': j += 1
                    x = -w / 2 + (k * 6 + i) * px; z = z0 + (6 - r) * px; p.box(x, y - thick, z, x + (j - i) * px, y, z + px, col); i = j
                else: i += 1
    return w
def rail(p, x0, y0, x1, y1, z, h, col='steel', step=0.75):
    p.bar((x0, y0, z + h), (x1, y1, z + h), 0.045, col); n = max(1, round(math.hypot(x1 - x0, y1 - y0) / step))
    for i in range(n + 1): t = i / n; p.bar((x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, z), (x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, z + h), 0.03, col, 3)

# ---- on roofs
p = Part('tank'); [p.bar((a * 1.35, b * 1.35, 0), (a * 1.15, b * 1.15, 2.6), 0.1, 'steel') for a in (1, -1) for b in (1, -1)]
[p.bar((a * 1.3, -1.3, 0.3), (-a * 1.18, -1.18, 2.4), 0.04, 'steel', 3) for a in (1, -1)]; [p.bar((a * 1.3, 1.3, 0.3), (-a * 1.18, 1.18, 2.4), 0.04, 'steel', 3) for a in (1, -1)]
p.cone(0, 0, 2.55, 2.75, 1.75, 1.75, 14, 'steel').cone(0, 0, 2.75, 5.9, 1.6, 1.5, 14, 'wood').cone(0, 0, 5.9, 7.1, 1.8, 0.08, 14, 'slate'); [p.cone(0, 0, z, z + 0.09, 1.64, 1.63, 14, 'steel', caps=False) for z in (3.3, 4.2, 5.1)]
p = Part('stairs'); p.box(-1.6, -2.2, 0, 1.6, 2.2, 2.5, 'stone').box(-0.5, -2.27, 0, 0.5, -2.2, 2.05, 'steel'); p.face([(-1.75, -2.4, 2.5), (1.75, -2.4, 2.5), (1.75, 2.4, 3.3), (-1.75, 2.4, 3.3)], 'slate').face([(-1.75, 2.4, 3.3), (1.75, 2.4, 3.3), (1.75, 2.4, 2.4), (-1.75, 2.4, 2.4)], 'stone').face([(1.6, -2.2, 2.45), (1.6, 2.2, 2.45), (1.6, 2.2, 3.25)], 'stone').face([(-1.6, 2.2, 2.45), (-1.6, -2.2, 2.45), (-1.6, 2.2, 3.25)], 'stone')
p = Part('fan'); p.box(-1.1, -0.9, 0.25, 1.1, 0.9, 1.5, 'white', 0.06).cone(0, 0, 1.5, 1.72, 0.7, 0.7, 12, 'steel').cone(0, 0, 1.72, 1.76, 0.2, 0.2, 8, 'white'); [p.box(a - 0.1, -0.8, 0, a + 0.1, 0.8, 0.25, 'steel') for a in (0.8, -0.8)]
p = Part('mast'); [p.bar((0.9 * math.cos(a), 0.9 * math.sin(a), 0), (0.12 * math.cos(a), 0.12 * math.sin(a), 14), 0.07, 'steel', 3) for a in (0, 2.094, 4.189)]
for k in range(7):
    z = k * 2; r0, r1 = 0.9 - 0.78 * z / 14, 0.9 - 0.78 * (z + 2) / 14; [p.bar((r0 * math.cos(a), r0 * math.sin(a), z), (r1 * math.cos(a + 2.094), r1 * math.sin(a + 2.094), z + 2), 0.04, 'steel', 3) for a in (0, 2.094, 4.189)]
p.cone(0, 0, 14, 19, 0.09, 0.03, 5, 'steel').ball(0, 0, 14.1, 0.28, 'red', 6, 4)
p = Part('pad'); p.cone(0, 0, 0.9, 1.25, 5.2, 5.4, 24, 'concrete').cone(0, 0, 1.25, 1.27, 4.7, 4.7, 24, 'yellow').cone(0, 0, 1.27, 1.29, 4.35, 4.35, 24, 'steel'); [p.box(x, -1.9, 1.29, x + 0.7, 1.9, 1.31, 'white') for x in (-1.6, 0.9)]; p.box(-0.9, -0.35, 1.29, 0.9, 0.35, 1.31, 'white')
[p.bar((3.6 * math.cos(a), 3.6 * math.sin(a), 0), (3.9 * math.cos(a), 3.9 * math.sin(a), 0.95), 0.12, 'steel') for a in [k * math.pi / 3 for k in range(6)]]; [p.ball(5.25 * math.cos(a), 5.25 * math.sin(a), 1.32, 0.13, 'red', 5, 3) for a in [k * math.pi / 4 for k in range(8)]]
p = Part('billboard'); p.box(-4.6, -0.15, 1.6, 4.6, 0.15, 5.8, 'steel').box(-4.4, -0.24, 1.8, 4.4, -0.15, 5.6, 'blue').box(-3.9, -0.28, 2.2, -1.2, -0.24, 5.2, 'warm').box(-0.6, -0.28, 4.2, 3.9, -0.24, 5.1, 'white').box(-0.6, -0.28, 2.4, 2.6, -0.24, 3.1, 'white'); [p.bar((x, 0, 0), (x, 0, 1.7), 0.12, 'steel') for x in (-3.6, 0, 3.6)]; [p.bar((x, 2.0, 0), (x, 0.1, 4.6), 0.08, 'steel') for x in (-3.6, 0, 3.6)]
p = Part('hotel'); w = text(p, 'HOTEL', 0.55, 'red', 0, 1.3, 0.3); [p.bar((x, 0.1, 0), (x, 0.1, 5.1), 0.09, 'steel') for x in (-w / 2 + 1, 0, w / 2 - 1)]; [p.bar((-w / 2, 0.1, z), (w / 2, 0.1, z), 0.07, 'steel') for z in (1.2, 5.2)]; [p.bar((x, 1.8, 0), (x, 0.1, 4), 0.07, 'steel') for x in (-w / 2 + 1, w / 2 - 1)]
p = Part('garden'); p.box(-3, -2, 0, 3, 2, 0.5, 'concrete').box(-2.8, -1.8, 0.45, 2.8, 1.8, 0.56, 'awning'); [p.ball(x, y, 1.1, r, 'awning', 7, 5) for x, y, r in ((-1.8, 0.4, 0.9), (0.3, -0.5, 0.7), (1.9, 0.6, 1.0))]
# ---- crowns, stretched (unit)
p = Part('spire'); p.spin([(0, 1), (0.016, 0.93), (0.05, 0.86), (0.03, 0.85), (0.22, 0.42), (0.3, 0.4), (0.3, 0.36), (0.36, 0.16), (0.46, 0.14), (0.46, 0.08), (0.5, 0.0)], 8, ['gold', 'gold', 'gold', 'copper', 'gold', 'gold', 'copper', 'stone', 'stone', 'stone'])
p = Part('pyramid'); q = 0.54; [p.face([(0, 0, 1), (a[0] * q, a[1] * q, 0), (b[0] * q, b[1] * q, 0)], 'copper') for a, b in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1)))]; p.ball(0, 0, 0.99, 0.03, 'gold', 6, 4); p.box(-0.55, -0.55, -0.03, 0.55, 0.55, 0.02, 'stone')
p = Part('dome'); p.spin([(0, 1), (0.02, 0.92), (0.07, 0.9), (0.075, 0.76), (0.11, 0.75)] + [(0.46 * math.sin(a), 0.2 + 0.56 * math.cos(a)) for a in (0.3, 0.6, 0.9, 1.2, 1.4, 1.57)] + [(0.5, 0.19), (0.5, 0.0)], 16, ['gold', 'gold', 'warm', 'gold'] + ['copper'] * 6 + ['stone', 'stone'])
p = Part('vault'); n = 14; pts = [(0.5 * math.cos(math.pi * i / n), 0.98 * math.sin(math.pi * i / n)) for i in range(n + 1)]
[p.face([(0.5, pts[i][0], pts[i][1]), (0.5, pts[i + 1][0], pts[i + 1][1]), (-0.5, pts[i + 1][0], pts[i + 1][1]), (-0.5, pts[i][0], pts[i][1])][::-1], 'glass' if i % 7 in (2, 3, 4) else 'copper') for i in range(n)]; [p.face([(s * 0.499, y, z) for y, z in (pts if s > 0 else pts[::-1])], 'glass') for s in (1, -1)]
for k in range(9):
    x = -0.5 + k / 8
    for i in range(n): p.bar((x, pts[i][0] * 1.012, pts[i][1] * 1.012), (x, pts[i + 1][0] * 1.012, pts[i + 1][1] * 1.012), 0.008, 'steel', 3)
[p.bar((s * 0.502, 0.5 * y, 0), (s * 0.502, 0.5 * y, 0.98 * math.sqrt(1 - y * y)), 0.007, 'white', 3) for s in (1, -1) for y in (-0.75, -0.5, -0.25, 0, 0.25, 0.5, 0.75)]
p = Part('gable'); q = 0.54
p.face([(-q, -q, -0.04), (q, -q, -0.04), (q, 0, 1), (-q, 0, 1)], 'slate').face([(q, q, -0.04), (-q, q, -0.04), (-q, 0, 1), (q, 0, 1)], 'slate').face([(0.5, -0.5, 0), (0.5, 0.5, 0), (0.5, 0, 0.96)], 'stone').face([(-0.5, 0.5, 0), (-0.5, -0.5, 0), (-0.5, 0, 0.96)], 'stone')
p = Part('wedge'); p.face([(-0.5, -0.5, 0), (0.5, -0.5, 0), (0.5, 0.5, 1), (-0.5, 0.5, 1)], 'glass').face([(0.5, 0.5, 0), (-0.5, 0.5, 0), (-0.5, 0.5, 1), (0.5, 0.5, 1)], 'steel').face([(0.5, -0.5, 0), (0.5, 0.5, 0), (0.5, 0.5, 1)], 'steel').face([(-0.5, 0.5, 0), (-0.5, -0.5, 0), (-0.5, 0.5, 1)], 'steel')
[p.bar((-0.5 + k / 6, -0.5, 0.005), (-0.5 + k / 6, 0.5, 1.005), 0.008, 'white', 3) for k in range(7)]; [p.bar((-0.5, -0.5 + k / 5, k / 5 + 0.005), (0.5, -0.5 + k / 5, k / 5 + 0.005), 0.007, 'white', 3) for k in range(6)]
p = Part('saucer'); p.spin([(0, 1), (0.012, 0.99), (0.02, 0.52), (0.09, 0.5), (0.16, 0.4), (0.42, 0.33), (0.49, 0.3), (0.5, 0.28), (0.47, 0.2), (0.5, 0.19), (0.44, 0.13), (0.2, 0.0)], 20, ['red', 'white', 'white', 'white', 'concrete', 'white', 'white', 'warm', 'white', 'concrete', 'concrete'])
p = Part('mansard'); [p.face([(a[0] * 0.52, a[1] * 0.52, 0), (b[0] * 0.52, b[1] * 0.52, 0), (b[0] * 0.44, b[1] * 0.44, 1), (a[0] * 0.44, a[1] * 0.44, 1)], 'slate') for a, b in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1)))]; p.face([(-0.44, -0.44, 1), (0.44, -0.44, 1), (0.44, 0.44, 1), (-0.44, 0.44, 1)], 'slate')
for s in (1, -1):
    for k in range(5): x = -0.36 + k * 0.18; p.box(x - 0.045, s * 0.44, 0.12, x + 0.045, s * 0.515, 0.8, 'stone').box(x - 0.03, s * 0.515, 0.2, x + 0.03, s * 0.518, 0.68, 'warm' if k % 2 else 'glass')
# ---- on walls: they stand out towards -y from the wall at y = 0
p = Part('balcony'); p.box(-1.7, -1.35, -0.18, 1.7, 0, 0, 'concrete'); rail(p, -1.65, -1.3, 1.65, -1.3, 0, 1.05); rail(p, -1.65, -1.3, -1.65, 0, 0, 1.05); rail(p, 1.65, -1.3, 1.65, 0, 0, 1.05)
p = Part('loggia'); p.box(-0.5, -1.5, -0.2, 0.5, 0, 0, 'white').box(-0.5, -1.5, 0, 0.5, -1.4, 0.95, 'white').box(-0.5, -1.53, 0.95, 0.5, -1.37, 1.02, 'steel')
p = Part('escape'); p.box(-2.1, -1.25, -0.07, 2.1, -0.08, 0, 'rust'); rail(p, -2.1, -1.25, 2.1, -1.25, 0, 0.95, 'rust', 1.0); rail(p, -2.1, -1.25, -2.1, 0, 0, 0.95, 'rust', 1.2); rail(p, 2.1, -1.25, 2.1, 0, 0, 0.95, 'rust', 1.2)
[p.bar((-1.6, y, 0), (1.5, y, 3.45), 0.05, 'rust') for y in (-1.1, -0.5)]; [p.box(-1.6 + 3.1 * t - 0.12, -1.1, 3.45 * t - 0.03, -1.6 + 3.1 * t + 0.12, -0.5, 3.45 * t, 'rust') for t in [k / 9 for k in range(1, 9)]]
p = Part('blade'); p.box(-0.18, -1.9, 0, 0.18, -0.25, 8.4, 'blue'); [p.box(-0.24, -1.6, z, 0.24, -0.55, z + 1.05, 'warm') for z in (0.5, 2.0, 3.5, 5.0, 6.5)]; p.box(-0.22, -2.0, 8.4, 0.22, -0.15, 8.7, 'red'); [p.bar((0, -0.4, z), (0, 0, z), 0.08, 'steel') for z in (1, 7.4)]
p = Part('awning'); 
for k in range(6): x = -1.8 + k * 0.6; p.face([(x, -1.3, -0.75), (x + 0.6, -1.3, -0.75), (x + 0.6, 0, 0), (x, 0, 0)], 'awning' if k % 2 else 'white').face([(x, -1.3, -1.0), (x + 0.6, -1.3, -1.0), (x + 0.6, -1.3, -0.75), (x, -1.3, -0.75)], 'awning' if k % 2 else 'white')
p = Part('clock'); g = bmesh.ops.create_cone(p.bm, cap_ends=True, segments=20, radius1=1.7, radius2=1.7, depth=0.24, matrix=Matrix.Translation((0, -0.12, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'X')); p.paint(g['verts'], 'gold'); g = bmesh.ops.create_cone(p.bm, cap_ends=True, segments=20, radius1=1.45, radius2=1.45, depth=0.1, matrix=Matrix.Translation((0, -0.24, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'X')); p.paint(g['verts'], 'warm')
p.bar((0, -0.33, 0), (0.75, -0.33, 0.5), 0.07, 'steel').bar((0, -0.33, 0), (-0.25, -0.33, 1.2), 0.05, 'steel'); [p.box(1.25 * math.sin(a) - 0.06, -0.32, 1.25 * math.cos(a) - 0.06, 1.25 * math.sin(a) + 0.06, -0.28, 1.25 * math.cos(a) + 0.06, 'steel') for a in [k * math.pi / 6 for k in range(12)]]
p = Part('column'); p.box(-0.6, -0.6, 0, 0.6, 0.6, 0.35, 'stone').spin([(0.42, 7.3), (0.42, 7.1), (0.5, 0.55), (0.56, 0.35)], 12, 'stone').box(-0.62, -0.62, 7.3, 0.62, 0.62, 7.6, 'stone')
p = Part('pediment'); p.box(-0.5, -0.5, 0, 0.5, 0.5, 0.16, 'stone').face([(-0.5, -0.5, 0.16), (0.5, -0.5, 0.16), (0, -0.5, 1)], 'stone').face([(-0.53, -0.54, 0.16), (-0.53, 0.5, 0.16), (0, 0.5, 1.05), (0, -0.54, 1.05)], 'stone').face([(0.53, 0.5, 0.16), (0.53, -0.54, 0.16), (0, -0.54, 1.05), (0, 0.5, 1.05)], 'stone')
p = Part('canopy'); p.box(-4.2, -6, 4.0, 4.2, 0, 4.4, 'white', 0.05).box(-4.25, -6.05, 4.1, 4.25, -6, 4.32, 'red'); [p.cone(x, -5.5, 0, 4.0, 0.18, 0.18, 8, 'steel') for x in (-3.8, 3.8)]; [p.box(x - 0.6, -4.6, 3.96, x + 0.6, -1.4, 4.0, 'warm') for x in (-2, 2)]
p = Part('podium'); p.box(-0.5, -0.5, 0, 0.5, 0.5, 1, 'stone')
p = Part('steps'); [p.box(-3.4, -0.4 * (4 - k), 0, 3.4, 0, 0.18 * (k + 1), 'stone') for k in range(4)]
for name, words, px, col in (('mercy', 'ST. MERCY', 0.24, 'blue'), ('school', 'SCHOOL', 0.2, 'steel'), ('central', 'CENTRAL', 0.32, 'gold'), ('opera', 'OPERA', 0.3, 'gold')): p = Part(name); w = text(p, words, px, 'warm' if name == 'mercy' else col, -0.12, 0.12); name != 'opera' and p.box(-w / 2 - 0.35, -0.12, -0.2, w / 2 + 0.35, 0, 7 * px + 0.45, dict(mercy='blue', school='white', central='steel')[name])

# ---- the edge of the town: roofs, yards, farms, harbour
def gable(name, tile, wall='white', over=0.54):
    p = Part(name); q = over; p.face([(-q, -q, -0.08), (q, -q, -0.08), (q, 0, 1), (-q, 0, 1)], tile).face([(q, q, -0.08), (-q, q, -0.08), (-q, 0, 1), (q, 0, 1)], tile)
    p.face([(q, -q, -0.08), (-q, -q, -0.08), (-q, 0, 0.92), (q, 0, 0.92)], 'wood').face([(-q, q, -0.08), (q, q, -0.08), (q, 0, 0.92), (-q, 0, 0.92)], 'wood'); p.face([(0.5, -0.5, 0), (0.5, 0.5, 0), (0.5, 0, 0.94)], wall).face([(-0.5, 0.5, 0), (-0.5, -0.5, 0), (-0.5, 0, 0.94)], wall)
gable('tiled', 'brick'); gable('dark', 'slate'); gable('barnroof', 'steel', 'barn')
p = Part('hip'); q = 0.54; R = 0.2; A, B, D, E_ = (-q, -q, -0.05), (q, -q, -0.05), (q, q, -0.05), (-q, q, -0.05); r0, r1 = (-R, 0, 1), (R, 0, 1); p.face([A, B, r1, r0], 'brick').face([D, E_, r0, r1], 'brick').face([B, D, r1], 'brick').face([E_, A, r0], 'brick').face([A, E_, D, B], 'wood')
p = Part('chimney'); p.box(-0.35, -0.35, -1.2, 0.35, 0.35, 1.5, 'brick').box(-0.42, -0.42, 1.5, 0.42, 0.42, 1.65, 'stone')
p = Part('door'); p.box(-0.62, -0.1, 0, 0.62, 0, 2.35, 'white').box(-0.48, -0.13, 0.1, 0.48, -0.1, 2.2, 'awning').box(-0.9, -1.0, 0, 0.9, 0, 0.14, 'stone').face([(-1.0, -1.05, 2.45), (1.0, -1.05, 2.45), (1.0, 0, 2.95), (-1.0, 0, 2.95)], 'slate').face([(1.0, -1.05, 2.45), (-1.0, -1.05, 2.45), (-1.0, 0, 2.4), (1.0, 0, 2.4)], 'white')
p = Part('porch'); p.box(-0.5, -2.2, 0, 0.5, 0, 0.25, 'wood').face([(-0.52, -2.4, 2.6), (0.52, -2.4, 2.6), (0.52, 0, 3.3), (-0.52, 0, 3.3)], 'slate').face([(0.52, -2.4, 2.55), (-0.52, -2.4, 2.55), (-0.52, 0, 3.2), (0.52, 0, 3.2)], 'white').box(-0.51, -2.4, 2.4, 0.51, -2.25, 2.6, 'white'); [p.box(x - 0.012, -2.25, 0.25, x + 0.012, -2.1, 2.45, 'white') for x in (-0.48, -0.17, 0.17, 0.48)]; p.box(-0.5, -2.2, 0.85, 0.5, -2.14, 0.95, 'white')
p = Part('gate'); p.box(-1.4, -0.06, 0.05, 1.4, 0, 2.3, 'white'); [p.box(-1.3, -0.08, z, 1.3, -0.06, z + 0.05, 'concrete') for z in (0.6, 1.15, 1.7)]
p = Part('fence'); p.box(-0.5, -0.02, 0.15, 0.5, 0.02, 0.95, 'white')
p = Part('fence_posts'); p.box(-0.5, -0.05, 0, -0.485, 0.05, 1.1, 'white').box(-0.008, -0.05, 0, 0.008, 0.05, 1.1, 'white')
p = Part('boards'); p.box(-0.5, -0.03, 0.05, 0.5, 0.03, 1.7, 'wood')
p = Part('boards_posts'); p.box(-0.5, -0.07, 0, -0.485, 0.07, 1.8, 'wood').box(-0.008, -0.07, 0, 0.008, 0.07, 1.8, 'wood')
p = Part('shed'); p.box(-1.4, -1.1, 0, 1.4, 1.1, 1.9, 'wood').box(-0.45, -1.14, 0, 0.45, -1.1, 1.7, 'white').face([(-1.6, -1.35, 1.8), (1.6, -1.35, 1.8), (1.6, 0, 2.6), (-1.6, 0, 2.6)], 'slate').face([(1.6, 1.35, 1.8), (-1.6, 1.35, 1.8), (-1.6, 0, 2.6), (1.6, 0, 2.6)], 'slate').face([(1.4, -1.1, 1.9), (1.4, 1.1, 1.9), (1.4, 0, 2.55)], 'wood').face([(-1.4, 1.1, 1.9), (-1.4, -1.1, 1.9), (-1.4, 0, 2.55)], 'wood')
p = Part('pool'); p.box(-2.8, -1.7, 0, 2.8, 1.7, 0.12, 'stone').box(-2.4, -1.3, 0.12, 2.4, 1.3, 0.14, 'water').box(2.5, -0.25, 0.12, 3.2, 0.25, 0.45, 'white').box(-2.0, 2.2, 0.1, -0.2, 2.9, 0.4, 'white').box(0.4, 2.2, 0.1, 2.2, 2.9, 0.4, 'white')
p = Part('swing'); [p.bar((x, y, 0), (x, 0, 2.2), 0.05, 'barn') for x in (-1.5, 1.5) for y in (-0.8, 0.8)]; p.bar((-1.6, 0, 2.2), (1.6, 0, 2.2), 0.06, 'barn'); [p.bar((x, 0, 0.5), (x, 0, 2.2), 0.015, 'steel', 3) for x in (-0.95, -0.55, 0.55, 0.95)]; [p.box(x - 0.25, -0.12, 0.45, x + 0.25, 0.12, 0.5, 'wood') for x in (-0.75, 0.75)]
for name, col in (('car_a', 'white'), ('car_b', 'barn'), ('car_c', 'steel')): p = Part(name); p.box(-0.88, -2.1, 0.35, 0.88, 2.1, 0.92, col, 0.1).box(-0.76, -1.0, 0.92, 0.76, 1.3, 1.42, 'glass', 0.12); [p.box(x - 0.1, y - 0.32, 0, x + 0.1, y + 0.32, 0.62, 'steel') for x in (-0.82, 0.82) for y in (-1.35, 1.35)]
p = Part('glasshouse'); p.box(-1.6, -3.5, 0, 1.6, 3.5, 1.7, 'glass').face([(-1.65, -3.5, 1.7), (-1.65, 3.5, 1.7), (0, 3.5, 2.6), (0, -3.5, 2.6)][::-1], 'glass').face([(1.65, 3.5, 1.7), (1.65, -3.5, 1.7), (0, -3.5, 2.6), (0, 3.5, 2.6)][::-1], 'glass'); [p.bar((x, y, 0), (x, y, 1.7), 0.05, 'white', 3) for x in (-1.6, 1.6) for y in (-3.5, -1.75, 0, 1.75, 3.5)]
p = Part('barndoor'); p.box(-2.0, -0.1, 0, 2.0, 0, 3.8, 'white').box(-1.8, -0.14, 0.15, -0.06, -0.1, 3.6, 'barn').box(0.06, -0.14, 0.15, 1.8, -0.1, 3.6, 'barn'); [p.bar((a, -0.16, 0.2), (b, -0.16, 3.5), 0.07, 'white') for a, b in ((-1.75, -0.1), (0.1, 1.75))]
p = Part('silo'); p.spin([(0, 1.12), (0.3, 1.09), (0.52, 1.0), (0.5, 0.99), (0.5, 0)], 14, ['white', 'white', 'steel', 'concrete']); [p.cone(0, 0, z, z + 0.008, 0.508, 0.508, 14, 'steel', caps=False) for z in (0.2, 0.4, 0.6, 0.8)]
p = Part('bigtank'); p.spin([(0, 8.8), (1.2, 8.6), (4.2, 7.0), (4.9, 5.4), (4.9, 3.2), (4.0, 1.4), (1.6, 0)], 16, ['white', 'white', 'white', 'barn', 'white', 'white']); [p.bar((3.8 * math.cos(a), 3.8 * math.sin(a), 2.0), (4.6 * math.cos(a), 4.6 * math.sin(a), -21), 0.22, 'white') for a in [math.pi / 4 + k * math.pi / 2 for k in range(4)]]; p.ball(0, 0, 9, 0.25, 'red', 6, 4)
p = Part('pumps'); p.box(-8, -4.2, 4.6, 8, 4.2, 5.3, 'white', 0.05).box(-8.06, -4.26, 4.75, 8.06, 4.26, 5.05, 'red'); [p.box(x - 1.5, y - 0.5, 0, x + 1.5, y + 0.5, 0.18, 'stone').box(x - 0.18, y - 0.18, 0, x + 0.18, y + 0.18, 4.6, 'white').box(x + 0.5, y - 0.3, 0.18, x + 1.1, y + 0.3, 1.75, 'barn').box(x + 0.55, y - 0.32, 1.1, x + 1.05, y + 0.32, 1.6, 'warm') for x in (-5, 4) for y in (0,)]; [p.box(x - 0.7, -3.2, 4.56, x + 0.7, -2.6, 4.6, 'warm').box(x - 0.7, 2.6, 4.56, x + 0.7, 3.2, 4.6, 'warm') for x in (-5, 0, 5)]
p = Part('price'); p.box(-0.12, -0.12, 0, 0.12, 0.12, 4.5, 'steel').box(-1.2, -0.2, 4.5, 1.2, 0.2, 7.6, 'red').box(-1.0, -0.24, 4.7, 1.0, 0.24, 5.5, 'warm').box(-1.0, -0.24, 5.8, 1.0, 0.24, 6.3, 'white')
p = Part('crane'); [p.box(x - 0.5, y - 0.5, 0, x + 0.5, y + 0.5, 22, 'yellow') for x in (-5, 5) for y in (-6, 6)]; [p.box(x - 0.4, -6, 21, x + 0.4, 6, 22.4, 'yellow') for x in (-5, 5)]; [p.box(-5, y - 0.4, 21, 5, y + 0.4, 22.4, 'yellow') for y in (-6, 6)]; [p.box(-5, y - 0.3, 9, 5, y + 0.3, 9.8, 'yellow') for y in (-6, 6)]
[p.box(x - 0.35, -34, 24, x + 0.35, 14, 25.4, 'yellow') for x in (-2.2, 2.2)]; [p.box(-2.2, y - 0.2, 24.2, 2.2, y + 0.2, 25, 'yellow') for y in range(-34, 15, 6)]; [p.box(x - 0.35, -0.5, 22, x + 0.35, 0.5, 36, 'yellow') for x in (-2.2, 2.2)]; [p.bar((x, 0, 36), (x, y, 25), 0.12, 'steel') for x in (-2.2, 2.2) for y in (-32, -17, 13)]; p.box(-2.6, 6, 25.4, 2.6, 13, 28.6, 'white').box(-1.3, -21, 22.6, 1.3, -18, 24, 'steel').box(-1.5, -20.7, 10, 1.5, -18.3, 12.6, 'blue'); [p.bar((x, -19.5, 12.6), (x, -19.5, 22.6), 0.05, 'steel', 3) for x in (-1, 1)]; p.ball(0, 0, 36.4, 0.35, 'red', 6, 4)
for name, col in (('box_a', 'barn'), ('box_b', 'water'), ('box_c', 'yellow'), ('box_d', 'copper')): p = Part(name); p.box(-6.1, -1.22, 0, 6.1, 1.22, 2.59, col); [p.box(-6.0 + k * 1.0, -1.26, 0.15, -5.6 + k * 1.0, 1.26, 2.45, col) for k in range(12)]
p = Part('bollards'); [p.box(-0.5, -0.1, 0.2, 0.5, 0.1, 0.6, 'steel') for _ in (0,)]; [p.cone(x, -0.3, 0, 0.6, 0.18, 0.24, 8, 'steel') for x in (-0.45, 0, 0.45)]
p = Part('hangar'); p.box(-2.6, -0.1, 0, 2.6, 0, 4.6, 'steel'); [p.box(-2.5, -0.14, z, 2.5, -0.1, z + 0.12, 'concrete') for z in (0.6, 1.4, 2.2, 3.0, 3.8)]; p.box(-0.5, -0.5, 4.9, 0.5, 0, 5.2, 'warm')

# (red, blue and warm shine at night: for signs and lamps only)
# ---- furniture: plain, few triangles, seen in rooms that lie open; back to the wall at y = 0, looking towards -y
def legs(p, x, y0, y1, z, col, r=0.05): [p.box(a - r, b - r, 0, a + r, b + r, z, col) for a in (-x, x) for b in (y0, y1)]
p = Part('desk'); p.box(-0.8, -0.75, 0.7, 0.8, 0, 0.76, 'wood').box(-0.8, -0.7, 0, -0.74, 0, 0.7, 'white').box(0.3, -0.7, 0, 0.8, 0, 0.7, 'white').box(-0.32, -0.3, 0.85, 0.32, -0.25, 1.25, 'steel').box(-0.05, -0.28, 0.76, 0.05, -0.2, 0.9, 'steel').box(-0.27, -1.35, 0.42, 0.27, -0.85, 0.5, 'copper').box(-0.27, -1.4, 0.5, 0.27, -1.33, 1.05, 'copper').box(-0.04, -1.13, 0, 0.04, -1.07, 0.42, 'steel')
p = Part('bed'); p.box(-0.8, -2.05, 0.12, 0.8, 0, 0.4, 'wood').box(-0.78, -2.0, 0.4, 0.78, -0.05, 0.58, 'white').box(-0.8, -2.03, 0.5, 0.8, -0.7, 0.64, 'brick').box(-0.65, -0.55, 0.58, 0.65, -0.12, 0.7, 'white').box(-0.85, -0.06, 0, 0.85, 0, 1.0, 'wood')
p = Part('sofa'); p.box(-1.0, -0.85, 0.12, 1.0, 0, 0.42, 'copper').box(-1.0, -0.25, 0.42, 1.0, 0, 0.88, 'copper').box(-1.15, -0.85, 0.1, -0.95, 0, 0.62, 'copper').box(0.95, -0.85, 0.1, 1.15, 0, 0.62, 'copper').box(-0.5, -1.9, 0.32, 0.5, -1.35, 0.38, 'wood'); [p.box(x - 0.03, -1.65, 0, x + 0.03, -1.6, 0.32, 'steel') for x in (-0.4, 0.4)]
p = Part('shelf'); p.box(-0.9, -0.35, 0, -0.85, 0, 2.1, 'wood').box(0.85, -0.35, 0, 0.9, 0, 2.1, 'wood'); [p.box(-0.85, -0.35, z, 0.85, 0, z + 0.05, 'wood') for z in (0.05, 0.6, 1.1, 1.6, 2.05)]; [p.box(x, -0.3, z, x + w, -0.05, z + h, c) for x, z, w, h, c in ((-0.8, 0.65, 0.5, 0.34, 'brick'), (-0.1, 0.65, 0.7, 0.3, 'copper'), (-0.7, 1.15, 0.8, 0.36, 'yellow'), (0.3, 1.15, 0.3, 0.3, 'awning'), (-0.5, 1.65, 0.9, 0.32, 'white'), (-0.8, 0.12, 0.6, 0.36, 'concrete'))]
p = Part('table'); p.box(-0.75, -1.3, 0.7, 0.75, -0.4, 0.76, 'wood'); legs(p, 0.68, -1.22, -0.48, 0.7, 'wood'); [p.box(x - 0.2, y - 0.2, 0.42, x + 0.2, y + 0.2, 0.47, 'brick').box(x - 0.2, y + (0.17 if y > -0.8 else -0.2), 0.47, x + 0.2, y + (0.2 if y > -0.8 else -0.17), 0.95, 'brick').box(x - 0.03, y - 0.03, 0, x + 0.03, y + 0.03, 0.42, 'steel') for x in (-0.4, 0.4) for y in (-0.1, -1.6)]
p = Part('kitchen'); p.box(-1.2, -0.6, 0, 1.2, 0, 0.86, 'white').box(-1.22, -0.62, 0.86, 1.22, 0, 0.9, 'stone').box(-1.2, -0.35, 1.45, 0.4, 0, 2.1, 'white').box(0.62, -0.62, 0.9, 1.2, 0, 2.05, 'steel').box(-0.7, -0.5, 0.9, -0.2, -0.12, 0.92, 'steel')
p = Part('lamp'); p.box(-0.55, -0.12, -0.42, 0.55, 0.12, -0.34, 'warm').bar((0, 0, -0.34), (0, 0, 0), 0.02, 'steel', 3)

out = []; total = 0; picture = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv else None
for name, p in parts.items():
    bmesh.ops.triangulate(p.bm, faces=p.bm.faces[:]); bmesh.ops.remove_doubles(p.bm, verts=p.bm.verts[:], dist=1e-5); bmesh.ops.dissolve_degenerate(p.bm, dist=1e-6, edges=p.bm.edges[:]); bmesh.ops.triangulate(p.bm, faces=p.bm.faces[:]); p.bm.verts.index_update()
    v = [(w.co.x, w.co.z, -w.co.y) for w in p.bm.verts]; big = max(abs(c) for q in v for c in q); b = struct.pack('<fHH', big, len(v), len(p.bm.faces)) + b''.join(struct.pack('<3h', *(round(c / big * 32767) for c in q)) for q in v)
    b += b''.join(struct.pack('<3HB', *(l.vert.index for l in f.loops), f[p.lay]) for f in p.bm.faces); total += len(p.bm.faces); out.append((name, base64.b64encode(b).decode(), len(p.bm.faces))); print(f'{name:10} {len(v):5} points {len(p.bm.faces):5} triangles')
here = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../godot/core/City/KitData.cs')
with open(here, 'w') as f:
    f.write('namespace Deepmaw.Core;\n\n/// <summary>Made by tools/port/city_kit.py (Blender); do not edit. Each part: name and its points and triangles, read by Kit.</summary>\ninternal static class KitData\n{\n    public static readonly (string Name, string Data)[] All =\n    {\n')
    for n, d, _ in out: f.write(f'        ("{n}", "{d}"),\n')
    f.write('    };\n}\n')
print('all', total, 'triangles,', os.path.getsize(here) // 1024, 'KB')
