using System;
using Making;

namespace Deepmaw.Core.Modes;
using Body = Making.Body; using Place = Making.Place;

/// <summary>The person and the made things: grab hold and be carried off, get on or into something, steer what lets itself be steered, take something light and throw it. What a thing is and where one can hold it says core/Things/Nature.cs; nothing here goes by its name.</summary>
public sealed partial class Maker
{
    public const float Heavy = 70 /* kilograms of a person */, Jumps = 5.6f, Hurts = 6 /* metres one falls without harm */, Arm = 1.35f; public readonly Doings Doings; public int Caught1, Thrown1, Rides; /// <summary>The longest and the highest anybody was carried.</summary>
    public float Carried, Highest;

    // ---------------------------------------------------------------- what the things ask of the world
    public float Water(float x, float z) { float g = World.Island.HeightAt(x, z); return g < -0.05f ? 0 : float.NaN; }
    public bool Near(Body from, Whom whom, out V at, out float size)
    {
        at = default; size = 0; float best = whom == Whom.Food ? 20 : 60; best *= best; bool found = false; void Look(V p, float s) { V d = p - from.At; float l = d.X * d.X + d.Z * d.Z; if (l < best) { best = l; found = true; at0 = p; size0 = s; } }
        if (whom == Whom.Maker) { if (Owner(from) is { } mine && Doings.Find(mine.No)?.On != from) Look(new V(mine.X, mine.Y, mine.Z), 0.4f); if (!found) foreach (var p in Game.People) if (p.Here && Doings.Find(p.No)?.On != from) Look(new V(p.X, p.Y, p.Z), 0.4f); } else if (whom == Whom.Foe) { foreach (var q in Moods) if (!q.Off && !q.Trapped && q.Hunter.M.Alive) Look(new V(q.Hunter.M.X, q.Hunter.M.Y, q.Hunter.M.Z), 0.7f * q.Hunter.M.R); } else foreach (var m in All) if (m.Body != from && !m.Body.Gone && m.Sense.Food > 0.05f && !m.Sense.Lives) Look(m.Body.At, 0.2f);
        at = at0; size = size0; return found;
    } V at0; float size0;

