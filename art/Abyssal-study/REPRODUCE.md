# Repeating the Abyssal study on Apple silicon

Work from the project root. The private working set is in `art/Abyssal-study/local`. Its originals, weight packs, native code, screenshots, models and render logs stay out of Git. The game loads none of them. The scripts use fresh output folders so reruns cannot silently replace the sculpt or previous generations.

## Environment

This run used Python 3.12.12, MLX 0.33.0, mlx-vlm 0.8.5, NumPy 2.5.5, SciPy 1.18.1, trimesh 5.2.5 and Blender 4.5.17 LTS. The full dependency snapshot is in `local/requirements.txt`. The setup below uses [uv](https://github.com/astral-sh/uv) to create a new isolated environment. On the original Mac, the temporary installation is in `/private/tmp/dm-uv/bin`. If the study environment is still available, use `P=/private/tmp/dm-ml-env/bin/python` and skip the three environment installation lines. Gallery tests also use Node, Playwright and its Chromium browser.

```sh
S="$PWD/tools/art/study"
D="$PWD/art/Abyssal-study/local"
B=/Applications/Blender.app/Contents/MacOS/Blender
R="$(mktemp -d "$D/repeat-XXXXXX")"
C="$D/cache"
SHELL_TOOL="$D/runtime/shell"
export PATH="/private/tmp/dm-uv/bin:$PATH"
uv venv --python 3.12 "$R/env"
P="$R/env/bin/python"
uv pip install --python "$P" -r "$D/requirements.txt"
export PYTHONPATH="$D/runtime"
export HF_HUB_OFFLINE=1
export HF_HOME="$R/hf"
"$P" -B "$S/weights.py" "$D" "$C"
"$P" -B "$S/check_guidance.py" "$D/inputs"
```

The manifest lists each of the 17 files, its public URL at an exact revision, byte length and SHA-256. The offline command verifies all of these files against that manifest, plus the JSON configuration against `local/config`. For a missing cache, use a fresh empty directory and append `--fetch` to the weights command. The recovery path uses curl with resume. The original downloads used parallel range requests after the standard download stalled. The cache contains about 32.2 decimal GB. Allow additional space for environments, fields, meshes, renders and system swap.

### Source pins

| Component | Revision |
| --- | --- |
| [Coarse MLX port](https://github.com/dgrauet/VecShape-mlx) | `3e9c220db510b0b6124257b86e3768a85bbdbb7e` |
| [Refinement MLX port](https://github.com/dgrauet/Direct3D-V3-mlx) | `567985c0687ee08c101ad634fb20af09f0a2c44d` |
| [Comparison and texture CLI](https://github.com/pwilkin/trellis.cpp) | `6b9d57fb556641497e5b1e09a4b6b021e9c551c5` |
| [GGML submodule](https://github.com/pwilkin/ggml) | `f8697b33795db2ee6a2569b40853ca6aaa69f9b9` |
| [Multi-view and frequency guidance reference](https://github.com/Mstafa-awad/Direct3D-V3_Comfyui_Nodes) | `bb4cdc9ef50b00e5278b9755cb777c4a46a017ad`, Windows CUDA 13 archive v2 |

For a source rebuild use the pinned CLI repository with its GGML submodule initialized, CMake 4.5.1, Ninja 1.13.2 and Apple Clang. Set `SRC` to the checkout. The existing local runtime includes the built CLI, libraries, shell helper and both MLX packages.

```sh
cmake -S "$SRC" -B "$SRC/build" -G Ninja -DCMAKE_BUILD_TYPE=Release \
  -DGGML_METAL=ON -DGGML_METAL_EMBED_LIBRARY=ON -DGGML_OPENMP=OFF -DTRELLIS_WEBP=OFF
cmake --build "$SRC/build" --target trellis-cli -j 6
SHELL_TOOL="$R/build-shell"
c++ -O3 -std=c++17 -DCORE=trellis -I"$SRC/include" -I"$SRC/thirdparty/ggml/include" \
  "$S/shell.cpp" "$SRC/build/libtrellis_core.a" -o "$SHELL_TOOL"
```

## Mesh generation

```sh
COLOR="$D/inputs/color.png"
CLAY="$D/inputs/clay.png"
CLI="$D/runtime/compare"
mkdir "$R/base512" "$R/shell"
DYLD_LIBRARY_PATH="$CLI" TRELLIS_DUMP_DECMESH="$R/base512/decoded.bin" \
  "$CLI/trellis-cli" "$COLOR" "$R/base512/model.glb" --models "$C/other" \
  --res 512 --steps 12 --seed 2026 --require-gpu --threads 8 --no-texture --faces 500000
"$SHELL_TOOL" "$R/base512/decoded.bin" "$R/shell/model.bin"
"$P" -B "$S/measure.py" "$R/shell/model.bin"
"$P" -B "$S/generate.py" vecshape "$COLOR" "$C/shape" "$C/dino2" "$R/coarse"
```

The geometry-only CLI kept 580,724 faces after small-hole fill even with a 500,000 face request. Its decoded binary and GLB produced the same counts. The shell utility runs the library's separate narrow-band postprocess for a diagnostic comparison. The raw GLB drove refinement. The coarse run used 4,096 latents, 50 steps, CFG 5 and no simplification or smoothing. Check it visually before refining.

```sh
refine_abyssal() {
  "$P" -B "$S/generate.py" direct3d "$CLAY" "$C/refine" "$C/dino3" "$@"
}
refine_abyssal "$R/baseRefined" --coarse "$R/base512/model.glb" --stages 512
refine_abyssal "$R/cascade" --coarse "$R/coarse/model.glb"
refine_abyssal "$R/multi" --coarse "$R/coarse/model.glb" --stages 512 --aux "$D/inputs/studio"
refine_abyssal "$R/detail" --coarse "$R/coarse/model.glb" --stages 1536 --tokens 150000 --steps 16 --detail 9
```

The 1.1 pack specifies 15 steps, CFG 4, interval 0.1–0.9, BF16, 8³ voxels per patch and surface thresholds 0.1 at 512 and 0 at 1024 and 1536. The cascade saves both stages. To resume one, give `--coarse` its predecessor's GLB and `--resume` the predecessor's run.json to continue the same random stream. Seeds do not generate identical streams across different backends. No normal-map generator was inserted between the reference and the denoiser.

The experimental multi-view sampler rotates patch coordinates and the 8³ samples within each patch into the auxiliary camera frames. It rotates the predictions back before blending. The hand-authored open-mouth studio sculpt provides five weak priors. They are not independent observations of the character. The primary illustration stays in the native frame. The six views averaged 61.9% primary, 4.94% front, 4.64% rear, 9.97% left, 9.96% right and 8.59% overhead across the active patches. This is a local implementation of the ideas in the linked node project. It differs from the official single-image sampler. The separate frequency test splits the conditional residual into a border-normalized 3³ neighborhood average and its remainder, with low/high scales 4 and 9 respectively.

## Proportion and eye studies

```sh
"$P" -B "$S/fit.py" "$R/coarse/model.glb" "$CLAY" "$R/fitted"
"$P" -B "$S/fit.py" "$R/cascade/1024/model.glb" "$CLAY" "$R/fitted1024" --reuse "$R/fitted/run.json"
```

The fit preserves triangle connectivity. It scales the transverse and vertical dimensions and applies a monotone cubic mapping to two nose-to-tail landmarks. It fits the supplied silhouette under the chosen camera. An improved overlap is expected and is not independent validation of anatomy. The eye guides below are measured on the **fitted 1024** result and require the two face camera files. Render that mesh first.

```sh
study_blender() {
  "$B" --background --factory-startup --disable-autoexec "$@"
}
study_views() {
  study_blender art/Abyssal.blend --python-exit-code 1 --python "$S/render.py" -- \
    "$1" --mesh "$1/model.glb" --yaw 90 --views quarter right face reverse haunches front rear left overhead
}
study_views "$R/fitted1024"
study_blender --python-exit-code 1 --python "$S/eyes.py" -- "$R/fitted1024/model.glb" \
  "$R/fitted1024" "$R/sculpt1024" --points 497 343 12 526 352 11.2 554 364 9.5
study_blender art/Abyssal.blend --python-exit-code 1 --python "$S/render.py" -- "$R/sculpt1024" \
  --mesh "$R/sculpt1024/model.glb" --yaw 90 --save --views brow brow_left quarter right face reverse haunches front rear left overhead
```

For the original studio views omit `--mesh` and `--yaw`. The renderer never saves over the original Blender file. It fixes length, ground, seed, studio lights and camera for each angle. For a saved material preview pass `--painted` to bypass the clay override. Run `measure.py` once per GLB to save metrics alongside it. The command `compare.py PATH/index-spec.json` writes a new local gallery and scores in that directory. Its input lists titles, display notes and relative paths to complete angle sets. Run `node tools/art/study/capture.cjs PATH/index.html quarter face haunches` to exercise all cameras and capture contact sheets. Choose empty output locations. The gallery itself runs offline without a server.

## Selected production test

Use fresh directories. This follows the same paths as the trial while keeping the original working set unchanged.

```sh
"$P" -B "$S/fit.py" "$R/detail/model.glb" "$CLAY" "$R/fitted1536" --reuse "$R/fitted/run.json"
study_views "$R/fitted1536"
study_blender --python-exit-code 1 --python "$S/eyes.py" -- "$R/fitted1536/model.glb" \
  "$R/fitted1536" "$R/sculpt1536" --points 503 348 11.6 529 356 10.8 554 365 9.4
study_blender art/Abyssal.blend --python-exit-code 1 --python "$S/render.py" -- "$R/sculpt1536" \
  --mesh "$R/sculpt1536/model.glb" --yaw 90 --save --views brow brow_left quarter right face reverse haunches front rear left overhead
study_blender --threads 5 --python-exit-code 1 --python "$S/quads.py" -- \
  "$R/fitted1536/model.glb" "$R/quad1536" --voxel 384 --faces 26000 --tight
mkdir "$R/paintHQ"
DYLD_LIBRARY_PATH="$CLI" "$CLI/trellis-cli" "$COLOR" "$R/paintHQ/model.glb" \
  --models "$C/other" --res 1024 --steps 12 --seed 2026 --require-gpu --threads 8 \
  --texture-mesh "$R/fitted1536/model.glb" --tex-res 1024 --atlas 4096 --faces 110000 --normal-map on
study_blender "$R/quad1536/quads.blend" --python-exit-code 1 --python "$S/transfer.py" -- \
  "$R/paintHQ/model.glb" "$R/sculpt1536/model.glb" "$R/deeper" --size 4096 --tint .78 1 1.32 --deep
study_blender "$R/deeper/character.blend" --python-exit-code 1 --python "$S/accents.py" -- "$R/finish"
study_blender art/Abyssal.blend --python-exit-code 1 --python "$S/render.py" -- "$R/presentation" \
  --mesh "$R/finish/character.blend" --yaw 90 --painted --save --views quarter --size 2560 --samples 28 --exposure .72
"$P" -B "$S/check_bake.py" "$R/finish/model.glb" "$R/fitted1536/model.glb" --color
"$P" -B "$S/measure.py" "$R/finish/model.glb"
```

The 512 texture trial changed only the texture resolution on the 4K atlas command. Its quad transfer used the default 2048 size and neutral multipliers. The first 1024 quad transfer used the cooler multipliers without `--deep`. The final transfer uses a wider cage, a fallback for missed texels and 0.58 normal strength. The three shoulder marks, five tail lights and neck accents are a separate bilateral emission bake based on the original illustration. They are specific to this character and the saved studio framing. The colored quad body and the separate high-resolution body have different topology. The eye inserts are repositioned onto the reduced body.

The working retopology mesh alone is rebuilt at 384 cells along the length. This avoids applying a voxel remesh to the sculpt used for high-resolution evaluation. QuadriFlow in [Blender 4.5](https://github.com/blender/blender/blob/v4.5.0/source/blender/editors/object/object_remesh.cc#L626-L679) applies an absolute near-zero edge test. Scaling the proxy up during remeshing and restoring its units before projection resolved the false rejection. The bake uses tangent normals and the original high surface, a 0.003-length extrusion and a 0.009-length maximum ray distance on the tighter setting. QuadriFlow can vary between runs. Inspect the output before weighting.

## Local layout

The saved run records contain the original scratch paths under `tools/test/out/abyssal-lab`. Deliverable folders under `art/Abyssal-study/local` use the same relative names. Intermediate signed fields live beside their corresponding meshes. The private local bundle is required to rerun the exact illustration. A Git checkout alone does not contain the input PNGs, downloaded weights, generated models or native runtime.
