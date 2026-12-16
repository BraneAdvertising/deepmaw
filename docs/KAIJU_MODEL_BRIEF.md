# Brief: four rigged kaiju for a browser game

I need four original giant-monster characters designed, modelled, textured and rigged for an existing browser game, delivered as glTF binary files I can load with three.js. The designs are yours to reinvent from nothing. The rig, naming, scale and file layout are not: the game animates these characters from code, so everything below about bones, axes, anchors, texture roles and file names is a contract. Where you have to deviate, say so in the manifest instead of quietly changing it.

Four things matter more than everything else, in this order: the creatures must look real and frightening instead of cartoonish; the four must be four different kinds of animal; the mouth must deform properly; and being wounded and being fully charged must each transform how the creature looks. Read those sections before you design anything, because they constrain the body.

## The game, so you can judge what matters

DEEPMAW is a third-person kaiju game that runs in a browser on three.js r170, including on phones. You start as a 20 cm hatchling on a beach, eat things smaller than you, and grow through a city, then islands, the planet and space. Up to four monsters are on screen at once and they fight each other.

The camera sits behind and above the monster about 90% of the time. The back of the head, the dorsal line, the shoulders and the tail are what the player looks at for hours, so that is where the silhouette has to be strongest. Faces are seen in cut-scene close-ups and in a head-and-shoulders portrait in the HUD.

All animation is procedural. Code rotates named bones every frame from a handful of 0–1 values (walk phase, bite, roar, breath, crouch, hit, airborne, turn, knocked down, strike, tail swing, charge, hurt). There are no authored animation clips, and I will keep adding new movements this way. That is why bone names, bone axes and clean deformation over a wide range matter more than any single pose.

## Design direction: a real animal the size of a building

The current monsters are cartoon characters: oversized heads, big round eyes, short rounded limbs, smooth inflated bodies. They read as toys. I want the opposite. The bar for weight and menace is modern film creature work, such as the Godzilla of Godzilla Minus One. Take the principles from that kind of design, listed here, and nothing of its look.

- Mass sits low. Its designers have said they gave it a very massive lower body and thickened the legs to make it more ferocious. Hips, thighs and the tail base carry the bulk. Legs are pillars with real weight-bearing anatomy: broad feet, thick ankles, visible tendon and muscle.
- The head is small for the body and the eyes are small for the head. Small, deep-set eyes are the strongest scale cue there is. From behind, the player should see back and shoulders before skull.
- The creature acts with its head. The neck and jaw are the primary weapon and the primary way it expresses anything: it lowers its head to bite something at its feet, turns it to look, throws it back to roar. On an animal like this the arms are small and used sparingly. Do not give every creature big grabbing arms by default.
- Anatomy is borrowed from real animals and followed through: where muscles attach, how skin folds at a joint, how a ribcage shapes a chest, what the feet of a heavy animal look like. A palaeontological illustrator should find it plausible.
- Detail runs at more than one scale. Large forms first, then folds, scars, plates and wrinkles, then fine skin texture. Fine detail is what makes something read as enormous. A few big smooth shapes read as small.
- It is asymmetric and has a history. Old scars, a broken spine, a torn fin, uneven teeth.
- Colour is natural and mostly dark or desaturated. The glow colour is the only saturated thing on the body, and it is used sparingly at rest so it has somewhere to go when the creature charges.
- Nothing cute. No blush, no highlights painted on eyes, no rounded mascot shapes, at any growth stage.

The world around them is bright and stylised, with chunky buildings, cars and trees. Do not stylise the monsters to match it. They should look like something real has walked into a model city.

## Four different animals

Today all four are the same upright biped with different decorations. I need four body plans that move differently, fight differently and could never be confused in silhouette, from any angle, at any distance.

| | Stance | Leads with | Forelimbs | Tail | Mouth |
|---|---|---|---|---|---|
| DEEPMAW | biped with the spine carried near level, balanced over the hips by the tail | head, neck and jaw | small, held close, rarely used | long, deep and flattened for swimming; counterweight and weapon | very wide gape of a deep-sea predator |
| FERROX | upright machine on reverse-jointed piston legs | its arms, which are weapon mounts | large and functional | short stabiliser boom, or none | an intake and emitter hatch, not an animal mouth |
| GORMAUL | knuckle-walker, shoulders far higher than hips | fists and forearms | huge, longer than the legs, weight-bearing | none | short ape muzzle, heavy lips, great canines |
| SKRITCH | low, long-bodied quadruped that scurries and can rear up | incisors and speed | small dexterous hands, weight-bearing | whip longer than the body | narrow rodent muzzle, gnawing incisors, cheek pouches |

