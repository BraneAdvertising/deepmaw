using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Godot;

namespace Deepmaw;

/// <summary>Pictures of the effects in the REAL game, several from one run: demo/fx_game.tscn -- --scene=atomic|wreck|launcher|jet|water --pic=file.png --times=0.1,1,3 (seconds after it happens) --r=20 --hour=15.
/// --scene=breath also accepts negative times during the charge, --sea, --calm (no flashes) and --steady (less motion).
/// The rules play as always; only the moment is chosen.</summary>
public partial class FxGame : Node3D
{
    Main main; string scene, pic; float[] times; int taken, frames; bool busy; float since = -1, waited; Vehicle v; int no; Vector3 place; bool asked; Soldier man;
    public override void _Ready()
    {
        if (Main.Arg("calm") != null) Ui.UiSettings.Flashing = false;
        if (Main.Arg("steady") != null) Ui.UiSettings.LessMotion = true;
        scene = Main.Arg("scene", "atomic"); pic = Main.Arg("pic", "fx.png"); times = Main.Arg("times", "1").Split(',').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray(); float r = Main.ArgF("r", scene == "breath" || scene.StartsWith("atomic") ? 20 : 9);
        Main.Force = new() { ["shot"] = "none", ["after"] = "0" }; var rules = scene == "duel" ? Core.Modes.Setup.Duel(7) : Core.Modes.Setup.Free(7, 0); if (scene is "duel" or "chew") Main.Force["bot"] = "1"; rules.StartR = r; if (Main.Arg("hero") is string who) rules.Hero = Enum.Parse<Species>(who, true); AddChild(main = new Main { Setup = new MatchSetup { Seed = 7, Hour = Main.ArgF("hour", 15), Weather = Enum.Parse<Weather>(Main.Arg("weather", "clear"), true), StartR = r, Rules = rules } }); Main.Force = null; main.ByHand(); main.SetProcess(false); main.Drive = Drive;
        if (scene == "breath") foreach (var child in main.GetChildren()) if (child is CanvasLayer layer) layer.Visible = false;
        var p = main.Player; if (scene is "wet" or "burst") { const float a = 3.0f; float d = main.World.Island.CoastAt(a); while (main.World.Island.HeightAt(MathF.Cos(a) * d, MathF.Sin(a) * d) > (scene == "burst" ? -Main.ArgF("deep", 5) : -1.1f) * r && d < 900) d += 0.1f * r; p.X = MathF.Cos(a) * d; p.Z = MathF.Sin(a) * d; p.Yaw = MathF.Atan2(-p.X, -p.Z); } else if (scene is "water" or "atomicsea" || scene == "breath" && Main.Arg("sea") != null) { float a = 1.2f, d = main.World.Island.CoastAt(a) - 0.4f * r; p.X = MathF.Cos(a) * d; p.Z = MathF.Sin(a) * d; p.Yaw = MathF.Atan2(p.X, p.Z); } else if (scene is not ("duel" or "ashore")) { p.X = 0; p.Z = scene == "tower" ? 230 : -60; p.Yaw = Main.ArgF("yaw", 0); } p.PrevX = p.X; p.PrevZ = p.Z; p.PrevYaw = p.Yaw; p.Y = p.PrevY = main.World.Island.HeightAt(p.X, p.Z);
    }
    void Drive()
    {
        if (scene == "duel") { foreach (var q in main.World.Monsters) q.Powers.SetLevel(Power.Ray, 3); return; }
        if (scene == "ashore") { if (!asked) { asked = true; main.Enter(); } return; }
        if (scene == "chew") return;
        var p = main.Player; if (GetViewport().GetCamera3D() is ChaseCamera c) { c.Yaw = p.Yaw + Main.ArgF("turn", 0.18f); c.Pitch = Main.ArgF("pitch", 0.12f); } p.In = default; p.In.AimYaw = p.Yaw; if (main.World.Match.Brawl is not Brawl b || b[p.Id] is not { } f) return;
        if ((scene is "atomic" or "atomicsea" or "breath") && main.World.Time > 0.5f) { p.Powers.SetLevel(Power.Atomic, 3); p.In.AimPitch = Main.ArgF("rise", -0.10f); if (!asked) p.In.Atomic = asked = true; }
        if (scene == "flesh" && main.World.Time > 0.6f && !asked) { asked = true; float size = 0.17f * p.R; typeof(Brawl).GetMethod("Drop", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(b, new object[] { p, Growth.MassOf(size) * 7, 7 }); main.World.Emit(EventKind.Tear, p.X, p.ChestY, p.Z, p.R, p.Id, p.Id); }   // what a rival's jaws would do
        if (Main.Arg("columns") == "0") main.Effects.Columns = false;
        if (scene == "tower" && main.World.Time > cutAt && mass == null) { Fell(cut++); cutAt = main.World.Time + 1.5f; }
        if (scene == "held" && asked) { p.In.MoveX = MathF.Sin(p.Yaw) * 0.4f; p.In.MoveZ = MathF.Cos(p.Yaw) * 0.4f; p.In.Bite = true; }
        if (scene == "burst") { float w1 = main.World.Time; if (p.Burst > 0.1f && !asked) { asked = true; cutAt = w1; } p.In.Down = w1 < 4; p.In.Jump = !asked && w1 >= 4; if (asked || w1 > 3) { p.In.MoveX = MathF.Sin(p.Yaw); p.In.MoveZ = MathF.Cos(p.Yaw); } }
        if (scene == "trod") { p.In.MoveX = 0; p.In.MoveZ = 0.6f; float w2 = main.World.Time; if (Main.Arg("dry") == null && !asked) { float d = main.World.Island.CoastAt(3) + 40 + 4 * p.R; bool sea = w2 < 0.8f; p.X = p.PrevX = sea ? MathF.Cos(3) * d : 0; p.Z = p.PrevZ = sea ? MathF.Sin(3) * d : -60; p.Y = p.PrevY = sea ? p.Y : main.World.Island.HeightAt(0, -60); } if (!asked && w2 > 1) { asked = true; if (Main.Arg("dry") == null) main.Effects.Drench(main.Body); } }   /* first into the sea, then on the street */
        if (scene == "wet") { p.In.MoveX = MathF.Sin(p.Yaw); p.In.MoveZ = MathF.Cos(p.Yaw); if (since > Main.ArgF("stop", 0.9f)) p.In.MoveX = p.In.MoveZ = 0; }
        if (scene == "town") { p.Powers.SetLevel(Power.Ray, 3); float w = main.World.Time; f.Heat = w < 9 ? 1 : 0; p.In.Breath = w is > 0.8f and < 9; p.Yaw = p.In.AimYaw = Main.ArgF("yaw", 0) + 0.7f * MathF.Sin(w * 0.9f); p.In.AimPitch = 0.05f + 0.1f * MathF.Sin(w * 2.1f); }   // a fight's worth of fire, then it is left alone
        if (scene == "water") { p.Powers.SetLevel(Power.Ray, 3); f.Heat = 1; p.In.Breath = true; p.In.AimPitch = -0.35f; }
    }
    int seen; Building tower; Fall mass; int cut; float cutAt = 0.8f;
    /// <summary>Takes the foot of a tall tower away on the side of the boulevard, as jaws would.</summary>
    void Fell(int again)
    {
        var w = main.World; if (again == 0) { float want = Main.ArgF("tall", 70), best = 1e9f; foreach (var b in w.Town.Buildings) { float gap = MathF.Abs(b.X) - b.W / 2, bad = MathF.Abs(b.H - want) + 0.15f * MathF.Abs(b.Z + 40) + 3 * MathF.Max(0, gap - 16) + 2 * MathF.Max(0, 14 - b.W); if (bad < best) { best = bad; tower = b; } } }
        float side = -MathF.Sign(tower.X), deep = MathF.Min(0.95f, 0.5f + 0.12f * again), x = tower.X + side * tower.W * (0.5f - 0.5f * deep); int n = 0; for (float y = 5; y < 13; y += 3.5f) n += w.Breaking.Strike(BlowKind.Blow, x, tower.Y + y, tower.Z - tower.D / 2, x, tower.Y + y, tower.Z + tower.D / 2, tower.W * 0.5f * deep, main.Player.Id, 400); GD.Print($"READY tower {tower.W:F0} x {tower.D:F0} x {tower.H:F0} m at {tower.X:F0} {tower.Z:F0}, {n} rooms taken");
    }
    bool Ready1()
    {
        var a = main.World.Match.Army; var p = main.Player; float Far(Vehicle q) => MathF.Sqrt((q.X - p.X) * (q.X - p.X) + (q.Z - p.Z) * (q.Z - p.Z));
        switch (scene)
        {
            case "duel": { if (main.World.Match.Brawl is not Brawl d) return false; string wait = Main.Arg("wait", "ray"); if (wait == "tear") { if (main.Effects.Sprays > 0) place = main.Effects.Sprayed; return main.Effects.Sprays > 0; } foreach (var q in main.World.Monsters) if (d[q.Id] is { } k && (wait == "ray" ? k.Beam.Lit && k.Beam.Hit >= 0 : k.BitAt > main.World.Time - 0.04f)) return true; return false; }
            case "tower": { foreach (var q in main.World.Breaking.Falls) if (q.Rooms.Length >= 150) { mass = q; GD.Print($"READY fall of {q.Rooms.Length} rooms, {q.Tall:F0} m tall, way {q.DirX:F1} {q.DirZ:F1}, hinge {q.HingeY:F0}, sinks {q.Sinks}, straight {q.Straight}"); return true; } return false; }
            case "atomic": case "atomicsea": return main.Effects.SinceBlast < 0.05f;
            case "flesh": return asked;
            case "held":
            {
                string want = Main.Arg("what", "tank"); if (main.Body.Mover is { Morsels: > 0 } mv) { var meal = (FoodKind)mv.Prey(0).Kind; if (want == "soldier" ? meal == FoodKind.Person && asked : meal is FoodKind.Tank or FoodKind.Police) { GD.Print($"READY {meal} of {mv.Prey(0).Size:F1} m in the mouth, R {p.R:F1}"); return true; } }
                if (main.World.Time < cutAt) return false; float x = 0, z = 0; bool any = false; if (want == "soldier") { foreach (var q in a.Soldiers) if (q.Live && q.Down < 0) { x = q.X; z = q.Z; any = true; break; } } else if (want == "heli") { foreach (var q in a.Units) if (q.Live && q.Flies && q.Kind != Unit.Jet && q.Falling < 0) { x = 0; z = -40; q.X = q.PrevX = x; q.Z = q.PrevZ = z; q.Y = q.PrevY = main.World.Island.HeightAt(x, z) + 1.6f * p.R; any = true; break; } } else foreach (var q in a.Units) if (q.Live && !q.Flies && q.Food >= 0) { x = q.X; z = q.Z; any = true; break; }
                if (!any) return false; asked = true; cutAt = main.World.Time + 1.2f; float yaw = p.Yaw; p.X = p.PrevX = x - MathF.Sin(yaw) * 1.1f * p.R; p.Z = p.PrevZ = z - MathF.Cos(yaw) * 1.1f * p.R; return false;
            }
            case "chew": { if (main.Effects.Chews <= seen) return false; seen = main.Effects.Chews; place = main.Effects.Chewed; return main.World.Time > Main.ArgF("from", 1) && place.DistanceTo(new Vector3(p.X, p.Y + p.R, p.Z)) < 3 * p.R; }
            case "burst": case "trod": case "ashore": return asked;
            case "wet": return main.World.Time > 0.5f && main.World.Island.HeightAt(p.X, p.Z) > 0.05f * p.R;
            case "soldiers": { int k = 0; foreach (var s in a.Soldiers) if (s.Live && s.Aim > 0.9f) k++; if (k < 4) return false; foreach (var s in a.Soldiers) if (s.Live && s.Fired > main.World.Time - 0.04f) { place = new Vector3(s.X, s.Y, s.Z); man = s; return true; } return false; }
            case "water": case "town": return main.World.Match.Brawl is Brawl b && b[p.Id].Beam.Lit;
            default:
                var kind = scene == "launcher" ? Unit.Launcher : scene == "jet" ? Unit.Jet : Main.Arg("kind") == "heli" ? Unit.Gunship : Unit.Tank;
                for (int i = 0; i < a.Units.Length; i++) { var q = a.Units[i]; if (!q.Live || q.Kind != kind || Far(q) > (kind == Unit.Jet ? 260 : 170)) continue; if (scene != "wreck" && q.Recoil < 0.9f) continue; v = q; no = i; place = new Vector3(q.X, q.Y, q.Z); if (scene == "wreck") typeof(Army).GetMethod("Kill", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(a, new object[] { i, q, p }); return true; } return false;
        }
    }
    public override void _Process(double delta)
    {
        if (scene == "breath") { if (!busy && !main.Loading) Breath(); return; }
        if (busy) return; if (frames++ < 3) { main._Process(1 / 60.0); return; } const float dt = 1 / 30f;
        if (since < 0) { for (int i = 0; i < 40; i++) { main._Process(dt); waited += dt; if (Ready1()) { since = 0; GD.Print($"READY {scene} after {waited:F1} s"); break; } } if (waited > (scene == "duel" ? 400 : 90)) { GD.Print($"ERROR {scene} did not happen in {waited:F0} s"); busy = true; QuitGuard.Now(GetTree()); } if (since < 0) return; }
        while (since < times[taken]) { main._Process(dt); since += dt; if (since > times[taken] - 6 && (scene is "town" or "tower")) { View(); main.Again(); } /* the smoke is held within its limit for the camera that looks: let that be this one */ } View(); main.Again(); busy = true; Take();
    }
    void View()
    {
        if (Main.Arg("nospray") != null) foreach (var one in main.GetChildren()) if (one is LipSpray drops) drops.Visible = false;
        var cam = GetViewport().GetCamera3D(); var p = main.Player; var me = new Vector3(p.X, p.Y, p.Z);
        if (scene is "launcher" or "jet") { var o = new Vector3(v.X, v.Y + 1.5f, v.Z); float c = scene == "jet" ? 24 : 15, q = v.Yaw + (scene == "jet" ? 2.3f : 0.9f); cam.LookAtFromPosition(o + new Vector3(MathF.Sin(q) * c, 0.3f * c, MathF.Cos(q) * c), o); }
        else if (scene == "duel") { var m = main.World.Monsters; var u = new Vector3(m[0].X, m[0].Y, m[0].Z); var o = new Vector3(m[1].X, m[1].Y, m[1].Z); float l = u.DistanceTo(o), c = Main.ArgF("far", 1) * (0.9f * l + 5 * p.R), q = MathF.Atan2(o.X - u.X, o.Z - u.Z) + 1.35f; var mid = (u + o) / 2 + Vector3.Up * 1.2f * p.R; q += Main.ArgF("side", 0); cam.LookAtFromPosition(mid + new Vector3(MathF.Sin(q), 0.32f, MathF.Cos(q)) * c, mid); }
        else if (scene == "tower") { float back = Main.ArgF("far", 115), y = main.World.Island.HeightAt(0, tower.Z + back); cam.LookAtFromPosition(new Vector3(Main.ArgF("off", 5) * MathF.Sign(tower.X), y + Main.ArgF("eye", 9), tower.Z + back), new Vector3(tower.X * 0.35f, y + Main.ArgF("aim", 20), tower.Z)); }
        else if (scene == "held") { float c = Main.ArgF("far", 4.2f) * p.R, q = p.Yaw + Main.ArgF("side", 0.9f); var o = me + new Vector3(MathF.Sin(p.Yaw) * 0.6f, 1.2f, MathF.Cos(p.Yaw) * 0.6f) * p.R; cam.LookAtFromPosition(o + new Vector3(MathF.Sin(q) * c, 0.25f * c, MathF.Cos(q) * c), o); }
        else if (Main.Arg("chase") == null && (scene is "burst" or "trod") || scene == "wet" && Main.Arg("far") != null) { float c = Main.ArgF("far", 7) * p.R, q = p.Yaw + Main.ArgF("side", 1.1f); var o = me + Vector3.Up * 0.9f * p.R; var eye = o + new Vector3(MathF.Sin(q) * c, 0.22f * c, MathF.Cos(q) * c); eye.Y = MathF.Max(eye.Y, MathF.Max(0, main.World.Island.HeightAt(eye.X, eye.Z)) + 0.35f * p.R); cam.LookAtFromPosition(eye, o); }
        else if (scene == "chew") { float c = Main.ArgF("far", 3.2f) * p.R, q = p.Yaw + Main.ArgF("side", 0.9f); cam.LookAtFromPosition(place + new Vector3(MathF.Sin(q) * c, 0.12f * c, MathF.Cos(q) * c), place - Vector3.Up * 0.2f * p.R); }
        else if (scene == "wreck") { if (v.Falling >= 0 && v.Live) place = new Vector3(v.X, v.Y, v.Z); var o = place + Vector3.Up * 1.5f; float c = Main.ArgF("far", 17), q = Main.ArgF("side", 0.8f); cam.LookAtFromPosition(o + new Vector3(MathF.Sin(q) * c, 0.35f * c, MathF.Cos(q) * c), o); }
        else if (scene == "soldiers") { if (man.Live) place = new Vector3(man.X, man.Y, man.Z); var o = place + Vector3.Up * 1.1f; float c = Main.ArgF("far", 5), q = man.Yaw + Main.ArgF("side", 1.9f); cam.LookAtFromPosition(o + new Vector3(MathF.Sin(q) * c, 0.12f * c, MathF.Cos(q) * c), o); }
        else if (scene == "flesh") { float q = p.Yaw + 2.4f, c = Main.ArgF("far", 5) * p.R; var o = me + Vector3.Up * 0.8f * p.R; cam.LookAtFromPosition(o + new Vector3(MathF.Sin(q) * c, 0.5f * c, MathF.Cos(q) * c), o); }
        else if (scene == "water") { float q = p.Yaw + 0.9f; var o = me + new Vector3(MathF.Sin(p.Yaw), 0.6f, MathF.Cos(p.Yaw)) * 2 * p.R; cam.LookAtFromPosition(o + new Vector3(-MathF.Sin(q) * 7 * p.R, 2.2f * p.R, -MathF.Cos(q) * 7 * p.R), o); }
        else if (Main.Arg("wide") != null) { var o = me + new Vector3(MathF.Sin(p.Yaw), 0.35f, MathF.Cos(p.Yaw)) * 9 * p.R; float q = (scene == "town" ? 0 : p.Yaw) + Main.ArgF("side", 0.6f), c = Main.ArgF("wide", 24) * p.R; if (scene == "town") o = me + new Vector3(0, 0.6f, Main.ArgF("ahead", 5)) * p.R; cam.LookAtFromPosition(o + new Vector3(-MathF.Sin(q) * c, Main.ArgF("high", 0.3f) * c, -MathF.Cos(q) * c), o + Vector3.Up * 3 * p.R); }
    }
    // Read the attack clock directly so slow frames and variable charge lengths do not shift the release.
    bool released;
    void Breath()
    {
        var actor = main.Player;
        var fighter = ((Brawl)main.World.Match.Brawl)[actor.Id];
        for (int step = 0; step < 6; step++)
        {
            main._Process(World.Dt);
            float age = main.Effects.SinceBlast;
            if (age < 0.05f) released = true;
            if (released) since = age - World.Dt;
            else if (fighter.Charge >= 0) since = fighter.Charge - Tuning.AtomicCharge(actor.R);
            else if (main.World.Time < 8) continue;
            else { GD.PushError("Atomic Breath failed to charge"); busy = true; QuitGuard.Now(GetTree(), 1); return; }
            if (since + 0.001f >= times[taken]) { busy = true; Take(); return; }
        }
    }
    async void Take()
    {
        if (scene == "breath" && taken == 0) await Look.Settled(this);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        string f = pic.Replace(".png", $"_{taken}.png");
        using var image = GetViewport().GetTexture().GetImage();
        var result = image.SavePng(f);
        if (result != Error.Ok) { GD.PushError($"Saving {f} failed with {result}"); QuitGuard.Now(GetTree(), 1); return; }
        var fx = main.Effects;
        if (scene == "breath") GD.Print(FormattableString.Invariant($"BREATH {taken} at {since:F3} s, programs {Look.Compiled()}, draw {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsDraw)}"));
        GD.Print($"SHOT {f} {since:F2} s after; puffs {fx.Puffs.Count} ({fx.Puffs.Hidden} left out) in {fx.Puffs.Layers:F2} layers, dropped {fx.Puffs.Dropped}, sparks {fx.Sparks.Count}, pieces {fx.Chunks.Count}, fires {fx.Fires}, crept {fx.Crept}, columns {fx.Pillars}, falls {fx.Topples}, front {fx.Rollers}, panes {fx.Panes}, bites {fx.Chews}, wet {fx.WetOf(main.Body)}, prints {fx.WetPrints}, effects {fx.CpuMs:F2} ms on one core"); busy = false; if (++taken >= times.Length) { busy = true; QuitGuard.Now(GetTree()); }
    }
}
