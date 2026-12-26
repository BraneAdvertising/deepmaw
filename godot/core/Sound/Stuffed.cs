using System;
using Making;

namespace Deepmaw.Core.Sound;

/// <summary>Seven kinds of stuff an ear can tell apart, and plastic, which is none of them.</summary>
public enum Matter : byte { Glass, Wood, Metal, Stone, Soft, Water, Paper, Plastic }
/// <summary>What happens to a thing: it gives way, meets the ground, is struck, puts itself together, rolls.</summary>
public enum Does : byte { Break, Fall, Hit, Made, Roll }

/// <summary>How any thing sounds: by what it is made of and how large it is, never by its name. The recordings are those of tools/port/sound/stuff.py: each kind of stuff as a cup, a chair and a car; between them, and for gold beside tin, the speed bends them.</summary>
public static class Stuffed
{
    public static readonly string[] Sizes = { "small", "middle", "big" }; static readonly float[] Metres = { 0.15f, 0.9f, 5 };
    /// <summary>The stuffs that are known by name; a new one is sorted by its numbers.</summary>
    public static Matter Of(Stuff s) => s.Name switch
    {
        "glass" or "china" or "clay" or "tile" or "ice" or "light" or "jewel" => Matter.Glass, "wood" or "plank" or "horn" or "chitin" => Matter.Wood, "plastic" => Matter.Plastic, "water" or "oil" or "honey" or "cream" or "glue" => Matter.Water,
        "paper" or "card" or "leaf" or "straw" or "feather" => Matter.Paper, "plaster" => Matter.Stone, "soil" or "snow" or "eye" or "chocolate" or "wax" or "soap" => Matter.Soft, _ => Sorted(s),
    };
    static Matter Sorted(Stuff s) => s.Hard <= 0 ? Matter.Water : s.Metal >= 0.3f || s.Conducts ? Matter.Metal : s.Hard >= 0.5f ? s.Density >= 1500 ? Matter.Stone : Matter.Wood : s.Burns && s.Hard >= 0.3f && s.Density < 1100 ? Matter.Wood : s.Burns && s.Hard <= 0.05f && s.Density < 800 && s.Rough < 0.93f && !s.Food ? Matter.Paper : Matter.Soft;
    /// <summary>Higher or deeper than the others of its kind.</summary>
    static float Pitch(Stuff s) => s.Name switch { "china" => 1.1f, "clay" => 0.62f, "tile" => 0.58f, "ice" => 0.85f, "jewel" => 1.35f, "gold" => 0.72f, "iron" => 0.78f, "silver" => 1.15f, "aluminium" => 1.25f, "zinc" => 0.95f, "bronze" => 0.88f, "marble" => 1.12f, "plaster" => 0.8f, "concrete" => 0.82f, "brick" => 0.92f, "horn" or "chitin" => 1.3f, "rubber" => 0.85f, "feather" => 1.15f, _ => 1 };
    /// <summary>Which of the three recordings lies nearest to so many metres.</summary>
    public static int Nearest(float metres) { float m = MathF.Log(MathF.Max(1e-3f, metres)); return m < 0.5f * (MathF.Log(Metres[0]) + MathF.Log(Metres[1])) ? 0 : m < 0.5f * (MathF.Log(Metres[1]) + MathF.Log(Metres[2])) ? 1 : 2; }
    /// <summary>The name of the recording and the speed that bends it to this size and stuff. Making takes 0.4 s whatever it is.</summary>
    public static (string Name, float Speed) Sound(Stuff s, Does d, float metres)
    {
        int i = Nearest(metres); float to = MathF.Pow(Metres[i] / MathF.Max(1e-3f, metres), 0.3f) * Pitch(s); return (Name(Of(s), d, i), d is Does.Made or Does.Roll ? 1 : Math.Clamp(to, 0.45f, 1.7f));
    }
    static readonly string[] names = Table(); static string[] Table() { var l = new string[8 * 5 * 3]; for (int m = 0; m < 8; m++) for (int d = 0; d < 5; d++) for (int i = 0; i < 3; i++) l[(m * 5 + d) * 3 + i] = $"{((Matter)m).ToString().ToLowerInvariant()}.{((Does)d).ToString().ToLowerInvariant()}.{Sizes[i]}"; return l; }
    public static string Name(Matter m, Does d, int size) => names[((int)m * 5 + (int)d) * 3 + size];
    static readonly float[] Loud = { -22, -23, -22, -21.5f, -28, -25, -31, -26 }, Less = { 0, -5, -3, -6, -9 };
    /// <summary>LUFS next to it. strength 0 to 1; tall: how tall the one who hears is, in metres: a giant hears a cup faintly.</summary>
    public static float Level(Matter m, Does d, float metres, float strength, float tall)
    {
        float size = Math.Clamp(8 * MathF.Log10(MathF.Max(1e-3f, metres) / 0.9f), -8, 6), q = metres / MathF.Max(0.01f, tall), far = q < 0.1f ? MathF.Max(-26, 12 * MathF.Log10(q / 0.1f)) : 0; return Loud[(int)m] + Less[(int)d] + size + far + 20 * MathF.Log10(0.2f + 0.8f * Math.Clamp(strength, 0, 1));
    }
    /// <summary>How fast the recording of a rolling thing runs so that its turns are those of the thing; 0: too slow to be heard.</summary>
    public static float Turns(float metres, float speed) { int i = Nearest(metres); float turn = 0.22f * MathF.Pow(0.95f / 0.22f, 0.5f * i), a = speed / (MathF.PI * MathF.Max(0.01f, metres)); return speed < 0.12f * MathF.Sqrt(9.8f * MathF.Max(0.01f, metres)) ? 0 : Math.Clamp(a * turn, 0.55f, 1.8f); }
}

