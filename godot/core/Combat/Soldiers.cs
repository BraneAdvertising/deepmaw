using System;

namespace Deepmaw.Core.Combat;

/// <summary>One soldier on foot. Pictures only read it.</summary>
public sealed class Soldier
{
    public bool Live; public float X, Y, Z, PrevX, PrevY, PrevZ, Yaw, Speed;
    /// <summary>Place in the step (runs with the way covered), 0..1 the rifle at the shoulder, its pitch, World.Time of the last shot, seconds since he was knocked over (-1: he stands).</summary>
    public float Phase, Aim, Pitch, Fired = -99, Down = -1;
    /// <summary>Place in World.Food, or -1; the monster he answers to, or -1.</summary>
    public int Food = -1, Target = -1;
    internal float Look, Rest, Angle, Far, Side, SideFor, Stuck, Gx, Gz; internal int Burst; internal bool Sees, Runs;
}

/// <summary>Soldiers (web: js/military.js without the story parts): squads of six come up the streets, spread round the monster, kneel where they see it and fire short bursts. Whoever comes too near makes them run; from the size of a giant on they only run.
/// A person like any other in World.Food, but not one of the Crowd.</summary>
public sealed partial class Army
{
    public const int Squad = 6, MostSoldiers = 96; public const float SoldiersFrom = 3, RifleHealth = 0.002f, RunSpeed = 5.2f;
    public readonly Soldier[] Soldiers = new Soldier[MostSoldiers];
    /// <summary>False: none come (online play does not send them yet). A match sets it.</summary>
    public bool March; float nextSquad = 6; public int Rifles, Fallen;
    readonly Rng rs;

    /// <summary>How many there should be: more for a bigger one, until it is a giant.</summary>
    static int Wanted(float r) => r < SoldiersFrom || r > Giant ? 0 : Math.Min(48, (int)(5 * r));
    /// <summary>How far a rifle is used.</summary>
    public static float RifleRange(float r) => 34 + 3 * r;

    void StepSoldiers(float dt)
    {
        if (March && (nextSquad -= dt) <= 0)
        {
            nextSquad = 5; Monster m = null; foreach (var q in w.Monsters) if (q.Alive && q.Wade < 0.6f && (m == null || q.R > m.R && q.R <= Giant || m.R > Giant && q.R <= Giant)) m = q; int n = 0; foreach (var s in Soldiers) if (s.Live && s.Down < 0) n++;
            if (m != null && n + Squad <= Wanted(m.R)) Deploy(m);
        }
        for (int i = 0; i < Soldiers.Length; i++) if (Soldiers[i].Live) Walk(i, Soldiers[i], dt);
    }
    void Deploy(Monster m)
    {
        float x = 0, z = 0; bool found = false; for (int t = 0; t < 40 && !found; t++) { int i = rs.Int(streets.Columns), j = rs.Int(streets.Rows); if (!streets.Open(i, j)) continue; x = streets.X(i); z = streets.Z(j); float d = Dist(m, x, z); found = d > 60 + 4 * m.R && d < 190 + 8 * m.R; } if (!found) return;
        float from = MathF.Atan2(x - m.X, z - m.Z); for (int k = 0; k < Squad; k++)
        {
            Soldier s = null; foreach (var q in Soldiers) if (!q.Live) { s = q; break; } if (s == null) return; s.Live = true; s.X = s.PrevX = x + (k % 2 - 0.5f) * 1.8f; s.Z = s.PrevZ = z + (k / 2 - 1) * 1.8f; s.Y = s.PrevY = Floor(s.X, s.Z); s.Yaw = from + MathF.PI;
            s.Speed = s.Aim = s.Pitch = s.SideFor = s.Stuck = 0; s.Fired = -99; s.Down = -1; s.Phase = rs.Next(); s.Target = m.Id; s.Look = rs.Range(0, 0.3f); s.Rest = rs.Range(0.5f, 2); s.Burst = 0; s.Sees = s.Runs = false; s.Angle = from + (k - 2.5f) * 0.22f; s.Far = rs.Range(0.6f, 0.95f); s.Food = w.Food.Add(FoodKind.Person, s.X, s.Y, s.Z, s.Yaw, 0.5f, 0.9f);
        }
    }
    float Floor(float x, float z) => MathF.Max(0, w.Island.HeightAt(x, z)) + (w.Breaking is { Mounds.Changes: > 0 } b ? b.Mounds.HeightAt(x, z) : 0);

