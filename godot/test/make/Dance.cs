// Any body moving by numbers (core/Make/Life/Dancer.cs): films without a game, and the checks.
//   dotnet run -c Release --project godot/test/make -- dance out.png "dog:dance;chair:waltz" 8     bodies and deeds, pictures of each;  secs=2 (between the first and the last) turn=60 high=0.2 size=200x180 lead=3 frames=dir (every picture as a file, 15 a second)
using System; using System.Collections.Generic; using System.IO; using System.Linq; using Making; using Making.Life;

static class Dance
{
    public sealed class Show
    {
        public readonly Making.Thing Thing; public readonly Dancer D; public readonly Mesh Mesh; readonly (int, float)[] bind; public readonly V[] At, Normal; public Moves Moves, Also;
        public Show(string body, string deed, int level = 0)
        {
            bool puppet = deed.EndsWith("!"); if (puppet) deed = deed[..^1]; /* without its weight, to compare */
            var ph = Words.Understand(body); Thing = Recipes.Make(ph.Recipe, 1, wish: ph.Wish); D = new Dancer(Thing) { Weighs = !puppet }; Mesh = Thing.Draw(level); bind = D.Beast != null ? Thing.Alive.Bind(Mesh) : null; At = new V[Mesh.At.Count]; Normal = new V[At.Length]; var two = deed.Split('+'); Moves = Of(two[0]); if (two.Length > 1) Also = Of(two[1]);
        }
        public static Moves Of(string deed) { if (deed == "still") return default; if (!Verbs.Find(deed, out var d)) throw new Exception("no such verb: " + deed); return d.Moves; }
        public void Step(float dt) => D.Step(dt, Moves, Also); public void Bend() { if (bind != null) Beast.Bend(Mesh, bind, D.Now, At, Normal); else D.Bent(Mesh, At, Normal); }
    }
    public static void Draw(Show s, Film.Picture p, float round, float lift, float near = 1)
    {
        s.Bend(); var size = s.Thing.Size; float big = MathF.Max(size.Y, 0.75f * MathF.Max(size.Z, size.X)) * near, d = 6 * big; V c = new(0, 0.55f * big, 0), eye = c + new V(MathF.Sin(round) * d * MathF.Cos(lift), MathF.Sin(lift) * d, MathF.Cos(round) * d * MathF.Cos(lift)); p.Look(eye, c, 2 * d / (big * 2.0f) * p.H / p.W); float cell = big / 70; p.Ground(Film.Flat, Film.Shadow(s.Mesh, s.At, p.Sun, cell, Film.Flat), cell); p.Draw(s.Mesh, s.At, s.Normal);
    }
    public static int Run(string[] a)
    {
        string Opt(string k, string d) => a.FirstOrDefault(s => s.StartsWith(k + "="))?[(k.Length + 1)..] ?? d; var plain = a.Where(s => !s.Contains('=')).ToArray(); var rows = plain[2].Split(';'); int n = plain.Length > 3 ? int.Parse(plain[3]) : 8; var wh = Opt("size", "200x180").Split('x').Select(int.Parse).ToArray(); int w = wh[0], h = wh[1]; float secs = float.Parse(Opt("secs", "2")), lead = float.Parse(Opt("lead", "3")), round = float.Parse(Opt("turn", "60")) * MathF.PI / 180, lift = float.Parse(Opt("high", "0.2")), near = float.Parse(Opt("near", "1")); string dir = Opt("frames", ""); int cols = int.Parse(Opt("cols", "0")); bool side = cols > 0; var all = side ? null : new byte[w * n * h * rows.Length * 3]; var shows = rows.Select(r => { var q = r.Split(':'); return new Show(q[0], q[1], int.Parse(Opt("level", "0"))); }).ToArray(); const float dt = 1 / 60f;
        if (a.Contains("two=1"))
        {   // for a judge: above, pictures a quarter of a second apart; below, the same dancer a thirtieth of a second apart
            var both = new byte[w * n * h * rows.Length * 2 * 3]; System.Threading.Tasks.Parallel.For(0, rows.Length, r => { var s = shows[r]; for (int i = 0; i < lead * 60; i++) s.Step(dt); for (int k = 0; k < 2 * n; k++) { if (k > 0) for (int i = 0; i < (k < n ? 15 : 2); i++) s.Step(dt); var p = new Film.Picture(w, h); Draw(s, p, round, lift, near); lock (both) p.Into(both, w * n, w * (k % n), h * (2 * r + k / n)); } }); Film.Png(plain[1], both, w * n, h * rows.Length * 2); return 0;
        }
        if (!side) { System.Threading.Tasks.Parallel.For(0, rows.Length, r => { var s = shows[r]; for (int i = 0; i < lead * 60; i++) s.Step(dt); int done = 0; for (int k = 0; k < n; k++) { int to = (int)(k * secs * 60 / Math.Max(1, n - 1)); for (; done < to; done++) s.Step(dt); var p = new Film.Picture(w, h); Draw(s, p, round, lift, near); lock (all) p.Into(all, w * n, w * k, h * r); } }); Film.Png(plain[1], all, w * n, h * rows.Length); return 0; }
        // side by side, as a film
        Directory.CreateDirectory(dir); int down = (rows.Length + cols - 1) / cols; for (int k = 0; k < n; k++) { var pic = new byte[w * cols * h * down * 3]; System.Threading.Tasks.Parallel.For(0, rows.Length, r => { var s = shows[r]; for (int i = 0; i < (k == 0 ? (int)(lead * 60) : 4); i++) s.Step(dt); var p = new Film.Picture(w, h); Draw(s, p, round, lift, near); lock (pic) p.Into(pic, w * cols, w * (r % cols), h * (r / cols)); }); Film.Png(Path.Combine(dir, $"{k:000}.png"), pic, w * cols, h * down); } return 0;
    }
}

