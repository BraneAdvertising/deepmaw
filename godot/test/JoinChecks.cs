using System; using System.IO; using System.Linq; using System.Numerics; using Deepmaw.Core; using Deepmaw.Core.Body; using Deepmaw.Core.Motion; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>Where one act passes into another: no joint snaps, no standing foot is dragged. First core/Motion/Fade.cs by itself, then a sharp turn at a run, walk to run and a leap out of a run, by all four.</summary>
static class JoinChecks
{
    static float Deg(Quaternion a, Quaternion b) => 2 * MathF.Acos(MathF.Min(1, MathF.Abs(Quaternion.Dot(a, b)))) * 180 / MathF.PI;
    public static void Run()
    {
        {   // from a motion at 3 with the speed 5 into one that stands at 0
            var f = new Fade(); f.Start(new Vector3(3, 0, 0), new Vector3(5, 0, 0), default); const float dt = 1 / 240f; var g0 = f; float first = (g0.Step(0.1f, 1e-4f).X - 3) / 1e-4f, most = 0, at = 3; for (int i = 0; i < 480; i++) { at = f.Step(0.1f, dt).X; most = MathF.Max(most, at); }
            Check("joins: a fade keeps place and speed and dies away", MathF.Abs(first - 5) < 0.3f && most < 3.4f && MathF.Abs(at) < 1e-3f && f.Over, $"goes on with {first:F1} a second (5), up to {most:F2}, after two seconds {at:F4}");
            var q = Quaternion.CreateFromAxisAngle(Vector3.Normalize(new(1, 2, 3)), 2.5f); Check("joins: a turn becomes a vector and back", Deg(q, Fade.Turn(Fade.Turn(q))) < 0.1f && MathF.Abs(Deg(Quaternion.Identity, Fade.Towards(Quaternion.Identity, q, 0.2f)) - 0.2f * 180 / MathF.PI) < 0.1f, "");
        }
        string root = BodyChecks.Root(); if (root == null) return;
        foreach (var (act, r, snap, drag) in new[] { ("sharp turn at a run", 2f, 75f, 0.2f), ("sharp turn at a run", 20, 65, 0.85f), ("walk to run", 2, 75, 0.25f), ("walk to run", 20, 60, 0.35f), ("leap out of a run", 2, 75, 0.25f), ("leap out of a run", 20, 80, 0.85f) }) foreach (var sp in Enum.GetValues<Species>())
        {
            string file = $"{root}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb"; if (!File.Exists(file)) continue; var rig = BodyChecks.Load(file, sp); float pop = 0, far = 0; string who = ""; int[] own = new[] { rig.Hips, rig.Spine1, rig.Spine2, rig.Chest, rig.Neck1, rig.Neck2, rig.Head }.Concat(rig.Limbs.SelectMany(l => new[] { l.Upper, l.Lower, l.End })).ToArray();
            for (int go = 240; go < 280; go += 13)
            {
                var w = new World(5); var m = w.Add(new Monster(sp, 0, 0, r)); var mv = new Mover(rig, sp); var g = new BodyChecks.Plane { H = (_, _) => Island.Plate }; var foot = new Vector3?[4]; var a = new Quaternion[rig.Names.Length]; var b = new Quaternion[rig.Names.Length]; float y = Island.Plate, vy = 0; bool air = false;
                for (int i = 0; i < go + (int)(96 * MathF.Sqrt(MathF.Max(1, r / 2))); i++)
                {
                    bool on = i >= go; float dir = act[0] == 's' && on ? 2.1f : 0; m.In.MoveX = MathF.Sin(dir); m.In.MoveZ = MathF.Cos(dir); m.In.Run = act[0] != 'w' || on; m.Step(w, World.Dt); w.Events.Clear(); if (act[0] == 'l' && i == go) { air = true; vy = 5 * MathF.Sqrt(r * MathF.Max(1, r / 20)); } if (air) { y += vy * World.Dt; vy -= Growth.Gravity(r) * World.Dt; if (y <= Island.Plate) { y = Island.Plate; air = false; } }
                    m.Y = y; m.Air = air; m.Vy = vy; m.Depth = 0; mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt);
                    foreach (int k in own) { if (on) { float d = MathF.Abs(Deg(b[k], mv.Pose.Turn[k]) - Deg(a[k], b[k])); if (d > pop) { pop = d; who = $"{rig.Names[k]}, {(i - go) / 60f:F2} s in"; } } a[k] = b[k]; b[k] = mv.Pose.Turn[k]; }
                    for (int k = 0; k < 4; k++) { var l = rig.Limbs[k]; if (!l.Walks) continue; if (!on || air || !mv.Planted(k)) { foot[k] = null; continue; } var p = mv.ToWorld(mv.Pose.P[l.End] + Vector3.Transform(l.Fore ? new(0, (sp == Species.Gormaul ? 0.046f : 0) - l.Home.Y, 0) : l.Ball, mv.Pose.Q[l.End])); if (foot[k] is { } was) far = MathF.Max(far, new Vector2(p.X - was.X, p.Z - was.Z).Length() / r); else foot[k] = p; }
                }
            }
            Check($"joins: {sp.ToString().ToUpper()} R {r}, {act}", pop < snap && far < drag, $"most a joint changes its speed in a 60th of a second {pop:F0} degrees (limit {snap:F0}; {who}), a standing foot is dragged {far:F2} R at worst ({drag:F2})");
        }
        foreach (var sp in Enum.GetValues<Species>()) { float far = 0, at = 0; foreach (float r in new[] { 0.6f, 1, 2, 4 }) { float d = Starts(root, sp, r); if (d > far) { far = d; at = r; } } Check($"joins: {sp.ToString().ToUpper()} sets off without dragging a foot, R 0.6 to 4", far < 0.3f, $"a standing foot is dragged {far:F2} R at worst, at R {at} (0.3)"); }
        foreach (var sp in Enum.GetValues<Species>()) { float far = 0, at = 0; foreach (float r in new[] { 8, 14, 40f }) { float d = Turns(root, sp, r); if (d > far) { far = d; at = r; } } Check($"joins: {sp.ToString().ToUpper()} turns half round over the foot that carries it, R 8 to 40", far < 0.45f, $"a standing foot is dragged {far:F2} R at worst, at R {at} (0.45)"); }
        foreach (var sp in Enum.GetValues<Species>()) { float far = 0, at = 0; foreach (float r in new[] { 2, 6, 7, 9f }) { float d = Starts(root, sp, r, run: true, still: false); if (d > far) { far = d; at = r; } } Check($"joins: {sp.ToString().ToUpper()} in a steady run holds its feet, R 2 to 9", far < 0.2f, $"dragged {far:F2} R at worst, at R {at} (0.2)"); }
        { float far = 0, at = 0; foreach (float r in new[] { 2, 6, 10, 14f }) { float d = Starts(root, Species.Gormaul, r, run: true); if (d > far) { far = d; at = r; } } Check("joins: GORMAUL sets off at a run without dragging a foot, R 2 to 14", far < 0.3f, $"dragged {far:F2} R at worst, at R {at} (0.3)"); }
        foreach (var sp in Enum.GetValues<Species>())
        {
            { var a = Leaps(root, sp, 2); var b = Leaps(root, sp, 60); Check($"joins: {sp.ToString().ToUpper()} gathers itself before a leap, a giant longer and deeper", a.stays > 0.08f && a.gathers > 0.03f && b.stays > 1.5f * a.stays && b.gathers > 1.5f * a.gathers, $"R 2 its feet stay for {a.stays:F2} s and the hips go down {a.gathers:F2} R, R 60 {b.stays:F2} s and {b.gathers:F2} R"); }
            var small = Lands(root, sp, 2); var big = Lands(root, sp, 100); Check($"joins: {sp.ToString().ToUpper()} lands heavier and slower the larger it is", big.dip > 1.4f * small.dip && big.at > 4 * small.at, $"R 2 goes down {small.dip:F2} R, lowest after {small.at:F2} s; R 100 {big.dip:F2} R, {big.at:F2} s");
            if (sp is Species.Deepmaw or Species.Ferrox) { float a = Hangs(root, sp, 4, 1.05f), b = Hangs(root, sp, 4, 2.1f), c = Hangs(root, sp, 1, 1.05f); float d = MathF.Max(Hangs(root, sp, 4, MathF.PI - 0.001f), Hangs(root, sp, 4, 0.001f - MathF.PI)); Check($"joins: {sp.ToString().ToUpper()} does not hang in the air when it starts off to one side", MathF.Max(MathF.Max(a, d), MathF.Max(b, c)) < 0.36f, $"no foot down for {a:F2} s at R 4 and 60 degrees, {b:F2} s at 120, {d:F2} s at a half turn either way, {c:F2} s at R 1"); }
        }
    }
    /// <summary>It stands, turns half round and stops: how far a foot that stands is dragged (R).</summary>
    static float Turns(string root, Species sp, float r)
    {
        var rig = BodyChecks.Load($"{root}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb", sp); float far = 0; for (int go = 600; go < 650; go += 22)
        {
            var w = new World(5); var m = w.Add(new Monster(sp, 0, 0, r)); var mv = new Mover(rig, sp); var g = new BodyChecks.Plane { H = (_, _) => Island.Plate }; var foot = new Vector3?[4]; bool there = false; int all = go + (int)(200 * MathF.Sqrt(r / 4));
            for (int i = 0; i < all; i++)
            {
                there |= MathF.Abs(m.Yaw) > MathF.PI - 0.15f; m.In = default; if (i >= go && !there) { m.In.MoveX = 0.001f; m.In.MoveZ = -1; } m.Step(w, World.Dt); w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; float was0 = m.PrevYaw; mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt); bool spins = MathF.Abs(MathF.IEEERemainder(m.Yaw - was0, MathF.Tau)) > MathF.PI / 60; /* half a turn a second */
                for (int k = 0; k < 4; k++) { var l = rig.Limbs[k]; if (!l.Walks) continue; if (i < go || spins || !mv.Planted(k)) { foot[k] = null; continue; } var p = mv.ToWorld(mv.Pose.P[l.End] + Vector3.Transform(l.Fore ? new(0, (sp == Species.Gormaul ? 0.046f : 0) - l.Home.Y, 0) : l.Ball, mv.Pose.Q[l.End])); if (foot[k] is { } was) far = MathF.Max(far, new Vector2(p.X - was.X, p.Z - was.Z).Length() / r); else foot[k] = p; }
            }
        }
        return far;
    }
    /// <summary>It stands, then walks straight ahead: how far a foot that stands is dragged in the first second and a half (R), the worst of five moments to begin.</summary>
    static float Starts(string root, Species sp, float r, bool run = false, bool still = true)
    {
        var rig = BodyChecks.Load($"{root}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb", sp); float far = 0; for (int go = 240; go < 290; go += 11)
        {
            var w = new World(5); var m = w.Add(new Monster(sp, 0, 0, r)); var mv = new Mover(rig, sp); var g = new BodyChecks.Plane { H = (_, _) => Island.Plate }; var foot = new Vector3?[4];
            for (int i = 0; i < go + 100; i++)
            {
                m.In = default; m.In.Run = run; if (i >= go || !still) m.In.MoveZ = 1; m.Step(w, World.Dt); w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt);
                for (int k = 0; k < 4; k++) { var l = rig.Limbs[k]; if (!l.Walks) continue; if (i < go || !mv.Planted(k)) { foot[k] = null; continue; } var p = mv.ToWorld(mv.Pose.P[l.End] + Vector3.Transform(l.Fore ? new(0, (sp == Species.Gormaul ? 0.046f : 0) - l.Home.Y, 0) : l.Ball, mv.Pose.Q[l.End])); if (foot[k] is { } was) far = MathF.Max(far, new Vector2(p.X - was.X, p.Z - was.Z).Length() / r); else foot[k] = p; }
            }
        }
        return far;
    }
    /// <summary>Seconds without a foot on the ground, the longest stretch, of a start that goes off to one side.</summary>
    static float Hangs(string root, Species sp, float r, float side)
    {
        var rig = BodyChecks.Load($"{root}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb", sp); var w = new World(5); var m = w.Add(new Monster(sp, 0, 0, r)); var mv = new Mover(rig, sp); var g = new BodyChecks.Plane { H = (_, _) => Island.Plate }; int gone = 0, most = 0;
        for (int i = 0; i < 240; i++) { m.In = default; if (i > 60) { m.In.MoveX = MathF.Sin(side); m.In.MoveZ = MathF.Cos(side); } m.Step(w, World.Dt); w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt); gone = mv.Feet[0].Down || mv.Feet[1].Down ? 0 : gone + 1; most = Math.Max(most, gone); }
        return most / 60f;
    }
    /// <summary>A leap with the speed the rules give it: how long the feet stay on the ground, and how far the hips go down first (R). The rules throw the body up at once.</summary>
    static (float stays, float gathers) Leaps(string root, Species sp, float r)
    {
        var rig = BodyChecks.Load($"{root}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb", sp); var w = new World(5); var m = w.Add(new Monster(sp, 0, 0, r)); var mv = new Mover(rig, sp); var g = new BodyChecks.Plane { H = (_, _) => Island.Plate }; float y = 0, vy = 0, h0 = 0, low = 0, stays = 0; bool up = false;
        for (int i = 0; i < 360; i++)
        {
            m.In = default; m.Step(w, World.Dt); w.Events.Clear(); if (i == 300) vy = MathF.Sqrt(2 * Growth.Gravity(r) * (0.9f * r + 0.5f * Growth.Small(r))); if (i >= 300) { y += vy * World.Dt; vy -= Growth.Gravity(r) * World.Dt; } m.Y = Island.Plate + y; m.Air = i >= 300; m.Vy = vy; m.Depth = 0; mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt);
            float h = mv.Pose.P[rig.Hips].Y + y / r, foot = 9; for (int k = 0; k < 2; k++) { var l = rig.Limbs[k]; foot = MathF.Min(foot, (mv.ToWorld(mv.Pose.P[l.End] + Vector3.Transform(l.Ball, mv.Pose.Q[l.End])).Y - Island.Plate) / r); } if (i == 299) h0 = h; if (i < 300 || vy < 0) continue; low = MathF.Max(low, h0 - h); up |= foot > 0.06f; if (!up) stays = (i - 299) / 60f;
        }
        return (stays, low);
    }
    static (float dip, float at) Lands(string root, Species sp, float r)
    {
        var rig = BodyChecks.Load($"{root}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb", sp); var w = new World(5); var m = w.Add(new Monster(sp, 0, 0, r)); var mv = new Mover(rig, sp) { Small = -2 }; var g = new BodyChecks.Plane { H = (_, _) => Island.Plate }; float y = Island.Plate, vy = 0, stood = 0, low = 9, at = 0; bool air = false; int down = 0;
        for (int i = 0; i < 1200; i++)
        {
            m.In = default; m.Step(w, World.Dt); w.Events.Clear(); if (i == 300) { air = true; vy = 5 * MathF.Sqrt(r * MathF.Max(1, r / 20)); } if (air) { y += vy * World.Dt; vy -= Growth.Gravity(r) * World.Dt; if (y <= Island.Plate) { y = Island.Plate; air = false; down = i; } }
            m.Y = y; m.Air = air; m.Vy = vy; m.Depth = 0; mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt); float h = mv.Pose.P[rig.Hips].Y; if (i == 299) stood = h; if (down > 0 && i < down + 240 && h < low) { low = h; at = (i - down) / 60f; }
        }
        return (stood - low, at);
    }
}
