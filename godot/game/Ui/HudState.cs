using System.Collections.Generic;

namespace Deepmaw.Ui;

/// <summary>What the HUD shows. The game fills this in place (no new objects in play) and the HUD looks at it 15 times a second. No Godot types except the map's picture, so core can fill it.</summary>
public sealed class HudState
{
    public string Species = "deepmaw", Name = "DEEPMAW", Form = "";
    public float HeightM, Health = 1, Growth;      // Growth: 0..1 to the next step
    /// <summary>What goes down at a touch at this size, in words, long and short, from the rule itself (core/Food/Mouth.cs).</summary>
    public string Eats = "", EatsShort = "", Prey = "things"; float eatsAt = -1; bool eatsOut, eatsWay; int eatsIn;
    public void Feed(float r, bool isles, bool space)
    {
        int unit = UiSettings.Imperial ? 1 : 0; if (System.MathF.Abs(r - eatsAt) < 0.004f * r && isles == eatsOut && space == eatsWay && unit == eatsIn) return; eatsAt = r; eatsOut = isles; eatsWay = space; eatsIn = unit;
        var m = Core.Mouth.Best(r); Prey = m?.Name ?? "things"; Eats = m == null ? "" : "eats " + m.Name; EatsShort = Eats; if (!isles || r < Core.Mouth.IslesFrom) return;
        string wide = UiSettings.Length(Core.Mouth.Widest(r)); Prey = space ? "worlds" : "islands"; Eats = (space ? "eats worlds up to " : r < 6000 ? "eats islands up to " : "eats land up to ") + wide; EatsShort = space ? "eats worlds" : r < 6000 ? "eats islands" : "eats land";
    }
    /// <summary>Somebody hunts the hero; the others are people, not rivals of the computer (Calm).</summary>
    public bool Chased, Friends;
    public string Mode = "", Clock = "", Progress = ""; public float World;   // Progress: the words under the bar, World: 0..1
    public readonly Power[] Powers = { new("atomic", "Atomic", "Eat people"), new("dash", "Dash", "Eat cars"), new("stomp", "Stomp", "Eat buildings"), new("sweep", "Sweep", "Eat soldiers"), new("ray", "Ray", "Eat lamps") };
    public readonly List<Rival> Rivals = new();
    public readonly List<Goal> Goals = new(); public string GoalsTitle = "";
    public readonly List<MapDot> Dots = new(); public Godot.Texture2D Map; public float Yaw;
    /// <summary>Which part of the picture Map the small map shows: the place in its middle (0..1 of the picture) and how large (1 = all of it). Lands: islands beyond it, from the map's middle, 1 = its whole width. LandsAt changes with them.</summary>
    public float MapX = 0.5f, MapY = 0.5f, MapZoom = 1; public bool HomeGone, Space; public int LandsAt; public readonly List<Land> Lands = new(); public struct Land { public float X, Y, R; public bool Town; public byte Orb; /* 0 land, else OrbKind + 1 */ }
    public int Mult = 1; public float MultNext, MultLeft; public double Score;   // the frenzy: x2 to x10, 0..1 to the next, 0..1 of the time left
    /// <summary>Signs over the world: X, Y 0..1 on the screen; Off = outside it, then Angle points there. Moved for every picture.</summary>
    public readonly List<Mark> Marks = new(); public enum MarkKind { Prize, Bounty, Rival, Goal, Food } public struct Mark { /* inside the picture, but a house stands before it; Near: metres, for those of whom the nearer one comes first (0: as they come) */ public bool Behind; public float Near; public MarkKind Kind; public float X, Y, Angle; public bool Off; public string Species, Text; }
    /// <summary>Set while the player is a person on foot (Survival); the blocks show that person instead of a monster. Danger: 0 unseen, 1 searched for, 2 seen.</summary>
    /// <summary>The person on foot in the picture, units of the HUD; null: none, or behind the lens.</summary>
    public Godot.Rect2? Person;
    /// <summary>What stands under the clock is the task of a fight, not news: larger.</summary>
    public bool Task;
    public Walker Foot; public sealed class Walker { /* with a maker: what keeps the monster busy, or that it is near; null: nothing to say */ public string Busy; public float Stamina = 1, LidWait, Under; public bool Winded, Sprint, Crouch, Dive, /* at a wheel: the look back is of use */ Drives; /* the maker's mode: only the keys that are of use now, and the deed stands at its thing (MakerHud) */ /* this player is the monster in a match against people: how many are left */ public bool Beast, Bites; public int Left; public bool Few, Maker, /* the hunt has not begun */ Early, /* this player is out and watches */ Out, AtThing, /* the board of letters stands where the keys stand */ Spelling; public int Flares, Danger; public string Use = ""; /* crouches beside something that hides: the light at its foot */ public bool Hides; /* where in the picture (units of the HUD) the thing stands that hides; null: none to be seen */ public Godot.Vector2? HideAt; }
    /// <summary>A fight that needs the player's hands: Held = in a rival's jaws, Shove = shoving match. Share 0..1: how nearly free, or who is winning (0.5 = even). Lost: the parts that are gone, in words.</summary>
    public bool Held, Shove; public float Share; /* 1 to 0: the time left before it swallows */ public float Time = 1; /* false: far too big, no tapping helps, and nothing asks for it */ public bool Hope = true; public string Lost = "";
    /// <summary>Something comes for the hero out of the water (BelowSign). On 0..1 shown, Angle where on the picture, Near 0..1, Under: straight below, Y: the height of the hero on the picture. Pulse: once, when it is about to bite. Bite 1..0 after it has struck, Told: the line about it.</summary>
    public readonly Deep Below = new(); public sealed class Deep { public float On, Angle, Near, Pulse, Bite, Y = 0.6f, X; public bool Under, Fin, Soon, Told; }
    public string Notice = "", NoticeSub = "";                // the big words, one at a time

    public sealed class Power { public readonly string Id, Name, Food; public int Level, Have, Need; public float NeedHeight; /* Heat: what is left of the ray, 1 = all */ public float Heat = 1; public float Cooldown, CooldownMax; public bool Active; public Power(string id, string name, string food) { Id = id; Name = name; Food = food; } public bool Ready => Level > 0 && Cooldown <= 0; }
    public sealed class Rival { public string Species = "", Name = ""; public float HeightM, Health = 1, Ratio = 1; public bool Dead, Truce, Near; /* how many times the larger body away */ public float Far = 1e9f; public string Word = ""; public int Alarm; }   // Ratio: your size / its size; Near: close enough to matter now; Word: said instead of the sizes, Alarm 0 to 2 its colour
    public sealed class Goal { public string Text = "", Count = ""; public bool Done, Optional; }
    public struct MapDot { public float X, Y; public string Species; public bool Me; }   // 0..1 on the map

    /// <summary>1.3 times bigger swallows the other (js/monster.js SWALLOW).</summary>
    public const float Swallow = 1.3f;
}
