using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>The sea from below. SCENE=res://demo/under.tscn bash tools/port/shot.sh out.png --off=120 --up=2 --turn=0 --pitch=0.05 --hour=13 --t=20 [--r=1: a DEEPMAW of that size] [--gale=1]
/// off: metres from the waterline, up: metres over the bed (--deep=0.1 instead: that far under the surface), turn: 0 looks out to sea, --reef=6: that many metres before the nearest large reef head (--weed=kelp or grass: before that); --swim=3: the lens moves on that fast and turns, for the cost of the reef in motion; hour above 20: moonlight; --animal=shoal|turtle|manta|shark|whale|squid [--beside=1.3: that many of its lengths away, --round=0.9: angle from its nose; --prey=1: a DEEPMAW of that size where it hunts] [--full: with all animals and real corals; --wreck=Bow|Stern|Trawler|Plane|Bones; --hunter=GreatWhite --long=6: one of core/Combat/Hunters as well]</summary>
public partial class UnderDemo : Node3D
{
    SeaView view; UnderWater water; ReefView corals; Drift drift; SeaLifeView life; GlowView glow; Monster hero; Camera3D cam; Core.Sea sea; Island isle; float t; int frames; Reef.Piece at0; string shot; bool deepSet;
    public override void _Ready()
    {
        if (Main.Arg("size") is string s && s.Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); }
        shot = Main.Arg("shot"); t = Main.ArgF("t", 20); float hour = Main.ArgF("hour", 13), gale = Main.ArgF("gale", 0), place = Main.ArgF("place", 1); bool night = hour > 20;
        float up = night ? 0.6f : MathF.Max(0.04f, MathF.Sin((hour - 6) / 12.6f * MathF.PI)), a = place + 0.6f; var to = new Vector3(MathF.Cos(a), up * 1.4f, MathF.Sin(a)).Normalized();
        Color C(float r, float g, float b) => new(r, g, b); var top = night ? C(0.03f, 0.05f, 0.12f) : C(0.10f, 0.24f, 0.52f).Lerp(C(0.30f, 0.34f, 0.38f), gale); var rim = night ? C(0.10f, 0.14f, 0.24f) : C(0.56f, 0.68f, 0.80f).Lerp(C(0.42f, 0.46f, 0.49f), gale);
        var sun = new DirectionalLight3D { LightColor = night ? C(0.62f, 0.75f, 1) : C(1, 0.95f, 0.87f), LightEnergy = (night ? 0.16f : 2.2f) * (1 - 0.8f * gale), ShadowEnabled = true, DirectionalShadowMaxDistance = 120 }; AddChild(sun); sun.LookAtFromPosition(Vector3.Zero, -to);
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Sky, AmbientLightSource = Godot.Environment.AmbientSource.Sky, TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.25f, GlowEnabled = true, GlowIntensity = 0.4f, Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = top, SkyHorizonColor = rim, GroundBottomColor = rim * 0.4f, GroundHorizonColor = rim } } } });
        isle = new Island(7, 560); AddChild(new IslandView(isle)); sea = new Core.Sea(isle) { Gale = gale }; AddChild(view = new SeaView(isle, sea)); AddChild(water = new UnderWater()); AddChild(drift = new Drift()); var reef = new Reef(isle, 7).Dress(); if (Main.Arg("noreef") == null) AddChild(corals = new ReefView(reef, isle)); water.Light(to, night ? 0.04f : up);
        float d = isle.CoastAt(place) + Main.ArgF("off", 120), x = MathF.Cos(place) * d, z = MathF.Sin(place) * d; if (Main.Arg("reef") != null) { float best = 1e9f; foreach (var p in reef.Pieces) if ((Main.Arg("weed") is string wd ? p.Kind == (wd == "grass" ? Reef.Kind.Grass : Reef.Kind.Kelp) && (wd == "grass" || p.Tall > 7) : p.Kind == Reef.Kind.Head && p.Size > 2.2f && p.Y < -7) && (p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z) is var q && q < best) { best = q; at0 = p; } float s0 = Main.ArgF("reef", 6); x = at0.X - MathF.Cos(place + Main.ArgF("turn", 0)) * s0; z = at0.Z - MathF.Sin(place + Main.ArgF("turn", 0)) * s0; } float bed = isle.HeightAt(x, z), y = Main.Arg("deep") != null ? sea.Height(x, z, t) - Main.ArgF("deep", 1) : bed + Main.ArgF("up", 2), look = place + Main.ArgF("turn", 0);
        AddChild(cam = new Camera3D { Fov = 60, Far = 20000, Near = 0.05f }); var eye = new Vector3(x, y, z); var ahead = new Vector3(MathF.Cos(look), MathF.Tan(Main.ArgF("pitch", 0.02f)), MathF.Sin(look)); cam.LookAtFromPosition(eye, eye + ahead); cam.MakeCurrent();
        AddChild(glow = new GlowView(isle));
        if (Enum.TryParse<Wrecks.Kind>(Main.Arg("wreck"), true, out var hulk))
        {
            var w = new World(7); Scatter.Fill(w); AddChild(new WreckView(w)); foreach (var q in w.Wrecks.All) GD.Print(q.ToString()); var o = w.Wrecks.All.Find(q => q.Kind == hulk); float b = o.Yaw + Main.ArgF("round", 0.9f), far = Main.ArgF("beside", 0.8f) * o.Long; var c = new Vector3(o.X, o.Y + 0.12f * o.Long, o.Z); var from = c + new Vector3(MathF.Sin(b) * far, Main.ArgF("over", 0.12f) * o.Long, MathF.Cos(b) * far); from.Y = MathF.Max(from.Y, isle.HeightAt(from.X, from.Z) + 0.8f); cam.LookAtFromPosition(from, c);
        }
        if (Main.Arg("full") != null) { var w = new World(7); Scatter.Fill(w); w.At((long)(t * 60)); AddChild(life = new SeaLifeView(w) { Time = t }); }
        if (Enum.TryParse<SeaLife.Kind>(Main.Arg("animal"), true, out var kind))
        {
            var w = new World(7); Scatter.Fill(w); w.Life.Hunting = true; w.At((long)(t * 60)); AddChild(life = new SeaLifeView(w) { Time = t }); float near = 1e9f; int one = -1; for (int i = 0; i < w.Life.All.Count; i++) { if (w.Life.All[i].Kind != kind) continue; var q = w.Life.Place(i, t); float f = (q.X - x) * (q.X - x) + (q.Z - z) * (q.Z - z); if (f < near) { near = f; one = i; } }
            var p = w.Life.Place(one, t); float len = w.Life.All[one].Size * (kind == SeaLife.Kind.Shoal ? 4 : SeaLife.Of[(int)kind].Long), far = Main.ArgF("beside", 1.3f) * len, b = p.Yaw + Main.ArgF("round", 0.9f); var c = new Vector3(p.X, p.Y, p.Z); var from = c + new Vector3(MathF.Sin(b) * far, Main.ArgF("over", 0.12f) * len, MathF.Cos(b) * far); from.Y = Math.Clamp(from.Y, isle.HeightAt(from.X, from.Z) + 0.4f, Main.ArgF("over", 0.12f) > 1 ? 100 : -0.6f); cam.LookAtFromPosition(from, c); GD.Print($"{kind} {one} at {c}, {len:F1} m");
            if (Main.ArgF("prey", 0) is var small && small > 0)
            {   // a small swimmer in the middle of its round: it is hunted
                var m = w.Add(new Monster(Species.Deepmaw, w.Life.All[one].X, w.Life.All[one].Z, small, 0.6f)); for (int i = 0; i < 30; i++) w.Step(); t = w.Time; life.Time = t; var k = new KaijuView(m); AddChild(k); k.Draw(1, 0); p = w.Life.Place(one, t); var o = new Vector3(m.X, m.Y + m.R, m.Z); var side = new Vector3(p.X - m.X, 0, p.Z - m.Z).Normalized(); from = o - side * 8 * small + side.Cross(Vector3.Up) * 4 * small + Vector3.Up * Main.ArgF("over", 0.12f) * 10; cam.LookAtFromPosition(from, o + side * 5); GD.Print($"prey at {o}, depth {m.Depth:F1}, hunter at {p}");
            }
            if (Enum.TryParse<Core.Combat.Beast>(Main.Arg("hunter"), true, out var beast))
            {   // one of those of a match, posed before the lens
                w.Match = new Core.Modes.Match(w, Core.Modes.Setup.Free(7), new Core.Combat.Brawl(), null); var h = w.Match.Hunters.All[0]; float l = Main.ArgF("long", 6); var ahead1 = -cam.Basis.Z; h.Live = true; h.Kind = beast; h.Length = l; h.Jaws = 1; h.X = h.PrevX = cam.Position.X + ahead1.X * 1.1f * l; h.Y = h.PrevY = cam.Position.Y + (ahead1.Y * 1.1f - 0.05f) * l; h.Z = h.PrevZ = cam.Position.Z + ahead1.Z * 1.1f * l; h.Yaw = MathF.Atan2(-ahead1.X, -ahead1.Z) + 0.6f;
            }
        }
        if (Main.ArgF("r", 0) is var r && r > 0) { var at = eye + ahead * (6.5f * r) - new Vector3(0, 1.3f * r, 0); var m = new Monster(Species.Deepmaw, at.X, at.Z, r, MathF.PI / 2 - look) { Y = at.Y }; hero = m; m.PrevX = m.X; m.PrevY = m.Y; m.PrevZ = m.Z; var k = new KaijuView(m); AddChild(k); k.Draw(1, 0); k.Rotation = new Vector3(0.9f, MathF.PI / 2 - look, 0); }
    }
    public override void _Process(double delta) { if (shot == null) t += (float)delta; Draw(); if (shot != null && ++frames == 6) Take(); }
    void Draw() { if (Main.ArgF("swim", 0) is var sw && sw > 0 && frames == 3) for (int i = 0; i < 600; i++) { cam.Position -= cam.Basis.Z * sw / 60; cam.RotateY(0.012f * MathF.Sin(i * 0.02f)); corals?.Follow(cam, 1, 0); } var p = cam.GlobalPosition; view.Follow(p, t); glow.Follow(p, sea.Height(p.X, p.Z, t), t, Main.ArgF("hour", 13) > 20 ? 0 : 1); if (life != null) glow.Lure(1, life.Lure, life.LureSize, sea.Height(p.X, p.Z, t), Main.ArgF("hour", 13) > 20 ? 0 : 1); if (life != null) { life.Time = t; life.Follow(cam, sea.Height(p.X, p.Z, t)); } water.Follow(p, sea.Height(p.X, p.Z, t), isle.HeightAt(p.X, p.Z), sea.Gale); corals?.Follow(cam, Main.ArgF("r", 1), sea.Height(p.X, p.Z, t)); if (hero != null && frames == 3) for (int i = 0; i < 130; i++) { if (i % 40 == 5) drift.Bubbles(new Vector3(hero.X + MathF.Sin(hero.Yaw) * hero.R, hero.Y + 1.4f * hero.R, hero.Z + MathF.Cos(hero.Yaw) * hero.R), hero.R, 14); if (i % 45 == 20) drift.Silt(new Vector3(hero.X, isle.HeightAt(hero.X, hero.Z), hero.Z), hero.R, 7); drift.Follow(p, sea.Height(p.X, p.Z, t), 1 / 30f); } else drift.Follow(p, sea.Height(p.X, p.Z, t), 0.001f); }
    async void Take()
    {
        int n = (int)Main.ArgF("strip", 1); for (int i = 0; i < n; i++) { if (i > 0) { t += Main.ArgF("every", 0.4f); Draw(); for (int k = 0; k < 2; k++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); } await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(n > 1 ? shot.Replace(".png", $"_{i}.png") : shot); }
        GD.Print($"SHOT {shot} under {water.Under} triangles {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)} calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} {corals} {life}"); QuitGuard.Now(GetTree());
    }
}
