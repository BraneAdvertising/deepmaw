"""Check an offline weight directory or resume missing files from the recorded public revisions."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
from urllib.parse import urlsplit


def verify(file, entry):
    if file.stat().st_size != entry["size"]:
        raise ValueError(f"Wrong file size for {file}")
    with file.open("rb") as f:
        if hashlib.file_digest(f, "sha256").hexdigest() != entry["sha256"]:
            raise ValueError(f"Checksum mismatch for {file}")
    print("PASS", file.name, flush=True)


def install(root, cache, fetch):
    catalog = json.loads((root / "manifest.json").read_text())
    for key, entry in catalog.items():
        url = urlsplit(entry["url"])
        dest = cache / key
        if (url.scheme != "https" or url.netloc != "huggingface.co" or
                not dest.resolve().is_relative_to(cache.resolve())):
            raise ValueError(f"Invalid catalog entry {key}")
        if dest.exists() or not fetch:
            verify(dest, entry)
            continue
        dest.parent.mkdir(exist_ok=True, parents=True)
        tmp = dest.with_suffix(dest.suffix + ".partial")
        if not tmp.exists() or tmp.stat().st_size < entry["size"]:
            subprocess.run(["curl", "--proto", "=https", "--proto-redir", "=https", "--fail",
                            "--location", "--retry", "6", "--retry-all-errors", "--continue-at", "-",
                            "--output", str(tmp), entry["url"]], check=True)
        verify(tmp, entry)
        dest.hardlink_to(tmp)
        tmp.unlink()
    for file in (root / "config").glob("*/*.json"):
        dest = cache / file.relative_to(root/"config")
        if not dest.exists() and fetch:
            dest.parent.mkdir(exist_ok=True, parents=True)
            with file.open("rb") as source, dest.open("xb") as target:
                shutil.copyfileobj(source, target)
        if file.read_bytes() != dest.read_bytes():
            raise ValueError(f"Configuration mismatch for {dest}")
    print("PASS", len(catalog), "weight files and matching configuration")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path, help="Contains manifest.json and config")
    parser.add_argument("cache", type=Path)
    parser.add_argument("--fetch", action="store_true", help="Download missing files only")
    args = parser.parse_args()
    install(args.root, args.cache, args.fetch)
