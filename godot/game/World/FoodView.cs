using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Stand-in for the city and street lanes: simple shapes, one draw call for each kind.</summary>
public partial class FoodView : Node3D
{
    readonly Food food; readonly bool crowd; readonly MultiMeshInstance3D[] kinds = new MultiMeshInstance3D[16]; int[] slot; int known; readonly int[] used = new int[16]; const int Spare = 256;   // room for things that are laid down during play
    public FoodView() { }
    /// <summary>crowd: CrowdView draws people, cars and the animals of the beach; this one only what is left.</summary>
    public FoodView(Food f, bool crowd = false) { food = f; this.crowd = crowd; }
    bool Mine(int i) { var k = (FoodKind)food.Kind[i]; return k is not (FoodKind.Tree or FoodKind.Rock) && !(DebrisView.On && k == FoodKind.Debris) && food.Kind[i] < 16 /* PlantsView and IslesView draw them */ && !(crowd && (k is FoodKind.Person or FoodKind.Car or FoodKind.Truck or FoodKind.Animal or FoodKind.Lamp or FoodKind.Boat)); }
    public override void _Ready()
    {
        var count = new int[16]; slot = new int[known = food.Count]; for (int i = 0; i < food.Count; i++) slot[i] = Mine(i) ? count[food.Kind[i]]++ : -1;
        for (int k = 0; k < 16; k++) if (count[k] > 0 || (FoodKind)k == FoodKind.Debris)
            {
                var (mesh, color) = Shape((FoodKind)k); mesh.SurfaceSetMaterial(0, new StandardMaterial3D { AlbedoColor = color, Roughness = 0.7f, VertexColorUseAsAlbedo = true });
                AddChild(kinds[k] = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, InstanceCount = count[k] + Spare, VisibleInstanceCount = used[k] = count[k] } });
            }
        for (int i = 0; i < food.Count; i++) if (slot[i] >= 0) Dress(i);
    }
    void Dress(int i)
    {
        { Place(i); uint h = (uint)i * 2654435761; kinds[food.Kind[i]].Multimesh.SetInstanceColor(slot[i], Color.FromHsv((h >> 8 & 255) / 255f, 0.35f, 0.55f + (h >> 16 & 255) / 600f)); }
    }
    static (ArrayMesh, Color) Shape(FoodKind k)
    {
        PrimitiveMesh m = k switch { FoodKind.Person => new CapsuleMesh { Radius = 0.45f, Height = 3.5f, RadialSegments = 8, Rings = 3 }, FoodKind.Car => new BoxMesh { Size = new Vector3(1.1f, 0.85f, 2.6f) }, FoodKind.Tree => new SphereMesh { Radius = 1, Height = 2.4f, RadialSegments = 10, Rings = 6 }, _ => new SphereMesh { Radius = 0.8f, Height = 1, RadialSegments = 8, Rings = 4 } };
        var a = new ArrayMesh(); a.Surface(Mesh.PrimitiveType.Triangles, m.GetMeshArrays()); return (a, k == FoodKind.Tree ? new Color(0.35f, 0.6f, 0.25f) : Colors.White);
    }
    void Place(int i)
    {
        float s = food.Size[i], lift = (FoodKind)food.Kind[i] switch { FoodKind.Person => 1.75f, FoodKind.Tree => 1.6f, _ => 0.5f };
        kinds[food.Kind[i]].Multimesh.SetInstanceTransform(slot[i], new Transform3D(new Basis(Vector3.Up, food.Yaw[i]).Scaled(Vector3.One * s), new Vector3(food.X[i], food.Y[i] + lift * s, food.Z[i])));
    }
    void Late()
    {
        if (food.Count > slot.Length) Array.Resize(ref slot, food.Count + food.Count / 4 + 256); /* with room: every new piece of rubble copied all 28 000 places, up to 36 ms with the collection it brought */ int was = known; known = food.Count; for (int i = was; i < food.Count; i++) { int k = food.Kind[i]; slot[i] = -1; if (k >= 16 || (FoodKind)k is FoodKind.Tree or FoodKind.Rock || DebrisView.On && (FoodKind)k == FoodKind.Debris || kinds[k] == null || used[k] >= kinds[k].Multimesh.InstanceCount) continue; slot[i] = used[k]++; kinds[k].Multimesh.VisibleInstanceCount = used[k]; if (food.Alive[i]) Dress(i); }
    }
    public void Apply(List<SimEvent> events)
    {
        if (food.Count > known) Late();
        foreach (var e in events) if (e.Kind == EventKind.Back && e.Target >= 0 && slot[e.Target] >= 0) Dress(e.Target);
        foreach (var e in events) if (e.Kind is EventKind.Eat or EventKind.Crush && e.Target >= 0 && slot[e.Target] >= 0) kinds[food.Kind[e.Target]].Multimesh.SetInstanceTransform(slot[e.Target], new Transform3D(Basis.FromScale(Vector3.One * 1e-6f), new Vector3(e.X, -500, e.Z)));
    }
}
