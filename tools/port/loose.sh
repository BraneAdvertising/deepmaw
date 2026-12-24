#!/bin/bash
# Engine calls whose optional container (Array, Dictionary) is left out: the C# layer of the engine makes one and nothing holds it while the engine uses it. In optimised code that is a crash now and then (docs/AI_LOG.md, 24 December).
# bash tools/port/loose.sh   FAILs when the game calls one directly. The names come from GodotSharp.dll 4.8 (every public method with an optional parameter of Godot.Collections); look again when the engine is changed.
cd "$(dirname "$0")/../../godot/game"; bad=0
no() { grep -rnE "$1" . --include=*.cs | grep -vE "World/MeshTools.cs|$2" | cut -c1-200 | grep . && { echo "FAIL $3"; bad=1; }; }
no "\.(Mesh)?AddSurfaceFromArrays\(|ImporterMesh|\.AddTriangleFan\(" "^$" "use mesh.Surface(...) of World/MeshTools.cs"
no "LoadThreadedGetStatus\(" "^$" "use Held.LoadStatus(...) of World/MeshTools.cs"
no "\.AppendFrom\(" "^$" "use tool.Append(...) of World/MeshTools.cs"
no "RayQueryParameters[23]D\.Create\(|\.AddUserSignal\(|\.PropagateCall\(|OS\.Execute\(|AddCustomMonitor\(|PhysicalBonesStartSimulation\(|(Render|Compute)PipelineCreate\(|\.TextureCreate\(|DrawListBeginSplit\(|CameraSetXRProjections\(|ShapedTextAddString\(|ShapedSetSpanUpdateFont\(|AudioStreamWav\.LoadFrom|DpiTexture\.CreateFromString|ProfilerEnable\(|WebRtc|[Ee]xpression\w*\.Execute\(" "^$" "pass every container yourself and hold it (GC.KeepAlive), then name the file here"
# import settings glued together by a merge: two heads in one file (24 December, eight jellies)
two=$(grep -rc "^\[remap\]" .. --include=*.import | grep -v ":[01]$"); [ -n "$two" ] && { echo "$two" | head -5; echo "FAIL two sets of import settings in one file"; bad=1; }
[ $bad = 0 ] && echo "LOOSE PASS"; exit $bad
#!/bin/bash
# Engine calls whose optional container (Array, Dictionary) is left out: the C# layer of the engine makes one and nothing holds it while the engine uses it. In optimised code that is a crash now and then (docs/AI_LOG.md, 24 December).
# bash tools/port/loose.sh   FAILs when the game calls one directly. The names come from GodotSharp.dll 4.8 (every public method with an optional parameter of Godot.Collections); look again when the engine is changed.
cd "$(dirname "$0")/../../godot/game" || { echo "FAIL no godot/game here"; exit 1; }; bad=0; N=$(find . -name "*.cs" | wc -l); [ $N -gt 50 ] || { echo "FAIL only $N files to look through"; exit 1; }
no() { grep -rnE "$1" . --include=*.cs | grep -vE "World/MeshTools.cs|$2" | cut -c1-200 | grep . && { echo "FAIL $3"; bad=1; }; }
no "\.(Mesh)?AddSurfaceFromArrays\(|ImporterMesh|\.AddTriangleFan\(" "^$" "use mesh.Surface(...) of World/MeshTools.cs"
no "LoadThreadedGetStatus\(" "^$" "use Held.LoadStatus(...) of World/MeshTools.cs"
no "\.AppendFrom\(" "^$" "use tool.Append(...) of World/MeshTools.cs"
no "RayQueryParameters[23]D\.Create\(|\.AddUserSignal\(|\.PropagateCall\(|OS\.Execute\(|AddCustomMonitor\(|PhysicalBonesStartSimulation\(|(Render|Compute)PipelineCreate\(|\.TextureCreate\(|DrawListBeginSplit\(|CameraSetXRProjections\(|ShapedTextAddString\(|ShapedSetSpanUpdateFont\(|AudioStreamWav\.LoadFrom|DpiTexture\.CreateFromString|ProfilerEnable\(|WebRtc|[Ee]xpression\w*\.Execute\(" "^$" "pass every container yourself and hold it (GC.KeepAlive), then name the file here"
# import settings glued together by a merge: two heads in one file (24 December, eight jellies)
two=$(grep -rc "^\[remap\]" .. --include=*.import | grep -v ":[01]$"); [ -n "$two" ] && { echo "$two" | head -5; echo "FAIL two sets of import settings in one file"; bad=1; }
[ $bad = 0 ] && echo "LOOSE PASS"; exit $bad
