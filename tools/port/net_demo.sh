#!/bin/bash
# Builds a project that holds only the online lane's part (core/Net, game/Net, demo/online.tscn), so it runs whatever state the others are in.   bash tools/port/net_demo.sh DIR   then: $GODOT --path DIR demo/online.tscn -- --host
set -e; R=$(cd "$(dirname "$0")/../.." && pwd); D=${1:?folder}; mkdir -p "$D/core" "$D/game" "$D/demo"; ln -sfn "$R/godot/core/Net" "$D/core/Net"; ln -sfn "$R/godot/game/Net" "$D/game/Net"; cp "$R/godot/demo/online.tscn" "$D/demo/"
cat > "$D/project.godot" <<P
config_version=5
[application]
config/name="Online demo"
run/main_scene="res://demo/online.tscn"
config/features=PackedStringArray("4.8", "C#", "Forward Plus")
[display]
window/size/viewport_width=960
window/size/viewport_height=540
[dotnet]
project/assembly_name="OnlineDemo"
P
cat > "$D/OnlineDemo.csproj" <<P
<Project Sdk="Godot.NET.Sdk/4.8.0"><PropertyGroup><TargetFramework>net10.0</TargetFramework><EnableDynamicLoading>true</EnableDynamicLoading><Nullable>enable</Nullable><RootNamespace>Deepmaw</RootNamespace></PropertyGroup></Project>
P
. ~/.dmport/env.sh; N=$(dirname "$GODOT")/GodotSharp/Tools/nupkgs
cat > "$D/nuget.config" <<P
<configuration><packageSources><add key="godot" value="$N" /></packageSources></configuration>
P
cd "$D"; dotnet build -v q -c Debug 2>&1 | grep -E "error|Error" | sort -u | head -20; timeout 100 "$GODOT" --headless --path . --import >/dev/null 2>&1 || true; ls .godot/mono/temp/bin/Debug/OnlineDemo.dll
