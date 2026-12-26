#!/bin/bash
# Do a Mac's kind of processor and an old PC work out the same matches as this one?  bash tools/port/arm.sh [parts of net_test ...]   (default: prints hunts sizes; whole evenings: houses fights tale make parties)
# net_test is built for arm64 and runs under qemu, about ten times slower, and once more here with every special instruction of the processor switched off. Host and guests are both in it: line for line the same means a mixed match is the same too.
# Needs, once: apt-get install qemu-user-static libc6-arm64-cross libstdc++6-arm64-cross libgcc-s1-arm64-cross. It does not show a real Mac: docs/PORT.md, "Windows with a Mac".
. ~/.dmport/env.sh; cd "$(dirname "$0")/../.."; W=$(mktemp -d); trap 'rm -rf "$W"' EXIT; bad=0; command -v qemu-aarch64-static >/dev/null || { echo "FAIL  no qemu: see the head of this file"; exit 2; }
dotnet publish tools/port/net_test/net_test.csproj -c Release -r linux-arm64 --self-contained true -p:InvariantGlobalization=true -o "$W/arm" >"$W/log" 2>&1 && dotnet publish tools/port/net_test/net_test.csproj -c Release -o "$W/here" >>"$W/log" 2>&1 || { grep error "$W/log" | sort -u | head; echo "FAIL  build"; exit 2; }
rm -rf tools/port/net_test/bin/Release/net10.0/linux-arm64; plain() { sed -E 's/[0-9.]+ ms//g'; }
for p in ${@:-prints hunts sizes}; do
  dotnet "$W/here/net_test.dll" $p 2>/dev/null | plain > "$W/a" & DOTNET_EnableHWIntrinsic=0 dotnet "$W/here/net_test.dll" $p 2>/dev/null | plain > "$W/b" & DOTNET_TieredCompilation=0 qemu-aarch64-static -L /usr/aarch64-linux-gnu "$W/arm/net_test" $p 2>/dev/null | plain > "$W/c"; wait
  for k in b:"no special instructions" c:arm64; do n=$(diff "$W/a" "$W/${k%%:*}" | grep -c '^[<>]'); [ $n = 0 ] && [ -s "$W/a" ] && w=PASS || { w=FAIL; bad=1; }; echo "$w  $p, ${k#*:}: $n of $(wc -l < "$W/a") lines differ"; [ $n = 0 ] || diff "$W/a" "$W/${k%%:*}" | head -4 | cut -c1-240; done
done; exit $bad
