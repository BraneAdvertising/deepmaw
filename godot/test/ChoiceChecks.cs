using System; using System.Linq; using Deepmaw.Core; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes; using Deepmaw.Net; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>The page before a match: every value of every option reaches the rules, the save, the guests of a room, and the match itself.</summary>
static class ChoiceChecks
{
    static bool Same(float a, float b) => a == b || MathF.Abs(a - b) < 1e-4f;
    static Match Begin(MatchSetup m, out World w) { w = new World(m); Populate.Town(w); w.Isles = new Isles(w, m.Rules.Far); return w.Match = new Match(w, m.Rules, new Brawl(), w.Town); }
    static Match Free(Action<Choices> pick, out World w) { var c = new Choices(ModeKind.Free); pick(c); return Begin(c.Make(5), out w); }
    static void Go(World w, float secs) { for (int i = 0; i < secs * 60; i++) { w.Step(); w.Events.Clear(); } }
    public static void Run()
    {
        foreach (var mode in Enum.GetValues<ModeKind>())
        {
            string bad = ""; int n = 0; foreach (var o in new Choices(mode).Options)
            {
                var plain = new Choices(mode); float usual = plain[o.Id]; if (!float.IsNaN(usual) && !o.Of.Any(q => Same(q.Value, usual))) bad += $"{o.Id}: the usual {usual} is not in the list; ";
                for (int i = 0; i < o.Of.Length; i++)
                {
                    float v = o.Of[i].Value; var c = new Choices(mode) { Hero = Species.Ferrox }; if (o.Rival >= 0 && mode != ModeKind.Duel) c["rivals"] = mode == ModeKind.Free ? 3 : 4; c[o.Id] = v; n++; var m = c.Make(9); bool chance = o.Id.EndsWith(".kind") && v < 0, first = o.Id == "stage" && v == 0;
                    if (!chance && !Same(o.Get(m), v)) bad += $"{o.Id} {o.Of[i].Text}: {o.Get(m)}; "; var d = new Choices(mode); d.Read(c.Text); if (!o.Room && (d.Text != c.Text || d.Hero != c.Hero || !Same(d[o.Id], v))) bad += $"{o.Id}: kept wrongly; "; if (o.At(v) != i) bad += $"{o.Id}: place {i}; ";
                }
            }
            Check($"choices: every value in {mode} reaches the rules and the save", bad == "" && n > 20, bad == "" ? $"{n} values" : bad);
        }
        {   // the second way to play Survival
            string bad = ""; int n = 0; foreach (var o in new Choices(ModeKind.Survival, null, true).Options) for (int i = 0; i < o.Of.Length; i++) { float v = o.Of[i].Value; var c = new Choices(ModeKind.Survival, null, true); c["rivals"] = 3; c[o.Id] = v; n++; var m = c.Make(5); if (!m.Rules.Makes || m.Rules.Kind != ModeKind.Survival || v != Choices.Anyone && !Same(o.Get(m), v)) bad += $"{o.Id} {o.Of[i].Text}: {o.Get(m)}; "; var d = new Choices(ModeKind.Survival, null, true); d.Read(c.Text); if (d.Text != c.Text) bad += $"{o.Id}: not kept; "; }
            var usual = new Choices(ModeKind.Survival, null, true).Make(9).Rules; Check("choices: every value of the maker reaches the rules and the save", bad == "" && n > 20 && usual.Rivals.Count == 1 && !new Choices(ModeKind.Survival).Make(9).Rules.Makes, bad == "" ? $"{n} values" : bad);
        }
        {
            string bad = ""; int n = 0; foreach (var kind in new[] { PartyKind.Duel, PartyKind.Feast, PartyKind.Free, PartyKind.Last, PartyKind.Survive }) { var probe = new PartySetup { Kind = kind }; foreach (var o in new Choices(probe.Mode).Options) if (o.Online) foreach (var (v, text) in o.Of) { if (kind == PartyKind.Last && o.Id == "far" || v < 0 && o.Id.EndsWith(".kind")) continue; n++; var p = new PartySetup { Kind = kind, Rivals = 3, Players = 3, More = new Choices(probe.Mode) }.Fit(); p.More[o.Id] = v; var q = PartySetup.Read(p.Write()); float got = o.Get(new MatchSetup { Rules = q.Rules() }); if (!Same(got, v)) bad += $"{kind} {o.Id} {text}: {got}; "; var a = p.Rules(); var b = q.Rules(); for (int i = 0; i < a.Rivals.Count; i++) if (a.Rivals[i].Species != b.Rivals[i].Species) bad += $"{kind} {o.Id}: another rival at the guest's; "; } }
            Check("choices: what the host of a room chooses is what a guest builds", bad == "" && n > 100, bad == "" ? $"{n} values" : bad); var none = PartySetup.Read(new PartySetup { Kind = PartyKind.Free, Rivals = 2 }.Write()); Check("choices: a room without the page is as it was", none.More == null && none.Rules().Growth == 1, "plain");
        }
        {
            var g = Free(c => { c["rivals"] = 3; c["size"] = 5; c["claws"] = 2; c["r0.kind"] = (float)Species.Skritch; c["r1.kind"] = (float)Species.Skritch; c["r0.size"] = 2; c["r1.size"] = 0.5f; c["r0.speed"] = 1.5f; c["r1.speed"] = 0.5f; c["r2.claws"] = 3; c["r0.level"] = 3; c["truce"] = Choices.Never; c["army"] = 0; c["sharks"] = 0; c["events"] = 0; c["reach"] = 0; }, out var w); var r = g.Minds.Select(q => q.M).ToArray(); float usual = Skill.Of(Level.Normal).Speed;
            Check("choices in the match: how many, who, how big, how fast, what powers", r.Length == 3 && r[0].Species == Species.Skritch && r[1].Species == Species.Skritch && r[2].Species is Species.Gormaul or Species.Ferrox && Same(g.Hero.R, 5) && Same(r[0].R, 10) && Same(r[1].R, 2.5f) && Same(r[0].SpeedMul, 1.5f * Skill.Of(Level.Brutal).Speed) && Same(r[1].SpeedMul, 0.5f * usual) && r[2].Powers.Level(Power.Ray) == 3 && g.Hero.Powers.Level(Power.Dash) == 2 && r[1].Powers.Level(Power.Ray) == 0, string.Join(", ", r.Select(q => $"{q.Species} {q.R} speed {q.SpeedMul:0.00} dash {q.Powers.Level(Power.Dash)} ray {q.Powers.Level(Power.Ray)}")) + $", hero {g.Hero.R} dash {g.Hero.Powers.Level(Power.Dash)}");
            Go(w, 5); Check("choices in the match: no fighting, no army, no hunters, no events, one island", !g.Open && !g.Brawl.Open && g.Army == null && g.Hunters == null && g.Happenings == null && !w.Isles.Open, $"open {g.Open}"); var u = Free(_ => { }, out _); Check("choices in the match: the usual rules have all of it", u.Army != null && u.Hunters != null && u.Happenings != null && u.Minds.Count == 2 && Same(u.Hero.R, 1.1f), $"{u.Minds.Count} rivals, R {u.Hero.R}");
        }
        {
            float Fed(float k, bool rival) { var g = Free(c => { c["events"] = 0; c["catchup"] = 0; c["rivals"] = 1; c["growth"] = k; c["r0.growth"] = k; }, out var w); Go(w, 1); var m = rival ? g.Minds[0].M : g.Hero; m.Stomach = 0; float m0 = m.Mass; for (int i = 0; i < 60; i++) { m.Gain(0.002f * m0); w.Step(); w.Events.Clear(); } return (m.Mass - m0 + m.Stomach) / m0; }
            float a = Fed(1, false), b = Fed(0.25f, false), c4 = Fed(4, false), d = Fed(1, true), e = Fed(0.25f, true); Check("choices in the match: growth, one's own and a rival's", b < 0.4f * a && c4 > 1.5f * a && e < 0.4f * d, $"hero {b:0.000} {a:0.000} {c4:0.000}, rival {e:0.000} {d:0.000}");
            float Helped(float on) { var g = Free(c => { c["catchup"] = on; c["rivals"] = 1; }, out var w); g.Minds[0].M.Mass *= 0.2f; g.Minds[0].M.R = Growth.RadiusOf(g.Minds[0].M.Mass); Go(w, 1); return g.Minds[0].M.GrowthMul; } float off = Helped(0), help = Helped(1); Check("choices in the match: a rival left behind hurries only when that is wanted", help > 1.2f * off, $"{help:0.00} and {off:0.00}");
        }
        {   /* the island and its city: the rules themselves, and a match that can be played on each */
            string bad = "", told = ""; float usual = 0; int people = 0, houses = 0; foreach (var (land, dense) in new[] { (1f, 1f), (0.75f, 0.7f), (1.2f, 1.25f), (0.75f, 1.25f), (1.2f, 0.7f) }) for (uint seed = 5; seed < 8; seed++)
                {
                    var c = new Choices(ModeKind.Free) { Seed = seed }; c["land"] = land; c["dense"] = dense; c["rivals"] = 3; var g = Begin(c.Make(1), out var w); float r = w.Island.R0; int n = w.Crowd.People, h = w.Town.Buildings.Count; if (land == 1) { usual = r; people = n; houses = h; } var near = new int[64]; int food = w.Food.Near(g.Hero.X, g.Hero.Z, 60, near, 0.03f); Go(w, 10); told += seed == 5 ? $"{land} {dense}: R0 {r:0}, {n} people, {w.Crowd.Cars} cars, {h} houses, food at the start {food}; " : "";
                    if (land < 1 && !(r < 0.82f * usual && h < houses) || land > 1 && !(r > 1.14f * usual && h > houses) || dense < 1 && n > 0.8f * people * MathF.Pow(r / usual, 2) || dense > 1 && land > 1 && n < 1.2f * people || food < 12 || !w.Monsters.All(m => m.Alive && float.IsFinite(m.X + m.R)) || g.Hero.X * g.Hero.X + g.Hero.Z * g.Hero.Z < 0.3f * r * r) bad += $"{land} {dense} seed {seed}: R0 {r}, {n} people, {h} houses, food {food}, hero at {g.Hero.X:0},{g.Hero.Z:0}; ";
                }
            Check("choices in the match: a small and a large island, few and many people", bad == "", bad + told);
        }
        {
            var g = Free(c => { c["reach"] = 1; c["rivals"] = 1; }, out var w); g.Hero.R = g.Hero.PeakR = 0.98f * Ladder.Stages[3].To; g.Hero.Mass = Growth.MassOf(g.Hero.R); Go(w, 1); bool on = g.Ending == Ending.None && !w.Isles.Skies.Out; g.Hero.R = 1.01f * Ladder.Stages[3].To; g.Hero.Mass = Growth.MassOf(g.Hero.R); Go(w, 1); bool won = g.Ending == Ending.Won && g.Finale == null && !w.Isles.Skies.Out; var old = new Choices(ModeKind.Free); old.Read("hero=0;far=0"); var two = new Choices(ModeKind.Free); two.Read("hero=0;far=1");
            Check("choices in the match: all of the Earth and no farther", on && won && old["reach"] == 0 && two["reach"] == 2, $"goes on {on}, won {won}; an old choice is understood: {old["reach"]} {two["reach"]}");
        }
        foreach (int stage in new[] { 1, 2, 3, 4, 5 })
        {
            var g = Free(c => { c["stage"] = stage; c["size"] = 0.4f; c["reach"] = 0; c["rivals"] = 3; }, out var w); var all = w.Monsters; float r = g.Hero.R; int at = Ladder.StageOf(r); Go(w, 20); float near = float.MaxValue; foreach (var a in all) foreach (var b in all) if (a.Id < b.Id && a.Alive && b.Alive) near = MathF.Min(near, MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z)) / r);
            Check($"choices in the match: it begins in {Ladder.Stages[stage].Name}", at == stage && g.Hero.Alive && g.Ending == Ending.None && g.Finale == null && all.All(q => float.IsFinite(q.X + q.Y + q.Z + q.R)) && near > 1 && w.Isles.Skies.Out == stage >= 4, $"R {r:G4}, after 20 s {g.Hero.R:G4}, {Growth.ModelHeight * r:G3} m, nearest two {near:0.0} R apart, {g.Ending}");
        }
    }
}
