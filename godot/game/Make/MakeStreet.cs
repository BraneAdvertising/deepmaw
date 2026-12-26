using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Deepmaw.Core;
using Godot;
using Making.Life;

namespace Deepmaw;

/// <summary>One small picture of each thing where it belongs: on a pavement of the real town, in the game's light, at the distance and in the size in which a player sees it at 1920 x 1080 (640 x 480 points cut out of the middle of that picture). The main picture of the judge (tools/make).
/// Words: a recipe; "broken:x" its parts thrown about; "flat:x" coarse and of one colour; "known:x" a model by an artist from ~/.dmport/known; "say:x" what a player types, through the words lane's call; "walk:x" an animal at its own pace, four moments of one stride side by side.</summary>
public partial class MakeStreet : Node3D
{
    const int W = 640, H = 480; const float Fov = 50; readonly List<MakeStudio.Order> orders; readonly string into; World w; Stage stage; ChaseCamera cam; Monster hero; int at, wait = 25, moment; MeshInstance3D thing, figure; Node3D known; SeaView sea; Image strip; Making.Life.Mover mover; Beast beast; float stride; bool placed;
    public MakeStreet() { }
    public MakeStreet(List<MakeStudio.Order> orders, string into) { this.orders = orders; this.into = into; }
    ulong began;
    public override void _Ready()
    {
        GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(W, H); w = new World(7); Populate.Town(w); hero = w.Add(new Monster(Species.Deepmaw, 0, 2000, 0.3f, 0)); AddChild(stage = new Stage(w, Main.ArgF("hour", 15), "clear")); AddChild(new Quality()); AddChild(sea = new SeaView(w.Island, w.Sea));
        AddChild(cam = new ChaseCamera(hero) { Ground = w.Island, Houses = w.Town, Fov = Mathf.RadToDeg(2 * MathF.Atan(MathF.Tan(Mathf.DegToRad(Fov / 2)) * H / 1080)), ProcessMode = ProcessModeEnum.Disabled }); cam.MakeCurrent(); AddChild(thing = new MeshInstance3D()); AddChild(figure = new MeshInstance3D { Mesh = StreetShapes.Person(new StandardMaterial3D { AlbedoColor = new(0.62f, 0.62f, 0.62f), Roughness = 0.9f }), Visible = false }); while (w.Time < 3) { w.Step(); w.Events.Clear(); } began = Time.GetTicksMsec();
    }
    /// <summary>A place on the pavement of the boulevard with nothing near it; large things stand on the carriageway.</summary>
    (float X, float Z) Free(uint seed, float size, bool swims)
    {
        if (swims) { float z = 300; while (w.Island.Inland(0, z) > -80) z += 10; return (0, z); } if (size > 14) return Open(size); if (size > 5) return (0, 40); if (spot is { } had) return had; float best = -1; (float, float) o = (19, 40); for (int k = 0; k < 1800; k++) { float x = -18.6f + 1.4f * (k % 3), z = (k / 3) - 300, room = 30, len = MathF.Max(12, 2.5f * size); if (Town.RowAt(z) is var row && (z < Town.RowZ(row) + 6 || z > Town.RowZ(row) + Town.BlockD - 6)) continue; foreach (var t in w.Town.Trees) room = MathF.Min(room, Off(t.X, t.Z, 1)); foreach (var q in w.Furniture.All) room = MathF.Min(room, Off(q.X, q.Z, q.What == Core.Thing.Shelter ? 2.5f : 0.8f)); float Off(float a, float b, float half) { a -= x; b -= z; float dx = 0.944f, dz = 0.330f, t = Math.Clamp(a * dx + b * dz, 0, len); return MathF.Sqrt((a - t * dx) * (a - t * dx) + (b - t * dz) * (b - t * dz)) - half; } if (room > best && !Shaded(x, z)) { best = room; o = (x, z); } } spot = o; return o;
    }
    /// <summary>Houses, towers, airliners: on open land, as free as there is.</summary>
    (float X, float Z) Open(float size)
    {
        int near = (int)MathF.Ceiling(size / 20); if (open.TryGetValue(near, out var had)) return had; size = near * 20; var r = new Rng(5); float best = -1e9f; (float, float) o = (0, 40); for (int k = 0; k < 3000; k++)
        {
            float x = r.Range(-1, 1) * w.Island.R0, z = r.Range(-1, 1) * w.Island.R0, room = 200; if (w.Island.Inland(x, z) < size * 0.7f + 10) continue; foreach (var h in w.Town.Buildings) room = MathF.Min(room, MathF.Max(MathF.Abs(h.X - x) - h.W / 2, MathF.Abs(h.Z - z) - h.D / 2)); if (room < size * 0.75f) continue;
            float flat = MathF.Abs(w.Island.HeightAt(x + size / 2, z) - w.Island.HeightAt(x - size / 2, z)) + MathF.Abs(w.Island.HeightAt(x, z + size / 2) - w.Island.HeightAt(x, z - size / 2)); int trees = 0; float far = 2.5f * size; foreach (var t in w.Town.Trees) { float a = t.X - x, b = t.Z - z, along = a * 0.12f + b * 0.993f; if (along > -size * 0.6f && along < far && MathF.Abs(a - 0.12f * along) < size * 0.6f) trees++; } foreach (var h in w.Town.Buildings) { float a = h.X - x, b = h.Z - z, along = a * 0.12f + b * 0.993f; if (along > 0 && along < far + 20 && MathF.Abs(a - 0.12f * along) < size * 0.5f + 20) trees += 9; }
            float score = -trees - 3 * flat; if (score > best) { best = score; o = (x, z); }
        } return open[near] = o;
    }
    /// <summary>All stand in the sun, or one would be compared with the light instead of the thing.</summary>
    bool Shaded(float x, float z)
    {
        var sun = stage.Look.SunDir; float y = w.Island.HeightAt(x, z) + 0.5f; for (float d = 1; d < 160; d += 1) { float a = x + sun.X * d, b = y + sun.Y * d, c = z + sun.Z * d; foreach (var h in w.Town.Buildings) if (MathF.Abs(a - h.X) < h.W / 2 + 1 && MathF.Abs(c - h.Z) < h.D / 2 + 1 && b < h.Y + h.H + 1) return true; if (b < y + 11) foreach (var t in w.Town.Trees) if ((a - t.X) * (a - t.X) + (c - t.Z) * (c - t.Z) < 16) return true; } return false;
    }
    (float, float)? spot; readonly Dictionary<int, (float, float)> open = new();
    void Place()
    {
        var o = orders[at]; int cut = o.Word.IndexOf(':'); string how = cut < 0 ? "" : o.Word[..cut], word = o.Word[(cut + 1)..]; known?.QueueFree(); known = null; thing.Mesh = null; beast = null; Aabb box; Making.Thing t = null; if (how == "town") { AsItStands(word, o.Seed); return; }
        if (how == "known") { var d = new GltfDocument(); var st = new GltfState(); string f = Path.Combine(System.Environment.GetEnvironmentVariable("HOME"), ".dmport/known", word, word + ".gltf"); if (d.AppendFromFile(f, st) != Error.Ok) { GD.Print("ERROR cannot read " + f); return; } known = (Node3D)d.GenerateScene(st); AddChild(known); foreach (var extra in known.GetChildren().OfType<Node3D>().Skip(1).ToArray()) { known.RemoveChild(extra); extra.QueueFree(); } if (known.GetChildCount() == 1 && known.GetChild(0) is Node3D one) one.Position = Vector3.Zero; box = new Aabb(); bool first = true; foreach (var q in known.FindChildren("*", "MeshInstance3D", true, false)) { var m = (MeshInstance3D)q; var b = known.GlobalTransform.AffineInverse() * m.GlobalTransform * m.GetAabb(); box = first ? b : box.Merge(b); first = false; } }
        else
        {
            if (how == "walk") { beast = Animals.Make(word, o.Seed, o.Age); t = beast.Thing; mover = new Mover(beast) { Deep = beast.Way == Way.Swim ? 0 : beast.Thing.Size.Length }; float v = Gait.Cruise(beast); for (int i = 0; i < 240; i++) mover.Step(1 / 60f, v, 0, (x, z) => 0); stride = MathF.Max(0.2f, beast.Way switch { Way.Fly => 1 / MathF.Max(0.5f, Gait.Flap(t.Weight, beast.Span, Gait.Area(beast))), Way.Swim => 1 / MathF.Max(0.05f, Gait.Stroke(v, beast.Length)), Way.Slither => beast.Length * 0.6f / v, _ => Gait.Stride(v, beast.Hip) / v }); }
            else if (how == "pieces") { Making.Life.Outline.Pieces = true; t = Animals.Make(word, o.Seed, age = o.Age).Thing; Making.Life.Outline.Pieces = false; }
            else { t = how == "say" ? MakeWord.Thing(word, o.Seed, out age) : Making.Recipes.Make(word, o.Seed, age = o.Age, o.Style); if (how == "broken") MakeControls.Break(t, o.Seed * 7 + 3); }
            box = new Aabb(new(t.Low.X, t.Low.Y, t.Low.Z), new(t.Size.X, t.Size.Y, t.Size.Z));
        }
        string recipe = how == "say" ? Making.Words.Understand(word).Recipe : word; bool swims = beast?.Way == Way.Swim || recipe is "whale" or "dolphin" or "shark" or "boat" or "canoe" or "raft" or "sailboat" or "motorboat" or "ship" or "sailing ship" or "submarine", hull = swims && recipe is not ("whale" or "dolphin" or "shark"); float size = MathF.Max(box.Size.X, MathF.Max(box.Size.Y, box.Size.Z)), far = MathF.Max(Math.Clamp(10 * size, 1.5f, 12), (how == "walk" ? 3.6f : 2.5f) * size); if (o.Near) far = MathF.Max(0.3f, (how == "walk" ? 3.6f : MathF.Min(3.4f, far / size)) * size); var (px, pz) = Free(o.Seed, size, swims); bool road = size > 5; if (how == "walk") age = o.Age; float gy = swims ? (hull ? -0.09f : -0.35f) * box.Size.Y : w.Island.HeightAt(px, pz), turn = MathF.PI / 2 + (o.Seed % 2 == 0 ? 0.6f : -0.6f); if (road) turn = o.Seed % 2 == 0 ? 0.7f : -0.7f; if (how == "walk") turn = road ? -1.2f : MathF.PI / 2 - 1.2f;
        var way = road ? new Vector3(0.12f, 0, 1).Normalized() : new Vector3(1, 0, 0.35f).Normalized(); float up = MathF.Max(1.9f, 0.9f * size), rise = beast?.Way == Way.Fly ? MathF.Max(0, 1.2f + box.Size.Y - 0) : 0; var foot = new Vector3(px, gy - box.Position.Y + rise, pz); thing.Transform = new Transform3D(new Basis(Vector3.Up, turn), foot - new Basis(Vector3.Up, turn) * new Vector3(box.GetCenter().X, 0, box.GetCenter().Z)); if (known != null) known.Transform = thing.Transform;
        /* beside a grey figure of 1.80 m: both in the picture, the thing no longer in its middle */ figure.Visible = o.Figure; var mid = new Vector3(px, gy + rise + box.Size.Y / 2, pz); if (o.Figure) { float wide = MathF.Max(box.Size.X, box.Size.Z), all = MathF.Max(MathF.Max(1.8f, box.Size.Y), (wide + 1.1f) * 0.75f); far = 2.75f * all; var side = way.Cross(Vector3.Up).Normalized(); var stand = new Vector3(px, 0, pz) + side * (wide / 2 + 0.45f); stand.Y = w.Island.HeightAt(stand.X, stand.Z); figure.Transform = new Transform3D(new Basis(Vector3.Up, MathF.Atan2(way.X, way.Z)), stand); mid = new Vector3((px + stand.X) / 2, gy + MathF.Max(1.8f, box.Size.Y) / 2, (pz + stand.Z) / 2); }
        var eye = new Vector3(px, 0, pz) + way * far; eye.Y = MathF.Max(0, w.Island.HeightAt(eye.X, eye.Z)) + (size < 0.6f ? MathF.Min(1.4f, 0.75f * far) : size > 12 ? 0.35f * size : MathF.Min(MathF.Min(up, 6), 0.6f * far + 0.3f)); if (o.Figure) eye.Y = MathF.Max(0, w.Island.HeightAt(eye.X, eye.Z)) + 1.7f; if (Main.ArgF("closer", 1) is > 1 and var closer) { /* the head and the forelegs */ var front = new Basis(Vector3.Up, turn) * new Vector3(0, 0, 1); mid += front * (0.3f * box.Size.Z) + Vector3.Up * (0.16f * box.Size.Y); eye = mid + (way + front).Normalized() * (far / closer) + Vector3.Up * (0.25f * far / closer); } cam.LookAtFromPosition(eye, mid);
        var c = w.Crowd; Vector3 to = new(px, 0, pz); for (int i = 0; i < c.People; i++) if (Near(c.X[i], c.Z[i], size * 0.7f + 1.6f)) c.X[i] = 9000; for (int i = 0; i < c.Cars; i++) if (Near(c.Cx[i], c.Cz[i], size * 0.7f + 4)) c.Cx[i] = 9000; bool Near(float x, float z, float room) { var a = new Vector3(eye.X, 0, eye.Z); var d = to - a; var p = new Vector3(x, 0, z) - a; float k = Math.Clamp(p.Dot(d) / d.LengthSquared(), 0, 1); return (p - d * k).Length() < room; }
        level = size / far > 0.12f ? 0 : 1; /* as the game itself does it: by how large it is on the picture (Medley) */ if (t != null && beast == null) thing.Mesh = MakeStudio.Shape(t, age, level, how == "flat", how == "say" || !MakeStudio.OfStreet.Contains(word)); moment = 0; if (beast != null) { strip = Image.CreateEmpty(4 * W / 2, H, false, Image.Format.Rgb8); Move(0); }
    }
    int level; float age;
    /// <summary>One of the things the town itself has put there, seen as it stands, by somebody on foot: a car by the name of its kind (CarShapes.Names), a tree, a house front, or what the pavement has (Thing).</summary>
    void AsItStands(string what, uint seed)
    {
        figure.Visible = false; var all = new List<(float X, float Y, float Z, float Yaw, float Size, float High)>(); int car = Array.IndexOf(CarShapes.Names, what); var c = w.Crowd;
        if (car >= 0) { for (int i = 0; i < c.Cars; i++) if (c.CarKind[i] == car && c.Cx[i] < 5000) all.Add((c.Cx[i], c.Cy[i], c.Cz[i], c.Cyaw[i], 2 * Core.Crowd.Half((byte)car), 0.8f)); }
        else if (what == "tree") foreach (var q in w.Town.Trees) all.Add((q.X, q.Y, q.Z, 0, 6.5f, 2.9f)); else if (what == "house front") foreach (var h in w.Town.Buildings) { if (h.H < 30 && h.H > 7) foreach (int k in new[] { -1, 1 }) all.Add((h.X + k * h.W / 2, h.Y, h.Z, k * MathF.PI / 2, 9, 3.2f)); }
        else foreach (var q in w.Furniture.All) if (q.What.ToString() == what) { var (size, high) = what switch { "Signal" => (5.5f, 2.7f), "Shelter" or "Kiosk" or "Stall" => (4.6f, 1.3f), "Covered" => (4.6f, 0.75f), "Sign" or "StreetName" or "BusStop" => (3.2f, 1.6f), "Phone" or "Column" => (3.4f, 1.35f), "Parasol" => (3.4f, 1.2f), "Barrier" or "Fence" or "Boards" or "Cart" or "HandCart" or "Dumpster" or "Bench" or "Rack" => (2.7f, 0.6f), "Vending" => (2.6f, 0.95f), "Trolley" or "Meter" or "Letterbox" or "PowerBox" or "NewsBox" => (2.0f, 0.65f), "Table" => (2.4f, 0.6f), _ => (1.5f, 0.5f) }; all.Add((q.X, q.Y, q.Z, q.Yaw, size, high)); }
        if (all.Count == 0) { GD.Print("ERROR nothing of this kind in the town: " + what); return; } int first = (int)(seed % (uint)all.Count);
        for (int n = 0; n < all.Count; n++)
        {
            var q = all[(first + n) % all.Count]; float far = MathF.Max(2.2f, 1.75f * q.Size), a = q.Yaw + (seed % 2 == 0 ? 0.65f : -0.65f); if (Shaded(q.X + 1.2f * MathF.Sin(q.Yaw), q.Z + 1.2f * MathF.Cos(q.Yaw)) && n < all.Count - 1) continue; float ex = q.X + far * MathF.Sin(a), ez = q.Z + far * MathF.Cos(a); bool shut = false; for (float k = 0.25f; k <= 1.05f; k += 0.05f) { float x = Mathf.Lerp(q.X, ex, k), z = Mathf.Lerp(q.Z, ez, k); foreach (var h in w.Town.Buildings) if (MathF.Abs(x - h.X) < h.W / 2 + 0.3f && MathF.Abs(z - h.Z) < h.D / 2 + 0.3f) shut = true; } foreach (var r in w.Town.Trees) if (MathF.Abs(r.X - ex) + MathF.Abs(r.Z - ez) < 2.5f) shut = true; if (shut && n < all.Count - 1) continue;
            for (int i = 0; i < c.People; i++) if (Near(c.X[i], c.Z[i], 1)) c.X[i] = 9000; for (int i = 0; i < c.Cars; i++) if (Near(c.Cx[i], c.Cz[i], 3.4f) && (car < 0 || MathF.Abs(c.Cx[i] - q.X) + MathF.Abs(c.Cz[i] - q.Z) > 0.5f)) c.Cx[i] = 9000;
            bool Near(float x, float z, float room) { for (float k = 0; k <= 1; k += 0.1f) if (MathF.Abs(Mathf.Lerp(q.X, ex, k) - x) < room && MathF.Abs(Mathf.Lerp(q.Z, ez, k) - z) < room) return true; return false; }
            cam.LookAtFromPosition(new(ex, MathF.Max(w.Island.HeightAt(ex, ez), q.Y) + 1.65f, ez), new(q.X, q.Y + q.High, q.Z)); return;
        }
    }
    /// <summary>The animal as its bones stand now, held in the middle of the picture.</summary>
    void Move(float seconds)
    {
        int n = (int)MathF.Ceiling(seconds * 60); float v = Gait.Cruise(beast); for (int i = 0; i < n; i++) mover.Step(seconds / n, v, 0, (x, z) => 0); var rest = beast.Thing.Draw(level); var at = rest.At.ToArray(); var normal = rest.Normal.ToArray(); Beast.Bend(rest, beast.Bind(rest), mover.Now, at, normal); var raw = MakeView.Work(beast.Thing, level, age); float low = beast.Way is Way.Fly or Way.Swim ? mover.Height - 0 : 0;
        float s = MathF.Sin(mover.Heading), c = MathF.Cos(mover.Heading); for (int i = 0; i < at.Length; i++) { float x = at[i].X - mover.X, z = at[i].Z - mover.Z; raw.At[i] = new(x * c - z * s, at[i].Y - low, x * s + z * c); raw.Normal[i] = new(normal[i].X * c - normal[i].Z * s, normal[i].Y, normal[i].X * s + normal[i].Z * c); } thing.Mesh = MakeView.Build(raw);
    }
    public override void _Process(double delta)
    {
        if (at >= orders.Count) return; if (!placed) { Place(); placed = true; } stage.Apply(w.Events); w.Events.Clear(); stage.Draw(1, cam, hero, 1 / 60f); sea.Follow(cam.GlobalPosition, w.Time); if (--wait > 0) return; var i = GetViewport().GetTexture().GetImage(); i.Convert(Image.Format.Rgb8);
        if (beast != null) { strip.BlitRect(i, new Rect2I(W / 4, 0, W / 2, H), new(moment * W / 2, 0)); if (++moment < 4) { Move(stride / 4); wait = 5; return; } i = strip; } i.SavePng(Path.Combine(into, orders[at].Code + ".png")); placed = false; wait = 4; if (++at == orders.Count) { GD.Print($"SHOT {orders.Count} pictures in {(Time.GetTicksMsec() - began) / 1000.0:F1} s"); QuitGuard.Now(GetTree()); }
    }
}
