"""Build the black crescent fork from the local, pre-fork frame 128 print.

All dimensions and distances are in mm in the unplaced, paws-down model.
Keep the colored parts fixed. Output goes to a new NPZ for local packaging.
"""

import argparse
from pathlib import Path

import meshlib.mrmeshpy as r
import meshlib.mrmeshnumpy as n
import numpy as np
from scipy.interpolate import CubicSpline, PchipInterpolator
from scipy.ndimage import gaussian_filter
from scipy.sparse import coo_matrix, diags
from scipy.spatial import cKDTree
from skimage.measure import marching_cubes


def fade(x):
    t = np.clip(x, 0, 1)
    return t * t * (3 - 2 * t)


def fuse_prongs(v, f):
    """Sweep ridged sections over two centerlines and blend their roots."""
    step = 0.113
    origin = np.array([-81, -10, 67.0])
    x, y, z = np.mgrid[-81:-40:step, -10:4:step, 67:101:step].astype("f")

    def merge(a, b, k):
        return np.minimum(a, b) - np.maximum(k - abs(a - b), 0) ** 2 / (4 * k)

    def prong(path, twist):
        # Each knot has x, z, half-width and half-depth.
        p = np.array(path)
        arc = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p[:, :2], axis=0), axis=1))]
        c = CubicSpline(arc, p[:, :2])
        width = PchipInterpolator(arc, p[:, 2:])
        a = np.linspace(0, arc[-1], 400)
        g = np.stack((x[:, 0, :], z[:, 0, :]), axis=-1)
        t = a[cKDTree(c(a)).query(g)[1]]
        for _ in range(4):
            t = np.clip(t + ((g - c(t)) * c(t, 1)).sum(2), 0, arc[-1])
        tangent = c(t, 1)
        polar = g - c(t)
        local = np.sum(tangent * polar, axis=2)[:, None, :]
        hh = (polar[:, :, 0] * tangent[:, :, 1] - polar[:, :, 1] * tangent[:, :, 0])[
            :, None, :
        ]
        w, b = width(t).transpose(2, 0, 1)[:, :, None, :]
        t = t[:, None, :]
        # Curved longitudinal ridges and softly blunted ends in a lenticular section.
        perp = y + 3.24 - twist * np.sin(1.85 * t / arc[-1])
        r = np.arctan2(perp / b, hh / w)

        # A blade-like central keel, two trailing flutes and successively finer scales at the base.
        u = t / arc[-1]
        line = hh / w - 0.1 * np.sin(t * 0.41)
        rib = np.exp(-(((line - 0.2) / 0.22) ** 2)) * 0.16 - 0.051 * np.exp(
            -(((line + 0.19) / 0.13) ** 2)
        )
        rib += 0.07 * np.exp(-(((line + 0.51) / 0.18) ** 2))
        bands = 0.05 * np.cos(
            2 * np.pi * (t / 3.0 + 0.42 * line**2 + 0.25 * line)
        ) + 0.034 * np.cos(3.7 * t + 3.4 * line)
        ridge = 0.073 * np.cos(4 * r + 0.36 * np.sin(0.45 * t)) + 0.022 * np.cos(8 * r)
        spine = (
            ridge
            + rib * (1.0 - u**4)
            + (bands + 0.075 * np.sin(2 * t + 3 * r)) * (1.0 - u) ** 1.6
        )
        radius = (
            np.sqrt((hh / w) ** 2 + (perp / b) ** 2 + (local / w) ** 2) - 1.0 - spine
        )
        return radius * np.minimum(w, b)

    def crescent():
        base = prong(
            [
                (-55.5, 69, 0.51, 0.6),
                (-55.3, 71.6, 3.15, 2.93),
                (-55, 73.7, 4.6, 3.22),
                (-54.5, 75, 4.16, 3.23),
                (-54, 77, 2.72, 2.46),
                (-53.8, 78.3, 0.78, 0.9),
            ],
            0,
        )

        a = prong(
            [
                (-56, 71, 0.5, 0.7),
                (-56.4, 74, 3.92, 2.96),
                (-57, 77.5, 3.83, 2.51),
                (-59, 81.3, 3.48, 2.14),
                (-62.7, 84.05, 2.77, 1.83),
                (-67.3, 85.55, 1.84, 1.29),
                (-71.5, 86, 1.07, 0.9),
                (-74.4, 86.5, 0.55, 0.53),
            ],
            -0.77,
        )
        b = prong(
            [
                (-54.7, 71.5, 0.44, 0.6),
                (-52.7, 75, 2.78, 2.56),
                (-50.1, 78.3, 2.89, 2.28),
                (-48.35, 82.3, 2.57, 1.93),
                (-48.1, 86, 2.15, 1.65),
                (-48.94, 89.9, 1.51, 1.23),
                (-50.5, 93, 0.87, 0.81),
                (-52.2, 95.35, 0.56, 0.54),
            ],
            0.89,
        )
        return merge(merge(a, b, 2.4), base, 2.5)

    field = gaussian_filter(crescent(), 1.45)
    assert min(np.min(field.take([0, -1], axis=i)) for i in range(3)) > 0
    vv, ff, _, _ = marching_cubes(
        field,
        0,
        spacing=(step,) * 3,
        allow_degenerate=False,
        gradient_direction="descent",
    )
    vtx = vv + origin
    # Seat the fork above the last red recess so only black touches the joint.
    dt = np.maximum(74.1 - vtx[:, 2], 0)
    vtx[:, 2] += dt - 1.63 * (1 - np.exp(-dt / 1.63))
    blade = n.meshFromFacesVerts(ff.astype("i"), vtx.astype("f"))
    s = r.DecimateSettings()
    s.maxError = 0.021
    s.packMesh = True
    r.decimateMesh(blade, s)
    assert not blade.topology.findNumHoles() and not r.findSelfCollidingTriangles(blade)
    assert blade.volume() > 0
    old = v.copy()
    # Pull the former fork into the new root above the topmost red opening.
    sel = (v[:, 0] < -45) & (v[:, 2] > 72.39)
    q = v[sel]
    dz = q[:, 2] - 72.39
    center = np.array([-55.3, -3.2])
    q[:, :2] = center + (q[:, :2] - center) * (
        0.094 + 0.906 * np.exp(-0.73 * dz[:, None])
    )
    q[:, 2] = 72.39 + 1.68 * (1 - np.exp(-dz * 0.57)) + 0.032 * dz
    v[sel] = q
    m = n.meshFromFacesVerts(f.astype("i"), v)
    assert not r.findSelfCollidingTriangles(m)
    result = r.boolean(m, blade, r.BooleanOperation.Union)
    assert result.valid(), result.errorString
    m = result.mesh
    m.packOptimally()
    p = n.getNumpyVerts(m).copy()
    tri = n.getNumpyFaces(m.topology).copy()
    # Restore the exact original interface vertices after the Boolean operation.
    dist, j = cKDTree(old).query(p)
    match = dist < 0.00001
    p[match] = old[j[match]]
    far = (p[:, 0] > -44) | (p[:, 2] < 67)
    assert match[far].all()

    return p, tri


