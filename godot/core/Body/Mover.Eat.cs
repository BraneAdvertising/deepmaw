using System;
using System.Numerics;
using Deepmaw.Core.Combat;

namespace Deepmaw.Core.Body;

/// <summary>Something on its way from the ground into the mouth. The rules are done with it already; whoever drew it draws it here until it is gone.</summary>
public struct Morsel
{
    public int Food; public byte Kind; public float Size, Yaw, Share /* its size in radii of the eater */;
    /// <summary>Where it stood; where its middle is now, how it is turned, and how much of it is left (1 to 0).</summary>
    public Vector3 From, At; public Quaternion Turn; public float Left; /* drawn so many times as large as it is, while it is held: at its true size nobody saw what it was */ public float Big;
    internal float T, Since; internal int Side, No; internal bool Both, Rush, Waits, Joined; internal int Bites; internal Vector3 Hold;
}

/// <summary>How each species eats (web: js/eatfx.js, js/melee_eat.js). DEEPMAW lashes its tongue out, snaps and throws its head back; FERROX hands it into the grinder; GORMAUL picks it up, bites it in two and chews; SKRITCH gnaws it small between its paws, or in its jaws while it runs. And the ends the rules give a beaten one (Combat/Finishers.cs).</summary>
public sealed partial class Mover
{
    const int MostMorsels = 6; readonly Morsel[] morsels = new Morsel[MostMorsels]; int meals = -1, tongue = -2, thumbL, thumbR, palmL, palmR; float eat, handLift, handTurn; Vector3 washes; Vector3 handTo; float tongueRest;
    /// <summary>How many things are on their way into the mouth (after Update).</summary>
    public int Morsels { get; private set; }
    public ref readonly Morsel Prey(int i) => ref morsels[i];
    /// <summary>How many times longer than at rest the tongue is: for the scale of its first bone.</summary>
    public float Lick { get; private set; } = 1;
    /// <summary>0..1: how hard the grinder works.</summary>
    public float Grinding { get; private set; }
    /// <summary>Counts every bite that goes through something small: where, how large it was, what it was.</summary>
    /// <summary>For measuring: bites begun, and those given up before the jaws had closed.</summary>
    public int Begun, CutOff;
    public int Chews { get; private set; } public Vector3 ChewAt { get; private set; } public float ChewSize { get; private set; } public byte ChewKind { get; private set; }

    float LongOf => Species switch { Species.Ferrox => 1.45f, Species.Gormaul => 1.8f, Species.Skritch => 1.5f, _ => 0.95f };
    /// <summary>From when on the hands (tongue, jaws) have it, and when it is at the mouth.</summary>
    (float has, float there) When => Species switch { Species.Ferrox => (0.24f, 0.56f), Species.Gormaul => (0.26f, 0.6f), Species.Skritch => (0.14f, 0.36f), _ => (0.15f, 0.36f) };

