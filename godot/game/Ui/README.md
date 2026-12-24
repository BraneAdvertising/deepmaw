# The interface

One scene, `ui/Ui.tscn` (UiRoot). In the game:

```csharp
var ui = GD.Load<PackedScene>("res://ui/Ui.tscn").Instantiate<UiRoot>(); AddChild(ui);
ui.Start += setup => { /* build the match */ ui.ShowPlay(); };
ui.Restarted += ...; ui.ToTitle += ...;          // Quit closes the program by itself
var s = ui.Hud.S;                                // HudState: fill it in place, the HUD looks 15 times a second
s.HeightM = ...; s.Rivals ...; s.Powers ...;     // ui.Hud can be exchanged by the setting "hud": ask for ui.Hud every time
ui.Hud.Coach.Did.Walked += ...;                  // Walked (in body lengths), Turned (radians), Eaten, Bites
ui.Say("Officer", "It is in the harbour.", 4); ui.ShowEnd(new EndResult { ... });
```

- `UiSettings`: every setting as a static value, saved in `user://settings.cfg`. `UiSettings.Changed` names what changed: quality, window, monitor, cap, fov, text, fps, sound, subtitles, look, vibration, units, colours, shake, motion, gore, hud, keys, device.
- `UiSettings.Actions` is the table of input actions. An action the project already has keeps its gamepad and mouse events; only its key is set.
- The audio buses Music, Effects and Voices are in `game/buses.tres`; every sound goes to one of them.
- The interface grows with the window through `Window.ContentScaleFactor`; the 3D picture is not touched by it (stretch mode has to stay "disabled").
- `TitleScreen.Story` (starts a chapter by its id): the title shows Story when it is set and a chapter of `core/Progress/StoryMap` is `Ready`. The page lists all thirteen; what is done and the difficulty are in the player's save (`Progress.Keep`).
- `TitleScreen.Together`: the page to host, to join a match found in the house, or to join an address.
- By hand: `$GODOT --path godot demo/ui.tscn` (F1 a big monster, F2 the other HUD). Checks: `--headless ... demo/ui.tscn -- --test`. Pictures: `... -- --shots=DIR --size=1920x1080 [--only=title,setup]`.

## Joined to the game

`game/start.tscn` (GameLink.cs) is the main scene: title, set-up, `game/main.tscn`, pause, end. With --shot, --bot, --r, --mode, --walk or --play it starts straight in the match; --hud shows the HUD on a --shot picture.
- The set-up screen fills a `MatchSetup` (core/Sim): the rules of the modes (`Rules`), hour, weather. The World gets it at the start.
- GameLink reads the running match from `World.Match` (core/Modes), the powers from `Monster.Powers`, health from `Monster.Health` and `Downed`, the news from the events. Words.cs holds every sentence said about them.
- The frenzy (`core/Sim/Frenzy.cs`) belongs to the player's monster only: x2 to x10 and the score. `Frenzy.Points` is the one scale of the score. Records are in the player's save.
- Marks over the world: `HudState.Marks`, new for every picture. A prize or a bounty has a sign in the view and an arrow at the edge outside it, a rival only the arrow; one that hides (`Mind.Hidden`) has none.
- Action names are those of `game/Input/Controls.cs`; the keys are those of the web version. `UiSettings.Bind()` runs once after Controls has added its actions. Buttons on the screen are read from the input map.
- Survival: `game/Modes/SurvivalGame.cs` runs core/Modes/Survival and draws it; GameLink starts it in place of Main. `HudState.Foot` turns the HUD into that of a person. Picture: `shot.sh out.png --hud --mode=survival --after=118 --skill=0.1`.
- Online: GameLink starts `game/Net/OnlineGame.cs` and shows the title until the own monster is there. `UiRoot.Live`: the menu opens and the match goes on. For tests: `--meet=host | address`, `--leave=seconds`, `--uishot=x --after=8` (without a screen it prints a line MEET).
- Living title: `TitleStage.cs`, built a piece a picture behind the still one. `Ahead.cs` loads the models of the chosen monsters while the player is in the menus. The player's own way as a test: `--uishot=file.png --choose=duel`.
- Keys and buttons are drawn by `Glyph.cs`; `UiSettings.Label(id)` says what to draw, `PadOf` / `SetPad` change the gamepad. Ask `UiSettings.Held(id)` instead of `Input.IsActionPressed` for what may be switched on by one press.
- Before anything flashes ask `UiSettings.Flashing`; shaking is multiplied by `UiSettings.Shake`.
- The story: `TitleScreen.Story` starts `game/Story/StoryGame.cs`; `EndResult.Buttons` gives an end screen buttons of its own.
- Title monsters: all four, full grown, one after the other every 20 s; `--monster=ferrox` holds one for a picture.
- Small map: `MapView.cs`. From about 100 m of height it leaves the town's plan and follows the hero over the islands (`HudState.MapX/MapY/MapZoom`, `Lands`).
- Online: `PartyScreen.cs` draws lobby and result from `net.Rules.Party`; `GameLink.Party()` fills it. `net.OwnPages` is false, so the net's own pages stay hidden. Two programs by themselves: `--auto` with `--meet`, `--party=`, `--players=`, `--length=`, `--wait=`, `--rounds=`.
- `GameLink.Cover()`: the "Loading" sheet while a match is drawn beforehand. A full-screen Control needs `SetAnchorsAndOffsetsPreset`; `SetAnchorsPreset` alone leaves it at size zero.
- HUD and menus: `UiRoot` hides the HUD behind the menu. Whoever sets `ui.Hud.Visible` every frame must ask `ui.Pause.Visible` too.
- Every length on screen goes through `UiSettings.Length(m)` (metric or imperial).
- `Tour.cs`: `--tour=DIR [--pad] [--only=settings,howto,story,duel,feast,free,survival,together] [--look=s] [--tell]` plays title, settings, every mode and back with made-up key or pad events, prints `TOUR ok` / `TOUR FLAW` and stores pictures. The player's settings and save are not touched. One game takes 6 to 9 GB with the software card: run one at a time.
- Signs: `core/Play/Lead.cs`. In a match `GameLink` shows "Food" (green) when the mass has grown by less than 10 % in 20 s and nothing else is asked for; it goes when the place is reached. In the story `StoryGame.Sign()` shows the nearest thing an open goal counts, and food when only growing is left. The coach explains both.
- Credits: `CreditsPage.cs` shows `assets/credits.json`. After a change of LICENSES.md or docs/PORT_SOUND.md run `python3 -I tools/port/credits.py` (game.sh does it too; `godot/test` fails while a source is missing).
- `Subtitles.Below`: a spoken line stands beside the list of goals when that reaches down to it.
- On-screen keyboard: `Letters.For(field, screen, address)` behind a LineEdit; A on the field opens it, with the gamepad only.
- Size: "Size of text" is Auto unless chosen. Auto is a step larger on a screen held in the hands (`UiSettings.Handheld`: under 15 cm high, or SteamDeck=1). Try it with `SteamDeck=1`.
- `Ahead.cs` never has more than two files on their way: with a load on every thread of the engine the title froze for good. Do not ask for many files at once with `LoadThreadedRequest` anywhere. `tools/port/title_check.sh` looks for it in the package.
