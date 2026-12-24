using System; using System.IO; using System.Numerics; using Deepmaw.Core; using Deepmaw.Core.Body; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>A body as large as the sky: its picture stays a number too (32 bits hold 3e38, a square of a square of its size does not fit).</summary>
static class HugeChecks
{
    public static void Run()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory); while (!Directory.Exists(Path.Combine(d.FullName, "assets/kaiju"))) d = d.Parent;
        foreach (float r in new[] { 2e6f, 2e8f, 6e8f, 5e9f })
        {
            var u = Setup.Free(3, 3); u.StartR = r; u.Truce = 0; var w = new World(new MatchSetup { Seed = 3, Rules = u }); Scatter.Fill(w); w.Isles = new Isles(w, true); var b = new Brawl(); var g = w.Match = new Match(w, u, b); var p = new Pilot(g, 0.6f, 3); var mv = new Mover[w.Monsters.Count]; string wrong = "";
            for (int i = 0; i < mv.Length; i++) { var sp = w.Monsters[i].Species; mv[i] = new Mover(BodyChecks.Load($"{d.FullName}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f3.glb", sp), sp) { Sea = (x, z) => w.Sea.Height(x, z, w.Time) }; }
            for (int t = 0; t < 900 && wrong == ""; t++)
            {
                p.Step(w); w.Step(); w.Events.Clear(); for (int i = 0; i < mv.Length; i++)
                {
                    var m = w.Monsters[i]; if (!m.Alive) continue; var v = mv[i]; v.Update(m, new WorldGround(w.Island, w, m), m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt, b[m.Id]); var q = v.Root; var h = v.Pose.Hips; float turn = 0; foreach (var k in v.Pose.Turn) turn += k.X + k.Y + k.Z + k.W;
                    if (!float.IsFinite(q.X + q.Y + q.Z + v.Yaw) || !float.IsFinite(h.X + h.Y + h.Z) || !float.IsFinite(turn)) { wrong = $"step {t} {m.Species}: root {q}, hips {h}, turns {turn}, yaw {v.Yaw}, body {m.X} {m.Y} {m.Z}, air {m.Air}, depth {m.Depth}"; break; }
                }
            }
            Check($"huge: at R {r:0} every body has a place and a pose", wrong == "", wrong);
        }
    }
}
