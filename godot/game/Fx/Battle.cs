using System;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Godot;

namespace Deepmaw;

/// <summary>Everything at once, always the same way: for the self-test and for pictures (Main: --battle, with --mode=free). A hero of 14 on the boulevard sweeps the ray of level 3 over the houses, army and soldiers are there, houses burn;
/// the Atomic Breath comes four seconds after the start and every twelve seconds after that. The rules play as always, only the hero is led and does not tire.</summary>
public static class Battle
{
    /// <summary>Seconds played before the picture opens: until then the army has come.</summary>
    public const float Before = 26;
    public static void Lead(Main main)
    {
        float start = -1; main.Drive = () =>
        {
            var p = main.Player; if (main.World.Match?.Brawl is not Brawl b || b[p.Id] is not { } f) return; if (start < 0 && !main.Loading && main.World.Time > Before) start = main.World.Time; float t = start < 0 ? -1 : main.World.Time - start;
            p.Powers.SetLevel(Power.Ray, 3); p.Powers.SetLevel(Power.Atomic, 3); f.Health = MathF.Max(f.Health, 0.9f); f.Heat = 1; f.HeatLock = 0; p.In = default; bool atomic = t >= 0 && (t + 8) % 12 < 4 && (f.Charge >= 0 || (t + 8) % 12 < 0.1f);
            p.In.AimYaw = atomic ? 0 : 0.75f * MathF.Sin(main.World.Time * 0.6f); p.In.AimPitch = atomic ? -0.10f : 0.05f; if (atomic) p.In.Atomic = f.Charge < 0; else p.In.Breath = true;
        };
    }
}
