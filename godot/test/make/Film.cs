// Pictures of what the recipes make, without a game and without a graphics card: a small painter with a depth buffer, sun, sky and shadow on the ground.
//   dotnet run -c Release --project godot/test/make -- film out.png horse,cow walk 6      animals, gait (stand walk hurry rough), pictures of one stride;  turn=30 (degrees round it) seed=1 level=0 size=420x300 far=0 (metres; 0: as large as fits)
using System; using System.Collections.Generic; using System.IO; using System.IO.Compression; using System.Linq; using Making; using Making.Life;

static class Film
{
    public static float Rough(float x, float z) => 0.10f * MathF.Sin(1.7f * x + 0.6f * z) + 0.07f * MathF.Sin(2.9f * z - x) + 0.12f * z;
    public static float Flat(float x, float z) => 0;
    public sealed class Picture
    {
        public readonly int W, H; readonly float[] deep; public readonly float[] R, G, B; const int S = 2; public Picture(int w, int h) { W = w * S; H = h * S; deep = new float[W * H]; Array.Fill(deep, 1e9f); R = new float[W * H]; G = new float[W * H]; B = new float[W * H]; }
        public V Eye, Right, Up, Ahead; public float Zoom; public V Sun = new V(0.45f, 0.8f, 0.35f).Unit;
        public void Look(V eye, V at, float zoom) { Eye = eye; Ahead = (at - eye).Unit; Right = V.Cross(Ahead, V.Up).Unit; Up = V.Cross(Right, Ahead); Zoom = zoom; }
        static float Lin(uint c, int s) { float v = (c >> s & 255) / 255f; return v * v * (0.7f + 0.3f * v); }
        public void Ground(Func<float, float, float> ground, HashSet<(int, int)> dark, float cell)
        {
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { V d = (Ahead + Right * ((x + 0.5f - W / 2f) / (W / 2f) / Zoom) + Up * ((H / 2f - y - 0.5f) / (W / 2f) / Zoom)); int i = y * W + x; float t = d.Y < -1e-4f ? -Eye.Y / d.Y : 1e9f; for (int k = 0; k < 6 && t < 1e8f; k++) { V p = Eye + d * t; t = (Eye.Y - ground(p.X, p.Z)) / -d.Y; } if (t > 1e8f || t < 0) { float s = MathF.Max(0, d.Unit.Y); R[i] = 0.50f - 0.3f * s; G[i] = 0.62f - 0.25f * s; B[i] = 0.78f - 0.1f * s; continue; } V q = Eye + d * t; float u = cell * 24, n = ((int)MathF.Floor(q.X / u) + (int)MathF.Floor(q.Z / u) & 1) == 0 ? 1 : 0.93f, sh = 0; for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) if (dark.Contains(((int)MathF.Floor(q.X / cell + a * 0.5f), (int)MathF.Floor(q.Z / cell + b * 0.5f)))) sh += 0.25f; float l = n * (1 - 0.6f * sh), haze = MathF.Min(0.7f, t / (2500 * cell * 4)); R[i] = 0.30f * l + (0.5f - 0.30f * l) * haze; G[i] = 0.31f * l + (0.6f - 0.31f * l) * haze; B[i] = 0.17f * l + (0.7f - 0.17f * l) * haze; deep[i] = t; }
        }
        public void Draw(Mesh m, V[] at, V[] normal)
        {
            var sx = new float[at.Length]; var sy = new float[at.Length]; var sz = new float[at.Length]; for (int i = 0; i < at.Length; i++) { V d = at[i] - Eye; float z = V.Dot(d, Ahead); sz[i] = z; sx[i] = W / 2f + V.Dot(d, Right) / z * Zoom * W / 2; sy[i] = H / 2f - V.Dot(d, Up) / z * Zoom * W / 2; }
            for (int k = 0; k < m.Index.Count; k += 3)
            {
                int a = m.Index[k], b = m.Index[k + 1], c = m.Index[k + 2]; if (sz[a] < 0.01f || sz[b] < 0.01f || sz[c] < 0.01f) continue; float area = (sx[b] - sx[a]) * (sy[c] - sy[a]) - (sx[c] - sx[a]) * (sy[b] - sy[a]); if (MathF.Abs(area) < 1e-6f) continue; if (area < 0) continue; /* seen from behind */
                int x0 = Math.Max(0, (int)MathF.Min(sx[a], MathF.Min(sx[b], sx[c]))), x1 = Math.Min(W - 1, (int)MathF.Max(sx[a], MathF.Max(sx[b], sx[c])) + 1), y0 = Math.Max(0, (int)MathF.Min(sy[a], MathF.Min(sy[b], sy[c]))), y1 = Math.Min(H - 1, (int)MathF.Max(sy[a], MathF.Max(sy[b], sy[c])) + 1);
                var stuff = Stuffs.All[m.Look[a]]; for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f, u = ((sx[b] - px) * (sy[c] - py) - (sx[c] - px) * (sy[b] - py)) / area, v = ((sx[c] - px) * (sy[a] - py) - (sx[a] - px) * (sy[c] - py)) / area, w = 1 - u - v; if (u < 0 || v < 0 || w < 0) continue; float z = 1 / (u / sz[a] + v / sz[b] + w / sz[c]); int i = y * W + x; if (z >= deep[i]) continue; deep[i] = z;
                    V n = (normal[a] * u + normal[b] * v + normal[c] * w).Unit, p = at[a] * u + at[b] * v + at[c] * w, e = (Eye - p).Unit; float sun = MathF.Max(0, V.Dot(n, Sun)), sky = 0.5f + 0.5f * n.Y, shine = MathF.Pow(MathF.Max(0, V.Dot(n, (Sun + e).Unit)), 4 + 60 * (1 - stuff.Rough)) * 0.25f * (1 - stuff.Rough); float mark = m.Mark[a] == 0 && m.Print[a].U >= 0 ? Math.Clamp((m.Print[a].U * u + m.Print[b].U * v + m.Print[c].U * w - 0.5f) * 25 + 0.5f, 0, 1) : 0; uint two = mark > 0 ? Coat.Baked(0, (1, m.Print[a].V)) : 0; float L(int s) => (Lin(m.Colour[a], s) * u + Lin(m.Colour[b], s) * v + Lin(m.Colour[c], s) * w) * (1 - mark) + mark * Lin(two, s);
                    R[i] = L(16) * (1.25f * sun + 0.42f * sky + 0.16f) + shine; G[i] = L(8) * (1.18f * sun + 0.47f * sky + 0.15f) + shine; B[i] = L(0) * (1.02f * sun + 0.58f * sky + 0.11f) + shine;
                }
            }
        }
        public void Into(byte[] o, int width, int left, int top) { for (int y = 0; y < H / S; y++) for (int x = 0; x < W / S; x++) { float r = 0, g = 0, b = 0; for (int j = 0; j < S; j++) for (int i = 0; i < S; i++) { int k = (y * S + j) * W + x * S + i; r += R[k]; g += G[k]; b += B[k]; } int q = ((top + y) * width + left + x) * 3; o[q] = T(r / S / S); o[q + 1] = T(g / S / S); o[q + 2] = T(b / S / S); } static byte T(float v) { v = v * (1 + v / 6) / (1 + v * 0.6f) * 1.15f; return (byte)Math.Clamp(255 * MathF.Pow(MathF.Max(0, v), 1 / 2.2f), 0, 255); } }
    }
    public static HashSet<(int, int)> Shadow(Mesh m, V[] at, V sun, float cell, Func<float, float, float> ground)
    {
        var o = new HashSet<(int, int)>(); V F(V p) { V q = p; for (int k = 0; k < 4; k++) { float d = p.Y - ground(q.X, q.Z); q = p - sun * (d / sun.Y); } return q; }
        for (int k = 0; k < m.Index.Count; k += 3) { V a = F(at[m.Index[k]]), b = F(at[m.Index[k + 1]]), c = F(at[m.Index[k + 2]]); int n = 1 + (int)(MathF.Max((b - a).Length, MathF.Max((c - a).Length, (c - b).Length)) / cell); for (int i = 0; i <= n; i++) for (int j = 0; j <= n - i; j++) { V p = a + (b - a) * (i / (float)n) + (c - a) * (j / (float)n); o.Add(((int)MathF.Floor(p.X / cell), (int)MathF.Floor(p.Z / cell))); } }
        return o;
    }
    public static void Png(string path, byte[] rgb, int w, int h)
    {
        using var f = File.Create(path); f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }); void Chunk(string name, byte[] d) { var b = new byte[4 + d.Length]; for (int i = 0; i < 4; i++) b[i] = (byte)name[i]; d.CopyTo(b, 4); uint c = ~0u; foreach (byte v in b) { c ^= v; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? c >> 1 ^ 0xEDB88320 : c >> 1; } c = ~c; void I(uint v) => f.Write(new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v }); I((uint)d.Length); f.Write(b); I(c); }
        byte[] Be(int v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v }; Chunk("IHDR", Be(w).Concat(Be(h)).Concat(new byte[] { 8, 2, 0, 0, 0 }).ToArray()); var ms = new MemoryStream(); using (var z = new ZLibStream(ms, CompressionLevel.Optimal)) for (int y = 0; y < h; y++) { z.WriteByte(0); z.Write(rgb, y * w * 3, w * 3); } Chunk("IDAT", ms.ToArray()); Chunk("IEND", Array.Empty<byte>());
    }
    public static int Run(string[] a)
    {
        string Opt(string k, string d) => a.FirstOrDefault(s => s.StartsWith(k + "="))?[(k.Length + 1)..] ?? d; var plain = a.Where(s => !s.Contains('=')).ToArray(); string path = plain[1]; var names = plain[2] == "all" ? Animals.Names : plain[2].Split(','); string gait = plain.Length > 3 ? plain[3] : "walk"; int n = plain.Length > 4 ? int.Parse(plain[4]) : 6; float round = float.Parse(Opt("turn", "60")) * MathF.PI / 180, high = float.Parse(Opt("high", "0.18")), far = float.Parse(Opt("far", "0")); uint seed = uint.Parse(Opt("seed", "1")); int level = int.Parse(Opt("level", "0")); var wh = Opt("size", "400x300").Split('x').Select(int.Parse).ToArray(); int w = wh[0], h = wh[1]; var all = new byte[w * n * h * names.Length * 3];
        for (int r = 0; r < names.Length; r++)
        {
            string said = names[r]; var ph = Words.Understand(said); names[r] = ph.Recipe; if (ph.Note != "") Console.WriteLine(ph.Note); var b = Animals.Make(names[r], seed + (Opt("seeds", "0") == "1" ? (uint)r : 0), wish: ph.Wish); var mesh = b.Thing.Draw(level); var bind = b.Bind(mesh); var at = new V[mesh.At.Count]; var nor = new V[at.Length]; var mv = new Mover(b); Func<float, float, float> ground = gait == "rough" ? (x, z) => Rough(x / b.Hip, z / b.Hip) * b.Hip : Flat; float speed = gait switch { "stand" or "look" or "eat" or "lie" => 0, "hurry" => Gait.Hurry(b), _ => Gait.Cruise(b) }, big = MathF.Max(b.Thing.Size.Y, 0.62f * MathF.Max(b.Thing.Size.Z, b.Thing.Size.X)), dt = 1 / 60f; if (names[r] == "spider") dt = 1 / 240f; if (b.Way is Way.Fly or Way.Swim) mv.Deep = 1.1f * big; if (gait == "stand" && b.Way == Way.Swim) mv.Deep = b.Middle; if (speed == 0 && b.Way == Way.Fly) big = b.Thing.Size.Y; if (gait == "fly") { mv.Aloft = true; mv.Deep = 0.6f * big; speed = MathF.Max(speed, 5 * MathF.Sqrt(b.Span)); }
            float cycle = b.Way switch { Way.Slither => 0.42f * b.Length / MathF.Max(0.01f, speed), Way.Swim => 1 / Gait.Stroke(speed, b.Length), Way.Walk when gait == "fly" => 1 / Gait.Flap(b.Thing.Weight, b.Span, Gait.Area(b)), Way.Fly when !b.Hen => 1 / Gait.Flap(b.Thing.Weight, b.Span, Gait.Area(b)), _ => Gait.Stride(MathF.Max(0.01f, speed), b.Hip) / MathF.Max(0.01f, speed) }; if (speed == 0) cycle = gait == "look" ? 6 : 1.2f; mv.Does = gait switch { "look" => Doing.Look, "eat" => Doing.Eat, "lie" => Doing.Lie, _ => Doing.None }; int lead = (int)((speed == 0 ? 6 : 2 * cycle) / dt); for (int i = 0; i < lead; i++) mv.Step(dt, speed, 0, ground);
            for (int k = 0; k < n; k++)
            {
                if (gait == "round") { round = k * MathF.Tau / n; } else if (k > 0) for (int i = 0; i < Math.Max(1, (int)(cycle / n / dt)); i++) mv.Step(dt, speed, 0, ground);
                Beast.Bend(mesh, bind, mv.Now, at, nor); var p = new Picture(w, h); float mid = b.Way == Way.Swim && gait == "stand" ? 0.45f * b.Thing.Size.Y : b.Way == Way.Swim || mv.Flying ? mv.Height : ground(mv.X, mv.Z) + 0.48f * b.Thing.Size.Y; if (b.Way == Way.Slither) mid = 0.02f; V c = new(mv.X, mid, b.Way == Way.Slither ? mv.Z - 0.45f * b.Length : mv.Z); if (names[r] == "horse" || names[r] == "giraffe" || names[r] == "crocodile") c += new V(0, 0, 0.12f * big); float d = far > 0 ? far : 5 * big, zoom = far > 0 ? 1.6f : 2 * d / (big * 1.45f) * h / w; float lift = b.Way == Way.Slither ? 0.45f : high; V eye = c + new V(MathF.Sin(round) * d * MathF.Cos(lift), MathF.Sin(lift) * d, MathF.Cos(round) * d * MathF.Cos(lift)); eye = eye with { Y = MathF.Max(eye.Y, ground(eye.X, eye.Z) + 0.1f * big) }; p.Look(eye, c, zoom); float cell = big / 110; p.Ground(ground, Shadow(mesh, at, p.Sun, cell, ground), cell); p.Draw(mesh, at, nor); p.Into(all, w * n, w * k, h * r);
            }
            Console.WriteLine($"{said,-16} {b.Thing.Weight,8:F2} kg  {b.Thing.Size.X:F2} x {b.Thing.Size.Y:F2} x {b.Thing.Size.Z:F2}  {b.Thing.Parts.Count} parts {mesh.Triangles} triangles  hip {b.Hip:F2}  {speed:F2} m/s  cycle {cycle:F2} s");
        }
        Png(path, all, w * n, h * names.Length); return 0;
    }
}
