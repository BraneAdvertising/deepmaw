using System;
using System.Collections.Generic;
using System.Diagnostics;
using Godot;

namespace Deepmaw;

/// <summary>--keys=swim --playfor=180: the hero walks from the beach into the sea, swims out, dives to the bed again and again and at last goes down into the deep. At the end the longest pictures are printed with what was made in them. Works in the exported game.</summary>
public static class SwimLog
{
    public static readonly bool On = Main.Arg("keys") == "swim"; static readonly List<(double Ms, float At, float Deep, string What)> all = new(); static string now = ""; static double made; static int models; static long last = -1;
    /// <summary>Times a piece of work on the main thread that happens only now and then.</summary>
    public static T Do<T>(string what, Func<T> work) { if (!On) return work(); long t = Stopwatch.GetTimestamp(); var r = work(); double ms = Stopwatch.GetElapsedTime(t).TotalMilliseconds; now += $" {what} {ms:F1} ms"; made = Math.Max(made, ms); models++; return r; }
    public static void Drive(Core.Monster m, Core.World w, ChaseCamera cam)
    {
        float d = MathF.Sqrt(m.X * m.X + m.Z * m.Z) + 0.01f, off = -w.Island.Inland(m.X, m.Z), t = w.Time, out_ = off < 330 ? 1 : t > 130 ? 0.8f : 0.05f, ox = m.X / d, oz = m.Z / d; m.In.MoveX = ox * out_ + oz * (1.05f - out_); m.In.MoveZ = oz * out_ - ox * (1.05f - out_); m.In.Run = true;
        bool deep = m.Depth > 3 * m.R; m.In.Down = deep && (t > 130 || t % 26 < 15); m.In.Jump = deep && t < 130 && t % 26 is > 20 and < 23; cam.Yaw = MathF.Atan2(m.In.MoveX, m.In.MoveZ) + 0.5f * MathF.Sin(t * 0.21f);
    }
    public static void Frame(Core.Monster m, float time) { if (!On) return; long t = Stopwatch.GetTimestamp(); if (last >= 0) all.Add((Stopwatch.GetElapsedTime(last, t).TotalMilliseconds, time, m.Sunk, now)); now = ""; last = t; }
    public static void Tell()
    {
        if (!On || all.Count == 0) return; var ms = new List<double>(); foreach (var a in all) ms.Add(a.Ms); ms.Sort(); GD.Print($"SWIM {all.Count} pictures, middle {ms[ms.Count / 2]:F0} ms, 99 of 100 under {ms[ms.Count * 99 / 100]:F0} ms, longest {ms[^1]:F0} ms; {models} pieces made in play, the longest took {made:F1} ms; video memory {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576} MB");
        all.Sort((a, b) => b.Ms.CompareTo(a.Ms)); for (int i = 0; i < Math.Min(8, all.Count); i++) GD.Print($"SWIM {all[i].Ms:F0} ms at {all[i].At:F1} s, {all[i].Deep:F0} m down:{(all[i].What == "" ? " nothing made" : all[i].What)}");
        var with = all.FindAll(a => a.What != ""); foreach (var a in with) GD.Print($"SWIM made at {a.At:F1} s in a picture of {a.Ms:F0} ms:{a.What}");
    }
}
