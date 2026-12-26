# Sound of the Godot version: where it comes from, and what is still open

State of 2026-12-24. Every clip with title, author, link and licence: `godot/LICENSES.md`. How it is built: `docs/SOUND.md`.

| Pack in godot/assets/sound | What is in it | Made by | Origin |
|---|---|---|---|
| life | eating of each species, finishers, jaws that struggle, lamps, rubble; church, harbour, farm, gardens, dogs, pigeons; hospital, cordon and base of chapters 4 to 6 | tools/port/sound/free.py life | CC0 clips and synthesis |
| deep | old bull, squid, nightgape, slaps and spouts; boats, the machine of chapters 7 and 8; doors of houses | tools/port/sound/free.py deep | CC0 clips and synthesis |
| ends | wading ashore, water that runs off, the first foot on sand; the low note under winner and loser; star, hole and the end of the cosmos | tools/port/sound/free.py ends | CC0 clips already listed below, and synthesis |
| more | helicopter and tank between teeth, the squid's hold, the last blow of a fight, beach guests, sails, headlines, islands that go under | tools/port/sound/free.py more | CC0 clips and synthesis |
| street | things of the street that break and land, bushes, crushed and burning cars, prey cut off at the lips and its way down the throat, getting up, water that runs off, storeys and slabs, breath and weight of one that stands, FERROX's stamping, the tail of a blow; loops: fire, hydrant | tools/port/sound/street.py | CC0 clips already listed below, and synthesis |
| stuffs | any thing by its stuff and size: glass, wood, metal, stone, soft, water, paper, plastic, each small, middle, big; breaks, falls, is struck, puts itself together, rolls | tools/port/sound/stuff.py stuffs | CC0 clips already listed below, and synthesis |
| calls | voices of animals made from words, 31 families | tools/port/sound/stuff.py calls | CC0 clips, and public domain recordings of the National Park Service and NOAA |
| deeds | single notes, syllables, ticks, wing beats, drums from which deeds are put together | tools/port/sound/deeds.py | synthesis, and CC0 clips already listed below |
| around | a house that falls in layers near and far, pavement and windows under a giant, what a blow meets, two beaches, inside of a belly, blows under water | tools/port/sound/around.py | CC0 recordings listed below, and synthesis |
| space | thin air, breath, a radio without a voice, bodies that are swallowed | tools/port/sound/free.py space | CC0 clips already listed below, and synthesis |
| pieces | only with the option "New music": 27 pieces of music with their rests | tools/port/sound/music.py pieces | written and synthesised here |
| voices, steps, town, flesh, loops | monsters, feet, people, brick, eating, falling houses, crash, car alarm, sirens, ray, charge, swimming, atomic blast | tools/port/sound/free.py | CC0 clips from FSD50K and synthesis |
| cues, extra | blows, splashes, glass, guns, whooshes, horns, trees, projector | tools/port/sound/bake.js | synthesis of js/audio.js, rendered without any recording; guns, jet, glass and steel from CC0 clips |
| beds | rubble, surf, traffic, city, wind, rain, gulls, helicopter, engine | tools/port/sound/bake.js | CC0 clips and synthesis |
| music | only with the option "New music": five tracks with the layers hunted, fight, giant, and a call of victory | tools/port/sound/music.py | written and synthesised here |
| **music_old** | **the music of the game**: the five tracks of the web version with the layers hunted, fight, giant | bake.js music, at commit e86e9b1e | supplied by the owner, who says it may be used commercially; source and licence text to be added by the owner before a sale |
| **owner** | **the first choice for every effect it holds**: voices, steps, eating, falling houses, screams, sirens, ray, atomic blast, signals, SPOTTED and LOST YOU, heart, panting, titles | tools/port/sound/owner.py | supplied by the owner, who says it may be used commercially; source and licence text to be added by the owner before a sale |

The packs owner and music_old are made from the folder snd/; all others are not. Which pack is read when: `godot/core/Sound/Packs.cs`.

## Still open, for the owner

