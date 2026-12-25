using System;
using System.Collections.Generic;

namespace Making.Life;

/// <summary>Builds a living thing from its card. A card draws a body as slices of its outline in metres (one says how another animal looks by "like" and a few proportions), says which bone carries what, and what each part is there for. The lines are read by a dozen verbs, the same for every body plan:
/// chain (slices over a row of bones), fix (slices, stiff), spike (a tapering line: ear, horn, claw, beak), ball, box, legs, stalk (a leg along a line), eyes, and rows of small things: teeth, crest, feathers, toes, knobs, rope (a snake).</summary>
public sealed class Outline
{
    readonly Card c; readonly Bench b; Body o; readonly Dictionary<string, int> bone = new(); readonly Dictionary<string, Flesh> flesh = new(); readonly Dictionary<string, uint> tints = new(); readonly Dictionary<string, char> place = new();
    // proportions beside the outline as it is drawn; 1: as drawn
    float shift, back, tall = 1; /* the neck, the head and the tail begin here */ V neck0, head0, tail0, eye0, snout; bool shaped; (float Long, float Deep, float Wide) trunk = (1, 1, 1); (float Long, float Thick, float Tilt) neck = (1, 1, 0); (float Big, float Snout, float Tilt, float Wide) head = (1, 1, 0, 1); (float Long, float Thick) legs = (1, 1), tail = (1, 1); float foot = 1;
    Outline(Card c, Bench b) { this.c = c; this.b = b; }
    /// <summary>The words under "built by" that this class answers to, and how each of them goes.</summary>
    public static readonly (string Name, Way Way)[] Plans = { ("four-legged", Way.Walk), ("two-legged", Way.Walk), ("bird", Way.Fly), ("fish-shaped", Way.Swim), ("snake", Way.Slither), ("sprawling", Way.Sprawl), ("many legs", Way.Sprawl) };
    public static Beast Make(Card c, Bench b, float size = 1) { var o = new Outline(c, b); return o.Build(size); }

