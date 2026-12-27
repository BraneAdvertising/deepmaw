using System;
using System.Collections.Generic;
using Making;

namespace Deepmaw.Core.Modes;
using Body = Making.Body; using Thing = Making.Thing;

/// <summary>What a thing did to a monster.</summary>
public enum Effect : byte { Crush, Trip, Slide, Hold, Fire, Shock, Lure, Draw, Block, /* by an animal */ Bite, /* it ate something bad */ Sick, /* frightened, blown about, held in arms: by a thing that was told to (Deeds) */ Scare, Push, /* it stops and looks at one that dances */ Watch }
/// <summary>One of them, for the screen, the sound and the table: when, which hunter, by what thing, how strong (after getting used to it).</summary>
public readonly record struct Felt(float At, int Who, Effect What, string Word, float Power);
public enum Refused : byte { None, Word, Size, Charge, Place, Far }

/// <summary>SURVIVAL WITH A MAKER: a person names a thing and it stands there (docs/TOOLKIT.md). What it does to a monster follows from its weight, hardness, food, fire, current, slip and glue alone.
/// A monster has nerve: what strikes, trips, burns or shocks it wears that down, the less the more often it has met the same. Without nerve it runs back into the sea; held fast long enough while it is weak it is caught. Either ends the night, as the helicopter does.</summary>
public sealed partial class Maker : ISystem, IGround, ICover, IScene
{
    /// <summary>The newest thing has not had its moment yet, or it is just being told (Moment.cs).</summary>
    public bool Busy => last1 is { Waits: true, Body.Gone: false } || World.Time - LineAt < 2.2f;
    public const float Largest = Making.Limits.Phrase * Making.Limits.Metre, /* metres from corner to corner, what one phrase may cost (Making.Limits) */ Full = 100, Refill = 4.1f, Reach = 30, High = 14, /* metres a second at which something falling hurts */ Falls = 3.5f, Caught = 9, Weak = 0.55f;
    public readonly Survival Game; public readonly World World; public readonly Town Town; public readonly Bodies Things; public readonly List<Felt> Deeds = new(); public readonly List<Made> All = new();
    /// <summary>What was made of the last words, and what was guessed (Phrase.Note).</summary>
    public Phrase Understood; public float Charge = Full; public int Count; public readonly Dictionary<string, int> Used = new(StringComparer.Ordinal);
    /// <summary>A thing as the monsters see it.</summary>
    public sealed class Made { internal float Dented = -9; internal int Dents; /* who made it: the number of a person, -1: a thing did */ public int By = -1; /* all that was typed */ public string Text; /* which thing of the request it is */ public int Nth; public float Beast; /* made by the bare recipe, not by words */ public bool Raw, Twin, Planned; public uint Seed; /* it came apart: its pieces go on */ public bool Broken => Body.Broke; public float Age; public Body Body; public Sense Sense; public string Word; /* a cage: where the monster has struck it from within, in the frame of the cage: X and Z the way, Y how high, 0 to 1 */ public readonly List<V> Bends = new(); /* one blow more: before it first, then round about; only their number has to be told to anybody */ public void Bend() { int n = Bends.Count; float way = 2.4f * n; Bends.Add(new V(MathF.Sin(way), 0.55f + 0.12f * MathF.Sin(1.7f * n), MathF.Cos(way))); } public float Heat, /* seconds it burns on */ Burn, Shocks, Eaten; public float Told = -99; internal float chewed; internal int cut, calls; internal int gave; public Scene_ Act; public float ActFor; internal float ActLong; internal Mood On; public Monster OnWhom => On?.Hunter.M; public bool Waits; internal bool Seen_; public float Close; internal float Torn, shook = -9, bites, warm, jolt = -9, slid = -9, glued, sated, told = -99; /* a machine that has had water in it */ public bool Dead, Over; /* seconds since a person threw it */ public float Thrown; }
    /// <summary>What goes on in one of them.</summary>
    public sealed class Mood { public Survival.Hunter Hunter; public float Nerve = 1, Stuck, Slid, Barred, Bash, Struck, Gaze; public bool Off, Trapped; public float Leaves; internal readonly float[] knows = new float[16]; internal readonly Dictionary<string, float> words = new(StringComparer.Ordinal); internal Made at, show, cage, about; internal float blind, flee, /* in a cage: since its last blow against the bars, and to which side */ rattle, side = 1; internal V from; internal float sat, shock, burnt, tripped; }
    public readonly List<Mood> Moods = new(); readonly ICover cover; readonly List<(string Word, float At)> last = new(); readonly Combat.Brawl fight;

    public Maker(World w, Setup s)
    {
        Making.Words.Fill(); World = w; Town = w.Town; cover = w.Town; Things = new Bodies(this); Doings = new Doings(Things, this, this); w.Fights = fight = new Combat.Brawl { Open = false }; Game = new Survival(w, s, this) { Maker = this }; foreach (var h in Game.Hunters) { fight.Enter(h.M, Skill.Of(Level.Normal), true); Moods.Add(new Mood { Hunter = h, Off = s.Peace }); } w.Systems.Add(fight); w.Systems.Add(this);
    }

