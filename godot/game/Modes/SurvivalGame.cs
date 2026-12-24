using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Godot;

namespace Deepmaw;

/// <summary>
/// SURVIVAL on the screen: runs core/Modes/Survival.cs, draws it, and turns the player's input into the person's wishes. Main.cs is for matches in which the player is a monster; this node stands in its place.
/// The town, its people and its traffic are the real ones (core/World/Populate.cs). STAND-INS until the lanes hand over their own: the person, the parked cars, the lids and the helicopter.
/// For pictures: --mode=survival --shot=file.png --after=60 [--skill=0.6] [--hud]
/// </summary>
public partial class SurvivalGame : Node3D
{
    public MatchSetup Setup; public World World { get; private set; } public Survival Game { get; private set; } public Camera3D Eye { get; private set; } public Controls Controls { get; private set; } public float Yaw => aim.Yaw;
    /// <summary>Metres on foot, for the end screen.</summary>
    public float Walked => Me.Moved;
    /// <summary>Online (game/Net/OnlineGame.cs): world and rules are given and moved by the match, this node only draws and reads the keys. Mine: place of the own person in Game.People. Between: how far the picture is between two steps.</summary>
    public World Of; public Survival Linked; public Func<int> Mine; public Func<float> Between;
    public Person Me { get { int i = Mine?.Invoke() ?? 0; return i >= 0 && i < Game.People.Count ? Game.People[i] : Game.Person; } }
    /// <summary>Whom the camera follows: oneself, or, once one is out or away, a friend who is still down there.</summary>
    public Person Seen { get { var me = Me; if (me.Here) return me; foreach (var q in Game.People) if (q.Here) return q; return me; } }
    /// <summary>One on the screen.</summary>
    sealed class Figure { public Node3D Body; public readonly Node3D[] Limbs = new Node3D[4]; public Label3D Name; public float Px, Py, Pz, Phase, Was; }
    readonly List<Figure> figures = new();
    readonly Clock clock = new(); readonly List<(Monster m, KaijuView v)> views = new(); Town town; ChaseCamera aim; Stage stage; SeaView sea; UnderWater under; Node3D heli, rotor; MeshInstance3D flare; OmniLight3D lamp, flash; Runner runner; Sounds.SoundView sound; float stepAt; int rang; string shot; float shotAfter;
    float over, flareLeft, alarmLeft, arm = 4.4f;

    static StandardMaterial3D Paint(string c, float rough = 0.8f, float glow = 0) => new() { AlbedoColor = new Color(c), Roughness = rough, EmissionEnabled = glow > 0, Emission = new Color(c), EmissionEnergyMultiplier = glow };
    static MeshInstance3D Part(Node3D to, Mesh m, Material mat, Vector3 at) { var p = new MeshInstance3D { Mesh = m, MaterialOverride = mat, Position = at }; to.AddChild(p); return p; }

