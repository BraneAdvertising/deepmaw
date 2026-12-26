#!/usr/bin/env python3
"""Sculpts pieces for the maker (own work, nothing taken from anywhere): a head or a paw is a field of rounded lumps that flow together, with furrows cut in, meshed at three levels, normals from the fine field.
sculpt.py <out folder>. File: 'PCE1', then for each of three levels: points, triangles (uint16 each); per point 3 x uint16 place in the box, 2 x int8 octahedral normal, uint8 what (0 coat, 1 dark: nose, lips, rims, 2 pale, 3 claw), uint8 hollow (how deep in a furrow); triangles 3 x uint16; before that the box as 6 float32."""
import sys, struct, numpy as np

def smin(a, b, k): h = np.maximum(k - np.abs(a - b), 0) / k; return np.minimum(a, b) - h * h * k * 0.25
def smax(a, b, k): return -smin(-a, -b, k)
def ell(p, c, r): q = (p - np.array(c, np.float32)) / np.array(r, np.float32); l = np.linalg.norm(q, axis=-1); g = np.linalg.norm(q / np.array(r, np.float32), axis=-1); return l * (l - 1) / np.maximum(g, 1e-6)
def cap(p, a, b, ra, rb, wide=(1, 1, 1)):
    w = np.array(wide, np.float32); a, b = np.array(a, np.float32) / w, np.array(b, np.float32) / w; q = p / w; d = b - a; t = np.clip(((q - a) @ d) / max(d @ d, 1e-12), 0, 1); return (np.linalg.norm(q - a - t[..., None] * d, axis=-1) - (ra + (rb - ra) * t)) * w.min()
def line(p, pts, r): 
    o = None
    for i in range(len(pts) - 1): d = cap(p, pts[i], pts[i + 1], r[i], r[i + 1]); o = d if o is None else np.minimum(o, d)
    return o
def both(p): q = p.copy(); q[..., 0] = np.abs(q[..., 0]); return q
def noise(p, f):
    q = p * f; i = np.floor(q).astype(np.int64); t = q - i; t = t * t * (3 - 2 * t); o = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                h = ((i[..., 0] + dx) * 374761393 + (i[..., 1] + dy) * 668265263 + (i[..., 2] + dz) * 2147483647) & 0xffffffff; h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff; o = o + ((h & 0xffff) / 65535.0) * (t[..., 0] if dx else 1 - t[..., 0]) * (t[..., 1] if dy else 1 - t[..., 1]) * (t[..., 2] if dz else 1 - t[..., 2])
    return o - 0.5

def dog(p):
    """In the numbers of the dog's card: z ahead, y up."""
    s = both(p); d = ell(p, (0, .738, .482), (.064, .066, .080)); d = smin(d, cap(p, (0, .715, .452), (0, .665, .395), .062, .060), .03); d = smin(d, ell(s, (.044, .704, .515), (.031, .036, .046)), .03); d = smin(d, cap(p, (0, .716, .55), (0, .706, .664), .036, .0265, (1.02, .92, 1)), .026)
    d = smin(d, ell(s, (.0185, .688, .636), (.0165, .0215, .040)), .012); d = smin(d, cap(p, (0, .674, .53), (0, .666, .642), .027, .0165, (1.1, .85, 1)), .010); d = smin(d, ell(s, (.027, .775, .553), (.019, .0105, .020)), .016); d = smin(d, cap(p, (0, .742, .545), (0, .728, .665), .015, .012), .016)
    d = smax(d, -cap(p, (0, .802, .515), (0, .768, .572), .004, .006), .016); d = smax(d, -line(s, [(.030, .6835, .560), (.0345, .6795, .592), (.0275, .6800, .640), (.012, .6835, .674), (0, .6875, .680)], [.0014, .0022, .0024, .0022, .0020]), .004)
    d = smax(d, -ell(s, (.0355, .7515, .5665), (.0135, .0115, .0135)), .007); d = smin(d, line(s, [(.0475, .7500, .5510), (.0400, .7615, .5605), (.0300, .7620, .5690), (.0225, .7520, .5710)], [.0030, .0042, .0042, .0028]), .005); d = smin(d, line(s, [(.0475, .7490, .5515), (.0400, .7415, .5620), (.0300, .7430, .5695), (.0220, .7505, .5710)], [.0026, .0034, .0034, .0026]), .005)
    nose = smin(ell(p, (0, .7235, .6800), (.0165, .0125, .0125)), ell(s, (.0085, .7175, .6830), (.0080, .0085, .0100)), .006); d = smin(d, nose, .003); nostril = line(s, [(.0065, .7205, .6955), (.0125, .7180, .6900)], [.0030, .0022]); d = smax(d, -nostril, .002); d = smax(d, -cap(p, (0, .716, .6955), (0, .690, .684), .0013, .0015), .003)
    d = d + 0.0012 * noise(p * np.array([1, 1, .45]), 95) * np.clip((.60 - p[..., 2]) / .06, 0, 1) + 0.0 * noise(p, 210) * (p[..., 2] < .67); lip = line(s, [(.030, .6835, .560), (.0345, .6795, .592), (.0275, .6800, .640), (.012, .6835, .674), (0, .6875, .680)], [0, 0, 0, 0, 0]); eye = np.linalg.norm(s - np.array([.0345, .7515, .5610]), axis=-1)
    what = np.where((nose < .0025) | (lip < .0042) | (eye < .0165), 1, 0); return d, what
