using System;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Godot;

namespace Deepmaw;

/// <summary>The duel view (web: duelView in js/meleecam.js): while the hero fights somebody, the eye stands aside of its back, so that the other one is never hidden behind it, and looks at a point between the two.
/// Only the picture turns: ChaseCamera.Yaw, by which one steers and aims, is never written. Nothing of it while the hero breathes fire.</summary>
public sealed class FightView
{
    /// <summary>Added to the yaw of the picture; the point it looks at, from the hero's own; how much longer the arm is.</summary>
    /// <summary>Who is being fought and how much the view is about the two, 0 to 1: walls give way before both (World/Stage.cs).</summary>
    public Monster Other => weight > 0.05f ? foe : null; public float Weight => weight;
    /// <summary>Does it choose the side with fewer walls?</summary>
    public bool Walls = true;
    public float Swing { get; private set; } public Vector3 Shift { get; private set; } public float Far { get; private set; } = 1; /* the end of a fight, 0 to 1: KnockOut.cs */ public float Close; /* a heavy hit pushes the eye the way it struck, metres */ public Vector3 Punch;
    /// <summary>Reduced motion: it stays where the player looks.</summary>
    public bool Still;
    /// <summary>0 to 1: somebody is being finished off, the hero's prey or the hero. What is heaved up over a head has to be seen: the eye looks higher and stands back.</summary>
    public float Ends { get; private set; } /* how much higher the eye looks then, in R: SKRITCH gnaws at the ground */ public float Lift { get; private set; }
    float weight, held, look, side = 1, back, beside, hand, turned; Monster foe;
    /// <summary>In a hold the eye goes on round to here, radians from the line between the two: from behind, the holder's back hides the other one's head.</summary>
    const float Beside = 1.42f;

    public void Follow(World w, Brawl fights, Monster who, float yaw, float arm, float dt)
    {
        var b = fights ?? w?.Fights; var me = b?[who.Id]; bool fire = me != null && (me.RayTime > 0 || me.Charge >= 0); var now = me == null || fire || Still || !who.Alive ? null : Foe(w, b, who, me);
        if (now != null) { if (foe != now && weight < 0.2f) look = 0; foe = now; held = 0.8f; } else if ((held -= dt) <= 0 || fire) held = 0;
        bool on = held > 0 && foe is { Alive: true }; weight = Num.Damp(weight, on ? 1 : 0, on ? 3 : 1.8f, dt);
        bool ends = on && b != null && (me is { Attack: Attack.Seize, Phase: Phase.Hold, Finish: not Finish.None } || b[foe.Id] is { Attack: Attack.Seize, Phase: Phase.Hold, Finish: not Finish.None } q && q.Victim == who.Id); Ends = Num.Damp(Ends, ends ? 1 : 0, ends ? 6 : 1.5f, dt); if (ends) { bool low = (me.Finish != Finish.None ? me.Finish : b[foe.Id].Finish) == Finish.Gnaw; Lift = low ? -0.45f : 1.05f; back = low ? -0.12f : 0.45f; }
        /* the player turns the view: the eye gives way at once and stays out of it for a moment */ hand = MathF.Abs(Num.AngDiff(turned, yaw)) > 0.35f * dt ? 0.9f : hand - dt; turned = yaw;
        bool grips = on && b != null && (Grips(me, foe.Id) || Grips(b[foe.Id], who.Id)); beside = Num.Damp(beside, grips && hand <= 0 ? 1 : 0, grips && hand <= 0 ? 2.4f : 3.2f, dt);
        if (!on) { Swing = Num.Damp(Swing, 0, 1.8f, dt); Shift = Shift.Lerp(Vector3.Zero, 1 - MathF.Exp(-1.8f * dt)); Far = Num.Damp(Far, 1, 1.8f, dt); return; }
        float dx = foe.X - who.X, dz = foe.Z - who.Z, l = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f, line = MathF.Atan2(dx, dz), off = Num.AngDiff(yaw, line), R = who.R;
        /* how far round: enough for the other one to stand clear of the hero's shoulders; nothing when the player looks elsewhere */
        float round = MathF.Min(1.02f, MathF.Asin(Math.Clamp((0.21f * (5.5f * R + l) + 0.75f * foe.R + (who.Species == Species.Deepmaw ? 0.4f : who.Species == Species.Skritch ? 0.8f : 0) * R) / MathF.Max(l, 1.2f * R), 0, 0.97f)));
        round = Num.Lerp(round, MathF.Max(round, Beside), beside);
        if ((look -= dt) <= 0) { look = 0.5f; float Score(float s) => Room(Walls ? w.Town : null, who, line + s * round, arm) + (s == side ? 0.8f : 0) + (weight < 0.15f ? 0.6f * MathF.Sign(-off) * s * MathF.Min(1, 3 * MathF.Abs(off)) : 0); if (Score(-side) > Score(side)) side = -side; }
        float seen = Num.Clamp01((1.25f - MathF.Abs(off)) / 0.55f); Swing = Num.Damp(Swing, (side * round + 0.35f * off) * seen, 2.6f, dt);
        float move = (MathF.Min(0.18f * l, 0.9f * R) - (who.Species is Species.Deepmaw or Species.Skritch ? 1.2f * R : 0) /* behind them the tail is as long as the other one is far: a third of the picture was empty beyond the foe and the tail out of it */) * seen; /* nearer to the hero than to the middle: his tail was cut off by the edge */ Shift = Shift.Lerp(new Vector3(dx / l * move, 0, dz / l * move), 1 - MathF.Exp(-4 * dt)); Far = Num.Damp(Far, Num.Lerp(1, Math.Clamp((0.5f * l + 3.9f * MathF.Max(R, 0.8f * foe.R)) / arm * 1.1f, 1, 1.4f), seen) * (1 + back * Ends), 3, dt);
    }
    static bool Grips(Fighter a, int id) => a is { Phase: Phase.Hold, Attack: Attack.Chomp or Attack.Throw } && a.Victim == id;
    /// <summary>Who is being fought: near, of about its size, and one of the two has done something about it lately.</summary>
    static Monster Foe(World w, Brawl b, Monster who, Fighter me)
    {
        Monster best = null; float bd = 1e9f; foreach (var o in w.Monsters)
        {
            if (o == who || !o.Alive || b[o.Id] is not { } a || o.R < 0.3f * who.R || o.R > 3 * who.R) continue; float d = MathF.Sqrt((o.X - who.X) * (o.X - who.X) + (o.Z - who.Z) * (o.Z - who.Z)); if (d > 7 * MathF.Max(o.R, who.R) || d > bd) continue;
            bool ahead = b.Open && d < 3.4f * MathF.Max(o.R, who.R) && MathF.Cos(Num.AngDiff(who.Yaw, MathF.Atan2(o.X - who.X, o.Z - who.Z))) > 0.3f;   /* before the first blow as well */
            if (ahead || me.Victim == o.Id || a.Victim == who.Id || a.Foe == who.Id || a.HurtBy == who.Id && w.Time - a.HurtAt < 6 || me.HurtBy == o.Id && w.Time - me.HurtAt < 6) { bd = d; best = o; }
        }
        return best;
    }
    /// <summary>0..4: how free the way of the arm is on this side.</summary>
    static float Room(Town t, Monster who, float yaw, float arm) { if (t == null) return 4; for (int i = 1; i <= 8; i++) { float k = arm * i / 8; if (t.Solid(who.X - MathF.Sin(yaw) * k, who.Y + 1.35f * who.R + 0.2f * k, who.Z - MathF.Cos(yaw) * k)) return 0.5f * (i - 1); } return 4; }
}
