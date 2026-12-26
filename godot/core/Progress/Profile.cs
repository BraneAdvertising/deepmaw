using System; using System.Collections.Generic; using System.Text.Json; using System.Text.Json.Nodes; using Deepmaw.Core.Modes;
namespace Deepmaw.Core.Progress;

/// <summary>What is remembered of one mode.</summary>
public sealed class ModeRecord
{
    public int Played, Won, Stars; public double Score;
    /// <summary>Seconds of the fastest win, 0 = none yet. Metres of the tallest the player has been.</summary>
    public double Fastest, Tallest;
    /// <summary>Every goal ever reached here, in whichever match (Stars is the best of one match).</summary>
    public readonly HashSet<Goal> Medals = new();
}
/// <summary>How the hero enters a chapter: what it was when the one before ended (web: js/story_carry.js). Levels and Counts go by the enum Power.</summary>
public sealed class Life { public double HeightM; public int[] Levels = new int[5]; public double[] Counts = new double[5]; public long Eaten; public double Seconds; public List<Species> Gone = new(); /* swallowed in the chapter before this one, and back in this one */ public List<Species> Back = new(); }
/// <summary>A place inside a chapter from which a defeat can go on: the hero as it was, what the goals had counted (ids of StoryMap), which sizes had been reached, how often it was tried from here (core/Story/StoryRun.cs makes it).</summary>
public sealed class Checkpoint { public string Chapter = "", Name = ""; public Life Hero = new(); public Dictionary<string, int> Counts = new(); public HashSet<string> Got = new(); public int Tries; }

/// <summary>
/// Everything a player has reached. Plain data and its text form; the file itself is SafeFile's business. Whatever in the text is missing or senseless is replaced by "nothing yet",
/// what this version does not know (a save of a newer one) is kept and written back.
/// </summary>
public sealed class Profile
{
    public const int Version = 1;
    public readonly Dictionary<ModeKind, ModeRecord> Modes = new();
    /// <summary>Matches decided against each kind of monster: who swallowed whom.</summary>
    public readonly int[] Beat = new int[4], LostTo = new int[4];
    public readonly HashSet<Species> Species = new() { Core.Species.Deepmaw };
    public readonly HashSet<string> Done = new(); public readonly Dictionary<string, Life> Enter = new(); public bool SeenIntro; public Level StoryLevel = Level.Normal; public Checkpoint Check;
    public Species Hero = Core.Species.Deepmaw;
    JsonObject rest = new();

    /// <summary>The nights with the maker: a game of its own beside Survival, with a record of its own.</summary>
    public readonly ModeRecord Maker = new();
    static JsonObject Text(ModeRecord r) => new() { ["played"] = r.Played, ["won"] = r.Won, ["stars"] = r.Stars, ["score"] = Fin(r.Score), ["fastest"] = Fin(r.Fastest), ["tallest"] = Fin(r.Tallest), ["medals"] = Names(r.Medals) };
    static void Read(ModeRecord r, JsonObject m) { r.Played = Int(m["played"]); r.Won = Math.Min(Int(m["won"]), r.Played); r.Stars = Math.Min(3, Int(m["stars"])); r.Score = Num(m["score"]); r.Fastest = Num(m["fastest"]); r.Tallest = Num(m["tallest"]); foreach (var g in Many<Goal>(m["medals"])) r.Medals.Add(g); }
    public ModeRecord Of(ModeKind k) { if (!Modes.TryGetValue(k, out var r)) Modes[k] = r = new(); return r; }

