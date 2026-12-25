using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Deepmaw.Core;
using Godot;
using Making;

namespace Deepmaw;

/// <summary>The studio of the workshop: a sheet of pictures of each made thing in the game's light: from the front, aslant, from its right, its back, its left, from above, and beside a person of 1.80 m. tools/make/workshop.sh calls it.
/// --list=file: a line for each: code TAB word TAB seed TAB age TAB style ("broken:word" throws the parts about). --into=folder: code.png. Colours, roughness and metal of the parts; writing is drawn nowhere yet and is not in the pictures either.</summary>
public partial class MakeStudio : Node3D
{
    const int Cell = 400; sealed record Order(string Code, string Word, uint Seed, float Age, float Style);
    readonly List<Order> orders = new(); string into; Camera3D cam; MeshInstance3D thing; Node3D person; Image sheet; int at = -1, view = 7, wait; float y0; Vector3 middle; float round, side; readonly Dictionary<(int, bool), StandardMaterial3D> mats = new(); ulong began;
    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    public override void _Ready()
    {
        GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(2 * Cell, Cell); Street.Fill(); MakeControls.Fill(); into = Main.Arg("into"); foreach (string l in File.ReadLines(Main.Arg("list"))) { var c = l.Split('\t'); if (c.Length >= 5) orders.Add(new(c[0], c[1], uint.Parse(c[2]), F(c[3]), F(c[4]))); }
        y0 = Island.Plate; AddChild(new Look(Main.ArgF("hour", 14), "clear")); AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new(3000, 3000) }, Position = new(0, y0, 0), MaterialOverride = new StandardMaterial3D { AlbedoColor = new(0.36f, 0.36f, 0.35f), Roughness = 0.95f } });
        AddChild(cam = new Camera3D { Fov = 28, Near = 0.02f, Far = 3000 }); cam.Current = true; AddChild(thing = new MeshInstance3D { Position = new(0, y0, 0) }); AddChild(person = new MeshInstance3D { Mesh = StreetShapes.Person(new StandardMaterial3D { AlbedoColor = new(0.62f, 0.62f, 0.62f), Roughness = 0.9f }), Visible = false }); began = Time.GetTicksMsec();
    }
    StandardMaterial3D Mat(int look, bool thin)
    {
        if (mats.TryGetValue((look, thin), out var m)) return m; var s = Stuffs.All[look]; m = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = s.Rough, Metallic = s.Metal, CullMode = thin ? BaseMaterial3D.CullModeEnum.Disabled : BaseMaterial3D.CullModeEnum.Back }; if (s.Name == "glass") { m.Transparency = BaseMaterial3D.TransparencyEnum.Alpha; m.AlbedoColor = new(1, 1, 1, 0.35f); } return mats[(look, thin)] = m;
    }
    ArrayMesh Built(Making.Thing t)
    {
        var from = t.Draw(0); var by = new SortedDictionary<(int, bool), List<int>>(); for (int i = 0; i < from.Index.Count; i += 3) { int p = from.Index[i]; var shape = t.Parts[from.Part[p]].Shape; var k = ((int)from.Look[p], shape is Leaves or Shell); if (!by.TryGetValue(k, out var l)) by[k] = l = new(); l.Add(p); l.Add(from.Index[i + 1]); l.Add(from.Index[i + 2]); }
        var m = new ArrayMesh(); foreach (var (k, ix) in by) { var v = new Vector3[ix.Count]; var n = new Vector3[ix.Count]; var c = new Color[ix.Count]; for (int i = 0; i < ix.Count; i++) { V a = from.At[ix[i]], b = from.Normal[ix[i]]; uint q = from.Colour[ix[i]]; v[i] = new(a.X, a.Y, a.Z); n[i] = new(b.X, b.Y, b.Z); c[i] = Color.Color8((byte)(q >> 16), (byte)(q >> 8), (byte)q); } var o = new Godot.Collections.Array(); o.Resize((int)Godot.Mesh.ArrayType.Max); o[(int)Godot.Mesh.ArrayType.Vertex] = v; o[(int)Godot.Mesh.ArrayType.Normal] = n; o[(int)Godot.Mesh.ArrayType.Color] = c; m.Surface(Godot.Mesh.PrimitiveType.Triangles, o); m.SurfaceSetMaterial(m.GetSurfaceCount() - 1, Mat(k.Item1, k.Item2)); } return m;
    }
    bool Next()
    {
        if (++at >= orders.Count) return false; var o = orders[at]; bool broken = o.Word.StartsWith("broken:"); var t = Recipes.Make(broken ? o.Word[7..] : o.Word, o.Seed, o.Age, o.Style); if (broken) MakeControls.Break(t, o.Seed * 7 + 3);
        var m = Built(t); thing.Mesh = m; var box = m.GetAabb(); middle = box.GetCenter() + new Vector3(0, y0, 0); round = box.Size.Length() / 2; side = box.Size.X / 2; person.Position = new(box.Position.X - 0.45f, y0, box.GetCenter().Z); sheet = Image.CreateEmpty(4 * Cell, 2 * Cell, false, Image.Format.Rgb8); view = 0; return true;
    }
    void Aim()
    {
        person.Visible = view == 6; Vector3 to = middle, way = view switch { 0 => new(0, 0.12f, 1), 1 => new(0.75f, 0.5f, 0.85f), 2 => new(1, 0.12f, 0), 3 => new(0, 0.12f, -1), 4 => new(-1, 0.12f, 0), 5 => new(0.001f, 1, 0.02f), _ => new(0.25f, 0.15f, 1) }; float r = round; if (view == 6) { float top = MathF.Max(1.85f, middle.Y - y0 + thing.Mesh.GetAabb().Size.Y / 2), wide = 2 * side + 0.9f; to = new(middle.X - 0.45f, y0 + top / 2, middle.Z); r = MathF.Max(top / 2 * 1.08f, wide / 4 * 1.1f) + round * 0.12f; }
        way = way.Normalized(); cam.LookAtFromPosition(to + way * (r * 1.04f / MathF.Sin(Mathf.DegToRad(cam.Fov / 2))), to, Vector3.Up); if (cam.GlobalPosition.Y < y0 + 0.02f) cam.LookAtFromPosition(cam.GlobalPosition with { Y = y0 + 0.02f }, to, Vector3.Up);
    }
    /// <summary>A picture is taken of the frame before, two frames after the camera has moved; at the start the light has a while to settle.</summary>
    public override void _Process(double delta)
    {
        if (view > 6) { if (!Next()) { GD.Print($"SHOT {orders.Count} sheets in {(Time.GetTicksMsec() - began) / 1000.0:F1} s"); GetTree().Quit(); SetProcess(false); return; } Aim(); wait = at == 0 ? 20 : 3; return; }
        if (--wait > 0) return; var i = GetViewport().GetTexture().GetImage(); i.Convert(Image.Format.Rgb8); if (view < 6) sheet.BlitRect(i, new Rect2I(Cell / 2, 0, Cell, Cell), new(view % 4 * Cell, view / 4 * Cell)); else { sheet.BlitRect(i, new Rect2I(0, 0, 2 * Cell, Cell), new(2 * Cell, Cell)); sheet.SavePng(Path.Combine(into, orders[at].Code + ".png")); }
        if (++view <= 6) { Aim(); wait = 3; }
    }
}
