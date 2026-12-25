using System; using System.Collections.Generic; using System.IO; using System.Numerics; using Deepmaw.Core; using Deepmaw.Core.Body; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>Does a foot slide while it stands? From touching down to lifting off: how far the sole gets from where it came down, against the length of a step of that monster (kaiju lane).</summary>
static class StepChecks
{
    /// <summary>Flat, uphill and downhill (19 degrees), stairs of 0.12 bodies, and the heaps of a ruin.</summary>
    sealed class Flat : IGround
    {
        public string Act; public float R; public float HeightAt(float x, float z, float y) => Island.Plate + R * (Act switch { "uphill" => 0.35f * z / R, "downhill" => -0.35f * z / R, "across" => 0.3f * x / R, "stairs" => 0.12f * MathF.Floor(z / (0.9f * R)), "ruins" => 0.16f * (MathF.Sin(2.3f * x / R + 1) * MathF.Sin(1.7f * z / R) + 0.6f * MathF.Sin(3.9f * z / R + 0.7f * x / R)), _ => 0 });
    }
    static readonly string[] Acts = { "walk", "run", "turn", "about", "spin", "stop", "uphill", "downhill", "across", "stairs", "ruins" };
    public static void Run()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory); while (d != null && !Directory.Exists(Path.Combine(d.FullName, "assets/kaiju"))) d = d.Parent; if (d == null) { Check("steps: models found", false, ""); return; }
        foreach (var sp in Enum.GetValues<Species>()) foreach (float r in new[] { 1f, 12, 300 }) { var rig = BodyChecks.Load($"{d.FullName}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb", sp); float step = 0; foreach (string act in Acts) One(sp, rig, r, act, ref step); }
    }
    static void One(Species sp, Rig rig, float r, string act, ref float step)
    {
        var w = new World(5); var m = w.Add(new Monster(sp, 0, 0, r)); var mv = new Mover(rig, sp); var g = new Flat { Act = act, R = r }; int legs = sp is Species.Gormaul or Species.Skritch ? 4 : 2; var from = new Vector3[4]; var before = new Vector3[4]; var landed = new Vector3[4]; var stood = new bool[4]; var known = new bool[4]; var far = new float[4]; var stands = new List<float>(); float strides = 0; int count = 0;
        float unit = MathF.Sqrt(MathF.Max(1, r)); int warm = (int)(60 * MathF.Min(20, 3 * unit)), dur = (int)(60 * MathF.Min(60, 5 * unit)); float worstAt = 0, worst = 0, hover = 0, sunk = 0; int all = 0, floats = 0, digs = 0;
        for (int i = 0; i < warm + dur; i++)
        {
            bool on = i >= warm; float t = (i - warm) / (float)dur; m.In.MoveX = 0; m.In.MoveZ = 1; m.In.Run = act == "run"; float a = act switch { "turn" => on ? 2.5f * t : 0, "about" => on ? MathF.PI : 0, _ => 0 }; m.In.MoveX = MathF.Sin(a); m.In.MoveZ = MathF.Cos(a); if (act == "stop" && on) m.In.MoveX = m.In.MoveZ = 0; if (act == "spin") { m.In.MoveZ = 0; m.In.MoveX = on ? t < 0.5f ? 1 : -1 : 0; }
            m.Step(w, World.Dt); w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; mv.Update(m, g, m.X, g.HeightAt(m.X, m.Z, 0), m.Z, m.Yaw, m.R, World.Dt);
            for (int k = 0; k < legs; k++)
            {
                var l = rig.Limbs[k]; ref var f = ref mv.Feet[k]; var ball = mv.ToWorld(mv.Pose.P[l.End] + Vector3.Transform(l.Fore ? new Vector3(0, -l.Home.Y, 0) : f.Roll < 0 ? new Vector3(0, -l.Home.Y, 0) /* it stands on its heel */ : l.Ball, mv.Pose.Q[l.End]));
                bool rough = act is "uphill" or "downhill" or "across" or "stairs" or "ruins"; float gap = (ball.Y - g.HeightAt(ball.X, ball.Z, 0)) / r; bool rests = (rough || gap < 0.06f) && (k < 2 || mv.Bored <= 0 && mv.Planted(k)); if (rough && on && f.Down) { hover = MathF.Max(hover, gap); sunk = MathF.Min(sunk, gap); all++; if (gap > 0.1f) floats++; if (gap < -0.1f) digs++; } /* a hand that beats the breast, washes the snout or scratches is not standing */ if (f.Down && stood[k] && on && rests) far[k] += new Vector2(ball.X - before[k].X, ball.Z - before[k].Z).Length() * ((f.Roll < 0) == heel[k] ? 1 : 0);
                if (f.Down && !stood[k]) { if (known[k] && act == "walk" && on) { strides += new Vector2(ball.X - landed[k].X, ball.Z - landed[k].Z).Length(); count++; } landed[k] = ball; known[k] = true; far[k] = 0; }
                if ((!f.Down || i == warm + dur - 1) && stood[k] && on) { if (Environment.GetEnvironmentVariable("TRACE") == $"{sp},{r},{act}" && far[k] / r > 0.05f * step) Console.WriteLine($"  END {(i - warm) / 60f:F2} s foot {k} sum {far[k] / r:F2}, landed at {landed[k]}, now {before[k]}"); stands.Add(far[k] / r); if (far[k] / r > worst) { worst = far[k] / r; worstAt = (i - warm) / 60f; } }
                if (Environment.GetEnvironmentVariable("TRACE") == $"{sp},{r},{act}" && on && f.Down && stood[k] && rests && new Vector2(ball.X - before[k].X, ball.Z - before[k].Z).Length() / r > 0.004f * step && (f.Roll < 0) == heel[k]) Console.WriteLine($"  {(i - warm) / 60f:F2} s foot {k} moves (sum {far[k] / r:F2}) {new Vector2(ball.X - before[k].X, ball.Z - before[k].Z).Length() / r:F4} R, its place is {new Vector2(ball.X - f.At.X, ball.Z - f.At.Z).Length() / r:F3} off, roll {f.Roll:F2}, foot yaw {f.Yaw:F2} body {mv.Yaw:F2}, since {f.Since:F2}"); before[k] = ball; stood[k] = f.Down; heel[k] = f.Roll < 0;
            }
        }
        if (act == "walk") step = strides / MathF.Max(1, count) / r; stands.Sort(); int over = 0; foreach (float x in stands) if (x > 0.05f * step) over++; float mid = stands.Count > 0 ? stands[stands.Count / 2] : 0;
        Check($"steps: {sp.ToString().ToUpper()} R {r} {act}: a standing foot does not slide", stands.Count > 0 && worst <= (act is "about" or "spin" ? 0.16f : act is "uphill" or "downhill" or "across" or "stairs" or "ruins" ? 0.1f /* turning on the spot: before 2026-12-24 up to 0.77 */ : 0.05f) * step, $"most {100 * worst / step:F1} % of a step of {step:F2} R ({worstAt:F1} s in), the middle one {100 * mid / step:F1} %, {over} of {stands.Count} over 5 %{(all > 0 ? $"; highest over the ground {hover:F2} R, deepest in it {sunk:F2} R, more than 0.1 R over it {100 * floats / all} %, in it {100 * digs / all} % of the time" : "")}");
    }
    static readonly bool[] heel = new bool[4];
}