    float nipT = 9, nipSlow = 1, nipSide, nipLow; Vector3 nipAt; const float NipShut = 0.12f, NipLong = 0.72f;
    /// <summary>The side of the head on which the lens has a clear view, 1 its left, -1 its right (KaijuView sets it from the camera): there it shows what it has in its jaws, or its own back would hide every meal. Only the picture.</summary>
    public float Free = 1; public bool Dining => Morsels > 0 || nipT < NipLong;
    /// <summary>A bite out of something too large for one mouthful (rules: EventKind.Nibble): it goes down on it, the teeth meet, it hauls and shakes, and the head comes up with what it has. Returns the seconds until the teeth meet.</summary>
    public float Snap(Vector3 at) { if (nipT < 0.5f) return 0; nipT = 0; cutover = true; nipAt = at; nipSide = -nipSide >= 0 ? 1 : -1; return NipShut / MathF.Max(0.2f, nipSlow); }
    void Nip(bool busy, float slow, float dt)
    {
        nipSlow = slow; if (nipT >= NipLong) return; nipT += dt * slow; if (busy) { nipT = 9; cutover = true; return; } var to = ToModel(nipAt); float t = nipT, aside = Math.Clamp(MathF.Atan2(to.X, MathF.Max(0.4f, to.Z)), -0.6f, 0.6f), low = Num.Clamp01((1.9f - to.Y) / 1.6f) * (1 - Swim), down = Num.Smooth(0, 0.10f, t) * (1 - Num.Smooth(NipShut + 0.02f, 0.27f, t)), gape = Num.Smooth(0, 0.07f, t) * (1 - Num.Smooth(0.09f, NipShut, t)), haul = Num.Smooth(NipShut, 0.26f, t) * (1 - Num.Smooth(0.5f, 0.62f, t)), up = Bell(0.5f, NipLong, t), shake = haul * MathF.Sin((t - NipShut) * 34) * nipSide;
        act.Bow += 0.42f * down * low - 0.30f * haul - 0.12f * up; act.Crouch += 0.16f * down * low; act.NeckX += 0.45f * down * low - 0.42f * haul - 0.42f * up; act.NeckY += 0.8f * aside * down + 0.62f * Free * haul + 0.26f * shake; if (t > 0.6f && t - dt * slow <= 0.6f) swallow = 0; /* the gulp goes down the throat */ act.Twist += 0.12f * shake; act.Side += 0.06f * shake; act.Jaw += 1.05f * gape + 0.1f * haul + 0.45f * Bell(0.56f, 0.78f, t); act.Forward += 0.16f * down - 0.12f * haul; act.ArmsUp += 0.25f * haul; act.Tail -= 0.05f * shake;
    }
    void Feed(Monster m, Fighter f, float r, float slow, float dt)
    {
        if (Ruled) { Fed(m, f, r, slow, dt); return; } Span<float> had = stackalloc float[Shares], now = stackalloc float[Shares]; Wishes(had, false); for (int i = Acts1; i < Shares; i++) had[i] = 0; int lead = leadNo; Fed(m, f, r, slow, dt); { int n = Lead(); leadNo = n < 0 ? -1 : morsels[n].No; }
        /* another meal has the head from here on, or one was broken off: from the pose it is in, not from the start */
        Wishes(now, false); for (int i = 0; i < Shares; i++) now[i] -= had[i]; if (fresh) { offT = 9; Array.Clear(late); } else if (lead != leadNo || cutover) { for (int i = 0; i < Shares; i++) late[i] = fedWas[i] - now[i]; offT = 0; }
        cutover = false; offT += dt * slow / 0.42f; float k = 1 - Num.Smooth(0, 1, offT); for (int i = 0; i < Shares; i++) { fedWas[i] = now[i] += k * late[i]; now[i] += had[i]; } Wishes(now, true);
    }
    const int Acts1 = 16, Shares = 29; readonly float[] late = new float[Shares], fedWas = new float[Shares]; float offT = 9; int leadNo = -1, mealNo; bool cutover;
    /// <summary>Everything a meal asks of the body, as numbers in a row: read, or written back.</summary>
    void Wishes(Span<float> a, bool write)
    {
        int i = 0; void V(Span<float> a, ref float x) { if (write) x = a[i]; else a[i] = x; i++; }
        V(a, ref act.Crouch); V(a, ref act.Forward); V(a, ref act.Rear); V(a, ref act.Bow); V(a, ref act.Twist); V(a, ref act.Side); V(a, ref act.NeckX); V(a, ref act.NeckY); V(a, ref act.Jaw); V(a, ref act.Tail); V(a, ref act.ArmsUp); V(a, ref act.Shake); V(a, ref act.HandLeft); V(a, ref act.HandRight); V(a, ref act.FreeLeft); V(a, ref act.FreeRight);
        V(a, ref handLift); V(a, ref handTurn); V(a, ref lifted.X); V(a, ref lifted.Y); V(a, ref lifted.Z); V(a, ref sat); V(a, ref lash); V(a, ref handTo.X); V(a, ref handTo.Y); V(a, ref handTo.Z); V(a, ref lashTo.X); V(a, ref lashTo.Y); V(a, ref lashTo.Z);
        if (write) { act.HandLeft = Num.Clamp01(act.HandLeft); act.HandRight = Num.Clamp01(act.HandRight); act.FreeLeft = Num.Clamp01(act.FreeLeft); act.FreeRight = Num.Clamp01(act.FreeRight); sat = Num.Clamp01(sat); lash = Num.Clamp01(lash); }
    }
    // ---- one after the other: the first bite runs on, what comes meanwhile is snapped up from the pose the head is in, several small ones at once; a bigger one takes over when the jaws have closed; swallowed once, at the end
    float snapT = 9, pile, heldFor; int snapMany; Vector3 snapAt; const float SnapShut = 0.21f, SnapLong = 0.42f;
    /// <summary>When the jaws have closed on the first one, and from where on it waits with the gulp while there is more.</summary>
    (float shut, float gulp) Ends1 => Species switch { Species.Ferrox => (0.66f, 0.98f), Species.Gormaul => (1.04f, 1.33f), Species.Skritch => (0.44f, 1.02f), _ => (0.42f, 0.55f) };
    void Off(int i) { morsels[i] = morsels[--Morsels]; morsels[Morsels] = default; }
    void Leads(int i) { ref var o = ref morsels[i]; o.Waits = false; o.T = 0; heldFor = 0; Begun++; }
    /// <summary>The clocks of all that are on their way, who begins and who joins.</summary>
    void Course(Monster m, Fighter f, float r, float slow, bool busy, float dt)
    {
        float whole = LongOf; var (shut, gulp) = Ends1; int n = Lead(); bool more = snapT < SnapLong; for (int i = 0; i < Morsels; i++) more |= morsels[i].Waits;
        if (busy && snapT < SnapLong) { if (snapT < SnapShut) CutOff++; snapT = 9; cutover = true; } if (snapT < SnapLong) { snapT += dt * slow; if (snapT >= SnapLong && n < 0 && pile > 0) { Gulped(pile, (byte)FoodKind.Person); pile = 0; } }
        for (int i = Morsels - 1; i >= 0; i--)
        {
            ref var o = ref morsels[i]; float step = dt * slow; if (o.Waits) { o.Since += step; if (busy || o.Since > 0.75f || Vector3.Distance(o.From, MouthAt) > 3 * r) Off(i); continue; }
            if (o.Joined) { o.T += step * (busy ? 2.6f : 1); if (o.T >= SnapLong) Off(i); continue; }
            if (busy && !o.Rush) { o.Rush = true; if (o.T < shut) CutOff++; } if (o.Rush) step *= 2.6f; else if (more && o.T <= gulp && o.T + step > gulp && heldFor < 2.5f) { heldFor += step; step = gulp - o.T; } o.T += step; if (o.T >= whole) Off(i);
        }
        if (m.Meals != meals)
        {
            meals = m.Meals; ref readonly var a = ref m.Ate; float q = a.Size / r; if (!busy && q is >= 0.06f and <= 1.3f)
            {
                int at = Morsels; if (at == MostMorsels) { at = -1; for (int i = 0; i < Morsels; i++) if (morsels[i].Waits && morsels[i].Share < q && (at < 0 || morsels[i].Share < morsels[at].Share)) at = i; } else Morsels++;
                if (at >= 0)
                {
                    var p = ToModel(new(a.X, a.Y, a.Z)); float side = MathF.Abs(p.X) < 0.5f ? Free : p.X; /* what lies before it is taken with the hand one can see */ if (f != null && !f.Parts.ArmLeft(side > 0)) side = -side; var from = new Vector3(a.X, a.Y + 0.6f * a.Size, a.Z);
                    morsels[at] = new Morsel { Food = a.Food, Kind = a.Kind, Size = a.Size, Yaw = a.Yaw, Share = q, From = from, Left = 1, Big = 1, Side = side > 0 ? 1 : -1, Both = q > 0.45f || Species == Species.Skritch, Turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, a.Yaw), At = from, No = ++mealNo, Waits = true };
                }
            }
        }
        int big = -1; for (int i = 0; i < Morsels; i++) if (morsels[i].Waits && (big < 0 || morsels[i].Share > morsels[big].Share)) big = i; if (big < 0 || busy) return;
        n = Lead(); if (n < 0 && snapT >= SnapLong) { Leads(big); return; }   /* a moment of its own */
        if (snapT < 0.05f) { Join(snapT); return; } if (snapT < SnapLong - 0.04f || n >= 0 && morsels[n].T < shut && !morsels[n].Rush) return; float share = morsels[big].Share, first = n < 0 ? 0 : morsels[n].Share;
        if (n >= 0 && (share > MathF.Max(0.2f, 1.6f * first) || share > 0.5f)) { morsels[n].Rush = true; Leads(big); return; }   /* a car is not left out for the crumb before it: at R 8 no big meal was seen in a street full of people */
        if (n >= 0 && morsels[n].T > gulp + 0.001f) return;   /* it swallows just now */ snapT = 0; snapMany = 0; snapAt = default; Begun++; Join(0);
    }
    /// <summary>The body the rules measure by (Outline.cs: it breaks houses) eats as it always did, or every match would go another way (godot/test/same).</summary>
    bool Ruled => Bare || !Looms;
    void OneByOne(Monster m, Fighter f, float r, float slow, bool busy, float dt)
    {
        float whole = LongOf; for (int i = Morsels - 1; i >= 0; i--) { ref var o = ref morsels[i]; o.Rush |= busy; o.T += dt * slow * (o.Rush ? 2.6f : 1); if (o.T >= whole) Off(i); } if (m.Meals == meals) return;
        meals = m.Meals; ref readonly var a = ref m.Ate; float q = a.Size / r; int last = Lead(); if (busy || q is < 0.06f or > 1.3f || Morsels >= 3 || last >= 0 && morsels[last].T <= 0.45f * whole && q <= 1.6f * morsels[last].Share) return;
        for (int i = 0; i < Morsels; i++) morsels[i].Rush = true; var p = ToModel(new(a.X, a.Y, a.Z)); float side = MathF.Abs(p.X) < 0.5f ? Free : p.X; if (f != null && !f.Parts.ArmLeft(side > 0)) side = -side; var from = new Vector3(a.X, a.Y + 0.6f * a.Size, a.Z);
        morsels[Morsels++] = new Morsel { Food = a.Food, Kind = a.Kind, Size = a.Size, Yaw = a.Yaw, Share = q, From = from, Left = 1, Side = side > 0 ? 1 : -1, Both = q > 0.45f || Species == Species.Skritch, Turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, a.Yaw), At = from };
    }
    void Join(float t) { Vector3 sum = snapAt * snapMany; for (int i = 0; i < Morsels; i++) { ref var o = ref morsels[i]; if (!o.Waits) continue; o.Waits = false; o.Joined = true; o.T = t; sum += o.From; snapMany++; pile = MathF.Min(0.5f, MathF.Max(pile, o.Share) + 0.03f); } if (snapMany > 0) snapAt = sum / snapMany; }
    /// <summary>A short snap over whatever the head does: down to it, the jaws meet, up again; for several a sweep with the mouth open.</summary>
    void SnapUp()
    {
        float t = snapT; if (t >= SnapLong) return; var to = ToModel(snapAt); float low = Num.Clamp01((1.9f - to.Y) / 1.6f) * (1 - Swim), aside = Math.Clamp(MathF.Atan2(to.X, MathF.Max(0.5f, to.Z)), -0.6f, 0.6f), down = Num.Smooth(0, 0.16f, t) * (1 - Num.Smooth(0.19f, SnapLong, t)), gape = Num.Smooth(0, 0.12f, t) * (1 - Num.Smooth(0.14f, SnapShut, t)), up = Bell(0.2f, SnapLong, t), sweep = snapMany > 2 ? MathF.Sin(2 * MathF.PI * Num.Clamp01(t / SnapLong)) * down : 0;
        act.NeckX += 0.34f * low * down - 0.12f * up; act.Bow += 0.2f * low * down; act.NeckY += 0.5f * aside * down + 0.32f * sweep; act.Twist += 0.12f * aside * down + 0.08f * sweep; act.Jaw += 0.75f * gape + 0.14f * Bell(0.26f, 0.40f, t); act.Forward += 0.06f * down;
    }
    void Fed(Monster m, Fighter f, float r, float slow, float dt)
    {
        if (fresh || meals < 0) { meals = m.Meals; Morsels = 0; snapT = 9; }
        bool busy = lying > 0 || roarT >= 0 || m.Air || dine != null || f != null && (f.Attack != Attack.None || f.RayTime > 0 || f.Holder >= 0 || f.Stun > 0 || f.Braced || f.SweepT >= 0 || f.Down > 0); float whole = LongOf; Nip(busy, slow, dt); if (Ruled) OneByOne(m, f, r, slow, busy, dt); else { Course(m, f, r, slow, busy, dt); SnapUp(); }
        int n = Lead(); eat = Num.Damp(eat, n >= 0 && !busy ? 1 : 0, 16 * slow, dt); Grinding = 0; lash = sat = 0; washes = lifted = default; if (n < 0 || eat < 0.01f) return;
        ref var e = ref morsels[n]; float t = e.T, w = eat * Math.Clamp(e.Share / 0.3f, 0.4f, 1) * (1 - 0.6f * Swim), k = eat; var to = ToModel(e.From); float low = Num.Clamp01((1.7f - to.Y) / 1.6f) * (1 - Swim), aside = Math.Clamp(MathF.Atan2(to.X, MathF.Max(0.4f, to.Z - Pose.P[Rig.Neck1].Z)), -0.6f, 0.6f); var (has, there) = When;
        float down = Num.Smooth(0, 0.8f * has, t) * (1 - Num.Smooth(has, there, t)), lift = Num.Smooth(has, there, t), off = 1 - Num.Smooth(whole - 0.35f, whole, t);
        bool shows = Species != Species.Deepmaw; { float show = (shows ? Shown(there, t) : Bell(there - 0.06f, there + 0.30f, t)) * k * (1 - Swim); act.NeckY += (shows ? 0.5f : 0.38f) * Free * show; act.NeckX -= (shows ? 0.3f : 0.16f) * show; lifted = Species switch { Species.Ferrox => new Vector3(Free * 0.75f, 0.85f, -0.05f), Species.Gormaul => new Vector3(Free * 0.85f, 0.80f, 0), _ => default } * show; if (Species == Species.Ferrox) lifted += new Vector3(0.12f * Free, 0.42f, 0) * MathF.Max(0, 1 - Shown(there, t)) * Num.Smooth(there, there + 0.1f, t) * k * (1 - Swim); /* its shoulder is a wall before its mouth: it feeds the grinder from above */ /* who eats with his hands holds it up there first */ }
        if (Species != Species.Deepmaw) { float end = whole - 0.24f, gulp = Num.Smooth(end - 0.20f, end - 0.04f, t) * (1 - Num.Smooth(whole - 0.02f, whole + 0.12f, t)) * k * (1 - Swim); act.NeckX -= 0.62f * gulp; act.Jaw -= 0.25f * Num.Smooth(end - 0.05f, end, t) * k; act.Jaw += 0.35f * Bell(end - 0.22f, end - 0.04f, t) * k; if (t >= end && t - dt * slow < end) { Gulped(MathF.Max(e.Share, pile), e.Kind); pile = 0; } }   /* head up, and down it goes */
        { float side = Num.Smooth(Species == Species.Gormaul ? there + 0.2f : there - 0.04f, Species == Species.Gormaul ? there + 0.42f : there + 0.16f, t) * off * k * (1 - Swim) * (1 - 0.4f * walk), much = Species switch { Species.Gormaul => 1.0f, Species.Ferrox => 0.95f, Species.Skritch => 0, _ => 0.95f }; act.NeckY += much * Free * side; act.Twist += (Species == Species.Deepmaw ? 0.3f : 0.42f) * much * Free * side; }   /* the bite is seen from the side: jaws, teeth and what is between them, not the back of a head */
        float t0 = t; if (shows) t = Later(there, t); /* the mouth waits until it has been seen */
        switch (Species)
        {
            case Species.Ferrox:
            {
                act.Bow += 0.42f * down * low * k; act.Crouch += 0.24f * down * low * k; act.NeckX += 0.28f * down * low * k; act.NeckY += 0.5f * aside * down * k; act.Twist += 0.2f * e.Side * down * k; Hands(ref e, t0, lift, k * off, -1.7f);
                Grinding = k * Num.Smooth(there - 0.05f, there + 0.08f, t) * off; act.Jaw += 0.75f * Num.Smooth(has, there - 0.06f, t) * (1 - Num.Smooth(whole - 0.3f, whole - 0.1f, t0)) * k + 0.05f * Grinding * MathF.Sin(time * 60); act.NeckX += 0.12f * Grinding + 0.02f * Grinding * MathF.Sin(time * 47); act.Shake += 0.35f * Grinding * w; break;
            }
            case Species.Gormaul:
            {
                float open = Bell(there - 0.22f, 0.74f, t) + Bell(0.94f, 1.16f, t), tug = Bell(0.68f, 0.88f, t) + 0.7f * Bell(1.1f, 1.28f, t), chew = Num.Smooth(1.16f, 1.24f, t) * off + Bell(0.76f, 0.95f, t);
                act.Bow += 0.3f * down * low * k; act.Crouch += 0.12f * down * low * k; act.NeckX += (0.22f * down * low + 0.16f * open - 0.34f * tug) * k; act.NeckY += (0.4f * aside * down + 0.14f * e.Side * lift * (1 - Num.Smooth(1.2f, 1.4f, t)) + 0.05f * chew * MathF.Sin(t * 19)) * k; act.Rear += 0.16f * lift * off * k * (1 - walk) * (1 - Swim); act.Side -= 0.05f * e.Side * lift * off * k;
                act.Jaw += (0.95f * open + 0.2f * chew * MathF.Abs(MathF.Sin(t * 9.5f))) * k; Hands(ref e, t0, lift, k * (1 - Num.Smooth(1.18f, 1.45f, t)), 2.45f /* fingers up: the rock of its forearm stays below its face */); act.NeckX -= 0.12f * lift * off * k; break;
            }
            case Species.Skritch:
            {
                float still = (1 - Num.Smooth(0.08f, 0.4f, walk)) * (1 - Swim) /* nobody sits up in the water */, sit = still * lift * off * k, gnaw = lift * off * k, tooth = MathF.Sin(t * 46);
                act.Bow += 0.2f * down * low * k; act.NeckX += 0.3f * down * low * k; act.NeckY += 0.8f * aside * down * k; act.Jaw += 0.8f * Num.Smooth(0, 0.6f * has, t) * (1 - Num.Smooth(has, has + 0.06f, t)) * k + gnaw * (0.3f + 0.17f * tooth); act.NeckX += gnaw * (0.045f * tooth - (1 - still) * 0.14f); act.NeckY += gnaw * (1 - still) * 0.12f * MathF.Sin(t * 21);
                sat = sit; act.Rear += 0.72f * sit; act.Bow += 0.36f * sit; act.NeckX += 0.30f * sit; act.NeckY += 0.75f * Free * sit; act.Twist += 0.28f * Free * sit; /* turned to where it is seen, not bowed over it */ act.Tail += 0.02f * sit * MathF.Sin(t * 5); if (sit > 0.01f) { act.FreeLeft = MathF.Max(act.FreeLeft, sit); act.FreeRight = MathF.Max(act.FreeRight, sit); act.HandLeft = act.HandRight = sit; handLift = 1; handTurn = 0.9f; } break;
            }
            default:
            {
                float toss = 0.5f * Bell(there + 0.02f, there + 0.20f, t) + 1.1f * Num.Smooth(0.66f, 0.76f, t) * (1 - Num.Smooth(0.90f, 1.0f, t)), gape = Num.Smooth(0, 0.08f, t) * (1 - Num.Smooth(0.35f, 0.42f, t)); lash = Num.Smooth(0.03f, has, t) * (1 - Num.Smooth(has + 0.02f, there + 0.03f, t)) * k; lashTo = to; bool pops = t > 0.73f && t - dt * slow <= 0.73f; float keeps = Num.Smooth(there, there + 0.06f, t) * (1 - Num.Smooth(0.68f, 0.73f, t));
                act.Bow += (0.34f * down * low - 0.14f * toss) * w; act.NeckX += 0.4f * down * low * k - 0.62f * toss * w - 0.35f * Bell(0.56f, 0.72f, t) * k; act.NeckY += 0.9f * aside * (down + 0.4f * lash) * k; act.Forward += 0.08f * down * k; act.Jaw += (1.0f * gape + 0.42f * keeps + 0.35f * Bell(0.51f, 0.60f, t) + 0.35f * Bell(0.62f, 0.73f, t) - 0.25f * Bell(0.73f, 1.0f, t)) * k; act.ArmsUp += 0.35f * toss * w; act.Tail += 0.03f * toss * w; act.NeckY += 0.12f * keeps * MathF.Sin(t * 40) * k; if (pops || t > 0.60f && t - dt * slow <= 0.60f) { Gulped(MathF.Max(e.Share, pile), e.Kind); if (pops) pile = 0; } break;
            }
        }
    }
    float lash, sat; Vector3 lashTo, lifted;
    /// <summary>How far it is held up to be seen, 0 to 1, from the moment it has reached the mouth; and the clock of the mouth, which stands still meanwhile.</summary>
    static float Shown(float there, float t) => Num.Smooth(there - 0.14f, there + 0.06f, t) * (1 - Num.Smooth(there + 0.22f, there + 0.40f, t)); static float Later(float there, float t) => t < there ? t : MathF.Max(there, t - Waits); const float Waits = 0.30f;
    /// <summary>SKRITCH sits up and lays its mouth on what its paws hold before its breast: arms that short do not reach up to a head that far ahead.</summary>
    void MouthToPaws() { if (sat < 0.02f) return; Rig.Limb a = Rig.Limbs[2], b = Rig.Limbs[3]; MouthTo(0.5f * (Pose.P[a.Upper] + Pose.P[b.Upper]) + new Vector3(0.62f * Free * a.Length, 0.22f, 0.72f * a.Length), sat); }
    /// <summary>Down it goes: a swelling runs along the throat, as thick as the meal (Mover.Swallow.cs, kaiju_swallow.gdshaderinc); a machine has none.</summary>
    void Gulped(float share, byte kind) { swallow = 0; if (Species == Species.Ferrox && share > 0.12f) { Downs++; GulpKind = kind; } if (Species == Species.Ferrox || share < 0.05f) return; swell = 0; bolus = Math.Clamp(2 * share, 0.6f, 1); if (share > 0.12f) { Downs++; GulpKind = kind; } }
    /// <summary>Counts the swallows of something one can see; what it was: something of it falls from the lips (game/Fx).</summary>
    public int Downs { get; private set; } public byte GulpKind { get; private set; }
    /// <summary>The one the pose belongs to: neither waiting nor snapped up; before those that are only bolted down.</summary>
    int Lead() { int n = -1; for (int i = 0; i < Morsels; i++) { ref var o = ref morsels[i]; if (!o.Waits && !o.Joined && (n < 0 || (Ruled || o.Rush == morsels[n].Rush ? o.T < morsels[n].T : morsels[n].Rush))) n = i; } return n; }
    void Hands(ref Morsel e, float t, float lift, float k, float curl)
    {
        k *= Num.Smooth(0, 0.12f, t) * (1 - Swim) /* a swimmer needs its arms and eats with its jaws */; if (k < 0.01f) return; if (e.Both || e.Side > 0) { act.HandLeft = k; act.FreeLeft = MathF.Max(act.FreeLeft, k); } if (e.Both || e.Side < 0) { act.HandRight = k; act.FreeRight = MathF.Max(act.FreeRight, k); } handLift = lift; handTurn = curl; handTo = ToModel(e.From);
        if (Species == Species.Gormaul) { float open = Num.Smooth(0, 0.14f, t) * (1 - Num.Smooth(0.18f, 0.28f, t)) * k; Fingers(true, act.HandLeft > 0 ? open : 0); Fingers(false, act.HandRight > 0 ? open : 0); float hold = 0.62f * Num.Smooth(0.18f, 0.3f, t) * k; /* round what it eats, not through it */ if (act.HandLeft > 0) holdL = hold; if (act.HandRight > 0) holdR = hold; }
    }
    readonly int[] fingers = new int[6]; float fingerL, fingerR, holdL, holdR, fists, shutL, shutR, knuckL, knuckR;
    void Fingers(bool left, float open) { if (left) fingerL = open; else fingerR = open; }

    Vector3 MouthModel => Pose.P[Rig.Head] + Vector3.Transform(Rig.Mouth, Pose.Q[Rig.Head]);
    /// <summary>The palm in the frame of the hand, as the pack marks it.</summary>
    Vector3 Palm(Rig.Limb l) => Species switch { Species.Ferrox => new(0, 0, 0.42f), Species.Gormaul => new(0, -0.42f, 0.12f), Species.Skritch => new(0, -0.03f, 0.1f), _ => l.Ball };
    /// <summary>A hand that goes to what it eats and brings it to the mouth: where the wrist has to be, and how the hand is turned.</summary>
    Vector3 Grab(Rig.Limb l, Vector3 fist, ref Quaternion q)
    {
        float k = l.Left ? act.HandLeft : act.HandRight; if (k <= 0) return fist; float side = l.Left ? 1 : -1; bool two = act.HandLeft > 0 && act.HandRight > 0; var head = Pose.Q[Rig.Head];
        q = Quaternion.Slerp(q, Pose.Q[Rig.Chest] * Pose.Euler(handTurn * handLift, 0, 0), k); Vector3 mouth = MouthModel + Vector3.Transform(new Vector3(two ? side * 0.16f : side * 0.05f, Species == Species.Skritch ? -0.06f : Species == Species.Gormaul ? -0.2f : -0.08f, Species == Species.Gormaul ? 0.16f : 0.1f) /* the ape's hand comes from below its lips: before them it hid the short face */ + washes, head) + lifted, from = handTo + new Vector3(two ? side * 0.2f : 0, 0, 0);
        float round = two ? 0 : MathF.Sin(MathF.PI * MathF.Pow(handLift, 0.8f)); /* one hand goes round the outside of the body and past the shoulder, where it is seen the whole way */
        var a = Pose.P[l.Upper]; var d = Vector3.Lerp(from, mouth, handLift) + new Vector3(0.75f * side * round, 0.10f * round, 0) + Vector3.UnitZ * 0.12f * MathF.Sin(MathF.PI * handLift) - Vector3.Transform(Palm(l), q) - a; float far = d.Length(); if (far < 1e-3f) return fist; return Vector3.Lerp(fist, a + d * MathF.Min(1, 0.97f * l.Length / far), k);
    }
    Vector3 PalmAt(Rig.Limb l) => Pose.P[l.End] + Vector3.Transform(Palm(l), Pose.Q[l.End]);

    /// <summary>After the whole pose: the tongue reaches out, the fingers close, and everything that is being eaten gets its place.</summary>
    void Serve(float r, float dt)
    {
        if (tongue == -2) { tongue = Rig.Find("tongue_1"); int end = Rig.Find("tongue_4"); tongueRest = tongue < 0 || end < 0 ? 0 : 1.33f * (Rig.At[end] - Rig.At[tongue]).Length(); int j = 0; foreach (var s in new[] { "L", "R" }) foreach (var p in new[] { "x_finger_1_", "x_finger_2_", "x_thumb_" }) fingers[j++] = Rig.Find(p + s); }
        if (fingers[0] >= 0) { 
            /* a fist for the blow, the breast and the throw: fingers rolled in, the thumb beside them (the model's own angles, tools/ape/rig.py) */ float beat = 0.8f * Num.Clamp01(act.Drum), ease = 1 - MathF.Exp(-16 * MathF.Max(0.35f, soft) * dt); shutL += (MathF.Max(MathF.Max(fists, beat), MathF.Max(MathF.Max(Num.Clamp01(act.FistLeft), knuckL), holdL)) - shutL) * ease; shutR += (MathF.Max(MathF.Max(fists, beat), MathF.Max(MathF.Max(Num.Clamp01(act.FistRight), knuckR), holdR)) - shutR) * ease;
            for (int i = 0; i < 6; i++) { float o = i < 3 ? fingerL : fingerR, z = (i < 3 ? shutL : shutR) * (1 - o), side = i < 3 ? 1 : -1; if (fingers[i] >= 0) Pose.Turn[fingers[i]] = i % 3 == 2 ? Pose.Euler(Rad * 20 * z, 0, side * Rad * (30 * z - 24 * o)) : Pose.Euler(Rad * (62 * z - (i % 3 == 0 ? 58 : 66) * o), 0, 0); } fingerL = fingerR = holdL = holdR = fists = 0;
        }
        Vector3 tip = MouthModel; Lick = 1;
        if (lash > 0.01f && tongueRest > 0)
        {
            var root = Pose.P[tongue]; var d = lashTo - root; float far = d.Length(); if (far > 0.05f)
            {
                d /= far; float len = Num.Lerp(tongueRest, MathF.Min(far, 2.1f), lash); var fwd = Vector3.Transform(Vector3.UnitZ, Pose.Q[Rig.Jaw]); var axis = Vector3.Cross(fwd, d); float s = axis.Length(); Quaternion q = s < 1e-4f ? Quaternion.Identity : Quaternion.CreateFromAxisAngle(axis / s, MathF.Atan2(s, Vector3.Dot(fwd, d)) * Num.Smooth(0, 0.25f, lash)); Quaternion turned = q * Pose.Q[Rig.Jaw];
                Pose.Turn[tongue] = Quaternion.Normalize(Quaternion.Inverse(Pose.Q[Rig.Jaw]) * turned); Lick = len / tongueRest; tip = root + Vector3.Transform(Vector3.UnitZ, turned) * len;
            }
        }
        if (Morsels == 0) return; var (has, there) = When; var mouth = MouthModel; var head = Pose.Q[Rig.Head]; var world = Quaternion.CreateFromAxisAngle(Vector3.UnitY, Yaw); float whole = LongOf;
        for (int i = 0; i < Morsels; i++)
        {
            ref var e = ref morsels[i]; float t = e.T, on = Num.Smooth(0.6f * has, has, t), was = e.Left; bool lead = i == Lead(); var held = mouth; if (e.Waits) continue;
            if (e.Joined)
            {   /* snapped up: in a low arc between the teeth, as many as there are */
                on = Num.Smooth(0.02f, 0.2f, t); e.Left = 1 - Num.Smooth(SnapShut, SnapShut + 0.12f, t); e.At = Vector3.Lerp(e.From, ToWorld(mouth + Vector3.Transform(new Vector3(0.12f * (i % 3 - 1), -0.05f, 0.05f - 0.4f * (1 - e.Left)), head)), on); e.Big = (1 + 0.2f * on) * MathF.Pow(MathF.Max(0.08f, e.Left), -0.3f); var lies = Quaternion.CreateFromAxisAngle(Vector3.UnitY, e.Yaw); e.Turn = Quaternion.Slerp(lies, world * head * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.3f * e.Side), on);
                if (e.Bites == 0 && t >= SnapShut) { e.Bites = 1; Chews++; ChewAt = e.At; ChewSize = e.Size; ChewKind = e.Kind; } continue;
            }
            /* what is left of it: swallowed at once, ground away, two bites, many small ones */
            e.Left = Species switch { Species.Ferrox => 1 - Num.Clamp01((t - there - Waits) / (whole - 0.26f - there - Waits)), Species.Gormaul => Later(there, t) < 0.7f ? 1 : Later(there, t) < 1.12f ? 0.52f : 0, Species.Skritch => t < there + Waits ? 1 : MathF.Max(0, 1 - 0.2f * MathF.Floor((t - there - Waits) / 0.15f + 1)), _ => 1 - 0.40f * Num.Smooth(0.56f, 0.61f, t) - 0.60f * Num.Smooth(0.68f, 0.74f, t) /* two gulps, each shorter by what is gone */ };
            if (lead && Species is Species.Ferrox or Species.Gormaul) { Vector3 sum = default; int n = 0; if (act.HandLeft > 0) { sum += PalmAt(Rig.Limbs[2]); n++; } if (act.HandRight > 0) { sum += PalmAt(Rig.Limbs[3]); n++; } if (n > 0) held = Vector3.Lerp(sum / n, mouth, 0.85f * (1 - e.Left)) + Vector3.Transform(new Vector3(0, 0, -0.30f * (1 - e.Left)), head); }
            else if (Species == Species.Deepmaw && lead && lash > 0.01f) held = Vector3.Lerp(mouth, tip, Num.Smooth(0, 0.2f, lash));
            else if (Species == Species.Skritch) held += Vector3.Transform(new Vector3(0, -0.02f, 0.05f), head);
            float still_ = 1 - Swim, tiny = 1 - Num.Smooth(0.25f, 0.5f, e.Share);
            if (Species is Species.Gormaul or Species.Ferrox) held += new Vector3(Free * 0.2f * e.Share, Species == Species.Gormaul ? 0.10f + 0.12f * tiny : -0.10f, 0) * Shown(there, t) * still_;   /* in the grip, not on its knuckles */
            else
            {   /* between the teeth, crosswise, sticking out in front, from the grip to the gulp; thrown up it looked weightless (two readers) */
                held += Vector3.Transform(new Vector3(0, -0.07f, 0.02f + 0.16f * e.Share - 0.55f * (1 - e.Left)) /* and it goes IN, a length with every bite: shrinking before the snout it was not eaten, only smaller */, head) * Num.Smooth(there, there + 0.12f, t);
            }
            if (!lead) held = Vector3.Lerp(e.Hold, held, 1 - MathF.Exp(-18 * dt)); e.Hold = held; /* from the hand to the mouth, when another takes the hand */ e.At = Vector3.Lerp(e.From, ToWorld(held), on); float kick = on * e.Left, p = e.T * 21 + e.Food;
            {   /* its long side: level across the picture while it is held up, so that it stands out of the hand on both sides; then slanting across the jaws, above and below the snout */
                float up = Species is Species.Gormaul or Species.Ferrox ? Shown(there, t) : 0; var longest = e.Kind is (byte)FoodKind.Person or (byte)FoodKind.Tree or (byte)FoodKind.Lamp ? Vector3.UnitY : Vector3.UnitZ; var across = Vector3.Normalize(Vector3.Lerp(Vector3.Transform(Vector3.Normalize(new Vector3(-0.6f * Free, 0.8f, 0)), head), Vector3.Normalize(new Vector3(Free, 0.15f, 0)), up)); var turned = Quaternion.CreateFromYawPitchRoll(0, 0, 0); var axis = Vector3.Cross(longest, across); float sin = axis.Length(); if (sin > 1e-4f) turned = Quaternion.CreateFromAxisAngle(axis / sin, MathF.Atan2(sin, Vector3.Dot(longest, across)));
                e.Turn = Quaternion.Normalize(Quaternion.Slerp(Quaternion.CreateFromAxisAngle(Vector3.UnitY, e.Yaw), world * turned * Pose.Euler(0.12f * kick * MathF.Sin(1.3f * p), 0.10f * kick * MathF.Sin(0.7f * p), 0.14f * kick * MathF.Sin(p)), on)); e.Big = (1 + 0.4f * on) * Num.Lerp(1, 0.6f + 0.4f * e.Left, on) / MathF.Pow(MathF.Max(0.08f, e.Left), 0.6f); /* nearly its whole size to the last: the head hides what is inside */
            }
            if (e.Left < was && (Species == Species.Ferrox ? (int)(e.Left * 8) != (int)(was * 8) : Species != Species.Deepmaw || e.Bites == 0)) { e.Bites++; Chews++; ChewAt = e.At; ChewSize = e.Size * was; ChewKind = e.Kind; }
        }
    }

    // ---------------------------------------------------------------- the end of a beaten one
    /// <summary>What the rules of Combat/Finishers.cs do to the prey, seen on the one who does it. Aim lies on the prey.</summary>
    bool Ends(Fighter f)
    {
        var way = f.Finish != Finish.None || f.Hold < 2 ? f.Finish : Species switch { Species.Gormaul => Finish.Smash, Species.Skritch => Finish.Gnaw, Species.Ferrox => Finish.Harvest, _ => Finish.Gulp }; /* a guest online knows the time, not the name */ if (way is Finish.None or Finish.Gulp) return false; float u = Num.Clamp01(f.T / MathF.Max(0.1f, f.Hold)), on = Num.Smooth(0, 0.08f, u), off = 1 - Num.Smooth(0.95f, 1, u);
        switch (way)
        {
            case Finish.Smash:
            {
                float up = 0, hit = 0;
                foreach (float at in Brawl.Smashes) { up += Num.Smooth(at - 0.26f, at - 0.1f, u) * (1 - Num.Smooth(at - 0.05f, at, u)); hit += Num.Smooth(at - 0.05f, at, u) * (1 - Num.Smooth(at + 0.03f, at + 0.1f, u)); } up = MathF.Min(1, up); float dine = Num.Smooth(0.68f, 0.78f, u) * off, bite = MathF.Max(0, MathF.Sin((u - 0.76f) * 5 * Num.Tau)) * Num.Smooth(0.76f, 0.8f, u) * off;
                act.FreeLeft = act.FreeRight = on; act.FistLeft = act.FistRight = on * off; act.Rear += 0.5f * on * off + 0.3f * up; act.Bow += 0.3f * (1 - up) * on * (1 - dine) - 0.24f * up + 0.42f * hit; act.Crouch += 0.2f * hit; act.NeckX += -0.35f * up + 0.2f * hit + 0.2f * dine - 0.3f * dine * bite; act.Jaw += 0.75f * up + 0.4f * hit + dine * (0.25f + 0.7f * (1 - bite)); act.ArmsUp += 0.6f * on + 1.7f * up + 0.5f * dine; act.Tail += 0.03f * hit; return true;
            }
            case Finish.Gnaw:
            {
                float bite = 0, jerk = 0; int k = 0; foreach (float at in Brawl.Gnaws) { bite += Num.Smooth(at - 0.06f, at - 0.01f, u) * (1 - Num.Smooth(at, at + 0.025f, u)); float j = Bell(at, at + 0.075f, u); jerk += j; act.NeckY += (k++ % 2 == 0 ? 0.35f : -0.35f) * j; act.Twist += (k % 2 == 0 ? 0.12f : -0.12f) * j; }
                act.FreeLeft = act.FreeRight = on * off; act.FistLeft = act.FistRight = on * off; act.Rear += 0.26f * on * off; act.Bow += 0.42f * on * off - 0.2f * jerk; act.Forward += 0.1f * on; act.NeckX += 0.2f * on - 0.55f * jerk; act.Grip = hasAim ? 0.9f * bite : 0; act.Jaw += 0.3f + 0.5f * bite * (u % 0.12f < 0.05f ? 1 : 0.6f); act.Tail += 0.06f * jerk; return true;
            }
            default:
            {
                float draw = Num.Smooth(0.3f, Brawl.Bursts, u) * (1 - Num.Smooth(Brawl.Bursts, Brawl.Bursts + 0.05f, u)), burst = Bell(Brawl.Bursts - 0.01f, 0.99f, u), arms = on * (1 - Num.Smooth(0.9f, 0.98f, u)); act.FistLeft = act.FistRight = arms; act.ArmsUp += 1.1f * arms; act.Crouch += 0.14f * on * off + 0.08f * draw; act.Bow += 0.14f * (1 - Num.Smooth(0.08f, 0.32f, u)) - 0.16f * draw - 0.1f * burst; act.NeckX += 0.12f * draw - 0.35f * burst; act.Shake += 0.7f * draw; act.Forward -= 0.12f * burst; act.Jaw += 0.5f * burst; feast = draw; return true;
            }
        }
    }
    float feast;
}
