using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Follows the hero from behind and above; the arm grows with it (web: updateCamera in js/game.js). Footsteps and landings shake it by their size.</summary>
public partial class ChaseCamera : Camera3D
{
    Monster who; readonly RandomNumberGenerator rnd = new();
    public float Yaw, Pitch = 0.24f, Zoom = 1; float arm, shake, room = 1, dip; public float Arm => arm; Vector3 target; bool first = true;
    /// <summary>Set by scenes other than Main (online).</summary>
    public Island Ground;
    /// <summary>Stands aside in a fight (fight lane).</summary>
    public readonly FightView Fight = new();
    public ChaseCamera() { }
    /// <summary>Follows somebody else from now on: whoever is out of an online match watches the others.</summary>
    public void On(Monster m) { if (m == null || m == who) return; who = m; first = true; }
    public ChaseCamera(Monster m) { who = m; Yaw = m.Yaw; Fov = 55; ProcessPriority = 10; }

    public void Apply(List<SimEvent> events)
    {
        foreach (var e in events)
            if (e.Actor == who.Id && e.Kind == EventKind.Step && who.R > 2.5f) shake = Math.Max(shake, 0.012f * Num.Smooth(2.5f, 20, who.R));
            else if (e.Actor == who.Id && e.Kind == EventKind.Land) shake = Math.Max(shake, 0.03f * Math.Min(1.5f, e.Size / who.R));
    }
    /// <summary>For the test player, who has no mouse: looks slowly towards the nearest rival, or where the hero walks.</summary>
    public void Watch(World w, float dt)
    {
        Monster foe = null; float bd = 12 * who.R + 30; foreach (var m in w.Monsters) if (m != who && m.Alive) { float d = MathF.Sqrt((m.X - who.X) * (m.X - who.X) + (m.Z - who.Z) * (m.Z - who.Z)); if (d < bd) { bd = d; foe = m; } }
        Yaw += Num.AngDiff(Yaw, foe != null ? MathF.Atan2(foe.X - who.X, foe.Z - who.Z) : who.Yaw) * (1 - MathF.Exp(-2 * dt));
    }
    public void Follow(float blend, float dt)
    {
        float r = Num.Lerp(who.PrevR, who.R, blend); var p = new Vector3(Num.Lerp(who.PrevX, who.X, blend), Num.Lerp(who.PrevY, who.Y, blend), Num.Lerp(who.PrevZ, who.Z, blend));
        float want = (4.8f * r + 5.5f * Growth.Small(r)) * Zoom; Fight.Follow((GetParent() as Main)?.World, who, Yaw, want, dt); want *= Fight.Far; float yaw = Yaw + Fight.Swing; arm = first ? want : Num.Damp(arm, want, 3, dt);
        var goal = p + Vector3.Up * 1.35f * r + Fight.Shift; target = first ? goal : target.Lerp(goal, 1 - MathF.Exp(-12 * dt)); bool start = first; first = false;
        float cp = MathF.Cos(Pitch), sp = MathF.Sin(Pitch); var dir = new Vector3(-MathF.Sin(yaw) * cp, sp, -MathF.Cos(yaw) * cp);
        // a house between the hero and the eye: come closer at once, go back slowly
        float free = 1; var town = (GetParent() as Main)?.World.Town; if (town != null) for (int i = 1; i <= 16; i++) { var q = target + dir * arm * (i / 16f); if (town.Solid(q.X, q.Y, q.Z)) { free = Math.Max(0.22f, (i - 1) / 16f); break; } } room = free < room ? free : Num.Damp(room, free, 1.6f, dt); var pos = target + dir * arm * room;
        float ground = (Ground ?? GetParent<Main>().World.Island).HeightAt(pos.X, pos.Z), over = 0.06f * arm + 0.1f; dip = start ? who.Hidden ? 1 : 0 : Num.Damp(dip, who.Hidden ? 1 : who.Sunk > 0.6f * r ? dip : 0, 2.5f, dt); /* it follows a diver down, and stays over the water else */ float keep = Math.Max(ground, 0) + over, below = Math.Max(ground + over, Math.Min(pos.Y, -0.5f * r));
        pos.Y = Num.Lerp(Math.Max(pos.Y, keep), below, Num.Smooth(0, 1, dip));
        shake = Num.Damp(shake, 0, 6, dt); pos += new Vector3(rnd.Randfn(), rnd.Randfn(), rnd.Randfn()) * shake * Ui.UiSettings.Shake * arm;
        Near = Math.Clamp(0.05f * r, 0.03f, 2); Far = 9000 + 150 * r; LookAtFromPosition(pos, target);
    }
}
