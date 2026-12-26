using Godot;
using System;
using System.Collections.Generic;

namespace Deepmaw.Ui;

/// <summary>What the maker's screen has to show, in plain words and numbers: filled by game/Modes/MakerPanel.cs, drawn by MakerHud. Nothing here knows the rules.</summary>
public sealed class MakerWords
{
    public bool Typing, Wheel, Pad; public string Text = "";
    /// <summary>What it costs (0: nothing understood yet) and what there is, both as shares of a full charge; Cost: the number that is written.</summary>
    public float Price, Charge = 1; public int Cost;
    /// <summary>1 to 0 after something was refused.</summary>
    public float Refused;
    /// <summary>The words as typed; false: this one was not understood. Empty: not known which.</summary>
    public readonly List<(string Word, bool Known)> Parts = new();
    /// <summary>What it says about the phrase ("I do not know ..."), and offers for Tab.</summary>
    public string Note = ""; public IReadOnlyList<string> Offers = Array.Empty<string>();
    /// <summary>The wheel: its words, which one is pointed at.</summary>
    public IReadOnlyList<string> Ring = Array.Empty<string>(); public int Pick = -1;
    /// <summary>The thing just made, and an answer of the game; Seconds: how long they still stand.</summary>
    public string Made = "", Said = ""; public float MadeFor, SaidFor;
    /// <summary>The one likely deed with the thing at hand: which key (an action of UiSettings), the verb, where in the picture (units of the screen). Second: what a click does with what is in the hands, or "".</summary>
    public bool Deed; /* it is in the hands or under him already: then it stands in the corner, not over him */ public bool InHand; public string Key = "sweep", Verb = "", Second = "", SecondKey = "bite"; public Vector2 At;
    /// <summary>The bars and words over the monsters: the key at a thing gives way to them.</summary>
    public readonly List<Rect2> Avoid = new();
    /// <summary>Seconds since the charge last changed for the player: made, refused, full again.</summary>
    public float Still = 99; public bool Began; /* nobody has made anything on this computer yet */ public bool First;
}

/// <summary>The maker's screen as calm as the others: the field and every word of it stand at the top, under the clock, where the line of help stands elsewhere; the key for the likely deed stands at the thing itself; nothing in the middle and nothing over the person.</summary>
public static class MakerHud
{
    static readonly Color Bad = new("ff7a6a");
    /// <summary>The HUD is drawn smaller in small windows; this with it.</summary>
    static float K(Vector2 z) => Mathf.Clamp(Mathf.Min(z.X / 980, z.Y / 530), 0.4f, 1);
    /// <summary>Where the field stands, and all that belongs to it.</summary>
    public static Rect2 Field(Vector2 z) { float k = K(z), w = Mathf.Min(Mathf.Clamp(z.X / k - 520, 440, 560) * k, z.X - 40 * k); return new Rect2(z.X / 2 - w / 2, 114 * k, w, 44 * k); }
    /// <summary>Down to here the top belongs to the field, its lines, and a word that rises over the monster's bar.</summary>
    public static float Lowest(Vector2 z) => Field(z).End.Y + 92 * K(z);
    static float Wide(string s, int px, int weight) => UiStyle.Font(weight).GetStringSize(s, HorizontalAlignment.Left, -1, px).X;
    static void Say(CanvasItem c, float x, float y, string s, int px, int weight, Color col, int align = -1)
    {
        if (s.Length == 0) return; var f = UiStyle.Font(weight); float w = Wide(s, px, weight); if (align == 0) x -= w / 2; else if (align > 0) x -= w; c.DrawStringOutline(f, new Vector2(x, y), s, HorizontalAlignment.Left, -1, px, Math.Max(3, px / 4), new Color(0, 0, 0, 0.6f * col.A)); c.DrawString(f, new Vector2(x, y), s, HorizontalAlignment.Left, -1, px, col);
    }
    /// <summary>As large as the player wants the small words, and smaller where a line would be too long.</summary>
    static int Px(float k, int size, string s, int weight, float room) { int px = Math.Max(9, (int)(Block.Px(size) * k)); while (px > 9 && Wide(s, px, weight) > room) px--; return px; }

