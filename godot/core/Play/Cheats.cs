using System;
using Deepmaw.Core.Combat; using Deepmaw.Core.Modes; using Deepmaw.Core.Story;

namespace Deepmaw.Core.Play;

/// <summary>For trying things out (web: js/cheats.js): the page "Cheats" of the pause menu, never online. What is done here marks the world (World.Cheated), and such a match or chapter earns nothing: no record, medal, monster, chapter or checkpoint.</summary>
public sealed class Cheats
{
    /// <summary>The one switch: false in what is sold, then the page is not there.</summary>
    public const bool On = true;
    /// <summary>Kept over a restart and from match to match, until it is switched off.</summary>
    public static bool God;
    /// <summary>The buttons act on the nearest rival's body instead of one's own.</summary>
    public bool OnRival;

    public static readonly (string Id, string Text)[] You = { ("grow", "Grow \u00d72"), ("shrink", "Shrink \u00bd"), ("heal", "Heal"), ("god", "God mode"), ("powers", "Max powers"), ("recharge", "Recharge"), ("win", "Win chapter"), ("alone", "Remove rivals") };
    public static readonly (string Id, string Text)[] Body = { ("arm", "Lose an arm"), ("leg", "Lose a leg"), ("tail", "Lose the tail"), ("head", "Lose the head"), ("whole", "Whole again") };
    public static readonly (string Id, string Text)[] Happen = { ("core", "Glowing core"), ("bounty", "Bounty"), ("dare", "Dare"), ("ambush", "Rival: ambush"), ("revenge", "Rival: revenge"), ("search", "Survival: search") };
    const float Mile = 1609.344f, Foot = 0.3048f;
    /// <summary>Heights in metres; the last one has let go of the Earth.</summary>
    public static readonly (string Id, string Text, float Height)[] Sizes = { ("s0", "6 ft", 6 * Foot), ("s1", "30 ft", 30 * Foot), ("s2", "100 ft", 100 * Foot), ("s3", "400 ft", 400 * Foot), ("s4", "1 mi", Mile), ("s5", "27 mi", 27 * Mile), ("s6", "150 mi", 150 * Mile), ("s7", "1500 mi", 1500 * Mile), ("s8", "Solar system", 0) };

    readonly World w; readonly Monster hero; readonly Match match; readonly StoryRun story; readonly Survival hunt; readonly Brawl fights;
    public Cheats(World world, Monster hero, Match match = null, StoryRun story = null, Survival hunt = null) { w = world; this.hero = hero; this.match = match ?? story?.Match; this.story = story; this.hunt = hunt; fights = world.Fights ?? match?.Brawl as Brawl; }

    /// <summary>In every frame: God mode holds for whoever is played now.</summary>
    public void Keep()
    {
        if (hunt != null) { if (God) { w.Cheated = true; hunt.Person.Safe = 1; } return; }
        if (hero.God == God) return; hero.God = God; if (God) w.Cheated = true;
    }
    /// <summary>Does it and says what came of it.</summary>
    public string Do(string id)
    {
        if (id == "god") { God = !God; Keep(); return God ? "You take no damage, and nobody knocks you down or swallows you" : "God mode is off"; } if (id == "who") { OnRival = !OnRival; return OnRival ? "The buttons act on the nearest rival" : "The buttons act on you"; }
        if (id == "search") return Search(); if (hunt != null) return "Not in Survival: you are a person there"; if (match != null && match.Ending != Ending.None || match?.Finale != null || story != null && !story.Playing) return "Not at this moment"; if (!hero.Alive) return "You are not alive";
        foreach (var (s, _, h) in Sizes) if (s == id) return Jump(h); string said = id switch { "grow" => Times(2), "shrink" => Times(0.5f), "heal" => Heal(hero), "powers" => Powers_(), "recharge" => Recharge(), "win" => Win(), "alone" => Alone(), "arm" => Lose(Part.ArmL, Part.ArmR), "leg" => Lose(Part.LegL, Part.LegR), "tail" => Lose(Part.Tail, Part.Tail), "head" => Lose(Part.Head, Part.Head), "whole" => Whole(), "core" or "bounty" or "dare" => Event(id), "ambush" => Come(true), "revenge" => Come(false), _ => "?" };
        return said;
    }

