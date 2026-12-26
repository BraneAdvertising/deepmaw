using Godot;

namespace Deepmaw.Ui;

/// <summary>Near the web version: cream cards while the monster is small, dark ones with bone edges when it is grown, thick outlines, slanted health.</summary>
public partial class HudComic : Hud
{
    bool Small => S.HeightM < 13; Color Paper => Small ? new("fff3d9") : new("2a1f18"); Color Edge => Small ? new("2c2950") : new("070403"); Color Letters => Small ? new("2c2950") : new("fff4d8"); Color Soft => Small ? new("6d699c") : new("cbb894"); Color Rim => Small ? Colors.White : new("c9b383");
    StyleBoxFlat Card(float r = 16) { var s = UiStyle.Box(Paper, Small ? r : r * 0.5f, Edge, 3); s.ShadowColor = new Color(0, 0, 0, 0.35f); s.ShadowOffset = new Vector2(0, 6); s.ShadowSize = 1; return s; }
    void Plate(Block b, Rect2 r) { b.Box(r.Grow(5), UiStyle.Box(Edge, Small ? 21 : 12)); b.Box(r.Grow(2.5f), UiStyle.Box(Rim, Small ? 18 : 10)); b.Box(r, Card()); }
    void Bar(Block b, float x, float y, float w, float h, float v, bool right = false)
    {
        var s = Small ? 0 : h * 0.3f; Vector2[] Q(float a, float z, float g) => new[] { new Vector2(x + a - g + s, y - g), new Vector2(x + z + g + s, y - g), new Vector2(x + z + g - s, y + h + g), new Vector2(x + a - g - s, y + h + g) };
        b.DrawColoredPolygon(Q(0, w, 3), Edge); b.DrawColoredPolygon(Q(0, w, 0), Small ? new Color("e0d2b8") : new Color("1d0b08")); if (v > 0.01f) { b.DrawColoredPolygon(right ? Q(w * (1 - v), w, 0) : Q(0, w * v, 0), HealthColour(v)); b.DrawColoredPolygon(right ? new[] { new Vector2(x + w * (1 - v), y + 2), new Vector2(x + w - 2, y + 2), new Vector2(x + w - 2, y + h * 0.4f), new Vector2(x + w * (1 - v), y + h * 0.4f) } : new[] { new Vector2(x + 2, y + 2), new Vector2(x + w * v, y + 2), new Vector2(x + w * v, y + h * 0.4f), new Vector2(x + 2, y + h * 0.4f) }, new Color(1, 1, 1, 0.3f)); }
        for (int i = 1; i < 5; i++) b.Rect(x + w * i / 5 - 1.5f, y, 3, h, new Color(Edge, 0.8f));
    }
    void Head(Block b, string who, Vector2 c, float r, float grow)
    {
        b.Disc(c + new Vector2(0, 6), r + 6, new Color(0, 0, 0, 0.35f)); b.Disc(c, r + 6, Edge); b.Disc(c, r + 3, Rim); b.Disc(c, r, Edge); if (grow >= 0) b.Arc(c, r - 3, Mathf.Pi / 2, Mathf.Pi / 2 + grow * Mathf.Tau, SpeciesColour(who), 5); b.Disc(c, r - 6, SpeciesColour(who).Darkened(0.55f)); b.Face(UiStyle.Portrait(who), c, r - 6, Colors.White);
    }

