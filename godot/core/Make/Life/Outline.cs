using System;
using System.Collections.Generic;

namespace Making.Life;

/// <summary>Builds a living thing from its card. A card draws a body as slices of its outline in metres (one says how another animal looks by "like" and a few proportions), says which bone carries what, and what each part is there for. The lines are read by a dozen verbs, the same for every body plan:
/// chain (slices over a row of bones), fix (slices, stiff), spike (a tapering line: ear, horn, claw, beak), ball, box, nub (a rounded nose), legs, stalk (a leg along a line), eyes, mouth (the line of the lips), bridge (of the nose), and rows of small things: teeth, crest, feathers, toes, knobs, ruff (a mane all round), claws, web (a pair of wings of skin between fingers), feathered (a tail of single feathers), arms (soft ones, in a ring), rope (a snake).</summary>
public sealed class Outline
{
    readonly Card c; readonly Bench b; Body o; readonly Dictionary<string, int> bone = new(); readonly Dictionary<string, Flesh> flesh = new(); readonly Dictionary<string, uint> tints = new(); readonly Dictionary<string, char> place = new();
    // proportions beside the outline as it is drawn; 1: as drawn
    float shift, back, tall = 1; /* the neck, the head and the tail begin here */ V neck0, head0, tail0, eye0, snout; bool shaped; (float Long, float Deep, float Wide) trunk = (1, 1, 1); (float Long, float Thick, float Tilt) neck = (1, 1, 0); (float Big, float Snout, float Tilt, float Wide) head = (1, 1, 0, 1); (float Long, float Thick) legs = (1, 1), tail = (1, 1); float droop; float foot = 1;
    Outline(Card c, Bench b) { this.c = c; this.b = b; }
    /// <summary>The words under "built by" that this class answers to, and how each of them goes.</summary>
    public static readonly (string Name, Way Way)[] Plans = { ("four-legged", Way.Walk), ("two-legged", Way.Walk), ("bird", Way.Fly), ("fish-shaped", Way.Swim), ("snake", Way.Slither), ("sprawling", Way.Sprawl), ("many legs", Way.Sprawl) };
    public static Beast Make(Card c, Bench b, float size = 1) { var o = new Outline(c, b); return o.Build(size); }

