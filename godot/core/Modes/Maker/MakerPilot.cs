using System;
using System.Collections.Generic;
using Making;

namespace Deepmaw.Core.Modes;

/// <summary>Ways to play with the maker, for tests and balance: each sticks to its own kind of thing. Inventor takes what fits and has not been used lately; Lazy says one word again and again; Runs makes nothing.</summary>
public enum Way : byte { Dropper, Trapper, Burner, Builder, Inventor, Lazy, Runs }

/// <summary>Plays the person of the maker's mode: Runner (Survival.cs) does the walking, this one the making. It needs a moment for every word, misses a little, and sees only what stands about.</summary>
public sealed class MakerPilot
{
    readonly Maker g; readonly Way way; readonly Runner legs; readonly Rng dice; readonly string only; float wait = 3; readonly Queue<string> late = new(); readonly float skill;
    static readonly string[] Heavy = { "anvil", "safe", "piano", "boulder", "vending machine", "dumpster", "kiosk", "phone box", "letterbox" }, Ground = { "oil", "glue", "banana skin", "net", "honey", "bollard", "log", "soap", "barrier" }, Hot = { "camp fire", "battery", "torch", "generator", "crate" }, Off = { "wall", "meat", "siren", "crate", "fish", "radio", "cake", "kiosk", "street lamp" };
    public MakerPilot(Maker m, Way w, float skill, uint seed, string word = null) { g = m; way = w; only = word; this.skill = skill; legs = new Runner(m.Game, skill, seed); dice = new Rng(seed * 101 + 7); }
    public void Step(float dt)
    {
        legs.Step(dt); if (way == Way.Runs || (wait -= dt) > 0 || !g.Game.Person.Here) return; Survival.Hunter h = null; float d = 1e9f; var p = g.Game.Person; foreach (var q in g.Moods) if (!q.Off && !q.Trapped) { float e = MathF.Sqrt((q.Hunter.M.X - p.X) * (q.Hunter.M.X - p.X) + (q.Hunter.M.Z - p.Z) * (q.Hunter.M.Z - p.Z)); if (e < d) { d = e; h = q.Hunter; } }
        wait = 0.3f; if (h == null || d > 28 + 1.5f * h.M.R || !g.Game.Open) return; bool after = h.State is Hunt.Chase or Hunt.Stare, saw = !g.Blocks(p.X, p.Y + 1.6f, p.Z, h.M.X, h.M.Y + 1.6f * h.M.R, h.M.Z) || after; if (!saw && !after) return; string word = Choose(h, d, after); if (word == null) return;
        var m = h.M; float r = m.R, yaw = MathF.Atan2(m.X - p.X, m.Z - p.Z), miss = (1.1f - skill) * 1.6f, x, y, z; var t = FirstWords.Understand(word).Make(1); var s = Sense.Of(t); float ux = MathF.Sin(yaw), uz = MathF.Cos(yaw);
        if (s.Loud > 0.4f || s.Food > 0.05f && s.Stick <= 0 || way == Way.Lazy && s.Bright > 0.5f && s.Fire <= 0) { /* away to the side */ float a = yaw + (dice.Next() < 0.5f ? 1.3f : -1.3f); x = p.X + MathF.Sin(a) * 22; z = p.Z + MathF.Cos(a) * 22; y = p.Y; }
        else if (s.Slip > 0 || s.Stick > 0 || s.Fire > 0 || s.Current > 0 || t.Weight < 40 && t.Size.Y < 1.2f) { /* before its feet, on the way to the person */ float on = MathF.Min(d - 1.2f, 0.9f * r + 1.5f + 0.35f * m.SpeedNow); x = m.X - ux * on; z = m.Z - uz * on; y = p.Y; }
        else if (t.Size.X > 2.4f || !after && d > 18 && way == Way.Builder) { x = p.X + ux * MathF.Min(5, 0.4f * d); z = p.Z + uz * MathF.Min(5, 0.4f * d); y = p.Y; }
        else if (t.Size.Y < 1.1f && t.Hard > 0.3f && way == Way.Trapper) { float on = 0.9f * r + 1.5f + 0.35f * m.SpeedNow; x = m.X - ux * on; z = m.Z - uz * on; y = p.Y; }
        else { /* over its head, a little ahead of it */ float fall = MathF.Sqrt(2 * 6 / Bodies.Gravity); x = m.X + m.Vx * fall * 0.8f; z = m.Z + m.Vz * fall * 0.8f; y = m.Y + Growth.ModelHeight * r + 6; }
        x += dice.Range(-miss, miss); z += dice.Range(-miss, miss); if (g.Make(p, word, x, y, z, yaw + dice.Range(-0.4f, 0.4f), out _) != Refused.None) { wait = 0.7f; return; } late.Enqueue(word); while (late.Count > 4) late.Dequeue(); wait = Num.Lerp(3.2f, 1.6f, skill) * dice.Range(0.8f, 1.3f);
    }
    string Choose(Survival.Hunter h, float d, bool after)
    {
        if (way == Way.Lazy) return Can(only) ? only : null; string[] from = way switch { Way.Dropper => Heavy, Way.Trapper => Ground, Way.Burner => Hot, Way.Builder => Off, _ => null }; if (from == null) { float u = dice.Next(); from = after ? u < 0.45f ? Heavy : u < 0.8f ? Ground : Hot : u < 0.4f ? Off : u < 0.7f ? Ground : Heavy; }
        for (int i = 0; i < 6; i++) { string w = from[(int)(dice.Next() * from.Length) % from.Length]; if (!late.Contains(w) && Can(w)) return w; } return null; bool Can(string w) => g.Price(FirstWords.Understand(w).Make(1), w) <= g.Charge;
    }
}
