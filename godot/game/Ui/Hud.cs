using Godot;

namespace Deepmaw.Ui;

/// <summary>
/// The HUD in play. Two looks share all measures, data and words: HudQuiet (dark and plain like the menus) and HudComic (near the web version's cards).
/// Each block is one control that draws itself, and only when what it shows has changed.
/// </summary>
public abstract partial class Hud : Control
{
    public HudState S = new();
    protected Block Me, Top, Foes, Map, Claws, Goals, Notice; double acc;
    public Coach Coach;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; Theme = UiStyle.Theme();
        Me = Put(DrawMe, new(24, 22), new(400, 130), 0, 0); Goals = Put(DrawGoals, new(24, 176), new(290, 320), 0, 0); Top = Put(DrawTop, new(-140, 0), new(280, 100), 0.5f, 0); Foes = Put(DrawFoes, new(-274, 22), new(250, 320), 1, 0);
        Map = Put(DrawMap, new(-206, -206), new(182, 182), 1, 1); Claws = Put(DrawClaws, new(-240, -128), new(480, 118), 0.5f, 1); Notice = Put(DrawNotice, new(-400, 118), new(800, 90), 0.5f, 0);
        Coach = this.Add(new Coach { Name = "Coach" }); UiSettings.Changed += OnChanged;
    }
    public override void _ExitTree() => UiSettings.Changed -= OnChanged;
    void OnChanged(string what) => Redraw();
    Block Put(System.Action<Block> draw, Vector2 at, Vector2 size, float ax, float ay)
    {
        var b = new Block { Paint = draw, MouseFilter = MouseFilterEnum.Ignore, AnchorLeft = ax, AnchorRight = ax, AnchorTop = ay, AnchorBottom = ay, OffsetLeft = at.X, OffsetTop = at.Y, OffsetRight = at.X + size.X, OffsetBottom = at.Y + size.Y }; AddChild(b); return b;
    }
    public override void _Process(double dt) { if ((acc += dt) < 1 / 15.0) return; acc = 0; Redraw(); }
    public void Redraw() { foreach (var b in new[] { Me, Top, Foes, Map, Claws, Goals, Notice }) if (b != null && b.Stale(Key(b))) b.QueueRedraw(); }

    /// <summary>A number that changes when a block has to be drawn again.</summary>
    int Key(Block b)
    {
        var h = new System.HashCode(); h.Add(UiSettings.ColourBlind); h.Add(UiSettings.Imperial); h.Add(UiSettings.PadInUse);
        if (b == Me) { h.Add(S.Species); h.Add(S.Form); h.Add((int)(S.HeightM * 100)); h.Add((int)(S.EatsUpToM * 100)); h.Add((int)(S.Health * 200)); h.Add((int)(S.Growth * 100)); }
        else if (b == Top) { h.Add(S.Mode); h.Add(S.Clock); h.Add(S.Progress); h.Add((int)(S.World * 500)); }
        else if (b == Foes) foreach (var r in S.Rivals) { h.Add(r.Name); h.Add((int)(r.Health * 100)); h.Add((int)(r.HeightM * 10)); h.Add((int)(r.Ratio * 50)); h.Add(r.Dead); h.Add(r.Truce); }
        else if (b == Claws) foreach (var p in S.Powers) { h.Add(p.Level); h.Add(p.Have); h.Add(p.Need); h.Add((int)p.NeedHeight); h.Add((int)(p.Cooldown * 10)); h.Add(p.Active); h.Add(UiSettings.KeyOf(UiSettings.ActionOf(p.Id))); h.Add(Coach?.Pointed == p.Id); }
        else if (b == Goals) { h.Add(S.GoalsTitle); foreach (var g in S.Goals) { h.Add(g.Text); h.Add(g.Count); h.Add(g.Done); } }
        else if (b == Notice) { h.Add(S.Notice); h.Add(S.NoticeSub); }
        else if (b == Map) { h.Add(S.Map); h.Add((int)(S.Yaw * 60)); foreach (var d in S.Dots) { h.Add((int)(d.X * 400)); h.Add((int)(d.Y * 400)); } }
        return h.ToHashCode();
    }

    protected abstract void DrawMe(Block b); protected abstract void DrawTop(Block b); protected abstract void DrawFoes(Block b); protected abstract void DrawMap(Block b); protected abstract void DrawClaws(Block b); protected abstract void DrawGoals(Block b); protected abstract void DrawNotice(Block b);

    // ------------------------------------------------------------------ shared words and colours
    public static Color SpeciesColour(string s) => s switch { "gormaul" => new("ff9d2e"), "skritch" => new("a8f03c"), "ferrox" => new("ff5a5a"), _ => new("38f0ff") };
    protected static Color HealthColour(float h) => UiSettings.ColourBlind ? (h > 0.6f ? new("3f9fe6") : h > 0.3f ? new("f0e442") : new("e8780a")) : h > 0.6f ? new("4fd91c") : h > 0.3f ? new("ffc022") : new("ff3a22");
    protected static Color Safe => UiSettings.ColourBlind ? new("56b4e9") : new("8dff5a"); protected static Color Danger => UiSettings.ColourBlind ? new("ff8c1a") : new("ff5a48");
    /// <summary>What a rival is to you: words, colour, sign.</summary>
    protected static (string word, Color col, string icon) Relation(HudState.Rival r) => r.Dead ? ("Swallowed", UiStyle.Dim, "skull") : r.Truce ? ("Truce", UiStyle.Dim, r.Ratio >= 1 ? "smaller" : "bigger") : r.Ratio >= HudState.Swallow ? ("Swallow it", Safe, "bite") : r.Ratio <= 1 / HudState.Swallow ? ("Run", Danger, "skull") : r.Ratio >= 1 ? ($"{r.Ratio:0.00}\u00d7, need {HudState.Swallow}\u00d7", UiStyle.Bone, "smaller") : ($"{1 / r.Ratio:0.00}\u00d7 your size", UiStyle.Amber, "bigger");
}

