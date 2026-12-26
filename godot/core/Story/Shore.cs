using System; using System.Collections.Generic;
namespace Deepmaw.Core.Story;

public enum Habit : byte { Still, Drift, Swim, Bob, Scuttle, Roam, Walk, /* boats: a round on the open water */ Sail }
/// <summary>What a goal asks for: sea creatures, critters of the sand, a dog, a person; anything else is a thing.</summary>
[Flags] public enum Tribe : byte { Thing = 0, Life = 1, Sand = 2, Dog = 4, Person = 8, Officer = 16 }

/// <summary>One kind of small thing on the shore: its model in assets/story/shore.glb, its size and weight at scale 1 (web: def() in js/kinds.js; the numbers come from tools/port/story_assets.mjs), its speed in m/s,
/// how deep it swims below the surface at scale 1. Along: the model lies along x (cars), not z.</summary>
public sealed record ShoreKind(string Name, float Size, float Mul, Habit Habit = Habit.Still, float Speed = 0, Tribe Tribe = Tribe.Thing, float Deep = 0, bool Along = false);

/// <summary>The starter shore: a hatchling of 23 cm finds food of every size on its way to 2.5 m (web: STARTER and starterShore in js/city.js), and the beach life around it.</summary>
public static class Shore
{
    /// <summary>Numbers of these kinds in Food: 32 and up (core/Scale has 16 to 20).</summary>
    public const int First = 32;
    const Tribe L = Tribe.Life, S = Tribe.Life | Tribe.Sand, P = Tribe.Life | Tribe.Person;
    public static readonly ShoreKind[] Kinds =
    {
        new("krill", 0.0440f, 0.7f, Habit.Swim, 0.16f, L, 0.02f), new("shrimp", 0.0700f, 0.8f, Habit.Swim, 0.3f, L, 0.02f), new("hopper", 0.0577f, 0.8f, Habit.Scuttle, 0.25f, S), new("cap", 0.0394f, 0.6f), new("periwinkle", 0.0599f, 0.7f), new("cockle", 0.0628f, 0.8f),
        new("minnow", 0.0836f, 0.8f, Habit.Swim, 0.5f, L, 0.03f), new("mussel", 0.0825f, 0.6f), new("pebble", 0.0961f, 0.7f), new("urchin", 0.1057f, 0.4f, Habit.Still, 0, S), new("hermit", 0.1158f, 0.5f, Habit.Scuttle, 0.3f, S), new("seastar", 0.1098f, 0.4f, Habit.Still, 0, S),
        new("can", 0.1189f, 0.35f), new("sardine", 0.1672f, 0.8f, Habit.Swim, 0.9f, L, 0.04f), new("kelp", 0.1760f, 0.25f), new("straw", 0.1531f, 0.3f), new("bottle", 0.2267f, 0.3f), new("flipflop", 0.1848f, 0.4f), new("tang", 0.2422f, 0.8f, Habit.Swim, 1.1f, L, 0.05f),
        new("bucket", 0.3033f, 0.3f), new("beachball", 0.3214f, 0.12f), new("fish", 0.3917f, 1, Habit.Swim, 1.8f, L, 0.2f), new("fish2", 0.6116f, 1, Habit.Swim, 2.2f, L, 0.3f), new("crab", 0.4f, 1, Habit.Scuttle, 0.8f, S), new("jelly", 0.8567f, 1, Habit.Bob, 0.5f, L, 0.4f),
        new("tuna", 1.6820f, 1, Habit.Swim, 3.6f, L, 0.5f), new("sandcastle", 0.8618f, 0.5f), new("dog", 0.6714f, 1, Habit.Roam, 2.4f, Tribe.Life | Tribe.Dog), new("barrel", 0.9201f, 1), new("bin", 0.9f, 1), new("cone", 0.7f, 1), new("crate", 1.25f, 1),
        new("person0", 1.2714f, 1, Habit.Walk, 1.5f, P), new("person1", 1.2714f, 1, Habit.Walk, 1.5f, P), new("person2", 1.2714f, 1, Habit.Walk, 1.5f, P), new("person3", 1.2714f, 1, Habit.Walk, 1.5f, P), new("person4", 1.2714f, 1, Habit.Walk, 1.5f, P), new("person5", 1.2714f, 1, Habit.Walk, 1.5f, P),
        new("umbrella", 2.6f, 1), new("lounger", 2, 1), new("surfboard", 2.2f, 0.5f),
        /* the town (models in assets/story/town.glb). An officer is food from 2.5 m on, a cruiser from 6.4 m: numbers of js/police.js */
        new("cop", 1.35f, 1, Habit.Still, 1.5f, P | Tribe.Officer), new("personB0", 1.2714f, 1, Habit.Walk, 1.5f, P), new("personB1", 1.2714f, 1, Habit.Walk, 1.5f, P), new("personB2", 1.2714f, 1, Habit.Walk, 1.5f, P), new("personB3", 1.2714f, 1, Habit.Walk, 1.5f, P), new("personB4", 1.2714f, 1, Habit.Walk, 1.5f, P), new("personB5", 1.2714f, 1, Habit.Walk, 1.5f, P),
        new("car", 3.5459f, 0.9f, Along: true), new("carS", 3.5459f, 0.9f, Along: true), new("taxi", 3.5898f, 0.9f, Along: true), new("van", 4.4516f, 0.9f, Along: true), new("police", 3.47f, 0.9f, Along: true), new("hydrant", 0.8f, 1), new("mailbox", 1.2f, 1), new("bench", 1.7f, 1), new("dumpster", 2.2120f, 1), new("lamp", 4, 0.5f), new("trafficlight", 3, 0.5f), new("busstop", 3.4f, 0.5f),
        /* the hospital (models in assets/story/ward.glb) */
        new("doctor", 1.2714f, 1, Habit.Still, 1.5f, P), new("nurse", 1.2714f, 1, Habit.Still, 1.5f, P), new("surgeon", 1.2714f, 1, Habit.Still, 1.5f, P), new("patient", 1.2714f, 1, Habit.Still, 1.5f, P), new("guard", 1.2714f, 1, Habit.Still, 1.5f, P), new("medic", 1.2714f, 1, Habit.Still, 1.5f, P),
        new("ward_bed", 1.6f, 0.6f), new("cot", 1.4f, 0.4f), new("table", 1.7f, 0.6f), new("chair", 0.62f, 0.5f), new("desk", 1.2f, 0.5f), new("counter", 1.6f, 0.6f), new("reception", 2, 0.6f), new("cabinet", 1.05f, 0.6f), new("plantpot", 0.9f, 0.4f), new("ambulance", 4.1f, 0.9f),
        /* the army on foot (models in assets/story/army.glb; the jeep is the patrol car of assets/army) */
        new("soldier", 1.35f, 1, Habit.Still, 1.5f, P | Tribe.Officer), new("jeep", 3.7f, 0.8f),
        /* chapter 7, out at sea; what they weigh is set by core/Story/Abyss.cs */ new("trawler", 7.5f, 1, Habit.Sail, 4.2f), new("yacht", 5.5f, 1, Habit.Sail, 5), new("ferry", 11, 1, Habit.Sail, 5.5f),
    };
    public static bool Is(int foodKind) => foodKind >= First && foodKind < First + Kinds.Length;
    public static ShoreKind Of(int foodKind) => Kinds[foodKind - First];
    public static Tribe TribeOf(int foodKind) => Is(foodKind) ? Of(foodKind).Tribe : (FoodKind)foodKind switch { FoodKind.Animal or FoodKind.Fish => Tribe.Life, FoodKind.Person or FoodKind.Police => P, _ => Tribe.Thing };
    static byte Index(string name) => (byte)IndexOf(name); public static int IndexOf(string name) => Array.FindIndex(Kinds, k => k.Name == name);

