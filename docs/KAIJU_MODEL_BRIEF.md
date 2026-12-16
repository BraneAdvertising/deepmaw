# Brief: four rigged kaiju for a browser game

I need four original giant-monster characters modelled, textured and rigged for an existing browser game, delivered as glTF binary files I can load with three.js. The designs are yours to reinvent. The rig, naming, scale and file layout are not: the game animates these characters from code, so everything below about bones, axes, anchors and file names is a contract. Where you have to deviate, say so in the manifest instead of quietly changing it.

The single most important thing is the mouth. Read the mouth section before you design anything, because it constrains the head shape.

## The game, so you can judge what matters

DEEPMAW is a third-person kaiju game that runs in a browser on three.js r170, including on phones. You start as a 20 cm hatchling on a beach, eat things smaller than you, and grow through a city, then islands, the planet and space. Up to four monsters are on screen at once.

The camera sits behind and above the monster about 90% of the time. The back of the head, the dorsal line, the shoulders and the tail are what the player looks at for hours, so that is where the silhouette has to be strongest. Faces are seen in cut-scene close-ups and in a head-and-shoulders portrait in the HUD.

The world is bright, saturated and slightly toy-like: chunky stylised buildings, cars and trees. The monsters should read as the most detailed, most real things in it, like a high-end collectible figure standing in a model city. Believable anatomy, bold readable shapes, crisp surface detail. Not photoreal, not low-poly.

All animation is procedural. Code rotates named bones every frame from a handful of 0–1 values (walk phase, bite, roar, breath, crouch, hit, airborne, turn, knocked down, arm swipe, tail swing). There are no authored animation clips, and I will keep adding new movements this way. That is why bone names, bone axes and clean deformation over a wide range matter more than any single pose.

## What has gone wrong before

The current monsters are generated from code. The head and the lower jaw are two separate rounded blobs on a single hinge. The roof and floor of the mouth are flat discs, the tongue is a squashed sphere, and the teeth are rigid cones stuck on each half. The results are what I need you to design out:

- a visible gap or a crease at the mouth corners, because no skin connects jaw to head
- teeth passing through the opposite lip and through each other as the jaw closes
- seeing daylight through the head at some angles when the mouth is open
- no lips, cheeks or throat, so a roar, a bite and a breath attack all look like the same hinge opening
- horns, plates and shoulder spikes cutting into the head or arms when the neck turns or the arms rise

## The mouth

The mouth is the most used part of each character. A bite happens about once a second in normal play. The same mouth also chews, swallows prey up to roughly half the monster's own height, roars with the head thrown back, holds a charged breath attack open for several seconds with light building in the throat, fires a beam, and carries a struggling person in its jaws. I expect to add snarls, tongue movement, panting and speech-like motion later.

Build it so those are all possible without remodelling:

1. Head and lower jaw are one continuous skinned mesh. The skin runs unbroken from the upper lip, around the mouth corner, to the lower lip, and the cheek stretches when the jaw opens.
2. The jaw bone pivots at the anatomical joint, behind and below the eye, not at the mouth corner. Weights blend through the cheek and jaw muscle so the corner opens as a soft curve.
3. Edge loops run concentrically around the mouth opening, at least three at the lip, with enough geometry at the corners to open to 75 degrees without collapsing or pinching.
4. The inside is a closed bag: lips, gums, inner cheeks, palate, floor, and a throat that ends in a closed dark back wall. From any camera angle, at any jaw angle, you must never see through the head or see the back of an outer face. Give lips real thickness so the inner and outer surfaces never z-fight.
5. Upper and lower lips meet by overlapping (an overbite or underbite is fine), never by sharing or welding vertices. Bind the mesh with the jaw about 12 degrees open and record the closed angle in the manifest.
6. Teeth are separate mesh objects, each weighted 100% to either `head` or `jaw`. Upper and lower rows are offset so they interlock when closed instead of meeting tip to tip. Roots sit inside the gums. No tooth may pass through a lip, a gum, the tongue or another tooth anywhere from fully closed to 75 degrees open. Tusks and sabre teeth sit outside the lip line with clearance along their whole arc.
7. The tongue is its own mesh on a chain of four bones, resting in the floor of the mouth clear of the teeth, long enough for the tip to pass the front teeth.
8. A swallow must be visible: three morph targets that move a bulge down the throat and neck in sequence.
9. The throat interior uses its own material so I can make it glow while a breath attack charges.

