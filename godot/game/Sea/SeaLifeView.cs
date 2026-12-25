using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Draws the animals of core/Sea/SeaLife: one MultiMesh for each kind, filled anew each frame with what stands in the picture; a shoal is forty small fish. Nothing is allocated while it runs.</summary>
public partial class SeaLifeView : Node3D
{
    const int PerShoal = 40, Gape = 6, Looks = 7; static readonly int[] Cap = { 1000, 24, 16, 24, 14, 10, 3 };
    readonly World w; readonly Splashes splash; readonly MultiMeshInstance3D[] node = new MultiMeshInstance3D[Looks]; readonly float[][] data = new float[Looks][]; readonly int[] n = new int[Looks], tris = new int[Looks]; readonly Vector3[] spot = new Vector3[PerShoal]; readonly bool[] blown;
    /// <summary>Stops here for a picture; NaN: the clock of the match.</summary>
    public float Time = float.NaN; public int Triangles { get; private set; }
    /// <summary>The real models (game/SeaLife); --oldlife=1: the bodies made here from code.</summary>
    SeaModels.SeaCast cast; SeaModels.ReefCast reef;
    /// <summary>A big one breaks through the surface (false) or breathes (true): where, and how long it is.</summary>
    public event Action<Vector3, float, bool> Stirred; SquidArms arms; bool armed; readonly Thrown thrown = new();
    /// <summary>The hero's lamp and the light of the day, for the spray.</summary>
    public void Light(Vector3? lamp, float reach, float day) { thrown.Lamp = lamp; thrown.Reach = reach; thrown.Day = day; }
    public SeaLifeView() { }
    public SeaLifeView(World world, Splashes blows = null) { w = world; splash = blows; blown = new bool[w.Life?.All.Count ?? 0]; }
    public override void _Ready()
    {
        if (w?.Life == null) return; var r = new Rng(91); for (int i = 0; i < PerShoal; i++) { float a = r.Range(0, Num.Tau), d = MathF.Sqrt(r.Range(0.04f, 1)); spot[i] = new Vector3(a, d, r.Range(-0.55f, 0.55f) * MathF.Sqrt(1 - 0.8f * d * d)); }
        if (Main.Arg("oldlife") == null) { AddChild(cast = new SeaModels.SeaCast()); AddChild(arms = new SquidArms()); AddChild(thrown); AddChild(reef = new SeaModels.ReefCast(w)); return; } var shader = GD.Load<Shader>("res://shaders/sea/life.gdshader"); for (int k = 0; k < Looks; k++)
        {
            var m = new ShaderMaterial { Shader = shader }; m.SetShaderParameter(Names.Of("kind"), k); var mesh = k == Gape ? SeaLifeMesh.Gape() : SeaLifeMesh.Of((SeaLife.Kind)k); tris[k] = mesh.SurfaceGetArrayIndexLen(0) / 3; data[k] = new float[Cap[k] * 16];
            AddChild(node[k] = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = mesh, InstanceCount = Cap[k], VisibleInstanceCount = 1 }, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = Herd.Wide });
            node[k].Multimesh.SetInstanceTransform(0, new Transform3D(Basis.Identity, new Vector3(0, -390, 0)));   // one of each is drawn while the game loads, out of sight, so that no shader is made later
        }
    }
    static float Beat(int k) => k switch { 0 => 11, 1 => 1.9f, 2 => 1.7f, 3 => 3.4f, 4 => 0.95f, 6 => 2.6f, _ => 2.2f };
    /// <summary>Once a frame, after the camera. level: height of the water at the lens.</summary>
    int warm; public void Follow(Camera3D cam, float level, float blend = 1)
    {
        if (w?.Life == null || warm++ < 2) return; float time = float.IsNaN(Time) ? w.Time : Time; var eye = cam.GlobalPosition; var to = -cam.GlobalBasis.Z; bool under = eye.Y < level; float height = MathF.Max(0, eye.Y), open = MathF.Atan(MathF.Tan(cam.Fov * MathF.PI / 360) * 2.05f) + 0.12f; Array.Clear(n); cast?.Begin(eye);
        var all = w.Life.All; for (int i = 0; i < all.Count; i++)
        {
            var a = all[i]; int k = (int)a.Kind; if (!w.Food.Alive[a.Food] || n[k] >= Cap[k]) continue; float len = a.Size * SeaLife.Of[k].Long, reach = under ? 95 : 60 * len + 30; if (k == 0) reach = under ? 80 : 90;
            float ex = w.Food.X[a.Food] - eye.X, ez = w.Food.Z[a.Food] - eye.Z; if (ex * ex + ez * ez > (reach + 90) * (reach + 90)) continue;
            var p = w.Life.Place(i, time); var c = new Vector3(p.X, p.Y, p.Z); c.Y += w.Sea.Height(p.X, p.Z, time) * MathF.Exp(0.18f * MathF.Min(0, p.Y));
            if (k == 4) Blow(i, c, p.Yaw, len, time); float d = c.DistanceTo(eye), wide = k == 0 ? 2.4f * a.Size : 0.8f * len; if (d - wide > reach || !under && MathF.Max(0, -c.Y - 0.15f * len) * d / MathF.Max(0.5f, height) > 26) continue;
            if (d > 1.2f * wide && MathF.Acos(Math.Clamp((c - eye).Dot(to) / d, -1, 1)) > open + MathF.Asin(MathF.Min(1, wide / d))) continue;
            float beat = time * Beat(k) + a.Phase * 5; if (k == 0) { Shoal(i, a, c, p.Yaw, p.Haste, time); continue; }
            if (cast != null) n[k]++;
            if (cast != null) cast.Put(i, SeaModels.SeaCast.Of(a.Kind, i), c, p.Yaw, k == 5 ? p.Pitch + (p.Haste > 0.3f ? MathF.PI * Num.Smooth(0.3f, 0.8f, p.Haste) : 0) : p.Pitch, len, p.Haste, k == 3 ? 1.4f * p.Haste - 0.5f : 0); else
            Put(k, c, p.Yaw, k == 5 ? p.Pitch + (p.Haste > 0.3f ? MathF.PI * Num.Smooth(0.3f, 0.8f, p.Haste) : 0) /* it turns its arms to the prey */ : p.Pitch, len, i * 0.618f % 1, p.Haste, beat);
        }
        if (w.Match?.Hunters is { } pack) foreach (var h in pack.All)
            {   // those that go for a swimmer in a match
                if (!h.Live) continue; int k = h.Kind switch { Core.Combat.Beast.OldBull => 4, Core.Combat.Beast.ColossalSquid => 5, Core.Combat.Beast.Nightgape => Gape, _ => 3 }; var c = new Vector3(Num.Lerp(h.PrevX, h.X, blend), Num.Lerp(h.PrevY, h.Y, blend), Num.Lerp(h.PrevZ, h.Z, blend)); c.Y += w.Sea.Height(c.X, c.Z, time) * MathF.Exp(0.18f * MathF.Min(0, c.Y));
                if (c.DistanceTo(eye) > (under ? 95 : 400) + 2 * h.Length) continue; Stir(Array.IndexOf(pack.All, h), h, c, time); if (cast != null) { int own = Array.IndexOf(pack.All, h); bool squid = h.Kind == Core.Combat.Beast.ColossalSquid; float tilt = Rear(own, h, time); if (squid && h.Target >= 0) { armed = true; arms.Pose(h, c, w.Monsters[h.Target], time, w.Sea.Height(c.X, c.Z, time)); Wet(h, time); } cast.Put(100000 + own, SeaModels.SeaCast.Of(h.Kind), c + Vector3.Up * Lift(h, tilt), squid ? h.Yaw + MathF.PI : h.Yaw, squid ? -tilt : tilt, h.Length, MathF.Min(1, 0.3f + 0.7f * h.Jaws), h.Jaws); continue; } if (n[k] >= Cap[k]) n[k]--; Put(k, c, h.Yaw, 0, h.Length, (int)h.Kind * 0.137f, h.Jaws, time * Beat(k) * MathF.Min(1, 2.2f / MathF.Sqrt(h.Length)) * 1.6f);
            }
        thrown.Follow(eye, time); if (arms != null) { if (!armed) arms.Rest(time); armed = false; }
        if (cast != null) { SeaModels.ReefCast.Loners(cast, w, eye, to, time, under); cast.End(); reef.Follow(cam, level); Triangles = cast.Triangles + reef.Triangles; return; }
        Triangles = 0; for (int k = 0; k < Looks; k++) { node[k].Visible = n[k] > 0; node[k].Multimesh.VisibleInstanceCount = n[k]; Triangles += n[k] * tris[k]; if (n[k] > 0) RenderingServer.MultimeshSetBuffer(node[k].Multimesh.GetRid(), data[k]); }
    }
    /// <summary>They mill round their middle and go the way of the shoal; frightened they press into a ball.</summary>
    void Shoal(int i, in SeaLife.Animal a, Vector3 c, float yaw, float haste, float time)
    {
        float big = 2 * a.Size * (1 - 0.4f * haste), way = a.Pace > 0 ? 1 : -1; int sort = cast == null ? 0 : SeaModels.SeaCast.Sort(i, -w.Island.HeightAt(a.X, a.Z)); float look = i * 0.618f % 1, gx = MathF.Sin(yaw), gz = MathF.Cos(yaw);
        for (int j = 0; j < PerShoal && n[0] < Cap[0]; j++)
        {
            var s = spot[j]; float an = s.X + way * time * 0.32f * (1.35f - 0.6f * s.Y), r = s.Y * big * (1 + 0.12f * MathF.Sin(0.9f * time + j)), si = MathF.Sin(an), co = MathF.Cos(an), y = s.Z * 0.75f * big + 0.12f * MathF.Sin(0.7f * time + 2.1f * j);
            float fx = 1.3f * gx - si * way * 1.1f * s.Y, fz = 1.3f * gz + co * way * 1.1f * s.Y; var p = c + new Vector3(co * r, y, si * r); if (p.Y > -0.12f) p.Y = -0.12f; if (cast != null) { n[0]++; cast.Fish(sort, p, MathF.Atan2(fx, fz), 0.15f * MathF.Cos(0.7f * time + 2.1f * j), 0.34f + 0.12f * (j * 0.37f % 1), (look + j * 0.618f) % 1, haste, time * 11 + j * 1.7f); continue; } Put(0, p, MathF.Atan2(fx, fz), 0.15f * MathF.Cos(0.7f * time + 2.1f * j), 0.34f + 0.12f * (j * 0.37f % 1), look, haste, time * 11 + j * 1.7f);
        }
    }
    void Put(int k, Vector3 p, float yaw, float pitch, float len, float look, float haste, float beat)
    {
        if (n[k] >= Cap[k]) return; int o = n[k]++ * 16; var f = data[k]; float s = MathF.Sin(yaw), c = MathF.Cos(yaw), sp = MathF.Sin(pitch), cp = MathF.Cos(pitch);
        f[o] = c * len; f[o + 1] = -s * sp * len; f[o + 2] = s * cp * len; f[o + 3] = p.X; f[o + 4] = 0; f[o + 5] = cp * len; f[o + 6] = sp * len; f[o + 7] = p.Y; f[o + 8] = -s * len; f[o + 9] = -c * sp * len; f[o + 10] = c * cp * len; f[o + 11] = p.Z; f[o + 12] = look; f[o + 13] = haste; f[o + 14] = beat % (200 * MathF.PI); f[o + 15] = len;
    }
    void Blow(int i, Vector3 c, float yaw, float len, float time) { bool up = w.Life.Breath(i, time) > 0.97f; if (up && !blown[i]) splash?.Burst(c.X + MathF.Sin(yaw) * 0.3f * len, c.Z + MathF.Cos(yaw) * 0.3f * len, 0.05f * len, 3.2f); blown[i] = up; }
    static readonly float[] Line = { 0.5f, 0.42f, 0.2f, -0.1f, -0.34f, -0.52f }, Girth = { 0.25f, 0.85f, 1.1f, 1.1f, 0.6f, 0.15f };   // how far along the body, how wide it is there
    void Edge(Vector3 c, float s, float co, float L, int e, float a0, float a1, float w0, float w1, float k) => splash.Sea.Band(c.X + (s * a0 + co * w0 * e) * L, c.Z + (co * a0 - s * w0 * e) * L, c.X + (s * a1 + co * w1 * e) * L, c.Z + (co * a1 - s * w1 * e) * L, 0.02f * L, 0.026f * L, k);
    readonly float[] rear = new float[8], rearAt = new float[8];
    /// <summary>How the great ones hold themselves, in radians, nose up: the bull lifts head and jaw out of the water when it comes for somebody, and shows its fluke when it goes down again; between two attacks it looks round now and then. A squid lifts its head behind the arms (SquidArms).</summary>
    float Rear(int i, Core.Combat.Hunter h, float time)
    {
        float dt = Math.Clamp(time - rearAt[i], 0, 0.1f), want = 0; bool deep = h.Y < -0.16f * h.Length; if (!deep) want = h.Kind switch
        {
            Core.Combat.Beast.ColossalSquid => h.Mood is Core.Combat.Chase.Tell or Core.Combat.Chase.Rush ? 0.20f : 0,
            Core.Combat.Beast.OldBull => h.Mood switch { Core.Combat.Chase.Tell => 0.40f, Core.Combat.Chase.Rush => Past(h) switch { < 0.12f => 0.24f, < 0.95f => -0.55f /* gone by: it bows, and the fluke comes up behind it */, _ => 0.12f }, Core.Combat.Chase.Turn => h.T < 0.6f ? 0.1f : h.T < 4.2f ? -0.55f : 0, _ => (time + 2.7f * i) % 9 is var u && u < 2.6f ? 0.27f : u is > 5 and < 7.6f ? -0.42f : 0 },
            Core.Combat.Beast.Megatooth or Core.Combat.Beast.Nightgape => h.Mood switch { Core.Combat.Chase.Tell => 0.30f, Core.Combat.Chase.Rush => 0.17f, _ => 0 }, _ => 0
        };
        if (time - rearAt[i] > 0.4f || time < rearAt[i]) eased[i] = rear[i] = want; rearAt[i] = time; float pull = 1 - MathF.Exp(-3.2f * dt); eased[i] += (want - eased[i]) * pull; return rear[i] += (eased[i] - rear[i]) * pull;   // twice eased: such a mass neither starts nor stops at once
    }
    /// <summary>How far it has gone past whom it was after, in its own lengths; below 0: still before.</summary>
    float Past(Core.Combat.Hunter h) { if (h.Target < 0 || h.Target >= w.Monsters.Count) return 0; var m = w.Monsters[h.Target]; return ((h.X - m.X) * MathF.Sin(h.Yaw) + (h.Z - m.Z) * MathF.Cos(h.Yaw)) / h.Length; }
    readonly float[] eased = new float[8];
    static float Lift(Core.Combat.Hunter h, float tilt) => (tilt > 0 ? 0.20f : -0.07f) * tilt * h.Length;
    readonly float[] nextBlow = new float[8], blowTill = new float[8], step = new float[8], stepAt = new float[8], risen = new float[8];
    /// <summary>Spray where the skin goes through the surface, and nowhere else: along both flanks from the head to the hump, most where it pushes hardest. The body is taken as a tube that leans by rear[i].</summary>
    void Cut(int i, Core.Combat.Hunter h, Vector3 c, float time, float fast, float rush)
    {
        float L = h.Length, s = MathF.Sin(h.Yaw), co = MathF.Cos(h.Yaw), lean = rear[i], sin = MathF.Sin(lean), cos = MathF.Cos(lean), y0 = c.Y + Lift(h, lean), turn = MathF.Abs(eased[i] - rear[i]) * 5; Vector3 carry = new(s * h.Speed, 0, co * h.Speed); if (fast < 0.25f && turn < 0.1f && time - risen[i] > 1.4f) return; float rise = Num.Clamp01(1 - (time - risen[i]) / 1.4f);   // it breaks through
        for (int k = 0; k < 7; k++)
        {
            float a = 0.46f - 0.145f * k, thick = (k == 0 ? 0.055f : k < 4 ? 0.082f : k == 4 ? 0.066f : k == 5 ? 0.036f : 0.05f) * L, y = y0 + a * sin * L, off = y / thick; if (MathF.Abs(off) > 0.97f) continue; float wide = thick * MathF.Sqrt(1 - off * off) * 0.9f, push = (k < 2 ? 1 : 0.42f) * fast * (0.5f + 0.5f * rush) + 0.7f * MathF.Min(1, turn) * MathF.Abs(a) * 2 + 0.9f * rise;
            for (int e = -1; e <= 1; e += 2) { Vector3 away = new(co * e, 0, -s * e), p = new Vector3(c.X, 0, c.Z) + new Vector3(s, 0, co) * (a * cos * L) + away * wide; p.Y = w.Sea.Height(p.X, p.Z, time); thrown.Tear(p, k == 0 ? (away + new Vector3(s, 0, co) * 0.7f).Normalized() : away, carry, 0.030f * L, (0.022f + 0.075f * push) * L, 30 * push, step[i]); }
        }
    }
    /// <summary>The same for every arm of the squid, with foam round it.</summary>
    void Wet(Core.Combat.Hunter h, float time)
    {
        int i = 7; float dt = Math.Clamp(time - stepAt[i], 0, 0.1f); stepAt[i] = time; for (int k = 0; k < arms.Holes; k++) { var (at, r) = arms.Through[k]; Vector3 o = at - new Vector3(arms.Origin.X, at.Y, arms.Origin.Z); o.Y = 0; o = o.Length() > 0.1f ? o.Normalized() : Vector3.Right; at.Y = w.Sea.Height(at.X, at.Z, time); splash?.Sea?.Foam(at.X, at.Z, 2.6f * r, 0.75f); float hard = arms.Grab > 0.3f ? 1 : 0.55f; thrown.Tear(at + o * r, o, new Vector3(MathF.Sin(h.Yaw), 0, MathF.Cos(h.Yaw)) * h.Speed * 0.6f, 3.0f * r, (3.0f + 3.6f * hard) * r, 15 * hard, dt); thrown.Tear(at - o * r, -o, Vector3.Zero, 2.4f * r, 3.5f * r * hard, 7 * hard, dt); }
    } readonly bool[] awash = new bool[8];
    /// <summary>What a big one does to the surface: foam along its back and behind its tail, spray before its head when it rushes, a burst where it breaks through, the breath of the old bull.</summary>
    void Stir(int i, Core.Combat.Hunter h, Vector3 c, float time)
    {
        step[i] = Math.Clamp(time - stepAt[i], 0, 0.1f); stepAt[i] = time; if (splash?.Sea == null) return; float L = h.Length, s = MathF.Sin(h.Yaw), co = MathF.Cos(h.Yaw), back = c.Y + 0.085f * L; bool up = back > -0.02f * L; if (h.Mood is Core.Combat.Chase.Tell or Core.Combat.Chase.Rush) { float g = MathF.Max(0.09f * L, 0.8f), hx = c.X + s * 0.42f * L, hz = c.Z + co * 0.42f * L; float near = 0; if (h.Mood == Core.Combat.Chase.Rush && h.Jaws > 0.35f && h.Target >= 0 && h.Target < w.Monsters.Count) { var m = w.Monsters[h.Target]; near = 1 - Num.Smooth(0.5f, 1.1f, MathF.Sqrt((m.X - hx) * (m.X - hx) + (m.Z - hz) * (m.Z - hz)) / MathF.Max(1.5f * h.Speed, g)); } splash.Sea.Bow(hx, hz, g, h.Mood == Core.Combat.Chase.Rush ? 0.42f + 0.33f * near : 0.26f + 0.05f * MathF.Sin(4 * time), s, co); }   /* a flat dark swell, a third of its body high, that stands up only in the last second before the bite */ float fast = Num.Clamp01(h.Speed / (0.9f * MathF.Sqrt(9.81f * 0.1f * L))), rush = h.Mood == Core.Combat.Chase.Rush ? 1 : 0;
        if (up && !awash[i]) { Stirred?.Invoke(c, L, false); splash.Sea.Plunge(c.X + s * 0.2f * L, c.Z + co * 0.2f * L, 0.045f * L); /* larger, the water that shot up in its middle stood beside the hero like a cone */ risen[i] = time;} awash[i] = up; if (!up) return;
        bool squid = h.Kind == Core.Combat.Beast.ColossalSquid; float wide = squid ? 0.04f : 0.072f, k = 0.42f + 0.5f * fast; for (int e = -1; e <= 1; e += 2) for (int q = 0; q < 5; q++) Edge(c, s, co, L, e, Line[q], Line[q + 1], Girth[q] * wide, Girth[q + 1] * wide, k); splash.Sea.Foam(c.X - s * 0.52f * L, c.Z - co * 0.52f * L, 0.06f * L, k);   // along both flanks, where the skin leaves the water, and churned behind the tail
        if (!squid) Cut(i, h, c, time, fast, rush);
        if (h.Kind == Core.Combat.Beast.OldBull && rush == 0 && rear[i] > -0.05f && time > nextBlow[i]) { nextBlow[i] = time + 8 + 3 * (i & 1); Stirred?.Invoke(c, L, true); blowTill[i] = time + 1.1f; } if (time < blowTill[i]) { float a = rear[i]; thrown.Tear(new Vector3(c.X + s * 0.45f * L * MathF.Cos(a), c.Y + Lift(h, a) + (0.45f * MathF.Sin(a) + 0.07f) * L, c.Z + co * 0.45f * L * MathF.Cos(a)), new Vector3(s, 0, co), Vector3.Zero, 0.030f * L, 0.13f * L, 110, step[i]); }   // the breath: low, thick, forward
        if (nextBlow[i] > time + 60) nextBlow[i] = blowTill[i] = 0;   // a new match
    }
    /// <summary>Air and a cloud where one was eaten.</summary>
    public void Apply(List<SimEvent> events, Drift drift) { foreach (var e in events) if (e.Kind is EventKind.Eat or EventKind.Crush && e.Target >= 0 && e.Target < w.Food.Count && w.Food.Kind[e.Target] is >= SeaLife.First and < SeaLife.First + SeaLife.Kinds) drift.Bubbles(new Vector3(e.X, e.Y, e.Z), MathF.Min(4, 1.2f * e.Size), 22); }
    public Vector3? Lure => cast?.Lure; public float LureSize => cast?.LureSize ?? 1;
    public override string ToString() => $"sea life: {string.Join(" ", n)}, {Triangles} triangles" + (cast != null ? $", {cast}, corals {reef.Triangles} triangles" : "");
}
