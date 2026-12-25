using System; using System.Collections.Generic; using Deepmaw.Core.Modes;
namespace Deepmaw.Core.Story;

/// <summary>A person with a part to play (staff, patients, guards, soldiers, officers): the body is a thing in Food, the rest says what it is doing, for the picture. Hold: 0 nothing, 1 pistol or taser, 2 rifle, 3 launcher, 4 torch.</summary>
public class Actor { public int Food = -1; public Deed Deed; public float Phase, For; public bool Lie; public byte Hold; public float Recoil; internal void Do(Deed d) { if (Deed == d) return; Deed = d; For = 0; } }
public enum Role : byte { Staff, Patient, Guard, Medic }
public enum Mind : byte { Post, Rounds, Bed, Sit, React, Cower, Hide, Hidden, Flee, Away, Engage, Crew, Carried }
public sealed class Inmate : Actor { public Role Role; public Mind Mind; public float X, Z, Yaw, Up; public bool Sees; internal float K, Look, Wait, Zap, Say, Speed, Stuck, Lx, Lz, HomeYaw; internal (float X, float Z)[] Rounds; internal readonly List<(float X, float Z)> Way = new(12); internal int At, Was = -1; public bool Gone => Food < 0; }
public enum Trip : byte { Off, Coming, Unload, Carry, Back, Leaving, Left }
public sealed class Ambulance { public Trip State; public float X, Z, Yaw, Speed, K; public bool Lights; public int Food = -1, Cot = -1; public readonly List<(float X, float Z)> Way = new(32); public int Next; public readonly Inmate[] Crew = new Inmate[2]; public Inmate Patient; internal float Sx, Sz, Syaw; internal int At; }
/// <summary>One wall of the wing, in the wing's own metres. Lintel: over a door, nothing walks into it. Outer: +1 or -1 where the street is.</summary>
public sealed class Wall { public float Ax, Az, Bx, Bz, Half, Bottom, Top; public bool Lintel, Down; public int Outer; internal float Lean, Lean2, Wx0, Wz0, Wx1, Wz1; }
/// <summary>Where the wing stands: its middle on the ground, Turn 0 = the front doors look to +z, Bay: +1 when the ambulance bay is on the side of +x for someone who looks out of the front doors, else -1; Front and Side: metres from the middle to the middle of the streets before the doors and before the bay.</summary>
public readonly record struct Lot(float X, float Y, float Z, float Turn, int Bay, float Front, float Side, int Tower = -1);
public enum Ward { Admit, CodeBlack, Floor, Lost, Taser }

/// <summary>
/// Chapter 4's hospital (web: js/story_hospital.js, same rooms and metres): a wing of one high storey with lobby, ward, intensive care, emergency and surgery, whose walls stop bodies and looks. People are calm until one of them sees the monster; then Code Black:
/// they run for the exit farthest from it or hide in a corner, guards call the police and use tasers, the floors above come down the stairs in groups. A monster of 6 m and more leans on a wall and it gives way.
/// It answers for the whole town as walls and cover: what is not the wing is passed on.
/// </summary>
public sealed class Hospital : ISystem, ICover, IObstacles
{
    public const float Wx = 26, Wz = 16, High = 9.4f, Door = 7.7f, TowerX = 22, TowerZ = 27, BreakR = 2.6f; const float FloorUp = 0.1f;
    public static readonly string[] RoomNames = { "lobby", "ward", "icu", "er", "or" }; public const int Out = 5;
    public static readonly (float X0, float Z0, float X1, float Z1)[] Rooms = { (-10, -16, 10, -2), (-26, -16, -10, 16), (-10, -2, 10, 16), (10, -16, 26, 0), (10, 0, 26, 16) };
    static readonly (int A, int B, float X, float Z, bool AlongX, float W)[] Doors = { (0, Out, 0, -16, true, 7), (1, Out, -19.5f, -16, true, 5), (3, Out, 26, -9, false, 7), (0, 1, -10, -9, false, 6), (2, 1, -10, 8, false, 6), (0, 3, 10, -9, false, 6), (2, 4, 10, 8, false, 6), (0, 2, 0, -2, true, 6), (3, 4, 18, 0, true, 6) };
    static readonly (float X, float Z)[][] Corners = { new[] { (-9f, -15f), (9f, -15f), (-9f, -3f), (8.6f, -3f) }, new[] { (-11f, 15f), (-11f, -15f), (-14f, 1f) }, new[] { (-9f, 15f), (9f, 15f), (-9f, 0f) }, new[] { (25f, -15f), (11f, -15f), (25f, -1f) }, new[] { (25f, 15f), (11f, 15f), (25f, 1f) } };
    static readonly (float X, float Z)[] Round = { (-30, -20.5f), (30, -20.5f), (30, 30), (-30, 30) }, Stairs = { (-17, 14.4f), (21, 14.4f) };
    static readonly string[] Group = { "nurse", "patient", "doctor", "patient", "nurse", "patient" };
    /// <summary>The things in the rooms: kind, place, turn. Beds and cots with a patient have one put on them in People().</summary>
    public static readonly (string Kind, float X, float Z, float Yaw)[] Furniture =
    {
        ("reception", 0, -7, MathF.PI), ("cabinet", -2.2f, -4.4f, 0), ("cabinet", 2.2f, -4.4f, 0), ("plantpot", -9.2f, -15.2f, 0), ("plantpot", 9.2f, -15.2f, 0), ("plantpot", -9.2f, -2.8f, 0), ("plantpot", 9.2f, -2.8f, 0),
        ("chair", -8.6f, -13.2f, 0), ("chair", -7.7f, -13.2f, 0), ("chair", -6.8f, -13.2f, 0), ("chair", -5.9f, -13.2f, 0), ("chair", -8.6f, -10.4f, MathF.PI), ("chair", -7.7f, -10.4f, MathF.PI), ("chair", -6.8f, -10.4f, MathF.PI), ("chair", -5.9f, -10.4f, MathF.PI), ("chair", 5.2f, -13.2f, 0), ("chair", 6.1f, -13.2f, 0), ("chair", 7, -13.2f, 0), ("chair", 7.9f, -13.2f, 0),
        ("ward_bed", -24.6f, -12.5f, MathF.PI / 2), ("ward_bed", -24.6f, -7.5f, MathF.PI / 2), ("ward_bed", -24.6f, -2.5f, MathF.PI / 2), ("ward_bed", -24.6f, 2.5f, MathF.PI / 2), ("ward_bed", -24.6f, 7.5f, MathF.PI / 2), ("ward_bed", -24.6f, 12.5f, MathF.PI / 2), ("counter", -14.5f, 0.5f, MathF.PI / 2), ("desk", -12.3f, 0.5f, -MathF.PI / 2), ("cabinet", -11, 14.6f, 0),
        ("ward_bed", -6, 14.6f, MathF.PI), ("ward_bed", 0, 14.6f, MathF.PI), ("ward_bed", 6, 14.6f, MathF.PI), ("desk", 0, 4, MathF.PI), ("cabinet", -9, 1, 0), ("plantpot", 9, 1, 0),
        ("cot", 13, -13, 0), ("cot", 17.5f, -13, 0), ("cot", 22, -13, 0), ("cabinet", 11, -1, 0), ("cabinet", 12, -1, 0), ("cabinet", 25, -1, 0), ("table", 18, 8.5f, 0), ("cabinet", 25, 15, 0), ("cabinet", 25, 13.5f, 0), ("chair", -23, -15, 0), ("chair", -23, 5, 0), ("cabinet", -11, -14.6f, 0), ("plantpot", -11.2f, 3.2f, 0), ("chair", -3, 14.8f, MathF.PI), ("chair", 3, 14.8f, MathF.PI), ("cabinet", 9, 14.6f, 0), ("counter", 6.2f, 4, MathF.PI / 2), ("counter", 17, -2, 0), ("chair", 20, -1.4f, MathF.PI), ("chair", 21, -1.4f, MathF.PI), ("plantpot", 25, -14.9f, 0), ("counter", 11.4f, 5, MathF.PI / 2), ("cabinet", 12, 15, 0),
        ("bench", -8, -24, MathF.PI / 2), ("bench", 8, -24, -MathF.PI / 2),
    };

