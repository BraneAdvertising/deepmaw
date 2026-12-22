# Abyssal · White teeth and recessed red panels

![Assembled roar with white teeth, black spikes, a curled tongue and five recessed tail lights](print/Mod-Roar.jpg)

**Choose the panel kit to save the most time and PLA.** It moves every color change onto one small plate. Each black rim holds a group of red markings at the original depth. Close up, you can see a fine seam around the rim. If you prefer an uninterrupted surface across the scales, choose the teeth kit.

| Choose one | Plates to print | Pieces to glue | Estimated total | Total PLA |
| --- | --- | ---: | ---: | ---: |
| [Panel kit · ZIP](local/print/Delivery/Glue-In/Abyssal-Panel-Kit.zip) | 03 + 04 + 02 | 11 | 17 h 43 m | 237 g |
| [Teeth kit · ZIP](local/print/Delivery/Glue-In/Abyssal-Teeth-Kit.zip) | 01 + 02 | 2 | 25 h 45 m | 346 g |
| [Original three-color print](PRINT.md) | One project | 0 | 33 h 14 m | 470 g |

Both ZIPs include the matching 3MF projects, assembly instructions and reference images. The figures are Bambu Studio estimates for the A1 with a 0.4 mm nozzle, textured PEI and Generic PLA. They include supports, flushing and prime towers where used. Allow extra time for plate changes, cleanup and gluing. Fit and print quality still need a physical test.

## Open the projects

Unzip one kit. Open each 3MF separately as a project. Keep the original arrangement, orientation and **100% scale**. Skip mesh simplification so the mating surfaces match. Check the actual spool mapping and slice each plate before printing. The original one-piece body has no sockets.

| Individual project | Filaments in order | Layers | Estimated time | PLA |
| --- | --- | --- | ---: | ---: |
| [03 · Body with panel sockets](local/print/Delivery/Glue-In/03-Black-Body-A1.3mf) | Black | 0.16 mm | 12 h 51 m | 177.14 g |
| [04 · Panels and tongue](local/print/Delivery/Glue-In/04-Red-Panels-A1.3mf) | Black, red | 0.16 mm | 4 h 32 m | 59.22 g |
| [02 · Both tooth rows](local/print/Delivery/Glue-In/02-White-Teeth-A1.3mf) | White | 0.12 mm | 20 m | 0.83 g |
| [01 · Body with red built in](local/print/Delivery/Glue-In/01-Black-Red-Body-A1.3mf) | Black, red | 0.16 mm | 25 h 25 m | 344.67 g |

Plate 04 uses 99 filament changes and flushes an estimated 39.83 g. Both white rows print flat without supports. The other plates use tree supports. Clear all support fragments from the jaws, the underside of the tongue and the recesses. Dry-fit everything before applying small dots of PLA-compatible glue to the hidden flat surfaces. If a piece binds, check its orientation, support residue and the bottom edge for first-layer flare.

## Panel kit only · Plate 04

![From above, with four parts for the left side at the top, four for the right at the bottom and the tongue on the right](print/Trim-Reverse.jpg)

Stand at the front of the printer. Keep the pairs separated as you remove them. The four parts at the **back** of the plate go on **Abyssal’s left**. The four at the **front** go on **his right**. Imagine facing the same way he does.

| Find this shape | Where it fits |
| --- | --- |
| Five red openings | One strip per side of the tail. The wider end goes toward the body. Support the tail while seating each strip. |
| Three broad slashes | Flank. Guide the panel down and inward. |
| Four narrow stripes | Neck. Approach from slightly above the shoulder to clear the scales. |
| Three dots | Eyes. Match the curve of the head, with the black rim facing out. |
| Red curl | Tongue. Fit it **before both tooth rows**. Slide the wide end in from the front and seat the flat underside on the mouth floor, curled tip up. |

| [Face and neck](print/Mod-Face.jpg) | [Side](print/Mod-Flank.jpg) | [Tail](print/Mod-Tail.jpg) |
| --- | --- | --- |
| ![Eye and neck panel seams](print/Mod-Face.jpg) | ![Flank scales and inset stripes](print/Mod-Flank.jpg) | ![Tail strip below black fork](print/Mod-Tail.jpg) |

## Both kits · Plate 02

![Upper row on the left and lower row with both tusks on the right](print/White-Roar.jpg)

All 36 fangs and both tusks share two U-shaped bases. Leave the bases intact. [See the empty tooth sockets](print/Body-Face.jpg).

1. **Upper row first.** Take the longer piece on the left. Turn the flat side up and point the open ends toward the throat. The teeth point down into the mouth.
2. Slide the row in from the front, parallel to the jaw. Keep it about 2 mm away from the roof until it lines up, then lift the base into the groove.
3. Fit the lower row the same way, with both tusks up at the front. Lower the base into its groove. Press gently on the base to seat it.

## Local files and checks

The [aligned STL backup](local/print/Delivery/Glue-In/Abyssal-Glue-In-STL.zip) contains four numbered folders. Import one folder per plate, selecting its files together as one multipart object in millimeters. Preserve their coordinates. The 3MFs include the settings.

The projects, ZIPs and fabrication scripts stay on the preparation Mac in the ignored directory `local/print/`. Under `final/Teeth/`, the jaw work is in `revision.py`, `repair.py` and `align.py`. The panels use `version4.py`, `panels.py`, `tongue.py` and `fixtrim.py`. The print layouts and exports use `plates.py`, `newplates.py`, `release.py` and `kits.py`. The path checks are in `assembly.py`.

Run the following from the repository root to compare each 3MF to the STL backup, check the meshes and fork, and test the seated pieces against the body and each other. The nominal side clearances are 0.265 mm for the tooth rows and 0.21 mm for the scale panels. These are design dimensions. Actual clearance depends on the print.

```zsh
P=art/Abyssal-study/local/print
PYTHONPATH="$P/core:$P/pylib" python3.12 -B tools/test/abyssal_inserts.py
```
