"""Check the auxiliary camera transforms and finite box filter against independent references."""
from pathlib import Path
import sys

import mlx.core as mx
import numpy as np
from scipy.ndimage import convolve
from PIL import Image

from guidance import AXES, frames, guide, prepare_views, sample, turn

points = np.indices((8, 8, 8)).reshape(3, -1).T
coords = np.column_stack([np.zeros(len(points), dtype=int), points])
projection = frames(coords, AXES, 64, 8)
np.testing.assert_allclose(sum(np.asarray(w) for _, w in projection), 1, atol=1e-6)
for (name, index, a, b), w in projection:
    basis = np.eye(3, dtype=int)
    signs = turn(basis, 8, AXES[name]) - turn(basis * 0, 8, AXES[name])
    assert np.linalg.det(signs) == 1
    np.testing.assert_array_equal(np.asarray(a[b]), np.arange(512))
    np.testing.assert_array_equal(np.asarray(index[:, 1:]), points[np.asarray(b)])
    assert np.isfinite(np.asarray(w)).all()
print("PASS 6 frames, normalized weights, proper rotations, 512 voxel round trips per frame")

cfg, high = 4.0, 9.0
c, u = np.random.default_rng(87).normal(size=(2, 3, 512)).astype(np.float32)
delta = (c-u).reshape(3, 8, 8, 8)
kernel = np.ones((1, 3, 3, 3))
low = (convolve(delta, kernel, mode="constant") /
       convolve(np.ones_like(delta), kernel, mode="constant")).reshape(3, -1)
expected = u + cfg * low + high * (c - u - low)
result = guide(mx.array(c), mx.array(u), cfg, high, 8)
np.testing.assert_allclose(np.array(result), expected, atol=1e-5)
print("PASS frequency split and border normalization", np.max(np.abs(expected - np.array(result))))
views = prepare_views(Image.open(Path(sys.argv[1]) / "clay.png"), Path(sys.argv[1]) / "studio")
assert set(views) == set(AXES) and all(im.mode == "RGBA" for im in views.values())
print("PASS five auxiliary views and primary RGBA")


class FixedNoise:
    def randn(self, shape, dtype):
        return mx.linspace(-.5, .5, int(np.prod(shape))).reshape(shape).astype(dtype)


def predict(x, index, layout, t, context):
    return x * .75 + context * .05


# A pointwise prediction commutes with every axis rotation. Equal references must
# therefore return the same field with one view or with all of them.
settings = dict(steps=3, cfg_interval=[.1, .9], guidance_scale=4., clamp_range=(-1., 1.))
contexts = {key: mx.array(1.) for key in views}
parts = coords[::29]
baseline = sample(predict, parts, {"main": contexts["main"]}, FixedNoise(), 8, settings, 64, None)
for detail in [None, 9]:
    blend = sample(predict, parts, contexts, FixedNoise(), 8, settings, 64, detail)
    np.testing.assert_allclose(np.asarray(blend), np.asarray(baseline), atol=5e-6)
print("PASS six-view pointwise field and constant frequency residual")
