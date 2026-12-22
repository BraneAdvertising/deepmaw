# Abyssal · Individual inlays

**For easier cleanup, use the [revised black body and samples](CLEAR-SLOTS.md).** Plates 14 and 15 use support blockers in the sockets. Plates 12 and 02 stay the same.

[Download the A1 kit](local/print/Delivery/Glue-In/Abyssal-All-Inlays-Kit.zip) · [STL backup](local/print/Delivery/Glue-In/Abyssal-All-Inlays-STL.zip) · [Placement map](print/Inlay-Map.png) · [Compare kits](INSERTS.md)

![Roaring Abyssal with black scales, a curled fork, recessed red markings and two rows of white teeth](print/Inlay-Roar.jpg)

The black scales around the four neck stripes and three side slashes on each side now print with the body. A narrow clearance follows each red shape. The lines around the groups of markings disappear. The eyes and tail use the same sockets as the [previous kit](CONTINUOUS.md).

| Four removable covers | Individual inlays |
| --- | --- |
| ![Panel outlines on the neck and side](print/Continuous-Flank.jpg) | ![Uninterrupted scales around each red marking](print/Inlay-Flank.jpg) |

## Print order

Use an A1 with a 0.4 mm nozzle, textured PEI and Generic PLA. Open each 3MF as its own project in Bambu Studio. Keep the saved layout, full mesh and 100% scale. Check the selected spool before each plate. The projects use one filament each without a prime tower. Use **11 and 12 together**. You can reuse 02 from the older kits.

| Project | PLA | Estimated time | Weight |
| --- | --- | ---: | ---: |
| [12 · Inlays, tongue and five spares](local/print/Delivery/Glue-In/12-All-Red-Inlays-A1.3mf) | Red | 35 m 57 s | 3.50 g |
| [13 · Optional socket samples](local/print/Delivery/Glue-In/13-Optional-Socket-Samples-A1.3mf) | Black | 34 m 43 s | 5.55 g |
| [11 · Body with 30 sockets](local/print/Delivery/Glue-In/11-Unbroken-Scales-A1.3mf) | Black | 12 h 57 m 47 s | 176.83 g |
| [02 · Both tooth rows](local/print/Delivery/Glue-In/02-White-Teeth-A1.3mf) | White | 19 m 08 s | 0.83 g |

Bambu Studio 2.8.2.61 estimates **13 h 52 m 52 s and 181.16 g** with spares, or **14 h 27 m 35 s and 186.71 g** with the optional black samples. This excludes plate changes, cleanup and assembly. The black and red projects use 0.16 mm layers and tree supports. The white rows use 0.12 mm layers without supports.

On the same slicer, 07 + 08 + 09 + 02 took an estimated 14 h 27 m 31 s and 186.83 g. The new kit saves **34 m 39 s and 5.67 g** per figure. The 14 new markings replace four black covers and four red backings, bringing the total from 27 to 33 glue joints.

## Check the fit

![Three black test blocks with the left side insert, left neck stripe, right tail marking and eye](print/Inlay-Sample.jpg)

Print 12 and 13 first to check the fit before the long body print. Use the five spares in the shaded boxes on the map. In the photo, the large block takes **left S2**, the middle block takes **left N2** and the double block takes **R5** and **one eye**. Keep the other eye as a spare.

The sockets use the same geometry and print angle as the figure. Support placement can differ. Let the parts cool, remove support, then dry-fit with the flat ends inward. If a part sticks, check for support residue in the pocket and a flared first layer on the red base before trying again. Physical fit and finish remain untested.

## Place the markings

![Plate 12 viewed from above, with side, neck and tail pieces numbered and the spare pieces shaded](print/Inlay-Map.png)

Keep the parts on the bed in order. The far half of the plate goes on **his left**, the near half on **his right**, as if you were facing the way he is. Handle one piece at a time with tweezers. Dry-fit first, then use a small dot of PLA-compatible glue on each hidden base. Keep glue off the rims and exposed faces.

**Check for supports** in all six side sockets, around N1 and N2 on his left and in R3 on his right tail. Clear the full depth of each pocket. The middle side slashes extend deepest.

| His right | His left |
| --- | --- |
| ![Right side from hind leg to shoulder and neck](print/Inlay-Flank.jpg) | ![Left side with the shoulder at left](print/Inlay-Other.jpg) |

1. **Sides and neck.** Hold the shaped face toward you. The flat face that touched the plate goes into the slot. For his left, rotate the part half a turn in that view. Approach from slightly above, then slide inward and down. Start at S1 near the hind leg and move forward to S3 by the shoulder. Work up the neck from N1 above the shoulder to N4 below the jaw. Keep the red recessed.
2. **Tail.** Support the tail from behind. Fit the [left](print/Continuous-Left.jpg) and [right](print/Continuous-Tail.jpg) rows from the body end at 1 to the fork at 5. Seat each piece flat side in.
3. **Eyes.** Fit three domes per side, flat end first. All eight domes are interchangeable.
4. **Mouth.** Slide the [tongue](print/Inlay-Face.jpg) in wide end first, tip curled up. The longer [tooth row](print/White-Roar.jpg) on the left of 02 goes in first, flat side up, open ends toward the throat. Slide parallel to the roof with about 2 mm of clearance, then lift into the groove. Fit the lower row last with its tusks up at the front. Press on the bases only.

## Local checks

Print files and CAD sources stay on the preparation Mac under `local/print/`. In `final/Solo/Inlays/`, run `build.py` before `sampler.py`. The sampler uses the saved 34-piece layout in `Pilot/` as its input. It adds the two trial stripes and creates the three black blocks. The assembly and sample renders come from `Display/` and `Fitted/`. The local scripts `export.py`, `backup.py`, `map.py` and `kit.py` package the projects, reference images and directions.

From the repository root, the following test checks both kits against their STL backups, including bed contact, manifold geometry, seated clearances, collisions and sampled entry paths. The local slicer check in `paths_test.py` uses the saved G-code to locate support and verify the red toolpaths.

```zsh
P=art/Abyssal-study/local/print
PYTHONPATH="$P/core:$P/pylib" python3.12 -B tools/test/abyssal_continuous.py
```
