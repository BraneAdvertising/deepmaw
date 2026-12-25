using System;
namespace Deepmaw.Core.Progress;

/// <summary>One line of a chapter's list. {height} in Text stands for HeightM in the player's units. Count 0: the chapter itself counts (rooms of a hospital, a state). Last: checked when the others are met.</summary>
public sealed record ChapterGoal(string Id, string Text, int Count = 0, double HeightM = 0, bool Bonus = false, bool Last = false);

/// <summary>A place on the map of the story. X and Y: 0..1 of the map from the left and from the top; the way runs from chapter to chapter, from a bay across a town and the sea up into the sky.
/// Texts may hold {height}, {rival} (the monster that is still alive), {dive} and {atomic} (keys: UiSettings.Label).</summary>
public sealed record Chapter(string Id, int N, int Act, string Title, string Sub, float X, float Y)
{
    /// <summary>What happened since the last chapter; the other wording if the rival had been swallowed; what to do; a hint; the last line when it is won.</summary>
    public string Since = "", SinceAgain, Aim = "", Tip = "", After = "";
    public ChapterGoal[] Goals; public ChapterGoal Or;
    /// <summary>The height it is made for and the limits a carried hero is held to (metres); the power levels a normal player has by then and those the chapter gives (by the enum Power; null: none).</summary>
    public double EnterM, LeastM, MostM; public int[] Levels = new int[5], Given; public string Light = "day";
    /// <summary>Rivals in it (chapters 12 and 13: whoever is left). Monsters that can be played once it is won.</summary>
    public Species[] Rivals = Array.Empty<Species>(), Opens = Array.Empty<Species>();
    /// <summary>False until the chapter can be played in this version of the game.</summary>
    public bool Ready;
}
public enum Place { Locked, Open, Done }

