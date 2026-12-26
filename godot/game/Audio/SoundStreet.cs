using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Deepmaw.Core.Sound;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>What came to the port after the first recordings: the things of a street that break, topple and land; crushed and burning cars; prey cut off at the lips and its way down the throat; getting up; water that runs off; storeys and slabs that strike; breath and weight of one that stands; FERROX's stamping; the tail that a blow leaves in ground and air. The recordings: tools/port/sound/street.py.</summary>
public partial class SoundView
{
    readonly Cue[] thing = new Cue[7]; Cue landPole, landHeavy, bush, carFlat, carBurst, lips, throat, pour, slab, floor, breathe, pump, weigh, stamp, rise, riseIron, tail;
    static readonly string[] Stuffs = { "wood", "iron", "pole", "glass", "cloth", "pot", "bikes" };
    void Street(SoundBank b)
    {
        for (int i = 0; i < Stuffs.Length; i++) thing[i] = b.Breaks("thing." + Stuffs[i], 0.3f, 0.09f, 0.7f, glass: Stuffs[i] == "glass", carry: 1.3f, pri: 2.4f); landPole = b.Breaks("land.pole", 0.4f, 0.15f, 0.8f, carry: 1.5f, pri: 2.6f); landHeavy = b.Breaks("land.heavy", 0.5f, 0.2f, 0.9f, carry: 1.6f, pri: 2.8f); bush = b.Cue("bush", pri: 1.6f, carry: 1.1f, gap: 0.12f); carFlat = b.Cue("car.flat", pri: 3.6f, carry: 1.6f, gap: 0.15f, mood: 0.03f); carBurst = b.Cue("car.burst", pri: 6, carry: 2.6f, gap: 0.18f, mood: 0.08f); carBurst.Tires = true;
        lips = b.Cue("lips", pri: 5, carry: 1.4f, gap: 0.12f); throat = b.Cue("throat", pri: 5, carry: 1.4f, gap: 0.6f); pour = b.Cue("pour", pri: 3, carry: 1.5f, gap: 0.35f); slab = b.Breaks("slab", 0.7f, 0.14f, 0.9f, carry: 1.9f, pri: 3.4f); floor = b.Breaks("floor", 0.9f, 0.12f, 0.55f, big: true, carry: 2.4f, pri: 4.2f);
        breathe = b.Cue("breathe", pri: 1.4f, carry: 1.2f, gap: 0.3f); pump = b.Cue("pump", pri: 1.4f, carry: 1.2f, gap: 0.3f); weigh = b.Cue("weight", pri: 1.2f, carry: 1.2f, gap: 0.4f); stamp = b.Cue("stamp", pri: 2.6f, carry: 2.2f, gap: 0.1f); rise = b.Cue("rise", pri: 4, carry: 1.7f, gap: 0.4f); riseIron = b.Cue("riseferrox", pri: 4, carry: 1.7f, gap: 0.4f, levelsOf: "rise"); tail = b.Cue("tail", pri: 1.5f, carry: 2.4f, gap: 0.22f);
        lips.Heavy = throat.Heavy = pour.Heavy = 0.3f; foreach (var c in new[] { crunch, gulp, splash, bigsplash, bones, crumble, impact, topple, debris, bite, chomp, wade, boom, explode, whirl, dash }) c.Heavy = MathF.Max(c.Heavy, 0.4f);
        foreach (var (c, k) in new[] { (quake, 1f), (down, 0.9f), (thud, 0.55f), (hit, 0.4f), (collapse, 1), (crumble, 0.45f), (topple, 0.75f), (impact, 0.35f), (explode, 0.8f), (blast, 1), (boom, 0.5f), (bigsplash, 0.5f), (nuke, 1), (slab, 0.6f), (floor, 0.3f), (carBurst, 0.6f), (debris, 0.3f), (splash, 0.25f) }) c.Tail = k; foreach (var c in step) c.Tail = 0.22f;
    }
    /// <summary>What ground and air keep of a blow: longer and lower with size. One for many blows, or it would be a drone.</summary>
    float tailed;
    void Tails(Cue of, Vector3 at, float r, float g, float big, float delay)
    {
        float keep = of.Tail * (g < 1 ? MathF.Pow(g, 0.6f) : g);   /* the echo of a blow far away loses less than the blow: what is left of it is mostly echo */
        if (of.Tail <= 0 || big < 0.3f || tail == null || Around.Space || Around.Under || now - tail.Last < tail.Gap && keep < 1.5f * tailed || keep < 0.05f) return; if (tail.Pick(big, out float speed) is not { } t) return; tail.Last = now; tailed = keep;
        Send(new Later { Cue = tail, At = at, When = now + delay + 0.03f, Db = tail.LevelAt(big) - t.M + Mathf.LinearToDb(keep), Speed = speed, Take = t, Kin = Kin.Body, Score = tail.Pri * keep, On = true, Bus = "Mid" }, delay + 0.03f);
    }

