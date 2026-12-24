using System.Collections.Generic;

namespace Deepmaw.Ui;

/// <summary>What the HUD shows. The game fills this in place (no new objects in play) and the HUD looks at it 15 times a second. No Godot types except the map's picture, so core can fill it.</summary>
public sealed class HudState
{
    public string Species = "deepmaw", Name = "DEEPMAW", Form = "";
    public float HeightM, EatsUpToM, Health = 1, Growth;      // Growth: 0..1 to the next step
    public string Mode = "", Clock = "", Progress = ""; public float World;   // Progress: the words under the bar, World: 0..1
    public readonly Power[] Powers = { new("atomic", "Atomic", "Creatures"), new("dash", "Dash", "Vehicles"), new("stomp", "Stomp", "Buildings"), new("sweep", "Sweep", "Army"), new("ray", "Ray", "Electric") };
    public readonly List<Rival> Rivals = new();
    public readonly List<Goal> Goals = new(); public string GoalsTitle = "";
    public readonly List<MapDot> Dots = new(); public Godot.Texture2D Map; public float Yaw;
    public string Notice = "", NoticeSub = "";                // the big words, one at a time

    public sealed class Power { public readonly string Id, Name, Food; public int Level, Have, Need; public float NeedHeight; public float Cooldown, CooldownMax; public bool Active; public Power(string id, string name, string food) { Id = id; Name = name; Food = food; } public bool Ready => Level > 0 && Cooldown <= 0; }
    public sealed class Rival { public string Species = "", Name = ""; public float HeightM, Health = 1, Ratio = 1; public bool Dead, Truce, Near; }   // Ratio: your size / its size; Near: close enough to matter now
    public sealed class Goal { public string Text = "", Count = ""; public bool Done, Optional; }
    public struct MapDot { public float X, Y; public string Species; public bool Me; }   // 0..1 on the map

    /// <summary>1.3 times bigger swallows the other (js/monster.js SWALLOW).</summary>
    public const float Swallow = 1.3f;
}
