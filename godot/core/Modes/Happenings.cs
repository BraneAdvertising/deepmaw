using System;

namespace Deepmaw.Core.Modes;

/// <summary>A core that glows in a street. Whoever eats it grows faster for a while.</summary>
public sealed class Prize { public int Id, Food; public float X, Z, Left, Size; public bool Fits(Monster m) => Size <= 0.98f * m.MaxFood && Size > 0.05f * m.R; }
public enum Dare { Eat, Grow }

/// <summary>One thing at a time that is worth changing direction for, a pause between two (web: js/events.js): a prize everybody can run for, a bounty on a worn-out rival, a dare against the clock.</summary>
public sealed class Happenings
{
    public const float GapMin = 34, GapMax = 56, PrizeTime = 55, BountyTime = 60, BoostTime = 24, FoeBoost = 1.25f;
    readonly Match g; float next; int n; bool prizeLast; float left, from, goal; Dare dare; int bounty = -1; bool daring; readonly float[] times = new float[16]; readonly float[] by = new float[16];
    public Prize Prize { get; private set; }
    public int Bounty => bounty;
    public float Left => left;
    public int Won, Offered;
    /// <summary>The running dare, or null: what, how far, and how far it has to go (things, or a share of growth).</summary>
    public (Dare Kind, float Now, float Goal)? Running => daring ? (dare, MathF.Max(0, dare == Dare.Eat ? g.Hero.Eaten - from : g.Hero.R / from - 1), goal) : null;
    public Happenings(Match m) { g = m; next = m.Setup.Kind switch { ModeKind.Feast => 22, ModeKind.Duel => 55, _ => 42 }; Array.Fill(by, 1); }
    float Boost => g.Setup.Kind switch { ModeKind.Feast => 1.7f, ModeKind.Duel => 1.25f, _ => 1.5f };
    /// <summary>What the digestion of this monster is multiplied by right now; the match applies it after the mind has set the rest.</summary>
    public float Of(int id) => by[id];

    public void Step(World w, float dt)
    {
        for (int i = 0; i < w.Monsters.Count; i++) if (times[i] > 0 && (times[i] -= dt) <= 0) by[i] = 1; g.Hero.GrowthMul = by[g.Hero.Id];
        if (Prize != null) { PrizeStep(w, dt); return; } if (bounty >= 0) { BountyStep(w, dt); return; } if (daring) { DareStep(w, dt); return; }
        if (g.Elapsed < next) return; Offered++; if (Weak(w)) return; prizeLast = !prizeLast; if (prizeLast ? Lay(w) : Ask(w)) return; prizeLast = !prizeLast; next = g.Elapsed + 6;
    }
    /// <summary>"core", "bounty" or "dare" at once, whatever ran before (core/Play/Cheats.cs). False: there is no place or nobody for it.</summary>
    public bool Call(World w, string what)
    {
        Done(w); Offered++; if (what == "dare") return Ask(w); if (what == "core") return Lay(w); float bd = 1e38f; int at = -1; var P = g.Hero; foreach (var q in g.Minds) if (q.M.Alive) { float d = (q.M.X - P.X) * (q.M.X - P.X) + (q.M.Z - P.Z) * (q.M.Z - P.Z); if (d < bd) { bd = d; at = q.M.Id; } }
        if (at < 0) return false; bounty = at; left = BountyTime; g.Tell(News.Bounty, at); return true;
    }
    void Done(World w) { Prize = null; bounty = -1; daring = false; next = g.Elapsed + w.Rng.Range(GapMin, GapMax); }

