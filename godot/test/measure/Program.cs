// The port's numbers by size, taken as tools/dev/measures.js takes the web's (docs/WEB_MEASURES.md): dotnet run -c Release --project godot/test/measure -- move|swim|eat|reach|ray|people|cars|eye|back|long [number]|breath [seeds]   A measuring tool without checks: tools/port/all.sh runs it only when named.
using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using System.Numerics; using Deepmaw.Core; using Deepmaw.Core.Body; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes; using Deepmaw.Core.Play; using Deepmaw.Tests; using MathF = System.MathF;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; string part = args.Length > 0 ? args[0] : "move"; const float Dt = World.Dt; var sizes = new[] { 0.3f, 0.6f, 1, 2, 4, 8, 20, 50, 100, 300, 1000, 1e4f, 1e5f, 1e6f };
World Flat(float r) => new(5);
(World, Match) Play(float r, uint seed = 7, int rivals = 0) { var s = Setup.Free(seed, rivals); s.StartR = r; s.Far = true; s.Army = false; s.Events = false; var w = new World(new MatchSetup { Seed = seed, StartR = r, Rules = s }); Populate.Town(w); w.Isles ??= new Isles(w, true); var g = w.Match = new Match(w, s, new Brawl(), w.Town); return (w, g); }
void Hold(Monster m, float r) { m.R = m.PrevR = r; m.Mass = Growth.MassOf(r); m.Stomach = 0; m.Form = Growth.Form(r); }

