using System; using System.Collections.Generic; using Deepmaw.Core; using Godot;
namespace Deepmaw;

/// <summary>Draws what lies beyond the Earth (core/Scale/Skies.cs): bodies as balls, light and gas as cards, a few draw calls for all of it. It stands there from the beginning and shows as the air gets thin; until somebody leaves the Earth it goes along with the hero, as a sky does.</summary>
public partial class SkiesView : Node3D
{
    readonly World world; readonly Skies skies; public SkiesView() { } public SkiesView(World w) { world = w; skies = w.Isles.Skies; }
    sealed class Lot { public MultiMesh Mesh; public MultiMeshInstance3D Node; public readonly List<(Transform3D t, Color what, int orb)> All = new(); /* for a square of the rocks or planets */ public int Kind; public Vector3 Mid; public float Wide, Big; public bool Rough; }
    /* rocks and planets in squares: what is behind the eye is not drawn, and a square whose largest body is small on the screen gets a rougher ball. Every body keeps its place in its mesh: whatever changes places is smeared. All in one mesh each they cost 637 000 triangles in every picture, on every level. */
    readonly List<Lot> squares = new(); readonly Mesh[] fine = new Mesh[2], rough = new Mesh[2]; static readonly float Square = 60 * Skies.U4;
    readonly Dictionary<int, List<(Lot lot, int slot)>> parts = new();
    sealed class Fly { public int Orb; public Monster To; public float T; }
    readonly List<Fly> flying = new(); Lot[] lots; ShaderMaterial ball, card;
    public override void _Ready()
    {
        ball = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/scale/orb.gdshader") }; card = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/scale/cloud.gdshader"), RenderPriority = 1 };
        Mesh Ball(int a, int b) => new SphereMesh { Radius = 1, Height = 2, RadialSegments = a, Rings = b, Material = ball }; var quad = new QuadMesh { Size = new Vector2(2, 2), Material = card };
        /* rocks; planets; stars; light of the solar system; light of the cosmos */ lots = new Lot[5]; for (int i = 0; i < 5; i++) lots[i] = new Lot(); var r = new Rng(77);
        for (int n = 0; n < skies.Orbs.Count; n++)
        {
            var o = skies.Orbs[n]; if (o.Kind == OrbKind.Earth) continue; float dice = r.Next(), turn = r.Range(-0.1f, 0.1f); var at = new Vector3(o.X, o.Y, o.Z); var what = new Color((float)o.Kind, o.Form, dice, turn); var lean = new Basis(new Vector3(r.Range(-1, 1), r.Range(-1, 1), r.Range(-1, 1)).Normalized(), o.Kind == OrbKind.Planet ? r.Range(-0.4f, 0.4f) : r.Range(0, 6.28f));
            bool light = o.Kind is OrbKind.Cluster or OrbKind.Nebula or OrbKind.Remnant or OrbKind.Galaxy; float body = o.Kind switch { OrbKind.Hole => 0.36f, OrbKind.Star or OrbKind.Giant => 0.7f, _ => 1 };
            if (!light) Put(o.Kind < OrbKind.Moon ? 0 : o.Kind <= OrbKind.Sun ? 1 : 2, new Transform3D(lean.Scaled(Vector3.One * o.Size * body), at), what);
            float glow = o.Kind switch { OrbKind.Comet => 3.2f, OrbKind.Sun => 2.6f, OrbKind.Star or OrbKind.Giant => 2.2f, OrbKind.Hole => 1.25f, _ => light ? 1.25f : 0 }; int far = o.Kind <= OrbKind.Sun ? 3 : 4;
            if (glow > 0) { var flat = new Basis(Vector3.Right, -MathF.PI / 2 + r.Range(-0.9f, 0.9f)).Rotated(Vector3.Up, r.Range(0, Num.Tau)); Put(far, new Transform3D((o.Kind is OrbKind.Hole or OrbKind.Galaxy ? flat : Basis.Identity).Scaled(Vector3.One * o.Size * glow), at), what); }
            if (o.Kind == OrbKind.Planet && o.Form == 4) Put(3, new Transform3D(new Basis(Vector3.Right, -MathF.PI / 2 + 0.42f).Scaled(Vector3.One * o.Size * 2.3f), at), new Color(13, 0, dice, 0));
            void Put(int k, Transform3D t, Color c) { var l = lots[k]; if (k < 2) { var mid = new Vector3((MathF.Floor(t.Origin.X / Square) + 0.5f) * Square, 0, (MathF.Floor(t.Origin.Z / Square) + 0.5f) * Square); l = squares.Find(q => q.Kind == k && q.Mid == mid); if (l == null) squares.Add(l = new Lot { Kind = k, Mid = mid }); l.Big = MathF.Max(l.Big, t.Basis.X.Length()); l.Wide = MathF.Max(l.Wide, t.Origin.DistanceTo(mid) + 1.3f * t.Basis.X.Length()); } if (!parts.TryGetValue(n, out var p)) parts[n] = p = new(); p.Add((l, l.All.Count)); l.All.Add((t, c, n)); }
        }
        fine[0] = Ball(20, 10); rough[0] = Ball(12, 6); fine[1] = Ball(56, 28); rough[1] = Ball(24, 12); for (int j = 2; j < 5 + squares.Count; j++)
        {
            int i = j < 5 ? j : squares[j - 5].Kind; var l = j < 5 ? lots[j] : squares[j - 5]; l.Mesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = i switch { < 2 => fine[i], 2 => Ball(24, 12), _ => quad }, InstanceCount = l.All.Count }; for (int k = 0; k < l.All.Count; k++) { l.Mesh.SetInstanceTransform(k, l.All[k].t); l.Mesh.SetInstanceCustomData(k, l.All[k].what); }
            AddChild(l.Node = new MultiMeshInstance3D { Multimesh = l.Mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); RenderingServer.InstanceSetIgnoreCulling(l.Node.GetInstance(), true);
        }
        AddChild(End = new FinaleView(ball, card) { TopLevel = true }); foreach (var o in skies.Orbs) if (o.Kind == OrbKind.Sun) ToSun = new Vector3(o.X, o.Y + 0.3f * MathF.Sqrt(o.X * o.X + o.Z * o.Z), o.Z).Normalized(); ball.SetShaderParameter(Names.Of("light_to"), ToSun); AddChild(rings = Rings()); Visible = false;
    }
    MeshInstance3D rings; Vector3 sunAt;
    /// <summary>The ways of the planets round the Sun, thin lines in the colours of their planets: what goes round what is seen at once.</summary>
    MeshInstance3D Rings()
    {
        var c = new[] { new Color("9a8c80"), new Color("d8b070"), new Color("5a9ae0"), new Color("d06a40"), new Color("d0a070"), new Color("d8c080"), new Color("80c8d0"), new Color("4a70e0") }; var m = new ArrayMesh(); var mat = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, DisableFog = true, /* near the eye they are straight lines through the Earth and the rocks that say nothing */ DistanceFadeMode = BaseMaterial3D.DistanceFadeModeEnum.PixelAlpha, DistanceFadeMinDistance = 12 * Skies.U4, DistanceFadeMaxDistance = 45 * Skies.U4 };
        for (int i = 0; i < Skies.Rings.Length; i++) { var s = new SurfaceTool(); s.Begin(Mesh.PrimitiveType.LineStrip); for (int k = 0; k <= 256; k++) { float a = k * Num.Tau / 256; var at = new Vector3(skies.SunX + MathF.Cos(a) * Skies.Rings[i] * Skies.U4, 0, skies.SunZ + MathF.Sin(a) * Skies.Rings[i] * Skies.U4); s.SetColor(new Color(c[i], 0.45f * Mathf.SmoothStep(3 * Isles.EarthR, 9 * Isles.EarthR, at.Length()) /* the Earth's own way does not run through the Earth */)); s.AddVertex(at); } s.Commit(m); m.SurfaceSetMaterial(i, mat); }
        var n = new MeshInstance3D { Mesh = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; RenderingServer.InstanceSetIgnoreCulling(n.GetInstance(), true); return n;
    }
    /// <summary>The star, the burst and the hole.</summary>
    public FinaleView End { get; private set; }
    /// <summary>Where the sun stands that is a thing to swallow: the light turns there while the hero leaves the air.</summary>
    public Vector3 ToSun { get; private set; } = Vector3.Up;
    public void Apply(List<SimEvent> events) { foreach (var e in events) if (e.Actor >= 0 && (e.Kind is EventKind.Eat or EventKind.Crush) && skies.Of(e.Target) is > 0 and var n) flying.Add(new Fly { Orb = n, To = world.Monsters[e.Actor] }); }
    /// <summary>What was gone before the picture began (story, chapter 13: the solar system) is not drawn.</summary>
    public void Forget() { for (int n = 1; n < skies.Orbs.Count; n++) if (!world.Food.Alive[skies.Orbs[n].Food] && parts.TryGetValue(n, out var p)) foreach (var (lot, slot) in p) lot.Mesh.SetInstanceTransform(slot, new Transform3D(Basis.FromScale(Vector3.One * 1e-5f), lot.All[slot].t.Origin)); }
    public void Follow(float hero, float dt)
    {
        float shown = Num.Smooth(MathF.Log(1.2e5f), MathF.Log(1.2e6f), MathF.Log(MathF.Max(1, hero))), cosmos = 0.04f + 0.96f * Num.Smooth(MathF.Log(1.6e7f), MathF.Log(5e7f), /* a hint only while there is a solar system: its suns looked like ours */ MathF.Log(MathF.Max(1, hero))); if (Warming) shown = 1; if (MathF.Abs(shown - was) > 0.002f || MathF.Abs(cosmos - wasC) > 0.002f) { was = shown; wasC = cosmos; ball.SetShaderParameter(Names.Of("shown"), shown); card.SetShaderParameter(Names.Of("shown"), shown); card.SetShaderParameter(Names.Of("cosmos"), cosmos); } Visible = shown > 0.002f || Warming; if (!Visible && flying.Count == 0) return; { var at = skies.Out || Ball.At == Vector2.Zero ? new Vector2(skies.TopX, skies.TopZ) : Ball.At; Position = new Vector3(at.X, 0, at.Y); }
        { bool sun = world.Food.Alive[skies.Orbs[Skies.NamedTo - 1].Food]; rings.Visible = sun && (skies.Out && hero < 60 * Skies.U4 || Warming); var o = skies.Orbs[Skies.NamedTo - 1]; var p = Position + new Vector3(o.X, o.Y, o.Z); if (sun && p != sunAt) ball.SetShaderParameter(Names.Of("sun_at"), new Vector4(p.X, p.Y, p.Z, 1)); if (sun) { sunAt = p; if (skies.Out && GetViewport().GetCamera3D() is { } cam) { var to = p - cam.GlobalPosition; to.Y += 0.25f * to.Length(); if (to.LengthSquared() > 1) ToSun = to.Normalized(); } } }
        lots[2].Node.Visible = hero > 1.8e7f || Warming; See(hero);
        for (int i = flying.Count - 1; i >= 0; i--)
        {
            var f = flying[i]; f.T += dt / (world.Match?.Finale != null ? 1.8f : 0.9f); float k = Num.Clamp01(f.T), up = k * k * (3 - 2 * k); var o = skies.Orbs[f.Orb]; var mouth = new Vector3(f.To.X + MathF.Sin(f.To.Yaw) * 0.7f * f.To.R, f.To.Y + 1.7f * f.To.R, f.To.Z + MathF.Cos(f.To.Yaw) * 0.7f * f.To.R) - Position;
            foreach (var (lot, slot) in parts[f.Orb]) { var t = lot.All[slot].t; lot.Mesh.SetInstanceTransform(slot, new Transform3D(t.Basis.Scaled(Vector3.One * MathF.Max(1e-5f, 1 - up * up)), t.Origin.Lerp(mouth, up) + Vector3.Up * MathF.Sin(k * MathF.PI) * 0.25f * o.Size)); } if (k >= 1) flying.RemoveAt(i);
        }
    }
    void See(float hero)
    {
        if (GetViewport()?.GetCamera3D() is not { } cam) return; var eye = cam.GlobalPosition - Position; var look = -cam.GlobalBasis.Z; float t = MathF.Tan(cam.Fov * MathF.PI / 360), open = MathF.Atan(t * MathF.Sqrt(1 + 1.78f * 1.78f)) + 0.05f, os = MathF.Sin(open), oc = MathF.Cos(open), focal = 540 / t * MathF.Max(0.4f, MathF.Min(1, Quality.Now.Trees));
        foreach (var l in squares)
        {
            var d = l.Mid - eye; float far = d.Length(), along = d.Dot(look); bool on = Warming || (l.Kind > 0 || hero < 2.5e8f) && (far < l.Wide || MathF.Sqrt(MathF.Max(0, far * far - along * along)) * oc - along * os < l.Wide); foreach (var f in flying) if (!on && parts[f.Orb].Exists(q => q.lot == l)) on = true; if (l.Node.Visible != on) l.Node.Visible = on; if (!on) continue;
            float px = 2 * l.Big * focal / MathF.Max(0.02f * far, far - l.Wide); bool want = px < (l.Rough ? 110 : 90); if (Warming) want = false; if (want != l.Rough) { l.Rough = want; l.Mesh.Mesh = want ? rough[l.Kind] : fine[l.Kind]; }
        }
    }
    /// <summary>Drawn once while loading, so that its programs are made then.</summary>
    public bool Warming; float was = -1, wasC = -1;
}
