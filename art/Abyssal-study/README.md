# Abyssal · Mesh study

[Compare the original Blender sculpt and the new rig](local/comparison/index.html) · [Standing and roar](local/comparison/Abyssal.png) · [Heads](local/comparison/Heads.png) · [Clay](local/comparison/Clay.png)

The comparison pairs `art/Abyssal.blend` and `art/Abyssal-Roar.blend` with frames 1 and 128 of the animated sculpt. Both standing models measure 21.31 units nose to tail. Each pair uses a shared orthographic view, five studio lights and the models' native scale. The original roar extends the tail. The rig preserves its standing length. To rebuild in a fresh folder from the repository root, use the following commands.

```zsh
set -e
export VERSIONS="art/Abyssal-study/local/comparison-$(date +%Y%m%d-%H%M%S)"
/Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --disable-autoexec --python-exit-code 1 --python tools/art/study/versions.py -- "$VERSIONS"
cp tools/art/study/versions.html "$VERSIONS/index.html"
node tools/test/abyssal_versions.cjs --sheets
```

Watch [Stand to roar](local/motion/index.html) or open the [animated Blender rig](local/motion/Abyssal.blend). The [animation guide](MOTION.md) covers the fixed-camera view and editing the motion.

The [A1 print guide](PRINT.md) compares two PLA versions of the adult roar, with close-ups of the recessed markings and black crescent fork.

The [updated portraits](POSES.md) build on this study. [Compare the additional relief and open jaw](local/portraits/index.html), or open the [standing Blender file](local/portraits/Final/Open/Study.blend).

**Keep the fitted 1536 single-stage sculpt as the detail master. Use the 19,547-quad body for further rigging work.** The new sculpt is a substantial improvement over the fresh raw reconstruction in tooth shape, scale boundaries, claws and joint definition. Its tail still curves less than the drawing, and the axe-shaped crest breaks into several smaller blades. The earlier Blender character remains useful for its deliberate jaw construction and existing animation work. No game assets were replaced.

## Open locally

| File | What to inspect |
| --- | --- |
| [Blender character](local/results/presentation/studio.blend) · [Preview](local/results/presentation/quarter.png) | Editable body, six separate eye inserts, four packed textures, camera and five lights. The portrait uses +0.72 EV and 28 samples. |
| [Textured GLB](local/results/finish/model.glb) · [Maps](local/results/finish/maps/) | 42,982 triangles after export, including the eyes. Base color and packed metal/roughness are 4096². Normal and emission are 2048². |
| [High sculpt](local/results/sculpt1536/studio.blend) · [Bare high body](local/results/fitted1536/model.glb) | 3,606,810 triangles before the six inserts. The studio uses a neutral material override. |
| [Dense display GLB](local/results/display/model.glb) | 113,832 triangles. Crisper spines and warmer armor. The shell still has 15 over-connected edges. |
| [Blender quads and normal bake](local/results/quad1536/quads.blend) | Before color and eye transfer. The editable quads are preserved in Blender. GLB delivery copies are triangulated. |
| [All 16 geometry variants](local/index.html) · [Short sheet](local/sheet-quarter.jpg) | Choose an angle, compare two subjects or open a full-resolution render. The short sheet features eight of the variants. |
| [Retopology](local/topology.html) · [Materials](local/materials.html) | Six subjects per viewer, including the initial raw textures and separate accent pass. |
| [Settings and rerun commands](REPRODUCE.md) · [Generation logs](local/logs/) | Inputs, code revisions, checkpoint verification and local commands. |

## What changed

The Blender baseline was already available. I used its studio and its existing design for five extra views. There was no separate prior TRELLIS.2 export in the located assets. The comparison uses a **new color-conditioned TRELLIS.2 run**. Both supplied PNGs were retained unchanged. Their alpha masks overlap by 97.3% after width and ground alignment. The gray artwork is close, but the two silhouettes are not pixel-identical. The newer views are renders of the studio sculpt and show its different jaw pose.

All primary local runs used seed 2026. The official hosted clay-only pass also used 2026. The 512 single- and multi-view pair used identical 3,112 active patches, the same starting mesh and the same sampler noise sequence. The multi-view test used custom MLX guidance. Auxiliary views averaged 38.1% of the contribution. The preset single-stage detail pass used 29,825 patches under the 150,000 cap, 16 steps, low-frequency guidance 4 and high-frequency guidance 9. The original color-conditioned coarse mesh went to both refinement branches without smoothing. Surface fields are saved as `field.npz` files.

| Variant | Triangles | Mask IoU | Open / over-connected edges | Main observation |
| --- | ---: | ---: | ---: | --- |
| Existing studio | — | 71.9% | — | Deliberate jaw and recognizable eye arrangement. Its open mouth differs from the drawing. |
| TRELLIS.2 raw 512 | 580,724 | 74.1% | 17,021 / 28,881 | Good stance, many small holes and an indistinct face. |
| TRELLIS.2 shell | 1,055,896 | 75.1% | 0 / 302 | Best raw outline score. The brow and tooth row remain nearly blank. |
| TRELLIS.2 + Direct3D-V3 512 | 542,316 | 73.9% | 0 / 0 | Preserves the broad stance. Visible teeth and knee folds, no clear eye row. |
| VecShape coarse | 377,768 | 53.7% | 0 / 4 | Connected tail, four distinct feet and credible bends. Narrow stance. |
| VecShape + Direct3D-V3 512 | 420,558 | 54.0% | 0 / 0 | More relief along the forearms and flanks. |
| Six-image refinement 512 | 393,098 | 54.5% | 0 / 0 | No loss of legs. Less separation at toes and teeth. The auxiliary sculpt is a source of bias. |
| Clay-only hosted 512 | 361,832 | 42.6% | 0 / 0 | Long tail and thin limbs. Smallest torso relative to length. |
| VecShape cascade 1024 | 1,744,130 | 55.8% | 0 / 89 | A crisp tooth line and plates. Fitted copy reaches 74.5%. |
| VecShape single 1536 | 3,606,810 | 53.6% | 0 / 92 | Best local anatomy and relief after fitting. Seam artifacts and ambiguous eyes remain in the raw generation. |
| Fitted 1536 + eye inserts | 3,610,698 | 73.4% | 0 / 92 | Three countable eyes on each side. A short row of orbits sits beneath the crest. |
| Selected textured quad export | 42,982 | 73.5% | 0 / 0 | Seven connected components, one body and six removable eyes. |