Morph targets on the head mesh, with these exact names (all at 0 in the rest state):

`jaw_open_fix` (corrective for volume and cheek shape at full open; I drive it from the jaw angle), `lip_upper_up`, `lip_lower_down`, `snarl_L`, `snarl_R`, `mouth_wide`, `mouth_funnel` (lips forward and narrowed, for charging a breath), `cheek_puff`, `nostril_flare`, `brow_angry`, `brow_sad`, `blink_L`, `blink_R`, `squint`, `gulp_1`, `gulp_2`, `gulp_3`.

FERROX is a machine and is the exception to the soft-tissue rules, not to the clipping rules. Its jaw is hinged plates and pistons. Parts slide and rotate rigidly, every piston and cable has its own bone and stays attached at both ends through the full range, and the interior is still closed (a barrel, vents and a reactor throat instead of a tongue). In place of lip shapes give it mechanical equivalents under the same names where one makes sense (for example `mouth_wide` spreads mandible plates) and list any you omit.

## Range of motion every character must survive

The first column is roughly what the code does today. The second is what the mesh must handle cleanly, with margin for movements I have not written yet. "Cleanly" means no interpenetration between body parts or attachments, no collapsed volume, no visible shading break.

| Joint | Used today | Must be clean to |
|---|---|---|
| Jaw open | 0–66° | 0–75° |
| Head turn left/right | ±29° | ±45° |
| Head pitch | 32° up to 10° down | 60° up to 40° down |
| Head roll | ±8° | ±15° |
| Neck pitch | ±25° | ±40° |
| Spine twist | ±15° | ±30° |
| Spine and chest bend forward | 30° | 45° |
| Shoulder swing forward/back | ±50° | ±90° |
| Arm raise out to the side | 77° | 100° |
| Elbow bend | 20–65° | 0–120° |
| Hip flex | 25° back to 95° forward | 40° back to 110° forward |
| Knee bend | 30–130° | 0–140° |
| Ankle | ±50° | ±60° |
| Each tail bone | ±25° sideways, ±10° up/down | ±35°, ±20° |
| Whole tail at the root | ±60° sideways | ±90° |

Monsters also lie on their side when knocked down, swim horizontally, crouch deep before a jump, and are seen from directly above and directly below.

Design rules that keep this achievable:

- Every horn, spike, plate, fin, armour panel and tooth is rigid and weighted to exactly one bone. Nothing rigid spans a joint.
- Keep long rigid shapes out of the volumes swept by the jaw, the turning head, the raised arms, the flexing thighs and the swinging tail. Shoulder and neck spikes that look good in a rest pose are the usual offenders.
- Dorsal spines and plates are one per spine or tail bone, so the row bends as a row.
- Belly and thigh must not intersect at full hip flex. Upper arm and chest must not intersect at rest.
- Soles are flat on the ground plane. Claws do not go below it.

## Rig contract

Coordinates: glTF 2.0, metres, Y up, character faces +Z. The character's left side is +X. Origin on the ground midway between the feet.

Scale: in the rest pose, the top of the skull (ignoring horns and spines) is at Y = 2.3 for every form of every character. The game multiplies by the monster's size.

Rest pose: standing, arms about 35° away from the body, legs slightly bent in a natural stance, tail straight back along −Z, jaw about 12° open.

Bone axes: procedural code sets rotations directly, so a predictable frame matters. Preferred: every bone has identity rotation in the rest pose, so bone-local axes equal the character's axes and the bone's direction is carried by its translation only. If your tool cannot produce that, keep whatever it makes but do not hide it: the manifest must list each bone's rest rotation, and left and right limbs must be exact mirrors.

Bone names, exact and case-sensitive:

```
root
  hips
    spine
      chest
        neck
          head
            jaw
              tongue_1 > tongue_2 > tongue_3 > tongue_4
            eye_L, eye_R
        upperarm_L > forearm_L > hand_L > claws_L
        upperarm_R > forearm_R > hand_R > claws_R
    thigh_L > shin_L > foot_L > toe_L
    thigh_R > shin_R > foot_R > toe_R
    tail_1 > tail_2 > ... > tail_10
```

