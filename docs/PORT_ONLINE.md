# Online play in the Godot version

Two to four players. One of them is the host: that PC alone runs the world. No server of ours, nothing to pay.

## How it works
| part | file | what |
|---|---|---|
| packing | godot/core/Net/Bits.cs, Snapshot.cs | values of any number of bits; a frame is sent as the difference to one the receiver is known to have, places guessed from the speed first |
| host | HostSession.cs | 60 steps a second; plays each guest's input at its own tick; 20 snapshots a second to each guest; the list of lasting changes (house lost a floor, thing eaten) once, reliable, in order, and to late comers from the beginning |
| guest | GuestSession.cs | the own body moves at once with the host's own rule (`PredictOwn`) and is set right when the host's word differs; everybody else is drawn a moment in the past between two states that really were |
| fairness | HostSession.SeenBy | a bite or blow is judged by what the biter saw, at most 0.4 s back |
| seats | HostSession | full, wrong version, closed: said so; who loses the line has 60 s to come back into the same body, meanwhile the computer plays it |
| wire | godot/game/Net/PeerTransport.cs | any of Godot's MultiplayerPeers; ENet by address now |
| same house | godot/game/Net/LanFinder.cs | the guest calls into the local network, hosts answer: no address to type |

### What the core lane has to do (INetSim in NetTypes.cs; ToySim.cs is the example, delete it afterwards)
1. `Step(tick, inputs)`: everything random comes from the seed and the tick; inputs only as `PlayerInput`.
2. The body's walking, turning and swimming in ONE function, `PredictOwn`, used by the host's step and the guest's guess, and keeping position and speed between steps in the integers of `ActorState` (1/1024 unit). Otherwise guess and truth drift apart and the body twitches.
3. Lasting changes as `WorldEvent` (kind and four numbers), never as "the whole house". People, cars, smoke: not sent; each PC has its own crowd from the same seed, only "eaten" counts.
4. The world of a guest is built from the match settings (at most 1000 bytes: seed, island, time of day).
5. Not solved here: the list of changes only grows (about 5 bytes each; 20 000 eaten things are 100 KB for a late comer, sent at up to 280 KB a second). When a tier ends it can start anew.

## Measured
In one process, simulated time, four players and three rivals (tools/port/net_test), bytes with all headers:

| line, each way | own body set right | inputs there in time | others shown | each guest down / up, bytes a second |
|---|---|---|---|---|
| 5 to 7 ms, no loss | never | 100 % | 133 ms ago | 2 800 / 620 |
| 60 to 90 ms, 2 % lost | once in 17 s, at most 0.4 m | 99.5 % | 333 ms ago | 3 100 / 620 |
| 120 to 180 ms, 10 % lost | once in 10 s, at most 0.55 m | 98.8 % | 633 ms ago | 3 000 / 620 |

Bites at the very edge of the reach, 60 to 80 ms each way: 6 of 157 hit when judged by the present, all when judged by what the biter saw.
A host's step costs about 1 microsecond and 7 bytes of memory for the net itself.

Real programs (tools/port/net_proof.js): one host and three guests, four Godot processes on one machine over ENet, the guests through a UDP line of 60 to 90 ms each way with 3 % lost: same world on all four at the end, corrections at most 0.45 m, 1 to 2 % of inputs late, largest packet 202 bytes, a fifth player is refused. Local search: found and joined in one test on one machine.

NOT verified: two machines, a home router, the firewall question Windows asks at the first hosting, a real line, the real game's rules (only the stand-in world), sizes far beyond R 2.

## How friends find each other for free
| way | cost | what friends do | state, source |
|---|---|---|---|
| same house | none | "Find" | built (LanFinder) |
| address | none | the host opens UDP 47623 in the router and tells friends the address | built. Does not work behind a provider's shared address (CGNAT) |
| router opens the port itself (UPnP) | none | nothing, if the router allows it | not built. Godot has the class UPNP with discover, add_port_mapping, query_external_address (class reference of 4.8, `godot --doctool`). Many routers have it off |
| own private network, e.g. Tailscale | free personal plan ("for free, indefinitely", tailscale.com/pricing, read 2026-12-24) | both install it, then as "address" | nothing to build; needs an account there |
| **Steam: invite a friend** | the relay network costs us nothing extra that we found; the game itself costs 100 USD once per app, credited back after 1000 USD of revenue (partner.steamgames.com/doc/gettingstarted/appfee) | click on the friend | **recommended for the release.** Connections between players on Steam go through Valve's relays, no ports, addresses hidden (partner.steamgames.com/doc/features/multiplayer/steamdatagramrelay). Only for Steam partners; the open source library of Valve has no access to the relays (same page) |
| Epic Online Services | said to be free with relay, also outside Steam | needs a plugin and a registration | only read in a forum (forum.godotengine.org/t/.../93807); Epic's own page could not be read from here: check before relying on it |
| a relay of our own | a rented machine | a code | ruled out: costs money |

Recommendation: address and same house now, UPnP as a small extra, Steam when the owner has an app there. For Steam a plugin that offers a MultiplayerPeer (GodotSteam and others; licence and C# support not checked yet) fits PeerTransport without changing the sessions. The owner has to decide on the Steam account; nothing here creates one.

## Try it
```
bash tools/port/setup.sh && . ~/.dmport/env.sh     # setup.sh is on port/next
bash tools/port/net_demo.sh /tmp/netdemo
$GODOT --path /tmp/netdemo demo/online.tscn        # H host, J join a match in this house; WASD, shift, left mouse button
$GODOT --path /tmp/netdemo demo/online.tscn -- --join=192.168.1.20
(cd tools/port/net_test && dotnet run -c Release)   # rules, bad lines, rubbish, memory: about 15 s
node tools/port/net_proof.js /tmp/netdemo 60 30 3   # real programs: about 30 s
```
