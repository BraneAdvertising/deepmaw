using System;
using Deepmaw.Core;
using Deepmaw.Core.Body;
using Deepmaw.Core.Combat;
using Deepmaw.Core.Modes;
using Godot;

namespace Deepmaw;

/// <summary>The kaiju lane's own scene: one monster on a floor of squares one radius wide, filmed as a strip.
/// SCENE=res://demo/kaiju.tscn bash tools/port/shot.sh strip.png --act=walk|stand|turn|stop|start|hill|down|kerbs|roar|bite|held|sweep|ray|dive|breach|swim|float|swimturn|ashore|idle|watch|stomp|finish|dash|seize|behind|blow|lock|guard|fall|getup|hit --lost=LegL,Tail,Head --r=8 --n=8 --cam=side|back|front|face --health=0.3 --victim=0.5 --who=deepmaw</summary>
public partial class KaijuDemo : Node3D
{
    sealed class Floor : IGround { public Func<float, float, float> H; public float HeightAt(float x, float z, float y) => H(x, z); }
    World w; Monster m, other; KaijuView v, v2; Brawl brawl; bool fired, led, wet; Camera3D cam; Floor g; float r, lead, dur, t; int n, taken, wait = 3; string act, side, shot; Image strip;
    public override void _Ready()
    {
        r = Main.ArgF("r", 8); act = Main.Arg("act", "walk"); side = Main.Arg("cam", "side"); n = (int)Main.ArgF("n", 8); shot = Main.Arg("shot"); lead = Main.ArgF("lead", act == "stand" ? 2 : act == "idle" ? 5.9f : 3); GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(480, 320);
        Mover.Clips = Main.Arg("clips") != "0"; Mover.FightClips = Main.Arg("fightclips") != "0"; w = new World(5); m = w.Add(new Monster(Enum.Parse<Species>(Main.Arg("who", "deepmaw"), true), 0, 0, r) { IsPlayer = true }); g = new Floor { H = act switch { "hill" => (_, z) => 4 + 0.35f * z, "down" => (_, z) => 4 - 0.35f * z, "swim" or "float" or "swimturn" or "dive" or "breach" => (_, _) => 4 - 6 * r, "ashore" => (_, z) => MathF.Max(4 - 6 * r, 4 + 0.22f * (z - 11 * r)), "kerbs" => (_, z) => 4 + 0.15f * r * (((int)MathF.Floor(z / (1.7f * r)) % 3 + 3) % 3), _ => (_, _) => 4 } };
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial { GroundBottomColor = new Color(0.3f, 0.3f, 0.28f), GroundHorizonColor = new Color(0.6f, 0.65f, 0.7f) } }, AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = 1.1f, TonemapMode = Godot.Environment.ToneMapper.Aces, SsaoEnabled = true } });
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-42, 150, 0), LightEnergy = 1.6f, ShadowEnabled = true, DirectionalShadowMaxDistance = 40 * r });
        var img = Image.CreateEmpty(128, 128, true, Image.Format.Rgb8); for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) img.SetPixel(x, y, x < 2 || y < 2 ? new Color(0.2f, 0.21f, 0.2f) : (x < 64) == (y < 64) ? new Color(0.42f, 0.44f, 0.41f) : new Color(0.5f, 0.52f, 0.48f)); img.GenerateMipmaps();
        var mat = new StandardMaterial3D { AlbedoTexture = ImageTexture.CreateFromImage(img), Roughness = 1, Uv1Triplanar = true, Uv1WorldTriplanar = true, Uv1Scale = Vector3.One / r, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic };
        wet = act is "dive" or "breach" or "swim" or "float" or "swimturn" or "ashore"; if (wet) AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = Vector2.One * 1600 * r }, Position = new Vector3(0, 4, 0), MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.1f, 0.35f, 0.42f, 0.55f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.15f } });
        float tilt = act == "ashore" ? -MathF.Atan(0.22f) : act == "hill" ? -MathF.Atan(0.35f) : act == "down" ? MathF.Atan(0.35f) : 0; if (act == "kerbs") for (int i = -12; i < 40; i++) { float h = 0.15f * r * ((i % 3 + 3) % 3); AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(30 * r, 4 * r, 1.7f * r) }, MaterialOverride = mat, Position = new Vector3(0, 4 + h - 2 * r, 1.7f * r * (i + 0.5f)) }); }
        else AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = Vector2.One * 1600 * r }, MaterialOverride = mat, Position = new Vector3(0, act == "ashore" ? 4 - 0.22f * 11 * r : wet ? 4 - 6 * r : 4, 0), Rotation = new Vector3(tilt, 0, 0) });
        brawl = new Brawl(); w.Systems.Add(brawl); brawl.Enter(m, Skill.Of(Level.Normal), false); bool two = act is "bite" or "held" or "blow" or "lock" or "seize" or "behind" or "watch" or "finish";
        if (two) { float r2 = act == "seize" ? Main.ArgF("victim", 0.55f) * r : r * Main.ArgF("victim", 1); other = w.Add(new Monster(act == "seize" ? Enum.Parse<Species>(Main.Arg("prey", "skritch"), true) : Species.Deepmaw, 0, act == "seize" ? 1.1f * r : Main.Arg("victim") != null ? 0.71f * (r + r2) : act == "watch" ? 5 * r : act == "behind" ? 1.3f * r + 1.26f * r : 1.42f * r, r2, act == "behind" ? 0.15f : MathF.PI * 0.85f)); brawl.Enter(other, Skill.Of(Level.Normal), false); AddChild(v2 = new KaijuView(other, g) { Fighter = brawl[1] }); }
        m.Powers.SetLevel(Power.Sweep, 3); m.Powers.SetLevel(Power.Ray, 3);
        brawl[0].Health = Main.ArgF("health", 1); if (Main.Arg("lost") is string gone) foreach (var p in gone.Split(',')) for (int i = 0; i < 12; i++) brawl[0].Parts.Tear(Enum.Parse<Part>(p, true), 1, true, true, 1);
        AddChild(v = new KaijuView(m, g) { Fighter = brawl[0] }); AddChild(cam = new Camera3D { Fov = 34, Near = 0.05f * r, Far = 400 * r }); dur = Main.ArgF("t", act switch { "bite" or "held" or "blow" or "behind" => 0.8f + 1.5f * Tuning.Big(r) * 2, "sweep" => 0.62f * MathF.Pow(MathF.Max(1, r) / 4, 0.42f) * 2.6f, "eat" or "eatwalk" => Main.ArgF("t", 1.7f) / (0.45f + 0.55f * MathF.Sqrt(1.4f / Math.Clamp(r, 1.4f, 30))), "ray" => 2, "fall" => 1.6f, "getup" => 2.4f, "roar" => 2.6f, "hit" => 1.2f, "seize" => 1.25f, "finish" => 3.4f, "idle" => 5.5f / (0.45f + 0.55f * MathF.Sqrt(1.4f / MathF.Max(1.4f, r))), "watch" => 4, "stomp" => 2.2f, "leap" => 2.9f * Rise / Growth.Gravity(r), "dash" => 1.2f, "dive" => 5 * MathF.Sqrt(MathF.Max(1, r) / 8), "breach" => 4.2f * MathF.Sqrt(MathF.Max(1, r) / 8), "swim" => 2.4f * MathF.Sqrt(MathF.Max(1, r) / 8) + 0.4f, "ashore" => 13f * r / m.Speed, _ => act is "walk" or "run" or "hill" or "down" or "kerbs" ? 1.05f * m.StrideLength / m.Speed * 1.05f : 2.4f }); GD.Print($"READY {act} R {r} card {RenderingServer.GetVideoAdapterName()}");
    }
    StandardMaterial3D black; float now = 9e9f, fall;
    /// <summary>The rules of Monster.Dive with the water of this scene, which is not where the island has it.</summary>
    float Deep(Monster q, float top)
    {
        const float dt = World.Dt; float leap = MathF.Sqrt(2 * Growth.Gravity(r) * (0.9f * r + 0.5f * Growth.Small(r))), y = now, pace = Growth.Speed(r); if (up) { fall -= Growth.Gravity(r) * dt; y += fall * dt; if (y <= top) { up = false; fall *= 0.3f; } }
        else { fall = Num.Damp(fall, q.In.Down ? -0.5f * pace : q.In.Jump ? 0.85f * leap : 0.4f * pace, (q.In.Jump ? 1.6f : 2.4f) / (1 + 0.02f * r), dt); y = MathF.Max(4 - 6 * r, y + fall * dt); if (y >= top && fall > 0) { if (q.In.Jump && fall > 0.4f * leap) { up = true; fall = MathF.Max(1.6f * fall, 1.18f * leap); } else { y = top; fall = 0; } } }
        q.Vy = fall; q.Air = up; q.Sunk = up ? 0 : MathF.Max(0, top - y); return y;
    }
    bool up; float high; float Rise => MathF.Sqrt(2 * Growth.Gravity(r) * (0.9f * r + 0.5f * Growth.Small(r)));   // a leap: as fast as the rules throw it up (Monster.Leap)
    void Go()
    {
        bool on = t >= 0; m.In.MoveX = 0; m.In.Run = act == "run"; if (v.Mover != null) v.Mover.Small = (int)Main.ArgF("small", -1); if (act == "idle" && v.Mover != null) v.Mover.Habit = (int)Main.ArgF("habit", -1); m.In.MoveZ = act switch { "walk" or "run" or "eatwalk" or "hill" or "down" or "kerbs" or "swim" or "ashore" or "dive" or "breach" or "dash" => 1, "swimturn" => on ? 0 : 1, "stop" => on ? 0 : 1, "start" => on ? 1 : 0, _ => 0 }; if (act is "turn" or "swimturn" && on) m.In.MoveX = 1;
        var f = brawl[0]; m.In.Bite = m.In.Sweep = m.In.Breath = false; if (act is "ray") { m.In.Breath = on; m.In.AimYaw = 0.6f * MathF.Sin(1.6f * MathF.Max(0, t)); m.In.AimPitch = 0.35f * MathF.Sin(2.3f * MathF.Max(0, t)); }
        if (act is "getup" && !fired) { fired = true; f.Down = lead + Main.ArgF("down", 0.9f); } 
        if (act == "grow" && t > 0.4f && m.Form < 3) { m.Form++; act = "grown"; }   /* the next grown form takes over */
        if (on && !fired && act is "eat" or "eatwalk") Meal();
        if (on && !fired) { fired = true; if (v.Mover != null) v.Mover.Strokes = (int)Main.ArgF("strokes", v.Mover.Strokes); if (act is "bite" or "blow" or "behind" or "finish") m.In.Bite = true; if (act == "stomp") { m.Powers.SetLevel(Power.Stomp, 3); m.In.Stomp = true; } if (act == "seize") brawl.Seize(m.Id, other.Id); if (act == "lock") { var o = brawl[1]; f.Lock = o.M.Id; o.Lock = m.Id; f.LockT = o.LockT = 0; f.LockEnd = o.LockEnd = 1.7f; } if (act == "held") other.In.Bite = true; if (act == "sweep") m.In.Sweep = true; if (act == "dash") { m.Powers.SetLevel(Power.Dash, 3); m.In.Dash = true; } if (act == "roar") v.Mover.Roar(1.7f); if (act == "fall") { m.KnockZ = Main.ArgF("knock", 0) * r; m.KnockX = Main.ArgF("knockx", 0) * r; f.FallTime = f.Fall = Tuning.FallTime(m.Species, r); f.Down = 5; } if (act == "hit") { f.Hurts++; f.HurtForce = 0.6f; f.HurtPart = Part.Trunk; f.HurtAt = w.Time; m.KnockX = 3 * r; m.KnockZ = -3 * r; } }
        if (act == "watch" && other != null) { float q = 1.5f + 1.1f * MathF.Sin(1.4f * t); other.X = other.PrevX = 5 * r * MathF.Cos(q); other.Z = other.PrevZ = 5 * r * MathF.Sin(q); } if (act == "finish" && other != null) brawl[1].Down = 3;
        w.Step(); if (act == "guard") f.Braced = on; if (act == "warn") f.Coming = (Core.Combat.Coming)(int)Main.ArgF("coming", 0); if (act == "warn") f.Warns = on ? Num.Clamp01(t / 1.3f) % 1 : 0; if (act == "blow" && f.Attack == Core.Combat.Attack.Chomp) f.Attack = Core.Combat.Attack.Blow; w.Events.Clear(); foreach (var q in w.Monsters) { if (act == "stomp" && q == m) continue; if (act == "seize" && q == other && brawl[1].Holder >= 0) { q.PrevY = q.Y; continue; } q.Y = q.PrevY = g.H(q.X, q.Z); q.Air = false; q.Depth = wet ? MathF.Max(0, 4 - q.Y) : 0; if (act == "leap" && on) { if (high == 0 && fall == 0) fall = Rise; if (high >= 0) { high += fall * World.Dt; fall -= Growth.Gravity(r) * World.Dt; if (high < 0) fall = 0; else { q.Y = q.PrevY = q.Y + high; q.Air = true; q.Vy = fall; } } } if (act is "dive" or "breach") { float top = 4 - 1.25f * r; if (now >= 9e8f) now = top; q.In.Down = act == "dive" ? t >= 0 && t < dur * 0.55f : t < 0 && t > -2.4f; q.In.Jump = act == "breach" && t >= 0; now = Deep(q, top); q.Y = q.PrevY = now; } else if (wet) q.Y = q.PrevY = MathF.Max(q.Y, 4 - 1.25f * r); } if (other != null) { other.In.Bite = false; } v2?.Draw(1, World.Dt); v.Draw(1, World.Dt); t += World.Dt;
    }
    public override void _Process(double delta)
    {
        if (Main.Arg("outline") != null) foreach (var q in FindChildren("*", "GeometryInstance3D", true, false)) { bool mine = v.IsAncestorOf(q); ((GeometryInstance3D)q).Visible = mine; ((GeometryInstance3D)q).MaterialOverride = black ??= new StandardMaterial3D { AlbedoColor = Colors.Black, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled }; } /* as a dark outline */
        if (wait-- > 0) { if (wait == 1 && !led) { led = true; t = -lead; while (t < -1e-4f) Go(); } if (wait < 2) Aim(); return; }
        if (strip == null) { strip = Image.CreateEmpty(480 * n, 320, false, Image.Format.Rgb8); }
        var pic = GetViewport().GetTexture().GetImage(); pic.Convert(Image.Format.Rgb8); strip.BlitRect(pic, new Rect2I(0, 0, 480, 320), new Vector2I(480 * taken++, 0));
        if (taken >= n) { strip.SavePng(shot ?? "user://strip.png"); GD.Print($"SHOT {shot}, draw calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}"); QuitGuard.Now(GetTree()); SetProcess(false); return; }
        float next = taken * dur / n; while (t < next) Go(); Aim(); wait = 2;
    }
    /// <summary>A person (or, from 1 m on, a box as large as a car) stands before it and is eaten.</summary>
    void Meal()
    {
        if (fired) return; float size = r * Main.ArgF("victim", 0.22f), s = MathF.Sin(m.Yaw), c = MathF.Cos(m.Yaw), side = 0.2f * r, x = m.X + s * 0.5f * r + c * side, z = m.Z + c * 0.5f * r - s * side; m.Ate = new Monster.Meal { X = x, Y = g.H(x, z), Z = z, Size = size }; m.Meals++;
        var red = new StandardMaterial3D { AlbedoColor = new Color(0.85f, 0.25f, 0.1f) }; AddChild(prey = new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.3f * size, Height = 1.6f * size }, MaterialOverride = red }); prey.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.5f, 0.2f, 0.2f) * size }, Position = new Vector3(0, 0.35f * size, 0), MaterialOverride = red });
    }
    MeshInstance3D prey;
    void Carry() { if (prey == null || v.Mover == null) return; prey.Visible = v.Mover.Morsels > 0; if (!prey.Visible) return; ref readonly var e = ref v.Mover.Prey(0); prey.Transform = new Transform3D(new Basis(new Quaternion(e.Turn.X, e.Turn.Y, e.Turn.Z, e.Turn.W)).Scaled(Vector3.One * MathF.Max(0.02f, MathF.Pow(e.Left, 0.6f)) * MathF.Min(1, 0.8f / e.Share)), new Vector3(e.At.X, e.At.Y, e.At.Z)); }
    void Aim()
    {
        Carry();
        float push = other != null ? 0.75f * r : 0; float a = side switch { "back" => 2.6f, "front" => 0.5f, _ => MathF.PI / 2 }, d = 7.2f * r; var at = new Vector3(m.X, wet ? 3.4f + 0.6f * (r > 0 ? 1 : 0) - 0.5f * r : g.H(m.X, m.Z), m.Z - 0.9f * r + push); if (other != null) d *= 1.35f; cam.Position = at + new Vector3(MathF.Sin(a) * d, 1.5f * r, MathF.Cos(a) * d); if (act is "dive" or "breach") { float low = 0.5f * (m.Y - 4 + 1.25f * r); cam.Position += Vector3.Up * low + new Vector3(4 * r, 0, 0); at += Vector3.Up * low; } cam.LookAt(at + Vector3.Up * 0.95f * r); if (side is "hand" or "shoulder" && v.Mover is { } hm) { var l = hm.Rig.Limbs[2]; var q = hm.ToWorld(hm.Pose.P[side == "hand" ? l.End : l.Upper]); float k = side == "hand" ? 1 : 1.25f; var h = new Vector3(q.X, q.Y - (side == "hand" ? 0.15f * r : 0), q.Z); cam.Position = h + new Vector3(1.5f * r, 0.45f * r, 1.7f * r) * k; cam.LookAt(h); } if (side == "face" && v.Mover != null) { var q = v.Mover.MouthAt; var h = new Vector3(q.X, q.Y + 0.15f * r, q.Z); cam.Position = h + new Vector3(2.0f * r, 0.35f * r, 2.2f * r); cam.LookAt(h - new Vector3(0, 0, 0.3f * r)); }
    }
}
