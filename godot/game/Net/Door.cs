#nullable enable
using System;
using System.Threading.Tasks;
using Godot;

namespace Deepmaw.Game.Net;

/// <summary>
/// For friends who are not in the house: asks the router at home (UPnP, which most have, many switched off) to let the game's port through to this PC, and what the house's address is seen from outside. Only when the host presses the button.
/// The router forgets it when the match is closed, at the latest after four hours. It costs nothing and nobody else is asked. It takes some seconds, so it runs beside the game.
/// </summary>
public sealed class Door
{
    public enum Is { Shut, Asking, /* Outside is the address for friends */ Open, /* no router answers: UPnP is off, or there is none */ Silent, /* it answers, but says no */ Refused, /* it is open, but the provider puts several houses behind one address: nobody comes in from outside */ Shared }
    public volatile Is State; private volatile string _outside = ""; public string Outside => _outside; private readonly object _one = new(); private Upnp? _router; private int _port; private bool _closed;
    public void Ask(int port)
    {
        if (State is Is.Asking or Is.Open) return; State = Is.Asking; _port = port; Task.Run(() => { try { Knock(); } catch (Exception e) { GD.PushWarning("The router could not be asked: " + e.Message); State = Is.Silent; } });
    }
    private void Knock()
    {
        const string kind = "InternetGatewayDevice", what = "game"; const int four = 4 * 3600; var u = new Upnp(); bool there = u.Discover(3000, 2, kind) == (int)Upnp.UpnpResult.Success, cut = false; for (int i = 0; there && i < u.GetDeviceCount(); i++) cut |= u.GetDevice(i).IgdStatus == UpnpDevice.IgdStatusEnum.Disconnected;
        if (!there || u.GetDeviceCount() == 0 || u.GetGateway() is not { } g || !g.IsValidGateway()) { State = cut ? Is.Shared : Is.Silent; return; }   // a router whose own address nobody can reach counts as cut off for the engine
        /* some routers know only rules without an end */ if (u.AddPortMapping(_port, _port, what, "UDP", four) != (int)Upnp.UpnpResult.Success && u.AddPortMapping(_port, _port, what, "UDP", 0) != (int)Upnp.UpnpResult.Success) { State = Is.Refused; return; }
        lock (_one) { _router = u; if (_closed) { Shut(); return; } } _outside = u.QueryExternalAddress(); State = _outside.Length == 0 ? Is.Refused : Inner(_outside) ? Is.Shared : Is.Open;
    }
    /// <summary>addresses that nobody can reach from outside: a second router, or a provider that shares one address among many</summary>
    public static bool Inner(string a) { string[] p = a.Split('.'); if (p.Length != 4 || !int.TryParse(p[0], out int x) || !int.TryParse(p[1], out int y)) return false; return x is 10 or 127 or 0 || x == 192 && y == 168 || x == 172 && y is >= 16 and < 32 || x == 169 && y == 254 || x == 100 && y is >= 64 and < 128; }
    public void Close() { lock (_one) { _closed = true; if (_router != null) Task.Run(Shut); } }
    private void Shut() { lock (_one) { try { _router?.DeletePortMapping(_port, "UDP"); } catch (Exception) { /* it forgets by itself */ } _router = null; State = Is.Shut; } }
}
