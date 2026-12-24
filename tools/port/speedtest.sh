#!/bin/bash
# Builds the speed test:  bash tools/port/setup.sh templates  (once), then  bash tools/port/speedtest.sh
# Result: godot/speedtest/out/build/DEEPMAW-speed-test-windows.zip (one .exe, unpack and double click) and the same program for Linux beside it. Nothing of it is committed.
set -e
cd "$(dirname "$0")/../../godot/speedtest"; . ~/.dmport/env.sh; B=$PWD/out/build; rm -rf "$B"; mkdir -p "$B/windows" "$B/linux"; touch out/.gdignore
[ -d .godot/imported ] || "$GODOT" --headless --path . --import >out/import.log 2>&1
for P in Windows Linux; do "$GODOT" --headless --path . --export-release $P >"out/export-$P.log" 2>&1 || true; if grep -E "^ERROR|error CS|Exception" "out/export-$P.log"; then echo "FAILED: $P"; exit 1; fi; done
cp LICENCES.txt "$B/windows/"; cp LICENCES.txt "$B/linux/"; cd "$B/windows"; python3 -I - "$B" <<'P'
import sys,os,zipfile
z=zipfile.ZipFile(os.path.join(sys.argv[1],'DEEPMAW-speed-test-windows.zip'),'w',zipfile.ZIP_DEFLATED,compresslevel=9)
for f in os.listdir('.'): z.write(f)
P
ls -la "$B" "$B/windows" "$B/linux" | grep -v "^total\|^d"
#!/bin/bash
# Builds the speed test:  bash tools/port/setup.sh templates  (once), then  bash tools/port/speedtest.sh
# Result: godot/speedtest/out/build/DEEPMAW-speed-test-windows.zip (one .exe, unpack and double click) and the same program for Linux beside it. Nothing of it is committed.
set -e
cd "$(dirname "$0")/../../godot/speedtest"; . ~/.dmport/env.sh; B=$PWD/out/build; rm -rf "$B"; mkdir -p "$B/windows" "$B/linux"; touch out/.gdignore
[ -d .godot/imported ] || "$GODOT" --headless --path . --import >out/import.log 2>&1
for P in Windows Linux; do "$GODOT" --headless --path . --export-release $P >"out/export-$P.log" 2>&1 || true; if grep -E "^ERROR|error CS|Exception" "out/export-$P.log"; then echo "FAILED: $P"; exit 1; fi; done
for f in "$B/windows"/*.exe "$B/linux"/*; do [ -s "$f" ] || { echo "FAILED: no program in $(dirname "$f")"; exit 1; }; done; cp LICENCES.txt "$B/windows/"; cp LICENCES.txt "$B/linux/"; cd "$B/windows"; python3 -I - "$B" <<'P'
import sys,os,zipfile
z=zipfile.ZipFile(os.path.join(sys.argv[1],'DEEPMAW-speed-test-windows.zip'),'w',zipfile.ZIP_DEFLATED,compresslevel=9)
for f in os.listdir('.'): z.write(f)
P
ls -la "$B" "$B/windows" "$B/linux" | grep -v "^total\|^d"
