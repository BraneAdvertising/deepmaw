using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>People in the towns of the far islands: they walk between the houses, stare at a monster far off, run from a near one and stop at the shore. Every PC has its own people here, so they are no food of the rules: a monster that catches one is seen and heard to eat it (Told), but does not grow by it. If it did, two PCs would no longer agree on its size.
/// There are never more than Most, always round the camera; whoever is left behind turns up again where the camera is.</summary>
public partial class FarPeople : Node3D
{
    const int Most = 600; /* metres from the camera: there a person is two points high */ const float Reach = 700, Close = 90;
    struct One { public bool There; public int Isle, Block; public float X, Y, Z, Yaw, Pace, Phase, For, Wait; public Deed Does; }
    readonly World w; readonly One[] all = new One[Most]; readonly Herd[] herds = new Herd[3]; readonly List<(int Isle, int Block)> near = new(); readonly List<(int Isle, int Street)> streets = new(); FarCars cars; readonly Rng dice = new(0xfa12u); float look; int turn, came; bool blind; /// <summary>How many are there now (demos).</summary>
    public int Count { get; private set; }
    /// <summary>What happened to them, for picture and sound only: Stage.Apply takes it along with the events of the world.</summary>
    public static readonly List<SimEvent> Told = new();
    public FarPeople() { }
    public FarPeople(World world) { w = world; }
    public override void _Ready()
    {
        var box = new Aabb(new(-6e4f, -200, -6e4f), new(1.2e5f, 2000, 1.2e5f)); for (int k = 0; k < 3; k++) herds[k] = new Herd(this, "PeopleOfTheIsles" + k, box, Most, 1.8f, new[] { PeopleSet.It.All[PeopleSet.Stand[k]].Levels[2], PeopleSet.It.Dots[k] }, new[] { 26f, 2 }, new[] { 150, Most }, 150) { ShadowFrom = 14 };
        Told.Clear(); cars = new FarCars(this, w); for (int i = 0; i < Most; i++) all[i] = new One { Pace = dice.Range(0.85f, 1.2f), Phase = dice.Next() };
    }
    /// <summary>The blocks of houses that still stand within reach of the camera.</summary>
    void Look(Vector3 eye)
    {
        near.Clear(); streets.Clear(); if (w.Isles is not { } isles || eye.Y > Reach) return; for (int i = 0; i < isles.All.Count; i++)
        {
            var o = isles.All[i]; if (!o.Town || o.Unit != 1 || !isles.There(o.Food)) continue; float dx = o.X - eye.X, dz = o.Z - eye.Z, r = o.Half + Reach; if (dx * dx + dz * dz > r * r) continue;
            for (int k = 0; k < o.Blocks.Count; k++) { var b = o.Blocks[k]; dx = b.X - eye.X; dz = b.Z - eye.Z; if (dx * dx + dz * dz < 0.85f * Reach * Reach && isles.There(b.Food)) near.Add((i, k)); }
            if (o.Plan is { } plan) for (int k = 0; k < plan.Streets.Count; k++) { var s = plan.Streets[k]; dx = o.X + (s.X0 + s.X1) / 2 - eye.X; dz = o.Z + (s.Z0 + s.Z1) / 2 - eye.Z; if (dx * dx + dz * dz < 0.8f * Reach * Reach) streets.Add((i, k)); }
        }
    }
    /// <summary>Beside one of the blocks. first: the town has just come into reach; later nobody appears close to the camera.</summary>
    void Put(ref One p, Vector3 eye, bool first)
    {
        var (i, k) = near[dice.Int(near.Count)]; for (int t = 0; t < 2; t++) { var q = near[dice.Int(near.Count)]; if (Far(q) < Far((i, k))) (i, k) = q; } float Far((int Isle, int Block) q) { var c = w.Isles.All[q.Isle].Blocks[q.Block]; return (c.X - eye.X) * (c.X - eye.X) + (c.Z - eye.Z) * (c.Z - eye.Z); } /* more of them where the camera is */ var o = w.Isles.All[i]; var b = o.Blocks[k]; float u = dice.Range(-0.5f, 0.5f), off = dice.Range(1.5f, 9); int side = dice.Int(4); float x = b.X + (side < 2 ? u * b.W : (side == 2 ? 1 : -1) * (b.W / 2 + off)), z = b.Z + (side < 2 ? (side == 0 ? 1 : -1) * (b.D / 2 + off) : u * b.D);
        bool alongX = side < 2; if (streets.Count > 0 && dice.Chance(0.6f)) { var (si, sk) = Nearest(w, streets, dice, eye, 4); i = si; o = w.Isles.All[i]; var s = o.Plan.Streets[sk]; float t = dice.Next(), q0 = (dice.Chance(0.5f) ? 1 : -1) * (s.Half + 1.2f), l = MathF.Sqrt((s.X1 - s.X0) * (s.X1 - s.X0) + (s.Z1 - s.Z0) * (s.Z1 - s.Z0)); x = o.X + s.X0 + (s.X1 - s.X0) * t - (s.Z1 - s.Z0) / l * q0; z = o.Z + s.Z0 + (s.Z1 - s.Z0) * t + (s.X1 - s.X0) / l * q0; alongX = MathF.Abs(s.X1 - s.X0) > MathF.Abs(s.Z1 - s.Z0); }   // most of them on the pavements
        if (o.Inland(x - o.X, z - o.Z) < 8 || Within(o, x, z, 1) >= 0 || !first && (new Vector3(x, eye.Y, z) - eye).Length() < 4 * Close) return; foreach (var m in w.Monsters) if (m.Alive && (m.X - x) * (m.X - x) + (m.Z - z) * (m.Z - z) < 4 * m.R * m.R) return;
        p.There = true; p.Isle = i; p.Block = k; p.X = x; p.Z = z; p.Y = w.Island.HeightAt(x, z); p.Yaw = alongX ? MathF.PI / 2 * (dice.Chance(0.5f) ? 1 : -1) : dice.Chance(0.5f) ? 0 : MathF.PI; p.Does = Deed.Walk; p.For = dice.Range(0, 5); p.Wait = 0;
    }
    /// <summary>like: things of the first town of the same kind; the number of one of them tells picture and sound what it was.</summary>
    void Tell(float x, float y, float z, float size, Monster by, int[] like) { if (like is { Length: > 0 } && Told.Count < 64) Told.Add(new SimEvent(by.R * Growth.EatMin > Food.Fit((FoodKind)w.Food.Kind[like[0]], size) /* the measure of core/Monster */ ? EventKind.Crush : EventKind.Eat, x, y, z, size, by.Id, like[0])); }
    /// <summary>Of so many streets taken by lot the one nearest to the camera: most life is where one looks.</summary>
    internal static (int Isle, int Street) Nearest(World w, List<(int Isle, int Street)> l, Rng dice, Vector3 eye, int of)
    {
        var best = l[dice.Int(l.Count)]; float D((int Isle, int Street) q) { var o = w.Isles.All[q.Isle]; var s = o.Plan.Streets[q.Street]; float x = o.X + (s.X0 + s.X1) / 2 - eye.X, z = o.Z + (s.Z0 + s.Z1) / 2 - eye.Z; return x * x + z * z; } for (int t = 1; t < of; t++) { var q = l[dice.Int(l.Count)]; if (D(q) < D(best)) best = q; } return best;
    }
    int Within(Isle o, float x, float z, float more) { for (int k = 0; k < o.Blocks.Count; k++) { var b = o.Blocks[k]; if (MathF.Abs(x - b.X) < b.W / 2 + more && MathF.Abs(z - b.Z) < b.D / 2 + more && w.Isles.There(b.Food)) return k; } return -1; }

