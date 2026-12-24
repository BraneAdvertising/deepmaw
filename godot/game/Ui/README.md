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
- Sound needs audio buses named Music, Effects, Voices.
- The interface grows with the window through `Window.ContentScaleFactor`; the 3D picture is not touched by it (stretch mode has to stay "disabled").
- `TitleScreen.Story`: set it and the title screen shows Story.
- By hand: `$GODOT --path godot demo/ui.tscn` (F1 a big monster, F2 the other HUD). Checks: `--headless ... demo/ui.tscn -- --test`. Pictures: `... -- --shots=DIR --size=1920x1080 [--only=title,setup]`.
