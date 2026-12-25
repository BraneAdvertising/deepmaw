using System;
using Making;

namespace Deepmaw.Core.Modes;

/// <summary>The words are core/Make/Words.cs. STAND-IN here, until core/Make says it itself: which recipes slip, stick, burn, ring or give a current; and plain shapes for the few of them the library has no recipe for.</summary>
public static class FirstWords
{
    static bool there; static readonly System.Collections.Generic.HashSet<string> mine = new(StringComparer.Ordinal); static readonly (string Said, string Is)[] also = { ("campfire", "camp fire"), ("fire", "camp fire"), ("puddle", "oil"), ("oil puddle", "oil"), ("banana peel", "banana skin"), ("steak", "meat"), ("ham", "meat"), ("rock", "boulder") };
    /// <summary>What was typed, as a thing: the library's word, or one of those it does not have yet, with whatever adjectives stand before it.</summary>
    public static Phrase Understand(string text)
    {
        Fill(); string s = text.Trim().ToLowerInvariant(); foreach (var (said, name) in also) if (mine.Contains(name) && (s == said || s.EndsWith(" " + said))) { s = s[..^said.Length] + name; break; } string best = null; foreach (string m in mine) if ((s == m || s.EndsWith(" " + m)) && (best == null || m.Length > best.Length)) best = m; if (best == null) return Making.Words.Understand(text); string before = s[..^best.Length].Trim(); var f = Making.Words.Understand((before + " ball").Trim()); return f with { Recipe = best };
    }
    /// <summary>Names that begin so, while one is typing.</summary>
    public static System.Collections.Generic.IEnumerable<string> Begin(string s) { Fill(); s = s.TrimStart().ToLowerInvariant(); if (s.Length == 0) yield break; foreach (string m in mine) if (m.StartsWith(s, StringComparison.Ordinal)) yield return m; foreach (string q in Making.Words.Begin(s)) if (!mine.Contains(q)) yield return q; }
    public static void Fill()
    {
        lock (typeof(FirstWords))
        {
            if (there) return; there = true; Making.Words.Fill();
            Add("anvil", b => { b.Box("body", "steel", new V(0.6f, 0.22f, 0.26f), new V(0, 0.45f, 0)); b.Box("neck", "steel", new V(0.3f, 0.24f, 0.2f), new V(0, 0.22f, 0)); b.Box("foot", "steel", new V(0.5f, 0.1f, 0.34f), new V(0, 0.05f, 0)); });
            Add("safe", b => { b.Box("body", "steel", new V(0.8f, 1.1f, 0.75f), new V(0, 0.55f, 0), wall: 0.05f); b.Box("door", "steel", new V(0.68f, 0.95f, 0.05f), new V(0, 0.55f, 0.39f)); b.Bar("wheel", "aluminium", new V(-0.12f, 0.6f, 0.46f), new V(0.12f, 0.6f, 0.46f), 0.02f); });
            Add("piano", b => { b.Box("case", "wood", new V(1.5f, 0.95f, 0.6f), new V(0, 0.72f, 0), 0.02f, 0x1a1210, wall: 0.05f); b.Box("harp", "iron", new V(1.3f, 0.8f, 0.05f), new V(0, 0.75f, -0.1f)); b.Box("keys", "plank", new V(1.2f, 0.04f, 0.2f), new V(0, 0.72f, 0.38f), colour: 0xf2efe6); b.Box("shelf", "wood", new V(1.4f, 0.06f, 0.3f), new V(0, 0.68f, 0.4f), colour: 0x1a1210); for (int k = -1; k < 2; k += 2) b.Box("leg", "wood", new V(0.08f, 0.66f, 0.08f), new V(0.66f * k, 0.33f, 0.46f), colour: 0x1a1210); });
            Add("boulder", b => b.Turn("stone", "stone", V.Zero, new[] { (0.2f, 0f), (0.62f, 0.2f), (0.75f, 0.6f), (0.6f, 1.05f), (0.2f, 1.25f) }, 9));
            Add("banana skin", b => { for (int k = 0; k < 4; k++) { float a = k * 1.571f; b.Bar("peel", "fruit", new V(0, 0.05f, 0), new V(0.17f * MathF.Cos(a), 0.015f, 0.17f * MathF.Sin(a)), 0.022f, 0xf2cf2e); } }, new Sense { Slip = 0.8f });
            Add("soap", b => b.Box("bar", "plastic", new V(0.3f, 0.1f, 0.18f), new V(0, 0.05f, 0), 0.03f, 0xe9a6c4), new Sense { Slip = 0.9f });
            Add("oil", b => b.Turn("puddle", "plastic", V.Zero, new[] { (1.5f, 0f), (1.45f, 0.015f), (0.1f, 0.02f) }, 24, 0x0c0b0d), new Sense { Slip = 1 });
            Add("glue", b => b.Turn("puddle", "plastic", V.Zero, new[] { (1.3f, 0f), (1.2f, 0.03f), (0.1f, 0.05f) }, 24, 0xe8dfb8), new Sense { Stick = 1 });
            Add("honey", b => b.Turn("puddle", "fruit", V.Zero, new[] { (0.9f, 0f), (0.8f, 0.04f), (0.1f, 0.07f) }, 24, 0xd98a12), new Sense { Stick = 0.7f });
            Add("net", b => { for (int k = 0; k < 7; k++) { float p = -1.2f + 0.4f * k; b.Bar("rope", "cloth", new V(p, 0.03f, -1.2f), new V(p, 0.03f, 1.2f), 0.02f, 0x8c7a58); b.Bar("rope", "cloth", new V(-1.2f, 0.05f, p), new V(1.2f, 0.05f, p), 0.02f, 0x8c7a58); } }, new Sense { Stick = 0.85f });
            Add("meat", b => { b.Turn("ham", "fruit", new V(0, 0.2f, 0), new[] { (0.05f, -0.3f), (0.2f, -0.2f), (0.24f, 0.05f), (0.1f, 0.32f) }, 14, 0x9c3528, tip: 1.571f); b.Bar("bone", "stone", new V(0, 0.2f, 0.3f), new V(0, 0.2f, 0.52f), 0.035f, 0xeee6d2); });
            Add("fish", b => { b.Turn("body", "fruit", new V(0, 0.12f, 0), new[] { (0.02f, -0.42f), (0.12f, -0.1f), (0.13f, 0.1f), (0.03f, 0.42f) }, 12, 0x8fa3ad, tip: 1.571f); b.Box("tail", "fruit", new V(0.02f, 0.24f, 0.14f), new V(0, 0.12f, -0.46f), colour: 0x6f838d); });
            Add("cake", b => { b.Turn("base", "fruit", V.Zero, new[] { (0.4f, 0f), (0.4f, 0.2f) }, 24, 0xb06a3a); b.Turn("top", "fruit", new V(0, 0.2f, 0), new[] { (0.28f, 0f), (0.28f, 0.16f) }, 24, 0xf3e3ea); });
            Add("camp fire", b => { for (int k = 0; k < 5; k++) { float a = k * 1.2566f; b.Bar("log", "wood", new V(0.45f * MathF.Cos(a), 0.06f, 0.45f * MathF.Sin(a)), new V(0.04f * MathF.Cos(a), 0.5f, 0.04f * MathF.Sin(a)), 0.06f); } b.Turn("embers", "light", V.Zero, new[] { (0.3f, 0f), (0.05f, 0.14f) }, 12, 0xff6a1e); }, new Sense { Fire = 1 });
            Add("torch", b => { b.Bar("stick", "wood", V.Zero, new V(0, 0.75f, 0), 0.025f); b.Turn("head", "light", new V(0, 0.75f, 0), new[] { (0.05f, 0f), (0.07f, 0.1f), (0.02f, 0.22f) }, 10, 0xff8a2a); b.Box("foot", "wood", new V(0.3f, 0.04f, 0.3f), new V(0, 0.02f, 0)); }, new Sense { Fire = 0.5f });
            Add("battery", b => { b.Box("case", "plastic", new V(0.5f, 0.35f, 0.3f), new V(0, 0.175f, 0), colour: 0x202327); for (int k = -1; k < 2; k += 2) b.Bar("pole", "steel", new V(0.16f * k, 0.35f, 0), new V(0.16f * k, 0.42f, 0), 0.035f); }, new Sense { Current = 0.6f });
            Add("generator", b => { b.Box("engine", "steel", new V(0.9f, 0.6f, 0.55f), new V(0, 0.42f, 0), wall: 0.012f); b.Box("frame", "paint", new V(1.05f, 0.08f, 0.66f), new V(0, 0.05f, 0), colour: 0xc9331f); b.Bar("exhaust", "steel", new V(0.36f, 0.7f, 0), new V(0.36f, 0.95f, 0), 0.03f); }, new Sense { Current = 1, Loud = 0.5f });
            Add("siren", b => { b.Bar("pole", "steel", V.Zero, new V(0, 1.7f, 0), 0.04f); b.Box("foot", "concrete", new V(0.4f, 0.1f, 0.4f), new V(0, 0.05f, 0)); b.Turn("horn", "paint", new V(0, 1.7f, 0), new[] { (0.08f, 0f), (0.26f, 0.24f) }, 14, 0xd8361c); }, new Sense { Loud = 1 });
            Add("radio", b => { b.Box("case", "plastic", new V(0.44f, 0.26f, 0.14f), new V(0, 0.13f, 0), colour: 0x7a2f26); b.Bar("aerial", "steel", new V(0.18f, 0.26f, 0), new V(0.3f, 0.66f, 0), 0.006f); }, new Sense { Loud = 0.6f });
            Add("crate", b => { b.Box("box", "wood", new V(1, 1, 1), new V(0, 0.5f, 0), 0.02f, wall: 0.03f); }); Add("wall", b => b.Box("wall", "stone", new V(3, 2.2f, 0.35f), new V(0, 1.1f, 0), 0.02f, 0x9a5a44));
            Add("log", b => b.Bar("trunk", "wood", new V(-1.3f, 0.24f, 0), new V(1.3f, 0.24f, 0), 0.24f)); Add("ladder", b => { for (int k = -1; k < 2; k += 2) b.Bar("rail", "aluminium", new V(0.22f * k, 0, 0), new V(0.22f * k, 3.2f, 0), 0.03f); for (int i = 1; i < 11; i++) b.Bar("rung", "aluminium", new V(-0.22f, 0.3f * i, 0), new V(0.22f, 0.3f * i, 0), 0.015f); b.Thing.Use |= Use.Climb; });
        }
        static void Add(string name, Action<Bench> make, Sense s = default) { if (!Recipes.Knows(name)) { Recipes.Add(name, make); mine.Add(name); } Sense.Given[name] = s; }
    }
}