    // ---------------------------------------------------------------- making
    /// <summary>The seed of the next thing: what one sees before it is made is what one gets.</summary>
    public uint Seed => World.Setup.Seed * 31 + (uint)Count;
    /// <summary>What was typed, as a thing. Who says glue, honey or oil here means it on the ground, not in its pot.</summary>
    public static Phrase Meant(string text) { string q = text.Trim().ToLowerInvariant(); int cut = q.LastIndexOf(' '); return Phrase.Of(q.Length > 0 && Recipes.Knows(q[(cut + 1)..] + " puddle") ? q + " puddle" : text); }
    /// <summary>What a thing costs: the more it weighs and the stronger what it does; the same word again within a minute and a half costs two thirds more each time.</summary>
    public float Price(Thing t, string word, Person by = null) { var s = Sense.Of(t); float p = 5 + 3.4f * MathF.Cbrt(t.Weight) + 1.5f * t.Size.Length + 9 * s.Fire + 14 * s.Current + 13 * s.Slip + 21 * s.Stick + 12 * s.Loud + (s.Food > 0.3f && !s.Lives ? 5 : 0) + (s.Hard > 0.5f && t.Size.X * t.Size.Y > 4 && !s.Lives ? 9 : 0) + 3 * s.Bright + (s.Fierce ? 8 : 0) + 12 * MathF.Max(0, s.Danger) + 6 * MathF.Max(0, s.Might) + 5 * MathF.Max(0, s.Pace) + 10 * s.Poison + (s.Flies ? 5 : 0) + Making.Aura.Price(t) + 11 * MathF.Min(2, t.Deeds?.Count ?? 0) /* what does something for one */; int again = 0; foreach (var (q, at) in Said(by)) if (q == word && World.Time - at < 90) again++; return p * MathF.Pow(1.67f, again); }
    /// <summary>Everything that a request asks for (Plan.cs); some milliseconds for each thing.</summary>
    public Plan Planned(string text, Person by = null) => Plan.Of(text, SeedOf(by), Moods.Count > 0 ? Moods[0].Hunter.M.R : 2.2f);
    /// <summary>A whole request: the first thing, a third for every other; never more than nearly all there is.</summary>
    public float Price(Plan p, Person by = null) { float sum = 0; for (int i = 0; i < p.Seats.Count; i++) sum += (i == 0 ? 1 : 0.22f) * MathF.Min(70, Price(p.Seats[i].Thing, p.Seats[i].Said.Recipe, by)); return MathF.Min(sum + (p.Rope != null ? 6 : 0), 90); }
    /// <summary>Makes a thing with its foot at a place, if there is charge for it and it is near enough to the person.</summary>
    public Refused Make(Person by, string text, float x, float y, float z, float yaw, out Made made, Plan ready = null)
    {
        made = null; uint seed = SeedOf(by); float beast = Moods.Count > 0 ? Moods[0].Hunter.M.R : 2.2f; var plan = ready?.Thing != null && ready.Seed == seed ? ready : Planned(text, by); /* the one that was shown before is the one that comes: worked out beside the picture */ Understood = plan.First; string word = Understood?.Recipe; /* another colour is not another idea */ if (word == null || plan.Thing == null) return Refused.Word; var t = plan.Thing; if (t.Size.Length > (plan.Over ? 14.5f : Largest)) return Refused.Size; if (plan.Over) foreach (var q in Moods) { var a = q.Hunter.M; if (!q.Off && a.Alive && (a.X - by.X) * (a.X - by.X) + (a.Z - by.Z) * (a.Z - by.Z) < Reach * Reach) { x = a.X + 0.35f * a.Vx; z = a.Z + 0.35f * a.Vz; y = a.Y + Growth.ModelHeight * a.R + 1.5f; break; } } if (plan.High > 0) y = MathF.Max(y, World.Island.HeightAt(x, z) + plan.High); float price = Price(plan, by), purse = ChargeOf(by), small = 1; if (price > purse) { /* never a refusal for the price: it comes smaller; the first wish always comes */ small = MathF.Max(0.4f, purse / price); if (purse < 0.3f * price && Of(by).Made > 0) return Refused.Charge; price = MathF.Min(price * small, purse); } float dx = x - by.X, dz = z - by.Z; if (dx * dx + dz * dz > Reach * Reach) return Refused.Far; float g = Floor(x, y + 0.5f, z); y = MathF.Max(g, MathF.Min(y, World.Island.HeightAt(x, z) + High)); if (g > by.Y + High) return Refused.Far; if (cover.Solid(x, y + 0.3f, z) || World.Island.HeightAt(x, z) < 0.2f) { /* no room just there: the nearest free spot on the way back to her */ bool free = false; for (int i = 1; i < 28 && !free; i++) { float back = 0.12f * ((i + 3) / 4), side = ((i & 3) - 1.5f) * 1.4f, wx = x + (by.X - x) * back, wz = z + (by.Z - z) * back; wx += side * MathF.Cos(yaw); wz -= side * MathF.Sin(yaw); if (cover.Solid(wx, by.Y + 1, wz) || World.Island.HeightAt(wx, wz) < 0.3f || (wx - by.X) * (wx - by.X) + (wz - by.Z) * (wz - by.Z) < 1.5f) continue; free = true; x = wx; z = wz; y = MathF.Max(Floor(x, by.Y + 0.5f, z), MathF.Min(y, by.Y + 2)); } if (!free) return Refused.Place; }
        Charges(by, ChargeOf(by) - price); if (Game.Follows) { Asks?.Invoke(by, text, new V(x, y, z), yaw); return Refused.None; } Count++; Used[word] = Used.GetValueOrDefault(word) + 1; var said = Said(by); said.Add((word, World.Time)); if (said.Count > 24) said.RemoveAt(0); float sy = MathF.Sin(yaw), cy = MathF.Cos(yaw); var set = new Making.Body[plan.Seats.Count]; for (int i = 0; i < set.Length; i++)
        {
            var s = plan.Seats[i]; float sx = x + s.At.X * cy + s.At.Z * sy, sz = z - s.At.X * sy + s.At.Z * cy, up = y + s.At.Y; if (s.In < 0 && i > 0) { if (cover.Solid(sx, y + 0.3f, sz) || World.Island.HeightAt(sx, sz) < 0.2f) { sx = x + 0.3f * (sx - x); sz = z + 0.3f * (sz - z); } up = MathF.Max(up, Floor(sx, y + 0.5f, sz)); }
            var b = set[i] = Things.Put(s.Thing, new V(sx, up + 0.02f, sz), yaw + s.Turn); if (s.Place >= 0) Doings.Board(b, set[s.In], s.Place); else if (s.In >= 0) Seat(b, set[s.In], s.At, s.Turn); if (s.Behind >= 0) Doings.Of(b).Behind = set[s.Behind]; var m = Take(b, s.Said.Recipe); m.Age = s.Said.Age; m.By = by.No; m.Text = text; m.Nth = i; m.Beast = beast; m.Planned = true; m.Seed = plan.Seed; if (small < 0.97f) { b.Grow(small); if (i == 0) Tells($"Only charge for a small {m.Word}"); } if (i == 0) { made = m; m.Over = plan.Over; }
        }
        if (set.Length == 1 && t.Weight <= Making.Nature.Hands && !made.Sense.Low && !made.Sense.Lives && (!made.Sense.Flies || Doings.Of(set[0]).Nature.Worn) && (Doings.Riding(by.No) is { } on0 ? !on0.Steers : dx * dx + dz * dz < 1.7f * 1.7f && !by.Air) && Doings.Holding(by.No) == null && Doings.Of(set[0]).Nature.Places.Find(static h => h.How == Grasp.Take) is { How: Grasp.Take } grip) { /* a passenger has the hands free: something light comes right into them, it would be left behind on the road */ Doings.Take(by.No, Heavy, set[0], grip); set[0].Held = true; }
        if (plan.Rope != null && set.Length > 1) Bind(set[0], set[1], plan.Rope); Of(by).Made++; Budget(by.No, set); New(made); return Refused.None;
    }
    /// <summary>What may stand here at the same time (Making.Limits): so much for each player, so much for all; when it gets too much, the thing nobody has used for longest goes. Never one that somebody rides, holds, or that is on the monster just now.</summary>
    public readonly Making.Purse Stock = new(); readonly List<long> over = new(); float stocked;
    bool InUse(Making.Body b) { if (b.On != null || b.Held || Doings.Aboard(b) > 0) return true; foreach (var r in Doings.Riders) if (r.On == b) return true; return false; }
    void Stocked() { if (World.Time - stocked < 0.5f) return; stocked = World.Time; foreach (var m in All) if (!m.Body.Piece && InUse(m.Body)) Stock.Use(m.Body.Id, World.Time); }
    void Budget(int by, Making.Body[] set)
    {
        foreach (var m in All) if (!m.Body.Piece && InUse(m.Body)) Stock.Use(m.Body.Id, World.Time); foreach (var b in set) { over.Clear(); Stock.Add(by, b.Id, Making.Limits.Cost(b.Thing), World.Time, over); foreach (long id in over) if (Things.Find((int)id) is { Gone: false } o && !InUse(o) && Array.IndexOf(set, o) < 0) { Tell(Met.Popped, o, null, o.Centre); o.Gone = true; } }
    }
    /// <summary>A place so far ahead that her own body does not hide: aside to the right, where the eye looks past her, or to the left if there is no room.</summary>
    public V Beside(Person by, float ux, float uz, float go) { foreach (float side in Sides) { float x = by.X + ux * go - uz * side, z = by.Z + uz * go + ux * side; if (!cover.Solid(x, by.Y + 1, z) && !cover.Blocks(by.X, by.Y + 1.4f, by.Z, x, by.Y + 1.4f, z) && World.Island.HeightAt(x, z) > 0.3f) return new(x, by.Y, z); } return new(by.X + ux * go, by.Y, by.Z + uz * go); } static readonly float[] Sides = { 2.4f, -2.4f, 1.2f };
    /// <summary>What drives is built for a bump against a wall: four hard ones leave dents, the fifth breaks it. Up to version 12 every car fell to pieces at a brisk walk.</summary>
    bool Bumped(Made m, float speed)
    {
        if (!Doings.Of(m.Body).Nature.Backs) return false; if (speed < 7 || World.Time < m.Dented + 0.7f) return true; m.Dented = World.Time; return ++m.Dents < 5;
    }
    readonly List<(float X, float Z, float Wide)> street = new(); /* cars, trees, lamps and benches about the place that is looked for */
    /// <summary>The nearest place to the one that was meant where the whole thing has room: not in a wall, not in another thing, not on the one who makes it, not half in the sea.</summary>
    public V Room(Person by, V at, Thing t, float yaw)
    {
        float hx = 0.5f * t.Size.X, hz = 0.5f * t.Size.Z, r = MathF.Max(hx, hz), dx = at.X - by.X, dz = at.Z - by.Z, l = MathF.Sqrt(dx * dx + dz * dz); if (l < 0.1f) { dx = MathF.Sin(by.Yaw); dz = MathF.Cos(by.Yaw); l = 1; } dx /= l; dz /= l; float near = hz + 0.9f; if (l < near) at = at with { X = by.X + dx * near, Z = by.Z + dz * near };
        float sy = MathF.Sin(yaw), cy = MathF.Cos(yaw), g0 = World.Island.HeightAt(at.X, at.Z); bool Free(float x, float z)
        {
            float g = World.Island.HeightAt(x, z); for (int i = -1; i <= 1; i++) for (int k = -1; k <= 1; k++) { float px = x + i * hx * cy + k * hz * sy, pz = z - i * hx * sy + k * hz * cy, h = World.Island.HeightAt(px, pz); if (cover.Solid(px, g + 0.5f, pz) || t.Size.Y > 2.5f && cover.Solid(px, g + 2.4f, pz) || g0 > 0.3f && h < 0.1f || MathF.Abs(h - g) > 0.6f + 0.35f * r) return false; }
            foreach (var m in All) if (!m.Body.Gone && !m.Body.Held && m.Body.Weight > 5) { float ox = m.Body.Centre.X - x, oz = m.Body.Centre.Z - z, room = 0.8f * r + MathF.Max(m.Body.Half.X, m.Body.Half.Z); if (ox * ox + oz * oz < room * room) return false; } foreach (var (sx, sz, wide) in street) { float ox = sx - x, oz = sz - z, u = MathF.Max(0, MathF.Abs(ox * cy - oz * sy) - hx), v = MathF.Max(0, MathF.Abs(ox * sy + oz * cy) - hz); if (u * u + v * v < wide * wide) return false; } float bx = by.X - x, bz = by.Z - z; return MathF.Abs(bx * cy - bz * sy) > hx + 0.4f || MathF.Abs(bx * sy + bz * cy) > hz + 0.4f;
        }
        Span<int> found = stackalloc int[96]; int count = World.Food.Near(by.X, by.Z, MathF.Min(40, l + 2 * r + 8), found, 0.1f); street.Clear(); for (int i = 0; i < count; i++) { int f = found[i]; if (!World.Food.Alive[f] || World.Food.Felled[f]) continue; float wide = (FoodKind)World.Food.Kind[f] switch { FoodKind.Car or FoodKind.Police => 1.9f, FoodKind.Truck or FoodKind.Tank => 3.2f, FoodKind.Tree => 0.6f, FoodKind.Lamp => 0.3f, FoodKind.Bench => 0.9f, FoodKind.Rock => World.Food.Size[f], _ => 0 }; if (wide > 0) street.Add((World.Food.X[f], World.Food.Z[f], wide)); } /* and the cars at the kerb that belong to the match */ foreach (var s in Game.Spots) if (s.Kind is SpotKind.Car or SpotKind.RescueCar && MathF.Abs(s.X - by.X) + MathF.Abs(s.Z - by.Z) < 60) street.Add((s.X, s.Z, 1.9f));
        /* nothing between it and the eyes: behind a parked car nobody finds what was made */ bool Seen(float x, float z) { float ex = x - by.X, ez = z - by.Z, e = ex * ex + ez * ez; foreach (var (sx, sz, wide) in street) { if (wide < 0.8f) continue; float k = ((sx - by.X) * ex + (sz - by.Z) * ez) / e; if (k <= 0) continue; /* beside or behind the one who looks */ k = MathF.Min(1, k); float px = sx - by.X, pz = sz - by.Z, touch = MathF.Sqrt(px * px + pz * pz) - 0.1f; float w = MathF.Min(wide, 0.8f * touch), ox = by.X + k * ex - sx, oz = by.Z + k * ez - sz; if (ox * ox + oz * oz < w * w) return false; } return !cover.Blocks(by.X, by.Y + 1.6f, by.Z, x, World.Island.HeightAt(x, z) + 0.5f * t.Size.Y, z); }
        float want = MathF.Max(l, near); if (Free(at.X, at.Z) && Seen(at.X, at.Z)) return at; V best = at; float least = 1e9f;
        for (int seen = 1; seen >= 0 && least > 1e8f; seen--) for (int i = 0; i <= 18; i++) for (int k = 0; k < 9; k++) { /* straight ahead, then to the sides, last behind the back */ float a = (i + 1) / 2 * (i % 2 == 0 ? -1 : 1) * MathF.PI / 10, d = near + k * MathF.Max(0.8f, 0.3f * r), cost = 4 * MathF.Abs(a) + MathF.Abs(d - want); if (cost >= least || d > Reach - 1) continue; float s = MathF.Sin(a), c = MathF.Cos(a), x = by.X + (dx * c - dz * s) * d, z = by.Z + (dx * s + dz * c) * d; if (Free(x, z) && (seen == 0 || Seen(x, z))) { least = cost; best = new(x, Floor(x, by.Y + 0.6f, z), z); } }
        return best;
    }
    /// <summary>Where a thing would appear for somebody who looks from an eye along a way: over the head of a monster one looks at, or before its feet if the thing works on the ground; otherwise where the look meets the ground, a house or a thing; into the sky: up in the air.</summary>
    public V Aimed(Person by, V eye, V way, in Sense s, out Monster at)
    {
        at = null; way = way.Unit; bool low = s.Low; for (float d = 2; d < Reach + 8; d += 0.5f)
        {
            V p = eye + way * d; foreach (var q in Moods) { var m = q.Hunter.M; float dx = p.X - m.X, dz = p.Z - m.Z, r = 0.9f * m.R; if (!m.Alive || dx * dx + dz * dz > r * r || p.Y < m.Y - 0.5f || p.Y > m.Y + 1.15f * Growth.ModelHeight * m.R) continue; at = m; }
            if (at != null) { if (s.Lives || s.Flies) { float ax = at.X - by.X, az = at.Z - by.Z, l0 = MathF.Sqrt(ax * ax + az * az) + 1e-3f, go = MathF.Min(0.45f * l0, 9); V free = Beside(by, ax / l0, az / l0, go); float px = free.X, pz = free.Z; return new(px, Floor(px, by.Y + 1, pz), pz); } /* living things on free ground before the person */ float fall = low ? 0.3f : 0.9f; if (!low) return new(at.X + at.Vx * fall, at.Y + Growth.ModelHeight * at.R + 6, at.Z + at.Vz * fall); float bx = by.X - at.X, bz = by.Z - at.Z, l = MathF.Sqrt(bx * bx + bz * bz) + 1e-3f, on = MathF.Min(MathF.Max(0.5f, l - 1.5f), 0.9f * at.R + 1.8f + 0.3f * at.SpeedNow); return new(at.X + bx / l * on, at.Y, at.Z + bz / l * on); }
            float g = Floor(p.X, p.Y, p.Z); if (p.Y < g + 0.05f) return new(p.X, g, p.Z); if (cover.Solid(p.X, p.Y, p.Z)) { V back = eye + way * (d - 1.5f); return new(back.X, Floor(back.X, back.Y, back.Z), back.Z); } float hx = p.X - by.X, hz = p.Z - by.Z; if (hx * hx + hz * hz > 24 * 24) return p with { Y = way.Y > 0.05f ? p.Y : g };
        }
        V o = eye + way * 16; return o;
    }
    Made Take(Body b, string word) { var s = Sense.Of(b.Thing); if (Of(b).Pulls > 0) s.Stick = 0; /* it holds iron, not hide */ if (b.Piece) s = s with { Current = 0, Loud = 0, Fire = s.Burns ? 0.6f * s.Fire : 0, Lives = false, Fierce = false, Flies = false, Poison = 0, Food = 0 }; b.Grip = s.Slip > 0.3f ? 0.4f : s.Stick > 0.3f ? 1.4f : 1; var m = new Made { Body = b, Sense = s, Word = word, Burn = s.Fire > 0 ? b.Piece ? 6 : 40 : 0, Shocks = MathF.Ceiling(3 * s.Current), Eaten = b.Piece ? World.Time + 1 : 0 }; /* its own splinters are no second blow */ if (Shared && !b.Piece) { foreach (var o in All) if (o.Body.Thing == b.Thing) { m.Text = o.Text; m.Nth = o.Nth; m.Beast = o.Beast; m.Raw = o.Raw; m.Planned = o.Planned; m.Seed = o.Seed; m.Twin = true; } /* a copy */ Came.Add(m); } All.Add(m); return m; }
    Made Of(int id) { foreach (var m in All) if (m.Body.Id == id) return m; return null; }

