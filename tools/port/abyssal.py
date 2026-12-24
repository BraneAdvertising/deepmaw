"""Adapt the browser's single armoured Abyssal to the native pose and shader inputs.

Run python3 -I tools/port/abyssal.py after updating the browser assets, or
pass --check to verify the checked-in native copies without writing anything.
"""
import argparse
import json
from pathlib import Path
import struct

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "kaiju/abyssal"


def model():
    raw = (SOURCE / "abyssal.glb").read_bytes()
    size, = struct.unpack_from("<I", raw, 12)
    doc = json.loads(raw[20:20 + size])
    data = bytearray(raw[28 + size:])
    nodes = doc["nodes"]
    skin, = doc["skins"]
    by_name = {node["name"]: i for i, node in enumerate(nodes)}
    hips, chest = by_name["hips"], by_name["chest"]
    for node in nodes:
        name = node["name"]
        if name.startswith("tail_"):
            name = "tail_" + str(int(name[5:]) + 1)
        node["name"] = {"neck": "neck_1", "neck_upper": "neck_2"}.get(
            name, name.replace("arm_", "upperarm_").replace("elbow_", "forearm_"))

    # The native solver bends the back in three places. Keep every weighted
    # joint at its original bind position and append two unweighted joints.
    third = [x / 3 for x in nodes[chest]["translation"]]
    nodes[chest]["translation"] = third
    children = nodes[hips]["children"]
    children[children.index(chest)] = len(nodes)
    matrices = doc["accessors"][skin["inverseBindMatrices"]]
    view = doc["bufferViews"][matrices["bufferView"]]
    assert view["byteOffset"] == 0 and view["byteLength"] == len(skin["joints"]) * 64
    extra = bytearray()
    for i in (1, 2):
        skin["joints"].append(len(nodes))
        nodes.append(dict(name=f"spine_{i}", translation=third,
                          children=[len(nodes) + 1 if i == 1 else chest]))
        pos = [a + i * b for a, b in zip(nodes[hips]["translation"], third)]
        extra.extend(struct.pack("<16f", 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, *(-x for x in pos), 1))
    data[view["byteLength"]:view["byteLength"]] = extra
    matrices["count"] += 2
    view["byteLength"] += len(extra)
    for other in doc["bufferViews"][1:]:
        other["byteOffset"] += len(extra)
    doc["buffers"][0]["byteLength"] += len(extra)

    # Godot reads UV2 and vertex colour, but ignores the private _PULSE
    # attribute. Keep distance and blade height in UV2, seam strength in
    # seven bits of the otherwise opaque alpha, and the mouth flag in bit 7.
    assert len(doc["meshes"]) == 3
    for mesh in doc["meshes"]:
        for part in mesh["primitives"]:
            attrs = part["attributes"]
            attrs["TEXCOORD_1"] = attrs.pop("_PULSE")
            pulse, colour = [doc["accessors"][attrs[k]] for k in ("TEXCOORD_1", "COLOR_0")]
            assert pulse["count"] == colour["count"]
            assert all(a["type"] == "VEC4" and a["componentType"] == 5121 and a["normalized"]
                       for a in (colour, pulse))
            start, rgb = [doc["bufferViews"][a["bufferView"]]["byteOffset"] for a in (pulse, colour)]
            for j in range(0, 4 * pulse["count"], 4):
                distance, blade, seam, mouth = data[start + j:start + j + 4]
                assert data[rgb + j + 3] == 255 and mouth in (0, 255)
                data[rgb + j + 3] = (seam >> 1) | (mouth & 128)
                struct.pack_into("<HH", data, start + j, distance * 257, blade * 257)
            pulse.update(componentType=5123, type="VEC2")

    meta = json.dumps(doc, separators=(",", ":")).encode()
    meta += b" " * (-len(meta) % 4)
    return (struct.pack("<4sIII4s", b"glTF", 2, 28 + len(meta) + len(data), len(meta), b"JSON")
            + meta + struct.pack("<I4s", len(data), b"BIN\0") + data)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true")
    check = parser.parse_args().check
    for name, content in [
        ("assets/kaiju/abyssal.glb", model()),
        ("assets/kaiju/abyssal_scales.png", (SOURCE / "scales-256.png").read_bytes()),
        ("ui/portraits/abyssal.png", (SOURCE / "portrait.png").read_bytes()),
        ("assets/sound/abyssal_roar.mp3", (ROOT / "art/sfx/MP3/abyssal_roar_01.mp3").read_bytes()),
    ]:
        out = ROOT / "godot" / name
        if check:
            if not out.exists() or out.read_bytes() != content:
                raise SystemExit(f"FAIL {name} needs updating")
        else:
            out.write_bytes(content)
        print(f"{'PASS' if check else 'Wrote'} {name} ({len(content)} bytes)")
