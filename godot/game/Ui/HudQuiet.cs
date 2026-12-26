using Godot;

namespace Deepmaw.Ui;

/// <summary>The dark, plain look: thin plates like the menus, big numbers, colour only where it means something.</summary>
public partial class HudQuiet : Hud
{
    static readonly StyleBoxFlat Plate = UiStyle.Box(UiStyle.Night, 4, new Color(UiStyle.Bone, 0.14f)), KeyCap = UiStyle.Box(UiStyle.Bone, 3), Slot = UiStyle.Box(UiStyle.Night, 4, new Color(UiStyle.Bone, 0.16f)), SlotOn = UiStyle.Box(UiStyle.Night, 4, UiStyle.Bone, 2), SlotCoach = UiStyle.Box(UiStyle.Night, 4, UiStyle.Lure, 3);

    protected override void DrawMe(Block b)
    {
        var c = new Vector2(52, 54); string eats = S.Eats; float space = Size.X / 2 - 100 - 24 - 4; string tall = UiSettings.Length(S.HeightM), name = S.Name + (S.Form.Length > 0 ? "  " + S.Form : ""); int big = b.Fits(tall, 36, 900, space - 144); float Need() => 128 + b.Wide(tall, big, 900) + b.Wide(eats, 14, 600) + 16; if (Need() > space) eats = S.EatsShort; if (Need() > space) eats = ""; float need = Need();   /* the clock's panel begins there */ b.Box(new Rect2(52, 8, Mathf.Max(292, need - 52), 94), Plate); b.Disc(c, 54, new Color("050c10")); b.Disc(c, 46, new Color("123640")); b.Face(UiStyle.Portrait(S.Species), c, 46, Colors.White);
        b.Arc(c, 50.5f, 0, Mathf.Tau, new Color(UiStyle.Bone, 0.16f), 5); b.Arc(c, 50.5f, Mathf.Pi / 2, Mathf.Pi / 2 + S.Growth * Mathf.Tau, SpeciesColour(S.Species), 5);
        b.Say(name, 118, 28, b.Fits(name, 13, 700, 218), 700, UiStyle.Dim); b.Say(tall, 116, 66, big, 900, Colors.White); float w = b.Wide(tall, big, 900);
        b.Say(eats, 128 + w, 65, 14, 600, UiStyle.Dim); b.Rect(118, 80, 210, 10, new Color(UiStyle.Bone, 0.16f)); b.Rect(118, 80, 210 * S.Health, 10, HealthColour(S.Health));
    }
    protected override void DrawTop(Block b)
    {
        bool clock = S.Clock.Length > 0; float m = b.Size.X / 2; if (!clock) { if (S.Mode.Length > 0) { float w = b.Wide(S.Mode, 13, 700) + 32; b.Box(new Rect2(m - w / 2, -4, w, 32), Plate); b.Say(S.Mode, m, 19, 13, 700, UiStyle.Dim, 0); } return; }
        b.Box(new Rect2(m - 100, -4, 200, 82), Plate); b.Say(S.Mode, m, 18, 13, 700, UiStyle.Dim, 0); b.Say(S.Clock, m, 48, 30, 900, Colors.White, 0); b.Rect(m - 84, 56, 168, 4, new Color(UiStyle.Bone, 0.16f)); b.Rect(m - 84, 56, 168 * S.World, 4, UiStyle.Bone); b.Say(S.Progress, m, 73, b.Fits(S.Progress, S.Task ? 14 : 12, S.Task ? 800 : 650, 188), S.Task ? 800 : 650, S.Task ? UiStyle.Gold : new Color(UiStyle.Bone, 0.8f), 0);
    }
    /// <summary>Where a rival's panel begins: further left when name and size need more room than there is ("3.2 million km").</summary>
    public static float FoeLeft(Block b, string name, string size) => Mathf.Min(18, b.Size.X - 64 - b.Wide(size, 16, 900) - 14 - b.Wide(name, 14, 800) - 12);
    protected override void DrawFoes(Block b)
    {
        float y = 0; foreach (var r in S.Rivals)
        {
            if (!Calm.Lists(r)) continue;
            var (word, col, icon) = Relation(r); float a = r.Dead ? 0.45f : 1, R = b.Size.X; var c = new Vector2(R - 28, y + 28); string size = UiSettings.Length(r.HeightM); float left = FoeLeft(b, r.Name, size); int tight = left < -88 ? 2 : 0; /* never as far as the clock */ if (tight > 0) left = b.Size.X - 64 - b.Wide(size, 14, 900) - 14 - b.Wide(r.Name, 12, 800) - 12; b.Box(new Rect2(left, y + 4, R - 28 - left, 48), Plate); b.Disc(c, 28, new Color("050c10")); b.Disc(c, 25, new Color(SpeciesColour(r.Species), 0.28f)); b.Face(UiStyle.Portrait(r.Species), c, 25, new Color(1, 1, 1, a)); b.Arc(c, 26.5f, 0, Mathf.Tau, new Color(col, a), 3);
            b.Say(r.Name, left + 12, y + 24, 14 - tight, 800, new Color(SpeciesColour(r.Species), a)); b.Say(size, R - 64, y + 24, 16 - tight, 900, new Color(1, 1, 1, a), 1); b.Say(word, left + 12, y + 41, 12, 700, new Color(col, col.A * a)); if (r.Word.Length == 0) { float bar = Mathf.Clamp(R - 64 - (left + 12 + b.Wide(word, 12, 700) + 8), 20, 52); /* shorter beside a long word */ b.Rect(R - 64 - bar, y + 33, bar, 6, new Color(UiStyle.Bone, 0.16f)); b.Rect(R - 64 - bar * r.Health, y + 33, bar * r.Health, 6, HealthColour(r.Health)); } y += 66;
        }
    }
    protected override void DrawMap(Block b)
    {
        var c = b.Size / 2; float r = c.X - 3; DrawLands(b, c, r, new Color(0.88f, 0.92f, 0.95f)); b.Arc(c, r, 0, Mathf.Tau, new Color(UiStyle.Bone, 0.5f), 2);
        foreach (var d in S.Dots) { var p = OnMap(b, d, r - (d.Me ? 11 : 6)); var col = SpeciesColour(d.Species); if (d.Me) { var f = Vector2.FromAngle(S.Yaw); var s = f.Orthogonal(); b.DrawColoredPolygon(new[] { p + f * 11, p - f * 7 + s * 7, p - f * 3, p - f * 7 - s * 7 }, Colors.White); } else { b.Disc(p, 6, UiStyle.Ink); b.Disc(p, 4.5f, col); } }
    }
    protected override void DrawClaws(Block b)
    {
        const float s = 62, gap = 30; bool all = Calm.All; for (int n = 0; n < 5; n++)
        {
            if (only >= 0 && n != only) continue;
            var p = S.Powers[n]; if (Calm.In(n) <= 0) continue; var (x, down) = Slot(b, n, s, gap); b.DrawSetTransform(new Vector2(0, down)); string under = all ? "" : Calm.Under(p);
            bool lk = p.Level == 0; var box = new Rect2(x, 12, s, s); b.Box(box, Coach?.Pointed == p.Id ? SlotCoach : p.Ready ? SlotOn : Slot); b.Icon(p.Id, box.GetCenter(), 34, lk ? new Color(UiStyle.Bone, 0.38f) : p.Cooldown > 0 ? new Color(UiStyle.Bone, 0.16f) /* the number stands on it */ : p.Id == "atomic" ? new Color("d8ff3a") : Colors.White);
            if (lk && p.Need > 0) { b.Rect(x + 6, 12 + s - 8, s - 12, 3, new Color(UiStyle.Bone, 0.16f)); b.Rect(x + 6, 12 + s - 8, (s - 12) * Mathf.Min(1, p.Have / (float)p.Need), 3, UiStyle.Lure); }
            if (!lk && p.Cooldown > 0) { b.Pie(box, p.Cooldown / Mathf.Max(0.1f, p.CooldownMax), new Color(0, 0, 0, 0.66f)); b.Say(p.Cooldown >= 60 ? $"{(int)p.Cooldown / 60}:{(int)p.Cooldown % 60:00}" : $"{Mathf.CeilToInt(p.Cooldown)}", x + s / 2, 52, 22, 900, Colors.White, 0, 0.6f); }
            if (!lk && p.Heat < 0.99f && p.Cooldown <= 0) { b.Rect(box.Position.X + 6, box.End.Y - 9, s - 12, 4, new Color(0, 0, 0, 0.55f)); b.Rect(box.Position.X + 6, box.End.Y - 9, (s - 12) * p.Heat, 4, p.Heat < 0.25f ? Danger : UiStyle.Lure); }
            var k = UiSettings.Label(p.Id); Glyph.Draw(b, k, x - 6, 13, 12);
            int fine = 13; while (fine > 9 && b.Wide(under, fine, 700) > s + 20) fine--; float plate = s + 26; if (lk || under.Length > 0) b.Box(new Rect2(x + s / 2 - plate / 2, 77, plate, 37), Slot); /* on bright sand the words were gone */ b.Say(p.Name, x + s / 2, 91, 14, 800, lk ? new Color(UiStyle.Bone, 0.8f) : Colors.White, 0, 0.55f); if (lk) b.Say(p.NeedHeight > 0 ? "at " + UiSettings.Length(p.NeedHeight) : p.Food, x + s / 2, 109, 13, 700, UiStyle.Bone, 0, 0.6f); else if (under.Length > 0) b.Say(under, x + s / 2, 109, fine, 700, UiStyle.Lure, 0, 0.6f); else if (all || p.Level > 1) for (int i = 0; i < 3; i++) b.Rect(x + s / 2 - 17 + i * 12, 99, 10, 3, i < p.Level ? UiStyle.Lure : new Color(UiStyle.Bone, 0.25f));
        }
        b.DrawSetTransform(Vector2.Zero);
    }
    protected override void DrawGoals(Block b)
    {
        if (S.Goals.Count == 0) return; float h = 40 + S.Goals.Count * 24, wide = MeasureGoals(b, 13, 600); b.Box(new Rect2(0, 0, wide, h), Plate); b.Say(S.GoalsTitle, 16, 25, 13, 800, UiStyle.Amber); float y = 49;
        foreach (var g in S.Goals) { var c = g.Done ? new Color(Safe, 0.85f) : g.Optional ? UiStyle.Dim : UiStyle.Bone; if (g.Done) b.Disc(new Vector2(20, y - 5), 4.5f, Safe); else b.Arc(new Vector2(20, y - 5), 4, 0, Mathf.Tau, c, 1.6f); b.Say(g.Text, 34, y, Fit(b, g, 600), 600, c); b.Say(g.Count, wide - 16, y, 14, 800, c, 1); y += 24; }
    }
    protected override void DrawNotice(Block b) { if (S.Notice.Length == 0) return; float m = b.Size.X / 2; b.Say(S.Notice, m, 36, 32, 900, Colors.White, 0, 0.5f); if (S.NoticeSub.Length > 0) b.Say(S.NoticeSub, m, 60, 16, 700, Colors.White, 0, 0.85f); }
}