    /// <summary>The lot was made here, not by the town: then the bay's roof is ours as well.</summary>
    public bool Own = true;
    readonly World w; readonly Town town; readonly ShoreLife life; readonly Monster first; readonly Rng r; readonly float co, si; readonly Crossings net;
    public readonly Lot Lot; public readonly List<Wall> Walls = new(); public readonly List<Inmate> People = new(64); public readonly Ambulance[] Fleet = { new(), new() }; public Police Police;
    /// <summary>Floors of the tower that are still full: the bigger the hero comes in, the more (web: floorsFor).</summary>
    public readonly int Floors; public int NeedStaff => 5 + Floors; public int NeedPatients => 4 + Floors;
    public bool Seen { get; private set; } public bool Alert { get; private set; } public int Broken { get; private set; } public float Harm = 1; public readonly List<Bang> Zaps = new(4); public event Action<Ward, int> Said;
    /// <summary>Two together: whoever is nearer to this place and on its feet is the one meant here.</summary>
    Monster Of(Inmate n) => life.Friend == null ? first : life.Nearer(n.X, n.Z);
    /// <summary>Online, on a guest (core/Net/WardNet.cs): people and cars stand where the host says, walls fall when it says so.</summary>
    public bool Follows; internal void Tell(bool seen, bool alert, int above, int waiting, int stairs, bool wants) { Seen = seen; Alert = alert; up = above; pend = waiting; stair = stairs; Short = wants; }
    internal Inmate Newcomer(int i) { while (People.Count <= i) People.Add(new Inmate()); return People[i]; }
    /// <summary>A wall comes down, and what it carried over a door beside it.</summary>
    public void Fall(Wall q) { if (q.Down) return; q.Down = true; Broken++; Fell.Add(q); foreach (var o in Walls) if (o.Lintel && !o.Down && (Same(o.Ax, o.Az, q) || Same(o.Bx, o.Bz, q))) { o.Down = true; Fell.Add(o); } }
    static bool Same(float x, float z, Wall q) => MathF.Abs(x - q.Ax) + MathF.Abs(z - q.Az) < 0.1f || MathF.Abs(x - q.Bx) + MathF.Abs(z - q.Bz) < 0.1f;
    /// <summary>On a guest a taser is only light: the health is the host's word.</summary>
    internal void Fires(Inmate n, float dt) { if (n.Mind != Mind.Engage || !n.Sees || n.Deed != Deed.Film) { n.Zap = 0.8f; return; } if ((n.Zap -= dt) > 0) return; var m = Of(n); n.Zap = r.Range(1.2f, 1.8f); float dx = m.X - n.X, dz = m.Z - n.Z; Taser(n, m, dx, dz, Far(dx, dz) + 1e-3f); }
    /// <summary>Only the wing's own walls (a guest's guess of a body that breaks houses).</summary>
    internal void Wing(ref float x, ref float z, float radius, float y0) { if (Near(x, z, radius) && y0 < Lot.Y + High) Push(ref x, ref z, radius); }
    /// <summary>Walls that fell in this step, for the picture.</summary>
    public readonly List<Wall> Fell = new(2);
    float t, blackAt, trip = 1.5f, upAt = 12, pendAt, called = -99; int up, pend = -1, stair, trips;

    /* two at least (the web: none): the test player, who grows faster here than there, was through in 50 s */ public static int FloorsFor(float r0) => Math.Clamp((int)MathF.Ceiling((r0 - 1.65f) / 0.03f), 2, 5);
    public Hospital(World world, Town houses, Crossings streets, ShoreLife shore, Monster m, in Lot lot, int floors, uint seed)
    {
        w = world; town = houses; net = streets; life = shore; first = m; Lot = lot; Floors = up = floors; r = new Rng(seed ^ 0x4057u); float th = lot.Turn + MathF.PI; co = MathF.Cos(th); si = MathF.Sin(th); Build();
        foreach (var (k, x, z, yaw) in Furniture) Put(k, x, k == "bench" ? MathF.Max(z, Kerb + 1.4f) : z, yaw, k == "bench" ? 0 : FloorUp); Staff();
    }
    /// <summary>The town's own lot (Populate.Town with hospital: true): the tower stands, the wing's place is empty. Without one, a block is cleared.</summary>
    public static Lot At(Town t, Crossings net, float angle, out bool own)
    {
        own = t.Hospital == null; if (t.Hospital is not { } h) return Clear(t, angle); float f = MathF.Cos(h.Turn), front = 1e9f, side = 1e9f;
        for (int k = -1; k <= 1; k++) { float d = (net.Z(net.Row(h.Z) + k) - h.Z) * f, e = (net.X(net.Column(h.X) + k) - h.X) * h.Bay; if (d > 0) front = MathF.Min(front, d); if (e > 0) side = MathF.Min(side, e); }
        return new(h.X, h.Y, h.Z, h.Turn, -h.Bay * (int)MathF.Round(f), front, side, h.Tower);
    }
    /// <summary>For a town without a lot of its own (Town.Hospital): the block half way from the middle to the beach is cleared, one house becomes the tower.</summary>
    public static Lot Clear(Town t, float angle)
    {
        float d = t.Island.CoastAt(angle) * 0.5f, ax = MathF.Cos(angle) * d, az = MathF.Sin(angle) * d, best = 1e9f; int bc = 0, br = 0;
        for (int j = 1; j + 1 < Town.Rows; j++) for (int i = 1; i + 1 < Town.Cols; i++) { bool full = true; for (int q = -1; q <= 1; q++) for (int p = -1; p <= 1; p++) full &= t.At(i + p, j + q) != 0; if (!full || t.At(i, j) != 1) continue; float x = Town.ColX(i) + Town.BlockW / 2, z = Town.RowZ(j) + Town.BlockD / 2, s = MathF.Abs(x - ax) + MathF.Abs(z - az); if (s < best) { best = s; bc = i; br = j; } }
        float cx = Town.ColX(bc) + Town.BlockW / 2, cz = Town.RowZ(br) + Town.BlockD / 2, turn = cz < 0 ? 0 : MathF.PI, f = MathF.Cos(turn), mz = cz - f, y = 1e9f; for (int k = 0; k < 9; k++) y = MathF.Min(y, 1e9f); y = t.Island.HeightAt(cx, mz);
        Span<int> near = stackalloc int[64]; int n = t.Near(cx, cz, 46, near), tower = -1;
        for (int k = 0; k < n; k++) { var b = t.Buildings[near[k]]; if (MathF.Abs(b.X - cx) > Town.BlockW / 2 || MathF.Abs(b.Z - cz) > Town.BlockD / 2) continue; if (tower < 0) { tower = near[k]; b.X = cx; b.Z = mz - f * 21.5f; b.W = 44; b.D = 11; b.H = 31; b.Y = y; b.Shape = 0; b.Skin = 4; } else { b.W = b.D = b.H = 0.01f; b.Down = 0.001f; } t.Buildings[near[k]] = b; }
        int bay = MathF.Abs(cx) < 100 ? (cx > 0 ? 1 : -1) * (int)f : 1; return new(cx, y, mz, turn, bay, 35, 52, tower);
    }

