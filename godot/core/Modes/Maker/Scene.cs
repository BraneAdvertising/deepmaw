using System;
using System.Collections.Generic;
using Making;

namespace Deepmaw.Core.Modes;

/// <summary>One scene without a cut for a film: the person holds its ground, backs away and runs only when it must, and says its words one after the other as soon as the monster is near enough. The same in a test without pictures and in the film, so a good night can be looked for beforehand.
/// Everything is by the rules of a match; only the words and when to say them are given. A frame is a fifteenth of a second; while a word is being typed time runs at a fifth.</summary>
public sealed class Scene
{
    public readonly Maker Maker; readonly string[] words; public int Next { get; private set; } public string Text { get; private set; } = ""; public bool Open { get; private set; } public V Place { get; private set; } int typed, slow; bool called; float rest; readonly float near;
    public Scene(Maker m, string[] words, float near = 26) { Maker = m; this.words = words; this.near = near; }
    /// <summary>One frame: calls step for each step of the world (none to four). made: what has just appeared.</summary>
    public void Frame(Action step, out Maker.Made made)
    {
        made = null; if (Next == 0 && !Open && Maker.Game.Open && !called) { called = true; Maker.Game.Scent(); } var p = Maker.Game.Person; var h = Maker.Game.Hunters[0]; var m = h.M; float d = MathF.Sqrt((m.X - p.X) * (m.X - p.X) + (m.Z - p.Z) * (m.Z - p.Z)); int n = 4;
        if (Open)
        {
            string w = words[Next]; typed++; Text = w[..Math.Min(w.Length, Math.Max(0, typed - 3) / 2)]; Place = Where(p, m, w); n = ++slow % 5 < 4 ? 1 : 0; if (typed > 3 + 2 * w.Length + 5) { Open = false; Text = ""; if (Maker.Make(p, w, Place.X, Place.Y, Place.Z, MathF.Atan2(m.X - p.X, m.Z - p.Z), out made) == Refused.None) Next++; rest = 1.1f; }
        }
        else if (Next < words.Length && (rest -= 1 / 15f) <= 0 && Maker.Charge + 2 > Cost(words[Next]) && p.Here && m.Downed <= 0 && d < near && h.State is Hunt.Chase or Hunt.Stare or Hunt.Search or Hunt.Lured && (d < 8 || !Maker.Blocks(p.X, p.Y + 1.6f, p.Z, m.X, m.Y + 1.6f * m.R, m.Z))) { Open = true; typed = 0; }
        for (int i = 0; i < n; i++) { Legs(p, m, d); step(); }
    }
    float Cost(string word) { var f = Maker.Meant(word); return Maker.Price(f.Make(Maker.Seed), f.Recipe); }
    /// <summary>Away from it, straight if there is room: so it comes over what lies between.</summary>
    void Legs(Person p, Monster m, float d)
    {
        p.MoveX = p.MoveZ = 0; p.WantSprint = p.WantCrouch = false; if (d > 13 && !(d < 17 && m.SpeedNow > 6) || m.Downed > 0 && d > 6) return; float yaw = MathF.Atan2(p.X - m.X, p.Z - m.Z); foreach (float turn in Turns) { float a = yaw + turn, s = MathF.Sin(a), c = MathF.Cos(a); if (Maker.Blocks(p.X, p.Y + 1, p.Z, p.X + 7 * s, p.Y + 1, p.Z + 7 * c) || Maker.Solid(p.X + 1.5f * s, p.Y + 1, p.Z + 1.5f * c)) continue; p.MoveX = s; p.MoveZ = c; break; } p.WantSprint = d < 11 && p.Stamina > 0.1f; if (d < 1.5f * m.R + 2) p.WantDive = true;
    } static readonly float[] Turns = { 0, 0.4f, -0.4f, 0.9f, -0.9f, 1.5f, -1.5f };
    V Where(Person p, Monster m, string word)
    {
        var s = Sense.Of(Maker.Meant(word).Make(Maker.Seed)); float dx = m.X - p.X, dz = m.Z - p.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; if (s.Lives || s.Flies) { float on = MathF.Min(0.45f * d, 9); return new(p.X + dx / d * on, p.Y, p.Z + dz / d * on); } return Maker.Aimed(p, new V(p.X, p.Y + 1.7f, p.Z), new V(dx, m.Y + 1.1f * m.R - p.Y - 1.7f, dz), s, out _);
    }
}