    protected override Vector2 Room => new(980, Mathf.Max(base.Room.Y + 6, S.Rivals.Count > 2 ? 566 : 0));
    protected override void DrawMe(Block b)
    {
        Plate(b, new Rect2(60, 12, 270, 100)); Head(b, S.Species, new Vector2(52, 54), 46, S.Growth); string name = (S.Name + (S.Form.Length > 0 ? " \u00b7 " + S.Form : "")).ToUpper(); b.Say(name, 116, 31, b.Fits(name, 12, 850, 206), 850, Letters); Bar(b, 116, 39, 196, 17, S.Health);
        var h = UiSettings.Length(S.HeightM); int big = b.Fits(h, 34, 900, 208); float x = 124 + b.Wide(h, big, 900); static string Up(string t) => t.Length > 0 ? "E" + t[1..] : t; string eats = Up(S.Eats); if (x + b.Wide(eats, 13, 700) > 326) eats = Up(S.EatsShort); if (x + b.Wide(eats, 13, 700) > 326) eats = ""; b.Say(h, 114, 91, big, 900, Letters); b.Say(eats, x, 90, 13, 700, Soft);
    }
    protected override void DrawTop(Block b)
    {
        float m = b.Size.X / 2; if (S.Clock.Length == 0) { if (S.Mode.Length > 0) { float w = b.Wide(S.Mode.ToUpper(), 12, 850) + 40; Plate(b, new Rect2(m - w / 2, -12, w, 38)); b.Say(S.Mode.ToUpper(), m, 17, 12, 850, Soft, 0); } return; }
        Plate(b, new Rect2(m - 112, -12, 224, 92)); b.Say(S.Mode.ToUpper(), m, 17, 12, 850, Soft, 0); b.Say(S.Clock, m, 49, 32, 900, Letters, 0); b.Box(new Rect2(m - 92, 56, 184, 11), UiStyle.Box(Edge, 5)); b.Box(new Rect2(m - 90, 58, Mathf.Max(7, 180 * S.World), 7), UiStyle.Box(new Color("56b866"), 3)); 
    }
    protected override void DrawFoes(Block b)
    {
        float y = 0; foreach (var r in S.Rivals)
        {
            if (!Calm.Lists(r)) continue;
            var (word, col, icon) = Relation(r); float R = b.Size.X; string size = UiSettings.Length(r.HeightM); /* further left when word and size need more room than there is */ float left = r.Word.Length > 0 ? 24 : Mathf.Min(24, R - 78 - b.Wide(size, 13, 900) - 8 - b.Wide(word, 11, 800) - 14); Plate(b, new Rect2(left, y + 7, R - 32 - left, 54)); Head(b, r.Species, new Vector2(R - 34, y + 32), 30, -1); var nc = SpeciesColour(r.Species); b.Say(r.Name, R - 78, y + 23, 12, 850, Small ? nc.Darkened(0.45f) : nc, 1); if (r.Word.Length == 0) Bar(b, left + 16, y + 28, R - 98 - left, 10, r.Health, true);
            b.Say(size, R - 78, y + 53, 13, 900, Letters, 1); b.Say(word, left + 14, r.Word.Length > 0 ? y + 38 : y + 53, r.Word.Length > 0 ? 12 : 11, 800, Small && col.Luminance > 0.4f ? col.Darkened(0.55f) : col); var ic = new Vector2(R - 64, y + 54); b.Disc(ic, 13, Edge); b.Disc(ic, 10.5f, r.Truce || r.Dead ? new Color("c9b383") : col); b.Icon(icon, ic, 13, Edge); y += 80;
        }
    }
    protected override void DrawMap(Block b)
    {
        var c = b.Size / 2; float r = c.X - 7; b.Disc(c + new Vector2(0, 5), r + 6, new Color(0, 0, 0, 0.35f)); b.Disc(c, r + 7, Edge); b.Disc(c, r + 4, Rim); b.Disc(c, r, Edge); DrawLands(b, c, r - 2, Colors.White); foreach (var d in S.Dots) { var p = OnMap(b, d, r - 8); b.Disc(p, d.Me ? 8 : 6.5f, Colors.White); b.Disc(p, d.Me ? 5.5f : 4.5f, SpeciesColour(d.Species)); }
    }
    protected override void DrawClaws(Block b)
    {
        const float s = 62, gap = 30; bool all = Calm.All; for (int n = 0; n < 5; n++)
        {
            if (only >= 0 && n != only) continue;
            var p = S.Powers[n]; if (Calm.In(n) <= 0) continue; var (x, down) = Slot(b, n, s, gap); b.DrawSetTransform(new Vector2(0, down)); string under = all ? "" : Calm.Under(p);
            bool lk = p.Level == 0; var box = new Rect2(x, 10, s, s); b.Box(box.Grow(5), UiStyle.Box(Coach?.Pointed == p.Id ? UiStyle.Lure : Edge, 20)); b.Box(box.Grow(2.5f), UiStyle.Box(p.Ready ? new Color("38f0ff") : Rim, 17)); b.Box(box, UiStyle.Box(lk ? Paper.Darkened(Small ? 0.2f : 0) : Paper, 15)); b.Icon(p.Id, box.GetCenter(), 36, lk ? new Color(Soft, 0.6f) : p.Cooldown > 0 ? new Color(Soft, 0.3f) /* the number stands on it */ : p.Id == "atomic" ? new Color(Small ? "6d8a00" : "d8ff3a") : Small ? new Color("17a3c0") : new Color("38f0ff"));
            if (!lk && p.Cooldown > 0) { b.Pie(box.Grow(-2), p.Cooldown / Mathf.Max(0.1f, p.CooldownMax), new Color(0, 0, 0, 0.6f)); b.Ink($"{Mathf.CeilToInt(p.Cooldown)}", x + s / 2, 51, 24, 900, Colors.White, new Color("070403"), 8, 0); }
            if (!lk && p.Heat < 0.99f && p.Cooldown <= 0) { b.Rect(box.Position.X + 6, box.End.Y - 9, s - 12, 4, new Color(0, 0, 0, 0.55f)); b.Rect(box.Position.X + 6, box.End.Y - 9, (s - 12) * p.Heat, 4, p.Heat < 0.25f ? Danger : UiStyle.Lure); }
            var k = UiSettings.Label(p.Id); Glyph.Draw(b, k, x - 9, 11, 13);
            b.Ink(p.Name.ToUpper(), x + s / 2, 94, 13, 900, new Color("fff6dc"), new Color("070403"), 7, 0); if (lk && p.Need > 0) { b.Box(new Rect2(x + 6, 10 + s - 11, s - 12, 6), UiStyle.Box(Edge, 3)); b.Box(new Rect2(x + 7, 10 + s - 10, Mathf.Max(4, (s - 14) * Mathf.Min(1, p.Have / (float)p.Need)), 4), UiStyle.Box(new Color("17a3c0"), 2)); }
            if (lk) b.Ink(p.NeedHeight > 0 ? "at " + UiSettings.Length(p.NeedHeight) : p.Food, x + s / 2, 111, 13, 800, new Color("fff6dc"), new Color("070403"), 7, 0); else if (under.Length > 0) b.Ink(under, x + s / 2, 111, 13, 800, new Color("7df4ff"), new Color("070403"), 7, 0); else if (all || p.Level > 1) for (int i = 0; i < 3; i++) { var a = new Vector2(x + s / 2 - 16 + i * 16, 100); b.DrawColoredPolygon(new[] { a + new Vector2(-8, -1), a + new Vector2(8, -1), a + new Vector2(0, 13) }, new Color("070403")); b.DrawColoredPolygon(new[] { a + new Vector2(-5, 1), a + new Vector2(5, 1), a + new Vector2(0, 9) }, i < p.Level ? new Color("38f0ff") : new Color("4a3f36")); }
        }
        b.DrawSetTransform(Vector2.Zero);
    }
    protected override void DrawGoals(Block b)
    {
        if (S.Goals.Count == 0) return; float h = 42 + S.Goals.Count * 24, wide = MeasureGoals(b, 12, 650); b.Box(new Rect2(0, 6, wide, h), UiStyle.Box(new Color("fff8e8", 0.95f), 14, new Color("23243a"), 3)); b.Say(S.GoalsTitle.ToUpper(), 16, 31, 12, 850, new Color("b5542a")); float y = 55;
        foreach (var g in S.Goals) { var c = new Color(g.Done ? "3a8a3a" : "23243a", g.Optional ? 0.75f : 1); if (g.Done) b.Disc(new Vector2(20, y - 5), 5, c); else b.Arc(new Vector2(20, y - 5), 4.5f, 0, Mathf.Tau, c, 2); b.Say(g.Text, 34, y, Fit(b, g, 650), 650, c); b.Say(g.Count, wide - 16, y, 14, 850, c, 1); y += 24; }
    }
    protected override float CardHigh => 80;
    protected override void DrawNotice(Block b) { if (S.Notice.Length == 0) return; float m = b.Size.X / 2; b.Ink(S.Notice.ToUpper(), m, 36, 32, 900, new Color("fff6dc"), new Color("070403"), 14, 0); if (S.NoticeSub.Length > 0) b.Ink(S.NoticeSub, m, 62, 16, 800, new Color("f6ead0"), new Color("070403"), 9, 0); }
}
