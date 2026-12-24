using System; using System.Collections.Generic;
namespace Deepmaw.Core.Story;

/// <summary>When something about it is near, the narrator says this, once: a kind of shore life (its model's name) and how near in metres plus sizes of the hero.</summary>
public readonly record struct Remark(string Kind, float Within, string Line);

/// <summary>What is said in a chapter besides its titles and goals (those are in core/Progress/StoryMap.cs). Every line is one of snd/vo/lines.json; Goal: the line for each goal in the order of the chapter's list.</summary>
public sealed record ChapterTexts(string[] Opening, string[] Goal, string[] Ambient, Remark[] Remarks, string[] Bystanders, string Second, string Fail);

public static class StoryTexts
{
    static readonly string[] No = Array.Empty<string>(); static readonly ChapterTexts Silent = new(No, No, No, Array.Empty<Remark>(), No, null, null);
    static readonly Dictionary<string, ChapterTexts> All = new()
    {
        ["spawn"] = new(No, new[] { "25 sea creatures eaten. The pool is very quiet.", "70 cm. You no longer fit in the bucket." },
            new[] { "The tide goes out. The crabs do not go with it.", "Something small has eaten something slightly smaller.", "It is 23 centimeters long and already difficult." },
            new Remark[] { new("crab", 1.5f, "The common crab fears nothing. Yet."), new("jelly", 4, "The jellyfish has no brain. It shows."), new("tuna", 9, "The big fish has noticed you.") }, No, "The surviving ones, at any rate.", "Eaten by a fish. Science will never know."),
        ["beach"] = new(new[] { "SUNSET BEACH · A HOLIDAY WEEKEND", "Families enjoy the sand, the surf and the sausages.", "One of these will shortly go missing." }, new[] { "15 critters eaten. The rock pools are closed.", "Dog eaten. The stick will not be returned.", "Person-sized. You may now use the boardwalk." },
            new[] { "The gulls have stopped stealing chips. They are watching.", "A sandcastle falls. Nobody claims responsibility." }, Array.Empty<Remark>(),
            new[] { "Fine bathing weather all week, folks.", "Hot dogs! Get them before something else does!", "Put it down, dear. It isn't ours.", "I kicked it and it looked at me. Looked at me!", "Swim between the flags. Away from the thing.", "Fishermen report light catches. Curious.", "A lost dog answers to the name of Biscuit.", "Biscuit's owner asks you to stop looking." }, null, "Kicked into the sea by a man in sandals. Try again."),
        ["wanted"] = new(new[] { "DOWNTOWN · 11:40 PM", "The city sleeps. The switchboard does not.", "Police seek a suspect: short, wet, no fixed address." }, new[] { "10 people eaten. Missing Persons has a queue.", "2 officers eaten. The union will hear of this.", "3.7 m. You no longer fit down the alley.", "Police lost. They are dragging the wrong river." },
            No, Array.Empty<Remark>(), new[] { "Found a hat. No owner. Hat is damp.", "Witness says dog-sized. Second witness disagrees.", "Dispatch, please define \"animal\".", "This is not a prank. Repeat, not a prank.", "Requesting backup. Also requesting a transfer." }, "The army is reading the papers.", "Cornered in an alley. The report says \"large dog\"."),
    };
    static readonly Dictionary<Radio, string[]> Calls = new()
    {
        [Story.Radio.First] = new[] { "All units, reports of an animal attack near the beach." }, [Story.Radio.Report] = new[] { "Caller reports an animal eating a mailman. Whole.", "Multiple callers. Something is eating people." }, [Story.Radio.OfficerDown] = new[] { "Officer down. All units, officer down!", "Officer down. All units. Bring a bigger net." },
        [Story.Radio.Seen] = new[] { "Freeze! Police!", "Visual on the suspect!", "I have eyes on it! Send everyone!", "Torch on it now. It is bigger than the report." }, [Story.Radio.Shots] = new[] { "Shots fired! Suspect is right here!", "Suspect is low, fast and not stopping for us." }, [Story.Radio.OnScene] = new[] { "On scene. Searching on foot." }, [Story.Radio.Coming] = new[] { "Responding, lights and siren.", "En route to assist." },
        [Story.Radio.Lost] = new[] { "Suspect lost. Resume patrol. Stay in pairs.", "All units, suspect lost. Resume patrol." },
    };
    public static string[] Radio(Radio r) => Calls.GetValueOrDefault(r, No);
    public static ChapterTexts Of(string id) => All.GetValueOrDefault(id, Silent);
    public static IEnumerable<string> Lines()
    {
        foreach (var t in All.Values) { foreach (var a in new[] { t.Opening, t.Goal, t.Ambient, t.Bystanders }) foreach (var s in a) yield return s; foreach (var r in t.Remarks) yield return r.Line; if (t.Second != null) yield return t.Second; if (t.Fail != null) yield return t.Fail; }
        foreach (var c in Calls.Values) foreach (var s in c) yield return s;
    }
}
