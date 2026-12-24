using System.Collections.Generic;

namespace Deepmaw.Core.Modes;

public enum ModeKind { Duel, Feast, Free, Survival }
public enum Level { Easy, Normal, Hard, Brutal }
public enum Ending { None, Won, Lost, Time }

/// <summary>One computer rival of a match.</summary>
public sealed class RivalSetup { public Species Species = Species.Gormaul; public Level Level = Level.Normal; public float Size = 1, Growth = 1, Speed = 1; /* dash, tail sweep and heat ray it begins with, 0 to 3 */ public int Powers; }

/// <summary>What the menu hands over. The numbers are the web version's defaults (js/ui.js Menu.cfg) after its round 33.</summary>
public sealed class Setup
{
    public ModeKind Kind; public uint Seed = 1; public Species Hero = Species.Deepmaw;
    public float StartR = 2.18f;
    /// <summary>Length of the match in seconds, 0 = no clock.</summary>
    public float Length = 480;
    /// <summary>Seconds until monsters can hurt each other (Survival: until they hunt you). Never = float.MaxValue.</summary>
    public float Truce = 30;
    /// <summary>Metres along the shore between two starting places.</summary>
    public float Apart = 300;
    public bool Events = true;
    /// <summary>World scale: false ends with the first island (the others are a view), true: whoever outgrows it swims on and eats the islands, up to 127 km. Isles has to be made with the same value.</summary>
    public bool Far;
    /// <summary>The city defends itself (core/Combat/Army.cs).</summary>
    public bool Army = true;
    /// <summary>Sharks and worse hunt whoever swims (core/Combat/Hunters.cs).</summary>
    public bool Hunters = true;
    /// <summary>Dash, tail sweep and heat ray the hero begins with, 0 to 3.</summary>
    public int Powers;
    public readonly List<RivalSetup> Rivals = new();
    /// <summary>Survival: how fast the monsters grow (1, 2, 4) and how keen they are on a person (0..1).</summary>
    public float MonsterGrowth = 2, Appetite = 0.55f;

    public static Setup Duel(uint seed, Species rival = Species.Gormaul, Level level = Level.Normal) { var s = new Setup { Kind = ModeKind.Duel, Seed = seed, Powers = 1, Army = level != Level.Easy /* a first duel is between two: with shells in its back a newcomer won 35 of 48, without 42 */ }; s.Rivals.Add(new RivalSetup { Species = rival, Level = level, Powers = 1 }); return s; }   // both begin with dash, sweep and ray: a duel is too short to earn them
    public static Setup Feast(uint seed) => new() { Kind = ModeKind.Feast, Seed = seed, StartR = 1.1f, Length = 600, Truce = 0 };   // the web gave 27 minutes for an island that is eaten in under ten: the clock never mattered
    public static Setup Free(uint seed, int rivals = 2, Level level = Level.Normal)
    {
        var s = new Setup { Kind = ModeKind.Free, Seed = seed, StartR = 1.1f, Length = 1800, Truce = 120, Apart = 420, Far = true }; Species[] kinds = { Species.Gormaul, Species.Skritch, Species.Ferrox };
        for (int i = 0; i < rivals; i++) s.Rivals.Add(new RivalSetup { Species = kinds[i % 3], Level = level }); return s;
    }
    public static Setup Survival(uint seed, int monsters = 2)
    {
        var s = new Setup { Kind = ModeKind.Survival, Seed = seed, StartR = 1.2f, Length = 300, Truce = 40 }; Species[] kinds = { Species.Deepmaw, Species.Gormaul, Species.Skritch, Species.Ferrox };
        for (int i = 0; i < monsters; i++) s.Rivals.Add(new RivalSetup { Species = kinds[i % 4] }); return s;
    }
}

/// <summary>How good a computer rival is (web: DIFF in js/ai.js; the fight itself reads Read, Wind, Dodge and Rest).</summary>
public readonly record struct Skill(float Growth, float Speed, float Aggression, float Read, float Wind, float Dodge, float Rest, float Damage)
{
    public static readonly Skill EasyOne = new(0.92f, 0.94f, 0.32f, 0.75f, 0.39f, 0.33f, 1.12f, 1);
    public static Skill Of(Level l) => l switch
    {
        Level.Easy => EasyOne,
        Level.Hard => new(1.035f, 1.055f, 0.8f, 0.26f, 0.26f, 0.56f, 0.62f, 1),
        Level.Brutal => new(1.05f, 1.08f, 0.95f, 0.22f, 0.22f, 0.62f, 0.6f, 1),
        _ => new(1.02f, 1.03f, 0.62f, 0.34f, 0.3f, 0.52f, 0.68f, 1),
    };
}
