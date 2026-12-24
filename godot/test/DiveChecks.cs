using System; using System.IO; using Deepmaw.Core; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>Diving (core/Monster/Monster.Dive.cs) far out at sea, on the real island: down, to the bed, up again, out in a leap, and who sees it.</summary>
static class DiveChecks
{
    static (World w, Monster m) At(float r, float off) { var w = new World(5); const float th = 4; /* the shelf: at 1 lies the trench, 490 m deep */ float d = w.Island.CoastAt(th) + off; var m = w.Add(new Monster(Species.Deepmaw, MathF.Cos(th) * d, MathF.Sin(th) * d, r, MathF.PI / 2 - th)); for (int i = 0; i < 120; i++) One(w, m); return (w, m); }
    static void One(World w, Monster m) { m.Step(w, World.Dt); w.Events.Clear(); }

    public static void Run()
    {
        foreach (float r in new[] { 0.4f, 1.4f, 8, 40 })
        {
            float off = r < 5 ? 260 : r < 20 ? 420 : 2600; var (w, m) = At(r, off); float up0 = m.Y, bed = 9e9f, most = 0, jump = 0; bool shown = m.Hidden, hid = false; int t = 0; float y = m.Y;
            void Go() { One(w, m); bed = MathF.Min(bed, (m.Y - w.Island.HeightAt(m.X, m.Z)) / m.R); most = MathF.Max(most, m.Sunk / m.R); jump = MathF.Max(jump, MathF.Abs(m.Y - y) / m.R * 60); y = m.Y; hid |= m.Hidden; }
            m.In.Down = true; for (t = 0; t < 60 * 60 && !(m.Vy == 0 && t > 60); t++) Go(); float down = t / 60f; bool still = m.Y - w.Island.HeightAt(m.X, m.Z) < 0.05f * m.R;
            m.In.Down = false; float left = 0; for (t = 0; t < 60 * 90 && m.Sunk > 0; t++) Go(); left = t / 60f; for (int i = 0; i < 30; i++) Go();
            Check($"dive: R {r} goes down to the bed, never into it, and rises by itself", !shown && hid && still && bed > -0.01f && m.Sunk < 0.3f * m.R && !m.Air && !m.Hidden, $"{most:F1} R under in {down:F1} s, up in {left:F1} s, over the bed {bed:F2}, fastest {jump:F1} R/s");
            float plain = 0, high = 0; m.In.Jump = true; Go(); m.In.Jump = false; float top = m.Y; for (t = 0; t < 600 && (m.Air || t < 5); t++) { Go(); plain = MathF.Max(plain, (m.Y - up0) / m.R); }
            for (int i = 0; i < 240; i++) Go(); m.In.Down = true; for (t = 0; t < 60 * 20 && m.Sunk < 3 * m.R; t++) Go(); m.In.Down = false; m.In.Jump = true; for (t = 0; t < 60 * 20 && !m.Air; t++) Go(); m.In.Jump = false; for (t = 0; t < 900 && m.Air; t++) { Go(); high = MathF.Max(high, (m.Y - up0) / m.R); } for (int i = 0; i < 400; i++) Go();
            Check($"dive: R {r} leaps higher out of the deep than off the surface, and floats again", high > 1.25f * plain && high < 6 && !m.Air && m.Sunk < 0.3f * m.R, $"{plain:F2} R and {high:F2} R");
        }
        {   // who sees it; the wave; bites across the depth
            var (w, m) = At(8, 420); m.In.Down = true; for (int i = 0; i < 600 && !m.Hidden; i++) One(w, m); Check("dive: hidden from afar, seen close by", m.Hidden && m.Unseen(m.X + 200, m.Z, 32) && !m.Unseen(m.X + 30, m.Z, 32), $"{m.Sunk / m.R:F2} R under");
            var (w2, a) = At(8, 420); var b = w2.Add(new Monster(Species.Skritch, a.X + 20, a.Z, 8)); for (int i = 0; i < 60; i++) { b.Step(w2, World.Dt); One(w2, a); } a.In.Down = true; for (int i = 0; i < 1200 && a.Sunk < 25; i++) One(w2, a); a.In.Down = false; a.In.Jump = true; for (int i = 0; i < 1200 && !a.Air; i++) One(w2, a); a.In.Jump = false; float push = 0; for (int i = 0; i < 900 && push == 0; i++) { One(w2, a); push = MathF.Abs(b.KnockX) + MathF.Abs(b.KnockZ); }
            Check("dive: whoever crashes back into the sea shoves its neighbour", push > 4, $"{push:F1} m/s");
        }
        {   // the same keys, the same way
            float A() { var (w, m) = At(8, 420); for (int i = 0; i < 900; i++) { m.In.Down = i % 400 < 200; m.In.Jump = i % 400 > 300; m.In.MoveZ = 1; One(w, m); } return m.Y * 7 + m.X + m.Z; } float p = A(), q = A(); Check("dive: the same keys give the same way", p == q, $"{p} {q}");
        }
    }
}
