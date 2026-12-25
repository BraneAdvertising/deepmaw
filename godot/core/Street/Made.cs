using System;
using System.Collections.Generic;

using V = Making.V;
namespace Deepmaw.Core;

/// <summary>Which recipe (core/Make) each kind of street thing comes from, and the numbers of the game that follow from it. Three of each kind: other proportions, colours, age. The same on every PC.</summary>
public static class Made
{
    public const int Variants = 3;
    /// <summary>The recipe of a kind, or null: its shape is still drawn by hand (game/Street/FurnitureView.cs).</summary>
    public static string Recipe(Thing t) => t switch
    {
        Thing.Sign => "traffic sign", Thing.Bin => "bin", Thing.Bench => "bench", Thing.Hydrant => "hydrant", Thing.Letterbox => "letterbox", Thing.Planter => "planter", Thing.Rack => "bicycle rack", Thing.Table => "cafe set", Thing.Kiosk => "kiosk", Thing.Parasol => "parasol", Thing.PowerBox => "power box", Thing.NewsBox => "news box", Thing.Meter => "parking meter", Thing.Bollard => "bollard", Thing.Cone => "cone", Thing.Barrier => "barrier",
        Thing.Dumpster => "dumpster", Thing.Bag => "bag", Thing.Boxes => "boxes", Thing.Scooter => "scooter", Thing.Stall => "stall", Thing.Cart => "food cart", Thing.Vending => "vending machine", Thing.Phone => "phone box", Thing.Column => "poster column", Thing.StreetName => "street name", Thing.BusStop => "bus stop", Thing.Board => "sandwich board", Thing.HandCart => "hand cart", Thing.Trolley => "trolley", _ => null
    };
    public static float Age(int variant) => 0.08f + 0.17f * variant; public static float Style(int variant) => variant * 0.5f; public static uint Seed(Thing t, int variant) => (uint)t * 16 + (uint)variant + 3;
    public static Making.Thing One(Thing t, int variant) => Making.Recipes.Make(Recipe(t), Seed(t, variant), Age(variant), Style(variant));
    /// <summary>Which of the three stands here: a block has its own style, one in four is another one.</summary>
    public static int Of(float x, float z, Thing t)
    {
        static uint H(int a, int b, int c) { uint h = (uint)(a * 374761393 + b * 668265263 + c * 1274126177); h = (h ^ (h >> 13)) * 1274126177; return h ^ (h >> 16); } uint own = H((int)MathF.Floor(x * 2), (int)MathF.Floor(z * 2), (int)t); return (int)((own % 4 == 0 ? own >> 4 : H((int)MathF.Floor(x / Town.PitchX), (int)MathF.Floor(z / Town.PitchZ), t is Thing.Hydrant or Thing.Bin or Thing.Bench or Thing.Bollard ? 0 : (int)t)) % Variants);
    }