Carry the difference through everything: skin (wet hide, plate steel, cracked rock crust, mangy fur and bare skin), what is underneath when it is torn open, how it holds its head, how it charges up, what breaks off it.

## What has gone wrong before

The current monsters are generated from code, and these are the failures I need designed out:

- bobblehead proportions and mascot faces, as described above
- one shared anatomy for all four
- a head and lower jaw that are two separate rounded blobs on a single hinge, with flat discs for the roof and floor of the mouth, a squashed sphere for a tongue and rigid cones for teeth. That gives a gap or crease at the mouth corners, teeth passing through lips and each other, daylight visible through the head at some angles, and a roar, a bite and a breath attack that all look like the same hinge opening
- horns, plates and spikes cutting into the head or limbs when the neck turns or a limb rises
- damage shown as dark smudges on otherwise perfect skin
- a charged, about-to-fire state that is just the same model glowing brighter

## The mouth

The mouth is the most used part of each character. A bite happens about once a second in normal play. The same mouth also chews, swallows prey up to roughly half the monster's own height, roars with the head thrown back, holds a charged breath attack open for several seconds with light building in the throat, fires a beam, and carries a struggling person in its jaws. I expect to add snarls, tongue movement, panting and speech-like motion later.

Build it so those are all possible without remodelling:

1. Head and lower jaw are one continuous skinned mesh. The skin runs unbroken from the upper lip, around the mouth corner, to the lower lip, and the cheek stretches when the jaw opens.
2. The jaw bone pivots at the anatomical joint, behind and below the eye, not at the mouth corner. Weights blend through the cheek and jaw muscle so the corner opens as a soft curve.
3. Edge loops run concentrically around the mouth opening, at least three at the lip, with enough geometry at the corners to open to 75 degrees without collapsing or pinching.
4. The inside is a closed bag: lips, gums, inner cheeks, palate, floor, and a throat that ends in a closed dark back wall. From any camera angle, at any jaw angle, you must never see through the head or see the back of an outer face. Give lips real thickness so the inner and outer surfaces never z-fight.
5. Upper and lower lips meet by overlapping (an overbite or underbite is fine), never by sharing or welding vertices. Bind the mesh with the jaw about 12 degrees open and record the closed angle in the manifest.
6. Teeth are separate mesh objects, each weighted 100% to either `head` or `jaw`. Upper and lower rows are offset so they interlock when closed instead of meeting tip to tip. Roots sit inside the gums. No tooth may pass through a lip, a gum, the tongue or another tooth anywhere from fully closed to 75 degrees open. Tusks and long incisors sit outside the lip line with clearance along their whole arc.
7. The tongue is its own mesh on a chain of four bones, resting in the floor of the mouth clear of the teeth, long enough for the tip to pass the front teeth.
8. A swallow must be visible: three morph targets that move a bulge down the throat and neck in sequence.
9. The throat interior uses its own material so I can make it glow while a breath attack charges.
10. The head must be able to reach the ground in front of the feet and strike to either side. Give the neck the length and the bones to do it.

Morph targets on the head mesh, with these exact names (all at 0 in the rest state):

`jaw_open_fix` (corrective for volume and cheek shape at full open; I drive it from the jaw angle), `lip_upper_up`, `lip_lower_down`, `snarl_L`, `snarl_R`, `mouth_wide`, `mouth_funnel` (lips forward and narrowed), `cheek_puff`, `nostril_flare`, `brow_angry`, `brow_pain`, `blink_L`, `blink_R`, `squint`, `gulp_1`, `gulp_2`, `gulp_3`.

FERROX is a machine and is the exception to the soft-tissue rules, not to the clipping rules. Its mouth is hinged plates, shutters and pistons. Parts slide and rotate rigidly, every piston and cable has its own bone and stays attached at both ends through the full range, and the interior is still closed (grinder, barrel, vents and a reactor throat instead of a tongue). In place of lip shapes give it mechanical equivalents under the same names where one makes sense (for example `mouth_wide` spreads mandible plates) and list any you omit.

