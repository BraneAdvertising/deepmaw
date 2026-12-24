#!/bin/bash
# Builds the game:  bash tools/port/setup.sh templates  (once), then  bash tools/port/game.sh
# Result: godot/out/build/DEEPMAW-windows.zip (unpack, double click DEEPMAW.exe) and the same game for Linux in out/build/linux. Nothing of it is committed.
set -e
cd "$(dirname "$0")/../../godot"; . ~/.dmport/env.sh; B=$PWD/out/build; rm -rf "$B"; mkdir -p "$B/windows" "$B/linux"; touch out/.gdignore
echo "$(git rev-parse --short HEAD) $(date -u +%Y-%m-%d)" > build.txt
rm -f assets/kaiju/*.webp assets/kaiju/*.webp.import   # left over in older copies from when these pictures were inside the .glb files; now they are in hide/, and both would be packed
python3 -I ../tools/port/pictures.py; "$GODOT" --headless --path . --import >out/import.log 2>&1
python3 ../tools/port/textures.py; "$GODOT" --headless --path . --import >out/import.log 2>&1
# the monsters' 150 to 180 meshes each are joined here once instead of at every start (game/Kaiju/KaijuBake.cs); taken away again at the end, a working copy uses the .glb
trap 'rm -rf "$B/../../assets/kaiju/joined"; git -C "$B/../.." checkout -q -- assets/kaiju/hide; cp "$B/../export_presets.keep" "$B/../../export_presets.cfg"' EXIT; cp export_presets.cfg out/export_presets.keep; python3 -I ../tools/port/unused.py; dotnet build -v q -p:Optimize=true >out/bake.log 2>&1; "$GODOT" --headless --path . res://demo/bake.tscn >>out/bake.log 2>&1 || true; grep -q "BAKED 16 forms, 0 failed" out/bake.log || { echo "FAILED: joining the monsters, see godot/out/bake.log"; exit 1; }
for P in Windows Linux; do "$GODOT" --headless --path . --export-release $P >"out/export-$P.log" 2>&1 || true; if grep -E "^ERROR|error CS|Exception" "out/export-$P.log" | sort -u | head -8 | grep .; then echo "FAILED: $P"; exit 1; fi; done
for P in windows linux; do { sed 's/DEEPMAW Speed Test/DEEPMAW/' speedtest/LICENCES.txt; echo; echo "Everything made by others that is in the game:"; echo; cat LICENSES.md; } | sed 's/$/\r/' > "$B/$P/LICENCES.txt"; done
# the packed game itself must show a picture of three modes without an error in its log (once it was silent: the sounds were not in the package)
if [ -z "$NOTEST" ]; then for M in free story survival; do ( T=$(mktemp -d); P=$PWD/out/check-$M; rm -f $P.png; XDG_DATA_HOME=$T timeout 150 xvfb-run -a -s "-screen 0 640x360x24" "$B/linux/deepmaw.x86_64" --audio-driver Dummy -- --play --mode=$M --bot --quality=low --size=640x360 --after=2 --shot=$P.png > $P.log 2>&1 || true; rm -rf "$T" ); done
  for M in free story survival; do if [ ! -s out/check-$M.png ] || grep "^ERROR\|sound pack\|not packed" out/check-$M.log | grep -v "ERROR: BUG"; then echo "FAILED: the packed game, mode $M, see godot/out/check-$M.log"; exit 1; fi; echo "packed game plays: $M"; done; fi
rm -f build.txt; sed 's/$/\r/' ../tools/port/pack/README.txt > "$B/windows/README.txt"; cp "../tools/port/pack/Speed test.cmd" "$B/windows/"
cd "$B/windows"; python3 -I - "$B" <<'P'
import sys,os,zipfile
z=zipfile.ZipFile(os.path.join(sys.argv[1],'DEEPMAW-windows.zip'),'w',zipfile.ZIP_DEFLATED,compresslevel=9)
for d,_,fs in os.walk('.'):
    for f in fs: z.write(os.path.join(d,f),os.path.relpath(os.path.join('DEEPMAW',d,f)))
P
ls -la "$B" "$B/windows" "$B/linux" | grep -v "^total\|^d"
[ -n "$NOTEST" ] || bash "$(dirname "$B")/../../tools/port/packed.sh"   # NOTEST=1 leaves the check out
