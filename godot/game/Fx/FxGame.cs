using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Godot;

namespace Deepmaw;

/// <summary>Pictures of the effects in the REAL game, several from one run: demo/fx_game.tscn -- --scene=atomic|wreck|launcher|jet|water --pic=file.png --times=0.1,1,3 (seconds after it happens) --r=20 --hour=15.
/// The rules play as always; only the moment is chosen.</summary>
public partial class FxGame : Node3D
{
    Main main; string scene, pic; float[] times; int taken, frames; bool busy, ready; float since = -1, waited; Vehicle v; int no; Vector3 place; bool asked; Soldier man;
    public override void _Ready()
    {
        if (Main.Arg("calm") != null) Ui.UiSettings.Flashing = false; scene = Main.Arg("scene", "atomic"); pic = Main.Arg("pic", "fx.png"); times = Main.Arg("times", "1").Split(',').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray(); float r = Main.ArgF("r", scene.StartsWith("atomic") ? 20 : 9);
        Main.Force = new() { ["shot"] = "none", ["after"] = "0" }; var rules = scene == "duel" ? Core.Modes.Setup.Duel(7) : Core.Modes.Setup.Free(7, scene == "brawl" ? 2 : scene == "gulp" || Main.Arg("prey") == "rival" ? 1 : 0); if (scene is "brawl" or "gulp" || Main.Arg("prey") == "rival") rules.Truce = 0; if (scene is "duel" or "chew") Main.Force["bot"] = "1"; rules.StartR = r; if (Main.Arg("foe") is string foe && rules.Rivals.Count > 0) rules.Rivals[0].Species = Enum.Parse<Species>(foe, true); if (Main.Arg("hero") is string who) rules.Hero = Enum.Parse<Species>(who, true); AddChild(main = new Main { Setup = new MatchSetup { Seed = 7, Hour = Main.ArgF("hour", 15), Weather = Enum.Parse<Weather>(Main.Arg("weather", "clear"), true), StartR = r, Rules = rules } }); Main.Force = null; main.ByHand(); main.SetProcess(false); main.Drive = Drive;
        var p = main.Player; if (scene is "wet" or "burst" || scene == "flesh" && Main.Arg("sea") != null) { const float a = 3.0f; float d = main.World.Island.CoastAt(a); while (main.World.Island.HeightAt(MathF.Cos(a) * d, MathF.Sin(a) * d) > (scene == "burst" ? -Main.ArgF("deep", 5) : -1.1f) * r && d < 900) d += 0.1f * r; p.X = MathF.Cos(a) * d; p.Z = MathF.Sin(a) * d; p.Yaw = MathF.Atan2(-p.X, -p.Z); } else if (scene is "water" or "atomicsea") { float a = 1.2f, d = main.World.Island.CoastAt(a) - 0.4f * r; p.X = MathF.Cos(a) * d; p.Z = MathF.Sin(a) * d; p.Yaw = MathF.Atan2(p.X, p.Z); } else if (scene is not ("duel" or "ashore")) { p.X = scene == "wade" ? Main.ArgF("x", 34) : 0; p.Z = scene is "tower" or "wade" ? Main.ArgF("z", 230) : -60; /* away from the houses: a large hero brings one down at once */ p.Yaw = Main.ArgF("yaw", 0); } p.PrevX = p.X; p.PrevZ = p.Z; p.PrevYaw = p.Yaw; p.Y = p.PrevY = main.World.Island.HeightAt(p.X, p.Z);
    }
    void Drive()
    {
        if (scene == "brawl")   // three at each other's throats, always the same way: they are put face to face and bite, nobody dies
        {
            var l = main.World.Monsters; if (main.World.Match.Brawl is not Brawl bb || l.Count < 3) return; if (!asked) { main.Effects.Staining = Main.Arg("stains") != "0"; for (int i = 1; i < 3; i++) { var o = l[i]; float a = main.Player.Yaw + (i - 1.5f) * 1.1f; o.R = o.PeakR = main.Player.R; o.Mass = main.Player.Mass; o.X = o.PrevX = main.Player.X + MathF.Sin(a) * 1.9f * o.R; o.Z = o.PrevZ = main.Player.Z + MathF.Cos(a) * 1.9f * o.R; o.Y = o.PrevY = main.World.Island.HeightAt(o.X, o.Z); o.Yaw = a + MathF.PI; } asked = true; }
            for (int i = 0; i < 3; i++) { if (bb[l[i].Id] is { } f0) f0.Health = Math.Clamp(f0.Health, 0.3f, 0.45f); } var h = l[0]; h.In = default; h.In.AimYaw = h.Yaw; h.In.Bite = true; return;
        }
        if (scene == "gulp") { var l = main.World.Monsters; if (l.Count < 2) return; var o = l[1]; var h = l[0]; h.In = default; h.In.AimYaw = h.Yaw; h.In.Bite = true; if (!asked && main.World.Time > 0.5f) { asked = true; o.R = o.PeakR = 0.42f * h.R; o.Mass = Growth.MassOf(o.R); o.X = o.PrevX = h.X + MathF.Sin(h.Yaw) * 1.1f * h.R; o.Z = o.PrevZ = h.Z + MathF.Cos(h.Yaw) * 1.1f * h.R; o.Y = o.PrevY = h.Y; } return; }
        if (scene == "duel") { foreach (var q in main.World.Monsters) q.Powers.SetLevel(Power.Ray, 3); return; }
        if (scene == "strip") { Stage1(); return; }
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
        if (scene == "wade" && since < Main.ArgF("stop", 99)) { p.In.MoveX = MathF.Sin(p.Yaw); p.In.MoveZ = MathF.Cos(p.Yaw); }   // a large hero goes through the houses, as a player does
        if (scene == "wet") { p.In.MoveX = MathF.Sin(p.Yaw); p.In.MoveZ = MathF.Cos(p.Yaw); if (since > Main.ArgF("stop", 0.9f)) p.In.MoveX = p.In.MoveZ = 0; }
        if (scene == "town") { p.Powers.SetLevel(Power.Ray, 3); float w = main.World.Time; f.Heat = w < 9 ? 1 : 0; p.In.Breath = w is > 0.8f and < 9; p.Yaw = p.In.AimYaw = Main.ArgF("yaw", 0) + 0.7f * MathF.Sin(w * 0.9f); p.In.AimPitch = 0.05f + 0.1f * MathF.Sin(w * 2.1f); }   // a fight's worth of fire, then it is left alone
        if (scene == "water") { p.Powers.SetLevel(Power.Ray, 3); f.Heat = 1; p.In.Breath = true; p.In.AimPitch = -0.35f; }
    }
    /// <summary>--scene=strip --what=car|house|hero|tank|heli|street|atomic: one moment through the player's own camera, a street's length away (web: tools/dev/fxshot.js). The victim is put there by hand, all that follows is the game's.</summary>
    readonly int[] near3 = new int[3]; Vector3 stood; int spot = -1; string What => Main.Arg("what", "tank"); float Ahead => Main.ArgF("ahead", 26 + 3 * main.Player.R); bool Beams => What is "car" or "street" || Main.Arg("ray") != null; float Aside => MathF.Min(7, 0.8f * main.Player.R);
    void Stage1()
    {
        var w = main.World; var p = main.Player; var a = w.Match.Army; float z = p.Z + Ahead, g = w.Island.HeightAt(0, z), t = w.Time; main.Eye.Yaw = Main.ArgF("cam", 0.22f); main.Eye.Pitch = Main.ArgF("tilt", What == "atomic" ? 0.15f : 0.42f); if (since < 0 || What == "house") { p.X = p.PrevX = Aside; p.Z = p.PrevZ = Main.ArgF("z", 190); p.Y = p.PrevY = w.Island.HeightAt(p.X, p.Z); z = p.Z + Ahead; g = w.Island.HeightAt(0, z); }
        if (What == "atomic") { p.Powers.SetLevel(Power.Atomic, 3); p.In.AimPitch = Main.ArgF("rise", -0.22f); if (!asked && t > 1.5f) { p.In.Atomic = asked = true; } return; }
        if (What == "car") { var c = w.Crowd; if (!asked) for (int i = 0; i < 3 && i < c.Cars; i++) { c.Cx[i] = (i - 1) * 4; c.Cz[i] = z + (i % 2) * 6; c.Cy[i] = g; c.Cv[i] = 0; c.Cyaw[i] = 0.4f * i; c.Wreck[i] = 2; /* it stands */ w.Food.Move(c.CarFood[i], c.Cx[i], g, c.Cz[i], c.Cyaw[i]); } }
        if (What is "tank" or "heli" && a != null) for (int i = 0; i < (What == "tank" ? 3 : 1); i++) { var q = a.Units[i]; if (since < 0) { if (!q.Live) { q.Live = true; q.Falling = -1; q.Food = -1; } q.Kind = What == "tank" ? Unit.Tank : Unit.Gunship; q.Target = p.Id; if (q.Food < 0 && What == "tank") q.Food = w.Food.Add(FoodKind.Tank, 0, g, z, 0, 2.8f, 0.5f); } if (since < 0 || q.Live && q.Falling < 0) { q.X = q.PrevX = What == "tank" ? (i - 1) * 7 : 0; q.Z = q.PrevZ = z + i % 2 * 9; q.Y = q.PrevY = g + (What == "tank" ? 0 : 8 + 1.9f * p.R); q.Yaw = MathF.PI; } }
        if (What == "things" && w.Furniture is { } f)   // the place where most things from recipes stand; the hero before it, and then they are hit
        {
            if (spot < 0) { int most = 0; for (int i = 0; i < f.Panels; i++) { if (Made.Recipe(f.All[i].What) == null) continue; int n = 0; for (int k = 0; k < f.Panels; k++) if (Made.Recipe(f.All[k].What) != null && MathF.Abs(f.All[k].X - f.All[i].X) + MathF.Abs(f.All[k].Z - f.All[i].Z) < 9) n++; if (n > most) { most = n; spot = i; } } GD.Print($"READY {most} things at one place"); }
            var q = f.All[spot]; if (!asked) { p.X = p.PrevX = q.X; p.Z = p.PrevZ = q.Z - 4.5f * p.R; p.Y = p.PrevY = w.Island.HeightAt(p.X, p.Z); p.Yaw = p.PrevYaw = 0; } if (t > 1.5f && !asked) { asked = true; for (int i = 0; i < f.Panels; i++) if (f.Alive[i] && MathF.Abs(f.All[i].X - q.X) + MathF.Abs(f.All[i].Z - q.Z) < 9) f.Break(w, i, 0.3f * (i % 5 - 2), 9, i % 3 == 0, p.Id); }
        }
        if (What == "bite")   // --prey=person|car|bus|rival: it stands before the jaws and the player bites; through the player's own camera
        {
            var c = w.Crowd; float from = Main.ArgF("from", 1.5f); /* later: what it stood on at the start is swallowed by then, and it bites once */ string prey = Main.Arg("prey", "car"); var b1 = w.Match.Brawl as Brawl; if (!asked) { p.X = p.PrevX = 0; p.Z = p.PrevZ = Main.ArgF("z", 190); p.Y = p.PrevY = w.Island.HeightAt(0, p.Z); p.Yaw = p.PrevYaw = 0; } p.In.AimYaw = 0;
            if (prey is "tree" or "lamp")   /* --thing=2.4: how large; it is set before the monster as the cars are, all others round it go */
            {
                var F = w.Food; float like = Main.ArgF("thing", 2.4f); if (!asked && t > from - 0.02f)
                {
                    for (int i = 0; i < F.Count; i++) if (F.Alive[i] && F.Kind[i] == (byte)(prey == "tree" ? FoodKind.Tree : FoodKind.Lamp) && (spot < 0 || MathF.Abs(F.Size[i] - like) < MathF.Abs(F.Size[spot] - like))) spot = i;
                    for (int i = 0; i < F.Count; i++) if (i != spot && F.Alive[i] && MathF.Abs(F.X[i] - p.X) + MathF.Abs(F.Z[i] - p.Z) < 5 * p.R) F.Remove(i); F.Move(spot, 0.15f * p.R, p.Y, p.Z + 1.1f * p.R + 0.5f, 0); GD.Print($"READY {prey} {spot} of {F.Size[spot]:F2}");
                }
            }
            else if (prey == "rival" && w.Monsters.Count > 1) { var o = w.Monsters[1]; o.In = default; if (!asked) { o.R = o.PeakR = Main.ArgF("size", 1) * p.R; o.Mass = Growth.MassOf(o.R); o.X = o.PrevX = 0.25f * p.R; o.Z = o.PrevZ = p.Z + 0.95f * (p.R + o.R); o.Y = o.PrevY = w.Island.HeightAt(o.X, o.Z); o.Yaw = o.PrevYaw = Main.ArgF("turned", 2.2f); } if (b1?[o.Id] is { } f1) { f1.Health = 0.8f; f1.Safe = 0; } }
            else if (c != null && prey == "person") { if (spot < 0) spot = (int)Main.ArgF("which", 7); if (t > from && since < 0.05f) { c.Fear[spot] = 0; c.X[spot] = 0.1f * p.R; c.Z[spot] = p.Z + 0.9f * p.R + 0.3f; c.Y[spot] = p.Y; } }
            else if (c != null && !asked && t > from - 0.02f) { if (spot < 0) for (int i = 0; i < c.Cars; i++) if (c.Wreck[i] == 0 && w.Food.Alive[c.CarFood[i]] && MathF.Abs(c.Cz[i] - p.Z) > 40 /* one that is still there */ && (prey == "bus" ? c.CarKind[i] == 2 : Core.Crowd.Half(c.CarKind[i]) < 2.5f)) { spot = i; break; } int k = spot; float at = p.Z + 1.1f * p.R + (prey == "bus" ? 1.4f : 1); c.Cx[k] = 0; c.Cz[k] = at; c.Cy[k] = p.Y; c.Cv[k] = 0; c.Cyaw[k] = MathF.PI / 2 + 0.25f; c.Wreck[k] = 2; w.Food.Move(c.CarFood[k], 0, p.Y, at, c.Cyaw[k]); if (since < 0) GD.Print($"READY car {k}, alive {w.Food.Alive[c.CarFood[k]]}, {at - p.Z:F1} m before it"); }
            if (from > 1.5f && !asked && t > from - 0.02f && prey is not ("rival" or "tree" or "lamp")) { var eats = w.Food; for (int i = 0; i < eats.Count; i++) if (eats.Alive[i] && (FoodKind)eats.Kind[i] is FoodKind.Lamp or FoodKind.Tree or FoodKind.Bench or FoodKind.Truck && eats.Alive[i] && MathF.Abs(eats.X[i] - p.X) + MathF.Abs(eats.Z[i] - p.Z) < 6 * p.R) eats.Remove(i); }   /* or it has a lamp post in its hand */
            if (t > from) { asked = true; p.In.Bite = since < (from > 1.5f ? 0 : 0.1f) || Main.Arg("again") != null; } return;
        }
        if (What == "sight" && w.Crowd is { } folk)   // three out of the densest crowd stand in for people who play; the first of them is aimed at
        {
            if (spot < 0) { int most = -1; for (int i = 0; i < folk.People; i++) { if (folk.X[i] is > -10 or < -30 || MathF.Abs(folk.Z[i]) > 320 || !w.Town.Paved(folk.X[i], folk.Z[i])) continue; /* the open ground on the right of the boulevard, clear of the body in the picture */ int n = 0; for (int k = 0; k < folk.People; k++) if (MathF.Abs(folk.X[k] - folk.X[i]) + MathF.Abs(folk.Z[k] - folk.Z[i]) < 6) n++; if (n > most) { most = n; spot = i; } } GD.Print($"READY {most} people at one place"); near3[0] = spot; near3[1] = near3[2] = -1; for (int j = 1; j < 3; j++) { float best = 1e9f; for (int k = 0; k < folk.People; k++) { if (k == near3[0] || k == near3[1]) continue; float d = MathF.Abs(MathF.Abs(folk.X[k] - folk.X[spot]) + MathF.Abs(folk.Z[k] - folk.Z[spot]) - 3 * j); if (d < best) { best = d; near3[j] = k; } } } stood = new Vector3(folk.X[spot], 0, folk.Z[spot]); }
            p.X = p.PrevX = MathF.Min(0, stood.X + 3 + 1.2f * p.R); p.Z = p.PrevZ = stood.Z - 5 - 2.4f * p.R; p.Y = p.PrevY = w.Island.HeightAt(p.X, p.Z); p.Yaw = p.PrevYaw = 0; p.In.AimYaw = 0; if (t > 1 && !asked && main.GetViewport().GetCamera3D() is { } seen) { asked = true; for (int j = 0; j < 3; j++) { var at = seen.UnprojectPosition(new Vector3(folk.X[near3[j]], folk.Y[near3[j]] + 0.9f, folk.Z[near3[j]])); GD.Print($"SEEN {at.X:0} {at.Y:0}"); } } for (int i = 0; i < folk.People; i++) { folk.Fear[i] = 0; } for (int j = 0; j < 3; j++) { int k = near3[j]; if (Main.Arg("plain") == null) main.Effects.Sighted(k, new Vector3(folk.X[k], folk.Y[k], folk.Z[k]), j == 0 ? 1 : j == 1 ? 1 : 0.5f, j == 0); } return;
        }
        if (What is "dash" or "stomp" or "sweep") { foreach (var k in new[] { Power.Dash, Power.Stomp, Power.Sweep }) p.Powers.SetLevel(k, 3); if (!asked) { p.X = p.PrevX = Main.ArgF("x", 0); p.Yaw = p.PrevYaw = What == "dash" ? 1.35f : 0; p.In.AimYaw = p.Yaw; } p.In.MoveX = p.In.MoveZ = 0; if (What == "dash" && asked) { p.In.MoveX = MathF.Sin(1.35f); p.In.MoveZ = MathF.Cos(1.35f); } if (t > 1.5f && !asked) { asked = true; p.In.MoveX = MathF.Sin(p.Yaw); p.In.MoveZ = MathF.Cos(p.Yaw); if (What == "dash") p.In.Dash = true; else if (What == "stomp") p.In.Stomp = true; else p.In.Sweep = true; } return; }
        if (What is "house" or "hero" && a != null && t > 1.5f && !asked) { asked = true; for (int i = 0; i < 3; i++) shells.Add(0.35f * i); }
        if (What is "tank" or "heli" && !Beams && t > 1.5f && !asked) { asked = true; for (int i = 0; i < (What == "tank" ? 3 : 1); i++) shells.Add(0.35f * i); }
        if (!Beams || t < 1.5f) return; p.Powers.SetLevel(Power.Ray, 3); ((Brawl)w.Match.Brawl)[p.Id].Heat = since < Main.ArgF("burn", What == "street" ? 3 : 1) ? 1 : 0; asked = true; p.In.Breath = since < Main.ArgF("burn", What == "street" ? 3 : 1); float high = What == "heli" ? 8 + 1.3f * p.R + 1.5f : What == "street" ? 1 : 1.2f, dy = g + high - p.Y - 1.75f * p.R; p.In.AimPitch = MathF.Atan2(dy, Ahead - 0.95f * p.R); p.In.AimYaw = What == "street" ? 0.35f * MathF.Sin(1.4f * MathF.Max(0, since)) : MathF.Atan2(-Aside, Ahead);
    }
    readonly System.Collections.Generic.List<float> shells = new();
    /// <summary>A shell on its last metres, as the army's own would come.</summary>
    void Shoot()
    {
        for (int i = shells.Count - 1; i >= 0; i--)
        {
            if (since < shells[i]) continue; shells.RemoveAt(i); var w = main.World; var p = main.Player; if (What is "tank" or "heli") { var q = w.Match.Army.Units[i]; if (!q.Flies && q.Food < 0) q.Food = w.Food.Add(FoodKind.Tank, q.X, q.Y, q.Z, 0, 2.8f, 0.5f); q.Live = true; typeof(Army).GetMethod("Kill", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(w.Match.Army, new object[] { i, q, p }); continue; } if (What == "hero") { w.Emit(EventKind.Impact, p.X + (i - 1) * 0.35f * p.R, p.ChestY + 0.2f * p.R, p.Z - 0.7f * p.R, Army.ShellBlast, -1, p.Id); continue; }
            Building best = default; float near = 1e9f; foreach (var b in w.Town.Buildings) { float d = MathF.Abs(b.Z - p.Z - Ahead) + MathF.Abs(MathF.Abs(b.X) - 20); if (b.X < 0 && d < near) { near = d; best = b; } } float x = best.X + best.W / 2 + 0.3f, y = best.Y + MathF.Min(best.H * 0.6f, 5 + p.R), zz = best.Z + (i - 1) * 4; w.Emit(EventKind.Impact, x, y, zz, Army.ShellBlast, -1, -1); w.Breaking.Strike(BlowKind.Blow, x, y, zz, x - 1, y, zz, 2.2f, -1, 60);
        }
    }
    /// <summary>Drawing programs built since the start: the same number in every picture means none was built in play.</summary>
    public static string Built() { string n = ""; foreach (var (k, w) in new[] { (RenderingServer.RenderingInfo.PipelineCompilationsCanvas, "canvas"), (RenderingServer.RenderingInfo.PipelineCompilationsMesh, "mesh"), (RenderingServer.RenderingInfo.PipelineCompilationsSurface, "surface"), (RenderingServer.RenderingInfo.PipelineCompilationsDraw, "draw"), (RenderingServer.RenderingInfo.PipelineCompilationsSpecialization, "behind") }) n += $"{w}{RenderingServer.GetRenderingInfo(k)} "; return n; }
    int seen; Building tower; Fall mass; int cut; float cutAt = 0.8f;
    /// <summary>Takes the foot of a tall tower away on the side of the boulevard, as jaws would.</summary>
    void Fell(int again)
    {
        var w = main.World; if (again == 0) { float want = Main.ArgF("tall", 70), best = 1e9f; foreach (var b in w.Town.Buildings) { float gap = MathF.Abs(b.X) - b.W / 2, bad = MathF.Abs(b.H - want) + 0.15f * MathF.Abs(b.Z + 40) + 3 * MathF.Max(0, gap - 16) + 2 * MathF.Max(0, 14 - b.W); if (bad < best) { best = bad; tower = b; } } }
        float side = -MathF.Sign(tower.X), deep = MathF.Min(0.95f, 0.5f + 0.12f * again), x = tower.X + side * tower.W * (0.5f - 0.5f * deep); int n = 0; for (float y = 5; y < 13; y += 3.5f) n += w.Breaking.Strike(BlowKind.Blow, x, tower.Y + y, tower.Z - tower.D / 2, x, tower.Y + y, tower.Z + tower.D / 2, tower.W * 0.5f * deep, main.Player.Id, 400); if (again == 0 && Main.Arg("beside") != null) { var p0 = main.Player; p0.X = p0.PrevX = tower.X + side * (tower.W / 2 + Main.ArgF("beside", 1) * p0.R + 6); p0.Z = p0.PrevZ = tower.Z + Main.ArgF("along", 2.2f) * p0.R; p0.Y = p0.PrevY = w.Island.HeightAt(p0.X, p0.Z); } GD.Print($"READY tower {tower.W:F0} x {tower.D:F0} x {tower.H:F0} m at {tower.X:F0} {tower.Z:F0}, {n} rooms taken");
    }
    bool Ready1()
    {
        var a = main.World.Match.Army; var p = main.Player; float Far(Vehicle q) => MathF.Sqrt((q.X - p.X) * (q.X - p.X) + (q.Z - p.Z) * (q.Z - p.Z));
        switch (scene)
        {
            case "duel": { if (main.World.Match.Brawl is not Brawl d) return false; string wait = Main.Arg("wait", "ray"); if (wait == "hit") { place = main.Effects.StruckAt; return main.Effects.Struck > 1; } if (wait == "tear") { if (main.Effects.Sprays > 0) place = main.Effects.Sprayed; return main.Effects.Sprays > 0; } foreach (var q in main.World.Monsters) if (d[q.Id] is { } k && (wait == "ray" ? k.Beam.Lit && k.Beam.Hit >= 0 : k.BitAt > main.World.Time - 0.04f)) return true; return false; }
            case "brawl": place = main.Effects.StruckAt; return asked && (Main.Arg("wait") != "hit" || main.Effects.Struck > 0);
            case "gulp": return asked && !main.World.Monsters[1].Alive;
            case "wade": { foreach (var q in main.World.Breaking.Falls) if (q.Rooms.Length >= 60 && main.World.Time > Main.ArgF("from", 0)) { GD.Print($"READY fall of {q.Rooms.Length} rooms at {main.World.Time:F1} s"); return true; } return false; }
            case "tower": { foreach (var q in main.World.Breaking.Falls) if (q.Rooms.Length >= 150) { mass = q; GD.Print($"READY fall of {q.Rooms.Length} rooms, {q.Tall:F0} m tall, way {q.DirX:F1} {q.DirZ:F1}, hinge {q.HingeY:F0}, sinks {q.Sinks}, straight {q.Straight}"); return true; } return false; }
            case "breath": return main.World.Match.Brawl is Brawl bc && bc[p.Id] is { Charge: >= 0 }; case "atomic": case "atomicsea": return main.Effects.SinceBlast < 0.05f;
            case "flesh": return asked;
            case "held":
            {
                string want = Main.Arg("what", "tank"); if (main.Body.Mover is { Morsels: > 0 } mv) { var meal = (FoodKind)mv.Prey(0).Kind; if (want == "soldier" ? meal == FoodKind.Person && asked : meal is FoodKind.Tank or FoodKind.Police) { GD.Print($"READY {meal} of {mv.Prey(0).Size:F1} m in the mouth, R {p.R:F1}"); return true; } }
                if (main.World.Time < cutAt) return false; float x = 0, z = 0; bool any = false; if (want == "soldier") { foreach (var q in a.Soldiers) if (q.Live && q.Down < 0) { x = q.X; z = q.Z; any = true; break; } } else if (want == "heli") { foreach (var q in a.Units) if (q.Live && q.Flies && q.Kind != Unit.Jet && q.Falling < 0) { x = 0; z = -40; q.X = q.PrevX = x; q.Z = q.PrevZ = z; q.Y = q.PrevY = main.World.Island.HeightAt(x, z) + 1.6f * p.R; any = true; break; } } else foreach (var q in a.Units) if (q.Live && !q.Flies && q.Food >= 0) { x = q.X; z = q.Z; any = true; break; }
                if (!any) return false; asked = true; cutAt = main.World.Time + 1.2f; float yaw = p.Yaw; p.X = p.PrevX = x - MathF.Sin(yaw) * 1.1f * p.R; p.Z = p.PrevZ = z - MathF.Cos(yaw) * 1.1f * p.R; return false;
            }
            case "chew": { if (main.Effects.Chews <= seen) return false; seen = main.Effects.Chews; place = main.Effects.Chewed; return main.World.Time > Main.ArgF("from", 1) && place.DistanceTo(new Vector3(p.X, p.Y + p.R, p.Z)) < 3 * p.R; }
            case "burst": case "trod": case "ashore": return asked;
            case "strip": if (What == "atomic") return main.Effects.SinceBlast < 0.05f; if (Beams) return p.In.Breath && ((Brawl)main.World.Match.Brawl)[p.Id].Beam.Lit; return asked;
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
        if (busy) return; if (frames++ < 3) { main._Process(1 / 60.0); return; } if (Beforehand.Start().IsAlive) return; /* as in a match: everything is translated first */ const float dt = 1 / 30f;
        if (!ready) { for (int i = 0; i < 40; i++) { main._Process(dt); waited += dt; if (Ready1()) { ready = true; since = scene == "breath" ? -Core.Combat.Tuning.AtomicCharge(main.Player.R) : 0; /* the whole Atomic Breath: seconds before and after it strikes */ if (scene == "breath") GD.Print($"CHARGE {-since:F2} s at R {main.Player.R:F0}"); main.Effects.Watch(); GD.Print($"TRANSLATED {Beforehand.Methods} methods in {Beforehand.Seconds:F2} s on a thread of its own, {Beforehand.Shelved} of them for lists in {Beforehand.ShelfSeconds:F2} s"); GD.Print($"READY {scene} after {waited:F1} s"); break; } } if (waited > (scene == "duel" ? 400 : 90)) { GD.Print($"ERROR {scene} did not happen in {waited:F0} s"); busy = true; QuitGuard.Now(GetTree()); } if (!ready) return; }
        while (since < times[taken]) { if (scene == "strip") Shoot(); main._Process(dt); since += dt; if (since > times[taken] - 6 && (scene is "town" or "tower")) { View(); main.Again(); } /* the smoke is held within its limit for the camera that looks: let that be this one */ } View(); main.Again(); busy = true; Take();
    }
    void View()
    {
        if (Main.Arg("nospray") != null) foreach (var one in main.GetChildren()) if (one is LipSpray drops) drops.Visible = false;
        var cam = GetViewport().GetCamera3D(); var p = main.Player; var me = new Vector3(p.X, p.Y, p.Z);
        if (Main.Arg("mark") != null && main.World.Monsters.Count > 1) { var o0 = main.World.Monsters[1]; var c0 = new Vector3(o0.X, o0.Y + 1.1f * o0.R, o0.Z); float q0 = MathF.Atan2(p.X - o0.X, p.Z - o0.Z) + Main.ArgF("mark", 0.9f); cam.LookAtFromPosition(c0 + new Vector3(MathF.Sin(q0), 0.3f, MathF.Cos(q0)) * 8 * o0.R, c0); cam.Fov = 26; }   // the bitten one, for its marks
        else if (scene is "launcher" or "jet") { var o = new Vector3(v.X, v.Y + 1.5f, v.Z); float c = scene == "jet" ? 24 : 15, q = v.Yaw + (scene == "jet" ? 2.3f : 0.9f); cam.LookAtFromPosition(o + new Vector3(MathF.Sin(q) * c, 0.3f * c, MathF.Cos(q) * c), o); }
        else if (scene == "duel" && Main.Arg("play") == null) { var m = main.World.Monsters; var u = new Vector3(m[0].X, m[0].Y, m[0].Z); var o = new Vector3(m[1].X, m[1].Y, m[1].Z); float l = u.DistanceTo(o), c = Main.ArgF("far", 1) * (0.9f * l + 5 * p.R), q = MathF.Atan2(o.X - u.X, o.Z - u.Z) + 1.35f; var mid = (u + o) / 2 + Vector3.Up * 1.2f * p.R; q += Main.ArgF("side", 0); cam.LookAtFromPosition(mid + new Vector3(MathF.Sin(q), 0.32f, MathF.Cos(q)) * c, mid); }
        else if (scene == "tower" && Main.Arg("beside") == null) { float back = Main.ArgF("far", 115), y = main.World.Island.HeightAt(0, tower.Z + back); cam.LookAtFromPosition(new Vector3(Main.ArgF("off", 5) * MathF.Sign(tower.X), y + Main.ArgF("eye", 9), tower.Z + back), new Vector3(tower.X * 0.35f, y + Main.ArgF("aim", 20), tower.Z)); }
        else if (scene == "held") { float c = Main.ArgF("far", 4.2f) * p.R, q = p.Yaw + Main.ArgF("side", 0.9f); var o = me + new Vector3(MathF.Sin(p.Yaw) * 0.6f, 1.2f, MathF.Cos(p.Yaw) * 0.6f) * p.R; cam.LookAtFromPosition(o + new Vector3(MathF.Sin(q) * c, 0.25f * c, MathF.Cos(q) * c), o); }
        else if (Main.Arg("chase") == null && (scene is "burst" or "trod") || scene == "wet" && Main.Arg("far") != null) { float c = Main.ArgF("far", 7) * p.R, q = p.Yaw + Main.ArgF("side", 1.1f); var o = me + Vector3.Up * 0.9f * p.R; var eye = o + new Vector3(MathF.Sin(q) * c, 0.22f * c, MathF.Cos(q) * c); eye.Y = MathF.Max(eye.Y, MathF.Max(0, main.World.Island.HeightAt(eye.X, eye.Z)) + 0.35f * p.R); cam.LookAtFromPosition(eye, o); }
        else if (scene == "chew") { float c = Main.ArgF("far", 3.2f) * p.R, q = p.Yaw + Main.ArgF("side", 0.9f); cam.LookAtFromPosition(place + new Vector3(MathF.Sin(q) * c, 0.12f * c, MathF.Cos(q) * c), place - Vector3.Up * 0.2f * p.R); }
        else if (scene == "wreck") { if (v.Falling >= 0 && v.Live) place = new Vector3(v.X, v.Y, v.Z); var o = place + Vector3.Up * 1.5f; float c = Main.ArgF("far", 17), q = Main.ArgF("side", 0.8f); cam.LookAtFromPosition(o + new Vector3(MathF.Sin(q) * c, 0.35f * c, MathF.Cos(q) * c), o); }
        else if (scene == "soldiers") { if (man.Live) place = new Vector3(man.X, man.Y, man.Z); var o = place + Vector3.Up * 1.1f; float c = Main.ArgF("far", 5), q = man.Yaw + Main.ArgF("side", 1.9f); cam.LookAtFromPosition(o + new Vector3(MathF.Sin(q) * c, 0.12f * c, MathF.Cos(q) * c), o); }
        else if (scene is "flesh" or "brawl" or "gulp") { float q = p.Yaw + Main.ArgF("side", 2.4f), c = Main.ArgF("far", 5) * p.R; var o = me + Vector3.Up * 0.8f * p.R; cam.LookAtFromPosition(o + new Vector3(MathF.Sin(q) * c, 0.5f * c, MathF.Cos(q) * c), o); }
        else if (scene == "water") { float q = p.Yaw + 0.9f; var o = me + new Vector3(MathF.Sin(p.Yaw), 0.6f, MathF.Cos(p.Yaw)) * 2 * p.R; cam.LookAtFromPosition(o + new Vector3(-MathF.Sin(q) * 7 * p.R, 2.2f * p.R, -MathF.Cos(q) * 7 * p.R), o); }
        else if (Main.Arg("wide") != null) { var o = me + new Vector3(MathF.Sin(p.Yaw), 0.35f, MathF.Cos(p.Yaw)) * 9 * p.R; float q = (scene == "town" ? 0 : p.Yaw) + Main.ArgF("side", 0.6f), c = Main.ArgF("wide", 24) * p.R; if (scene == "town") o = me + new Vector3(0, 0.6f, Main.ArgF("ahead", 5)) * p.R; cam.LookAtFromPosition(o + new Vector3(-MathF.Sin(q) * c, Main.ArgF("high", 0.3f) * c, -MathF.Cos(q) * c), o + Vector3.Up * 3 * p.R); }
    }
    /// <summary>--cost=1: the same standing picture with and without the stains, in turns, milliseconds each; --cost=control hides nothing and shows how far the measuring itself is off.</summary>
    async System.Threading.Tasks.Task Cost()
    {
        var with = new System.Collections.Generic.List<double>(); var without = new System.Collections.Generic.List<double>(); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        for (int round = 0; round < 24; round++) { bool on = round % 4 is 0 or 3; /* with, without, without, with: a machine that grows slower hits both alike */ if (Main.Arg("cost") == "pit") main.Effects.ShowPits(on); else main.Effects.ShowStains(on || Main.Arg("cost") == "control"); for (int i = 0; i < 6; i++) { var c = System.Diagnostics.Stopwatch.StartNew(); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); if (i >= 2) (on ? with : without).Add(c.Elapsed.TotalMilliseconds); } }
        with.Sort(); without.Sort(); GD.Print($"COST {(Main.Arg("cost") == "pit" ? $"{main.Effects.PitsNow} pits" : $"{main.Effects.StainsNow} stains")}: a picture takes {with[with.Count / 4]:F1} ms with them, {without[without.Count / 4]:F1} ms without (lower quarter of {with.Count}; medians {with[with.Count / 2]:F1} and {without[without.Count / 2]:F1})");
    }
    async void Take()
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); string f = pic.Replace(".png", $"_{taken}.png"); GetViewport().GetTexture().GetImage().SavePng(f); var fx = main.Effects;
        if (What == "bite" && main.Body?.Mover is { } mo) { var said = $"MEAL ate {(FoodKind)main.Player.Ate.Kind} {main.Player.Ate.Size:F2} at {main.Player.Ate.Time:F2}, now {main.World.Time:F2}, meals {main.Player.Meals};"; for (int i = 0; i < mo.Morsels; i++) { var e = mo.Prey(i); said += $" {(FoodKind)e.Kind} {e.Size:F2} left {e.Left:F2} at {e.At.X - main.Player.X:F1} {e.At.Y - main.Player.Y:F1} {e.At.Z - main.Player.Z:F1} food {e.Food}"; } GD.Print(said); }
        GD.Print($"PROGRAMS {Built()} at {since:F2} s"); GD.Print($"SHOT {f} {since:F2} s after; jaws met {fx.Bitten}, pieces off {fx.TornOff}, slabs {fx.SlabsNow}, pits {fx.PitsNow}; puffs {fx.Puffs.Count} ({fx.Puffs.Hidden} left out) in {fx.Puffs.Layers:F2} layers, dropped {fx.Puffs.Dropped}, sparks {fx.Sparks.Count}, pieces {fx.Chunks.Count}, fires {fx.Fires}, crept {fx.Crept}, columns {fx.Pillars}, falls {fx.Topples}, front {fx.Rollers}, panes {fx.Panes}, bites {fx.Chews}, wet {fx.WetOf(main.Body)}, prints {fx.WetPrints}, effects {fx.CpuMs:F2} ms on one core, stains {fx.StainsNow} of {fx.StainsMade} made"); busy = false; if (++taken >= times.Length) { busy = true; GD.Print($"TIME effects {fx.Average:F2} ms on average, {fx.Longest:F2} ms at most"); if (Main.Arg("cost") != null) await Cost(); QuitGuard.Now(GetTree()); }
    }
}