    // ---- size
    string Times(float k) { float r = Growth.RadiusOf(hero.Mass * k); if (r < 0.05f) return "Smaller does not go"; if (r > 0.98f * Ladder.Stages[^1].To) return "Bigger does not go"; Size(r); return k > 1 ? "Mass doubled" : "Mass halved"; }
    void Size(float r)
    {
        w.Cheated = true; fights?.Release(hero.Id); hero.R = hero.PrevR = hero.PeakR = r; hero.Mass = Growth.MassOf(r); hero.Stomach = 0; hero.Form = Growth.Form(r); hero.RootedFor = 0;
    }
    string Jump(float height)
    {
        bool space = height <= 0, was = w.Isles?.Skies is { Out: true }; float r = space ? 1.05f * Skies.Leaves : height / Growth.ModelHeight; if (was && !space) return "You have left the Earth: only Restart leads back"; if (space && w.Isles?.Skies == null || r > 120 && w.Isles is not { Open: true }) return "This match ends with the first island: choose Free Play with the islands";
        if (story != null && !space && r > 120 && story.Voyage == null) return "This chapter ends with the first island"; if (space && story != null && story.Heavens == null) return "This chapter stays on the Earth";
        Size(r); hero.Vx = hero.Vy = hero.Vz = hero.KnockX = hero.KnockZ = 0; hero.Sunk = 0; hero.Air = false; hero.Burst = 0; hero.GuardYaw = float.NaN; if (!space && !was) Stand(r);
        return space ? "You let go of the Earth. Resume" : "Resume to see it";
    }
    /// <summary>A place where a body of that size has room: on the island up to 25 m of height, then before its coast, then before the nearest island bigger than itself, or where it is.</summary>
    void Stand(float r)
    {
        float x = hero.X, z = hero.Z; var I = w.Island;
        if (r > 150 && w.Isles != null) { Isle b = null; float bd = 1e30f; foreach (var o in w.Isles.All) if (o.Food >= 0 && w.Food.Alive[o.Food] && o.R0 > 1.2f * r) { float d = (o.X - x) * (o.X - x) + (o.Z - z) * (o.Z - z); if (d < bd) { bd = d; b = o; } } if (b != null) { float l = MathF.Sqrt(bd) + 1e-3f, off = b.R0 * 1.3f + 4 * r; x = b.X + (x - b.X) / l * off; z = b.Z + (z - b.Z) / l * off; hero.Yaw = hero.PrevYaw = MathF.Atan2(b.X - x, b.Z - z); } }
        else if (r > 11 && x * x + z * z < 4 * I.R0 * I.R0) { float a = MathF.Atan2(z, x), d = I.CoastAt(a) + 2.5f * r; x = MathF.Cos(a) * d; z = MathF.Sin(a) * d; hero.Yaw = hero.PrevYaw = MathF.Atan2(-x, -z); }
        if (r <= 11 && w.Town != null && I.Inland(x, z) > 0) w.Town.Collide(ref x, ref z, 0.7f * r, I.HeightAt(x, z), I.HeightAt(x, z) + Growth.ModelHeight * r); hero.X = hero.PrevX = x; hero.Z = hero.PrevZ = z; hero.Y = hero.PrevY = MathF.Max(I.HeightAt(x, z), -0.72f * r);
    }

    // ---- body and powers
    string Heal(Monster m) { w.Cheated = true; m.Health = 1; m.Downed = 0; if (fights?[m.Id] is { } f) { fights.Release(m.Id); f.Health = 1; f.Down = f.Fall = f.Stun = f.Prone = 0; f.Parts.Restore(); } return "Healed"; }
    string Powers_() { w.Cheated = true; for (int i = 0; i < Core.Powers.Count; i++) hero.Powers.SetLevel((Power)i, 3); return "Every power at level 3"; }
    string Recharge() { w.Cheated = true; for (int i = 0; i < Core.Powers.Count; i++) hero.Powers.SetWait((Power)i, 0); if (fights?[hero.Id] is { } f) { f.Heat = 1; f.HeatLock = 0; } return "Every power is ready"; }
    Monster Nearest() { Monster b = null; float bd = 1e38f; foreach (var m in w.Monsters) if (m != hero && m.Alive && !m.IsPlayer) { float d = (m.X - hero.X) * (m.X - hero.X) + (m.Z - hero.Z) * (m.Z - hero.Z); if (d < bd) { bd = d; b = m; } } return b; }
    Monster Whom => OnRival ? Nearest() : hero;
    string Lose(Part first, Part then)
    {
        var m = Whom; if (m == null) return "No rival is alive"; if (fights?[m.Id] is not { } f) return "Nobody loses a limb in this chapter"; if (!f.Parts.Has(first)) return $"{m.Species.ToString().ToUpperInvariant()} has no tail"; var p = f.Parts.Lost(first) > 0 ? then : first; if (f.Parts.Lost(p) > 0) return "Already gone";
        w.Cheated = true; fights.Release(m.Id); fights.Sever(m.Id, p); return "Gone. Resume to see it";
    }
    string Whole() { var m = Whom; if (m == null) return "No rival is alive"; Heal(m); return $"{m.Species.ToString().ToUpperInvariant()} is whole"; }

    // ---- what otherwise takes minutes
    string Alone() { if (story != null) return "This chapter needs its monsters"; if (match == null || match.Minds.Count == 0) return "There are no rivals"; w.Cheated = true; match.Vacant = true; foreach (var q in match.Minds) if (q.M.Alive) { fights?.Release(q.M.Id); q.M.Alive = false; } return "No rivals any more. The match goes on"; }
    string Event(string id) { if (match?.Happenings is not { } h) return "Only in Duel, Feast and Free Play, with events switched on"; if (hero.R > 120 || w.Isles?.Skies is { Out: true }) return "Only on the first island, up to 260 m"; if (!h.Call(w, id)) return id == "bounty" ? "No rival is alive" : "There is no room for it here: go into the city"; w.Cheated = true; return "It has begun. Resume"; }
    string Come(bool sneak)
    {
        if (match == null || match.Minds.Count == 0) return "Only in Duel and Free Play"; if (match.Setup.Truce > 1e9f) return "Fighting is set to Never in this match"; Modes.Mind b = null; float bd = 1e38f; foreach (var q in match.Minds) if (q.M.Alive) { float d = (q.M.X - hero.X) * (q.M.X - hero.X) + (q.M.Z - hero.Z) * (q.M.Z - hero.Z); if (d < bd) { bd = d; b = q; } }
        if (b == null) return "No rival is alive"; w.Cheated = true; match.Elapsed = MathF.Max(match.Elapsed, match.Setup.Truce + 5); fights?.Heal(b.M.Id, 1); b.After(hero, sneak); return $"{b.M.Species.ToString().ToUpperInvariant()} is on its way. Resume";
    }
    string Search() { if (hunt == null) return "Only in Survival"; if (hunt.Ending != Ending.None) return "Not at this moment"; if (!hunt.Scent()) return "They are busy already"; w.Cheated = true; return "One of them has your scent. Resume"; }
    string Win() { if (story == null) return "Only in the story"; w.Cheated = true; story.Give(); return "Chapter goals met: resume to finish it"; }
}
