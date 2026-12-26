using System;
using System.Collections.Generic;
using Making;

namespace Deepmaw.Core.Modes;
using Body = Making.Body;

/// <summary>A scene for a film with friends (Scene.cs): what is made first carries them all; one friend is at the helm, the person the eye follows goes along, types and throws. When they are shaken off or it stands still they run, and the next word that can carry them all is taken. Everything by the rules of a match, played by simple test players.</summary>
public sealed class Rides : Scene
{
    readonly List<Person> all; Body bus; float wait, gone, still; int typed, slow; bool mine, called; public int Shaken; /* how many frames all were aboard, and how many places were taken at most */ public int Rode, Most; readonly Dictionary<int, float> steer = new(); float held;
    public Rides(Maker m, string[] words, int friends) : base(m, words) { for (int i = 0; i < friends; i++) m.Game.Join(); all = m.Game.People; }
    static bool Carries(Making.Thing t) => Making.Nature.Of(t) is { } n && n.Places.FindAll(static h => h.How != Grasp.Take).Count >= 3 && ((n.Can & (Can.Fly | Can.Roll | Can.Walk)) != 0);
    public override void Frame(Action step, out Maker.Made made)
    {
        made = null; var g = Maker.Game; var p = g.Person; var h = g.Hunters[0]; var m = h.M; if (Next == 0 && g.Open && !called) { called = true; g.Scent(); } float d = Far(p, m); int n = 4; var ride = Maker.Doings.Riding(p.No);
        if (Open)
        {
            string w = words[Next]; typed++; Text = w[..Math.Min(w.Length, Math.Max(0, typed - 3) / 2)]; Place = Spot(p, m, w); n = ++slow % 5 < 4 ? 1 : 0; if (typed > 3 + 2 * w.Length + 5)
            {
                Open = false; Text = ""; if (Maker.Make(p, w, Place.X, Place.Y, Place.Z, MathF.Atan2(p.X - m.X, p.Z - m.Z), out made) == Refused.None) { Next++; wait = 2.2f; if (made != null && Carries(made.Body.Thing)) { bus = made.Body; mine = false; still = gone = 0; } } else wait = 1;
            }
        }
        else if (Next < words.Length && (wait -= 1 / 15f) <= 0 && p.Here && !p.Air && Maker.Charge + 2 > Cost(words[Next]) && Maker.Doings.Holding(p.No) == null && m.Downed <= 0) { bool carries = Carries(Plan.Of(words[Next], Maker.Seed).Thing); if (carries ? bus == null && d < (Next == 0 ? 30 : 60) && d > 9 : ride != null && d < 24 && d > 5 && Full()) { Open = true; typed = 0; } }
        for (int i = 0; i < n; i++) { Drive(m, h); step(); } if (bus != null) { int k = Maker.Doings.Aboard(bus); Most = Math.Max(Most, k); if (k >= all.Count) Rode++; }
        Look = bus != null && ride == null ? bus.Centre : null; Shaken = 0; foreach (var q in Maker.Meetings) if (q.What == Met.Shaken) Shaken++;
    }
    bool Full() { int k = 0; foreach (var q in all) if (q.Here) k++; return bus != null && Maker.Doings.Aboard(bus) >= k; }
    static float Far(Person p, Monster m) => MathF.Sqrt((p.X - m.X) * (p.X - m.X) + (p.Z - m.Z) * (p.Z - m.Z));
    V Spot(Person p, Monster m, string w)
    {
        var t = Plan.Of(w, Maker.Seed).Thing; if (t == null || !Carries(t)) return Where(p, m, w); float ux = p.X - m.X, uz = p.Z - m.Z, l = MathF.Sqrt(ux * ux + uz * uz) + 1e-3f; ux /= l; uz /= l; float go = 1.5f + 0.5f * t.Size.Z; foreach (float turn in new[] { 0.5f, -0.5f, 1.1f, -1.1f, 0, 1.7f, -1.7f, 2.6f }) { float s = MathF.Sin(turn), c = MathF.Cos(turn), x = p.X + (ux * c + uz * s) * go, z = p.Z + (uz * c - ux * s) * go; bool free = true; for (int k = 0; k < 8 && free; k++) { float a = k * MathF.PI / 4, r = 0.5f * MathF.Min(t.Size.X, 3) + 0.4f; free = !Maker.Solid(x + r * MathF.Sin(a), p.Y + 1, z + r * MathF.Cos(a)); } if (free) return new V(x, Maker.Floor(x, p.Y + 1, z), z); } return new V(p.X + ux * go, p.Y, p.Z + uz * go);
    }
    void Drive(Monster m, Survival.Hunter h)
    {
        float dt = World.Dt; bool full = Full(); if (bus != null) { if (bus.Gone) Leave(); else if (full) { still = bus.Speed.Length < 1.2f ? still + dt : 0; if (still > 3.5f) Leave(); } else if ((gone += dt) > (Maker.Doings.Aboard(bus) == 0 ? 8 : 14)) Leave(); }
        foreach (var p in all)
        {
            p.MoveX = p.MoveZ = 0; p.WantSprint = p.WantCrouch = false; if (!p.Here || p.Down) continue; float d = Far(p, m); var r = Maker.Doings.Riding(p.No); if (r != null) { if (r.Steers) Steer(p, r, m, d, full); else Along(p, m, d, dt); continue; }
            if (bus != null && !p.Air) { var way = Maker.Doings.Of(bus).Nature.Places; V door = way.Count > 0 && way[0].How == Grasp.Enter ? bus.Stand.Place(way[0].At * bus.Size) : bus.At; float dx = door.X - p.X, dz = door.Z - p.Z, l = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; bool turn = p != all[0] || Maker.Doings.Helm(bus) != null || Next == words.Length || mine; if (turn && bus.Age > 0.7f && Maker.Offer(p, out var on, out var hold, out _) && on == bus) { p.WantUse = true; gone = 0; continue; } if (l > 0.4f) { p.MoveX = dx / l; p.MoveZ = dz / l; } p.WantSprint = l > 2; continue; }
            if (d < 26) Away(p, m.X, m.Z, d);
        }
    }
    void Leave() { bus = null; foreach (var p in all) { if (Maker.Doings.Holding(p.No) != null) Maker.Leave(p); if (Maker.Doings.Riding(p.No) != null) Maker.Leave(p); } wait = MathF.Max(wait, 0.6f); mine = true; }
    /// <summary>Hands free: looks back at it, and throws what it holds.</summary>
    void Along(Person p, Monster m, float d, float dt) { p.AimYaw = MathF.Atan2(m.X - p.X, m.Z - p.Z); p.AimPitch = 0.1f; if (Maker.Doings.Holding(p.No) == null) { if (p == all[0]) held = 0; return; } if ((held += dt) > 0.9f && d < 24) { p.WantThrow = true; held = 0; Did += "thrown "; } }
    void Steer(Person p, Rider r, Monster m, float d, bool full)
    {
        p.AimYaw = MathF.Atan2(m.X - p.X, m.Z - p.Z); if (!full && d > 7) return; var b = r.On; var na = Maker.Doings.Of(b).Nature; if ((na.Can & Can.Fly) != 0) { float a = MathF.Atan2(p.X - m.X, p.Z - m.Z) + 0.7f, far = 9, dx = m.X + far * MathF.Sin(a) - p.X, dz = m.Z + far * MathF.Cos(a) - p.Z, l = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; p.MoveX = dx / l; p.MoveZ = dz / l; p.WantSprint = p.Y < m.Y + 3.1f * m.R + 2; return; }
        /* along the street, away from it, never so far that it gives up */ float yaw = MathF.Atan2(b.Turn.Ahead.X, b.Turn.Ahead.Z), best = -1e9f, want = yaw; for (int i = -8; i < 8; i++) { float a = yaw + i * MathF.PI / 8, s = MathF.Sin(a), c = MathF.Cos(a), room = 0; for (; room < 26; room += 2) { float x = b.At.X + (room + 2) * s, z = b.At.Z + (room + 2) * c; if (Maker.Solid2(x + 1.1f * c, b.Foot + 0.8f, z - 1.1f * s) || Maker.Solid2(x - 1.1f * c, b.Foot + 0.8f, z + 1.1f * s) || Maker.World.Island.HeightAt(x, z) < 0.4f || room is > 2 and < 16 && Maker.World.Crowd?.CarAt(x, z, 1.1f) == true) break; } float mx = m.X - b.At.X, mz = m.Z - b.At.Z, ml = MathF.Sqrt(mx * mx + mz * mz) + 1e-3f, v = room - 14 * (mx * s + mz * c) / ml - 3.2f * MathF.Abs(i) * 0.6f; if (v > best) { best = v; want = a; } }
        float slow = d > 21 ? 0.3f : d > 14 ? 0.7f : 1; p.MoveX = MathF.Sin(want) * slow; p.MoveZ = MathF.Cos(want) * slow;
    }
    void Away(Person p, float mx, float mz, float d) { float yaw = MathF.Atan2(p.X - mx, p.Z - mz); foreach (float turn in new[] { 0, 0.5f, -0.5f, 1, -1, 1.6f, -1.6f }) { float a = yaw + turn, s = MathF.Sin(a), c = MathF.Cos(a); if (Maker.Blocks(p.X, p.Y + 1, p.Z, p.X + 6 * s, p.Y + 1, p.Z + 6 * c)) continue; p.MoveX = s; p.MoveZ = c; break; } p.WantSprint = d < 14 && p.Stamina > 0.1f; }
}
