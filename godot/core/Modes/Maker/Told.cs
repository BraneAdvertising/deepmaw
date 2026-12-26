using System;
using Making;

namespace Deepmaw.Core.Modes;
using Body = Making.Body;

/// <summary>What it means to the monster and to the street when a thing does what its words told it to (core/Things/Deeds.cs): by the verb and by what the object is made of, never by a phrase.</summary>
public sealed partial class Maker
{
    public bool Dark => World.Setup.Hour is < 6 or > 20;
    readonly System.Collections.Generic.Dictionary<string, (Sense Is, Making.Thing Thing)> objects = new(StringComparer.Ordinal);
    /// <summary>The object of a deed as a thing: fire, water, bubbles, eggs. Worked out once for each word: a dragon asks four times a second what fire is, and a whole camp fire was built for every answer (10 ms).</summary>
    Sense What(string name) => What(name, out _);
    Sense What(string name, out Making.Thing thing)
    {
        thing = null; if (string.IsNullOrEmpty(name)) return default; if (objects.TryGetValue(name, out var known)) { thing = known.Thing; return known.Is; }
        var f = Meant(name == "ice" ? "block of ice" : name == "fire" ? "camp fire" : name == "current" || name == "electricity" ? "battery" : name); if (f.Recipe != null) thing = f.Make(1); objects[name] = known = (thing == null ? default : Sense.Of(thing), thing); return known.Is;
    }
    /// <summary>For the picture (game/Fx/FxDeeds.cs): every deed when it is done, with its object and what that is like.</summary>
    public Action<Done, Making.Thing, Sense> Seen; readonly System.Collections.Generic.Dictionary<string, (Making.Thing, Sense)> looks = new(StringComparer.Ordinal);
    void Shows(in Done o) { if (Seen != null) { string of = o.Deed.Object ?? ""; if (!looks.TryGetValue(of, out var k)) { var w0 = What(of, out var t0); looks[of] = k = (t0, w0); } /* made once for each word: making it costs a millisecond or more */ Seen(o, k.Item1, k.Item2); } }
    /// <summary>What a thing goes on doing by itself every second or so: another PC works out when; the others are told (core/Net/MakeNet.cs).</summary>
    static bool Steady(Verb v) => v is Verb.Blow or Verb.Shine or Verb.Sound or Verb.Give or Verb.Pour or Verb.Drop or Verb.Move; internal readonly System.Collections.Generic.List<Done> Dones = new();
    void Told()
    {
        foreach (var o in Doings.Out)
        {
            var m = Of(o.By.Id); if (m == null) continue; Shows(o); if (Shared && !Steady(o.Deed.Verb)) Dones.Add(o); float much = Math.Clamp(o.Deed.Much <= 0 ? 1 : o.Deed.Much, 0.2f, 2), size = Math.Clamp(0.5f + 0.25f * MathF.Cbrt(o.By.Weight), 0.5f, 2.2f); Mood q = null; float near = 1e9f; foreach (var x in Moods) if (!x.Off && !x.Trapped && x.Hunter.M.Alive && Dist(x.Hunter.M, o.At) is var d && d < near) { near = d; q = x; } if (q != null) near -= 0.7f * q.Hunter.M.R; bool foe = o.To == null && near < 2.8f + o.By.Reach;
            switch (o.Deed.Verb)
            {
                case Verb.Shine: m.Sense.Bright = MathF.Max(m.Sense.Bright, 0.6f * much); break;
                case Verb.Sound: m.Sense.Loud = MathF.Max(m.Sense.Loud, 0.6f * much); break;
                case Verb.Carry: if (o.To is { Gone: false, Held: false } pack) { var t = o.By.Thing; Seat(pack, o.By, new V((t.Low.X + t.High.X) * 0.5f, t.Alive != null ? t.Low.Y + 0.82f * t.Size.Y : t.High.Y, (t.Low.Z + t.High.Z) * 0.5f)); Tell(Met.Carried, o.By, pack, pack.At); } break;
                case Verb.Eat: if (o.To is { } dish && Of(dish.Id) is { } eaten && (eaten.Sense.Food > 0 || dish.Weight < 0.8f * o.By.Weight)) { if ((eaten.chewed += 1.4f) > 1 + 0.6f * MathF.Cbrt(dish.Weight)) { dish.Gone = true; Tell(Met.Eaten, o.By, dish, dish.Centre); if (o.By.Size < 1.6f) o.By.Grow(1.06f); } else dish.Grow(0.82f); } else if (foe) Feel(q, Effect.Bite, m, 0.35f * size * much, 0.2f); break;
                case Verb.Become: if (Changed(m, Verb.Become, o.Deed.Of ?? o.Deed.Object, 1)) return; break;
                case Verb.Lure: m.Sense.Bright = MathF.Max(m.Sense.Bright, 0.6f); break;
                case Verb.Move: m.Sense.Bright = MathF.Max(m.Sense.Bright, 0.6f); if (q != null && Game.Open && near < 15 && q.Gaze <= 0 && q.Stuck <= 0 && q.Hunter.M.Downed <= 0 && Fresh(q, Effect.Watch, m.Word) > 0.45f && !Blocks(o.At.X, o.At.Y + 0.4f, o.At.Z, q.Hunter.M.X, q.Hunter.M.Y + 1.4f * q.Hunter.M.R, q.Hunter.M.Z)) { q.Gaze = 5.5f * Feel(q, Effect.Watch, m, 1, 0.02f); q.show = m; } break;   /* it has never seen such a thing: it stops and looks, once */
                case Verb.Blow: { var w = What(o.Deed.Object); if (q == null || near > 7 * size) break; var a = q.Hunter.M; float dx = a.X - o.At.X, dz = a.Z - o.At.Z, l = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f, push = 1.6f * size * much * (1 - near / (7 * size)) / MathF.Max(1, 0.4f * a.R); a.KnockX += dx / l * push; a.KnockZ += dz / l * push; if (q.Struck < World.Time - 2) { if (w.Fire > 0) Feel(q, Effect.Fire, m, 0.8f * w.Fire, 0.22f); else Feel(q, Effect.Push, m, 0.2f * size, 0.08f); } break; }
                case Verb.Pour or Verb.Drop or Verb.Give: if (string.IsNullOrEmpty(o.Deed.Object) || m.gave > 5) break; { m.gave++; var f = Meant(o.Deed.Object); if (f.Recipe == null) break; var t = f.Make(Seed); if (t.Size.Length > 4) break; float yaw = 2.4f * m.gave; V at = o.At + new V(MathF.Sin(yaw), 0, MathF.Cos(yaw)) * (o.By.Reach * 0.6f + 0.4f); if (cover.Solid(at.X, at.Y, at.Z)) break; Count++; var gift = Take(Things.Put(t, at with { Y = MathF.Max(Floor(at.X, at.Y, at.Z) + 0.03f, t.Weight < 60 ? at.Y : 0) }, yaw), f.Recipe); gift.Age = f.Age; gift.Text ??= o.Deed.Object; } break;
                case Verb.Copy: if (m.gave > 2 || All.Count > 30) break; { m.gave++; V at = o.At + o.Way * (2 * o.By.Reach); if (cover.Solid(at.X, at.Y, at.Z)) break; Count++; var twin = Take(Things.Put(o.By.Thing, at with { Y = Floor(at.X, at.Y, at.Z) + 0.05f }, m.gave), m.Word); twin.gave = 9; twin.Age = m.Age; } break;
                case Verb.Hit: if (o.To != null) Things.Strike(o.To, o.At, 2000 * size); else if (foe) Feel(q, Effect.Bite, m, 0.3f * size * much, 0.24f); break;
                case Verb.Pull when o.To != null: if (!o.To.Held && !Ties.Exists(t => t.A == o.By && t.B == o.To || t.A == o.To && t.B == o.By) && (o.To.At - o.By.At).Length < 6) Bind(o.By, o.To, Plan.Line(Plan.Kind(Of(o.By.Id)?.Text), Seed)); break;
                case Verb.Push or Verb.Pull: { float sign = o.Deed.Verb == Verb.Push ? 1 : -1; if (o.To != null) o.To.Push(o.To.At, o.Way * (sign * 60 * size)); else if (foe) { var a = q.Hunter.M; a.KnockX += sign * 1.5f * size * o.Way.X; a.KnockZ += sign * 1.5f * size * o.Way.Z; Feel(q, Effect.Push, m, 0.2f * size, 0.06f); } break; }
                case Verb.Hold: if (o.To == null && foe && q.Stuck <= 0) { q.Stuck = 5 * Feel(q, Effect.Hold, m, MathF.Min(1, 0.45f * size * much), 0.2f); q.at = null; } break;
                case Verb.Throw: if (q != null && near < 26) { Body b = null; float best = 6; foreach (var x in All) if (x != m && !x.Body.Gone && !x.Body.Held && x.Body.Weight < 60 * size && !x.Sense.Lives && (x.Body.At - o.By.At).Length < best) { best = (x.Body.At - o.By.At).Length; b = x.Body; } if (b == null && m.gave < 6) { m.gave++; var ball = Making.Words.Understand("ball").Make(Seed); Count++; b = Things.Put(ball, o.By.At + new V(0, o.By.Half.Y + 0.3f, 0), 0); Take(b, "ball").gave = 9; } if (b != null) { var a = q.Hunter.M; V way = new(a.X - b.At.X, 0, a.Z - b.At.Z); b.Wake(); b.At += new V(0, 1, 0); b.Speed = way.Unit * 13 + new V(0, 3 + 0.12f * way.Length, 0); Of(b.Id).Thrown = 3; } } break;
                case Verb.Scare: if (q != null && near < 14) Feel(q, Effect.Scare, m, 0.4f * size * much, 0.16f); break;
                case Verb.Touch: { var w = What(o.Deed.Object); if (o.To != null) { if (w.Fire > 0 && Of(o.To.Id) is { } x && x.Burn <= 0 && x.Sense.Burns) { x.Burn = 15; x.Sense.Fire = 0.5f; } break; } if (!foe) break; if (w.Fire > 0) Feel(q, Effect.Fire, m, w.Fire, 0.24f); else if (w.Current > 0) Shock(q, m, w.Current); else if (w.Stick > 0.3f) q.Stuck = MathF.Max(q.Stuck, 6 * Feel(q, Effect.Hold, m, w.Stick, 0.16f)); else if (w.Slip > 0.3f) { float p = Feel(q, Effect.Slide, m, w.Slip, 0.24f); if (p > 0.4f) fight.Topple(q.Hunter.M.Id, 0.3f, o.Way.X, o.Way.Z); } else Feel(q, Effect.Push, m, 0.2f, 0.1f); break; }
                case Verb.Feed: foreach (var p in Game.People) if ((new V(p.X, p.Y, p.Z) - o.At).Length < 3) p.Stamina = 1; break; case Verb.Heal: foreach (var p in Game.People) { p.Stamina = 1; p.Winded = 0; } break;
                case Verb.Burst: if (q != null && near < 5 * size) { var a = q.Hunter.M; Feel(q, What(o.Deed.Object).Fire > 0 ? Effect.Fire : Effect.Scare, m, 0.6f * size, 0.24f); World.Emit(EventKind.Boom, o.At.X, o.At.Y, o.At.Z, 0.5f * size, -1); } break;
            }
        }
    }
    /// <summary>A thing turns into something else where it stands: the same on every computer for the same words, seed and place; no dice.</summary>
    public bool Changed(Made m, Verb what, string to, float much)
    {
        if (what is Verb.Grow or Verb.Shrink) { m.Body.Grow(much); return true; } if (what != Verb.Become || string.IsNullOrEmpty(to)) return false; var f = Meant(to); if (f.Recipe == null || f.Recipe == m.Word) return false; var b = m.Body; var t = f.Make(b.Thing.Seed); if (t.Size.Length > Largest) return false; float yaw = MathF.Atan2(b.Turn.Ahead.X, b.Turn.Ahead.Z); b.Gone = true; Take(Things.Put(t, new V(b.At.X, b.Foot + 0.03f, b.At.Z), yaw), f.Recipe).Age = f.Age; return true;
    }
}
