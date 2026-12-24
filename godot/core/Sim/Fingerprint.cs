using System;

namespace Deepmaw.Core;

/// <summary>One number for the whole state of a match. Two computers that played the same steps must get the same one; if not, their sums differ and online play has to correct more.</summary>
public static class Fingerprint
{
    public static ulong Of(World w)
    {
        ulong h = 14695981039346656037; void Bits(uint v) { for (int i = 0; i < 4; i++) { h ^= v & 255; h *= 1099511628211; v >>= 8; } } void F(float v) => Bits(BitConverter.SingleToUInt32Bits(v));
        Bits((uint)w.Tick); foreach (var m in w.Monsters) { F(m.X); F(m.Y); F(m.Z); F(m.R); F(m.Yaw); Bits((uint)m.Eaten); }
        var f = w.Food; for (int i = 0; i < f.Count; i++) { Bits(f.Alive[i] ? 1u : 0); F(f.X[i]); F(f.Z[i]); }
        return h;
    }
    /// <summary>The town with its people and cars, a hero that runs a fixed way through it. Returns the numbers after building it and after the run.</summary>
    public static (ulong start, ulong end) Run(uint seed = 7, int steps = 1800)
    {
        var w = new World(new MatchSetup { Seed = seed, StartR = 3 }); Populate.Town(w); w.Isles = new Isles(w, true); var m = w.Add(new Monster(Species.Deepmaw, 4, 60, 3, 0) { IsPlayer = true }); ulong a = Of(w);
        for (int i = 0; i < steps; i++) { m.In.MoveX = (i / 240 % 4) switch { 0 => 0, 1 => 1, 2 => 0, _ => -1 }; m.In.MoveZ = (i / 240 % 4) switch { 0 => 1, 2 => -1, _ => 0 }; w.Step(); w.Events.Clear(); } return (a, Of(w));
    }
}
