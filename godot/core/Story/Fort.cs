using System; using System.Collections.Generic; using Deepmaw.Core.Modes;
namespace Deepmaw.Core.Story;

public enum Works : byte { Hangar, Barracks, Radar, Fuel, Tower, Watch, Hangar9 }
/// <summary>A building of the base. Wx, Wz: half its width and depth; R: how near one has to be to hit it; DownAt: when it fell, -1: it stands.</summary>
public sealed class Structure { public Works Kind; public float X, Y, Z, Yaw, Wx, Wz, R, High, Health, DownAt = -1, Tilt, Hit; public bool Down => DownAt >= 0; internal float Fuse = -1, Fused; public string Name => Kind switch { Works.Hangar => "hangar", Works.Barracks => "barracks", Works.Radar => "radar", Works.Fuel => "fuel", Works.Tower => "tower", Works.Watch => "watch", _ => "hangar9" }; }

/// <summary>
/// Chapter 6: FORT CALDER (web: js/fort.js), two by three blocks of the town turned into a base with a runway, hangars, barracks, a radar and a fuel depot. When all of it lies flat and the hero has grown, Hangar 9 opens and an unfinished machine walks out, bigger than the hero; then only the sea is left.
/// It answers for the whole town as walls and cover; what is not the base is passed on.
/// </summary>
public sealed class Fort : Garrison, ICover, IObstacles
{
    readonly Town town; readonly float fx, fz, ux, uz, su, sv; public readonly float Bx, Bz, Yaw, HalfU, HalfV; public readonly List<Structure> Works_ = new(); public Structure Nine { get; } public int Fallen { get; private set; }
    /// <summary>The machine: it stands dead in its hangar until the doors open.</summary>
    public readonly Monster Proto; public float Doors { get; private set; } public bool Revealed { get; private set; } public bool Chase { get; private set; } bool opening, walks; float hitIn = 1.5f, tidy, spoke = -99, armourAt = -99; public int Blows { get; private set; }
    /// <summary>Fence posts that were walked over: where they stand and when they fell.</summary>
    public readonly List<(float X, float Z, float Yaw)> Fence = new(); public readonly float[] FenceDown;
    public Fort(World w, Monster hero, ShoreLife life, Crossings net, uint seed) : base(w, hero, life, null, net, seed)
    {
        Cover = this; town = w.Town; ShotHp = 0.0017f; FleeR = 14; MostMen = 24; MostSquads = 3; SquadGap = 14; NextSquad = 25; Alert = 0.4f; float l = MathF.Sqrt(hero.X * hero.X + hero.Z * hero.Z) + 1e-3f, tx = hero.X * (1 - 215 / l), tz = hero.Z * (1 - 215 / l), best = -1e9f; int bc = 1, br = 1;
        for (int r = 0; r + 2 < Town.Rows; r++) for (int c = 0; c + 1 < Town.Cols; c++) { if (c == Town.HalfCols - 1) continue; int n = 0; for (int j = 0; j < 3; j++) for (int i = 0; i < 2; i++) if (town.At(c + i, r + j) != 0) n++; var (x, z) = Middle(c, r); float d = MathF.Sqrt((x - hero.X) * (x - hero.X) + (z - hero.Z) * (z - hero.Z)), s = 60 * n - MathF.Abs(x - tx) - MathF.Abs(z - tz) - (d < 175 ? 500 : 0); if (s > best) { best = s; bc = c; br = r; } }
        (Bx, Bz) = Middle(bc, br); float ox = hero.X - Bx, oz = hero.Z - Bz; bool along = MathF.Abs(ox) > MathF.Abs(oz); fx = along ? MathF.Sign(ox) : 0; fz = along ? 0 : oz < 0 ? -1 : 1; ux = fz; uz = -fx; Yaw = MathF.Atan2(fx, fz); HalfU = along ? 100 : 96; HalfV = along ? 96 : 100; su = HalfU / 116; sv = HalfV / 116; Clean();
        void Put(Works k, float u, float v, float turn = 0) { var (x, z) = At(u * su, v * sv); var (wx, wz, r, h, hp) = k switch { Works.Hangar => (18f, 15f, 17f, 15f, 2.2f), Works.Barracks => (14.3f, 5.3f, 12, 9, 1.3f), Works.Radar => (2.8f, 2.8f, 4, 26, 1.2f), Works.Fuel => (6, 6, 6.4f, 10.4f, 0.7f), Works.Tower => (2.4f, 2.4f, 4.5f, 20.4f, 1), Works.Watch => (1.7f, 1.7f, 2.4f, 11.6f, 0.4f), _ => (40, 35, 38, 74, 1e9f) }; Works_.Add(new Structure { Kind = k, X = x, Z = z, Y = Ground(x, z), Yaw = Yaw + turn, Wx = wx, Wz = wz, R = r, High = h, Health = hp, Tilt = R.Range(-0.15f, 0.15f) }); }
        Put(Works.Hangar9, 25, -76); Nine = Works_[0]; Put(Works.Hangar, -76, -10); Put(Works.Hangar, -30, -10); foreach (float u in new[] { -82f, -46, -10 }) Put(Works.Barracks, u, 28); Put(Works.Radar, 82, -6); foreach (var (u, v) in new[] { (-98f, -98f), (-80, -98), (-98, -80), (-80, -80) }) Put(Works.Fuel, u, v); Put(Works.Tower, 54, 34); foreach (var (u, v) in new[] { (-108f, -108f), (108, -108), (108, 108), (-108, 108) }) Put(Works.Watch, u, v, MathF.PI / 4);
        int jeep = Shore.IndexOf("jeep"); for (int k = 0; k < 5; k++) { var (x, z) = At(26 + 7 * k, 8); life.Put(jeep, x, Ground(x, z), z, Yaw, 1, Habit.Still, 0); }
        void Edge(float u0, float v0, float u1, float v1, bool gate) { float len = MathF.Abs(u1 - u0) + MathF.Abs(v1 - v0); int n = (int)(len / 8); for (int k = 0; k < n; k++) { float a = k / (float)n, u = u0 + (u1 - u0) * a, v = v0 + (v1 - v0) * a; if (gate && MathF.Abs(u + 4 * MathF.Sign(u1 - u0)) < 11) continue; var (x, z) = At(u, v); var (x1, z1) = At(u1, v1); Fence.Add((x, z, MathF.Atan2(x1 - x, z1 - z) - MathF.PI / 2)); } } float eu = HalfU - 1, ev = HalfV - 1; Edge(-eu, ev, eu, ev, true); Edge(eu, ev, eu, -ev, false); Edge(eu, -ev, -eu, -ev, false); Edge(-eu, -ev, -eu, ev, false); FenceDown = new float[Fence.Count]; Array.Fill(FenceDown, -1);
        foreach (float u in new[] { -11f, 11 }) { var (x, z) = At(u, HalfV - 4); Add(x, z, Yaw, Watch.Guard, false, true); } foreach (float u in new[] { -54f, -24, 6 }) { var (x, z) = At(u, 34); Add(x, z, Yaw, Watch.Guard, u == -24); } for (int k = 0; k < 3; k++) { var (x, z) = At(-20 + 2 * k, 46); Add(x, z, Yaw, Watch.Search); }
        var (px, pz) = At(Hangar(0).U, Hangar(0).V - 36); Proto = w.Add(new Monster(Species.Ferrox, px, pz, 27, Yaw) { Alive = false });
    }
    static (float X, float Z) Middle(int c, int r) => (Town.ColX(c) + Town.BlockW + Town.Street / 2, Town.RowZ(r + 1) + Town.BlockD / 2);
    /// <summary>From the base's metres (u across, v toward the gate) to the world and back.</summary>
    public (float X, float Z) At(float u, float v) => (Bx + ux * u + fx * v, Bz + uz * u + fz * v); public (float U, float V) In(float x, float z) { float dx = x - Bx, dz = z - Bz; return (dx * ux + dz * uz, dx * fx + dz * fz); }
    /// <summary>A place before the doors of Hangar 9, so many metres out.</summary>
    public (float U, float V) Hangar(float outward) { var (u, v) = In(Nine.X, Nine.Z); return (u, v + 35 + outward); }
    public bool Inside(float x, float z, float more = 0) { var (u, v) = In(x, z); return MathF.Abs(u) < HalfU + more && MathF.Abs(v) < HalfV + more; }
    /// <summary>The town leaves the square: houses, trees, cars and people.</summary>
    void Clean()
    {
        for (int i = 0; i < town.Buildings.Count; i++) { var b = town.Buildings[i]; if (!Inside(b.X, b.Z, 6)) continue; b.W = b.D = b.H = 0.01f; b.Down = 0.001f; town.Buildings[i] = b; } var F = W.Food; for (int i = 0; i < F.Count; i++) if (F.Alive[i] && !Shore.Is(F.Kind[i]) && Inside(F.X[i], F.Z[i], 5)) F.Remove(i);
    }