    // ---------------------------------------------------------------- the one key
    static V Front(Person p) => new(p.X + 0.4f * MathF.Sin(p.Yaw), p.Y + (p.Air ? 1.9f : 1.5f), p.Z + 0.4f * MathF.Cos(p.Yaw));
    /// <summary>The likeliest wish: what a person can do here and now with the things in reach, and the word for it. False: nothing.</summary>
    public bool Offer(Person p, out Body on, out Place hold, out string word)
    {
        on = null; hold = default; word = ""; var on0 = Doings.Riding(p.No); if (Doings.Holding(p.No) is { } r) { on = r.On; hold = r.Hold; word = Doings.Of(on).Nature.Worn ? "Remove" : "Put down"; return true; } if (on0 != null) { on = on0.On; var na = Doings.Of(on).Nature; if (!on0.Steers && na.Steered && na.Helm >= 0 && !on.Thing.Driverless && Doings.At(on, na.Helm) == null) { hold = na.Places[na.Helm]; word = "Take the helm"; return true; } hold = on0.Hold; word = hold.How == Grasp.Hang ? "Let go" : hold.How == Grasp.Wear ? "Remove" : "Get off"; return true; }
        V hands = Front(p), feet = new(p.X, p.Y + 0.3f, p.Z); float best = 0; foreach (var m in All)
        {
            var b = m.Body; if (b.Gone || b.Held || b.Age < 0.5f || (b.Centre - hands).Length > b.Reach + 2.5f) continue; var n = Doings.Of(b).Nature; if (b.Piece && b.Weight > Making.Nature.Hands) continue; bool goes = n.Manner is Manner.Does or Manner.Wills && (n.Can & Can.Fly) != 0, foe = n.Manner == Manner.Wills && !n.Steered; var st = b.Stand; bool seats = false; /* the roof only when the seats are taken */ for (int i = 0; i < n.Places.Count; i++) seats |= n.Places[i].How is Grasp.Sit or Grasp.Enter && Doings.At(b, i) == null; for (int i = 0; i < n.Places.Count; i++)
            {
                var h = n.Places[i]; if (Doings.At(b, i) != null || h.How == Grasp.Stand && seats) continue;
                float want = h.How switch { Grasp.Sit => n.Steered ? 3 : 0.7f, Grasp.Enter => n.Steered ? 2.8f : 1.2f, Grasp.Hang => goes ? 2.5f : m.Sense.Climb && b.Half.Y > 1 ? 0.6f : 0, Grasp.Take => foe ? 0 : 1.6f, Grasp.Stand => n.Steered || goes ? 1.2f : 0, _ => 0 }; if (want <= 0) continue; if (m.Sense.Lives && !n.Steered && h.How != Grasp.Take) want *= 0.3f; V at = st.Place(h.At * b.Size); if (h.How == Grasp.Enter && (b.Thing.Use & Making.Use.Ride) != 0) { /* through the door: from beside it, however high the seat is */ float lift = at.Y - feet.Y, x = MathF.Max(0, b.Half.X - 0.5f); V f0 = st.Own(feet), o = f0 - h.At * b.Size; float along = MathF.Max(0, MathF.Abs(f0.Z) - b.Half.Z + 0.4f) + 0.05f * MathF.Abs(o.Z); /* anywhere beside it: nobody looks for the right door */ o = new V(MathF.Sign(o.X) * MathF.Max(0, MathF.Abs(o.X) - x), 0, along); if (lift is > -0.5f and < 2.4f) at = feet + new V(MathF.Sqrt(o.X * o.X + o.Z * o.Z), 0, 0); } float d = h.How == Grasp.Hang ? (at - hands).Length : MathF.Min((at - hands).Length, (at - feet).Length) - (h.How == Grasp.Take ? 0.2f : 0.9f); if (d > Arm) continue; float v = want / (1 + 0.5f * MathF.Max(0, d)); if (h.Post == Post.Helm && n.Steered) v *= 1.6f; if (v <= best) continue; best = v; on = b; hold = h;
                word = Called(h, n, goes);
            }
        }
        if (on != null && hold.How is Grasp.Sit or Grasp.Enter or Grasp.Stand && Doings.Of(on).Nature is { Steered: true, Helm: >= 0 } na1 && hold.Post != Post.Helm && Doings.At(on, na1.Helm) == null && (na1.Places[na1.Helm].At - hold.At).Length < 4) { hold = na1.Places[na1.Helm]; word = Called(hold, na1, false); } return on != null;
    }
    static string Called(Place h, Making.Nature n, bool goes) => h.How switch { Grasp.Take => n.Worn ? "Put on" : "Pick up", Grasp.Hang => goes ? "Grab on" : "Climb", _ when h.Post == Post.Along && n.Steered => "Get on", _ when n.Steered && (n.Can & Can.Fly) != 0 => "Fly", _ when n.Steered && (n.Can & Can.Walk) != 0 => "Ride", _ when n.Steered && (n.Can & Can.Roll) != 0 => "Drive", _ when n.Steered && (n.Can & Can.Swim) != 0 => "Set off", Grasp.Stand => "Climb on", Grasp.Sit => "Sit down", _ => "Get in" };
    /// <summary>The key was pressed. True: a made thing answered it.</summary>
    internal bool Use(Person p)
    {
        if (Doings.Holding(p.No) != null) { Leave(p); return true; } if (Doings.Riding(p.No) is { } on0) { if (!Offer(p, out var o1, out var h1, out _) || h1.Post != Post.Helm || on0.Hold.Post == Post.Helm || !Doings.Move(p.No, Doings.Of(o1).Nature.Helm)) Leave(p); return true; } if (!Offer(p, out var on, out var hold, out _)) return false; var r = Doings.Take(p.No, Heavy, on, hold); p.Air = false; p.Vy = 0; p.DiveLeft = 0; if (hold.How == Grasp.Take) { on.Held = true; Caught1++; } else Rides++; began[p.No & 3] = World.Time; return true;
    } readonly float[] began = new float[4]; /* a guest at the helm: the one that is worked out beforehand (Net/Helm.cs) */ internal Rider Instead; /* and one that is on foot by now, though it is still shown on a thing */ internal bool Off;
    /// <summary>Lets go of whatever it is: with the speed they had together.</summary>
    public void Leave(Person p)
    {
        if ((Doings.Holding(p.No) ?? Doings.Riding(p.No)) is not { } r) return; bool held = r.Hold.How == Grasp.Take; var b = r.On; V v = held ? Doings.Release(p.No) : Doings.Let(p.No); if (held) { b.Held = false; b.Speed = new V(p.Vx, 0, p.Vz); b.Spin = V.Zero; b.Wake(); return; }
        Carried = MathF.Max(Carried, World.Time - began[p.No & 3]); p.Air = true; p.From = p.Y; p.Vx = v.X; p.Vz = v.Z; p.Vy = MathF.Min(3, v.Y) + (r.Hold.How is Grasp.Hang or Grasp.Wear ? 0 : 2);
    }
    void Throw(Person p, Rider r)
    {
        var b = r.On; float w = b.Weight, fast = Math.Clamp(30 / MathF.Pow(1 + 0.4f * w, 0.33f), 8.5f, 21), up = p.AimPitch + 0.16f; foreach (var q in Moods) { var m = q.Hunter.M; float dx = m.X - p.X, dz = m.Z - p.Z, d = MathF.Sqrt(dx * dx + dz * dz); if (!m.Alive || d > 32 || MathF.Abs(Num.AngDiff(p.AimYaw, MathF.Atan2(dx, dz))) > 0.12f + 0.9f * m.R / MathF.Max(1, d)) continue; /* looking at it: the arc that reaches its chest, or the farthest there is */ float h = m.Y + 1.3f * m.R - p.Y - 1.5f, f2 = fast * fast, k = f2 * f2 - Bodies.Gravity * (Bodies.Gravity * d * d + 2 * h * f2); up = k >= 0 ? MathF.Atan2(f2 - MathF.Sqrt(k), Bodies.Gravity * d) : 0.75f; } float c = MathF.Cos(up); Doings.Release(p.No); b.Held = false; b.Speed = new(MathF.Sin(p.AimYaw) * c * fast + p.Vx, MathF.Sin(up) * fast, MathF.Cos(p.AimYaw) * c * fast + p.Vz); b.Spin = new(3 * MathF.Cos(p.AimYaw), 0, -3 * MathF.Sin(p.AimYaw)); b.At += new V(MathF.Sin(p.AimYaw), 0.4f, MathF.Cos(p.AimYaw)) * 0.6f; b.Wake(); if (Of(b.Id) is { } it) it.Thrown = 3; Thrown1++;
    }
    /// <summary>What a person holds in the hands, or null.</summary>
    public Body InHand(Person p) => Doings.Holding(p.No)?.On is { } b && !Doings.Of(b).Nature.Worn ? b : null;
    /// <summary>What a person has on the back, on foot or flying, or null.</summary>
    public Body OnBack(Person p) => Doings.Find(p.No)?.On is { } b && Doings.Of(b).Nature.Worn ? b : null;