    // ------------------------------------------------------------------ text
    public string ToText()
    {
        var o = (JsonObject)rest.DeepClone(); o["version"] = Math.Max(Version, Int(o["version"])); o["hero"] = Hero.ToString(); o["species"] = Names(Species);
        var modes = Sub(o, "modes"); foreach (var (k, r) in Modes) modes[k.ToString()] = Text(r); if (Maker.Played > 0) modes["Maker"] = Text(Maker);
        var vs = Sub(o, "rivals"); foreach (var s in Enum.GetValues<Species>()) vs[s.ToString()] = new JsonObject { ["beat"] = Beat[(int)s], ["lost"] = LostTo[(int)s] };
        var st = Sub(o, "story"); st["seen"] = SeenIntro; st["level"] = StoryLevel.ToString(); st["done"] = Names(Done); var at = new JsonObject(); st["enter"] = at;
        foreach (var (id, l) in Enter) at[id] = Text(l);
        if (Check == null) st.Remove("check"); else { var n = new JsonObject(); foreach (var (k, v) in Check.Counts) n[k] = v; st["check"] = new JsonObject { ["chapter"] = Check.Chapter, ["name"] = Check.Name, ["tries"] = Check.Tries, ["hero"] = Text(Check.Hero), ["counts"] = n, ["got"] = Names(Check.Got) }; }
        return o.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }
    /// <summary>Is this text a whole save? A cut-off one never is: its last bracket is missing.</summary>
    public static bool Whole(string text) => Parse(text) is { } o && o["version"] is JsonValue;
    public static Profile FromText(string text)
    {
        var p = new Profile(); if (Parse(text) is not { } o) return p; p.rest = o;
        p.Hero = One(o["hero"], Core.Species.Deepmaw); foreach (var s in Many<Species>(o["species"])) p.Species.Add(s); if (!p.Species.Contains(p.Hero)) p.Hero = Core.Species.Deepmaw;
        if (o["modes"] is JsonObject modes) foreach (var k in Enum.GetValues<ModeKind>()) if (modes[k.ToString()] is JsonObject m) Read(p.Of(k), m);
        if (o["modes"] is JsonObject own_ && own_["Maker"] is JsonObject made) Read(p.Maker, made);
        if (o["rivals"] is JsonObject vs) foreach (var s in Enum.GetValues<Species>()) if (vs[s.ToString()] is JsonObject v) { p.Beat[(int)s] = Int(v["beat"]); p.LostTo[(int)s] = Int(v["lost"]); }
        if (o["story"] is JsonObject st)
        {
            p.SeenIntro = st["seen"] is JsonValue b && b.TryGetValue(out bool seen) && seen; p.StoryLevel = One(st["level"], Level.Normal); foreach (var id in Texts(st["done"])) if (StoryMap.Find(id) != null) p.Done.Add(id);
            if (st["enter"] is JsonObject at) foreach (var c in StoryMap.Chapters) if (LifeOf(at[c.Id]) is { } l) p.Enter[c.Id] = l;
            if (st["check"] is JsonObject k && k["chapter"] is JsonValue cv && cv.TryGetValue(out string ch) && StoryMap.Find(ch) is { } own && LifeOf(k["hero"]) is { } hero)
            {
                p.Check = new Checkpoint { Chapter = ch, Hero = hero, Tries = Math.Min(99, Int(k["tries"])), Name = k["name"] is JsonValue nv && nv.TryGetValue(out string name) ? name : "" };
                foreach (var g in own.Goals) if (k["counts"] is JsonObject n && Int(n[g.Id]) is > 0 and var had) p.Check.Counts[g.Id] = Math.Min(1000000, had); foreach (var g in Texts(k["got"])) if (Array.Exists(own.Goals, q => q.Id == g)) p.Check.Got.Add(g);
            }
        }
        return p;
    }

    static JsonObject Text(Life l) => new() { ["height"] = Fin(l.HeightM), ["levels"] = List(l.Levels), ["counts"] = List(l.Counts), ["eaten"] = l.Eaten, ["seconds"] = Fin(l.Seconds), ["gone"] = Names(l.Gone), ["back"] = Names(l.Back) };
    static Life LifeOf(JsonNode n)
    {
        if (n is not JsonObject l || Num(l["height"]) <= 0) return null; var e = new Life { HeightM = Num(l["height"]), Eaten = (long)Num(l["eaten"]), Seconds = Num(l["seconds"]), Gone = Many<Species>(l["gone"]), Back = Many<Species>(l["back"]) };
        for (int i = 0; i < 5; i++) { e.Levels[i] = Math.Min(3, Int(At(l["levels"], i))); e.Counts[i] = Num(At(l["counts"], i)); } return e;
    }
    static JsonObject Parse(string t) { try { return JsonNode.Parse(t, null, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, MaxDepth = 32, AllowDuplicateProperties = false }) as JsonObject; } catch (JsonException) { return null; } }
    static JsonObject Sub(JsonObject o, string k) { if (o[k] is JsonObject s) return s; var n = new JsonObject(); o[k] = n; return n; }
    static double Fin(double v) => double.IsFinite(v) ? v : 0;
    static double Num(JsonNode n) => n is JsonValue v && v.TryGetValue(out double d) && double.IsFinite(d) ? Math.Clamp(d, 0, 1e18) : 0;
    static int Int(JsonNode n) => (int)Math.Min(1e9, Num(n));
    static JsonNode At(JsonNode n, int i) => n is JsonArray a && i < a.Count ? a[i] : null;
    static JsonArray List<T>(T[] v) { var a = new JsonArray(); foreach (var x in v) a.Add(JsonValue.Create(x is double d ? Fin(d) : Convert.ToDouble(x))); return a; }
    static JsonArray Names<T>(IEnumerable<T> v) { var l = new List<string>(); foreach (var x in v) l.Add(x.ToString()); l.Sort(StringComparer.Ordinal); var a = new JsonArray(); foreach (var x in l) a.Add(JsonValue.Create(x)); return a; }
    static List<string> Texts(JsonNode n) { var l = new List<string>(); if (n is JsonArray a) foreach (var x in a) if (x is JsonValue v && v.TryGetValue(out string s)) l.Add(s); return l; }
    static List<T> Many<T>(JsonNode n) where T : struct, Enum { var l = new List<T>(); foreach (var s in Texts(n)) if (Named(s, out T v)) l.Add(v); return l; }
    static T One<T>(JsonNode n, T or) where T : struct, Enum => n is JsonValue v && v.TryGetValue(out string s) && Named(s, out T e) ? e : or;
    static bool Named<T>(string s, out T v) where T : struct, Enum => Enum.TryParse(s, out v) && Enum.IsDefined(v) && v.ToString() == s;   // "7" is no name
}