    // ---------------------------------------------------------------- the world the things lie in, and what the person and the monsters see of it
    public float Floor(float x, float y, float z) { float g = World.Island.HeightAt(x, z), t = Town?.FloorAt(x, z, y, 0) ?? float.NaN; return t > g ? t : g; }
    public void Walls(ref float x, ref float z, float radius, float low, float high) => Town?.Collide(ref x, ref z, radius, low, high);
    /// <summary>For a person: a wall, or a made thing that is higher than one can step.</summary>
    public bool Solid(float x, float y, float z) { if (cover.Solid(x, y, z)) return true; var p = new V(x, y - 0.1f, z); foreach (var m in All) if (!m.Body.Gone && !m.Body.Held /* in the hands of whoever walks here */ && m.Body.Weight > 12 && Within(m.Body, x, z) && !(m.Sense.Climb && m.Body.Top < y + 0.4f)) { m.Body.Nearest(p, out bool inside); if (inside) return true; } return false; }
    /// <summary>A wall of the town alone, without made things.</summary>
    public bool Solid2(float x, float y, float z) => cover.Solid(x, y, z);
    static bool Within(Body b, float x, float z) { V c = b.Centre; return (x - c.X) * (x - c.X) + (z - c.Z) * (z - c.Z) < b.Reach * b.Reach; }
    public bool Blocks(float ax, float ay, float az, float bx, float by, float bz) { if (cover.Blocks(ax, ay, az, bx, by, bz)) return true; V a = new(ax, ay, az), b = new(bx, by, bz); foreach (var m in All) if (!m.Body.Gone && m.Body.Half.X * m.Body.Half.Y > 0.25f && m.Body.Crosses(a, b)) return true; return false; }
    public bool House(float x, float z, float reach, out float hx, out float hz, out float half) => cover.House(x, z, reach, out hx, out hz, out half);
    /// <summary>What a person stands on: the ground, or a thing no higher above the feet than a step; one that can be climbed carries them up.</summary>
    public float Under(Person p, float x, float z)
    {
        float g = World.Island.HeightAt(x, z); foreach (var m in All) if (!m.Body.Gone && m.Body.Weight > 12 && Within(m.Body, x, z) && m.Body.Above(x, z) is var t && t > g && t < p.Y + (m.Sense.Climb ? 1.5f : 0.95f)) g = t; return MathF.Min(g, p.Y + (g > p.Y ? 3.5f * World.Dt * 2 : 0) + (g > p.Y + 0.3f ? 0 : 0.3f));
    }

