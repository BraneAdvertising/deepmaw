using System;
using Making;

namespace Deepmaw.Core.Modes;
using Body = Making.Body;

/// <summary>EVERY NEW THING GETS ITS MOMENT. The monster notices what has just appeared and comes to it, and when they meet something happens that one can see, whatever it is: from weight, hardness, points, softness, size and life, never from the name. A thing that has shown what it can do by the other rules needs none of this. Weak things have weak effects; the line says what came of it.</summary>
public sealed partial class Maker
{
    /// <summary>For comparing in tests.</summary>
    public static bool Moments = true; public const float Notices = 62 /* metres */; Made last1;
    /// <summary>What just happened, as a short sentence for the screen.</summary>
    public string Line = ""; public float LineAt = -99; void Tells(string s) { Line = s; LineAt = World.Time; }

    void New(Made m) { if (!Moments || m.Body.Held || m.Body.On != null) return; m.Waits = true; last1 = m; if (Game.Elapsed < Game.Setup.Truce && !Shared) Game.Elapsed = Game.Setup.Truce; /* whoever makes something is heard */ }

    void Moment(float dt)
    {
        if (last1 is not { Waits: true } m) return; var b = m.Body; if (b.Gone && b.Broke) foreach (var o in Moods) if (!o.Off && !o.Trapped && o.Hunter.M.Alive && Dist(o.Hunter.M, b.Centre) < 1.1f * o.Hunter.M.R + b.Reach) { m.Waits = false; Feel(o, Effect.Crush, m, 0.36f, 0.05f); fight.Stagger(o.Hunter.M.Id, 0.9f); Tells($"{Cap(The(m))} {Verb1(m, "goes")} to pieces on it"); return; }
        if (b.Gone || b.Held || b.Age > 70) { m.Waits = false; return; } if (!Game.Open || b.Age < 0.45f) return;
        /* it has already done something by itself */ for (int i = Deeds.Count - 1; i >= 0 && Deeds[i].At >= World.Time - b.Age; i--) if (Deeds[i].Word == m.Word && Deeds[i].What is not (Effect.Draw or Effect.Watch) && Deeds[i].Power >= 0.15f) { m.Waits = false; return; }
        Mood q = null; float far = 1e9f; foreach (var o in Moods) if (!o.Off && !o.Trapped && !o.Hunter.Played && o.Hunter.M.Alive && Dist(o.Hunter.M, b.Centre) is var d && d < far) { far = d; q = o; } if (q == null) return; var h = q.Hunter; var a = h.M; if (a.Downed > 0 || q.Stuck > 0 || q.cage != null) return; float met = 0.62f * a.R + MathF.Min(b.Half.Length, 0.62f * a.R + b.Reach);
        if (!m.Seen_) { m.Seen_ = true; h.BlindTill = MathF.Max(h.BlindTill, Game.Elapsed + 1.5f); if (far < Notices) Deeds.Add(new(World.Time, a.Id, Effect.Draw, m.Word, 0.5f)); }
        /* it goes there, and follows if the thing goes on */ if (h.State != Hunt.Lured) Game.Lure(h, b.Centre.X, b.Centre.Z, 3); h.X = b.Centre.X; h.Z = b.Centre.Z; h.Until = Game.Elapsed + 3; h.Rush = 0.2f; float tall = Growth.ModelHeight * a.R; if (b.Speed.Y < -2 && b.Foot > a.Y + 0.5f * a.R) { /* it comes down on it: even a comb is felt on the nose */ if (far < 0.62f * a.R + b.Reach && b.Foot < a.Y + 1.12f * tall - 0.05f * b.Speed.Y) { m.Waits = false; q.words[m.Word] = 0; Feel(q, Effect.Crush, m, 0.34f + 0.05f * MathF.Cbrt(b.Weight), 0.05f); fight.Stagger(a.Id, 0.9f); V off = new V(b.Centre.X - a.X, 0, b.Centre.Z - a.Z).Unit; b.Speed = off * 4 + new V(0, 5, 0); b.Spin += new V(4, 1, 3); World.Emit(EventKind.Blow, b.Centre.X, b.Centre.Y, b.Centre.Z, 0.5f, a.Id, a.Id); Tells($"{Cap(The(m))} {Verb1(m, "hits")} it on the nose"); } return; }
        if (b.Foot > a.Y + 1.6f * a.R && b.Age > 1.2f && MathF.Abs(b.Speed.Y) < 3) { if (far < 0.62f * a.R + 4) Snaps(q, m); return; }
        if (far > met + 0.35f + 0.1f * a.R) return; if ((m.Close += dt) < 0.25f) return; m.Waits = false; Meets(q, m, far);
    }
    /// <summary>It hangs in the air over it: it rears up and snaps at it.</summary>
    void Snaps(Mood q, Made m) { m.Waits = false; q.Gaze = 2.2f; q.show = m; Feel(q, Effect.Watch, m, 1, 0.03f); fight.Stagger(q.Hunter.M.Id, 0.5f); m.Body.Wake(); m.Body.Speed += new V(0, 2.5f, 0); Tells($"It snaps at {The(m)}, too high"); }
    static string The(Made m) => "the " + m.Word;
    /// <summary>"The flowers hit", "the comb hits".</summary>
    static string Verb1(Made m, string v) { string w = m.Word.Split(' ')[0]; bool many = w.EndsWith('s') && !w.EndsWith("ss") && !w.EndsWith("us") && w is not "scissors" || w is "scissors" or "trousers"; return !many ? v : v == "goes" ? "go" : v[..^1]; }
    /// <summary>One line for whatever a thing has just done to it by the rules.</summary>
    static string Says(Effect e, Made m) => e switch { Effect.Crush => $"{Cap(The(m))} {Verb1(m, "hits")} it", Effect.Trip => $"It trips over {The(m)}", Effect.Slide => $"It slips on {The(m)}", Effect.Hold => $"It is stuck in {The(m)}", Effect.Fire => $"It burns itself on {The(m)}", Effect.Shock => $"{Cap(The(m))} {Verb1(m, "gives")} it a shock", Effect.Lure => $"It eats {The(m)}", Effect.Block => $"It runs into {The(m)}", Effect.Bite => $"{Cap(The(m))} {Verb1(m, "bites")} it", Effect.Sick => $"{Cap(The(m))} {Verb1(m, "makes")} it sick", Effect.Scare => $"It is afraid of {The(m)}", Effect.Push => $"{Cap(The(m))} {Verb1(m, "pushes")} it back", Effect.Watch => $"It stares at {The(m)}", _ => "" };
    void Meets(Mood q, Made m, float far)
    {
        var a = q.Hunter.M; var b = m.Body; var t = b.Thing; V way = new V(b.Centre.X - a.X, 0, b.Centre.Z - a.Z).Unit; if (way.Length < 0.5f) way = new V(MathF.Sin(a.Yaw), 0, MathF.Cos(a.Yaw)); float ton = b.Weight / (1000 * MathF.Max(0.3f, a.Mass) * 0.012f), top = b.Top - a.Y; bool heavy = ton > 1, points = Of(b).Pricks || t.Sharp > 0.15f;
        void Back(float v) { a.KnockX -= way.X * v; a.KnockZ -= way.Z * v; } void Fling(float v, float up) { b.Wake(); b.Speed = way * v + new V(0, up, 0); b.Spin += new V(way.Z, 0.4f, -way.X) * 6; m.Eaten = World.Time + 1; } void At(Effect e, float p, float cost) { q.words[m.Word] = 0; Feel(q, e, m, MathF.Max(0.32f, p) * (1 + 0.4f * q.knows[(int)e]), cost); World.Emit(EventKind.Blow, b.Centre.X, b.Centre.Y, b.Centre.Z, 0.3f + 0.3f * MathF.Cbrt(b.Weight / 100), a.Id, a.Id); }
        if (Doings.Aboard(b) > 0) Shake(q, m, way.X, way.Z);
        if (m.Sense.Lives && !heavy) { At(Effect.Bite, 0.3f + 0.1f * MathF.Cbrt(b.Weight / 10), 0.08f); fight.Stagger(a.Id, 1); Fling(7, 5); Doings.Of(b).Off = 1.2f; Tells($"It shakes {The(m)} off its leg"); }
        else if (m.Sense.Lives) { At(Effect.Block, 0.5f, 0.1f); fight.Stagger(a.Id, 1.1f); Back(5); b.Push(b.At, way * (b.Weight * 3)); Tells($"{Cap(The(m))} {Verb1(m, "stops")} it"); }
        else if (points) { At(Effect.Crush, 0.35f + 0.1f * MathF.Cbrt(b.Weight), 0.1f); fight.Stagger(a.Id, 1.1f); Back(6); World.Emit(EventKind.Hurt, a.X, a.Y + 0.3f * a.R, a.Z, a.R, a.Id, -1); Tells($"Ouch! It has trodden on {The(m)}"); }
        else if (m.Sense.Hard < 0.16f && t.Size.Length > 0.9f) { At(Effect.Hold, 0.35f, 0.08f); q.Stuck = MathF.Max(q.Stuck, 1.8f); q.at = null; b.At += (new V(a.X, a.Y + 0.9f * a.R, a.Z) + way * (0.6f * a.R) - b.Centre) * 0.6f; b.Wake(); m.Torn = 1.7f; Tells($"It is tangled up in {The(m)}"); }
        else if (heavy && top > 0.75f * a.R) { At(Effect.Block, 0.5f, 0.12f); fight.Stagger(a.Id, 1.2f); Back(6); if (Things.Strike(b, b.Nearest(new V(a.X, a.Y + a.R, a.Z), out _), 2.2e4f * a.Mass, way * (3 * b.Weight)) < 2) b.Push(b.At + new V(0, b.Half.Y, 0), way * (b.Weight * 3)); Tells($"It runs its head against {The(m)}"); }
        else if (heavy) { At(Effect.Trip, 0.5f + 0.15f * MathF.Min(2, ton), 0.16f); a.KnockX += 4 * way.X; a.KnockZ += 4 * way.Z; fight.Topple(a.Id, 0.35f, way.X, way.Z); b.Push(b.At, way * (b.Weight * 2)); Tells($"It falls over {The(m)}"); }
        else if (m.Sense.Slip > 0.12f || t.Size.Y < 0.5f * MathF.Min(t.Size.X, t.Size.Z) && m.Sense.Hard > 0.3f || (Doings.Of(b).Nature.Can & Can.Roll) != 0 || Round(t)) { At(Effect.Slide, 0.4f, 0.1f); a.KnockX += 5 * way.X; a.KnockZ += 5 * way.Z; fight.Stagger(a.Id, 1.2f); Fling(9, 3); Tells($"{Cap(The(m))} {Verb1(m, "rolls")} away under its foot"); }
        else if (m.Sense.Hard > 0.4f) { At(Effect.Trip, 0.36f, 0.09f); fight.Stagger(a.Id, 1.1f); a.KnockX += 4 * way.X; a.KnockZ += 4 * way.Z; Fling(8, 3); Tells($"It stubs its toe on {The(m)}"); }
        else { At(Effect.Watch, 0.4f, 0.03f); q.Gaze = 1.2f; q.show = m; Fling(13, 7); At(Effect.Push, 0.32f, 0.04f); fight.Stagger(a.Id, 0.5f); Tells($"It sniffs at {The(m)} and kicks it away"); }
    }
    static bool Round(Making.Thing t) { V s = t.Size; return MathF.Max(s.X, MathF.Max(s.Y, s.Z)) < 1.25f * MathF.Min(s.X, MathF.Min(s.Y, s.Z)); }
    static string Cap(string s) => char.ToUpperInvariant(s[0]) + s[1..];
    /// <summary>What it was tangled up in goes to pieces.</summary>
    void Tears(float dt) { foreach (var m in All) if (m.Torn > 0 && (m.Torn -= dt) <= 0 && !m.Body.Gone) { m.Torn = 0; if (Things.Strike(m.Body, m.Body.Centre, 1e6f, new V(0, 3 * m.Body.Weight, 0)) < 2) m.Body.Gone = true; Tells($"It tears itself out of {The(m)}"); return; } }
}