if (part == "move") foreach (float r in sizes)
{
    if (r > 120) { var (w1, g1) = Play(r); var h = g1.Hero; float way1 = 0; for (int i = 0; i < 60 * 8; i++) { Hold(h, r); h.In = default; h.In.MoveZ = 1; float x = h.X, z = h.Z; w1.Step(); w1.Events.Clear(); if (i >= 240) way1 += MathF.Sqrt((h.X - x) * (h.X - x) + (h.Z - z) * (h.Z - z)); } Console.WriteLine($"R {r}: in the match, 4 s: {way1 / 4:G4} m/s = {way1 / 4 / r:F2} R/s, water {h.Depth / r:F2} R deep; cadence {h.Species} "); continue; }
    foreach (bool run in new[] { false, true })
    {
        var w = Flat(r); var m = w.Add(new Monster(Species.Deepmaw, 0, 0, r)); m.IsPlayer = true; var rig = BodyChecks.Load($"{BodyChecks.Root()}/assets/kaiju/deepmaw_f{Growth.Form(r)}.glb", Species.Deepmaw); var mv = new Mover(rig, Species.Deepmaw); var g = new Level0(); float t90 = -1, full = 0; var v = new List<float>();
        void One(float a, bool go) { Hold(m, r); m.In = default; if (go) { m.In.MoveX = MathF.Sin(a); m.In.MoveZ = MathF.Cos(a); m.In.Run = run; } m.Step(w, Dt); w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; mv.Update(m, g, m.X, Island.Plate, m.Z, m.Yaw, r, Dt); }
        for (int i = 0; i < 90; i++) One(0, false); for (int i = 0; i < 240; i++) { One(0, true); v.Add(m.SpeedNow); } full = v.Skip(120).Average(); t90 = v.FindIndex(x => x >= 0.9f * full) * Dt;
        float way = 0, lift = 0, lo = 9, hi = -9; int none = 0, both = 0, steps = 0, n = 300; var was = new bool[2]; bool begun = false; int head = Array.FindIndex(rig.Names, q => q.ToLowerInvariant() == "head");
        for (int i = 0; i < n; i++) { float x = m.X, z = m.Z; One(0, true); way += MathF.Sqrt((m.X - x) * (m.X - x) + (m.Z - z) * (m.Z - z)); int down = 0; for (int k = 0; k < 2; k++) { var l = rig.Limbs[k]; ref var f = ref mv.Feet[k]; var ball = mv.ToWorld(mv.Pose.P[l.End] + Vector3.Transform(f.Roll < 0 ? new Vector3(0, -l.Home.Y, 0) : l.Ball, mv.Pose.Q[l.End])); float gap = (ball.Y - Island.Plate) / r; bool on = gap < 0.03f; if (on) down++; if (on && !was[k] && begun) steps++; was[k] = on; lift = MathF.Max(lift, gap); } begun = true; if (down == 0) none++; if (down == 2) both++; if (head >= 0) { float y = (mv.ToWorld(mv.Pose.P[head]).Y - Island.Plate) / r; lo = MathF.Min(lo, y); hi = MathF.Max(hi, y); } }
        float turn = -1; for (int i = 0; i < 360; i++) { One(MathF.PI, true); if (turn < 0 && MathF.Abs(Num.AngDiff(m.Yaw, MathF.PI)) < 0.2f) turn = i * Dt; }
        string dash = ""; if (r >= 2.2f && !run) { var (dw, dg) = Play(r); var h = dg.Hero; int lv = r >= 11 ? 3 : r >= 5.5f ? 2 : 1; for (int i = 0; i < 120; i++) { Hold(h, r); h.In = default; h.In.MoveZ = 1; dw.Step(); dw.Events.Clear(); } h.Powers.SetLevel(Power.Dash, lv); h.Powers.SetWait(Power.Dash, 0); float x = h.X, z = h.Z, top = 0; for (int i = 0; i < 96; i++) { Hold(h, r); h.In = default; h.In.MoveZ = 1; h.In.Dash = i == 0; float px = h.X, pz = h.Z; dw.Step(); dw.Events.Clear(); top = MathF.Max(top, MathF.Sqrt((h.X - px) * (h.X - px) + (h.Z - pz) * (h.Z - pz)) / Dt); } dash = $"; dash level {lv}: top {top:F1} m/s, {MathF.Sqrt((h.X - x) * (h.X - x) + (h.Z - z) * (h.Z - z)) / r:F1} R in 1.6 s"; }
        Console.WriteLine($"R {r} {(run ? "run " : "walk")}: {way / 5:F2} m/s = {way / 5 / r:F2} R/s; 90 % {t90:F2} s; about {turn:F2} s; steps {steps / 5f:F1}, way {way / Math.Max(1, steps) / r:F2} R; none down {100 * none / n} %, both {100 * both / n} %; lift {lift:F2} R, head {hi - lo:F2} R{dash}");
    }
}
if (part == "swim") foreach (float r in sizes.Where(x => x <= 1000)) foreach (bool run in new[] { false, true })
{
    var (w, g) = Play(r); var m = g.Hero; float a0 = 0, best = 0; for (float a = 0; a < 6.28f; a += 0.1f) { float d = 9e9f; for (float q = 700; q < 1300 + 40 * r; q += 50 + r) d = MathF.Min(d, -w.Island.HeightAt(MathF.Cos(a) * q, MathF.Sin(a) * q)); if (d > best) { best = d; a0 = a; } }
    float cx = MathF.Cos(a0), cz = MathF.Sin(a0); m.X = m.PrevX = cx * (700 + 3 * r); m.Z = m.PrevZ = cz * (700 + 3 * r); m.Y = m.PrevY = -0.7f * r; m.Yaw = m.PrevYaw = MathF.Atan2(cx, cz); float Sec(float s, bool down) { float way = 0; int n = (int)(s * 60); for (int i = 0; i < n; i++) { Hold(m, r); m.In = default; m.In.MoveX = cx; m.In.MoveZ = cz; m.In.Run = run; m.In.Down = down; float x = m.X, z = m.Z; w.Step(); w.Events.Clear(); way += MathF.Sqrt((m.X - x) * (m.X - x) + (m.Z - z) * (m.Z - z)); } return way / s; }
    Sec(3, false); float v = Sec(3, false), deep = m.Depth / r; Sec(4, false); float late = Sec(1, false); Sec(3, true); float dive = Sec(2, true); Console.WriteLine($"R {r} {(run ? "run " : "swim")}: after 3 s {v:G4} m/s = {v / r:F2} R/s; after 10 s {late / r:F2} R/s; dived {dive / r:F2} R/s (sunk {m.Sunk / r:F1} R); water {deep:F1} R deep, walk {Growth.Speed(r) / r:F2}");
}
if (part == "eat")
{
    var town = new World(new MatchSetup { Seed = 7, Rules = Setup.Free(7, 0) }); Populate.Town(town); var f0 = town.Food; var list = new List<(FoodKind K, float S, byte F, string N)>(); foreach (var q in Enumerable.Range(0, f0.Count).Where(i => f0.Kind[i] < 13).GroupBy(i => (f0.Kind[i], f0.Kind[i] == (byte)FoodKind.Tree ? f0.Size[i] < 1 ? 0 : 1 + (int)(f0.Size[i] / 1.3f) : (int)(f0.Size[i] * 4)))) { var z = q.OrderBy(i => f0.Size[i]).ToArray(); int e = z[z.Length / 2]; list.Add(((FoodKind)f0.Kind[e], f0.Size[e], f0.Form[e], $"{(FoodKind)f0.Kind[e]} x{z.Length}")); }
    foreach (var (k, s, form, name) in list.OrderBy(x => x.K).ThenBy(x => x.S)) { var line = new List<string>(); foreach (float r in new[] { 0.3f, 0.6f, 1, 2, 4, 8, 20 }) line.Add(Try(k, s, form, r, false) + (Try(k, s, form, r, true) is var b && b != line.LastOrDefault() ? "/" + b : "")); Console.WriteLine($"{name,-14} size {s,5:F2} top {(k is FoodKind.Tree or FoodKind.Lamp ? 2.2f : 0.9f) * s,5:F1} m fit {Food.Fit(k, s, form),5:F2} | {string.Join(" | ", line.Select(x => $"{x,-5}"))}"); }
    string Try(FoodKind k, float s, byte form, float r, bool bite)
    {
        var w = Flat(r); var m = w.Add(new Monster(Species.Deepmaw, 0, 0, r)); m.IsPlayer = true; w.Fights = null; int e = w.Food.Add(k, 0, Island.Plate, 3.2f * r + 1.5f * s, 0, s); w.Food.Form[e] = form; m.Y = Island.Plate; bool fell = false, nib = false; float z0 = w.Food.Z[e];
        for (int i = 0; i < 60 * 6; i++) { Hold(m, r); m.In = default; m.In.MoveZ = 1; if (bite && i % 40 == 0) { m.In.Bite = true; m.Biting = 0.25f; } m.Step(w, Dt); foreach (var q in w.Events) { if (q.Kind == EventKind.Nibble) nib = true; if (q.Kind == EventKind.Fell) fell = true; } w.Events.Clear(); if (!w.Food.Alive[e]) return (fell ? "K" : "") + (nib ? "bites" : "S"); if (m.Z > z0 + 1.5f * r + s) break; }
        return fell ? nib ? "Kbites" : "K" : nib ? "part" : m.Z > z0 ? "-" : "W";
    }
}
if (part == "reach") foreach (float r in new[] { 0.3f, 0.6f, 1, 2, 4, 8, 20, 50 })
{
    var row = new List<string>(); foreach (float share in new[] { 0.2f, 0.9f }) foreach (float ang in new[] { 0f, 45, 90, 180 }) { float far = 0; for (float d = 0.1f; d < 4; d += 0.05f) { var w = Flat(r); var m = w.Add(new Monster(Species.Deepmaw, 0, 0, r)); m.IsPlayer = true; m.Y = Island.Plate; float s = share * 1.25f * r / 1f, a = ang * MathF.PI / 180; int e = w.Food.Add(FoodKind.Animal, MathF.Sin(a) * d * r, Island.Plate, MathF.Cos(a) * d * r, 0, s); if (w.Food.Fit(e) > m.MaxFood) { w.Food.Size[e] = s *= 0.95f * m.MaxFood / w.Food.Fit(e); } m.Step(w, Dt); if (!w.Food.Alive[e]) far = d; } row.Add($"{far:F2}"); }
    Console.WriteLine($"R {r}: small thing, ahead 45 90 behind: {string.Join(" ", row.Take(4))} R; large thing: {string.Join(" ", row.Skip(4))} R");
}
if (part == "ray") foreach (float r in new[] { 4f, 8, 20, 50, 120, 300, 1000, 1e4f, 1e5f, 1e6f })
{
    var line = new List<string>(); int lv = r >= 12 ? 3 : r >= 6.5f ? 2 : 1; foreach (var (n, pitch, yaw) in new[] { ("level", 0f, 0f), ("up", 1.5f, 0f), ("down", -1.5f, 0f), ("side", 0f, 1f) })
    {
        var (w, g) = Play(r); var h = g.Hero; h.Powers.SetLevel(Power.Ray, lv); float lit = -1, far = 0, jit = 0, p0 = 0, y0 = 0; bool wall = false; var b = (Brawl)g.Brawl; Fighter a = null; float yaw0 = h.Yaw;
        for (int i = 0; i < 200; i++) { Hold(h, r); h.In = default; h.In.Breath = true; h.In.AimYaw = yaw0 + yaw; h.In.AimPitch = pitch; w.Step(); w.Events.Clear(); a = b[h.Id]; if (a.Beam.Lit) { if (lit < 0) lit = i * Dt; far = MathF.Max(far, a.Beam.Length); wall |= a.Beam.Wall; if (i > 130) jit = MathF.Max(jit, 57.3f * (MathF.Abs(a.AimPitch - p0) + MathF.Abs(Num.AngDiff(a.AimYaw, y0)))); p0 = a.AimPitch; y0 = a.AimYaw; } }
        line.Add($"{n}: from {lit:F2} s, {far / r:F1} R{(wall ? " (a house)" : "")}, pitch {57.3f * p0:F0}, yaw {57.3f * Num.AngDiff(yaw0, y0):F0}, jitter {jit:F2}");
    }
    Console.WriteLine($"R {r} level {lv}, full strength to {Tuning.RayLength(r, lv) / r:F1} R | {string.Join(" | ", line)}");
}
if (part == "people") foreach (float r in args.Length > 1 ? args[1].Split(",").Select(float.Parse).ToArray() : new[] { 0.3f, 0.6f, 1, 2, 4, 8, 20 })
{
    var (w, g) = Play(r); var m = g.Hero; var c = w.Crowd; m.X = m.PrevX = 40; m.Z = m.PrevZ = 40; float yaw = 0.8f, lx = m.X, lz = m.Z; var seen = new HashSet<int>(); var ran = new Dictionary<int, float>(); var fast = new List<float>(); var slow = new List<float>(); int ate = 0, crushed = 0, inside = 0, live = 0; float went = 0; var close = new HashSet<int>(); for (int k = 0; k < c.People; k++) if (w.Food.Alive[c.PersonFood[k]]) { live++; if (c.Inside[k] != 0) inside++; }
    for (int i = 0; i < 3600; i++)
    {
        Hold(m, r); m.In = default; m.In.MoveX = MathF.Sin(yaw); m.In.MoveZ = MathF.Cos(yaw); float ox = m.X, oz = m.Z; w.Step(); went += MathF.Sqrt((m.X - ox) * (m.X - ox) + (m.Z - oz) * (m.Z - oz)); foreach (var e in w.Events) if (e.Kind == EventKind.Eat && e.Actor == m.Id && e.Target >= 0 && e.Target < w.Food.Count && w.Food.Kind[e.Target] == (byte)FoodKind.Person) ate++; else if (e.Kind == EventKind.Crush && e.Actor == m.Id && e.Target >= 0 && e.Target < w.Food.Count && w.Food.Kind[e.Target] == (byte)FoodKind.Person) crushed++; w.Events.Clear(); if (i % 6 == 0) for (int k = 0; k < c.People; k++) if (w.Food.Alive[c.PersonFood[k]] && c.Inside[k] == 0 && MathF.Abs(c.X[k] - m.X) < 1.65f * r && (c.X[k] - m.X) * (c.X[k] - m.X) + (c.Z[k] - m.Z) * (c.Z[k] - m.Z) < 2.72f * r * r) close.Add(k);
        if (i % 60 == 0) { float home = MathF.Sqrt(m.X * m.X + m.Z * m.Z); if (home > 260) yaw = MathF.Atan2(-m.X, -m.Z); else if (MathF.Sqrt((m.X - lx) * (m.X - lx) + (m.Z - lz) * (m.Z - lz)) < 0.3f * Growth.Speed(r)) yaw += 1.9f; lx = m.X; lz = m.Z; }
        if (i % 6 == 0) for (int k = 0; k < c.People; k++) { if (!w.Food.Alive[c.PersonFood[k]] || c.Inside[k] != 0) continue; float d = MathF.Sqrt((c.X[k] - m.X) * (c.X[k] - m.X) + (c.Z[k] - m.Z) * (c.Z[k] - m.Z)); if (d > MathF.Min(400, 40 + 14 * r + 120)) continue; seen.Add(k); float v = MathF.Sqrt(c.Vx[k] * c.Vx[k] + c.Vz[k] * c.Vz[k]); bool run = c.Doing[k] is Deed.Run or Deed.Panic; if (run && !ran.ContainsKey(k)) ran[k] = d; if (v > 0.2f && i % 60 == 0) (run ? fast : slow).Add(v); }
    }
    float Q(IEnumerable<float> a, float q) { var b = a.OrderBy(x => x).ToArray(); return b.Length == 0 ? -1 : b[(int)(q * (b.Length - 1))]; } Console.WriteLine($"R {r}: people near {seen.Count}, ran {ran.Count}, at {Q(ran.Values, 0.1f):F0} {Q(ran.Values, 0.5f):F0} {Q(ran.Values, 0.9f):F0} m; walk {Q(slow, 0.5f):F1}, run {Q(fast, 0.1f):F1} {Q(fast, 0.5f):F1} {Q(fast, 0.95f):F1} m/s; eaten {ate}, trodden {crushed}, once within the web's 1.65 R {close.Count}; way {went:F0} m; town: {live} people, {inside} of them indoors at the start, {Enumerable.Range(0, c.People).Count(k => w.Food.Alive[c.PersonFood[k]] && c.Inside[k] == 2)} at the end; hero {Growth.Speed(r):F1} m/s");
}
if (part == "cars") foreach (float r in new[] { 0.6f, 1, 2, 4 })
{
    int n = 0, moved = 0, eaten = 0, hurt = 0; var (w, g) = Play(r); var c = w.Crowd; var m = g.Hero; for (int k = 0; k < c.Cars && n < 24; k += 7) { int e = c.CarFood[k]; if (!w.Food.Alive[e]) continue; n++; float x0 = c.Cx[k], z0 = c.Cz[k], y0 = c.Cyaw[k]; m.X = m.PrevX = x0 + 3.5f + 2 * r; m.Z = m.PrevZ = z0; m.Y = Island.Plate; int left = 0; for (int i = 0; i < 150; i++) { Hold(m, r); m.In = default; float dx = c.Cx[k] - m.X, dz = c.Cz[k] - m.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; m.In.MoveX = dx / d; m.In.MoveZ = dz / d; float bx = c.Cx[k], bz = c.Cz[k], by = c.Cyaw[k]; w.Step(); w.Events.Clear(); if (!w.Food.Alive[e]) { eaten++; break; } if (w.Food.Felled[e]) hurt++; if (d < 1.5f * r + 2.5f && MathF.Abs(Num.AngDiff(by, c.Cyaw[k])) > 0.02f) left++; } if (left > 3) moved++; }
    Console.WriteLine($"R {r}: {n} cars walked into: eaten {eaten}, turned or pushed {moved}, lying {hurt}");
}
if (part == "eye") foreach (float r in sizes) { var e = new EyeArm(); e.Step(r, 1, 1, Dt); Console.WriteLine($"R {r}: eye {e.Full / r:F2} R"); }
if (part == "back") foreach (var (kind, n) in new[] { (ModeKind.Free, 3), (ModeKind.Feast, 0), (ModeKind.Duel, 1) })
{
    var s = kind == ModeKind.Free ? Setup.Free(7, 3) : kind == ModeKind.Feast ? Setup.Feast(7) : Setup.Duel(7); var w = new World(new MatchSetup { Seed = 7, StartR = s.StartR, Rules = s }); Populate.Town(w); w.Isles ??= new Isles(w, s.Far); var g = w.Match = new Match(w, s, new Brawl(), w.Town); int n0 = w.Monsters.Count(m => m.Alive); var v = w.Monsters.FirstOrDefault(m => m != g.Hero); if (v == null) { Console.WriteLine($"{kind}: no rival"); continue; }
    v.Alive = false; w.Emit(EventKind.Death, v.X, v.Y, v.Z, v.R, 0, v.Id); int most = 0; for (int i = 0; i < 60 * 300 && g.Ending == Ending.None; i++) { g.Hero.God = true; w.Step(); w.Events.Clear(); if (i > 5) most = Math.Max(most, w.Monsters.Count(m => m.Alive)); } Console.WriteLine($"{kind}: {n0} alive, one swallowed, most alive in the next {w.Time:F0} s: {most}, ending {g.Ending}");
}
// ten matches of ten minutes over the modes, each played twice: errors, numbers that are none, somebody stuck, memory, and whether both plays end in the same sum
if (part == "long")
{
    var plan = new List<(string Name, Func<Setup> S, float Quick)>
    {
        ("duel deepmaw-ferrox R 2.2", () => With(Setup.Duel(11, Species.Ferrox), Species.Deepmaw, 2.18f), 0), ("duel skritch-gormaul brutal R 12", () => With(Setup.Duel(12, Species.Gormaul, Level.Brutal), Species.Skritch, 12), 0),
        ("feast gormaul R 1.1", () => With(Setup.Feast(13), Species.Gormaul, 1.1f), 0), ("feast ferrox R 5", () => With(Setup.Feast(14), Species.Ferrox, 5), 0),
        ("free deepmaw R 0.3, 3 rivals", () => With(Setup.Free(15, 3), Species.Deepmaw, 0.3f), 0), ("free skritch R 1.1, 3 rivals", () => With(Setup.Free(16, 3), Species.Skritch, 1.1f), 0), ("free ferrox R 60, 2 rivals", () => With(Setup.Free(17, 2), Species.Ferrox, 60), 0), ("free gormaul archipelago, 2 rivals", () => Stage(Setup.Free(18, 2), Species.Gormaul, 2), 0), ("free deepmaw solar system, 1 rival", () => Stage(Setup.Free(19, 1), Species.Deepmaw, 4), 0),
        ("survival, 4 hunters", () => Setup.Survival(20, 4), 0.9f)
    };
    static Setup With(Setup s, Species h, float r) { s.Hero = h; s.StartR = r; return s; } static Setup Stage(Setup s, Species h, int k) { s.Hero = h; s.BeginIn(k); return s; }
    int only = args.Length > 1 ? int.Parse(args[1]) : -1, bad = 0; for (int q = 0; q < plan.Count; q++)
    {
        if (only >= 0 && q != only) continue; var (name, make, quick) = plan[q]; ulong first = 0; for (int again = 0; again < 2; again++)
        {
            var faults = new List<string>(); float played = 0; int matches = 0; ulong sum = 14695981039346656037; long mem0 = 0, mem1 = 0; double slow = 0, all = 0; int ticks = 0; var hold = new Dictionary<string, float>(); var watch = new System.Diagnostics.Stopwatch(); string ends = "";
            try
            {
                while (played < 600 && matches < 40)
                {
                    var s = make(); s.Seed += (uint)(100 * matches); matches++; if (s.Kind == ModeKind.Duel && s.Length > 0) s.Length = 600; var w = new World(new MatchSetup { Seed = s.Seed, StartR = s.StartR, Rules = s }); Populate.Town(w); w.Isles ??= new Isles(w, s.Far); Match g = null; Survival v = null; HumanPilot p = null; Runner b = null;
                    if (s.Kind == ModeKind.Survival) { v = new Survival(w, s, w.Town); b = new Runner(v, quick, s.Seed); } else { g = w.Match = new Match(w, s, new Brawl(), w.Town); g.Hero.Frenzy = new Frenzy(); p = new HumanPilot(g, s.Seed) { Sign = new Lead() }; }
                    int k = 24; var ax = new float[k]; var az = new float[k]; var ay = new float[k]; var since = new float[k]; Ending End() => g?.Ending ?? v.Ending;
                    while (End() == Ending.None && played < 600)
                    {
                        if (v != null) b.Step(World.Dt); else p.Step(w); watch.Restart(); w.Step(); double ms = watch.Elapsed.TotalMilliseconds; all += ms; slow = Math.Max(slow, ticks % 36000 > 300 ? ms : 0); ticks++; w.Events.Clear(); played += World.Dt;
                        for (int i = 0; i < w.Monsters.Count && i < k; i++)
                        {
                            var m = w.Monsters[i]; if (!float.IsFinite(m.X + m.Y + m.Z + m.R + m.Yaw + m.Mass + m.Vx + m.Vz) || m.R <= 0) { faults.Add($"{m.Species} {i} is no number at {w.Time:F1} s"); goto next; } if (!m.Alive) { since[i] = w.Time; continue; }
                            float wants = MathF.Sqrt(m.In.MoveX * m.In.MoveX + m.In.MoveZ * m.In.MoveZ), d = MathF.Sqrt((m.X - ax[i]) * (m.X - ax[i]) + (m.Z - az[i]) * (m.Z - az[i]) + (m.Y - ay[i]) * (m.Y - ay[i])); if (d > 1.5f * m.R + 1 || wants < 0.3f) { if (w.Time - since[i] > 12) { string at = $"{(i == 0 && v == null ? "hero" : "rival")} {m.Species} R {m.R:G3} seed {s.Seed} at {since[i]:F0} s, {m.X:F0},{m.Z:F0}, depth {m.Depth / m.R:F1} R"; hold[at] = w.Time - since[i]; } ax[i] = m.X; az[i] = m.Z; ay[i] = m.Y; since[i] = w.Time; }
                        }
                        if (ticks == 3600) mem0 = GC.GetTotalMemory(true); if (ticks % 600 == 0) sum = (sum ^ Fingerprint.Of(w)) * 1099511628211;
                    }
                    next: sum = (sum ^ Fingerprint.Of(w)) * 1099511628211; var hero = w.Monsters.Count > 0 ? w.Monsters[0] : null; ends += $" {End()} {w.Time:F0}s R{hero?.R:G3}"; mem1 = GC.GetTotalMemory(true); GC.KeepAlive(w); if (faults.Count > 0) break;
                }
            }
            catch (Exception e) { faults.Add("ERROR " + e.ToString().Replace('\n', ' ')[..Math.Min(700, e.ToString().Length)]); }
            if (again == 0) first = sum; else if (sum != first) faults.Add("the second play has another sum"); if (faults.Count > 0) bad++;
            Console.WriteLine($"{q} {name}, play {again + 1}: {played:F0} s in {matches} matches, sum {sum:x16}, memory {mem0 >> 20} -> {mem1 >> 20} MB, step {all / Math.Max(1, ticks):F2} ms, longest {slow:F0} ms; faults: {(faults.Count == 0 ? "none" : string.Join("; ", faults))}"); if (again == 0) { Console.WriteLine("   ends:" + ends); foreach (var h in hold.OrderByDescending(x => x.Value).Take(6)) Console.WriteLine($"   on one spot {h.Value:F0} s: {h.Key}"); }
        }
    }
    Console.WriteLine($"plays with faults: {bad}");
}
// when the Atomic Breath comes (120 living things and R 28, as on the web), by species and way of playing: a normal player in Free Play with two rivals
if (part == "breath")
{
    int seeds = args.Length > 1 ? int.Parse(args[1]) : 6; foreach (var way in new[] { "town first", "sea early" }) foreach (var sp in new[] { Species.Deepmaw, Species.Ferrox, Species.Gormaul, Species.Skritch })
    {
        var rows = new (float At, float R, float Full, int L28, int L50, int L120, float T28, float T120, string Menu)[seeds]; System.Threading.Tasks.Parallel.For(0, seeds, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 2 }, i =>
        {
            var s = Setup.Free((uint)i + 1, 2); s.Hero = sp; s.Rivals.RemoveAll(q => q.Species == sp); var w = new World(new MatchSetup { Seed = s.Seed, StartR = s.StartR, Rules = s }); Populate.Town(w); w.Isles = new Isles(w, true); var g = w.Match = new Match(w, s, new Brawl(), w.Town); var h = g.Hero; h.Frenzy = new Frenzy(); var p = new HumanPilot(g, s.Seed) { Sign = new Lead() }; var o = (At: -1f, R: 0f, Full: -1f, L28: -1, L50: -1, L120: -1, T28: 0f, T120: 0f, Menu: "");
            while (g.Ending == Ending.None && w.Time < 1500 && (o.At < 0 || h.R < 125))
            {
                p.Step(w); if (way == "sea early" && h.R > 16 && h.R < 120) { float d = MathF.Sqrt(h.X * h.X + h.Z * h.Z) + 1e-3f; if (w.Island.Inland(h.X, h.Z) > -8 * h.R - 60) { h.In.MoveX = h.X / d; h.In.MoveZ = h.Z / d; } } /* off the first island at R 16 and not back to it */
                w.Step(); w.Events.Clear(); int life = h.Powers.Have(Power.Atomic); if (o.Full < 0 && life >= 120) o.Full = h.R; if (o.L28 < 0 && h.R >= 28) { o.L28 = life; o.T28 = w.Time; } if (o.L50 < 0 && h.R >= 50) o.L50 = life; if (o.L120 < 0 && h.R >= 120) { o.L120 = life; o.T120 = w.Time; } if (o.At < 0 && h.Powers.Level(Power.Atomic) > 0) { o.At = w.Time; o.R = h.R; }
            }
            o.Menu = $"{g.Ending} R{h.R:G3}"; rows[i] = o;
        });
        Console.WriteLine($"{way}, {sp}: breath at R {string.Join(" ", rows.Select(q => q.At < 0 ? "never" : $"{q.R:F0}"))}; minute {string.Join(" ", rows.Select(q => q.At < 0 ? "-" : $"{q.At / 60:F1}"))}; 120th living thing at R {string.Join(" ", rows.Select(q => $"{q.Full:F0}"))}; living things eaten by R 28 / 50 / 120: {string.Join(" ", rows.Select(q => $"{q.L28}/{q.L50}/{q.L120}"))}; R 28 after {string.Join(" ", rows.Select(q => $"{q.T28 / 60:F1}"))}, R 120 after {string.Join(" ", rows.Select(q => $"{q.T120 / 60:F1}"))} min | {string.Join(" ", rows.Select(q => q.Menu))}");
    }
}
// hours of play over modes, sizes, species and ways of playing: hours <first> <step> <minutes of play>. Only faults are told: errors, numbers that are none, bodies under the ground, somebody on one spot, slow steps, matches without an end
if (part == "hours")
{
    string[] odd = { "anvil", "piano", "oil", "glue", "camp fire", "siren", "meat", "wall", "dancing dog", "cow that sings", "lion that chases the monster", "duck that gives eggs", "balloon with wings", "boat", "umbrella", "drone", "horse with wings", "mirror that copies itself", "robot that throws balls", "giant snail", "tent", "elevator", "bomb that bursts", "wolf", "ladder with wings", "car", "fan", "burning car", "ice wall", "honey", "bed with wheels", "dragon", "shark", "church", "trampoline", "crocodile that eats the monster", "snake that holds the monster", "lamp that follows me", "chair that jumps", "magnet that pulls the monster" };
    int first = int.Parse(args[1]), stride = int.Parse(args[2]); float left = 60 * float.Parse(args[3]); var played = new SortedDictionary<string, (int N, float S, int Won, int Lost, int Time, int None)>(); int faults = 0; void Say(string t) { faults++; Console.WriteLine("FAULT " + t); Console.Out.Flush(); }
    for (int k = first; left > 0; k += stride)
    {
        var d = new Rng((uint)k * 7919 + 5); Species Any() => (Species)d.Int(4); string mode = Environment.GetEnvironmentVariable("ONLY") ?? (k % 10) switch { 0 or 1 => "duel", 2 => "feast", 3 or 4 or 5 => "free", 6 => "late", 7 or 8 => "maker", _ => "survival" }; uint seed = (uint)(1000 + k); Setup s; string who = "";
        if (mode == "duel") { s = Setup.Duel(seed, Any(), (Level)d.Int(4)); s.Hero = Any(); s.StartR = new[] { 0.6f, 1.1f, 2.18f, 5, 12, 40, 150, 900 }[d.Int(8)]; who = $"{s.Hero} - {s.Rivals[0].Species} {s.Rivals[0].Level} R {s.StartR}"; }
        else if (mode == "feast") { s = Setup.Feast(seed); s.Hero = Any(); s.StartR = new[] { 0.3f, 1.1f, 3, 9 }[d.Int(4)]; who = $"{s.Hero} R {s.StartR}"; }
        else if (mode == "free") { s = Setup.Free(seed, d.Int(4), (Level)d.Int(4)); s.Hero = Any(); s.StartR = new[] { 0.2f, 0.3f, 1.1f, 1.1f, 4, 25, 80, 400, 3000 }[d.Int(9)]; s.InTurn = d.Chance(0.3f); foreach (var q in s.Rivals) q.Species = Any(); who = $"{s.Hero} R {s.StartR}, {s.Rivals.Count} rivals"; }
        else if (mode == "late") { s = Setup.Free(seed, d.Int(4), (Level)d.Int(4)); s.Hero = Any(); int st = 1 + d.Int(5); s.BeginIn(st); who = $"{s.Hero} stage {st}, {s.Rivals.Count} rivals"; }
        else if (mode == "maker") { s = Setup.Making(seed, 1 + d.Int(3), Any(), d.Int(2)); who = $"{s.Rivals.Count} {s.Rivals[0].Species}"; }
        else { s = Setup.Survival(seed, 1 + d.Int(4)); foreach (var q in s.Rivals) q.Species = Any(); who = $"{s.Rivals.Count} hunters"; }
        float cap = mode switch { "duel" => 1300, "feast" => 720, "maker" or "survival" => 1000, _ => 3600 }; string way = ""; Ending end = Ending.None; float time = 0; var slow = new List<string>();
        try
        {
            var w = new World(new MatchSetup { Seed = seed, StartR = s.StartR, Hour = d.Range(0, 24), Rules = s }); Populate.Town(w); w.Isles ??= new Isles(w, s.Far); Match g = null; Survival v = null; Action think; Func<Ending> End;
            if (mode == "maker") { var mk = new Maker(w, s); v = mk.Game; v.Settle(w.Town, seed); var wy = (Way)d.Int(10); way = wy.ToString(); var b = new MakerPilot(mk, wy, d.Range(0.2f, 1), seed, wy == Way.Lazy ? odd[d.Int(odd.Length)] : null); think = () => b.Step(World.Dt); End = () => v.Ending; }
            else if (mode == "survival") { v = new Survival(w, s, w.Town); v.Settle(w.Town, seed); var b = new Runner(v, d.Range(0, 1), seed); think = () => b.Step(World.Dt); End = () => v.Ending; }
            else
            {
                g = w.Match = new Match(w, s, new Brawl(), w.Town); g.Hero.Frenzy = new Frenzy(); int p = d.Int(3); way = p == 0 ? "person" : p == 1 ? "person with sign" : "pilot"; End = () => g.Ending; if (p < 2) { var b = new HumanPilot(g, seed) { Sign = p == 1 || mode is "free" or "late" ? new Lead() : null }; think = () => b.Step(w); } else { var b = new Pilot(g, d.Range(0.1f, 0.9f), seed); think = () => b.Step(w); }
            }
            const int most = 24; var ax = new float[most]; var ay = new float[most]; var az = new float[most]; var since = new float[most]; var under = new float[most]; var told = new bool[most]; var toldU = new bool[most]; var toldS = new bool[most]; var clock = new System.Diagnostics.Stopwatch(); float pm = 0, px = 0, pz = 0, ps = 0; bool pt = false;
            while ((end = End()) == Ending.None && w.Time < cap)
            {
                think(); clock.Restart(); w.Step(); double ms = clock.Elapsed.TotalMilliseconds; if (ms > 400 && w.Time > 3 && slow.Count < 3) slow.Add($"{ms:F0} ms at {w.Time:F0} s"); w.Events.Clear(); bool space = w.Isles?.Skies is { Out: true };
                if (v != null) { var o = v.Person; if (!float.IsFinite(o.X + o.Y + o.Z + o.Vx + o.Vz + o.Vy)) { Say($"{k} {mode} {who} {way}: the person is no number at {w.Time:F1} s"); break; } if (o.Here && o.Y < w.Island.HeightAt(o.X, o.Z) - 0.8f) { pm += World.Dt; if (pm is > 1 and < 1.02f) Say($"{k} {mode} {who} {way}: person {w.Island.HeightAt(o.X, o.Z) - o.Y:F1} m under the ground at {w.Time:F0} s, {o.X:F0},{o.Z:F0}"); } }
                if (v != null) { var o = v.Person; float go = MathF.Sqrt(o.MoveX * o.MoveX + o.MoveZ * o.MoveZ); if (!o.Here || o.Under > 0 || o.Down || go < 0.3f || MathF.Abs(o.X - px) + MathF.Abs(o.Z - pz) > 0.3f) { px = o.X; pz = o.Z; ps = w.Time; pt = false; } else if (w.Time - ps > 8 && !pt && !Enumerable.Range(0, 8).Any(q => { float ex = o.X + 0.12f * MathF.Sin(q * MathF.PI / 4), ez = o.Z + 0.12f * MathF.Cos(q * MathF.PI / 4); return !v.Cover.Solid(ex, o.Y + 1, ez) && w.Island.HeightAt(ex, ez) >= 0.2f; })) { pt = true; float h = w.Island.HeightAt(o.X, o.Z); Say($"{k} {mode} {who} {way}: the PERSON cannot move since {ps:F0} s at {o.X:F0},{o.Z:F0}, ground {h:F1}, y {o.Y:F1}, in a wall {w.Town.Solid(o.X, o.Y + 1, o.Z)}, in a thing {v.Maker != null && v.Maker.Solid(o.X, o.Y + 1, o.Z)}, on something {v.Maker?.Doings.Find(o.No)?.On.Thing.Name}, air {o.Air}"); } }
                for (int i = 0; i < w.Monsters.Count && i < most; i++)
                {
                    var m = w.Monsters[i]; if (!float.IsFinite(m.X + m.Y + m.Z + m.R + m.Yaw + m.Mass + m.Vx + m.Vz + m.Vy) || m.R <= 0) { Say($"{k} {mode} {who} {way}: {m.Species} {i} is no number at {w.Time:F1} s"); goto over; } if (!m.Alive) { since[i] = w.Time; continue; } bool hero = i == 0 && v == null; string name = $"{(hero ? "hero" : "rival")} {m.Species} R {m.R:G3}";
                    float ground = w.Island.HeightAt(m.X, m.Z); if (!space && m.Y < ground - 0.5f * m.R - 0.3f) { under[i] += World.Dt; if (under[i] > 1 && !toldU[i]) { toldU[i] = true; Say($"{k} {mode} {who} {way}: {name} is {(ground - m.Y) / m.R:F1} R under the ground for a second at {w.Time:F0} s, {m.X:F0},{m.Z:F0} air {m.Air} held {m.Carried}"); } } else under[i] = 0;
                    if (!space && !m.Air && m.Y > MathF.Max(ground, w.Town?.FloorAt(m.X, m.Z, m.Y, 0) ?? ground) + 6 * m.R + 30 && m.Y > 6 * m.R + 30 && !toldS[i]) { toldS[i] = true; Say($"{k} {mode} {who} {way}: {name} stands {(m.Y - ground) / m.R:F1} R above the ground at {w.Time:F0} s"); }
                    float dx = m.X - ax[i], dy = m.Y - ay[i], dz = m.Z - az[i], wants = MathF.Sqrt(m.In.MoveX * m.In.MoveX + m.In.MoveZ * m.In.MoveZ); if (dx * dx + dy * dy + dz * dz > MathF.Pow(1.5f * m.R + 1, 2) || m.Downed > 0 || g?.Finale != null || v?.Hunters.Find(x => x.M == m)?.State == Hunt.Held /* caught by the maker */) { ax[i] = m.X; ay[i] = m.Y; az[i] = m.Z; since[i] = w.Time; told[i] = false; }
                    else if (w.Time - since[i] > (hero ? 30 : 60) && !told[i]) { told[i] = true; var q = v == null ? g.Minds.Find(x => x.M == m) : null; var h = v?.Hunters.Find(x => x.M == m); Say($"{k} {mode} {who} {way}: {name} on one spot since {since[i]:F0} s at {m.X:F0},{m.Z:F0} depth {m.Depth / m.R:F1} R, wants {wants:F1}, eaten {m.Eaten}, {q?.Wish.ToString() ?? h?.State.ToString()}"); }
                }
            }
            over: time = w.Time; if (end == Ending.None && w.Time >= cap) Say($"{k} {mode} {who} {way}: no end after {cap:F0} s, R {w.Monsters.FirstOrDefault()?.R:G4}{(v != null ? $", rescue {v.Rescue:F0}, person here {v.Person.Here}, down {v.Person.Down}, at {v.Person.X:F0},{v.Person.Z:F0}, landing {v.LandX:F0},{v.LandZ:F0}, hunters {string.Join(" ", v.Hunters.Select(h => h.State))}" : "")}");
        }
        catch (Exception e) { Say($"{k} {mode} {who} {way}: ERROR {e.ToString().Replace('\n', ' ')[..Math.Min(900, e.ToString().Length)]}"); }
        if (slow.Count > 0) Console.WriteLine($"SLOW {k} {mode} {who} {way}: {string.Join(", ", slow)}"); left -= MathF.Max(time, 1); var a = played.GetValueOrDefault(mode); played[mode] = (a.N + 1, a.S + time, a.Won + (end == Ending.Won ? 1 : 0), a.Lost + (end == Ending.Lost ? 1 : 0), a.Time + (end == Ending.Time ? 1 : 0), a.None + (end == Ending.None ? 1 : 0));
    }
    foreach (var (n, a) in played) Console.WriteLine($"TOTAL {n}: {a.N} matches, {a.S / 3600:F2} h, won {a.Won}, lost {a.Lost}, clock {a.Time}, without an end {a.None}"); Console.WriteLine($"DONE faults {faults}, memory {GC.GetTotalMemory(true) >> 20} MB");
}
sealed class Level0 : IGround { public float HeightAt(float x, float z, float y) => Island.Plate; }