    // ---------------------------------------------------------------- one step
    public void Step(World w, float dt)
    {
        if (Game.Ending != Ending.None) { Things.Step(dt); Hands(dt); return; } Refills(dt); Doings.Step(dt); Told(); Things.Step(dt); Hands(dt);
        for (int i = 0; i < Things.All.Count; i++) { var b = Things.All[i]; if (b.Piece && !b.Gone && b.Age < 0.03f && Of(b.Id) == null) Take(b, b.Thing.Name); }
        foreach (var k in Things.Knocks) if (Of(k.Id) is { } m && !m.Body.Gone && !m.Sense.Lives && k.Speed > 5 && k.Other < 0 && !(m.Sense.Hard > 0.5f && Of(m.Body).Hollow && k.Speed < 14) /* a steel cage is made to come down */ && !Bumped(m, k.Speed)) Things.Strike(m.Body, k.At, Act.Blow(m.Body.Weight, k.Speed, m.Sense.Hard));
        for (int i = All.Count - 1; i >= 0; i--) { var m = All[i]; if (m.Body.Gone) { Stock.Remove(m.Body.Id); All.RemoveAt(i); continue; } Live(m, dt); } Stocked();
        Moment(dt); Acts(dt); Between(dt); Auras(dt); for (int i = All.Count - 1; i >= 0; i--) if (All[i].Word == "rope") Knot(All[i]); foreach (var q in Moods) Caged(q, dt);
        foreach (var m in All) if (!m.Body.Piece && !m.Body.Gone && !m.Body.Held && Doings.Of(m.Body).After != null) Beast(m, dt); foreach (var q in Moods) if (q.Hunter.M.Alive && !q.Off && !q.Trapped) Meet(q, dt); if (!Game.Setup.Peace && Moods.TrueForAll(static q => q.Off || q.Trapped || !q.Hunter.M.Alive)) Game.Finish();
    }
    /// <summary>Burning, ringing, shining.</summary>
    void Live(Made m, float dt)
    {
        var b = m.Body; m.Thrown -= dt; if (m.Sense.Flies && b.Age > 0.7f && Doings.Aboard(b) == 0 /* with somebody on it, it is them it sees */ && World.Time - m.Told > 9) { m.Told = World.Time; foreach (var q in Moods) Draw(q, m, 0.75f); } if (m.Burn > 0)
        {
            m.Burn -= dt; if (m.Burn <= 0) { if (m.Sense.Burns) { b.Gone = true; return; } m.Sense.Fire = 0; } if ((m.Heat -= dt) <= 0) { m.Heat = 0.5f; foreach (var o in All) if (o != m && o.Burn <= 0 && o.Sense.Burns && !o.Body.Gone && (o.Body.Nearest(b.Centre, out _) - b.Nearest(o.Body.Centre, out _)).Length < 0.5f && false) { } }
        }
        float call = MathF.Max(m.Sense.Loud, 0.6f * m.Sense.Bright); if (call > 0.25f && World.Time - m.Told > 9) { m.Told = World.Time; foreach (var q in Moods) Draw(q, m, call); }
    }
    /// <summary>It looks up and goes to see what is ringing or shining there.</summary>
    void Draw(Mood q, Made m, float call)
    {
        var h = q.Hunter; float d = Dist(h.M, m.Body.Centre); if (q.Off || q.Trapped || d > (Game.Setup.Grows ? 14 + 60 * call : 25 + 110 * call) || !Game.Open) return; float k = Fresh(q, Effect.Draw, m.Word); if (k < 0.3f || h.State == Hunt.Chase && (Dist(h.M, new V(Game.People[h.Prey].X, 0, Game.People[h.Prey].Z)) < 9 + 1.5f * h.M.R || k * call < 0.45f)) return; Knows(q, Effect.Draw, m.Word, 0.9f, 0.45f); Deeds.Add(new(World.Time, h.M.Id, Effect.Draw, m.Word, k * call)); Game.Lure(h, m.Body.Centre.X, m.Body.Centre.Z, 2.5f + 4 * k * call); q.at = null;
    }

