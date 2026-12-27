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
    Main main; StoryGame story; string scene; float t; bool asked; int bangs, seen; float at;
    public override void _Ready()
    {
        scene = Main.Arg("scene", "dive"); if (scene is "pistols" or "tasers" or "hangar") { AddChild(story = new StoryGame { Chapter = Core.Progress.StoryMap.Find(scene == "tasers" ? "mercy" : scene == "hangar" ? "fort" : "wanted"), Name = "Story" }); return; }
        if (scene is "finish" or "lock" or "ko") { Pair(); return; } if (scene == "breath") { Breath(); return; } if (scene == "walk") { Walk(); return; } if (scene == "town") { InTown(); return; } if (scene == "eaten") { Eaten(); return; } if (scene == "talk") { Talk(); return; } if (scene == "acts") { AddChild(new SoundActs()); return; } if (scene == "tower") { Tower(); return; } if (scene == "tread") { AddChild(new SoundTread()); return; } if (scene == "stuff") { AddChild(new SoundStuffs()); return; } if (scene == "sizes") { AddChild(new SoundSizes()); return; } if (scene == "chase") { AddChild(walk = new SurvivalGame { Setup = Setup_() }); return; } if (scene is "chew" or "guests" or "flight") { Visit(); return; } if (scene == "made") { AddChild(craft = new SurvivalGame { Setup = new MatchSetup { Seed = 7, Hour = 13, Rules = Core.Modes.Setup.Making(7) } }); return; } if (scene == "leave") { Up(); return; } if (scene == "brawl") { Brawl4(); return; } if (scene == "match") { FirstAndLast(); return; } if (scene == "star") { Way(); return; } if (scene is "farm" or "harbour" or "church" or "garden" or "lamps" or "heaps") { Visit(); return; }
        float r = Main.ArgF("r", scene == "beast" ? 0.8f : 3); var rules = Core.Modes.Setup.Free(7, 0); rules.StartR = r; AddChild(main = new Main { Setup = new MatchSetup { Seed = 7, Hour = 15, StartR = r, Rules = rules } }); main.Drive = Drive;
        var p = main.Player; var I = main.World.Island; float a = 1.2f, d = I.CoastAt(a); while (I.HeightAt(MathF.Cos(a) * d, MathF.Sin(a) * d) > -MathF.Max(Main.ArgF("deep", 14), 5 * r) && d < 3000) d += 5; p.X = p.PrevX = MathF.Cos(a) * d; p.Z = p.PrevZ = MathF.Sin(a) * d; p.Y = p.PrevY = -r; p.Yaw = p.PrevYaw = a;
        GD.Print($"PLACE {d:F0} m from the middle, water {-I.HeightAt(p.X, p.Z):F0} m deep");
    }
    void Drive()
    {
        var w = main.World; var p = main.Player; p.In = default; float s = w.Time; p.In.MoveX = MathF.Cos(0.2f * s); p.In.MoveZ = MathF.Sin(0.2f * s);
        if (scene == "dive") { float u = s % 14; p.In.Down = u is > 3 and < 8; p.In.Jump = u is > 8 and < 11.5f; if (p.Air && !asked) { asked = true; GD.Print($"LEAP at {s:F1} s, R {p.R:F1}"); } if (!p.Air) asked = false; }
        if (scene == "beast" && s > 3 && !asked) { asked = true; w.Match.Hunters.Meet(Enum.Parse<Core.Combat.Beast>(Main.Arg("kind", "GreatWhite"), true), p); foreach (var h in w.Match.Hunters.All) if (h.Live) GD.Print($"BEAST {h.Kind} {h.Length:F1} m"); }
        if (scene == "beast" && Main.Arg("staged") != null && asked)   /* the sea here is too shallow for the greatest: they turn away. Then only the order of things is played, at the places where it would happen */
        {
            int id = Array.FindIndex(w.Match.Hunters.All, q => q.Live); if (id >= 0) { var h = w.Match.Hunters.All[id]; h.Mood = s % 12 is > 5 and < 7 ? Chase.Rush : Chase.Stalk; h.T = 0; float far = h.Mood == Chase.Rush ? MathF.Max(0.5f, 7 - s % 12) : 2.2f; h.X = h.PrevX = p.X + far * h.Length * 0.6f; h.Z = h.PrevZ = p.Z; h.Y = h.PrevY = -0.05f * h.Length; void At(float when, EventKind k) { if (s % 12 >= when && (s - World.Dt) % 12 < when) w.Emit(k, h.X, 0, h.Z, h.Length, id, p.Id); } At(3, EventKind.Lunge); At(7, EventKind.Maul); if (s > 26) At(8, EventKind.Beaten); }
        }
        if (w.Match.Hunters.Bites > bangs) { bangs = w.Match.Hunters.Bites; GD.Print($"BITTEN at {s:F1} s"); }
    }
    /// <summary>chase: a survival round in which the first hunter is set on the person at 8 s and loses it at 20 s.</summary>
    SurvivalGame walk; static MatchSetup Setup_() { var su = Core.Modes.Setup.Survival(7); su.Length = Main.ArgF("length", su.Length); return new MatchSetup { Seed = 7, Hour = 21, Rules = su }; }
    void Hunted()
    {
        var g = walk.Game; if (g == null || g.Hunters.Count == 0) return; var h = g.Hunters[0]; var p = g.Person; float s = g.World.Time;
        if (Main.Arg("whole") != null)   /* a whole round: nobody eats the person, and every 40 s another hunter is set on it for 18 s, from 10, 25 and 60 m */
        {
            p.Safe = 2; int k = (int)(s / 40); float u = s % 40; h = g.Hunters[k % g.Hunters.Count]; if (u > 12 && bangs <= k) { bangs = k + 1; float far = new[] { 25f, 10, 60 }[k % 3]; h.M.X = h.M.PrevX = p.X + far; h.M.Z = h.M.PrevZ = p.Z; h.Prey = p.No; h.State = Core.Modes.Hunt.Chase; h.T = 60; GD.Print($"SEEN at {s:F1} s, {far} m"); }
            if (bangs == k + 1 && u is > 12 and < 30) { h.X = p.X; h.Z = p.Z; h.SeenAt = g.Elapsed; p.WantSprint = true; } if (u > 30 && seen <= k) { seen = k + 1; h.State = Core.Modes.Hunt.Feed; h.BlindTill = g.Elapsed + 20; GD.Print($"LOST at {s:F1} s"); } return;
        }
        if (s > 8 && !asked) { asked = true; h.M.X = h.M.PrevX = p.X + Main.ArgF("far", 25); h.M.Z = h.M.PrevZ = p.Z; h.Prey = p.No; h.X = p.X; h.Z = p.Z; h.SeenAt = g.Elapsed; h.T = 30; h.State = Core.Modes.Hunt.Chase; GD.Print($"SEEN at {s:F1} s"); }
        if (asked && s < 20) { p.Safe = 2; p.WantSprint = true; h.SeenAt = g.Elapsed; } if (s > 20 && seen == 0) { seen = 1; h.State = Core.Modes.Hunt.Feed; h.BlindTill = g.Elapsed + 60; GD.Print($"LOST at {s:F1} s"); }
    }
    /// <summary>town: a duel in the middle of the town from the first second, with the army about; the hero goes for the rival and through the houses (--r, --who).</summary>
    void InTown()
    {
        float r = Main.ArgF("r", 20); var su = Core.Modes.Setup.Duel(7, Species.Gormaul); su.Hero = Enum.Parse<Species>(Main.Arg("who", "deepmaw"), true); su.Truce = 0; su.StartR = r; su.Length = 0; su.Hunters = false; AddChild(main = new Main { Setup = new MatchSetup { Seed = 7, Hour = 15, StartR = r, Rules = su } });
        main.Drive = () =>
        {
            var w = main.World; var p = main.Player; var o = w.Match.Minds[0].M; if (!asked) { asked = true; Put(p, 40, 30); Put(o, 40 + 7 * r, 30 + 3 * r); GD.Print("IN TOWN"); } p.In = default; float dx = o.X - p.X, dz = o.Z - p.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f, s = w.Time;
            if (Main.Arg("parts") != null)   /* one thing after the other: cars in the ray, a hydrant torn off, both beaten to the ground, then they stand */
            {
                o.In = default; w.Fights[p.Id].Health = w.Fights[o.Id].Health = 1; p.Powers.SetLevel(Power.Ray, 2); if (s < 4) return; var c = w.Crowd;
                if (c != null && s < 12) { if (bangs == 0) { bangs = 1; for (int i = 0; i < 3 && i < c.Cars; i++) { c.Cx[i] = p.X + (i - 1) * 4; c.Cz[i] = p.Z + 5 * r; c.Cy[i] = w.Island.HeightAt(c.Cx[i], c.Cz[i]); c.Cv[i] = 0; c.Wreck[i] = 2; w.Food.Move(c.CarFood[i], c.Cx[i], c.Cy[i], c.Cz[i], c.Cyaw[i]); } } w.Fights[p.Id].Heat = 1; p.In.AimYaw = 0; p.In.AimPitch = MathF.Atan2(1.2f - 1.75f * r, 4 * r); p.In.Breath = s > 5; }
                if (s > 14 && seen == 0) { seen = 1; var f = w.Furniture; for (int i = 0; i < f.All.Count; i++) if (f.All[i].What == Thing.Hydrant && f.Alive[i]) { var q = f.All[i]; Put(p, q.X + 3 * r, q.Z); f.Hear(w, i, 40 << 8, w.Time); GD.Print($"HYDRANT at {s:F1} s"); break; } } if (s is > 14.5f and < 17) p.In.MoveX = -1;
                if (s > 20 && seen == 1) { seen = 2; w.Fights[p.Id].Down = w.Fights[o.Id].Down = 1.5f; GD.Print($"BEATEN at {s:F1} s"); } return;
            }
            if (p.Downed > 0) return; w.Fights[p.Id].Health = MathF.Max(w.Fights[p.Id].Health, 0.5f); if (o.Alive) w.Fights[o.Id].Health = MathF.Max(w.Fights[o.Id].Health, 0.5f);   /* nobody wins: it is to go on */
            bool round = s % 14 > 8; float a = 0.5f * s; if (d > 9 * r) round = false; (p.In.MoveX, p.In.MoveZ) = round ? (MathF.Cos(a), MathF.Sin(a)) : (dx / d, dz / d); p.In.Run = round || d > 5 * r; if (!round && d < 3.2f * r) { p.In.Bite = w.Tick % 40 < 20; p.In.Sweep = w.Tick % 300 < 3; } if (round && s % 14 > 11) p.In.Breath = true;
        };
    }
    /// <summary>walk: --who of size --r walks straight on over land (--run: runs), so that time and bass of its steps can be measured (tools/port/sound/feet.py).</summary>
    void Eaten()   /* the hero goes down the throat of one four times as large: outside, inside, outside */
    {
        float r = Main.ArgF("r", 3); var su = Core.Modes.Setup.Duel(7, Species.Gormaul); su.Hero = Species.Deepmaw; su.Truce = 0; su.StartR = r; su.Length = 0; su.Hunters = su.Army = su.Events = false; AddChild(main = new Main { Setup = new MatchSetup { Seed = 7, Hour = 15, StartR = r, Rules = su } });
        main.Drive = () => { var w = main.World; var p = main.Player; var o = w.Match.Minds[0].M; p.In = default; if (!p.Alive) return; o.R = o.PrevR = 4 * r; o.Mass = Growth.MassOf(o.R); if (!asked) { asked = true; Put(p, 30, 30); Put(o, 30 + 14 * r, 30); } o.In = default; float dx = p.X - o.X, dz = p.Z - o.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; (o.In.MoveX, o.In.MoveZ) = (dx / d, dz / d); o.In.Bite = w.Tick % 30 < 15; w.Fights[p.Id].Health = MathF.Min(w.Fights[p.Id].Health, 0.05f); w.Fights[p.Id].Safe = 0; if (w.Time > 25) w.Fights[p.Id].Down = 3; };
    }
    static float[] Line(string file) { var b = FileAccess.GetFileAsBytes(file); int at = 12; while (at + 8 < b.Length && System.Text.Encoding.ASCII.GetString(b, at, 4) != "data") at += 8 + BitConverter.ToInt32(b, at + 4); at += 8; var x = new float[Math.Max(0, (b.Length - at) / 2)]; for (int k = 0; k < x.Length; k++) x[k] = BitConverter.ToInt16(b, at + 2 * k) / 32768f; return x; }
    /// <summary>tower: the hero (--r) stands --away metres from the tallest house of the town that is not over it; at 9 s its foot is knocked out on his side and it goes over. --again: another one every 16 s. Prints what falls, how it leans and when it lies.</summary>
    void Tower()
    {
        float r = Main.ArgF("r", 8), away = Main.ArgF("away", 90); var su = Core.Modes.Setup.Duel(7, Species.Gormaul); su.Hero = Species.Deepmaw; su.Truce = 0; su.StartR = r; su.Length = 0; su.Hunters = su.Army = su.Events = false; AddChild(main = new Main { Setup = new MatchSetup { Seed = 7, Hour = 15, StartR = r, Rules = su } }); int pick = -1, blows = 0; Core.Fall seen = null; float lie = 0;
        var said = Main.Arg("say") == null ? null : Line(Main.Arg("say") + "/3.wav"); int told = 0; var piece = new float[960];   /* --say: somebody speaks beside the hero from 12 s on, the third line of talk.sh three times over */
        main.Drive = () =>
        {
            if (said != null && main.World.Time > 12) { var me = main.Player; main.Sound.Speech.Place(3, new Vector3(me.X + 5 * r, me.ChestY, me.Z), 47 * r, false); while (told < 3 * said.Length && main.World.Time > 12 + told / 48000f) { for (int i = 0; i < 960; i++) piece[i] = said[(told + i) % said.Length]; main.Sound.Speech.Hear(3, piece, 960, 48000); told += 960; } if (told >= 3 * said.Length) main.Sound.Speech.Ends(3); }
            var w = main.World; var p = main.Player; var o = w.Match.Minds[0].M; p.In = default; o.In = default; p.R = p.PrevR = r; p.Mass = Growth.MassOf(r); if (t < 9) o.X = o.PrevX = 2500; var T = w.Town;
            if (pick < 0) { float best = 0; for (int i = 0; i < T.Buildings.Count; i++) { var q = T.Buildings[i]; if (q.Down <= 0 && q.H > best && q.H < Main.ArgF("most", 150) && q.H > 2.2f * MathF.Max(q.W, q.D)) { best = q.H; pick = i; } } var b = T.Buildings[pick]; float bx = b.X + away, bz = b.Z; for (int k = 0; k < 400; k++) { float q = k * 0.21f, x = b.X + (away + 0.1f * k) * MathF.Cos(q), z = b.Z + (away + 0.1f * k) * MathF.Sin(q); bool free = true; for (int e = 0; e < 9; e++) free &= !T.Solid(x + (e % 3 - 1) * 1.6f * r, w.Island.HeightAt(x, z) + 2, z + (e / 3 - 1) * 1.6f * r); if (free) { bx = x; bz = z; break; } } Put(p, bx, bz); GD.Print(FormattableString.Invariant($"TOWER {pick}: {b.H:F0} m high, {b.W:F0} x {b.D:F0}, seen from {away:F0} m by R {r}")); }
            foreach (string b in Main.Arg("mute", "").Split(',', StringSplitOptions.RemoveEmptyEntries)) AudioServer.SetBusMute(AudioServer.GetBusIndex(b), true);
            var a = T.Buildings[pick]; if (w.Time > 9 + 1.2f * blows && blows < 5 && seen == null) { blows++; float side = a.X + a.W * 0.5f - 0.12f * blows * a.W; w.Breaking.Strike(Core.BlowKind.Blow, side, a.Y + 0.12f * a.H, a.Z - a.D * 0.5f, side, a.Y + 0.12f * a.H, a.Z + a.D * 0.5f, 0.30f * a.W, p.Id, 4000); GD.Print($"STRUCK at {w.Time:F1} s"); }
            foreach (var f in w.Breaking.Falls) if (f.Tower && f.House == pick && f != seen) { seen = f; GD.Print(FormattableString.Invariant($"LEANS at {w.Time:F2} s, {f.Tall:F0} m, {f.Rooms.Length} rooms, holds {f.Hold:F2} s")); } if (seen is { Landed: true } && lie == 0) { lie = w.Time; GD.Print(FormattableString.Invariant($"LIES at {w.Time:F2} s, turned {seen.Angle:F2}")); }
        };
    }
    /// <summary>talk: one of the own team speaks beside the hero, walks off along the street, calls by radio from far away and comes back (--say=folder with 1.wav to 4.wav: one channel, 16 bits, 48000; tools/port/sound/talk.sh). --music, --other: a stranger (no radio), --beast=gormaul --size=60: a monster speaks, --under, --fight: the rival stands beside and roars.</summary>
    void Talk()
    {
        float r = Main.ArgF("r", 3), arm = 5 * r; var su = Core.Modes.Setup.Duel(7, Species.Gormaul); su.Hero = Species.Deepmaw; su.Truce = 0; su.StartR = r; su.Length = 0; su.Hunters = su.Army = su.Events = false; AddChild(main = new Main { Setup = new MatchSetup { Seed = 7, Hour = 15, StartR = r, Rules = su } });
        var lines = new float[4][]; for (int i = 0; i < 4; i++) lines[i] = Line($"{Main.Arg("say", "")}/{i + 1}.wav");
        foreach (string b in Main.Arg("mute", "").Split(',', StringSplitOptions.RemoveEmptyEntries)) mutes += "," + b; float t0 = -1, said = -9; int line = 0, sent = 0; const int Block = 960; var block = new float[Block]; float[] starts = { 0.8f, 4.2f, 8.4f, 15.0f }; bool team = Main.Arg("other") == null, was = false, by = false, calls = Main.Arg("fight") != null;
        talk = () =>
        {
            var w = main.World; var p = main.Player; var o = w.Match.Minds[0].M; p.In = default; o.In = default; p.R = p.PrevR = o.R = o.PrevR = r; p.Mass = o.Mass = Growth.MassOf(r); if (t0 < 0) { t0 = t + 8; /* the camera flies there first */ var town = w.Town; foreach (string b in mutes.Split(',', StringSplitOptions.RemoveEmptyEntries)) AudioServer.SetBusMute(AudioServer.GetBusIndex(b), true); if (Main.Arg("alone") != null) { AudioServer.SetBusMute(AudioServer.GetBusIndex("World"), true); AudioServer.SetBusMute(AudioServer.GetBusIndex("Own"), true); AudioServer.SetBusMute(AudioServer.GetBusIndex("Music"), true); } float x0 = 0, z0 = 0; int free = -1; for (int i = 0; i < 400; i++) { float x = 5 * (i % 20) - 50, z = 5 * (i / 20) - 50, y = w.Island.HeightAt(x, z) + r; int open = 0; for (int k = 0; k < 48; k++) { float q = 0.4f + k / 48f; if (town == null || !town.Blocks(x, y, z, x + 7 * arm * MathF.Cos(q), y, z + 7 * arm * MathF.Sin(q))) open++; } if (open > free) { free = open; x0 = x; z0 = z; } } GD.Print($"OPEN {free} of 48"); Put(p, x0, z0); Put(o, x0 + (calls ? -2 : -90) * r, z0 - 2 * r); } float s = t - t0;
            float far = s < 1 ? 1 : s < 8.2f ? 1 + 5.6f * (s - 1) / 7.2f : s < 10 ? 6.6f + 61 * (s - 8.2f) / 1.8f : s < 13 ? 67.6f : s < 14.6f ? 67.6f - 63.6f * (s - 13) / 1.6f : MathF.Max(1, 4 - 0.7f * (s - 14.6f)), a = 0.9f + 0.5f * MathF.Sin(0.35f * s);
            var m = new Vector3(p.X + arm * far * MathF.Cos(a), p.ChestY, p.Z + arm * far * MathF.Sin(a)); var talks = main.Sound.Speech; by = team && far > (by ? 5.5f : 6.7f); talks.Place(7, m, 9.5f * arm, by); if (Main.Arg("beast") is { } kind) { talks.Place(7, m, 9.5f * arm, false); talks.Beast(7, Enum.Parse<Species>(kind, true), Main.ArgF("size", r)); }
            while (line < 4 && s > starts[line] + (float)sent / 48000) { int n = Math.Min(Block, lines[line].Length - sent); if (n <= 0) { talks.Ends(7); line++; sent = 0; break; } Array.Copy(lines[line], sent, block, 0, n); talks.Hear(7, block, n, 48000); sent += n; }
            var (on, radio) = talks.Is(7); if (on != was || s > said + 0.5f) { was = on; said = s; GD.Print(FormattableString.Invariant($"TALK {s:F2} s, {far:F1} arms, {(on ? radio ? "radio" : "plain" : "-")}, back {talks.Now:F2}, din {main.Sound.Mix.Din:F2}, wall {(main.Sound.Walled(m, new Vector3(p.X, p.ChestY, p.Z)) ? 1 : 0)}, {talks.State(7)}, {Engine.GetFramesPerSecond()} pictures a second")); }
        };
    }
    Action talk; string mutes = "";
    void Walk()
    {
        float r = Main.ArgF("r", 3); var su = Core.Modes.Setup.Free(7, 0); su.StartR = r; su.Hero = Enum.Parse<Species>(Main.Arg("who", "deepmaw"), true); su.Hunters = su.Army = su.Events = false; GD.Print(FormattableString.Invariant($"BIG {Core.Sound.Hearing.Of(r):F3}")); AddChild(main = new Main { Setup = new MatchSetup { Seed = 7, Hour = 15, StartR = r, Rules = su } });
        main.Drive = () => { var w = main.World; var p = main.Player; p.In = default; p.R = p.PrevR = r; p.Mass = Growth.MassOf(r); float a = 0.35f * w.Time * MathF.Min(1, 3 / r); p.In.MoveX = MathF.Cos(a); p.In.MoveZ = MathF.Sin(a); p.In.Run = Main.Arg("run") != null; foreach (var o in w.Monsters) if (o != p) o.In = default; };
    }
    /// <summary>breath: the truce ends, the first atomic breath is learnt, the ray, then the charge and its blast (--who).</summary>
    void Breath()
    {
        var who = Enum.Parse<Species>(Main.Arg("who", "deepmaw"), true); float r = Main.ArgF("r", 12); var su = Core.Modes.Setup.Duel(7, who == Species.Gormaul ? Species.Skritch : Species.Gormaul); su.Hero = who; su.Truce = 3; su.StartR = r; su.Army = su.Events = su.Hunters = false; su.Length = 0;
        AddChild(main = new Main { Setup = new MatchSetup { Seed = 7, Hour = 15, StartR = r, Rules = su } }); main.Drive = () =>
        {
            var w = main.World; var p = main.Player; var o = w.Match.Minds[0].M; p.In = default; o.In = default; float s = w.Time; if (s < 1) { p.Powers.SetLevel(Power.Atomic, 0); p.Powers.SetLevel(Power.Ray, 2); return; }
            if (s > 6 && p.Powers.Level(Power.Atomic) == 0) { p.Powers.SetLevel(Power.Atomic, 1); GD.Print($"LEARNT at {s:F1} s"); } if (s is > 14 and < 18) p.In.Breath = true; if (s > 22 && !asked) { asked = true; w.Fights.Fire(p.Id); GD.Print($"CHARGE at {s:F1} s"); } if (s is > 32 and < 33) p.Powers.SetWait(Power.Atomic, 0.05f);
        };
    }
    /// <summary>finish: --who=ferrox ends a beaten rival in its own way, over and over (--r is its size). lock: two that have their jaws in each other.</summary>
    void Pair()
    {
        var who = Enum.Parse<Species>(Main.Arg("who", "deepmaw"), true); float r = Main.ArgF("r", 4); var su = Core.Modes.Setup.Duel(7, who == Species.Gormaul ? Species.Skritch : Species.Gormaul); su.Hero = who; su.Truce = 0; su.StartR = r; su.Army = su.Events = su.Hunters = false; su.Length = 0;
        AddChild(main = new Main { Setup = new MatchSetup { Seed = 7, Hour = 15, StartR = r, Rules = su } }); main.Drive = () =>
        {
            var w = main.World; var g = w.Match; var b = w.Fights; var e = main.Player; var p = g.Minds[0].M; e.In = default; p.In = default; if (w.Time < 3) return; if (asked && w.Time < t + 9) return; if (!p.Alive) { return; } asked = true; t = w.Time; e.X = e.PrevX = 0; e.Z = e.PrevZ = 20; e.Yaw = e.PrevYaw = 0; p.X = p.PrevX = 0; p.Z = p.PrevZ = 20 + 1.5f * r; p.Yaw = p.PrevYaw = MathF.PI;
            if (scene == "ko") { b[p.Id].Health = 0.03f; b[p.Id].Safe = 0; e.In.Bite = true; asked = b[p.Id].Down > 0; t = w.Time - (asked ? 0 : 9); if (asked) GD.Print($"KO at {w.Time:F1} s"); return; } if (scene == "lock") { typeof(Brawl).GetMethod("Clash", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(b, new object[] { b[e.Id], b[p.Id] }); GD.Print($"LOCK at {t:F1} s: {b[e.Id].Lock}, for {b[e.Id].LockEnd:F1} s"); return; } g.Falls[p.Id] = 2; b[p.Id].Down = 6; b[p.Id].FallTime = 0.5f; GD.Print($"FINISH of {who} at {t:F1} s");
        };
    }
    /// <summary>match: a duel from the wade ashore to the last swallow (--who, --r, --lose), then the moment after it that the player sees.</summary>
    void FirstAndLast()
    {
        var who = Enum.Parse<Species>(Main.Arg("who", "deepmaw"), true); float r = Main.ArgF("r", 4); var su = Core.Modes.Setup.Duel(7, who == Species.Gormaul ? Species.Skritch : Species.Gormaul); su.Hero = who; su.Truce = 0; su.StartR = r; su.Army = su.Events = su.Hunters = false; AddChild(main = new Main { Setup = new MatchSetup { Seed = 7, Hour = 15, StartR = r, Rules = su } });
        main.Drive = () =>
        {
            var w = main.World; var g = w.Match; var b = w.Fights; var p = main.Player; var o = g.Minds[0].M; p.In = default; if (w.Time < 11) { o.In = default; return; } if (asked) return; asked = true; bool lose = Main.Arg("lose") != null; var (big, prey) = lose ? (o, p) : (p, o);
            big.R = 1.5f * prey.R; big.Mass = Growth.MassOf(big.R); Put(prey, big.X + 1.4f * big.R * MathF.Sin(big.Yaw), big.Z + 1.4f * big.R * MathF.Cos(big.Yaw)); g.Falls[prey.Id] = 2; b[prey.Id].Down = 6; b[prey.Id].FallTime = 0.5f; GD.Print($"LAST at {w.Time:F1} s");
        };
    }
    /// <summary>leave: just below the size at which the Earth lets go, then above it.</summary>
    void Up()
    {
        float r = 0.97f * Skies.Leaves; var su = Core.Modes.Setup.Free(7, 0); su.StartR = r; AddChild(main = new Main { Setup = new MatchSetup { Seed = 7, Hour = 15, StartR = r, Rules = su } });
        main.Drive = () => { var w = main.World; var p = main.Player; p.In = default; p.In.MoveX = 1; if (w.Time < 12 || asked) return; asked = true; p.Mass = Growth.MassOf(1.05f * Skies.Leaves); p.R = p.PrevR = 1.05f * Skies.Leaves; GD.Print($"UP at {w.Time:F1} s"); };
    }
    /// <summary>star: the end of the cosmos (core/Scale/Finale.cs), called for by hand after three seconds.</summary>
    void Way()
    {
        float r = Main.ArgF("r", 12); var su = Core.Modes.Setup.Free(7, 2); su.StartR = r; AddChild(main = new Main { Setup = new MatchSetup { Seed = 7, Hour = 15, StartR = r, Rules = su } });
        main.Drive = () => { var w = main.World; main.Player.In = default; if (w.Time < 3 || asked) return; asked = true; typeof(Core.Modes.Match).GetProperty("Finale").SetValue(w.Match, new Finale(w, main.Player)); GD.Print($"STAR at {w.Time:F1} s"); };
    }
    /// <summary>brawl: the hero and three of its size (--r) fight in one heap, ray, tail and stomp included; whoever drifts off is put back every six seconds. Is anything clipped?</summary>
    void Brawl4()
    {
        float r = Main.ArgF("r", 8); var su = Core.Modes.Setup.Free(7, 3); su.StartR = r; su.Truce = 0; AddChild(main = new Main { Setup = new MatchSetup { Seed = 7, Hour = 15, StartR = r, Rules = su } }); var w = main.World; var p = main.Player; var rnd = new Rng(5); for (int i = 0; i < Powers.Count; i++) p.Powers.SetLevel((Power)i, 2);
        main.Drive = () =>
        {
            if (w.Time > t) { t = w.Time + 6; int k = 0; foreach (var m in w.Monsters) if (m != p && m.Alive) { m.R = m.PrevR = p.R; m.Mass = Growth.MassOf(p.R); float a = 2.1f * k++; Put(m, p.X + 3.2f * p.R * MathF.Cos(a), p.Z + 3.2f * p.R * MathF.Sin(a)); foreach (var o in w.Monsters) if (o != m) w.Fights.Fight(m.Id, o.Id); } }
            Monster near = null; float best = 1e9f; foreach (var m in w.Monsters) if (m != p && m.Alive) { float q = (m.X - p.X) * (m.X - p.X) + (m.Z - p.Z) * (m.Z - p.Z); if (q < best) { best = q; near = m; } } p.In = default; if (near == null) return; float yaw = MathF.Atan2(near.X - p.X, near.Z - p.Z); p.In.AimYaw = yaw; if (best > 4 * p.R * p.R) { p.In.MoveX = MathF.Sin(yaw); p.In.MoveZ = MathF.Cos(yaw); } int beat = (int)(w.Time * 2); p.In.Bite = w.Tick % 30 == 0; p.In.Breath = beat % 12 is 8 or 9 or 10; p.In.Sweep = beat % 12 == 5; p.In.Stomp = beat % 24 == 13;
        };
    }
    /// <summary>A small one stands by a barn, the quays, a church at the full hour, in the gardens; a bigger one eats lamp after lamp, or heap after heap.</summary>
    void Visit()
    {
        float r = Main.ArgF("r", scene is "lamps" or "heaps" or "chew" ? 6 : 1); var su = Core.Modes.Setup.Free(7, 0); su.StartR = r; su.Army = su.Events = su.Hunters = false; AddChild(main = new Main { Setup = new MatchSetup { Seed = 7, Hour = Main.ArgF("hour", scene == "church" ? 10.93f : scene is "farm" or "garden" ? 7 : 14), StartR = r, Rules = su } });
        var w = main.World; var town = w.Town; var p = main.Player; string of = scene == "farm" ? "barn" : scene == "church" ? "church" : "crane"; float x = 0, z = 0;
        if (scene is "farm" or "church" or "harbour") foreach (var h in town.Buildings) if (h.Shape >= Kind.First && Kind.Of(h.Shape).Name == of) { x = h.X; z = h.Z; break; } if (scene == "flight") for (int i = 0; i < w.Crowd.Bx.Length; i++) if (w.Crowd.Sails[i] == 0) { x = w.Crowd.Bx[i]; z = w.Crowd.Bz[i]; break; } if (scene == "guests") { x = w.Crowd.HomeX[40] * 1.02f; z = w.Crowd.HomeZ[40]; } if (scene == "garden") { x = town.Edge.Lots[5].X; z = town.Edge.Lots[5].Z; }
        float d = MathF.Sqrt(x * x + z * z) + 1e-3f; Put(p, x - 22 * x / d, z - 22 * z / d); GD.Print($"PLACE {scene} {x:F0}, {z:F0}: {town.Edge.Farms} farms, harbour {town.Edge.Harbour}, {town.Edge.Lots.Count} gardens"); int n = 0;
        main.Drive = () =>
        {
            p.In = default; if (scene == "chew") { if (w.Time > t + 5) { t = w.Time; if (n++ % 2 == 0) { p.Ate = new Monster.Meal { Food = Core.Combat.Army.EatenFlyer(3), Kind = (byte)FoodKind.Tank, X = p.X, Y = p.ChestY, Z = p.Z, Size = 2, Time = w.Time }; p.Meals++; w.Emit(EventKind.Wreck, p.X, p.ChestY, p.Z, 2, 3, p.Id); } else { int f = w.Food.Add(FoodKind.Tank, p.X, p.Y, p.Z, 0, 2.4f, 0.6f); w.Food.Remove(f); w.Emit(EventKind.Eat, p.X, p.ChestY, p.Z, 2.4f, p.Id, f); } } return; }
            if (scene == "flight") { float best = 1e9f; int k = -1; for (int i = 0; i < w.Crowd.Bx.Length; i++) if (w.Crowd.Sails[i] == 0 && w.Food.Alive[w.Crowd.BoatFood[i]]) { float q = (w.Crowd.Bx[i] - p.X) * (w.Crowd.Bx[i] - p.X) + (w.Crowd.Bz[i] - p.Z) * (w.Crowd.Bz[i] - p.Z); if (q < best) { best = q; k = i; } } if (k < 0) return; float a = MathF.Atan2(w.Crowd.Bx[k] - p.X, w.Crowd.Bz[k] - p.Z); if (best > 81) { p.In.MoveX = MathF.Sin(a); p.In.MoveZ = MathF.Cos(a); p.In.Run = true; } if (w.Tick % 60 == 0) GD.Print($"BOAT {k} {MathF.Sqrt(best):F0} m away, {w.Crowd.Bv[k]:F1} m/s"); return; }
            if (scene is not ("lamps" or "heaps") || w.Time < 2 || w.Time < t) return; t = w.Time + 1.3f; if (scene == "lamps") { while (n < w.Poles.All.Count && !w.Food.Alive[w.Poles.All[n].Food]) n++; if (n < w.Poles.All.Count) { var q = w.Poles.All[n]; Put(p, q.X, q.Z); } p.In.Bite = true; return; }
            for (int i = 0; i < w.Food.Count; i++) if (w.Food.Alive[i] && w.Food.Kind[i] == (byte)FoodKind.Debris) { Put(p, w.Food.X[i], w.Food.Z[i]); return; } w.Food.Add(FoodKind.Debris, p.X, p.Y, p.Z + 1, 0, 0.45f * p.R);
        };
    }
    void Put(Monster p, float x, float z) { p.X = p.PrevX = x; p.Z = p.PrevZ = z; p.Y = p.PrevY = main.World.Island.HeightAt(x, z); }
    /// <summary>made: --made="a fast car|a ticking clock": one after the other is made before a person whom nobody can hurt; after 4 s it is driven off, 4 s later it stands again.</summary>
    SurvivalGame craft; float madeAt = -1; int made; Core.Modes.Maker.Made last;
    void Makes()
    {
        if (craft.Game == null || craft.Maker == null) return; var p = craft.Game.Person; p.Safe = 99; foreach (var h in craft.Game.Hunters) { h.M.X = h.M.PrevX = p.X + 260; h.M.Z = h.M.PrevZ = p.Z; } if (craft.Sound is not { } s || t < 4) return; var says = Main.Arg("made", "a fast car").Split('|');
        if (madeAt < 0 || t > madeAt + 11) { if (last != null) last.Body.Gone = true; last = null; if (made >= says.Length) { made = 999; return; } madeAt = t; craft.Maker.Charge = 999; string w = says[made++]; int n = craft.Maker.Count; var r = craft.Maker.Make(p, w, p.X + 5, p.Y, p.Z + 1, 0, out _); if (craft.Maker.All.Count > 0) last = craft.Maker.All[^1]; GD.Print($"MADE {w}: {r}, at {t:F1} s"); }
        float u = t - madeAt; if (last != null && !last.Body.Gone && u is > 4 and < 8) { float v = u < 7 ? 14 * MathF.Min(1, (u - 4) / 1.5f) : 14 * (8 - u); last.Body.Speed = new(0, last.Body.Speed.Y, v * (((int)(2 * (u - 4)) & 1) == 0 ? 1 : -1)); }   /* to and fro, so that it stays near */
    }
    public override void _Process(double delta)
    {
        if (craft != null) { t += (float)delta; Makes(); return; }
        if (talk != null) { t += (float)delta; talk(); return; } if (walk != null) { Hunted(); return; }
        if (scene is "match" or "star" && main?.World?.Match is { Ending: not Core.Modes.Ending.None } M) { if (at == 0) GD.Print($"END {M.Ending} at {main.World.Time:F1} s"); at += (float)delta; if (main.ProcessMode != ProcessModeEnum.Disabled && !main.Closing(delta) && at > 3.5f) { main.ProcessMode = ProcessModeEnum.Disabled; GD.Print("PAGE"); } if (at > 9) QuitGuard.Now(GetTree()); }
        if (story == null) return; t += (float)delta; if (story.Run is not { } run) return; if (run.Scene != null) run.Skip(); if (scene == "hangar") { if (run.Playing && !asked) { asked = true; run.Fort.Stage(); at = t + 4; } if (at > 0 && t > at) { at = -1; run.Fort.Open(); GD.Print($"HANGAR 9 opens at {t:F1} s"); } return; } if (scene == "tasers" && run.Playing && run.Hospital is { } h) { if (!asked) { asked = true; var (x, z) = h.Of(0, -8); var m = run.Hero; m.X = m.PrevX = x; m.Z = m.PrevZ = z; m.Y = m.PrevY = h.Lot.Y + 0.1f; } if (h.Zaps.Count > 0) { bangs++; if (bangs % 5 == 1) GD.Print($"TASER {bangs} at {t:F1} s"); } return; } if (run.Police is not { } P) return; if (P.Bangs.Count > 0) { bangs += P.Bangs.Count; if (bangs - seen >= 5 || seen == 0) { seen = bangs; GD.Print($"PISTOLS {bangs} shots by {t:F0} s"); } }
    }
}
