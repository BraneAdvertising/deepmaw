using System;
using Godot;

namespace Deepmaw.Ui;

/// <summary>
/// The HUD in play. Two looks share all measures, data and words: HudQuiet (dark and plain like the menus) and HudComic (near the web version's cards).
/// Each block is one control that draws itself, and only when what it shows has changed.
/// </summary>
public abstract partial class Hud : Control
{
    public HudState S = new();
    protected Block Me, Top, Foes, Map, Claws, Goals, Notice, Frenzy, Marks, Prompt, Fight, Deep; bool deep; double acc; bool marked; float share, flash;
    public Coach Coach; public Calm Calm;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; Theme = UiStyle.Theme();
        Deep = Put(DrawBelow, Vector2.Zero, Vector2.Zero, 0, 0); Deep.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); Marks = Put(DrawMarks, Vector2.Zero, Vector2.Zero, 0, 0); Marks.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); Frenzy = Put(DrawFrenzy, new(24, -190), new(230, 80), 0, 1);
        Fight = Put(DrawFight, new(-230, 34), new(460, 84), 0.5f, 0.5f); Prompt = Put(DrawPrompt, new(-300, -196), new(600, 44), 0.5f, 1); var dark = this.Add(new ColorRect { Color = Colors.Black, MouseFilter = MouseFilterEnum.Ignore, Visible = false, Name = "Dark" }); dark.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MoveChild(dark, 0); under = dark;
        Me = Put(b => { if (S.Foot != null) DrawFoot(b); else { DrawMe(b); if (S.Lost.Length > 0) b.Say(S.Lost, 120, 124, 14, 800, UiStyle.Amber, -1, 0.6f); } }, new(24, 22), new(400, 130), 0, 0); Goals = Put(DrawGoals, new(24, 176), new(290, 320), 0, 0); Top = Put(DrawTop, new(-140, 0), new(280, 100), 0.5f, 0); Foes = Put(DrawFoes, new(-274, 22), new(250, 320), 1, 0);
        Map = Put(DrawMap, new(-206, -206), new(182, 182), 1, 1); Claws = Put(b => { if (S.Foot != null) DrawTools(b); }, new(-240, -128), new(480, 118), 0.5f, 1); for (int i = 0; i < 5; i++) { int n = i; claw[n] = Put(b => { if (S.Foot != null) return; only = n; DrawClaws(b); only = -1; }, new(-240, -128), new(480, 118), 0.5f, 1); } behind = this.Add(new ColorRect { MouseFilter = MouseFilterEnum.Ignore, Visible = false, Name = "Behind", Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/ui/behind.gdshader") } }); Notice = Put(DrawNotice, new(-400, 118), new(800, 90), 0.5f, 0);
        Coach = this.Add(new Coach { Name = "Coach" }); UiSettings.Changed += OnChanged;
    }
    /// <summary>The panels need this much room; in a smaller window (or with larger words than fit) the whole HUD is drawn smaller instead of one panel over the other.</summary>
    protected virtual Vector2 Room => new(940, S.Goals.Count > 0 ? Mathf.Max(530, 216 + 24 * S.Goals.Count + 214) : 530);
    void Fit()
    {
        var all = GetParentAreaSize(); if (all.X < 1 || all.Y < 1) return; float k = Mathf.Clamp(Mathf.Min(all.X / Room.X, all.Y / Room.Y), 0.4f, 1); var off = all * (1 / k - 1);
        /* what larger words would bring if there were room, and what is left of it */ { var win = GetWindow().Size; float T = UiSettings.TextSize > 0 ? UiSettings.TextSize : UiSettings.Small ? 1.2f : 1, now = GetWindow().ContentScaleFactor * k, plain = Mathf.Min(Mathf.Max(1, Mathf.Min(win.X / 1500f, win.Y / 900f)), Mathf.Min(win.X / Room.X, win.Y / Room.Y)), words = T <= 1.01f ? 1 : Mathf.Clamp(T * plain / now, 1, 1.25f); if (Mathf.Abs(words - Block.Words) > 0.01f) { Block.Words = words; foreach (var b in new[] { Me, Top, Foes, Map, Claws, Goals, Notice, Frenzy, Prompt, Fight }) b?.QueueRedraw(); } }
        if (Mathf.IsEqualApprox(Scale.X, k) && Mathf.Abs(OffsetRight - off.X) < 0.5f && Mathf.Abs(OffsetBottom - off.Y) < 0.5f) return; Scale = new Vector2(k, k); OffsetRight = off.X; OffsetBottom = off.Y;
    }
    /// <summary>Two lines of one panel that lie over each other (larger words in a panel that could not grow).</summary>
    public string Tangled() { string bad = ""; foreach (var b in new[] { Me, Top, Foes, Map, Claws, claw[0], claw[1], claw[2], claw[3], claw[4], Goals, Notice, Frenzy, Prompt, Fight }) for (int i = 0; i < b.Written.Count; i++) for (int j = 0; j < i; j++) if (b.Written[i].At.Grow(-1).Intersects(b.Written[j].At.Grow(-1))) bad += $"\"{b.Written[i].Text}\" on \"{b.Written[j].Text}\"; "; return bad; }
    /// <summary>The panels that show something now, by name and place.</summary>
    public System.Collections.Generic.IEnumerable<(string, Rect2[])> Covered() { var all = new System.Collections.Generic.List<Rect2>(); foreach (var c in claw) if (c.Drawn.Count > 0 && c.Modulate.A > 0.05f) foreach (var r in c.Drawn) all.Add(new Rect2(c.Position + r.Position, r.Size)); if (all.Count > 0) yield return ("powers", all.ToArray()); foreach (var (n, b) in new[] { ("hero", Me), ("clock", Top), ("rivals", Foes), ("map", Map), ("powers", Claws), ("goals", Goals), ("notice", Notice), ("frenzy", Frenzy), ("prompt", Prompt), ("fight", Fight) }) if (b.Visible && b.Drawn.Count > 0 && b.Modulate.A > 0.05f) yield return (n, System.Array.ConvertAll(b.Drawn.ToArray(), r => new Rect2(b.Position + r.Position, r.Size))); if (Coach.Shown) yield return ("coach", new[] { Coach.GetRect() }); }
    /// <summary>Somebody speaks: powers about which nothing happens leave their place to the words.</summary>
    public bool Speaking; readonly bool[] loud = new bool[5];
    /// <summary>How far up from the lower edge the lower middle is taken: by nothing, by the powers that stay, by the line over them.</summary>
    public float Taken()
    {
        float up = 0; if (!Visible) return 0; void One(Rect2 q) { if (q.End.X > Size.X / 2 - 300 && q.Position.X < Size.X / 2 + 300 && q.Position.Y > Size.Y - 200) up = Mathf.Max(up, Size.Y - q.Position.Y); }
        foreach (var (n, all) in Covered()) if (n != "map" && (n != "powers" || S.Foot != null)) foreach (var q in all) One(q); if (S.Foot == null) for (int n = 0; n < 5; n++) if (loud[n]) foreach (var r in claw[n].Drawn) One(new Rect2(claw[n].Position + r.Position, r.Size)); return up;
    }
    /// <summary>Where the map begins, from the left; without a map the edge.</summary>
    public float MapLeft => Map.Visible && Map.Drawn.Count > 0 ? Map.Position.X : Size.X - 24;
    /* the list of goals steps back while a body is behind it, unless something in it has just changed */ float goalsStill, goalsOff; int goalsWere;
    bool GoalsClear(float dt) { goalsStill += dt; var h = new System.HashCode(); foreach (var g in S.Goals) { h.Add(g.Text); h.Add(g.Count); h.Add(g.Done); } int now = h.ToHashCode(); if (now != goalsWere) { goalsWere = now; goalsStill = 0; } bool on = false; if (Goals.Drawn.Count > 0) foreach (var r in Goals.Drawn) on |= Bodies.Touches(new Rect2(Goals.Position + r.Position, r.Size), 0); goalsOff = on ? 0 : goalsOff + dt; return goalsStill < 2 || goalsOff > 0.5f || UiSettings.ShowAll; }
    ColorRect under; float dark;
    public override void _ExitTree() => UiSettings.Changed -= OnChanged;
    void OnChanged(string what) => Redraw();
    Block Put(System.Action<Block> draw, Vector2 at, Vector2 size, float ax, float ay)
    {
        var b = new Block { Paint = draw, MouseFilter = MouseFilterEnum.Ignore, AnchorLeft = ax, AnchorRight = ax, AnchorTop = ay, AnchorBottom = ay, OffsetLeft = at.X, OffsetTop = at.Y, OffsetRight = at.X + size.X, OffsetBottom = at.Y + size.Y }; AddChild(b); return b;
    }
    /// <summary>A part that is not shown yet is not there; it comes in softly.</summary>
    /// <summary>The last pictures of the universe: no health, no keys, no map, no hints over them. It goes softly and is back at once.</summary>
    public bool Still;
    static void Fade(Block b, bool on, float dt) { float a = b.Modulate.A, to = on ? 1 : 0; if (a != to) b.Modulate = new Color(1, 1, 1, UiSettings.LessMotion || dt <= 0 ? to : Mathf.MoveToward(a, to, dt * 2.5f)); b.Visible = b.Modulate.A > 0; }
    /// <summary>What is shown now (Calm). dt 0: at once.</summary>
    public void Quiet(float dt) { Fade(Top, Calm.Shows(Calm.Part.Clock), dt); Fade(Frenzy, Calm.Shows(Calm.Part.Frenzy), dt); Fade(Goals, Calm.Shows(Calm.Part.Goals) && GoalsClear(dt), dt); for (int i = S.Marks.Count - 1; i >= 0; i--) if (!Calm.Signs(S.Marks[i])) S.Marks.RemoveAt(i); }
    /// <summary>Where the slot of a power begins and how far it has still to come up: those that are there stand together in the middle.</summary>
    protected (float x, float y) Slot(Block b, int i, float wide, float gap)
    {
        float all = 0, before = 0; for (int k = 0; k < 5; k++) { float q = Calm.In(k); q = q * q * (3 - 2 * q); if (k < i) before += q; all += q; } float u = Calm.In(i); return (b.Size.X / 2 - (all * (wide + gap) - gap) / 2 + before * (wide + gap), 130 * (1 - u) * (1 - u));
    }
    /// <summary>The room for the line of help between the goals and the rivals: its middle, seen from the middle of the picture, and how wide it is.</summary>
    public (float mid, float wide) Free()
    {
        float w = Size.X, l = S.Goals.Count > 0 && Calm.Shows(Calm.Part.Goals) ? 24 + GoalsWide + 12 : 24, r = w - (Listed > 1 ? 290 : 24), half = Mathf.Min(w / 2 - l, r - w / 2); return half >= 230 ? (0, 2 * half) : ((l + r - w) / 2, r - l);
    }
    int Listed { get { int n = 0; foreach (var r in S.Rivals) if (Calm.Lists(r)) n++; return n; } }
    public override void _Process(double dt)
    {
        float seen = Modulate.A, want = Still ? 0 : 1; if (seen != want) Modulate = new Color(1, 1, 1, Still && !UiSettings.LessMotion ? Mathf.MoveToward(seen, 0, (float)dt / 0.7f) : want); Fit(); if (IsVisibleInTree()) { Calm.Tick((float)dt); Quiet((float)dt); if (Calm.Moving) foreach (var b in claw) b.QueueRedraw(); Yield((float)dt); }
        if (IsVisibleInTree()) LaySigns((float)dt); /* the words need to know the free places too */ if (S.Marks.Count > 0 || marked || S.Foot?.HideAt != null) { marked = S.Marks.Count > 0 || S.Foot?.HideAt != null; Marks.QueueRedraw(); }   // they move with the camera
        { var q = S.Below; bool now = S.Foot == null && (q.On > 0 || q.Bite > 0 || q.Told); if (now || deep) { deep = now; Deep.QueueRedraw(); } }
        dark = Mathf.MoveToward(dark, S.Foot is { Under: > 0.35f } ? 1 : 0, (float)dt * 4); if (under.Visible = dark > 0) under.Color = new Color(0, 0, 0, dark);   // in the manhole
        if (S.Held && Fight != null) { if (S.Share > share + 0.01f) flash = 1; share = S.Share; flash = Mathf.MoveToward(flash, 0, (float)dt * 7); Fight.QueueRedraw(); } else { share = 0; flash = 0; }   /* every frame while it is held: each tap must be seen at once */
        if ((acc += dt) < 1 / 15.0) return; acc = 0; Redraw(); }
    public void Redraw() { if (Goals != null) MeasureGoals(Goals, 13, 650); foreach (var b in new[] { Me, Top, Foes, Map, Claws, Goals, Notice, Frenzy, Prompt, Fight }) if (b != null && b.Stale(Key(b))) { b.QueueRedraw(); if (b == Claws) foreach (var c in claw) c.QueueRedraw(); } }

    /// <summary>A number that changes when a block has to be drawn again.</summary>
    int Key(Block b)
    {
        var h = new System.HashCode(); h.Add(UiSettings.ColourBlind); h.Add(UiSettings.Imperial); h.Add(UiSettings.PadInUse); var f = S.Foot; if (f != null && (b == Me || b == Claws || b == Prompt)) { h.Add((int)(f.Stamina * 100)); h.Add(f.Winded); h.Add(f.Flares); h.Add(f.Danger); h.Add(f.Use); h.Add(f.Sprint); h.Add(f.Crouch); h.Add(f.Few); h.Add(f.Maker); h.Add(f.AtThing); h.Add(f.Spelling); h.Add(f.Out); h.Add(f.Early); h.Add(f.Beast); h.Add(f.Bites); h.Add(f.Left); h.Add(f.Dive); h.Add(f.Drives); h.Add((int)f.LidWait); foreach (var a in Tools) h.Add(UiSettings.KeyOf(a.act)); return h.ToHashCode(); }
static int Size(float m) => (int)(System.MathF.Log2(System.MathF.Max(m, 1e-3f)) * 700);   /* a change of a thousandth is drawn anew, at every size: centimetres no longer fit an int beyond the Earth */
        if (b == Me) { h.Add(S.Species); h.Add(S.Form); h.Add(Size(S.HeightM)); h.Add(S.Eats); h.Add((int)(S.Health * 200)); h.Add((int)(S.Growth * 100)); h.Add(S.Lost); }
        else if (b == Fight) { h.Add(S.Held); h.Add(S.Hope); h.Add(S.Shove); h.Add((int)(S.Share * 100)); }
        else if (b == Top) { h.Add(S.Mode); h.Add(S.Clock); h.Add(S.Progress); h.Add(S.Task); h.Add((int)(S.World * 500)); }
        else if (b == Foes) foreach (var r in S.Rivals) { h.Add(Calm.Lists(r)); h.Add(r.Name); h.Add((int)(r.Health * 100)); h.Add(Size(r.HeightM)); h.Add((int)(r.Ratio * 50)); h.Add(r.Dead); h.Add(r.Truce); h.Add(r.Word); h.Add(r.Alarm); }
        else if (b == Claws) foreach (var p in S.Powers) { h.Add(p.Level); h.Add(p.Have); h.Add(p.Need); h.Add((int)p.NeedHeight); h.Add((int)(p.Cooldown * 10)); h.Add(p.Active); h.Add((int)(p.Heat * 40)); h.Add(UiSettings.KeyOf(UiSettings.ActionOf(p.Id))); h.Add(Coach?.Pointed == p.Id); h.Add(Calm.All); h.Add(Calm.In(System.Array.IndexOf(S.Powers, p)) > 0); h.Add(Calm.Under(p)); }
        else if (b == Goals) { h.Add(S.GoalsTitle); foreach (var g in S.Goals) { h.Add(g.Text); h.Add(g.Count); h.Add(g.Done); } }
        else if (b == Notice) { h.Add(S.Notice); h.Add(S.NoticeSub); }
        else if (b == Map) { h.Add(S.Map); h.Add((int)(S.MapX * 400)); h.Add((int)(S.MapY * 400)); h.Add((int)(S.MapZoom * 300)); h.Add(S.LandsAt); h.Add(S.HomeGone); h.Add((int)(S.Yaw * 60)); foreach (var d in S.Dots) { h.Add((int)(d.X * 400)); h.Add((int)(d.Y * 400)); } }
        else if (b == Frenzy) { h.Add(S.Mult); h.Add((int)(S.MultNext * 60)); h.Add((int)(S.MultLeft * 60)); if (S.Mult > 1) h.Add((int)S.Score); }
        return h.ToHashCode();
    }

    /// <summary>A long goal is written smaller, so that it does not run into its number.</summary>
    protected int Fit(Block b, HudState.Goal g, int weight) { float room = GoalsWide - 34 - 16 - (g.Count.Length > 0 ? b.Wide(g.Count, 14, 850) + 10 : 0); int px = 14; while (px > 10 && b.Wide(g.Text, px, weight) > room) px--; return px; }
    protected abstract void DrawMe(Block b); protected abstract void DrawTop(Block b); protected abstract void DrawFoes(Block b); protected abstract void DrawMap(Block b); protected abstract void DrawClaws(Block b); protected abstract void DrawGoals(Block b); protected abstract void DrawNotice(Block b);

    // ------------------------------------------------------------------ the same in both looks
    void DrawFrenzy(Block b)
    {
        if (S.Mult < 2) return; var c = new Vector2(36, 38); var hot = S.Mult >= 8 ? new Color("ff6a3a") : S.Mult >= 5 ? UiStyle.Amber : UiStyle.Gold; b.Disc(c, 34, UiStyle.Night); b.Arc(c, 31, 0, Mathf.Tau, new Color(UiStyle.Bone, 0.16f), 5); b.Arc(c, 31, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * S.MultLeft, hot, 5);
        b.Say($"\u00d7{S.Mult}", c.X, 48, 27, 900, Colors.White, 0); b.Say(S.Mult >= Core.Frenzy.Most ? "Full frenzy" : "Frenzy", 80, 33, 18, 900, hot, -1, 0.5f); b.Rect(80, 41, 104, 4, new Color(0, 0, 0, 0.45f)); b.Rect(80, 41, 104 * S.MultNext, 4, hot); b.Say($"{S.Score:N0}", 80, 65, 15, 750, UiStyle.Bone, -1, 0.5f);
    }
    // ------------------------------------------------------------------ what comes out of the water
    /// <summary>A dark arc on a ring inside the panels, on the side it comes from, thicker the nearer it is; straight below, under the hero. Red when it has struck.</summary>
    static Vector2 Ring(float w, float h) => new(Mathf.Min(0.32f * w, w / 2 - 232), Mathf.Clamp(h - 174 - 0.46f * h, 0.16f * h, 0.29f * h)); /* inside the map and the claws in a small window as well */
    void DrawBelow(Block b)
    {
        var q = S.Below; if (S.Foot != null) return; float seen = Mathf.Max(q.On, q.Bite), w = b.Size.X, h = b.Size.Y; if (seen > 0.01f)
        {
            float near = Mathf.Clamp(q.Near, 0, 1), half = 0.16f + 0.3f * near + 0.05f * q.Pulse, thick = 9 + 25 * near + 9 * q.Pulse; Vector2 mid = new(w / 2, 0.46f * h), axes = Ring(w, h); float at = q.Angle; if (q.Under || q.Bite > 0) { mid = new(w / 2, q.Y * h); axes = new(0.11f * w, 0.075f * h); at = Mathf.Pi / 2; half = 1.05f; thick = Mathf.Min(thick, 0.045f * h + 6); }
            var red = new Color("ff3b2e"); var body = new Color(0.01f, 0.03f, 0.045f, 0.8f * seen).Lerp(new Color(0.55f, 0.03f, 0.02f, 0.88f * seen), q.Bite); var rim = new Color(UiStyle.Bone, 0.5f * seen).Lerp(new Color(q.Bite > 0 ? red : UiStyle.Amber, 0.95f * seen), Mathf.Max(q.Bite, q.Soon ? 0.6f + 0.4f * q.Pulse : 0));
            const int n = 28; var fill = new Vector2[2 * n]; var edge = new Vector2[n]; for (int i = 0; i < n; i++) { float u = i / (n - 1f) * 2 - 1, a = at + u * half, t = thick * Mathf.Sqrt(Mathf.Max(0.02f, 1 - u * u)); var d = Vector2.FromAngle(a); var p = mid + d * axes; fill[i] = p + d * t; fill[2 * n - 1 - i] = p; edge[i] = p; } b.DrawColoredPolygon(fill, body); b.DrawPolyline(edge, rim, 2.5f, true);
            var c = mid + Vector2.FromAngle(at) * (axes + Vector2.One * (0.5f * thick)); float s = 8 + 9 * near; if (q.Under || q.Bite > 0) s = 11; var ink = new Color(Colors.White, seen);
            if (q.Fin) b.DrawColoredPolygon(new[] { c + new Vector2(-s, 0.55f * s), c + new Vector2(-0.45f * s, -0.25f * s), c + new Vector2(0.45f * s, -0.8f * s), c + new Vector2(0.4f * s, -0.1f * s), c + new Vector2(0.8f * s, 0.55f * s) }, ink); else foreach (float y in new[] { -1f, 1f }) { b.DrawColoredPolygon(new[] { c + new Vector2(-s, y * 0.8f * s), c + new Vector2(s, y * 0.8f * s), c + new Vector2(s, y * 0.5f * s), c + new Vector2(-s, y * 0.5f * s) }, ink); for (int i = -1; i <= 1; i++) b.DrawColoredPolygon(new[] { c + new Vector2(0.62f * i * s - 0.3f * s, y * 0.5f * s), c + new Vector2(0.62f * i * s + 0.3f * s, y * 0.5f * s), c + new Vector2(0.62f * i * s, y * 0.02f * s) }, ink); }
        }
        if (q.Told) b.Say("Something has you from below", w / 2, Mathf.Clamp(q.Y * h + 0.075f * h + 46, 0, h - 225), 22, 900, new Color("ffb3a6"), 0, 0.75f);
    }
    // ------------------------------------------------------------------ a person on foot
    static readonly (string act, string name)[] Tools = { ("sweep", "Use"), ("atomic", "Flare"), ("jump", "Leap"), ("run", "Sprint"), ("dive", "Crouch"), ("make", "Make"), ("bite", "Bite"), ("guard", "Look back") };
    static readonly StyleBoxFlat Dark = UiStyle.Box(UiStyle.Night, 4, new Color(UiStyle.Bone, 0.14f)), Lit = UiStyle.Box(UiStyle.Night, 4, UiStyle.Bone, 2);
    void DrawFoot(Block b)
    {
        var f = S.Foot; if (f.Beast) { b.Box(new Rect2(0, 8, 300, 80), Dark); b.Disc(new Vector2(24, 34), 7, f.Bites ? Danger : UiStyle.Amber); b.Say(f.Bites ? "Find them and swallow them" : "Look for them. No biting yet", 42, 40, 17, 850, Colors.White); b.Say(f.Left == 1 ? "One is left" : $"{f.Left} are left", 42, 70, 14, 700, UiStyle.Dim); return; } var (word, col) = f.Danger switch { 2 => ("Seen. Run!", Danger), 1 => ("They are looking for you", UiStyle.Amber), _ => (f.Early ? f.Maker ? "Get ready for it" : "Find cover before the hunt" : f.Busy ?? "Nobody sees you", f.Busy != null ? UiStyle.Amber : Safe) };
        b.Box(new Rect2(0, 8, 300, 80), Dark); b.Disc(new Vector2(24, 34), 7, col); b.Say(word, 42, 40, 17, 850, Colors.White); b.Say("Energy", 18, 70, 13, 700, UiStyle.Dim); b.Rect(74, 61, 208, 9, new Color(UiStyle.Bone, 0.16f)); b.Rect(74, 61, 208 * f.Stamina, 9, f.Winded ? Danger : f.Stamina < 0.3f ? UiStyle.Amber : UiStyle.Bone);
    }
    /// <summary>With Few set: a flare while it hunts and there is one, the sprint while it sees, the crouch while it looks for you or you do it; Use stands at the thing or in the prompt.</summary>
    static bool Needed(HudState.Walker f, int i) => !f.Spelling && !f.Out && (i < 5 && !f.Beast && (!f.Few || UiSettings.ShowAll) || i switch { /* Use: the prompt at the thing shows its key already */ 1 => f.Danger > 0, 2 => f.Danger == 2 && !f.Maker, 3 => f.Danger == 2 || f.Sprint || f.Beast, 4 => f.Danger == 1 || f.Crouch, 5 => f.Maker, 6 => f.Beast, 7 => f.Drives, _ => false });
    void DrawTools(Block b)
    {
        const float s = 74, gap = 16; var f = S.Foot; int shown = 0; for (int i = 0; i < Tools.Length; i++) if (Needed(f, i)) shown++; float x = b.Size.X / 2 - (shown * s + (shown - 1) * gap) / 2; for (int i = 0; i < Tools.Length; i++)
        {
            if (!Needed(f, i)) continue;
            var (act, name) = Tools[i]; int wide = name.Length > 8 ? 12 : 15; bool on = i switch { 0 => f.Use.Length > 0, 1 => f.Flares > 0, 2 => !f.Dive, 3 => !f.Winded, 6 => f.Bites, _ => true }, now = i == 3 && f.Sprint || i == 4 && f.Crouch || i == 0 && f.Use.Length > 0; b.Box(new Rect2(x, 46, s, 52), now ? Lit : Dark); b.Say(name, x + s / 2, 82, wide, 800, on ? Colors.White : new Color(UiStyle.Bone, 0.38f), 0);
            var k = i != 5 ? UiSettings.Label(act) : UiSettings.PadInUse ? UiSettings.Label("guard") : "T"; Glyph.Draw(b, k, x + s / 2 - Glyph.Wide(k, 13) / 2, 47, 13); if (i == 1) for (int q = 0; q < f.Flares; q++) b.Disc(new Vector2(x + s / 2 + (q - (f.Flares - 1) / 2f) * 11, 91), 3, UiStyle.Red); x += s + gap;
        }
    }
    /// <summary>What the hands have to do now, big and in the middle: tap to get out of the jaws, tap to win the shoving.</summary>
    void DrawFight(Block b)
    {
        if (!S.Shove && !(S.Held && S.Hope)) return; float m = b.Size.X / 2; b.Box(new Rect2(0, 0, b.Size.X, b.Size.Y), Dark); string k = UiSettings.Label("bite"), t = (UiSettings.HoldToTap ? "hold " : "tap fast ") + (S.Held ? "to break free" : "to push it back"); float kw = Glyph.Wide(k, 17), w = kw + 12 + b.Wide(t, 19, 850), x = m - w / 2;
        Glyph.Draw(b, k, x, 27, 17); b.Say(t, x + kw + 12, 34, 19, 850, Colors.White); b.Rect(24, 56, b.Size.X - 48, 12, new Color(UiStyle.Bone, 0.16f)); b.Rect(24, 56, (b.Size.X - 48) * Mathf.Clamp(S.Share, 0, 1), 12, S.Held ? UiStyle.Lure.Lerp(Colors.White, 0.8f * flash) : S.Share >= 0.5f ? Safe : Danger); if (S.Held) { float full = 24 + (b.Size.X - 48) * Mathf.Clamp(S.Share, 0, 1); b.Rect(full - 2, 52 - 4 * flash, 4, 20 + 8 * flash, Colors.White); b.Rect(24, 73, (b.Size.X - 48) * Mathf.Clamp(S.Time, 0, 1), 4, Danger); } if (S.Shove) b.Rect(m - 1.5f, 52, 3, 20, Colors.White);
    }
    /// <summary>Sea, the first island from its picture, the others as shores of sand with green or a town on them.</summary>
    /// <summary>Where a sign stands on the round map; what lies beyond it stands at its rim, in the right direction.</summary>
    protected static Vector2 OnMap(Block b, HudState.MapDot d, float r) { var p = new Vector2(d.X, d.Y) * b.Size - b.Size / 2; return b.Size / 2 + p.LimitLength(r); }
    /// <summary>The list of goals is as wide as its longest line needs, between 290 and 420.</summary>
    public float GoalsWide { get; private set; } = 290;
    protected float MeasureGoals(Block b, int head, int weight) { float w = b.Wide(S.GoalsTitle, head, 850) + 34; foreach (var g in S.Goals) w = Mathf.Max(w, 34 + b.Wide(g.Text, 14, weight) + (g.Count.Length > 0 ? 18 + b.Wide(g.Count, 14, 850) : 0) + 18); return GoalsWide = Mathf.Clamp(w, 290, Block.Words > 1.05f ? 340 : 420) /* larger words are as large in the notice beside it */; }
    static Color OrbColour(Core.OrbKind k) => k switch { Core.OrbKind.Sun or Core.OrbKind.Star or Core.OrbKind.Giant => new("ffd36b"), Core.OrbKind.Cluster or Core.OrbKind.Galaxy => new("b9a8ff"), Core.OrbKind.Nebula or Core.OrbKind.Remnant => new("d06aa0"), Core.OrbKind.Hole => new("ff7a2e"), Core.OrbKind.Earth => new("4c8fd0"), Core.OrbKind.Planet => new("c08a5a"), Core.OrbKind.Ice or Core.OrbKind.Comet => new("a8d4e8"), _ => new("8d8f96") };
    protected void DrawLands(Block b, Vector2 c, float r, Color tint)
    {
        b.Disc(c, r, new Color(S.Space ? "060a16" : "0f4a63") * tint); if (S.Map != null && !S.HomeGone) b.Part(S.Map, c, r, tint, new Vector2(S.MapX, S.MapY), S.MapZoom); if (S.MapZoom > 0.999f) return;
        if (S.Space) { foreach (var l in S.Lands) { var p = new Vector2(l.X, l.Y) * 2 * r; float room = r - p.Length(); if (room < 1.5f) continue; b.Disc(c + p, Mathf.Clamp(l.R * 2 * r, 1.4f, room), OrbColour((Core.OrbKind)(l.Orb - 1)) * tint); } return; }
        foreach (var l in S.Lands) { var p = new Vector2(l.X, l.Y) * 2 * r; float R = Mathf.Max(1.2f, l.R * 2 * r), room = r - p.Length(); if (room < 1) continue; R = Mathf.Min(R, Mathf.Max(room, 1.2f)); if (R > 2.5f) b.Disc(c + p, R, new Color("c8b98a") * tint); b.Disc(c + p, R > 2.5f ? R - 1 : R, new Color("4c7d50") * tint); if (l.Town && R > 4) b.Disc(c + p, R * 0.5f, new Color("9a968a") * tint); }
    }
    void DrawPrompt(Block b)
    {
        if (S.Foot is not { Use.Length: > 0, AtThing: false } f) return; var k = UiSettings.Label("sweep"); float kw = Glyph.Wide(k, 16), w = kw + 12 + b.Wide(f.Use, 18, 800), x = b.Size.X / 2 - w / 2; b.Box(new Rect2(x - 16, 2, w + 32, 40), Dark); Glyph.Draw(b, k, x, 22, 16); b.Say(f.Use, x + kw + 12, 28, 18, 800, Colors.White);
    }

    /// <summary>The signs over the world and at the edge of the picture.</summary>
    public readonly SignBoard Board = new(); readonly System.Collections.Generic.List<Rect2> panels = new();
    static readonly bool shows = Main.Arg("outline") != null; /* for looking at it: the circles words keep away from */
    /// <summary>At the thing that hides: an eye with a line through it, and two words.</summary>
    static void DrawHide(Block b, Vector2 at)
    {
        const string t = "Hides you"; float w = b.Wide(t, 14, 800) + 46; b.Box(new Rect2(at.X - w / 2, at.Y - 15, w, 30), UiStyle.Box(UiStyle.Night, 15)); var o = new Vector2(at.X - w / 2 + 20, at.Y); var lid = new Vector2[18]; for (int i = 0; i < 9; i++) { float u = i / 8f; lid[i] = o + new Vector2(-9 + 18 * u, -6 * Mathf.Sin(Mathf.Pi * u)); lid[17 - i] = o + new Vector2(-9 + 18 * u, 6 * Mathf.Sin(Mathf.Pi * u)); } b.DrawPolyline(lid, UiStyle.Bone, 1.8f, true); b.DrawCircle(o, 2.8f, UiStyle.Bone, true, -1, true); b.DrawLine(o + new Vector2(-8, 8), o + new Vector2(8, -8), Safe, 2.6f, true); b.Say(t, o.X + 15, at.Y + 5, 14, 800, Colors.White);
    }
    void DrawMarks(Block b) { if (S.Foot?.HideAt is { } hide) DrawHide(b, hide); Board.Draw(b, SpeciesColour); if (shows) foreach (var (p, q) in Bodies.Spots) b.Arc(p, q, 0, Mathf.Tau, UiStyle.Red, 1); }
    /// <summary>Where the panels, the lines and the arc from below are now: no sign stands on them.</summary>
    void LaySigns(float dt)
    {
        float w = Size.X, h = Size.Y; if (w < 400 || h < 300) { Board.Clear(); return; } var P = panels; P.Clear(); P.Add(new Rect2(16, 12, S.Foot != null ? 310 : 350, S.Lost.Length > 0 ? 138 : 120)); bool top = Calm.Shows(Calm.Part.Clock); int rows = Listed; if (top && S.Clock.Length > 0) P.Add(new Rect2(w / 2 - 125, 0, 250, 96)); else if (top && S.Mode.Length > 0) P.Add(new Rect2(w / 2 - 120, 0, 240, 40)); if (rows > 0) P.Add(new Rect2(w - 296, 14, 296, CardHigh * Mathf.Min(4, rows) + 6));
        if (S.Goals.Count > 0 && Calm.Shows(Calm.Part.Goals)) P.Add(new Rect2(16, 170, GoalsWide + 14, 54 + 24 * S.Goals.Count)); P.Add(new Rect2(w - 212, h - 212, 212, 212)); P.Add(new Rect2(w / 2 - 248, h - 134, 496, 134)); if (S.Mult > 1 && Calm.Shows(Calm.Part.Frenzy)) P.Add(new Rect2(18, h - 194, 240, 84));
        if (S.Foot is { Maker: true }) P.Add(new Rect2(w / 2 - 280, 110, 560, 76)); /* the maker's field and its lines */ if (S.Foot is { Use.Length: > 0 }) P.Add(new Rect2(w / 2 - 200, h - 196, 400, 46)); if (S.Shove || S.Held && S.Hope) P.Add(new Rect2(w / 2 - 232, h / 2 + 32, 464, 88)); if (Said.Size.X > 0) P.Add(Said);
        var q = S.Below; if (S.Foot == null && (q.On > 0.01f || q.Bite > 0.01f)) { if (q.Under || q.Bite > 0) P.Add(new Rect2(0.39f * w - 14, q.Y * h, 0.22f * w + 28, 0.075f * h + 50)); else { var g = Ring(w, h); var c = new Vector2(w / 2 + Mathf.Cos(q.Angle) * (g.X + 10), 0.46f * h + Mathf.Sin(q.Angle) * (g.Y + 10)); float half = 0.2f + 0.3f * q.Near, rx = 26 + half * g.X * Mathf.Abs(Mathf.Sin(q.Angle)), ry = 26 + half * g.Y * Mathf.Abs(Mathf.Cos(q.Angle)); P.Add(new Rect2(c.X - rx, c.Y - ry, 2 * rx, 2 * ry)); } } if (q.Told) P.Add(new Rect2(w / 2 - 175, Mathf.Clamp(q.Y * h + 0.075f * h + 46, 0, h - 225) - 24, 350, 34));
        fixed_ = P.Count; LayNotice(dt); Back(); if (Worded is { } big) P.Add(big); if (Coach is { Shown: true }) P.Add(Coach.GetRect()); if (S.Person is { } runner) P.Add(runner.Grow(6)); if (S.Foot?.HideAt is { } hides) P.Add(new Rect2(hides - new Vector2(70, 18), new Vector2(140, 36)));   /* the signs give way to the line of help; it looks for a place among the others */
        bool low = h < 560; Board.Lay(S, Size, low ? 104 : 132, low ? 160 : 170, P, dt);
    }
    /* under the big words: dark only where the world behind them is bright (shaders/ui/behind.gdshader) */ ColorRect behind;
    void Back() { if (Worded is not { } r || !behind.Visible) return; r = r.GrowIndividual(26, 8, 26, 12); behind.Position = r.Position; behind.Size = r.Size; ((ShaderMaterial)behind.Material).SetShaderParameter("place", new Vector4(r.Position.X / Size.X, r.Position.Y / Size.Y, r.End.X / Size.X, r.End.Y / Size.Y)); }
    /// <summary>Where the big words stand now, or null. They look for a place beside the living as the line of help does; in a picture that is full of them they stand under the clock, for they are short and soon gone.</summary>
    public Rect2? Worded { get; private set; } string worded = ""; float moved;
    void LayNotice(float dt)
    {
        behind.Visible = S.Notice.Length > 0; if (S.Notice.Length == 0) { Worded = null; worded = ""; return; } moved += dt; string now = S.Notice + S.NoticeSub; bool other = now.Length != worded.Length && !(now.Length < 40 && worded.Length > 0 && now[^Mathf.Min(6, now.Length)..] == worded[^Mathf.Min(6, worded.Length)..]) /* seconds that run down are the same words */ || worded.Length == 0; worded = now; Bodies.Look(this); if (!other && Worded is { } at && (moved < 0.12f || Clear(at, 4))) return;
        var size = new Vector2(Mathf.Max(Notice.Wide(S.Notice, 32, 900), Notice.Wide(S.NoticeSub, 16, 700)) + 20, S.NoticeSub.Length > 0 ? 62 : 44); moved = 0; var place = Room4(size, new Vector2(Size.X / 2, 150), 10, out _) ?? Room4(size, new Vector2(Size.X / 2, 150), 0, out _) ?? Least(size); Worded = place; var mid = place.GetCenter().X; Notice.AnchorLeft = Notice.AnchorRight = 0; Notice.OffsetLeft = mid - 400; Notice.OffsetRight = mid + 400; Notice.OffsetTop = place.Position.Y - 4; Notice.OffsetBottom = Notice.OffsetTop + 90;
    }
    /// <summary>No place is free: the one where least of the living lies under the words, near the top if there is a choice.</summary>
    Rect2 Least(Vector2 size)
    {
        var best = new Rect2(Size.X / 2 - size.X / 2, 122, size); float least = Bodies.Covers(best); for (float y = 98; y <= Size.Y - size.Y - 14; y += 22) for (float x = 16; x <= Size.X - size.X - 16; x += 30) { var r = new Rect2(x, y, size); bool free = true; for (int i = 0; i < fixed_ && i < panels.Count && free; i++) free = !panels[i].Intersects(r); if (!free) continue; float c = Bodies.Covers(r) + 0.02f * y; if (c < least) { least = c; best = r; } } return best;
    }
    /// <summary>How high the card of one rival is with its gap.</summary>
    protected virtual float CardHigh => 66;
    /* the powers: each drawn by itself, so that one can step back alone */ readonly Block[] claw = new Block[5]; protected int only = -1; readonly float[] still = new float[5], off = new float[5]; readonly int[] state = new int[5]; float looked; public float ClawSeen(int n) => claw[n].Modulate.A;
    /// <summary>A power stands back while the hero or a foe is behind it and nothing about it changes. Used, ready again, stronger or named by the help it is there at once, for a moment.</summary>
    void Yield(float dt)
    {
        bool look = (looked -= dt) <= 0; if (look) { looked = 0.1f; Bodies.Look(this); } if (S.Foot != null) return;
        for (int n = 0; n < 5; n++)
        {
            var p = S.Powers[n]; int now = System.HashCode.Combine(p.Level, p.Ready, p.Active, p.Cooldown > 0, p.Heat < 0.97f); still[n] += dt; if (now != state[n]) { bool more = state[n] == 0 || p.Level != level[n]; level[n] = p.Level; state[n] = now; still[n] = more ? -3 : 0; }
            if (look) { var (x, _) = Slot(claw[n], n, 62, 30); off[n] = Bodies.Touches(new Rect2(claw[n].Position + new Vector2(x - 8, 2), new Vector2(78, 112)), 0) ? 0 : off[n] + 0.1f; }
            loud[n] = still[n] < 1.6f || p.Active || UiSettings.ShowAll || Coach?.Pointed == p.Id || Calm.Named == p.Id; bool on = loud[n] || off[n] > 0.35f && !Speaking; float a = claw[n].Modulate.A, to = on ? 1 : Speaking ? 0 : 0.6f; /* until version 12 it went away altogether, and came back, all the time */ if (a != to) claw[n].Modulate = new Color(1, 1, 1, UiSettings.LessMotion ? to : Mathf.MoveToward(a, to, dt * (on || Speaking ? 8 : 3)));
        }
    }
    readonly int[] level = new int[5];
    int fixed_; /// <summary>Where the hero, the foes and the person stand in the picture now, worked out only while words look for a place.</summary>
    public readonly Outline Bodies = new();
    /// <summary>Free of every body by so much, and of every panel.</summary>
    public bool Clear(Rect2 r, float off) { if (r.Position.X < 8 || r.End.X > Size.X - 8 || r.End.Y > Size.Y - 6) return false; for (int i = 0; i < fixed_ && i < panels.Count; i++) if (panels[i].Intersects(r)) return false; return !Bodies.Touches(r, off); }
    /// <summary>The place for words of this size that is nearest to where one looks for them, or null: there is none.</summary>
    public Rect2? Room4(Vector2 size, Vector2 like, float off, out float far)
    {
        Rect2? best = null; far = 1e9f; for (float y = 98; y <= Size.Y - size.Y - 14; y += 22) for (float x = 16; x <= Size.X - size.X - 16; x += 30) { var r = new Rect2(x, y, size); float d = (r.GetCenter() - like).Length(); if (d < far && Clear(r, off)) { far = d; best = r; } } return best;
    }
    /// <summary>Where a subtitle stands now (UiRoot), or nothing.</summary>
    public Rect2 Said;

    // ------------------------------------------------------------------ shared words and colours
    public static Color SpeciesColour(string s) => s switch { "gormaul" => new("ff9d2e"), "skritch" => new("a8f03c"), "ferrox" => new("ff5a5a"), "food" => UiStyle.Bone, _ => new("38f0ff") };
    protected static Color HealthColour(float h) => UiSettings.ColourBlind ? (h > 0.6f ? new("3f9fe6") : h > 0.3f ? new("f0e442") : new("e8780a")) : h > 0.6f ? new("4fd91c") : h > 0.3f ? new("ffc022") : new("ff3a22");
    protected static Color Safe => UiSettings.ColourBlind ? new("56b4e9") : new("8dff5a"); protected static Color Danger => UiSettings.ColourBlind ? new("ff8c1a") : new("ff5a48");
    /// <summary>What a rival is to you: words, colour, sign.</summary>
    protected static (string word, Color col, string icon) Relation(HudState.Rival r) => r.Word.Length > 0 ? (r.Word, r.Alarm == 2 ? Danger : r.Alarm == 1 ? UiStyle.Amber : UiStyle.Dim, r.Alarm > 0 ? "skull" : "bigger") : r.Dead ? ("Swallowed", UiStyle.Dim, "skull") : r.Truce ? ("Truce", UiStyle.Dim, r.Ratio >= 1 ? "smaller" : "bigger") : r.Ratio >= HudState.Swallow ? ("Swallow it", Safe, "bite") : r.Ratio <= 1 / HudState.Swallow ? ("Keep away", Danger, "skull") : r.Ratio >= 1 ? ("Grow a bit more", UiStyle.Bone, "smaller") : ($"{1 / r.Ratio:0.00}\u00d7 your size", UiStyle.Amber, "bigger");
}

