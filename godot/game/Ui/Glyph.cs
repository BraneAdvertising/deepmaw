using Godot;

namespace Deepmaw.Ui;

/// <summary>A key, a mouse button or a gamepad button as a picture, for whichever device was used last (UiSettings.PadInUse). Everything is drawn here: no picture files, no marks of a maker.</summary>
public static class Glyph
{
    static readonly StyleBoxFlat Cap = UiStyle.Box(UiStyle.Bone, 3); static readonly Color Dark = new("0d1b22"), Ring = new(UiStyle.Bone, 0.85f);
    static bool Round(string t) => t is "A" or "B" or "X" or "Y" or "\u2715" or "\u25cb" or "\u25a1" or "\u25b3" || Stick(t) || Arrow(t); static bool Stick(string t) => t is "LS" or "RS" or "L3" or "R3" or "Left stick" or "Right stick"; static bool Arrow(string t) => t is "\u2190" or "\u2191" or "\u2192" or "\u2193"; static bool Mouse(string t) => t is "Left click" or "Mouse";
    static float Text(string t, int px) => UiStyle.Font(850).GetStringSize(t, HorizontalAlignment.Left, -1, px).X;
    /// <summary>px: the size of the letters. The picture is 1.7 times as high.</summary>
    public static float Wide(string t, int px) { if (t.Length == 0) return 0; float h = 1.7f * px; return UiSettings.PadInUse ? Round(t) ? h : t == "Start" ? 1.5f * h : Mathf.Max(1.35f * h, Text(t, px) + 0.9f * px) : Mouse(t) ? 0.78f * h : Mathf.Max(h, Text(t, px) + 0.9f * px); }
    /// <summary>x: its left side, y: its middle.</summary>
    public static void Draw(CanvasItem c, string t, float x, float y, int px)
    {
        if (t.Length == 0) return; float w = Wide(t, px), h = 1.7f * px; var m = new Vector2(x + w / 2, y); void Letters(string s, Color k, int size, Vector2 at) => c.DrawString(UiStyle.Font(850), new Vector2(at.X - Text(s, size) / 2, at.Y + size * 0.36f), s, HorizontalAlignment.Left, -1, size, k); void Disc(float r, Color k) => c.DrawCircle(m, r, k, true, -1, true);
        if (!UiSettings.PadInUse)
        {
            if (!Mouse(t)) { c.DrawStyleBox(Cap, new Rect2(x, y - h / 2, w, h)); Letters(t, UiStyle.Ink, px, m); return; }
            var body = UiStyle.Box(UiStyle.Bone, (int)(w / 2)); c.DrawStyleBox(body, new Rect2(x, y - h / 2, w, h)); if (t == "Left click") { var left = UiStyle.Box(new Color("0a7fa0"), 0); left.CornerRadiusTopLeft = (int)(w / 2); c.DrawStyleBox(left, new Rect2(x + 1, y - h / 2 + 1, w / 2 - 1, h * 0.42f)); } c.DrawLine(new(m.X, y - h / 2), new(m.X, y - h * 0.08f), UiStyle.Ink, 1.5f); c.DrawLine(new(x, y - h * 0.08f), new(x + w, y - h * 0.08f), UiStyle.Ink, 1.5f); if (t == "Mouse") c.DrawRect(new Rect2(m.X - 1.5f, y - h * 0.34f, 3, h * 0.17f), UiStyle.Ink); return;
        }
        float r = h / 2; if (Stick(t))
        {
            bool press = t.Length == 2; Disc(r, Dark); c.DrawArc(m, r - 1, 0, Mathf.Tau, 32, Ring, 1.6f, true); Disc(r * 0.62f, Ring); Letters(t[..1], Dark, (int)(px * 0.85f), m); if (press) return; for (int i = 0; i < 4; i++) { var d = Vector2.FromAngle(i * Mathf.Pi / 2); var o = m + d * r * 0.98f; c.DrawColoredPolygon(new[] { o + d * r * 0.28f, o + d.Orthogonal() * r * 0.24f, o - d.Orthogonal() * r * 0.24f }, Ring); } return;
        }
        if (Arrow(t)) { float a = r * 0.36f; c.DrawRect(new Rect2(m.X - a, m.Y - r, 2 * a, 2 * r), Ring); c.DrawRect(new Rect2(m.X - r, m.Y - a, 2 * r, 2 * a), Ring); var d = t switch { "\u2190" => Vector2.Left, "\u2191" => Vector2.Up, "\u2192" => Vector2.Right, _ => Vector2.Down }; var o = m + d * (r - a); c.DrawRect(new Rect2(o.X - a, o.Y - a, 2 * a, 2 * a), new Color("0a7fa0")); return; }
        if (Round(t))
        {
            var k = t switch { "A" => new Color("7be35a"), "B" or "\u25cb" => new Color("ff6f62"), "X" or "\u2715" => new Color("6fb4ff"), "Y" => new Color("ffd24a"), "\u25a1" => new Color("f29ad6"), _ => new Color("63e0b4") }; Disc(r, Dark); c.DrawArc(m, r - 1, 0, Mathf.Tau, 32, k, 2, true); float q = r * 0.46f;
            switch (t) { case "\u2715": c.DrawLine(m - new Vector2(q, q), m + new Vector2(q, q), k, 2.4f, true); c.DrawLine(m + new Vector2(q, -q), m + new Vector2(-q, q), k, 2.4f, true); break; case "\u25cb": c.DrawArc(m, q, 0, Mathf.Tau, 24, k, 2.4f, true); break; case "\u25a1": c.DrawRect(new Rect2(m.X - q, m.Y - q, 2 * q, 2 * q), k, false, 2.4f); break; case "\u25b3": { var top = m + new Vector2(0, -q * 1.15f); var l = m + new Vector2(-q * 1.1f, q * 0.8f); var b = m + new Vector2(q * 1.1f, q * 0.8f); c.DrawPolyline(new[] { top, b, l, top }, k, 2.4f, true); break; } default: Letters(t, k, (int)(px * 1.05f), m); break; } return;
        }
        var s2 = UiStyle.Box(Dark, (int)(h * 0.28f), Ring, 2); c.DrawStyleBox(s2, new Rect2(x, y - h * 0.44f, w, h * 0.88f)); if (t == "Start") for (int i = -1; i < 2; i++) c.DrawLine(new(m.X - h * 0.24f, y + i * h * 0.16f), new(m.X + h * 0.24f, y + i * h * 0.16f), Ring, 2); else Letters(t, UiStyle.Bone, px, m);
    }
}

/// <summary>A button's picture as a control of its own, for lists; it redraws itself when the player takes up the other device.</summary>
public partial class KeyPicture : Control
{
    string t = ""; int px = 13; string plain = "";
    public KeyPicture() { MouseFilter = MouseFilterEnum.Ignore; }
    public KeyPicture(int size) : this() { px = size; }
    public string Shown => plain.Length > 0 ? plain : t;
    /// <summary>words: letters instead of a picture (Press a key).</summary>
    public void Set(string label, string words = "") { t = label; plain = words; float w = plain.Length > 0 ? UiStyle.Font(850).GetStringSize(plain, HorizontalAlignment.Left, -1, px).X : Glyph.Wide(t, px); CustomMinimumSize = new Vector2(w, 1.7f * px); OffsetLeft = OffsetRight - w; OffsetTop = -0.85f * px; OffsetBottom = 0.85f * px; QueueRedraw(); }
    public override void _Draw() { if (plain.Length > 0) DrawString(UiStyle.Font(850), new Vector2(0, Size.Y / 2 + px * 0.36f), plain, HorizontalAlignment.Left, -1, px, UiStyle.Lure); else Glyph.Draw(this, t, 0, Size.Y / 2, px); }
}