`claws_L/R` is one bone that curls all the fingers together. Add any extra bones the design needs (ears, a lure, frills, pistons, cables, armour pivots) with the prefix `x_`, parented sensibly, and describe each in the manifest. I will give them secondary motion.

Skinning: at most four influences per vertex, normalised. No scale on any bone in the rest pose.

Anchors, as empty nodes parented to the named bone:

| Node | Parent | Purpose |
|---|---|---|
| `anchor_mouth` | head | centre of the open gape, just in front of the teeth: origin of breath and beam, target for eaten things |
| `anchor_throat` | head | back of the mouth, where swallowed things vanish |
| `anchor_eye_L`, `anchor_eye_R` | head | eye glints and glow |
| `anchor_hand_L`, `anchor_hand_R` | hand | claw-swipe effects |
| `anchor_foot_L`, `anchor_foot_R` | foot | stomp dust, centre of the sole |
| `anchor_chest` | chest | hit flashes, weak point |
| `anchor_tail_tip` | tail_10 | tail-whip trail |
| `anchor_back` | chest | dorsal glow, between the shoulder blades |

For gameplay the mouth should sit near Y = 1.6, Z = 1.0 in the rest pose of an upright character. It can move for a design reason; the anchor tells me where.

## Growth forms

Each character has four forms. The arc is the heart of the game: form 0 is small, cute and harmless-looking, form 3 is frightening. A player should recognise the same creature at every stage.

| Form | In-game height | Character |
|---|---|---|
| 0 | 20 cm to 5 m | baby: head near 45% of total height, big eyes, stubby limbs, soft shapes, a hint of what it becomes |
| 1 | 5 to 13 m | juvenile: lankier, first real teeth and claws, eyes narrowing |
| 2 | 13 to 30 m | adult: full anatomy, armour and weapons present |
| 3 | 30 m and up | titan: head near 16% of height, heaviest and most elaborate, glowing features at full strength |

All four forms use the same skeleton and bone names with different proportions. Each form is its own mesh; they do not need matching topology, because the game swaps them inside a white flash. Every form needs the full mouth, including form 0.

## The four characters

These are original characters. Do not base any of them on an existing film, television, comic or game monster, and check your silhouettes against the famous ones before you commit. You may change anatomy, proportions, surface and colour balance freely. Keep the name, the role, the glow colour and the listed must-haves, because the story and interface depend on them.

DEEPMAW, "Spawn of the Trench". The hero. An amphibious deep-sea predator mutated by an atomic test. Forms: Mawlet, Trenchling, Deepmaw, Abyssal Titan. Glow colour cyan `#38f0ff`. Must have: a bioluminescent lure on the head (bones `x_lure_1..3`), glowing lines or organs that can pulse, a dorsal row that reads from behind, a mouth built around a breath weapon, a body that looks right both walking upright and swimming. It wades and dives constantly, so wet-looking skin suits it.

FERROX, "Engine of Ruin". A military war machine built to kill the hero, and the main boss. Forms: Boltkin, Proto Mk-I, Ferrox, Siege Titan. Glow colour red `#ff3a4a`. Must have: a sensor visor or light bar in place of expressive eyes, with its own material so it can pulse when the machine speaks; a mechanical jaw; an exposed reactor in the chest behind armour. Forms 2 and 3 carry outer armour as separate rigid meshes named `armor_*`, each on one bone, so the game can knock pieces off in two stages and reveal finished surfaces underneath. Form 0 should be a small endearing robot, not a shrunken tank.

GORMAUL, "Fist of the Ashen Peaks". A volcanic great ape created by the hero's atomic blast. Forms: Gormlet, Knucklebrat, Gormaul, Ember Colossus. Glow colour amber `#ffb13a`. Must have: very long, heavy arms and huge fists (it knuckle-walks, and its attacks are arm swings and slams, so shoulder, elbow and wrist deformation matter almost as much as the mouth), cooling-lava skin or rock plating with glowing fissures, large canines.

