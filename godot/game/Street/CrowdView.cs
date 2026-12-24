using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Draws people, cars and the small animals of the beach: every picture the ones near enough to be seen are handed to the card in one buffer for each mesh.</summary>
public partial class CrowdView : Node3D
{
    readonly World w; readonly Crowd c; readonly Food food; MultiMesh people, crabs; readonly MultiMesh[] cars = new MultiMesh[3]; float[] pb, kb; readonly float[][] cb = new float[3][]; readonly int[] cn = new int[3]; int[] small; public float Reach = 400;
    public CrowdView() { }
    public CrowdView(World world) { w = world; c = w.Crowd; food = w.Food; }
    public override void _Ready()
    {
        float h = w.Island.Half; var all = new Aabb(new(-h, -5, -h), new(2 * h, 80, 2 * h)); MultiMesh Add(Mesh m, int n) { var mm = Surfaces.Many(m, Math.Max(1, n)); mm.VisibleInstanceCount = 0; AddChild(new MultiMeshInstance3D { Multimesh = mm, CustomAabb = all }); return mm; }
        people = Add(StreetShapes.Person(Surfaces.Mat("street/person")), c.People); pb = new float[Math.Max(1, c.People) * 16]; var paint = Surfaces.Mat("street/car"); for (int k = 0; k < 3; k++) { cars[k] = Add(StreetShapes.Car(k, paint), c.Cars); cb[k] = new float[Math.Max(1, c.Cars) * 16]; }
        var l = new System.Collections.Generic.List<int>(); for (int i = 0; i < food.Count; i++) if (food.Kind[i] == (byte)FoodKind.Animal) l.Add(i); small = l.ToArray(); crabs = Add(StreetShapes.Crab(Surfaces.Mat("street/crab")), small.Length); kb = new float[Math.Max(1, small.Length) * 16];
    }
    public void Draw(float blend, Vector3 eye)
    {
        float back = (1 - blend) * World.Dt, far = Reach * Reach; int n = 0; for (int i = 0; i < c.People; i++)
        {
            if (!food.Alive[c.PersonFood[i]]) continue; float x = c.X[i] - c.Vx[i] * back, z = c.Z[i] - c.Vz[i] * back, dx = x - eye.X, dz = z - eye.Z; if (dx * dx + dz * dz > far) continue; int o = n++ * 16; Surfaces.Put(pb, o, c.Yaw[i], 1, x, c.Y[i] + 0.02f, z); pb[o + 12] = c.Phase[i]; pb[o + 13] = MathF.Sqrt(c.Vx[i] * c.Vx[i] + c.Vz[i] * c.Vz[i]); pb[o + 14] = i * 0.6180339f % 1; pb[o + 15] = 0;
        }
        Hand(people, pb, n); Array.Clear(cn); for (int i = 0; i < c.Cars; i++)
        {
            if (!food.Alive[c.CarFood[i]]) continue; int k = c.CarKind[i], o = cn[k]++ * 16; float v = c.Cv[i] * back; Surfaces.Put(cb[k], o, c.Cyaw[i], 1, c.Cx[i] - MathF.Sin(c.Cyaw[i]) * v, c.Cy[i] + 0.02f, c.Cz[i] - MathF.Cos(c.Cyaw[i]) * v); cb[k][o + 12] = i * 0.7548776f % 1; cb[k][o + 13] = 0; cb[k][o + 14] = c.Cv[i] < 0.3f ? 1 : 0; cb[k][o + 15] = 0;
        }
        for (int k = 0; k < 3; k++) Hand(cars[k], cb[k], cn[k]);
        n = 0; foreach (int e in small) { if (!food.Alive[e]) continue; float dx = food.X[e] - eye.X, dz = food.Z[e] - eye.Z, s = food.Size[e]; if (dx * dx + dz * dz > s * s * 160000) continue; int o = n++ * 16; Surfaces.Put(kb, o, food.Yaw[e], s, food.X[e], food.Y[e], food.Z[e]); kb[o + 12] = e * 0.6180339f % 1; kb[o + 13] = MathF.Max(0, MathF.Sin(w.Time * 0.7f + e)); }
        Hand(crabs, kb, n);
    }
    static void Hand(MultiMesh m, float[] b, int n) { if (n > 0) RenderingServer.MultimeshSetBuffer(m.GetRid(), b); m.VisibleInstanceCount = n; }
}
