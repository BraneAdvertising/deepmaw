using System;

namespace Deepmaw.Core.Body;

/// <summary>How a monster comes on at the start of a match (web: js/entrance.js, 'stride' and 'wade'). The rules have it standing on the beach from the first step; to the eye it comes the last few lengths out of the sea or over the sand, stops there and roars.
/// Only a second body for the picture walks: nothing here touches the match. Whoever moves in earnest cuts it short.</summary>
public sealed class Entrance
{
    public const float Roars = 1.5f; readonly World w; readonly Monster real; readonly float far, dirX, dirZ, x0, z0; float t, rate = 1;
    public readonly Monster Ghost; public readonly float Walk; bool cried, cut;
    public bool Over { get; private set; }
    /// <summary>True once, when it has arrived and roars.</summary>
    public bool Cries { get; private set; }
    /// <summary>1: the camera waits before it; 0: it follows behind as always.</summary>
    public float Ahead { get; private set; } = 1;
    /// <param name="shore">how far it stands from the water, in metres</param>
    public Entrance(World world, Monster m)
    {
        w = world; real = m; x0 = m.X; z0 = m.Z; dirX = MathF.Sin(m.Yaw); dirZ = MathF.Cos(m.Yaw); float r = m.R, shore = 0; while (shore < 9 * r && w.Island.HeightAt(m.X - dirX * shore, m.Z - dirZ * shore) > 0) shore += 0.25f * r;
        float want = Math.Clamp(shore / r + 3.5f, 5, 9) * r, speed = Growth.Speed(r); Walk = Math.Clamp(1.5f * want / speed, 2.2f, 4.4f); far = MathF.Min(want, 0.9f * speed * Walk);   /* never faster than it can run: the slow steps are what makes it large */
        Ghost = new Monster(m.Species, m.X, m.Z, r, m.Yaw) { Id = m.Id, IsPlayer = m.IsPlayer, Heavy = Num.Smooth(2.5f, 9, r) }; Put(0);
    }
    void Put(float dt)
    {
        float u = Num.Clamp01(t / Walk), left = MathF.Pow(1 - u, 1.5f), v = u < 1 ? rate * far * 1.5f * MathF.Sqrt(1 - u) / Walk : 0, r = real.R; var g = Ghost; g.R = g.PrevR = r; g.X = g.PrevX = real.X - dirX * far * left; g.Z = g.PrevZ = real.Z - dirZ * far * left; g.Yaw = g.PrevYaw = u < 1 ? real.Yaw * u * u + MathF.Atan2(dirX, dirZ) * (1 - u * u) : real.Yaw;
        float ground = w.Island.HeightAt(g.X, g.Z), sea = ground < 3 ? w.Sea.Under(g.X, g.Z, r, w.Time) : 0; g.Depth = MathF.Max(0, sea - ground); g.Y = g.PrevY = MathF.Max(ground, sea - 1.25f * r); g.Vx = dirX * v; g.Vz = dirZ * v; g.SpeedNow = v; g.In.MoveX = u < 0.8f ? dirX : 0; g.In.MoveZ = u < 0.8f ? dirZ : 0; g.Air = false; if (g.StrideLength > 0) g.Stride += v * dt / g.StrideLength;
    }
    public void Step(float dt)
    {
        ref var k = ref real.In; float gone = MathF.Abs(real.X - x0) + MathF.Abs(real.Z - z0); if (!cut && (gone > 0.35f * real.R || k.Jump || k.Bite || k.Sweep || k.Breath || k.Dash || k.Stomp || real.Air || !real.Alive)) cut = true; if (cut) rate = MathF.Min(6, rate + 14 * dt);
        Cries = false; t += dt * rate; Put(dt); if (t >= Walk && !cried) { cried = true; Cries = !cut; } Ahead = 1 - Num.Smooth(Walk + 0.55f * Roars, Walk + Roars + 0.9f, t); Over = t >= Walk + Roars + 0.9f || cut && t >= Walk && Ahead <= 0;
        if (cut && t >= Walk) Over |= rate >= 6;
    }
}