    static readonly char[] gap = { ' ' };
    static Role Roles(string s, Role or) { if (s == "") return or; Role r = 0; foreach (string q in s.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)) r |= Enum.Parse<Role>(q.Replace(" ", ""), true); return r; }
    uint Tint(string s) => tints.TryGetValue(s, out uint t) ? t : uint.Parse(s, System.Globalization.NumberStyles.HexNumber);
    uint? Colour(in Fields f) => f.Has("colour") ? Tint(f.Text("colour")) : null;
    Coat Skin(string key, Coat old) { var f = c.Fields(key); uint T(string n, uint or) => f.Has(n) ? Tint(f.Text(n)) : or; return old with { Back = T("back", old.Back), Second = T("second", old.Second), Belly = T("belly", old.Belly), Ends = T("ends", old.Ends), Pattern = f.Has("pattern") ? Enum.Parse<Pattern>(f.Text("pattern"), true) : old.Pattern, Size = f.Number("size", old.Size), Share = f.Number("share", old.Share), Hair = f.Number("hair", old.Hair) }; }

    Beast Build(float size)
    {
        string plan = c.Builder; Way way = Way.Walk; foreach (var p in Plans) if (p.Name == plan) way = p.Way; int coats = 0; while (c.Has("coat." + (coats + 1))) coats++; string which = "coat." + (b.Dice.Of(coats) + 1); var skin = c.Fields(which); foreach (string n in new[] { "back", "second", "belly", "ends", "mane" }) if (skin.Has(n)) tints[n] = skin.Colour(n, 0);
        var coat = Skin(which, default) with { Seed = b.Thing.Seed }; float vary = c.Number("vary", 0.06f); o = new Body(b, c.Name, c.Text("made of", "fur"), coat, way); o.K = b.Dice.Range(1 - vary, 1 + vary) * size; o.Fat = b.Dice.Range(0.95f, 1.06f); Shape(); o.K *= tall; o.Up = c.Number("rests", 0);
        o.Coat = coat with { Size = coat.Size * o.K, Share = coat.Pattern == Pattern.Furrows ? coat.Share * o.K : coat.Share }; var e = o.Beast; var g = c.Fields("gait"); e.Runs = g.Text("runs", "yes") == "yes"; e.Pace = g.Number("pace", e.Pace); e.Nod = g.Number("nod", e.Nod); e.Waddle = g.Number("waddle", e.Waddle); e.Wave = g.Number("wave", e.Wave); e.Flex = g.Number("flex", e.Flex); e.Lift = g.Number("lift", e.Lift); e.FoldMost = g.Number("fold", e.FoldMost);
        foreach (string key in c.Keys) { var f = c.Fields(key); switch (f.First) { case "chain": Chain(key, f); break; case "fix": Fix(key, f); break; case "spike": Spike(key, f); break; case "ball": Ball(key, f); break; case "box": Box(key, f); break; case "legs": Legs(key, f); break; case "stalk": Stalk(key, f); break; case "eyes": Eyes(f); break; case "teeth": Teeth(f); break; case "crest": Crest(f); break; case "feathers": Feathers(f); break; case "toes": Toes(f); break; case "knobs": Knobs(f); break; case "rope": Rope(key, f); break; } }
        if (c.Has("nods")) { var l = c.Text("nods").Split(',', StringSplitOptions.TrimEntries); e.Rows.Add(new Row { Name = "neck", Bones = Array.ConvertAll(l, q => bone[q]), Role = Role.Neck }); } e.Length = c.Number("long", 0) * o.K; e.Span = c.Number("span", 0) * o.K; return o.Done(bone[c.Text("root", "chest")]);
    }

    // ---- proportions: "legs.long: 0.8" and the like move the drawn outline
    void Shape()
    {
        float N(string k) => c.Number(k, 1); trunk = (N("trunk.long"), N("trunk.deep"), N("trunk.wide")); neck = (N("neck.long"), N("neck.thick"), c.Number("neck.tilt", 0) * MathF.PI / 180); head = (N("head.big"), N("head.snout"), c.Number("head.tilt", 0) * MathF.PI / 180, N("head.wide")); legs = (N("legs.long"), N("legs.thick")); tail = (N("tail.long"), N("tail.thick")); foot = N("foot.big");
        shaped = trunk != (1, 1, 1) || neck != (1, 1, 0) || head != (1, 1, 0, 1) || legs != (1, 1) || tail != (1, 1) || foot != 1; var body = c.Fields("body"); if (!c.Has("body") || body.First != "chain" || body.Text("view", "side") != "side") return; var r = Slices(body, 1); back = -1e9f; int from = (int)body.Number("neck", r.Length); foreach (var q in r) back = MathF.Max(back, q.A.Y); if (from < r.Length) { back = -1e9f; for (int i = 0; i <= from; i++) back = MathF.Max(back, r[i].A.Y); neck0 = r[from].Middle; }
        if (c.Has("neck") && c.Fields("neck").First == "chain") neck0 = Slices(c.Fields("neck"), 1)[0].Middle;
        float hip = 0; int n = 0; float foreZ = 0; foreach (string k in new[] { "fore", "hind" }) if (c.Has(k)) { var f = c.Fields(k); if (f.First != "legs") continue; var s = f.Numbers("slices"); hip += s[0]; n++; if (k == "fore") foreZ = (s[1] + s[2]) / 2; } if (n > 0) shift = (legs.Long - 1) * hip / n;
        if (c.Has("head") && c.Fields("head").Has("slices")) { var s = Slices(c.Fields("head"), 1); head0 = s[0].Middle; int eye = c.Has("eyes") ? Math.Clamp((int)MathF.Round(c.Fields("eyes").Numbers("at")[0]), 0, s.Length - 2) : s.Length / 2; eye0 = s[eye].Middle; snout = (s[^1].Middle - eye0).Unit; } if (c.Has("tail") && c.Fields("tail").Has("slices")) tail0 = Slices(c.Fields("tail"), 1)[0].Middle;
        if (c.Has("tall")) { float top = 0, near = 1e9f; for (int i = 0; i <= Math.Min(from, r.Length - 1); i++) { float d = MathF.Abs(r[i].A.Z - foreZ); if (d < near) { near = d; top = Trunk(r[i].A).Y; } } tall = c.Number("tall", 1) / top; }
    }
    V Trunk(V p) => new(p.X * trunk.Wide, back + (p.Y - back) * trunk.Deep + shift, p.Z * trunk.Long);
    static V Tip(V p, float a) { if (a == 0) return p; float s = MathF.Sin(a), k = MathF.Cos(a); return new(p.X, p.Y * k + p.Z * s, p.Z * k - p.Y * s); }
    V Neck(V p) => Trunk(neck0) + Tip((p - neck0) * neck.Long, neck.Tilt);
    V Head(V p) { V d = p - head0; float t = V.Dot(p - eye0, snout); if (t > 0) d += snout * (t * (head.Snout - 1)); d = d * new V(head.Wide, 1, 1) * head.Big; return Neck(head0) + Tip(d, head.Tilt); }
    V Tail(V p) => Trunk(tail0) + (p - tail0) * tail.Long;
    /// <summary>A place of the drawing, moved with the part of the body it belongs to: t trunk, n neck, h head, s tail.</summary>
    V Moved(V p, char where) => !shaped ? p : where switch { 'n' => Neck(p), 'h' => Head(p), 's' => Tail(p), 't' => Trunk(p), _ => p };
    Ring Moved(in Ring r, char where)
    {
        if (!shaped || where == '-') return r; if (where is 't' or 'h') return r with { A = Moved(r.A, where), B = Moved(r.B, where), Wide = r.Wide * (where == 't' ? trunk.Wide : head.Big * head.Wide) }; V m = r.Middle, to = Moved(m, where), half = (r.A - r.B) * 0.5f; float k = where == 'n' ? neck.Thick : tail.Thick; half = Tip(half, where == 'n' ? neck.Tilt : 0) * k; return r with { A = to + half, B = to - half, Wide = r.Wide * k };
    }
    char Where(in Fields f, string on) => f.Has("in") ? f.Text("in")[0] : on != null && place.TryGetValue(on, out char p) ? p : 't';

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
        foreach (var (name, s) in Sides(key, f))
        {
            string on = f.Text("on", null); char where = key == "body" ? 't' : key == "head" ? 'h' : key == "tail" ? 's' : key == "neck" ? 'n' : Where(f, on); var r = Slices(f, s); int neckFrom = key == "body" ? (int)f.Number("neck", r.Length) : r.Length; for (int i = 0; i < r.Length; i++) r[i] = Moved(r[i], i > neckFrom ? 'n' : where); Real(r, f); var cuts = Array.ConvertAll(f.Numbers("cuts"), q => (int)q); var ends = f.Numbers("ends"); string[] names = f.Has("names") ? f.List("names") : null; var role = Roles(f.Text("role"), Role.Carries);
            var (sk, bones) = o.Chain(name, r, Side(f, s), cuts, On(f, s), (int)f.Number("root", 0), role, ends.Length > 0 ? ends[0] : 0, ends.Length > 1 ? ends[1] : 0, (int)f.Number("sides", 16), (int)f.Number("fine", 3), f.Text("of", null), f.Has("coat") ? Skin("coat." + f.Text("coat"), o.Coat) : null, f.Number("bend", 1), Colour(f), names);
            flesh[name] = sk; bone[name] = bones[(int)f.Number("root", 0)]; for (int i = 0; i < bones.Length; i++) { string n = names != null ? names[i] : bones.Length == 1 ? name : name + " " + (i + 1); bone[n] = bones[i]; place[n] = i > 0 && cuts[i - 1] >= neckFrom ? 'n' : where; } if (f.Has("soft")) o.Beast.Soft[bones[0]] = f.Number("soft", 0) * o.K; var e = o.Beast; if (f.Has("lone")) e.Rows.RemoveAt(e.Rows.Count - 1);
            if (f.Has("tail")) { int n = (int)f.Number("tail", 0); for (int i = 0; i < n; i++) e.Roles[bones[i]] = Role.Swings | Role.CutsWater; if (f.Has("first")) e.Roles[bones[(int)f.Number("root", 0)]] = Roles(f.Text("first"), 0); if (f.Has("split")) { var row = e.Rows[^1]; int m = (int)f.Number("split", 0); row.Bones = bones[n..m]; var t = bones[..n]; Array.Reverse(t); e.Rows.Add(new Row { Name = "tail", Bones = t, Role = Role.Swings }); } }
        }
    }
    void Fix(string key, Fields f) { foreach (var (name, s) in Sides(key, f)) { string on = f.Text("on"); char w = Where(f, on); var r = Slices(f, s); for (int i = 0; i < r.Length; i++) r[i] = Moved(r[i], w); Real(r, f); var role = Roles(f.Text("role"), Role.None); uint? tint = Colour(f); int i1 = o.Fix(f.Text("name", name), f.Text("of", c.Text("made of", "fur")), new Flesh(r, Side(f, s), (int)f.Number("sides", 8), (int)f.Number("fine", 2)) { Coat = tint == null ? f.Has("coat") ? Skin("coat." + f.Text("coat"), o.Coat) : o.Coat : null }.Piece(0, r.Length - 1), On(f, s), Real(At(f.Numbers("at"), 0, s, w)), role, tint); Note(name, i1, w, role, s, key); } }
    void Note(string name, int i, char w, Role role, float s, string key) { bone[name] = i; place[name] = w; if (role == Role.Hears) o.Beast.Rows.Add(new Row { Name = key, Bones = new[] { i }, Role = role, Side = s }); }
    void Spike(string key, Fields f)
    {
        float more = c.Number(key + ".long", 1), thick = c.Number(key + ".thick", 1); foreach (var (name, s) in Sides(key, f)) { string on = f.Text("on"); char w = Where(f, on); var n = f.Numbers("line"); var p = new V[n.Length / 3]; for (int i = 0; i < p.Length; i++) p[i] = At(n, i, s, w); if (more != 1) for (int i = 1; i < p.Length; i++) p[i] = p[0] + (p[i] - p[0]) * more; for (int i = 0; i < p.Length; i++) p[i] = Real(p[i]); var r = f.Numbers("r"); float k = thick * (shaped && w == 'h' ? head.Big : 1) * o.K; var role = Roles(f.Text("role"), Role.None); int at = o.Spike(f.Text("name", name), f.Text("of", c.Text("made of", "fur")), On(f, s), p, r[0] * k, r[1] * k, role, Colour(f), f.Number("flat", 1), most: f.Has("most") ? f.Number("most", 0) * k : -1); Note(name, at, w, role, s, key); }
    }
    int Round(string name, int on, V at, float r, uint? colour, string of, Role role) { var ball = new (float, float)[7]; for (int i = 0; i < 7; i++) ball[i] = (i is 0 or 6 ? 0 : r * MathF.Sin(i * MathF.PI / 6), -r * MathF.Cos(i * MathF.PI / 6)); int k = o.Fix(name, of, new Turned(ball, 10), on, at, role, colour ?? o.Coat.Back); b.Thing.Parts[k].Pose = Pose.To(at); return k; }
    void Ball(string key, Fields f) { foreach (var (name, s) in Sides(key, f)) { char w = Where(f, f.Text("on")); var n = f.Numbers("at"); for (int i = 0; i < n.Length / 3; i++) Round(f.Text("name", name), On(f, s), Real(At(n, i, s, w)), f.Number("r", 0.01f) * o.K * (w == 'h' ? head.Big : 1), Colour(f), f.Text("of", c.Text("made of", "fur")), Roles(f.Text("role"), Role.None)); } }
    void Box(string key, Fields f) { var n = f.Numbers("size"); V at = Real(At(f.Numbers("at"), 0, 1, Where(f, f.Text("on")))); int i = o.Fix(f.Text("name", key), f.Text("of", "hide"), new Box(new V(n[0], n[1], n[2]) * (o.K * head.Big), 0.001f), On(f), at, Roles(f.Text("role"), Role.None), Colour(f)); b.Thing.Parts[i].Pose = Pose.To(at); }
    void Eyes(Fields f) { var n = f.Numbers("at"); o.Eyes(flesh[f.Text("skin", f.Text("on"))], On(f), n[0], n[1], f.Number("r", 0.01f) * o.K * head.Big, f.Has("colour") ? Tint(f.Text("colour")) : 0x120d0a, f.Number("deep", 0.35f)); }
    void Legs(string key, Fields f)
    {
        var n = f.Numbers("slices"); var j = f.Numbers("joints"); var at = new (int, float)[4]; for (int i = 0; i < 4; i++) at[i] = ((int)j[i * 2], j[i * 2 + 1]); var hoof = f.Text("hoof").Split(gap, StringSplitOptions.RemoveEmptyEntries); if (shaped)
        {
            float hipZ = (n[1] + n[2]) / 2, up = (n[0] + shift) / n[0], ankle = n[at[3].Item1 * 5]; for (int i = 0; i < n.Length; i += 5) { float m = (n[i + 1] + n[i + 2]) / 2, t = legs.Thick * (n[i] < ankle ? foot : 1); n[i + 1] = m + (n[i + 1] - m) * t + hipZ * (trunk.Long - 1); n[i + 2] = m + (n[i + 2] - m) * t + hipZ * (trunk.Long - 1); n[i] *= up; n[i + 3] *= t; n[i + 4] *= trunk.Wide; }
        }
        o.Legs(f.Text("name", key), On(f), n, at, f.Number("fold", 1), (int)f.Number("rank", 0), f.Number("off", 0), f.Number("ends", 1), (int)f.Number("sides", 12), hoof.Length > 0 ? Tint(hoof[0]) : null, hoof.Length > 0 ? (int)Card.Number(hoof[1]) : 0);
        if (f.Has("shank")) for (int i = o.Beast.Legs.Count - 2; i < o.Beast.Legs.Count; i++) for (int k = 2; k < 4; k++) b.Thing.Parts[o.Beast.Legs[i].Bones[k]].Colour = Tint(f.Text("shank"));
    }
    void Stalk(string key, Fields f) { foreach (float s in new[] { 1f, -1f }) { var n = f.Numbers("line"); var p = new V[5]; for (int i = 0; i < 5; i++) p[i] = Real(At(n, i, s, '-')); var t = f.Numbers("thick"); float k = f.Number("stout", 1) * o.K; var th = new (int, float, float)[t.Length / 3]; for (int i = 0; i < th.Length; i++) th[i] = ((int)t[i * 3], t[i * 3 + 1], t[i * 3 + 2] * k * legs.Thick); o.Stalk((s > 0 ? "left " : "right ") + f.Text("name", key), On(f, s), p, th, (int)f.Number("rank", 0), s, (f.Number("off", 0) + (s > 0 ? 0.5f : 0)) % 1, f.Number("ends", 1), (int)f.Number("sides", 8)); } }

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
        int n = (int)f.Number("count", 7); var l = f.Numbers("long"); var root = f.Numbers("at"); foreach (float s in new[] { 1f, -1f }) { int on = On(f, s); for (int i = 0; i < n; i++) { float a = i / (n - 1f), turn = f.Number("fan", 0.1f) + a * f.Number("spread", 1.05f), len = l[0] - l[1] * a * a - (i == 0 ? l[2] : 0); V from = o.P((root[0] - 0.02f * a) * s, root[1], root[2] - root[3] * a), d = new V(MathF.Cos(turn) * s, 0, -MathF.Sin(turn) + (i == 0 ? 0.1f : 0)), w = new V(d.Z * s, 0, -d.X * s); w = V.Dot(w, V.Ahead) < 0 ? -w : w; Ring Q(float u, float half, float th) => new(from + d * (u * len * o.K) + w * (half * o.K), from + d * (u * len * o.K) - w * (half * o.K), th * o.K); float k = f.Number("wide", 1); o.Fix("feather", "feather", new Flesh(new[] { Q(-0.12f, 0.022f * k, 0.006f), Q(0.35f, 0.031f * k, 0.004f), Q(0.75f, 0.026f * k, 0.003f), Q(0.95f, 0.015f * k, 0.002f), Q(1, 0.003f * k, 0.001f) }, V.Up, 6, 1).Piece(0, 4), on, from, Role.CutsAir, Tint(f.Text("colour"))); } }
    }
    /// <summary>Three toes before and one behind, each with a claw.</summary>
    void Toes(Fields f)
    {
        float fore = f.Number("long", 0.07f), aft = f.Number("back", 0.045f), r = f.Number("r", 0.009f), claw = f.Number("claw", 0.0055f); uint tint = Tint(f.Text("colour")); foreach (var l in o.Beast.Legs) { int on = l.Bones[3]; for (int i = 0; i < 4; i++) { float a = i == 3 ? MathF.PI : (i - 1) * 0.5f, n = i == 3 ? aft : fore; V q = l.At[4] + o.P(0, 0.012f, 0), d = new(MathF.Sin(a), 0, MathF.Cos(a)); o.Spike("toe", "horn", on, new[] { q, q + d * (n * 0.6f * o.K) + o.P(0, 0.002f, 0), q + d * (n * o.K) + o.P(0, -0.004f, 0) }, r * o.K, 0.006f * o.K, Role.StandsOn | Role.Grips, tint); if (claw > 0) o.Spike("talon", "horn", on, new[] { q + d * (n * 0.92f * o.K), q + d * ((n + 0.018f) * o.K) + o.P(0, 0.002f, 0), q + d * ((n + 0.030f) * o.K) + o.P(0, -0.011f, 0) }, claw * o.K, 0.0008f * o.K, Role.Stabs, 0x15120f); } }
    }
    void Knobs(Fields f) { int n = (int)f.Number("count", 10); var r = f.Numbers("r"); var s = f.Numbers("from"); float a = f.Number("round", 0.9f); for (int i = 0; i < n; i++) { float q = b.Dice.Range(-a, a), at = b.Dice.Range(s[0], s[1]); Round("knob", On(f), flesh[f.Text("skin")].At(at, q), b.Dice.Range(r[0], r[1]) * o.K, Colour(f), f.Text("of", c.Text("made of", "hide")), Role.None); } }
    /// <summary>One long body of many alike bones: a snake, an eel, a worm.</summary>
    void Rope(string key, Fields f)
    {
        int n = (int)f.Number("bones", 24); float l = f.Number("long", 2.6f), th = f.Number("thick", 0.044f); var r = new Ring[n * 2 + 1]; for (int i = 0; i <= 2 * n; i++) { float t = i / (2f * n), w = th * MathF.Pow(MathF.Min(1, t * 2.6f + 0.004f), 0.75f) * (1 - f.Number("neck", 0.55f) * MathF.Pow(MathF.Max(0, (t - 0.6f) / 0.4f), 1.5f)), z = (t - 0.5f) * l; r[i] = new(o.P(0, f.Number("high", 1.75f) * w, z), o.P(0, 0, z), w * o.K * o.Fat, 0.42f); } var cuts = new int[n - 1]; for (int i = 0; i < n - 1; i++) cuts[i] = 2 * i + 2; var (sk, bones) = o.Chain(key, r, V.Right, cuts, sides: 12, fine: 3, soft: 1.1f); flesh[key] = sk; for (int i = 0; i < n; i++) { bone[key + " " + (i + 1)] = bones[i]; place[key + " " + (i + 1)] = '-'; } bone[key] = bones[0]; bone[key + " end"] = bones[^1]; place[key + " end"] = '-';
    }
}