The camera and light setup are fixed for each comparison. The score is the intersection divided by the union of the clay silhouette and the three-quarter render. Masks are thresholded at alpha 128, scaled uniformly to an 800-pixel width and aligned to the lowest foot. It is one view, and it cannot validate eyes, internal cavities or hidden-side anatomy. The fit explicitly optimized that same outline. It widened the body by 23.2%, raised its height by 13.9% and moved the hip and shoulder landmarks toward the tail by 3.10% and 0.32% of length respectively. The same mapping was applied to the refined copies. These proportions reflect an artistic choice based on the drawing.

Edge counts combine exact coincident positions so UV seams do not count as cuts. The 1536 body has one dominant connected piece plus four tiny fragments accounting for 18 positions total. It has no open edges by this test, but 92 over-connected edges at coincident positions. Preserve the raw high mesh as an archival sculpt. The 512 multi-view reflected-vertex 95th percentile decreased from 0.0373% to 0.0286% of length versus the single view. This small improvement in bilateral similarity did not restore the eyes or improve the hind legs enough to favor that run.

## Color and animation

The 1024 TRELLIS.2 texture pass had more convincing scales and metal variation than the 512 pass. Both missed much of the original cyan pattern. The selected copy uses the original color reference for learned texturing, cooler linear RGB multipliers of 0.78, 1 and 1.32, separate eye inserts, and hand-placed bilateral shoulder, tail and neck emission. These changes are isolated from the generator output. The wider transfer cage fixed a black patch under the cheek. Some deep crevices and thin teeth still read darkly. The mouth is closed. Use the `finish` folder for the selected export. The earlier `final` folder documents the cheek problem.

The first simple shape reduction failed Blender’s remeshing check. A disposable voxel proxy, consistent normals and unit scaling allowed a successful quad pass. The 1024 studies returned 15,954 closed quads, 35,660 quads with 28 defective edges, and 25,849 closed quads. The sharp-edge version was stopped after ten minutes without output. The 1536 body yielded 19,547 quads with 1,184 non-four-valence vertices, no measured edge defects and 99.95% of the original length. This is an **unrigged starting point**. Redirect loops around the shoulders, hips, elbows, knees and ankles. Isolate the jaw and teeth if a biting action is required. Check the tail base for twisting and test bends before relying on any automatic weights. Self-intersection clearance, animation, skinning, and gameplay performance remain unverified.

## Tool choice and cost

- The official [VecShape](https://github.com/DreamTechAI/VecShape) and [Direct3D-V3](https://github.com/DreamTechAI/Direct3D-V3) instructions target CUDA. The latter identifies 1.1 as the retrained three-stage release with 22 transformer blocks. This study used its BF16 MLX weights. The upstream default is a 512→1024 cascade. The supplied clay replaced optional normal-map generation.
- [Pixel Artistry’s geometry workflow](https://github.com/pixelartistry/PixelArtistry-Direct3D-V3) is a Windows/NVIDIA ComfyUI recipe. [Its UltraTex workflow](https://github.com/pixelartistry/PixelArtistry-UltraTex) also involves CUDA-specific dependencies and a gated base model. Direct Python through [VecShape-mlx](https://github.com/dgrauet/VecShape-mlx) and [Direct3D-V3-mlx](https://github.com/dgrauet/Direct3D-V3-mlx), plus the [native Metal CLI](https://github.com/pwilkin/trellis.cpp) for comparison and texturing, worked locally. The multi-view and frequency experiments draw on [the node project’s methods](https://github.com/Mstafa-awad/Direct3D-V3_Comfyui_Nodes).
- The Mac has an M2 Max with 38 GPU cores and 32 GB shared memory. Metal reported a recommended working set of about 26.8 GB. There is no dedicated NVIDIA VRAM. The 17 cached weights occupy 32.17 decimal GB. Timings were 217 s for the raw baseline, 690 s for coarse geometry, 54 + 290 s for the cascade stages, 175 s for the six-view pass, 845 s for single-stage detail and 113 / 191 s for the two texture trials.
- **Spent $0.** At the rates checked, two GPU hours would start around $1.78 on a [24 GB RTX 4090](https://www.runpod.io/gpu-models/rtx-4090) or $4.18 on an [80 GB A100 PCIe](https://www.runpod.io/gpu-models/a100-pcie), excluding storage and setup. These are illustrative prices, with no claim that every configuration fits the smaller card.
- The approved free hosted trials sent clay to the authors’ [geometry demo](https://huggingface.co/spaces/wushuang98/Direct3D-V3) and [townbox](https://huggingface.co/spaces/townbox/Direct3D-V3), and color to [Microsoft](https://huggingface.co/spaces/microsoft/TRELLIS.2) and [suvadityamuk](https://huggingface.co/spaces/suvadityamuk/trellis2-cuda). The two color jobs hit GPU reservation limits. An additional seed-7 hosted 1024 mesh could not be retrieved after a connection loss and an HTTP 403. Its reported 998,390 triangles were excluded from comparison. No mesh went to a third-party Space. Retention on those public services is unknown. All selected production stages ran locally.
