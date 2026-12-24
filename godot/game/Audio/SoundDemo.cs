using System;
using System.Collections.Generic;
using System.Text;
using Deepmaw.Core;
using Deepmaw.Core.Sound;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>The scene of the sound lane: a quiet beach, and sixteen moments one after the other (or one: -- --moment=3). Keys 1 to 8 start a moment, 0 the beach. --again: the sound is taken down and set up a second time first, as in a second match.
/// tools/port/sound/samples.sh plays them through Godot's film writer into docs/art/port/sound_*.ogg and prints what was counted.</summary>
public partial class SoundDemo : Node3D
{
    World world; Monster hero, rival; SoundView sound; Label text; float t = 1e9f, length; int moment = -1; bool alone; readonly Rng rng = new(5); float shoreX, shoreZ; int started0, most; float next, next2; Node3D box;
    static readonly (string name, float seconds)[] Moments =
    {
        ("beach", 14), ("steps", 17), ("ground", 17), ("roars", 20), ("ray", 18), ("fight", 20), ("collapse", 13), ("under", 14), ("giants", 28), ("dive", 16), ("storm", 18), ("siege", 18), ("voices", 63), ("feet", 47), ("tour", 60), ("score", 58),
    };
    static readonly string[] Says =
    {
        "A hatchling of 20 cm on the beach: surf, gulls, wind, the small score", "The same feet at R 0.4, 2, 8, 20 and 60: the bigger, the deeper", "R 6 on sand, grass, street and in shallow water, eight steps each", "DEEPMAW, GORMAUL, SKRITCH, FERROX at R 3, then at R 40",
        "Ten seconds of the heat ray on houses, sirens beside it", "Calm, hunted, a fight, a boss: the score follows", "A tower gives way and falls", "The same roar in the air and under water",
        "Roar and steps at R 8, 40, 120 and 500: longer and deeper", "R 6 dives, calls under water, rises and leaps out", "Storm at the shore: rain, wind, surf, thunder near and far", "Police, tanks, helicopters and a jet against R 20",
        "DEEPMAW, FERROX, GORMAUL, SKRITCH at R 6: calm, hunting, hurt, dying, triumphant", "The same four at R 3 on grass, sand, street, in shallow water, on a wet street and on rubble",
        "One minute: DEEPMAW, GORMAUL, SKRITCH, FERROX, each calm, hunting, hurt, triumphant, dying, then steps on sand, turf, street, wet street, water, rubble", "The new music: small and calm, hunted; big and in a fight; a giant's fight; victory",
    };
    public override void _Ready()
    {
        world = new World(new MatchSetup { Seed = 7, Hour = 16, StartR = 0.4f }); float th = 1, d = world.Island.CoastAt(th) - 14; hero = world.Add(new Monster(Species.Deepmaw, MathF.Cos(th) * d, MathF.Sin(th) * d, 0.4f) { IsPlayer = true }); rival = new Monster(Species.Gormaul, hero.X + 9, hero.Z, 3) { Id = 1 }; world.Monsters.Add(rival); shoreX = hero.X; shoreZ = hero.Z; rival.Alive = false;
        AddChild(new Camera3D { Current = true, Position = new Vector3(0, 2, 6) }); AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.05f, 0.07f, 0.09f) } });
        AddChild(sound = new SoundView(world, hero) { Hears = false }); if (Main.Arg("again") != null) { RemoveChild(sound); sound.QueueFree(); AddChild(sound = new SoundView(world, hero) { Hears = false }); } var layer = new CanvasLayer(); AddChild(layer); layer.AddChild(text = new Label { Position = new Vector2(40, 40) }); text.AddThemeFontSizeOverride("font_size", 26);
        alone = Main.Arg("moment") != null; Begin(alone ? (int)Main.ArgF("moment", 1) - 1 : 0);
    }
    public override void _UnhandledKeyInput(InputEvent e) { if (e is InputEventKey { Pressed: true, Echo: false } k && k.Keycode >= Key.Key1 && k.Keycode <= Key.Key8) { alone = true; Begin((int)(k.Keycode - Key.Key1)); } }
    void Begin(int m) { moment = m; t = 0; next = next2 = 0; length = Moments[m].seconds; started0 = sound.Started; most = 0; sound.Places.Stolen = 0; sound.Places.Refused = 0; text.Text = $"{m + 1}  {Says[m]}"; Size(m == 0 ? 0.2f : 6); rival.Alive = false; }
    void Size(float r) { hero.R = r; sound.Arm = 5 * r; }
    Vector3 At(float right, float ahead, float up = 1) => new Vector3(hero.X, hero.Y, hero.Z) + new Vector3(right, up, -ahead) * hero.R;

    public override void _Process(double delta)
    {
        float dt = (float)delta, was = t; t += dt; bool Now(float at) => was < at && t >= at; var A = sound.Around; sound.Hears = false; if (moment != 9) hero.In = default; world.Sea.Gale = moment == 10 ? Math.Clamp(t / 4, 0, 1) : 0; if (moment != 9 && hero.Depth > 1) { hero.X = hero.PrevX = shoreX; hero.Z = hero.PrevZ = shoreZ; } world.Step(); if (moment == 9) sound.Apply(world.Events); world.Events.Clear(); sound.Ear = new Vector3(hero.X, hero.Y + 1.6f * hero.R, hero.Z + 4.6f * hero.R);
        A.Town = 0; A.Street = 0; A.Danger = 0; A.Boss = false; A.Gale = 0; A.Rain = 0; if (moment is 4 or 5 or 6) { A.Town = 1; A.Street = moment == 6 ? 0.6f : 0.8f; }
        sound.Score.LayerDb = 0; if (moment >= 1 && moment != 5) sound.Score.Level = -60; else sound.Score.Level = -30;
        switch (moment)
        {
            case 0: if (t > next) { next = t + 0.42f; if (t % 6 < 3.5f) Foot(Ground.Sand); } if (Now(8)) Eat(); if (Now(8.8f)) Eat(); break;
            case 1: { float[] rs = { 0.4f, 2, 8, 20, 60 }; int i = Math.Min(4, (int)(t / 3.4f)); Size(rs[i]); if (t > next) { next = t + new[] { 0.42f, 0.55f, 0.85f, 1.1f, 1.6f }[i]; if (t % 3.4f < 3) Foot(Ground.Grass); } break; }
            case 2: { int i = Math.Min(3, (int)(t / 4.2f)); if (t > next) { next = t + 0.62f; if (t % 4.2f < 3.6f) Foot((Ground)new[] { 1, 0, 2, 3 }[i]); } break; }
            case 3: { int i = (int)(t / 2.5f); Size(i < 4 ? 3 : 40); if (i < 8 && Now(i * 2.5f + 0.1f)) { var s = new[] { Species.Deepmaw, Species.Gormaul, Species.Skritch, Species.Ferrox }[i % 4]; hero.Species = s; sound.Roar(hero); hero.Species = Species.Deepmaw; } break; }
            case 4:
                Size(20); sound.Siren(1, At(5, -1)); if (t > 6) sound.Siren(2, At(-7, 3), true); if (t > 3 && t < 13)
                {
                    sound.Ray(0, At(0, 1, 2), hero.R, 3); var p = At(6 * MathF.Sin(t * 0.8f), 7, 0.6f); if (t > next) { next = t + rng.Range(0.05f, 0.16f); sound.Rooms(p + new Vector3(rng.Range(-9, 9), rng.Range(0, 20), 0), 2 + (int)rng.Range(0, 9), rng.Next() < 0.35f); } if (t > next2) { next2 = t + rng.Range(1.6f, 3); sound.Collapse(p, 40 + (int)rng.Range(0, 80), true); sound.Scream(p, 0.8f); }
                } break;
            case 5:
                Size(8); A.Danger = t < 5 ? 0 : t < 10 ? 0.7f : 0.8f; A.Boss = t > 15; if (t > 10) { rival.Alive = true; rival.R = 8; rival.X = hero.X + 16; rival.Z = hero.Z - 6; if (t > next) { next = t + rng.Range(0.55f, 1.1f); var p = At(1.6f, 1.2f, 1.5f); float q = rng.Next(); sound.Blow(p, 8); if (q < 0.4f) sound.Hurt(rival); else if (q < 0.7f) sound.Tear(p, 8); if (q > 0.85f) sound.Roar(rng.Next() < 0.5f ? rival : hero); } if (t > next2) { next2 = t + 0.9f; Foot(Ground.Street); } } if (Now(19)) sound.Falls(rival); break;
            case 6: Size(20); if (Now(1)) sound.Collapse(At(1, 5, 2), 160, false); if (t is > 1.4f and < 5.5f && t > next) { next = t + rng.Range(0.07f, 0.3f); sound.Rooms(At(rng.Range(-1, 2), 5, rng.Range(0, 4)), 1 + (int)(t * 3), rng.Next() < 0.4f); } if (Now(3.2f)) sound.Collapse(At(1, 5, 1), 200, false); if (Now(5.5f)) sound.Collapse(At(1, 5, 0), 420, true); if (Now(6.1f)) sound.Collapse(At(-1, 6, 0), 150, true); if (t is > 5.5f and < 9 && t > next) { next = t + rng.Range(0.1f, 0.35f); sound.Rooms(At(rng.Range(-3, 3), 5, 0), 3, rng.Next() < 0.3f); } break;
            case 7: Size(6); if (t > 6) sound.Ear = new Vector3(hero.X, -9, hero.Z); if (Now(1) || Now(8)) { if (t > 6) { var y = hero.Y; hero.Y = -14; sound.Roar(hero); hero.Y = y; } else sound.Roar(hero); } if (Now(4) || Now(11.5f)) sound.Blow(sound.Ear.Value + new Vector3(6, -2, -8), 6); break;
            case 8: { float[] rs = { 8, 40, 120, 500 }; int i = Math.Min(3, (int)(t / 7)); float u = t - 7 * i; if (hero.R != rs[i]) Size(rs[i]); else { if (was - 7 * i < 0.2f && u >= 0.2f) sound.Roar(hero); if (u is > 4.4f and < 6.4f && t > next) { next = t + 1.1f + 0.15f * i; Foot(Ground.Grass); } } break; }
            case 9: { if (Now(0.01f)) { float a = 1, d = world.Island.CoastAt(a) + 160; hero.X = hero.PrevX = MathF.Cos(a) * d; hero.Z = hero.PrevZ = MathF.Sin(a) * d; hero.Y = hero.PrevY = -1; } sound.Hears = true; Size(6); hero.In.MoveX = 1; hero.In.Down = t is > 2 and < 8; hero.In.Jump = t is > 8 and < 13; if (Now(5.5f)) sound.Roar(hero); float up = hero.Hidden ? hero.Y + hero.R : MathF.Max(6, hero.Y + 1.6f * hero.R); sound.Ear = new Vector3(hero.X, up, hero.Z + 4.6f * hero.R); break; }
            case 10: A.Rain = Math.Clamp(t / 4, 0, 1); A.Gale = Math.Clamp(t / 4, 0, 1); if (Now(5)) sound.Thunder(0.6f, 0.95f); if (Now(9)) sound.Thunder(2, 0.5f); if (Now(13)) sound.Thunder(1.5f, 0.1f); break;
            case 11: Size(20); A.Danger = 0.8f; sound.Siren(1, At(5, 2)); if (t > 4) sound.Siren(2, At(-7, 4)); sound.Hold("heli", 1, -20, At(6 - 0.8f * t, 6, 5), 2, 0.94f, "Near"); sound.Engine(3, At(-3, 5, 0), 0.8f); if (Now(11)) sound.Jet(At(0, 8, 8)); if (t > next) { next = t + rng.Range(1.1f, 2.4f); float q = rng.Next(); var p = At(rng.Range(-4, 4), 7, 0.3f); if (q < 0.65f) sound.Gun(p); else sound.Missile(p); next2 = t + 0.6f; } if (t > next2) { next2 = 1e9f; sound.Apply(new List<SimEvent> { new(EventKind.Impact, hero.X, hero.Y + hero.R, hero.Z, 3.2f, 0, 0) }); } break;
            case 12: { Size(6); float[] from = { 0, 2.3f, 4.8f, 6.5f, 11.4f, 15.6f }; for (int i = 0; i < 4; i++) for (int k = 0; k < 5; k++) if (Now(15.6f * i + from[k] + 0.2f)) sound.Say(hero, (Species)i, k); break; }
            case 13: { Size(3); int i = (int)(t / 1.92f); if (i < 24 && t > next && t % 1.92f < 1.7f) { next = t + 0.56f; hero.Species = (Species)(i / 6); Foot((Ground)(i % 6)); hero.Species = Species.Deepmaw; } break; }
            case 14:
                {
                    Size(6); int i = Math.Min(3, (int)(t / 15)); float u = t - 15 * i, v = was - 15 * i; var who = new[] { Species.Deepmaw, Species.Gormaul, Species.Skritch, Species.Ferrox }[i]; float[] from = { 0.1f, 1.7f, 3.5f, 4.4f, 7.7f }; int[] state = { 0, 1, 2, 4, 3 }; for (int k = 0; k < 5; k++) if (v < from[k] && u >= from[k]) sound.Say(hero, who, state[k]);
                    if (u > 11 && u < 14.9f && t > next) { next = t + 0.33f; hero.Species = who; Foot(new[] { Ground.Sand, Ground.Grass, Ground.Street, Ground.Wet, Ground.Shallow, Ground.Rubble }[Math.Min(5, (int)((u - 11) / 0.66f))]); hero.Species = Species.Deepmaw; } break;
                }
            case 15: sound.Score.Level = -20; sound.Score.LayerDb = 8; Size(t < 24 ? 2 : 12); A.Danger = t is > 12 and < 24 ? 0.7f : t > 32 ? 1 : 0; A.Boss = t > 42; if (t is > 32 and < 51 && t > next) { next = t + 0.5f; sound.Mood.Blow(0.2f, 1); } if (Now(52)) sound.Score.Triumph(); break;
        }
        int n = 0; for (int i = 0; i < Places.All; i++) if (sound.Places.At[i].Taken) n++; most = Math.Max(most, n);
        if (t >= length) { GD.Print($"MOMENT {moment + 1} {Moments[moment].name}: {(sound.Started - started0) / length:F1} sounds a second, at most {most} at once, thrown out {sound.Places.Stolen}, refused {sound.Places.Refused}, heat {sound.Mood.Heat:F2}, score {sound.Score.Playing}"); if (alone || moment == Moments.Length - 1) { if (Main.Arg("moment") != null || OS.HasFeature("movie")) QuitGuard.Now(GetTree()); else t = -1e9f; } else Begin(moment + 1); }
    }
    void Foot(Ground g) { sound.GroundAt = (_, _) => g; hero.Depth = g == Ground.Shallow ? 0.3f * hero.R : 0; sound.Footfall(hero, At(0, 0, 0)); hero.Depth = 0; }
    void Eat() { world.Events.Clear(); sound.Apply(new List<SimEvent> { new(EventKind.Eat, hero.X, hero.Y, hero.Z, 0.12f, 0, 0) }); }
}
