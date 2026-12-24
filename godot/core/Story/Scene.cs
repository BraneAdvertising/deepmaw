using System; using System.Collections.Generic; using System.Numerics;
namespace Deepmaw.Core.Story;

/// <summary>
/// What a camera place is measured from. Hero: x = the angle round it from where it faces (radians), y = height and z = distance in its own size R; the look point (0, height in R, 0).
/// Shore: x metres along the coast, y metres above ground or sea, z metres out to sea (negative: inland), from where the hero starts. Reel: x across the view, y above the sea, z metres from the device toward the shore.
/// Avenue: a long street of the town, Street: the one the hero steps out on; x to the side, y above the ground, z metres along it.
/// Site: from the middle of the building the chapter is about, z out of its front, x to the side of its yard, y above the ground.
/// Rival: from the other monster, angle, height and distance in ITS size; Versus: from the hero, in the hero's size. Both look at a point between the one they are measured from (look z = 0) and the other (1), look y in sizes of whichever that is.
/// Witness: from a bystander, z toward the hero, x to the side; the look point: z = 0 the bystander .. 1 the hero, y above the ground.
/// </summary>
public enum Stand { Hero, Shore, Reel, Witness, Avenue, Street, Site, Rival, Versus }
public readonly record struct Cam(Stand Stand, Vector3 Eye, Vector3 Look, float Fov);

public enum CueKind
{
    /// <summary>Text spoken and shown. Card: Text is the big title, Sub the line above it. Fade: to black (Value 1) or away (0) in Dur seconds.</summary>
    Say, Card, Fade,
    /// <summary>Film: 1 = a black and white newsreel. Stage: the ships and the tower of the test stand (1) or are gone (0). Beep, Blast, Roar, Rise, Sink: what happens at that moment.</summary>
    Film, Stage, Beep, Blast, Roar, Rise, Sink, Scare, Ring,
    /// <summary>The doors of Hangar 9 open; the machine is loose; the hero is put where the scene needs it.</summary>
    Open, Loose, Place,
}
public readonly record struct Cue(float At, CueKind Kind, string Text = null, string Sub = null, float Dur = 0, float Value = 0);

/// <summary>One shot: from one camera to another in Length seconds. Slow: how fast the world runs under it (0 = it stands still). Shake in parts of the picture.</summary>
public sealed record Shot(float Length, Cam From, Cam To, Cue[] Cues) { public float Slow = 1, Shake; public bool Linear; }

/// <summary>Shots one after another. SkipTo: the shot a skip leads to while it is still ahead (the card that says how to play); after it a skip ends the scene.</summary>
public sealed record Scene(string Id, Shot[] Shots) { public int SkipTo; public bool Skippable = true; public float Length { get { float t = 0; foreach (var s in Shots) t += s.Length; return t; } } }

