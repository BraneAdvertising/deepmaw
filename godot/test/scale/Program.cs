// The way from 276 m to 5.9 km without the engine.  dotnet run -c Release --project godot/test/scale [-- grow]
using System; using System.Collections.Generic; using System.Diagnostics; using System.Linq; using System.Threading.Tasks; using Deepmaw.Core;
int bad = 0; void Check(string name, bool ok, string info) { Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {name}  {info}"); if (!ok) bad++; }
static World Sea(uint seed, float r, bool open = true) { var w = new World(seed); Scatter.Fill(w); w.Isles = new Isles(w, open); w.Add(new Monster(Species.Deepmaw, 300, 0, r) { IsPlayer = true }); return w; }
static void Hunt(World w, ref int prey)
{
    var f = w.Food; var m = w.Monsters[0]; if (prey < 0 || !f.Alive[prey] || w.Tick % 600 == 0) { prey = -1; float best = 0; for (int i = 0; i < f.Count; i++) { if (!f.Alive[i] || f.Size[i] > 0.98f * m.MaxFood || f.Size[i] < 0.1f * m.R) continue; float dx = f.X[i] - m.X, dz = f.Z[i] - m.Z, v = MathF.Pow(f.Mass[i], 0.6f) / (MathF.Sqrt(dx * dx + dz * dz) + 4 * m.R); if (v > best) { best = v; prey = i; } } }
    if (prey >= 0) { float dx = f.X[prey] - m.X, dz = f.Z[prey] - m.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 0.01f; m.In.MoveX = dx / d; m.In.MoveZ = dz / d; }
}
static (float t, float r, float hungry, int eaten, List<(float, float)> way) Grow(uint seed, float from, float to, float most)
{
    var w = Sea(seed, from); var m = w.Monsters[0]; int prey = -1, had = 0; float last = 0, hungry = 0, worst = 0, next = from; var way = new List<(float, float)>(); while (m.R < to && w.Time < most) { Hunt(w, ref prey); w.Step(); w.Events.Clear(); if (m.Eaten != had) { had = m.Eaten; last = w.Time; } if (w.Time - last > hungry) { hungry = w.Time - last; worst = m.R * 2.3f; } if (m.R >= next) { way.Add((m.R * 2.3f, w.Time)); next *= 1.5f; } }
    way.Insert(0, (worst, -1)); return (w.Time, m.R, hungry, m.Eaten, way);
}
if (args.Length > 0 && args[0] == "grow") { var a = new (float, float, float, int, List<(float, float)>)[6]; Parallel.For(0, 6, i => a[i] = Grow((uint)i + 1, 90, 2571, 3000)); foreach (var g in a) Console.WriteLine($"{g.Item1:F0} s to R {g.Item2:F0}, longest without a bite {g.Item3:F0} s, eaten {g.Item4}: {string.Join("  ", g.Item5.Select(x => $"{x.Item1:F0} m {x.Item2:F0} s"))}"); return 0; }

{ double[] web = { 276, 5914, 126728, 2715612 }; Check("the stages end at the heights of the web version", Ladder.Stages.Select((s, i) => Math.Abs(s.To * 2.3 / web[i] - 1)).Max() < 0.001, string.Join(", ", Ladder.Stages.Select(s => $"{s.Name} {s.To * 2.3f / 1000:F2} km"))); }
{
    float worst = 0, at = 0, slow = 9; bool grows = true; float v0 = 0, r0 = 0; for (float r = 60; r < 1e6f; r *= 1.001f) { float v = Growth.Speed(r), c = Growth.RateCap(r); if (v0 > 0) { float step = MathF.Abs(v / v0 - 1); if (step > worst) { worst = step; at = r; } grows &= v >= v0 * 0.9999f; } v0 = v; r0 = c; slow = MathF.Min(slow, v / r); }
    Check("speed grows with size without a step", grows && worst < 0.006f, $"largest change {worst * 100:F2} % for 0.1 % of size, at R {at:F0}; never under {slow:F2} body lengths a second");
    Check("nothing changes up to 276 m", Growth.Speed(120) == 150 && Ladder.StageOf(119.9f) == 0 && Math.Abs(Growth.Speed(120.1f) / 150 - 1) < 0.002f, $"{Growth.Speed(120):F0} m/s at 276 m, {Growth.Speed(480):F0} at 1.1 km");
}
{
    var w = Sea(5, 100); var f = w.Food; var found = new int[4096]; int wrong = 0; var r = new Rng(3); for (int k = 0; k < 400; k++) { float x = r.Range(-1, 1) * (k % 2 == 0 ? 900 : 45000), z = r.Range(-1, 1) * (k % 2 == 0 ? 900 : 45000), q = k % 2 == 0 ? r.Range(1, 80) : r.Range(100, 4000); int n = f.Near(x, z, q, found); int real = 0; for (int i = 0; i < f.Count; i++) if (f.Alive[i]) { float dx = f.X[i] - x, dz = f.Z[i] - z, rr = q + f.Size[i]; if (dx * dx + dz * dz < rr * rr) real++; } if (n != Math.Min(real, found.Length) || found.Take(n).Distinct().Count() != n) wrong++; }
    Check("both grids together find what is near, no more and no less", wrong == 0, $"{wrong} of 400 wrong, {f.Count} things");
    var i1 = w.Isles; bool dry = i1.All.All(o => w.Island.HeightAt(o.X, o.Z) > 0), apart = true; foreach (var a in i1.All) foreach (var b in i1.All) if (a != b && MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z)) < 1.3f * (a.R0 + b.R0)) apart = false;
    Check("islands stand above the water and apart from each other", dry && apart && i1.All.Count > 70, $"{i1.All.Count} islands, {i1.Islets.Count} islets, {i1.Ships.Length} ships, {i1.All.Sum(o => o.Blocks.Count)} blocks of houses, nearest {i1.All.Min(o => MathF.Sqrt(o.X * o.X + o.Z * o.Z)) / 1000:F1} km away");
    var v = Sea(5, 100); bool same = v.Food.Count == f.Count; for (int i = 0; same && i < f.Count; i++) same = v.Food.X[i] == f.X[i] && v.Food.Size[i] == f.Size[i] && v.Food.Z[i] == f.Z[i]; for (int i = 0; same && i < i1.All.Count; i++) same = i1.All[i].H.AsSpan().SequenceEqual(v.Isles.All[i].H); Check("the same seed gives the same sea", same, "");
    var plain = new World(5); Scatter.Fill(plain); var shut = Sea(5, 100, false); Check("closed, the islands are a view only: not one more thing to eat, the first island unchanged", shut.Food.Count == plain.Food.Count && shut.Island.H.AsSpan().SequenceEqual(plain.Island.H) && shut.Island.HeightAt(shut.Isles.All[0].X, shut.Isles.All[0].Z) > 0, "");
}
{
    var w = Sea(5, 520); var m = w.Monsters[0]; int before = w.Food.Alive.Take(w.Food.Count).Count(x => x); m.X = m.PrevX = 900; m.Z = 0; m.Yaw = m.PrevYaw = -MathF.PI / 2; double took = 0; for (int i = 0; i < 300 && w.Isles.HomeThere; i++) { long c0 = Stopwatch.GetTimestamp(); w.Step(); took = Stopwatch.GetElapsedTime(c0).TotalMilliseconds; w.Events.Clear(); } bool gone = !w.Isles.HomeThere; w.Step(); w.Events.Clear(); int left = 0; for (int i = 0; i < w.Food.Count; i++) if (w.Food.Alive[i] && MathF.Abs(w.Food.X[i]) < 700 && MathF.Abs(w.Food.Z[i]) < 700) left++;
    Check("at 1.2 km it swallows the island it was born on, with all that stood there", gone && left == 0 && w.Island.HeightAt(0, 0) < -50 && w.Island.Inland(0, 0) < 0 && m.Stomach > 0, $"{before - w.Food.Alive.Take(w.Food.Count).Count(x => x)} things gone in {took:F1} ms, ground {w.Island.HeightAt(0, 0):F0} m");
    var t = w.Isles.All.First(o => o.Town && o.R0 < 600); m.X = m.PrevX = t.X; m.Z = m.PrevZ = t.Z; w.Step(); w.Step(); w.Step(); Check("a town goes with its island", !w.Isles.There(t.Food) && t.Blocks.All(b => !w.Food.Alive[b.Food]) && w.Island.HeightAt(t.X, t.Z) < 0, $"{t.Blocks.Count} blocks");
    var small = Sea(5, 100); small.Monsters[0].X = 520; for (int i = 0; i < 600; i++) { small.Step(); small.Events.Clear(); } Check("a small one does not", small.Isles.HomeThere, "");
}
{ var w = Sea(5, 300); int prey = -1; for (int i = 0; i < 600; i++) { Hunt(w, ref prey); w.Step(); w.Events.Clear(); } long g0 = GC.GetAllocatedBytesForCurrentThread(); double most = 0; var sw = Stopwatch.StartNew(); for (int i = 0; i < 6000; i++) { long a = Stopwatch.GetTimestamp(); w.Step(); w.Events.Clear(); most = Math.Max(most, Stopwatch.GetElapsedTime(a).TotalMilliseconds); } double ms = sw.Elapsed.TotalMilliseconds / 6000; Check("a step stays cheap and makes no garbage", ms < 0.5 && GC.GetAllocatedBytesForCurrentThread() - g0 < 2000, $"{ms:F4} ms a step, longest {most:F2} ms, {GC.GetAllocatedBytesForCurrentThread() - g0} bytes"); }
{ var g = new (float t, float r, float hungry, int eaten, List<(float, float)> way)[4]; Parallel.For(0, 4, i => g[i] = Grow((uint)i + 1, 90, 2571, 3000)); Check("from 207 m to 5.9 km there is always something to eat", g.All(x => x.r >= 2571 && x.hungry < 30), string.Join("; ", g.Select(x => $"{x.t / 60:F1} min, longest wait {x.hungry:F0} s at {x.way[0].Item1:F0} m"))); }
Console.WriteLine(bad == 0 ? "all passed" : $"{bad} FAILED"); return bad;
