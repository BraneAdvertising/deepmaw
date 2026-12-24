#!/bin/bash
# Small serial checks. Set GODOT to a Godot .NET executable to also test
# the imported project after opening it in the editor or running --import.
set -eu
cd "$(dirname "$0")/../.."
export DOTNET_PROCESSOR_COUNT=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
python3 -I tools/port/abyssal.py --check
build() {
    dotnet build "$1" -m:1 --disable-build-servers -p:UseSharedCompilation=false -p:BuildInParallel=false -v:q
}
build godot/test/CoreTests.csproj
dotnet godot/test/bin/Debug/net10.0/CoreTests.dll Abyssal
if [ -n "${GODOT:-}" ]; then
    build godot/DEEPMAW.csproj
    # Godot may exit successfully at the frame limit even if the scene never ran.
    log=$(mktemp)
    trap 'rm -f "$log"' EXIT
    "$GODOT" --headless --path godot --max-fps 12 --single-threaded-scene --quit-after 5 res://demo/abyssal.tscn >"$log" 2>&1 || { cat "$log"; exit 1; }
    cat "$log"
    grep -qx 'ABYSSAL PASS' "$log"
    if grep -Eq '^(ERROR|SHADER ERROR|SCRIPT ERROR|FAIL)' "$log"; then exit 1; fi
fi
