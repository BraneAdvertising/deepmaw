using System; using System.Linq; using System.Threading.Tasks; using Deepmaw.Core; using Deepmaw.Core.Ai; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes;
/// <summary>Do the four species fight in four ways? Each against DEEPMAW's kind of rival, 40 fights; what it does, per minute.  `-- character`</summary>
static class Character
{
    public readonly record struct Ways(float Far, float Rays, float Rams, float Steals, float Waits, float Bites, float Away);
    static Ways One(Species x, uint seed)
    {
        var w = new World(seed); var b = new Brawl(); w.Systems.Add(b); var foe = x == Species.Deepmaw ? Species.Gormaul : Species.Deepmaw; var a = w.Add(new Monster(x, 0, 0, 6)); var v = w.Add(new Monster(foe, 0, 40, 6, MathF.PI)); foreach (var m in w.Monsters) { m.Powers.SetLevel(Power.Dash, 1); m.Powers.SetLevel(Power.Sweep, 1); m.Powers.SetLevel(Power.Ray, 1); b.Enter(m, Skill.Of(Level.Normal), true); } b.Fight(0, 1); b.Fight(1, 0);
        float far = 0, t = 0, rays = 0, rams = 0, steals = 0, waits = 0, bites = 0, away = 0;
        for (int i = 0; i < 60 * 60; i++)
        {
            w.Step(); foreach (var e in w.Events) { if (e.Actor != 0) continue; if (e.Kind == EventKind.Ray) rays++; if (e.Kind == EventKind.Bite) bites++; if (e.Kind == EventKind.Eat && (FoodKind)w.Food.Kind[e.Target] == FoodKind.Debris) steals++; if (e.Kind == EventKind.Dash) rams++; } w.Events.Clear();
            for (int k = 0; k < 2; k++) if (b[k].Health < 0.5f) b.Heal(k, 0.5f); v.Toward(a.X, a.Z, out float dx, out float dz); float d = MathF.Sqrt(dx * dx + dz * dz) / Tuning.Reach(a.R, v.R); far += d; t++; if (a.SpeedNow < 0.1f * a.Speed && b[0].Able && !b[0].Busy && b[0].RayTime <= 0) waits++; if (d > 1.6f) away++;
        }
        return new(far / t, rays, rams, steals, waits / t, bites, away / t);
    }
    public static Ways Of(Species x) { var r = new Ways[40]; Parallel.For(0, 40, i => r[i] = One(x, (uint)i + 1)); return new(r.Average(q => q.Far), r.Average(q => q.Rays), r.Average(q => q.Rams), r.Average(q => q.Steals), r.Average(q => q.Waits), r.Average(q => q.Bites), r.Average(q => q.Away)); }
    public static void Print() { foreach (Species x in Enum.GetValues<Species>()) { var q = Of(x); Console.WriteLine($"{x,-8} distance {q.Far:F2} reach, beyond 1.6 {q.Away:P0}, stands {q.Waits:P0}, a minute: bites {q.Bites:F1}, rays {q.Rays:F1}, leaps {q.Rams:F1}, pieces of flesh eaten {q.Steals:F1}"); } }
    public static void Run(Action<string, bool, string> Check)
    {
        var d = Of(Species.Deepmaw); var f = Of(Species.Ferrox); var g = Of(Species.Gormaul); var s = Of(Species.Skritch);
        Check("character: FERROX keeps its distance and fires", f.Away > 2 * d.Away && f.Rays > 2 * d.Rays, $"beyond 1.6 reach {f.Away:P0} of the time, DEEPMAW {d.Away:P0}; rays a minute {f.Rays:F1} and {d.Rays:F1}");
        Check("character: GORMAUL stands and charges", g.Waits > 1.5f * d.Waits && g.Rams > 1.8f * d.Rams, $"stands {g.Waits:P0}, DEEPMAW {d.Waits:P0}; leaps a minute {g.Rams:F1} and {d.Rams:F1}"); Check("character: SKRITCH steals the flesh", s.Steals > 1.8f * d.Steals, $"{s.Steals:F1} pieces a minute, DEEPMAW {d.Steals:F1}");
    }
}