    public static void Draw(CanvasItem c, Vector2 z, MakerWords v)
    {
        float k = K(z); var box = Field(z); float mid = z.X / 2, under = box.End.Y + 24 * k, room = Mathf.Min(z.X - 40 * k, 760 * k);
        if (v.Deed && !v.Typing && !v.Wheel) Deed(c, z, k, v);
        if (v.Wheel) { Wheel(c, z, k, v); return; }
        if (v.Typing) { if (Rows(k, box, v) == 2) { box.Size += new Vector2(0, 24 * k); under += 24 * k; } Line(c, k, box, v); string t = v.Note.Length > 0 && v.Offers.Count == 0 ? v.Note : ""; if (t.Length > 0) Say(c, mid, under, t, Px(k, 15, t, 700, room), 700, UiStyle.Gold, 0); else Offers(c, k, mid, under, room, v); if (v.SaidFor > 0) Say(c, mid, under + 22 * k, v.Said, Px(k, 15, v.Said, 700, room), 700, new Color(UiStyle.Gold, Mathf.Min(1, v.SaidFor)), 0); return; }
        /* one sentence at a time: what the game answers, else what was made, else how to begin */
        float y = box.Position.Y + 30 * k; if (v.SaidFor > 0) Say(c, mid, y, v.Said, Px(k, 17, v.Said, 750, room), 750, new Color(UiStyle.Gold, Mathf.Min(1, v.SaidFor)), 0); else if (v.MadeFor > 0) { string t = $"\u201c{v.Made}\u201d"; Say(c, mid, y, t, Px(k, 24, t, 800, room), 800, new Color(UiStyle.Bone, Mathf.Min(1, 1.5f * v.MadeFor)), 0); }
        else if (!v.Began) { string key = v.Pad ? UiSettings.Label("breath") : "T", t = !v.First ? "Make something" : v.Pad ? "Hold, point at a thing, let go: it is there" : "Type anything, and it is there: a piano, glue, a winged ladder"; int px = Px(k, 17, t, 700, room); float g = Glyph.Wide(key, (int)(0.9f * px)), w = g + 10 * k + Wide(t, px, 700); c.DrawStyleBox(UiStyle.Box(UiStyle.Night, 4), new Rect2(mid - w / 2 - 14 * k, y - 26 * k, w + 28 * k, 38 * k)); Glyph.Draw(c, key, mid - w / 2, y - 7 * k, (int)(0.9f * px)); Say(c, mid - w / 2 + g + 10 * k, y, t, px, 700, UiStyle.Bone); }
        /* the charge only while it tells something: after making, when refused, until it is full again */
        float show = Mathf.Clamp(3 - v.Still, 0, 1); if (v.Refused > 0) show = 1; if (show > 0) Charge(c, k, new Rect2(mid - 110 * k, box.End.Y + 2 * k, 220 * k, 5 * k), v, show);
    }
    /// <summary>A long phrase goes on in a second line, and the field is higher by it.</summary>
    static int Rows(float k, Rect2 box, MakerWords v) => v.Typing && Wide(v.Text, Math.Max(11, (int)(17 * k)), 650) > box.Size.X - 90 * k ? 2 : 1;
    static void Line(CanvasItem c, float k, Rect2 box, MakerWords v)
    {
        if (Rows(k, box, v) == 2) { Long(c, k, box, v); return; }
        c.DrawStyleBox(UiStyle.Box(UiStyle.Night, 4, v.Refused > 0 ? Bad : UiStyle.Lure, 2), box); string cost = v.Cost > 0 ? $"{v.Cost}" : ""; bool can = v.Price <= v.Charge; int px = Math.Max(11, (int)(23 * k)), small = Math.Max(10, (int)(17 * k)); float left = box.Position.X + 16 * k, room = box.Size.X - 32 * k - (cost.Length > 0 ? Wide(cost, small, 800) + 14 * k : 0) - 6 * k; while (px > 10 && Wide(v.Text, px, 650) > room) px--; float y = box.Position.Y + box.Size.Y / 2 + 0.36f * px, x = left;
        /* word by word: what is not understood is told where it stands */
        if (v.Parts.Count > 0) { foreach (var (word, known) in v.Parts) { float w = Wide(word, px, 650); c.DrawString(UiStyle.Font(650), new Vector2(x, y), word, HorizontalAlignment.Left, -1, px, known ? UiStyle.Bone : new Color(UiStyle.Gold, 0.75f)); if (!known) c.DrawDashedLine(new Vector2(x, y + 5 * k), new Vector2(x + w, y + 5 * k), UiStyle.Gold, 1.6f * k, 5 * k); x += w + Wide(" ", px, 650); } if (!v.Text.EndsWith(' ')) x -= Wide(" ", px, 650); } else { c.DrawString(UiStyle.Font(650), new Vector2(x, y), v.Text, HorizontalAlignment.Left, -1, px, UiStyle.Bone); x += Wide(v.Text, px, 650); }
        if (v.Text.Length == 0) c.DrawString(UiStyle.Font(600), new Vector2(left + 8 * k, y), "Type a thing", HorizontalAlignment.Left, -1, px, new Color(UiStyle.Bone, 0.35f)); if (UiSettings.LessMotion || Time.GetTicksMsec() / 500 % 2 == 0) c.DrawRect(new Rect2(x + 2 * k, y - 0.8f * px, 2 * k, px), UiStyle.Lure);
        if (cost.Length > 0) c.DrawString(UiStyle.Font(800), new Vector2(box.End.X - 16 * k - Wide(cost, small, 800), box.Position.Y + box.Size.Y / 2 + 0.36f * small), cost, HorizontalAlignment.Left, -1, small, can ? UiStyle.Gold : Bad); Charge(c, k, new Rect2(box.Position.X + 6 * k, box.End.Y - 6 * k, box.Size.X - 12 * k, 3 * k), v, 1);
    }
    static void Long(CanvasItem c, float k, Rect2 box, MakerWords v)
    {
        c.DrawStyleBox(UiStyle.Box(UiStyle.Night, 4, v.Refused > 0 ? Bad : UiStyle.Lure, 2), box); int px = Math.Max(10, (int)(17 * k)); float room = box.Size.X - 90 * k; string one = "", two = ""; do { one = two = ""; foreach (var w in v.Text.Split(' ')) if (two.Length == 0 && Wide(one + " " + w, px, 650) <= room) one += (one.Length > 0 ? " " : "") + w; else two += (two.Length > 0 ? " " : "") + w; } while (Wide(two, px, 650) > room && --px > 8);
        float x = box.Position.X + 16 * k, y = box.Position.Y + 26 * k; var f = UiStyle.Font(650); c.DrawString(f, new Vector2(x, y), one, HorizontalAlignment.Left, -1, px, UiStyle.Bone); c.DrawString(f, new Vector2(x, y + 24 * k), two, HorizontalAlignment.Left, -1, px, UiStyle.Bone); if (UiSettings.LessMotion || Time.GetTicksMsec() / 500 % 2 == 0) c.DrawRect(new Rect2(x + Wide(two, px, 650) + 2 * k, y + 24 * k - 0.8f * px, 2 * k, px), UiStyle.Lure);
        if (v.Cost > 0) { string cost = $"{v.Cost}"; c.DrawString(UiStyle.Font(800), new Vector2(box.End.X - 16 * k - Wide(cost, px, 800), y + 12 * k), cost, HorizontalAlignment.Left, -1, px, v.Price <= v.Charge ? UiStyle.Gold : Bad); } Charge(c, k, new Rect2(box.Position.X + 6 * k, box.End.Y - 6 * k, box.Size.X - 12 * k, 3 * k), v, 1);
    }
    /// <summary>What there is; the pale end is what this thing would take.</summary>
    static void Charge(CanvasItem c, float k, Rect2 r, MakerWords v, float a)
    {
        c.DrawRect(r, new Color(0, 0, 0, 0.5f * a)); float have = Mathf.Clamp(v.Charge, 0, 1), take = v.Typing || v.Wheel ? Mathf.Clamp(v.Price, 0, 1) : 0; bool can = v.Price <= v.Charge || take == 0; c.DrawRect(new Rect2(r.Position, new Vector2(r.Size.X * have, r.Size.Y)), v.Refused > 0 || !can ? new Color(Bad, a) : new Color(UiStyle.Lure, a)); if (take > 0 && can) c.DrawRect(new Rect2(r.Position + new Vector2(r.Size.X * (have - take), 0), new Vector2(r.Size.X * take, r.Size.Y)), new Color(1, 1, 1, 0.75f * a));
    }
    static void Offers(CanvasItem c, float k, float mid, float y, float room, MakerWords v)
    {
        if (v.Offers.Count == 0 || v.Offers[0] == v.Text.Trim() /* that is typed already */) return; int n = Math.Min(3, v.Offers.Count), px = Math.Max(9, (int)(Block.Px(14) * k)); float gap = 14 * k; string key = "Tab"; float Line() { float w = Glyph.Wide(key, px) + 8 * k; for (int i = 0; i < n; i++) w += Wide(v.Offers[i], px, i == 0 ? 750 : 600) + (i > 0 ? gap : 0); return w; } while (n > 1 && Line() > room) n--;
        float x = mid - Line() / 2; Glyph.Draw(c, key, x, y - 0.36f * px, px); x += Glyph.Wide(key, px) + 8 * k; for (int i = 0; i < n; i++) { Say(c, x, y, v.Offers[i], px, i == 0 ? 750 : 600, i == 0 ? UiStyle.Bone : new Color(UiStyle.Bone, 0.6f)); x += Wide(v.Offers[i], px, i == 0 ? 750 : 600) + gap; }
    }
    /// <summary>The key and the verb over the thing; at the edge of the picture when the thing is outside it, never on the panels.</summary>
    static void Deed(CanvasItem c, Vector2 z, float k, MakerWords v)
    {
        string key = UiSettings.Label(v.Key); int px = Math.Max(10, (int)(Block.Px(17) * k)); float g = Glyph.Wide(key, (int)(0.9f * px)), w = g + 9 * k + Wide(v.Verb, px, 800), more = 0; string click = UiSettings.Label(v.SecondKey); if (v.Second.Length > 0) more = 18 * k + Glyph.Wide(click, (int)(0.9f * px)) + 9 * k + Wide(v.Second, px, 800); float all = w + more, h = 36 * k; var at = new Vector2(Mathf.Clamp(v.At.X, all / 2 + 24 * k, z.X - all / 2 - 24 * k), Mathf.Clamp(v.At.Y, 210 * k, z.Y - 150 * k)); if (at.X > z.X - 230 * k - all / 2) at.Y = Mathf.Min(at.Y, z.Y - 240 * k); /* the map */ if (Mathf.Abs(at.X - z.X / 2) < all / 2 + 40 * k && at.Y > 0.42f * z.Y) at.X = z.X / 2 + (v.At.X < z.X / 2 ? -1 : 1) * (all / 2 + 52 * k); /* beside the person, never on him */ foreach (var r in v.Avoid) if (new Rect2(at.X - all / 2 - 12 * k, at.Y - h, all + 24 * k, h + 8 * k).Intersects(r)) at.Y = r.End.Y + h + 4 * k; if (v.InHand) at = new Vector2(36 * k + all / 2, z.Y - 34 * k);
        c.DrawStyleBox(UiStyle.Box(UiStyle.Night, 4, new Color(UiStyle.Bone, 0.2f)), new Rect2(at.X - all / 2 - 12 * k, at.Y - h, all + 24 * k, h)); float x = at.X - all / 2, y = at.Y - h / 2; Glyph.Draw(c, key, x, y, (int)(0.9f * px)); c.DrawString(UiStyle.Font(800), new Vector2(x + g + 9 * k, y + 0.36f * px), v.Verb, HorizontalAlignment.Left, -1, px, Colors.White); if (more > 0) { x += w + 18 * k; Glyph.Draw(c, click, x, y, (int)(0.9f * px)); c.DrawString(UiStyle.Font(800), new Vector2(x + Glyph.Wide(click, (int)(0.9f * px)) + 9 * k, y + 0.36f * px), v.Second, HorizontalAlignment.Left, -1, px, Colors.White); }
        if (!v.InHand) c.DrawColoredPolygon(new[] { at + new Vector2(-7 * k, 0), at + new Vector2(7 * k, 0), at + new Vector2(0, 8 * k) }, UiStyle.Night);
    }
    /// <summary>The wheel stands round the person and leaves the middle free; the word pointed at is written at the top, with its price.</summary>
    static void Wheel(CanvasItem c, Vector2 z, float k, MakerWords v)
    {
        var o = new Vector2(z.X / 2, 0.55f * z.Y); var r = new Vector2(250 * k, Mathf.Min(150 * k, 0.27f * z.Y)); for (int i = 0; i < v.Ring.Count; i++)
        {
            var p = o + Vector2.FromAngle(Mathf.Tau * i / v.Ring.Count - Mathf.Pi / 2) * r; bool on = i == v.Pick; int px = Math.Max(10, (int)((on ? 20 : 17) * k)); float w = Wide(v.Ring[i], px, on ? 800 : 650); c.DrawStyleBox(UiStyle.Box(UiStyle.Night, 4, on ? UiStyle.Lure : new Color(UiStyle.Bone, 0.14f), on ? 2 : 1), new Rect2(p.X - w / 2 - 12 * k, p.Y - 17 * k, w + 24 * k, 34 * k)); c.DrawString(UiStyle.Font(on ? 800 : 650), new Vector2(p.X - w / 2, p.Y + 0.36f * px), v.Ring[i], HorizontalAlignment.Left, -1, px, on ? Colors.White : UiStyle.Bone);
        }
        var box = Field(z); string t = v.Pick >= 0 && v.Pick < v.Ring.Count ? v.Ring[v.Pick] : "Point at a thing, then let go"; string cost = v.Pick >= 0 && v.Cost > 0 ? $"   {v.Cost}" : ""; bool can = v.Price <= v.Charge; int big = Px(k, v.Pick >= 0 ? 24 : 17, t + cost, 800, box.Size.X); float all = Wide(t + cost, big, 800); Say(c, z.X / 2 - all / 2, box.Position.Y + 30 * k, t, big, 800, UiStyle.Bone); if (cost.Length > 0) Say(c, z.X / 2 - all / 2 + Wide(t, big, 800), box.Position.Y + 30 * k, cost, big, 800, can ? UiStyle.Gold : Bad); Charge(c, k, new Rect2(z.X / 2 - 110 * k, box.End.Y + 2 * k, 220 * k, 5 * k), v, 1);
    }
}