    // ------------------------------------------------------------------ walls
    static (float X, float Z) To(Structure s, float x, float z) { float dx = x - s.X, dz = z - s.Z, c = MathF.Cos(s.Yaw), n = MathF.Sin(s.Yaw); return (dx * c - dz * n, dx * n + dz * c); }
    /// <summary>The parts of a building that stop somebody: one block, or the walls of Hangar 9 once its doors are open.</summary>
    int Boxes(Structure s, Span<(float X, float Z, float Wx, float Wz)> to) { if (s.Kind != Works.Hangar9 || !Revealed) { to[0] = (0, 0, s.Wx, s.Wz); return 1; } to[0] = (-37.5f, 0, 2.5f, 35); to[1] = (37.5f, 0, 2.5f, 35); to[2] = (0, -33, 40, 2); return 3; }
    public void Collide(ref float x, ref float z, float radius, float y0, float y1)
    {
        town.Collide(ref x, ref z, radius, y0, y1); Halls(ref x, ref z, radius, y0);
    }
    /// <summary>Only what stands on the base (a guest's guess of a body that breaks houses).</summary>
    internal void Halls(ref float x, ref float z, float radius, float y0)
    {
        if (!Inside(x, z, radius + 4)) return; Span<(float X, float Z, float Wx, float Wz)> b = stackalloc (float, float, float, float)[3];
        foreach (var s in Works_)
        {
            if (s.Down || y0 > s.Y + s.High - 0.5f) continue; int n = Boxes(s, b); for (int i = 0; i < n; i++)
            {
                var (lx, lz) = To(s, x, z); lx -= b[i].X; lz -= b[i].Z; float wx = b[i].Wx, wz = b[i].Wz, qx = Math.Clamp(lx, -wx, wx), qz = Math.Clamp(lz, -wz, wz), ex = lx - qx, ez = lz - qz, d = MathF.Sqrt(ex * ex + ez * ez); if (d >= radius) continue; float px, pz;
                if (d > 1e-4f) { px = ex / d * (radius - d); pz = ez / d * (radius - d); } else if (wx - MathF.Abs(lx) < wz - MathF.Abs(lz)) { px = (lx < 0 ? -1 : 1) * (wx - MathF.Abs(lx) + radius); pz = 0; } else { px = 0; pz = (lz < 0 ? -1 : 1) * (wz - MathF.Abs(lz) + radius); }
                float c = MathF.Cos(s.Yaw), q = MathF.Sin(s.Yaw); x += px * c + pz * q; z += -px * q + pz * c;
            }
        }
    }
    public float FloorAt(float x, float z, float y, float radius) => town.FloorAt(x, z, y, radius);
    public void Walls(ref float x, ref float z, float radius, float y0, float y1) => Halls(ref x, ref z, radius, y0); public float FloorOver(float x, float z, float y, float low) => town.FloorOver(x, z, y, low);
    public bool Solid(float x, float y, float z)
    {
        if (town.Solid(x, y, z)) return true; if (!Inside(x, z, 2)) return false; Span<(float X, float Z, float Wx, float Wz)> b = stackalloc (float, float, float, float)[3];
        foreach (var s in Works_) { if (s.Down || y > s.Y + s.High) continue; int n = Boxes(s, b); var (lx, lz) = To(s, x, z); for (int i = 0; i < n; i++) if (MathF.Abs(lx - b[i].X) < b[i].Wx && MathF.Abs(lz - b[i].Z) < b[i].Wz) return true; } return false;
    }
    public bool Blocks(float ax, float ay, float az, float bx, float by, float bz)
    {
        if (town.Blocks(ax, ay, az, bx, by, bz)) return true; if (!Inside(ax, az, 60) && !Inside(bx, bz, 60)) return false; float dx = bx - ax, dy = by - ay, dz = bz - az, l = MathF.Sqrt(dx * dx + dz * dz); int n = Math.Max(1, (int)(l / 4)); for (int i = 1; i < n; i++) { float u = i / (float)n, x = ax + dx * u, z = az + dz * u; if (Inside(x, z, 2) && Solid(x, ay + dy * u, z)) return true; } return false;
    }
    /// <summary>The way of a body of that radius to a point, bent round the first building that stands in it: to the corner that costs least. The building it wants to reach does not count.</summary>
    public void Round(Monster m, float radius, ref float x, ref float z)
    {
        if (!Inside(m.X, m.Z, 30) && !Inside(x, z, 30)) return; float dx = x - m.X, dz = z - m.Z, l = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; Span<(float X, float Z, float Wx, float Wz)> b = stackalloc (float, float, float, float)[3];
        for (float d = 2; d < l; d += 3) foreach (var s in Works_)
            {
                if (s.Down) continue; var (lx, lz) = To(s, m.X + dx / l * d, m.Z + dz / l * d); if (MathF.Abs(lx) > s.Wx + radius - 1 || MathF.Abs(lz) > s.Wz + radius - 1) continue; var (tx, tz) = To(s, x, z); if (MathF.Abs(tx) < s.Wx + radius + 1 && MathF.Abs(tz) < s.Wz + radius + 1) return; var (mx, mz) = To(s, m.X, m.Z); float best = 1e9f, bx = 0, bz = 0;
                for (int i = 0; i < 4; i++) { float cx = ((i & 1) == 0 ? 1 : -1) * (s.Wx + radius + 1.5f), cz = ((i & 2) == 0 ? 1 : -1) * (s.Wz + radius + 1.5f), near = MathF.Sqrt((cx - mx) * (cx - mx) + (cz - mz) * (cz - mz)), c = near + MathF.Sqrt((cx - tx) * (cx - tx) + (cz - tz) * (cz - tz)); if (near < 3) continue; bool cut = false; for (int k = 1; k < 8 && !cut; k++) { float px = mx + (cx - mx) * k / 8, pz = mz + (cz - mz) * k / 8; cut = MathF.Abs(px) < s.Wx + radius - 1 && MathF.Abs(pz) < s.Wz + radius - 1; } if (cut) c += 200; if (c < best) { best = c; bx = cx; bz = cz; } }
                float co = MathF.Cos(s.Yaw), si = MathF.Sin(s.Yaw); x = s.X + bx * co + bz * si; z = s.Z - bx * si + bz * co; return;
            }
    }
    public bool House(float x, float z, float reach, out float hx, out float hz, out float half) => town.House(x, z, reach, out hx, out hz, out half);

