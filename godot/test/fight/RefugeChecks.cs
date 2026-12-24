using System; using Deepmaw.Core; using Deepmaw.Core.Ai; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes;
/// <summary>A hurt rival that dives (core/Ai/Refuge.cs), run after by somebody as fast with 60 m between them, on the beach.</summary>
static class RefugeChecks
{
    /// <summary>Share of 12 seconds out of the foe's sight, and seconds under water.</summary>
    static (float hidden, float dived) Flee(uint seed, float x, float z, bool cover, float fx = 60, float fz = 3, int secs = 12)
    {
        var w = new World(seed); Populate.Town(w); var m = w.Add(new Monster(Species.Gormaul, x, z, 5)); var foe = w.Add(new Monster(Species.Deepmaw, x + fx, z + fz, 5, MathF.Atan2(-fx, -fz))); var r = new Refuge(); var s1 = new Steer(); var s2 = new Steer(); int hid = 0, down = 0; float lx = x, lz = z;
        for (int i = 0; i < 60 * secs; i++)
        {
            float dx = m.X - foe.X, dz = m.Z - foe.Z, l = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; m.In = default; if (!cover || !r.Go(w, m, foe, World.Dt)) { m.In.MoveX = dx / l; m.In.MoveZ = dz / l; m.In.Run = true; }
            /* it runs to where it last saw it */ if (!m.Unseen(foe) && !w.Town.Blocks(foe.X, foe.Y + 1.75f * foe.R, foe.Z, m.X, m.ChestY, m.Z)) { lx = m.X; lz = m.Z; } float ex = lx - foe.X, ez = lz - foe.Z, el = MathF.Sqrt(ex * ex + ez * ez) + 1e-3f; foe.In.MoveX = el < 3 ? 0 : ex / el; foe.In.MoveZ = el < 3 ? 0 : ez / el; foe.In.Run = true; s1.Bend(w, m); s2.Bend(w, foe); w.Step(); w.Events.Clear(); if (m.Unseen(foe) || w.Town.Blocks(foe.X, foe.Y + 1.75f * foe.R, foe.Z, m.X, m.ChestY, m.Z)) hid++; if (m.Hidden) down++;
        }
        return (hid / (60f * secs), down / 60f);
    }
    public static void Run(Action<string, bool, string> Check)
    {
        var I = new World(1).Island; float a = 0.4f, d = I.CoastAt(a) - 25; var sea = Flee(1, MathF.Cos(a) * d, MathF.Sin(a) * d, true, -40 * MathF.Cos(a), -40 * MathF.Sin(a), 20); var dry = Flee(1, MathF.Cos(a) * d, MathF.Sin(a) * d, false, -40 * MathF.Cos(a), -40 * MathF.Sin(a), 20); Check("cover: near the shore a hurt one dives out of sight", sea.dived > 4 && dry.dived == 0, $"{sea.dived:F1} s under water");
    }
}
