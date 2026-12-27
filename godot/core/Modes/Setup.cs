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
    /// <summary>Free Play with the way up open: the rivals come one after the other, each once: the first at home, the next in the isles, the third on the continents. False (as on the web): all are there from the start.</summary>
    public bool InTurn;
    /// <summary>The city defends itself (core/Combat/Army.cs).</summary>
    public bool Army = true;
    /// <summary>Sharks and worse hunt whoever swims (core/Combat/Hunters.cs).</summary>
    public bool Hunters = true;
    /// <summary>Dash, tail sweep and heat ray the hero begins with, 0 to 3.</summary>
    public int Powers;
    /// <summary>How fast the hero grows, 0.25 to 4 times.</summary>
    public float Growth = 1;
    /// <summary>Rivals ease off when far ahead of the hero and hurry when far behind.</summary>
    public bool Catchup = true;
    /// <summary>Where it begins: 0 the city, 1 isles, 2 archipelago, 3 continents, 4 solar system, 5 cosmos. Set it with BeginIn: a later world has its own size and needs the wide sea.</summary>
    public int StartStage;
    public void BeginIn(int stage) { StartStage = System.Math.Clamp(stage, 0, 5); if (StartStage == 0) return; Far = true; if (StartStage > 3) Earth = false; StartR = StartStage >= 4 ? Story.Heavens.Least(StartStage == 5) : 1.05f * Ladder.Stages[StartStage].From; }
    /// <summary>With Far: the way ends when the last continents are too small, on the Earth; false: it leads on to the stars.</summary>
    public bool Earth;
    /// <summary>Size of the first island (0.75 to 1.2, as on the web: its radius goes with the power of 0.85) and how many people and cars its city has (0.7 to 1.25).</summary>
    public float Land = 1, Density = 1; public float Radius(float usual) => Land == 1 ? usual : usual * MathF.Pow(Land, 0.85f);
    public readonly List<RivalSetup> Rivals = new();
    /// <summary>Survival: how fast the monsters grow (1, 2, 4) and how keen they are on a person (0..1).</summary>
    public float MonsterGrowth = 2, Appetite = 0.55f;

    public static Setup Duel(uint seed, Species rival = Species.Gormaul, Level level = Level.Normal) { var s = new Setup { Kind = ModeKind.Duel, Seed = seed, Powers = 1, Army = level != Level.Easy /* a first duel is between two: with shells in its back a newcomer won 35 of 48, without 42 */ }; s.Rivals.Add(new RivalSetup { Species = rival, Level = level, Powers = 1 }); return s; }   // both begin with dash, sweep and ray: a duel is too short to earn them
    public static Setup Feast(uint seed) => new() { Kind = ModeKind.Feast, Seed = seed, StartR = 1.1f, Length = 600, Truce = 0 };   // the web gave 27 minutes for an island that is eaten in under ten: the clock never mattered
    public static Setup Free(uint seed, int rivals = 2, Level level = Level.Normal)
    {
        var s = new Setup { Kind = ModeKind.Free, Seed = seed, StartR = 1.1f /* a person, as on the web: from 23 cm the first five minutes bring next to nothing */, Length = 0 /* it ends where the way ends */, Truce = 120, Apart = 420, Far = true }; Species[] kinds = { Species.Gormaul, Species.Skritch, Species.Ferrox };
        for (int i = 0; i < rivals; i++) s.Rivals.Add(new RivalSetup { Species = kinds[i % 3], Level = level }); return s;
    }
    /// <summary>Survival with a maker (Maker/Maker.cs), step A: one monster of five metres, one person, four minutes until the helicopter.</summary>
    public bool Makes; /* where: 0 somewhere near the shore, 1 the middle of the town among the high houses */ public int Quarter; public static Setup Making(uint seed, int monsters = 1, Species first = Species.Deepmaw, int quarter = 0) { var s = Survival(seed, monsters); s.Makes = true; s.StartR = 2.2f; s.Length = 240; s.Appetite = 0.8f; s.Truce = 12; s.MonsterGrowth = 1; s.Quarter = quarter; for (int i = 0; i < s.Rivals.Count; i++) s.Rivals[i].Species = (Species)(((int)first + i) % 4); return s; }
    /// <summary>Peace: no monster at all, no clock, and charge without end: for building and trying words. Grows: see Young.</summary>
    public bool Peace, Grows;
    /// <summary>The night as it is played: the monster comes ashore no taller than a person and eats its way up, one lives in the town and builds meanwhile (the pace of Survival in the web version). Making alone is a monster of five metres that is there at once.</summary>
    public Setup Young() { Grows = true; StartR = 0.55f; Truce = 75; Length = 480; MonsterGrowth = 2; return this; }
    public static Setup Survival(uint seed, int monsters = 2)
    {
        var s = new Setup { Kind = ModeKind.Survival, Seed = seed, StartR = 1.2f, Length = 300, Truce = 40 }; Species[] kinds = { Species.Deepmaw, Species.Gormaul, Species.Skritch, Species.Ferrox };
        for (int i = 0; i < monsters; i++) s.Rivals.Add(new RivalSetup { Species = kinds[i % 4] }); return s;
    }
}

/// <summary>How good a computer rival is (web: DIFF in js/ai.js; the fight itself reads Read, Wind, Dodge and Rest).</summary>
public readonly record struct Skill(float Growth, float Speed, float Aggression, float Read, float Wind, float Dodge, float Rest, float Damage)
{
    /// <summary>How clever it fights against a person, 0 to 1 (fight lane): sees an opening and uses it, does not run into a raised guard but waits until it drops, and does not snap too early from too far away.</summary>
    public float Wit { get; init; } = 0.4f;
    public static readonly Skill EasyOne = new(0.905f, 0.92f, 0.29f, 0.79f, 0.405f, 0.31f, 1.18f, 1) { Wit = 0.1f };
    /// <summary>Set by whole duels in the real town with two test players. The one that plays like a person (core/Play/HumanPilot) counts: it should win about 80, 62, 41 and 22 %, all four species as the rival (`test/fight -- level 80 Hard`); Pilot of skill 0.3 wins more (docs/AI_LOG.md has both).</summary>
    public static Skill Of(Level l) => l switch
    {
        Level.Easy => EasyOne,
        Level.Hard => new(1.032f, 1.053f, 0.8f, 0.248f, 0.259f, 0.572f, 0.575f, 1) { Wit = 0.85f },
        Level.Brutal => new(1.07f, 1.105f, 0.96f, 0.15f, 0.212f, 0.68f, 0.42f, 1) { Wit = 1 },
        _ => new(0.983f, 0.999f, 0.452f, 0.625f, 0.34f, 0.378f, 1.01f, 1) { Wit = 0.3f },
    };
}
