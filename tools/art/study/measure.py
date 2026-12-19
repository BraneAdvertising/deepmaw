"""Measure surface connectivity and leg separation without editing the input."""
import argparse
import json
from pathlib import Path
import struct

import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from scipy.spatial import cKDTree
import trimesh


def read(path):
    if path.suffix == ".bin":
        with path.open("rb") as stream:
            nv, nf = struct.unpack("<ii", stream.read(8))
            if 8 + 12*(nv+nf) != path.stat().st_size:
                raise ValueError("Wrong pre-remesh binary size")
            vertices = np.fromfile(stream, "<f4", nv*3).reshape(-1, 3)
            faces = np.fromfile(stream, "<i4", nf*3).reshape(-1, 3)
        # Decoder Z-up to glTF Y-up, matching the CLI.
        vertices = vertices[:, [0, 2, 1]] * [1, 1, -1]
        mesh = trimesh.Trimesh(vertices, faces, process=False)
        with path.with_suffix(".glb").open("xb") as out:
            out.write(mesh.export(file_type="glb", include_normals=False))
        return mesh
    return trimesh.load(path, force="mesh", process=False)


def groups(count, edges):
    graph = coo_matrix((np.ones(len(edges), np.int8), edges.T), shape=(count, count))
    n, labels = connected_components(graph, directed=False)
    return np.bincount(labels, minlength=n), labels


def report(mesh, yaw):
    if not len(mesh.faces) or not np.isfinite(mesh.vertices).all():
        raise ValueError("Invalid mesh")
    # Exact positions only. Collapse UV/chart duplicates in the measurement copy.
    v, inverse = np.unique(mesh.vertices.astype("f"), axis=0, return_inverse=True)
    faces = inverse.ravel()[mesh.faces]
    e = np.vstack([faces[:, [0, 1]], faces[:, [1, 2]], faces[:, [2, 0]]]).astype(np.uint64)
    e.sort(axis=1)
    keys, counts = np.unique(e[:, 0]*len(v) + e[:, 1], return_counts=True)
    edges = np.column_stack((keys//len(v), keys%len(v))).astype(np.int32)
    del e, keys, inverse, faces
    sizes, ids = groups(len(v), edges)
    major = sizes.argmax()
    a = np.radians(yaw)
    # Same pose as the Blender studio, nose X, left Y, up Z.
    x, z, minus_y = v.T
    pos = np.column_stack((x*np.cos(a)+minus_y*np.sin(a), x*np.sin(a)-minus_y*np.cos(a), z))
    body = pos[ids == major]
    ext = np.ptp(body, axis=0)
    pos -= (body.min(0)+body.max(0))/2
    pos[:, 2] += ext[2]/2
    pos /= ext[0]
    body = pos[ids == major]
    mirror = cKDTree(body).query(body[::max(1, len(body)//50000)] * [1, -1, 1])[0]
    stats = dict(vertices=len(mesh.vertices), triangles=len(mesh.faces), distinct_positions=len(v),
                 components=len(sizes), main_vertex_share=float(sizes.max()/len(v)),
                 boundary_edges=int((counts == 1).sum()), nonmanifold_edges=int((counts > 2).sum()),
                 dimensions_per_length=(ext/ext[0]).tolist(), studio_yaw=yaw,
                 mirrored_distance_per_length_median_p95=np.percentile(mirror, [50, 95]).tolist(),
                 low_clusters={})
    for frac in [.14, .24]:
        keep = (ids == major) & (pos[:, 2] < frac*ext[2]/ext[0])
        sub = edges[np.all(keep[edges], axis=1)]
        sizes, labels = groups(len(pos), sub)
        clusters = []
        for group in np.argsort(sizes)[::-1][:12]:
            if sizes[group] < max(20, keep.sum()*.01):
                break
            p = pos[labels == group]
            clusters.append(dict(vertices=len(p), center_xy=p.mean(0)[:2].round(5).tolist(),
                                 lowest_height=round(float(p[:, 2].min()), 5)))
        stats["low_clusters"][str(frac)] = clusters
    return stats


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("mesh", type=Path)
    cli.add_argument("--yaw", type=float, default=90)
    args = cli.parse_args()
    result = report(read(args.mesh), args.yaw)
    with args.mesh.with_suffix(".metrics.json").open("x") as file:
        json.dump(result, file, indent=2)
    print(json.dumps(result))
