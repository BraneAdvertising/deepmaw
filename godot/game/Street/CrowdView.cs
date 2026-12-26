using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Draws people, cars and the small animals of the beach (World/Herd.cs: only what is seen, three meshes by size on the screen, shadows of the near ones).</summary>
public partial class CrowdView : Node3D
{
    readonly World w; readonly Crowd c; readonly Food food; Herd crabs, hares; readonly Herd[] still = new Herd[2]; readonly Herd[] people = new Herd[PeopleSet.Civilians]; float[] now, was, gone; Deed[] last; readonly Herd[] cars = new Herd[CarShapes.Kinds], farPeople = new Herd[3], farCars = new Herd[3]; int[] small; int shown; public float Reach = 400, Fine = 1;
    /// <summary>From this size on the screen down a body of a hundred triangles is enough (points of a picture 1080 high).</summary>
    static readonly float FarBody = Main.ArgF("farbody", 26);
    /// <summary>Which figure a person is; on the beach nobody wears a suit.</summary>
    /// <summary>Nobody in the street wears what somebody one plays wears.</summary>
    int Who(int i) { int k = Who0(i); for (int n = 0; n < 3; n++) { bool taken = false; foreach (var g in OtherPeople) taken |= g.Kind == k; if (!taken) return k; k = Light[(i + 3 * n + 1) % Light.Length]; } return k; }
    int Who0(int i) => i >= c.FirstDocker && c.FirstDocker > 0 ? i % 4 == 1 ? 1 : 3 : i < c.FirstGuest ? PeopleSet.Of(i) : Light[(i * 7 + i / 5) % Light.Length]; static readonly int[] Light = { 9, 8, 9, 5, 1, 10, 9, 11, 8, 10 };
    public CrowdView() { }
    public CrowdView(World world) { w = world; c = w.Crowd; food = w.Food; }
    public override void _Ready()
    {
        float h = w.Island.Half; var all = new Aabb(new(-h, -5, -h), new(2 * h, 80, 2 * h)); Mesh[] Three(Func<int, Mesh> f) => new[] { f(0), f(1), f(2) };
        now = new float[c.People]; was = new float[c.People]; gone = new float[c.People]; last = new Deed[c.People]; Array.Fill(gone, 1); Array.Fill(last, (Deed)255);
        for (int k = 0; k < people.Length; k++) { var g = PeopleSet.It.All[k]; people[k] = new Herd(this, "People" + g.Name, all, c.People + Guest.People, 1.8f, g.Levels[..2], new[] { 300f, 62 }, new[] { 5, 60 }, 1) { ShadowFrom = 1e9f }; }
        // far away, and for the shadow, three shapes stand for all: one in trousers, one in a skirt, one more
        for (int k = 0; k < 3; k++) farPeople[k] = new Herd(this, "PeopleFar" + k, all, c.People + Guest.People, 1.8f, new[] { PeopleSet.It.All[PeopleSet.Stand[k]].Levels[2], PeopleSet.It.Dots[k] }, new[] { FarBody, 4.5f }, new[] { k == 0 ? 300 : 120, k == 0 ? 2400 : 900 }, k == 0 ? 260 : 90) { ShadowFrom = 19 };
        OpenUmbrellas(all);
        var paint = Surfaces.Mat("street/car"); if (Main.Arg("carcount") != null) for (int k = 0; k < cars.Length; k++) { string o = "CARS " + CarShapes.Names[k]; for (int q = 0; q < 4; q++) o += " " + CarShapes.Make(k, paint, q).GetFaces().Length / 3; GD.Print(o); } for (int k = 0; k < cars.Length; k++) cars[k] = new Herd(this, "Cars" + CarShapes.Names[k], all, c.Cars + Guest.Cars, k is 2 or 9 ? 3 : 1.7f, new Mesh[] { CarShapes.Make(k, paint, 0), CarShapes.Make(k, paint, 1) }, new[] { 230f, 55 }, new[] { 8, 40 }, 1) { ShadowFrom = 1e9f };
        for (int k = 0; k < 3; k++) farCars[k] = new Herd(this, "CarsFar" + k, all, c.Cars + Guest.Cars, k == 2 ? 3 : 1.7f, new Mesh[] { CarShapes.Make(k, paint, 2), CarShapes.Make(k, paint, 3) }, new[] { 18f, 3 }, new[] { 200, 600 }, 200) { ShadowFrom = 15 };
        var l = new System.Collections.Generic.List<int>(); for (int i = 0; i < food.Count; i++) if (food.Kind[i] == (byte)FoodKind.Animal) l.Add(i); small = l.ToArray(); crabs = new Herd(this, "Crabs", all, Math.Max(1, small.Length), 1, Three(BeachCrab.Of), new[] { 60f, 20, 3 }, new[] { 200, 500, 1400 }, 400); still[0] = new Herd(this, "Starfish", all, Math.Max(1, small.Length), 1, BeachCrab.Still("bat_star"), new[] { 60f, 20, 4 }, new[] { 60, 200, 600 }, 0); still[1] = new Herd(this, "Shells", all, Math.Max(1, small.Length), 1, BeachCrab.Still("giant_clam"), new[] { 60f, 20, 4 }, new[] { 60, 200, 600 }, 0); hares = new Herd(this, "Hares", all, Math.Max(1, small.Length), 1, new Mesh[] { AnimalsView.Hare() }, new[] { 5f }, new[] { 400 }, 60) { ShadowFrom = 20 };
    }
    int[] place;
    /// <summary>Which person, car or animal a thing that is being eaten was.</summary>
    bool Of(int e, out int i)
    {
        if (place == null) { place = new int[food.Count]; Array.Fill(place, -1); for (int k = 0; k < c.People; k++) place[c.PersonFood[k]] = k; for (int k = 0; k < c.Cars; k++) place[c.CarFood[k]] = k; for (int k = 0; k < small.Length; k++) place[small[k]] = k; } i = (uint)e < (uint)place.Length ? place[e] : -1; return i >= 0;
    }
    /// <summary>In the jaws or the hands of a monster (core/Body/Mover.Eat.cs): where the pose has it, turned and as large as what is left of it. mid: how high its middle is.</summary>
    internal static void Held(float[] a, in Deepmaw.Core.Body.Morsel e, float size, float mid)
    {
        var b = new Basis(new Quaternion(e.Turn.X, e.Turn.Y, e.Turn.Z, e.Turn.W)).Scaled(Vector3.One * size * MathF.Max(0.02f, MathF.Pow(e.Left, 0.6f)) * MathF.Min(1, 0.8f / e.Share) * MathF.Max(1, e.Big)); var o = new Vector3(e.At.X, e.At.Y, e.At.Z) - b * new Vector3(0, mid / size, 0);
        a[0] = b.X.X; a[1] = b.Y.X; a[2] = b.Z.X; a[3] = o.X; a[4] = b.X.Y; a[5] = b.Y.Y; a[6] = b.Z.Y; a[7] = o.Y; a[8] = b.X.Z; a[9] = b.Y.Z; a[10] = b.Z.Z; a[11] = o.Z;
    }
    static float Coat(int e) => (e & 1) == 0 ? 0.05f : 0.42f;
    /// <summary>A hare: sits, or goes in leaps as long as itself three times.</summary>
    void Leap(float[] a, int e, float turn, float size, float x, float z, float go)
    {
        float beat = (w.Time * (3.4f - 4 * size) + e * 0.618f) % 1; if (go <= 0 && (w.Time * 0.23f + e * 0.618f) % 1 is > 0.93f and var hop) { beat = (hop - 0.93f) / 0.07f * 0.5f; go = 0.3f; }   /* now and then one on the spot */ Surfaces.Put(a, 0, turn, 2 * size, x, w.Island.HeightAt(x, z) + (go > 0 ? 0.7f * size * MathF.Max(0, MathF.Sin(beat * MathF.Tau)) : 0), z); a[12] = Coat(e); a[13] = beat; a[14] = go > 0.4f ? 1.5f : go * 2; a[15] = 0;
    }
    public void Draw(float blend, Camera3D cam, float shadow)
    {
        var eye = cam.GlobalPosition; float back = (1 - blend) * World.Dt, far = Reach * Reach; float[] a; umbrellas.Begin(cam, Fine, shadow); doors.Begin(cam, Fine, shadow); foreach (var h in people) h.Begin(cam, Fine, shadow); foreach (var h in farPeople) h.Begin(cam, Fine, shadow); float dt = Mathf.Min(0.1f, (float)GetProcessDeltaTime()); for (int i = 0; i < c.People; i++)
        {
            if (!food.Alive[c.PersonFood[i]] || c.Inside[i] == 2) continue; float x = c.X[i] - c.Vx[i] * back, z = c.Z[i] - c.Vz[i] * back, dx = x - eye.X, dz = z - eye.Z; if (dx * dx + dz * dz > far) continue; bool out_ = !farPeople[0].May(x, c.Y[i] + c.Air[i], z, 1.5f /* its umbrella is seen from farther off */, 1); if (out_ && !Herd.Check) { last[i] = (Deed)255; /* back in the picture it does not come out of an old pose */ continue; } var d = c.Doing[i]; var h = people[Who(i)]; a = h.One;
            // which movement, and where in it; for a quarter of a second the one before goes over into it
            if (d != last[i]) { was[i] = now[i]; gone[i] = (int)last[i] == 255 ? 1 : 0; last[i] = d; } gone[i] = MathF.Min(1, gone[i] + dt * 4.5f); float t = c.For[i] - back, own = i * 0.6180339f % 1;
            float p = d switch { Deed.Walk or Deed.Run or Deed.Panic => c.Phase[i], Deed.Fall => t < Crowd.FallTime ? t / Crowd.FallTime * 0.968f : t > Crowd.FallTime + Crowd.Lies - 0.6f ? 0.968f * MathF.Max(0.02f, 1 - (t - Crowd.FallTime - Crowd.Lies + 0.6f) / 0.6f) : 0.968f, Deed.Fly => t * 1.1f, _ => t * 0.22f + own }; now[i] = (int)d + Math.Clamp(p - MathF.Floor(p), 0, 0.9995f);
            Surfaces.Put(a, 0, c.Yaw[i], 1, x, c.Y[i] + 0.02f + c.Air[i], z); if (Tugs.Any) Tugs.Pull(c.PersonFood[i], a); a[12] = now[i]; a[13] = was[i]; float g = gone[i]; a[14] = MathF.Max(0.02f, g * g * (3 - 2 * g)); a[15] = own; if (g >= 1 && d is Deed.Run or Deed.Panic) a[13] = 100 + Back(i); if (Holds(i)) a[15] = own + 2; bool near = h.Put(i, 1); int who = Who(i); var f = farPeople[PeopleSet.Group(who)]; Array.Copy(a, f.One, 16); f.One[13] = who; f.One[14] = 1; f.One[15] = own; f.Put(i, 1, near); Shelter(i, x, c.Y[i], z); if (c.Air[i] < 1.2f) { bool lies = d == Deed.Fall; Feet.Put(x, c.Y[i], z, c.Yaw[i], lies ? .95f : .68f, lies ? 1.15f : .74f, 0, .80f * (1 - c.Air[i] / 1.2f)); } if (out_) { Herd.Left++; if (h.Has(i) || f.Has(i) || umbrellas.Has(i)) Herd.Lost++; }
        }
        DrawOtherPeople(); umbrellas.End(); Lorries(back); foreach (var v in KaijuView.Live) if (v.Mover is { Morsels: > 0 } eater) for (int j = 0; j < eater.Morsels; j++) { ref readonly var e = ref eater.Prey(j); if (e.Kind != (byte)FoodKind.Person || !Of(e.Food, out int i) || i >= c.People || c.PersonFood[i] != e.Food) continue; var h = people[Who(i)]; Held(h.One, e, 1, 0.9f); h.One[12] = h.One[13] = (int)Deed.Fly + (w.Time * 1.9f + i * 0.618f) % 1 * 0.9995f; h.One[14] = 1; h.One[15] = i * 0.6180339f % 1; { bool near = h.Put(i, 1); int who = Who(i); var f = farPeople[PeopleSet.Group(who)]; Array.Copy(h.One, f.One, 16); f.One[13] = who; f.Put(i, 1, near); } }
        foreach (var h in people) h.End(); foreach (var h in farPeople) h.End(); foreach (var h in cars) h.Begin(cam, Fine, shadow); foreach (var h in farCars) h.Begin(cam, Fine, shadow); for (int i = 0; i < c.Cars; i++)
        {
            if (!food.Alive[c.CarFood[i]] && c.Wreck[i] != 3 ) continue; bool out_ = !farCars[0].May(c.Cx[i], c.Cy[i] + c.Lift[i], c.Cz[i], 2, 3); if (out_ && !Herd.Check) continue; var h = cars[c.CarKind[i]]; a = h.One; float v = c.Cv[i] * back; if (c.Wreck[i] is 1 or 2) Lie(a, i); else Surfaces.Put(a, 0, c.Cyaw[i], 1, c.Cx[i] - MathF.Sin(c.Cyaw[i]) * v, c.Cy[i] + 0.02f, c.Cz[i] - MathF.Cos(c.Cyaw[i]) * v); if (Tugs.Any) Tugs.Pull(c.CarFood[i], a); a[12] = MathF.Floor(i * 0.7548776f % 1 * 4096) / 4096 + c.Hole(i); a[13] = c.Wreck[i] == 3 ? 4 : c.Dent[i] + Math.Clamp(Num.AngDiff(0, c.DentAt[i]) / Num.Tau + 0.5f, 0, 0.99f) * 0.9f; a[14] = c.Left[i] ? (i & 3) == 0 && c.Cv[i] <= 0 ? 2 + MathF.Max(0, MathF.Sin(w.Time * 8.5f)) * 0.99f : 2 : c.Cv[i] < 0.3f ? 1 : 0; int kind = c.CarKind[i]; if (c.Left[i] && c.Cv[i] <= 0 && c.Wreck[i] == 0) OpenDoors(i, kind); if (c.Lift[i] < 1.5f) CarFoot(kind, a[3], c.Cy[i], a[11], c.Cyaw[i], 1 - c.Lift[i] / 1.5f); a[15] = CarShapes.Coat[kind] + (kind >= 7 && c.Alarm > 0 ? 0.5f : 0); bool near = h.Put(i, 1); var (shape, len) = CarShapes.Far[kind]; var f = farCars[shape]; Array.Copy(a, f.One, 16); f.One[2] *= len; f.One[6] *= len; f.One[10] *= len; f.Put(i, 1, near); if (out_) { Herd.Left++; if (h.Has(i) || f.Has(i) || doors.Has(2 * i) || doors.Has(2 * i + 1)) Herd.Lost++; }
        }
        DrawOtherCars(eye, far); foreach (var v in KaijuView.Live) if (v.Mover is { Morsels: > 0 } eater) for (int j = 0; j < eater.Morsels; j++) { ref readonly var e = ref eater.Prey(j); if ((FoodKind)e.Kind is not (FoodKind.Car or FoodKind.Truck) || !Of(e.Food, out int i) || i >= c.Cars || c.CarFood[i] != e.Food) continue; int kind = c.CarKind[i]; var h = cars[kind]; Held(h.One, e, 1, 0.75f); h.One[12] = i * 0.7548776f % 1; h.One[13] = h.One[14] = 0; h.One[15] = CarShapes.Coat[kind]; { bool near = h.Put(i, 1); var (shape, len) = CarShapes.Far[kind]; var f = farCars[shape]; Array.Copy(h.One, f.One, 16); f.One[2] *= len; f.One[6] *= len; f.One[10] *= len; f.Put(i, 1, near); /* the far shape too: from about R 6 on the eye stands so far off that nothing at all was drawn in the mouth */ } }
        doors.End(); foreach (var h in cars) h.End(); foreach (var h in farCars) h.End();
        w.Crabs?.Alone((float)GetProcessDeltaTime()); crabs.Begin(cam, Fine, shadow); hares.Begin(cam, Fine, shadow); foreach (var h in still) h.Begin(cam, Fine, shadow); for (int i = 0; i < small.Length; i++) { int e = small[i]; if (!food.Alive[e]) continue; float x = food.X[e], z = food.Z[e]; if ((food.Form[e] >= Scurry.Star ? still[food.Form[e] - Scurry.Star] : food.Form[e] == Scurry.Hare ? hares : crabs).Tiny(x, z, 1.5f * food.Size[e]) is var tiny && tiny && !Herd.Check) continue; float  turn = food.Yaw[e], go = 0; if (food.Form[e] >= Scurry.Star) { var h = still[food.Form[e] - Scurry.Star]; Surfaces.Put(h.One, 0, turn, food.Size[e], x, w.Island.HeightAt(x, z), z); h.One[12] = h.One[13] = h.One[14] = h.One[15] = 0; h.Put(i, food.Size[e]); if (tiny) { Herd.Left++; if (h.Has(i)) Herd.Lost++; } continue; } if (w.Crabs is { } run && i < run.Count) (x, z, turn, go) = run.At(i); if (food.Form[e] == Scurry.Hare) { Leap(hares.One, e, turn, food.Size[e], x, z, go); hares.Put(i, food.Size[e]); if (tiny) { Herd.Left++; if (hares.Has(i)) Herd.Lost++; } continue; } a = crabs.One; Surfaces.Put(a, 0, turn, food.Size[e], x, w.Island.HeightAt(x, z), z); a[12] = e * 0.6180339f % 1; a[13] = MathF.Max(go, 0.5f * MathF.Max(0, MathF.Sin(w.Time * 0.7f + e))); crabs.Put(i, food.Size[e]); if (tiny) { Herd.Left++; if (crabs.Has(i)) Herd.Lost++; } }
        foreach (var v in KaijuView.Live) if (v.Mover is { Morsels: > 0 } eater) for (int j = 0; j < eater.Morsels; j++) { ref readonly var e = ref eater.Prey(j); if (e.Kind != (byte)FoodKind.Animal || !Of(e.Food, out int i) || i >= small.Length || small[i] != e.Food) continue; if (food.Form[e.Food] >= Scurry.Star) { var h = still[food.Form[e.Food] - Scurry.Star]; Held(h.One, e, e.Size, 0.2f * e.Size); h.Put(i, e.Size); continue; } bool hare = food.Form[e.Food] == Scurry.Hare; a = hare ? hares.One : crabs.One; if (hare) { Held(a, e, 2 * e.Size, 0.8f * e.Size); a[12] = Coat(e.Food); a[13] = w.Time * 3 % 1; a[14] = 1; a[15] = 0; hares.Put(i, e.Size); continue; } Held(a, e, e.Size, 0.3f * e.Size); a[12] = e.Food * 0.6180339f % 1; a[13] = 1; crabs.Put(i, e.Size); }
        crabs.End(); hares.End(); foreach (var h in still) h.End();
        if (shown < 9 && ++shown == 8 && Main.Arg("parts") != null) GD.Print("SHOT parts " + this);   // --parts: what is drawn of whom
    }
    /// <summary>A car that was thrown: turned about its length, raised so that it lies on the road and not in it.</summary>
    /// <summary>The dark under a car: its outline with a soft edge of a hand's breadth, and a wide faint one.</summary>
    static readonly float[] HalfLong = { 2.15f, 2.55f, 5.6f }, HalfWide = { .9f, .98f, 1.24f };
    static void CarFoot(int kind, float x, float y, float z, float yaw, float k) { var (s, len) = CarShapes.Far[kind]; float l = HalfLong[s] * len, b = HalfWide[s]; Feet.Put(x, y, z, yaw, b + .55f, l + .55f, .95f, .90f * k); }
    void Lie(float[] a, int i)
    {
        float roll = c.Roll[i], half = c.CarKind[i] is 2 or 9 ? 1.22f : c.CarKind[i] is 1 or 8 ? 0.98f : 0.9f, tall = c.CarKind[i] is 2 or 9 ? 2.95f : c.CarKind[i] is 1 or 8 ? 2.25f : c.CarKind[i] is 4 or 5 ? 1.76f : 1.46f, up = MathF.Max(0, MathF.Max(half * MathF.Abs(MathF.Sin(roll)), half * MathF.Abs(MathF.Sin(roll)) - tall * MathF.Cos(roll)));
        var b = new Basis(Vector3.Up, c.Cyaw[i]) * new Basis(Vector3.Back, roll) * new Basis(Vector3.Right, c.Pitch[i]); a[0] = b.X.X; a[1] = b.Y.X; a[2] = b.Z.X; a[3] = c.Cx[i]; a[4] = b.X.Y; a[5] = b.Y.Y; a[6] = b.Z.Y; a[7] = c.Cy[i] + c.Lift[i] + up + 0.02f; a[8] = b.X.Z; a[9] = b.Y.Z; a[10] = b.Z.Z; a[11] = c.Cz[i];
    }
    public override string ToString() => $"people {string.Join(", ", (object[])people)}; far {string.Join(", ", (object[])farPeople)}; cars {string.Join(", ", (object[])cars)}; far {string.Join(", ", (object[])farCars)}; crabs {crabs}";
}
