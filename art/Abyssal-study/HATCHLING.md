# Abyssal hatchling

[Open the offline turntable](local/hatchling/final/Delivery/index.html) · [Inspect the walk](local/hatchling/final/Delivery/Walk.mp4) · [Inspect the run](local/hatchling/final/Delivery/Run.mp4) · [Inspect the swim](local/hatchling/final/Delivery/Swim.mp4) · [Watch the motion reel](local/hatchling/final/Delivery/Hatchling.mp4) · [Inspect the head](local/hatchling/final/Delivery/Head.png)

The standalone [browser model](../../kaiju/abyssal/hatchling.glb) includes a skin, textures and seven actions. The [editable scene](local/hatchling/final/Delivery/Hatchling.blend), [Unity package](local/hatchling/final/Delivery/Hatchling.unitypackage), [FBX](local/hatchling/final/Delivery/Hatchling.fbx) and review media are local on the art Mac. The current beta continues to use the adult at every size.

The delivery mesh has **52,052 triangles** in eight material groups. It uses 2048² color and tangent-normal maps plus one shared 256² iris texture. The local [raw 1536 reconstruction](local/hatchling/detail/model.glb) has 3,443,794 triangles. The [fitted sculpt](local/hatchling/final/high.glb) and [retopologized body](local/hatchling/final/Quads.blend) precede the jaw split. The 18,906-face shell has a welded midline. Fine scales supplement the reconstructed detail in smooth areas. The two supplied images show one angle, so the opposite side is mirrored and the hidden surfaces are inferred.

[Full body](local/hatchling/final/Delivery/Quarter.png) · [Open jaw](local/hatchling/final/Delivery/Head-Roar.png) · [Tail detail](local/hatchling/final/Delivery/Tail.png) · [Tail in motion](local/hatchling/final/Delivery/Tail.mp4)

The six slit pupils sit under a continuous brow. The sloped nostrils, swept nasal crest, paired temple spines and tapering dorsal row are modeled in relief. The lips and lower jaw share a hinge falloff. Each tusk flares beyond the upper lip during the bite. The GLB includes vertex shading inside the mouth so the throat stays dark under ambient light.

Five pairs of scale edges on each side of the tail part to expose a recessed cyan membrane. The openings stay parted as the tail flexes. The offline viewer brightens the membrane during the charge. In Blender, select the objects named `Vent.1.R` through `Vent.5.R` or their left-side counterparts to edit the overhangs and luminous surfaces together.

## Playback

Open `index.html` directly. Choose a motion and camera, drag to orbit or scroll to zoom. Use Space to pause and the arrow keys to inspect individual frames. The Face camera follows the skull and muzzle. Use Tail to follow the last three tail joints through a swim or charge. The cyan beam is drawn by the viewer. The animation files contain the body motion and an `anchor_mouth` attachment for effects.

Select **Walk** and **Hind legs** to inspect the knees and paws. Each hind paw lands before the front paw on the same side. The hips and shoulders turn in opposite directions. The clip stays in place, so move the character forward by 1.22 model units per cycle to keep the paws planted during travel.

Select **Run** and **Profile** to see two puppy-like bounds. The hatchling catches its weight on the front paws, gathers the hind legs under its belly and springs forward. The first leap is higher. The head tilts and the tail swings through the second. The run preview slows down for the hind leg close-up. At 1× playback, move the model forward 2.88 units per bound or 5.76 units per 1.2-second loop (4.8 units per second). The clip is specific to the hatchling. Adult movement and gameplay speed rules are unchanged.

Select **Swim** and **Overhead** to see the stroke travel from the hips to the tip of the tail. The head stays steady, the forelegs fold against the ribs and the rear paws trail beside the tail. Use **Chase** to check clearance as the tail changes direction. The clip loops in place, so the game controls forward speed.

| Clip | Duration | Use |
| --- | ---: | --- |
| Idle | 3 s | Loop with breathing and a cautious glance |
| Walk | 1 s | In-place loop for 1.22 model units of forward travel per cycle |
| Run | 1.2 s | Two in-place bounds, each with six airborne frames at 30 fps |
| Bite | 1 s | Open, snap and recover |
| Swim | 1.5 s | In-place loop driven by a side-to-side tail sweep |
| Roar | 2.5 s | Crouch, raise the head, hold and settle |
| AtomicBreath | 6.1 s | Charge through 3 s, fire until 4.15 s, then reset the stance |

The browser export faces +Z with +Y up. Use the named clips with a Three.js AnimationMixer. The 30 joint names and parents come from the playable adult. The bind positions and jaw opening are fitted to this smaller head and stance. The motion sampler uses the game’s charge sequence. Walk, Run and Swim have their own leg motion fitted to the hatchling. For a future live growth swap, account for this rest gape, the new crest and the mouth anchor. The adult's LOD groups, packed scale channels and charge shader are specific to that asset. This GLB has a single resolution and standard PBR materials.

Import `Hatchling.unitypackage` into a Unity 6000.7 project with URP. Place `Assets/AbyssalHatchling/Hatchling.prefab` in the scene. Its Generic Animator defaults to Idle. Use `animator.CrossFadeInFixedTime("Swim", 0.15f)` or another clip name to change motion. The standalone FBX uses the adjacent Albedo, Normal and Iris PNGs. The package includes the configured materials, controller and prefab.

