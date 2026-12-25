// Does the world stand still when a giant walks? bash tools/port/wobble.sh  (godot/demo/wobble.tscn). The real game with a hero of --r that walks; in every picture the places on the screen (points of 1080) of things that do not move are worked out
// in 64 bits: ground at several distances, the horizon, a cloud. What is left after a smooth path (a parabola through nine pictures) is the wobble.
//   --r=19000 --secs=6 ; prints WOBBLE lines; FAIL when a point wobbles more than --most=0.5 (root of the mean square)
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Deepmaw;

public partial class WobbleDemo : Node3D
{
    Main main; Deck deck; Camera3D cam; double from = -1; readonly List<string> names = new(); readonly List<(double x, double z, double up)> at = new(); readonly List<List<Vector2>> seen = new(); readonly List<double[]> rest = new(); int steps; string dump;
    public override void _Ready() { ProcessPriority = 100; AddChild(main = new Main { Name = "Main" }); dump = Main.Arg("dump"); main.World.Systems.Add(new Ear { Hear = w => { foreach (var e in w.Events) if (e.Actor == main.Player.Id) { if (e.Kind == Core.EventKind.Step) steps++; else if (w.Time > 2 && Main.Arg("tell") != null) GD.Print($"EVENT {w.Time:F2} {e.Kind} {e.Size / main.Player.R:F2} R"); } } }); }
    sealed class Ear : Core.ISystem { public Action<Core.World> Hear; public void Step(Core.World w, float dt) => Hear(w); }
    /// <summary>Ball.Of in 64 bits.</summary>
    static (double x, double y, double z) Of(double x, double y, double z)
    {
        double k = Ball.K; if (k <= 0) return (x, y, z); double ox = x - Ball.At.X, oz = z - Ball.At.Y, d = Math.Sqrt(ox * ox + oz * oz), a = Math.Min(d * k, Math.PI), s = Math.Sin(a), g = Math.Sin(a / 2), m = s * (1 / k + y) / Math.Max(d, 1e-9); return (Ball.At.X + ox * m, y * Math.Cos(a) - 2 * g * g / k, Ball.At.Y + oz * m);
    }
    Vector2 Screen((double x, double y, double z) p)
    {
        var t = cam.GlobalTransform; double dx = p.x - t.Origin.X, dy = p.y - t.Origin.Y, dz = p.z - t.Origin.Z; double A(Vector3 v) => dx * v.X + dy * v.Y + dz * v.Z; double f = 540 / Math.Tan(cam.Fov * Math.PI / 360), w = -A(t.Basis.Z); return new((float)(f * A(t.Basis.X) / w), (float)(f * A(t.Basis.Y) / w));
    }
    public override void _Process(double delta)
    {
        if (main.Loading || Quality.It is { Warming: true } || main.World.Time < 0.05f) return; cam = GetViewport().GetCamera3D(); if (cam == null) return; deck ??= main.FindChildren("*", "", true, false).OfType<Deck>().FirstOrDefault(); var h = main.Player; double T = main.World.Time;
        if (T < 2) return; if (from < 0)
        {
            from = T; double yaw = ((ChaseCamera)cam).Yaw, arm = ((ChaseCamera)cam).Arm, far = Math.Sqrt(2 * cam.GlobalPosition.Y / Math.Max(Ball.K, 1e-9)); if (Ball.K <= 0) far = 40 * arm;
            void Add(string n, double d, double up) { names.Add(n); at.Add((h.X + Math.Sin(yaw + 0.25) * d, h.Z + Math.Cos(yaw + 0.25) * d, up)); seen.Add(new()); }
            Add("ground, 2 arms", 2 * arm, 0); Add("ground, 5 arms", 5 * arm, 0); Add("half way to the horizon", 0.5 * far, 0); Add("horizon", 0.93 * far, 0); Add("cloud near", 0.25 * far, 1); Add("cloud half way", 0.5 * far, 1);
        }
        double top = deck != null ? deck.GlobalPosition.Y : 0; for (int i = 0; i < at.Count; i++) seen[i].Add(Screen(Of(at[i].x, at[i].up * top, at[i].z)));
        rest.Add(new double[] { T, h.R, ((ChaseCamera)cam).Arm, cam.GlobalPosition.X, cam.GlobalPosition.Y, cam.GlobalPosition.Z, Ball.K, top, h.Y, h.X, h.Z }); if (T - from < Main.ArgF("secs", 6)) return;
        double most = Main.ArgF("most", 0.5f); bool bad = false; double go = Math.Sqrt(Math.Pow(rest[^1][9] - rest[0][9], 2) + Math.Pow(rest[^1][10] - rest[0][10], 2));
        GD.Print($"WALK R {rest[0][1]:F0} to {rest[^1][1]:F0}, {go / h.R / (rest[^1][0] - rest[0][0]):F2} R a second, {steps} steps, eye {cam.GlobalPosition.Y:F0} m up, clouds at {top:F0} m, {rest.Count} pictures");
        for (int i = 0; i < at.Count; i++) { var (rms, worst) = Off(k => seen[i][k], seen[i].Count); bool w = rms > most; bad |= w; GD.Print($"WOBBLE {names[i],-26} {rms,8:F2} points, at most {worst,8:F2}{(w ? "  FAIL" : "")}"); }
        void Part(string n, int c, double by) { var (rms, worst) = Off(k => new Vector2((float)((rest[k][c] - rest[0][c]) / by), 0), rest.Count); GD.Print($"PART   {n,-26} {rms:E2}, at most {worst:E2}"); } double a0 = rest[0][2];
        Part("eye, sideways / arm", 3, a0); Part("eye, height / arm", 4, a0); Part("arm / arm", 2, a0); Part("bend of the ball / itself", 6, Math.Max(rest[0][6], 1e-30)); Part("height of clouds / itself", 7, Math.Max(rest[0][7], 1)); Part("hero, height / R", 8, h.R); Part("hero, way / R", 9, h.R);
        if (dump != null) System.IO.File.WriteAllLines(dump, rest.Select((r, k) => string.Join("\t", r.Select(v => v.ToString("R", System.Globalization.CultureInfo.InvariantCulture))) + "\t" + string.Join("\t", seen.Select(s => $"{s[k].X:F3}\t{s[k].Y:F3}"))));
        GD.Print($"RESULT {(bad ? "FAIL" : "PASS")} R {h.R:F0}"); OS.Kill(OS.GetProcessId());
    }
    /// <summary>What nine pictures in a row are off the parabola that fits them best, for the middle one.</summary>
    static (double rms, double worst) Off(Func<int, Vector2> p, int n)
    {
        double[] w = { -21, 14, 39, 54, 59, 54, 39, 14, -21 }; double sum = 0, worst = 0; int c = 0; for (int k = 4; k + 4 < n; k++) { double x = 0, y = 0; for (int j = 0; j < 9; j++) { var q = p(k - 4 + j); x += q.X * w[j] / 231; y += q.Y * w[j] / 231; } var m = p(k); double d = Math.Sqrt((m.X - x) * (m.X - x) + (m.Y - y) * (m.Y - y)); sum += d * d; worst = Math.Max(worst, d); c++; } return (Math.Sqrt(sum / Math.Max(c, 1)), worst);
    }
}
