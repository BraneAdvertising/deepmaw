#!/bin/bash
# Models of known quality for the judge (CC0, Poly Haven, made by artists from photographs): kept outside the repository in ~/.dmport/known, never in the game.
D=~/.dmport/known; mkdir -p "$D"
for a in fire_hydrant painted_wooden_bench plastic_monobloc_chair_01 ArmChair_01 boombox wooden_bucket_01; do
  [ -s "$D/$a/$a.gltf" ] && continue; mkdir -p "$D/$a"
  curl -sf -m 60 -A "Mozilla/5.0" "https://api.polyhaven.com/files/$a" | python3 -Ic '
import json,sys
g=json.load(sys.stdin)["gltf"]["1k"]["gltf"]; print(g["url"], sys.argv[1]+".gltf")
for k,v in g["include"].items(): print(v["url"], k)' "$a" | while read -r url to; do case "$to" in *..*|/*) continue;; esac; mkdir -p "$D/$a/$(dirname "$to")"; curl -sf -m 120 -A "Mozilla/5.0" -o "$D/$a/$to" "$url" || echo "FAIL $url"; done
done
du -sh "$D"/*