/// <summary>Plays a scene in real seconds: where the camera is, and which cues come due.</summary>
public sealed class SceneRun
{
    public readonly Scene Scene; public int Index { get; private set; } public float T { get; private set; } public float Total { get; private set; } public bool Over { get; private set; } public bool Skipped { get; private set; } int next;
    public SceneRun(Scene s) { Scene = s; }
    public Shot Shot => Scene.Shots[Index]; public float Slow => Over ? 1 : Shot.Slow; public float Shake => Over ? 0 : Shot.Shake;
    /// <summary>Moves on; due gets the cues of this step (it is not cleared here).</summary>
    public void Step(float dt, List<Cue> due)
    {
        if (Over) return; T += dt; Total += dt;
        while (true)
        {
            var s = Shot; while (next < s.Cues.Length && s.Cues[next].At <= T) due.Add(s.Cues[next++]); if (T < s.Length) return;
            while (next < s.Cues.Length) due.Add(s.Cues[next++]); T -= s.Length; next = 0; if (Index + 1 == Scene.Shots.Length) { Over = true; return; } Index++;
        }
    }
    /// <summary>The player wants to go on. Changes of the stage that were still to come happen now, words and sounds do not.</summary>
    public bool Skip(List<Cue> due)
    {
        if (Over || !Scene.Skippable || Total < 0.4f) return false; Skipped = true; int to = Index < Scene.SkipTo ? Scene.SkipTo : Scene.Shots.Length;
        for (; Index < to; Index++, next = 0) { var c = Shot.Cues; for (; next < c.Length; next++) if (c[next].Kind is CueKind.Film or CueKind.Stage or CueKind.Rise or CueKind.Sink or CueKind.Scare or CueKind.Fade or CueKind.Open or CueKind.Loose) due.Add(c[next]); if (Index + 1 == Scene.Shots.Length) { Over = true; break; } }
        T = 0; return true;
    }
    /// <summary>The camera now, mixed in its own frame, so that an orbit stays an orbit.</summary>
    public Cam Now() { var s = Shot; float u = Num.Clamp01(T / s.Length); if (!s.Linear) u = 0.5f - 0.5f * MathF.Cos(MathF.PI * u); return new(s.From.Stand, Vector3.Lerp(s.From.Eye, s.To.Eye, u), Vector3.Lerp(s.From.Look, s.To.Look, u), Num.Lerp(s.From.Fov, s.To.Fov, u)); }
}