    // ------------------------------------------------------------------ things of the street
    Dictionary<(float, float), int> places; readonly List<(int Thing, float Until)> jets = new();
    int ThingAt(float x, float z)
    {
        if (world?.Furniture is not { } f) return -1; if (places == null || places.Count == 0 && f.All.Count > 0) { places = new(f.All.Count); for (int i = 0; i < f.All.Count; i++) places[(f.All[i].X, f.All[i].Z)] = i; } return places.TryGetValue((x, z), out int at) ? at : -1;
    }
    static int Made(Thing t) => t switch { Thing.Bench or Thing.Table or Thing.Kiosk or Thing.Fence or Thing.Boards or Thing.Stall or Thing.Cart or Thing.Board => 0, Thing.Bin or Thing.Hydrant or Thing.Letterbox or Thing.PowerBox or Thing.NewsBox or Thing.Bollard or Thing.Dumpster or Thing.HandCart => 1, Thing.Signal or Thing.Sign or Thing.Meter or Thing.Barrier or Thing.StreetName or Thing.BusStop => 2, Thing.Shelter or Thing.Vending or Thing.Phone => 3, Thing.Parasol or Thing.Towel or Thing.Net or Thing.Cone or Thing.Bag or Thing.Boxes => 4, Thing.Planter or Thing.Column => 5, Thing.Rack or Thing.Scooter or Thing.Trolley => 6, _ => 1 };
    /// <summary>True: it was a thing of the street, or a car a body ran down, and is heard as that.</summary>
    bool Trodden(in SimEvent e, Vector3 at, float r)
    {
        if (e.Target >= 0) return false; float mine = hero?.R ?? 1; int i = ThingAt(e.X, e.Z);
        if (i < 0) { if (e.Size < 2) return false; Play(carFlat, at, mine); CarCrash(at); if (GD.Randf() < 0.25f) CarAlarm(at); return true; }
        var q = world.Furniture.All[i]; ref var f = ref world.Furniture.Fates[i]; if (q.What == Thing.Covered) { Play(carFlat, at, mine, 0.8f); return true; }
        float v = f.Flat ? 0.8f : 0.55f + 0.03f * MathF.Min(15, f.Speed); if (q.What is Thing.Towel or Thing.Net or Thing.Cone or Thing.Bag) v *= 0.5f; Play(thing[Made(q.What)], at, mine, v); if (q.What is Thing.Signal or Thing.PowerBox) Play(zap, at, 1, 0.7f); if (q.What == Thing.Hydrant) jets.Add((i, now + 45));
        if (!f.Flat && q.What is Thing.Signal or Thing.Sign or Thing.Shelter or Thing.Kiosk or Thing.Boards or Thing.Phone or Thing.Column or Thing.Vending or Thing.StreetName or Thing.BusStop) { float falls = 0.62f * MathF.Sqrt(Furniture.Tall(q.What) / 3) / (0.6f + 0.09f * f.Speed); After(q.What is Thing.Signal or Thing.Sign or Thing.StreetName or Thing.BusStop ? landPole : landHeavy, at + 0.6f * Furniture.Tall(q.What) * new Vector3(MathF.Sin(f.Yaw), 0, MathF.Cos(f.Yaw)), mine, falls, 0.85f); }
        return true;
    }
    static bool Bush(FoodKind k, float size) => k == FoodKind.Tree && size < 1;

