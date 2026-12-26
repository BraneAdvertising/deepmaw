using System;
using System.Collections.Generic;

namespace Making;

/// <summary>What was understood, in plain words, said from the wish and never from the text that was typed: "a small red dog with a saddle; it breakdances slowly when you come near; it sings". For the player, and for whoever judges whether it is the right deed (docs/expect).</summary>
public static class Plain
{
    public static string Say(Phrase f)
    {
        if (f.Recipe == null) return "nothing"; var o = new List<string> { Thing(f) }; var w = f.Wish; string it = f.Count > 1 ? "they" : "it"; bool many = f.Count > 1;
        if (w.Conduct is { } c)
        {
            if ((c.Rein & Rein.Wild) != 0) o.Add($"{it} obey{(many ? "" : "s")} nobody"); else if ((c.Rein & Rein.Tame) != 0) o.Add($"{it} obey{(many ? "" : "s")} you"); if ((c.Rein & Rein.Steer) != 0) o.Add($"you steer {(many ? "them" : it)}"); else if ((c.Rein & Rein.Seat) != 0) o.Add($"you can ride on {(many ? "them" : it)}"); if (c.Free) o.Add($"{it} go{(many ? "" : "es")} where {it} like{(many ? "" : "s")}");
            foreach (var (can, say) in new[] { (Can.Fly, "fly"), (Can.Roll, "roll along"), (Can.Walk, "walk"), (Can.Swim, "swim"), (Can.Hop, "hop"), (Can.Spin, "spin"), (Can.Glide, "let you glide"), (Can.Blow, "blow air") }) if ((c.Does & can) != 0 && !(can == Can.Spin && Has(w, Verb.Move))) o.Add($"{it} {Does(say, many)}"); if (c.Bursts && !Has(w, Verb.Burst)) o.Add($"{it} {Does("burst", many)}"); if (c.Mood != null) o.Add($"{it} {(many ? "are" : "is")} {c.Mood}");
        }
        if (w.Deeds != null) foreach (var d in w.Deeds) o.Add($"{it} {Say(d, many)}"); if (w.Nots != null) foreach (string n in w.Nots) o.Add($"{it} do{(many ? "" : "es")} not {n}"); for (var p = w.Company; p != null; p = p.Wish.Company) o.Add($"beside {(many ? "them" : it)} stand{(p.Count > 1 ? "" : "s")} {Say(p with { Wish = p.Wish with { Company = null } })}"); return string.Join("; ", o);
    }
    static bool Has(Wish w, Verb v) { if (w.Deeds != null) foreach (var d in w.Deeds) if (d.Verb == v) return true; return false; }
    /// <summary>Only the thing with what is on it, without what it does.</summary>
    public static string Thing(Phrase f)
    {
        var w = f.Wish; var a = new List<string>(); void If(bool yes, string s) { if (yes && !a.Contains(s)) a.Add(s); }
        If(w.Size >= 5, "giant"); If(w.Size is >= 2.6f and < 5, "huge"); If(w.Size is >= 1.3f and < 2.6f, "big"); If(w.Size <= 0.35f, "tiny"); If(w.Size is > 0.35f and <= 0.8f, "small"); if (w.Stretch is { } v) { If(v.Y > 1.4f, "tall"); If(v.Z > 1.6f, "long"); If(v.Y < 0.5f, "flat"); If(v.X > 1.6f, v.Z > 1.3f ? "fat" : "wide"); If(v.X < 0.6f, "thin"); }
        if (w.Dials is { } d) { If(d.Danger > 0.3f, "dangerous"); If(d.Danger < -0.3f, "harmless"); If(d.Courage > 0.3f, "brave"); If(d.Courage < -0.3f, "timid"); If(d.Speed > 0.3f, "fast"); If(d.Speed < -0.3f, "slow"); If(d.Strength > 0.3f, "strong"); If(d.Strength < -0.3f, "weak"); If(d.Weight > 0.3f, "heavy"); If(d.Weight < -0.3f, "light"); If(d.Mood > 0.3f, "cheerful"); If(d.Mood < -0.3f, d.Danger > 0.2f ? "bad-tempered" : "sad"); If(d.Age < -0.3f, "young"); If(d.Shine > 0.3f, "shiny"); If(d.Magic > 0.3f, "magic"); If(d.Noise > 0.3f, "loud"); If(d.Noise < -0.3f, "quiet"); }
        If(w.Angry && !a.Contains("bad-tempered"), "angry"); if (w.Mood != null) If(true, w.Mood); If(w.Old || f.Age > 0.6f && w.Rust < 0.6f, "old"); If(w.Rust >= 0.6f, "rusty"); If(w.Broken, "broken"); If(w.Frozen, "frozen"); If(w.Wet, "wet"); If(w.Electric, "electric"); If(w.Sticky, "sticky"); If(w.Slippery, "slippery"); If(w.Burning, "burning"); If(w.Spikes, "spiky"); If(w.Glow > 0, "glowing"); if (w.Form != null) If(true, w.Form); if (w.Pattern != null) If(true, w.Pattern == "stripes" ? "striped" : "spotted"); if (w.Colour is { } c) If(true, Words.ColourName(c)); if (w.Stuff != null) If(true, w.Stuff);
        string s = string.Join(' ', a); s = (s == "" ? "" : s + " ") + f.Recipe; s = f.Count > 1 ? f.Count + " " + s + (f.Recipe.EndsWith('s') || f.Recipe is "sheep" or "fish" ? "" : "s") : Words.A(s); var with = new List<string>(); if (w.Wings) with.Add("wings"); if (w.Wheels) with.Add("wheels"); if (w.Legs) with.Add("legs"); if (w.Hat) with.Add("a hat"); if (w.Gear != null) foreach (var g in w.Gear) with.Add((g.Count > 1 ? g.Count + " " : "") + (g.Colour is { } gc ? Words.ColourName(gc) + " " : "") + (g.Count > 1 && !g.What.EndsWith('s') ? g.What + "s" : g.Count == 1 ? Words.A(g.What) : g.What)); if (with.Count > 0) s += " with " + (with.Count > 1 ? string.Join(", ", with.GetRange(0, with.Count - 1)) + " and " : "") + with[^1];
        if (w.Rider != null) s += ", on it " + Say(w.Rider); if (w.Pull != null) s += ", pulled by " + Say(w.Pull); if (w.On != null) s += " on " + Say(w.On); if (w.Full != null) s += ", in it or on it " + Say(w.Full); if (w.With != null) s += ", together with " + Say(w.With); return s;
    }
    static readonly string[] whom = { "", "you", "monsters", "others", null, "itself", "the ground", "the sky", "water" };
    /// <summary>One deed: "throws bananas at monsters when you come near".</summary>
    public static string Say(Deed d, bool many = false)
    {
        string who = d.About == About.Kind ? Words.A(d.Of ?? d.Object ?? "thing") : whom[(int)d.About], of = d.Of ?? d.Object, at = who == "" ? "" : " at " + who, to = who == "" ? "" : " to " + who, him = who == "" ? "" : " " + who, thing = of == null || d.About == About.Kind ? "" : " " + of, seen = d.About is About.Nobody or About.Kind ? "" : " for " + who; bool near = d.When == When.Near && d.About != About.Nobody; if (near) at = to = seen = "";
        string act = d.Verb switch
        {
            Verb.Move => (d.Word ?? "move") + (d.Of != null ? " with " + d.Of : "") + (near ? "" : d.About == About.Kind ? " with " + who : seen), Verb.Go => d.About switch { About.Sky => "fly up into the air", About.Maker => "come to you", About.Water => "swim in the water", About.Nobody or About.Itself => "go about", About.Ground => "go along the ground", _ => "go to " + who }, Verb.Follow => "follow" + him, Verb.Flee => "run away" + (who == "" ? "" : " from " + who), Verb.Chase => "chase" + him, Verb.Circle => "circle around" + him, Verb.Lead => "lead" + him, Verb.Guard => "guard" + him, Verb.Climb => "climb" + him, Verb.Leap => "jump" + (who == "" || near ? "" : d.About == About.Kind ? " over " + who : at), Verb.Dive => "dive",
            Verb.Give => "give off" + (thing == "" ? " something" : thing) + (near ? "" : to), Verb.Pour => "pour out" + (thing == "" ? " water" : thing) + (d.About == About.Kind ? " over " + who : ""), Verb.Blow => "blow" + (thing == "" ? " air" : thing) + at, Verb.Shine => "shine", Verb.Sound => (d.Word is null or "play" or "play itself" ? "play " + (of ?? "music") : d.Word) + at, Verb.Drop => (thing == "" ? "drop things" : "make" + thing + " that come" + (of.EndsWith('s') ? "" : "s") + " out") + (d.About is About.Nobody or About.Ground || near ? "" : to),
            Verb.Hit => "hit" + him, Verb.Push => "push" + him, Verb.Pull => "pull" + him, Verb.Carry => thing != "" ? "bring" + thing + to : "carry" + him, Verb.Throw => d.About == About.Kind ? "throw " + who : "throw" + (thing == "" ? " something" : thing) + at, Verb.Hold => "hold" + him, Verb.Eat => "eat" + him, Verb.Feed => "feed" + him + (thing == "" ? "" : " with" + thing), Verb.Heal => "heal" + him, Verb.Scare => "scare" + him, Verb.Lure => "attract" + him, Verb.Hide => "hide" + (who == "" ? "" : " from " + who), Verb.Clean => "clean" + him, Verb.Paint => "paint" + him, Verb.Open => "open" + him, Verb.Build => "build " + (of ?? "something"),
            Verb.Touch => $"make {(who == "" ? "what it touches" : who)} feel {of ?? "it"}", Verb.Split => "split in two", Verb.Copy => "make a copy" + (who == "" ? "" : " of " + who), Verb.Vanish => "vanish", Verb.Burst => "burst with a bang", Verb.Break => "break" + him, Verb.Become => d.About is About.Itself or About.Nobody ? "turn into " + Words.A(of ?? "something") : $"turn {who} into {Words.A(of ?? "something")}", Verb.Sleep => "sleep", Verb.Wake => "wake up" + him, Verb.Grow => "grow larger", Verb.Shrink => "shrink", _ => "do something",
        };
        string how = ""; if (d.Moves != default && d.Word != null && Verbs.All.TryGetValue(d.Word, out var row) && row.Moves != default) { float k = d.Moves.Beat / MathF.Max(0.01f, row.Moves.Beat); how = k < 0.77f ? " slowly" : k > 1.35f ? " fast" : ""; }
        string when = d.When switch { When.Touched => " when touched", When.Near => d.About switch { About.Foe => " when a monster comes near", About.Other => " when somebody comes near", _ => " when you come near" }, When.Hurt => " when it is hurt", When.Night => " at night", When.Day => " by day", When.Wet => " when wet", When.Told => " when you say so", When.Once => " once", When.Now_and_then => " now and then", _ => "" }; int cut = act.IndexOf(' '); return Does(act, many) + how + when;
    }
    /// <summary>The first word in the third person: "wash the car" > "washes the car".</summary>
    static string Does(string s, bool many)
    {
        if (many) return s; int cut = s.IndexOf(' '); string v = cut < 0 ? s : s[..cut], rest = cut < 0 ? "" : s[cut..]; if (v is "do" or "go") v += "es"; else if (v.EndsWith('s') || v.EndsWith("sh") || v.EndsWith("ch") || v.EndsWith('x') || v.EndsWith('z')) v += "es"; else if (v.Length > 1 && v[^1] == 'y' && !"aeiou".Contains(v[^2])) v = v[..^1] + "ies"; else v += "s"; return v + rest;
    }
}