/// <summary>The places the scenes are measured from in one world: turns a camera of a scene into points of the world.</summary>
public sealed class Places
{
    readonly World w; readonly Monster hero;
    /// <summary>Where the hero starts; along the coast; out to sea.</summary>
    public readonly Vector3 Home, Along, Out; public readonly float HomeYaw;
    /// <summary>Where the device stands (540 m out) and the black water where something drank the light.</summary>
    public readonly Vector3 Device, Deep; public Vector3 Witness;
    /// <summary>The houses, where there are some: the lens stays out of them.</summary>
    public Modes.ICover Town;
    /// <summary>-1: the hero is filmed from its other side, because something stands in the way on this one (web: clearSide).</summary>
    public float Side = 1;
    /// <summary>Radians the lens goes farther round the hero where both sides have something in the way.</summary>
    public float Turn;
    /// <summary>Things that would hide the hero from a camera at that angle, distance and height (in R) round it.</summary>
    int InTheWay(float a, float dist)
    {
        a += hero.Yaw; float dx = MathF.Sin(a), dz = MathF.Cos(a), l = dist * hero.R; int n = 0; var F = w.Food; Span<int> near = stackalloc int[128]; int k = F.Near(hero.X + dx * l / 2, hero.Z + dz * l / 2, l / 2 + 2, near);
        for (int i = 0; i < k; i++) { int f = near[i]; if (F.Size[f] < 0.6f * hero.R) continue; float x = F.X[f] - hero.X, z = F.Z[f] - hero.Z, u = Math.Clamp(x * dx + z * dz, 0.6f * hero.R, l + 0.3f), ex = x - dx * u, ez = z - dz * u; if (MathF.Sqrt(ex * ex + ez * ez) < 0.35f * F.Size[f] + 0.5f * hero.R) n++; }
        if (w.Furniture is { } street) for (int i = 0; i < street.All.Count; i++)
        {   /* a lamp post or a traffic light is thin, but it stands right before the face */
            var q = street.All[i]; if (!street.Alive[i] || q.What > Thing.Sign && q.Size < 0.6f * hero.R) continue; float x = q.X - hero.X, z = q.Z - hero.Z, u = x * dx + z * dz; if (u < 0 || u > l + 0.3f) continue; float ex = x - dx * u, ez = z - dz * u; if (MathF.Sqrt(ex * ex + ez * ez) < 0.3f + 1.6f * hero.R * (1 - u / (l + 0.4f))) n += 3;
        }
        if (Town != null) for (float d = 0.6f * hero.R; d < l; d += 0.5f) if (Town.Solid(hero.X + dx * d, hero.Y + 1.4f * hero.R, hero.Z + dz * d)) { n += 6; break; } return n;
    }
    public void Choose()
    {
        int best = int.MaxValue; Side = 1; Turn = 0; ReadOnlySpan<float> turns = stackalloc float[] { 0, -0.35f, 0.35f, 0.7f, 1.05f };
        foreach (float t in turns) { for (int s = 1; s >= -1; s -= 2) { int n = InTheWay(s * (0.9f + t), 8) + InTheWay(s * (0.65f + t), 7.5f) + 2 * InTheWay(s * (0.4f + t), 7); if (n < best) { best = n; Side = s; Turn = t; } } if (best == 0) return; }
    }
    /// <summary>Is the line from behind this bystander to the hero free?</summary>
    public bool Sees(Vector3 who)
    {
        var d = new Vector3(hero.X - who.X, 0, hero.Z - who.Z); float l = d.Length() + 1e-3f; d /= l; var side = new Vector3(d.Z, 0, -d.X); var e = who - 4.2f * d + 2 * side; var F = w.Food; Span<int> near = stackalloc int[128]; int k = F.Near(e.X + d.X * l / 2, e.Z + d.Z * l / 2, l / 2 + 3, near);
        for (int i = 0; i < k; i++) { int f = near[i]; if (F.Size[f] < 1.5f) continue; float x = F.X[f] - e.X, z = F.Z[f] - e.Z, u = Math.Clamp(x * d.X + z * d.Z, 0, l + 3), ex = x - d.X * u, ez = z - d.Z * u; if (MathF.Sqrt(ex * ex + ez * ez) < (F.Size[f] > 2.3f ? 1.9f : 1.2f)) return false; } return w.Island.Inland(e.X, e.Z) is > 2 and < 60;
    }
    /// <summary>The hero lies in the deep: its shots are taken there.</summary>
    public bool Sunk;
    public Places(World w, Monster hero, float angle)
    {
        this.w = w; this.hero = hero; Home = new(hero.X, 0, hero.Z); HomeYaw = hero.Yaw; Out = new(MathF.Cos(angle), 0, MathF.Sin(angle)); Along = new(-Out.Z, 0, Out.X);
        Device = Home + 540 * Out; Deep = Home + 1240 * Out; Deep.Y = w.Island.HeightAt(Deep.X, Deep.Z) + 9 * hero.R;
    }
    Vector3 avenue, street, ahead;
    /// <summary>Chapter 3: the crossing where the hero steps out and the way inland along its street.</summary>
    public void Streets(float x, float z, float dx, float dz, bool real = false) { ahead = new(dx, 0, dz); street = new Vector3(x, 0, z) - 20 * ahead; avenue = new Vector3(x, 0, z) + new Vector3(-dz, 0, dx) * Scatter.Block - 64 * ahead; if (real) { boulevard = true; avenue = new(0, 0, -300); } } bool boulevard;
    /// <summary>The other one in the picture, where there is one.</summary>
    public Monster Rival;
    Vector3 lot, front; float yard = 1; /// <summary>The building the chapter is about.</summary>
    public void Lay(float x, float y, float z, float turn, float side) { lot = new(x, y, z); front = new(MathF.Sin(turn), 0, MathF.Cos(turn)); yard = side; }
    public Vector3 HeroAt => Sunk ? Deep : new(hero.X, hero.Y, hero.Z); public float HeroYaw => Sunk ? MathF.Atan2(-Out.X, -Out.Z) : hero.Yaw;
    float Floor(float x, float z) => MathF.Max(0, w.Island.HeightAt(x, z));
    public (Vector3 Eye, Vector3 Look, float Fov) Set(in Cam c)
    {
        Vector3 Shore(Vector3 p) { var q = Home + p.X * Along + p.Z * Out; q.Y = Floor(q.X, q.Z) + p.Y; return q; }
        Vector3 Reel(Vector3 p) { var q = Device + p.X * Along - p.Z * Out; q.Y = p.Y; return q; }
        switch (c.Stand)
        {
            case Stand.Shore: { var e = Shore(c.Eye); var l = Shore(c.Look); if (Floor(e.X, e.Z) <= 0) { var way = new Vector3(l.X - e.X, 0, l.Z - e.Z); way /= way.Length() + 1e-3f; float top = -9; for (int i = 0; i < 5; i++) top = MathF.Max(top, w.Sea.Height(e.X + way.X * 1.6f * i, e.Z + way.Z * 1.6f * i, w.Time) - 0.09f * i); e.Y = MathF.Max(e.Y, top + 0.24f); } return (e, l, c.Fov); }   // it swims on the waves like whoever holds it: a crest that came through drowned the lens
            case Stand.Avenue: case Stand.Street: { var o = c.Stand == Stand.Avenue ? avenue : street; var go = boulevard && c.Stand == Stand.Avenue ? Vector3.UnitZ : ahead; var side = new Vector3(-go.Z, 0, go.X); Vector3 P(Vector3 p) { var q = o + p.Z * go + p.X * side; q.Y = Floor(q.X, q.Z) + p.Y; return q; } return (P(c.Eye), P(c.Look), c.Fov); }
            case Stand.Site: { Vector3 P(Vector3 p) { var q = lot + p.Z * front + p.X * yard * new Vector3(front.Z, 0, -front.X); q.Y = MathF.Max(lot.Y, Floor(q.X, q.Z)) + p.Y; return q; } return (P(c.Eye), P(c.Look), c.Fov); }
            case Stand.Rival: case Stand.Versus:
            {
                var a = c.Stand == Stand.Rival ? Rival : hero; var b = c.Stand == Stand.Rival ? hero : Rival; if (a == null || b == null) goto default; float g = a.Yaw + c.Eye.X; var p = new Vector3(a.X, a.Y, a.Z); var e = p + new Vector3(MathF.Sin(g) * c.Eye.Z, c.Eye.Y, MathF.Cos(g) * c.Eye.Z) * a.R; e.Y = MathF.Max(e.Y, Floor(e.X, e.Z) + 0.3f * a.R); var l = Vector3.Lerp(p + new Vector3(0, c.Look.Y * a.R, 0), new Vector3(b.X, b.Y + c.Look.Y * b.R, b.Z), c.Look.Z); return (e, l, c.Fov);
            }
            case Stand.Reel: return (Reel(c.Eye), Reel(c.Look), c.Fov);
            case Stand.Witness:
            {
                var d = new Vector3(hero.X - Witness.X, 0, hero.Z - Witness.Z); d /= d.Length() + 1e-3f; var side = new Vector3(d.Z, 0, -d.X); var e = Witness + d * c.Eye.Z + side * c.Eye.X; e.Y = Floor(e.X, e.Z) + c.Eye.Y; var l = Vector3.Lerp(Witness, new(hero.X, hero.Y, hero.Z), c.Look.Z); l.Y += c.Look.Y; return (e, l, c.Fov);
            }
            default:
            {
                float R = hero.R, a = HeroYaw + (c.Eye.X + (Sunk || c.Eye.X > 1.6f ? 0 : Turn)) * (Sunk ? 1 : Side); var at = HeroAt; var e = at + new Vector3(MathF.Sin(a) * c.Eye.Z, c.Eye.Y, MathF.Cos(a) * c.Eye.Z) * R; if (!Sunk) e.Y = MathF.Max(e.Y, Floor(e.X, e.Z) + 0.35f * R); var look = at + c.Look * R; if (Town != null) { var way = e - look; float l = way.Length(); way /= l; for (float d = 0.8f * R; d < l; d += 0.25f) { var p = look + way * (d + 0.4f); if (Town.Solid(p.X, p.Y, p.Z)) { e = look + way * MathF.Max(1.5f * R, d - 0.2f); break; } } } return (e, look, c.Fov);
            }
        }
    }
}