    // ------------------------------------------------------------------ places
    /// <summary>From the wing's metres (x to the bay, z to the back, the front doors at z = -16) to the world and back.</summary>
    public (float X, float Z) Of(float x, float z) { x *= Lot.Bay; return (Lot.X + x * co + z * si, Lot.Z - x * si + z * co); }
    public (float X, float Z) In(float x, float z) { float dx = x - Lot.X, dz = z - Lot.Z; return (Lot.Bay * (dx * co - dz * si), dx * si + dz * co); }
    public float Yaw(float y) => Lot.Turn + MathF.PI + Lot.Bay * y;
    public bool Inside(float x, float z, float more = 0) { var (a, b) = In(x, z); return MathF.Abs(a) < Wx + more && MathF.Abs(b) < Wz + more; }
    public int Room(float x, float z) { var (a, b) = In(x, z); for (int i = 0; i < Rooms.Length; i++) { var q = Rooms[i]; if (a >= q.X0 && a <= q.X1 && b >= q.Z0 && b <= q.Z1) return i; } return Out; }
    /// <summary>Where the pavement before the doors ends.</summary>
    float Kerb => -Lot.Front + Town.Street / 2;
    float Ground(float x, float z) => Inside(x, z, 0.4f) ? Lot.Y + FloorUp : w.Island.HeightAt(x, z);
    int Put(string kind, float x, float z, float yaw, float y) { var (a, b) = Of(x, z); return life.Put(Shore.IndexOf(kind), a, (y > 0 ? Lot.Y : w.Island.HeightAt(a, b)) + y, b, Yaw(yaw), 1, Habit.Still, 0); }

    void Add(float ax, float az, float bx, float bz, int outer, float bottom, float top) { if (MathF.Abs(bx - ax) + MathF.Abs(bz - az) < 0.05f) return; var q = new Wall { Ax = ax, Az = az, Bx = bx, Bz = bz, Half = outer != 0 ? 0.25f : 0.175f, Bottom = bottom, Top = top, Lintel = bottom > 0, Outer = outer }; (q.Wx0, q.Wz0) = Of(ax, az); (q.Wx1, q.Wz1) = Of(bx, bz); Walls.Add(q); }
    void Build()
    {
        void Row(bool alongX, float at, float from, float to, int outer, params float[] gaps)
        {
            void W(float a, float b, float bottom) { if (alongX) Add(a, at, b, at, outer, bottom, High); else Add(at, a, at, b, outer, bottom, High); }
            float a0 = from; for (int i = 0; i < gaps.Length; i += 2) { W(a0, gaps[i], 0); W(gaps[i], gaps[i + 1], Door); a0 = gaps[i + 1]; } W(a0, to, 0);
        }
        Row(true, -Wz, -Wx, Wx, -1, -22, -17, -3.5f, 3.5f); Row(true, Wz, -Wx, Wx, 1); Row(false, -Wx, -Wz, Wz, -1); Row(false, Wx, -Wz, Wz, 1, -12.5f, -5.5f); Row(false, -10, -Wz, Wz, 0, -12, -6, 5, 11); Row(false, 10, -Wz, Wz, 0, -12, -6, 5, 11); Row(true, -2, -10, 10, 0, -3, 3); Row(true, 0, 10, Wx, 0, 15, 21);
    }

    // ------------------------------------------------------------------ walls: bodies and looks
    bool Near(float x, float z, float r0) => MathF.Abs(x - Lot.X) < Wx + r0 + 1 && MathF.Abs(z - Lot.Z) < Wx + r0 + 1;
    public void Collide(ref float x, ref float z, float radius, float y0, float y1) { town.Collide(ref x, ref z, radius, y0, y1); if (Near(x, z, radius) && y0 < Lot.Y + High) Push(ref x, ref z, radius); }
    void Push(ref float x, ref float z, float radius)
    {
        for (int it = 0; it < 2; it++) foreach (var q in Walls)
            {
                if (q.Down || q.Lintel) continue; float dx = q.Wx1 - q.Wx0, dz = q.Wz1 - q.Wz0, u = Num.Clamp01(((x - q.Wx0) * dx + (z - q.Wz0) * dz) / (dx * dx + dz * dz)), ex = x - q.Wx0 - dx * u, ez = z - q.Wz0 - dz * u, d = MathF.Sqrt(ex * ex + ez * ez), m = radius + q.Half; if (d >= m) continue;
                if (d < 1e-4f) { float l = MathF.Sqrt(dx * dx + dz * dz); ex = -dz / l; ez = dx / l; d = 0; } else { ex /= d; ez /= d; } x += ex * (m - d); z += ez * (m - d);
            }
    }
    void IObstacles.Walls(ref float x, ref float z, float radius, float y0, float y1) => Wing(ref x, ref z, radius, y0); public float FloorOver(float x, float z, float y, float low) => Over(x, z, y, town.FloorOver(x, z, y, low));
    public float FloorAt(float x, float z, float y, float radius) => Over(x, z, y, town.FloorAt(x, z, y, radius)); float Over(float x, float z, float y, float f) { if (Inside(x, z)) { float g = Lot.Y + (y > Lot.Y + High - 0.3f && Broken < 3 ? High + 0.5f : FloorUp); if (float.IsNaN(f) || f < g) f = g; } return f; }
    static bool Cross(float ax, float az, float bx, float bz, Wall q)
    {
        float cx = q.Wx0, cz = q.Wz0, dx = q.Wx1, dz = q.Wz1; if (((dx - cx) * (az - cz) - (dz - cz) * (ax - cx)) * ((dx - cx) * (bz - cz) - (dz - cz) * (bx - cx)) > 0) return false; return ((bx - ax) * (cz - az) - (bz - az) * (cx - ax)) * ((bx - ax) * (dz - az) - (bz - az) * (dx - ax)) <= 0;
    }
    public bool Shut(float ax, float az, float bx, float bz, float low = 0) { foreach (var q in Walls) if (!q.Down && !q.Lintel && low < Lot.Y + q.Top && Cross(ax, az, bx, bz, q)) return true; return false; }
    public bool Blocks(float ax, float ay, float az, float bx, float by, float bz) => town.Blocks(ax, ay, az, bx, by, bz) || Shut(ax, az, bx, bz, MathF.Min(ay, by));
    public bool Solid(float x, float y, float z)
    {
        if (town.Solid(x, y, z)) return true; if (!Near(x, z, 0) || y > Lot.Y + High) return false;
        foreach (var q in Walls) { if (q.Down || y < Lot.Y + q.Bottom) continue; float dx = q.Wx1 - q.Wx0, dz = q.Wz1 - q.Wz0, u = Num.Clamp01(((x - q.Wx0) * dx + (z - q.Wz0) * dz) / (dx * dx + dz * dz)), ex = x - q.Wx0 - dx * u, ez = z - q.Wz0 - dz * u; if (ex * ex + ez * ez < q.Half * q.Half) return true; } return false;
    }
    public bool House(float x, float z, float reach, out float hx, out float hz, out float half) => town.House(x, z, reach, out hx, out hz, out half);
    /// <summary>A monster of 6 m and more leans on a wall for a moment, and it comes down.</summary>
    void Ram(Monster hero, bool second, float dt)
    {
        if (hero.R < BreakR || !Near(hero.X, hero.Z, 4)) return; bool pushes = hero.In.MoveX * hero.In.MoveX + hero.In.MoveZ * hero.In.MoveZ > 0.09f;
        foreach (var q in Walls)
        {
            if (q.Down || q.Lintel) continue; ref float lean = ref second ? ref q.Lean2 : ref q.Lean; float dx = q.Wx1 - q.Wx0, dz = q.Wz1 - q.Wz0, u = Num.Clamp01(((hero.X - q.Wx0) * dx + (hero.Z - q.Wz0) * dz) / (dx * dx + dz * dz)), ex = q.Wx0 + dx * u - hero.X, ez = q.Wz0 + dz * u - hero.Z, d = MathF.Sqrt(ex * ex + ez * ez); if (d > 0.5f * hero.R + q.Half + 0.1f || !pushes || hero.In.MoveX * ex + hero.In.MoveZ * ez <= 0) { lean = MathF.Max(0, lean - dt); continue; }
            if ((lean += dt) < (hero.R < 3.35f ? 0.9f : 0.25f)) continue; Fall(q); w.Emit(EventKind.Land, hero.X, hero.Y, hero.Z, hero.R, hero.Id);
        }
    }

