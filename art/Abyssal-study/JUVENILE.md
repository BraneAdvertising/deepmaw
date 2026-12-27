# Reef Stalker · Juvenile Abyssal

[Compare all three ages](Reef-Stalker-growth.jpg) · [Browser model](../../kaiju/abyssal/juvenile.glb) · [Growth guide](GROWTH.md)

The juvenile keeps the hatchling's six eyes, separate jaw, ten recessed tail lights and staggered gallop. The longer legs and tucked belly give it a leaner stance. A hooked crest, three swept shoulder blades, cheek plates and small forearm guards introduce the adult armor. The comparison frames each animal at equal length to show proportions. Gameplay still scales the adult.

## On the art Mac

[Open the offline viewer](local/juvenile/Delivery/index.html) · [Watch all seven clips](local/juvenile/Delivery/Juvenile.mp4) · [Get the full package](local/juvenile/Abyssal-Juvenile.zip)

[Three-quarter view](local/juvenile/Delivery/Quarter.png) · [Head](local/juvenile/Delivery/Head.png) · [Profile](local/juvenile/Delivery/Profile.png) · [Walk](local/juvenile/Delivery/Walk.mp4) · [Run](local/juvenile/Delivery/Run.mp4) · [Swim](local/juvenile/Delivery/Swim.mp4) · [Tail](local/juvenile/Delivery/Tail.mp4)

Drag to orbit and scroll to zoom. Press Space to pause, then step with the arrow keys. Use **Hind legs** during Run to see how the hip and tail meet. Choose **Overhead** during Swim to follow the tail stroke. The viewer supplies the beam effect at `anchor_mouth`.

- **Blender** · Open [Juvenile.blend](local/juvenile/Delivery/Juvenile.blend), select Abyssal and choose an action in the Action Editor. Set the timeline to the clip length at 30 fps. The eyes, jaw, tusks, tongue, vents, spines and 20 new plates stay individually editable. The color, normal and iris maps are packed.
- **Browser** · The GLB has 55,332 triangles, eight materials and one skin. It uses the adult's 30 joint names and hierarchy with juvenile bind positions, +Y up and +Z forward. It has a single level of detail. Live integration still needs growth scaling, material, effects and performance checks.
- **Unity** · Import [Juvenile.unitypackage](local/juvenile/Delivery/Juvenile.unitypackage) in a URP project and place `Assets/AbyssalJuvenile/Juvenile.prefab` in the scene. The Generic Animator starts in Idle. For [standalone FBX](local/juvenile/Delivery/Juvenile.fbx), retain Albedo.png, Iris.png and Normal.png beside it.

| Clip | Duration | Playback |
| --- | ---: | --- |
| Idle | 3 s | Loop |
| Walk | 1 s | Move forward 1.34 model units per loop |
| Run | 1.2 s | Move forward 6.08 units per loop, two strides |
| Swim | 1.5 s | Loop in place, set forward speed in the game |
| Bite | 1 s | Play once |
| Roar | 2.5 s | Play once |
| AtomicBreath | 6.1 s | Charge, fire at 3 s, recover after 4.15 s |

## Rebuild in a new folder

The sculpt starts from the [hatchling](HATCHLING.md) after retopology, baking and the mouth split. The unrigged source, landmarks, Iris.png and Normal.png live in `local/hatchling/final`. Its rigged scene and the adult scene are needed for the comparison portraits. These source scenes and large delivery files stay local. The juvenile GLB and comparison sheet are in Git.

From the repository root on the art Mac, use Blender 4.5 LTS, Node 24 and Playwright with Chromium. The following keeps the existing juvenile in place.

```zsh
set -e
D="$PWD/art/Abyssal-study/local"
W="$D/hatchling/final"
J=$(mktemp -d "$D/juvenile-XXXXXX")
A="$J/Delivery"
H="$PWD/tools/art/hatchling"
V="$PWD/tools/art/juvenile"
studio_run() {
  /Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --disable-autoexec --python-exit-code 1 "$@"
}
studio_run "$W/Anatomy.blend" --python "$V/grow.py" -- "$J"
node "$H/motion.mjs" "$J" Juvenile
studio_run "$J/Anatomy.blend" --python "$H/export.py" -- "$J"
studio_run "$A/Juvenile.blend" --python tools/test/hatchling.py -- "$J"
node "$H/player.cjs" "$A" Juvenile
node tools/test/hatchling.cjs "$A" --juvenile
studio_run --python "$V/portraits.py" -- "$W" "$A" 2160 28 "Reef Stalker" Hatchling Adult
```

Keep `Anatomy.blend`, `landmarks.json`, `basis.npy`, `motion.json` and the maps together in the juvenile folder. To revise only the gait, start at the motion command. To record the viewer, append `--movie` to the browser test and encode the five frame folders at 30 fps as in the [hatchling guide](HATCHLING.md), using `$J/checks` for the frames.

Build the Unity package in an empty temporary project using the neighboring project's editor version and render pipeline.

```zsh
U=$(mktemp -d /private/tmp/juvenile-unity-XXXXXX)
SOURCE=../Deepmaw-Unity/Project
VERSION=$(sed -n 's/^m_EditorVersion: //p' "$SOURCE/ProjectSettings/ProjectVersion.txt")
mkdir -p "$U"/{Assets/Editor,Assets/AbyssalJuvenile,Packages,ProjectSettings}
cp "$SOURCE"/Packages/{manifest,packages-lock}.json "$U/Packages/"
cp "$SOURCE"/ProjectSettings/ProjectVersion.txt "$U/ProjectSettings/"
cp tools/test/HatchlingImport.cs "$U/Assets/Editor/"
cp "$A"/{Juvenile.fbx,Albedo.png,Normal.png,Iris.png} "$U/Assets/AbyssalJuvenile/"
"/Applications/Unity/Hub/Editor/$VERSION/Unity.app/Contents/MacOS/Unity" -batchmode -nographics -quit -projectPath "$U" -executeMethod HatchlingImport.BuildJuvenile -logFile "$J/unity.log"
grep 'PASS Unity import' "$J/unity.log"
cp "$U/Juvenile.unitypackage" "$A/"
```
