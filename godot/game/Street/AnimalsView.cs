using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Dogs that go for a walk with their people, and pigeons that peck on the pavements and fly up from whoever comes. For the eye only: they are not food and the rules do not know them. Parts (CUSTOM0): r colour (0 coat, 1 dark, 2 pale), g which limb moves (1 to 4 legs, 5 tail, 6 / 7 wings, 8 head).</summary>
public partial class AnimalsView : Node3D
{
    const int Flocks = 90, Birds = 11; readonly World w; Herd dogs, birds, cats; Furniture.Item[] perch = Array.Empty<Furniture.Item>(); float[] fled = Array.Empty<float>(); int[] owners; Vector3[] at; float[] up, away; public float Fine = 1; /* a flock goes up, and from where */ public event Action<Vector3> Flew;
    public AnimalsView() { }
    public AnimalsView(World world) { w = world; }
    static Vector3 V(float x, float y, float z) => new(x, y, z);
    static void Tube(CarShapes.Skin s, (Vector3 c, float rx, float ry)[] r, int n, float part, float limb) { Vector3 P(int k, int i) { float a = i * MathF.Tau / n; return r[k].c + V(MathF.Cos(a) * r[k].rx, MathF.Sin(a) * r[k].ry, 0); } for (int k = 0; k + 1 < r.Length; k++) for (int i = 0; i < n; i++) s.Quad(P(k, i), P(k, i + 1), P(k + 1, i + 1), P(k + 1, i), part, limb); for (int i = 0; i < n; i++) { s.Quad(r[0].c, P(0, i + 1), P(0, i), r[0].c, part, limb); s.Quad(r[^1].c, P(r.Length - 1, i), P(r.Length - 1, i + 1), r[^1].c, part, limb); } }
    static void Leg(CarShapes.Skin s, float x, float z, float top, float part, float limb) { foreach (var (a, b, r) in new[] { (V(x, top, z), V(x, top * .5f, z + (limb < 3 ? .01f : -.03f)), .042f), (V(x, top * .5f, z + (limb < 3 ? .01f : -.03f)), V(x, .02f, z), .024f) }) for (int i = 0; i < 5; i++) { Vector3 P(Vector3 c, float q, int k) => c + V(MathF.Cos(k * MathF.Tau / 5), 0, MathF.Sin(k * MathF.Tau / 5)) * q; s.Quad(P(b, r * .7f, i), P(a, r, i), P(a, r, i + 1), P(b, r * .7f, i + 1), part, limb); } s.Box(V(x, .018f, z + .02f), V(.024f, .018f, .04f), part, limb); }
    static ArrayMesh Dog(Material m)
    {
        var s = new CarShapes.Skin(); Tube(s, new[] { (V(0, .42f, -.34f), .05f, .06f), (V(0, .43f, -.27f), .095f, .105f), (V(0, .42f, -.05f), .095f, .105f), (V(0, .41f, .17f), .11f, .135f), (V(0, .46f, .3f), .075f, .1f), (V(0, .56f, .37f), .06f, .075f) }, 8, 0, 0);
        Tube(s, new[] { (V(0, .62f, .33f), .055f, .06f), (V(0, .635f, .41f), .075f, .075f), (V(0, .61f, .48f), .055f, .055f), (V(0, .59f, .57f), .036f, .036f) }, 7, 0, 8); s.Box(V(0, .6f, .578f), V(.016f, .013f, .012f), 1, 8); foreach (int k in new[] { -1, 1 }) { s.Box(V(.066f * k, .66f, .38f), V(.012f, .05f, .03f), 1, 8); s.Box(V(.035f * k, .652f, .474f), V(.009f, .009f, .009f), 1, 8); }
        Leg(s, .07f, .2f, .38f, 0, 1); Leg(s, -.07f, .2f, .38f, 0, 2); Leg(s, .07f, -.25f, .4f, 0, 3); Leg(s, -.07f, -.25f, .4f, 0, 4); Tube(s, new[] { (V(0, .47f, -.32f), .025f, .025f), (V(0, .56f, -.44f), .022f, .022f), (V(0, .66f, -.5f), .012f, .012f) }, 5, 0, 5); return s.Finish(m, Vector2.Zero);
    }
    /// <summary>A cat that sits, at twice its size.</summary>
    static ArrayMesh Cat(Material m)
    {
        var s = new CarShapes.Skin(); FurnitureView.Dome(s, V(0, 0, -.1f), .2f, .5f, 0, 10, 4); FurnitureView.Dome(s, V(0, .1f, .06f), .14f, .52f, 0, 9, 4); Tube(s, new[] { (V(0, .66f, -.04f), .06f, .06f), (V(0, .68f, .05f), .115f, .105f), (V(0, .67f, .14f), .1f, .09f), (V(0, .64f, .21f), .045f, .04f) }, 8, 0, 0); s.Box(V(0, .655f, .215f), V(.014f, .01f, .012f), 1, 0);
        foreach (int k in new[] { -1, 1 }) { FurnitureView.Dome(s, V(.068f * k, .74f, .05f), .038f, .11f, 0, 4, 1); s.Box(V(.05f * k, .7f, .185f), V(.014f, .014f, .01f), 1, 0); s.Box(V(.055f * k, .17f, .19f), V(.032f, .17f, .035f), 0, 0); s.Box(V(.055f * k, .02f, .22f), V(.036f, .02f, .055f), 0, 0); }
        Tube(s, new[] { (V(.12f, .035f, -.26f), .03f, .03f), (V(.21f, .035f, -.16f), .034f, .034f), (V(.23f, .035f, 0), .034f, .034f), (V(.19f, .035f, .14f), .03f, .03f), (V(.13f, .035f, .22f), .012f, .012f) }, 6, 1, 0); return s.Finish(m, Vector2.Zero);
    }
    /// <summary>Cats sit on covered cars and here and there on a bench; from a monster they are gone in one leap and come back when it has been away for half a minute.</summary>
    void Cats(Camera3D cam, float shadow)
    {
        cats.Begin(cam, Fine, shadow); for (int i = 0; i < perch.Length; i++)
        {
            var q = perch[i]; if ((new Vector3(q.X, q.Y, q.Z) - cam.GlobalPosition).LengthSquared() > 90 * 90) continue; Monster by = null; foreach (var m in w.Monsters) { float dx = q.X - m.X, dz = q.Z - m.Z, r = 4 + 4.5f * m.R; if (m.Alive && dx * dx + dz * dz < r * r) by = m; }
            float t = w.Time - fled[i]; if (by != null) { if (t > 2) fled[i] = w.Time - (t < 30 ? 2 : 0); t = w.Time - fled[i]; } if (t is > 1.1f and < 30) continue; float up = q.What == Thing.Covered ? 1.4f : .47f, yaw = q.Yaw + Own(i, 3) * 4, x = q.X, z = q.Z, y = q.Y + up, dir = Own(i, 6) * MathF.Tau; if (by != null) dir = MathF.Atan2(q.X - by.X, q.Z - by.Z) + Own(i, 6) - .5f;
            if (t < 1.1f) { x += MathF.Sin(dir) * 5.5f * t; z += MathF.Cos(dir) * 5.5f * t; y = MathF.Max(w.Island.HeightAt(x, z), y + 2.4f * t - 6 * t * t); yaw = dir; } var a = cats.One; Surfaces.Put(a, 0, yaw, .5f, x, y, z); if (t < 1.1f) for (int k = 4; k < 7; k++) a[k] *= .6f; a[12] = Own(i, 1); a[13] = a[14] = a[15] = 0; cats.Put(i, 1);
        }
        cats.End();
    }
    /// <summary>Half as long as 0.5: Herd draws it at twice its size as food. Fore and hind legs go in pairs (limbs 1 and 3): it leaps.</summary>
    internal static ArrayMesh Hare()
    {
        var s = new CarShapes.Skin(); Tube(s, new[] { (V(0, .16f, -.4f), .05f, .06f), (V(0, .19f, -.34f), .13f, .15f), (V(0, .22f, -.2f), .165f, .2f), (V(0, .21f, -.03f), .15f, .18f), (V(0, .2f, .12f), .115f, .14f), (V(0, .25f, .22f), .08f, .11f), (V(0, .31f, .27f), .06f, .08f) }, 9, 0, 0);
        Tube(s, new[] { (V(0, .35f, .2f), .05f, .05f), (V(0, .36f, .28f), .078f, .085f), (V(0, .34f, .37f), .06f, .066f), (V(0, .32f, .45f), .026f, .03f) }, 8, 0, 0); s.Box(V(0, .22f, -.42f), V(.04f, .045f, .03f), 1, 0); foreach (int k in new[] { -1, 1 })
        {
            Tube(s, new[] { (V(.035f * k, .41f, .29f), .02f, .02f), (V(.05f * k, .5f, .22f), .034f, .035f), (V(.065f * k, .59f, .13f), .028f, .026f), (V(.07f * k, .63f, .08f), .008f, .008f) }, 5, 0, 0); s.Box(V(.069f * k, .372f, .32f), V(.012f, .017f, .017f), 1, 0);
            s.Box(V(.07f * k, .075f, .2f), V(.024f, .075f, .026f), 0, 1); s.Box(V(.07f * k, .018f, .225f), V(.026f, .018f, .045f), 0, 1); Tube(s, new[] { (V(.13f * k, .13f, -.33f), .03f, .06f), (V(.14f * k, .15f, -.2f), .06f, .12f), (V(.13f * k, .1f, -.08f), .035f, .06f) }, 6, 0, 3); s.Box(V(.14f * k, .022f, -.15f), V(.032f, .022f, .12f), 0, 3);
        }
        return s.Finish(Surfaces.Mat("street/animal"), Vector2.Zero);
    }
    static ArrayMesh Pigeon(Material m)
    {
        var s = new CarShapes.Skin(); Tube(s, new[] { (V(0, .1f, -.13f), .022f, .008f), (V(0, .105f, -.06f), .04f, .036f), (V(0, .115f, .01f), .05f, .05f), (V(0, .135f, .06f), .034f, .038f) }, 7, 0, 0); Tube(s, new[] { (V(0, .14f, .06f), .024f, .026f), (V(0, .185f, .075f), .021f, .022f), (V(0, .19f, .105f), .016f, .016f), (V(0, .183f, .13f), .003f, .003f) }, 6, 1, 8);
        foreach (int k in new[] { -1, 1 }) { Vector3 a = V(.04f * k, .135f, .045f), b = V(.04f * k, .125f, -.06f), c = V(.2f * k, .135f, -.09f), d = V(.17f * k, .14f, .03f); float limb = k > 0 ? 6 : 7; s.Quad(a, d, c, b, 2, limb); s.Quad(b, c, d, a, 2, limb); s.Box(V(.015f * k, .035f, .01f), V(.004f, .035f, .004f), 3); } return s.Finish(m, Vector2.Zero);
    }
    public override void _Ready()
    {
        float h = w.Island.Half; var all = new Aabb(new(-h, -5, -h), new(2 * h, 120, 2 * h)); var mat = Surfaces.Mat("street/animal"); var c = w.Crowd; var o = new System.Collections.Generic.List<int>(); for (int i = 0; i < c.People; i++) if (!c.Stands[i] && i % 29 == 5) o.Add(i); owners = o.ToArray();
        dogs = new Herd(this, "Dogs", all, Math.Max(1, owners.Length), .9f, new Mesh[] { Dog(mat) }, new[] { 7f }, new[] { 60 }, 30) { ShadowFrom = 24 }; birds = new Herd(this, "Pigeons", all, Flocks * Birds, .35f, new Mesh[] { Pigeon(mat) }, new[] { 4f }, new[] { 420 }, 60) { ShadowFrom = 30 };
        if (w.Furniture is { } f0) { var l = new System.Collections.Generic.List<Furniture.Item>(); for (int i = 0; i < f0.All.Count; i++) { var q = f0.All[i]; if (q.What == Thing.Covered && i % 2 == 0 || q.What == Thing.Bench && i % 9 == 0) l.Add(q); } perch = l.ToArray(); fled = new float[perch.Length]; Array.Fill(fled, -99); }
        cats = new Herd(this, "Cats", all, Math.Max(1, perch.Length), .4f, new Mesh[] { Cat(mat) }, new[] { 4f }, new[] { 60 }, 30) { ShadowFrom = 24 };
        at = new Vector3[Flocks]; up = new float[Flocks]; away = new float[Flocks]; var g = new Rng(77); var t = w.Town; for (int i = 0; i < Flocks; i++) { up[i] = -1; int b, tries = 0; do b = g.Int(t.Block.Length); while (t.Block[b] == 0 && tries++ < 999); int col = b % Town.Cols, row = b / Town.Cols; float x = Town.ColX(col), z = Town.RowZ(row); if (i < 26) { x = (g.Chance(.5f) ? 1 : -1) * g.Range(16, 20); z += g.Range(6, Town.BlockD - 6); } else if (t.Block[b] == 2) { x += g.Range(9, 79); z += g.Range(9, 47); } else { x += g.Range(5, 83); z += g.Chance(.5f) ? 1.4f : Town.BlockD - 1.4f; } at[i] = new(x, w.Island.HeightAt(x, z), z); }
    }
    static float Own(int i, float k) { float v = MathF.Sin(i * 12.9898f + k * 78.233f) * 43758.5453f; return v - MathF.Floor(v); }
    public void Draw(float blend, Camera3D cam, float shadow)
    {
        var c = w.Crowd; float back = (1 - blend) * World.Dt; dogs.Begin(cam, Fine, shadow); for (int i = 0; i < owners.Length; i++)
        {
            int p = owners[i]; if (!w.Food.Alive[c.PersonFood[p]] || c.Inside[p] == 2) continue; float yaw = c.Yaw[p], v = MathF.Sqrt(c.Vx[p] * c.Vx[p] + c.Vz[p] * c.Vz[p]), sx = MathF.Sin(yaw), cz = MathF.Cos(yaw), side = .55f, on = .75f + .25f * MathF.Sin(w.Time * .7f + i), size = .75f + .55f * Own(i, 3);
            float x = c.X[p] - c.Vx[p] * back + sx * on + cz * side, z = c.Z[p] - c.Vz[p] * back + cz * on - sx * side; var a = dogs.One; Surfaces.Put(a, 0, yaw + .2f * MathF.Sin(w.Time * .9f + i), size, x, c.Y[p] + .02f, z); a[12] = Own(i, 1); a[13] = c.Phase[p] * 1.35f / size % 1; a[14] = Mathf.Clamp(v / 2, 0, 1); a[15] = 0; dogs.Put(i, size);
        }
        dogs.End(); Cats(cam, shadow); birds.Begin(cam, Fine, shadow); float now = w.Time; for (int f = 0; f < Flocks; f++)
        {
            var q = at[f]; if (up[f] >= 0 && now - up[f] > 26) up[f] = -1; if ((q - cam.GlobalPosition).LengthSquared() > 200 * 200) continue;
            if (up[f] < 0) { foreach (var m in w.Monsters) { float dx = q.X - m.X, dz = q.Z - m.Z, r = 5 + 5 * m.R; if (m.Alive && dx * dx + dz * dz < r * r) { up[f] = now; away[f] = MathF.Atan2(dx, dz); Flew?.Invoke(q); break; } } }
            float t = up[f] < 0 ? -1 : now - up[f]; if (t > 9 && t < 22) continue; if (t >= 22) t = 26 - t;   // gone over the roofs; later they come down again
            for (int b = 0; b < Birds; b++)
            {
                int i = f * Birds + b; float hop = MathF.Floor(now * .35f + Own(i, 5) * 3), e = Own(i, 1) * MathF.Tau, d = 1.7f * MathF.Sqrt(Own(i, 2)), x = q.X + MathF.Sin(e) * d + .35f * (Own(i, hop) - .5f), z = q.Z + MathF.Cos(e) * d + .35f * (Own(i, hop + .5f) - .5f), y = q.Y + .02f, yaw = Own(i, hop + .2f) * MathF.Tau, fly = 0; float s = MathF.Max(0, t - Own(i, 6) * .35f);
                if (t >= 0 && s > 0) { float dir = away[f] + (Own(i, 7) - .5f) * 1.1f, far = 7.5f * s * s / (s + .8f); x += MathF.Sin(dir) * far; z += MathF.Cos(dir) * far; y += (2.2f + 1.6f * Own(i, 8)) * s * s / (s + .5f) * 1.35f; yaw = dir; fly = 1; }
                var a = birds.One; Surfaces.Put(a, 0, yaw, 1, x, y, z); a[12] = Own(i, 9); a[13] = (now * (fly > 0 ? 7 : .45f) + Own(i, 4)) % 1; a[14] = 0; a[15] = fly; birds.Put(i, 1);
            }
        }
        birds.End();
    }
    public override string ToString() => $"dogs {dogs}, pigeons {birds}";
}
