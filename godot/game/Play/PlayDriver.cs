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
    HumanPilot human; StoryPilot tale; Runner runner; bool held, pad; readonly HashSet<Key> down = new(); readonly HashSet<MouseButton> buttons = new(); Vector2 mouse = new(100, 100); double said; string over = ""; int parts;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; ProcessPriority = -1000; dir = Main.Arg("out", "user://play"); every = Main.ArgF("every", 20); most = Main.ArgF("most", 300); skill = Main.ArgF("skill", 0.3f); seed = (uint)Main.ArgF("pilot", 5); limit = 6.0 * most + 900;
        foreach (var s in Main.Arg("go", "Hunt,Duel,start").Split(',')) go.Enqueue(s); GetWindow().Mode = Window.ModeEnum.Windowed; { var wh = Main.Arg("win", "1280x720").Split('x'); GetWindow().Size = new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])); } pad = Main.Arg("pad") != null; if (Main.Arg("unlock") is string known) { var me = Deepmaw.Progress.Keep.Now; me.SeenIntro = true; foreach (var id in known.Split(',')) me.Done.Add(id); } AddChild(GD.Load<PackedScene>("res://game/start.tscn").Instantiate());
    }
    /// <summary>Looked for once and kept while it stands: walking through every node of the game in every frame took longer than the game itself. What was not there is looked for again every tenth frame.</summary>
    static readonly Dictionary<(ulong, Type), (Node It, ulong At)> found = new();
    static T Find<T>(Node n) where T : class
    {
        if (n == null) return null; var key = (n.GetInstanceId(), typeof(T)); ulong now = Engine.GetProcessFrames(); if (found.TryGetValue(key, out var f)) { if (f.It != null && IsInstanceValid(f.It) && f.It.IsInsideTree() && !f.It.IsQueuedForDeletion()) return f.It as T; if (f.It == null && now < f.At + 10) return null; }
        var r = Search<T>(n); found[key] = (r as Node, now); return r;
    }
    static T Search<T>(Node n) where T : class { if (n is T t) return t; foreach (var c in n.GetChildren()) if (!c.IsQueuedForDeletion() && Search<T>(c) is { } r) return r; return null; }
    static Button Button_(Node n, string name) { if (n is Button { } b && b.IsVisibleInTree() && (b.Name == name || b.Text == name)) return b; foreach (var c in n.GetChildren()) if (Button_(c, name) is { } r) return r; return null; }
    static void Buttons(Node n, List<string> l) { if (n is Button b && b.IsVisibleInTree()) l.Add($"{b.Name}{(b.Disabled ? " (off)" : "")}"); foreach (var c in n.GetChildren()) Buttons(c, l); }

    // ---- hands
    /// <summary>--pad: the same wishes through a gamepad: sticks for walking and looking, the buttons the settings have for each action.</summary>
    static string Action_(Key k) => k switch { Key.Shift => "run", Key.Space => "jump", Key.G => "guard", Key.E => "sweep", Key.Q => "atomic", Key.C => "dive", _ => null };
    void Pad(string action, bool on) { int p = UiSettings.PadOf(action); Input.ParseInputEvent(p >= UiSettings.Trigger ? new InputEventJoypadMotion { Axis = (JoyAxis)(p - UiSettings.Trigger), AxisValue = on ? 1 : 0 } : new InputEventJoypadButton { ButtonIndex = (JoyButton)p, Pressed = on }); }
    static void Axis(JoyAxis a, float v) => Input.ParseInputEvent(new InputEventJoypadMotion { Axis = a, AxisValue = v });
    void Hold(Key k, bool on) { if (on == down.Contains(k)) return; if (on) down.Add(k); else down.Remove(k); if (pad && Action_(k) is { } act) { Pad(act, on); return; } Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = on }); }
    void Hold(MouseButton b, bool on) { if (on == buttons.Contains(b)) return; if (on) buttons.Add(b); else buttons.Remove(b); if (pad && Find<UiRoot>(this) is { Playing: true }) { Pad(b == MouseButton.Left ? "bite" : "breath", on); return; } Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = b, Pressed = on, Position = mouse, GlobalPosition = mouse, ButtonMask = on ? (MouseButtonMask)(1 << ((int)b - 1)) : 0 }); }
    void LetGo() { foreach (var k in new List<Key>(down)) Hold(k, false); foreach (var b in new List<MouseButton>(buttons)) Hold(b, false); }
    void Turn(ChaseCamera cam, float yaw, float dt) { float d = Math.Clamp(Num.AngDiff(cam.Yaw, yaw), -3 * dt, 3 * dt); if (pad) { Axis(JoyAxis.RightX, Math.Clamp(-d / (2.6f * MathF.Max(dt, 1e-3f)), -1, 1)); return; } if (DisplayServer.GetName() == "headless") { cam.Yaw += d; return; } /* no window, no mouse to catch */ if (MathF.Abs(d) > 1e-4f) Input.ParseInputEvent(new InputEventMouseMotion { Relative = new Vector2(-d / 0.0026f, 0), Position = mouse, GlobalPosition = mouse }); }
    /// <summary>A direction in the world becomes the keys W, A, S, D as they lie before this camera.</summary>
    void Walk(ChaseCamera cam, float x, float z)
    {
        float l = MathF.Sqrt(x * x + z * z), s = MathF.Sin(cam.Yaw), c = MathF.Cos(cam.Yaw), f = l < 0.1f ? 0 : (s * x + c * z) / l, r = l < 0.1f ? 0 : (-c * x + s * z) / l; if (pad) { Axis(JoyAxis.LeftX, r); Axis(JoyAxis.LeftY, -f); return; } Hold(Key.W, f > 0.38f); Hold(Key.S, f < -0.38f); Hold(Key.D, r > 0.38f); Hold(Key.A, r < -0.38f);
    }

    public override void _Process(double delta)
    {
        if (done) return; clockT += delta; frame++; if (drawing > 0) { if (--drawing == 0) Save(); else return; }
        if (clockT > limit) { Finish("ran out of time"); return; }
        if (Find<Deepmaw.Game.Net.OnlineGame>(this) is { } net) { Online(net, (float)delta); return; } if (netSeen) { Finish("back on the title after the online match"); return; } var main = Find<Main>(this); var foot = Find<SurvivalGame>(this); var story = Find<StoryGame>(this); Node now = (Node)main ?? (Node)foot ?? story; var ui = Find<UiRoot>(story ?? (Node)this);
        if (now == null) { Menu(delta); return; }
        if (now.GetInstanceId() != lastId) { lastId = now.GetInstanceId(); human = null; tale = null; runner = null; next = 0; waited = 0; sceneT = sceneNext = 0; over = ""; Say($"a game begins: {now.GetType().Name} after {clockT:F1} s"); }
        if (ui is { End.Visible: true }) { LetGo(); if ((menuT += delta) > 1.5) { if (over == "") { over = "end"; Take("end"); return; } if (story is { Run.Act: Act.Won } && --chapters > 0 && Next(ui) is { } more) { menuT = -30; Click(more); return; } Finish("the end screen"); } return; }
        if (ui is { Pause.Visible: true }) { Say("the game has paused itself"); LetGo(); if (Button_(this, "Resume") is { } b) Click(b); return; }
        if (main != null) Match(main, (float)delta); else if (foot != null) OnFoot(foot, (float)delta); else Tale(story, (float)delta);
    }
    int tries; static Button Has(Node n, string part) { if (n is Button b && b.IsVisibleInTree() && b.Text.EndsWith(part)) return b; foreach (var c in n.GetChildren()) if (Has(c, part) is { } r) return r; return null; }
    static Button Next(Node n) { if (n is Button b && b.IsVisibleInTree() && b.Text.StartsWith("Chapter ")) return b; foreach (var c in n.GetChildren()) if (Next(c) is { } r) return r; return null; }
    // ---- the menus
    void Menu(double dt)
    {
        See(false); if ((menuT += dt) < 1.2) return; if (n == 0 && menuT < 3) return; menuT = 0; if (go.Count == 0) { if ((waited += 1.2) > 60) Finish("no game came"); return; }
        if (!taking) { taking = true; Take("menu"); return; } taking = false; var l = new List<string>(); Buttons(this, l); Say("buttons: " + string.Join(", ", l)); string name = go.Peek(); if (name.StartsWith("type:")) { go.Dequeue(); if (Find<LineEdit>(this) is { } box) { var at = box.GetViewport().GetScreenTransform() * box.GetGlobalRect().GetCenter(); mouse = at; Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at }); Hold(MouseButton.Left, true); Hold(MouseButton.Left, false); foreach (char ch in name[5..]) foreach (bool on in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { Unicode = ch, Pressed = on }); Say("typed " + name[5..]); } return; } var b = name == "@match" ? Has(this, " players") : Button_(this, name); if (b == null && name == "@match" && tries++ < 60) { Say("no match in the list yet"); return; } go.Dequeue(); if (b == null) { Finish($"no button {name}"); return; } Click(b);
    }
    void Click(Button b) { var at = b.GetViewport().GetScreenTransform() * b.GetGlobalRect().GetCenter(); mouse = at; Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at }); Hold(MouseButton.Left, true); Hold(MouseButton.Left, false); Say($"clicks {b.Name} at {at.X:F0},{at.Y:F0}"); }

    // ---- the matches
    void Match(Main g, float dt)
    {
        if (g.Loading || g.World?.Match == null) { See(false); return; } var cam = Find<ChaseCamera>(g); var P = g.Player; var w = g.World; menuT = 0; if (Script(g, dt)) return; if (human == null) { human = new HumanPilot(w.Match, seed); Say($"loaded, mouse {Input.MouseMode}"); }
        if (w.Match.Ending != Ending.None || g.Knock.Close > 0.05f) { if (w.Match.Ending != Ending.None) LetGo(); if (clockT >= endAt) { endAt = clockT + 0.4; Say($"the end: {w.Match.Ending} at {w.Time:F1} s, close {g.Knock.Close:F2}"); Take($"end_{clockT:0000.0}"); LetGo(); return; /* what follows would switch the picture off again */ } else See(false); if (w.Match.Ending != Ending.None) return; }   /* the last blow and what follows it: a picture every 0.4 s */
        human.Step(w); var c = P.In; P.In = default; if (Main.Arg("stand") != null) c = default; /* a player who does nothing, to see the hero lose */ bool moves = c.MoveX * c.MoveX + c.MoveZ * c.MoveZ > 0.01f; Turn(cam, human.Now is HumanPilot.Doing.Fight ? c.AimYaw : moves ? MathF.Atan2(c.MoveX, c.MoveZ) : cam.Yaw, dt); Walk(cam, c.MoveX, c.MoveZ);
        Hold(Key.Shift, c.Run || c.Dash); Hold(MouseButton.Left, c.Bite); Hold(MouseButton.Right, c.Breath); Hold(Key.G, c.Guard); Hold(Key.E, c.Sweep); Hold(Key.Space, c.Stomp);
        Shots(w.Time, $"R {P.R:F2} at {P.X:F0},{P.Z:F0} eaten {P.Eaten} health {w.Match.Brawl.Health(P.Id):F2} does {human.Now} wedged {human.Wedged}");
    }
    /* what somebody types who has never made anything: letter by letter, a new thing every twenty seconds or when a monster is near */
    static readonly string[] Tries = { "piano", "wall", "a big dog", "trampoline", "dragon", "unicorn with laser eyes", "banana skin", "helicopter", "rocket", "a very sad clown" }; int tried, letter = -1; float typeAt = 6;
    static void Letter(Key k, char c) { foreach (bool on in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Unicode = on ? c : 0, Pressed = on }); }
    bool Making_(SurvivalGame g, float dt)
    {
        if (g.Maker == null || g.Game.Ending != Ending.None) return false; if (letter < 0 && ((typeAt -= dt) > 0 || !g.Game.Person.Here)) return false; string s = Tries[tried % Tries.Length]; if (letter < 0) { LetGo(); Letter(Key.T, 't'); letter = 0; typeAt = 0.2f; return true; }
        if ((typeAt -= dt) > 0) return true; typeAt = 0.12f; if (letter < s.Length) { char c = s[letter++]; Letter(c == ' ' ? Key.Space : Key.A + (c - 'a'), c); if (letter == s.Length) typeAt = 0.8f; return true; } if (letter == s.Length) { letter++; Take($"typed_{tried}"); return true; } Letter(Key.Enter, '\0'); Say($"typed {s}, made so far {g.Maker.Count}, charge {g.Maker.Charge:F0}"); tried++; letter = -1; typeAt = 18; return true;
    }
    /// <summary>--end=off, caught, rescued, late: brings a night on foot to that end after eight seconds, to look at its page. Off and caught need the maker.</summary>
    static void Bring(SurvivalGame g, string how)
    {
        var G = g.Game; var p = G.Person; if (g.Maker is { } k) { foreach (var q in k.Moods) if (how == "off") q.Nerve = 0; else if (how == "caught") { q.Nerve = 0.3f; q.Trapped = true; } return; }
        p.Safe = 5; if (G.Rescue < 0) G.Elapsed = MathF.Max(G.Elapsed, G.Setup.Length - 1); else if (how == "rescued") { p.X = G.LandX; p.Z = G.LandZ; }
    }
    void OnFoot(SurvivalGame g, float dt)
    {
        if (g.Game == null || g.World.Time <= 0 && !g.IsProcessing()) return; menuT = 0; if (Main.Arg("end") is string how && g.World.Time > 8) Bring(g, how); if (Making_(g, dt)) { if (drawing == 0) See(false); return; } var cam = Find<ChaseCamera>(g); var p = g.Game.Person; runner ??= new Runner(g.Game, skill, seed); runner.Step(dt); float x = p.MoveX, z = p.MoveZ; bool use = p.WantUse, flare = p.WantFlare, dive = p.WantDive, low = p.WantCrouch, run = p.WantSprint; p.WantUse = p.WantFlare = p.WantDive = false;
        if (x * x + z * z > 0.01f) Turn(cam, MathF.Atan2(x, z), dt); Walk(cam, x, z); Hold(Key.Shift, run); Hold(Key.C, low); Hold(Key.E, use); Hold(Key.Q, flare); Hold(Key.Space, dive); Shots(g.World.Time, $"at {p.X:F0},{p.Z:F0} breath {p.Stamina:F2} chases {g.Game.Chases} searches {g.Game.Searches}");
    }
    void Tale(StoryGame g, float dt)
    {
        var r = g.Run; if (r == null) return; menuT = 0; if (r.Act is Act.Won or Act.Lost) { LetGo(); See(false); if ((waited += dt) > 2.5) { if (over == "") { over = "end"; Take("end"); } else { Say($"chapter {r.Chapter.N} {r.Act} after {r.Seconds:F0} s of play"); if (r.Act == Act.Lost || --chapters <= 0) Finish("the story part is over"); else { waited = -3; over = ""; var all = new List<string>(); Buttons(this, all); Say("buttons: " + string.Join(", ", all)); Hold(Key.Enter, true); Hold(Key.Enter, false); } } } return; }
        if (r.Scene != null) { LetGo(); sceneT += dt; if (Main.Arg("skip") != null && r.Scene.Total > 1.5f) { Hold(Key.Space, true); return; } if (sceneT > 0.7 && sceneT >= sceneNext) { sceneNext = sceneT + 5; Take($"{r.Scene.Scene.Id}_{r.Scene.Total:F0}"); } else See(false); return; }
        Hold(Key.Space, false); if (!r.Playing) return; tale ??= new StoryPilot(r, skill, seed); var P = r.Hero; tale.Step(r.World); var c = P.In; P.In = default; var cam = Find<ChaseCamera>(g); if (c.Breath) Turn(cam, c.AimYaw, dt); else if (c.MoveX * c.MoveX + c.MoveZ * c.MoveZ > 0.01f) Turn(cam, MathF.Atan2(c.MoveX, c.MoveZ), dt); Walk(cam, c.MoveX, c.MoveZ); Hold(Key.Shift, c.Run || c.Dash); Hold(MouseButton.Left, c.Bite); Hold(MouseButton.Right, c.Breath); Hold(Key.E, c.Sweep); Hold(Key.G, c.Guard); Hold(Key.Space, c.Stomp || c.Jump);
        var l = ""; for (int i = 0; i < r.GoalCount; i++) l += $" {r.Chapter.Goals[i].Id} {r.Count(i)} {100 * r.Share(i):F0}%"; Shots(r.Seconds, $"height {Growth.ModelHeight * P.R:F2} m at {P.X:F0},{P.Z:F0} eaten {P.Eaten} health {P.Health:F2}{l}");
    }
    // ---- together: another program on this or another computer
    bool netSeen; string page = ""; double pageT, bitT, wanderT; float wander; Rng dice = new(5); readonly int[] near = new int[2048]; int prey = -1; double preyT;
    /* --press="Play the monster": what is pressed in the lobby before anything else */ bool lobbied; string press = Main.Arg("press")?.Replace('_', ' ');
    void Online(Deepmaw.Game.Net.OnlineGame g, float dt)
    {
        if (!netSeen) { netSeen = true; Say($"online: {(g.Go == "host" ? "opens a match" : "joins " + g.Go)}"); } See(false); pageT += dt; var ui = Find<UiRoot>(this); string now = $"{g.Rules?.Stage} seated {g.Rules?.Seated} title {ui?.Title.Visible} says '{ui?.Title.TogetherLine}'"; if (now != page) { page = now; pageT = 0; Say($"{clockT:F1} s  {now}"); if (ui is { Party.Visible: true }) shotDue = true; }
        if (shotDue && pageT > 1) { shotDue = false; Take(g.Rules?.Stage.ToString() ?? "wait"); return; }
        if (ui is { Party.Visible: true } && !(g.Tale != null && g.Rules?.Stage == Deepmaw.Net.PartyPhase.Play) /* the page stays marked visible behind the story's own screen */) { LetGo(); if (g.Rules?.Stage == Deepmaw.Net.PartyPhase.Over) { if (pageT > 6) Finish("the result page"); return; } if (pageT > 2.5) foreach (var word in new[] { press ?? "Start", "Start", "Start now", "I am ready" }) if (Button_(ui.Party, word) is { Disabled: false } b) { if (!lobbied) { lobbied = true; pageT = 0.5; Take("lobby"); return; } pageT = 0; if (word == press) press = null; Click(b); shotDue = true; return; } return; }
        if (g.Rules?.Stage != Deepmaw.Net.PartyPhase.Play) { LetGo(); return; } if (started == 0) Say("plays: can move now"); started += dt; var w = g.World;
        if (g.Walk is { } foot) { if (Making_(foot, dt)) return; var p = foot.Me; if (runner == null) runner = new Runner(foot.Game, skill, seed + (g.Go == "host" ? 0u : 9u), p); runner.Step(dt); float x = p.MoveX, z = p.MoveZ; bool use = p.WantUse, flare = p.WantFlare, dive = p.WantDive, low = p.WantCrouch, run = p.WantSprint; var eye = Find<ChaseCamera>(foot); if (x * x + z * z > 0.01f) Turn(eye, MathF.Atan2(x, z), dt); Walk(eye, x, z); Hold(Key.Shift, run); Hold(Key.C, low); Hold(Key.E, use); Hold(Key.Q, flare); Hold(Key.Space, dive); var o = foot.Game.People; Shots(started, $"on foot at {p.X:F0},{p.Z:F0} down {p.Down} of {o.Count}, other {(o.Count > 1 ? $"{o[p == o[0] ? 1 : 0].X:F0},{o[p == o[0] ? 1 : 0].Z:F0}" : "-")} chases {foot.Game.Chases}"); return; }
        if (g.Tale is { Run: { } r } tg)
        {
            if (tg.Warming) return; if (r.Act is Act.Won or Act.Lost) { LetGo(); See(false); if ((waited += dt) > 2.5) { if (over == "") { over = "end"; Take("end"); } else Finish($"chapter {r.Chapter.N} {r.Act} after {r.Seconds:F0} s of play"); } return; }
            if (r.Scene != null) { LetGo(); sceneT += dt; if (sceneT >= sceneNext) { sceneNext = sceneT + 6; Take($"{r.Scene.Scene.Id}_{r.Scene.Total:F0}"); } return; }
            bool mate = g.Go != "host"; var me2 = mate ? r.Friend : r.Hero; var see = Find<ChaseCamera>(tg); if (!r.Playing || me2 == null || see == null) { LetGo(); return; } tale ??= new StoryPilot(r, skill, seed + (mate ? 9u : 0u), mate); var was = me2.In; tale.Step(w); var c = me2.In; me2.In = was;
            if (c.Breath) Turn(see, c.AimYaw, dt); else if (c.MoveX * c.MoveX + c.MoveZ * c.MoveZ > 0.01f) Turn(see, MathF.Atan2(c.MoveX, c.MoveZ), dt); Walk(see, c.MoveX, c.MoveZ); Hold(Key.Shift, c.Run || c.Dash); Hold(MouseButton.Left, c.Bite); Hold(MouseButton.Right, c.Breath); Hold(Key.E, c.Sweep); Hold(Key.G, c.Guard); Hold(Key.Space, c.Stomp || c.Jump);
            var l = ""; for (int i = 0; i < r.GoalCount; i++) l += $" {r.Chapter.Goals[i].Id} {r.Count(i)} {100 * r.Share(i):F0}%"; Shots(r.Seconds, $"chapter {r.Chapter.N} height {Growth.ModelHeight * me2.R:F2} m at {me2.X:F0},{me2.Z:F0} eaten {me2.Eaten} health {me2.Health:F2}{l}"); return;
        }
        var P = g.Player; var cam = g.Eye; if (P == null || cam == null || w == null) return; Monster foe = null; float fd = 1e9f; foreach (var m in w.Monsters) if (m != P && m.Alive) { float d = MathF.Sqrt((m.X - P.X) * (m.X - P.X) + (m.Z - P.Z) * (m.Z - P.Z)); if (d < fd) { fd = d; foe = m; } }
        float yaw = P.Yaw; bool walk = P.Alive, bite = false; var F = w.Food; if (prey >= 0 && (!F.Alive[prey] || (preyT += dt) > 7)) prey = -1; bool held_ = g.Fight?[P.Id] is { } me && (me.Holder >= 0 || me.Lock >= 0); if (held_) { walk = false; bite = (bitT += dt) > 0.17; }
        else if (foe != null && fd < 14 * P.R + 20 && foe.R > 1.25f * P.R) yaw = MathF.Atan2(P.X - foe.X, P.Z - foe.Z); else if (foe != null && (fd < 14 * P.R + 20 || started > 45 && foe.IsPlayer)) { yaw = MathF.Atan2(foe.X - P.X, foe.Z - P.Z); float reach = Deepmaw.Core.Combat.Tuning.Reach(P.R, foe.R); walk = fd > 0.6f * reach; bite = fd < 1.1f * reach && (bitT += dt) > 0.45; }
        else { if (prey < 0) { float bs = 0; int n = F.Near(P.X, P.Z, 25 + 15 * P.R, near, 0.12f * P.R); for (int k = 0; k < n; k++) { int f = near[k]; if (F.Want(f) > P.MaxFood) continue; float d = MathF.Sqrt((F.X[f] - P.X) * (F.X[f] - P.X) + (F.Z[f] - P.Z) * (F.Z[f] - P.Z)), v = F.Size[f] / (d + 2 * P.R) * dice.Range(0.5f, 1); if (v > bs) { bs = v; prey = f; } } preyT = 0; } if (prey >= 0) yaw = MathF.Atan2(F.X[prey] - P.X, F.Z[prey] - P.Z); else { if ((wanderT -= dt) < 0) { wanderT = 4; wander = MathF.Atan2(-P.X, -P.Z) + dice.Range(-1, 1); } yaw = wander; } }
        if (bite) bitT = 0; Turn(cam, yaw, dt); Walk(cam, walk ? MathF.Sin(yaw) : 0, walk ? MathF.Cos(yaw) : 0); Hold(MouseButton.Left, bite); Shots(started, $"R {P.R:F2} at {P.X:F0},{P.Z:F0} eaten {P.Eaten} alive {P.Alive} foe {(foe == null ? "-" : $"R {foe.R:F2} at {fd:F0} m")}");
    }
    double started; bool shotDue; double endAt;
    double sceneNext; int chapters = (int)Main.ArgF("chapters", 1);
    /// <summary>A picture when it is time; otherwise nothing is drawn, so that minutes of play take less.</summary>
    /* the line of help and the living: how long it stood, how often it lay on a body, how long the longest stood at a time */ double helped, longest, stood, lastT; int onBody, noted, spoke, lines; string lineNow = "";
    void Help(double t)
    {
        double dt = Math.Clamp(t - lastT, 0, 0.5); lastT = t; UiRoot shown = null; void Shown(Node n) { if (shown != null) return; if (n is UiRoot { Playing: true, Visible: true } u && u.Hud.IsVisibleInTree()) { shown = u; return; } foreach (var c in n.GetChildren()) Shown(c); } Shown(this); /* a chapter has an interface of its own */ if (shown?.Hud is not { } h) return; h.Bodies.Look(h); if (shown.Subs.Visible && h.Bodies.Touches(h.Said, 0)) spoke++; if (h.Worded is { } w && h.Bodies.Touches(w, 0)) noted++; if (h.Coach.Shown) { helped += dt; if (h.Coach.Now != lineNow) { lineNow = h.Coach.Now; lines++; stood = 0; Say($"help '{lineNow}' at {t:F0} s, {h.Coach.GetRect()}"); } longest = Math.Max(longest, stood += dt); if (h.Bodies.Touches(h.Coach.GetRect(), 0)) onBody++; } else if (h.Coach.Now == "") lineNow = "";
    }
    void Shots(double t, string what)
    {
        Help(t); if (t >= most && !done_) Say($"help: {lines} lines, {helped:F0} s in all, the longest {longest:F1} s; on a body in {onBody} pictures, the big words in {noted}, what is said in {spoke}");
        if (t >= most) { Take("last"); LetGo(); done_ = true; return; } if (t < next) { See(false); return; } next = t < 2 ? (t < 0.5 ? 2 : every) : next + every; Say($"{t,5:F0} s  {what}"); Take($"{t:000}");
    }
    bool done_;
    /// <summary>The window's picture is worked out or not; the engine's frames go on either way (with RenderLoopEnabled off their memory is never given back).</summary>
    bool sees = true; static readonly bool drawn = Main.Arg("film") != null; /* every picture is drawn, for a film */ void See(bool on) { on |= drawn; if (on == sees) return; sees = on; RenderingServer.ViewportSetUpdateMode(GetViewport().GetViewportRid(), on ? RenderingServer.ViewportUpdateMode.Always : RenderingServer.ViewportUpdateMode.Disabled); }
    void Take(string name) { label = $"{n++:00}_{name}"; See(true); drawing = 6; }
    void Save() { DirAccess.MakeDirRecursiveAbsolute(dir); GetViewport().GetTexture().GetImage().SaveJpg($"{dir}/{label}.jpg", 0.88f); Say($"picture {label}"); if (done_) Finish("the time is up"); }
    void Say(string s) => GD.Print("PLAY " + s);
    void Finish(string why) { if (done) return; done = true; Say($"done: {why}, {n} pictures"); GetTree().Quit(); }
}