    /// <summary>Sea: 4 to 48 m off the beach. Float: on the surface, 2 to 30 m off. Wet: the waterline. Dry: the sand.</summary>
    enum Zone { Sea, Float, Wet, Dry }
    readonly record struct Row(string Kind, Zone Zone, int Count, float From, float To);
    /* one line = one step of about 1.5 times in size; a good meal is 0.3 to 1.25 times the eater's R. The last line hands over to the town */
    static readonly Row[] Starter =
    {
        new("krill", Zone.Sea, 12, 0.7f, 1.05f), new("shrimp", Zone.Sea, 6, 0.75f, 1.05f), new("hopper", Zone.Dry, 8, 0.8f, 1.1f), new("cap", Zone.Float, 5, 0.8f, 1), new("cap", Zone.Wet, 5, 0.8f, 1), new("periwinkle", Zone.Wet, 7, 0.75f, 1.1f), new("cockle", Zone.Wet, 4, 0.8f, 1.1f), new("cockle", Zone.Dry, 4, 0.8f, 1.1f),
        new("minnow", Zone.Sea, 6, 0.8f, 1.15f), new("shrimp", Zone.Sea, 5, 1.1f, 1.4f), new("mussel", Zone.Wet, 5, 0.85f, 1.2f), new("pebble", Zone.Wet, 4, 0.6f, 1), new("urchin", Zone.Wet, 2, 0.85f, 1.1f), new("hermit", Zone.Dry, 5, 0.8f, 1.05f), new("seastar", Zone.Wet, 3, 0.8f, 1), new("can", Zone.Dry, 3, 0.85f, 1), new("can", Zone.Float, 2, 0.85f, 1), new("cockle", Zone.Wet, 3, 1.3f, 1.7f),
        new("sardine", Zone.Sea, 8, 0.75f, 1.05f), new("kelp", Zone.Wet, 3, 0.8f, 1.1f), new("straw", Zone.Dry, 3, 0.9f, 1.15f), new("straw", Zone.Float, 2, 0.9f, 1.15f), new("flipflop", Zone.Dry, 2, 0.8f, 1), new("flipflop", Zone.Float, 1, 0.8f, 1), new("bottle", Zone.Dry, 2, 0.75f, 0.95f), new("bottle", Zone.Float, 1, 0.75f, 0.95f), new("hermit", Zone.Dry, 3, 1.15f, 1.5f), new("seastar", Zone.Wet, 2, 1.2f, 1.5f), new("tang", Zone.Sea, 4, 0.7f, 0.9f), new("minnow", Zone.Sea, 4, 1.25f, 1.5f),
        new("tang", Zone.Sea, 5, 0.9f, 1.2f), new("bucket", Zone.Dry, 3, 0.8f, 1), new("beachball", Zone.Dry, 3, 0.8f, 1), new("beachball", Zone.Float, 2, 0.8f, 1), new("fish", Zone.Sea, 8, 0.4f, 0.6f), new("crab", Zone.Dry, 6, 0.35f, 0.55f), new("bottle", Zone.Dry, 2, 1.05f, 1.3f), new("flipflop", Zone.Dry, 2, 1.1f, 1.4f), new("sardine", Zone.Sea, 3, 1.3f, 1.6f), new("pebble", Zone.Wet, 3, 1.8f, 3),
        new("crab", Zone.Dry, 8, 0.55f, 0.85f), new("fish", Zone.Sea, 6, 0.65f, 0.9f), new("fish2", Zone.Sea, 4, 0.4f, 0.55f), new("beachball", Zone.Dry, 3, 1.1f, 1.4f), new("bucket", Zone.Dry, 2, 1.1f, 1.4f), new("sandcastle", Zone.Dry, 2, 0.4f, 0.5f), new("pebble", Zone.Wet, 3, 3, 4), new("tang", Zone.Sea, 2, 1.3f, 1.7f), new("dog", Zone.Dry, 1, 0.7f, 0.8f),
        new("crab", Zone.Dry, 8, 0.9f, 1.3f), new("fish2", Zone.Sea, 8, 0.6f, 0.85f), new("sandcastle", Zone.Dry, 3, 0.5f, 0.65f), new("beachball", Zone.Dry, 2, 1.5f, 2), new("fish", Zone.Sea, 4, 1, 1.4f), new("bucket", Zone.Dry, 3, 1.5f, 1.9f), new("dog", Zone.Dry, 2, 0.85f, 1.05f), new("jelly", Zone.Sea, 5, 0.5f, 1.1f),
        new("crab", Zone.Dry, 4, 1.4f, 1.9f), new("fish2", Zone.Sea, 4, 1, 1.3f), new("sandcastle", Zone.Dry, 3, 0.7f, 0.9f), new("barrel", Zone.Dry, 3, 1, 1.2f), new("bin", Zone.Dry, 3, 1, 1.2f), new("cone", Zone.Dry, 3, 1, 1.2f), new("crate", Zone.Dry, 2, 1, 1.1f), new("beachball", Zone.Dry, 2, 2, 2.5f),
    };