    // ------------------------------------------------------------------ ways through the doors: 9 doors and the 4 corners of the lot
    readonly float[] cost = new float[13]; readonly int[] via = new int[13]; readonly bool[] done = new bool[13];
    static (float X, float Z) Node(int i) => i < 9 ? (Doors[i].X, Doors[i].Z) : Round[i - 9]; static bool Touches(int i, int room) => i < 9 ? Doors[i].A == room || Doors[i].B == room : room == Out;
    /// <summary>Outside: is the way straight on free of wing and tower?</summary>
    static bool Free(float ax, float az, float bx, float bz) { for (int k = 1; k < 24; k++) { float u = k / 24f, x = ax + (bx - ax) * u, z = az + (bz - az) * u; if (MathF.Abs(x) < 26.2f && z > -15.8f && z < 27.5f) return false; } return true; }
    static bool Linked(int a, int b) { for (int k = 0; k <= Out; k++) if (Touches(a, k) && Touches(b, k)) { if (k < Out) return true; var (ax, az) = Node(a); var (bx, bz) = Node(b); return Free(ax, az - (a < 2 ? 1 : 0), bx, bz - (b < 2 ? 1 : 0)); } return false; }
    /// <summary>Points in the world from a place to another one, through doors and round the corners. avoid: a place the way keeps away from.</summary>
    public void Path(float ax, float az, float bx, float bz, List<(float X, float Z)> way, bool keepOff = false)
    {
        way.Clear(); int ra = Room(ax, az), rb = Room(bx, bz); var (lx, lz) = In(ax, az); var (gx, gz) = In(bx, bz); if (ra == rb && (ra != Out || Free(lx, lz, gx, gz))) { way.Add((bx, bz)); return; } var near = life.Friend == null ? first : life.Nearer(ax, az); var (hx, hz) = In(near.X, near.Z);
        for (int i = 0; i < 13; i++) { var (x, z) = Node(i); done[i] = false; via[i] = -1; cost[i] = Touches(i, ra) && (ra != Out || Free(lx, lz, x, z - (i < 2 ? 1 : 0))) ? Far(x - lx, z - lz) + Fear(x, z) : 1e9f; }
        int best = -1; float bs = 1e9f; for (int n = 0; n < 13; n++) { int c = -1; for (int i = 0; i < 13; i++) if (!done[i] && cost[i] < 1e8f && (c < 0 || cost[i] < cost[c])) c = i; if (c < 0) break; done[c] = true; var (x, z) = Node(c); if (Touches(c, rb) && (rb != Out || Free(x, z - (c < 2 ? 1 : 0), gx, gz))) { float s = cost[c] + Far(gx - x, gz - z); if (s < bs) { bs = s; best = c; } } for (int i = 0; i < 13; i++) if (!done[i] && Linked(c, i)) { var (x1, z1) = Node(i); float s = cost[c] + Far(x1 - x, z1 - z) + Fear(x1, z1); if (s < cost[i]) { cost[i] = s; via[i] = c; } } }
        float Fear(float x, float z) => keepOff ? 260 / (2 + Far(x - hx, z - hz)) : 0; if (best < 0) { way.Add((bx, bz)); return; } Span<int> on = stackalloc int[13]; int m = 0; for (int i = best; i >= 0; i = via[i]) on[m++] = i; float px = lx, pz = lz;
        while (m-- > 0) { int i = on[m]; var (x, z) = Node(i); if (i < 9) { float s = Doors[i].AlongX ? MathF.Sign(z - pz) : MathF.Sign(x - px); if (s == 0) s = 1; float ex = Doors[i].AlongX ? 0 : s, ez = Doors[i].AlongX ? s : 0; way.Add(Of(x - 1.6f * ex, z - 1.6f * ez)); way.Add(Of(x + 2.4f * ex, z + 2.4f * ez)); px = x + 2.4f * ex; pz = z + 2.4f * ez; } else { way.Add(Of(x, z)); px = x; pz = z; } }
        way.Add((bx, bz));
    }
    static float Far(float x, float z) => MathF.Sqrt(x * x + z * z);

