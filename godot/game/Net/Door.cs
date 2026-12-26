#nullable enable
using System;
using System.Threading.Tasks;
using Deepmaw.Net;
using Godot;

namespace Deepmaw.Game.Net;

/// <summary>
/// For friends who are not in the house: asks the router at home (UPnP, which most have, many switched off) to let the game's port through to this PC, and what the house's address is seen from outside. Only when the host presses the button.
/// It is closed when the match is left or the program ends. After a crash the router forgets it by itself: it is opened for ten minutes at a time and renewed every five. A router that knows only rules without an end is told to forget
/// it at the next match that is opened here (user://door.txt remembers). It costs nothing and nobody else is asked. It takes some seconds, so it runs beside the game.
/// </summary>
public sealed class Door
{
    public enum Is { Shut, Asking, /* Outside is the address for friends */ Open, /* no router answers: UPnP is off, or there is none */ Silent, /* it answers, but says no */ Refused, /* it is open, but the provider puts several houses behind one address: nobody comes in from outside */ Shared, /* another computer in the house has this port already */ Taken }
    public volatile Is State; private volatile string _outside = ""; public string Outside => _outside; private readonly object _one = new(); /* seconds; tests take fewer */ public static int Lease = 600; private const string Left = "user://door.txt"; private Upnp? _router; private int _port; private bool _closed;
    public void Ask(int port)
    {
        if (State is Is.Asking or Is.Open) return; State = Is.Asking; _port = port; Task.Run(() => { try { Knock(); } catch (Exception e) { GD.PushWarning("The router could not be asked: " + e.Message); State = Is.Silent; } });
    }
    private void Knock()
    {
        const string kind = "InternetGatewayDevice", what = "game"; var u = new Upnp(); bool there = u.Discover(3000, 2, kind) == (int)Upnp.UpnpResult.Success, cut = false; for (int i = 0; there && i < u.GetDeviceCount(); i++) cut |= u.GetDevice(i).IgdStatus == UpnpDevice.IgdStatusEnum.Disconnected;
        if (!there || u.GetDeviceCount() == 0 || u.GetGateway() is not { } g || !g.IsValidGateway()) { State = cut ? Is.Shared : Is.Silent; return; }   // a router whose own address nobody can reach counts as cut off for the engine
        bool ends = u.AddPortMapping(_port, _port, what, "UDP", Lease) == (int)Upnp.UpnpResult.Success; if (!ends) { Remember(_port); int no = u.AddPortMapping(_port, _port, what, "UDP", 0); if (no != (int)Upnp.UpnpResult.Success) { Remember(0); State = no is (int)Upnp.UpnpResult.ConflictWithOtherMapping or (int)Upnp.UpnpResult.ConflictWithOtherMechanism ? Is.Taken : Is.Refused; return; } }
        lock (_one) { _router = u; if (_closed) { Shut(); return; } } _outside = u.QueryExternalAddress(); State = _outside.Length == 0 ? Is.Refused : HomeNet.Inner(_outside) ? Is.Shared : Is.Open;
        while (true) { System.Threading.Thread.Sleep(Lease * 500); lock (_one) { if (_closed || _router == null) return; if (ends) _router.AddPortMapping(_port, _port, what, "UDP", Lease); /* some providers give a house a new address every day */ string now = _router.QueryExternalAddress(); if (now.Length > 0 && now != _outside) { _outside = now; State = HomeNet.Inner(now) ? Is.Shared : Is.Open; } } }
    }
    private static void Remember(int port) { if (port == 0) { if (FileAccess.FileExists(Left)) DirAccess.RemoveAbsolute(Left); return; } using var f = FileAccess.Open(Left, FileAccess.ModeFlags.Write); f?.StoreString(port.ToString()); }
    /// <summary>A rule without an end that a crash has left in the router goes now. Does nothing when there is none.</summary>
    public static void Tidy()
    {
        if (!FileAccess.FileExists(Left)) return; Task.Run(() => { try { using var f = FileAccess.Open(Left, FileAccess.ModeFlags.Read); if (!int.TryParse(f.GetAsText(), out int port)) { Remember(0); return; } var u = new Upnp(); if (u.Discover(3000, 2, "InternetGatewayDevice") == (int)Upnp.UpnpResult.Success && u.GetDeviceCount() > 0 && u.DeletePortMapping(port, "UDP") == (int)Upnp.UpnpResult.Success) Remember(0); } catch (Exception) { /* the next time */ } });
    }
    /// <summary>Waits up to two seconds: the program may be ending.</summary>
    public void Close() { bool open; lock (_one) { _closed = true; open = _router != null; } if (open) Task.Run(Shut).Wait(2000); }
    private void Shut() { lock (_one) { try { if (_router != null && _router.DeletePortMapping(_port, "UDP") == (int)Upnp.UpnpResult.Success) Remember(0); } catch (Exception) { /* it forgets by itself */ } _router = null; State = Is.Shut; } }
}