## Being hurt

These creatures fight to near death, and damage has to be designed, not smeared on. I show damage in three stages as health falls, and each stage should make the player wince.

1. Bloodied: gashes, torn hide, burns, blood or the creature's equivalent running from wounds.
2. Broken: deep wounds showing what is underneath, parts snapped or torn away, an eye swollen shut.
3. Ruined: large areas flayed or burnt to structure, exposed bone or frame, the creature visibly coming apart.

What is underneath should be specific to each animal and should differ between them: pale blubber, cartilage and luminous blood in DEEPMAW; rock crust broken away from glowing molten flesh in GORMAUL; mange, sores and bare ribs in SKRITCH; and for FERROX no flesh at all, but torn plating, bent frame, severed cables, leaking coolant and a cracked, flickering visor.

Deliver it this way so I can drive it from one number:

- A second texture set for the skin material, `skin_wounded` (base colour, normal, occlusion-roughness-metal, emissive), painting the same surface at stage 3, wounds and everything under them included.
- An `order` texture. Its red channel says how early each part of the surface becomes wounded: 1 where the first wounds open, falling to 0 in places that stay intact to the end. Paint it as wound shapes with ragged, noisy edges that grow outward from where blows land (face, shoulders, flanks, forelimbs, tail), not as a smooth gradient. I reveal the wounded set wherever red is above a threshold that falls with health.
- Breakable parts: four to eight per adult form (horns, spines, plates, fins, teeth, armour, an ear). Each is a separate rigid mesh named `brk_<name>` on one bone, with a second mesh `brk_<name>_broken` showing the stump or wreckage left behind. The manifest gives the stage at which each one breaks.
- Morph targets `wound_eye_L` and `wound_eye_R` (swollen shut), and `brow_pain` above.

Hurt posture is animation and is my job: limping, a hanging head, a dragging tail, a forelimb held off the ground, laboured breathing. Your part is that the mesh survives those poses, which the range-of-motion table covers.

## Being charged

Each creature has a breath or beam attack that takes a second or more to charge. Today the model just glows brighter. I want a physical transformation: the body should visibly prepare to fire, stage by stage, so the player and the opponent both read what is coming, and the fully charged creature should be the most frightening version of itself.

Design a charge mechanism for each character that comes from its own nature, with four to six stages that I can run in order from one 0–1 value. They must be four different mechanisms. Starting points, which you may replace with better ones:

- DEEPMAW, pressure and bioluminescence: rows of light organs ignite along the flanks from the tail forward, gill slits or a neck frill flare open, a throat sac swells and turns translucent with the light visible inside it, the jaw unhinges wider than a normal bite, the lure blazes.
- FERROX, machinery: armour vents open, heat sinks extend from the back, reactor shutters iris open in the chest, a barrel runs out through the mouth hatch, metal around the emitter heats from dull red to white.
- GORMAUL, geology: the rock crust over the shoulders and arms physically separates along its fissures, heat climbs from the fists up the arms into the chest, the chest swells, vents along the back erupt.
- SKRITCH, disease: sacs along the spine swell and glow, hackles and quills rise, cheek pouches fill, the body hunches and shakes.

Do not use a row of dorsal plates that lights up, rises or slams shut in sequence. That belongs to a famous film monster and none of these four should echo it.

Deliver it this way:

- The moving parts as morph targets named `chg_1`, `chg_2`, … in firing order, or as bones named `x_chg_*` where a part has to swing or slide rigidly. The manifest lists the sequence with the start and end fraction of each step.
- A `charge` emissive texture, separate from the resting glow, painted at full strength: everything that lights up only when charged.
- The green channel of the `order` texture as a flow map: 0 where the energy starts, rising to 1 where it leaves the mouth, so I can make light travel through the body.
- The model must hold together with every charge step at full, the jaw at 75 degrees and the head thrown back.

## Range of motion every character must survive

