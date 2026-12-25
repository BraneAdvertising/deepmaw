using Godot;
using System.Collections.Generic;

namespace Deepmaw.Ui;

/// <summary>Centred words on a soft dark field, in as many lines as they need. *bold*, {key} as a key cap, ^speaker^ in amber. It knows its own size at once, so it never jumps.</summary>
public partial class RichLine : Control
{
    enum Kind { Plain, Bold, Cap, Who }
    record struct Bit(string T, Kind K, float W, float X, int Line);
    readonly List<Bit> bits = new(); int size = 18, lines = 1; float most; bool pad; float wide, lineH; readonly List<float> widths = new();
    public string Said { get; private set; } = "";
    static readonly StyleBoxFlat Field = UiStyle.Box(new Color(0.012f, 0.03f, 0.04f, 0.76f), 4);
    protected virtual StyleBox Under => Field;
    public RichLine() { MouseFilter = MouseFilterEnum.Ignore; }

    static Font F(Kind k) => UiStyle.Font(k == Kind.Plain ? 600 : 850); int Px(Kind k) => k is Kind.Cap or Kind.Who ? (int)(size * 0.8f) : size;
    /// <summary>For words of others (names, translations): no marks in them.</summary>
    public static string Clean(string t) => t.Replace('*', ' ').Replace('{', '(').Replace('}', ')').Replace('^', ' ');

    public void Set(string t, int px, float max)
    {
        if (t == Said && px == size && Mathf.Abs(max - most) < 2 && pad == UiSettings.PadInUse) return; most = max; Said = t; pad = UiSettings.PadInUse; size = px; bits.Clear(); widths.Clear(); lineH = px * 1.5f; float x = 0; int line = 0; var kind = Kind.Plain; var word = ""; float space = F(Kind.Plain).GetStringSize(" ", HorizontalAlignment.Left, -1, px).X;
        void Put() { if (word.Length == 0) return; float w = kind == Kind.Cap ? Glyph.Wide(word, Px(kind)) : F(kind).GetStringSize(word, HorizontalAlignment.Left, -1, Px(kind)).X; if (x > 0 && x + w > max) { widths.Add(x - space); x = 0; line++; } bits.Add(new Bit(word, kind, w, x, line)); x += w; word = ""; }
        foreach (var c in t)
        {
            if (kind == Kind.Cap && c != '}') { word += c; continue; }
            switch (c) { case ' ': Put(); if (x > 0) x += space; break; case '*': Put(); kind = kind == Kind.Bold ? Kind.Plain : Kind.Bold; break; case '^': Put(); kind = kind == Kind.Who ? Kind.Plain : Kind.Who; break; case '{': Put(); kind = Kind.Cap; break; case '}': Put(); x += 4; kind = Kind.Plain; break; default: word += c; break; }
        }
        Put(); widths.Add(x); lines = line + 1; wide = 0; foreach (var w in widths) wide = Mathf.Max(wide, w); var s = new Vector2(wide + 36, lines * lineH + 14); OffsetLeft = -s.X / 2; OffsetRight = s.X / 2; OffsetTop = OffsetBottom - s.Y; QueueRedraw();
    }
    public override void _Draw()
    {
        if (bits.Count == 0) return; if (Under is { } f) DrawStyleBox(f, new Rect2(Vector2.Zero, Size));
        foreach (var b in bits)
        {
            float x = Size.X / 2 - widths[b.Line] / 2 + b.X, y = 7 + (b.Line + 0.5f) * lineH; int px = Px(b.K); float foot = y + px * 0.36f;
            if (b.K == Kind.Cap) Glyph.Draw(this, b.T, x, y, px);
            else DrawString(F(b.K), new Vector2(x, b.K == Kind.Who ? y + size * 0.36f : foot), b.T, HorizontalAlignment.Left, -1, px, b.K == Kind.Who ? new Color("ffd36b") : b.K == Kind.Bold ? Colors.White : UiStyle.Bone);
        }
    }
}