/// <summary>The voice of an animal made from a word: one for each family that has a fitting free recording. Everything else is silent rather than wrong: giraffe, shark, octopus, crab and spider are as good as mute in nature (docs/SOUND.md).</summary>
public static class Calls
{
    /// <summary>What the player said, where the thing is only a stand-in for it (a goose is a white duck), then the recipe. Null: silent. metres: how large such an animal is in nature, from nose to tail.</summary>
    public static (string Cue, float Metres)? Of(string recipe, string said = null) => One(Last(said)) ?? (Dumb(Last(said)) ? null : One(recipe));
    /// <summary>"a big white goose" is a goose.</summary>
    static string Last(string said) { if (string.IsNullOrWhiteSpace(said)) return null; said = said.Trim().ToLowerInvariant(); int i = said.LastIndexOf(' '); return i < 0 ? said : said[(i + 1)..]; }
    /// <summary>Drawn as something else that has a voice, but not this one.</summary>
    static bool Dumb(string w) => w is "hamster" or "gerbil" or "hyena" or "coyote" or "jackal" or "bison" or "buffalo" or "moose" or "orangutan";
    static (string, float)? One(string w) => w switch
    {
        "horse" or "pony" or "foal" or "stallion" or "mare" or "unicorn" or "pegasus" => ("call.horse", 2.4f), "donkey" or "mule" => ("call.donkey", 1.9f), "zebra" => ("call.zebra", 2.3f), "camel" or "dromedary" => ("call.camel", 3), "elephant" => ("call.elephant", 5), "chimpanzee" or "chimp" => ("call.chimpanzee", 0.9f), "gorilla" => ("call.gorilla", 1.6f), "peacock" => ("call.peacock", 2), "panda" => ("call.panda", 1.6f), "penguin" => ("call.penguin", 0.7f), "snake" or "cobra" => ("call.snake", 1.4f), "rabbit" or "bunny" or "hare" => ("call.rabbit", 0.45f), "cow" or "bull" or "calf" or "ox" => ("call.cow", 2.4f), "pig" or "piglet" or "hog" or "boar" => ("call.pig", 1.4f), "sheep" or "lamb" or "ram" or "ewe" => ("call.sheep", 1.2f), "goat" => ("call.goat", 1.1f),
        "dog" or "puppy" or "hound" => ("call.dog", 1), "wolf" => ("call.wolf", 1.4f), "fox" => ("call.fox", 0.9f), "bear" or "grizzly" => ("call.bear", 2), "polar bear" => ("call.bear", 2), "deer" or "elk" or "stag" or "reindeer" => ("call.deer", 2.1f), "fawn" => ("call.fawn", 1.1f), "cat" or "kitten" or "kitty" => ("call.cat", 0.6f), "lion" or "lioness" or "tiger" or "leopard" or "jaguar" => ("call.lion", 2.2f), "monkey" => ("call.monkey", 0.7f), "mouse" or "rat" => ("call.mouse", 0.2f),
        "duck" or "duckling" => ("call.duck", 0.5f), "goose" => ("call.goose", 0.8f), "chicken" or "hen" => ("call.hen", 0.4f), "rooster" or "cock" or "cockerel" => ("call.rooster", 0.5f), "crow" or "raven" => ("call.raven", 0.5f), "pigeon" or "dove" => ("call.pigeon", 0.33f), "parrot" => ("call.parrot", 0.5f), "owl" => ("call.owl", 0.4f),
        "eagle" => ("call.eagle", 0.9f), "swan" => ("call.swan", 1.5f), "gull" or "seagull" => ("call.gull", 0.6f), "crocodile" or "alligator" => ("call.crocodile", 3.2f), "whale" => ("call.whale", 13), "dolphin" or "porpoise" => ("call.dolphin", 2.5f), "frog" or "toad" => ("call.frog", 0.1f), "dinosaur" => ("call.dinosaur", 8), _ => null,
    };
    public static readonly string[] Families = { "horse", "elephant", "chimpanzee", "gorilla", "peacock", "panda", "penguin", "snake", "rabbit", "donkey", "zebra", "camel", "cow", "pig", "sheep", "goat", "deer", "fawn", "bear", "fox", "crocodile", "whale", "dolphin", "eagle", "swan", "gull", "dog", "wolf", "cat", "lion", "monkey", "mouse", "duck", "goose", "hen", "rooster", "raven", "pigeon", "parrot", "owl", "frog", "dinosaur" };
    /// <summary>A mouse as large as a house squeaks deeper: the speed of its voice.</summary>
    public static float Speed(float natural, float metres) => Math.Clamp(MathF.Pow(natural / MathF.Max(0.01f, metres), 0.4f), 0.35f, 1.8f);
}
