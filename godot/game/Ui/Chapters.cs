using System;
using System.Collections.Generic;
using Godot;

namespace Deepmaw.Ui;

/// <summary>The story as the menu knows it: names of the chapters and how far the player is (user://story.cfg). The story's rules start a chapter by its id and call Done when it is won.</summary>
public static class Chapters
{
    public sealed record Chapter(string Id, int N, string Act, string Title, string Line);
    public static readonly Chapter[] All =
    {
        new("spawn", 1, "The Shallows", "Spawn", "Something new is in the water."), new("beach", 2, "The Shallows", "Beach Bully", "Up the sand, where the dogs are."),
        new("wanted", 3, "Hide", "Most Wanted", "The police are looking for you."), new("mercy", 4, "Hide", "St. Mercy", "Visiting hours are over."),
        new("cordon", 5, "The Military", "Containment", "They have drawn a line around the city."), new("fort", 6, "The Military", "Fort Calder", "Destroy the base before it destroys you."),
        new("deep", 7, "The Deep", "Into the Deep", "Their machine is bigger than you. Dive."), new("fission", 8, "The Deep", "Fission", "Kill the machine."),
        new("titans", 9, "Three Titans", "Three Titans", "The blast made two more of you."), new("isles", 10, "Three Titans", "Isles and Seas", "The world is getting smaller."), new("world", 11, "Three Titans", "Worldbreaker", "Only two of you can leave the Earth."),
        new("solar", 12, "Cosmic", "Solar Feast", "The Sun is just big enough."), new("horizon", 13, "Cosmic", "Event Horizon", "Eat everything."),
    };
    /// <summary>The demo and pictures use another file, so that they never touch the player's own.</summary>
    public static string Path = "user://story.cfg";
    static readonly HashSet<string> done = new(); static string read = ""; static string level = "Normal";
    static void Read() { if (read == Path) return; read = Path; done.Clear(); var c = new ConfigFile(); c.Load(Path); level = c.GetValue("story", "level", "Normal").AsString(); foreach (var s in c.GetValue("story", "done", "").AsString().Split(',')) if (Array.Exists(All, q => q.Id == s)) done.Add(s); }
    static void Save() { var c = new ConfigFile(); c.Load(Path); c.SetValue("story", "done", string.Join(',', done)); c.SetValue("story", "level", level); c.Save(Path); }
    public static string Level { get { Read(); return level; } set { Read(); level = value; Save(); } }
    public static bool Started { get { Read(); return done.Count > 0; } }
    public static bool IsDone(string id) { Read(); return done.Contains(id); }
    /// <summary>A chapter opens when the one before it is done; one that was won stays open.</summary>
    public static bool IsOpen(Chapter c) { Read(); return c.N == 1 || done.Contains(c.Id) || done.Contains(All[c.N - 2].Id); }
    /// <summary>The first chapter that is not done; the last one when all are.</summary>
    public static Chapter Current { get { Read(); return Array.Find(All, c => !done.Contains(c.Id)) ?? All[^1]; } }
    public static void Done(string id) { Read(); if (Array.Exists(All, q => q.Id == id) && done.Add(id)) Save(); }
    public static void Forget() { Read(); done.Clear(); Save(); }
}
