using System;

namespace Deepmaw.Core;

public enum Power { Atomic, Dash, Stomp, Sweep, Ray }

/// <summary>
/// The five claws of a monster: what it ate unlocks and strengthens them (web: ABIL and unlockAbility in js/monster.js). Unlocking is done here; whoever carries out a power reads Level
/// and calls Use, which starts the cooldown.
/// </summary>
public sealed class Powers
{
    public const int Count = 5;
    /// <summary>Meals and size needed for levels 1 to 3, and the seconds between two uses at each level.</summary>
    static readonly int[][] Meals = { new[] { 120, 400, 1200 }, new[] { 3, 20, 80 }, new[] { 40, 300, 2500 }, new[] { 1, 6, 12 }, new[] { 2, 15, 60 } };
    static readonly float[][] Sizes = { new[] { 28f, 50, 85 }, new[] { 2.2f, 5.5f, 11 }, new[] { 6f, 9, 12 }, new[] { 4f, 8, 12 }, new[] { 2.8f, 6.5f, 12 } };
    static readonly float[][] Waits = { new[] { 270f, 270, 270 }, new[] { 7f, 6, 5 }, new[] { 9f, 8, 7 }, new[] { 8f, 7, 6 }, new[] { 0f, 0, 0 } };
    static readonly Power[] Order = { Power.Dash, Power.Ray, Power.Sweep, Power.Atomic, Power.Stomp };   // who comes first when several are earned at once
    const float GapAny = 2.5f, GapNew = 20;                                                      // seconds between two unlocks, and between two new powers

    readonly int[] have = new int[Count], level = new int[Count]; readonly float[] wait = new float[Count], waitMax = new float[Count]; readonly bool[] active = new bool[Count];
    float sinceAny = 1e6f, sinceNew = 1e6f, look;
    /// <summary>False holds a power back for now (a rival must not get the Atomic Breath early); set by the rules of the fight.</summary>
    public Func<Power, bool> Allowed;
    /// <summary>The first dash is also earned by so many meals of any kind (0: only by cars). For the hero of a match from the menu: who began in the sea or on the sand waited three minutes for his first power, or for ever.</summary>
    public int Early; int meals;

    public int Have(Power p) => have[(int)p]; public int Level(Power p) => level[(int)p]; public float Cooldown(Power p) => wait[(int)p]; public float CooldownMax(Power p) => waitMax[(int)p];
    public bool Ready(Power p) => level[(int)p] > 0 && wait[(int)p] <= 0; public bool Active(Power p) => active[(int)p]; public void SetActive(Power p, bool on) => active[(int)p] = on;
    /// <summary>Meals for the next level (the last level's when there is none).</summary>
    public int Need(Power p) => Meals[(int)p][Math.Min(2, level[(int)p])];
    /// <summary>The size R that the next level still waits for, or 0.</summary>
    public float NeedR(Power p, float r) { int l = level[(int)p]; return l < 3 && have[(int)p] >= Meals[(int)p][l] && r < Sizes[(int)p][l] ? Sizes[(int)p][l] : 0; }
    /// <summary>The size R of the next level, whatever has been eaten.</summary>
    public float SizeFor(Power p) => Sizes[(int)p][Math.Min(2, level[(int)p])];
    /// <summary>Online guest: seconds left, as the host has them.</summary>
    public void SetWait(Power p, float left) { int i = (int)p; wait[i] = left; waitMax[i] = left <= 0 ? 0 : MathF.Max(left, Waits[i][Math.Max(1, level[i]) - 1]); }
    public void SetLevel(Power p, int l) => level[(int)p] = Math.Clamp(l, 0, 3);
    /// <summary>Who begins a match at this size has eaten its way there: the claws it would have earned by now, never fewer than it holds.</summary>
    public void Fit(float r)
    {
        for (int i = 0; i < Count; i++) { if (Allowed != null && !Allowed((Power)i)) continue; int l = 0; while (l < 3 && r >= Sizes[i][l]) l++; if (l <= level[i]) continue; level[i] = l; have[i] = Math.Max(have[i], Meals[i][l - 1]); }
    }

