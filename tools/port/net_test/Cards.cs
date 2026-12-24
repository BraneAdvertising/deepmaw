#nullable enable
using System;
using Deepmaw.Core;
using Deepmaw.Net;

namespace Deepmaw.NetTest;

/// <summary>Names and another monster in the lobby, over a bad line; and what a rude program might send.</summary>
public static class Cards
{
    public static void Run(Action<bool, string, string> ok)
    {
        Console.WriteLine("-- names and monsters in the lobby, 150 to 180 ms each way, 3 % lost"); ok(CardText.Clean("  A[b]n\na\u202e  Maria-Luise the third") == "Abna Maria-L" && CardText.Clean(null) == "" && CardText.Clean("\U0001F600\U0001F600") == "", "a name is cleaned", $"'{CardText.Clean("  A[b]n\na\u202e  Maria-Luise the third")}'");
        var L = new BadLine { Delay = 0.15, Jitter = 0.03, Loss = 0.03 }; var set = new PartySetup { Kind = PartyKind.Duel, Seed = 7 }.Fit(); World hw = set.Build(), gw = set.Build(); var hs = new WorldSim(hw, true, (s, k) => WorldSim.Shore(hw, s, k, hw.Setup.StartR), set); var H = new HostSession(L.Host, hs, 2, 0, set.Write()); hs.Waiting = H.Waiting; H.Card(3, "Ana"); var gs = new WorldSim(gw, false, null, set); var g = new GuestSession(L.Guest(), gs, 1, 5); g.Card(1, "J\u00f6rg");
        void Go(double secs) { for (int i = 0; i < secs * 60; i++) { L.Now += 1 / 60.0; H.Step(); hw.Events.Clear(); g.Update(1 / 60.0); if (g.State == GuestState.Playing) gs.Show(g); gw.Events.Clear(); } }
        Go(3); ok(hs.Names[1] == "J\u00f6rg" && gs.Names[0] == "Ana" && gs.NameOf(g.Actor) == "J\u00f6rg", "both names on both PCs", $"{string.Join(",", hs.Names)} and {string.Join(",", gs.Names)}"); ok(gw.Monsters[0].Species == Species.Skritch && hw.Monsters[1].Species == Species.Ferrox, "the monsters they came with", "");
        g.Card(2, "J\u00f6rg"); H.Card(1, "Ana"); Go(2); ok(hw.Monsters[1].Species == Species.Gormaul && gw.Monsters[1].Species == Species.Gormaul && gs.Roster[1].Species == Species.Gormaul && gw.Monsters[0].Species == Species.Ferrox && gs.Brawl[0].Style == hs.Brawl[0].Style && gs.Brawl[1].Style == hs.Brawl[1].Style, "another monster in the lobby, on both PCs, with its way of fighting", $"{gw.Monsters[0].Species} {gw.Monsters[1].Species}");
        hs.Start(); Go(4); int before = g.Corrections; g.Input = new PlayerInput { MoveX = 100 }; H.Input = new PlayerInput { MoveZ = 100 }; Go(4); ok(hs.Stage == PartyPhase.Play && gs.Stage == PartyPhase.Play && g.Corrections - before < 6, "the own body is guessed right as the new monster", $"{g.Corrections - before} corrections in 4 s"); g.Card(0, "J\u00f6rg"); H.Card(200, "x"); Go(1); ok(hw.Monsters[1].Species == Species.Gormaul && hw.Monsters[0].Species == Species.Ferrox, "not in the middle of a match", "");
    }
}
