using System;

namespace Deepmaw.Core.Modes;

/// <summary>STAND-IN for core/Combat and core/Ai, so that whole matches can be played and counted now. One attack: a bite with a wind-up that can be seen, dodged and punished.
/// Health, knock-down and healing carry the numbers of js/combat_core.js CMB; the footwork is a sketch of js/duel.js (ring, rush, step back). To be deleted when the fight lane's own is there.</summary>
public sealed class Sparring : IBrawl
{
    public const float DownTime = 2.6f, UpHealth = 0.45f, UpSafe = 1.5f, RegenDelay = 3, Regen = 0.03f, BiteGap = 0.75f, BiteShare = 0.22f, EatHeal = 1.6f, EatHealMost = 0.05f, EatHot = 0.2f;
    sealed class Body
    {
        public Monster M; public Skill S; public bool Computer; public float Hp = 1, Down, Safe, Cd, Wind = -1, HurtAt = -99, Rest, Fed; public int By = -1, Foe = -1; public bool Saw;
    }
    Body[] b = new Body[8];
    public bool Open { get; set; }
    /// <summary>Bites that landed, by who bit; for the balance runs.</summary>
    public readonly int[] Hits = new int[16];
    public string Say(int id) => $"rest {b[id].Rest:F2} wind {b[id].Wind:F2} cd {b[id].Cd:F2}";
    public float Health(int id) => b[id].Hp;
    public bool Down(int id) => b[id].Down > 0;
    public bool Falling(int id) => false;
    public float HurtAt(int id) => b[id].HurtAt;
    public int HurtBy(int id) => b[id].By;
    public bool Fighting(int id) => b[id].Foe >= 0;
    public void Heal(int id, float share) => b[id].Hp = MathF.Min(1, b[id].Hp + share);
    public void Enter(Monster m, Skill s, bool computer) { if (m.Id >= b.Length) Array.Resize(ref b, m.Id * 2); b[m.Id] = new Body { M = m, S = s, Computer = computer, Fed = m.Mass + m.Stomach }; }
    public void Fight(int id, int foe) { var a = b[id]; if (a.Foe == foe) return; a.Foe = foe; a.Rest = 0.4f * a.S.Rest; }
    public void Rest(int id) => b[id].Foe = -1;
    /// <summary>How far its bite reaches (web: reach in js/duel.js).</summary>
    public static float Reach(Monster m, Monster o) => 1.7f * m.R + 0.7f * o.R;
    /// <summary>A bite is being drawn back: what a watchful player can see.</summary>
    public bool Winding(int id) => b[id].Wind >= 0;

    public void Step(World w, float dt)
    {
        foreach (var m in w.Monsters)
        {
            var a = b[m.Id]; if (a == null || !m.Alive) continue; a.Cd -= dt; a.Safe -= dt;
            float have = m.Mass + m.Stomach, ate = have - a.Fed; a.Fed = have;
            if (a.Down > 0) { a.Down -= dt; m.RootedFor = 0.1f; m.In.Bite = false; a.Wind = -1; if (a.Down <= 0) { a.Hp = MathF.Max(a.Hp, UpHealth); a.Safe = UpSafe; } continue; }
            if (ate > 0 && a.Hp < 1) a.Hp = MathF.Min(1, a.Hp + MathF.Min(EatHealMost, EatHeal * ate / m.Mass) * (w.Time - a.HurtAt < 6 ? EatHot : 1));
            if (a.Hp < 1 && w.Time - a.HurtAt > RegenDelay) a.Hp = MathF.Min(1, a.Hp + Regen * dt);
            if (a.Computer && a.Foe >= 0) Feet(w, a, dt);
            if (m.In.Bite && a.Wind < 0 && a.Cd <= 0) a.Wind = a.Computer ? a.S.Wind : 0.12f;
            m.In.Bite = false; if (a.Wind >= 0 && (a.Wind -= dt) <= 0) { a.Wind = -1; a.Cd = BiteGap; Snap(w, a); }
        }
    }

    void Snap(World w, Body a)
    {
        var m = a.M; w.Emit(EventKind.Bite, m.X, m.ChestY, m.Z, m.R, m.Id); if (!Open) return; Body v = null; float best = 1e9f;
        foreach (var o in w.Monsters) { if (o == m || !o.Alive || b[o.Id] == null) continue; float dx = o.X - m.X, dz = o.Z - m.Z, d = MathF.Sqrt(dx * dx + dz * dz); if (d < Reach(m, o) && d < best && MathF.Abs(Num.AngDiff(m.Yaw, MathF.Atan2(dx, dz))) < 0.9f) { best = d; v = b[o.Id]; } }
        if (v == null || v.Safe > 0 || v.Down > 0) return;
        float big = Math.Clamp(MathF.Pow(m.Mass / v.M.Mass, 1 / 3f), 0.5f, 1.6f), hit = BiteShare * big * a.S.Damage; v.Hp -= hit; v.HurtAt = w.Time; v.By = m.Id; Hits[m.Id]++; if (hit > 0.2f) v.Wind = -1;   // only a heavy bite breaks a wind-up
       
        float kx = v.M.X - m.X, kz = v.M.Z - m.Z, l = MathF.Sqrt(kx * kx + kz * kz) + 1e-3f; v.M.KnockX += kx / l * 5 * big; v.M.KnockZ += kz / l * 5 * big; w.Emit(EventKind.Hurt, v.M.X, v.M.ChestY, v.M.Z, v.M.R, v.M.Id, m.Id);
        if (v.Hp <= 0) { v.Hp = 0; v.Down = DownTime; v.M.Mass *= 0.94f; v.M.R = Growth.RadiusOf(v.M.Mass); w.Emit(EventKind.Land, v.M.X, v.M.Y, v.M.Z, 2 * v.M.R, v.M.Id, m.Id); }
    }

    /// <summary>Comes in, stands its ground, bites when it has got its breath back. A body here can only walk where it faces (the web version's guardYaw, facing one way while stepping the other, is not in Monster yet),
    /// so stepping back would mean showing the back: it stays, and a bite it sees coming in time glances off.</summary>
    void Feet(World w, Body a, float dt)
    {
        var m = a.M; var f = b[a.Foe]; var o = f.M; float dx = o.X - m.X, dz = o.Z - m.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f, reach = Reach(m, o); a.Rest -= dt; bool near = d < 0.75f * reach; m.In.Run = d > 2 * reach; float k = near ? 0.06f : 1; m.In.MoveX = dx / d * k; m.In.MoveZ = dz / d * k;
        if (f.Down > 0) { m.In.MoveX = dx / d; m.In.MoveZ = dz / d; return; }
        if (f.Wind < 0) a.Saw = false; else if (!a.Saw && d < 1.2f * Reach(o, m)) { a.Saw = true; if (w.Rng.Chance(a.S.Dodge)) a.Safe = MathF.Max(a.Safe, f.Wind + 0.05f); }
        if (d < 0.95f * reach && a.Rest <= 0 && a.Cd <= 0 && a.Wind < 0 && MathF.Abs(Num.AngDiff(m.Yaw, MathF.Atan2(dx, dz))) < 0.7f) { m.In.Bite = true; a.Rest = a.S.Wind + (0.55f + 0.9f * w.Rng.Next()) * a.S.Rest; }
    }
}
