using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Follows the hero from behind and above; the arm grows with it (web: updateCamera in js/game.js). Footsteps and landings shake it by their size.</summary>
public partial class ChaseCamera : Camera3D
{
    Monster who; readonly RandomNumberGenerator rnd = new();
    public float Yaw, Pitch = 0.24f, Zoom = 1; float arm, shake, room = 1, dip, think, swing, lift, toSwing, toLift, aside, hand = 1; public float Arm => arm; Vector3 target; bool first = true;
    /// <summary>Set by scenes other than Main (online).</summary>
    public Island Ground;
    /// <summary>The houses it must not stand in; Main's own without this.</summary>
    public Town Houses; public World Others;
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
        float want = (4.8f * r + 5.5f * Growth.Small(r)) * Zoom; Fight.Follow((GetParent() as Main)?.World, who, Yaw, want, dt); want *= Fight.Far; float yaw = Yaw + Fight.Swing; bool start = first; arm = first ? want : Num.Damp(arm, want, 3, dt);
        var goal = p + Vector3.Up * 1.35f * r + Fight.Shift; target = first ? goal : target.Lerp(goal, 1 - MathF.Exp(-12 * dt)); first = false; world = Others ?? (GetParent() as Main)?.World; var town = Houses ?? world?.Town; Find(town, yaw, r, start ? 0 : dt); if (start) { swing = toSwing; lift = toLift; }
        var dir = Way(yaw + swing, Pitch + lift);
        // a house between the hero and the eye: come closer at once, go back slowly
        float free = Math.Max(Least(r), Free(town, target, dir)); room = free < room ? start ? free : Num.Damp(room, free, 14, dt) : Num.Damp(room, free, 1.6f, dt); var pos = target + dir * arm * room;
        // while it breathes fire the eye goes over a shoulder, and the point it looks at goes along: the ray is seen beside the head and one still aims the same way
        bool fire = who.Alive && who.Powers.Active(Power.Ray); aside = Num.Damp(aside, fire ? 1 : 0, fire ? 5 : 2, dt); if (aside > 0.01f) { var right = new Vector3(-MathF.Cos(yaw), 0, MathF.Sin(yaw)); if (aside < 0.1f && town != null) { var q = pos + right * 1.5f * r; hand = town.Solid(q.X, q.Y, q.Z) ? -1 : 1; } var by = right * hand * 1.25f * r + Vector3.Up * 0.55f * r; look = aside * by; pos += look; } else look = Vector3.Zero;
        float ground = (Ground ?? GetParent<Main>().World.Island).HeightAt(pos.X, pos.Z), over = 0.06f * arm + 0.1f; dip = start ? who.Hidden ? 1 : 0 : Num.Damp(dip, who.Hidden ? 1 : who.Sunk > 0.6f * r ? dip : 0, 2.5f, dt); /* it follows a diver down, and stays over the water else */ float keep = Math.Max(ground, 0) + over, below = Math.Max(ground + over, Math.Min(pos.Y, -0.5f * r));
        pos.Y = Num.Lerp(Math.Max(pos.Y, keep), below, Num.Smooth(0, 1, dip));
        if (world != null) foreach (var m in world.Monsters) if (m != who && m.Alive && m.R > 0.35f * r) { float need = 1.2f * m.R - Off(m, pos); if (need > 0) rise = Math.Max(rise, need * 1.5f); }
        rise = Num.Damp(rise, 0, 2, dt); pos.Y += rise;
        shake = Num.Damp(shake, 0, 6, dt); pos += new Vector3(rnd.Randfn(), rnd.Randfn(), rnd.Randfn()) * shake * Ui.UiSettings.Shake * arm;
        Near = Math.Clamp(0.05f * r, 0.03f, 2); Far = 9000 + 150 * r; LookAtFromPosition(pos, target + look);
    }
    Vector3 look; float rise;   // metres the eye was lifted out of a body it stood in
    static Vector3 Way(float yaw, float pitch) { float c = MathF.Cos(pitch); return new Vector3(-MathF.Sin(yaw) * c, MathF.Sin(pitch), -MathF.Cos(yaw) * c); }
    /// <summary>The shortest arm that still stands outside the hero's own head and spikes.</summary>
    float Least(float r) => Math.Clamp(3.5f * r / arm, 0.3f, 0.8f);
    float Free(Town t, Vector3 from, Vector3 dir) { if (t != null) for (int i = 1; i <= 16; i++) { var q = from + dir * arm * (i / 16f); if (t.Solid(q.X, q.Y, q.Z)) return Math.Max(0, i - 1.6f) / 16f; } return 1; }
    /// <summary>Is the whole body seen from there, not only its middle?</summary>
    bool Sees(Town t, Vector3 dir, float f, float r) { if (t == null) return true; var eye = target + dir * arm * f; var side = dir.Cross(Vector3.Up).Normalized() * 1.2f * r; if (t.Solid(eye.X + side.X, eye.Y, eye.Z + side.Z) || t.Solid(eye.X - side.X, eye.Y, eye.Z - side.Z)) return false; /* right beside a wall, which would fill half the picture */ for (int k = -1; k <= 1; k += 2) for (int i = 1; i < 8; i++) { var q = (target + side * k).Lerp(eye, i / 8f); if (t.Solid(q.X, q.Y, q.Z)) return false; } return true; }
    /// <summary>Another monster in the line from the hero to the eye, or so near the eye that it fills the picture (one that chases from behind). A body is taken as a thick bar along its back.</summary>
    bool Body(Vector3 dir, float f, float r)
    {
        if (world == null) return false; foreach (var m in world.Monsters)
        {
            if (m == who || !m.Alive || m.R < 0.35f * r) continue; float fat = 1.25f * m.R; for (int i = 3; i <= 10; i++) { var q = target + dir * arm * f * (i / 9f); if (Off(m, q) < fat) return true; }
        }
        return false;
    }
    /// <summary>Metres from a point to the middle line of a body.</summary>
    static float Off(Monster m, Vector3 q)
    {
        float s = MathF.Sin(m.Yaw), c = MathF.Cos(m.Yaw), dx = q.X - m.X, dy = q.Y - (m.Y + 1.1f * m.R), dz = q.Z - m.Z, a = Math.Clamp(dx * s + dz * c, -1.7f * m.R, 0.9f * m.R); dx -= s * a; dz -= c * a; return MathF.Sqrt(dx * dx + dy * dy + dz * dz);
    }
    World world;
    /// <summary>With a wall close behind, coming closer would end inside the hero. Then the eye goes round to a side or up over the roofs, whichever is the smaller change, and comes back when there is room. Yaw, by which one steers and aims, is not touched.</summary>
    void Find(Town t, float yaw, float r, float dt)
    {
        if (t == null && world == null) return; if ((think -= dt) <= 0)
        {
            think = 0.15f; float need = Math.Min(1, Least(r) + 0.12f), best = -1e9f, s0 = toSwing, l0 = toLift; if (Free(t, target, Way(yaw, Pitch)) >= need && !Body(Way(yaw, Pitch), 1, r)) toSwing = toLift = 0;
            else for (int k = 0; k < 4; k++) for (int i = -3; i <= 3; i++)
                {
                    float s = i * 0.35f, l = Math.Clamp(Pitch + k * 0.34f, Pitch, Math.Max(Pitch, 1.35f)) - Pitch, f = Free(t, target, Way(yaw + s, Pitch + l)), v = (f > 0.3f && Sees(t, Way(yaw + s, Pitch + l), Math.Min(f, 1), r) ? 0 : -1.5f) - (Body(Way(yaw + s, Pitch + l), Math.Min(f, 1), r) ? 2.2f : 0) + 5 * Math.Min(f, need) + 0.4f * f - 0.55f * s * s - 1.3f * l * l /* a little of both rather than straight down */ - 0.35f * (MathF.Abs(s - s0) + MathF.Abs(l - l0)); if (v > best) { best = v; toSwing = s; toLift = l; }
                }
        }
        float quick = toSwing == 0 && toLift == 0 ? 1.8f : 5; swing = Num.Damp(swing, toSwing, quick, dt); lift = Num.Damp(lift, toLift, quick, dt);
    }
}
