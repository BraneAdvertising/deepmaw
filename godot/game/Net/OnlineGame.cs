#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Deepmaw.Net;
using Godot;

namespace Deepmaw.Game.Net;

/// <summary>
/// The real island for two to four players: a small page (host, matches found in this house, an address), then the game with the core lane's own views and controls.
/// For tests after "--": --host | --join=ADDRESS | --find, --port, --players, --secs, --bot, --fight (bots that fight each other), --town (bots that walk through the houses), --cold (no drawing beforehand), --quiet=SECONDS (everybody stands still from then on), --r=SIZE, --shot=FILE
/// </summary>
public partial class OnlineGame : Node3D
{
    private World _w = null!; private WorldSim _sim = null!; private PeerTransport? _t; private HostSession? _h; private GuestSession? _g; private LanFinder? _lan; private readonly Clock _clock = new();
    private Node3D _place = new(); private SeaLifeView? _life; private ReefView? _corals; private UnderWater? _under; private LipSpray? _spray; private Drift? _drift; private Stage? _stage; private Splashes? _splash; private ChaseCamera? _cam; private Controls? _ctl; private SeaView? _sea; private IslesView? _isles; private Sounds.SoundView? _sound; private readonly Dictionary<int, KaijuView> _bodies = new(); private readonly Dictionary<int, Species> _kin = new();
    private readonly Label _text = new(), _msg = new(); private readonly VBoxContainer _page = new(), _list = new(); private readonly LineEdit _addr = new(); private string _shot = ""; private int _port = PeerTransport.DefaultPort, _players = 4; private double _secs = -1, _t0, _quiet = 1e9, _hint, _worst; private float _r = 0.4f; private bool _bot, _fight, _stroll, _cold, _warming, _find, _left, _breakList; private uint _seed = 7; private PlayerInput _in; private readonly Random _rnd = new(); private int _species;
    // ---- a match with rules (core/Net/PartyNet.cs)
    /// <summary>What the host chose; set before the node enters the tree, or on the page of this file. On a guest: what the host sent. null on the host = the open island without rules (tests).</summary>
    public PartySetup? Party; /* false: the interface has its own pages for lobby and result */ public bool OwnPages = true;
    /// <summary>Everything a lobby, a countdown or a result page needs: Stage, Roster, StartsIn, BackIn, End, Standings, AllYes, Match. null until the world is there.</summary>
    public bool Preparing => _warming; public WorldSim? Rules => _sim?.Party != null ? _sim : null;
    /// <summary>ready in the lobby; wants another match at the end</summary>
    public bool Yes; public int Round { get; private set; } /* the host has left or is gone: there is a result, but no other match */ public bool HostGone { get; private set; }
    /// <summary>How the player of this PC is called, "" = by number; and its monster. In the lobby it changes at once, at the end for the next match.</summary>
    /// <summary>guest: knocking, nobody has answered yet</summary>
    /// <summary>A guest: everybody wants another match, and the host builds it. The old page still stands.</summary>
    public bool Between { get; private set; }
    public bool Knocking => _g is { State: GuestState.Connecting } && !_left && Round == 0;
    /// <summary>GuestSession.Home</summary>
    public uint Home; public string MyName = ""; public int Kind => _species; /* the maker with friends: a maker, or 8 and the species of the monster one wants to be */ private int _role = WorldSim.MakerCard; public bool Beastly => _sim is { Roles: true } && Me >= 0 && Me < WorldSim.OnFoot; public void Role(bool monster, int species) { if (_sim is not { Roles: true } || monster && !Has(species)) return; if (monster) _species = species; _role = monster ? 8 + species : WorldSim.MakerCard; Card(); }
    public void Choose(int species) { if (!Has(species) || _sim?.Story != null || _sim?.Foot != null) return; _species = species; Card(); }
    private void Card() { int k = Party is { Kind: PartyKind.Make } or { Hunted: true } ? _role : _species; if (_h != null) _h.Card(k, MyName); else _g?.Card(k, MyName); }
    /// <summary>what a guest reads when nothing comes back</summary>
    public static readonly string Silence = "Nobody answers there. Three things to check with your friend: the match is still open; Windows on your friend's computer lets the game through its firewall; and if you are not in the same house, your friend has pressed \"Invite over the internet\" in the lobby and sent you the code from there." + (OS.GetName() == "macOS" ? " On this Mac, DEEPMAW must be allowed under System Settings, Privacy & Security, Local Network." : "");
    /// <summary>host: lets friends from other houses in (Door.cs); null until it was asked for</summary>
    public Door? Door { get; private set; } public void OpenDoor() { if (_h != null) (Door ??= new Door()).Ask(_port); }
    public int Port => _port;
    /// <summary>host only; false: not enough people</summary>
    public bool StartMatch() => _h != null && _sim != null && _sim.Start();
    /// <summary>whose body the camera follows: the own one, or somebody else's when the own is out for good</summary>
    public Monster? Watched { get; private set; }
    private PartyPages? _pages; private bool _auto, _crash, _handicap, _feed; /* --feed: every seven seconds one of the others lands in front of the host's jaws */ private float _eatAt = -1; /* tests: the host is big; so many seconds after the start most of the food is gone; the program ends without a word */ private int _again; private double _over;
    // ---- for the menu (game/Ui/GameLink.cs). Go null = the command line and the page of this file decide, as before
    public string? Go; public int Hero, Seats = 2; public uint Seed = 7; /* Idle: the menu is open, the own monster stands */ public bool Idle;
    /// <summary>Survival together: people on foot; the node that draws it and reads the keys, null in every other mode</summary>
    public SurvivalGame? Walk { get; private set; } private Runner? _runner;
    /// <summary>The story for two: the node that draws the chapter, null in every other mode</summary>
    public Deepmaw.Story.StoryGame? Tale { get; private set; } private Deepmaw.Core.Story.StoryPilot? _pilot;
    /// <summary>set by the menu: back to the title</summary>
    public Action? ToTitle;
    /// <summary>host: the next chapter, or this one again, with the same friend</summary>
    public void Onward(Core.Progress.Chapter c, Core.Progress.Checkpoint? from) { if (_h == null || Party?.Tale == null) return; Party.Tale = StoryStart.Of(Party.Tale.Save ?? new(), c, from); Rematch(); _onward = true; }
    private bool _onward; // the lobby is skipped then
    /// <summary>"Player 2", or the kind of a computer's monster</summary>
    public string Who(int actor) => _sim?.NameOf(actor) is { Length: > 0 } name ? name : _sim != null && _sim.Is(actor) ? $"Player {actor - WorldSim.OnFoot + 1}" : _w != null && actor >= 0 && actor < _w.Monsters.Count && !_w.Monsters[actor].IsPlayer && _sim?.WasPlayer(actor) != true ? _w.Monsters[actor].Species.ToString().ToUpperInvariant() : $"Player {actor + 1}";
    public World? World => _w; public ChaseCamera? Eye => _cam; public Controls? Hands => _ctl; public Monster? Player => _w != null && Me >= 0 && Me < _w.Monsters.Count ? _w.Monsters[Me] : null; public bool Hosting => _h != null; public string Line => _msg.Text; public bool Over => _left || Go != null && _t == null && _pages is not { Choosing: true };
    internal void Back() => _left = true;
    /// <summary>the fighters as this PC shows them, on host and guest alike</summary>
    public Deepmaw.Core.Combat.Brawl? Fight => _sim?.Brawl;
    public int Seated { get { int n = 0; if (_w != null) foreach (Monster m in _w.Monsters) if (m.IsPlayer && m.Alive) n++; return n; } }
    /// <summary>says goodbye and frees this node a moment later, so that the word still gets out</summary>
    public async void Leave() { Farewell(); Visible = false; _cam?.ClearCurrent(); _ctl?.QueueFree(); _ctl = null; await ToSignal(GetTree().CreateTimer(0.4), SceneTreeTimer.SignalName.Timeout); QueueFree(); }
    /// <summary>A host who goes ends the match with a result for all.</summary>
    private void Farewell() { if (_t == null) return; if (_h != null) { if (Rules is { } r && r.Stage is PartyPhase.Play or PartyPhase.Countdown) r.Finish(PartyEnd.HostLeft); _h.Step(); _h.Close(); } else if (!HostGone) _g?.Bye(); }
    public override void _ExitTree() { Door?.Close(); _t?.Dispose(); _t = null; _lan?.Dispose(); _lan = null; }
    private readonly ulong _token = (ulong)Random.Shared.NextInt64();

