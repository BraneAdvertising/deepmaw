using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>What happened in a step. The engine side turns these into sound, effects and shaking; rules never call the engine.</summary>
public enum EventKind { Step, Eat, Crush, Land, Jump, Splash, Grow, Bite, Hurt, Break, Boom, Death, Unlock,
    /* fight (core/Combat): Size is the strength in metres of the one who does it */ Blow, Clash, Tear, Down, Up, Sweep, Ray, Throw, Free, Miss, Dash, Quake, Charge, Blast, Fizzle,
    /* a body pushed a tree over (Food.Felled) */ Fell,
    /* the army (core/Combat/Army.cs): Actor is the index in Army.Units, Target the monster. Impact: Size is the radius of the blast */ Siren, Shot, Impact, Wreck,
    /* a smaller one is seized before it is swallowed: Actor has it, Target struggles; if it gets away: Free */ Seize,
    /* hunters of the sea (core/Combat/Hunters.cs): Actor is the index in Hunters.All, Size its length. Seen first, about to come, has bitten, beaten or eaten */ Fin, Lunge, Maul, Beaten,
    /* online: a thing that seemed eaten is still there */ Back,
    /* a burst from a rifle: Actor is the index in Army.Soldiers */ Rifle,
    /* a thing too large for one mouthful has lost a bite (Food.Left); a tree or lamp was run against and stands */ Nibble, Shake,
    /* a hit into an opening (core/Combat/Openings.cs): Actor gave it, Target had missed or bitten into a guard */ Counter }

public readonly record struct SimEvent(EventKind Kind, float X, float Y, float Z, float Size, int Actor, int Target);

/// <summary>Everything that exists in one match. One call of Step moves it on by 1/60 s.</summary>
public sealed class World
{
    public const float Dt = 1f / 60f;
    public readonly Island Island;
    public readonly Sea Sea;
    public readonly Food Food;
    public readonly List<Monster> Monsters = new();
    /// <summary>Lanes add their own systems here (people, traffic, police, buildings, story); they run in this order after the monsters.</summary>
    public readonly List<ISystem> Systems = new();
    /// <summary>What stands in the way of a body; the city sets it.</summary>
    /// <summary>The players are friends and walk through each other (story for two: doors and streets are narrow, and a guest's own body is guessed right).</summary>
    public bool Mates;
    public IObstacles Obstacles;
    /// <summary>Set by Scatter.Fill; null in tests of a bare island.</summary>
    public Town Town; public Crowd Crowd; public Furniture Furniture; public Poles Poles; public Breaking Breaking;
    /// <summary>The bodies as they are shown, for rules that ask what they touch (core/Body/Outline.cs).</summary>
    public Body.Bodies Bodies => bodies ??= new Body.Bodies(this); Body.Bodies bodies; /* a guest never asks: poses come out a little different on another kind of processor (net_test) */ public bool Posed => bodies != null;
    /// <summary>Filled during a step, read by the engine side, then cleared by it.</summary>
    public readonly List<SimEvent> Events = new(256);
    /// <summary>Where in Events this step begins: systems read from here what has just happened.</summary>
    public int Fresh { get; private set; }
    public readonly Rng Rng;
    public float Time { get; private set; }
    public long Tick { get; private set; }

    /// <summary>The choices this match was started with, and the rules that judge it (null without rules).</summary>
    public readonly MatchSetup Setup; public Modes.Match Match;
    /// <summary>Who fights here and which army answers: those of the match, or the story's own (it has no match).</summary>
    public Combat.Brawl Fights { get => fights ?? Match?.Brawl as Combat.Brawl; set => fights = value; } public Combat.Army Troops { get => troops ?? Match?.Army; set => troops = value; } Combat.Brawl fights; Combat.Army troops;
    /// <summary>The sea and the islands beyond the first one; null: none.</summary>
    public Isles Isles;
    /// <summary>The reefs of the first island; null: none (core/Sea).</summary>
    public Reef Reef;
    /// <summary>The animals of the sea round the first island; null: none (core/Sea).</summary>
    public SeaLife Life;
    /// <summary>The small animals of the beach that run from feet (core/World/Scurry.cs).</summary>
    public Scurry Crabs;
    /// <summary>Wrecks and bones on its bed.</summary>
    public Wrecks Wrecks;

