using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>
/// The fall of a large part of a house (core/City/Breaking.cs, Fall), told in four parts: cables tear and spark along the break; dust and glass stream from the mass while it turns; the push of air
/// bursts the windows along the streets; behind it the dust rolls on, round the houses and not through them, and stands for a while. Only drawn: nothing here breaks anything.
/// </summary>
public partial class Fx
{
    /// <summary>From so many rooms on a fall is told here; smaller ones have the dust of City/DustView.</summary>
    public const int Big = 60, Told = 12; /* set by the stage; the demo of the town has no Fx */ public static bool TellsFalls;
    sealed class Topple { public Fall F; public float Spark, Trail, Since = -1; public Vector3 Foot; public float Power; public int Down; public readonly List<(float When, Building B, Vector3 Way)> Glass = new(); }
    struct Roller { public float X, Z, Dx, Dz, Speed, Size, Left, Gone; public int Turns; }
    readonly List<Topple> topples = new(8); readonly HashSet<int> told = new(); readonly List<Roller> rollers = new(64); readonly int[] around = new int[256];
    static readonly Color Glint = new(0.75f, 0.9f, 1), Arc = new(0.55f, 0.8f, 1); public int Topples => topples.Count; public int Rollers => rollers.Count; public int Panes { get; private set; }
    /// <summary>The ground jumps: place, and 0 to 1.</summary>
    public Action<Vector3, float> Tremor;

