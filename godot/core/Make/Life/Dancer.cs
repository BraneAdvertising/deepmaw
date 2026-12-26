using System;
using System.Collections.Generic;

namespace Making.Life;

/// <summary>Moves any body by fourteen numbers (Deed.cs, Moves): a dance, a shiver, a bow, a backflip. There are no pictures of movements in it. What the numbers do hangs on what the body has: feet step and never slide while they stand, what hangs free swings out, a head nods, lids clap; what has no limbs rocks, hops, bends and flattens. Living things keep their bones and joints (Beast.cs), the others are taken apart by Limbs.cs.
/// One step makes no new objects. Now holds for every part the way from its place at rest to its place in the world, as in Mover.</summary>
public sealed class Dancer
{
    public readonly Thing Thing; public readonly Beast Beast; public readonly Limbs Limbs; public readonly Pose[] Now;
    public float X, Z, Heading, Time; /* how far it has wandered from there by its own Moves, and turned */ public float OffX { get; private set; } public float OffZ { get; private set; } public float Turned { get; private set; }
    // ---- what it is made of
    struct Foot { public V Hip, Sole; public float Length, Side, Off; public bool Fore; public int Pair; /* now */ public V Spot, From; public bool Down; public float Clock, Free, Give; /* still on its way down to its place */ public bool Late; public V Last; }
    readonly Foot[] feet; readonly float hip, high, length, back, wide; readonly int[] legOf; readonly bool[] inner; readonly int root; readonly float lies; /* how steeply the body lies at rest, its head over its hips: 0 level, a quarter turn upright */ readonly V middle; readonly float neck; readonly bool stands; /* on two legs of flesh, or of anything else */
    readonly V[] about, dragged; readonly float[] angle; readonly int[] pivot; V balance;
    // ---- the numbers now, on their way to those that are wanted
    readonly float[] now = new float[Moves.Count], pace = new float[Moves.Count], beats = new float[4], beatNow = new float[4], snaps = new float[4]; float step, turnabout, low, turns; V[] joints = Array.Empty<V>(); float tick, whirls, ground0, crawl, leapt, air; bool flies, set, wasUp, flips; readonly float slow; const float Tau = MathF.Tau, Pi = MathF.PI;
    /// <summary>What a number needs: 0 the feet, 1 the trunk, 2 the head, 3 whatever hangs free. Two ways of moving go side by side when they need different ones.</summary>
    static readonly int[] needs = { -1, 1, 1, 2, 0, 0, 0, 3, 0, 0, 1, -1, 0, -1 };

    /// <summary>Its limbs and trunk follow through their weight (Weight.cs); false: it does exactly what it wants, like a puppet.</summary>
    public bool Weighs = true; readonly Weight weight; bool final, flew;
    public Dancer(Thing t)
    {
        Thing = t; Beast = t.Alive is { Wheel: <= 0 } a ? a : null; int n = t.Parts.Count; Now = new Pose[n]; Array.Fill(Now, Pose.Origin); about = new V[n]; dragged = new V[n]; angle = new float[n]; legOf = new int[n]; inner = new bool[n]; pivot = new int[n]; Array.Fill(legOf, -1); high = MathF.Max(1e-3f, t.Size.Y); wide = MathF.Max(1e-3f, t.Size.X); length = MathF.Max(1e-3f, MathF.Max(t.Size.Z, 0.6f * t.Size.X)); middle = (t.Low + t.High) * 0.5f; lies = Pi / 2;
        if (Beast != null)
        {
            var b = Beast; root = b.Root; feet = new Foot[b.Legs.Count]; for (int i = 0; i < feet.Length; i++) { var l = b.Legs[i]; feet[i] = new Foot { Hip = l.At[0], Sole = l.Sole, Length = l.Length, Side = l.Side, Pair = l.Pair, Fore = b.Pairs > 1 && l.Pair == b.Pairs - 1, Off = (l.Side > 0 ? 0 : 0.5f) + (l.Pair % 2 == 0 ? 0 : 0.5f) }; legOf[l.Bones[0]] = i; for (int k = 1; k < 4; k++) inner[l.Bones[k]] = true; }
            V head = default, tail = default; bool any = false; foreach (var r in b.Rows) { if (r.Role == Role.Carries && r.Bones.Length > 1) { any = true; tail = b.Joint[r.Bones[0]]; head = b.Joint[r.Bones[^1]]; } } foreach (var r in b.Rows) if (r.Role == Role.Neck && r.Bones.Length > 0) { V from = b.Joint[r.Bones[0]], to = b.Joint[r.Bones[^1]]; neck = MathF.Atan2(to.Y - from.Y, MathF.Max(1e-4f, to.Z - from.Z)); if (b.Pairs != 2) { head = to; tail = t.Parts[root].Pose.Place(t.Parts[root].Middle); any = true; } }
            lies = b.Way is Way.Slither ? 0 : any ? Math.Clamp(MathF.Atan2(head.Y - tail.Y, MathF.Abs(head.Z - tail.Z) + 1e-4f), 0, Pi / 2) : b.Legs.Count > 2 || b.Way == Way.Swim && b.Rows.Exists(static r => r.Role == Role.Carries) ? 0 : Pi / 2; if (b.Pairs >= 2) lies = 0; var c = t.Parts[root]; middle = c.Pose.Place(c.Middle); V sum = V.Zero; float w = 0; for (int i = 0; i < n; i++) if ((b.Roles[i] & Role.Carries) != 0) { var q = t.Parts[i]; float m = q.Half.X * q.Half.Y * q.Half.Z + 1e-9f; sum += q.Pose.Place(q.Middle) * m; w += m; } if (w > 0) middle = sum * (1 / w);
        }
        else
        {
            Limbs = new Limbs(t); var l = new List<Foot>(); for (int i = 0; i < Limbs.All.Count; i++) { var o = Limbs.All[i]; if (o.Kind != Limb.Leg) continue; l.Add(new Foot { Hip = o.At, Sole = o.End, Length = (o.At - o.End).Length, Side = o.Side, Off = o.Off, Fore = o.Fore, Pair = i }); } feet = l.ToArray();
        }
        slow = Math.Clamp(MathF.Sqrt(1.5f / MathF.Max(0.01f, t.Size.Length)), 0.3f, 1.2f); joints = new V[feet.Length]; stands = feet.Length > 0; float h = 0, z = 0, k0 = 0; back = 0; foreach (var f in feet) { h += f.Hip.Y / feet.Length; if (!f.Fore) { z += f.Hip.Z; k0++; } } hip = stands ? h : 0.5f * high; back = k0 > 0 ? z / k0 : middle.Z; if (feet.Length == 2) back = 0.5f * (feet[0].Hip.Z + feet[1].Hip.Z); balance = middle - new V(0, hip, back);
        // only parts that are worth it are asked how low they reach
        int p1 = 0; for (int i = 0; i < n; i++) if (n < 40 || t.Parts[i].Half.Length > 0.05f * t.Size.Length) pivot[p1++] = i; if (p1 == 0) p1 = 1; Array.Resize(ref pivot, p1); weight = new Weight(t, Beast, Limbs, hip);
    }