def scales(p, dist, a0, cy, h, rad, *, finish):
    """Continue the offset scale rows into a pair of diverging ridges."""
    x, y, z = p.T
    ramp, amplitude, offset = (3.05, 0.63, 0.14) if finish else (3.8, 0.59, 0.24)
    a = np.arctan2((y - cy) / h, (x - a0) / rad)
    flank = np.sin(a)
    t = np.cos(a)

    def fall(value, width):
        return np.exp(-((value / width) ** 2))

    # Two branching relief lines trace the last red eye.
    k = z - 72.0
    out = -53.4 + 0.77 * k - 0.014 * k * k
    inn = -57.45 + 0.23 * k - 0.071 * k * k
    power = (
        fade((z - 68.3) / ramp) * fade((81.45 - z) / 4.35) * fade((dist - 0.04) / 1.04)
    )
    grooves = 0.39 * fall(x - out, 1.32) + 0.48 * fall(x - inn, 1.64)
    grooves -= 0.21 * fall(x - (inn * 0.48 + out * 0.52), 1.27)
    grooves += 0.23 * fall(x - inn + 2.8, 1.07)
    wn = 2 * np.pi

    def dome(t):
        return (np.cos(wn * t) * 0.5 + 0.5) ** 0.78

    lateral = 7 * a / wn + 0.075 * np.sin(0.8 * z + 2 * a)
    arc = (z - 2.31 * t + 0.82 * np.sin(3 * a + 0.48 * z)) / 5.88
    scales = np.maximum(
        dome(arc) * dome(lateral), dome(arc + 0.5) * dome(lateral + 0.5)
    )
    contour = power * (
        amplitude * scales
        + 0.073 * np.sin(x * 2.11 + z * 1.53) * np.cos(5 * a - 0.89 * z)
        - offset
        + grooves * flank**2
    )
    p[:, 0] += contour * t
    p[:, 1] += contour * flank