    /// <summary>A stretch of coast for the first two chapters: open beach, away from the harbour, the middle of town behind it. Angle as in Island.CoastAt.</summary>
    public static float Place(Island isle)
    {
        float best = 0, bs = -1e9f;
        for (int i = 0; i < 96; i++)
        {
            float th = i * Num.Tau / 96, c = isle.CoastAt(th), s = MathF.Min(1.2f, MathF.Abs(Num.AngDiff(isle.HarbourAngle, th))) * 20, bend = 0;
            for (int k = 1; k <= 4; k++) bend += MathF.Abs(isle.CoastAt(th + 0.03f * k) - c) + MathF.Abs(isle.CoastAt(th - 0.03f * k) - c); s -= 0.4f * bend; s += 26 * MathF.Cos(th - 2.72f); /* where the sun goes down over the sea (game/Look) */ if (s > bs) { bs = s; best = th; }
        }
        return best;
    }
    /// <summary>Lays out the food ladder round the angle (twice as dense and as wide as the web's, which had the rest of the sea to fall back on) and, with people, a holiday beach.</summary>
    public static ShoreLife Fill(World w, float angle, uint seed, float density = 2, bool people = false)
    {
        var life = new ShoreLife(w, seed); var r = new Rng(seed * 7919 + 0x51a47e); var isle = w.Island; float wide = 40 * MathF.Sqrt(density), c0 = isle.CoastAt(angle);
        foreach (var row in Starter) for (int i = 0, n = (int)MathF.Round(row.Count * density); i < n; i++) for (int t = 0; t < 8; t++)
                {
                    float th = angle + (r.Next() + r.Next() - 1) * wide / c0, off = row.Zone switch { Zone.Sea => r.Range(4, 48), Zone.Float => r.Range(2, 30), Zone.Wet => r.Range(-8, 1.5f), _ => r.Range(-28, -5) }, d = isle.CoastAt(th) + off, x = MathF.Cos(th) * d, z = MathF.Sin(th) * d, h = isle.HeightAt(x, z);
                    if (row.Zone switch { Zone.Sea => h > -0.35f, Zone.Float => h > -0.1f, Zone.Wet => h < -0.2f || h > 0.9f, _ => h < 0.1f || h > 3.2f }) continue;
                    int k = Index(row.Kind); float s = r.Range(row.From, row.To); life.Put(k, x, row.Zone == Zone.Float ? 0 : h, z, r.Range(0, Num.Tau), s, row.Zone == Zone.Float ? Habit.Drift : Kinds[k].Habit, 3); break;
                }
        if (people) Holiday(life, isle, r, angle, c0); Hunters(life, isle, r, angle, c0, people); return life;
    }
    /// <summary>What makes the two chapters more than a meal. Chapter 1: three big fish patrol the deeper water. Chapter 2: grown dogs run the length of the beach. Both come after a hatchling from afar until it has outgrown them.</summary>
    static void Hunters(ShoreLife life, Island isle, Rng r, float angle, float c0, bool beach)
    {
        for (int i = 0; i < (beach ? 6 : 3); i++)
        {
            float th = angle + (beach ? (i - 2.5f) * 15 : (i - 1) * 18) / c0, d = isle.CoastAt(th) + (beach ? -r.Range(10, 22) : r.Range(12, 30)), x = MathF.Cos(th) * d, z = MathF.Sin(th) * d;
            life.Put(Index(beach ? "dog" : "tuna"), x, isle.HeightAt(x, z), z, r.Range(0, Num.Tau), beach ? r.Range(1.15f, 1.65f) : r.Range(0.35f, 0.5f), beach ? Habit.Roam : Habit.Swim, beach ? 14 : 0, true);
        }
    }
    /// <summary>Umbrellas, loungers, surfboards and people along 260 m of sand (web: "beach life" in js/city.js).</summary>
    static void Holiday(ShoreLife life, Island isle, Rng r, float angle, float c0)
    {
        for (int k = 0; k < 150; k++)
        {
            float th = angle + r.Range(-130, 130) / c0, d = isle.CoastAt(th) - r.Range(9, 40), x = MathF.Cos(th) * d, z = MathF.Sin(th) * d, h = isle.HeightAt(x, z), q = r.Next(), sea = MathF.PI / 2 - th; if (h < 0.2f || h > 3.2f) continue;
            if (q < 0.42f) { Add("umbrella", x, z, 0); if (r.Chance(0.75f)) Add("lounger", x + 1.5f, z + 0.5f, sea + MathF.PI + r.Range(-0.3f, 0.3f)); if (r.Chance(0.6f)) Man(x + r.Range(-3, 3), z + r.Range(-3, 3), 7); }
            else if (q < 0.52f) Add("surfboard", x, z, sea); else if (q < 0.95f) Man(x, z, 12); else Add("sandcastle", x, z, 0);
        }
        void Add(string n, float x, float z, float yaw) => life.Put(Index(n), x, isle.HeightAt(x, z), z, yaw, 1, Habit.Still, 0);
        void Man(float x, float z, float area) => life.Put(Index("person" + r.Int(6)), x, isle.HeightAt(x, z), z, r.Range(0, Num.Tau), r.Range(0.94f, 1.05f), Habit.Walk, area);
    }
}

