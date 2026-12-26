using System;
using System.Collections.Generic;
using System.Numerics;

namespace Deepmaw.Core.Body;

/// <summary>The bones of one model form as the pack delivers them (kaiju/NOTES.md): radii of the monster as unit, +Z ahead, +Y up, +X its left, no turn in the resting pose.</summary>
public sealed class Rig
{
    public readonly string[] Names; public readonly int[] Parent; public readonly Vector3[] Rest, At;   // offset from the parent; place in the model at rest
    readonly Dictionary<string, int> index = new();
    public readonly int Hips, Spine1, Spine2, Chest, Neck1, Neck2, Head, Jaw; public readonly int[] Tail, Lure, Ears; public readonly Limb[] Limbs;
    /// <summary>Mouth in the frame of the head, and how far the body stands behind the point the rules eat from, so that the jaws one sees are the jaws that bite.</summary>
    public readonly Vector3 Mouth; public readonly float Behind;

    /// <summary>A leg or, for those who walk on them, an arm: two long bones and the foot.</summary>
    public sealed class Limb
    {
        public int Upper, Lower, End, Toe = -1, Root; public bool Fore, Left, Walks; public float Length, A, B, Span;
        /// <summary>Resting place of the ankle, of the ball of the foot, and the ball seen from the ankle.</summary>
        public Vector3 Home, Ball;
    }

    /// <param name="parents">must come before their children</param>
    public Rig(string[] names, int[] parents, Vector3[] rest, Vector3 mouth, Species s)
    {
        Names = names; Parent = parents; Rest = rest; At = new Vector3[rest.Length]; Mouth = mouth;
        for (int i = 0; i < names.Length; i++) { index[names[i]] = i; if (parents[i] >= i) throw new ArgumentException($"bone {names[i]} comes before its parent"); At[i] = rest[i] + (parents[i] < 0 ? default : At[parents[i]]); }
        Hips = Of("hips"); Spine1 = Of("spine_1"); Spine2 = Of("spine_2"); Chest = Of("chest"); Neck1 = Of("neck_1"); Neck2 = Of("neck_2"); Head = Of("head"); Jaw = Of("jaw");
        Tail = Chain("tail_", "x_tail_"); Lure = Chain("x_lure_"); Ears = Find("x_ear_L") < 0 ? Array.Empty<int>() : new[] { Of("x_ear_L"), Of("x_ear_R") };
        bool four = s is Species.Gormaul or Species.Skritch;
        Limbs = new[] { Make(false, true, true), Make(false, false, true), Make(true, true, four), Make(true, false, four) };
        Behind = Math.Clamp((At[Head] + mouth).Z - 0.93f, 0, 2.5f);
    }
    public int Find(string n) => index.TryGetValue(n, out int i) ? i : -1;
    int Of(string n) => index.TryGetValue(n, out int i) ? i : throw new ArgumentException("no bone " + n);
    int[] Chain(params string[] heads) { var l = new List<int>(); foreach (var h in heads) for (int i = 1; index.TryGetValue(h + i, out int b); i++) l.Add(b); return l.ToArray(); }
    Limb Make(bool fore, bool left, bool walks)
    {
        string s = left ? "_L" : "_R"; var l = new Limb { Fore = fore, Left = left, Walks = walks, Upper = Of((fore ? "upperarm" : "thigh") + s), Lower = Of((fore ? "forearm" : "shin") + s), End = Of((fore ? "hand" : "foot") + s), Toe = Find((fore ? "claws" : "toe") + s) };
        l.Root = Parent[l.Upper]; l.A = Rest[l.Lower].Length(); l.B = Rest[l.End].Length(); l.Length = l.A + l.B; l.Home = At[l.End]; l.Ball = fore ? default : new Vector3(0, -l.Home.Y, l.Toe < 0 ? 0.2f : Rest[l.Toe].Z); /* a foot without toes (FERROX): a stiff plate that tips over its front */ return l;
    }
}

