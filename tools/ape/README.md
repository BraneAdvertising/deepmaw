# GORMAUL, sculpted in code
Everything about the ape is made here; no outside models or pictures go in. The game loads only the results in `kaiju/gormaul/`.
- `sdf.py` blended volumes on a voxel grid. `ape.py` joints, muscles, skull, hands, feet and mouth of the four forms (age 0 .. 1). `parts.py` basalt slabs and horns, where the coat grows, hair cards.
- `mesh.py` game mesh: skin decimated from the sculpt, stones, teeth, eyes, lids, hair, one atlas. `rig.py` bones, weights, face shapes. `paint.py` all maps, computed per texel from the sculpt. `glb.py` three detail levels, GLB, side maps, phone set, entries in `kaiju/game.json` and `kaiju/manifest.json`.
- `clay.py` clay pictures and silhouettes, `look.py` the game mesh with its maps. In the game: `tools/dev/apeshots.js`.

Python 3.13 with `pip install bpy==5.3.1 numpy scipy scikit-image pillow`. One form (`F` 0 .. 3, size 1024 for 0 and 1, 2048 for 2 and 3), about two minutes:
```
python mesh.py F m.pkl && python paint.py m.pkl out SIZE && python glb.py out F ../../kaiju
```
Bone names and parents are those of the pack; all forms add `x_thumb`, `x_finger_1`, `x_finger_2` per hand, forms 0 to 2 also `x_tail_1` .. `x_tail_5`. Hair is an alpha-tested, double-sided material called `fur`.