/// <summary>One self-drawing part of the HUD, with the few strokes both looks need.</summary>
public partial class Block : Control
{
    public System.Action<Block> Paint; int key;
    /// <summary>How much larger small words are written than the panels they stand in: more than 1 only where the player asked for larger words and the window has no room for larger panels (Hud.Fit).</summary>
    public static float Words = 1; public static int Px(int size) => size >= 20 ? size : Mathf.RoundToInt(size * Words);
    /// <summary>Where words stood in the last painting (check).</summary>
    public readonly System.Collections.Generic.List<(Rect2 At, string Text)> Written = new();
    public bool Stale(int k) { if (k == key) return false; key = k; return true; }
    public Block() { TextureFilter = TextureFilterEnum.LinearWithMipmaps; }   // portraits and icons are drawn far smaller than they are stored
    public override void _Draw() { Drawn.Clear(); Written.Clear(); Paint?.Invoke(this); }
    /// <summary>What the last painting covers, for the check that no two panels meet.</summary>
    public readonly System.Collections.Generic.List<Rect2> Drawn = new(); void Mark(Rect2 r) => Drawn.Add(r);

    public void Box(Rect2 r, StyleBox s) { Mark(r); DrawStyleBox(s, r); }
    public void Rect(float x, float y, float w, float h, Color c) { Mark(new Rect2(x, y, w, h)); DrawRect(new Rect2(x, y, w, h), c); }
    public float Wide(string t, int size, int weight) => UiStyle.Font(weight).GetStringSize(t, HorizontalAlignment.Left, -1, Px(size)).X;
    /// <summary>The size at which a word fits into so much room.</summary>
    public int Fits(string t, int size, int weight, float room) { while (Px(size) > 9 && Wide(t, size, weight) > room) size--; return size; }
    /// <summary>Letters with their foot on y. align: -1 from x to the right, 0 centred on x, 1 ending at x.</summary>
    public void Say(string t, float x, float y, int size, int weight, Color c, int align = -1, float shade = 0)
    {
        var f = UiStyle.Font(weight); if (align >= 0) x -= Wide(t, size, weight) * (align == 0 ? 0.5f : 1);
        float wide = Wide(t, size, weight); size = Px(size); if (t.Length > 0) { var at = new Rect2(x, y - 0.76f * size, wide, 0.96f * size); Mark(at); Written.Add((at, t)); } if (shade > 0) DrawStringOutline(f, new Vector2(x, y), t, HorizontalAlignment.Left, -1, size, (int)Mathf.Max(3, size * 0.28f), new Color(0, 0, 0, shade));
        DrawString(f, new Vector2(x, y), t, HorizontalAlignment.Left, -1, size, c);
    }
    public void Ink(string t, float x, float y, int size, int weight, Color c, Color edge, int px, int align = -1) { var f = UiStyle.Font(weight); if (align >= 0) x -= Wide(t, size, weight) * (align == 0 ? 0.5f : 1); DrawStringOutline(f, new Vector2(x, y), t, HorizontalAlignment.Left, -1, size, px, edge); DrawString(f, new Vector2(x, y), t, HorizontalAlignment.Left, -1, size, c); }
    public void Icon(string n, Vector2 mid, float size, Color c) { var t = UiStyle.Icon(n); if (t != null) DrawTextureRect(t, new Rect2(mid - new Vector2(size, size) / 2, new Vector2(size, size)), false, c); }
    public void Disc(Vector2 c, float r, Color col) { Mark(new Rect2(c - new Vector2(r, r), 2 * new Vector2(r, r))); DrawCircle(c, r, col, true, -1, true); }
    public void Arc(Vector2 c, float r, float from, float to, Color col, float w) { if (Mathf.Abs(to - from) > 0.01f) DrawArc(c, r, from, to, Mathf.Max(8, (int)(Mathf.Abs(to - from) * 14)), col, w, true); }
    public void Star(Vector2 c, float r, Color col) { var p = new Vector2[10]; for (int i = 0; i < 10; i++) p[i] = c + Vector2.FromAngle(-Mathf.Pi / 2 + i * Mathf.Pi / 5) * (i % 2 == 0 ? r : r * 0.45f); DrawColoredPolygon(p, col); }
    /// <summary>A picture cut to a circle.</summary>
    public void Face(Texture2D t, Vector2 c, float r, Color tint)
    {
        if (t == null) return; const int n = 48; var p = new Vector2[n]; var uv = new Vector2[n]; for (int i = 0; i < n; i++) { var d = Vector2.FromAngle(i * Mathf.Tau / n); p[i] = c + d * r; uv[i] = new Vector2(0.5f, 0.5f) + d * 0.5f; } DrawColoredPolygon(p, tint, uv, t);
    }
    /// <summary>A round piece of a picture: at = its middle in the picture, zoom = 1 for all of it, less for more than that (the picture's edge goes on).</summary>
    public void Part(Texture2D t, Vector2 c, float r, Color tint, Vector2 at, float zoom)
    {
        /* only where the picture is: the sea round it is one colour */
        const int n = 64; var p = new Vector2[n]; var uv = new Vector2[n]; var mid = c + (new Vector2(0.5f, 0.5f) - at) * 2 * r * zoom; float half = r * zoom; for (int i = 0; i < n; i++) { var d = Vector2.FromAngle(i * Mathf.Tau / n); p[i] = mid + d * half; if ((p[i] - c).Length() > r) p[i] = Near(mid, d, c, r, half); uv[i] = at + (p[i] - c) / (2 * r * zoom); }
        if ((mid - c).Length() < r + half * 0.98f) { if ((mid - c).Length() < r * 0.98f) DrawColoredPolygon(p, tint, uv, t); }
    }
    static Vector2 Near(Vector2 from, Vector2 d, Vector2 c, float r, float most) { var o = from - c; float b = o.Dot(d), q = b * b - o.LengthSquared() + r * r; return q <= 0 ? from : from + d * Mathf.Clamp(-b + Mathf.Sqrt(q), 0.01f, most); }
    /// <summary>The part of a disc that a cooldown still covers.</summary>
    public void Pie(Rect2 box, float share, Color c)
    {
        if (share <= 0.01f) return; var m = box.GetCenter(); int n = Mathf.Max(3, (int)(share * 40)); var p = new System.Collections.Generic.List<Vector2> { m }; float R = box.Size.X;
        for (int i = 0; i <= n; i++) { var d = Vector2.FromAngle(-Mathf.Pi / 2 - share * Mathf.Tau * (1 - i / (float)n)); float k = Mathf.Min(box.Size.X / 2 / Mathf.Max(0.001f, Mathf.Abs(d.X)), box.Size.Y / 2 / Mathf.Max(0.001f, Mathf.Abs(d.Y))); p.Add(m + d * k); }
        if (share > 0.99f) DrawRect(box, c); else DrawColoredPolygon(p.ToArray(), c);
    }
}
