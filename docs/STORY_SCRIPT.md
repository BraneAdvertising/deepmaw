# DEEPMAW — Story script

The words for story mode: prologue and chapters 1–13, then the cut-scenes and the credits. The chapter plan is in `docs/STORY.md`; the code that shows these lines is `js/story.js` (title card, tip, closing line), the chapter systems (radio, PA, tickers) and `js/cine.js` (cut-scene captions and cards).

## How to read this

- **Spoken lines are Japanese; the English here is the subtitle.** Every voiced line is recorded in Japanese (`tools/voice_ja.json`, built into `docs/VOICE_LINES.md`) and the English line below is what the screen shows while it plays. Title cards, tips, goals and the silent intertitles of chapters 12–13 are English text only.
- **Every on-screen line is written in `code type`.** Each one is under 60 characters, speaker tag included, so it fits the caption bar on one line. Anything not in code type is a direction, not text for the screen.
- **What is read is what is heard.** In the cut-scenes that have recorded lines (X1 to X4) and in every chapter's closing scene, the recorded lines are the captions: each appears as its line starts and stays for as long as it is being said, and each shot lasts at least as long as its lines (`Vo.seq` in `js/vo.js`). The written captions those scenes had before are the fallback when a recording is missing. In chapter 8, FERROX's last two lines are said while its core goes (the meltdown lasts as long as they do) and the narrator's "FERROX destroyed" line is said over the blast.
- **How each voice is heard** (`voiceFx` in `js/vo.js`): police and army lines through a two-way radio with static, P.A. and megaphone lines through a horn with an echo, the news as a broadcast, the beach radio as a transistor set, the prologue's narrator as a 1950s newsreel track. The narrator elsewhere and FERROX play as recorded. Every line is brought to the same speech level first.
- **Title card / subtitle** are `title` and `sub` in `CHAPTERS`. The titles and subtitles below are the ones already in the code.
- **Opening captions** play one after another over the chapter's opening shot, before the tip.
- **Tip** is `tip`. It is written as two short captions shown in turn. The tips now in the code for chapters 1–3 are longer than the bar; the versions here replace them.
- **Ambient lines** are the chapter's background voice. The note after a line says when to play it; lines with no note can play at any quiet moment. Never repeat a line twice in a row.
- **Goal toasts** are the text under the `GOAL` (or `BONUS`) heading when a goal is met.
- **Closing line** is `done`: the caption under CHAPTER COMPLETE. Where two lines are given, show them in turn.
- **Failure line** is the message for `g.end('defeat', …)`.
- On-screen text uses American spelling ("harbor", "armor"), matching the lines already in the game.

## The voice

A 1950s newsreel narrator who has been told to keep it cheerful. He reports the end of the world the way he reports a boat show: short sentences, official optimism, no exclamation marks. The joke is always the gap between what he says and what we see. He never says "monster" when "the creature" or "our visitor" will do, never swears, and never notices that things are going badly until the sentence after it is too late.

The other voices borrow his dryness. Police, hospital and army speak in procedure. The robot speaks in status reports. The news speaks in headlines. In space there is no air, so there is no narrator: chapters 12 and 13 are told in silent-film intertitles, centred, white on black, with no speaker tag.

---

## P · OPERATION DEEPWATER (prologue)

Black and white. An atomic test far out at sea. Every line below is now in `Story.prologue()`, which holds each caption for as long as its recorded line takes to say (about 68 seconds in all; skippable).

**Title card:** `OPERATION DEEPWATER` · **Subtitle:** `a test of the new device` *(in code)*

**Opening captions**

1. `THE BRIGHT TOMORROW NEWSREEL · REEL 7`
2. `1954 · SOMEWHERE IN THE PACIFIC` *(in code)*
3. `Our boys prepare a very large firework.`
4. `The fish were not consulted.`

**Countdown:** `THREE` · `TWO` · `ONE` *(in code)*

**After the flash**

1. `The test was a success, they said.` *(in code)*
2. `The sea boiled for an hour. Then it stopped. Mostly.`
3. `Nobody looked down.` *(in code)*
4. `Four miles below, something drank the light.`

**Hero card:** `DEEPMAW` · `spawn of the trench` *(in code)*

**Tip:** `Hold any button to skip the newsreel.`

**Ambient lines** (control-ship radio, under the countdown shots)

- `CONTROL: Weather is fine. Instruments are fine. Proceed.`
- `CONTROL: All ships report they are a safe distance away.`
- `CONTROL: We will define "safe" afterwards. Start the count.`
- `OBSERVER: Dark glasses on. Optimism on.`
- `OBSERVER: Is the water supposed to glow like that?`
- `CONTROL: Log it as "within expectations".`
- `CONTROL: Somebody write down "success" before lunch.`

**Goal toasts:** none. The prologue has no goals.

**Closing line:** `It was small. It was hungry. It was not on any chart.`

**Failure line** (shown if the prologue is skipped; it cannot be failed): `Newsreel skipped. History happened anyway.`

---

## 1 · SPAWN

R 0.10 → 0.30 (23 cm → 70 cm). The surf line.

**Title card:** `SPAWN` · **Subtitle:** `Something new is in the water.`

**Opening captions**

1. `THE SHALLOWS · SIX WEEKS LATER`
2. `The tide pools report a new resident.`
3. `It is 23 centimeters long and already difficult.`

**Tip**

1. `Touch anything smaller than you to eat it.`
2. `Crabs pinch. Jellyfish sting. Big fish bite back.`

