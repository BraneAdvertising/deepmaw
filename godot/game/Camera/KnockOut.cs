using System;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Godot;

namespace Deepmaw;

/// <summary>The end of a fight as the player sees and hears it: while the blow that may end it comes down, time slows a little; when it lands the world holds its breath for a moment, then the beaten body goes down slowly and heavily,
/// and with its weight on the ground time is itself again. The eye comes closer meanwhile, and what one hears sinks in pitch. Its length follows the fall the anim lane draws (Tuning.FallTime): about two seconds for every size.
/// Only the picture's time: the rules take the same steps in the same order. Never online, where time belongs to all, and only for fights of the hero.</summary>
public sealed class KnockOut
{
    /// <summary>Slowest it gets at the hit, how long that lasts, how long a small one's fall is to be seen (seconds a clock shows), health below which a blow may be the last.</summary>
    public const float Stop = 0.08f, StopFor = 0.11f, Seen = 1.7f, Slowest = 0.38f, Last = 0.1f, Tense = 0.6f;
    /// <summary>How much slower the world goes, 1 = as always; how near the eye comes, 0 to 1.</summary>
    public float Scale { get; private set; } = 1; public float Close { get; private set; }
    /// <summary>How often it happened, and how long the last one took from the hit to the ground.</summary>
    public int Times { get; private set; } public float Took { get; private set; }
    readonly int[] falls = new int[64]; World world; Fighter who; float since = -1, fall; bool heavy;

    /// <summary>A heavy hit of the hero or against it: the world stands for three to six pictures, the eye is pushed along and the ground jolts. How many so far.</summary>
    public int Stops { get; private set; } public Vector3 Punch { get; private set; } readonly int[] hits = new int[64], answers = new int[64]; float stop;
    void Hits(World w, Brawl b, Monster hero, float dt, Action<float> jolt)
    {
        stop -= dt; Punch *= MathF.Exp(-9 * dt); foreach (var m in w.Monsters)
        {
            if (b[m.Id] is not { } f || hits[m.Id & 63] == f.Hurts) continue; hits[m.Id & 63] = f.Hurts; float k = f.HurtForce; if (k < 0.3f || m != hero && f.HurtBy != hero.Id || !Near(m, hero)) continue;
            Stops++; bool answer = b.Counters[f.HurtBy & 63] != answers[f.HurtBy & 63]; answers[f.HurtBy & 63] = b.Counters[f.HurtBy & 63]; stop = answer ? 0.17f : 0.02f + 0.1f * k; /* three to seven pictures, ten for a blow into an opening: light, heavy and well placed feel different (4 to 6 before) */ jolt?.Invoke((m == hero ? 1.6f : 1.1f) * k); if (!Ui.UiSettings.LessMotion) Punch = new Vector3(f.HurtDx, -0.2f, f.HurtDz) * (m == hero ? 0.7f : 0.45f) * k * hero.R;
        }
    }
    /// <summary>Once in every picture, before the world goes on. Returns Scale.</summary>
    public float Step(World w, Monster hero, float dt, Action<float> jolt)
    {
        dt = MathF.Min(dt, 0.1f); if (w?.Match?.Brawl is not Brawl b || !hero.Alive) { Reset(); return 1; } if (world != w) { world = w; Array.Clear(falls); foreach (var m in w.Monsters) if (b[m.Id] is { } f) { falls[m.Id & 63] = f.Falls; hits[m.Id & 63] = f.Hurts; } Reset(); }
        Hits(w, b, hero, dt, jolt);
        foreach (var m in w.Monsters)
        {
            if (b[m.Id] is not { } f || falls[m.Id & 63] == f.Falls) continue; falls[m.Id & 63] = f.Falls;
            if (m.Alive && (m == hero || f.HurtBy == hero.Id && Near(m, hero))) { who = f; since = 0; fall = MathF.Max(0.2f, f.FallTime); heavy = true; Times++; }
        }
        float want = 1, close = 0, quick = 14;
        if (who != null)
        {
            since += dt; bool lies = who.Fall <= 0 || who.Down <= 0 || !who.M.Alive;
            if (lies) { if (heavy) { heavy = false; Took = since; jolt?.Invoke(1.2f * Num.Clamp01(who.M.R / hero.R)); } if (since > Took + 0.45f) who = null; close = 0.5f; quick = 7; }
            else { want = since < StopFor ? Stop : Math.Clamp(fall / Seen, Slowest, 1); close = 1; quick = since < StopFor ? 60 : 9; if (since > 4) who = null; }
        }
        else if (Decides(b, w, hero)) { want = Tense; close = 0.45f; quick = 8; }
        Scale = Num.Damp(Scale, want, quick, dt); if (want == 1 && Scale > 0.985f) Scale = 1; if (Ui.UiSettings.LessMotion) close = 0; Close = Num.Damp(Close, close, close > Close ? 5 : 2.2f, dt); if (Close < 0.004f) Close = 0; Pitch(); return stop > 0 && who == null ? MathF.Min(Scale, 0.05f) : Scale;
    }
    /// <summary>A blow of the hero, or against it, is about to land on somebody who has next to nothing left.</summary>
    static bool Decides(Brawl b, World w, Monster hero)
    {
        foreach (var m in w.Monsters)
        {
            if (!m.Alive || b[m.Id] is not { } a || a.Victim < 0 || a.Attack is Attack.None or Attack.Seize || m != hero && a.Victim != hero.Id || b[a.Victim] is not { } v || v.Down > 0 || v.Safe > 0 || v.Health > Last || !v.M.Alive || m.R < 0.6f * v.M.R) continue;
            if (a.Phase == Phase.Reach && a.T > a.Contact - 0.3f && Near(m, v.M) || a.Phase == Phase.Hold && !a.Torn && a.T > (Tuning.TearAt - 0.3f) * a.Hold) return true;
        }
        return false;
    }
    static bool Near(Monster a, Monster b) { float x = a.X - b.X, z = a.Z - b.Z, r = 7 * MathF.Max(a.R, b.R); return x * x + z * z < r * r; }
    float heard = 1;
    void Pitch() { float p = 1 - 0.38f * (1 - Scale); if (MathF.Abs(p - heard) < 0.004f && !(p == 1 && heard != 1)) return; heard = p; AudioServer.PlaybackSpeedScale = p; }
    /// <summary>The game stands still or is left: the menus sound as always.</summary>
    public void Hush() { heard = 1; AudioServer.PlaybackSpeedScale = 1; }
    public void Reset() { stop = 0; Punch = Vector3.Zero; who = null; since = -1; Scale = 1; Close = 0; Pitch(); }
}
