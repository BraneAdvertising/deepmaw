using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Deepmaw;

/// <summary>The vehicles of the street, made from a few cross sections each (own work, no brand). Front is +Z, metres. Kinds as in Crowd.CarKind.
/// Parts (CUSTOM0.r): 0 paint, 1 glass, 2 tyre, 3 dark plastic, 4 head lamp, 5 rear lamp, 6 rim, 7 band of the livery (g: 0 navy, 1 orange, 2 yellow, 3 white), 8 blue light (g: which half), 9 lit sign, 10 bright metal.</summary>
public static class CarShapes
{
    /// <summary>Lamps and bands are marked so much too high; the drawing program cuts them to a straight edge (car.gdshader), or their edge would follow the fields of the mesh in steps.</summary>
    const float Over = 0.09f;
    public const int Kinds = 10; public static readonly string[] Names = { "saloon", "van", "bus", "hatchback", "offroader", "pickup", "taxi", "police", "ambulance", "fire" };
    /// <summary>Which of the three far shapes stands for a kind: 0 car, 1 van, 2 bus; and how long it is against it.</summary>
    public static readonly (int Shape, float Long)[] Far = { (0, 1), (1, 1), (2, 1), (0, 0.9f), (0, 1.02f), (0, 1.12f), (0, 1), (0, 1), (1, 1.1f), (2, 0.68f) };
    /// <summary>Paint: 0 by number, 1 taxi yellow, 2 white, 3 fire red.</summary>
    public static readonly int[] Coat = { 0, 0, 0, 0, 0, 0, 1, 2, 2, 3 };

