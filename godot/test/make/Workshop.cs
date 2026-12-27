using System; using System.Collections.Generic; using System.Diagnostics; using System.Globalization; using System.IO; using System.Linq; using System.Text; using System.Threading.Tasks; using Making;

/// <summary>The hard checks of the workshop (docs/THINGS.md): every recipe for many seeds, ages and styles. dotnet run -c Release --project godot/test/make -- workshop [word|all] [seeds] [table file]
/// A fault is one line that the author of the recipe can act on: what, which part, how much, how often, and a seed that shows it. Nothing here knows a game.</summary>
static class Workshop
{
    /// <summary>A part may stand off from what holds it by this much (metres).</summary>
    const float GapLeast = 0.006f, GapShare = 0.003f; /* a part that lies deeper in a stranger than this runs through it */ const float DeepLeast = 0.012f, DeepShare = 0.006f; /* the same for things of any size: at least so many metres, or this share of the whole */ const int Fine = 20;   // every age and style once: so many seeds are looked at part against part, the others only for size, weight, faces and running
    /// <summary>Budgets, set by the lead on December 25, 2026. Kilobytes: of the mesh from close by.</summary>
    const double MostMs = 50, MostKb = 300; /* from close by, in the middle, far away */ static readonly int[] MostTriangles = { 12000, 4000, 1200 }; const float LeastTilt = 6;   // degrees a free thing can be tipped before it falls