    /// <summary>What it is after it has reached (core/Things/Nature.cs moves it): it bites the monster, which turns to it and swallows it in the end; a wild one runs its own maker down.</summary>
    void Beast(Made m, float dt)
    {
        var b = m.Body; var d = Doings.Of(b); m.bites -= dt; if (d.After == Whom.Maker && (d.Nature.Rein & Rein.Tame) == 0) { foreach (var p in Game.People) if (p.Here && !p.Air && (new V(p.X, p.Y, p.Z) - b.At).Length < b.Reach + 0.8f && m.bites <= 0) { m.bites = 2; p.Stamina = 0; p.Winded = 1.6f; } return; }
        if (d.After != Whom.Foe) return; Mood q = null; float far = 1e9f; foreach (var o in Moods) if (!o.Off && !o.Trapped && o.Hunter.M.Alive && Dist(o.Hunter.M, b.At) < far) { far = Dist(o.Hunter.M, b.At); q = o; } if (q == null) return; var a = q.Hunter.M; if (far > 0.7f * a.R + b.Half.Z + 0.9f || a.Downed > 0 || m.bites > 0 || b.Foot > a.Y + 2.3f * a.R) return;
        m.bites = 1.6f; float p0 = Feel(q, Effect.Bite, m, Math.Clamp(0.33f * MathF.Cbrt(b.Weight / 60) * (1 + 0.9f * m.Sense.Danger + 0.5f * m.Sense.Might), 0.05f, 1.1f), 0.2f); World.Emit(EventKind.Blow, b.At.X, b.At.Y + b.Half.Y, b.At.Z, 0.5f, a.Id, a.Id); if (p0 > 0.25f) fight.Stagger(a.Id, 0.4f); if (Game.Open && q.Hunter.State is not Hunt.Lured && Fresh(q, Effect.Lure, m.Word) > 0.35f) Game.Lure(q.Hunter, b.At.X, b.At.Z, 4);
        if ((m.chewed += 1.6f) > 3.4f + 0.004f * b.Weight + 2 * MathF.Max(0, m.Sense.Might) && a.RootedFor <= 0.12f && q.Stuck <= 0 && m.Sense.Food > 0) Eat(q, m); /* it has had enough of that */
    }

