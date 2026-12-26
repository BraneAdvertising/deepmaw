using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>A person stands in a street of the town with closed eyes and a monster treads four times at each of the sizes and distances agreed on with the pc lane (demo/sound_play.tscn --scene=tread [--hunt]): R 2, 6 and 14 at 20, 60, 200 and 600 m, left and right by turns. tools/port/sound/tread.py records and measures. --hunt: instead one hunt with its music: unseen, seen from 60 m, nearer, lost.</summary>
public partial class SoundTread : Node3D
{
    World world; Monster m; SoundView sound; double t; int step = -1; bool hunt = Main.Arg("hunt") != null; float next = 3; float far = 200; int said = -99;
    public override void _Ready()
    {
        world = new World(new MatchSetup { Seed = 7, Hour = 16, StartR = 2 }); m = world.Add(new Monster(Species.Gormaul, 0, 0, 2)); AddChild(new Camera3D { Current = true }); AddChild(sound = new SoundView(world, null) { Hears = false, Bare = !hunt, Arm = 6, ListenerR = 0.35f, Ear = new Vector3(0, 30, 0) }); sound.GroundAt = (_, _) => Ground.Street; if (!hunt) { sound.Score.Level = -90; sound.Score.LayerDb = -60; }
    }
    void Tread(float r, float d, float side) { m.R = m.PrevR = r; m.Mass = Growth.MassOf(r); m.X = m.PrevX = side * d; m.Z = m.PrevZ = -0.25f * d; m.Y = m.PrevY = 28; sound.Footfall(m, new Vector3(m.X, 28.5f, m.Z)); }
    public override void _Process(double dt)
    {
        t += dt; sound.Around.Town = 1; sound.Around.Street = 0.6f; if (hunt) { Hunt((float)dt); return; }
        int s = (int)Math.Floor((t - 3) / 1.8); if (s <= step || t < 3) return; step = s; int c = s / 5, k = s % 5; if (c >= 12) { QuitGuard.Now(GetTree()); return; } if (k == 4) return;   /* a rest after four */ float r = new[] { 2f, 6, 14 }[c / 4], d = new[] { 20f, 60, 200, 600 }[c % 4]; float side = k % 2 == 0 ? 1 : -1;
        GD.Print(FormattableString.Invariant($"TREAD {r} {d} {side} {t:F3}")); Tread(r, d, side);
    }
    void Hunt(float dt)
    {
        float s = (float)t - 3; far = s < 10 ? 220 - 10 * s : s < 24 ? 110 - 6 * (s - 10) : s < 30 ? 26 : 26 + 14 * (s - 30); far *= Main.ArgF("away", 1); bool seen = s is > 14 and < 30; sound.Around.Danger = 1 - Num.Smooth(20, 160, far); sound.Around.Boss = far < 70; /* as SurvivalGame says it */ if ((int)(s * 2) != said) { said = (int)(s * 2); GD.Print(FormattableString.Invariant($"MUSIC {said / 2f:F1} tension {sound.Tension:F2} heat {sound.Mood.Heat:F2} aside {sound.Score.Aside:F0} {sound.MusicNow()}")); } sound.Hunted(seen, far); sound.Lives(true, seen, far, s is > 26 and < 34, s is > 14 and < 34);
        if (s > 0 && t > next) { next = (float)t + 1.05f; Tread(6, MathF.Max(8, far), far > 60 ? 1 : 0.8f); if ((int)s % 3 == 0) GD.Print(FormattableString.Invariant($"HUNT {s:F1} s, {far:F0} m, {(seen ? "seen" : "unseen")}, tension {sound.Tension:F2}")); } if (s > 46) QuitGuard.Now(GetTree());
    }
}
