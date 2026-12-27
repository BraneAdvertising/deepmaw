using System; using System.Collections.Generic; using Deepmaw.Core; using Godot;
namespace Deepmaw;

/// <summary>Every kind of body in space on one board, with the shaders of SkiesView and FinaleView: xvfb-run -a $GODOT --path godot res://demo/space.tscn -- --shot=file.png [--size=1600x1200] [--time=12] [--row=2 (this row alone)]
/// The end of the way, in the game: --finale=folder [--r=6e8] writes a picture at each of the moments below.</summary>
public partial class SpaceDemo : Node3D
{
    int wait = 12; Main main; bool asked; int next; bool busy; int frames; static readonly float[] moments = Array.ConvertAll(Main.Arg("times", "0.6,2,3.4,4.8,6.2,6.8,7.03,7.4,8.2,9.6,11.5,14,16.5,18.8,20.4").Split(','), x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture));
    public override void _Ready()
    {
        if (Main.Arg("finale") != null) { if (Main.Arg("calm") != null) Ui.UiSettings.Flashing = false; float r = Main.ArgF("r", 6e8f); var su = Core.Modes.Setup.Free(7, 2); su.StartR = r; Main.Force = new() { ["shot"] = "none", ["after"] = "0" }; AddChild(main = new Main { Setup = new MatchSetup { Seed = 7, Hour = 15, StartR = r, Rules = su } }); main.Drive = () => { var w = main.World; main.Player.In = default; if (w.Time < 1.5 || asked) return; asked = true; typeof(Core.Modes.Match).GetProperty("Finale").SetValue(w.Match, new Finale(w, main.Player)); }; Main.Force = null; main.ByHand(); main.SetProcess(false); return; }
        if (Main.Arg("size", "1600x1200").Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); }
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.002f, 0.003f, 0.006f), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.3f, 0.4f, 0.6f), AmbientLightEnergy = 0.12f, TonemapMode = Godot.Environment.ToneMapper.Agx, GlowEnabled = true } });
        var to = new Vector3(0.75f, 0.35f, 0.55f).Normalized(); var sun = new DirectionalLight3D { LightEnergy = 2.4f }; AddChild(sun); sun.LookAtFromPosition(to, Vector3.Zero); RenderingServer.GlobalShaderParameterSet("look_sky", new Vector4(0.1f, 0.1f, 0.1f, Main.ArgF("time", 12)));
        var ball = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/scale/orb.gdshader") }; ball.SetShaderParameter("light_to", to); var card = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/scale/cloud.gdshader"), RenderPriority = 1 };
        // kind, form, dice, how large the ball is (0 none), how large the card is (0 none), whether the card lies in its own plane
        var rows = new (int k, int f, float d, float b, float c, bool lie)[][]
        {
            [(0, 0, .2f, 1, 0, false), (0, 1, .5f, 1, 0, false), (0, 2, .85f, 1, 0, false), (1, 0, .3f, 1, 0, false), (2, 0, .4f, .5f, 1.6f, false), (3, 0, .2f, 1, 0, false), (3, 1, .8f, 1, 0, false)],
            [(4, 0, .3f, 1, 0, false), (4, 1, .3f, 1, 0, false), (4, 2, .4f, 1, 0, false), (4, 3, .5f, 1, 0, false), (4, 4, .5f, .62f, 1.43f, true), (4, 5, .5f, 1, 0, false), (4, 6, .5f, 1, 0, false)],
            [(4, 7, .2f, 1, 0, false), (4, 8, .7f, 1, 0, false), (4, 9, .3f, 1, 0, false), (4, 10, .8f, 1, 0, false), (4, 11, .1f, 1, 0, false), (4, 11, .9f, 1, 0, false), (4, 8, .1f, 1, 0, false)],
            [(5, 0, .42f, .6f, 1.6f, false), (6, 0, .1f, .45f, 1.4f, false), (6, 0, .9f, .45f, 1.4f, false), (7, 0, .3f, .6f, 1.6f, false), (7, 0, .8f, .6f, 1.6f, false), (11, 0, .5f, .36f, 1.25f, true), (8, 0, .4f, 0, 1.2f, false)],
            [(9, 0, .2f, 0, 1.25f, false), (9, 0, .5f, 0, 1.25f, false), (9, 0, .9f, 0, 1.25f, false), (10, 0, .31f, 0, 1.25f, false), (12, 0, .2f, 0, 1.25f, true), (12, 0, .5f, 0, 1.25f, true), (12, 0, .9f, 0, 1.25f, true)]
        };
        int only = (int)Main.ArgF("row", -1); var balls = new List<(Transform3D, Color)>(); var cards = new List<(Transform3D, Color)>(); int n = only < 0 ? rows.Length : 1;
        for (int j = 0; j < rows.Length; j++) for (int i = 0; i < 7; i++) if (only < 0 || only == j)
        {
            var o = rows[j][i]; var at = new Vector3((i - 3) * 2.6f, only < 0 ? (2 - j) * 2.6f : 0, 0); if (o.b > 0) balls.Add((new Transform3D(new Basis(Vector3.Right, 0.3f).Scaled(Vector3.One * o.b), at), new Color(o.k, o.f, o.d, 0.05f)));
            if (o.c > 0) cards.Add((new Transform3D((o.lie ? new Basis(Vector3.Right, -MathF.PI / 2 + 0.6f) : Basis.Identity).Scaled(Vector3.One * o.c), at), new Color(o.k == 4 ? 13 : o.k, 0, o.d, 0)));
        }
        void Lot(Mesh m, List<(Transform3D t, Color c)> l) { var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = m, InstanceCount = l.Count }; for (int i = 0; i < l.Count; i++) { mm.SetInstanceTransform(i, l[i].t); mm.SetInstanceCustomData(i, l[i].c); } AddChild(new MultiMeshInstance3D { Multimesh = mm }); }
        Lot(new SphereMesh { Radius = 1, Height = 2, RadialSegments = 56, Rings = 28, Material = ball }, balls); Lot(new QuadMesh { Size = new Vector2(2, 2), Material = card }, cards);
        var cam = new Camera3D { Projection = Camera3D.ProjectionType.Perspective, Fov = 12, Position = new Vector3(0, 0, (only < 0 ? 13.6f : 18.6f / GetWindow().Size.X * GetWindow().Size.Y) / 2 / MathF.Tan(Mathf.DegToRad(6))), Far = 500 }; AddChild(cam); cam.Current = true;
    }
    async void Take()
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng($"{Main.Arg("finale")}/{next}.png"); GD.Print($"PROGRAMS {FxGame.Built()}"); GD.Print($"SHOT {next} {main.World.Match.Finale?.T:F2} s"); busy = false; if (++next == moments.Length) QuitGuard.Now(GetTree());
    }
    public override void _Process(double delta)
    {
        if (main != null) { if (busy || next >= moments.Length) return; if (frames++ < 3) { main._Process(1 / 60.0); return; } if (Beforehand.Start().IsAlive) return; for (int i = 0; i < 3000 && !(main.World?.Match?.Finale is { } f && f.T >= moments[next]); i++) main._Process(1 / 30.0); main.Again(); busy = true; Take(); return; }   /* the match is led by hand: only the pictures asked for are drawn */
        if (--wait > 0) return; GetViewport().GetTexture().GetImage().SavePng(Main.Arg("shot", "user://space.png")); GD.Print("SHOT"); SetProcess(false); GetTree().Quit();
    }
}
