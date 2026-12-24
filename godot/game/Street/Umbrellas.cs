using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>In the rain more than half of those who walk or stand in the street hold an umbrella; who runs has let go of it. And the lorries of the harbour (core/Street/Docks.cs), drawn with the cars.</summary>
public partial class CrowdView
{
    /// <summary>How hard it rains, 0 to 1 (Stage).</summary>
    public float Rain; Herd umbrellas; readonly System.Collections.Generic.List<Guest> lorries = new();
    static ArrayMesh Umbrella(Material mat)
    {
        var s = new CarShapes.Skin(); s.Box(new(0, .13f, 0), new(.011f, .58f, .011f), 0); s.Box(new(0, -.4f, 0), new(.018f, .06f, .018f), 2); for (int i = 0; i < 8; i++)
        {
            Vector3 P(int k, float r, float y) => new(MathF.Cos(k * MathF.Tau / 8) * r, y, MathF.Sin(k * MathF.Tau / 8) * r); s.Quad(P(i, .56f, .5f), P(i, .3f, .66f), P(i + 1, .3f, .66f), P(i + 1, .56f, .5f), 15); s.Quad(P(i, .3f, .66f), P(i, .01f, .72f), P(i + 1, .01f, .72f), P(i + 1, .3f, .66f), 15); s.Quad(P(i + 1, .56f, .495f), P(i + 1, .01f, .7f), P(i, .01f, .7f), P(i, .56f, .495f), 0);
        }
        return s.Finish(mat, Vector2.Zero);
    }
    void OpenUmbrellas(Aabb all) => umbrellas = new Herd(this, "Umbrellas", all, Math.Max(1, c.People), 1.1f, new Mesh[] { Umbrella(Surfaces.Mat("street/thing", ("shop_words", GD.Load<Texture2D>("res://assets/street/words.png")))) }, new[] { 4f }, new[] { 900 }, 250) { ShadowFrom = 18 };
    void Shelter(int i, float x, float y, float z)
    {
        if (Rain < 0.05f || i >= c.FirstGuest || (i * 0.7548776f % 1) > 0.6f || c.Fear[i] > 0.2f || c.Doing[i] is not (Deed.Walk or Deed.Idle or Deed.Talk or Deed.Stare)) return; float s = MathF.Sin(c.Yaw[i]), n = MathF.Cos(c.Yaw[i]), bob = c.Doing[i] == Deed.Walk ? .02f * MathF.Sin(c.Phase[i] * MathF.Tau * 2) : 0; bool child = PeopleSet.Group(Who(i)) == 2; var a = umbrellas.One;
        Surfaces.Put(a, 0, c.Yaw[i], child ? .8f : 1, x - n * .23f + s * .1f, y + (child ? .85f : 1.33f) + bob, z + s * .23f + n * .1f); a[12] = i * 0.6180339f % 1; a[13] = a[14] = a[15] = 0; umbrellas.Put(i, 1);
    }
    void Lorries(float back)
    {
        for (int k = 0; k < c.Lx.Length; k++)
        {
            if (lorries.Count <= k) { var g = new Guest { Kind = k == 0 ? 1 : 5 /* a van, a pickup: there is no lorry among CarShapes */, Own = 0.31f + 0.4f * k }; lorries.Add(g); OtherCars.Add(g); } float s = MathF.Sin(c.Lyaw[k]), n = MathF.Cos(c.Lyaw[k]), x = c.Lx[k] - s * c.Lv[k] * back, z = c.Lz[k] - n * c.Lv[k] * back; lorries[k].Seen = food.Alive[c.LorryFood[k]]; lorries[k].Driven = true; lorries[k].At = new Transform3D(new Basis(Vector3.Up, c.Lyaw[k]), new Vector3(x, w.Island.HeightAt(x, z) + 0.03f, z));
        }
    }
}
