using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Making;

namespace Deepmaw;

/// <summary>Type a word and the thing stands there: it has weight, falls, floats, burns and breaks as its stuff does (rules: core/Make/Act.cs). Left click: a blow. Right click: a flame. Middle button turns, wheel nearer and farther. SCENE=res://demo/make_room.tscn
/// Films itself for a look without hands: --film=folder --say="two golden apples;a wooden chair" [--drop=6] [--fire=2] [--at=pool] --every=0.25 --for=5</summary>
public partial class MakeRoom : Node3D
{
    /// <summary>A thing or a piece of one that moves for itself.</summary>
    sealed partial class Body : RigidBody3D { public Made Of; public List<int> Left; public V From; public Vector3 Was; public float Rest = 0.4f; public bool Shard, Shattered; public MeshInstance3D Look; public Vector3 Half; public bool Lit; /* it moves its limbs (Walker.cs) as long as it is whole and stands */ public Walker Walks; }
    /// <summary>What was made by one word; its pieces share it.</summary>
    Sounds.SoundView sound; static Stuff Most(Making.Thing t, IEnumerable<int> of) => of.Select(i => t.Parts[i]).MaxBy(p => p.Weight)?.Stuff;
    sealed class Made { public Making.Thing T; public Fire Fire; public float Age; public string Word; }
    const float Water = -0.25f, PoolX = 9, Deep = 4; Fx fx; readonly List<Body> bodies = new(); LineEdit field; Label note, near; Camera3D cam; float turn = 0.5f, tip = 0.32f, far = 9; Vector3 look = new(0, 1, 0); uint seed = 1; string film; float shotAt, every, until, clock; int shots; bool busy; readonly Queue<(string, Vector3)> wish = new();
    public override void _Ready()
    {
        if (Main.Arg("size") is string z && z.Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new(int.Parse(wh[0]), int.Parse(wh[1])); }
        Words.Fill(); MakeView.Skin(); Task.Run(() => { foreach (string q in new[] { "frog", "wooden chair", "red car" }) for (uint i = 0; i < 3; i++) MakeView.Work(Words.Understand(q).Make(i), 0); }); var sky = new ProceduralSkyMaterial { SkyTopColor = new(0.32f, 0.5f, 0.76f), SkyHorizonColor = new(0.8f, 0.85f, 0.9f), GroundHorizonColor = new(0.7f, 0.72f, 0.7f), GroundBottomColor = new(0.3f, 0.3f, 0.28f) }; AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = sky }, AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = 0.8f, TonemapMode = Godot.Environment.ToneMapper.Aces, SsaoEnabled = true, SsaoRadius = 0.6f } }); AddChild(new DirectionalLight3D { Rotation = new(-0.85f, 0.7f, 0), LightEnergy = 1.6f, ShadowEnabled = true, DirectionalShadowMaxDistance = 70 });
        /* the ground, with a pool cut out of it on the right */
        var lawn = new StandardMaterial3D { AlbedoColor = new(0.42f, 0.5f, 0.3f), Roughness = 1 }; var tile = new StandardMaterial3D { AlbedoColor = new(0.62f, 0.72f, 0.74f), Roughness = 0.5f }; void Wall(Vector3 lo, Vector3 hi, Material m) { var b = new StaticBody3D { Position = (lo + hi) / 2 }; b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = hi - lo } }); b.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = hi - lo, Material = m } }); AddChild(b); }
        Wall(new(-80, -6, -80), new(PoolX - 5, 0, 80), lawn); Wall(new(PoolX + 9, -6, -80), new(100, 0, 80), lawn); Wall(new(PoolX - 5, -6, -80), new(PoolX + 9, 0, -7), lawn); Wall(new(PoolX - 5, -6, 7), new(PoolX + 9, 0, 80), lawn); Wall(new(PoolX - 5, -6, -7), new(PoolX + 9, -Deep, 7), tile);
        AddChild(new MeshInstance3D { Position = new(PoolX + 2, Water, 0), Mesh = new PlaneMesh { Size = new(14, 14), Material = new StandardMaterial3D { AlbedoColor = new(0.12f, 0.4f, 0.5f, 0.62f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.06f } } }); AddChild(cam = new Camera3D { Fov = 50, Current = true }); AddChild(fx = new Fx { ByWord = true }); if (Main.Arg("nosound") == null) { AddChild(sound = new Sounds.SoundView(null, null) { Hears = false, Bare = true, ListenerR = 0.7f }); sound.Score.Level = -90; sound.Score.LayerDb = -60; sound.Hear(fx); }
        var ui = new CanvasLayer(); AddChild(ui); field = new LineEdit { PlaceholderText = "a tiny old red wooden boat", Position = new(24, 20), Size = new(520, 44) }; field.AddThemeFontSizeOverride("font_size", 22); near = new Label { Position = new(28, 68) }; note = new Label { Position = new(28, 94) }; foreach (var l in new[] { near, note }) { l.AddThemeColorOverride("font_shadow_color", new(0, 0, 0, 0.8f)); l.AddThemeFontSizeOverride("font_size", 18); ui.AddChild(l); } ui.AddChild(field); field.TextSubmitted += s => { wish.Enqueue((s, new(0, 0, 0))); field.Clear(); }; field.TextChanged += s => near.Text = string.Join("   ", Words.Begin(s.Split(' ')[^1]).Take(8)); field.GrabFocus();
        film = Main.Arg("film"); if (film != null) { DirAccess.MakeDirRecursiveAbsolute(film); field.Visible = note.Visible = near.Visible = false; } every = Main.ArgF("every", 0.25f); until = Main.ArgF("for", 5); turn = Main.ArgF("turn", 0.5f); tip = Main.ArgF("tip", 0.3f); far = Main.ArgF("far", 9); bool pool = Main.Arg("at") == "pool"; if (pool) look = new(PoolX + 1, 0, 0); if (Main.Arg("say") is string say) { var l = say.Split(';'); for (int i = 0; i < l.Length; i++) { float a = i - (l.Length - 1) / 2f, gap = Main.ArgF("gap", 2.2f); wish.Enqueue((l[i], new Vector3(pool ? PoolX + 1 : 0, Main.ArgF("drop", 0), 0) + new Vector3(a * gap * MathF.Cos(turn), 0, -a * gap * MathF.Sin(turn)))); } }
    }
    /// <summary>From the word to the thing in the picture. The numbers are worked out beside the picture; only the mesh is handed over in it.</summary>
    async void Make(string words, Vector3 at)
    {
        busy = true; var w = Stopwatch.StartNew(); var f = Phrase.Of(words); if (f.Recipe == null) { note.Text = f.Note; busy = false; return; } uint s = seed; seed += (uint)f.Count; double made = 0; var t = await Task.Run(() => { w.Restart(); var l = new List<(Making.Thing, MakeView.Raw)>(); for (int i = 0; i < f.Count; i++) { var q = f.Make(s + (uint)i); l.Add((q, MakeView.Work(q, 0, f.Age, bones: q.Deeds != null))); } made = w.Elapsed.TotalMilliseconds; return l; });
        float wide = t.Max(q => MathF.Max(q.Item1.Size.X, q.Item1.Size.Z)) * 1.08f + 0.02f; int cols = (int)MathF.Ceiling(MathF.Sqrt(t.Count)); double most = 0; for (int i = 0; i < t.Count; i++) { var one = Stopwatch.StartNew(); var (q, raw) = t[i]; var m = new Made { T = q, Age = f.Age, Word = words }; if (sound != null && Most(q, Enumerable.Range(0, q.Parts.Count)) is { } stuff) { sound.OfStuff(stuff, Deepmaw.Core.Sound.Does.Made, at, q.Size.Length, 0.7f); if (i < 3) sound.Call(q, f.Recipe, words, at, 0.8f, 0.6f + 0.5f * i); } Put(m, Enumerable.Range(0, q.Parts.Count).ToList(), new Transform3D(Basis.Identity, at + new Vector3((i % cols - (cols - 1) / 2f) * wide, 0.01f, (i / cols - (cols - 1) / 2f) * wide)), Vector3.Zero, Vector3.Zero, MakeView.Build(raw), true); most = Math.Max(most, one.Elapsed.TotalMilliseconds); if (q.Deeds != null && bodies.Count > 0 && bodies[^1].Of == m) bodies[^1].Walks = Walker.Of(bodies[^1].Look, q, f.Age); if (q.Kindled && bodies.Count > 0 && bodies[^1].Of == m) Ignite(bodies[^1], bodies[^1].GlobalPosition); }
        var a = t[0].Item1; note.Text = (f.Note == "" ? "" : f.Note + "\n") + $"{(f.Count > 1 ? f.Count + " x " : "")}{f.Recipe}: {Say(a.Weight)}, {a.Size.X:G2} x {a.Size.Y:G2} x {a.Size.Z:G2} m{(a.Floats ? ", floats" : ", sinks")}{(a.Burns ? ", burns" : "")}, {a.Parts.Count} parts. {made:F0} ms beside the picture, {most:F1} ms in it."; GD.Print("MADE ", words, " > ", note.Text.Replace("\n", " ")); if (film == null) { look = at + new Vector3(0, a.Size.Y / 2, 0); far = Math.Clamp(a.Size.Length * 2.2f, 0.3f, 160); } busy = false;
    }
    static string Say(float kg) => kg < 1 ? $"{kg * 1000:F0} g" : kg < 2000 ? $"{kg:F1} kg" : $"{kg / 1000:F1} t";
    Body Put(Made m, List<int> parts, Transform3D at, Vector3 v, Vector3 spin, ArrayMesh mesh, bool fresh = false)
    {
        V mid = V.Zero; float w = 0; foreach (int i in parts) { var p = m.T.Parts[i]; mid += p.Pose.Place(p.Middle) * p.Weight; w += p.Weight; } if (w <= 0) return null; mid = mid * (1 / w); var b = new Body { Of = m, Left = parts, From = mid, Mass = MathF.Max(0.001f, w), ContinuousCd = true, LinearVelocity = v, AngularVelocity = spin, CenterOfMassMode = RigidBody3D.CenterOfMassModeEnum.Custom, CenterOfMass = Vector3.Zero, PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.7f, Bounce = 0.35f * MathF.Max(0, 0.5f - m.T.Hard) }, Was = v };
        { V lo = new(1e9f, 1e9f, 1e9f), hi = -lo; foreach (int i in parts) { var p = m.T.Parts[i]; V c = p.Pose.Place(p.Middle); V e = new(MathF.Abs(p.Pose.Right.X) * p.Half.X + MathF.Abs(p.Pose.Up.X) * p.Half.Y + MathF.Abs(p.Pose.Ahead.X) * p.Half.Z, MathF.Abs(p.Pose.Right.Y) * p.Half.X + MathF.Abs(p.Pose.Up.Y) * p.Half.Y + MathF.Abs(p.Pose.Ahead.Y) * p.Half.Z, MathF.Abs(p.Pose.Right.Z) * p.Half.X + MathF.Abs(p.Pose.Up.Z) * p.Half.Y + MathF.Abs(p.Pose.Ahead.Z) * p.Half.Z); lo = V.Least(lo, c - e); hi = V.Most(hi, c + e); } b.Half = To((hi - lo) * 0.5f); }
        /* the dozen largest parts are what others meet */
        foreach (int i in parts.OrderByDescending(i => m.T.Parts[i].Half.Length).Take(24)) { var p = m.T.Parts[i]; V c = p.Pose.Place(p.Middle) - mid, h = p.Half; b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(MathF.Max(0.004f, 2 * h.X), MathF.Max(0.004f, 2 * h.Y), MathF.Max(0.004f, 2 * h.Z)) }, Transform = new(new Basis(To(p.Pose.Right), To(p.Pose.Up), To(p.Pose.Ahead)), To(c)) }); }
        b.AddChild(b.Look = new MeshInstance3D { Mesh = mesh, Position = -To(mid) }); AddChild(b); b.GlobalTransform = at * new Transform3D(Basis.Identity, To(mid)); bodies.Add(b); if (fresh) fx.Build(b.Look, m.T); Kindle(b); return b;
    }
    static Vector3 To(V v) => new(v.X, v.Y, v.Z); static V Of(Vector3 v) => new(v.X, v.Y, v.Z);
    /// <summary>A blow of so many newtons at a place of the world: what comes off goes its own way.</summary>
    void Strike(Body b, Vector3 at, float force, Vector3 push)
    {
        if (b.Shard) return; V own = Of(b.Look.GlobalTransform.AffineInverse() * at); foreach (int i in b.Left.Where(i => Act.Shatters(b.Of.T.Parts[i], force)).ToArray()) { b.Left.Remove(i); sound?.OfStuff(b.Of.T.Parts[i].Stuff, Deepmaw.Core.Sound.Does.Break, at, 2 * b.Of.T.Parts[i].Half.Length); Shatter(b, i, at); if (b.Left.Count == 0) { bodies.Remove(b); b.QueueFree(); return; } } var l = Act.Fall(b.Of.T, b.Left, own, force); if (l.Count < 2) { if (b.Look.Mesh != null && b.Shattered) { b.Look.Mesh = MakeView.Of(b.Of.T, 0, b.Of.Age, 0, b.Left.ToHashSet(), default, b.Of.Fire); b.Shattered = false; } return; } var home = b.Look.GlobalTransform; var v = b.LinearVelocity; var s = b.AngularVelocity; bodies.Remove(b); b.QueueFree(); if (Most(b.Of.T, b.Left) is { } gives) sound?.OfStuff(gives, Deepmaw.Core.Sound.Does.Break, at, b.Of.T.Size.Length, Math.Clamp(force / (400 + 40 * b.Mass), 0.3f, 1)); var g = new Random(b.Left[0] + b.Left.Count); fx.Splinters(b.Of.T, home, at, Math.Clamp(force / (400 + 40 * b.Mass), 0.1f, 1)); foreach (var piece in l.Take(60)) { V mid = V.Zero; foreach (int i in piece) mid += b.Of.T.Parts[i].Pose.Place(b.Of.T.Parts[i].Middle) * (1f / piece.Count); var away = (home * To(mid) - at).Normalized(); var mesh = MakeView.Of(b.Of.T, 0, b.Of.Age, 0, piece.ToHashSet(), default, b.Of.Fire); if (mesh != null) Put(b.Of, piece, home, v + push + away * (float)(0.6 + g.NextDouble()), s + new Vector3((float)g.NextDouble() - 0.5f, (float)g.NextDouble() - 0.5f, (float)g.NextDouble() - 0.5f) * 5, mesh); }
    }
    void Shatter(Body b, int part, Vector3 at)
    {
        b.Shattered = true; var p = b.Of.T.Parts[part]; var raw = MakeView.Work(b.Of.T, 1, b.Of.Age, 0, new() { part }); if (raw == null) return; var home = b.Look.GlobalTransform; var g = new Random(part + 7); int n = Math.Clamp((int)(6 + 30 * p.Half.Length), 5, 22); foreach (var (r, mid, half) in MakeView.Shards(raw, n, (uint)part + 3))
        {
            var s = new Body { Of = b.Of, Left = new() { part }, Shard = true, Mass = MathF.Max(0.001f, p.Weight / n), CenterOfMassMode = RigidBody3D.CenterOfMassModeEnum.Custom, CenterOfMass = Vector3.Zero, LinearVelocity = b.LinearVelocity * 0.3f + (home * mid - at).Normalized() * (float)(0.8 + 1.6 * g.NextDouble()) + Vector3.Up * 0.6f, AngularVelocity = new Vector3((float)g.NextDouble() - 0.5f, (float)g.NextDouble() - 0.5f, (float)g.NextDouble() - 0.5f) * 12 }; s.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = (half * 1.5f).Max(new Vector3(0.004f, 0.004f, 0.004f)) } }); s.AddChild(s.Look = new MeshInstance3D { Mesh = MakeView.Build(r), Position = -mid }); AddChild(s); s.GlobalTransform = home * new Transform3D(Basis.Identity, mid); bodies.Add(s);
        }
    }
    void Ignite(Body b, Vector3 at)
    {
        var m = b.Of; m.Fire ??= new Fire(m.T); if (!m.Fire.Light(Of(b.Look.GlobalTransform.AffineInverse() * at))) { note.Text = "That does not burn."; return; } foreach (var q in bodies.ToArray()) if (q.Of == m) { q.Lit = false; Kindle(q); }
    }
    /// <summary>A body of something that burns wears the flames of its own parts, as old as the fire is.</summary>
    void Kindle(Body b) { var f = b.Of.Fire; if (b.Lit || b.Shard || f?.Way == null || f.Out || bodies.Count(q => q.Lit) >= Fx.MostStates - 4 /* one more would take the flames from another; heavy pieces come first, small ones are only black */) return; b.Lit = true; fx.Clear(b.Look); fx.Set(b.Look, State.Burning, 1, b.Look.GlobalTransform * To(f.Way.From), b.Of.T, since: f.Clock, only: b.Left); }
    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta; foreach (var b in bodies.ToArray())
        {
            /* what stopped it in this step was a blow */
            if (sound != null && Most(b.Of.T, b.Left) is { } made) sound.Moves(b.GetInstanceId().GetHashCode(), made, b.GlobalPosition, 2 * MathF.Max(b.Half.X, MathF.Max(b.Half.Y, b.Half.Z)), b.LinearVelocity, b.AngularVelocity.Length(), dt);
            if (sound != null && !b.Shard && b.Left.Count * 2 > b.Of.T.Parts.Count) sound.Behaves(b.GetInstanceId().GetHashCode(), b.Of.T, b.GlobalPosition, dt);
            var v = b.LinearVelocity; float lost = (v - b.Was + new Vector3(0, 9.8f * dt, 0)).Length(); b.Was = v; b.Rest -= dt; var mid = b.GlobalPosition; bool pool = mid.X > PoolX - 5 && mid.X < PoolX + 9 && MathF.Abs(mid.Z) < 7; if (lost > 1.2f && b.Rest <= 0 && !(pool && mid.Y > -Deep * 0.8f)) { b.Rest = 0.25f; float low = 1e9f; var at = mid; foreach (int i in b.Left) { var p = b.Of.T.Parts[i]; var q = b.Look.GlobalTransform * To(p.Pose.Place(p.Middle)); if (q.Y < low) { low = q.Y; at = q; } } Strike(b, at, Act.Blow(b.Mass, lost, b.Of.T.Hard), Vector3.Zero); if (b.IsQueuedForDeletion()) continue; }
            if (pool && mid.Y < 3)
            {
                if (b.Shard) { if (mid.Y < Water) { b.LinearVelocity *= 0.95f; b.ApplyForce(new(0, 0.55f * 9.81f * b.Mass, 0)); } continue; } float wet = 0, all = 0; foreach (int i in b.Left) { var p = b.Of.T.Parts[i]; if (p.Bulk <= 0) continue; all += 1000 * Act.G * p.Bulk; var c = b.Look.GlobalTransform * To(p.Pose.Place(p.Middle)); var way = b.GlobalBasis; float high = 2 * (MathF.Abs((way * To(p.Pose.Right)).Y) * p.Half.X + MathF.Abs((way * To(p.Pose.Up)).Y) * p.Half.Y + MathF.Abs((way * To(p.Pose.Ahead)).Y) * p.Half.Z) + 0.002f, up = Act.Lift(p, Water - c.Y, high); if (up <= 0) continue; wet += up; b.ApplyForce(new(0, up, 0), c - mid); }
                if (wet > 0)
                {
                    /* the water stops it side by side, the broad ones most */ float k = wet / MathF.Max(1e-6f, all); var own = b.GlobalBasis.Transposed() * b.LinearVelocity; var hf = b.Half; own.X *= Act.Drag(own.X, 4 * hf.Y * hf.Z * k, b.Mass, dt); own.Y *= Act.Drag(own.Y, 4 * hf.X * hf.Z * k, b.Mass, dt); own.Z *= Act.Drag(own.Z, 4 * hf.X * hf.Y * k, b.Mass, dt); b.LinearVelocity = b.GlobalBasis * own * (1 - MathF.Min(0.5f, 0.8f * k * dt)); b.AngularVelocity *= 1 - MathF.Min(0.5f, 3.0f * k * dt); b.Was = b.LinearVelocity;
                    if (k > 0.9f && b.Lit && b.Of.Fire is { Out: false } wetFire && bodies.Where(q => q.Of == b.Of && !q.Shard).MaxBy(q => q.Mass) == b) wetFire.Douse();
                }
            }
            if (mid.Y < -30) { bodies.Remove(b); b.QueueFree(); }
        }
        foreach (var m in bodies.Select(b => b.Of).Distinct().Where(m => m.Fire != null).ToArray())
        {
            bool fell = m.Fire.Step(dt); if (m.Fire.Out) foreach (var b in bodies) if (b.Of == m && b.Lit) { b.Lit = false; fx.Set(b.Look, State.Burning, 0); } if (!fell) continue;
            foreach (var b in bodies.Where(b => b.Of == m && !b.Shard).ToArray()) { int n = b.Left.RemoveAll(i => m.Fire.Gone[i]); if (n == 0) continue; if (b.Left.Count == 0) { bodies.Remove(b); b.QueueFree(); continue; } b.Look.Mesh = MakeView.Of(m.T, 0, m.Age, 0, b.Left.ToHashSet(), default, m.Fire); Strike(b, b.GlobalPosition, 0.5f * b.Mass, Vector3.Zero); }
        }
        clock += dt; if (Main.ArgF("fire", -1) is >= 0 and var f && clock - dt < f && clock >= f) foreach (var b in bodies.ToArray()) Ignite(b, b.GlobalPosition); if (Main.ArgF("blow", -1) is >= 0 and var h && clock - dt < h && clock >= h) foreach (var b in bodies.ToArray()) Strike(b, b.GlobalPosition, Main.ArgF("newton", 5000), Vector3.Zero);
    }
    public override void _Process(double delta)
    {
        if (!busy && wish.Count > 0) { var (s, at) = wish.Dequeue(); Make(s, at); } var d = new Vector3(MathF.Sin(turn) * MathF.Cos(tip), MathF.Sin(tip), MathF.Cos(turn) * MathF.Cos(tip)); cam.LookAtFromPosition(look + d * far, look, Vector3.Up); cam.Near = MathF.Max(0.005f, far * 0.02f); cam.Far = far * 60 + 200; if (sound != null) sound.Arm = MathF.Max(2, far); foreach (var b in bodies) if (b.Walks != null) { if (b.Shard || b.Left.Count < b.Of.T.Parts.Count) { b.Walks.End(); b.Walks = null; } else b.Walks.Show(b.Look.GlobalTransform, (float)delta, b.GlobalBasis.Y.Y > 0.9f && b.LinearVelocity.Length() < 2, own: false); } fx.Draw(cam, (float)delta); if (film == null || busy || wish.Count > 0) { if (film != null) clock = 0; return; }
        if (clock >= shotAt) { shotAt += every; GetViewport().GetTexture().GetImage().SavePng($"{film}/{shots++:D3}.png"); if (clock > until) { GD.Print("FILMED ", shots, ", bodies ", bodies.Count); GetTree().Quit(); } }
    }
    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseMotion { ButtonMask: MouseButtonMask.Middle } m) { turn -= m.Relative.X * 0.006f; tip = Math.Clamp(tip + m.Relative.Y * 0.006f, -0.1f, 1.5f); } if (e is not InputEventMouseButton { Pressed: true } b) return; if (b.ButtonIndex == MouseButton.WheelUp) far *= 0.88f; if (b.ButtonIndex == MouseButton.WheelDown) far *= 1.13f; if (b.ButtonIndex is not (MouseButton.Left or MouseButton.Right)) return;
        var from = cam.ProjectRayOrigin(b.Position); using var ray = new PhysicsRayQueryParameters3D { From = from, To = from + cam.ProjectRayNormal(b.Position) * 1000 }; /* not Create: tools/port/loose.sh */ var hit = GetWorld3D().DirectSpaceState.IntersectRay(ray); if (hit.Count == 0 || hit["collider"].As<GodotObject>() is not Body q) return; var at = hit["position"].AsVector3(); if (b.ButtonIndex == MouseButton.Right) Ignite(q, at); else { var way = cam.ProjectRayNormal(b.Position); q.ApplyImpulse(way * q.Mass * 3, at - q.GlobalPosition); Strike(q, at, 400 + 900 * MathF.Pow(q.Mass, 0.8f), way * 1.5f); }
    }
}
