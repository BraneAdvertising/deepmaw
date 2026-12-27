using System;
using System.Numerics;
using Deepmaw.Core.Combat;

namespace Deepmaw.Core.Body;

/// <summary>Two bodies that have hold of each other: the jaws close on a place of the other one's skin and stay on it, the hands lie on its skin, the body comes up or gives way until nothing hangs in the air and nothing stands in the other;
/// who is bitten follows the tug with its bitten side and pushes against the biter. Only the picture: where the two stand in the rules is not touched.</summary>
public sealed partial class Mover
{
    /// <summary>How far, in radii, the picture of the body stands from its place in the rules while it holds or is held.</summary>
    float grabX, grabZ, grabY; int jaws = -1 /* the place of the prey's skin between the teeth */, handL = -1, handR = -1; float jawsOn, handsOn, pushOn, tugT; Mover prey, biter; Vector3 bitAt, bitWas, bitWay; bool latched; Spring tugX, tugY, tugZ; Fighter mine; Vector3 missed; float lips, pressed; Vector3 off; int looks; float trim, headIn, nip, heldT; bool laid; float dodge, dodgeSide = 1; Vector3 spareL, spareR;
    /// <summary>What it does to the one it holds: a pull in the world, in metres.</summary>
    Vector3 Tug => new Vector3(tugX.X, tugY.X, tugZ.X) * Scale;

    // ---------------------------------------------------------------- the skin, where it is now
    Hide hide; bool sought; Vector3[] skinAt, skinOut; float skinTime = -1; Vector3 skinRoot;
    public Hide Hide { get { if (!sought) { sought = true; hide = Hide.Of(Rig); if (hide != null) { skinAt = new Vector3[hide.Count]; skinOut = new Vector3[hide.Count]; kind = new byte[hide.Count]; for (int i = 0; i < kind.Length; i++) { int b = hide.Bone[i]; bool x = Rig.Names[b].StartsWith("x_", StringComparison.Ordinal); kind[i] = (byte)((Under(b, Rig.Head) ? Skull : 0) | (Under(b, Rig.Neck2) ? Nape : 0) | (Under(b, Rig.Limbs[2].Lower) ? ArmL : 0) | (Under(b, Rig.Limbs[3].Lower) ? ArmR : 0) | (x ? Extra : 0) | (Under(b, Rig.Jaw) ? Chin : 0)); for (int l = 0; l < 4; l++) if (Under(b, Rig.Limbs[l].End)) kind[i] |= Paw; } } } return hide; } }
    /// <summary>What a point of the skin belongs to; Extra: a loose part.</summary>
    byte[] kind; const byte Skull = 1, Nape = 2, ArmL = 4, ArmR = 8, Extra = 16, Chin = 32, Paw = 64;
    Vector3 Turned(Vector3 v) { float s = MathF.Sin(Yaw), c = MathF.Cos(Yaw); return new Vector3(v.X * c + v.Z * s, v.Y, -v.X * s + v.Z * c); }
    Vector3 ToOwn(Vector3 v) { float s = MathF.Sin(Yaw), c = MathF.Cos(Yaw); return new Vector3(v.X * c - v.Z * s, v.Y, v.X * s + v.Z * c); }
    void SkinPoint(int i, out Vector3 at, out Vector3 way)
    {
        var h = Hide; var P = Pose; int a = h.Bone[i], b = h.Second[i]; float k = h.Share[i]; var p = h.At[i]; at = ToWorld(k * (P.P[a] + Vector3.Transform(p - Rig.At[a], P.Q[a])) + (1 - k) * (P.P[b] + Vector3.Transform(p - Rig.At[b], P.Q[b]))); way = Turned(Vector3.Transform(h.Out[i], P.Q[a]));
    }
    /// <summary>For pictures: one place of the skin by its number, where it is in this pose, and which way it faces. False: this body has no skin on record.</summary>
    public bool Skin(int number, out Vector3 at, out Vector3 way) { at = way = default; if (Hide == null || Scale <= 0) return false; SkinPoint(number % hide.Count, out at, out way); return true; }
    /// <summary>The place of the other one's skin between the teeth while they hold it, else -1; and where a place of the own skin is now, in the space of the model: for marks that stay (game/Kaiju/KaijuView.cs).</summary>
    public int Biting => latched ? jaws : -1; public Vector3 Spot(int i) { if (Hide == null || Scale <= 0) return default; SkinPoint(i % hide.Count, out var at, out _); return ToModel(at); }
    /// <summary>All points of the skin in the world; worked out once a picture, and only for those in a grip.</summary>
    bool Feel() { if (Hide == null || Scale <= 0) return false; if (skinTime == time && skinRoot == Root) return true; skinTime = time; skinRoot = Root; for (int i = 0; i < hide.Count; i++) SkinPoint(i, out skinAt[i], out skinOut[i]); return true; }
    bool Under(int bone, int of) { for (; bone >= 0; bone = Rig.Parent[bone]) if (bone == of) return true; return false; }
    /// <summary>How deep a point stands under the skin (metres, below 0: outside), and which way leads out.</summary>
    float Depth(Vector3 p, out int at, bool noHead = false)
    {
        /* inside only if the three nearest places all say so: beside an edge the nearest alone often lies */
        Span<int> n = stackalloc int[3] { -1, -1, -1 }; Span<float> q = stackalloc float[3] { 1e30f, 1e30f, 1e30f }; for (int i = 0; i < hide.Count; i++) { float d = (skinAt[i] - p).LengthSquared(); if (d >= q[2] || noHead && (kind[i] & Skull) != 0) continue; int k = d < q[0] ? 0 : d < q[1] ? 1 : 2; for (int j = 2; j > k; j--) { q[j] = q[j - 1]; n[j] = n[j - 1]; } q[k] = d; n[k] = i; }
        at = Math.Max(0, n[0]); if (n[2] < 0) return -9; float least = 1e30f; for (int k = 0; k < 3; k++) least = MathF.Min(least, Vector3.Dot(skinAt[n[k]] - p, skinOut[n[k]])); return least > 0 && q[0] > 0.2f * Scale * Scale ? 0 : least > 0 ? least : MathF.Min(-1e-4f, -MathF.Sqrt(q[0]));
    }

