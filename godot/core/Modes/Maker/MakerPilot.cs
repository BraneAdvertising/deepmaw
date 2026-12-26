using System;
using System.Collections.Generic;
using Making;

namespace Deepmaw.Core.Modes;

/// <summary>Ways to play with the maker, for tests and balance: each sticks to its own kind of thing. Inventor takes what fits and has not been used lately; Lazy says one word again and again; Runs makes nothing.</summary>
public enum Way : byte { Dropper, Trapper, Burner, Builder, /* gets away on things that fly or drive */ Flyer, /* picks up and throws */ Thrower, /* makes helpers that do something to it */ Teller, Inventor, Lazy, Runs }

/// <summary>Plays the person of the maker's mode: Runner (Survival.cs) does the walking, this one the making. It needs a moment for every word, misses a little, and sees only what stands about.</summary>
public sealed class MakerPilot
{
    readonly Maker g; readonly Person me; readonly Way way; readonly Runner legs; readonly Rng dice; readonly string only; float wait = 3; readonly Queue<string> late = new(); readonly float skill;
    static readonly string[] Up = { "ladder with wings", "domesticated winged ladder with saddle and reins", "car", "tame horse with saddle and reins", "sofa with wings" }, Light = { "brick", "ball", "frying pan", "vase", "bowling ball", "bucket" }, Helpers = { "dragon that breathes fire", "statue that scares the monster", "piano that chases the monster", "snowman that freezes the monster", "hippo that pushes the monster", "dog that guards me" };
    Maker.Made mount; float on;
    static readonly string[] Heavy = { "anvil", "safe", "piano", "boulder", "vending machine", "dumpster", "kiosk", "phone box", "letterbox" }, Ground = { "oil", "glue", "banana skin", "net", "honey", "bollard", "log", "soap", "barrier" }, Hot = { "camp fire", "battery", "torch", "generator", "crate" }, Off = { "wall", "meat", "siren", "crate", "fish", "radio", "lion", "bear", "cow" };
    public MakerPilot(Maker m, Way w, float skill, uint seed, string word = null, Person who = null) { g = m; me = who ?? m.Game.Person; way = w; only = word; this.skill = skill; legs = new Runner(m.Game, skill, seed, me); dice = new Rng(seed * 101 + 7); }
    public void Step(float dt)
    {
        legs.Step(dt); if (mount != null && Goes(dt)) return; if (way == Way.Runs || (wait -= dt) > 0 || !me.Here) return; Survival.Hunter h = null; float d = 1e9f; var p = me; foreach (var q in g.Moods) if (!q.Off && !q.Trapped) { float e = MathF.Sqrt((q.Hunter.M.X - p.X) * (q.Hunter.M.X - p.X) + (q.Hunter.M.Z - p.Z) * (q.Hunter.M.Z - p.Z)); if (e < d) { d = e; h = q.Hunter; } }
        wait = 0.3f; if (h == null || d > 28 + 1.5f * h.M.R || !g.Game.Open) return; bool after = h.State is Hunt.Chase or Hunt.Stare, saw = !g.Blocks(p.X, p.Y + 1.6f, p.Z, h.M.X, h.M.Y + 1.6f * h.M.R, h.M.Z) || after; if (!saw && !after) return; string word = Choose(h, d, after); if (word == null) return;
        var m = h.M; float r = m.R, yaw = MathF.Atan2(m.X - p.X, m.Z - p.Z), miss = (1.1f - skill) * 1.6f, x, y, z; var t = Maker.Meant(word).Make(1); var s = Sense.Of(t); if (t.Size.Length > Maker.Largest) return; float ux = MathF.Sin(yaw), uz = MathF.Cos(yaw);
        var kin = Making.Nature.Of(t); bool from2 = Array.IndexOf(Up, word) >= 0 || Array.IndexOf(Light, word) >= 0;
        if (from2) { float by = Array.IndexOf(Light, word) >= 0 ? 0.9f : 1.8f; x = p.X - ux * by; z = p.Z - uz * by; y = p.Y; miss *= 0.3f; if (by > 1) yaw += MathF.PI; /* it looks the way out */ } /* close by, on the far side of the monster */ else if ((t.Deeds?.Count ?? 0) > 0) { x = p.X + ux * MathF.Min(6, 0.4f * d); z = p.Z + uz * MathF.Min(6, 0.4f * d); y = p.Y; } else if (s.Loud > 0.4f || s.Food > 0.05f && s.Stick <= 0 || way == Way.Lazy && s.Bright > 0.5f && s.Fire <= 0) { /* away to the side */ float a = yaw + (dice.Next() < 0.5f ? 1.3f : -1.3f); x = p.X + MathF.Sin(a) * 22; z = p.Z + MathF.Cos(a) * 22; y = p.Y; }
        else if (s.Low || t.Weight < 40 && t.Size.Y < 1.2f) { /* before its feet, on the way to the person */ float on = MathF.Min(d - 1.2f, 0.9f * r + 1.5f + 0.35f * m.SpeedNow); x = m.X - ux * on; z = m.Z - uz * on; y = p.Y; }
        else if (t.Size.X > 2.4f || !after && d > 18 && way == Way.Builder) { x = p.X + ux * MathF.Min(5, 0.4f * d); z = p.Z + uz * MathF.Min(5, 0.4f * d); y = p.Y; }
        else if (t.Size.Y < 1.1f && t.Hard > 0.3f && way == Way.Trapper) { float on = 0.9f * r + 1.5f + 0.35f * m.SpeedNow; x = m.X - ux * on; z = m.Z - uz * on; y = p.Y; }
        else { /* over its head, a little ahead of it */ float fall = MathF.Sqrt(2 * 6 / Bodies.Gravity); x = m.X + m.Vx * fall * 0.8f; z = m.Z + m.Vz * fall * 0.8f; y = m.Y + Growth.ModelHeight * r + 6; }
        x += dice.Range(-miss, miss); z += dice.Range(-miss, miss); if (g.Make(p, word, x, y, z, yaw + dice.Range(-0.4f, 0.4f), out var made) != Refused.None) { wait = 0.7f; return; } if (from2) { mount = made; on = 0; } late.Enqueue(word); while (late.Count > 4) late.Dequeue(); wait = Num.Lerp(3.2f, 1.6f, skill) * dice.Range(0.8f, 1.3f);
    }
    /// <summary>Runs to what it has made for itself and uses it as anybody would: picks it up and throws it, gets on and away, hangs on until the monster is far. False: that is over.</summary>
    bool Goes(float dt)
    {
        var p = me; var b = mount.Body; on += dt; var r = g.Doings.Find(p.No); if (b.Gone || !p.Here || on > (r is { Steers: true } ? 300 : 46) || r == null && on > 6) { if (r != null) p.WantUse = true; mount = null; wait = 0.5f; return false; } Monster m = null; float far = 1e9f; foreach (var q in g.Moods) if (!q.Off && !q.Trapped) { var a = q.Hunter.M; float e = MathF.Sqrt((a.X - p.X) * (a.X - p.X) + (a.Z - p.Z) * (a.Z - p.Z)); if (e < far) { far = e; m = a; } } if (m == null) return false;
        if (r == null)
        {
            if (on > 6.5f) return false; float dx = b.At.X - p.X, dz = b.At.Z - p.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; p.MoveX = d > 0.5f ? dx / d : 0; p.MoveZ = d > 0.5f ? dz / d : 0; p.WantSprint = d > 2.5f; if (g.Offer(p, out var what, out _, out _) && what == b) { p.WantUse = true; on = 8; } else if (d < 2.2f && b.Foot > p.Y + 1.9f && !p.Air) p.WantJump = true; return true;
        }
        if (r.Hold.How == Grasp.Take) { on = MathF.Max(on, 8.3f); /* it came right into the hands */ if (g.Doings.Of(b).Nature is { Worn: true } pack) { if ((pack.Can & Can.Fly) == 0 || on > 40) { p.WantUse = true; mount = null; wait = 0.8f; return false; } if (far < 24) p.WantJump = true; return true; } if (far > 24 && on < 20) { if (on > 8.7f) on = 8.7f; return true; } p.AimYaw = MathF.Atan2(m.X - p.X, m.Z - p.Z) + dice.Range(-0.12f, 0.12f) * (1.2f - skill); p.AimPitch = 0.1f; if (on > 8.7f && far < 19) { p.WantThrow = true; mount = null; wait = 0.8f; } return true; }
        p.MoveX = (p.X - m.X) / MathF.Max(1, far); p.MoveZ = (p.Z - m.Z) / MathF.Max(1, far); p.WantSprint = p.Y < m.Y + 2.8f * m.R; if (g.Game.Rescue >= 0 && far > 20) { p.MoveX = g.Game.LandX - p.X; p.MoveZ = g.Game.LandZ - p.Z; } if ((g.Doings.Of(b).Nature.Can & Can.Fly) != 0 && r.Steers ? g.Doings.Of(b).Breath < 3 || g.Game.Rescue >= 0 && far > 14 && (p.X - g.Game.LandX) * (p.X - g.Game.LandX) + (p.Z - g.Game.LandZ) * (p.Z - g.Game.LandZ) < 40 : on > 9 && far > 38 || on > 24 && far > 18 || on > 45) { p.WantUse = true; mount = null; } return true;
    }
    string Choose(Survival.Hunter h, float d, bool after)
    {
        if (way == Way.Lazy) return Can(only) ? only : null; string[] from = way switch { Way.Dropper => Heavy, Way.Trapper => Ground, Way.Burner => Hot, Way.Builder => Off, Way.Flyer => Up, Way.Thrower => Light, Way.Teller => Helpers, _ => null }; if (from == null) { float u = dice.Next(); from = after ? u < 0.3f ? Heavy : u < 0.55f ? Ground : u < 0.65f ? Hot : u < 0.7f ? Light : u < 0.8f && d > 13 ? Up : Helpers : u < 0.3f ? Off : u < 0.55f ? Ground : u < 0.75f ? Helpers : Heavy; }
        for (int i = 0; i < 6; i++) { string w = from[(int)(dice.Next() * from.Length) % from.Length]; if (!late.Contains(w) && Can(w)) return w; } return null; bool Can(string w) => g.Price(Maker.Meant(w).Make(1), w, me) <= g.ChargeOf(me);
    }
}