    // ---------------------------------------------------------------- how a person moves when it does not simply walk
    /// <summary>On or in a thing, or in the air: true, and it has been moved. Otherwise Survival walks it.</summary>
    internal bool Carries(Person p, float dt)
    {
        var r = Instead ?? (Off ? null : Doings.Riding(p.No)); if (r != null)
        {
            float s = MathF.Sin(MathF.Atan2(r.On.Turn.Ahead.X, r.On.Turn.Ahead.Z)), c = MathF.Cos(MathF.Atan2(r.On.Turn.Ahead.X, r.On.Turn.Ahead.Z)); r.Ahead = Math.Clamp(p.MoveX * s + p.MoveZ * c, -1, 1); r.Turn = Math.Clamp(p.MoveX * c - p.MoveZ * s, -1, 1) * 1.6f; if (Doings.Of(r.On).Nature.Backs) { /* what has wheels goes backwards like a car */ if (r.Ahead < -0.4f) { r.Ahead = MathF.Max(-0.45f, r.Ahead); r.Turn = -r.Turn; } else if (r.Turn != 0 && r.Ahead < 0.3f) r.Ahead = 0.3f; } else { if (r.Ahead < -0.4f && MathF.Abs(r.Turn) < 0.3f) r.Turn = 1.6f; if (r.Turn != 0 && r.Ahead < 0.3f) r.Ahead = 0.3f; } r.Up = p.WantCrouch ? -1 : p.WantJump || p.WantSprint ? 1 : 0; if (p.WantThrow && !r.Steers && Doings.Holding(p.No) is { } own) Throw(p, own); p.WantJump = p.WantDive = p.WantThrow = false;
            V at = r.At, v = r.Speed; p.Moved += 0; p.X = at.X; p.Y = MathF.Max(at.Y, World.Island.HeightAt(at.X, at.Z)); p.Z = at.Z; p.Vx = v.X; p.Vz = v.Z; p.Crouch = 0; p.Yaw += Num.AngDiff(p.Yaw, r.Steers || r.Hold.How == Grasp.Hang ? MathF.Atan2(s, c) : p.AimYaw) * MathF.Min(1, 5 * dt); p.Stamina = MathF.Min(1, p.Stamina + 0.05f * dt); Highest = MathF.Max(Highest, p.Y - World.Island.HeightAt(p.X, p.Z));
            if (r != Instead && r.Hold.How == Grasp.Hang && cover.Solid(p.X, p.Y + 1, p.Z)) Leave(p); if (r != Instead && !Game.Follows && r.Hold.How == Grasp.Wear && r.Up <= 0 && World.Time - began[p.No & 3] > 0.4f && Floor2(p) is var land && p.Y <= land + 0.08f) Lands(p, r, land); return true;
        }
        r = Doings.Holding(p.No); if (r != null && Doings.Of(r.On).Nature is { Worn: true } worn) { /* on the back: it is not thrown, and with the jump key it carries */ p.WantThrow = false; if (p.WantJump && (worn.Can & Can.Fly) != 0 && worn.Helm == 0 && worn.Steered && p.Winded <= 0 && !p.Down && !Game.Follows && !Off && Instead == null) { Rises(p, r); return true; } } if (r != null && p.WantThrow) { Throw(p, r); r = null; } p.WantThrow = false; float g = Floor2(p);
        if (!p.Air) { if (p.WantJump && p.Winded <= 0) { p.Air = true; p.Vy = Jumps; p.From = p.Y; } p.WantJump = false; if (p.Y > g + 1.2f) { p.Air = true; p.From = p.Y; p.Vy = 0; } if (!p.Air) return false; }
        /* in the air: an umbrella over the head lets one down slowly */
        bool glides = r != null && (Doings.Of(r.On).Nature.Can & Can.Glide) != 0; p.Vy -= Bodies.Gravity * dt; if (glides) p.Vy = MathF.Max(p.Vy, -2.2f); float hold = MathF.Min(1, (glides ? 1.6f : 0.9f) * dt), sp = glides ? 5 : Person.Run; float l = MathF.Sqrt(p.MoveX * p.MoveX + p.MoveZ * p.MoveZ); if (l > 0.05f) { p.Vx += (p.MoveX / l * sp - p.Vx) * hold; p.Vz += (p.MoveZ / l * sp - p.Vz) * hold; p.Yaw = MathF.Atan2(p.MoveX, p.MoveZ); }
        float nx = p.X + p.Vx * dt, nz = p.Z + p.Vz * dt; if (cover.Solid(nx, p.Y + 0.8f, p.Z)) { nx = p.X; p.Vx = 0; } if (cover.Solid(nx, p.Y + 0.8f, nz)) { nz = p.Z; p.Vz = 0; } p.X = nx; p.Z = nz; p.Y += p.Vy * dt; p.From = MathF.Max(p.From, p.Y); g = Floor2(p); p.WantJump = p.WantDive = false;
        if (p.Y <= g) { float fell = p.From - g; p.Y = g; p.Air = false; if (!glides && fell > Hurts) { p.Stamina = 0; p.Winded = MathF.Min(6, 0.6f * (fell - 3)); World.Emit(EventKind.Land, p.X, p.Y, p.Z, 0.5f, -1); } p.Vy = 0; } return true;
    }
    /// <summary>Off the ground with what is on the back, or caught by it in a fall.</summary>
    void Rises(Person p, Rider r)
    {
        var b = r.On; Doings.Release(p.No); b.Held = false; b.Turn = Pose.To(V.Zero, p.Yaw); b.At = V.Zero; b.At = new V(p.X, p.Y + 0.05f, p.Z) - b.Stand.Place(Doings.Of(b).Nature.Feet * b.Size); b.Was = b.At; b.WasTurn = b.Turn; b.Speed = new(p.Vx, MathF.Max(3.5f, p.Vy), p.Vz); b.Spin = V.Zero; var d = Doings.Of(b); d.Yaw = p.Yaw; Doings.Take(p.No, Heavy, b, d.Nature.Places[0]); b.Wake(); p.Air = false; p.Vy = 0; p.DiveLeft = 0; p.WantJump = false; began[p.No & 3] = World.Time; Rides++;
    }
    /// <summary>The feet are down: it walks on with the thing on its back.</summary>
    void Lands(Person p, Rider r, float floor)
    {
        var b = r.On; V v = Doings.Let(p.No); int k = Doings.Of(b).Nature.Places.FindIndex(static h => h.How == Grasp.Take); if (k < 0) return; Doings.Take(p.No, Heavy, b, Doings.Of(b).Nature.Places[k]); b.Held = true; Carried = MathF.Max(Carried, World.Time - began[p.No & 3]); p.Y = MathF.Max(p.Y, floor); p.Air = false; p.From = p.Y; p.Vy = 0; p.Vx = v.X; p.Vz = v.Z;
    }
    /// <summary>What is under the feet, never higher than a step above them.</summary>
    float Floor2(Person p) { float g = World.Island.HeightAt(p.X, p.Z), t = Town?.FloorAt(p.X, p.Z, p.Y + 0.4f, 0) ?? float.NaN; if (t > g) g = t; foreach (var m in All) if (!m.Body.Gone && !m.Body.Held && m.Body.Weight > 12 && Within(m.Body, p.X, p.Z) && m.Body.Above(p.X, p.Z) is var a && a > g && a < p.Y + 0.6f) g = a; return MathF.Max(g, -0.6f); }
    /// <summary>What is held goes where the hands are.</summary>
    void Hands(float dt)
    {
        if (Shared && !Game.Follows) foreach (var p in Game.People) if ((!p.Here || p.Down) && Doings.Riding(p.No) != null) Leave(p); /* eaten, gone or hurt: the place is free again */
        foreach (var p in Game.People) if (Doings.Holding(p.No) is { } r)
            {
                if (!p.Here) { Leave(p); continue; } var b = r.On; bool over = p.Air && (Doings.Of(b).Nature.Can & Can.Glide) != 0; float s = MathF.Sin(p.Yaw), c = MathF.Cos(p.Yaw), far = 0.35f + MathF.Min(0.5f, b.Half.Z); b.Was = b.At; b.WasTurn = b.Turn; b.Turn = Pose.To(V.Zero, p.Yaw); if (Doings.Of(b).Nature.Worn) { /* on the back */ b.At = V.Zero; b.At = new V(p.X, p.Y - (p.Down ? 1.05f : p.DiveLeft > 0 ? 0.8f : 0.5f * p.Crouch), p.Z) - b.Stand.Place(Doings.Of(b).Nature.Feet * b.Size); b.Speed = new(p.Vx, 0, p.Vz); b.Spin = V.Zero; b.Rests = false; continue; } V hands = over ? new V(p.X, p.Y + 1.95f, p.Z) : new V(p.X + s * far, p.Y + 1.15f, p.Z + c * far); b.At = hands - b.Turn.Way(r.Hold.At - b.Thing.Balance); b.Speed = new(p.Vx, 0, p.Vz); b.Spin = V.Zero; b.Rests = false;
            }
    }

