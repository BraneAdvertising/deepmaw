using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using Deepmaw.Core; using Deepmaw.Core.Combat; using Godot;
namespace Deepmaw.Play;

/// <summary>
/// Acceptance: a match played from a short script instead of by a head, with films and a line of numbers for every frame. Movement is judged from a strip of moving pictures, never from one.
/// play.sh DIR "" --mode=free --r=4 "--script=wait 1; side 90; walk 0; strip stride 14 7; end"      a file name works too
/// wait S | walk DEG (0: where the camera looked at the start) | halt | run on/off | side DEG (the eye beside the hero) | pitch P | key C on/off | mouse L on/off (L, R) | tap E | play S (the newcomer plays) | strip NAME N EVERY (frames of 1/60 s; roll: the script goes on meanwhile) | shot NAME
/// food KIND LOW HIGH: walks to the nearest thing of that kind with that size over the hero's radius, until 3 radii from it | bite: goes on to it | foe SHARE DIST: puts the first rival there, that much of the hero's size | aim foe/sky/PITCH | size R: the hero has that radius | eat S: eats on by itself, following the sign, until radius S
/// Everything goes in as keys and mouse except size, foe and the eye of side. Numbers: DIR/frames.csv
/// </summary>
public partial class PlayDriver
{
    List<string> acts; int act; float actT, forward, sideBy; bool going, runs, eats; int left, gap, tick, target = -1; string film; readonly List<string> rows = new(); Vector3 lastEye; Monster mark; float aimPitch = float.NaN;
    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    bool Script(Main g, float dt)
    {
        if (acts == null) { if (Main.Arg("script") is not string s) return false; if (System.IO.File.Exists(s)) s = System.IO.File.ReadAllText(s); acts = s.Split(new[] { ';', '\n' }).Select(q => q.Trim()).Where(q => q != "" && q[0] != '#').ToList(); forward = g.Player.Yaw; rows.Add("t,r,x,y,z,speed,arm,eyeDist,room,eaten,health,pitch,fov,foeR,foeDist,sunk,stride,sole,down,wrecked,wall,inside,hidden,lookYaw,lookPitch,windows,yaw"); limit = 1e9; }
        var P = g.Player; var w = g.World; var cam = Find<ChaseCamera>(g); actT += dt; tick++;
        var body = new Vector3(P.X, P.Y + 1.35f * P.R, P.Z); if (mark == null) mark = w.Monsters.Where(m => m != P && m.Alive).OrderBy(m => (m.X - P.X) * (m.X - P.X) + (m.Z - P.Z) * (m.Z - P.Z)).FirstOrDefault(); float fd = mark == null ? -1 : MathF.Sqrt((mark.X - P.X) * (mark.X - P.X) + (mark.Z - P.Z) * (mark.Z - P.Z));
        var eyeAt = cam.GlobalPosition; if (steerT > 0) { float q = MathF.Min(dt, steerT); forward += steerBy * q; steerT -= q; }
        rows.Add(string.Create(CultureInfo.InvariantCulture, $"{w.Time:F3},{P.R:G7},{P.X:G9},{P.Y:G9},{P.Z:G9},{P.SpeedNow:G6},{cam.Arm:G7},{cam.GlobalPosition.DistanceTo(body):G7},{cam.Room:F3},{P.Eaten},{P.Health:F3},{cam.Pitch:F3},{cam.Fov:F2},{mark?.R ?? 0:G6},{fd:G6},{P.Sunk:G5},{P.Stride:G7},{Soles(g, w, P)},{w.Breaking?.Wrecked ?? 0:G6},{Wall(w, P):F2},{(w.Town?.Solid(eyeAt.X, eyeAt.Y, eyeAt.Z) == true ? 1 : 0)},{(w.Town?.Blocks(eyeAt.X, eyeAt.Y, eyeAt.Z, body.X, body.Y, body.Z) == true && HouseView.Hides(w, eyeAt, body) ? 1 : 0)},{cam.GlobalRotation.Y:F4},{cam.GlobalRotation.X:F4},{HouseView.Windows},{cam.Yaw:F4}")); if (w.Breaking != null) { if (wrecked >= 0 && w.Breaking.Wrecked > wrecked + 1e-4f && w.Time - toldAt > 0.25f) { toldAt = w.Time; Say($"HOUSE gives way at {w.Time:F2} s, its wall {Wall(w, P):F2} R from the middle of the hero, R {P.R:F1}, room {w.Breaking.Wrecked - wrecked:G3}"); } wrecked = (float)w.Breaking.Wrecked; }
        if (Main.Arg("lazy") != null) RenderingServer.RenderLoopEnabled = film != null && (left % gap <= 4 || gap < 8);   /* --lazy: only the last four pictures before each one that is kept are drawn, so that long films take a third of the time */
        if (film != null) { See(true); if (left > 0 && --left == 0) { film = null; } else if (left >= 0 && left % gap == 0) Frame(film); }
        else See(false);
        if (Find<Deepmaw.Ui.UiRoot>(this) is { } ui) { if (bare) ui.Hud.Visible = false; else if (wasBare) ui.Hud.Visible = true; wasBare = bare; }
        if (eats) { Eat(g, w, P, cam, dt); if (P.R >= aimR || !P.Alive) { eats = false; LetGo(); Next(); } return true; }
        if (playing > 0) { playing -= dt; human ??= new Core.Play.HumanPilot(w.Match, seed); human.Step(w); var c = P.In; P.In = default; Turn(cam, c.MoveX * c.MoveX + c.MoveZ * c.MoveZ > 0.01f ? MathF.Atan2(c.MoveX, c.MoveZ) : cam.Yaw, dt); Walk(cam, c.MoveX, c.MoveZ); Hold(Key.Shift, c.Run || c.Dash); Hold(MouseButton.Left, c.Bite); Hold(MouseButton.Right, c.Breath); Hold(Key.G, c.Guard); Hold(Key.E, c.Sweep); if (playing <= 0) { LetGo(); Next(); } return true; }
        if (target >= 0 && w.Food.Alive[target]) { float dx = w.Food.X[target] - P.X, dz = w.Food.Z[target] - P.Z; forward = MathF.Atan2(dx, dz); }
        cam.Yaw = forward + sideBy; if (!float.IsNaN(aimPitch)) cam.Pitch = aimPitch; if (aimFoe && mark != null) { forward = MathF.Atan2(mark.X - P.X, mark.Z - P.Z); cam.Yaw = forward + sideBy; }
        Walk(cam, going ? MathF.Sin(forward) : 0, going ? MathF.Cos(forward) : 0); Hold(Key.Shift, runs && going);
        for (int guard = 0; guard < 30; guard++) if (!One(g, w, P, cam)) break; return true;
    }
    float playing, aimR; bool aimFoe; int preyE = -1; float preyFor; readonly int[] nearE = new int[2048]; readonly Core.Play.Lead lead = new();
    void Next() { act++; actT = 0; }
    float wrecked = -1, toldAt = -1; int block = -1;
    /// <summary>Height of the lowest sole over the ground, in radii of the hero, and how many feet stand.</summary>
    static string Soles(Main g, World w, Monster P) { if (g.Body?.Mover is not { } m) return "-1,-1"; float low = 9; int down = 0; int n = P.Species == Species.Deepmaw || P.Species == Species.Ferrox ? 2 : 4; for (int i = 0; i < n; i++) { low = MathF.Min(low, m.Feet[i].Lift); if (m.Feet[i].Down) down++; } return string.Create(CultureInfo.InvariantCulture, $"{low:F3},{down}"); }
    /// <summary>From the middle of the hero to the nearest wall that still stands, in radii.</summary>
    static float Wall(World w, Monster P) { if (w.Town == null) return -1; float best = 1e9f; foreach (var b in w.Town.Buildings) if (b.H > 0) best = MathF.Min(best, Off(b, P.X, P.Z)); return best / P.R; }
    static float Off(Building b, float x, float z) { float u = MathF.Abs(x - b.X) - 0.5f * b.W, v = MathF.Abs(z - b.Z) - 0.5f * b.D; return MathF.Sqrt(MathF.Max(u, 0) * MathF.Max(u, 0) + MathF.Max(v, 0) * MathF.Max(v, 0)); }
    /// <summary>true: done, the next one in the same frame.</summary>
    bool One(Main g, World w, Monster P, ChaseCamera cam)
    {
        if (act >= acts.Count) { End(); return false; } var a = acts[act].Split(' ', StringSplitOptions.RemoveEmptyEntries); string On(int i) => a.Length > i ? a[i] : "";
        switch (a[0])
        {
            case "wait": if (actT < F(a[1])) return false; break;
            case "walk": forward += Mathf.DegToRad(a.Length > 1 ? F(a[1]) : 0); going = true; target = -1; break;
            case "steer": steerT = F(a[2]); steerBy = Mathf.DegToRad(F(a[1])) / steerT; target = -1; break;   /* DEG in S seconds, evenly, while it walks on */
            case "halt": going = false; target = -1; break;
            case "hud": bare = On(1) == "off"; break;
            case "run": runs = On(1) == "on"; break;
            case "side": sideBy = Mathf.DegToRad(F(a[1])); break;
            case "pitch": case "aim": aimFoe = On(1) == "foe"; if (!aimFoe) aimPitch = F(a[1]); break;
            case "key": Hold(Enum.Parse<Key>(a[1]), On(2) == "on"); break;
            case "tap": if (actT == 0 || actT < 0.12f) { Hold(Enum.Parse<Key>(a[1]), true); return false; } Hold(Enum.Parse<Key>(a[1]), false); break;
            case "mouse": Hold(a[1] == "L" ? MouseButton.Left : MouseButton.Right, On(2) == "on"); break;
            case "size": P.R = P.PrevR = F(a[1]); P.Mass = Growth.MassOf(P.R); P.Form = Growth.Form(P.R); break;
            case "play": playing = F(a[1]); return false;
            case "eat": aimR = F(a[1]); eats = true; return false;
            case "powers": for (int i = 0; i < 5; i++) P.Powers.SetLevel((Power)i, (int)F(a[1])); break;
            case "kin": mark = w.Monsters.FirstOrDefault(m => m != P && m.Alive && m.Species.ToString() == a[1]); if (mark == null) { Say($"no {a[1]} there"); while (act + 1 < acts.Count && !acts[act + 1].StartsWith("kin") && !acts[act + 1].StartsWith("zoom")) act++; break; } foreach (var o in w.Monsters) if (o != P && o != mark) { o.X = o.PrevX = P.X + 900 * P.R; o.Z = o.PrevZ = P.Z; } break;
            case "try":   /* KIND LOW HIGH N: walks into N things of that size, one after the other, and counts what becomes of them */
                {
                    var f = w.Food; if (heap == null) { heap = new(); told.Clear(); for (int i = 0; i < f.Count && heap.Count < 400; i++) if (f.Alive[i] && !f.Felled[i] && ((FoodKind)f.Kind[i]).ToString() == a[1] && f.Size[i] >= F(a[2]) * P.R && f.Size[i] <= F(a[3]) * P.R && w.Island.HeightAt(f.X[i], f.Z[i]) > 1) heap.Add(i); int all = heap.Count, n = (int)F(a[4]); heap = heap.Where((_, k) => k % Math.Max(1, all / n) == 0).Take(n).ToList(); tryT = -1; keepR = P.R; Say($"{all} of {a[1]} with {a[2]} to {a[3]} R"); }
                    if (heap.Count == 0) { Say($"TRY R {keepR:F2} {a[1]} {a[2]}-{a[3]} R: {string.Join(", ", told.GroupBy(x => x).Select(x => $"{x.Key} {x.Count()}"))}; height over the hero's: {string.Join(", ", high.GroupBy(x => x.Item1).Select(x => $"{x.Key} {x.Min(y => y.Item2):F2} to {x.Max(y => y.Item2):F2}"))}"); high.Clear(); heap = null; going = false; break; }
                    int e = heap[0]; if (tryT < 0) { P.R = P.PrevR = keepR; P.Mass = Growth.MassOf(keepR); P.Stomach = 0; float off = 3 * keepR + f.Size[e]; P.X = P.PrevX = f.X[e] - off; P.Z = P.PrevZ = f.Z[e]; P.Y = P.PrevY = w.Island.HeightAt(P.X, P.Z); P.Vx = P.Vz = 0; forward = P.Yaw = P.PrevYaw = MathF.PI / 2; going = true; tryT = 0; return false; }
                    forward = MathF.Atan2(f.X[e] - P.X, f.Z[e] - P.Z); tryT += 1 / 60f; if (f.Alive[e] && !f.Felled[e] && tryT < 3) return false; high.Add((!f.Alive[e] ? "eaten" : f.Felled[e] ? "falls" : "stands", (f.Top(e) - f.Y[e]) / (Growth.ModelHeight * keepR))); told.Add(!f.Alive[e] ? "eaten" : f.Felled[e] ? "falls" : f.Left[e] is > 0 and < 1 ? "bitten" : "stands"); heap.RemoveAt(0); tryT = -1; return false;
                }
            case "hunter": if (w.Match?.Hunters is { } hs && hs.All.Any(h => h.Live && h.Mood is Core.Combat.Chase.Tell or Core.Combat.Chase.Rush)) { Say($"a hunter comes at {w.Time:F1} s"); break; } if (actT < F(a[1])) return false; Say("no hunter came"); break;
            case "zoom": cam.Zoom = F(a[1]); break;
            case "foe":   /* SHARE DIST [health 0..1] [down S: lies for that long] */
                if (mark != null && w.Match?.Brawl is Brawl bw) { mark.R = mark.PrevR = F(a[1]) * P.R; mark.Mass = Growth.MassOf(mark.R); mark.Form = Growth.Form(mark.R); mark.X = mark.PrevX = P.X + MathF.Sin(forward) * F(a[2]) * P.R; mark.Z = mark.PrevZ = P.Z + MathF.Cos(forward) * F(a[2]) * P.R; mark.Y = mark.PrevY = MathF.Max(w.Island.HeightAt(mark.X, mark.Z), -1.2f * mark.R); mark.Vx = mark.Vz = mark.KnockX = mark.KnockZ = 0; if (bw[mark.Id] is { } fm) { if (a.Length > 3) fm.Health = F(a[3]); if (On(4) == "down") fm.Down = F(a[5]); } } break;
            case "food": { var f = w.Food; int best = -1; float bd = 1e18f; for (int i = 0; i < f.Count; i++) if (f.Alive[i] && ((FoodKind)f.Kind[i]).ToString() == a[1] && f.Size[i] >= F(a[2]) * P.R && f.Size[i] <= F(a[3]) * P.R) { float d = (f.X[i] - P.X) * (f.X[i] - P.X) + (f.Z[i] - P.Z) * (f.Z[i] - P.Z); if (d < bd) { bd = d; best = i; } }
                if (best < 0) { Say($"no {a[1]} of that size"); break; } if (target < 0) { target = best; Say($"to {a[1]} size {f.Size[best]:F2} = {f.Size[best] / P.R:F2} R, {MathF.Sqrt(bd):F0} m away, hero R {P.R:F2}"); } going = true; float dd = MathF.Sqrt((f.X[target] - P.X) * (f.X[target] - P.X) + (f.Z[target] - P.Z) * (f.Z[target] - P.Z)); if (f.Alive[target] && dd > 3 * P.R + f.Size[target] && actT < 60) return false; break; }
            case "chase": {   /* SECONDS: under water after the animal of the last food line, up and down as well, jaws when near; then the next one of its kind */
                var f = w.Food; if (target >= 0 && !f.Alive[target]) { int kind = f.Kind[target], best = -1; float bd = 1e18f; for (int i = 0; i < f.Count; i++) if (f.Alive[i] && f.Kind[i] == kind) { float q = (f.X[i] - P.X) * (f.X[i] - P.X) + (f.Z[i] - P.Z) * (f.Z[i] - P.Z); if (q < bd) { bd = q; best = i; } } Say($"eaten; {P.Eaten} in all"); target = best; }
                if (target >= 0) { float up = f.Y[target] - (P.Y + 1.2f * P.R), d = MathF.Sqrt((f.X[target] - P.X) * (f.X[target] - P.X) + (f.Z[target] - P.Z) * (f.Z[target] - P.Z)); going = true; Hold(Key.C, up < 0.4f * P.R); Hold(Key.Space, up > 1.2f * P.R); Hold(MouseButton.Left, d < 3.5f * P.R && actT % 0.5f < 0.15f); }
                if (actT < F(a[1])) return false; going = false; Hold(Key.C, false); Hold(Key.Space, false); Hold(MouseButton.Left, false); break; }
            case "hunt": aimFoe = mark is { Alive: true }; if (mark != null) { float d = MathF.Sqrt((mark.X - P.X) * (mark.X - P.X) + (mark.Z - P.Z) * (mark.Z - P.Z)), reach = Tuning.Reach(P.R, mark.R); going = d > 0.7f * reach; Hold(MouseButton.Left, d < 1.1f * reach && actT % 0.5f < 0.15f); } if (actT < F(a[1])) return false; going = aimFoe = false; Hold(MouseButton.Left, false); break;   /* to the first rival, jaws first, seen from side */
            case "house": { if (block < 0) { float bd = 1e18f; for (int i = 0; i < w.Town.Buildings.Count; i++) { var b = w.Town.Buildings[i]; if (b.H < F(a[1]) * P.R || b.H > F(a[2]) * P.R || i >= w.Town.Here) continue; float d = Off(b, P.X, P.Z); if (d < bd) { bd = d; block = i; } } if (block < 0) { Say("no house of that height"); break; } Say($"to a house {w.Town.Buildings[block].H:F1} m high = {w.Town.Buildings[block].H / P.R:F2} R, {bd:F0} m away"); } var h = w.Town.Buildings[block]; going = true; forward = MathF.Atan2(h.X - P.X, h.Z - P.Z); if (Off(h, P.X, P.Z) > F(a[3]) * P.R && actT < 60) return false; block = -1; break; }
            case "sea": forward = MathF.Atan2(P.X, P.Z); going = true; if (P.Depth < F(a[1]) * P.R && actT < 60) return false; break;
            case "at" when a[1] == "deep":   /* DEPTH: where the sea is so many R deep, the nearest such place */
                { float best = 1e18f, bx = 0, bz = 0; for (int k = 0; k < 48; k++) for (float far = 200; far < 60000 && far < best; far *= 1.06f) { float x = MathF.Cos(k * MathF.Tau / 48) * far, z = MathF.Sin(k * MathF.Tau / 48) * far; bool deep = true; for (int q = 0; q < 8 && deep; q++) deep = -w.Island.HeightAt(x + 6 * P.R * MathF.Cos(q * MathF.Tau / 8), z + 6 * P.R * MathF.Sin(q * MathF.Tau / 8)) > F(a[2]) * P.R; if (deep) { best = far; bx = x; bz = z; } } if (best > 1e17f) { Say($"nowhere {F(a[2])} R deep"); break; } if (w.Match?.Brawl is Brawl holds) holds.Release(P.Id); foreach (var o in w.Monsters) if (o != P) { o.X = o.PrevX = P.X + 900 * P.R; o.Z = o.PrevZ = P.Z; } /* nobody holds him or comes along */ P.X = P.PrevX = bx; P.Z = P.PrevZ = bz; P.Y = P.PrevY = -1.25f * P.R; forward = MathF.Atan2(bx, bz); Say($"deep water {best:F0} m out"); break; }
            case "at": P.X = P.PrevX = F(a[1]); P.Z = P.PrevZ = F(a[2]); P.Y = P.PrevY = MathF.Max(w.Island.HeightAt(P.X, P.Z), -1.2f * P.R); break;
            case "bite": Say($"target {(target >= 0 ? w.Food.Alive[target] ? "stands" : "gone" : "-")} eaten {P.Eaten}"); break;
            case "tell": Say($"{w.Time:F1} s R {P.R:G5} at {P.X:F0},{P.Y:F1},{P.Z:F0} v {P.SpeedNow:F1} eaten {P.Eaten} food {(target >= 0 ? w.Food.Alive[target] : null)} foe R {mark?.R:G5} {string.Join(' ', a.Skip(1))}"); break;
            case "strip": if (film == null && actT == 0 | !filmed) { film = a[1]; gap = (int)F(a[3]); left = (int)F(a[2]) * gap + 9; count = 0; filmed = true; return false; } if (film != null) return false; filmed = false; break;
            case "roll": film = a[1]; gap = (int)F(a[3]); left = (int)F(a[2]) * gap + 9; count = 0; break;   /* films while the script goes on */
            case "shot": if (!filmed) { film = a[1]; gap = 1000; left = 10; count = 0; filmed = true; return false; } if (film != null) { if (left == 1) Frame(film); return false; } filmed = false; break;
            case "order": if (mark != null && w.Match?.Brawl is Brawl ob && ob[mark.Id] is { } of && ob.Head(mark.Id) is { } head) { if (a[1] == "sweep") of.M.Powers.SetLevel(Power.Sweep, 1); if (a[1] == "ray" && of.RayLevel < 1) of.M.Powers.SetLevel(Power.Ray, 1); foreach (var pw in new[] { Power.Dash, Power.Sweep, Power.Ray }) if (P.Powers.Level(pw) < 1) P.Powers.SetLevel(pw, 1); head.Order(a[1] == "leap" ? 0 : a[1] == "ray" ? 1 : 2, of); } break;   /* the first rival: leap, ray or sweep, now */
            case "weak": if (mark != null && w.Match?.Brawl is Brawl wb && wb[mark.Id] is { } wf) { wf.Health = 0.04f; wf.Falls = Math.Max(wf.Falls, 5); w.Match.Falls[mark.Id] = Math.Max(w.Match.Falls[mark.Id], 5); } break;   /* the first rival is at its end: the next hit fells it for good, to film how a fight finishes */
            case "end": End(); return false;
            default: Say("? " + acts[act]); break;
        }
        Next(); return true;
    }
    List<int> heap; readonly List<string> told = new(); readonly List<(string, float)> high = new(); float tryT, keepR;
    float steerT, steerBy; bool filmed, bare, wasBare; int count;
    void Frame(string name) { if (left > 1000 * gap) return; DirAccess.MakeDirRecursiveAbsolute(dir); GetViewport().GetTexture().GetImage().SaveJpg($"{dir}/{name}_{count++:00}.jpg", 0.9f); }
    void End() { LetGo(); System.IO.Directory.CreateDirectory(dir); System.IO.File.WriteAllLines($"{dir}/frames.csv", rows); Finish("the script is over"); }
    /// <summary>Eats what lies about, and follows the sign when growth stands still: the way up without looking.</summary>
    void Eat(Main g, World w, Monster P, ChaseCamera cam, float dt)
    {
        var f = w.Food; lead.Step(w, P); if (preyE >= 0 && (!f.Alive[preyE] || f.Size[preyE] > P.MaxFood || (preyFor += dt) > 8)) preyE = -1;
        if (preyE < 0) { int n = f.Near(P.X, P.Z, 30 * P.R + 10, nearE, 0.1f * P.R); float b = 0; for (int k = 0; k < n; k++) { int i = nearE[k]; if (f.Size[i] > 0.97f * P.MaxFood) continue; float dx = f.X[i] - P.X, dz = f.Z[i] - P.Z, v = f.Size[i] / (MathF.Sqrt(dx * dx + dz * dz) + 2 * P.R); if (v > b) { b = v; preyE = i; } } preyFor = 0; }
        float yaw = lead.On ? MathF.Atan2(lead.X - P.X, lead.Z - P.Z) : preyE >= 0 ? MathF.Atan2(f.X[preyE] - P.X, f.Z[preyE] - P.Z) : forward; forward = yaw; Turn(cam, yaw, dt); Walk(cam, MathF.Sin(yaw), MathF.Cos(yaw)); Hold(Key.Shift, true); bool space = w.Isles?.Skies is { Out: true }; if (space && preyE >= 0) { Hold(Key.Space, f.Y[preyE] > P.Y + 0.5f * P.R); Hold(Key.C, f.Y[preyE] < P.Y - 0.5f * P.R); }
    }
}
