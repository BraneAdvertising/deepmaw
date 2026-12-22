# Abyssal · Clear slots

For wider joins on six red markings, use [reinforced plates 16 and 17](REINFORCED.md) together. Keep this kit if you already printed 14 or 12.

[Complete A1 kit](local/print/Delivery/Glue-In/Abyssal-Clear-Slots-Kit.zip) · [Black body](local/print/Delivery/Glue-In/14-Open-Inlay-Slots-A1.3mf) · [Optional samples](local/print/Delivery/Glue-In/15-Open-Slot-Samples-A1.3mf) · [Red placement map](print/Clear-Map.png)

![Abyssal with individual recessed red markings and white teeth](print/Inlay-Roar.jpg)

Use **14** in place of 11 and **15** in place of 13. Keep **12** for the red inlays and **02** for the tooth rows. Previously printed red and white parts still fit the same sockets.

## What changed

![Section through two right side slots. Orange support paths in the original cross the outlines of the red inserts. The revised slice leaves both openings clear.](print/Support-Paths.png)

Both views cut through the same two slots near the right shoulder. Orange traces the sliced support paths. Red outlines show where the inserts sit after assembly. The black scales and the openings have exactly the same shape in both versions.

The projects use Bambu support painting. Keep automatic tree supports on. A small branch supports the tip of a scale beside the right rear slash. Other branches still support the jaw and raised tail where needed. Remove the outside trees before fitting the inserts.

## Try the sample first

1. Open each 3MF **as a project**. Keep the painted supports, saved orientation, full mesh and 100% scale. STL files lose the support paint. Generic 3MF readers can flag or ignore the Bambu-specific paint attributes.
2. Print the red plate and keep it in the [numbered layout](print/Clear-Map.png). Use only the spares from the two shaded areas for the trial.
3. Print the three black blocks on 15. With the openings facing you, try **left S2**, **left N2**, **R5** and **one eye** from left to right. The other eye is a spare. Place each flat base inward without glue.
4. Check the upper rims for sag or loose strands. The black lips bridge open air in these projects. If a trial piece binds, clear any strands and check the base for first-layer flare before printing the full figure. The [previous kit](INLAYS.md) is available if the supported rims suit your filament better.

![Four trial pieces in the three sample blocks](print/Inlay-Sample.jpg)

## Plates and time

| Project | PLA | Estimated time | Weight |
| --- | --- | ---: | ---: |
| [12 · Inlays, tongue and five spares](local/print/Delivery/Glue-In/12-All-Red-Inlays-A1.3mf) | Red | 35 m 57 s | 3.50 g |
| [15 · Optional test blocks](local/print/Delivery/Glue-In/15-Open-Slot-Samples-A1.3mf) | Black | 33 m 33 s | 5.37 g |
| [14 · Body with support blockers](local/print/Delivery/Glue-In/14-Open-Inlay-Slots-A1.3mf) | Black | 12 h 45 m 07 s | 174.33 g |
| [02 · Tooth rows](local/print/Delivery/Glue-In/02-White-Teeth-A1.3mf) | White | 19 m 08 s | 0.83 g |

The three required plates total **13 h 40 m 12 s and 178.66 g**. With the trial plate the estimate is 14 h 13 m 45 s and 184.03 g. The body alone saves 12 m 40 s and 2.50 g over 11.

Bambu Studio 2.8.2.61 estimates for the A1, 0.4 mm nozzle, textured PEI and Generic PLA. The black and red projects use 0.16 mm layers, the white rows 0.12 mm. Allow extra time for plate changes and assembly.

Use the [assembly instructions and side views](INLAYS.md#place-the-markings) with the [updated map](print/Clear-Map.png). The earlier guide’s support cleanup list refers to 11. On 14, check the recesses for stray strands before gluing.

## Verification

The original slice placed support inside eight of the 30 markings and at the tongue seat. The revised slice leaves all 30 openings, the tongue seat and the four sample sockets clear in the tested preview. Slicer versions can place the branches differently. Check the support paths in Preview before printing. Physical fit, bridging and cleanup remain untested.

Run the project comparison from the repository root. It checks that only support paint and names changed between 11 and 14 and between 13 and 15. The local scripts under `local/print/final/Solo/Clear/` check support lines and arcs against the CAD sockets and seated parts. They also check support beneath the right rear scale tip.

```zsh
P=art/Abyssal-study/local/print
PYTHONPATH="$P/core:$P/pylib" python3.12 -B tools/test/abyssal_supports.py
```
