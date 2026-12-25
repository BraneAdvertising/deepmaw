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
            bool lies = a.Down > 0 && a.Fall <= 0.2f * a.FallTime; if (lies && !fell[id] && R >= Breaking.BiteR) { float hx = m.X - s * m.Behind, hz = m.Z - c * m.Behind, y = m.Y + 0.6f * R; Rooms += houses.Strike(BlowKind.Fall, m.X, y, m.Z, hx, y, hz, 0.8f * R, a.HurtBy, (int)(60 + 8 * R * R)); } fell[id] = a.Down > 0 && (lies || fell[id]);
            if (R < Breaking.BiteR || a.Down > 0) continue;   // smaller ones only scratch the plaster
            /* tail, shoulder, a body knocked or thrown against a wall: what the limbs touch in the pose one sees goes. A tail turns fast: every step */
            float kv = MathF.Sqrt(m.KnockX * m.KnockX + m.KnockZ * m.KnockZ); bool knocked = kv > 2.2f * R && a.DashT <= 0; if (a.Sweeping || a.Flying || a.DashT > 0 || knocked) Rooms += houses.Press(m, a, a.Flying ? a.ThrownBy : knocked ? a.HurtBy : m.Id);
        }
        for (int i = 0; i < brawl.Waves; i++) { ref readonly var q = ref brawl.WaveAt(i); Rooms += houses.Strike(BlowKind.Blow, q.X, q.Y, q.Z, q.X, q.Y, q.Z, (q.Ground ? 0.45f : 0.8f) * q.R, q.By, q.Ground ? 300 : 4000); }
        if (army != null) for (int i = 0; i < army.Burst; i++) { ref readonly var q = ref army.BurstAt(i); Rooms += houses.Strike(BlowKind.Blow, q.X, q.Y, q.Z, q.X, q.Y, q.Z, 0.6f * q.R, -1, 12); }
    }
}
