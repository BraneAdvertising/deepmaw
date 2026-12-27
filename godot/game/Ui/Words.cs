using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Deepmaw.Core.Progress;

namespace Deepmaw.Ui;

/// <summary>What the rules of a match say, in words. The rules send News and Goals, no text; every sentence of a match stands here.</summary>
public static class Words
{
    public const string Seen = "It sees you";
    public static string Name(Species s) => s.ToString().ToUpperInvariant();
    /// <summary>The big line and the small one for a piece of news; empty = nothing to say. who and whom are monsters of the world, or null.</summary>
    public static (string big, string small) Of(News n, Monster who, Monster whom, float value, Monster hero, Dare dare = Dare.Eat)
    {
        bool me = who == hero, mine = whom == hero; string a = who != null ? Name(who.Species) : "", b = whom != null ? Name(whom.Species) : "";
        return n switch
        {
            News.FightingOpen => ("The truce is over", "You can hurt each other now"),
            News.Down => me ? ("You are down", "Get up and get away") : ($"{a} is down", mine || whom == null ? value <= 0 || who == null ? "Now it is easier to swallow" : hero.R >= value * who.R ? "Finish it: walk into it" : "Bite on: still too big to swallow" : $"{b} did it"),
            News.Swallowed => me ? ($"You swallowed {b}", "") : mine ? ("", "") : ($"{a} swallowed {b}", $"{a} is bigger now"),
            News.Grudge => mine ? ($"{a} has a grudge", "It will come back for you") : ("", ""),
            News.Revenge => mine ? ($"{a} wants revenge", "") : ("", ""),
            News.Ambush => mine || whom == null ? ("Ambush!", a.Length > 0 ? $"{a} was waiting for you" : "") : ("", ""),
            News.Arrives => (a.Length > 0 ? $"{a} is coming" : "", "The next rival has found you"), News.Alone => (me ? "You ate them all" : "You are alone now", "No rival is left. Keep growing, up to the stars"), News.CoreLies => ("A core is glowing", "Eat it first and you grow faster for a while"), News.CoreEaten => me ? ("Core eaten", "You grow faster for a while") : (a.Length > 0 ? $"{a} got the core" : "The core is gone", ""), News.CoreCold => ("The core went cold", ""),
            News.Bounty => (b.Length > 0 && !mine ? $"{b} is worn out" : a.Length > 0 && !me ? $"{a} is worn out" : "A rival is worn out", "Bring it down now for a reward"), News.BountyPaid => ("Bounty earned", ""), News.BountyLost => ("It got away", ""),
            News.Dare => ("A dare", dare == Dare.Eat ? $"Eat {value:0} things before the time is up" : $"Grow by {value * 100:0}% before the time is up"), News.DareDone => ("Dare won", "It counts toward your stars"), News.DareLost => ("Dare lost", ""),
            _ => ("", ""),
        };
    }
    /// <summary>Who did it, and what to do about it next time.</summary>
    static string Fate(Match m)
    {
        var L = m.World.Monsters; for (int i = m.Notices.Count - 1; i >= 0; i--) if (m.Notices[i] is { What: News.Swallowed } n && n.Whom == m.Hero.Id && n.Who >= 0 && n.Who < L.Count) return $"{Name(L[n.Who].Species)} swallowed you whole.";
        return "You were swallowed whole.";
    }
    /// <summary>The first words of a match: what it is about.</summary>
    public static (string big, string small) Start(Match m) => m.Setup.Kind switch
    {
        ModeKind.Duel when m.Minds.Count > 0 => ($"Outgrow {Name(m.Minds[0].M.Species)}", "Eat all you can and grow. Then swallow your rival"),
        ModeKind.Feast => ("Eat the whole island", "The more you eat, the bigger your next meal"),
        ModeKind.Free => ("Eat and grow", m.Setup.StartStage > 0 ? "The more you eat, the bigger your next meal" : !m.Setup.Far ? "First the people, then the city, then the island" : m.Setup.Earth ? "First the city, then the islands, then the Earth" : "First the city, then the Earth, then the stars"),
        _ => ("", ""),
    };
    public static (string title, string line) End(Match m) => m.Ending switch
    {
        Ending.Won when m.Setup.Kind == ModeKind.Feast => ("The island is yours", "There is nothing left to eat."),
        Ending.Won when m.Setup.Earth && m.AtTheTop => ("The Earth is yours", "No continent is left that is too big for you."), Ending.Won when m.Finale != null => ("A star", "You became a star, and the star swallowed everything."), Ending.Won when m.Left <= 0 => ("Victory", "Time is up, and you are the biggest."), Ending.Won when m.Kills[m.Hero.Id] > 0 && m.Minds.Count == 1 => ("Victory", $"You swallowed {Name(m.Minds[0].M.Species)} whole."), Ending.Won when m.Minds.Count == 1 => ("Victory", $"You outlasted {Name(m.Minds[0].M.Species)}."), Ending.Won => ("Victory", "You are the last one standing."),
        Ending.Lost when !m.Hero.Alive => ("Devoured", Fate(m)), Ending.Lost => ("Defeat", "Time is up, and a rival is bigger."), _ => ("Time is up", $"You devoured {m.Devoured * 100:0}% of the island."),
    };
    /// <summary>The first words of a night with the maker.</summary>
    public static string Aim(Maker k) => k.Game.Setup.Peace ? "Type anything and it is there" : k.Game.Setup.Grows && !k.Game.Open ? "Something has come ashore. It is still small: get ready" : k.Moods.Count == 1 ? $"Catch {Name(k.Moods[0].Hunter.M.Species)} or drive it off" : "Catch them or drive them off";
    /// <summary>Who has caught the person: the nearest of them at the end; null when none did.</summary>
    public static Monster Catcher(Survival g) { if (g.Ending != Ending.Lost || g.People.Count > 1) return null; Monster by = null; float far = 1e9f; foreach (var h in g.Hunters) { float dx = h.M.X - g.Person.X, dz = h.M.Z - g.Person.Z, d = System.MathF.Sqrt(dx * dx + dz * dz) - h.M.R; if (d < far) (by, far) = (h.M, d); } return by; }
    /// <summary>One sentence of advice for the next try, out of what was not tried or went wrong in this one.</summary>
    public static string Next(Survival g)
    {
        if (g.Escaped) return ""; if (g.Ending == Ending.Won) return "Be near the gold sign when the clock runs out. The helicopter lands there and does not wait long."; if (g.Rescue >= 0) return "Throw a flare away from the helicopter, then run for it.";
        if (g.FlaresThrown == 0) return $"Throw a flare ({UiSettings.Label("atomic")}). They run to the light, not to you."; if (g.Lids == 0) return $"Look for a manhole ({UiSettings.Label("sweep")}). Down there nobody finds you, and you come up in another street."; return "Get out of their sight before you run. Two corners between you and them, then crouch.";
    }
    public static string Next(Maker k)
    {
        if (k.Game.Ending == Ending.Won && !k.Game.Escaped) return ""; bool hit = false, held = false; foreach (var d in k.Deeds) { if (d.Power < 0.15f) continue; held |= d.What == Effect.Hold; hit |= d.What is not (Effect.Hold or Effect.Draw or Effect.Lure or Effect.Watch); }
        if (k.Count == 0) return UiSettings.PadInUse ? $"Press {UiSettings.Label("guard")} and spell a thing. Start with glue: it holds the monster." : "Press T and type a thing. Start with glue: it holds the monster."; if (!hit && !held) return "Put things in its way. Glue and nets hold it. Oil and banana skins bring it down."; if (hit && !held) return "The bar over it is its nerve. When it turns orange, hold it with glue or a net: then it is caught."; return "It tears itself free while its nerve is high. Hurt it first, with an anvil or fire, then hold it.";
    }
    public static string Next(Match m)
    {
        if (m.Setup.Kind == ModeKind.Feast) return m.Ending == Ending.Won || m.Devoured >= Stars.Much ? "" : m.Devoured < Stars.Some ? "Whole houses fill the island's share fastest. Stay in the streets once you can eat them." : "Clear one part of the town after the other. The white sign points to what is left."; if (m.Ending != Ending.Lost || !m.Hero.Alive && m.Finale != null) return "";
        if (m.Hero.Alive) return "Go for the events: a glowing core or a bounty makes you grow faster for a while."; return m.Falls[m.Hero.Id] > 0 ? $"Hold {UiSettings.Label("guard")} when it strikes, and bite when it misses." : "Keep away while it is bigger, and eat in another part of the town.";
    }
    /// <summary>Survival: the news as the person hears it.</summary>
    public static (string big, string small) Of(News n, Monster who) => n switch
    {
        News.Spotted => (Seen, $"Get behind a house before {(who != null ? Name(who.Species) : "it")} comes"), News.Lost => ("It lost you", "Stay low"), News.Rescue => ("The helicopter is coming", "Follow the sign and get in"), _ => ("", ""),
    };
    /// <summary>The same with friends: whose news it is.</summary>
    public static (string big, string small) Together(Notice q, World w, int me, System.Func<int, string> called)
    {
        var m = q.Who >= 0 && q.Who < w.Monsters.Count ? w.Monsters[q.Who] : null; bool mine = q.Whom == me; string friend = called(q.Whom), other = called(q.Who);
        return q.What switch { News.Spotted when !mine => ($"It sees {friend}", ""), News.Lost => ("", ""), News.Swallowed => mine ? ("Swallowed", "Your friend goes on") : ($"{friend} was swallowed", "Survive for both of you"), News.Down => q.Who == me ? ("", "") : ($"{other} is down", "Go there and help them up"), News.Up => q.Who == me ? ("Back on your feet", "Stay together") : ($"{other} is up again", ""), News.Died => q.Who == me ? ("Too late", "Nobody could help you up") : ($"{other} did not make it", ""), _ => Of(q.What, m) };
    }
    /// <summary>The maker's night: what became of the monster.</summary>
    public static (string title, string line) End(Maker k) => k.Game.Ending != Ending.Won || k.Game.Escaped ? End(k.Game) : k.Moods.Exists(static q => q.Trapped) ? ("You caught it", $"{Name(k.Moods.Find(static q => q.Trapped).Hunter.M.Species)} is stuck in what you made.") : ("Driven off", "It had enough of your things and ran back into the sea.");
    public static (string title, string line) End(Survival g) => g.Escaped ? ("Rescued", "You made it to the helicopter.") : g.Ending == Ending.Won ? ("Survived", "You outlasted the clock, but the helicopter left without you.") : ("Swallowed", g.Rescue >= 0 ? "So close: the helicopter was already there." : $"{(Catcher(g) is { } by ? Name(by.Species) : "One of them")} caught you.");
    /// <summary>What a match brought, as one line; medals are marked at their goals instead. A score is named where it stands.</summary>
    public static string Of(System.Collections.Generic.List<Reward> news)
    {
        var l = new System.Collections.Generic.List<string>(); foreach (var q in news) { string t = q.Gain switch { Gain.BestStars => q.Value > 1 ? $"{q.Value:0} stars, your most here" : "your first star here", Gain.FastestWin => $"your fastest win, {(int)q.Value / 60}:{(int)q.Value % 60:00}", Gain.Tallest => $"your tallest yet, {UiSettings.Length((float)q.Value)}", Gain.Species => $"{Name(q.Species)} beaten for the first time", Gain.Chapter when StoryMap.Find(q.Chapter) is { Ready: true } c => $"chapter {c.N} is open", _ => "" }; if (t.Length > 0) l.Add(t); }
        return l.Count == 0 ? "" : "New: " + string.Join("; ", l);
    }
    public static string Of(Hunt h, bool open) => h switch { Hunt.Search => "Searching for you", Hunt.Lured => "Lured away", Hunt.Stare => "Has seen you", Hunt.Chase => "Hunting you", _ => open ? "On the prowl" : "Feeding" };
    public static string Of(SpotKind k) => k switch { SpotKind.Car => "Set off the car alarm", SpotKind.RescueCar => "Take a flare", _ => "Climb down the manhole" };
    public static string Of(Goal g) => g switch
    {
        Goal.SwallowRival => "Swallow your rival", Goal.NeverDown => "Win without going down", Goal.WinOnHard => "Win on Hard or Brutal", Goal.InFiveMinutes => "Win within five minutes", Goal.SomeOfTheIsland => $"Eat {Stars.Some * 100:0}% of the island", Goal.MuchOfTheIsland => $"Eat {Stars.Much * 100:0}% of the island", Goal.FiveEvents => "Win five events",
        Goal.AllOfIt => "Eat all of the island", Goal.LastOrLargest => "Be the last or the largest", Goal.SwallowAll => "Swallow every rival", Goal.Outlast => "Outlast the clock", Goal.Helicopter => "Reach the helicopter", Goal.OneChaseAtMost => "One chase at most", Goal.Quickly => $"Win within {(int)Stars.MakerFast / 60}:{(int)Stars.MakerFast % 60:00}", Goal.FewThings => $"Win with {Stars.MakerFew} things at most", Goal.ManyWays => $"Win and do {Stars.MakerWays} different things to it", _ => "",
    };
}