    // ------------------------------------------------------------------ what falls
    public int Total(Works k) { int n = 0; foreach (var s in Works_) if (s.Kind == k) n++; return n; } public int Gone(Works k) { int n = 0; foreach (var s in Works_) if (s.Kind == k && s.Down) n++; return n; }
    public Structure Nearest(Works k, float x, float z) { Structure b = null; float bd = 1e9f; foreach (var s in Works_) { if (s.Kind != k || s.Down) continue; float d = MathF.Abs(s.X - x) + MathF.Abs(s.Z - z); if (d < bd) { bd = d; b = s; } } return b; }
    /// <summary>From a checkpoint: what had fallen is gone already, without a bang.</summary>
    public void Restore(Works k, int down) { foreach (var s in Works_) if (s.Kind == k && !s.Down && down-- > 0) { s.DownAt = 0; Fallen++; } }
    /// <summary>What the whole base feeds, in mass: the story sets it so that its rubble is most of the way to the chapter's size (houses alone would take ten minutes). Each kind has its share.</summary>
    public float Feast; static float Weight(Works k) => k switch { Works.Hangar => 4, Works.Barracks => 3, Works.Radar or Works.Tower => 2, Works.Fuel => 1.5f, _ => 0.5f } / 29f;
    void Wreck(Structure s)
    {
        var Hero = Of(s.X, s.Z);
        s.DownAt = MathF.Max(0.01f, W.Time); Fallen++; bool fuel = s.Kind == Works.Fuel; W.Emit(EventKind.Boom, s.X, s.Y + (fuel ? 4 : 0.35f * s.High), s.Z, fuel ? 7 : 0.3f * s.R + 1.5f, Hero.Id); int n = Math.Min(6, 2 + (int)(s.R / 4)); for (int i = 0; i < n; i++) { float a = R.Range(0, Num.Tau), d = R.Range(0, s.R), x = s.X + MathF.Cos(a) * d, z = s.Z + MathF.Sin(a) * d; float size = Math.Clamp(R.Range(0.4f, 0.55f) * Hero.R, 1.5f, 9); W.Food.Add(FoodKind.Debris, x, Ground(x, z), z, R.Range(0, 6), size, Feast * Weight(s.Kind) / n / Growth.MassOf(size)); }
        if (fuel) { Burn(s, this.Hero, 0); if (Life.Friend is { Alive: true } o2) Burn(s, o2, 1); foreach (var o in Works_) if (!o.Down && o.Kind != Works.Hangar9 && MathF.Abs(o.X - s.X) + MathF.Abs(o.Z - s.Z) < 34) { o.Fuse = W.Time + R.Range(0.35f, 0.8f); o.Fused = o.Kind == Works.Fuel ? 1 : 0.5f; } }
        Rouse(2.2f, 0.5f, Hero); if (T - spoke > 3) { spoke = T; if (s.Kind == Works.Radar) Say(Order.Radar); else if (fuel) Say(Order.Fuel); else if (s.Kind == Works.Hangar) Say(Order.Runway); }
    }
    void Burn(Structure s, Monster m, int who) { float d = MathF.Sqrt((m.X - s.X) * (m.X - s.X) + (m.Z - s.Z) * (m.Z - s.Z)); if (d < 26 + m.R) Life.Wound(0.05f * Harm, (m.X - s.X) / (d + 0.1f), (m.Z - s.Z) / (d + 0.1f), 0, -1, 0, who); }
    /// <summary>The bigger one of the two.</summary>
    float Big => MathF.Max(Hero.R, Life.Friend is { Alive: true } f ? f.R : 0);
    /// <summary>Online, on a guest (core/Net/GarrisonNet.cs): that building or that post has fallen; the doors move with the scene.</summary>
    internal void Fell(int i) { if ((uint)i >= (uint)Works_.Count || Works_[i].Down) return; Works_[i].DownAt = MathF.Max(0.01f, W.Time); Fallen++; } internal void Post(int i) { if ((uint)i < (uint)FenceDown.Length && FenceDown[i] < 0) FenceDown[i] = W.Time; } internal void Swing(float dt) { if (opening && (Doors = MathF.Min(1, Doors + dt / 3.8f)) >= 1) { opening = false; walks = true; } }
    protected override bool Muster(out float x, out float z, out float yaw) { yaw = Yaw; foreach (var s in Works_) if (s.Kind == Works.Barracks && !s.Down && R.Chance(0.6f)) { var (u, v) = In(s.X, s.Z); (x, z) = At(u, v + 8); return true; } x = z = 0; return false; }
    protected override void Tick(float dt)
    {
        foreach (var s in Works_)
        {
            if (s.Down) continue; if (s.Fuse > 0 && W.Time > s.Fuse) { s.Fuse = -1; s.Health -= s.Fused; } if (Dist(s.X, s.Z) > s.R + 4 * Big + 60) continue; float a = MathF.Min(0.25f, Wear(s.X, s.Y + 0.45f * s.High, s.Z, s.Kind == Works.Hangar9 ? 38 : MathF.Min(s.R, MathF.Max(s.Wx, s.Wz)))); if (a <= 0) continue; s.Hit = W.Time;
            if (s.Kind == Works.Hangar9) { if (T - armourAt > 25) { armourAt = T; Say(Order.Hangar9); } continue; } s.Health -= a; if (s.Health <= 0) Wreck(s);
        }
        for (int i = 0; i < FenceDown.Length; i++) if (FenceDown[i] < 0) { var (x, z, yaw) = Fence[i]; if (Dist(x + 4 * MathF.Cos(yaw), z - 4 * MathF.Sin(yaw)) < 0.45f * Of(x, z).R + 4.5f) { FenceDown[i] = W.Time; Say(Order.Gate); if (Alert < 1.5f) Rouse(1.5f, 0, Of(x, z)); } }
        if ((tidy -= dt) < 0) { tidy = 1.5f; if (W.Crowd is { } c) for (int i = 0; i < c.CarFood.Length; i++) { int f = c.CarFood[i]; if (W.Food.Alive[f] && Inside(W.Food.X[f], W.Food.Z[f], -3)) W.Food.Remove(f); } }   // no traffic on the base
        if (Chase) Hunt(dt);
    }