    // ------------------------------------------------------------------ fire and water that go on for a while
    readonly List<(Vector3 At, float Until, float Size)> burningAt = new();
    void Lasting()
    {
        float mine = hero?.R ?? 1, big = Hearing.Of(mine); for (int i = jets.Count - 1; i >= 0; i--) if (now > jets[i].Until) jets.RemoveAt(i); for (int i = burningAt.Count - 1; i >= 0; i--) if (now > burningAt[i].Until) burningAt.RemoveAt(i); if (Around.Under) return;
        int a = -1; float da = 1e9f; for (int i = 0; i < jets.Count; i++) { var q = world.Furniture.All[jets[i].Thing]; float d = ear.DistanceSquaredTo(new Vector3(q.X, q.Y + 1, q.Z)); if (d < da) { da = d; a = i; } }
        if (a >= 0) { var q = world.Furniture.All[jets[a].Thing]; Hold("fountain", jets[a].Thing, -29 - 14 * big - 0.2f * MathF.Max(0, 15 - (jets[a].Until - now)), new Vector3(q.X, q.Y + 1, q.Z), 1.3f, 1, "Near", mine); }
        for (int k = 0, last = -1; k < 2; k++) { int b = -1; float db = 1e9f; for (int i = 0; i < burningAt.Count; i++) { if (i == last) continue; float d = ear.DistanceSquaredTo(burningAt[i].At); if (d < db) { db = d; b = i; } } if (b < 0) break; last = b; var f = burningAt[b]; Hold("blaze", (int)(f.At.X * 7 + f.At.Z * 31), -25 - 9 * big + 2 * MathF.Min(2, f.Size / 3) - MathF.Max(0, 5 - (f.Until - now)) * 2, f.At, 1.5f, Mathf.Lerp(1.15f, 0.8f, big), "Near", mine); }
    }
    void Ablaze(Vector3 at, float seconds, float size) { if (at.DistanceTo(ear) > 9 * arm + 60) return; foreach (var q in burningAt) if (q.At.DistanceSquaredTo(at) < 9) return; if (burningAt.Count >= 16) burningAt.RemoveAt(0); burningAt.Add((at, now + seconds, size)); Burns(at); }

    // ------------------------------------------------------------------ swallowing
    static readonly float[] AtLips = { 0.55f, 0.65f, 0.75f, 0.85f }, FromFists = { 0.775f, 0.825f, 0.875f, 0.925f }, InHand = { 0.50f, 0.60f, 0.70f, 0.80f };
    /// <summary>Every push past the lips (core/Body/Mover.Swallow.cs, Mover.Meals.cs), then the whole of it down the throat.</summary>
    void Swallowing(Monster m, Fighter f, float was, float u)
    {
        if (f.Finish == Finish.Harvest || m.Species == Species.Ferrox) return; var at = f.Finish == Finish.Smash ? FromFists : m.Species == Species.Gormaul ? InHand : AtLips; var mouth = V(m) + new Vector3(0, 0.6f * m.R, 0);
        for (int k = 0; k < at.Length; k++) if (was < at[k] && u >= at[k]) Play(lips, mouth, m.R, 0.7f + 0.1f * k); if (was < at[2] + 0.04f && u >= at[2] + 0.04f) Play(throat, mouth, m.R);
    }

