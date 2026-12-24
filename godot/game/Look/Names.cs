using System.Collections.Concurrent;
using Godot;

namespace Deepmaw;

/// <summary>Names for the engine, each made once: material.SetShaderParameter(Names.Of("wind"), v). A plain text makes a new StringName in every call; twenty in every picture are 70 000 objects a minute that the engine's list of live
/// objects has to hold until a collection, and when that list doubles a picture takes 5 to 12 ms longer. Use it for everything that is set in every picture.</summary>
public static class Names
{
    static readonly ConcurrentDictionary<string, StringName> all = new();
    public static StringName Of(string s) => all.TryGetValue(s, out var n) ? n : all.GetOrAdd(s, new StringName(s));
}