/// <summary>
/// Moves the shore's creatures and lets them fight back: crabs pinch, jellyfish sting, big fish and dogs bite, people kick while they are clearly bigger than the monster's mouth (web: PROF and tickHazards in
/// js/combat_world.js). A blow is announced by Winding, so the engine side can show it. A step costs next to nothing far from the hero.
/// </summary>
public sealed class ShoreLife : ISystem
{
    /// <summary>Wind: seconds of warning. Rest: until the same one tries again. Blow: health lost. Reach and Chase in its own sizes. Share: how many of them fight at all.</summary>
    readonly record struct Pest(float Wind, float Rest, float Blow, float Reach, float Share, float Chase, float ChaseFor);
    static readonly Pest Pinch = new(0.45f, 2.4f, 0.15f, 0.75f, 1, 0, 0), Kick = new(0.42f, 2.2f, 0.13f, 0.42f, 0.4f, 0, 0), BiteIt = new(0.5f, 3.2f, 0.2f, 0.85f, 1, 3.5f, 2.2f), Zap = new(0.35f, 1.8f, 0.12f, 0.7f, 1, 0, 0);
    const float Clearly = 1.35f, Gang = 3, Mercy = 1, PeakFloor = 0.85f, Regen = 0.03f;

    readonly World w; readonly Rng r; readonly List<int> all = new(); int[] slot = Array.Empty<int>();
    float[] scale = new float[256], hx = new float[256], hz = new float[256], area = new float[256], aim = new float[256], until = new float[256], tired = new float[256], ready = new float[256], wind = new float[256], chase = new float[256]; Habit[] habit = new Habit[256]; bool[] hunts = new bool[256];
    /* of the hero, of the friend */ readonly float[] mercy = new float[2], sinceHurt = { 99, 99 }; int gang;
    /// <summary>Whose shore it is. Difficulty: what a blow costs. Safe: nobody attacks, nothing hurts (a scene runs). Scare: seconds in which people run from it from far away.</summary>
    public Monster Hero; /// <summary>A second player's monster (online), or null. Animals and people turn to the nearer one.</summary>
    /// <summary>The one of the two that is nearer to this place and on its feet; alone always the hero.</summary>
    public Monster Nearer(float x, float z) { if (Friend is not { Alive: true } f) return Hero; if (f.Downed > 0 != Hero.Downed > 0) return f.Downed > 0 ? Hero : f; return (f.X - x) * (f.X - x) + (f.Z - z) * (f.Z - z) < (Hero.X - x) * (Hero.X - x) + (Hero.Z - z) * (Hero.Z - z) ? f : Hero; }
    public Monster Friend; /// <summary>Online, on a guest: they move, but what they do to anybody is the host's word (core/Net/StoryNet.cs).</summary>
    public bool Follows; public float Harm = 1, Scare; public bool Safe;
    /// <summary>How keen the hunters of the shore are: how far they notice the hero, how long they stay on it (1: Easy and Normal). Healing: how much of a wound's healing there is, by time and by meals.</summary>
    public float Keen = 1, Healing = 1;
    /// <summary>People who have run from the hero; each counts once.</summary>
    public int Frightened { get; private set; } bool[] ran = new bool[256]; /// <summary>Has this one (by its number on the shore) run already?</summary>
    public bool Has(int i) => ran[i];
    /// <summary>Chapter 1: the big fish that comes for the hatchling, or -1; how long it stays; how long it has been there. It cannot follow where the water is shallow.</summary>
    public int Big { get; private set; } = -1; public float BigFor { get; private set; } public const float BigStays = 26; bool bigGone;
    public bool Escaped => bigGone;
    /// <summary>It has been after somebody who was in water deep enough for it, and close. Until then it stays about: who only stands on the beach has got away from nothing.</summary>
    public bool Hunted { get; private set; } float faced, obeyed;
    /// <summary>a guest: the host has sent it</summary>
    internal void Sent(float x, float z, float yaw, float size) { if (Big >= 0) return; Big = Put(Shore.IndexOf("tuna"), x, 0, z, yaw, size, Habit.Swim, 0, true); BigFor = 0; }
    /// <summary>a guest: it has swum since it was sent; so many seconds later it is here</summary>
    internal void CatchUp(float seconds, float dt) { if (Big < 0 || Hero == null || Safe) return; int i = all.IndexOf(Big); if (i >= 0) for (; seconds > 0.5f * dt; seconds -= dt) { var prey = Nearer(w.Food.X[Big], w.Food.Z[Big]); float dx = prey.X - w.Food.X[Big], dz = prey.Z - w.Food.Z[Big]; Hunt(i, Big, dx, dz, MathF.Sqrt(dx * dx + dz * dz) + 1e-3f, dt, prey == Friend ? 1 : 0); } }
    /// <summary>It comes in from the open water, on the far side of the hero.</summary>
    public void Send()
    {
        if (Big >= 0) return; var m = Hero; float a = MathF.Atan2(m.Z, m.X), d = w.Island.CoastAt(a) + 34; float x = MathF.Cos(a) * d, z = MathF.Sin(a) * d; Big = Put(Shore.IndexOf("tuna"), x, 0, z, MathF.Atan2(-x, -z), 1.35f, Habit.Swim, 0, true); BigFor = 0;
    }
    /// <summary>It does nothing but come for the hero, a little faster than it swims, in turns: a rush, a circle. Where it is shallower than its belly it turns off.</summary>
    void Hunt(int i, int f, float dx, float dz, float d, float dt, int who)
    {
        var F = w.Food; var m = who == 1 ? Friend : Hero; /* two together: the nearer one */ if (!Hunted) BigFor = MathF.Min(BigFor, BigStays - 14); BigFor += dt; float x = F.X[f], z = F.Z[f], sp = 1.18f * m.Speed, dir = MathF.Atan2(dx, dz), depth = -w.Island.HeightAt(m.X, m.Z); bool safe = depth < Shallow, over = BigFor > BigStays; if (!safe && !Safe && d < 12 && (faced += dt) > 1.2f) Hunted = true; /* whoever does as he is told and waits in the shallows has met it too: then it circles for a while and gives up. Before, it waited for ever */ if (!Hunted && safe && !Safe && depth > 0.05f && d < 60 && (obeyed += dt) > 7) Hunted = true; if (over) { bigGone = true; if (!Follows) F.Remove(f); return; }
        if (!Hunted && safe)
        {   /* nobody in deep water yet: it goes up and down off the beach, abreast of the hero */
            float at = MathF.Atan2(m.Z, m.X), off = w.Island.CoastAt(at) + 20 + 4 * MathF.Sin(0.4f * BigFor + 0.5f * w.Time), gx = MathF.Cos(at) * off - x, gz = MathF.Sin(at) * off - z, g = MathF.Sqrt(gx * gx + gz * gz); dir = MathF.Atan2(gx, gz); if (g < 6) sp *= 0.5f; else if (g > 40) sp *= 1.8f;
        }
        else if (BigFor > BigStays - 4 || m.Downed > 0) dir += MathF.PI; else if (safe && d < 9 || tired[i] > 0) { dir += 1.5f; sp *= 0.6f; } tired[i] = MathF.Max(0, tired[i] - dt);
        float yaw = Turn(F.Yaw[f], dir, 2.6f * dt), nx = x + MathF.Sin(yaw) * sp * dt, nz = z + MathF.Cos(yaw) * sp * dt; if (w.Island.HeightAt(nx, nz) > -0.75f * Shallow) { yaw = Turn(yaw, MathF.Atan2(x, z), 5 * dt); nx = x + MathF.Sin(yaw) * sp * dt; nz = z + MathF.Cos(yaw) * sp * dt; if (w.Island.HeightAt(nx, nz) > -0.5f * Shallow) { nx = x; nz = z; } } F.Move(f, nx, F.Y[f], nz, yaw);
        if (!safe && !Safe && d < 0.5f * m.R + 0.75f * F.Size[f] && tired[i] <= 0 && mercy[who] <= 0) { tired[i] = 3.2f; Hunted = true; Wound(0.34f * Harm, dx / d, dz / d, Mercy, F.Kind[f], 0.3f, who); }
    }
    /// <summary>Metres of water in which the hatchling is out of its reach.</summary>
    public const float Shallow = 0.7f;
    /// <summary>What walks in a town goes round its houses.</summary>
    public Modes.ICover Cover;
    /// <summary>Kind of what struck last, how often the hero fell; what is wound up for a blow right now (food indices) for the engine side to mark.</summary>
    public int StruckBy = -1, Falls, Blows, DogBites; public readonly List<int> Winding = new(8);