    sealed class Spec
    {
        /// <summary>Cross sections from back to front: z, half width, sill, belt line, roof, half width of the roof.</summary>
        public float[][] At; public (float A, float B)[] Panes = Array.Empty<(float, float)>(); public (float Top, float Foot) Front, Back; public float[] Wheels; public float Wheel = 0.33f, LampY = 0.68f, LampH = 0.075f, Bed; public float[] Doors = Array.Empty<float>(); public (float Lo, float Hi, int Tone)[] Bands = Array.Empty<(float, float, int)>(); public bool Boxy; public int Twin;
    }
    static Spec Of(int kind)
    {
        float[] S(float z, float w, float y0, float yb, float yr, float wr) => new[] { z, w, y0, yb, yr, wr };
        var saloon = new Spec { At = new[] { S(-2.3f, .76f, .36f, .9f, .92f, .62f), S(-2.24f, .83f, .28f, .98f, 1.02f, .68f), S(-2.08f, .88f, .24f, 1.02f, 1.07f, .71f), S(-1.6f, .9f, .19f, 1.02f, 1.07f, .72f), S(-.85f, .91f, .19f, 1.0f, 1.42f, .58f), S(-.1f, .915f, .19f, .97f, 1.46f, .6f), S(.42f, .91f, .19f, .97f, 1.42f, .58f), S(1.18f, .905f, .19f, .95f, 1.0f, .74f), S(1.75f, .89f, .2f, .9f, .955f, .72f), S(2.12f, .85f, .22f, .82f, .875f, .67f), S(2.25f, .8f, .26f, .74f, .785f, .62f), S(2.32f, .72f, .31f, .66f, .69f, .56f) }, Panes = new[] { (-1.25f, -.2f), (-.1f, .95f) }, Front = (.45f, 1.17f), Back = (-.88f, -1.58f), Wheels = new[] { -1.4f, 1.4f }, Doors = new[] { -.98f, -.14f, .88f } };
        switch (kind)
        {
            case 1: return Van();
            case 2: return new Spec { At = new[] { S(-6, 1.17f, .42f, 1.2f, 2.86f, 1.02f), S(-5.85f, 1.25f, .33f, 1.2f, 3.0f, 1.1f), S(5.6f, 1.25f, .33f, 1.2f, 3.02f, 1.1f), S(5.92f, 1.2f, .36f, 1.12f, 2.9f, 1.06f), S(6, 1.12f, .4f, 1.05f, 2.8f, 1.0f) }, Panes = new[] { (-5.4f, -4.0f), (-3.92f, -2.5f), (-2.42f, -1.0f), (-.92f, .5f), (.58f, 2.0f), (2.08f, 3.5f), (3.58f, 4.5f), (4.62f, 5.6f) }, Wheels = new[] { -3.4f, 3.7f }, Wheel = .48f, LampY = .72f, Doors = new[] { -.3f, .5f, 1.3f, 4.55f, 5.3f }, Boxy = true, Bands = new[] { (.98f, 1.1f, 3) } };
            case 3: return new Spec { At = new[] { S(-2.0f, .74f, .4f, .9f, 1.02f, .58f), S(-1.92f, .84f, .24f, .98f, 1.2f, .6f), S(-1.6f, .87f, .19f, .98f, 1.44f, .56f), S(-.5f, .88f, .19f, .96f, 1.5f, .6f), S(.35f, .88f, .19f, .96f, 1.47f, .57f), S(1.15f, .87f, .19f, .95f, 1.01f, .72f), S(1.6f, .86f, .2f, .9f, .955f, .7f), S(1.88f, .81f, .23f, .81f, .86f, .64f), S(1.99f, .75f, .27f, .73f, .77f, .58f), S(2.05f, .67f, .32f, .65f, .68f, .52f) }, Panes = new[] { (-1.45f, -.4f), (-.3f, .9f) }, Front = (.38f, 1.14f), Back = (-1.62f, -1.99f), Wheels = new[] { -1.28f, 1.25f }, Doors = new[] { -.34f, .8f } };
            case 4: return new Spec { At = new[] { S(-2.3f, .82f, .5f, 1.08f, 1.3f, .64f), S(-2.22f, .92f, .34f, 1.14f, 1.5f, .68f), S(-1.95f, .95f, .28f, 1.14f, 1.72f, .68f), S(-.3f, .96f, .27f, 1.12f, 1.78f, .7f), S(.45f, .96f, .27f, 1.1f, 1.72f, .68f), S(1.12f, .95f, .27f, 1.08f, 1.14f, .8f), S(1.95f, .93f, .29f, 1.02f, 1.07f, .78f), S(2.25f, .88f, .34f, .9f, .94f, .72f), S(2.34f, .8f, .42f, .8f, .82f, .64f) }, Panes = new[] { (-2.0f, -1.2f), (-1.1f, -.2f), (-.1f, .95f) }, Front = (.48f, 1.1f), Back = (-1.97f, -2.28f), Wheels = new[] { -1.4f, 1.42f }, Wheel = .39f, LampY = .82f, Doors = new[] { -1.12f, -.14f, .86f } };
            case 5: return new Spec { At = new[] { S(-2.7f, .86f, .52f, 1.06f, 1.065f, .8f), S(-2.62f, .94f, .4f, 1.1f, 1.105f, .86f), S(-.62f, .95f, .3f, 1.1f, 1.105f, .86f), S(-.6f, .95f, .3f, 1.1f, 1.6f, .68f), S(-.5f, .95f, .3f, 1.1f, 1.76f, .68f), S(.5f, .95f, .3f, 1.08f, 1.74f, .68f), S(1.2f, .95f, .3f, 1.05f, 1.12f, .8f), S(2.2f, .93f, .32f, 1.0f, 1.05f, .78f), S(2.55f, .88f, .38f, .88f, .92f, .72f), S(2.64f, .8f, .46f, .78f, .8f, .64f) }, Panes = new[] { (-.42f, .1f), (.2f, 1.0f) }, Front = (.53f, 1.18f), Back = (-.5f, -.6f), Wheels = new[] { -1.72f, 1.66f }, Wheel = .4f, LampY = .8f, Doors = new[] { -.45f, .15f, .92f }, Bed = -.66f };
            case 6: return saloon;
            case 7: saloon.Bands = new[] { (.5f, .78f, 0) }; return saloon;
            case 8: { var v = Van(); foreach (var q in v.At) if (q[4] > 1.9f) q[4] += .32f; v.Panes = new[] { (.6f, 1.5f), (-1.6f, -.8f) }; v.Bands = new[] { (.86f, 1.06f, 1) }; return v; }
            case 9: return new Spec { At = new[] { S(-4.1f, 1.14f, .5f, 1.3f, 2.86f, 1.06f), S(-4.0f, 1.22f, .42f, 1.3f, 2.95f, 1.12f), S(1.72f, 1.22f, .4f, 1.3f, 2.95f, 1.12f), S(1.8f, 1.2f, .4f, 1.34f, 2.66f, 1.04f), S(3.7f, 1.22f, .4f, 1.34f, 2.72f, 1.06f), S(4.02f, 1.18f, .44f, 1.26f, 2.6f, 1.02f), S(4.1f, 1.1f, .48f, 1.18f, 2.5f, .96f) }, Panes = new[] { (1.95f, 2.7f), (2.85f, 3.75f) }, Wheels = new[] { -2.5f, 2.9f }, Wheel = .5f, LampY = .8f, Doors = new[] { -3.2f, -1.7f, -.6f, .5f, 1.6f, 1.9f, 2.78f, 3.72f }, Boxy = true, Bands = new[] { (1.02f, 1.2f, 2) }, Twin = 1 };
            default: return saloon;
        }
        Spec Van() => new() { At = new[] { S(-2.6f, .9f, .42f, 1.12f, 2.1f, .8f), S(-2.5f, .98f, .32f, 1.14f, 2.22f, .84f), S(-.3f, .99f, .28f, 1.14f, 2.28f, .86f), S(.85f, .99f, .28f, 1.12f, 2.2f, .82f), S(1.72f, .98f, .28f, 1.1f, 1.2f, .84f), S(2.35f, .95f, .3f, .98f, 1.02f, .8f), S(2.55f, .88f, .36f, .84f, .86f, .7f), S(2.62f, .8f, .42f, .76f, .77f, .62f) }, Panes = new[] { (.45f, 1.5f) }, Front = (.88f, 1.7f), Wheels = new[] { -1.55f, 1.72f }, Wheel = .35f, LampY = .74f, Doors = new[] { -1.0f, .36f, 1.4f }, Boxy = true };
    }