    // ---------------------------------------------------------------- a monster and the things
    static float Dist(Monster m, V p) => MathF.Sqrt((m.X - p.X) * (m.X - p.X) + (m.Z - p.Z) * (m.Z - p.Z));
    /// <summary>1 for something new; less the more often it has met this kind of thing and this very word.</summary>
    static float Fresh(Mood q, Effect d, string word) => 1 / (1 + 0.4f * q.knows[(int)d] + 1.3f * q.words.GetValueOrDefault(word));
    static void Knows(Mood q, Effect d, string word, float much, float name = -1) { q.knows[(int)d] += much; q.words[word] = q.words.GetValueOrDefault(word) + (name < 0 ? much : name); }
    /// <summary>It has felt something: how strong, after what it is used to; its nerve goes down by that.</summary>
    float Feel(Mood q, Effect d, Made m, float power, float cost) { float k = Fresh(q, d, m.Word), p = power * k; Knows(q, d, m.Word, MathF.Min(1, power)); q.Nerve -= cost * MathF.Min(1.5f, p); q.Struck = World.Time; Deeds.Add(new(World.Time, q.Hunter.M.Id, d, m.Word, p)); if (p >= 0.15f && World.Time - LineAt > 2 && !m.Body.Piece) Tells(Says(d, m)); return p; }