def lion(p):
    """In the numbers of the cat's card, which the lion's bends: what lies before the eyes becomes half as long again."""
    s = both(p); d = ell(p, (0, .287, .243), (.043, .041, .046)); d = smin(d, cap(p, (0, .268, .225), (0, .255, .200), .042, .040), .02); d = smin(d, ell(s, (.0295, .264, .260), (.0205, .0235, .0255)), .016); d = smin(d, cap(p, (0, .2990, .268), (0, .2855, .3085), .0170, .0125, (1.28, .85, 1)), .013); d = smin(d, ell(s, (.0118, .2655, .3010), (.0148, .0132, .0135)), .010)
    d = smin(d, cap(p, (0, .2500, .255), (0, .2485, .294), .0225, .0150, (1.2, .85, 1)), .008); d = smin(d, ell(s, (.0215, .3045, .272), (.0130, .0060, .0120)), .009); d = smin(d, ell(p, (0, .2475, .3000), (.0130, .0085, .0095)), .008); d = smax(d, -cap(p, (0, .3265, .262), (0, .3070, .286), .002, .003), .010)
    mouth = line(s, [(0, .2700, .3190), (0, .2592, .3185), (.0100, .2540, .3125), (.0205, .2535, .2990), (.0262, .2565, .2850)], [0, 0, 0, 0, 0]); d = smax(d, .0011 - mouth, .0025)
    d = smax(d, -ell(s, (.0218, .2925, .2865), (.0078, .0062, .0075)), .004); d = smin(d, line(s, [(.0290, .2945, .2780), (.0235, .2990, .2838), (.0170, .2972, .2882), (.0132, .2895, .2900)], [.0015, .0024, .0023, .0014]), .003); d = smin(d, line(s, [(.0290, .2940, .2785), (.0235, .2872, .2850), (.0175, .2868, .2885), (.0132, .2890, .2900)], [.0013, .0018, .0018, .0014]), .003)
    nose = smin(ell(p, (0, .2810, .3165), (.0112, .0050, .0052)), cap(p, (0, .2790, .3180), (0, .2720, .3190), .0050, .0016), .003); d = smin(d, nose, .0015); d = smax(d, -line(s, [(.0045, .2785, .3222), (.0082, .2800, .3190)], [.0014, .0011]), .001)
    pit = np.linalg.norm(((s[..., 1:] * np.array([1, 1])) % .0048) - .0024, axis=-1); pad = ell(s, (.0125, .2650, .3085), (.0120, .0085, .0110)); d = d + np.where(pad < 0, .0 * np.clip(1 - pit / .0011, 0, 1), 0) + .0006 * noise(p * np.array([1, 1, .5]), 90) * np.clip((.285 - p[..., 2]) / .03, 0, 1)
    eye = np.linalg.norm(s - np.array([.0212, .2925, .2832]), axis=-1); what = np.where((nose < .0012) | (mouth < .0021) | (eye < .0092), 1, np.where((pad < .003) | (ell(p, (0, .2430, .3), (.013, .011, .016)) < .002) | ((eye < .0125) & (p[..., 1] < .2905)), 2, 0)); return d, what
def paw(p):
    """A paw one unit long: heel at z -0.4, toes to 0.6, half as wide on each side as 0.36, the ankle above. The inside is at x < 0."""
    d = cap(p, (0, .62, -.16), (0, .26, -.10), .20, .215, (1, 1, .95)); d = smin(d, ell(p, (0, .17, .04), (.31, .17, .33)), .16)
    for x, z, r in ((-.235, .27, .105), (-.085, .39, .118), (.085, .39, .118), (.235, .27, .105)):
        t = cap(p, (x * .72, .24, z - .20), (x, .205, z), .095, r); t = smin(t, ell(p, (x * 1.03, .10, z + .085), (r * .92, .10, .115)), .05); d = smin(d, t, .028); d = smin(d, ell(p, (x * 1.03, .035, z + .06), (r * .7, .04, .085)), .015)
        d = smin(d, cap(p, (x * 1.05, .125, z + .17), (x * 1.08, .055, z + .265), .026, .008), .008)
    d = smin(d, ell(p, (0, .035, .02), (.17, .045, .15)), .02); d = d + .012 * noise(p * np.array([1, .5, 1]), 11) * (p[..., 1] > .2); d = smax(d, -p[..., 1] - .004, .01)
    claw = np.min([cap(p, (x * 1.05, .125, z + .17), (x * 1.08, .055, z + .265), .026, .008) for x, z in ((-.235, .27), (-.085, .39), (.085, .39), (.235, .27))], axis=0); return d, np.where(claw < .006, 3, np.where(p[..., 1] < .03, 1, 0))