The first column is roughly what the code does today on the old biped. The second is what the mesh must handle cleanly, with margin for movements I have not written yet. "Cleanly" means no interpenetration between body parts or attachments, no collapsed volume, no visible shading break. Read "arm" as forelimb and "leg" as hindlimb whatever the stance. Where a character does not have the anatomy for a range (DEEPMAW's small arms, GORMAUL's missing tail), give what the anatomy allows and record it.

| Joint | Used today | Must be clean to |
|---|---|---|
| Jaw open | 0–66° | 0–75° |
| Head turn left/right | ±29° | ±60°, shared along the neck |
| Head and neck pitch | 32° up to 10° down | 70° up, and down far enough to touch the ground ahead |
| Head roll | ±8° | ±20° |
| Spine twist | ±15° | ±30° |
| Spine bend forward and back | 30° | 45° forward, 25° back |
| Shoulder swing forward/back | ±50° | ±90° |
| Forelimb raise out to the side | 77° | 100° |
| Elbow bend | 20–65° | 0–120° |
| Hip flex | 25° back to 95° forward | 40° back to 110° forward |
| Knee bend | 30–130° | 0–140° |
| Ankle and wrist | ±50° | ±60° |
| Each tail bone | ±25° sideways, ±10° up/down | ±35°, ±20° |
| Whole tail at the root | ±60° sideways | ±90° |

Monsters also lie on their side when knocked down, swim, crouch deep before a jump, rear up, and are seen from directly above and directly below.

Design rules that keep this achievable:

- Every horn, spike, plate, fin, armour panel and tooth is rigid and weighted to exactly one bone. Nothing rigid spans a joint.
- Keep long rigid shapes out of the volumes swept by the jaw, the turning head and neck, the swinging forelimbs, the flexing thighs and the tail. Shoulder and neck spikes that look good in a rest pose are the usual offenders.
- Rows of spines or plates are one per spine, neck or tail bone, so the row bends as a row.
- Belly and thigh must not intersect at full hip flex. Upper forelimb and chest must not intersect at rest.
- Soles and knuckles sit flat on the ground plane. Claws do not go below it.

## Rig contract

Coordinates: glTF 2.0, metres, Y up, character faces +Z. The character's left side is +X. Origin on the ground under the hips.

Scale: scale each form so that in its rest stance it fits inside a box 2.3 high (ground to the highest point of the body, ignoring spines, horns and ears) and 3.4 long (nose to the base of the tail), touching whichever limit it reaches first. The game multiplies by the monster's size.

Rest pose: the character's natural standing stance (DEEPMAW balanced on two legs, FERROX upright, GORMAUL on feet and knuckles, SKRITCH on all fours), limbs slightly bent and clear of the body, tail straight back along −Z, jaw about 12° open.

Bone axes: procedural code sets rotations directly, so a predictable frame matters. Preferred: every bone has identity rotation in the rest pose, so bone-local axes equal the character's axes and the bone's direction is carried by its translation only. If your tool cannot produce that, keep whatever it makes but do not hide it: the manifest must list each bone's rest rotation, and left and right limbs must be exact mirrors.

Bone names, exact and case-sensitive. All four characters use these names for the equivalent anatomy, whatever their stance, so that shared code can find them:

```
root
  hips
    spine_1 > spine_2
      chest
        neck_1 > neck_2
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

`claws_L/R` is one bone that curls all the digits together. A character without a tail omits the tail bones. Add any extra bones the design needs with the prefix `x_`, parented sensibly, and describe each in the manifest: an extra leg segment for a reverse-jointed or digitigrade limb, more neck or tail bones, ears, a lure, frills, sacs, pistons, cables, armour pivots.

Skinning: at most four influences per vertex, normalised. No scale on any bone in the rest pose.

Anchors, as empty nodes parented to the named bone:

| Node | Parent | Purpose |
|---|---|---|
| `anchor_mouth` | head | centre of the open gape, just in front of the teeth: origin of breath and beam, target for eaten things |
| `anchor_throat` | head | back of the mouth, where swallowed things vanish |
| `anchor_eye_L`, `anchor_eye_R` | head | eye glints and glow |
| `anchor_hand_L`, `anchor_hand_R` | hand | strike effects |
| `anchor_foot_L`, `anchor_foot_R` | foot | stomp dust, centre of the sole |
| `anchor_chest` | chest | hit flashes, weak point |
| `anchor_tail_tip` | last tail bone | tail-whip trail |
| `anchor_back` | chest | between the shoulder blades |
| `anchor_vent_1…n` | any | wherever steam, sparks, blood or fluid should come from when charged or wounded |

## Growth forms

Each character has four forms. They are the life stages of one real animal, or for FERROX the production marks of one machine. A player should recognise the same creature at every stage and see it become more dangerous each time.

| Form | In-game height | Character |
|---|---|---|
| 0 | 20 cm to 5 m | hatchling or young: the proportions real young animals have (somewhat larger head and eyes, shorter muzzle, thinner limbs, softer skin), wary and vulnerable. Appealing the way a wild baby animal is, never a mascot. The head is still no more than about a quarter of the body |
| 1 | 5 to 13 m | juvenile: lean and fast-looking, first real weapons, first scars |
| 2 | 13 to 30 m | adult: full anatomy, armour and weapons present |
| 3 | 30 m and up | titan: the heaviest, oldest, most scarred and most elaborate version, with the smallest head relative to the body |

All four forms of a character use the same skeleton and bone names with different proportions. Each form is its own mesh; they do not need matching topology, because the game swaps them inside a white flash. Every form needs the full mouth. The damage and charge deliverables are required in full for forms 2 and 3. Forms 0 and 1 need the wounded texture set and the `order` map, at least two charge steps, and at least two breakable parts.

## The four characters

These are original characters. Do not base any of them on an existing film, television, comic or game monster, and check your silhouettes against the famous ones before you commit. Keep the name, the role, the glow colour and the listed must-haves, because the story and interface depend on them. Everything else is open.

DEEPMAW, "Spawn of the Trench". The hero. An amphibious deep-sea predator mutated by an atomic test. Forms: Mawlet, Trenchling, Deepmaw, Abyssal Titan. Glow colour cyan `#38f0ff`. Must have: a bioluminescent lure on the head (bones `x_lure_1..3`), light organs that can pulse, a mouth built around a breath weapon, and a body that looks right both walking and swimming, since it wades and dives constantly. Look to abyssal fish, eels, frilled sharks, marine iguanas, crocodiles and monitor lizards. The obvious trap is an upright reptile with a row of back plates, which is the most famous kaiju there is. The level spine, the swimming tail, the gape, the lure and the deep-sea skin are what keep it from that.

FERROX, "Engine of Ruin". A military war machine built to kill the hero, and the main boss. Forms: Boltkin, Proto Mk-I, Ferrox, Siege Titan. Glow colour red `#ff3a4a`. It should look engineered, not like an animal made of metal: built by people in a hurry, with access panels, welds, hydraulics, hazard markings and heat staining. Must have: a sensor visor or light bar in place of eyes, with its own material so it can pulse when the machine speaks; a reactor in the chest behind armour. Forms 2 and 3 carry outer armour as separate rigid meshes named `armor_*`, each on one bone, so the game can knock pieces off in two stages and reveal finished machinery underneath. Form 0 is a small prototype or scout unit, visibly the ancestor of the rest.

GORMAUL, "Fist of the Ashen Peaks". A great ape caught in the hero's atomic blast and fused with volcanic rock. Forms: Gormlet, Knucklebrat, Gormaul, Ember Colossus. Glow colour amber `#ffb13a`. Must have: enormous forelimbs and fists (its attacks are swings and slams, so shoulder, elbow and wrist deformation matter as much as the mouth), a crust of cooled rock over molten flesh with fissures that open, large canines, and the most expressive face of the four. Real great-ape anatomy underneath: the shoulder girdle, the sagittal crest, the knuckle stance.

SKRITCH, "Scourge of the Undercity". A sewer rat mutated by the same blast: fast, low, sly and diseased. Forms: Squeaklet, Gutter Runt, Skritch, Plague Titan. Glow colour acid green `#b6ff3a`. Must have: large mobile ears (`x_ear_L`, `x_ear_R`), incisors that sit outside the lower lip with full clearance, whiskers as separate thin meshes on `head`, a long bare segmented tail (all ten tail bones, and more as `x_tail_*`), patchy fur giving way to bare, sore skin, and glowing sacs or sores. It should be the one that makes people's skin crawl.

## Meshes, materials and budgets

Phones run this game, and four monsters can be on screen.

