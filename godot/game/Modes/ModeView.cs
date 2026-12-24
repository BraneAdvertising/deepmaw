using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Deepmaw.Ui;
using Godot;

namespace Deepmaw;

/// <summary>A match of Duel, Feast or Free Play on the screen: takes the choices of the set-up, makes the match in the running World, draws the rivals and the glowing core, fills the HUD and says how it ended.
/// The rules are core/Modes; this only reads them. Main asks for it when Next is set; ui/GameLink sets Next, calls Fill and shows Result.
/// For tests: -- --play=duel|feast|free --ahead=90 (seconds played by the test pilot before the first picture) --bot (it goes on playing) --skill=0.3</summary>
public partial class ModeView : Node3D
{
    /// <summary>What the next Main shall play; null: just the island, as before.</summary>
    public static Setup Next; public static float NextHour = 17;
    public Match Match { get; private set; }
    readonly World world; readonly Pilot pilot; readonly List<KaijuView> rivals = new(); readonly List<Monster> who = new(); MeshInstance3D core, halo; OmniLight3D light; MultiMeshInstance3D crumbs; double noticeFor; int told; string notice = "", under = "";
    public ModeView() { }
    public ModeView(World w, Setup s)
    {
        world = w; Match = new Match(w, s, new Sparring());   // no ICover yet: ambushes need houses to hide behind, they come with the city
        pilot = new Pilot(Match, Main.ArgF("skill", 0.3f), s.Seed); float ahead = Main.ArgF("ahead", 0); while (w.Time < ahead && Match.Ending == Ending.None) { pilot.Step(w); w.Step(); w.Events.Clear(); }
    }
    public void Drive() => pilot.Step(world);

