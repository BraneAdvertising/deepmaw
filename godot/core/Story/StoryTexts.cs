using System; using System.Collections.Generic;
namespace Deepmaw.Core.Story;

/// <summary>When something about it is near, the narrator says this, once: a kind of shore life (its model's name) and how near in metres plus sizes of the hero.</summary>
public readonly record struct Remark(string Kind, float Within, string Line);

/// <summary>What is said in a chapter besides its titles and goals (those are in core/Progress/StoryMap.cs). Every line is one of snd/vo/lines.json; Goal: the line for each goal in the order of the chapter's list.</summary>
public sealed record ChapterTexts(string[] Opening, string[] Goal, string[] Ambient, Remark[] Remarks, string[] Bystanders, string Second, string Fail) { /// <summary>The recorded closing line, where it is not the one of the chapter list.</summary>
    public string Close; }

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
        ["mercy"] = new(new[] { "ST. MERCY HOSPITAL · THE SMALL HOURS", "A place of healing, clean sheets and regular meals.", "Tonight it admits one more. Through the wall." }, new[] { "Staff and patients eaten. Waiting times are down.", "Staff and patients eaten. Waiting times are down.", "Hospital empty. Every bed is now available.", "7 m. You are taller than the ambulance bay." },
            new[] { "Visiting hours are over. Visitors, that means you.", "Ward 3, please stop screaming. Others are resting.", "The cafeteria is closed. Something ate the cafeteria.", "The management regrets tonight's inconvenience." }, Array.Empty<Remark>(), No, "The mayor telephones the army.", "Sedated by security. You wake up in a very small tank.") { Close = "St. Mercy reports no patients. A perfect record." },
        ["cordon"] = new(new[] { "THE CITY · DAY THREE OF THE EMERGENCY", "The army has arrived, with sandbags and confidence.", "Citizens are asked to remain calm and indoors.", "The creature has made no such promise." }, new[] { null, "Soldiers eaten. Morale is under review.", null, "Cordon broken. The line is now a suggestion.", "18 m. You can see over the sandbags. And the bank." },
            No, Array.Empty<Remark>(), No, "The army goes home to fetch something bigger.", "Contained. The army holds a parade. You are the float.") { Close = "The cordon held for six hours. The press were told nine." },
        ["fort"] = new(new[] { "FORT CALDER · RESTRICTED AREA", "Here the taxpayer's money is hard at work.", "Hangar 9 does not appear on any map.", "Please mind the fence. While there is one." }, new[] { "Radar destroyed. The base is now guessing.", "Fuel tanks destroyed. A lovely evening for it.", "Barracks destroyed. Reveille is cancelled.", "Hangars destroyed. All but one.", "46 m. The tallest thing at Fort Calder. For now." },
            No, Array.Empty<Remark>(), No, null, "Fort Calder stands. You are on display in Hangar 3.") { Close = "Fort Calder is destroyed. Hangar 9 is open." },
        ["deep"] = new(new[] { "THE COAST · THE MORNING AFTER", "The army's new machine wades out to finish the job.", "It is taller. It is stronger. It does not float.", "You do." }, new[] { "Ambushes landed. The fishing fleet is now a dinghy.", null, "70 m. Big enough to stop hiding." },
            No, Array.Empty<Remark>(), No, "Then it turned around.", "Caught in the shallows. Machines 1, nature 0.") { Close = "It hid for a week and ate for all seven days." },
        ["fission"] = new(new[] { "THE HARBOR · HIGH TIDE", "In this corner: nine thousand tons of national pride.", "In the other: a fish that got ideas.", "The harbor master has left for the day." }, new[] { "FERROX staggered. Its warranty is void.", "FERROX destroyed. The reactor has other plans." },
            No, Array.Empty<Remark>(), No, null, "Scrapped by a robot. The army orders six more."),
        ["titans"] = new(new[] { "THE CITY · ONE MONTH AFTER THE BLAST", "The zoo is short one ape. The sewers, one rat.", "Both have been found. From a great distance.", "The city is now a buffet with three guests." }, new[] { "276 m. The skyline is now below your chin.", null },
            No, Array.Empty<Remark>(), No, null, "Eaten by a rival. Third place in a field of three.") { Close = "The city has been eaten. All three want seconds." },
        ["isles"] = new(new[] { "THE ARCHIPELAGO · HOLIDAY SEASON", "Sun-kissed islands, each a short swim apart.", "For some visitors, a short step.", "The tourist board advises against all travel." }, new[] { "Islands eaten. The sea is now a puddle. Ascend.", "Seas crossed. The continent is next. Ascend.", null },
            No, Array.Empty<Remark>(), No, null, "Eaten at sea. The rival does not send flowers.") { Close = "The islands are gone. The atlas is now a pamphlet." },
        ["world"] = new(new[] { "THE EARTH · WHAT IS LEFT OF IT", "Three giants now share one small planet.", "The planet has asked for volunteers to leave.", "One of the three is not going anywhere." }, new[] { "One rival dead. The Earth is now a two-seater.", null, null },
            No, Array.Empty<Remark>(), No, null, "You were the one left behind. In several pieces.") { Close = "Two giants remain. The Earth is too small for either." },
        ["solar"] = new(new[] { "THE SOLAR SYSTEM · NO FIXED DATE", "Out here there is no air, no sound and no newsreel.", "Only a row of planets, and something bright for dessert." }, new[] { "Planets eaten. Their orbits are now for rent.", "Big enough for the Sun. Mind your tongue.", "The Sun is eaten. It is dark, and you are not." },
            No, Array.Empty<Remark>(), No, null, "Eaten in orbit. The planets carry on without you.") { Close = "The Sun set once more, permanently." },
        ["horizon"] = new(new[] { "THE COSMOS · LATER THAN IT HAS EVER BEEN", "Two appetites remain in all of creation.", "Creation is not large enough for both.", "It is barely large enough for one." }, new[] { null, "Last rival eaten. You are now the whole food chain." },
            No, Array.Empty<Remark>(), No, null, "Eaten by the last rival. It finishes the universe alone.") { Close = "It ate everything. Then there was only it." },
    };
    static readonly Dictionary<Order, string[]> Line = new()
    {
        [Order.Line] = new[] { "All posts, the line holds. That is an order." }, [Order.Spotted] = new[] { "Target sighted. Larger than the briefing said." }, [Order.Engaged] = new[] { "Rifles are annoying it, sir. Only annoying it.", "The briefing was this morning. Update it." }, [Order.ManDown] = new[] { "Line is holding, sir. The jeep is not." },
        [Order.Breach] = new[] { "Roadblock breached. It did not use the road.", "Sir, we do not have two minutes." }, [Order.Armour] = new[] { "Armor is two minutes out. Hold for two minutes." }, [Order.Air] = new[] { "Eyes on target. It is looking back." }, [Order.Out] = new[] { "Nobody retreats. We redeploy. Redeploy now." },
    };
    public static string[] Orders(string chapter, Order o) => (chapter == "fort" ? Base : Line).GetValueOrDefault(o, No);
    static readonly Dictionary<Order, string[]> Base = new()
    {
        [Order.Line] = new[] { "Protect Hangar 9. Do not ask about Hangar 9." }, [Order.Gate] = new[] { "It ignored the sign, sir. And the gate." }, [Order.Spotted] = new[] { "Intruder on the perimeter. This is not a drill." }, [Order.Engaged] = new[] { "All personnel to stations. Yes, the cooks too." }, [Order.Radar] = new[] { "Radar is down. Radar is in its mouth." }, [Order.Fuel] = new[] { "Requesting permission to be elsewhere." }, [Order.Runway] = new[] { "Runway is closed. Runway is in two pieces." },
        [Order.Hangar9] = new[] { "Wake the engineers. Tell them \"ready or not\".", "It isn't finished. One eye works. No paint.", "It has fists. Open the doors." }, [Order.Air] = new[] { "Wake the engineers. Tell them \"ready or not\"." }, [Order.Lost] = new[] { "It isn't finished. One eye works. No paint." },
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
        foreach (var t in All.Values) { foreach (var a in new[] { t.Opening, t.Goal, t.Ambient, t.Bystanders }) foreach (var s in a) if (s != null) yield return s; foreach (var r in t.Remarks) yield return r.Line; if (t.Second != null) yield return t.Second; if (t.Fail != null) yield return t.Fail; }
        foreach (var m in new[] { Line, Base }) foreach (var c in m.Values) foreach (var s in c) yield return s;
        foreach (var c in Calls.Values) foreach (var s in c) yield return s;
    }
}