    static readonly char[] gap = { ' ' };
    static Role Roles(string s, Role or) { if (s == "") return or; Role r = 0; foreach (string q in s.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)) r |= Enum.Parse<Role>(q.Replace(" ", ""), true); return r; }
    uint Tint(string s) => tints.TryGetValue(s, out uint t) ? t : uint.Parse(s, System.Globalization.NumberStyles.HexNumber);
    uint? Colour(in Fields f) => f.Has("colour") ? Tint(f.Text("colour")) : null;
    Coat Skin(string key, Coat old) { var f = c.Fields(key); uint T(string n, uint or) => f.Has(n) ? Tint(f.Text(n)) : or; return old with { Back = T("back", old.Back), Second = T("second", old.Second), Belly = T("belly", old.Belly), Ends = T("ends", old.Ends), Pattern = f.Has("pattern") ? Enum.Parse<Pattern>(f.Text("pattern"), true) : old.Pattern, Size = f.Number("size", old.Size), Share = f.Number("share", old.Share), Hair = f.Number("hair", old.Hair) }; }
    /// <summary>Another skin of the same animal, dressed as the wish asks.</summary>
    Coat? Other(in Fields f) { if (!f.Has("coat")) return null; string k = "coat." + f.Text("coat"); var q = Skin(k, raw); q = q.Dress(b.Wish, length, wide); return q with { Size = q.Size * o.K, Share = o.Coat.Pattern == q.Pattern && (b.Wish?.Pattern != null || !c.Fields(k).Has("share")) ? o.Coat.Share : q.Share }; }
    Coat raw; float length = 1, raise; int least;

    Beast Build(float size)
    {
        string plan = c.Builder; Way way = Way.Walk; foreach (var p in Plans) if (p.Name == plan) way = p.Way; int coats = 0; while (c.Has("coat." + (coats + 1))) coats++; string which = "coat." + (b.Dice.Of(coats) + 1); var skin = c.Fields(which); foreach (string n in new[] { "back", "second", "belly", "ends", "mane", "mane2" }) if (skin.Has(n)) tints[n] = skin.Colour(n, 0);
        var coat = Skin(which, default) with { Seed = b.Thing.Seed }; float vary = c.Number("vary", 0.06f); o = new Body(b, c.Name, c.Text("made of", "fur"), coat, way); o.K = b.Dice.Range(1 - vary, 1 + vary) * size; o.Fat = b.Dice.Range(0.95f, 1.06f); Shape(); o.K *= tall * c.Number("scale", 1); o.Up = c.Number("rests", 0); length = Long();
        raw = coat; least = b.Wish?.Pattern != null ? 28 : 0; coat = coat.Dress(b.Wish, length, wide); if (b.Wish?.Stuff is { } gold) o.Beast.Lighter = Stuffs.Of(c.Text("made of", "fur")).Density / Stuffs.Of(gold).Density; b.Thing.Main = coat.Back; if (b.Wish is { Wheels: true }) o.Up += raise = 0.09f * length; o.Coat = coat with { Size = coat.Size * o.K, Share = coat.Pattern == Pattern.Furrows ? coat.Share * o.K : coat.Share }; var e = o.Beast; var g = c.Fields("gait"); e.Runs = g.Text("runs", "yes") == "yes"; e.Sideways = g.Text("tail", "") == "sideways"; e.Pace = g.Number("pace", e.Pace); e.Nod = g.Number("nod", e.Nod); e.Waddle = g.Number("waddle", e.Waddle); e.Wave = g.Number("wave", e.Wave); e.Flex = g.Number("flex", e.Flex); e.Lift = g.Number("lift", e.Lift); e.FoldMost = g.Number("fold", e.FoldMost);
        o.One = c.Fields("skin").First == "one" && b.Wish?.Stuff == null; foreach (string key in c.Keys) { if (key is "is a" or "built by" or "made of" or "marks" or "words" or "size" or "does" or "job" or "skin") continue; var f = c.Fields(key); switch (f.First) { case "chain": Chain(key, f); break; case "fix": Fix(key, f); break; case "spike": Spike(key, f); break; case "ball": Ball(key, f); break; case "box": Box(key, f); break; case "nub": Nub(key, f); break; case "legs": Legs(key, f); break; case "stalk": Stalk(key, f); break; case "eyes": Eyes(f); break; case "mouth": Mouth(f); break; case "bridge": Bridge(f); break; case "teeth": Teeth(f); break; case "crest": Crest(f); break; case "feathers": Feathers(f); break; case "toes": Toes(f); break; case "knobs": Knobs(f); break; case "ruff": Ruff(f); break; case "web": Web(f); break; case "arms": Arms(key, f); break; case "claws": Claws(f); break; case "fingers": Fingers(f); break; case "feathered": Feathered(f); break; case "rope": Rope(key, f); break; } }
        if (c.Has("nods")) { var l = c.Text("nods").Split(',', StringSplitOptions.TrimEntries); e.Rows.Add(new Row { Name = "neck", Bones = Array.ConvertAll(l, q => bone[q]), Role = Role.Neck }); } e.Length = c.Number("long", 0) * o.K; e.Span = c.Number("span", 0) * o.K; int root = bone[c.Text("root", "chest")]; e.Hen = c.Text("flies", "yes") == "no"; if (e.Way == Way.Fly) { var q = Slices(c.Fields("body"), 1); V up = q[^2].Middle - q[1].Middle; e.Lean = MathF.Atan2(up.Y, up.Z); float w = 0; foreach (var r in q) w = MathF.Max(w, r.Wide); e.Flank = (0.92f * w - c.Fields("wing").Numbers("slices")[0]) * o.K; } if ((b.Wish is { Wings: true } || c.Has("wings")) && e.Span == 0) Wings(root); if (b.Wish is { Angry: true }) Anger(); var done = o.Done(root); if (raise > 0) { o.Board(root, half, wide, raise, c.Number("rests", 0)); done.Middle = 0; } if (o.One) { for (int i = 0; i < b.Thing.Parts.Count; i++) if (b.Thing.Parts[i].Name == "nose") o.Noses.Add(i); var worn = c.Fields("skin"); Anatomy.Clothe(o, worn, flesh.GetValueOrDefault("head"), bone.GetValueOrDefault("head", -1), c.Text("made of", "fur")); Shag.Lay(o, flesh.GetValueOrDefault("head"), bone.GetValueOrDefault("head", -1), c.Text("made of", "fur"), worn.Number("shag", 1), worn.Number("ape", 0) > 0); } return done;
    }

    // ---- proportions: "legs.long: 0.8" and the like move the drawn outline
    void Shape()
    {
        float N(string k) => c.Number(k, 1); trunk = (N("trunk.long"), N("trunk.deep"), N("trunk.wide")); neck = (N("neck.long"), N("neck.thick"), -c.Number("neck.tilt", 0) * MathF.PI / 180); head = (N("head.big"), N("head.snout"), -c.Number("head.tilt", 0) * MathF.PI / 180, N("head.wide")); legs = (N("legs.long"), N("legs.thick")); tail = (N("tail.long"), N("tail.thick")); foot = N("foot.big"); droop = -c.Number("tail.tilt", 0) * MathF.PI / 180; if (b.Wish is { Features: not null } q0) { /* "long legs", "a big head": the card's own proportions, turned further */ legs.Long *= Math.Clamp(q0.Of("legs", true), 0.5f, 2); neck.Long *= Math.Clamp(q0.Of("neck", true), 0.5f, 2.2f); tail = (tail.Long * Math.Clamp(q0.Of("tail", true), 0.4f, 2.5f), tail.Thick * Math.Clamp(q0.Of("tail"), 0.6f, 1.6f)); head.Big *= Math.Clamp(q0.Of("head"), 0.6f, 1.9f); foot *= Math.Clamp(q0.Of("feet"), 0.6f, 2.2f); }
        shaped = trunk != (1, 1, 1) || neck != (1, 1, 0) || head != (1, 1, 0, 1) || legs != (1, 1) || tail != (1, 1) || foot != 1 || droop != 0; var body = c.Fields("body"); if (!c.Has("body") || body.First != "chain" || body.Text("view", "side") != "side") return; var r = Slices(body, 1); Form(r, body); back = -1e9f; int from = (int)body.Number("neck", r.Length); foreach (var q in r) back = MathF.Max(back, q.A.Y); if (from < r.Length) { back = -1e9f; for (int i = 0; i <= from; i++) back = MathF.Max(back, r[i].A.Y); neck0 = r[from].Middle; }
        if (c.Has("neck") && c.Fields("neck").First == "chain") neck0 = Slices(c.Fields("neck"), 1)[0].Middle;
        float hip = 0; int n = 0; float foreZ = 0; foreach (string k in new[] { "fore", "hind" }) if (c.Has(k)) { var f = c.Fields(k); if (f.First != "legs") continue; var s = f.Numbers("slices"); hip += s[0]; n++; if (k == "fore") foreZ = (s[1] + s[2]) / 2; } if (n > 0) shift = (legs.Long - 1) * hip / n;
        if (c.Has("head") && c.Fields("head").Has("slices")) { var s = Slices(c.Fields("head"), 1); head0 = s[0].Middle; int eye = c.Has("eyes") ? Math.Clamp((int)MathF.Round(c.Fields("eyes").Numbers("at")[0]), 0, s.Length - 2) : s.Length / 2; eye0 = s[eye].Middle; snout = (s[^1].Middle - eye0).Unit; } if (c.Has("tail") && c.Fields("tail").Has("slices")) tail0 = Slices(c.Fields("tail"), 1)[0].Middle;
        if (c.Has("tall")) { float top = 0, near = 1e9f; for (int i = 0; i <= Math.Min(from, r.Length - 1); i++) { float d = MathF.Abs(r[i].A.Z - foreZ); if (d < near) { near = d; top = Trunk(r[i].A).Y; } } tall = c.Number("tall", 1) / top; }
    }
    /// <summary>Flesh on the bones, as shares of the depth of the chest: form.withers (the back over the shoulders), form.breast (the keel of the chest, down and forward), form.tuck (the belly drawn up before the hips). Of a leg: form.haunch, form.shoulder (thicker above the knee), form.hock (knee forward, heel back, a share of the height of the hip).</summary>
    void Form(Ring[] r, in Fields f)
    {
        float up = c.Number("form.withers", 0), keel = c.Number("form.breast", 0), tuck = c.Number("form.tuck", 0); if (up == 0 && keel == 0 && tuck == 0 || !c.Has("fore") || !c.Has("hind")) return; var a = c.Fields("fore").Numbers("slices"); var h = c.Fields("hind").Numbers("slices"); float fz = (a[1] + a[2]) / 2, hz = (h[1] + h[2]) / 2, l = fz - hz, d = 0; int n = Math.Min(r.Length - 1, (int)f.Number("neck", r.Length)); for (int i = 0; i <= n; i++) d = MathF.Max(d, r[i].A.Y - r[i].B.Y);
        float Hill(float z, float at, float w) { float q = (z - at) / (w * l); return MathF.Exp(-q * q); }
        for (int i = 0; i <= n; i++) { float z = r[i].Middle.Z, last = i == n ? 0.5f : 1, k = Hill(z, fz + 0.08f * l, 0.3f) * last, t = Hill(z, hz + 0.3f * l, 0.27f), b0 = Hill(z, fz + 0.3f * l, 0.22f) * last; r[i] = r[i] with { A = r[i].A + new V(0, up * d * Hill(z, fz, 0.26f) * last, 0), B = r[i].B + new V(0, d * (tuck * t - keel * k), 0.8f * keel * d * b0), Wide = r[i].Wide * (1 + 0.5f * keel * k - 0.6f * tuck * t) }; }
    }
    V Trunk(V p) => new(p.X * trunk.Wide, back + (p.Y - back) * trunk.Deep + shift, p.Z * trunk.Long);
    static V Tip(V p, float a) { if (a == 0) return p; float s = MathF.Sin(a), k = MathF.Cos(a); return new(p.X, p.Y * k + p.Z * s, p.Z * k - p.Y * s); }
    V Neck(V p) => Trunk(neck0) + Tip((p - neck0) * neck.Long, neck.Tilt);
    V Head(V p) { V d = p - head0; float t = V.Dot(p - eye0, snout); if (t > 0) d += snout * (t * (head.Snout - 1)); d = d * new V(head.Wide, 1, 1) * head.Big; return Neck(head0) + Tip(d, head.Tilt); }
    V Tail(V p) => Trunk(tail0) + Tip((p - tail0) * tail.Long, -droop);
    /// <summary>A place of the drawing, moved with the part of the body it belongs to: t trunk, n neck, h head, s tail.</summary>
    V Moved(V p, char where) => !shaped ? p : where switch { 'n' => Neck(p), 'h' => Head(p), 's' => Tail(p), 't' => Trunk(p), _ => p };
    Ring Moved(in Ring r, char where)
    {
        if (!shaped || where == '-') return r; if (where is 't' or 'h') return r with { A = Moved(r.A, where), B = Moved(r.B, where), Wide = r.Wide * (where == 't' ? trunk.Wide : head.Big * head.Wide) }; V m = r.Middle, to = Moved(m, where), half = (r.A - r.B) * 0.5f; float k = where == 'n' ? neck.Thick : tail.Thick; half = Tip(half, where == 'n' ? neck.Tilt : -droop) * k; return r with { A = to + half, B = to - half, Wide = r.Wide * k };
    }
    char Where(in Fields f, string on) => f.Has("in") ? f.Text("in")[0] : on != null && (place.TryGetValue(on, out char p) || place.TryGetValue("left " + on, out p)) ? p : 't';

    // ---- slices
    /// <summary>side: z, y above, z, y below, half width. flat: y, front, back, half width (one who stands upright). above: x, front, back, half thickness, y (wings). free: both ends as x, y, z, then half width.</summary>
    Ring[] Slices(in Fields f, float s)
    {
        var n = f.Numbers("slices"); string view = f.Text("view", "side"); float low = f.Number("low", view == "above" ? 0.7f : 0.5f), x0 = f.Number("x", 0) * s, droop = f.Number("droop", 0); int k = view == "flat" ? 4 : view == "free" ? 7 : 5; var r = new Ring[n.Length / k]; if (n.Length % k != 0) throw new FormatException($"{c.Name}: {n.Length} numbers do not make slices of {k}");
        for (int i = 0; i < r.Length; i++) { int j = i * k; r[i] = view switch { "flat" => new(new V(x0, n[j], n[j + 1]), new V(x0, n[j], n[j + 2]), n[j + 3], low), "above" => new(new V(n[j] * s, n[j + 4], n[j + 1]), new V(n[j] * s, n[j + 4] - droop, n[j + 2]), n[j + 3], low), "free" => new(new V(n[j] * s, n[j + 1], n[j + 2]), new V(n[j + 3] * s, n[j + 4], n[j + 5]), n[j + 6], low), _ => new(new V(x0, n[j + 1], n[j]), new V(x0, n[j + 3], n[j + 2]), n[j + 4], low) }; } return r;
    }
    Ring[] Real(Ring[] r, in Fields f) { bool stout = f.Has("stout") || f.Text("view", "side") == "side"; for (int i = 0; i < r.Length; i++) r[i] = new(o.P(r[i].A.X, r[i].A.Y, r[i].A.Z), o.P(r[i].B.X, r[i].B.Y, r[i].B.Z), stout ? r[i].Wide * o.K * o.Fat : r[i].Wide * o.K, r[i].Low); return r; }
    V Side(in Fields f, float s) { if (f.Has("across")) { var n = f.Numbers("across"); return new V(n[0] * s, n[1], n[2]).Unit; } return f.Text("view", "side") == "above" ? V.Up : V.Right; }
    IEnumerable<(string Name, float S)> Sides(string name, Fields f) { if (!f.Has("pair")) yield return (name, 1); else { yield return ("left " + name, 1); yield return ("right " + name, -1); } }
    int On(in Fields f, float s = 1) { string q = f.Text("on"); return q == "" ? -1 : bone.TryGetValue(q, out int i) ? i : bone[(s > 0 ? "left " : "right ") + q]; }
    V At(float[] n, int i, float s, char where) => Moved(new V(n[i * 3] * s, n[i * 3 + 1], n[i * 3 + 2]), where); V Real(V p) => o.P(p.X, p.Y, p.Z);

    void Chain(string key, Fields f)
    {
        if (key == "wing") f = Winged(f);
        foreach (var (name, s) in Sides(key, f))
        {
            string on = f.Text("on", null); char where = key == "body" ? 't' : key == "head" ? 'h' : key == "tail" ? 's' : key == "neck" ? 'n' : Where(f, on); var r = Slices(f, s); if (key == "body") Form(r, f); int neckFrom = key == "body" ? (int)f.Number("neck", r.Length) : r.Length; for (int i = 0; i < r.Length; i++) r[i] = Moved(r[i], i > neckFrom ? 'n' : where); Real(r, f); var cuts = Array.ConvertAll(f.Numbers("cuts"), q => (int)q); var ends = f.Numbers("ends"); string[] names = f.Has("names") ? f.List("names") : null; var role = Roles(f.Text("role"), Role.Carries);
            var (sk, bones) = o.Chain(name, r, Side(f, s), cuts, On(f, s), (int)f.Number("root", 0), role, ends.Length > 0 ? ends[0] : 0, ends.Length > 1 ? ends[1] : 0, Math.Max((int)f.Number("sides", 16), key == "body" ? least : 0), Math.Max((int)f.Number("fine", 3), key == "body" && least > 0 ? 6 : 0), f.Text("of", null), Other(f), f.Number("bend", 1), Colour(f), names);
            if (f.Has("bumps")) { var u = f.Numbers("bumps"); sk.Bumps = (u[0] * o.K, u[1] * o.K); } flesh[name] = sk; bone[name] = bones[(int)f.Number("root", 0)]; for (int i = 0; i < bones.Length; i++) { string n = names != null ? names[i] : bones.Length == 1 ? name : name + " " + (i + 1); bone[n] = bones[i]; place[n] = i > 0 && cuts[i - 1] >= neckFrom ? 'n' : where; } if (f.Has("soft")) o.Beast.Soft[bones[0]] = f.Number("soft", 0) * o.K; var e = o.Beast; if (f.Has("own")) /* thinner than the net is fine */ foreach (int i in bones) e.Own.Add(i); if (f.Has("lone")) e.Rows.RemoveAt(e.Rows.Count - 1);
            if (f.Has("tail")) { int n = (int)f.Number("tail", 0); for (int i = 0; i < n; i++) e.Roles[bones[i]] = Role.Swings | Role.CutsWater; if (f.Has("first")) e.Roles[bones[(int)f.Number("root", 0)]] = Roles(f.Text("first"), 0); if (f.Has("split")) { var row = e.Rows[^1]; int m = (int)f.Number("split", 0); row.Bones = bones[n..m]; var t = bones[..n]; Array.Reverse(t); e.Rows.Add(new Row { Name = "tail", Bones = t, Role = Role.Swings }); } }
        }
    }
    void Fix(string key, Fields f) { foreach (var (name, s) in Sides(key, f)) { string on = f.Text("on"); char w = Where(f, on); var r = Slices(f, s); for (int i = 0; i < r.Length; i++) r[i] = Moved(r[i], w); Real(r, f); var role = Roles(f.Text("role"), Role.None); uint? tint = Colour(f); int i1 = o.Fix(f.Text("name", name), f.Text("of", c.Text("made of", "fur")), new Flesh(r, Side(f, s), (int)f.Number("sides", 8), (int)f.Number("fine", 2)) { Coat = tint == null ? Other(f) ?? o.Coat : null }.Piece(0, r.Length - 1), On(f, s), Real(At(f.Numbers("at"), 0, s, w)), role, tint); Note(name, i1, w, role, s, key); } }
    void Note(string name, int i, char w, Role role, float s, string key) { bone[name] = i; place[name] = w; if (role == Role.Hears) o.Beast.Rows.Add(new Row { Name = key, Bones = new[] { i }, Role = role, Side = s }); }
    void Spike(string key, Fields f)
    {
        float more = c.Number(key + ".long", 1), thick = c.Number(key + ".thick", 1); foreach (var (name, s) in Sides(key, f)) { string on = f.Text("on"); char w = Where(f, on); var n = f.Numbers("line"); var p = new V[n.Length / 3]; for (int i = 0; i < p.Length; i++) p[i] = At(n, i, s, w); if (more != 1) for (int i = 1; i < p.Length; i++) p[i] = p[0] + (p[i] - p[0]) * more; for (int i = 0; i < p.Length; i++) p[i] = Real(p[i]); var r = f.Numbers("r"); float k = thick * (shaped && w == 'h' ? head.Big : 1) * o.K; var role = Roles(f.Text("role"), Role.None); int at = o.Spike(f.Text("name", name), f.Text("of", c.Text("made of", "fur")), On(f, s), p, r[0] * k, r[1] * k, role, Colour(f), f.Number("flat", 1), most: f.Has("most") ? f.Number("most", 0) * k : -1); Note(name, at, w, role, s, key); }
    }
    int Round(string name, int on, V at, float r, uint? colour, string of, Role role) { var ball = new (float, float)[7]; for (int i = 0; i < 7; i++) ball[i] = (i is 0 or 6 ? 0 : r * MathF.Sin(i * MathF.PI / 6), -r * MathF.Cos(i * MathF.PI / 6)); int k = o.Fix(name, of, new Turned(ball, 10), on, at, role, colour ?? o.Coat.Back); b.Thing.Parts[k].Pose = Pose.To(at); return k; }
    void Ball(string key, Fields f) { foreach (var (name, s) in Sides(key, f)) { char w = Where(f, f.Text("on")); var n = f.Numbers("at"); for (int i = 0; i < n.Length / 3; i++) Round(f.Text("name", name), On(f, s), Real(At(n, i, s, w)), f.Number("r", 0.01f) * o.K * (w == 'h' ? head.Big : 1), Colour(f), f.Text("of", c.Text("made of", "fur")), Roles(f.Text("role"), Role.None)); } }
    void Box(string key, Fields f) { var n = f.Numbers("size"); V at = Real(At(f.Numbers("at"), 0, 1, Where(f, f.Text("on")))); int i = o.Fix(f.Text("name", key), f.Text("of", "hide"), new Box(new V(n[0], n[1], n[2]) * (o.K * head.Big), 0.001f), On(f), at, Roles(f.Text("role"), Role.None), Colour(f)); b.Thing.Parts[i].Pose = Pose.To(at); }
    /// <summary>A rounded lump, broad above and narrow below: the nose of a cat. size: half its width, height and depth.</summary>
    void Nub(string key, Fields f) { var n = f.Numbers("size"); float k = o.K * head.Big; V at = Real(At(f.Numbers("at"), 0, 1, Where(f, f.Text("on")))); Ring E(float z, float q) => new(at + new V(0, n[1] * q, z * n[2]) * k, at + new V(0, -n[1] * q, z * n[2] - 0.25f * n[1]) * k, n[0] * q * k, 0.75f); o.Fix(f.Text("name", key), f.Text("of", "hide"), new Flesh(new[] { E(-1, 0.55f), E(-0.2f, 0.98f), E(0.45f, 0.86f), E(0.9f, 0.35f) }, V.Right, 10, 2).Piece(0, 3), On(f), at, Roles(f.Text("role"), Role.None), Colour(f)); }
    void Eyes(Fields f) { var n = f.Numbers("at"); o.Eyes(flesh[f.Text("skin", f.Text("on"))], On(f), n[0], n[1], f.Number("r", 0.01f) * o.K * head.Big, f.Has("colour") ? Tint(f.Text("colour")) : 0x120d0a, f.Number("deep", 0.35f), f.Number("lid", c.Text("made of", "fur") is "fur" or "wool" or "feather" or "hide" ? 1 : 0)); }
    /// <summary>The line between the lips, from the corner on one side round the snout to the other: from, to: slice and turn from the top.</summary>
    void Mouth(Fields f) { var sk = flesh[f.Text("on")]; var a = f.Numbers("from"); var e = f.Numbers("to"); float r = f.Number("r", 0.002f) * o.K * head.Big, end = MathF.Min(e[0], sk.Rings.Length - 1.001f); foreach (float s in new[] { 1f, -1f }) { var p = new V[6]; for (int i = 0; i < 6; i++) { float t = i / 4f; p[i] = i == 5 ? sk.At(end, MathF.PI * s) : sk.At(a[0] + (end - a[0]) * t, s * (a[1] + (e[1] - a[1]) * t - 0.10f * MathF.Sin(MathF.PI * t))); } if (o.One) o.Lips.Add((p, r)); else o.Spike("lips", "hide", On(f), p, r, 0.8f * r, Role.None, f.Has("colour") ? Tint(f.Text("colour")) : 0x1c1210, sides: 5); } }
    /// <summary>The bridge of the nose: a ridge on the head from between the eyes to the nose.</summary>
    void Bridge(Fields f) { var sk = flesh[f.Text("on")]; float a = f.Number("from", 1), e = MathF.Min(f.Number("to", 3), sk.Rings.Length - 1.001f), k = o.K * head.Big; var w = f.Numbers("r"); var g = new (V, float, float, float)[5]; for (int i = 0; i < 5; i++) { float t = i / 4f, at = a + (e - a) * t, r = (w[0] + (w[1] - w[0]) * t) * k, thin = i == 0 ? 0.3f : 1; g[i] = (sk.At(at, 0), f.Number("high", 0.004f) * k * thin, r, r * thin); } o.Fix("bridge", c.Text("made of", "fur"), new Flesh(Body.Tube(V.Up, g), V.Right, 10, 2) { Coat = Other(c.Fields(f.Text("on"))) ?? o.Coat }.Piece(0, 4), On(f), g[0].Item1, Role.Covers); }

    /// <summary>So many pairs of legs more than it has.</summary>
    int Extra { get { if (b.Wish?.Features != null && c.Has("fore") && c.Has("hind")) foreach (var q in b.Wish.Features) if (q.Part is "legs" or "feet" && q.Count > 4) return Math.Clamp(q.Count / 2 - 2, 0, Limits.Parts / 2 - 2); return 0; } }
    void Legs(string key, Fields f)
    {
        var n = f.Numbers("slices"); var j = f.Numbers("joints"); var at = new (int, float)[4]; for (int i = 0; i < 4; i++) at[i] = ((int)j[i * 2], j[i * 2 + 1]); var hoof = f.Text("hoof").Split(gap, StringSplitOptions.RemoveEmptyEntries); float meat = c.Number(key == "hind" ? "form.haunch" : "form.shoulder", 0), hock = key == "hind" ? c.Number("form.hock", 0) * n[0] : 0; if (meat != 0 || hock != 0)
        {
            int knee = at[1].Item1, heel = at[2].Item1; for (int i = 0; i < n.Length / 5; i++) { int q = i * 5; float m = i > knee ? 0 : i == 0 || i == knee ? 0.6f : 1, half = (n[q + 1] - n[q + 2]) / 2 * (1 + meat * m), mid = (n[q + 1] + n[q + 2]) / 2 + (i == knee ? 0.5f * hock : i > knee && i < heel ? -0.45f * hock : i >= heel ? -hock : 0); n[q + 1] = mid + half; n[q + 2] = mid - half; n[q + 3] *= 1 + 0.8f * meat * m; }
        }
        if (shaped)
        {
            float hipZ = (n[1] + n[2]) / 2, up = (n[0] + shift) / n[0], ankle = n[at[3].Item1 * 5]; for (int i = 0; i < n.Length; i += 5) { float m = (n[i + 1] + n[i + 2]) / 2, t = legs.Thick * (n[i] < ankle ? foot : 1); n[i + 1] = m + (n[i + 1] - m) * t + hipZ * (trunk.Long - 1); n[i + 2] = m + (n[i + 2] - m) * t + hipZ * (trunk.Long - 1); n[i] *= up; n[i + 3] *= t; n[i + 4] *= trunk.Wide; }
        }
        int more = Extra; if (more > 0 && key == "hind" && c.Has("fore"))
        {   /* "a dog with twelve legs": more pairs between the hind ones and the fore ones, each a real leg that walks in its turn */
            var g = c.Fields("fore"); var s = g.Numbers("slices"); float z0 = (n[1] + n[2]) / 2, z1 = (s[1] + s[2]) / 2 * trunk.Long; for (int i = 1; i <= more; i++) { float t = i / (more + 1f); var l = (float[])n.Clone(); for (int k = 0; k < l.Length; k += 5) { l[k + 1] += (z1 - z0) * t; l[k + 2] += (z1 - z0) * t; l[k + 4] *= 0.94f; } o.Legs("middle " + i, On(t < 0.5f ? f : g), l, at, f.Number("fold", 1), i, (f.Number("off", 0) + 0.37f * i) % 1, f.Number("ends", 1), (int)f.Number("sides", 12), hoof.Length > 0 ? Tint(hoof[0]) : null, hoof.Length > 0 ? (int)Card.Number(hoof[1]) : 0, Other(f)); }
        }
        o.Legs(f.Text("name", key), On(f), n, at, f.Number("fold", 1), (int)f.Number("rank", 0) + (key == "fore" ? more : 0), f.Number("off", 0), f.Number("ends", 1), (int)f.Number("sides", 12), hoof.Length > 0 ? Tint(hoof[0]) : null, hoof.Length > 0 ? (int)Card.Number(hoof[1]) : 0, Other(f));
        if (f.Has("shank")) for (int i = o.Beast.Legs.Count - 2; i < o.Beast.Legs.Count; i++) for (int k = 2; k < 4; k++) b.Thing.Parts[o.Beast.Legs[i].Bones[k]].Colour = Tint(f.Text("shank"));
    }
    void Stalk(string key, Fields f) { foreach (float s in new[] { 1f, -1f }) { var n = f.Numbers("line"); var p = new V[5]; for (int i = 0; i < 5; i++) p[i] = Real(At(n, i, s, '-')); var t = f.Numbers("thick"); float k = f.Number("stout", 1) * o.K; var th = new (int, float, float)[t.Length / 3]; for (int i = 0; i < th.Length; i++) th[i] = ((int)t[i * 3], t[i * 3 + 1], t[i * 3 + 2] * k * legs.Thick); o.Stalk((s > 0 ? "left " : "right ") + f.Text("name", key), On(f, s), p, th, (int)f.Number("rank", 0), s, (f.Number("off", 0) + (s > 0 ? 0.5f : 0)) % 1, f.Number("ends", 1), (int)f.Number("sides", 8)); } }

    // ---- what an adjective adds
    float half = 1, wide = 0.3f;
    /// <summary>Metres of the drawn body, and how much room it takes on the ground.</summary>
    float Long()
    {
        if (c.Has("back") && c.Fields("back").First == "rope") { float l = c.Fields("back").Number("long", 1); half = l * 0.52f; wide = l * 0.08f; return l; } var f = c.Fields("body"); if (!c.Has("body")) return 1; float lo = 1e9f, hi = -1e9f, up = -1e9f, w = 0; foreach (var r in Slices(f, 1)) { lo = MathF.Min(lo, MathF.Min(r.A.Z, r.B.Z)); hi = MathF.Max(hi, MathF.Max(r.A.Z, r.B.Z)); up = MathF.Max(up, r.A.Y); w = MathF.Max(w, r.Wide); }
        half = MathF.Max(0.5f * (hi - lo), 0.25f * up) * trunk.Long; wide = MathF.Max(1.15f * w * trunk.Wide, 0.3f * half); return MathF.Max(hi - lo, up * 0.6f);
    }
    /// <summary>The wings of a great bird, as large as this body asks for, at the shoulders.</summary>
    void Wings(int on)
    {
        var bird = Cards.Find("eagle"); if (bird == null) return; var f = bird.Fields("wing"); var body = c.Has("body") ? c.Fields("body") : c.Fields("back"); float z = 0, y = 0.1f, w = 0.05f, k = (o.Beast.Way is Way.Walk ? 1.15f : 0.62f) * length * Math.Clamp(b.Wish?.Of("wings") ?? 1, 0.4f, 1.8f); if (body.First == "chain") { var r = Slices(body, 1); int root = (int)body.Number("root", 0); var cuts = body.Numbers("cuts"); int i = root < cuts.Length ? (int)cuts[root] - 1 : r.Length - 1; i = Math.Clamp(i, 1, r.Length - 1); if (body.Text("view", "side") == "flat") { y = r[^3].A.Y; z = r[^3].B.Z * 0.6f; w = r[^3].Wide * 0.6f; } else { V t = Trunk(r[i].Mid(0.8f)); z = t.Z; y = t.Y; w = 0.6f * r[i].Wide * trunk.Wide; } } else { z = 0.2f * length; y = body.Number("thick", 0.04f); w = 0.3f * y; }
        if (c.Text("root") == "trunk" || body.First == "rope") on = bone.TryGetValue("chest", out int q) ? q : body.First == "rope" ? bone["back 17"] : on; var n = f.Numbers("slices"); var fe = bird.Fields("feathers"); var l = fe.Numbers("long"); var at = fe.Numbers("at"); float k1 = k / 0.75f; for (float s = 1; s >= -1; s -= 2)
        {
            var r = new Ring[n.Length / 5]; for (int i = 0; i < r.Length; i++) { float x = (w + (n[i * 5] - 0.05f) * k1) * s, h = y + (n[i * 5 + 4] - 0.475f) * k1; r[i] = new(o.P(x, h, z + n[i * 5 + 1] * k1), o.P(x, h - 0.01f * k1, z + n[i * 5 + 2] * k1), n[i * 5 + 3] * k1 * o.K, 0.72f); }
            var (_, bones) = o.Chain(s > 0 ? "left wing" : "right wing", r, V.Up, new[] { 2, 4 }, on, role: Role.CutsAir, sides: 12, soft: 0.8f, of: "feather", coat: o.Coat with { Pattern = Pattern.Plain, Back = Coat.Blend(o.Coat.Back, 0xf0eadc, 0.55f), Belly = Coat.Blend(o.Coat.Back, 0xf0eadc, 0.35f), Ends = Coat.Blend(o.Coat.Back, 0xf0eadc, 0.55f), Hair = 0.006f * k1 * o.K }); Fan(bones[2], s, new V(w + (at[0] - 0.05f) * k1, y + (at[1] - 0.475f) * k1, z + at[2] * k1), at[3] * k1, 7, 0.1f, 1.05f, l[0] * k1, l[1] * k1, l[2] * k1, k1, 0.02f * k1, Coat.Blend(o.Coat.Back, 0xf0eadc, 0.75f));
        }
        o.Beast.Span = 2 * (w + 1.0f * k1) * o.K;
    }
    /// <summary>Brows drawn down over red eyes.</summary>
    void Anger()
    {
        var p = b.Thing.Parts; for (int i = p.Count - 1, n = p.Count, k = 0; k < n; k++, i--) if (o.Beast.Roles[i] == Role.Sees) { p[i].Colour = 0xd01c10; p[i].Glow = 0.5f; V at = p[i].Pose.At; float r = p[i].Half.X, s = at.X >= 0 ? 1 : -1; if (MathF.Abs(at.X) < 0.3f * r) continue; V a = at + new V(-0.9f * r * s, 0.55f * r, 1.2f * r), e = at + new V(0.75f * r * s, 1.9f * r, -0.5f * r); o.Spike("brow", p[p[i].Parent].Stuff.Name, p[i].Parent, new[] { a, V.Mix(a, e, 0.5f) + new V(0.15f * r * s, 0.1f * r, 0), e }, 0.55f * r, 0.35f * r, Role.Covers, Coat.Shade(o.Coat.Back, 0.4f)); }
        o.Beast.Angry = true;
    }

    // ---- rows of small things
    /// <summary>Along both edges of a jaw: from (z, half width) to (z, half width), so many on each side, from the height of the gum to the tip.</summary>
    void Teeth(Fields f) { var e = f.Numbers("edge"); int n = (int)f.Number("count", 7); float z0 = e[0], step = f.Number("step", 0.08f), gum = f.Number("gum", 0), tip = f.Number("tip", 0), mid = f.Number("mid", 0), r = f.Number("r", 0.01f); int on = On(f); for (int s = 1; s >= -1; s -= 2) for (int i = 0; i < n; i++) { float z = z0 + i * step, x = e[1]; for (int k = 2; k + 1 < e.Length; k += 2) if (z >= e[k - 2]) x = e[k - 1] + (e[k + 1] - e[k - 1]) * (z - e[k - 2]) / (e[k] - e[k - 2]); x *= s; V P(float a, float y, float zz) => Real(Moved(new V(a, y, zz), 'h')); o.Spike("tooth", "horn", on, new[] { P(x * 0.85f, gum, z), P(x * 1.04f, mid, z), P(x * 1.02f, tip, z + 0.004f) }, r * o.K, 0.2f * r * o.K, Role.Bites, f.Has("colour") ? Tint(f.Text("colour")) : 0xe2dcc4); } }
    /// <summary>Plates or spines along the back: from z to z, one row behind "single", two before it.</summary>
    void Crest(Fields f)
    {
        string on = f.Text("on"); var sk = flesh[on]; var body = Slices(c.Fields(on), 1); var cuts = c.Fields(on).Numbers("cuts"); var names = c.Fields(on).List("names"); int n = (int)f.Number("count", 10); float z0 = f.Number("from", 0), step = f.Number("step", 0.1f), single = f.Number("single", 1e9f), r = f.Number("r", 0.03f); var high = f.Numbers("high"); for (int s = 1; s >= -1; s -= 2) for (int i = 0; i < n; i++)
        {
            float z = z0 + i * step; if (z < single && s < 0) continue; float at = 0; for (int k = 0; k + 1 < body.Length; k++) if (z >= body[k].A.Z) at = k + (z - body[k].A.Z) / (body[k + 1].A.Z - body[k].A.Z); int piece = 0; while (piece < cuts.Length && at >= cuts[piece]) piece++; float hi = (z < high[2] ? high[0] : high[1]) * o.K; V p = sk.At(at, z < single ? 0 : s * f.Number("apart", 0.32f)); o.Spike("crest", o.Beast.Thing.Parts[0].Stuff.Name, bone[names[piece]], new[] { p - new V(0, 0.6f * r * o.K, 0), p + new V(0, 0.5f * hi, -0.3f * r * o.K), p + new V(0, hi, -0.7f * r * o.K) }, r * o.K, 0.1f * r * o.K, Role.Covers, f.Has("colour") ? Tint(f.Text("colour")) : o.Coat.Second, 1);
        }
    }
    /// <summary>The fingers of a wing: long narrow slices that fan out from its tip.</summary>
    void Feathers(Fields f)
    {
        var l = f.Numbers("long"); var root = f.Numbers("at"); float wl = c.Number("wing.long", 1), ww = c.Number("wing.wide", 1), x0 = c.Has("wing") ? c.Fields("wing").Numbers("slices")[0] : 0; root[0] = x0 + (root[0] - x0) * wl; root[2] *= ww; root[3] *= ww; for (int i = 0; i < 3; i++) l[i] *= wl; foreach (float s in new[] { 1f, -1f }) Fan(On(f, s), s, new V(root[0], root[1], root[2]), root[3], (int)f.Number("count", 7), f.Number("fan", 0.1f), f.Number("spread", 1.05f), l[0], l[1], l[2], f.Number("wide", 1), 0.02f, Tint(f.Text("colour")));
    }
    void Fan(int on, float s, V root, float deep, int n, float fan, float spread, float l0, float l1, float l2, float k, float draw, uint tint)
    {
        for (int i = 0; i < n; i++) { float a = i / (n - 1f), turn = fan + a * spread, len = l0 - l1 * a * a - (i == 0 ? l2 : 0); V from = o.P((root.X - draw * a) * s, root.Y, root.Z - deep * a), d = new V(MathF.Cos(turn) * s, 0, -MathF.Sin(turn) + (i == 0 ? 0.1f : 0)), w = new V(d.Z * s, 0, -d.X * s); w = V.Dot(w, V.Ahead) < 0 ? -w : w; Ring Q(float u, float half, float th) => new(from + d * (u * len * o.K) + w * (half * o.K), from + d * (u * len * o.K) - w * (half * o.K), th * k * o.K); o.Fix("feather", "feather", new Flesh(new[] { Q(-0.12f, 0.022f * k, 0.006f), Q(0.35f, 0.031f * k, 0.004f), Q(0.75f, 0.026f * k, 0.003f), Q(0.95f, 0.015f * k, 0.002f), Q(1, 0.003f * k, 0.001f) }, V.Up, 6, 1).Piece(0, 4), on, from, Role.CutsAir, tint); }
    }
    /// <summary>Three toes before and one behind, each with a claw.</summary>
    void Toes(Fields f)
    {
        float fore = f.Number("long", 0.07f), aft = f.Number("back", 0.045f), r = f.Number("r", 0.009f), claw = f.Number("claw", 0.0055f); uint tint = Tint(f.Text("colour")); foreach (var l in o.Beast.Legs) { int on = l.Bones[3]; for (int i = 0; i < 4; i++) { float a = i == 3 ? MathF.PI : (i - 1) * 0.5f, n = i == 3 ? aft : fore; V q = l.At[4] + o.P(0, 0.012f, 0), d = new(MathF.Sin(a), 0, MathF.Cos(a)); o.Spike("toe", "horn", on, new[] { q, q + d * (n * 0.6f * o.K) + o.P(0, 0.002f, 0), q + d * (n * o.K) + o.P(0, -0.004f, 0) }, r * o.K, 0.006f * o.K, Role.StandsOn | Role.Grips, tint); if (claw > 0) o.Spike("talon", "horn", on, new[] { q + d * (n * 0.92f * o.K), q + d * ((n + 0.018f) * o.K) + o.P(0, 0.002f, 0), q + d * ((n + 0.030f) * o.K) + o.P(0, -0.011f, 0) }, claw * o.K, 0.0008f * o.K, Role.Stabs, 0x15120f); } }
    }
    /// <summary>A wing longer or broader than it is drawn.</summary>
    Fields Winged(Fields f) { float wl = c.Number("wing.long", 1), ww = c.Number("wing.wide", 1); if (wl == 1 && ww == 1) return f; var n = f.Numbers("slices"); float x0 = n[0]; for (int i = 0; i < n.Length; i += 5) { n[i] = x0 + (n[i] - x0) * wl; n[i + 1] *= ww; n[i + 2] *= ww; } return f.With("slices", string.Join(' ', Array.ConvertAll(n, x => x.ToString("R", System.Globalization.CultureInfo.InvariantCulture)))); }
    /// <summary>Locks all round the head, in rows from the face back.</summary>
    void Ruff(Fields f)
    {
        var at = f.Numbers("at"); int n = (int)f.Number("count", 20), rows = (int)f.Number("rows", 2); float r = f.Number("r", 0.05f), l = f.Number("long", 0.04f), th = f.Number("thick", 0.02f), step = f.Number("step", 0.4f), k0 = head.Big * o.K; V ax = V.Mix(snout, V.Ahead, 0.6f).Unit, up = V.Cross(ax, V.Right).Unit * (V.Cross(ax, V.Right).Y < 0 ? -1 : 1); int on = On(f); var mass = o.One ? new Pelt.Locks(1300, 420, 260) : null; if (mass != null) { n = n * 5 / 4; rows++; } uint one = Tint(f.Text("colour")), two = f.Has("second") ? Tint(f.Text("second")) : one;
        // every lock begins at the skin, rises a little and lies back over the next row, the lower ones hang
        for (int k = 0; k < rows; k++) for (int i = 0; i < n; i++)
        {
            float a = (i + 0.5f * (k % 2)) * MathF.Tau / n, low = 0.5f - 0.5f * MathF.Cos(a), q = l * b.Dice.Range(0.85f, 1.2f) * (1 + 0.5f * low), wide = r * (1 + 0.10f * k); V way = up * MathF.Cos(a) + V.Right * MathF.Sin(a), mid = new V(at[0], at[1], at[2]) - ax * (k * step * l), fall = new V(0, -0.5f * MathF.Abs(MathF.Sin(a)) - 0.35f * low, 0), p0 = mid + way * (wide * 0.68f) + ax * (0.15f * l), p1 = p0 + way * (0.20f * q) - ax * (0.16f * q), p2 = p1 + way * (0.10f * q) - ax * (0.45f * q) + fall * (0.25f * q), p3 = p2 - ax * (0.42f * q) + fall * (0.45f * q) + way * (0.05f * q);
            var line = new[] { Real(Moved(p0, 'h')), Real(Moved(p1, 'h')), Real(Moved(p2, 'h')), Real(Moved(p3, 'h')) }; uint shade = Coat.Shade(Coat.Blend(two, one, Math.Clamp(k / (rows - 1f) * 0.8f + b.Dice.Range(-0.2f, 0.3f), 0, 1)), b.Dice.Range(0.88f, 1.1f)); if (mass != null) { for (int j = 1; j < 4; j++) line[j] += new V(b.Dice.Range(-1, 1), b.Dice.Range(-1, 1), b.Dice.Range(-1, 1)) * (0.028f * j * l * k0); if (i % 2 == 0) mass.Add(new[] { line[0], line[1], line[2] }, 0.72f * th * k0, 0.35f * th * k0, Coat.Shade(one, 0.62f), 0.5f * th * k0); { V dd = (line[3] - line[0]).Unit; for (int j = 0; j < 4; j++) line[j] += way * (0.42f * th * k0); mass.Tuft(line, (way - dd * V.Dot(way, dd)).Unit, 0.74f * th * k0 * b.Dice.Range(0.75f, 1.3f), Coat.Shade(shade, 0.5f), Coat.Shade(shade, 1.15f)); } continue; } V d = (line[3] - line[0]).Unit, flat = (way - d * V.Dot(way, d)).Unit; o.Spike("lock", f.Text("of", "hair"), on, line, 0.5f * th * k0, 0.1f * th * k0, Role.Covers, Coat.Shade(b.Dice.Chance(k == 0 ? 0.75f : 0.35f) ? two : one, b.Dice.Range(0.88f, 1.15f)), 0.38f, flat, 0.75f * th * k0, 5);
        }
        if (mass != null) o.Fix("mane", f.Text("of", "hair"), mass, on, Real(Moved(new V(at[0], at[1], at[2]), 'h')), Role.Covers, one);
    }
    /// <summary>Wings of skin: an arm from "shoulder" to "wrist", a thin finger to each of "tips", and the skin hung between them, hollow like a sail and scalloped at its edge; the last tip lies at the flank.</summary>
    void Web(Fields f)
    {
        int on = On(f); var sh = f.Numbers("shoulder"); var wr = f.Numbers("wrist"); var t = f.Numbers("tips"); int n = t.Length / 3; float r = f.Number("r", 0.05f) * o.K, arch = f.Number("arch", 0.14f) * o.K; uint tint = Tint(f.Text("colour")); foreach (float s in new[] { 1f, -1f })
        {
            V At(float[] q, int i) => Real(Moved(new V(q[i * 3] * s, q[i * 3 + 1], q[i * 3 + 2]), 't')); V a = At(sh, 0), w = At(wr, 0), mid = V.Mix(a, w, 0.45f) + new V(0, 0.10f * (w - a).Length, -0.12f * (w - a).Length); int arm = o.Spike(s > 0 ? "left wing" : "right wing", o.Beast.Thing.Parts[0].Stuff.Name, on, new[] { a, mid, w }, 1.5f * r, 0.8f * r, Role.CutsAir, null, 1, null, 0.1f * r, 12); o.Beast.Rows.Add(new Row { Name = "web", Bones = new[] { arm }, Role = Role.CutsAir, Side = s });
            o.Spike("thumb", "horn", arm, new[] { w, w + new V(0.02f * s, 0.10f, 0.10f) * o.K, w + new V(0, 0.10f, 0.22f) * o.K }, 0.45f * r, 0.08f * r, Role.Stabs, 0x2a231c); V Rib(V e, float v) => V.Mix(w, e, v) + new V(0, 4 * arch * v * (1 - v), 0); for (int i = 0; i < n; i++)
            {
                V e = At(t, i); if (i + 1 < n) o.Spike("finger", o.Beast.Thing.Parts[0].Stuff.Name, arm, new[] { w, Rib(e, 0.33f), Rib(e, 0.67f), e }, 0.62f * r, 0.16f * r, Role.CutsAir, null, 1, null, -1, 8); if (i + 1 >= n) continue; V d = At(t, i + 1); bool last = i + 2 == n; V Inner(float v) => last ? (v < 0.5f ? V.Mix(w, mid, v * 2) : V.Mix(mid, d, v * 2 - 1)) : Rib(d, v);
                o.Fix("web", "hide", new Shell(Shell.Grid(8, 9, (q, v) => { float u = s > 0 ? q : 1 - q; V p; v = 0.06f + 0.94f * v; /* it begins beside the wrist, not in one point */ p = V.Mix(Rib(e, v), Inner(v), u); float bow = MathF.Sin(u * MathF.PI); return p + (w - p) * (0.20f * bow * v * v) - new V(0, 0.45f * arch * bow * MathF.Sin(MathF.Min(1, v * 1.2f) * MathF.PI * 0.8f), 0); }), 0.10f * r), arm, w, Role.CutsAir, tint);
            }
        }
    }
    /// <summary>A tail of single feathers: they stand up by "rise" and spread by "open" (radians), hang over by "curve"; "spots": an eye near the tip of each, ring and heart.</summary>
    void Feathered(Fields f)
    {
        int n = (int)f.Number("count", 7), on = On(f); float l = f.Number("long", 0.2f), wd = f.Number("wide", 0.03f), rise = f.Number("rise", 0.8f), open = f.Number("open", 0.5f), curve = f.Number("curve", 0); uint tint = Tint(f.Text("colour")); var spot = f.Text("spots").Split(gap, StringSplitOptions.RemoveEmptyEntries); V root = Trunk(At(f.Numbers("at"), 0, 1, '-')); var bones = new List<int>();
        for (int i = 0; i < n; i++)
        {
            float a = n < 2 ? 0 : i / (n - 1f) * 2 - 1, turn = a * open, len = l * b.Dice.Range(0.86f, 1.06f) * (curve > 0 ? 1 - 0.35f * MathF.Abs(a) * (i % 2) : 1), up = rise + (curve > 0 ? (i % 3 - 1) * 0.22f : 0); const int m = 7; var r = new Ring[m + 1]; V p = root + new V(0, 0, 0.004f * (i % 2)); float dir = up; for (int k = 0; k <= m; k++)
            {
                float t = k / (float)m; V fwd = new(MathF.Sin(turn) * MathF.Sin(dir), MathF.Sin(dir) * MathF.Cos(turn), -MathF.Cos(dir)); if (k > 0) p += fwd * (len / m); dir -= curve / m; V across = new V(MathF.Cos(turn), -MathF.Sin(turn), 0); float w = wd * 0.5f * (0.35f + 0.65f * MathF.Sin(MathF.PI * MathF.Min(1, 0.12f + t * 0.80f))) * (k == m ? 0.3f : 1); r[k] = new(o.P(p.X + across.X * w, p.Y + across.Y * w, p.Z), o.P(p.X - across.X * w, p.Y - across.Y * w, p.Z), 0.05f * wd * o.K);
            }
            V flat = V.Cross(r[3].A - r[3].B, r[4].Middle - r[2].Middle).Unit; bones.Add(o.Fix("tail feather", "feather", new Flesh(r, flat, 6, 1).Piece(0, m), on, r[0].Middle, Role.Swings, Coat.Shade(tint, b.Dice.Range(0.85f, 1.2f))));
            if (spot.Length == 2) for (int s = 0; s < 2; s++) { V c0 = r[m - 1].Middle, ax = (r[m].Middle - r[m - 2].Middle).Unit, ac = (r[m - 1].A - r[m - 1].B).Unit; float q = wd * o.K * (s == 0 ? 0.40f : 0.24f), th = wd * o.K * (s == 0 ? 0.07f : 0.09f); Ring E(float u, float w) => new(c0 + ax * (u * q) + ac * (w * q), c0 + ax * (u * q) - ac * (w * q), th); o.Fix("eye spot", "feather", new Flesh(new[] { E(-1, 0.25f), E(-0.5f, 0.85f), E(0.3f, 1), E(1, 0.3f) }, flat, 6, 1).Piece(0, 3), bones[^1], c0, Role.None, Tint(spot[s])); }
        }
    }
    /// <summary>A hand or a foot that grips: four fingers in front of the palm and a thumb at its inner side. bend: 0 spread on the ground, 1 folded under, as one who walks on the knuckles.</summary>
    void Fingers(Fields f)
    {
        float l0 = f.Number("long", 0.05f), k = o.K * foot * MathF.Sqrt(legs.Thick), r = f.Number("r", 0.006f) * k, w = f.Number("wide", 0.015f) * k, th = f.Number("thumb", 0.03f) * k, bend = f.Number("bend", 0.3f); bool fore = f.Text("on") == "fore"; uint tint = Tint(f.Text("colour")); l0 *= k;
        foreach (var g in o.Beast.Legs)
        {
            if (g.Pair > 0 != fore || b.Thing.Parts[g.Bones[3]].Shape is not Flesh.Cut c0) continue; var low = c0.Of.Rings[^1]; float zf = MathF.Max(low.A.Z, low.B.Z), x0 = low.Middle.X, y0 = low.Middle.Y; int on = g.Bones[3]; for (int i = 0; i < 4; i++)
            {
                float u = (i - 1.5f) / 1.5f, l = l0 * (1 - 0.14f * u * u), a = 0.26f * u * (1 - 0.7f * bend); V P(float z, float y) => new(x0 + u * w + MathF.Sin(a) * z * l, y0 + y * r, zf + MathF.Cos(a) * z * l); V M(float z0, float h0, float z1, float h1) => V.Mix(P(z0, h0), P(z1, h1), bend);
                o.Spike("finger", "hide", on, new[] { M(-0.45f, 1.9f, -0.35f, 2.6f), M(0.05f, 2.1f, 0.10f, 2.5f), M(0.42f, 1.7f, 0.26f, 1.15f), M(0.76f, 1.05f, -0.08f, 0.95f) }, r, 0.74f * r, Role.Grips, Coat.Shade(tint, b.Dice.Range(0.94f, 1.06f)), sides: 6);
            }
            V t0 = new(x0 - g.Side * 0.75f * w, y0 + 1.6f * r, zf - 0.75f * l0), way = new V(-0.75f * g.Side, 0, 0.66f); o.Spike("thumb", "hide", on, new[] { t0, t0 + way * (0.5f * th) + new V(0, 0.15f * r, 0), t0 + way * th + new V(0.2f * th * g.Side, -0.7f * r, 0.15f * th) }, 1.1f * r, 0.75f * r, Role.Grips, tint, sides: 6);
        }
    }
    /// <summary>Claws in front of each foot.</summary>
    void Claws(Fields f) { int n = (int)f.Number("count", 3); float r = f.Number("r", 0.05f), l = f.Number("long", 0.2f), z = f.Number("at", 0.5f), w = f.Number("wide", 0.15f); foreach (var g in o.Beast.Legs) for (int i = 0; i < n; i++) { float x = n < 2 ? 0 : (i / (n - 1f) * 2 - 1) * w; V a = new V(g.At[4].X, 0, 0) + new V(x, 0.9f * r, z - MathF.Abs(x) * 0.3f) * o.K; o.Spike("claw", "horn", g.Bones[3], new[] { a, a + new V(0.25f * x, 0.2f * r, 0.5f * l) * o.K, a + new V(0.4f * x, -0.7f * r, l) * o.K }, r * o.K, 0.15f * r * o.K, Role.Stabs, f.Has("colour") ? Tint(f.Text("colour")) : 0x2a2420); } }
    /// <summary>Soft arms in a ring under the body, out over the ground and curled up at their ends.</summary>
    void Arms(string key, Fields f)
    {
        int n = (int)f.Number("count", 8); var r = f.Numbers("r"); float y0 = f.Number("high", 0.1f), r0 = f.Number("out", 0.05f), l = f.Number("long", 0.4f), curl = f.Number("curl", 0.1f); for (int i = 0; i < n; i++)
        {
            float a = (i + 0.5f) * MathF.Tau / n, bent = (i % 2 == 0 ? 1 : -1) * b.Dice.Range(0.2f, 0.55f); const int m = 12; var p = new (V, float, float, float)[m + 1]; V at = new(MathF.Sin(a) * r0, y0, MathF.Cos(a) * r0); for (int k = 0; k <= m; k++) { float t = k / (float)m, q = (r[0] + (r[1] - r[0]) * MathF.Pow(t, 0.8f)), d = a + bent * t * t * 2; if (k > 0) at += new V(MathF.Sin(d), 0, MathF.Cos(d)) * (l / m); float fall = MathF.Max(0, 1 - t * 2.6f), y = q + (y0 - q) * fall * fall * (3 - 2 * fall) + 0.5f * r0 * MathF.Sin(MathF.PI * MathF.Min(1, t * 2)) * fall + curl * MathF.Pow(MathF.Max(0, (t - 0.6f) / 0.4f), 2); p[k] = (Real(at with { Y = y }), q * o.K, q * o.K, q * o.K); }
            V side = new V(MathF.Cos(a), 0, -MathF.Sin(a)); var rings = Body.Tube(V.Up, p); o.Chain($"arm {i + 1}", rings, side, new[] { 3, 6, 9 }, On(f), role: Role.Grips, end0: 0, end1: 0.7f, sides: 8, fine: 2);
        }
    }
    void Knobs(Fields f) { int n = (int)f.Number("count", 10); var r = f.Numbers("r"); var s = f.Numbers("from"); float a = f.Number("round", 0.9f); for (int i = 0; i < n; i++) { float q = b.Dice.Range(-a, a), at = b.Dice.Range(s[0], s[1]); Round("knob", On(f), flesh[f.Text("skin")].At(at, q), b.Dice.Range(r[0], r[1]) * o.K, Colour(f), f.Text("of", c.Text("made of", "hide")), Role.None); } }
    /// <summary>One long body of many alike bones: a snake, an eel, a worm.</summary>
    void Rope(string key, Fields f)
    {
        int n = (int)f.Number("bones", 24); float l = f.Number("long", 2.6f), th = f.Number("thick", 0.044f); var r = new Ring[n * 2 + 1]; for (int i = 0; i <= 2 * n; i++) { float t = i / (2f * n), w = th * MathF.Pow(MathF.Min(1, t * 2.6f + 0.004f), 0.75f) * (1 - f.Number("neck", 0.55f) * MathF.Pow(MathF.Max(0, (t - 0.6f) / 0.4f), 1.5f)), z = (t - 0.5f) * l; r[i] = new(o.P(0, f.Number("high", 1.75f) * w, z), o.P(0, 0, z), w * o.K * o.Fat, 0.42f); } var cuts = new int[n - 1]; for (int i = 0; i < n - 1; i++) cuts[i] = 2 * i + 2; var (sk, bones) = o.Chain(key, r, V.Right, cuts, sides: 12, fine: 3, soft: 1.1f); flesh[key] = sk; for (int i = 0; i < n; i++) { bone[key + " " + (i + 1)] = bones[i]; place[key + " " + (i + 1)] = '-'; } bone[key] = bones[0]; bone[key + " end"] = bones[^1]; place[key + " end"] = '-';
    }
}
