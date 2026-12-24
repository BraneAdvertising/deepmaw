#nullable enable
using System;
using System.Globalization;
using Deepmaw.Net;
using Godot;

namespace Deepmaw.Game.Net;

/// <summary>
/// The online lane's own scene. Without arguments: keys H host, J join the first match found in the house. For tests, after "--":
/// --host | --join=ADDRESS | --find,  --port=N, --players=N, --secs=N (then prints a line of JSON and ends), --bot (walks and bites by itself), --shot=FILE
/// It plays the stand-in world (godot/core/Net/ToySim.cs) with capsules for monsters.
/// </summary>
public partial class OnlineDemo : Node3D
{
    private PeerTransport? _t; private HostSession? _h; private GuestSession? _g; private ToySim? _sim; private LanFinder? _lan; private Label _text = new(); private readonly MeshInstance3D[] _m = new MeshInstance3D[NetConst.MaxActors]; private readonly StandardMaterial3D[] _mat = new StandardMaterial3D[NetConst.MaxActors]; private MultiMesh _houses = new(); private Camera3D _cam = new();
    private int _port = PeerTransport.DefaultPort, _players = 4; private double _secs = -1, _time, _acc, _worstMs; private bool _bot, _find; private string _shot = "", _say = "H host, J join a match in this house"; private readonly Random _r = new(); private PlayerInput _in; private long _pic; private double _jump; private float _lx, _lz; private bool _seen; private double _slow, _picture; private GuestState _last; private int _botAct, _quiet = int.MaxValue;