| | Forms 0–1 | Forms 2–3 |
|---|---|---|
| LOD0 triangles | up to 20,000 | up to 45,000 |
| LOD1 | about 35% of LOD0 | about 35% of LOD0 |
| LOD2 | up to 2,500 | up to 2,500 |
| Texture size | 1024 | 2048 |
| File size | 6 MB or less | 10 MB or less |

All LODs share the one skeleton. LOD1 keeps the mouth, wound and charge morph targets; LOD2 needs only the jaw bone working and a closed mouth interior.

Materials are standard glTF metallic-roughness with these names: `skin`, `hard` (horn, claw, tooth, plate), `mouth` (gums, palate, tongue), `throat_glow`, `eye`, `glow` (everything luminous at rest), and for FERROX also `armor` and `visor`. Bake normal and ambient-occlusion maps from a high-resolution sculpt; that baked detail is the main quality gain I am after.

glTF has no slot for the extra maps, so deliver them as image files beside each GLB, sharing the skin material's UVs: `<character>_f<n>_wounded_basecolor`, `_wounded_normal`, `_wounded_orm`, `_wounded_emissive`, `_charge_emissive`, and `_order` (red = wound order, green = charge flow, blue unused). The file-size budget covers the GLB and these together.

One UV set, no overlapping islands. Textures as PNG, JPEG or WebP. No Draco, no meshopt, no KTX2, no extensions beyond `EXT_texture_webp`: I have no decoders for them.

## What to deliver

```
kaiju/
  deepmaw/  deepmaw_f0.glb … deepmaw_f3.glb, plus the extra maps for each form
  ferrox/   ...
  gormaul/  ...
  skritch/  ...
  manifest.json
  checks/   <character>_f<n>_mouth.png, _rom.png, _wound.png, _charge.png, lineup.png
  NOTES.md
```

Inside each GLB the meshes are named with the suffixes `_LOD0`, `_LOD1`, `_LOD2`.

Each GLB also contains one animation clip named `rom_test` that moves every joint in the table above to both ends of its required range, one joint at a time, then opens the jaw to 75° with each mouth morph target at full in turn, then runs the charge steps in order. I will not ship this clip. It is how both of us check for clipping.

`manifest.json` lists, per character and form: stance; triangle counts per LOD; the full bone list with rest translation and rest rotation; the jaw-closed and jaw-max angles; every morph target present; every anchor with its rest position; every `x_` bone with a one-line purpose; the charge sequence; every `brk_*` and `armor_*` mesh with its bone and the stage at which it breaks or detaches; and the range actually verified clean for each joint if it is less than the table asks.

The `checks` images are contact sheets:

- mouth: jaw at 0, 15, 30, 45, 60 and 75 degrees, each from the front, the side, three-quarter, and from inside the mouth looking out
- rom: each joint at its extremes, plus one view from directly behind and above at the game camera angle
- wound: the three damage stages side by side, with breakables broken
- charge: each charge step, and fully charged with the jaw open
- lineup: all four characters' form 3 as flat black silhouettes from the side, from behind and from above, at equal scale, to show that no two could be mistaken for each other

`NOTES.md` states every place you departed from this brief and why, and anything you could not verify.

If you cannot produce binary files directly, deliver Blender 4.x Python scripts instead, one per character, that build, texture, rig and export exactly these files when run headless with `blender -b -P build_<character>.py`, with no downloads and no manual steps. The contract above applies to what the scripts export.

If you have to choose where to spend effort, the order is: a design that is real, heavy and frightening and unlike the other three; mouth deformation and interior; damage and charge; clean deformation over the full range; silhouette from behind; then surface detail. If you are working in stages, deliver DEEPMAW form 3 first, complete with its damage and charge states, so I can prove the pipeline on one creature before you build the other fifteen.

## Before you send it

Play the `rom_test` clip on every file and look, do not assume. Confirm that nothing rigid passes through anything, that the mouth interior is closed from every angle at every jaw angle, that the lips do not interpenetrate when closed, that every name matches this document exactly including case, that each form fits the scale box with its feet on the ground plane, and that every file is under its budget. Then look at the silhouette lineup and at each face and ask whether it would frighten an adult. Report honestly what failed; a known problem I can plan around is worth more than a surprise.
