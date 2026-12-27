#!/bin/bash
# Builds the game:  bash tools/port/setup.sh templates  (once), then  bash tools/port/game.sh
# Result: godot/out/build/DEEPMAW-windows.zip (unpack, double click DEEPMAW.exe) and the same game for Linux in out/build/linux. Nothing of it is committed.
set -e
bash "$(dirname "$0")/loose.sh"; cd "$(dirname "$0")/../../godot"; . ~/.dmport/env.sh; B=$PWD/out/build; rm -rf "$B"; mkdir -p "$B/windows" "$B/linux"; touch out/.gdignore
echo "$(git rev-parse --short HEAD) $(date -u +%Y-%m-%d)" > build.txt
# (the settings are put back when it ends, however it ends)
trap 'cp "$B/../export_presets.keep" "$B/../../export_presets.cfg"; git -C "$B/../.." update-index --no-skip-worktree export_presets.cfg' EXIT; cp export_presets.cfg out/export_presets.keep
git update-index --skip-worktree export_presets.cfg   # nobody commits the list of one build: it once kept the reef out of the next
rm -f assets/kaiju/*.webp assets/kaiju/*.webp.import   # left over in older copies from when these pictures were inside the .glb files; now they are in hide/, and both would be packed
python3 -I ../tools/port/bake.py
"$GODOT" --headless --path . --import >out/import.log 2>&1
python3 -I ../tools/port/unused.py
python3 -I ../tools/port/credits.py   # the credits page of the menus, from LICENSES.md and docs/PORT_SOUND.md
# not --headless: only with a renderer does the engine put the translated shaders into the package (shader_baker in export_presets.cfg); without them the first start translates about 500 on the player's PC
# .godot/exported away each time: the engine notes there what it has looked at, and then leaves the shaders out of the second package
for P in Windows Linux; do rm -rf .godot/exported; xvfb-run -a "$GODOT" --path . --audio-driver Dummy --export-release $P >"out/export-$P.log" 2>&1 || true; n=$(grep -ac "Storing File: res://.godot/shader_cache" "out/export-$P.log" || true); echo "$P: $n translated shaders"; [ "$n" -ge 200 ] || { echo "FAILED: no translated shaders in the package: $P"; exit 1; }; if grep -E "^ERROR|error CS|Exception" "out/export-$P.log" | sort -u | head -8 | grep .; then echo "FAILED: $P"; exit 1; fi; done
# the engine's C# layer does not hold what it hands to the engine; in optimised code that is a crash now and then (tools/port/keepalive)
dotnet run --project ../tools/port/keepalive "$B"/*/data_*/GodotSharp.dll || { echo "FAILED: repairing GodotSharp.dll"; exit 1; }
python3 -I ../tools/port/slim.py "$B/windows/DEEPMAW.pck"; python3 -I ../tools/port/slim.py "$B/linux/deepmaw.pck"; dotnet run --project ../tools/port/prune "$B/windows" "$B/linux"   # the big pictures as small originals; the game packs them at its first start
# and the game must still start and play with it: a repair that breaks it stops here, NOTEST or not (after slim.py, which puts the monsters in)
T=$(mktemp -d); XDG_DATA_HOME=$T timeout 240 "$B/linux/deepmaw.x86_64" --headless --audio-driver Dummy -- --play --mode=free --bot --quality=low --playfor=5 >out/start.log 2>&1 || true; rm -rf "$T"
if grep -qE "^ERROR|Exception" out/start.log || ! grep -q "^PLAYED" out/start.log; then echo "FAILED: the packed game does not play with the repaired library, see godot/out/start.log"; grep -m3 -E "^ERROR|Exception" out/start.log | cut -c1-200; exit 1; fi; echo "starts and plays with the repaired library"
for P in windows linux; do python3 -I ../tools/port/licences.py "$B/$P/LICENCES.txt" --crlf || exit 1; done
# the packed game itself must show a picture of three modes without an error in its log (once it was silent: the sounds were not in the package)
if [ -z "$NOTEST" ]; then T=$(mktemp -d); for M in free story survival; do ( P=$PWD/out/check-$M; rm -f $P.png; XDG_DATA_HOME=$T timeout ${WAIT:-420} xvfb-run -a -s "-screen 0 640x360x24" "$B/linux/deepmaw.x86_64" --audio-driver Dummy -- --play $([ $M = story ] && echo --story=spawn || echo --mode=$M) --bot --quality=low --size=640x360 $([ $M = story ] && echo --after=25 --uishot=$P.png || echo --after=2 --shot=$P.png) > $P.log 2>&1 || true ); done; rm -rf "$T"   # the first of them prepares the pictures as at a first start, the others find them
  for M in free story survival; do if [ ! -s out/check-$M.png ] || grep "^ERROR\|sound pack\|not packed" out/check-$M.log | grep -v "ERROR: BUG"; then echo "FAILED: the packed game, mode $M, see godot/out/check-$M.log"; exit 1; fi; [ $M != story ] || grep -qE "^READY [0-9]+ ms, chapter 1," out/check-$M.log || { echo "FAILED: the packed game did not open the story"; exit 1; }; echo "packed game plays: $M"; done; fi
rm -f build.txt; sed 's/$/\r/' ../tools/port/pack/README.txt > "$B/windows/README.txt"; cp "../tools/port/pack/Speed test.cmd" "$B/windows/"
cd "$B/windows"; python3 -I - "$B" <<'P'
import sys,os,zipfile
z=zipfile.ZipFile(os.path.join(sys.argv[1],'DEEPMAW-windows.zip'),'w',zipfile.ZIP_DEFLATED,compresslevel=9)
for d,_,fs in os.walk('.'):
    for f in fs: z.write(os.path.join(d,f),os.path.relpath(os.path.join('DEEPMAW',d,f)))
P
ls -la "$B" "$B/windows" "$B/linux" | grep -v "^total\|^d"
[ -n "$NOTEST" ] || bash "$(dirname "$B")/../../tools/port/packed.sh"   # NOTEST=1 leaves the check out
[ -n "$NOTEST" ] || bash "$(dirname "$B")/../../tools/port/title_check.sh" "$B/linux/deepmaw.x86_64"
