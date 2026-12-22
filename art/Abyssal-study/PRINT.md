# Abyssal · A1 print

![Abyssal roaring with the black crescent fork, red recesses and white fangs](print/Black-Roar.jpg)

The figure stands on four paws and measures **209.9 × 170.7 × 121.4 mm**. It uses the adult roar at frame 128 of the [45-bone rig](MOTION.md). The extended scales and thicker curl belong to the print. The animation and game assets stay unchanged.

The [reinforced inlay kit](REINFORCED.md) widens six thin red joins and keeps the black scales continuous on the head, neck, sides and tail. It prints one color per plate with the teeth and tusks in two white rows. See the [kit comparison](INSERTS.md) for alternatives with fewer parts to glue.

## One-piece projects

Both versions have black spikes and a black fork. I prefer **white teeth** for the contrast against the tongue. Red teeth save about seven hours and 116 g of PLA. These are estimates from Bambu Studio 02.04.00.70 for one figure, including supports, flushing and the prime tower. Physical print quality is unverified.

| Local project | Total time | PLA | Changes | Views | Fallback |
| --- | ---: | ---: | ---: | --- | --- |
| [White teeth · 3MF](local/print/Delivery/Abyssal-Roar-Black-Spikes-A1.3mf) | 33 h 14 m | 469.82 g | 538 | [Face](print/Black-Face.jpg) · [Side](print/Black-Flank.jpg) · [Reverse](print/Black-Reverse.jpg) | [Three aligned STLs](local/print/Delivery/Abyssal-Roar-Black-Spikes-STL.zip) |
| [Red teeth · 3MF](local/print/Delivery/Abyssal-Roar-Black-Spikes-2Color-A1.3mf) | 26 h 14 m | 354.21 g | 373 | [Full figure](print/Duo-Roar.jpg) · [Face](print/Duo-Face.jpg) · [Side](print/Duo-Flank.jpg) · [Reverse](print/Duo-Reverse.jpg) | [Two aligned STLs](local/print/Delivery/Abyssal-Roar-Black-Spikes-2Color-STL.zip) |

The white teeth use just 2.04 g on the figure. Switching back and forth between colors takes most of the extra material. Bambu estimates 237.91 g flushed for three colors and 139.27 g for two.

## Tail detail

| Left | Right |
| --- | --- |
| ![Black fork curving up from the last inset](print/Tail.jpg) | ![Reverse of the fork showing the opposite five openings](print/Opposite.jpg) |

The black ridges continue around the fifth opening and split into two curved points. At the centers of the ten openings, the red surfaces sit roughly 0.55–1.19 mm below the adjacent lips. The red channels on the neck and sides are also recessed. The shadow around each opening gives ordinary red PLA the appearance of depth. The figure has no internal light.

## Open and slice

1. Open one 3MF as a project in Bambu Studio. Keep the parts together. For the STL fallback, import all files in the chosen ZIP at once as one object with multiple parts, in millimeters.
2. Map project filament 1 to black PLA and 2 to red PLA. The white teeth use 3. Check the actual AMS Lite slot mapping and the flush volumes for your spools.
3. The saved profile uses a Bambu Lab A1, 0.4 mm nozzle, textured PEI plate, 0.16 mm layers, three walls, 10% gyroid, a 4 mm outer brim and automatic tree supports. Supports can start on the model. Slice and check the supports under the jaw, fork and chest before printing. Take extra care freeing the teeth and tips.

## Local verification

Generated meshes, project files, profiles and full-size renders stay in the ignored `local/print/` directory. The links to the projects and archives work on the preparation Mac. Run from the repository root with the local geometry libraries.

```zsh
P=art/Abyssal-study/local/print
export PYTHONPATH="$P/core:$P/pylib"
python3.12 tools/test/abyssal_print.py
```

The test reads both projects and compares every triangle with its STL. It checks material assignments, closed and oriented meshes, self-intersections, the combined volume, four paw contacts, five openings per side and the cross sections of the fork.

To regenerate the shared black part from the saved black-spike meshes, write to a fresh file. The source directory contains the body and red inlays before the fork revision. The script keeps their shared vertices fixed and leaves the source files in place.

```zsh
OUT="$(mktemp -d "$P/final/fork-run.XXXXXX")"
python3.12 tools/art/study/print_fork.py "$P/final/Dark" "$OUT/blackfinal.npz"
```