    public bool Use(Power p) { int i = (int)p; if (!Ready(p)) return false; wait[i] = waitMax[i] = Waits[i][level[i] - 1]; return true; }

    /// <summary>What was eaten since the match began, for the page at the end; no rule asks for it.</summary>
    public enum Meal { People, Animals, Vehicles, Trees, Army, Storeys, Islands, Worlds, Things /* lamps, benches, bins, rubble: what has no kind of its own */ } public readonly int[] Menu = new int[9];
    void Count_(FoodKind k)
    {
        int n = (int)k; var t = n is >= 16 and <= 22 or 60 or 61 ? Story.Tribe.Thing : Story.Shore.TribeOf(n); int g = n is 16 or 17 or 18 ? 6 : n is 60 or 61 ? 7 : n == 19 ? 2 : n is 20 or 22 ? 5 : n == 21 ? 3 : k switch { FoodKind.Person => 0, FoodKind.Animal or FoodKind.Fish => 1, FoodKind.Car or FoodKind.Truck or FoodKind.Boat => 2, FoodKind.Tree => 3, FoodKind.Police or FoodKind.Tank => 4, _ => (t & Story.Tribe.Person) != 0 ? 0 : (t & Story.Tribe.Life) != 0 ? 1 : 8 }; Menu[g]++;
    }
    public void Ate(FoodKind k)
    {
        Count_(k); meals++;
        switch (k)
        {
            case FoodKind.Person: case FoodKind.Animal: case FoodKind.Fish: have[(int)Power.Atomic]++; break;
            case FoodKind.Car: case FoodKind.Truck: case FoodKind.Boat: have[(int)Power.Dash]++; break;
            case FoodKind.Bench: case FoodKind.Debris: case FoodKind.Rock: have[(int)Power.Stomp]++; break;
            case FoodKind.Police: case FoodKind.Tank: have[(int)Power.Sweep]++; break;
            case FoodKind.Lamp: have[(int)Power.Ray]++; break;
            /* who lives there is eaten with it. Without them a player who left the first island with fewer than 120 living things found none from R 28 to 89,000 (docs/PORT_MEASURES.md, "Atomic Breath") */
            case Isles.ShipKind: have[(int)Power.Atomic] += 5; break; case Isles.BlockKind: have[(int)Power.Atomic] += 8; break; case Isles.CityKind: have[(int)Power.Atomic] += 40; break; case Isles.IsletKind: have[(int)Power.Atomic] += 2; break; case Isles.IsleKind: have[(int)Power.Atomic] += 10; break;
            default: if ((Story.Shore.TribeOf((int)k) & Story.Tribe.Life) != 0) have[(int)Power.Atomic]++; break;   // the creatures of the shore
        }
    }
    /// <summary>What was eaten before (the story carries it from chapter to chapter).</summary>
    public void SetHave(Power p, int n) => have[(int)p] = Math.Max(0, n);
    /// <summary>For what is not a thing in Food: a storey of a building for Stomp, for example.</summary>
    public void Add(Power p, int n = 1) { have[(int)p] += n; if (p == Power.Stomp) Menu[(int)Meal.Storeys] += n; }

    public void Step(World w, Monster m, float dt)
    {
        for (int i = 0; i < Count; i++) wait[i] = MathF.Max(0, wait[i] - dt); sinceAny += dt; sinceNew += dt; if ((look -= dt) > 0) return; look = 0.4f;
        foreach (var p in Order)
        {
            int i = (int)p, l = level[i]; if (l >= 3 || have[i] < Meals[i][l] && !(p == Power.Dash && l == 0 && Early > 0 && meals >= Early) || m.R < Sizes[i][l] || sinceAny < GapAny || (l == 0 && sinceNew < GapNew) || (Allowed != null && !Allowed(p))) continue;
            level[i] = l + 1; sinceAny = 0; if (l == 0) sinceNew = 0; w.Emit(EventKind.Unlock, m.X, m.Y, m.Z, l + 1, m.Id, i); return;
        }
    }
}
