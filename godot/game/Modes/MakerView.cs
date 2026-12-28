using System;
using System;
using System.Collections.Generic;
using Deepmaw.Core.Modes;
using Godot;
using Making;

namespace Deepmaw;

/// <summary>Draws what the person of the maker's mode has made (core/Modes/Maker): the mesh of the recipe where the rules say the thing is; fire, current, slippery and sticky ground by the states of Fx (game/Fx/FxStates.cs).</summary>
public partial class MakerView : Node3D
{
    sealed class One { public MeshInstance3D Mesh, Cabin; /* the limbs of a living thing (game/Make/Walker.cs) */ public Walker Walks; public Limbs Moves; public float Born, Shocks; /* with people inside: without its panes, so that one sees them */ public ArrayMesh Shut, Bare; public bool Manned, Asked; /* a cage: cut into short lengths, so that its bars can bow; how many blows are in the picture */ public MakeView.Raw Fine; public int Bent; public bool Lit, Wet; }
    public Maker Maker; public Fx Fx; readonly Dictionary<Maker.Made, One> shown = new(); readonly List<Maker.Made> gone = new();
    public override void _Ready() { Depot.Reserve(Depot.Pages); if (Main.Arg("fulldepot") != null) Depot.Fill(600); MakeView.Skin(); MakeView.Clear(); }
    static Vector3? Snout(Core.Monster who) { foreach (var v in KaijuView.Live) if (v.Of == who && v.Mover is { Scale: > 0 } mv) { var p = mv.MouthAt; return new Vector3(p.X, p.Y, p.Z); } return null; }
    public static Transform3D At(Body b, float t)
    {
        Quaternion Q(Pose p) => new Basis(new Vector3(p.Right.X, p.Right.Y, p.Right.Z), new Vector3(p.Up.X, p.Up.Y, p.Up.Z), new Vector3(p.Ahead.X, p.Ahead.Y, p.Ahead.Z)).Orthonormalized().GetRotationQuaternion(); var turn = new Basis(Q(b.WasTurn).Slerp(Q(b.Turn), t)); var c = new Vector3(b.Was.X + (b.At.X - b.Was.X) * t, b.Was.Y + (b.At.Y - b.Was.Y) * t, b.Was.Z + (b.At.Z - b.Was.Z) * t); var o = b.Thing.Balance; float k = b.Size; return new Transform3D(k == 1 ? turn : turn.Scaled(new Vector3(k, k, k)), c - turn * new Vector3(o.X, o.Y, o.Z) * k);
    }
    /// <summary>Meshes that were worked out with the preview (MakerPanel); all others are made beside the picture and come some pictures later.</summary>
    public static readonly Dictionary<Making.Thing, (ArrayMesh Mesh, bool Far)> Shapes = new(); sealed class Job { public Maker.Made M; public One O; public MakeView.Raw Raw; /* it stands there already, as from afar */ public bool Swap; } readonly System.Collections.Concurrent.ConcurrentQueue<Job> done = new();
    /// <summary>Made beside the picture: what takes long as from afar first, then as it is. stands: the far one is there.</summary>
    void Begin(Maker.Made m, One o, bool stands)
    {
        var t = m.Body.Thing; bool bones = !m.Body.Piece && Walker.Wants(t); System.Threading.Tasks.Task.Run(Crew.Of(() => Making.Quit.Unless(() => m.Body.Gone, () => { if (!stands && t.Slow) { done.Enqueue(new Job { M = m, O = o, Raw = MakeView.Ahead(MakeView.Work(t, 2, m.Age, bones: bones)) }); stands = true; } done.Enqueue(new Job { M = m, O = o, Raw = MakeView.Ahead(MakeView.Work(t, 0, m.Age, bones: bones)), Swap = stands }); })));
    }
    /// <summary>The near one in the place of the far one, limbs and states stay.</summary>
    void Change(Maker.Made m, One o, MakeView.Raw raw) { using var clock = Hitch.Of("near one"); if (m.Body.Gone || MakeView.Build(raw) is not { } mesh) return; if (o.Shut != null) o.Shut = mesh; if (!o.Manned || o.Bare == null) o.Mesh.Mesh = mesh; }
    void Wear(Maker.Made m, One o, ArrayMesh mesh) { var b = m.Body; if (b.Gone) return; o.Mesh.Mesh = mesh; if (b.Piece) return; using (Hitch.Of("limbs")) o.Walks = Walker.Of(o.Mesh, b.Thing, m.Age, mesh); using (Hitch.Of("rising")) Fx.Build(o.Mesh, b.Thing); }
    /// <summary>Wings that beat and wheels that turn: each part with what hangs on it, about the place where it is fastened.</summary>
    sealed class Limbs
    {
        readonly Moved.One parts; readonly Making.Thing t; readonly int[] of; readonly bool[] wheel; float roll, rest; readonly float root; public readonly bool Any;
        public Limbs(MeshInstance3D node, Making.Thing thing, bool flaps)
        {
            t = thing; foreach (var q in t.Parts) if (q.Name == "wing arm") root = MathF.Max(root, MathF.Abs(q.Joint.At.X)); int n = Math.Min(Moved.Most, t.Parts.Count); of = new int[n]; wheel = new bool[n]; for (int i = 0; i < n; i++) { of[i] = -1; for (int k = i, c = 0; k >= 0 && c < 40; k = t.Parts[k].Parent, c++) { var p = t.Parts[k]; if (p.Joint.Kind == Hold.Wheel && p.Parent >= 0) { of[i] = k; wheel[i] = true; } else if (flaps && ((p.Jobs & Making.Job.Flies) != 0 && p.Name.Contains("wing") || p.Name == "wing arm")) { of[i] = k; break; /* the one wing may be fastened to the other: each turns by itself */ } } Any |= of[i] >= 0; }
            if (Any) { float far = 2 * t.Size.Length; parts = new Moved.One(node, n, new Aabb(new Vector3(-far, -far, -far), 2 * far * Vector3.One)); }
        }
        /* still: nobody flies with it, the wings are held up and quiet */ public void Show(float beat, float went, bool still = false, float dt = 0)
        {
            roll += went; rest = Mathf.MoveToward(rest, still ? 1 : 0, 3 * dt); for (int i = 0; i < of.Length; i++)
            {
                if (of[i] < 0) continue; var p = t.Parts[of[i]]; V mid = p.Pose.Place(p.Middle); Transform3D x; if (wheel[i]) { float r = MathF.Max(0.05f, MathF.Max(p.Half.Y, p.Half.Z)); var c = To(mid); x = Turned(c, new Basis(Vector3.Right, roll / r)); }
                else { V j = p.Joint.At; float side = mid.X >= t.Balance.X ? 1 : -1; if (p.Name == "wing arm") j = j with { X = side * root }; x = Turned(new Vector3(j.X, j.Y, j.Z), new Basis(Vector3.Back, side * Mathf.Lerp(0.12f + 0.62f * MathF.Sin(MathF.Tau * beat), 0.15f, rest))); } Moved.Put(parts.Rows, i, x);
            }
            parts.Show();
        }
        static Transform3D Turned(Vector3 about, Basis b) => new(b, about - b * about);
        public void End() => parts?.End();
    }
    /// <summary>Does it now what it does at such an hour? (Doings knows)</summary>
    bool Does(Body b, When w) { if (b.Thing.Deeds is not { } l) return false; ulong on = Maker.Doings.Of(b).Acts; for (int i = 0; i < l.Count && i < 64; i++) if (l[i].When == w && (on >> i & 1) != 0) return true; return w == When.Night && Maker.Dark; }
    /// <summary>What it gives off now: a jet from a hydrant, bubbles, steam, glitter; a machine under water smokes.</summary>
    void Gives(Body b, Maker.Made m, float dt)
    {
        if (b.Piece || b.At.X - Fx.Eye.X is var dx && b.At.Z - Fx.Eye.Z is var dz && dx * dx + dz * dz > 90 * 90) return; if (!m.Dead && Maker.Doings.Of(b) is { Nature: { Worn: true } } && Maker.Doings.Riders.Exists(r => r.On == b && r.Steers)) foreach (var q in b.Thing.Parts) if (q.Name == "nozzle") Fx.Jet(To(b.Stand.Place(q.Pose.Place(q.Middle))), To(b.Turn.Up * -1f), dt); /* a jetpack in the air */
        if (m.Dead) { if (GD.Randf() < 4 * dt) Fx.Trail(To(b.Centre), 0.3f); return; } if (b.Thing.Deeds is not { } l) return; ulong on = Maker.Doings.Of(b).Acts; for (int i = 0; i < l.Count && i < 64; i++)
        {
            if ((on >> i & 1) == 0) continue; var d = l[i]; var g = d.Verb is Verb.Blow or Verb.Pour or Verb.Give or Verb.Drop or Verb.Touch or Verb.Shine ? Fx.Like(d.Object) : d.Verb == Verb.Sound ? Fx.Gift.Notes : Fx.Gift.None; if (g == Fx.Gift.Water && d.Verb is Verb.Give or Verb.Drop && !d.Object.Contains("water")) continue; /* a can of soda is a thing and no jet */ if (d.Verb == Verb.Blow && g == Fx.Gift.None) g = Fx.Gift.Dust; if (d.Verb == Verb.Shine && g == Fx.Gift.None) g = Fx.Gift.Light; if (g == Fx.Gift.None) continue;
            /* the mouth: in front, at the height of the head */ V mouth = b.Centre + b.Turn.Ahead * (0.9f * b.Half.Z) + b.Turn.Up * (0.55f * b.Half.Y); bool jet = d.Verb is Verb.Blow or Verb.Pour; Fx.GiveOff(g, To(mouth), To(b.Turn.Ahead), 2 * b.Half.Length, dt, jet ? 1 : 0.25f);
        }
    }
    int met; /// <summary>What two things did to each other, seen once.</summary>
    void Met()
    {
        for (; met < Maker.Meetings.Count; met++) { var q = Maker.Meetings[met]; if (Maker.World.Time - q.At > 0.5f) continue; var at = To(q.Where); switch (q.What) { case Core.Modes.Met.Quenched: Fx.Steam(at, 0.8f); break; case Core.Modes.Met.Shorted: case Core.Modes.Met.Jolted: Fx.Leap(To(q.By.Centre), at + Vector3.Up * 0.4f, 1); Fx.Trail(at, 0.5f); break; case Core.Modes.Met.Popped: Fx.GiveOff(Fx.Gift.Glitter, at, Vector3.Up, 1, 0.2f, 0); break; case Core.Modes.Met.Tumbles: case Core.Modes.Met.Squashed: Fx.Dust(at, 0.7f, Vector3.Up); break; case Core.Modes.Met.Rattles: Fx.Dust(at - Vector3.Up * q.By.Half.Y, 0.5f, Vector3.Up); break; case Core.Modes.Met.Freed: Fx.Dust(at, 1.2f, Vector3.Up); foreach (var v in KaijuView.Live) if ((v.Position - at).Length() < 12) v.Cried?.Invoke(v.Of); break; case Core.Modes.Met.Stuck: Fx.GiveOff(Fx.Gift.Light, at, Vector3.Up, 1, 0.1f, 0); break; } }
    }
    readonly System.Collections.Concurrent.ConcurrentQueue<(Body B, One O, MakeView.Raw Fine, MakeView.Raw Now)> bowed = new();
    /// <summary>The bars of a cage bow outward where the monster has struck them, more with every blow; worked out beside the picture.</summary>
    void Bows()
    {
        while (bowed.TryDequeue(out var q)) if (!q.B.Gone && IsInstanceValid(q.O.Mesh)) { q.O.Fine = q.Fine; q.O.Mesh.Mesh = MakeView.Build(q.Now); }
        foreach (var (m, o) in shown) { if (m.Bends.Count == o.Bent || m.Body.Gone || o.Walks != null || o.Born < 0.5f) continue; o.Bent = m.Bends.Count; var t = m.Body.Thing; var b = m.Body; var blows = m.Bends.ToArray(); var fine = o.Fine; float age = m.Age; System.Threading.Tasks.Task.Run(Crew.Of(() => { fine ??= Hollow.Fine(MakeView.Work(t, 0, age), t, 9); bowed.Enqueue((b, o, fine, MakeView.Ahead(Hollow.Bowed(fine, t, blows)))); })); }
    }
    readonly System.Collections.Concurrent.ConcurrentQueue<(Body, One, MakeView.Raw, MakeView.Raw)> hollow = new();
    /// <summary>One hollow shell a picture is handed to the card; it was worked out beside the picture.</summary>
    void Hollows() { if (!hollow.TryDequeue(out var q)) return; var (b, o, open, cabin) = q; if (b.Gone || !IsInstanceValid(o.Mesh)) return; using var clock = Hitch.Of("hollow car"); long began = System.Diagnostics.Stopwatch.GetTimestamp(); o.Shut = o.Mesh.Mesh as ArrayMesh; o.Bare = MakeView.Build(open); o.Mesh.AddChild(o.Cabin = new MeshInstance3D { Mesh = MakeView.Build(cabin) }); o.Mesh.Mesh = o.Manned ? o.Bare : o.Shut; o.Cabin.Visible = o.Manned; if (Main.Arg("film") != null) GD.Print($"HOLLOW {b.Thing.Name}: closed {Faces(o.Shut)}, open {Faces(o.Bare)}, inside {Faces(o.Cabin.Mesh as ArrayMesh)} triangles, {System.Diagnostics.Stopwatch.GetElapsedTime(began).TotalMilliseconds:F1} ms of the picture"); }
    static int Faces(ArrayMesh m) { int n = 0; for (int i = 0; m != null && i < m.GetSurfaceCount(); i++) n += m.SurfaceGetArrayIndexLen(i) / 3; return n; }
    /// <summary>From far a car is closed; once somebody sits in it, it is hollow: the shell is open where its panes are, the panes are clear, and there are seats, a floor, a board and a wheel (core/Things/Rooms.cs).</summary>
    void Panes(Body b, One o)
    {
        if (b.Piece || o.Walks != null) return; bool now = false; foreach (var r in Maker.Doings.Riders) now |= r.On == b && r.Hold.How == Grasp.Enter; if (now == o.Manned || o.Born < 0.9f) return; o.Manned = now;
        if (now && o.Bare == null && !o.Asked) { var t = b.Thing; if (Room.Of(t).Count == 0) return; o.Asked = true; System.Threading.Tasks.Task.Run(Crew.Of(() => { var rooms = Room.Of(t); var open = MakeView.Ahead(Hollow.Open(MakeView.Work(t, 0), t, rooms)); var cabin = MakeView.Ahead(MakeView.Work(Room.Fitted(t, rooms), 0)); hollow.Enqueue((b, o, open, cabin)); })); }
        if (o.Bare != null) { o.Mesh.Mesh = now ? o.Bare : o.Shut; o.Cabin.Visible = now; }
    }
    readonly Dictionary<Maker.Tie, MeshInstance3D> lines = new(); readonly List<Maker.Tie> loose = new();
    /// <summary>Ropes and chains between two things: a metre of it, drawn as long as they are apart.</summary>
    void Tied()
    {
        foreach (var t in Maker.Ties) { if (!lines.TryGetValue(t, out var n)) { lines[t] = n = new MeshInstance3D { Mesh = MakeView.Build(MakeView.Work(t.Line, 0)) }; AddChild(n); } Vector3 a = To(t.From), b = To(t.To), d = b - a; float l = MathF.Max(0.1f, d.Length()); var z = d / l; var x = Vector3.Up.Cross(z); x = x.LengthSquared() < 1e-4f ? Vector3.Right : x.Normalized(); n.Transform = new Transform3D(new Basis(x, z.Cross(x), d), (a + b) * 0.5f); }
        loose.Clear(); foreach (var t in lines.Keys) if (t.Gone || !Maker.Ties.Contains(t)) loose.Add(t); foreach (var t in loose) { lines[t].QueueFree(); lines.Remove(t); }
    }
    static Vector3 To(V v) => new(v.X, v.Y, v.Z);
    public void Draw(float blend, float dt)
    {
        Hollows(); Bows();
        for (int i = 0; i < 1 && done.TryDequeue(out var j); i++) if (IsInstanceValid(j.O.Mesh)) { if (j.Swap) Change(j.M, j.O, j.Raw); else { ArrayMesh one; using (Hitch.Of("far one")) one = MakeView.Build(j.Raw); Wear(j.M, j.O, one); } }   /* one piece a picture */
        foreach (var m in Maker.All)
        {
            var b = m.Body; if (!shown.TryGetValue(m, out var o)) { shown[m] = o = new One { Mesh = new MeshInstance3D(), Born = b.Piece ? 9 : 0, Shocks = m.Shocks }; AddChild(o.Mesh); if (Shapes.Remove(b.Thing, out var ready) && ready.Mesh != null) { Wear(m, o, ready.Mesh); if (ready.Far) Begin(m, o, true); } else Begin(m, o, false); }
            o.Born += dt; var at = At(b, blend); if (m.ActFor > 0 && m.OnWhom is { } on && Snout(on) is { } nose) { /* over the eyes, on the snout: where it is drawn, not where the rules guess it */ var mid = To(b.Middle) + To(b.Thing.Balance); float lift = m.Act == Maker.Scene_.Blind ? 0.35f * on.R : 0; var fore = new Vector3(MathF.Sin(on.Yaw), 0, MathF.Cos(on.Yaw)); if (m.Act is Maker.Scene_.Blind or Maker.Scene_.Snout) at.Origin = nose + Vector3.Up * lift + fore * (m.Act == Maker.Scene_.Snout ? 0.25f * on.R : -0.25f * on.R) - at.Basis * mid; else if (m.Act == Maker.Scene_.Circles) at.Origin += new Vector3(nose.X - on.X - 0.5f * on.R * fore.X, nose.Y + 0.5f * on.R - on.Y - Core.Growth.ModelHeight * on.R, nose.Z - on.Z - 0.5f * on.R * fore.Z); } if (o.Walks == null) o.Mesh.Transform = at; else o.Walks.Show(at, dt, o.Born >= 0.5f && b.Turn.Up.Y > 0.9f && MathF.Abs(b.Speed.Y) < 2, true, Does(b, When.Near), Does(b, When.Touched), Does(b, When.Hurt), Does(b, When.Night), Does(b, When.Wet), Does(b, When.Told)); if (o.Born < 0.5f || o.Mesh.Mesh == null) continue;
            if (o.Born > 1 && o.Walks == null && !b.Piece) { var d = Maker.Doings.Of(b); o.Moves ??= new Limbs(o.Mesh, b.Thing, d.Nature.Flaps); if (o.Moves.Any) o.Moves.Show(d.Beat, V.Dot(b.At - b.Was, b.Turn.Ahead), d.Nature.Worn && !Maker.Doings.Riders.Exists(r => r.On == b && r.Steers), dt); }
            if (!b.Piece) Fx.Airs(b.Thing.Airs, To(b.Centre), To(b.Half), dt); Gives(b, m, dt); Panes(b, o); bool lit = m.Burn > 0 && m.Sense.Fire > 0; if (lit != o.Lit) { o.Lit = lit; Fx.Set(o.Mesh, State.Burning, lit ? Mathf.Max(0.4f, m.Sense.Fire) : 0, To(b.Centre), b.Thing); }
            if (m.Shocks > 0 && !o.Wet) { o.Wet = true; Fx.Set(o.Mesh, State.Charged, 0.6f, null, b.Thing); } if (m.Shocks < o.Shocks) { o.Shocks = m.Shocks; var a = Maker.Moods[0].Hunter.M; Fx.Leap(To(b.Centre), new Vector3(a.X, a.Y + 0.6f * a.R, a.Z), 1); if (m.Shocks <= 0) Fx.Set(o.Mesh, State.Charged, 0); }
            if (b.Rests && !o.Wet && (m.Sense.Slip > 0 || m.Sense.Stick > 0) && b.Reach > 0.8f) { o.Wet = true; Fx.Patch(To(b.Centre), b.Reach * 0.95f, m.Sense.Stick > 0, 1, 120); }
        }
        Fx.Caught_(Maker, dt); Met(); Tied(); gone.Clear(); foreach (var m in shown.Keys) if (m.Body.Gone || !Maker.All.Contains(m)) gone.Add(m); foreach (var m in gone) { var o = shown[m]; if (m.Broken) Fx.Splinters(m.Body.Thing, o.Mesh.Transform, To(m.Body.Centre), 0.8f); Fx.Clear(o.Mesh); o.Walks?.End(); o.Moves?.End(); o.Mesh.QueueFree(); shown.Remove(m); }
    }
}
