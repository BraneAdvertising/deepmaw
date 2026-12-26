using System;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>Made things act on each other before the ears of the one who made them, by the rules of the Maker itself, no picture (demo/sound_play.tscn --scene=acts [--say="giant magnet+steel barrel|..."]): one scene after the other, ten seconds each; things joined by + stand a metre and a half apart, one that begins with ^ comes from above. "MONSTER" at the end of a scene: the monster (R 2) stands under it. Prints what met and when.</summary>
public partial class SoundActs : Node3D
{
    static readonly string[] Scenes = { "giant magnet+steel barrel+anvil", "a dog pulling a wagon", "piano+rope+piano", "elephant on a parachute", "big cage over the monster+MONSTER", "campfire+^bucket of water", "cactus+^balloon", "oil+^dog", "glue+^dog" }; string[] scenes; World world; Maker maker; SoundView sound; int at = -1, told; float t; double left;
    public override void _Ready() { scenes = (Main.Arg("say") is { } s ? s.Split('|') : Scenes); AddChild(new Camera3D { Current = true }); }
    void Next()
    {
        if (++at >= scenes.Length) { QuitGuard.Now(GetTree()); return; } sound?.QueueFree(); var su = Core.Modes.Setup.Making(5); world = new World(new MatchSetup { Seed = 5, StartR = su.StartR, Rules = su }); Populate.Town(world); maker = new Maker(world, su); maker.Game.Settle(world.Town, 5); told = 0; t = 0; var p = maker.Game.Person; p.Z -= 4.5f; maker.Charge = 1e6f;
        AddChild(sound = new SoundView(world, null) { Hears = false, Bare = true, Maker = maker, Arm = 6, ListenerR = 0.35f, Ear = new Vector3(p.X, p.Y + 1.6f, p.Z) }); sound.Score.Level = -90; sound.Score.LayerDb = -60; GD.Print($"SCENE {scenes[at]}"); float x = 0; var parts = scenes[at].Split('+'); bool under = parts[^1] == "MONSTER"; var m = maker.Moods[0].Hunter.M; m.X = m.PrevX = p.X + (under ? 7 : 300); m.Z = m.PrevZ = p.Z;
        foreach (var q in parts) { if (q == "MONSTER") continue; bool over = q.StartsWith('^'); if (over) x = MathF.Max(0, x - 1.5f); var why = maker.Make(p, q.TrimStart('^'), p.X + 6 + (parts.Length > 1 && !under ? x : 0), p.Y + (over ? 2.5f : 0), p.Z, MathF.PI / 2, out _); GD.Print($"MAKE {q}: {why}"); x += 1.5f; }
    }
    public override void _Process(double dt)
    {
        if (at < 0 || t > Main.ArgF("each", 10)) { Next(); if (at >= scenes.Length) return; } left += Math.Min(dt, 0.1); var p = maker.Game.Person; var m = maker.Moods[0].Hunter.M;
        while (left > World.Dt) { left -= World.Dt; if (!scenes[at].EndsWith("MONSTER")) m.X = m.PrevX = p.X + 300; p.Safe = 9; maker.Game.Elapsed = 5; world.Step(); sound.Apply(world.Events); world.Events.Clear(); t += World.Dt; }
        for (; told < maker.Meetings.Count; told++) { var q = maker.Meetings[told]; GD.Print(FormattableString.Invariant($"MET {q.What} {q.By.Thing.Name} {q.To?.Thing.Name} at {t:F1} s")); }
    }
}