    /// <summary>Faces, collected first; Finish gives every corner the mean of the faces round it that do not turn away by more than 38 degrees, so edges stay edges and round is round.</summary>
    public sealed class Skin
    {
        readonly List<Vector3> p = new(); readonly List<(float, float)> part = new();
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float kind, float tone = 0) { if ((c - a).Cross(b - a).LengthSquared() + (d - a).Cross(c - a).LengthSquared() < 1e-12f) return; p.Add(a); p.Add(b); p.Add(c); p.Add(d); part.Add((kind, tone)); }
        public void Box(Vector3 c, Vector3 h, float kind, float tone = 0)
        {
            Vector3 P(int x, int y, int z) => c + new Vector3(x * h.X, y * h.Y, z * h.Z); Quad(P(-1, -1, 1), P(-1, 1, 1), P(1, 1, 1), P(1, -1, 1), kind, tone); Quad(P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1), P(-1, -1, -1), kind, tone);
            Quad(P(1, -1, 1), P(1, 1, 1), P(1, 1, -1), P(1, -1, -1), kind, tone); Quad(P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), P(-1, -1, 1), kind, tone); Quad(P(-1, 1, 1), P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), kind, tone); Quad(P(-1, -1, -1), P(-1, -1, 1), P(1, -1, 1), P(1, -1, -1), kind, tone);
        }
        /// <summary>seat: height of the driver's head and how far forward it is; the glass draws an outline there.</summary>
        public ArrayMesh Finish(Material mat, Vector2 seat)
        {
            int n = part.Count; var fn = new Vector3[n]; var at = new Dictionary<Vector3I, List<int>>(); Vector3I Key(Vector3 q) => new((int)MathF.Round(q.X * 800), (int)MathF.Round(q.Y * 800), (int)MathF.Round(q.Z * 800));
            for (int f = 0; f < n; f++) { Vector3 a = p[4 * f], b = p[4 * f + 1], c = p[4 * f + 2], d = p[4 * f + 3]; fn[f] = (c - a).Cross(b - a) + (d - a).Cross(c - a); for (int k = 0; k < 4; k++) { var q = Key(p[4 * f + k]); if (!at.TryGetValue(q, out var l)) at[q] = l = new(); if (!l.Contains(f)) l.Add(f); } }
            var m = new Mesher(); for (int f = 0; f < n; f++) { var own = fn[f].Normalized(); int k0 = 0; for (int k = 0; k < 4; k++) { var s = Vector3.Zero; foreach (int g in at[Key(p[4 * f + k])]) if (fn[g].Normalized().Dot(own) > 0.79f) s += fn[g]; int v = m.Vert(p[4 * f + k], s.Normalized(), part[f].Item1, part[f].Item2, seat.X, seat.Y); if (k == 0) k0 = v; } m.Quad(k0, k0 + 1, k0 + 2, k0 + 3); }
            return m.Done(mat);
        }
    }

    /// <summary>far: 0 near by, 1 across the street, 2 down the street, 3 a few points of the picture and for the shadow.</summary>
    public static ArrayMesh Make(int kind, Material mat, int far)
    {
        bool plain = far == 3; var c = Of(kind); var skin = new Skin(); float[][] st = c.At; float z0 = st[0][0], z1 = st[^1][0]; int nA = far == 0 ? 11 : far == 1 ? 5 : plain ? 1 : 3, nB = far == 0 ? 7 : far == 1 ? 3 : 1, nC = far == 0 ? 6 : far == 1 ? 2 : 1, rows = nA + nB + nC; float step = far == 0 ? (c.Boxy ? 0.16f : 0.085f) : far == 1 ? 0.30f : plain ? 9 : 1.3f;
        // between the given sections every line runs as a curve that never swings beyond them (monotone cubic): with straight pieces the outline had a corner at each
        float Lean(int i, int k) { float S(int j) => (st[j + 1][k] - st[j][k]) / (st[j + 1][0] - st[j][0]); if (i == 0) return S(0); if (i == st.Length - 1) return S(i - 1); float a = S(i - 1), b = S(i); return a * b <= 0 ? 0 : 2 * a * b / (a + b); }
        float[] Raw(float z) { int i = 0; while (i + 2 < st.Length && st[i + 1][0] < z) i++; float h = st[i + 1][0] - st[i][0], t = Mathf.Clamp((z - st[i][0]) / h, 0, 1); var r = new float[6]; r[0] = Mathf.Lerp(st[i][0], st[i + 1][0], t); for (int k = 1; k < 6; k++) r[k] = far >= 2 ? Mathf.Lerp(st[i][k], st[i + 1][k], t) : (2 * t * t * t - 3 * t * t + 1) * st[i][k] + (t * t * t - 2 * t * t + t) * h * Lean(i, k) + (3 * t * t - 2 * t * t * t) * st[i + 1][k] + (t * t * t - t * t) * h * Lean(i + 1, k); return r; }
        float[] Cut(float z) { var r = Raw(z); if (plain) { r[1] -= 0.03f; r[3] -= 0.07f; r[4] -= 0.07f; r[5] -= 0.03f; /* it throws the shadow of the finer ones: where it came through them their paint was full of scales */ } if (far >= 2 || c.Bed != 0 && MathF.Abs(z - c.Bed) < 0.25f) return r; float d = MathF.Min(0.07f, MathF.Min(z - z0, z1 - z)); var a = Raw(z - d); var b = Raw(z + d); for (int k = 1; k < 6; k++) r[k] = (a[k] + b[k] + 2 * r[k]) / 4; return r; }
        // where along the car the sections lie: at every given one, at the window posts, and between them as finely as asked
        var zs = new SortedSet<float>(); foreach (var q in st) zs.Add(q[0]); if (!plain) { foreach (var (a, b) in c.Panes) { zs.Add(a); zs.Add(b); } if (!c.Boxy) { zs.Add(c.Front.Top); zs.Add(c.Front.Foot); zs.Add(c.Back.Top); zs.Add(c.Back.Foot); } zs.Add(z1 - 0.26f); zs.Add(z0 + 0.2f); } zs.RemoveWhere(q => q < z0 || q > z1);
        var line = new List<float>(); float last = float.NaN; foreach (float z in zs) { if (!float.IsNaN(last)) { if (z - last < 0.012f) continue; int k = Math.Max(1, (int)MathF.Ceiling((z - last) / step)); for (int i = 1; i < k; i++) line.Add(last + (z - last) * i / k); } line.Add(z); last = z; }
        // half a section: up the side, up the windows, in over the roof (or the bonnet)
        Vector2 Point(float[] q, int r)
        {
            float w = q[1], y0 = q[2], yb = q[3], yr = q[4], wr = q[5], cab = Mathf.Clamp((yr - yb) / 0.35f, 0, 1), edge = yr - 0.055f * cab, xb = w * 0.965f;
            if (r <= nA) { float a = r / (float)nA; return new(w * (1 - 0.09f * MathF.Pow(1 - a, 4) - 0.035f * MathF.Pow(a, 6)) - 0.011f * MathF.Exp(-MathF.Pow((a - 0.62f) / 0.07f, 2)), Mathf.Lerp(y0, yb, a)); }
            if (r <= nA + nB) { float b = (r - nA) / (float)nB; return new(Mathf.Lerp(xb, wr, MathF.Pow(b, c.Boxy ? 2.6f : 1.25f)), Mathf.Lerp(yb, edge, b)); }
            float e = (r - nA - nB) / (float)nC; return new(wr * (1 - e), edge + (yr - edge + 0.014f) * MathF.Sin(e * MathF.PI / 2));
        }
        int n = line.Count; var g = new Vector2[n, rows + 1]; var cut = new float[n][]; for (int i = 0; i < n; i++) { cut[i] = Cut(line[i]); for (int r = 0; r <= rows; r++) g[i, r] = Point(cut[i], r); }
        Vector3 At(int i, int r, int side) => new(g[i, r].X * side, g[i, r].Y, line[i]); float arch = c.Wheel * 1.17f;
        bool Pane(float z) { foreach (var (a, b) in c.Panes) if (z > a && z < b) return true; return false; }
        for (int i = 0; i + 1 < n; i++) for (int r = 0; r < rows; r++)
            {
                float z = (line[i] + line[i + 1]) / 2, y = (g[i, r].Y + g[i + 1, r].Y + g[i, r + 1].Y + g[i + 1, r + 1].Y) / 4, cab = (cut[i][4] - cut[i][3] + cut[i + 1][4] - cut[i + 1][3]) / 2, part = 0, tone = 0, b = (r + 0.5f - nA) / nB; if (r < nA)
                {
                    if (!plain && r == 0) part = 3; if (!plain) foreach (var (lo, hi, t) in c.Bands) if (y > lo - Over && y < hi + Over) { part = 7; tone = t; }
                    if (!plain && !c.Boxy | z1 - z < 0.2f && z > z1 - 0.26f && MathF.Abs(y - c.LampY) < c.LampH + Over) { part = 4; tone = c.LampY; } if (!plain && z < z0 + 0.2f && MathF.Abs(y - c.LampY - 0.13f) < c.LampH + Over) { part = 5; tone = c.LampY + 0.13f; }
                }
                else if (r < nA + nB) { if (cab > 0.16f && (plain ? !(c.Boxy && c.Panes.Length < 5) : Pane(z) && b > 0.08f && b < 0.93f)) { part = 1; tone = cut[i][3]; } else if (!plain && !c.Boxy && c.Front.Foot > 0 && c.Panes[^1].B < z && z < c.Front.Foot && cab > 0.03f) { part = 1; tone = cut[i][3]; } /* the corner between the last window and the windscreen */ }
                else if (!c.Boxy || c.Front.Foot > 0) { if (plain ? cab is > 0.12f and < 0.36f : (z > c.Front.Top && z < c.Front.Foot && c.Front.Foot > 0 || z < c.Back.Top && z > c.Back.Foot && c.Back.Top < 0) && cab > 0.03f) { part = 1; tone = cut[i][3]; } }
                for (int side = 1; side >= -1; side -= 2)
                {
                    Vector3 p0 = At(i, r, side), p1 = At(i, r + 1, side), p2 = At(i + 1, r + 1, side), p3 = At(i + 1, r, side); if (!plain && r < nA)
                    {   // the wheel arch: what lies wholly inside it goes, what lies partly inside is drawn back to its edge
                        int inside = 0; Vector3 Edge(Vector3 q) { foreach (float wz in c.Wheels) { float dz = q.Z - wz, dy = q.Y - c.Wheel, d = MathF.Sqrt(dz * dz + dy * dy); if (d < arch) { inside++; float k = arch / MathF.Max(d, 0.02f); return new(q.X, c.Wheel + dy * k, wz + dz * k); } } return q; }
                        p0 = Edge(p0); p1 = Edge(p1); p2 = Edge(p2); p3 = Edge(p3); if (inside == 4) continue;
                    }
                    if (side < 0) skin.Quad(p0, p1, p2, p3, part, tone); else skin.Quad(p3, p2, p1, p0, part, tone);
                }
            }
        // front and back: the same rows carried across, a little rounded
        int cols = far == 0 ? 16 : far == 1 ? 8 : plain ? 1 : 5; float round = c.Boxy ? 0.05f : 0.085f; for (int e = 0; e < 2; e++)
        {
            int i = e == 0 ? 0 : n - 1; float s = e == 0 ? -1 : 1, w = cut[i][1]; Vector3 F(int r, int k) { float u = -1 + 2f * k / cols; return new(g[i, r].X * u, g[i, r].Y, line[i] + s * round * (1 - u * u) ); }
            for (int r = 0; r < rows; r++) for (int k = 0; k < cols; k++)
                {
                    Vector3 a = F(r, k), b = F(r + 1, k), q = F(r + 1, k + 1), d = F(r, k + 1); var m = (a + b + q + d) / 4; float x = MathF.Abs(m.X) / w, part = 0, tone = 0, top = cut[i][4]; if (!plain && r < nA) foreach (var (lo, hi, t) in c.Bands) if (m.Y > lo - Over && m.Y < hi + Over) { part = 7; tone = t; }
                    if (r < nA && m.Y < cut[i][2] + 0.1f) part = 3; bool tall = top - cut[i][3] > 0.6f;
                    if (e == 1) { if (tall && m.Y > cut[i][3] + 0.04f && m.Y < top - (kind == 2 ? 0.42f : 0.2f) && x < 0.93f) { part = 1; tone = cut[i][3]; } else if (kind == 2 && m.Y >= top - 0.42f && m.Y < top - 0.12f && x < 0.7f) part = 9; else if (MathF.Abs(m.Y - c.LampY) < c.LampH + Over && x > 0.58f) { part = 4; tone = c.LampY; } else if (m.Y > c.LampY - 0.2f && m.Y < c.LampY + 0.05f && x < 0.52f) part = 3; }
                    else { if (tall && m.Y > cut[i][3] + 0.1f && m.Y < top - 0.35f && x is < 0.85f and > 0.06f) { part = 1; tone = cut[i][3]; } else if (MathF.Abs(m.Y - c.LampY - 0.13f) < c.LampH + Over && x > (c.Boxy ? 0.8f : 0.62f)) { part = 5; tone = c.LampY + 0.13f; } }
                    if (s > 0) skin.Quad(a, b, q, d, part, tone); else skin.Quad(d, q, b, a, part, tone);
                }
        }
        Wheels(c, skin, far); if (far < 2) Fittings(kind, c, skin, far, Cut, Point, nA); return skin.Finish(mat, kind switch { 2 => new(2.05f, 5.0f), 9 => new(2.15f, 2.7f), 1 or 8 => new(1.72f, 0.75f), 4 or 5 => new(1.45f, 0.1f), _ => new(1.18f, 0.08f) });
    }

    static void Wheels(Spec c, Skin skin, int far)
    {
        int n = far == 0 ? 28 : far == 1 ? 12 : far == 2 ? 9 : 6; float R = c.Wheel, wide = R * 0.62f; foreach (float z in c.Wheels) for (int side = 1; side >= -1; side -= 2)
            {
                float w = 0; foreach (var q in c.At) w = MathF.Max(w, q[1]); w = (w - 0.03f) * side; Vector3 P(float a, float r, float x) => new(w + side * x, R + MathF.Cos(a) * r, z + MathF.Sin(a) * r);
                void Q(Vector3 a, Vector3 b, Vector3 d, Vector3 e, float part) { if (side > 0) skin.Quad(a, b, d, e, part); else skin.Quad(e, d, b, a, part); }
                for (int i = 0; i < n; i++)
                {
                    float a = i * MathF.Tau / n, b = (i + 1) * MathF.Tau / n; Q(P(a, R, -wide), P(a, R, -0.03f), P(b, R, -0.03f), P(b, R, -wide), 2); if (far == 3) { Q(P(a, R, -0.03f), P(a, 0, -0.03f), P(b, 0, -0.03f), P(b, R, -0.03f), 2); continue; } if (far == 2) { Q(P(a, R, -0.03f), P(a, R * 0.62f, -0.01f), P(b, R * 0.62f, -0.01f), P(b, R, -0.03f), 2); Q(P(a, R * 0.62f, -0.01f), P(a, 0, -0.01f), P(b, 0, -0.01f), P(b, R * 0.62f, -0.01f), 6); continue; }
                    Q(P(a, R, -0.03f), P(a, R * 0.94f, 0), P(b, R * 0.94f, 0), P(b, R, -0.03f), 2); Q(P(a, R * 0.94f, 0), P(a, R * 0.69f, 0.004f), P(b, R * 0.69f, 0.004f), P(b, R * 0.94f, 0), 2); Q(P(a, R * 0.69f, 0.004f), P(a, R * 0.62f, -0.02f), P(b, R * 0.62f, -0.02f), P(b, R * 0.69f, 0.004f), 6);
                    Q(P(a, R * 0.62f, -0.07f), P(a, 0, -0.07f), P(b, 0, -0.07f), P(b, R * 0.62f, -0.07f), 3);
                }
                if (far >= 2) continue; int spokes = c.Boxy ? 8 : 5; for (int i = 0; i < spokes; i++) { float a = i * MathF.Tau / spokes, d = far == 0 ? 0.2f : 0.3f; Q(P(a - d * 0.7f, R * 0.64f, -0.022f), P(a - d * 1.6f, R * 0.16f, -0.012f), P(a + d * 1.6f, R * 0.16f, -0.012f), P(a + d * 0.7f, R * 0.64f, -0.022f), 6); }
                for (int i = 0; i < 6; i++) { float a = i * MathF.Tau / 6, b = (i + 1) * MathF.Tau / 6; Q(P(a, R * 0.2f, -0.012f), P(a, 0, -0.006f), P(b, 0, -0.006f), P(b, R * 0.2f, -0.012f), 6); }
                if (far == 1) continue;   // the dark inside of the arch
                for (int i = 0; i < n; i++) { float a = i * MathF.Tau / n, b = (i + 1) * MathF.Tau / n, r = R * 1.18f; if (R + MathF.Cos((a + b) / 2) * r < R * 0.75f) continue; Q(P(b, r, -wide * 1.5f), P(b, r, -0.01f), P(a, r, -0.01f), P(a, r, -wide * 1.5f), 3); Q(P(a, r, -wide * 1.5f), P(a, 0, -wide * 1.5f), P(b, 0, -wide * 1.5f), P(b, r, -wide * 1.5f), 3); }
            }
    }

    static void Fittings(int kind, Spec c, Skin skin, int far, Func<float, float[]> cut, Func<float[], int, Vector2> point, int nA)
    {
        float z0 = c.At[0][0], z1 = c.At[^1][0]; if (far == 0) foreach (float z in c.Doors) for (int side = 1; side >= -1; side -= 2)
                {   // the gap round a door, and its handle
                    bool wheel = false; foreach (float wz in c.Wheels) wheel |= MathF.Abs(z - wz) < c.Wheel * 1.17f; var a = cut(z - 0.004f); var b = cut(z + 0.004f); for (int r = 1; r < nA; r++) { Vector2 p = point(a, r), q = point(a, r + 1); if (wheel && p.Y < c.Wheel * 2.2f) continue; Vector3 A = new((p.X + 0.002f) * side, p.Y, z - 0.005f), B = new((q.X + 0.002f) * side, q.Y, z - 0.005f), C = B + new Vector3(0, 0, 0.01f), D = A + new Vector3(0, 0, 0.01f); if (side > 0) skin.Quad(A, B, C, D, 3); else skin.Quad(D, C, B, A, 3); }
                    if (z > c.Doors[0] + 0.01f && !c.Boxy) { var h = cut(z - 0.7f); var q = point(h, nA - 1); skin.Box(new((q.X + 0.008f) * side, q.Y - 0.03f, z - 0.68f), new(0.012f, 0.012f, 0.075f), 3); }
                }
        // lips round the wheel arches, and the gaps of bonnet, boot and sills
        Vector2 Flank(float z, float y) { var q = cut(z); return point(q, 0) is var foot && y <= foot.Y ? foot : Between(q, Mathf.Clamp((y - q[2]) / (q[3] - q[2]), 0, 1) * nA); } Vector2 Between(float[] q, float r) { int i = Math.Min((int)r, nA - 1); return point(q, i).Lerp(point(q, i + 1), r - i); }
        void Line(List<Vector3> l, Vector3 across, Vector3 lift) { for (int i = 0; i + 1 < l.Count; i++) { Vector3 a = l[i] + lift, b = l[i + 1] + lift; bool turn = (b - a).Cross(across).Dot(lift) > 0; if (turn) skin.Quad(a - across, b - across, b + across, a + across, 3); else skin.Quad(a + across, b + across, b - across, a - across, 3); } }
        foreach (float wz in c.Wheels) for (int side = 1; side >= -1; side -= 2)
            {
                int seg = far == 0 ? 18 : 8; float a0 = -1.55f, r = c.Wheel * 1.17f; Vector3 P(int i, float rr, float x) { float a = a0 - 2 * a0 * i / seg, y = c.Wheel + MathF.Cos(a) * rr, z = wz + MathF.Sin(a) * rr; return new((Flank(z, y).X + x) * side, MathF.Max(y, cut(z)[2] + 0.01f), z); }
                for (int i = 0; i < seg; i++) { float low_ = c.Wheel + MathF.Min(MathF.Cos(a0 - 2 * a0 * i / seg), MathF.Cos(a0 - 2 * a0 * (i + 1) / seg)) * (r + 0.055f); if (low_ < cut(wz)[2] + 0.05f) continue; /* it ends above the sill */ void Q(float r0, float x0, float r1, float x1) { Vector3 a = P(i, r0, x0), b = P(i, r1, x1), d = P(i + 1, r1, x1), e = P(i + 1, r0, x0); if (side > 0) skin.Quad(a, b, d, e, kind is 4 or 5 ? 3 : 0); else skin.Quad(e, d, b, a, kind is 4 or 5 ? 3 : 0); } Q(r + 0.055f, 0.0005f, r + 0.018f, 0.017f); Q(r + 0.018f, 0.017f, r - 0.006f, 0.012f); if (far == 0) Q(r - 0.006f, 0.012f, r - 0.012f, -0.05f); }
            }
        if (far == 0)
        {
            for (int side = 1; side >= -1; side -= 2) if (c.Doors.Length > 1 && !c.Boxy) { var l = new List<Vector3>(); for (int i = 0; i <= 14; i++) { float z = Mathf.Lerp(c.Doors[0], c.Doors[^1], i / 14f); if (c.Wheels.Any(w => MathF.Abs(z - w) < c.Wheel * 1.3f)) continue; float y = cut(z)[2] + 0.13f; l.Add(new(Flank(z, y).X * side, y, z)); } Line(l, new(0, 0.005f, 0), new(0.003f * side, 0, 0)); }
            void Lid(float from, float to) { for (int side = 1; side >= -1; side -= 2) { var l = new List<Vector3>(); for (int i = 0; i <= 12; i++) { float z = Mathf.Lerp(from, to, i / 12f); var q = point(cut(z), nA + 7 + 1); l.Add(new(q.X * side, q.Y, z)); } Line(l, new(0.005f, 0, 0), new(0, 0.003f, 0)); var x = new List<Vector3>(); var e = cut(to); for (int r = nA + 8; r <= nA + 13; r++) { var q = point(e, r); x.Add(new(q.X * side, q.Y, to)); } Line(x, new(0, 0, 0.005f), new(0, 0.003f, 0)); } }
            if (!c.Boxy && c.Front.Foot > 0) Lid(c.Front.Foot + 0.03f, z1 - 0.17f); if (kind is 0 or 6 or 7) Lid(c.Back.Foot - 0.03f, z0 + 0.12f);
        }
        float mz = c.Front.Foot > 0 ? c.Front.Foot - 0.3f : z1 - 0.12f; var mc = cut(mz); for (int side = 1; side >= -1; side -= 2) { float big = kind is 2 or 9 ? 1.9f : 1; skin.Box(new((mc[1] + 0.07f) * side, mc[3] + 0.07f * big, mz), new(0.075f, 0.055f * big, 0.045f), kind is 2 or 9 ? 3 : 0); }
        skin.Box(new(0, c.LampY - 0.25f, z1 + (c.Boxy ? 0.055f : 0.088f)), new(0.26f, 0.055f, 0.008f), 7, 7); skin.Box(new(0, c.LampY - 0.05f, z0 - (c.Boxy ? 0.055f : 0.088f)), new(0.26f, 0.055f, 0.008f), 7, 7);   // number plates
        float roof = cut(-0.1f)[4]; void Blue(float y, float z, float w) { skin.Box(new(0, y, z), new(0.09f, 0.03f, 0.09f), 3); skin.Box(new(-w * 0.55f, y + 0.02f, z), new(w * 0.42f, 0.05f, 0.1f), 8, 0); skin.Box(new(w * 0.55f, y + 0.02f, z), new(w * 0.42f, 0.05f, 0.1f), 8, 1); }
        switch (kind)
        {
            case 5: skin.Box(new(0, 1.107f, -1.66f), new(0.74f, 0.004f, 0.94f), 3); foreach (int s in new[] { 1, -1 }) skin.Box(new(0.8f * s, 1.12f, -1.66f), new(0.05f, 0.02f, 0.96f), 3); break;   // the bed, open and dark
            case 4: foreach (int s in new[] { 1, -1 }) skin.Box(new(0.6f * s, roof + 0.03f, -0.7f), new(0.02f, 0.02f, 0.95f), 10); break;
            case 6: skin.Box(new(0, roof + 0.09f, -0.05f), new(0.3f, 0.075f, 0.09f), 9); break;
            case 7: Blue(roof + 0.06f, -0.1f, 0.55f); break;
            case 8: Blue(cut(0.55f)[4] + 0.05f, 0.6f, 0.75f); foreach (int s in new[] { 1, -1 }) { skin.Box(new(0.995f * s, 1.55f, -0.35f), new(0.006f, 0.26f, 0.08f), 7, 5); skin.Box(new(0.995f * s, 1.55f, -0.35f), new(0.007f, 0.08f, 0.26f), 7, 5); } break;
            case 9:
                Blue(2.78f, 3.2f, 0.95f); foreach (int s in new[] { 1, -1 }) { for (int k = 0; k < 4; k++) skin.Box(new(1.215f * s, 1.95f, -3.4f + k * 1.36f), new(0.012f, 0.55f, 0.6f), 10); skin.Box(new(0.3f * s, 3.1f, -0.9f), new(0.035f, 0.05f, 3.6f), 10); } for (int k = 0; k < (far == 0 ? 16 : 7); k++) skin.Box(new(0, 3.1f, -4.3f + k * (far == 0 ? 0.44f : 1.0f)), new(0.3f, 0.02f, 0.02f), 10); break;
            case 2: skin.Box(new(0, 3.08f, -3), new(0.8f, 0.09f, 1.4f), 3); foreach (int k in new[] { -1, 1 }) skin.Box(new(1.252f, 1.45f, 0.5f + 0.42f * k), new(0.006f, 0.95f, 0.36f), 1); break;
        }
    }
}