    // ------------------------------------------------------------------ houses that come down
    readonly Dictionary<Fall, int> storeys = new();
    /// <summary>While a mass sinks into itself its storeys go one after the other, faster and faster.</summary>
    void Sinking(Fall f)
    {
        if (f.Only || f.Tall < 6 || f.Time < f.Hold) return; float gone = f.Straight || f.Sinks ? f.Drop : 0.35f * f.Tall * f.Angle; int n = (int)(gone / 3.1f); storeys.TryGetValue(f, out int had); if (n <= had) return; storeys[f] = n; float r = 1.5f + 0.45f * MathF.Sqrt(f.Rooms.Length); Play(floor, new Vector3(f.MidX, f.Ground + 2, f.MidZ), r, Math.Clamp(0.5f + 0.08f * n, 0.5f, 1));
    }
    /// <summary>A part that was knocked off, or the lumps of a large mass, strike the ground.</summary>
    void Strikes(Fall f)
    {
        storeys.Remove(f); var at = new Vector3(f.MidX, f.Ground, f.MidZ); int n = f.Rooms.Length; if (f.Only || n < 10 || PlayingOf(Kin.Breaking) >= Places.ForBreaking) { Play(slab, at, 0.8f + 0.55f * MathF.Sqrt(n), Math.Clamp(0.35f + 0.05f * n, 0.35f, 0.9f)); return; }
        var l = f.Lumps; for (int i = 0; i < Math.Min(2, l.Length); i++) { var q = l[i * l.Length / Math.Min(2, l.Length)]; After(slab, new Vector3(q.Rest.X, q.Rest.Y, q.Rest.Z), 0.8f + 0.55f * MathF.Sqrt(q.Rooms.Length), 0.12f + 0.22f * i + 0.15f * GD.Randf(), 0.75f); }
    }

    // ------------------------------------------------------------------ one that stands
    readonly float[] stands = new float[64], puff = new float[64], shift = new float[64], effort = new float[64], wetDeep = new float[64];
    /// <summary>Breath and weight of whoever stands still near by (the picture: core/Body/Mover.Stand.cs): slower with size, quicker after a run. And the water that leaves a body, once for every third of it that comes out, as the picture has it (Fx/FxWet.cs).</summary>
    void Bodies(float dt)
    {
        if (Around.Space) return; foreach (var q in world.Monsters)
        {
            if (!q.Alive) continue; var m = Seen(q); int i = m.Id & 63; float r = MathF.Max(0.05f, m.R), d = MathF.Min(2.4f, m.Depth / r), fast = Num.Clamp01(MathF.Sqrt(m.Vx * m.Vx + m.Vz * m.Vz) / MathF.Max(0.05f, Growth.Speed(r))); wetDeep[i] = MathF.Max(wetDeep[i], d); if (wetDeep[i] - d > 0.35f) { if (!Around.Under) Play(pour, V(m), r, Math.Clamp(0.45f + 0.5f * (wetDeep[i] - d), 0.5f, 1)); wetDeep[i] = d; }
            effort[i] = Num.Lerp(effort[i], m.In.Run ? fast : 0, 1 - MathF.Exp(-dt / (m.In.Run ? 3 : 6))); var f = world.Fights?[q.Id]; bool calm = fast < 0.08f && !m.Air && !m.Carried && !(m.Downed > 0) && d < 1 && (f == null || f.Attack == Attack.None && !f.Beam.Lit && f.Charge < 0); stands[i] = calm ? stands[i] + dt : 0; if (!calm) { puff[i] = 0.5f; shift[i] = 1.6f; continue; }
            if (HeardAt(V(m), 1.2f, r).Gain < 0.05f) continue; float big = Hearing.Of(r), slow = Mathf.Lerp(2.4f, 7.5f, big) * (1 - 0.45f * effort[i]);
            if ((puff[i] -= dt) <= 0) { puff[i] = slow; Play(m.Species == Species.Ferrox ? pump : breathe, V(m) + new Vector3(0, 0.7f * r, 0), r, 0.75f + 0.5f * effort[i]); } if ((shift[i] -= dt) <= 0) { shift[i] = Mathf.Lerp(2.6f, 5, big) + 2 * GD.Randf(); Play(weigh, new Vector3(m.X, m.Y, m.Z), r); }
        }
    }
}
