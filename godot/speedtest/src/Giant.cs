// DEEPMAW from the web version's model file (kaiju/deepmaw/deepmaw_f3.glb), its hundred parts joined to one skin with six materials, and a heavy walk worked out from the bones:
// a foot that carries stands still on the street, the other swings; hips, chest, tail and head answer.
using System;
using System.Collections.Generic;
using Godot;

namespace SpeedTest;

public sealed partial class Giant : Node3D
{
    public const float Size = 18, StepLen = 0.80f;      // metres for one unit of the model; a step in units of the model
    public float Speed = 7.5f, Phase, Roar; public readonly Vector3[] Foot = new Vector3[2]; public readonly bool[] Down = new bool[2]; public int Tris;
    Skeleton3D _s; readonly Dictionary<string, int> _b = new(); readonly Vector3[] _rest; readonly Leg[] _leg = new Leg[2]; float _t; double _lastRoar;
    struct Leg { public int Thigh, Shin, Foot, Toe; public Vector3 Hip, Knee, Ankle; }

    public Giant()
    {
        var scene = GD.Load<PackedScene>("res://assets/deepmaw.glb").Instantiate(); _s = Find<Skeleton3D>(scene); var parts = new Dictionary<string, (Material m, List<Vector3> v, List<Vector3> n, List<float> t, List<Vector2> u, List<int> b, List<float> w, List<int> i)>(); Skin skin = null;
        foreach (var node in All(_s)) if (node is MeshInstance3D mi) { if (!mi.Name.ToString().Contains("_LOD0") || mi.Name.ToString().Contains("_broken")) continue; skin ??= mi.Skin; for (int k = 0; k < mi.Mesh.GetSurfaceCount(); k++) Join(parts, mi.Mesh, k); }
        var mesh = new ArrayMesh(); int at = 0; foreach (var (name, p) in parts)
        {
            var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = p.v.ToArray(); a[(int)Mesh.ArrayType.Normal] = p.n.ToArray(); a[(int)Mesh.ArrayType.Tangent] = p.t.ToArray(); a[(int)Mesh.ArrayType.TexUV] = p.u.ToArray(); a[(int)Mesh.ArrayType.Bones] = p.b.ToArray(); a[(int)Mesh.ArrayType.Weights] = p.w.ToArray(); a[(int)Mesh.ArrayType.Index] = p.i.ToArray();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); Tris += p.i.Count / 3; if (p.m is BaseMaterial3D bm) { bm.EmissionEnergyMultiplier = name == "glow" || name == "eye" || name == "throat_glow" ? 5 : 1.6f; bm.TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic; } mesh.SurfaceSetMaterial(at++, p.m);
        }
        var old = new List<Node>(_s.GetChildren()); foreach (var c in old) { _s.RemoveChild(c); c.QueueFree(); } _s.GetParent().RemoveChild(_s); _s.Owner = null; scene.QueueFree(); AddChild(_s); _s.Transform = Transform3D.Identity; Scale = Vector3.One * Size;
        _s.AddChild(new MeshInstance3D { Mesh = mesh, Skin = skin, Skeleton = new NodePath(".."), CustomAabb = new Aabb(new(-2, -0.3f, -3.4f), new(4, 3.4f, 6.4f)) });
        _rest = new Vector3[_s.GetBoneCount()]; for (int i = 0; i < _rest.Length; i++) { _b[_s.GetBoneName(i)] = i; _rest[i] = _s.GetBoneGlobalRest(i).Origin; }
        for (int k = 0; k < 2; k++) { string s = k == 0 ? "_L" : "_R"; var l = new Leg { Thigh = _b["thigh" + s], Shin = _b["shin" + s], Foot = _b["foot" + s], Toe = _b["toe" + s] }; l.Hip = _rest[l.Thigh]; l.Knee = _rest[l.Shin]; l.Ankle = _rest[l.Foot]; _leg[k] = l; }
    }
    static T Find<T>(Node n) where T : Node { if (n is T t) return t; foreach (var c in n.GetChildren()) { var r = Find<T>(c); if (r != null) return r; } return null; }
    static IEnumerable<Node> All(Node n) { foreach (var c in n.GetChildren()) { yield return c; foreach (var d in All(c)) yield return d; } }
    static void Join(Dictionary<string, (Material m, List<Vector3> v, List<Vector3> n, List<float> t, List<Vector2> u, List<int> b, List<float> w, List<int> i)> parts, Mesh mesh, int k)
    {
        var mat = mesh.SurfaceGetMaterial(k); string name = mat?.ResourceName ?? "none"; if (!parts.TryGetValue(name, out var p)) parts[name] = p = (mat, new(), new(), new(), new(), new(), new(), new()); var a = mesh.SurfaceGetArrays(k); int at = p.v.Count;
        var v = a[(int)Mesh.ArrayType.Vertex].AsVector3Array(); p.v.AddRange(v); p.n.AddRange(a[(int)Mesh.ArrayType.Normal].AsVector3Array()); var t = a[(int)Mesh.ArrayType.Tangent].AsFloat32Array(); if (t.Length == v.Length * 4) p.t.AddRange(t); else for (int i = 0; i < v.Length; i++) p.t.AddRange(new[] { 1f, 0, 0, 1 }); var u = a[(int)Mesh.ArrayType.TexUV].AsVector2Array(); p.u.AddRange(u.Length == v.Length ? u : new Vector2[v.Length]);
        var b = a[(int)Mesh.ArrayType.Bones].AsInt32Array(); var w = a[(int)Mesh.ArrayType.Weights].AsFloat32Array(); int per = b.Length / Math.Max(1, v.Length); for (int i = 0; i < v.Length; i++) for (int j = 0; j < 4; j++) { p.b.Add(b[i * per + j]); p.w.Add(w[i * per + j]); }
        foreach (int i in a[(int)Mesh.ArrayType.Index].AsInt32Array()) p.i.Add(i + at);
    }
    void Turn(string bone, float x, float y = 0, float z = 0) => _s.SetBonePoseRotation(_b[bone], Quaternion.FromEuler(new Vector3(x, y, z)));

    /// <summary>One picture's worth of walking along +z of this node. The feet are left in world places for the crowd.</summary>
    public void Walk(float dt)
    {
        _t += dt; Phase += dt * Speed / (Size * StepLen * 2); Phase -= Mathf.Floor(Phase); float w = Phase * Mathf.Tau; { float z = Position.Z + Speed * dt; Position = new(Position.X, Core.CityPlan.Ground(0, z + 4) * 0.5f + Core.CityPlan.Ground(0, z - 6) * 0.5f, z); }
        float bob = -0.085f - 0.028f * Mathf.Cos(2 * w), sway = Mathf.Sin(w) * 0.075f, yaw = Mathf.Cos(w) * 0.075f, roll = Mathf.Sin(w) * 0.035f; var hipQ = Quaternion.FromEuler(new Vector3(0.02f, yaw, roll)); int hips = _b["hips"]; var hipP = _rest[hips] + new Vector3(sway, bob, 0);
        _s.SetBonePosePosition(hips, hipP - _rest[0]); _s.SetBonePoseRotation(hips, hipQ);
        for (int k = 0; k < 2; k++)
        {
            float p = Phase + (k == 0 ? 0 : 0.5f); p -= Mathf.Floor(p); const float stance = 0.62f; float reach = StepLen * 2 * stance, z, y = 0, pitch = 0; bool down = p < stance;
            if (down) { z = reach * (0.5f - p / stance); float off = Mathf.Clamp((p / stance - 0.8f) / 0.2f, 0, 1); pitch = off * off * 0.55f; y = off * off * 0.05f; } else { float s = (p - stance) / (1 - stance), e = s * s * (3 - 2 * s); z = reach * (e - 0.5f); y = Mathf.Sin(s * Mathf.Pi) * 0.27f + (1 - e) * 0.05f; pitch = Mathf.Lerp(0.55f, -0.18f, e) * (1 - Mathf.Max(0, s - 0.85f) / 0.15f); }
            var l = _leg[k]; var ankle = l.Ankle + new Vector3(-l.Ankle.X * 0.4f, y, z + 0.02f); var hip = hipP + hipQ * (l.Hip - _rest[hips]);
            Quaternion inv = hipQ.Inverse(); var (q1, q2) = Reach(l, hip, ankle); _s.SetBonePoseRotation(l.Thigh, inv * q1); _s.SetBonePoseRotation(l.Shin, q1.Inverse() * q2); _s.SetBonePoseRotation(l.Foot, q2.Inverse() * Quaternion.FromEuler(new Vector3(pitch, 0, 0))); _s.SetBonePoseRotation(l.Toe, Quaternion.FromEuler(new Vector3(-pitch * 0.85f, 0, 0)));
            bool hit = down && !Down[k]; Down[k] = down && p < stance * 0.8f; Foot[k] = ToGlobal(new Vector3(ankle.X, 0, ankle.Z + 0.2f)); if (hit) Hit?.Invoke(Foot[k]);
        }
        float br = Mathf.Sin(_t * 1.1f) * 0.012f, r = Roar; Turn("spine_1", 0.03f - r * 0.05f, -yaw * 0.7f, -roll * 0.6f); Turn("spine_2", br - r * 0.06f, -yaw * 0.6f, -roll * 0.4f); Turn("chest", br - r * 0.1f, -yaw * 0.5f, 0); Turn("neck_1", -0.02f + 0.02f * Mathf.Cos(2 * w - 0.6f) - r * 0.12f, Mathf.Sin(_t * 0.31f) * 0.1f, 0); Turn("neck_2", 0.03f - r * 0.12f, Mathf.Sin(_t * 0.31f - 0.4f) * 0.12f, 0); Turn("head", 0.05f + 0.025f * Mathf.Cos(2 * w - 1.1f) - r * 0.12f, Mathf.Sin(_t * 0.31f - 0.7f) * 0.14f, Mathf.Sin(_t * 0.23f) * 0.04f); Turn("jaw", 0.05f + 0.03f * Mathf.Sin(_t * 1.1f) + r * 0.95f);
        for (int i = 1; i <= 10; i++) Turn("tail_" + i, i < 4 ? 0.012f : -0.004f, 0.075f * Mathf.Sin(w - i * 0.42f) + 0.02f * Mathf.Sin(_t * 0.5f - i * 0.3f), 0);
        foreach (int s in new[] { 1, -1 }) { string q = s > 0 ? "_L" : "_R"; float a = Mathf.Sin(w) * -s; Turn("upperarm" + q, 0.12f * a + 0.1f - r * 0.25f, 0, s * (0.05f + r * 0.2f)); Turn("forearm" + q, -0.2f + 0.08f * a, 0, 0); Turn("hand" + q, 0.12f - 0.1f * a, 0, 0); }
        for (int i = 1; i <= 3; i++) Turn("x_lure_" + i, 0.05f * Mathf.Sin(2 * w - i * 0.7f), 0.05f * Mathf.Sin(w - i * 0.8f), 0.03f * Mathf.Sin(_t * 1.7f - i));
    }
    public event Action<Vector3> Hit;
    /// <summary>Thigh and shin as turns in the space of the model, so that the shin ends at the ankle; the knee stays on the side where it is in the resting pose.</summary>
    static (Quaternion, Quaternion) Reach(in Leg l, Vector3 hip, Vector3 ankle)
    {
        Vector3 t = l.Knee - l.Hip, s = l.Ankle - l.Knee, d = ankle - hip; float a = t.Length(), b = s.Length(), c = Mathf.Clamp(d.Length(), Mathf.Abs(a - b) + 0.02f, a + b - 0.004f); var u = d.Normalized(); var rest = (l.Ankle - l.Hip).Normalized(); var pole = t - rest * t.Dot(rest); pole = (pole - u * pole.Dot(u)).Normalized();
        float x = (a * a - b * b + c * c) / (2 * c), h = Mathf.Sqrt(Mathf.Max(0, a * a - x * x)); var knee = u * x + pole * h; return (new Quaternion(t.Normalized(), knee.Normalized()), new Quaternion(s.Normalized(), (u * c - knee).Normalized()));
    }
}
