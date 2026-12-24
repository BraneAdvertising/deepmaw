# Work of others in DEEPMAW

Everything here is allowed in a commercial game. Rules: docs/PORT.md, rule 7.
| item | author | source | licence | version / date | our files | changes |
|---|---|---|---|---|---|---|
| fdlibm (polynomials of sine, exponential, logarithm, arc tangent) | Sun Microsystems, Inc. | https://www.netlib.org/fdlibm/ | fdlibm notice: use, copy, modify and distribute freely if the notice is kept; the notice stands in the file | 5.3 | godot/core/MathF.cs | written anew in C#, only the constants and the way of reducing are theirs |
| Godot Engine 4.8 | Godot Engine contributors | https://godotengine.org | MIT | 4.8 stable | engine | none |
| Coral Ground 02 (colour, normals, 1k) | Rob Tuytel, Poly Haven | https://polyhaven.com/a/coral_ground_02 | CC0 1.0 (https://polyhaven.com/license, read 2026-12-24) | fetched 2026-12-24 | godot/assets/sea/coral_ground_02_*.jpg | renamed only |
| Inter (variable font) | The Inter Project Authors | https://github.com/google/fonts/tree/main/ofl/inter (from https://github.com/rsms/inter) | SIL Open Font License 1.1, text in godot/ui/fonts/Inter-OFL.txt | 4.1, fetched 2026-12-24 | godot/ui/fonts/Inter.ttf | file renamed, content unchanged |
| icons, wordmark, monster portraits, pictures behind the interface demo | DEEPMAW | js/ui_art.js, kaiju/*.glb, the web version | own work | 2026-12-24 | godot/ui/icons, godot/ui/portraits, godot/ui/demo | drawn from the web version |
| .NET runtime 10 (inside the built programs) | .NET Foundation and contributors | https://github.com/dotnet/runtime | MIT | 10.0 | exported programs | none |
| Mesa llvmpipe (tool only, never shipped) | Mesa contributors | https://mesa3d.org | MIT | Ubuntu 25.2.8 package | none | none |
| Office fronts Facade018A, Facade019A, Facade020A, Facade006, Facade021A, Facade022A, Facade023A, Facade024A, Facade025A, Facade005 | ambientCG (Lennart Demes) | https://ambientcg.com/a/ + name | CC0 1.0 | 1K JPG, 2026-12-24 | speedtest/assets/facades_*.jpg | joined to layers, normal and roughness packed |
| Walls brick_wall_006, dark_brick_wall, concrete_wall_008, painted_plaster_wall, white_sandstone_bricks_03, mixed_brick_wall | Poly Haven | https://polyhaven.com/a/ + name | CC0 1.0 | 1K JPG, 2026-12-24 | speedtest/assets/walls_*.jpg | joined to layers, normal and roughness packed |
| Grounds asphalt_02, concrete_pavement, leafy_grass, coast_sand_01, grey_roof_01, aerial_grass_rock | Poly Haven | https://polyhaven.com/a/ + name | CC0 1.0 | 1K JPG, 2026-12-24 | speedtest/assets/ground_*.jpg | joined to layers, normal and roughness packed |
| Sky kloofendal_48d_partly_cloudy_puresky | Poly Haven | https://polyhaven.com/a/kloofendal_48d_partly_cloudy_puresky | CC0 1.0 | 2K HDR, 2026-12-24 | speedtest/assets/sky.hdr | brightness of the sun capped |
| Shore animals, beach things, the newsreel's ships and tower | DEEPMAW | js/kinds.js, js/story_reel.js, exported by tools/port/story_assets.mjs | own work | 2026-12-24 | godot/assets/story/*.glb | none |
| Voice lines of the prologue and chapters 1 and 2 | DEEPMAW, web version | snd/vo | **origin and licence still to be confirmed by the owner** (docs/STORE.md says the same of everything in snd/) | 2026-12-24 | godot/assets/story/vo | none |
