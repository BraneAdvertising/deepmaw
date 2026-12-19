# Abyssal · Open jaw and surface detail

[Compare the original and revised characters](local/portraits/index.html) · [Main Blender file](local/portraits/Final/Open/Study.blend) · [Jaw close-up](local/portraits/Final/Open/face.png)

The standing character keeps the selected body's stance and tail. Its own lower jaw opens 54 degrees. The upper fangs sit behind the maxillary edge and the lower tusks rise from sockets on the chin. The six eye inserts move with the skull. The files below are local Blender 4.5 scenes with packed textures. The game still uses its existing assets.

| View | Blender | Render | What to look for |
| --- | --- | --- | --- |
| Standing | [Study](local/portraits/Final/Open/Study.blend) | [Studio](local/portraits/Final/Open/Study.png) · [Clear background](local/portraits/Final/Open/transparent.png) | Original stance with open jaws and a lit throat. |
| Stalk | [Stalk](local/portraits/Final/Stalk/Stalk.blend) | [Studio](local/portraits/Final/Stalk/Stalk.png) | Head turned back, weight shifted, extended tail sweeping in front. |
| Dusk | [Dusk](local/portraits/Final/Stalk/Dusk.blend) | [Transparent](local/portraits/Final/Stalk/Dusk.png) | Same pose, lower camera and subdued light inspired by the small concept image. |
| Roar | [Roar](local/portraits/Final/Roar/Roar.blend) | [Studio](local/portraits/Final/Roar/Roar.png) | Arched neck, braced forelegs and a returning tail curl. |
| Narrow bite | [Alternate study](local/portraits/Detail/Study.blend) | [Head](local/portraits/Detail/face.png) · [Full body](local/portraits/Detail/Study.png) | Separate expression with the upper and lower rows visible in a narrow channel. |

## Construction

The starting point was the [19,547-quad character](local/results/presentation/studio.blend). Three simple subdivision levels provide samples for projection onto the [3,606,810-triangle sculpt](local/results/sculpt1536/studio.blend). Only displacement along the normal transfers. The script uses the local contrast in the existing scale texture for smaller ridges, adjusts relief around tight folds, and preserves the eye seats, feet and overall bounds. The mineral surface, darker recesses, ivory claws and fine fractures use Blender materials. The added relief is also present in the mesh.

For the open jaw, the cut turns down behind the cheek. Both halves of the original muzzle are preserved and capped. The tongue, gum tissue, tooth collars, fangs, tusks and throat come from the older sculpt. The mouth parts are fitted to the new head. The first trial widened the front of the skull by up to 12% and changed limb thickness to match the earlier portraits. Those adjustments were discarded. The final head moves by rotation and translation. A two-link solution maintains the segment lengths of each leg. Some foot positions differ from the source poses to keep the limbs within reach. The skin blends at joints, and only the two posed tails are extended.

The open body has 1,224,832 polygons and the separate chin has 39,680. The alternate narrow bite has 1,251,008 body quads and 42 modeled teeth. For the main character and poses there are 36 fangs and two lower tusks. The narrower expression remains a separate sculpt. The original closed-mouth study, intermediate versions and game models were kept.

These are static high-resolution portraits. The jaw pivot groups parts, but the throat membranes and skin have not been weighted for motion. An animator should work on a copy of the lower-density mesh, build joint loops and jaw controls, bake the fine relief and test movement before game use. Attached sockets and mouth components intentionally overlap where they meet. The mesh tests check each body and chin separately.

## Verification

The saved standing mesh measures 21.311998 × 7.784455 × 8.391711 scene units, unchanged from the input. Both poses put all four feet on the ground. All 11 measured segments per pose agreed with the starting skeleton within 0.000001 units. The six eyes matched under one rigid transformation within 0.000001 units. The body and chin checks each returned zero open or over-connected edges and zero face intersections between faces without a shared vertex.

From the matched camera, the original and open-jaw masks overlap by 96.70% intersection over union. Restricting the measurement to the left 75% of the frame, away from the moving jaw, gives 98.94%. The alternate narrow bite scores 98.91% over the whole frame. These figures measure one silhouette. The separate bone and eye checks address proportions in 3D.

## Rebuild locally

Run from the repository root with the original `art/Abyssal*.blend` sources and the two study inputs linked above. The example creates a fresh directory. The generated models and renders stay under the ignored `local/` folder.

```zsh
set -e
export PORTRAITS="$(mktemp -d art/Abyssal-study/local/portraits-run.XXXXXX)"
blender_study() {
  /Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --disable-autoexec --python-exit-code 1 --python "$1" -- "${@:2}"
}
blender_study tools/test/abyssal_portraits.py "$PORTRAITS" --baseline
blender_study tools/art/study/surface.py "$PORTRAITS/Detail" --levels 3 --width 2880 --samples 24 --save
blender_study tools/art/study/pose.py Open "$PORTRAITS/Final/Open" --levels 3 --percent 120 --samples 24 --views 01 03 04 --save
for stance in Stalk Roar
do
  blender_study tools/art/study/pose.py "$stance" "$PORTRAITS/Final/$stance" --levels 3 --percent 100 --samples 24 --views 01 --save
done
/Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --disable-autoexec "$PORTRAITS/Final/Stalk/Stalk.blend" --python-exit-code 1 --python tools/art/study/dusk.py -- "$PORTRAITS/Final/Stalk/Dusk.png" 2048 20
cp tools/art/study/portraits.html "$PORTRAITS/index.html"
blender_study tools/test/abyssal_portraits.py "$PORTRAITS"
node tools/test/abyssal_viewer.cjs
```

The comparison uses two 2880 × 1642 transparent renders with the same camera, main lights, exposure and samples. The open mouth has its own local throat light. The viewer works offline. The automated viewer check requires the project's Playwright installation. For a pose proof use a new folder with `--levels 1 --samples 4 --percent 40`. Stalk and Roar also support `--views 01 02 03` for portrait, elevated and head angles. The saved joint locations are in each pose's `joints.json` beside the Blender file.