    // ---------------------------------------------------------------- who bites
    /// <summary>Before Update, the one that bites: whom, and what the rules say of both.</summary>
    public void Bites(Mover other, Monster m, Fighter f, Fighter v)
    {
        if (other == null || f == null || f.Attack == Attack.None) return; mine = f; other.struckAt = true; bool hold = f.Phase == Phase.Hold, teeth = f.Attack is Attack.Chomp or Attack.Quick or Attack.Throw && !f.Missed && other.Hide != null;
        Aim(hold && f.Attack is not (Attack.Seize or Attack.Blow) && f.Site != Part.Trunk ? other.PlaceOf(f.Site) : other.Nearest(new(m.X, m.Y, m.Z)), v?.Down > 0);
        if (Small1(other, f)) { dine = other; dineLate = false; return; }
        if (Gnaws && Eats(f) && EndOf(f) == Finish.Gnaw) { Aim(other.Morsel(f.PhaseU), true); return; }
        if (Plays && Gulps(f)) { if (f.PhaseU < 0.2f && !fresh) Aim(other.TakenAt(MouthAt, out _), true); return; }
        if ((Plays || Punches) && f.Attack == Attack.Blow && !f.Missed && (hold || f.Phase == Phase.Reach && f.T > f.Wind) && !fresh && other.Feel())
        {
            var l = Rig.Limbs[strikeSide > 0 ? 2 : 3]; if (!raking || prey != other) { raking = true; prey = other; handL = handR = -1; int at = Rake(other, l); if (l.Left) handL = at; else handR = at; if (Fists && Slams) { var o = Rig.Limbs[strikeSide > 0 ? 3 : 2]; at = Rake(other, o); if (o.Left) handL = at; else handR = at; } } gripped = true; return;
        }
        if (!teeth || !(hold && !f.Torn || f.Phase == Phase.Reach && f.T > f.Wind) || fresh || lost[0] > 0.3f || !other.Feel()) return;
        if (prey != other || !latched) { int was = jaws; bool same = prey == other; prey = other; if (hold || !same || was < 0 || ++looks % 4 == 0) jaws = Choose(other, f, hold, same ? was : -1); if (jaws != was || !same) bitWas = other.skinAt[jaws]; if (hold) { latched = true; laid = false; handL = handR = -1; tugT = 0; } }
        gripped = true; var now = other.skinAt[jaws]; bitAt = now + Vector3.Clamp(now - bitWas, new(-0.05f * Scale), new(0.05f * Scale)) * (other.time > time ? 0 : 1); bitWas = now; bitWay = other.skinOut[jaws]; aim = bitAt;
    }
    bool gripped; float brace, braceWay = 1;
    /// <summary>For measuring.</summary>
    public string TellHand { get { bool l = strikeSide > 0; int i = l ? lastL : lastR; if (i < 0 || lastOn == null) return "no hand"; lastOn.Feel(); var limb = Rig.Limbs[l ? 2 : 3]; var tip = ToWorld(Pose.P[limb.End] + Vector3.Transform(Grasp(limb), Pose.Q[limb.End])); return $"side {strikeSide} on {(l ? holdOnL : holdOnR):F2} tip off {(tip - lastOn.skinAt[i]).Length() / Scale:F2} shoulder {(ToWorld(Pose.P[limb.Upper]) - lastOn.skinAt[i]).Length() / Scale:F2} arm {limb.Length:F2}+{Grasp(limb).Length():F2} grab {grabX:F2},{grabZ:F2} bites {lastOn.Rig.Names[lastOn.hide.Bone[i]]}"; } }
    public string Tell => jaws < 0 || prey?.hide == null ? "none" : $"bites {prey.Rig.Names[prey.hide.Bone[jaws]]} miss {missed.Length() / Scale:F2} (up {missed.Y / Scale:F2}) lips {lips:F2} chest {pressed:F2} dodge {dodge:F2}/{prey.dodge:F2} off {off.Length():F2} trim {trim:F2} grab {grabX:F2},{grabZ:F2} face {Vector3.Dot(Vector3.Normalize(ToWorld(Pose.P[Rig.Neck1]) - bitAt), bitWay):F2}";
    /// <summary>The place of the skin for the jaws: on the part the rules tear at, turned towards the biter, as near to its mouth as may be.</summary>
    int Choose(Mover o, Fighter f, bool hold, int keep)
    {
        Span<int> top = stackalloc int[Tries]; Span<float> price = stackalloc float[Tries]; price.Fill(1e30f); top.Fill(-1);
        var from = ToWorld(Pose.P[Rig.Neck1]); var mouth = MouthAt; int best = 0; float least = 1e30f; var R = o.Rig; var h = o.hide; float unit = MathF.Min(Scale, o.Scale);
        for (int i = 0; i < h.Count; i++)
        {
            int b = h.Bone[i]; var to = from - o.skinAt[i]; float far = to.Length(), face = Vector3.Dot(to / MathF.Max(1e-4f, far), o.skinOut[i]), cost = (o.skinAt[i] - mouth).Length() / unit + 2.4f * MathF.Max(0, 0.85f - face); if (face < 0.3f) cost += 3; if (b == R.Neck2) cost += 0.4f; byte what = o.kind[i]; if ((what & Skull) != 0) cost += 1.5f; if ((what & Extra) != 0) cost += 1; if (o.lying < 0.5f) cost += 0.8f * MathF.Max(0, 1.35f - (o.skinAt[i].Y - o.Root.Y) / unit); /* not down at the belly or the knee: it would lie on its own to get there */ if ((what & Paw) != 0) cost += 2.5f; /* a hand is no hold: it is small and flies about */
            if (cost < least) { var room = o.skinAt[i] + o.skinOut[i] * 0.42f * Scale; var way = o.skinAt[i] + (0.6f * o.skinOut[i] + 0.4f * to / far) * 0.95f * Scale; for (int k = 0; k < h.Count; k += 2) { if ((o.skinAt[k] - room).LengthSquared() < 0.1f * Scale * Scale) cost += 0.12f; if ((o.skinAt[k] - way).LengthSquared() < 0.12f * Scale * Scale) cost += 0.12f; } } /* not in an armpit: there must be room for a head before it */
            if (hold) cost += Belongs(o, b, f.Site) ? 0 : 0.5f; if (f.Site is not (Part.LegL or Part.LegR) && o.lying < 0.5f && (Belongs(o, b, Part.LegL) || Belongs(o, b, Part.LegR))) cost += 0.8f; if (i == keep) cost -= 0.15f; if (cost < least) { least = cost; best = i; }
            if (cost < price[Tries - 1]) { int k = Tries - 1; while (k > 0 && price[k - 1] > cost) { price[k] = price[k - 1]; top[k] = top[k - 1]; k--; } price[k] = cost; top[k] = i; }
        }
        if (!hold || Hide == null) return best;
        /* the teeth close: the few best places, each with the head tipped less or more, are tried on the skin; where both rows meet it and the snout stays out, it bites */
        if (snout == null) { var l = new System.Collections.Generic.List<int>(); for (int i = 0; i < hide.Count; i++) if ((kind[i] & (Skull | Extra)) == Skull) l.Add(i); int step = Math.Max(1, l.Count / 12); snout = new int[l.Count / step]; for (int i = 0; i < snout.Length; i++) snout[i] = l[i * step]; }
        var t = teeth[(int)Species]; var open = Quaternion.CreateFromAxisAngle(Vector3.UnitX, C.Machine ? 0 : 0.4f); var lower = Rig.At[Rig.Jaw] - Rig.At[Rig.Head] + Vector3.Transform(t.low, open); var mid = 0.5f * (t.up + lower); var gape = t.up - lower; float tip = MathF.Atan2(gape.Z, MathF.Max(0.02f, gape.Y)), good = 1e30f;
        for (int k = 0; k < Tries && top[k] >= 0; k++) for (int n = -2; n <= 2; n++)
            {
                int i = top[k]; var face = Vector3.Normalize(Vector3.Normalize(o.skinAt[i] - from) - 0.9f * o.skinOut[i]); float rise = Math.Clamp(MathF.Atan2(face.Y, MathF.Sqrt(face.X * face.X + face.Z * face.Z)) + 0.9f * tip + 0.3f * n, -1.1f, 0.8f); var q = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(face.X, face.Z)) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -rise); var head = o.skinAt[i] - Vector3.Transform(mid, q) * Scale;
                float du = o.Depth(head + Vector3.Transform(t.up, q) * Scale, out _) / unit, dl = o.Depth(head + Vector3.Transform(lower, q) * Scale, out _) / unit, deep = 0; foreach (int j in snout) { var v = hide.At[j] - Rig.At[Rig.Head]; if (hide.Bone[j] == Rig.Jaw) v = Rig.At[Rig.Jaw] - Rig.At[Rig.Head] + Vector3.Transform(hide.At[j] - Rig.At[Rig.Jaw], open); deep = MathF.Max(deep, o.Depth(head + Vector3.Transform(v, q) * Scale, out _) / unit); }
                float bad = MathF.Max(0, -du) + MathF.Max(0, -dl) + 2 * MathF.Max(0, deep - 0.03f) + 0.3f * price[k] + 0.05f * MathF.Abs(n); if (bad < good) { good = bad; best = i; trim = 0.3f * n; }
            }
        return best;
    }
    const int Tries = 10; int[] snout;
    bool raking;
    /// <summary>Where the claws come down: the skin nearest to a point before that shoulder, turned towards it.</summary>
    int Rake(Mover o, Rig.Limb l)
    {
        var from = ToWorld(Pose.P[l.Upper]); var to = from + Turned(new Vector3(l.Left ? -0.1f : 0.1f, 0.15f, 1)) * 1.2f * Scale; int best = 0; float least = 1e30f; for (int i = 0; i < o.hide.Count; i++) { if ((o.kind[i] & (Extra | Paw)) != 0) continue; var d = from - o.skinAt[i]; float face = Vector3.Dot(d / MathF.Max(1e-4f, d.Length()), o.skinOut[i]), cost = (o.skinAt[i] - to).Length() / Scale + 0.4f * d.Length() / Scale + ((o.kind[i] & Skull) != 0 ? 2.5f : 0) /* a head flies back from the fist */ + (face < 0.35f ? 3 : 0.8f * (1 - face)); if (cost < least) { least = cost; best = i; } } return best;
    }
    static bool Belongs(Mover o, int b, Part p) => p switch { Part.ArmL => o.Under(b, o.Rig.Limbs[2].Upper), Part.ArmR => o.Under(b, o.Rig.Limbs[3].Upper), Part.LegL => o.Under(b, o.Rig.Limbs[0].Upper), Part.LegR => o.Under(b, o.Rig.Limbs[1].Upper), Part.Tail => o.Rig.Tail.Length > 0 && o.Under(b, o.Rig.Tail[0]), Part.Head => o.Under(b, o.Rig.Neck1), _ => o.Under(b, o.Rig.Spine1) && !o.Under(b, o.Rig.Head) && !o.Under(b, o.Rig.Limbs[2].Upper) && !o.Under(b, o.Rig.Limbs[3].Upper) };
    /// <summary>A place for each hand: what the arm reaches of the other's skin, on its own side, and not where the teeth are.</summary>
    void Lay(Mover o, bool push = false)
    {
        for (int side = 2; side < 4; side++)
        {
            var l = Rig.Limbs[side]; var a = ToWorld(Pose.P[l.Upper]) + Turned(new Vector3(l.Left ? 0.25f : -0.25f, -0.1f, 0.3f)) * Scale; float least = 1e30f; int best = -1; for (int i = 0; i < o.hide.Count; i++)
            {
                int b = o.hide.Bone[i]; var d = a - o.skinAt[i]; float far = d.Length() + 1e-4f, face = Vector3.Dot(d / far, o.skinOut[i]); if (face < 0.35f || !push && (o.kind[i] & Skull) != 0 || (o.kind[i] & Extra) != 0) continue; float cost = far / Scale + 0.6f * (1 - face); if (!push) { float t = (o.skinAt[i] - bitAt).Length() / Scale; if (t < 0.4f) cost += 2 * (0.4f - t); } else if ((o.kind[i] & Chin) != 0) cost += 0.5f; if (cost < least) { least = cost; best = i; }
            }
            if (push && o.jaws >= 0 && Under(Hide.Bone[o.jaws], l.Upper)) best = -1; /* the arm in the jaws does not push */ if (l.Left) handL = best; else handR = best;
        }
    }
    Vector3 LimbTo(Mover o, int i, Rig.Limb l, ref Quaternion q)
    {
        var at = ToModel(o.skinAt[i]); var way = ToOwn(o.skinOut[i]); var palm = Grasp(l); var on = Vector3.Transform(Vector3.Normalize(palm), q); var axis = Vector3.Cross(on, -way); float s = axis.Length(), ang = MathF.Atan2(s, Vector3.Dot(on, -way)); if (s > 1e-4f) q = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(axis / s, 0.75f * ang) * q); return at - Vector3.Transform(palm, q);
    }
    Vector3 graspL, graspR;
    /// <summary>From the wrist to the tips of what holds: fingers or claws, as long as they are.</summary>
    Vector3 Grasp(Rig.Limb l)
    {
        ref var g = ref l.Left ? ref graspL : ref graspR; if (g != default) return g; var way = Vector3.Normalize(Palm(l) + new Vector3(0, -0.02f, 0)); float far = 0.05f; if (Hide != null) for (int i = 0; i < hide.Count; i++) if (Under(hide.Bone[i], l.End)) far = MathF.Max(far, Vector3.Dot(hide.At[i] - Rig.At[l.End], way)); return g = way * (far - 0.02f);
    }
    /// <summary>A hand on the skin of the other one, as far as the arm reaches. Without a grip: false.</summary>
    bool Clasp(Rig.Limb l, ref Vector3 fist)
    {
        /* each hand goes to its hold and leaves it by itself, gently: the last hold is kept while it leaves */
        var clear = l.Left ? spareL : spareR; float k = l.Left ? holdOnL : holdOnR; int i = l.Left ? lastL : lastR; var o = lastOn; if (o == null || i < 0 || k < 0.005f || o.hide == null || o.skinAt == null) { fist += clear; return clear.LengthSquared() > 1e-5f; } o.Feel(); var q = Pose.Q[l.End]; var to = LimbTo(o, i, l, ref q); var a = Pose.P[l.Upper]; var d = to - a; float far = d.Length(), near = Num.Smooth(1.5f, 1.12f, far / l.Length); if (far < 1e-3f) return false;
        fist = Vector3.Lerp(fist, a + d * MathF.Min(1, 0.98f * l.Length / far), k * near) + clear; wrist = Quaternion.Slerp(Pose.Q[l.End], q, k * near); return true;
    }
    Quaternion headWas = Quaternion.Identity, neck1Was = Quaternion.Identity, neck2Was = Quaternion.Identity; bool lateL, lateR; readonly Quaternion[] armWas = { Quaternion.Identity, Quaternion.Identity, Quaternion.Identity, Quaternion.Identity };
    /// <summary>An arm that holds turns no faster than 9 degrees in a 60th of a second: where its hold passes the shoulder the elbow would flip over.</summary>
    void Gently(Rig.Limb l, float dt)
    {
        int at = l.Left ? 0 : 2; float most = 0.157f * 60 * dt; bool late = false; Quaternion To(Quaternion a, Quaternion b) { float ang = 2 * MathF.Acos(MathF.Min(1, MathF.Abs(Quaternion.Dot(a, b)))); if (ang <= most) return b; late = true; return Quaternion.Slerp(a, b, most / ang); }
        Pose.Turn[l.Upper] = To(armWas[at], Pose.Turn[l.Upper]); Pose.Turn[l.Lower] = To(armWas[at + 1], Pose.Turn[l.Lower]); if (l.Left) lateL = late; else lateR = late; /* still behind when the hold is over: it goes on gently until it has caught up */ Pose.Bone(l.Upper); Pose.Bone(l.Lower); Pose.Bone(l.End);
    }
    Quaternion wrist; float holdOnL, holdOnR; int lastL = -1, lastR = -1; Mover lastOn;
    void Holds(float dt)
    {
        var o = handsOn > 0.01f && prey != null ? prey : biter; bool on = o != null && (gripped || biter != null); if (on && o != lastOn && MathF.Max(holdOnL, holdOnR) < 0.05f) { lastOn = o; lastL = lastR = -1; } bool same = on && o == lastOn; float rise = raking ? 34 : 9 * MathF.Max(0.5f, soft) + 2, fall = raking ? 10 : 8;
        void One(int hand, ref int last, ref float k) { bool want = same && hand >= 0; if (want && hand != last && k < 0.1f) last = hand; want &= hand == last; k = Num.Damp(k, want ? 1 : 0, want ? rise : fall, dt); if (raking && Punches) k = MathF.Min(k, Lands); } One(handL, ref lastL, ref holdOnL); One(handR, ref lastR, ref holdOnR); if (!on && holdOnL < 0.005f && holdOnR < 0.005f) lastOn = null;
    }
    /// <summary>One on four legs gets up to use its hands: the biter both, the bitten one that is nearer.</summary>
    void HandsUp()
    {
        if (jawsOn > 0.01f) act.Jaw = MathF.Max(0.05f, act.Jaw - nip * jawsOn);
        if (!four) return; if (handsOn > 0.01f) { act.FreeLeft = MathF.Max(act.FreeLeft, handL < 0 ? 0 : handsOn); act.FreeRight = MathF.Max(act.FreeRight, handR < 0 ? 0 : handsOn); act.Rear += (Species == Species.Gormaul ? 0.3f : 0.38f) * handsOn; }
        else if (pushOn > 0.01f) { if (dodgeSide < 0 && handL >= 0) act.FreeLeft = MathF.Max(act.FreeLeft, pushOn); else if (dodgeSide > 0 && handR >= 0) act.FreeRight = MathF.Max(act.FreeRight, pushOn); act.Rear += 0.12f * pushOn; }
    }
    /// <summary>The front teeth of both rows, seen from the head and from the jaw (from the models).</summary>
    static readonly (Vector3 up, Vector3 low)[] teeth = { (new(0, -0.14f, 0.88f), new(0, -0.02f, 0.53f)), (new(0, 0.18f, 0.25f), new(0, -0.22f, 0.39f)), (new(0, -0.16f, 0.38f), new(0, -0.02f, 0.27f)), (new(0, -0.19f, 0.74f), new(0, -0.08f, 0.46f)) };
    void Teeth(out Vector3 up, out Vector3 low) { var t = teeth[(int)Species]; Pose.Bone(Rig.Jaw); up = Pose.P[Rig.Head] + Vector3.Transform(t.up, Pose.Q[Rig.Head]); low = Pose.P[Rig.Jaw] + Vector3.Transform(t.low, Pose.Q[Rig.Jaw]); }
    void Along(Vector3 want) { var f = Vector3.Transform(Vector3.UnitZ, Pose.Q[Rig.Head]); var axis = Vector3.Cross(f, want); float s = axis.Length(); if (s < 1e-5f) return; Turn(Rig.Head, Quaternion.CreateFromAxisAngle(axis / s, MathF.Atan2(s, Vector3.Dot(f, want)))); Pose.Bone(Rig.Head); }
    /// <summary>The head turns into the skin, then neck and trunk bring the mouth onto the place.</summary>
    void Bite(float r, float dt)
    {
        float k = jawsOn; if (k < 0.01f) return; var at = ToModel(bitAt); var way = ToOwn(bitWay); var from = Pose.P[Rig.Neck1]; var to = Vector3.Normalize(at - from); var face = Vector3.Normalize(to - 0.9f * way);
        Teeth(out var up, out var low); var gape = Vector3.Transform(up - low, Quaternion.Conjugate(Pose.Q[Rig.Head])); float tip = MathF.Atan2(gape.Z, MathF.Max(0.02f, gape.Y)); /* the open mouth looks down when the head looks ahead: it tips its head back until both rows meet the skin */
        float turn = MathF.Atan2(face.X, face.Z), rise = Math.Clamp(MathF.Atan2(face.Y, MathF.Sqrt(face.X * face.X + face.Z * face.Z)) + 0.9f * tip + trim, -1.1f, 0.8f), flat = MathF.Cos(rise); var want = new Vector3(MathF.Sin(turn) * flat, MathF.Sin(rise), MathF.Cos(turn) * flat); var goal = at + ToOwn(off);
        want = Vector3.Normalize(Vector3.Lerp(Vector3.Transform(Vector3.UnitZ, Pose.Q[Rig.Head]), want, k)); { Teeth(out up, out low); goal = Vector3.Lerp(0.5f * (up + low), goal, k); }
        for (int n = 0; n < 5; n++) for (int i = 0; i < 5; i++)
            {
                int b = i switch { 0 => Rig.Neck2, 1 => Rig.Neck1, 2 => Rig.Chest, 3 => Rig.Spine2, _ => Rig.Spine1 }; Along(want); Teeth(out up, out low); Vector3 a = 0.5f * (up + low) - Pose.P[b], c = goal - Pose.P[b]; var axis = Vector3.Cross(a, c); float s = axis.Length(); if (s < 1e-5f) continue; Turn(b, Quaternion.CreateFromAxisAngle(axis / s, MathF.Min(MathF.Atan2(s, Vector3.Dot(a, c)), i < 2 ? 0.35f : 0.16f))); Neck(b);
            }
        /* a small one shakes so fast that skull and neck cannot keep still in the skin: they give a little */
        bool calm = latched && tugT > 0.12f; float most = (r < 5 ? 0.17f : 0.2f) * 60 * dt; void Slowly(int b, ref Quaternion was) { var now = Pose.Turn[b]; float ang = 2 * MathF.Acos(MathF.Min(1, MathF.Abs(Quaternion.Dot(was, now)))); if (calm && ang > most) Pose.Turn[b] = Quaternion.Slerp(was, now, most / ang); was = Pose.Turn[b]; }
        if (Plays || Fists) { Slowly(Rig.Neck1, ref neck1Was); Slowly(Rig.Neck2, ref neck2Was); Pose.Solve(Rig.Neck1); } Along(want); Slowly(Rig.Head, ref headWas); Pose.Solve(Rig.Head);
    }
    /// <summary>After the pose: what neck and trunk could not reach the body makes good, and it backs out of the other one. Both a little every picture, so that it settles instead of jumping.</summary>
    void Settle(float r, float dt)
    {
        Holds(dt); { bool pulls = gripped && latched || biter != null; if (pulls && brace < 0.05f) braceWay = 1; brace = Num.Damp(brace, pulls ? 1 : 0, pulls ? 9 : 3, dt); }
        if (raking) { Raked(r, dt); return; } bool on = gripped && prey != null && jaws >= 0; jawsOn = Num.Damp(jawsOn, on ? 1 : 0, on ? 16 : 7, dt); handsOn = Num.Damp(handsOn, on && latched ? 1 : 0, on ? 11 : 6, dt); tugT += dt;
        if (on)
        {
            if (Feel() && prey.Feel())
            {
                float most = -9, ease = 1 - MathF.Exp(-20 * dt); Vector3 lead = bitWay; for (int i = 0; i < hide.Count; i++) if ((kind[i] & (Skull | Extra)) == Skull) { float d = prey.Depth(skinAt[i], out int j) / r; if (d > most) { most = d; if (d > 0) lead = Vector3.Normalize(prey.skinOut[j] + 0.5f * bitWay); } }
                Teeth(out var u, out var l); float du = prey.Depth(ToWorld(u), out _) / r, dl = prey.Depth(ToWorld(l), out _) / r; lips = most; off += lead * Math.Clamp(most - 0.03f, -0.1f, 0.3f) * ease; nip = Math.Clamp(nip + Math.Clamp(-0.5f * (du + dl), -0.1f, 0.1f) * 2 * ease, -0.25f, 0.3f); /* nothing between the teeth: they close further */ /* lips on the skin, teeth in it */ if (most < 0) off *= 1 - 0.3f * ease; float n = off.Length(); if (n > 0.4f) off *= 0.4f / n; trim = Math.Clamp(trim + Math.Clamp(du - dl, -0.2f, 0.2f) * 0.8f * ease, -0.9f, 0.9f);
            }
            Wring(r, dt); if (latched && !laid && (tugT > 0.05f && missed.LengthSquared() < 0.03f * r * r || tugT > 0.3f)) { laid = true; Lay(prey); } /* the hands follow when the body has come up */ Teeth(out var up, out var low); var miss = missed = bitAt + off * r - ToWorld(0.5f * (up + low)); float ex = miss.X, ez = miss.Z, deep = 0; Vector3 outWay = default; if (Feel() && prey.Feel()) for (int i = 0; i < hide.Count; i += 2) { if ((kind[i] & (Skull | ArmL | ArmR)) != 0) continue; float d = prey.Depth(skinAt[i], out int j, true); if (d > deep) { deep = d; outWay = prey.skinOut[j]; } }
            if (latched) { var apart = ToWorld(Pose.P[Rig.Chest]) - prey.ToWorld(prey.Pose.P[prey.Rig.Chest]); apart.Y = 0; float l = apart.Length(), wide = 2.4f * 0.5f * (r + prey.Scale) - l; wide *= (1 - Num.Smooth(0.04f, 0.14f, miss.Length() / r)) * (1 - Num.Smooth(1.02f, 1.12f, prey.Scale / r)); /* as long as its teeth stay where they are */ if (l > 1e-3f && wide > 0) { ex += apart.X / l * 1f * wide; ez += apart.Z / l * 1f * wide; } } /* it holds the other one at the length of its neck, not breast to breast */
            pressed = deep / r; if (deep > 0.02f * r) { var away = Root - prey.Root; away.Y = 0; float l = away.Length(); if (l > 1e-3f) away /= l; ex += away.X * 2 * deep; ez += away.Z * 2 * deep; } if (prey.headIn > 0.01f) { var beside = prey.Turned(new Vector3(-prey.dodgeSide, 0, 0)); ex += beside.X * 1.6f * prey.headIn * r; ez += beside.Z * 1.6f * prey.headIn * r; } /* room for its head on the other side */ float k = 1 - MathF.Exp(-14 * dt); grabY = Math.Clamp(grabY + 0.7f * k * miss.Y / r, -0.1f, 0.12f); grabX = Math.Clamp(grabX + k * ex / r, -2, 2); grabZ = Math.Clamp(grabZ + k * ez / r, -2, 2);
        }
        else { if (latched && jawsOn > 0.9f) { lean.V -= 1.4f * soft; neckX.V -= 2.4f * soft; } off = default; trim = nip = 0; grabY *= MathF.Exp(-4 * dt); tugX.Step(0, 12, 0.6f, dt); tugY.Step(0, 12, 0.6f, dt); tugZ.Step(0, 12, 0.6f, dt); float home = MathF.Exp(-3.2f * dt); if (biter == null) { grabX *= home; grabZ *= home; } if (jawsOn < 0.01f) { jaws = -1; latched = false; if (handsOn < 0.01f) { prey = null; if (biter == null) handL = handR = -1; } } }
        Clear(prey != null && on ? prey : biter, dt); gripped = false;
    }
    /// <summary>0..1: how near a fist is to its blow: it lands in the step in which the rules strike, not before.</summary>
    float Lands => mine is { Attack: Attack.Blow, Phase: Phase.Reach } ? Num.Smooth(mine.Wind, mine.Contact, mine.T + 0.5f / 60) : 1;
    /// <summary>The claw blow: hand to the skin, the body after it as far as the arm is short; then it lets go and the clip rakes on.</summary>
    void Raked(float r, float dt)
    {
        bool on = gripped; handsOn = Num.Damp(handsOn, on ? 1 : 0, on ? 34 : 13, dt); var l = Rig.Limbs[strikeSide > 0 ? 2 : 3]; int i = l.Left ? handL : handR;
        if (on && i >= 0 && prey.Feel()) { var d = prey.skinAt[i] - ToWorld(Pose.P[l.Upper]); float flat = MathF.Sqrt(d.X * d.X + d.Z * d.Z) + 1e-4f, reach = 0.8f * (l.Length + Grasp(l).Length()) * r, need = flat - MathF.Sqrt(MathF.Max(0.04f * r * r, reach * reach - d.Y * d.Y)), k = 1 - MathF.Exp(-34 * dt); float go = Math.Clamp(need, -0.5f * r, 0.6f * r) * k / r, deep = 0; if (Punches && go > 0) go *= Num.Smooth(0.55f, 1, Lands); /* the rules bring it nearer by themselves */
            float skull = 0; if (Feel()) for (int j = 0; j < hide.Count; j += 2) if ((kind[j] & (ArmL | ArmR | Extra)) == 0) { float into = prey.Depth(skinAt[j], out _); if ((kind[j] & Nape) != 0) skull = MathF.Max(skull, into); else deep = MathF.Max(deep, into); } /* the neck turns past it, only the trunk makes the body give way */ if (Punches && Feel()) for (int j = 0; j < prey.hide.Count; j += 2) if ((prey.kind[j] & (Skull | Extra)) == Skull) deep = MathF.Max(deep, Depth(prey.skinAt[j], out _)); /* nor does the other one's head go into its breast */ if (skull > 0.02f * r) { if (dodge < 0.05f) dodgeSide = -strikeSide /* away from the arm that strikes */; dodge = MathF.Min(1.2f, dodge + 20 * MathF.Min(0.4f, 0.08f + skull / r) * dt); } if (skull > 0.2f * r) deep = MathF.Max(deep, skull - 0.17f * r); /* the claws reach it, the skull does not go through it */ if (deep > 0.03f * r) go = -MathF.Min(0.6f * deep / r, Punches && r < 5 ? 0.22f : 0.12f); else if (deep > 0) go = MathF.Min(go, 0);
            grabX = Math.Clamp(grabX + d.X / flat * go, -1.0f, 1.0f); grabZ = Math.Clamp(grabZ + d.Z / flat * go, -1.0f, 1.0f); }
        else { float home = MathF.Exp(-4 * dt); grabX *= home; grabZ *= home; if (handsOn < 0.01f) { raking = false; handL = handR = -1; prey = null; } } gripped = false;
    }
    /// <summary>Forearms and hands move out of the other one, each by itself.</summary>
    void Clear(Mover o, float dt)
    {
        float k = 1 - MathF.Exp(-16 * dt); if (o == null || !Feel() || !o.Feel()) { spareL *= 1 - k; spareR *= 1 - k; return; }
        for (int side = 2; side < 4; side++) { var l = Rig.Limbs[side]; float deep = 0; Vector3 way = default; for (int i = 0; i < hide.Count; i++) if ((kind[i] & (l.Left ? ArmL : ArmR)) != 0) { float d = o.Depth(skinAt[i], out int j); if (d > deep) { deep = d; way = o.skinOut[j]; } } var add = ToOwn(way) * (MathF.Max(0, deep - 0.02f * Scale) / Scale); ref var sp = ref l.Left ? ref spareL : ref spareR; sp = sp * (deep > 0 ? 1 : MathF.Exp(-1.2f * dt)) + add * k; float n = sp.Length(); if (n > 0.6f) sp *= 0.6f / n; if (n > 0.4f) { if (l.Left) handL = -1; else handR = -1; } /* the way to its hold leads through the other one: it lets go */ }
    }

    /// <summary>It hauls and wrings: the pull it puts on the place between its teeth, with weight and a delay.</summary>
    void Wring(float r, float dt)
    {
        float u = mine?.PhaseU ?? 0, tear = Tuning.TearAt, on = latched ? 1 : 0, haul = MathF.Sin(MathF.Min(1, u / tear) * 3 * Num.Tau) * (0.4f + 0.6f * u / tear), wring = MathF.Sin(u * 5 * Num.Tau) * (0.5f + 0.5f * u), s = MathF.Sin(Yaw), c = MathF.Cos(Yaw), back = 0.13f * MathF.Max(0, haul) * on, side = 0.12f * wring * on, rate = 17 * MathF.Max(0.35f, soft);
        tugX.Step(-s * back + c * side, rate, 0.45f, dt); tugY.Step(0.05f * MathF.Max(0, haul) * on, rate, 0.45f, dt); tugZ.Step(-c * back - s * side, rate, 0.45f, dt);
    }

    // ---------------------------------------------------------------- who is bitten
    /// <summary>Before Update, the one that is bitten.</summary>
    public void Bitten(Mover by, Fighter f, Fighter a)
    {
        Swallowed(by, a);
        bool on = by != null && f != null && by.latched && by.prey == this && a != null && a.Phase == Phase.Hold && !a.Torn; if (on && biter != by) { biter = by; heldT = 0; handL = handR = -1; laid = false; } else if (!on) { if (biter != null) { biter = null; lean.V -= 1.8f * soft; neckX.V -= 3 * soft; squash.V -= 1.2f * soft; } /* let go: what it pulled against is gone */ }
    }
    /// <summary>The bitten side goes with the tug, hips a little, the spine more; the head keeps out of the biter, and the arms push it away, now harder, now weaker.</summary>
    void Give(float dt)
    {
        if (MathF.Abs(grabY) > 0.001f) { Pose.Hips.Y += grabY; Pose.Solve(); }
        pushOn = Num.Damp(pushOn, biter != null && lying < 0.3f ? 1 : 0, biter != null ? 14 : 6, dt); if (biter == null) { headIn = 0; if (!(raking && gripped)) dodge = MathF.Max(0, dodge - 1.6f * dt * (0.5f + soft)); if (pushOn < 0.01f && handsOn < 0.01f && !raking) handL = handR = -1; }
        else
        {
            heldT += dt; if (!laid && heldT > 0.12f && biter.Feel() && Hide != null) { laid = true; Lay(biter, true); } var pull = ToOwn(biter.Tug) / Scale; float l = pull.Length(); if (l > 0.35f) pull *= 0.35f / l; int i = biter.jaws; if (i >= 0 && Hide != null)
            {
                Pose.Hips += new Vector3(0.35f * pull.X, MathF.Min(0, 0.35f * pull.Y), 0.35f * pull.Z); Pose.Solve(); int b = hide.Bone[i]; SkinPoint(i, out var now, out _); var goal = ToModel(now) + 0.65f * pull;
                for (int k = 0; k < 5; k++) { int j = k switch { 0 => Rig.Spine1, 1 => Rig.Spine2, 2 => Rig.Chest, 3 => Rig.Neck1, _ => Rig.Neck2 }; if (!Under(b, j)) break; SkinPoint(i, out now, out _); Vector3 a = ToModel(now) - Pose.P[j], c = goal - Pose.P[j]; var axis = Vector3.Cross(a, c); float s = axis.Length(); if (s < 1e-4f) continue; Turn(j, Quaternion.CreateFromAxisAngle(axis / s, MathF.Min(0.3f, 0.6f * MathF.Atan2(s, Vector3.Dot(a, c))))); Pose.Solve(); }
            }
            {   /* it arches away from the one that holds it, back first, the head thrown over: two dark bodies are two again, with light between them */
                var from = ToModel(biter.Root); from.Y = 0; float l1 = from.Length(); if (l1 > 1e-3f) { var axis = Vector3.Cross(Vector3.UnitY, -from / l1); float arch = pushOn * (1 - Num.Smooth(1.02f, 1.12f, Scale / MathF.Max(1e-3f, biter.Scale))) /* a small one does not bend a bigger one back */ * (1 + 0.03f * MathF.Sin(time * 5.2f * MathF.Max(0.3f, soft))); for (int k = 0; k < 6; k++) { var (j, much) = k switch { 0 => (Rig.Spine1, 0.045f), 1 => (Rig.Spine2, 0.045f), 2 => (Rig.Chest, 0.037f), 3 => (Rig.Neck1, 0.400f), 4 => (Rig.Neck2, 0.460f), _ => (Rig.Head, 0.460f) }; Turn(j, Quaternion.CreateFromAxisAngle(axis, much * arch)); Pose.Solve(j); } }
            }
            if (biter.Feel() && Hide != null) { float deep = 0; for (int k = 0; k < hide.Count; k += 2) if ((kind[k] & Nape) != 0) { SkinPoint(k, out var p, out _); deep = MathF.Max(deep, biter.Depth(p, out _)); } headIn = deep / Scale; if (dodge < 0.05f) { float x = i >= 0 && MathF.Abs(hide.At[i].X) > 0.08f ? hide.At[i].X : ToModel(biter.MouthAt).X; dodgeSide = x > 0 ? -1 : 1; } dodge = deep > 0.02f * Scale ? MathF.Min(2.1f, dodge + 24 * MathF.Min(0.4f, 0.08f + deep / Scale) * dt) : dodge * MathF.Exp(-0.25f * dt); }
        }
        if (dodge > 0.01f) { var up = Vector3.UnitY; for (int k = 0; k < 4; k++) { int j = k switch { 0 => Rig.Chest, 1 => Rig.Neck1, 2 => Rig.Neck2, _ => Rig.Head }; Turn(j, Quaternion.CreateFromAxisAngle(up, dodgeSide * dodge * (k == 0 ? 0.2f : k == 3 ? 0.2f : 0.3f))); Pose.Solve(j); } }
    }
}
