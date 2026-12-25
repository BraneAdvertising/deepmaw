using System;
using Deepmaw.Core.Combat;

namespace Deepmaw.Core.Play;

/// <summary>What is coming for this swimmer out of the water: a hunter of the sea that has chosen it, or a monster under water that is after it. It only looks, so it works alike for the host and for a guest; nothing in the world depends on it.</summary>
public sealed class Below
{
    /// <summary>Something comes for this one, not merely past it.</summary>
    public bool On { get; private set; } public float X { get; private set; } public float Z { get; private set; }
    /// <summary>0 far, 1 at the skin. Soon: it bites next. Under: straight below. Fin: a beast with a fin; otherwise arms or jaws.</summary>
    public float Near { get; private set; } public bool Soon { get; private set; } public bool Under { get; private set; } public bool Fin { get; private set; }
    /// <summary>How often a hunt on this one has begun, and how often one of them has struck or seized it from below.</summary>
    public int Hunts { get; private set; } public int Bites { get; private set; } /// <summary>It is in the jaws of one that came from below.</summary>
    public bool Held { get; private set; }
    Monster me; float seen = -99, last; int mauls = -1, holder = -1; readonly float[] since = new float[64];
    void Anew(Monster m, int struck) { me = m; mauls = struck; holder = -1; seen = -99; On = Held = false; Hunts = Bites = 0; Array.Clear(since); }

    /// <summary>In every picture. struck: how often a hunter has bitten this one so far (the camera hears of it, ChaseCamera.Mauls).</summary>
    public void Look(World w, Monster m, Hunters pack, int struck)
    {
        if (m != me || struck < mauls || w.Time < last) Anew(m, struck); float dt = w.Time - last; last = w.Time; if (struck > mauls) { Bites += struck - mauls; mauls = struck; }
        float best = -1; bool soon = false; var f = w.Fights?[m.Id]; if (!m.Alive || m.Wade < 0.6f || m.Downed > 0) { On = Soon = Under = Held = false; Near = 0; holder = -1; return; }
        if (pack != null) foreach (var h in pack.All)
            {
                if (!h.Live || h.Target != m.Id || h.Mood is Chase.Flee or Chase.Turn || h.Mood == Chase.Rush && h.Jaws < 0.5f /* it has bitten and shoots past */) continue; float d = Flat(m, h.X, h.Z), near = Num.Clamp01(1 - (d - 0.45f * h.Length) / (4 * h.Length + 6 * m.R)); bool now = h.Mood is Chase.Tell or Chase.Rush;
                if (near + (now ? 1 : 0) <= best) continue; best = near + (now ? 1 : 0); Set(h.X, h.Z, near, now, d < 0.8f * m.R + 0.12f * h.Length && h.Y < m.Y + m.R, h.Kind != Beast.ColossalSquid); soon = now;
            }
        foreach (var o in w.Monsters)
        {
            if (o == m || !o.Alive || o.Sunk < 0.4f * o.R || o.Downed > 0 || o.R < 0.5f * m.R || w.Mates && o.IsPlayer) continue; int i = o.Id & 63; float d = Flat(m, o.X, o.Z);
            if (!After(w, o, m, d, dt, i)) continue; float near = Num.Clamp01(1 - (d - 1.5f * (o.R + m.R)) / (26 * MathF.Max(o.R, m.R))); if (near <= 0) continue; bool now = d < 4 * (o.R + m.R) && (w.Fights?[o.Id]?.Winding ?? false) || d < 2.2f * (o.R + m.R); if (near + (now ? 1 : 0) <= best) continue; best = near + (now ? 1 : 0); Set(o.X, o.Z, near, now, d < 0.8f * (m.R + o.R), false); soon = now;
        }
        int by = f?.Holder ?? -1; if (by >= 0 && by != holder) { holder = by; if (w.Monsters[by].Sunk > 0.25f * w.Monsters[by].R || w.Time - seen < 1.5f && !Fin) { Bites++; Held = true; } } if (by < 0) { holder = -1; Held = false; }
        bool was = w.Time - seen < 3; On = best >= 0; if (On) { if (!was) Hunts++; seen = w.Time; } else { Soon = Under = false; Near = 0; } Soon = soon;
    }
    void Set(float x, float z, float near, bool soon, bool under, bool fin) { X = x; Z = z; Near = near; Soon = soon; Under = under; Fin = fin; }
    static float Flat(Monster m, float x, float z) { float dx = x - m.X, dz = z - m.Z; return MathF.Sqrt(dx * dx + dz * dz); }
    /// <summary>A computer rival's own mind says whom it wants. Of a person, and on a guest's PC, one sees only the way it swims: straight here, for a while.</summary>
    bool After(World w, Monster o, Monster m, float d, float dt, int i)
    {
        if (w.Match != null) foreach (var q in w.Match.Minds) if (q.M == o) return q.Prey == m.Id; if (w.Fights?[o.Id]?.Foe == m.Id) return true;
        float v = MathF.Sqrt(o.Vx * o.Vx + o.Vz * o.Vz), to = MathF.Atan2(m.X - o.X, m.Z - o.Z); bool here = v > 0.3f * Growth.Speed(o.R) && MathF.Cos(Num.AngDiff(MathF.Atan2(o.Vx, o.Vz), to)) > 0.94f && d < 26 * MathF.Max(o.R, m.R); since[i] = here ? MathF.Min(2, since[i] + dt) : MathF.Max(0, since[i] - 2 * dt); return since[i] > 0.6f;
    }
}
