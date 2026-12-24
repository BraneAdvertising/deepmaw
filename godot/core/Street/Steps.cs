using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>The steps and the podium before a landmark (Kinds.cs, "steps" and "podium" of the kit): people walk up and down them. Four steps, each 0.4 m deep and 0.18 high, 6.8 m wide at scale 1, the highest at the wall.</summary>
public sealed partial class Crowd
{
    readonly record struct Flight(float X, float Z, int Turn, float Half, float Deep, float High, bool Flat); Flight[][] flights = Array.Empty<Flight[]>();
    static readonly int StepsPart = Kit.Find("steps"), PodiumPart = Kit.Find("podium");
    void FindSteps()
    {
        flights = new Flight[town.Block.Length][]; for (int n = 0; n < town.InBlocks; n++)
        {
            var b = town.Buildings[n]; if (Kind.Of(b.Shape) is not { Alone: true } k) continue; int c = Town.ColAt(b.X), r = Town.RowAt(b.Z); if (town.At(c, r) == 0) continue; var l = new List<Flight>(flights[r * Town.Cols + c] ?? Array.Empty<Flight>());
            foreach (var s in k.Stands) if (s.Part == StepsPart) l.Add(new(b.X + s.X, b.Z + s.Z, s.Turn, 3.4f * s.SX, 1.6f * s.SZ, 0.72f * s.SY, false)); else if (s.Part == PodiumPart) l.Add(new(b.X + s.X, b.Z + s.Z, s.Turn, 0.5f * s.SX, 0.5f * s.SZ, s.SY, true)); if (l.Count > 0) flights[r * Town.Cols + c] = l.ToArray();
        }
    }
    /// <summary>How much higher than the ground one stands here.</summary>
    float Raised(int at, float x, float z)
    {
        if (at >= flights.Length || flights[at] is not { } l) return 0; float h = 0; foreach (var f in l)
        {
            float dx = x - f.X, dz = z - f.Z, o = f.Turn switch { 0 => dz, 1 => dx, 2 => -dz, _ => -dx }, side = MathF.Abs((f.Turn & 1) == 0 ? dx : dz); if (side > f.Half) continue; if (f.Flat) { if (MathF.Abs(o) < f.Deep) h = MathF.Max(h, f.High); } else if (o >= -0.3f && o < f.Deep) h = MathF.Max(h, f.High * (4 - MathF.Floor(MathF.Max(0, o) / f.Deep * 4)) / 4);
        }
        return h;
    }
}
