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
| the real world | WorldSim.cs | joins core/Sim, Monster and Food to the sessions; a guest guesses with Monster.Move, the very code the host walks with; what is eaten is found by comparing the list of things with the last step |
| wire | godot/game/Net/PeerTransport.cs | any of Godot's MultiplayerPeers; ENet by address now |
| to play | godot/game/Net/OnlineGame.cs, demo/online_game.tscn | the page (host, matches in this house, an address) and the game with the core lane's own views |
| same house | godot/game/Net/LanFinder.cs | the guest calls into the local network, hosts answer: no address to type |

### What other lanes have to keep in mind
1. What moves a body belongs into `Monster.Move` (walking, falling, swimming), read only from the body, its command, the island and the obstacles. A guest runs it several times for one step when it sets itself right: no counting, no dice in there. New state that steers the walk needs a field in `ActorState` (now: knock-back, weight, stride, planted feet).
2. Things are known by their number in `Food`: both PCs have to add the same things in the same order. NOT solved yet: things added during a match (police, debris) and people who walk about; each PC would have its own. They need events of their own.
3. Lasting changes of houses: as `WorldEvent` (kind and four numbers), the city lane says which.
4. Bites and blows of a player (core/Combat): judge them with `HostSession.SeenBy`. Health, limbs, actions, heat: the fields are in `ActorState`, nobody fills them yet.
5. Both PCs make the list of things from the seed. Computers may round differently: a guest compares number, kinds and order with the host's on joining and says so if they differ (WorldSim.ListOf). Never let a rounded place decide whether a thing exists; whether two different computers really agree has not been tried.
6. Whatever `Monster.Move` reads from the step before must be in `ActorState` (the depth of the water was missing), and what depends on time must ask `World.Time`: a guest sets it for every step it guesses. Not sent yet: MoveK, TurnK, GuardYaw, SpeedMul (lost limbs, guard).
7. The list of changes only grows (about 2 bytes for an eaten thing); it can start anew when a tier ends.

## Measured
In one process, simulated time, four players and three rivals (tools/port/net_test), bytes with all headers:

| line, each way | own body set right | inputs there in time | others shown | each guest down / up, bytes a second |
|---|---|---|---|---|
| 5 to 7 ms, no loss | never | 100 % | 133 ms ago | 2 800 / 620 |
| 60 to 90 ms, 2 % lost | once in 17 s, at most 0.4 m | 99.5 % | 333 ms ago | 3 100 / 620 |
| 120 to 180 ms, 10 % lost | once in 10 s, at most 0.55 m | 98.8 % | 633 ms ago | 3 000 / 620 |

Bites at the very edge of the reach, 60 to 80 ms each way: 6 of 157 hit when judged by the present, all when judged by what the biter saw.
A host's step costs about 1 microsecond and 7 bytes of memory for the net itself.

With the real rules (three players, 40 s, eating, running, jumping): own body set right by at most 1 cm at R 0.4, 2 cm at R 12 (60 to 90 ms, 3 % lost), 3 cm at R 40 (100 to 150 ms, 5 % lost); at rest everybody stands at exactly the same place; the same things are eaten everywhere; 1 500 to 2 600 bytes a second to a guest.

Real programs, real island (REAL=1): one host and three guests, R 3, 60 to 90 ms, 3 % lost: same world on all four, same places, largest packet about 125 bytes. Own body set right by 0.4 to 0.8 m at most when the players keep apart.

**The wide sea** (core/Scale, 10 257 things in the test world): a giant of R 600 swallows the first island: 7 800 changes, alike on both PCs after 0.3 s, under 10 KB for that; ships at most 1.6 m apart. A giant eats the ground it stands on and a guest hears of it a round trip later: its body is set right by up to 0.45 of its radius then.

**Weak spot: bodies that touch.** Two of R 3 that push each other: 3 corrections a second, the largest 1.2 m (rules alone); four programs whose players run for the same meals: up to 1.5 m in three runs (up to 3.1 m before the guess met the others at their newest reported place instead of where they are drawn). The picture eases it away in about a tenth of a second. The fight lane's holds and throws must therefore not be guessed: while `Rooted` or held, a guest follows the host.

Real programs, stand-in world (tools/port/net_proof.js): one host and three guests, four Godot processes on one machine over ENet, the guests through a UDP line of 60 to 90 ms each way with 3 % lost: same world on all four at the end, corrections at most 0.45 m, 1 to 2 % of inputs late, largest packet 202 bytes, a fifth player is refused. Local search: found and joined in one test on one machine.

NOT verified: two machines, a home router, the firewall question Windows asks at the first hosting, a real line, fights, people and cars that move, police, buildings (not in core yet), other species than DEEPMAW online (no models yet), the name tags over friends by eye, a gamepad on the page.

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
(cd godot && dotnet build DEEPMAW.csproj && $GODOT --headless --path . --import)
$GODOT --path godot demo/online_game.tscn           # the real island
$GODOT --path godot demo/online.tscn                # stand-in world: H host, J join a match in this house; WASD, shift, left mouse button
$GODOT --path godot demo/online_game.tscn -- --join=192.168.1.20
(cd tools/port/net_test && dotnet run -c Release)   # rules, bad lines, rubbish, memory: about 15 s
node tools/port/net_proof.js $PWD/godot 60 30 3   # real programs: about 30 s
REAL=1 EXTRA="--r=3" node tools/port/net_proof.js $PWD/godot 60 30 3
```