/// <summary>The thirteen chapters in order (web: js/story.js, story_late.js, story_carry.js) and what a player has reached of them. Data only: what happens in a chapter is not here.</summary>
public static class StoryMap
{
    public static readonly string[] Acts = { "THE SHALLOWS", "HIDE", "THE MILITARY", "THE DEEP", "THREE TITANS", "COSMIC" };
    public static readonly Chapter[] Chapters =
    {
        new("spawn", 1, 1, "SPAWN", "Something new is in the water.", 0.07f, 0.86f)
        {
            Since = "",
            Aim = "Eat what is smaller than you.", Tip = "Touch things half your size to eat them. Crabs pinch, jellyfish sting, big fish bite.",
            After = "The crabs will remember you.",
            Goals = new ChapterGoal[] { new("sea", "Eat sea creatures", Count: 25), new("size", "Grow to {height}", HeightM: 0.7015), new("escape", "Get away from the big fish") },
            EnterM = 0.23, LeastM = 0.23, MostM = 0.23, Levels = new[] { 0, 0, 0, 0, 0 }, Light = "day", Ready = true,
        },
        new("beach", 2, 1, "BEACH BULLY", "Up the sand, where the dogs are.", 0.13f, 0.74f)
        {
            Since = "By evening the shallows were empty. The sand was not.",
            Aim = "Go up the sand and outgrow the dogs.", Tip = "Dogs bite and people kick while they are bigger than you. Grow, then turn the tables.",
            After = "Somebody called the police about \"a thing on the beach\".",
            Goals = new ChapterGoal[] { new("sea", "Eat beach critters", Count: 15), new("dog", "Eat a dog", Count: 1, Bonus: true), new("size", "Grow to the size of a person", HeightM: 1.748), new("fright", "Scare people off the beach", Count: 12) },
            EnterM = 0.69, LeastM = 0.69, MostM = 1.15, Levels = new[] { 0, 0, 0, 0, 0 }, Light = "sunset", Ready = true,
        },
        new("wanted", 3, 2, "MOST WANTED", "The police are looking for you.", 0.22f, 0.66f)
        {
            Since = "Same evening. It followed the smell of dinner into town.",
            Aim = "Eat in the back streets. Avoid the flashlights.", Tip = "Get out of their sight, then out of the circle on the map, and they lose you. Or grow until they cannot stop you.",
            After = "The papers call it \"the Harbor Beast\". The army is reading the papers.",
            Goals = new ChapterGoal[] { new("people", "Eat people", Count: 10), new("cops", "Eat police officers", Count: 2), new("size", "Grow to {height}", HeightM: 3.703), new("shake", "Lose the police", Last: true) }, Or = new("big", "or outgrow them: {height}", HeightM: 6.808),
            EnterM = 1.748, LeastM = 1.748, MostM = 2.99, Levels = new[] { 0, 0, 0, 0, 0 }, Light = "night", Ready = true,
        },
        new("mercy", 4, 2, "ST. MERCY", "Visiting hours are over.", 0.30f, 0.57f)
        {
            Since = "Two hours of sirens. The ambulances all drove one way. It followed them.",
            Aim = "Follow the ambulances. Empty the hospital.", Tip = "Staff run for the exits or hide in the corners. Security calls the police. Leave nobody inside.",
            After = "St. Mercy is closed. The mayor has called in soldiers for every bridge.",
            Goals = new ChapterGoal[] { new("staff", "Eat hospital staff"), new("pats", "Eat patients"), new("empty", "Empty the hospital"), new("size", "Grow to {height}", HeightM: 7.015), new("medic", "Eat a paramedic", Count: 1, Bonus: true) },
            Ready = true, EnterM = 3.68, LeastM = 3.68, MostM = 7.59, Levels = new[] { 0, 0, 0, 0, 0 }, Light = "night",
        },
        new("cordon", 5, 3, "CONTAINMENT", "They have drawn a line around the city.", 0.38f, 0.67f)
        {
            Since = "Two days asleep under the harbor. The army used them to draw a line.",
            Aim = "Come out of the water and break the line.", Tip = "Smash the roadblocks on the red line and eat what shoots at you. The tanks come once you are big enough to scare them.",
            After = "The cordon is broken. The army falls back along the shore to Fort Calder.",
            Goals = new ChapterGoal[] { new("rb", "Smash roadblocks", Count: 3), new("sold", "Eat soldiers", Count: 12), new("armor", "Eat an army vehicle", Count: 1, Bonus: true), new("out", "Break out of the cordon"), new("size", "Grow to {height}", HeightM: 18.4) },
            Ready = true, EnterM = 6.9, LeastM = 6.9, MostM = 11.5, Levels = new[] { 0, 1, 0, 0, 1 }, Light = "day",
        },
        new("fort", 6, 3, "FORT CALDER", "Destroy the base before it destroys you.", 0.47f, 0.76f)
        {
            Since = "Same day. The trucks ran home along the shore. It walked behind them.",
            Aim = "Follow the trucks to Fort Calder and flatten it.", Tip = "Smash the radar, the fuel tanks, the barracks and the hangars. Eat the city around them to grow. Hangar 9 will not open for you.",
            After = "The sea had made it. The sea would hide it.",
            Goals = new ChapterGoal[] { new("radar", "Knock out the radar"), new("fuel", "Blow up the fuel depot"), new("barracks", "Flatten the barracks"), new("hangar", "Wreck the hangars"), new("size", "Grow to {height}", HeightM: 46), new("sea", "Retreat to the sea", Last: true) },
            Ready = true, EnterM = 18.4, LeastM = 18.4, MostM = 27.6, Levels = new[] { 0, 2, 1, 2, 2 }, Light = "sunset",
        },
        new("deep", 7, 4, "INTO THE DEEP", "Their machine is bigger than you. Dive.", 0.56f, 0.88f)
        {
            Since = "It swam all night. The storm kept up. So did the machine.",
            Aim = "Dive. Grow where the machine cannot see you.", Tip = "Swim out and dive ({dive}). With your head under water nothing sees you. Bite from below to burst out and snatch boats and whales.",
            After = "You are done hiding. The army is done building.",
            Goals = new ChapterGoal[] { new("ambush", "Ambush prey from below", Count: 6), new("ram", "Ram FERROX from below", Bonus: true), new("size", "Grow to {height}", HeightM: 70.15) }, Or = new("big", "or outgrow the machine"),
            Ready = true, EnterM = 46, LeastM = 46, MostM = 59.8, Levels = new[] { 0, 3, 2, 3, 3 }, Light = "day", Rivals = new[] { Species.Ferrox },
        },
        new("fission", 8, 4, "FISSION", "Kill the machine.", 0.61f, 0.70f)
        {
            Since = "A week on the sea floor, by the old test site. What it drank there has reached its throat. Ashore, the army finished its machine.",
            Aim = "Come ashore and kill the machine with your new Atomic Breath.", Tip = "Neither of you can swallow the other. Knock it down until its reactor shows, then hit it with your atomic breath ({atomic}) while it is down.",
            After = "The blast made two more of you.",
            Goals = new ChapterGoal[] { new("armour", "Break FERROX's armor"), new("kill", "Blast FERROX while it is down") },
            Ready = true, EnterM = 69, LeastM = 69, MostM = 96.6, Levels = new[] { 1, 3, 3, 3, 3 }, Given = new[] { 1, 2, 2, 1, 2 }, Light = "sunset", Rivals = new[] { Species.Ferrox }, Opens = new[] { Species.Ferrox },
        },
        new("titans", 9, 5, "THREE TITANS", "The blast made two more of you.", 0.68f, 0.58f)
        {
            Since = "You slept for a month. The city was rebuilt. The other two did not sleep: they ate.",
            Aim = "Eat the city before the newborns do.", Tip = "GORMAUL and SKRITCH grow as fast as you do. Eat the city before they do, and never let one of them grow a third bigger than you.",
            After = "The city is a toy now. Out on the sea there are more of them.",
            Goals = new ChapterGoal[] { new("size", "Grow to {height} and outgrow the city", HeightM: 276), new("gulp", "Swallow a rival", Bonus: true) },
            Ready = true, EnterM = 69, LeastM = 50.6, MostM = 142.6, Levels = new[] { 1, 3, 3, 3, 3 }, Given = new[] { 1, 0, 0, 0, 0 }, Light = "sunset", Rivals = new[] { Species.Gormaul, Species.Skritch }, Opens = new[] { Species.Gormaul, Species.Skritch },
        },
        new("isles", 10, 5, "ISLES AND SEAS", "The world is getting smaller.", 0.77f, 0.67f)
        {
            Since = "The old city was gone by morning. All three of you swam on, toward the lights of the next.",
            Aim = "Wade out. Eat the islands, one after another.", Tip = "Whole cities are a bite now, then whole islands. The rivals follow you up. Outgrow the sea twice.",
            After = "The lands are crumbs. The Earth is starting to feel small.",
            Goals = new ChapterGoal[] { new("isles", "Outgrow the ISLES: {height}", HeightM: 5914), new("arch", "Outgrow the ARCHIPELAGO: {height}", HeightM: 1.267e05), new("gulp", "Swallow a rival", Bonus: true) },
            Ready = true, EnterM = 276, LeastM = 276, MostM = 433.7, Levels = new[] { 2, 3, 3, 3, 3 }, Given = new[] { 1, 0, 0, 0, 0 }, Light = "day", Rivals = new[] { Species.Gormaul, Species.Skritch },
        },
        new("world", 11, 5, "WORLDBREAKER", "Only two of you can leave the Earth.", 0.86f, 0.52f)
        {
            Since = "You ate your way to the far side of the world. More sea, some land, and the same two faces.",
            Aim = "Kill one rival. Then outgrow the Earth.", Tip = "Knock a rival down, then swallow it or hit it with a fully charged atomic breath. Then grow until the world is a ball under your feet.",
            After = "Two monsters left the Earth. Nobody was left to miss them.",
            Goals = new ChapterGoal[] { new("kill", "Kill a rival"), new("size", "Outgrow the Earth: {height}", HeightM: 2.71561e06), new("leave", "Step off the Earth") },
            Ready = true, EnterM = 1.267e05, LeastM = 1.267e05, MostM = 1.991e05, Levels = new[] { 3, 3, 3, 3, 3 }, Given = new[] { 1, 0, 0, 0, 0 }, Light = "day", Rivals = new[] { Species.Gormaul, Species.Skritch },
        },
        new("solar", 12, 6, "SOLAR FEAST", "The Sun is just big enough.", 0.80f, 0.30f)
        {
            Since = "You stepped off the Earth. {rival} stepped off behind you. Below, the lights went out.",
            Aim = "Eat the planets, then the Sun.", Tip = "Planets are marbles now. Keep away from your rival while it is bigger, then grow big enough to swallow the Sun at the center.",
            After = "With a star burning inside you, you are big enough to take on the last kaiju.",
            Goals = new ChapterGoal[] { new("planets", "Eat planets", Count: 3), new("size", "Grow big enough for the Sun"), new("sun", "Swallow the Sun") },
            Ready = true, EnterM = 2.71561e06, LeastM = 2.71561e06, MostM = 2.1141e07, Levels = new[] { 3, 3, 3, 3, 3 }, Given = new[] { 1, 0, 0, 0, 0 }, Light = "night",
        },
        new("horizon", 13, 6, "EVENT HORIZON", "Eat everything.", 0.90f, 0.12f)
        {
            Since = "The Sun is out. It is inside you. {rival} followed the only light left: yours.", SinceAgain = "The Sun is out. It is inside you. So was {rival}, until it cut its way out. Now it follows the only light left: yours.",
            Aim = "Eat the rest.", Tip = "Eat stars, then galaxies. The more of the universe is inside you, the brighter you burn. At 80% you become a star.",
            After = "There is nothing left.",
            Goals = new ChapterGoal[] { new("pct", "Devour 80% of the universe"), new("rival", "Eat the last rival", Bonus: true) },
            Ready = true, EnterM = 2.82262e12, LeastM = 7.33727e11, MostM = 2.47297e14, Levels = new[] { 3, 3, 3, 3, 3 }, Given = new[] { 1, 0, 0, 0, 0 }, Light = "night",
        },
    };
    public static Chapter Find(string id) => Array.Find(Chapters, c => c.Id == id);
    public static Chapter After(Chapter c) => c.N < Chapters.Length ? Chapters[c.N] : null;
    /// <summary>A chapter opens when the one before it is done.</summary>
    public static Place Of(Profile p, Chapter c) => p.Done.Contains(c.Id) ? Place.Done : c.N == 1 || p.Done.Contains(Chapters[c.N - 2].Id) ? Place.Open : Place.Locked;
    /// <summary>Where "Continue" goes: the first open chapter that is not done; the last one when all are.</summary>
    public static Chapter Current(Profile p) { foreach (var c in Chapters) if (Of(p, c) == Place.Open) return c; return Chapters[^1]; }

    /// <summary>How the hero comes into a chapter: as it left the one before, held to what the chapter can be played with; without a record as a normal player would be by then.</summary>
    public static Life Entry(Profile p, Chapter c)
    {
        p.Enter.TryGetValue(c.Id, out var had); if (c.N == 1) had = null; var l = new Life { HeightM = Math.Clamp(had?.HeightM ?? c.EnterM, c.LeastM, c.MostM), Eaten = had?.Eaten ?? 0, Seconds = had?.Seconds ?? 0 }; if (had != null) { l.Gone.AddRange(had.Gone); l.Back.AddRange(had.Back); }
        for (int i = 0; i < 5; i++) { l.Levels[i] = Math.Clamp(Math.Max((had?.Levels ?? c.Levels)[i], c.Given?[i] ?? 0), 0, 3); l.Counts[i] = had?.Counts[i] ?? 0; } if (c.N < 8) l.Levels[(int)Power.Atomic] = 0;   /* the Atomic Breath is chapter 8's */ return l;
    }
}