    public override void _Process(double delta)
    {
        if (Main.Arg("folk") != null && turn == 0 && w?.Isles != null) Proof(); Tick(delta);
    }
    /// <summary>--folk: 15 seconds of it at once, and where everybody is then.</summary>
    void Proof()
    {
        var t = System.Diagnostics.Stopwatch.GetTimestamp(); double worst = 0; int when = 0; blind = true; var hero = w.Monsters.Count > 0 ? w.Monsters[0] : null; float hx = hero?.X ?? 0, hz = hero?.Z ?? 0; bool runs = hero != null && Main.Arg("folk") == "run"; int ate = 0;   /* nothing handed to the card: 900 pictures of it at once would fill the engine's queue */ for (int i = 0; i < 900; i++) { long a = System.Diagnostics.Stopwatch.GetTimestamp(); if (runs) { float t0 = i / 60f * 9; hero.X = hx + MathF.Sin(hero.Yaw) * t0; hero.Z = hz + MathF.Cos(hero.Yaw) * t0; hero.Y = w.Island.HeightAt(hero.X, hero.Z); } Tick(1 / 60.0); ate += Told.Count; Told.Clear(); double q = System.Diagnostics.Stopwatch.GetElapsedTime(a).TotalMilliseconds; if (q > worst) { worst = q; when = i; } } double ms = System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMilliseconds / 900; blind = false; if (runs) { hero.X = hx; hero.Z = hz; hero.Y = w.Island.HeightAt(hx, hz); } int wet = 0, wall = 0; var does = new SortedDictionary<string, int>(); foreach (var p in all) if (p.There) { var o = w.Isles.All[p.Isle]; if (o.Inland(p.X - o.X, p.Z - o.Z) < 0) wet++; if (Within(o, p.X, p.Z, 0) >= 0) wall++; does[p.Does.ToString()] = does.GetValueOrDefault(p.Does.ToString()) + 1; }
        GD.Print($"SHOT folk {Count}: {string.Join(", ", does)}; {wet} in the sea, {wall} in houses; {cars.Count} cars, {cars.Lost()} off the street; {ate} caught; {ms:F3} ms a picture, worst {worst:F2} in picture {when}");
    }
    void Tick(double delta)
    {
        if (w?.Isles == null || GetViewport().GetCamera3D() is not { } cam) return; var eye = cam.GlobalPosition; float dt = MathF.Min(0.1f, (float)delta); if (Count == 0) came = turn; bool first = turn - came < 12; if ((look -= dt) <= 0) { look = 0.5f; Look(eye); } if (near.Count == 0 && Count == 0) { Visible = false; return; }
        Visible = true; int most = (int)(Math.Min(Most, near.Count * 25) * Math.Min(1, Quality.Now.Things)), fresh = first ? 60 : 12; turn++; Count = 0; cars.Step(cam, streets, Reach, first, dt, (x, y, z, size, m) => Tell(x, y, z, size, m, w.Crowd?.CarFood)); foreach (var h in herds) h.Begin(cam, Quality.Now.Things, Quality.ShadowReach); for (int i = 0; i < Most; i++)
        {
            ref One p = ref all[i]; if (!p.There) { if ((p.Wait -= dt) > 0 || near.Count == 0 || i >= most || fresh-- <= 0) continue; Put(ref p, eye, first); if (!p.There) continue; }
            float ex = p.X - eye.X, ez = p.Z - eye.Z; var o = w.Isles.All[p.Isle]; if (ex * ex + ez * ez > Reach * Reach || !w.Isles.There(o.Food)) { p.There = false; continue; }
            Monster of = null; float how = 1e9f; foreach (var m in w.Monsters) { if (!m.Alive || m.R < 1) continue; float mx = p.X - m.X, mz = p.Z - m.Z, d = MathF.Sqrt(mx * mx + mz * mz), k = d / m.R; if (k < how) { how = k; of = m; } }
            if (of != null && how < 0.8f && of.Y < p.Y + of.R) { p.There = false; p.Wait = 15; Tell(p.X, p.Y, p.Z, 0.5f, of, w.Crowd?.PersonFood); continue; }
            float speed; var does = p.Does; bool afraid = of != null && how * of.R < 9 * of.R + 25; if (afraid)
            {
                does = i % 3 == 0 ? Deed.Panic : Deed.Run; speed = 5.4f * p.Pace; float away = MathF.Atan2(p.X - of.X, p.Z - of.Z) + 0.7f * MathF.Sin(i * 2.4f); if (o.Inland(p.X + MathF.Sin(p.Yaw) * 6 - o.X, p.Z + MathF.Cos(p.Yaw) * 6 - o.Z) < 7) { float shore = MathF.Atan2(p.X - o.X, p.Z - o.Z) + (i % 2 == 0 ? 1 : -1) * MathF.PI / 2; away = shore; if (o.Inland(p.X - o.X, p.Z - o.Z) < 4) { does = Deed.Cower; speed = 0; } }
                if (speed > 0) p.Yaw += Num.AngDiff(p.Yaw, away) * MathF.Min(1, 3 * dt);
            }
            else if (of != null && how * of.R < 24 * of.R + 60 && i % 5 != 0) { does = (i % 7) switch { 0 or 1 => Deed.Film, 2 => Deed.Point, _ => Deed.Stare }; speed = 0; p.Yaw += Num.AngDiff(p.Yaw, MathF.Atan2(of.X - p.X, of.Z - p.Z)) * MathF.Min(1, 4 * dt); }
            else { does = Deed.Walk; speed = 1.4f * p.Pace; }
            if (does != p.Does) { p.Does = does; p.For = 0; } p.For += dt; if (speed > 0)
            {
                float nx = p.X + MathF.Sin(p.Yaw) * speed * dt, nz = p.Z + MathF.Cos(p.Yaw) * speed * dt; if ((turn + i) % (afraid ? 4 : 8) == 0)
                {   // a house or, for walkers, the beach ahead: round it
                    float step = afraid ? 3 : 1.5f, fx = p.X + MathF.Sin(p.Yaw) * step, fz = p.Z + MathF.Cos(p.Yaw) * step; int wall = Within(o, fx, fz, 0.5f); if (wall >= 0) { var b = o.Blocks[wall]; bool alongX = MathF.Abs(p.Z - b.Z) - b.D / 2 > MathF.Abs(p.X - b.X) - b.W / 2; p.Yaw = alongX ? MathF.Sin(p.Yaw) >= 0 ? MathF.PI / 2 : -MathF.PI / 2 : MathF.Cos(p.Yaw) >= 0 ? 0 : MathF.PI; }
                    else if (!afraid && (o.Inland(fx - o.X, fz - o.Z) < 7 || p.For > 14)) { p.Yaw += MathF.PI / 2 * (1 + i % 2); p.For = 0; }
                    if (wall >= 0 && Within(o, nx, nz, 0.4f) is >= 0 and var at0) { var b = o.Blocks[at0]; float inX = b.W / 2 + 0.4f - MathF.Abs(nx - b.X), inZ = b.D / 2 + 0.4f - MathF.Abs(nz - b.Z); if (inX < inZ) nx += nx > b.X ? inX : -inX; else nz += nz > b.Z ? inZ : -inZ; }   // slides along the wall
                    p.Y = w.Island.HeightAt(nx, nz);
                }
                p.X = nx; p.Z = nz; p.Phase += speed * dt / (afraid ? 2.5f : 1.05f);
            }
            Count++; int who = PeopleSet.Of(i), g = PeopleSet.Group(who); var h = herds[g]; float own = i * 0.6180339f % 1, at = speed > 0 ? p.Phase : p.For * 0.22f + own; Surfaces.Put(h.One, 0, p.Yaw, 1, p.X, p.Y + 0.02f, p.Z); h.One[12] = (int)p.Does + Math.Clamp(at - MathF.Floor(at), 0, 0.9995f); h.One[13] = who; h.One[14] = 1; h.One[15] = own; h.Put(i, 1);
        }
        if (!blind) foreach (var h in herds) h.End();
    }
}