    // ------------------------------------------------------------------ Hangar 9
    /// <summary>The doors go; what was inside walks out. The scene calls it, and it goes on while everything else waits.</summary>
    public void Open() { if (Revealed) return; Revealed = opening = true; Proto.SpeedMul = 0.42f; Proto.R = Proto.PrevR = Proto.PeakR = Math.Clamp(1.42f * Big, 26, 29.5f); Proto.Mass = Growth.MassOf(Proto.R); Proto.Form = Growth.Form(Proto.R); Proto.Alive = true; }
    /// <summary>For who skips the scene: the machine stands outside.</summary>
    public void Loose() { Open(); Doors = 1; opening = walks = false; var (u, v) = Hangar(46); var (x, z) = At(u, v); var (_, now) = In(Proto.X, Proto.Z); if (now < v - 20) { Proto.X = Proto.PrevX = x; Proto.Z = Proto.PrevZ = z; Proto.Y = Proto.PrevY = Ground(x, z); } Chase = true; hitIn = 2.5f; }
    /// <summary>Where the hero stands while the doors open.</summary>
    public void Stage() { var (u, v) = Hangar(46 + 2.2f * 27 + 1.5f * Hero.R); var (x, z) = At(u - 18, MathF.Min(v, HalfV + 60)); for (int k = 0; k < 10 && town.Solid(x, Ground(x, z) + 1, z); k++) { x -= 5 * fx; z -= 5 * fz; } Hero.X = Hero.PrevX = x; Hero.Z = Hero.PrevZ = z; Hero.Y = Hero.PrevY = Ground(x, z); Hero.Vx = Hero.Vz = Hero.KnockX = Hero.KnockZ = 0; Hero.Yaw = Hero.PrevYaw = Yaw + MathF.PI; if (Life.Friend is { Alive: true } o) { float side = 1.6f * (Hero.R + o.R); o.X = o.PrevX = x + ux * side; o.Z = o.PrevZ = z + uz * side; o.Y = o.PrevY = Ground(o.X, o.Z); o.Vx = o.Vz = o.KnockX = o.KnockZ = 0; o.Yaw = o.PrevYaw = Hero.Yaw; } }
    protected override void Always(float dt)
    {
        Proto.In = default; if (opening) { Doors = MathF.Min(1, Doors + dt / 3.8f); if (Doors >= 1) { opening = false; walks = true; } } if (walks && !Chase) { var (_, v) = In(Proto.X, Proto.Z); if (v < Hangar(46).V) { Proto.In.MoveX = fx; Proto.In.MoveZ = fz; } }
    }
    /// <summary>It walks after the hero in a straight line, hits what it reaches, and does not go into deep water.</summary>
    void Hunt(float dt)
    {
        var Hero = Of(Proto.X, Proto.Z);
        float dx = Hero.X - Proto.X, dz = Hero.Z - Proto.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f, reach = 0.8f * (Proto.R + Hero.R); hitIn -= dt; bool deep = Proto.Depth > 0.3f * Proto.R; Proto.SpeedMul = MathF.Min(1, 0.62f * Growth.Speed(Hero.R) / Growth.Speed(Proto.R) * 1.35f); if (!deep && d > 0.9f * reach) { Proto.In.MoveX = dx / d; Proto.In.MoveZ = dz / d; }
        if (d < reach && hitIn <= 0 && Hero.Downed <= 0) { hitIn = 2.8f; Blows++; Hero.KnockX += dx / d * 26; Hero.KnockZ += dz / d * 26; W.Emit(EventKind.Blow, Hero.X, Hero.ChestY, Hero.Z, Proto.R, Proto.Id, Hero.Id); Life.Wound(0.17f * Harm, dx / d, dz / d, 0, -1, 0, Hero == Life.Friend ? 1 : 0); }
    }
    /// <summary>The nearest water deep enough to hide in, straight out from the coast.</summary>
    public (float X, float Z) Sea => SeaFor(Hero);
    /// <summary>Two together: a bigger friend needs deeper water, so each has a place of its own.</summary>
    public (float X, float Z) SeaFor(Monster m)
    {
        float a = MathF.Atan2(m.Z, m.X), best = 1e9f; (float, float) to = default; for (int i = -8; i <= 8; i++) { float b = a + 0.09f * i, c = W.Island.CoastAt(b) + 60 + 2 * m.R, x = MathF.Cos(b) * c, z = MathF.Sin(b) * c; if (Life.Friend != null) for (int k = 0; k < 40 && W.Island.HeightAt(x, z) > -0.8f * m.R; k++) { c += 15; x = MathF.Cos(b) * c; z = MathF.Sin(b) * c; } float d = MathF.Sqrt((m.X - x) * (m.X - x) + (m.Z - z) * (m.Z - z)); if (d < best) { best = d; to = (x, z); } } return to;
    }
    /* both have to be in the water */ public bool AtSea => Chase && Hero.Depth > 0.55f * Hero.R && (Life.Friend is not { Alive: true } f || f.Depth > 0.55f * f.R);
}