    public ShoreLife(World world, uint seed) { w = world; r = new Rng(seed ^ 0x77ab); }
    readonly bool[] fell = new bool[2];
    public int Count => all.Count; public int Index(int i) => all[i]; public float ScaleOf(int food) => food < slot.Length && slot[food] >= 0 ? scale[slot[food]] : 1;
    public Habit HabitOf(int food) => habit[slot[food]]; public float RoomOf(int food) => area[slot[food]]; public bool Owns(int food) => food < slot.Length && slot[food] >= 0;

    public int Put(int k, float x, float y, float z, float yaw, float s, Habit h, float room, bool hunter = false)
    {
        var K = Shore.Kinds[k]; if (h is Habit.Swim or Habit.Bob) y = -r.Range(0.04f, 0.22f) * MathF.Min(1, s * K.Size * 2);
        /* the web weighs a thing as half a cube of its size, a monster as a ball: 0.5 / 4.19 */
        int f = w.Food.Add((FoodKind)(Shore.First + k), x, y, z, yaw, K.Size * s, 0.11937f * K.Mul), i = all.Count; all.Add(f);
        if (i == scale.Length) { int n = i * 2; Array.Resize(ref scale, n); Array.Resize(ref hx, n); Array.Resize(ref hz, n); Array.Resize(ref area, n); Array.Resize(ref aim, n); Array.Resize(ref until, n); Array.Resize(ref tired, n); Array.Resize(ref ready, n); Array.Resize(ref wind, n); Array.Resize(ref chase, n); Array.Resize(ref habit, n); Array.Resize(ref hunts, n); Array.Resize(ref ran, n); }
        if (f >= slot.Length) { int was = slot.Length; Array.Resize(ref slot, Math.Max(256, f * 2)); Array.Fill(slot, -1, was, slot.Length - was); }
        slot[f] = i; scale[i] = s; hx[i] = x; hz[i] = z; area[i] = room; habit[i] = h; aim[i] = yaw; until[i] = r.Range(0, 4); ready[i] = hunter ? r.Range(4, 14) : 0; hunts[i] = hunter; wind[i] = -1; return f;
    }
    /// <summary>Does it move at all; is it raised for a blow; the host's word about one of them.</summary>
    internal bool Moves(int i) => habit[i] != Habit.Still; internal bool Raised(int i) => wind[i] >= 0;
    internal void Placed(int i, float x, float z, float yaw, float dir, bool raised) { int f = all[i]; var F = w.Food; aim[i] = dir; if (raised && wind[i] < 0) wind[i] = 0.4f; else if (!raised) wind[i] = -1; F.Move(f, x, habit[i] is Habit.Swim or Habit.Bob or Habit.Drift or Habit.Sail ? F.Y[f] : w.Island.HeightAt(x, z), z, yaw); }
    internal float Aim(int i) => aim[i];
    static Pest? Weapon(ShoreKind k) => k.Habit switch { Habit.Scuttle => Pinch, Habit.Walk => Kick, Habit.Roam => BiteIt, Habit.Bob => Zap, Habit.Swim => k.Speed >= 3.5f ? BiteIt : null, _ => null };
    static float Lot(int i, int salt) => ((uint)(i * 73856093 ^ salt * 19349663) * 2654435761u >> 8) / 16777216f;