    // ------------------------------------------------------------------ people
    Inmate Person(Role role, string kind, float x, float z, float yaw, Mind mind, float up_ = 0, params (float, float)[] rounds)
    {
        var (a, b) = Of(x, z); var n = new Inmate { Role = role, Mind = mind, X = a, Z = b, Yaw = Yaw(yaw), Up = up_, Lie = up_ > 0, Rounds = rounds, Speed = role == Role.Patient ? 1.6f : role == Role.Guard ? 4.2f : 3.9f, Zap = 1, K = 0, Phase = r.Next(), Look = r.Range(0, 0.3f), Hold = role == Role.Guard ? (byte)1 : (byte)0 }; n.HomeYaw = n.Yaw; n.Food = life.Put(Shore.IndexOf(kind), a, Ground(a, b) + up_, b, n.Yaw, 1, Habit.Still, 0); n.Do(mind == Mind.Sit ? Deed.Sit : Deed.Idle); People.Add(n); return n;
    }
    void Staff()
    {
        const float P = MathF.PI; foreach (float z in new[] { -12.5f, -7.5f, 2.5f, 12.5f }) Person(Role.Patient, "patient", -24.45f, z, P / 2, Mind.Bed, 0.75f); foreach (float x in new[] { -6f, 0f }) Person(Role.Patient, "patient", x, 14.45f, P, Mind.Bed, 0.75f); Person(Role.Patient, "patient", 18, 8.5f, 0, Mind.Bed, 0.98f); Person(Role.Patient, "patient", 17.5f, -12.85f, 0, Mind.Bed, 0.93f); Person(Role.Patient, "patient", -7.7f, -10.2f, P, Mind.Sit);
        Person(Role.Staff, "nurse", 0, -5.6f, P, Mind.Post); Person(Role.Staff, "nurse", -20, -6, 0, Mind.Rounds, 0, (-21, -12), (-21, -2), (-21, 8), (-15, 3.5f)); Person(Role.Staff, "doctor", -22.4f, 3, -P / 2, Mind.Post); Person(Role.Staff, "nurse", -2, 11.5f, 0, Mind.Rounds, 0, (-6, 12), (6, 12), (0, 6)); Person(Role.Staff, "doctor", 16, -10.5f, P, Mind.Post);
        Person(Role.Staff, "nurse", 21, -7, 0, Mind.Rounds, 0, (13, -9), (22, -9), (20, -4)); Person(Role.Staff, "surgeon", 16.1f, 8.5f, P / 2, Mind.Post); Person(Role.Staff, "surgeon", 19.9f, 8.7f, -P / 2, Mind.Post); Person(Role.Staff, "nurse", 20.6f, 6.4f, -P / 2, Mind.Post);
        Person(Role.Guard, "guard", -7, -4, 0, Mind.Rounds, 0, (-7, -4), (7, -4), (7, -12), (-4, -12)); float g = MathF.Max(-20, Kerb + 1.2f); Person(Role.Guard, "guard", 14, g, 0, Mind.Rounds, 0, (14, g), (-24, g), (-14, g), (24, g)); Person(Role.Guard, "guard", 13, 4, 0, Mind.Rounds, 0, (13, 4), (23, 4), (18, -4), (0, -7), (5, 8));
    }
    /// <summary>How many are still in the wing; upstairs; both have to be none for an empty hospital.</summary>
    public int Within { get { int n = 0; foreach (var q in People) if (!q.Gone && Inside(q.X, q.Z, 0.5f)) n++; return n; } }
    internal (int Up, int Waiting, int Stair) Upstairs => (up, pend, stair);
    public int Above => up * Group.Length + (pend >= 0 ? Group.Length - pend : 0); public bool Empty => Seen && !Short && Within + Above == 0;
    /// <summary>A goal still asks for more people than are left: then some who hid upstairs come down.</summary>
    public bool Short;
    /// <summary>What an eaten one counts for: the goal's name, or null.</summary>
    public string Ate(int food)
    {
        Inmate n = null; foreach (var q in People) if (q.Food == food || q.Was == food) { n = q; break; } if (n == null) return null; var (x, z) = In(n.X, n.Z); n.Food = n.Was = -1; foreach (var o in People) if (!o.Gone && Far(o.X - n.X, o.Z - n.Z) < 14 && !Shut(o.X, o.Z, n.X, n.Z)) Alarm(o); if (n.Role == Role.Guard) { Call(n); Said?.Invoke(Ward.Lost, 0); } if (!Seen) Alarm(null);
        return n.Role == Role.Medic ? "medic" : MathF.Abs(x) < 36 && MathF.Abs(z) < 36 ? n.Role == Role.Patient ? "pats" : "staff" : null;   // in the house or on its grounds
    }
    void Alarm(Inmate n) { if (n != null && n.Mind is Mind.Post or Mind.Rounds or Mind.Bed or Mind.Sit) React(n, 0); if (!Seen) { Seen = true; blackAt = t + 1.6f; } }
    void React(Inmate n, float later) { if (n.Gone) return; n.Mind = Mind.React; n.K = -later; }
    void Call(Inmate n) { if (t - called < 6) return; called = t; var m = n == null ? life.Friend == null ? first : life.Nearer(Lot.X, Lot.Z) : Of(n); Police?.Call(m.X, m.Z); }
    void CodeBlack() { Alert = true; Said?.Invoke(Ward.CodeBlack, 0); foreach (var n in People) if (n.Mind is Mind.Post or Mind.Rounds or Mind.Bed or Mind.Sit) React(n, r.Range(0.4f, 2.8f)); called = -99; Call(null); }
    void Decide(Inmate n)
    {
        var hero = Of(n);
        if (n.Role == Role.Guard) { if (hero.R < 2.4f) { n.Mind = Mind.Engage; n.Zap = 0.8f; n.K = 0; } else Flee(n); return; } if (n.Lie && r.Chance(0.55f)) { n.Mind = Mind.Cower; n.K = 0; return; }
        int room = Room(n.X, n.Z); if (room == Out || !r.Chance(n.Role == Role.Patient ? 0.25f : 0.35f)) { Flee(n); return; } float best = -1; (float X, float Z) to = default; foreach (var (x, z) in Corners[room]) { var p = Of(x, z); float d = Far(p.X - hero.X, p.Z - hero.Z) + r.Range(0, 3); if (d > best) { best = d; to = p; } } Up(n); n.Mind = Mind.Hide; n.Way.Clear(); n.Way.Add(to); n.At = 0;
    }
    static void Up(Inmate n) { n.Lie = false; n.Up = 0; }
    /// <summary>To the exit that is farthest from the monster for the way it costs, then along the streets out of its sight.</summary>
    void Flee(Inmate n)
    {
        var hero = Of(n);
        Up(n); n.K = 0; n.Mind = Mind.Flee; n.At = 0; float bs = -1e9f; (float X, float Z) to = default; int door = -1; var (lx, lz) = In(n.X, n.Z); if (Room(n.X, n.Z) != Out) { for (int i = 0; i < 3; i++) { var p = Of(Doors[i].X, Doors[i].Z); float s = Far(p.X - hero.X, p.Z - hero.Z) - 0.55f * Far(Doors[i].X - lx, Doors[i].Z - lz); if (s > bs) { bs = s; door = i; } } var o = i3(door); to = Of(o.X, o.Z); Path(n.X, n.Z, to.X, to.Z, n.Way, true); (lx, lz) = o; } else { n.Way.Clear(); }
        static (float X, float Z) i3(int i) => i == 0 ? (0, -21) : i == 1 ? (-19.5f, -21) : (31, -9);
        /* the street before that door, its crossing away from the monster, and one more */
        var street = door == 2 || door < 0 && lx > 28 ? (X: Lot.Side, Z: lz) : (X: lx, Z: -Lot.Front); var a = Of(street.X, street.Z); if (door < 0 && !Free(lx, lz, street.X, street.Z)) { var c = Of(30, -20.5f); n.Way.Add(c); } n.Way.Add(a); int i0 = net.Column(a.X), j0 = net.Row(a.Z);
        for (int hop = 0; hop < 3; hop++) { int bi = -1, bj = 0; bs = -1e9f; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { if (hop > 0 ? Math.Abs(i) + Math.Abs(j) != 1 : Math.Abs(i) + Math.Abs(j) > 1) continue; if (!net.Open(i0 + i, j0 + j)) continue; float x = net.X(i0 + i), z = net.Z(j0 + j); if (hop == 0 && MathF.Abs(x - a.X) > 9 && MathF.Abs(z - a.Z) > 9 || hop > 0 && !net.Joined(i0, j0, i0 + i, j0 + j)) continue; float s = Far(x - hero.X, z - hero.Z) + (hop > 0 ? 0.5f * Far(x - Lot.X, z - Lot.Z) : -0.7f * Far(x - a.X, z - a.Z)); if (s > bs) { bs = s; bi = i0 + i; bj = j0 + j; } } if (bi < 0) break; i0 = bi; j0 = bj; n.Way.Add((net.X(bi) + r.Range(-3, 3), net.Z(bj) + r.Range(-3, 3))); }
    }
    bool Sees(Inmate n)
    {
        var hero = Of(n);
        float dx = hero.X - n.X, dz = hero.Z - n.Z, d = Far(dx, dz), reach = (Inside(n.X, n.Z) ? 24 : 18) * (0.8f + 0.25f * hero.R) * (n.Role == Role.Guard ? 1.25f : 1); if (d > reach || !hero.Alive) return false; if (!Alert && n.Mind != Mind.Engage && d > 4 + hero.R && MathF.Abs(Num.AngDiff(n.Yaw, MathF.Atan2(dx, dz))) > 1.2f) return false; return !Blocks(n.X, w.Food.Y[n.Food] + 1.4f, n.Z, hero.X, hero.Y + 1.2f, hero.Z);
    }
    /// <summary>A step along a line, sliding on walls. Metres that were left.</summary>
    float Walk(Inmate n, float x, float z, float v, float dt, bool face = true)
    {
        float dx = x - n.X, dz = z - n.Z, d = Far(dx, dz), want = MathF.Atan2(dx, dz); if (face) n.Yaw += Math.Clamp(Num.AngDiff(n.Yaw, want), -9 * dt, 9 * dt); float s = MathF.Min(d, v * dt * (MathF.Abs(Num.AngDiff(n.Yaw, want)) < 1.2f || !face ? 1 : 0.25f)); if (d > 1e-3f) { float nx = n.X + dx / d * s, nz = n.Z + dz / d * s; Collide(ref nx, ref nz, 0.3f, Lot.Y + 0.4f, Lot.Y + 1.8f); n.X = nx; n.Z = nz; }
        n.Phase += v * dt / (v > 2.2f ? 2.5f : 1.45f); if (Far(n.X - n.Lx, n.Z - n.Lz) > 0.5f) { n.Lx = n.X; n.Lz = n.Z; n.Stuck = 0; } else n.Stuck += dt; Place(n); return d;
    }
    void Place(Inmate n) => w.Food.Move(n.Food, n.X, Ground(n.X, n.Z) + n.Up, n.Z, n.Yaw);
    void Face(Inmate n, float yaw, float most) { n.Yaw += Math.Clamp(Num.AngDiff(n.Yaw, yaw), -most, most); Place(n); }
    void Leave(Inmate n) { w.Food.Remove(n.Food); n.Food = -1; }

