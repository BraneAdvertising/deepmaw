using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Deepmaw.Core.Combat;

namespace Deepmaw.Core.Body;

/// <summary>What the rules know of a body's outline: capsules on the bones of each form, fitted into the mesh one sees (tools/port/shape.py, ShapeData.cs).</summary>
public sealed class Outline
{
    public readonly record struct Part(int Bone, Vector3 A, Vector3 B, float R, Combat.Part Limb);
    public readonly Rig Rig; public readonly Part[] Parts;
    static readonly Outline[] all = new Outline[16];
    public static Outline Of(Species s, int form) => all[(int)s * 4 + form] ??= new Outline(ShapeData.Forms[(int)s * 4 + form], s);
    Outline(string text, Species s)
    {
        var t = text.Split('|'); var names = t[0].Split(' '); var v = Numbers(t[2]); var places = Enumerable.Range(0, names.Length).Select(i => new Vector3(v[3 * i], v[3 * i + 1], v[3 * i + 2])).ToArray(); var m = Numbers(t[3]);
        Rig = new Rig(names, t[1].Split(' ').Select(x => int.Parse(x, CultureInfo.InvariantCulture)).ToArray(), places, new Vector3(m[0], m[1], m[2]), s); var c = Numbers(t[5]);
        Parts = t[4].Split(' ').Select((x, i) => { int b = int.Parse(x, CultureInfo.InvariantCulture); return new Part(b, new(c[7 * i], c[7 * i + 1], c[7 * i + 2]), new(c[7 * i + 3], c[7 * i + 4], c[7 * i + 5]), c[7 * i + 6], LimbOf(names[b])); }).ToArray();
    }
    static float[] Numbers(string s) => s.Split(' ').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
    static Combat.Part LimbOf(string n) { bool left = n.EndsWith("_L"); return n.Contains("tail") ? Combat.Part.Tail : n is "head" or "jaw" ? Combat.Part.Head : n.StartsWith("upperarm") || n.StartsWith("forearm") || n.StartsWith("hand") ? left ? Combat.Part.ArmL : Combat.Part.ArmR : n.StartsWith("thigh") || n.StartsWith("shin") || n.StartsWith("foot") ? left ? Combat.Part.LegL : Combat.Part.LegR : Combat.Part.Trunk; }
}

/// <summary>A capsule of a body in the world.</summary>
public readonly record struct Limb(Vector3 A, Vector3 B, float R, Combat.Part Part);

/// <summary>The bodies of a match as they are shown, for rules that ask what a foot, a hip or a tail touches (houses; trees and cars can ask the same). A body is posed when somebody asks, at most once a step.
/// Only the PC that judges asks (offline, or the host): what it finds goes to the others as hits.</summary>
public sealed class Bodies
{
    sealed class One { public readonly Mover[] Movers = new Mover[4]; public Limb[] Limbs = Array.Empty<Limb>(), Last = Array.Empty<Limb>(); public int Count, Before, Form = -1; public Species Kind; public long At = -1000; public WorldGround Ground; public Vector3 Low, High; }
    readonly World world; readonly Dictionary<Monster, One> of = new(); public Bodies(World w) { world = w; }
    /// <summary>How far from its point any part of a body can be, in R.</summary>
    public const float Reach = 7.5f;   // the tail of the rat, swung round

    /// <summary>The body now. Rules that ask only now and then (nobody near) get a fresh stand on both feet; from then on ask every few steps.</summary>
    public ReadOnlySpan<Limb> Of(Monster m, Fighter fight = null)
    {
        if (!of.TryGetValue(m, out var o)) of[m] = o = new One { Ground = new WorldGround(world.Island, world, m) }; if (o.At == world.Tick) return o.Limbs.AsSpan(0, o.Count);
        if (o.Kind != m.Species) { /* in the lobby a player can still take another monster: the skeleton of the first one has fewer bones, and the host fell over it */ o.Kind = m.Species; Array.Clear(o.Movers); o.Form = -1; } var shape = Outline.Of(m.Species, m.Form); var mv = o.Movers[m.Form] ??= new Mover(shape.Rig, m.Species, (uint)m.Id + 1) { Looms = false }; long since = world.Tick - o.At; bool anew = o.Form != m.Form || since > 9; if (anew) { mv.Afresh(); since = 3; } o.Form = m.Form; o.At = world.Tick;
        {   /* its eyes follow the nearest other one, as on the screen (KaijuView) */
            Monster eyed = null; float near = 16 * m.R + 12; foreach (var e in world.Monsters) if (e != m && e.Alive && !e.Unseen(m)) { float d = MathF.Sqrt((e.X - m.X) * (e.X - m.X) + (e.Z - m.Z) * (e.Z - m.Z)) - 4 * e.R; if (fight?.Foe == e.Id) d *= 0.4f; if (d < near) { near = d; eyed = e; } }
            if (eyed != null) mv.Watch(new Vector3(eyed.X, eyed.Y + 1.9f * eyed.R, eyed.Z));
        }
        mv.Update(m, o.Ground, m.X, m.Y, m.Z, m.Yaw, m.R, since * World.Dt, fight); (o.Limbs, o.Last) = (o.Last, o.Limbs); o.Before = since <= 3 && !anew ? o.Count : 0; if (o.Limbs.Length < shape.Parts.Length) o.Limbs = new Limb[shape.Parts.Length]; int n = 0; var P = mv.Pose;
        foreach (ref readonly var p in shape.Parts.AsSpan()) { if (fight != null && p.Limb != Part.Trunk && fight.Parts.Lost(p.Limb) > 0.5f) continue; var q = P.Q[p.Bone]; var at = P.P[p.Bone]; o.Limbs[n++] = new Limb(mv.ToWorld(at + Vector3.Transform(p.A, q)), mv.ToWorld(at + Vector3.Transform(p.B, q)), p.R * m.R, p.Limb); }
        o.Count = n; if (o.Before != n) o.Before = 0; return o.Limbs.AsSpan(0, n);
    }
    /// <summary>The same limbs as they were when it was posed before (a step or three ago); empty if that is not known. A tail swung round goes farther in a step than it is thick.</summary>
    public ReadOnlySpan<Limb> Before(Monster m) => of.TryGetValue(m, out var o) ? o.Last.AsSpan(0, o.Before) : default;
}
