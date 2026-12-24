using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Draws people, cars and the small animals of the beach. Every picture they are sorted into near (fine, with a shadow) and far (plain, without one, only what the camera sees) and handed to the card in one buffer for each mesh.</summary>
public partial class CrowdView : Node3D
{
    /// <summary>One kind of thing in its two versions.</summary>
    sealed class Kind
    {
        readonly MultiMesh near, far; readonly MultiMeshInstance3D close; readonly float[] a, b; int na, nb; readonly float within; float near2; Vector3 eye;
        public Kind(Node3D to, Mesh fine, Mesh plain, int n, float within, Aabb all)
        {
            n = Math.Max(1, n); int m = Math.Min(n, 600); this.within = within; near = Surfaces.Many(fine, m); far = Surfaces.Many(plain, n); near.VisibleInstanceCount = far.VisibleInstanceCount = 0; a = new float[m * 16]; b = new float[n * 16];
            to.AddChild(close = new MultiMeshInstance3D { Multimesh = near, CustomAabb = all }); to.AddChild(new MultiMeshInstance3D { Multimesh = far, CustomAabb = all, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        public void Begin(Vector3 at, float things) { eye = at; na = nb = 0; float r = within * things; near2 = r * r; close.CustomAabb = new Aabb(at.X - r - 8, -5, at.Z - r - 8, 2 * r + 16, 85, 2 * r + 16); }   // a small box: the far rings of the shadow map leave it out
        /// <summary>Room for one more, or null when it is not to be seen.</summary>
        public float[] Place(float x, float z, float size, in View v, out int o)
        {
            float dx = x - eye.X, dz = z - eye.Z; if (dx * dx + dz * dz < near2 * size * size && na * 16 < a.Length) { o = na++ * 16; return a; }
            o = 0; if (!v.Sees(x, z)) return null; o = nb++ * 16; return b;
        }
        public void End() { Hand(near, a, na); Hand(far, b, nb); }
        static void Hand(MultiMesh m, float[] f, int n) { if (n > 0) RenderingServer.MultimeshSetBuffer(m.GetRid(), f); m.VisibleInstanceCount = n; }
    }
    /// <summary>The sides of what the camera sees, a little widened.</summary>
    readonly struct View
    {
        readonly Plane l, r; readonly float y; public View(Camera3D c) { var f = c.GetFrustum(); l = f[2]; r = f[4]; y = c.GlobalPosition.Y; }
        public bool Sees(float x, float z) => Side(l, x, z) && Side(r, x, z);
        /* a plane leans when the camera looks down, so foot and eye height are both asked */
        bool Side(Plane p, float x, float z) { float q = p.Normal.X * x + p.Normal.Z * z - p.D; return MathF.Min(q, q + p.Normal.Y * y) < 8; }
    }
    readonly World w; readonly Crowd c; readonly Food food; Kind people, crabs; readonly Kind[] cars = new Kind[3]; int[] small; public float Reach = 400, Things = 1;
    public CrowdView() { }
    public CrowdView(World world) { w = world; c = w.Crowd; food = w.Food; }
    public override void _Ready()
    {
        float h = w.Island.Half; var all = new Aabb(new(-h, -5, -h), new(2 * h, 80, 2 * h)); var skin = Surfaces.Mat("street/person"); var paint = Surfaces.Mat("street/car"); var shell = Surfaces.Mat("street/crab");
        people = new Kind(this, StreetShapes.Person(skin), StreetShapes.Person(skin, true), c.People, 40, all); for (int k = 0; k < 3; k++) cars[k] = new Kind(this, StreetShapes.Car(k, paint), StreetShapes.Car(k, paint, true), c.Cars, 80, all);
        var l = new System.Collections.Generic.List<int>(); for (int i = 0; i < food.Count; i++) if (food.Kind[i] == (byte)FoodKind.Animal) l.Add(i); small = l.ToArray(); crabs = new Kind(this, StreetShapes.Crab(shell), StreetShapes.Crab(shell, true), small.Length, 60, all);
    }
    public void Draw(float blend, Camera3D cam)
    {
        var eye = cam.GlobalPosition; var v = new View(cam); float back = (1 - blend) * World.Dt, far = Reach * Reach; people.Begin(eye, Things); for (int i = 0; i < c.People; i++)
        {
            if (!food.Alive[c.PersonFood[i]]) continue; float x = c.X[i] - c.Vx[i] * back, z = c.Z[i] - c.Vz[i] * back, dx = x - eye.X, dz = z - eye.Z; if (dx * dx + dz * dz > far || people.Place(x, z, 1, v, out int o) is not { } b) continue;
            Surfaces.Put(b, o, c.Yaw[i], 1, x, c.Y[i] + 0.02f, z); b[o + 12] = c.Phase[i]; b[o + 13] = MathF.Sqrt(c.Vx[i] * c.Vx[i] + c.Vz[i] * c.Vz[i]); b[o + 14] = i * 0.6180339f % 1; b[o + 15] = 0;
        }
        people.End(); foreach (var k in cars) k.Begin(eye, Things); for (int i = 0; i < c.Cars; i++)
        {
            if (!food.Alive[c.CarFood[i]]) continue; float d = c.Cv[i] * back, x = c.Cx[i] - MathF.Sin(c.Cyaw[i]) * d, z = c.Cz[i] - MathF.Cos(c.Cyaw[i]) * d; if (cars[c.CarKind[i]].Place(x, z, 1, v, out int o) is not { } b) continue;
            Surfaces.Put(b, o, c.Cyaw[i], 1, x, c.Cy[i] + 0.02f, z); b[o + 12] = i * 0.7548776f % 1; b[o + 13] = 0; b[o + 14] = c.Cv[i] < 0.3f ? 1 : 0; b[o + 15] = 0;
        }
        foreach (var k in cars) k.End(); crabs.Begin(eye, Things); foreach (int e in small)
        {
            if (!food.Alive[e]) continue; float dx = food.X[e] - eye.X, dz = food.Z[e] - eye.Z, s = food.Size[e]; if (dx * dx + dz * dz > s * s * 160000 || crabs.Place(food.X[e], food.Z[e], MathF.Min(1, s), v, out int o) is not { } b) continue;
            Surfaces.Put(b, o, food.Yaw[e], s, food.X[e], food.Y[e], food.Z[e]); b[o + 12] = e * 0.6180339f % 1; b[o + 13] = MathF.Max(0, MathF.Sin(w.Time * 0.7f + e)); b[o + 14] = b[o + 15] = 0;
        }
        crabs.End();
    }
}
