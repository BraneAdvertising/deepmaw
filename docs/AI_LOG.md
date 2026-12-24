
## 2026-12-24 · Port: story lane, what the play lane found in chapters 1 to 3 (branch h33/story)
- Who: the story session (cloud); goal: the play lane's list (docs/PLAYTEST_PORT.md on h33/play), numbers in brackets. port/next 17b96d6f merged in.
- Changed:
  - (7) The beach is no longer made of toys. tools/port/shore_assets.py -> assets/story/beach.glb: barrel, bin, crate, bucket, can and bottle are free scans (Poly Haven, CC0); dog, cone, parasol, lounger, surfboard and sandcastle are modelled anew. The dog's legs walk as far as it goes (shaders/story/beach.gdshader). Fish, crab, shrimp and starfish are the sea life lane's models. Small shells, caps and the like keep the web's shapes with a surface of plastic. Sizes for the rules are unchanged.
  - Beach things between the lens and the hero go in a fine pattern (shaders/story/aside.gdshaderinc); before, a parasol could fill the picture.
  - (9) The white spot on the wet street was not HeroLight: with its shine at 0 it was still there. It was the moon, mirrored in the puddles under rain clouds. Look/Look.cs: no shine of the moon when it is overcast.
  - (10) Hints: StoryGame tells the coach what the player does (in the commit before this one).
  - (15) Chapters 1 to 3 have a sign to the nearest thing that counts for a goal and fits into the mouth, when it is not at hand.
  - (18) Newsreel: the light stands before the face, not over the skull. (22) A skipped scene takes its title card with it.
  - demo/beach.tscn: all beach things in rows, for a look at the models.
- Pictures: docs/art/port/story_beach.jpg
- Tests (`tools/port/all.sh`, with port/next 17b96d6f): 12 of 15 parts passed (story 42, core 224, fight 76, city 23, modes 31, same 24, net_giants 84). net_fights: 6 FAIL ("down begins / ends on the same step"), the same six on a clean copy of 17b96d6f. net: the same six and 6 more (hunters and car alarms on the guest), those not compared with a clean copy. play prints no check when started without a word. Real start of chapters 1 and 3: READY, WARM, no error lines.
- Not done: (14) chapters 1 and 2 are the same on Easy, Normal and Hard; left so until the lead decides. Hints about hiding from the police (second half of 10).
- Not verified: the skipped title card by eye (only built); the crab's and fish's movement and the dog's walk in motion (single pictures only); the cost on a real graphics card (the bottle has 13,728 triangles, the crate 6,576).
