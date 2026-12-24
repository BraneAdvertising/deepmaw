"""Animals nobody has given away as a good free model: modelled here. The old bull: a sperm whale of 16 m with the marks of a long life."""
import math
import numpy as np


def spline(x, X, Y):
    from scipy.interpolate import PchipInterpolator
    return PchipInterpolator(X, Y)(x)


def sperm_whale(S, L):
    """The body in parts of its length: s 0 at the snout, 1 at the notch of the fluke. Everything is melted into one skin, then gets its wrinkles; jaw and teeth are added after."""
    s = np.concatenate([[0, .002, .006, .012, .02], np.linspace(.03, .985, 190)]); K = [0, .002, .006, .012, .02, .04, .1, .2, .25, .3, .4, .5, .6, .7, .8, .88, .94, .985]
    w = spline(s, K, [.004, .022, .036, .046, .053, .060, .064, .067, .070, .076, .086, .084, .072, .053, .033, .0195, .0125, .007]); top = spline(s, K, [.018, .036, .049, .059, .066, .074, .080, .083, .084, .086, .089, .089, .083, .068, .048, .033, .021, .009]); bot = spline(s, K, [.004, -.014, -.026, -.034, -.039, -.044, -.049, -.054, -.064, -.082, -.098, -.099, -.086, -.065, -.043, -.029, -.019, -.008])
    top = top + .021 * np.exp(-np.where(s < .665, (s - .665) / .045, (s - .665) / .014) ** 2) + .0045 * np.clip(np.sin((s - .70) * 2 * math.pi / .032), 0, 1) * S.ss(.69, .72, s) * S.ss(.91, .86, s) ; n = 96; a = np.linspace(0, 2 * math.pi, n, endpoint=False); ca, sa = np.cos(a), np.sin(a); P = np.zeros((len(s), n, 3))
    box = S.ss(.34, .10, s); e = 2 / (2.1 + 1.5 * box)
    for i in range(len(s)):
        x = np.sign(ca) * np.abs(ca) ** e[i] * w[i]; q = np.sign(sa) * np.abs(sa) ** e[i]; mid = (top[i] + bot[i]) / 2; z = mid + q * (top[i] - bot[i]) / 2; x = x * (1 - .42 * box[i] * S.ss(.15, -1., q) - .12 * box[i] * S.ss(.3, 1., q)); keel = S.ss(.78, .92, s[i]); x = x * (1 - .35 * keel * np.abs(q)); P[i] = np.stack([x, np.full(n, .5 - s[i]), z], 1)
    P[0, :, 0] *= .1; parts = [S.grid('body', P * L, close=True)]
    for x in (-1, 1):
        u = np.linspace(0, 1, 30); m = 26; b = np.linspace(0, 2 * math.pi, m, endpoint=False); F = np.zeros((30, m, 3))          # fluke
        lead = .935 + .052 * u ** 1.25 + .012 * u ** 5; trail = .993 + .010 * np.sin(u * 3.0) - .002 * u; trail = np.maximum(trail, lead + .0012); half = .132
        for i in range(30): c = (lead[i] + trail[i]) / 2; h = (trail[i] - lead[i]) / 2; th = (.0062 * (1 - u[i]) ** .8 + .0007) * (.8 + .2 * np.cos(b)); F[i] = np.stack([np.full(m, x * (u[i] * half)), .5 - c - h * np.cos(b), th * np.sin(b) * (1 + .6 * np.cos(b + math.pi)) + .004 * u[i] ** 2], 1)
        parts.append(S.grid('fluke', F * L, close=True)); A = np.array([x * .060, .5 - .335, -.066]); D = np.array([x * .055, -.052, -.034]); D = D / np.linalg.norm(D); W = np.array([-x * .30, -.80, .10]); W -= D * (W @ D); W /= np.linalg.norm(W); N = np.cross(D, W); G = np.zeros((30, m, 3))
        for i in range(30): r = .021 * (1 - .15 * u[i]) * math.sqrt(max(0, 1 - max(0, (u[i] - .55) / .45) ** 2.4)) + .0006; G[i] = A + D * (u[i] * .094 - .012) + W * (r * np.cos(b) + .010 * u[i] ** 1.6)[:, None] + N * (np.sin(b) * (.0075 * (1 - .75 * u[i])))[:, None]
        parts.append(S.grid('flipper', G * L, close=True))
        E = [(.0072 * math.cos(t)) for t in np.linspace(-1.5, 1.5, 9)]; parts.append(S.tube('brow', np.stack([np.full(9, x * .0560), .5 - .232 + np.linspace(-.008, .008, 9), -.0355 + .4 * np.array(E) - .0008], 1) * L, np.full(9, .0024 * L), (.1, .1, .1), 8))          # the fold above the eye
    o = S.join([S.close_up(q) for q in parts]); S.remesh(o, L * .0019); jaw = S.tube('jaw', np.stack([np.zeros(40), .5 - np.linspace(.275, .040, 40), np.linspace(-.066, -.0845, 40) + .004 * np.sin(np.linspace(0, math.pi, 40))], 1) * L, (np.interp(np.linspace(0, 1, 40), [0, .2, .8, .96, 1], [.020, .0125, .0100, .0085, .002])) * L, (.1, .1, .1), 20, .8); o2 = S.close_up(jaw); S.remesh(o2, L * .0019)
    import bpy
    for q in (o, o2):
        m = q.modifiers.new('s', 'SMOOTH'); m.iterations = 6; m.factor = .5; S.pick(q); bpy.ops.object.modifier_apply(modifier=m.name)
        S.smooth(q); v = S.co(q.data); nr = np.empty(len(v) * 3, np.float32); q.data.vertices.foreach_get('normal', nr); nr = nr.reshape(-1, 3); v = v / L; sv = .5 - v[:, 1]; an = np.arctan2(v[:, 2], v[:, 0]); on = S.ss(.27, .37, sv) * S.ss(.97, .84, sv) * (np.abs(v[:, 0]) < np.interp(sv, s, w) * 1.06)
        # prune skin: long shallow furrows that run along the body, broken up; the head is smooth with dents
        k = np.stack([np.cos(an) * 3.2, np.sin(an) * 3.2, v[:, 1] * 11], 1); n1 = S.noise(k * 2.1 + 3 * (S.noise(v * 14, 3)[:, None] - .5), 5, 3); ridge = 1 - np.abs(n1 - .5) * 5; dent = S.noise(v * 22, 9, 4) - .5; fine = S.noise(v * 95, 4, 3) - .5; d = on * np.clip(ridge, -.4, 1) * .0025 + dent * .0016 + fine * .0005
        S.put(q.data, (v + nr * d[:, None]) * L); q.data.materials.clear()
    parts = [o, o2]
    for i in range(22):          # teeth, only in the lower jaw
        f = .10 + .82 * i / 21; y = .5 - (.262 - .217 * f); z = -.066 - .0185 * f + .004 * math.sin(math.pi * f) + .0075
        for x in (-1, 1): h = .0085 * (.75 + .25 * math.sin(math.pi * f)); parts.append(S.tube('tooth', np.stack([np.full(5, x * .0062) + x * np.linspace(0, .0010, 5), np.full(5, y) - np.linspace(0, .0012, 5), z + np.linspace(-.002, h, 5)], 1) * L, np.array([.0024, .0025, .0021, .0013, .0002]) * L, (.62, .56, .42), 8))
        # the eyes
    for x in (-1, 1): t = np.linspace(-1, 1, 9); parts.append(S.tube('eye', np.stack([np.full(9, x * .0560), .5 - .232 + t * .0034, np.full(9, -.0372)], 1) * L, np.sqrt(np.maximum(0, 1 - t ** 2)) * .0034 * L + .0001, (.012, .010, .010), 12))
    for q in parts[:2]:
        v = S.co(q.data) / L; C = np.full((len(v), 3), .1, np.float32); a = q.data.color_attributes.get('c') or q.data.color_attributes.new('c', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.concatenate([C, np.ones((len(v), 1), np.float32)], 1).astype(np.float32).ravel()); q.data.materials.append(parts[-1].data.materials[0])
        if not q.data.uv_layers: q.data.uv_layers.new(name='src')
    for q in parts[2:]: S.close_up(q)
    return S.join(parts)