    public override void _Ready()
    {
        Node Light = new DirectionalLight3D { RotationDegrees = new Vector3(-50, 40, 0), ShadowEnabled = true }; AddChild(Light); AddChild(_cam); AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(900, 900) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.34f, 0.42f, 0.3f) } });
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.62f, 0.72f, 0.82f), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.7f, 0.75f, 0.85f), AmbientLightEnergy = 0.6f } });
        for (int i = 0; i < _m.Length; i++) { _mat[i] = new StandardMaterial3D { AlbedoColor = Color.FromHsv(i * 0.29f % 1, 0.65f, 0.75f) }; _m[i] = new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.6f, Height = 2 }, MaterialOverride = _mat[i], Visible = false }; _m[i].AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.5f, 0.35f, 0.9f) }, Position = new Vector3(0, 0.6f, 0.6f), MaterialOverride = _mat[i] }); AddChild(_m[i]); }
        _houses.TransformFormat = MultiMesh.TransformFormatEnum.Transform3D; _houses.Mesh = new BoxMesh(); _houses.InstanceCount = ToySim.Houses; AddChild(new MultiMeshInstance3D { Multimesh = _houses, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.72f, 0.68f, 0.62f) } });
        var ui = new CanvasLayer(); AddChild(ui); _text.Position = new Vector2(16, 12); _text.AddThemeFontSizeOverride("font_size", 18); _text.AddThemeColorOverride("font_outline_color", Colors.Black); _text.AddThemeConstantOverride("outline_size", 5); ui.AddChild(_text);
        string mode = "", addr = ""; foreach (string a in OS.GetCmdlineUserArgs()) { string[] p = a.Split('=', 2); string v = p.Length > 1 ? p[1] : ""; switch (p[0]) { case "--host": mode = "host"; break; case "--join": mode = "join"; addr = v; break; case "--find": mode = "find"; break; case "--port": _port = int.Parse(v); break; case "--players": _players = int.Parse(v); break; case "--secs": _secs = double.Parse(v, CultureInfo.InvariantCulture); break; case "--bot": _bot = true; break; case "--picture": _picture = double.Parse(v, CultureInfo.InvariantCulture); break; case "--slow": _slow = double.Parse(v, CultureInfo.InvariantCulture); break; case "--quiet": _quiet = int.Parse(v); break; case "--shot": _shot = v; break; } }
        if (mode == "host") StartHost(); else if (mode == "join") StartJoin(addr, _port); else if (mode == "find") { _find = true; _lan = new LanFinder(false); }
    }
    private void StartHost()
    {
        _t = PeerTransport.Host(_port, _players - 1, out Error e); if (_t == null) { _say = $"port {_port} is taken ({e})"; return; }
        _sim = new ToySim(7, 3) { QuietFrom = _quiet }; _h = new HostSession(_t, _sim, _players, 0, BitConverter.GetBytes(7)); _sim.SeenBy = _h.SeenBy; _say = "hosting on port " + _port; _h.Changed = (s, came) => _say = $"player {s + 1} {(came ? "came" : "left")}";
        _lan = new LanFinder(true) { Answer = () => { int n = 0; for (int i = 0; i < _players; i++) if (_h.IsIn(i)) n++; return (_port, "DEEPMAW", n, _players); } };
    }
    private void StartJoin(string address, int port)
    {
        _t = PeerTransport.Join(address, port, out Error e); if (_t == null) { _say = "cannot join: " + e; return; } _say = "joining " + address; _sim = new ToySim(7, 0); _g = new GuestSession(_t, _sim, 1, (ulong)_r.NextInt64()); _g.Welcomed = () => { if (_slow > 0) System.Threading.Thread.Sleep((int)(_slow * 1000)); }; _g.Welcomed += () => _say = "in, seat " + (_g.Seat + 1);
    }

    /// <summary>Real time since the last picture. Godot's own delta stops at about an eighth of a second, so on a slow PC the match would fall behind everybody else's.</summary>
    private double Real(double dt) { ulong t = Time.GetTicksUsec(); double d = _lastPic == 0 ? dt : (t - _lastPic) / 1e6; _lastPic = t; return d; }
    private ulong _lastPic;
    public override void _Process(double dt)
    {
        dt = Real(dt);
        if (_picture > 0) System.Threading.Thread.Sleep((int)(1000 * _picture));   // tests: a PC that draws very slowly
        ulong t0 = Time.GetTicksUsec(); _time += dt; if (_g != null && _g.State != _last) { _last = _g.State; GD.Print(string.Create(CultureInfo.InvariantCulture, $"STATE {_last} at {_time:0.0} s, silence {_g.Silence:0.0} s, wire '{_t?.Error}'")); } _pic++; _lan?.Update(dt);
        if (_t == null && _lan != null && (_find || Input.IsKeyPressed(Key.J))) foreach (var f in _lan.Matches.Values) { StartJoin(f.Address, f.Port); break; }
        if (_t == null && !_find && _secs < 0) { if (Input.IsKeyPressed(Key.H)) StartHost(); else if (Input.IsKeyPressed(Key.J)) _lan ??= new LanFinder(false); }
        Ask(); if (_h != null) { _h.Input = _in; _acc = Math.Min(_acc + dt * NetConst.Rate, 15); while (_acc >= 1) { _acc--; _h.Step(); } } else if (_g != null) { _g.Input = _in; _g.Update(dt); }
        if (_time > 3) _worstMs = Math.Max(_worstMs, (Time.GetTicksUsec() - t0) / 1000.0); Draw(dt);
        if (_secs > 0 && _time >= _secs) { Report(); _secs = -1; Leave(); }
    }
    private void Ask()
    {
        if (_bot) { if (_r.Next(40) == 0) { double a = _r.NextDouble() * Math.Tau; _in.MoveX = (sbyte)(120 * Math.Cos(a)); _in.MoveZ = (sbyte)(120 * Math.Sin(a)); if (_botAct++ % 2 == 0) { _in.MoveX = (sbyte)-Math.Clamp(_lx * 6, -120, 120); _in.MoveZ = (sbyte)-Math.Clamp(_lz * 6, -120, 120); } } _in.Buttons = (ushort)(_r.Next(30) == 0 ? ToySim.Bite : 0); return; }
        Vector2 v = new((Input.IsKeyPressed(Key.D) ? 1 : 0) - (Input.IsKeyPressed(Key.A) ? 1 : 0), (Input.IsKeyPressed(Key.S) ? 1 : 0) - (Input.IsKeyPressed(Key.W) ? 1 : 0)); v = v.LimitLength(); _in.MoveX = (sbyte)(127 * v.X); _in.MoveZ = (sbyte)(127 * v.Y); _in.Buttons = (ushort)((Input.IsMouseButtonPressed(MouseButton.Left) ? ToySim.Bite : 0) | (Input.IsKeyPressed(Key.Shift) ? ToySim.Dash : 0));
    }
    private int Me => _h?.ActorOf(0) ?? _g?.Actor ?? -1;
    private void Draw(double dt)
    {
        if (_sim == null) { _text.Text = _say; return; }
        for (int i = 0; i < _m.Length; i++)
        {
            ActorState a = default; float x = 0, y = 0, z = 0; bool on = false; if (_h != null) { on = i < _sim.ActorCount; if (on) { a = _sim.Actor(i); float q = (float)_acc / NetConst.Rate / NetConst.Unit; x = a.X / NetConst.Unit + a.VX * q; z = a.Z / NetConst.Unit + a.VZ * q; } } else if (_g is { State: GuestState.Playing }) { on = true; if (i == _g.Actor) a = _g.Own(out x, out y, out z); else on = _g.Seen(i, out a, out x, out y, out z); }
            _m[i].Visible = on; if (!on) continue; float R = a.Size / NetConst.SizeUnit; _m[i].Position = new Vector3(x, y + R, z); _m[i].Rotation = new Vector3(0, a.Yaw * MathF.Tau / 65536, 0); _m[i].Scale = Vector3.One * R; _mat[i].EmissionEnabled = false;
            if (i == Me) { if (_seen && _time > 3) _jump = Math.Max(_jump, Math.Sqrt((x - _lx) * (x - _lx) + (z - _lz) * (z - _lz)) - 16 * dt); _lx = x; _lz = z; _seen = true; _cam.Position = new Vector3(x, 26, z + 30); _cam.LookAt(new Vector3(x, 0, z)); }
        }
        for (int i = 0; i < ToySim.Houses; i++) { float h = _sim.Floors[i] * 0.8f, a = i * 2.399963f, r = 34 + 5.2f * MathF.Sqrt(i * 4f); _houses.SetInstanceTransform(i, new Transform3D(Basis.Identity.Scaled(new Vector3(5, Math.Max(0.2f, h), 5)), new Vector3(MathF.Cos(a) * r, h / 2, MathF.Sin(a) * r))); }
        string s = _g != null ? $"{_g.State}  seat {_g.Seat + 1}  others {_g.ViewLag * 1000 / 60} ms ago  set right {_g.Corrections}x, at most {_g.LargestCorrection:0.00} m{(_g.Silence > 2 ? "  CONNECTION LOST" : "")}" : $"host  tick {_h!.Tick}  largest packet {_h.LargestPacket}"; _text.Text = _say + "\n" + s;
    }
    private void Report()
    {
        if (_shot != "") GetViewport().GetTexture().GetImage().SavePng(_shot); var c = CultureInfo.InvariantCulture; string h = _sim?.WorldHash().ToString("x") ?? "", acts = ""; if (_sim != null) for (int i = 0; i < 8; i++) { float x = 0, z = 0; ActorState a = default; bool on = _h != null ? i < _sim.ActorCount : _g != null && (i == _g.Actor || _g.Seen(i, out a, out x, out _, out z)); if (on && _h != null) { a = _sim.Actor(i); x = a.X / 1024f; z = a.Z / 1024f; } else if (on && i == _g!.Actor) a = _g.Own(out x, out _, out z); if (on) acts += string.Create(c, $"[{i},{x:0.0},{z:0.0},{a.Health}],"); }
        int inN = 0; if (_h != null) for (int i = 1; i < _players; i++) if (_h.IsIn(i)) inN++;
        string miss = ""; if (_h != null) for (int i = 1; i < _players; i++) miss += (i > 1 ? "," : "") + _h.InputTrouble(i).missing;
        GD.Print(string.Create(c, $"REPORT {{\"host\":{(_h != null ? "true" : "false")},\"state\":\"{_g?.State.ToString() ?? "Host"}\",\"why\":\"{_g?.Why}\",\"guests\":{inN},\"tick\":{_h?.Tick ?? _g?.Tick ?? 0},\"bytesOut\":{_h?.BytesOut ?? _g?.BytesOut ?? 0},\"largest\":{_h?.LargestPacket ?? 0},\"missing\":[{miss}],\"viewLag\":{_g?.ViewLag ?? 0},\"corr\":{_g?.Corrections ?? 0},\"corrMax\":{_g?.LargestCorrection ?? 0:0.000},\"events\":{_g?.EventsTaken ?? 0},\"jump\":{_jump:0.000},\"worstMs\":{_worstMs:0.00},\"fps\":{_pic / _time:0},\"hits\":{_sim?.Hits ?? 0},\"bites\":{_sim?.Bites ?? 0},\"hash\":\"{h}\",\"actors\":[{acts.TrimEnd(',')}]}}"));
    }
    private async void Leave() { _g?.Bye(); _h?.Close(); await ToSignal(GetTree().CreateTimer(0.4), SceneTreeTimer.SignalName.Timeout); _t?.Dispose(); _lan?.Dispose(); QuitGuard.Now(GetTree()); }
}