def mesh(f, lo, hi, n, fine):
    lo, hi = np.array(lo, np.float32), np.array(hi, np.float32); h = (hi - lo).max() / n; m = np.ceil((hi - lo) / h).astype(int) + 1; ax = [lo[i] + h * np.arange(m[i]) for i in range(3)]; g = np.stack(np.meshgrid(*ax, indexing='ij'), -1).astype(np.float32); d = f(g)[0]; s = d < 0; cid = -np.ones(np.array(d.shape) - 1, int)
    c = [s[(slice(x, x - 1 or None)), (slice(y, y - 1 or None)), (slice(z, z - 1 or None))] for x in (0, 1) for y in (0, 1) for z in (0, 1)]; tot = sum(k.astype(int) for k in c); on = (tot > 0) & (tot < 8); cid[on] = np.arange(on.sum()); at = lo + (np.argwhere(on) + .5) * h; e = h * .02 if fine is None else fine
    def grad(q, e): return np.stack([f(q + np.eye(3, dtype=np.float32)[i] * e)[0] - f(q - np.eye(3, dtype=np.float32)[i] * e)[0] for i in range(3)], -1) / (2 * e)
    own = at.copy()
    for _ in range(6): v = f(at)[0]; q = grad(at, h * .3); at = at - q * (v / np.maximum((q * q).sum(-1), .05))[:, None] * .8; at = own + np.clip(at - own, -h * .85, h * .85)
    tri = []
    for a in range(3):
        b1, b2 = (a + 1) % 3, (a + 2) % 3; sl0 = [slice(None)] * 3; sl1 = [slice(None)] * 3; sl0[a] = slice(0, -1); sl1[a] = slice(1, None); cross = s[tuple(sl0)] != s[tuple(sl1)]
        for ix in np.argwhere(cross):
            if ix[b1] == 0 or ix[b2] == 0 or ix[b1] >= m[b1] - 1 or ix[b2] >= m[b2] - 1: continue
            k = [];
            for u, v in ((0, 0), (1, 0), (1, 1), (0, 1)): j = ix.copy(); j[b1] -= u; j[b2] -= v; k.append(cid[tuple(j)])
            if s[tuple(ix)]: k = k[::-1]
            if np.linalg.norm(at[k[0]] - at[k[2]]) < np.linalg.norm(at[k[1]] - at[k[3]]): tri += [(k[0], k[1], k[2]), (k[0], k[2], k[3])]
            else: tri += [(k[1], k[2], k[3]), (k[1], k[3], k[0])]
    nn = grad(at, e); nn /= np.maximum(np.linalg.norm(nn, axis=-1, keepdims=True), 1e-6); hollow = np.clip((f(at + nn * h * 2.2)[0] / (h * 2.2)), 0, 1); return at, np.array(tri), nn, f(at)[1], np.clip((1 - hollow) * 1.6, 0, 1)

def write(name, f, lo, hi, levels, fine):
    out = b'PCE1' + struct.pack('<6f', *lo, *hi); lo_, hi_ = np.array(lo), np.array(hi); told = []
    for n in levels:
        at, tri, nn, what, hol = mesh(f, lo, hi, n, fine); q = np.clip((at - lo_) / (hi_ - lo_), 0, 1) * 65535; o = nn / np.abs(nn).sum(-1, keepdims=True); x, z = o[:, 0].copy(), o[:, 2].copy(); dn = o[:, 1] < 0; sx, sz = np.where(x < 0, -1, 1), np.where(z < 0, -1, 1); x2, z2 = np.where(dn, (1 - np.abs(z)) * sx, x), np.where(dn, (1 - np.abs(x)) * sz, z)
        out += struct.pack('<HH', len(at), len(tri)); rec = np.zeros(len(at), dtype=[('p', '<u2', 3), ('n', 'i1', 2), ('w', 'u1'), ('h', 'u1')]); rec['p'] = q.round(); rec['n'] = np.stack([x2, z2], -1) * 127; rec['w'] = what; rec['h'] = (hol * 255).astype(int); out += rec.tobytes() + tri.astype('<u2').tobytes(); told.append(len(tri))
    open(sys.argv[1] + '/' + name + '.piece', 'wb').write(out); print(name, len(out), 'bytes, triangles', told)

if __name__ == '__main__':
    write('dog head', dog, (-.095, .595, .365), (.095, .835, .715), (46, 23, 12), .0030); write('lion head', lion, (-.058, .205, .165), (.058, .345, .335), (38, 19, 10), .0019); write('paw', paw, (-.42, -.03, -.46), (.42, .86, .72), (17, 9, 6), .03)
