using System.Threading;

namespace Deepmaw.Core;

/// <summary>A short match nobody sees, played while the real one loads: .NET translates every piece of the rules when it runs for the first time (the first hit, the first ray, the first swallowed foe: 2 to 20 ms each), and here that happens
/// before the player can notice. It owns its world and touches nothing else, so it may run on another thread.</summary>
public static class Rehearsal
{
    static int done; static Thread running;
    /// <summary>Starts it in the background, once in the life of the program. Everything it leaves behind is translated code.</summary>
    public static Thread Start()
    {
        if (Interlocked.Exchange(ref done, 1) != 0) return running;
        var t = new Thread(() => { try { Play(8, 45); Play(1, 15); } catch (System.Exception) { /* a rehearsal may never stop the show: the same fault will show itself in the real match */ } }) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "rehearsal" }; running = t; t.Start(); return t;
    }
    public static void Play(float r, float seconds)
    {
        var s = Modes.Setup.Free(11, 3); s.StartR = r; s.Truce = 0; var w = new World(new MatchSetup { Seed = 11, Hour = 16, StartR = r, Rules = s }); Populate.Town(w); w.Isles = new Isles(w, false); w.Match = new Modes.Match(w, s, new Combat.Brawl(), w.Town);
        var hero = w.Match.Hero; hero.Frenzy = new Frenzy(); var pilot = new Modes.Pilot(w.Match, 0.8f, 11);
        for (int i = 0; i < seconds * 60 && w.Match.Ending == Modes.Ending.None; i++)
        {
            pilot.Step(w); int k = i % 240; if (k < 6) hero.In.Bite = true; else if (k is > 40 and < 46) hero.In.Sweep = true; else if (k is > 80 and < 86) hero.In.Jump = true; else if (k is > 120 and < 180) hero.In.Breath = true; else if (k is > 200 and < 220) hero.In.Guard = true;
            w.Step(); w.Events.Clear(); w.Match.Notices.Clear();
        }
    }
}
