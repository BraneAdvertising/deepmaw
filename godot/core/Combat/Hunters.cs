using System;

namespace Deepmaw.Core.Combat;

public enum Beast : byte { BullShark, TigerShark, GreatWhite, Megatooth, OldBull, ColossalSquid, Nightgape }
public enum Chase : byte { Stalk, Tell, Rush, Turn, Flee }

/// <summary>One hunter of the sea. X, Y, Z is the middle of its body, Length its length in metres. Pictures only read it.</summary>
public sealed class Hunter
{
    public bool Live; public Beast Kind; public Chase Mood; public float X, Y, Z, PrevX, PrevY, PrevZ, Yaw, Length, Speed, Health, T;
    /// <summary>The monster it is after; 0..1 how far its jaws are open; seconds since it was hurt.</summary>
    public int Target = -1; public float Jaws, Hurt = 9;
    internal float Until, Turn, Heading, CourseX, CourseZ; /* the way its prey swam when the warning began */ internal bool Bit; internal int Passes;
}

/// <summary>Sharks near the shore, an old bull whale, a colossal squid and the nightgape in the deep (web: js/leviathan.js, its numbers). They hunt whoever swims, hero or rival, and are bigger than their prey at every size.
/// Fair play: nothing in the first seconds of a match or of a swim; first it circles and is seen, then it stops, faces its prey and opens its jaws, then it comes in a line it can hardly bend, passes and must turn. One attack at a time on one monster, none on land, in shallow water or on somebody who lies beaten.
/// They wound and never fell or swallow a monster. They can be hurt, driven off, and eaten once they are small enough.</summary>
public sealed class Hunters : ISystem
{
    public const float StartAfter = 40, SwimAfter = 10, RestAfter = 25; public const int Most = 3;
    /// <summary>Length in nature, the least, times the radius of the prey, the most; sizes of prey it hunts; depth of water it needs (metres, and times its length); how common; share of the health bar a bite takes; pace, warning in seconds, pause between attacks.</summary>
    readonly record struct Nature(float LMin, float K, float LMost, float RMin, float RMost, float Need, float NeedL, float Common, float Bite, float Pace, float Tell, float CoolMin, float CoolMax);
    static readonly Nature[] kinds =
    {
        new(1.3f, 9, 3.2f, 0.04f, 0.42f, 3.5f, 0, 3, 0.12f, 1, 0.9f, 4, 7), new(3.6f, 8, 4.9f, 0.2f, 0.62f, 7, 0, 2.4f, 0.16f, 0.95f, 1, 4, 7), new(5.2f, 8, 7.2f, 0.3f, 0.95f, 12, 0, 2.6f, 0.2f, 1.05f, 1, 4, 7),
        new(15, 13, 170, 0.85f, 18, 22, 0.42f, 2.4f, 0.26f, 1.05f, 1.15f, 5, 8), /* the old bull: 60 m, the largest whale one may believe in, and only for whom he is much larger than (he grew to 1 km, and in the deep sea he would have come 2.4 km long at 1,000 ft) */ new(27, 18, 60, 0.6f, 9.5f, 200, 0.6f, 1.6f, 0.3f, 0.9f, 1.5f, 7, 10), new(25, 16, 9000, 0.4f, 950, 300, 0.65f, 2, 0.13f, 0.85f, 1.3f, 7, 10), new(44, 22, 9000, 0.4f, 750, 800, 0.75f, 3, 0.34f, 1, 1.4f, 7, 11),
    };
    readonly World w; readonly Brawl brawl; readonly Rng r; public readonly Hunter[] All = new Hunter[Most]; readonly float[] swim = new float[64], next = new float[64], felled = new float[64]; public int Bites, Beaten;

    public Hunters(World world, Brawl fights) { w = world; brawl = fights; r = new Rng((world.Setup?.Seed ?? 1) ^ 0x5eau); for (int i = 0; i < Most; i++) All[i] = new Hunter(); Array.Fill(felled, -99); }

    float Water(float x, float z) => Island.Sea - w.Island.HeightAt(x, z);
    /// <summary>Radius of a thing this long, as food counts it.</summary>
    public static float SizeOf(float length) => 0.17f * length;