SKRITCH, "Scourge of the Undercity". A plague rat created by the same blast: fast, hunched, sly. Forms: Squeaklet, Gutter Runt, Skritch, Plague Titan. Glow colour acid green `#b6ff3a`. Must have: large mobile ears (`x_ear_L`, `x_ear_R`), prominent incisors that sit outside the lower lip with full clearance, whiskers as separate thin meshes on `head`, a long bare segmented tail (use all ten tail bones, and more as `x_tail_*` if you want), and a hunched posture that still fits the shared skeleton.

## Meshes, materials and budgets

Phones run this game, and four monsters can be on screen.

| | Forms 0–1 | Forms 2–3 |
|---|---|---|
| LOD0 triangles | up to 15,000 | up to 30,000 |
| LOD1 | about 35% of LOD0 | about 35% of LOD0 |
| LOD2 | up to 2,500 | up to 2,500 |
| Texture size | 1024 | 2048 |
| File size | 5 MB or less | 5 MB or less |

All LODs share the one skeleton. LOD1 keeps the mouth morph targets; LOD2 needs only the jaw bone working and a closed mouth interior.

Materials are standard glTF metallic-roughness with these names: `skin`, `hard` (horn, claw, tooth, plate), `mouth` (gums, palate, tongue), `throat_glow`, `eye`, `glow` (everything luminous on the body), and for FERROX also `armor` and `visor`. Bake normal and ambient-occlusion maps from a high-resolution sculpt; that baked detail is the main quality gain I am after. Put luminous lines and organs in the emissive map of the `glow` material, painted in the character's glow colour at full strength, because the game scales and pulses that value.

One UV set, no overlapping islands. Textures embedded as PNG, JPEG or WebP. No Draco, no meshopt, no KTX2, no extensions beyond `EXT_texture_webp`: I have no decoders for them.

## What to deliver

```
kaiju/
  deepmaw/  deepmaw_f0.glb  deepmaw_f1.glb  deepmaw_f2.glb  deepmaw_f3.glb
  ferrox/   ...
  gormaul/  ...
  skritch/  ...
  manifest.json
  checks/   <character>_f<n>_mouth.png, <character>_f<n>_rom.png
  NOTES.md
```

Inside each GLB the meshes are named with the suffixes `_LOD0`, `_LOD1`, `_LOD2`.

Each GLB also contains one animation clip named `rom_test` that moves every joint in the table above to both ends of its required range, one joint at a time, then opens the jaw to 75° with each mouth morph target at full in turn. I will not ship this clip. It is how both of us check for clipping.

`manifest.json` lists, per character and form: triangle counts per LOD; the full bone list with rest translation and rest rotation; the jaw-closed and jaw-max angles; every morph target present; every anchor with its rest position; every `x_` bone with a one-line purpose; every `armor_*` mesh with its bone and the stage in which it should detach; and the range actually verified clean for each joint if it is less than the table asks.

The `checks` images are contact sheets rendered from the `rom_test` clip. For the mouth: jaw at 0, 15, 30, 45, 60 and 75 degrees, each from the front, the side, three-quarter, and from inside the mouth looking out. For the body: each joint at its extremes, plus one view from directly behind and above at the game camera angle.

`NOTES.md` states every place you departed from this brief and why, and anything you could not verify.

If you cannot produce binary files directly, deliver Blender 4.x Python scripts instead, one per character, that build, texture, rig and export exactly these files when run headless with `blender -b -P build_<character>.py`, with no downloads and no manual steps. The contract above applies to what the scripts export.

If you have to choose where to spend effort, the order is: mouth deformation and interior, clean deformation over the full range, silhouette from behind, then surface detail. Deliver DEEPMAW form 3 and form 0 first if you are working in stages, since they exercise both ends of everything.

## Before you send it

Play the `rom_test` clip on every file and look, do not assume. Confirm that nothing rigid passes through anything, that the mouth interior is closed from every angle at every jaw angle, that the lips do not interpenetrate when closed, that every name matches this document exactly including case, that the top of the skull is at 2.3 and the feet are on the ground plane, and that every file is under its budget. Report honestly what failed; a known problem I can plan around is worth more than a surprise.
