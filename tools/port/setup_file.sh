#!/bin/bash
# One setup file for Windows from the package game.sh has built: [B=folder of the package] bash tools/port/setup_file.sh [OUT.exe]
# Needs makensis (nsis) and 7z. About six minutes on one core. Afterwards every file is unpacked again and compared with the package.
# Not proven here: that it runs on a real Windows PC.
set -e; cd "$(dirname "$0")/../.."; B=${B:-$PWD/godot/out/build/windows}; O=${1:-$PWD/godot/out/build/DEEPMAW-setup.exe}
for p in makensis 7z; do command -v $p >/dev/null || { echo "STOP: $p is missing (apt-get install nsis p7zip-full)"; exit 1; }; done
[ -f "$B/DEEPMAW.pck" ] || { echo "STOP: no package in $B, run tools/port/game.sh first"; exit 1; }
V=$(sed -n '1s/.*version \([0-9][0-9]*\).*/\1/p' "$B/README.txt"); [ -n "$V" ] || { echo "STOP: no version in the first line of README.txt"; exit 1; }
nice makensis -V2 "-DVER=$V" "-DSRC=$B" "-DOUT=$O" tools/port/pack/setup.nsi
T=$(mktemp -d); trap 'rm -rf "$T"' EXIT; 7z x -y -bso0 -bsp0 "-o$T" "$O"; rm -rf "$T/\$PLUGINSDIR" "$T/Remove DEEPMAW.exe"
diff -rq "$T" "$B" || { echo "STOP: the setup file does not hold what the package holds"; exit 1; }
echo "SETUP PASS version $V, $(find "$B" -type f | wc -l) files the same, $(stat -c %s "$O") bytes"
