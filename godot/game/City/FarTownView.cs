using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>The town of one far island (core/City/FarHouses.cs). Every house is drawn at every distance with the shader of the first town, so nothing changes in shape or colour when somebody swims there.
/// From afar: one light body for each of the five plain shapes. Within Near of its shore: the houses of the first town with all their parts (TownView). A house that something breaks is drawn by HouseView.</summary>
public partial class FarTownView : Node3D
{
    static readonly float Near = Main.ArgF("farnear", 1400); /* metres from the shore; the word is for comparing pictures */ readonly Town town; readonly int isle, first, count; readonly Vector3 at; readonly float reach; readonly List<MultiMeshInstance3D> light = new(); (MultiMesh of, int slot)[] where; bool[] shown; TownView fine; int turn; bool near;
    static ShaderMaterial skin; static readonly ArrayMesh[] shapes = new ArrayMesh[Kind.Shapes];
    public FarTownView() { }
    /// <summary>at: the middle of the island, whose child this is; isle: its number in Isles.All.</summary>
    public FarTownView(Town t, int isle, Vector3 at)
    {
        town = t; this.isle = isle; this.at = at; first = int.MaxValue; int last = 0; foreach (var b in t.FarBlocks) if (b.Isle == isle) { first = Math.Min(first, b.First); last = Math.Max(last, b.First + b.Count); reach = MathF.Max(reach, new Vector2(b.X - at.X, b.Z - at.Z).Length() + b.Half); } count = Math.Max(0, last - first);
    }
    /// <summary>Street lamps: two on each piece of street, on opposite sides.</summary>
    public FarPlan Plan { set => plan = value; } FarPlan plan; readonly List<(Vector3 at, float yaw)> lamps = new(); Node3D pools;
    void Lamp()
    {
        if (Lamps.Parts.Pole == null) return; var ground = town.Island; foreach (var s in plan.Streets) for (int k = 0; k < 2; k++)
        {
            if (s.Half != FarPlan.Road) continue; float t = k == 0 ? 0.27f : 0.73f, side = (k == 0 ? 1 : -1) * (s.Half + 0.8f), x = Mathf.Lerp(s.X0, s.X1, t), z = Mathf.Lerp(s.Z0, s.Z1, t), yaw; if (s.Z0 == s.Z1) { z += side; yaw = side > 0 ? Mathf.Pi : 0; } else { x += side; yaw = side > 0 ? -Mathf.Pi / 2 : Mathf.Pi / 2; } lamps.Add((new Vector3(at.X + x, ground.HeightAt(at.X + x, at.Z + z), at.Z + z), yaw));
        }
        if (lamps.Count == 0) return; AddChild(pools = new Node3D()); void Many(Mesh m, Vector3 off, float seen, float big = 1, float from = 0) { var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = m, InstanceCount = lamps.Count }; for (int i = 0; i < lamps.Count; i++) mm.SetInstanceTransform(i, new Transform3D(new Basis(Vector3.Up, lamps[i].yaw), lamps[i].at - at) * new Transform3D(Basis.FromScale(Vector3.One * big), off)); pools.AddChild(new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeBegin = from > 0 ? from + reach : 0, VisibilityRangeEnd = seen + reach, CustomAabb = new Aabb(new(-reach, -10, -reach), new(2 * reach, 120, 2 * reach)) }); }
        Many(Lamps.Parts.Pole, Vector3.Zero, 420); Many(Lamps.Parts.Head, new(0, Lamps.Height - 0.05f, Lamps.Reach), 300); Many(Lamps.Parts.Head, new(0, Lamps.Height, Lamps.Reach), 6000, 3.5f, 300); /* from the sea a lamp would be smaller than a point */ Many(Lamps.Parts.Light, new(0, 0.06f, Lamps.Reach), 2500);
    }
    public override void _ExitTree() { if (Lamps.Away == lamps) Lamps.Away = null; }
    static int Plain(int shape) => shape < Kind.First ? shape : Kind.Of(shape).Edge ? Kind.Straight(shape) /* cranes and quays are no boxes */ : 0;
    static ArrayMesh Body(int s) => shapes[s] ??= TownShapes.House(s, false, skin);
    static bool Turned(in Building b) => Plain(b.Shape) >= Kind.First; static Basis Way(in Building b) => Turned(b) ? new Basis(Vector3.Up, Kind.Turn(b.Shape) * Mathf.Pi / 2) : Basis.Identity;
    static Color Look(in Building b) { bool odd = Turned(b) && (Kind.Turn(b.Shape) & 1) != 0; return new Color(odd ? b.D : b.W, odd ? b.W : b.D, b.H, Kind.Paint(b)); }
    bool Stands(int id) => town.Buildings[id].Down <= 0 && !town.Opened.ContainsKey(id);

    public override void _Ready()
    {
        if (count == 0) return; if (skin == null || !IsInstanceValid(skin)) { skin = TownView.Skin(); Array.Clear(shapes); }
        var of = new List<int>[Kind.Shapes]; for (int i = first; i < first + count; i++) (of[Plain(town.Buildings[i].Shape)] ??= new()).Add(i); where = new (MultiMesh, int)[count]; shown = new bool[count];
        for (int s = 0; s < of.Length; s++)
        {
            if (of[s] is not { } l) continue; var mm = Surfaces.Many(Body(s), l.Count); for (int k = 0; k < l.Count; k++) { var b = town.Buildings[l[k]]; mm.SetInstanceTransform(k, new Transform3D(Way(b), new Vector3(b.X, b.Y, b.Z) - at)); mm.SetInstanceCustomData(k, Look(b)); where[l[k] - first] = (mm, k); shown[l[k] - first] = true; }
            var n = new MultiMeshInstance3D { Multimesh = mm, VisibilityRangeEnd = 64000, ExtraCullMargin = 4000, CustomAabb = new Aabb(new(-reach, -10, -reach), new(2 * reach, 260, 2 * reach)) }; AddChild(n); light.Add(n);
        }
        if (plan != null) Lamp();
        AddChild(fine = new TownView(town, first, count) { Position = -at, Visible = false }); for (int i = first; i < first + count; i++) if (!Stands(i)) Show(i, false);
    }
    public void Range(float r) => fine?.Range(r);
    /// <summary>Every picture: near or far, and one house in turn is looked at, for what went without a word (an online guest who comes late).</summary>
    public void Follow(Camera3D cam)
    {
        if (count == 0) return; var eye = cam.GlobalPosition; var o = GlobalPosition; float d = new Vector2(eye.X - o.X, eye.Z - o.Z).Length() - reach; bool now = d < (near ? Near + 150 : Near); if (now != near) { near = now; fine.Visible = near; foreach (var n in light) n.Visible = !near; } if (near) fine.Draw(cam, Quality.ShadowReach);
        if (lamps.Count > 0) { if (d < 120 && IsVisibleInTree()) Lamps.Away = lamps; else if (Lamps.Away == lamps) Lamps.Away = null; }
        for (int k = 0; k < 2; k++) { turn = (turn + 1) % count; int id = first + turn; bool up = town.Buildings[id].Down <= 0; if (up == shown[turn] || up && town.Opened.ContainsKey(id)) continue; Show(id, up); }
    }
    public void Cut(int house, bool on) => fine?.Cut(house, on);
    public bool Has(int house) => house >= first && house < first + count;
    /// <summary>One house out of the picture, or back.</summary>
    public void Show(int house, bool on)
    {
        int i = house - first; shown[i] = on; var (mm, slot) = where[i]; var b = town.Buildings[house]; mm.SetInstanceTransform(slot, on ? new Transform3D(Way(b), new Vector3(b.X, b.Y, b.Z) - at) : new Transform3D(Basis.FromScale(Vector3.One * 1e-5f), new(0, -900, 0))); fine.Show(house, on);
    }
    /// <summary>A block is swallowed: its houses leave the town and come back as one body of their own, for the way into the mouth. Null if nothing of it stood.</summary>
    public Node3D Take(in Town.FarBlock b)
    {
        var mid = new Vector3(b.X, 0, b.Z); Node3D all = null; for (int s = 0; s < Kind.Shapes; s++)
        {
            var l = new List<int>(); for (int i = b.First; i < b.First + b.Count; i++) if (shown[i - first] && Plain(town.Buildings[i].Shape) == s) l.Add(i); if (l.Count == 0) continue; mid.Y = town.Buildings[l[0]].Y; all ??= new Node3D { Position = mid };
            var mm = Surfaces.Many(Body(s), l.Count); for (int k = 0; k < l.Count; k++) { var h = town.Buildings[l[k]]; mm.SetInstanceTransform(k, new Transform3D(Way(h), new Vector3(h.X, h.Y, h.Z) - all.Position)); mm.SetInstanceCustomData(k, Look(h)); } all.AddChild(new MultiMeshInstance3D { Multimesh = mm, CustomAabb = new Aabb(new(-60, -20, -60), new(120, 280, 120)), ExtraCullMargin = 400 });
        }
        for (int i = b.First; i < b.First + b.Count; i++) if (shown[i - first]) Show(i, false); return all;
    }
}
