using System;

namespace Making;

/// <summary>A point or a way in metres: x right, y up, z towards the one who looks. Plain numbers instead of System.Numerics, whose sums may be added in another order on another processor: what is made here is the same on every PC.</summary>
public readonly record struct V(float X, float Y, float Z)
{
    public static readonly V Zero = new(0, 0, 0), Up = new(0, 1, 0), Right = new(1, 0, 0), Ahead = new(0, 0, 1);
    public static V operator +(V a, V b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static V operator -(V a, V b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static V operator -(V a) => new(-a.X, -a.Y, -a.Z);
    public static V operator *(V a, float k) => new(a.X * k, a.Y * k, a.Z * k);
    public static V operator *(V a, V b) => new(a.X * b.X, a.Y * b.Y, a.Z * b.Z);
    public static float Dot(V a, V b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    public static V Cross(V a, V b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
    public static V Mix(V a, V b, float t) => a + (b - a) * t;
    public static V Least(V a, V b) => new(MathF.Min(a.X, b.X), MathF.Min(a.Y, b.Y), MathF.Min(a.Z, b.Z));
    public static V Most(V a, V b) => new(MathF.Max(a.X, b.X), MathF.Max(a.Y, b.Y), MathF.Max(a.Z, b.Z));
    /* a record prints its properties, and Unit is a V again: without this it never ends */ public override string ToString() => $"({X:G4}, {Y:G4}, {Z:G4})";
    public float Length => MathF.Sqrt(X * X + Y * Y + Z * Z);
    public V Unit { get { float l = Length; return l < 1e-9f ? Up : new(X / l, Y / l, Z / l); } }
}

/// <summary>A place and a way to stand there: three axes of length one, and where the middle is.</summary>
public readonly record struct Pose(V Right, V Up, V Ahead, V At)
{
    public static readonly Pose Origin = new(V.Right, V.Up, V.Ahead, V.Zero);
    public static Pose To(V at) => new(V.Right, V.Up, V.Ahead, at);
    /// <summary>Turned about y, then x, then z (radians), as one would pick a thing up, tip it and roll it.</summary>
    public static Pose To(V at, float turn, float tip = 0, float roll = 0)
    {
        float sy = MathF.Sin(turn), cy = MathF.Cos(turn), sx = MathF.Sin(tip), cx = MathF.Cos(tip), sz = MathF.Sin(roll), cz = MathF.Cos(roll);
        V r = new(cy * cz + sy * sx * sz, cx * sz, -sy * cz + cy * sx * sz), u = new(-cy * sz + sy * sx * cz, cx * cz, sy * sz + cy * sx * cz), a = new(sy * cx, -sx, cy * cx);
        return new(r, u, a, at);
    }
    /// <summary>With the long side (up) from one point to another.</summary>
    public static Pose Along(V from, V to) { V u = (to - from).Unit, r = MathF.Abs(u.Y) > 0.99f ? V.Right : V.Cross(V.Up, u).Unit, a = V.Cross(r, u); r = V.Cross(u, a); return new(r, u, a, (from + to) * 0.5f); }
    public V Way(V v) => Right * v.X + Up * v.Y + Ahead * v.Z;
    public V Place(V v) => At + Way(v);
    /// <summary>This pose, seen from another: first p, then this.</summary>
    public Pose Then(Pose p) => new(Way(p.Right), Way(p.Up), Way(p.Ahead), Place(p.At));
    /// <summary>A point of the world in the own numbers.</summary>
    public V Own(V world) { V d = world - At; return new(V.Dot(d, Right), V.Dot(d, Up), V.Dot(d, Ahead)); }
}
