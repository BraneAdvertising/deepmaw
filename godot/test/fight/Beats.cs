using Deepmaw.Core.Ai; using Deepmaw.Core.Modes; using System; using Deepmaw.Core; using Deepmaw.Core.Combat;
/// <summary>Each of the three big moves of a person beats one that can be seen coming (Openings.cs): sweep a leap, leap a ray, ray a sweep; and the same move without that brings less. `-- beats`.</summary>
static class Beats
{
    /// <summary>The rival does one thing, the person another some time later. What each bar lost, and whether the rival was dazed and the person was.</summary>
    static (float foe, float me, bool dazed, bool hurt, int answers) Play(float r, Species hero, string mine, float after, string his, float gap, bool person = true)
    {
        var w = new World(3); var b = new Brawl(); w.Systems.Add(b); var foe = hero == Species.Gormaul ? Species.Deepmaw : Species.Gormaul;
        Monster New(Species q, float z, float yaw, bool me) { var m = w.Add(new Monster(q, 0, z, 0.8f * r, yaw) { IsPlayer = me, R = r, PeakR = r, Mass = Growth.MassOf(r), Form = Growth.Form(r) }); foreach (var p in new[] { Power.Sweep, Power.Dash, Power.Ray }) m.Powers.SetLevel(p, 1); return m; }
        var A = New(hero, r, 0, person); var V = New(foe, r + gap * r, MathF.PI, false); b.Enter(A, Skill.Of(Level.Normal), !person); b.Enter(V, Skill.Of(Level.Normal), true); var a = b[A.Id]; var v = b[V.Id]; bool dazed = false, hurt = false; int k = (int)(60 * after);
        for (int i = 0; i < 60 * 4; i++)
        {
            A.In = default; V.In = default; A.In.AimYaw = 0; V.In.AimYaw = MathF.PI; v.Warns = 0; Do(A, mine, i - 20 - k, false); Do(V, his, i - 20, true); w.Step(); w.Events.Clear(); dazed |= v.Stun > 0; hurt |= a.Stun > 0; if (i > 20 + 60 * 2.4f * Tuning.SizeTime(r)) break;
        }
        return (1 - v.Health, 1 - a.Health, dazed, hurt, b.Counters[A.Id]);
        void Do(Monster m, string what, int i, bool rival)
        {
            if (what == "sweep" && i == 0) m.In.Sweep = true; else if (what == "leap" && i == 0) { m.In.Dash = true; m.In.MoveZ = rival ? -1 : 1; } else if (what == "ray" && i >= 0 && i < 90) m.In.Breath = true;
            else if (what == "breath" && i >= 0 && i < 150) { v.Warns = 0.5f; v.Coming = Coming.Ray; }
        }
    }
    static readonly (string mine, string his, float gap, float after)[] Pairs = { ("sweep", "leap", 3.2f, 0), ("leap", "breath", 3.2f, 0.3f), ("leap", "ray", 3.2f, 0.1f), ("ray", "sweep", 3.4f, 0) };
    public static void Print()
    {
        foreach (float r in new[] { 1f, 8, 20, 100 }) foreach (var (mine, his, gap, after) in Pairs) { string line = $"R {r,3} {mine} against {his}:"; foreach (var s in Enum.GetValues<Species>()) { var q = Play(r, s, mine, after, his, gap); var none = Play(r, s, mine, after, "stands", gap); line += $"  {s} {100 * q.foe:F0}/{100 * q.me:F0} (stands {100 * none.foe:F0}/{100 * none.me:F0}){(q.dazed ? " dazed" : "")}{(q.answers > 0 ? "" : " NO ANSWER")}"; } Console.WriteLine(line); }
    }
    public static void Run(Action<string, bool, string> check)
    {
        foreach (var (mine, his, gap, after) in Pairs)
        {
            string bad = ""; int n = 0; foreach (float r in new[] { 1f, 8, 20, 100 }) foreach (var s in Enum.GetValues<Species>()) { n++; var q = Play(r, s, mine, after, his, gap); if (q.answers == 0 || !q.dazed || q.foe <= q.me) bad += $" {s} at R {r}: {100 * q.foe:F0}/{100 * q.me:F0}"; }
            check($"a person's {mine} beats a {his}", bad == "", bad == "" ? $"{n} of {n}: an answer into an opening, and dazed" : bad);
        }
        var c = Play(8, Species.Deepmaw, "sweep", 0, "leap", 3.2f, false); check("computers among themselves keep the old rules", c.answers == 0, $"{c.answers} answers");
    }
}
