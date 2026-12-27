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

    void New(Made m) { if (!Moments || m.Body.Held || m.Body.On != null) return; m.Waits = true; last1 = m; if (!Game.Setup.Grows && Game.Elapsed < Game.Setup.Truce && !Shared) Game.Elapsed = Game.Setup.Truce; /* whoever makes something is heard */ }

    void Moment(float dt)
    {
        if (last1 is not { Waits: true } m) return; var b = m.Body; if (b.Gone && b.Broke) foreach (var o in Moods) if (!o.Off && !o.Trapped && o.Hunter.M.Alive && Dist(o.Hunter.M, b.Centre) < 1.1f * o.Hunter.M.R + b.Reach) { m.Waits = false; Feel(o, Effect.Crush, m, 0.36f, 0.05f); fight.Stagger(o.Hunter.M.Id, 0.9f); Tells($"{Cap(The(m))} {Verb1(m, "goes")} to pieces on it"); return; }
        if (b.Gone || b.Held || b.Age > 70) { m.Waits = false; return; } if (!Game.Open || b.Age < 0.45f) return;
        /* it has already done something by itself */ for (int i = Deeds.Count - 1; i >= 0 && Deeds[i].At >= World.Time - b.Age; i--) if (Deeds[i].Word == m.Word && Deeds[i].What is not (Effect.Draw or Effect.Watch) && Deeds[i].Power >= 0.15f) { m.Waits = false; return; }
        Mood q = null; float far = 1e9f; foreach (var o in Moods) if (!o.Off && !o.Trapped && !o.Hunter.Played && o.Hunter.M.Alive && Dist(o.Hunter.M, b.Centre) is var d && d < far) { far = d; q = o; } if (q == null) return; var h = q.Hunter; var a = h.M; if (a.Downed > 0 || q.Stuck > 0 || q.cage != null) return; float met = 0.62f * a.R + MathF.Min(b.Half.Length, 0.62f * a.R + b.Reach);
        if (!Notes(q, m, far)) return; if (!m.Seen_) { m.Seen_ = true; h.BlindTill = MathF.Max(h.BlindTill, Game.Elapsed + 1.5f); if (far < Notices) Deeds.Add(new(World.Time, a.Id, Effect.Draw, m.Word, 0.5f)); }
        /* it goes there, and follows if the thing goes on */ if (h.State != Hunt.Lured) Game.Lure(h, b.Centre.X, b.Centre.Z, 3); h.X = b.Centre.X; h.Z = b.Centre.Z; h.Until = Game.Elapsed + 3; h.Rush = 0.2f; float tall = Growth.ModelHeight * a.R; if (b.Speed.Y < -2 && b.Foot > a.Y + 0.5f * a.R) { if (far < 0.62f * a.R + b.Reach && b.Foot < a.Y + 1.12f * tall - 0.05f * b.Speed.Y && b.Weight < 60 * a.Mass) Meets(q, m, far); return; } /* it comes down on it; what is really heavy strikes by the older rules */
        if (b.Foot > a.Y + 1.6f * a.R && b.Age > 1.2f && MathF.Abs(b.Speed.Y) < 3) { if (far < 0.62f * a.R + 4) Snaps(q, m); return; }
        if (far > met + 0.35f + 0.1f * a.R) return; if ((m.Close += dt) < 0.25f) return; m.Waits = false; Meets(q, m, far);
    }
    /// <summary>Whether it takes any notice of a new thing: it falls on it, it is after the one who made it, or the thing is close, or large and in sight, or it rings and shines (Draw), smells (Smell). Up to version 12 every new thing in the town called it, wherever it was.</summary>
    bool Notes(Mood q, Made m, float far)
    {
        if (!Game.Setup.Grows || m.Seen_ || m.Over) return true; var a = q.Hunter.M; if (a.R < 0.8f) return false; /* a little one minds its food */ var b = m.Body; float size = MathF.Max(0.3f, b.Half.Length);
        if (far < 4 + 2 * a.R + b.Reach) return true; if (q.Hunter.State is Hunt.Chase or Hunt.Stare) return far < 9 + 3 * a.R + b.Reach; return far < MathF.Min(34, 5 * size + 2 * a.R) && !cover.Blocks(a.X, a.Y + 2 * a.R, a.Z, b.Centre.X, b.Top, b.Centre.Z);
    }
    /// <summary>It hangs in the air over it: it rears up and snaps at it.</summary>
    void Snaps(Mood q, Made m) { m.Waits = false; q.Gaze = 2.2f; q.show = m; Feel(q, Effect.Watch, m, 1, 0.03f); fight.Stagger(q.Hunter.M.Id, 0.5f); m.Body.Wake(); m.Body.Speed += new V(0, 2.5f, 0); Tells($"It snaps at {The(m)}, too high"); }
    static string The(Made m) => "the " + m.Word;
    /// <summary>"The flowers hit", "the comb hits".</summary>
    static string Verb1(Made m, string v) { string w = m.Word.Split(' ')[0]; bool many = w.EndsWith('s') && !w.EndsWith("ss") && !w.EndsWith("us") && w is not "scissors" || w is "scissors" or "trousers"; return !many ? v : v == "goes" ? "go" : v[..^1]; }
    /// <summary>One line for whatever a thing has just done to it by the rules.</summary>
    static string Says(Effect e, Made m) => e switch { Effect.Crush => $"{Cap(The(m))} {Verb1(m, "hits")} it", Effect.Trip => $"It trips over {The(m)}", Effect.Slide => $"It slips on {The(m)}", Effect.Hold => $"It is stuck in {The(m)}", Effect.Fire => $"It burns itself on {The(m)}", Effect.Shock => $"{Cap(The(m))} {Verb1(m, "gives")} it a shock", Effect.Lure => $"It eats {The(m)}", Effect.Block => $"It runs into {The(m)}", Effect.Bite => $"{Cap(The(m))} {Verb1(m, "bites")} it", Effect.Sick => $"{Cap(The(m))} {Verb1(m, "makes")} it sick", Effect.Scare => $"It is afraid of {The(m)}", Effect.Push => $"{Cap(The(m))} {Verb1(m, "pushes")} it back", Effect.Watch => $"It stares at {The(m)}", _ => "" };
    /// <summary>What it can look like when they meet. Each is a scene of its own; which ones fit follows from what the thing is (Fits), the first that has not been seen twice this night is played.</summary>
    public enum Scene_ : byte { /* over the eyes: it walks blind */ Blind, /* its snout is stuck in it */ Snout, Tangled, Rings, Dazzled, Tickled, /* it runs squealing, the monster after it */ Hunted, /* teeth in its leg, dragged along */ Clings, /* flies round its head */ Circles, Rammed, Pricked, /* carried off on wheels */ Skates, /* rolls away under the foot */ Rolls, Shatters, /* it takes it up and hurls it */ Hurled, Toe, /* comes down on it */ Collapses, HeadOn, Prods, Splashed, Falls, Nose, Kicked }
    readonly int[] played = new int[32]; public readonly System.Collections.Generic.List<Scene_> Scenes = new();
    /// <summary>Everything that would suit this thing, the most telling first.</summary>
    System.Collections.Generic.List<Scene_> Suits(Mood q, Made m, bool above)
    {
        var l = new System.Collections.Generic.List<Scene_>(); var b = m.Body; var t = b.Thing; var s = m.Sense; var tr = Of(b); var n = Doings.Of(b).Nature; float ton = b.Weight / (12 * MathF.Max(0.3f, q.Hunter.M.Mass)), len = b.Half.Length * 2, thin = MathF.Min(t.Size.X, MathF.Min(t.Size.Y, t.Size.Z)) / MathF.Max(0.01f, t.Size.Length); bool heavy = ton > 1, air = (n.Can & Can.Fly) != 0; float glass = 0, light = 0, soft = 0, line = 0, all = 1e-3f; foreach (var p in t.Parts) { all += p.Weight; string x = p.Stuff.Name; if (x is "glass" or "china" or "crystal" or "ice" or "clay") glass += p.Weight; if (x is "feather" or "plume" or "leaf" or "hair" or "paper" or "straw" or "wool") light += p.Weight; if (x is "cloth" or "wool" or "leather" or "paper" or "feather") soft += p.Weight; if (x == "rope" || p.Name.Contains("link") || p.Name.Contains("wire") || p.Name.Contains("cord") || p.Name.Contains("string")) line += p.Weight; } glass /= all; light /= all; soft /= all; line /= all;
        bool hollow = !s.Lives && (tr.Hollow || (t.Use & Making.Use.Holds) != 0) && thin > 0.22f && len < 2.2f * q.Hunter.M.R && len > 0.25f;
        if (s.Lives) { if (air && !heavy) l.Add(Scene_.Circles); if (heavy) { l.Add(Scene_.Rammed); l.Add(Scene_.Falls); } else if (s.Fierce || tr.Hunts) { l.Add(Scene_.Clings); l.Add(Scene_.Hunted); } else { l.Add(Scene_.Hunted); l.Add(Scene_.Clings); } l.Add(Scene_.Prods); l.Add(Scene_.Kicked); return l; }
        if (s.Loud > 0.25f || t.Name.Contains("bell") || t.Name.Contains("gong")) l.Add(Scene_.Rings); if (line > 0.45f && len > 0.5f) l.Add(Scene_.Tangled); if (soft > 0.4f && s.Hard < 0.35f && len > 0.8f && !heavy) { l.Add(Scene_.Blind); l.Add(Scene_.Tangled); } if (tr.Pricks || t.Sharp > 0.15f) l.Add(Scene_.Pricked); if (hollow && !heavy) l.Add(Scene_.Snout); if (s.Bright > 0.3f && !heavy) l.Add(Scene_.Dazzled); if (tr.Water > 0.4f) l.Add(Scene_.Splashed); if (glass > 0.35f) l.Add(Scene_.Shatters); if (light > 0.4f && b.Weight < 4) l.Add(Scene_.Tickled);
        if ((n.Can & Can.Roll) != 0 && !heavy) l.Add(Scene_.Skates); if (heavy) { bool tall = b.Top - q.Hunter.M.Y > 0.75f * q.Hunter.M.R; if (tall && t.Parts.Count > 12 && t.Size.Y > 2.5f) l.Add(Scene_.Collapses); if (tall) l.Add(Scene_.HeadOn); else l.Add(Scene_.Falls); l.Add(tall ? Scene_.Falls : Scene_.HeadOn); }
        else { if (Round(t)) l.Add(Scene_.Rolls); if (len > 1.5f || ton > 0.35f) l.Add(Scene_.Hurled); if (tr.Machine || t.Parts.Count > 14) l.Add(Scene_.Prods); if (thin < 0.12f && s.Hard > 0.3f && !Flat(t)) l.Add(Scene_.Rolls); if (above && s.Hard > 0.2f) l.Add(Scene_.Nose); if (s.Hard > 0.4f) l.Add(Scene_.Toe); if (s.Hard > 0.2f) { l.Add(Scene_.Rolls); l.Add(Scene_.Nose); } l.Add(Scene_.Kicked); } l.Add(Scene_.Prods); l.Add(Scene_.Hurled); return l;
    }
    void Meets(Mood q, Made m, float far)
    {
        m.Waits = false; if (q.Hunter.M.Downed > 0) return; var a = q.Hunter.M; var b = m.Body; var t = b.Thing; V way = new V(b.Centre.X - a.X, 0, b.Centre.Z - a.Z).Unit; if (way.Length < 0.5f) way = new V(MathF.Sin(a.Yaw), 0, MathF.Cos(a.Yaw)); bool above = b.Foot > a.Y + 0.8f * a.R; var l = Suits(q, m, above); if (Doings.Aboard(b) > 0) { /* not on its head or round its legs with people in it */ l.RemoveAll(static x => x is Scene_.Blind or Scene_.Snout or Scene_.Tangled or Scene_.Clings or Scene_.Circles or Scene_.Hurled or Scene_.Nose); if (l.Count == 0) l.Add(Scene_.Prods); } Scene_ s = l[0]; int best = 99; foreach (var x in l) if (Math.Min(played[(int)x], 9) / 2 < best) { best = Math.Min(played[(int)x], 9) / 2; s = x; } float worn = MathF.Pow(0.8f, played[(int)s]); played[(int)s]++; Scenes.Add(s); q.about = m;
        void Back(float v) { a.KnockX -= way.X * v; a.KnockZ -= way.Z * v; } void On(float v) => Back(-v); void Fling(float v, float up) { b.Wake(); b.Speed = way * v + new V(0, up, 0); b.Spin += new V(way.Z, 0.4f, -way.X) * 6; m.Eaten = World.Time + 1; }
        void At(Effect e, float p, float cost) { q.words[m.Word] = 0; q.knows[(int)e] = MathF.Min(q.knows[(int)e], 1); Feel(q, e, m, MathF.Max(0.32f, p * worn) * (1 + 0.4f * q.knows[(int)e]), cost * worn); World.Emit(EventKind.Blow, b.Centre.X, b.Centre.Y, b.Centre.Z, 0.3f + 0.3f * MathF.Cbrt(b.Weight / 100), a.Id, a.Id); } string it = The(m); if (Doings.Aboard(b) > 0) Shake(q, m, way.X, way.Z);
        switch (s)
        {
            case Scene_.Blind: At(Effect.Hold, 0.35f, 0.08f); Play(q, m, s, 4.2f * worn); Tells($"{Cap(it)} {Verb1(m, "falls")} over its eyes: it walks blind"); break;
            case Scene_.Snout: At(Effect.Hold, 0.35f, 0.08f); Play(q, m, s, 3.4f * worn); Tells($"It has got its snout stuck in {it}"); break;
            case Scene_.Tangled: At(Effect.Trip, 0.45f, 0.12f); On(4); fight.Topple(a.Id, 0.3f, way.X, way.Z); Play(q, m, s, 2.6f); Tells($"{Cap(it)} {Verb1(m, "winds")} round its legs and it falls"); break;
            case Scene_.Rings: At(Effect.Scare, 0.45f, 0.1f); q.flee = 2.6f * worn; q.from = b.Centre; m.Sense.Loud = MathF.Max(m.Sense.Loud, 0.8f); b.Wake(); b.Spin += new V(way.Z, 0, -way.X) * 2; fight.Stagger(a.Id, 0.4f); Tells($"{Cap(it)} {Verb1(m, "rings")} out and it backs away from the noise"); break;
            case Scene_.Dazzled: At(Effect.Watch, 0.4f, 0.05f); q.blind = 2.4f * worn; fight.Stagger(a.Id, 0.8f); Back(3); Tells($"{Cap(it)} {Verb1(m, "dazzles")} it"); break;
            case Scene_.Tickled: At(Effect.Push, 0.35f, 0.05f); fight.Stagger(a.Id, 1.3f); Back(4); Fling(15, 6); World.Emit(EventKind.Quake, a.X, a.Y, a.Z, 0.25f * a.R, a.Id, -1); Tells($"{Cap(it)} {Verb1(m, "tickles")} its nose: it sneezes"); break;
            case Scene_.Hunted: At(Effect.Watch, 0.4f, 0.02f); m.Act = s; m.ActFor = 3.6f; m.On = q; Doings.Of(b).Dread(new V(a.X, 0, a.Z), 4); b.Wake(); b.Speed = way * 5 + new V(0, 3, 0); Tells($"{Cap(it)} {Verb1(m, "runs")} for {(m.Word.EndsWith('s') ? "their lives" : "its life")} and it runs after"); break;
            case Scene_.Clings: At(Effect.Bite, 0.38f, 0.1f); Play(q, m, s, 2.6f); fight.Stagger(a.Id, 0.6f); Tells($"{Cap(it)} {Verb1(m, "hangs")} on its leg"); break;
            case Scene_.Circles: At(Effect.Watch, 0.4f, 0.05f); Play(q, m, s, 3.4f); Tells($"{Cap(it)} {Verb1(m, "flies")} round its head, it snaps at the air"); break;
            case Scene_.Rammed: At(Effect.Block, 0.55f, 0.12f); fight.Stagger(a.Id, 1.2f); Back(9); b.Wake(); b.Speed += way * -2; Tells($"{Cap(it)} {Verb1(m, "butts")} it and it staggers back"); break;
            case Scene_.Pricked: At(Effect.Crush, 0.4f, 0.1f); fight.Stagger(a.Id, 1.1f); Back(6); m.Act = s; m.ActFor = 1.6f; m.On = q; World.Emit(EventKind.Hurt, a.X, a.Y + 0.3f * a.R, a.Z, a.R, a.Id, -1); Tells($"Ouch! It has trodden on {it} and hops on one leg"); break;
            case Scene_.Skates: At(Effect.Slide, 0.45f, 0.12f); On(11); m.Eaten = World.Time + 2; b.Wake(); b.Speed = way * 10; fight.Stagger(a.Id, 1.4f); Tells($"It skates off on {it}"); break;
            case Scene_.Rolls: At(Effect.Slide, 0.42f, 0.12f); Fling(9, 2.5f); On(4); fight.Topple(a.Id, 0.3f, -way.X, -way.Z); Tells(Flat(t) ? $"It slips on {it}: down it goes" : $"{Cap(it)} {Verb1(m, "rolls")} away under its foot: down it goes"); break;
            case Scene_.Shatters: At(Effect.Crush, 0.4f, 0.1f); fight.Stagger(a.Id, 1); Back(4); if (Things.Strike(b, b.Centre, 1e6f, way * (3 * b.Weight)) < 2) b.Gone = true; Tells($"{Cap(it)} {Verb1(m, "goes")} to splinters in its paw"); break;
            case Scene_.Hurled: At(Effect.Watch, 0.36f, 0.03f); fight.Stagger(a.Id, 0.5f); { V side = new(-way.Z, 0, way.X); b.At += new V(0, MathF.Max(0, a.Y + 1.2f * a.R - b.Foot), 0); b.Wake(); b.Speed = way * 9 + side * 6 + new V(0, 11, 0); b.Spin += new V(3, 5, 2); m.Eaten = World.Time + 3; } Tells($"It picks up {it} and hurls {(m.Word.EndsWith('s') ? "them" : "it")} away"); break;
            case Scene_.Toe: At(Effect.Trip, 0.38f, 0.09f); fight.Stagger(a.Id, 1.2f); On(4); Fling(8, 3); Tells($"It stubs its toe on {it}"); break;
            case Scene_.Collapses: At(Effect.Crush, 0.6f, 0.16f); fight.Topple(a.Id, 0.6f, way.X, way.Z); if (Things.Strike(b, b.Nearest(new V(a.X, a.Y + a.R, a.Z), out _), 1e6f, way * (-2.5f * b.Weight)) < 2) b.Push(b.At + new V(0, b.Half.Y, 0), way * (-4 * b.Weight)); Tells($"It walks into {it}, and {it} {Verb1(m, "comes")} down on it"); break;
            case Scene_.HeadOn: At(Effect.Block, 0.5f, 0.12f); fight.Stagger(a.Id, 1.3f); Back(7); b.Push(b.At + new V(0, b.Half.Y, 0), way * (b.Weight * 2)); Tells($"It runs its head against {it} and sees stars"); break;
            case Scene_.Splashed: At(Effect.Slide, 0.36f, 0.06f); fight.Stagger(a.Id, 1); Back(3); World.Emit(EventKind.Splash, b.Centre.X, b.Centre.Y, b.Centre.Z, 0.5f * a.R, a.Id, -1); Tells($"It splashes about in {it}"); break;
            case Scene_.Falls: At(Effect.Trip, 0.6f, 0.16f); On(5); fight.Topple(a.Id, 0.5f, way.X, way.Z); b.Push(b.At, way * (b.Weight * 2)); Tells($"It falls flat over {it}"); break;
            case Scene_.Nose: At(Effect.Crush, 0.38f, 0.06f); fight.Stagger(a.Id, 0.9f); Fling(5, 5); Tells($"{Cap(it)} {Verb1(m, "hits")} it on the nose"); break;
            case Scene_.Prods: At(Effect.Watch, 0.4f, 0.03f); q.Gaze = 2.4f; q.show = m; b.Push(b.At + new V(0, b.Half.Y, 0), way * (0.8f * b.Weight)); Tells($"It bends down to {it} and prods {(m.Word.EndsWith('s') ? "them" : "it")}"); break;
            default: At(Effect.Push, 0.34f, 0.04f); Fling(14, 8); fight.Stagger(a.Id, 0.5f); Tells($"It kicks {it} over the roofs"); break;
        }
    }
    /// <summary>For so long the thing is where the scene wants it: over the eyes, on the snout, at the leg, round the head.</summary>
    void Play(Mood q, Made m, Scene_ s, float time) { m.Act = s; m.ActFor = m.ActLong = MathF.Max(1.2f, time); m.On = q; m.Body.Held = true; m.Body.Rests = false; if (s is Scene_.Blind) q.blind = m.ActFor; if (s is Scene_.Snout) q.blind = 0.6f * m.ActFor; }
    void Acts(float dt)
    {
        foreach (var q in Moods) { q.blind -= dt; q.flee -= dt; } foreach (var m in All)
        {
            if (m.ActFor <= 0 || m.On is not { } q) continue; var b = m.Body; var a = q.Hunter.M; m.ActFor -= dt; if (b.Gone) { m.ActFor = 0; continue; } float t = World.Time, sy = MathF.Sin(a.Yaw), cy = MathF.Cos(a.Yaw), tall = Growth.ModelHeight * a.R; V fore = new(sy, 0, cy), root = new(a.X, a.Y, a.Z); bool over = m.ActFor <= 0 || q.Off || q.Trapped;
            if (m.Act == Scene_.Hunted) { q.Hunter.X = b.Centre.X; q.Hunter.Z = b.Centre.Z; q.Hunter.Until = MathF.Max(q.Hunter.Until, Game.Elapsed + 1.5f); q.Hunter.Rush = 0.1f; if (over) { Doings.Of(b).Fear = 0; Doings.Of(b).Off = 1.5f; } continue; }
            if (m.Act == Scene_.Pricked) { if (((int)(m.ActFor * 60) % 30) == 0) { a.KnockX -= 2.4f * sy; a.KnockZ -= 2.4f * cy; World.Emit(EventKind.Land, a.X, a.Y, a.Z, 0.3f * a.R, a.Id); } continue; }
            V at; float yaw = a.Yaw; switch (m.Act) { case Scene_.Blind: at = root + fore * (0.75f * a.R) + new V(0, 0.86f * tall, 0); yaw += 0.3f * MathF.Sin(5 * t); break; case Scene_.Snout: at = root + fore * (1.15f * a.R + 0.2f * MathF.Sin(9 * t)) + new V(0, 0.7f * tall + 0.15f * MathF.Sin(13 * t), 0); break; case Scene_.Tangled: at = root + fore * (0.2f * a.R) + new V(0, 0.2f * a.R + b.Half.Y, 0); break; case Scene_.Clings: at = root + new V(cy, 0, -sy) * (0.5f * a.R) + fore * (0.2f * a.R * MathF.Sin(8 * t)) + new V(0, 0.35f * a.R + b.Half.Y + 0.12f * MathF.Sin(11 * t), 0); yaw += MathF.PI / 2 + 0.4f * MathF.Sin(9 * t); break; default: { float w = 3.2f * (m.ActLong - m.ActFor); at = root + fore * (0.5f * a.R) + new V(MathF.Sin(w), 0, MathF.Cos(w)) * (0.95f * a.R + b.Half.Length) + new V(0, tall + 0.3f * MathF.Sin(2 * w), 0); yaw = w + MathF.PI / 2; Doings.Of(b).Beat += 2 * dt; break; } }
            V mid = b.Turn.Way(b.Middle); V to = at - mid - b.At; float glide = MathF.Min(1, 12 * dt); b.Was = b.At; b.WasTurn = b.Turn; b.At += to * glide; b.Turn = Pose.To(V.Zero, yaw); b.Speed = V.Zero; b.Spin = V.Zero; if (!over) continue; if (m.Act is Scene_.Blind or Scene_.Snout) q.blind = 0; b.Held = false; b.Wake(); V off = new V(cy, 0, -sy) * 6 + fore * -3 + new V(0, 6, 0); b.Speed = off; b.Spin = new V(4, 3, 2); m.Eaten = World.Time + 2; Doings.Of(b).Off = 1; Doings.Of(b).Dread(root, 5); fight.Stagger(a.Id, 0.5f); Tells(m.Act switch { Scene_.Blind => $"It has pulled {The(m)} off its head", Scene_.Snout => $"Plop! {Cap(The(m))} {Verb1(m, "comes")} off", Scene_.Clings => $"It shakes {The(m)} off", Scene_.Tangled => $"It tears itself out of {The(m)}", _ => $"{Cap(The(m))} {Verb1(m, "flies")} off" }); if (m.Act == Scene_.Tangled && Things.Strike(b, b.Centre, 1e6f) < 2) b.Speed = off;
        }
    }
    /// <summary>It cannot see, or it runs from a noise: then nobody else drives it.</summary>
    bool Beside_(Mood q, float dt) { var a = q.Hunter.M; if (q.flee > 0) { float x = a.X - q.from.X, z = a.Z - q.from.Z, l = MathF.Sqrt(x * x + z * z) + 1e-3f; Forage.Head(a, a.X + x / l * 20, a.Z + z / l * 20); a.In.Run = true; q.Hunter.BlindTill = Game.Elapsed + 1; return true; } if (q.blind > 0) { float w = a.Yaw + 1.1f * MathF.Sin(1.7f * World.Time) + 0.5f; a.In.MoveX = 0.55f * MathF.Sin(w); a.In.MoveZ = 0.55f * MathF.Cos(w); a.In.Run = false; q.Hunter.BlindTill = Game.Elapsed + 1.2f; if (q.Hunter.State is Hunt.Chase or Hunt.Stare) Game.Forget(q.Hunter, Hunt.Feed); return true; } return false; }
    /// <summary>What it is busy with, in words for the screen, or null: "It is busy with the brick". Never a calm that is not there.</summary>
    public string Busied(Survival.Hunter h)
    {
        Mood q = null; foreach (var o in Moods) if (o.Hunter == h) q = o; if (q == null || q.Off) return null; string w = q.about is { } m ? The(m) : null; if (q.Trapped) return "It is caught"; if (q.cage != null) return "It is in the cage"; if (h.M.Downed > 0) return "It is down"; if (q.flee > 0) return "It runs from the noise"; if (q.blind > 0) return "It cannot see"; if (q.Stuck > 0) return "It is stuck"; if (q.Gaze > 0 && q.show != null) return $"It is busy with {The(q.show)}"; if (last1 is { Waits: true, Body.Gone: false } n && n.Seen_ && h.State == Hunt.Lured) return $"It is after {The(n)}"; if (w != null && World.Time - LineAt < 3.5f) return $"It is busy with {w}"; return null;
    }
    /// <summary>A sheet, a plate, a picture: two long sides and one thin one. It cannot roll.</summary>
    static bool Flat(Making.Thing t) { V s = t.Size; float a = MathF.Min(s.X, MathF.Min(s.Y, s.Z)), c = MathF.Max(s.X, MathF.Max(s.Y, s.Z)), m = s.X + s.Y + s.Z - a - c; return a < 0.3f * m && m > 0.4f * c; }
    static bool Round(Making.Thing t) { V s = t.Size; return MathF.Max(s.X, MathF.Max(s.Y, s.Z)) < 1.25f * MathF.Min(s.X, MathF.Min(s.Y, s.Z)); }
    static string Cap(string s) => char.ToUpperInvariant(s[0]) + s[1..];
    /// <summary>What it was tangled up in goes to pieces.</summary>
    void Tears(float dt) { foreach (var m in All) if (m.Torn > 0 && (m.Torn -= dt) <= 0 && !m.Body.Gone) { m.Torn = 0; if (Things.Strike(m.Body, m.Body.Centre, 1e6f, new V(0, 3 * m.Body.Weight, 0)) < 2) m.Body.Gone = true; Tells($"It tears itself out of {The(m)}"); return; } }
}