    sealed record Real(string Word, float H0, float H1, float L0, float L1, float W0, float W1, bool Free, string Source, bool Any = false, bool Alive = false);
    static string Root(string p) { string d = AppContext.BaseDirectory; while (d != null && !Directory.Exists(Path.Combine(d, "tools", "make"))) d = Path.GetDirectoryName(d); return Path.Combine(d ?? ".", p); }
    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture); static string N(double v, string f = "0.###") => v.ToString(f, CultureInfo.InvariantCulture);
    static Dictionary<string, Real> Sizes() => File.ReadLines(Root("tools/make/sizes.tsv")).Where(l => l.Length > 0 && l[0] != '#').Select(l => l.Split('\t')).ToDictionary(c => c[0], c => new Real(c[0], F(c[1]), F(c[2]), F(c[3]), F(c[4]), F(c[5]), F(c[6]), c[7] == "free", c[8], c[7] == "any", c[7] == "alive"));

    /// <summary>One part as triangles in the numbers of the whole thing.</summary>
    sealed class Body
    {
        public V[] P; public int[] I; public V Lo, Hi, Middle; public bool Leaves, Closed; public int Open, Wrong; public (V A, V B, V C)[] T;
        public Body(Part p)
        {
            var m = new Mesh(); m.Begin(p.Pose, 0, 0, 0, 0); p.Shape.Draw(m, 0); P = m.At.ToArray(); I = m.Index.ToArray(); Leaves = p.Shape is Leaves || p.Shape.GetType().Name == "Blades" /* hair: sheets, as leaves are */; Lo = new(1e9f, 1e9f, 1e9f); Hi = -Lo; foreach (var v in P) { Lo = V.Least(Lo, v); Hi = V.Most(Hi, v); } Middle = (Lo + Hi) * 0.5f; T = new (V, V, V)[I.Length / 3]; for (int i = 0; i < T.Length; i++) T[i] = (P[I[3 * i]], P[I[3 * i + 1]], P[I[3 * i + 2]]);
            var e = new Dictionary<(int, int, int, int, int, int), int>(); (int, int, int) K(V v) => ((int)MathF.Round(v.X * 1e4f), (int)MathF.Round(v.Y * 1e4f), (int)MathF.Round(v.Z * 1e4f));
            for (int i = 0; i < I.Length; i += 3)
            {
                int a = I[i], b = I[i + 1], c = I[i + 2]; V n = V.Cross(P[c] - P[a], P[b] - P[a]); if (n.Length > 1e-10f && V.Dot(n, m.Normal[a] + m.Normal[b] + m.Normal[c]) < 0) Wrong++;
                foreach (var (x, y) in new[] { (a, b), (b, c), (c, a) }) { var u = K(P[x]); var w = K(P[y]); if (u == w) continue; var k = (u.Item1, u.Item2, u.Item3, w.Item1, w.Item2, w.Item3); e[k] = e.GetValueOrDefault(k) + 1; }
            }
            foreach (var (k, n) in e) if (e.GetValueOrDefault((k.Item4, k.Item5, k.Item6, k.Item1, k.Item2, k.Item3)) != n) Open++; Closed = Open == 0;
        }
        public bool Near(Body o, float by) => Lo.X - by <= o.Hi.X && o.Lo.X - by <= Hi.X && Lo.Y - by <= o.Hi.Y && o.Lo.Y - by <= Hi.Y && Lo.Z - by <= o.Hi.Z && o.Lo.Z - by <= Hi.Z;
        public bool Holds(V p, float by = 0) => p.X >= Lo.X - by && p.X <= Hi.X + by && p.Y >= Lo.Y - by && p.Y <= Hi.Y + by && p.Z >= Lo.Z - by && p.Z <= Hi.Z + by;
        /// <summary>Is the point inside? A line straight up from it: how often it leaves the body more than it enters. The triangles lie sorted in columns, so that only a few are asked.</summary>
        public bool Inside(V p)
        {
            if (!Holds(p)) return false; Columns(); float x = p.X + 1.37e-5f, z = p.Z - 2.11e-5f; int n = 0; var l = cells[At(x, Lo.X, Hi.X) * Side + At(z, Lo.Z, Hi.Z)]; if (l != null) foreach (int k in l)
                { var (a, b, c) = T[k]; float d = (b.X - a.X) * (c.Z - a.Z) - (c.X - a.X) * (b.Z - a.Z); if (MathF.Abs(d) < 1e-14f) continue; float u = ((x - a.X) * (c.Z - a.Z) - (c.X - a.X) * (z - a.Z)) / d, v = ((b.X - a.X) * (z - a.Z) - (x - a.X) * (b.Z - a.Z)) / d; if (u < 0 || v < 0 || u + v > 1) continue; if (a.Y + u * (b.Y - a.Y) + v * (c.Y - a.Y) > p.Y) n += d > 0 ? 1 : -1; } return n != 0;
        }
        const int Side = 24; List<int>[] cells; static int At(float v, float lo, float hi) => Math.Clamp((int)((v - lo) / MathF.Max(1e-9f, hi - lo) * Side), 0, Side - 1);
        void Columns() { if (cells != null) return; var o = new List<int>[Side * Side]; for (int k = 0; k < T.Length; k++) { var (a, b, c) = T[k]; int x0 = At(MathF.Min(a.X, MathF.Min(b.X, c.X)), Lo.X, Hi.X), x1 = At(MathF.Max(a.X, MathF.Max(b.X, c.X)), Lo.X, Hi.X), z0 = At(MathF.Min(a.Z, MathF.Min(b.Z, c.Z)), Lo.Z, Hi.Z), z1 = At(MathF.Max(a.Z, MathF.Max(b.Z, c.Z)), Lo.Z, Hi.Z); for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) (o[x * Side + z] ??= new()).Add(k); } cells = o; }
        /// <summary>Only what lies in the box of the other, a little widened.</summary>
        public Body Part(Body o, float by) { var q = (Body)MemberwiseClone(); q.P = Array.FindAll(P, p => o.Holds(p, by)); q.T = Array.FindAll(T, t => MathF.Max(t.A.X, MathF.Max(t.B.X, t.C.X)) >= o.Lo.X - by && MathF.Min(t.A.X, MathF.Min(t.B.X, t.C.X)) <= o.Hi.X + by && MathF.Max(t.A.Y, MathF.Max(t.B.Y, t.C.Y)) >= o.Lo.Y - by && MathF.Min(t.A.Y, MathF.Min(t.B.Y, t.C.Y)) <= o.Hi.Y + by && MathF.Max(t.A.Z, MathF.Max(t.B.Z, t.C.Z)) >= o.Lo.Z - by && MathF.Min(t.A.Z, MathF.Min(t.B.Z, t.C.Z)) <= o.Hi.Z + by); return q; }
        public float Off(V p, float enough = 0) { float best = 1e9f; foreach (var (a, b, c) in T) { float d = To(p, a, b, c); if (d < best) { best = d; if (d <= enough) return d; } } return best; }
        public Body Moved(Func<V, V> f) { var o = (Body)MemberwiseClone(); o.cells = null; o.P = Array.ConvertAll(P, v => f(v)); o.Lo = new(1e9f, 1e9f, 1e9f); o.Hi = -o.Lo; foreach (var v in o.P) { o.Lo = V.Least(o.Lo, v); o.Hi = V.Most(o.Hi, v); } o.T = Array.ConvertAll(T, t => (f(t.A), f(t.B), f(t.C))); return o; }
    }
    static float To(V p, V a, V b, V c)   // from a point to a triangle (Ericson, Real-Time Collision Detection, 5.1.5)
    {
        V ab = b - a, ac = c - a, ap = p - a; float d1 = V.Dot(ab, ap), d2 = V.Dot(ac, ap); if (d1 <= 0 && d2 <= 0) return ap.Length; V bp = p - b; float d3 = V.Dot(ab, bp), d4 = V.Dot(ac, bp); if (d3 >= 0 && d4 <= d3) return bp.Length; float vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) return (ap - ab * (d1 / (d1 - d3))).Length;
        V cp = p - c; float d5 = V.Dot(ab, cp), d6 = V.Dot(ac, cp); if (d6 >= 0 && d5 <= d6) return cp.Length; float vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) return (ap - ac * (d2 / (d2 - d6))).Length; float va = d3 * d6 - d5 * d4; if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) return (bp - (c - b) * ((d4 - d3) / (d4 - d3 + d5 - d6))).Length; float q = 1 / (va + vb + vc); return (ap - ab * (vb * q) - ac * (vc * q)).Length;
    }
    static bool Cuts(V p, V q, V a, V b, V c) { V d = q - p, e1 = b - a, e2 = c - a, h = V.Cross(d, e2); float det = V.Dot(e1, h); if (MathF.Abs(det) < 1e-12f) return false; float f = 1 / det; V s = p - a; float u = f * V.Dot(s, h); if (u < 0 || u > 1) return false; V k = V.Cross(s, e1); float v = f * V.Dot(d, k); if (v < 0 || u + v > 1) return false; float t = f * V.Dot(e2, k); return t >= 0 && t <= 1; }
    /// <summary>How far two bodies are apart; 0 if they touch, cut or hold each other.</summary>
    static float Apart(Body a, Body b, float enough)
    {
        Body c = a.Part(b, enough), d = b.Part(a, enough); foreach (var (x, y) in new[] { (c, d), (d, c) }) foreach (var p in x.P) if (y.Off(p, enough) <= enough) return 0; foreach (var (x, y) in new[] { (c, d), (d, c) }) foreach (var (p, q, r) in x.T) foreach (var (s, t) in new[] { (p, q), (q, r), (r, p) }) foreach (var (u, v, w) in y.T) if (Cuts(s, t, u, v, w)) return 0;
        if (b.Inside(a.P[0]) || a.Inside(b.P[0])) return 0; /* not near: how far, from some of the points */ float best = 1e9f; foreach (var (x, y) in new[] { (a, b), (b, a) }) for (int i = 0; i < x.P.Length; i += 1 + x.P.Length / 150) best = MathF.Min(best, y.Off(x.P[i])); return MathF.Max(best, enough * 1.01f);
    }
    /// <summary>Looks at points only: a thin bar that goes clean through a plate, with no point of either inside the other, is not found.
    /// The share of a's points that lie deeper than so much inside b, and the deepest.</summary>