/// <summary>What must hold for every body and every deed that is only a way of moving.</summary>
static class DanceChecks
{
    static readonly string[] bodies = { "dog", "horse", "octopus", "robot", "chair", "lamp", "piano", "cake", "chicken", "snake", "spider", "elephant", "penguin", "whale", "crocodile", "table", "rock", "fridge", "car", "tree" };
    public static void Run(Action<string, bool, string> Check)
    {
        var deeds = Verbs.All.Where(d => d.Value.Verb == Verb.Move).Select(d => d.Value.Moves).Distinct().ToArray(); var made = bodies.Select(b => { var ph = Words.Understand(b); return (b, Recipes.Make(ph.Recipe, 1, wish: ph.Wish)); }).ToArray(); const float dt = 1 / 60f;
        float jump = 0, slide = 0, deep = 0, hover = 0, away = 0; string jumpAt = "", slideAt = "", deepAt = "", hoverAt = "", awayAt = ""; bool finite = true; object gate = new();
        System.Threading.Tasks.Parallel.ForEach(made, x =>
        {
            var (name, t) = x; var d = new Dancer(t); int n = t.Parts.Count; var last = new V[n]; var speed = new V[n]; float size = t.Size.Length; var was = new (V, bool)[d.FootCount]; bool any = false; string from = "still"; for (int k = 0; k < deeds.Length + 1; k++)
            {
                var m = k < deeds.Length ? deeds[k] : default; string deed = Verbs.All.FirstOrDefault(v => v.Value.Moves == m && v.Value.Verb == Verb.Move).Key ?? "still"; float low = 1e9f; int long_ = m.Phrase > 0 ? 620 : 200; /* a dance to the end of its score */ for (int i = 0; i < long_; i++)
                {
                    float old = d.Turned; d.Step(dt, m); float spun = MathF.IEEERemainder(d.Turned - old, MathF.Tau) / (MathF.Tau * dt); /* turns a second: from a half on it spins on its toes */ float least = 1e9f; for (int j = 0; j < n; j++)
                    {
                        var p = t.Parts[j]; V c = d.Now[j].Place(p.Pose.Place(p.Middle)); if (!float.IsFinite(c.X + c.Y + c.Z)) { finite = false; return; } if (any) { V v = (c - last[j]) * (1 / size), a = v - speed[j]; float g = a.Length; if (g > jump && i > 1) lock (gate) if (g > jump) { jump = g; jumpAt = $"{name} {from} > {deed}, {p.Name}, {i / 60f:F2} s"; } speed[j] = v; } last[j] = c; least = MathF.Min(least, c.Y); if (p.Half.Length > 0.06f * size && c.Y < -deep * size) lock (gate) if (-c.Y / size > deep) { deep = -c.Y / size; deepAt = $"{name} {deed}, {p.Name}"; }
                        float o = MathF.Sqrt(c.X * c.X + c.Z * c.Z) / size; if (o > away) lock (gate) if (o > away) { away = o; awayAt = $"{name} {deed}"; }
                    }
                    any = true; low = MathF.Min(low, least); for (int j = 0; j < was.Length; j++) { var (_, down) = d.FootOf(j); V at = d.SoleOf(j); if (down && was[j].Item2 && MathF.Abs(spun) < 0.5f && i > 60) { V q = at - was[j].Item1; float g = MathF.Sqrt(q.X * q.X + q.Z * q.Z) / size; if (g > slide) lock (gate) if (g > slide) { slide = g; slideAt = $"{name} {deed} foot {j}"; } } was[j] = (at, down); }
                }
                from = deed;
            }
        });
        { string odd = ""; foreach (var (w, d) in Verbs.All) if (d.Moves.Phrase > 0) { var sc = Verbs.Scores[d.Moves.Phrase]; if (sc.Length < 3 || sc.Parts.Count < 2 || d.Moves.Toward(default, 0.2f).Phrase == 0) odd += w + " "; } var ba = Dance.Show.Of("ballet"); var q = Verbs.Scores[ba.Phrase]; bool rises = false, leaps = false, left = false, right = false; for (float b = 0; b < 2 * q.Length; b += 0.5f) { var m = q.At(ba, b); rises |= m.Bob < 0; leaps |= m.Hop > 0; left |= m.Turn < 0; right |= m.Turn > 0; } Check("dance: a dance has a score of several parts, and goes the other way round after it", odd == "" && rises && leaps && left && right && Verbs.Faults.Count == 0, odd + string.Join("; ", Verbs.Faults)); }
        Check("dance: everything stays a number", finite, $"{bodies.Length} bodies, {deeds.Length} ways of moving, one into the next"); Check("dance: no part jumps, not from one deed into the next either", jump < 0.35f, $"most {jump:F3} of the size in a picture ({jumpAt})"); Check("dance: a foot that stands stays where it is", slide < 0.02f, $"most {slide:F5} ({slideAt})"); Check("dance: nothing sinks into the ground", deep < 0.04f, $"{deep:F3} of the size ({deepAt})"); Check("dance: it stays about its place", away < 2.2f, $"{away:F2} sizes ({awayAt})");
        // two at once
        Verbs.Find("tap dance", out var tap); Verbs.Find("wave", out var wave); Verbs.Find("nod", out var nod); Check("dance: two ways side by side when they need different limbs", Dancer.Side(new Moves(2, Step: 0.5f), nod.Moves) && !Dancer.Side(wave.Moves, new Moves(1, Reach: 0.4f)), "stepping and nodding go together, two ways of waving do not");
        // the same twice, and no garbage
        var a1 = new Dancer(made[0].Item2); var a2 = new Dancer(made[0].Item2); foreach (var e in deeds) for (int i = 0; i < 40; i++) { a1.Step(dt, e); a2.Step(dt, e); } bool same = true; for (int i = 0; i < a1.Now.Length; i++) same &= a1.Now[i] == a2.Now[i]; Check("dance: twice the same", same, ""); double worst = 0; long bytes = 0; string who = "", litter = ""; foreach (var (b, t) in made) { var d = new Dancer(t); for (int i = 0; i < 300; i++) d.Step(dt, deeds[0]); for (int i = 0; i < 3100; i++) d.Step(dt, deeds[i / 100 % deeds.Length]); long g = GC.GetAllocatedBytesForCurrentThread(); var w = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 1000; i++) d.Step(dt, deeds[i / 100 % deeds.Length]); double ms = w.Elapsed.TotalMilliseconds / 1000; { long own = GC.GetAllocatedBytesForCurrentThread() - g; if (own > bytes) { bytes = own; litter = b; } } if (ms > worst) { worst = ms; who = $"{b}, {t.Parts.Count} parts"; } }
        Check("dance: a step costs less than 0.05 ms and leaves no garbage", worst < 0.05 && bytes < 200, $"{worst * 1000:F1} us ({who}), {bytes} bytes in 1000 steps {litter}");
    }
}
