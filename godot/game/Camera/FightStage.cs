using System;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Deepmaw.Core.Modes;
using Godot;

namespace Deepmaw;

/// <summary>Fights set up inside the running game, with town, sea and HUD, and pictures of them in a row (fight lane):
/// start.tscn -- --mode=free --company=three|pair|sea|giant|end|fall|match|move|twice|aim --out=folder/name --from=4 --every=0.5 --n=8. tools/dev/fgame.sh does it.</summary>
public partial class FightStage : Node
{
    readonly Main main; readonly string scene; readonly string file; readonly float from, every; readonly int n; int taken; bool set, taking; float zero, hit = -1, last = -9, shown, told;
    public FightStage() { } public FightStage(Main m) { main = m; scene = Main.Arg("company"); file = Main.Arg("out", "user://company"); from = Main.ArgF("from", 4); every = Main.ArgF("every", 0.5f); n = (int)Main.ArgF("n", 8); if (scene is not ("match" or "twice")) main.Drive = Lead; }

    static void Size(Monster m, float r, float x, float z, float yaw, World w)
    {
        m.R = m.PrevR = m.PeakR = r; m.Mass = Growth.MassOf(r); m.Form = Growth.Form(r); m.X = m.PrevX = x; m.Z = m.PrevZ = z; m.Y = m.PrevY = MathF.Max(w.Island.HeightAt(x, z), -0.9f * r); m.Yaw = m.PrevYaw = yaw; m.Vx = m.Vy = m.Vz = 0; foreach (var p in new[] { Power.Ray, Power.Sweep, Power.Dash }) m.Powers.SetLevel(p, 1);
    }
    void Place(World w, Brawl b)
    {
        set = true; var g = w.Match; g.Setup.Truce = 0; g.Minds.Clear(); var P = main.Player; var a = w.Monsters[1]; var c = w.Monsters[2]; float r = scene == "giant" ? 300 : scene == "sea" ? 12 : 7, x = 0, z = 0; if (scene is "sea") z = w.Island.R0 + 700; if (scene == "giant") z = w.Island.R0 + 4000; if (scene == "shallows") { z = 100; while (w.Island.HeightAt(0, z) > -0.6f * r && z < 3000) z += 1; } /* it stands in the water, the other comes from the beach */ for (int i = 1; i < w.Monsters.Count; i++) if (i > 2 || scene is "sea" or "giant" or "shallows" or "end" or "fall" or "move" && i > 1 || scene == "aim") w.Monsters[i].Alive = false;
        Size(P, r, x, z, 0, w); Size(a, scene == "giant" ? 0.8f * r : r, x, z + (scene == "giant" ? 1.9f : scene == "pair" ? 9 : scene == "move" ? Main.ArgF("gap", 2.1f) : scene == "shallows" ? -5 : 3) * r, scene == "shallows" ? 0 : MathF.PI, w); if (scene == "shallows") P.Yaw = P.PrevYaw = MathF.PI; if (c.Alive) Size(c, r, x + 4 * r, z + (scene == "pair" ? 10 : -1) * r, -MathF.PI / 2, w);
        if (scene == "far") { r = Main.ArgF("at", 1.05e6f); Size(P, r, 0, 0, 0, w); Size(a, r, -2.6f * r, 2.2f * r, 0.5f, w); if (c.Alive) Size(c, r, 2.4f * r, 3 * r, -1.2f, w); return; }   // giants on the ball of the Earth: do their feet touch it?
        if (scene == "pair") { b.Fight(a.Id, c.Id); b.Fight(c.Id, a.Id); } else if (scene is not ("giant" or "move")) { b.Fight(a.Id, 0); if (c.Alive) b.Fight(c.Id, 0); } if (scene == "end") b[a.Id].Health = 0.03f;
    }
    void Lead()
    {
        var w = main.World; if (main.Loading || w.Match?.Brawl is not Brawl b) return; if (!set) { zero = w.Time; Place(w, b); } var P = main.Player; float t = w.Time - zero; P.In = default; if (scene != "fall") b[P.Id].Health = MathF.Max(b[P.Id].Health, 0.35f); else if (b[P.Id].Falls == 0) b[P.Id].Health = 0.03f; else return; var o = w.Monsters[1]; float dx = o.X - P.X, dz = o.Z - P.Z; P.In.AimYaw = MathF.Atan2(dx, dz);
        if (Main.Arg("tell") != null && t - told > 0.5f) { told = t; var f = b[o.Id]; GD.Print($"T {t:F1} time x{main.Knock.Scale:F2} | me {b.Say(P.Id)} | {o.Species} {b.Say(o.Id)} down {f.Down:F1} falls {f.Falls} at {MathF.Sqrt(dx * dx + dz * dz):F0} m"); }
        if (scene == "end" && b[o.Id].Falls == 0 && b[o.Id].Down <= 0) b[o.Id].Health = MathF.Min(b[o.Id].Health, 0.03f);
        if (scene == "giant") { P.In.Sweep = t > 2 && hit < 0; if (P.In.Sweep) hit = t; return; } if (scene == "pair") return;
        if (scene == "fall") return;
        if (scene == "far") { if (Main.Arg("still") == null) { P.In.MoveZ = 1; o.In.MoveX = MathF.Sin(0.5f); o.In.MoveZ = MathF.Cos(0.5f); } return; }
        if (scene == "move")
        {
            /* the hero's own special blow against one that stands there: --who=gormaul --act=throw|ray|dash|bite */
            string act = Main.Arg("act", "bite"); P.GuardYaw = MathF.Atan2(dx, dz); b[P.Id].Chomps = act == "throw" && hit < 0 ? Tuning.ThrowEvery - 1 : b[P.Id].Chomps; if (act == "throw" && hit < 0) { b[P.Id].String = 2; b[P.Id].BitAt = w.Time; } /* the third of GORMAUL's string */ P.In.AimPitch = 0; if (act == "ray") { P.In.Breath = t is > 1.5f and < 3.2f; return; } if (t < 1.5f || hit >= 0) return; hit = t; if (act == "dash") { P.In.Dash = true; P.In.MoveX = MathF.Sin(P.In.AimYaw); P.In.MoveZ = MathF.Cos(P.In.AimYaw); } else P.In.Bite = true; return;
        }
        if (scene == "aim")
        {
            /* as the owner did: a gunship hovers close overhead, the player holds the ray and moves the mouse from the ground before the feet up to it, and past it into the sky */
            if (GetViewport().GetCamera3D() is not ChaseCamera cam) return; P.Powers.SetLevel(Power.Ray, 1); var me = b[P.Id]; me.Heat = 1; me.HeatLock = 0; var army = w.Match.Army; float R = P.R; if (gun == null && army != null) foreach (var u in army.Units) if (!u.Live) { gun = u; break; } if (gun != null && !gun.Live && t < 5) { gun.Live = true; gun.Kind = Unit.Gunship; gun.Falling = -1; }
            if (gun is { Live: true, Falling: < 0 }) { gun.X = gun.PrevX = P.X + 1.2f * R; gun.Z = gun.PrevZ = P.Z + 3.2f * R; gun.Y = gun.PrevY = P.Y + 6.5f * R; } float up = MathF.Atan2(6.5f - 1.7f, 2.6f), u1 = Num.Clamp01((t - 2) / 4), want = Num.Lerp(-0.75f, up, Num.Smooth(0, 1, u1)), turn = 0.45f * Num.Smooth(0.2f, 1, u1);
            if (t > 7) { want = 1.4f; turn = 0.45f + 0.8f * MathF.Sin(2 * (t - 7)); } cam.Yaw = turn; cam.Pitch = Math.Clamp(-want, -1.35f, 1.35f); P.In.Breath = t > 1.2f; P.In.AimYaw = cam.Yaw; P.In.AimPitch = -cam.Pitch; AimRing.Point(cam, ref P.In); return;
        }
        P.GuardYaw = MathF.Atan2(dx, dz); if (MathF.Sqrt(dx * dx + dz * dz) < 0.95f * Tuning.Reach(P.R, o.R) && t > (scene == "end" ? 2.5f : 3) && t - last > (scene == "end" ? 1.2f : 3.5f)) { P.In.Bite = true; last = t; }
    }
    Vehicle gun;
    static int round; float ended = -1, tell;
    /// <summary>Two real duels one after the other, without pictures: is time itself again in the second? (--headless)</summary>
    void Twice()
    {
        if (main.Loading || main.World.Match is not { } g) return; var o = main.World.Monsters[1]; var k = g.Brawl;
        if (!set) { set = true; round++; GD.Print($"TWICE match {round} begins: time x{main.Knock.Scale:F2}, sound x{AudioServer.PlaybackSpeedScale:F2}, stops {main.Knock.Stops}"); main.Ahead(() => g.Ending != Ending.None || k.Health(o.Id) < 0.2f && g.Falls[o.Id] > 0 || k.Health(0) < 0.2f && g.Falls[0] > 0 || main.World.Time > 200); }
        float t = main.World.Time; if (t - tell > 5) { tell = t; GD.Print($"TWICE match {round} at {t:F0} s: time x{main.Knock.Scale:F2}, sound x{AudioServer.PlaybackSpeedScale:F2}, knock-outs {main.Knock.Times}, stops {main.Knock.Stops}, health {k.Health(0):F2} and {k.Health(o.Id):F2}, {g.Ending}"); }
        if (g.Ending == Ending.None && t < 420) return; if (ended < 0) { ended = 0; return; } ended += 1 / 15f; if (ended < 4) return; GD.Print($"TWICE match {round} is over ({g.Ending}, {t:F0} s): time x{main.Knock.Scale:F2}, sound x{AudioServer.PlaybackSpeedScale:F2}, knock-outs {main.Knock.Times}, stops {main.Knock.Stops}"); set = false; SetProcess(false);
        if (round >= 2) { QuitGuard.Now(GetTree()); return; } Node n = this; while (n != null && n is not Ui.GameLink) n = n.GetParent(); typeof(Ui.GameLink).GetMethod("Begin", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(n, null);
    }
    public override async void _Process(double delta)
    {
        if (scene == "twice") { Twice(); return; }
        if (scene == "far" && set && GetViewport().GetCamera3D() is { } eye) { var q = main.World.Monsters[1]; float r = q.R; var at = new Vector3(q.X, -0.2f * r, q.Z); eye.LookAtFromPosition(at + new Vector3(-3.6f, 1.1f, 1.2f) * r, at + new Vector3(0.8f, 0, -0.2f) * r); }
        if (scene == "far" && set) foreach (var n in main.GetChildren()) if (n is KaijuView v && v.Whose is { Alive: true } q && main.World.Tick % 12 < 4) { var (over, under) = v.Soles(); GD.Print($"PIC SOLES {q.Species} R {q.R:E2} {over:F3} {under:F3} of R over the ball"); }
        if (scene == "far" && set) foreach (var c in GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) if (c is CanvasLayer l) l.Visible = false;
        if (scene == "match" && !set && !main.Loading && main.World.Match is { } g)
        {
            /* a real duel, played by the test player up to shortly before its last blow, then in pictures through the end of the match */
            set = true; var p = main.Player; var o = main.World.Monsters[1]; var k = g.Brawl; float till = Main.ArgF("aheadto", -1); bool Last() => g.Ending != Ending.None || till > 0 ? g.Ending != Ending.None || main.World.Time > till : p.Alive && o.Alive && !k.Down(o.Id) && k.Health(o.Id) < 0.16f && p.R / o.R > 1.02f * MathF.Max(Match.FallLeast, Match.Swallow - Match.FallStep * (g.Falls[o.Id] + 1)); main.Ahead(Last); GD.Print($"AHEAD to {main.World.Time:F0} s, {o.Species} health {k.Health(o.Id):F2}, falls {g.Falls[o.Id]}, {g.Ending}");
        }
        if (set && scene is "end" or "fall" or "match" && (main.Knock.Scale < 1 || shown > 0)) shown += 1 / 15f;   // by the clock of who looks on, from the first moment that is slow
        if (!set || taking || taken >= n || (scene is "end" or "fall" or "match" ? shown : main.World.Time - zero) < from + taken * every) return; taking = true; await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng($"{file}_{taken:D2}.png"); var b = main.World.Match.Brawl as Brawl; var s = $"PIC {taken} at {main.World.Time - zero:F2} s, time x{main.Knock.Scale:F2}, close {main.Knock.Close:F2}, sound x{AudioServer.PlaybackSpeedScale:F2}, {main.World.Match.Ending}, knock-outs {main.Knock.Times} took {main.Knock.Took:F2} s"; if (scene == "aim") { var q = b[0].Beam; s += $" | aim {b[0].AimYaw:F2} {b[0].AimPitch:F2} mouth {q.X:F1},{q.Y:F1},{q.Z:F1} long {q.Length:F0} gun {gun?.Live} {gun?.Falling:F1}"; } foreach (var m in main.World.Monsters) if (m.Alive) s += $" | {m.Species} {b.Say(m.Id)} at {m.X:F0},{m.Y:F0},{m.Z:F0} down {b[m.Id].Down:F1}"; GD.Print(s); taking = false; if (++taken >= n) QuitGuard.Now(GetTree());
    }
}