    public void Step(World _, float dt)
    {
        if (w.Isles is { HomeThere: false }) { foreach (var h in All) h.Live = false; return; }   // a hero of a kilometre has no shark to fear
        foreach (var m in w.Monsters)
        {
            int i = m.Id & 63; if (m.Downed > 0) felled[i] = w.Time; swim[i] = m.Alive && m.Wade > 0.85f ? swim[i] + dt : 0;
            if (swim[i] < SwimAfter || w.Time < StartAfter || w.Time < next[i] || w.Time - felled[i] < RestAfter) continue; next[i] = w.Time + r.Range(9, 17); bool hunted = false; foreach (var h in All) hunted |= h.Live && h.Target == m.Id; if (!hunted) Come(m);
        }
        for (int i = 0; i < Most; i++) if (All[i].Live) Swim(i, All[i], dt);
    }
    /// <summary>For tests and pictures: this one comes for that monster now, whatever its size and the water.</summary>
    public void Meet(Beast kind, Monster m) => Come(m, (int)kind);
    void Come(Monster m, int forced = -1)
    {
        Hunter h = null; foreach (var q in All) if (!q.Live) { h = q; break; } if (h == null) return; float sum = 0, water = Water(m.X, m.Z); int pick = -1;
        for (int k = 0; k < kinds.Length; k++) { ref readonly var q = ref kinds[k]; if (m.R < q.RMin || m.R > q.RMost || water < MathF.Max(q.Need, q.NeedL * Long(q, m.R))) continue; sum += q.Common; if (r.Next() * sum < q.Common) pick = k; } if (forced >= 0) pick = forced; if (pick < 0) return;
        float len = Long(kinds[pick], m.R) * r.Range(0.94f, 1.08f), a = 0, d = forced >= 0 ? 1.3f * len + 4 * m.R : 4 * len + 6 * m.R; bool ok = false; for (int t = 0; t < 12 && !ok; t++) { a = r.Range(0, Num.Tau); ok = Water(m.X + MathF.Cos(a) * d, m.Z + MathF.Sin(a) * d) > 0.3f * len + 1; } if (!ok) return;
        h.Live = true; h.Kind = (Beast)pick; h.Length = len; h.X = h.PrevX = m.X + MathF.Cos(a) * d; h.Z = h.PrevZ = m.Z + MathF.Sin(a) * d; h.Y = h.PrevY = -0.3f * len; h.Yaw = MathF.Atan2(m.X - h.X, m.Z - h.Z); h.Health = 1; h.Hurt = 9; h.Target = m.Id; h.Jaws = 0; h.Turn = r.Chance(0.5f) ? 1 : -1; h.Passes = 0; Set(h, Chase.Stalk, r.Range(4, 7)); w.Emit(EventKind.Fin, h.X, 0, h.Z, len, Array.IndexOf(All, h), m.Id);
    }
    /// <summary>The direction nearest to the wanted one in which there is water enough, whatever island lies there.</summary>
    float Clear(Hunter h, float want, float far, float need) { for (int k = 1; k <= 6; k++) for (int e = 1; e >= -1; e -= 2) { float a = want + e * h.Turn * k * 0.5f; if (Water(h.X + MathF.Sin(a) * far, h.Z + MathF.Cos(a) * far) >= need) return a; } return MathF.Atan2(h.X, h.Z); }
    static float Long(in Nature q, float r) => Math.Clamp(q.K * r, q.LMin, q.LMost);
    void Set(Hunter h, Chase mood, float until) { h.Mood = mood; h.T = 0; h.Until = until; }

