using System;
using System.Collections.Generic;
using System.Linq;
using Making;

/// <summary>Every adjective the library knows, on an animal, a vehicle and a chair: is it seen, and does it do something? "MakeTest adjectives [list]" (docs/FEEDBACK37.md, 25). own: by shape, stuff, colour and numbers alone, as it was before core/Things/Aura.cs; now: with it.</summary>
static class AdjectiveChecks
{
    static readonly string[] on = { "cow", "car", "wooden chair" };
    static (V Size, float Weight, float[] Do, string Kind, ulong Look) Is(Thing t)
    {
        var n = Nature.Of(t); bool lives = t.Alive != null; var m = t.Draw(2); ulong h = 14695981039346656037; foreach (uint c in m.Colour) h = (h ^ c) * 1099511628211; foreach (int l in m.Look) h = (h ^ (uint)l) * 1099511628211; h = (h ^ (ulong)m.At.Count) * 1099511628211; float strong = 0; foreach (var p in t.Parts) strong += p.Joint.Strength;
        return (t.Size, t.Weight, new[] { t.Slip, t.Stick, t.Bright, t.Loud, t.Spring, t.Current, t.Sharp, t.Hard, t.Poison, t.Alight || t.Kindled ? 1 : 0, lives ? t.Danger : 0, lives ? t.Courage : 0, t.Speed, lives ? t.Strength : 0, MathF.Log(MathF.Max(1, strong)) / 3 }, $"{n.Manner} {n.Can} {n.Rein}", h);
    }
    public static (int All, int SeenOwn, int DoesOwn, int Seen, int Does, List<string> Rows) Count()
    {
        Words.Fill(); var plain = on.Select(q => Is(Words.Understand(q).Make(6))).ToArray(); var all = Words.Adjectives.ToArray(); var rows = new string[all.Length]; int a = 0, b = 0, c = 0, d = 0, n = 0;
        System.Threading.Tasks.Parallel.For(0, all.Length, i =>
        {
            bool seen = true, does = true, air = true, gives = true, known = true; for (int k = 0; k < on.Length; k++)
            {
                var f = Words.Understand(all[i] + " " + on[k]); if (f.Recipe != on[k]) { known = false; break; } var t = f.Make(6); var p = plain[k]; var q = Is(t); bool size = (q.Size - p.Size).Length > 0.12f * p.Size.Length; seen &= size || q.Look != p.Look || t.Kindled || t.Alight; does &= MathF.Abs(MathF.Log(q.Weight / p.Weight)) > 0.18f || q.Kind != p.Kind || q.Do.Zip(p.Do).Any(static z => MathF.Abs(z.First - z.Second) > 0.12f); air &= t.Airs != 0; gives &= Aura.Each(t.Airs).Any(static z => Aura.Gives(z).Says != null);
            }
            if (!known) return; System.Threading.Interlocked.Increment(ref n); if (seen) System.Threading.Interlocked.Increment(ref a); if (does) System.Threading.Interlocked.Increment(ref b); if (seen || air) System.Threading.Interlocked.Increment(ref c); if (does || gives) System.Threading.Interlocked.Increment(ref d); rows[i] = $"{all[i],-18} own {(seen ? "seen" : "-   ")} {(does ? "does" : "-   ")}  now {(seen || air ? "seen" : "-   ")} {(does || gives ? "does" : "-   ")}  {Words.Understand(all[i] + " chair").Wish.Airs}";
        }); return (n, a, b, c, d, rows.Where(static r => r != null).ToList());
    }
    public static void Run(Action<string, bool, string> check)
    {
        var r = Count(); check("every adjective is seen", r.Seen >= 0.97f * r.All, $"{r.Seen} of {r.All}, {r.SeenOwn} without what lies round it"); check("every adjective does something, but for some 50 that are a colour or a pattern", r.Does >= 0.94f * r.All, $"{r.Does} of {r.All}, {r.DoesOwn} without what lies round it"); string off = ""; foreach (Airy a in Enum.GetValues<Airy>()) if (a != 0 && (Aura.Gives(a).Says == null || !Aura.Words.Values.Any(w => (w & a) != 0))) off += " " + a; check("each quality has words and a gift", off == "", off);
        off = ""; foreach (var (q, a) in new[] { ("venomous snake", Airy.Venom), ("poison apple", Airy.Venom), ("icy chair", Airy.Cold), ("magnetic ball", Airy.Magnet), ("ghostly dog", Airy.Ghost), ("rich cat", Airy.Riches), ("sad robot", Airy.Tears) }) if ((Words.Understand(q).Make(3).Airs & a) == 0) off += " " + q; if (Words.Understand("venomous snake").Make(3).Poison < 0.5f) off += " no poison"; if ((Words.Understand("not poisonous snake").Make(3).Airs & Airy.Venom) != 0) off += " not poisonous"; if (Words.Understand("cow").Make(3).Airs != 0) off += " cow"; check("words lay the right thing about it", off == "", off);
        off = ""; foreach (var (q, w) in new[] { ("a flumpy grindle chair", "flumpy grindle"), ("a big red blorfy cow", "blorfy"), ("skibbled car", "skibbled"), ("a quombulous, icy dog", "quombulous") }) if (!Words.Understand(q).Note.Contains(w)) off += $" {q}: {Words.Understand(q).Note}"; check("an adjective that is not understood is named", off == "", off);
    }
}