    // ---------------------------------------------------------------- and the monster
    /// <summary>Can it swallow this person now? Not up in the air over its head, not inside something that still stands.</summary>
    internal bool Open(Person p, Monster m) { if (p.Y > m.Y + 1.9f * m.R) return false; if (Doings.Riding(p.No) is not { Hold.How: Grasp.Enter } r) return true; if (World.Time - bashed > 0.9f) { bashed = World.Time; var b = r.On; World.Emit(EventKind.Blow, b.At.X, b.At.Y, b.At.Z, m.R, m.Id, -1); if (Things.Strike(b, b.Nearest(new V(m.X, m.Y + m.R, m.Z), out _), 2.2e4f * m.Mass, new V(b.At.X - m.X, 0, b.At.Z - m.Z).Unit * (3 * b.Weight)) < 2 && ++blows > 1 + 4 * b.Thing.Hard) { blows = 0; b.Gone = true; } if (b.Gone) Leave(p); } return false; }
    float bashed; int blows;
    /// <summary>In a room of its own nobody is seen, unless it saw them go in.</summary>
    internal bool Hides(Person p, Monster m) { if (Doings.Riding(p.No) is not { Hold.How: Grasp.Enter } r || r.On.Speed.Length > 1.5f) return false; foreach (var h in Game.Hunters) if (h.M == m && h.State is Hunt.Chase or Hunt.Stare) return false; return World.Time - began[p.No & 3] > 1; }
    /// <summary>It runs into something with people on it: whoever sits nearest to it is shaken off, and what is lighter than it tips over.</summary>
    void Shake(Mood q, Made m, float ex, float ez)
    {
        if (World.Time - m.shook < 2.2f) return; m.shook = World.Time; var a = q.Hunter.M; var b = m.Body; Rider near = null; float best = 1e9f; foreach (var r in Doings.Riders) if (r.On == b && r.Hold.How != Grasp.Take) { float d = Dist(a, r.At); if (d < best) { best = d; near = r; } } if (near == null) return;
        V off = new V(ex, 0, ez) * 4 + new V(0, 4.5f, 0); if (near.Who >= 0) { foreach (var p in Game.People) if (p.No == near.Who) { Leave(p); p.Vx += off.X; p.Vz += off.Z; p.Vy = off.Y; } } else { Doings.Let(near.Who); if (Things.Find(-1 - near.Who) is { } w) { w.Speed += off; Doings.Of(w).Off = 1; Doings.Of(w).Dread(new V(a.X, 0, a.Z), 4); } } if (b.Weight < 14 * a.Mass) { b.Wake(); b.Spin += new V(ez, 0, -ex) * MathF.Min(4, 16 * a.Mass / b.Weight); } Tell(Met.Shaken, b, near.Who < 0 ? Things.Find(-1 - near.Who) : null, near.At);
    }
}