    void Meet(Mood q, float dt)
    {
        var h = q.Hunter; var a = h.M; float r = 0.62f * a.R, tall = Growth.ModelHeight * a.R, tons = a.Mass; bool down = a.Downed > 0; q.Nerve = MathF.Min(1, q.Nerve + (h.State is Hunt.Chase ? 0.0015f : 0.004f) * dt); for (int i = 0; i < q.knows.Length; i++) q.knows[i] *= 1 - dt / 80; q.shock -= dt; q.burnt -= dt; q.tripped -= dt; q.Slid -= dt; bool barred = false;
        foreach (var m in All)
        {
            var b = m.Body; if (b.Gone || Cages(q, m)) continue; V c = b.Centre; float dx = c.X - a.X, dz = c.Z - a.Z, far = r + b.Reach; bool foot = b.Foot < a.Y + 0.5f * a.R;
            if (!h.Played && b.Rests && !down && MathF.Abs(b.Foot - a.Y) < 0.5f * a.R && (m.Sense.Low && m.Sense.Fire <= 0 || b.Top - a.Y < 0.85f * a.R && m.Sense.Hard > 0.3f) && q.words.GetValueOrDefault(m.Word) > 0.9f) Round(a, dx, dz, b.Reach);
            if (m.Sense.Fire > 0) Heat(q, m, MathF.Sqrt(dx * dx + dz * dz) - r, dt);
            if (dx * dx + dz * dz > far * far || b.Foot > a.Y + tall || b.Top < a.Y - 0.5f) continue; V axis = new(a.X, Math.Clamp(c.Y, a.Y, a.Y + tall), a.Z), near = b.Nearest(axis, out bool inside); float ex = near.X - a.X, ez = near.Z - a.Z, e = MathF.Sqrt(ex * ex + ez * ez); if (e > r && !inside) continue; if (m.Waits && Moments && Game.Open && !m.Over && !(m.Sense.Low && !m.Sense.Lives) && b.Age > 0.45f && !(b.Foot > a.Y + 0.3f * a.R && b.Speed.Y < -Falls && b.Weight > 60 * a.Mass) && q.Stuck <= 0 && q.cage == null && !h.Played) { Meets(q, m, 0); continue; } if (m.ActFor > 0) continue; float t = b.Weight / 1000;
            if (e < 1e-3f) { ex = MathF.Sin(a.Yaw); ez = MathF.Cos(a.Yaw); e = 1e-3f; } else { ex /= e; ez /= e; }
            if (m.Sense.Current > 0 && m.Shocks > 0 && q.shock <= 0) Shock(q, m, m.Sense.Current); else if (m.Sense.Conducts && q.shock <= 0) foreach (var o in All) if (o != m && o.Shocks > 0 && !o.Body.Gone && (o.Body.Nearest(c, out _) - b.Nearest(o.Body.Centre, out _)).Length < 0.25f) { Shock(q, o, 1.25f * o.Sense.Current); break; }
            if (m.Sense.Food > 0 && foot && !down && (!m.Sense.Fierce || (m.chewed += dt) > 1.2f + 0.004f * b.Weight)) { Eat(q, m); continue; }
            // something comes at it: from above, or rolling
            float rel = -b.Speed.Y, side = -(b.Speed.X * ex + b.Speed.Z * ez), hit = MathF.Max(b.Foot > a.Y + 0.3f * a.R ? rel : 0, side); if (hit > Falls && b.Age > 0.05f && World.Time - m.Eaten > 0.5f)
            {
                m.Eaten = World.Time; float p = 7.5f * t * hit / MathF.Pow(tons, 0.667f) * (0.55f + 0.45f * m.Sense.Hard); if (m.Thrown > 0) p = MathF.Max(p, (0.21f + 0.19f * MathF.Cbrt(b.Weight)) * (0.45f + 0.55f * m.Sense.Hard) * hit / 11); /* thrown at its head: more than its weight alone */ if (p > 0.06f)
                {
                    p = Feel(q, Effect.Crush, m, MathF.Min(1.6f, p), 0.23f); World.Emit(EventKind.Blow, near.X, near.Y, near.Z, MathF.Max(0.3f, MathF.Cbrt(t)), a.Id, a.Id); if (p > 0.62f) fight.Topple(a.Id, 1.2f * p, -ex, -ez); else if (p > 0.18f || m.Thrown > 0 && p > 0.08f) fight.Stagger(a.Id, 0.4f + 1.4f * p); if (m.Thrown > 0 && h.State is Hunt.Chase) h.T -= 14 * p; /* hit in the face it sooner gives up the hunt */ if (h.State is Hunt.Chase or Hunt.Stare && p > 0.4f) Game.Forget(h);
                }
                if (!m.Sense.Lives) Things.Strike(b, near, Act.Blow(b.Weight, hit, m.Sense.Hard, 0.3f), V.Zero); /* hide gives way, the street does not */ b.Speed = new(b.Speed.X * 0.4f + ex * 1.5f, -0.25f * b.Speed.Y, b.Speed.Z * 0.4f + ez * 1.5f); b.Push(near, new V(0, 0.2f * b.Weight, 0)); continue;
            }
            if (!foot) { if (b.Speed.Y < 0 && b.Speed.Y > -Falls) b.Push(c, new V(ex * b.Weight * 1.5f, 0, ez * b.Weight * 1.5f)); /* it slides off its back */ continue; }
            if (down) { Shove(q, b, ex, ez, r - e, 0.3f); continue; }
            float going = MathF.Max(0, a.Vx * ex + a.Vz * ez), pace = going / MathF.Max(1, 6);
            if (m.Sense.Slip > 0.3f) { if (q.Slid <= 0 && pace > 0.35f && b.Speed.Length < 1) { q.Slid = 4; float p = Feel(q, Effect.Slide, m, m.Sense.Slip * MathF.Min(1.2f, pace) * MathF.Min(1, 0.55f + 0.4f * b.Reach), 0.3f); if (p > 0.42f) { a.KnockX += 5 * ex; a.KnockZ += 5 * ez; fight.Topple(a.Id, 0.3f, ex, ez); } else if (p > 0.15f) { a.KnockX += 4 * ex; a.KnockZ += 4 * ez; fight.Stagger(a.Id, 0.5f); } if (b.Reach < 0.8f) b.Gone = true; } continue; }
            if (m.Sense.Stick > 0.3f) { if (m.Eaten >= 0 && q.Stuck <= 0) { m.Eaten = -1; q.Stuck = 9 * Feel(q, Effect.Hold, m, m.Sense.Stick * MathF.Min(1, 0.4f + 0.45f * b.Reach), 0.24f); q.at = m; } continue; }
            if (going > 1 && Doings.Aboard(b) > 0) Shake(q, m, ex, ez);
            // something low and hard before the feet
            float top = b.Top - a.Y, weighs = t / (0.0022f * tons); if (top > 0.1f * a.R && top < 0.85f * a.R && m.Sense.Hard > 0.3f && pace > 0.7f && q.tripped <= 0) { float p = m.Sense.Hard * MathF.Min(1.2f, weighs) * MathF.Min(1.3f, pace); if (p > 0.2f) { q.tripped = 5; p = Feel(q, Effect.Trip, m, p, 0.24f); b.Push(near, new V(ex, 0.3f, ez) * (b.Weight * 3)); if (p > 0.38f) { a.KnockX += 4 * ex; a.KnockZ += 4 * ez; fight.Topple(a.Id, 0.7f * p, ex, ez); } else fight.Stagger(a.Id, 0.5f); continue; } }
            Shove(q, b, ex, ez, r - e, going); if (top > 0.45f * a.R && b.Weight > 9 * tons && going > 0.2f) { barred = true; q.at = m; }
        }
        if (q.Stuck > 0) { q.Stuck -= dt; q.sat += dt; a.RootedFor = MathF.Max(a.RootedFor, 0.1f); if (q.sat > Caught && q.Nerve < Weak) { q.Trapped = true; a.In = default; h.State = Hunt.Held; Deeds.Add(new(World.Time, a.Id, Effect.Hold, "caught", 1)); } if (q.Stuck <= 0 && q.at != null && q.at.Sense.Stick > 0.3f) { q.at.Body.Gone = true; q.sat *= 0.6f; } } else q.sat = MathF.Max(0, q.sat - 0.1f * dt);
        q.Barred = barred ? q.Barred + dt : MathF.Max(0, q.Barred - 2 * dt); if (q.Barred > 0.9f / (1 + 0.8f * q.knows[(int)Effect.Block]) && q.at != null) { q.Barred = 0; var b = q.at.Body; if (!q.at.Body.Gone) { Feel(q, Effect.Block, q.at, 0.3f, 0.03f); V way = new V(b.At.X - a.X, 0, b.At.Z - a.Z).Unit; World.Emit(EventKind.Blow, b.At.X, b.At.Y, b.At.Z, a.R, a.Id, -1); if (q.at.Sense.Lives || Things.Strike(b, b.Nearest(new V(a.X, a.Y + a.R, a.Z), out _), 2.2e4f * tons, way * (b.Weight * 4)) < 2) { b.Push(b.At + new V(0, b.Half.Y, 0), way * (b.Weight * MathF.Min(7, 500 * tons / b.Weight)) + new V(0, 1.5f * b.Weight, 0)); q.at.cut++; if (q.at.cut > 2 + 5 * q.at.Sense.Hard) b.Gone = true; } } }
        if (q.Nerve <= 0) { q.Leaves = World.Time; q.Off = true; q.Stuck = 0; h.State = Hunt.Gone; Game.Forget(h, Hunt.Gone); World.Emit(EventKind.Hurt, a.X, a.ChestY, a.Z, a.R, a.Id, -1); }
    }
    /// <summary>It has met this kind of thing before: it goes round it, if it has not run too fast to turn.</summary>
    static void Round(Monster a, float dx, float dz, float wide) { float l = MathF.Sqrt(dx * dx + dz * dz), room = 0.8f * a.R + wide, mx = a.In.MoveX, mz = a.In.MoveZ; if (l > room + 5 || l < 0.4f * room || mx * dx + mz * dz <= 0) return; float side = (mx * dz - mz * dx) / l; if (MathF.Abs(side) * l > room) return; float k = 1.2f * (1 - Num.Clamp01((l - room) / 5)) + 0.4f, s = side >= 0 ? -1 : 1; a.In.MoveX -= s * dz / l * k; a.In.MoveZ += s * dx / l * k; }
    /// <summary>Bodies do not pass through each other: the lighter one gives way.</summary>
    void Shove(Mood q, Body b, float ex, float ez, float deep, float going)
    {
        var a = q.Hunter.M; if (deep <= 0) return; float share = Num.Clamp01(12 * a.Mass / (12 * a.Mass + b.Weight) - (b.Weight > 9 * a.Mass ? 0.55f : 0)); b.At += new V(ex, 0, ez) * MathF.Min(0.2f, deep * share); if (going > 0.3f || deep > 0.05f) b.Push(b.At, new V(ex, 0.1f, ez) * (b.Weight * MathF.Max(0, going * share - (b.Speed.X * ex + b.Speed.Z * ez)))); float back = MathF.Min(0.12f * a.R, deep * (1 - share)); a.X -= ex * back; a.Z -= ez * back;
    }
    void Shock(Mood q, Made m, float current) { q.shock = 2.2f; m.Shocks--; float p = Feel(q, Effect.Shock, m, current, 0.36f); fight.Stagger(q.Hunter.M.Id, 0.4f + 1.2f * p); World.Emit(EventKind.Charge, m.Body.At.X, m.Body.At.Y, m.Body.At.Z, 0.5f, q.Hunter.M.Id, -1); if (p > 0.5f && q.Hunter.State is Hunt.Chase or Hunt.Stare) Game.Forget(q.Hunter); }
    /// <summary>It will not go nearer to a fire than it must, and one that touches it hurts.</summary>
    void Heat(Mood q, Made m, float d, float dt)
    {
        var a = q.Hunter.M; float fire = m.Sense.Fire * Fresh(q, Effect.Fire, m.Word), keep = 1 + 4.5f * fire + 0.4f * a.R; if (d > keep || a.Downed > 0) return; float dx = a.X - m.Body.At.X, dz = a.Z - m.Body.At.Z, l = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f, k = MathF.Min(1, 1.6f * (1 - d / keep)) * MathF.Min(1, 2 * fire); float into = -(a.In.MoveX * dx + a.In.MoveZ * dz) / l; if (into > 0 && !q.Hunter.Played) { a.In.MoveX += dx / l * into * k * 1.25f; a.In.MoveZ += dz / l * into * k * 1.25f; }
        if (q.burnt <= 0 && d < 0.5f * keep) { q.burnt = 2; float p = Feel(q, Effect.Fire, m, m.Sense.Fire * (d < 0.4f ? 1 : 0.55f), 0.24f); if (d < 0.4f && p > 0.3f) fight.Stagger(a.Id, 0.4f); }
    }
    /// <summary>A meal: it stops for it, and it does it good.</summary>
    void Eat(Mood q, Made m) { var a = q.Hunter.M; float t = m.Sense.Food / 1000; if (m.Body.Speed.Length > 6) return; Feel(q, Effect.Lure, m, MathF.Min(1, 0.4f + 0.1f * m.Sense.Food), 0); a.Stomach += t; if (m.Sense.Poison > 0.1f) { Feel(q, Effect.Sick, m, m.Sense.Poison, 0.34f); fight.Stagger(a.Id, 1.2f * m.Sense.Poison); } else q.Nerve = MathF.Min(1, q.Nerve + 0.05f + 0.004f * MathF.Min(20, m.Sense.Food)); m.Body.Gone = true; q.Hunter.Until = MathF.Min(q.Hunter.Until, Game.Elapsed + 1 + 0.06f * MathF.Min(30, m.Sense.Food)); World.Emit(EventKind.Eat, m.Body.At.X, m.Body.At.Y, m.Body.At.Z, MathF.Cbrt(t), a.Id, -1); }

