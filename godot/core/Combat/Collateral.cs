using System;

namespace Deepmaw.Core.Combat;

/// <summary>What a fight does to the houses round it: the ray bores through, tail, leap, stomp and a thrown body break rooms, shells tear holes. The breaking itself is core/City/Breaking.cs; this only says where and how much.
/// Runs after Brawl and Army. Without a Breaking in the world it does nothing.</summary>
public sealed class Collateral : ISystem
{
    readonly Brawl brawl; readonly Army army; Breaking houses; bool looked; readonly float[] bore = new float[64]; readonly bool[] fell = new bool[64]; public int Rooms { get; private set; }
    public Collateral(Brawl b, Army a) { brawl = b; army = a; }

    /// <summary>Seconds the ray needs for one more room in its way: a small one gnaws, a giant's goes through.</summary>
    public static float BoreTime(float r, int level) => Math.Clamp(1 - 0.065f * r, 0.07f, 1) / (0.7f + 0.3f * level);

    public void Step(World w, float dt)
    {
        if (!looked) { looked = true; foreach (var s in w.Systems) if (s is Breaking b) houses = b; } if (houses == null) return;
        foreach (var m in w.Monsters)
        {
            if (!m.Alive || brawl[m.Id] is not { } a) continue; int id = m.Id & 63; float R = m.R, s = MathF.Sin(m.Yaw), c = MathF.Cos(m.Yaw);
            if (a.Beam.Lit && a.Beam.Wall)
            {
                if ((bore[id] += dt) >= BoreTime(R, a.Beam.Level))
                {
                    bore[id] = 0; ref var b = ref a.Beam; float l = MathF.Max(0.1f, b.Length), dx = (b.ToX - b.X) / l, dy = (b.ToY - b.Y) / l, dz = (b.ToZ - b.Z) / l, deep = House.Room; Rooms += houses.Strike(BlowKind.Ray, b.ToX - dx, b.ToY - dy, b.ToZ - dz, b.ToX + dx * deep, b.ToY + dy * deep, b.ToZ + dz * deep, MathF.Max(b.Width, 0.55f * House.Room), m.Id, 60);
                }
            }
            else bore[id] = 0;
            /* it goes down: where trunk and shoulders land, walls give way */
            bool lies = a.Down > 0 && a.Fall <= 0.2f * a.FallTime; if (lies && !fell[id] && R >= Breaking.BiteR) { float hx = m.X - s * m.Behind, hz = m.Z - c * m.Behind, y = m.Y + 0.6f * R; Rooms += houses.Strike(BlowKind.Fall, m.X, y, m.Z, hx, y, hz, 1.25f * R, a.HurtBy, (int)(60 + 8 * R * R)); } fell[id] = a.Down > 0 && (lies || fell[id]);
            if (R < Breaking.BiteR || (w.Tick + id) % 3 != 0) continue;   // smaller ones only scratch the plaster
            if (a.Sweeping)
            {
                float u = (a.SweepT - a.SweepWind) / a.SweepTurn, at = m.Yaw + MathF.PI + (a.SweepLeft ? 1 : -1) * u * Num.Tau, tx = MathF.Sin(at), tz = MathF.Cos(at), y = m.Y + 0.6f * R; Rooms += houses.Strike(BlowKind.Blow, m.X + tx * 0.9f * R, y, m.Z + tz * 0.9f * R, m.X + tx * 2 * R, y, m.Z + tz * 2 * R, 0.35f * R, m.Id, (int)(20 + 3 * R * R));
            }
            if (a.DashT > 0) Rooms += houses.Strike(BlowKind.Blow, m.X + s * 0.8f * R, m.Y + R, m.Z + c * 0.8f * R, m.X + s * 0.8f * R, m.Y + R, m.Z + c * 0.8f * R, 0.9f * R, m.Id, (int)(30 + 4 * R * R));
            float kx = m.KnockX, kz = m.KnockZ, kv = MathF.Sqrt(kx * kx + kz * kz); if (kv > 2.2f * R && a.DashT <= 0 && !a.Flying) { float bx = m.X - s * 0.6f * m.Behind + kx / kv * 0.7f * R, bz = m.Z - c * 0.6f * m.Behind + kz / kv * 0.7f * R; Rooms += houses.Strike(BlowKind.Blow, bx, m.Y + 0.9f * R, bz, bx, m.Y + 0.9f * R, bz, 0.85f * R, a.HurtBy, (int)(20 + 3 * R * R)); }   // knocked against a wall
            if (a.Flying) Rooms += houses.Strike(BlowKind.Blow, m.X, m.Y + 0.8f * R, m.Z, m.X, m.Y + 0.8f * R, m.Z, R, a.ThrownBy, (int)(30 + 4 * R * R));   // it goes through the wall it is thrown at
        }
        for (int i = 0; i < brawl.Waves; i++) { ref readonly var q = ref brawl.WaveAt(i); Rooms += houses.Strike(BlowKind.Blow, q.X, q.Y, q.Z, q.X, q.Y, q.Z, (q.Ground ? 0.45f : 0.8f) * q.R, q.By, q.Ground ? 300 : 4000); }
        if (army != null) for (int i = 0; i < army.Burst; i++) { ref readonly var q = ref army.BurstAt(i); Rooms += houses.Strike(BlowKind.Blow, q.X, q.Y, q.Z, q.X, q.Y, q.Z, 0.6f * q.R, -1, 12); }
    }
}
