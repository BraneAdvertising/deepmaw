#nullable enable
using System;
using System.Threading.Tasks;
using Godot;

namespace Deepmaw.Game.Net;

/// <summary>
/// For friends who are not in the house: asks the router at home (UPnP, which most have, many switched off) to let the game's port through to this PC, and what the house's address is seen from outside. Only when the host presses the button.
/// It is closed when the match is left or the program ends. After a crash the router forgets it by itself: it is opened for ten minutes at a time and renewed every five. A router that knows only rules without an end is told to forget
/// it at the next match that is opened here (user://door.txt remembers). It costs nothing and nobody else is asked. It takes some seconds, so it runs beside the game.
/// </summary>
public sealed class Door
{
    public enum Is { Shut, Asking, /* Outside is the address for friends */ Open, /* no router answers: UPnP is off, or there is none */ Silent, /* it answers, but says no */ Refused, /* it is open, but the provider puts several houses behind one address: nobody comes in from outside */ Shared }
    public volatile Is State; private volatile string _outside = ""; public string Outside => _outside; private readonly object _one = new(); /* seconds; tests take fewer */ public static int Lease = 600; private const string Left = "user://door.txt"; private Upnp? _router; private int _port; private bool _closed;
    public void Ask(int port)
    {
        if (State is Is.Asking or Is.Open) return; State = Is.Asking; _port = port; Task.Run(() => { try { Knock(); } catch (Exception e) { GD.PushWarning("The router could not be asked: " + e.Message); State = Is.Silent; } });
    }
    private void Knock()
    {
        const string kind = "InternetGatewayDevice", what = "game"; var u = new Upnp(); bool there = u.Discover(3000, 2, kind) == (int)Upnp.UpnpResult.Success, cut = false; for (int i = 0; there && i < u.GetDeviceCount(); i++) cut |= u.GetDevice(i).IgdStatus == UpnpDevice.IgdStatusEnum.Disconnected;
        if (!there || u.GetDeviceCount() == 0 || u.GetGateway() is not { } g || !g.IsValidGateway()) { State = cut ? Is.Shared : Is.Silent; return; }   // a router whose own address nobody can reach counts as cut off for the engine
        bool ends = u.AddPortMapping(_port, _port, what, "UDP", Lease) == (int)Upnp.UpnpResult.Success; if (!ends) { Remember(_port); if (u.AddPortMapping(_port, _port, what, "UDP", 0) != (int)Upnp.UpnpResult.Success) { Remember(0); State = Is.Refused; return; } }
        lock (_one) { _router = u; if (_closed) { Shut(); return; } } _outside = u.QueryExternalAddress(); State = _outside.Length == 0 ? Is.Refused : Inner(_outside) ? Is.Shared : Is.Open;
        while (true) { System.Threading.Thread.Sleep(Lease * 500); lock (_one) { if (_closed || _router == null) return; if (ends) _router.AddPortMapping(_port, _port, what, "UDP", Lease); /* some providers give a house a new address every day */ string now = _router.QueryExternalAddress(); if (now.Length > 0 && now != _outside) { _outside = now; State = Inner(now) ? Is.Shared : Is.Open; } } }
    }
    private static void Remember(int port) { if (port == 0) { if (FileAccess.FileExists(Left)) DirAccess.RemoveAbsolute(Left); return; } using var f = FileAccess.Open(Left, FileAccess.ModeFlags.Write); f?.StoreString(port.ToString()); }
    /// <summary>A rule without an end that a crash has left in the router goes now. Does nothing when there is none.</summary>
    public static void Tidy()
    {
        if (!FileAccess.FileExists(Left)) return; Task.Run(() => { try { using var f = FileAccess.Open(Left, FileAccess.ModeFlags.Read); if (!int.TryParse(f.GetAsText(), out int port)) { Remember(0); return; } var u = new Upnp(); if (u.Discover(3000, 2, "InternetGatewayDevice") == (int)Upnp.UpnpResult.Success && u.GetDeviceCount() > 0 && u.DeletePortMapping(port, "UDP") == (int)Upnp.UpnpResult.Success) Remember(0); } catch (Exception) { /* the next time */ } });
    }
    /// <summary>addresses that nobody can reach from outside: a second router, or a provider that shares one address among many</summary>
    public static bool Inner(string a) { string[] p = a.Split('.'); if (p.Length != 4 || !int.TryParse(p[0], out int x) || !int.TryParse(p[1], out int y)) return false; return x is 10 or 127 or 0 || x == 192 && y == 168 || x == 172 && y is >= 16 and < 32 || x == 169 && y == 254 || x == 100 && y is >= 64 and < 128; }
    /// <summary>Waits up to two seconds: the program may be ending.</summary>
    public void Close() { bool open; lock (_one) { _closed = true; open = _router != null; } if (open) Task.Run(Shut).Wait(2000); }
    private void Shut() { lock (_one) { try { if (_router != null && _router.DeletePortMapping(_port, "UDP") == (int)Upnp.UpnpResult.Success) Remember(0); } catch (Exception) { /* it forgets by itself */ } _router = null; State = Is.Shut; } }
}
