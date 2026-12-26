using System.Collections.Generic;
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
    /// <summary>Bodies that flow together out of round bones (Making.Blob), one skin for each limb that moves. Tint of a bone: 0 coat, 1 dark, 2 pale.</summary>
    sealed class Flow
    {
        readonly Mesher m = new(); readonly List<Making.Blob.Bone> b = new(); static Making.V M(Vector3 v) => new(v.X, v.Y, v.Z);
        public Flow Bone(Vector3 a, Vector3 c, float ra, float rb, uint tint = 0, float melt = .6f, float wide = 1) { b.Add(new(M(a), M(c), ra, rb, tint, new(wide, 1, 1), melt)); return this; }
        public Flow Limb(float number, int fine)
        {
            var t = new Making.Mesh(); t.Begin(Making.Pose.Origin, 9, 0, 0, 0); new Making.Blob(b, fine) { Paint = (_, _, _, k) => k == 0 ? 9 : k }.Draw(t, 0); int o = -1; for (int i = 0; i < t.At.Count; i++) { var (a, n) = (t.At[i], t.Normal[i]); int v = m.Vert(new(a.X, a.Y, a.Z), new(n.X, n.Y, n.Z), t.Colour[i] == 9 ? 0 : t.Colour[i], number, 0, 0); if (o < 0) o = v; }
            for (int i = 0; i < t.Index.Count; i += 3) m.Tri(o + t.Index[i], o + t.Index[i + 1], o + t.Index[i + 2]); b.Clear(); return this;
        }
        public ArrayMesh Done(Material mat) => m.Done(mat);
    }
    static ArrayMesh Dog(Material m)
    {
        var f = new Flow(); f.Bone(V(0, .43f, .15f), V(0, .43f, 0), .118f, .1f, wide: .82f).Bone(V(0, .43f, 0), V(0, .455f, -.26f), .1f, .085f, wide: .85f).Bone(V(0, .42f, .2f), V(0, .57f, .34f), .095f, .062f).Bone(V(0, .38f, .2f), V(0, .37f, .1f), .06f, .06f, 2, .6f); foreach (int k in new[] { -1, 1 }) f.Bone(V(.05f * k, .45f, .16f), V(.066f * k, .34f, .19f), .065f, .042f).Bone(V(.045f * k, .45f, -.25f), V(.07f * k, .34f, -.23f), .078f, .048f); f.Limb(0, 24);
        f.Bone(V(0, .635f, .38f), V(0, .63f, .42f), .07f, .062f).Bone(V(0, .61f, .45f), V(0, .592f, .56f), .042f, .029f).Bone(V(0, .57f, .45f), V(0, .565f, .53f), .026f, .018f, 0, .4f).Bone(V(0, .602f, .582f), V(0, .6f, .588f), .015f, .013f, 1, .1f, 1.3f); foreach (int k in new[] { -1, 1 }) f.Bone(V(.05f * k, .682f, .375f), V(.079f * k, .645f, .39f), .02f, .022f, 1, .4f, .6f).Bone(V(.079f * k, .645f, .39f), V(.078f * k, .6f, .4f), .024f, .013f, 1, .4f, .55f).Bone(V(.032f * k, .647f, .474f), V(.033f * k, .647f, .476f), .0095f, .0095f, 3, .05f).Bone(V(.026f * k, .664f, .458f), V(.04f * k, .66f, .452f), .012f, .01f, 0, .4f); f.Limb(8, 24);
        foreach (int k in new[] { 1, -1 }) f.Bone(V(.066f * k, .36f, .19f), V(.068f * k, .2f, .2f), .044f, .026f).Bone(V(.068f * k, .2f, .2f), V(.068f * k, .05f, .19f), .024f, .018f).Bone(V(.068f * k, .022f, .2f), V(.068f * k, .018f, .235f), .024f, .02f, 0, .5f, 1.15f).Limb(k > 0 ? 1 : 2, 13);
        foreach (int k in new[] { 1, -1 }) f.Bone(V(.068f * k, .38f, -.24f), V(.07f * k, .24f, -.21f), .06f, .036f).Bone(V(.07f * k, .24f, -.21f), V(.07f * k, .14f, -.3f), .032f, .02f).Bone(V(.07f * k, .14f, -.3f), V(.07f * k, .04f, -.275f), .019f, .017f).Bone(V(.07f * k, .022f, -.265f), V(.07f * k, .018f, -.225f), .023f, .02f, 0, .5f, 1.15f).Limb(k > 0 ? 3 : 4, 14);
        return f.Bone(V(0, .475f, -.3f), V(0, .53f, -.42f), .026f, .022f).Bone(V(0, .53f, -.42f), V(0, .65f, -.5f), .022f, .01f).Limb(5, 11).Done(m);
    }
    /// <summary>A cat that sits, at twice its size.</summary>
    static ArrayMesh Cat(Material m)
    {
        var f = new Flow(); f.Bone(V(0, .15f, -.13f), V(0, .36f, -.02f), .165f, .12f).Bone(V(0, .36f, -.02f), V(0, .57f, .03f), .115f, .07f).Bone(V(0, .3f, .07f), V(0, .44f, .08f), .075f, .06f, 2, .6f).Bone(V(0, .67f, .05f), V(0, .665f, .09f), .1f, .088f, 0, .3f, 1.08f).Bone(V(0, .635f, .15f), V(0, .632f, .175f), .046f, .036f, 2, .6f, 1.15f).Bone(V(0, .652f, .208f), V(0, .65f, .212f), .013f, .01f, 1, .1f);
        foreach (int k in new[] { -1, 1 }) f.Bone(V(.058f * k, .735f, .05f), V(.074f * k, .82f, .045f), .042f, .006f, 0, .3f, .9f).Bone(V(.043f * k, .685f, .158f), V(.044f * k, .685f, .162f), .018f, .018f, 3, .05f).Bone(V(.055f * k, .3f, .08f), V(.05f * k, .06f, .16f), .05f, .036f).Bone(V(.05f * k, .035f, .17f), V(.05f * k, .03f, .22f), .04f, .032f, 2, .4f).Bone(V(.12f * k, .13f, -.09f), V(.13f * k, .07f, .03f), .1f, .06f).Bone(V(.13f * k, .035f, .03f), V(.13f * k, .03f, .1f), .04f, .032f, 0, .4f);
        return f.Bone(V(.06f, .05f, -.27f), V(.2f, .04f, -.2f), .038f, .036f).Bone(V(.2f, .04f, -.2f), V(.25f, .035f, -.02f), .036f, .034f).Bone(V(.25f, .035f, -.02f), V(.2f, .035f, .14f), .034f, .032f, 1).Bone(V(.2f, .035f, .14f), V(.1f, .035f, .25f), .032f, .02f, 1).Limb(0, 38).Done(m);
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
            float x = c.X[p] - c.Vx[p] * back + sx * on + cz * side, z = c.Z[p] - c.Vz[p] * back + cz * on - sx * side; var a = dogs.One; Surfaces.Put(a, 0, yaw + .2f * MathF.Sin(w.Time * .9f + i), size, x, c.Y[p] + .02f, z); a[12] = Own(i, 1); a[13] = c.Phase[p] * 1.35f / size % 1; a[14] = Mathf.Clamp(v / 2, 0, 1); a[15] = 0; dogs.Put(i, size); Feet.Put(x, c.Y[p], z, yaw, .34f * size, .56f * size, 0, .8f);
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
