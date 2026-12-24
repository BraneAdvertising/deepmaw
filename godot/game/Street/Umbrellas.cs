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
    /// <summary>Has an umbrella up: the right arm carries it (person.gdshader).</summary>
    bool Holds(int i) => Rain >= 0.05f && i < c.FirstGuest && (i * 0.7548776f % 1) <= 0.6f && c.Fear[i] <= 0.2f && c.Doing[i] is Deed.Walk or Deed.Idle or Deed.Talk or Deed.Stare;
    /// <summary>A thing held at the hand, leaning back over the shoulder; grip: how far below its middle the hand has it.</summary>
    static void Lean(float[] a, Vector3 hand, float yaw, float lean, float size, float grip)
    {
        var b = (new Basis(Vector3.Up, yaw) * new Basis(Vector3.Right, lean)).Scaled(Vector3.One * size); var o = hand + b * new Vector3(0, grip, 0); a[0] = b.X.X; a[1] = b.Y.X; a[2] = b.Z.X; a[3] = o.X; a[4] = b.X.Y; a[5] = b.Y.Y; a[6] = b.Z.Y; a[7] = o.Y; a[8] = b.X.Z; a[9] = b.Y.Z; a[10] = b.Z.Z; a[11] = o.Z;
    }
    /// <summary>How far one who runs looks round just now, in radians: every few seconds over one shoulder, not all of them and not together.</summary>
    float Back(int i)
    {
        float t = w.Time * (0.22f + 0.12f * (i * 0.381966f % 1)) + i * 0.7548776f, k = MathF.Floor(t), f = t - k; if (f > 0.4f || (i * 0.5698403f + k * 0.6180339f) % 1 > 0.7f) return 0; float up = MathF.Sin(f / 0.4f * MathF.PI); return (((i + (int)k) & 1) == 0 ? 1.5f : -1.5f) * MathF.Min(1, 1.6f * up);
    }
    Herd doors;
    /// <summary>One open front door, hinge at 0, the panel behind it; the paint is the car's (car.gdshader).</summary>
    static ArrayMesh DoorLeaf(Material mat) { var s = new CarShapes.Skin(); s.Box(new(0, .34f, -.5f), new(.035f, .3f, .5f), 0); s.Box(new(0, .92f, -.62f), new(.02f, .025f, .32f), 0); s.Box(new(0, .78f, -.95f), new(.02f, .16f, .025f), 0); s.Box(new(0, .78f, -.6f), new(.008f, .14f, .33f), 1); s.Box(new(.045f, .5f, -.85f), new(.015f, .02f, .07f), 3); s.Box(new(-.04f, .34f, -.5f), new(.012f, .24f, .42f), 3); return s.Finish(mat, Vector2.Zero); }
    void OpenDoors(int i, int kind)
    {
        if (kind is 2 or 9) return; float s = MathF.Sin(c.Cyaw[i]), n = MathF.Cos(c.Cyaw[i]), front = kind is 1 or 8 ? 1.38f : .8f, half = kind is 1 or 8 ? .96f : .88f, tall = kind is 1 or 8 ? 1.35f : kind is 4 or 5 ? 1.12f : 1; for (int side = -1; side <= 1; side += 2)
        {
            if (side < 0 && i % 3 != 0) continue; var a = doors.One; float yaw = c.Cyaw[i] + side * -(.95f + .25f * (i * 0.6180339f % 1)); Surfaces.Put(a, 0, yaw, 1, c.Cx[i] + s * front + n * side * half, c.Cy[i] + .36f, c.Cz[i] + n * front - s * side * half); for (int q = 4; q < 7; q++) a[q] *= tall; if (side < 0) { a[0] = -a[0]; a[8] = -a[8]; } a[12] = i * 0.7548776f % 1; a[13] = 0; a[14] = 2; a[15] = CarShapes.Coat[kind]; doors.Put(2 * i + (side > 0 ? 1 : 0), 1);
        }
    }
    void OpenUmbrellas(Aabb all) { doors = new Herd(this, "CarDoors", all, Math.Max(2, 2 * c.Cars), .8f, new Mesh[] { DoorLeaf(Surfaces.Mat("street/car")) }, new[] { 6f }, new[] { 160 }, 60) { ShadowFrom = 20 }; Brollies(all); }
    void Brollies(Aabb all) => umbrellas = new Herd(this, "Umbrellas", all, Math.Max(1, c.People), 1.1f, new Mesh[] { Umbrella(Surfaces.Mat("street/thing", ("shop_words", GD.Load<Texture2D>("res://assets/street/words.png")))) }, new[] { 4f }, new[] { 900 }, 250) { ShadowFrom = 18 };
    void Shelter(int i, float x, float y, float z)
    {
        if (!Holds(i)) return; float s = MathF.Sin(c.Yaw[i]), n = MathF.Cos(c.Yaw[i]), bob = c.Doing[i] == Deed.Walk ? .02f * MathF.Sin(c.Phase[i] * MathF.Tau * 2) : 0; var a = umbrellas.One;
        Lean(a, new Vector3(x - n * .24f  + s * .36f , y + 1.2f  + bob, z + s * .24f  + n * .36f ), c.Yaw[i], -.34f, 1, .4f); a[12] = i * 0.6180339f % 1; a[13] = a[14] = a[15] = 0; umbrellas.Put(i, 1);
    }
    void Lorries(float back)
    {
        for (int k = 0; k < c.Lx.Length; k++)
        {
            if (lorries.Count <= k) { var g = new Guest { Kind = k == 0 ? 1 : 5 /* a van, a pickup: there is no lorry among CarShapes */, Own = 0.31f + 0.4f * k }; lorries.Add(g); OtherCars.Add(g); } float s = MathF.Sin(c.Lyaw[k]), n = MathF.Cos(c.Lyaw[k]), x = c.Lx[k] - s * c.Lv[k] * back, z = c.Lz[k] - n * c.Lv[k] * back; lorries[k].Seen = food.Alive[c.LorryFood[k]]; lorries[k].Driven = true; lorries[k].At = new Transform3D(new Basis(Vector3.Up, c.Lyaw[k]), new Vector3(x, w.Island.HeightAt(x, z) + 0.03f, z));
        }
    }
}
