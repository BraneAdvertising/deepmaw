using Godot;
using System;
using System.Collections.Generic;

namespace Deepmaw.Ui;

/// <summary>What the maker's screen has to show, in plain words and numbers: filled by game/Modes/MakerPanel.cs, drawn by MakerHud. Nothing here knows the rules.</summary>
public sealed class MakerWords
{
    public bool Typing, Wheel, Pad, /* other words stand there now */ Hush; public string Text = "";
    /// <summary>What it costs (0: nothing understood yet) and what there is, both as shares of a full charge; Cost: the number that is written.</summary>
    public float Price, Charge = 1; public int Cost;
    /// <summary>1 to 0 after something was refused.</summary>
    public float Refused;
    /// <summary>The words as typed; false: this one was not understood. Empty: not known which.</summary>
    public readonly List<(string Word, bool Known)> Parts = new();
    /// <summary>What will stand there in plain words ("": just what is typed); the last phrase, while the line is empty; the letters of a gamepad, or null. Offers for Tab.</summary>
    public string Meant = "", Before = ""; public Deepmaw.Core.Modes.LetterBoard Board; public string Note = ""; public IReadOnlyList<string> Offers = Array.Empty<string>();
    /// <summary>The wheel: its words, which one is pointed at.</summary>
    public IReadOnlyList<string> Ring = Array.Empty<string>(); public int Pick = -1;
    /// <summary>The thing just made, and an answer of the game; Seconds: how long they still stand.</summary>
    public string Goal = "", Made = "", Said = ""; public float MadeFor, SaidFor;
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
        if (v.Typing) { if (Rows(k, box, v) == 2) { box.Size += new Vector2(0, 24 * k); under += 24 * k; } Line(c, k, box, v); /* first what will stand there, then how it could go on, then the phrase before */ string t = v.SaidFor > 0 && (v.Text.Length == 0 || v.Refused > 0) ? v.Said : v.Meant; float row = Math.Max(26 * k, 1.95f * Block.Px(15) * k); if (t.Length > 0) { int px = Px(k, 16, t, 700, room - 28 * k); float w = Wide(t, px, 700); c.DrawStyleBox(UiStyle.Box(UiStyle.Night, 4), new Rect2(mid - w / 2 - 12 * k, under - 1.25f * px, w + 24 * k, 1.75f * px)); Say(c, mid, under, t, px, 700, v.Parts.Exists(static q => !q.Known) ? UiStyle.Gold : UiStyle.Bone, 0); under += row + 2 * k; }
            if (Offers(c, k, mid, under, room, v)) under += row; if (v.Before.Length > 0) { string key = v.Board != null ? "LB" : "\u2191"; if (v.Board != null) key = UiSettings.PadName((int)JoyButton.LeftShoulder); int px = Px(k, 14, v.Before, 600, room - 60 * k); float g = Glyph.Wide(key, px), x = mid - (g + 8 * k + Wide(v.Before + ", again", px, 600)) / 2; c.DrawStyleBox(UiStyle.Box(UiStyle.Night, 4), new Rect2(x - 10 * k, under - 1.3f * px, g + 28 * k + Wide(v.Before + ", again", px, 600), 1.85f * px)); Glyph.Draw(c, key, x, under - 0.36f * px, px); Say(c, x + g + 8 * k, under, v.Before + ", again", px, 600, new Color(UiStyle.Bone, 0.8f)); } if (v.Board != null) Board(c, z, k, v); return; }
        if (v.Hush) return;
        /* one sentence at a time: what the game answers, else what was made, else how to begin */
        float y = box.Position.Y + 30 * k; if (v.SaidFor > 0) { int px = Px(k, 17, v.Said, 750, room); float w = Wide(v.Said, px, 750); if (v.SaidFor > 0.5f) c.DrawStyleBox(UiStyle.Box(UiStyle.Night, 4), new Rect2(mid - w / 2 - 12 * k, y - 1.3f * px, w + 24 * k, 1.85f * px)); Say(c, mid, y, v.Said, px, 750, new Color(UiStyle.Gold, Mathf.Min(1, v.SaidFor)), 0); } else if (v.MadeFor > 0) { string t = $"\u201c{v.Made}\u201d"; Say(c, mid, y, t, Px(k, 24, t, 800, room), 800, new Color(UiStyle.Bone, Mathf.Min(1, 1.5f * v.MadeFor)), 0); }
        else if (!v.Began) { if (v.Goal.Length > 0) { int gp = Px(k, 26, v.Goal, 900, room); Say(c, mid, y + 4 * k, v.Goal, gp, 900, Colors.White, 0); y += 44 * k; } string key = v.Pad ? UiSettings.Label("guard") : "T", t = !v.First ? "Make something" : v.Pad ? "Spell a thing, and it is there" : "Type anything, and it is there: a piano, glue, a winged ladder"; int px = Px(k, 17, t, 700, room); string wheel = v.Pad ? UiSettings.Label("breath") : "", two = v.Pad ? "hold: a wheel of things" : ""; float g = Glyph.Wide(key, (int)(0.9f * px)), h = v.Pad ? Glyph.Wide(wheel, (int)(0.9f * px)) : 0, more = v.Pad ? 22 * k + h + 8 * k + Wide(two, px, 700) : 0, w = g + 10 * k + Wide(t, px, 700) + more; c.DrawStyleBox(UiStyle.Box(UiStyle.Night, 4), new Rect2(mid - w / 2 - 14 * k, y - 26 * k, w + 28 * k, 38 * k)); Glyph.Draw(c, key, mid - w / 2, y - 7 * k, (int)(0.9f * px)); Say(c, mid - w / 2 + g + 10 * k, y, t, px, 700, UiStyle.Bone); if (v.Pad) { float x = mid + w / 2 - more + 22 * k; Glyph.Draw(c, wheel, x, y - 7 * k, (int)(0.9f * px)); Say(c, x + h + 8 * k, y, two, px, 700, UiStyle.Bone); } }
        /* the charge only while it tells something: after making, when refused, until it is full again */
        float show = Mathf.Clamp(3 - v.Still, 0, 1); if (v.Refused > 0) show = 1; if (show > 0) { Charge(c, k, new Rect2(mid - 110 * k, box.End.Y + 2 * k, 220 * k, 5 * k), v, show); string left = $"Charge {Mathf.RoundToInt(100 * v.Charge)}"; int sp = Px(k, 13, left, 700, room); Say(c, mid, box.End.Y + 9 * k + sp, left, sp, 700, new Color(UiStyle.Bone, 0.8f * show), 0); }
    }
    /// <summary>A long phrase goes on in a second line, and the field is higher by it.</summary>
    static int Rows(float k, Rect2 box, MakerWords v) => v.Typing && Wide(v.Text, Math.Max(11, (int)(17 * k)), 650) > box.Size.X - 150 * k ? 2 : 1;
    static void Line(CanvasItem c, float k, Rect2 box, MakerWords v)
    {
        if (Rows(k, box, v) == 2) { Long(c, k, box, v); return; }
        c.DrawStyleBox(UiStyle.Box(UiStyle.Night, 4, v.Refused > 0 ? Bad : UiStyle.Lure, 2), box); string cost = v.Cost > 0 ? v.Board != null ? $"takes {v.Cost} of {Mathf.RoundToInt(100 * v.Charge)}" : $"make: takes {v.Cost} of {Mathf.RoundToInt(100 * v.Charge)}" : ""; bool can = v.Price <= v.Charge; int px = Math.Max(11, (int)(23 * k)), small = Math.Max(10, (int)(15 * k)); float enter = v.Board == null && v.Cost > 0 ? Glyph.Wide("Enter", (int)(0.85f * small)) + 7 * k : 0, left = box.Position.X + 16 * k, room = box.Size.X - 32 * k - (cost.Length > 0 ? Wide(cost, small, 800) + enter + 14 * k : 0) - 6 * k; while (px > 10 && Wide(v.Text, px, 650) > room) px--; float y = box.Position.Y + box.Size.Y / 2 + 0.36f * px, x = left;
        /* word by word: what is not understood is told where it stands */
        x = Run(c, k, x, y, px, v.Text, v, 0);
        if (v.Text.Length == 0) c.DrawString(UiStyle.Font(600), new Vector2(left + 8 * k, y), v.Board != null ? "Spell a thing" : "Type a thing", HorizontalAlignment.Left, -1, px, new Color(UiStyle.Bone, 0.35f)); if (UiSettings.LessMotion || Time.GetTicksMsec() / 500 % 2 == 0) c.DrawRect(new Rect2(x + 2 * k, y - 0.8f * px, 2 * k, px), UiStyle.Lure);
        if (enter > 0) Glyph.Draw(c, "Enter", box.End.X - 16 * k - Wide(cost, small, 800) - enter, box.Position.Y + box.Size.Y / 2, (int)(0.85f * small)); if (cost.Length > 0) c.DrawString(UiStyle.Font(800), new Vector2(box.End.X - 16 * k - Wide(cost, small, 800), box.Position.Y + box.Size.Y / 2 + 0.36f * small), cost, HorizontalAlignment.Left, -1, small, can ? UiStyle.Gold : Bad); Charge(c, k, new Rect2(box.Position.X + 6 * k, box.End.Y - 6 * k, box.Size.X - 12 * k, 3 * k), v, 1);
    }
    /// <summary>Words of the line; from: which one of the phrase comes first. What is not understood is told where it stands. Gives back where the next letter goes.</summary>
    static float Run(CanvasItem c, float k, float x, float y, int px, string s, MakerWords v, int from)
    {
        var f = UiStyle.Font(650); float gap = Wide(" ", px, 650); int n = from; foreach (string word in s.Split(' ')) { if (word.Length > 0) { bool known = n >= v.Parts.Count || v.Parts[n].Known; n++; float w = Wide(word, px, 650); c.DrawString(f, new Vector2(x, y), word, HorizontalAlignment.Left, -1, px, known ? UiStyle.Bone : UiStyle.Gold); if (!known) c.DrawDashedLine(new Vector2(x, y + 5 * k), new Vector2(x + w, y + 5 * k), UiStyle.Gold, Math.Max(1.5f, 2 * k), 5 * k); x += w; } x += gap; } return x - gap;
    }
    static void Long(CanvasItem c, float k, Rect2 box, MakerWords v)
    {
        c.DrawStyleBox(UiStyle.Box(UiStyle.Night, 4, v.Refused > 0 ? Bad : UiStyle.Lure, 2), box); int px = Math.Max(10, (int)(17 * k)); float room = box.Size.X - 120 * k; string one = "", two = ""; do { one = two = ""; foreach (var w in v.Text.Split(' ')) if (two.Length == 0 && Wide(one + " " + w, px, 650) <= room) one += (one.Length > 0 ? " " : "") + w; else two += (two.Length > 0 ? " " : "") + w; } while (Wide(two, px, 650) > room && --px > 8);
        float x = box.Position.X + 16 * k, y = box.Position.Y + 26 * k; Run(c, k, x, y, px, one, v, 0); Run(c, k, x, y + 24 * k, px, two, v, one.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length); if (UiSettings.LessMotion || Time.GetTicksMsec() / 500 % 2 == 0) c.DrawRect(new Rect2(x + Wide(two, px, 650) + 2 * k, y + 24 * k - 0.8f * px, 2 * k, px), UiStyle.Lure);
        if (v.Cost > 0) { string cost = $"costs {v.Cost}"; c.DrawString(UiStyle.Font(800), new Vector2(box.End.X - 16 * k - Wide(cost, px, 800), y + 12 * k), cost, HorizontalAlignment.Left, -1, px, v.Price <= v.Charge ? UiStyle.Gold : Bad); } Charge(c, k, new Rect2(box.Position.X + 6 * k, box.End.Y - 6 * k, box.Size.X - 12 * k, 3 * k), v, 1);
    }
    /// <summary>What there is; the pale end is what this thing would take.</summary>
    static void Charge(CanvasItem c, float k, Rect2 r, MakerWords v, float a)
    {
        c.DrawRect(r, new Color(0, 0, 0, 0.5f * a)); float have = Mathf.Clamp(v.Charge, 0, 1), take = v.Typing || v.Wheel ? Mathf.Clamp(v.Price, 0, 1) : 0; bool can = v.Price <= v.Charge || take == 0; c.DrawRect(new Rect2(r.Position, new Vector2(r.Size.X * have, r.Size.Y)), v.Refused > 0 || !can ? new Color(Bad, a) : new Color(UiStyle.Lure, a)); if (take > 0 && can) c.DrawRect(new Rect2(r.Position + new Vector2(r.Size.X * (have - take), 0), new Vector2(r.Size.X * take, r.Size.Y)), new Color(1, 1, 1, 0.75f * a));
    }
    static bool Offers(CanvasItem c, float k, float mid, float y, float room, MakerWords v)
    {
        if (v.Offers.Count == 0) return false; var o = new string[Math.Min(3, v.Offers.Count)]; for (int i = 0; i < o.Length; i++) o[i] = Deepmaw.Core.Modes.Typed.Tail(v.Text, v.Offers[i]); int n = Math.Min(3, v.Offers.Count), px = Math.Max(9, (int)(Block.Px(14) * k)); float gap = 14 * k; string key = v.Board != null ? UiSettings.PadName((int)JoyButton.RightShoulder) : "Tab"; float Line() { float w = Glyph.Wide(key, px) + 8 * k; for (int i = 0; i < n; i++) w += Wide(o[i], px, i == 0 ? 750 : 600) + (i > 0 ? gap : 0); return w; } while (n > 1 && Line() > room) n--;
        float x = mid - Line() / 2; c.DrawStyleBox(UiStyle.Box(UiStyle.Night, 4), new Rect2(x - 10 * k, y - 1.3f * px, Line() + 20 * k, 1.85f * px)); Glyph.Draw(c, key, x, y - 0.36f * px, px); x += Glyph.Wide(key, px) + 8 * k; for (int i = 0; i < n; i++) { Say(c, x, y, o[i], px, i == 0 ? 750 : 600, i == 0 ? UiStyle.Bone : new Color(UiStyle.Bone, 0.8f)); x += Wide(o[i], px, i == 0 ? 750 : 600) + gap; } return true;
    }
    /// <summary>The letters for a gamepad, at the foot of the picture; each word key shows the button that does the same from everywhere.</summary>
    public static Rect2 BoardAt(Vector2 z) { float k = K(z); return new Rect2(z.X / 2 - 212 * k, z.Y - 184 * k, 424 * k, 172 * k); }
    static void Board(CanvasItem c, Vector2 z, float k, MakerWords v)
    {
        var b = BoardAt(z); c.DrawStyleBox(UiStyle.Box(UiStyle.Night, 6), b); float one = 40 * k, mid = z.X / 2; var rows = Deepmaw.Core.Modes.LetterBoard.Rows; var keys = new[] { JoyButton.Y, JoyButton.X, (JoyButton)(-1), JoyButton.B };
        for (int r = 0; r < rows.Length; r++) for (int i = 0; i < rows[r].Length; i++)
        {
            bool on = v.Board.Row == r && v.Board.Col == i; float w = one * Deepmaw.Core.Modes.LetterBoard.Wide(r), x = mid + one * Deepmaw.Core.Modes.LetterBoard.Mid(r, i), y = b.Position.Y + 6 * k + (r + 0.5f) * one; c.DrawStyleBox(UiStyle.Box(on ? UiStyle.Lure : new Color(1, 1, 1, 0.07f), 4), new Rect2(x - w / 2 + 2 * k, y - one / 2 + 2 * k, w - 4 * k, one - 4 * k)); string s = r < 3 ? rows[r][i].ToUpperInvariant() : rows[r][i]; int px = Math.Max(9, (int)((r < 3 ? 20 : 15) * k)); var col = on ? UiStyle.Night with { A = 1 } : UiStyle.Bone; string key = r < 3 ? "" : keys[i] < 0 ? UiSettings.PadName(UiSettings.Trigger + (int)JoyAxis.TriggerRight) : UiSettings.PadName((int)keys[i]); float g = key == "" ? 0 : Glyph.Wide(key, (int)(0.85f * px)) + 6 * k, left = x - (g + Wide(s, px, 750)) / 2; if (g > 0) Glyph.Draw(c, key, left, y, (int)(0.85f * px)); c.DrawString(UiStyle.Font(750), new Vector2(left + g, y + 0.36f * px), s, HorizontalAlignment.Left, -1, px, col);
        }
    }
    /// <summary>The key and the verb over the thing; at the edge of the picture when the thing is outside it, never on the panels.</summary>
    static void Deed(CanvasItem c, Vector2 z, float k, MakerWords v)
    {
        string key = UiSettings.Label(v.Key); int px = Math.Max(10, (int)(Block.Px(17) * k)); float g = Glyph.Wide(key, (int)(0.9f * px)), w = g + 9 * k + Wide(v.Verb, px, 800), more = 0; string click = UiSettings.Label(v.SecondKey); if (v.Second.Length > 0) more = 18 * k + Glyph.Wide(click, (int)(0.9f * px)) + 9 * k + Wide(v.Second, px, 800); float all = w + more, h = 36 * k; var at = new Vector2(Mathf.Clamp(v.At.X, all / 2 + 24 * k, z.X - all / 2 - 24 * k), Mathf.Clamp(v.At.Y, 210 * k, z.Y - 150 * k)); if (at.X > z.X - 230 * k - all / 2) at.Y = Mathf.Min(at.Y, z.Y - 240 * k); /* the map */ if (Mathf.Abs(at.X - z.X / 2) < all / 2 + 40 * k && at.Y > 0.42f * z.Y) at.X = z.X / 2 + (v.At.X < z.X / 2 ? -1 : 1) * (all / 2 + 52 * k); /* beside the person, never on him */ foreach (var r in v.Avoid) if (new Rect2(at.X - all / 2 - 12 * k, at.Y - h, all + 24 * k, h + 8 * k).Intersects(r)) at.Y = r.End.Y + h + 4 * k; if (v.InHand) at = new Vector2(36 * k + all / 2, z.Y - 34 * k);
        c.DrawStyleBox(UiStyle.Box(UiStyle.Night, 4, new Color(UiStyle.Bone, 0.2f)), new Rect2(at.X - all / 2 - 12 * k, at.Y - h, all + 24 * k, h)); float x = at.X - all / 2, y = at.Y - h / 2; Glyph.Draw(c, key, x, y, (int)(0.9f * px)); c.DrawString(UiStyle.Font(800), new Vector2(x + g + 9 * k, y + 0.36f * px), v.Verb, HorizontalAlignment.Left, -1, px, Colors.White); if (more > 0) { x += w + 18 * k; Glyph.Draw(c, click, x, y, (int)(0.9f * px)); c.DrawString(UiStyle.Font(800), new Vector2(x + Glyph.Wide(click, (int)(0.9f * px)) + 9 * k, y + 0.36f * px), v.Second, HorizontalAlignment.Left, -1, px, Colors.White); }
        if (!v.InHand) c.DrawColoredPolygon(new[] { at + new Vector2(-7 * k, 0), at + new Vector2(7 * k, 0), at + new Vector2(0, 8 * k) }, UiStyle.Night);
    }
    /// <summary>A ring round the person: the middle stays clear and the street round it in view. The word pointed at and its price at the top, how to choose and how to leave below.</summary>
    static void Wheel(CanvasItem c, Vector2 z, float k, MakerWords v)
    {
        var box = Field(z); float top = box.End.Y + 14 * k, low = z.Y - 58 * k; var o = new Vector2(z.X / 2, (top + low) / 2); var r = new Vector2(Mathf.Min(320 * k, z.X / 2 - 212 * k), Mathf.Min(196 * k, (low - top) / 2)); const float hole = 0.48f; int n = v.Ring.Count; if (n == 0) return;
        for (int i = 0; i < n; i++)
        {
            bool on = i == v.Pick; float mid = Mathf.Tau * i / n - Mathf.Pi / 2, half = Mathf.Pi / n - 0.012f; const int steps = 10; var p = new Vector2[2 * steps + 2]; for (int j = 0; j <= steps; j++) { var d = Vector2.FromAngle(mid + half * (2f * j / steps - 1)); p[j] = o + d * r * (on ? 1.04f : 1); p[2 * steps + 1 - j] = o + d * r * hole; }
            c.DrawColoredPolygon(p, on ? new Color(UiStyle.Bone, 0.95f) : new Color(UiStyle.Night, 0.8f)); var rim = new Vector2[2 * steps + 3]; p.CopyTo(rim, 0); rim[^1] = p[0]; c.DrawPolyline(rim, on ? UiStyle.Lure : new Color(UiStyle.Bone, 0.22f), on ? 3 * k : 1, true);
            /* the word in one line or two, as large as its piece allows */
            var at = o + Vector2.FromAngle(mid) * r * 0.745f; float room = Mathf.Min(0.42f * r.X, 150 * k); string one = v.Ring[i], two = ""; int px = Math.Max(9, (int)(Block.Px(18) * k)); if (Wide(one, px, 750) > room && one.LastIndexOf(' ') > 0) { int cut = one.IndexOf(' ', one.Length / 3); if (cut < 0) cut = one.LastIndexOf(' '); two = one[(cut + 1)..]; one = one[..cut]; } while (px > 9 && Mathf.Max(Wide(one, px, 750), Wide(two, px, 750)) > room) px--; var ink = on ? UiStyle.Ink : UiStyle.Bone; float y = at.Y + 0.36f * px - (two.Length > 0 ? 0.6f * px : 0);
            foreach (string w in new[] { one, two }) { c.DrawString(UiStyle.Font(750), new Vector2(at.X - Wide(w, px, 750) / 2, y), w, HorizontalAlignment.Left, -1, px, ink); y += 1.2f * px; }
            if (!v.Pad) { string key = $"{i + 1}"; int sp = Math.Max(9, (int)(12 * k)); var q = o + Vector2.FromAngle(mid) * r * 0.56f; c.DrawString(UiStyle.Font(700), new Vector2(q.X - Wide(key, sp, 700) / 2, q.Y + 0.36f * sp), key, HorizontalAlignment.Left, -1, sp, new Color(ink, 0.65f)); }
        }
        bool some = v.Pick >= 0 && v.Pick < n, can = v.Price <= v.Charge; int have = Mathf.RoundToInt(100 * v.Charge); string t = some ? v.Ring[v.Pick] : v.Pad ? "Point with the right stick" : "Point at a thing", cost = !some || v.Cost == 0 ? "" : can ? $"takes {v.Cost} of your {have} charge" : $"takes {v.Cost}, you have {have}"; int big = Px(k, 24, t, 850, 0.55f * box.Size.X), sm = Px(k, 15, cost, 700, 0.42f * box.Size.X); float gap = cost.Length > 0 ? 14 * k : 0, all = Wide(t, big, 850) + gap + Wide(cost, sm, 700), x = z.X / 2 - all / 2, line = box.Position.Y + 26 * k;
        var plate = new Rect2(x - 18 * k, box.Position.Y - 6 * k, all + 36 * k, 50 * k); c.DrawStyleBox(UiStyle.Box(UiStyle.Night, 4), plate); c.DrawString(UiStyle.Font(850), new Vector2(x, line), t, HorizontalAlignment.Left, -1, big, some ? Colors.White : UiStyle.Bone); if (cost.Length > 0) c.DrawString(UiStyle.Font(700), new Vector2(x + Wide(t, big, 850) + gap, line), cost, HorizontalAlignment.Left, -1, sm, can ? UiStyle.Gold : Bad); Charge(c, k, new Rect2(plate.Position.X + 8 * k, plate.End.Y - 9 * k, plate.Size.X - 16 * k, 4 * k), v, 1);
        /* one line: how it is made, how one leaves */
        string hold = UiSettings.Label("breath"), away = v.Pad ? UiSettings.PadName((int)JoyButton.B) : "Esc", make = some ? "let go: make it" : "let go: nothing", leave = "leave"; int hp = Math.Max(10, (int)(Block.Px(16) * k)), gp = (int)(0.9f * hp); float g1 = Glyph.Wide(hold, gp), g2 = Glyph.Wide(away, gp), full = g1 + 8 * k + Wide(make, hp, 750) + 26 * k + g2 + 8 * k + Wide(leave, hp, 750), hx = z.X / 2 - full / 2, hy = z.Y - 32 * k; c.DrawStyleBox(UiStyle.Box(UiStyle.Night, 4), new Rect2(hx - 14 * k, hy - 18 * k, full + 28 * k, 36 * k));
        Glyph.Draw(c, hold, hx, hy, gp); hx += g1 + 8 * k; c.DrawString(UiStyle.Font(750), new Vector2(hx, hy + 0.36f * hp), make, HorizontalAlignment.Left, -1, hp, UiStyle.Bone); hx += Wide(make, hp, 750) + 26 * k; Glyph.Draw(c, away, hx, hy, gp); c.DrawString(UiStyle.Font(750), new Vector2(hx + g2 + 8 * k, hy + 0.36f * hp), leave, HorizontalAlignment.Left, -1, hp, UiStyle.Bone);
    }
}