    void Walk(int id, Soldier s, float dt)
    {
        s.PrevX = s.X; s.PrevY = s.Y; s.PrevZ = s.Z; if (s.Food >= 0 && !w.Food.Alive[s.Food]) { s.Live = false; Fallen++; return; }   // eaten or trodden flat
        if (s.Down >= 0) { s.Down += dt; s.Speed = 0; if (s.Down > 25) { w.Food.Remove(s.Food); s.Live = false; } return; }
        if (Hit(s)) { s.Down = 0; s.Aim = 0; Fallen++; return; }
        if ((s.Look -= dt) <= 0)
        {
            s.Look = 0.3f; Monster best = null; float bd = 1e9f; foreach (var q in w.Monsters) { if (!q.Alive || q.R < SoldiersFrom || q.Unseen(s.X, s.Z, 12)) continue; float e = Dist(q, s.X, s.Z) - 2 * q.R; if (e < bd) { bd = e; best = q; } } s.Target = best?.Id ?? -1;
            if (best != null) { float e = Dist(best, s.X, s.Z); s.Sees = e < 1.4f * RifleRange(best.R) && (cover == null || !cover.Blocks(s.X, s.Y + 1.5f, s.Z, best.X, best.ChestY, best.Z)); s.Runs = e < (s.Runs ? 2.6f : 1.8f) * best.R + 7 || best.R > Giant; }
        }
        var m = s.Target >= 0 ? w.Monsters[s.Target] : null; float gx = s.X, gz = s.Z, d = 0; if (m != null)
        {
            d = Dist(m, s.X, s.Z); if (s.Runs) { gx = s.X + (s.X - m.X); gz = s.Z + (s.Z - m.Z); if (d > 120 + 8 * m.R && m.R > Giant) { w.Food.Remove(s.Food); s.Live = false; return; } }   // out of the story: the giant's streets are empty
            else if (!s.Sees || d > RifleRange(m.R)) { float far = s.Far * RifleRange(m.R); gx = m.X + MathF.Sin(s.Angle) * far; gz = m.Z + MathF.Cos(s.Angle) * far; }
        }
        float dx = gx - s.X, dz = gz - s.Z, l = MathF.Sqrt(dx * dx + dz * dz), go = l < 1.2f ? 0 : s.Runs ? 1.25f * RunSpeed : RunSpeed; s.Speed = Num.Damp(s.Speed, go, 7, dt); bool aims = go == 0 && m != null && s.Sees; s.Aim = Num.Damp(s.Aim, aims ? 1 : 0, 6, dt);
        if (go > 0)
        {
            float a = MathF.Atan2(dx, dz); if (s.SideFor > 0) { s.SideFor -= dt; a += s.Side; } float nx = s.X + MathF.Sin(a) * s.Speed * dt, nz = s.Z + MathF.Cos(a) * s.Speed * dt, wx = nx, wz = nz; w.Obstacles?.Collide(ref nx, ref nz, 0.4f, s.Y + 0.3f, s.Y + 1.8f); if (w.Island.HeightAt(nx, nz) < 0.3f) { nx = s.X; nz = s.Z; }
            /* a wall in the way: along it for a while, the other way round the next time */
            float got = MathF.Sqrt((nx - s.X) * (nx - s.X) + (nz - s.Z) * (nz - s.Z)); s.Stuck = got < 0.5f * s.Speed * dt ? s.Stuck + dt : MathF.Max(0, s.Stuck - dt); if (s.Stuck > 0.4f) { s.Stuck = 0; s.SideFor = rs.Range(2, 5); s.Side = s.Side > 0 ? -1.45f : 1.45f; }
            s.Phase = (s.Phase + got / 2.1f) % 1; s.X = nx; s.Z = nz; s.Y = Floor(nx, nz); s.Yaw += Num.AngDiff(s.Yaw, a) * (1 - MathF.Exp(-9 * dt)); w.Food.Move(s.Food, s.X, s.Y, s.Z, s.Yaw);
        }
        else if (m != null) { s.Yaw += Num.AngDiff(s.Yaw, MathF.Atan2(m.X - s.X, m.Z - s.Z)) * (1 - MathF.Exp(-6 * dt)); s.Pitch = Num.Damp(s.Pitch, MathF.Atan2(m.ChestY - s.Y - 1.4f, MathF.Max(1, d)), 6, dt); }
        if (!aims || s.Aim < 0.9f || (s.Rest -= dt) > 0) return; s.Rest = rs.Range(1.3f, 2.6f); s.Fired = w.Time; Rifles++; w.Emit(EventKind.Rifle, s.X + MathF.Sin(s.Yaw) * 0.8f, s.Y + 1.4f, s.Z + MathF.Cos(s.Yaw) * 0.8f, 0.3f, id, m.Id);
        if (rs.Chance(0.75f - 0.35f * d / RifleRange(m.R))) Harm(m, RifleHealth, 0, (m.X - s.X) / d * 0.05f, (m.Z - s.Z) / d * 0.05f);
    }
    /// <summary>Tail, leap, ray, waves and falling helicopters knock him over for good.</summary>
    bool Hit(Soldier s)
    {
        foreach (var m in w.Monsters)
        {
            if (!m.Alive || brawl[m.Id] is not { } a) continue; float d = Dist(m, s.X, s.Z); if (MathF.Abs(s.Y - m.Y) > 1.5f * m.R + 2) continue; if (a.Sweeping && d < 2.3f * m.R || a.DashT > 0 && d < m.R + 0.5f) return true;
            if (a.Beam.Lit && Near(in a.Beam, s.X, s.Y + 0.9f, s.Z) < a.Beam.Width + 0.5f) return true;
        }
        for (int i = 0; i < brawl.Waves; i++) { ref readonly var q = ref brawl.WaveAt(i); float dx = s.X - q.X, dz = s.Z - q.Z, k = q.Ground ? 0.6f * q.R : q.R; if (dx * dx + dz * dz < k * k) return true; } return false;
    }
}
