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
    };
    public static ChapterTexts Of(string id) => All.GetValueOrDefault(id, Silent);
    public static IEnumerable<string> Lines()
    {
        foreach (var t in All.Values) { foreach (var a in new[] { t.Opening, t.Goal, t.Ambient, t.Bystanders }) foreach (var s in a) yield return s; foreach (var r in t.Remarks) yield return r.Line; if (t.Second != null) yield return t.Second; if (t.Fail != null) yield return t.Fail; }
    }
}