    public override void _Ready()
    {
        var ui = new CanvasLayer(); AddChild(ui); foreach (Label l in new[] { _text, _msg }) { l.AddThemeFontSizeOverride("font_size", 20); l.AddThemeConstantOverride("outline_size", 6); l.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.6f)); ui.AddChild(l); } _text.Position = new Vector2(24, 18); _msg.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide); _msg.OffsetTop = 90; _msg.HorizontalAlignment = HorizontalAlignment.Center;
        Log.Begin(); CardBook.Begin(this); AddChild(_place); AddChild(_pages = new PartyPages(this)); if (Go != null) { _bot = Main.Arg("ride") != null || Main.Arg("pose") != null; ui.Visible = false; _species = Hero; _players = Math.Clamp(Seats, 2, 4); _seed = Seed; if (Go == "host") { if (Party == null && OwnPages) _pages.Choose(new PartySetup { Seed = _seed, Players = _players, Kind = _players == 2 ? PartyKind.Duel : PartyKind.Free }); else { Party ??= new PartySetup { Seed = _seed, Players = _players }; Host(); } } else { _addr.Text = Go; Typed(); } return; }
        string mode = "", to = ""; foreach (string a in OS.GetCmdlineUserArgs()) { string[] p = a.Split('=', 2); string v = p.Length > 1 ? p[1] : ""; var c = CultureInfo.InvariantCulture; switch (p[0]) { case "--host": mode = "host"; break; case "--join": mode = "join"; to = v; break; case "--find": mode = "find"; break; case "--door": _door = true; break; case "--lease": Door.Lease = int.Parse(v); break; case "--name": MyName = v; break; case "--become": _become = int.Parse(v); break; case "--port": _port = int.Parse(v); break; case "--players": _players = int.Parse(v); (Party ??= new()).Players = _players; break; case "--secs": _secs = double.Parse(v, c); break; case "--quiet": _quiet = double.Parse(v, c); break; case "--r": _r = float.Parse(v, c); break; case "--bot": _bot = true; break; case "--cold": _cold = true; break; case "--mode": (Party ??= new()).Kind = Enum.Parse<PartyKind>(v, true); break; case "--rivals": (Party ??= new()).Rivals = int.Parse(v); break; case "--length": (Party ??= new()).Length = float.Parse(v, c); break; case "--truce": (Party ??= new()).Truce = float.Parse(v, c); break; case "--hour": (Party ??= new()).Hour = float.Parse(v, c); break; case "--weather": (Party ??= new()).Weather = Enum.Parse<Weather>(v, true); break; case "--feed": _feed = true; break; case "--handicap": _handicap = true; break; case "--eaten": _eatAt = float.Parse(v, c); break; case "--crash": _crash = true; break; case "--enough": _enough = int.Parse(v); break; case "--chapter": (Party ??= new()).Kind = PartyKind.Story; Party.Tale = StoryStart.Of(new Core.Progress.Profile { SeenIntro = true }, Core.Progress.StoryMap.Find(v)); break; case "--height": { var t = Party!.Tale!; var life = t.Hero; life.HeightM = double.Parse(v, c); t.Save!.Enter[t.Chapter.Id] = life; Party.Tale = StoryStart.Of(t.Save, t.Chapter); break; } case "--stall": _stall = int.Parse(v); break; case "--pic": _pic = int.Parse(v); break; case "--patience": _patience = float.Parse(v, c); break; case "--auto": _auto = true; break; case "--again": _again = int.Parse(v); break; case "--town": _bot = _stroll = true; break; case "--fight": _bot = _fight = true; break; case "--shot": _shot = v; break; case "--other-island": _breakList = true; break; case "--species": _species = int.Parse(v); break; } }
        if (mode == "") Page(ui); else if (mode == "host") { if (!OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--mode") || a.StartsWith("--chapter"))) Party = null; Host(); } else if (mode == "join") Join(to, _port); else { _find = true; _lan = new LanFinder(false); }
    }

    // ---- the page before a match
    private void Page(CanvasLayer ui)
    {
        _page.SetAnchorsPreset(Control.LayoutPreset.Center); _page.CustomMinimumSize = new Vector2(420, 0); _page.Position = new Vector2(-210, -200); _page.AddThemeConstantOverride("separation", 12); ui.AddChild(_page); void B(Control parent, string t, Action a) { var b = new Button { Text = t, CustomMinimumSize = new Vector2(0, 48) }; b.Pressed += a; parent.AddChild(b); }
        _page.AddChild(new Label { Text = "Play together", HorizontalAlignment = HorizontalAlignment.Center }); B(_page, "Host a match", () => { _page.Visible = false; _pages!.Choose(new PartySetup { Seed = GD.Randi(), Players = _players }); }); ((Button)_page.GetChild(1)).CallDeferred(Control.MethodName.GrabFocus); _page.AddChild(new Label { Text = "Matches in this house" }); _page.AddChild(_list); _page.AddChild(new Label { Text = "Or a friend's address" }); _addr.PlaceholderText = "192.168.1.20"; _addr.TextSubmitted += s => Typed(); _page.AddChild(_addr); B(_page, "Join", Typed); _lan = new LanFinder(false);
    }
    private void Typed() { string s = _addr.Text.Trim(); int port = _port, k = s.LastIndexOf(':'); if (k > 0 && s.IndexOf(':') == k && int.TryParse(s[(k + 1)..], out int p)) { port = p; s = s[..k]; } if (s != "") Join(s, port); }
    private int _shown = -1;
    private void Refresh() { if (_lan == null || !_page.Visible || _lan.Matches.Count == _shown) return; _shown = _lan.Matches.Count; foreach (Node n in _list.GetChildren()) n.QueueFree(); foreach (var f in _lan.Matches.Values) { var b = new Button { Text = $"{f.Name}   {f.Players} of {f.Seats}", CustomMinimumSize = new Vector2(0, 44) }; b.Pressed += () => Join(f.Address, f.Port); _list.AddChild(b); } }

    // ---- a match
    public void Host(PartySetup? party = null)
    {
        if (party != null) Party = party; if (Party != null) { Party.Fit(); _players = Party.Players; if (Go != null) Party.Seed = _seed; else _seed = Party.Seed; if (_r != 0.4f) Party.StartR = _r; }
        _t = PeerTransport.Host(_port, _players - 1, out Error e); if (_t == null) { Say(e == Error.CantCreate || e == Error.AlreadyInUse ? "Another match is already open on this PC." : "Could not open the match."); return; }
        Open(); _lan?.Dispose(); _lan = new LanFinder(true) { Answer = () => { int n = 0; for (int i = 0; i < _players; i++) if (_h!.IsIn(i)) n++; return (_port, MyName.Length > 0 ? MyName : System.Environment.MachineName, _h!.Closed && n < _players ? n + LanFinder.Runs : n, _players); } }; _page.Visible = false; if (Party == null) Say("Waiting for friends. You can start eating.");
    }
    /// <summary>host: the world and the session, for the first match and for every other with the same people</summary>
    private void Open()
    {
        if (_h == null) Deepmaw.Game.Net.Door.Tidy();
        Build(); var list = WorldSim.ListOf(_w); /* before a chapter puts its animals there: a guest compares at the same moment */ _sim = new WorldSim(_w, true, (seat, species) => { Monster m = WorldSim.Shore(_w, seat, Has(species) ? species : 0, Party != null ? _w.Setup.StartR : _r); if (_fight && Party == null) foreach (Power p in new[] { Power.Dash, Power.Sweep, Power.Ray, Power.Stomp }) m.Powers.SetLevel(p, 2); return m; }, Party);
        byte[] match = [.. BitConverter.GetBytes(_seed), .. BitConverter.GetBytes(list), .. Party?.Write() ?? []]; _h = _h != null ? new HostSession(_h, _sim, match) : new HostSession(_t!, _sim, _players, _species, match); _sim.SeenBy = _h.SeenBy; _sim.Waiting = _h.Waiting; _sim.Loading = _h.Loading; Card(); _h.Changed = (s, came) => Say((_sim.Names[s] is { Length: > 0 } n ? n : $"Player {s + 1}") + (came ? " joined" : " left"));
    }
    /// <summary>the rules while they are played, for what is only told then</summary>
    private WorldSim? Seen => _sim is { Hunted: true, Stage: PartyPhase.Play } ? _sim : null;
    /// <summary>Host: which other modes these people can play without anybody leaving. The places were given out when the match was opened, so only what fits that many.</summary>
    public IEnumerable<(PartyKind Kind, bool Hunted, string Name)> Others() { if (_h == null || Party is not { } p || p.Kind == PartyKind.Story) yield break; foreach (var (k, h, name) in new[] { (PartyKind.Duel, false, "Duel"), (PartyKind.Feast, false, "Feast"), (PartyKind.Free, false, "Free Play"), (PartyKind.Last, false, "Last one"), (PartyKind.Survive, false, "Survival"), (PartyKind.Survive, true, "Survival, one of us is the monster"), (PartyKind.Make, false, "Maker") }) if ((k != p.Kind || h != p.Hunted) && (k == PartyKind.Duel ? _players == 2 : k != PartyKind.Last || _players >= 3)) yield return (k, h, name); }
    /// <summary>Host, in the lobby or on the last page: another mode with the same people, at the same hour and in the same weather. Everybody comes along.</summary>
    public bool Switch(PartyKind kind, bool hunted)
    {
        if (_h == null || Party is not { } p || Rules is not { Stage: PartyPhase.Lobby or PartyPhase.Over, AnyLoading: false }) return false; Party = new PartySetup { Kind = kind, Hunted = hunted, Players = _players, Hour = p.Hour, Weather = p.Weather, Level = p.Level, Deaf = p.Deaf, Rivals = kind is PartyKind.Make ? 1 : kind is PartyKind.Survive ? 2 : kind is PartyKind.Free or PartyKind.Last ? Math.Clamp(4 - _players, 0, 1) : 0, Length = Main.Arg("length") != null ? p.Length : 0 }.Fit(); _role = WorldSim.MakerCard; Again(false); return true;
    }
    private void Rematch() => Again(true);
    private void Again(bool turns) { if (turns && Party!.Hunted) { /* the next one is the monster, until each has been */ int m = Math.Max(0, _sim.Monsters); for (int k = 1; k <= _sim.Roster.Length; k++) if (_sim.Roster[(m + k) % _sim.Roster.Length].In) { Party.Turn = (m + k) % _sim.Roster.Length; break; } _role = WorldSim.MakerCard; } Round++; Yes = false; _over = 0; Party!.Seed = ++_seed; _h!.Announce(); (_t as PeerTransport)?.Flush(); Open(); }
    private void Join(string address, int port)
    {
        if (_t != null) return; _toAddr = address; _toPort = port; _t = PeerTransport.Join(address, port, out Error e); if (_t == null) { Say("That address does not work."); return; } _page.Visible = false; Say("Connecting\u2026"); Enter();
    }
    // ---- a guest whose line is cut, or whose PC stood still for too long: the host keeps its place for a minute (HostSession), so it knocks again
    private string _toAddr = ""; private int _toPort; private double _lostFor = -1, _knock; private float _patience = 40; private float Tries => Rules is { Stage: PartyPhase.Lobby } && _patience > 0 ? 120 : _patience; /* nothing is lost in a lobby */ private int _held, _back, _stall, _pic, _enough; /* tests: seconds to build the world, milliseconds more for each picture */ public bool Rejoining => _lostFor >= 0; /* seconds it goes on trying */ public float TryingFor => (float)Math.Max(0, Tries - _lostFor); /* out for good: there is no match and no result to show */ public bool Gone => _left;
    /// <summary>The very first knock is given up by the engine after at most 30 s, and a host that loads may answer later than that: once more, up to a minute in all.</summary>
    private bool Again(double dt) { if (_sim != null || _g!.State is not (GuestState.Connecting or GuestState.Lost) || _left) return false; _first += Math.Min(dt, 1); if (_g.State != GuestState.Lost || _first > FirstTries || _t is { Known: true }) return false; _t?.Dispose(); _t = PeerTransport.Join(_toAddr, _toPort, out _); if (_t == null) return false; Enter(); return true; }
    /// <summary>The match runs and lets nobody in just now: this PC stays at the door and knocks again every four seconds, until it is over. True as long as it waits there.</summary>
    public bool Queued { get; private set; } private double _door4;
    private bool AtTheDoor(double dt) { if (_sim != null) { Queued = false; return false; } if (_g!.State != GuestState.Refused || _g.Why != Refusal.Closed) return false; if (!Queued) { Queued = true; _door4 = 4; } if ((_door4 -= dt) > 0) return true; _door4 = 4; _first = 0; _t?.Dispose(); _t = PeerTransport.Join(_toAddr, _toPort, out _); if (_t == null) return false; Enter(); return true; }
    private double _first; public const int FirstTries = 60;
    /// <summary>true: still out, nothing to show from the host</summary>
    private bool Rejoin(double dt)
    {
        if (_lostFor < 0) { if (_g!.State != GuestState.Lost || _sim == null || HostGone || _left || _patience <= 0 || Rules is { Stage: PartyPhase.Over }) return false; _lostFor = 0; _knock = 0; }
        if (_g!.State == GuestState.Playing) { _lostFor = -1; _back++; Say("Connected again"); return false; }
        _lostFor += Math.Min(dt, 1); _knock -= dt; if (_g.State is GuestState.Refused or GuestState.Ended || _lostFor > Tries) { _lostFor = -1; if (_sim!.HostGone(_g.State == GuestState.Ended)) HostGone = true; else { _left = true; _msg.Text = "The connection to the host was lost."; } return true; }
        if (_knock <= 0 && _t is { Up: true } && _held++ < 3) _knock = 8; /* the host has the line but is slow to answer: no use in ringing off */ if (_knock <= 0) { _knock = 8; _held = 0; _t?.Dispose(); _t = null; _t = PeerTransport.Join(_toAddr, _toPort, out _); if (_t == null) { _left = true; _msg.Text = "The connection to the host was lost."; return true; } Enter(); } _msg.Text = $"Connection lost. Trying again\u2026 {Math.Ceiling(Tries - _lostFor):0}"; _hint = 1; return true;
    }
    /// <summary>guest: a session, for the first match and for every other; the world is built when the host has said which</summary>
    private void Enter()
    {
        var sim = new Later(); var g = _g = new GuestSession(_t!, sim, _species, _token) { Home = Home, Busy = DisplayServer.GetName() != "headless" }; Card();
        var had = Party?.Kind; g.Welcomed = () => { if (g.Match.Length >= 4) _seed = BitConverter.ToUInt32(g.Match); Party = g.Match.Length > 8 ? PartySetup.Read(g.Match.AsSpan(8)) : null; if (had != null && had != Party?.Kind) _role = WorldSim.MakerCard; /* the host has changed the mode: nobody is a monster by an old choice */ if (Party is { Kind: PartyKind.Make } or { Hunted: true }) Card(); Build(); if (_stall > 0) System.Threading.Thread.Sleep(_stall * 1000); if (g.Match.Length < 8 || BitConverter.ToUInt32(g.Match, 4) != WorldSim.ListOf(_w) || _breakList) { g.Bye(); _left = true; _msg.Text = "This PC built a different island than your friend's. Both need the same version of the game."; GD.Print("DIFFERENT ISLAND"); return; } _sim = new WorldSim(_w, false, null, Party) { Own = g.Actor }; Between = false; if (_stroll) _sim.Compared = t => { if (t % 30 == 0) _towns[t] = _sim.TownHash(); }; sim.Real = _sim; if (Party != null) _players = Party.Players; Say(""); };
    }
    private void Build()
    {
        _me = -1; WorldSim.Beside = DisplayServer.GetName() != "headless" || Party is { Kind: PartyKind.Make };
        RemoveChild(_place); _place.QueueFree(); AddChild(_place = new Node3D()); MoveChild(_place, 0); _bodies.Clear(); _names.Clear(); _kin.Clear(); _cam = null; _ctl = null; _sound = null; _sim = null!; Watched = null; Walk = null; _runner = null; _maker = null; Tale = null; _pilot = null; if (Party is { Kind: PartyKind.Story }) { StoryStart.Voice ??= Deepmaw.Story.VoiceBox.Lines(); StoryStart.Words = Deepmaw.Story.StoryGame.Keys; } _stage = null;   // everything of the match before
        if (Party != null) _w = Party.Build(); else { _w = new World(_seed); Populate.Town(_w); _w.Isles = new Isles(_w, true); }   // the wide sea is open on every PC, or the lists of things differ
        if (Party is { Kind: PartyKind.Survive or PartyKind.Story or PartyKind.Make }) return;   // SurvivalGame, StoryGame draw it
        _place.AddChild(_stage = new Stage(_w, Party?.Hour ?? 16)); if (_quality == null) AddChild(_quality = new Quality()); /* never the one of the title picture: that goes away while this match gets ready */ _place.AddChild(_sea = new SeaView(_w.Island, _w.Sea)); _place.AddChild(_under = new UnderWater()); _place.AddChild(_spray = new LipSpray(_w.Island, _w.Sea)); _place.AddChild(_corals = new ReefView(_w)); _place.AddChild(_drift = new Drift(_w)); _splash = _stage.Splash; _splash.Sea = _sea; _place.AddChild(_life = new SeaLifeView(_w, _splash));
        _place.AddChild(_isles = new IslesView(_w)); _isles.OfHome.AddRange(_stage.OfHome); _isles.OfHome.Add(_corals); _isles.OfHome.Add(_life); _isles.HomeTaken += _sea.NoCoast; _isles.HomeTaken += _stage.NoTown; _stage.Far(_isles); World w = _w; 
    }
    /// <summary>a guest knows its world only after the host's welcome; until then there is nothing to simulate</summary>
    private sealed class Later : INetSim
    {
        public INetSim? Real; private ActorState _none; public void Step(int t, ReadOnlySpan<PlayerInput> i) => Real?.Step(t, i); public int ActorCount => Real?.ActorCount ?? 0; public bool There(int i) => Real?.There(i) ?? false; public ref ActorState Actor(int i) { if (Real != null) return ref Real.Actor(i); return ref _none; }
        public int Join(int s, int k) => Real!.Join(s, k); public void Leave(int s) => Real?.Leave(s); public int TakeEvents(Span<WorldEvent> x) => Real?.TakeEvents(x) ?? 0; public void Apply(in WorldEvent e) => Real?.Apply(e); public void PredictOwn(ref ActorState s, in PlayerInput p, int t) => Real?.PredictOwn(ref s, p, t); public void Between(ref ActorState a, in ActorState q, double v) => Real?.Between(ref a, q, v); public ushort Presses => Real?.Presses ?? 0; public bool Urgent => Real?.Urgent ?? false; public void Extra(int seat, ref BitWriter w, int bits) => Real?.Extra(seat, ref w, bits); public void TakeExtra(ref BitReader r, int tick, int now) => Real?.TakeExtra(ref r, tick, now); public int Doubt() => Real?.Doubt() ?? -1; public void Doubted(int id) => Real?.Doubted(id); public void Card(int s, int k, string n) => Real?.Card(s, k, n); public void Wish(int s, string t, float x, float y, float z, float yaw) => Real?.Wish(s, t, x, y, z, yaw); public bool Wants(out (string text, float x, float y, float z, float yaw) w) { w = default; return Real?.Wants(out w) ?? false; } public int ActorAt(int s) => Real?.ActorAt(s) ?? -1; public bool Again => Real?.Again ?? false; public Ear Hears(int a, int b) => Real?.Hears(a, b) ?? default; public bool Mates(int a, int b) => Real?.Mates(a, b) ?? true; public void Silent(int s) => Real?.Silent(s);
    }
    /// <summary>are this species' models in the game yet? (the kaiju lane adds them)</summary>
    private static bool Has(int species) => ResourceLoader.Exists(KaijuModel.File((Species)Math.Clamp(species, 0, 3), 0));
    private readonly Dictionary<int, Label3D> _names = new();
    private void Say(string s) { _msg.Text = s; _hint = s == "" ? 0 : 4; }
    /// <summary>The own body's number. While a guest knocks again after a cut line it keeps the last one: the screen goes on showing that world, the tries and, if nobody answers, the result.</summary>
    public int Me { get { if (_h != null) return _h.ActorOf(0); if (_g is { Actor: >= 0 }) _me = _g.Actor; return _me; } }
    private int _me = -1;
    /// <summary>Somebody who is in but has not said a word for two seconds: "Waiting for Bo". "" = everybody answers.</summary>
    public string WaitsFor { get { if (Rejoining || HostGone || _left || Rules is not { } q) return ""; if (_h == null) return _g is { State: GuestState.Playing, Silence: > 2 } ? $"Waiting for {HostName}\u2026" : ""; for (int s = 1; s < 4; s++) if (_h.Quiet(s) > 2) return $"Waiting for {Who(q.Roster[s].Actor)}\u2026"; return ""; } }
    private string HostName => Rules!.Names[0] is { Length: > 0 } n ? n : "the host";
    /// <summary>a word about a seat for the lobby: it loads, or does not answer just now</summary>
    public string Trouble(int seat) => _h != null ? _h.IsIn(seat) && _h.Loading(seat) ? "loading\u2026" : _h.Quiet(seat) > 2 ? "does not answer" : "" : seat == 0 && _g is { State: GuestState.Playing, Silence: > 2 } ? "does not answer" : "";

    /// <summary>Real time since the last picture. Godot's own delta stops at about an eighth of a second, so on a slow PC the match would fall behind everybody else's.</summary>
    private double Real(double dt) { ulong t = Time.GetTicksUsec(); double d = _lastPic == 0 ? dt : (t - _lastPic) / 1e6; _lastPic = t; return d; }
    private ulong _lastPic; private string _was = ""; private double _mid = Main.ArgF("mid", 0); /* tests: the picture and the report that many seconds after the match has begun */
    public override void _Process(double dt)
    {
        if (_pic > 0) System.Threading.Thread.Sleep(_pic); dt = Real(dt);
        _t0 += dt; _lan?.Update(dt); Refresh(); if (_find && _t == null && _lan != null) foreach (var f in _lan.Matches.Values) { Join(f.Address, f.Port); break; }
        if (_mid > 0 && Rules is { Stage: PartyPhase.Play } && (Main.Arg("star") == null || _sim?.Story?.Match?.Finale != null)) { _secs = _t0 + _mid; _mid = 0; }
        if (_secs > 0) { string at = $"{(_h != null ? $"host, in {(_h.IsIn(1) ? 1 : 0)} loading {_h.Loading(1)}" : $"guest {_g?.State} busy {_g?.Busy}")} {Rules?.Stage}"; if (at != _was) { _was = at; GD.Print($"ONLINE {_t0:0.0} s {at}, {Engine.GetProcessFrames()} pictures"); } }
        ulong u = Time.GetTicksUsec(); if (_t != null) Play((float)dt); if (_t0 > 5) _worst = Math.Max(_worst, (Time.GetTicksUsec() - u) / 1000.0); if ((_hint -= dt) < 0 && !_left) _msg.Text = _g is { State: GuestState.Playing, Silence: > 2 } ? "Connection lost. Waiting\u2026" : "";
        if (_secs > 0 && _t0 >= _secs) { _secs = -1; Report(); }
    }
    /// <summary>talking with the friends: one for the whole meeting, over all matches</summary>
    public VoiceLine? Voice { get; private set; }
    private void Voices()
    {
        if (Voice != null || Rules == null) return; AddChild(Voice = new VoiceLine { Send = d => { if (_h != null) _h.Speak(d); else _g?.Speak(d); }, Say = (team, s) => _h != null ? _h.Say(team, s) : _g?.Say(team, s) ?? false, Heard = () => _h != null ? _h.Heard : _g?.Heard, Read = () => _h != null ? _h.Read : _g?.Read, Making = () => Walk?.Maker != null, Teams = () => Rules is { Roles: true, Stage: PartyPhase.Play }, Warn = () => Me >= WorldSim.OnFoot ? "The monster reads this" : "", Page = () => Rules is { Stage: PartyPhase.Lobby or PartyPhase.Over }, Tight = () => Rules is { Stage: PartyPhase.Play } && Me is >= 0 and < WorldSim.OnFoot, Still = () => _sim?.Story?.Match?.Finale != null,
            Others = () => { var o = new List<(int, string)>(); if (Rules is { } q) for (int s = 0; s < q.Roster.Length; s++) if (q.Roster[s] is { In: true } t && t.Actor != Me) o.Add((s, Voice!.Name_(s))); return o; }, /* whoever plays a monster gets no sign and no name of the people: they hide from it */ Hidden = s => Rules is { Roles: true, Stage: PartyPhase.Play } q && Me is >= 0 and < WorldSim.OnFoot && (uint)s < (uint)q.Roster.Length && q.Roster[s].Actor >= WorldSim.OnFoot, Lift = s => Rules is { } q && (uint)s < (uint)q.Roster.Length && q.Roster[s].Actor is >= 0 and var a && a < _w.Monsters.Count ? 0.35f * Growth.ModelHeight * _w.Monsters[a].R : 0.7f, Sound = () => (Walk?.Sound ?? Tale?.Sound ?? _sound)?.Speech, Beast = s => Rules is { } q && (uint)s < (uint)q.Roster.Length && q.Roster[s].Actor is >= 0 and var a && a < _w.Monsters.Count ? (_w.Monsters[a].Species, _w.Monsters[a].R) : null, Reach = s => { if (Rules is not { } q || Me < 0 || (uint)s >= (uint)q.Roster.Length || q.Roster[s].Actor is not (>= 0 and var a)) return Talk.Gone; float R(int k) => k < _w.Monsters.Count ? _w.Monsters[k].R : 0; return Talk.Reach(a >= WorldSim.OnFoot, Me >= WorldSim.OnFoot, R(a), R(Me)); },
            Name_ = s => Rules is { } q && (uint)s < (uint)q.Names.Length && q.Names[s] is { Length: > 0 } n ? n : $"Player {s + 1}", Place = s => Rules is { } q && (uint)s < (uint)q.Roster.Length ? q.Roster[s].Actor is var a && a >= WorldSim.OnFoot ? q.Foot is { } f && a - WorldSim.OnFoot < f.People.Count && f.People[a - WorldSim.OnFoot] is var p ? new Vector3(p.X, p.Y + 1.6f, p.Z) : null : a >= 0 && a < _w.Monsters.Count && _w.Monsters[a] is var m ? new Vector3(m.X, m.Y + 0.9f * Growth.ModelHeight * m.R, m.Z) : null : null });
    }
    private void Play(float dt)
    {
        Voices(); if (Walk != null) _in = WorldSim.Pack(Walk.Wish()); else if (Tale != null) _in = Tale.Warming ? default : WorldSim.Pack(Tale.Wish()); else if (_ctl != null) _in = WorldSim.Pack(_ctl.Read()); if (Idle || VoiceLine.Typing || _warming || _sim?.Story?.Match?.Finale != null) _in = default; if (_bot) Bot(); if (_t0 > _quiet) _in = default; if (Rules is { } q) { if (_auto) Automatic(q, dt); if (q.Frozen) _in = default; if (Yes && q.Stage is PartyPhase.Lobby or PartyPhase.Over && Yes) _in.Buttons |= WorldSim.Yes; if (_h != null && q.Stage == PartyPhase.Over && q.AllYes) { Rematch(); return; } }
        int patience = Rules is { Stage: PartyPhase.Lobby or PartyPhase.Over } ? NetConst.LobbyTicks : NetConst.LostTicks * (int)Main.ArgF("calm", 1) /* tests: a software card takes ten seconds for a picture */; if (_h != null) _h.Patience = patience; else if (_g != null) _g.Patience = patience;
        if (_h != null) { _h.Input = _in; int n = _clock.Advance(dt, 15); for (int i = 0; i < n; i++) { _h.Closed = _sim.Shut; Walk?.Keep(); _h.Step(); if (_stroll && _h.Tick % 10 == 0) Vehicles(_h.Tick); if (_fight) _book.Look(_sim, _h.Tick); if (_stroll && _h.Tick % 30 == 0) _towns[_h.Tick] = _sim.TownHash(); } }
        else if (_g != null)
        {
            if (_g.Busy && _sim != null && (Tale != null ? !Tale.Warming : Walk != null || _cam != null && !_warming)) _g.Busy = false; _g.Input = _in; if (!HostGone) _g.Update(dt); if (AtTheDoor(dt) || Again(dt) || Rejoin(dt)) return; if (_g.State == GuestState.Again) { Between = true; Round++; Yes = false; _over = 0; if (Party is not { Kind: PartyKind.Make }) _role = WorldSim.MakerCard; Enter(); return; } if (!HostGone && _g.State is GuestState.Ended or GuestState.Lost && _sim != null && _sim.HostGone(_g.State == GuestState.Ended)) HostGone = true; if (!HostGone && _g.State == GuestState.Playing && _sim != null) { _sim.Show(_g); if (_stroll && (int)Math.Floor(_g.ViewTick) % 10 == 0) Vehicles((int)Math.Floor(_g.ViewTick)); if (_fight) _book.Look(_sim, (int)Math.Floor(_g.ViewTick), _g.Actor); } else if (_g.State != GuestState.Connecting && _g.State != GuestState.Playing && !_left && !HostGone) { _left = true; _msg.Text = _g.State switch { GuestState.Refused => _g.Why switch { Refusal.Full => "This match is full. Wait until it is over, or open one yourself.", Refusal.Version => "You and your friend have different versions of the game. Both unpack the same file, then it works.", _ => "This match has begun already, nobody new can come in. Ask your friend to tell you when it is over." }, GuestState.Ended => "The host has ended the match.", _ => _t is not { Error: "" } ? Silence : "The connection to the host was lost." }; }
        }
        if (_sim is { Foot: { } foot }) { if (Walk == null && Me >= 0 && Me - WorldSim.OnFoot < foot.People.Count) { _place.AddChild(Walk = new SurvivalGame { Of = _w, Linked = foot, Craft = _sim.Craft!, Glow = i => Seen is { } q ? q.Glows[i] : 0, Lock = () => Seen?.Locks ?? -1, Spotted = () => Seen?.Spotted ?? 0, Denied = () => _sim.Denied, Beast = () => Beastly && Me < _w.Monsters.Count ? _w.Monsters[Me] : null!, Mine = () => Me - WorldSim.OnFoot, Called = k => Who(WorldSim.OnFoot + k), Between = _h != null ? () => _clock.Blend : null! }); } return; }
        if (_sim is { Story: { } tale })
        {
            if (Tale == null && Me >= 0 && Me < _w.Monsters.Count && (_h != null || tale.Friend != null)) { bool host = _h != null; _place.AddChild(Tale = new Deepmaw.Story.StoryGame { Shared = _w, Linked = tale, film0 = Party!.Tale!.Newsreel, Mine = () => _w.Monsters[Me], Called = () => _sim.Names[host ? 1 : 0], Silent = () => Rejoining ? $"Connection lost. Trying again\u2026 {MathF.Ceiling(TryingFor):0}" : WaitsFor, Between = host ? () => _clock.Blend : null!, Skip = host ? _sim.SkipScene : null!, Onward = host ? Onward : null!, Home = () => { if (ToTitle != null) ToTitle(); else _left = true; } }); }
            if (_onward && Tale is { Warming: false } && Rules!.Stage == PartyPhase.Lobby && Rules.Start()) _onward = false; return;
        }
        if (_sim == null || _stage == null) return; _stage.Fights ??= _sim.Brawl; _stage.Troops ??= _sim.Army; float blend = _h != null ? _clock.Blend : 1; for (int i = 0; i < _w.Monsters.Count; i++) if (!_bodies.TryGetValue(i, out KaijuView? old) || _kin[i] != _w.Monsters[i].Species) { if (old != null) { old.QueueFree(); _names[i].QueueFree(); } _kin[i] = _w.Monsters[i].Species; var v = new KaijuView(_w.Monsters[i], _w); _place.AddChild(v); _bodies[i] = v; Fx.Body(v); Look.Edge(v); var l = new Label3D { Text = Rules != null && _w.Monsters[i] is { IsPlayer: false } r ? r.Species.ToString().ToUpperInvariant() : "Player " + (i + 1), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FixedSize = true, PixelSize = 0.0012f, FontSize = 40, OutlineSize = 12, NoDepthTest = true }; _place.AddChild(l); _names[i] = l; }
        if (_cam == null && Me >= 0 && Me < _w.Monsters.Count) { Watched = _w.Monsters[Me]; _place.AddChild(_cam = new ChaseCamera(Watched) { Ground = _w.Island, Houses = _w.Town, Scene = _w }); _place.AddChild(_ctl = new Controls(_cam)); _place.AddChild(_sound = new Sounds.SoundView(_w, Watched) { Sky = _stage.Look, Birds = _stage.Pets, Swimmers = _life, Giants = _isles.Stir, Army = _sim.Army, Sharks = _sim.Hunters }); _sound.Hear(_stage.Fx); if (!_cold && DisplayServer.GetName() != "headless") Warm(); }
        List<SimEvent> E = _w.Events; _stage.Apply(E); _isles?.Apply(E); if (_warming) { E.Clear(); return; }
        _drift?.Apply(E, _corals); _life?.Apply(E, _drift); /* effects and army: the stage */ _cam?.Apply(E); _sound?.Apply(E); foreach (SimEvent e in E) if (e.Kind == EventKind.Wreck) _wrecks++; else if (e.Kind == EventKind.Siren) _sirens++; else if (e.Kind == EventKind.Fin) _fins++; E.Clear(); _isles?.Follow(dt); Watch(); if (_sim.Hunters != null) foreach (var h in _sim.Hunters.All) if (h.Live) { _hunted++; break; }
        foreach (var (i, v) in _bodies) { Monster m = _w.Monsters[i]; v.Fighter = _sim.Brawl[i]; v.Visible = v.Shows; if (v.Visible) { v.Draw(blend, dt); } Label3D l = _names[i]; if (_sim.NameOf(i) is { Length: > 0 } called && l.Text != called) l.Text = called; l.Visible = m.Alive && i != Me; l.Position = v.Position + new Vector3(0, (Growth.ModelHeight + 0.5f) * m.R, 0); } if (Watched is not { } own || _cam == null) return; _cam.Follow(blend, dt);
        Vector3 eye = _cam.GlobalPosition; float level = _w.Sea.Height(eye.X, eye.Z, _w.Time); _sea?.Body(own, _w.Monsters, dt); _sea?.Follow(eye, _w.Time); _stage.Draw(blend, _cam, own, dt); Waters(dt, eye, level, own.R, blend);
        if (Me >= 0 && Me < _w.Monsters.Count) { int n = 0; foreach (Monster m in _w.Monsters) if (m.IsPlayer && m.Alive) n++; _text.Text = $"{Ui.UiSettings.Length(Growth.ModelHeight * _w.Monsters[Me].R)} tall    {n} of {_players} players" + (_g != null ? $"    {_g.ViewLag * 1000 / 60} ms" : ""); }
    }
    private void Waters(float dt, Vector3 eye, float level, float r, float blend) { _under?.Light(_stage!.Look.SunDir, _stage.Look.Day); _spray?.Follow(eye, _w.Time); _corals?.Follow(_cam!, r, level); _drift?.Follow(eye, level, dt); _life?.Follow(_cam!, level, blend); _under?.Follow(eye, level, _w.Island.HeightAt(eye.X, eye.Z), _w.Sea.Gale); }
    private int _watch = -1, _wrecks, _sirens, _fins, _hunted; private bool _next;
    /// <summary>Out for good: the camera goes to who swallowed it, a bite goes on to the next.</summary>
    private void Watch()
    {
        if (Me < 0 || Me >= _w.Monsters.Count) return; Monster me = _w.Monsters[Me]; if (me.Alive || Rules is not { } q || q.BackIn(Me) >= 0 && q.Stage != PartyPhase.Over) { Watched = !me.Alive && Rules?.EatenBy(Me) is >= 0 and int by && by < _w.Monsters.Count && _w.Monsters[by].Alive ? _w.Monsters[by] : me; _watch = -1; } else { bool go = _ctl != null && Input.IsActionPressed("bite"), next = go && !_next; _next = go; if (_watch < 0 || next || !_w.Monsters[_watch].Alive) for (int k = 1; k <= _w.Monsters.Count; k++) { int i = (Math.Max(_watch, Me) + k) % _w.Monsters.Count; if (_w.Monsters[i].Alive && i != Me) { _watch = i; break; } } Watched = _watch >= 0 ? _w.Monsters[_watch] : me; } _cam?.On(Watched);
    }
    /// <summary>--auto: for tests, starts when all seats are taken and wants --again more matches</summary>
    /* --become: another monster, chosen in the lobby */ private int _become = -1; private bool _door; /* --door: asks the router, for tests */
    /// <summary>tests (--feed with --meet): the host is eight times as heavy, and the first friend stands before its jaws until it is swallowed, once</summary>
    public void Feed(WorldSim q) { if (_h == null || _fed > 1 || q.Match is not { Elapsed: > 5 } || _w.Monsters.Count < 2 || Me < 0) return; Monster a = _w.Monsters[Me], b = _w.Monsters[1]; if (_fed == 0) { _fed = 1; a.Mass *= 8; a.R = Growth.RadiusOf(a.Mass); } if (!b.Alive) { _fed = 2; return; } b.X = a.X + MathF.Sin(a.Yaw) * a.R; b.Z = a.Z + MathF.Cos(a.Yaw) * a.R; }
    private int _fed;
    private void Automatic(WorldSim q, float dt) { if (_door) { _door = false; OpenDoor(); } if (_become >= 0 && q.Stage == PartyPhase.Lobby && Me >= 0) { Choose(_become); _become = -1; } if (q.Stage == PartyPhase.Lobby) { Yes = true; bool all = q.Seated >= (_enough > 0 ? _enough : _players); for (int s = 1; s < _players; s++) all &= q.Roster[s].Yes || !q.Roster[s].In; if (_h != null && all) { Yes = false; q.Start(); } } else if (q.Stage == PartyPhase.Play && _h != null) { if (_handicap) { _handicap = false; Monster m = _w.Monsters[Me]; m.Mass *= 8; m.R = Growth.RadiusOf(m.Mass); } if (_feed && q.Match!.Elapsed > 4) { int who = 1 + (int)((q.Match.Elapsed - 4) / 7); if (who < _players && who < _w.Monsters.Count && _w.Monsters[who].Alive && _w.Monsters[Me].Alive) { Monster a = _w.Monsters[Me], b = _w.Monsters[who]; b.X = a.X + MathF.Sin(a.Yaw) * a.R; b.Z = a.Z + MathF.Cos(a.Yaw) * a.R; } } if (_eatAt >= 0 && q.Match!.Elapsed > _eatAt) { _eatAt = -1; for (int i = 0; i < _w.Food.Count; i++) if (_w.Food.Alive[i] && i * 7919L % 100 < 85) _w.Food.Remove(i); } } else if (q.Stage == PartyPhase.Over) { if ((_over += dt) > 1) Yes = Round < _again; } else Yes = false; }
    /// <summary>As in Main: everything is drawn once behind a dark sheet, so that nothing is made ready in play. The match itself goes on meanwhile; the own monster stands.</summary>
    private Quality? _quality;
    private async void Warm()
    {
        _warming = true; var layer = new CanvasLayer { Layer = 5 }; AddChild(layer); var sheet = new ColorRect { Color = new Color(0.02f, 0.03f, 0.05f) }; layer.AddChild(sheet); sheet.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); ulong t = Time.GetTicksMsec();
        var mine = _place; try { await Unveil.Show(_place); await Patience.Until(_place, () => _corals is not { Placed: false }, 30, "the corals"); /* placed on another thread; drawn late, the first dive waits for their programs */ await _stage!.Warm(_cam!, _w.Monsters[Me], () => { _sea?.Follow(_cam!.GlobalPosition, _w.Time); Waters(0, _cam!.GlobalPosition, _w.Sea.Height(_cam.GlobalPosition.X, _cam.GlobalPosition.Z, _w.Time), _w.Setup.StartR, 1); }); } catch (Exception e) { GD.PushError($"The pictures could not be made ready, the match goes on without: {e}"); } if (!IsInstanceValid(this) || !IsInsideTree()) return; layer.QueueFree(); if (mine != _place) return; /* the line broke meanwhile, another world is being made ready */ _warming = false; GD.Print($"WARM {Time.GetTicksMsec() - t} ms");
    }
    private readonly Dictionary<int, ulong> _towns = new(); private string Towns() { var b = new System.Text.StringBuilder("{"); foreach (var (t, h) in _towns) b.Append(b.Length > 1 ? "," : "").Append('"').Append(t).Append("\":\"").Append(h.ToString("x")).Append('"'); return b.Append('}').ToString(); }
    private readonly Dictionary<int, string> _vehicles = new(); private void Vehicles(int tick) { if (_sim.Army == null) return; var c = CultureInfo.InvariantCulture; var l = new List<string>(); for (int i = 0; i < _sim.Army.Units.Length; i++) { var v = _sim.Army.Units[i]; if (v.Live) l.Add(string.Create(c, $"[{i},{v.X:0.0},{v.Z:0.0}]")); } _vehicles[tick] = "[" + string.Join(",", l) + "]"; }
    private string Forces() { var l = new List<string>(); foreach (var (t, s) in _vehicles) l.Add($"\"{t}\":{s}"); var b = new List<string>(); if (_sim != null) foreach (var (shot, t) in _sim.ShotBook) b.Add($"[{(shot ? 1 : 0)},{t}]"); return $"\"vehicles\":{{{string.Join(",", l)}}},\"shots\":[{string.Join(",", b)}],"; }
    private string Course() { if (Rules is not { } q) return ""; var c = CultureInfo.InvariantCulture; var l = new List<string>(); foreach (Standing t in q.Standings) l.Add(string.Create(c, $"[{t.Place},{t.Actor},{(t.Alive ? 1 : 0)},{t.Devoured:0},{t.PeakR:0.00},{t.Kills}]")); return $"\"who\":[{string.Join(",", Enumerable.Range(0, 4).Select(i => $"\"{q.Names[i]} {q.Roster[i].Species}\""))}],\"round\":{Round},\"back\":{_back},\"stage\":\"{q.Stage}\",\"end\":\"{q.End}\",\"gone\":{(HostGone ? "true" : "false")},\"result\":[{string.Join(",", l)}],\"goals\":[{(q.Story is { } st ? string.Join(",", Enumerable.Range(0, st.GoalCount).Select(st.Count)) : "")}],\"news\":{q.Match?.Notices.Count ?? q.Foot?.Notices.Count ?? 0},\"drawn\":[{_wrecks},{_sirens},{_fins},{_hunted}],"; }
    private string Swallowed() { var l = new List<string>(); if (_w != null) foreach (Monster m in _w.Monsters) if (!m.Alive) l.Add($"[{m.Id},{-(_h != null ? _sim.Actor(m.Id) : _g!.Latest.A[m.Id]).Health}]"); return string.Join(",", l); }   // who, and in which step
    private int Count(FoodKind a, FoodKind b) { int n = 0; for (int i = 0; i < _w.Food.Count; i++) if (!_w.Food.Alive[i] && ((FoodKind)_w.Food.Kind[i] == a || (FoodKind)_w.Food.Kind[i] == b)) n++; return n; }
    private readonly FightBook _book = new(); private Sparrer? _spar;
    private int _prey = -1; private double _since; private MakerPilot? _maker;
    /// <summary>walks to the nearest thing it can eat</summary>
    private void Bot()
    {
        _in = default; if (_sim is { Story: { } tale }) { if (!tale.Playing || Me < 0 || Me >= _w.Monsters.Count || Me != tale.Hero.Id && tale.Friend == null) return; (_pilot ??= new(tale, 0.7f, (uint)(_seed + Me), Me != tale.Hero.Id)).Step(_w); _in = WorldSim.Pack(_w.Monsters[Me].In); return; }
        if (Main.Arg("pose") != null && _sim is { Hunted: true, Stage: PartyPhase.Play }) { Pose(); return; }
        if (Main.Arg("ride") != null && _sim is { Craft: { } made, Stage: PartyPhase.Play }) { Rider(made); return; }
        if (_sim is { Craft: { } craft, Stage: PartyPhase.Play }) { if (!Beastly) { var own = craft.Game.People[Me - WorldSim.OnFoot]; if (!own.Here && !own.Down) return; (_maker ??= new MakerPilot(craft, Way.Inventor, 0.8f, (uint)(_seed + Me), null, own)).Step((float)GetProcessDeltaTime()); _in = WorldSim.PackMaker(own); if (own.WantUse) _in.Buttons |= WorldSim.Sweep; own.WantUse = own.WantFlare = own.WantJump = own.WantThrow = own.WantDive = false; } else { Monster b = _w.Monsters[Me]; Person? prey = null; float near = 1e9f; foreach (var q in craft.Game.People) if (q.Here && MathF.Abs(q.X - b.X) + MathF.Abs(q.Z - b.Z) is var e && e < near) { near = e; prey = q; } if (prey != null) { float x = prey.X - b.X, z = prey.Z - b.Z, l1 = MathF.Sqrt(x * x + z * z) + 0.01f; _in = WorldSim.Pack(new Command { MoveX = x / l1, MoveZ = z / l1, Run = true, Bite = near < 4 + b.R && _w.Time % 0.4f < 0.1f }); } } return; }
        if (_sim is { Hunted: true, Stage: PartyPhase.Play } && Beastly) { Monster b = _w.Monsters[Me]; float a = 0.4f * _w.Time; int k = _sim.Locks; if (k < 0) for (int j = 0; j < 4 && k < 0; j++) if (_sim.Glows[j] > 0) k = j; if (k >= 0) a = MathF.Atan2(_sim.Foot!.People[k].X - b.X, _sim.Foot.People[k].Z - b.Z); _in = WorldSim.Pack(new Command { MoveX = MathF.Sin(a), MoveZ = MathF.Cos(a), AimYaw = a, Run = true, Bite = _sim.Locks >= 0 && _w.Time % 0.4f < 0.1f }); return; }
        if (_sim is { Foot: { } foot }) { int i = Me - WorldSim.OnFoot; if (i < 0 || i >= foot.People.Count || Rules!.Stage != PartyPhase.Play) return; (_runner ??= new Runner(foot, 0.8f, (uint)(_seed + i), foot.People[i])).Step((float)GetProcessDeltaTime()); _in = WorldSim.Pack(foot.People[i]); return; } if (_sim == null || Me < 0 || Me >= _w.Monsters.Count) return; if (_stroll) { float a = 0.9f * Me + _w.Time * 0.05f, sx = 200 * MathF.Cos(a) - _w.Monsters[Me].X, sz = 200 * MathF.Sin(a) - _w.Monsters[Me].Z, sl = MathF.Sqrt(sx * sx + sz * sz) + 1; _in = WorldSim.Pack(new Command { MoveX = sx / sl, MoveZ = sz / sl, Run = true }); return; } if (_fight) { _in = WorldSim.Pack((_spar ??= new Sparrer(Me + 1)).Think(_w, _sim, Me)); return; } Monster m = _w.Monsters[Me]; Food f = _w.Food; _since -= GetProcessDeltaTime(); if (_prey < 0 || !f.Alive[_prey] || _since < 0) { _since = 6; _prey = -1; float best = float.MaxValue; for (int i = _rnd.Next(3); i < f.Count; i += 3) { if (!f.Alive[i] || f.Size[i] > m.MaxFood || f.Size[i] < 0.05f * m.R) continue; float x = f.X[i] - m.X, z = f.Z[i] - m.Z, d = x * x + z * z; if (d < best) { best = d; _prey = i; } } } if (_prey < 0) return;
        float dx = f.X[_prey] - m.X, dz = f.Z[_prey] - m.Z, l = MathF.Sqrt(dx * dx + dz * dz) + 0.01f; _in = WorldSim.Pack(new Command { MoveX = dx / l, MoveZ = dz / l, Run = true });
    }
    /// <summary>tests, for pictures (--ride): everybody gets on what was made, whoever has the helm drives in a circle; the monster stays away</summary>
    private void Rider(Maker k)
    {
        if (_h != null) foreach (var h in k.Game.Hunters) { h.M.X = h.M.PrevX = 900; h.M.Z = h.M.PrevZ = 900; h.State = Hunt.Feed; } if (Beastly) return; Person p = k.Game.People[Me - WorldSim.OnFoot]; if (k.Doings.Riding(p.No) is { } r) { if (r.Steers && _w.Time % 6 < 3) { float a = MathF.Atan2(r.On.Turn.Ahead.X, r.On.Turn.Ahead.Z) + 0.9f; _in = WorldSim.Pack(new Command { MoveX = MathF.Sin(a), MoveZ = MathF.Cos(a) }); } return; }
        foreach (var m in k.All) { var b = m.Body; if (b.Gone || k.Doings.Of(b).Nature.Helm < 0) continue; Vector2 to = new Vector2(b.At.X - p.X, b.At.Z - p.Z).Normalized(); _in = WorldSim.Pack(new Command { MoveX = to.X, MoveZ = to.Y, Sweep = k.Offer(p, out var on, out _, out _) && on == b && _w.Time % 0.7f < 0.2f }); return; }
    }
    /// <summary>tests, for pictures (--pose): the monster stands in a street, the first person before it in plain sight, the next one behind a house in the same direction</summary>
    private void Pose()
    {
        var f = _sim.Foot!; var m = f.Hunters[0].M; if (_h == null || Beastly) { var q = f.People[0].Gone ? f.People[1] : f.People[0]; Walk?.Face(MathF.Atan2(q.X - m.X, q.Z - m.Z) + 0.3f, 0.16f); if (Beastly) _in = WorldSim.Pack(new Command { AimYaw = MathF.Atan2(q.X - m.X, q.Z - m.Z) }); if (_h == null) return; }
        var t = _w.Town!; if (_posed.Length == 0) { Person p = f.People[0]; float ox = p.X, oz = p.Z, y = _w.Island.HeightAt(ox, oz), far = Main.ArgF("far", 16); for (int i = 0; i < 720 && _posed.Length == 0; i++) { float a = i * MathF.Tau / 360, x = ox + far * MathF.Sin(a), z = oz + far * MathF.Cos(a); if (t.Solid(x, y + 1, z) || t.Blocks(ox, y + 2, oz, x, y + 0.3f, z)) continue; for (float d = far + 6; d < 70 && _posed.Length == 0; d += 3) for (int k = -12; k <= 12; k++) { float hx = ox + d * MathF.Sin(a + 0.04f * k), hz = oz + d * MathF.Cos(a + 0.04f * k); if (!t.Solid(hx, y + 1, hz) && t.Blocks(ox, y + 2.3f, oz, hx, y + 1.6f, hz) && t.Blocks(ox, y + 2.3f, oz, hx, y + 0.2f, hz)) { _posed = [ox, oz, x, z, hx, hz]; break; } } } if (_posed.Length == 0) return; GD.Print("POSE " + string.Join(" ", _posed)); }
        m.X = m.PrevX = _posed[0]; m.Z = m.PrevZ = _posed[1]; m.Yaw = m.PrevYaw = MathF.Atan2(_posed[2] - _posed[0], _posed[3] - _posed[1]); int n = 0; foreach (var p in f.People) if (!p.Gone && n < 2) { p.X = _posed[2 + 2 * n]; p.Z = _posed[3 + 2 * n]; p.Y = _w.Island.HeightAt(p.X, p.Z); p.Safe = 9; n++; }
    }
    private float[] _posed = [];
    private async void Report()
    {
        if (Door != null) GD.Print($"DOOR {Door.State} {Door.Outside}");
        if (_crash) { OS.Kill(OS.GetProcessId()); return; } if (_h != null && Rules is { Stage: PartyPhase.Play or PartyPhase.Countdown }) { Rules.Finish(PartyEnd.HostLeft); _h.Step(); }
        if (_shot != "") { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(_shot); }
        var c = CultureInfo.InvariantCulture; string acts = "", miss = ""; int gone = 0, inN = 0; if (_sim != null) { foreach (Monster m in _w.Monsters) if (m.Alive) acts += string.Create(c, $"[{m.Id},{m.X:0.00},{m.Z:0.00},{m.R:0.000}],"); for (int i = 0; i < _w.Food.Count; i++) if (!_w.Food.Alive[i]) gone++; } if (_h != null) for (int i = 1; i < _players; i++) { miss += (i > 1 ? "," : "") + _h.InputTrouble(i).missing; if (_h.IsIn(i)) inN++; }
        GD.Print(string.Create(c, $"REPORT {{\"host\":{(_h != null ? "true" : "false")},\"state\":\"{_g?.State.ToString() ?? "Host"}\",\"why\":\"{_g?.Why}\",\"guests\":{inN},\"bytesOut\":{_h?.BytesOut ?? _g?.BytesOut ?? 0},\"largest\":{_h?.LargestPacket ?? 0},\"missing\":[{miss}],\"viewLag\":{_g?.ViewLag ?? 0},\"corr\":{_g?.Corrections ?? 0},\"corrMax\":{_g?.LargestCorrection ?? 0:0.000},\"events\":{_g?.EventsTaken ?? gone},\"me\":{Me},{Course()}\"swallowed\":[{Swallowed()}],\"starved\":{(_g == null ? 0 : 100.0 * _g.Starved / Math.Max(1, _g.Pictures)):0.0},\"clock\":\"{_g?.Clock}\",\"until\":{(int)(_g?.ViewTick ?? _h?.Tick ?? 0)},\"fights\":{_book.Json()},\"towns\":{Towns()},{Forces()}\"mended\":{_sim?.HousesSetRight ?? 0},\"houses\":{_w?.Breaking?.Houses.Count ?? 0},\"people\":{(_sim == null ? 0 : Count(FoodKind.Person, FoodKind.Person))},\"cars\":{(_sim == null ? 0 : Count(FoodKind.Car, FoodKind.Truck))},\"crowdOff\":{(_sim == null ? 0 : _sim.CrowdOff / Math.Max(1, _sim.CrowdTold)):0.00},\"jump\":0,\"hashes\":{{{(_h != null ? _sim!.HashesOf(_h.Log, 400) : "")}}},\"worstMs\":{_worst:0.00},\"hash\":\"{_sim?.WorldHash() ?? 0:x}\",\"actors\":[{acts.TrimEnd(',')}]}}"));
        Farewell(); await ToSignal(GetTree().CreateTimer(0.4), SceneTreeTimer.SignalName.Timeout); _t?.Dispose(); _t = null; _lan?.Dispose(); _lan = null; QuitGuard.Now(GetTree());
    }
    public override void _Notification(int what) { if (what == NotificationWMCloseRequest) Farewell(); }
}