def bull_skin(c, pos, d, L, S):
    """Slate grey skin with paler belly blotches, white lips, the raking scars of rivals' teeth and the round marks of a squid's suckers."""
    p = pos / L; s = .5 - p[..., 1]; an = np.arctan2(p[..., 2] - .0, p[..., 0]); keep = np.abs(c - .1).max(-1) > .02; n = S.noise(p * 9, 3, 5); n2 = S.noise(p * 70, 6, 4); n3 = S.noise(p * np.array([300, 60, 300]), 7, 3); base = np.array([.066, .062, .062]) * (.62 + .75 * n + .30 * (n2 - .5) + .35 * (n3 - .5))[..., None]; base = base * (1 - .25 * S.ss(-.2, .8, d[..., 2]))[..., None]
    k = S.ss(.60, .72, S.noise(p * 13, 11, 4)) * S.ss(-.02, -.07, p[..., 2]) * S.ss(.36, .5, s); base = base * (1 - k[..., None]) + np.array([.30, .29, .27]) * k[..., None]
    lips = S.ss(.265, .235, s) * S.ss(-.040, -.050, p[..., 2]) * S.ss(.036, .024, np.abs(p[..., 0])); lips = lips * (.55 + .7 * (S.noise(p * 40, 13, 3) - .1)); lips = np.clip(lips, 0, 1)[..., None]; base = base * (1 - lips) + np.array([.46, .42, .39]) * lips
    rng = np.random.default_rng(12); m = np.zeros(s.shape, np.float32); R = .07
    wob = S.noise(p * 34, 21, 3); rag = S.noise(p * 85, 22, 4); skip = S.noise(p * 48, 23, 3); healed = S.noise(p * 7, 24, 2)
    def line(s0, a0, ang, ln, wd, st, bow=.05):
        nonlocal m
        da = (an - a0 + math.pi) % (2 * math.pi) - math.pi; x = (s - s0); y = da * R; u = x * math.cos(ang) + y * math.sin(ang); v = -x * math.sin(ang) + y * math.cos(ang) + bow * u * u / ln + .0022 * (wob - .5); near = np.abs(u) / (ln / 2)
        w1 = wd * (.35 + 1.5 * rag) * (1 - .75 * np.clip(near, 0, 1) ** 2)          # a tooth drags: it goes in, skips, comes out thin; never two alike, never a ruled line
        m = np.maximum(m, st * S.ss(w1, w1 * .15, np.abs(v)) * S.ss(1, .72, near) * S.ss(.30, .52, skip + .25 * (1 - near)))
    for g in range(34):          # groups of parallel rakes, most on the head
        head = rng.random() < .72; s0 = rng.uniform(.02, .3) if head else rng.uniform(.3, .85); a0 = rng.uniform(-.7, 3.8); ang = rng.normal() * .5; ln = rng.uniform(.02, .11); gap = rng.uniform(.003, .006); bow = rng.normal() * .55
        for i in range(rng.integers(1, 5)): line(s0 + rng.normal() * .007 - math.sin(ang) * gap * i, a0 + math.cos(ang) * gap * (i + rng.normal() * .22) / R, ang + rng.normal() * .10, ln * rng.uniform(.35, 1.15), rng.uniform(.0004, .0013), rng.uniform(.18, .85), bow + rng.normal() * .15)
    for g in range(46):          # sucker marks round the mouth
        s0 = rng.uniform(.01, .2); a0 = (rng.choice([0, math.pi]) + rng.normal() * .45); da = (an - a0 + math.pi) % (2 * math.pi) - math.pi; r = np.hypot(s - s0, da * R); q = rng.uniform(.0018, .0045); m = np.maximum(m, rng.uniform(.3, .8) * S.ss(.0011, .0004, np.abs(r - q)))
    m = (m * (.45 + .8 * n2) * (.55 + .7 * healed))[..., None]; m = np.clip(m, 0, 1); base = base * (1 - m) + np.array([.30, .285, .27]) * m; return np.where(keep[..., None], c, base)
