using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Deepmaw.Core;
using Godot;
using Making;

namespace Deepmaw;

/// <summary>The studio of the workshop: a sheet of pictures of each made thing in the game's light: from the front, aslant, from its right, its back, its left, from above, and beside a person of 1.80 m. tools/make/workshop.sh calls it.
/// --list=file: a line for each: code TAB word TAB seed TAB age TAB style ("broken:word" throws the parts about). --into=folder: code.png. Colours, roughness and metal of the parts; </summary>
public partial class MakeStudio : Node3D
{
    const int Cell = 400; public sealed record Order(string Code, string Word, uint Seed, float Age, float Style, bool Near = false, bool Figure = false);
    readonly List<Order> orders = new(); string into; Camera3D cam; MeshInstance3D thing; Node3D person; Image sheet; int at = -1, view = 7, wait; float y0; Vector3 middle; float round, side; ulong began;
    public static ArrayMesh Shape(Making.Thing t, float age, int level, bool flat, bool typed) => Built(t, age, level, flat, typed);
    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    public override void _Ready()
    {
        GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(2 * Cell, Cell); Making.Street.Fill(); OfStreet.UnionWith(Recipes.Names); Making.Life.Animals.Fill(); MakeControls.Fill(); Words.Fill(); MakeControls.Fill(); into = Main.Arg("into"); foreach (string l in File.ReadLines(Main.Arg("list"))) { var c = l.Split('\t'); if (c.Length >= 5) orders.Add(new(c[0], c[1], uint.Parse(c[2]), F(c[3]), F(c[4]), c.Length > 5 && c[5] == "near", c.Length > 5 && c[5] == "figure")); }
        if (Main.Arg("street") != null) { SetProcess(false); AddChild(new MakeStreet(orders, into)); return; }
        y0 = Island.Plate; AddChild(new Look(Main.ArgF("hour", 14), "clear")); AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new(3000, 3000) }, Position = new(0, y0, 0), MaterialOverride = new StandardMaterial3D { AlbedoColor = new(0.36f, 0.36f, 0.35f), Roughness = 0.95f } });
        AddChild(cam = new Camera3D { Fov = 28, Near = 0.02f, Far = 3000 }); cam.Current = true; AddChild(thing = new MeshInstance3D { Position = new(0, y0, 0) }); AddChild(person = new MeshInstance3D { Mesh = StreetShapes.Person(new StandardMaterial3D { AlbedoColor = new(0.62f, 0.62f, 0.62f), Roughness = 0.9f }), Visible = false }); began = Time.GetTicksMsec();
    }
    /// <summary>A thing as the game draws it; flat: its coarsest shape in one plain colour, on purpose poor (a control for the judge of quality).</summary>
    /// <summary>Things of the street are drawn as the street draws them (Shown), all else as the game draws what is typed (MakeView). They are two different surfaces.</summary>
    public static readonly HashSet<string> OfStreet = new();
    static ArrayMesh Built(Making.Thing t, float age, int level, bool flat, bool typed) { if (typed && !flat) return MakeView.Of(t, level, age); var m = Shown.Build(Shown.Work(t, age)[flat ? 2 : level], Shown.Skin); if (flat) { uint c = t.Parts.MaxBy(p => p.Weight).Colour; m.SurfaceSetMaterial(0, new StandardMaterial3D { AlbedoColor = Color.Color8((byte)(c >> 16), (byte)(c >> 8), (byte)c), Roughness = 0.8f }); } return m; }
    bool Next()
    {
        if (++at >= orders.Count) return false; var o = orders[at]; bool broken = o.Word.StartsWith("broken:"); var t = Recipes.Make(broken ? o.Word[7..] : o.Word, o.Seed, o.Age, o.Style); if (broken) MakeControls.Break(t, o.Seed * 7 + 3);
        var m = Built(t, o.Age, 0, false, !OfStreet.Contains(broken ? o.Word[7..] : o.Word)); thing.Mesh = m; var box = m.GetAabb(); middle = box.GetCenter() + new Vector3(0, y0, 0); round = box.Size.Length() / 2; side = box.Size.X / 2; person.Position = new(box.Position.X - 0.45f, y0, box.GetCenter().Z); sheet = Image.CreateEmpty(4 * Cell, 2 * Cell, false, Image.Format.Rgb8); view = 0; return true;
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
