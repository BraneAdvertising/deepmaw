# DEEPMAW · Browser character pack

All 16 GLBs have one skeleton each, three detail levels, a diagnostic animation, a set of resting maps and six WebP sidecars. The pack was tested with three.js r170. All four species reached the requested limb limits in isolated sweeps at all three LODs. The [test scope](#what-the-measurements-cover) describes which surfaces were checked. For procedural animation, see [driving limbs](#driving-limbs).

**Upgrading an existing game** — Replace the model, the six corresponding sidecars, the manifest and the adapter together. Refresh cached copies. The bone and anchor names and their parents are unchanged across this revision. Joint positions, skinning, maps, anchors and clip timings have changed. In particular, read the resting jaw angle from each form. Deepmaw now rests at 3.6° and the other three at 12°.

**Round 33: GORMAUL is a new model** (sculpted in code, `tools/ape/README.md`). What this file says about the old Gormaul (counts, anatomy, clearance sweeps, tooth checks, pictures) no longer applies. Same bones, parents and anchors at new places; all forms add `x_thumb`, `x_finger_1` and `x_finger_2` (_L, _R; two fingers each), forms 0 to 2 also `x_tail_1` .. `x_tail_5`. Meshes per form: head_skin, body_skin, mantle, ridge, bracers, knuckles, teeth, gums, tongue, eyes, fur and the six breakables, in `_LOD0` .. `_LOD2`. A fifth material, `fur`, is alpha tested (0.42) and double sided. The shapes `chg_2`, `chg_5` and `wound_open` are gone. Triangles of form 3: 41,918 / 13,281 / 1,164. js/flesh.js does not touch this model. js/bc7.js keeps the alpha of the hair.

Start with the [four Titan portraits](checks/portraits.jpg), [24-second film](checks/titans.mp4), [before and after in three.js](checks/revisions.jpg) and [charge and damage from behind](checks/rear_charge.jpg) in the full ZIP. The film shows six seconds each of Deepmaw, Gormaul, Skritch and Ferrox. The portraits and film use the LOD0 meshes, skinning, morphs and textures from the exports. The environments, extra lights, camera moves and performances belong to the previews. Each game file retains just the diagnostic clip. The [side-by-side displays](checks/displays.mp4) show all four Titans under the viewer's WebGL lights.

The separate **Kaiju Viewer.html** includes the exact game files, sidecars and adapter in a single local page. Open it directly in a WebGL 2 browser. Select a species and F0–F3, then choose a camera or drag to orbit. Double-click to restore framing. Use **Play threat** to watch the six-second display on the selected rig. Pause, scrub, switch stages at the same frame, or use the arrow buttons to step. **Back to pose** restores the manual controls. The preview uses three.js studio lighting. All 16 assets are embedded, so the page is large. Only the selected model is decoded for rendering.

## First load

Serve this folder over HTTP. The example assumes it is mounted at `/kaiju/` and uses your existing three.js r170 import map.

```js
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js'
import { bindKaiju } from '/kaiju/runtime.js'

const root = '/kaiju/'
const pack = await fetch(root + 'manifest.json').then(r => r.json())
const form = pack.characters.deepmaw.forms[3]
const gltf = await new GLTFLoader().loadAsync(root + form.glb)
const creature = await bindKaiju(gltf, form, root + 'deepmaw/')
scene.add(creature.scene)
creature.setLOD(0)
creature.setSwim(0)
creature.setJaw(form.jaw.rest)
creature.setTurn(0)
creature.setDamage(0)
creature.setCharge(0)
```

**Select one LOD and one state of each breakable.** A raw viewer may draw all alternatives together. The adapter handles this selection and loads the six extra maps. If handling visibility yourself, start from the mesh nodes whose `extras.initiallyVisible` is true. A multi-material mesh may become a group of primitives. Set visibility on its containing group and broadcast morph weights to each applicable primitive. Each GLB requires only EXT_texture_webp. Each independently driven instance needs its own skeleton, materials and uniforms.

- The frame is in metres with +Y up, +Z forward and +X character left. Bind rotations are identity and scales are one. The origin is on the ground beneath the hips. In the manifest, translation is parent-relative and position is in the character frame. The same convention applies to the anchors. Rotations use XYZW quaternions at bind and degrees in the pose list.
- `setJaw(gape)` accepts 0–75°. Its X rotation is the requested angle minus `form.jaw.rest`. The corrective `jaw_open_fix` rises from 0 at bind to 1 at 75°. The requested 70% reduction in Deepmaw's resting opening changes the closed and maximum offsets to −3.6° and +71.4°. The other forms use −12° and +63°. Ferrox automatically opens the hatch to at least 24° before the emitter advances.
- Use `setTurn(degrees)` to aim left (+60°) or right (−60°). It writes the two neck rotations and the head. Gormaul takes more of the turn at the skull. Deepmaw uses the spine and chest as well, sharing up to 30° with the trunk and lifting the snout by up to 20° on a wide bite. Jaw, charge and swim changes recompute an active Deepmaw turn. Apply extra offsets after these calls. Use zero to return to the current base posture. Simple neck yaw combined with a wide gape can catch a shoulder on Deepmaw or on charged young Gormaul.
- For Deepmaw, `creature.setSwim(0)` restores the raised land stance. Blend toward `creature.setSwim(1)` for the level swimming posture. The control writes the local X rotations listed in `rom_test.poses.Swim` on the spine, chest, neck, head and upper arms. Apply additional steering afterward. A later `setLimb` call replaces the corresponding upper arm rotation. The legs and tail remain available for your own strokes. This control has no effect on the other species.
- `morph(name, value)` broadcasts an influence between 0 and 1. With the organic jaw at 75°, use `morph('tongue_out', 1)` to lift and extend the tongue past the front row. Retract it before closing the mouth. The four tongue bones remain available for curls. Play `gulp_1`, `gulp_2` and `gulp_3` successively with some overlap to carry the swallow into the neck. The manifest lists every recipient in `targetsByMesh`.
- `setCharge(t)` drives five sequential mechanical or organic changes. Apply smoothstep across each manifest interval and hold completed stages. Bone entries marked tx, ty or tz are additive metres in the parent frame. Use the listed degrees for rotation. The adapter animates the light with the order texture's green channel. To reproduce the discharge pose, start from neutral, clear the turn and swim controls, set charge to 1 and the jaw to 75°, then apply `form.rom_test.poses['Pitch A']` to look up 70°.
- `setDamage(t)` starts the first injury above zero, the second at 0.48 and the third at 0.79. An optional second argument overrides the stage. Armor stages 1 and 2 correspond to injuries 2 and 3. The helper swaps parts and drives brow pain, a swollen left eye and the organic flank wound. Use the right-eye target to change sides. Call `tick(elapsedSeconds)` each frame for Ferrox's damaged visor flicker. The fractured glass pattern is in the wounded maps.
- Use sRGB for base color and emissions. Use linear data for ORM, normals and the order map. Set external images to `flipY = false`. The order map has wound priority in red, charge timing in green and an unused blue channel. WebP compression can soften the thresholds. The shader patch in runtime.js targets the r170 chunks.
- LOD1 retains facial, charge and damage controls. LOD2 provides a simple closed oral interior and an articulated jaw, with much less detail and no breakable alternatives. The distant silhouette is simplified.

### Four characters on screen

For fewer draw calls, the optional `batch.js` helper groups compatible skinned primitives by LOD and material. Call it on a fresh, unposed load, before the adapter, shadows and any custom material changes. The helper uses the same three.js r170 add-ons as GLTFLoader.

```js
import { batchKaiju } from '/kaiju/batch.js'

const gltf = await new GLTFLoader().loadAsync(root + form.glb)
batchKaiju(gltf)
const creature = await bindKaiju(gltf, form, root + form.glb.split('/')[0] + '/')
```

Teeth and other rigid parts keep their skin weights. The source nodes remain under a hidden group. Skip this optimization if the game changes their individual materials, layers or visibility. The helper leaves morph recipients, breakables and removable armor independent. Use a new loaded instance to go back to individual draws. Dispose of the extra geometries along with the rest of the scene.

| Four Titans together | Original draw calls | With batching | Visible triangles |
| --- | ---: | ---: | ---: |
| LOD0 | 268 | 101 | 163,264 |
| LOD1 | 232 | 100 | 48,570 |
| LOD2 | 70 | 19 | 6,894 |

These counts come from one opaque pass without shadows in Chromium. The test used all four species at the same growth stage and repeated this for F0 through F3. Seven images per stage included independent charge and damage controls, mixed LODs and a return to the initial pose. The return matched the starting image exactly. Both drawing paths rendered identical triangle counts. Changing the draw order affected at most 38 pixels in a 1,792 × 560 capture. The manifest records each comparison in `fourCharacterTest`. Texture sizes stay the same, so measure memory and frame rate on the target devices.

## What changed

**Deepmaw** carries a low, broad skull on a heavier neck. Scaled ridges run from the snout across the recessed [cyan eye](checks/deepmaw_eye.png) and back into swept cheek plates. A few long, hooked fangs remain visible under the upper lip at rest. They pass outside the lower jaw. The shorter irregular teeth and tongue are concealed until the jaw opens. The arched lure and groups of long spines frame the back, with the main light organs along the flanks. Each gill fan pivots from a fleshy collar. The inflated pouch stays opaque.

The Mawlet starts low. Each stage stands taller through the chest. On land the adult carries its spine higher than the brief's nearly level stance. The swim control restores that lower line. See the [12° and 3.6° resting poses](checks/deepmaw_redesign.jpg), [four stages on land and in the water posture](checks/deepmaw_growth.jpg) and [eight-second pose preview](checks/deepmaw_swim.mp4). Portrait framing follows jaw length. The body views use the same camera for both builds. The preview isolates the posture change with the feet planted. Swimming propulsion and foot placement are up to the game.

**Ferrox** has a lowered visor slit, deeper helmet and reinforced neck bearing. The new support clears the shoulder housings during a [turn with the hatch open](checks/ferrox_turn.jpg). The grinder keys follow their plates and the inner studs move with the emitter. The chest shutters open onto the reactor. From behind, [the radiators heat in sequence](checks/ferrox_exhaust.jpg) as they extend. Thickened legs, layered shoulder shells and twin tool mounts carry the mass. The damaged forearms expose severed lines and the visor can crack and flicker. Adult and Titan armor comes off in two stages. The machine has no tail or soft tongue. It has a solid intake back, reserved tongue nodes and an above-ground intake. See the manifest for omitted soft-tissue targets. Hydraulic and conduit assemblies are fixed within their parent links. They have no independent telescoping or cable simulation.

**Gormaul** braces on broad knuckle pads beneath two columns of chipped basalt. A raised crest, folded lids and large recessed nostrils shorten the apparent muzzle. The upper lip wraps over the canine roots and partly hides the worn incisors. The canines pass outside the lower lip as the jaw closes. The longer neck and carved inner shoulders leave room for a turn. The ground reach uses hip and wrist compensation to keep the knuckles down. The crust lifts from the shoulders and fists during charge. There is no tail.

**Skritch** stays low on long claws. Torn mobile ears, a dark nasal pad, raised whisker follicles and heavy cheek pouches frame the green eyes. The stained upper incisors emerge behind a folded lip and curve toward the chin. Their worn tips pass outside the lower lip when the mouth closes. The two detailed LODs add paired lower incisors and uneven cheek teeth, separated by a gap. LOD2 retains the upper incisors for the silhouette. The bare tail has 16 segments. Quills rise through matted fur as the dorsal sacs swell. Tufts, whiskers and swollen sacs can crowd nearby surfaces in compound bends.

The three animals have a continuous skinned facial shell that turns inward through the lips and ends at a dark throat wall. Teeth and tongue are separate. The blink, squint and swollen-eye motions use modeled eyelids and eye recession. Secondary shells overlap at attachments. The broad anatomy is procedural. Bodies and equipment change across ages, but successive portraits can look similar. This is game-resolution work and close views can show facets, especially in ears, hair, armor and the eyes.

The organic injury control `wound_open` raises modeled torn edges and underlying cartilage, hot fissures or ribs through the flank. The order mask and wounded maps supply the remaining injury detail. The damage is localized. No dynamic fluid, free-hanging physics or complete internal skeleton is simulated. Charge light follows an approximate spatial flow. The order texture and the material blends need a shader.

## Geometry and texture budgets

The [growth lineup](checks/growth.jpg) frames each form individually. The full archive also includes [portraits of all 16 forms](checks/stages.jpg) and [chase camera views](checks/chase.jpg). The comparisons of [faces](checks/texture_comparison.jpg), [backs](checks/back_comparison.jpg) and [the Abyssal Titan](checks/deepmaw_f3_surfaces.jpg) use earlier builds as baselines. Both surface detail and geometry have changed since those captures.

- Deepmaw starts with pale green flank bars. These break up into flecks as the hide darkens. (In the Godot port he is shown dark blue at every size since 26 December 2026, the pale bars stay; decision of the lead session, open for the owner: `Blue` in godot/game/Kaiju/KaijuModel.cs, 0 = the painted green.) Scales, sensory pits along the lip and healed rake marks catch the light.
- Ferrox starts in light primer with a construction stripe. Later marks shift through grey-green paint to gunmetal, rust and scorched enamel, with inset panels, weld beads, countersunk fasteners and oil streaks.
- Gormaul's first dark glassy crust gives way to iron stains, ash, chipped basalt and fine cracks that brighten under charge. The nose and jaw retain softer, wrinkled skin.
- Skritch loses patches of pale underfur as the hide becomes more diseased. Fine painted hairs follow the modeled tufts around the sores. Veined ears and sacs contrast with the bare rings on the tail.

Blender 4.5.17 generated a dense displaced surface from each form's intact LOD0 bind pose. Cycles baked tangent normals and ambient occlusion back onto the matching low-resolution atlas. The game maps combine this relief with procedural pores, wrinkles, abrasion and scars. Both healthy and wounded materials use the bake. Broken alternatives use authored surface detail. The separate Titan .blend files are untextured sculpt sources with hidden bake targets. Use the GLBs for the rigs.

The counts below include hidden alternatives. Decimal MB includes the GLB and all six WebPs. The young forms use 1024² maps and the older forms use 2048². LOD1 uses about 28–40% of LOD0. Lower LODs reuse the corresponding full-detail charts. The layout reserves more area for the external face, shoulders, back and tail. Atlas checks cover chart spacing, unique part assignments within each LOD and ring order. Mip filtering and WebP can soften narrow features. Small seams and projection artifacts remain possible. Tangents stay in bind space for morphs. Shape-dependent normals are included for nonrigid morphs where they change.

| Form | Bones | LOD0 | LOD1 | LOD2 | Break pairs | Armor | MB | Sculpt tris |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Mawlet | 46 | 19,180 | 7,622 | 1,584 | 7 | 0 | 4.86 | 2,383,904 |
| Trenchling | 46 | 19,180 | 7,622 | 1,584 | 7 | 0 | 4.84 | 2,383,904 |
| Deepmaw | 46 | 40,484 | 12,740 | 1,696 | 7 | 0 | 9.67 | 3,209,904 |
| Abyssal Titan | 46 | 40,484 | 12,740 | 1,696 | 7 | 0 | 9.66 | 3,209,904 |
| Boltkin | 55 | 19,256 | 6,638 | 1,316 | 6 | 0 | 4.64 | 1,444,160 |
| Proto Mk-I | 55 | 19,616 | 6,870 | 1,316 | 6 | 0 | 4.69 | 1,467,200 |
| Ferrox | 55 | 37,868 | 10,780 | 1,756 | 6 | 8 | 9.57 | 2,661,920 |
| Siege Titan | 55 | 37,868 | 10,878 | 1,756 | 6 | 8 | 9.64 | 2,661,920 |
| Gormlet | 39 | 18,690 | 7,172 | 1,568 | 6 | 0 | 5.03 | 2,739,456 |
| Knucklebrat | 39 | 18,842 | 7,172 | 1,568 | 6 | 0 | 5.16 | 2,778,368 |
| Gormaul | 39 | 41,914 | 12,990 | 1,568 | 6 | 0 | 9.89 | 3,517,888 |
| Ember Colossus | 39 | 41,914 | 12,990 | 1,568 | 6 | 0 | 9.88 | 3,517,888 |
| Squeaklet | 67 | 18,456 | 7,348 | 1,874 | 6 | 0 | 4.17 | 2,366,400 |
| Gutter Runt | 67 | 18,456 | 7,348 | 1,874 | 6 | 0 | 4.18 | 2,366,400 |
| Skritch | 67 | 44,578 | 13,094 | 1,874 | 6 | 0 | 9.90 | 3,343,888 |
| Plague Titan | 67 | 44,578 | 13,094 | 1,874 | 6 | 0 | 9.97 | 3,343,888 |

## Review and known limits

The full ZIP includes [the four faces](checks/faces.jpg), [limb limits](checks/limb_limits.jpg), [the motion reel](checks/rom_test.mp4) and [the silhouettes](checks/lineup.png). The smaller game ZIP omits the checks folder. The three.js close-ups show each Titan at 0°, 25°, 48° and 75° of jaw or hatch travel. See [Deepmaw](checks/deepmaw_f3_bite.jpg), [Ferrox](checks/ferrox_f3_bite.jpg), [Gormaul](checks/gormaul_f3_bite.jpg) and [Skritch](checks/skritch_f3_bite.jpg). See the [changes to the three Titan mouths](checks/teeth_comparison.jpg) and the [Skritch incisor comparison](checks/skritch_f3_comparison.jpg). Four camera views show every growth stage of [Deepmaw](checks/deepmaw_teeth.jpg), [Ferrox](checks/ferrox_teeth.jpg), [Gormaul](checks/gormaul_teeth.jpg) and [Skritch](checks/skritch_teeth.jpg). Each form has four additional contact sheets. The mouth sheet includes a view looking out from the throat, which can fill with nearby surfaces as the mouth closes.

Each GLB contains one `rom_test` animation. With the adapter initialized and charge and damage cleared, play it with an AnimationMixer on the loaded scene. Avoid simultaneous bone writes. The clip tests geometry. The light progression in the review reel also needs shader charge input. The key labels and times are in the manifest. The paired limbs test together and the knee and elbow angles compensate for bind bend.

The 51.68-second review movie samples all 16 exported animations at 12.5 fps. Rows follow the four species in the order above and columns are forms 0–3. Shorter clips hold the final rest pose. The movie and sheets use a software renderer reading the GLBs, so lighting, perspective and filtering differ from the browser captures. The movie was sampled across its duration, with closer checks on fast bite, tongue, charge and limb transitions. The clip moves rapidly between extreme keys. Feet and knuckles can lift or move through the plane in these isolated tests. It contains no full gait, swim, knockdown, prey handling or foot-lock system.

- Khronos glTF Validator reported zero errors and warnings on all 16 files. Chromium loaded every GLB through three.js r170, stepped each clip in 60 ms increments, resolved the named bones, anchors and morph recipients, tested the seven limb controls on both sides and rendered all three LODs with the adapter. A physical phone and the live game were unavailable. The separate teeth increase draw calls. Decoded 2048² textures and multiple resident rigs can use substantial GPU memory.
- Checks covered required files, mesh suffixes, bone hierarchy, neutral transforms, required targets, normalized weights, rigid breakable assignments, size caps and bind stance. Body measurements exclude ornaments and measure to the configured tail insertion or rear pelvis. Animal ground poses brought the leading jaw or tooth to within 0.01 mm of the plane at LOD0.
- After welding positional seams for analysis, every organic head had two incident faces per edge at all three levels. This verifies edge closure. The opposing lip rolls showed no crossings at 0°, 1°, 2°, 4°, 8°, 15°, 30°, 45°, 60° and 75°. The soft corners share a continuous surface. Arbitrary combinations of facial targets and internal folds have not been exhaustively tested.
- All 12 organic forms passed the LOD0 and LOD1 checks at 1° intervals from 0° to 75°. These compare opposing rows, teeth against the resting tongue and internal teeth against the lip rims. The projecting canines and incisors also clear the lower row, lower lip and resting tongue. Roots enter the gums. Checks against the opposite jaw ran at 5° intervals. Neighboring teeth were checked in bind and tongue extension in 5% steps at full gape. Both detailed LODs on Ferrox passed the hatch and emitter sweep at five extension depths and 3° steps. The retracted hatch also cleared the chest in 5° steps.
- All 12 animals passed a separate root check at 1° intervals from closed to 75°. Each tooth meets the inside of the mouth, its buried end stays below the gum, and the tooth clears the outer face to the lip seam. A second test casts a ray from the center of each root and tip to check which side of the closed surface they occupy at rest, closure, full gape and selected facial poses. The detailed LODs also passed with individual funnel, wide mouth, snarl, lip, cheek puff, nostril flare and cheek charge controls at full gape where present. Deepmaw and Gormaul have teeth at LOD0 and LOD1. Skritch retains the upper incisor pair at LOD2.
- On all four Ferrox forms, each of the six grinder keys met its hatch plate and cleared neighboring keys. The eight inner studs met the moving ring. The tests covered both detailed LODs at 1° steps, plus individual plate motions and the five charge steps. LOD2 omits these small parts.

### Driving limbs

Use `creature.setJoint('L', 'hip', 110)` to put the left hip at full flexion. Replace `L` with `R` for the opposite side. The control clamps input to the ranges below. It writes one Euler axis, so you can layer a raise and a swing on the same upper arm. Clear other rotations before reproducing the single-axis tests. Positive swing and hip inputs move forward. Knees and elbows use the angle between links in side view. Zero straightens the link and accounts for the bend built into the stance, including the reverse knee on Ferrox. To restore bind directly, set the bone's rotation to zero.

| Control | Tested range in degrees |
| --- | --- |
| `shoulder` | 90 back to 90 forward |
| `raise` | 0 to 100 outward |
| `elbow` | 0 to 120 |
| `hip` | 40 back to 110 forward |
| `knee` | 0 to 140 |
| `wrist` and `ankle` | −60 to +60 |
| `tail_1` yaw, set directly on Deepmaw and Skritch | −90 to +90 |

The exported meshes passed the selected intersection tests on both sides, at every LOD, from one end of each range to the other. The sweeps include bind, the exact endpoints and samples at most 1° apart. The recorded local rotations, axis names and contacts appear in `rom_test.sampledClearance.results`. Those angles are relative to bind. For example, 110° of forward hip flexion is −110° about local X.

For a coordinated stride, `creature.setLimb('L', hipForward, armForward)` adds thigh spread, knee bend and arm clearance. Both inputs are degrees forward from bind. At high hip angles the forward arm motion takes priority. Zero inputs restore the affected links to bind. The organic clips show examples. A separate LOD0 test swept one input at a time in 5° steps with the other at zero and both sides moving. The arm cleared the same-side leg, and the lower limbs cleared the selected torso, head, neck and gill surfaces.

### What the measurements cover

- Each single-axis test rotates the moving bone and its descendants using the exported skin weights. The dominant bone at a triangle's first vertex determines its group. The tests compare the moving arm against the same-side leg and the lower arm or leg, including hands or feet, against the body and its attachments. A separate sweep compares the free upper arm and thigh against the torso. For animals this starts at 39% of the length of the full limb mesh by ring index. The machine test excludes the mating shoulder bearing or hip boss.
- The fold test compares the outer sections of folded limbs across the elbow and knee, including selected rigid attachments, through wrist and ankle motion. It omits the continuous skin in the hinge and concentric hardware. The tail test compares the second link onward against both legs through a full root sweep.
- We repeated the limb tests at LOD0 with all five charge mechanisms active, then separately with the stage 3 part swaps at rest. Samples were at most 4° apart. The compound ground reach on the animals and the fully charged head-back pose on all four were also checked for limb contacts at each LOD.
- At all three LODs on all four Deepmaw forms, we checked head turns, pitch, roll, bend and twist at intervals up to 2°. We checked ground reach, swim, charge and discharge in 5% steps, including the exported ground-to-swim transition and the return from firing. We tested the fin and gill attachments, selected head, lure and torso surfaces and free sections of the limbs. The browser also sampled the land-to-swim control in both directions, checking the head and left foot for drift.
- On Gormaul and Skritch the head cleared both forelimbs and the selected shoulder details during the isolated turns, pitch and roll at intervals up to 2°. The transitions out of ground reach, charge and firing were sampled in 5% steps. Ferrox passed the equivalent head, hatch and support checks at five jaw openings and all three LODs, including charge to fire and recovery.
- The independent turn test covered 12,096 poses. It checked the head against selected shoulder, forelimb and charge surfaces on animals, and against the chassis below Ferrox's neck. Deepmaw also had arm-to-leg and free-limb-to-trunk checks. We sampled −60° to 60° in 6° steps, at zero and full charge, with the resting and fully open jaw. Deepmaw added 45° and 60° gape at three swim settings. Each form ran at all three LODs intact and again at LOD0 with stage 3 damage. A separate browser check matched 480 target directions and verified the return to neutral.
- Attachment checks looked for disconnected components. Ferrox used 50 combinations of detail level, damage swaps and charge per model. The animals used nine states at each LOD, allowing details enclosed within the body. The tests permit deliberate contact at the roots of plates, teeth and other attached features.
- The additional 13,824 turn samples mix intermediate charge, gape, hurt and swim settings. Half of these tests push yaw to an endpoint. They cover all four damage states on LOD0 and intact LOD1 and LOD2. The pairs also include the Ferrox emitter against the hatch and Deepmaw's cheek plates against the lure and upper body.
- The six-second displays were sampled at 24 fps on all 16 forms and three LODs. Each frame was checked against the floor, the free limbs and selected pairs near the head. The LOD0 tests include the upper and lower tooth rows and tongue on animals, the emitter and hatch on Ferrox, the lure on Deepmaw and the ears, whiskers and tail on Skritch. These checks used intact models. The viewer and the studio film use the same control curves.
- Each display frame also passed a separate mouth test with its snarl, jaw correction and charge controls combined as animated. On animals it checks opposing lip rolls and each modeled tooth against the mouth interior and exterior. On Ferrox it checks the six grinder keys and eight studs on the two detailed LODs.
- The hips, shoulder caps and mechanical couplings have overlapping shells. The tests cannot rule out every contact between samples or during simultaneous rotations. Check new combinations at gameplay scale, especially extreme head and trunk motion with both limbs extended.

## Side maps in one file per form (round 34)
The six WebP maps of a form lie one after another, unchanged, in `<species>/<form>_maps.webp`; `js/kaijuAssets.js` takes them apart. `node tools/kaiju_maps.mjs unpack <folder>` writes them as single files again, `pack` makes the row. manifest.json still lists the single files. The plain loader in runtime.js (without getTexture) needs the unpacked ones.
