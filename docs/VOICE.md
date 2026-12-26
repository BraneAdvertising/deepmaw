# Voice and text between players: the plan

State (online lane, 2026-12-26): works between three real programs with a made tone and typed text (net_pages.js `talk`). Built: core/Net/VoiceNet.cs (who hears whom, limits, buffer, text), game/Net/VoiceLine.cs (microphone, codec, loudspeakers, lines, who speaks), settings Sound: Voice and text online, Microphone, Friends' voices; key V or the cross to the left to talk; the host chooses whether the monster's player hears people (`PartySetup.Deaf`). Sound of the voices, radio and ring-in: the sound lane's SoundSpeech (game/Audio), fed by VoiceLine. **For the Mac package:** NSMicrophoneUsageDescription (for example "To talk with your friends in a match.") and, with the hardened runtime, the entitlement com.apple.security.device.audio-input. **Not there yet:** buttons for mute and volume of one friend (`VoiceLine.Mute`, `Loud`), a gamepad wheel for the phrases (`Phrases`, `Phrase`). **Since then (interface lane, 2026-12-26):** settings part Voice, signs over whoever speaks, mute and loudness for each friend (lobby and menu), lines and typed field, wheel of phrases (hold B or the right of the cross), "Plain voices"; whoever plays a monster gets no sign and no name of the people (net_pages.js `signs`). **Never tried:** a real microphone, a real ear, and what a Mac needs to allow the microphone (a line in the package, build lane).

**Codec.** Opus through Concentus 2.2.x (NuGet): Opus written in plain C#, one file of 398 KB, the same on Windows, Mac and Linux, no native part to sign or load. Licence read in the package: BSD, three clauses; its text goes into our credits. The Godot extensions found (TwoVoip, LiveKit) bring native files for each system, and for TwoVoip one page says MIT and another AGPL. Mono, 24 kbit/s, pieces of 20 ms. Measured here (2.1 GHz): 0.8 ms to code and 0.25 ms to read a piece of 20 ms, single pieces up to 16 ms: coding goes to a thread of its own.

**The way.** Microphone, codec, host, everybody who may hear it. The host decides who may hear whom and sends a piece to nobody else, so nobody can listen in with a changed game. Own unreliable channel; a lost piece is never sent again, the codec bridges it. Each listener keeps a buffer that grows and shrinks with the line (40 to 160 ms). Aim: under 200 ms from mouth to ear on a good line. Limits: 60 pieces a second for each seat, 160 bytes a piece; whatever is above that is thrown away. Upload of the host with four talking at once: about 12 streams of 24 kbit/s, near 300 kbit/s plus packet heads.

**Who hears whom.**
| | near | far |
|---|---|---|
| monsters among each other, every mode | voice from its place | nothing |
| people of one team | voice from its place | radio |
| people and a player's monster | voice from its place, both ways (the host can switch that off) | nothing |
- Reach between monsters: 60 times the size of the larger one (R), at least 40 m; the voice gets quieter by the distance measured in that size. Two giants two miles apart hear each other from R 54 m on.
- People: clear up to 18 m, gone at 30 m. Radio begins at 28 m and ends at 22 m, so it does not flip to and fro. Coming near, the plain voice is there before the radio fades: no gap.
- Under water and behind a house the voice is muffled.
- **Swallowed or out (proposal):** for two seconds the voice comes muffled out of the monster; after that those who are out talk among themselves, and nobody alive hears them (they do hear the living whom they watch). Fun, and nobody can give away where somebody hides. In the lobby and on the last page everybody hears everybody.

**Switches.** Microphone off until the player turns it on; push to talk, open microphone as a choice; a sign over whoever speaks and at the edge of the screen; volume and mute for each player; one switch for everything. Nothing is recorded or stored, by anybody.

**Text.** Enter opens a line, Tab changes between all and team; 120 letters, five lines in ten seconds at most; lines fade after 8 s, the last 20 on demand. In the Maker Enter and T belong to the things, so there, and on pages with a lit button, it is Y. Gamepad: a wheel of eight phrases (Here! Help! Wait. Get on. Look out! Yes. No. Thanks!). Team lines go only to the team.

**Who builds what.** Online lane: core/Net/VoiceNet.cs (rules of hearing, limits, buffer), text, microphone and playing, tests. Audio lane: radio filter (300 to 3400 Hz, squeezed, crackle that grows with distance, click at start and end), ring-in, muffling. UI lane: settings page, signs, text line.

**Tests.** Recorded or made speech instead of a microphone: who gets which piece in every row of the table, delay and gaps at 30 ms and at 150 ms with 3 % loss, flooding, four at once, the price of coding. A real microphone and real ears are for the owner.

**Measured** (net_test `voices`, four players, one of them the monster, codec and sound card not counted): 15 to 20 ms each way: 103 ms from mouth to ear, 19 of 20 pieces within 120 ms; 75 to 105 ms each way with 3 % loss: 170 ms, 19 of 20 within 270 ms, 5.2 % gaps (from guest to guest it crosses two lines).