    readonly struct Numbers { public readonly float[] Kilos; public readonly V[][] Hull; public readonly float[] Rest; public readonly float Mean, Tall, Wide, Long; public Numbers(float[] k, V[][] hull, float[] rest, float mean, float tall, float wide, float longest) { Kilos = k; Hull = hull; Rest = rest; Mean = mean; Tall = tall; Wide = wide; Long = longest; } }
    static readonly Dictionary<Thing, Numbers> all = Weigh();
    static Dictionary<Thing, Numbers> Weigh()
    {
        Making.Street.Fill(); var d = new Dictionary<Thing, Numbers>(); foreach (Thing t in Enum.GetValues<Thing>()) if (Recipe(t) != null) { var k = new float[Variants]; var hull = new V[Variants][]; var rest = new float[Variants * 8]; float sum = 0, tall = 0, wide = 0, most = 0; for (int v = 0; v < Variants; v++) { var m = One(t, v); k[v] = m.Weight; hull[v] = Corners(m); for (int e = 0; e < 4; e++) (rest[v * 8 + e], rest[v * 8 + 4 + e]) = Settled(hull[v], m.Balance, e); sum += m.Weight; var s = m.Size; tall = MathF.Max(tall, s.Y); wide = MathF.Max(wide, MathF.Min(s.X, s.Z) / 2); most = MathF.Max(most, MathF.Max(s.X, MathF.Max(s.Y, s.Z))); } d[t] = new(k, hull, rest, sum / Variants, tall, wide, most); } return d;
    }
    /// <summary>The outermost corners of what stays in one piece when it breaks, at most 26: on them it comes to rest.</summary>
    static V[] Corners(Making.Thing t)
    {
        var (of, _) = t.Pieces(); var l = new List<V>(); for (int i = 0; i < t.Parts.Count; i++) if (of[i] == 0) { var p = t.Parts[i]; for (int c = 0; c < 8; c++) l.Add(p.Pose.Place(p.Middle + new V((c & 1) == 0 ? p.Half.X : -p.Half.X, (c & 2) == 0 ? p.Half.Y : -p.Half.Y, (c & 4) == 0 ? p.Half.Z : -p.Half.Z))); }
        var far = new List<V>(); for (int d = 0; d < 27; d++) { if (d == 13) continue; float a = d % 3 - 1, b = d / 3 % 3 - 1, c = d / 9 - 1, best = float.MinValue; V at = V.Zero; foreach (var q in l) { float s = q.X * a + q.Y * b + q.Z * c; if (s > best) { best = s; at = q; } } if (!far.Contains(at)) far.Add(at); } return far.ToArray();
    }
    static (int X, int Z) Way(int side) => side switch { 0 => (0, 1), 1 => (1, 0), 2 => (0, -1), _ => (-1, 0) };
    static float Low(V[] hull, int side, float sin, float cos, float high) { var (x, z) = Way(side); float low = float.MaxValue; foreach (var p in hull) low = MathF.Min(low, high * p.Y * cos - (p.X * x + p.Z * z) * sin); return low; }
    /// <summary>The angle at which it lies quietly on that side: where its weight is lowest.</summary>
    static (float Angle, float High) Settled(V[] hull, V heavy, int side) { var (x, z) = Way(side); float best = float.MaxValue, at = MathF.PI / 2; for (int i = 0; i <= 60; i++) { float a = 1 + 0.02f * i, sin = MathF.Sin(a), cos = MathF.Cos(a), y = heavy.Y * cos - (heavy.X * x + heavy.Z * z) * sin - Low(hull, side, sin, cos, 1); if (y < best) { best = y; at = a; } } return (at, best); }
    /// <summary>How far below its foot the lowest corner of a thing hangs that is tipped towards one of its four sides (0: its front, then on by quarter turns).</summary>
    public static float Low(Thing t, int variant, int side, float sin, float cos, float high) => Low(all[t].Hull[variant], side, sin, cos, high);
    public static float Rest(Thing t, int variant, int side) => all[t].Rest[variant * 8 + side];
    /// <summary>Over which of its four sides it goes when it is pushed in this direction (radians, 0: towards its front). A long thing does not come to stand on its end.</summary>
    public static int Side(Thing t, int variant, float turn)
    {
        float q = turn / (MathF.PI / 2); int near = (int)MathF.Floor(q + 0.5f), next = q > near ? near + 1 : near - 1; near &= 3; next &= 3; var r = all[t].Rest; return r[variant * 8 + 4 + near] > 1.3f * r[variant * 8 + 4 + next] ? next : near;
    }
    public static float Kilos(Thing t, int variant) => all.TryGetValue(t, out var n) ? n.Kilos[variant] : 0;
    /// <summary>What a kilogram is worth to a body: the geometric mean of what the eight things of the web's street give there for theirs.</summary>
    public const float Worth = 0.015f;
    public static float Feed(Thing t, int variant, float web) => !all.TryGetValue(t, out var n) ? web : t <= Thing.Covered ? web * n.Kilos[variant] / n.Mean : Worth * n.Kilos[variant];
    /// <summary>How large it is for a mouth: its longest side; what is slim folds up.</summary>
    public static float Mouth(Thing t) => !all.TryGetValue(t, out var n) ? 0 : n.Long * (n.Wide < 0.12f * n.Long ? 0.7f : 1);
    public static float Tall(Thing t) => all.TryGetValue(t, out var n) ? n.Tall : 1.5f; public static float Wide(Thing t) => all.TryGetValue(t, out var n) ? n.Wide : 1;
    /// <summary>The body radius it takes to move it goes by its weight.</summary>
    public static float Bulk(Thing t) => all.TryGetValue(t, out var n) ? 0.15f + 0.14f * MathF.Cbrt(n.Mean) : 0.45f;
    /// <summary>Tall or heavy: it goes over and stays there, it does not fly.</summary>
    public static bool Stands(Thing t) => t > Thing.Covered && t < Thing.Fence && all.TryGetValue(t, out var n) && (n.Tall > 1.5f || n.Mean > 220);
}