    public override void _Ready()
    {
        shot = Main.Arg("shot"); shotAfter = Main.ArgF("after", 2); if (Main.Arg("size") is string s && s.Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); }
        if (Linked != null) { World = Of; Game = Linked; town = World.Town; shot = null; } else { World = new World(Setup); Populate.Town(World); town = World.Town; Game = new Survival(World, Setup.Rules, town); Game.Settle(town, Setup.Seed); } var p = Game.Person; if (Linked == null && (shot != null || Main.Arg("bot") != null)) runner = new Runner(Game, Main.ArgF("skill", 0.6f), Setup.Seed);
        AddChild(stage = new Stage(World, World.Setup.Hour)); AddChild(new Quality()); AddChild(sea = new SeaView(World.Island, World.Sea)); stage.Splash.Sea = sea; AddChild(under = new UnderWater()); Things(); Helicopter();
        foreach (var h in Game.Hunters) { var v = new KaijuView(h.M, World); AddChild(v); Look.Edge(v); CoreView.Dress(v, h.M.Species); views.Add((h.M, v)); }
        aim = new ChaseCamera(Game.Hunters[0].M) { Yaw = MathF.Atan2(-p.X, -p.Z), Pitch = 0.12f, Near = 0.05f, Far = 6000 }; Eye = aim; AddChild(aim); aim.MakeCurrent(); AddChild(Controls = new Controls(aim)); Keep(); if (shot == null) { AddChild(sound = new Sounds.SoundView(World, null) { Arm = 6, ListenerR = 0.35f, Sky = stage.Look }); sound.Around.Survival = true; }
    }
    void Many(Mesh mesh, Material mat, List<Transform3D> at, Func<int, Color> tint) { if (at.Count == 0) return; var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, InstanceCount = at.Count }; for (int i = 0; i < at.Count; i++) { mm.SetInstanceTransform(i, at[i]); mm.SetInstanceColor(i, tint(i)); } AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = mat }); }
    void Things()
    {
        List<Transform3D> cars = new(), tops = new(), lids = new(); var red = new List<bool>(); foreach (var s in Game.Spots) { var at = new Vector3(s.X, World.Island.HeightAt(s.X, s.Z), s.Z); if (s.Kind == SpotKind.Lid) { lids.Add(new Transform3D(Basis.Identity, at + Vector3.Up * 0.05f)); continue; } cars.Add(new Transform3D(Basis.Identity, at + Vector3.Up * 0.62f)); tops.Add(new Transform3D(Basis.Identity, at + Vector3.Up * 1.2f)); red.Add(s.Kind == SpotKind.RescueCar); }
        var paint = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 0.35f, Metallic = 0.3f }; Color Of(int i) => red[i] ? new Color(0.8f, 0.05f, 0.04f) : Color.FromHsv((i * 0.61f) % 1, 0.35f, 0.5f); Many(new BoxMesh { Size = new Vector3(4.3f, 0.75f, 1.8f) }, paint, cars, Of); Many(new BoxMesh { Size = new Vector3(2.2f, 0.6f, 1.55f) }, paint, tops, i => red[i] ? Colors.White : new Color(0.1f, 0.13f, 0.16f));
        Many(new CylinderMesh { TopRadius = 0.55f, BottomRadius = 0.6f, Height = 0.12f, RadialSegments = 20 }, new StandardMaterial3D { VertexColorUseAsAlbedo = true, Metallic = 0.6f, Roughness = 0.5f }, lids, _ => new Color(0.75f, 0.52f, 0.12f));
        AddChild(flash = new OmniLight3D { LightColor = new Color(1, 0.55f, 0.1f), OmniRange = 22, LightEnergy = 0 }); AddChild(lamp = new OmniLight3D { LightColor = new Color(1, 0.25f, 0.12f), OmniRange = 38, LightEnergy = 0 }); flare = Part(this, new SphereMesh { Radius = 0.22f, Height = 0.44f }, Paint("ff5030", 1, 8), new Vector3(0, -400, 0));
    }
    static readonly string[] Shirts = { "d9822b", "3f9fd0", "6fae4a", "b05ac0" };
    Figure Somebody(int no)
    {
        var g = new Figure(); var body = g.Body = new Node3D(); AddChild(body); var limbs = g.Limbs; var cloth = Paint(Shirts[no & 3]); var jeans = Paint("2b3a55"); var skin = Paint("c98f6b"); Part(body, new CapsuleMesh { Radius = 0.2f, Height = 0.72f }, cloth, new Vector3(0, 1.15f, 0)); Part(body, new SphereMesh { Radius = 0.13f, Height = 0.28f }, skin, new Vector3(0, 1.62f, 0)); Part(body, new SphereMesh { Radius = 0.145f, Height = 0.26f }, Paint("3a2618"), new Vector3(0, 1.66f, -0.03f)); Part(body, new BoxMesh { Size = new Vector3(0.3f, 0.4f, 0.16f) }, Paint("24303a"), new Vector3(0, 1.2f, -0.23f));
        for (int i = 0; i < 4; i++) { bool leg = i < 2; float side = i % 2 == 0 ? -1 : 1; body.AddChild(limbs[i] = new Node3D { Position = leg ? new Vector3(0.1f * side, 0.88f, 0) : new Vector3(0.26f * side, 1.4f, 0) }); Part(limbs[i], new CapsuleMesh { Radius = leg ? 0.085f : 0.06f, Height = leg ? 0.9f : 0.62f }, leg ? jeans : cloth, new Vector3(0, leg ? -0.43f : -0.28f, 0)); if (leg) Part(limbs[i], new BoxMesh { Size = new Vector3(0.11f, 0.08f, 0.26f) }, Paint("e8e4da"), new Vector3(0, -0.84f, 0.05f)); }
        if (Linked != null) { AddChild(g.Name = new Label3D { Text = $"Player {no + 1}", Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FixedSize = true, PixelSize = 0.0011f, FontSize = 40, OutlineSize = 12, NoDepthTest = true, Visible = false }); } return g;
    }
    void Helicopter()
    {
        AddChild(heli = new Node3D { Position = new Vector3(0, -400, 0) }); var red = Paint("c8261c", 0.4f); Part(heli, new CapsuleMesh { Radius = 1.25f, Height = 5 }, red, new Vector3(0, 1.7f, 0)).RotationDegrees = new Vector3(90, 0, 0); Part(heli, new BoxMesh { Size = new Vector3(0.4f, 0.5f, 5) }, red, new Vector3(0, 2.1f, -4.4f)); Part(heli, new BoxMesh { Size = new Vector3(0.15f, 1.6f, 0.9f) }, Paint("f2efe6"), new Vector3(0, 2.8f, -6.6f)); Part(heli, new SphereMesh { Radius = 1.15f, Height = 2 }, Paint("10202a", 0.15f), new Vector3(0, 1.85f, 1.6f));
        foreach (float x in new[] { -1.1f, 1.1f }) Part(heli, new BoxMesh { Size = new Vector3(0.12f, 0.12f, 4) }, Paint("20242a"), new Vector3(x, 0.1f, 0)); heli.AddChild(rotor = new Node3D { Position = new Vector3(0, 3.2f, 0) }); foreach (float a in new[] { 0f, 90f }) Part(rotor, new BoxMesh { Size = new Vector3(11, 0.05f, 0.3f) }, Paint("20242a"), Vector3.Zero).RotationDegrees = new Vector3(0, a, 0);
        Part(heli, new CylinderMesh { TopRadius = 0.5f, BottomRadius = 1.4f, Height = 60, RadialSegments = 16, CapTop = false, CapBottom = false }, new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(0.6f, 1, 0.7f, 0.16f), CullMode = BaseMaterial3D.CullModeEnum.Disabled }, new Vector3(0, 33, 0)).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }

    /// <summary>Before a step: where everybody was.</summary>
    public void Keep() { while (figures.Count < Game.People.Count) figures.Add(Somebody(figures.Count)); for (int i = 0; i < Game.People.Count; i++) { var p = Game.People[i]; var f = figures[i]; f.Px = p.X; f.Py = p.Y; f.Pz = p.Z; } }
    void Step() { var p = Game.Person; if (p.Under > 0) p.WantUse = p.WantFlare = p.WantDive = false; Keep(); runner?.Step(World.Dt); World.Step(); }
    static float Dist(float ax, float az, float bx, float bz) => MathF.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

    public override void _Process(double delta)
    {
        float dt = (float)delta; var p = Me; var c = Controls.Read(); flareLeft = Survival.FlareTime - (Game.Elapsed - Game.FlareAt); alarmLeft = Survival.AlarmTime - (Game.Elapsed - Game.AlarmAt); if (flareLeft > 0) flare.Position = lamp.Position = new Vector3(Game.FlareX, World.Island.HeightAt(Game.FlareX, Game.FlareZ) + 0.5f, Game.FlareZ); if (alarmLeft > 0) flash.Position = new Vector3(Game.AlarmX, World.Island.HeightAt(Game.AlarmX, Game.AlarmZ) + 1.8f, Game.AlarmZ);
        if (Linked != null) { bool still = Between == null; if (still) Keep(); stage.Apply(World.Events); Hear(); World.Events.Clear(); Show(Between?.Invoke() ?? 1, dt); return; }
        if (runner == null) { p.MoveX = c.MoveX; p.MoveZ = c.MoveZ; p.WantSprint = c.Run; p.WantCrouch = Ui.UiSettings.Held("dive"); p.WantDive |= Hit("jump") || Hit("bite"); p.WantUse |= Hit("sweep"); p.WantFlare |= Hit("atomic"); p.FlareYaw = aim.Yaw; }
        if (shot != null) while (World.Time < shotAfter - 0.2f && Game.Ending == Ending.None) { Step(); stage.Apply(World.Events); World.Events.Clear(); }
        int n = shot != null ? clock.Advance(1 / 15.0) : clock.Advance(delta); for (int i = 0; i < n; i++) Step(); stage.Apply(World.Events); Hear(); World.Events.Clear(); Show(clock.Blend, dt); if (shot != null && (World.Time >= shotAfter || Game.Ending != Ending.None)) { shot = null; TakeShot(); }
    }
    void Show(float blend, float dt)
    {
        var p = Seen;
        foreach (var (m, v) in views) { v.Visible = m.Alive; if (m.Alive) v.Draw(blend, dt); }
        if (runner != null && Game.Hunters.Count > 0) { Hunterward(); }
        Draw(blend, dt); sea.Body(Game.Hunters[0].M, World.Monsters, dt); sea.Follow(Eye.GlobalPosition, World.Time); { var e = Eye.GlobalPosition; under.Light(stage.Look.SunDir, stage.Look.Day); under.Follow(e, World.Sea.Height(e.X, e.Z, World.Time), World.Island.HeightAt(e.X, e.Z), World.Sea.Gale); } stage.Draw(blend, aim, Game.Hunters[0].M, dt, new Vector4(p.X, p.Y + 1, p.Z, 0.6f));
    }
    /// <summary>What the person hears besides the monsters: own steps, the flare, a car that rings, the helicopter; and how near the hunters are.</summary>
    void Hear()
    {
        if (sound == null) return; sound.Apply(World.Events); var p = Seen; var at = new Vector3(p.X, p.Y, p.Z); float danger = 0; bool boss = false;
        foreach (var h in Game.Hunters) { if (!h.M.Alive) continue; float d = Dist(h.M.X, h.M.Z, p.X, p.Z), k = h.State is Hunt.Chase ? 1 : h.State is Hunt.Search or Hunt.Stare ? 0.7f : 0.35f; danger = MathF.Max(danger, k * (1 - Num.Smooth(20, 160, d))); boss |= h.State == Hunt.Chase && d < 70; }
        sound.Around.Danger = danger; sound.Around.Boss = boss; if (p.Moved - stepAt > (p.Speed > 5 ? 1.5f : 0.85f)) { stepAt = p.Moved; if (p.Under <= 0 && !p.Aboard) sound.PersonStep(at, p.Speed > 5, p.Crouch > 0.5f); }
        if (flareLeft > 0) sound.Hiss(flare.Position); if (Game.Alarms > rang) { rang = Game.Alarms; sound.CarAlarm(flash.Position); } if (Game.Rescue >= 0) sound.Helicopter(0, heli.Position + Vector3.Up * 2);
    }
    /// <summary>Online: the keys as the net carries them. The host counts a press once, however long the key is down.</summary>
    public Command Wish() { var c = Controls.Read(); return new Command { MoveX = c.MoveX, MoveZ = c.MoveZ, Run = c.Run, Down = Ui.UiSettings.Held("dive"), Jump = Ui.UiSettings.Held("jump"), Bite = Ui.UiSettings.Held("bite"), Sweep = Ui.UiSettings.Held("sweep"), Atomic = Ui.UiSettings.Held("atomic"), AimYaw = aim.Yaw }; }
    static bool Hit(string a) => InputMap.HasAction(a) && Input.IsActionJustPressed(a);
    /// <summary>The test player looks at the nearest monster, so that a picture shows it.</summary>
    void Hunterward() { var p = Game.Person; Monster b = null; float bd = 1e9f; foreach (var h in Game.Hunters) { float d = Dist(h.M.X, h.M.Z, p.X, p.Z); if (d < bd) { bd = d; b = h.M; } } aim.Yaw = MathF.Atan2(b.X - p.X, b.Z - p.Z); }
    void Draw(float blend, float dt)
    {
        if (figures.Count < Game.People.Count) Keep(); var p = Seen; Vector3 at = default; float low = 0.42f * p.Crouch;
        for (int k = 0; k < figures.Count && k < Game.People.Count; k++)
        {
            var q = Game.People[k]; var f = figures[k]; if (Dist(f.Px, f.Pz, q.X, q.Z) > 3) { f.Px = q.X; f.Py = q.Y; f.Pz = q.Z; } /* through a manhole: no gliding */ var here = new Vector3(Num.Lerp(f.Px, q.X, blend), Num.Lerp(f.Py, q.Y, blend), Num.Lerp(f.Pz, q.Z, blend)); if (q == p) at = here; f.Body.Visible = q.Here && q.Under <= 0; float bent = 0.42f * q.Crouch; f.Body.Position = here - Vector3.Up * bent * 0.55f + Vector3.Up * (q.Down ? 0.22f : 0); bool dive = q.DiveLeft > 0; f.Body.Rotation = new Vector3(q.Down ? 1.5f : dive ? 1.15f : 0.35f * q.Crouch + 0.02f * q.Speed, q.Yaw, 0);
            f.Phase += (q.Moved - f.Was) * 2.2f; f.Was = q.Moved; float sw = MathF.Min(1, q.Speed / 5) * 0.95f; for (int i = 0; i < 4; i++) f.Limbs[i].Rotation = new Vector3(MathF.Sin(f.Phase + (i is 0 or 3 ? 0 : MathF.PI)) * sw - (i < 2 ? 0.7f * q.Crouch : 0.3f * q.Crouch), 0, 0);
            if (f.Name != null) { f.Name.Visible = q.Here && q != p; f.Name.Position = here + Vector3.Up * 2.3f; f.Name.Text = q.Down ? q.Help > 0 ? $"Player {k + 1}  {q.Help * 100:0} %" : $"Player {k + 1}  down, {MathF.Ceiling(q.Bleed):0} s" : $"Player {k + 1}"; f.Name.Modulate = q.Down ? new Color(1, 0.4f, 0.3f) : Colors.White; }
        }
        if (p.Down) low = 1.1f;
        /* the camera over the right shoulder; it comes nearer when a wall is behind it */
        float cp = MathF.Cos(aim.Pitch), sp = MathF.Sin(aim.Pitch), sn = MathF.Sin(aim.Yaw), cs = MathF.Cos(aim.Yaw); var look = at + Vector3.Up * (1.75f - low); var back = new Vector3(-sn * cp, sp, -cs * cp); var side = new Vector3(-cs, 0, sn) * 0.5f; float free = 0.6f; while (free < 4.4f && !Shut(look + (side + back * free))) free += 0.2f; free -= 0.2f; arm = free < arm ? free : Num.Damp(arm, free, 4, dt);
        var eye = look + side * MathF.Min(1, arm / 2) + back * arm; { float up = Roofs(look, eye); over = up > over ? Num.Damp(over, up, 12, dt) : Num.Damp(over, up, 3, dt); eye.Y += over; } eye.Y = MathF.Max(eye.Y, World.Island.HeightAt(eye.X, eye.Z) + 0.25f); Eye.Position = eye; Eye.LookAt(eye - back * 10 - Vector3.Up * over * 1.6f);
        flare.Visible = flareLeft > 0; lamp.LightEnergy = flareLeft > 0 ? 5 + (Ui.UiSettings.Flashing ? MathF.Sin(World.Time * 31) : 0) : 0; flash.LightEnergy = alarmLeft > 0 && (!Ui.UiSettings.Flashing || World.Time % 0.7f < 0.35f) ? Ui.UiSettings.Flashing ? 6 : 3 : 0;
        if (Game.Rescue >= 0) { float up = MathF.Max(0, Game.Rescue - (Survival.RescueTime - 14)) / 14; heli.Position = new Vector3(Game.LandX, World.Island.HeightAt(Game.LandX, Game.LandZ) + 70 * up * up, Game.LandZ); rotor.RotateY(dt * 22); }
    }
    /// <summary>How much higher the eye has to be to look over the cars between it and the person: they would fill the lower half of the picture.</summary>
    float Roofs(Vector3 from, Vector3 to)
    {
        float up = 0; void Car(float x, float z, float y, float yaw, float half, float wide, float tall)
        {
            if (MathF.Abs(x - to.X) > 12 || MathF.Abs(z - to.Z) > 12) return; float s = MathF.Sin(yaw), c = MathF.Cos(yaw);
            for (int i = 3; i <= 10; i++) { float t = i / 9f; var q = from.Lerp(to, t); float dx = q.X - x, dz = q.Z - z; if (MathF.Abs(dx * s + dz * c) < half && MathF.Abs(dx * c - dz * s) < wide) up = MathF.Max(up, MathF.Min(2.6f, (y + tall + 0.45f - q.Y) / MathF.Min(1, t))); }
        }
        if (World.Crowd is { } g) for (int i = 0; i < g.Cars; i++) if (World.Food.Alive[g.CarFood[i]]) { int k = g.CarKind[i]; Car(g.Cx[i], g.Cz[i], g.Cy[i], g.Cyaw[i], k == 0 ? 2.8f : k == 1 ? 3.2f : 6.7f, k == 2 ? 1.8f : 1.5f, k == 0 ? 1.46f : k == 1 ? 2.24f : 3); }
        foreach (var s in Game.Spots) if (s.Kind != SpotKind.Lid) Car(s.X, s.Z, World.Island.HeightAt(s.X, s.Z), MathF.PI / 2, 2.8f, 1.5f, 1.5f);
        return up;
    }
    bool Shut(Vector3 q) => town.Solid(q.X, q.Y, q.Z) || town.Solid(q.X + 0.3f, q.Y, q.Z) || town.Solid(q.X - 0.3f, q.Y, q.Z) || town.Solid(q.X, q.Y, q.Z + 0.3f) || town.Solid(q.X, q.Y, q.Z - 0.3f);
    async void TakeShot()
    {
        for (int i = 0; i < 6; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); string file = Main.Arg("shot"); GetViewport().GetTexture().GetImage().SavePng(file); var p = Game.Person; float near = 1e9f; foreach (var h in Game.Hunters) near = MathF.Min(near, Dist(h.M.X, h.M.Z, p.X, p.Z));
        GD.Print($"SHOT {file} survival {World.Time:F1} s, {Game.Ending}, at {p.X:F0},{p.Y:F1},{p.Z:F0}, nearest {near:F0} m, chases {Game.Chases}, searches {Game.Searches}, draw calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}"); QuitGuard.Now(GetTree());
    }
}
