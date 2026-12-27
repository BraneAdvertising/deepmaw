using System; using System.Collections.Generic; using Deepmaw.Core; using Godot;
namespace Deepmaw;

/// <summary>Every kind of body in space on one board, with the shaders of SkiesView and FinaleView: xvfb-run -a $GODOT --path godot res://demo/space.tscn -- --shot=file.png [--size=1600x1200] [--time=12] [--row=2 (this row alone)]
/// The end of the way, in the game: --finale=folder [--space-only] [--times=2,4,6] [--calm] [--r=6e8] writes numbered frames.</summary>
public partial class SpaceDemo : Node3D
{
    int wait = 12; bool busy; int next; float[] moments; Core.Modes.Match match; Action advance;
    public override async void _Ready()
    {
        if (Main.Arg("finale") != null)
        {
            busy = true;
            moments = Array.ConvertAll(Main.Arg("times", "2,4.5,6.6,7.8,9,11,14,18,21").Split(','),
                s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture));
            if (Main.Arg("calm") != null) Ui.UiSettings.Flashing = false;
            var rules = Core.Modes.Setup.Free(7, 2);
            rules.StartR = Main.ArgF("r", 6e8f);
            if (Enum.TryParse<Species>(Main.Arg("who"), true, out var species)) rules.Hero = species;
            SkiesView sky = null;
            Main main = null;
            var saved = Main.Force;
            Main.Force = new() { ["shot"] = "none", ["after"] = "0" };
            try
            {
                if (Main.Arg("space-only") != null) sky = SpaceOnly(rules);
                else
                {
                    main = new Main { Setup = new MatchSetup { Seed = 7, Hour = 15, StartR = rules.StartR, Rules = rules } };
                    AddChild(main);
                    main.ByHand();
                    main.SetProcess(false);
                    foreach (var child in main.GetChildren()) if (child is CanvasLayer layer) layer.Visible = false;
                    sky = main.Isles.Skies;
                    match = main.World.Match;
                    main.Drive = () => main.Player.In = default;
                    advance = () => main._Process(World.Dt);
                }
            }
            finally { Main.Force = saved; }
            if (main != null)
            {
                while (main.Loading) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                // A giant can trigger the finale on the first step. Do not skip its opening.
                for (int i = 0; match.Finale == null && i < Math.Round(1.5 / World.Dt); i++)
                {
                    advance();
                    if (i % 10 == 0) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                }
                if (match.Finale == null) match.TellFinale(match.Hero, 0);
            }
            // Submit all the effects with the space lighting before taking the first picture.
            sky.Warming = true;
            sky.Follow(match.Hero.R, 0);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            await Look.Built(this);
            await Look.Settled(this);
            sky.Warming = false;
            busy = false;
            return;
        }
        if (Main.Arg("size", "1600x1200").Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); }
        var to = Lighting();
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
    Vector3 Lighting()
    {
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.002f, 0.003f, 0.006f), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.3f, 0.4f, 0.6f), AmbientLightEnergy = 0.12f, TonemapMode = Godot.Environment.ToneMapper.Agx, GlowEnabled = true } });
        var to = new Vector3(0.75f, 0.35f, 0.55f).Normalized(); var sun = new DirectionalLight3D { LightEnergy = 2.4f }; AddChild(sun); sun.LookAtFromPosition(to, Vector3.Zero); RenderingServer.GlobalShaderParameterSet("look_sky", new Vector4(0.1f, 0.1f, 0.1f, Main.ArgF("time", 12)));
        return to;
    }

    // Same world, camera, body and effects, without importing the city into the scene.
    SkiesView SpaceOnly(Core.Modes.Setup rules)
    {
        Lighting();
        Quality.WantAir = false; // The full scene turns off atmospheric fog above Earth.
        AddChild(new Quality());
        var w = new World(rules.Seed);
        w.Isles = new Isles(w, true);
        rules.Army = rules.Hunters = false;
        match = w.Match = new Core.Modes.Match(w, rules, new Core.Combat.Brawl());
        var who = match.Hero;
        w.Isles.Skies.Step(w);
        match.TellFinale(who, 0);
        var camera = new ChaseCamera(who) { Ground = w.Island, Scene = w, Current = true };
        var body = new KaijuView(who, w);
        var sky = new SkiesView(w);
        AddChild(camera);
        AddChild(body);
        AddChild(sky);
        camera.Follow(1, World.Dt);
        body.Draw(1, World.Dt);
        advance = () =>
        {
            w.Step();
            sky.Apply(w.Events);
            w.Events.Clear();
            RenderingServer.GlobalShaderParameterSet("look_sky", new Vector4(0.1f, 0.1f, 0.1f, w.Time));
            sky.Follow(who.R, World.Dt);
            sky.End.Follow(match.Finale, camera);
            camera.Follow(1, World.Dt);
            body.Visible = sky.End.Body;
            if (body.Visible) body.Draw(1, World.Dt);
        };
        return sky;
    }

    async void TakeFinale()
    {
        busy = true;
        // The first camera view can submit additional scenery that the material warmup did not draw.
        if (next == 0) await Look.Settled(this);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using var image = GetViewport().GetTexture().GetImage();
        var result = image.SavePng($"{Main.Arg("finale")}/{next}.png");
        if (result != Error.Ok) { GD.PushError($"Finale frame {next} failed with {result}"); QuitGuard.Now(GetTree(), 1); return; }
        GD.Print($"SHOT {next} at {match.Finale.T:F3} s, programs {Look.Compiled()}, ending {match.Ending}");
        if (++next == moments.Length) QuitGuard.Now(GetTree());
        else busy = false;
    }
    public override void _Process(double delta)
    {
        if (advance != null)
        {
            if (busy) return;
            // Run fixed simulation steps, so a slow draw never skips the collapse or duplicates a frame.
            float target = moments[next] >= Finale.Over ? Finale.Over : moments[next] - 0.001f;
            // Keep the live clock's five-step limit while the first camera view comes into focus.
            int steps = next == 0 ? 5 : 60;
            for (int i = 0; i < steps && match.Finale.T < target; i++)
                advance();
            if (match.Finale is { } f && f.T >= target) TakeFinale();
            else if (match.Ending != Core.Modes.Ending.None) QuitGuard.Now(GetTree(), 1);
            return;
        }
        if (--wait > 0) return; GetViewport().GetTexture().GetImage().SavePng(Main.Arg("shot", "user://space.png")); GD.Print("SHOT"); SetProcess(false); GetTree().Quit();
    }
}
