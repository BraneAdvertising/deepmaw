using System;
using System.Collections.Generic;
using Making;

namespace Deepmaw.Core.Sound;
using Thing = Making.Thing;

/// <summary>What drives a made thing.</summary>
public enum Motor : byte { None, Small, Car, Big, Electric, Rotor, Boat, Rocket }
/// <summary>A lasting sound of a made thing. Idle and Full: LUFS next to it standing and at full speed; Low and High: how fast the recording runs then. Drives: only while its motor runs.</summary>
public readonly record struct Drone(string Bed, float Idle, float Full, float Low, float High, bool Drives);
/// <summary>A sound that comes again and again, every so many seconds.</summary>
public readonly record struct Beat(string Cue, float Every, float Db, float Speed);

/// <summary>Sound is part of what was typed: the parts of a thing and the words said about it choose its motor and what it does by itself: a fast car gets a big engine and pops from its exhaust, an electric one hums, a potion bubbles, a bomb ticks. No engine in it. The recordings are those the game has already.</summary>
public sealed class Running
{
    public Motor Motor { get; private set; } /* a big engine, loud exhaust, revs when it is made */ public bool Hot { get; private set; } public readonly List<Drone> Drones = new(); public readonly List<Beat> Beats = new();
    /// <summary>Metres a second at which the motor gives all it has.</summary>
    public float Top { get; private set; } = 11;
    /// <summary>The voice of an animal by its mood: how high, how loud (0 to 1.4), and how many times longer than usual it waits between two calls.</summary>
    public readonly record struct Mood(float Speed, float Loud, float Wait);