    /// <summary>Asked by Survival before it drives one: true if the things have it in their hands (felled, held, on its way back to the sea, or going for a meal).</summary>
    internal bool Drives(Survival.Hunter h, float dt)
    {
        Mood q = null; foreach (var m in Moods) if (m.Hunter == h) q = m; var a = h.M; if (q == null) return false; if (q.Trapped) { a.RootedFor = 0.2f; a.In = default; a.In.MoveX = 0.05f * MathF.Sin(World.Time); return true; }
        if (Game.Setup.Peace) { a.In = default; a.X = a.PrevX; a.Z = a.PrevZ; return true; } if (q.Off) { float c = MathF.Atan2(a.Z, a.X); Forage.Head(a, MathF.Cos(c) * 5000, MathF.Sin(c) * 5000); a.In.Run = true; h.Way.Bend(World, a); return true; }
        if (a.Downed > 0 || fight[a.Id] is { Stun: > 0 } || q.Stuck > 0) { a.In.MoveX = a.In.MoveZ = 0; if (h.State is Hunt.Chase) h.T -= 0.5f * dt; return true; }
        if (!h.Played && Beside_(q, dt)) return true;
        if (h.Played) { q.Gaze = 0; return false; } /* a player looks where it likes */
        if (q.Gaze > 0) { q.Gaze -= dt; if (q.show is { Body.Gone: false } s) { V c = s.Body.Centre; Forage.Head(a, c.X, c.Z); a.In.MoveX *= 0.03f; a.In.MoveZ *= 0.03f; a.In.Run = false; if (h.State is Hunt.Chase) h.T -= 0.5f * dt; return true; } q.Gaze = 0; }
        if (Game.Open && World.Tick % 15 == (a.Id & 7)) Smell(q); return false;
    }
    /// <summary>Food lies there: whoever is not about to have the person goes for it.</summary>
    void Smell(Mood q)
    {
        var h = q.Hunter; if (h.State is Hunt.Lured or Hunt.Stare) return; Made best = null; float bv = 0; foreach (var m in All) if (m.Sense.Food > 0.05f && m.calls < 2 && !m.Body.Gone) { float d = Dist(h.M, m.Body.Centre), k = Fresh(q, Effect.Lure, m.Word), v = MathF.Min(1, 0.35f + 0.12f * MathF.Sqrt(m.Sense.Food)) * k / (1 + d / 14); if (d < (Game.Setup.Grows ? 12 + 5 * h.M.R : 45) && v > bv) { bv = v; best = m; } }
        if (best == null || bv < 0.08f) return; if (h.State == Hunt.Chase) { var p = Game.People[h.Prey]; float d = Dist(h.M, new V(p.X, 0, p.Z)); if (bv < 0.75f / (1 + d / 6)) return; } best.calls++; Knows(q, Effect.Lure, best.Word, 1.1f); /* twice, then it has seen that it cannot get there */ Game.Lure(h, best.Body.Centre.X, best.Body.Centre.Z, 4);
    }
}