    public void Step(World _, float dt)
    {
        Winding.Clear(); if (Hero == null) return; Scare = MathF.Max(0, Scare - dt); gang = 0; Mend(Hero, 0, dt); if (Friend != null) Mend(Friend, 1, dt);
        for (int i = 0; i < all.Count; i++) if (wind[i] >= 0) gang++;
        for (int i = 0; i < all.Count; i++)
        {
            int f = all[i]; var F = w.Food; if (!F.Alive[f] || habit[i] == Habit.Still) continue; float dx = Hero.X - F.X[f], dz = Hero.Z - F.Z[f], d2 = dx * dx + dz * dz; if (f == Big) { if (!Safe) { var prey = Nearer(F.X[f], F.Z[f]); dx = prey.X - F.X[f]; dz = prey.Z - F.Z[f]; Hunt(i, f, dx, dz, MathF.Sqrt(dx * dx + dz * dz) + 1e-3f, dt, prey == Friend ? 1 : 0); } continue; } int who = 0; if (Friend is { Alive: true } o) { float ex = o.X - F.X[f], ez = o.Z - F.Z[f], e2 = ex * ex + ez * ez; if (e2 < d2) { dx = ex; dz = ez; d2 = e2; who = 1; } } int each = d2 < 1600 || habit[i] == Habit.Sail ? 1 : d2 < 10000 ? 4 : 16; if (each > 1 && (w.Tick + i) % each != 0) continue;
            One(i, f, dx, dz, MathF.Sqrt(d2) + 1e-3f, dt * each, who);
        }
    }
    void Mend(Monster m, int k, float dt)
    {
        mercy[k] -= dt; sinceHurt[k] += dt; if (Follows) return; if (w.Fights?[m.Id] is { } own) { /* the fight keeps its health, its falls and its healing */ if (Safe) own.Safe = MathF.Max(own.Safe, 0.1f); if (own.Down > 0 && !fell[k]) Falls++; fell[k] = own.Down > 0; }
        else if (m.Downed > 0) { m.Downed -= dt; m.RootedFor = MathF.Max(m.RootedFor, 0.1f); if (m.Downed <= 0) { m.Downed = 0; m.Health = MathF.Max(m.Health, 0.45f); mercy[k] = 2; } } else if (sinceHurt[k] > 6) m.Health = MathF.Min(1, m.Health + Healing * Regen * dt);
    }
    void One(int i, int f, float dx, float dz, float d, float dt, int who)
    {
        var F = w.Food; var m = who == 1 ? Friend : Hero; var K = Shore.Of(F.Kind[f]); float s = scale[i], size = F.Size[f], small = MathF.Min(1, s), sp = K.Speed * small, x = F.X[f], z = F.Z[f], yaw = F.Yaw[f]; var h = habit[i];
        /* fight back: only what is clearly too big to be eaten */
        if (Weapon(K) is { } p && size > Clearly * m.MaxFood && !Safe && m.Downed <= 0 && (p.Share >= 1 || Lot(i, 11) < p.Share))
        {
            float reach = 0.5f * m.R + p.Reach * size;
            if (wind[i] >= 0)
            {
                Winding.Add(f); yaw = Turn(yaw, MathF.Atan2(dx, dz), 14 * dt); if ((wind[i] -= dt) < 0) { wind[i] = -1; ready[i] = w.Time + p.Rest + 0.8f * r.Next(); if (d < 1.12f * reach + 0.05f * size) Strike(f, p.Blow, dx / d, dz / d, who); }
                F.Move(f, x, F.Y[f], z, yaw); return;
            }
            if (w.Time > ready[i] && gang < Gang && mercy[who] <= 0)
            {
                if (d < reach) { wind[i] = p.Wind; gang++; chase[i] = 0; return; }
                /* a hunter is a little faster than a walk: who runs gets away */
                if (p.Chase > 0 && d < reach + (hunts[i] ? 11 * Keen : p.Chase * size) && (hunts[i] || size < 12 * m.R)) { if (chase[i] <= 0) chase[i] = hunts[i] ? 5 * Keen : p.ChaseFor; if ((chase[i] -= dt) <= 0) ready[i] = w.Time + p.Rest; else { Go(i, f, MathF.Atan2(dx, dz), hunts[i] ? MathF.Min(1.7f * sp, 1.12f * Growth.Speed(m.R)) : 1.7f * sp, dt); return; } }
            }
        }
        bool prey = size < 0.98f * m.MaxFood && !Safe;
        switch (h)
        {
            case Habit.Sail: { float a = MathF.Atan2(x - hx[i], z - hz[i]) + sp / MathF.Max(20, area[i]) * dt, gx = hx[i] + MathF.Sin(a) * area[i], gz = hz[i] + MathF.Cos(a) * area[i]; if (MathF.Abs(gx - x) + MathF.Abs(gz - z) > 3) { yaw = Turn(yaw, MathF.Atan2(gx - x, gz - z), 0.5f * dt); x += MathF.Sin(yaw) * sp * dt; z += MathF.Cos(yaw) * sp * dt; } else { yaw = Turn(yaw, a + MathF.PI / 2, 0.5f * dt); x = gx; z = gz; } F.Move(f, x, w.Sea.Height(x, z, w.Time), z, yaw); return; }
            case Habit.Drift: F.Move(f, x, w.Sea.Height(x, z, w.Time), z, yaw + 0.1f * dt); return;
            case Habit.Bob: { float t = w.Time * 0.5f + i; F.Move(f, x + MathF.Sin(t) * 0.12f * dt, -K.Deep * s * 0.5f + 0.06f * s * MathF.Sin(t * 2.2f), z + MathF.Cos(t * 0.8f) * 0.12f * dt, yaw); return; }
            case Habit.Swim:
                if (prey && d < 1.2f + 2.2f * m.R && tired[i] < 1.1f) { tired[i] += dt; aim[i] = MathF.Atan2(-dx, -dz) + (Lot(i, 3) - 0.5f) * 1.4f; Go(i, f, aim[i], 1.45f * sp, dt); return; }   // a short dash, then it tires: a hatchling can catch it
                tired[i] = MathF.Max(0, tired[i] - 0.25f * dt); if ((until[i] -= dt) < 0) { until[i] = r.Range(1.5f, 5); aim[i] += r.Range(-1.1f, 1.1f); } Go(i, f, aim[i], 0.5f * sp, dt); return;
            default:
            {
                bool man = h == Habit.Walk; if (Safe && Scare <= 0 && (man || h == Habit.Roam) && d < 30) { if (man) F.Move(f, x, F.Y[f], z, Turn(yaw, MathF.Atan2(dx, dz), 2.5f * dt)); return; }   /* a scene runs: they stand and look */
                float fear = man ? Scare > 0 ? 42 : m.R > 0.45f ? 5 + 6 * m.R : 0 : prey ? 1.2f * small + 1.4f * m.R : 0;
                if (d < fear && tired[i] < (man ? 9 : 1.6f)) { tired[i] += dt; until[i] = r.Range(0.5f, 2); if (man) { hx[i] = x; hz[i] = z; if (!ran[i] && Scare <= 0) { ran[i] = true; Frightened++; } } float away = MathF.Atan2(-dx, -dz); if (man) away = MathF.Atan2(-dx / d - 0.8f * x / Far(x, z), -dz / d - 0.8f * z / Far(x, z)); Go(i, f, away + (Lot(i, 5) - 0.5f) * 0.9f, MathF.Min((man ? 2.3f : 1.35f) * sp, 0.7f * Growth.Speed(m.R)), dt); return; }
                tired[i] = MathF.Max(0, tired[i] - 0.2f * dt); if ((until[i] -= dt) < 0) { float ex = hx[i] + r.Range(-1, 1) * area[i] * MathF.Max(0.3f, small), ez = hz[i] + r.Range(-1, 1) * area[i] * MathF.Max(0.3f, small); aim[i] = r.Chance(man ? 0.55f : 0.4f) ? 99 : MathF.Atan2(ex - x, ez - z); until[i] = r.Range(1, man ? 6 : 3); }
                if (aim[i] < 90) Go(i, f, aim[i], (man ? 0.7f : 0.6f) * sp, dt); return;
            }
        }
    }
    static float Far(float x, float z) => MathF.Sqrt(x * x + z * z) + 1;
    static float Turn(float a, float b, float most) => a + Math.Clamp(Num.AngDiff(a, b), -most, most);
    /// <summary>One step in a direction, where its element allows it: fish stay in the water, the others on the sand.</summary>
    void Go(int i, int f, float dir, float sp, float dt)
    {
        var F = w.Food; var h = habit[i]; float x = F.X[f] + MathF.Sin(dir) * sp * dt, z = F.Z[f] + MathF.Cos(dir) * sp * dt, g = w.Island.HeightAt(x, z), yaw = Turn(F.Yaw[f], h == Habit.Scuttle && scale[i] > 0.3f && Shore.Of(F.Kind[f]).Size > 0.3f ? dir + MathF.PI / 2 : dir, 6 * dt);   // crabs walk sideways
        if (h == Habit.Swim) { if (g > -0.3f || w.Island.Inland(x, z) < -60) { aim[i] = MathF.Atan2(-x, -z) + (g > -0.3f ? MathF.PI : 0) + r.Range(-0.6f, 0.6f); until[i] = 2; return; } F.Move(f, x, F.Y[f], z, yaw); }
        else { if (g < (h == Habit.Scuttle ? -0.05f : 0.12f) || g > 6 && Cover == null || Cover != null && Cover.Solid(x, g + 1, z)) { aim[i] = MathF.Atan2(hx[i] - x, hz[i] - z); until[i] = 1; return; } F.Move(f, x, g, z, yaw); }
    }
    void Strike(int f, float blow, float dx, float dz, int who) { if (mercy[who] > 0) return; if ((Shore.TribeOf(w.Food.Kind[f]) & Tribe.Dog) != 0 && !Safe && !Follows) DogBites++; Wound(blow * Harm, dx, dz, Mercy, w.Food.Kind[f], 0.22f, who); }
    /// <summary>Takes health and a little of the mass, never below 85 % of the most it had; at nothing left it goes down. rest: seconds in which nothing else hurts it; root: it stands still that long.</summary>
    public void Wound(float blow, float dx, float dz, float rest, int by, float root = 0, int who = 0)
    {
        var m = who == 1 ? Friend : Hero; var own = w.Fights?[m.Id]; if (m.Downed > 0 || m.God || Safe || !Follows && own is { Safe: > 0 }) return; if (Follows) { mercy[who] = MathF.Max(mercy[who], rest); return; } /* a guest: the harm is the host's word, but who has bitten waits as long here as there */ mercy[who] = MathF.Max(mercy[who], rest); sinceHurt[who] = 0; StruckBy = by; Blows++; m.Health -= blow; if (root > 0) { m.KnockX += dx * 3 * m.R; m.KnockZ += dz * 3 * m.R; m.RootedFor = MathF.Max(m.RootedFor, root); }
        float least = PeakFloor * Growth.MassOf(m.PeakR); if (m.Mass > least) { m.Mass = MathF.Max(least, m.Mass * (1 - 0.2f * blow)); m.R = Growth.RadiusOf(m.Mass); }
        w.Emit(EventKind.Hurt, m.X, m.Y + m.R, m.Z, blow, m.Id); if (own != null) { own.Health = MathF.Max(0, m.Health); own.HurtAt = w.Time; if (own.Health <= 0) { own.Down = 3.5f; m.Downed = 3.5f; w.Emit(EventKind.Down, m.X, m.Y, m.Z, m.R, m.Id); } return; }
        if (m.Health <= 0) { m.Health = 0; m.Downed = 3; Falls++; }
    }
    /// <summary>A meal heals: up to 5 % of the health (web: eatHeal).</summary>
    public void Ate(int f, Monster by = null) { var m = by ?? Hero; if (m.Downed <= 0 && w.Fights == null) m.Health = MathF.Min(1, m.Health + Healing * MathF.Min(0.05f, 1.6f * w.Food.Mass[f] / m.Mass)); }
}
