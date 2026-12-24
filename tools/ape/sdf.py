"""Sculpting by blended volumes: signed distance fields on a voxel grid, each primitive evaluated only in its own box. Frame of the kaiju pack: metres, +Y up, +Z forward, +X the character's left.
The body is mirrored: primitives are given for x >= 0 and the field is evaluated at |x|."""
import numpy as np
from skimage import measure

def unit(v): v = np.asarray(v, float); return v / (np.linalg.norm(v) + 1e-12)
def frame(z, up=(0, 1, 0)):
    """orthonormal axes (x, y, z) with z along the given direction"""
    z = unit(z); up = np.asarray(up, float); x = np.cross(up, z)
    if np.linalg.norm(x) < 1e-4: x = np.cross((0, 0, 1), z)
    x = unit(x); return np.stack([x, np.cross(z, x), z])

class Field:
    def __init__(s, lo, hi, h, mirror=True, far=0.35):
        s.lo = np.array(lo, float); s.h = h; s.mirror = mirror; hi = np.array(hi, float)
        if mirror: s.lo[0] = -3 * h
        s.n = np.ceil((hi - s.lo) / h).astype(int) + 1; s.d = np.full(s.n, far, np.float32); s.far = far
        s.ax = [s.lo[i] + h * np.arange(s.n[i]) for i in range(3)]
    def box(s, lo, hi):
        a = np.clip(np.floor((np.asarray(lo) - s.lo) / s.h).astype(int), 0, s.n); b = np.clip(np.ceil((np.asarray(hi) - s.lo) / s.h).astype(int) + 1, 0, s.n)
        if np.any(b <= a): return None, None
        sl = tuple(slice(a[i], b[i]) for i in range(3)); X = np.abs(s.ax[0][sl[0]]) if s.mirror else s.ax[0][sl[0]]
        return sl, np.stack(np.meshgrid(X, s.ax[1][sl[1]], s.ax[2][sl[2]], indexing='ij'), -1).astype(np.float32)
    def put(s, dist, lo, hi, k, op='u'):
        m = 2.5 * k + 0.03; sl, p = s.box(np.asarray(lo) - m, np.asarray(hi) + m)
        if sl is None: return s
        d = dist(p).astype(np.float32); a = s.d[sl]
        if op == 'u': q = np.maximum(k - np.abs(a - d), 0) / k if k > 0 else 0; r = np.minimum(a, d) - q * q * q * k / 6 if k > 0 else np.minimum(a, d)
        else: q = np.maximum(k - np.abs(-a - d), 0) / k if k > 0 else 0; r = np.maximum(a, -d) + (q * q * q * k / 6 if k > 0 else 0)
        s.d[sl] = r; return s
    # ---- primitives
    def cone(s, a, b, ra, rb, k=0.05, op='u', flat=1.0, up=(0, 1, 0)):
        """tapered capsule a -> b; flat < 1 squeezes it across `up`"""
        a = np.asarray(a, float); b = np.asarray(b, float); R = frame(b - a, up); L = np.linalg.norm(b - a); r = max(ra, rb) / min(flat, 1)
        def f(p):
            q = (p - a.astype(np.float32)) @ R.T.astype(np.float32); t = np.clip(q[..., 2] / max(L, 1e-6), 0, 1); rr = ra + (rb - ra) * t
            return (np.sqrt(q[..., 0] ** 2 + (q[..., 1] / flat) ** 2 + (q[..., 2] - t * L) ** 2) - rr) * min(1, flat * 1.0)
        return s.put(f, np.minimum(a, b) - r, np.maximum(a, b) + r, k, op)
    def ell(s, c, r, k=0.05, op='u', dir=(0, 0, 1), up=(0, 1, 0), pw=2.0):
        """ellipsoid with radii r = (side, up, along dir); pw > 2: boxier"""
        c = np.asarray(c, float); r = np.asarray(r, float); R = frame(dir, up); e = np.abs(R.T) @ r
        def f(p):
            q = np.abs((p - c.astype(np.float32)) @ R.T.astype(np.float32)) / r.astype(np.float32)
            n = np.sqrt((q ** 2).sum(-1)) if pw == 2 else (q ** pw).sum(-1) ** (1 / pw)
            g = np.sqrt(((q / r.astype(np.float32)) ** 2).sum(-1)) + 1e-6
            return n * (n - 1) / g if pw == 2 else (n - 1) * r.min()
        return s.put(f, c - e, c + e, k, op)
    def chain(s, pts, rs, k=0.05, op='u', **kw):
        for i in range(len(pts) - 1): s.cone(pts[i], pts[i + 1], rs[i], rs[i + 1], k, op, **kw)
        return s
    def front(s, x, y):
        """z of the foremost surface over (x, y)"""
        i = int(round((abs(x) - s.lo[0]) / s.h)); j = int(round((y - s.lo[1]) / s.h)); c = s.d[min(max(i, 0), s.n[0] - 1), min(max(j, 0), s.n[1] - 1)]; k = np.where(c < 0)[0]
        if not len(k): return None
        k = k[-1]; return s.lo[2] + s.h * (k + (c[k] / (c[k] - c[k + 1]) if k + 1 < len(c) else 0))
    def groove(s, pts, r, k=0.008, sink=.35, steps=5, sign='s'):
        """a crease (or, with sign 'u', a fold) that follows the surface seen from the front: pts (x, y); it thins out at both ends"""
        P = [np.asarray(p, float) for p in pts]; L = [P[i] + (P[i + 1] - P[i]) * t / steps for i in range(len(P) - 1) for t in range(steps)] + [P[-1]]; n = len(L) - 1; Q = []
        for i, p in enumerate(L):
            z = s.front(*p)
            if z is not None: w = r * (.35 + .65 * np.sin(np.pi * i / n)); Q.append((np.array([p[0], p[1], z + w * (sink if sign == 's' else -sink)]), w))
        for (a, ra), (b, rb) in zip(Q[:-1], Q[1:]):
            if abs(a[2] - b[2]) < .05: s.cone(a, b, ra, rb, k, sign)
        return s
    def mesh(s):
        """closed surface (both halves)"""
        d = s.d
        if s.mirror: d = np.concatenate([d[:3:-1], d[3:]], 0); o = np.array([-(s.n[0] - 1 - 3) * s.h, s.lo[1], s.lo[2]])
        else: o = s.lo
        d = np.pad(d, 1, constant_values=s.far); v, f, n, _ = measure.marching_cubes(d, 0.0, spacing=(s.h,) * 3); return (v - s.h + o).astype(np.float32), f.astype(np.int32)

def vnoise(p, seed=0):
    """smooth value noise at points (n, 3), -1 .. 1"""
    i = np.floor(p).astype(np.int64); f = p - i; f = f * f * (3 - 2 * f); out = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                h = (i[:, 0] + dx) * 374761393 + (i[:, 1] + dy) * 668265263 + (i[:, 2] + dz) * 1274126177 + seed * 974711; h = (h ^ (h >> 13)) * 1103515245 & 0x7fffffff
                w = (f[:, 0] if dx else 1 - f[:, 0]) * (f[:, 1] if dy else 1 - f[:, 1]) * (f[:, 2] if dz else 1 - f[:, 2]); out = out + w * ((h ^ (h >> 16)) % 65536 / 32767.5 - 1)
    return out
def fbm(p, o=4, seed=0): a, s, t = .5, 0, 0; return sum((a := .5 ** (i + 1)) * vnoise(p * 2.03 ** i, seed + i * 7) for i in range(o)) / (1 - .5 ** o)