def shoulder(p, dist):
    """Fit the bend around the last inlay with a spline of horizontal sections."""
    x, y, z = p.T
    u = z - 72.75
    cx = -55.27 + 0.19 * u - 0.055 * u * u
    cy = -3.23 - 0.046 * u

    # Section height, left and right edges, half-depth.
    co = np.array(
        [
            [68, -74.0, -51.5, 4.9],
            [69.5, -68.5, -51, 4.36],
            [70.6, -65.05, -50.41, 4.15],
            [72.2, -62.52, -49.58, 4.05],
            [74.3, -61.4, -48.72, 3.93],
            [76.1, -61.2, -47.97, 3.68],
            [78, -61.77, -46.74, 3.32],
            [80, -62.42, -46.0, 3.06],
        ]
    )
    left, right, h = CubicSpline(co[:, 0], co[:, 1:])(z).T
    a0 = (right + left) / 2
    rad = (right - left) / 2
    # Use polar coordinates only in the area free of the last vent.
    ux = (x - cx) / (5.6 + 0.24 * u)
    uy = (y - cy) / 3.9
    a = np.arctan2(uy, ux)
    d = np.hypot(ux, uy)
    leading = fade((-np.cos(a) - 0.37) / 0.57)
    ramp = (
        fade((z - 70.45 + 0.6 * leading) / 2.65)
        * fade((79.9 - z) / 4.6)
        * fade((dist - 0.018) / 1.13)
        * fade((d - 0.25) / 0.33)
    )
    goal = np.c_[a0 + rad * np.cos(a), cy + h * np.sin(a)]
    p[:, :2] += (goal - p[:, :2]) * ramp[:, None]
    scales(p, dist, a0, cy, h, rad, finish=False)
    # Round the inside corner into the top row of scales.
    p[:, 2] += (
        fade((-x - 58.7) / 4.8)
        * fade((x + 72) / 7)
        * fade((z - 67.6) / 2.8)
        * fade((76.0 - z) / 4.6)
        * fade(dist / 2)
        * 1.13
    )


def blend(v, f, red):
    """Smooth only the junction, pinning the exact red and black interface."""
    # First remove the lip left by the union. Fit the shoulder, then smooth
    # the wider transition before carving the final overlapping scales.
    for stage, (xmin, lo, hi, steps, rate) in enumerate(
        [
            (-42, 68, 80, 23, 0.58),
            (-43, 67.2, 81.9, 52, 0.52),
            (-43, 67.2, 82.9, 234, 0.56),
        ]
    ):
        ix = (v[:, 0] < xmin) & (v[:, 2] > lo) & (v[:, 2] < hi)
        inds, tri = np.unique(f[ix[f].all(1)], return_inverse=True)
        tri = tri.reshape(-1, 3)
        p = v[inds].astype(float)
        z = p[:, 2]
        dist = red.query(p)[0]
        i, j = tri.ravel(), np.roll(tri, 1, axis=1).ravel()
        mat = coo_matrix((np.ones(len(i)), (i, j)), shape=(len(p), len(p))).tocsr()
        mat = mat + mat.T
        mat = diags(1 / np.maximum(1, mat.sum(axis=1).A1)) @ mat

        if stage == 0:
            w = fade((z - 69.45) / 2.52) * fade((78 - z) / 3.52) * fade(dist / 1.25)
        else:
            if stage == 1:
                shoulder(p, dist)
            w = (
                fade((z - 68.7) / 2.95)
                * fade((79.1 - z) / 4.2)
                * fade(dist / (0.61 if stage == 1 else 0.78))
            )
        for _ in range(steps):
            p += rate * w[:, None] * (mat @ p - p)
        v[inds] = p
    ix = (v[:, 0] < -43) & (v[:, 2] > 67.5) & (v[:, 2] < 82.75)
    p = v[ix].astype(float)
    z = p[:, 2]
    dist = red.query(p)[0]
    a0 = -55.7 + 0.43 * (z - 72.5) - 0.037 * (z - 72.5) ** 2
    cy = -3.23 - 0.046 * (z - 72.75)
    h = 3.9 - 0.11 * (z - 72.75)
    rad = 6.3 + 0.18 * (z - 72.75)

    scales(p, dist, a0, cy, h, rad, finish=True)
    v[ix] = p


def build(source, output):
    with (
        np.load(source / "blackfinal.npz") as black,
        np.load(source / "redfinal.npz") as red,
    ):
        v, f, rv = black["v"], black["f"], red["v"]
    assert f.shape == (1189288, 3) and rv[rv[:, 0] < 0, 2].max() < 72.39, (
        "Expected the original black-spike print"
    )
    interface = rv[cKDTree(v).query(rv)[0] == 0]
    vertices, faces = fuse_prongs(v, f)
    blend(vertices, faces, cKDTree(rv))
    assert (cKDTree(vertices).query(interface)[0] == 0).all()
    mesh = n.meshFromFacesVerts(faces, vertices)
    assert mesh.topology.numValidFaces() == len(
        faces
    ) and mesh.topology.numValidVerts() == len(vertices)
    assert not mesh.topology.findNumHoles() and not r.findSelfCollidingTriangles(mesh)
    assert len(r.MeshComponents.getAllComponents(mesh)) == 1
    with output.open("xb") as out:
        np.savez(out, v=vertices, f=faces)
    print(
        f"{len(faces)} black faces, {len(interface)} red interface vertices preserved"
    )


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path, help="Original black-spike mesh folder")
    parser.add_argument("output", type=Path, help="A new black mesh file (.npz)")
    args = parser.parse_args()
    build(args.source, args.output)
