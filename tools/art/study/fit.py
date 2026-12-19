"""Make a separate proportion test against the fixed three-quarter camera, with unchanged topology."""
import argparse
import json
from pathlib import Path

import numpy as np
import trimesh
from scipy.interpolate import PchipInterpolator
from scipy.ndimage import binary_closing, binary_fill_holes
from scipy.optimize import differential_evolution

from compare import mask


def deform(v, params):
    # X spans the stance, Y is height and Z runs from tail tip to nose.
    width, height, hip, shoulder = params
    result = v * [width, height, 1]
    along = v[:, 2]
    anchors = [0, .50, .80, 1]
    remap = PchipInterpolator(anchors, [0, .50+hip, .80+shoulder, 1])
    result[:, 2] = remap(along)
    return result


def overlap(v, target):
    # Approximate the orthographic mask with dense vertices at low resolution for search only.
    # The separate comparison uses the actual full Blender renders to check the result.
    right = np.array([.54, 0., 1.])
    up = np.cross([-1, .115, .54], right)
    right /= np.linalg.norm(right)
    up /= np.linalg.norm(up)
    u = v[:, 0]*right[0] + v[:, 2]*right[2]
    v = v[:, 0]*up[0] + v[:, 1]*up[1] + v[:, 2]*up[2]
    side = len(target)
    scale = (side-1) / np.ptp(u)
    x = np.rint((u-u.min())*scale).astype(int)
    y = np.rint((v-v.min())*scale).astype(int)
    if y.max() >= side:
        return 0.
    region = np.zeros_like(target)
    region[y, x] = True
    region = binary_fill_holes(binary_closing(region, iterations=2))
    return (region & target).sum() / (region | target).sum()


def fit(source, ref, output, reuse):
    m = trimesh.load(source, force="mesh", process=False)
    v = m.vertices.copy()
    extent = np.ptp(v, axis=0)
    assert np.argmax(extent) == 2 and m.centroid[2] > m.bounds.mean(0)[2]
    origin = [m.bounds.mean(0)[0], m.bounds[0, 1], m.bounds[0, 2]]
    v = (v-origin)/extent[2]
    ref_mask, _ = mask(ref, 320)
    start = np.array([1, 1, 0, 0])
    limits = [(.97, 1.24), (.96, 1.16), (-.075, .015), (-.035, .015)]

    def loss(params):
        penalty = np.sum(((params-start)/[.24, .16, .075, .035])**2)
        return 1-overlap(deform(v, params), ref_mask) + .006*penalty

    if reuse is None:
        params = differential_evolution(loss, limits, seed=2026, maxiter=18, popsize=6,
                                        polish=False, tol=.002, x0=start).x
    else:
        params = np.asarray(json.loads(reuse.read_text())["width_height_hip_shoulder"])
        if params.shape != (4,) or not all(lo <= p <= hi for p, (lo, hi) in zip(params, limits)):
            raise ValueError("Prior fit outside the search bounds")
    final = deform(v, params)
    m.vertices = final*extent[2] + origin
    metrics = dict(source=str(source), reference=str(ref), prior=str(reuse) if reuse else None,
                   width_height_hip_shoulder=params.tolist(),
                   proxy_before=overlap(v, ref_mask), proxy_after=overlap(final, ref_mask),
                   vertices=len(m.vertices), triangles=len(m.faces))
    assert metrics["proxy_after"] >= metrics["proxy_before"]
    assert np.all(np.diff(final[np.argsort(v[:, 2]), 2]) >= 0)
    output.mkdir(parents=True, exist_ok=False)
    with (output/"model.glb").open("xb") as file:
        file.write(m.export(file_type="glb", include_normals=False))
    (output/"run.json").write_text(json.dumps(metrics, indent=2))
    print(metrics)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("mesh", "reference", "output"):
        parser.add_argument(name, type=Path)
    parser.add_argument("--reuse", type=Path, help="Apply a coarse run.json to its refined counterpart")
    args = parser.parse_args()
    fit(args.mesh, args.reference, args.output, args.reuse)