/// <summary>One self-drawing part of the HUD, with the few strokes both looks need.</summary>
public partial class Block : Control
{
    public System.Action<Block> Paint; int key;
    public bool Stale(int k) { if (k == key) return false; key = k; return true; }
    public Block() { TextureFilter = TextureFilterEnum.LinearWithMipmaps; }   // portraits and icons are drawn far smaller than they are stored
    public override void _Draw() => Paint?.Invoke(this);

    public void Box(Rect2 r, StyleBox s) => DrawStyleBox(s, r);
    public void Rect(float x, float y, float w, float h, Color c) => DrawRect(new Rect2(x, y, w, h), c);
    public float Wide(string t, int size, int weight) => UiStyle.Font(weight).GetStringSize(t, HorizontalAlignment.Left, -1, size).X;
    /// <summary>Letters with their foot on y. align: -1 from x to the right, 0 centred on x, 1 ending at x.</summary>
    public void Say(string t, float x, float y, int size, int weight, Color c, int align = -1, float shade = 0)
    {
        var f = UiStyle.Font(weight); if (align >= 0) x -= Wide(t, size, weight) * (align == 0 ? 0.5f : 1);
        if (shade > 0) DrawStringOutline(f, new Vector2(x, y), t, HorizontalAlignment.Left, -1, size, (int)Mathf.Max(3, size * 0.28f), new Color(0, 0, 0, shade));
        DrawString(f, new Vector2(x, y), t, HorizontalAlignment.Left, -1, size, c);
    }
    public void Ink(string t, float x, float y, int size, int weight, Color c, Color edge, int px, int align = -1) { var f = UiStyle.Font(weight); if (align >= 0) x -= Wide(t, size, weight) * (align == 0 ? 0.5f : 1); DrawStringOutline(f, new Vector2(x, y), t, HorizontalAlignment.Left, -1, size, px, edge); DrawString(f, new Vector2(x, y), t, HorizontalAlignment.Left, -1, size, c); }
    public void Icon(string n, Vector2 mid, float size, Color c) { var t = UiStyle.Icon(n); if (t != null) DrawTextureRect(t, new Rect2(mid - new Vector2(size, size) / 2, new Vector2(size, size)), false, c); }
    public void Disc(Vector2 c, float r, Color col) => DrawCircle(c, r, col, true, -1, true);
    public void Arc(Vector2 c, float r, float from, float to, Color col, float w) { if (Mathf.Abs(to - from) > 0.01f) DrawArc(c, r, from, to, Mathf.Max(8, (int)(Mathf.Abs(to - from) * 14)), col, w, true); }
    public void Star(Vector2 c, float r, Color col) { var p = new Vector2[10]; for (int i = 0; i < 10; i++) p[i] = c + Vector2.FromAngle(-Mathf.Pi / 2 + i * Mathf.Pi / 5) * (i % 2 == 0 ? r : r * 0.45f); DrawColoredPolygon(p, col); }
    /// <summary>A picture cut to a circle.</summary>
    public void Face(Texture2D t, Vector2 c, float r, Color tint)
    {
        if (t == null) return; const int n = 48; var p = new Vector2[n]; var uv = new Vector2[n]; for (int i = 0; i < n; i++) { var d = Vector2.FromAngle(i * Mathf.Tau / n); p[i] = c + d * r; uv[i] = new Vector2(0.5f, 0.5f) + d * 0.5f; } DrawColoredPolygon(p, tint, uv, t);
    }
    /// <summary>The part of a disc that a cooldown still covers.</summary>
    public void Pie(Rect2 box, float share, Color c)
    {
        if (share <= 0.01f) return; var m = box.GetCenter(); int n = Mathf.Max(3, (int)(share * 40)); var p = new System.Collections.Generic.List<Vector2> { m }; float R = box.Size.X;
        for (int i = 0; i <= n; i++) { var d = Vector2.FromAngle(-Mathf.Pi / 2 - share * Mathf.Tau * (1 - i / (float)n)); float k = Mathf.Min(box.Size.X / 2 / Mathf.Max(0.001f, Mathf.Abs(d.X)), box.Size.Y / 2 / Mathf.Max(0.001f, Mathf.Abs(d.Y))); p.Add(m + d * k); }
        if (share > 0.99f) DrawRect(box, c); else DrawColoredPolygon(p.ToArray(), c);
    }
}
