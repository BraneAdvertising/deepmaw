#!/bin/bash
# Gets the free tools of the Godot version into ~/.dmport (outside the repo). Usage: bash tools/port/setup.sh [templates]
#   . ~/.dmport/env.sh   then: $GODOT --path godot   (draws in software on a virtual screen: xvfb-run -a $GODOT --path godot --audio-driver Dummy)
# "templates" also fetches the export templates (1.2 GB download), needed only to build the Windows / Linux game.
set -e
V=4.8; D=$HOME/.dmport; mkdir -p $D/dl; cd $D
get() { [ -s dl/$2 ] || curl -fsSL -o dl/$2 "https://downloads.godotengine.org/?version=$V&flavor=stable&slug=$1&platform=$3"; }
( get mono_linux_x86_64.zip ed.zip linux.64; [ -d ed ] || python3 -I -c "import zipfile;zipfile.ZipFile('dl/ed.zip').extractall('ed')" ) &
( [ -x dotnet/dotnet ] || { curl -fsSL -o dl/dotnet-install.sh https://dot.net/v1/dotnet-install.sh; bash dl/dotnet-install.sh --channel 10.0 --install-dir $D/dotnet >/dev/null; } ) &
if [ "$1" = templates ]; then get mono_export_templates.tpz tpl.zip templates & fi
wait
B=$(find $D/ed -name 'Godot*x86_64' -type f | head -1); chmod +x "$B"
if [ "$1" = templates ]; then T=$D/data/godot/export_templates/$V.stable.mono; mkdir -p $T; python3 -I - dl/tpl.zip $T <<'P'
import zipfile,sys,os
z=zipfile.ZipFile(sys.argv[1])
for n in z.namelist():
    b=os.path.basename(n)
    if (b.startswith(('windows_','linux_')) and 'x86_64' in b) or b=='version.txt': open(os.path.join(sys.argv[2],b),'wb').write(z.read(n))
P
fi
# Mesa's software Vulkan (llvmpipe), unpacked beside the rest: Chromium's own software driver cannot open windows, and Godot then falls back to OpenGL without saying much
if [ ! -s lvp/lvp.json ]; then mkdir -p lvp; ( cd lvp; ls *.deb >/dev/null 2>&1 || { apt-get update >/dev/null 2>&1; apt-get download mesa-vulkan-drivers >/dev/null 2>&1; }; dpkg-deb -x *.deb x; sed "s#\"library_path\": \".*\"#\"library_path\": \"$(find $PWD/x -name libvulkan_lvp.so)\"#" $(find x -name 'lvp*.json') > lvp.json ) || echo "no software Vulkan: pictures will come from OpenGL"; fi
I=$D/lvp/lvp.json; [ -s "$I" ] || I=""
cat > env.sh <<P
export GODOT="$B" DOTNET_ROOT=$D/dotnet PATH=$D/dotnet:\$PATH DOTNET_CLI_TELEMETRY_OPTOUT=1 XDG_DATA_HOME=$D/data XDG_CONFIG_HOME=$D/cfg ${I:+VK_ICD_FILENAMES=$I}
P
. ./env.sh; "$GODOT" --version | tail -1; dotnet --version
