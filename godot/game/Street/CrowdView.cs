using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Draws people, cars and the small animals of the beach (World/Herd.cs: only what is seen, three meshes by size on the screen, shadows of the near ones).</summary>
public partial class CrowdView : Node3D
{
    readonly World w; readonly Crowd c; readonly Food food; Herd crabs; readonly Herd[] people = new Herd[PeopleSet.Civilians]; float[] now, was, gone; Deed[] last; readonly Herd[] cars = new Herd[CarShapes.Kinds], farPeople = new Herd[3], farCars = new Herd[3]; int[] small; int shown; public float Reach = 400, Fine = 1;
    /// <summary>From this size on the screen down a body of a hundred triangles is enough (points of a picture 1080 high).</summary>
    static readonly float FarBody = Main.ArgF("farbody", 26);
    public CrowdView() { }
    public CrowdView(World world) { w = world; c = w.Crowd; food = w.Food; }
    public override void _Ready()
    {
        float h = w.Island.Half; var all = new Aabb(new(-h, -5, -h), new(2 * h, 80, 2 * h)); Mesh[] Three(Func<int, Mesh> f) => new[] { f(0), f(1), f(2) };
        now = new float[c.People]; was = new float[c.People]; gone = new float[c.People]; last = new Deed[c.People]; Array.Fill(gone, 1); Array.Fill(last, (Deed)255);
        for (int k = 0; k < people.Length; k++) { var g = PeopleSet.It.All[k]; people[k] = new Herd(this, "People" + g.Name, all, c.People + Guest.People, 1.8f, g.Levels[..2], new[] { 300f, 62 }, new[] { 5, 60 }, 1) { ShadowFrom = 1e9f }; }
        // far away, and for the shadow, three shapes stand for all: one in trousers, one in a skirt, a child
        for (int k = 0; k < 3; k++) farPeople[k] = new Herd(this, "PeopleFar" + k, all, c.People + Guest.People, 1.8f, new[] { PeopleSet.It.All[PeopleSet.Stand[k]].Levels[2], PeopleSet.It.Dots[k] }, new[] { FarBody, 4.5f }, new[] { k == 0 ? 300 : 120, k == 0 ? 2400 : 900 }, k == 0 ? 260 : 90) { ShadowFrom = 19 };
        var paint = Surfaces.Mat("street/car"); for (int k = 0; k < cars.Length; k++) cars[k] = new Herd(this, "Cars" + CarShapes.Names[k], all, c.Cars + Guest.Cars, k is 2 or 9 ? 3 : 1.7f, new Mesh[] { CarShapes.Make(k, paint, 0), CarShapes.Make(k, paint, 1) }, new[] { 230f, 55 }, new[] { 8, 40 }, 1) { ShadowFrom = 1e9f };
        for (int k = 0; k < 3; k++) farCars[k] = new Herd(this, "CarsFar" + k, all, c.Cars + Guest.Cars, k == 2 ? 3 : 1.7f, new Mesh[] { CarShapes.Make(k, paint, 2) }, new[] { 3f }, new[] { 600 }, 200) { ShadowFrom = 15 };
        var l = new System.Collections.Generic.List<int>(); for (int i = 0; i < food.Count; i++) if (food.Kind[i] == (byte)FoodKind.Animal) l.Add(i); small = l.ToArray(); var shell = Surfaces.Mat("street/crab"); crabs = new Herd(this, "Crabs", all, Math.Max(1, small.Length), 1, Three(d => StreetShapes.Crab(shell, d)), new[] { 60f, 20, 3 }, new[] { 200, 500, 1400 }, 400);
    }
    public void Draw(float blend, Camera3D cam, float shadow)
    {
        var eye = cam.GlobalPosition; float back = (1 - blend) * World.Dt, far = Reach * Reach; float[] a; foreach (var h in people) h.Begin(cam, Fine, shadow); foreach (var h in farPeople) h.Begin(cam, Fine, shadow); float dt = Mathf.Min(0.1f, (float)GetProcessDeltaTime()); for (int i = 0; i < c.People; i++)
        {
            if (!food.Alive[c.PersonFood[i]]) continue; float x = c.X[i] - c.Vx[i] * back, z = c.Z[i] - c.Vz[i] * back, dx = x - eye.X, dz = z - eye.Z; if (dx * dx + dz * dz > far) continue; var d = c.Doing[i]; var h = people[PeopleSet.Of(i)]; a = h.One;
            // which movement, and where in it; for a quarter of a second the one before goes over into it
            if (d != last[i]) { was[i] = now[i]; gone[i] = (int)last[i] == 255 ? 1 : 0; last[i] = d; } gone[i] = MathF.Min(1, gone[i] + dt * 4.5f); float t = c.For[i] - back, own = i * 0.6180339f % 1;
            float p = d switch { Deed.Walk or Deed.Run or Deed.Panic => c.Phase[i], Deed.Fall => t < Crowd.FallTime ? t / Crowd.FallTime * 0.968f : t > Crowd.FallTime + Crowd.Lies - 0.6f ? 0.968f * MathF.Max(0.02f, 1 - (t - Crowd.FallTime - Crowd.Lies + 0.6f) / 0.6f) : 0.968f, Deed.Fly => t * 1.1f, _ => t * 0.22f + own }; now[i] = (int)d + Math.Clamp(p - MathF.Floor(p), 0, 0.9995f);
            Surfaces.Put(a, 0, c.Yaw[i], 1, x, c.Y[i] + 0.02f + c.Air[i], z); a[12] = now[i]; a[13] = was[i]; float g = gone[i]; a[14] = MathF.Max(0.02f, g * g * (3 - 2 * g)); a[15] = own; bool near = h.Put(i, 1); int who = PeopleSet.Of(i); var f = farPeople[PeopleSet.Group(who)]; Array.Copy(a, f.One, 16); f.One[13] = who; f.One[14] = 1; f.Put(i, 1, near);
        }
        DrawOtherPeople(); foreach (var h in people) h.End(); foreach (var h in farPeople) h.End(); foreach (var h in cars) h.Begin(cam, Fine, shadow); foreach (var h in farCars) h.Begin(cam, Fine, shadow); for (int i = 0; i < c.Cars; i++)
        {
            if (!food.Alive[c.CarFood[i]] && c.Wreck[i] != 3) continue; var h = cars[c.CarKind[i]]; a = h.One; float v = c.Cv[i] * back; if (c.Wreck[i] is 1 or 2) Lie(a, i); else Surfaces.Put(a, 0, c.Cyaw[i], 1, c.Cx[i] - MathF.Sin(c.Cyaw[i]) * v, c.Cy[i] + 0.02f, c.Cz[i] - MathF.Cos(c.Cyaw[i]) * v); a[12] = i * 0.7548776f % 1; a[13] = c.Wreck[i] == 3 ? 4 : c.Dent[i] + Math.Clamp(Num.AngDiff(0, c.DentAt[i]) / Num.Tau + 0.5f, 0, 0.99f) * 0.9f; a[14] = c.Cv[i] < 0.3f ? 1 : 0; int kind = c.CarKind[i]; a[15] = CarShapes.Coat[kind] + (kind >= 7 && c.Alarm > 0 ? 0.5f : 0); bool near = h.Put(i, 1); var (shape, len) = CarShapes.Far[kind]; var f = farCars[shape]; Array.Copy(a, f.One, 16); f.One[2] *= len; f.One[6] *= len; f.One[10] *= len; f.Put(i, 1, near);
        }
        DrawOtherCars(eye, far); foreach (var h in cars) h.End(); foreach (var h in farCars) h.End();
        crabs.Begin(cam, Fine, shadow); a = crabs.One; for (int i = 0; i < small.Length; i++) { int e = small[i]; if (!food.Alive[e]) continue; Surfaces.Put(a, 0, food.Yaw[e], food.Size[e], food.X[e], food.Y[e], food.Z[e]); a[12] = e * 0.6180339f % 1; a[13] = MathF.Max(0, MathF.Sin(w.Time * 0.7f + e)); crabs.Put(i, food.Size[e]); }
        crabs.End();
        if (shown < 9 && ++shown == 8 && Main.Arg("parts") != null) GD.Print("SHOT parts " + this);   // --parts: what is drawn of whom
    }
    /// <summary>A car that was thrown: turned about its length, raised so that it lies on the road and not in it.</summary>
    void Lie(float[] a, int i)
    {
        float roll = c.Roll[i], half = c.CarKind[i] is 2 or 9 ? 1.22f : c.CarKind[i] is 1 or 8 ? 0.98f : 0.9f, tall = c.CarKind[i] is 2 or 9 ? 2.95f : c.CarKind[i] is 1 or 8 ? 2.25f : c.CarKind[i] is 4 or 5 ? 1.76f : 1.46f, up = MathF.Max(0, MathF.Max(half * MathF.Abs(MathF.Sin(roll)), half * MathF.Abs(MathF.Sin(roll)) - tall * MathF.Cos(roll)));
        var b = new Basis(Vector3.Up, c.Cyaw[i]) * new Basis(Vector3.Back, roll) * new Basis(Vector3.Right, c.Pitch[i]); a[0] = b.X.X; a[1] = b.Y.X; a[2] = b.Z.X; a[3] = c.Cx[i]; a[4] = b.X.Y; a[5] = b.Y.Y; a[6] = b.Z.Y; a[7] = c.Cy[i] + c.Lift[i] + up + 0.02f; a[8] = b.X.Z; a[9] = b.Y.Z; a[10] = b.Z.Z; a[11] = c.Cz[i];
    }
    public override string ToString() => $"people {string.Join(", ", (object[])people)}; far {string.Join(", ", (object[])farPeople)}; cars {string.Join(", ", (object[])cars)}; far {string.Join(", ", (object[])farCars)}; crabs {crabs}";
}