    void One(Inmate n, float dt)
    {
        if (n.Gone) return; if (!w.Food.Alive[n.Food]) { n.Was = n.Food; n.Food = -1; return; } n.K += dt; n.For += dt; n.Recoil = MathF.Max(0, n.Recoil - 3 * dt); var hero = Of(n); float dx = hero.X - n.X, dz = hero.Z - n.Z, d = Far(dx, dz), to = MathF.Atan2(dx, dz), R = hero.R;
        if ((n.Look -= dt) <= 0) { n.Look = r.Range(0.25f, 0.35f); n.Sees = !life.Safe && Sees(n); if (n.Sees && n.Mind is Mind.Post or Mind.Rounds or Mind.Bed or Mind.Sit && n.Sees) { Alarm(n); if (n.Role == Role.Guard) Call(n); } if (n.Sees && n.Mind is Mind.Crew or Mind.Carried && n.Sees && d < 22) Alarm(null); }
        switch (n.Mind)
        {
            case Mind.Post: n.Do(n.For > 9 && (n.Deed == Deed.Idle) ? Deed.Talk : n.For > 6 && n.Deed == Deed.Talk ? Deed.Idle : n.Deed); break;
            case Mind.Rounds: { if (n.Wait > 0) { n.Wait -= dt; n.Do(Deed.Idle); break; } var p = n.Rounds[n.At % n.Rounds.Length]; var (x, z) = Of(p.X, p.Z); n.Do(Deed.Walk); if (Walk(n, x, z, n.Role == Role.Guard ? 1.3f : 1.1f, dt) < 0.6f || n.Stuck > 2) { n.At++; n.Stuck = 0; n.Wait = r.Range(1.5f, 4.5f); } break; }
            case Mind.React: if (!n.Lie && n.K > 0) { n.Do(Deed.Stare); Face(n, to, 5 * dt); } if (n.K > 0.7f) Decide(n); break;
            case Mind.Cower: n.Do(n.Lie ? Deed.Idle : Deed.Cower); if (d < 3 + R && n.K > 2 && r.Chance(0.6f * dt)) Flee(n); break;
            case Mind.Hide: n.Do(Deed.Run); if (Walk(n, n.Way[0].X, n.Way[0].Z, n.Speed, dt) < 0.7f || n.Stuck > 1.5f) { n.Mind = Mind.Hidden; n.K = 0; } break;
            case Mind.Hidden: n.Do(Deed.Cower); Face(n, to, 3 * dt); if (n.Sees && d < 5 + 1.5f * R && n.K > 1.5f) Flee(n); break;
            case Mind.Flee:
                if (n.At >= n.Way.Count) { n.Do(Deed.Idle); if (d > 60 && !Inside(n.X, n.Z, 8)) Leave(n); else if (d < 14 || n.K > 40) Flee(n); break; } { float v = n.Role == Role.Patient ? n.K < 3 ? 1.3f : 1.9f : n.Speed * (d < 8 + R ? 1.1f : 1); n.Do(v > 2.2f ? d < 12 + R ? Deed.Panic : Deed.Run : Deed.Walk); if (Walk(n, n.Way[n.At].X, n.Way[n.At].Z, v, dt) < 1) n.At++; if (n.Stuck > 2.5f) { n.Stuck = 0; if (Inside(n.X, n.Z)) Flee(n); else n.At++; } if (d > 70 && !Inside(n.X, n.Z, 10)) Leave(n); } break;
            case Mind.Engage:
                if (R >= 2.4f || !n.Sees && n.K > 6) { Flee(n); break; } if (n.Sees) n.K = 0; if (d > 6.5f + 0.6f * R) { n.Do(Deed.Run); if (n.Way.Count == 0 || n.For > 1.5f) { n.For = 0; Path(n.X, n.Z, hero.X, hero.Z, n.Way); n.At = 0; } if (n.At < n.Way.Count && Walk(n, n.Way[n.At].X, n.Way[n.At].Z, 3.2f, dt) < 0.8f) n.At++; }
                else { n.Do(Deed.Film); n.Way.Clear(); Face(n, to, 6 * dt); if ((n.Zap -= dt) <= 0 && n.Sees && MathF.Abs(Num.AngDiff(n.Yaw, to)) < 0.3f) { n.Zap = r.Range(1.2f, 1.8f); Taser(n, hero, dx, dz, d); } }
                if ((n.Say -= dt) <= 0) { n.Say = r.Range(10, 15); Said?.Invoke(Ward.Taser, 0); Call(n); } break;
        }
    }
    void Taser(Inmate n, Monster hero, float dx, float dz, float d) { n.Recoil = 1; bool hit = r.Chance(0.7f); Zaps.Add(new(n.X + dx / d * 0.6f, w.Food.Y[n.Food] + 1.4f, n.Z + dz / d * 0.6f, hero.X + (hit ? 0 : r.Range(-1.5f, 1.5f)), hero.Y + MathF.Min(1.4f * hero.R, 1.2f + 0.5f * hero.R), hero.Z + (hit ? 0 : r.Range(-1.5f, 1.5f)), hit)); if (hit) life.Wound(0.05f * Harm, dx / d, dz / d, 0, Shore.First + Shore.IndexOf("guard"), 0, hero == life.Friend ? 1 : 0); }

