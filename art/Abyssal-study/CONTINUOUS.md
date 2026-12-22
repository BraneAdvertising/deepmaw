# Abyssal · Continuous scales

[Download the A1 kit](local/print/Delivery/Glue-In/Abyssal-Continuous-Scales-Kit.zip) · [STL backup](local/print/Delivery/Glue-In/Abyssal-Continuous-Scales-STL.zip) · [Compare kits](INSERTS.md)

![Complete figure with the black fork and raised chest](print/Continuous-Roar.jpg)

The black body runs continuously around the eyes and the tail. Six identical domed eyes and ten shaped tail inlays sit in individual sockets, leaving a fine border around each red piece. The four stripe panels still have seams at the neck and sides. The tongue and two white tooth rows complete the figure.

| [Head](print/Continuous-Face.jpg) | [Tail](print/Continuous-Tail.jpg) |
| --- | --- |
| ![Three individual eyes below the brow](print/Continuous-Face.jpg) | ![Five recessed openings and the black fork](print/Continuous-Tail.jpg) |

## Print order

Open each 3MF as a project in Bambu Studio. Keep the layout and 100% scale, skip mesh simplification and check the spool selected for each plate. Print one color at a time. Use 07 for the body. Earlier bodies have different sockets. You can reuse the tooth rows from 02 and the neck and flank pieces from 05 and 06.

| Project | PLA | Time | Material |
| --- | --- | ---: | ---: |
| [09 · Red inserts, tongue and spares](local/print/Delivery/Glue-In/09-Red-Spots-And-Stripes-A1.3mf) | Red | 41 m 19 s | 4.68 g |
| [10 · Optional fit sample](local/print/Delivery/Glue-In/10-Optional-Fit-Check-A1.3mf) | Black | 15 m 21 s | 0.64 g |
| [07 · Body](local/print/Delivery/Glue-In/07-Continuous-Scales-A1.3mf) | Black | 12 h 43 m 56 s | 175.26 g |
| [08 · Neck and side covers](local/print/Delivery/Glue-In/08-Neck-And-Side-Covers-A1.3mf) | Black | 42 m 36 s | 6.04 g |
| [02 · Two tooth rows](local/print/Delivery/Glue-In/02-White-Teeth-A1.3mf) | White | 19 m 51 s | 0.83 g |

Bambu Studio estimates **14 h 28 m and 186.81 g** for the figure with spares, or **14 h 43 m and 187.45 g** including the sample. Allow extra time for plate changes and assembly. The settings use an A1 with a 0.4 mm nozzle, textured PEI, Generic PLA, 0.16 mm layers and tree supports. The white rows use 0.12 mm layers with no supports. No plate has a mid-print color change or prime tower.

## Check the fit first

![Sample with the spare R5 inlay on the left and a spare eye on the right](print/Continuous-Sample.jpg)

Plate 10 reproduces the actual right tail and eye sockets at their print angles. Use the isolated group of three spares at the far right of 09. Test the extra **R5 on the left** of the sample and **a spare eye on the right**, flat side in. Dry-fit only. If a piece binds, check for support residue or a flared first layer. The nominal clearances passed digital checks. Physical fit and adhesion remain untested.

## Place the red pieces

![Top-down layout of all 24 red parts, with L1–L5 and R1–R5 numbered from body to fork](print/Continuous-Map.png)

Let the plate cool. Keep the rows in order as you lift the pieces. Use tweezers to handle one piece at a time. Dry-fit before applying tiny dots of PLA-compatible glue to the hidden flat surfaces. Keep glue away from exposed edges.

1. **Tail.** Standing at the front of the printer, the far row goes on Abyssal’s [left](print/Continuous-Left.jpg) and the near row on his [right](print/Continuous-Tail.jpg). Start at the body end with 1 and work toward the fork at 5. Clear support from **R3**, the middle recess on his right. Support the tail from behind. Seat each piece flat side in, leaving its red face below the black rim.
2. **Eyes.** Place three identical domes per side with their flat ends in the sockets. The kit includes two spare eyes.
3. **Neck and sides.** Match 08 to the same positions on 09. Lay the red backings flat. Lower each black cover over the raised marks. Four narrow stripes fit the neck and three broad slashes fit the [flank](print/Continuous-Flank.jpg). Try the pair in the body before gluing the layers together. Once set, angle each panel down and inward from just above the shoulder.
4. **Mouth.** Slide the tongue in wide end first, curled tip up. Install the [upper row](print/White-Roar.jpg) from the left of plate 02 first, flat face up and open ends toward the throat. Slide parallel to the roof, leaving about 2 mm until aligned, then lift it into the groove. Seat the lower row last with its tusks at the front. Press on the bases.

## Local verification

The print files and scripts stay on the preparation Mac under `local/print/`. In `final/Solo/Flush/`, `base.py` restores the uninterrupted surface and cuts the retained sockets. `tidy.py` builds the new sockets and inserts. `sample.py` adds the test block and three spares. `export.py` and `slow.py` package the projects and retain the slower first layer on plate 09. `map.py`, `backup.py` and `kit.py` produce the layout and archives.

The test compares all five 3MFs with the STL backup. It checks the single-color assignments, mesh integrity, fork, bed contacts, insert travel, clearance, assembled collisions and fit of the spares in the sample. Run it from the repository root.

```zsh
P=art/Abyssal-study/local/print
PYTHONPATH="$P/core:$P/pylib" python3.12 -B tools/test/abyssal_continuous.py
```
