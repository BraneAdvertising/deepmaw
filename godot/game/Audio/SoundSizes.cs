using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>The measuring stand (demo/sound_play.tscn --scene=sizes --r=8 --cues=step.deepmaw,hit,collapse --every=4 --away=1): plays each sound by itself through the real buses, without music and beds, for a hero of that size, and prints when. tools/port/sound/sizes.py records it at 3 ft, 60 ft, 750 ft and a mile and compares.</summary>
public partial class SoundSizes : Node3D
{
    World world; Monster hero; SoundView sound; string[] cues; float t, every; int at = -1; 
    public override void _Ready()
    {
        float r = Main.ArgF("r", 8); world = new World(new MatchSetup { Seed = 7, Hour = 16, StartR = r }); hero = world.Add(new Monster(Species.Deepmaw, 0, 0, r) { IsPlayer = true }); AddChild(new Camera3D { Current = true });
        AddChild(sound = new SoundView(world, hero) { Hears = false, Bare = true, Arm = 5 * r }); sound.Score.Level = -90; sound.Score.LayerDb = -60; sound.Ear = new Vector3(hero.X, hero.Y, hero.Z); cues = Main.Arg("cues", "step.deepmaw").Split(','); every = Main.ArgF("every", 4); GD.Print(FormattableString.Invariant($"BIG {Core.Sound.Hearing.Of(r):F3} ARM {5 * r}"));
    }
    public override void _Process(double dt)
    {
        t = Engine.GetProcessFrames() / 30f; /* films: 30 pictures a second, counted from the first */ if (t < 2 + every * (at + 1)) return; GD.Print("PLAYING " + sound.Now_()); at++; if (at >= cues.Length) { QuitGuard.Now(GetTree()); return; }
        var p = cues[at].Split('@'); float r = hero.R, away = Main.ArgF("away", 1) * 5 * r * 0.95f; GD.Print(FormattableString.Invariant($"MARK {cues[at]} {t:F3} {sound.PlayNamed(p[0], new Vector3(hero.X, hero.Y, hero.Z - away), p.Length > 1 ? float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture) : r)}"));
    }
}