    static Vector3 On(Fall f, float up, float side, float out1)   // a place on the falling mass: 0 at the hinge, 1 at its top
    {
        float s = MathF.Sin(f.Angle), c = MathF.Cos(f.Angle), h = up * f.Tall; var dir = new Vector3(f.DirX, 0, f.DirZ); var across = new Vector3(-f.DirZ, 0, f.DirX);
        return new Vector3(f.HingeX, f.HingeY - f.Drop, f.HingeZ) + dir * (s * h - c * out1 * f.Wide) + Vector3.Up * (c * h + s * out1 * f.Wide) + across * side * 0.5f * f.Wide;
    }
    void Towers(float dt)
    {
        if (town == null || w0 == null) return; Feet(dt); foreach (var f in town.Falls) if (f.Rooms.Length >= Big && !f.Only && told.Add(f.Id)) { topples.Add(new Topple { F = f }); Tremor?.Invoke(new Vector3(f.MidX, f.HingeY, f.MidZ), 0.25f); }
        for (int i = topples.Count - 1; i >= 0; i--) { var t = topples[i]; if (!t.F.Landed) Turn(t, dt); else { if (t.Since < 0) Land(t); t.Since += dt; Burst(t); if (t.Since > 6) topples.RemoveAt(i); } }
        for (int i = rollers.Count - 1; i >= 0; i--) { var r = rollers[i]; if (Roll(ref r, dt)) rollers[i] = r; else { rollers[i] = rollers[^1]; rollers.RemoveAt(rollers.Count - 1); } }
    }
    /// <summary>Masses of Told rooms and more that come down on themselves, or were broken loose by a body: as floor meets floor the air between them has to go somewhere, so dust shoots out low all round the foot for as long as it falls; slabs of the walls tip outwards and stay. The size of the clouds goes with the size of the hero: at R 100 a house is small in the picture.</summary>
    sealed class Squeezed { public Fall F; public float Next, Out, Shed; public bool Down; } readonly List<Squeezed> feet = new(48); readonly HashSet<int> known = new();
    void Feet(float dt)
    {
        gust -= dt;
        foreach (var f in town.Falls) if (f.Rooms.Length >= Told && (f.Sinks || f.Rooms.Length < Big) && known.Add(f.Id)) { feet.Add(new Squeezed { F = f }); Crack(f); }
        if ((creak -= dt) <= 0) { creak = 0.07f; for (int i = 0; i < town.StrainedCount && i < 4; i++) Creak(town.Strained(i)); }
        float hero = w0.Monsters.Count > 0 ? Math.Clamp(w0.Monsters[0].R / 25, 1, 4) : 1, stays = MathF.Sqrt(hero); for (int i = feet.Count - 1; i >= 0; i--)
        {
            var q = feet[i]; var f = q.F; float wide = 0.5f * f.Wide, low = f.HingeY - f.Drop - f.Ground, big = Math.Clamp(0.19f * f.Wide + 0.03f * f.Tall, 1.6f, 5) * hero, hard = Math.Clamp(f.Falling, 5, 22);
            if (f.Landed)
            {
                float lies = f.Sinks ? 0 : 0.5f * MathF.Sin(MathF.Min(f.Angle, 1.5f)) * f.Tall; var at = new Vector3(f.MidX + f.DirX * lies, f.Ground, f.MidZ + f.DirZ * lies); if (!q.Down) { q.Down = true; q.Out = f.Only ? 0.25f : 0.7f; if (!f.Only && f.Rooms.Length < Big) Front(at, wide, f.Rooms.Length, hero); for (int k = Many(f.Only ? 1 + f.Rooms.Length / 30 : 2 + f.Rooms.Length / 14); k > 0; k--) Slab(at, wide, f, hard); Tremor?.Invoke(at, MathF.Min(0.3f, f.Rooms.Length / 500f)); if (hero > 1.6f && f.Rooms.Length >= 20) for (int k = Many(2 + MathF.Min(7, f.Rooms.Length / 35f)); k > 0; k--) { /* a giant looks down on roofs: only what rises above them tells it of the fall */ float u = U(), size = (3.2f + 1.6f * MathF.Min(1, f.Rooms.Length / 200f)) * hero; Smoke(at + new Vector3(N() * wide, (0.3f + u) * size, N() * wide), new Vector3(N() * 3, (3 + 5 * u) * stays, N() * 3), 0.8f * size, R(1.5f, 2.3f) * size, R(4.5f, 8), Tan * R(0.8f, 1.12f), 0.85f, 0.1f, 0, U() < 0.3f ? Pic.Rough : Pic.Billow, 0.5f * u, 0.4f); } }
                if ((q.Out -= dt) < 0) { feet.RemoveAt(i); continue; }
            }
            else
            {
                if ((q.Shed -= dt) <= 0 && f.Time > f.Hold) { q.Shed = 0.08f; for (int k = Many(2 + MathF.Min(3, f.Rooms.Length / 40f)); k > 0; k--) { /* bricks and lumps come off the mass on its way down: they show how fast it falls */ float a = U() * Num.Tau; var way = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); var p = new Vector3(f.MidX, f.HingeY - f.Drop + U() * f.Tall, f.MidZ) + way * wide * R(0.8f, 1.1f); float g = Ground(p.X, p.Z); if (p.Y > g + 0.5f) Chunks.Add(p, way * R(1, 5) + Vector3.Down * 0.6f * f.Falling, R(0.25f, 0.8f) * hero, Tan * R(0.4f, 0.95f), R(6, 10), g, 0, 0, R(0.3f, 1)); } }
                if (low > 6 || f.Falling < 3 && !(f.Angle > 0.25f)) continue;   // still in the air
            }
            if ((q.Next -= dt) > 0) continue; q.Next = 0.09f / MathF.Max(0.4f, Room) * (f.Only ? 1.6f : 1) * (hero > 1.6f ? 1.5f : 1);
            for (int k = Many(f.Only ? 1.5f : 4); k > 0; k--)
            {
                float a = U() * Num.Tau, c = MathF.Cos(a), s = MathF.Sin(a), out1 = wide * R(0.75f, 1.1f); var way = new Vector3(c, 0, s); var p = new Vector3(f.MidX + c * out1, 0, f.MidZ + s * out1); p.Y = Ground(p.X, p.Z) + 0.35f * big; if (p.Y < 0.4f * big) continue;
                Smoke(p, way * R(0.5f, 1.1f) * hard * stays + Vector3.Up * R(0.3f, 1.8f) * hero, 0.8f * big, R(1.7f, 2.6f) * big, R(2.4f, 4.6f) * stays, Tan * (hero > 1.6f ? R(0.45f, 0.8f) : R(0.62f, 0.95f)), hero > 1.6f ? 0.42f : 0.75f, -0.1f, 0, U() < (hero > 1.6f ? 0.7f : 0.45f) ? Pic.Wisp : Pic.Billow, 0, 1.1f);
                if (U() < 0.5f) Chunks.Add(p, way * R(3, 10) + Vector3.Up * R(2, 8), R(0.2f, 0.7f) * hero, Tan * R(0.5f, 1), R(5, 9), Ground(p.X, p.Z), 0, 0, R(0.35f, 1));
            }
        }
    }
    /// <summary>What a giant tears open with one step or bite goes up as a cloud about a third as high as itself (web: Fx.dust of the bite, up to 30 m), at most seven a second.</summary>
    void Gust(Blow b, float giant)
    {
        if (gust > 0) return; gust = 0.12f; float size = giant * (3.6f + 0.6f * MathF.Cbrt(b.Rooms)), low = Ground(b.X, b.Z) + 0.3f * size, y = MathF.Max(MathF.Min(b.Y, low + size), low), wide = giant * 10; for (int k = Many(4 + 1.5f * giant + MathF.Min(5, b.Rooms / 50f)); k > 0; k--)
        {   /* it wells up out of the street on every side of the body and rolls outwards; darker below */
            float a = U() * Num.Tau, u = U(); var way = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); var p = new Vector3(b.X, y, b.Z) + way * wide * R(0.4f, 1.3f); p.Y = MathF.Max(y, Ground(p.X, p.Z) + 0.3f * size) + 0.7f * u * size; Smoke(p, way * R(3, 9) * MathF.Sqrt(giant) + Vector3.Up * (k % 3 == 0 ? R(7, 15) : R(1, 5)) * giant, 0.6f * size, R(1.3f, 2.1f) * size, R(3.5f, 6.5f), new Color(0.50f, 0.42f, 0.33f) * R(0.55f + 0.2f * u, 1), 0.8f, 0, 0, U() < 0.4f ? Pic.Rough : Pic.Billow, 0.2f * u, 0.8f);
        }
    }
    float gust, creak;
    /// <summary>Before it goes: mortar trickles out of the break and small stones jump off.</summary>
    void Creak(House h)
    {
        if (!town.Sags.TryGetValue(h.Id, out var s)) return; float a = U() * Num.Tau, r = s.Wide * R(0.2f, 1); var p = new Vector3(h.X0 + s.X + MathF.Cos(a) * r, h.Y0 + s.Y + 0.1f, h.Z0 + s.Z + MathF.Sin(a) * r); float g = Ground(p.X, p.Z); if (p.Y < g + 0.5f) return;
        Smoke(p, new Vector3(N(), -R(1, 3), N()), 0.35f, R(0.8f, 1.5f), R(0.5f, 0.9f), Tan * R(0.75f, 1), 0.6f, -2, 0, Pic.Wisp, 0, 0.8f); for (int k = Many(2); k > 0; k--) Chunks.Add(p, new Vector3(N() * 3, R(0, 3), N() * 3), R(0.08f, 0.3f), Tan * R(0.5f, 1), R(2, 4), g, 0, 0, R(0.3f, 1));
    }
    /// <summary>It lets go: light things fly at once, out of the break; the heavy ones come down with the mass (Slab, Heavy in Feet).</summary>
    void Crack(Fall f)
    {
        float wide = 0.5f * f.Wide; for (int k = Many(6 + MathF.Min(14, f.Rooms.Length / 12f)); k > 0; k--)
        {
            float a = U() * Num.Tau; var way = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); var p = new Vector3(f.MidX, f.HingeY + R(0, 0.5f) * f.Tall, f.MidZ) + way * wide; float g = Ground(p.X, p.Z); if (p.Y < g + 0.3f) continue;
            Chunks.Add(p, way * R(3, 9) + Vector3.Up * R(2, 7), R(0.12f, 0.5f), Tan * R(0.45f, 1), R(5, 9), g, 0, 0, R(0.3f, 1)); if (k % 4 == 0) Smoke(p, way * R(1, 3) + Vector3.Down * 2, 0.6f, R(1.4f, 2.6f), R(0.6f, 1), Tan * R(0.75f, 1), 0.7f, -2, 0, Pic.Wisp, 0, 0.8f);
        }
    }
    /// <summary>The dust of a middling fall goes on down the streets as well.</summary>
    void Front(Vector3 at, float wide, int rooms, float hero) { int n = Math.Clamp(5 + rooms / 8, 6, 12); for (int i = 0; i < n && rollers.Count < 60; i++) { float a = (i + 0.7f * U()) * Num.Tau / n; var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); rollers.Add(new Roller { X = at.X + d.X * wide, Z = at.Z + d.Z * wide, Dx = d.X, Dz = d.Z, Speed = (9 + 0.12f * rooms) * MathF.Sqrt(hero) * R(0.8f, 1.2f), Size = Math.Clamp(1.6f + 0.03f * rooms, 2, 4) * hero * R(0.8f, 1.2f), Left = R(3, 5.5f) * MathF.Sqrt(hero) }); } }
    /// <summary>A piece of the wall that tips away from the house, out of the height it stood at.</summary>
    void Slab(Vector3 at, float wide, Fall f, float hard)
    {
        float a = U() * Num.Tau; var way = (new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) + 0.7f * new Vector3(f.DirX, 0, f.DirZ)).Normalized(); var p = at + way * wide * R(0.7f, 1.05f); p.Y = Ground(p.X, p.Z) + R(0.15f, 0.5f) * MathF.Min(f.Tall, 16); Heavy(p, way * R(0.25f, 0.6f) * hard + Vector3.Up * R(-1, 3), R(1, 2.4f) * Math.Clamp(f.Wide / 10, 0.8f, 1.7f) * MathF.Sqrt(w0.Monsters.Count > 0 ? Math.Clamp(w0.Monsters[0].R / 12, 0.3f, 4) : 1));
    }
    readonly int[] shaken = new int[24];
    /// <summary>A giant sets its foot down: the ground kicks, dust runs along the street, and the houses about it lose panes and tiles on the side that looks at the foot, the nearer the more.</summary>
    void Shock(Vector3 at, float r)
    {
        if (r < 7 || r > 260 || w0?.Town is not { } streets) return; HouseView.Mark(at.X, at.Z, 1.6f * r, 0.22f * Num.Smooth(7, 24, r), 1.3f * r); /* one step leaves little, a walk through the street a row of blind windows */ float k = Num.Smooth(7, 20, r), reach = 1.9f * r; int n = Math.Min(shaken.Length, streets.Near(at.X, at.Z, MathF.Min(reach, 90), shaken)); for (int i = 0, told = 0; i < n && told < 6; i++)
        {
            var h = streets.Buildings[shaken[i]]; if (h.Down > 0) continue; float dx = at.X - h.X, dz = at.Z - h.Z, gx = MathF.Max(0, MathF.Abs(dx) - h.W / 2), gz = MathF.Max(0, MathF.Abs(dz) - h.D / 2), far = MathF.Sqrt(gx * gx + gz * gz); if (far > reach || far < 0.2f * r) continue; told++;
            var way = gx > gz ? new Vector3(MathF.Sign(dx), 0, 0) : new Vector3(0, 0, MathF.Sign(dz)); float near1 = (1 - far / reach) * k, half = way.X != 0 ? h.D / 2 : h.W / 2, top = MathF.Min(h.H, 1.6f * r); var side = new Vector3(way.Z, 0, way.X); var face = new Vector3(h.X, h.Y, h.Z) + new Vector3(way.X * (h.W / 2 + 0.3f), 0, way.Z * (h.D / 2 + 0.3f)); float g = Ground(face.X, face.Z), s = MathF.Min(2, MathF.Sqrt(r / 10));
            for (int q = Many(1 + 4 * near1); q > 0; q--) { var p = face + side * half * 0.9f * N() + Vector3.Up * R(0.3f, 1) * top; for (int j = Many(3 * near1 + 1); j > 0; j--) Pane(p + side * N(), way * R(1, 4) + new Vector3(N(), R(-1, 1), N()), g); }
            for (int q = Many(1 + 6 * near1); q > 0; q--) { var p = face + side * half * N() + Vector3.Up * top; Chunks.Add(p, way * R(0.5f, 3) + new Vector3(N(), R(0, 2), N()), R(0.12f, 0.4f) * s, Tan * R(0.45f, 0.95f), R(6, 10), g, 0, 0, R(0.3f, 1)); }
            Smoke(face + side * half * 0.7f * N() + Vector3.Up * 0.9f * top, way * R(0.5f, 2) + Vector3.Down, 0.8f * s, R(2, 3.6f) * s, R(1.4f, 2.4f), Tan * R(0.7f, 1), 0.35f * near1 + 0.1f, -1.5f, 0, Pic.Wisp, 0, 0.9f);
        }
        if (r < 12) return; float a0 = U() * Num.Tau; for (int i = 0; i < 5 && rollers.Count < 44; i++) { float a = a0 + (i + 0.6f * U()) * Num.Tau / 5; var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); rollers.Add(new Roller { X = at.X + d.X * 0.35f * r, Z = at.Z + d.Z * 0.35f * r, Dx = d.X, Dz = d.Z, Speed = 2.6f * MathF.Sqrt(r) * R(0.8f, 1.2f), Size = Math.Clamp(0.11f * r, 1.2f, 14) * R(0.8f, 1.2f), Left = R(1.4f, 2.4f) }); }
    }
    void Turn(Topple t, float dt)
    {
        var f = t.F; float g = Ground(f.MidX, f.MidZ), s = MathF.Sqrt(MathF.Max(1, f.Wide / 10)), going = Num.Clamp01(f.Angle * 2 + f.Drop / 12);
        if ((t.Spark -= dt) <= 0)   // cables tear along the break: a white flash, a shower that bounces on what lies below
        {
            t.Spark = R(0.05f, 0.22f); var p = On(f, R(0, 0.06f), N(), U()); Flash(p, R(0.8f, 1.7f) * s, 0.07f, 1.6f, Pic.Star); if (U() < 0.4f) Light(p, 26 * s, Arc, 5, 0.12f);
            for (int i = Many(9); i > 0; i--) Sparks.Add(p, new Vector3(N() * 6, R(-1, 7), N() * 6) + new Vector3(f.DirX, 0, f.DirZ) * R(0, 5), R(0.8f, 2.2f), R(0.03f, 0.07f) * s, U() < 0.5f ? Arc : Ember, 11, 9.8f, 0.15f, g + 0.05f, 0.05f);
        }
        Slam(t, s);
        if ((t.Trail -= dt) <= 0)
        {
            t.Trail = 0.06f / MathF.Max(0.4f, Room); var way = new Vector3(f.DirX, 0, f.DirZ) * 3 * going;
            var crack = On(f, 0, N(), U()); Smoke(crack, new Vector3(N() * 2, -R(1, 4), N() * 2) + way, 1.6f * s, R(3.5f, 6) * s, R(2.5f, 4.5f), Tan * R(0.75f, 1.05f), 0.8f, 0, 0, U() < 0.4f ? Pic.Wisp : Pic.Billow, 0, 0.9f);
            if (going > 0.15f) { float h = R(0.2f, 1); var p = On(f, h, N(), U()); var with = (new Vector3(f.DirX, 0, f.DirZ) * MathF.Cos(f.Angle) + Vector3.Down * MathF.Sin(f.Angle)) * f.Turning * h * f.Tall + Vector3.Down * f.Falling; /* as fast as the mass at that place */ Smoke(p, with * R(0.55f, 0.95f), 2.2f * s, R(5, 9) * s, R(1.6f, 3), Tan * R(0.8f, 1.1f), 0.7f, -4.5f, 0, U() < 0.5f ? Pic.Wisp : Pic.Billow, 0, 0.5f); }
            for (int i = Many(3 + 6 * going); i > 0; i--) { var p = On(f, U(), N(), U() < 0.5f ? 0 : 1); Pane(p, way * 1.5f + new Vector3(N() * 3, N() * 2, N() * 3), g); }
            if (U() < 0.10f + 0.12f * going) Heavy(On(f, R(0.15f, 1), N(), U()), way + new Vector3(N() * 2.5f, R(-3, 0), N() * 2.5f), R(0.7f, 1.7f) * MathF.Min(1.7f, s));
            for (int i = Many(1 + 3 * going); i > 0; i--) Chunks.Add(On(f, U(), N(), U()), way * 2 + new Vector3(N() * 4, N() * 3, N() * 4), R(0.15f, 0.7f) * s, Tan * R(0.5f, 1), R(5, 9), g, 0, 0, R(0.3f, 1));
        }
    }
    /// <summary>The mass strikes the ground piece by piece, the rest of it (rest) when it comes to lie: each piece throws its dust and rubble out to both sides at once, fast and low. Without it the heap lies there for a second in clean air, since the slow cloud needs that long to swell.</summary>
    void Slam(Topple t, float s, bool rest = false)
    {
        const int Parts = 6; var f = t.F; var dir = new Vector3(f.DirX, 0, f.DirZ); var across = new Vector3(-f.DirZ, 0, f.DirX);
        for (int i = 0; i < Parts; i++)
        {
            if ((t.Down & 1 << i) != 0) continue; float h = f.Sinks ? 0 : (i + 1f) / Parts; var p = On(f, h, 0, 0); float g = Ground(p.X, p.Z); if (!rest && p.Y > g + 0.12f * f.Wide + 0.5f) continue; t.Down |= 1 << i; if (Ground(p.X, p.Z) < 0.05f) continue; /* the sea has its own splash */
            float hard = Math.Clamp(MathF.Abs(f.Turning) * h * f.Tall + f.Falling, 8, 40), big = Math.Clamp(0.22f * f.Wide + 0.03f * f.Tall, 2, 8); if (i % 2 == 1) Tremor?.Invoke(p, 0.12f + 0.006f * hard);
            for (int k = Many(7); k > 0; k--) { float side = k % 2 == 0 ? 1 : -1; var q = p + across * side * R(0.2f, 0.6f) * f.Wide + dir * N() * f.Tall / Parts * 0.5f; q.Y = Ground(q.X, q.Z) + 0.4f * big; Smoke(q, across * side * R(0.35f, 0.8f) * hard + dir * R(0, 0.3f) * hard + Vector3.Up * R(0.05f, 0.35f) * hard, 1.2f * big, R(2, 3.2f) * big, R(1.6f, 3.2f), Tan * R(0.75f, 1.1f), 0.92f, -0.2f, 0, k % 3 == 0 ? Pic.Rough : Pic.Billow, 0, 1.5f); }
            for (int k = Many(12); k > 0; k--) { float side = N() < 0 ? -1 : 1; var q = p + across * side * 0.45f * f.Wide + dir * N() * f.Tall / Parts * 0.5f; q.Y = Ground(q.X, q.Z) + 1; Chunks.Add(q, across * side * R(0.2f, 0.7f) * hard + dir * N() * 5 + Vector3.Up * R(0.15f, 0.55f) * hard, R(0.2f, 1) * MathF.Min(2, s), Tan * R(0.5f, 1.05f), R(7, 12), Ground(q.X, q.Z), 0, 0, R(0.35f, 1)); }
            for (int k = Many(8); k > 0; k--) Pane(p + across * N() * 0.5f * f.Wide + Vector3.Up, across * N() * 0.6f * hard + Vector3.Up * R(2, 0.4f * hard), g);
        }
    }
    /// <summary>A splinter of glass: it flashes as it falls.</summary>
    void Pane(Vector3 at, Vector3 v, float floor) { Panes++; Sparks.Add(at, v, R(1.2f, 2.6f), R(0.05f, 0.13f), Glint, R(1, 3) * (1 - 0.93f * Night) /* glass only gives back what light there is */, 9.8f, 0.35f, floor + 0.04f, 0.012f, R(9, 26)); }

    void Land(Topple t)
    {
        var f = t.F; t.Since = 0; float lies = f.Sinks ? 0 : MathF.Sin(MathF.Min(f.Angle, 1.5f)) * f.Tall; var dir = new Vector3(f.DirX, 0, f.DirZ); var a = f.Sinks ? new Vector3(f.MidX, 0, f.MidZ) : new Vector3(f.HingeX, 0, f.HingeZ) + dir * 0.25f * lies; var b = f.Sinks ? a : new Vector3(f.HingeX, 0, f.HingeZ) + dir * lies;
        var foot = (a + b) / 2; foot.Y = Ground(foot.X, foot.Z); t.Foot = foot; float r = Math.Clamp(0.5f * f.Wide, 4, 20), s = Math.Clamp(0.32f * r + 0.06f * f.Tall, 3, 9), high = MathF.Max(12, f.HingeY - f.Ground + 0.5f * f.Tall); t.Power = Math.Clamp(MathF.Sqrt(high) * 3.4f, 12, 34); Tremor?.Invoke(foot, Num.Clamp01(f.Rooms.Length / 400f + 0.35f));
        Slam(t, MathF.Sqrt(MathF.Max(1, f.Wide / 10)), true);
        // what is thrown up where it lies: a heavy cloud along its whole length
        for (int i = Many((13 + 0.18f * lies) * (f.Tower ? 1.8f : 1)); i > 0; i--) { var p = a.Lerp(b, U()) + new Vector3(N() * r, 0, N() * r) * 0.8f; p.Y = Ground(p.X, p.Z) + R(0.2f, 1) * s; Smoke(p, new Vector3(N() * 3, R(2, 6 + 0.5f * t.Power), N() * 3), R(0.9f, 1.5f) * s, R(1.8f, 2.7f) * s, R(5, 10), Tan * R(0.75f, 1.1f), 0.9f, -0.15f, 0, i % 3 == 0 ? Pic.Rough : Pic.Billow, 0.2f * U(), 0.7f); }
        for (int i = Many(26); i > 0; i--) { var p = a.Lerp(b, U()) + new Vector3(N() * r, 1, N() * r); Chunks.Add(p, new Vector3(N() * 11, R(4, 16), N() * 11), R(0.2f, 1.1f), Tan * R(0.5f, 1.05f), R(8, 14), Ground(p.X, p.Z), 0, 0, R(0.35f, 1)); }
        for (int i = Math.Clamp(6 + f.Rooms.Length / 45, 6, 18); i > 0; i--) { var p = a.Lerp(b, U()) + new Vector3(N() * r, 0, N() * r); p.Y = Ground(p.X, p.Z) + R(3, 7); Heavy(p, new Vector3(N() * 7, R(1, 6), N() * 7), R(0.4f, 1.1f) * (w0.Monsters.Count > 0 ? Math.Clamp(w0.Monsters[0].R / 14, 0.6f, 3) : 1) * Math.Clamp(f.Wide / 12, 0.8f, 1.7f)); }   // what jumps off the heap
        { float wide = 1.5f * r + 0.5f * lies + 8; Dusty(foot, wide, 2.5f); if (lies > 30) { Dusty(a.Lerp(b, 0.1f), 0.75f * wide, 2); Dusty(b, 0.75f * wide, 3); } } Kindle(f, a, b);
        // seen from far off or from above the roofs the street is hidden: there a slow plume has to tell of the fall. From close by it would only be more layers
        if (GetViewport().GetCamera3D() is { } lens && lens.GlobalPosition.DistanceTo(foot) is var off && off > 140 && high > 35)
        {
            float w = Math.Clamp(0.11f * high + 0.02f * off, 7, 17), up1 = MathF.Sqrt(high) * 2.5f; int others = 0; foreach (var q in topples) if (q != t && q.Since is >= 0 and < 5) others++;   /* several at once share: together they would hide the monster */
            for (int i = Many(22f / (1 + others)); i > 0; i--) { float k = U(); var p = a.Lerp(b, 0.15f + 0.7f * U()) + new Vector3(N(), 0, N()) * 0.6f * r; p.Y = foot.Y + (0.2f + 0.5f * k) * w; Smoke(p, new Vector3(N() * 2.5f, up1 * (0.55f + 0.8f * k), N() * 2.5f), 0.75f * w, R(1.05f, 1.6f) * w, R(5, 9), Tan * R(0.8f, 1.12f), 0.8f, 0.12f, 0, i % 4 == 0 ? Pic.Rough : Pic.Billow, 0.6f * U(), 0.32f); }
        }
        // the front: it starts on the rim of the heap and is steered by the streets
        // Half of it goes round about, the other half along the street the mass lies across, side by side as one wall
        int n = Math.Clamp((int)((16 + 0.35f * r + 0.16f * lies) * (f.Tower ? 1.6f : 1)), 16, 48); var over = new Vector3(-dir.Z, 0, dir.X); if (MathF.Abs(over.X) > MathF.Abs(over.Z)) over = new Vector3(MathF.Sign(over.X), 0, 0); else over = new Vector3(0, 0, MathF.Sign(over.Z)); for (int i = 0; i < n && rollers.Count < 110; i++)
        {
            bool wall = i % 2 == 0 && !f.Sinks; float th = (i + 0.6f * U()) * Num.Tau / n; var d = wall ? over * (i % 4 == 0 ? 1 : -1) : new Vector3(MathF.Cos(th), 0, MathF.Sin(th)); float ahead = d.Dot(dir); var from = (wall ? a.Lerp(b, (i + U()) / n) : ahead > 0.3f ? b : ahead < -0.3f ? a : a.Lerp(b, U())) + d * r * 0.7f; if (wall) d = (d + dir * N() * 0.10f).Normalized();
            rollers.Add(new Roller { X = from.X, Z = from.Z, Dx = d.X, Dz = d.Z, Speed = t.Power * (f.Tower ? 1.15f : 1) * R(0.8f, 1.15f) * (f.Sinks || wall ? 1 : 1 + 0.35f * ahead), Size = s * R(0.85f, 1.25f), Left = R(6, 9) });
        }
        // the push of air: every house it reaches loses windows on the side that looks at the fall, the near ones first
        if (w0.Town is not { } streets) return; float reach = Math.Clamp(2.4f * high, 40, 130); int m = streets.Near(foot.X, foot.Z, reach, around); for (int i = 0; i < m && t.Glass.Count < 40; i++)
        {
            if (around[i] == f.House) continue; var h = streets.Buildings[around[i]]; float dx = foot.X - h.X, dz = foot.Z - h.Z, gx = MathF.Max(0, MathF.Abs(dx) - h.W / 2), gz = MathF.Max(0, MathF.Abs(dz) - h.D / 2), d = MathF.Sqrt(gx * gx + gz * gz); t.Glass.Add((d / 48, h, gx > gz ? new Vector3(MathF.Sign(dx), 0, 0) : new Vector3(0, 0, MathF.Sign(dz))));
        }
        t.Glass.Sort((p, q) => q.When.CompareTo(p.When));
    }
    void Burst(Topple t)
    {
        while (t.Glass.Count > 0 && t.Glass[^1].When <= t.Since)
        {
            var (when, h, way) = t.Glass[^1]; t.Glass.RemoveAt(t.Glass.Count - 1); float weak = 1 - when / 3, half = way.X != 0 ? h.D / 2 : h.W / 2, top = MathF.Min(h.H * 0.9f, 8 + 26 * weak); var side = new Vector3(way.Z, 0, way.X); var face = new Vector3(h.X, h.Y, h.Z) + new Vector3(way.X * (h.W / 2 + 0.3f), 0, way.Z * (h.D / 2 + 0.3f)); float g = Ground(face.X, face.Z); int rows = Many(3 + 6 * weak);
            for (int i = 0; i < rows; i++) { var p = face + side * half * 0.9f * N() + Vector3.Up * R(2, MathF.Max(3, top)); Flash(p, R(1, 2), 0.12f, 0.35f, Pic.Star); for (int k = Many(5); k > 0; k--) Pane(p + side * N(), way * R(1.5f, 7) + new Vector3(N() * 1.5f, R(-1, 2), N() * 1.5f), g); if (i % 2 == 0) Smoke(p, way * R(2, 5), 0.8f, R(2, 3.6f), R(1, 1.8f), White * 0.9f, 0.5f, -0.5f, 0, Pic.Wisp, 0, 1.5f); }
        }
    }
    /// <summary>One tongue of the dust front. At a house it turns along the wall; as it slows it swells and stays.</summary>
    bool Roll(ref Roller q, float dt)
    {
        q.Left -= dt; q.Speed *= MathF.Exp(-0.24f * dt); if (q.Left <= 0 || q.Speed < 2.2f) return false; float step = q.Speed * dt, x = q.X + q.Dx * step, z = q.Z + q.Dz * step, y = Ground(q.X, q.Z) + 2;
        if (Wall(x + q.Dx * 2, y, z + q.Dz * 2))
        {
            bool fx = !Wall(x + MathF.Sign(q.Dx) * 2.5f, y, q.Z), fz = !Wall(q.X, y, z + MathF.Sign(q.Dz) * 2.5f); if (++q.Turns > 6) return false;
            if (fx && (!fz || MathF.Abs(q.Dx) >= MathF.Abs(q.Dz)) && MathF.Abs(q.Dx) > 0.05f) { q.Dx = MathF.Sign(q.Dx); q.Dz = 0; } else if (fz && MathF.Abs(q.Dz) > 0.05f) { q.Dz = MathF.Sign(q.Dz); q.Dx = 0; }
            else { float s = U() < 0.5f ? 1 : -1; (q.Dx, q.Dz) = MathF.Abs(q.Dx) > MathF.Abs(q.Dz) ? (0f, s) : (s, 0f); if (Wall(q.X + q.Dx * 4, y, q.Z + q.Dz * 4)) { q.Dx = -q.Dx; q.Dz = -q.Dz; } }
            q.Speed *= 0.86f; x = q.X; z = q.Z;
        }
        q.X = x; q.Z = z; q.Gone += step; if (q.Gone < 1.75f * q.Size) return true; q.Gone = 0; if (Ground(x, z) < 0.05f) return false; var way = new Vector3(q.Dx, 0, q.Dz); float s0 = q.Size * (0.8f + 0.5f * Num.Clamp01(1 - q.Speed / 20));
        float late = Num.Clamp01(1.35f - q.Speed / 12); bool veil = U() < MathF.Max(0.25f + 0.75f * late, q.Size < 4 ? 0.7f : 0);   /* where the front runs out it is only thin veils: thick puffs there would stand in the street as single balls */
        Smoke(new Vector3(x + N(), Ground(x, z) + 0.55f * s0, z + N()), way * q.Speed * 0.75f + Vector3.Up * R(0.6f, 2), 0.85f * s0, R(1.4f, 1.95f) * s0, R(3.8f, 6) * (1 - 0.3f * late), Tan * R(0.8f, 1.12f), (0.95f - 0.5f * late) * (q.Size < 4 ? 0.65f : 1), 0.02f, 0, veil ? Pic.Wisp : U() < 0.75f ? Pic.Billow : Pic.Rough, 0, 0.8f);
        if (U() < 0.5f) Chunks.Add(new Vector3(x, Ground(x, z) + 1, z), way * q.Speed + new Vector3(N() * 3, R(1, 5), N() * 3), R(0.06f, 0.25f), Tan * R(0.6f, 1), R(3, 6), Ground(x, z), 0, 0, 0.6f); return true;
    }
    bool Wall(float x, float y, float z) => w0.Town != null && w0.Town.Solid(x, y, z);
}
