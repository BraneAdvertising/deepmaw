using System;
using System.Collections.Generic;
using Making;

namespace Deepmaw.Core.Modes;

/// <summary>One scene without a cut for a film: the person holds its ground, backs away and runs only when it must, and says its words one after the other as soon as the monster is near enough. The same in a test without pictures and in the film, so a good night can be looked for beforehand.
/// Everything is by the rules of a match; only the words and when to say them are given. A frame is a fifteenth of a second; while a word is being typed time runs at a fifth.</summary>
public class Scene
{
    public readonly Maker Maker; protected readonly string[] words; public int Next { get; protected set; } public string Text { get; protected set; } = ""; public bool Open { get; protected set; } public V Place { get; protected set; } /* where the eye should look, or null: at the monster */ public V? Look { get; protected set; } Maker.Made mount; bool got; float since; /* what she did with it */ public string Did { get; protected set; } = ""; int typed, slow; bool called; float rest; readonly float near;
    public Scene(Maker m, string[] words, float near = 26) { Maker = m; this.words = words; this.near = near; }
    /// <summary>One frame: calls step for each step of the world (none to four). made: what has just appeared.</summary>
    public virtual void Frame(Action step, out Maker.Made made)
    {
        made = null; if (Next == 0 && !Open && Maker.Game.Open && !called) { called = true; Maker.Game.Scent(); } var p = Maker.Game.Person; var h = Maker.Game.Hunters[0]; var m = h.M; float d = MathF.Sqrt((m.X - p.X) * (m.X - p.X) + (m.Z - p.Z) * (m.Z - p.Z)); int n = 4;
        if (Open)
        {
            string w = words[Next]; typed++; Text = w[..Math.Min(w.Length, Math.Max(0, typed - 3) / 2)]; Place = Where(p, m, w); n = ++slow % 5 < 4 ? 1 : 0; if (typed > 3 + 2 * w.Length + 5) { Open = false; Text = ""; if (Maker.Make(p, w, Place.X, Place.Y, Place.Z, MathF.Atan2(m.X - p.X, m.Z - p.Z), out made) == Refused.None) Next++; rest = 1.1f; if (made != null && (Maker.Doings.Of(made.Body).Nature is { } nat) && ((nat.Can & Can.Fly) != 0 && !made.Sense.Lives || nat.Steered && nat.Manner == Manner.Waits || made.Body.Weight <= Making.Nature.Hands && !made.Sense.Low && !made.Sense.Lives)) { mount = made; since = 0; got = false; } }
        }
        else if (mount != null) { } else if (Next < words.Length && (rest -= 1 / 15f) <= 0 && !Maker.Busy && Maker.Charge + 2 > Cost(words[Next]) && p.Here && m.Downed <= 0 && d < near && h.State is Hunt.Chase or Hunt.Stare or Hunt.Search or Hunt.Lured && (d < 8 || !Maker.Blocks(p.X, p.Y + 1.6f, p.Z, m.X, m.Y + 1.6f * m.R, m.Z))) { Open = true; typed = 0; }
        for (int i = 0; i < n; i++) { if (mount != null) Mount(p, m); else { Look = null; Legs(p, m, d); } step(); }
    }
    /// <summary>She goes for what she has made: runs after it, jumps, grabs on; is carried, or steers it over the monster; and gets off.</summary>
    void Mount(Person p, Monster m)
    {
        var b = mount.Body; since += World.Dt; p.MoveX = p.MoveZ = 0; p.WantSprint = p.WantCrouch = false; var r = Maker.Doings.Find(p.No); if (b.Gone || since > 30 || r == null && since > 12) { mount = null; return; } float g = Maker.World.Island.HeightAt(p.X, p.Z);
        if (r == null) { Look = b.Centre; if (got) { if (!p.Air) { mount = null; rest = 1; } return; } float dx = b.At.X - p.X, dz = b.At.Z - p.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; if (since < 0.8f) return; if (Maker.Offer(p, out var on, out _, out _) && on == b && (b.Foot > p.Y + 1.6f || Maker.Doings.Of(b).Nature.Steered || (Maker.Doings.Of(b).Nature.Can & Can.Fly) == 0)) { p.WantUse = true; got = true; Did += Maker.Meant(mount.Word).Recipe + " "; since = 12.01f; return; } if (d > 0.5f) { p.MoveX = dx / d; p.MoveZ = dz / d; p.WantSprint = d > 3; } if (d < 2.2f && b.Foot > p.Y + 1.9f && !p.Air) p.WantJump = true; return; }
        Look = null; float t = since - 12; if (r.Hold.How == Grasp.Take && Maker.OnBack(p) == b) { /* what is worn: a few steps, then up; when it is down again it stays on */ if (t > 9 || (Maker.Doings.Of(b).Nature.Can & Can.Fly) == 0 && t > 3) { mount = null; rest = 2; return; } float ex = p.X - m.X, ez = p.Z - m.Z, e = MathF.Sqrt(ex * ex + ez * ez) + 1e-3f; p.MoveX = ex / e; p.MoveZ = ez / e; if (t is > 2 and < 4) p.WantJump = true; return; } if (r.Hold.How == Grasp.Take) { p.AimYaw = MathF.Atan2(m.X - p.X, m.Z - p.Z); p.AimPitch = 0.1f; if (t > 1.2f) { p.WantThrow = true; mount = null; rest = 2; } return; } if (r.Steers) { float dx = m.X - p.X, dz = m.Z - p.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; bool past = t > 7; p.MoveX = dx / d; p.MoveZ = dz / d; if (d < 6 || past) { p.MoveX = r.On.Turn.Ahead.X; p.MoveZ = r.On.Turn.Ahead.Z; } p.WantSprint = p.Y < m.Y + 2.8f * m.R + 1.5f && !past; p.WantCrouch = past && p.Y > g + 1; if (r.Hold.How != Grasp.Wear && (past && p.Y < g + 1.6f || t > 11)) p.WantUse = true; } else { float ax = p.X - m.X, az = p.Z - m.Z; if (t > 9 && ax * ax + az * az > 49 || t > 15) p.WantUse = true; }
    }
    protected float Cost(string word) => Maker.Price(Plan.Of(word, Maker.Seed));
    /// <summary>Away from it, straight if there is room: so it comes over what lies between.</summary>
    void Legs(Person p, Monster m, float d)
    {
        p.MoveX = p.MoveZ = 0; p.WantSprint = p.WantCrouch = false; if (d > 13 && !(d < 17 && m.SpeedNow > 6) || m.Downed > 0 && d > 6) return; float yaw = MathF.Atan2(p.X - m.X, p.Z - m.Z); foreach (float turn in Turns) { float a = yaw + turn, s = MathF.Sin(a), c = MathF.Cos(a); if (Maker.Blocks(p.X, p.Y + 1, p.Z, p.X + 7 * s, p.Y + 1, p.Z + 7 * c) || Maker.Solid(p.X + 1.5f * s, p.Y + 1, p.Z + 1.5f * c)) continue; p.MoveX = s; p.MoveZ = c; break; } p.WantSprint = d < 11 && p.Stamina > 0.1f; if (d < 1.5f * m.R + 2) p.WantDive = true;
    } static readonly float[] Turns = { 0, 0.4f, -0.4f, 0.9f, -0.9f, 1.5f, -1.5f };
    protected V Where(Person p, Monster m, string word)
    {
        var t = Plan.Of(word, Maker.Seed).Thing ?? Maker.Meant(word).Make(Maker.Seed); var s = Sense.Of(t); float dx = m.X - p.X, dz = m.Z - p.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; if (s.Lives || s.Flies || (t.Deeds?.Count ?? 0) > 0 || t.Size.Length > 2.5f) { V f = Maker.Beside(p, dx / d, dz / d, MathF.Min(0.45f * d, 6)); return f with { Y = Maker.Floor(f.X, p.Y + 1, f.Z) }; } return Maker.Aimed(p, new V(p.X, p.Y + 1.7f, p.Z), new V(dx, m.Y + 1.1f * m.R - p.Y - 1.7f, dz), s, out _);
    }
}
