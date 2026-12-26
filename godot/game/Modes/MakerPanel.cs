using System;
using System.Collections.Generic;
using System.Linq;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Deepmaw.Ui;
using Godot;
using Making;

namespace Deepmaw;

/// <summary>The maker in the player's hand: a line to type a thing into (Enter or T), offers while typing (Tab takes the first), a wheel of the last and of proposed things (right mouse button, F, or the right shoulder button of a gamepad), the charge, and the nerve of the monster.
/// While the line or the wheel is open time runs at a fifth.</summary>
public partial class MakerPanel : Control
{
    public Maker Maker; public Func<Person> Me; public Camera3D Eye; public const float Slow = 0.2f;
    public bool Typing { get; private set; } public bool Wheel { get; private set; } public bool Open => Typing || Wheel; string text = ""; List<string> offers = new(); readonly List<string> last = new(); string[] ring = Array.Empty<string>(); int pick = -1; Vector2 aim; string say = ""; float sayFor, refused; int heard; readonly List<(string T, float Age, Monster M, bool Good)> floats = new(); MeshInstance3D mark; float price; Phrase phrase; Sense sense; bool gamepad;
    static readonly string[] Ideas = { "piano", "oil", "camp fire", "wall", "glue", "battery", "meat", "anvil", "siren", "car", "net", "boulder", "banana skin", "cow", "generator", "crate" };
    public override void _Ready()
    {
        veil = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(0.5f, 0.92f, 1, 0.42f), Roughness = 0.4f, EmissionEnabled = true, Emission = UiStyle.Lure, EmissionEnergyMultiplier = 0.35f }; Eye.GetParent().AddChild(ghost = new MeshInstance3D { CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }); SetAnchorsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; var ringMesh = new TorusMesh { InnerRadius = 0.5f, OuterRadius = 0.6f, Rings = 24, RingSegments = 6 }; Eye.GetParent().AddChild(mark = new MeshInstance3D { Mesh = ringMesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = UiStyle.Lure, EmissionEnabled = true, Emission = UiStyle.Lure, EmissionEnergyMultiplier = 1.5f }, Visible = false });
    }
    /// <summary>When the last thing was made, and what was said.</summary>
    public float Made { get; private set; } = -99; string caption = ""; float captionFor;
    static V To(Vector3 v) => new(v.X, v.Y, v.Z);
    V Place(out Monster at) => Maker.Aimed(Me(), To(Eye.GlobalPosition), To(-Eye.GlobalTransform.Basis.Z), sense, out at);
    /// <summary>What is typed becomes a thing beside the picture, mesh and all; the last word wins. It is the very thing that will be made.</summary>
    void Read(string s, bool offer = false)
    {
        int no = ++asked; if (s.Trim().Length == 0) { Got(null); return; } uint seed = Maker.Seed; System.Threading.Tasks.Task.Run(Crew.Of(() => { if (no != asked) return; var near = offer ? Making.Words.Near(s, 5) : null; var f = Maker.Meant(s); var t = f.Recipe == null || no != asked ? null : f.Make(seed); box = new Ready { No = no, Text = s, F = f, T = t, Near = near, Raw = t == null ? null : MakeView.Work(t, 0, f.Age, bones: Walker.Wants(t)) }; }));
    }
    sealed class Ready { public int No; public string Text; public Phrase F; public Making.Thing T; public MakeView.Raw Raw; public ArrayMesh Mesh; public List<string> Near; } int asked; volatile Ready box; Ready have; MeshInstance3D ghost; Making.Thing shape;
    void Got(Ready r) { have = r; phrase = r?.F; shape = r?.T; sense = shape == null ? default : Sense.Of(shape); price = shape == null ? 0 : Maker.Price(shape, phrase.Recipe); if (r?.Near != null) offers = r.Near; if (r?.Raw != null) r.Mesh = MakeView.Build(r.Raw); /* handing over is for the main thread alone (Depot) */ ghost.Mesh = r?.Mesh; ghost.MaterialOverride = veil; } StandardMaterial3D veil;
    /// <summary>A scene is played (core/Modes/Maker/Scene.cs): the line shows what is being typed and where it will stand.</summary>
    public void Direct(bool open, string so, V place, string made) { directed = place; if (open != Typing) { Typing = open; if (open) { Got(null); asked++; } } if (open && so != text) { text = so; Read(so, true); } if (made != null) { Made = Maker.World.Time; caption = made; captionFor = 2.2f; } } V? directed;
    public void Begin() { if (Open || !Me().Here || Me().Under > 0) return; Typing = true; text = ""; offers.Clear(); Offer(); Read(""); }
    /// <summary>Before anything is typed: things that suit the moment and were not used lately.</summary>
    void Offer() { if (text.Trim().Length == 0) offers = Fresh(5); }
    List<string> Fresh(int n) => Ideas.Where(q => !last.Contains(q)).OrderBy(q => ((q.GetHashCode(StringComparison.Ordinal) & 1023) + (int)(Maker.World.Time / 20) * 37) % 101).Take(n).ToList();
    void Do(string s)
    {
        if (s.Trim().Length == 0) return; if (have == null || have.Text != s || have.T != null && have.T.Seed != Maker.Seed) { wants = s; Read(s); return; } /* not worked out yet: a picture or two later */ wants = null; if (phrase.Recipe == null) { refused = 0.5f; Say(phrase.Note); return; }
        V p = Place(out _); var me = Me(); var r = Maker.Make(me, s, p.X, p.Y, p.Z, MathF.Atan2(p.X - me.X, p.Z - me.Z), out var made, phrase, shape); if (made != null) MakerView.Shapes[shape] = have.Mesh; string name = phrase.Recipe; if (r == Refused.None) { Made = Maker.World.Time; caption = s.Trim(); captionFor = 2.2f; last.Remove(s); last.Insert(0, s); if (last.Count > 8) last.RemoveAt(8); Say(phrase.Note); }
        else { refused = 0.5f; Say(r switch { Refused.Charge => $"Not enough charge for {name}: {price:0} of {Maker.Full:0}", Refused.Word => phrase.Note, Refused.Size => $"{name}: too large for this street", Refused.Far => "Too far away", _ => "No room there" }); }
    }
    string wants; float ended;
    void Say(string s) { if (string.IsNullOrEmpty(s)) return; say = s; sayFor = 3.5f; }
    public override void _Input(InputEvent e)
    {
        if (Maker.Game.Ending != Ending.None || GetTree().Paused) return; if (e is InputEventJoypadButton) gamepad = true; if (e is InputEventKey or InputEventMouseButton) gamepad = false;
        if (Typing && e is InputEventKey { Pressed: true } k)
        {
            GetViewport().SetInputAsHandled(); if (k.Keycode is Key.Enter or Key.KpEnter) { Typing = false; Do(text); } else if (k.Keycode == Key.Escape) Typing = false; else if (k.Keycode == Key.Backspace) text = k.CtrlPressed || text.Length == 0 ? "" : text[..^1]; else if (k.Keycode == Key.Tab) { if (offers.Count > 0) text = offers[0]; } else if (k.Unicode >= 32 && text.Length < 90) text += char.ConvertFromUtf32((int)k.Unicode); if (Typing) { Offer(); Read(text, true); } return;
        }
        if (Typing && e is InputEventKey) { GetViewport().SetInputAsHandled(); return; }
        if (!Open && e is InputEventKey { Pressed: true, Echo: false } o && (o.Keycode is Key.Enter or Key.KpEnter || o.PhysicalKeycode == Key.T)) { Begin(); GetViewport().SetInputAsHandled(); return; }
        if (Wheel && e is InputEventMouseMotion m) { aim += m.Relative * 0.02f; if (aim.Length() > 1) aim = aim.Normalized(); GetViewport().SetInputAsHandled(); }
    }
    public void Draw(float dt)
    {
        bool hold = !Typing && InputMap.HasAction("breath") && UiSettings.Held("breath") && Me().Here && Maker.Game.Ending == Ending.None; if (hold && !Wheel) { Wheel = true; aim = Vector2.Zero; pick = -1; ring = last.Take(4).Concat(Fresh(8)).Distinct().Take(8).ToArray(); }
        else if (!hold && Wheel) { Wheel = false; if (pick >= 0 && pick < ring.Length) Do(ring[pick]); }
        if (Wheel) { if (gamepad) { var s = new Vector2(Input.GetJoyAxis(0, JoyAxis.RightX), Input.GetJoyAxis(0, JoyAxis.RightY)); if (s.Length() > 0.5f) aim = s; } int now = aim.Length() < 0.35f ? pick : Mathf.PosMod(Mathf.RoundToInt((aim.Angle() + Mathf.Pi / 2) / Mathf.Tau * ring.Length), ring.Length); if (now != pick) { pick = now; if (pick >= 0) Read(ring[pick]); } }
        if (box is { } b && b.No == asked) { box = null; Got(b); if (wants != null) Do(wants); } captionFor -= dt; sayFor -= dt; refused -= dt; while (heard < Maker.Deeds.Count) { var d = Maker.Deeds[heard++]; if (Maker.World.Time - d.At < 1) floats.Add((d.Power < 0.15f && d.What is not (Effect.Draw or Effect.Lure) ? "It knows that already" : d.What switch { Effect.Crush => d.Power > 0.62f ? "Down it goes" : "Hit", Effect.Trip => "Tripped", Effect.Slide => "Slipped", Effect.Hold => d.Word == "caught" ? "Caught!" : "Stuck", Effect.Fire => "Burnt", Effect.Shock => "Shocked", Effect.Lure => "It eats", Effect.Draw => "It looks up", Effect.Bite => "Bitten", Effect.Sick => "It feels sick", Effect.Scare => "It is afraid", Effect.Push => "Pushed", Effect.Watch => "It stops and stares", _ => "Breaks through" }, 0, Maker.World.Monsters[d.Who], d.Power >= 0.15f)); }
        for (int i = floats.Count - 1; i >= 0; i--) { var f = floats[i]; f.Age += dt; floats[i] = f; if (f.Age > 1.6f) floats.RemoveAt(i); } if (floats.Count > 1) floats.RemoveRange(0, floats.Count - 1);   /* one line at a time */
        bool show = Open && shape != null; mark.Visible = false; ghost.Visible = show;   /* the thing itself shows the place */ if (show) { V p = directed ?? Place(out _); float s = Mathf.Clamp(0.75f * shape.Size.Length, 0.5f, 3), ground = Maker.Floor(p.X, p.Y, p.Z); mark.Position = new Vector3(p.X, ground + 0.08f, p.Z); var me = Me(); ghost.Transform = new Transform3D(new Basis(Vector3.Up, MathF.Atan2(p.X - me.X, p.Z - me.Z)), new Vector3(p.X, p.Y + 0.02f, p.Z)); mark.Scale = Vector3.One * s * (1 + 0.06f * Mathf.Sin(Maker.World.Time * 30)); } QueueRedraw();
    }
    void Write(Vector2 at, string s, int size, Color c, HorizontalAlignment how = HorizontalAlignment.Left, int weight = 600) { var f = UiStyle.Font(weight); float w = f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X; if (how == HorizontalAlignment.Center) at.X -= w / 2; else if (how == HorizontalAlignment.Right) at.X -= w; DrawString(f, at + new Vector2(0, 1.5f), s, HorizontalAlignment.Left, -1, size, new Color(0, 0, 0, 0.7f)); DrawString(f, at, s, HorizontalAlignment.Left, -1, size, c); }
    public override void _Draw()
    {
        if (Maker != null && Maker.Game.Ending == Ending.Won && !Maker.Game.Escaped) { ended += (float)GetProcessDeltaTime(); var all = GetViewportRect().Size; float v = all.Y / 720, pop = 1 + 0.35f * Mathf.Exp(-9 * ended); bool held = Maker.Moods.Exists(q => q.Trapped); DrawRect(new Rect2(0, all.Y * 0.36f, all.X, 118 * v), new Color(0.01f, 0.04f, 0.055f, 0.62f)); Write(new Vector2(all.X / 2, all.Y * 0.36f + 68 * v), held ? "Caught!" : "It runs back into the sea!", (int)(58 * v * pop), UiStyle.Gold, HorizontalAlignment.Center, 900); Write(new Vector2(all.X / 2, all.Y * 0.36f + 100 * v), $"{Maker.Count} things, {Maker.Used.Count} different words", (int)(20 * v), UiStyle.Bone, HorizontalAlignment.Center); return; }
        if (Maker == null || Maker.Game.Ending != Ending.None) return; var z = GetViewportRect().Size; float u = z.Y / 720, cx = z.X / 2; int S(float v) => Math.Max(8, (int)(v * u)); float full = Maker.Charge / Maker.Full, w = 320 * u, y = z.Y - 176 * u; var bar = new Rect2(cx - w / 2, y, w, 9 * u);
        DrawRect(bar.Grow(2 * u), new Color(0, 0, 0, 0.6f)); DrawRect(new Rect2(bar.Position, new Vector2(w * full, bar.Size.Y)), refused > 0 ? new Color("ff5a48") : UiStyle.Lure); if (Open && price > 0) { float a = Mathf.Min(price / Maker.Full, 1) * w; bool can = price <= Maker.Charge; DrawRect(new Rect2(bar.Position + new Vector2(can ? w * full - a : 0, 0), new Vector2(a, bar.Size.Y)), can ? new Color(1, 1, 1, 0.55f) : new Color(1, 0.3f, 0.25f, 0.6f)); }
        if (!Open) Write(new Vector2(cx, y - 8 * u), gamepad ? "Hold RB: make something" : "T: make something", S(15), UiStyle.Dim, HorizontalAlignment.Center);
        if (Typing)
        {
            DrawRect(new Rect2(Vector2.Zero, z), new Color(0.01f, 0.05f, 0.08f, 0.22f)); float wide = MathF.Max(520 * u, UiStyle.Font(600).GetStringSize(text, HorizontalAlignment.Left, -1, S(26)).X + 100 * u); wide = MathF.Min(wide, z.X - 40 * u); var box = new Rect2(cx - wide / 2, y - 88 * u, wide, 46 * u); DrawRect(box, new Color(0.01f, 0.04f, 0.055f, 0.86f)); DrawRect(box, UiStyle.Lure, false, 2 * u); Write(box.Position + new Vector2(16 * u, 32 * u), text + (Time.GetTicksMsec() / 400 % 2 == 0 ? "|" : ""), S(26), UiStyle.Bone); if (price > 0) Write(box.Position + new Vector2(box.Size.X - 14 * u, 31 * u), $"{price:0}", S(20), price <= Maker.Charge ? UiStyle.Gold : new Color("ff5a48"), HorizontalAlignment.Right);
            if (phrase is { Note: { Length: > 0 } note } && offers.Count == 0) Write(new Vector2(cx, y - 24 * u), note, S(16), UiStyle.Gold, HorizontalAlignment.Center); else if (offers.Count > 0) Write(new Vector2(cx, y - 24 * u), "Tab: " + string.Join("   ", offers), S(16), UiStyle.Dim, HorizontalAlignment.Center);
        }
        if (Wheel)
        {
            var o = new Vector2(cx, z.Y * 0.47f); float r = 170 * u; DrawRect(new Rect2(Vector2.Zero, z), new Color(0.01f, 0.05f, 0.08f, 0.25f)); DrawCircle(o, r * 0.42f, new Color(0, 0, 0, 0.35f)); for (int i = 0; i < ring.Length; i++) { var at = o + Vector2.FromAngle(Mathf.Tau * i / ring.Length - Mathf.Pi / 2) * r; bool on = i == pick; var f = UiStyle.Font(on ? 800 : 600); float tw = f.GetStringSize(ring[i], HorizontalAlignment.Left, -1, S(on ? 24 : 19)).X; DrawRect(new Rect2(at - new Vector2(tw / 2 + 12 * u, 20 * u), new Vector2(tw + 24 * u, 34 * u)), new Color(0.01f, 0.04f, 0.055f, on ? 0.95f : 0.7f)); Write(at + new Vector2(0, 5 * u), ring[i], S(on ? 24 : 19), on ? UiStyle.Lure : UiStyle.Bone, HorizontalAlignment.Center, on ? 800 : 600); } if (pick >= 0) Write(o + new Vector2(0, 8 * u), $"{price:0}", S(26), price <= Maker.Charge ? UiStyle.Gold : new Color("ff5a48"), HorizontalAlignment.Center);
        }
        if (captionFor > 0 && !Open) Write(new Vector2(cx, y - 44 * u), $"\u201c{caption}\u201d", S(MathF.Min(40, 40 * 26f / MathF.Max(1, caption.Length))), new Color(UiStyle.Bone, Mathf.Min(1, 1.5f * captionFor)), HorizontalAlignment.Center, 800);
        if (sayFor > 0) Write(new Vector2(cx, y - (Typing ? 108 : 34) * u), say, S(18), new Color(UiStyle.Gold, Mathf.Min(1, sayFor)), HorizontalAlignment.Center);
        foreach (var q in Maker.Moods) { var m = q.Hunter.M; var head = new Vector3(m.X, m.Y + 1.12f * Growth.ModelHeight * m.R, m.Z); if (!m.Alive || Eye.IsPositionBehind(head) || Eye.GlobalPosition.DistanceTo(head) > 90) continue; var p = Eye.UnprojectPosition(head); p = new(Mathf.Clamp(p.X, 70 * u, z.X - 70 * u), Mathf.Clamp(p.Y, 150 * u, z.Y * 0.7f)); float l = 110 * u; DrawRect(new Rect2(p.X - l / 2 - 2, p.Y - 2, l + 4, 7 * u + 4), new Color(0, 0, 0, 0.6f)); DrawRect(new Rect2(p.X - l / 2, p.Y, l * Mathf.Max(0, q.Nerve), 7 * u), q.Nerve < Maker.Weak ? new Color("ff8a3c") : UiStyle.Bone); int k = 0; foreach (var (t, age, who, good) in floats) if (who == m) Write(new Vector2(p.X, p.Y - (10 + 26 * k++ + 8 * age) * u), t, S(23), new Color(good ? UiStyle.Gold : UiStyle.Dim, Mathf.Min(1, 2.5f - 1.6f * age)), HorizontalAlignment.Center, 800); }
    }
}
