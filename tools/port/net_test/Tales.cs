#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Deepmaw.Core;
using Deepmaw.Core.Progress;
using Deepmaw.Core.Story;
using Deepmaw.Net;
using StoryAct = Deepmaw.Core.Story.Act;

namespace Deepmaw.NetTest;

/// <summary>A chapter of the story played by two over a bad line, both by the test player of core/Story. late: the friend comes that many seconds after the beginning.</summary>
public static class Tales
{
    /// <summary>The rule for two: who is down beside an officer is only taken when the other one is not on its feet.</summary>
    public static void Taken(Action<bool, string, string> ok)
    {
        var set = new PartySetup { Kind = PartyKind.Story, Seed = 7, Tale = StoryStart.Of(new Profile { SeenIntro = true }, StoryMap.Find("wanted")) }.Fit(); World w = set.Build(); var g = set.Tale!.Begin(w, true); Monster a = g.Hero, b = g.Join(); while (!g.Playing) { g.Skip(); g.Frame(1 / 60f); } var P = g.Police!; Officer? near = null;
        bool free = !g.Town.Solid(b.X, b.Y + 1, b.Z); for (int i = 0; i < 90 * 60 && near == null; i++) { a.In = b.In = default; a.Health = b.Health = 1; a.Downed = b.Downed = 0; w.Step(); w.Events.Clear(); foreach (var c in P.Fleet) foreach (var o in c.Crew) if (o.Sees && P.Heat >= 2) near = o; }
        if (near == null) { ok(false, "an officer finds them", ""); return; } b.X = b.PrevX = a.X + 60; a.Downed = 2; w.Step(); bool one = P.Captured; var other = P.One(near.X, near.Z); a.Downed = b.Downed = 2; b.X = b.PrevX = a.X + 1; w.Step(); ok(free && !one && other == b && P.Captured, "the friend stands: nobody is taken, and the officers turn to the friend; both down: taken", $"{one} {P.Captured}");
    }
    static (bool there, float x, float z)[] Where(Police p) { var q = new (bool, float, float)[12]; for (int i = 0; i < 4; i++) { var c = p.Fleet[i]; q[3 * i] = (c.State != Drive.Off && c.Food >= 0, c.X, c.Z); for (int k = 0; k < 2; k++) q[3 * i + 1 + k] = (c.Crew[k].Food >= 0, c.Crew[k].X, c.Crew[k].Z); } return q; }
    public static void Run(Action<bool, string, string> ok, string chapter, uint seed, bool film, double delay = 0.15, float late = 0)
    {
        Console.WriteLine($"-- story for two, {chapter}, seed {seed}{(film ? ", with the newsreel" : "")}{(late > 0 ? $", the friend comes after {late} s" : "")}; {delay * 1000:0} to {delay * 1000 + 30:0} ms each way, 3 % lost"); var L = new BadLine { Delay = delay, Jitter = 0.03, Loss = 0.03 }; var save = new Profile { SeenIntro = !film }; Chapter c = StoryMap.Find(chapter); var set = new PartySetup { Kind = PartyKind.Story, Seed = seed, Tale = StoryStart.Of(save, c) }.Fit(); var got = PartySetup.Read(set.Write()); ok(got?.Tale != null && got.Tale.Chapter == c && Math.Abs(got.Tale.Hero.HeightM - set.Tale!.Hero.HeightM) < 1e-9, "the setup arrives", $"{set.Write().Length} bytes"); if (got == null) return;
        World hw = set.Build(), gw = got.Build(); var hs = new WorldSim(hw, true, null, set); var H = new HostSession(L.Host, hs, 2, 0, set.Write()); hs.Waiting = H.Waiting; WorldSim? gs = null; GuestSession? g = null; StoryRun A = hs.Story!; string firstList = WorldSim.ListOf(hw).ToString(); StoryRun? B = null; StoryPilot pa = new(A, 0.7f, seed); StoryPilot? pb = null; var heard = new List<string>(); var saidA = new List<string>(); var cuesA = new List<CueKind>(); var cuesB = new List<CueKind>();
        var truth = new Dictionary<int, (string scene, StoryAct act, int[] n, float x, float z, bool down)>(); var cops = new Dictionary<int, (bool there, float x, float z)[]>(); int bangsA = 0, bangsB = 0, copLooks = 0, copWrong = 0; double copOff = 0, copMost = 0; int looks = 0, wrongAct = 0, wrongScene = 0, wrongN = 0, falls = 0; double off = 0; bool closing = false; int secs = 0;
        for (int i = 0; i < 900 * 60; i++)
        {
            L.Now += 1 / 60.0; if (g == null && (late == 0 ? i == 0 : L.Now > late)) { gs = new WorldSim(gw, false, null, got); B = gs.Story!; g = new GuestSession(L.Guest(), gs, 0, 5); ok(WorldSim.ListOf(gw).ToString() == firstList, "both build the same shore", $"{gw.Food.Count} things"); } if (hs.Stage == PartyPhase.Lobby && (late > 0 ? i > 60 : hs.Seated == 2 && i > 60)) hs.Start();
            if (A.Playing) pa.Step(hw); H.Input = A.Playing ? WorldSim.Pack(A.Hero.In) : default; H.Step(); hw.Events.Clear(); hw.Breaking.Blows.Clear(); hw.Breaking.Landed.Clear(); foreach (var s in A.Spoken) saidA.Add(s.Line.Caption); A.Spoken.Clear(); foreach (var q in A.Cues) cuesA.Add(q.Kind); A.Cues.Clear();
            if (A.Police is { } pol) { bangsA += pol.Bangs.Count; cops[H.Tick] = Where(pol); }
            truth[H.Tick] = (A.Scene?.Scene.Id ?? "", A.Act, Enumerable.Range(0, A.GoalCount).Select(A.Count).ToArray(), A.Hero.X, A.Hero.Z, A.Hero.Downed > 0); if (g == null || gs == null || B == null) continue;
            pb ??= new StoryPilot(B, 0.7f, seed + 3, true); if (g.State == GuestState.Playing && B.Playing && B.Friend != null) { pb.Step(gw); g.Input = WorldSim.Pack(B.Friend.In); } else g.Input = default; g.Update(1 / 60.0); if (g.State != GuestState.Playing) continue; gs.Show(g); gw.Events.Clear(); foreach (var s in B.Spoken) heard.Add(s.Line.Caption); B.Spoken.Clear(); foreach (var q in B.Cues) cuesB.Add(q.Kind); B.Cues.Clear();
            if (gs.Stage == PartyPhase.Play && truth.TryGetValue((int)Math.Floor(g.ViewTick), out var t)) { looks++; if (t.act != B.Act && gs.Stage != PartyPhase.Over) wrongAct++; if (t.scene != (B.Scene?.Scene.Id ?? "")) wrongScene++; for (int k = 0; k < t.n.Length; k++) if (t.n[k] != B.Count(k)) wrongN++; var t2 = truth.TryGetValue((int)Math.Floor(g.ViewTick) + 1, out var t3) ? t3 : t; double part = g.ViewTick - Math.Floor(g.ViewTick); off += Math.Sqrt(Math.Pow(t.x + (t2.x - t.x) * part - B.Hero.X, 2) + Math.Pow(t.z + (t2.z - t.z) * part - B.Hero.Z, 2)); if (t.down && B.Hero.Downed > 0) falls++; }
            if (B.Police is { } pb2) { bangsB += pb2.Bangs.Count; if (gs.Stage == PartyPhase.Play && cops.TryGetValue((int)Math.Floor(g.ViewTick), out var c0)) { var c1 = Where(pb2); for (int k = 0; k < 12; k++) if (c0[k].there != c1[k].there) copWrong++; else if (c0[k].there) { copLooks++; double e = Math.Sqrt(Math.Pow(c0[k].x - c1[k].x, 2) + Math.Pow(c0[k].z - c1[k].z, 2)); copOff += e; copMost = Math.Max(copMost, e); } } }
            closing |= B.Scene?.Scene.Id == "closing"; if (hs.Stage == PartyPhase.Over && gs.Stage == PartyPhase.Over) { secs = (int)L.Now; break; }
        }
        if (g == null || gs == null || B == null) return; int ate = A.Friend?.Eaten ?? 0; ok(hs.Stage == PartyPhase.Over && hs.End == gs.End && hs.End == PartyEnd.ChapterWon && closing, "the chapter is won on both PCs, with its last scene", $"{hs.End} and {gs.End} after {secs} s, {A.Seconds:0} s of play; the hero ate {A.Hero.Eaten}, the friend {ate}; goals {string.Join(" ", Enumerable.Range(0, A.GoalCount).Select(k => A.Count(k) + "/" + B.Count(k)))}; falls {A.Shore.Falls}");
        ok(ate > 5 && A.Count(0) > A.Hero.Eaten * 0.2f, "what the friend eats counts", ""); ok(looks > 600 && wrongAct + wrongScene < looks / 100 && wrongN < looks / 50, "scenes, acts and goals change at the host's step", $"{looks} looks, {wrongAct} in another act, {wrongScene} in another scene, {wrongN} other counts"); ok(off / Math.Max(1, looks) < 0.05, "the hero walks where the host has it", $"{off / Math.Max(1, looks):0.000} m off on average");
        var after = late > 0 ? saidA.Skip(saidA.Count - heard.Count).ToList() : saidA; ok(heard.Count > 3 && heard.Except(saidA).Count() == 0 && saidA.Count - heard.Count <= (late > 0 ? 99 : 1), "the same lines are said", $"{saidA.Count} on the host, {heard.Count} on the guest" + (heard.Count == saidA.Count ? "" : ": " + string.Join(" | ", saidA.Except(heard).Take(3)))); if (late == 0) ok(cuesA.Count == cuesB.Count, "  the same cues of the films", $"{cuesA.Count} and {cuesB.Count}");
        if (A.Police != null) ok(copLooks > 200 && copOff / Math.Max(1, copLooks) < 0.4 && copWrong < copLooks / 20 + 5 && bangsA > 0 == bangsB > 0, "police and their cars stand where the host had them", $"{copLooks} looks at one of them, {copOff / Math.Max(1, copLooks):0.00} m off on average, at most {copMost:0.0}, {copWrong} there on one side only; shots {bangsA} on the host, {bangsB} on the guest; officers eaten {A.Police.Eaten} and {B.Police!.Eaten}, heat {A.Police.Heat:0.0} and {B.Police.Heat:0.0}");
        ok(gs.BeastTold > 200 && gs.BeastOff / Math.Max(1, gs.BeastTold) < 0.12, "the small animals are near where the host has them", $"{gs.BeastOff / Math.Max(1, gs.BeastTold):0.000} m off on average when told, at most {gs.BeastMost:0.0}, {gs.BeastTold} words"); ok(g.Corrections < 12 * secs / 10 + 20, "the friend's own legs answer at once", $"{g.Corrections} corrections in {secs} s, largest {g.LargestCorrection:0.00} m"); ok(gs.MealsRight > 3 && gs.MealsWrong < gs.MealsRight / 3 + 3, "  and its meals vanish at once", $"{gs.MealsRight} right, {gs.MealsWrong} given back"); ok(save.Enter.Count > 0, "the host's save has it", ""); ok(H.LargestPacket <= NetConst.MaxPacket, "  packets", $"largest {H.LargestPacket} bytes, {H.BytesOut * 8 / L.Now / 1000:0} kbit/s");
    }
}
