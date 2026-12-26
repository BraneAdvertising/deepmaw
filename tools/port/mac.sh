#!/bin/bash
# Builds the game for the Mac, on Linux and free of cost:  bash tools/port/setup.sh templates mac  (once), then  bash tools/port/mac.sh
# Result: godot/out/mac/DEEPMAW-mac.zip, one app for Apple's and Intel's processors, with an ad-hoc signature (rcodesign): no account, no notarization, so the player has to allow the first start (tools/port/pack/README-mac.txt). Nothing of it is committed.
# Godot exports the Intel app; the arm64 half (the engine from the template, .NET published here) is joined to it. Asked for both at once Godot demands every picture a second time as ETC2/ASTC; Macs of both kinds read BC7 and S3TC, and the engine asks the card which it can.
set -e
bash "$(dirname "$0")/loose.sh"; cd "$(dirname "$0")/../../godot"; . ~/.dmport/env.sh; O=$PWD/out/mac; A=$O/DEEPMAW.app; R=$HOME/.dmport/rcodesign/rcodesign; TPL=$XDG_DATA_HOME/godot/export_templates/4.8.stable.mono/macos.zip; t0=$SECONDS
[ -x "$R" ] && [ -s "$TPL" ] || { echo "FAILED: first bash tools/port/setup.sh templates mac"; exit 1; }
rm -rf "$O"; mkdir -p "$O"; touch out/.gdignore; echo "$(git rev-parse --short HEAD) $(date -u +%Y-%m-%d)" > build.txt
trap 'cp "$O/../export_presets.keep" "$O/../../export_presets.cfg"; rm -f "$O/../../build.txt"; git -C "$O/../.." update-index --no-skip-worktree export_presets.cfg' EXIT; cp export_presets.cfg out/export_presets.keep; git update-index --skip-worktree export_presets.cfg
rm -f assets/kaiju/*.webp assets/kaiju/*.webp.import
"$GODOT" --headless --path . --import >out/import.log 2>&1
python3 -I ../tools/port/unused.py; python3 -I ../tools/port/credits.py; rm -rf .godot/exported
"$GODOT" --headless --path . --export-release macOS "$A" >out/export-macOS.log 2>&1 || true
if grep -E "^ERROR|error CS|Exception" out/export-macOS.log | sort -u | head -8 | grep . || [ ! -d "$A/Contents/MacOS" ]; then echo "FAILED: export, see godot/out/export-macOS.log"; exit 1; fi
echo "exported after $((SECONDS - t0)) s"; C=$A/Contents; X=$C/Resources/data_DEEPMAW_macos_x86_64; [ -d "$X" ] || { echo "FAILED: no .NET for Intel in the app"; find "$C" -maxdepth 2; exit 1; }
# the other processor
dotnet publish DEEPMAW.csproj -c ExportRelease -r osx-arm64 --self-contained true -p:GodotTargetPlatform=macos -p:DebugType=None -p:DebugSymbols=false -o "$C/Resources/data_DEEPMAW_macos_arm64" >out/publish-arm64.log 2>&1 || { tail -5 out/publish-arm64.log; echo "FAILED: .NET for arm64"; exit 1; }
E=$(ls "$C/MacOS" | head -1); unzip -p "$TPL" macos_template.app/Contents/MacOS/godot_macos_release.arm64 > "$O/arm64"; "$R" macho-universal-create -o "$O/both" "$C/MacOS/$E" "$O/arm64" >/dev/null 2>&1; mv "$O/both" "$C/MacOS/$E"; rm "$O/arm64"; chmod 755 "$C/MacOS/$E"
dotnet run --project ../tools/port/keepalive "$C"/Resources/data_*/GodotSharp.dll || { echo "FAILED: repairing GodotSharp.dll"; exit 1; }
python3 -I ../tools/port/slim.py "$C/Resources/DEEPMAW.pck"; dotnet run --project ../tools/port/prune "$C/Resources"
python3 -I ../tools/port/licences.py "$C/Resources/LICENCES.txt" || exit 1
python3 -I - "$C/Info.plist" <<'P'
import plistlib, sys
p = plistlib.load(open(sys.argv[1], 'rb')); p['LSArchitecturePriority'] = ['arm64', 'x86_64']; p['LSMinimumSystemVersion'] = '14.0'; p['LSMinimumSystemVersionByArchitecture'] = {'arm64': '14.0', 'x86_64': '14.0'}   # .NET 10 asks for macOS 14
p['NSLocalNetworkUsageDescription'] = 'To play together with friends in the same house, DEEPMAW looks for their computers on your network.'
p['NSMicrophoneUsageDescription'] = 'To talk with friends in a match. The microphone stays off until you switch it on in the settings; nothing is recorded.'
p['LSApplicationCategoryType'] = 'public.app-category.action-games'; p['NSHighResolutionCapable'] = True; p['GCSupportsControllerUserInteraction'] = True; plistlib.dump(p, open(sys.argv[1], 'wb'))
P
"$R" sign --entitlements-xml-file ../tools/port/mac.entitlements "$A" >out/sign.log 2>&1 || { tail -5 out/sign.log; echo "FAILED: signature"; exit 1; }
cp ../tools/port/pack/README-mac.txt "$O/README.txt"; cp "$C/Resources/LICENCES.txt" "$O/"; cd "$O"; python3 -I - <<'P'
import os, zipfile
z = zipfile.ZipFile('DEEPMAW-mac.zip', 'w', zipfile.ZIP_DEFLATED, compresslevel=9); z.write('README.txt'); z.write('LICENCES.txt')
for d, _, fs in os.walk('DEEPMAW.app'):
    for f in fs: z.write(os.path.join(d, f))   # keeps the right to be run
P
cd ../..; python3 -I ../tools/port/mac_check.py "$O/DEEPMAW-mac.zip" "$R"; echo "$(du -m "$O/DEEPMAW-mac.zip" | cut -f1) MB, built in $((SECONDS - t0)) s"
