using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

public enum GameMode { FreePlay, Duel, Feast, Survival, Story }
public enum Difficulty { Easy, Normal, Hard, Brutal }
public enum Weather { Clear, Rain, Storm, Mist }

/// <summary>What was chosen before a match. The set-up screen fills it, World.Setup carries it, every lane reads it.</summary>
public sealed class MatchSetup
{
    public GameMode Mode = GameMode.FreePlay; public Species Hero = Species.Deepmaw;
    public readonly List<RivalSetup> Rivals = new(); public Difficulty Difficulty = Difficulty.Normal;
    /// <summary>Clock time, 0 to 24.</summary>
    public float Hour = 16; public Weather Weather;
    /// <summary>Metres from the feet to the top of the head.</summary>
    public float StartHeight = 2.5f; public float StartR => StartHeight / Growth.ModelHeight;
    /// <summary>Seconds; 0 = no limit.</summary>
    public float TimeLimit; public uint Seed = 7;
}
public readonly record struct RivalSetup(Species Species, Difficulty Difficulty);

public enum Outcome { Running, Won, Lost, TimeUp }

/// <summary>How the match stands. The rules of the mode write it, the interface reads it for every picture. Set Outcome last, once, when the end screen may come (after an ending scene).</summary>
public sealed class MatchState
{
    /// <summary>Seconds on the clock; infinite = the time played is shown instead.</summary>
    public float Left = float.PositiveInfinity;
    /// <summary>0 to 1 under the clock, and the words to it.</summary>
    public float Progress; public string ProgressText = "";
    public readonly List<Goal> Goals = new(); public string GoalsTitle = "";
    /// <summary>Big words in the middle, one at a time; empty = none.</summary>
    public string Notice = "", NoticeSub = "";
    public double Score; public bool Best; public int Stars;
    public Outcome Outcome; public string Title = "", Line = ""; public readonly List<(string Name, string Value)> Table = new();
    public sealed class Goal { public string Text = "", Count = ""; public bool Done, Optional; }
}
