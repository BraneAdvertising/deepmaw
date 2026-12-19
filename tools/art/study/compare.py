"""Check camera equivalence, measure silhouette overlap and build a local contact sheet."""
import argparse
import html
import json
from pathlib import Path

import numpy as np
from PIL import Image

VIEWS = {
    "quarter": "Three-quarter", "right": "Right", "left": "Left",
    "front": "Front", "rear": "Rear", "overhead": "Overhead",
    "face": "Head · right", "reverse": "Head · left", "haunches": "Hind legs",
}


def mask(path, width=800):
    # Resample only binary occupancy for scoring. Keep proportions and align the lowest foot.
    with Image.open(path) as im:
        a = np.array(im.getchannel("A")) > 127
    y, x = np.nonzero(a)
    if not len(y):
        raise ValueError(f"Empty alpha mask in {path}")
    a = a[y.min():y.max()+1, x.min():x.max()+1]
    ratio = a.shape[0]/a.shape[1]
    scale = a.shape[1]/width
    xs = np.floor((np.arange(width)+.5)*scale).astype(int)
    ys = np.floor((np.arange(width)+.5)*scale).astype(int)
    inside = ys < a.shape[0]
    pixels = np.zeros((width, width), dtype=bool)
    pixels[inside] = a[::-1][ys[inside, None], xs[None, :]]
    return pixels, ratio


def score(ref, path):
    test, ratio = mask(path)
    return dict(height_per_width=ratio, iou=float((ref & test).sum() / (ref | test).sum()))


def measure(root, records):
    refs = [mask(root / "inputs" / (n + ".png")) for n in ["color", "clay"]]
    info = {"color_height_per_width": refs[0][1], "clay_vs_color": score(refs[0][0], root/"inputs/clay.png")}
    cameras = {}
    for record in records:
        directory = root / record["path"]
        item = info[record["path"]] = {}
        for name in VIEWS:
            meta = json.loads((directory / (name + ".json")).read_text())
            image = directory / (name + ".png")
            with Image.open(image) as im:
                camera = {key: meta[key] for key in ["camera", "width", "samples", "seed"]}
                camera.update(size=im.size)
                if camera != cameras.setdefault(name, camera):
                    raise ValueError(f"Camera mismatch in {image}")
                if name in ("face", "reverse", "haunches"):
                    continue
                a = np.asarray(im.getchannel("A")) > 127
                if not a.any() or any(edge.any() for edge in (a[0], a[-1], a[:, 0], a[:, -1])):
                    raise ValueError(f"Missing or clipped subject in {image}")
            if name == "quarter":
                item.update(score(refs[1][0], image))
        metrics = directory / "model.metrics.json"
        if metrics.exists():
            stats = json.loads(metrics.read_text())
            for key in ("triangles", "components", "boundary_edges", "nonmanifold_edges",
                        "dimensions_per_length", "mirrored_distance_per_length_median_p95"):
                item[key] = stats[key]
        print(record["path"], f"{item['iou']:.3f}", item.get("triangles", "studio"))
    print("PASS matched cameras and full-frame bounds", len(records), "subjects", len(cameras), "angles")
    return info


def build(records, info, title):
    template = Path(__file__).with_name("gallery.html").read_text()
    data = [dict(r, **info[r["path"]]) for r in records]
    payload = json.dumps({"rows": data, "views": VIEWS}, ensure_ascii=False).replace("<", "\\u003c")
    return template.replace("{{title}}", html.escape(title)).replace("{{data}}", payload)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("manifest", type=Path, help="JSON with title and rows, next to inputs and results")
    parser.add_argument("--out", default="index")
    args = parser.parse_args()
    root = args.manifest.parent
    spec = json.loads(args.manifest.read_text())
    rows = spec["rows"]
    info = measure(root, rows)
    page = build(rows, info, spec["title"])
    with (root / (args.out + ".html")).open("x") as f:
        f.write(page)
    with (root / (args.out + ".json")).open("x") as f:
        json.dump(info, f, indent=2)