    // ------------------------------------------------------------------ 60 times a second
    public void Step(World _, float dt)
    {
        if (Follows) return; Zaps.Clear(); Fell.Clear(); if (!began) First(); if (life.Safe) { t += dt; for (int i = 0; i < People.Count; i++) if (People[i].Mind is Mind.Post or Mind.Rounds or Mind.Bed or Mind.Sit) One(People[i], dt); foreach (var a in Fleet) if (a.State != Trip.Off) Drive(a, dt); return; } t += dt; if (Seen && !Alert && t >= blackAt) CodeBlack(); Ram(first, false, dt); if (life.Friend is { Alive: true } f) Ram(f, true, dt); Descend(dt); for (int i = 0; i < People.Count; i++) One(People[i], dt);
        if (!Alert && (trip -= dt) <= 0 && trips < 4) { Ambulance a = null; foreach (var q in Fleet) { if (q.State is Trip.Coming or Trip.Unload or Trip.Carry or Trip.Back) { a = null; break; } if (q.State == Trip.Off) a = q; } trip = a != null && Send(a, trips == 0) ? r.Range(45, 60) : 5; } foreach (var a in Fleet) if (a.State != Trip.Off) Drive(a, dt);
    }
    /// <summary>It begins with an ambulance in the bay: the opening shows it.</summary>
    bool began; void First() { began = true; var a = Fleet[0]; var q = Of(30, -14.5f); a.X = q.X; a.Z = q.Z; var s = Of(30, -15.5f); a.Yaw = MathF.Atan2(s.X - q.X, s.Z - q.Z); a.Lights = true; a.State = Trip.Unload; a.Food = life.Put(Shore.IndexOf("ambulance"), a.X, Ground(a.X, a.Z), a.Z, a.Yaw, 1, Habit.Still, 0); trips = 1; trip = 50; }
    /// <summary>The floors above come down the stairs: one every 0.6 s, a group every 24 s, later while the wing is still full.</summary>
    void Descend(float dt)
    {
        if (!Alert) return; if (pend >= 0) { if ((pendAt -= dt) > 0) return; pendAt = 0.6f; string k = Group[pend++]; if (pend == Group.Length) pend = -1; var (x, z) = Stairs[stair]; Decide(Person(k == "patient" ? Role.Patient : Role.Staff, k, x + r.Range(-1, 1), z, MathF.PI, Mind.React)); return; }
        if (up <= 0 && Short && pend < 0 && Within == 0) up = 1; if (up <= 0 || (upAt -= dt) > 0 || Within > 14) return; stair ^= 1; pend = 0; pendAt = 0; upAt = 24; Said?.Invoke(Ward.Floor, up + 1); up--;
    }
    /// <summary>Where the next group comes out.</summary>
    public (float X, float Z) StairsAt => Of(Stairs[pend >= 0 ? stair : stair ^ 1].X, Stairs[0].Z);

