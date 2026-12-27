using System; using Deepmaw.Core; using Godot;
namespace Deepmaw;

/// <summary>Footprints from above: somebody walks along the beach, in a bow, and the lens hangs over the way it came. One program takes all pictures of a list, one after the other (the town is loaded once).
/// SCENE=res://demo/prints.tscn T=400 bash tools/port/shot.sh dir/last.png --list=deepmaw:1.6,ferrox:8:slant [--hour=16] [--off=4 metres up the beach] [--walk=5 seconds] ; the pictures: dir/last_deepmaw_1.6.png ...</summary>
public partial class PrintsDemo : Node3D
{
    World w; Camera3D cam; KaijuView v; PrintsView prints; SeaView sea; Monster m; int n = -6, at; string[] list; string shot;
    public override void _Ready()
    {
        if (Main.Arg("size") is string s && s.Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); } shot = Main.Arg("shot", "user://prints.png"); list = Main.Arg("list", "deepmaw:1.6").Split(',');
        w = new World(new MatchSetup { Seed = 7, Hour = Main.ArgF("hour", 16), StartR = 1.6f }); if (Main.Arg("town") != null) Populate.Town(w); AddChild(new Quality()); AddChild(new Stage(w, Main.ArgF("hour", 16))); AddChild(sea = new SeaView(w.Island, w.Sea)); AddChild(prints = new PrintsView(w)); AddChild(cam = new Camera3D { Fov = 40, Near = 0.1f, Far = 3000, Current = true }); GD.Print("READY scene");
    }
    void Next()
    {
        var a = list[at].Split(':'); float r = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture), th = 1 + 0.5f * at, d = w.Island.CoastAt(th) - Main.ArgF("off", r < 4 ? 7 : 9), x = MathF.Cos(th) * d, z = MathF.Sin(th) * d, yaw = MathF.Atan2(-MathF.Sin(th), MathF.Cos(th)); bool slant = a.Length > 2;
        if (m != null) { m.Alive = false; v.QueueFree(); } m = w.Add(new Monster(Enum.Parse<Species>(a[0], true), x, z, r, yaw) { IsPlayer = true, GrowthMul = 0 }); m.Y = m.PrevY = w.Island.HeightAt(x, z); AddChild(v = new KaijuView(m, w)); v.Draw(1, 1 / 60f); prints.Follow(1 / 60f);
        int all = (int)(60 * Main.ArgF("walk", 4.5f * MathF.Sqrt(MathF.Max(1, r / 1.6f)))); float x0 = x, z0 = z, want = MathF.Max(2, Main.ArgF("off", r < 4 ? 7 : 9)); for (int i = 0; i < all; i++) { float here = MathF.Atan2(m.Z, m.X), off = w.Island.CoastAt(here) - MathF.Sqrt(m.X * m.X + m.Z * m.Z), b = MathF.Atan2(-MathF.Sin(here), MathF.Cos(here)) + Math.Clamp((off - want) / r * 0.4f, -0.5f, 0.5f) + 0.25f * MathF.Sin(7 * i / (float)all); m.In = default; m.In.MoveX = MathF.Sin(b); m.In.MoveZ = MathF.Cos(b); w.Step(); w.Events.Clear(); v.Draw(1, 1 / 60f); prints.Follow(1 / 60f); if (i == all * 13 / 20) { (x0, z0) = (m.X, m.Z); yaw = m.Yaw; } }
        var mid = new Vector3(x0, w.Island.HeightAt(x0, z0), z0); var ahead = new Vector3(MathF.Sin(yaw), 0, MathF.Cos(yaw)); cam.LookAtFromPosition(mid + (slant ? 3.2f * r * Vector3.Up - 5 * r * ahead : 9 * r * Vector3.Up), mid, slant ? Vector3.Up : ahead); v.Visible = false; GD.Print($"READY {list[at]}: {prints.Alive} prints, walked {new Vector2(m.X - x, m.Z - z).Length() / r:F1} R");
    }
    public override void _Process(double delta)
    {
        if (n++ < 0) { prints.Follow(1 / 60f); return; } if (n == 1) Next(); sea.Follow(cam.GlobalPosition, w.Time); prints.Follow(1 / 60f); if (n < 6) return;
        var pic = GetViewport().GetTexture().GetImage(); string own = shot.Replace(".png", "_" + list[at].Replace(':', '_') + ".png"); pic.SavePng(own); GD.Print($"SHOT {own}"); n = 0; if (++at < list.Length) return; pic.SavePng(shot); SetProcess(false); QuitGuard.Now(GetTree());
    }
}
