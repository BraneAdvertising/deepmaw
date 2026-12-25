using System;

namespace Deepmaw.Core.Play;

/// <summary>A player who steers only roughly: sees what lies before it, walks towards it, aims up to 35 degrees off and reacts after 0.4 s. It never bites, dashes or runs. The same pilot plays the web version in tools/test/clumsy.js: only so can meals a minute be compared.</summary>
public sealed class ClumsyPilot
{
    readonly Monster m; readonly int[] near = new int[8192]; readonly float[] old = new float[25]; readonly Rng rnd; int prey = -1, at, bad = -1; float think, roll, err, dir, tried; readonly float x0, z0;
    /// <summary>What it goes for (number in Food), or -1.</summary>
    public int Prey => prey;
    public ClumsyPilot(Monster hero, uint seed) { m = hero; rnd = new Rng(seed * 7919 + 3); dir = m.Yaw; x0 = m.X; z0 = m.Z; Array.Fill(old, dir); }
    public void Step(World w)
    {
        const float dt = World.Dt; var F = w.Food; m.In = default; if ((roll -= dt) <= 0) { roll = 0.7f; err = rnd.Range(-1, 1) * 35 * MathF.PI / 180; }
        if ((think -= dt) <= 0)
        {
            think = 0.4f; tried += 0.4f; if (prey >= 0 && (!F.Alive[prey] || F.Hidden[prey])) prey = -1; if (prey >= 0 && tried > 8) { bad = prey; prey = -1; }
            if (prey < 0)
            {
                float best = 0; tried = 0; int n = F.Near(m.X, m.Z, 25 + 22 * m.R, near); for (int k = 0; k < n; k++)
                {
                    int e = near[k]; float s = F.Size[e]; if (e == bad || F.Want(e) > m.MaxFood || s < 0.12f * m.R || MathF.Abs(F.Y[e] - m.Y) > 2 * m.R + 1) continue; float dx = F.X[e] - m.X, dz = F.Z[e] - m.Z, d = MathF.Sqrt(dx * dx + dz * dz);
                    if (d > 3 * m.R && MathF.Abs(Num.AngDiff(m.Yaw, MathF.Atan2(dx, dz))) > 1.2f) continue; float v = s / (d + 2 * m.R) * rnd.Range(0.5f, 1); if (v > best) { best = v; prey = e; }
                }
            }
            if (prey >= 0) dir = MathF.Atan2(F.X[prey] - m.X, F.Z[prey] - m.Z); else { dir += rnd.Range(-0.8f, 0.8f); if ((m.X - x0) * (m.X - x0) + (m.Z - z0) * (m.Z - z0) > 120 * 120) dir = MathF.Atan2(x0 - m.X, z0 - m.Z); }
        }
        old[at] = dir; at = (at + 1) % old.Length; float a = old[at] + err; m.In.MoveX = MathF.Sin(a); m.In.MoveZ = MathF.Cos(a); m.In.AimYaw = a;
    }
}
