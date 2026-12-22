# Abyssal · Reinforced red inlays

[Complete A1 kit](local/print/Delivery/Glue-In/Abyssal-Reinforced-Inlays-Kit.zip) · [Placement map](print/Reinforced-Map.png) · [Assembly instructions](local/print/Delivery/Glue-In/Reinforced-Assembly.txt) · [STL backup](local/print/Delivery/Glue-In/Abyssal-Reinforced-Inlays-STL.zip)

**Pair black 16 with red 17.** Six red pieces have wider joins and matching slots. If you already printed body 14 or red 12, stick with the [clear slots kit](CLEAR-SLOTS.md). Both versions take the same white tooth rows from 02.

![Roaring Abyssal with recessed red markings, white teeth and a black forked tail](print/Reinforced-Roar.jpg)

## Quick fit test

[Two-plate test kit](local/print/Delivery/Glue-In/Abyssal-Fit-Test.zip) · [Black 18](local/print/Delivery/Glue-In/18-Reinforced-Samples-A1.3mf) · [Red 19](local/print/Delivery/Glue-In/19-Red-Fit-Check-A1.3mf)

Try these plates first if you want to check fit before printing the complete red set. **Skip 19 if you have printed 17.** The same five trial pieces are in the shaded boxes on the [full placement map](print/Reinforced-Map.png).

| Trial | Time | PLA |
| --- | ---: | ---: |
| 18 · Three black blocks | 26 m 08 s | 3.55 g |
| 19 · Four red inserts and one spare eye | 12 m 53 s | 0.37 g |
| **Both** | **39 m 01 s** | **3.92 g** |

![Top view of the red pieces and front view of the black blocks with S1 and N4 turned 180 degrees](print/Fit-Map.png)

Use the same spools you plan to use for the figure. Let the bed cool. Clear external supports, then try the pieces without glue. With the shaped face toward you, rotate S1 and N4 half a turn from the plate view. Put the flat face inward. S1 points down and left at its narrow end. R5 slopes up to the right. Either eye fits.

The side, neck and tail should sit below the scales. The eye should project above the rim. A glue-in part may fall out when tilted. If a piece binds, stop and check its orientation, the top of the opening for sag and the base for a flared first layer. Keep a tight part for measurement before sanding.

The test and full projects both omit two tiny details at left S1 that produced disconnected dots in the slice. The red base, width of the join and socket clearance stayed the same. Earlier 16 and 17 prints are compatible.

## Where the extra material goes

The narrowest joins sit between wider sections of the markings. Those joins take the strain when you lift the parts off the bed or press them into the slots. Widening just those areas keeps the ends tapered and the red faces recessed behind the black scales.

![Cross sections of the right rear slash and the upper left neck marking before and after widening](print/Reinforced-Widths.png)

Each row compares the same cut through the original pinch point, 0.10 mm above the bed. These are model dimensions. The ends still narrow to a point.

| Marking | Original 12 | Reinforced 17 |
| --- | ---: | ---: |
| Left S1 · near the hind leg | 1.00 mm | 1.67 mm |
| Right S1 · near the hind leg | 0.86 mm | 1.69 mm |
| Left N3 | 0.76 mm | 1.38 mm |
| Left N4 · below the jaw | 0.70 mm | 1.37 mm |
| Right N1 · above the shoulder | 0.97 mm | 1.39 mm |
| Right N3 | 0.87 mm | 1.38 mm |

## Print and test

Open each 3MF as a project in Bambu Studio. Keep the full mesh at 100%, saved orientation and painted supports. The STL backup loses the support paint. The projects use a Bambu Lab A1, 0.4 mm nozzle, textured PEI and Generic PLA. Each plate uses one spool.

| Suggested order | PLA | Layer height | Estimate | Weight |
| --- | --- | ---: | ---: | ---: |
| [17 · Markings, tongue and five spares](local/print/Delivery/Glue-In/17-Reinforced-Inlays-A1.3mf) | Red | 0.16 mm | 34 m 51 s | 3.33 g |
| [18 · Optional socket samples](local/print/Delivery/Glue-In/18-Reinforced-Samples-A1.3mf) | Black | 0.16 mm | 26 m 08 s | 3.55 g |
| [16 · Body](local/print/Delivery/Glue-In/16-Reinforced-Slots-A1.3mf) | Black | 0.16 mm | 12 h 45 m 22 s | 175.16 g |
| [02 · Tooth rows](local/print/Delivery/Glue-In/02-White-Teeth-A1.3mf) | White | 0.12 mm | 19 m 08 s | 0.83 g |

Bambu Studio 2.8.2.61 estimates **13 h 39 m 21 s and 179.32 g** for the three required plates. This adds 0.66 g over the clear slots kit. With 18 and the spares from 17, allow 14 h 05 m 29 s and 182.87 g, plus cleanup and assembly.

![Four trial sockets with the spare side slash, upper neck stripe, tail mark and eye installed](print/Reinforced-Sample.jpg)

1. Let the red plate cool. Keep the pieces in [plate order](print/Reinforced-Map.png) and lift each by its thickest section. The back half is his left and the front half is his right.
2. Try the spares on 18 before committing to the body. From left to right, fit **left S1, left N4, R5 and one eye** with their flat bases inward. Keep the second spare eye as a backup. Look for sag at the black rims and a flared first layer on the red bases.
3. Remove the external trees carefully, especially beside the rear right slash. Dry-fit the markings one at a time. Start at the hind leg for the side, at the shoulder for the neck and at the body end for the tail. Press on the bases. Stop if a piece binds.
4. Apply a tiny dot of PLA-compatible glue to each hidden base once the fit is right. Fit the tongue before the upper and lower tooth rows. The [full instructions](local/print/Delivery/Glue-In/Reinforced-Assembly.txt) cover orientation and the mouth.

| His right | His left |
| --- | --- |
| ![Right flank and neck](print/Reinforced-Flank.jpg) | ![Left flank and neck](print/Reinforced-Other.jpg) |

## Digital checks

All 33 fitted pieces cleared the body and each other. All six joins stayed connected in seven sampled layers through 1.08 mm. The tested support paths cleared all 30 markings, the tongue seat and the four trial sockets. A branch still supports the scale beside right S1. Check Preview again if you change profiles or slicer versions. Physical strength, bridging and fit still need a print test.

Run the following check from the repository root with the local kit present. It compares the 3MFs with the backup STLs, counts painted faces, measures the six joins at three heights and checks the assembly and trial fits. The local scripts in `local/print/final/Solo/Trial/` check the revised slices against the previous `Solo/Ribs/` version. The smaller red plate uses the same profile as 17. All five pieces have a connected first layer, and the slice shows material below each subsequent section.

```zsh
P=art/Abyssal-study/local/print
PYTHONPATH="$P/core:$P/pylib" python3.12 -B tools/test/abyssal_reinforced.py
```
