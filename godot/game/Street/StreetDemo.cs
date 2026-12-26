using System;
using System.Globalization;
using System.Linq;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>The street lane's own scene: the real town and light, seen from the pavement. SCENE=res://demo/street.tscn bash tools/port/shot.sh out.png --eye=x,z --yaw=a --up=1.6 --pitch=0 --fov=50 --after=8 --hour=15 [--weather=rain] [--monster=x,z,r]
/// --row: the figures side by side on the boulevard, --do=walk,run,... what they do; --near: how far from the camera. Prints how many of each level are drawn and what a step of the crowd costs.</summary>
public partial class StreetDemo : Node3D
{
    World w; Stage stage; ChaseCamera cam; Monster hero; KaijuView body; float after; string shot; int frames; double ms, worst; int steps; Vector3 eye; bool row; Deed[] deeds;
    static float[] Numbers(string s) => s.Split(',').Select(q => float.Parse(q, CultureInfo.InvariantCulture)).ToArray();
    public override void _Ready()
    {
        shot = Main.Arg("shot"); after = Main.ArgF("after", 6); if (Main.Arg("size") is string s && s.Split('x') is { Length: 2 } wh) { GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); }
        w = new World((uint)Main.ArgF("seed", 7)); Populate.Town(w); var m = Numbers(Main.Arg("monster") ?? "0,2000,0.3"); hero = w.Add(new Monster(Species.Deepmaw, m[0], m[1], m[2], Main.ArgF("face", 0)));
        AddChild(stage = new Stage(w, Main.ArgF("hour", 15), Main.Arg("weather", "clear"))); AddChild(new Quality()); if (m[1] < 1500) AddChild(body = new KaijuView(hero)); AddChild(cam = new ChaseCamera(hero) { Ground = w.Island, Houses = w.Town, Fov = Main.ArgF("fov", 50), ProcessMode = ProcessModeEnum.Disabled }); cam.MakeCurrent();
        var e = Numbers(Main.Arg("eye") ?? "24.5,40"); eye = new(e[0], w.Island.HeightAt(e[0], e[1]) + Main.ArgF("up", 1.6f), e[1]); float yaw = Main.ArgF("yaw", 0), p = Main.ArgF("pitch", 0); cam.LookAtFromPosition(eye, eye + new Vector3(MathF.Sin(yaw) * MathF.Cos(p), MathF.Sin(p), MathF.Cos(yaw) * MathF.Cos(p)));
        if (Main.Arg("blow") is string b) { var q = Numbers(b); w.Systems.Insert(0, new Once(q[0], q[1], q[2], q[3])); }   // --blow=x,z,size,when: a landing
        row = Main.Arg("row") != null; deeds = (Main.Arg("do") ?? "walk").Split(',').Select(q => Enum.Parse<Deed>(q, true)).ToArray();
        GD.Print($"READY {w.Crowd.People} people, {w.Crowd.Cars} cars, card {RenderingServer.GetVideoAdapterName()}");
    }
    /// <summary>One of each figure next to the other before the camera.</summary>
    void Line()
    {
        var c = w.Crowd; var f = -cam.GlobalBasis.Z; var r = cam.GlobalBasis.X; float far = Main.ArgF("near", 5), gap = Main.ArgF("gap", 0.8f); int from = (int)Main.ArgF("from", 0), n = (int)Main.ArgF("count", 12), k = 0; for (int g = from; g < from + n; g++) { for (int i = 0; i < c.People; i++) { if (PeopleSet.Of(i) != g % PeopleSet.Civilians || i < g / PeopleSet.Civilians * 400) continue; var p = eye + f * far + r * ((k - (n - 1) / 2f) * gap); c.X[i] = p.X; c.Z[i] = p.Z; c.Y[i] = w.Island.HeightAt(p.X, p.Z); c.Vx[i] = c.Vz[i] = 0; c.Yaw[i] = MathF.Atan2(-f.X, -f.Z) + Main.ArgF("turn", 0); c.Doing[i] = deeds[k % deeds.Length]; c.For[i] = 0.5f + k * 0.13f; c.Phase[i] = k * 0.19f; k++; break; } }
    }
    /// <summary>--guests: what Survival puts into the street (Guests.cs): four players (standing, running, crouching, down), a parked car, an ambulance that rings, two lids. In front of the camera at 2,40.</summary>
    void Guests(CrowdView v)
    {
        float y = w.Island.HeightAt(0, 50); for (int i = 0; i < 4; i++) { var p = new Core.Modes.Person { Vz = i == 1 ? 5 : 0, Crouch = i == 2 ? 1 : 0, Down = i == 3 }; var g = new Guest { Kind = new[] { 9, 5, 2, 7 }[i], Own = (0.37f + i * 0.29f) % 1, At = new(new Basis(Vector3.Up, 2.6f), new(4.4f - i * 1.6f, y, 45)) }; g.Move(p, 0.9f, 1, 1); g.Move(p, 0.9f, 1, 1); v.OtherPeople.Add(g); }
        v.OtherCars.Add(new Guest { Kind = 0, Own = 0.3f, At = new(new Basis(Vector3.Up, 2.2f), new(5, y, 51)) }); v.OtherCars.Add(new Guest { Kind = 8, Own = 0.6f, Rings = 1, At = new(new Basis(Vector3.Up, 2.6f), new(-1, y, 52)) });
        foreach (float x in new[] { 2.8f, 1.2f }) stage.AddChild(new MeshInstance3D { Mesh = StreetShapes.Lid(), Position = new(x, y, 43.4f), MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Metallic = 0.35f, Roughness = 0.6f } });
    }
    /// <summary>--find=wreck | flat | sit | door | hare | left | brolly | runner, or a thing on the pavement (sign, kiosk, shelter, net): the camera goes to the place with the most of them near each other.</summary>
    void Find(string who)
    {
        var c = w.Crowd; var l = new System.Collections.Generic.List<Vector3>(); if (Enum.TryParse(who, true, out Thing kind) && w.Furniture is { } f) { var seen = f.All.Where(q => q.What == kind).ToList(); if (seen.Count == 0) return; var q = seen[(int)Main.ArgF("nth", 0) % seen.Count]; float yaw = q.Yaw + Main.ArgF("turn", 0.4f), far = Main.ArgF("near", 4); eye = new Vector3(q.X + MathF.Sin(yaw) * far, q.Y + Main.ArgF("up", 1.6f), q.Z + MathF.Cos(yaw) * far); cam.LookAtFromPosition(eye, new Vector3(q.X, q.Y + Main.ArgF("aim", 1.4f), q.Z)); if (Main.Arg("strike") != null) f.Hear(w, f.All.IndexOf(q), 40 | (int)(Main.ArgF("speed", 6) * 8) << 8, w.Time - Main.ArgF("strike", 1)); /* it was hit so many seconds ago */ return; }
        if (who is "left" or "brolly" or "runner") { if (who == "left") { for (int i = 0; i < c.Cars; i++) if (c.Left[i] && c.Wreck[i] == 0) l.Add(new(c.Cx[i], c.Cy[i], c.Cz[i])); } else for (int i = 0; i < c.FirstGuest; i++) if (c.Inside[i] == 0 && (who == "runner" ? c.Doing[i] is Deed.Run or Deed.Panic : c.Doing[i] == Deed.Walk && (i * 0.7548776f % 1) <= 0.6f)) l.Add(new(c.X[i], c.Y[i], c.Z[i])); } else if (who == "hare") { var fd = w.Food; for (int i = 0; i < fd.Count; i++) if (fd.Kind[i] == (byte)FoodKind.Animal && fd.Form[i] == Scurry.Hare) l.Add(new(fd.X[i], fd.Y[i], fd.Z[i])); } else if (who is "help" or "listen") { for (int i = 0; i < c.FirstGuest; i++) if (who == "help" ? c.Doing[i] == Deed.Crouch && c.Fear[i] > 0.3f : c.Doing[i] == Deed.Stare && c.Fear[i] < 0.1f) l.Add(new(c.X[i], c.Y[i], c.Z[i])); } else if (who == "door") { for (int i = 0; i < c.People; i++) if (c.Inside[i] is 1 or 3 && c.Doors[c.GoesTo[i]] is var dr && (new Vector2(c.X[i] - dr.X, c.Z[i] - dr.Z)).Length() < 0.8f) l.Add(new(c.X[i], c.Y[i], c.Z[i])); } else if (who == "sit") { for (int i = 0; i < c.People; i++) if (c.Sits[i] && c.Doing[i] == Deed.Sit) l.Add(new(c.X[i], c.Y[i], c.Z[i])); } else for (int i = 0; i < c.Cars; i++) if (c.Wreck[i] == (who == "flat" ? 3 : 2)) l.Add(new(c.Cx[i], c.Cy[i], c.Cz[i])); if (l.Count == 0) { if (frames == 0) GD.Print("SHOT nothing to find"); return; }
        var best = l.OrderByDescending(a => l.Count(b => (a - b).Length() < 9)).ElementAt((int)Main.ArgF("nth", 0) % l.Count); float t = Main.ArgF("turn", 0.8f) + (who == "door" ? c.Doors.MinBy(q => (new Vector3(q.X, q.Y, q.Z) - best).Length()).Yaw : 0), d = Main.ArgF("near", 6); eye = best + new Vector3(MathF.Sin(t) * d, Main.ArgF("up", 1.6f), MathF.Cos(t) * d); cam.LookAtFromPosition(eye, best + new Vector3(0, 0.7f, 0)); GD.Print($"SHOT {l.Count} {who}, at {best}");
    }
    bool beside;
    /// <summary>--cars --beside=a.glb,b.glb: models from elsewhere, brought to 4.5 m, in one row with a saloon and a hatchback of ours, to choose by eye.</summary>
    void Beside(string[] files, Vector3 at, Vector3 right, float gap, float yaw)
    {
        if (beside) return; beside = true; for (int k = 0; k < files.Length; k++)
        {
            var d = new GltfDocument(); var st = new GltfState(); if (d.AppendFromFile(files[k], st) != Error.Ok) { GD.Print("SHOT cannot read " + files[k]); continue; } var n = (Node3D)d.GenerateScene(st); var box = new Aabb(); bool first = true;
            foreach (var q in n.FindChildren("*", "MeshInstance3D", true, false)) { var m = (MeshInstance3D)q; var t = m.Transform; for (var p = m.GetParent() as Node3D; p != null; p = p.GetParent() as Node3D) t = p.Transform * t; var b = t * m.GetAabb(); box = first ? b : box.Merge(b); first = false; }
            float size = 4.5f / MathF.Max(box.Size.X, box.Size.Z); var hold = new Node3D(); n.Position = new Vector3(-box.GetCenter().X, -box.Position.Y, -box.GetCenter().Z); hold.AddChild(n); AddChild(hold); var p0 = at + right * (k * gap); hold.Transform = new Transform3D(new Basis(Vector3.Up, yaw + (box.Size.X > box.Size.Z ? MathF.PI / 2 : 0)).Scaled(Vector3.One * size), new Vector3(p0.X, w.Island.HeightAt(p0.X, p0.Z) + 0.02f, p0.Z));
        }
    }
    /// <summary>--cars: one of each vehicle in two rows across the view, --turn turned; --near how far.</summary>
    void Fleet()
    {
        var c = w.Crowd; var f = -cam.GlobalBasis.Z; f = new Vector3(f.X, 0, f.Z).Normalized(); var r = cam.GlobalBasis.X; float far = Main.ArgF("near", 14), gap = Main.ArgF("gap", 4.4f); for (int i = 0; i < c.Cars; i++) if ((new Vector3(c.Cx[i], eye.Y, c.Cz[i]) - eye).Length() < 70) { c.Cx[i] = 9000; }
        if (Main.Arg("beside") is string files) Beside(files.Split(','), eye + f * far, r, gap, MathF.Atan2(-f.X, -f.Z) + Main.ArgF("turn", 0.6f));
        for (int k = 0; k < (Main.Arg("beside") != null ? 2 : CarShapes.Kinds); k++) for (int i = 0; i < c.Cars; i++) if (c.CarKind[i] == new[] { 0, 3, 6, 7, 4, 5, 1, 8, 9, 2 }[k] && w.Food.Alive[c.CarFood[i]]) { bool back = k > 4; var p = eye + f * (far + (back ? 11 : 0)) + r * (((k % 5) - 2) * gap * (back ? 1.35f : 1)); c.Cx[i] = p.X; c.Cz[i] = p.Z; c.Cy[i] = w.Island.HeightAt(p.X, p.Z); c.Cyaw[i] = MathF.Atan2(-f.X, -f.Z) + Main.ArgF("turn", 0.6f); if (Main.Arg("hurt") != null) { /* --hurt=how far pressed, how large a bite: every second car the one, the others the other */ var q = Numbers(Main.Arg("hurt")); c.HurtX[i] = k % 3 == 0 ? 0.8f : 0; c.HurtZ[i] = new[] { 1.6f, 0, -1.5f, 0.6f }[k % 4]; c.Press[i] = k % 2 == 0 ? q[0] : 0; c.Torn[i] = k % 2 == 1 ? q[1] : 0; c.Wreck[i] = 2; } break; }
    }
    sealed class Once(float x, float z, float size, float when) : ISystem { bool done; public void Step(World w, float dt) { if (done || w.Time < when) return; done = true; w.Emit(EventKind.Quake, x, w.Island.HeightAt(x, z), z, size, 0); } }
    Core.Play.ClumsyPilot clumsy; /* --clumsy: the monster walks and eats like a player who aims badly */
    void Step() { if (Main.Arg("clumsy") != null) (clumsy ??= new(hero, 2)).Step(w); var t = System.Diagnostics.Stopwatch.GetTimestamp(); w.Step(); double q = System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMilliseconds; if (++steps > 60) { ms += q; worst = Math.Max(worst, q); } }
    public override void _Process(double delta)
    {
        if (Main.Arg("series") != null) { Series(); return; }
        if (shot != null) { while (w.Time < after) { Step(); w.Events.Clear(); } if (Main.Arg("find") == "help" && frames == 0) for (int k = 0; k < 2400 && !Enumerable.Range(0, w.Crowd.FirstGuest).Any(i => w.Crowd.Doing[i] == Deed.Crouch && w.Crowd.For[i] > 0.25f && w.Crowd.Fear[i] > 0.3f); k++) { hero.In.MoveZ = k / 600 % 2 == 0 ? 1 : -1; Step(); w.Events.Clear(); } } else Step();
        if (Main.Arg("guests") != null && stage.Crowd is { OtherPeople.Count: 0 } cv) Guests(cv);
        if (Main.Arg("find") is string who && frames < 3) Find(who); if (Main.Arg("cars") != null) Fleet(); if (row) Line(); body?.Draw(1, (float)delta); stage.Apply(w.Events); w.Events.Clear(); stage.Draw(1, cam, hero, (float)delta); if (shot != null && ++frames == 12) Take();
    }
    /// <summary>--dancers="monkey:ballet;chair:tango": things from words (docs/VERBS.md) dance on the street before the camera, in rows of four, all made about as tall as --tall=1.7; --near how far, --gap how far apart, --deep between the rows. With --series.</summary>
    void Dancers(float dt)
    {
        if (Main.Arg("dancers") is not string all) return; if (dancers == null)
        {
            dancers = new(); var l = all.Split(';'); var f = -cam.GlobalBasis.Z with { Y = 0 }; f = f.Normalized(); var r = cam.GlobalBasis.X; float far = Main.ArgF("near", 6), gap = Main.ArgF("gap", 2.2f), deep = Main.ArgF("deep", 2.5f), tall = Main.ArgF("tall", 1.7f); for (int i = 0; i < l.Length; i++)
            {
                var q = l[i].Split(':'); var ph = Making.Words.Understand(q[0]); var t = Making.Recipes.Make(ph.Recipe, 1, wish: ph.Wish); if (!Making.Verbs.Find(q[1], out var deed)) { GD.PrintErr("no such verb ", q[1]); continue; } int back = i / 4; var p = eye + f * (far + back * deep) + r * ((i % 4 - 1.5f) * gap + (back % 2) * 0.5f * gap); p.Y = w.Island.HeightAt(p.X, p.Z); float big = tall / MathF.Max(t.Size.Y, 0.7f * MathF.Max(t.Size.X, t.Size.Z));
                var place = new Node3D { Position = p, Rotation = new(0, MathF.Atan2(-f.X, -f.Z) + 0.35f, 0), Scale = Vector3.One * big }; var node = new MeshInstance3D(); place.AddChild(node); AddChild(place); var walks = Walker.Of(node, t, 0, MakeView.Build(MakeView.Work(t, 0, bones: true)), dances: true); walks.Moves = deed.Moves; dancers.Add(walks);
            }
        }
        /* nobody drives or walks through them */ { var c = w.Crowd; var mid = eye - cam.GlobalBasis.Z * 9; bool Near(float x, float z) => (x - mid.X) * (x - mid.X) + (z - mid.Z) * (z - mid.Z) < 15 * 15; for (int i = 0; i < c.Cars; i++) if (Near(c.Cx[i], c.Cz[i])) w.Food.Alive[c.CarFood[i]] = false; for (int i = 0; i < c.People; i++) if (Near(c.X[i], c.Z[i]) && Near(c.X[i], c.Z[i] - 5)) w.Food.Alive[c.PersonFood[i]] = false; }
        foreach (var d in dancers) d.Show(Transform3D.Identity, dt);
    }
    System.Collections.Generic.List<Walker> dancers; bool busy; Gate door;
    /// <summary>--series=6 --every=0.2: so many pictures one after the other from the running world, shot_0.png and on. With --monster and no --eye the game's own camera follows it (--yaw). --hit: at the first picture the house with most people inside is struck, seen from the street before it.</summary>
    async void Series()
    {
        if (busy) return; busy = true; float every = Main.ArgF("every", 0.2f); while (w.Time < after) { w.Step(); w.Events.Clear(); } var c = w.Crowd; if (Main.Arg("hit") != null)
        {
            int house = Enumerable.Range(0, c.People).Where(i => c.Inside[i] == 2).GroupBy(i => c.Doors[c.GoesTo[i]].House).OrderByDescending(g => g.Count()).ElementAt((int)Main.ArgF("nth", 0)).Key; door = c.Doors.First(d => d.House == house); GD.Print($"SHOT house {house}, {Enumerable.Range(0, c.People).Count(i => c.Inside[i] == 2 && c.Doors[c.GoesTo[i]].House == house)} inside");
            float t = door.Yaw + Main.ArgF("turn", 0.6f), far = Main.ArgF("near", 11); eye = new Vector3(door.X + MathF.Sin(t) * far, door.Y + Main.ArgF("up", 2.5f), door.Z + MathF.Cos(t) * far); cam.LookAtFromPosition(eye, new Vector3(door.X, door.Y + 1.6f, door.Z));
        }
        int n = (int)Main.ArgF("series", 6), settle = 10; for (int k = -settle; k < n; k++)
        {
            if (k == 0 && Main.Arg("hit") != null) { var b = w.Town.Buildings[door.House]; float x = door.X - 3 * MathF.Sin(door.Yaw), z = door.Z - 3 * MathF.Cos(door.Yaw); w.Breaking.Strike(BlowKind.Blow, x, b.Y + 10, z, x, b.Y + 10, z, 4, 0); }
            if (k > 0 || Main.Arg("hit") == null) for (int i = 0; i < (k < 0 ? 2 : (int)(every * 60)); i++) { Step(); Dancers(1 / 60f); if (i + 1 < (int)(every * 60)) { stage.Apply(w.Events); w.Events.Clear(); } }
            float dt = k < 0 ? 1 / 30f : every; if (Main.Arg("eye") == null && Main.Arg("hit") == null) { cam.Yaw = Main.ArgF("yaw", 0); for (int i = 0; i < 6; i++) cam.Follow(1, dt / 6); } body?.Draw(1, dt); stage.Apply(w.Events); w.Events.Clear(); for (int i = 0; i < 3; i++) { stage.Draw(1, cam, hero, i == 0 ? dt : 0.001f); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); }
            if (k >= 0) GetViewport().GetTexture().GetImage().SavePng(shot.Replace(".png", $"_{k}.png"));
        }
        GD.Print("SHOT series done"); QuitGuard.Now(GetTree());
    }
    async void Take()
    {
        string file = shot; shot = null; await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(file); var c = w.Crowd; var by = Enumerable.Range(0, c.People).Where(i => w.Food.Alive[c.PersonFood[i]]).GroupBy(i => c.Doing[i]).Select(g => $"{g.Key} {g.Count()}");
        GD.Print($"SHOT {file} {string.Join(", ", by)}; a step {ms / Math.Max(1, steps - 60):F2} ms, worst {worst:F1}; draw calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} triangles {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)} video memory {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576} MB"); foreach (var n in stage.OfHome) if (n is CrowdView v) GD.Print("SHOT " + v); long[] Now() => new[] { (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame), (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame) };
        if ((int)Main.ArgF("cost", 0) is > 0 and var often)   // --cost=40: how long a picture of this view takes, for comparing two states of a drawing program in turns
        {
            var took = new double[often]; for (int i = -5; i < often; i++) { long t = System.Diagnostics.Stopwatch.GetTimestamp(); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); if (i >= 0) took[i] = System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMilliseconds; }
            Array.Sort(took); GD.Print($"COST median {took[often / 2]:F1} ms, middle half {took[often / 4]:F1} to {took[often * 3 / 4]:F1}"); QuitGuard.Now(GetTree()); return;
        }
        var with = Now(); foreach (var n in stage.OfHome) if (n is FurnitureView) n.Visible = false; for (int i = 0; i < 4; i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var bare = Now(); GD.Print($"SHOT things on the pavement alone, with their shadows: {with[0] - bare[0]} draw calls, {with[1] - bare[1]} triangles"); foreach (var n in stage.OfHome) if (n is CrowdView or FurnitureView or AnimalsView) n.Visible = false; for (int i = 0; i < 4; i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var less = Now(); GD.Print($"SHOT people, vehicles, animals, things with their shadows: {with[0] - less[0]} draw calls, {with[1] - less[1]} triangles"); QuitGuard.Now(GetTree());
    }
}
