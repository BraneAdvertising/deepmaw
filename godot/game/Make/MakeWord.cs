using Making;

namespace Deepmaw;

/// <summary>A typed phrase as a thing: the way from core/Make/Words.cs into the engine.</summary>
public static class MakeWord
{
    public static Making.Thing Thing(string words, uint seed, out float age) { var f = Words.Understand(words); age = f.Age; return Making.Life.Animals.Still(f.Make(seed)); }
}