    static readonly HashSet<string> fast = Set("fast quick speedy swift rapid turbo racing race racer supersonic sporty souped-up supercharged turbocharged hot-rod dragster sports"), loud = Set("loud noisy roaring thundering deafening"), quiet = Set("quiet silent stealthy stealth hushed noiseless"), old = Set("old rusty broken ancient battered rickety"),
        electric = Set("electric electrified electrical charged sparking"), bubbles = Set("bubbling bubbly boiling fizzy potion cauldron aquarium"), venom = Set("venomous poisonous toxic poison acid"), sizzles = Set("sizzling burning flaming fiery molten lava hot scorching frying"), ticks = Set("ticking clock bomb timer clockwork wind-up"),
        angry = Set("angry furious mad grumpy raging fierce scary evil monstrous mean savage"), calm = Set("sleepy tired calm gentle peaceful lazy shy"), glad = Set("happy cheerful excited playful joyful");
    static readonly HashSet<string> cars = Set("car taxi cab limousine limo van jeep pickup hearse ambulance buggy kart go-kart hot-rod racer"), big = Set("truck lorry bus coach tractor bulldozer digger excavator tank firetruck fire-engine crane steamroller train locomotive hovercraft monster-truck"), small = Set("motorcycle motorbike moped scooter lawnmower mower chainsaw quad snowmobile"), rotors = Set("helicopter drone chopper"), boats = Set("speedboat motorboat ferry tugboat ship submarine jet-ski");
    static readonly HashSet<string> rockets = Set("rocket jetpack spaceship"), machines = Set("robot fridge refrigerator computer television tv laser lamp generator transformer");
    static HashSet<string> Set(string s) => new(s.Split(' ', StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);
    static bool Any(HashSet<string> a, HashSet<string> b) { foreach (var w in a) if (b.Contains(w)) return true; return false; }

    /// <summary>All words of a request in small letters; "fire engine" counts as one word as well.</summary>
    static HashSet<string> Said(params string[] all)
    {
        var l = new HashSet<string>(StringComparer.Ordinal); foreach (var s in all) { if (string.IsNullOrWhiteSpace(s)) continue; string was = null; foreach (var raw in s.ToLowerInvariant().Split(new[] { ' ', ',', '.', '!', '?', ';', '"', '\t', '\n' }, StringSplitOptions.RemoveEmptyEntries)) { l.Add(raw); if (was != null) l.Add(was + "-" + raw); was = raw; } } return l;
    }

    /// <summary>"a fast car and an old dog": the dog is not fast. The part of the request in which the thing is named; all of it, if none does.</summary>
    static string Mine(string text, string recipe)
    {
        if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(recipe)) return text; int k = recipe.Trim().LastIndexOf(' '); string last = recipe.Trim()[(k + 1)..]; foreach (var c in text.Split(new[] { " and ", ",", ";", ". " }, StringSplitOptions.RemoveEmptyEntries)) if (c.Contains(last, StringComparison.OrdinalIgnoreCase)) return c; return text;
    }
    /// <summary>text: what the player typed; recipe: what was made of it. Neither has to be there.</summary>
    public static Running Of(Thing t, string text, string recipe)
    {
        text = Mine(text, recipe); var r = new Running(); var w = Said(text, recipe, t?.Name); var kind = Said(recipe, t?.Name); bool pipes = false, engine = false, rotor = false; float metres = 1;
        if (t != null) { metres = MathF.Max(0.02f, MathF.Max(t.Size.X, MathF.Max(t.Size.Y, t.Size.Z))); if (!float.IsFinite(metres)) metres = 1; foreach (var p in t.Parts) { string n = p.Name ?? ""; pipes |= n == "exhaust"; engine |= n is "engine" or "motor"; rotor |= n.Contains("rotor", StringComparison.Ordinal); } }
        bool lives = t?.Alive != null, mute = Any(w, quiet), noisy = Any(w, loud), live = Any(w, electric); r.Hot = Any(w, fast) || pipes && engine;
        r.Motor = lives ? Motor.None : Any(kind, rotors) || rotor ? Motor.Rotor : Any(kind, boats) ? Motor.Boat : Any(kind, rockets) ? Motor.Rocket : Any(kind, big) ? Motor.Big : Any(kind, small) ? Motor.Small : Any(kind, cars) ? Motor.Car : pipes || engine ? Motor.Car : Motor.None;
        if (live && r.Motor is Motor.Car or Motor.Small or Motor.Big) r.Motor = Motor.Electric;
        /* a toy whines, a giant one growls */ float pitch = Math.Clamp(MathF.Pow((r.Motor == Motor.Big ? 8 : r.Motor == Motor.Small ? 2 : 4.3f) / metres, 0.3f), 0.55f, 1.9f), db = (noisy ? 4 : 0) - (mute ? 11 : 0) + Math.Clamp(6 * MathF.Log10(metres / 4), -9, 4); r.Top = r.Hot ? 17 : 11;
        void Bed(string bed, float idle, float full, float low, float high, bool drives = true) => r.Drones.Add(new(bed, idle + db, full + db, Math.Clamp(low * pitch, 0.3f, 2.4f), Math.Clamp(high * pitch, 0.3f, 2.4f), drives));
        switch (r.Motor)
        {
            case Motor.Car: Bed("engine", r.Hot ? -26 : -34, r.Hot ? -18 : -26, r.Hot ? 0.75f : 0.95f, r.Hot ? 2.1f : 1.6f); if (r.Hot) Bed("boat", -27, -20, 0.8f, 1.9f); break;   /* the growl under it: a big motor */
            case Motor.Small: Bed("engine", r.Hot ? -29 : -34, r.Hot ? -20 : -25, 1.1f, r.Hot ? 2.3f : 1.9f); break;
            case Motor.Big: Bed("engine", r.Hot ? -26 : -30, r.Hot ? -19 : -23, 0.6f, r.Hot ? 1.4f : 1.1f); Bed("boat", -31, -25, 0.6f, 1.1f); break;
            case Motor.Electric: Bed("hum", -37, r.Hot ? -25 : -29, 0.9f, r.Hot ? 2.2f : 1.7f); break;
            case Motor.Rotor: Bed("heli", -30, -21, 0.8f, 1.1f); break;
            case Motor.Rocket: Bed("blaze", -36, -20, 0.8f, 1.2f); break;
            case Motor.Boat: Bed("boat", -32, -23, 0.8f, r.Hot ? 1.7f : 1.25f); break;
        }
        pitch = Math.Clamp(MathF.Pow(1 / metres, 0.2f), 0.6f, 1.6f); db = Math.Clamp(8 * MathF.Log10(metres), -9, 5) + (noisy ? 4 : 0) - (mute ? 11 : 0);
        if (live && r.Motor != Motor.Electric) { Bed("hum", -34, -34, 1.2f, 1.2f, false); r.Beats.Add(new("zap", 3.1f, -31 + db, pitch)); } else if (!lives && r.Motor == Motor.None && Any(kind, machines)) Bed("hum", -40, -40, 1.1f, 1.1f, false);
        if (Any(w, bubbles)) Bed("fountain", -34, -34, 0.6f, 0.6f, false); if (Any(w, venom)) { if (lives) r.Beats.Add(new("deed.hiss", 5.3f, -30 + db, 0.8f * pitch)); else Bed("fountain", -36, -36, 0.5f, 0.5f, false); }
        if (Any(w, sizzles) && !kind.Contains("hot-dog") && !kind.Contains("hot-rod")) Bed("molten", -33, -33, 1.5f, 1.5f, false); if (!lives && Any(w, ticks)) r.Beats.Add(new("deed.tick", 1, -33 + db, pitch));
        if (r.Motor != Motor.None && Any(w, old)) r.Beats.Add(new("metal.hit.small", 0.9f, -33 + db, 0.9f)); return r;
    }
    /// <summary>How an animal calls, by what was said about it.</summary>
    public static Mood Of(string text, string recipe = null) { var w = Said(Mine(text, recipe)); return Any(w, angry) ? new(0.78f, 1.25f, 0.45f) : Any(w, calm) ? new(0.92f, 0.4f, 2.2f) : Any(w, glad) ? new(1.12f, 1, 0.6f) : Any(w, loud) ? new(1, 1.4f, 0.6f) : Any(w, quiet) ? new(1, 0.25f, 2.5f) : new(1, 1, 1); }
}