static (float Share, float Depth) Within(Body a, Body b, float deep) { int n = 0, all = 0; float most = 0; Body near = null; for (int i = 0; i < a.P.Length; i += 1 + a.P.Length / 400) { var p = a.P[i]; all++; if (!b.Holds(p) || !b.Inside(p)) continue; near ??= b.Part(a, 0.5f * MathF.Max(deep, (a.Hi - a.Lo).Length)); float d = near.T.Length > 0 ? near.Off(p) : deep * 2; most = MathF.Max(most, d); if (d > deep) n++; } return (n / (float)Math.Max(1, all), most); }

    sealed class Fault { public string What; public int Times; public float Most; public string Where; }
    sealed class Report
    {
        public string Word; public int Seeds, Crashed; public readonly SortedDictionary<string, Fault> Faults = new(StringComparer.Ordinal), Hints = new(StringComparer.Ordinal); public float H0 = 1e9f, H1, L0 = 1e9f, L1, W0 = 1e9f, W1, Tilt = 1e9f; public int[] Tris = new int[3]; public int Parts; public double Kb, Ms, MostMs; public int Kinds;
        /// <summary>key: the same fault of the same part; text: with {0} for the largest measure.</summary>
        public void Add(string key, string text, float much, string where, bool hint = false) { key = System.Text.RegularExpressions.Regex.Replace(key, "left |right |[0-9]+", ""); lock (Faults) { var to = hint ? Hints : Faults; if (!to.TryGetValue(key, out var f)) to[key] = f = new Fault { What = text, Where = where }; f.Times++; if (much > f.Most) { f.Most = much; f.What = text; f.Where = where; } } }
    }
    static (float Age, float Style) With(uint s) => (s % 5 / 4f, s / 5 % 4 / 3f);

    static void Check(string word, uint s, Report r, Real real)
    {
        var (age, style) = With(s); string at = $"seed {s}, age {N(age)}, style {N(style, "0.##")}"; Thing t; Mesh[] m; try { t = Recipes.Make(word, s, age, style); m = new[] { t.Draw(0), t.Draw(1), t.Draw(2) }; } catch (Exception e) { r.Add("runs", $"does not run: {e.GetType().Name}: {e.Message}", 1, at); lock (r) r.Crashed++; return; }
        if (t.Parts.Count == 0 || m[0].Triangles == 0) { r.Add("empty", "nothing comes out", 1, at); return; } if (m.Any(q => q.At.Any(v => !float.IsFinite(v.X + v.Y + v.Z)))) { r.Add("numbers", "a point is not a number", 1, at); return; }
        var B = t.Parts.Select(p => new Body(p)).ToArray(); string Name(int i) => $"'{t.Parts[i].Name}'"; var same = new Dictionary<string, int>(); foreach (var p in t.Parts) same[p.Name] = same.GetValueOrDefault(p.Name) + 1;
        // the box of the points, not of the boxes: a tipped part has a box larger than itself
        V lo = B[0].Lo, hi = B[0].Hi; foreach (var b in B) { lo = V.Least(lo, b.Lo); hi = V.Most(hi, b.Hi); } float h = hi.Y - lo.Y, l = MathF.Max(hi.X - lo.X, hi.Z - lo.Z), Gap = MathF.Max(GapLeast, GapShare * MathF.Max(h, l)), Deep = MathF.Max(DeepLeast, DeepShare * MathF.Max(h, l)); bool fine = s <= Fine;
        lock (r) { r.H0 = MathF.Min(r.H0, h); r.H1 = MathF.Max(r.H1, h); r.L0 = MathF.Min(r.L0, l); r.L1 = MathF.Max(r.L1, l); r.W0 = MathF.Min(r.W0, t.Weight); r.W1 = MathF.Max(r.W1, t.Weight); r.Parts = Math.Max(r.Parts, t.Parts.Count); for (int k = 0; k < 3; k++) r.Tris[k] = Math.Max(r.Tris[k], m[k].Triangles); r.Kb = Math.Max(r.Kb, (m[0].At.Count * 24 + m[0].Index.Count * 2) / 1024.0); }
        // 1. closed, faces outward (thin sheets and leaves are open by design)
        for (int i = 0; i < B.Length; i++) { var p = t.Parts[i]; if (B[i].Leaves) continue; bool soft = p.Shape is not (Box or Turned or Pipe or Shell); if (B[i].Wrong > (soft ? 0.03f * B[i].T.Length : 0)) r.Add("face " + p.Name, $"part {Name(i)}: {B[i].Wrong} faces look inward (turn the order of the profile or of the grid)", B[i].Wrong, at); if (!B[i].Closed && !(p.Shape is Shell && p.Shape.Wall < 0.004f)) r.Add("open " + p.Name, $"part {Name(i)} ({p.Shape.GetType().Name}) is not closed: {B[i].Open} open edges", B[i].Open, at); }
        // 2. every part is held by the one it names
        if (fine) for (int i = 0; i < B.Length; i++)
        {
            int q = t.Parts[i].Parent; if (q < 0 || B[i].P.Length == 0) continue; float d = B[i].Near(B[q], Gap) ? Apart(B[i], B[q], Gap) : MathF.Max(Gap * 1.01f, B[i].Near(B[q], 0.6f) ? Apart(B[i], B[q], Gap) : 0.6f); if (d <= Gap) continue;
            int other = -1; for (int j = 0; j < B.Length && other < 0; j++) if (j != i && j != q && t.Parts[j].Parent != i && B[i].Near(B[j], Gap) && Apart(B[i], B[j], Gap) <= Gap) other = j;
            if (other < 0) r.Add("held " + t.Parts[i].Name, $"part {Name(i)} hangs in the air: {(d >= 0.6f ? "over 60" : N(d * 100, "0.0"))} cm from {Name(q)}, which should hold it, and it touches nothing else", d, at); else r.Add("named " + t.Parts[i].Name, $"part {Name(i)} says {Name(q)} holds it ({N(d * 100, "0.0")} cm away), but it touches {Name(other)}: write b.On({t.Parts[other].Name}) before it, or it will fall off at the wrong place", d, at, true);
        }
        // 3. stands on the ground, and does not tip
        if (MathF.Abs(lo.Y) > 0.02f) r.Add("ground", lo.Y > 0 ? $"floats {N(lo.Y * 100, "0.0")} cm over the ground" : $"reaches {N(-lo.Y * 100, "0.0")} cm into the ground", MathF.Abs(lo.Y), at);
        {
            var feet = new List<(float X, float Z)>(); foreach (var b in B) foreach (var p in b.P) if (p.Y < lo.Y + 0.012f) feet.Add((p.X, p.Z)); float room = Margin(feet, t.Balance.X, t.Balance.Z), tilt = MathF.Atan2(room, MathF.Max(0.01f, t.Balance.Y - lo.Y)) * 180 / MathF.PI; lock (r) r.Tilt = MathF.Min(r.Tilt, tilt);
            if (real is { Free: true } or { Alive: true } && tilt < LeastTilt) r.Add("tips", room < 0 ? $"falls over by itself: its weight lies {N(-room * 100, "0.0")} cm outside its feet" : $"stands on a knife's edge: {N(tilt, "0.0")} degrees and it falls (asked: {LeastTilt})", 90 - tilt, at, real.Alive);
        }
        // 4. nothing runs through a stranger, nothing is buried
        bool Kin(int a, int b) => t.Parts[a].Parent == b || t.Parts[b].Parent == a; /* held by the same one, or by the one that holds the other: two boards that meet in a corner are no fault, only a hint */ int Up(int a) => a < 0 ? -1 : t.Parts[a].Parent; bool Near(int a, int b) => Up(a) >= 0 && Up(a) == Up(b) || Up(Up(a)) == b || Up(Up(b)) == a;
        if (fine) for (int i = 0; i < B.Length; i++) for (int j = 0; j < B.Length; j++)
            {
                if (i == j || B[i].Leaves || B[j].Leaves || t.Parts[j].Shape is Shell || !B[j].Closed || !B[i].Near(B[j], 0)) continue; bool hollow = t.Parts[j].Shape.Wall > 0; var (share, depth) = Within(B[i], B[j], Deep); if (share == 0) continue;
                if (share > 0.97f && depth > 0.01f && !hollow) r.Add($"buried {t.Parts[i].Name}/{t.Parts[j].Name}", $"part {Name(i)} is wholly inside {Name(j)}: nobody will ever see it, {B[i].T.Length} triangles for nothing", share, at, true);
                else if (!Kin(i, j) && !hollow && share > 0.08f && t.Parts[i].Name != t.Parts[j].Name) r.Add($"through {t.Parts[i].Name}/{t.Parts[j].Name}", $"part {Name(i)} runs {N(depth * 100, "0.0")} cm deep into {Name(j)}, which does not hold it", depth, at, Near(i, j));
            }
        // 5. joints move free
        if (fine) for (int i = 0; i < B.Length; i++)
        {
            var jo = t.Parts[i].Joint; if (jo.Kind is not (Hold.Hinge or Hold.Slide or Hold.Wheel) || t.Parts[i].Parent < 0) continue; if (jo.Kind != Hold.Wheel && jo.From == 0 && jo.To == 0) { r.Add("way " + t.Parts[i].Name, $"part {Name(i)} is a {jo.Kind.ToString().ToLower()} that has nowhere to go: From and To are both 0", 1, at); continue; }
            var with = new HashSet<int> { i }; for (bool more = true; more;) { more = false; for (int k = 0; k < B.Length; k++) if (t.Parts[k].Parent >= 0 && with.Contains(t.Parts[k].Parent) && with.Add(k)) more = true; }
            V ax = jo.Axis.Unit, o = jo.At; if (jo.Kind == Hold.Wheel) o = t.Parts[i].Pose.At;   // a wheel turns about its own middle
            float from = jo.Kind == Hold.Wheel ? 0 : jo.From, to = jo.Kind == Hold.Wheel ? MathF.Tau : jo.To; float worst = 0, when = 0; int who = -1, mine = -1; for (int k = 1; k <= 8; k++)
            {
                float a = from + (to - from) * k / 8f; V Go(V v) => jo.Kind == Hold.Slide ? v + ax * a : Turn(v - o, ax, a) + o; foreach (int x in with) { if (B[x].Leaves) continue; var moved = B[x].Moved(Go); for (int y = 0; y < B.Length; y++) { if (with.Contains(y) || B[y].Leaves || !B[y].Closed || t.Parts[y].Shape is Shell || !moved.Near(B[y], 0)) continue; float d = Within(moved, B[y], Deep).Depth; if (d < Deep || d <= worst) continue; float rest = B[x].Near(B[y], 0) ? Within(B[x], B[y], Deep).Depth : 0; if (d > rest + 0.01f) { worst = d; when = a; who = y; mine = x; } } }
            }
            if (who >= 0) r.Add($"moves {t.Parts[i].Name}/{t.Parts[who].Name}", $"part {Name(i)} ({jo.Kind.ToString().ToLower()}) does not move free: at {(jo.Kind == Hold.Slide ? N(when * 100, "0") + " cm" : N(when * 180 / MathF.PI, "0") + " degrees")} {(mine == i ? "it" : Name(mine))} runs {N(worst * 100, "0.0")} cm into {Name(who)}", worst, at);
        }
        // 6. as large and as heavy as the real one
        if (real != null)
        {
            void Range(string key, string what, float v, float a, float b, string unit) { if (v < 0.97f * a || v > 1.03f * b) r.Add(key, $"{what} {v.ToString("G3", CultureInfo.InvariantCulture)} {unit}, the real one {a.ToString("G3", CultureInfo.InvariantCulture)} to {b.ToString("G3", CultureInfo.InvariantCulture)} ({Short(real.Source)})", v < a ? a / v : v / b, at); } if (real.Any) Range("length", "longest side", MathF.Max(h, l), real.L0, real.L1, "m"); else { Range("height", "height", h, real.H0, real.H1, "m"); Range("length", "longest side on the ground", l, real.L0, real.L1, "m"); } Range("weight", "weighs", t.Weight, real.W0, real.W1, "kg");
        }
    }
    static string Short(string s) => s.Length > 60 ? s[..57] + "..." : s;
    static V Turn(V v, V n, float a) { float s = MathF.Sin(a), c = MathF.Cos(a); return v * c + V.Cross(n, v) * s + n * (V.Dot(n, v) * (1 - c)); }
    /// <summary>How far a point lies inside the hull of these (below 0: outside).</summary>
    static float Margin(List<(float X, float Z)> p, float x, float z)
    {
        if (p.Count == 0) return -1; p.Sort(); var h = new List<(float X, float Z)>(); for (int pass = 0; pass < 2; pass++) { int low = h.Count; foreach (var q in pass == 0 ? p : Enumerable.Reverse(p)) { while (h.Count >= low + 2 && (h[^1].X - h[^2].X) * (q.Z - h[^2].Z) - (h[^1].Z - h[^2].Z) * (q.X - h[^2].X) <= 0) h.RemoveAt(h.Count - 1); h.Add(q); } h.RemoveAt(h.Count - 1); }
        if (h.Count < 3) { float n = 1e9f; foreach (var q in p) n = MathF.Min(n, MathF.Sqrt((q.X - x) * (q.X - x) + (q.Z - z) * (q.Z - z))); return -n; }
        float best = 1e9f; for (int i = 0; i < h.Count; i++) { var a = h[i]; var b = h[(i + 1) % h.Count]; float ex = b.X - a.X, ez = b.Z - a.Z, l = MathF.Sqrt(ex * ex + ez * ez); if (l > 1e-7f) best = MathF.Min(best, (ex * (z - a.Z) - ez * (x - a.X)) / l); } return best;
    }

    public static int Run(string[] args)
    {
        Words.Fill(); var real = Sizes(); string want = args.Length > 1 ? args[1] : "all"; int seeds = args.Length > 2 ? int.Parse(args[2]) : 200; if (want != "all" && !Recipes.Knows(want)) { Console.WriteLine($"no recipe called '{want}'. There are: {string.Join(", ", Recipes.Names)}"); return 2; }
        var words = want == "all" ? Recipes.Names.ToArray() : new[] { want }; var all = new List<Report>(); foreach (string w in words) for (int k = 0; k < 3; k++) Recipes.Make(w, 999).Draw(k);   // everything is compiled
        foreach (string w in words)
        {
            var r = new Report { Word = w, Seeds = seeds }; real.TryGetValue(w, out var is1); if (is1 == null) r.Add("unknown", "no real sizes: add a line to tools/make/sizes.tsv", 1, "", true);
            for (uint s = 1; s <= seeds; s++) { var (age, style) = With(s); long t0 = Stopwatch.GetTimestamp(); try { var t = Recipes.Make(w, s, age, style); t.Draw(0); t.Draw(1); t.Draw(2); } catch { } double ms = Stopwatch.GetElapsedTime(t0).TotalMilliseconds; r.Ms += ms / seeds; r.MostMs = Math.Max(r.MostMs, ms); }
            Parallel.For(1, seeds + 1, s => Check(w, (uint)s, r, is1)); if (r.Ms > MostMs) r.Add("ms", $"takes {N(r.Ms, "0.0")} ms on average (budget {MostMs})", (float)r.Ms, ""); for (int k = 0; k < 3; k++) if (r.Tris[k] > MostTriangles[k]) r.Add("triangles " + "abc"[k], $"{r.Tris[k]} triangles {new[] { "from close by", "in the middle", "far away" }[k]} (at most {MostTriangles[k]})", r.Tris[k], ""); if (r.Kb > MostKb) r.Add("kb", $"its mesh from close by takes {N(r.Kb, "0")} KB (at most {MostKb})", (float)r.Kb, "");
            all.Add(r); Console.WriteLine($"{(r.Faults.Count == 0 ? "PASS" : "FAIL")}  {w,-16} {r.Parts,3} parts  {r.Tris[0],5} {r.Tris[1],5} {r.Tris[2],4} triangles  {r.Kb,4:0} KB  {N(r.Ms, "0.00"),5} ms, most {N(r.MostMs, "0.0"),5}  {N(r.H0, "0.00")}-{N(r.H1, "0.00")} m high  {N(r.W0, "0.#")}-{N(r.W1, "0.#")} kg  tips at {N(r.Tilt, "0")} degrees"); foreach (var (to, tag) in new[] { (r.Faults, "FAULT"), (r.Hints, "hint ") }) foreach (var f in to.Values.OrderByDescending(f => f.Times)) Console.WriteLine($"      {tag}  {w}: {f.What}  [{f.Times} times in {seeds} seeds{(f.Where == "" ? "" : ", most at " + f.Where)}]");
        }
        int ok = all.Count(r => r.Faults.Count == 0); Console.WriteLine($"\n{ok} of {all.Count} words without a fault, {all.Sum(r => r.Faults.Count)} faults, {all.Sum(r => r.Hints.Count)} hints, {seeds} seeds each; {N(all.Average(r => r.Ms), "0.00")} ms on average for three meshes, {N(all.Max(r => r.MostMs), "0.0")} at most");
        if (args.Length > 3) { var b = new StringBuilder("word\tseeds\tfaults\thints\tparts\ttriangles\tkb\tms\tms most\theight\tweight\ttilt\n"); foreach (var r in all) b.Append($"{r.Word}\t{seeds}\t{r.Faults.Count}\t{r.Hints.Count}\t{r.Parts}\t{r.Tris[0]}\t{N(r.Kb, "0")}\t{N(r.Ms, "0.00")}\t{N(r.MostMs, "0.0")}\t{N(r.H0, "0.00")}-{N(r.H1, "0.00")}\t{N(r.W0, "0.#")}-{N(r.W1, "0.#")}\t{N(r.Tilt, "0")}\n"); File.WriteAllText(args[3], b.ToString()); }
        return ok == all.Count ? 0 : 1;
    }

    /// <summary>The checks against things with known faults: a check that finds nothing is worth nothing.</summary>
    public static void Prove(Action<string, bool, string> say)
    {
        say("every filling belongs to a recipe", Fillings.Named.All(Known), string.Join(", ", Fillings.Named.Where(n => !Known(n)))); static bool Known(string n) { Words.Fill(); return Recipes.Knows(n); }
        { var a = Recipes.Make("sofa", 1); var b = Recipes.Make("sofa", 1, wish: new Wish(Stuff: "stone")); float sum = 0; foreach (var p in a.Parts) sum += p.Weight; say("a sofa is light, a stone one is not, its parts add up", a.Weight is > 25 and < 110 && b.Weight > 20 * a.Weight && MathF.Abs(sum - a.Weight) < 0.01f * a.Weight && a.Floats, $"{a.Weight:F0} kg, {b.Weight:F0} kg"); }
        { Words.Fill(); string sinks = ""; foreach (string n in new[] { "boat", "canoe", "raft", "sailboat", "motorboat", "ship", "sailing ship" }) if (!Recipes.Make(n, 2).Floats) sinks += " " + n; say("what is made for the water floats", sinks == "", sinks); }
        void Thing(string name, string expect, Action<Bench> recipe) { Recipes.Add("proof " + name, recipe); var r = new Report(); Check("proof " + name, 1, r, new Real("", 0, 99, 0, 99, 0, name == "too heavy" ? 5 : 1e9f, true, "proof")); string got = string.Join(", ", r.Faults.Keys.Concat(r.Hints.Keys.Select(k => "(" + k + ")"))); say($"workshop finds: {name}", expect == "" ? r.Faults.Count == 0 && r.Hints.Count == 0 : r.Faults.Keys.Concat(r.Hints.Keys).Any(k => k.StartsWith(expect)), got == "" ? "nothing" : got); }
        void Table(Bench b) { b.Box("top", "wood", new V(1, 0.04f, 0.6f), new V(0, 0.72f, 0)); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) b.Box("leg", "wood", new V(0.05f, 0.7f, 0.05f), new V(0.45f * x, 0.35f, 0.25f * z)); }
        Thing("a sound table", "", Table); Thing("a part in the air", "held cup", b => { Table(b); b.Box("cup", "glass", new V(0.08f, 0.1f, 0.08f), new V(0, 0.85f, 0)); }); Thing("too heavy", "weight", Table); Thing("in the air", "ground", b => b.Box("box", "wood", new V(1, 1, 1), new V(0, 0.6f, 0))); Thing("sunk", "ground", b => b.Box("box", "wood", new V(1, 1, 1), new V(0, 0.4f, 0)));
        Thing("tips over", "tips", b => { b.Box("foot", "wood", new V(0.2f, 0.05f, 0.2f), new V(0, 0.025f, 0)); b.Box("arm", "steel", new V(1, 0.05f, 0.1f), new V(0.5f, 0.07f, 0)); }); Thing("held by the wrong one", "named cup", b => { Table(b); b.On(b.Thing.Parts[1]); b.Box("cup", "glass", new V(0.08f, 0.1f, 0.08f), new V(0, 0.79f, 0)); });
        Thing("runs through", "through leg", b => { Table(b); b.On(b.Thing.Parts[1]); b.Box("block", "stone", new V(0.3f, 0.3f, 0.3f), new V(-0.45f, 0.72f, 0.1f)); });
        Thing("buried", "buried", b => { b.Box("block", "stone", new V(1, 1, 1), new V(0, 0.5f, 0)); b.Box("seed", "wood", new V(0.1f, 0.1f, 0.1f), new V(0, 0.5f, 0)); }); Thing("a door against a wall", "moves door", b => { b.Box("floor", "stone", new V(3, 0.1f, 3), new V(0, 0.05f, 0)); b.Box("wall", "stone", new V(0.2f, 2, 1.5f), new V(0.8f, 1.1f, 0.9f)); var d = b.Box("door", "wood", new V(0.9f, 1.9f, 0.05f), new V(0, 1.06f, 0)); Bench.Joint(d, Hold.Hinge, new V(0.45f, 1, 0), V.Up, 0, 3.1f); });
        Thing("a door that opens", "", b => { b.Box("floor", "stone", new V(3, 0.1f, 3), new V(0, 0.05f, 0)); var d = b.Box("door", "wood", new V(0.9f, 1.9f, 0.05f), new V(0, 1.052f, 0)); Bench.Joint(d, Hold.Hinge, new V(0.45f, 1, 0), V.Up, 0, 1.5f); }); Thing("does not run", "runs", b => throw new InvalidOperationException("on purpose")); Thing("a hinge without a way", "way lid", b => { Table(b); var d = b.Box("lid", "wood", new V(0.2f, 0.02f, 0.2f), new V(0, 0.75f, 0)); Bench.Joint(d, Hold.Hinge, new V(0, 0.75f, 0.1f), V.Right, 0, 0); });
    }
}
