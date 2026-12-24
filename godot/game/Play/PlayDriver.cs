using System; using System.Collections.Generic; using Deepmaw.Core; using Deepmaw.Core.Modes; using Deepmaw.Core.Play; using Deepmaw.Core.Story; using Deepmaw.Story; using Deepmaw.Ui; using Godot;
namespace Deepmaw.Play;

/// <summary>
/// The whole game from its title on, played through real input events: it clicks the menu's buttons with the mouse, turns the camera with mouse movements and holds and presses keys. The heads are core/Play/HumanPilot (matches), StoryPilot and
/// Survival's Runner; they only say what they want, this turns it into keys. A picture every so many seconds of the game; between two pictures nothing is drawn. bash tools/port/play.sh
/// --go=Story,continue | Hunt,Duel,start   --every=20   --most=300 (seconds of play)   --out=DIR   --skill=0.3   --skip (scenes are skipped)
/// </summary>
public partial class PlayDriver : Node
{
    string dir; double every, most, next, clockT, sceneT, waited, menuT, limit; readonly Queue<string> go = new(); int n, drawing, frame; string label; bool done, taking; Node game; ulong lastId; uint seed; float skill;
    HumanPilot human; StoryPilot tale; Runner runner; bool held; readonly HashSet<Key> down = new(); readonly HashSet<MouseButton> buttons = new(); Vector2 mouse = new(100, 100); double said; string over = ""; int parts;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; ProcessPriority = -1000; dir = Main.Arg("out", "user://play"); every = Main.ArgF("every", 20); most = Main.ArgF("most", 300); skill = Main.ArgF("skill", 0.3f); seed = (uint)Main.ArgF("pilot", 5); limit = 6.0 * most + 900;
        foreach (var s in Main.Arg("go", "Hunt,Duel,start").Split(',')) go.Enqueue(s); GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(1280, 720); AddChild(GD.Load<PackedScene>("res://game/start.tscn").Instantiate());
    }
    static T Find<T>(Node n) where T : class { if (n is T t) return t; foreach (var c in n.GetChildren()) if (!c.IsQueuedForDeletion() && Find<T>(c) is { } r) return r; return null; }
    static Button Button_(Node n, string name) { if (n is Button { } b && b.IsVisibleInTree() && (b.Name == name || b.Text == name)) return b; foreach (var c in n.GetChildren()) if (Button_(c, name) is { } r) return r; return null; }
    static void Buttons(Node n, List<string> l) { if (n is Button b && b.IsVisibleInTree()) l.Add($"{b.Name}{(b.Disabled ? " (off)" : "")}"); foreach (var c in n.GetChildren()) Buttons(c, l); }

    // ---- hands
    void Hold(Key k, bool on) { if (on == down.Contains(k)) return; if (on) down.Add(k); else down.Remove(k); Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = on }); }
    void Hold(MouseButton b, bool on) { if (on == buttons.Contains(b)) return; if (on) buttons.Add(b); else buttons.Remove(b); Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = b, Pressed = on, Position = mouse, GlobalPosition = mouse, ButtonMask = on ? (MouseButtonMask)(1 << ((int)b - 1)) : 0 }); }
    void LetGo() { foreach (var k in new List<Key>(down)) Hold(k, false); foreach (var b in new List<MouseButton>(buttons)) Hold(b, false); }
    void Turn(ChaseCamera cam, float yaw, float dt) { float d = Math.Clamp(Num.AngDiff(cam.Yaw, yaw), -3 * dt, 3 * dt); if (MathF.Abs(d) > 1e-4f) Input.ParseInputEvent(new InputEventMouseMotion { Relative = new Vector2(-d / 0.0026f, 0), Position = mouse, GlobalPosition = mouse }); }
    /// <summary>A direction in the world becomes the keys W, A, S, D as they lie before this camera.</summary>
    void Walk(ChaseCamera cam, float x, float z)
    {
        float l = MathF.Sqrt(x * x + z * z), s = MathF.Sin(cam.Yaw), c = MathF.Cos(cam.Yaw), f = l < 0.1f ? 0 : (s * x + c * z) / l, r = l < 0.1f ? 0 : (-c * x + s * z) / l; Hold(Key.W, f > 0.38f); Hold(Key.S, f < -0.38f); Hold(Key.D, r > 0.38f); Hold(Key.A, r < -0.38f);
    }

    public override void _Process(double delta)
    {
        if (done) return; clockT += delta; frame++; if (drawing > 0) { if (--drawing == 0) Save(); else return; }
        if (clockT > limit) { Finish("ran out of time"); return; }
        var main = Find<Main>(this); var foot = Find<SurvivalGame>(this); var story = Find<StoryGame>(this); Node now = (Node)main ?? (Node)foot ?? story; var ui = Find<UiRoot>(story ?? (Node)this);
        if (now == null) { Menu(delta); return; }
        if (now.GetInstanceId() != lastId) { lastId = now.GetInstanceId(); human = null; tale = null; runner = null; next = 0; waited = 0; sceneT = sceneNext = 0; over = ""; Say($"a game begins: {now.GetType().Name} after {clockT:F1} s"); }
        if (ui is { End.Visible: true }) { LetGo(); if ((menuT += delta) > 1.5) { if (over == "") { over = "end"; Take("end"); return; } if (story is { Run.Act: Act.Won } && --chapters > 0 && Next(ui) is { } more) { menuT = -30; Click(more); return; } Finish("the end screen"); } return; }
        if (ui is { Pause.Visible: true }) { Say("the game has paused itself"); LetGo(); if (Button_(this, "Resume") is { } b) Click(b); return; }
        if (main != null) Match(main, (float)delta); else if (foot != null) OnFoot(foot, (float)delta); else Tale(story, (float)delta);
    }
    static Button Next(Node n) { if (n is Button b && b.IsVisibleInTree() && b.Text.StartsWith("Chapter ")) return b; foreach (var c in n.GetChildren()) if (Next(c) is { } r) return r; return null; }
    // ---- the menus
    void Menu(double dt)
    {
        See(false); if ((menuT += dt) < 1.2) return; if (n == 0 && menuT < 3) return; menuT = 0; if (go.Count == 0) { if ((waited += 1.2) > 60) Finish("no game came"); return; }
        if (!taking) { taking = true; Take("menu"); return; } taking = false; var l = new List<string>(); Buttons(this, l); Say("buttons: " + string.Join(", ", l)); string name = go.Dequeue(); var b = Button_(this, name); if (b == null) { Finish($"no button {name}"); return; } Click(b);
    }
    void Click(Button b) { var at = b.GetViewport().GetScreenTransform() * b.GetGlobalRect().GetCenter(); mouse = at; Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at }); Hold(MouseButton.Left, true); Hold(MouseButton.Left, false); Say($"clicks {b.Name} at {at.X:F0},{at.Y:F0}"); }

    // ---- the matches
    void Match(Main g, float dt)
    {
        if (g.Loading || g.World?.Match == null) { See(false); return; } var cam = Find<ChaseCamera>(g); var P = g.Player; var w = g.World; menuT = 0; if (human == null) { human = new HumanPilot(w.Match, seed); Say($"loaded, mouse {Input.MouseMode}"); }
        human.Step(w); var c = P.In; P.In = default; bool moves = c.MoveX * c.MoveX + c.MoveZ * c.MoveZ > 0.01f; Turn(cam, human.Now is HumanPilot.Doing.Fight ? c.AimYaw : moves ? MathF.Atan2(c.MoveX, c.MoveZ) : cam.Yaw, dt); Walk(cam, c.MoveX, c.MoveZ);
        Hold(Key.Shift, c.Run || c.Dash); Hold(MouseButton.Left, c.Bite); Hold(MouseButton.Right, c.Breath); Hold(Key.G, c.Guard); Hold(Key.E, c.Sweep); Hold(Key.Space, c.Stomp);
        Shots(w.Time, $"R {P.R:F2} at {P.X:F0},{P.Z:F0} eaten {P.Eaten} health {w.Match.Brawl.Health(P.Id):F2} does {human.Now} wedged {human.Wedged}");
    }
    void OnFoot(SurvivalGame g, float dt)
    {
        if (g.Game == null || g.World.Time <= 0 && !g.IsProcessing()) return; menuT = 0; var cam = Find<ChaseCamera>(g); var p = g.Game.Person; runner ??= new Runner(g.Game, skill, seed); runner.Step(dt); float x = p.MoveX, z = p.MoveZ; bool use = p.WantUse, flare = p.WantFlare, dive = p.WantDive, low = p.WantCrouch, run = p.WantSprint; p.WantUse = p.WantFlare = p.WantDive = false;
        if (x * x + z * z > 0.01f) Turn(cam, MathF.Atan2(x, z), dt); Walk(cam, x, z); Hold(Key.Shift, run); Hold(Key.C, low); Hold(Key.E, use); Hold(Key.Q, flare); Hold(Key.Space, dive); Shots(g.World.Time, $"at {p.X:F0},{p.Z:F0} breath {p.Stamina:F2} chases {g.Game.Chases} searches {g.Game.Searches}");
    }
    void Tale(StoryGame g, float dt)
    {
        var r = g.Run; if (r == null) return; menuT = 0; if (r.Act is Act.Won or Act.Lost) { LetGo(); See(false); if ((waited += dt) > 2.5) { if (over == "") { over = "end"; Take("end"); } else { Say($"chapter {r.Chapter.N} {r.Act} after {r.Seconds:F0} s of play"); if (r.Act == Act.Lost || --chapters <= 0) Finish("the story part is over"); else { waited = -3; over = ""; var all = new List<string>(); Buttons(this, all); Say("buttons: " + string.Join(", ", all)); Hold(Key.Enter, true); Hold(Key.Enter, false); } } } return; }
        if (r.Scene != null) { LetGo(); sceneT += dt; if (Main.Arg("skip") != null && r.Scene.Total > 1.5f) { Hold(Key.Space, true); return; } if (sceneT > 0.7 && sceneT >= sceneNext) { sceneNext = sceneT + 5; Take($"{r.Scene.Scene.Id}_{r.Scene.Total:F0}"); } else See(false); return; }
        Hold(Key.Space, false); if (!r.Playing) return; tale ??= new StoryPilot(r, skill, seed); var P = r.Hero; tale.Step(r.World); var c = P.In; P.In = default; var cam = Find<ChaseCamera>(g); if (c.MoveX * c.MoveX + c.MoveZ * c.MoveZ > 0.01f) Turn(cam, MathF.Atan2(c.MoveX, c.MoveZ), dt); Walk(cam, c.MoveX, c.MoveZ); Hold(Key.Shift, c.Run); Hold(MouseButton.Left, c.Bite);
        var l = ""; for (int i = 0; i < r.GoalCount; i++) l += $" {r.Chapter.Goals[i].Id} {r.Count(i)} {100 * r.Share(i):F0}%"; Shots(r.Seconds, $"height {Growth.ModelHeight * P.R:F2} m at {P.X:F0},{P.Z:F0} eaten {P.Eaten} health {P.Health:F2}{l}");
    }
    double sceneNext; int chapters = (int)Main.ArgF("chapters", 1);
    /// <summary>A picture when it is time; otherwise nothing is drawn, so that minutes of play take less.</summary>
    void Shots(double t, string what)
    {
        if (t >= most) { Take("last"); LetGo(); done_ = true; return; } if (t < next) { See(false); return; } next = t < 2 ? (t < 0.5 ? 2 : every) : next + every; Say($"{t,5:F0} s  {what}"); Take($"{t:000}");
    }
    bool done_;
    /// <summary>The window's picture is worked out or not; the engine's frames go on either way (with RenderLoopEnabled off their memory is never given back).</summary>
    bool sees = true; void See(bool on) { if (on == sees) return; sees = on; RenderingServer.ViewportSetUpdateMode(GetViewport().GetViewportRid(), on ? RenderingServer.ViewportUpdateMode.Always : RenderingServer.ViewportUpdateMode.Disabled); }
    void Take(string name) { label = $"{n++:00}_{name}"; See(true); drawing = 6; }
    void Save() { DirAccess.MakeDirRecursiveAbsolute(dir); GetViewport().GetTexture().GetImage().SaveJpg($"{dir}/{label}.jpg", 0.88f); Say($"picture {label}"); if (done_) Finish("the time is up"); }
    void Say(string s) => GD.Print("PLAY " + s);
    void Finish(string why) { if (done) return; done = true; Say($"done: {why}, {n} pictures"); GetTree().Quit(); }
}
