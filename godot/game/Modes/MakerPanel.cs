using System;
using System.Collections.Generic;
using System.Linq;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Deepmaw.Ui;
using Godot;
using Making;

namespace Deepmaw;

/// <summary>The maker in the player's hand: a line to type a thing into (Enter or T; the left shoulder button of a gamepad, with a board of letters), offers while typing (Tab takes the first), the last phrases with the arrow keys, a wheel of the last and of proposed things (hold the right mouse button, F, or the right shoulder button of a gamepad; point with mouse, stick or 1 to 8; let go: it is made, in the middle or with Escape or B nothing is), the charge, and the nerve of the monster.
/// While the line or the wheel is open time runs at a fifth.</summary>
public partial class MakerPanel : Control
{
    float lined = -99; public Maker Maker; public Func<Person> Me; /* online: this player is one of the monsters and makes nothing; the match has not begun; why the host said no, and when */ public Func<bool> Away = () => false; public Func<(Refused Why, float At)> Denied; float denied; bool Rests => Away() || Maker.Shared && Maker.Game.Waits; public Camera3D Eye; public const float Slow = 0.2f;
    /// <summary>Somebody types a thing just now, wherever: the text line stays closed.</summary>
    public static bool Writes { get; private set; } public override void _ExitTree() => Writes = false;
    bool typing; public bool Typing { get => typing; private set { typing = value; Writes = value; } } public bool Wheel { get; private set; } public bool Open => Typing || Wheel; string text = ""; List<string> offers = new(); readonly List<string> last = new(); string[] ring = Array.Empty<string>(); int pick = -1; Vector2 aim; string say = ""; float sayFor, refused; int heard; readonly List<(string T, float Age, Monster M, bool Good)> floats = new(); MeshInstance3D mark; float price; Phrase phrase; Sense sense; bool gamepad;
    static readonly string[] Ideas = { "piano", "oil", "camp fire", "wall", "glue", "battery", "meat", "anvil", "siren", "car", "net", "boulder", "banana skin", "cow", "generator", "crate" };
    public override void _Ready()
    {
        veil = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(0.5f, 0.92f, 1, 0.42f), Roughness = 0.4f, EmissionEnabled = true, Emission = UiStyle.Lure, EmissionEnergyMultiplier = 0.35f }; Eye.GetParent().AddChild(ghost = new MeshInstance3D { CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }); SetAnchorsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; var ringMesh = new TorusMesh { InnerRadius = 0.5f, OuterRadius = 0.6f, Rings = 24, RingSegments = 6 }; Eye.GetParent().AddChild(mark = new MeshInstance3D { Mesh = ringMesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = UiStyle.Lure, EmissionEnabled = true, Emission = UiStyle.Lure, EmissionEnergyMultiplier = 1.5f }, Visible = false }); Warm();
    }
    /// <summary>The first word would wait for the compiler: one is worked out while loading, beside the picture, and thrown away.</summary>
    void Warm() { var me = Me(); System.Threading.Tasks.Task.Run(Crew.Of(() => { var p = Plan.Of("dog", 1, 1); if (p.Thing is not { } t) return; MakeView.Ahead(MakeView.Work(t, 2, bones: true)); Sense.Of(t); Maker.Price(p, me); Walker.Warm(t); new Making.Grow(t, 0.4f).Now(0, 0.1f); })); }
    readonly List<Node3D> tour = new();
    /// <summary>While loading: a dog and a car stand before the lens as they do in play, as a shadow of light and for real, so that the card's programs for them are built now and not at the first word.</summary>
    public void Tour(Vector3 at, Vector3 right)
    {
        if (tour.Count == 0) foreach (string q in new[] { "dog", "car" }) foreach (bool limbs in q == "dog" ? new[] { true, false } : new[] { false }) { if (Plan.Of(q, 1, 1).Thing is not { } t) continue; var m = MakeView.Build(MakeView.Work(t, 1, bones: limbs)); foreach (var over in new[] { veil, null }) { var n = new MeshInstance3D { Mesh = m, MaterialOverride = over, CastShadow = over != null ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On }; Eye.GetParent().AddChild(n); tour.Add(n); } }
        if (tour.Count == 6) { var ring = (MeshInstance3D)mark.Duplicate(); ring.Visible = true; Eye.GetParent().AddChild(ring); tour.Add(ring); }         for (int i = 0; i < tour.Count; i++) tour[i].Position = at + right * (2.5f * (i - 3)) + Vector3.Down;
    }
    public void Toured() { foreach (var n in tour) n.QueueFree(); tour.Clear(); }
    /// <summary>When the last thing was made, and what was said.</summary>
    public float Made { get; private set; } = -99; string caption = ""; float captionFor;
    static V To(Vector3 v) => new(v.X, v.Y, v.Z);
    V Place(out Monster at) { var me = Me(); V p = Maker.Aimed(me, To(Eye.GlobalPosition), To(-Eye.GlobalTransform.Basis.Z), sense, out at); if (at == null && shape != null) { /* who looks along the street wants it a few steps ahead, not at the end of the reach: 24 m away it stood behind whatever was between */ float dx = p.X - me.X, dz = p.Z - me.Z, d = MathF.Sqrt(dx * dx + dz * dz), most = MathF.Max(6, 4 + 0.9f * shape.Size.Length); if (d > most) { float x = me.X + dx / d * most, z = me.Z + dz / d * most; p = new(x, Maker.Floor(x, me.Y + 1, z), z); } } return at != null || shape == null || p.Y > Maker.Floor(p.X, p.Y, p.Z) + 1 || shape.Size.Length < 1.2f ? p : Maker.Room(me, p, shape, MathF.Atan2(p.X - me.X, p.Z - me.Z)); }
    /// <summary>What is typed becomes a thing beside the picture, mesh and all; the last word wins. It is the very thing that will be made.</summary>
    void Read(string s, bool offer = false)
    {
        Watch.Typed = s; int no = ++asked; long began = System.Diagnostics.Stopwatch.GetTimestamp(); if (s.Trim().Length == 0) { Got(null); return; } uint seed = Maker.SeedOf(Me()); float beast = Maker.Moods[0].Hunter.M.R; System.Threading.Tasks.Task.Run(Crew.Of(() => { if (no != asked) return; var plan = Plan.Of(s, seed, beast); var f = plan.First ?? Maker.Meant(s); var near = offer ? Typed.Offers(s, f) : null; if (offer) told = new Ready { No = no, Text = s, F = f, Near = near, Parts = Typed.Parts(s, f), Meant = Typed.Meant(s, f) }; /* the words need not wait for the picture */ var t = plan.Thing; Ready As(int level, bool far) => new() { No = no, Text = s, F = f, T = t, Plan = plan, Near = near, Far = far, Asked = began, Raw = t == null ? null : MakeView.Ahead(MakeView.Work(t, level, f.Age, bones: Walker.Wants(t))) };
            /* what takes long is shown as from afar first; and nobody works on for a word that has gone on */ if (!Making.Quit.Unless(() => no != asked, () => { if (t is { Slow: true }) box = As(2, true); box = As(0, false); })) System.Threading.Interlocked.Increment(ref Hitch.Stopped); }));
    }
    sealed class Ready { public bool Far; public long Asked; public int No; public string Text; public Phrase F; public Plan Plan; public Making.Thing T; public MakeView.Raw Raw; public ArrayMesh Mesh; public List<string> Near; public List<(string Word, bool Known)> Parts; public string Meant; } volatile int asked; volatile Ready box, told; Ready answer; Ready have; MeshInstance3D ghost; Making.Thing shape;
    void Got(Ready r) { using var clock = Hitch.Of("preview"); have = r; phrase = r?.F; shape = r?.T; sense = shape == null ? default : Sense.Of(shape); price = shape == null ? 0 : Maker.Price(r.Plan, Me()); if (r == null) answer = null; if (r?.Raw != null) { r.Mesh = MakeView.Build(r.Raw); Hitch.Seen(r.Asked, !r.Far); } /* handing over is for the main thread alone (Depot) */ ghost.Mesh = r?.Mesh; ghost.MaterialOverride = veil; } StandardMaterial3D veil;
    /// <summary>A scene is played (core/Modes/Maker/Scene.cs): the line shows what is being typed and where it will stand.</summary>
    public void Direct(bool open, string so, V place, string made) { directed = place; if (open != Typing) { Typing = open; if (open) { Got(null); asked++; } } if (open && so != text) { text = so; Read(so, true); } if (made != null) { Made = Maker.World.Time; caption = made; captionFor = 2.2f; } } V? directed;
    public void Begin(bool pad = false) { if (Open || Rests || !Me().Here || Me().Under > 0) return; Typing = true; keys = pad; board.Home(); past = -1; text = draft = ""; offers.Clear(); Offer(); Read(""); }
    /// <summary>The board of letters for a gamepad; and the last phrases: past counts back from the newest, -1 is what was being typed.</summary>
    readonly LetterBoard board = new(); public bool Spelling => Open; /* closing: 1 = make what is pointed at, 2 = leave; done when the button comes up, or the same press would be a grip or a throw in the street. shut: the wheel stays away until its own button is let go */ int closing; InputEvent closes; bool shut; public bool Hushed; bool keys, leave; int past = -1; string draft = ""; float walk; Vector2I step;
    void Back(int by) { int to = Mathf.Clamp(past + by, -1, last.Count - 1); if (to == past) return; if (past < 0) draft = text; past = to; text = to < 0 ? draft : last[to]; Changed(); }
    /// <summary>A word is only half there and could still become one it knows: nothing to show or to complain of yet.</summary>
    bool Half => Typing && directed == null && text != "" && !text.EndsWith(' ') && answer is { } said && (said.F?.Sure == false && offers.Exists(o => o.StartsWith(text, StringComparison.OrdinalIgnoreCase)) || Begun(said.F?.Recipe));
    /// <summary>The last word is only begun ("curt", "church be"): somebody who is typing "curtain" is not shown a cart.</summary>
    bool Begun(string recipe) { string last = text[(text.LastIndexOf(' ') + 1)..]; return last.Length > 0 && Array.IndexOf((recipe ?? "").Split(' '), last.ToLowerInvariant()) < 0 && offers.Exists(o => { string w = o[(o.LastIndexOf(' ') + 1)..]; return w.Length > last.Length && w.StartsWith(last, StringComparison.OrdinalIgnoreCase); }); }
    void Changed() { Offer(); Read(text, true); }
    void Put(string s) { if (text.Length + s.Length > 90) return; text += s; past = -1; Changed(); }
    void Rub(bool all) { text = all || text.Length == 0 ? "" : text[..^1]; past = -1; Changed(); }
    void Take() { if (offers.Count == 0) return; text = offers[0]; past = -1; Changed(); }
    void Finish() { Typing = false; Do(text); }
    /// <summary>Everything the board can do has a button of its own too; what is pressed here is not a deed in the street.</summary>
    void Pad(JoyButton b)
    {
        switch (b) { case JoyButton.A: switch (board.Key) { case "Space": Put(" "); break; case "Delete": Rub(false); break; case "Make it": leave = true; break; case "Close": text = ""; leave = true; break; default: Put(board.Key); break; } break; case JoyButton.X: Rub(false); break; case JoyButton.Y: Put(" "); break; case JoyButton.B: text = ""; leave = true; break; case JoyButton.RightShoulder: Take(); break; case JoyButton.LeftShoulder: Back(past >= last.Count - 1 ? -1 - past : 1); break; }
    }
    void Walk(float dt)
    {
        var s = new Vector2(Input.GetJoyAxis(0, JoyAxis.LeftX), Input.GetJoyAxis(0, JoyAxis.LeftY)); int Cross(JoyButton b) => Input.IsJoyButtonPressed(0, b) ? 1 : 0; var to = new Vector2I(Cross(JoyButton.DpadRight) - Cross(JoyButton.DpadLeft), Cross(JoyButton.DpadDown) - Cross(JoyButton.DpadUp)); if (to == Vector2I.Zero && s.Length() > 0.55f) to = Mathf.Abs(s.X) > Mathf.Abs(s.Y) ? new(Math.Sign(s.X), 0) : new(0, Math.Sign(s.Y));
        if (to != step) { step = to; walk = 0.32f; if (to != Vector2I.Zero) board.Move(to.X, to.Y); } else if (to != Vector2I.Zero && (walk -= dt) <= 0) { walk = 0.11f; board.Move(to.X, to.Y); }
    }
    /// <summary>Before anything is typed: things that suit the moment and were not used lately.</summary>
    void Offer() { if (text.Trim().Length == 0) offers = Fresh(5); }
    List<string> Fresh(int n) => Ideas.Where(q => !last.Contains(q)).OrderBy(q => ((q.GetHashCode(StringComparison.Ordinal) & 1023) + (int)(Maker.World.Time / 20) * 37) % 101).Take(n).ToList();
    void Do(string s)
    {
        Watch.Typed = "make: " + s; if (s.Trim().Length == 0) return; if (have == null || have.Text != s || have.T != null && have.Plan.Seed != Maker.SeedOf(Me())) { wants = s; Read(s); return; } /* not worked out yet: a picture or two later */ wants = null; if (phrase.Recipe == null) { refused = 0.5f; Say(have?.Plan is { Shrunk: true } ? "As large as it fits into this street" : have?.Plan?.Note ?? phrase.Note); return; }
        V p = Place(out _); var me = Me(); var r = Maker.Make(me, s, p.X, p.Y, p.Z, MathF.Atan2(p.X - me.X, p.Z - me.Z), out var made, have.Plan); if (made != null) MakerView.Shapes[shape] = (have.Mesh, have.Far); string name = phrase.Recipe; if (r == Refused.None) { Made = Maker.World.Time; caption = s.Trim(); captionFor = 2.2f; last.Remove(s); last.Insert(0, s); if (last.Count > 8) last.RemoveAt(8); Say(Typed.Lost(phrase).Count > 0 ? Typed.Meant(s, phrase) : have?.Plan is { Shrunk: true } ? "As large as it fits into this street" : have?.Plan?.Note ?? phrase.Note); }
        else { refused = 0.5f; Say(No(r, name)); }
    }
    string No(Refused r, string name) => r switch { Refused.Charge => $"Not enough charge for {name}: {price:0} of {Maker.Full:0}", Refused.Word => phrase?.Note ?? "", Refused.Size => $"{name}: too large for this street", Refused.Far => "Too far away", Refused.None => "One thing at a time", _ => "No room there" };
    string wants; float ended;
    void Say(string s) { if (string.IsNullOrEmpty(s)) return; say = s; sayFor = 3.5f; }
    public override void _Input(InputEvent e)
    {
        if (Maker.Game.Ending != Ending.None || GetTree().Paused || Rests || Deepmaw.Game.Net.VoiceLine.Typing) return; if (e is InputEventJoypadButton) gamepad = true; if (e is InputEventKey or InputEventMouseButton) gamepad = false;
        if (Typing && keys && e is InputEventJoypadButton j) { GetViewport().SetInputAsHandled(); if (j.Pressed && !leave) Pad(j.ButtonIndex); else if (leave && !j.Pressed && j.ButtonIndex is JoyButton.A or JoyButton.B) { leave = false; Finish(); } /* on letting go: the same button is a leap or a grip in the street */ return; }
        if (Typing && keys && e is InputEventJoypadMotion { Axis: JoyAxis.TriggerRight, AxisValue: > 0.6f }) { GetViewport().SetInputAsHandled(); Finish(); return; }
        if (!Open && e is InputEventJoypadButton { Pressed: true } g && (int)g.ButtonIndex == UiSettings.PadOf("guard")) { Begin(true); GetViewport().SetInputAsHandled(); return; }
        if (Typing && e is InputEventKey { Pressed: true } k)
        {
            GetViewport().SetInputAsHandled(); if (k.Keycode is Key.Enter or Key.KpEnter) Finish(); else if (k.Keycode == Key.Escape) Typing = false; else if (k.Keycode == Key.Backspace) Rub(k.CtrlPressed); else if (k.Keycode == Key.Tab) Take(); else if (k.Keycode is Key.Up or Key.Down) Back(k.Keycode == Key.Up ? 1 : -1); else if (k.Unicode >= 32) Put(char.ConvertFromUtf32((int)k.Unicode)); return;
        }
        if (Typing && e is InputEventKey) { GetViewport().SetInputAsHandled(); return; }
        if (!Open && e is InputEventKey { Pressed: true, Echo: false } o && (o.Keycode is Key.Enter or Key.KpEnter || o.PhysicalKeycode == Key.T)) { Begin(); GetViewport().SetInputAsHandled(); return; }
        if (Wheel && closing == 0 && e.IsPressed() && !e.IsEcho())
        {
            if (e is InputEventKey n && n.PhysicalKeycode is >= Key.Key1 and <= Key.Key8) { int at = (int)(n.PhysicalKeycode - Key.Key1); if (at < ring.Length) aim = Vector2.FromAngle(Mathf.Tau * at / ring.Length - Mathf.Pi / 2); GetViewport().SetInputAsHandled(); return; }
            closing = e is InputEventMouseButton { ButtonIndex: MouseButton.Left } or InputEventKey { Keycode: Key.Enter or Key.KpEnter } or InputEventJoypadButton { ButtonIndex: JoyButton.A } ? 1 : e is InputEventKey { Keycode: Key.Escape } or InputEventJoypadButton { ButtonIndex: JoyButton.B } ? 2 : 0; if (closing > 0) { closes = e; GetViewport().SetInputAsHandled(); return; }
        }
        if (Wheel && closing > 0 && !e.IsPressed() && e.IsMatch(closes)) { GetViewport().SetInputAsHandled(); Shut(closing == 1); shut = true; return; }
        if (Wheel && e is InputEventMouseMotion m) { aim += m.Relative * 0.02f; if (aim.Length() > 1) aim = aim.Normalized(); GetViewport().SetInputAsHandled(); }
    }
    /// <summary>What the wheel points at, or "".</summary>
    public string Pointed => Wheel && pick >= 0 && pick < ring.Length ? ring[pick] : "";
    /// <summary>The wheel goes; make: what it points at comes.</summary>
    void Shut(bool make) { Wheel = false; closing = 0; if (make && pick >= 0 && pick < ring.Length) Do(ring[pick]); }
    public void Draw(float dt)
    {
        if (Rests) Typing = Wheel = false; if (Denied?.Invoke() is { } word && word.At != denied) { denied = word.At; if (denied > 0) { refused = 0.5f; captionFor = 0; Say(No(word.Why, last.Count > 0 ? last[0] : "that")); } }
        bool hold = !Rests && !Typing && InputMap.HasAction("breath") && UiSettings.Held("breath") && Me().Here && Maker.Game.Ending == Ending.None; if (!hold) shut = false; if (hold && !Wheel && !shut) { Wheel = true; closing = 0; aim = Vector2.Zero; pick = -1; ring = last.Take(4).Concat(Fresh(8)).Distinct().Take(8).ToArray(); }
        else if (!hold && Wheel) Shut(closing != 2);
        if (Typing && keys) Walk((float)GetProcessDeltaTime()); if (told is { } q && q.No == asked) { told = null; answer = q; offers = q.Near.Count > 0 || q.Text.Trim() != "" ? q.Near : offers; }
        if (Wheel) { if (gamepad) { var s = new Vector2(Input.GetJoyAxis(0, JoyAxis.RightX), Input.GetJoyAxis(0, JoyAxis.RightY)); if (s.Length() > 0.5f) aim = s; } int now = aim.Length() < 0.35f ? -1 /* back in the middle: nothing */ : Mathf.PosMod(Mathf.RoundToInt((aim.Angle() + Mathf.Pi / 2) / Mathf.Tau * ring.Length), ring.Length); if (now != pick) { pick = now; if (pick >= 0) Read(ring[pick]); } }
        if (box is { } b && b.No == asked) { box = null; Got(b); if (wants != null) Do(wants); } if (Maker.LineAt > lined) { lined = Maker.LineAt; Say(Maker.Line); } captionFor -= dt; sayFor -= dt; refused -= dt; while (heard < Maker.Deeds.Count) { var d = Maker.Deeds[heard++]; if (!nerve && !known0 && d.Power >= 0.15f && d.What is not (Effect.Draw or Effect.Lure or Effect.Watch)) { nerve = true; Say("The bar over it is its nerve. Empty: it runs away. Orange: glue or a net can catch it"); sayFor = 6; } if (Maker.World.Time - d.At < 1) floats.Add((d.Power < 0.15f && d.What is not (Effect.Draw or Effect.Lure) ? "Used to it: try another thing" : d.What switch { Effect.Crush => d.Power > 0.62f ? "Down it goes" : "Hit", Effect.Trip => "Tripped", Effect.Slide => "Slipped", Effect.Hold => d.Word == "caught" ? "Caught!" : "Stuck", Effect.Fire => "Burnt", Effect.Shock => "Shocked", Effect.Lure => "It eats", Effect.Draw => "It looks up", Effect.Bite => "Bitten", Effect.Sick => "It feels sick", Effect.Scare => "It is afraid", Effect.Push => "Pushed", Effect.Watch => "It stops and stares", _ => "Breaks through" }, 0, Maker.World.Monsters[d.Who], d.Power >= 0.15f)); }
        for (int i = floats.Count - 1; i >= 0; i--) { var f = floats[i]; f.Age += dt; floats[i] = f; if (f.Age > 1.6f) floats.RemoveAt(i); } if (floats.Count > 1) floats.RemoveRange(0, floats.Count - 1);   /* one line at a time */
        bool show = Open && shape != null && !Half && (!Wheel || pick >= 0); mark.Visible = false; ghost.Visible = show;   /* the thing itself shows the place */ if (show) { V p = directed ?? Place(out _); float s = Mathf.Clamp(0.75f * shape.Size.Length, 0.5f, 3), ground = Maker.Floor(p.X, p.Y, p.Z); mark.Position = new Vector3(p.X, ground + 0.08f, p.Z); var me = Me(); ghost.Transform = new Transform3D(new Basis(Vector3.Up, MathF.Atan2(p.X - me.X, p.Z - me.Z)), new Vector3(p.X, p.Y + 0.02f, p.Z)); mark.Scale = Vector3.One * s * (1 + 0.06f * Mathf.Sin(Maker.World.Time * 30)); } QueueRedraw();
    }
    void Write(Vector2 at, string s, int size, Color c, HorizontalAlignment how = HorizontalAlignment.Left, int weight = 600) { var f = UiStyle.Font(weight); float w = f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X; if (how == HorizontalAlignment.Center) at.X -= w / 2; else if (how == HorizontalAlignment.Right) at.X -= w; DrawString(f, at + new Vector2(0, 1.5f), s, HorizontalAlignment.Left, -1, size, new Color(0, 0, 0, 0.7f)); DrawString(f, at, s, HorizontalAlignment.Left, -1, size, c); }
    readonly MakerWords words = new(); bool nerve; readonly bool known0 = Known(); /* the first night on this computer: one word more about how it is won */ float lastCharge = -1; bool known = Known(); /* who has made something on this computer needs no lesson */ static bool Known() { var c = new ConfigFile(); c.Load("user://coach.cfg"); return (bool)c.GetValue("coach", "maker", false); }
    /// <summary>All the screen has to show, in words and places: MakerHud draws it.</summary>
    MakerWords Shown(Vector2 z)
    {
        var v = words; v.Typing = Typing; v.Wheel = Wheel; v.Pad = UiSettings.PadInUse; if (Maker.Count > 0 && !known) { known = true; var c = new ConfigFile(); c.Load("user://coach.cfg"); c.SetValue("coach", "maker", true); c.Save("user://coach.cfg"); } v.First = !known; v.Goal = Ui.Words.Aim(Maker); v.Text = text; v.Hush = Hushed || !Me().Here; v.Board = Typing && keys ? board : null; v.Before = text == "" && past < 0 && last.Count > 0 ? last[0] : ""; v.Parts.Clear(); v.Meant = ""; if (Typing && text != "" && answer is { } n && n.Text == text) { if (!Half) { v.Parts.AddRange(n.Parts); v.Meant = n.Meant; } } v.Cost = Half ? 0 : Mathf.RoundToInt(price); v.Price = Half ? 0 : price / Maker.Full; v.Charge = Maker.ChargeOf(Me()) / Maker.Full; v.Refused = Math.Max(0, refused); v.Note = phrase?.Note ?? ""; v.Offers = offers; v.Ring = ring; v.Pick = pick; v.Made = caption; v.MadeFor = captionFor; v.Said = say; v.SaidFor = sayFor; v.Began = Maker.Count > 0;
        v.Still += (float)GetProcessDeltaTime(); if (lastCharge >= 0 && v.Charge < lastCharge - 0.01f) v.Still = 0; else if (v.Charge >= 1 && lastCharge is >= 0 and < 1) v.Still = 1.5f; lastCharge = v.Charge;
        /* the one likely deed: with a made thing first, else with what stands in the street; what is on or in the hands already stands in the corner */
        v.Deed = v.InHand = false; v.Second = ""; var p = Me(); if (!p.Here || p.Down || p.Under > 0) return v; V at; if (Maker.Offer(p, out var on, out var hold, out string wish)) { v.Verb = wish; at = on.Stand.Place(hold.At); v.InHand = Maker.Doings.Find(p.No) != null; v.Second = Maker.InHand(p) != null ? "Throw" : ""; v.SecondKey = "bite"; if (Maker.OnBack(p) is { } pack && (Maker.Doings.Of(pack).Nature.Can & Making.Can.Fly) != 0) { v.Second = Maker.Doings.Riding(p.No) != null ? "Higher" : "Fly"; v.SecondKey = "jump"; } if (v.Second == "" && Maker.Shared && Maker.Doings.Riding(p.No) is { Steers: true } mine) foreach (var r in Maker.Doings.Riders) if (r.On == mine.On && r.Who >= 0 && r.Who != p.No) { v.Second = "Hand over"; v.SecondKey = "atomic"; } }
        else { int k = Maker.Game.InReach(p); if (k < 0) return v; var q = Maker.Game.Spots[k]; v.Verb = Ui.Words.Of(q.Kind); at = new(q.X, p.Y + 1.4f, q.Z); }
        var w = new Vector3(at.X, at.Y + 0.5f, at.Z); if (Eye.IsPositionBehind(w)) v.InHand = true; else v.At = Eye.UnprojectPosition(w); v.Deed = true; return v;
    }
    readonly List<(float Far, Maker.Made M)> kept = new();
    /// <summary>What this player has made and still has: the nearest six at the left edge, each with its distance and an arrow that points there; while a word is typed a small sign stands over each as well.</summary>
    void Kept(Vector2 z, float u)
    {
        var me = Me(); if (!me.Here || Hushed) return; kept.Clear(); foreach (var m in Maker.All) if (m.Planned && !m.Body.Gone && !m.Body.Piece && m.By == me.No) { float dx = m.Body.Centre.X - me.X, dz = m.Body.Centre.Z - me.Z; kept.Add((Mathf.Sqrt(dx * dx + dz * dz), m)); } if (kept.Count == 0) return; kept.Sort(static (a, b) => a.Far.CompareTo(b.Far));
        float x = 24 * u, y = 186 * u; /* under the panel with the energy */ int size = Math.Max(11, (int)(15 * u)); { float wide = 0; for (int i = 0; i < kept.Count && i < 6; i++) wide = MathF.Max(wide, kept[i].M.Word.Length); DrawRect(new Rect2(x - 10 * u, y - 20 * u, (96 + 8.6f * wide) * u, (32 + 21 * Math.Min(6, kept.Count)) * u), new Color(0.03f, 0.05f, 0.06f, 0.62f)); } Write(new Vector2(x, y), kept.Count > 6 ? $"Yours: {kept.Count}" : "Yours", size, UiStyle.Dim, HorizontalAlignment.Left, 700); var f = -Eye.GlobalBasis.Z; float look = Mathf.Atan2(f.X, f.Z);
        for (int i = 0; i < kept.Count && i < 6; i++)
        {
            var (far, m) = kept[i]; y += 21 * u; var b = m.Body; float to = Mathf.AngleDifference(look, Mathf.Atan2(b.Centre.X - me.X, b.Centre.Z - me.Z)); var way = Vector2.Up.Rotated(-to); var c = new Vector2(x + 7 * u, y - 5 * u); var side = way.Orthogonal(); DrawColoredPolygon(new[] { c + way * 7 * u, c - way * 5 * u + side * 4.5f * u, c - way * 5 * u - side * 4.5f * u }, UiStyle.Bone);
            Write(new Vector2(x + 20 * u, y), $"{m.Word}  {Core.Play.Telling.Distance(far, UiSettings.Imperial)}", size, UiStyle.Bone, HorizontalAlignment.Left, 750);
            if (Typing) { var p = new Vector3(b.Centre.X, b.Top + 0.35f, b.Centre.Z); if (!Eye.IsPositionBehind(p) && far > 2) Write(Eye.UnprojectPosition(p), m.Word, size, UiStyle.Bone, HorizontalAlignment.Center, 750); }
        }
    }
    public override void _Draw()
    {
        if (Maker != null && Maker.Game.Ending == Ending.Won && !Maker.Game.Escaped) { ended += (float)GetProcessDeltaTime(); var all = GetViewportRect().Size; float v = all.Y / 720, pop = 1 + 0.35f * Mathf.Exp(-9 * ended); bool held = Maker.Moods.Exists(q => q.Trapped); DrawRect(new Rect2(0, all.Y * 0.36f, all.X, 118 * v), new Color(0.01f, 0.04f, 0.055f, 0.62f)); Write(new Vector2(all.X / 2, all.Y * 0.36f + 68 * v), held ? "Caught!" : "It runs back into the sea!", (int)(58 * v * pop), UiStyle.Gold, HorizontalAlignment.Center, 900); Write(new Vector2(all.X / 2, all.Y * 0.36f + 100 * v), $"{Maker.Count} things, {Maker.Used.Count} different words", (int)(20 * v), UiStyle.Bone, HorizontalAlignment.Center); return; }
        if (Maker == null || Maker.Game.Ending != Ending.None) return; var z = GetViewportRect().Size; if (z.X < 320 || z.Y < 180) return; /* a window put away: no room for anything, and the limits below would cross */ float u = z.Y / 720; int S(float v) => Math.Max(8, (int)(v * u));
        words.Avoid.Clear();
        foreach (var q in Maker.Moods) { var m = q.Hunter.M; var head = new Vector3(m.X, m.Y + 1.12f * Growth.ModelHeight * m.R, m.Z); if (!m.Alive || Eye.IsPositionBehind(head) || Eye.GlobalPosition.DistanceTo(head) > 90) continue; var p = Eye.UnprojectPosition(head); p = new(Mathf.Clamp(p.X, 70 * u, Mathf.Max(70 * u, z.X - 70 * u)), Mathf.Clamp(p.Y, MakerHud.Lowest(z), Mathf.Max(MakerHud.Lowest(z), z.Y * 0.7f)) /* never up into the field and its lines */); float l = 110 * u; words.Avoid.Add(new Rect2(p.X - 80 * u, p.Y - 38 * u, 160 * u, 50 * u)); DrawRect(new Rect2(p.X - l / 2 - 2, p.Y - 2, l + 4, 7 * u + 4), new Color(0, 0, 0, 0.6f)); DrawRect(new Rect2(p.X - l / 2, p.Y, l * Mathf.Max(0, q.Nerve), 7 * u), q.Nerve < Maker.Weak ? new Color("ff8a3c") : UiStyle.Bone); int k = 0; foreach (var (t, age, who, good) in floats) if (who == m) Write(new Vector2(p.X, p.Y - (10 + 26 * k++ + 8 * age) * u), t, S(23), new Color(good ? UiStyle.Gold : UiStyle.Dim, Mathf.Min(1, 2.5f - 1.6f * age)), HorizontalAlignment.Center, 800); }
        if (!Away()) Kept(z, u);
        if (!Away()) MakerHud.Draw(this, z, Shown(z));   /* field, offers, wheel, charge and the key at the thing: game/Ui/MakerHud.cs (interface lane) */
    }
}