1. **music_old.pak and owner.pak.** The owner chose these recordings by hand and wants them in the game. They are supplied by the owner, who says it may be used commercially; source and licence text to be added by the owner before a sale. If one had to go: delete its pack; the game then plays the CC0 set (effects), or the option "New music" has to be made the rule (`UiSettings.NewMusic`).
2. **The spoken lines** in `godot/assets/story/vo/` (and the web version's `snd/vo/`): speakers or service, and its terms for sale, are not known. Not touched by the sound lane: free replacement would mean new speakers.
3. **CC0 is what each uploader said.** Checked twice: in the copy of the data set the clips were fetched from, and in the list its authors publish themselves (Zenodo, record 4060432). **The source pages were not opened:** freesound.org answered 403, and its robots.txt shuts out automatic visitors of this kind by name. Whoever wants to be sure opens the pages in the table below by hand; the licence stands on the right of each page. An uploader can be wrong about what was his to give away: clips that name foreign sources were left out, more cannot be seen from here.
   The collection as a whole (its selection and labels) is under CC BY 4.0. The clips are not touched by that, but a line of thanks costs nothing and removes the question; it stands in `godot/LICENSES.md`, which is packed with the game: "Some sounds were found through FSD50K (E. Fonseca, X. Favory, J. Pons, F. Font, X. Serra), CC BY 4.0, https://zenodo.org/records/4060432".
4. **The web version** still plays everything in `snd/`, with the same open questions (table in docs/SOUND.md).
5. **The title** plays the web version's `mus_menu`, with "New music" the track written here.

## Sounds of the web version and their moments in the engine

Every recording of the owner in `snd/` sounds in the Godot version, except `ape_roar_l2` (the same file as `ape_roar_l1`); what has to be known of each before a sale: `docs/SOUND_RIGHTS.md`. The sounds of the web version's synthesiser that had no moment have one now (`game/Audio/SoundWeb.cs`, `Clicks.cs`):

| Sound | In the engine |
|---|---|
| ooh | people begin to flee together: this or `gasp` |
| skid | a police car loses more than half of its speed |
| megaphone | a patrol car that stands and sees the monster, every 9 to 16 s |
| fire | 11 s where a vehicle was wrecked |
| zap | a street lamp is crushed |
| servo, clunk | FERROX: every 2.5 to 6.5 s, when it gets up; when it clashes |
| helipass | a helicopter was coming nearer and goes away again, close by |
| ui | every button of every menu |
| pickup, combo, beat, woosh | bites in a row, multipliers 2, 4 and 7, each quarter more in size, a new form |
| showdown, chapter | fighting opens; a dare or a bounty is won |

Still without a moment: `pinch` (a small animal pinches: there is no such attack here), `cine_whoosh` when a sea hunter begins to circle, `grow` in chapter 8, ship horns tied to fleeing.

## Every clip and its source page

Written by `tools/snd_src/proof.py`.

<!-- clips -->
| Our file(s) in tools/snd_src/free | Title | Author | Source page | Licence in the authors' own list |
|---|---|---|---|---|
| harbour_dock | boat_on_the_dock.wav | suonidigenova | https://freesound.org/s/55041/ | CC0 1.0 |
| call_parrot_1, call_parrot_2 | Birds Kea.mp3 | Bidone | https://freesound.org/s/66524/ | CC0 1.0 |
| call_raven_1 | Raven.mp3 | Bidone | https://freesound.org/s/66763/ | CC0 1.0 |
| gun_howitzer | howitzer_gun_shots_2.flac | qubodup | https://freesound.org/s/67517/ | CC0 1.0 |
| gun_tank_dry | m1a1_abrams_canon_shot_3.flac | qubodup | https://freesound.org/s/67522/ | CC0 1.0 |
| beast_lion_fight_1, beast_lion_fight_3, beast_lion_fight_4, beast_lion_low | Lions two.mp3 | Bidone | https://freesound.org/s/69571/ | CC0 1.0 |
| hull_knock | _boat_ prow_contact_small.wav | vnss | https://freesound.org/s/100400/ | CC0 1.0 |
| man_howl | Scream3_Hissy.aif | RutgerMuller | https://freesound.org/s/104030/ | CC0 1.0 |
| scream_m_5 | Scream_aaa-1.aif | RutgerMuller | https://freesound.org/s/104033/ | CC0 1.0 |
| step_leaves | forestwalk.wav | j1987 | https://freesound.org/s/106115/ | CC0 1.0 |
| wood_crack_2 | wood breaking.aiff | SoundCollectah | https://freesound.org/s/109359/ | CC0 1.0 |
| call_cat_1 | cat meow II | tuberatanka | https://freesound.org/s/110010/ | CC0 1.0 |
| call_mouse_1, call_mouse_2 | ratSqueak.wav | Zabuhailo | https://freesound.org/s/143125/ | CC0 1.0 |
| call_cat_2, call_cat_3 | 049-Oscar-Miauw.aiff | thanvannispen | https://freesound.org/s/145046/ | CC0 1.0 |
| cat_howl | catHowlingAndGrowls.wav | Zabuhailo | https://freesound.org/s/146966/ | CC0 1.0 |
| cat_growl | catGrowlsAndHowling.wav | Zabuhailo | https://freesound.org/s/146967/ | CC0 1.0 |
| cat_attack | catAttack.wav | Zabuhailo | https://freesound.org/s/146972/ | CC0 1.0 |
| siren_us_wail | MISC_Police_Siren_Wailer_Static_001.wav | conleec | https://freesound.org/s/159753/ | CC0 1.0 |
| rubble_digger | Construction site with a tractor | antique98 | https://freesound.org/s/160679/ | CC0 1.0 |
| blast_line_charge | Explosion of mine-clearing line charge (MCLC) | qubodup | https://freesound.org/s/162261/ | CC0 1.0 |
| wood_crack_1 | Crack of branch 3.wav | Adam_N | https://freesound.org/s/164472/ | CC0 1.0 |
| step_concrete | concrete footstep 1 | Yoyodaman234 | https://freesound.org/s/166509/ | CC0 1.0 |
| step_wet_stone | Running | WarcakeStudios | https://freesound.org/s/173596/ | CC0 1.0 |
| harbour_rigging | shipyard1 | timsc | https://freesound.org/s/179900/ | CC0 1.0 |
| tank_shots_far | Distant Tank Shots.flac | qubodup | https://freesound.org/s/184275/ | CC0 1.0 |
| heli_loop | OH-58 Helicopter Loop.flac | qubodup | https://freesound.org/s/184412/ | CC0 1.0 |
| dragon_tube_1, dragon_tube_2, dragon_tube_3, dragon_tube_soft | dragonroar.wav | juryduty | https://freesound.org/s/185069/ | CC0 1.0 |
| step_puddle | Wet Footsteps 1 Rear.wav | Starvolt | https://freesound.org/s/189229/ | CC0 1.0 |
| dog_street | barking across street.wav | Yuval | https://freesound.org/s/196127/ | CC0 1.0 |
| call_goat_2, call_goat_3 | Baby goat bleating | jsbarrett | https://freesound.org/s/200333/ | CC0 1.0 |
| farm_rooster_1, farm_rooster_2 | Rooster crows | jsbarrett | https://freesound.org/s/200334/ | CC0 1.0 |
| typewriter | typewriter at work.wav | NHumphrey | https://freesound.org/s/204465/ | CC0 1.0 |
| typewriter_ding | Typewriter Ding.wav | NHumphrey | https://freesound.org/s/204466/ | CC0 1.0 |
| glass_crunch | Glass smash under boot (+ footsteps) | peridactyloptrix | https://freesound.org/s/208696/ | CC0 1.0 |
| horn_ship_long_1, horn_ship_long_2 | P&O Arcadia Ships Horn - Evening Departure from Cozumel. Mexico.wav | T David Pattison | https://freesound.org/s/208891/ | CC0 1.0 |
| scream_w_5, scream_w_6 | Scream, female x2 | peridactyloptrix | https://freesound.org/s/208893/ | CC0 1.0 |
| amb_city_night_wide | 120307_ManhattanWide01.wav | blaukreuz | https://freesound.org/s/212146/ | CC0 1.0 |
| scream_m_4 | MAN SCREAM | queen_westeros | https://freesound.org/s/222589/ | CC0 1.0 |
| drain_gurgle | drain gurgle 02.aiff | Kneedless | https://freesound.org/s/222879/ | CC0 1.0 |
| call_swan_1, call_swan_2 | sangsvan-short.aiff | soundatADM | https://freesound.org/s/223697/ | CC0 1.0 |
| beast_lion_lament_1, beast_lion_lament_2, beast_lion_lament_3, beast_lion_lament_4 | Lion lament | roman_cgr | https://freesound.org/s/223978/ | CC0 1.0 |
| call_hen_1 | Chicken - Buck - 96kHz.wav | JarredGibb | https://freesound.org/s/233093/ | CC0 1.0 |
| call_goose_1 | Goose - Horn 1 - 96kHz.wav | JarredGibb | https://freesound.org/s/233099/ | CC0 1.0 |
| call_duck_1, call_duck_2 | Duck - Chatter 1 - 96kHz.wav | JarredGibb | https://freesound.org/s/233103/ | CC0 1.0 |
| call_cow_1 | Cow - Moo 4 - 96kHz.wav | JarredGibb | https://freesound.org/s/233127/ | CC0 1.0 |
| call_cow_2 | Cow - Moo 6 - 96kHz.wav | JarredGibb | https://freesound.org/s/233133/ | CC0 1.0 |
| call_pig_1 | Pig - Grunt 3 - 96kHz.wav | JarredGibb | https://freesound.org/s/233171/ | CC0 1.0 |
| call_pig_2 | Pig - Multiple Snorts 2 (2 pigs) - 96kHz.wav | JarredGibb | https://freesound.org/s/233183/ | CC0 1.0 |
| scream_w_4 | pandoramachineannalisaloefflerscreams_03.flac | pushkin | https://freesound.org/s/241591/ | CC0 1.0 |
| scream_w_7 | pandoramachineannalisaloefflerscreams_02.flac | pushkin | https://freesound.org/s/241592/ | CC0 1.0 |
| farm_yard | General Farm Ambience 02 (Ceredigion).aif | TicAshfield | https://freesound.org/s/245666/ | CC0 1.0 |
| bone_crunch_wet | Crunching Bones.wav | spookymodem | https://freesound.org/s/249811/ | CC0 1.0 |
| call_frog_1 | frog.mp3 | BinaryMonkFlint | https://freesound.org/s/251938/ | CC0 1.0 |
| harbour_sails | Harbor Ambience 2 | cliftonmcarlson | https://freesound.org/s/254130/ | CC0 1.0 |
| beast_slow_growl | Slowmo Voice Growl.wav | Stereo Surgeon | https://freesound.org/s/261336/ | CC0 1.0 |
| horn_ferry | Staten Island Ferry Horn (Close).mp3 | nathanvladimirovich | https://freesound.org/s/261847/ | CC0 1.0 |
| siren_warning | Warning Siren / War Siren  - Trondheim Norway.mp3 | Ubehag | https://freesound.org/s/262278/ | CC0 1.0 |
| step_grass_2 | default_grass_footstep.3.ogg | Badkitty67044 | https://freesound.org/s/274679/ | CC0 1.0 |
| jet_takeoff_pass | F16 takeoff 2.WAV | Sandermotions | https://freesound.org/s/276291/ | CC0 1.0 |
| crowd_mob | angry mob loop.aiff | benjaminharveydesign | https://freesound.org/s/316640/ | CC0 1.0 |
| call_hen_2 | Chicken Single Alarm Call | Rudmer_Rotteveel | https://freesound.org/s/316920/ | CC0 1.0 |
| amb_traffic | traffic.wav | jjjeahh | https://freesound.org/s/319184/ | CC0 1.0 |
| step_grass_1 | Dry Grass Crunch.wav | worthahep88 | https://freesound.org/s/319206/ | CC0 1.0 |
| call_pigeon_1, call_pigeon_2 | pigeon.wav | squashy555 | https://freesound.org/s/319512/ | CC0 1.0 |
| boat_diesel | Diesel engine 1.WAV | Sandermotions | https://freesound.org/s/328615/ | CC0 1.0 |
| amb_gulls | GullsChatter.wav | LouisDirector | https://freesound.org/s/331685/ | CC0 1.0 |
| newspaper_open | newspaper_open_point.wav | rambler52 | https://freesound.org/s/332112/ | CC0 1.0 |
| ape_howler_chorus | Howler Monkeys - short clip.wav | sethlind | https://freesound.org/s/332724/ | CC0 1.0 |
| crowd_gasp | Gasp 1 with surprise.wav | jayfrosting | https://freesound.org/s/333412/ | CC0 1.0 |
| step_sand | Walking_Sand.wav | jorgepotter | https://freesound.org/s/335181/ | CC0 1.0 |
| scream_m_3 | Scream, frightened | chrillz3r | https://freesound.org/s/336537/ | CC0 1.0 |
| engine_tracked | JCB_Hydraulic_Power_Steering.wav | mickyman5000 | https://freesound.org/s/340686/ | CC0 1.0 |
| crowd_talk_street | Generic Crowd Noise | SoundsAreGr8 | https://freesound.org/s/340928/ | CC0 1.0 |
| dog_snarl_1, dog_snarl_2 | Dog snarl.mp3 | strongbot | https://freesound.org/s/341090/ | CC0 1.0 |
| dog_burmese_1, dog_burmese_2, dog_burmese_3, dog_burmese_4 | Growling Beast | pnthr | https://freesound.org/s/341178/ | CC0 1.0 |
| birds_garden | BirdCallBackyard2016Long.wav | akooiman | https://freesound.org/s/344678/ | CC0 1.0 |
| call_horse_2 | horse's whinny | Kubuzz | https://freesound.org/s/347036/ | CC0 1.0 |
| step_gravel_2 | Footsteps_6_Dirt_shoe.wav | monte32 | https://freesound.org/s/353799/ | CC0 1.0 |
| crowd_far_hall | Large_crowd_far_away_stereo.wav | eguobyte | https://freesound.org/s/360702/ | CC0 1.0 |
| birds_sparrows | Birds chirping | cafity | https://freesound.org/s/369546/ | CC0 1.0 |
| bite_carrot | Carrot Crunching.wav | Leafs67 | https://freesound.org/s/379343/ | CC0 1.0 |
| amb_rain_heavy | Heavy rain.wav | BonnyOrbit | https://freesound.org/s/380153/ | CC0 1.0 |
| scream_w_2, scream_w_3 | Woman scream.wav | Vidrik | https://freesound.org/s/384213/ | CC0 1.0 |
| call_goat_1 | S034_Goat_Bleeting_Mono.wav | Pól | https://freesound.org/s/385913/ | CC0 1.0 |
| call_horse_1 | Horse neigh | felix.blume | https://freesound.org/s/385947/ | CC0 1.0 |
| call_rabbit_1 | Rabbit Thump on Soil | kessir | https://freesound.org/s/386007/ | CC0 1.0 |
| chain_drop | Steel - Chain drop | ldezem | https://freesound.org/s/386213/ | CC0 1.0 |
| steel_drop | Steel - Combination drop short | ldezem | https://freesound.org/s/386218/ | CC0 1.0 |
| fire_roar | Fire -massive no cracking.wav | Aegersum | https://freesound.org/s/387924/ | CC0 1.0 |
| machine_stomp | bmb0.wav | suzenako | https://freesound.org/s/388553/ | CC0 1.0 |
| press_paper | caja1.wav | suzenako | https://freesound.org/s/388558/ | CC0 1.0 |
| door_creak | Door Open Far.wav | suspensiondigital | https://freesound.org/s/389695/ | CC0 1.0 |
| glass_window_break | Breaking Glass Window.wav | krnash | https://freesound.org/s/389793/ | CC0 1.0 |
| glass_shatter | Shattering Glass.wav | krnash | https://freesound.org/s/389804/ | CC0 1.0 |
| scream_w_no | Scream NO - Female.wav | guamorims | https://freesound.org/s/391358/ | CC0 1.0 |
| scream_m_fear, scream_m_2 | Cry of fear - Man.wav | guamorims | https://freesound.org/s/391362/ | CC0 1.0 |
| water_sloshes | splashes on pool | ssierra1202 | https://freesound.org/s/391969/ | CC0 1.0 |
| car_alarm | sirena.mp3 | sebbas414 | https://freesound.org/s/392881/ | CC0 1.0 |
| dog_small_growl | 20170520 Kijjaz - Chihuahua Dog Growling.wav | kijjaz | https://freesound.org/s/393573/ | CC0 1.0 |
| church_bell | mourezebellsHPF1.wav | AGC66 | https://freesound.org/s/394657/ | CC0 1.0 |
| crank_squeak | Turn crank_Squeak_Old_Metal_Machine_Loop.wav | AslakHostaker | https://freesound.org/s/395041/ | CC0 1.0 |
| amb_crickets | cricketsDSC741.wav | AGC66 | https://freesound.org/s/395207/ | CC0 1.0 |
| dog_rage_1, dog_rage_2 | Very angry dog | locontrario23 | https://freesound.org/s/395921/ | CC0 1.0 |
| arc_sparks | Welding_Electric Sparks.wav | weaveofkev | https://freesound.org/s/396240/ | CC0 1.0 |
| rat_scream_2 | Chuột02.wav | SieuAmThanh | https://freesound.org/s/397488/ | CC0 1.0 |
| rat_scream_1 | Chuột07.wav | SieuAmThanh | https://freesound.org/s/397651/ | CC0 1.0 |
| call_owl_3 | owl.wav | Anthousai | https://freesound.org/s/398734/ | CC0 1.0 |
| step_gravel_1 | footsteps - gravel 01.wav | Anthousai | https://freesound.org/s/398778/ | CC0 1.0 |
| can_crush_1 | soda - can - crunch 04.wav | Anthousai | https://freesound.org/s/398981/ | CC0 1.0 |
| can_crush_2 | soda - can - crunch 01.wav | Anthousai | https://freesound.org/s/398984/ | CC0 1.0 |
| water_bubbles | pool-2.mp3 | derpmuffin | https://freesound.org/s/399137/ | CC0 1.0 |
| metal_groan_gate | cemeterygate3.aif | celadon_noise | https://freesound.org/s/399453/ | CC0 1.0 |
| amb_wind_howl | Winter Winds | UrsaDaBear | https://freesound.org/s/400992/ | CC0 1.0 |
| call_cow_3, call_cow_4 | cows_mooing_mono_4824.wav | Mystikuum | https://freesound.org/s/401636/ | CC0 1.0 |
| step_wet_road | walking on wet road.wav | Ethanred1 | https://freesound.org/s/404472/ | CC0 1.0 |
| splash_dunk | Head dunk into bathtub_big water splash.wav | tlcolbe | https://freesound.org/s/406665/ | CC0 1.0 |
| beast_bear_roar | Roar.wav | waxsocks | https://freesound.org/s/410343/ | CC0 1.0 |
| door_slam_1 | door.mp3 | 1477491 | https://freesound.org/s/412038/ | CC0 1.0 |
| door_slam_2 | Door Slam | Timmeh515 | https://freesound.org/s/413274/ | CC0 1.0 |
| farm_sheep | Sheep Baa | emilyws | https://freesound.org/s/414541/ | CC0 1.0 |
| pigeons_wings | antwerpen duiven vleugels.wav | NickPeeters | https://freesound.org/s/415019/ | CC0 1.0 |
| call_owl_1, call_owl_2 | Owl Hooting.mp3 | howebzar | https://freesound.org/s/415153/ | CC0 1.0 |
| splash_bucket | Water splash, emptying a bucket 6 | wormer2 | https://freesound.org/s/417752/ | CC0 1.0 |
| call_dog_1, call_dog_2, call_dog_3 | 01_Barking b dog.wav | 14FPanskaZummer_Jakub | https://freesound.org/s/418156/ | CC0 1.0 |
| gulps_wet | clean wet gulps.wav | Wizage | https://freesound.org/s/418853/ | CC0 1.0 |
| heli_flyby | HeloFlyby.aif | CussinSailor | https://freesound.org/s/420442/ | CC0 1.0 |
| horn_ship_close | ship horn very close | tierrafilm@gmail.com | https://freesound.org/s/420716/ | CC0 1.0 |
| siren_ambulance | Ambulance in Oradea | GirlWithSoundRecorder | https://freesound.org/s/421017/ | CC0 1.0 |
| amb_surf | sea 01.wav | hmilleo | https://freesound.org/s/425074/ | CC0 1.0 |
| metal_door_creak | Spring Loaded Metal Door Creak Open Close 02 | leonelmail | https://freesound.org/s/429130/ | CC0 1.0 |
| step_grass_3 | Pasos Tierra.wav | Camilo_Vargas13 | https://freesound.org/s/429802/ | CC0 1.0 |
| dog_shepherd | dog growls.wav | klangfabrik | https://freesound.org/s/434049/ | CC0 1.0 |
| anvil | Hammer hitting an anvil | draftcraft | https://freesound.org/s/434339/ | CC0 1.0 |
<!-- /clips -->

## Recordings from elsewhere: agencies of the United States, USC on the Internet Archive, Wikimedia Commons

Public domain by the word of the pages themselves, opened and read on 2026-12-26. The National Park Service and NOAA ask to be named; the credits do.

| Our file(s) | Title | Author | Page | Terms |
|---|---|---|---|---|
| call_bear_1, call_bear_2, call_bear_3 | Grizzly Bear Vocalizations | NPS / Dan Bergum | https://www.nps.gov/yell/learn/photosmultimedia/grizzlysounds.htm | public domain: "The files available here were recorded in the park and are in the public domain" (Yellowstone sound library) |
| call_deer_1 | Elk Bugle One | NPS / Neal Herbert | https://www.nps.gov/yell/learn/photosmultimedia/sounds-elk.htm | public domain: "The files available here were recorded in the park and are in the public domain" (Yellowstone sound library) |
| call_deer_2 | Elk Bugle Two | NPS / Neal Herbert | https://www.nps.gov/yell/learn/photosmultimedia/sounds-elk.htm | public domain: "The files available here were recorded in the park and are in the public domain" (Yellowstone sound library) |
| call_fawn_1, call_fawn_2, call_fawn_3 | Elk Calf | NPS / Shan Burson | https://www.nps.gov/yell/learn/photosmultimedia/sounds-elk.htm | public domain: "The files available here were recorded in the park and are in the public domain" (Yellowstone sound library) |
| call_fox_1, call_fox_2, call_fox_3 | Red Fox | NPS / Shan Burson | https://www.nps.gov/yell/learn/photosmultimedia/sounds-redfox.htm | public domain: "The files available here were recorded in the park and are in the public domain" (Yellowstone sound library) |
| call_wolf_1 | Wolf | NPS | https://www.nps.gov/subjects/sound/sounds-wolf.htm | public domain: "The files are in the public domain and may be downloaded" (NPS sound gallery) |
| call_crocodile_1, call_crocodile_2 | Alligator | NPS | https://www.nps.gov/subjects/sound/sounds-alligator.htm | public domain: "The files are in the public domain and may be downloaded" (NPS sound gallery) |
| call_eagle_1 | Bald Eagle | NPS | https://www.nps.gov/subjects/sound/sounds-bald-eagle.htm | public domain: "The files are in the public domain and may be downloaded" (NPS sound gallery) |
| call_gull_1 | Western Gull | NPS | https://www.nps.gov/subjects/sound/sounds-western-gull.htm | public domain: "The files are in the public domain and may be downloaded" (NPS sound gallery) |
| call_dolphin_1, call_dolphin_2 | Bottlenose dolphin | NOAA Fisheries, Passive Acoustics Group | https://www.fisheries.noaa.gov/national/science-data/sounds-ocean-mammals | public domain: work of a federal agency; NOAA says of its content "Most of NOAA's information is in the public domain and CANNOT be copyrighted" and asks to be named |
| call_whale_1, call_whale_2, call_whale_3, call_whale_4 | Humpback whale song | NOAA Fisheries, Passive Acoustics Group | https://www.fisheries.noaa.gov/national/science-data/sounds-ocean-mammals | public domain: work of a federal agency; NOAA says of its content "Most of NOAA's information is in the public domain and CANNOT be copyrighted" and asks to be named |
| call_donkey_1 | Donkey braying | Sunset Editorial / USC, Craig Smith | https://archive.org/details/SSE_Library_ANIMALS | CC0 1.0, as the licence link of the page says (https://creativecommons.org/publicdomain/zero/1.0/) |
| call_camel_1, call_camel_2, call_camel_3 | Camels grunt and call; birds in bg | Sunset Editorial / USC, Craig Smith | https://archive.org/details/SSE_Library_ANIMALS | CC0 1.0, as the licence link of the page says (https://creativecommons.org/publicdomain/zero/1.0/) |
| call_chimp_1 | Chimpanzee Loud screams | Sunset Editorial / USC, Craig Smith | https://archive.org/details/SSE_Library_ANIMALS | CC0 1.0, as the licence link of the page says (https://creativecommons.org/publicdomain/zero/1.0/) |
| call_chimp_2, call_chimp_3 | Chimpanzee whimper and scream | Sunset Editorial / USC, Craig Smith | https://archive.org/details/SSE_Library_ANIMALS | CC0 1.0, as the licence link of the page says (https://creativecommons.org/publicdomain/zero/1.0/) |
| call_peacock_1, call_peacock_2 | Peacock calls | Sunset Editorial / USC, Craig Smith | https://archive.org/details/SSE_Library_BIRDS | CC0 1.0, as the licence link of the page says (https://creativecommons.org/publicdomain/zero/1.0/) |
| call_elephant_1 | Elephant voice - trumpeting.ogg | Wikimedia Commons user தகவலுழவன் (name in Tamil script) | https://commons.wikimedia.org/wiki/File:Elephant_voice_-_trumpeting.ogg | CC0 1.0, as the file page says ("Own work") |
| fall_house_wood | Wooden building collapses quickly | Sunset Editorial / USC, Craig Smith | https://archive.org/details/SSE_Library_DESTRUCTION | CC0 1.0, as the licence link of the page says (https://creativecommons.org/publicdomain/zero/1.0/) |
| fall_wall_1, fall_wall_2 | Wall falls down from fire damage | Sunset Editorial / USC, Craig Smith | https://archive.org/details/SSE_Library_DESTRUCTION | CC0 1.0, as the licence link of the page says (https://creativecommons.org/publicdomain/zero/1.0/) |
| fall_beams | Mine tunnel collapsing; wooden beams | Sunset Editorial / USC, Craig Smith | https://archive.org/details/SSE_Library_DESTRUCTION | CC0 1.0, as the licence link of the page says (https://creativecommons.org/publicdomain/zero/1.0/) |
| fall_blow_1, fall_blow_2, fall_blow_3 | Several large buildings exploding | Sunset Editorial / USC, Craig Smith | https://archive.org/details/SSE_Library_EXPLOSIONS | CC0 1.0, as the licence link of the page says (https://creativecommons.org/publicdomain/zero/1.0/) |
| fall_boulders | Boulders fall down mountain and crash explosively | Sunset Editorial / USC, Craig Smith | https://archive.org/details/SSE_Library_NATURAL_DISASTER | CC0 1.0, as the licence link of the page says (https://creativecommons.org/publicdomain/zero/1.0/) |
| fall_landslide | Landslide | Sunset Editorial / USC, Craig Smith | https://archive.org/details/SSE_Library_NATURAL_DISASTER | CC0 1.0, as the licence link of the page says (https://creativecommons.org/publicdomain/zero/1.0/) |
| fall_rocks | Rocks falling | Sunset Editorial / USC, Craig Smith | https://archive.org/details/SSE_Library_NATURAL_DISASTER | CC0 1.0, as the licence link of the page says (https://creativecommons.org/publicdomain/zero/1.0/) |
| fall_dirt | Falling rock & dirt debris | Sunset Editorial / USC, Craig Smith | https://archive.org/details/SSE_Library_DIRT_SAND | CC0 1.0, as the licence link of the page says (https://creativecommons.org/publicdomain/zero/1.0/) |
| stone_on_stone | Heavy stone falling onto stone | Sunset Editorial / USC, Craig Smith | https://archive.org/details/SSE_Library_ROCKS | CC0 1.0, as the licence link of the page says (https://creativecommons.org/publicdomain/zero/1.0/) |
| heart_human | Human heartbeat | Sunset Editorial / USC, Craig Smith | https://archive.org/details/SSE_Library_HUMAN | CC0 1.0, as the licence link of the page says (https://creativecommons.org/publicdomain/zero/1.0/) |
| surf_near | Close up surf | Sunset Editorial / USC, Craig Smith | https://archive.org/details/SSE_Library_WATER | CC0 1.0, as the licence link of the page says (https://creativecommons.org/publicdomain/zero/1.0/) |
| surf_far | Surf; medium distance; loopable | Sunset Editorial / USC, Craig Smith | https://archive.org/details/SSE_Library_WATER | CC0 1.0, as the licence link of the page says (https://creativecommons.org/publicdomain/zero/1.0/) |
| blast_under | Underwater explosions; 3 takes | Sunset Editorial / USC, Craig Smith | https://archive.org/details/SSE_Library_EXPLOSIONS | CC0 1.0, as the licence link of the page says (https://creativecommons.org/publicdomain/zero/1.0/) |