    bool Lay(World w)
    {
        var P = g.Hero; float best = 1e9f, bx = 0, bz = 0; for (int i = 0; i < (w.Town != null ? 160 : 40); i++)
        {
            float a = w.Rng.Range(0, Num.Tau), t = w.Rng.Range(6, 17), x = P.X + MathF.Sin(a) * t * P.Speed, z = P.Z + MathF.Cos(a) * t * P.Speed; if (w.Island.Inland(x, z) < 20) continue; if (w.Town != null) { /* on a street among houses: it draws everybody into the city */ x = Math.Clamp(x, -300, 300); z = Math.Clamp(z, -330, 330); if (!w.Town.Paved(x, z) || !w.Town.House(x, z, 60, out _, out _, out _)) continue; } else x = MathF.Round(x / Scatter.Block) * Scatter.Block; if (w.Island.Inland(x, z) < 20) continue;
            float s = MathF.Abs(t - 12); foreach (var q in g.Minds) if (q.M.Alive) s += 0.35f * MathF.Abs(MathF.Sqrt((x - q.M.X) * (x - q.M.X) + (z - q.M.Z) * (z - q.M.Z)) / q.M.Speed - 1.15f * t); if (s < best) { best = s; bx = x; bz = z; }
        }
        if (best > 80) return false; float size = Math.Clamp(0.7f * P.R, 0.3f, 6); int f = w.Food.Add(FoodKind.Debris, bx, w.Island.HeightAt(bx, bz), bz, 0, size, 0.4f);
        Prize = new Prize { Id = ++n, Food = f, X = bx, Z = bz, Left = PrizeTime, Size = size }; for (int i = 0; i < 12; i++) { float x = bx + w.Rng.Range(-9, 9), z = bz + w.Rng.Range(-9, 9); w.Food.Add(FoodKind.Debris, x, w.Island.HeightAt(x, z), z, 0, size * w.Rng.Range(0.3f, 0.7f), 0.3f); } g.Tell(News.CoreLies, -1, -1, size); return true;
    }
    void PrizeStep(World w, float dt)
    {
        var p = Prize; if (!w.Food.Alive[p.Food])
        {
            int who = -1; float bd = 1e9f; foreach (var m in w.Monsters) if (m.Alive) { float d = MathF.Sqrt((m.X - p.X) * (m.X - p.X) + (m.Z - p.Z) * (m.Z - p.Z)) / m.R; if (d < bd) { bd = d; who = m.Id; } }
            if (who >= 0) { bool me = who == g.Hero.Id; by[who] = me ? Boost : FoeBoost; times[who] = BoostTime; if (me) { Won++; g.Brawl.Heal(who, 0.35f); foreach (var q in g.Minds) if (q.Wish == Wish.Prize) q.Bear(who, 0.5f); } g.Tell(News.CoreEaten, who); } Done(w); return;
        }
        if ((p.Left -= dt) <= 0) { g.Tell(News.CoreCold); Done(w); }
    }
    bool Weak(World w)
    {
        if (!g.Open) return false; float bs = 0.6f; foreach (var q in g.Minds) { if (!q.M.Alive || q.M.Id == bounty) continue; float k = g.Hero.R / q.M.R, hp = g.Brawl.Health(q.M.Id), s = (hp < 0.35f ? 1.2f - hp : 0) + (k > 1.5f ? 0.5f * k : 0); if (k > 0.85f && s > bs) { bs = s; bounty = q.M.Id; } }
        if (bounty < 0) return false; left = BountyTime; g.Tell(News.Bounty, bounty); return true;
    }
    void BountyStep(World w, float dt) { var m = w.Monsters[bounty]; if (!m.Alive) { int by = g.By[bounty] - 1; if (by == g.Hero.Id || by >= 0 && by == g.Second?.Id) /* any kill of the hero counted, even when another rival swallowed this one */ { Won++; g.Tell(News.BountyPaid, bounty); } Done(w); } else if ((left -= dt) <= 0) { g.Tell(News.BountyLost, bounty); Done(w); } }
    bool Ask(World w) { var P = g.Hero; dare = (Dare)w.Rng.Int(P.R < 12 ? 2 : 1); if (P.R >= 12) dare = Dare.Grow; goal = dare == Dare.Eat ? (P.R < 3 ? 15 : 25) : 0.12f; from = dare == Dare.Eat ? P.Eaten : P.R; left = 40; daring = true; g.Tell(News.Dare, -1, (int)dare, goal); return true; }
    void DareStep(World w, float dt) { var P = g.Hero; float v = dare == Dare.Eat ? P.Eaten - from : P.R / from - 1; if (v >= goal) { Won++; g.Tell(News.DareDone, -1, (int)dare, goal); Done(w); } else if ((left -= dt) <= 0) { g.Tell(News.DareLost, -1, (int)dare, goal); Done(w); } }
}