    // ------------------------------------------------------------------ ambulances: one at a time brings a patient until Code Black
    bool Send(Ambulance a, bool near)
    {
        var bay = Of(Lot.Side, -9); var way = new List<int>(); for (int k = 0; k < 30; k++)
        {
            float g = r.Range(0, Num.Tau), d = near ? r.Range(80, 150) : r.Range(160, 260), x = bay.X + MathF.Cos(g) * d, z = bay.Z + MathF.Sin(g) * d; if (Police == null || !Police.Route(x, z, bay.X, bay.Z, way) || way.Count < 3) continue; var s = Police.At(way[0]); if (life.Friend == null ? Far(s.X - first.X, s.Z - first.Z) < 70 : life.Nearer(s.X, s.Z) is var m && Far(s.X - m.X, s.Z - m.Z) < 70) continue;
            Lanes(way, a.Way); a.Way.Add(Of(Lot.Side - 5, 0)); a.Way.Add(Of(31.5f, -4)); a.Way.Add(Of(30, -14.5f));   /* its tail to the door */ var e = a.Way[1]; a.X = a.Way[0].X; a.Z = a.Way[0].Z; a.Yaw = MathF.Atan2(e.X - a.X, e.Z - a.Z); a.Speed = 10; a.Next = 1; a.Lights = true; a.State = Trip.Coming; a.K = 0; a.Food = life.Put(Shore.IndexOf("ambulance"), a.X, Ground(a.X, a.Z), a.Z, a.Yaw, 1, Habit.Still, 0); trips++; return true;
        }
        return false;
    }
    /// <summary>The right lane along a way of crossings.</summary>
    void Lanes(List<int> way, List<(float X, float Z)> on)
    {
        on.Clear(); const float lane = 0.21f * Scatter.Street; for (int i = 0; i + 1 < way.Count; i++) { var p = Police.At(way[i]); var q = Police.At(way[i + 1]); float dx = q.X - p.X, dz = q.Z - p.Z, l = Far(dx, dz) + 1e-3f; dx /= l; dz /= l; on.Add((p.X + 9 * dx - dz * lane, p.Z + 9 * dz + dx * lane)); on.Add((q.X - 9 * dx - dz * lane, q.Z - 9 * dz + dx * lane)); }
    }
    static bool Follow(Ambulance a, float top, float dt)
    {
        if (a.Next >= a.Way.Count) { a.Speed = MathF.Max(0, a.Speed - 9 * dt); return true; } var (x, z) = a.Way[a.Next]; float dx = x - a.X, dz = z - a.Z, d = Far(dx, dz), turn = Num.AngDiff(a.Yaw, MathF.Atan2(dx, dz)); float left = d; for (int i = a.Next; i + 1 < a.Way.Count && left < 40; i++) left += Far(a.Way[i + 1].X - a.Way[i].X, a.Way[i + 1].Z - a.Way[i].Z);
        top = MathF.Min(top * MathF.Max(0.3f, 1 - MathF.Abs(turn)), 1.5f + 0.75f * left); a.Speed += Math.Clamp(top - a.Speed, -14 * dt, 5 * dt); a.Yaw += Math.Clamp(turn * 4, -2, 2) * dt * MathF.Min(1, a.Speed / 3); a.X += MathF.Sin(a.Yaw) * a.Speed * dt; a.Z += MathF.Cos(a.Yaw) * a.Speed * dt; if (d < (a.Next + 1 < a.Way.Count ? 3.2f : 0.8f)) a.Next++; return false;
    }
    (float X, float Z) By(Ambulance a, float x, float z) { float c = MathF.Cos(a.Yaw), s = MathF.Sin(a.Yaw); return (a.X + c * x + s * z, a.Z - s * x + c * z); }
    void Drive(Ambulance a, float dt)
    {
        if (a.Food >= 0 && !w.Food.Alive[a.Food]) { a.State = Trip.Off; a.Food = -1; return; } a.K += dt; bool crew = false; foreach (var n in a.Crew) crew |= n != null && !n.Gone && n.Mind == Mind.Crew;
        if (Alert && a.State is Trip.Unload or Trip.Carry or Trip.Back && Alert) { foreach (var n in a.Crew) if (n != null && !n.Gone) { n.Mind = Mind.React; n.K = -r.Range(0, 0.6f); } if (a.Patient is { Gone: false, Mind: Mind.Carried } p) p.Mind = Mind.Cower; a.State = Trip.Left; a.Lights = true; } if (Alert && a.State == Trip.Coming && a.Next + 2 < a.Way.Count) Away(a);
        switch (a.State)
        {
            case Trip.Coming: if (Follow(a, 15, dt) && a.Speed < 0.2f) { a.State = Trip.Unload; a.K = 0; Said?.Invoke(Ward.Admit, 0); } Move(a); break;
            case Trip.Unload:
                if (a.Crew[0] == null) { if (a.K >= 0.3f) for (int i = 0; i < 2; i++) { var q = By(a, i == 0 ? -1.9f : 1.9f, 1.2f); var (x, z) = In(q.X, q.Z); a.Crew[i] = Person(Role.Medic, "medic", x, z, 0, Mind.Crew); } break; }
                for (int i = 0; i < 2; i++) if (!a.Crew[i].Gone) { var q = By(a, i == 0 ? -0.8f : 0.8f, -3.9f); a.Crew[i].Do(Walk(a.Crew[i], q.X, q.Z, 1.7f, dt) < 0.3f ? Deed.Idle : Deed.Walk); }
                if (a.K > 4.4f) { var q = By(a, 0, -4.3f); a.Sx = q.X; a.Sz = q.Z; a.Syaw = a.Yaw + MathF.PI; a.Cot = life.Put(Shore.IndexOf("cot"), q.X, Ground(q.X, q.Z), q.Z, a.Syaw, 1, Habit.Still, 0); var (x, z) = In(q.X, q.Z); a.Patient = Person(Role.Patient, "patient", x, z, 0, Mind.Carried, 0.93f); Path(q.X, q.Z, Of(new[] { 19f, 14, 22.5f }[trips % 3], -5).X, Of(new[] { 19f, 14, 22.5f }[trips % 3], -5).Z, a.Way); a.At = 0; a.State = Trip.Carry; a.K = 0; } break;
            case Trip.Carry:
            {
                if (!crew || !w.Food.Alive[a.Cot]) { if (a.Patient is { Gone: false }) a.Patient.Mind = Mind.Cower; a.State = Trip.Left; break; } var (x, z) = a.Way[Math.Min(a.At, a.Way.Count - 1)]; float dx = x - a.Sx, dz = z - a.Sz, d = Far(dx, dz); if (d < 0.3f) { if (++a.At >= a.Way.Count) { a.State = Trip.Back; a.K = 0; if (!a.Patient.Gone) a.Patient.Mind = Mind.Bed; foreach (var n in a.Crew) if (!n.Gone) { var home = By(a, n == a.Crew[0] ? -1.9f : 1.9f, 1.2f); Path(n.X, n.Z, home.X, home.Z, n.Way); n.At = 0; } break; } } else { a.Syaw += Math.Clamp(Num.AngDiff(a.Syaw, MathF.Atan2(dx, dz)), -2.4f * dt, 2.4f * dt); a.Sx += dx / d * 1.35f * dt; a.Sz += dz / d * 1.35f * dt; }
                float s = MathF.Sin(a.Syaw), c = MathF.Cos(a.Syaw); w.Food.Move(a.Cot, a.Sx, Ground(a.Sx, a.Sz), a.Sz, a.Syaw); if (!a.Patient.Gone) { a.Patient.X = a.Sx; a.Patient.Z = a.Sz; a.Patient.Yaw = a.Syaw; Place(a.Patient); } for (int i = 0; i < 2; i++) { var n = a.Crew[i]; if (n.Gone) continue; float k = i == 0 ? 1.45f : -1.45f; n.X = a.Sx + s * k; n.Z = a.Sz + c * k; n.Yaw = a.Syaw; n.Phase += 1.35f * dt / 1.45f; n.Do(Deed.Walk); Place(n); } break;
            }
            case Trip.Back: { bool all = true; foreach (var n in a.Crew) if (!n.Gone) { if (n.At < n.Way.Count) { all = false; n.Do(Deed.Walk); if (Walk(n, n.Way[n.At].X, n.Way[n.At].Z, 2.1f, dt) < 0.6f) n.At++; } else Leave(n); } if (all || a.K > 40) { foreach (var n in a.Crew) if (!n.Gone) Leave(n); Away(a); } break; }
            case Trip.Leaving: Follow(a, 12, dt); Move(a); if (a.Next >= a.Way.Count || (life.Friend == null ? first : life.Nearer(a.X, a.Z)) is var m && Far(a.X - m.X, a.Z - m.Z) > 280) { w.Food.Remove(a.Food); a.Food = -1; a.State = Trip.Off; a.Crew[0] = a.Crew[1] = null; } break;
        }
    }
    void Move(Ambulance a) => w.Food.Move(a.Food, a.X, Ground(a.X, a.Z), a.Z, a.Yaw);
    void Away(Ambulance a) { var way = new List<int>(); a.Lights = false; a.State = Trip.Leaving; a.Next = 0; var s = Of(Lot.Side, -9); for (int k = 0; k < 20; k++) { float g = r.Range(0, Num.Tau); if (Police != null && Police.Route(s.X, s.Z, s.X + MathF.Cos(g) * 230, s.Z + MathF.Sin(g) * 230, way) && way.Count > 3) { Lanes(way, a.Way); return; } } a.Way.Clear(); }
}
