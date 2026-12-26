using System; using System.Collections.Generic; using Deepmaw.Core; using Deepmaw.Core.Story; using Godot;
namespace Deepmaw.Story;

/// <summary>Chapter 7 (rules: core/Story/Abyss.cs): the machine, the rings of its sonar, and the living sea of the match (reef, animals, drifting life, wrecks). The boats are drawn with the shore's things.</summary>
public partial class AbyssView : Node3D
{
    readonly World w; readonly Abyss a; readonly SeaView sea; readonly KaijuView proto; ReefView corals; Drift drift; SeaLifeView life; WreckView wrecks; public SeaLifeView Life => life; GlowView glow; readonly MeshInstance3D[] ring = new MeshInstance3D[3]; readonly ShaderMaterial[] paint = new ShaderMaterial[3]; int pings; float age = 99;
    /// <summary>The sonar called just now.</summary>
    public bool Pinged { get; private set; }
    /// <summary>The corals are placed on another thread; the tour while loading waits for them.</summary>
    public bool Placed => corals.Placed;
    public void All() => life.All();
    public AbyssView() { }
    public AbyssView(World world, Abyss abyss, SeaView water, Splashes splash)
    {
        w = world; a = abyss; sea = water; AddChild(proto = new KaijuView(a.Proto, w)); AddChild(corals = new ReefView(w)); AddChild(drift = new Drift(w)); AddChild(life = new SeaLifeView(w, splash)); AddChild(wrecks = new WreckView(w)); AddChild(glow = new GlowView(w.Island)); /* --without=corals|drift|life|wrecks|glow: to find by elimination what a picture waits for; corals and life are then not filled either: a hidden herd that is filled has its programs built all the same */ switch (Main.Arg("without")) { case "corals": corals.Visible = false; break; case "drift": drift.Visible = false; break; case "life": life.Visible = false; break; case "wrecks": wrecks.Visible = false; break; case "glow": glow.Visible = false; break; }
        for (int i = 0; i < ring.Length; i++) { paint[i] = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/story/sonar.gdshader") }; AddChild(ring[i] = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 1, BottomRadius = 1, Height = 1, RadialSegments = 96, Rings = 0, CapTop = false, CapBottom = false }, MaterialOverride = paint[i], CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-1, -1, -1, 2, 2, 2) }); }
    }
    public void Apply(List<SimEvent> events) { drift.Apply(events, corals); life.Apply(events, drift); wrecks.Apply(events, drift); }
    public void Draw(Camera3D cam, KaijuView hero, float r, float day, float blend, float dt, bool warm = false)
    {
        proto.Visible = a.Proto.Alive; if (proto.Visible) proto.Draw(blend, dt); var eye = cam.GlobalPosition; float level = w.Sea.Height(eye.X, eye.Z, w.Time); if (corals.Visible) corals.Follow(cam, r, level); drift.Follow(eye, level, dt); if (life.Visible) life.Follow(cam, level, blend); wrecks.Follow(); glow.Follow(eye, level, w.Time, day); glow.Lure(1, eye.Y < level ? life.Lure : null, life.LureSize, level, day); glow.Lure(0, eye.Y < level ? hero.Lure() : null, r, level, day);
        Pinged = a.Pings != pings; if (Pinged) { pings = a.Pings; age = 0; } age += dt;
        for (int i = 0; i < ring.Length; i++) { float t = age - 0.28f * i, reach = 5.5f * a.Proto.R; bool on = warm || t > 0 && t < 2.2f; ring[i].Visible = on; if (!on) continue; float k = Math.Clamp(t / 2.2f, 0.01f, 1); ring[i].Position = new(a.Proto.X, -12, a.Proto.Z); ring[i].Scale = new(reach * k, 30, reach * k); paint[i].SetShaderParameter(Names.Of("strength"), (1 - k) * (1 - k) * (i == 0 ? 1 : 0.5f)); }
    }
}
