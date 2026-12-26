using System; using Deepmaw.Core.Modes;
namespace Deepmaw.Core.Story;

/// <summary>
/// Chapters 12 and 13 (web: js/story_cosmic.js): off the Earth. The bodies are those of core/Scale/Skies.cs, the rules those of Free Play (core/Modes/Match.cs); the one kaiju that is left came along. 12: three planets, then the Sun, once the mouth is wide enough for it; the rival stays too small for that.
/// 13: the cosmos. The hero has the Sun inside it and is the bigger one now. Four fifths of everything eaten, or grown past everything there is, and the end begins (core/Scale/Finale.cs).
/// </summary>
public sealed class Heavens : ISystem
{
    readonly World w; readonly Monster hero; readonly ShoreLife life; readonly Skies skies; public readonly bool Last; public readonly Match Match; public event Action<string> Said; readonly int sun = -1; int planets; bool half; float t, quiet; readonly System.Collections.Generic.HashSet<string> told = new();
    public Monster Rival => Match.Minds[0].M; public int Planets => planets; /// <summary>The radius from which on the Sun fits the mouth.</summary>
    public float ForSun { get; } public bool SunEaten { get; private set; } public (float X, float Z) Sun => sun < 0 ? (0, 0) : (w.Food.X[sun], w.Food.Z[sun]);
    /// <summary>Where somebody who has outgrown the Sun is sent: first to the nearest planet that is still there, as long as the goal wants one (had: eaten before a rest), then to the Sun. The sign pointed past the third planet, and the Sun ends the chapter.</summary>
    public (float X, float Z) Due(Monster m, int had = 0)
    {
        if (had + planets < 3) { float best = 1e30f; (float, float) at = Sun; foreach (var o in skies.Orbs) if (o.Kind == OrbKind.Planet && w.Food.Alive[o.Food] && o.Size < 0.97f * m.MaxFood) { float dx = w.Food.X[o.Food] - m.X, dz = w.Food.Z[o.Food] - m.Z, d = dx * dx + dz * dz; if (d < best) { best = d; at = (w.Food.X[o.Food], w.Food.Z[o.Food]); } } return at; }
        return Sun;
    }
    /// <summary>0 to 1: how far to the end of everything, by what is eaten or by size.</summary>
    public float Share => Match.Ending == Ending.Won || Match.Finale != null ? 1 : MathF.Min(0.999f, MathF.Max(skies.Eaten / 0.8f, MathF.Log(MathF.Max(1, Match.Big.R / Ladder.Stages[5].From)) / MathF.Log(Ladder.Stages[5].To / Ladder.Stages[5].From)));
    readonly bool hard; public Heavens(World world, Match m, ShoreLife shore, bool last, bool hard = false)
    { this.hard = hard;
        w = world; Match = m; hero = m.Hero; life = shore; Last = last; skies = w.Isles.Skies; foreach (var o in skies.Orbs) if (o.Kind == OrbKind.Sun) { sun = o.Food; ForSun = 1.02f * o.Size / Growth.EatMax; }
        /* the Earth is let go at once */ skies.Step(w); if (last) foreach (var o in skies.Orbs) if (o.X * o.X + o.Z * o.Z < Skies.Reach4 * Skies.Reach4) w.Food.Remove(o.Food); /* the Sun is eaten, and what went round it */
        var q = Rival; float s = MathF.Sin(hero.Yaw), c = MathF.Cos(hero.Yaw); q.X = q.PrevX = hero.X + s * 16 * hero.R - c * 14 * hero.R; q.Z = q.PrevZ = hero.Z + c * 16 * hero.R + s * 14 * hero.R; q.Y = q.PrevY = 0; q.Yaw = q.PrevYaw = MathF.Atan2(hero.X - q.X, hero.Z - q.Z);
    }
    /// <summary>The least radius a chapter can begin with: the Earth holds whoever is smaller; the cosmos begins where the solar system ends.</summary>
    public static float Least(bool last) => last ? 1.02f * Ladder.Stages[5].From : 1.01f * Skies.Leaves;
    public static (float X, float Z, float Yaw) Start(World w, float r, bool last) { w.Isles ??= new Isles(w, true); w.Food.Remove(w.Isles.Home); foreach (var o in w.Isles.Skies.Orbs) if (o.Kind == OrbKind.Sun && !last) return (0, 0, MathF.Atan2(o.X, o.Z)); return (0, last ? 1.3f * Skies.Reach4 : 0, 0); }
    public static Setup Rules(uint seed, float r, Level level, Species rival, bool last)
    {
        var up = level switch { Level.Easy => Level.Easy, Level.Normal => Level.Normal, _ => Level.Hard }; var s = new Setup { Kind = ModeKind.Free, Seed = seed, StartR = r, Length = 0, Truce = 40, Events = false, Hunters = false, Army = false, Far = true };
        s.Rivals.Add(new RivalSetup { Species = rival, Level = up, Size = last ? 0.8f : 1.05f, Growth = 1.15f, Powers = 3 }); return s;
    }
    void Say(string s) { if (told.Add(s)) { Said?.Invoke(s); quiet = 0; } }
    /// <summary>A meal of the hero's or of the other one's.</summary>
    public void Ate(int f, bool own)
    {
        int n = skies.Of(f); if (n < 0) return; var o = skies.Orbs[n]; if (!own) { if (o.Kind == OrbKind.Comet) Say("Meanwhile, the rival helps itself to a comet."); return; }
        if (f == sun) SunEaten = true;
        if (!Last) switch (o.Kind) { case OrbKind.Planet: planets++; if (o.Form == 2) Say("The red planet. Dry, but filling."); else if (o.Form == 4) Say("The ringed giant is eaten, rings first."); else if (o.Form is 3 or 5 or 6) Say("The gas giant proves to be mostly gas."); else if (planets > 3) Say("The Sun watches. The Sun is next."); break; case OrbKind.Moon: Say("In which a moon is mistaken for an appetizer."); break; case OrbKind.Rock: if (quiet > 12) Say("An asteroid belt, served loose."); break; }
        else switch (o.Kind) { case OrbKind.Galaxy: Say("A galaxy, swallowed like an oyster."); break; case OrbKind.Nebula: Say("A nebula: light, airy, slightly sweet."); break; case OrbKind.Star: if (quiet > 15) Say("The stars go out, one mouthful at a time."); break; }
    }
    public void Step(World _, float dt)
    {
        var o = Rival; if (life.Safe) { Match.Elapsed = 0; o.In = default; o.GrowthMul = 0; return; } t += dt; quiet += dt; Match.Mates(dt, life.Friend != null); var hero = Match.Big;
        if (o.Alive)
        {
            /* it stays near the hero's size; too small for the Sun; in the cosmos never much bigger than the hero, who may outgrow it and eat it */
            float most = Last ? (hard ? 1.3f : 1.08f) * hero.R : 0.8f * ForSun, least = Last ? 0 : MathF.Min(0.8f * hero.R, most); if (o.R > most) o.GrowthMul = 0; if (o.R < least) { o.Mass += (Growth.MassOf(1.01f * least) - o.Mass) * MathF.Min(1, 0.7f * dt); o.R = Growth.RadiusOf(o.Mass); o.PeakR = MathF.Max(o.PeakR, o.R); }
            if (quiet > 14) { if (o.R > 1.1f * hero.R) Say("\"Too big,\" thinks our hero. \"For now.\""); else if (Last && (o.X - hero.X) * (o.X - hero.X) + (o.Z - hero.Z) * (o.Z - hero.Z) < 400 * hero.R * hero.R) Say("The rival approaches. It has eaten well."); }
        }
        if (!Last && t > 25 && quiet > 25) Say("Silence. There has been silence all along."); if (Last && !half && Share > 0.5f) { half = true; Say("Our hero pauses. There is less to eat than before."); } if (Last && Share > 0.9f) Say("Nothing is left. Our hero is still hungry.");
    }
}
