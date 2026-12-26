#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Deepmaw.Net;
using Making;

namespace Deepmaw.NetTest;

/// <summary>A thing that was made smaller or larger (Body.Grow) is as large on every PC: lying free, in somebody's hands, riding on another thing, and the pieces it falls into.</summary>
public static class Sizes
{
    public static void Run(Action<bool, string, string> ok, double delay = 0.15, double loss = 0.03)
    {
        const int n = 3; Console.WriteLine($"-- things made smaller and larger, three PCs; {delay * 1000:0} to {delay * 1000 + 30:0} ms each way, {loss * 100:0} % lost"); var L = new BadLine { Delay = delay, Jitter = 0.03, Loss = loss }; var set = new PartySetup { Kind = PartyKind.Make, Players = n, Rivals = 1, Length = 300, Seed = 7 }.Fit(); var got = PartySetup.Read(set.Write())!; World hw = set.Build(); var hs = new WorldSim(hw, true, null, set); var H = new HostSession(L.Host, hs, n, 0, set.Write()); hs.Waiting = H.Waiting; H.Card(WorldSim.MakerCard, "Ana");
        var S = new WorldSim[n]; var G = new GuestSession?[n]; var card = new bool[n]; S[0] = hs; for (int i = 1; i < n; i++) { S[i] = new WorldSim(got.Build(), false, null, got); G[i] = new GuestSession(L.Guest(), S[i], WorldSim.MakerCard, (ulong)i + 5); }
        bool press = false; int start = -1, small = -1, large = -1, held = -1, rides = -1, broken = -1; string bad = "", rows = "", inHand = "never";
        void Look(string when, params int[] ids) { foreach (int id in ids) { var a = hs.Craft!.Things.Find(id); if (a == null) { bad += $" {when}: gone on the host;"; continue; } rows += $"{when} {a.Size:0.00}  "; for (int s = 1; s < n; s++) { var b = S[s].Craft!.Things.Find(id); if (b == null) bad += $" {when}: missing on PC {s};"; else if (MathF.Abs(b.Size - a.Size) > 0.01f || (b.Half - a.Half).Length > 0.02f * a.Half.Length || MathF.Abs(b.Weight - a.Weight) > 0.08f * a.Weight) bad += $" {when}: {b.Size:0.000} on PC {s}, {a.Size:0.000} on the host;"; } } }
        for (int i = 0; i < 60 * 40; i++)
        {
            L.Now += 1 / 60.0; for (int s = 1; s < n; s++) if (G[s]!.State == GuestState.Playing && !card[s]) { card[s] = true; G[s]!.Card(WorldSim.MakerCard, "P" + s); } if (hs.Stage == PartyPhase.Lobby && hs.Seated == n && i > 150) hs.Start(); if (hs.Stage == PartyPhase.Play && start < 0) start = i; int t = start < 0 ? -1 : i - start; var k = hs.Craft!; if (t >= 0) foreach (var q in k.Moods) { q.Hunter.M.X = 900; q.Hunter.M.Z = 900; q.Hunter.State = Hunt.Feed; }
            if (t >= 0) { var p = hs.Foot!.People[0]; int Put(string word, float side, float ahead) { k.Charges(p, 100); var r = k.Make(p, word, p.X + side, p.Y, p.Z + ahead, 0, out var m); if (r != Refused.None) { bad += $" {word}: {r};"; return -1; } return m.Body.Id; } press = false; Body It(int id) => k.Things.Find(id)!;
                if (t == 30) small = Put("chair", 4, 4); if (t == 60) large = Put("crate", -4, 4); if (t == 90) held = Put("ball", 1, 0.6f); if (t == 120) { rides = Put("chair", 4, -4); } if (bad != "") break;
                if (t == 200) { It(small).Grow(0.5f); It(large).Grow(1.6f); } if (t == 420) Look("lying", small, large);
                if (t is >= 420 and < 600 && k.Doings.Holding(0) == null && t % 40 == 0) { var b = It(held); b.At = new V(p.X + 0.8f, p.Y + 0.4f, p.Z); b.Speed = V.Zero; press = true; } if (t == 640) { inHand = k.Doings.Holding(0)?.On.Id == held ? "yes" : "no"; It(held).Grow(0.7f); } if (t is > 640 and < 760) It(held).Grow(0.9985f); if (t == 900) Look("in the hands", held);
                if (t == 910) { var b = It(rides); k.Sits(rides, large, new V(0, It(large).Thing.Size.Y, 0), 0, -1); b.Grow(0.6f); } if (t == 1100) Look("on another thing", rides);
                if (t == 1110) { var b = It(small); broken = k.Things.All.Max(b => b.Id) + 1; k.Things.Strike(b, b.At, 1e5f, V.Zero); } if (t == 1300) { var bits = k.Things.All.Where(b => b.Id >= broken && b.Piece).Select(b => b.Id).ToArray(); if (bits.Length < 2) bad += $" {bits.Length} pieces;"; if (k.Things.All.Any(b => b.Id >= broken && b.Piece && MathF.Abs(b.Size - 0.5f) > 0.01f)) bad += " the pieces are of another size than the thing was;"; Look("a piece", bits); break; } }
            for (int s = 0; s < n; s++) { if (s == 0) { H.Input = press ? new PlayerInput { Buttons = WorldSim.Sweep } : default; H.Step(); hw.Events.Clear(); continue; } G[s]!.Input = default; G[s]!.Update(1 / 60.0); if (G[s]!.State != GuestState.Playing) continue; S[s].Show(G[s]!); S[s].World.Events.Clear(); }
        }
        ok(bad == "" && inHand == "yes" && rows.Contains("piece"), "what was made smaller or larger is as large on every PC", $"{rows}{bad} in the hands: {inHand}"); ok(G.Skip(1).All(g => g!.Misread == 0), "every snapshot is read to its very end", string.Join(" ", G.Skip(1).Select(g => g!.Misread)));
    }
}
