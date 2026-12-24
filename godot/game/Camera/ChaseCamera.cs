using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Follows the hero from behind and above; the arm grows with it (web: updateCamera in js/game.js). Footsteps and landings shake it by their size.</summary>
public partial class ChaseCamera : Camera3D
{
    readonly Monster who; readonly RandomNumberGenerator rnd = new();
    public float Yaw, Pitch = 0.24f, Zoom = 1; float arm, shake, room = 1; public float Arm => arm; Vector3 target; bool first = true;
    /// <summary>The lens stays above this height: the water. Lower lets it dive (tests, and whoever dives).</summary>
    public float Lowest;
    /// <summary>Set by scenes other than Main (online).</summary>
    public Island Ground;
    public ChaseCamera() { }
    public ChaseCamera(Monster m) { who = m; Yaw = m.Yaw; Fov = 55; ProcessPriority = 10; }

    public void Apply(List<SimEvent> events)
    {
        foreach (var e in events)
            if (e.Actor == who.Id && e.Kind == EventKind.Step && who.R > 2.5f) shake = Math.Max(shake, 0.012f * Num.Smooth(2.5f, 20, who.R));
            else if (e.Actor == who.Id && e.Kind == EventKind.Land) shake = Math.Max(shake, 0.03f * Math.Min(1.5f, e.Size / who.R));
    }
    public void Follow(float blend, float dt)
    {
        float r = Num.Lerp(who.PrevR, who.R, blend); var p = new Vector3(Num.Lerp(who.PrevX, who.X, blend), Num.Lerp(who.PrevY, who.Y, blend), Num.Lerp(who.PrevZ, who.Z, blend));
        float want = (4.8f * r + 5.5f * Growth.Small(r)) * Zoom; arm = first ? want : Num.Damp(arm, want, 3, dt);
        var goal = p + Vector3.Up * 1.35f * r; target = first ? goal : target.Lerp(goal, 1 - MathF.Exp(-12 * dt)); first = false;
        float cp = MathF.Cos(Pitch), sp = MathF.Sin(Pitch); var dir = new Vector3(-MathF.Sin(Yaw) * cp, sp, -MathF.Cos(Yaw) * cp);
        // a house between the hero and the eye: come closer at once, go back slowly
        float free = 1; var town = (GetParent() as Main)?.World.Town; if (town != null) for (int i = 1; i <= 16; i++) { var q = target + dir * arm * (i / 16f); if (town.Solid(q.X, q.Y, q.Z)) { free = Math.Max(0.22f, (i - 1) / 16f); break; } } room = free < room ? free : Num.Damp(room, free, 1.6f, dt); var pos = target + dir * arm * room;
        float ground = (Ground ?? GetParent<Main>().World.Island).HeightAt(pos.X, pos.Z); pos.Y = Math.Max(pos.Y, Math.Max(ground, Lowest) + 0.12f * arm * 0.5f + 0.1f);
        shake = Num.Damp(shake, 0, 6, dt); pos += new Vector3(rnd.Randfn(), rnd.Randfn(), rnd.Randfn()) * shake * arm;
        Near = Math.Clamp(0.05f * r, 0.03f, 2); Far = 9000 + 150 * r; LookAtFromPosition(pos, target);
    }
}