/// <summary>Turns of all bones against their parents, and the place of the hips: what a skeleton of any engine takes.</summary>
public sealed class Pose
{
    public readonly Rig Rig; public readonly Quaternion[] Turn; public Vector3 Hips, NeckShift;   // NeckShift: a machine slides its head along its collar
    /// <summary>In the frame of the model: filled by Solve.</summary>
    public readonly Quaternion[] Q; public readonly Vector3[] P;
    public Pose(Rig rig) { Rig = rig; int n = rig.Names.Length; Turn = new Quaternion[n]; Q = new Quaternion[n]; P = new Vector3[n]; Clear(); }
    public void Clear() { Array.Fill(Turn, Quaternion.Identity); Hips = Rig.Rest[Rig.Hips]; NeckShift = default; }
    /// <summary>Angles in radians, turned about X first, then Y, then Z.</summary>
    public static Quaternion Euler(float x, float y, float z) => Quaternion.CreateFromAxisAngle(Vector3.UnitX, x) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, y) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, z);
    public void Add(int bone, float x, float y, float z) { if (bone >= 0) Turn[bone] *= Euler(x, y, z); }
    public void Solve(int from = 0) { for (int i = from; i < Turn.Length; i++) Bone(i); }
    public void Bone(int i)
    {
        int p = Rig.Parent[i]; var o = i == Rig.Hips ? Hips : i == Rig.Neck1 ? Rig.Rest[i] + NeckShift : Rig.Rest[i];
        if (p < 0) { P[i] = o; Q[i] = Turn[i]; } else { P[i] = P[p] + Vector3.Transform(o, Q[p]); Q[i] = Q[p] * Turn[i]; }
    }
    static Quaternion Arc(Vector3 a, Vector3 b)
    {
        a = Vector3.Normalize(a); b = Vector3.Normalize(b); float d = Vector3.Dot(a, b); if (d < -0.9999f) return Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI);
        var c = Vector3.Cross(a, b); return Quaternion.Normalize(new Quaternion(c, 1 + d));
    }
    /// <summary>Two long bones reach for a point (frame of the model); the knee or elbow keeps the side it has at rest. The parent of the limb must be solved. Returns by how much the limb is too short.</summary>
    public float Reach(Rig.Limb l, Vector3 to, Quaternion foot, Vector3 side = default /* where the elbow shall point instead (frame of the model), the upper arm turned with it */, float how = 0)
    {
        Bone(l.Upper); Vector3 a = P[l.Upper], d = to - a; var root = Q[l.Root]; float want = d.Length(), far = l.Length * 0.995f, c = Math.Clamp(want, MathF.Abs(l.A - l.B) + 0.12f * l.Length, far); if (want < 1e-5f) return 0;
        var u = d / want; Vector3 t = Vector3.Transform(Rig.Rest[l.Lower], root), s = Vector3.Transform(Rig.Rest[l.End], root), line = Vector3.Normalize(t + s), pole = t - line * Vector3.Dot(t, line);
        pole = Vector3.Transform(pole, Arc(line, u)); /* turned with the limb, not laid flat on it: that changed sides when a leg trailed almost level behind a tilted body */ pole -= u * Vector3.Dot(pole, u); if (pole.LengthSquared() < 1e-8f) pole = Vector3.Transform(l.Fore ? -Vector3.UnitZ : Vector3.UnitZ, root); pole = Vector3.Normalize(pole); float roll = 0; if (how > 0) { var other = side - u * Vector3.Dot(side, u); if (other.LengthSquared() > 1e-4f) { other = Vector3.Normalize(other); roll = how * MathF.Atan2(Vector3.Dot(Vector3.Cross(pole, other), u), Vector3.Dot(pole, other)); pole = Vector3.Transform(pole, Quaternion.CreateFromAxisAngle(u, roll)); } }
        float x = (l.A * l.A - l.B * l.B + c * c) / (2 * c), h = MathF.Sqrt(MathF.Max(0, l.A * l.A - x * x)); var knee = u * x + pole * h;
        var q1 = roll == 0 ? Arc(t, knee) * root : Arc(Vector3.Transform(t, Quaternion.CreateFromAxisAngle(u, roll)), knee) * Quaternion.CreateFromAxisAngle(u, roll) * root; var q2 = Arc(Vector3.Transform(Rig.Rest[l.End], q1), u * c - knee) * q1;
        Turn[l.Upper] = Quaternion.Conjugate(root) * q1; Turn[l.Lower] = Quaternion.Conjugate(q1) * q2; Turn[l.End] = Quaternion.Conjugate(q2) * foot; Bone(l.Upper); Bone(l.Lower); Bone(l.End);
        return MathF.Max(0, want - far);
    }
}

/// <summary>A mass on a spring that never runs away, however long a picture took.</summary>
public struct Spring
{
    public float X, V;
    public void Step(float to, float rate, float damping, float dt)
    {
        int n = Math.Clamp((int)MathF.Ceiling(dt * 120 - 1e-4f), 1, 24); float h = dt / n;
        for (int i = 0; i < n; i++) { V = (V + h * rate * rate * (to - X)) / (1 + 2 * damping * rate * h + rate * rate * h * h); X += h * V; }
    }
}

/// <summary>What the feet stand on.</summary>
public interface IGround { float HeightAt(float x, float z, float y); /* pushes a body that would stand there out of the walls, as the rules do */ void Keep(ref float x, ref float z) { } }