    /// <summary>Two ways of moving at once: each number is taken from the first that uses the limbs it needs; what the second needs and cannot have, it does not do. Free: did the second get anything at all.</summary>
    public static bool Side(in Moves a, in Moves b) { int mine = Uses(a), other = Uses(b); return (other & ~mine) != 0; }
    static int Uses(in Moves m) { int u = 0; for (int i = 0; i < Moves.Count; i++) if (needs[i] >= 0 && MathF.Abs(m[i]) > 1e-3f) u |= 1 << needs[i]; return u; }
    /// <summary>Beats of the limbs of a group since the start, with the stops of a jerky one in it.</summary>
    float Beat(int g, float much = 1) { float b = beats[g], i = MathF.Floor(b), f = b - i, s = snaps[g] * much; if (s <= 0) return b; float q = Math.Clamp(f * 3.4f, 0, 1); q = q * q * (3 - 2 * q); return i + f + (q - f) * s; }
    static float S(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    static float Swing(float beat) => MathF.Cos(Pi * beat); /* one side, then the other: at its end on every beat, so that a jerky one stops there */
    static float Dip(float beat) => 0.5f + 0.5f * MathF.Cos(Tau * beat); /* down on every beat */
    static Pose Spin(V at, V axis, float a) { float s = MathF.Sin(a), c = MathF.Cos(a), t = 1 - c; float x = axis.X, y = axis.Y, z = axis.Z; var p = new Pose(new(t * x * x + c, t * x * y + s * z, t * x * z - s * y), new(t * x * y - s * z, t * y * y + c, t * y * z + s * x), new(t * x * z + s * y, t * y * z - s * x, t * z * z + c), V.Zero); return p with { At = at - p.Way(at) }; }
    static Pose Mixed(in Pose a, in Pose b, float t) => t <= 0 ? a : t >= 1 ? b : new(V.Mix(a.Right, b.Right, t), V.Mix(a.Up, b.Up, t), V.Mix(a.Ahead, b.Ahead, t), V.Mix(a.At, b.At, t));

    /// <summary>What a thing with these deeds does now: its ways of moving whose hour it is, the first two of them.</summary>
    public static (Moves A, Moves B) Of(List<Deed> deeds, float time, bool near = false, bool touched = false, bool hurt = false, bool night = false, bool wet = false, bool told = false)
    {
        Moves a = default, b = default; if (deeds == null) return (a, b); for (int i = 0; i < deeds.Count; i++) { var d = deeds[i]; if (d.Verb != Verb.Move || d.Moves == default) continue; bool now = d.When switch { When.Always => true, When.Touched => touched, When.Near => near, When.Hurt => hurt, When.Night => night, When.Day => !night, When.Wet => wet, When.Told => told, When.Once => time < 6, _ => time % 12 < 4 }; if (!now) continue; var m = d.Much == 1 || d.Much <= 0 ? d.Moves : d.Moves.By(1, d.Much); if (a == default) a = m; else if (b == default) { b = m; break; } } return (a, b);
    }
    /// <summary>For one whose place somebody else decides: it dances there, on ground of this height.</summary>
    public void Follow(float dt, V at, float heading, in Moves want, in Moves also = default) { if (dt <= 0) return; X = at.X; Z = at.Z; Heading = heading; level = at.Y; flat ??= (x, z) => level; Step(dt, want, also, flat); }
    float level; Func<float, float, float> flat;
    /// <summary>Has it come to rest: every number at nought and its feet at home.</summary>
    public bool Quiet { get { for (int i = 1; i < 13; i++) if (MathF.Abs(now[i]) > 0.01f) return false; return OffX * OffX + OffZ * OffZ < 0.001f * length * length; } }
    public int FootCount => feet.Length; /// <summary>Where a foot is, and whether it stands.</summary>
    public (V At, bool Down) FootOf(int i) => (feet[i].Spot, feet[i].Down && feet[i].Free < 0.02f && !feet[i].Late); /* one still in the air does not stand */
    /// <summary>Where its sole is drawn.</summary>
    public V SoleOf(int i) => Beast != null ? Now[Beast.Legs[i].Bones[3]].Place(Beast.Legs[i].At[4]) : Now[Limbs.All[feet[i].Pair].Parts[0]].Place(feet[i].Sole);
    /// <summary>One step. want: how it is to move, default: stand still. also: a second way, for the limbs the first leaves alone; when there are none, the two take turns.</summary>
    public void Step(float dt, in Moves want, in Moves also = default, Func<float, float, float> ground = null)
    {
        Time += dt; tick = dt; Moves first = want, second = also; bool two = also.Beat > 0 && Uses(also) != 0; if (two && !Side(want, also)) { if ((int)(Time / 5) % 2 == 1) first = also; two = false; } int mine = Uses(first); /* where it is in its score */ first = Played(first, 0, dt); second = Played(second, 1, dt);
        for (int g = 0; g < 4; g++) { bool other = two && (mine & 1 << g) == 0; float to = other ? second.Beat : first.Beat; if (beatNow[g] <= 0) beatNow[g] = to; if (to > 0 && !(g == 0 && flies)) beatNow[g] += (to - beatNow[g]) * MathF.Min(1, 4 * dt); beats[g] += (g == 0 && flies && flips ? MathF.Min(beatNow[g], 0.8f * MathF.Max(0.5f, slow)) : beatNow[g]) * dt; /* a turn in the air takes its time */ if (beats[g] >= 4096) beats[g] -= 4096; snaps[g] += ((other ? second.Snap : first.Snap) - snaps[g]) * MathF.Min(1, 6 * dt); }
        for (int i = 0; i < Moves.Count; i++) { int g = needs[i]; float to = i == 13 ? first.Off : g >= 0 && two && (mine & 1 << g) == 0 ? second[i] : first[i]; if (i == 5) { float leaps = two && (mine & 1) == 0 ? second.Hop : first.Hop; whirls = leaps > 0.5f && to > 0.3f ? to : 0; to *= whirls > 0 ? 0 : 1 - S(0.35f, 0.75f, leaps); } /* what leaps and tips turns over in the air and does not stay on its back */ if (!set) { now[i] = i == 13 ? to : 0; } /* a spring without overshoot: slow for what turns the whole body over, or it would be flung there */ float w = i is 5 or 12 ? 4.2f * slow : 9, a = w * w * (to - now[i]) - 2 * w * pace[i]; pace[i] += a * dt; now[i] += pace[i] * dt; }
        var m = Moves.Of(now); Move(dt, m, ground);
    }

    readonly float[] played = new float[2]; readonly byte[] score = new byte[2];
    Moves Played(in Moves m, int k, float dt) { if (m.Phrase != score[k]) { score[k] = m.Phrase; played[k] = 0; } if (m.Phrase == 0 || m.Phrase >= Verbs.Scores.Count) return m; var s = Verbs.Scores[m.Phrase]; var r = s.At(m, played[k]); played[k] += m.Beat * dt; if (played[k] >= 4096) played[k] -= 4096; return r; }

    void Move(float dt, in Moves wish, Func<float, float, float> ground)
    {
        /* signs that say how: sway below 0 is the hips alone, bob below 0 is up on its toes, step below 0 throws the feet out in front */ float hips = S(0, 0.12f, -wish.Sway), toes = MathF.Max(0, -wish.Bob); heel = stands && Beast != null && (feet.Length == 2 || feet.Length == 4 && Beast.Way != Way.Sprawl) ? MathF.Min(0.9f, 8 * toes) * (feet.Length == 2 ? 1 : wish.Rear) : 0; var m = wish with { Sway = MathF.Abs(wish.Sway), Bob = MathF.Max(0, wish.Bob), Step = MathF.Abs(wish.Step) }; kick = MathF.Max(0, -wish.Step);
        float bf = Beat(0), bt = Beat(1), bh = Beat(2), ba = Beat(3); float off = m.Off; Array.Clear(angle);
        // ---- where it is: it turns, and wanders to and fro on a line, or round in a circle while it turns
        float spin = Tau * m.Turn * dt; if (snaps[0] > 0.01f && beatNow[0] > 0) { float f = beats[0] - MathF.Floor(beats[0]); spin *= 1 + (((f < 0.45f) ? 1 / 0.45f : 0) - 1) * snaps[0] * S(0.3f, 0.6f, MathF.Abs(m.Turn)); /* feet that step round cannot follow a jerk */ } float go = m.Go * length, reach = 0.8f * length; float vx = 0, vz = 0;
        if (MathF.Abs(go) > 1e-3f * length)
        {
            if (MathF.Abs(m.Turn) > 0.05f) { turns += go / (0.45f * length) * dt; float s = MathF.Sin(turns), c = MathF.Cos(turns); vx = -s * go; vz = c * go; float px = 0.45f * length * (c - 1), pz = 0.45f * length * s; float bx = 2 * (px - OffX), bz = 2 * (pz - OffZ), bl = MathF.Sqrt(bx * bx + bz * bz), bm = MathF.Abs(go); if (bl > bm) { bx *= bm / bl; bz *= bm / bl; } vx += bx; vz += bz; } /* onto the circle no quicker than it walks */
            else { if (turnabout > 0) { float d = MathF.Min(turnabout, Pi * 1.2f * Math.Clamp(beatNow[0], 0.6f, 1.2f) * dt); turnabout -= d; spin += d; } else { float a = Turned; vx = MathF.Sin(a) * go; vz = MathF.Cos(a) * go; if (OffX * OffX + OffZ * OffZ > reach * reach && OffX * vx + OffZ * vz > 0) turnabout = Pi; /* far enough from its place, and still going away from it */ } }
        }
        else { turnabout = 0; float d = MathF.Sqrt(OffX * OffX + OffZ * OffZ); if (d > 0.02f * length) { float v = MathF.Min(1.2f * d, 0.35f * length) / d; vx = -OffX * v; vz = -OffZ * v; } /* back to its place */ }
        Turned += spin; if (Turned > Pi) Turned -= Tau; OffX += vx * dt; OffZ += vz * dt; float yaw = Heading + Turned, hs = MathF.Sin(Heading), hc = MathF.Cos(Heading), px0 = X + OffX * hc + OffZ * hs, pz0 = Z - OffX * hs + OffZ * hc, wx = vx * hc + vz * hs, wz = -vx * hs + vz * hc, rate = spin / dt; V ahead = new(MathF.Sin(yaw), 0, MathF.Cos(yaw)), side = new(ahead.Z, 0, -ahead.X); float floor = ground?.Invoke(px0, pz0) ?? 0; ground0 = floor;
        crawl += Pi * beatNow[1] * MathF.Min(1, m.Step + MathF.Abs(m.Go)) * dt; if (crawl > Tau) crawl -= Tau;
        // ---- leaps: a crouch, then the air
        float hop = m.Hop * MathF.Max(high, 0.42f * MathF.Min(1, whirls) * Thing.Size.Length) /* a long one that turns over needs room */, u = 0, crouch = 0, rise = 0; bool up = false; if (!flies) leapt = hop; else hop = leapt; /* off the ground nothing can be changed any more */ if (hop > 0.01f * high) { float f = beats[0] - MathF.Floor(beats[0]), g = 0.34f; if (f < g) crouch = MathF.Sin(Pi * f / g) * MathF.Min(1, 3 * m.Hop); else { u = (f - g) / (1 - g); rise = 4 * u * (1 - u) * hop; up = rise > 0.02f * high; } flies = u > 0; } else flies = false; air = S(0, 0.18f, u) * (1 - S(0.62f, 0.98f, u)) * S(0.04f, 0.22f, hop / high); /* over a small hop the legs just hang */ if (!up && wasUp) for (int i = 0; i < feet.Length; i++) { feet[i].Spot = Home(i, px0, pz0, ahead, side, m, floor); feet[i].Down = true; } wasUp = up;
        // ---- over: what leaps and tips turns over in the air; the rest lies on its back or stands on its head
        float whirl = 0, over = flips ? 1 : 0; if (u <= 0) flips = whirls > 0; /* made up its mind before it left the ground: a turn begun is a turn ended */ float flip = flips ? -Tau * S(0.02f, 0.98f, u) : 0, tip = m.Tip, lain = S(0.42f, 0.72f, tip), headed = S(0.78f, 0.98f, tip), wrong = Pi - lies; float lean = tip < 0.75f ? tip / 0.75f * wrong : wrong + (tip - 0.75f) / 0.25f * Pi / 2; float loose = S(0.42f, 0.62f, tip); /* its feet no longer carry it */
        bool four = feet.Length > 2, flesh = Beast != null; float rear = four ? m.Rear * (1 - loose) * (feet.Length > 4 ? 0.3f : 1) : 0, reared = -rear * (flesh ? 1.18f : 0.5f); if (!stands && flesh && lies < 0.5f && Beast.Way == Way.Swim) { reared = -1.25f * m.Rear * (1 - loose); } bool bare = !stands; /* nothing to step with: it rocks from edge to edge */
        float sway = Swing(bt), nodSlow = 1 - S(1.0f, 2.0f, beatNow[2]), bow = m.Nod * (0.5f - 0.5f * MathF.Cos(Tau * bh)); bool necked = flesh && neck != 0 || Limbs != null && Limbs.All.Exists(static o => o.Kind == Limb.Head); float trunkNod = bow * (necked ? nodSlow * (four && rear < 0.5f ? Beast is { Way: Way.Sprawl } ? 0.15f : 0.55f : 1) : four && rear < 0.5f ? 0.4f : 1) + (necked ? 0.12f * bow * (1 - nodSlow) : 0), headNod = necked ? (bow * (nodSlow > 0.5f ? 0.45f : 1.25f) - 0.35f * m.Nod * (1 - nodSlow)) : 0;
        float bob = m.Bob * high * Dip(bt) * (stands ? 1 : 0) , roll = m.Sway * sway * (stands ? 0.42f : 0.8f) * (1 - 0.7f * lain), shift = m.Sway * sway * 0.5f * hip * (stands ? 1 : 0) * (1 - loose), circle = 0, rock = bare ? 0.3f * MathF.Min(1, m.Step) * Swing(bf) : 0;
        if (hips > 0 && stands) { float above = MathF.Max(0.4f * high, high - hip), out1 = MathF.Min(1, 2.2f * m.Sway) * (four && !flesh ? 0.12f : 0.3f) * hip; shift = shift * (1 - hips) + hips * out1 * sway * (1 - loose); circle = hips * 0.6f * out1 * Swing(bt + 0.5f) * (1 - loose); roll = roll * (1 - hips) + hips * MathF.Atan(out1 / above) * sway; }
        // what has no limbs says with its whole body what others say with theirs
        float flat = m.Squash * (0.45f * Dip(bt) - 0.22f) + (hop > 0 ? (0.3f * crouch - 0.12f * (up ? MathF.Sin(Pi * u) : 0)) * MathF.Min(1, 0.4f + m.Squash) : 0); bool plain = !flesh && Limbs.All.Count == 0; if (plain) flat += 0.16f * m.Reach * (Dip(ba) - 0.5f); flat = Math.Clamp(flat, -0.4f, 0.5f); float shear = flesh ? 0 : m.Sway * sway * (0.3f + 0.6f * m.Squash) * (1 - loose);
        // ---- the trunk: turned about the hips that carry it
        V hinge = rear > 0 || four ? new V(0, hip, back) : new V(0, hip, stands ? back : middle.Z); whirl = (flips ? 1 : 0) * S(0, 0.2f, u) * (1 - S(0.8f, 1, u)); float pitch = reared - lean + flip + trunkNod * (four && rear < 0.5f ? 1 : 0.8f); hinge = V.Mix(hinge, middle, whirl);
        float drop = MathF.Max(0, bob + 0.42f * hip * crouch * (stands && flesh ? 1 : 0)); if (Weighs) { float lands = flew && !up ? MathF.Min(4 * hop / MathF.Max(0.05f, 0.66f / MathF.Max(0.2f, beatNow[0])), 3 * MathF.Sqrt(9.81f * high)) : 0; flew = up; float level1 = pitch - flip, tilt = roll + rock; weight.Trunk(ref level1, ref tilt, ref drop, ref flat, ref shift, ref shear, lands, rise, dt, beatNow[1] * MathF.Min(1, 8 * (MathF.Abs(m.Bob) + m.Sway)), beatNow[2] * MathF.Min(1, 4 * MathF.Abs(m.Nod))); pitch = level1 + flip; roll = tilt - rock; drop = Math.Clamp(drop, -0.06f * hip, 0.42f * hip); { float far = (0.2f + 0.15f * hips) * hip; shift = Math.Clamp(shift, -far, far); } } drop -= Toes();
        var turn = Pose.To(V.Zero, yaw, pitch, roll + rock); if (flat != 0 || shear != 0) { float w = 1 + 0.5f * flat; turn = turn with { Up = turn.Up * (1 - flat) + turn.Right * -shear, Right = turn.Right * w, Ahead = turn.Ahead * w }; }
        V carry = turn.Way(balance); float offset = (carry.X * ahead.X + carry.Z * ahead.Z) - balance.Z, pull = MathF.Min(1, rear * 1.4f + (four ? 0 : 0.8f)); V centre = new V(px0, floor + hinge.Y + rise - drop - low, pz0) + ahead * (hinge.Z - offset * pull + circle) + side * (shift - 0.5f * (carry.X * side.X + carry.Z * side.Z) * (stands ? 1 : 0));
        if (lain > 0 || whirl > 0) { V keep = new V(px0, centre.Y, pz0) + ahead * (middle.Z * (1 - lain)) - turn.Way(middle - hinge) with { Y = 0 }; centre = V.Mix(centre, keep, MathF.Max(lain, whirl)); } var stand = turn with { At = centre - turn.Way(hinge) };
        Bend(m, bf, bt, bh, ba, sway * (1 - 0f * hips), headNod, lain, headed, rear, rise > 0 ? 1 - 2 * u : 0);
        // ---- feet: which stand, which are on their way
        Feet(dt, m, Beat(0, 0.5f) /* a foot has weight: it does not snap like a hand */, px0, pz0, wx, wz, rate, ahead, side, floor, up, loose, rear, rise);
        // ---- hang every part on what carries it; the hips come down until the feet that stand are in reach
        final = false; for (int pass = 0; pass < 3; pass++)
        {
            Hang(stand, m, ba, bf, ahead, side, loose, rear, lain, headed, up, off, over); if (pass == 2 || loose >= 1 || up || !stands) break; float need = 0; for (int i = 0; i < feet.Length; i++) if (feet[i].Down && feet[i].Free < 0.5f) need = MathF.Max(need, Short(i, stand) * (1 - S(0, 0.5f, feet[i].Free))); need = MathF.Min(need, 8 * hip * dt); /* it gives, it does not drop */ if (need < 1e-4f * hip) break; low = MathF.Min(0.5f * hip, low + need); stand = stand with { At = stand.At - new V(0, need, 0) };
        } if (Weighs) { final = true; Hang(stand, m, ba, bf, ahead, side, loose, rear, lain, headed, up, off, over); final = false; } low *= MathF.Exp(-6 * dt);
        // ---- what does not stand on feet lies on the ground with its lowest point
        float lie = stands ? loose : 1; if (lie > 0 || pitch < -0.1f || Weighs) { float least = 1e9f; for (int k = 0; k < pivot.Length; k++) { int i = pivot[k]; var p = Thing.Parts[i]; var q = Now[i].Then(p.Pose); V c = q.Place(p.Middle); float round = p.Shape is Turned && MathF.Abs(q.Up.Y) < 0.98f ? 0.86f : flesh ? 0.72f : 1; float e = (MathF.Abs(q.Right.Y) * p.Half.X + MathF.Abs(q.Up.Y) * p.Half.Y + MathF.Abs(q.Ahead.Y) * p.Half.Z) * round; float under = c.Y - e; if (flesh && stands && loose < 1 && (Beast.Roles[i] & Role.Swings) != 0) under += Math.Clamp(floor - under, 0, 0.03f * Thing.Size.Length) * (1 - loose); least = MathF.Min(least, under); } float by = lie > 0 ? (floor + rise - least) * lie * (1 - whirl) : 0; by = MathF.Max(by, floor - least); for (int i = 0; i < Now.Length; i++) Now[i] = Now[i] with { At = Now[i].At + new V(0, by, 0) }; }
        set = true;
    }

    // ---------------------------------------------------------------- feet
    V Home(int i, float x, float z, V ahead, V side, in Moves m, float floor)
    {
        ref var f = ref feet[i]; float rear = feet.Length == 4 ? m.Rear : 0, pivots = S(0.5f, 0.75f, MathF.Abs(m.Turn)), dx = f.Sole.X * (1 - 0.55f * pivots * (f.Fore && rear > 0.3f ? 0 : 1)), dz = f.Fore ? f.Sole.Z : f.Sole.Z + (back - f.Sole.Z) * (1 - 0.3f) * rear; if (feet.Length == 2) dz *= 1 - 0.6f * pivots; return new V(x, floor, z) + side * dx + ahead * dz;
    }
    void Feet(float dt, in Moves m, float beat, float x, float z, float vx, float vz, float rate, V ahead, V side, float floor, bool up, float loose, float rear, float rise)
    {
        if (feet.Length == 0) return; float pivots = S(0.5f, 0.75f, MathF.Abs(m.Turn)), need = MathF.Max(MathF.Abs(rate) * (1 - pivots) * 1.1f, MathF.Sqrt(vx * vx + vz * vz) / MathF.Max(1e-3f, 0.55f * hip)), own = 0.5f * MathF.Max(0.2f, beatNow[0]), fast = MathF.Max(1, need / own), was = lastBeat; if (!set) was = beat; float d = beat - was; if (d < 0) d += 4096; if (d > 8) d = 0; lastBeat = beat; step += 0.5f * d * fast; if (step >= 4096) step -= 4096; const float part = 0.44f; float left = 1 / MathF.Max(0.1f, own * fast); bool steps = m.Step > 0.02f;
        for (int i = 0; i < feet.Length; i++)
        {
            ref var f = ref feet[i]; V home = Home(i, x, z, ahead, side, m, floor); f.Free = f.Fore ? MathF.Max(loose, S(0.12f, 0.75f, rear)) : MathF.Max(loose, 0); if (!set) { f.Spot = f.From = home; f.Down = true; f.Clock = 0; } if (up || f.Free > 0.5f) { f.Spot = (up && set ? V.Mix(f.Spot, home, 0.3f) : home) with { Y = floor + rise }; f.Down = false; f.Clock = 0.5f; continue; }
            float p = step + f.Off; if (feet.Length == 4 && rear > 0.4f) p = step + (f.Side > 0 ? 0 : 0.5f); p -= MathF.Floor(p); /* the foot on whose side the body leans stands */ float t = (p - 0.5f + part / 2) / part; V gap = home - f.Spot; bool astray = gap.X * gap.X + gap.Z * gap.Z > 0.012f * hip * hip;
            if (t is > 0 and < 1 && (steps || astray || !f.Down))
            {
                if (f.Down) { f.Down = false; f.From = f.Spot; } f.Clock = t; float rest = ((1 - t) * part + 0.5f * (1 - part)) * left, a = rate * rest * (1 - pivots), c = MathF.Cos(a), s = MathF.Sin(a); V ah = new(ahead.X * c + ahead.Z * s, 0, ahead.Z * c - ahead.X * s), si = new(ah.Z, 0, -ah.X); V to = Home(i, x + vx * rest, z + vz * rest, ah, si, m, floor); float e = t * t * (3 - 2 * t), lift = m.Go < -0.02f ? 0.015f * hip : MathF.Max(m.Step, astray ? 0.1f : 0) * f.Length * 0.8f; f.Spot = V.Mix(f.From, to, e) + ah * (kick * f.Length * 0.9f * MathF.Sin(Pi * t)); f.Spot = f.Spot with { Y = floor + lift * 4 * t * (1 - t) };
            }
            else { if (!f.Down) { f.Down = true; f.Spot = f.Spot with { Y = floor }; } f.Clock = 0; if (pivots > 0 && !steps) f.Spot = V.Mix(f.Spot, home, pivots); /* it spins on its toes */ else if (pivots > 0) f.Spot = V.Mix(f.Spot, home, pivots) with { Y = floor }; }
        }
    }
    float lastBeat, heel, kick;
    /// <summary>How much higher the ankles are while it stands on its toes.</summary>
    float Toes() { if (heel <= 0) return 0; var l = Beast.Legs[0]; V d = l.At[3] - l.At[4]; return MathF.Max(0, Pose.To(V.Zero, 0, heel).Way(d).Y - d.Y); }
    float Short(int i, in Pose stand) { ref var f = ref feet[i]; int p = Beast != null ? Thing.Parts[Beast.Legs[i].Bones[0]].Parent : -1; V hip1 = (p >= 0 ? Now[p] : stand).Place(f.Hip), ankle = Beast != null ? f.Spot + new V(0, Beast.Legs[i].At[3].Y + Toes(), 0) : f.Spot; float r = (Beast != null ? 0.985f : 1.03f) * f.Length; V d = hip1 - ankle; float flat = d.X * d.X + d.Z * d.Z, h = MathF.Sqrt(MathF.Max(0.05f * r * r, r * r - flat)); return MathF.Max(0, d.Y - h); }

    // ---------------------------------------------------------------- bones
    void Give(int bone, V axis, float a) { if (angle[bone] == 0) { about[bone] = axis; angle[bone] = a; return; } V v = about[bone] * angle[bone] + axis * a; float l = v.Length; if (l < 1e-6f) { angle[bone] = 0; return; } about[bone] = v * (1 / l); angle[bone] = l; }
    /// <summary>What back, neck, tail, ears, wings and arms do. Every joint keeps within what flesh allows.</summary>
    void Bend(in Moves m, float bf, float bt, float bh, float ba, float sway, float headNod, float lain, float headed, float rear, float climbs)
    {
        if (Beast == null) return; var b = Beast; float off = m.Off, small = MathF.Min(1, m.Sway * 3 + m.Bob * 4 + m.Reach + m.Step + m.Hop); foreach (var r in b.Rows)
        {
            int n = r.Bones.Length; if (n == 0) continue;
            if (r.Role == Role.Neck) { float up = neck * headed * 1.15f + 0.55f * rear * (1 - lain), look = -0.45f * m.Sway * sway; for (int i = 0; i < n; i++) { bool head = i == n - 1 && n > 1; float share = head ? 0.45f : 0.55f / MathF.Max(1, n - 1); if (n == 1) share = 1; Give(r.Bones[i], V.Right, Math.Clamp((headNod * (Beast.Way == Way.Sprawl ? 0.4f : 1) + up) * share * (1 - 0.2f * n / 4), -1.0f, 1.0f)); Give(r.Bones[i], V.Ahead, -0.5f * m.Sway * sway * share); Give(r.Bones[i], V.Up, look * share); } }
            else if (r.Role == Role.Carries && b.Way == Way.Slither) { for (int i = 0; i < n; i++) { float k = i / (float)(n - 1); /* the front third stands up and sways, the rest lies in bends */ float front = S(0.55f, 0.7f, k), raise = MathF.Min(1, 0.5f * m.Rear + m.Sway * 1.5f + m.Reach + m.Bob * 6 + MathF.Abs(m.Nod)); Give(r.Bones[i], V.Up, (1 - front) * 0.28f * MathF.Sin(i * 0.75f + crawl) ); if (k is > 0.58f and < 0.72f) Give(r.Bones[i], V.Right, -1.35f / (0.14f * n) * raise * (1 - lain)); if (k > 0.86f) Give(r.Bones[i], V.Right, (1.0f * raise + headNod) / (0.14f * n)); if (k > 0.6f) Give(r.Bones[i], V.Ahead, 1.6f * m.Sway * MathF.Cos(Pi * bt - 2.5f * (k - 0.6f)) / (0.4f * n)); } }
            else if (r.Role == Role.Carries) { int d = Array.IndexOf(r.Bones, b.Root); for (int i = 0; i < n; i++) { if (i == d) continue; int s = i < d || d < 0 ? 1 : -1; float k = 1f / MathF.Max(1, n - 1); bool swims = b.Way == Way.Swim; float wave = Swing(bt - 0.25f * Math.Abs(i - d)); Give(r.Bones[i], b.Sideways || !swims ? V.Up : V.Right, Math.Clamp((m.Sway * 0.9f + (swims ? 0.6f * MathF.Min(1, m.Reach + m.Step + m.Hop) : 0)) * wave * s * k * (swims ? 2 : 1), -0.5f, 0.5f)); if (b.Pairs != 2 || rear > 0.5f) Give(r.Bones[i], V.Ahead, Math.Clamp(-0.5f * m.Sway * sway * s * k, -0.4f, 0.4f)); Give(r.Bones[i], V.Right, 0.25f * m.Squash * (Dip(bt) - 0.5f) * s); } }
            else if (r.Role == Role.Swings) for (int i = 0; i < n; i++) { Give(r.Bones[i], V.Up, Math.Clamp((0.25f * small + 0.6f * m.Sway) * Swing(bt - 0.22f * i) + 0.05f * MathF.Sin(Time * 1.3f - 0.6f * i), -0.7f, 0.7f)); Give(r.Bones[i], V.Right, 0.30f * climbs * MathF.Min(1, 2 * m.Hop) / n + (i == 0 ? 0.9f * rear : 0) * (1 - lain) - (i == 0 ? 0.6f * lain : 0)); }
            else if (r.Role == Role.Hears) for (int i = 0; i < n; i++) { Give(r.Bones[i], V.Ahead, r.Side * (0.35f * m.Bob * 6 * (Dip(bt - 0.15f) - 0.5f) + 0.3f * m.Sway * Swing(bt - 0.2f) + 0.3f * climbs * MathF.Min(1, m.Hop))); Give(r.Bones[i], V.Right, 0.4f * m.Nod * Dip(bh - 0.15f)); }
            else if (r.Role == Role.CutsWater) for (int i = 0; i < n; i++) { float w = Swing(ba + (r.Side > 0 ? 0 : off)); Give(r.Bones[i], V.Ahead, r.Side * Math.Clamp(m.Reach * (0.5f + 0.5f * w) * (b.Way == Way.Walk ? 1.7f : 0.9f) / MathF.Max(1, n * 0.7f), -0.2f, 1.6f)); }
            else if (r.Role == Role.CutsAir) for (int i = 0; i < n; i++) { float w = Swing(ba - 0.1f * i + (r.Side > 0 ? 0 : off)); Give(r.Bones[i], V.Ahead, r.Side * (i == 0 ? -0.35f + (0.5f + 0.5f * w) * 1.25f * m.Reach : 0.25f * w * m.Reach)); Give(r.Bones[i], V.Up, r.Side * (i == 1 ? -0.25f : 0.15f)); }
            else if (r.Role == Role.Grips) Arm(r, m, bf, ba, off, lain);
        }
    }
    /// <summary>The arm of an octopus, the trunk of an elephant: a row of bones that can go anywhere. Arms on which it rests lift one after the other.</summary>
    void Arm(Row r, in Moves m, float bf, float ba, float off, float lain)
    {
        int n = r.Bones.Length; V a = Beast.Joint[r.Bones[0]], e = Beast.Joint[r.Bones[^1]], out_ = (e - a) with { Y = 0 }; if (out_.Length < 0.05f * length) out_ = V.Ahead; out_ = out_.Unit; V axis = V.Cross(out_, V.Up).Unit; /* lifts it */ float place = MathF.Atan2(out_.X, out_.Z) / Tau; if (stands) { for (int i = 0; i < n; i++) { Give(r.Bones[i], axis, Math.Clamp((i < n / 2 ? 0.9f : 1.6f) * m.Reach * (0.5f + 0.5f * Swing(ba - 0.1f * i)) / n * 1.6f, -0.6f, 0.6f)); Give(r.Bones[i], V.Ahead, 0.5f * m.Sway * Swing(ba - 0.12f * i) / 2); } return; }
        int k = (int)MathF.Round((place + 0.5f) * 8) & 1; float s = MathF.Max(0, Swing(bf + k)), raise = MathF.Max(m.Step * s, m.Reach * (0.5f + 0.5f * Swing(ba + k * off)) * (k == 0 || off < 0.5f ? 1 : 0.55f)); for (int i = 0; i < n; i++) { Give(r.Bones[i], axis, Math.Clamp((i == 0 ? 1.05f : 0.25f + 0.2f * Swing(ba - 0.3f * i)) * raise * (1 - 0.35f * lain), -0.8f, 1.2f)); Give(r.Bones[i], V.Up, 0.35f * (m.Sway + 0.5f * m.Reach) * MathF.Sin(Pi * ba - 0.9f * i + place * Tau)); if (lain > 0) Give(r.Bones[i], V.Up, 0.18f * lain * m.Reach); }
    }

    void Hang(in Pose stand, in Moves m, float ba, float bf, V ahead, V side, float loose, float rear, float lain, float headed, bool up, float off, float over)
    {
        if (Beast == null) { Things(stand, m, ba, bf, loose, rear, lain, headed, up, off, over); return; } var b = Beast; var parts = Thing.Parts; float open = S(0.05f, 0.4f, m.Reach); for (int i = 0; i < Now.Length; i++)
        {
            if (inner[i]) continue; int p = parts[i].Parent; if (p < 0) { Now[i] = stand; continue; } Pose q; if (Weighs && weight.Loose[i]) { V turn = final ? weight.Hung(i, about[i] * angle[i], Now[p], tick) : about[i] * angle[i]; float a = turn.Length; q = a < 1e-5f ? Now[p] : Now[p].Then(Spin(b.Joint[i], turn * (1 / a), a)); } else q = angle[i] == 0 ? Now[p] : Now[p].Then(Spin(b.Joint[i], about[i], angle[i])); if (b.Way == Way.Fly && (b.Roles[i] & Role.CutsAir) != 0 && open < 1) q = Mixed(Shut(i, Now[p]), q, open); if (stands && loose < 1 && (b.Roles[i] & Role.Swings) != 0) q = Dragged(i, q, ahead, 1 - loose); Now[i] = q; if (legOf[i] >= 0) Leg(legOf[i], q = Now[p], stand, m, ba, ahead, loose, rear, lain, headed, up, off, over);
        }
    }
    /// <summary>A tail that would hang into the ground lies on it. It never carries the body, or an animal that comes down from a leap would stand in the air on its tail.</summary>
    Pose Dragged(int i, in Pose q, V ahead, float much)
    {
        if (Weighs && !final) return q; var part = Thing.Parts[i]; V turn = V.Zero; V j = q.Place(Beast.Joint[i]), d = (q.Place(part.Pose.Place(part.Middle)) - j) * 2; float l = d.Length; if (l < 1e-4f) return q; float want = ground0 + 0.72f * MathF.Min(part.Half.X, MathF.Min(part.Half.Y, part.Half.Z)); 
        float a = MathF.Asin(Math.Clamp((want - j.Y) / l, -0.95f, 0.95f)) - MathF.Asin(Math.Clamp(d.Y / l, -1, 1)); V flat1 = (d with { Y = 0 }) - ahead * (0.2f * l); if (a > 0) turn = V.Cross(flat1, V.Up).Unit * (a * much); /* a tail that swings through under the body changes sides, it does not jump */ turn = V.Mix(dragged[i], turn, MathF.Min(1, 18 * tick)); dragged[i] = turn; a = turn.Length; return a < 1e-4f ? q : Spin(j, turn * (1 / a), a).Then(q);
    }
    /// <summary>A bird's wing against its flank, as Mover lays it.</summary>
    Pose Shut(int i, in Pose body)
    {
        var b = Beast; int row = -1, at = 0; for (int k = 0; k < b.Rows.Count; k++) if (b.Rows[k].Role == Role.CutsAir) { int j = Array.IndexOf(b.Rows[k].Bones, i); if (j >= 0) { row = k; at = j; } } if (row < 0) return body; float s = b.Rows[row].Side; if (at > 0) return body.Then(Spin(b.Joint[i], V.Up, -0.3f * s)); var t = Pose.To(V.Zero, 0, Pi / 2 - b.Lean, -s * Pi / 2); var w = body.Then(t with { At = b.Joint[i] - t.Way(b.Joint[i]) }); float half = MathF.Max(1e-4f, 0.5f * b.Span), shut = MathF.Min(1, 0.6f * b.Length / half); V back1 = w.Right * s, inward = body.Right * -s, joint = w.Place(b.Joint[i]) + body.Right * (s * (b.Flank - 0.18f * MathF.Abs(b.Flank))) - body.Up * (0.8f * MathF.Abs(b.Flank)) - back1 * (0.1f * b.Length); w = w with { Right = (back1 + inward * 0.06f).Unit * (s * shut), Ahead = w.Ahead * 0.5f }; return w with { At = joint - w.Way(b.Joint[i]) };
    }
    /// <summary>Where a leg that carries nothing is, seen from its hip in the numbers of the body.</summary>
    V Swung(int i, in Moves m, float ba, float loose, float rear, float lain, float headed, bool up, float off, float over)
    {
        ref var f = ref feet[i]; V down = f.Sole - f.Hip; float long_ = down.Length, s = f.Side, w = Swing(ba + (s > 0 ? 0 : off) + (f.Fore ? 0 : 0.5f * lain)); float raise, out_, far = 0.86f;
        if (lain > 0.01f)
        {   // on its back or its head: the legs go round like the sails of a mill, or stand up straight
            float a = Pi * ba + Tau * (f.Fore ? 0.25f : 0) + (s > 0 ? 0 : Pi * off); float mill = m.Reach * (1 - 0.75f * headed); raise = 0.95f * mill * MathF.Cos(a); out_ = mill * (0.35f + 0.5f * MathF.Sin(a)) + 0.35f * m.Reach * headed; far = 0.95f - 0.25f * mill * (0.5f + 0.5f * MathF.Sin(a + 1)); if (f.Fore) raise += 0.9f * headed; else raise -= 0.9f * headed * (lies < 0.8f ? 1.4f : 0); if (lain < 1) { raise *= lain; out_ *= lain; }
        }
        else if (up) { raise = f.Fore ? 0.7f + 0.4f * over : -0.5f + 0.9f * over; out_ = 0.1f + 0.3f * m.Reach; far = 0.72f - 0.12f * over; }
        else { raise = 0.35f + 1.75f * m.Reach * (0.5f + 0.5f * w); out_ = 0.12f + 0.45f * m.Reach; far = 0.72f + 0.2f * m.Reach * (0.5f + 0.5f * w); }
        float cr = MathF.Cos(raise), sr = MathF.Sin(raise); V d = down * (1 / long_); d = new(d.X, d.Y * cr + d.Z * sr, d.Z * cr - d.Y * sr); float co = MathF.Cos(out_ * s), so = MathF.Sin(out_ * s); d = new(d.X * co - d.Y * so, d.X * so + d.Y * co, d.Z); return d * (long_ * far);
    }
    void Leg(int i, in Pose hip1, in Pose stand, in Moves m, float ba, V ahead, float loose, float rear, float lain, float headed, bool up, float off, float over)
    {
        var l = Beast.Legs[i]; ref var f = ref feet[i]; V a = hip1.Place(l.At[0]); float free = MathF.Max(air, f.Free); float lift = f.Down ? 0 : 4 * f.Clock * (1 - f.Clock), yaw = MathF.Atan2(ahead.X, ahead.Z); var flat = Pose.To(V.Zero, yaw, free < 1 && !f.Down && m.Go >= -0.02f ? 0.5f * MathF.Max(0, 1 - 1.4f * f.Clock) * MathF.Min(1, 2 * m.Step) : 0); if (m.Go < -0.02f && f.Down) flat = Pose.To(V.Zero, yaw, 0.45f * MathF.Min(1, -3 * m.Go)); else if (kick > 0 && !f.Down && free < 1) flat = Pose.To(V.Zero, yaw, -MathF.Min(0.7f, 2 * kick) * MathF.Sin(Pi * f.Clock)); else if (heel > 0 && free < 0.5f) flat = Pose.To(V.Zero, yaw, heel); if (m.Go < -0.02f && f.Down) flat = flat with { At = f.Spot + new V(0, 0.0f, 0) - flat.Way(l.At[4]) }; else flat = flat with { At = f.Spot - flat.Way(l.At[4]) };
        var foot = flat; if (free > 0) { V to = a + hip1.Way(Swung(i, m, ba, loose, rear, lain, headed, up, off, over)); var hung = hip1.Then(Pose.To(V.Zero, 0, f.Fore ? 0.5f : 0.35f + 0.5f * lain)); hung = hung with { At = to - hung.Way(l.At[4]) }; foot = Mixed(flat, hung, free); if (free < 1) { /* on an arc from the one to the other, not straight through the shoulder */ V one = flat.Place(l.At[3]) - a, two = hung.Place(l.At[3]) - a, mid = foot.Place(l.At[3]) - a; { float apart = V.Dot(one.Unit, two.Unit), wide1 = 4 * free * (1 - free) * (1 - S(-0.7f, 0.5f, apart)) * l.Length * 0.6f; V by = stand.Ahead * ((f.Fore ? 1 : -1) * wide1); mid += by; foot = foot with { At = foot.At + by }; } float want = one.Length + (two.Length - one.Length) * free, has = mid.Length; if (has < want && has > 1e-5f) foot = foot with { At = foot.At + mid * (want / has - 1) }; } }
        { V own = V.Zero; var o = stand.At; V rel = foot.Place(l.At[3]) - o; own = new(V.Dot(rel, stand.Right), V.Dot(rel, stand.Up), V.Dot(rel, stand.Ahead)); if (set && (free > 0.12f || free > 0 && loose > 0 || !f.Down && loose > 0 || f.Late)) { V d = own - f.Last; float far = d.Length, most = 6 * l.Length * tick; f.Late = far > most; if (far > most) { V held = f.Last + d * (most / far); V to = stand.Right * held.X + stand.Up * held.Y + stand.Ahead * held.Z - rel; foot = foot with { At = foot.At + to }; own = held; } } f.Last = own; } /* a leg in the air is no faster than flesh is */
        Stretch(l, a, foot, stand, f.Give += Weighs && !final ? 0 : ((free > 0.5f ? 0.35f * (1 - 0.7f * lain) : lift * MathF.Min(1, 1.3f * m.Step + 0.15f) * Beast.FoldMost) - f.Give) * 0.3f);
    }
    /// <summary>Three bones from a hip to an ankle (as Mover.Reach): the lower joint gives, and stretches when the way is long.</summary>
    void Stretch(Leg l, V a, Pose foot, in Pose stand, float give)
    {
        V d = foot.Place(l.At[3]), r0 = l.At[1] - l.At[0], r1 = l.At[2] - l.At[1], r2 = l.At[3] - l.At[2]; float n0 = r0.Length, n1 = r1.Length, n2 = r2.Length; V to = d - a; float far = MathF.Max(1e-5f, to.Length); V way = to * (1 / far), own = stand.Way(l.Across).Unit, across = own; if (l.Sprawl) { V c = V.Cross(way, stand.Up); float k = c.Length; if (k > 1e-3f) { c = c * (1 / k); if (V.Dot(c, own) < 0) c = -c; across = V.Mix(own, c, S(0.2f, 0.6f, k) * S(0, 0.5f, V.Dot(c, own))); } int me = Beast.Legs.IndexOf(l); V had = joints[me]; if (had != V.Zero && set) across = V.Mix(had, across, 0.35f); joints[me] = across; /* a knee does not turn over from one picture to the next */ } across = (across - way * V.Dot(across, way)).Unit;
        V u1 = r1.Unit, u2 = r2.Unit; float rest = MathF.Atan2(V.Dot(V.Cross(u1, u2), l.Across), V.Dot(u1, u2)), fold = rest + l.Fold * give; float Reachs(float f) => MathF.Sqrt(MathF.Max(1e-12f, n1 * n1 + n2 * n2 + 2 * n1 * n2 * MathF.Cos(f))); float lower = Reachs(fold), want = far / 0.999f - n0; if (lower < want) { float c = (want * want - n1 * n1 - n2 * n2) / (2 * n1 * n2); fold = c >= 1 ? 0 : MathF.CopySign(MathF.Acos(Math.Clamp(c, -1, 1)), fold); lower = Reachs(fold); }
        if (far > 0.999f * (n0 + lower)) { far = 0.999f * (n0 + lower); d = a + way * far; foot = foot with { At = d - foot.Way(l.At[3]) }; } V chord = l.At[3] - l.At[0]; float bend = V.Dot(V.Cross(chord, r0), l.Across) >= 0 ? 1 : -1; V j1 = a + Mover.Corner(way, across, n0, lower, far, bend), rest1 = d - j1; float lf = MathF.Max(1e-5f, rest1.Length); V j2 = j1 + Mover.Corner(rest1 * (1 / lf), across, n1, n2, lf, fold >= 0 ? -1 : 1);
        Now[l.Bones[0]] = Mover.Set(l.At[0], r0, l.Across, a, j1 - a, across); Now[l.Bones[1]] = Mover.Set(l.At[1], r1, l.Across, j1, j2 - j1, across); Now[l.Bones[2]] = Mover.Set(l.At[2], r2, l.Across, j2, d - j2, across); Now[l.Bones[3]] = foot;
    }

    // ---------------------------------------------------------------- things that do not live
    void Things(in Pose stand, in Moves m, float ba, float bf, float loose, float rear, float lain, float headed, bool up, float off, float over)
    {
        for (int i = 0; i < Now.Length; i++) if (Limbs.Of[i] < 0) Now[i] = stand; int foot = 0; float bh = Beat(2), bt = Beat(1), sway = Swing(bt);
        for (int k = 0; k < Limbs.All.Count; k++)
        {
            var o = Limbs.All[k]; Pose q; float side1 = o.Side == 0 ? 1 : o.Side, w = Swing(ba + (side1 > 0 ? 0 : off)); switch (o.Kind)
            {
                case Limb.Leg:
                    {   // stiff: it swings about its top, and draws itself in while it is lifted
                        ref var f = ref feet[foot]; float free = MathF.Max(air, f.Free); V a = stand.Place(f.Hip), to = f.Spot; if (free > 0) to = V.Mix(to, a + stand.Way(Swung(foot, m, ba, loose, rear, lain, headed, up, off, over)), free); V d = to - a; float l = d.Length; V rest = f.Sole - f.Hip; var set1 = Mover.Set(f.Hip, rest, V.Right, a, d, stand.Right.Unit); float s = Math.Clamp(l / MathF.Max(1e-5f, f.Length), 0.5f, 1.08f); V along = d * (1 / MathF.Max(1e-5f, l)); set1 = set1 with { Right = Draw(set1.Right), Up = Draw(set1.Up), Ahead = Draw(set1.Ahead) }; q = set1 with { At = a - set1.Way(f.Hip) }; foot++; break; V Draw(V v) => v + along * (V.Dot(v, along) * (s - 1));
                    }
                case Limb.Rail:
                    {   // a bar from one leg to another: each end goes with its own, and it gives as much as they part
                        var on = Limbs.Joins[k]; int half = (on.Length + 1) / 2, over2 = on.Length - half; V a = V.Zero, e = V.Zero; for (int j = 0; j < on.Length; j++) { var g = Now[Limbs.All[on[j]].Parts[0]]; if (j < half) a += g.Place(o.At) * (1f / half); else e += g.Place(o.End) * (1f / over2); if (on.Length == 1) e = g.Place(o.End); } float low1 = MathF.Min(a.Y, e.Y) - 0.02f * high; if (low1 < ground0) { a += new V(0, ground0 - low1, 0); e += new V(0, ground0 - low1, 0); }
                        V bar = o.End - o.At, d = e - a; float l = MathF.Max(1e-5f, d.Length), s = l / MathF.Max(1e-5f, bar.Length); V along = d * (1 / l); q = Mover.Set(o.At, bar, V.Up, a, d, stand.Up.Unit); V Draw(V v) => v + along * (V.Dot(v, along) * (s - 1)); q = q with { Right = Draw(q.Right), Up = Draw(q.Up), Ahead = Draw(q.Ahead) }; q = q with { At = a - q.Way(o.At) }; break;
                    }
                case Limb.Arm: { float raise = (0.12f + 2.3f * (0.5f + 0.5f * w)) * m.Reach * (o.End.Y > o.At.Y ? -0.35f : 1), fore = 0.5f * m.Reach * Swing(ba + 0.5f + (side1 > 0 ? 0 : off)) + 0.6f * m.Step * Swing(bf + (side1 > 0 ? 1 : 0)) * (1 - lain); q = stand.Then(Spin(o.At, V.Ahead, side1 * raise)).Then(Spin(o.At, V.Right, -fore)); break; }
                case Limb.Head: { float nod = m.Nod * (0.5f - 0.5f * MathF.Cos(Tau * bh)); q = stand.Then(Spin(o.At, V.Right, Math.Clamp(1.1f * nod, -0.9f, 0.9f))).Then(Spin(o.At, V.Ahead, -0.7f * m.Sway * sway)).Then(Spin(o.At, V.Up, 0.5f * m.Sway * Swing(bt + 0.5f))); if (m.Reach > 0) q = q with { At = q.At + stand.Up * (0.03f * high * m.Reach * (0.5f + 0.5f * Swing(2 * ba))) }; break; }
                default: q = stand.Then(Spin(o.At, o.Axis, 0.95f * MathF.Max(m.Reach, 0.5f * MathF.Min(1, 4 * m.Bob + m.Hop)) * (0.5f + 0.5f * w))); break;
            }
            if (final && weight.Loose[k]) q = Swung1(k, o.At, q); foreach (int i in o.Parts) Now[i] = q;
        }
        if (final) for (int i = 0; i < Now.Length; i++) { int k = Limbs.All.Count + i; if (weight.Loose[k]) Now[i] = Swung1(k, new V(Thing.Parts[i].Pose.Place(Thing.Parts[i].Middle).X, Jobs.Span(Thing.Parts[i]).Low, Thing.Parts[i].Pose.Place(Thing.Parts[i].Middle).Z), Now[i]); }
    }
    Pose Swung1(int k, V at, in Pose q) { V turn = weight.Hung(k, V.Zero, q, tick); float a = turn.Length; return a < 1e-5f ? q : q.Then(Spin(at, turn * (1 / a), a)); }
    /// <summary>The mesh of a thing without bones, as its parts are now.</summary>
    public void Bent(Mesh rest, V[] at, V[] normal) { for (int k = 0; k < at.Length; k++) { var p = Now[rest.Of[k]]; at[k] = p.Place(rest.At[k]); normal[k] = p.Way(rest.Normal[k]).Unit; } }
}
