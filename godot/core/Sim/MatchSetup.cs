namespace Deepmaw.Core;

public enum Weather { Clear, Rain, Storm, Mist, Snow, Changing }

/// <summary>What was chosen before a match: the rules (core/Modes/Setup.cs) and the look of the day. The set-up screen fills it, World.Setup carries it, every lane reads it.</summary>
public sealed class MatchSetup
{
    /// <summary>Null = no match rules: the hero walks alone (pictures, tests of a single lane).</summary>
    public Modes.Setup Rules;
    /// <summary>Clock time, 0 to 24.</summary>
    public float Hour = 16; public Weather Weather;
    uint seed = 7; float startR = 0.4f; Species hero = Species.Deepmaw;
    public uint Seed { get => Rules?.Seed ?? seed; set => seed = value; }
    public float StartR { get => Rules?.StartR ?? startR; set => startR = value; }
    public Species Hero { get => Rules?.Hero ?? hero; set => hero = value; }
}