    void Swim(int id, Hunter h, float dt)
    {
        ref readonly var q = ref kinds[(int)h.Kind]; var m = w.Monsters[h.Target]; float L = h.Length, dx = m.X - h.X, dz = m.Z - h.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f, at = MathF.Atan2(dx, dz), pace = 1.15f * MathF.Max(Growth.Speed(m.R), 0.85f * m.SpeedNow) * q.Pace, want = h.Yaw, bend = 1.4f, go = 0; h.PrevX = h.X; h.PrevY = h.Y; h.PrevZ = h.Z; h.T += dt; h.Hurt += dt; bool jaws = false;
        /* it gives up on whoever leaves the water, is beaten or dead */
        if (h.Mood != Chase.Flee && (!m.Alive || m.Wade < 0.6f || m.Downed > 0 || Water(m.X, m.Z) < 0.5f * q.Need)) Set(h, Chase.Flee, 9); if (Struck(id, h, dt)) return;
        switch (h.Mood)
        {
            case Chase.Stalk: { float ring = 1.6f * L + 4 * m.R; want = at + h.Turn * MathF.PI / 2 * Num.Clamp01(1 - (d - ring) / ring) + (d < 0.7f * ring ? h.Turn * 0.7f : 0); go = d > 1.5f * ring ? 1.3f * pace : 0.8f * pace; if (h.T > h.Until && d < 1.6f * ring) { h.CourseX = m.Vx; h.CourseZ = m.Vz; Set(h, Chase.Tell, q.Tell); w.Emit(EventKind.Lunge, h.X, h.Y, h.Z, L, id, m.Id); } break; }
            case Chase.Tell: want = at; bend = 4; jaws = true; if (h.T > h.Until) { h.Bit = false; float t = 0; for (int k = 0; k < 4; k++) { float ax = dx + h.CourseX * t, az = dz + h.CourseZ * t; t = MathF.Min(6, MathF.Sqrt(ax * ax + az * az) / (2 * pace)); } /* it cuts off whoever swims straight on; who turned aside at the warning is not there */ h.Heading = MathF.Atan2(dx + h.CourseX * t, dz + h.CourseZ * t); Set(h, Chase.Rush, t + 1.2f * L / (2 * pace) + 0.2f); } break;
            case Chase.Rush:
                h.Heading += Math.Clamp(Num.AngDiff(h.Heading, at), -0.06f * dt, 0.06f * dt) * (d > 0.6f * L && h.CourseX * h.CourseX + h.CourseZ * h.CourseZ < 0.04f * pace * pace ? 1 : 0); want = h.Heading; bend = 8; go = 2 * pace; jaws = !h.Bit;
                if (!h.Bit) { float jx = h.X + MathF.Sin(h.Yaw) * 0.42f * L - m.X, jz = h.Z + MathF.Cos(h.Yaw) * 0.42f * L - m.Z; if (jx * jx + jz * jz < MathF.Pow(0.55f * m.R + 0.1f * L, 2) && MathF.Abs(h.Y - m.Y) < 1.5f * m.R + 0.3f * L) { h.Bit = true; Bites++; float s = MathF.Sin(h.Yaw), c = MathF.Cos(h.Yaw); brawl.Shelled(m.Id, q.Bite, 0.2f * q.Bite * m.Mass, s, c); m.Vx *= 0.3f; m.Vz *= 0.3f; m.KnockX += s * 7 * m.R; m.KnockZ += c * 7 * m.R; if (!m.Air && m.Depth > 1.27f * m.R) m.Vy = MathF.Min(m.Vy, -1.6f * m.R); /* it is dragged along and under for a moment */ w.Emit(EventKind.Maul, m.X, m.ChestY, m.Z, L, id, m.Id); } }
                if (h.T > h.Until) { h.Passes++; Set(h, Chase.Turn, r.Range(q.CoolMin, q.CoolMax)); } break;
            case Chase.Turn: want = at + h.Turn * 0.9f; go = 0.75f * pace; bend = 0.9f; if (h.T > h.Until) { if (h.Passes > 5) Set(h, Chase.Flee, 9); else Set(h, Chase.Stalk, r.Range(1.5f, 4)); } break;
            case Chase.Flee: want = at + MathF.PI; go = 1.7f * pace; if (h.T > h.Until) { h.Live = false; return; } break;
        }
        /* not onto the beach: it turns along the shore */
        float ahead = 0.8f * L; if (Water(h.X + MathF.Sin(want) * ahead, h.Z + MathF.Cos(want) * ahead) < 0.12f * L + 0.5f) { if (h.Mood == Chase.Rush) { h.Passes++; Set(h, Chase.Turn, q.CoolMin); } want = Clear(h, want, ahead, 0.12f * L + 0.5f); bend = MathF.Max(bend, 2.5f); }
        h.Yaw += Math.Clamp(Num.AngDiff(h.Yaw, want), -bend * dt, bend * dt); h.Speed = Num.Damp(h.Speed, go, h.Mood == Chase.Rush ? 6 : 2.5f, dt); h.X += MathF.Sin(h.Yaw) * h.Speed * dt; h.Z += MathF.Cos(h.Yaw) * h.Speed * dt; h.Jaws = Num.Damp(h.Jaws, jaws ? 1 : 0, 9, dt);
        float floor = w.Island.HeightAt(h.X, h.Z) + 0.12f * L, deep = h.Mood is Chase.Rush or Chase.Tell ? m.Y + 0.5f * m.R : h.Mood == Chase.Flee ? -0.5f * L - 0.4f * L * h.T : m.Hidden ? MathF.Max(m.Y + 0.6f * m.R, floor) /* it comes down to a diver */ : -(h.Kind == Beast.OldBull ? 0.062f : h.Kind == Beast.ColossalSquid ? 0.03f : 0.07f) * L /* a whale carries its back out of the water, that is how one sees what is coming */; h.Y = Num.Damp(h.Y, MathF.Max(floor, MathF.Min(deep, (h.Kind == Beast.ColossalSquid ? -0.03f : -0.055f) * L)), h.Mood == Chase.Rush ? 4 : 1.2f, dt);
    }

