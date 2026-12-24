# Content survey: draft answers

From the code and pictures on 2026-12-24. The real form is only visible after signing up, so its exact questions are **not known here**; these are facts sorted by the three parts Valve names: General Content, Mature Content, Generative AI ([survey page](https://partner.steamgames.com/doc/gettingstarted/contentsurvey), opened today). Valve: "honest and accurate disclosures", also for content in the files that players cannot reach.

## Decide first: children are in the crowd

8 of 100 people in the streets are child figures (`godot/game/Street/PeopleSet.cs`, `Of()`: "two in twenty-five are children"). The rules treat every person alike as food (`core/Street/Crowd.cs` has no exception), so **children can be eaten.** Nothing in the code or the texts points this out to the player.
This may raise the rating, bring refusal in some countries, and be the first thing a critic shows. Recommendation: take the child figures out before the survey is answered (a small change in `PeopleSet.Of`, plus the far figure 11 and umbrellas). Until then the answer must say it.

## 1. General content and violence

| Topic | Answer | Where |
|---|---|---|
| Violence against people | **Yes, constant.** The player's monster eats people whole: walkers, police, soldiers, hospital staff and patients | story goals such as "Eat people", "Eat patients", "Eat police officers" |
| Violence against children | **Yes, as things stand** (see above) | |
| Violence against animals | **Yes.** Crabs, sea animals, dogs, hares | chapter 2: "Eat a dog" |
| Violence between monsters | **Yes.** Biting, tearing off body parts, swallowing whole | `core/Combat` |
| Blood and gore | **Some.** Dark red drops and mist from wounds, red lumps of flesh, bite wounds. "Gore: Off" takes away the blood spray and draws the flesh differently (not looked at); the lumps still fly. Default is "Soft" | `game/Fx/Fx.cs`, `DebrisView.cs` |
| Human remains | Not found: people disappear in the mouth. Look at it once more in the final build | |
| Attack on a hospital | **Yes,** chapter 4, "Empty the hospital" | |
| Nuclear weapons | **Yes.** A 1954 test in the Pacific as a black and white newsreel with a joking narrator; atomic blasts as an attack. Real tests in that place and year harmed real people: decide whether the tone is right | `core/Story/Scenes.cs` |
| Guns | Used by police and soldiers against the player | |
| Fear | Survival: a person hunted by monsters | |
| Flashing light | **Yes.** Blasts, lightning, police lights. "Flashing: Off" weakens most of it. Never checked medically: no promise of safety | `UiSettings.Flashing` |
| Sex, nudity, drugs, alcohol, gambling, strong language | Not found by a word search of the story and street code. Read all texts once before signing | |
| Purchases, advertising | None found | |
| Online contact | Players see each other's typed name. No chat found. A guest needs the host's internet address, so players learn each other's address | `game/Net` |
| Collected data | No web address found in the game's code. It asks the player's own router for a port and the outside address when hosting | `game/Net/Door.cs` |

## 2. Mature content: text for the page

> The player is a giant monster that eats people and animals, including police, soldiers and hospital patients. Monsters bite pieces out of each other, with some blood; blood spray can be switched off. The game shows atomic explosions and flashing light.

**If the children stay, add:** "Some of the people in the streets are children." The survey answer must say it in any case.

Expect a rating for teenagers or older; which one is decided by the form, not by us. Finishing the general part creates ratings for several regions. Germany: [without a valid rating the game is not shown there](https://partner.steamgames.com/doc/gettingstarted/contentsurvey/germany).

## 3. Content made with AI

**Is AI-made content in the game? Yes.** Valve's part covers what ships and is "consumed by players", "such as artwork, sound, narrative, localization". Mere help with programming is "not the focus", but here the code also draws and sounds.

| Part | What the repository shows | Answer |
|---|---|---|
| Program code | written by AI sessions (`docs/AI_LOG.md`, `AGENTS.md`) | say it, although not the focus |
| Buildings, streets, effects, icons, GORMAUL, other models | made by code or tools that AI sessions wrote; surfaces partly from free photographs | **pre-generated: yes** |
| "New music" (off by default), synthesised sounds | written and synthesised by AI-written tools (`docs/PORT_SOUND.md`) | **pre-generated: yes** |
| Voices, 15 files | `docs/VOICE_LINES.md`: "Use a Japanese voice in the generator" | probably AI speech: **[OWNER: service, plan, date]** |
| DEEPMAW, FERROX, SKRITCH | delivered by the owner; the files name "Littoral / kaiju forge" | **[OWNER: what is it?]** |
| 6 pieces of music, 63 effects | no source in any file | **[OWNER: from where, AI or not?]** |
| Story, texts, Japanese lines | who wrote them is not written down | **[OWNER]**; if an AI helped, it counts as narrative and localization |
| Free sounds, sea animals, photographs | by named people, listed in `godot/LICENSES.md` | not AI as far as known |
| While the game runs | no AI service is called; computer rivals are ordinary rules | **live-generated: no** |

**Draft for the form (complete the brackets, delete what is not true):**

> Pre-generated content: yes. The game was programmed with the help of an AI assistant, directed by [OWNER]. Buildings, visual effects, interface icons, one monster model, synthesised sounds and an optional soundtrack were produced by program code written this way. The Japanese voices were [made with SERVICE / spoken by NAME]. The other monster models were [HOW]. The story and texts were [HOW]. The default music and sound effects come from [SOURCE]. Photographed surfaces, sea animals and many sounds are free works by people named in the credits.
> Live-generated content: none.

Do not file this with open brackets. By the [same page](https://partner.steamgames.com/doc/gettingstarted/contentsurvey) the developer promises that the game holds no "illegal or infringing content", and after approval some answers can only be changed through Steam Support.