In Blender, select Abyssal and choose a clip in the Action Editor. The eyes, lids, nasal rims, spines, lips, gums, teeth, tusks, tongue, pharynx and mandible remain separate. The spines overlap the skin at their roots. The lip folds overlap at the mouth corners to keep the hinge closed during motion. The rig uses baked local transforms. Edit the action range for clips longer than the default 90-frame idle timeline. The exported game copies batch the parts by material.

## Rebuild on the art Mac

Work from the repository root with the [study environment and model cache](REPRODUCE.md). The original color and clay PNGs stay under the local inputs folder. Use a fresh work directory. The conditioning masks retain the full frame, and each generator crops its own input. The high sculpt and quad proxy are separate throughout the bake. The placement and weight functions use this animal's measured landmarks.

```zsh
set -e
D="$PWD/art/Abyssal-study/local"
R="$(mktemp -d "$D/young-XXXXXX")"
P=/private/tmp/dm-ml-env/bin/python
S="$PWD/tools/art/study"
H="$PWD/tools/art/hatchling"
C="$D/cache"
W="$R/final"
export PYTHONPATH="$D/runtime" HF_HOME="$R/hf" HF_HUB_OFFLINE=1 PYTHONDONTWRITEBYTECODE=1
studio_run() {
  /Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --disable-autoexec --python-exit-code 1 "$@"
}
cp -R "$D/hatchling/inputs" "$R/"
swift "$H/prepare.swift" "$R/inputs/color.png" "$R/inputs/clay.png"
"$P" "$S/generate.py" vecshape "$R/color.png" "$C/shape" "$C/dino2" "$R/coarse"
studio_run --python "$H/studio.py" -- "$R/coarse" Quarter Profile Overhead Head
"$P" "$S/fit.py" "$R/coarse/model.glb" "$R/clay.png" "$R/fit"
"$P" "$S/generate.py" direct3d "$R/clay.png" "$C/refine" "$C/dino3" "$R/detail" --coarse "$R/coarse/model.glb" --stages 1536 --tokens 150000 --steps 16 --detail 9
"$P" "$S/fit.py" "$R/detail/model.glb" "$R/clay.png" "$W" --reuse "$R/fit/run.json"
studio_run --python "$H/prepare.py" -- "$W/model.glb" "$W"
studio_run --threads 5 --python "$H/topology.py" -- "$W"
studio_run "$W/Quads.blend" --threads 6 --python "$H/bake.py" -- "$W"
studio_run "$W/Skin.blend" --python "$H/anatomy.py" -- "$W"
node "$H/motion.mjs" "$W"
studio_run "$W/Anatomy.blend" --python "$H/export.py" -- "$W"
A="$W/Delivery"
cp "$W"/{Albedo,Normal,Iris}.png "$A/"
studio_run "$A/Hatchling.blend" --python tools/test/hatchling.py -- "$W"
studio_run "$A/Hatchling.blend" --python "$H/portrait.py" -- "$A" 1920 24 Idle-Quarter-0 Idle-Head-0 Roar-Head-37 Idle-Tail-0
node "$H/player.cjs" "$A"
node tools/test/hatchling.cjs "$A" --movie
ffmpeg -loglevel error -framerate 30 -i "$W/checks/frames/%04d.png" -c:v libx264 -crf 16 -pix_fmt yuv420p -movflags +faststart -an -n "$A/Hatchling.mp4"
ffmpeg -loglevel error -framerate 30 -i "$W/checks/walk-frames/%04d.png" -c:v libx264 -crf 16 -pix_fmt yuv420p -movflags +faststart -an -n "$A/Walk.mp4"
ffmpeg -loglevel error -framerate 30 -i "$W/checks/run-frames/%04d.png" -c:v libx264 -crf 16 -pix_fmt yuv420p -movflags +faststart -an -n "$A/Run.mp4"
ffmpeg -loglevel error -framerate 30 -i "$W/checks/swim-frames/%04d.png" -c:v libx264 -crf 16 -pix_fmt yuv420p -movflags +faststart -an -n "$A/Swim.mp4"
ffmpeg -loglevel error -framerate 30 -i "$W/checks/tail-frames/%04d.png" -c:v libx264 -crf 16 -pix_fmt yuv420p -movflags +faststart -an -n "$A/Tail.mp4"
```

Run the Unity importer in a disposable project. It writes assets under `Assets/AbyssalHatchling` and exports a package to the root of that project. These commands use the neighboring Unity checkout only to read the project version and package manifests.

```zsh
U="$R/import"
SOURCE=../Deepmaw-Unity/Project
V=$(sed -n 's/^m_EditorVersion: //p' "$SOURCE/ProjectSettings/ProjectVersion.txt")
mkdir -p "$U"/{Assets/Editor,Assets/AbyssalHatchling,Packages,ProjectSettings}
cp "$SOURCE"/Packages/{manifest,packages-lock}.json "$U/Packages/"
cp "$SOURCE"/ProjectSettings/ProjectVersion.txt "$U/ProjectSettings/"
cp tools/test/HatchlingImport.cs "$U/Assets/Editor/"
cp "$A"/{Hatchling.fbx,Albedo.png,Normal.png,Iris.png} "$U/Assets/AbyssalHatchling/"
"/Applications/Unity/Hub/Editor/$V/Unity.app/Contents/MacOS/Unity" -batchmode -nographics -quit -projectPath "$U" -executeMethod HatchlingImport.Build -logFile "$W/unity.log"
cp "$U/Hatchling.unitypackage" "$A/"
```
