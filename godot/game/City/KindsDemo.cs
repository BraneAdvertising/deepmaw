using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Every kind of house side by side.  SCENE=res://demo/kinds.tscn bash tools/port/shot.sh out.png [--from=0 --count=9 --far --torn --heat=0.9 --hour=15 --cam=x,y,z,tx,ty,tz]</summary>
public partial class KindsDemo : Node3D
{
    int frames;
    public override void _Ready()
    {
        if (Main.Arg("size") is string s && s.Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); }
        (string, Variant)[] T() => new (string, Variant)[] { ("facade_col", Surfaces.Layers("facades_col")), ("facade_nrm", Surfaces.Layers("facades_nrm")), ("wall_col", Surfaces.Layers("walls_col")), ("wall_nrm", Surfaces.Layers("walls_nrm")), ("ground_col", Surfaces.Layers("ground_col")), ("ground_nrm", Surfaces.Layers("ground_nrm")), ("shop_words", GD.Load<Texture2D>("res://assets/street/words.png")) }; var whole = Surfaces.Mat("city/house", T()); var torn = Surfaces.Mat("city/ruin", T());
        bool far = Main.Arg("far") != null, open = Main.Arg("torn") != null; float x = 0, high = 0, y0 = Island.Plate; int from = (int)Main.ArgF("from", 0), to = Math.Min(Kind.All.Length, from + (int)Main.ArgF("count", 99)); var r = new Rng(9);
        for (int i = from; i < to; i++)
        {
            var k = Kind.All[i]; int shape = Kind.First + 4 * i; var b = new Building { X = x + k.W / 2, Z = -k.D / 2, Y = y0, W = k.W, D = k.D, H = k.H, Shape = shape, Skin = k.Skins[r.Int(k.Skins.Length)], Seed = r.Range(0.05f, 0.95f) }; x += k.W + 8; high = MathF.Max(high, k.H);
            if (!open) { var buf = new float[16]; Surfaces.Put(buf, 0, 0, 1, 0, 0, 0); buf[12] = b.W; buf[13] = b.D; buf[14] = b.H; buf[15] = Kind.Paint(b); AddChild(new MultiMeshInstance3D { Multimesh = Surfaces.Many(TownShapes.House(shape, !far, whole), 1, buf), Position = new(b.X, y0, b.Z), CustomAabb = new Aabb(new(-60, -2, -60), new(120, 220, 120)) }); }
            else { var h = new House(i, b); Span<int> cut = stackalloc int[4000]; h.Carve(b.X + k.W * 0.3f, y0 + 9, 0, b.X + k.W * 0.3f, y0 + 9, -5, 7, cut, Main.ArgF("heat", 0), -9); var m = new RuinMesh(); new Ruin().Build(h, h.Cells, m); var n = new MeshInstance3D { Mesh = HouseView.MeshOf(m, torn), Position = new(b.X, y0, b.Z) }; AddChild(n); n.SetInstanceShaderParameter("house", new Vector4(b.W, b.D, b.H, Kind.Paint(b))); }
            GD.Print($"READY {k.Name} {k.W} x {k.D} x {k.H:F0} m, near {TownShapes.House(shape, true, whole).SurfaceGetArrayIndexLen(0) / 3} triangles, far {TownShapes.House(shape, false, whole).SurfaceGetArrayIndexLen(0) / 3}");
        }
        AddChild(new Look(Main.ArgF("hour", 15), "clear")); AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new(3000, 3000) }, Position = new(0, y0, 0), MaterialOverride = new StandardMaterial3D { AlbedoColor = new(0.2f, 0.2f, 0.2f), Roughness = 0.95f } });
        var cam = new Camera3D { Fov = 40, Far = 4000 }; AddChild(cam); if (Main.Arg("cam") is string c) { var q = Array.ConvertAll(c.Split(','), v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)); cam.LookAtFromPosition(new(q[0], y0 + q[1], q[2]), new(q[3], y0 + q[4], q[5])); } else cam.LookAtFromPosition(new(x * 0.35f, y0 + high * 0.75f + 12, MathF.Max(x * 0.85f, high * 1.9f)), new(x / 2 - 2, y0 + high * 0.42f, -8)); cam.MakeCurrent();
    }
    public override void _Process(double delta) { if (++frames == 8 && Main.Arg("shot") is string f) Shoot(f); }
    async void Shoot(string file) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(file); GD.Print($"SHOT {file}"); GetTree().Quit(); }
}
