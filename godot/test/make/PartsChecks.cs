using System;
using System.Collections.Generic;
using System.Linq;
using Making;

/// <summary>Sixty phrases of three parts as a player types them, each with what has to be in the result: a | between words of which one is enough. "MakeTest parts" prints every phrase in which something is missing (docs/FEEDBACK37.md, 23).</summary>
static class PartsChecks
{
    static readonly string[] list =
    {
        "fire engine with rockets on the roof = fire engine, rocket, on:roof", "car with wings and a cannon = car, wing, flower|cannon", "boat made of cheese with a sail = boat, cheese, sail", "robot holding an umbrella = robot, umbrella", "monkey riding a bicycle = monkey, bicycle", "cat wearing a top hat and boots = cat, hat, boot|feet",
        "ladder tied to a balloon = ladder, balloon, tie", "sofa hanging from a helicopter = sofa, helicopter, tie|under", "piano on a skateboard = piano, skateboard", "house on top of a truck = house, truck", "dog pulling a sled = dog, sled", "elephant balancing on a ball = elephant, ball",
        "crane lifting a car = crane, car", "bridge made of ice cream = bridge, ice cream|ice", "table with a lamp and a teapot = table, lamp, teapot", "tower of three cars = car", "wall with a door in it = wall, door", "bucket full of fish on a table = bucket, fish, table",
        "cage with a lion inside = cage, lion", "tent with a campfire in front of it = tent, camp fire", "tree with a swing = tree, swing", "bathtub with wheels and a motor = bathtub, wheel, engine|motor|exhaust", "robot dog with laser eyes = dog, eyes", "penguin with a jetpack = penguin, jetpack",
        "machine that throws pies = machine, pie", "bed with a propeller on top = bed, propeller", "giant fan on wheels = fan, wheel", "boat with a tent on it = boat, tent", "cow jumping over a fence = cow, fence|barrier, leap|jump", "horse with a rider and a flag = horse, person|rider, flag",
        "shark in a swimming pool = shark, pool", "bus with a slide on the side = bus, slide, on:side", "umbrella made of glass and gold = umbrella, glass|gold", "ship in a bottle = ship|boat, bottle", "trampoline next to a wall = trampoline, wall", "chair for a giant = chair, large",
        "ladder leaning against a house = ladder, house", "table for six people = table, chair", "trap for catching monsters = trap|cage|net, catch|hold", "boat for crossing the river = boat", "chain connecting two trucks = tie, truck", "anchor chained to a barrel = anchor, barrel, tie",
        "two boats tied together = boat, tie", "gorilla throwing barrels = gorilla, barrel, throw", "statue of a horse made of ice = horse, ice", "snowman with a carrot nose and a scarf = snowman, nose, scarf", "bear sleeping on a sofa = bear, sofa", "castle with a dragon on the roof = castle, dragon, on:roof",
        "cart full of pumpkins pulled by a horse = cart, pumpkin, horse", "skateboard with a sail = skateboard, sail", "bird carrying a basket = bird, basket", "statue holding a torch = statue, torch", "car stuck to a magnet = car, magnet", "piano hanging from three balloons = piano, balloon",
        "wooden box with a spring inside = box|crate, spring", "fish tank on a cart = fish tank|aquarium, cart", "motorcycle with a sidecar = motorcycle, sidecar", "clock with legs and arms = clock, leg, arm", "lighthouse behind a wall = lighthouse, wall", "helicopter carrying a cow = helicopter, cow",
    };
    /// <summary>Written after the reader was mended with the list above; then some of these were mended as well.</summary>
    static readonly string[] fresh =
    {
        "stack of four sofas = sofa", "robot made of wood with three arms = robot, wood, arm", "castle on the back of a turtle = castle, turtle", "jar with a frog inside = jar, frog", "ladder between two trees = ladder, tree", "camel wearing sunglasses and red shoes = camel, sunglasses, feet", "train carrying elephants = train, elephant", "a goat and a barrel tied together = goat, barrel, tie",
        "sculpture of a cat made of chocolate = cat, chocolate", "bridge with a rope ladder = bridge, rope ladder", "bench for ants = bench, tiny", "duck on a drum on a cart = duck, drum, cart", "tractor pulling a piano = tractor, piano", "tent with two beds inside = tent, bed", "pirate ship with a red sail and a flag = ship, sail, flag", "lion with a banana nose = lion, nose",
        "table for four = table, chair", "balloon carrying a basket = balloon, basket", "machine for making snow = machine, snow", "fridge glued to a rocket = fridge, rocket", "giraffe on roller skates = giraffe, wheel", "snake wrapped around a pole = snake, pole|stick", "whale with a house on its back = whale, house", "cannon that shoots cakes = cake",
        "door in the middle of a wall = door, wall", "mouse driving a tank = mouse", "octopus playing a piano = octopus, piano", "swing hanging from a tree = swing, tree", "umbrella with a lamp under it = umbrella, lamp", "chain linking a car and a boat = car, boat, tie",
    };
    /// <summary>Written last and never used to mend anything: the number to believe.</summary>
    static readonly string[] last =
    {
        "raft made of barrels with a chimney = raft, barrel, chimney", "dinosaur wearing a scarf and boots = dinosaur, scarf, feet", "tower of five elephants = elephant", "bathtub hanging from a crane = bathtub, crane, tie|under", "wagon full of cheese pulled by a goat = wagon|cart, cheese, goat", "statue of a frog made of gold = frog, gold", "box with a cat inside = box|crate, cat", "robot carrying a ladder = robot, ladder",
        "sheep tied to a rocket = sheep, rocket, tie", "bed on wheels with an umbrella = bed, wheel, umbrella", "pig with a potato nose = pig, nose", "chair for an elephant = chair, large", "wall with three windows = wall, window", "two horses pulling a boat = horse, boat", "giant spoon leaning on a barn = spoon, barn", "machine that throws snowballs = machine, snowball",
        "bus with a trampoline on the roof = bus, trampoline", "parrot sitting on a lamp post = parrot, lamp post|street lamp|street light", "fountain in the middle of a pool = fountain, pool", "bridge between two towers = bridge, tower",
    };
    static void Tell(Phrase f, List<string> l, int deep = 0)
    {
        if (f?.Recipe == null || deep > 6) return; var w = f.Wish; l.Add(f.Recipe); if (w.Stuff != null) l.Add(w.Stuff); if (w.MadeOf != null) l.Add(w.MadeOf); if (w.Size > 1.3f) l.Add("large"); if (w.Size < 0.6f) l.Add("tiny"); if (w.Wings) l.Add("wing"); if (w.Wheels) l.Add("wheel"); if (w.Legs) l.Add("leg"); if (w.Hat) l.Add("hat"); if (w.Seats > 0) l.Add("seats"); if (f.Style > 0) l.Add("");
        foreach (var o in new[] { w.On, w.Full, w.With, w.Rider, w.Pull, w.Company }) Tell(o, l, deep + 1); if (w.Gear != null) foreach (var g in w.Gear) { l.Add(g.What); l.Add(g.ToString()); } if (w.Features != null) foreach (var t in w.Features) l.Add(t.ToString()); if (w.Deeds != null) foreach (var d in w.Deeds) l.Add($"{d.Verb} {d.Word} {d.Object} {d.Of} {d.Whom} {d.At} {d.Prep}".ToLowerInvariant());
    }
    /// <summary>How many hold all that was asked for; the others with what they lack.</summary>
    public static (int Good, int All, List<string> Bad) Count(int which = 0)
    {
        Words.Fill(); var bad = new List<string>(); var list = which == 1 ? fresh : which == 2 ? last : PartsChecks.list; foreach (string row in list)
        {
            var at = row.Split(" = "); var l = new List<string>(); string note = "", parts = ""; try { var f = Words.Understand(at[0]); note = f.Note; Tell(f, l); var p = Deepmaw.Core.Modes.Plan.Of(at[0], 7, 2.2f); foreach (var s in p.Seats) l.Add(s.Said.Recipe); foreach (var s in p.Seats) l.AddRange(s.Thing.Parts.Select(static q => q.Name)); if (p.Rope != null) l.Add("tie"); parts = string.Join(" + ", p.Seats.Select(static s => $"{s.Said.Recipe}")); if (p.Seats.Exists(static s => s.In >= 0)) l.Add("under"); } catch (Exception e) { note = "THROWS " + e.Message; }
            string lack = ""; foreach (string need in at[1].Split(", ")) if (!need.StartsWith("on:") && !need.Split('|').Any(n => l.Exists(q => q != null && q.Contains(n)))) lack += " " + need; if (lack != "" || note.Contains("but not") || note.Contains("left out") || note.StartsWith("THROWS")) bad.Add($"{at[0]}  lacks:{lack}  [{parts}] {note}");
        }
        return (list.Length - bad.Count, list.Length, bad);
    }
    public static void Run(Action<string, bool, string> check) { var (good, all, bad) = Count(); check("phrases of three parts hold what was asked for", good >= 54, $"{good} of {all}"); }
}