    /// <summary>What a monster does to it: a bite counts by size, ray, tail, leap and waves as well. True: it is gone.</summary>
    bool Struck(int id, Hunter h, float dt)
    {
        float L = h.Length, size = SizeOf(L), s = MathF.Sin(h.Yaw), c = MathF.Cos(h.Yaw);
        foreach (var m in w.Monsters)
        {
            if (!m.Alive || brawl[m.Id] is not { } a) continue; float along = Math.Clamp((m.X - h.X) * s + (m.Z - h.Z) * c, -0.45f * L, 0.45f * L), bx = h.X + s * along - m.X, bz = h.Z + c * along - m.Z, d = MathF.Sqrt(bx * bx + bz * bz), up = MathF.Abs(h.Y - m.Y); float strong = MathF.Min(1, 9 * m.R / L);   // nine radii long is an even match
            bool bites = a.BitAt >= w.Time - 0.5f * dt /* the step of the bite and no other: it counted twice */ && d < 1.5f * m.R + 0.1f * L && up < 2.5f * m.R + 0.1f * L && (d < 0.8f * m.R || MathF.Cos(Num.AngDiff(m.Yaw, MathF.Atan2(bx, bz))) > 0.2f);
            if (bites && size <= m.MaxFood) { m.Gain(Growth.MassOf(size) * Growth.EarlyBonus(m.R)); m.Eaten++; m.Powers.Ate(FoodKind.Fish); Gone(id, h, m); return true; }
            float hurt = bites ? 0.24f * strong : 0; if (a.Sweeping && h.Hurt > 0.8f && d < 2.3f * m.R && up < 2 * m.R) hurt += 0.3f * strong; if (a.DashT > 0 && h.Hurt > 0.6f && d < m.R + 0.1f * L) hurt += 0.22f * strong;
            if (a.Beam.Lit) { float ex = a.Beam.ToX - a.Beam.X, ez = a.Beam.ToZ - a.Beam.Z, l2 = ex * ex + ez * ez + 1e-4f, t = Num.Clamp01(((h.X - a.Beam.X) * ex + (h.Z - a.Beam.Z) * ez) / l2), px = h.X - a.Beam.X - ex * t, pz = h.Z - a.Beam.Z - ez * t; if (px * px + pz * pz < MathF.Pow(a.Beam.Width + 0.25f * L, 2) && MathF.Abs(a.Beam.Y + (a.Beam.ToY - a.Beam.Y) * t - h.Y) < a.Beam.Width + 0.25f * L) hurt += 0.35f * strong * dt; }
            if (hurt > 0 && Wound(id, h, hurt, m)) return true;
        }
        for (int i = 0; i < brawl.Waves; i++) { ref readonly var q = ref brawl.WaveAt(i); float dx = h.X - q.X, dz = h.Z - q.Z; if (dx * dx + dz * dz < q.R * q.R && Wound(id, h, q.Ground ? 0.3f : 1, w.Monsters[q.By])) return true; }
        return false;
    }
    bool Wound(int id, Hunter h, float share, Monster by)
    {
        h.Health -= share; h.Hurt = 0; if (h.Health <= 0)
        {
            /* what floats up feeds whoever comes: a carcass in pieces */
            float piece = 0.35f * SizeOf(h.Length); for (int i = 0; i < 5; i++) w.Food.Add(FoodKind.Debris, h.X + r.Range(-0.4f, 0.4f) * h.Length, -0.2f * piece, h.Z + r.Range(-0.4f, 0.4f) * h.Length, 0, piece); Gone(id, h, by); return true;
        }
        if (h.Health < 0.35f && h.Mood != Chase.Flee) Set(h, Chase.Flee, 9); else if (share > 0.1f && h.Mood is Chase.Tell or Chase.Rush) { h.Passes++; Set(h, Chase.Turn, 2.5f); }   // struck on the nose it turns away
        return false;
    }
    void Gone(int id, Hunter h, Monster by) { h.Live = false; Beaten++; w.Emit(EventKind.Beaten, h.X, h.Y, h.Z, h.Length, id, by.Id); }
}
