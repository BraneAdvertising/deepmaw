#nullable enable
using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Deepmaw.Core.Modes;

namespace Deepmaw.Net;

/// <summary>Do two computers work out the same? Sums over every bit of a world and of two minutes of a match that plays itself. They must be equal on every PC; the game prints them with --same, godot/test/same compares them with stored ones.</summary>
public static class SameWorld
{
    private sealed class Hash { public ulong S = 14695981039346656037; public void F(float v) => I(BitConverter.SingleToInt32Bits(v)); public void I(int v) => S = (S ^ (uint)v) * 1099511628211; }
    public static List<(string what, ulong sum)> Sums()
    {
        var all = new List<(string, ulong)>(); var w = new World(new MatchSetup { Seed = 7 }); Populate.Town(w); w.Isles = new Isles(w, true); var h = new Hash(); Island land = w.Island;
        for (int i = 0; i < 40000; i++) { float x = i % 200 * 7.3f - 730, z = i / 200 * 7.3f - 730; h.F(land.HeightAt(x, z)); } all.Add(("ground", h.S)); h = new Hash(); for (int i = 0; i < 20000; i++) h.F(w.Sea.Height(i % 141 * 11.7f - 800, i / 141 * 11.7f - 800, i * 0.013f)); all.Add(("waves", h.S));
        h = new Hash(); foreach (Building b in w.Town!.Buildings) { h.F(b.X); h.F(b.Y); h.F(b.Z); h.F(b.W); h.F(b.D); h.F(b.H); h.I(b.Shape | b.Skin << 8); } all.Add(("houses", h.S)); h = new Hash(); Food f = w.Food; for (int i = 0; i < f.Count; i++) { h.I(f.Kind[i]); h.F(f.X[i]); h.F(f.Y[i]); h.F(f.Z[i]); h.F(f.Size[i]); } all.Add(("things", h.S)); all.Add(("list for a match", WorldSim.ListOf(w)));
        Match(all); return all;
    }
    /// <summary>a duel in the town, played by the computer on both sides, big enough to break houses</summary>
    private static void Match(List<(string, ulong)> all)
    {
        var rules = Setup.Duel(7); rules.StartR = 6; var w = new World(new MatchSetup { Seed = 7, StartR = 6, Rules = rules }); Populate.Town(w); w.Match = new Match(w, rules, new Brawl(), w.Town); var pilot = new Pilot(w.Match, 0.6f, 7); var h = new Hash();
        for (int i = 1; i <= 120 * 60; i++)
        {
            pilot.Step(w); w.Step(); w.Events.Clear(); w.Breaking.Blows.Clear(); w.Breaking.Landed.Clear(); foreach (Monster m in w.Monsters) { h.F(m.X); h.F(m.Y); h.F(m.Z); h.F(m.Yaw); h.F(m.Mass); h.F(m.Health); } if (i % (40 * 60) != 0) continue;
            for (int k = 0; k < w.Food.Count; k++) { h.I(w.Food.Alive[k] ? 1 : 0); h.F(w.Food.X[k]); h.F(w.Food.Z[k]); } var ids = new List<int>(w.Breaking.Houses.Keys); ids.Sort(); foreach (int id in ids) { h.I(id); h.I(w.Breaking.Houses[id].Count); } all.Add(($"match after {i / 60} s, {ids.Count} houses hit", h.S));
        }
    }
}
