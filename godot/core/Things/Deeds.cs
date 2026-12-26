using System;
using System.Collections.Generic;

namespace Making;

/// <summary>Something a thing has just done to the world, because words told it to (core/Make/Deed.cs): the game says what comes of it. At: where; Way: which way it goes; To: the thing it is done to, or null.</summary>
public readonly record struct Done(Deed Deed, Body By, V At, V Way, Body To);

/// <summary>What the deeds of a phrase do in the world: one step for each Verb, never for a word or a combination. Those that move steer the thing here; those that give off, act on another or change the thing are told in Out, once at a time.</summary>
public sealed partial class Doings
{
    public readonly List<Done> Out = new(); readonly Dictionary<(int, int), float> next = new();

    static readonly Deed Wind = new(Verb.Blow, About.Foe);
    /// <summary>Is it the time for it?</summary>
    bool Now(Ongoing d, Deed w) => d.Touch > 0 && (w.Verb is Verb.Move or Verb.Sound or Verb.Shine) && (w.When is When.Touched or When.Told or When.Hurt) || w.When switch
    {
        When.Touched or When.Told => Riders.Exists(r => r.On == d.Body) || Met(d.Body), When.Near => scene.Near(d.Body, Whom.Maker, out V a, out _) && (a - d.Body.At).Length < 7 || scene.Near(d.Body, Whom.Foe, out V f, out float s) && (f - d.Body.At).Length < 9 + s, When.Hurt => d.Body.Whole < 1 || Met(d.Body), When.Night => scene.Dark, When.Day => !scene.Dark, When.Wet => scene.Water(d.Body.At.X, d.Body.At.Z) is var u && !float.IsNaN(u) && d.Body.Foot < u, When.Once => d.Body.Age < 6, When.Now_and_then => d.Body.Age % 12 < 4 /* as Dancer.Of has it */, When.After => d.Body.Age % 12 is >= 4 and < 8, When.Seen or When.Unseen => (scene.Near(d.Body, Whom.Maker, out V e, out _) && (e - d.Body.At).Length < 12) == (w.When == When.Seen), When.Meets => Close(d.Body, w.Cue), _ => true
    };
    /// <summary>Whose hour it is: told once a step, for the sound and the picture as well.</summary>
    void Hours(Ongoing d, float dt) { d.Acts = 0; if (d.Body.Thing.Deeds is not { Count: > 0 } l) return; d.Touch = Met(d.Body) || Riders.Exists(r => r.On == d.Body) ? 5 : d.Touch - dt; for (int i = 0; i < l.Count && i < 64; i++) if (Now(d, l[i])) d.Acts |= 1ul << i; }
    /// <summary>Is one of that kind near?</summary>
    bool Close(Body b, string kind) { foreach (var o in bodies.All) if (o != b && !o.Gone && !o.Piece && o.Thing.Name == kind) { V q = o.At - b.At; float r = 8 + o.Reach; if (V.Dot(q, q) < r * r) return true; } return false; }
    bool Met(Body b) { foreach (var k in bodies.Knocks) if (k.Id == b.Id && k.Speed > 1.5f && k.Other >= 0) return true; return false; }
    /// <summary>Whom or what it is about: a place, how large that is, and the thing if it is one.</summary>
    bool Target(Body b, Deed w, out V at, out float size, out Body thing)
    {
        at = default; size = 0; thing = null; switch (w.About)
        {
            case About.Maker: return scene.Near(b, Whom.Maker, out at, out size); case About.Foe: return scene.Near(b, Whom.Foe, out at, out size); case About.Itself: at = b.At; return true; case About.Sky: at = b.At + new V(0, 20, 0); return true; case About.Ground: at = b.At with { Y = b.Foot }; return true;
            case About.Other or About.Kind: { string kind = w.Whom ?? w.Object; float best = 900; foreach (var o in bodies.All) if (o != b && !o.Gone && !o.Piece && (w.About == About.Other || o.Thing.Name == kind)) { V q = o.At - b.At; float l = V.Dot(q, q); if (l < best) { best = l; thing = o; at = o.At; size = 0.5f * o.Reach; } } if (thing == null && w.About == About.Kind) /* it is called something else here: what came with it */ foreach (var o in bodies.All) if (o != b && !o.Gone && !o.Piece && MathF.Abs(o.Age - b.Age) < 0.05f && (o.At - b.At).Length < 9) { thing = o; at = o.At; size = 0.5f * o.Reach; break; } return thing != null; }
            case About.Water: return false; default: return scene.Near(b, w.Verb is Verb.Follow or Verb.Guard or Verb.Lead or Verb.Hide or Verb.Heal or Verb.Feed ? Whom.Maker : Whom.Foe, out at, out size);
        }
    }
    /// <summary>All deeds of a thing for this step. True: one of them moves it, and says how.</summary>
    bool Does(Ongoing d, float dt, out float ahead, out float turn, out float up)
    {
        ahead = turn = 0; up = 0.4f; bool dances = false; var b = d.Body; var all = b.Thing.Deeds; if ((d.Nature.Can & Can.Blow) != 0 && (all == null || !all.Exists(static w => w.Verb == Verb.Blow)) && Again(b, -1, 0.25f)) Out.Add(new(Wind, b, b.Centre, b.Turn.Ahead, null)); /* a fan blows without being told */ if (all == null || all.Count == 0) return false; bool moves = false; for (int i = 0; i < all.Count; i++)
        {
            var w = all[i]; if (!Now(d, w)) continue; float a = 0, t = 0; bool goes = false; switch (w.Verb)
            {
                case Verb.Move: if (w.About is About.Foe or About.Kind && w.Moves.Hop > 0.05f && Target(b, w, out V there, out float big, out _) && Toward(d, there, 0.2f * big, out a, out t)) { goes = true; if ((d.Nature.Can & Can.Walk) == 0) d.Nature.Can |= Can.Hop; d.After = w.About == About.Foe ? Whom.Foe : null; if (Again(b, i, 0.5f)) Out.Add(new(w, b, b.Centre, b.Turn.Ahead, null)); break; } /* it hops up to it */ dances = true; if (Again(b, i, 0.5f)) Out.Add(new(w, b, b.Centre, b.Turn.Ahead, null)); break;   /* it stays where it is and dances (core/Make/Life/Dancer.cs); all there may see it */
                case Verb.Go: a = 0.6f; t = 0.3f * MathF.Sin(0.4f * b.Age + b.Id); goes = true; break;
                case Verb.Follow or Verb.Lead or Verb.Flee or Verb.Chase or Verb.Circle or Verb.Guard or Verb.Leap or Verb.Climb or Verb.Dive:
                    if (!Target(b, w, out V to, out float size, out _)) break; if (w.Verb == Verb.Flee) { if ((to - b.At).Length > 30) break; to = b.At * 2 - to; size = 0; } else if (w.Verb == Verb.Circle) { V o = b.At - to; float r = 3.5f + size + b.Half.Z, g = MathF.Atan2(o.X, o.Z) + 0.7f; to += new V(MathF.Sin(g) * r, 0, MathF.Cos(g) * r); size = 0; } else if (w.Verb is Verb.Guard or Verb.Lead && scene.Near(b, Whom.Foe, out V foe, out _)) { V way = (foe - to) with { Y = 0 }; to += way.Unit * (w.Verb == Verb.Guard ? 3.5f : -5); size = 0; }
                    if (w.Verb == Verb.Leap) { if (Again(b, i, 1.6f) && b.Foot < ground.Floor(b.At.X, b.Foot + 0.3f, b.At.Z) + 0.15f) { V way = (to - b.At) with { Y = 0 }; b.Wake(); b.Speed = way.Unit * MathF.Min(6, 0.8f * way.Length) + new V(0, 5.5f, 0); } break; }
                    if (w.Verb == Verb.Chase || w.Verb == Verb.Guard) { d.After = w.About == About.Maker && w.Verb == Verb.Chase ? Whom.Maker : Whom.Foe; } goes = Toward(d, to, (w.Verb is Verb.Follow ? 2.5f : 0.4f) + size + b.Half.Z * (w.Verb == Verb.Guard ? 0 : 1), out a, out t); if (!goes) { moves = true; } break;   // it is there: it stays
                case Verb.Blow or Verb.Shine or Verb.Sound or Verb.Give or Verb.Pour or Verb.Drop: { float gap = w.Verb switch { Verb.Blow => 0.25f, Verb.Shine or Verb.Sound => 1, Verb.Pour => 3, _ => 2.5f }; if (Again(b, i, gap)) Out.Add(new(w, b, b.Centre, b.Turn.Ahead, null)); break; }
                case Verb.Carry: { var load = Load(b); if (load != null) { if (scene.Near(b, Whom.Maker, out V her, out _)) goes = Toward(d, her, 2 + b.Half.Z, out a, out t); if (!goes) moves = true; break; } if (!Target(b, w, out V what, out _, out Body it2) || it2 == null || it2.Held || it2.Weight > 3 * b.Weight + 30) break; if ((it2.At - b.At).Length < 0.7f + b.Half.Length + it2.Half.Length) { Out.Add(new(w, b, what, V.Up, it2)); moves = true; } else goes = Toward(d, what, 0, out a, out t); break; }
                case Verb.Pull when w.About is About.Kind or About.Other: { if (Again(b, i, 1.2f) && Target(b, w, out V cart, out _, out Body load2) && load2 != null) Out.Add(new(w, b, cart, (cart - b.At).Unit, load2)); a = 0.6f; t = 0.25f * MathF.Sin(0.3f * b.Age + b.Id); goes = true; if (scene.Near(b, Whom.Maker, out V mine, out _) && (mine - b.At).Length > 13) Toward(d, mine, 3, out a, out t); break; }
                case Verb.Eat: { if (!Target(b, w, out V meal, out float wide2, out Body dish)) break; if ((meal - b.At).Length < 0.6f + b.Half.Length + (dish?.Half.Length ?? wide2)) { moves = true; if (Again(b, i, 1.4f)) Out.Add(new(w, b, meal, (meal - b.At).Unit, dish)); } else goes = Toward(d, meal, 0.2f, out a, out t); break; }
                case Verb.Hide: { if (!scene.Near(b, Whom.Foe, out V fear, out _)) break; Body wall = null; float tall = 1e9f; foreach (var o in bodies.All) if (o != b && !o.Gone && !o.Held && o.Half.Length > 1.1f * b.Half.Length && (o.At - b.At).Length is var ol && ol < 25 && ol < tall) { tall = ol; wall = o; } V to3 = wall != null ? wall.At + ((wall.At - fear) with { Y = 0 }).Unit * (wall.Half.Length + b.Half.Length + 0.2f) : scene.Near(b, Whom.Maker, out V her2, out _) ? her2 + ((her2 - fear) with { Y = 0 }).Unit * (1 + b.Half.Length) : b.At * 2 - fear; goes = Toward(d, to3, 0.3f, out a, out t); if (!goes) moves = true; break; }
                case Verb.Sleep: moves = true; break; case Verb.Grow or Verb.Shrink: if (b.Size is > 0.3f and < 2.6f && b.Half.Length * 2 < 9) { float k = 1 + (w.Verb == Verb.Grow ? 0.16f : -0.16f) * dt; b.Grow(k); if (Again(b, i, 1)) Out.Add(new(w, b, b.Centre, V.Up, null)); } break;
                case Verb.Become: if (b.Age > 4 || w.When != When.Always) Out.Add(new(w, b, b.At, V.Up, null)); break;
                case Verb.Vanish: if (b.Age > 4 || w.When != When.Always) { Out.Add(new(w, b, b.Centre, V.Up, null)); b.Gone = true; } break; case Verb.Burst or Verb.Break or Verb.Split: if (b.Age > 4 || w.When != When.Always) { Out.Add(new(w, b, b.Centre, V.Up, null)); if (bodies.Strike(b, b.Centre, 1e6f) < 2) b.Gone = true; } break; case Verb.Copy: if (Again(b, i, 4)) Out.Add(new(w, b, b.Centre, b.Turn.Right, null)); break;
                case Verb.Hit or Verb.Push or Verb.Pull or Verb.Hold or Verb.Throw or Verb.Scare or Verb.Lure or Verb.Touch or Verb.Feed or Verb.Heal or Verb.Clean:
                    if (!Target(b, w, out V who, out float wide, out Body it)) break; { float reach = w.Verb is Verb.Scare or Verb.Lure ? 14 : 0.9f + wide + b.Half.Length; if (((who - b.At) with { Y = 0 }).Length < reach) { moves = true; if (Again(b, i, w.Verb is Verb.Pull or Verb.Push ? 0.5f : 1.6f)) Out.Add(new(w, b, who, (who - b.At).Unit, it)); } else if (w.Verb is not (Verb.Scare or Verb.Lure)) goes = Toward(d, who, 0.7f * reach, out a, out t); } break;
            }
            if (goes && !moves) { moves = true; ahead = a; turn = t; if (((V)b.At).Y < 0) up = 1; }
        }
        if (moves && ((d.Nature.Can & (Can.Fly | Can.Roll | Can.Walk)) == 0) && ((d.Nature.Can & Can.Swim) == 0 || float.IsNaN(scene.Water(b.At.X, b.At.Z)))) d.Nature.Can |= Can.Hop; return moves || dances;   // what has no feet hops
    }
    /// <summary>What it carries on its back, or null.</summary>
    public Body Load(Body b) { foreach (var o in bodies.All) if (o.On == b && !o.Gone) return o; return null; }
    internal bool Again(Body b, int i, float gap) { if (next.TryGetValue((b.Id, i), out float at) && b.Age < at) return false; next[(b.Id, i)] = b.Age + gap; return true; }
    static bool Toward(Ongoing d, V to, float near, out float a, out float t) { var b = d.Body; float dx = to.X - b.At.X, dz = to.Z - b.At.Z, yaw = (d.Nature.Can & (Can.Roll | Can.Walk)) != 0 ? MathF.Atan2(b.Turn.Ahead.X, b.Turn.Ahead.Z) : d.Yaw, off = MathF.Atan2(dx, dz) - yaw; off -= MathF.Tau * MathF.Round(off / MathF.Tau); t = Math.Clamp(2 * off, -2, 2); float far = MathF.Sqrt(dx * dx + dz * dz) - near; a = far <= 0 ? 0 : Math.Clamp(far / (0.6f * MathF.Max(1, d.Nature.Pace)), 0.15f, MathF.Abs(off) > 1 ? 0.2f : 1); return a > 0; }
}
