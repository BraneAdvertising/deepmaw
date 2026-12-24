#!/bin/bash
# Gets the free tools of the Godot version into ~/.dmport (outside the repo). Usage: bash tools/port/setup.sh [templates [mac]]
#   "templates mac" also fetches what the Mac app needs: Godot's Mac template and rcodesign (free, MPL-2.0, a tool only, nothing of it goes into the game)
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
if [ "$2" = mac ]; then T=$D/data/godot/export_templates/$V.stable.mono; [ -s $T/macos.zip ] || python3 -I -c "import zipfile,sys;open(sys.argv[2]+'/macos.zip','wb').write(zipfile.ZipFile(sys.argv[1]).read('templates/macos.zip'))" dl/tpl.zip $T
  if [ ! -x rcodesign/rcodesign ]; then curl -fsSL -o dl/rcodesign.tgz https://github.com/indygreg/apple-platform-rs/releases/download/apple-codesign%2F0.29.0/apple-codesign-0.29.0-x86_64-unknown-linux-musl.tar.gz
    echo "dbe85cedd8ee4217b64e9a0e4c2aef92ab8bcaaa41f20bde99781ff02e600002  dl/rcodesign.tgz" | sha256sum -c --quiet; mkdir -p rcodesign; tar xzf dl/rcodesign.tgz -C rcodesign --strip-components 1; fi
fi
# a software graphics card for machines without one: Mesa's lavapipe (the browser's SwiftShader cannot open a window)
ls /usr/share/vulkan/icd.d/lvp_icd*.json >/dev/null 2>&1 || { apt-get update -q >/dev/null 2>&1; apt-get install -y -q mesa-vulkan-drivers >/dev/null 2>&1; } || true
I=$(ls /usr/share/vulkan/icd.d/lvp_icd*.json 2>/dev/null | head -1)
cat > env.sh <<P
export GODOT="$B" DOTNET_ROOT=$D/dotnet PATH=$D/dotnet:\$PATH DOTNET_CLI_TELEMETRY_OPTOUT=1 XDG_DATA_HOME=$D/data XDG_CONFIG_HOME=$D/cfg ${I:+VK_ICD_FILENAMES=$I}
P
. ./env.sh; "$GODOT" --version | tail -1; dotnet --version
