using System;
using System.Reflection;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Deepmaw.Story;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>Rare moments in the REAL game, so that they can be recorded: demo/sound_play.tscn -- --scene=dive|beast|pistols --soundlog --soundfor=30 --soundrec=x.wav. Works without a screen.
/// dive: a match in which the hero swims, goes down, calls, comes up fast and leaps. beast: one of the sea comes for the swimming hero (called for by hand, the attack follows the rules). pistols: chapter 3, the hero stands still in the street until the police finds it.</summary>
public partial class SoundProof : Node3D
{
    Main main; StoryGame story; string scene; float t; bool asked; int bangs, seen;
    public override void _Ready()
    {
        scene = Main.Arg("scene", "dive"); if (scene == "pistols") { AddChild(story = new StoryGame { Chapter = Core.Progress.StoryMap.Find("wanted"), Name = "Story" }); return; }
        float r = Main.ArgF("r", scene == "beast" ? 0.8f : 3); var rules = Core.Modes.Setup.Free(7, 0); rules.StartR = r; AddChild(main = new Main { Setup = new MatchSetup { Seed = 7, Hour = 15, StartR = r, Rules = rules } }); main.Drive = Drive;
        var p = main.Player; var I = main.World.Island; float a = 1.2f, d = I.CoastAt(a); while (I.HeightAt(MathF.Cos(a) * d, MathF.Sin(a) * d) > -MathF.Max(14, 5 * r) && d < 3000) d += 5; p.X = p.PrevX = MathF.Cos(a) * d; p.Z = p.PrevZ = MathF.Sin(a) * d; p.Y = p.PrevY = -r; p.Yaw = p.PrevYaw = a;
        GD.Print($"PLACE {d:F0} m from the middle, water {-I.HeightAt(p.X, p.Z):F0} m deep");
    }
    void Drive()
    {
        var w = main.World; var p = main.Player; p.In = default; float s = w.Time; p.In.MoveX = MathF.Cos(0.2f * s); p.In.MoveZ = MathF.Sin(0.2f * s);
        if (scene == "dive") { float u = s % 14; p.In.Down = u is > 3 and < 8; p.In.Jump = u is > 8 and < 11.5f; if (p.Air && !asked) { asked = true; GD.Print($"LEAP at {s:F1} s, R {p.R:F1}"); } if (!p.Air) asked = false; }
        if (scene == "beast" && s > 3 && !asked) { asked = true; typeof(Hunters).GetMethod("Come", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(w.Match.Hunters, new object[] { p }); foreach (var h in w.Match.Hunters.All) if (h.Live) GD.Print($"BEAST {h.Kind} {h.Length:F1} m"); }
        if (w.Match.Hunters.Bites > bangs) { bangs = w.Match.Hunters.Bites; GD.Print($"BITTEN at {s:F1} s"); }
    }
    public override void _Process(double delta)
    {
        if (story == null) return; t += (float)delta; if (story.Run is not { } run) return; if (run.Scene != null) run.Skip(); if (run.Police is not { } P) return; if (P.Bangs.Count > 0) { bangs += P.Bangs.Count; if (bangs - seen >= 5 || seen == 0) { seen = bangs; GD.Print($"PISTOLS {bangs} shots by {t:F0} s"); } }
    }
}