    public override void _Ready()
    {
        foreach (var m in world.Monsters) if (m != Match.Hero) { var v = new KaijuView(m); AddChild(v); rivals.Add(v); who.Add(m); if (v.Borrowed) Tint(v, new StandardMaterial3D { AlbedoColor = Coat(m.Species), Roughness = 0.8f, Transparency = BaseMaterial3D.TransparencyEnum.Alpha }); }
        /* made and drawn while the match loads, under the ground: nothing is compiled when the first core lies there */
        var glow = new StandardMaterial3D { AlbedoColor = new Color(0.3f, 1, 0.2f), EmissionEnabled = true, Emission = new Color(0.35f, 1, 0.25f), EmissionEnergyMultiplier = 3 }; AddChild(core = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.7f, BottomRadius = 0.7f, Height = 1.7f, RadialSegments = 16 }, MaterialOverride = glow, Position = new Vector3(0, -400, 0) });
        AddChild(halo = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.25f, BottomRadius = 0.5f, Height = 1, RadialSegments = 12, CapTop = false, CapBottom = false }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = new Vector3(0, -400, 0), MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, AlbedoColor = new Color(0.3f, 1, 0.25f, 0.22f), CullMode = BaseMaterial3D.CullModeEnum.Disabled } });
        AddChild(light = new OmniLight3D { LightColor = new Color(0.4f, 1, 0.3f), LightEnergy = 0, Position = new Vector3(0, -400, 0) });
        AddChild(crumbs = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new BoxMesh { Size = new Vector3(1.2f, 1, 1.4f), Material = new StandardMaterial3D { AlbedoColor = new Color(0.45f, 0.38f, 0.28f), Roughness = 0.9f } }, InstanceCount = 12 } }); for (int i = 0; i < 12; i++) crumbs.Multimesh.SetInstanceTransform(i, new Transform3D(Basis.FromScale(Vector3.One * 0.01f), new Vector3(0, -400, 0)));
    }

    /// <summary>A rival in borrowed skin wears its own colour, so that it can be told from the hero.</summary>
    static Color Coat(Species s) => s switch { Species.Gormaul => new Color(0.75f, 0.16f, 0.05f, 0.55f), Species.Skritch => new Color(0.55f, 0.6f, 0.05f, 0.55f), Species.Ferrox => new Color(0.55f, 0.58f, 0.65f, 0.6f), _ => new Color(0.1f, 0.3f, 0.6f, 0.4f) };
    static void Tint(Node n, Material coat) { if (n is GeometryInstance3D g) g.MaterialOverlay = coat; foreach (var c in n.GetChildren()) Tint(c, coat); }

    public void Draw(float blend, float dt)
    {
        for (int i = 0; i < rivals.Count; i++) { rivals[i].Visible = who[i].Alive; if (who[i].Alive) rivals[i].Draw(blend, dt); }
        var p = Match.Happenings?.Prize; if (p == null) { core.Position = halo.Position = light.Position = new Vector3(0, -400, 0); light.LightEnergy = 0; crumbs.Visible = false; return; }
        float y = world.Food.Y[p.Food], s = p.Size, beat = 0.75f + 0.25f * MathF.Sin(world.Time * 5); core.Position = new Vector3(p.X, y + 0.8f * s, p.Z); core.Scale = Vector3.One * s; core.Rotation = new Vector3(0.5f, 0.6f, 0); halo.Position = new Vector3(p.X, y + 12 * s, p.Z); halo.Scale = new Vector3(2 * s, 24 * s, 2 * s); light.Position = core.Position + Vector3.Up * s; light.OmniRange = 9 * s + 6; light.LightEnergy = 4 * beat;
        crumbs.Visible = true; for (int i = 0; i < 12; i++) { int f = p.Food + 1 + i; bool on = f < world.Food.Count && world.Food.Alive[f]; float q = on ? world.Food.Size[f] : 0.001f; crumbs.Multimesh.SetInstanceTransform(i, new Transform3D(new Basis(Vector3.Up, i * 1.7f).Scaled(Vector3.One * q), new Vector3(on ? world.Food.X[f] : 0, on ? world.Food.Y[f] + 0.4f * q : -400, on ? world.Food.Z[f] : 0))); }
    }

    // ---------------------------------------------------------------- from the set-up screen
    public static Setup From(MatchSetup m)
    {
        uint seed = m.Seed != 0 ? (uint)m.Seed : GD.Randi() | 1; Level level = Enum.TryParse<Level>(m.Difficulty, true, out var l) ? l : Level.Normal; var hero = Kind(m.Hero, Species.Deepmaw); Setup s;
        if (m.Mode == "duel") { var other = (Species)(((int)hero + 1 + (int)(seed % 3)) % 4); s = Setup.Duel(seed, m.Rival == null ? other : Kind(m.Rival, other), level); }
        else if (m.Mode == "feast") s = Setup.Feast(seed); else { s = Setup.Free(seed, m.Rivals, level); for (int i = 0; i < s.Rivals.Count; i++) s.Rivals[i].Species = (Species)(((int)hero + 1 + i) % 4); }
        s.Hero = hero; s.StartR = m.StartHeight / Growth.ModelHeight; s.Length = 60 * m.Minutes; NextHour = m.Mood switch { "day" => 13, "night" => 23, _ => 17.2f }; return s;
    }
    static Species Kind(string name, Species or) => Enum.TryParse<Species>(name, true, out var k) ? k : or;

    // ---------------------------------------------------------------- the words
    static string Name(int id, World w) => id >= 0 && id < w.Monsters.Count ? w.Monsters[id].Species.ToString().ToUpperInvariant() : "";
    static string Mmss(float s) { int n = Math.Max(0, (int)MathF.Ceiling(s)); return $"{n / 60}:{n % 60:00}"; }
    (string, string) Say(Notice n)
    {
        bool me = n.Who == Match.Hero.Id, at = n.Whom == Match.Hero.Id; string a = Name(n.Who, world), b = Name(n.Whom, world);
        return n.What switch
        {
            News.FightingOpen => ("Showdown", "Monsters can fight now"), News.Down => me ? ("Knocked down", "Get up and get away") : at ? ($"{a} is down", "Go for it") : ("", ""),
            News.Swallowed => me ? ($"{b} devoured", "You swallowed your rival whole") : at ? ($"{a} devoured you", "") : ($"{a} devoured {b}", ""), News.Grudge => at ? ($"{a} will remember that", "It will come back for you") : ("", ""), News.Revenge => at ? ($"{a} wants revenge", "It is coming for you") : ("", ""),
            News.Ambush => ("Ambush!", $"{a} was waiting for you"), News.CoreLies => ("Reactor core", "Eat it and grow faster"), News.CoreEaten => me ? ("Mutation", "You grow faster for a while") : ($"{a} took it", "It grows faster for a while"), News.CoreCold => ("Gone cold", "The core has stopped glowing"),
            News.Bounty => ($"Hunt {a}", "It is weak: finish it"), News.BountyPaid => ("Bounty", "Swallowed in time"), News.BountyLost => ($"{a} got away", ""), News.Dare => ("Dare", DareText(n.Whom, n.Value)), News.DareDone => ("Done", ""), News.DareLost => ("Too slow", ""), _ => ("", ""),
        };
    }
    static string DareText(int kind, float v) => (Dare)kind == Dare.Eat ? $"Eat {v:0} things in 40 seconds" : $"Grow by {100 * v:0} % in 40 seconds";

    /// <summary>Once a picture: what the HUD shall show of this match.</summary>
    public void Fill(HudState s, float dt)
    {
        var P = Match.Hero; var k = Match.Setup.Kind; s.Mode = k switch { ModeKind.Duel => "Duel", ModeKind.Feast => "Feast", _ => "Free Play" }; s.Clock = float.IsPositiveInfinity(Match.Left) ? Mmss(Match.Elapsed) : Mmss(Match.Left); s.World = Match.Devoured; s.Progress = !Match.Open && Match.Minds.Count > 0 ? $"Showdown in {Mmss(Match.Setup.Truce - Match.Elapsed)}" : $"{100 * Match.Devoured:0} % of the island eaten"; s.Health = Match.Brawl.Health(P.Id);
        for (int i = 0; i < Match.Minds.Count; i++)
        {
            var q = Match.Minds[i]; if (s.Rivals.Count <= i) s.Rivals.Add(new HudState.Rival()); var r = s.Rivals[i]; r.Species = q.M.Species.ToString().ToLowerInvariant(); r.Name = Name(q.M.Id, world); r.HeightM = Growth.ModelHeight * q.M.R; r.Health = Match.Brawl.Health(q.M.Id); r.Ratio = P.R / q.M.R; r.Dead = !q.M.Alive; r.Truce = !Match.Open; float dx = q.M.X - P.X, dz = q.M.Z - P.Z; r.Near = dx * dx + dz * dz < 400 * P.R * P.R;
        }
        while (s.Rivals.Count > Match.Minds.Count) s.Rivals.RemoveAt(s.Rivals.Count - 1);
        while (told < Match.Notices.Count) { var (a, b) = Say(Match.Notices[told++]); if (a.Length > 0) { notice = a; under = b; noticeFor = 3; } } noticeFor -= dt; s.Notice = noticeFor > 0 ? notice : ""; s.NoticeSub = noticeFor > 0 ? under : "";
        var H = Match.Happenings; s.Goals.Clear(); s.GoalsTitle = "Now"; if (H?.Prize is { } p) s.Goals.Add(new() { Text = "Eat the glowing core", Count = $"{MathF.Sqrt((p.X - P.X) * (p.X - P.X) + (p.Z - P.Z) * (p.Z - P.Z)):0} m, {Mmss(p.Left)}", Optional = true }); else if (H != null && H.Bounty >= 0) s.Goals.Add(new() { Text = $"Hunt {Name(H.Bounty, world)}", Count = Mmss(H.Left), Optional = true });
    }
    static readonly Dictionary<Goal, string> Words = new() { [Goal.SwallowRival] = "Swallow your rival", [Goal.NeverDown] = "Never be knocked down", [Goal.WinOnHard] = "Win on Hard or Brutal", [Goal.InFiveMinutes] = "Inside five minutes", [Goal.HalfTheIsland] = "Eat half the island", [Goal.FiveEvents] = "Win five events", [Goal.AllOfIt] = "Eat it all", [Goal.LastOrLargest] = "Be the last or the largest", [Goal.SwallowAll] = "Swallow every rival yourself" };
    public EndResult Result()
    {
        var g = Match; var P = g.Hero; bool won = g.Ending == Ending.Won, clock = P.Alive && g.Left <= 0; var r = new EndResult { Won = won || g.Ending == Ending.Time, Title = !P.Alive ? "Devoured" : won ? "Victory" : g.Ending == Ending.Time ? "Time up" : "Defeat", HeightM = Growth.ModelHeight * P.PeakR, Eaten = P.Eaten, Time = Mmss(g.Elapsed) };
        r.Line = !P.Alive ? "You were swallowed whole." : clock ? won ? "Time is up. You are the largest monster." : g.Minds.Count > 0 ? "Time is up. A rival is larger than you." : $"You ate {100 * g.Devoured:0} % of the island." : g.Setup.Kind == ModeKind.Feast ? "The island is eaten." : g.Setup.Kind == ModeKind.Duel ? "You swallowed your rival whole." : "Last monster standing.";
        if (g.Minds.Count > 0 || g.Setup.Kind == ModeKind.Feast) foreach (var s in Stars.Of(g)) r.More.Add((Words[s.Goal], s.Done ? "\u2605" : "\u2606")); return r;
    }
}