public sealed partial class Furniture
{
    /// <summary>What came with the recipes: more kinds along kerbs, house walls, corners and on the wide pavement of the boulevard. Dice of its own; nothing stands within a body's width of what was there before.</summary>
    void More(Town t)
    {
        var g = new Rng(0x3ade1u); var by = new Dictionary<(int, int), List<int>>(); static (int, int) Key(float x, float z) => ((int)MathF.Floor(x / 8), (int)MathF.Floor(z / 8)); void Note(int i) { var k = Key(All[i].X, All[i].Z); if (!by.TryGetValue(k, out var l)) by[k] = l = new(); l.Add(i); } for (int i = 0; i < All.Count; i++) Note(i);
        bool Clear(float x, float z, float wide) { var (a, b) = Key(x, z); for (int i = a - 1; i <= a + 1; i++) for (int j = b - 1; j <= b + 1; j++) if (by.TryGetValue((i, j), out var l)) foreach (int k in l) { var q = All[k]; float r = wide + (q.What == Thing.Shelter ? 2.4f : q.What is Thing.Bench or Thing.Rack ? 1 : Wide(q.What)) + 0.9f; if ((q.X - x) * (q.X - x) + (q.Z - z) * (q.Z - z) < r * r) return false; } return true; }
        bool Add(Thing k, float x, float z, float yaw) { float w = MathF.Max(Wide(k), k is Thing.Stall or Thing.Dumpster or Thing.Barrier ? 1.1f : 0); if (!Clear(x, z, w)) return false; float y = t.Island.HeightAt(x, z); foreach (var tree in t.Trees) if (MathF.Abs(tree.X - x) < 1.6f + w && MathF.Abs(tree.Z - z) < 1.6f + w && (tree.X - x) * (tree.X - x) + (tree.Z - z) * (tree.Z - z) < (0.7f + w) * (0.7f + w)) return false; if (t.Solid(x + w, y + 0.5f, z) || t.Solid(x - w, y + 0.5f, z) || t.Solid(x, y + 0.5f, z + w) || t.Solid(x, y + 0.5f, z - w)) return false; All.Add(new(k, x, y, z, yaw, Size(k), 0, 0, false)); Note(All.Count - 1); return true; }
        const float W = Town.BlockW, D = Town.BlockD; for (int r = 0; r < Town.Rows; r++) for (int c = 0; c < Town.Cols; c++)
        {
            int kind = t.At(c, r); if (kind == 0) continue; float x0 = Town.ColX(c), z0 = Town.RowZ(r); bool first = c == Town.HalfCols, last = c == Town.HalfCols - 1; { int a = g.Chance(0.5f) ? 1 : -1, b = g.Chance(0.5f) ? 1 : -1; Add(Thing.StreetName, a > 0 ? x0 + 0.8f : x0 + W - 0.8f, b > 0 ? z0 + 3 : z0 + D - 3, a > 0 ? -MathF.PI / 2 : MathF.PI / 2); }
            for (int side = 0; side < 4; side++)
            {
                bool ax = side < 2, boulevard = side == 2 && first || side == 3 && last; float len = ax ? W : D, yaw = side switch { 0 => MathF.PI, 1 => 0, 2 => -MathF.PI / 2, _ => MathF.PI / 2 };
                bool Side(Thing k, float s, float o, float turn = 0) { if (boulevard) o -= 8; float x = side switch { 0 or 1 => x0 + s, 2 => x0 + o, _ => x0 + W - o }, z = side switch { 0 => z0 + o, 1 => z0 + D - o, _ => z0 + s }; return Add(k, x, z, yaw + turn); }
                float row = g.Next(); if (row < 0.12f) for (float s = 11; s < len - 10; s += 7.5f) Side(Thing.Meter, s, 0.55f); else if (row < 0.34f) { float s0 = g.Range(10, len - 22); for (int k = 0; k < 6; k++) Side(Thing.Bollard, s0 + 1.7f * k, 0.5f); } else if (row < 0.5f) { float s0 = g.Range(12, len - 20); for (int k = 0; k < 2; k++) Side(Thing.Barrier, s0 + 2.3f * k, 0.8f, MathF.PI / 2 * 0); for (int k = 0; k < 4; k++) Side(Thing.Cone, s0 - 1.4f + 2.4f * k, 1.7f); } else if (row < 0.75f) { float s0 = g.Range(10, len - 18); int n = 2 + g.Int(4); for (int k = 0; k < n; k++) Side(Thing.Scooter, s0 + 0.95f * k, 0.95f, g.Range(-0.12f, 0.12f) + 0.35f); }
                if (kind == 1) { if (g.Chance(0.5f)) { float s = g.Range(9, len - 9), o = 4.5f; if (Side(Thing.Bag, s, o)) { Side(Thing.Bag, s + 1.15f, o - 0.1f, 1.7f); Side(Thing.Boxes, s - 1.3f, o); } } if (g.Chance(0.45f)) Side(Thing.Board, g.Range(9, len - 9), 3.4f, MathF.PI / 2); if (!boulevard && g.Chance(0.25f)) Side(Thing.Dumpster, g.Range(12, len - 12), 1.05f); }
                int more = g.Int(3); for (int k = 0; k < more; k++) { float u = g.Next(), s = g.Range(9, len - 9); if (u < 0.3f) Side(Thing.PowerBox, s, 0.7f, MathF.PI); else if (u < 0.6f) Side(Thing.NewsBox, s, 0.75f, MathF.PI); else if (u < 0.75f) Side(Thing.BusStop, s, 0.6f, MathF.PI / 2); else if (u < 0.85f) Side(Thing.Trolley, s, 1.3f, g.Range(0, 6)); else Side(Thing.HandCart, s, 1.2f, MathF.PI / 2); }
                if (!boulevard) continue; for (float s = 12; s < len - 10; s += g.Range(7, 13)) { float u = g.Next(), o = g.Range(3.6f, 5.2f); Side(u < 0.25f ? Thing.Stall : u < 0.4f ? Thing.Cart : u < 0.55f ? Thing.Phone : u < 0.72f ? Thing.Column : u < 0.86f ? Thing.Vending : Thing.Board, s, o, u < 0.4f ? 0 : MathF.PI); }
            }
        }
    }
}
