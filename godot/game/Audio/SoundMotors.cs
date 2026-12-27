using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Deepmaw.Core.Sound;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>What made things sound like by themselves, chosen by their parts and the words said about them (core/Sound/Running.cs): motors that idle, rev and drive, exhausts that pop, hum, bubbles, sizzling, ticking.</summary>
public partial class SoundView
{
    sealed class Runs_ { public Core.Sound.Running How; public float Rpm, On, Was, Pop; public float[] Next; }
    readonly Dictionary<Maker.Made, Runs_> motors = new(); const int MostMotors = 6; int running, runFrame;
    void Runs(Maker.Made m, Vector3 at, float dt)
    {
        var b = m.Body; if (!motors.TryGetValue(m, out var q)) { var how = Core.Sound.Running.Of(b.Thing, m.Text, m.Word); motors[m] = q = new Runs_ { How = how, Next = new float[how.Beats.Count] }; for (int i = 0; i < q.Next.Length; i++) q.Next[i] = now + 0.8f + 0.3f * i; if (Tally != null) GD.Print($"RUNS {m.Text ?? m.Word}: {how.Motor}{(how.Hot ? ", hot" : "")}, {string.Join(' ', how.Drones.ConvertAll(d => d.Bed))} | {string.Join(' ', how.Beats.ConvertAll(d => d.Cue))}"); }
        if (q.How.Drones.Count == 0 && q.How.Beats.Count == 0 || m.Dead) return; if (runFrame != frame) { runFrame = frame; running = 0; } if (running >= MostMotors || HeardAt(at, 1.8f).Gain < 0.03f) return; running++;
        float fast = MathF.Sqrt(b.Speed.X * b.Speed.X + b.Speed.Z * b.Speed.Z); bool ridden = false; foreach (var r in Maker.Doings.Riders) ridden |= r.On == b; if (fast > 0.5f || ridden || m.Age < 7) q.On = now + 2.5f;
        /* it is made: the starter, then it is revved up twice (a fast one), so that one hears what one asked for */ float want = Num.Clamp01(fast / q.How.Top); if (q.How.Hot && (m.Age is > 0.7f and < 1.25f || m.Age is > 1.9f and < 2.7f)) want = MathF.Max(want, 0.9f); if (ridden && fast - q.Was > 1.5f * dt) want = MathF.Min(1, want + 0.25f); q.Was = fast;
        float had = q.Rpm; q.Rpm += (want - q.Rpm) * (1 - MathF.Exp(-dt / (want > q.Rpm ? 0.16f : 0.45f))); int key = 5000 + b.Id; bool on = now < q.On;
        foreach (var d in q.How.Drones) { if (d.Drives && !on) continue; float u = d.Drives ? q.Rpm : 0; Hold(d.Bed, key, Mathf.Lerp(d.Idle, d.Full, u), at, d.Drives ? 1.8f : 1.2f, Mathf.Lerp(d.Low, d.High, u), "Near"); }
        if (q.How.Hot && q.How.Motor is Motor.Car or Motor.Small or Motor.Big && on && had > 0.45f && q.Rpm < had && want < 0.5f * had && now > q.Pop) { q.Pop = now + 0.12f + 0.25f * GD.Randf(); Given(Piece("pop"), at, 1.5f, -21, 0.7f + 0.25f * GD.Randf(), false); }   /* the gas is let go: the exhaust bangs */
        for (int i = 0; i < q.Next.Length; i++) if (now >= q.Next[i]) { var n = q.How.Beats[i]; q.Next[i] = now + n.Every * (n.Cue == "deed.tick" ? 1 : 0.7f + 0.6f * GD.Randf()); if (n.Cue == "metal.hit.small" && !on) continue; Given(Piece(n.Cue), at, 1, n.Db, n.Speed, false); }
    }
}
