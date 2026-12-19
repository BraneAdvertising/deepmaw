"""Experimental extra views and per-patch frequency guidance for an MLX x0 sampler."""
from pathlib import Path

import mlx.core as mx
import numpy as np
from PIL import Image
from tqdm import tqdm

# Signed axes expressed in the subject's frame (left, up, nose). Use exact quarter turns.
AXES = {"main": (1, 2, 3), "front": (1, 2, 3), "rear": (-1, 2, -3),
        "left": (-3, 2, 1), "right": (3, 2, -1), "overhead": (1, -3, 2)}


def prepare_views(image, directory):
    views = {"main": image}
    if directory:
        for key in list(AXES)[1:]:
            file = Path(directory) / (key + ".png")
            if file.is_file():
                im = Image.open(file)
                # Studio overhead has the nose to screen right. Camera frame needs it pointing down.
                views[key] = im.transpose(Image.Transpose.ROTATE_270) if key == "overhead" else im
        if len(views) == 1:
            raise ValueError("No auxiliary views")
    return views


def turn(points, size, axes):
    return np.stack([points[:, n-1] if n > 0 else size-1-points[:, -n-1] for n in axes], 1)


def frames(coords, names, res, p):
    grid = res // p
    inner = np.indices((p, p, p)).reshape(3, -1).T
    frames, scores = [], []
    for name in names:
        axes = AXES[name]
        xyz = turn(coords[:, 1:], grid, axes)
        idx = np.column_stack([coords[:, 0], xyz]).astype(np.int32)
        order = turn(inner, p, axes) @ [p*p, p, 1]
        frames.append((name, mx.array(idx), mx.array(np.argsort(order).astype(np.int32)),
                       mx.array(order.astype(np.int32))))
        # Soften the contribution behind the first patch. Retain the original illustration everywhere.
        xy = xyz[:, 0] * grid + xyz[:, 1]
        depth = np.full(grid * grid, -1)
        np.maximum.at(depth, xy, xyz[:, 2])
        gap = depth[xy] - xyz[:, 2]
        scores.append(np.full(len(xy), 1.6) if name == "main" else np.exp(-gap / (grid/48)))
    weights = np.stack(scores, axis=1)
    weights /= weights.sum(1, keepdims=True)
    print("Mean contribution", dict(zip(names, weights.mean(0).round(4))))
    return [(frame, mx.array(w[:, None].astype(np.float32))) for frame, w in zip(frames, weights.T)]


def guide(cond, null, strength, detail, p):
    if detail is None:
        return null + strength * (cond - null)
    delta = cond.astype(mx.float32) - null.astype(mx.float32)
    # Normalized 3x3x3 box average, separable and without bleeding across patch boundaries.
    kernel = (np.abs(np.subtract.outer(np.arange(p), np.arange(p))) <= 1).astype(np.float32)
    kernel = mx.array(kernel / kernel.sum(0))
    low = delta.reshape(-1, p, p, p)
    for _ in range(3):
        low = (low @ kernel).transpose(0, 3, 1, 2)
    low = low.reshape(delta.shape)
    return (cond + (strength-1)*low + (detail-1)*(delta-low)).astype(cond.dtype)


def sample(net, coords, contexts, generator, p, settings, res, detail):
    count = len(coords)
    projections = frames(coords, list(contexts), res, p)
    x = generator.randn((count, p**3), mx.float32)
    steps = settings["steps"]
    lo, hi = settings["cfg_interval"]
    scale = settings["guidance_scale"]
    for i in tqdm(range(steps), desc=f"Field {res}, {count} patches"):
        t = i / steps
        guided = (lo == 0 or t > lo) and t < hi and scale > 1
        ts = mx.array([t], dtype=x.dtype)
        prediction = 0
        for (name, idx, into_view, to_world), w in projections:
            inp = x if name == "main" else x[:, into_view]
            args = inp, idx, [slice(0, count)], ts
            guess = net(*args, contexts[name])
            if guided:
                null = net(*args, mx.zeros_like(contexts[name]))
                guess = guide(guess, null, scale, detail, p)
            if name != "main":
                guess = guess[:, to_world]
            prediction = prediction + guess.astype(mx.float32) * w
            mx.eval(prediction)
        prediction = mx.clip(prediction, *settings["clamp_range"]).astype(guess.dtype)
        noise = generator.randn(x.shape, prediction.dtype)
        ratio = (i + 1) / steps
        x = prediction * ratio + noise * (1-ratio)
        mx.eval(x)
    return x
