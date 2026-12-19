"""Validate embedded texture slots, save the original image bytes and compare bounds."""
import argparse
from io import BytesIO
import json
from pathlib import Path
import struct

import numpy as np
from PIL import Image
import trimesh


def chunk(stream, expected):
    size, kind = struct.unpack("<I4s", stream.read(8))
    if kind != expected:
        raise ValueError(f"Expected {expected}, got {kind}")
    data = stream.read(size)
    if len(data) != size:
        raise ValueError("Truncated GLB")
    return data


def inspect(path, source, color):
    with path.open("rb") as stream:
        assert struct.unpack("<4sII", stream.read(12)) == (b"glTF", 2, path.stat().st_size)
        spec = json.loads(chunk(stream, b"JSON"))
        payload = chunk(stream, b"BIN\x00")
    primitives = [p for m in spec["meshes"] for p in m["primitives"]]
    main = max(primitives, key=lambda p: spec["accessors"][p["indices"]]["count"])
    mat = spec["materials"][main["material"]]
    slots = {**mat.get("pbrMetallicRoughness", {}), **mat}
    attributes = main["attributes"]
    assert "TEXCOORD_0" in attributes and "NORMAL" in attributes
    maps, files = {}, {}
    required = ["normalTexture"] + (["baseColorTexture", "metallicRoughnessTexture"] if color else [])
    if "emissiveTexture" in slots:
        required.append("emissiveTexture")
    for key in required:
        record = spec["images"][spec["textures"][slots[key]["index"]]["source"]]
        view = spec["bufferViews"][record["bufferView"]]
        offset = view.get("byteOffset", 0)
        data = payload[offset:offset+view["byteLength"]]
        im = Image.open(BytesIO(data))
        rgb = np.asarray(im.convert("RGB"))
        spread = rgb[::4, ::4].astype(float).std(axis=(0, 1)).round(3)
        assert spread.max() > 0, f"Uniform {key}"
        maps[key] = dict(size=im.size, format=im.format, deviation=spread.tolist())
        files[key+"."+im.format.lower()] = data
    model = trimesh.load(path, force="mesh", process=False)
    ref = trimesh.load(source, force="mesh", process=False)
    uv = getattr(model.visual, "uv", None)
    if len(primitives) == 1:
        assert uv is not None and np.isfinite(uv).all() and len(uv) == len(model.vertices)
    stats = dict(mesh=str(path), source=str(source), triangles=len(model.faces), attributes=list(attributes),
                 maps=maps, dimensions_ratio=(model.extents/ref.extents).round(5).tolist(),
                 height_per_length=round(float(model.extents[1]/model.extents[2]), 5))
    out = path.parent / "maps"
    out.mkdir()
    for key, data in files.items():
        (out/key).write_bytes(data)
    (out/"bake.json").write_text(json.dumps(stats, indent=2))
    print(stats)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("model", type=Path)
    parser.add_argument("source", type=Path)
    parser.add_argument("--color", action="store_true")
    args = parser.parse_args()
    inspect(args.model, args.source, args.color)