**Ambient lines** (the narrator's nature notes, and a beach radio somewhere up the sand)

- `NATURE NOTE: The common crab fears nothing. Yet.` (first crab pinch)
- `NATURE NOTE: The jellyfish has no brain. It shows.` (first sting)
- `NATURE NOTE: The big fish has noticed you.` (a fish bigger than you turns)
- `A gull circles overhead, doing arithmetic.`
- `BEACH RADIO: Fine bathing weather all week, folks.`
- `BEACH RADIO: Fishermen report light catches. Curious.` (10 eaten)
- `The tide goes out. The crabs do not go with it.` (20 eaten)
- `Something small has eaten something slightly smaller.`

**Goal toasts**

- Eat sea creatures: `25 sea creatures eaten. The pool is very quiet.`
- Grow to 70 cm: `70 cm. You no longer fit in the bucket.`

**Closing line:** `The crabs will remember you.` then `The surviving ones, at any rate.`

**Failure line:** `Eaten by a fish. Science will never know.`

---

## 2 · BEACH BULLY

R 0.30 → 0.76 (70 cm → 1.75 m). Beach and boardwalk at sunset.

**Title card:** `BEACH BULLY` · **Subtitle:** `Up the sand, where the dogs are.`

**Opening captions**

1. `SUNSET BEACH · A HOLIDAY WEEKEND`
2. `Families enjoy the sand, the surf and the sausages.`
3. `One of these will shortly go missing.`

**Tip**

1. `Dogs bite and people kick while they are bigger.`
2. `Grow first. Then raise the matter with them again.`

**Ambient lines** (lifeguard megaphone, boardwalk barker, beach radio, bystanders)

- `LIFEGUARD: Please do not feed the... what is that?` (first seen by people)
- `LIFEGUARD: Swim between the flags. Away from the thing.`
- `BARKER: Hot dogs! Get them before something else does!`
- `MOTHER: Put it down, dear. It isn't ours.`
- `MAN: I kicked it and it looked at me. Looked at me!` (after a kick)
- `BEACH RADIO: A lost dog answers to the name of Biscuit.`
- `BEACH RADIO: Biscuit's owner asks you to stop looking.` (after the dog is eaten)
- `The gulls have stopped stealing chips. They are watching.`
- `A sandcastle falls. Nobody claims responsibility.`

**Goal toasts**

- Eat beach critters: `15 critters eaten. The rock pools are closed.`
- Eat a dog (bonus): `Dog eaten. The stick will not be returned.`
- Grow to the size of a person: `Person-sized. You may now use the boardwalk.`

**Closing line:** `Somebody called the police about "a thing on the beach".`

**Failure line:** `Kicked into the sea by a man in sandals. Try again.`

---

## 3 · MOST WANTED

R 0.76 → 1.6 (1.75 m → 3.7 m). Downtown at night. Police on foot and in cars.

**Title card:** `MOST WANTED` · **Subtitle:** `The police are looking for you.`

**Opening captions**

1. `DOWNTOWN · 11:40 PM`
2. `The city sleeps. The switchboard does not.`
3. `Police seek a suspect: short, wet, no fixed address.`

**Tip**

1. `Stay out of torch beams. Break their line of sight.`
2. `Or dive into the sea. Grow before you bite an officer.`
3. `Out of their sight, slip out of the search area on the map and the heat clears. Or grow until they cannot stop you.`

**Ambient lines** (police radio and dispatch, in the format `police.js` already uses)

- `DISPATCH: Caller reports an animal eating a mailman. Whole.` (a witness phones in)
- `UNIT 12: Dispatch, please define "animal".`
- `DISPATCH: Witness says dog-sized. Second witness disagrees.`
- `UNIT 7: Found a hat. No owner. Hat is damp.` (searching, nothing seen)
- `UNIT 12: Suspect is low, fast and not stopping for us.` (spotted)
- `UNIT 9: Torch on it now. It is bigger than the report.` (spotted after growth)
- `DISPATCH: This is not a prank. Repeat, not a prank.`
- `DISPATCH: Officer down. All units. Bring a bigger net.` (an officer eaten)
- `UNIT 7: Requesting backup. Also requesting a transfer.` (heat at MANHUNT)
- `DISPATCH: Suspect lost. Resume patrol. Stay in pairs.` (heat reaches zero)
- `DISPATCH: Suspect is outside the search area. We have nothing.` (you left the search area unseen; not recorded, subtitle only)
- `DISPATCH: We have lost a unit. The whole unit.` (a cruiser eaten; not recorded, subtitle only)

**Goal toasts**

- Eat people: `10 people eaten. Missing Persons has a queue.`
- Eat police officers: `2 officers eaten. The union will hear of this.`
- Grow to 3.7 m: `3.7 m. You no longer fit down the alley.`
- Lose the police: `Police lost. They are dragging the wrong river.` (a state, not a one-off: it is met whenever the heat is clear, and the chapter ends when the other three goals are met and the heat is clear)
- Or outgrow them (`◇ or outgrow them: 6.8 m`): reaching 6.8 m ends the chapter whatever the heat and the other goals. Police cars are food from 6.4 m.

**Closing line:** `The papers call it "the Harbor Beast".` then `The army is reading the papers.`

**Failure line:** `Cornered in an alley. The report says "large dog".`

---

## 4 · ST. MERCY

R 1.6 → 3 (3.7 m → 7 m). The hospital district. Doctors, nurses, security, ambulances.

**Title card:** `ST. MERCY` · **Subtitle:** `Visiting hours are over.`

**Opening captions**

1. `ST. MERCY HOSPITAL · THE SMALL HOURS`
2. `A place of healing, clean sheets and regular meals.`
3. `Tonight it admits one more. Through the wall.`

**Tip**

1. `Staff hide in wards and operating rooms. Check them all.`
2. `Guards radio for help. Deal with the guard first.`

**Ambient lines** (hospital PA, each after the chime; a few staff voices)

- `PA: Visiting hours are over. Visitors, that means you.` (on entering)
- `PA: Code Grey, ground floor. Code Grey is not a drill.` (first seen by a guard)
- `PA: Ward 3, please stop screaming. Others are resting.`
- `PA: All staff to the stairwells. Quietly. Do not run.`
- `PA: Correction. Run.` (straight after the line above)
- `NURSE: It took the patient and the bed.` (a patient eaten in the ward)
- `GUARD: Front desk to anyone. It's in Reception. It's big.`
- `MEDIC: Bay 2, unloading now. Why is everyone leaving?` (an ambulance arrives)
- `PA: The cafeteria is closed. Something ate the cafeteria.`
- `PA: The management regrets tonight's inconvenience.` (hospital nearly empty)

**Goal toasts**

- Eat staff and patients: `Staff and patients eaten. Waiting times are down.`
- Empty the hospital: `Hospital empty. Every bed is now available.`
- Grow to 7 m: `7 m. You are taller than the ambulance bay.`

**Closing line:** `St. Mercy reports no patients. A perfect record.` then `The mayor telephones the army.`

**Failure line:** `Sedated by security. You wake up in a very small tank.`

---

## 5 · CONTAINMENT

R 3 → 8 (7 m → 18 m). The city under a military cordon. Soldiers, jeeps, tanks, helicopters.

**Title card:** `CONTAINMENT` · **Subtitle:** `They have drawn a line around the city.`

**Opening captions**

1. `THE CITY · DAY THREE OF THE EMERGENCY`
2. `The army has arrived, with sandbags and confidence.`
3. `Citizens are asked to remain calm and indoors.`
4. `The creature has made no such promise.`

**Tip**

1. `Soldiers shoot on sight. Keep buildings between you.`
2. `Smash a roadblock to break the cordon. Then keep eating.`

**Ambient lines** (military radio)

- `COMMAND: All posts, the line holds. That is an order.` (chapter start)
- `POST 2: Target sighted. Larger than the briefing said.` (first spotted)
- `COMMAND: The briefing was this morning. Update it.`
- `POST 6: Rifles are annoying it, sir. Only annoying it.` (under rifle fire)
- `POST 4: Line is holding, sir. The jeep is not.` (a jeep eaten or wrecked)
- `COMMAND: Armor is two minutes out. Hold for two minutes.` (tanks called)
- `POST 6: Sir, we do not have two minutes.`
- `HELO 1: Eyes on target. It is looking back.` (a helicopter arrives)
- `POST 4: Roadblock breached. It did not use the road.` (a roadblock destroyed)
- `COMMAND: Nobody retreats. We redeploy. Redeploy now.` (cordon broken)

**Goal toasts**

- Eat soldiers: `Soldiers eaten. Morale is under review.`
- Break out of the cordon: `Cordon broken. The line is now a suggestion.`
- Grow to 18 m: `18 m. You can see over the sandbags. And the bank.`

**Closing line:** `The cordon held for six hours. The press were told nine.` then `The army goes home to fetch something bigger.`

**Failure line:** `Contained. The army holds a parade. You are the float.`

---

## 6 · FORT CALDER

R 8 → 20 (18 m → 46 m). The military base. Opens with the hero standing on the shore (chapter 5 ended on land). When the base is down and the hero has grown, the Proto FERROX reveal (cut-scene 1) plays in mid chapter; then a last goal appears, `Retreat to the sea`, with the machine walking after the hero. Deep water ends the chapter on cut-scene 2.

**Title card:** `FORT CALDER` · **Subtitle:** `Destroy the base before it destroys you.`

**Opening captions**

1. `FORT CALDER · RESTRICTED AREA`
2. `Here the taxpayer's money is hard at work.`
3. `Hangar 9 does not appear on any map.`
4. `Please mind the fence. While there is one.`

**Tip**

1. `Wreck the radar, the fuel tanks and the hangars.`
2. `Fuel tanks burst. Stand well back, or stand in it.`

**Ambient lines** (base PA after the klaxon, and military radio)

- `BASE PA: Intruder on the perimeter. This is not a drill.` (chapter start)
- `GATE: It ignored the sign, sir. And the gate.` (fence broken)
- `BASE PA: All personnel to stations. Yes, the cooks too.`
- `TOWER: Radar is down. Radar is in its mouth.` (radar destroyed)
- `FUEL DEPOT: Requesting permission to be elsewhere.` (near the fuel tanks)
- `TOWER: Runway is closed. Runway is in two pieces.` (runway damaged)
- `COMMAND: Protect Hangar 9. Do not ask about Hangar 9.` (half the goals met)
- `COMMAND: Wake the engineers. Tell them "ready or not".` (one goal left)
- `ENGINEER: It isn't finished. One eye works. No paint.`
- `COMMAND: It has fists. Open the doors.` (last line before the reveal)

**Goal toasts**

- Destroy the radar: `Radar destroyed. The base is now guessing.`
- Destroy the fuel tanks: `Fuel tanks destroyed. A lovely evening for it.`
- Destroy the barracks: `Barracks destroyed. Reveille is cancelled.`
- Destroy the hangars: `Hangars destroyed. All but one.`
- Grow to 46 m: `46 m. The tallest thing at Fort Calder. For now.`

**Closing line:** `Fort Calder is destroyed. Hangar 9 is open.` (said as the reveal starts) then, on the reveal's last card, `Retreat to the sea.`

**The retreat (played, not watched):** goal `Retreat to the sea` with a marker on the nearest deep water. PROTO FERROX walks after the hero at about 0.6 of the hero's top speed, in a straight line through whatever is in the way, and hits what it reaches (about a sixth of the health bar, every 2.8 s). It does not go into deep water. Narrator as it starts: `Our creature made a sensible decision.`

**Failure line:** `Fort Calder stands. You are on display in Hangar 3.`

---

## 7 · INTO THE DEEP

R 20 → 30 (46 m → 70 m). Coast and open water. FERROX hunts; you swim, dive and ambush from below. Past the shallows (about 115 m off the coast) the hero can dive at any size. Other way out: `or outgrow the machine` (reach its size, 85 m); the chapter ends there, before it could be swallowed.

**Title card:** `INTO THE DEEP` · **Subtitle:** `Their machine is bigger than you. Dive.`

**Opening captions**

1. `THE COAST · THE MORNING AFTER`
2. `The army's new machine wades out to finish the job.`
3. `It is taller. It is stronger. It does not float.`
4. `You do.`

**Tip**

1. `Dive to go under. Below the surface, it loses you.`
2. `Come up fast beneath smaller prey to ambush it.`

**Ambient lines** (sonar room and command; heard muffled when the camera is underwater)

- `SONAR: Contact bearing zero-four-zero. Large. Organic.` (you surface)
- `SONAR: Contact lost. It went under the cold layer.` (you dive and break contact)
- `COMMAND: FERROX, sweep the bay. Slowly. It bites.`
- `FERROX CONTROL: Unit is wading. Water to the knee joints.`
- `SONAR: Ping. Ping. Ping. Sir, something pinged back.` (FERROX close while you hide)
- `SONAR: Contact rising fast under the ferry. Brace, ferry.` (an ambush begins)
- `TRAWLER: The nets were full. Now there are no nets.` (after an ambush)
- `SONAR: I have it. No. That is a reef. I have a reef.`
- `FERROX CONTROL: Target lost. The unit seems annoyed.` (FERROX loses you)
- `COMMAND: It is growing. Somebody tell it to stop growing.` (near R 30)

**Goal toasts**

- Ambush prey from below: `Ambushes landed. The fishing fleet is now a dinghy.`
- Lose FERROX: `FERROX lost you. It is questioning a lighthouse.`
- Grow to 70 m: `70 m. Big enough to stop hiding.`

**Closing line:** `It hid for a week and ate for all seven days.` then `Then it turned around.`

**Failure line:** `Caught in the shallows. Machines 1, nature 0.`

---

## 8 · FISSION

R 30 (70 m). The harbor. Boss fight with FERROX. Ends with the atomic kill and the births (cut-scene 3).

**Title card:** `FISSION` · **Subtitle:** `Kill the machine.`

**Opening captions**

1. `THE HARBOR · HIGH TIDE`
2. `In this corner: nine thousand tons of national pride.`
3. `In the other: a fish that got ideas.`
4. `The harbor master has left for the day.`

**Tip**

1. `Beat it down first. Atomic breath only kills the fallen.`
2. `Charge the breath fully. Half a charge only angers it.`

**Ambient lines** (FERROX speaks only in status readouts: flat, capitals, shown with a short data chirp)

- `FERROX: TARGET ACQUIRED. THREAT LEVEL: REVISED UPWARD.` (fight start)
- `FERROX: ARMOR 82 PERCENT. WITHIN TOLERANCE.` (first solid hit)
- `FERROX: LEFT ARM OFFLINE. REROUTING TO RIGHT ARM.`
- `FERROX: PHASE TWO. SAFETY LIMITERS: DISENGAGED.` (phase change)
- `FERROX: COOLANT LOW. REACTOR TEMPERATURE: IMPOLITE.`
- `FERROX: ARMOR 31 PERCENT. REQUESTING NEW ARMOR.`
- `FERROX: OPTICS CRACKED. TARGET IS NOW TWO TARGETS.` (final phase)
- `FERROX: GYRO FAULT. UNIT IS HORIZONTAL. STAND BY.` (downed)
- `FERROX: WARNING. RADIATION SOURCE CHARGING NEARBY.` (you charge the breath)
- `FERROX: RIGHTING. UNIT IS VERTICAL. THREAT RESUMES.` (it gets back up)

**Goal toasts**

- Break its armor: `FERROX staggered. Its warranty is void.`
- Knock FERROX down: `FERROX is down. Charge the breath. All of it.`
- Destroy FERROX: `FERROX destroyed. The reactor has other plans.`

**Closing line:** `The machine is dead. The harbor glows in the dark.` then `Downwind, the zoo and the sewers got a dose.`

**Failure line:** `Scrapped by a robot. The army orders six more.`

---

## 9 · THREE TITANS

R 30 → 120 (70 m → 276 m). The whole city. GORMAUL and SKRITCH grow alongside you; then ascension.

**Title card:** `THREE TITANS` · **Subtitle:** `The blast made two more of you.`

**Opening captions**

1. `THE CITY · ONE MONTH AFTER THE BLAST`
2. `The zoo is short one ape. The sewers, one rat.`
3. `Both have been found. From a great distance.`
4. `The city is now a buffet with three guests.`

**Tip**

1. `GORMAUL and SKRITCH grow as they eat. Eat faster.`
2. `Take the big buildings before they do.`

**Ambient lines** (news ticker along the bottom of the screen)

- `NEWS: THREE MONSTERS NOW. MAYOR "DISAPPOINTED".` (chapter start)
- `NEWS: GIANT APE CLIMBS TOWER, FINDS IT SHORT, EATS IT.` (GORMAUL eats a tower)
- `NEWS: GIANT RAT SEEN IN SUBWAY. SUBWAY NOT SEEN SINCE.` (SKRITCH grows)
- `NEWS: INSURERS RECLASSIFY CITY AS "ACT OF MONSTERS".`
- `NEWS: ARMY ASKS PUBLIC FOR IDEAS. "ANY IDEAS," IT ADDS.`
- `NEWS: PROPERTY PRICES DOWN. PROPERTY ALSO DOWN.`
- `NEWS: ZOO OFFERS REWARD FOR APE. ZOO WITHDRAWS OFFER.`
- `NEWS: EVACUATION IS ORDERLY, SAYS MAN RUNNING.`
- `WEATHER: OVERCAST. CAUSE OF OVERCAST: THE TALL ONE.` (near R 120)
- `NEWS: SCIENTISTS CONFIRM THE MONSTERS ARE "LARGE".`

**Goal toasts**

- Outgrow both rivals: `Bigger than both rivals. They have noticed.`
- Grow to 276 m: `276 m. The skyline is now below your chin.`
- Ascend: `The city is finished. Ascend.`

**Closing line:** `The city has been eaten. All three want seconds.`

**Failure line:** `Eaten by a rival. Third place in a field of three.`

---

## 10 · ISLES AND SEAS

Stages 1–2. Islands and archipelago. The rivals follow you. Ascend twice.

**Title card:** `ISLES AND SEAS` · **Subtitle:** `The world is getting smaller.`

**Opening captions**

1. `THE ARCHIPELAGO · HOLIDAY SEASON`
2. `Sun-kissed islands, each a short swim apart.`
3. `For some visitors, a short step.`
4. `The tourist board advises against all travel.`

**Tip**

1. `Islands are snacks now. Eat towns, ports and peaks.`
2. `Fill the bar to ascend. Your rivals are filling theirs.`

**Ambient lines** (news ticker, world edition, with the shipping forecast)

- `NEWS: ISLAND NATION REPORTED MISSING, PRESUMED LUNCH.` (first island eaten)
- `SHIPPING: ALL AREAS. MONSTER. ROUGH, BECOMING VERY ROUGH.`
- `NEWS: MAPMAKERS WORK OVERTIME, MOSTLY ERASING.`
- `NEWS: FERRY SERVICE SUSPENDED. FERRY ALSO SUSPENDED.`
- `NEWS: NAVY "MONITORING SITUATION" FROM ANOTHER OCEAN.`
- `NEWS: LIGHTHOUSE KEEPER FILES NOISE COMPLAINT.`
- `NEWS: GIANT RAT CAN SWIM. EXPERTS: "OF COURSE IT CAN."` (SKRITCH crosses water)
- `NEWS: VOLCANO ERUPTS. GIANT APE UNIMPRESSED.` (GORMAUL near a volcano)
- `NEWS: WORLD LEADERS AGREE TO MEET SOMEWHERE INLAND.` (second ascension near)

**Goal toasts**

- Ascend (first): `Islands eaten. The sea is now a puddle. Ascend.`
- Ascend (second): `Seas crossed. The continent is next. Ascend.`
- On arriving at each new stage: `You have outgrown the map. A new map is issued.`

**Closing line:** `The islands are gone. The atlas is now a pamphlet.`

**Failure line:** `Eaten at sea. The rival does not send flowers.`

---

## 11 · WORLDBREAKER

Stage 3. Continents. Kill one rival with an atomic blast. Ends with stepping off the Earth (cut-scene 4).

**Title card:** `WORLDBREAKER` · **Subtitle:** `Only two of you can leave the Earth.`

**Opening captions**

1. `THE EARTH · WHAT IS LEFT OF IT`
2. `Three giants now share one small planet.`
3. `The planet has asked for volunteers to leave.`
4. `One of the three is not going anywhere.`

**Tip**

1. `Knock a rival down, then finish it with atomic breath.`
2. `Or swallow it whole, if you have grown enough.`

**Ambient lines** (news ticker; the bulletins get shorter as the stations go)

- `NEWS: CONTINENT DOWNGRADED TO "LARGE ISLAND".` (chapter start)
- `NEWS: WORLD GOVERNMENTS VOTE 97 TO 0 TO PANIC.`
- `NEWS: MOUNTAIN RANGE EATEN. SKIING CANCELLED.` (mountains eaten)
- `NEWS: ALL THREE NOW VISIBLE FROM THE MOON.`
- `NEWS: SCIENTISTS URGE CALM, BOARD ROCKET.`
- `NEWS: WEATHER CANCELLED UNTIL FURTHER NOTICE.`
- `NEWS: THIS STATION NOW BROADCASTS FROM A BOAT.`
- `NEWS: TWO MONSTERS REMAIN. OFFICIALS CALL IT PROGRESS.` (a rival is killed)
- `NEWS: THIS IS OUR FINAL BULLETIN. GOOD LUCK, EVERYBODY.` (last line before the cut-scene)

**Goal toasts**

- Grow large enough to fight: `Big enough. Pick a rival. Either will do.`
- Knock a rival down: `Rival down. Charge the breath. Do not miss.`
- Kill one rival: `One rival dead. The Earth is now a two-seater.`

**Closing line:** `Two giants remain. The Earth is too small for either.`

**Failure line:** `You were the one left behind. In several pieces.`

---

## 12 · SOLAR FEAST

Stage 4. The solar system. The rival's cosmic form. Ends with eating the Sun (cut-scene 5).

From here there is no narrator and no radio. All text is silent-film intertitles: centred, white on black, a thin border, held for about two seconds, with a single soft piano note if any sound at all.

**Title card:** `SOLAR FEAST` · **Subtitle:** `The Sun is just big enough.`

**Opening captions**

1. `THE SOLAR SYSTEM · NO FIXED DATE`
2. `Out here there is no air, no sound and no newsreel.`
3. `Only a row of planets, and something bright for dessert.`

**Tip**

1. `Eat small worlds first: moons, then rock, then gas.`
2. `Your rival is feeding too. Reach the Sun before it does.`

**Ambient lines** (intertitles)

- `In which a moon is mistaken for an appetizer.` (first moon eaten)
- `The red planet. Dry, but filling.` (a rocky planet eaten)
- `An asteroid belt, served loose.`
- `Meanwhile, the rival helps itself to a comet.` (the rival eats)
- `The ringed giant is eaten, rings first.` (a gas giant eaten)
- `The gas giant proves to be mostly gas.`
- `"Too big," thinks our hero. "For now."` (the rival is still larger)
- `Silence. There has been silence all along.`
- `The Sun watches. The Sun is next.` (last planet eaten)

**Goal toasts**

- Eat the planets: `Planets eaten. Their orbits are now for rent.`
- Grow large enough for the Sun: `Big enough for the Sun. Mind your tongue.`
- Eat the Sun: `The Sun is eaten. It is dark, and you are not.`

**Closing line:** `The Sun set once more, permanently.`

**Failure line:** `Eaten in orbit. The planets carry on without you.`

---

## 13 · EVENT HORIZON

Stage 5. The cosmos. The last cosmic rival. Ends with the supernova, the black hole, the black screen and the credits (cut-scenes 6 and 7).

**Title card:** `EVENT HORIZON` · **Subtitle:** `Eat everything.`

**Opening captions**

1. `THE COSMOS · LATER THAN IT HAS EVER BEEN`
2. `Two appetites remain in all of creation.`
3. `Creation is not large enough for both.`
4. `It is barely large enough for one.`

**Tip**

1. `Eat stars and galaxies to outgrow the last rival.`
2. `Then eat the rival. Then eat whatever is left.`

**Ambient lines** (intertitles)

- `A galaxy, swallowed like an oyster.` (first galaxy eaten)
- `A nebula: light, airy, slightly sweet.`
- `The rival approaches. It has eaten well.` (the rival closes in)
- `"After you," says nobody.`
- `Our hero pauses. There is less to eat than before.` (half the cosmos eaten)
- `The last rival is eaten. It was a good rival.` (the rival eaten)
- `The stars go out, one mouthful at a time.`
- `Intermission is cancelled. So is everything else.`
- `Nothing is left. Our hero is still hungry.` (last line before the ending)

**Goal toasts**

- Eat the last rival: `Last rival eaten. You are now the whole food chain.`
- Eat the universe: `Universe eaten. Nothing left on the plate.`
- Final size: `Too big for the universe. Something has to give.`

**Closing line:** `It ate everything. Then there was only it.`

**Failure line:** `Eaten by the last rival. It finishes the universe alone.`

---

# Cut-scenes

Shot lists for `g.cine.play`. Times are seconds and are a guide. "Card" is a `card` action (title, then subtitle); every other line of text is a `caption`. All scenes are letterboxed and can be skipped.

## Cut-scene 1 · The Proto FERROX reveal

Chapter 6, when the last base goal is met (the chapter goes on afterwards: see the retreat). Dusk, smoke, burning fuel.

| # | Time | Picture | Sound | Text |
|---|---|---|---|---|
| 1 | 3.5 | Wide and low across the wrecked base, past burning fuel tanks, to the one building still standing: Hangar 9. | The klaxon winds down and stops. Fire crackle. | `Fort Calder had one building left.` |
| 2 | 3.0 | Close on the hangar doors. A clunk. A line of light opens down the seam. The doors grind apart. | Heavy bolts, motors straining. | `Hangar 9 was never on the map.` |
| 3 | 4.0 | Inside, low angle. A foot the size of a truck steps out; the ground jumps. Tilt up bare frame, cables, plates that do not match. | Servo whine. One footfall, with shake. | `PROJECT FERROX · PROTOTYPE · NOT FOR PUBLIC DISPLAY` |
| 4 | 2.5 | Close on the head. One eye flickers, then burns red. The other socket is dark, a wire hanging from it. | A relay clicks. A rising hum. Flash on the eye. | `It had one working eye. It only needed one.` |
| 5 | 4.0 | From behind the hero: the creature in the foreground, the machine towering over it. It roars. Ring and shake. | Robot roar. Haptic. | Card: `PROTO FERROX` · `unfinished · unpainted · bigger than you` |
| 6 | 3.0 | Close on the hero, looking up. It takes one step back. | The roar echoes off the hills. | `For the first time, the creature looked up.` |
| 7 | 3.0 | The machine takes its second step and flattens what is left of a barracks without noticing. | Crunch. Servo whine. | `The army had built a bigger monster. In a shed.` |

Play resumes with the goal `Retreat to the sea`; cut-scene 2 follows when the hero reaches deep water.

## Cut-scene 2 · Retreat to the sea

End of chapter 6, and the bridge into chapter 7 (which opens with the hero rising from that sea). As built, shots 1 and 2 are played by the player (the retreat goal); the scene itself is shots 3 to 5: the hero wades out under its own legs, the view turns back to the machine standing on the shore, then a close shot of it.

| # | Time | Picture | Sound | Text |
|---|---|---|---|---|
| 1 | 3.0 | The hero turns and runs. Tracking shot through the wreckage toward the coast; the machine follows in the background, slower, in a straight line. | Two sets of footfalls, one much heavier. | `Our creature made a sensible decision.` |
| 2 | 3.0 | From the shore, looking back. The red eye sweeps the smoke like a searchlight. | Rifle fire, far off and pointless. | Card: `RETREAT TO THE SEA` · `it cannot follow you down` |
| 3 | 3.5 | At the waterline. The hero wades in to the chest, then dives. A ring of foam closes over it. | Surf, then one big splash. | `The sea had made it. The sea would hide it.` |
| 4 | 3.0 | Underwater. The hero's shape sinks into blue-black. Bubbles rise. Red light sweeps the surface overhead. | Everything muffled. A slow heartbeat. | `Above, the machine waited. Machines are patient.` |
| 5 | 2.5 | The surface. The machine stands knee-deep, steaming, eye turning. Fade to black. | Wind. A servo ticks. | `So are trenches.` |

Then the CHAPTER COMPLETE card.

## Cut-scene 3 · The atomic kill, and the birth of GORMAUL and SKRITCH

End of chapter 8, when a downed FERROX is hit by a fully charged atomic breath.

**Part one: the kill**

| # | Time | Picture | Sound | Text |
|---|---|---|---|---|
| 1 | 2.5 | Slow motion. FERROX on its back in the harbor, sparking. The hero stands over it; its throat begins to glow. | The fight drops away to a low hum. | `The machine was down. The creature took a breath.` |
| 2 | 3.0 | Close on the hero's jaws. The glow climbs from blue to white. | A rising whine, held too long. | `A long one.` |
| 3 | 3.0 | The beam strikes the chest plate. Plating peels back like foil. Flash. | The beam. Metal screaming. | `FERROX: CORE BREACH. THIS UNIT REGRETS THE ERROR.` |
| 4 | 2.0 | Close on the red eye. It flickers. It goes dark mid-count. | A data chirp, cut off. | `FERROX: SHUTDOWN IN 3. 2.` |
| 5 | 4.0 | Wide on the harbor. White-out. A column of fire; a shock ring rolls across the water and into the city. Shake, haptic. | One second of silence, then the boom. | `Its reactor had the last word.` |

**Part two: the fallout**

| # | Time | Picture | Sound | Text |
|---|---|---|---|---|
| 6 | 3.5 | High over the city. The cloud leans inland. Pale ash begins to fall on the rooftops. | Wind. A distant siren, giving up. | `The cloud drifted inland, as clouds do.` |
| 7 | 3.0 | The zoo. Empty paths, a bent sign. Ash drifts into the ape house. An ape looks up and catches some on its palm. | Quiet. One bird. | `At the city zoo, an ape looked up.` |
| 8 | 3.5 | The ape grows. Bars bend, the roof lifts, the enclosure bursts. Ring and flash. It roars. | Growth sound, steel, the roar. | Card: `GORMAUL` · `the zoo's best-fed exhibit` |
| 9 | 3.0 | A storm drain. Glowing run-off trickles down into the dark. A rat drinks. | Dripping. Small claws. | `Under the streets, a rat had a drink.` |
| 10 | 3.5 | A street. Manhole covers pop one after another toward the camera. The road bulges, then splits. SKRITCH climbs out. | Clangs, coming closer. A shriek. | Card: `SKRITCH` · `it came up through the plumbing` |
| 11 | 4.0 | Wide, the harbor glowing behind. Three shapes: the hero in the water, GORMAUL on a tower, SKRITCH on the rubble. They look at each other. | Three roars, one after another. | `One monster had been a problem.` then `Three was an ecosystem.` |
| 12 | 2.5 | Fade to black. | The wind. | `The army's report ran to one word. It was not printed.` |

Then the CHAPTER COMPLETE card.

## Cut-scene 4 · Stepping off the Earth

End of chapter 11, after one rival is killed.

| # | Time | Picture | Sound | Text |
|---|---|---|---|---|
| 1 | 3.5 | The curve of the Earth. The hero stands on it like a ball. Far around the horizon, the last rival. | Thin, high wind. | `Two giants stood on one small world.` |
| 2 | 3.0 | Close on the hero. It looks down: bare continents, coastlines with bites out of them. It looks up at the stars. | The wind fades. | `There was nothing left on the plate.` |
| 3 | 3.0 | Across the line between day and night, the rival looks up too. | A low note. | `The other one had the same idea.` |
| 4 | 4.0 | Slow motion. The hero crouches; the crust cracks under it. It pushes off. The whole planet dips and swings back. Ring. | A deep crack, then nothing. | `It pushed off. The Earth wobbled and kept the dent.` |
| 5 | 3.5 | From space. Two figures rise from the Earth on separate arcs. The planet shrinks behind them, bitten and scuffed. | The sound thins out to silence. | `Behind them, the Earth: used, slightly.` |
| 6 | 4.0 | Looking outward. The planets strung in a line, the Sun small and very bright at the end of it. | Silence. | Card: `ACT VI · COSMIC` · `no air · no sound · no newsreel` |
| 7 | 2.5 | Black. The first intertitle, white on black, with its border. | One soft piano note. | `From here on there is no sound. Read carefully.` |

## Cut-scene 5 · Eating the Sun

End of chapter 12. Silent. All text is intertitles, cut in between the shots.

| # | Time | Picture | Sound | Text |
|---|---|---|---|---|
| 1 | 3.0 | The hero drifts among crumbs: rings without a planet, a moon with a bite out of it. | None. | `The planets are finished. Our hero is not.` |
| 2 | 3.0 | Far off, the cosmic rival turns toward us. It is larger, and it glows. | None. | `The rival has grown too. It has grown more.` |
| 3 | 3.5 | The hero turns to the Sun. The Sun fills the frame; the hero is a small dark shape against it. | A faint rumble, felt not heard (haptic). | `One thing is left on the table. It is on fire.` |
| 4 | 4.0 | The approach. Flares lick out. The jaws open wider than they should be able to. Flash. | Haptic builds. | `Do not try this. You have been told.` |
| 5 | 4.0 | Slow motion. The first bite: a third of the Sun is gone and the picture dims by a third. The second bite. The third. | A thud on each bite (haptic only). | `Three bites. Our hero has manners.` |
| 6 | 3.0 | Darkness. Then a light inside the hero: star-specks across the hide, slow veins of nebula color. Ring and flash. | A single rising tone, the first sound. | `It is dark now. Except for one of us.` |
| 7 | 3.5 | The hero swells past where the orbits were. The rival, lit by the hero's glow, stops. | The tone holds. | Card: `DEEPMAW` · `now the brightest thing there is` |
| 8 | 2.5 | The hero turns toward the rival. Cut to black. | The tone stops. | `The rival reconsiders. It is too late for that.` |

Then the CHAPTER COMPLETE card.

## Cut-scene 6 · Supernova, black hole, black screen

End of chapter 13, after the last rival and the universe are eaten. Silent until shot 6.

| # | Time | Picture | Sound | Text |
|---|---|---|---|---|
| 1 | 4.0 | Empty space. No stars. Only the hero, vast and glowing, alone in the frame. | None. | `Everything has been eaten. Our hero looks for more.` |
| 2 | 3.0 | The hero looks left. Looks right. Looks at its own tail. | None. | `There is no more.` |
| 3 | 3.5 | The glow inside it climbs. White cracks spread along the hide. It begins to shake. | A faint hum (haptic). | `A universe is a heavy meal.` |
| 4 | 3.0 | It throws back its head and roars without sound. Light pours out of its jaws. | Haptic, rising. | `It does not sit well.` |
| 5 | 2.5 | Everything stops. One held frame, perfectly still. | None. | `Oh.` |
| 6 | 4.0 | The supernova. White-out, then a shell of color racing outward. Rings, shake, full haptic. | The only loud sound in the act: the boom. | No text. |
| 7 | 4.0 | The shell slows. It stops. It hangs. Then it starts to fall back the way it came. | The boom runs backward into a drone. | `What goes out must come back.` |
| 8 | 4.0 | Everything falls to a point. A black disc with a thin bright ring. The light around it bends. | The drone, very low. | `Still hungry.` |
| 9 | 5.0 | The black hole feeds: the last light, the wreck of the shell, then the letterbox bars and the caption bar themselves stretch and are pulled in. The caption is eaten mid-word. | The drone deepens. | `It eats the light. It eats the dark. It eats this ca` |
| 10 | 3.0 | The bright ring thins to a hair and winks out. Black screen. Hold. | Silence. | No text. |
| 11 | 3.5 | Black. One line, small and white, the first line of the story. | A film projector running off the end of the reel. | `The test was a success, they said.` |

Hold on black for two seconds, then the credits.

## Cut-scene 7 · The credits roll

White text on black, rolling upward at reading speed over a low drone that slowly resolves into the newsreel march, played once and not quite in tune. No real names appear anywhere. Any button returns to the menu after the last line.

Each line below is one line on screen.

`DEEPMAW`

`a monster picture in thirteen reels`

&nbsp;

`THE CAST`

`DEEPMAW · the Spawn of the Trench`

`FERROX · the Machine`

`GORMAUL · the Ape from the Zoo`

`SKRITCH · the Rat from the Sewer`

&nbsp;

`AND INTRODUCING`

`PROTO FERROX · one eye, no paint, two fists`

&nbsp;

`WITH`

`The Crabs of the Shallows`

`A Dog Named Biscuit`

`The City Police, Night Shift`

`The Staff and Patients of St. Mercy`

`The Garrison of Fort Calder`

`Hangar 9, as itself`

`The Fishing Fleet, briefly`

`The Sun, in its final appearance`

`The Universe, in its final appearance`

&nbsp;

`NARRATED BY`

`The Newsreel Man, until the air ran out`

&nbsp;

`FILMED ON LOCATION IN`

`The Pacific · The Beach · Downtown`

`St. Mercy · Fort Calder · The Harbor`

`The Isles · The Earth · The Solar System`

`Everything Else`

&nbsp;

`SPECIAL EFFECTS`

`One atomic device, used once`

`One reactor, used once`

`One Sun, used once`

&nbsp;

`CATERING`

`The City · The Islands · The Planets · The Stars`

&nbsp;

`STUNTS`

`All swallowing was performed by the cast.`

&nbsp;

`THE MANAGEMENT WISHES TO STATE`

`No crabs were spared in the making of this picture.`

`Any resemblance to real monsters is a coincidence.`

`The universe will not be rebuilt.`

`Patrons are asked to leave quietly. There is no lobby.`

&nbsp;

`THE END`

`of everything`

&nbsp;

After the last line, hold on black. A single speck of light appears in the middle of the screen. One more caption, the chapter 1 subtitle turned around:

`Something new is in the dark.`

Then:

`THANK YOU FOR FEEDING THE MONSTER`

`Press any button to return to the menu.`
