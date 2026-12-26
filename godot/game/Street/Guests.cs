using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Godot;

namespace Deepmaw;

/// <summary>A person or a car that is not of the crowd but is drawn with it, by the same meshes and in the same calls: the people one plays in Survival, the cars at the kerb that one can use. Whoever owns them fills the lists of CrowdView before Stage.Draw.</summary>
public sealed class Guest
{
    /// <summary>The most the lists may hold.</summary>
    public const int People = 8, Cars = 400;
    /// <summary>Where it stands and how it is turned.</summary>
    public Transform3D At = Transform3D.Identity; public bool Seen = true;
    /// <summary>A number of its own from 0 to 1: colours of the clothes or of the paint.</summary>
    public float Own;
    /// <summary>Person: figure of PeopleSet. Car: kind of CarShapes.</summary>
    public int Kind;
    /// <summary>Person: this movement (Deed + 0 to 0.999, its place in it), another one, and how much of the first (1: only that).</summary>
    public float Now, Other, Share = 1;
    /// <summary>Car: empty and dark at the kerb; Rings from 0 to 1: its alarm lights up all its lamps.</summary>
    public float Rings; /// <summary>Car: somebody is at the wheel.</summary>
    public bool Driven;

    /// <summary>The movement of somebody one plays, from what the rules say about it. stride: metres walked so far.</summary>
    /* what it does on, in or under a made thing, whatever its speed */ public Deed? Riding; public Deed? Standing; /* what it does while it only stands there (the maker's mode points at the place) */
    public void Move(Person p, float stride, float time, float dt)
    {
        static float In(Deed d, float at) => (int)d + System.Math.Clamp(at - Mathf.Floor(at), 0, 0.999f);
        float v = p.Speed; Deed d; float at; if (Riding is { } on) { d = on; at = 0.5f + 0.1f * Mathf.Sin(time * 2.3f); } else if (p.Air) { d = Deed.Run; at = 0.2f; } else if (p.Down) { d = Deed.Fall; at = 0.968f * (1 - 0.5f * p.Help); } else if (p.DiveLeft > 0) { d = Deed.Run; at = 0.2f; } else if (p.Crouch > 0.5f) { d = v > 0.15f ? Deed.Creep : Deed.Crouch; at = v > 0.15f ? stride / 1.0f : time * 0.16f; } else if (v > 2.4f) { d = Deed.Run; at = stride / 3.2f; } else if (v > 0.15f) { d = Deed.Walk; at = stride / 1.05f; } else if (Standing is { } w) { d = w; at = 0.5f + 0.06f * Mathf.Sin(time * 1.7f); } else { d = Deed.Idle; at = time * 0.22f; }
        Now = In(d, at); if (d != doing) { if ((int)doing != 255) { from = last; Over = 0; } doing = d; } last = Now; Over = Mathf.Min(1, Over + dt * 6); Other = from; Share = Mathf.Max(0.02f, Over * Over * (3 - 2 * Over));
    }
    Deed doing = (Deed)255; float last, from, Over = 1;
}

public partial class CrowdView
{
    /// <summary>Drawn with the crowd (Guest.cs).</summary>
    public readonly List<Guest> OtherPeople = new(), OtherCars = new();
    static void Place(float[] a, Transform3D t) { var b = t.Basis; var o = t.Origin; a[0] = b.X.X; a[1] = b.Y.X; a[2] = b.Z.X; a[3] = o.X; a[4] = b.X.Y; a[5] = b.Y.Y; a[6] = b.Z.Y; a[7] = o.Y; a[8] = b.X.Z; a[9] = b.Y.Z; a[10] = b.Z.Z; a[11] = o.Z; }
    void DrawOtherPeople()
    {
        for (int i = 0; i < OtherPeople.Count && i < Guest.People; i++)
        {
            var g = OtherPeople[i]; if (!g.Seen) continue; var h = people[g.Kind]; var a = h.One; Place(a, g.At); a[12] = g.Now; a[13] = g.Other; a[14] = g.Share; a[15] = g.Own; int id = c.People + i; bool near = h.Put(id, 1); var f = farPeople[PeopleSet.Group(g.Kind)]; System.Array.Copy(a, f.One, 16); f.One[13] = g.Kind; f.One[14] = 1; f.Put(id, 1, near); float under = w.Island.HeightAt(a[3], a[11]), over = a[7] - under; if (over is > -.5f and < 1.2f) Feet.Put(a[3], under, a[11], 0, .7f, .7f, 0, .80f * (1 - System.MathF.Max(0, over) / 1.2f));
        }
    }
    void DrawOtherCars(Vector3 eye, float far)
    {
        for (int i = 0; i < OtherCars.Count && i < Guest.Cars; i++)
        {
            var g = OtherCars[i]; if (!g.Seen || (g.At.Origin - eye).LengthSquared() > far) continue; var h = cars[g.Kind]; var a = h.One; Place(a, g.At); a[12] = g.Own; a[13] = 0.45f; a[14] = g.Driven ? 0 : 2 + 0.99f * g.Rings; a[15] = CarShapes.Coat[g.Kind] + (g.Kind >= 7 && g.Rings > 0 ? 0.5f : 0); int id = c.Cars + i; bool near = h.Put(id, 1); var (shape, len) = CarShapes.Far[g.Kind]; var f = farCars[shape]; System.Array.Copy(a, f.One, 16); f.One[2] *= len; f.One[6] *= len; f.One[10] *= len; f.Put(id, 1, near); float under = w.Island.HeightAt(a[3], a[11]), over = a[7] - under; if (over is > -.5f and < 1.5f) CarFoot(g.Kind, a[3], under, a[11], System.MathF.Atan2(a[2], a[10]), 1 - System.MathF.Max(0, over) / 1.5f);
        }
    }
}