    public World(MatchSetup setup, float islandRadius = 560) : this(setup.Seed, setup.Rules?.Radius(islandRadius) ?? islandRadius) { Setup = setup; Blow(); }
    /// <summary>The sea goes with the weather. The same on every PC: it follows from seed and clock (World/Skyfall.cs).</summary>
    void Blow() => Sea.Gale = Skyfall.Gale(Setup.Weather, Setup.Seed, Tick * Dt /* not Time: the host adds it up, the guest multiplies */);
    public World(uint seed, float islandRadius = 560) { Setup ??= new MatchSetup { Seed = seed }; Rng = new Rng(seed ^ 0x9e37); Island = new Island(seed, islandRadius); Sea = new Sea(Island, seed); Food = new Food(Island.Half); }

    /// <summary>A cheat was used (core/Play/Cheats.cs): nothing that happens in this world is written into the save.</summary>
    public bool Cheated;
    public Monster Add(Monster m) { m.Id = Monsters.Count; Monsters.Add(m); m.Y = m.PrevY = MathF.Max(Island.HeightAt(m.X, m.Z), -0.72f * m.R); return m; }

    public void Step()
    {
        Tick++; Time += Dt; Fresh = Events.Count; if (Setup.Weather == Weather.Changing) Blow();
        for (int i = 0; i < Monsters.Count; i++) if (Monsters[i].Alive) Monsters[i].Step(this, Dt);
        for (int i = 0; i < Systems.Count; i++) Systems[i].Step(this, Dt);
    }
    /// <summary>Online guest: the clock follows the host's (ships sail by it); the guest never calls Step.</summary>
    public void At(long tick) { Tick = tick; Time = tick * Dt; if (Setup.Weather == Weather.Changing) Blow(); }
    public void Emit(EventKind k, float x, float y, float z, float size, int actor, int target = -1) { if (k == EventKind.Death && target >= 0 && target < Monsters.Count) Monsters[target].Frenzy?.Swallowed(); if (Events.Count < 4096) Events.Add(new SimEvent(k, x, y, z, size, actor, target)); }
}

public interface ISystem { void Step(World w, float dt); }

public interface IObstacles
{
    /// <summary>Pushes a round body out of what it cannot walk through. y0..y1 is the height it fills.</summary>
    void Collide(ref float x, ref float z, float radius, float y0, float y1);
    /// <summary>Height of the floor a body of this radius stands on at or below y (roofs, bridges), or NaN for the ground.</summary>
    float FloorAt(float x, float z, float y, float radius);
    /// <summary>The same for a body that breaks houses (City/Breaking.cs): only what it cannot break stops it. What it touches gives way by itself.</summary>
    void Walls(ref float x, ref float z, float radius, float y0, float y1) => Collide(ref x, ref z, radius, y0, y1);
    /// <summary>The same for such a body: it treads houses down instead of climbing them, so of houses only roofs up to low count; rubble up to y.</summary>
    float FloorOver(float x, float z, float y, float low) => FloorAt(x, z, y, 0);
}

/// <summary>Turns uneven frames into even steps. Blend is how far the picture stands between the last two steps.</summary>
public sealed class Clock
{
    double left;
    public float Blend { get; private set; }
    public float Scale = 1;
    /// <summary>Number of steps for this frame; after a long hitch the rest is dropped instead of caught up.</summary>
    public int Advance(double frame, int most = 5)
    {
        left += Math.Min(frame, 0.25) * Scale; int n = (int)(left / World.Dt);
        if (n > most) { left = 0; n = most; } else left -= n * (double)World.Dt;
        Blend = (float)(left / World.Dt); return n;
    }
}
